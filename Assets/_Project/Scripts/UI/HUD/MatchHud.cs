using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;
using SquishyBump.UI.Menus;
using UnityEngine;
using UnityEngine.UI;

namespace SquishyBump.UI
{
    /// <summary>HUD chỉ nhận trạng thái đã xác nhận từ App; không sửa gameplay (GDD 11.2, v1.5).</summary>
    public sealed class MatchHud : MonoBehaviour
    {
        private Canvas canvas;
        private Text clock, ringCaption, remaining, fruit, classBadge, dash, boardRanks, boardValues;
        private Image badgeBackground, avatar, board;
        private string boardKey;
        private RectTransform scoreboard;
        private Text scoreboardTitle, scoreboardRows;
        private Image dashRing;
        private Sprite ringSprite;
        private Texture2D ringTexture;
        private BalanceProfile balance;
        private int level;
        // Corner board layout in reference pixels; the panel itself follows the text.
        private const float BoardPadX = 18f, BoardPadY = 12f, BoardGap = 24f;

        public string ClockText => clock.text;
        public Color ClockColor => clock.color;
        public string RemainingText => remaining.text;
        public string FruitText => fruit.text;
        public string ClassText => classBadge.text;
        public string DashText => dash.text;
        public float DashFill => dashRing.fillAmount;
        /// <summary>Corner board as shown, one "rank name value" line per fighter.</summary>
        public string BoardText { get; private set; } = "";
        public bool ScoreboardVisible => canvas.enabled && scoreboard != null && scoreboard.gameObject.activeSelf;

        public void SetVisible(bool visible) => canvas.enabled = visible;
        public void ShowScoreboard(bool held)
        {
            if (scoreboard != null) scoreboard.gameObject.SetActive(held);
        }

        /// <summary>Hiển thị hạng/điểm/mạng đã được host xác nhận; client không tự xếp lại.</summary>
        public void SetStandings(IReadOnlyList<MatchStanding> rows, System.Func<ulong, string> label,
            System.Func<ulong, Color> color, MatchRule rule, int currentLevel, int finalLevel, ulong? localId = null)
        {
            if (scoreboard == null)
            {
                var panel = UiFactory.Place(canvas.transform, "panel_box", Vector2.one * 0.5f, Vector2.zero, new Vector2(1100, 620));
                UiFactory.Slice(panel, "panel_box");
                panel.name = "Scoreboard";
                scoreboard = panel.rectTransform;
                scoreboardTitle = UiFactory.Label(scoreboard, "", 42);
                scoreboardTitle.rectTransform.anchorMin = scoreboardTitle.rectTransform.anchorMax = new Vector2(0.5f, 1);
                scoreboardTitle.rectTransform.anchoredPosition = new Vector2(0, -65);
                scoreboardTitle.rectTransform.sizeDelta = new Vector2(1000, 80);
                scoreboardRows = UiFactory.Label(scoreboard, "", 34);
                scoreboardRows.alignment = TextAnchor.UpperLeft;
                scoreboardRows.lineSpacing = 1.5f;
                scoreboardRows.rectTransform.anchorMin = Vector2.zero;
                scoreboardRows.rectTransform.anchorMax = Vector2.one;
                scoreboardRows.rectTransform.offsetMin = new Vector2(60, 40);
                scoreboardRows.rectTransform.offsetMax = new Vector2(-60, -130);
                scoreboard.gameObject.SetActive(false);
            }
            scoreboardTitle.text = $"SCOREBOARD - L{currentLevel}/{finalLevel} - {rule}";
            string Value(MatchStanding row) => rule == MatchRule.Rank ? $"{row.Points} pts - {row.Lives} lives" : row.Lives > 0 ? "ALIVE" : "OUT";
            BoardText = string.Join("\n", rows.Select(row => $"{row.Rank} {label(row.FighterId)} - {Value(row)}"));
            scoreboardRows.text = string.Join("\n", rows.Select(row =>
                $"{row.Rank}. {label(row.FighterId).ToUpperInvariant()} - {Value(row)}{(rule == MatchRule.Rank && row.Lives == 0 ? " - OUT" : "")}"));
            boardRanks.text = string.Join("\n", rows.Select(row => $"{row.Rank} <color=#{ColorUtility.ToHtmlStringRGB(color(row.FighterId))}>{label(row.FighterId).ToUpperInvariant()}</color>{(row.FighterId == localId ? " (YOU)" : "")}"));
            boardValues.text = string.Join("\n", rows.Select(row => rule == MatchRule.Rank ? $"{row.Points}p {row.Lives}L" : row.Lives > 0 ? "" : "OUT"));
            board.gameObject.SetActive(rows.Count > 0);
            FitBoard();
        }

        private void LateUpdate()
        {
            // Text width follows the canvas scale, which settles after the first frame or a window resize.
            if (board != null && board.gameObject.activeSelf) FitBoard();
        }

        private void FitBoard()
        {
            var values = boardValues.text.Trim().Length > 0 ? BoardGap + boardValues.preferredWidth : 0f;
            board.rectTransform.sizeDelta = new Vector2(
                Mathf.Ceil(boardRanks.preferredWidth + values) + 2 * BoardPadX,
                Mathf.Ceil(boardRanks.preferredHeight) + 2 * BoardPadY);
        }

        private Text BoardColumn(string name, TextAnchor alignment)
        {
            var text = InArt(board, name, Vector2.zero, Vector2.one, 22);
            text.rectTransform.offsetMin = new Vector2(BoardPadX, BoardPadY);
            text.rectTransform.offsetMax = new Vector2(-BoardPadX, -BoardPadY);
            text.alignment = alignment;
            text.color = Color.white;
            // Never wrap or cut a row: the board is sized from these texts.
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public void Init(BalanceProfile profile, int levelNumber)
        {
            balance = profile;
            level = levelNumber;
            canvas = UiFactory.Canvas("Match HUD", 10);
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            // HUD không có điều khiển, không chặn menu/pause.
            Destroy(canvas.GetComponent<GraphicRaycaster>());
            // Layout of the kit mockup "5 - HUD": clock pill top centre, ranking board top right, weight frame bottom left.
            // The hearts are drawn by MatchOverlay.ShowHud (top left).
            var timer = UiFactory.Place(canvas.transform, "hud_timer", new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(325, 117));
            clock = InArt(timer, "Clock", new Vector2(0.34f, 0.08f), new Vector2(0.95f, 0.92f), 52);
            ringCaption = Label("Ring Caption", new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(320, 40), 26);
            ringCaption.text = level == 1 ? "Ring" : "";
            remaining = Label("Remaining", new Vector2(0.5f, 1), new Vector2(0, level == 1 ? -180 : -144), new Vector2(360, 44), 28);
            board = UiFactory.Place(canvas.transform, "hud_board", Vector2.one, new Vector2(-30, -30), new Vector2(383, 236));
            board.preserveAspect = false;
            UiFactory.Slice(board, "hud_board", 1f);
            boardRanks = BoardColumn("Board", TextAnchor.UpperLeft);
            boardValues = BoardColumn("Board Values", TextAnchor.UpperRight);
            board.gameObject.SetActive(false);
            badgeBackground = UiFactory.Place(canvas.transform, "hud_weight", Vector2.zero, new Vector2(24, 24), new Vector2(280, 140));
            avatar = UiFactory.Place(badgeBackground.transform, "avatar_0", new Vector2(0, 0.5f), new Vector2(14, 8), new Vector2(100, 100));
            classBadge = InArt(badgeBackground, "Class Badge", new Vector2(0.44f, 0.1f), new Vector2(0.97f, 0.95f), 30);
            classBadge.color = UiFactory.Ink;
            classBadge.GetComponent<Outline>().effectColor = Color.white;
            fruit = Label("Fruit", Vector2.zero, new Vector2(24, 170), new Vector2(400, 50), 30);
            SetFruit(null);
            dash = Label("Dash", Vector2.zero, new Vector2(104, 226), new Vector2(360, 65), 30);
            var ring = new GameObject("Dash Ring", typeof(RectTransform), typeof(Image));
            ring.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)ring.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(24, 226);
            rect.sizeDelta = new Vector2(64, 64);
            dashRing = ring.GetComponent<Image>();
            dashRing.raycastTarget = false;
            ringTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color[64 * 64];
            for (var y = 0; y < 64; y++)
                for (var x = 0; x < 64; x++)
                {
                    var radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    pixels[y * 64 + x] = radius >= 23 && radius <= 31 ? Color.white : Color.clear;
                }
            ringTexture.SetPixels(pixels);
            ringTexture.Apply();
            ringSprite = Sprite.Create(ringTexture, new Rect(0, 0, 64, 64), Vector2.one * 0.5f);
            dashRing.sprite = ringSprite;
            dashRing.type = Image.Type.Filled;
            dashRing.fillMethod = Image.FillMethod.Radial360;
            SetClock(0);
            SetDash(0);
        }

        private Text Label(string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
        {
            var text = UiFactory.Label(canvas.transform, "", fontSize);
            text.name = name;
            text.color = Color.white;
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleCenter;
            var rect = (RectTransform)text.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2, -2);
            return text;
        }

        /// <summary>Text laid over kit art, stretched between two anchors of it.</summary>
        private Text InArt(Image art, string name, Vector2 min, Vector2 max, int fontSize)
        {
            var text = UiFactory.Label(art.transform, "", fontSize);
            text.name = name;
            text.raycastTarget = false;
            // Vertical anchors stay 0..1 (the HUD keeps its labels on edges); the y insets become offsets.
            var rect = text.rectTransform;
            var height = ((RectTransform)art.transform).sizeDelta.y;
            rect.anchorMin = new Vector2(min.x, 0);
            rect.anchorMax = new Vector2(max.x, 1);
            rect.offsetMin = new Vector2(0, min.y * height);
            rect.offsetMax = new Vector2(0, (max.y - 1) * height);
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = UiFactory.Ink;
            outline.effectDistance = new Vector2(2, -2);
            return text;
        }

        /// <summary>Ranking board (top right), sorted by value, highest first; ties keep the caller's order.</summary>
        public void SetBoard(IReadOnlyList<(string Name, int Value, Color Color)> rows)
        {
            var sorted = rows.Select((r, i) => (r, i)).OrderByDescending(p => p.r.Value).ThenBy(p => p.i).Select(p => p.r).ToList();
            var key = string.Join("|", sorted.Select(r => $"{r.Name}:{r.Value}"));
            if (key == boardKey) return;
            boardKey = key;
            board.gameObject.SetActive(sorted.Count > 0);
            boardRanks.text = string.Join("\n", sorted.Select((r, i) =>
                $"{i + 1}  <color=#{ColorUtility.ToHtmlStringRGB(r.Color)}>{r.Name.ToUpperInvariant()}</color>"));
            boardValues.text = string.Join("\n", sorted.Select(r => r.Value.ToString()));
            BoardText = string.Join("\n", sorted.Select((r, i) => $"{i + 1} {r.Name} {r.Value}"));
            FitBoard();
        }

        public void SetClock(float elapsedSeconds)
        {
            var until = balance.TimeLimitSeconds;
            var ringPending = level == 1;
            if (ringPending)
            {
                until = 0;
                foreach (var drop in balance.RingDropSeconds)
                    if (drop > elapsedSeconds) { until = drop; break; }
            }
            var seconds = Mathf.Max(0, until - elapsedSeconds);
            var whole = Mathf.CeilToInt(seconds);
            clock.text = $"{whole / 60:00}:{whole % 60:00}";
            if (seconds <= 10)
            {
                clock.color = Color.red;
            }
            else if (level >= 2 && elapsedSeconds >= balance.OverdriveStartSeconds)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                clock.color = Color.Lerp(new Color(1f, 0.718f, 0.012f), new Color(1f, 0.9f, 0.45f), pulse);
            }
            else
            {
                clock.color = UiFactory.Teal;
            }
        }

        public void SetRemaining(int alive, int total) => remaining.text = $"Fruit {alive}/{total}";

        /// <summary>Weight frame (bottom left): the fruit's avatar, class and mass. <paramref name="fruitIndex"/> picks the avatar.</summary>
        public void SetFruit(FruitDefinition definition, int fruitIndex = 0)
        {
            fruit.text = definition == null ? "" : definition.DisplayName;
            classBadge.text = definition == null ? "" : $"{definition.Class.name}\n{definition.Class.Mass:0.#} kg";
            badgeBackground.gameObject.SetActive(definition != null);
            avatar.sprite = UiFactory.Kit("avatar_" + Mathf.Abs(fruitIndex) % 6);
            if (definition != null) fruit.color = definition.Color;
        }

        public void SetDash(float seconds, float charge = -1f, float? cooldownSeconds = null,
            int charges = 0, int capacity = 1, bool available = true)
        {
            // A class without a dash (Heavy, D129) shows no dash bar.
            dash.gameObject.SetActive(available);
            dashRing.gameObject.SetActive(available);
            if (!available) return;
            if (charge >= 0f)
            {
                dash.text = charge >= 1f ? "Dash FULL - release" : $"Dash {charge:P0}";
                dashRing.fillAmount = charge;
                dashRing.color = Color.yellow;
                return;
            }
            var cooldown = cooldownSeconds ?? balance.DashCooldownSeconds;
            seconds = Mathf.Clamp(seconds, 0f, cooldown);
            dash.text = seconds > 0f ? $"Dash {seconds:0.0} s" : "Dash READY";
            if (capacity > 1)
                dash.text = seconds > 0f ? $"Dash {charges}/{capacity}  {seconds:0.0} s" : $"Dash {charges}/{capacity}";
            dashRing.fillAmount = cooldown > 0f ? 1f - seconds / cooldown : 1f;
            dashRing.color = seconds > 0f && charges == 0 ? Color.white : Color.green;
        }

        private void OnDestroy()
        {
            if (ringSprite != null) Destroy(ringSprite);
            if (ringTexture != null) Destroy(ringTexture);
        }
    }
}
