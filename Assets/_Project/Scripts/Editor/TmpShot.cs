using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SquishyBump.Editor
{
    // Temporary, never committed.
    public static class TmpShot
    {
        public static void Before() => Shoot("before");

        public static void After()
        {
            LevelArtSceneBuilder.BuildL3();
            Shoot("after");
        }

        private static void Shoot(string tag)
        {
            Directory.CreateDirectory("Screenshots");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Levels/L3.unity");
            var cam = new GameObject("shot").AddComponent<Camera>();
            cam.farClipPlane = 500f;
            void Snap(string name, Vector3 from, Vector3 at, Vector3 up, float ortho)
            {
                cam.orthographic = ortho > 0f;
                cam.orthographicSize = ortho;
                cam.fieldOfView = 40f;
                cam.transform.position = from;
                cam.transform.LookAt(at, up);
                var rt = new RenderTexture(1200, 1200, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1200, 1200, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1200, 1200), 0, 0);
                File.WriteAllBytes($"Screenshots/sb86-{tag}-{name}.png", tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
            }
            Snap("top", new Vector3(0, 60, 0), Vector3.zero, Vector3.forward, 19f);
            Snap("angle", new Vector3(0, 30, -34), Vector3.zero, Vector3.up, 0f);
            var art = GameObject.Find("Creative L3 Art");
            foreach (var r in art.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Cube.")))
            {
                var c = r.bounds.center;
                var flat = new Vector3(c.x, 0, c.z).normalized;
                Snap("fish-" + r.name.Replace(' ', '_'), c - flat * 7f + Vector3.up * 4f, c, Vector3.up, 0f);
                Debug.Log($"[TmpShot] {r.name} pos {c} mats {string.Join(", ", r.sharedMaterials.Select(m => m.name + ":" + m.shader.name))}");
            }
        }
    }
}
