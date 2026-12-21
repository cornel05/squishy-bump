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
        public void LightDash_TravelsTwoPointTwoMetersInAir()
        {
            var state = new MotorState();

            Tick(ref state, Command(dash: true), Air, "Light");
            Assert.That(state.DashStateTicks, Is.EqualTo(18));
            var travel = 0f;
            while (state.DashStateTicks > 0)
            {
                travel += state.Velocity.z * Dt;
                Tick(ref state, Command(), Air, "Light");
            }
            Assert.That(travel, Is.EqualTo(2.2f).Within(0.001f));
        }

        [Test]
        public void HeavyDash_HoldsAtFullChargeUntilReleaseThenStartsCooldown()
        {
            var state = new MotorState();
            for (var tick = 0; tick < 90; tick++)
                Tick(ref state, Command(move: Vector2.up, dash: true), Floor, "Heavy");
            Assert.That(state.Velocity.z, Is.Zero);
            Assert.That(state.DashStateTicks, Is.Zero);
            Assert.That(state.DashCooldownTicks, Is.Zero);
            Tick(ref state, Command(), Floor, "Heavy");
            Assert.That(state.LaunchedDashCharge, Is.EqualTo(1f));
            Assert.That(state.Velocity.z, Is.EqualTo(3.5f / 0.35f).Within(0.001f));
            Assert.That(state.DashCooldownTicks, Is.EqualTo(239));
            Tick(ref state, Command(dash: true), Floor, "Heavy");
            Assert.That(state.DashPending, Is.False);
        }

        [TestCase(1, 0f)]
        [TestCase(31, 0.5f)]
        public void HeavyDash_PartialChargeTravelsProportionalDistance(int heldTicks, float expectedCharge)
        {
            var state = new MotorState();
            for (var i = 0; i < heldTicks; i++) Tick(ref state, Command(dash: true), Floor, "Heavy");
            Tick(ref state, Command(), Floor, "Heavy");
            Assert.That(state.LaunchedDashCharge, Is.EqualTo(expectedCharge).Within(0.01f));
            Assert.That(state.DashCooldownTicks, Is.EqualTo(239));
            var heavy = Class("Heavy");
            var travel = 0f;
            while (state.DashStateTicks > 0)
            {
                travel += state.Velocity.z * Dt;
                Tick(ref state, Command(), Floor, "Heavy");
            }
            var expected = Mathf.Lerp(heavy.QuickDashDistance, heavy.ChargedDashDistance, state.LaunchedDashCharge);
            Assert.That(travel, Is.EqualTo(expected).Within(0.001f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HeavyDash_InterruptionsCancelUntilNewPress(bool stun)
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true), Floor, "Heavy");
            if (stun) state.StunTicks = 1;
            Tick(ref state, Command(dash: true), stun ? Floor : Air, "Heavy");
            Tick(ref state, Command(), Floor, "Heavy");
            Assert.That(state.DashStateTicks, Is.Zero);
            Assert.That(state.DashCooldownTicks, Is.Zero);
        }

        [Test]
        public void Dash_DuringCooldown_IsRejectedUntilTwoPointFiveSeconds()
        {
            var state = new MotorState();
            var cooldownTicks = Mathf.RoundToInt(Balance.DashCooldownSeconds / Dt);
            Tick(ref state, Command(dash: true), Floor);
            for (var i = 0; i < 12; i++) Tick(ref state, Command(), Floor);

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
            Assert.That(state.Velocity.z, Is.GreaterThan(0f));
        }

        [Test]
        public void NormalDash_WarnsForPointTwoSecondsThenTravelsTwoMeters()
        {
            var state = new MotorState();
            Tick(ref state, Command(Vector2.up, dash: true), Ice);
            for (var i = 0; i < 12; i++)
            {
                Assert.That(state.DashWindupTicks, Is.EqualTo(12 - i));
                Assert.That(state.DashStateTicks, Is.Zero);
                Assert.That(state.DashCooldownTicks, Is.Zero);
                Tick(ref state, Command(Vector2.right), Ice);
            }
            var travel = Vector3.zero;
            while (state.DashStateTicks > 0)
            {
                travel += state.Velocity * Dt;
                Tick(ref state, Command(), Ice);
            }
            Assert.That(travel.z, Is.EqualTo(2f).Within(0.001f));
            Assert.That(travel.x, Is.Zero.Within(0.001f));
            Assert.That(state.Velocity.z, Is.Zero.Within(0.001f));
        }

        [Test]
        public void NormalRepay_IsSpentByTheNextDashEvenOnMiss()
        {
            var state = new MotorState { StoredDashImpulse = 80f, StoredDashSource = 2 };
            Tick(ref state, Command(dash: true), Floor);
            Assert.That(state.StoredDashImpulse, Is.EqualTo(80f));
            for (var i = 0; i < 12; i++) Tick(ref state, Command(), Floor);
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
            Tick(ref state, Command(dash: true), Floor, "Light");
            Tick(ref state, Command(), Floor, "Light");
            Tick(ref state, Command(dash: true), Floor, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(1ul));
            Assert.That(state.DashCooldownTicks, Is.EqualTo(87));
            for (var i = 0; i < 87; i++) Tick(ref state, Command(), Floor, "Light");
            Tick(ref state, Command(dash: true), Floor, "Light");
            Assert.That(state.DashSequence, Is.EqualTo(2ul));
        }

        [Test]
        public void Dash_InAir_IsAllowedOncePerAirtime()
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true), Air, "Light");
            state.DashCooldownTicks = 0;
            Tick(ref state, Command(), Air, "Light");
            state.Velocity = Vector3.zero;

            Tick(ref state, Command(dash: true), Air, "Light");
            Assert.That(state.Velocity, Is.EqualTo(Vector3.zero));

            Tick(ref state, Command(), Floor, "Light");
            Tick(ref state, Command(dash: true), Air, "Light");
            Assert.That(state.Velocity.z, Is.GreaterThan(0f));
        }

        [Test]
        public void JumpDashMove_InOneTick_AllApplyInOrder()
        {
            var state = new MotorState();
            var light = Class("Light");

            Tick(ref state, Command(Vector2.right, jump: true, dash: true), Floor, "Light");

            // Jump provides vertical velocity, while dash controls the horizontal travel.
            Assert.That(state.Velocity.y, Is.EqualTo(Balance.JumpSpeed));
            var expected = light.QuickDashDistance / (state.DashStateTicks * Dt);
            Assert.That(state.Velocity.x, Is.EqualTo(expected).Within(1e-4f));
            Assert.That(state.AirDashUsed, Is.False);
        }

        [TestCase(1f, 0f)]
        [TestCase(0f, -1f)]
        public void Dash_SteeringElsewhere_KeepsDashDirectionUntilTheEnd(float x, float z)
        {
            var state = new MotorState();
            Tick(ref state, Command(dash: true, yaw: 90f), Floor, "Light");
            var steer = Command(new Vector2(x, z), yaw: 90f);
            var direction = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;

            while (state.DashStateTicks > 0)
            {
                Tick(ref state, steer, Floor, "Light");
                Assert.That(Vector3.Dot(state.Velocity, direction), Is.GreaterThan(1f));
                Assert.That(Vector3.Cross(state.Velocity, direction).magnitude, Is.LessThan(1e-4f));
            }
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

        [Test]
        public void DashScale_RaisesLaunchSpeedButKeepsFixedDashDistance()
        {
            var fighter = Class("Light");
            var plain = new MotorState();
            var scaled = new MotorState();
            PlayerMotor.Tick(ref plain, Command(Vector2.up, dash: true), Floor, Balance, fighter, Dt);
            PlayerMotor.Tick(ref scaled, Command(Vector2.up, dash: true), Floor, Balance, fighter, Dt, dashScale: 1.15f);
            Assert.That(scaled.Velocity.z, Is.GreaterThanOrEqualTo(plain.Velocity.z));
            Assert.That(scaled.DashStateTicks, Is.LessThanOrEqualTo(plain.DashStateTicks));
        }
    }
}
