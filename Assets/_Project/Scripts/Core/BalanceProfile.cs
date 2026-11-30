using System.Collections.Generic;
using UnityEngine;

namespace SquishyBump.Core
{
    /// <summary>Class-independent values of GDD 6.1. Per-class values live in <see cref="ClassProfile"/>.</summary>
    [CreateAssetMenu(menuName = "Squishy Bump/Balance Profile")]
    public sealed class BalanceProfile : ScriptableObject
    {
        [Header("Simulation")]
        [SerializeField] private float fixedStepHz;
        [Tooltip("Positive magnitude, m/s².")]
        [SerializeField] private float gravity;

        [Header("Movement")]
        [SerializeField] private float floorFriction;
        [SerializeField] private float iceFriction;
        [Tooltip("Fraction of a_max available in the air.")]
        [SerializeField] private float airControl;

        [Header("Jump")]
        [SerializeField] private float jumpApexMeters;

        [Header("Dash & Squish-Charge")]
        [SerializeField] private float dashImpulse = 80f;
        [SerializeField] private float dashCooldownSeconds = 2.5f;
        [SerializeField] private float dashStateSeconds = 0.35f;
        [SerializeField] private float dashBonus = 1.25f;
        [SerializeField] private float squishChargeTapSeconds = 0.15f;
        [SerializeField] private float squishChargeMaxSeconds = 0.80f;
        [SerializeField] private float squishChargeImpulseBonus = 40f;
        [SerializeField] private float squishChargeImpactBonus = 0.25f;
        [SerializeField] private float squishChargeCooldownBonusSeconds = 1.5f;
        [SerializeField] private float squishChargeSpeedMultiplier = 0.35f;
        [SerializeField] private float chargeInterruptCooldownSeconds = 1.0f;

        [Header("Collision")]
        [SerializeField] private float restitution = 0.6f;
        [SerializeField] private float hitThreshold = 30f;
        [Tooltip("Share of the overlap beyond the slop that is removed per tick (GDD 6.3).")]
        [SerializeField] private float penetrationCorrection = 0.8f;
        [SerializeField] private float penetrationSlopMeters = 0.01f;

        [Header("Stun")]
        [SerializeField] private float stunBaseSeconds = 0.10f;
        [SerializeField] private float stunVelocitySlopeSeconds = 0.014f;
        [SerializeField] private float stunMinSeconds = 0.15f;
        [SerializeField] private float stunMaxSeconds = 0.38f;
        [Tooltip("How long a press made during stun stays valid (GDD 4.4).")]
        [SerializeField] private float stunInputBufferSeconds = 0.10f;

        [Header("Match")]
        [SerializeField] private float timeLimitSeconds = 150f;
        [SerializeField] private float overdriveStartSeconds = 105f;
        [SerializeField] private float goldenCentreRingSeconds = 140f;
        [SerializeField] private float goldenCentreRingRadius = 2.5f;
        [SerializeField] private float goldenCentreRingTieMeters = 0.05f;
        [SerializeField] private float[] ringDropSeconds;
        [SerializeField] private float ringDropWarningSeconds;
        [SerializeField] private float ringWidthMeters;
        [SerializeField] private float killPlaneY;

        [Header("Rank rule")]
        [SerializeField] private int lives;
        [SerializeField] private float respawnDelaySeconds;
        [SerializeField] private float invulnerabilitySeconds;
        [Tooltip("Respawn points stay at least this far inside the current floor edge (GDD 3.6).")]
        [SerializeField] private float respawnEdgeMarginMeters;
        [SerializeField] private float lastTouchWindowSeconds;
        [SerializeField] private int pointsPerRingOut;

        [Header("Network")]
        [SerializeField] private float inputRateHz;
        [SerializeField] private float snapshotRateHz;
        [SerializeField] private float interpolationBufferSeconds;

        public float FixedStepHz => fixedStepHz;
        public float Gravity => gravity;
        public float FloorFriction => floorFriction;
        public float IceFriction => iceFriction;
        public float AirControl => airControl;
        public float JumpApexMeters => jumpApexMeters;
        public float DashImpulse => dashImpulse;
        public float DashCooldownSeconds => dashCooldownSeconds;
        public float DashStateSeconds => dashStateSeconds;
        public float DashBonus => dashBonus;
        public float SquishChargeTapSeconds => squishChargeTapSeconds;
        public float SquishChargeMaxSeconds => squishChargeMaxSeconds;
        public float SquishChargeImpulseBonus => squishChargeImpulseBonus;
        public float SquishChargeImpactBonus => squishChargeImpactBonus;
        public float SquishChargeCooldownBonusSeconds => squishChargeCooldownBonusSeconds;
        public float SquishChargeSpeedMultiplier => squishChargeSpeedMultiplier;
        public float ChargeInterruptCooldownSeconds => chargeInterruptCooldownSeconds;
        public float Restitution => restitution;
        public float HitThreshold => hitThreshold;
        public float PenetrationCorrection => penetrationCorrection;
        public float PenetrationSlopMeters => penetrationSlopMeters;
        public float StunBaseSeconds => stunBaseSeconds;
        public float StunVelocitySlopeSeconds => stunVelocitySlopeSeconds;
        public float StunMinSeconds => stunMinSeconds;
        public float StunMaxSeconds => stunMaxSeconds;
        public float StunInputBufferSeconds => stunInputBufferSeconds;
        public float TimeLimitSeconds => timeLimitSeconds;
        public float OverdriveStartSeconds => overdriveStartSeconds;
        public float GoldenCentreRingSeconds => goldenCentreRingSeconds;
        public float GoldenCentreRingRadius => goldenCentreRingRadius;
        public float GoldenCentreRingTieMeters => goldenCentreRingTieMeters;
        public IReadOnlyList<float> RingDropSeconds => ringDropSeconds;
        public float RingDropWarningSeconds => ringDropWarningSeconds;
        public float RingWidthMeters => ringWidthMeters;
        public float KillPlaneY => killPlaneY;
        public int Lives => lives;
        public float RespawnDelaySeconds => respawnDelaySeconds;
        public float InvulnerabilitySeconds => invulnerabilitySeconds;
        public float RespawnEdgeMarginMeters => respawnEdgeMarginMeters;
        public float LastTouchWindowSeconds => lastTouchWindowSeconds;
        public int PointsPerRingOut => pointsPerRingOut;
        public float InputRateHz => inputRateHz;
        public float SnapshotRateHz => snapshotRateHz;
        public float InterpolationBufferSeconds => interpolationBufferSeconds;

        /// <summary>Launch speed √(2·g·h) (GDD 6.2).</summary>
        public float JumpSpeed => Mathf.Sqrt(2f * gravity * jumpApexMeters);
        public float JumpAirTime => 2f * JumpSpeed / gravity;

        /// <summary>a_max = c·μ·g (GDD 6.2).</summary>
        public float MaxAcceleration(ClassProfile fighter, float friction) => fighter.Traction * friction * gravity;
        public float SquishChargeRatio(float holdSeconds) => squishChargeMaxSeconds > squishChargeTapSeconds
            ? Mathf.Clamp01((holdSeconds - squishChargeTapSeconds) / (squishChargeMaxSeconds - squishChargeTapSeconds))
            : 0f;
        public float DashImpulseFor(float chargeRatio) => dashImpulse + squishChargeImpulseBonus * Mathf.Clamp01(chargeRatio);
        public float DashDeltaV(ClassProfile fighter, float chargeRatio = 0f) => DashImpulseFor(chargeRatio) / fighter.Mass;
        public float DashImpactBonus(float chargeRatio) => dashBonus + squishChargeImpactBonus * Mathf.Clamp01(chargeRatio);
        public float DashCooldownFor(float chargeRatio) => dashCooldownSeconds + squishChargeCooldownBonusSeconds * Mathf.Clamp01(chargeRatio);
        public float MaxDashCooldownSeconds => dashCooldownSeconds + squishChargeCooldownBonusSeconds;
        /// <summary>Velocity-scaled stun duration (v1.5): clamp(0.10 + 0.014 · Δv, 0.15, 0.38).</summary>
        public float StunSeconds(float impulse, float mass) =>
            Mathf.Clamp(stunBaseSeconds + stunVelocitySlopeSeconds * (impulse / Mathf.Max(0.001f, mass)), stunMinSeconds, stunMaxSeconds);
    }
}
