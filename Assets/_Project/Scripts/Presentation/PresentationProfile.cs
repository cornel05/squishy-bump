using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>Visual-only tuning: squash (GDD 6.2), camera (GDD 3.4, 10.1) and screen shake. Never read by the simulation.</summary>
    [CreateAssetMenu(menuName = "Squishy Bump/Presentation Profile")]
    public sealed class PresentationProfile : ScriptableObject
    {
        [Header("Squash")]
        [Tooltip("Peak scale: x = horizontal, y = vertical.")]
        [SerializeField] private Vector2 squashScale;
        [SerializeField] private float squashSeconds;
        [Tooltip("Downward speed, m/s, above which stopping counts as a landing.")]
        [SerializeField] private float landingSpeed;

        [Header("Upright movement (animals)")]
        [Tooltip("On: the Body stays upright, faces the velocity and leans; off: it rolls like a ball.")]
        [SerializeField] private bool upright;
        [Tooltip("Yaw turn rate toward the movement direction, degrees per second.")]
        [SerializeField] private float turnDegreesPerSecond;
        [Tooltip("Forward lean at full speed, degrees.")]
        [SerializeField] private float leanMaxDegrees;
        [Tooltip("Horizontal speed (m/s) that gives the full lean.")]
        [SerializeField] private float leanFullSpeed;
        [Tooltip("Below this horizontal speed (m/s) the Body keeps its facing.")]
        [SerializeField] private float faceMinSpeed;

        [Header("Camera")]
        [SerializeField] private float cameraDistance;
        [SerializeField] private float zoomMin = 0.7f;
        [SerializeField] private float zoomMax = 1.8f;
        [SerializeField] private float zoomStep = 0.1f;
        [SerializeField] private float pitchMinDegrees;
        [SerializeField] private float pitchMaxDegrees;
        [SerializeField] private float pitchDefaultDegrees;
        [Tooltip("Degrees of orbit per unit of look input.")]
        [SerializeField] private float lookSensitivity;

        [Header("Intro flyover: starts high, spins once, closes in on the level's overview pose")]
        [SerializeField] private float overviewStartPitchDegrees = 80f;
        [SerializeField] private float overviewStartDistanceScale = 2f;

        [Header("Screen shake")]
        [Tooltip("Shake force per N·s of received impulse.")]
        [SerializeField] private float shakePerImpulse;

        [Header("Bump feedback (GDD 3.4)")]
        [SerializeField] private float hitStopSeconds;
        [Tooltip("At or above this impulse (N·s) a hit plays the squish instead of the soft bump.")]
        [SerializeField] private float strongHitImpulse;
        [Tooltip("Squish pitch at the hit threshold and at the top impulse.")]
        [SerializeField] private Vector2 squishPitch;
        [SerializeField] private float squishTopImpulse;
        [Tooltip("Obstacle whoosh plays when a box is this close to the local fruit (GDD 7.2: 2 m).")]
        [SerializeField] private float whooshDistance;

        [Header("SFX (GDD 12.7), in Sfx enum order")]
        [SerializeField] private AudioClip[] sfx;

        [Header("Interface cues, in UiCue enum order")]
        [SerializeField] private AudioClip[] ui;

        [Header("Music, in Music enum order")]
        [SerializeField] private AudioClip[] music;
        [SerializeField] private AudioClip[] ambience;
        [Tooltip("Music loudness under the effects.")]
        [SerializeField] private float musicLevel = 0.6f;
        [Tooltip("Share of the music loudness kept under the win jingle and the round results.")]
        [SerializeField] private float musicDuck = 0.35f;

        [Header("Derived sounds")]
        [Tooltip("Lobby: metres walked per step sound.")]
        [SerializeField] private float stepStride = 1.4f;
        [Tooltip("Client bumps: slack added to the two radii, metres.")]
        [SerializeField] private float clientBumpReach = 0.4f;
        [Tooltip("Client bumps: smallest impulse (N·s) that makes a sound.")]
        [SerializeField] private float clientBumpMinImpulse = 20f;

        [Header("Charge smoke (D142): x at the start of a dash charge, y at full charge")]
        [Tooltip("Seconds between two pairs of puffs.")]
        [SerializeField] private Vector2 chargePuffSeconds = new(0.05f, 0.035f);
        [Tooltip("Puff size in fighter radii.")]
        [SerializeField] private Vector2 chargePuffSize = new(1.2f, 1.4f);
        [Tooltip("Speed away from the dash direction, fighter radii per second.")]
        [SerializeField] private Vector2 chargePuffSpeed = new(5f, 5.5f);
        [Tooltip("How long one puff lives, seconds.")]
        [SerializeField] private float chargePuffLife = 0.5f;
        [SerializeField] private Color chargePuffColor = new(0.93f, 0.94f, 0.96f, 0.85f);

        [Header("Frame performance targets (GDD 10.6)")]
        [SerializeField] private float perfMedianFps;
        [SerializeField] private float perfP95Milliseconds;

        public Vector2 ChargePuffSeconds => chargePuffSeconds;
        public Vector2 ChargePuffSize => chargePuffSize;
        public Vector2 ChargePuffSpeed => chargePuffSpeed;
        public float ChargePuffLife => chargePuffLife;
        public Color ChargePuffColor => chargePuffColor;
        public float PerfMedianFps => perfMedianFps;
        public float PerfP95Milliseconds => perfP95Milliseconds;
        public float HitStopSeconds => hitStopSeconds;
        public float StrongHitImpulse => strongHitImpulse;
        public Vector2 SquishPitch => squishPitch;
        public float SquishTopImpulse => squishTopImpulse;
        public float WhooshDistance => whooshDistance;
        public AudioClip Clip(Sfx id) => sfx != null && (int)id < sfx.Length ? sfx[(int)id] : null;
        public AudioClip Clip(UiCue id) => ui != null && (int)id < ui.Length ? ui[(int)id] : null;
        public AudioClip Clip(Music id) => music != null && (int)id < music.Length ? music[(int)id] : null;
        public AudioClip Clip(Ambience id) => ambience != null && (int)id < ambience.Length ? ambience[(int)id] : null;
        public float MusicLevel => musicLevel;
        public float MusicDuck => musicDuck;
        public float StepStride => stepStride;
        public float ClientBumpReach => clientBumpReach;
        public float ClientBumpMinImpulse => clientBumpMinImpulse;
        public Vector2 SquashScale => squashScale;
        public float SquashSeconds => squashSeconds;
        public float LandingSpeed => landingSpeed;
        public bool Upright => upright;
        public float TurnDegreesPerSecond => turnDegreesPerSecond;
        public float LeanMaxDegrees => leanMaxDegrees;
        public float LeanFullSpeed => leanFullSpeed;
        public float FaceMinSpeed => faceMinSpeed;
        public float CameraDistance => cameraDistance;
        public float ZoomMin => zoomMin;
        public float ZoomMax => zoomMax;
        public float OverviewStartPitchDegrees => overviewStartPitchDegrees;
        public float OverviewStartDistanceScale => overviewStartDistanceScale;
        public float ZoomStep => zoomStep;
        public float PitchMinDegrees => pitchMinDegrees;
        public float PitchMaxDegrees => pitchMaxDegrees;
        public float PitchDefaultDegrees => pitchDefaultDegrees;
        public float LookSensitivity => lookSensitivity;
        public float ShakePerImpulse => shakePerImpulse;
    }
}
