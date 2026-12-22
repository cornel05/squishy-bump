using System;
using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SquishyBump.Hazards
{
    /// <summary>Sàn H06. Chỉ host chọn ô và bật collider; client trình bày sự kiện tin cậy.</summary>
    public sealed class IceTiles : MonoBehaviour, IHazard, IBotHazardHints
    {
        [SerializeField] private IceProfile profile;
        [SerializeField] private BalanceProfile balance;
        [SerializeField] private HazardProfile hazards;
        [SerializeField] private Material tileMaterial;
        [SerializeField] private bool chaos;
        private IceField field;
        private IFighterPhysics fighters;
        private IGameEventSink sink;
        private Mesh mesh;
        private PhysicsMaterial friction;
        private Material material, lineMaterial;
        private MeshCollider[] floors;
        private Transform[] visuals;
        private Renderer[] renderers;
        private LineRenderer[] cracks;
        private IceStage[] visibleStages;
        private float[] started;
        // Giữ chuyển trạng thái qua các chu kỳ: client có thể render trước event mới nhất.
        // Lịch sử chỉ sống trong một match (tối đa 150 s), không tích lũy qua session.
        private List<(IceStage Stage, float At)>[] clientTransitions;
        private MaterialPropertyBlock tint;
        private int playingTick;
        private RingDrop ringDrop;
        // Second at which each tile's ring drops (+∞ for the centre that never drops), and the cells the art left empty.
        private float[] ringDropAt;
        private bool[] artHoles;
        /// <summary>L4 is ice; Chaos Core (L5) has the normal floor grip.</summary>
        public bool IsIce => !chaos;
        public IceField Field => field;
        public int TileCount => floors?.Length ?? 0;
        public float TilePitch => transform.TransformVector(Vector3.right * profile.FlatToFlat).magnitude;
        public Collider TileCollider(int index) => floors[index];
        public bool IsPermanentHole(int index) => field.Stage(index) == IceStage.PermanentHole;
        public void MarkPermanentHole(int index)
        {
            field.MarkPermanentHole(index);
            artHoles[index] = true;
            renderers[index].enabled = false;
            cracks[index].enabled = false;
        }
        /// <summary>
        /// H01 on top of the falling tiles. Bands are circles about <paramref name="center"/>, <paramref name="radius"/>/4 wide
        /// like L1 and L3; a tile belongs to the band holding its centre (the outermost band also takes every tile
        /// beyond <paramref name="radius"/>), so a bumpy rim still drops outside-in. Tiles near the centre never drop.
        /// </summary>
        public RingDrop CreateRingDrop(Scene scene, Vector3 center, float radius, IReadOnlyList<float> dropSeconds)
        {
            var go = new GameObject("Ice Ring Drop");
            go.SetActive(false);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = center;
            var width = radius / balance.RingDropSeconds.Count;
            ringDrop = go.AddComponent<RingDrop>();
            ringDrop.Configure(balance, hazards, radius, width, dropSeconds);
            go.SetActive(true);
            // Like L3: the last two drops of the schedule are fought without cannon fire.
            foreach (var root in scene.GetRootGameObjects())
                foreach (var cannons in root.GetComponentsInChildren<Cannons>())
                    cannons.StopAt(ringDrop.DropSeconds(ringDrop.BandCount - 2));
            ringDropAt = new float[TileCount];
            for (var i = 0; i < TileCount; i++)
            {
                var offset = TileCenter(i) - center;
                var band = Mathf.Max(0, Mathf.FloorToInt((radius - new Vector2(offset.x, offset.z).magnitude) / width));
                ringDropAt[i] = band < dropSeconds.Count ? dropSeconds[band] : float.PositiveInfinity;
            }
            return ringDrop;
        }

        private bool RingFell(int index, float seconds) => ringDropAt != null && seconds >= ringDropAt[index];

        public Vector3 TileCenter(int index)
        {
            var h = field.Cells[index];
            return transform.TransformPoint(new Vector3(profile.FlatToFlat * (h.Q + h.R * 0.5f), 0,
                profile.FlatToFlat * Mathf.Sqrt(3f) * 0.5f * h.R));
        }

        public void Configure(IceProfile ice, BalanceProfile physics, HazardProfile telegraphs, Material surface, bool isChaos = false)
        { profile = ice; balance = physics; hazards = telegraphs; tileMaterial = surface; chaos = isChaos; }

        private void Awake()
        {
            tint = new MaterialPropertyBlock();
            if (profile == null || balance == null || hazards == null)
                throw new InvalidOperationException("IceTiles requires IceProfile, BalanceProfile and HazardProfile.");
            field = new IceField(IceRules.FromProfile(profile, Time.fixedDeltaTime, chaos), 0);
            field.Changed += OnChanged;
            mesh = HexPrism(profile.FlatToFlat, profile.Thickness);
            var mu = IsIce ? balance.IceFriction : balance.FloorFriction;
            friction = new PhysicsMaterial("H06 tile μ") { dynamicFriction = mu,
                staticFriction = mu, frictionCombine = PhysicsMaterialCombine.Minimum };
            material = tileMaterial != null ? new Material(tileMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            // URP/Unlit is stripped from the player (Shader.Find → null aborted Awake: no floor); Sprites/Default ships, like RingDrop.
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            artHoles = new bool[field.Count]; floors = new MeshCollider[field.Count]; visuals = new Transform[field.Count];
            renderers = new Renderer[field.Count]; cracks = new LineRenderer[field.Count];
            visibleStages = new IceStage[field.Count]; started = new float[field.Count];
            clientTransitions = new List<(IceStage Stage, float At)>[field.Count];
            for (var i = 0; i < field.Count; i++)
            {
                clientTransitions[i] = new List<(IceStage Stage, float At)>();
                var tile = new GameObject($"Ice {i} ({field.Cells[i].Q},{field.Cells[i].R})");
                tile.transform.SetParent(transform, false); tile.transform.position = TileCenter(i);
                floors[i] = tile.AddComponent<MeshCollider>(); floors[i].sharedMesh = mesh; floors[i].sharedMaterial = friction;
                var visual = new GameObject("Visual"); visual.transform.SetParent(tile.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderers[i] = visual.AddComponent<MeshRenderer>(); renderers[i].sharedMaterial = material; visuals[i] = visual.transform;
                var line = new GameObject("White crack warning"); line.transform.SetParent(visual.transform, false);
                cracks[i] = line.AddComponent<LineRenderer>(); cracks[i].sharedMaterial = lineMaterial;
                cracks[i].useWorldSpace = false; cracks[i].widthMultiplier = 0.035f;
                cracks[i].startColor = cracks[i].endColor = Color.white;
                cracks[i].positionCount = 7;
                var radius = profile.FlatToFlat / Mathf.Sqrt(3f) * 0.85f;
                // Ba nhánh trắng, khác hình với sàn nguyên và không phụ thuộc màu đỏ.
                cracks[i].SetPositions(new[] { Vector3.up * 0.015f,
                    new Vector3(radius, 0.015f, 0), Vector3.up * 0.015f,
                    new Vector3(-radius * 0.5f, 0.015f, radius * 0.8660254f), Vector3.up * 0.015f,
                    new Vector3(-radius * 0.5f, 0.015f, -radius * 0.8660254f), Vector3.up * 0.015f });
                cracks[i].enabled = false;
            }
            RenderAt(0);
        }

        public void SetSeed(uint seed)
        {
            if (playingTick != 0) throw new InvalidOperationException("Seed can only be set before GO.");
            var previous = field;
            previous.Changed -= OnChanged;
            field = new IceField(IceRules.FromProfile(profile, Time.fixedDeltaTime, chaos), seed);
            for (var i = 0; i < field.Count; i++)
                if (previous.Stage(i) == IceStage.PermanentHole) field.MarkPermanentHole(i);
            field.Changed += OnChanged;
        }
        public void Bind(IGameEventSink eventSink, IFighterPhysics physics)
        { sink = eventSink; fighters = physics; }
        public void CollectBotWarnings(List<BotHazardWarning> warnings, int playingTicks, float dt)
        {
            for (var i = 0; i < field.Count; i++)
            {
                var stage = field.Stage(i);
                // Permanent holes have no collider, so floor raycasts already see them; their hex may overlap real bricks.
                if (stage != IceStage.Cracking) continue;
                var center = TileCenter(i);
                var remaining = profile.CrackSeconds - (playingTicks - field.ChangedAt(i)) * dt;
                warnings.Add(new BotHazardWarning(BotAwareness.IceTiles, BotHazardShape.Hex,
                    new Vector2(center.x, center.z), new Vector2(profile.FlatToFlat, 0),
                    transform.eulerAngles.y, Mathf.Max(0, remaining)));
            }
        }
        private uint currentHostTick;
        public void StepOnHost(int ticks, uint hostTick, float dt)
        {
            if (fighters == null) return;
            playingTick = ticks; currentHostTick = hostTick;
            field.Step(ticks, StandingCount, Overlaps);
            if (ringDropAt != null)
            {
                var dropped = false;
                for (var i = 0; i < TileCount; i++)
                    if (RingFell(i, ticks * dt) && field.Stage(i) != IceStage.PermanentHole)
                    {
                        field.MarkRingDropped(i);
                        dropped = true;
                    }
                if (dropped) field.RestoreAfterRing(Overlaps);
            }
            RenderAt(ticks * dt);
        }
        private void OnChanged(int index, IceStage stage, int tick)
        {
            visibleStages[index] = stage; started[index] = tick * Time.fixedDeltaTime;
            floors[index].enabled = stage == IceStage.Solid || stage == IceStage.Cracking;
            if (sink == null) return;
            if (stage == IceStage.Cracking)
                sink.Publish(new HazardEvent(sink.NextEventId(), currentHostTick +
                    (uint)Mathf.RoundToInt(profile.CrackSeconds / Time.fixedDeltaTime), HazardEventKind.IceTileWarning, index));
            else if (stage == IceStage.Fading || stage == IceStage.Solid)
                sink.Publish(new HazardEvent(sink.NextEventId(), currentHostTick,
                    stage == IceStage.Fading ? HazardEventKind.IceTileFading : HazardEventKind.IceTileSolid, index));
        }
        private int StandingCount(int index)
        {
            var count = 0;
            foreach (var id in fighters.FighterIds)
            {
                var p = fighters.GetPosition(id);
                // Raycast xác nhận chính collider đang đỡ quả, không tính quả đang nhảy qua ô.
                if (UnityEngine.Physics.Raycast(p, Vector3.down, out var hit, profile.FlatToFlat,
                    ~(1 << LayerMask.NameToLayer("Fighter")), QueryTriggerInteraction.Ignore) && hit.collider == floors[index]) count++;
            }
            return count;
        }
        private bool Overlaps(int index)
        {
            var center = TileCenter(index);
            // Broadphase đủ bao hex prism; kiểm tra bằng collider thật của từng quả.
            var extent = new Vector3(profile.FlatToFlat / Mathf.Sqrt(3f), profile.Thickness * 0.5f,
                profile.FlatToFlat / Mathf.Sqrt(3f));
            return UnityEngine.Physics.OverlapBox(center + Vector3.down * profile.Thickness * 0.5f, extent,
                transform.rotation, 1 << LayerMask.NameToLayer("Fighter"), QueryTriggerInteraction.Ignore).Length > 0;
        }

        /// <summary>App đổi host tick sang thời gian từ GO. Không tự chọn ô hay tự cho ô đứng được trên client.</summary>
        public void ApplyEvent(HazardEvent e, float effectiveSeconds)
        {
            if (fighters != null || e.Index < 0 || e.Index >= TileCount) return;
            var i = e.Index;
            if (IsPermanentHole(i)) return;
            if (e.Kind == HazardEventKind.IceTileWarning)
            {
                clientTransitions[i].Add((IceStage.Cracking, effectiveSeconds - profile.CrackSeconds));
                clientTransitions[i].Add((IceStage.Fallen, effectiveSeconds));
            }
            else if (e.Kind == HazardEventKind.IceTileFading) clientTransitions[i].Add((IceStage.Fading, effectiveSeconds));
            else if (e.Kind == HazardEventKind.IceTileSolid) clientTransitions[i].Add((IceStage.Solid, effectiveSeconds));
        }
        public void ShowAt(float seconds)
        {
            if (fighters != null) return;
            for (var i = 0; i < TileCount; i++)
            {
                if (IsPermanentHole(i)) continue;
                var stage = IceStage.Solid; var at = 0f;
                foreach (var transition in clientTransitions[i])
                    if (seconds >= transition.At) { stage = transition.Stage; at = transition.At; }
                visibleStages[i] = stage; started[i] = at;
                // Client không mô phỏng vật lý, nhưng collider vẫn phản ánh đúng sàn để query trình bày.
                floors[i].enabled = (stage == IceStage.Solid || stage == IceStage.Cracking) && !RingFell(i, seconds);
            }
            RenderAt(seconds);
        }
        private void RenderAt(float seconds)
        {
            for (var i = 0; i < TileCount; i++)
            {
                if (artHoles[i] || IsPermanentHole(i) && !RingFell(i, seconds)) continue;
                var stage = visibleStages[i]; var begun = started[i];
                // A tile whose ring has dropped falls like any fallen tile and never comes back.
                if (RingFell(i, seconds)) { stage = IceStage.Fallen; begun = ringDropAt[i]; }
                var age = Mathf.Max(0, seconds - begun);
                var fallingY = -0.5f * balance.Gravity * age * age;
                renderers[i].enabled = stage != IceStage.Fallen || fallingY > balance.KillPlaneY;
                cracks[i].enabled = stage == IceStage.Cracking;
                cracks[i].transform.localScale = Vector3.one *
                    (stage == IceStage.Cracking ? Mathf.Lerp(0.1f, 1f, Mathf.Clamp01(age / profile.CrackSeconds)) : 1f);
                var shake = stage == IceStage.Cracking ? Mathf.Sin(age * 50f) * profile.ShakeMeters : 0;
                visuals[i].localPosition = new Vector3(shake, stage == IceStage.Fallen ? fallingY : 0, 0);
                visuals[i].localScale = Vector3.one * (stage == IceStage.Fading ? Mathf.Lerp(0.8f, 0.98f,
                    Mathf.Clamp01(age / profile.FadeSeconds)) : 1f);
                var color = stage == IceStage.Cracking && (int)(age * hazards.TelegraphBlinkHz * 2) % 2 == 0
                    ? TelegraphColors.Red : stage == IceStage.Fading ? Color.Lerp(new Color(0.12f, 0.2f, 0.3f),
                        new Color(0.45f, 0.7f, 0.8f), Mathf.Clamp01(age / profile.FadeSeconds)) : new Color(0.65f, 0.88f, 0.96f);
                if (stage == IceStage.Fading) color.a = Mathf.Lerp(0.1f, 0.7f, Mathf.Clamp01(age / profile.FadeSeconds));
                tint.SetColor("_BaseColor", color); renderers[i].SetPropertyBlock(tint);
            }
        }
        private static Mesh HexPrism(float width, float depth)
        {
            var vertices = new Vector3[14]; var triangles = new int[72]; var cursor = 0;
            vertices[0] = Vector3.zero; vertices[7] = Vector3.down * depth;
            for (var i = 0; i < 6; i++)
            {
                var angle = (30 + 60 * i) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * width / Mathf.Sqrt(3f), 0, Mathf.Sin(angle) * width / Mathf.Sqrt(3f));
                vertices[i + 8] = vertices[i + 1] + Vector3.down * depth;
            }
            for (var i = 0; i < 6; i++)
            {
                int a = i + 1, b = (i + 1) % 6 + 1;
                foreach (var v in new[] { 0, b, a, 7, a + 7, b + 7, a, b, a + 7, b, b + 7, a + 7 }) triangles[cursor++] = v;
            }
            var result = new Mesh { name = "H06 procedural hex prism", vertices = vertices, triangles = triangles };
            result.RecalculateNormals(); result.RecalculateBounds(); return result;
        }
        private void OnDestroy()
        { Destroy(mesh); Destroy(friction); Destroy(material); Destroy(lineMaterial); }
    }
}
