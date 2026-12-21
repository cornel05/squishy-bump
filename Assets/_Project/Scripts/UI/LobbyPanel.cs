using System;
using System.Linq;
using System.Collections.Generic;
using SquishyBump.Core;
using SquishyBump.UI.Menus;
using UnityEngine;
using UnityEngine.UI;

namespace SquishyBump.UI
{
    /// <summary>World stat boards + screen-space controls/room UI; never mutates LobbyState or simulates fighters.</summary>
    public sealed class LobbyPanel : MonoBehaviour
    {
        private sealed class StandView
        {
            public Text Label;
            public string Fruit;
            public string Class;
            public Transform CardRoot;
            public Canvas CardCanvas;
            public Image CardHighlight;
            public Text[] CardValues;
        }

        private RectTransform actions, roomInfoPanel;
        private Text roomInfo, summary, controlsHint, readyLabel;
        private LobbyConsole console;
        private Button ready;
        private bool localReady, single, consoleClosed;
        private int highlightedStand = -1;
        private string[] animalNames = Array.Empty<string>();
        private readonly Dictionary<int, StandView> stands = new();
        public string BoardText => roomInfo != null ? roomInfo.text : "";
        public int HighlightedStand => highlightedStand;
        public event Action<bool> ReadyRequested;
        /// <summary>Host desk: null = keep the room's current value (the panel's snapshot can be a tick old).</summary>
        public event Action<MatchRule?, int?> ConfigureRequested;
        /// <summary>Host desk: capacity (2–6) and public/private; null = unchanged.</summary>
        public event Action<int?, bool?> RoomRequested;
        public event Action<string> PasswordRequested;
        public LobbyConsole Console => console;
        /// <summary>True while the host desk popup is up (the mouse must be free then).</summary>
        public bool ConsoleOpen => console != null && console.IsOpen;
        /// <summary>Hides the popup until the player leaves the desk and comes back.</summary>
        public void CloseConsole() { consoleClosed = true; console.SetOpen(false); }
        public event Action LeaveRequested, StartSingleRequested, LookRequested;
        public void Init(bool isSingle, IReadOnlyList<string> mapNames)
        {
            single = isSingle;
            var canvas = UiFactory.Canvas("Lobby actions", 15).transform; canvas.SetParent(transform, false);

            var infoGo = new GameObject("Room info", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            infoGo.transform.SetParent(canvas, false);
            roomInfoPanel = (RectTransform)infoGo.transform;
            roomInfoPanel.anchorMin = roomInfoPanel.anchorMax = roomInfoPanel.pivot = new Vector2(0f, 1f);
            roomInfoPanel.anchoredPosition = new Vector2(20f, -20f);
            roomInfoPanel.sizeDelta = new Vector2(520f, 120f);
            UiFactory.Slice(infoGo.GetComponent<Image>(), "panel_box", 4f);
            var infoLayout = infoGo.GetComponent<VerticalLayoutGroup>();
            infoLayout.padding = new RectOffset(30, 30, 24, 24);
            infoLayout.spacing = 6;
            infoLayout.childAlignment = TextAnchor.UpperLeft;
            infoLayout.childControlWidth = infoLayout.childControlHeight = true;
            infoLayout.childForceExpandWidth = true;
            infoLayout.childForceExpandHeight = false;
            var infoFitter = infoGo.GetComponent<ContentSizeFitter>();
            infoFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            infoFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            roomInfo = UiFactory.Label(roomInfoPanel, "Syncing lobby...", 22);
            roomInfo.alignment = TextAnchor.UpperLeft;
            roomInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            roomInfo.verticalOverflow = VerticalWrapMode.Overflow;
            roomInfo.raycastTarget = false;
            roomInfoPanel.gameObject.SetActive(!single);

            var page = actions = UiFactory.Page(canvas, "Lobby actions");
            page.anchorMin = page.anchorMax = new Vector2(0, 0); page.pivot = Vector2.zero;
            page.anchoredPosition = new Vector2(20, 20); page.sizeDelta = new Vector2(620, 460);
            var actionsFitter = page.gameObject.AddComponent<ContentSizeFitter>();
            actionsFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            actionsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            summary = UiFactory.Label(page, "Syncing lobby...", 24);
            controlsHint = UiFactory.Label(page, "", 18);
            controlsHint.GetComponent<LayoutElement>().minHeight = 28f;
            ready = UiFactory.Button(page, single ? "Start" : "Ready / Cancel", () =>
            { if (single) StartSingleRequested?.Invoke(); else ReadyRequested?.Invoke(!localReady); });
            readyLabel = ready.GetComponentInChildren<Text>();
            UiFactory.Button(page, "Lock mouse to orbit camera (Esc to unlock)", () => LookRequested?.Invoke());
            UiFactory.Button(page, "Leave Room", () => LeaveRequested?.Invoke());
            // The host desk is the team's lobby console (kit folder 7); it opens at the desk and hides again on X.
            console = new LobbyConsole(canvas, single, mapNames);
            console.ConfigureRequested += (rule, level) => ConfigureRequested?.Invoke(rule, level);
            console.RoomRequested += (capacity, isPublic) => RoomRequested?.Invoke(capacity, isPublic);
            console.PasswordChanged += text => PasswordRequested?.Invoke(text);
            console.StartRequested += () =>
            { if (single) StartSingleRequested?.Invoke(); else if (ready.interactable) ReadyRequested?.Invoke(!localReady); };
            console.CloseRequested += CloseConsole;
            console.SetOpen(false);
        }
        public void Show(LobbyState value, ulong localId, string hostAddress, int tickRate, Func<int, string> fruitName, bool atDesk)
        {
            if (value == null) return;
            var player = value.Players.FirstOrDefault(p => p.Id == localId);
            var present = value.Players.Any(p => p.Id == localId);
            localReady = player.Ready; ready.interactable = present && player.Fruit >= 0 && !value.Started;
            foreach (var stand in stands)
            {
                var occupied = value.Players.Any(p => p.Fruit == stand.Key);
                var owner = value.Players.FirstOrDefault(p => p.Fruit == stand.Key);
                var status = occupied ? $"TAKEN - {(owner.Id == localId ? "YOU" : $"Player {owner.Id}")}" : "STEP IN TO PICK";
                stand.Value.Label.text = $"{stand.Value.Fruit}\n{stand.Value.Class}\n{status}";
                stand.Value.Label.color = occupied ? new Color(1, 0.75f, 0.25f) : Color.white;
            }
            var countdown = value.RemainingTicks > 0 ? $"\nStarting in {(value.RemainingTicks + tickRate - 1) / tickRate} s" : "";
            roomInfo.text = $"SQUISHY CUP - L1 -> L{value.FinalLevel} ({value.Rule})\nHost IP: {hostAddress}\n" +
                string.Join("\n", value.Players.Select(p =>
                    $"{(p.Id == localId ? $"Player {p.Id} (You)" : $"Player {p.Id}")}: {(p.Fruit < 0 ? "none" : fruitName(p.Fruit))} - {(p.Ready ? "READY" : "not ready")}")) +
                countdown;
            var readyTag = !single && player.Fruit >= 0 ? (player.Ready ? " - READY" : " - not ready") : "";
            summary.text = $"{value.Rule} - L1 -> L{value.FinalLevel}\nYou: {(player.Fruit < 0 ? "step into a stand to pick" : fruitName(player.Fruit))}{readyTag}" + countdown;
            controlsHint.text = localId == 0
                ? "WASD: Move | Desk: Setup | Esc: Unlock"
                : "WASD: Move | Esc: Unlock";
            if (!single && readyLabel != null) readyLabel.text = localReady ? "Cancel Ready" : "Ready";
            if (!atDesk) consoleClosed = false;
            if (animalNames.Length == 0) animalNames = Enumerable.Range(0, 6).Select(fruitName).ToArray();
            console.Show(value, localId, animalNames);
            var open = atDesk && !value.Started && !consoleClosed;
            console.SetOpen(open);
            actions.gameObject.SetActive(!open); // the console has its own START MATCH and would sit under this panel
            roomInfoPanel.gameObject.SetActive(!single && !open);
        }

        /// <summary>Numbers of a class card, from the balance data (never typed in): kg, m/s, m/s of dash, grip.</summary>
        public readonly struct ClassStats
        {
            public ClassStats(float weight, float maxSpeed, float dash, float grip) { Weight = weight; MaxSpeed = maxSpeed; Dash = dash; Grip = grip; }
            public float Weight { get; }
            public float MaxSpeed { get; }
            public float Dash { get; }
            public float Grip { get; }
        }

        private static readonly Vector2 CardSheet = new(1572, 527);
        // Value column of the card art, in sprite pixels: left edge, right edge, and the vertical centre of its four rows.
        private const float CardValueLeft = 996, CardValueRight = 1258, CardRowHeight = 48;
        private static readonly float[] CardRows = { 145, 193, 248, 300 };
        private const float CardHeight = 3.55f, CardScale = 0.0015f, CardHighlightScale = 0.00168f;
        private const int CardFontSize = 50, CardHighlightFontSize = 54;
        private static readonly Color CardHighlightTint = new(1f, 0.95f, 0.45f, 0.55f);

        private void BuildCard(Transform surface, string className, ClassStats stats, StandView stand)
        {
            var art = UiFactory.Kit("card_" + className.ToLowerInvariant());
            if (art == null) return;
            var go = new GameObject($"Class card {className}", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            go.transform.position = surface.position + Vector3.up * CardHeight;
            go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one * CardScale;
            var cardCanvas = go.GetComponent<Canvas>();
            cardCanvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = CardSheet;
            var image = new GameObject("Art", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(go.transform, false);
            image.sprite = art; image.raycastTarget = false;
            var artRect = (RectTransform)image.transform;
            artRect.anchorMin = Vector2.zero; artRect.anchorMax = Vector2.one; artRect.offsetMin = artRect.offsetMax = Vector2.zero;
            var highlight = UiFactory.Tint(artRect, "Highlight", CardSheet, 988, 115, 1260, 330, CardHighlightTint);
            highlight.gameObject.SetActive(false);
            var values = new[] { $"{stats.Weight:0.#} KG", $"{stats.MaxSpeed:0.0} M/S", $"{stats.Dash:0.0} M/S", $"{stats.Grip:0.0}" };
            var labels = new Text[values.Length];
            for (var i = 0; i < values.Length; i++)
                labels[i] = UiFactory.SheetText(artRect, $"Value {i + 1}", CardSheet, CardValueLeft, CardRows[i] - CardRowHeight / 2,
                    CardValueRight, CardRows[i] + CardRowHeight / 2, values[i], CardFontSize, TextAnchor.MiddleLeft);
            stand.CardRoot = go.transform;
            stand.CardCanvas = cardCanvas;
            stand.CardHighlight = highlight;
            stand.CardValues = labels;
        }

        private Text prompt;
        /// <summary>Opening shot: hides every lobby canvas and shows only the blinking prompt.</summary>
        public void ShowIntro(bool visible)
        {
            if (prompt != null) { prompt.transform.parent.gameObject.SetActive(false); Destroy(prompt.transform.parent.gameObject); prompt = null; }
            foreach (var each in GetComponentsInChildren<Canvas>(true)) each.enabled = !visible;
            if (!visible) return;
            var canvas = UiFactory.Canvas("Lobby intro", 20).transform; canvas.SetParent(transform, false);
            prompt = UiFactory.Outlined(UiFactory.Label(canvas, "PRESS ANY KEY TO PLAY", 56), 3);
            prompt.alignment = TextAnchor.MiddleCenter; prompt.raycastTarget = false;
            var rect = prompt.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.22f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(1200, 90);
        }

        private void Update()
        { if (prompt != null) prompt.enabled = Time.unscaledTime % 1f < 0.65f; }

        public void RegisterStand(int index, Transform surface, string fruitName, string className, ClassStats stats = default)
        {
            var label = WorldText(surface, "", Vector3.up * 2.3f, new Vector2(480, 160));
            label.name = $"Stand {index} status";
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 28;
            var labelOutline = label.gameObject.AddComponent<Outline>();
            labelOutline.effectColor = UiFactory.Ink;
            labelOutline.effectDistance = new Vector2(1.5f, -1.5f);
            var stand = new StandView { Label = label, Fruit = fruitName, Class = className };
            if (stats.Weight > 0f) BuildCard(surface, className, stats, stand);
            stands.Add(index, stand);
        }

        /// <summary>Highlights only the nearest fighter stand's stat board locally; -1 clears.</summary>
        public void SetHighlightedStand(int index)
        {
            var next = stands.ContainsKey(index) ? index : -1;
            if (next == highlightedStand) return;
            if (highlightedStand >= 0 && stands.TryGetValue(highlightedStand, out var previous))
                ApplyStandHighlight(previous, false);
            highlightedStand = next;
            if (highlightedStand >= 0 && stands.TryGetValue(highlightedStand, out var current))
                ApplyStandHighlight(current, true);
        }

        private static void ApplyStandHighlight(StandView stand, bool highlighted)
        {
            if (stand.CardRoot == null) return;
            stand.CardRoot.localScale = Vector3.one * (highlighted ? CardHighlightScale : CardScale);
            stand.CardCanvas.sortingOrder = highlighted ? 1 : 0;
            stand.CardHighlight.gameObject.SetActive(highlighted);
            for (var i = 0; i < stand.CardValues.Length; i++)
                stand.CardValues[i].fontSize = highlighted ? CardHighlightFontSize : CardFontSize;
        }

        private Text WorldText(Transform surface, string text, Vector3 offset, Vector2 size)
        {
            var go = new GameObject("Lobby board text", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            go.transform.position = surface.position + offset;
            go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one * 0.003f;
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = size;
            var label = UiFactory.Label(go.transform, text, 32); label.raycastTarget = false;
            var rect = (RectTransform)label.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.UpperLeft; return label;
        }
    }
}
