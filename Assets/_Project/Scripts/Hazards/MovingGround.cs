using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Hazards
{
    /// <summary>
    /// L2 Moving Ground: H02 turntable (radius 4 m, 20°/s -> 26°/s Overdrive, reverses every 15 s -> 11 s with a 2 s ramp,
    /// amber arrows 2 s before) and H07 obstacle ring (4–6.5 m, turning against it at 15°/s -> 19.5°/s, three boxes at 5.9 m).
    /// Builds its own floor from <see cref="HazardProfile"/>. Both rings are kinematic and report
    /// v_surface = ω × r_c so the motor's traction rule carries fruits. A box touching a fruit gives
    /// J_b = 60 N·s · normalize(t̂ + 0.5 r̂), once per 0.5 s per fruit and box.
    /// </summary>
    public sealed class MovingGround : MonoBehaviour, IHazard, IBotHazardHints
    {
        // Detection skin around a box: a fruit resting against it still counts as touching.
        private const float ContactSkinMeters = 0.05f;
        // Where the turning arrows sit on the disc, as a fraction of its radius.
        private const float ArrowRadiusFraction = 0.6f;

        [SerializeField] private BalanceProfile balance;
        [SerializeField] private HazardProfile hazards;
        [SerializeField] private Material turntableMaterial;
        [SerializeField] private Material ringMaterial;
        [SerializeField] private Material boxMaterial;
        [SerializeField] private Color arrowColor = new(0.95f, 0.90f, 0.72f, 0.85f);
        [SerializeField] private bool showFloorArrows;

        private Rigidbody turntable;
        private Rigidbody ring;
        private readonly List<BoxCollider> boxes = new();
        private readonly List<Renderer> arrows = new();
        private readonly List<Transform> arrowRoots = new();
        private Material arrowMaterial;
        private Material boxStripeMaterial;
        private readonly Dictionary<(int box, ulong fighter), int> lastHit = new();
        private readonly Collider[] overlaps = new Collider[16];
        private IGameEventSink sink;
        private IFighterPhysics fighters;
        private int announcedReversal;
        private RingDrop ringDrop;
        private bool fellOnce;

        public Rigidbody Turntable => turntable;
        public Rigidbody Ring => ring;
        public IReadOnlyList<BoxCollider> Boxes => boxes;
        public float Seconds { get; private set; }

        [SerializeField] private bool centerObstaclesOnRing;
        [SerializeField] private float obstacleStartAngle;

        public void ConfigureObstaclePlacement(float startAngle)
        {
            centerObstaclesOnRing = true;
            obstacleStartAngle = startAngle;
        }

        /// <summary>H01 on this floor: the boxes fall with the band they ride, the arrows with theirs.</summary>
        public void SetRingDrop(RingDrop drop) => ringDrop = drop;

        private float BandDropSeconds(float radius) => ringDrop.DropSeconds(Mathf.Clamp(
            Mathf.FloorToInt((ringDrop.OuterRadius - radius) / ringDrop.BandWidth), 0, ringDrop.BandCount - 1));

        public float ObstacleRadius => centerObstaclesOnRing
            ? (hazards.TurntableRadius + hazards.ObstacleRingOuterRadius) * 0.5f
            : hazards.ObstacleBoxRadius;

        public float ObstacleAngle(int index) => obstacleStartAngle + index * 360f / hazards.ObstacleBoxCount;

        private void Awake()
        {
            turntable = BuildDisc("Turntable", 0f, hazards.TurntableRadius, turntableMaterial);
            ring = BuildDisc("Obstacle Ring", hazards.TurntableRadius, hazards.ObstacleRingOuterRadius, ringMaterial);
            turntable.gameObject.AddComponent<SurfaceMotion>().Init(this, true);
            ring.gameObject.AddComponent<SurfaceMotion>().Init(this, false);

            var size = hazards.ObstacleBoxSize;
            for (var i = 0; i < hazards.ObstacleBoxCount; i++)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"Box {i}";
                box.transform.SetParent(ring.transform, false);
                var angle = ObstacleAngle(i);
                var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                box.transform.localPosition = dir * ObstacleRadius + Vector3.up * (size.y * 0.5f);
                box.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 90f, 0f);
                box.transform.localScale = new Vector3(size.x, size.y, size.z);
                if (boxMaterial != null) box.GetComponent<Renderer>().sharedMaterial = boxMaterial;
                boxes.Add(box.GetComponent<BoxCollider>());
                // GDD 7.2 / 12.5: an amber stripe on both faces along the ring (the leading face flips at reversal).
                boxStripeMaterial ??= CreateColorMaterial(boxMaterial, TelegraphColors.Amber);
                foreach (var side in new[] { -1f, 1f })
                {
                    var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(stripe.GetComponent<Collider>()); // visual only
                    stripe.transform.SetParent(box.transform, false);
                    stripe.transform.localPosition = new Vector3(side * 0.51f, 0.15f, 0f);
                    stripe.transform.localScale = new Vector3(0.02f, 0.3f, 1.01f);
                    stripe.GetComponent<Renderer>().sharedMaterial = boxStripeMaterial;
                }
            }

            arrowMaterial = new Material(Shader.Find("Sprites/Default")) { color = arrowColor };
            // Four sleek chevron arrows on the disc showing its turning direction.
            for (var i = 0; i < 4; i++)
            {
                var arrow = new GameObject($"Arrow {i}").transform;
                arrow.SetParent(turntable.transform, false);
                var dir = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                arrow.localPosition = dir * (hazards.TurntableRadius * ArrowRadiusFraction) + Vector3.up * 0.012f;
                arrow.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir));
                arrowRoots.Add(arrow);
                AddArrowPart(arrow, new Vector3(0.11f, 0.012f, 0.52f), new Vector3(-0.15f, 0f, -0.05f), Quaternion.Euler(0f, 35f, 0f));
                AddArrowPart(arrow, new Vector3(0.11f, 0.012f, 0.52f), new Vector3(0.15f, 0f, -0.05f), Quaternion.Euler(0f, -35f, 0f));
            }
            SetFloorArrowsVisible(showFloorArrows);
            Pose(0f);
        }

        public void SetFloorArrowsVisible(bool visible)
        {
            showFloorArrows = visible;
            foreach (var a in arrows)
                if (a != null) a.enabled = visible;
        }

        private void AddArrowPart(Transform arrow, Vector3 scale, Vector3 position, Quaternion rotation)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(part.GetComponent<Collider>()); // visual only
            part.transform.SetParent(arrow, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = arrowMaterial;
            arrows.Add(renderer);
        }

        private static Material CreateColorMaterial(Material template, Color color)
        {
            var mat = template != null
                ? new Material(template)
                : new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }

        private void OnDestroy()
        {
            if (arrowMaterial != null) Destroy(arrowMaterial);
            if (boxStripeMaterial != null) Destroy(boxStripeMaterial);
        }

        private Rigidbody BuildDisc(string name, float inner, float outer, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(Rigidbody));
            go.transform.SetParent(transform, false);
            var mesh = AnnulusMesh.Build(inner, outer, 64);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
            if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
            var body = go.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            return body;
        }

        public void Bind(IGameEventSink eventSink, IFighterPhysics fighterPhysics)
        {
            sink = eventSink;
            fighters = fighterPhysics;
        }

        private float OverdriveStartSeconds => balance != null ? balance.OverdriveStartSeconds : 105f;

        public void CollectBotWarnings(List<BotHazardWarning> warnings, int playingTicks, float dt)
        {
            var t = playingTicks * dt;
            var od = OverdriveStartSeconds;
            if (InReversalWarning(t, hazards, od))
            {
                var next = NextReversalSeconds(t, hazards, od);
                warnings.Add(new BotHazardWarning(BotAwareness.TurntableReversal, BotHazardShape.Circle,
                    new Vector2(transform.position.x, transform.position.z), new Vector2(hazards.TurntableRadius, 0),
                    0, next - t));
            }
            foreach (var box in boxes)
            {
                if (!box.enabled) continue; // fell with its ring band
                var center = box.transform.TransformPoint(box.center);
                var size = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f;
                var top = box.bounds.max.y - transform.position.y; // art-fitted boxes can be taller than the jump apex
                warnings.Add(new BotHazardWarning(BotAwareness.ObstacleBoxes, BotHazardShape.Box,
                    new Vector2(center.x, center.z), new Vector2(size.x, size.z), box.transform.eulerAngles.y, 0, top));
                // D5 có TimeToImpact: dự đoán 1 s từ chuyển động hộp đang nhìn thấy, không đọc lịch chưa cảnh báo.
                var futureAngle = RingAngle(t + 1f, hazards, od);
                var future = transform.TransformPoint(Quaternion.Euler(0, futureAngle, 0) * box.transform.localPosition);
                warnings.Add(new BotHazardWarning(BotAwareness.TimeToImpact, BotHazardShape.Box,
                    new Vector2(future.x, future.z), new Vector2(size.x, size.z),
                    transform.eulerAngles.y + futureAngle + box.transform.localEulerAngles.y, 1f, top));
            }
        }

        public void StepOnHost(int playingTicks, uint hostTick, float dt)
        {
            var t = playingTicks * dt;
            var od = OverdriveStartSeconds;
            Pose(t);

            // Announce each reversal when its warning starts, carrying the tick the reversal begins.
            var next = announcedReversal + 1;
            var reversalSeconds = ReversalTimeAtIndex(next, hazards, od);
            var reversalTick = Mathf.RoundToInt(reversalSeconds / dt);
            if (sink != null && playingTicks >= reversalTick - Mathf.RoundToInt(hazards.TurntableWarningSeconds / dt))
            {
                announcedReversal = next;
                sink.Publish(new HazardEvent(sink.NextEventId(), hostTick + (uint)(reversalTick - playingTicks),
                    HazardEventKind.TurntableReversal, 0, default, next % 2 == 0 ? 1 : -1));
            }

            if (fighters != null) HitFighters(playingTicks, dt);
        }

        public void ShowAt(float playingSeconds) => Pose(playingSeconds);

        private void Pose(float t)
        {
            Seconds = t;
            var od = OverdriveStartSeconds;
            var rotation = transform.rotation;
            turntable.MoveRotation(rotation * Quaternion.Euler(0f, TurntableAngle(t, hazards, od), 0f));
            ring.MoveRotation(rotation * Quaternion.Euler(0f, RingAngle(t, hazards, od), 0f));
            var warning = InReversalWarning(t, hazards, od);
            if (arrowMaterial != null) arrowMaterial.color = warning ? TelegraphColors.Amber : arrowColor;
            // Arrows point along the current turning direction.
            var backwards = TurntableDegreesPerSecond(t, hazards, od) < 0f;
            for (var i = 0; i < arrowRoots.Count; i++)
            {
                var dir = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                var travel = Vector3.Cross(Vector3.up, dir) * (backwards ? -1f : 1f);
                arrowRoots[i].localRotation = Quaternion.LookRotation(travel);
            }
            if (ringDrop != null) PoseFall(t);
        }

        private void PoseFall(float t)
        {
            var arrowsGone = t >= BandDropSeconds(hazards.TurntableRadius * ArrowRadiusFraction);
            foreach (var root in arrowRoots) root.gameObject.SetActive(!arrowsGone);

            var fall = t - BandDropSeconds(ObstacleRadius);
            if (fall <= 0f && !fellOnce) return;
            fellOnce = fall > 0f;
            var drop = fall > 0f ? 0.5f * balance.Gravity * fall * fall : 0f;
            foreach (var box in boxes)
            {
                var at = box.transform.localPosition;
                var y = hazards.ObstacleBoxSize.y * 0.5f - drop;
                box.transform.localPosition = new Vector3(at.x, y, at.z);
                box.enabled = fall <= 0f;
                box.gameObject.SetActive(y > balance.KillPlaneY);
            }
        }

        private void HitFighters(int tick, float dt)
        {
            var lockout = Mathf.RoundToInt(hazards.ObstacleRehitSeconds / dt);
            var omega = RingDegreesPerSecond(Seconds, hazards, OverdriveStartSeconds);
            for (var b = 0; b < boxes.Count; b++)
            {
                var box = boxes[b];
                if (!box.enabled) continue;
                var t = box.transform;
                var half = Vector3.Scale(t.lossyScale, box.size) * 0.5f + Vector3.one * ContactSkinMeters;
                var count = UnityEngine.Physics.OverlapBoxNonAlloc(t.position, half, overlaps, t.rotation, ~0,
                    QueryTriggerInteraction.Ignore);
                for (var i = 0; i < count; i++)
                {
                    if (!fighters.TryGetFighter(overlaps[i], out var id)) continue;
                    if (lastHit.TryGetValue((b, id), out var at) && tick - at < lockout) continue;
                    lastHit[(b, id)] = tick;
                    var radial = t.position - transform.position;
                    var j = BoxImpulse(radial, omega, hazards);
                    fighters.AddImpulse(id, j);
                }
            }
        }

        /// <summary>J_b = J · normalize(t̂ + k·r̂), t̂ the box's travel direction (v1.5).</summary>
        public static Vector3 BoxImpulse(Vector3 radialFromCentre, float ringDegreesPerSecond, HazardProfile hazards)
        {
            var r = new Vector3(radialFromCentre.x, 0f, radialFromCentre.z).normalized;
            // Positive yaw rate turns clockwise seen from above: travel = ŷ × r̂ · sign(ω) in Unity's left-handed frame.
            var travel = Vector3.Cross(Vector3.up, r) * Mathf.Sign(ringDegreesPerSecond);
            return hazards.ObstacleImpulse * (travel + hazards.ObstacleRadialShare * r).normalized;
        }

        private static int PreOverdriveReversalCount(HazardProfile h, float overdriveStartSeconds) =>
            Mathf.RoundToInt(overdriveStartSeconds / h.TurntableReversalSeconds);

        private static float ReversalTimeAtIndex(int index, HazardProfile h, float overdriveStartSeconds)
        {
            var preCount = PreOverdriveReversalCount(h, overdriveStartSeconds);
            return index <= preCount
                ? index * h.TurntableReversalSeconds
                : overdriveStartSeconds + (index - preCount) * h.OverdriveTurntableReversalSeconds;
        }

        private static float NextReversalSeconds(float t, HazardProfile h, float overdriveStartSeconds)
        {
            if (t < overdriveStartSeconds)
                return (Mathf.FloorToInt(t / h.TurntableReversalSeconds) + 1) * h.TurntableReversalSeconds;
            var tau = t - overdriveStartSeconds;
            return overdriveStartSeconds + (Mathf.FloorToInt(tau / h.OverdriveTurntableReversalSeconds) + 1) * h.OverdriveTurntableReversalSeconds;
        }

        /// <summary>Turntable yaw rate: +ω, reversing every period with a linear ramp; speeds up at Overdrive.</summary>
        public static float TurntableDegreesPerSecond(float t, HazardProfile h, float overdriveStartSeconds = 105f)
        {
            var w = h.TurntableDegreesPerSecond;
            var ramp = h.TurntableRampSeconds;
            if (t < overdriveStartSeconds)
            {
                var k = Mathf.FloorToInt(t / h.TurntableReversalSeconds);
                var sign = k % 2 == 0 ? 1f : -1f;
                var into = t - k * h.TurntableReversalSeconds;
                if (k == 0 || into >= ramp) return sign * w;
                return Mathf.Lerp(-sign * w, sign * w, into / ramp);
            }

            var preCount = PreOverdriveReversalCount(h, overdriveStartSeconds);
            var wOd = h.OverdriveTurntableDegreesPerSecond;
            var pOd = h.OverdriveTurntableReversalSeconds;
            var tau = t - overdriveStartSeconds;
            var kOd = Mathf.FloorToInt(tau / pOd);
            var signOd = (preCount + kOd) % 2 == 0 ? 1f : -1f;
            var intoOd = tau - kOd * pOd;
            if (intoOd >= ramp) return signOd * wOd;
            var prevRate = kOd == 0 ? (preCount % 2 == 0 ? -w : w) : -signOd * wOd;
            return Mathf.Lerp(prevRate, signOd * wOd, intoOd / ramp);
        }

        /// <summary>Integral of the yaw rate across pre-overdrive and overdrive intervals.</summary>
        public static float TurntableAngle(float t, HazardProfile h, float overdriveStartSeconds = 105f)
        {
            var w = h.TurntableDegreesPerSecond;
            var period = h.TurntableReversalSeconds;
            var ramp = h.TurntableRampSeconds;
            if (t <= overdriveStartSeconds)
                return PreOverdriveAngle(t, w, period, ramp);

            var baseAngle = PreOverdriveAngle(overdriveStartSeconds, w, period, ramp);
            var preCount = PreOverdriveReversalCount(h, overdriveStartSeconds);
            var wOd = h.OverdriveTurntableDegreesPerSecond;
            var pOd = h.OverdriveTurntableReversalSeconds;
            var tau = t - overdriveStartSeconds;
            var kOd = Mathf.FloorToInt(tau / pOd);
            var angle = baseAngle;
            for (var j = 0; j < kOd; j++)
            {
                var s = (preCount + j) % 2 == 0 ? 1f : -1f;
                var prev = j == 0 ? (preCount % 2 == 0 ? -w : w) : -s * wOd;
                angle += 0.5f * (prev + s * wOd) * ramp + s * wOd * (pOd - ramp);
            }
            var sign = (preCount + kOd) % 2 == 0 ? 1f : -1f;
            var prevRate = kOd == 0 ? (preCount % 2 == 0 ? -w : w) : -sign * wOd;
            var into = tau - kOd * pOd;
            if (into < ramp)
                return angle + prevRate * into + 0.5f * (sign * wOd - prevRate) * into * into / ramp;
            return angle + 0.5f * (prevRate + sign * wOd) * ramp + sign * wOd * (into - ramp);
        }

        private static float PreOverdriveAngle(float t, float w, float period, float ramp)
        {
            var k = Mathf.FloorToInt(t / period);
            var angle = 0f;
            for (var j = 0; j < k; j++) angle += (j % 2 == 0 ? 1f : -1f) * w * (j == 0 ? period : period - ramp);
            var into = t - k * period;
            var sign = k % 2 == 0 ? 1f : -1f;
            if (k == 0) return angle + w * into;
            if (into < ramp)
            {
                var x = into / ramp;
                return angle + sign * w * ramp * (x * x - x);
            }
            return angle + sign * w * (into - ramp);
        }

        public static float RingDegreesPerSecond(float t, HazardProfile h, float overdriveStartSeconds = 105f)
        {
            var ratio = t >= overdriveStartSeconds
                ? h.OverdriveObstacleRingDegreesPerSecond / h.OverdriveTurntableDegreesPerSecond
                : h.ObstacleRingDegreesPerSecond / h.TurntableDegreesPerSecond;
            return -TurntableDegreesPerSecond(t, h, overdriveStartSeconds) * ratio;
        }

        public static float RingAngle(float t, HazardProfile h, float overdriveStartSeconds = 105f)
        {
            var normalRatio = h.ObstacleRingDegreesPerSecond / h.TurntableDegreesPerSecond;
            if (t <= overdriveStartSeconds) return -TurntableAngle(t, h, overdriveStartSeconds) * normalRatio;
            var baseTurn = TurntableAngle(overdriveStartSeconds, h, overdriveStartSeconds);
            var odRatio = h.OverdriveObstacleRingDegreesPerSecond / h.OverdriveTurntableDegreesPerSecond;
            var extraTurn = TurntableAngle(t, h, overdriveStartSeconds) - baseTurn;
            return -(baseTurn * normalRatio + extraTurn * odRatio);
        }

        public static bool InReversalWarning(float t, HazardProfile h, float overdriveStartSeconds = 105f) =>
            NextReversalSeconds(t, h, overdriveStartSeconds) - t <= h.TurntableWarningSeconds;

        /// <summary>v = ω × r_c with ω about +y in rad/s (GDD 6.5).</summary>
        public static Vector3 SurfaceVelocity(float degreesPerSecond, Vector3 offsetFromCentre)
        {
            var omega = Vector3.up * (degreesPerSecond * Mathf.Deg2Rad);
            var r = new Vector3(offsetFromCentre.x, 0f, offsetFromCentre.z);
            return Vector3.Cross(omega, r);
        }

        private sealed class SurfaceMotion : MonoBehaviour, ISurfaceMotion
        {
            private MovingGround owner;
            private bool isTurntable;

            public void Init(MovingGround ground, bool turntable)
            {
                owner = ground;
                isTurntable = turntable;
            }

            public Vector3 VelocityAt(Vector3 worldPoint)
            {
                var od = owner.OverdriveStartSeconds;
                var rate = isTurntable
                    ? TurntableDegreesPerSecond(owner.Seconds, owner.hazards, od)
                    : RingDegreesPerSecond(owner.Seconds, owner.hazards, od);
                return SurfaceVelocity(rate, worldPoint - owner.transform.position);
            }
        }
    }
}
