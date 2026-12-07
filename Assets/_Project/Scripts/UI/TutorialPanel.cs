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
            feedback.gameObject.SetActive(step is TutorialStep.LightDash or TutorialStep.HeavyDash or TutorialStep.NormalDash);
            prompt.text = step switch
            {
                TutorialStep.Move => "1/6 - MOVE\nWASD: roll to the glowing marker.",
                TutorialStep.Jump => "2/6 - JUMP\nSpace: jump and land.",
                TutorialStep.Push => "3/6 - PUSH THE TOY\nRoll into the orange toy to push it off the mat.",
                TutorialStep.LightDash => "4/6 - CHICK / LIGHT\nFastest runner, easiest to knock back.\nPress Shift to dash 2.2 m and hit Penguin.\nHit the same target twice within 4 s for double impact.",
                TutorialStep.HeavyDash => "5/6 - BEAR / HEAVY\nSlowest runner, hardest to knock back.\nThe longer you hold Shift, the longer and harder the dash: 1 m to 3.5 m.\nHold 1 s (100%), then release to hit Penguin with the full dash.",
                TutorialStep.NormalDash => "6/6 - CAT / NORMAL\nBalanced speed and knockback.\nLet Penguin dash into you, then press Shift to hit back.\nRepay returns 1.5x to the same fighter, or 1x to another target.",
                _ => ""
            };
            feedback.text = charge >= 0f ? $"Dash charge: {charge:P0}" : preparingDash
                ? "Dash: PREPARING" : dashReady ? "Dash: READY" : $"Dash: {cooldownSeconds:0.0} s";
            if (step == TutorialStep.LightDash && lightComboSeconds > 0f)
                feedback.text = $"Combo: {lightComboSeconds:0.0} s  |  {feedback.text}";
            if (step == TutorialStep.NormalDash)
                feedback.text = repayReady ? $"Repay ready  |  {feedback.text}" : "Wait for Penguin's dash";
        }
    }
}
