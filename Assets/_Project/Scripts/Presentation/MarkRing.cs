using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Ring under the opponent the local player holds the repeat-dash bonus against (D123, D141): an orange arc
    /// that drains with the window. The dark rim and the fact that it follows a fighter set it apart from
    /// hazard telegraphs on the floor.
    /// </summary>
    public sealed class MarkRing : MonoBehaviour
    {
        private const int Segments = 48;
        private const float RadiusScale = 1.6f, Lift = 0.06f;
        private const float Width = 0.12f, RimWidth = 0.2f;
        // Drawn after water and other transparent floors.
        private const int RenderQueue = 3100;
        private static readonly Color Fill = new Color32(0xff, 0xa5, 0x1f, 0xff);
        private static readonly Color Rim = new(0.04f, 0.06f, 0.08f, 0.75f);

        private Material material;
        private LineRenderer rim, arc;
        private Transform target;
        private float radius;

        public static MarkRing Create(Transform parent)
        {
            var ring = new GameObject("Mark ring").AddComponent<MarkRing>();
            ring.transform.SetParent(parent, false);
            ring.Build();
            ring.gameObject.SetActive(false);
            return ring;
        }

        private void Build()
        {
            material = new Material(Shader.Find("Sprites/Default")) { renderQueue = RenderQueue };
            rim = Line(transform, RimWidth, 0);
            arc = Line(transform, Width, 1);
        }

        private LineRenderer Line(Transform parent, float width, int order)
        {
            var line = new GameObject("Line").AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            line.useWorldSpace = false;
            line.alignment = LineAlignment.TransformZ;
            line.widthMultiplier = width;
            line.sharedMaterial = material;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        // Points in the line's own XY plane, which its rotation lays flat on the floor.
        private static void Arc(LineRenderer line, float radius, float from, float turns, int points, Color color)
        {
            line.positionCount = points + 1;
            for (var i = 0; i <= points; i++)
            {
                var angle = (from + turns * i / points) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * radius);
            }
            line.startColor = line.endColor = color;
        }

        /// <summary>Marks a fighter; a null target hides the ring.</summary>
        public void Show(Transform marked, float fighterRadius, int ticksLeft, ClassProfile holder, float tickSeconds)
        {
            target = marked;
            radius = fighterRadius;
            gameObject.SetActive(target != null && target.gameObject.activeInHierarchy);
            if (!gameObject.activeSelf) return;
            var fill = Mathf.Clamp01(ticksLeft * tickSeconds / holder.RepeatDashWindowSeconds);
            var size = radius * RadiusScale;
            Arc(rim, size, 0f, 1f, Segments, Rim);
            Arc(arc, size, 0f, fill, Mathf.Max(1, Mathf.CeilToInt(Segments * fill)), Fill);
            Follow();
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }
            transform.position = target.position + Vector3.down * (radius - Lift);
        }

        private void OnDestroy() => Destroy(material);
    }
}
