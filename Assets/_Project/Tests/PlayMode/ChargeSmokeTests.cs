#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.Match;
using SquishyBump.Net.Sync;
using SquishyBump.Physics;
using SquishyBump.Presentation;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using SessionState = SquishyBump.Core.SessionState;

namespace SquishyBump.Tests.PlayMode
{
    /// <summary>D142: a Light smokes while its dash charges, on the host and on a client; no other class does.</summary>
    public sealed class ChargeSmokeTests
    {
        private GameplayBootstrap app, client;
        private GameObject root;

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{path}.asset");
        private static PresentationProfile Profile => Load<PresentationProfile>("Presentation/PresentationProfile");
        private static MatchSetup Setup => Load<MatchSetup>("MatchSetup");
        private static GameObject Prefab(string className) =>
            Setup.Roster.First(p => p.GetComponent<PlayerMotor>().Class.name == className);
        private static ParticleSystem Smoke(Component owner) =>
            owner.GetComponentsInChildren<ParticleSystem>().Single(p => p.name == "Charge smoke");

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            if (client != null) { client.Session.Leave(); Object.Destroy(client.gameObject); }
            if (root != null) Object.Destroy(root);
            if (app == null) yield break;
            app.Session.Leave();
            Object.Destroy(app.gameObject);
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/MainMenu.unity");
        }

        private RollVisual Decoy(string className, Vector3 at, EffectsDirector effects)
        {
            var go = Object.Instantiate(Prefab(className), at, Quaternion.identity, root.transform);
            go.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            var visual = go.GetComponentInChildren<RollVisual>();
            effects.Listen(visual);
            return visual;
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Charge_SmokesBehindTheAim_UntilReleasedOrKnockedOut()
        {
            root = new GameObject("charge smoke");
            var effects = root.AddComponent<EffectsDirector>();
            effects.Configure(Profile);
            var visual = Decoy("Light", Vector3.zero, effects);
            var smoke = Smoke(effects);
            yield return Frames(3);
            Assert.That(smoke.particleCount, Is.Zero, "idle");

            visual.SetCharging(0f, 90f);
            yield return Frames(2);
            Assert.That(smoke.particleCount, Is.GreaterThanOrEqualTo(2), "from the first frame of the charge");
            var puffs = new ParticleSystem.Particle[8];
            var live = smoke.GetParticles(puffs);
            Assert.That(puffs.Take(live).All(p => p.position.x < 0f && p.velocity.x < 0f), Is.True, "aim +X kicks smoke to -X");

            visual.SetCharging(-1f);
            smoke.Clear();
            yield return Frames(10);
            Assert.That(smoke.particleCount, Is.Zero, "released or cancelled");

            visual.SetCharging(0.5f, 90f);
            visual.transform.parent.gameObject.SetActive(false);
            visual.transform.parent.gameObject.SetActive(true);
            yield return Frames(10);
            Assert.That(smoke.particleCount, Is.Zero, "knocked out, then back");
        }

        [Test]
        public void HoldingDash_ChargesOnlyALight([Values("Light", "Normal", "Heavy")] string className)
        {
            root = Object.Instantiate(Prefab(className), Vector3.up * 50f, Quaternion.identity);
            var motor = root.GetComponent<PlayerMotor>();
            for (uint i = 1; i < 10; i++) motor.Step(new InputCommand(i, Vector2.zero, false, true, 0f), Time.fixedDeltaTime);
            Assert.That(motor.DashChargeProgress >= 0f, Is.EqualTo(className == "Light"));
        }

        [TestCase(0f, 0f, 90f, 90f)]
        [TestCase(1f, 0f, 90f, 180f)]
        [TestCase(0f, -1f, 0f, 180f)]
        public void AimYaw_IsTheSteeringOrStraightAhead(float x, float y, float yaw, float expected) =>
            Assert.That(Mathf.DeltaAngle(new InputCommand(1, new Vector2(x, y), false, true, yaw).AimYaw, expected), Is.Zero.Within(0.01f));

        private static IEnumerator WaitFor(Func<bool> ready, float seconds = 30f)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(ready(), Is.True);
        }

        private IEnumerator Boot()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Boot.unity");
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).Single(b => b.Launcher != null);
            app.Store = null; app.Saved.Bindings = ""; app.Settings.Rule = MatchRule.Rank; app.Saved.TutorialCompleted = true;
        }

        [UnityTest]
        public IEnumerator Host_OnlyLightBotsSmoke()
        {
            yield return Boot();
            app.Launcher.StartSinglePlayer(1, 913);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Time.timeScale = 3f;
            yield return WaitFor(() => match.Fighters.Any(f => f.Visual.Charge >= 0f));
            Assert.That(match.Fighters.Where(f => f.Visual.Charge >= 0f).Select(f => f.Motor.Class.name), Is.All.EqualTo("Light"));
            yield return WaitFor(() => Smoke(match).particleCount > 0, 2f);
        }

        [UnityTest]
        public IEnumerator Client_SnapshotCharge_SmokesAndStops()
        {
            yield return Boot();
            var network = app.GetComponent<NetworkManager>().NetworkConfig;
            network.EnableSceneManagement = network.ForceSamePrefabs = false;
            Assert.That(app.Session.Host(SessionMode.Lan), Is.True);
            client = new GameObject("D142 loopback client").AddComponent<GameplayBootstrap>();
            Object.DontDestroyOnLoad(client.gameObject);
            network = client.GetComponent<NetworkManager>().NetworkConfig;
            network.EnableSceneManagement = network.ForceSamePrefabs = false;
            Assert.That(client.Session.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => client.Session.State == SessionState.Joined);

            root = new GameObject("D142 client match");
            root.SetActive(false);
            var match = root.AddComponent<MatchHost>();
            match.Configure(client, Load<BalanceProfile>("Balance/BalanceProfile"), null, null, null, new[] { Prefab("Light") }, 2, false);
            match.AttachEffects(Profile);
            root.SetActive(true);
            yield return WaitFor(() => match.ClientView != null);
            uint tick = 100;
            void Send(byte charge) => app.Sync.BroadcastSnapshot(new WorldSnapshot(tick += 2, 1, new[]
                { new FighterSnapshot(0, 0, Vector3.up * 0.45f, Vector3.zero, 3, 0, 0, dashCharge: charge, dashCharges: 1) }));

            yield return WaitFor(() => { Send(1); return Smoke(match).particleCount > 0; }, 5f);
            var visual = match.ClientView.Views[0].GetComponentInChildren<RollVisual>();
            Assert.That(visual.Charge, Is.Zero);
            yield return WaitFor(() => { Send(0); return visual.Charge < 0f; }, 5f);
        }

        // Set SB_CAPTURE to a folder to look at the smoke from the gameplay camera; skipped otherwise.
        [UnityTest]
        public IEnumerator Capture([Values(1, 2, 3, 4, 5)] int level)
        {
            var folder = Environment.GetEnvironmentVariable("SB_CAPTURE");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("SB_CAPTURE not set");
            yield return Boot();
            app.Launcher.StartSinglePlayer(level, 913);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Time.timeScale = 4f;
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing);
            Time.timeScale = 1f;
            root = new GameObject("decoys");
            var effects = match.GetComponent<EffectsDirector>();
            var scale = Load<LevelDefinition>($"Levels/L{level}").FighterVisualScale;
            if (scale <= 0f) scale = 1f;
            var camera = Camera.main;
            var player = match.Fighters[0].Motor.transform.position;
            var away = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, away);
            var yaw = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
            // Left: seen from behind. Middle: aimed across. Right: aimed at the camera, as its target sees it.
            var visuals = new[] { -2.2f, 0f, 2.2f }.Select(x => Decoy("Light", new Vector3(player.x, player.y - (match.Fighters[0].Motor.Class.Radius - 0.45f) * scale, player.z) + away * 2f + right * x, effects)).ToArray();
            var aims = new[] { yaw, yaw + 90f, yaw + 180f };
            foreach (var v in visuals) v.SetVisualScale(scale);
            Time.captureDeltaTime = 1f / 60f;
            yield return Frames(2);
            var start = Time.time;
            var next = 0;
            var marks = new[] { 0.3f, 1f };
            while (next < marks.Length)
            {
                var charge = Mathf.Clamp01((Time.time - start) / 0.6f);
                for (var i = 0; i < visuals.Length; i++) visuals[i].SetCharging(charge, aims[i]);
                yield return null;
                // Batch mode draws no frames by itself, and a particle system draws only after a camera has seen it once.
                Save(camera, charge < marks[next] ? null : $"{folder}/smoke-L{level}-{marks[next] * 100f:0}.png");
                if (charge < marks[next]) continue;
                next++;
            }
        }

        private static void Save(Camera camera, string path)
        {
            var target = new RenderTexture(1280, 720, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            if (path != null)
            {
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.Destroy(image);
            }
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.Destroy(target);
        }
    }
}
#endif
