#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.UI;
using SquishyBump.UI.Menus;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class MatchHudTests
    {
        private GameObject root;
        private const string Data = "Assets/_Project/Data";

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (root != null) Object.Destroy(root);
            yield return null;
        }

        private static BalanceProfile Balance() => AssetDatabase.FindAssets("t:BalanceProfile", new[] { Data })
            .Select(g => AssetDatabase.LoadAssetAtPath<BalanceProfile>(AssetDatabase.GUIDToAssetPath(g))).First();

        [UnityTest]
        public IEnumerator SurvivalBoard_ShowsOnlyKnockedOut_RankKeepsPoints()
        {
            var root = new GameObject("HUD board test");
            var hud = root.AddComponent<MatchHud>();
            hud.Init(Balance(), 2);
            var rows = new[] { new MatchStanding(1, 1, 0, 1), new MatchStanding(2, 2, 0, 0) };
            hud.SetStandings(rows, id => "Fruit " + id, _ => Color.white, MatchRule.Survival, 2, 5);
            var texts = root.GetComponentsInChildren<UnityEngine.UI.Text>(true);
            Assert.That(texts.Count(t => t.text == "\nOUT"), Is.EqualTo(1));
            hud.SetStandings(rows, id => "Fruit " + id, _ => Color.white, MatchRule.Rank, 2, 5);
            Assert.That(texts.Count(t => t.text == "0p 1L\n0p 0L"), Is.EqualTo(1));
            Object.Destroy(root);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Board_MarksLocalRowAndFitsItsText()
        {
            root = new GameObject("HUD board fit test");
            var hud = root.AddComponent<MatchHud>();
            hud.Init(Balance(), 2);
            var rows = new[] { new MatchStanding(1, 1, 0, 3), new MatchStanding(2, 2, 0, 3) };
            foreach (var rule in new[] { MatchRule.Rank, MatchRule.Survival })
            {
                hud.SetStandings(rows, id => id == 2 ? "Penguin" : "Cat", _ => Color.white, rule, 2, 5, localId: 2);
                yield return null;
                yield return null; // the board refits in LateUpdate once the canvas scale settles
                var names = root.GetComponentsInChildren<UnityEngine.UI.Text>(true).Single(t => t.name == "Board");
                var lines = names.text.Split((char)10);
                Assert.That(lines[0], Does.Not.Contain("(YOU)"));
                Assert.That(lines[1], Does.Contain("PENGUIN").And.EndWith("(YOU)"));
                var board = (RectTransform)names.transform.parent;
                Assert.That(names.rectTransform.rect.width, Is.GreaterThanOrEqualTo(names.preferredWidth));
                Assert.That(names.rectTransform.rect.height, Is.GreaterThanOrEqualTo(names.preferredHeight));
                var values = root.GetComponentsInChildren<UnityEngine.UI.Text>(true).Single(t => t.name == "Board Values");
                var valuesWidth = values.text.Trim().Length > 0 ? values.preferredWidth : 0f;
                // Width is the two columns plus the fixed insets and column gap, nothing more.
                Assert.That(board.rect.width - names.preferredWidth - valuesWidth, Is.InRange(36f, 61f));
                Assert.That(board.rect.height, Is.LessThan(120f));
            }
        }

        [UnityTest]
        public IEnumerator Hud_ClockAndDynamicDashFollowConfirmedValues()
        {
            root = new GameObject("HUD test");
            var hud = root.AddComponent<MatchHud>();
            hud.Init(Balance(), 2);
            hud.SetClock(104);
            Assert.That(hud.ClockColor, Is.EqualTo(UiFactory.Teal));
            hud.SetClock(105);
            Assert.That(hud.ClockColor.r, Is.GreaterThan(0.5f));
            Assert.That(hud.ClockColor.g, Is.GreaterThan(0.3f));
            hud.SetClock(140);
            Assert.That(hud.ClockColor, Is.EqualTo(Color.red));
            Assert.That(hud.ClockText, Is.EqualTo("00:10"));
            hud.SetRemaining(4, 6);
            Assert.That(hud.RemainingText, Is.EqualTo("Fruit 4/6"));
            var definition = AssetDatabase.FindAssets("t:FruitDefinition", new[] { Data })
                .Select(g => AssetDatabase.LoadAssetAtPath<FruitDefinition>(AssetDatabase.GUIDToAssetPath(g))).First();
            hud.SetFruit(definition);
            Assert.That(hud.FruitText, Is.EqualTo(definition.DisplayName));
            Assert.That(hud.ClassText, Does.Contain(definition.Class.name).And.Contain($"{definition.Class.Mass:0.#} kg"));
            hud.SetDash(1.25f);
            Assert.That(hud.DashFill, Is.EqualTo(0.5f).Within(0.001f));
            hud.SetDash(3f, cooldownSeconds: 4f);
            Assert.That(hud.DashFill, Is.EqualTo(0.25f).Within(0.001f));
            hud.SetDash(0.75f, cooldownSeconds: 1.5f, charges: 1, capacity: 2);
            Assert.That(hud.DashText, Does.Contain("1/2"));
            Assert.That(hud.DashFill, Is.EqualTo(0.5f).Within(0.001f));
            hud.SetDash(0);
            Assert.That(hud.DashText, Does.Contain("READY"));
            yield return null;
            foreach (var label in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                Assert.That(label.rectTransform.anchorMin.y, Is.EqualTo(0).Or.EqualTo(1), "HUD nằm sát cạnh, giữ trống giữa màn hình");
        }

        [UnityTest]
        public IEnumerator Board_SortsByValueAndKeepsOrderOnTies()
        {
            root = new GameObject("HUD board test");
            var hud = root.AddComponent<MatchHud>();
            hud.Init(Balance(), 2);
            hud.SetBoard(new[] { ("Kiwi", 2, Color.green), ("Plum", 13, Color.magenta), ("Fig", 2, Color.red) });
            Assert.That(hud.BoardText.Split((char)10), Is.EqualTo(new[] { "1 Plum 13", "2 Kiwi 2", "3 Fig 2" }));
            hud.SetClock(200);
            Assert.That(hud.ClockText, Is.EqualTo("00:00"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator L1_ClockUsesNextRingDrop()
        {
            root = new GameObject("HUD L1 test");
            var hud = root.AddComponent<MatchHud>();
            hud.Init(Balance(), 1);
            hud.SetClock(35);
            Assert.That(hud.ClockText, Is.EqualTo("00:10"));
            Assert.That(hud.ClockColor, Is.EqualTo(Color.red));
            hud.SetClock(45);
            Assert.That(hud.ClockText, Is.EqualTo("00:30"));
            Assert.That(hud.ClockColor, Is.EqualTo(UiFactory.Teal));
            hud.SetClock(135);
            Assert.That(hud.ClockText, Is.EqualTo("00:00"), "Không đếm lại tới 150 s sau khi vành cuối đã rụng");
            yield return null;
        }
    }
}
#endif
