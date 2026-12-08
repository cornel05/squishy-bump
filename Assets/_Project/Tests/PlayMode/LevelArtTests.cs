using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Hazards;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class LevelArtTests
    {
        private const string Root = "Assets/_Project";
        private GameplayBootstrap app;

        [UnityTest]
        public IEnumerator L1_GardenPool_KeepsWaterFloatsAndPalmAnimationInBounds()
        {
            yield return SceneManager.LoadSceneAsync("L1", LoadSceneMode.Single);
            yield return null;
            var sky = RenderSettings.skybox;
            Assert.That(sky.shader.name, Is.EqualTo("SquishyBump/Garden Sky"));
            Assert.That(sky.shader.isSupported, Is.True);
            Assert.That(sky.GetTexture("_CloudMap"), Is.Not.Null);
            Assert.That(sky.GetTexture("_SunMap"), Is.Not.Null);
            var art = GameObject.Find("Creative L1 Art").transform;
            var garden = art.Find("Garden Backdrop");
            Assert.That(garden, Is.Not.Null);
            Assert.That(garden.Find("Grass lawn"), Is.Not.Null);
            Assert.That(garden.Find("Paved pool deck"), Is.Null);
            var seating = garden.Find("Poolside seating");
            Assert.That(seating.Find("Parasol canopy"), Is.Not.Null);
            var lawn = garden.Find("Grass lawn");
            var lawnRenderer = lawn.Find("East lawn").GetComponent<Renderer>();
            Assert.That(lawnRenderer.sharedMaterial.shader.name, Is.EqualTo("SquishyBump/Garden Grass"));
            Assert.That(lawnRenderer.sharedMaterial.shader.isSupported, Is.True);
            var grassTexture = lawnRenderer.sharedMaterial.GetTexture("_GrassMap") as Texture2D;
            Assert.That(grassTexture, Is.Not.Null);
            Assert.That(grassTexture.width, Is.EqualTo(1024));
            Assert.That(grassTexture.mipmapCount, Is.GreaterThan(1));
            Assert.That(garden.Find("Planted border 0/Grass tuft 0").GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
            var lawnTop = lawnRenderer.bounds.max.y;
            Assert.That(seating.position.y, Is.EqualTo(lawnTop).Within(0.01f));
            Assert.That(garden.Cast<Transform>().Count(t => t.name.StartsWith("Planted border ")), Is.EqualTo(4));
            Assert.That(garden.Cast<Transform>().Count(t => t.name.StartsWith("Garden fence ")), Is.EqualTo(4));
            Assert.That(garden.GetComponentsInChildren<Collider>(), Is.Empty);

            var water = art.Find("Water").GetComponent<Renderer>().bounds;
            Assert.That(water.size.x, Is.EqualTo(43.61233f).Within(0.02f));
            Assert.That(water.size.z, Is.EqualTo(54f).Within(0.02f));
            var rim = garden.Find("Low pool rim");
            foreach (Transform side in rim)
                Assert.That(side.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y), Is.GreaterThan(RingDrop.SubmergedWaterY));
            var rimTop = rim.Find("Pool side 0/Soft top lip").GetComponent<Renderer>().bounds.max.y;
            Assert.That(rimTop, Is.GreaterThan(RingDrop.SubmergedWaterY));
            foreach (var side in rim.Cast<Transform>().Where(t => t.name.StartsWith("Pool side ")))
            {
                var body = side.Find("Pool wall").GetComponent<Renderer>().bounds;
                var lip = side.Find("Soft top lip").GetComponent<Renderer>().bounds;
                Assert.That(lawnTop, Is.GreaterThanOrEqualTo(lip.min.y));
                Assert.That(lawnTop, Is.EqualTo(body.max.y).Within(0.03f));
            }

            var floats = art.Find("CreativeFloats");
            Assert.That(floats.childCount, Is.EqualTo(10));
            Assert.That(floats.GetComponentsInChildren<Collider>(), Is.Empty);
            var floatBounds = new System.Collections.Generic.List<Bounds>();
            foreach (Transform item in floats)
            {
                var renderers = item.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Assert.That(new Vector2(bounds.center.x, bounds.center.z).magnitude, Is.EqualTo(16f).Within(0.5f));
                bounds.Expand(new Vector3(0.5f, 0f, 0.5f));
                Assert.That(bounds.min.x, Is.GreaterThan(water.min.x));
                Assert.That(bounds.max.x, Is.LessThan(water.max.x));
                Assert.That(bounds.min.z, Is.GreaterThan(water.min.z));
                Assert.That(bounds.max.z, Is.LessThan(water.max.z));
                Assert.That(bounds.ClosestPoint(new Vector3(0f, bounds.center.y, 0f)).magnitude, Is.GreaterThan(12f));
                Assert.That(floatBounds.Any(other => other.Intersects(bounds)), Is.False);
                floatBounds.Add(bounds);
            }

            CaptureGarden("map1-garden-overview.png", new Vector3(51f, 49f, -54f), Vector3.zero);
            CaptureGarden("map1-garden-sky.png", new Vector3(26f, 7.5f, -25f), new Vector3(-12f, 8.5f, 17f));
            var sunDirection = (Vector3)sky.GetVector("_SunDirection");
            var sunHeading = Vector3.ProjectOnPlane(sunDirection, Vector3.up).normalized;
            var sunCamera = -sunHeading * 44f + Vector3.up * 8f;
            CaptureGarden("map1-garden-sun.png", sunCamera, sunCamera + sunHeading * 60f + Vector3.up * 25f, 76f);
            CaptureGarden("map1-garden-grass-close.png", new Vector3(27f, 5.8f, -17f), new Vector3(22f, 1.3f, -7f));
            var ring = Object.FindFirstObjectByType<RingDrop>();
            var band = ring.transform.Find("Band 0");
            var trunk = band.Find("Low Poly Palm Tree");
            var canopy = band.Find("Low Poly Palm Tree.001");
            var startTrunk = trunk.rotation;
            var startCanopy = canopy.rotation;
            ring.StepOnHost(2700, 2700, 1f / 60f);
            Assert.That(trunk.GetComponentInChildren<Collider>().enabled, Is.False);
            yield return WaitFor(() => Quaternion.Angle(startTrunk, trunk.rotation) >= 32f, 4f);
            Assert.That(trunk.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(Quaternion.Angle(trunk.rotation * Quaternion.Inverse(startTrunk),
                canopy.rotation * Quaternion.Inverse(startCanopy)), Is.LessThan(0.1f));
            var firstFall = Vector3.ProjectOnPlane(trunk.rotation * Quaternion.Inverse(startTrunk) * Vector3.up, Vector3.up);
            var focus = trunk.GetComponent<Renderer>().bounds.center;
            CaptureGarden("map1-garden-palm-fall.png", focus + new Vector3(9f, 6f, -10f), focus + Vector3.up * 0.8f);
            yield return WaitFor(() => !trunk.GetComponent<Renderer>().enabled, 4f);
            Assert.That(canopy.GetComponent<Renderer>().enabled, Is.False);

            var secondTrunk = ring.transform.Find("Band 1/Low Poly Palm Tree.002");
            var secondStart = secondTrunk.rotation;
            ring.StepOnHost(4500, 4500, 1f / 60f);
            yield return WaitFor(() => Quaternion.Angle(secondStart, secondTrunk.rotation) >= 32f, 4f);
            var secondFall = Vector3.ProjectOnPlane(secondTrunk.rotation * Quaternion.Inverse(secondStart) * Vector3.up, Vector3.up);
            Assert.That(Vector3.Angle(firstFall, secondFall), Is.GreaterThan(30f));
        }

        private static void CaptureGarden(string fileName, Vector3 position, Vector3 target, float? fieldOfView = null)
        {
            var folder = Environment.GetEnvironmentVariable("SQUISHY_MAP1_CAPTURE_DIR");
            if (string.IsNullOrEmpty(folder)) return;

            var camera = Camera.main;
            var oldPosition = camera.transform.position;
            var oldRotation = camera.transform.rotation;
            var oldTarget = camera.targetTexture;
            var oldFieldOfView = camera.fieldOfView;
            var oldActive = RenderTexture.active;
            var renderTarget = RenderTexture.GetTemporary(1600, 900, 24);
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
                camera.targetTexture = renderTarget;
                camera.fieldOfView = fieldOfView ?? oldFieldOfView;
                camera.Render();
                RenderTexture.active = renderTarget;
                image.ReadPixels(new Rect(0f, 0f, 1600f, 900f), 0, 0);
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, fileName), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget;
                camera.fieldOfView = oldFieldOfView;
                camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(renderTarget);
                Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator L5_ArtGapsDisableCollidersAndStayDeterministicAcrossLoads()
        {
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            yield return null;
            var ice = Object.FindFirstObjectByType<IceTiles>();
            var binder = Object.FindFirstObjectByType<LevelArtBinder>();
            var holes = Enumerable.Range(0, ice.TileCount).Where(ice.IsPermanentHole).ToArray();
            Assert.That(holes, Is.Not.Empty);
            Assert.That(holes.Length, Is.EqualTo(ice.TileCount - binder.MatchedIceCarrierCount));
            foreach (var i in holes) Assert.That(ice.TileCollider(i).enabled, Is.False);

            var bounds = Object.FindFirstObjectByType<SquishyBump.Match.TrainingRingBounds>();
            var hole = holes.First(i => new Vector2(ice.TileCenter(i).x, ice.TileCenter(i).z).magnitude < bounds.OuterRadius);
            var falling = new GameObject("Falling through an art gap");
            var body = falling.AddComponent<Rigidbody>();
            falling.AddComponent<SphereCollider>().radius = 0.15f;
            body.position = ice.TileCenter(hole) + Vector3.up;
            SquishyBump.Match.RingOutReason? ringOut = null;
            bounds.RingOut += (_, _, reason) => ringOut = reason;
            for (uint tick = 1; tick < 150 && !ringOut.HasValue; tick++)
            {
                yield return new WaitForFixedUpdate();
                bounds.SampleOnHost(0, tick, body.position);
            }
            Assert.That(ringOut, Is.EqualTo(SquishyBump.Match.RingOutReason.BelowKillPlane));

            ice.SetSeed(27);
            Assert.That(Enumerable.Range(0, ice.TileCount).Where(ice.IsPermanentHole), Is.EqualTo(holes));
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            yield return null;
            ice = Object.FindFirstObjectByType<IceTiles>();
            Assert.That(Enumerable.Range(0, ice.TileCount).Where(ice.IsPermanentHole), Is.EqualTo(holes));
            foreach (var i in holes)
                ice.ApplyEvent(new SquishyBump.Core.HazardEvent(1, 0, SquishyBump.Core.HazardEventKind.IceTileSolid, i), 0);
            ice.ShowAt(10f);
            foreach (var i in holes) Assert.That(ice.TileCollider(i).enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator L5_CollidersFollowBricks_AndTheFrameDoesNotOverlap()
        {
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            yield return null;
            UnityEngine.Physics.SyncTransforms();
            var ice = Object.FindFirstObjectByType<IceTiles>();
            Assert.That(ice.TileCount, Is.EqualTo(169));
            Assert.That(ice.Field.SolidConnected(), Is.True, "Waves only drop tiles from a one-piece floor.");

            var bricks = ice.GetComponentsInChildren<Renderer>().Where(b => b.name.StartsWith("Brick2x")).ToArray();
            Assert.That(bricks, Has.Length.EqualTo(150), "84 authored, 46 frame, 20 filled edge notches");
            for (var a = 0; a < bricks.Length; a++)
            for (var b = a + 1; b < bricks.Length; b++)
            {
                var d = bricks[a].bounds.center - bricks[b].bounds.center;
                var side = bricks[a].bounds.size.x * 0.9f;
                Assert.That(Mathf.Abs(d.x) > side || Mathf.Abs(d.z) > side, Is.True, $"{bricks[a].name} over {bricks[b].name}");
            }
            var arena = Object.FindFirstObjectByType<SquishyBump.Match.TrainingRingBounds>();
            Assert.That(bricks.All(b => !arena.IsRingOut(b.bounds.center + Vector3.up)), Is.True);
            foreach (var brick in bricks)
            {
                var carrier = brick.transform.parent.parent.GetComponent<Collider>();
                var above = new Vector3(brick.bounds.center.x, 1f, brick.bounds.center.z);
                Assert.That(carrier.Raycast(new Ray(above, Vector3.down), out _, 2f), Is.True, brick.name);
            }

            var gaps = 0;
            for (var i = 0; i < ice.TileCount; i++)
            {
                if (ice.IsPermanentHole(i)) continue;
                for (var x = -0.8f; x <= 0.8f; x += 0.2f)
                for (var z = -0.8f; z <= 0.8f; z += 0.2f)
                {
                    var p = ice.TileCenter(i) + new Vector3(x, 0f, z);
                    if (bricks.Any(b => Mathf.Abs(p.x - b.bounds.center.x) <= b.bounds.extents.x + 0.01f &&
                                        Mathf.Abs(p.z - b.bounds.center.z) <= b.bounds.extents.z + 0.01f)) continue;
                    gaps++;
                    Assert.That(UnityEngine.Physics.Raycast(p + Vector3.up, Vector3.down, 2f), Is.False, $"floor in art gap at {p}");
                }
            }
            Assert.That(gaps, Is.GreaterThan(0), "L5 art has gaps inside matched cells.");
        }

        [UnityTest]
        public IEnumerator L5_WestAirAndEastFire_UseAuthoredCannonMouths()
        {
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            var cannons = Object.FindFirstObjectByType<Cannons>();
            Assert.That(cannons.Count, Is.EqualTo(6), "four mounts plus a gust nozzle on each fire mount");
            Assert.That(cannons.Kind(0), Is.EqualTo(CannonKind.Air));
            Assert.That(cannons.Kind(1), Is.EqualTo(CannonKind.Fire));
            Assert.That(Enumerable.Range(0, 4).Select(cannons.Mouth).Distinct().Count(), Is.EqualTo(4));
            AssertGustsCrossRing(cannons, 10.6f);
            var pillars = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "Cannon pillar").ToArray();
            Assert.That(pillars, Has.Length.EqualTo(4));
            Assert.That(pillars.All(t => t.GetComponent<Collider>() == null), Is.True);
            for (var i = 0; i < 4; i++)
            {
                var muzzle = cannons.Muzzle(i);
                Assert.That(new Vector2(muzzle.x, muzzle.z).magnitude, Is.InRange(10f, 12.5f), "just outside the board");
                var model = cannons.Mouth(i).parent.GetComponent<Renderer>();
                Assert.That(model.bounds.size.y, Is.EqualTo(3f).Within(0.6f));
            }
            for (var i = 0; i < cannons.Count; i++)
            {
                Assert.That(cannons.Mouth(i), Is.Not.Null);
                Assert.That(cannons.Mouth(i).name, Is.EqualTo("Cannon mouth"));
                Assert.That(cannons.Muzzle(i), Is.EqualTo(cannons.Mouth(i).position));
            }
            Assert.That(cannons.Muzzle(0).x, Is.LessThan(0f));
            Assert.That(cannons.Muzzle(1).x, Is.GreaterThan(0f));
        }

        private static void AssertGustsCrossRing(Cannons cannons, float arenaRadius)
        {
            var hints = new System.Collections.Generic.List<SquishyBump.Core.BotHazardWarning>();
            var dt = Time.fixedDeltaTime;
            for (var i = 0; i < cannons.Count; i++)
                if (cannons.Kind(i) == CannonKind.Air) cannons.ApplyAim(i, Vector3.zero, 100);
            cannons.CollectBotWarnings(hints, 99, dt);
            Assert.That(hints, Is.Not.Empty);
            // Cone hints carry their half angle in Size.y; blast hints do not.
            foreach (var hint in hints.Where(h => h.Size.y > 0f))
                Assert.That(hint.Size.x, Is.GreaterThanOrEqualTo(2f * arenaRadius));
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            if (app != null)
            {
                app.Session.Leave();
                Object.Destroy(app.gameObject);
            }
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/MainMenu.unity", LoadSceneMode.Single);
        }

        [UnityTest]
        public IEnumerator Level_WithCreativeArt_SpawnsFightersAndBindsVisuals([Values(1, 2, 3, 4, 5)] int level)
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None)
                .First(b => b.gameObject.scene.name == "DontDestroyOnLoad" && b.Launcher != null);
            app.Store = new LocalSave(System.IO.Path.Combine(Application.temporaryCachePath, "sb-tests"));

            app.Saved.TutorialCompleted = true;

            app.Launcher.StartSinglePlayer(level);
            var sceneName = $"L{level}";
            yield return WaitFor(() =>
                SceneManager.GetActiveScene().name == sceneName &&
                app.Launcher.Match != null &&
                app.Launcher.Match.Started &&
                app.Launcher.Match.Fighters.Count == 6);
            yield return null;
            for (var i = 0; i < 3; i++) yield return new WaitForFixedUpdate();

            var scene = SceneManager.GetActiveScene();
            Assert.That(scene.name, Is.EqualTo(sceneName));
            Assert.That(app.Launcher.Match.Fighters, Has.Count.EqualTo(6));
            Assert.That(app.Launcher.Match.Fighters.All(f => f.Motor.transform.position.y > 0f), Is.True,
                $"L{level} fighters should stand above y = 0.");

            var artRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == $"Creative L{level} Art");
            Assert.That(artRoot, Is.Not.Null, $"L{level} missing Creative L{level} Art.");
            Assert.That(artRoot.GetComponentsInChildren<Camera>(true).Any(c => c.enabled), Is.False);
            Assert.That(artRoot.GetComponentsInChildren<Light>(true).Any(l => l.enabled), Is.False);
            Assert.That(artRoot.GetComponentsInChildren<AudioListener>(true).Any(a => a.enabled), Is.False);
            Assert.That(artRoot.GetComponentsInChildren<Collider>(true).Any(c => c.enabled), Is.False);

            var visibleRenderers = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Renderer>(false))
                .Where(r => r.enabled && !r.forceRenderingOff)
                .ToArray();
            Assert.That(visibleRenderers, Is.Not.Empty);
            Assert.That(visibleRenderers.All(r => r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m != null)),
                Is.True, $"L{level} has an enabled renderer with a missing material: " + string.Join("; ",
                    visibleRenderers.Where(r => r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m => m == null))
                        .Select(r => string.Join("/", r.GetComponentsInParent<Transform>(true).Reverse().Select(t => t.name)))));

            if (level == 4)
            {
                var arenaWater = scene.GetRootGameObjects().Single(g => g.name == "Water");
                var surface = arenaWater.GetComponent<MeshRenderer>();
                Assert.That(surface.enabled, Is.True);
                Assert.That(surface.sharedMaterial.name, Is.EqualTo("PreviewWater"));
                Assert.That(surface.bounds.max.y, Is.LessThan(0f));
                Assert.That(arenaWater.GetComponentsInChildren<Collider>(true), Is.Empty,
                    "Water is decorative and must let fighters fall through.");
                var globe = scene.GetRootGameObjects().Single(g => g.name == "Snow Globe");
                Assert.That(globe.GetComponentsInChildren<Collider>(true), Is.Empty);
                var glass = globe.transform.Find("Glass shell").GetComponent<MeshRenderer>();
                var globeRadius = glass.bounds.extents.x;
                var waterRadius = surface.bounds.extents.x;
                var waterOffset = surface.bounds.max.y - glass.bounds.center.y;
                Assert.That(Mathf.Sqrt(waterRadius * waterRadius + waterOffset * waterOffset), Is.LessThan(globeRadius));
                Assert.That(globe.GetComponentInChildren<ParticleSystem>(), Is.Not.Null);
                var store = scene.GetRootGameObjects().Single(g => g.name == "Winter Toy Store");
                Assert.That(store.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(store.transform.Find("Display tabletop"), Is.Not.Null);
                Assert.That(store.transform.Find("Shop wall 1/Winter window glass"), Is.Not.Null);
                Assert.That(store.transform.Find("Shop wall 1/Window wreath"), Is.Not.Null);
                var tree = store.transform.Find("Christmas display tree");
                Assert.That(tree, Is.Not.Null);
                var ceiling = store.transform.Find("Shop ceiling").GetComponent<Renderer>().bounds.min.y;
                var floor = store.transform.Find("Shop floor").GetComponent<Renderer>().bounds.max.y;
                var treeTop = tree.Find("Gold topper").GetComponent<Renderer>().bounds.max.y;
                Assert.That((ceiling - treeTop) / (ceiling - floor), Is.EqualTo(0.10f).Within(0.015f));
                Assert.That(store.transform.Cast<Transform>().Count(t => t.name.StartsWith("Shop wall ")), Is.EqualTo(4));
            }

            switch (level)
            {
                case 1:
                    var ringDrop = Object.FindFirstObjectByType<RingDrop>();
                    Assert.That(ringDrop, Is.Not.Null);
                    Assert.That(ringDrop.BandCount, Is.EqualTo(4));
                    for (var i = 0; i < 4; i++)
                    {
                        var band = ringDrop.transform.Find($"Band {i}");
                        Assert.That(band.GetComponent<MeshRenderer>().enabled, Is.False);
                        Assert.That(band.GetComponent<MeshCollider>().enabled, Is.True);
                        var vong = band.Find($"Vong{i + 1}Pivot/Vong{i + 1}");
                        Assert.That(vong, Is.Not.Null);
                        var vr = vong.GetComponentInChildren<Renderer>(false);
                        Assert.That(vr.enabled, Is.True);
                        Assert.That(vr.sharedMaterial.GetTexture("_BumpMap"), Is.Not.Null, "L1 sand normal map should be assigned.");
                        var sandCol = vr.sharedMaterial.GetColor("_BaseColor");
                        Assert.That(sandCol.r - sandCol.b, Is.GreaterThan(0.2f), "L1 ring should be warm sand, not grey.");
                        Assert.That(vong.GetComponentsInChildren<Collider>(true).Any(c => c.enabled), Is.False);
                    }
                    Assert.That(artRoot.transform.Find("CreativeFloats/PhaoLgbt"), Is.Not.Null);
                    Assert.That(artRoot.transform.Find("Creative_Map1"), Is.Null,
                        "All L1 island props should be reparented to RingDrop bands, leaving no static Creative_Map1.");
                    foreach (var removed in new[] { "Sphere.006", "Cube.001", "Circle.001", "Circle.002", "Circle.003", "Circle.009", "Torus.001" })
                        Assert.That(new[] { artRoot, ringDrop.gameObject }.SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                            .FirstOrDefault(t => t.name == removed), Is.Null, $"L1 leftover {removed} should be removed.");
                    var planks = ringDrop.GetComponentsInChildren<Renderer>(false)
                        .Where(r => r.name.StartsWith("Plane.", StringComparison.Ordinal)).ToArray();
                    Assert.That(planks, Has.Length.EqualTo(10), "L1 should bind 10 wooden planks onto RingDrop bands.");
                    Assert.That(planks.All(p => p.sharedMaterial != null && p.sharedMaterial.GetTexture("_BaseMap") != null), Is.True,
                        "Every L1 wooden plank should use the WoodPlank texture.");
                    var band0 = ringDrop.transform.Find("Band 0");
                    Assert.That(band0.Find("Object_14"), Is.Not.Null, "Outer treasure chest should belong to Band 0.");
                    Assert.That(band0.Find("Box001_Material #25_0"), Is.Not.Null, "Outer shovel should belong to Band 0.");
                    Assert.That(band0.Find("Low Poly Palm Tree"), Is.Not.Null, "Outer palm tree should belong to Band 0.");
                    Assert.That(ringDrop.transform.Find("Band 1/Low Poly Palm Tree.002"), Is.Not.Null, "Second-ring palm tree should belong to Band 1.");
                    var chest = band0.Find("Object_14");
                    var chestBefore = chest.position.y;
                    var bandBefore = band0.position.y;
                    var water = artRoot.transform.Find("Water");
                    Assert.That(water, Is.Not.Null);
                    Assert.That(water.position.y, Is.EqualTo(RingDrop.InitialWaterY).Within(0.01f),
                        "L1 water should start close below the sand surface.");
                    // BalanceProfile ringDropSeconds[0] = 45 s → band 0 drops at playing tick 2700 (60 Hz).
                    ringDrop.StepOnHost(2700, 2700, 1f / 60f);
                    Assert.That(ringDrop.IsDropped(0), Is.True);
                    yield return WaitFor(() => GameObject.Find("Flood water")?.GetComponent<MeshRenderer>().enabled == true, 2f);
                    yield return WaitFor(() => !chest.GetComponent<MeshRenderer>().enabled, 2f);
                    Assert.That(chest.position.y, Is.LessThan(chestBefore), "Props sink under the wave.");
                    Assert.That(band0.position.y, Is.EqualTo(bandBefore).Within(0.01f), "The floor stays in place.");
                    // BalanceProfile ringDropSeconds[3] = 135 s → all 4 bands dropped at playing tick 8100 (60 Hz).
                    ringDrop.StepOnHost(8100, 8100, 1f / 60f);
                    yield return WaitFor(() => water.position.y > 0.2f, 3f);
                    Assert.That(water.position.y, Is.GreaterThan(0.2f),
                        "L1 water should submerge the entire ring once all bands have dropped.");
                    break;
                case 2:
                    var binder2 = artRoot.GetComponent<LevelArtBinder>();
                    var moving = Object.FindFirstObjectByType<MovingGround>();
                    Assert.That(binder2, Is.Not.Null);
                    Assert.That(binder2.IsBound, Is.True);
                    Assert.That(binder2.BoundObstacleCount, Is.EqualTo(3));
                    Assert.That(moving.Turntable.GetComponent<Renderer>().enabled, Is.False);
                    Assert.That(moving.Ring.GetComponent<Renderer>().enabled, Is.False);
                    Assert.That(moving.Turntable.transform.Find("Cylinder.001"), Is.Not.Null);
                    var ringVisual = moving.Ring.transform.Find("Cylinder");
                    Assert.That(ringVisual, Is.Not.Null);
                    var ringMesh = ringVisual.GetComponent<MeshFilter>().sharedMesh;
                    var minInnerRadius = ringMesh.vertices.Min(v =>
                    {
                        var w = ringVisual.TransformPoint(v);
                        return Mathf.Sqrt(w.x * w.x + w.z * w.z);
                    });
                    Assert.That(minInnerRadius, Is.LessThanOrEqualTo(4.0f), "L2 outer ring visual must meet the 4 m turntable with no circular gap.");
                    Assert.That(moving.Boxes.All(b => b.enabled), Is.True);
                    for (var i = 0; i < 3; i++)
                    {
                        var box = moving.Ring.transform.Find($"Box {i}");
                        Assert.That(box.GetComponent<Renderer>().enabled, Is.False);
                        var art = box.Find($"ObstacleArt_{i}");
                        Assert.That(art, Is.Not.Null);
                        var boxCollider = box.GetComponent<BoxCollider>();
                        var artRenderers = art.GetComponentsInChildren<Renderer>(true);
                        var artBounds = artRenderers[0].bounds;
                        for (var r = 1; r < artRenderers.Length; r++) artBounds.Encapsulate(artRenderers[r].bounds);
                        Assert.That(boxCollider.bounds.min.x, Is.LessThanOrEqualTo(artBounds.min.x + 0.05f));
                        Assert.That(boxCollider.bounds.min.y, Is.LessThanOrEqualTo(artBounds.min.y + 0.05f));
                        Assert.That(boxCollider.bounds.min.z, Is.LessThanOrEqualTo(artBounds.min.z + 0.05f));
                        Assert.That(boxCollider.bounds.max.x, Is.GreaterThanOrEqualTo(artBounds.max.x - 0.05f));
                        Assert.That(boxCollider.bounds.max.y, Is.GreaterThanOrEqualTo(artBounds.max.y - 0.05f));
                        Assert.That(boxCollider.bounds.max.z, Is.GreaterThanOrEqualTo(artBounds.max.z - 0.05f));
                    }
                    break;
                case 3:
                    var floor = GameObject.Find("Cannon Court Floor");
                    Assert.That(floor.GetComponent<Renderer>().enabled, Is.False);
                    var l3FloorCollider = floor.GetComponent<Collider>();
                    Assert.That(l3FloorCollider.enabled, Is.True);
                    var greyDisc = artRoot.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Cylinder.001");
                    Assert.That(greyDisc.bounds.extents.x, Is.EqualTo(12f).Within(0.02f));
                    Assert.That(greyDisc.bounds.extents.z, Is.EqualTo(12f).Within(0.02f));
                    Assert.That(greyDisc.bounds.max.y, Is.EqualTo(l3FloorCollider.bounds.max.y).Within(0.02f));
                    Assert.That(l3FloorCollider.Raycast(new Ray(new Vector3(11.75f, 1f, 0f), Vector3.down),
                        out _, 2f), Is.True, "The grey raised disc supports fighters.");
                    Assert.That(UnityEngine.Physics.Raycast(new Vector3(12.25f, 1f, 0f), Vector3.down, 8f),
                        Is.False, "The lower grey bowl has no supporting collider.");
                    var l3Cannons = Object.FindFirstObjectByType<Cannons>();
                    // 4 fish mounts (fire, air, fire, air) + 1 hidden gust nozzle sharing each fire fish.
                    Assert.That(l3Cannons.Count, Is.EqualTo(6));
                    var mouths = artRoot.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.name == "Cannon mouth").ToArray();
                    Assert.That(mouths, Has.Length.EqualTo(4));
                    for (var i = 0; i < l3Cannons.Count; i++)
                    {
                        var muzzle = l3Cannons.Muzzle(i);
                        Assert.That(mouths.Any(t => Vector3.Distance(t.position, muzzle) < 0.01f), Is.True);
                        Assert.That(new Vector2(muzzle.x, muzzle.z).magnitude, Is.GreaterThan(12f));
                        Assert.That(l3Cannons.Kind(i), Is.EqualTo(i < 4 && i % 2 == 0 ? CannonKind.Fire : CannonKind.Air));
                    }

                    foreach (var mouth in mouths)
                    {
                        var slot = Mathf.Atan2(mouth.position.x, mouth.position.z) * Mathf.Rad2Deg;
                        Assert.That(Mathf.Abs(Mathf.DeltaAngle(slot, Mathf.Round(slot / 90f) * 90f)), Is.LessThan(3f),
                            "Each fish sits in one cross slot of the toy box.");
                    }

                    var nozzles = l3Cannons.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.name.EndsWith("fish nozzle", StringComparison.Ordinal)).ToArray();
                    Assert.That(nozzles, Has.Length.EqualTo(6));
                    Assert.That(nozzles.Count(n => n.gameObject.activeInHierarchy), Is.EqualTo(4));
                    foreach (var nozzle in nozzles)
                    {
                        Assert.That(nozzle.GetComponentsInChildren<Collider>(), Is.Empty);
                        Assert.That(nozzle.GetComponentsInChildren<MeshRenderer>().All(r =>
                            r.sharedMaterial.shader.name == "Universal Render Pipeline/Lit"), Is.True);
                    }

                    for (var tick = 0; tick <= 1260; tick++) // past the second fire mount's first lock
                        l3Cannons.StepOnHost(tick, (uint)tick, 1f / 60f);
                    for (var i = 0; i < l3Cannons.Count; i++)
                    {
                        if (l3Cannons.Kind(i) == CannonKind.Air && l3Cannons.LockedFireTick(i) < 0) continue;
                        Assert.That(l3Cannons.LockedFireTick(i), Is.GreaterThan(0));
                        var aim = l3Cannons.Aim(i);
                        // Air gusts now run to the far rim of the ring, so their aim sits on the edge.
                        Assert.That(new Vector2(aim.x, aim.z).magnitude, Is.LessThanOrEqualTo(12.01f),
                            $"Cannon {i} should aim into the playable disc.");
                    }

                    AssertGustsCrossRing(l3Cannons, 12f);

                    var sphere = artRoot.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Sphere");
                    Assert.That(sphere.enabled, Is.False);
                    break;
                case 4:
                    var binder4 = artRoot.GetComponent<LevelArtBinder>();
                    var ice4 = Object.FindFirstObjectByType<IceTiles>();
                    Assert.That(binder4, Is.Not.Null);
                    Assert.That(binder4.IsBound, Is.True);
                    Assert.That(binder4.BoundTileCount, Is.EqualTo(61));
                    Assert.That(ice4.GetComponentsInChildren<Renderer>(true)
                        .Count(r => r.name == "CreativeIceTile" && r.enabled), Is.EqualTo(61));
                    var snowfield = GameObject.Find("L4 Snowfield");
                    Assert.That(snowfield, Is.Not.Null);
                    Assert.That(snowfield.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
                    Assert.That(snowfield.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(snowfield.GetComponentInChildren<ParticleSystem>().main.maxParticles,
                        Is.InRange(1, 32));
                    break;
                case 5:
                    var binder5 = artRoot.GetComponent<LevelArtBinder>();
                    var ice5 = Object.FindFirstObjectByType<IceTiles>();
                    Assert.That(binder5, Is.Not.Null);
                    Assert.That(binder5.IsBound, Is.True);
                    Assert.That(binder5.BoundTileCount, Is.GreaterThan(0).And.LessThanOrEqualTo(150));
                    Assert.That(ice5.GetComponentsInChildren<Renderer>(true)
                        .Count(r => r.name.StartsWith("Brick2x", StringComparison.Ordinal) && r.enabled),
                        Is.EqualTo(binder5.BoundTileCount));
                    break;
            }
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds = 12f)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for level art setup.");
        }
    }
}
