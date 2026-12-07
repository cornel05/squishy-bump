using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Subtle presentation-only emissive pulse or marquee chase for arcade lights and screens (SB-88).
    /// Uses MaterialPropertyBlock so no material instances are allocated at runtime.
    /// </summary>
    public sealed class ArcadeGlowAnimator : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Color emissionColor = Color.white;
        [SerializeField] private float minMultiplier = 0.65f;
        [SerializeField] private float maxMultiplier = 1.35f;
        [SerializeField] private float speed = 2.2f;
        [SerializeField] private float phase;
        [SerializeField] private bool chaseStep;

        private Renderer targetRenderer;
        private MaterialPropertyBlock block;

        public void Configure(Color hdrColor, float minScale, float maxScale, float rate, float phaseOffset, bool chase = false)
        {
            emissionColor = hdrColor;
            minMultiplier = minScale;
            maxMultiplier = maxScale;
            speed = rate;
            phase = phaseOffset;
            chaseStep = chase;
        }

        private void Awake()
        {
            targetRenderer = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (targetRenderer == null) return;
            var wave = Mathf.Sin(Time.time * speed + phase) * 0.5f + 0.5f;
            if (chaseStep) wave = wave > 0.55f ? 1f : 0.15f;
            var mult = Mathf.Lerp(minMultiplier, maxMultiplier, wave);
            targetRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, emissionColor * mult);
            block.SetColor(BaseColorId, emissionColor * Mathf.Clamp01(mult));
            targetRenderer.SetPropertyBlock(block);
        }
    }
}
