#if UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Presentation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class LobbyArcadeTests
    {
        private GameplayBootstrap host;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            if (host != null) { host.Session.Leave(); UnityEngine.Object.Destroy(host.gameObject); }
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/MainMenu.unity");
        }

        [UnityTest]
        public IEnumerator Lobby_ArcadeEnvironment_PreservesInteriorInvariantsAndHasZeroColliders()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Lobby.unity");
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();

            // Interior STAR CATCHER anchors must remain intact.
            var layout = roots.Single(g => g.name == "Store aisle").transform;
            Assert.That(layout.Find("Floor")?.GetComponent<Collider>(), Is.Not.Null);
            Assert.That(layout.Find("Colliders/Wall back")?.GetComponent<Collider>(), Is.Not.Null);
            Assert.That(layout.Find("Colliders/Wall front")?.GetComponent<Collider>(), Is.Not.Null);
            Assert.That(layout.Find("Colliders/Wall left")?.GetComponent<Collider>(), Is.Not.Null);
            Assert.That(layout.Find("Colliders/Wall right")?.GetComponent<Collider>(), Is.Not.Null);
            Assert.That(layout.Find("Fruit stands")?.childCount, Is.EqualTo(6));
            Assert.That(layout.Find("Host desk"), Is.Not.Null);
            Assert.That(layout.Find("Info board"), Is.Not.Null);
            Assert.That(layout.Find("Controls board"), Is.Not.Null);

            // Arcade environment must exist with required props and ZERO colliders.
            var arcade = roots.Single(g => g.name == "Arcade environment").transform;
            Assert.That(arcade.GetComponentsInChildren<Collider>(true).Length, Is.EqualTo(0),
                "Arcade environment must not add colliders that could block camera or fighters.");
            Assert.That(arcade.Find("Secondary claw machines")?.childCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(arcade.Find("Arcade cabinets")?.childCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(arcade.Find("Coin Changer"), Is.Not.Null);
            Assert.That(arcade.Find("Prize Redemption Counter"), Is.Not.Null);
            Assert.That(arcade.Find("Neon signs/Neon Sign GAME ZONE"), Is.Not.Null);
            Assert.That(arcade.Find("Room shell/Arcade carpet floor"), Is.Not.Null);

            // After-hours lighting & post-processing volume must be present with persisted overrides.
            var volumeGo = roots.FirstOrDefault(g => g.name == "Lobby Volume");
            Assert.That(volumeGo, Is.Not.Null);
            var volume = volumeGo.GetComponent<Volume>();
            Assert.That(volume, Is.Not.Null);
            Assert.That(volume.sharedProfile, Is.Not.Null, "Lobby Volume must reference a saved VolumeProfile asset.");
            Assert.That(volume.sharedProfile.components.All(c => c != null), Is.True, "VolumeProfile must not contain null component entries.");
            Assert.That(volume.sharedProfile.TryGet<Bloom>(out var bloom), Is.True, "Lobby VolumeProfile must contain a saved Bloom override.");
            Assert.That(bloom.active, Is.True);
            Assert.That(bloom.intensity.overrideState, Is.True);
            Assert.That(bloom.intensity.value, Is.GreaterThan(0f));
            Assert.That(volume.sharedProfile.TryGet<Tonemapping>(out var tone), Is.True, "Lobby VolumeProfile must contain a saved Tonemapping override.");
            Assert.That(tone.active, Is.True);
            Assert.That(volume.sharedProfile.TryGet<Vignette>(out var vignette), Is.True, "Lobby VolumeProfile must contain a saved Vignette override.");
            Assert.That(vignette.active, Is.True);
            Assert.That(arcade.Find("After-hours lighting")?.GetComponentsInChildren<Light>().Length, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator Lobby_BaselineAndArcade_CaptureAndPerf()
        {
            var prefix = Environment.GetEnvironmentVariable("SB88_CAPTURE_PREFIX");
            if (string.IsNullOrWhiteSpace(prefix))
                yield break;

            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Boot.unity");
            host = UnityEngine.Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None)
                .Single(b => b.Launcher != null);
            host.Store = null;
            host.GetComponent<NetworkManager>().NetworkConfig.EnableSceneManagement = false;
            host.GetComponent<NetworkManager>().NetworkConfig.ForceSamePrefabs = false;
            Assert.That(host.Launcher.HostLan(), Is.True);

            var until = Time.realtimeSinceStartup + 15f;
            while ((host.Launcher.Lobby == null || host.Launcher.Lobby.Coordinator == null) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.That(host.Launcher.Lobby, Is.Not.Null);

            for (var i = 0; i < 30; i++) yield return null;

            var outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
            Directory.CreateDirectory(outDir);

            var cam = SceneManager.GetActiveScene().GetRootGameObjects()
                .Select(g => g.GetComponent<Camera>()).First(c => c != null);
            var rig = host.Launcher.Lobby.GetComponentInChildren<CameraRig>();
            Assert.That(rig, Is.Not.Null);

            // 1. Default close view + FPS sample.
            var statsClose = new FrameStats(256);
            for (var i = 0; i < 120; i++)
            {
                yield return null;
                if (Time.unscaledDeltaTime > 0f) statsClose.Add(Time.unscaledDeltaTime);
            }
            var closeSummary = statsClose.Summarize();
            CaptureCamera(cam, Path.Combine(outDir, $"{prefix}_close.png"));

            // 2. Max zoom-out (5.5x) through glass front + FPS sample.
            rig.Zoom(-100f);
            for (var i = 0; i < 15; i++) yield return null;
            Debug.Log($"[SB88] Max zoomed camera pos={cam.transform.position}, rot={cam.transform.eulerAngles}, dist={rig.Distance:F2}");

            var statsZoom = new FrameStats(256);
            for (var i = 0; i < 120; i++)
            {
                yield return null;
                if (Time.unscaledDeltaTime > 0f) statsZoom.Add(Time.unscaledDeltaTime);
            }
            var zoomSummary = statsZoom.Summarize();
            CaptureCamera(cam, Path.Combine(outDir, $"{prefix}_zoomed_out.png"));

            // 3. Lower-pitch wide shot at max 5.5x zoom showing STAR CATCHER + full GAME ZONE neon sign + arcade.
            rig.Orbit(new Vector2(45f, 220f));
            for (var i = 0; i < 10; i++) yield return null;
            CaptureCamera(cam, Path.Combine(outDir, $"{prefix}_wide_neon.png"));

            // 4. Arcade overview & prize counter showcase shots (detached overview camera so Deoccluder does not clip).
            var prevBrain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            if (prevBrain != null) prevBrain.enabled = false;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 13.5f, -44f), Quaternion.LookRotation(new Vector3(0f, 8.5f, 4f) - new Vector3(0f, 13.5f, -44f)));
            CaptureCamera(cam, Path.Combine(outDir, $"{prefix}_arcade_overview.png"));

            cam.transform.SetPositionAndRotation(new Vector3(-1f, 7.5f, -31f), Quaternion.LookRotation(new Vector3(19.5f, 1.5f, -14.5f) - new Vector3(-1f, 7.5f, -31f)));
            CaptureCamera(cam, Path.Combine(outDir, $"{prefix}_prize_counter.png"));
            if (prevBrain != null) prevBrain.enabled = true;

            var report = string.Format(CultureInfo.InvariantCulture,
                "prefix={0}\ngraphics={1}\nclose_median_fps={2:F1}\nclose_p95_ms={3:F2}\nzoom_median_fps={4:F1}\nzoom_p95_ms={5:F2}\n",
                prefix, SystemInfo.graphicsDeviceName,
                closeSummary.MedianFps, closeSummary.P95Milliseconds,
                zoomSummary.MedianFps, zoomSummary.P95Milliseconds);
            File.WriteAllText(Path.Combine(outDir, $"{prefix}_fps.txt"), report);
            Debug.Log($"[SB88] {report.Replace('\n', ' ')}");
        }

        private static void CaptureCamera(Camera cam, string path)
        {
            const int width = 1280, height = 720;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
#endif
