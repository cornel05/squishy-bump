#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.Hazards;
using SquishyBump.Match;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SquishyBump.Tests.PlayMode
{
    /// <summary>T07 (GDD 14.3, D52): no input at all, every level scene, both rules.</summary>
    public sealed class IdleMatchTests
    {
        private const string Root = "Assets/_Project";
        private const float RunTimeScale = 8f;
        private GameplayBootstrap app;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            if (app != null)
            {
                app.Session.Leave();
                Object.Destroy(app.gameObject);
            }
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/MainMenu.unity", LoadSceneMode.Single);
        }

        [UnityTest]
        public IEnumerator T07_IdleMatch_EndsByTimeLimitWithRankedSurvivors(
            [Values(1, 2, 3, 4, 5)] int number, [Values(MatchRule.Survival, MatchRule.Rank)] MatchRule rule)
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).First(b => b.Launcher != null);
            app.Store = null; // the run must not touch the user's save
            app.Settings.Rule = rule;
            app.Saved.TutorialCompleted = true;
            var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>($"{Root}/Data/Balance/BalanceProfile.asset");

            // Runs after the launcher's own sceneLoaded handler and before the match starts: drop every bot.
            void RemoveBots(Scene scene, LoadSceneMode mode) => app.Launcher.Match?.ConfigureBots(null);
            SceneManager.sceneLoaded += RemoveBots;
            var deadline = Time.realtimeSinceStartupAsDouble + balance.TimeLimitSeconds / RunTimeScale + 30f;
            try
            {
                app.Launcher.StartSinglePlayer(number);
                while (app.Launcher.Match?.Started != true && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
            }
            finally { SceneManager.sceneLoaded -= RemoveBots; }

            var match = app.Launcher.Match;
            Assert.That(match?.Started, Is.True, "Host match never started");
            var director = match.Director;
            Assert.That(director.Level, Is.EqualTo(number));
            Assert.That(director.Rule, Is.EqualTo(rule));
            Assert.That(match.Bots, Is.Empty, "An idle match has no bots");
            var ids = match.Fighters.Select(f => (ulong)f.Id).ToArray();
            var ringDrop = match.Hazards.OfType<RingDrop>().FirstOrDefault();
            if (number == 1) Assert.That(ringDrop, Is.Not.Null, "L1 must run the real H01");

            var eliminatedAt = new Dictionary<ulong, uint>();
            var positions = new Dictionary<ulong, Vector3>();
            IReadOnlyList<MatchStanding> result = null;
            int ringOuts = 0, results = 0, endTick = 0;
            void Record(MatchEvent e)
            {
                if (e.Kind == MatchEventKind.RingOut) ringOuts++;
                else if (e.Kind == MatchEventKind.Elimination) eliminatedAt.Add(e.FighterId, e.HostTick);
                else if (e.Kind == MatchEventKind.MatchResult)
                {
                    results++;
                    result = e.Standings;
                    endTick = director.ElapsedTicks;
                    // Same tick as the director's last arena sample.
                    foreach (var f in match.Fighters) positions[f.Id] = f.Motor.transform.position;
                }
            }

            app.Events.MatchRaised += Record;
            try
            {
                while (director.Phase != MatchPhase.Result && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    if (Time.timeScale > 0f) Time.timeScale = RunTimeScale;
                    yield return null;
                }
            }
            finally { app.Events.MatchRaised -= Record; }

            Assert.That(director.Phase, Is.EqualTo(MatchPhase.Result), $"No result, elapsed={director.ElapsedTicks}");
            Assert.That(results, Is.EqualTo(1));
            Assert.That(endTick, Is.InRange(1, Mathf.RoundToInt(balance.TimeLimitSeconds * balance.FixedStepHz)));
            Assert.That(result.Select(r => r.FighterId), Is.EquivalentTo(ids), "Every fighter is placed exactly once");

            // Survivors: more lives first, then closer to the centre (ties within the tolerance).
            // Eliminated: later elimination places higher, same tick shares a rank.
            var centre = Object.FindAnyObjectByType<TrainingRingBounds>().transform.position;
            float Distance(ulong id) => new Vector2(positions[id].x - centre.x, positions[id].z - centre.z).magnitude;
            var groups = new List<List<ulong>>();
            foreach (var byLives in ids.Where(id => !eliminatedAt.ContainsKey(id))
                .GroupBy(director.Lives).OrderByDescending(g => g.Key))
            {
                var anchor = float.NegativeInfinity;
                foreach (var id in byLives.OrderBy(Distance))
                {
                    if (Distance(id) - anchor > balance.GoldenCentreRingTieMeters + 1e-5f)
                    {
                        groups.Add(new List<ulong>());
                        anchor = Distance(id);
                    }
                    groups[groups.Count - 1].Add(id);
                }
            }
            var survivors = groups.Sum(g => g.Count);
            groups.AddRange(eliminatedAt.GroupBy(p => p.Value).OrderByDescending(g => g.Key)
                .Select(g => g.Select(p => p.Key).ToList()));
            var expected = new Dictionary<ulong, int>();
            foreach (var group in groups)
            {
                var rank = expected.Count + 1;
                foreach (var id in group) expected.Add(id, rank);
            }

            var summary = $"T07 L{number} {rule} seed={director.Seed} fighters={ids.Length} " +
                $"elapsed={endTick / (float)balance.FixedStepHz:0.00}s survivors={survivors} ringOuts={ringOuts} " +
                string.Join(" ", result.OrderBy(r => r.Rank).Select(r => $"{r.FighterId}:rank={r.Rank},lives={r.Lives}," +
                    (eliminatedAt.ContainsKey(r.FighterId) ? "out" : $"d={Distance(r.FighterId):0.00}")));
            var folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "TestResults");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"T07-L{number}-{rule}.log"), summary + "\n");

            foreach (var row in result)
                Assert.That(row.Rank, Is.EqualTo(expected[row.FighterId]), summary);
            if (number == 1)
            {
                Assert.That(ringDrop.IsDropped(0), Is.True, "H01 never dropped the outer band. " + summary);
                Assert.That(ringOuts, Is.GreaterThan(0), "H01 dropped nobody. " + summary);
            }
        }
    }
}
#endif
