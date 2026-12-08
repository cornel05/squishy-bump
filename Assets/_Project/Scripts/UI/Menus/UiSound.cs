using SquishyBump.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SquishyBump.UI.Menus
{
    /// <summary>Hover and click sounds of one control. <see cref="UiFactory"/> adds it, so screens do not.</summary>
    public sealed class UiSound : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            var control = GetComponent<Selectable>();
            if (control == null || control.IsInteractable()) UiCues.Raise(UiCue.Hover);
        }

        /// <summary>Call before adding the control's own listener: a cue that listener raises then replaces this one.</summary>
        public static void Add(Selectable control)
        {
            var go = control.gameObject;
            go.AddComponent<UiSound>();
            switch (control)
            {
                case Button button:
                    button.onClick.AddListener(() =>
                    {
                        var caption = go.GetComponentInChildren<Text>();
                        // The result button has no name of its own: its caption changes with the page.
                        UiCues.Raise(ClickCue(go.name.Length > 0 || caption == null ? go.name : caption.text));
                    });
                    break;
                case Toggle toggle: toggle.onValueChanged.AddListener(_ => UiCues.Raise(UiCue.Switch)); break;
                case Slider slider: slider.onValueChanged.AddListener(_ => UiCues.Raise(UiCue.Scroll)); break;
            }
        }

        public static UiCue ClickCue(string name)
        {
            var key = UiFactory.Slug(name);
            bool Has(params string[] words) => System.Array.Exists(words, key.Contains);
            if (Has("back", "close", "leave", "exit", "skip", "home", "cancel_ready")) return UiCue.Back;
            if (Has("tab_", "rule_", "map_", "mode_")) return UiCue.Switch;
            if (Has("start", "next", "continue", "retry", "rematch", "enter_lobby", "join", "room", "create_server", "single_player"))
                return UiCue.Confirm;
            return UiCue.Click;
        }
    }
}
