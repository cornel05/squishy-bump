using System.Collections.Generic;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Physics;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Tests.EditMode
{
    /// <summary>SB-12 / T02: the pure pair resolution of CollisionResolver against GDD 6.3.</summary>
    public sealed class CollisionResolverTests
    {
        const string Data = "Assets/_Project/Data";
        const float Tolerance = 0.02f; // T02: within 2%

        static readonly BalanceProfile Balance =
            AssetDatabase.LoadAssetAtPath<BalanceProfile>($"{Data}/Balance/BalanceProfile.asset");

        static FighterBody Body(string fighter, float x, float velocityX, bool dashing = false)
        {
            var c = AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Data}/Classes/{fighter}.asset");
            return new FighterBody
            {
                Position = new Vector3(x, c.Radius, 0f),
                Velocity = new Vector3(velocityX, 0f, 0f),
                Mass = c.Mass,
                Radius = c.Radius,
                Dashing = dashing,
            };
        }

        static void AssertWithinPercent(float actual, float expected) =>
            Assert.That(actual, Is.EqualTo(expected).Within(Mathf.Abs(expected) * Tolerance));

        [TestCase(6f, 1f, 150f)]
        [TestCase(20f, 1f, 150f)]
        [TestCase(6f, 1.15f, 150f)]
        [TestCase(6f, 0.8f, 120f)]
        public void LightChargedDash_InterpolatesFromQuickImpactUpToFullCharge(float closingSpeed, float forceScale, float fullImpact)
        {
            var light = AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Data}/Classes/Light.asset");
            var attacker = Body("Light", 0f, closingSpeed, true);
            attacker.Class = light;
            var receiver = Body("Normal", 1f, 0f);
            receiver.Position = attacker.Position + Vector3.right * 0.9f;
            var collisionImpulse = (1f + Balance.Restitution) * closingSpeed / (1f / attacker.Mass + 1f / receiver.Mass);
            var quickImpact = Mathf.Min(collisionImpulse * light.DashImpactScale * Balance.DashBonus * forceScale, fullImpact);
            foreach (var charge in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            {
                var dash = attacker;
                var target = receiver;
                dash.DashCharge = charge;
                CollisionResolver.Resolve(ref dash, ref target, Balance, out _, out var impact, forceScale);
                Assert.That(impact, Is.EqualTo(Mathf.Lerp(quickImpact, fullImpact, charge)).Within(0.001f));
            }
        }

        [TestCase(2ul, 120f)]
        [TestCase(3ul, 80f)]
        public void NormalRepay_UsesRecordedImpulseOnce(ulong targetId, float expected)
        {
            var normal = Body("Normal", 0f, 5f, true);
            normal.Class = AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Data}/Classes/Normal.asset");
            normal.RepayImpulse = 80f;
            normal.RepaySource = 2;
            var target = Body("Normal", 0.9f, 0f);
            target.Id = targetId;
            var startingTarget = target;

            CollisionResolver.Resolve(ref normal, ref target, Balance, out _, out var repay);
            Assert.That(repay, Is.EqualTo(expected).Within(0.001f));
            Assert.That(normal.RepayImpulse, Is.Zero);

            normal.Position = Vector3.up * 0.5f;
            normal.Velocity = Vector3.right * 5f;
            CollisionResolver.Resolve(ref normal, ref startingTarget, Balance, out _, out var regular);
            Assert.That(regular, Is.EqualTo(55f).Within(0.001f));
        }

        static ClassProfile Profile(string name) => AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Data}/Classes/{name}.asset");

        /// <summary>Metres a fighter slides on the normal floor with its input locked (stun), from a speed.</summary>
        static float Slide(string fighter, float speed)
        {
            var c = Profile(fighter);
            return speed * speed / (2f * Balance.MaxAcceleration(c, Balance.FloorFriction));
        }

        /// <summary>A resting target just touching a dasher moving along +x at the class's dash speed for a charge.</summary>
        static void Hit(string dasher, float charge, string target, out FighterBody attacker, out FighterBody victim,
            out float attackerImpulse, out float victimImpulse)
        {
            var c = Profile(dasher);
            var speed = Mathf.Lerp(Balance.QuickDashSpeed(c), Balance.DashDeltaV(c), charge);
            attacker = Body(dasher, 0f, speed, true);
            attacker.Class = c;
            attacker.DashCharge = charge;
            victim = Body(target, 0f, 0f);
            victim.Class = Profile(target);
            victim.Position = attacker.Position + Vector3.right * 0.8f;
            CollisionResolver.Resolve(ref attacker, ref victim, Balance, out attackerImpulse, out victimImpulse);
        }

        [TestCase("Normal", 6f)]
        [TestCase("Heavy", 3.5f)]
        public void LightFullCharge_PushesTheTargetFar(string target, float minimumMetres)
        {
            Hit("Light", 1f, target, out _, out var victim, out _, out _);

            Assert.That(Slide(target, victim.Velocity.x), Is.GreaterThanOrEqualTo(minimumMetres));
        }

        [TestCase("Normal")]
        [TestCase("Heavy")]
        [TestCase("Light")]
        public void LightFullCharge_EndsWithinAMetreAndNeverFliesBackwards(string target)
        {
            Hit("Light", 1f, target, out var light, out _, out _, out _);

            Assert.That(light.Velocity.x, Is.GreaterThanOrEqualTo(0f), "no bounce back");
            Assert.That(Slide("Light", light.Velocity.x), Is.LessThanOrEqualTo(1.05f));
        }

        [TestCase("Normal")]
        [TestCase("Heavy")]
        public void LightQuickTap_PushesClearlyLessThanAFullCharge(string target)
        {
            Hit("Light", 0f, target, out _, out var tapped, out _, out _);
            Hit("Light", 1f, target, out _, out var charged, out _, out _);

            Assert.That(Slide(target, tapped.Velocity.x), Is.LessThan(0.75f * Slide(target, charged.Velocity.x)));
            Assert.That(tapped.Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void LightChargedDash_VersusDash_KnocksBothBack()
        {
            var light = Profile("Light");
            var a = Body("Light", 0f, 14f, true);
            a.Class = light;
            a.DashCharge = 1f;
            var b = Body("Light", 0.8f, -14f, true);
            b.Class = light;
            b.DashCharge = 1f;

            CollisionResolver.Resolve(ref a, ref b, Balance, out var impulseA, out var impulseB);

            Assert.That(impulseA, Is.GreaterThanOrEqualTo(Balance.HitThreshold));
            Assert.That(impulseB, Is.GreaterThanOrEqualTo(Balance.HitThreshold));
            Assert.That(a.Velocity.x, Is.LessThan(0f));
            Assert.That(b.Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void NormalDash_IntoHeavy_IsNotThrownBackHard()
        {
            Hit("Normal", 0f, "Heavy", out var normal, out var heavy, out _, out _);

            Assert.That(normal.Velocity.x, Is.GreaterThan(-1f));
            Assert.That(heavy.Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void NormalRepeatDash_ScalesTheHitOnEveryTargetClassWithoutChangingMass()
        {
            var normal = Profile("Normal");
            Assert.That(normal.RepeatDashImpactScale, Is.GreaterThan(1f));
            foreach (var weight in new[] { "Heavy", "Normal", "Light" })
            {
                var plain = Body("Normal", 0f, 7f, dashing: true);
                plain.Class = normal;
                var plainTarget = Body(weight, 0.8f, 0f);
                plainTarget.Position.y = plain.Position.y;
                CollisionResolver.Resolve(ref plain, ref plainTarget, Balance, out _, out var baseImpulse);

                var attacker = Body("Normal", 0f, 7f, dashing: true);
                attacker.Class = normal;
                attacker.RepeatDashImpactScale = normal.RepeatDashImpactScale;
                var target = Body(weight, 0.8f, 0f);
                target.Position.y = attacker.Position.y;
                CollisionResolver.Resolve(ref attacker, ref target, Balance, out _, out var impulse);

                Assert.That(impulse, Is.EqualTo(normal.RepeatDashImpactScale * baseImpulse).Within(0.001f), weight);
                Assert.That(target.Velocity.x, Is.EqualTo(normal.RepeatDashImpactScale * plainTarget.Velocity.x).Within(0.001f), weight);
            }
        }

        [Test]
        public void NormalRepeatDash_FromTheCentreOfATwelveMetreArena_DoesNotKillANormalTarget()
        {
            var normal = Profile("Normal");
            var attacker = Body("Normal", 0f, Balance.QuickDashSpeed(normal), true);
            attacker.Class = normal;
            attacker.RepeatDashImpactScale = normal.RepeatDashImpactScale;
            var target = Body("Normal", 0.9f, 0f);

            CollisionResolver.Resolve(ref attacker, ref target, Balance, out _, out _);

            Assert.That(Slide("Normal", target.Velocity.x), Is.LessThan(12f));
        }

        [TestCase(2ul, 5f, 120f)]   // Repay on the marked fighter 80 x 1.5 beats the 77 of the repeat hit
        [TestCase(3ul, 5f, 80f)]    // Repay 80 on another fighter beats 77
        [TestCase(2ul, 10f, 154f)]  // the repeat hit beats Repay 120, and is not multiplied by it
        public void NormalRepayAndRepeat_NeverMultiply_TheLargerWins(ulong targetId, float closingSpeed, float expected)
        {
            var normal = Body("Normal", 0f, closingSpeed, true);
            normal.Class = Profile("Normal");
            normal.RepayImpulse = 80f;
            normal.RepaySource = 2;
            normal.RepeatDashImpactScale = 1.4f;
            var target = Body("Normal", 0.9f, 0f);
            target.Id = targetId;

            CollisionResolver.Resolve(ref normal, ref target, Balance, out _, out var impulse);

            Assert.That(impulse, Is.EqualTo(expected).Within(0.01f * expected));
        }

        [Test]
        public void HeadOn_KnownSpeeds_MatchesImpulseFormula()
        {
            // Two Normal fruits (10 kg), +5 and −3 m/s: j = 2.0 × 8 / 0.2 = 80 N·s.
            var a = Body("Normal", 0f, 5f);
            var b = Body("Normal", 0.9f, -3f);

            var touching = CollisionResolver.Resolve(ref a, ref b, Balance, out var impulseA, out var impulseB);

            Assert.That(touching, Is.True);
            AssertWithinPercent(impulseA, 80f);
            AssertWithinPercent(impulseB, 80f);
            AssertWithinPercent(a.Velocity.x, -3.0f);
            AssertWithinPercent(b.Velocity.x, 5.0f);
        }

        // T02 worked examples (v1.6): Normal 10 kg dashing at 10 m/s vs stationary target, b = 1.0, e = 1.0.
        [TestCase("Heavy", 120.0f, 8.0f, 12.0f, 0.21f)]
        [TestCase("Normal", 100.0f, 10.0f, 10.0f, 0.24f)]
        [TestCase("Light", 82.4f, 11.8f, 8.24f, 0.27f)]
        public void DashHit_OnStationaryTarget_MatchesWorkedExample(string target,
            float receivedImpulse, float targetDeltaV, float attackerRecoil, float expectedStun)
        {
            const float speed = 10f;
            var attacker = Body("Normal", 0f, speed, dashing: true);
            var victim = Body(target, 0.9f, 0f);

            CollisionResolver.Resolve(ref attacker, ref victim, Balance, out _, out var impulse);

            AssertWithinPercent(impulse, receivedImpulse);
            AssertWithinPercent(victim.Velocity.x, targetDeltaV);
            AssertWithinPercent(speed - attacker.Velocity.x, attackerRecoil);
            Assert.That(Balance.StunSeconds(impulse, victim.Mass), Is.EqualTo(expectedStun).Within(0.006f));
        }

        [Test]
        public void Apart_NoContact_ChangesNothing()
        {
            var a = Body("Normal", 0f, 5f);
            var b = Body("Normal", 1.01f, -5f);

            var touching = CollisionResolver.Resolve(ref a, ref b, Balance, out _, out _);

            Assert.That(touching, Is.False);
            Assert.That(a.Velocity.x, Is.EqualTo(5f));
            Assert.That(b.Position.x, Is.EqualTo(1.01f));
        }

        [Test]
        public void Separating_Overlap_GetsNoImpulseButIsPushedApart()
        {
            var a = Body("Normal", 0f, -1f);
            var b = Body("Normal", 0.9f, 1f);

            CollisionResolver.Resolve(ref a, ref b, Balance, out var impulseA, out var impulseB);

            Assert.That(impulseA, Is.Zero);
            Assert.That(impulseB, Is.Zero);
            Assert.That(a.Velocity.x, Is.EqualTo(-1f));
            Assert.That(b.Position.x - a.Position.x, Is.GreaterThan(0.9f));
        }

        [Test]
        public void Overlap_IsCorrectedEightyPercentBeyondSlopByInverseMass()
        {
            // Heavy (r 0.60, 15 kg) and Light (r 0.45, 7 kg), centres 0.95 m apart: overlap 0.10 m.
            var heavy = Body("Heavy", 0f, 0f);
            var light = Body("Light", 0.95f, 0f);
            light.Position.y = heavy.Position.y;

            CollisionResolver.Resolve(ref heavy, ref light, Balance, out _, out _);

            var total = (0.10f - 0.01f) * 0.8f;
            Assert.That(light.Position.x - heavy.Position.x, Is.EqualTo(0.95f + total).Within(1e-4f));
            // The lighter fruit moves more: shares are 7/22 and 15/22.
            Assert.That(-heavy.Position.x, Is.EqualTo(total * 7f / 22f).Within(1e-4f));
            Assert.That(light.Position.x - 0.95f, Is.EqualTo(total * 15f / 22f).Within(1e-4f));
        }

        [Test]
        public void Overlap_InsideSlop_IsLeftAlone()
        {
            var a = Body("Normal", 0f, 0f);
            var b = Body("Normal", 0.995f, 0f);

            CollisionResolver.Resolve(ref a, ref b, Balance, out _, out _);

            Assert.That(a.Position.x, Is.Zero);
            Assert.That(b.Position.x, Is.EqualTo(0.995f));
        }

        [Test]
        public void LightTouch_BelowThreshold_IsNotAHit()
        {
            // Closing at 1 m/s: j = 1.6 × 1 / 0.2 = 8 N·s < 30 N·s.
            var bodies = new[] { Body("Normal", 0f, 1f), Body("Normal", 0.9f, 0f) };
            var hits = new List<BodyHit>();

            CollisionResolver.ResolveAll(bodies, 2, Balance, hits);

            Assert.That(hits, Is.Empty);
            Assert.That(bodies[1].Velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void SixFighters_EveryPairIsTested()
        {
            // All six in one spot and at rest: each of the 15 pairs overlaps, so every body must move,
            // and no impulse (hence no hit) may appear.
            var bodies = new FighterBody[6];
            for (var i = 0; i < 6; i++) bodies[i] = Body("Normal", i * 0.5f, 0f);
            var hits = new List<BodyHit>();

            CollisionResolver.ResolveAll(bodies, 6, Balance, hits);

            Assert.That(hits, Is.Empty);
            for (var i = 0; i < 5; i++)
                Assert.That(bodies[i + 1].Position.x - bodies[i].Position.x, Is.GreaterThan(0.5f), $"pair {i}");

            // Three separate head-on pairs in one pass: both sides of each pair are hit.
            for (var i = 0; i < 6; i++)
                bodies[i] = Body("Normal", (i / 2) * 10f + (i % 2) * 0.9f, i % 2 == 0 ? 5f : -5f);
            CollisionResolver.ResolveAll(bodies, 6, Balance, hits);

            Assert.That(hits, Has.Count.EqualTo(6));
        }

        [Test]
        public void ForceScale_ScalesPushAndDashImpulse()
        {
            var a = Body("Normal", 0f, 5f);
            var b = Body("Normal", 0.9f, 0f);
            var scaledA = a;
            var scaledB = b;
            CollisionResolver.Resolve(ref a, ref b, Balance, out _, out var plain);
            CollisionResolver.Resolve(ref scaledA, ref scaledB, Balance, out _, out var scaled, forceScale: 1.15f);
            AssertWithinPercent(scaled, plain * 1.15f);
        }

        [Test]
        public void DashHitScale_ScalesOnlyTheDashBranch()
        {
            var dash = Body("Normal", 0f, 5f, true);
            var push = Body("Normal", 0f, 5f);
            var target = Body("Normal", 0.9f, 0f);
            var dashTarget = target;
            var pushTarget = target;
            var scaledDash = dash;
            var scaledPush = push;
            var scaledDashTarget = target;
            var scaledPushTarget = target;
            CollisionResolver.Resolve(ref dash, ref dashTarget, Balance, out _, out var dashPlain);
            CollisionResolver.Resolve(ref scaledDash, ref scaledDashTarget, Balance, out _, out var dashScaled, dashHitScale: 0.65f);
            CollisionResolver.Resolve(ref push, ref pushTarget, Balance, out _, out var pushPlain);
            CollisionResolver.Resolve(ref scaledPush, ref scaledPushTarget, Balance, out _, out var pushScaled, dashHitScale: 0.65f);
            AssertWithinPercent(dashScaled, dashPlain * 0.65f);
            AssertWithinPercent(pushScaled, pushPlain);
        }
    }
}
