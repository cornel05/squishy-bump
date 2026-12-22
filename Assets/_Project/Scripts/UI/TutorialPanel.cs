using System;
using SquishyBump.Core;
using SquishyBump.UI.Menus;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SquishyBump.UI
{
    /// <summary>Shows practice instructions and raises skip requests.</summary>
    public sealed class TutorialPanel : MonoBehaviour
    {
        private Text prompt, feedback;

        public string PromptText => prompt.text;
        public string FeedbackText => feedback.text;
        public bool PointerOver => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        public event Action SkipRequested;

        public void Init()
        {
            var canvas = UiFactory.Canvas("L1 Tutorial", 19).transform;
            canvas.SetParent(transform, false);
            var page = UiFactory.Page(canvas, "Tutorial");
            page.anchorMin = page.anchorMax = page.pivot = Vector2.zero;
            page.anchoredPosition = new Vector2(28, 28);
            page.sizeDelta = new Vector2(720, 330);
            page.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            prompt = UiFactory.Label(page, "", 26);
            prompt.GetComponent<LayoutElement>().minHeight = 110;
            feedback = UiFactory.Label(page, "", 24);
            feedback.GetComponent<LayoutElement>().minHeight = 36;
            var skip = UiFactory.Button(page, "Skip tutorial (Esc frees mouse)", () => SkipRequested?.Invoke());
            var skipLayout = skip.GetComponent<LayoutElement>();
            skipLayout.minHeight = skipLayout.preferredHeight = 64f;
            Show(TutorialStep.Move, true);
        }

        public void Show(TutorialStep step, bool dashReady, float cooldownSeconds = 0, float charge = -1f,
            bool preparingDash = false, float lightComboSeconds = 0f, bool repayReady = false)
        {
            feedback.gameObject.SetActive(step is TutorialStep.LightDash or TutorialStep.NormalDash);
            prompt.text = step switch
            {
                TutorialStep.Move => "1/5 - MOVE\nWASD: roll to the glowing marker.",
                TutorialStep.Jump => "2/5 - JUMP\nSpace: jump, then land.",
                TutorialStep.Push => "3/5 - PUSH\nRoll into the orange toy to push it off the mat.",
                TutorialStep.LightDash => "4/5 - LIGHT (CHICK): fast, easy to knock back.\nHold Shift to charge, release to dash into Penguin. Longer hold = farther, harder; the dash always runs its full distance.\nHit it again within 4 s for double impact.",
                TutorialStep.NormalDash => "5/5 - NORMAL (CAT): balanced. Shift: instant 3.2 m dash.\nLet Penguin dash into you, then press Shift.\nHit back: 1.5x on that fighter, 1x on others.\nHEAVY (BEAR) has no dash: its pushes stack +5% per hit on the same target within 4 s (max +30%).",
                _ => ""
            };
            feedback.text = charge >= 0f ? (charge >= 1f ? "Dash charge: FULL - release" : $"Dash charge: {charge:P0}") : preparingDash
                ? "Dash: PREPARING" : dashReady ? "Dash: READY" : $"Dash: {cooldownSeconds:0.0} s";
            if (step == TutorialStep.LightDash && lightComboSeconds > 0f)
                feedback.text = $"Combo: {lightComboSeconds:0.0} s  |  {feedback.text}";
            if (step == TutorialStep.NormalDash)
                feedback.text = repayReady ? $"Repay ready  |  {feedback.text}" : "Wait for Penguin's dash";
        }
    }
}
