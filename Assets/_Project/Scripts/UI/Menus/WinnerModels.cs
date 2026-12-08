using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SquishyBump.UI.Menus
{
    /// <summary>
    /// SB-91: the podium fighters. An overlay canvas cannot show meshes, so one orthographic camera far above the arena
    /// renders the copied models into a texture covering the 1920x1080 design (1 unit = 100 px). Visual only.
    /// </summary>
    public sealed class WinnerModels : MonoBehaviour
    {
        private const float PixelsPerUnit = 100f, MaxWidthPixels = 260f;
        private static readonly Vector3 Hideout = new(0f, 3000f, 0f); // outside every arena camera's view

        private sealed class Dancer { public Transform Pivot; public int Place; public float Ground, Phase, Speed, Yaw; }

        private readonly List<Dancer> dancers = new();
        private readonly System.Random random = new();
        private Transform world;
        private RenderTexture texture;

        private void Awake()
        {
            world = new GameObject("Winner models (3D)").transform;
            world.position = Hideout;
            texture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(world, false);
            camera.transform.localPosition = new Vector3(0f, 0f, -20f);
            camera.orthographic = true;
            camera.orthographicSize = 540f / PixelsPerUnit;
            camera.farClipPlane = 40f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false; // keeps the alpha channel
            camera.targetTexture = texture;
            var image = gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
        }

        /// <summary><paramref name="place"/> 0..2 picks the dance; <paramref name="feet"/> is a design pixel.</summary>
        public void Add(GameObject prefab, int place, Vector2 feet, float heightPixels)
        {
            var source = prefab != null ? prefab.transform.Find("Visual/Body/Model") : null;
            if (source == null) return;
            var pivot = new GameObject($"Podium model {place + 1}").transform;
            pivot.SetParent(world, false);
            var model = Instantiate(source.gameObject);
            model.transform.SetPositionAndRotation(Vector3.zero, source.rotation);
            model.transform.localScale = source.lossyScale;
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Destroy(model); return; }
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var scale = Mathf.Min(heightPixels / bounds.size.y, MaxWidthPixels / bounds.size.x) / PixelsPerUnit;
            model.transform.localScale *= scale;
            // Feet on the pivot, so hops, squashes and sways turn around the podium surface.
            model.transform.position = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
            model.transform.SetParent(pivot, false);
            pivot.localPosition = new Vector3(feet.x - 960f, 540f - feet.y, 0f) / PixelsPerUnit;
            dancers.Add(new Dancer
            {
                Pivot = pivot, Place = place, Ground = pivot.localPosition.y,
                Phase = (float)random.NextDouble() * 10f,
                Speed = 0.85f + 0.3f * (float)random.NextDouble(),
                Yaw = 180f + (place == 1 ? -18f : place == 2 ? 18f : 0f), // face the camera, side podiums turn inwards
            });
            Pose(dancers[^1]);
        }

        private void Update()
        {
            foreach (var d in dancers) Pose(d);
        }

        private static void Pose(Dancer d)
        {
            var t = Time.unscaledTime * d.Speed + d.Phase;
            var energy = 0.6f + 0.8f * Mathf.PerlinNoise(t * 0.4f, d.Phase); // random swell, never mechanical
            float lift = 0f, roll = 0f, turn = 0f, squash = 0f;
            switch (d.Place)
            {
                case 0: // winner: happy hops, squashing on landing
                    var hop = Mathf.Abs(Mathf.Sin(t * 4.2f));
                    lift = 0.32f * energy * hop;
                    squash = 0.1f * Mathf.Pow(1f - hop, 4f);
                    turn = 10f * Mathf.Sin(t * 2.1f);
                    break;
                case 1: // second: side-to-side sway with a small bob
                    roll = 9f * energy * Mathf.Sin(t * 2.6f);
                    lift = 0.07f * Mathf.Abs(Mathf.Cos(t * 2.6f));
                    break;
                default: // third: slow jelly breathing and a look around
                    squash = 0.07f * energy * Mathf.Sin(t * 3.1f);
                    turn = 22f * Mathf.Sin(t * 1.1f);
                    roll = 3f * Mathf.Sin(t * 1.7f);
                    break;
            }
            d.Pivot.localRotation = Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(0f, d.Yaw + turn, 0f);
            d.Pivot.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
            var position = d.Pivot.localPosition;
            position.y = d.Ground + lift;
            d.Pivot.localPosition = position;
        }

        private void OnDestroy()
        {
            if (world != null) Destroy(world.gameObject);
            if (texture != null) texture.Release();
        }
    }
}
