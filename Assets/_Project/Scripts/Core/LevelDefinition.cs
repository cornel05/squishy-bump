using System.Collections.Generic;
using UnityEngine;

namespace SquishyBump.Core
{
    public enum HazardId
    {
        RingDrop = 1,
        Turntable = 2,
        PusherBlocks = 3,
        AirCannon = 4,
        FireCannon = 5,
        CrackingIce = 6,
        ObstacleRing = 7,
    }

    public enum LevelEndTrigger { TimeLimit, FinalRingDrop }

    [CreateAssetMenu(menuName = "Squishy Bump/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private int levelNumber;
        [SerializeField] private string arenaName;
        [SerializeField] private string scenePath;
        [SerializeField] private float arenaRadiusMeters;
        [Tooltip("Initial floor positions. Add the fighter's collider offset when spawning.")]
        [SerializeField] private Vector3[] spawnPoints;
        [SerializeField] private HazardId[] hazards;
        [Tooltip("Ring drop times (s after GO) on levels whose floor is cut at runtime, outermost band first. Each band is as wide as one L1 band relative to the arena.")]
        [SerializeField] private float[] crumbleSeconds;
        [SerializeField] private LevelEndTrigger endTrigger;
        [Tooltip("Seconds from GO to the configured end trigger.")]
        [SerializeField] private float endTriggerSeconds;
        [SerializeField] private bool supportsOverdrive;
        [SerializeField] private bool supportsGoldenCentreRing;
        [SerializeField] private float goldenCentreRingRadius = 2.5f;

        [Header("Presentation overrides (optional; <= 0 keeps profile default)")]
        [SerializeField] private float fighterVisualScale = 1f;
        [SerializeField] private float physicsForceScale = 1f;
        [SerializeField] private float moveSpeedScale = 1f;
        [SerializeField] private float dashHitScale = 1f;
        [SerializeField] private float cameraDistanceOverride;
        [SerializeField] private float cameraPitchOverride;
        [SerializeField] private float cameraPitchMinOverride;
        [SerializeField] private float cameraPitchMaxOverride;
        [SerializeField] private bool faceCenterOnSpawn;
        [SerializeField] private float overviewRadius;
        [SerializeField] private float overviewHeight;
        [Tooltip("Intro flyover: first-frame camera distance, far enough to show the whole map (0 = profile scale).")]
        [SerializeField] private float overviewStartDistance;
        [Tooltip("Seconds after GO and after each respawn with no obstacle or fruit pushes.")]
        [SerializeField] private float spawnShieldSeconds;

        public int LevelNumber => levelNumber;
        public string ArenaName => arenaName;
        public string ScenePath => scenePath;
        public float ArenaRadiusMeters => arenaRadiusMeters;
        public IReadOnlyList<Vector3> SpawnPoints => spawnPoints;
        public IReadOnlyList<HazardId> Hazards => hazards;
        public IReadOnlyList<float> CrumbleSeconds => crumbleSeconds ?? System.Array.Empty<float>();
        public LevelEndTrigger EndTrigger => endTrigger;
        public float EndTriggerSeconds => endTriggerSeconds;
        public bool SupportsOverdrive => supportsOverdrive;
        public bool SupportsGoldenCentreRing => supportsGoldenCentreRing;
        public float GoldenCentreRingRadius => goldenCentreRingRadius;
        public float FighterVisualScale => fighterVisualScale > 0f ? fighterVisualScale : 1f;
        public float PhysicsForceScale => physicsForceScale > 0f ? physicsForceScale : 1f;
        public float MoveSpeedScale => moveSpeedScale > 0f ? moveSpeedScale : 1f;
        public float DashHitScale => dashHitScale > 0f ? dashHitScale : 1f;
        public float CameraDistanceOverride => cameraDistanceOverride;
        public float CameraPitchOverride => cameraPitchOverride;
        public float CameraPitchMinOverride => cameraPitchMinOverride;
        public float CameraPitchMaxOverride => cameraPitchMaxOverride;
        public bool FaceCenterOnSpawn => faceCenterOnSpawn;
        public float SpawnShieldSeconds => spawnShieldSeconds;
        public float OverviewRadius => overviewRadius > 0f ? overviewRadius : arenaRadiusMeters * 1.5f;
        public float OverviewHeight => overviewHeight > 0f ? overviewHeight : arenaRadiusMeters * 1.4f;
        public float OverviewStartDistance => overviewStartDistance;
    }
}
