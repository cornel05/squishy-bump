using System.Collections;
using System.IO;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Hazards;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class ArenaCrumbleTests
    {
        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{path}.asset");

        [UnityTest]
        public IEnumerator AllDrops_LeaveOnlyTheCentreFloor([Values(2, 3, 4, 5)] int number)
        {
            SceneManager.LoadScene($"L{number}");
            yield return null;
            var level = Load<LevelDefinition>($"Levels/L{number}");
            var balance = Load<BalanceProfile>("Balance/BalanceProfile");
            var radius = level.ArenaRadiusMeters;
            Assert.That(level.CrumbleSeconds, Is.Not.Empty);
            var drop = ArenaCrumble.Create(SceneManager.GetActiveScene(), balance,
                Load<HazardProfile>("Hazards/HazardProfile"), Vector3.zero, radius, level.CrumbleSeconds);
            yield return null;
            yield return new WaitForFixedUpdate();
            var remaining = drop.RadiusAfterWarned(balance.TimeLimitSeconds);
            Assert.That(remaining, Is.GreaterThan(level.GoldenCentreRingRadius));
            Assert.That(HasFloor((remaining + radius) * 0.5f, 37f), Is.True, "outer floor before the drops");

            var dt = Time.fixedDeltaTime;
            var last = Mathf.RoundToInt(level.CrumbleSeconds[level.CrumbleSeconds.Count - 1] / dt);
            drop.StepOnHost(last, (uint)last, dt);
            drop.StepOnHost(last + 1, (uint)last + 1, dt);
            yield return new WaitForSeconds(0.2f);
            Capture($"L{number}-falling", radius);
            yield return new WaitForSeconds(3.3f);
            Capture($"L{number}-after", radius);

            for (var angle = 7f; angle < 360f; angle += 30f)
                Assert.That(HasFloor(remaining + 1.5f, angle), Is.False, $"floor left at {angle}°");
            Assert.That(HasFloor(1f, 37f), Is.True, "centre floor");
            // The look must match: no floor-level art left wider than the floor (L2's wooden top was).
            foreach (var art in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var bounds = art.bounds;
                if (!art.enabled || art.forceRenderingOff || Mathf.Abs(bounds.max.y) > 0.1f ||
                    new Vector2(bounds.center.x, bounds.center.z).magnitude > 1f ||
                    !art.TryGetComponent<MeshFilter>(out var filter)) continue;
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var at = art.transform.TransformPoint(vertex);
                    Assert.That(new Vector2(at.x, at.z).magnitude, Is.LessThan(remaining + 0.1f), $"{art.name} still wide");
                }
            }
        }

        [UnityTest]
        public IEnumerator PushersOverFallenRing_FallAndStopWorking()
        {
            SceneManager.LoadScene("L2");
            yield return null;
            var level = Load<LevelDefinition>("Levels/L2");
            var balance = Load<BalanceProfile>("Balance/BalanceProfile");
            var drop = ArenaCrumble.Create(SceneManager.GetActiveScene(), balance,
                Load<HazardProfile>("Hazards/HazardProfile"), Vector3.zero, level.ArenaRadiusMeters, level.CrumbleSeconds);
            var pushers = Object.FindFirstObjectByType<PusherBlocks>();
            yield return null;
            var dt = Time.fixedDeltaTime;
            var first = Mathf.RoundToInt(level.CrumbleSeconds[0] / dt);
            pushers.StepOnHost(first - 600, (uint)(first - 600), dt);
            drop.StepOnHost(first, (uint)first, dt);
            yield return new WaitForSeconds(balance.RingDropWarningSeconds + 0.5f);

            // Host steps and client snapshots must both leave the fallen blocks alone.
            for (var tick = first + 200; tick < first + 1200; tick++) pushers.StepOnHost(tick, (uint)tick, dt);
            pushers.ApplyDeparture(0, first + 1200);
            pushers.ShowAt((first + 1260) * dt);
            var warnings = new System.Collections.Generic.List<BotHazardWarning>();
            pushers.CollectBotWarnings(warnings, first + 1200, dt);

            Assert.That(warnings, Is.Empty);
            for (var i = 0; i < pushers.Count; i++)
            {
                Assert.That(pushers.GetBlockCollider(i).enabled, Is.False, $"pusher {i} collider");
                Assert.That(pushers.IsMoving(i), Is.False, $"pusher {i} moving");
            }
            yield return new WaitForSeconds(3f);
            foreach (var art in pushers.GetComponentsInChildren<Renderer>())
                Assert.That(art.enabled && art.bounds.max.y > -1f, Is.False, $"{art.name} still in the air");
            foreach (var art in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (art.name.StartsWith("Pusher") && art.enabled)
                    Assert.That(art.bounds.max.y, Is.LessThan(-1f), $"{art.name} still in the air");
        }

        private static bool HasFloor(float radius, float degrees)
        {
            var at = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward * radius;
            foreach (var hit in UnityEngine.Physics.RaycastAll(at + Vector3.up * 0.3f, Vector3.down, 0.6f,
                         UnityEngine.Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<PusherBlocks>() == null) return true;
            return false;
        }

        // Set SB_CAPTURE to a folder to look at the result; off otherwise.
        private static void Capture(string name, float radius)
        {
            var folder = System.Environment.GetEnvironmentVariable("SB_CAPTURE");
            if (string.IsNullOrEmpty(folder)) return;
            var camera = new GameObject("capture").AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, radius * 1.3f, -radius * 2.1f);
            camera.transform.LookAt(Vector3.zero);
            camera.fieldOfView = 50f;
            var target = new RenderTexture(1000, 750, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1000, 750, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1000, 750), 0, 0);
            File.WriteAllBytes($"{folder}/{name}.png", image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.Destroy(camera.gameObject);
            target.Release();
        }
    }
}
