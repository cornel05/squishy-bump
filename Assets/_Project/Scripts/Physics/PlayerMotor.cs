using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Physics
{
    /// <summary>Per-fighter simulation state. Timers count 60 Hz ticks so the host stays deterministic.</summary>
    public struct MotorState
    {
        public Vector3 Velocity;
        public int DashCooldownTicks;
        public int SpentDashCharges;
        public ulong DashSequence;
        public int DashStateTicks;
        public int StunTicks;
        public int JumpBufferTicks;
        public int DashBufferTicks;
        public bool AirDashUsed;
        public bool JumpHeld;
        public bool DashHeld;
        public bool DashPending;
        public Vector3 FixedDashDirection;
        public Vector3 DashWindupDirection;
        public int DashWindupTicks;
        public int DashChargeTicks;
        public float LaunchedDashCharge;
        public float StoredDashImpulse;
        public ulong StoredDashSource;
        public float ActiveRepayImpulse;
        public ulong ActiveRepaySource;
        /// <summary>Ticks left of the progressive brake after a dash (D138); 0 when none.</summary>
        public int DashBrakeTicks;
        /// <summary>Speed shed per second during that brake.</summary>
        public float DashBrakeDecel;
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
        private Vector3 dashStartPosition;
        private float dashDistance;
        private float dashTravelSpeed;
        private float lastDashTravel;
        private int dashStalledTicks;
        private const float DashDistanceTolerance = 0.001f;
        private const int DashStallLimit = 2;

        public bool IsDashing => state.DashStateTicks > 0;
        public bool IsStunned => state.StunTicks > 0;
        public bool DashReady => fighterClass.HasDash && DashCharges > 0 && !IsPreparingDash;
        public bool IsPreparingDash => state.DashWindupTicks > 0;
        public int DashCharges => fighterClass.DashCapacity > 1
            ? fighterClass.DashCapacity - state.SpentDashCharges : state.DashCooldownTicks == 0 ? 1 : 0;
        internal ulong DashSequence => state.DashSequence;
        public int DashCooldownTicks => state.DashCooldownTicks;
        public float DashChargeProgress => state.DashPending
            ? Mathf.Clamp01(state.DashChargeTicks * Time.fixedDeltaTime / fighterClass.DashChargeSeconds) : -1f;
        public float LaunchedDashCharge => state.LaunchedDashCharge;
        internal float StoredDashImpulse => state.StoredDashImpulse;
        internal ulong StoredDashSource => state.StoredDashSource;
        internal float ActiveRepayImpulse => state.ActiveRepayImpulse;
        internal ulong ActiveRepaySource => state.ActiveRepaySource;
        public bool Grounded => ProbeGround().Grounded;
        public ClassProfile Class => fighterClass;
        /// <summary>Host cập nhật từ cửa sổ bảo vệ hồi sinh; không đổi input hay di chuyển.</summary>
        public bool Invulnerable { get; set; }
        public bool UseSurfaceVelocity { get; set; } = true;
        /// <summary>Per-level multiplier on dash launch speed (the fixed dash distance does not change).</summary>
        public float DashScale { get; set; } = 1f;
        /// <summary>Per-level multiplier on top speed and acceleration.</summary>
        public float SpeedScale { get; set; } = 1f;

        public void ResetForRespawn(Vector3 position)
        {
            var dashSequence = state.DashSequence;
            state = default;
            state.DashSequence = dashSequence + 2;
            // A button still held from before the knockout is not a new press.
            state.JumpHeld = state.DashHeld = true;
            // Khi GameObject tắt, PhysX chưa có actor; OnEnable sẽ tạo lại từ Transform.
            // Cập nhật cả hai để không khôi phục pose cũ dưới kill plane khi bật lại.
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        public ClassProfile FighterClass => fighterClass;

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

        // A Rigidbody keeps its velocity across deactivation and ignores writes while off: drop it on return.
        private void OnEnable()
        {
            if (body.isKinematic) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        public void Configure(BalanceProfile balanceProfile, ClassProfile classProfile)
        {
            balance = balanceProfile;
            fighterClass = classProfile;
        }

        /// <summary>Locks input for the stun of a hit (PF06). Called by the collision resolver on the host.</summary>
        public void Stun(float seconds)
        {
            state.StunTicks = Mathf.Max(state.StunTicks, Mathf.RoundToInt(seconds / Time.fixedDeltaTime));
            if (state.StunTicks > 0) state.DashPending = false;
        }

        internal void StoreDashHit(ulong source, float impulse)
        {
            if (fighterClass.DashRepaySameTargetScale <= 0f) return;
            state.StoredDashSource = source;
            state.StoredDashImpulse = impulse;
        }

        internal void ConsumeActiveRepay() => state.ActiveRepayImpulse = 0f;

        /// <summary>A knocked-out attacker loses the ×1.5 mark; the stored hit stays usable at ×1 (D123).</summary>
        internal void ForgetDashSource(ulong id)
        {
            if (state.StoredDashSource == id) state.StoredDashSource = ulong.MaxValue;
            if (state.ActiveRepaySource == id) state.ActiveRepaySource = ulong.MaxValue;
        }

        public void Step(InputCommand command, float fixedDeltaTime)
        {
            // A corrupt command steers nothing and presses nothing; held buttons stay held.
            if (!command.HasValidValues)
                command = new InputCommand(command.Sequence, Vector2.zero, state.JumpHeld, state.DashHeld, 0f);

            var previousDash = state.DashSequence;
            var remaining = 0f;
            var direction = state.FixedDashDirection;
            if (IsDashing && direction != Vector3.zero)
            {
                var traveled = Vector3.Dot(body.position - dashStartPosition, direction);
                remaining = dashDistance - traveled;
                dashStalledTicks = traveled - lastDashTravel < DashDistanceTolerance ? dashStalledTicks + 1 : 0;
                lastDashTravel = traveled;
                // Tick's countdown is only an estimate. The host keeps the dash active
                // until the body reaches the endpoint or can no longer make progress.
                state.DashStateTicks = remaining <= DashDistanceTolerance || IsStunned || dashStalledTicks >= DashStallLimit
                    ? 1 : 2;
            }
            state.Velocity = body.linearVelocity;
            Tick(ref state, command, ProbeGround(), balance, fighterClass, fixedDeltaTime, DashScale, SpeedScale);
            if (IsDashing && state.FixedDashDirection != Vector3.zero)
            {
                direction = state.FixedDashDirection;
                if (state.DashSequence != previousDash)
                {
                    dashStartPosition = body.position;
                    dashDistance = Mathf.Lerp(fighterClass.QuickDashDistance, fighterClass.ChargedDashDistance, state.LaunchedDashCharge);
                    dashTravelSpeed = Vector3.Dot(state.Velocity, direction);
                    lastDashTravel = 0f;
                    dashStalledTicks = 0;
                    remaining = dashDistance;
                }
                var speed = Mathf.Min(dashTravelSpeed, remaining / fixedDeltaTime);
                state.Velocity += (speed - Vector3.Dot(state.Velocity, direction)) * direction;
            }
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
            var surface = !UseSurfaceVelocity ? Vector3.zero : motion != null ? motion.VelocityAt(hit.point)
                : hit.rigidbody != null ? hit.rigidbody.GetPointVelocity(hit.point) : Vector3.zero;
            return new GroundInfo(friction, surface);
        }

        /// <summary>One host tick: jump, dash, then movement (GDD 4.4). Pure, so EditMode tests can drive it.</summary>
        public static void Tick(ref MotorState s, InputCommand command, GroundInfo ground,
            BalanceProfile balance, ClassProfile fighter, float dt, float dashScale = 1f, float speedScale = 1f)
        {
            var stunned = s.StunTicks > 0;
            // A press counts on its own tick, or for the buffer window when it arrives during stun.
            var pressLife = stunned ? Mathf.RoundToInt(balance.StunInputBufferSeconds / dt) : 1;
            if (command.Jump && !s.JumpHeld) s.JumpBufferTicks = pressLife;
            var pressedDash = command.Dash && !s.DashHeld;
            var chargeDash = fighter.DashChargeSeconds > 0f;
            var charge = 0f;
            var windup = fighter.DashWindupSeconds > 0f;
            // A dash press stays valid for the buffer window, so one that lands just before the cooldown, stun or landing
            // ends still counts (D131). The jump keeps its own one-tick press.
            if (pressedDash) s.DashBufferTicks = Mathf.Max(1, Mathf.RoundToInt(balance.StunInputBufferSeconds / dt));
            s.JumpHeld = command.Jump;
            s.DashHeld = command.Dash;
            if (ground.Grounded) s.AirDashUsed = false;

            var yaw = Quaternion.Euler(0f, command.YawDegrees, 0f);
            var steer = stunned ? Vector3.zero : yaw * new Vector3(command.Move.x, 0f, command.Move.y);

            var jumped = !stunned && s.JumpBufferTicks > 0 && ground.Grounded;
            if (jumped)
            {
                s.Velocity.y = balance.JumpSpeed;
                s.JumpBufferTicks = 0;
            }

            var hasDash = fighter.DashCapacity > 1
                ? s.SpentDashCharges < fighter.DashCapacity : s.DashCooldownTicks == 0;
            var canDash = fighter.HasDash && !stunned && hasDash && (ground.Grounded || !s.AirDashUsed);
            var launch = canDash && s.DashBufferTicks > 0;
            if (chargeDash)
            {
                var requiredTicks = Mathf.CeilToInt(fighter.DashChargeSeconds / dt);
                // A charge may start in the air too (the once-per-airtime rule is in canDash) and survives a lost ground
                // contact, so a release is never thrown away (D131).
                if (s.DashPending && (!canDash || jumped)) s.DashPending = false;
                if (!s.DashPending && s.DashBufferTicks > 0 && canDash && !jumped)
                {
                    s.DashPending = true;
                    s.DashChargeTicks = 0;
                    s.DashBufferTicks = 0;
                }
                else if (s.DashPending && command.Dash)
                    s.DashChargeTicks = Mathf.Min(s.DashChargeTicks + 1, requiredTicks);

                launch = s.DashPending && !command.Dash;
                // Distance, speed and impact grow with how long Shift was held, up to the full charge.
                charge = launch ? Mathf.Clamp01(s.DashChargeTicks / (float)requiredTicks) : 0f;
                if (!command.Dash) s.DashPending = false;
            }

            var direction = steer.sqrMagnitude > 0f ? steer.normalized : yaw * Vector3.forward;
            if (windup)
            {
                if (stunned) s.DashWindupTicks = 0;
                if (s.DashWindupTicks > 0)
                {
                    launch = --s.DashWindupTicks == 0 && canDash;
                    direction = s.DashWindupDirection;
                }
                else if (launch)
                {
                    s.DashWindupTicks = Mathf.Max(1, Mathf.RoundToInt(fighter.DashWindupSeconds / dt));
                    s.DashWindupDirection = direction;
                    launch = false;
                }
            }

            if (launch)
            {
                s.ActiveRepayImpulse = s.StoredDashImpulse;
                s.ActiveRepaySource = s.StoredDashSource;
                s.StoredDashImpulse = 0f;
                s.LaunchedDashCharge = charge;
                s.DashSequence++;
                if (fighter.DashCapacity > 1) s.SpentDashCharges++;
                if (s.DashCooldownTicks == 0)
                    s.DashCooldownTicks = Mathf.RoundToInt(balance.DashCooldownFor(fighter) / dt);
                s.DashStateTicks = Mathf.RoundToInt(balance.DashStateSeconds / dt);
                var distance = Mathf.Lerp(fighter.QuickDashDistance, fighter.ChargedDashDistance, charge);
                if (distance > 0f)
                {
                    var speed = Mathf.Lerp(balance.QuickDashSpeed(fighter), balance.DashDeltaV(fighter), charge) * dashScale;
                    s.DashStateTicks = Mathf.Max(1, Mathf.RoundToInt(distance / (speed * dt)));
                    s.FixedDashDirection = direction;
                    var launchSpeed = distance / (s.DashStateTicks * dt);
                    s.Velocity = direction * launchSpeed + Vector3.up * s.Velocity.y;
                    // The timer is decremented before PhysX integrates this tick.
                    s.DashStateTicks++;
                }
                else
                {
                    s.FixedDashDirection = Vector3.zero;
                    s.Velocity += direction * (balance.QuickDashSpeed(fighter) * dashScale);
                }
                s.AirDashUsed = !ground.Grounded;
                s.DashBufferTicks = 0;
            }

            // Only a held charge plants the fighter; the short Normal windup keeps its run so the dash does not stutter (D126).
            if (s.DashPending) steer = Vector3.zero;
            // A dash is committed: steering elsewhere must not cancel its momentum on the last tick.
            else if (s.DashStateTicks > 0 && s.FixedDashDirection != Vector3.zero && steer != Vector3.zero)
                steer = s.FixedDashDirection;

            var maxAcceleration = ground.Grounded
                ? balance.MaxAcceleration(fighter, ground.Friction)
                : balance.MaxAcceleration(fighter, balance.FloorFriction) * balance.AirControl;
            var surface = ground.Grounded ? ground.SurfaceVelocity : Vector3.zero;
            var target = new Vector3(surface.x, 0f, surface.z) + (fighter.MaxSpeed * speedScale) * steer;
            var horizontal = new Vector3(s.Velocity.x, 0f, s.Velocity.z);
            // Stun, a jump, a fall or a new dash ends the brake; a wall stop just leaves nothing to brake.
            if (stunned || jumped || !ground.Grounded || launch) s.DashBrakeTicks = 0;
            if (s.FixedDashDirection == Vector3.zero || s.DashStateTicks <= 1)
            {
                var snapped = false;
                // PhysX can change the launch speed during contact. End the forward boost
                // while preserving lateral motion and knockback that interrupts the dash.
                if (s.DashStateTicks == 1 && !stunned && Vector3.Dot(horizontal, s.FixedDashDirection) > 0f)
                {
                    if (fighter.DashBrakeSeconds > 0f)
                    {
                        // Progressive brake (D138): shed the dash speed over DashBrakeSeconds, bending toward the steering target.
                        s.DashBrakeTicks = Mathf.Max(1, Mathf.RoundToInt(fighter.DashBrakeSeconds / dt));
                        s.DashBrakeDecel = horizontal.magnitude / (s.DashBrakeTicks * dt);
                    }
                    else
                    {
                        // The dash ends with a brake, below run speed for classes with an exit scale (D128).
                        var exit = new Vector3(surface.x, 0f, surface.z)
                            + (fighter.MaxSpeed * speedScale * fighter.DashExitSpeedScale) * steer;
                        horizontal += Vector3.Project(exit - horizontal, s.FixedDashDirection);
                        snapped = true;
                    }
                }
                if (s.DashBrakeTicks > 0)
                {
                    // Ice stretches the slide like any other braking: the rate follows the floor's grip.
                    var braking = s.DashBrakeDecel * ground.Friction / balance.FloorFriction;
                    horizontal = Traction(horizontal, target, Mathf.Max(maxAcceleration * speedScale, braking) * dt);
                    s.DashBrakeTicks--;
                }
                else if (!snapped)
                    horizontal = Traction(horizontal, target, maxAcceleration * speedScale * dt);
            }
            s.Velocity = new Vector3(horizontal.x, s.Velocity.y, horizontal.z);

            if (s.DashCooldownTicks > 0 && --s.DashCooldownTicks == 0 && s.SpentDashCharges > 0)
            {
                s.SpentDashCharges--;
                if (s.SpentDashCharges > 0)
                    s.DashCooldownTicks = Mathf.RoundToInt(balance.DashCooldownFor(fighter) / dt);
            }
            if (s.DashStateTicks > 0 && --s.DashStateTicks == 0) s.ActiveRepayImpulse = 0f;
            if (s.StunTicks > 0) s.StunTicks--;
            if (s.JumpBufferTicks > 0) s.JumpBufferTicks--;
            if (s.DashBufferTicks > 0) s.DashBufferTicks--;
        }

        /// <summary>v ← v + clampLength(v_target − v, a_max·Δt) (GDD 6.2).</summary>
        public static Vector3 Traction(Vector3 velocity, Vector3 target, float maxDelta) =>
            velocity + Vector3.ClampMagnitude(target - velocity, maxDelta);
    }
}
