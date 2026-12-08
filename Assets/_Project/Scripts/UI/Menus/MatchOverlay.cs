using UnityEngine;
using UnityEngine.EventSystems;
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
        private static readonly Color LitOutline = new(0.06f, 0.55f, 0.56f), GreyOutline = new(0.33f, 0.33f, 0.34f);
        private Material grey;
        private Button home;
        private GameObject portraitStage;
        private RenderTexture portrait;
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
                hearts.Add(UiFactory.Place(hud, "hud_heart", Vector2.up, new Vector2(180 + 120 * hearts.Count, -54), new Vector2(113, 91)));
            for (var i = 0; i < hearts.Count; i++)
            {
                hearts[i].gameObject.SetActive(i < maxLives);
                hearts[i].sprite = UiFactory.Kit(i < lives ? "hud_heart" : "hud_heart_lost");
            }
        }

        /// <summary>
        /// Match-long Home button, top-left, above every page of this overlay (WINNER included). App decides what it does.
        /// </summary>
        public void AttachHome(Action onClick)
        {
            home = UiFactory.HomeButton(canvasRoot, () =>
            {
                // A clicked button stays selected, and Space (jump) would then press it again.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });
            // The mouse is locked to the camera during live play, so say how to free it.
            var hint = UiFactory.Outlined(UiFactory.Label(home.transform, "Hold Alt", 24));
            hint.name = "Home Hint";
            var rect = hint.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(160f, 40f);
            hint.raycastTarget = false;
        }

        /// <summary>
        /// Round result (SB-92 design): lobby backdrop, ROUND n banner, the ranked column on the right with only the local
        /// row in colour, the local fighter's model on the podium and its score ribbon.
        /// Chỉ trình bày kết quả đã được host xác nhận; không tự xếp lại thứ hạng.
        /// </summary>
        public void ShowResult(IReadOnlyList<MatchStanding> standings, Func<ulong, string> label, Func<ulong, int> fruit = null,
            int round = 0, ulong localId = 0, GameObject localModel = null)
        {
            BuildRoundPage(round, standings, label, fruit ?? DefaultFruit, localId, localModel);
            ShowResultText("RESULTS\n" + string.Join("\n", standings.Select(s =>
                $"{s.Rank}. {label(s.FighterId)} - {s.Points} pts - {s.Lives} lives")));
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
            // On the round page the design's NEXT pill also stands for "Continue".
            var art = UiFactory.Kit(winnerLayout && caption == "Next" ? "btn_next_big"
                : "btn_" + UiFactory.Slug(!winnerLayout && caption == "Continue" ? "Next" : caption));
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
            // Result pages free the cursor, so the Alt hint is only for live play.
            if (home != null) home.transform.Find("Home Hint").gameObject.SetActive(false);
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
            ClearPortrait();
            resultPage = UiFactory.Layer(canvasRoot, "Results");
            resultButton.transform.SetAsLastSibling();
            if (home != null) home.transform.SetAsLastSibling();
            return resultPage;
        }

        private void BuildRoundPage(int round, IReadOnlyList<MatchStanding> standings, Func<ulong, string> label,
            Func<ulong, int> fruit, ulong localId, GameObject localModel)
        {
            winnerLayout = false;
            var page = NewResultPage();
            var background = UiFactory.FullScreen(page, "score_bg");
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>(); // crop, never stretch
            fitter.aspectRatio = 16f / 9f;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            UiFactory.Place(page, "score_podium", new Vector2(0.5f, 0f), new Vector2(4f, 0f), new Vector2(910f, 394f));
            if (localModel != null) BuildPortrait(page, localModel);
            if (round is >= 1 and <= 5) UiFactory.Place(page, $"banner_round_{round}", Vector2.up, new Vector2(203, -28));
            else
            {
                var title = UiFactory.Outlined(UiFactory.Label(page, "RESULTS", 64), 3);
                var rect = title.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                rect.anchoredPosition = new Vector2(203, -40);
                rect.sizeDelta = new Vector2(600, 110);
            }

            if (grey == null) grey = new Material(Resources.Load<Shader>("UI/UiGrayscale"));
            var y = -48f;
            foreach (var s in standings.Take(6))
            {
                var mine = s.FighterId == localId;
                var material = mine ? null : grey;
                var medalRank = s.Rank is >= 1 and <= 3 ? s.Rank : 0;
                // Positions measured on the 1920x1080 design: the top three rows reach further left.
                var (width, avatarX, medalX, medalSize) = medalRank switch
                {
                    1 => (500f, 48f, -25f, new Vector2(117, 158)),
                    2 => (442f, 59f, -23f, new Vector2(124, 130)),
                    3 => (380f, 62f, -10f, new Vector2(111, 118)),
                    _ => (340f, 38f, 0f, Vector2.zero),
                };
                var row = UiFactory.Place(page, "row_score", Vector2.one, new Vector2(0, y), new Vector2(width, 111));
                row.name = $"Row {s.Rank}" + (mine ? " (you)" : "");
                row.preserveAspect = false;
                UiFactory.Slice(row, "row_score", 1f);
                row.material = material;
                if (medalRank > 0)
                {
                    var medal = UiFactory.Place(row.transform, "medal_" + medalRank, new Vector2(0, 0.5f), new Vector2(medalX, 6), medalSize);
                    medal.rectTransform.pivot = Vector2.one * 0.5f;
                    medal.material = material;
                }
                UiFactory.Place(row.transform, "score_avatar_" + Mathf.Abs(fruit(s.FighterId)) % 6, new Vector2(0, 0.5f),
                    new Vector2(avatarX, 0), new Vector2(82, 82)).material = material;
                var textX = avatarX + 100f;
                var outline = mine ? LitOutline : GreyOutline;
                RowText(row.transform, label(s.FighterId).ToUpperInvariant(), 28, textX, 22f, width - textX - 4f, outline);
                RowText(row.transform, $"SCORE: {s.Points}", 40, textX, -17f, width - textX - 4f, outline);
                y -= 136f;
            }

            if (!standings.Any(s => s.FighterId == localId)) return;
            var own = standings.First(s => s.FighterId == localId);
            var ribbon = UiFactory.Place(page, "ribbon_score", Vector2.zero, new Vector2(-12, 72));
            var score = UiFactory.Outlined(UiFactory.Label(ribbon.transform, $"SCORE: {own.Points}", 96), 5);
            score.GetComponent<Outline>().effectColor = LitOutline;
            var scoreRect = score.rectTransform;
            scoreRect.anchorMin = Vector2.zero;
            scoreRect.anchorMax = Vector2.one;
            scoreRect.offsetMin = new Vector2(60, 40);
            scoreRect.offsetMax = new Vector2(-60, -40);
        }

        private static void RowText(Transform row, string caption, int size, float x, float y, float width, Color outline)
        {
            var text = UiFactory.Outlined(UiFactory.Label(row, caption, size), 3);
            text.GetComponent<Outline>().effectColor = outline;
            text.alignment = TextAnchor.MiddleLeft;
            text.resizeTextForBestFit = true; // long names shrink instead of wrapping
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = 14;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, size * 1.4f);
        }

        // The overlay canvas cannot show meshes: a private camera renders a copy of the model, high above the arena.
        private void BuildPortrait(Transform page, GameObject model)
        {
            portraitStage = new GameObject("Result Portrait");
            portraitStage.transform.SetParent(transform, false);
            portraitStage.transform.position = Vector3.up * 500f;
            var copy = Instantiate(model, portraitStage.transform.position, model.transform.rotation, portraitStage.transform);
            copy.transform.localScale = model.transform.lossyScale;
            var renderers = copy.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);

            var view = new GameObject("Portrait Camera").AddComponent<Camera>();
            view.transform.SetParent(portraitStage.transform, false);
            view.orthographic = true;
            view.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * 1.15f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
            view.allowHDR = false; // the HDR buffer has no alpha
            var distance = view.orthographicSize * 4f;
            view.nearClipPlane = 0.01f;
            view.farClipPlane = distance * 2f;
            // Feet at the bottom of the picture, seen from the front (+Z), a little to the side and above.
            var target = bounds.center + Vector3.up * (view.orthographicSize * 0.92f - bounds.extents.y);
            view.transform.position = target + Quaternion.Euler(-10f, 20f, 0f) * Vector3.forward * distance;
            view.transform.LookAt(target);
            portrait = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32);
            view.targetTexture = portrait;

            var picture = new GameObject("Player Model", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.transform.SetParent(page, false);
            picture.texture = portrait;
            picture.raycastTarget = false;
            var rect = picture.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(4f, 260f);
            rect.sizeDelta = new Vector2(600f, 600f);
        }

        private void ClearPortrait()
        {
            if (portraitStage != null) Destroy(portraitStage);
            if (portrait != null) { portrait.Release(); Destroy(portrait); }
            portraitStage = null;
            portrait = null;
        }

        private void OnDestroy()
        {
            ClearPortrait();
            if (grey != null) Destroy(grey);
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
