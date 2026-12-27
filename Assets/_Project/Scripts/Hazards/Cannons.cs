using System;
using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Hazards
{
    public enum CannonKind { Air, Fire }

    /// <summary>
    /// H04 air and H05 fire cannons on the rim (GDD 7.3, 6.5, v1.5). Each cannon sweeps ±60° around its home direction at
    /// 30°/s and fires every period (5 s -> 3.5 s Overdrive on L3 with stagger 1.25 -> 0.875 s; 4 s -> 3.0 s Overdrive on L5;
    /// L3 fish cannons fire in rotation starting at 4 s, every 4 s across the fire mounts). 1.0 s before a shot it locks its
    /// aim and glows; a reliable <see cref="HazardEventKind.CannonAim"/> event carries the aim point and the fire tick, so
    /// clients pose every shot from (fire tick, aim).
    /// Fish rules (L3, L5): gusts pick a random mount; cone angle, reach and blast radius come from the fish fields.
    /// Air: cone 15° / 10 m, 0.6 s of F = F₀(1 − d/L).
    /// Fire: lobbed at 45° to the fruit nearest its sweep line at 10–16 m (else a floor point 13 m out), integrated
    /// with fixed-step gravity; blast R 3 m (2.5 m on fish cannons), J = J₀(1 − d/R) outward with 30% up; burning patch
    /// the blast radius on fish cannons (else 2 m) for 3 s, hot-foot hop every 0.5 s.
    /// </summary>
    public sealed class Cannons : MonoBehaviour, IHazard, IHazardZones, IBotHazardHints
    {
        [Serializable]
        public struct Mount
        {
            public CannonKind Kind;
            [Tooltip("Compass angle of the cannon from the centre: 0 = +z (north), 90 = +x (east).")]
            public float AngleDegrees;
            public Transform Mouth;
        }

        [SerializeField] private BalanceProfile balance;
        [SerializeField] private HazardProfile hazards;
        [SerializeField] private Mount[] mounts = Array.Empty<Mount>();
        [Tooltip("Chaos Core uses the faster period.")]
        [SerializeField] private bool chaosPeriod;
        [SerializeField] private Color idleColor = new(0.35f, 0.35f, 0.4f);
        [SerializeField] private Color patchColor = new(1f, 0.25f, 0.05f, 0.7f);

        private sealed class Cannon
        {
            public Mount Mount;
            public Cannon SharedNozzle;
            public Vector3 Muzzle;
            public float AirRange;
            public float RimOffset;
            public float AirHalfAngle;
            public LineRenderer[] Wind;
            public Transform Barrel;
            public Renderer BarrelRenderer;
            public Renderer Cone, Marker, Patch, Ball;
            public int Shot;               // index of the next shot
            public int FireTick = -1;      // playing tick of the locked shot, −1 none
            public int NextFireTick = -1;  // playing tick of the next scheduled shot
            public int LastFireTick = -1;
            public bool OverdriveStarted;
            public Vector3 Aim;            // floor point (fire) or end of the cone axis (air)
            // Host simulation of the current shot.
            public bool Flying;
            public Vector3 BallPosition, BallVelocity;
            public int PatchUntilTick = -1;
            public Vector3 PatchCentre;
            public readonly Dictionary<ulong, int> PatchTicks = new();
        }

        private readonly List<Cannon> cannons = new();
        private IGameEventSink sink;
        private IFighterPhysics fighters;
        private float period;
        private float stagger;
        private float firstShotDelay;
        private readonly List<int> fishAirIndices = new();
        private System.Random rng = new(0);
        private System.Random fishRandom = new(0);
        private int fishAirShot;
        private int lastFishAir = -1;

        public void SetSeed(uint seed)
        {
            rng = new System.Random(unchecked((int)seed));
            fishRandom = new System.Random(unchecked((int)seed));
        }

        [SerializeField] private float rimRadiusOverride;
        [SerializeField] private float fishArenaRadius;
        [SerializeField] private Material cannonPlastic;
        [SerializeField] private bool fishRules;
        [SerializeField] private float fishScale = 1f;

        public void ConfigureFishMounts(Mount[] layout, float arenaRadius, Material plastic, float scale = 1f)
        {
            fishRules = true;
            fishScale = scale;
            mounts = layout;
            fishArenaRadius = arenaRadius;
            cannonPlastic = plastic;
        }

        private Color IdleTint(Cannon c) => c.Mount.Mouth == null ? idleColor :
            c.Mount.Kind == CannonKind.Air ? new Color(0.06f, 0.64f, 0.68f) : new Color(0.93f, 0.29f, 0.08f);

        private void Tint(Renderer renderer, Color color)
        {
            if (cannonPlastic != null) renderer.sharedMaterial = cannonPlastic;
            renderer.material.color = color;
        }

        private const float FishBlastFlashSeconds = 0.45f;
        // Sampling resolution of the gust cone for respawn safety, not a balance value.
        private const int GustZoneSegments = 8;
        // Fish rules share a fire + air nozzle with a random gust pick. Chaos Core keeps its own fire period and Overdrive.
        private bool UsesFishRotation => fishRules && !chaosPeriod;
        private float BlastRadius => fishRules ? hazards.FishBlastRadius : hazards.BlastRadius;

        private float PatchRadius => fishRules ? BlastRadius : hazards.PatchRadius;

        public int Count => cannons.Count;
        public CannonKind Kind(int i) => cannons[i].Mount.Kind;
        public Transform Mouth(int i) => cannons[i].Mount.Mouth;
        public Vector3 Muzzle(int i) => cannons[i].Muzzle;
        public Vector3 Aim(int i) => cannons[i].Aim;
        public int LockedFireTick(int i) => cannons[i].FireTick;
        public bool BallFlying(int i) => cannons[i].Flying;

        /// <summary>Returns the closest fire patch currently rendered on this peer.</summary>
        public bool TryGetBurningPatch(Vector3 listener, out Vector3 position)
        {
            position = default;
            var closest = float.PositiveInfinity;
            foreach (var cannon in cannons)
            {
                if (cannon.Patch == null || !cannon.Patch.enabled) continue;
                var at = cannon.Patch.transform.position;
                var distance = (at - listener).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                position = at;
            }
            return closest < float.PositiveInfinity;
        }
        public Vector3 BallPosition(int i) => cannons[i].BallPosition;

        public IReadOnlyList<HazardZone> ThreatenedZones(int playingTick, float dt)
        {
            var zones = new List<HazardZone>();
            foreach (var c in cannons)
            {
                if (c.PatchUntilTick >= playingTick) zones.Add(new HazardZone(c.PatchCentre, PatchRadius));
                if (c.Flying || c.Mount.Kind == CannonKind.Fire && c.FireTick >= playingTick)
                    zones.Add(new HazardZone(c.Aim, BlastRadius));
                if (c.Mount.Kind == CannonKind.Air && c.FireTick >= 0 &&
                    playingTick >= c.FireTick - Mathf.RoundToInt(hazards.CannonTelegraphSeconds / dt) &&
                    playingTick <= c.FireTick + Mathf.RoundToInt(hazards.AirGustSeconds / dt))
                {
                    // Chuỗi vòng tròn bao nón gió: không chọn một điểm đang nằm trong nón làm điểm hồi sinh.
                    // Một vòng duy nhất sẽ phủ cả đĩa khi gió thổi hết chiều dài ring.
                    var direction = (c.Aim - c.Muzzle).normalized;
                    var step = c.AirRange / GustZoneSegments;
                    for (var i = 0; i < GustZoneSegments; i++)
                    {
                        var width = step * (i + 1) * Mathf.Tan(c.AirHalfAngle * Mathf.Deg2Rad);
                        zones.Add(new HazardZone(c.Muzzle + direction * (step * (i + 0.5f)),
                            Mathf.Sqrt(step * step * 0.25f + width * width)));
                    }
                }
            }
            return zones;
        }

        /// <summary>For cannons built at runtime: call on an inactive object, before Awake.</summary>
        public void Configure(BalanceProfile balanceProfile, HazardProfile hazardProfile, Mount[] layout, bool chaos,
            float rimRadius = 0f)
        {
            balance = balanceProfile;
            hazards = hazardProfile;
            mounts = layout;
            chaosPeriod = chaos;
            rimRadiusOverride = rimRadius;
        }

        private void Awake()
        {
            stagger = UsesFishRotation ? 4f : hazards.CannonStaggerSeconds;
            period = UsesFishRotation ? stagger * mounts.Length :
                chaosPeriod ? hazards.CannonChaosPeriodSeconds : hazards.CannonPeriodSeconds;
            firstShotDelay = UsesFishRotation ? 4f : period;
            var rimRadius = rimRadiusOverride > 0f ? rimRadiusOverride : hazards.CannonRimRadius;
            foreach (var mount in mounts) AddCannon(mount, rimRadius);
            if (fishRules)
            {
                for (var i = 0; i < mounts.Length; i++)
                {
                    var original = cannons[i];
                    if (original.Mount.Kind == CannonKind.Air) continue;
                    var air = original.Mount;
                    air.Kind = CannonKind.Air;
                    AddCannon(air, rimRadius);
                    var shared = cannons[cannons.Count - 1];
                    original.SharedNozzle = shared;
                    shared.SharedNozzle = original;
                }
            }
            ShowAt(0f);
        }

        private void AddCannon(Mount m, float rimRadius)
        {
            var c = new Cannon { Mount = m };
            c.Muzzle = transform.TransformPoint(Compass(m.AngleDegrees) * rimRadius
                + Vector3.up * hazards.CannonMuzzleHeight);
            c.AirRange = hazards.AirRange;
            c.AirHalfAngle = fishRules ? hazards.FishAirHalfAngle : hazards.AirConeHalfAngle;
            if (m.Mouth != null)
            {
                c.Muzzle = m.Mouth.position;
                if (fishRules)
                {
                    c.RimOffset = Mathf.Max(0f, Flat(c.Muzzle - transform.position).magnitude - fishArenaRadius);
                    // Muzzle to the far edge: the gust crosses the whole ring.
                    c.AirRange = c.RimOffset + fishArenaRadius * 2f;
                }
                c.Barrel = new GameObject($"{m.Kind} fish nozzle").transform;
                c.Barrel.SetParent(transform, false);
                c.Barrel.position = c.Muzzle;
                c.BarrelRenderer = NozzlePart(c.Barrel, "Plastic barrel", -0.55f, 0.92f, 1.1f, IdleTint(c));
                NozzlePart(c.Barrel, "Rim", -0.08f, 1.08f, 0.16f, IdleTint(c) * 0.77f);
                NozzlePart(c.Barrel, "Recess", 0f, 0.72f, 0.018f, new Color(0.045f, 0.06f, 0.07f));
            }
            else
            {
                var basePart = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                basePart.name = $"{m.Kind} cannon {m.AngleDegrees}°";
                basePart.transform.SetParent(transform, false);
                basePart.transform.position = c.Muzzle - Vector3.up * (hazards.CannonMuzzleHeight * 0.5f);
                basePart.transform.localScale = new Vector3(1.2f, hazards.CannonMuzzleHeight * 0.5f, 1.2f);
                var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(barrel.GetComponent<Collider>()); // visual only: bases are off the floor
                barrel.transform.SetParent(basePart.transform.parent, false);
                barrel.transform.position = c.Muzzle;
                barrel.transform.localScale = new Vector3(0.5f, 0.5f, 1.4f);
                c.Barrel = barrel.transform;
                c.BarrelRenderer = barrel.GetComponent<Renderer>();
            }
            if (m.Kind == CannonKind.Air)
            {
                c.Cone = Flat("Gust cone", ConeMesh(c.AirRange, c.AirHalfAngle), TelegraphColors.AmberZone);
                if (m.Mouth != null) CreateWind(c);
            }
            else
            {
                // Ring with a cross (GDD 12.5), red blinking at 2 Hz while the fireball flies.
                c.Marker = Flat("Landing marker", AnnulusMesh.Build(BlastRadius * 0.85f, BlastRadius, 48), TelegraphColors.Red);
                foreach (var yaw in new[] { 45f, -45f })
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(bar.GetComponent<Collider>()); // visual only
                    bar.transform.SetParent(c.Marker.transform, false);
                    bar.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    bar.transform.localScale = new Vector3(0.15f, 0.01f, BlastRadius * 1.7f);
                    Tint(bar.GetComponent<Renderer>(), TelegraphColors.Red);
                }
                c.Patch = Flat("Burning patch", AnnulusMesh.Build(0f, PatchRadius, 48), patchColor);
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                DestroyImmediate(ball.GetComponent<Collider>());
                ball.name = "Fireball";
                ball.transform.SetParent(transform, false);
                ball.transform.localScale = Vector3.one * 0.6f;
                c.Ball = ball.GetComponent<Renderer>();
                Tint(c.Ball, patchColor);
            }
            if (fishRules && m.Kind == CannonKind.Air) fishAirIndices.Add(cannons.Count);
            cannons.Add(c);
        }

        private Renderer NozzlePart(Transform parent, string name, float z, float diameter, float length, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(part.GetComponent<Collider>());
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = Vector3.forward * (z * fishScale);
            part.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            part.transform.localScale = new Vector3(diameter, length * 0.5f, diameter) * fishScale;
            var renderer = part.GetComponent<Renderer>();
            Tint(renderer, color);
            return renderer;
        }

        private static readonly Color ActiveGustColor = new(0.41f, 0.89f, 1f, 0.32f);

        private static void CreateWind(Cannon c)
        {
            c.Wind = new LineRenderer[9];
            var material = new Material(c.Cone.sharedMaterial) { color = Color.white };
            for (var i = 0; i < c.Wind.Length; i++)
            {
                var line = new GameObject($"Wind streak {i + 1}").AddComponent<LineRenderer>();
                line.transform.SetParent(c.Barrel, false);
                line.useWorldSpace = false;
                line.sharedMaterial = material;
                line.positionCount = 2;
                line.startWidth = 0.035f;
                line.endWidth = 0.15f;
                line.startColor = new Color(0.5f, 0.9f, 1f, 0f);
                line.endColor = new Color(0.9f, 0.99f, 1f, 0.9f);
                c.Wind[i] = line;
            }
        }

        private void ShowWind(Cannon c, bool gusting, float elapsed)
        {
            c.Cone.sharedMaterial.color = gusting ? ActiveGustColor : TelegraphColors.AmberZone;
            for (var i = 0; i < c.Wind.Length; i++)
            {
                var line = c.Wind[i];
                var phase = elapsed / hazards.AirGustSeconds * 1.55f - i * 0.068f;
                line.enabled = gusting && phase > 0f && phase < 1f;
                if (!line.enabled) continue;
                var yaw = Mathf.Lerp(-c.AirHalfAngle * 0.85f, c.AirHalfAngle * 0.85f, (i * 4 % c.Wind.Length) / 8f);
                var path = Compass(yaw);
                var fall = transform.position.y + 0.28f + i % 3 * 0.42f - c.Muzzle.y;
                var tail = Mathf.Max(0f, phase - 0.13f);
                line.SetPosition(0, path * (tail * c.AirRange) + Vector3.up * (fall * tail));
                line.SetPosition(1, path * (phase * c.AirRange) + Vector3.up * (fall * phase));
            }
        }

        private Renderer Flat(string name, Mesh mesh, Color color)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.material = new Material(Shader.Find("Sprites/Default")) { color = color };
            return r;
        }

        // Fan of the gust cone on the floor, apex at the origin, pointing +z.
        private static Mesh ConeMesh(float range, float halfAngle)
        {
            const int segments = 16;
            var v = new Vector3[segments + 2];
            var tri = new int[segments * 3];
            for (var i = 0; i <= segments; i++)
            {
                var a = Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments) * Mathf.Deg2Rad;
                v[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * range;
            }
            for (var i = 0; i < segments; i++)
            {
                tri[i * 3] = 0;
                tri[i * 3 + 1] = i + 1;
                tri[i * 3 + 2] = i + 2;
            }
            var mesh = new Mesh { vertices = v, triangles = tri };
            mesh.RecalculateNormals();
            return mesh;
        }

        public void Bind(IGameEventSink eventSink, IFighterPhysics fighterPhysics)
        {
            sink = eventSink;
            fighters = fighterPhysics;
        }

        public void CollectBotWarnings(List<BotHazardWarning> warnings, int playingTicks, float dt)
        {
            var seconds = playingTicks * dt;
            foreach (var c in cannons)
            {
                if (c.FireTick < 0) continue;
                var fireAt = c.FireTick * dt;
                if (c.Mount.Kind == CannonKind.Air && seconds >= fireAt - hazards.CannonTelegraphSeconds &&
                    seconds < fireAt + hazards.AirGustSeconds)
                {
                    var direction = c.Aim - c.Muzzle;
                    warnings.Add(new BotHazardWarning(BotAwareness.Cannons, BotHazardShape.Cone,
                        new Vector2(c.Muzzle.x, c.Muzzle.z), new Vector2(c.AirRange, c.AirHalfAngle),
                        Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, Mathf.Max(0, fireAt - seconds)));
                }
                // Điểm rơi chỉ lộ khi marker đã hiện trong lúc đạn bay, không đọc mục tiêu bí mật trước đó.
                if (c.Mount.Kind == CannonKind.Fire && c.Flying)
                {
                    var impactAt = fireAt + FlightSeconds(c.Muzzle, c.Aim, hazards.FireLaunchAngle, balance.Gravity);
                    warnings.Add(new BotHazardWarning(BotAwareness.Cannons | BotAwareness.Blasts,
                        BotHazardShape.Circle, new Vector2(c.Aim.x, c.Aim.z), new Vector2(BlastRadius, 0),
                        0, Mathf.Max(0, impactAt - seconds)));
                }
                if (c.PatchUntilTick > playingTicks)
                    warnings.Add(new BotHazardWarning(BotAwareness.BurningPatches, BotHazardShape.Circle,
                        new Vector2(c.PatchCentre.x, c.PatchCentre.z), new Vector2(PatchRadius, 0), 0, 0));
            }
        }

        public void StepOnHost(int playingTicks, uint hostTick, float dt)
        {
            var lead = Mathf.RoundToInt(hazards.CannonTelegraphSeconds / dt);
            if (fishAirIndices.Count > 0)
            {
                // shortcut: Chaos gusts keep one per base period through Overdrive; speed them up if playtest asks.
                var gustPeriod = chaosPeriod ? period : 2f * stagger;
                var fireTick = FireTick(0, fishAirShot, gustPeriod, stagger, dt, firstShotDelay + stagger);
                if (playingTicks == fireTick - lead)
                {
                    var previous = fishAirIndices.IndexOf(lastFishAir);
                    var slot = fishRandom.Next(fishAirIndices.Count - (previous >= 0 ? 1 : 0));
                    if (previous >= 0 && slot >= previous) slot++;
                    lastFishAir = fishAirIndices[slot];
                    var air = cannons[lastFishAir];
                    var axis = Flat(transform.position - air.Muzzle).normalized;
                    LockAim(lastFishAir, air.Muzzle + axis * air.AirRange, fireTick, hostTick + (uint)lead);
                }
                if (playingTicks == fireTick) fishAirShot++;
            }
            var overdriveTick = Mathf.RoundToInt(balance.OverdriveStartSeconds / dt);
            for (var i = 0; i < cannons.Count; i++)
            {
                var c = cannons[i];
                // Fish gusts are scheduled by the random pick above; only their release is handled here.
                if (UsesFishRotation || fishRules && c.Mount.Kind == CannonKind.Air)
                {
                    var next = FireTick(i, c.Shot, period, stagger, dt, firstShotDelay);
                    if (c.Mount.Kind == CannonKind.Fire && c.FireTick != next && playingTicks >= next - lead)
                    {
                        LockAim(i, PickTarget(c, playingTicks * dt), next, hostTick + (uint)(next - playingTicks));
                    }

                    if (playingTicks == c.FireTick)
                    {
                        c.Shot++;
                        c.LastFireTick = c.FireTick;
                        sink?.Publish(new HazardEvent(sink.NextEventId(), hostTick, HazardEventKind.CannonFire, i, c.Aim));
                        if (c.Mount.Kind == CannonKind.Fire) Launch(c);
                    }
                }
                else
                {
                    if (c.NextFireTick < 0)
                        c.NextFireTick = FireTick(i, c.Shot, period, hazards.CannonStaggerSeconds, dt);
                    if (!c.OverdriveStarted && playingTicks >= overdriveTick)
                    {
                        c.OverdriveStarted = true;
                        // Only reschedule if the next shot has not already locked its telegraph aim.
                        if (c.FireTick != c.NextFireTick)
                        {
                            if (!chaosPeriod)
                            {
                                c.NextFireTick = overdriveTick + Mathf.RoundToInt(
                                    (hazards.OverdriveCannonPeriodSeconds + hazards.OverdriveCannonStaggerSeconds * i) / dt);
                            }
                            else if (c.LastFireTick >= 0)
                            {
                                var odPeriod = Mathf.RoundToInt(hazards.OverdriveCannonChaosPeriodSeconds / dt);
                                c.NextFireTick = Mathf.Max(playingTicks + lead, Mathf.Min(c.NextFireTick, c.LastFireTick + odPeriod));
                            }
                        }
                    }

                    var next = c.NextFireTick;
                    if (c.FireTick != next && playingTicks >= next - lead)
                    {
                        var aim = c.Mount.Kind == CannonKind.Air
                            ? c.Muzzle + SweepDirection(c, playingTicks * dt) * c.AirRange
                            : PickTarget(c, playingTicks * dt);
                        LockAim(i, aim, next, hostTick + (uint)(next - playingTicks));
                    }

                    if (playingTicks == c.FireTick)
                    {
                        c.Shot++;
                        c.LastFireTick = c.FireTick;
                        if (c.OverdriveStarted)
                        {
                            var odPeriod = chaosPeriod ? hazards.OverdriveCannonChaosPeriodSeconds : hazards.OverdriveCannonPeriodSeconds;
                            c.NextFireTick = c.LastFireTick + Mathf.RoundToInt(odPeriod / dt);
                        }
                        else
                        {
                            c.NextFireTick = FireTick(i, c.Shot, period, hazards.CannonStaggerSeconds, dt);
                        }
                        sink?.Publish(new HazardEvent(sink.NextEventId(), hostTick, HazardEventKind.CannonFire, i, c.Aim));
                        if (c.Mount.Kind == CannonKind.Fire) Launch(c);
                    }
                }

                if (fighters != null)
                {
                    if (c.Mount.Kind == CannonKind.Air) Gust(c, playingTicks, dt);
                    else Fireball(c, playingTicks, dt);
                }
            }
            ShowAt(playingTicks * dt);
        }

        private float stopSeconds = float.PositiveInfinity;

        /// <summary>Host: no shot that would not be completely over by <paramref name="seconds"/> is started.</summary>
        public void StopAt(float seconds) => stopSeconds = seconds;
        public float StopSeconds => stopSeconds;

        private void LockAim(int index, Vector3 aim, int fireTick, uint hostFireTick)
        {
            var c = cannons[index];
            var lasts = c.Mount.Kind == CannonKind.Air ? hazards.AirGustSeconds
                : FlightSeconds(c.Muzzle, aim, hazards.FireLaunchAngle, balance.Gravity) + hazards.PatchSeconds;
            // Nothing is telegraphed or fired: clients never hear of the shot either.
            if (fireTick * Time.fixedDeltaTime + lasts > stopSeconds) return;
            ApplyAim(index, aim, fireTick);
            sink?.Publish(new HazardEvent(sink.NextEventId(), hostFireTick, HazardEventKind.CannonAim, index, aim));
        }

        /// <summary>Clients: a shot heard from the host (fire tick in playing ticks).</summary>
        public void ApplyAim(int cannon, Vector3 aim, int fireTick)
        {
            if (cannon < 0 || cannon >= cannons.Count) return;
            cannons[cannon].Aim = aim;
            cannons[cannon].FireTick = fireTick;
        }

        private void Gust(Cannon c, int tick, float dt)
        {
            var gustTicks = Mathf.RoundToInt(hazards.AirGustSeconds / dt);
            if (c.FireTick < 0 || tick < c.FireTick || tick >= c.FireTick + gustTicks) return;
            var axis = Flat(c.Aim - c.Muzzle).normalized;
            foreach (var id in fighters.FighterIds)
            {
                var to = Flat(fighters.GetPosition(id) - c.Muzzle);
                var d = to.magnitude;
                if (d > c.AirRange || Vector3.Angle(axis, to) > c.AirHalfAngle) continue;
                var distance = Mathf.Max(0f, d - c.RimOffset);
                var forceMultiplier = fishRules ? 3f : 1f;
                var j = GustForce(distance, hazards, c.AirRange - c.RimOffset) * forceMultiplier * dt;
                fighters.AddImpulse(id, axis * j);
            }
        }

        private void Launch(Cannon c)
        {
            c.Flying = true;
            c.BallPosition = c.Muzzle;
            c.BallVelocity = LaunchVelocity(c.Muzzle, c.Aim, hazards.FireLaunchAngle, balance.Gravity);
        }

        private void Fireball(Cannon c, int tick, float dt)
        {
            if (c.Flying)
            {
                c.BallVelocity += Vector3.down * (balance.Gravity * dt);
                c.BallPosition += c.BallVelocity * dt;
                if (c.BallPosition.y <= c.Aim.y)
                {
                    c.Flying = false;
                    // The fish cannon warns at the analytic landing point, independent of fixed-step drift.
                    if (c.Mount.Mouth != null) c.BallPosition = c.Aim;
                    Blast(c.BallPosition);
                    c.PatchCentre = new Vector3(c.BallPosition.x, c.Aim.y, c.BallPosition.z);
                    c.PatchUntilTick = tick + Mathf.RoundToInt(hazards.PatchSeconds / dt);
                    c.PatchTicks.Clear();
                }
            }

            if (tick >= c.PatchUntilTick) return;
            var hopTicks = Mathf.Max(1, Mathf.RoundToInt(hazards.PatchHopIntervalSeconds / dt));
            foreach (var id in fighters.FighterIds)
            {
                if (Flat(fighters.GetPosition(id) - c.PatchCentre).magnitude > PatchRadius)
                {
                    c.PatchTicks.Remove(id);
                    continue;
                }
                c.PatchTicks.TryGetValue(id, out var inside);
                c.PatchTicks[id] = ++inside;
                if (inside % hopTicks == 0)
                {
                    var angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                    var nudge = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * hazards.PatchHopHorizontalSpeed;
                    fighters.ApplyHotFootHop(id, nudge, hazards.PatchHopVerticalSpeed);
                }
            }
        }

        private void Blast(Vector3 at)
        {
            foreach (var id in fighters.FighterIds)
            {
                var offset = Flat(fighters.GetPosition(id) - at);
                var d = offset.magnitude;
                if (d > BlastRadius) continue;
                var impulse = fishRules
                    ? BlastDirection(offset, hazards.BlastUpShare) * 135f
                    : BlastImpulse(offset, hazards);
                fighters.AddImpulse(id, impulse);
            }
        }

        private Vector3 PickTarget(Cannon c, float t)
        {
            var sweep = SweepDirection(c, t);
            var best = float.PositiveInfinity;
            var bestId = ulong.MaxValue;
            var target = c.Muzzle + sweep * hazards.FireFallbackRange;
            if (fishRules)
                target = c.Muzzle - sweep * Vector3.Dot(Flat(c.Muzzle - transform.position), sweep);
            if (fighters != null)
                foreach (var id in fighters.FighterIds)
                {
                    var p = fighters.GetPosition(id);
                    var to = Flat(p - c.Muzzle);
                    if (fishRules && Flat(p - transform.position).sqrMagnitude > fishArenaRadius * fishArenaRadius)
                        continue;
                    var distance = to.magnitude - c.RimOffset;
                    if (distance < hazards.FireMinRange || distance > hazards.FireMaxRange) continue;
                    var offLine = Vector3.Cross(sweep, to).magnitude;
                    // Ties go to the lower fighter id, so the choice is deterministic on the host.
                    if (offLine < best || Mathf.Approximately(offLine, best) && id < bestId)
                    {
                        best = offLine;
                        bestId = id;
                        target = p;
                    }
                }
            return new Vector3(target.x, transform.position.y, target.z);
        }

        public void ShowAt(float t)
        {
            var dt = Time.fixedDeltaTime;
            foreach (var c in cannons)
            {
                var fireAt = c.FireTick * dt;
                var locked = c.FireTick >= 0 && t >= fireAt - hazards.CannonTelegraphSeconds;
                var telegraph = locked && t < fireAt;
                var gusting = c.Mount.Kind == CannonKind.Air && locked && t >= fireAt && t < fireAt + hazards.AirGustSeconds;
                var dir = locked && (telegraph || gusting) ? Flat(c.Aim - c.Muzzle).normalized : SweepDirection(c, t);
                if (c.Mount.Kind == CannonKind.Fire && locked && t >= fireAt) dir = Flat(c.Aim - c.Muzzle).normalized;
                if (c.SharedNozzle != null)
                {
                    var air = c.Mount.Kind == CannonKind.Air ? c : c.SharedNozzle;
                    var airFireAt = air.FireTick * dt;
                    var showAir = air.FireTick >= 0 && t >= airFireAt - hazards.CannonTelegraphSeconds
                        && t < airFireAt + hazards.AirGustSeconds;
                    c.Barrel.gameObject.SetActive(c.Mount.Kind == CannonKind.Air ? showAir : !showAir);
                }
                c.Barrel.rotation = Quaternion.LookRotation(dir);
                c.BarrelRenderer.material.color = telegraph ? TelegraphColors.Amber : IdleTint(c);

                if (c.Cone != null)
                {
                    c.Cone.enabled = telegraph || gusting;
                    if (c.Wind != null) ShowWind(c, gusting, t - fireAt);
                    c.Cone.transform.SetPositionAndRotation(new Vector3(c.Muzzle.x, transform.position.y + 0.02f, c.Muzzle.z),
                        Quaternion.LookRotation(dir));
                }
                if (c.Marker == null) continue;
                var flight = FlightSeconds(c.Muzzle, c.Aim, hazards.FireLaunchAngle, balance.Gravity);
                var inFlight = locked && t >= fireAt && t < fireAt + flight;
                var burning = locked && t >= fireAt + flight && t < fireAt + flight + hazards.PatchSeconds;
                var impactFlash = c.Mount.Mouth != null && burning && t < fireAt + flight + FishBlastFlashSeconds;
                var markerVisible = impactFlash || inFlight && RingDrop.BlinkOn(t - fireAt, hazards.TelegraphBlinkHz);
                c.Marker.enabled = markerVisible;
                foreach (var bar in c.Marker.GetComponentsInChildren<Renderer>())
                    if (bar != c.Marker) bar.enabled = markerVisible;
                c.Marker.transform.position = c.Aim + Vector3.up * 0.03f;
                c.Patch.enabled = burning && !impactFlash;
                c.Patch.transform.position = c.Aim + Vector3.up * 0.02f;
                c.Ball.enabled = inFlight;
                if (inFlight)
                {
                    var v = LaunchVelocity(c.Muzzle, c.Aim, hazards.FireLaunchAngle, balance.Gravity);
                    var tau = t - fireAt;
                    var ballPosition = c.Muzzle + v * tau + 0.5f * balance.Gravity * tau * tau * Vector3.down;
                    if (c.Mount.Mouth != null)
                    {
                        var growth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tau / 0.25f));
                        var size = Mathf.Lerp(0.6f, hazards.FishBallDiameter, growth);
                        c.Ball.transform.localScale = Vector3.one * size;
                        ballPosition.y = Mathf.Max(ballPosition.y, c.Aim.y + size * 0.5f);
                    }
                    c.Ball.transform.position = ballPosition;
                }
            }
        }

        private Vector3 SweepDirection(Cannon c, float t)
        {
            if (fishRules && c.Mount.Kind == CannonKind.Air)
                return Flat(transform.position - c.Muzzle).normalized;
            var home = -Compass(c.Mount.AngleDegrees);
            var yaw = SweepOffset(t, hazards);
            if (fishRules)
            {
                var radius = Flat(c.Muzzle - transform.position).magnitude;
                var limit = Mathf.Asin(Mathf.Clamp01(fishArenaRadius * 0.55f / radius)) * Mathf.Rad2Deg;
                yaw *= Mathf.Min(1f, limit / hazards.CannonSweepDegrees);
            }
            return Quaternion.Euler(0f, yaw, 0f) * home;
        }

        private static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        public static Vector3 Compass(float degrees)
        {
            var a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>Triangle wave: 0 → +A → −A → 0 at the sweep rate (A = 60°, 30°/s: an 8 s cycle).</summary>
        public static float SweepOffset(float t, HazardProfile h)
        {
            var a = h.CannonSweepDegrees;
            var cycle = 4f * a / h.CannonSweepDegreesPerSecond;
            var x = Mathf.Repeat(t, cycle) / cycle; // 0..1
            return x < 0.25f ? 4f * a * x : x < 0.75f ? a - 4f * a * (x - 0.25f) : -a + 4f * a * (x - 0.75f);
        }

        /// <summary>Playing tick of shot <paramref name="shot"/> of cannon <paramref name="index"/>: opening delay, repeat period and mount stagger.</summary>
        public static int FireTick(int index, int shot, float period, float stagger, float dt, float? firstShotDelay = null) =>
            Mathf.RoundToInt(((firstShotDelay ?? period) + period * shot + stagger * index) / dt);

        /// <summary>F(d) = F₀ · (1 − d/L) (v1.5).</summary>
        public static float GustForce(float distance, HazardProfile h, float range = 0f) =>
            h.AirForce * Mathf.Max(0f, 1f - distance / (range > 0f ? range : h.AirRange));

        /// <summary>J(d) = J₀ · (1 − d/R_b), outward with a 30% upward share (v1.5).</summary>
        public static Vector3 BlastImpulse(Vector3 offsetFromBlast, HazardProfile h, float radius = 0f)
        {
            var flat = Flat(offsetFromBlast);
            var d = flat.magnitude;
            var dir = BlastDirection(flat, h.BlastUpShare);
            return dir * (h.BlastImpulse * Mathf.Max(0f, 1f - d / (radius > 0f ? radius : h.BlastRadius)));
        }

        private static Vector3 BlastDirection(Vector3 flatOffset, float upShare)
        {
            var outward = flatOffset.sqrMagnitude > 1e-8f ? flatOffset.normalized : Vector3.zero;
            return (outward + Vector3.up * upShare).normalized;
        }

        /// <summary>v₀ = √(g·d² / (2cos²θ·(d·tanθ − Δh))) toward the target (GDD 6.5).</summary>
        public static Vector3 LaunchVelocity(Vector3 from, Vector3 to, float angleDegrees, float gravity)
        {
            var flat = Flat(to - from);
            var d = flat.magnitude;
            var dh = to.y - from.y;
            var theta = angleDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(theta);
            var v0 = Mathf.Sqrt(gravity * d * d / (2f * cos * cos * (d * Mathf.Tan(theta) - dh)));
            return flat.normalized * (v0 * cos) + Vector3.up * (v0 * Mathf.Sin(theta));
        }

        /// <summary>t = d / (v₀·cosθ).</summary>
        public static float FlightSeconds(Vector3 from, Vector3 to, float angleDegrees, float gravity)
        {
            var v = LaunchVelocity(from, to, angleDegrees, gravity);
            var horizontal = Flat(v).magnitude;
            return horizontal > 0f ? Flat(to - from).magnitude / horizontal : 0f;
        }
    }
}
