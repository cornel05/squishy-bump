using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Physics;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Tests.EditMode
{
    /// <summary>SB-10: the pure tick of PlayerMotor against GDD 6.2 and 4.4, using the real balance assets.</summary>
    public sealed class PlayerMotorTests
    {
        const float Dt = 1f / 60f;
        const string Data = "Assets/_Project/Data";

        static readonly BalanceProfile Balance =
            AssetDatabase.LoadAssetAtPath<BalanceProfile>($"{Data}/Balance/BalanceProfile.asset");
        static ClassProfile Class(string name) =>
            AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Data}/Classes/{name}.asset");

        static GroundInfo Floor => new GroundInfo(Balance.FloorFriction, Vector3.zero);
        static GroundInfo Ice => new GroundInfo(Balance.IceFriction, Vector3.zero);
        static GroundInfo Air => default;

        static InputCommand Command(Vector2 move = default, bool jump = false, bool dash = false, float yaw = 0f) =>
            new InputCommand(0, move, jump, dash, yaw);

        static void Tick(ref MotorState state, InputCommand command, GroundInfo ground, string fighter = "Normal") =>
            PlayerMotor.Tick(ref state, command, ground, Balance, Class(fighter), Dt);

        /// <summary>Starts a dash and, for charge classes, taps the key so it launches at zero charge.</summary>
        static void Launch(ref MotorState state, GroundInfo ground, string fighter, Vector2 move = default, float yaw = 0f)
        {
            Tick(ref state, Command(move, dash: true, yaw: yaw), ground, fighter);
            if (Class(fighter).DashChargeSeconds > 0f) Tick(ref state, Command(move, yaw: yaw), ground, fighter);
        }

        [TestCase("Heavy", 9.6f)]
        [TestCase("Normal", 12f)]
        [TestCase("Light", 14.4f)]
        public void Move_OnFloor_AcceleratesByClassTraction(string fighter, float maxAcceleration)
        {
            var state = new MotorState();

            Tick(ref state, Command(Vector2.up), Floor, fighter);

            Assert.That(state.Velocity.z, Is.EqualTo(maxAcceleration * Dt).Within(1e-4f));
            Assert.That(state.Velocity.x, Is.Zero.Within(1e-5f));
        }

        [Test]
        public void Move_OnIce_AcceleratesAtHalfTheFloorRate()
        {
            var floor = new MotorState();
            var ice = new MotorState();

            Tick(ref floor, Command(Vector2.up), Floor);
            Tick(ref ice, Command(Vector2.up), Ice);

            Assert.That(ice.Velocity.z, Is.EqualTo(floor.Velocity.z / 2f).Within(1e-5f));
        }

        [Test]
        public void Move_HeldForOneSecond_SettlesAtMaxSpeed()
        {
            var state = new MotorState();

            for (var i = 0; i < 60; i++) Tick(ref state, Command(Vector2.up), Floor);

            Assert.That(state.Velocity.magnitude, Is.EqualTo(Class("Normal").MaxSpeed).Within(1e-3f));
        }

        [Test]
        public void Move_WithYaw_IsCameraRelative()
        {
            var state = new MotorState();

            Tick(ref state, Command(Vector2.up, yaw: 90f), Floor);

            Assert.That(state.Velocity.x, Is.GreaterThan(0f));
            Assert.That(state.Velocity.z, Is.Zero.Within(1e-5f));
        }

        [Test]
        public void Move_InAir_UsesThirtyPercentControl()
        {
            var ground = new MotorState();
            var air = new MotorState();

            Tick(ref ground, Command(Vector2.up), Floor);
            Tick(ref air, Command(Vector2.up), Air);

            Assert.That(air.Velocity.z, Is.EqualTo(ground.Velocity.z * Balance.AirControl).Within(1e-5f));
        }

        [Test]
        public void NoInput_BrakesTowardSurfaceVelocity()
        {
            var state = new MotorState { Velocity = new Vector3(3f, 0f, 0f) };
            var turntable = new GroundInfo(Balance.FloorFriction, new Vector3(0f, 0f, 1f));

            for (var i = 0; i < 60; i++) Tick(ref state, Command(), turntable);

            Assert.That(state.Velocity.x, Is.Zero.Within(1e-4f));
            Assert.That(state.Velocity.z, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void Traction_ClampsVelocityChange()
        {
            var result = PlayerMotor.Traction(Vector3.zero, new Vector3(6f, 0f, 0f), 0.2f);

            Assert.That(result, Is.EqualTo(new Vector3(0.2f, 0f, 0f)));
        }

        [Test]
        public void Jump_OnGround_SetsLaunchSpeedOncePerPress()
        {
            var state = new MotorState();

            Tick(ref state, Command(jump: true), Floor);
            Assert.That(state.Velocity.y, Is.EqualTo(6.93f).Within(0.005f));

            // Still held on the next grounded tick: no second launch.
            state.Velocity.y = 0f;
            Tick(ref state, Command(jump: true), Floor);
            Assert.That(state.Velocity.y, Is.Zero);
        }

        [Test]
        public void Jump_InAir_IsIgnored()
        {
            var state = new MotorState();

            Tick(ref state, Command(jump: true), Air);

            Assert.That(state.Velocity.y, Is.Zero);
        }

        [Test]
        public void NormalDash_TravelsItsFullDistanceInAir()
        {
            var state = new MotorState();
            var normal = Class("Normal");

            Tick(ref state, Command(dash: true), Air);
            var ticks = Mathf.RoundToInt(normal.QuickDashDistance / (Balance.QuickDashSpeed(normal) * Dt));
            Assert.That(state.DashStateTicks, Is.EqualTo(ticks));
            var travel = 0f;
            while (state.DashStateTicks > 0)
            {
                travel += state.Velocity.z * Dt;
                Tick(ref state, Command(), Air);
            }
            Assert.That(travel, Is.EqualTo(normal.QuickDashDistance).Within(0.001f));
        }

        [Test]
        public void HeavyDash_DoesNothing()
        {
            var state = new MotorState();
            for (var i = 0; i < 90; i++) Tick(ref state, Command(move: Vector2.up, dash: i < 45), Floor, "Heavy");

            Assert.That(state.DashSequence, Is.Zero);
            Assert.That(state.DashCooldownTicks, Is.Zero);
            Assert.That(state.DashPending, Is.False);
            Assert.That(state.Velocity.z, Is.EqualTo(Class("Heavy").MaxSpeed).Within(1e-3f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LightDash_StunOrJumpCancelsChargeUntilNewPress(bool stun)
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true), Floor, "Light");
            if (stun) state.StunTicks = 1;
            Tick(ref state, Command(jump: !stun, dash: true), Floor, "Light");
            Tick(ref state, Command(), Floor, "Light");
            Assert.That(state.DashStateTicks, Is.Zero);
            Assert.That(state.DashCooldownTicks, Is.Zero);
        }

        [Test]
        public void LightDash_PartialChargeTravelsProportionalDistance()
        {
            var light = Class("Light");
            var state = new MotorState();
            var half = Mathf.CeilToInt(light.DashChargeSeconds / Dt) / 2 + 1;
            for (var i = 0; i < half; i++) Tick(ref state, Command(dash: true), Floor, "Light");
            Tick(ref state, Command(), Floor, "Light");
            Assert.That(state.LaunchedDashCharge, Is.EqualTo(0.5f).Within(0.05f));
            var travel = 0f;
            while (state.DashStateTicks > 0)
            {
                travel += state.Velocity.z * Dt;
                Tick(ref state, Command(), Floor, "Light");
            }
            Assert.That(travel, Is.EqualTo(Mathf.Lerp(light.QuickDashDistance, light.ChargedDashDistance, state.LaunchedDashCharge))
                .Within(0.001f));
        }

        [Test]
        public void NormalDash_DuringCooldown_IsRejectedUntilTwoPointFiveSeconds()
        {
            var state = new MotorState();
            var cooldownTicks = Mathf.RoundToInt(Balance.DashCooldownSeconds / Dt);
            Tick(ref state, Command(dash: true), Floor);

            // A client spamming presses on every other tick gains nothing.
            for (var i = 1; i < cooldownTicks; i++)
            {
                state.Velocity = Vector3.zero;
                Tick(ref state, Command(dash: i % 2 == 0), Floor);
                Assert.That(state.Velocity, Is.EqualTo(Vector3.zero), $"tick {i}");
            }

            Tick(ref state, Command(), Floor);
            Tick(ref state, Command(dash: true), Floor);
            for (var i = 0; i < 12; i++) Tick(ref state, Command(), Floor);
            Assert.That(state.DashSequence, Is.EqualTo(2ul));
            Assert.That(state.Velocity.z, Is.GreaterThan(0f));
        }

        [Test]
        public void NormalDash_LaunchesAtOnceAndTravelsItsFullDistance()
        {
            var state = new MotorState();
            var normal = Class("Normal");
            Tick(ref state, Command(Vector2.up, dash: true), Ice);
            Assert.That(state.DashWindupTicks, Is.Zero);
            Assert.That(state.DashStateTicks, Is.GreaterThan(0));
            Assert.That(state.DashCooldownTicks, Is.GreaterThan(0));
            var travel = Vector3.zero;
            for (var i = 0; state.DashStateTicks > 0; i++)
            {
                travel += state.Velocity * Dt;
                Tick(ref state, i < 5 ? Command(Vector2.right) : Command(), Ice);
            }
            Assert.That(travel.z, Is.EqualTo(normal.QuickDashDistance).Within(0.001f));
            Assert.That(travel.x, Is.Zero.Within(0.001f));
            Assert.That(state.Velocity.z, Is.GreaterThan(0.5f * normal.QuickDashDistance), "the end brakes progressively, it does not snap (D138)");
        }

        [Test]
        public void NormalDash_WhileRunning_NeverSlowsBeforeOrDuringTheDash()
        {
            var state = new MotorState { Velocity = new Vector3(0f, 0f, 6f) };
            Tick(ref state, Command(Vector2.up, dash: true), Floor);
            for (var i = 0; i < 200 && state.DashStateTicks > 1; i++)
            {
                Assert.That(state.Velocity.z, Is.GreaterThanOrEqualTo(6f - 0.001f), $"tick {i}");
                Tick(ref state, Command(Vector2.up), Floor);
            }
        }

        [Test]
        public void NormalRepay_IsSpentByTheNextDashEvenOnMiss()
        {
            var state = new MotorState { StoredDashImpulse = 80f, StoredDashSource = 2 };
            Tick(ref state, Command(dash: true), Floor);
            Assert.That(state.StoredDashImpulse, Is.Zero);
            Assert.That(state.ActiveRepayImpulse, Is.EqualTo(80f));
            Assert.That(state.ActiveRepaySource, Is.EqualTo(2ul));
            while (state.DashStateTicks > 0) Tick(ref state, Command(), Floor);
            Assert.That(state.ActiveRepayImpulse, Is.Zero);
        }

        [Test]
        public void LightDash_RequiresCooldownBeforeNextUse()
        {
            var state = new MotorState();
            Launch(ref state, Floor, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(1ul));
            Assert.That(state.DashCooldownTicks, Is.EqualTo(Mathf.RoundToInt(Class("Light").DashCooldownOverrideSeconds / Dt) - 1));
            Launch(ref state, Floor, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(1ul));
            while (state.DashCooldownTicks > 0) Tick(ref state, Command(), Floor, "Light");
            Launch(ref state, Floor, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(2ul));
        }

        [Test]
        public void Dash_InAir_IsAllowedOncePerAirtime()
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true), Air);
            state.DashCooldownTicks = 0;
            Tick(ref state, Command(), Air);
            state.Velocity = Vector3.zero;

            Tick(ref state, Command(dash: true), Air);
            Assert.That(state.Velocity, Is.EqualTo(Vector3.zero));
            Assert.That(state.DashSequence, Is.EqualTo(1ul));

            Tick(ref state, Command(), Floor);
            Tick(ref state, Command(dash: true), Air);
            Assert.That(state.Velocity.z, Is.GreaterThan(0f));
        }

        [Test]
        public void LightDash_ChargesAndLaunchesInTheAirOncePerAirtime()
        {
            var state = new MotorState();
            Launch(ref state, Air, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(1ul));
            state.DashCooldownTicks = 0;

            Launch(ref state, Air, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(1ul), "a second air dash needs a landing");
            Tick(ref state, Command(), Floor, "Light");
            Launch(ref state, Air, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(2ul));
        }

        [Test]
        public void JumpDashMove_InOneTick_AllApplyInOrder()
        {
            var state = new MotorState();
            var normal = Class("Normal");

            Tick(ref state, Command(Vector2.right, jump: true, dash: true), Floor);

            // Jump provides vertical velocity, while dash controls the horizontal travel.
            Assert.That(state.Velocity.y, Is.EqualTo(Balance.JumpSpeed));
            var expected = normal.QuickDashDistance / (state.DashStateTicks * Dt);
            Assert.That(state.Velocity.x, Is.EqualTo(expected).Within(1e-4f));
            Assert.That(state.AirDashUsed, Is.False);
        }

        [TestCase(1f, 0f)]
        [TestCase(0f, -1f)]
        public void Dash_SteeringElsewhere_KeepsDashDirectionUntilTheEnd(float x, float z)
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true, yaw: 90f), Floor);
            var steer = Command(new Vector2(x, z), yaw: 90f);
            var direction = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;

            while (state.DashStateTicks > 0)
            {
                Tick(ref state, steer, Floor);
                Assert.That(Vector3.Dot(state.Velocity, direction), Is.GreaterThan(1f));
                Assert.That(Vector3.Cross(state.Velocity, direction).magnitude, Is.LessThan(1e-4f));
            }
        }

        [Test]
        public void LightDashEnd_HoldingForward_DropsToFractionOfRunSpeed()
        {
            var state = new MotorState();
            var held = Command(Vector2.up);
            Launch(ref state, Floor, "Light", Vector2.up);
            for (var i = 0; i < 120 && state.DashStateTicks == 0; i++) Tick(ref state, held, Floor, "Light");
            while (state.DashStateTicks > 0) Tick(ref state, held, Floor, "Light");

            Assert.That(Class("Light").DashBrakeSeconds, Is.Zero);
            Assert.That(state.Velocity.z, Is.EqualTo(0.45f * Class("Light").MaxSpeed).Within(1e-3f));
        }

        /// <summary>Runs a Normal dash to its end and returns the state on the first tick after it.</summary>
        static MotorState NormalDashEnd(Vector2 steer, out float dashSpeed)
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true), Floor);
            dashSpeed = state.Velocity.z;
            while (state.DashStateTicks > 0) Tick(ref state, Command(steer), Floor);
            return state;
        }

        [Test]
        public void NormalDashEnd_NoInput_BrakesInAboutAQuarterSecondAndUnderOneMetreTwentyFive()
        {
            var state = NormalDashEnd(Vector2.zero, out var dashSpeed);
            var slide = 0f;
            var ticks = 0;
            var previous = state.Velocity.z;
            var largestDrop = 0f;
            Assert.That(previous, Is.GreaterThan(0.8f * dashSpeed), "no snap on the last dash tick");
            while (state.Velocity.z > 0.01f && ticks < 120)
            {
                Tick(ref state, Command(), Floor);
                slide += state.Velocity.z * Dt;
                largestDrop = Mathf.Max(largestDrop, previous - state.Velocity.z);
                previous = state.Velocity.z;
                ticks++;
            }
            Assert.That(ticks * Dt, Is.InRange(0.2f, 0.4f));
            Assert.That(slide, Is.LessThanOrEqualTo(1.25f));
            Assert.That(largestDrop, Is.LessThanOrEqualTo(0.1f * dashSpeed), "smooth, no single big step");
        }

        [Test]
        public void NormalDashEnd_HoldingForward_BrakesSmoothlyDownToRunSpeed()
        {
            var state = NormalDashEnd(Vector2.up, out var dashSpeed);
            var run = Class("Normal").MaxSpeed;
            var previous = state.Velocity.z;
            Assert.That(previous, Is.GreaterThan(run));
            for (var i = 0; i < 60; i++)
            {
                Tick(ref state, Command(Vector2.up), Floor);
                Assert.That(state.Velocity.z, Is.LessThanOrEqualTo(previous + 1e-4f));
                Assert.That(state.Velocity.z, Is.GreaterThanOrEqualTo(run - 1e-3f), "never cut below the steering target");
                previous = state.Velocity.z;
            }
            Assert.That(previous, Is.EqualTo(run).Within(1e-3f));
            Assert.That(dashSpeed, Is.GreaterThan(run));
        }

        [Test]
        public void NormalDashEnd_SteeringSideways_BendsTheSlideWithoutCuttingItToZero()
        {
            var state = NormalDashEnd(Vector2.zero, out var dashSpeed);
            for (var i = 0; i < 3; i++) Tick(ref state, Command(Vector2.right), Floor);

            Assert.That(state.Velocity.z, Is.GreaterThan(0.5f * dashSpeed));
            Assert.That(state.Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void NormalDashEnd_StunOrJump_CancelsTheBrake()
        {
            var stunned = NormalDashEnd(Vector2.zero, out _);
            Assert.That(stunned.DashBrakeTicks, Is.GreaterThan(0));
            stunned.StunTicks = 5;
            Tick(ref stunned, Command(), Floor);
            Assert.That(stunned.DashBrakeTicks, Is.Zero);

            var jumped = NormalDashEnd(Vector2.zero, out _);
            Tick(ref jumped, Command(jump: true), Floor);
            Assert.That(jumped.DashBrakeTicks, Is.Zero);
            Assert.That(jumped.Velocity.y, Is.GreaterThan(0f));

            var falling = NormalDashEnd(Vector2.zero, out _);
            Tick(ref falling, Command(), Air);
            Assert.That(falling.DashBrakeTicks, Is.Zero);
        }

        [Test]
        public void NormalDashEnd_WallStop_LeavesNothingToBrake()
        {
            var state = NormalDashEnd(Vector2.zero, out _);
            state.Velocity = Vector3.zero;
            Tick(ref state, Command(), Floor);
            Assert.That(state.Velocity.magnitude, Is.Zero.Within(1e-4f));
        }

        [Test]
        public void Stun_IgnoresInputAndStillBrakes()
        {
            var state = new MotorState { StunTicks = 10, Velocity = new Vector3(2f, 0f, 0f) };

            Tick(ref state, Command(Vector2.right, jump: true, dash: true), Floor);

            Assert.That(state.Velocity.y, Is.Zero);
            Assert.That(state.Velocity.x, Is.LessThan(2f));
            Assert.That(state.DashCooldownTicks, Is.Zero);
        }

        [Test]
        public void PressDuringStun_FiresWhenStunEndsInsideBuffer()
        {
            var state = new MotorState { StunTicks = 3 };

            Tick(ref state, Command(jump: true), Floor);
            for (var i = 0; i < 2; i++) Tick(ref state, Command(jump: true), Floor);
            Assert.That(state.Velocity.y, Is.Zero);

            Tick(ref state, Command(jump: true), Floor);
            Assert.That(state.Velocity.y, Is.EqualTo(Balance.JumpSpeed));
        }

        [Test]
        public void PressDuringStun_ExpiresAfterBufferWindow()
        {
            var bufferTicks = Mathf.RoundToInt(Balance.StunInputBufferSeconds / Dt);
            var state = new MotorState { StunTicks = bufferTicks + 2 };

            Tick(ref state, Command(dash: true), Floor);
            for (var i = 0; i < bufferTicks + 3; i++) Tick(ref state, Command(), Floor);

            Assert.That(state.Velocity, Is.EqualTo(Vector3.zero));
            Assert.That(state.DashCooldownTicks, Is.Zero);
        }

        [Test]
        public void SpeedScale_RaisesTopSpeed()
        {
            var normal = new MotorState();
            var faster = new MotorState();
            var fighter = Class("Normal");
            var command = Command(Vector2.up);
            for (var i = 0; i < 120; i++)
            {
                PlayerMotor.Tick(ref normal, command, Floor, Balance, fighter, Dt);
                PlayerMotor.Tick(ref faster, command, Floor, Balance, fighter, Dt, speedScale: 1.3f);
            }
            Assert.That(faster.Velocity.z, Is.EqualTo(fighter.MaxSpeed * 1.3f).Within(1e-3f));
            Assert.That(faster.Velocity.z, Is.GreaterThan(normal.Velocity.z));
        }

        // D131 "press dash, nothing happens": each test below was seen failing before the fix.
        [TestCase("Normal")]
        [TestCase("Light")]
        public void Dash_PressedJustBeforeCooldownEnds_FiresWhenReady(string name)
        {
            var state = new MotorState { DashCooldownTicks = 3 };
            Tick(ref state, Command(dash: true), Floor, name);
            for (var i = 0; i < 12; i++) Tick(ref state, Command(), Floor, name);

            Assert.That(state.DashSequence, Is.EqualTo(1ul));
        }

        [TestCase("Normal")]
        [TestCase("Light")]
        public void Dash_PressedDuringStun_ChargesOrFiresWhenStunEnds(string name)
        {
            var state = new MotorState { StunTicks = 2 };
            for (var i = 0; i < 4; i++) Tick(ref state, Command(dash: true), Floor, name);
            for (var i = 0; i < 12; i++) Tick(ref state, Command(), Floor, name);

            Assert.That(state.DashSequence, Is.EqualTo(1ul));
        }

        [Test]
        public void LightDash_ReleasedWhileAirborne_StillLaunches()
        {
            var state = new MotorState();
            var fighter = Class("Light");
            var held = Mathf.CeilToInt(fighter.DashChargeSeconds / Dt) + 1;
            for (var i = 0; i < held; i++) Tick(ref state, Command(dash: true), Floor, "Light");
            Tick(ref state, Command(), Air, "Light");

            Assert.That(state.DashSequence, Is.EqualTo(1ul));
            Assert.That(state.LaunchedDashCharge, Is.EqualTo(1f));
        }

        [TestCase("Normal")]
        [TestCase("Light")]
        public void QuickDash_RunningStart_NeverDropsBelowRunSpeedAndBeatsIt(string name)
        {
            var fighter = Class(name);
            var state = new MotorState { Velocity = new Vector3(0f, 0f, fighter.MaxSpeed) };
            Launch(ref state, Floor, name, Vector2.up);

            Assert.That(state.Velocity.z, Is.GreaterThanOrEqualTo(1.3f * fighter.MaxSpeed),
                "a dash slower than running feels like a stutter");
        }

        [TestCase("Normal")]
        public void QuickDash_KeyReleasedImmediately_StillTravelsFullDistance(string name)
        {
            var fighter = Class(name);
            var state = new MotorState();
            Tick(ref state, Command(dash: true), Floor, name);
            var travel = 0f;
            for (var i = 0; i < 120 && state.DashStateTicks > 0; i++)
            {
                travel += state.Velocity.z * Dt;
                Tick(ref state, Command(), Floor, name);
            }

            Assert.That(travel, Is.EqualTo(fighter.QuickDashDistance).Within(0.01f));
        }

        [Test]
        public void NormalDash_IsLongerThanLightQuickDashAndHasNoWindup()
        {
            Assert.That(Class("Normal").DashWindupSeconds, Is.Zero);
            Assert.That(Class("Normal").DashChargeSeconds, Is.Zero);
            Assert.That(Class("Normal").QuickDashDistance, Is.GreaterThan(Class("Light").QuickDashDistance));
        }

        [Test]
        public void LightDash_ChargesLikeHeavyAndReleaseLaunchesFurther()
        {
            var light = Class("Light");
            Assert.That(light.DashChargeSeconds, Is.GreaterThan(0f));
            Assert.That(light.ChargedDashDistance, Is.GreaterThan(light.QuickDashDistance));
            var state = new MotorState();
            var held = Mathf.CeilToInt(light.DashChargeSeconds / Dt);
            for (var i = 0; i < held + 5; i++) Tick(ref state, Command(dash: true), Floor, "Light");
            Assert.That(state.DashSequence, Is.Zero, "holding must not launch");
            Tick(ref state, Command(), Floor, "Light");
            Assert.That(state.LaunchedDashCharge, Is.EqualTo(1f));
            var travel = 0f;
            for (var i = 0; i < 240 && state.DashStateTicks > 0; i++)
            {
                travel += state.Velocity.z * Dt;
                Tick(ref state, Command(), Floor, "Light");
            }
            Assert.That(travel, Is.EqualTo(light.ChargedDashDistance).Within(0.01f));
        }

        [Test]
        public void DashScale_RaisesLaunchSpeedButKeepsFixedDashDistance()
        {
            var fighter = Class("Normal");
            var plain = new MotorState();
            var scaled = new MotorState();
            PlayerMotor.Tick(ref plain, Command(Vector2.up, dash: true), Floor, Balance, fighter, Dt);
            PlayerMotor.Tick(ref scaled, Command(Vector2.up, dash: true), Floor, Balance, fighter, Dt, dashScale: 1.15f);
            Assert.That(scaled.Velocity.z, Is.GreaterThanOrEqualTo(plain.Velocity.z));
            Assert.That(scaled.DashStateTicks, Is.LessThanOrEqualTo(plain.DashStateTicks));
        }
    }
}
