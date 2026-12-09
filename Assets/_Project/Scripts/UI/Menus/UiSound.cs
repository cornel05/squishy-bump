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
        public static void Add(Selectable control, bool playOnValueChange = true)
        {
            var go = control.gameObject;
            go.AddComponent<UiSound>();
            if (!playOnValueChange) return;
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

        /// <summary>Plays one test cue on pointer release, or after a quiet pause for keyboard/gamepad edits.</summary>
        public static void AddDeferredSlider(Slider slider, float gain = 1.5f, float debounceSeconds = 0.3f)
        {
            var deferred = slider.gameObject.AddComponent<DeferredSliderSound>();
            deferred.Init(slider, gain, debounceSeconds);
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

    /// <summary>Silences continuous drag chatter on the Effects slider and plays one test cue on release or settle.</summary>
    internal sealed class DeferredSliderSound : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Slider slider;
        private float gain = 1.5f;
        private float debounceSeconds = 0.3f;
        private bool pointerDown;
        private float pendingAt = -1f;

        public void Init(Slider target, float testGain, float settleSeconds)
        {
            slider = target;
            gain = testGain;
            debounceSeconds = settleSeconds;
            slider.onValueChanged.AddListener(_ =>
            {
                if (!pointerDown && (slider == null || slider.IsInteractable()))
                    pendingAt = Time.unscaledTime + debounceSeconds;
            });
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (slider != null && !slider.IsInteractable()) return;
            pointerDown = true;
            pendingAt = -1f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pointerDown) return;
            pointerDown = false;
            pendingAt = -1f;
            if (slider == null || slider.IsInteractable()) UiCues.Raise(UiCue.Scroll, gain);
        }

        private void Update()
        {
            if (pointerDown || pendingAt < 0f || Time.unscaledTime < pendingAt) return;
            pendingAt = -1f;
            UiCues.Raise(UiCue.Scroll, gain);
        }

        private void OnDisable()
        {
            pointerDown = false;
            pendingAt = -1f;
        }
    }
}
