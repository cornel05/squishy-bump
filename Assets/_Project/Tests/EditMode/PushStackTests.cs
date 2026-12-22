using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Physics;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Tests.EditMode
{
    /// <summary>D129: Heavy's stacking push, from the real class and balance assets.</summary>
    public sealed class PushStackTests
    {
        const float Dt = 1f / 60f;
        const string Data = "Assets/_Project/Data";

        static readonly BalanceProfile Balance =
            AssetDatabase.LoadAssetAtPath<BalanceProfile>($"{Data}/Balance/BalanceProfile.asset");
        static ClassProfile Class(string name) =>
            AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Data}/Classes/{name}.asset");

        static int WindowTicks(ClassProfile c) => Mathf.RoundToInt(c.PushStackWindowSeconds / Dt);

        [Test]
        public void Heavy_HasStackNumbersAndNoDash()
        {
            var heavy = Class("Heavy");
            Assert.That(heavy.HasDash, Is.False);
            Assert.That(heavy.PushStackStep, Is.EqualTo(0.05f));
            Assert.That(heavy.PushStackMax, Is.EqualTo(0.3f));
            Assert.That(heavy.PushStackWindowSeconds, Is.EqualTo(4f));
            Assert.That(Class("Normal").PushStackStep, Is.Zero);
            Assert.That(Class("Light").PushStackStep, Is.Zero);
        }

        [Test]
        public void FirstHit_HasNoBonusAndEachRepeatAddsFivePercent()
        {
            var heavy = Class("Heavy");
            var stack = new PushStack();
            Assert.That(stack.Bonus(heavy, 2, 0, Dt), Is.Zero);
            stack.Record(heavy, 2, 0, Dt);
            Assert.That(stack.Bonus(heavy, 2, 10, Dt), Is.EqualTo(0.05f).Within(1e-5f));
            stack.Record(heavy, 2, 10, Dt);
            Assert.That(stack.Bonus(heavy, 2, 20, Dt), Is.EqualTo(0.10f).Within(1e-5f));
        }

        [Test]
        public void Bonus_StopsAtThirtyPercent()
        {
            var heavy = Class("Heavy");
            var stack = new PushStack();
            for (var i = 0; i < 12; i++) stack.Record(heavy, 2, i * 10, Dt);

            Assert.That(stack.Bonus(heavy, 2, 130, Dt), Is.EqualTo(0.3f).Within(1e-5f));
        }

        [Test]
        public void DifferentTarget_ResetsTheStack()
        {
            var heavy = Class("Heavy");
            var stack = new PushStack();
            stack.Record(heavy, 2, 0, Dt);
            stack.Record(heavy, 2, 10, Dt);
            Assert.That(stack.Bonus(heavy, 3, 20, Dt), Is.Zero);

            stack.Record(heavy, 3, 20, Dt);
            Assert.That(stack.Bonus(heavy, 2, 30, Dt), Is.Zero, "the first target's stack is gone");
            Assert.That(stack.Bonus(heavy, 3, 30, Dt), Is.EqualTo(0.05f).Within(1e-5f));
        }

        [Test]
        public void HitAfterTheWindow_RestartsAtZero()
        {
            var heavy = Class("Heavy");
            var stack = new PushStack();
            stack.Record(heavy, 2, 0, Dt);
            Assert.That(stack.Bonus(heavy, 2, WindowTicks(heavy), Dt), Is.EqualTo(0.05f).Within(1e-5f), "exactly 4 s still stacks");
            Assert.That(stack.Bonus(heavy, 2, WindowTicks(heavy) + 1, Dt), Is.Zero);

            stack.Record(heavy, 2, WindowTicks(heavy) + 1, Dt);
            Assert.That(stack.Bonus(heavy, 2, WindowTicks(heavy) + 2, Dt), Is.EqualTo(0.05f).Within(1e-5f), "starts again at one hit");
        }

        [Test]
        public void Clear_EndsTheStack()
        {
            var heavy = Class("Heavy");
            var stack = new PushStack();
            stack.Record(heavy, 2, 0, Dt);
            stack.Record(heavy, 2, 5, Dt);
            stack.Clear();

            Assert.That(stack.Bonus(heavy, 2, 10, Dt), Is.Zero);
            Assert.That(stack.Targets(2), Is.False);
        }

        [TestCase("Normal")]
        [TestCase("Light")]
        public void ClassWithoutStack_NeverGainsBonus(string name)
        {
            var fighter = Class(name);
            var stack = new PushStack();
            stack.Record(fighter, 2, 0, Dt);
            stack.Record(fighter, 2, 5, Dt);

            Assert.That(stack.Bonus(fighter, 2, 10, Dt), Is.Zero);
        }

        [Test]
        public void Resolve_AppliesStackBonusToNonDashHitOnly()
        {
            var heavy = Class("Heavy");
            var normal = Class("Normal");
            float Push(float bonus, bool dashing)
            {
                var a = new FighterBody { Mass = heavy.Mass, Radius = heavy.Radius, Velocity = Vector3.right * 4f,
                    Class = heavy, PushStackBonus = bonus, Dashing = dashing };
                var b = new FighterBody { Mass = normal.Mass, Radius = normal.Radius, Position = Vector3.right * 0.5f,
                    Class = normal };
                CollisionResolver.Resolve(ref a, ref b, Balance, out _, out var push);
                return push;
            }

            Assert.That(Push(0.3f, false), Is.EqualTo(Push(0f, false) * 1.3f).Within(1e-3f));
            Assert.That(Push(0.3f, true), Is.EqualTo(Push(0f, true)).Within(1e-3f));
        }
    }
}
