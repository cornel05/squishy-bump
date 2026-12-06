using UnityEngine;

namespace SquishyBump.Core
{
    public enum FruitWeightClass { Normal, Heavy, Light }
    /// <summary>Weight-class values of GDD 6.1 (Heavy / Normal / Light).</summary>
    [CreateAssetMenu(menuName = "Squishy Bump/Class Profile")]
    public sealed class ClassProfile : ScriptableObject
    {
        [SerializeField] private FruitWeightClass category;
        [SerializeField] private float mass;
        [SerializeField] private float radius;
        [SerializeField] private float maxSpeed;
        [Tooltip("Traction factor c in a_max = c·μ·g.")]
        [SerializeField] private float traction;

        [SerializeField, Min(0f)] private float dashLaunchScale = 1f;
        [SerializeField, Min(0f)] private float dashImpactScale = 1f;
        [SerializeField, Min(0f)] private float pushImpactScale = 1f;

        [SerializeField, Min(0f)] private float dashChargeSeconds;
        [Tooltip("Dash cooldown in seconds. Zero uses the shared balance value.")]
        [SerializeField, Min(0f)] private float dashCooldownOverrideSeconds;
        [SerializeField, Range(1, 2)] private int dashCapacity = 1;
        [SerializeField, Min(1f)] private float repeatDashImpactScale = 1f;
        [SerializeField, Min(0f)] private float repeatDashWindowSeconds;
        [SerializeField, Min(0f)] private float dashRepaySameTargetScale;
        [SerializeField, Min(0f)] private float dashWindupSeconds;
        [SerializeField, Min(0f)] private float dashTravelMeters;
        [SerializeField, Min(0f)] private float chargedDashDistance;
        [SerializeField, Min(0f)] private float chargedDashSpeed;
        [SerializeField, Min(0f)] private float chargedDashImpactImpulse;

        public float DashChargeSeconds => dashChargeSeconds;
        public float DashCooldownOverrideSeconds => dashCooldownOverrideSeconds;
        public int DashCapacity => Mathf.Max(1, dashCapacity);
        public float RepeatDashImpactScale => Mathf.Max(1f, repeatDashImpactScale);
        public float RepeatDashWindowSeconds => repeatDashWindowSeconds;
        public float DashRepaySameTargetScale => dashRepaySameTargetScale;
        public float DashWindupSeconds => dashWindupSeconds;
        public float FixedDashDistance => Mathf.Max(dashTravelMeters, chargedDashDistance);
        public float QuickDashDistance => dashTravelMeters;
        public float ChargedDashDistance => chargedDashDistance;
        public float ChargedDashSpeed => chargedDashSpeed;
        public float ChargedDashImpactImpulse => chargedDashImpactImpulse;
        public float DashLaunchScale => dashLaunchScale;
        public float DashImpactScale => dashImpactScale;
        public float PushImpactScale => pushImpactScale;
        public float Mass => mass;
        public float Radius => radius;
        public float MaxSpeed => maxSpeed;
        public float Traction => traction;
        public FruitWeightClass Category => category;
    }
}
