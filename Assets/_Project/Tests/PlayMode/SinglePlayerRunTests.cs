using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.Hazards;
using SquishyBump.Match;
using SquishyBump.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class SinglePlayerRunTests
    {
        private GameplayBootstrap app;
        private Keyboard keyboard;

        [UnityTest]
        public IEnumerator SingleSurvival_EarlyRetryReloadsSameLevelAfterSixSecondFirstIntro()
        {
            yield return Boot();
            app.Saved.TutorialCompleted = true;
            var intros = new List<MatchEvent>();
            var countdowns = new List<MatchEvent>();
            app.Events.MatchRaised += e =>
            {
                if (e.Kind == MatchEventKind.Intro) intros.Add(e);
                if (e.Kind == MatchEventKind.Countdown && e.Value == 3) countdowns.Add(e);
            };
            app.Launcher.StartSinglePlayer();
            yield return WaitFor(() => intros.Count == 1);
            var match = app.Launcher.Match;
            Assert.That(app.Launcher.Overlay.CardVisible, Is.False);
            Time.timeScale = 5f;
            yield return WaitFor(() => app.Launcher.Overlay.CardVisible);
            Assert.That(match.Director.Phase, Is.EqualTo(MatchPhase.Intro));
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing);
            Assert.That(intros[0].Value, Is.EqualTo(Mathf.RoundToInt(6f / Time.fixedDeltaTime)));
            Assert.That(countdowns[0].HostTick - intros[0].HostTick, Is.EqualTo((uint)intros[0].Value));

            var p = new Vector3(0f, -20f, 0f);
            match.Fighters[0].Motor.ResetForRespawn(p);
            yield return WaitFor(() => match.Fighters[0].Out);
            Assert.That(match.Director.Phase, Is.EqualTo(MatchPhase.Playing));
            bool Spectating() => app.Launcher.Overlay.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith("SPECTATING"));
            // The camera stays for the fall and splash, then moves on.
            Assert.That(Spectating(), Is.False);
            yield return WaitFor(Spectating);
            yield return ClickResult("Retry");
            yield return WaitFor(() => intros.Count == 2);
            Assert.That(app.Launcher.Match, Is.Not.SameAs(match));
            Assert.That(app.Launcher.Match.Director.Level, Is.EqualTo(1));
            Assert.That(app.Launcher.SingleRun.Retries, Is.EqualTo(1));
            Assert.That(intros[1].Value, Is.Zero);
            Assert.That(app.Launcher.Overlay.CardVisible, Is.True);
            yield return WaitFor(() => countdowns.Count == 2);
            Assert.That(countdowns[1].HostTick - intros[1].HostTick,
                Is.EqualTo((uint)Mathf.RoundToInt(2.5f / Time.fixedDeltaTime)));
        }

        [UnityTest]
        public IEnumerator MovingGround_SpawnShield_CoversTheFirstSecondsAfterGo()
        {
            yield return Boot();
            app.Saved.TutorialCompleted = true;
            app.Launcher.StartSinglePlayer(2);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Time.timeScale = 5f;
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing, 8f);
            yield return new WaitForFixedUpdate();
            var fruit = GameObject.FindObjectsByType<SquishyBump.Physics.PlayerMotor>(FindObjectsSortMode.None);
            var box = Object.FindFirstObjectByType<SquishyBump.Hazards.MovingGround>().GetComponentInChildren<BoxCollider>();
            Assert.That(match.IsShielded(0), Is.True);
            Assert.That(fruit.All(m => m.Invulnerable), Is.True);
            Assert.That(fruit.All(m => UnityEngine.Physics.GetIgnoreCollision(m.GetComponent<SphereCollider>(), box)), Is.True);
            yield return WaitFor(() => match.Director.ElapsedTicks * Time.fixedDeltaTime > 3f, 8f);
            Assert.That(match.IsShielded(0), Is.False);
            var alive = Object.FindObjectsByType<SquishyBump.Physics.PlayerMotor>(FindObjectsSortMode.None);
            Assert.That(alive.Any(m => m.Invulnerable), Is.False);
        }

        private sealed class ThreatEverywhere : SquishyBump.Core.IHazard, SquishyBump.Core.IHazardZones
        {
            public void Bind(SquishyBump.Core.IGameEventSink sink, SquishyBump.Core.IFighterPhysics fighters) { }
            public void StepOnHost(int playingTicks, uint hostTick, float dt) { }
            public void ShowAt(float playingSeconds) { }
            public IReadOnlyList<SquishyBump.Core.HazardZone> ThreatenedZones(int playingTick, float dt) =>
                new[] { new SquishyBump.Core.HazardZone(Vector3.zero, 100f) };
        }

        // A shrunk floor can lie wholly inside hazard zones; L1 keeps waiting for a clear point.
        [UnityTest]
        public IEnumerator Respawn_WholeFloorThreatened_PlacesOnlyOnCrumbledLevels([Values(3, 1)] int level)
        {
            yield return Boot();
            app.Saved.TutorialCompleted = true;
            app.Launcher.StartSinglePlayer(level);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Time.timeScale = 5f;
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing, 8f);
            var fighter = match.Fighters[1];
            fighter.Motor.ResetForRespawn(new Vector3(0f, -20f, 0f));
            yield return WaitFor(() => fighter.Out);

            const System.Reflection.BindingFlags hidden =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var hazards = (List<SquishyBump.Core.IHazard>)match.GetType().GetField("hazardList", hidden).GetValue(match);
            hazards.Add(new ThreatEverywhere());
            var placed = (bool)match.GetType().GetMethod("TryRespawn", hidden).Invoke(match, new object[] { fighter.Id });

            Assert.That(placed, Is.EqualTo(level != 1));
            if (placed)
                Assert.That(UnityEngine.Physics.Raycast(fighter.Motor.transform.position, Vector3.down, 2f), Is.True,
                    "respawned over floor");
        }

        [UnityTest]
        public IEnumerator SingleSurvival_IntroKeySkipsAndResultSuspendsInput()
        {
            yield return Boot();
            app.Saved.TutorialCompleted = true;
            app.Launcher.StartSinglePlayer();
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started &&
                GameObject.Find("Overview Camera") != null);
            var match = app.Launcher.Match;
            Assert.That(match.Director.Phase, Is.EqualTo(MatchPhase.Intro));
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            yield return null;
            Assert.That(match.LookEnabled, Is.False, "Mouse look stays locked during the flyover.");
            Assert.That(GameObject.Find("Skip Hint"), Is.Not.Null);
            MatchEvent countdown = default;
            uint? skipTick = null;
            app.Events.MatchRaised += e =>
            {
                if (e.Kind == MatchEventKind.Countdown && e.Value == 3) countdown = e;
            };
            using (InputSystem.onAnyButtonPress.Call(button =>
            {
                if (button.device == keyboard) skipTick ??= app.Clock.Tick;
            }))
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return WaitFor(() => countdown.EventId != 0, 3f, "Space did not skip the flyover.");
                Assert.That(skipTick, Is.Not.Null);
                Assert.That(countdown.HostTick, Is.EqualTo(skipTick.Value + 1));
            }
            Assert.That(match.LookEnabled, Is.True);
            Assert.That(GameObject.Find("Skip Hint"), Is.Null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Time.timeScale = 5f;
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing, message: "Countdown did not reach GO.");

            var local = match.Fighters[0];
            var bot = match.Fighters[1];
            foreach (var fighter in match.Fighters.Where(f => f != bot))
                fighter.Motor.ResetForRespawn(new Vector3(0f, -20f, 0f));
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Result && local.Motor.gameObject.activeSelf,
                message: "Result did not reactivate the local fighter.");
            Assert.That(match.Director.Placements[0].FighterId, Is.EqualTo(bot.Id));

            Time.timeScale = 1f;
            bot.Motor.ResetForRespawn(bot.SpawnPosition);
            local.Motor.ResetForRespawn(local.SpawnPosition);
            var localBefore = local.Motor.transform.position;
            var botBefore = bot.Motor.transform.position;
            // Batchmode can route queued keyboard state to the unfocused Editor instead of the game.
            InputState.Change(keyboard, new KeyboardState(Key.W), InputUpdateType.Dynamic);
            Assert.That(keyboard.wKey.isPressed, Is.True);
            for (var i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
            // SB-91: the result page covers the arena on every peer, so it suspends the local input too.
            Assert.That(Vector3.ProjectOnPlane(local.Motor.transform.position - localBefore, Vector3.up).magnitude,
                Is.LessThan(0.05f));
            Assert.That(Vector3.ProjectOnPlane(bot.Motor.transform.position - botBefore, Vector3.up).magnitude,
                Is.LessThan(0.05f));
            local.Motor.ResetForRespawn(new Vector3(0f, -20f, 0f));
            yield return WaitFor(() => local.Motor.transform.position.y > -1f, message: "Result did not reset the fallen fighter.");
            Assert.That(match.Director.Placements[0].FighterId, Is.EqualTo(bot.Id));

            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            var ring = match.Hazards.OfType<RingDrop>().Single();
            var penultimateDrop = Mathf.RoundToInt(105f / Time.fixedDeltaTime);
            ring.StepOnHost(penultimateDrop, app.Tick, Time.fixedDeltaTime);
            local.Motor.ResetForRespawn(new Vector3(0f, -20f, 0f));
            yield return WaitFor(() => local.Motor.transform.position.y > -1f, message: "No safe result spawn on the remaining ring.");
            Assert.That(Vector3.ProjectOnPlane(local.Motor.transform.position, Vector3.up).magnitude, Is.LessThan(3.01f));
            Assert.That(match.Director.Placements[0].FighterId, Is.EqualTo(bot.Id));
        }

        [UnityTest]
        public IEnumerator LobbyPick_StartsL1WithFiveOtherCharacters()
        {
            yield return Boot();
            app.Saved.TutorialCompleted = true;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/MainMenu.unity");
            var menu = app.Launcher.Menu;
            menu.ShowPage("Single Player");
            menu.GetComponentsInChildren<Button>()
                .Single(b => b.GetComponentInChildren<Text>()?.text == "Enter Lobby").onClick.Invoke();
            var opening = menu.GetComponentInChildren<CupCutscene>();
            Assert.That(opening, Is.Not.Null);
            Assert.That(opening.gameObject.name, Is.EqualTo("B01 Opening"));
            Assert.That(opening.GetComponentsInChildren<Text>().Single(t => t.name == "Subtitle").text,
                Does.Contain("Six squishies"));
            Assert.That(app.Session.State, Is.EqualTo(SessionState.Idle));
            SkipCutscene(opening);
            yield return WaitFor(() => app.Launcher.Lobby != null && app.Launcher.Lobby.Coordinator != null);
            var lobby = app.Launcher.Lobby;
            Assert.That(lobby.Coordinator.ClaimFromHostPosition(0, 4), Is.True);
            lobby.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<Text>()?.text == "Start").onClick.Invoke();
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Assert.That(match.Director.Level, Is.EqualTo(1));
            Assert.That(Object.FindFirstObjectByType<CupCutscene>(), Is.Null);
            Assert.That(match.Fighters.Single(f => f.Id == 0).Fruit, Is.EqualTo(4));
            Assert.That(match.Fighters.Select(f => (int)f.Fruit).OrderBy(x => x), Is.EqualTo(Enumerable.Range(0, 6)));
            Assert.That(match.Bots, Has.Count.EqualTo(5));
            Assert.That(match.Fighters.Where(f => f.Id != 0).Select(f => f.BotTier), Is.All.EqualTo(1));
        }

        [UnityTest] public IEnumerator SingleSurvival_FiveArenaFlow_RetryTieAndSummary() => RunFiveLevels(MatchRule.Survival);
        [UnityTest] public IEnumerator SingleRank_FiveArenaFlow_AdvancesAfterLossAndKeepsScores() => RunFiveLevels(MatchRule.Rank);

        private IEnumerator RunFiveLevels(MatchRule rule)
        {
            yield return Boot();
            app.Settings.Rule = rule;
            Assert.That(app.Session.Host(SessionMode.SinglePlayer), Is.True);
            app.SetLobbySelection(new LobbyState(1, rule, 5, 0, true, new[] { new LobbyPlayer(0, 3, true) }));
            app.Saved.TutorialCompleted = true;
            app.Launcher.StartSinglePlayer(1, 913);
            var log = new List<string>();
            Dictionary<ushort, byte> characters = null;
            ScoreService scores = null;
            for (var n = 1; n <= 5; n++)
            {
                yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started && app.Launcher.Match.Director.Level == n);
                var match = app.Launcher.Match;
                Time.timeScale = 8;
                yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("L" + n));
                Assert.That(app.Session.CanSimulateGameplay, Is.True);
                Assert.That(match.Fighters, Has.Count.EqualTo(6));
                var current = match.Fighters.ToDictionary(f => f.Id, f => f.Fruit);
                characters ??= current;
                Assert.That(current, Is.EquivalentTo(characters));
                Assert.That(match.Fighters.Single(f => f.Id == 0).Fruit, Is.EqualTo(3));
                Assert.That(match.Fighters.Where(f => f.Id != 0).OrderBy(f => f.Id).Select(f => f.BotTier),
                    Is.EqualTo(app.Launcher.SingleRun.Current.Tiers));
                Assert.That(match.Director.Seed, Is.EqualTo(app.Launcher.SingleRun.Current.Seed));
                if (rule == MatchRule.Rank)
                { scores ??= match.Director.Scores; Assert.That(match.Director.Scores, Is.SameAs(scores)); }
                var starts = match.Fighters.Where(f => f.Id != 0).ToDictionary(f => f.Id, f => f.Motor.transform.position);
                yield return new WaitForSeconds(2);
                Assert.That(match.Bots.Values.All(b => b.Replans > 0), Is.True, "Bot thật phải nhận clock/navigation trước khi điều khiển outcome.");
                Assert.That(match.Fighters.Where(f => f.Id != 0).Any(f => Vector3.Distance(starts[f.Id], f.Motor.transform.position) > 0.1f), Is.True);
                log.Add($"L{n}: seed={match.Director.Seed}; characters={string.Join(",", current.Select(p => p.Key + ":" + p.Value))}; tiers={string.Join(",", app.Launcher.SingleRun.Current.Tiers)}; botsMoved=true");

                if (rule == MatchRule.Survival && n == 2)
                {
                    var seed = match.Director.Seed;
                    var tiers = match.Fighters.Select(f => f.BotTier).ToArray();
                    foreach (var tie in new[] { false, true })
                    {
                        Drop(match, tie ? null : match.Fighters[1].Id);
                        yield return WaitFor(() => match.Director.Phase == MatchPhase.Result);
                        Assert.That(match.Director.GetSinglePlayerOutcome(0), Is.EqualTo(SurvivalOutcome.Retry));
                        yield return ClickResult("Retry");
                        var previous = match;
                        yield return WaitFor(() => app.Launcher.Match != previous && app.Launcher.Match.Started);
                        match = app.Launcher.Match;
                        Assert.That(match.Director.Level, Is.EqualTo(2));
                        Assert.That(match.Director.Seed, Is.EqualTo(seed));
                        Assert.That(match.Fighters.ToDictionary(f => f.Id, f => f.Fruit), Is.EquivalentTo(characters));
                        Assert.That(match.Fighters.Select(f => f.BotTier), Is.EqualTo(tiers));
                        Assert.That(match.Hazards.Count, Is.GreaterThan(0));
                        yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing);
                    }
                    Assert.That(app.Launcher.SingleRun.Retries, Is.EqualTo(2));
                    log.Add("L2 loss+tie: reloaded scene, same seed/characters/tiers, retries=2");
                }

                if (rule == MatchRule.Survival) Drop(match, 0);
                else
                {
                    // Fixture điều khiển ring-out qua kill plane; Rank phải đi tiếp dù người chơi thua.
                    var deadline = Time.realtimeSinceStartup + 15;
                    while (match.Director.Phase != MatchPhase.Result && Time.realtimeSinceStartup < deadline)
                    { Drop(match, match.Fighters[1].Id); yield return null; }
                }
                yield return WaitFor(() => match.Director.Phase == MatchPhase.Result);
                if (n < 5)
                {
                    Assert.That(Object.FindFirstObjectByType<CupCutscene>(), Is.Null);
                    yield return ClickResult("Continue");
                }
                else
                {
                    yield return WaitFor(() => app.Launcher.SingleRun.Finished);
                    Assert.That(app.Launcher.SingleRun.LevelsCleared, Is.EqualTo(5));
                    var ending = app.Launcher.Overlay.GetComponentInChildren<CupCutscene>();
                    Assert.That(ending, Is.Not.Null);
                    Assert.That(ending.gameObject.name, Is.EqualTo("B09 Ending"));
                    Assert.That(ending.GetComponentsInChildren<Text>().Single(t => t.name == "Subtitle").text,
                        Does.Contain("Five play areas completed."));
                    var resultBeforeSkip = app.Launcher.Overlay.ResultText;
                    SkipCutscene(ending);
                    Assert.That(app.Launcher.Overlay.GetComponentInChildren<CupCutscene>(), Is.Null);
                    Assert.That(app.Launcher.Overlay.ResultText, Is.EqualTo(resultBeforeSkip));
                    Assert.That(app.Launcher.Overlay.ResultText, Does.Contain("CLEARED 5/5 LEVELS"));
                    if (Application.platform == RuntimePlatform.WindowsPlayer)
                    {
                        Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
                        Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
                        for (var frame = 0; frame < 12; frame++) yield return null;
                        var capture = Path.Combine(EvidenceRoot(), $"TestResults/SB26-{rule}-Summary.png");
                        Directory.CreateDirectory(Path.GetDirectoryName(capture));
                        if (File.Exists(capture)) File.Delete(capture);
                        ScreenCapture.CaptureScreenshot(capture);
                        yield return new WaitForSecondsRealtime(0.5f);
                        Assert.That(File.Exists(capture), Is.True);
                    }
                    yield return ClickResult("Next");
                    yield return WaitFor(() => SceneManager.GetActiveScene().name == "Lobby");
                    Assert.That(app.Session.State, Is.Not.EqualTo(SessionState.Idle));
                }
            }
            Directory.CreateDirectory(Path.Combine(EvidenceRoot(), "TestResults"));
            File.WriteAllLines(Path.Combine(EvidenceRoot(), $"TestResults/SB26-{Application.platform}-{rule}-Flow.txt"), log);
        }

        private static void SkipCutscene(CupCutscene cutscene)
        {
            var skip = cutscene.GetComponentsInChildren<Button>()
                .Single(b => b.GetComponentInChildren<Text>()?.text == "Skip cutscene");
            skip.onClick.Invoke();
            skip.onClick.Invoke();
        }

        private static string EvidenceRoot()
        {
            var project = new DirectoryInfo(Application.dataPath);
            while (project != null && !File.Exists(Path.Combine(project.FullName, "ProjectSettings/ProjectVersion.txt"))) project = project.Parent;
            Assert.That(project, Is.Not.Null, "Đặt test Player dưới Builds/ của project.");
            return project.FullName;
        }

        private static void Drop(MatchHost match, ushort? survivor)
        {
            foreach (var f in match.Fighters.Where(f => !f.Out && f.Id != survivor))
            {
                var p = new Vector3(0, -20, 0);
                f.Motor.transform.position = p;
                f.Motor.GetComponent<Rigidbody>().position = p;
            }
        }

        private IEnumerator ClickResult(string caption)
        {
            Button button = null;
            yield return WaitFor(() =>
            {
                button = app.Launcher.Overlay.GetComponentsInChildren<Button>()
                    .FirstOrDefault(b => b.GetComponentInChildren<Text>()?.text == caption);
                return button != null;
            }, 6);
            button.onClick.Invoke();
            if (caption != "Next") button.onClick.Invoke(); // Nhấp lặp không được nhảy hai màn/tăng retry hai lần.
        }

        private IEnumerator Boot()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Boot.unity");
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).First(b => b.Launcher != null);
            app.Store = null;
            app.Settings.Rule = MatchRule.Survival;
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds = 15, string message = "Hết thời gian chờ trạng thái trận.")
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, message);
        }

        [UnityTest]
        public IEnumerator SingleSurvival_Loss_OffersRetryInsteadOfLeavingRun()
        {
            yield return Boot();
            app.Saved.TutorialCompleted = true;
            app.Launcher.StartSinglePlayer();
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Time.timeScale = 8;
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing);
            // Đưa các quả qua kill plane để arena sampling thật chốt kết quả thua.
            foreach (var fighter in match.Fighters.Where(f => f.Id != match.Fighters[1].Id))
            {
                var p = new Vector3(0, -20, 0);
                fighter.Motor.transform.position = p;
                fighter.Motor.GetComponent<Rigidbody>().position = p;
            }
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Result);
            yield return new WaitForSecondsRealtime(3.1f);
            Assert.That(app.Launcher.Overlay.GetComponentsInChildren<Button>()
                .Select(b => b.GetComponentInChildren<Text>()?.text), Does.Contain("Retry"));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (app != null) { app.Session.Leave(); Object.Destroy(app.gameObject); }
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/MainMenu.unity");
        }
    }
}
