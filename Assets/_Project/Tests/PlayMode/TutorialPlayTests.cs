#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.Hazards;
using SquishyBump.Match;
using SquishyBump.Net.Sync;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class TutorialPlayTests
    {
        private GameplayBootstrap app;
        private TutorialSession session;
        private const string Root = "Assets/_Project";
        private IEnumerator WaitFor(System.Func<bool> ready, float seconds = 10, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(ready(), Is.True, $"Tutorial wait timed out at line {line}. Step: {session?.Flow.Step}; " +
                $"player: {session?.Player.transform.position}; target: {session?.DashTarget.transform.position}.");
        }
        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1; session?.Dispose();
            if (app != null) { app.Session.Leave(); Object.Destroy(app.gameObject); }
            yield return SceneManager.LoadSceneAsync(Root + "/Scenes/MainMenu.unity");
        }
        [UnityTest]
        public IEnumerator SixSteps_UseRealFightersAndToyWithoutStartingMatch()
        {
            yield return SceneManager.LoadSceneAsync(Root + "/Scenes/Levels/L1.unity");
            app = new GameObject("Tutorial test host").AddComponent<GameplayBootstrap>();
            app.Store = null;
            Assert.That(app.Session.Host(SessionMode.SinglePlayer), Is.True);
            var profile = AssetDatabase.LoadAssetAtPath<TutorialProfile>(Root + "/Data/TutorialProfile.asset");
            var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>(Root + "/Data/Balance/BalanceProfile.asset");
            GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Fighters/{name}.prefab");
            var bounds = Object.FindFirstObjectByType<TrainingRingBounds>();
            var command = new InputCommand(1, Vector2.up, false, false, 0);
            var finished = false;
            session = new TutorialSession(app, profile, balance, bounds, Prefab("Cat"), Prefab("Chick"), Prefab("Bear"), Prefab("Penguin"),
                null, app.transform, () => command, skipped => { Assert.That(skipped, Is.False); finished = true; });
            Time.timeScale = 4;

            yield return WaitFor(() => session.Flow.Step == TutorialStep.Jump);
            command = default;
            session.Player.GetComponent<Rigidbody>().position = Vector3.down * 10;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(session.Flow.Step, Is.EqualTo(TutorialStep.Jump));

            command = new InputCommand(2, Vector2.zero, true, false, 0);
            yield return WaitFor(() => session.Flow.Step == TutorialStep.Push);
            Assert.That(session.Player.name, Does.StartWith("Cat"));
            Assert.That(session.Toy.gameObject.activeSelf, Is.True);
            command = new InputCommand(3, Vector2.up, false, false, 0);
            yield return WaitFor(() => session.Flow.Step == TutorialStep.LightDash);
            Assert.That(session.Player.name, Does.StartWith("Chick"));
            Assert.That(session.Toy.gameObject.activeSelf, Is.False);
            Assert.That(session.DashTarget.name, Does.StartWith("Penguin"));
            Assert.That(session.DashTarget.gameObject.activeSelf, Is.True);

            command = default;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var targetStart = session.DashTarget.transform.position.z;
            command = new InputCommand(4, Vector2.zero, false, true, 0);
            yield return WaitFor(() => session.DashTarget.transform.position.z > targetStart + 0.15f);
            Assert.That(session.Flow.Step, Is.EqualTo(TutorialStep.LightDash));
            var tutorialPanel = Object.FindFirstObjectByType<SquishyBump.UI.TutorialPanel>();
            Assert.That(tutorialPanel.FeedbackText, Does.Contain("Combo:"));
            command = default;
            yield return WaitFor(() => session.Player.DashReady);
            command = new InputCommand(5, Vector2.zero, false, true, 0);
            yield return WaitFor(() => session.Flow.Step == TutorialStep.HeavyDash);
            Assert.That(session.Player.name, Does.StartWith("Bear"));
            yield return new WaitForFixedUpdate();
            Assert.That(session.Player.DashChargeProgress, Is.LessThan(0f), "Holding Shift from Light must not charge Bear.");

            command = default;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            command = new InputCommand(5, Vector2.zero, false, true, 0);
            yield return WaitFor(() => session.Player.DashChargeProgress >= 0f);
            command = default;
            yield return WaitFor(() => session.Player.IsDashing);
            yield return WaitFor(() => !session.Player.IsDashing);
            Assert.That(session.Flow.Step, Is.EqualTo(TutorialStep.HeavyDash));

            yield return WaitFor(() => session.Player.DashReady);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            command = new InputCommand(6, Vector2.zero, false, true, 0);
            yield return WaitFor(() => session.Player.DashChargeProgress >= 0f);
            session.Player.Stun(0.3f);
            command = default;
            yield return WaitFor(() => !session.Player.IsStunned);
            Assert.That(session.Flow.Step, Is.EqualTo(TutorialStep.HeavyDash));

            command = new InputCommand(7, Vector2.zero, false, true, 0);
            yield return WaitFor(() => session.Player.DashChargeProgress >= 1f);
            command = default;
            yield return WaitFor(() => session.Flow.Step == TutorialStep.NormalDash);
            Assert.That(session.Player.name, Does.StartWith("Cat"));
            yield return WaitFor(() => session.Player.IsStunned);
            yield return WaitFor(() => tutorialPanel.FeedbackText.StartsWith("Repay ready"));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            command = new InputCommand(8, Vector2.right, false, true, 0);
            yield return WaitFor(() => session.Player.IsDashing);
            command = default;
            yield return WaitFor(() => !session.Player.IsDashing);
            Assert.That(session.Flow.Step, Is.EqualTo(TutorialStep.NormalDash), "A dash that misses Penguin must reset the exercise.");
            yield return WaitFor(() => tutorialPanel.FeedbackText.StartsWith("Repay ready"));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            command = new InputCommand(9, Vector2.zero, false, true, 0);
            yield return WaitFor(() => session.Player.IsPreparingDash || session.Player.IsDashing);
            Assert.That(finished, Is.False);
            yield return WaitFor(() => finished);
            Assert.That(Object.FindObjectsByType<MatchHost>(FindObjectsSortMode.None), Is.Empty);
            foreach (var ring in Object.FindObjectsByType<RingDrop>(FindObjectsSortMode.None))
                for (var i = 0; i < ring.BandCount; i++) Assert.That(ring.IsDropped(i), Is.False);
        }

        [Test]
        public void TutorialFlags_RoundTripAndOldV1SaveStillShowsTutorial()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"Version\":1,\"BestSurvivalLevel\":4}");
            Assert.That(old.TutorialCompleted || old.TutorialSkipped, Is.False);
            Assert.That(old.BestSurvivalLevel, Is.EqualTo(4));
            old.TutorialCompleted = true;
            var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(old));
            Assert.That(TutorialFlow.ShouldRun(true, 1, restored.TutorialCompleted, restored.TutorialSkipped), Is.False);
            Assert.That(restored.BestSurvivalLevel, Is.EqualTo(4));
        }
        [UnityTest]
        public IEnumerator ReplayTutorial_WithCompletedSave_OffersOnceWithoutChangingFlags()
        {
            yield return SceneManager.LoadSceneAsync(Root + "/Scenes/Boot.unity");
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).First(b => b.Launcher != null);
            app.Store = null;
            app.Settings.Rule = MatchRule.Survival;
            app.Saved.TutorialCompleted = true;
            app.Saved.TutorialSkipped = false;
            app.Launcher.StartSinglePlayer(replayTutorial: true);
            yield return WaitFor(() => app.Launcher.Tutorial != null);
            Assert.That(app.Launcher.Match, Is.Null);
            app.Launcher.Tutorial.Flow.Skip();
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            Assert.That(app.Saved.TutorialCompleted, Is.True);
            Assert.That(app.Saved.TutorialSkipped, Is.False);
            Assert.That(app.Launcher.Tutorial, Is.Null);
        }

        private IEnumerator OpenSinglePlayer(bool completed, bool skipped, bool skipCutscene = true)
        {
            yield return SceneManager.LoadSceneAsync(Root + "/Scenes/Boot.unity");
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).First(b => b.Launcher != null);
            app.Store = null;
            app.Settings.Rule = MatchRule.Survival;
            app.Saved.TutorialCompleted = completed;
            app.Saved.TutorialSkipped = skipped;
            yield return SceneManager.LoadSceneAsync(Root + "/Scenes/MainMenu.unity");
            yield return WaitFor(() => app.Launcher.Menu != null);
            var menu = app.Launcher.Menu;
            menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b => b.name == "Enter Lobby").onClick.Invoke();
            var cutscene = menu.GetComponentInChildren<SquishyBump.UI.CupCutscene>();
            Assert.That(cutscene, Is.Not.Null);
            Assert.That(app.Launcher.Tutorial, Is.Null);
            Assert.That(app.Launcher.Lobby, Is.Null);
            if (skipCutscene)
                cutscene.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "Skip cutscene").onClick.Invoke();
            else
                yield return WaitFor(() => cutscene == null, 15);
        }

        [UnityTest]
        public IEnumerator FirstRun_TutorialResultOpensLobbyAndUsesSelectedFighter([Values(true, false)] bool skip)
        {
            yield return OpenSinglePlayer(false, false, skipCutscene: skip);
            yield return WaitFor(() => app.Launcher.Tutorial != null);
            Assert.That(app.Launcher.Match, Is.Null);
            Assert.That(app.Launcher.Lobby, Is.Null);

            var panel = Object.FindFirstObjectByType<SquishyBump.UI.TutorialPanel>();
            if (skip)
                panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "Skip tutorial (Esc frees mouse)").onClick.Invoke();
            else
            {
                var flow = app.Launcher.Tutorial.Flow;
                flow.Observe(true, false, true, false, false);
                flow.Observe(false, true, false, false, false);
                flow.Observe(false, false, true, false, false);
                flow.Observe(false, false, true, false, true);
                for (var i = 0; i < 3; i++) flow.Observe(false, false, true, true, false);
            }
            yield return WaitFor(() => app.Launcher.Lobby != null && app.Launcher.Lobby.Motors.ContainsKey(0));
            Assert.That(app.Saved.TutorialSkipped, Is.EqualTo(skip));
            Assert.That(app.Saved.TutorialCompleted, Is.EqualTo(!skip));
            Assert.That(app.Launcher.Tutorial, Is.Null);
            var lobby = app.Launcher.Lobby;
            var stands = SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == "Store aisle").transform.Find("Fruit stands");
            const int pig = 1;
            lobby.Motors[0].GetComponent<Rigidbody>().position = stands.GetChild(pig).Find("Pick volume").GetComponent<Collider>().bounds.center;
            yield return WaitFor(() => lobby.Coordinator.State.Players.Single(p => p.Id == 0).Fruit == pig);
            lobby.GetComponentsInChildren<UnityEngine.UI.Button>(true)
                .Single(b => b.name == "Start" && b.transform.parent.name == "Lobby actions").onClick.Invoke();
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            Assert.That(app.Launcher.Match.Fighters.Single(f => f.Id == 0).Motor.name, Does.StartWith("Pig"));
            Assert.That(app.Launcher.Tutorial, Is.Null);
        }

        [UnityTest]
        public IEnumerator ExistingTutorialFlag_GoesStraightToLobby([Values(true, false)] bool completed)
        {
            yield return OpenSinglePlayer(completed, !completed);
            yield return WaitFor(() => app.Launcher.Lobby != null);
            Assert.That(app.Launcher.Tutorial, Is.Null);
            Assert.That(app.Launcher.Match, Is.Null);
        }

    }
}
#endif
