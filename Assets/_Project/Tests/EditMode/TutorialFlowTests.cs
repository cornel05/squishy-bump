using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Match;

namespace SquishyBump.Tests.EditMode
{
    public sealed class TutorialFlowTests
    {
        private static void ToPush(TutorialFlow flow)
        {
            flow.Observe(true, false, true, false, false);
            flow.Observe(false, true, false, false, false);
            flow.Observe(false, false, true, false, false);
        }

        [Test]
        public void SixSteps_MoveJumpPushThenDashEachClass()
        {
            var flow = new TutorialFlow(() => true);
            var steps = new System.Collections.Generic.List<TutorialStep>();
            flow.Changed += steps.Add;
            flow.Observe(false, true, false, true, true);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Move));
            ToPush(flow);
            flow.Observe(false, false, true, true, false);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Push));
            flow.Observe(false, false, true, false, true);
            for (var i = 0; i < 3; i++) flow.Observe(false, false, true, true, false);
            flow.Skip();
            Assert.That(steps, Is.EqualTo(new[] { TutorialStep.Jump, TutorialStep.Push, TutorialStep.LightDash,
                TutorialStep.HeavyDash, TutorialStep.NormalDash, TutorialStep.Completed }));
        }

        [Test]
        public void JumpRequiresTakeoffAirborneAndLanding_FallResetKeepsStep()
        {
            var flow = new TutorialFlow(() => true);
            flow.Observe(true, false, true, false, false);
            flow.Observe(false, false, false, false, false);
            flow.Observe(false, false, true, false, false);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Jump));
            flow.Observe(false, true, false, false, false);
            flow.PlayerReset();
            flow.Observe(false, false, true, false, false);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Jump));
            flow.Observe(false, true, false, false, false);
            flow.Observe(false, false, true, false, false);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Push));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void SkipAtEveryStep_FinishesExactlyOnce(int target)
        {
            var flow = new TutorialFlow(() => true);
            if (target == 1) flow.Observe(true, false, true, false, false);
            if (target >= 2) ToPush(flow);
            if (target >= 3) flow.Observe(false, false, true, false, true);
            for (var i = 3; i < target; i++) flow.Observe(false, false, true, true, false);
            var changes = 0;
            flow.Changed += _ => changes++;
            flow.Skip();
            flow.Skip();
            flow.Observe(true, true, true, true, true);
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Skipped));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void ClientCannotAdvanceOrSkip()
        {
            var flow = new TutorialFlow(() => false);
            flow.Observe(true, true, true, true, true);
            flow.Skip();
            Assert.That(flow.Step, Is.EqualTo(TutorialStep.Move));
        }

        [TestCase(true, 1, false, false, true)] [TestCase(false, 1, false, false, false)]
        [TestCase(true, 2, false, false, false)] [TestCase(true, 1, true, false, false)]
        [TestCase(true, 1, false, true, false)]
        public void Eligibility_OnlyFirstSingleL1(bool single, int level, bool completed, bool skipped, bool expected) =>
            Assert.That(TutorialFlow.ShouldRun(single, level, completed, skipped), Is.EqualTo(expected));
    }
}
