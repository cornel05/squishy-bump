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

        private const float StretchSeconds = 0.15f;
        private const float RecoverySeconds = 0.22f;

        private Vector3 prefabScale;
        private Vector3 prefabPosition;
        private Vector3 baseScale;
        private Vector3 bodyBaseScale = Vector3.one;
        private Vector3 basePosition;
        private Vector3 lastPosition;
        private float visualScale = 1f;
        private float lastVerticalSpeed;
        private float squashElapsed = float.PositiveInfinity;
        private float stretchElapsed = float.PositiveInfinity;
        private float yaw;
        private bool wasDashing;
        private bool initialized;
        private bool settleAfterDash;
        private Quaternion standingPose;
        private Quaternion recoveryStart;
        private Quaternion recoveryTarget;
        private float recoveryElapsed = RecoverySeconds;
        private float dashYaw;
        private float movedYaw, aimYaw;

        public Transform Body => body;
        /// <summary>Dash charge from 0 to 1; negative while not charging.</summary>
        public float Charge { get; private set; } = -1f;
        /// <summary>Where the charged dash will go.</summary>
        public Vector3 Aim => Quaternion.Euler(0f, aimYaw, 0f) * Vector3.forward;
        public float Radius => radius * visualScale;
        /// <summary>Visual jump detection, on every peer (for the jump sound).</summary>
        public event System.Action<RollVisual> TookOff;
        public event System.Action<RollVisual> Landed;
        public event System.Action<RollVisual> DashStarted;

        private void Awake() => EnsureInitialized();

        private void OnEnable()
        {
            if (initialized) lastPosition = transform.parent != null ? transform.parent.position : transform.position;
        }

        // A knocked-out fighter is deactivated; nothing of its dash or squash may resume at respawn.
        private void OnDisable()
        {
            Charge = -1f;
            if (!initialized) return;
            wasDashing = settleAfterDash = false;
            squashElapsed = stretchElapsed = float.PositiveInfinity;
            recoveryElapsed = RecoverySeconds;
            lastVerticalSpeed = 0f;
            transform.localScale = baseScale;
            transform.localPosition = basePosition;
            if (body == null) return;
            body.localScale = bodyBaseScale;
            body.rotation = Quaternion.Euler(0f, yaw, 0f) * standingPose;
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            prefabScale = transform.localScale;
            prefabPosition = transform.localPosition;
            baseScale = prefabScale;
            basePosition = prefabPosition;
            lastPosition = transform.parent != null ? transform.parent.position : transform.position;
            if (body != null)
            {
                yaw = movedYaw = body.eulerAngles.y;
                standingPose = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * body.rotation;
                bodyBaseScale = body.localScale;
            }
        }

        public void Configure(PresentationProfile presentationProfile, float rollRadius)
        {
            profile = presentationProfile;
            radius = rollRadius;
        }

        /// <summary>Per-level visual scale (GDD 6.1); the host scales the collider to match.</summary>
        public void SetVisualScale(float scale)
        {
            EnsureInitialized();
            visualScale = Mathf.Max(0.01f, scale);
            baseScale = prefabScale * visualScale;
            basePosition = prefabPosition;
            transform.localScale = baseScale;
            transform.localPosition = basePosition;
        }

        /// <summary>Starts the jelly squash; called on host-confirmed hits and on landings.</summary>
        public void PlaySquash() => squashElapsed = 0f;

        /// <summary>Jelly stretch on dash start; when any dash ends the body glides back to its standing pose (host & interpolated clients).</summary>
        public void SetDashing(bool dashing)
        {
            if (dashing && !wasDashing)
            {
                stretchElapsed = 0f;
                settleAfterDash = false;
                recoveryElapsed = RecoverySeconds;
                dashYaw = yaw;
                DashStarted?.Invoke(this);
            }
            else if (!dashing && wasDashing)
                settleAfterDash = true;
            wasDashing = dashing;
        }

        /// <summary>Dash charge each tick or frame, negative for none. Without a known aim the last movement direction stands in.</summary>
        public void SetCharging(float charge, float? aim = null)
        {
            Charge = charge;
            aimYaw = aim ?? movedYaw;
        }

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || profile == null) return;

            var position = transform.parent != null ? transform.parent.position : transform.position;
            var velocity = (position - lastPosition) / dt;
            lastPosition = position;

            movedYaw = FacingYaw(movedYaw, new Vector3(velocity.x, 0f, velocity.z), profile.FaceMinSpeed, 180f);

            var effectiveRadius = radius * visualScale;
            if (body != null && profile.Upright)
            {
                var flat = new Vector3(velocity.x, 0f, velocity.z);
                yaw = FacingYaw(yaw, flat, profile.FaceMinSpeed, profile.TurnDegreesPerSecond * dt);
                body.rotation = UprightRotation(yaw, flat.magnitude, profile.LeanMaxDegrees, profile.LeanFullSpeed);
            }
            else if (body != null && effectiveRadius > 0f)
            {
                UpdateRollingPose(velocity, dt);
            }

            // Landing: falling fast, then the fall stops within one frame.
            if (lastVerticalSpeed < -profile.LandingSpeed && velocity.y - lastVerticalSpeed > profile.LandingSpeed)
            {
                PlaySquash();
                Landed?.Invoke(this);
            }
            // Take-off: resting, then rising fast within one frame (a jump).
            else if (lastVerticalSpeed > -profile.LandingSpeed && velocity.y - lastVerticalSpeed > profile.LandingSpeed)
                TookOff?.Invoke(this);
            lastVerticalSpeed = velocity.y;

            var factor = SquashFactor(squashElapsed, profile.SquashScale, profile.SquashSeconds);
            squashElapsed += dt;

            transform.localScale = Vector3.Scale(baseScale, factor);
            // Keep the bottom on the floor while the height shrinks.
            transform.localPosition = basePosition + Vector3.down * ((1f - factor.y) * effectiveRadius);

            var stretch = StretchFactor(stretchElapsed, StretchSeconds);
            stretchElapsed += dt;
            if (body != null) body.localScale = Vector3.Scale(bodyBaseScale, stretch);
            else transform.localScale = Vector3.Scale(transform.localScale, stretch);
        }

        private void UpdateRollingPose(Vector3 velocity, float dt)
        {
            if (wasDashing || settleAfterDash)
                dashYaw = FacingYaw(dashYaw, new Vector3(velocity.x, 0f, velocity.z), profile.FaceMinSpeed, 180f);

            if (recoveryElapsed >= RecoverySeconds)
            {
                var omega = AngularVelocity(velocity, radius * visualScale);
                var degrees = omega.magnitude * Mathf.Rad2Deg * dt;
                if (degrees > 0f) body.rotation = Quaternion.AngleAxis(degrees, omega.normalized) * body.rotation;
            }

            if (settleAfterDash)
            {
                settleAfterDash = false;
                recoveryStart = body.rotation;
                recoveryTarget = Quaternion.Euler(0f, dashYaw, 0f) * standingPose;
                if (Vector3.Angle(recoveryStart * Vector3.up, recoveryTarget * Vector3.up) > 1f)
                    recoveryElapsed = 0f;
            }

            if (recoveryElapsed < RecoverySeconds)
            {
                recoveryElapsed = Mathf.Min(recoveryElapsed + dt, RecoverySeconds);
                var t = Mathf.SmoothStep(0f, 1f, recoveryElapsed / RecoverySeconds);
                body.rotation = Quaternion.Slerp(recoveryStart, recoveryTarget, t);
            }
        }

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
