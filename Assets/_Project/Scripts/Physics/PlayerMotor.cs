using System;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Physics
{
    /// <summary>Per-fighter simulation state. Timers count 60 Hz ticks so the host stays deterministic.</summary>
    public struct MotorState
    {
        public Vector3 Velocity;
        public int DashCooldownTicks;
        public int LastDashCooldownTotalTicks;
        public int DashStateTicks;
        public float DashChargeRatio;
        public bool LastDashWasCharged;
        public int StunTicks;
        public int JumpBufferTicks;
        public int DashBufferTicks;
        public int DashHoldTicks;
        public bool IsCharging;
        public bool InBurningPatch;
        public bool AirDashUsed;
        public bool JumpHeld;
        public bool DashHeld;
    }

    /// <summary>The floor under the fighter this tick.</summary>
    public readonly struct GroundInfo
    {
        public GroundInfo(float friction, Vector3 surfaceVelocity)
        {
            Grounded = true;
            Friction = friction;
            SurfaceVelocity = surfaceVelocity;
        }

        public bool Grounded { get; }
        public float Friction { get; }
        public Vector3 SurfaceVelocity { get; }
    }

    /// <summary>
    /// Moves one fighter from <see cref="InputCommand"/> on the host (GDD 6.2, 4.4; PF01, PF03, PF04).
    /// Never reads devices. The caller (host loop) decides who may step it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class PlayerMotor : MonoBehaviour, IFighterMotor
    {
        [SerializeField] private BalanceProfile balance;
        [SerializeField] private ClassProfile fighterClass;
        [Tooltip("Layers that count as floor.")]
        [SerializeField] private LayerMask groundMask = UnityEngine.Physics.DefaultRaycastLayers;
        [Tooltip("How far below the sphere the floor is still felt, in metres.")]
        [SerializeField] private float groundProbeMeters = 0.05f;

        private Rigidbody body;
        private SphereCollider sphere;
        private MotorState state;

        public bool IsDashing => state.DashStateTicks > 0;
        public bool IsCharging => state.IsCharging;
        public float ChargeRatio => state.DashChargeRatio;
        public bool LastDashWasCharged => state.LastDashWasCharged;
        public bool IsStunned => state.StunTicks > 0;
        public bool DashReady => state.DashCooldownTicks == 0;
        public int DashCooldownTicks => state.DashCooldownTicks;
        public int LastDashCooldownTotalTicks => state.LastDashCooldownTotalTicks;
        public bool Grounded => ProbeGround().Grounded;
        public ClassProfile Class => fighterClass;
        /// <summary>Host cập nhật từ cửa sổ bảo vệ hồi sinh; không đổi input hay di chuyển.</summary>
        public bool Invulnerable { get; set; }

        public event Action ChargeInterrupted;

        public void ResetForRespawn(Vector3 position)
        {
            state = default;
            // Khi GameObject tắt, PhysX chưa có actor; OnEnable sẽ tạo lại từ Transform.
            // Cập nhật cả hai để không khôi phục pose cũ dưới kill plane khi bật lại.
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        public ClassProfile FighterClass => fighterClass;

        public void MarkInBurningPatch() => state.InBurningPatch = true;

        public bool CancelCharge()
        {
            if (!CancelCharge(ref state, balance, Time.fixedDeltaTime)) return false;
            ChargeInterrupted?.Invoke();
            return true;
        }

        public static bool CancelCharge(ref MotorState s, BalanceProfile balance, float dt)
        {
            if (!s.IsCharging) return false;
            s.IsCharging = false;
            s.DashHoldTicks = 0;
            s.DashChargeRatio = 0f;
            var recovery = Mathf.RoundToInt(balance.ChargeInterruptCooldownSeconds / dt);
            s.DashCooldownTicks = Mathf.Max(s.DashCooldownTicks, recovery);
            s.LastDashCooldownTotalTicks = s.DashCooldownTicks;
            return true;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            sphere = GetComponent<SphereCollider>();
            // The traction rule owns all horizontal braking, so PhysX must add none of its own.
            body.freezeRotation = true;
            body.linearDamping = 0f;
            sphere.sharedMaterial = new PhysicsMaterial("Fighter")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
        }

        public void Configure(BalanceProfile balanceProfile, ClassProfile classProfile)
        {
            balance = balanceProfile;
            fighterClass = classProfile;
        }

        /// <summary>Locks input for the stun of a hit (PF06). Called by the collision resolver on the host.</summary>
        public void Stun(float seconds) =>
            state.StunTicks = Mathf.Max(state.StunTicks, Mathf.RoundToInt(seconds / Time.fixedDeltaTime));

        public void Step(InputCommand command, float fixedDeltaTime)
        {
            // A corrupt command steers nothing and presses nothing; held buttons stay held.
            if (!command.HasValidValues)
                command = new InputCommand(command.Sequence, Vector2.zero, state.JumpHeld, state.DashHeld, false, 0f);

            state.Velocity = body.linearVelocity;
            Tick(ref state, command, ProbeGround(), balance, fighterClass, fixedDeltaTime);
            body.linearVelocity = state.Velocity;
        }

        private GroundInfo ProbeGround()
        {
            var origin = body.position + sphere.center;
            // Another fruit is never a floor: fighter contacts belong to the CollisionResolver.
            var mask = groundMask & ~(1 << CollisionResolver.FighterLayer);
            if (!UnityEngine.Physics.Raycast(origin, Vector3.down, out var hit, sphere.radius + groundProbeMeters,
                    mask, QueryTriggerInteraction.Ignore))
                return default;

            // A floor says how slippery it is through its physics material (ice, GDD 6.2); bare floors use μ.
            var material = hit.collider.sharedMaterial;
            var friction = material != null ? material.dynamicFriction : balance.FloorFriction;
            // A hazard floor (turntable, ring) states its own v_surface = ω × r_c; other bodies report PhysX velocity.
            var motion = hit.collider.GetComponentInParent<ISurfaceMotion>();
            var surface = motion != null ? motion.VelocityAt(hit.point)
                : hit.rigidbody != null ? hit.rigidbody.GetPointVelocity(hit.point) : Vector3.zero;
            return new GroundInfo(friction, surface);
        }

        /// <summary>One host tick: jump, dash / squish-charge, then movement (GDD 4.4, v1.5). Pure, so EditMode tests can drive it.</summary>
        public static void Tick(ref MotorState s, InputCommand command, GroundInfo ground,
            BalanceProfile balance, ClassProfile fighter, float dt)
        {
            var stunned = s.StunTicks > 0;
            if (stunned)
            {
                CancelCharge(ref s, balance, dt);
                s.DashHoldTicks = 0;
            }
            // A press counts on its own tick, or for the buffer window when it arrives during stun.
            var pressLife = stunned ? Mathf.RoundToInt(balance.StunInputBufferSeconds / dt) : 1;
            if (command.Jump && !s.JumpHeld) s.JumpBufferTicks = pressLife;
            var dashPressedThisTick = command.DashHeld && !s.DashHeld;
            if (dashPressedThisTick && stunned) s.DashBufferTicks = pressLife;
            s.JumpHeld = command.Jump;
            s.DashHeld = command.DashHeld && !command.DashReleased;
            if (ground.Grounded) s.AirDashUsed = false;

            var yaw = Quaternion.Euler(0f, command.YawDegrees, 0f);
            var steer = stunned ? Vector3.zero : yaw * new Vector3(command.Move.x, 0f, command.Move.y);

            if (!stunned && !s.IsCharging && s.JumpBufferTicks > 0 && ground.Grounded)
            {
                s.Velocity.y = balance.JumpSpeed;
                s.JumpBufferTicks = 0;
            }

            // Host-side hold/cooldown validation: tap (< 0.15 s) = Quick Dash; hold (0.15–0.80 s) = Squish-Charge.
            if (!stunned)
            {
                if (s.DashBufferTicks > 0 && s.DashCooldownTicks == 0 && (ground.Grounded || !s.AirDashUsed))
                {
                    s.DashBufferTicks = 0;
                    if (!command.DashHeld || command.DashReleased || !ground.Grounded)
                    {
                        LaunchDash(ref s, steer, yaw, 0f, false, ground.Grounded, balance, fighter, dt);
                    }
                    else
                    {
                        s.DashHoldTicks = 1;
                        s.IsCharging = false;
                        s.DashChargeRatio = 0f;
                    }
                }
                else if (dashPressedThisTick && s.DashCooldownTicks == 0)
                {
                    if (!ground.Grounded)
                    {
                        if (!s.AirDashUsed)
                            LaunchDash(ref s, steer, yaw, 0f, false, false, balance, fighter, dt);
                    }
                    else
                    {
                        s.DashHoldTicks = 1;
                        s.IsCharging = false;
                        s.DashChargeRatio = 0f;
                    }
                }
                else if (!dashPressedThisTick && command.DashHeld && s.DashHoldTicks > 0)
                {
                    if (s.InBurningPatch)
                    {
                        CancelCharge(ref s, balance, dt);
                    }
                    else if (!ground.Grounded)
                    {
                        if (s.IsCharging)
                            LaunchDash(ref s, steer, yaw, s.DashChargeRatio, true, false, balance, fighter, dt);
                        else if (!s.AirDashUsed && s.DashCooldownTicks == 0)
                            LaunchDash(ref s, steer, yaw, 0f, false, false, balance, fighter, dt);
                    }
                    else
                    {
                        s.DashHoldTicks++;
                        var holdSeconds = s.DashHoldTicks * dt;
                        if (holdSeconds >= balance.SquishChargeTapSeconds - dt * 0.1f)
                        {
                            s.IsCharging = true;
                            s.DashChargeRatio = balance.SquishChargeRatio(holdSeconds);
                        }
                    }
                }

                if (s.DashHoldTicks > 0 && (!command.DashHeld || command.DashReleased))
                {
                    if (s.IsCharging)
                    {
                        LaunchDash(ref s, steer, yaw, s.DashChargeRatio, true, ground.Grounded, balance, fighter, dt);
                    }
                    else if (s.DashCooldownTicks == 0 && (ground.Grounded || !s.AirDashUsed))
                    {
                        LaunchDash(ref s, steer, yaw, 0f, false, ground.Grounded, balance, fighter, dt);
                    }
                    else
                    {
                        s.DashHoldTicks = 0;
                        s.IsCharging = false;
                        if (s.DashStateTicks == 0) s.DashChargeRatio = 0f;
                    }
                }
            }

            var maxAcceleration = ground.Grounded
                ? balance.MaxAcceleration(fighter, ground.Friction)
                : balance.MaxAcceleration(fighter, balance.FloorFriction) * balance.AirControl;
            var surface = ground.Grounded ? ground.SurfaceVelocity : Vector3.zero;
            var maxSpeed = s.IsCharging ? fighter.MaxSpeed * balance.SquishChargeSpeedMultiplier : fighter.MaxSpeed;
            var target = new Vector3(surface.x, 0f, surface.z) + maxSpeed * steer;
            var horizontal = Traction(new Vector3(s.Velocity.x, 0f, s.Velocity.z), target, maxAcceleration * dt);
            s.Velocity = new Vector3(horizontal.x, s.Velocity.y, horizontal.z);

            if (s.DashCooldownTicks > 0) s.DashCooldownTicks--;
            if (s.DashStateTicks > 0)
            {
                s.DashStateTicks--;
                if (s.DashStateTicks == 0 && !s.IsCharging) s.DashChargeRatio = 0f;
            }
            if (s.StunTicks > 0) s.StunTicks--;
            if (s.JumpBufferTicks > 0) s.JumpBufferTicks--;
            if (s.DashBufferTicks > 0) s.DashBufferTicks--;
            s.InBurningPatch = false;
        }

        private static void LaunchDash(ref MotorState s, Vector3 steer, Quaternion yaw, float chargeRatio, bool charged,
            bool grounded, BalanceProfile balance, ClassProfile fighter, float dt)
        {
            var direction = steer.sqrMagnitude > 0f ? steer.normalized : yaw * Vector3.forward;
            s.Velocity += direction * balance.DashDeltaV(fighter, chargeRatio);
            s.DashCooldownTicks = Mathf.RoundToInt(balance.DashCooldownFor(chargeRatio) / dt);
            s.LastDashCooldownTotalTicks = s.DashCooldownTicks;
            s.DashStateTicks = Mathf.RoundToInt(balance.DashStateSeconds / dt);
            s.DashChargeRatio = chargeRatio;
            s.LastDashWasCharged = charged;
            s.AirDashUsed = !grounded;
            s.DashHoldTicks = 0;
            s.IsCharging = false;
            s.DashBufferTicks = 0;
        }

        /// <summary>v ← v + clampLength(v_target − v, a_max·Δt) (GDD 6.2).</summary>
        public static Vector3 Traction(Vector3 velocity, Vector3 target, float maxDelta) =>
            velocity + Vector3.ClampMagnitude(target - velocity, maxDelta);
    }
}
