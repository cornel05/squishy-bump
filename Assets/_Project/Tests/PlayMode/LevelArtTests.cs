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
            var water = art.Find("Water").GetComponent<Renderer>().bounds;
            Assert.That(water.size.x, Is.EqualTo(43.61233f).Within(0.02f));
            Assert.That(water.size.z, Is.EqualTo(54f).Within(0.02f));
            var lawn = garden.Find("Grass lawn");
            var lawnRenderer = lawn.Find("Garden terrain").GetComponent<Renderer>();
            Assert.That(lawnRenderer.sharedMaterial.shader.name, Is.EqualTo("SquishyBump/Garden Grass"));
            Assert.That(lawnRenderer.sharedMaterial.shader.isSupported, Is.True);
            var grassTexture = lawnRenderer.sharedMaterial.GetTexture("_GrassMap") as Texture2D;
            Assert.That(grassTexture, Is.Not.Null);
            Assert.That(grassTexture.width, Is.GreaterThanOrEqualTo(1024));
            Assert.That(grassTexture.mipmapCount, Is.GreaterThan(1));
            Assert.That(lawnRenderer.sharedMaterial.GetTexture("_GrassNormal"), Is.Not.Null);
            Assert.That(lawnRenderer.sharedMaterial.GetTexture("_SandMap"), Is.Not.Null);
            Assert.That(lawnRenderer.sharedMaterial.GetTexture("_SandNormal"), Is.Not.Null);
            Assert.That(lawnRenderer.bounds.size.y, Is.GreaterThan(2f), "Garden terrain should have 3D relief and coastal hills.");

            foreach (var r in garden.GetComponentsInChildren<Renderer>(false))
            {
                Assert.That(r.sharedMaterials, Is.Not.Empty, $"Missing materials on {r.name}");
                foreach (var m in r.sharedMaterials)
                {
                    Assert.That(m, Is.Not.Null, $"Null material on {r.name}");
                    Assert.That(m.shader, Is.Not.Null, $"Null shader on {r.name}");
                    Assert.That(m.shader.isSupported, Is.True, $"Unsupported shader {m.shader.name} on {r.name}");
                    Assert.That(m.shader.name, Is.Not.EqualTo("Hidden/InternalErrorShader"), $"Error shader on {r.name}");
                }
            }

            var rim = garden.Find("Low pool rim");
            foreach (Transform side in rim)
                Assert.That(side.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y), Is.GreaterThan(RingDrop.SubmergedWaterY));
            var rimTop = rim.Find("Pool side 0/Soft top lip").GetComponent<Renderer>().bounds.max.y;
            Assert.That(rimTop, Is.GreaterThan(RingDrop.SubmergedWaterY));
            foreach (var side in rim.Cast<Transform>().Where(t => t.name.StartsWith("Pool side ")))
            {
                var body = side.Find("Pool wall").GetComponent<Renderer>().bounds;
                var lip = side.Find("Soft top lip").GetComponent<Renderer>().bounds;
                Assert.That(lawnRenderer.bounds.min.y, Is.LessThanOrEqualTo(body.max.y + 0.05f));
                Assert.That(body.max.y, Is.GreaterThanOrEqualTo(lip.min.y - 0.03f));
            }
            var lawnLevel = rim.Find("Pool side 0/Pool wall").GetComponent<Renderer>().bounds.max.y;

            var tufts = garden.Find("Grass tufts");
            Assert.That(tufts, Is.Not.Null);
            var tuftRenderer = tufts.GetComponent<Renderer>();
            var tuftMesh = tufts.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(tuftMesh, Is.Not.Null);
            Assert.That(tuftMesh.vertexCount, Is.GreaterThanOrEqualTo(50000), "Garden grass field should render dense 3D grass clumps.");
            Assert.That(tuftRenderer.sharedMaterial.shader.name, Is.EqualTo("SquishyBump/Garden Tuft Wind"));
            Assert.That(tuftRenderer.sharedMaterial.shader.isSupported, Is.True);

            Assert.That(garden.Find("Stepping paths")?.GetComponent<MeshFilter>()?.sharedMesh, Is.Not.Null);
            var stonesRoot = garden.Find("Garden stones");
            Assert.That(stonesRoot, Is.Not.Null);
            Assert.That(stonesRoot.GetComponentsInChildren<MeshFilter>(false).Count(f => f.sharedMesh != null), Is.GreaterThanOrEqualTo(10));
            var flora = garden.Find("Garden flora");
            Assert.That(flora, Is.Not.Null);
            Assert.That(flora.childCount, Is.GreaterThanOrEqualTo(20));
            var trees = garden.Find("Garden trees");
            Assert.That(trees, Is.Not.Null);
            Assert.That(trees.childCount, Is.GreaterThanOrEqualTo(15));

            var ocean = garden.Find("Ocean sea");
            Assert.That(ocean, Is.Not.Null);
            Assert.That(ocean.GetComponent<MeshFilter>()?.sharedMesh, Is.Not.Null);
            Assert.That(ocean.GetComponent<Renderer>()?.sharedMaterial?.shader?.name, Is.EqualTo("SquishyBump/Beach Sea"));
            Assert.That(ocean.GetComponent<Renderer>()?.sharedMaterial?.shader?.isSupported, Is.True);

            var beachTown = garden.Find("Beach town");
            Assert.That(beachTown, Is.Not.Null);
            Assert.That(beachTown.GetComponentsInChildren<MeshFilter>(false).Count(f => f.sharedMesh != null), Is.GreaterThanOrEqualTo(2));

            var beachProps = garden.Find("Beach props");
            Assert.That(beachProps, Is.Not.Null);
            Assert.That(beachProps.childCount, Is.GreaterThanOrEqualTo(6));

            var patio = garden.Find("Poolside patio");
            Assert.That(patio, Is.Not.Null);
            var patioSets = patio.Cast<Transform>().Where(t => !t.name.EndsWith("Pad")).ToArray();
            Assert.That(patioSets.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(patio.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (var set in patioSets)
            {
                var setBounds = CombinedBounds(set);
                var outsidePool = setBounds.max.x <= water.min.x || setBounds.min.x >= water.max.x ||
                                  setBounds.max.z <= water.min.z || setBounds.min.z >= water.max.z;
                Assert.That(outsidePool, Is.True, $"{set.name} must sit beside the pool, not inside it.");
                Assert.That(setBounds.min.y, Is.EqualTo(lawnLevel).Within(0.25f), $"{set.name} should sit on the lawn.");
                Assert.That(setBounds.size.y, Is.InRange(3.2f, 5.8f), $"{set.name} scale should match fighters and stay readable.");
            }

            var fences = Enumerable.Range(0, 4).Select(i => garden.Find($"Garden fence {i}")).ToArray();
            Assert.That(fences, Has.All.Not.Null);
            var fenceBounds = new Bounds[4];
            for (var i = 0; i < 4; i++)
            {
                Assert.That(fences[i].childCount, Is.GreaterThanOrEqualTo(4), $"Garden fence {i} should have segment panels.");
                fenceBounds[i] = CombinedBounds(fences[i]);
                Assert.That(fenceBounds[i].min.y, Is.LessThanOrEqualTo(lawnLevel + 0.25f));
                Assert.That(fenceBounds[i].max.y, Is.GreaterThan(lawnLevel + 1.5f));
            }
            for (var i = 0; i < 4; i++)
            {
                var a = fenceBounds[i];
                var b = fenceBounds[(i + 1) % 4];
                var gapX = Mathf.Max(0f, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
                var gapZ = Mathf.Max(0f, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
                Assert.That(Mathf.Sqrt(gapX * gapX + gapZ * gapZ), Is.LessThanOrEqualTo(0.5f),
                    $"Garden fence {i} and {(i + 1) % 4} must meet cleanly at the corner.");
            }
            Assert.That(garden.GetComponentsInChildren<Collider>(), Is.Empty);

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
            Assert.That(ice.TileCount, Is.EqualTo(469), "12 hex rings");
            Assert.That(ice.Field.SolidConnected(), Is.True, "Waves only drop tiles from a one-piece floor.");

            var bricks = ice.GetComponentsInChildren<Renderer>().Where(b => b.name.StartsWith("Brick2x")).ToArray();
            Assert.That(bricks.Length, Is.GreaterThan(300), "84 authored plus a frame out to the uneven rim");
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

            for (var x = -12f; x <= 12f; x += 0.5f)
            for (var z = -12f; z <= 12f; z += 0.5f)
                if (x * x + z * z <= 144f)
                    Assert.That(UnityEngine.Physics.SphereCast(new Vector3(x, 1f, z), 0.1f, Vector3.down, out _, 2f), Is.True,
                        $"hole inside the rim at ({x}, {z})");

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
        public IEnumerator L5_RimIsUnevenAndConnected_AndTheFirstDropTakesTheOuterBumps()
        {
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            yield return null;
            UnityEngine.Physics.SyncTransforms();
            var level = UnityEditor.AssetDatabase.LoadAssetAtPath<SquishyBump.Core.LevelDefinition>("Assets/_Project/Data/Levels/L5.asset");
            var bricks = Object.FindFirstObjectByType<IceTiles>().GetComponentsInChildren<Renderer>()
                .Where(b => b.name.StartsWith("Brick2x")).ToArray();
            var rim = new float[24]; // farthest brick centre per 15 degree sector
            foreach (var brick in bricks)
            {
                var c = brick.bounds.center;
                var sector = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(c.z, c.x) * Mathf.Rad2Deg, 360f) / 15f);
                rim[sector] = Mathf.Max(rim[sector], new Vector2(c.x, c.z).magnitude);
            }
            Debug.Log("L5 rim per 15 degrees: " + string.Join(" ", rim.Select(r => r.ToString("0.0"))));
            Assert.That(rim.Max() - rim.Min(), Is.GreaterThan(2.4f), "bumps and notches");
            Assert.That(rim.Min(), Is.GreaterThan(12.5f), "spawns (7.2 m) and the board stay solid");
            Assert.That(rim.Average(), Is.InRange(17.5f, 20f));
            Assert.That(Enumerable.Range(0, 12).Count(s => Mathf.Abs(rim[s] - rim[s + 12]) > 1f), Is.GreaterThanOrEqualTo(4),
                "not symmetric: opposite directions differ");
            // The outer edge of every brick is inside the ring-out radius; the outermost bumps are in the first drop band.
            Assert.That(rim.Max() + bricks[0].bounds.extents.x, Is.LessThan(level.ArenaRadiusMeters + 0.1f));
            var firstBand = level.ArenaRadiusMeters * 0.75f; // radius / 4 wide bands, outside-in
            Assert.That(rim.Max(), Is.GreaterThan(firstBand + 2f), "bumps reach well into the first band");

            var size = bricks[0].bounds.size.x;
            int Neighbours(Renderer a) => bricks.Count(b => b != a &&
                ((Mathf.Abs(a.bounds.center.x - b.bounds.center.x) < 0.3f * size &&
                  Mathf.Abs(Mathf.Abs(a.bounds.center.z - b.bounds.center.z) - size) < 0.3f * size) ||
                 (Mathf.Abs(a.bounds.center.z - b.bounds.center.z) < 0.3f * size &&
                  Mathf.Abs(Mathf.Abs(a.bounds.center.x - b.bounds.center.x) - size) < 0.3f * size)));
            foreach (var brick in bricks.Where(b => b.name.Contains("frame")))
                Assert.That(Neighbours(brick), Is.GreaterThanOrEqualTo(2), $"{brick.name} is a spike or isolated");
            var seen = new System.Collections.Generic.HashSet<Renderer> { bricks[0] };
            var open = new System.Collections.Generic.Stack<Renderer>(seen);
            while (open.Count > 0)
            {
                var a = open.Pop();
                foreach (var b in bricks)
                    if (!seen.Contains(b) && Mathf.Abs(a.bounds.center.x - b.bounds.center.x) + Mathf.Abs(a.bounds.center.z - b.bounds.center.z)
                        < 1.3f * size && Mathf.Abs(a.bounds.center.x - b.bounds.center.x) * Mathf.Abs(a.bounds.center.z - b.bounds.center.z) < 0.09f * size * size)
                    { seen.Add(b); open.Push(b); }
            }
            Assert.That(seen.Count, Is.EqualTo(bricks.Length), "all bricks form one piece");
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
            var bricks = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(b => b.name.StartsWith("Brick2x")).ToArray();
            Assert.That(bricks, Is.Not.Empty);
            var walls = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => m.name.StartsWith("375_mod_") && !m.name.Contains("Green") && m.sharedMesh != null)
                .SelectMany(m => m.sharedMesh.vertices.Select(m.transform.TransformPoint)).ToArray();
            Assert.That(walls.Length, Is.GreaterThan(1000), "castle meshes found");
            for (var i = 0; i < 4; i++)
            {
                var muzzle = cannons.Muzzle(i);
                // The rim is wavy: a muzzle stands one edge gap beyond the outermost brick on its own axis.
                var direction = new Vector3(muzzle.x, 0f, muzzle.z).normalized;
                var edge = bricks.Where(b => Mathf.Abs(Vector3.Cross(direction, b.bounds.center).y) < b.bounds.size.x * 1.1f)
                    .Max(b => Vector3.Dot(direction, b.bounds.center) + b.bounds.extents.x);
                Assert.That(new Vector2(muzzle.x, muzzle.z).magnitude - edge, Is.InRange(0.5f, 2f), "just outside the board");
                var model = cannons.Mouth(i).parent.GetComponent<Renderer>();
                Assert.That(model.bounds.size.y, Is.EqualTo(3f).Within(0.6f));
                // In the open: no castle vertex stands in the cannon's footprint at or above its base, so neither a
                // wall nor an overhanging tower covers it (or its warning) from above.
                var box = model.bounds;
                var covering = walls.Count(v => v.y >= box.min.y && v.x > box.min.x && v.x < box.max.x &&
                                                v.z > box.min.z && v.z < box.max.z);
                Assert.That(covering, Is.Zero, $"cannon {i} {box} is inside or under the castle");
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
                    yield return null;
                    CaptureSb90Shots();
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
                        // The collider follows the round tumbler: in the box's own frame never wider than the real
                        // vertices, at least 80% of them horizontally (rounded corners trimmed), and the full height.
                        var min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
                        var max = -min;
                        foreach (var filter in art.GetComponentsInChildren<MeshFilter>(true))
                            foreach (var v in filter.sharedMesh.vertices)
                            {
                                var local = box.InverseTransformPoint(filter.transform.TransformPoint(v));
                                min = Vector3.Min(min, local);
                                max = Vector3.Max(max, local);
                            }
                        var shape = max - min;
                        Assert.That(boxCollider.size.x, Is.InRange(shape.x * 0.8f, shape.x + 0.01f));
                        Assert.That(boxCollider.size.z, Is.InRange(shape.z * 0.8f, shape.z + 0.01f));
                        Assert.That(boxCollider.size.y, Is.EqualTo(shape.y).Within(0.01f));
                        Assert.That(Vector3.Distance(boxCollider.center, (min + max) * 0.5f), Is.LessThan(0.05f));
                    }
                    break;
                case 3:
                    var floor = GameObject.Find("Cannon Court Floor");
                    Assert.That(floor.GetComponent<Renderer>().enabled, Is.False);
                    // The match cuts the single floor collider into crumble bands (D122).
                    Assert.That(floor.GetComponent<Collider>().enabled, Is.False);
                    var greyDisc = artRoot.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Cylinder.001");
                    Assert.That(greyDisc.bounds.extents.x, Is.EqualTo(12f).Within(0.02f));
                    Assert.That(greyDisc.bounds.extents.z, Is.EqualTo(12f).Within(0.02f));
                    Assert.That(UnityEngine.Physics.Raycast(new Vector3(11.75f, 1f, 0f), Vector3.down,
                        out var l3Hit, 2f), Is.True, "The grey raised disc supports fighters.");
                    Assert.That(greyDisc.bounds.max.y, Is.EqualTo(l3Hit.point.y).Within(0.02f));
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
                    Assert.That(binder5.BoundTileCount, Is.GreaterThan(204));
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

        private static void CaptureSb90Shots()
        {
            var dir = Environment.GetEnvironmentVariable("SQUISHY_SB90_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) return;
            var prefix = Environment.GetEnvironmentVariable("SQUISHY_SB90_CAPTURE_PREFIX");
            if (string.IsNullOrEmpty(prefix)) prefix = "shot";

            CaptureJpg(System.IO.Path.Combine(dir, $"{prefix}-match.jpg"),
                new Vector3(0f, 7.6f, -2.5f), new Vector3(0f, 2.0f, 12.0f), 60f);
            CaptureJpg(System.IO.Path.Combine(dir, $"{prefix}-ground.jpg"),
                new Vector3(29.5f, 3.6f, -11.5f), new Vector3(26.2f, 1.35f, -3.0f), 55f);
            CaptureJpg(System.IO.Path.Combine(dir, $"{prefix}-intro.jpg"),
                new Vector3(0f, 24f, -38f), new Vector3(0f, 2.5f, 8f), 60f);
            CaptureJpg(System.IO.Path.Combine(dir, $"{prefix}-wide.jpg"),
                new Vector3(52f, 44f, -56f), new Vector3(0f, 3f, 8f), 60f);

            var inspectDir = Environment.GetEnvironmentVariable("SQUISHY_SB90_INSPECT_DIR");
            if (!string.IsNullOrEmpty(inspectDir))
            {
                var cam = Camera.main;
                CaptureCurrentCameraJpg(System.IO.Path.Combine(inspectDir, $"{prefix}-match-default.jpg"), cam);
                CaptureJpg(System.IO.Path.Combine(inspectDir, $"{prefix}-patio-east.jpg"),
                    new Vector3(17f, 4.8f, -12f), new Vector3(26.6f, 2.5f, -3.5f), 55f);
                var garden = GameObject.Find("Creative L1 Art/Garden Backdrop")?.transform;
                if (garden != null)
                {
                    var f0 = CombinedBounds(garden.Find("Garden fence 0"));
                    var f2 = CombinedBounds(garden.Find("Garden fence 2"));
                    CaptureJpg(System.IO.Path.Combine(inspectDir, $"{prefix}-corner-nw.jpg"),
                        new Vector3(f0.min.x + 12f, 9f, f0.max.z - 12f),
                        new Vector3(f0.min.x, 2.2f, f0.max.z), 55f);
                    CaptureJpg(System.IO.Path.Combine(inspectDir, $"{prefix}-corner-se.jpg"),
                        new Vector3(f2.max.x - 12f, 9f, f2.min.z + 12f),
                        new Vector3(f2.max.x, 2.2f, f2.min.z), 55f);
                }
            }
        }

        private static Bounds CombinedBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(false);
            Assert.That(renderers, Is.Not.Empty, $"No enabled renderers under {root.name}");
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static void CaptureJpg(string outputPath, Vector3 position, Vector3 target, float fieldOfView)
        {
            var camera = Camera.main;
            var oldPosition = camera.transform.position;
            var oldRotation = camera.transform.rotation;
            var oldFieldOfView = camera.fieldOfView;
            try
            {
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
                camera.fieldOfView = fieldOfView;
                CaptureCurrentCameraJpg(outputPath, camera);
            }
            finally
            {
                camera.fieldOfView = oldFieldOfView;
                camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
            }
        }

        private static void CaptureCurrentCameraJpg(string outputPath, Camera camera)
        {
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var renderTarget = RenderTexture.GetTemporary(1600, 900, 24);
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = renderTarget;
                camera.Render();
                RenderTexture.active = renderTarget;
                image.ReadPixels(new Rect(0f, 0f, 1600f, 900f), 0, 0);
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outputPath));
                System.IO.File.WriteAllBytes(outputPath, image.EncodeToJPG(90));
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(renderTarget);
                Object.Destroy(image);
            }
        }
    }
}
