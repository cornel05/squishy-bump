using Unity.Cinemachine;
using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Local player's follow camera (GDD 3.4, 10.1): Cinemachine 3 orbit at a fixed distance, pitch clamped,
    /// never rolling with the fighter, plus impulse screen shake that the player can turn off.
    /// Builds its Cinemachine pieces in Awake so scenes only need this component and a Camera.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private PresentationProfile profile;
        [Tooltip("Camera driven by the rig; Camera.main when empty.")]
        [SerializeField] private Camera outputCamera;
        [SerializeField] private bool shakeEnabled = true;

        private CinemachineCamera virtualCamera;
        private CinemachineCamera overviewCamera;
        private Vector3 overviewCenter;
        private float overviewRadius, overviewHeight, overviewDuration, overviewElapsed, overviewStartDistance;
        private CinemachineOrbitalFollow orbit;
        private CinemachineImpulseSource impulse;
        private float distanceOverride;
        private float distanceScale = 1f;
        private float zoom = 1f;
        private float zoomMaxOverride;
        private float zoomStepScale = 1f;
        private float pitchOverride;
        private float pitchMinOverride;
        private float pitchMaxOverride;
        private bool faceCenterOnSpawn;
        private Vector3 arenaCenter;
        private bool initialYawApplied;

        /// <summary>Camera heading in degrees: the yaw sent in <c>InputCommand</c> for camera-relative movement.</summary>
        public float Yaw => orbit.HorizontalAxis.Value;
        public float Pitch => orbit.VerticalAxis.Value;
        public float Distance => orbit.Radius;
        public bool ShakeEnabled { get => shakeEnabled; set => shakeEnabled = value; }
        /// <summary>Player option: multiplier on the profile's look sensitivity.</summary>
        public float SensitivityScale { get; set; } = 1f;

        private float BaseDistance => distanceOverride > 0f ? distanceOverride : profile.CameraDistance;
        private float PitchMin => pitchMinOverride > 0f ? pitchMinOverride : profile.PitchMinDegrees;
        private float PitchMax => pitchMaxOverride > 0f ? pitchMaxOverride : profile.PitchMaxDegrees;
        private float PitchDefault => pitchOverride > 0f ? Mathf.Clamp(pitchOverride, PitchMin, PitchMax) : profile.PitchDefaultDegrees;

        /// <summary>For rigs built at runtime: call on an inactive object, before Awake.</summary>
        public void Configure(PresentationProfile presentationProfile, Camera camera)
        {
            profile = presentationProfile;
            outputCamera = camera;
        }

        /// <summary>Optional per-level POV overrides; call before Awake.</summary>
        public void ConfigureLevel(float distance, float pitch, float pitchMin, float pitchMax, bool faceCenter, Vector3 center)
        {
            distanceOverride = distance;
            pitchOverride = pitch;
            pitchMinOverride = pitchMin;
            pitchMaxOverride = pitchMax;
            faceCenterOnSpawn = faceCenter;
            arenaCenter = center;
        }

        /// <summary>Walls on these layers pull the camera in towards the fighter instead of letting it pass; call after Awake.</summary>
        public void AvoidWalls(LayerMask walls)
        {
            var deoccluder = virtualCamera.gameObject.AddComponent<CinemachineDeoccluder>();
            deoccluder.CollideAgainst = walls;
            var avoid = deoccluder.AvoidObstacles;
            avoid.Enabled = true;
            avoid.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            avoid.CameraRadius = 0.4f;
            avoid.MaximumEffort = 4;
            // No easing: an eased camera would show the far side of the wall while it catches up.
            avoid.SmoothingTime = avoid.Damping = avoid.DampingWhenOccluded = 0f;
            deoccluder.AvoidObstacles = avoid;
        }

        /// <summary>Player option: multiplier on the profile's camera distance.</summary>
        public void SetDistanceScale(float scale)
        {
            distanceScale = scale;
            ApplyDistance();
        }

        public void Zoom(float scrollDelta)
        {
            if (scrollDelta == 0f) return;
            zoom = StepZoom(zoom, scrollDelta, profile, zoomMaxOverride, zoomStepScale);
            ApplyDistance();
        }

        /// <summary>Scene-specific zoom-out limit (x distance); 0 keeps the profile's.</summary>
        public void SetZoomMax(float max) => zoomMaxOverride = max;

        /// <summary>Scene-specific multiplier on <see cref="PresentationProfile.ZoomStep"/>; values &lt;= 0 keep 1x.</summary>
        public void SetZoomStepScale(float scale) => zoomStepScale = scale > 0f ? scale : 1f;

        /// <summary>Opening follow pose; the player's zoom and orbit continue from it. Call after Awake.</summary>
        public void SetStartView(float startZoom, float pitch)
        {
            zoom = startZoom;
            orbit.VerticalAxis.Value = Mathf.Clamp(pitch, PitchMin, PitchMax);
            ApplyDistance();
        }

        public static float StepZoom(float current, float notches, PresentationProfile profile, float maxOverride = 0f, float stepScale = 1f) =>
            Mathf.Clamp(current - notches * profile.ZoomStep * (stepScale > 0f ? stepScale : 1f), profile.ZoomMin, maxOverride > 0f ? maxOverride : profile.ZoomMax);

        private void ApplyDistance() => orbit.Radius = BaseDistance * distanceScale * zoom;

        private void Awake()
        {
            if (outputCamera == null) outputCamera = Camera.main;
            if (outputCamera != null && !outputCamera.TryGetComponent<CinemachineBrain>(out _))
                outputCamera.gameObject.AddComponent<CinemachineBrain>();

            var go = new GameObject("FollowCamera");
            go.transform.SetParent(transform, false);
            virtualCamera = go.AddComponent<CinemachineCamera>();
            orbit = go.AddComponent<CinemachineOrbitalFollow>();
            go.AddComponent<CinemachineRotationComposer>();
            go.AddComponent<CinemachineImpulseListener>();
            impulse = go.AddComponent<CinemachineImpulseSource>();

            orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            ApplyDistance();
            orbit.VerticalAxis.Range = new Vector2(PitchMin, PitchMax);
            orbit.VerticalAxis.Center = PitchDefault;
            orbit.VerticalAxis.Value = PitchDefault;
            orbit.VerticalAxis.Wrap = false;
        }

        public void Follow(Transform target)
        {
            virtualCamera.Follow = target;
            virtualCamera.LookAt = target;
            if (faceCenterOnSpawn && !initialYawApplied && target != null)
            {
                initialYawApplied = true;
                var toCenter = arenaCenter - target.position;
                toCenter.y = 0f;
                if (toCenter.sqrMagnitude > 0.01f)
                    orbit.HorizontalAxis.Value = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
            }
        }

        public void PlayOverview(Vector3 center, float radius, float height, float seconds, float startDistance = 0f)
        {
            if (seconds <= 0f) return;
            EnsureOverviewCamera();
            overviewCenter = center;
            overviewRadius = radius;
            overviewHeight = height;
            overviewDuration = seconds;
            overviewElapsed = 0f;
            overviewStartDistance = startDistance;
            PositionOverview();
            overviewCamera.Priority = virtualCamera.Priority.Value + 1;
        }

        /// <summary>Holds a fixed shot until <see cref="StopOverview"/>, which blends back to the follow camera.</summary>
        public void HoldOverview(Vector3 position, Quaternion rotation)
        {
            EnsureOverviewCamera();
            overviewDuration = 0f;
            overviewCamera.transform.SetPositionAndRotation(position, rotation);
            overviewCamera.Priority = virtualCamera.Priority.Value + 1;
        }

        private void EnsureOverviewCamera()
        {
            if (overviewCamera != null) return;
            var go = new GameObject("Overview Camera");
            go.transform.SetParent(transform, false);
            overviewCamera = go.AddComponent<CinemachineCamera>();
        }

        public void StopOverview()
        {
            if (overviewCamera == null) return;
            overviewDuration = 0f;
            overviewCamera.Priority = virtualCamera.Priority.Value - 1;
        }

        private void Update()
        {
            if (overviewDuration <= 0f) return;
            overviewElapsed = Mathf.Min(overviewElapsed + Time.deltaTime, overviewDuration);
            PositionOverview();
            if (overviewElapsed >= overviewDuration) StopOverview();
        }

        private void PositionOverview()
        {
            var progress = overviewElapsed / overviewDuration;
            // Helicopter shot: hold high for the first half while turning, then descend.
            var descent = Mathf.SmoothStep(0f, 1f, progress * 2f - 1f);
            var endPitch = Mathf.Atan2(overviewHeight, overviewRadius) * Mathf.Rad2Deg;
            var endDistance = new Vector2(overviewRadius, overviewHeight).magnitude;
            var pitch = Mathf.Lerp(profile.OverviewStartPitchDegrees, endPitch, descent);
            var startDistance = overviewStartDistance > 0f ? overviewStartDistance : endDistance * profile.OverviewStartDistanceScale;
            var distance = Mathf.Lerp(startDistance, endDistance, descent);
            var yaw = Mathf.SmoothStep(0f, 360f, progress);
            var offset = Quaternion.Euler(pitch, yaw, 0f) * (Vector3.back * distance);
            overviewCamera.transform.SetPositionAndRotation(overviewCenter + offset, Quaternion.LookRotation(-offset));
        }

        /// <summary>Applies one frame of look input (mouse delta). Pitch stays inside the clamp.</summary>
        public void Orbit(Vector2 look)
        {
            var degrees = look * (profile.LookSensitivity * SensitivityScale);
            orbit.HorizontalAxis.Value = Mathf.Repeat(orbit.HorizontalAxis.Value + degrees.x + 180f, 360f) - 180f;
            orbit.VerticalAxis.Value = Mathf.Clamp(orbit.VerticalAxis.Value - degrees.y, PitchMin, PitchMax);
        }

        /// <summary>Shakes in proportion to a received impulse (N·s). Returns false when shake is off.</summary>
        public bool Shake(float receivedImpulse)
        {
            if (!shakeEnabled || receivedImpulse <= 0f) return false;
            impulse.GenerateImpulseWithForce(receivedImpulse * profile.ShakePerImpulse);
            return true;
        }

        public static float ClampPitch(float degrees, PresentationProfile profile) =>
            Mathf.Clamp(degrees, profile.PitchMinDegrees, profile.PitchMaxDegrees);
    }
}
