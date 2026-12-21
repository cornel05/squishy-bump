using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.UI.Menus;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SquishyBump.Tests.PlayMode
{
    /// <summary>SB-75: hearts and result pages follow the UX/UI kit and only show the values they are given.</summary>
    public sealed class MatchOverlayTests
    {
        private GameObject root;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (root != null) Object.Destroy(root);
            yield return null;
        }

        private MatchOverlay NewOverlay()
        {
            root = new GameObject("Overlay test");
            var overlay = root.AddComponent<MatchOverlay>();
            overlay.Init();
            return overlay;
        }

        [UnityTest]
        public IEnumerator Hearts_LostLivesTurnGrey()
        {
            var overlay = NewOverlay();
            overlay.ShowHud(2, 3);
            Assert.That(overlay.HeartSprites, Is.EqualTo(new[] { "hud_heart", "hud_heart", "hud_heart_lost" }));
            overlay.ShowHud(0, 3);
            Assert.That(overlay.HeartSprites, Is.EqualTo(new[] { "hud_heart_lost", "hud_heart_lost", "hud_heart_lost" }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RoundResult_ShowsRoundBannerAndHighlightsOnlyTheLocalRow()
        {
            var overlay = NewOverlay();
            var standings = new[] { new MatchStanding(5, 1, 10), new MatchStanding(2, 2, 6), new MatchStanding(7, 3, 1) };
            overlay.ShowResult(standings, id => $"Fruit {id}", id => (int)id, round: 3, localId: 2);
            var images = root.GetComponentsInChildren<Image>();
            Assert.That(images.Any(i => i.sprite != null && i.sprite.name == "banner_round_3"), Is.True);
            var rows = images.Where(i => i.name.StartsWith("Row ")).ToList();
            Assert.That(rows.Select(r => r.name), Is.EqualTo(new[] { "Row 1", "Row 2 (you)", "Row 3" }));
            Assert.That(rows[1].material, Is.SameAs(Graphic.defaultGraphicMaterial));
            foreach (var other in new[] { rows[0], rows[2] })
                Assert.That(other.GetComponentsInChildren<Image>().Select(i => i.material.shader.name),
                    Is.All.EqualTo("SquishyBump/UI Grayscale"), "frame, medal and avatar are greyed");
            Assert.That(overlay.ResultText, Does.StartWith("RESULTS"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Home_StaysOnEveryPageAndOnlyReportsTheClick()
        {
            var overlay = NewOverlay();
            var clicks = 0;
            overlay.AttachHome(() => clicks++);
            var standings = new[] { new MatchStanding(1, 1, 3) };
            overlay.ShowResult(standings, id => $"Fruit {id}", round: 1);
            overlay.ShowSessionResult(standings, id => $"Fruit {id}");
            yield return null;
            var home = root.GetComponentsInChildren<Button>().Single(b => b.name == "Home");
            Assert.That(home.transform.GetSiblingIndex(), Is.EqualTo(home.transform.parent.childCount - 1));
            home.onClick.Invoke();
            Assert.That(clicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SessionResult_ShowsScoreOnVisiblePodiumCard()
        {
            var overlay = NewOverlay();
            overlay.ShowSessionResult(new[] { new MatchStanding(1, 1, 17, 2), new MatchStanding(2, 2, 9, 0) }, id => $"Animal {id}");
            Assert.That(root.GetComponentsInChildren<Text>().Any(t => t.enabled && t.text == "SCORE: 17"),
                Is.True, "Podium phải hiển thị điểm, không chỉ ở summary ẩn.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SurvivalResults_ShowNoScore()
        {
            var overlay = NewOverlay();
            var standings = new[] { new MatchStanding(1, 1, 0, 1), new MatchStanding(2, 2, 0, 0) };
            overlay.ShowResult(standings, id => $"Fruit {id}", round: 1, localId: 1, rule: MatchRule.Survival);
            AssertNoScore(overlay);
            yield return null; // the replaced page is destroyed at end of frame
            overlay.ShowSessionResult(standings, id => $"Fruit {id}", rule: MatchRule.Survival);
            AssertNoScore(overlay);
        }

        private void AssertNoScore(MatchOverlay overlay)
        {
            Assert.That(root.GetComponentsInChildren<Text>().Select(t => t.text), Has.None.Contains("SCORE"));
            Assert.That(root.GetComponentsInChildren<Image>().Select(i => i.sprite != null ? i.sprite.name : ""), Has.None.EqualTo("ribbon_score"));
            Assert.That(overlay.ResultText, Does.Not.Contain("pts"));
        }

        [UnityTest]
        public IEnumerator SessionResult_PutsTopThreeOnPodiums()
        {
            var overlay = NewOverlay();
            var standings = new[] { new MatchStanding(1, 1, 0), new MatchStanding(2, 2, 0), new MatchStanding(3, 3, 0), new MatchStanding(4, 4, 0) };
            overlay.ShowSessionResult(standings, id => $"Fruit {id}");
            var podiums = root.GetComponentsInChildren<Image>().Where(i => i.name.StartsWith("Podium ")).Select(i => i.name);
            Assert.That(podiums, Is.EquivalentTo(new[] { "Podium 1", "Podium 2", "Podium 3" }));
            Assert.That(overlay.ResultText, Does.Contain("CHAMPION - Fruit 1"));
            yield return null;
        }
    }
}
