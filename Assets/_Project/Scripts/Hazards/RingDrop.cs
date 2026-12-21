using System;
using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Hazards
{
    public enum BandStage { Solid, Warning, FinalWarning, Dropped }

    /// <summary>
    /// H01 Ring drop (GDD 7.1). Bands are ordered outermost first. The host calls <see cref="StepOnHost"/>
    /// once per playing tick: 3 s before a drop it publishes a reliable warning, at the drop tick the band's
    /// collider turns off so a fruit on it falls through the flooded surface. Visuals run on every peer from
    /// <see cref="BeginWarning"/>, which App wires to the <see cref="HazardEventKind.RingDropWarning"/> event.
    /// </summary>
    public sealed class RingDrop : MonoBehaviour, IHazard, IBotHazardHints
    {
        public const float InitialWaterY = -0.025f;
        public const float SubmergedWaterY = 1.25f;
        private const float FloodDuration = 1.2f;
        private const float FloodSurfaceY = 0.045f;
        private const float PropSinkDuration = 0.45f;
        private const float PalmSinkDuration = 2.4f;
        private const float PalmFallAngle = 80f;
        private const float FoamLeadSeconds = 0.25f;
        private const int Segments = 120; // Matches the angular samples of the TrainingRingFloor collider meshes.
        private static readonly int ShorelineProperty = Shader.PropertyToID("_Shoreline");

        private readonly struct BandArt
        {
            public readonly MeshRenderer Renderer;
            public readonly Vector3 StartPosition;
            public readonly float SinkStart;
            public readonly float SinkDepth;
            public readonly Quaternion StartRotation;
            public readonly Vector3 FallPivot;
            public readonly Vector3 FallAxis;

            public bool IsPalm => FallAxis != Vector3.zero;

            public BandArt(MeshRenderer renderer, Bounds bounds, CapsuleCollider trunk,
                Transform band, Vector3 origin, float outerRadius, float width, float fallDepth = 0f)
            {
                Renderer = renderer;
                StartPosition = renderer.transform.position;
                StartRotation = renderer.transform.rotation;
                FallPivot = Vector3.zero;
                FallAxis = Vector3.zero;
                if (trunk != null)
                {
                    var foot = trunk.center - Vector3.up * (trunk.height * 0.5f - trunk.radius);
                    FallPivot = trunk.transform.TransformPoint(foot);
                    // Both meshes use the trunk name, so each peer gets the same direction.
                    var hash = 2166136261u;
                    var trunkName = trunk.transform.parent.name;
                    foreach (var character in trunkName)
                        hash = unchecked((hash ^ character) * 16777619u);
                    var dot = trunkName.LastIndexOf('.');
                    var palmIndex = dot >= 0 && int.TryParse(trunkName.AsSpan(dot + 1), out var suffix) ? suffix / 2 : 0;
                    var jitter = (hash & 0xffffu) * (50f / 65536f) - 25f;
                    var angle = (palmIndex * 90f + jitter) * Mathf.Deg2Rad;
                    FallAxis = Vector3.Cross(Vector3.up, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
                }
                var nearest = bounds.ClosestPoint(new Vector3(origin.x, bounds.center.y, origin.z)) - origin;
                var distance = new Vector2(nearest.x, nearest.z).magnitude;
                // Runtime pieces fall at once; L1 art waits for the water wave to reach it.
                SinkStart = fallDepth > 0f ? 0f : Mathf.Clamp01((outerRadius - distance) / width);
                SinkDepth = fallDepth > 0f ? fallDepth
                    : renderer.transform.parent == band
                        ? Mathf.Max(0.25f, bounds.max.y - origin.y - FloodSurfaceY + 0.2f)
                        : 0f;
            }
        }

        [SerializeField] private BalanceProfile balance;
        [SerializeField] private HazardProfile hazards;
        [Tooltip("Bands, outermost first.")]
        [SerializeField] private Collider[] bands = Array.Empty<Collider>();
        [Header("L1 Rising Water (optional)")]
        [SerializeField] private Transform waterSurface;
        [SerializeField] private Transform floatsRoot;

        private IGameEventSink sink;
        private bool[] warned;
        private bool[] dropped;
        private float[] warningStartedAt;
        private float[] floodedAt;
        private bool[] submerged;
        private List<BandArt>[] bandArt;
        private bool[] fell;
        // Per band: seam parent and L1 floor root. Set by Configure on levels whose floor is cut at runtime.
        private Transform[] anchors;
        private List<Collider>[] addedColliders;
        private IReadOnlyList<float> dropSeconds;
        private float bandWidth, outerRadius, fallDepth;
        private Mesh floodMesh;
        private MeshRenderer floodRenderer;
        private Renderer baseWaterRenderer;
        private MaterialPropertyBlock waterProperties;
        private float shownShoreRadius = -1f;
        private LineRenderer floodEdge;
        private LineRenderer shoreFoam;
        private readonly Vector3[] shoreFoamPositions = new Vector3[Segments];
        private Vector3[] floodVertices;
        private float shownProgress = -1f;
        private LineRenderer[] seams;
        private float currentWaterY = InitialWaterY;

        public int BandCount => anchors != null ? anchors.Length : bands.Length;
        public float OuterRadius => outerRadius;
        public float BandWidth => bandWidth;
        /// <summary>A band has just started falling, on every peer. Add runtime art here.</summary>
        public event Action<int> BandFell;
        public bool IsDropped(int band) => dropped[band];
        public Transform WaterSurface => waterSurface;
        public event Action<int> BandDropped;

        public void SetWaterSurface(Transform water, Transform floats = null)
        {
            waterSurface = water;
            floatsRoot = floats;
        }

        /// <summary>Another level's floor, cut at runtime. Call before Awake (inactive GameObject).</summary>
        public void Configure(BalanceProfile balanceProfile, HazardProfile hazardProfile, float radius, float width,
            IReadOnlyList<float> seconds)
        {
            balance = balanceProfile;
            hazards = hazardProfile;
            outerRadius = radius;
            bandWidth = width;
            dropSeconds = seconds;
            fallDepth = -balanceProfile.KillPlaneY;
            anchors = new Transform[seconds.Count];
            for (var i = 0; i < anchors.Length; i++)
            {
                anchors[i] = new GameObject($"Band {i}").transform;
                anchors[i].SetParent(transform, false);
            }
        }

        public void AddCollider(int band, Collider floor) => addedColliders[band].Add(floor);

        public void AddArt(int band, MeshRenderer renderer) => bandArt[band].Add(new BandArt(renderer,
            renderer.bounds, null, anchors[band], transform.position, outerRadius - band * bandWidth, bandWidth, fallDepth));

        /// <summary>Floor radius left once every warned band is gone, <paramref name="elapsedSeconds"/> after GO.</summary>
        public float DropSeconds(int band) => dropSeconds[band];
        public float RadiusAfterWarned(float elapsedSeconds)
        {
            var radius = outerRadius;
            foreach (var at in dropSeconds)
                if (elapsedSeconds + balance.RingDropWarningSeconds >= at) radius -= bandWidth;
            return radius;
        }

        private int Tick(int band, float dt) => Mathf.RoundToInt(dropSeconds[band] / dt);

        private void Fall(int band)
        {
            if (fell[band]) return;
            fell[band] = true;
            BandFell?.Invoke(band);
        }

        private void Awake()
        {
            var runtime = anchors != null;
            if (!runtime)
            {
                anchors = Array.ConvertAll(bands, b => b.transform);
                bandWidth = balance.RingWidthMeters;
                outerRadius = bands.Length * bandWidth;
                dropSeconds = balance.RingDropSeconds;
            }
            var n = anchors.Length;
            fell = new bool[n];
            addedColliders = new List<Collider>[n];
            warned = new bool[n];
            dropped = new bool[n];
            floodedAt = new float[n];
            submerged = new bool[n];
            bandArt = new List<BandArt>[n];
            warningStartedAt = new float[n];
            for (var i = 0; i < n; i++)
            {
                warningStartedAt[i] = float.NaN;
                floodedAt[i] = float.NaN;
                addedColliders[i] = new List<Collider>();
                var band = anchors[i];
                var renderers = band.GetComponentsInChildren<MeshRenderer>(true);
                var index = i;
                bandArt[i] = new List<BandArt>(Array.ConvertAll(renderers, renderer => CreateBandArt(renderer, renderers,
                    band, transform.position, outerRadius - index * bandWidth, bandWidth)));
            }
            seams = new LineRenderer[n];
            for (var i = 0; i < n; i++) seams[i] = CreateSeam(i);
            // Only the L1 floor floods: other levels' water stays where their art put it.
            if (waterSurface == null && !runtime)
            {
                var waterGo = GameObject.Find("Water");
                if (waterGo != null) waterSurface = waterGo.transform;
            }
            if (floatsRoot == null)
            {
                var floatsGo = GameObject.Find("CreativeFloats");
                if (floatsGo != null) floatsRoot = floatsGo.transform;
            }
            currentWaterY = InitialWaterY;
            ApplyWaterHeight(currentWaterY);
        }

        private static BandArt CreateBandArt(MeshRenderer renderer, MeshRenderer[] bandRenderers,
            Transform band, Vector3 origin, float outerRadius, float width)
        {
            // Map1.glb exports each palm's trunk and canopy as two separate meshes.
            var (pair, isCanopy) = renderer.name switch
            {
                "Low Poly Palm Tree" => ("Low Poly Palm Tree.001", false),
                "Low Poly Palm Tree.001" => ("Low Poly Palm Tree", true),
                "Low Poly Palm Tree.002" => ("Low Poly Palm Tree.003", false),
                "Low Poly Palm Tree.003" => ("Low Poly Palm Tree.002", true),
                "Low Poly Palm Tree.004" => ("Low Poly Palm Tree.005", false),
                "Low Poly Palm Tree.005" => ("Low Poly Palm Tree.004", true),
                "Low Poly Palm Tree.006" => ("Low Poly Palm Tree.007", false),
                "Low Poly Palm Tree.007" => ("Low Poly Palm Tree.006", true),
                _ => ((string)null, false)
            };
            var bounds = renderer.bounds;
            CapsuleCollider trunk = null;
            if (pair != null)
            {
                var sibling = Array.Find(bandRenderers, candidate => candidate.name == pair);
                if (sibling != null) bounds.Encapsulate(sibling.bounds);
                var trunkRenderer = isCanopy ? sibling : renderer;
                if (trunkRenderer != null)
                {
                    var collider = trunkRenderer.transform.Find("Trunk Collider");
                    if (collider != null) trunk = collider.GetComponent<CapsuleCollider>();
                }
            }
            return new BandArt(renderer, bounds, trunk, band, origin, outerRadius, width);
        }

        /// <summary>Host only: where warnings are published.</summary>
        public void Bind(IGameEventSink eventSink) => sink = eventSink;

        public void Bind(IGameEventSink eventSink, IFighterPhysics fighters) => sink = eventSink;

        public void CollectBotWarnings(List<BotHazardWarning> warnings, int playingTicks, float dt)
        {
            for (var i = 0; i < BandCount; i++)
            {
                var remaining = (Tick(i, dt) - playingTicks) * dt;
                if (!warned[i] || dropped[i] || remaining < 0) continue;
                warnings.Add(new BotHazardWarning(BotAwareness.RingDrop, BotHazardShape.Annulus,
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(outerRadius - (i + 1) * bandWidth, outerRadius - i * bandWidth), 0, remaining));
            }
        }

        // Clients follow the RingDropWarning event instead (BeginWarning), so there is nothing to pose here.
        public void ShowAt(float playingSeconds) { }

        /// <summary>Host only. <paramref name="playingTicks"/> counts ticks since GO (MatchDirector.ElapsedTicks).</summary>
        public void StepOnHost(int playingTicks, uint hostTick, float dt)
        {
            for (var i = 0; i < BandCount; i++)
            {
                var dropTick = Tick(i, dt);
                var warningTick = dropTick - Mathf.RoundToInt(balance.RingDropWarningSeconds / dt);
                if (!warned[i] && playingTicks >= warningTick)
                {
                    warned[i] = true;
                    var effectiveTick = hostTick + (uint)Mathf.Max(0, dropTick - playingTicks);
                    if (sink != null)
                        sink.Publish(new HazardEvent(sink.NextEventId(), effectiveTick, HazardEventKind.RingDropWarning, i));
                    else
                        BeginWarning(i);
                }

                if (!dropped[i] && playingTicks >= dropTick) Drop(i);
            }
        }

        /// <summary>
        /// Every peer: starts the seam telegraph of a band. A client that hears the event late passes how far
        /// into the warning the host already is, so both show the same stage at the same host tick.
        /// </summary>
        public void BeginWarning(int band, float alreadyElapsedSeconds = 0f)
        {
            if (band < 0 || band >= BandCount || !float.IsNaN(warningStartedAt[band])) return;
            // Negative: the client renders behind the host, so the telegraph starts a little later.
            warningStartedAt[band] = Time.time - alreadyElapsedSeconds;
        }

        /// <summary>
        /// Seconds since a telegraph began at host time <paramref name="hostNow"/>, for an event that acts at
        /// <paramref name="effectiveTick"/> after a lead of <paramref name="leadSeconds"/>.
        /// </summary>
        public static float TelegraphElapsed(uint effectiveTick, float leadSeconds, float hostNow, float dt) =>
            hostNow - (effectiveTick * dt - leadSeconds);

        private void Drop(int band)
        {
            dropped[band] = true;
            floodedAt[band] = Time.time;
            foreach (var collider in anchors[band].GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var collider in addedColliders[band]) collider.enabled = false;
            Fall(band);
            BandDropped?.Invoke(band);
        }

        private void Update()
        {
            var floodProgress = 0f;
            var activeBands = 0;
            var previewBand = -1;
            var preview = 0f;
            var finalFloodAge = 0f;
            for (var i = 0; i < BandCount; i++)
            {
                var elapsed = Time.time - warningStartedAt[i];
                var stage = float.IsNaN(elapsed) ? BandStage.Solid : StageAt(elapsed, balance, hazards);
                if (dropped[i] || stage == BandStage.Dropped)
                {
                    var sinceFlood = dropped[i] ? Time.time - floodedAt[i] : elapsed - balance.RingDropWarningSeconds;
                    var progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sinceFlood / FloodDuration));
                    floodProgress = Mathf.Max(floodProgress, i + progress);
                    activeBands = i + 1;
                    if (activeBands == BandCount) finalFloodAge = sinceFlood;
                    stage = BandStage.Dropped;
                    Fall(i);
                    if (waterSurface == null && fallDepth == 0f) anchors[i].gameObject.SetActive(false);
                    else if (!submerged[i]) SubmergeBandArt(i, progress, sinceFlood);
                }
                else if (stage == BandStage.FinalWarning &&
                    elapsed >= balance.RingDropWarningSeconds - FoamLeadSeconds)
                {
                    previewBand = i;
                    preview = Mathf.InverseLerp(balance.RingDropWarningSeconds - FoamLeadSeconds,
                        balance.RingDropWarningSeconds, elapsed);
                }
                UpdateSeam(i, stage, elapsed);
            }
            ShowFlood(activeBands, floodProgress, previewBand, preview, finalFloodAge);
        }

        private void SubmergeBandArt(int band, float progress, float sinceFlood)
        {
            // Once the wave reaches the inner seam, props already under it can finish sinking.
            var animationProgress = progress + Mathf.Max(0f, sinceFlood - FloodDuration) / FloodDuration;
            var complete = progress >= 1f;
            foreach (var art in bandArt[band])
            {
                if (!art.Renderer.enabled) continue;
                if (art.SinkDepth == 0f)
                {
                    if (progress >= 1f) art.Renderer.enabled = false;
                    continue;
                }

                var duration = art.IsPalm ? PalmSinkDuration : PropSinkDuration;
                var sink = Mathf.Clamp01((animationProgress - art.SinkStart) * FloodDuration / duration);
                if (sink > 0f)
                {
                    if (art.IsPalm)
                    {
                        var tilt = Mathf.SmoothStep(0f, PalmFallAngle, Mathf.Clamp01(sink / 0.7f));
                        var rotation = Quaternion.AngleAxis(tilt, art.FallAxis);
                        var depth = Mathf.SmoothStep(0f, art.SinkDepth, Mathf.InverseLerp(0.3f, 1f, sink));
                        var position = art.FallPivot + rotation * (art.StartPosition - art.FallPivot) +
                            Vector3.down * depth;
                        art.Renderer.transform.SetPositionAndRotation(position, rotation * art.StartRotation);
                    }
                    else
                    {
                        art.Renderer.transform.position = art.StartPosition + Vector3.down * (art.SinkDepth * sink * sink);
                    }
                }
                if (sink >= 1f) art.Renderer.enabled = false;
                else complete = false;
            }
            submerged[band] = complete;
        }

        private void ShowFlood(int activeBands, float progress, int previewBand, float preview, float finalFloodAge)
        {
            if (waterSurface == null || BandCount == 0) return;
            if (floodMesh == null) CreateFlood();

            var width = balance.RingWidthMeters;
            var outerRadius = bands.Length * width;
            var restRadius = (bands.Length - activeBands) * width;
            var waveRadius = outerRadius - progress * width;
            var waveMoving = progress < activeBands;
            var wavePhase = Mathf.Clamp01(progress - (activeBands - 1));
            var rippleStrength = Mathf.Sin(wavePhase * Mathf.PI) * 0.13f;
            if (progress != shownProgress)
            {
                shownProgress = progress;
                for (var i = 0; i < Segments; i++)
                {
                    var angle = i * Mathf.PI * 2f / Segments;
                    var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var ripple = Mathf.Sin(angle * 9f + progress * 10f) * rippleStrength;
                    var edge = Mathf.Clamp(waveRadius + ripple + rippleStrength * 0.25f,
                        restRadius, Mathf.Min(outerRadius, restRadius + width));
                    floodVertices[2 * i] = direction * outerRadius;
                    floodVertices[2 * i + 1] = direction * edge;
                }
                floodMesh.vertices = floodVertices;
                floodMesh.RecalculateBounds();
            }

            var finalRise = Mathf.InverseLerp(FloodDuration, FloodDuration + 0.25f, finalFloodAge);
            var waterY = Mathf.Lerp(InitialWaterY, SubmergedWaterY, finalRise);
            if (waterY != currentWaterY)
            {
                currentWaterY = waterY;
                ApplyWaterHeight(waterY);
            }
            floodRenderer.enabled = progress > 0f && waterY < FloodSurfaceY;
            SetWaterShoreline(waveMoving ? waveRadius : restRadius);
            ShowShoreFoam(waveMoving ? 0f : restRadius, floodRenderer.enabled ? FloodSurfaceY : waterY);

            var previewing = previewBand >= 0 && !waveMoving;
            var foamRadius = previewing ? (bands.Length - previewBand) * width : waveRadius;
            floodEdge.enabled = (previewing || waveMoving) && foamRadius > 0.03f;
            if (!floodEdge.enabled) return;

            floodEdge.widthMultiplier = previewing ? Mathf.Lerp(0.035f, 0.085f, preview) : 0.19f;
            var color = new Color(0.87f, 0.98f, 1f, previewing ? Mathf.Lerp(0.15f, 0.85f, preview) : 1f);
            floodEdge.startColor = floodEdge.endColor = color;
            for (var i = 0; i < Segments; i++)
            {
                var angle = i * Mathf.PI * 2f / Segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var ripple = previewing ? Mathf.Sin(angle * 9f + preview) * 0.055f
                    : Mathf.Sin(angle * 9f + progress * 10f) * rippleStrength;
                var edge = Mathf.Clamp(foamRadius + ripple, restRadius, outerRadius);
                floodEdge.SetPosition(i, direction * edge + Vector3.up * 0.025f);
            }
        }

        private void SetWaterShoreline(float radius)
        {
            if (radius == shownShoreRadius) return;
            shownShoreRadius = radius;
            var origin = transform.position;
            var shoreline = new Vector4(origin.x, origin.z, radius, radius > 0.03f ? 1f : 0f);

            baseWaterRenderer.GetPropertyBlock(waterProperties);
            waterProperties.SetVector(ShorelineProperty, shoreline);
            baseWaterRenderer.SetPropertyBlock(waterProperties);
            floodRenderer.GetPropertyBlock(waterProperties);
            waterProperties.SetVector(ShorelineProperty, shoreline);
            floodRenderer.SetPropertyBlock(waterProperties);
        }

        private void ShowShoreFoam(float radius, float waterY)
        {
            shoreFoam.enabled = radius > 0f;
            if (!shoreFoam.enabled) return;

            var time = Time.time;
            shoreFoam.widthMultiplier = 0.045f + Mathf.Sin(time * 2.1f) * 0.014f;
            var color = new Color(0.86f, 0.97f, 1f, 0.32f + Mathf.Sin(time * 2.1f) * 0.09f);
            shoreFoam.startColor = shoreFoam.endColor = color;
            var height = waterY - FloodSurfaceY + 0.014f;
            for (var i = 0; i < Segments; i++)
            {
                var angle = i * Mathf.PI * 2f / Segments;
                var wetEdge = radius + 0.075f + Mathf.Sin(angle * 11f + time * 2.7f) * 0.038f;
                shoreFoamPositions[i] = new Vector3(Mathf.Cos(angle) * wetEdge, height, Mathf.Sin(angle) * wetEdge);
            }
            shoreFoam.SetPositions(shoreFoamPositions);
        }

        private void CreateFlood()
        {
            var flood = new GameObject("Flood water");
            flood.transform.SetParent(transform, false);
            flood.transform.position += Vector3.up * FloodSurfaceY;
            floodMesh = new Mesh { name = "Flood water" };
            floodMesh.MarkDynamic();
            floodVertices = new Vector3[2 * Segments];
            var normals = new Vector3[floodVertices.Length];
            var indices = new int[6 * Segments];
            for (var i = 0; i < Segments; i++)
            {
                var a = 2 * i;
                var b = 2 * ((i + 1) % Segments);
                normals[a] = normals[a + 1] = Vector3.up;
                var t = 6 * i;
                indices[t] = a;
                indices[t + 1] = a + 1;
                indices[t + 2] = b;
                indices[t + 3] = a + 1;
                indices[t + 4] = b + 1;
                indices[t + 5] = b;
            }
            floodMesh.vertices = floodVertices;
            floodMesh.normals = normals;
            floodMesh.triangles = indices;
            flood.AddComponent<MeshFilter>().sharedMesh = floodMesh;
            floodRenderer = flood.AddComponent<MeshRenderer>();
            baseWaterRenderer = waterSurface.GetComponent<Renderer>();
            floodRenderer.sharedMaterial = baseWaterRenderer.sharedMaterial;
            waterProperties = new MaterialPropertyBlock();
            floodEdge = CreateFoamLine("Flood foam", flood.transform);
            shoreFoam = CreateFoamLine("Shore foam", flood.transform);
        }

        private LineRenderer CreateFoamLine(string name, Transform parent)
        {
            var foam = new GameObject(name);
            foam.transform.SetParent(parent, false);
            var line = foam.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = Segments;
            line.sharedMaterial = seams[0].sharedMaterial;
            return line;
        }

        private void OnDestroy()
        {
            if (floodMesh != null) Destroy(floodMesh);
        }

        private void ApplyWaterHeight(float y)
        {
            if (waterSurface != null)
            {
                var pos = waterSurface.position;
                pos.y = y;
                waterSurface.position = pos;
            }
            if (floatsRoot != null)
            {
                var pos = floatsRoot.position;
                pos.y = y - InitialWaterY;
                floatsRoot.position = pos;
            }
        }

        private void UpdateSeam(int band, BandStage stage, float elapsed)
        {
            var seam = seams[band];
            switch (stage)
            {
                case BandStage.Warning:
                    seam.enabled = true;
                    seam.startColor = seam.endColor = TelegraphColors.Amber;
                    break;
                case BandStage.FinalWarning:
                    seam.enabled = BlinkOn(elapsed - (balance.RingDropWarningSeconds - hazards.RingDropFinalWarningSeconds),
                        hazards.TelegraphBlinkHz);
                    seam.startColor = seam.endColor = TelegraphColors.Red;
                    break;
                default:
                    seam.enabled = false;
                    break;
            }
        }

        private LineRenderer CreateSeam(int band)
        {
            var go = new GameObject($"Seam {band}");
            go.transform.SetParent(anchors[band], false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = 0.15f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            var inner = outerRadius - (band + 1) * bandWidth;
            var radius = inner > 0.01f ? inner : bandWidth;
            line.positionCount = Segments;
            for (var s = 0; s < Segments; s++)
            {
                var a = s * Mathf.PI * 2f / Segments;
                line.SetPosition(s, new Vector3(Mathf.Cos(a) * radius, 0.02f, Mathf.Sin(a) * radius));
            }
            line.enabled = false;
            return line;
        }

        /// <summary>Tick since GO at which band <paramref name="band"/> (outermost = 0) drops.</summary>
        public static int DropTick(int band, BalanceProfile balance, float dt) =>
            Mathf.RoundToInt(balance.RingDropSeconds[band] / dt);

        /// <summary>Telegraph stage <paramref name="elapsed"/> seconds after the warning began (negative: none yet).</summary>
        public static BandStage StageAt(float elapsed, BalanceProfile balance, HazardProfile hazards)
        {
            if (elapsed < 0f) return BandStage.Solid;
            if (elapsed >= balance.RingDropWarningSeconds) return BandStage.Dropped;
            return elapsed >= balance.RingDropWarningSeconds - hazards.RingDropFinalWarningSeconds
                ? BandStage.FinalWarning
                : BandStage.Warning;
        }

        /// <summary>Square-wave blink: on for the first half of each period.</summary>
        public static bool BlinkOn(float seconds, float hz) => Mathf.Repeat(seconds * hz, 1f) < 0.5f;

        /// <summary>The band's inner seam; the last disc has none, so its outer edge flashes.</summary>
        public static float SeamRadius(int band, int bandCount, float width)
        {
            var inner = (bandCount - band - 1) * width;
            return inner > 0f ? inner : width;
        }

    }
}
