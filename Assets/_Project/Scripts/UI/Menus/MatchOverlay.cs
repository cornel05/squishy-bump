using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;

namespace SquishyBump.UI.Menus
{
    /// <summary>
    /// Arena card (B02–B06) before the countdown and the hazard banner under the match clock (GDD 11.2, B.3, B.6).
    /// At most one banner: a new one replaces the current one. Display only; App decides what to show and when.
    /// </summary>
    public sealed class MatchOverlay : MonoBehaviour
    {
        private RectTransform card;
        private Text cardTitle, cardLine, banner, skipHint;
        private float cardUntil, bannerUntil;
        private Text result;
        private Text actionText, spectating;
        private Button resultButton;
        private Action resultAction;
        private float resultReadyAt;
        private const float ResultReadSeconds = 3f; // GDD 11.3
        private RectTransform resultPage, hud;
        private readonly List<Image> hearts = new();
        private int shownLives = -1, shownMax = -1;
        private bool winnerLayout;
        private static readonly Color Greyed = new(0.72f, 0.72f, 0.75f);
        private Transform canvasRoot;
        public string ResultText => result != null && result.gameObject.activeSelf ? result.text : "";

        public bool CardVisible => card.gameObject.activeSelf;
        /// <summary>Sprite names of the hearts, left to right (tests read the HUD through this).</summary>
        public IEnumerable<string> HeartSprites => hearts.Select(h => h.sprite != null ? h.sprite.name : "");
        public string BannerText => banner.gameObject.activeSelf ? banner.text : "";

        public void Init()
        {
            var canvas = UiFactory.Canvas("Match Overlay", 15).transform;
            canvas.SetParent(transform, false);
            canvasRoot = canvas;
            card = UiFactory.Page(canvas, "Arena Card");
            card.sizeDelta = new Vector2(900, 300);
            cardTitle = UiFactory.Label(card, "", 64);
            cardLine = UiFactory.Label(card, "", 32);

            banner = UiFactory.Label(canvas, "", 36);
            var rect = (RectTransform)banner.transform;
            // Under the clock at the top centre.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -110f);
            rect.sizeDelta = new Vector2(1000, 60);
            banner.color = new Color(1f, 0.718f, 0.012f); // amber #FFB703 (GDD 12.5)
            card.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            result = UiFactory.Label(canvas, "", 32);
            var resultRect = (RectTransform)result.transform;
            resultRect.anchorMin = resultRect.anchorMax = new Vector2(0.5f, 0.5f);
            resultRect.pivot = new Vector2(0.5f, 0.5f);
            resultRect.sizeDelta = new Vector2(1000, 600);
            result.raycastTarget = false;
            result.enabled = false; // the kit rows below are what the player sees; the text stays as the accessible summary
            result.gameObject.SetActive(false);

            resultButton = UiFactory.Button(canvas, "", () => resultAction?.Invoke());
            actionText = resultButton.GetComponentInChildren<Text>();
            var actionRect = (RectTransform)resultButton.transform;
            actionRect.anchorMin = actionRect.anchorMax = new Vector2(0.5f, 0.5f);
            actionRect.anchorMin = actionRect.anchorMax = new Vector2(0.5f, 0f);
            actionRect.anchoredPosition = new Vector2(0f, 70f);
            actionRect.sizeDelta = new Vector2(340f, 88f);
            resultButton.gameObject.SetActive(false);

            spectating = UiFactory.Label(canvas, "SPECTATING - < > switch camera", 26);
            var spectatorRect = (RectTransform)spectating.transform;
            spectatorRect.anchorMin = spectatorRect.anchorMax = new Vector2(0.5f, 0f);
            spectatorRect.anchoredPosition = new Vector2(0f, 78f);
            spectatorRect.sizeDelta = new Vector2(700f, 45f);
            spectating.raycastTarget = false;
            spectating.gameObject.SetActive(false);

            skipHint = UiFactory.Outlined(UiFactory.Label(canvas, "Click to skip", 26));
            skipHint.name = "Skip Hint";
            var hintRect = skipHint.rectTransform;
            hintRect.anchorMin = hintRect.anchorMax = new Vector2(0.5f, 0f);
            hintRect.anchoredPosition = new Vector2(0f, 40f);
            hintRect.sizeDelta = new Vector2(400f, 45f);
            skipHint.raycastTarget = false;
            skipHint.gameObject.SetActive(false);
        }

        public void ShowSkipHint(bool visible) => skipHint.gameObject.SetActive(visible);

        public void ShowCard(string title, string line, float seconds)
        {
            cardTitle.text = title;
            cardLine.text = line;
            card.gameObject.SetActive(true);
            cardUntil = Time.unscaledTime + seconds;
        }
        public void HideCard() => card.gameObject.SetActive(false);

        public void ShowBanner(string text, float seconds)
        {
            banner.text = text;
            banner.gameObject.SetActive(true);
            bannerUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Hearts top-left (kit "5 - HUD"): full for lives left, grey for lives lost. Display only: host-confirmed values.</summary>
        public void ShowHud(int lives, int maxLives)
        {
            if (hud == null)
            {
                hud = UiFactory.Layer(canvasRoot, "Hud");
                hud.SetAsFirstSibling();
            }
            if (resultPage != null && resultPage.gameObject.activeSelf) return;
            hud.gameObject.SetActive(true);
            if (lives == shownLives && maxLives == shownMax) return;
            shownLives = lives; shownMax = maxLives;
            while (hearts.Count < maxLives)
                hearts.Add(UiFactory.Place(hud, "hud_heart", Vector2.up, new Vector2(40 + 120 * hearts.Count, -36), new Vector2(113, 91)));
            for (var i = 0; i < hearts.Count; i++)
            {
                hearts[i].gameObject.SetActive(i < maxLives);
                hearts[i].sprite = UiFactory.Kit(i < lives ? "hud_heart" : "hud_heart_lost");
            }
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Round result (kit "3 - Giao diện tổng điểm mỗi round"): Round n banner, the ranked column on the right with the
        /// local fighter highlighted, and the local score ribbon. Chỉ trình bày kết quả đã được host xác nhận; không tự xếp lại thứ hạng.
        /// </summary>
        public void ShowResult(IReadOnlyList<MatchStanding> standings, Func<ulong, string> label, Func<ulong, int> fruit = null,
            int round = 0, ulong localId = 0, bool docked = false)
        {
            if (docked) BuildDockedRoundPage(round, standings, label, fruit ?? DefaultFruit, localId);
            else BuildRoundPage(round, standings, label, fruit ?? DefaultFruit, localId);
            var bump = standings.OrderByDescending(s => s.BiggestBump).FirstOrDefault();
            var bumpLine = bump.BiggestBump > 0f
                ? $"\nBIGGEST BUMP: {label(bump.FighterId).ToUpperInvariant()} ({bump.BiggestBump:0} N·s)"
                : "";
            if (bump.BiggestBump > 0f)
            {
                var highlight = UiFactory.Outlined(UiFactory.Label(resultPage, $"BIGGEST BUMP: {label(bump.FighterId).ToUpperInvariant()} ({bump.BiggestBump:0} N·s)", docked ? 22 : 28), 2);
                highlight.name = "Biggest Bump Highlight";
                highlight.color = new Color(1f, 0.84f, 0.2f);
                var hRect = highlight.rectTransform;
                hRect.anchorMin = hRect.anchorMax = hRect.pivot = docked ? Vector2.right : new Vector2(0.5f, 0f);
                hRect.anchoredPosition = docked ? new Vector2(-25f, 10f) : new Vector2(0f, 36f);
                hRect.sizeDelta = new Vector2(docked ? 570f : 900f, 44f);
                highlight.raycastTarget = false;
            }
            ShowResultText("RESULTS\n" + string.Join("\n", standings.Select(s =>
                $"{s.Rank}. {label(s.FighterId)} - {s.Points} pts - {s.Lives} lives")) + bumpLine);
        }

        /// <summary>Session result (kit "4 - Giao diện final"): WINNER frame with the top three on podiums.</summary>
        public void ShowSessionResult(IReadOnlyList<MatchStanding> standings, Func<ulong, string> label, Func<ulong, int> fruit = null)
        {
            var headline = standings.Count(s => s.Rank == 1) == 1
                ? $"CHAMPION - {label(standings[0].FighterId)}"
                : "SESSION FINISHED";
            BuildWinnerPage(headline, standings, label, fruit ?? DefaultFruit);
            ShowResultText(headline + "\n" + string.Join("\n", standings.Select(s => $"{s.Rank}. {label(s.FighterId)} - {s.Points} pts - {s.Lives} lives")));
        }

        public void OfferResultAction(string caption, Action onClick)
        {
            // Kit art exists for "Next" (pill on the round page, round button on the WINNER page); other captions
            // ("Về menu", "Tiếp tục") get the blank kit pill with their own text.
            var art = UiFactory.Kit(winnerLayout && caption == "Next" ? "btn_next_big" : "btn_" + UiFactory.Slug(caption));
            var image = resultButton.GetComponent<Image>();
            if (art != null) { image.sprite = art; image.type = Image.Type.Simple; image.preserveAspect = true; }
            else UiFactory.Slice(image, "btn_blank", 1f);
            actionText.enabled = art == null;
            actionText.text = caption;
            var rect = (RectTransform)resultButton.transform;
            if (winnerLayout)
            {
                // The empty Next slot of the WINNER frame.
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(-12, -290);
                rect.sizeDelta = art != null ? new Vector2(239, 205) : new Vector2(340, 96);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
                rect.anchoredPosition = new Vector2(-100, 75);
                rect.sizeDelta = art != null ? new Vector2(233, 105) : new Vector2(340, 96);
            }
            resultAction = onClick;
            resultButton.gameObject.SetActive(onClick != null && Time.unscaledTime >= resultReadyAt);
        }

        public void ShowSinglePlayerSummary(int levelsCleared, int retries)
        {
            var summary = $"CLEARED {levelsCleared}/5 LEVELS - RETRIES: {retries}";
            result.text += "\n" + summary;
            var text = UiFactory.Outlined(UiFactory.Label(resultPage, summary, 30), 2);
            text.name = "Single Run Summary";
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0);
            rect.anchoredPosition = new Vector2(0, 24);
            rect.sizeDelta = new Vector2(1200, 48);
        }

        public void ShowSpectating(bool visible) => spectating.gameObject.SetActive(visible && !result.gameObject.activeSelf);

        private void ShowResultText(string content)
        {
            card.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            result.text = content;
            spectating.gameObject.SetActive(false);
            if (hud != null) hud.gameObject.SetActive(false);
            result.gameObject.SetActive(true);
            resultReadyAt = Time.unscaledTime + ResultReadSeconds;
            resultAction = null;
            resultButton.gameObject.SetActive(false);
        }

        private static int DefaultFruit(ulong id) => (int)(id % 6);

        private static string Avatar(int fruit) => "avatar_" + Mathf.Abs(fruit) % 6;

        private RectTransform NewResultPage()
        {
            if (resultPage != null) Destroy(resultPage.gameObject);
            resultPage = UiFactory.Layer(canvasRoot, "Results");
            resultButton.transform.SetAsLastSibling();
            return resultPage;
        }

        private void BuildDockedRoundPage(int round, IReadOnlyList<MatchStanding> standings, Func<ulong, string> label,
            Func<ulong, int> fruit, ulong localId)
        {
            winnerLayout = false;
            var page = NewResultPage();
            var panel = UiFactory.Layer(page, "Round standings");
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = new Vector2(-25f, -25f);
            panel.sizeDelta = new Vector2(460f, 62f + standings.Count * 52f);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.06f, 0.09f, 0.15f, 0.86f);
            background.raycastTarget = false;
            AddDockedLabel(panel, round > 0 ? $"Round {round} results" : "Round results", 30,
                new Vector2(18f, -12f), 420f, Color.white);
            var y = -62f;
            foreach (var row in standings)
            {
                var tint = row.FighterId == localId ? new Color(1f, 0.84f, 0.2f) : Color.white;
                var avatar = UiFactory.Place(panel, Avatar(fruit(row.FighterId)), Vector2.up,
                    new Vector2(18f, y), new Vector2(38f, 38f));
                avatar.raycastTarget = false;
                AddDockedLabel(panel, $"{row.Rank}. {label(row.FighterId)}", 22, new Vector2(66f, y), 150f, tint);
                AddDockedLabel(panel, $"{row.Points} pts · {row.Lives} lives", 21, new Vector2(220f, y), 222f, tint);
                y -= 52f;
            }
        }

        private static void AddDockedLabel(RectTransform panel, string caption, int size, Vector2 position,
            float width, Color color)
        {
            var label = UiFactory.Label(panel, caption, size);
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, 38f);
        }

        private void BuildRoundPage(int round, IReadOnlyList<MatchStanding> standings, Func<ulong, string> label,
            Func<ulong, int> fruit, ulong localId)
        {
            winnerLayout = false;
            var page = NewResultPage();
            if (round is >= 1 and <= 5) UiFactory.Place(page, $"banner_round_{round}", Vector2.up, new Vector2(40, -30));
            else
            {
                var title = UiFactory.Outlined(UiFactory.Label(page, "RESULTS", 64), 3);
                var rect = title.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                rect.anchoredPosition = new Vector2(40, -30);
                rect.sizeDelta = new Vector2(600, 110);
            }
            var y = -40f;
            foreach (var s in standings.Take(6))
            {
                var mine = s.FighterId == localId;
                var tint = mine ? Color.white : Greyed;
                var row = UiFactory.Place(page, "row_score", Vector2.one, new Vector2(0, y), new Vector2(s.Rank <= 3 ? 560 : 470, 120));
                row.name = $"Row {s.Rank}" + (mine ? " (you)" : "");
                row.preserveAspect = false;
                UiFactory.Slice(row, "row_score", 1f);
                row.color = tint;
                var x = 18f;
                if (s.Rank <= 3)
                {
                    // The medal hangs over the row's left end, as in the mockup.
                    var medal = UiFactory.Place(row.transform, "medal_" + s.Rank, new Vector2(0, 0.5f), new Vector2(-46, 0), new Vector2(110, 140));
                    medal.color = tint;
                    x = 76f;
                }
                else
                {
                    var place = UiFactory.Label(row.transform, $"{s.Rank}", 44);
                    place.color = mine ? UiFactory.Ink : Color.gray;
                    var placeRect = place.rectTransform;
                    placeRect.anchorMin = placeRect.anchorMax = placeRect.pivot = new Vector2(0, 0.5f);
                    placeRect.anchoredPosition = new Vector2(x, 0);
                    placeRect.sizeDelta = new Vector2(50, 90);
                    x += 50f;
                }
                UiFactory.Place(row.transform, Avatar(fruit(s.FighterId)), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(92, 92)).color = tint;
                var text = UiFactory.Label(row.transform, $"{label(s.FighterId).ToUpperInvariant()}\n{s.Points} pts - {s.Lives} lives", 28);
                text.alignment = TextAnchor.MiddleLeft;
                text.color = mine ? UiFactory.Ink : new Color(0.3f, 0.3f, 0.35f);
                var textRect = text.rectTransform;
                textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0, 0.5f);
                textRect.anchoredPosition = new Vector2(x + 108, 0);
                textRect.sizeDelta = new Vector2(row.rectTransform.sizeDelta.x - (x + 108) - 16, 100);
                y -= 136f;
            }
            BuildPodiums(page, standings, label, fruit, compact: true);
            var own = standings.FirstOrDefault(s => s.FighterId == localId);
            if (standings.Any(s => s.FighterId == localId))
            {
                var ribbon = UiFactory.Place(page, "ribbon_score", Vector2.zero, new Vector2(0, 90));
                var score = UiFactory.Outlined(UiFactory.Label(ribbon.transform, $"SCORE: {own.Points}", 84), 4);
                score.color = Color.white;
                var scoreRect = score.rectTransform;
                scoreRect.anchorMin = Vector2.zero;
                scoreRect.anchorMax = Vector2.one;
                scoreRect.offsetMin = new Vector2(60, 40);
                scoreRect.offsetMax = new Vector2(-120, -60);
            }
        }

        private void BuildWinnerPage(string headline, IReadOnlyList<MatchStanding> standings, Func<ulong, string> label, Func<ulong, int> fruit)
        {
            winnerLayout = true;
            var page = NewResultPage();
            UiFactory.FullScreen(page, "frame_winner");
            var line = UiFactory.Outlined(UiFactory.Label(page, headline, 34), 2);
            var lineRect = line.rectTransform;
            lineRect.anchorMin = lineRect.anchorMax = lineRect.pivot = new Vector2(0.5f, 1f);
            lineRect.anchoredPosition = new Vector2(0, -190);
            lineRect.sizeDelta = new Vector2(1200, 60);
            BuildPodiums(page, standings, label, fruit, compact: false);
            var rest = standings.Where(s => s.Rank > 3).ToArray();
            for (var i = 0; i < rest.Length; i++)
            {
                var row = rest[i];
                var lower = UiFactory.Outlined(UiFactory.Label(page, $"{row.Rank}. {label(row.FighterId).ToUpperInvariant()}\n{row.Points} pts - {row.Lives} lives", 28), 2);
                lower.name = $"Standing {row.FighterId}";
                lower.rectTransform.anchorMin = lower.rectTransform.anchorMax = lower.rectTransform.pivot = new Vector2(0.5f, 0);
                lower.rectTransform.anchoredPosition = new Vector2((i - (rest.Length - 1) * 0.5f) * 460, 85);
                lower.rectTransform.sizeDelta = new Vector2(440, 80);
            }
        }

        private static void BuildPodiums(Transform page, IReadOnlyList<MatchStanding> standings,
            Func<ulong, string> label, Func<ulong, int> fruit, bool compact)
        {
            // 2nd trái, 1st giữa, 3rd phải; hạng đồng hạng vẫn giữ nguyên giá trị host gửi.
            var slots = compact ? new[] { (x: 560f, y: 210f), (x: 220f, y: 140f), (x: 900f, y: 140f) }
                : new[] { (x: 3f, y: 150f), (x: -482f, y: 115f), (x: 482f, y: 125f) };
            var podium = standings.Where(s => s.Rank <= 3).OrderBy(s => s.Rank).Take(3).ToList();
            for (var i = 0; i < podium.Count; i++)
            {
                var s = podium[i];
                var (x, y) = slots[i];
                var centre = new Vector2(compact ? 0 : 0.5f, 0.5f);
                var avatarSize = compact ? 150 : 210;
                var avatar = UiFactory.Place(page, Avatar(fruit(s.FighterId)), centre, new Vector2(x, y), new Vector2(avatarSize, avatarSize));
                avatar.name = $"Podium {s.Rank}";
                avatar.rectTransform.pivot = Vector2.one * 0.5f;
                var medal = UiFactory.Place(page, "medal_" + s.Rank, centre, new Vector2(x - (compact ? 100 : 160), y - 110), new Vector2(90, 117));
                medal.rectTransform.pivot = Vector2.one * 0.5f;
                var plate = UiFactory.Place(page, "plate", centre, new Vector2(x, y - (compact ? 200 : 260)), new Vector2(340, 128));
                plate.rectTransform.pivot = Vector2.one * 0.5f;
                plate.preserveAspect = false;
                UiFactory.Slice(plate, "plate", 1f);
                var text = UiFactory.Label(plate.transform, $"{s.Rank}. {label(s.FighterId).ToUpperInvariant()}\n{s.Points} pts - {s.Lives} lives", 28);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = new Vector2(20, 12);
                text.rectTransform.offsetMax = new Vector2(-20, -12);
            }
        }

        private void Update()
        {
            if (card.gameObject.activeSelf && Time.unscaledTime >= cardUntil) card.gameObject.SetActive(false);
            if (banner.gameObject.activeSelf && Time.unscaledTime >= bannerUntil) banner.gameObject.SetActive(false);
            var actionReady = resultAction != null && Time.unscaledTime >= resultReadyAt;
            if (resultButton.gameObject.activeSelf != actionReady) resultButton.gameObject.SetActive(actionReady);
        }
    }
}
