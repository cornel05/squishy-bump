using UnityEngine;

namespace SquishyBump.UI.Menus
{
    /// <summary>
    /// Calm idle animation (breathing bob, gentle head sway, and occasional hop with landing squash)
    /// for the local fighter copy shown on the round results portrait. Visual only, uses unscaled time.
    /// </summary>
    public sealed class PortraitAnimator : MonoBehaviour
    {
        private const float BreathFrequency = 2.4f;
        private const float BreathBobRatio = 0.012f;
        private const float BreathScale = 0.02f;
        private const float SwayFrequency = 1.35f;
        private const float SwayDegrees = 6f;
        private const float HopIntervalMin = 2.0f;
        private const float HopIntervalMax = 3.0f;
        private const float InitialHopDelay = 1.1f;
        private const float HopDuration = 0.34f;
        private const float HopHeightRatio = 0.08f;
        private const float HopStretch = 0.05f;
        private const float LandDuration = 0.36f;
        private const float LandSquash = 0.26f;
        private const float LandDecay = 4.5f;

        private Vector3 baseLocalPos;
        private Quaternion baseLocalRot;
        private Vector3 baseLocalScale;
        private Vector3 localUpAbs;
        private float modelHeight;
        private float elapsed;
        private float hopTimer;
        private float hopPhase = -1f;
        private float landPhase = -1f;

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
            baseLocalRot = transform.localRotation;
            baseLocalScale = transform.localScale;
            var localUp = Quaternion.Inverse(baseLocalRot) * Vector3.up;
            localUpAbs = new Vector3(Mathf.Abs(localUp.x), Mathf.Abs(localUp.y), Mathf.Abs(localUp.z));
            modelHeight = MeasureHeight();
            hopTimer = InitialHopDelay;
        }

        private void Update()
        {
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            elapsed += dt;

            var breath = Mathf.Sin(elapsed * BreathFrequency);
            var bob = (0.5f + 0.5f * breath) * BreathBobRatio * modelHeight;
            var sway = SwayDegrees * Mathf.Sin(elapsed * SwayFrequency);

            float hopLift = 0f;
            float actionScaleY = 0f;

            if (hopPhase >= 0f)
            {
                hopPhase += dt / HopDuration;
                if (hopPhase >= 1f)
                {
                    hopPhase = -1f;
                    landPhase = 0f;
                }
                else
                {
                    hopLift = 4f * hopPhase * (1f - hopPhase) * HopHeightRatio * modelHeight;
                    actionScaleY = HopStretch * Mathf.Sin(hopPhase * Mathf.PI);
                }
            }
            else if (landPhase >= 0f)
            {
                landPhase += dt / LandDuration;
                if (landPhase >= 1f)
                {
                    landPhase = -1f;
                    hopTimer = Random.Range(HopIntervalMin, HopIntervalMax);
                }
                else
                {
                    actionScaleY = -LandSquash * (1f - landPhase) * Mathf.Exp(-landPhase * LandDecay)
                        * Mathf.Sin(landPhase * Mathf.PI * 2f);
                }
            }
            else
            {
                hopTimer -= dt;
                if (hopTimer <= 0f) hopPhase = 0f;
            }

            var scaleY = 1f + breath * BreathScale + actionScaleY;
            var scaleXZ = 1f - 0.5f * (breath * BreathScale + actionScaleY);

            transform.localPosition = baseLocalPos + Vector3.up * (bob + hopLift);
            transform.localRotation = Quaternion.AngleAxis(sway, Vector3.forward) * baseLocalRot;
            transform.localScale = new Vector3(
                baseLocalScale.x * Mathf.Lerp(scaleXZ, scaleY, localUpAbs.x),
                baseLocalScale.y * Mathf.Lerp(scaleXZ, scaleY, localUpAbs.y),
                baseLocalScale.z * Mathf.Lerp(scaleXZ, scaleY, localUpAbs.z));
        }

        private float MeasureHeight()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 1f;
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return Mathf.Max(bounds.size.y, 0.1f);
        }
    }
}
