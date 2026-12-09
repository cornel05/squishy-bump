using System;
using System.Collections.Generic;
using SquishyBump.Core;
using SquishyBump.UI.Menus;
using UnityEngine;
using UnityEngine.UI;

namespace SquishyBump.UI
{
    /// <summary>
    /// The lobby's host desk as the team's handheld console (kit "7 - giao diện lobby"). Tabs MATCH SETUP (six player slots)
    /// and MAP (final level), D-pad rule, CAPACITY, LOBBY MODE and PASSWORD controls sit on top of the baked art
    /// (<c>console_lobby</c>, or <c>console_lobby_single</c> in single player without the room-options row). It only raises requests; the host's LobbyRoom decides. Layout is in sprite pixels (2316 × 1131).
    /// </summary>
    public sealed class LobbyConsole
    {
        private static readonly Vector2 Sheet = new(2316, 1131);
        private const float Width = 1500f;
        private const int Slots = 6;
        private static readonly Color Dim = new(0.65f, 0.55f, 0.93f, 0.7f), Lit = new(0.2f, 0.9f, 0.9f, 0.4f);
        private static readonly Color Off = new(0.16f, 0.07f, 0.45f, 0.62f), Mark = new(1f, 1f, 1f, 0.95f);
        private static readonly Color Selected = new(1f, 0.62f, 0.86f, 1f), Plain = Color.white, Disabled = new(0.8f, 0.8f, 0.8f, 0.6f);

        private readonly bool single;
        private readonly Text ruleText, capacityText;
        private readonly GameObject blocker;
        private readonly RectTransform capacityList;
        private readonly List<Button> capacityOptions = new();
        private int playerCount;
        private readonly Image setupDim, mapDim, mapLit, privateDim, publicDim, privateMark, publicMark;
        private readonly RectTransform setupPage, mapPage;
        private readonly List<(Image Row, Image Avatar, Text Name, Text Ready)> slots = new();
        private readonly List<Image> maps = new();
                private readonly InputField password;
        private MatchRule rule = MatchRule.Survival;
        private int finalLevel = 1;
        private bool mapTab;

        /// <summary>Host actions (rule, final level), (capacity, public), password, start/ready and close.</summary>
        public event Action<MatchRule?, int?> ConfigureRequested;
        public event Action<int?, bool?> RoomRequested;
        public event Action<string> PasswordChanged;
        public event Action StartRequested, CloseRequested;

        public RectTransform Root { get; }

        public LobbyConsole(Transform canvas, bool isSingle, IReadOnlyList<string> mapNames)
        {
            single = isSingle;
            Root = (RectTransform)new GameObject("Host desk", typeof(RectTransform), typeof(Image)).transform;
            Root.SetParent(canvas, false);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f);
            Root.sizeDelta = new Vector2(Width, Width * Sheet.y / Sheet.x);
            var art = Root.GetComponent<Image>();
            art.sprite = UiFactory.Kit(single ? "console_lobby_single" : "console_lobby");
            art.raycastTarget = true; // the console swallows clicks: nothing behind it reacts
            // Full-screen transparent blocker right behind the console: a click outside the popup closes it.
            blocker = new GameObject("Outside click", typeof(RectTransform), typeof(Image), typeof(Button));
            blocker.transform.SetParent(canvas, false);
            var blockerRect = (RectTransform)blocker.transform;
            blockerRect.anchorMin = Vector2.zero; blockerRect.anchorMax = Vector2.one; blockerRect.offsetMin = blockerRect.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            blocker.GetComponent<Button>().transition = Selectable.Transition.None;
            blocker.GetComponent<Button>().onClick.AddListener(() => CloseRequested?.Invoke());
            blocker.transform.SetSiblingIndex(Root.GetSiblingIndex());

            setupDim = UiFactory.Tint(Root, "Setup dim", Sheet, 486, 60, 836, 160, Dim); setupDim.gameObject.SetActive(false);
            mapDim = UiFactory.Tint(Root, "Map dim", Sheet, 1532, 60, 1844, 160, Dim);
            mapLit = UiFactory.Tint(Root, "Map lit", Sheet, 1532, 60, 1844, 160, Lit); mapLit.gameObject.SetActive(false);
            mapDim.gameObject.SetActive(false);
            ruleText = UiFactory.SheetText(Root, "Rule", Sheet, 960, 70, 1392, 150, "", 40);
            ruleText.resizeTextForBestFit = true; // "SURVIVAL - L1->L5" must stay inside the baked title box
            ruleText.resizeTextMinSize = 16; ruleText.resizeTextMaxSize = 40;
            ruleText.horizontalOverflow = HorizontalWrapMode.Wrap;

            setupPage = UiFactory.PxRect(Root, "Setup page", Sheet, 0, 0, Sheet.x, Sheet.y); // pages cover the sheet so pixel boxes stay valid
            mapPage = UiFactory.PxRect(Root, "Map page", Sheet, 0, 0, Sheet.x, Sheet.y);
            BuildSlots();
            BuildMaps(mapNames);

            if (!single)
            {
                // Bottom bar: capacity dropdown, private/public, password (multiplayer only).
                BuildCapacity(out capacityText, out capacityList);
                privateDim = UiFactory.Tint(Root, "Private dim", Sheet, 1055, 868, 1167, 920, Off);
                publicDim = UiFactory.Tint(Root, "Public dim", Sheet, 1171, 868, 1280, 920, Off);
                privateMark = UiFactory.Tint(Root, "Private lit", Sheet, 1063, 914, 1159, 920, Mark);
                publicMark = UiFactory.Tint(Root, "Public lit", Sheet, 1179, 914, 1272, 920, Mark);
                UiFactory.Hotspot(Root, "Mode private", Sheet, 1055, 868, 1167, 920, () => RoomRequested?.Invoke(null, false));
                UiFactory.Hotspot(Root, "Mode public", Sheet, 1171, 868, 1280, 920, () => RoomRequested?.Invoke(null, true));
                password = BuildPassword();
            }

            // Baked controls: tabs, MODE D-pad, START MATCH.
            UiFactory.Hotspot(Root, "Tab setup", Sheet, 486, 60, 836, 160, () => ShowTab(false));
            if (!single) UiFactory.Hotspot(Root, "Tab map", Sheet, 1532, 60, 1844, 160, () => ShowTab(true));
            UiFactory.Hotspot(Root, "Rule prev", Sheet, 1798, 510, 1910, 622, () => ConfigureRequested?.Invoke(Other(), null));
            UiFactory.Hotspot(Root, "Rule next", Sheet, 2100, 510, 2212, 622, () => ConfigureRequested?.Invoke(Other(), null));
            UiFactory.Hotspot(Root, "Start", Sheet, 152, 412, 440, 700, () => StartRequested?.Invoke());
            UiFactory.Hotspot(Root, "Start arrow", Sheet, 1938, 658, 2050, 770, () => StartRequested?.Invoke());
            UiFactory.Hotspot(Root, "Close", Sheet, 1938, 360, 2050, 472, () => CloseRequested?.Invoke());
            Cross("Close popup", Root, 1892, 130, 1968, 206, () => CloseRequested?.Invoke()); // top right, apart from the MAP tab
            Cross("Back to setup", mapPage, 1632, 222, 1704, 282, () => ShowTab(false));
            ShowTab(false);
        }

        // Survival and Rank are the only two rules, so both arrows flip between them.
        private MatchRule Other() => rule == MatchRule.Survival ? MatchRule.Rank : MatchRule.Survival;

        private void BuildSlots()
        {
            const float x0 = 652, colWidth = 500, gap = 44, y0 = 284, rowHeight = 150, rowGap = 16;
            for (var i = 0; i < Slots; i++)
            {
                float x = x0 + i % 2 * (colWidth + gap), y = y0 + i / 2 * (rowHeight + rowGap);
                var row = UiFactory.PxRect(setupPage, $"Slot {i + 1}", Sheet, x, y, x + colWidth, y + rowHeight);
                var image = row.gameObject.AddComponent<Image>();
                UiFactory.Slice(image, "lobby_row", 1f);
                image.raycastTarget = false;
                var avatar = UiFactory.PxRect(setupPage, $"Slot {i + 1} avatar", Sheet, x + 22, y + 20, x + 132, y + 130).gameObject.AddComponent<Image>();
                avatar.preserveAspect = true; avatar.raycastTarget = false; avatar.enabled = false;
                var name = UiFactory.SheetText(setupPage, $"Slot {i + 1} name", Sheet, x + 148, y + 16, x + 480, y + 130, "", 24, TextAnchor.MiddleLeft);
                var ready = UiFactory.SheetText(setupPage, $"Slot {i + 1} ready", Sheet, x + 300, y + 26, x + 480, y + 76, "", 20, TextAnchor.MiddleRight);
                ready.color = UiFactory.Pink;
                slots.Add((image, avatar, name, ready));
            }
        }

        private void BuildMaps(IReadOnlyList<string> mapNames)
        {
            const float y0 = 292, rowHeight = 92, gap = 8; // top leaves room for the back X
            for (var i = 0; i < mapNames.Count; i++)
            {
                var level = i + 1;
                var y = y0 + i * (rowHeight + gap);
                var rect = UiFactory.PxRect(mapPage, $"Map {level}", Sheet, 652, y, 1696, y + rowHeight);
                var image = rect.gameObject.AddComponent<Image>();
                UiFactory.Slice(image, "lobby_row", 1f);
                var button = rect.gameObject.AddComponent<Button>();
                UiSound.Add(button);
                button.onClick.AddListener(() => ConfigureRequested?.Invoke(null, level));
                var label = UiFactory.SheetText(rect, "Label", new Vector2(1044, rowHeight), 36, 0, 1008, rowHeight,
                    $"MAP {level} - {mapNames[i].ToUpperInvariant()}", 40, TextAnchor.MiddleLeft);
                label.raycastTarget = false;
                maps.Add(image);
            }
        }

        /// <summary>The round X of the MODE pad, copied from the console art (<c>console_x</c>).</summary>
        private static void Cross(string name, Transform parent, float x0, float y0, float x1, float y1, Action onClick)
        {
            var rect = UiFactory.PxRect(parent, name, Sheet, x0, y0, x1, y1);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.Kit("console_x");
            image.preserveAspect = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock { normalColor = Color.white, highlightedColor = new Color(1f, 0.95f, 0.8f), pressedColor = new Color(0.8f, 0.8f, 0.8f),
                selectedColor = Color.white, disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = 0.08f };
            UiSound.Add(button);
            button.onClick.AddListener(() => onClick());
        }

        /// <summary>Capacity dropdown over the baked CAPACITY box: a field showing the value and a list (opens upward) of 2..6.</summary>
        private void BuildCapacity(out Text value, out RectTransform list)
        {
            var field = UiFactory.PxRect(Root, "Capacity dropdown", Sheet, 804, 882, 968, 930);
            var fieldImage = field.gameObject.AddComponent<Image>();
            UiFactory.Slice(fieldImage, "lobby_row", 1f);
            var open = field.gameObject.AddComponent<Button>();
            UiSound.Add(open);
            value = UiFactory.SheetText(field, "Value", new Vector2(164, 48), 8, 0, 124, 48, "6", 34, TextAnchor.MiddleCenter);
            value.color = UiFactory.Ink;
            var arrow = UiFactory.SheetText(field, "Arrow", new Vector2(164, 48), 124, 0, 160, 48, ">", 30);
            arrow.color = UiFactory.Ink; arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            const float item = 50f;
            var count = LobbyState.MaxCapacity - LobbyState.MinCapacity + 1;
            var popup = list = UiFactory.PxRect(Root, "Capacity list", Sheet, 804, 882 - count * item - 8, 968, 876);
            var listImage = list.gameObject.AddComponent<Image>();
            UiFactory.Slice(listImage, "lobby_row", 1f);
            for (var n = LobbyState.MinCapacity; n <= LobbyState.MaxCapacity; n++)
            {
                var number = n;
                var y = 4 + (LobbyState.MaxCapacity - n) * item; // 6 on top, 2 next to the field
                var row = UiFactory.PxRect(list, $"Capacity {n}", new Vector2(164, count * item + 8), 4, y, 160, y + item - 2);
                var image = row.gameObject.AddComponent<Image>();
                image.color = new Color(1f, 1f, 1f, 0.01f);
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.colors = new ColorBlock { normalColor = new Color(1f, 1f, 1f, 0.01f), highlightedColor = new Color(Selected.r, Selected.g, Selected.b, 0.8f),
                    pressedColor = Selected, selectedColor = new Color(1f, 1f, 1f, 0.01f), disabledColor = Color.clear, colorMultiplier = 1f, fadeDuration = 0.05f };
                UiSound.Add(button);
                button.onClick.AddListener(() => { popup.gameObject.SetActive(false); RoomRequested?.Invoke(number, null); });
                var label = UiFactory.SheetText(row, "Label", new Vector2(156, item - 2), 0, 0, 156, item - 2, n.ToString(), 32);
                label.color = UiFactory.Ink;
                capacityOptions.Add(button);
            }
            popup.gameObject.SetActive(false);
            open.onClick.AddListener(() => popup.gameObject.SetActive(!popup.gameObject.activeSelf));
        }

        /// <summary>Console and the click-outside blocker open and close together; the capacity list always starts closed.</summary>
        public void SetOpen(bool open)
        {
            blocker.SetActive(open);
            Root.gameObject.SetActive(open);
            if (capacityList != null && !open) capacityList.gameObject.SetActive(false);
        }

        public bool IsOpen => Root.gameObject.activeSelf;

        private InputField BuildPassword()
        {
            var rect = UiFactory.PxRect(Root, "Password", Sheet, 1375, 883, 1536, 928);
            var field = UiFactory.InputField(rect, "");
            UiFactory.FitBar(field, "NONE", 24);
            field.characterLimit = 16;
            field.onEndEdit.AddListener(text => PasswordChanged?.Invoke(text));
            return field;
        }

        private void ShowTab(bool map)
        {
            mapTab = map;
            setupPage.gameObject.SetActive(!map);
            mapPage.gameObject.SetActive(map);
            setupDim.gameObject.SetActive(map);
            mapLit.gameObject.SetActive(map);
        }

        /// <summary>Redraws from the host's confirmed lobby state. <paramref name="animals"/> is indexed by roster slot.</summary>
        public void Show(LobbyState state, ulong localId, IReadOnlyList<string> animals)
        {
            rule = state.Rule;
            finalLevel = state.FinalLevel;
            ruleText.text = single ? rule.ToString().ToUpperInvariant() : $"{rule.ToString().ToUpperInvariant()} - L1->L{finalLevel}";
            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                var open = i < state.Capacity;
                slot.Row.color = open ? Plain : Disabled;
                if (i < state.Players.Count)
                {
                    var player = state.Players[i];
                    var animal = player.Fruit >= 0 && player.Fruit < animals.Count ? animals[player.Fruit] : "-";
                    slot.Name.text = $"{(player.Id == localId ? "YOU" : $"P{player.Id + 1}")}\n{animal}";
                    slot.Ready.text = player.Ready ? "READY" : "";
                    slot.Avatar.enabled = player.Fruit >= 0;
                    if (player.Fruit >= 0) slot.Avatar.sprite = UiFactory.Kit("avatar_" + player.Fruit);
                }
                else
                {
                    slot.Name.text = open ? "-" : "LOCKED";
                    slot.Ready.text = "";
                    slot.Avatar.enabled = false;
                }
            }
            for (var i = 0; i < maps.Count; i++) maps[i].color = i + 1 == finalLevel ? Selected : Plain;
            if (!single)
            {
                playerCount = state.Players.Count;
                capacityText.text = state.Capacity.ToString();
                for (var i = 0; i < capacityOptions.Count; i++) // never below the players already in the room
                {
                    var n = LobbyState.MinCapacity + i;
                    capacityOptions[i].interactable = n >= playerCount;
                    capacityOptions[i].GetComponentInChildren<Text>().color = n >= playerCount ? UiFactory.Ink : new Color(UiFactory.Ink.r, UiFactory.Ink.g, UiFactory.Ink.b, 0.3f);
                }
                publicDim.gameObject.SetActive(!state.Public);
                privateDim.gameObject.SetActive(state.Public);
                publicMark.gameObject.SetActive(state.Public);
                privateMark.gameObject.SetActive(!state.Public);
            }
        }

        public bool MapTabOpen => mapTab;
        public string Password => password != null ? password.text : "";
    }
}
