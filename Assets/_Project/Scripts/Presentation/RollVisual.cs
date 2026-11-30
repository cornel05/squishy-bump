using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Sits on the fighter's Visual child (GDD 6.2). Rolls the Body child without slipping, ω = (ŷ × v)/r
    /// (or, in the profile's upright mode, turns it to face the velocity and leans it), and squashes on landings and hits. The physics root and its collider never rotate or scale.
    /// Velocity comes from the root's motion, so it works the same on host and clients.
    /// </summary>
    public sealed class RollVisual : MonoBehaviour
    {
        [SerializeField] private PresentationProfile profile;
        [Tooltip("Child mesh that rolls. Squash scales this transform instead, so it stays upright.")]
        [SerializeField] private Transform body;
        [Tooltip("Rolling radius in metres (the class radius).")]
        [SerializeField] private float radius;

        private const int ChargeRingSegments = 36;
        private const float StretchSeconds = 0.15f;

        private Vector3 baseScale;
        private Vector3 bodyBaseScale = Vector3.one;
        private Vector3 basePosition;
        private Vector3 lastPosition;
        private float lastVerticalSpeed;
        private float squashElapsed = float.PositiveInfinity;
        private float stretchElapsed = float.PositiveInfinity;
        private float yaw;
        private bool isCharging;
        private float chargeRatio;
        private float visualChargeRatio;
        private bool wasDashing;
        private LineRenderer chargeRing;
        private Material chargeRingMaterial;

        public Transform Body => body;
        /// <summary>Visual jump detection, on every peer (for the jump sound).</summary>
        public event System.Action<RollVisual> TookOff;

        private void Awake()
        {
            baseScale = transform.localScale;
            basePosition = transform.localPosition;
            lastPosition = transform.parent != null ? transform.parent.position : transform.position;
            if (body != null)
            {
                yaw = body.eulerAngles.y;
                bodyBaseScale = body.localScale;
            }
        }

        private void OnDestroy()
        {
            if (chargeRingMaterial != null) Destroy(chargeRingMaterial);
        }

        public void Configure(PresentationProfile presentationProfile, float rollRadius)
        {
            profile = presentationProfile;
            radius = rollRadius;
        }

        /// <summary>Starts the jelly squash; called on host-confirmed hits and on landings.</summary>
        public void PlaySquash() => squashElapsed = 0f;

        /// <summary>Diegetic Squish-Charge & dash stretch state (host & interpolated clients).</summary>
        public void SetChargeState(bool charging, float ratio, bool dashing)
        {
            if (!charging && dashing && !wasDashing) stretchElapsed = 0f;
            isCharging = charging;
            chargeRatio = Mathf.Clamp01(ratio);
            wasDashing = dashing;
        }

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || profile == null) return;

            var position = transform.parent != null ? transform.parent.position : transform.position;
            var velocity = (position - lastPosition) / dt;
            lastPosition = position;

            if (body != null && profile.Upright)
            {
                var flat = new Vector3(velocity.x, 0f, velocity.z);
                yaw = FacingYaw(yaw, flat, profile.FaceMinSpeed, profile.TurnDegreesPerSecond * dt);
                body.rotation = UprightRotation(yaw, flat.magnitude, profile.LeanMaxDegrees, profile.LeanFullSpeed);
            }
            else if (body != null && radius > 0f)
            {
                var omega = AngularVelocity(velocity, radius);
                var degrees = omega.magnitude * Mathf.Rad2Deg * dt;
                if (degrees > 0f) body.rotation = Quaternion.AngleAxis(degrees, omega.normalized) * body.rotation;
            }

            // Landing: falling fast, then the fall stops within one frame.
            if (lastVerticalSpeed < -profile.LandingSpeed && velocity.y - lastVerticalSpeed > profile.LandingSpeed)
                PlaySquash();
            // Take-off: resting, then rising fast within one frame (a jump).
            else if (lastVerticalSpeed > -profile.LandingSpeed && velocity.y - lastVerticalSpeed > profile.LandingSpeed)
                TookOff?.Invoke(this);
            lastVerticalSpeed = velocity.y;

            var factor = SquashFactor(squashElapsed, profile.SquashScale, profile.SquashSeconds);
            squashElapsed += dt;

            visualChargeRatio = isCharging
                ? Mathf.MoveTowards(visualChargeRatio, chargeRatio, dt * 6f)
                : 0f;
            if (isCharging)
            {
                var chargeFactor = ChargeFlattenFactor(visualChargeRatio);
                factor = Vector3.Scale(factor, chargeFactor);
            }

            var jitter = isCharging
                ? new Vector3(Mathf.Sin(Time.time * 55f), 0f, Mathf.Cos(Time.time * 63f)) * (0.025f * visualChargeRatio)
                : Vector3.zero;

            transform.localScale = Vector3.Scale(baseScale, factor);
            // Keep the bottom on the floor while the height shrinks.
            transform.localPosition = basePosition + Vector3.down * ((1f - factor.y) * radius) + jitter;

            var stretch = StretchFactor(stretchElapsed, StretchSeconds);
            stretchElapsed += dt;
            if (body != null) body.localScale = Vector3.Scale(bodyBaseScale, stretch);
            else if (!isCharging) transform.localScale = Vector3.Scale(transform.localScale, stretch);

            UpdateChargeRing(position);
        }

        private void UpdateChargeRing(Vector3 rootPosition)
        {
            if (!isCharging)
            {
                if (chargeRing != null) chargeRing.enabled = false;
                return;
            }
            if (chargeRing == null)
            {
                var go = new GameObject("Charge Ring");
                go.transform.SetParent(transform, false);
                chargeRing = go.AddComponent<LineRenderer>();
                chargeRing.useWorldSpace = true;
                chargeRing.loop = true;
                chargeRing.widthMultiplier = 0.08f;
                chargeRing.positionCount = ChargeRingSegments;
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    chargeRingMaterial = new Material(shader);
                    chargeRing.sharedMaterial = chargeRingMaterial;
                }
            }
            chargeRing.enabled = true;
            var r = Mathf.Max(0.25f, radius) * Mathf.Lerp(1.1f, 2.2f, visualChargeRatio);
            var y = rootPosition.y - radius + 0.02f;
            var color = Color.Lerp(new Color(1f, 0.718f, 0.012f, 0.85f), new Color(1f, 0.25f, 0.1f, 1f), visualChargeRatio);
            chargeRing.startColor = chargeRing.endColor = color;
            for (var i = 0; i < ChargeRingSegments; i++)
            {
                var a = i * Mathf.PI * 2f / ChargeRingSegments;
                chargeRing.SetPosition(i, new Vector3(rootPosition.x + Mathf.Cos(a) * r, y, rootPosition.z + Mathf.Sin(a) * r));
            }
        }

        public static Vector3 ChargeFlattenFactor(float q) =>
            Vector3.Lerp(Vector3.one, new Vector3(1.35f, 0.45f, 1.35f), Mathf.Clamp01(q));

        public static Vector3 StretchFactor(float elapsed, float seconds)
        {
            var t = seconds > 0f ? Mathf.Clamp01(elapsed / seconds) : 1f;
            return Vector3.Lerp(new Vector3(0.85f, 0.85f, 1.35f), Vector3.one, t);
        }

        /// <summary>Rolling without slipping: ω = (ŷ × v) / r (GDD 6.2).</summary>
        public static Vector3 AngularVelocity(Vector3 velocity, float radius) =>
            Vector3.Cross(Vector3.up, velocity) / radius;

        /// <summary>Yaw (degrees) turned toward the horizontal velocity by at most <paramref name="maxStep"/>; kept when too slow.</summary>
        public static float FacingYaw(float yaw, Vector3 flatVelocity, float minSpeed, float maxStep)
        {
            if (flatVelocity.magnitude <= minSpeed) return yaw;
            return Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(flatVelocity.x, flatVelocity.z) * Mathf.Rad2Deg, maxStep);
        }

        /// <summary>Upright pose: facing <paramref name="yaw"/>, pitched forward in proportion to speed.</summary>
        public static Quaternion UprightRotation(float yaw, float speed, float leanMaxDegrees, float leanFullSpeed) =>
            Quaternion.Euler(leanFullSpeed > 0f ? leanMaxDegrees * Mathf.Clamp01(speed / leanFullSpeed) : 0f, yaw, 0f);

        /// <summary>Scale factor: the peak squash at 0, easing back to 1 at <paramref name="seconds"/>.</summary>
        public static Vector3 SquashFactor(float elapsed, Vector2 peak, float seconds)
        {
            var t = seconds > 0f ? Mathf.Clamp01(elapsed / seconds) : 1f;
            var x = Mathf.Lerp(peak.x, 1f, t);
            return new Vector3(x, Mathf.Lerp(peak.y, 1f, t), x);
        }
    }
}
