using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SquishyBump.App;
using SquishyBump.Core;
using SquishyBump.Hazards;
using SquishyBump.Match;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SquishyBump.Editor
{
    /// <summary>
    /// Builds L1–L5 scenes with promoted Creative 3D map art (SB-78). Re-running overwrites L1..L5.unity.
    /// Note: Settled per-level fighter visual scales from _scratch/fruit-scale-preview/README.md are
    /// L1: 0.95x, L2: 0.80x, L3: 0.60x, L4: 0.90x, L5: 0.85x (visual-only; kept at 1.0x in SB-78).
    /// Batchmode: -executeMethod SquishyBump.Editor.LevelArtSceneBuilder.BuildAll
    /// </summary>
    public static class LevelArtSceneBuilder
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string ArtRoot = ProjectRoot + "/Art/Levels";
        private const string L2OuterRingMeshPath = ArtRoot + "/L2/OuterRing.asset";
        private const string IceTileMeshPath = ArtRoot + "/L4/IceTile.asset";
        private const float L1IslandY = -6.636805f;
        private const float L1IslandScale = 2.6653836f;
        private const float L1SandTopOffset = 0.02f;
        private const float L1SandSkirtDepth = 0.39f;
        private const float L1WaterY = RingDrop.InitialWaterY;
        private const float L3WaterDepth = 1.5f;
        private const float L3WaterRadius = 24f;
        private static readonly Vector3 WaterPlaneScale = new Vector3(4.361233f, 1f, 5.4f);

        private static readonly HashSet<string> L4StaticTileNames = CreateL4StaticTileNames();

        [MenuItem("Squishy Bump/Build All Levels With Art (L1-L5)")]
        public static void BuildAll()
        {
            try
            {
                BuildL1();
                BuildL2();
                BuildL3();
                BuildL4();
                BuildL5();
                AssetDatabase.SaveAssets();
                Debug.Log("[LevelArtSceneBuilder] Built L1-L5 with Creative art.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        [MenuItem("Squishy Bump/Build Level Art/L1 (Training Ring)")]
        public static void BuildL1()
        {
            var level = LoadLevel(1);
            var balance = LoadBalance();
            var floorPrefab = LoadAsset<GameObject>($"{ProjectRoot}/Prefabs/Hazards/TrainingRingFloor.prefab");
            var bandMat = LoadAsset<Material>($"{ArtRoot}/L1/Band.mat");
            var mapAsset = LoadAsset<GameObject>($"{ArtRoot}/L1/Map1.glb");
            ConfigureL1SandMaterial(bandMat, $"{ArtRoot}/L1/sand01_Normal.jpg");
            var stoneMat = LoadOrCreateL1StoneMaterial();
            var woodMat = LoadOrCreateWoodMaterial($"{ArtRoot}/L1/WoodPlank.mat", $"{ArtRoot}/L1/WoodPlank.png");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 9f, -12f), Quaternion.Euler(35f, 0f, 0f));

            var floor = (GameObject)PrefabUtility.InstantiatePrefab(floorPrefab);
            var bandTransforms = new Transform[4];
            var bandOuterRadii = new float[4];
            for (var i = 0; i < 4; i++)
            {
                var bandTransform = floor.transform.Find($"Band {i}")
                    ?? throw new InvalidOperationException($"Missing Band {i} on TrainingRingFloor.");
                bandTransforms[i] = bandTransform;
                var bandCollider = bandTransform.GetComponent<MeshCollider>()
                    ?? throw new InvalidOperationException($"Missing collider on Band {i}.");
                bandOuterRadii[i] = bandCollider.bounds.extents.x;
                var bandRenderer = bandTransform.GetComponent<MeshRenderer>();
                if (bandRenderer != null) bandRenderer.enabled = false;

                var vongAsset = LoadAsset<GameObject>($"{ArtRoot}/L1/Vong{i + 1}.glb");
                var fixedMesh = LoadAsset<Mesh>($"{ArtRoot}/L1/Fixed_Vong{i + 1}.asset");
                var pivot = new GameObject($"Vong{i + 1}Pivot");
                pivot.transform.SetParent(bandTransform, false);
                pivot.transform.localPosition = new Vector3(0f, L1IslandY, 0f);
                pivot.transform.localScale = Vector3.one * L1IslandScale;

                var vong = (GameObject)PrefabUtility.InstantiatePrefab(vongAsset, pivot.transform);
                vong.name = $"Vong{i + 1}";
                StripNonVisuals(vong);
                var mf = vong.GetComponentInChildren<MeshFilter>(true)
                    ?? throw new InvalidOperationException($"Missing MeshFilter on Vong{i + 1}.");
                var mr = vong.GetComponentInChildren<MeshRenderer>(true)
                    ?? throw new InvalidOperationException($"Missing MeshRenderer on Vong{i + 1}.");
                FitL1SandToCollider(fixedMesh, bandCollider, mf.transform, i < 3);
                mf.sharedMesh = fixedMesh;
                mr.sharedMaterial = bandMat;
            }

            var artRoot = new GameObject("Creative L1 Art");
            L1GardenBuilder.Instantiate(artRoot.transform, WaterPlaneScale * 10f);
            var island = (GameObject)PrefabUtility.InstantiatePrefab(mapAsset, artRoot.transform);
            island.name = "Creative_Map1";
            island.transform.localPosition = new Vector3(0f, L1IslandY, 0f);
            island.transform.localScale = Vector3.one * L1IslandScale;
            StripNonVisuals(island);
            BindL1DefaultMaterials(island);
            PrefabUtility.UnpackPrefabInstance(island, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var leftoverNames = new[]
            {
                "Cylinder.001", "Cylinder.002", "Cylinder.003", "Cylinder.004",
                "Torus.001", "Torus.002", "Torus.003", "Torus.004", "Torus.005", "Torus.006",
                "Sphere.006", "Cube.001", "Circle.001", "Circle.002", "Circle.003", "Circle.009",
            };
            foreach (var junkName in leftoverNames)
            {
                var junk = FindChild(island.transform, junkName);
                if (junk != null) Object.DestroyImmediate(junk.gameObject);
            }

            foreach (var mr in island.GetComponentsInChildren<MeshRenderer>(true).ToArray())
            {
                if (mr == null) continue;
                var child = mr.transform;
                if (child.name.StartsWith("Plane.", StringComparison.Ordinal))
                {
                    var s = child.localScale;
                    if (s.x < 0f || s.y < 0f || s.z < 0f)
                        child.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                    mr.sharedMaterial = woodMat;
                }
                else if (child.name.StartsWith("Roundcube.", StringComparison.Ordinal))
                {
                    // The support meshes have no authored glTF material.
                    mr.sharedMaterial = stoneMat;
                }

                var center = mr.bounds.center;
                var r = Mathf.Sqrt(center.x * center.x + center.z * center.z);
                var targetBand = 0;
                for (var b = 3; b >= 0; b--)
                {
                    if (r <= bandOuterRadii[b]) { targetBand = b; break; }
                }
                child.SetParent(bandTransforms[targetBand], true);
                AddL1PropCollider(mr, bandOuterRadii[0]);
            }

            if (island.GetComponentsInChildren<Renderer>(true).Length != 0)
                throw new InvalidOperationException("L1 Creative_Map1 still has unparented renderers after Band assignment.");
            Object.DestroyImmediate(island);

            var floatsRoot = new GameObject("CreativeFloats");
            floatsRoot.transform.SetParent(artRoot.transform, false);
            var floatY = L1WaterY;
            var floatPlacements = new[]
            {
                ("PhaoTron1", -18.2f, -17f, 0f),
                ("PhaoUnicorn1", 18.2f, -17f, 65f),
                ("PhaoTron2", -18.2f, 0f, 115f),
                ("PhaoUnicorn2", 18.2f, 0f, 175f),
                ("PhaoTron3", -18.2f, 17f, 225f),
                ("PhaoLgbt", 18.2f, 17f, 270f),
                ("PhaoTron2", -8f, -23.4f, 40f),
                ("PhaoTron3", 8f, -23.4f, 135f),
                ("PhaoUnicorn2", -8f, 23.4f, 200f),
                ("PhaoTron1", 8f, 23.4f, 305f),
            };
            for (var i = 0; i < floatPlacements.Length; i++)
            {
                var (model, bearingX, bearingZ, yaw) = floatPlacements[i];
                const float floatDistanceFromIsland = 4f;
                var center = new Vector2(bearingX, bearingZ).normalized *
                    (bandOuterRadii[0] + floatDistanceFromIsland);
                var asset = LoadAsset<GameObject>($"{ArtRoot}/L1/{model}.glb");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, floatsRoot.transform);
                go.name = i < 6 ? model : $"{model} Extra {i - 5}";
                go.transform.SetLocalPositionAndRotation(new Vector3(center.x, floatY, center.y), Quaternion.Euler(0f, yaw, 0f));
                StripNonVisuals(go);
                var renderers = go.GetComponentsInChildren<Renderer>();
                var bounds = BoundsOf(renderers);
                const float maxDiameter = 4.2f;
                go.transform.localScale *= Mathf.Min(1f, maxDiameter / Mathf.Max(bounds.size.x, bounds.size.z));
                bounds = BoundsOf(renderers);
                var draft = Mathf.Min(0.16f, bounds.size.y * 0.25f);
                go.transform.position += new Vector3(center.x - bounds.center.x, floatY - bounds.min.y - draft, center.y - bounds.center.z);
                go.AddComponent<FloatBob>().Configure(Mathf.Min(0.12f, draft * 0.8f), 1.2f, 8f, i * 1.3f);
            }

            var water = CreateWaterPlane(L1WaterY, artRoot.transform);
            water.GetComponent<Renderer>().sharedMaterial = LoadOrCreateL1WaterMaterial();

            var ringDrop = floor.GetComponent<RingDrop>();
            if (ringDrop != null)
            {
                var rdSo = new SerializedObject(ringDrop);
                rdSo.FindProperty("waterSurface").objectReferenceValue = water.transform;
                rdSo.FindProperty("floatsRoot").objectReferenceValue = floatsRoot.transform;
                rdSo.ApplyModifiedPropertiesWithoutUndo();
            }

            CreateArenaBounds(level, balance);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, level.ScenePath);
            Debug.Log($"[LevelArtSceneBuilder] Built {level.ScenePath}");
        }

        [MenuItem("Squishy Bump/Build Level Art/L2 (Moving Ground)")]
        public static void BuildL2()
        {
            LevelSceneBuilder.BuildL2();
            // Start halfway between two adjacent fighter spawn directions.
            Object.FindFirstObjectByType<MovingGround>().ConfigureObstaclePlacement(30f);
            var scene = EditorSceneManager.GetActiveScene();
            var level = LoadLevel(2);
            var hazards = LoadHazards();

            var ringBounds = new Bounds(Vector3.zero,
                new Vector3(hazards.ObstacleRingOuterRadius * 2f, 0f, hazards.ObstacleRingOuterRadius * 2f));
            var turntableBounds = new Bounds(Vector3.zero,
                new Vector3(hazards.TurntableRadius * 2f, 0f, hazards.TurntableRadius * 2f));

            var (root, model) = SpawnArt($"{ArtRoot}/L2/L2.glb", "Creative L2 Art");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            var copper = renderers.Single(r => r.name == "Cylinder");
            var center = renderers.Single(r => r.name == "Cylinder.001");

            FitArt(root, copper.bounds, ringBounds, coverDepth: false);
            UnityEngine.Physics.SyncTransforms();

            // Close the circular visual gap between Cylinder.001 (turntable) and Cylinder (outer ring).
            var copperFilter = copper.GetComponent<MeshFilter>()
                ?? throw new InvalidOperationException("Missing MeshFilter on L2 Cylinder.");
            var innerLocalRadius = (hazards.TurntableRadius - 0.03f) / copper.transform.lossyScale.x;
            copperFilter.sharedMesh = BakeAndSaveL2OuterRingMesh(copperFilter.sharedMesh, innerLocalRadius);

            center.transform.localScale *= turntableBounds.size.x / center.bounds.size.x;
            UnityEngine.Physics.SyncTransforms();
            AlignTop(center, turntableBounds, 0.002f);

            var turntableWood = LoadOrCreateWoodMaterial($"{ArtRoot}/L2/Turntable Wood.mat",
                $"{ArtRoot}/L1/WoodPlank.png");
            turntableWood.SetTextureScale("_BaseMap", Vector2.one * 4f);
            center.sharedMaterial = turntableWood;

            var backgroundFloor = renderers.Single(r => r.name == "Cube.002");
            var backgroundSource = backgroundFloor.sharedMaterial;
            var backgroundPath = $"{ArtRoot}/L2/Background Walnut.mat";
            var backgroundWood = AssetDatabase.LoadAssetAtPath<Material>(backgroundPath);
            if (backgroundWood == null)
            {
                backgroundWood = new Material(backgroundSource) { name = "Background Walnut" };
                AssetDatabase.CreateAsset(backgroundWood, backgroundPath);
            }
            else
            {
                backgroundWood.CopyPropertiesFromMaterial(backgroundSource);
            }
            backgroundWood.color = new Color(0.61f, 0.39f, 0.23f);
            EditorUtility.SetDirty(backgroundWood);
            backgroundFloor.sharedMaterial = backgroundWood;

            var obstacleFiles = new[] { "chuotlatdat.glb", "meolatdat.glb", "chuotlatdat.glb" };
            var obstaclesRoot = new GameObject("Obstacles").transform;
            obstaclesRoot.SetParent(root.transform, false);
            Transform CreateTumbler(string file, string name)
            {
                var asset = LoadAsset<GameObject>($"{ArtRoot}/L2/{file}");
                var tumbler = (GameObject)PrefabUtility.InstantiatePrefab(asset, obstaclesRoot);
                tumbler.name = name;
                StripNonVisuals(tumbler);
                return tumbler.transform;
            }

            var obstacleArts = obstacleFiles.Select((file, i) => CreateTumbler(file, $"ObstacleArt_{i}")).ToArray();
            var pusherArts = new[]
            {
                CreateTumbler("meolatdat.glb", "Pusher Tumbler A"),
                CreateTumbler("chuotlatdat.glb", "Pusher Tumbler B")
            };
            var binder = root.AddComponent<LevelArtBinder>();
            binder.ConfigureMovingGround(center.transform, copper.transform, 0.002f, obstacleArts, obstacleScale: 2.015f);
            binder.ConfigurePusherArt(pusherArts, scaleMultiplier: 1.625f);
            EditorUtility.SetDirty(binder);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, level.ScenePath);
            Debug.Log($"[LevelArtSceneBuilder] Built {level.ScenePath}");
        }

        private const float FishModelScale = 0.7f;
        // L5 rim (D139): frame bricks stop at an uneven radius, L5RimBase plus a fixed table of smooth bumps (+) and
        // notches (-). Entries are {centre degrees, half width degrees, metres}. Fixed data, so every rebuild and peer
        // gets the same board. Half widths of 10 degrees and up are 3 m wide or more, so bumps are not one-brick spikes.
        private const float L5RimBase = 18.3f;
        private const float L5RimMaxRadius = 21f; // scan limit only; the table keeps the rim under 20.5 m
        // The west and east axes are notched deep: the cannons there (3.3 m long, 1.2 m beyond the edge) must stand
        // fully between the rim and the castle (west tower overhang from x = -19.8 m, east wall from x = 21.5 m).
        private static readonly float[,] L5RimBumps =
        {
            { 0f, 18f, -2.5f }, { 180f, 20f, -4.2f }, { 40f, 15f, 1.9f }, { 90f, 11f, -1.8f }, { 125f, 14f, 1.8f },
            { 152f, 10f, -1.6f }, { 212f, 12f, 1.9f }, { 245f, 12f, -2.3f }, { 268f, 14f, 1.2f },
            { 300f, 12f, -1.7f }, { 328f, 18f, 2.0f },
        };
        private const float L5KnightClearance = 0.4f;

        private static float L5RimAt(float degrees)
        {
            var radius = L5RimBase;
            for (var i = 0; i < L5RimBumps.GetLength(0); i++)
            {
                var d = Mathf.DeltaAngle(L5RimBumps[i, 0], degrees);
                if (Mathf.Abs(d) >= L5RimBumps[i, 1]) continue;
                var window = Mathf.Cos(Mathf.PI * 0.5f * d / L5RimBumps[i, 1]);
                radius += L5RimBumps[i, 2] * window * window;
            }
            return radius;
        }
        private const float L5CannonHeight = 3f;
        private const float L5CannonEdgeGap = 1.2f;
        private const float L5NozzleScale = 0.45f; // a coloured ring on the snout, not a barrel over the head

        private static void AddPillar(Renderer cannon, float groundY, Material material)
        {
            var model = cannon.bounds;
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(pillar.GetComponent<Collider>()); // scenery only
            pillar.name = "Cannon pillar";
            pillar.transform.position = new Vector3(model.center.x, (groundY + model.min.y) * 0.5f, model.center.z);
            pillar.transform.localScale = new Vector3(1.4f, model.min.y - groundY, 1.4f);
            pillar.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Renderer CloneRenderer(Renderer source, string name)
        {
            var clone = Object.Instantiate(source.gameObject, source.transform.parent).GetComponent<Renderer>();
            clone.name = name;
            return clone;
        }

        private static void ScaleAboutCentre(Renderer renderer, float factor)
        {
            var centre = renderer.bounds.center;
            renderer.transform.localScale *= factor;
            renderer.transform.position += centre - renderer.bounds.center;
        }

        // Map3's "Yellow Plastic" lost its colour in the glTF export, which left that fish white.
        private static void RestoreFishYellow(Renderer fish)
        {
            const string path = ArtRoot + "/L3/FishYellow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "FishYellow" };
                mat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.05f));
                mat.SetFloat("_Smoothness", 0.5f);
                mat.SetFloat("_Cull", 0f); // the glb material is double-sided
                mat.doubleSidedGI = true;
                AssetDatabase.CreateAsset(mat, path);
            }
            var materials = fish.sharedMaterials;
            var slot = Array.FindIndex(materials, m => m.name == "Yellow Plastic");
            if (slot < 0) throw new InvalidOperationException($"Missing Yellow Plastic on {fish.name}.");
            materials[slot] = mat;
            fish.sharedMaterials = materials;
        }

        [MenuItem("Squishy Bump/Build Level Art/L3 (Cannon Court)")]
        public static void BuildL3()
        {
            LevelSceneBuilder.BuildL3();
            var scene = EditorSceneManager.GetActiveScene();
            var level = LoadLevel(3);

            var floor = GameObject.Find(LevelSceneBuilder.CannonCourtFloorName)?.GetComponent<Renderer>()
                ?? throw new InvalidOperationException("Missing Cannon Court Floor in L3.");

            var (root, model) = SpawnArt($"{ArtRoot}/L3/Map3.glb", "Creative L3 Art");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            // Only the raised grey disc supports fighters. Neither the recessed bowl nor the red shell has colliders.
            var disc = renderers.Single(r => r.name == "Cylinder.001");

            var target = floor.bounds;
            var raw = disc.bounds;
            float scale = target.extents.x / Mathf.Max(raw.extents.x, raw.extents.z);
            root.transform.localScale = Vector3.one * scale;
            var sourceTop = new Vector3(raw.center.x, raw.max.y, raw.center.z);
            var targetTop = new Vector3(target.center.x, target.max.y, target.center.z);
            root.transform.position = targetTop - sourceTop * scale;

            floor.enabled = false;
            var centerSphere = renderers.SingleOrDefault(r => r.name == "Sphere");
            if (centerSphere != null) centerSphere.enabled = false;

            // Water in the recessed bowl between the disc and the red shell; the shell hides the outer edge.
            var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            water.name = "Water";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.position = targetTop + Vector3.down * L3WaterDepth;
            water.transform.localScale = new Vector3(L3WaterRadius * 2f, 0.01f, L3WaterRadius * 2f);
            water.GetComponent<Renderer>().sharedMaterial = LoadAsset<Material>($"{ArtRoot}/L1/Water.mat");

            float Angle(Renderer r) => Mathf.Atan2(r.bounds.center.x - targetTop.x, r.bounds.center.z - targetTop.z) * Mathf.Rad2Deg;
            var fishModels = new[] { "Cube.001", "Cube.002", "Cube.005", "Cube.003" }
                .Select(name => renderers.Single(renderer => renderer.name == name)).ToArray();
            RestoreFishYellow(fishModels[1]);
            // One fish per cross slot of the toy box (0°, 90°, 180°, 270°), clockwise from +Z.
            var mounts = fishModels.Select((model3, index) =>
            {
                var fish = model3.transform;
                fish.RotateAround(targetTop, Vector3.up, Mathf.DeltaAngle(Angle(model3), index * 90f));
                ScaleAboutCentre(model3, FishModelScale);
                var mouth = new GameObject("Cannon mouth").transform;
                mouth.SetParent(fish, false);
                mouth.localPosition = new Vector3(0f, -0.16f, 0.96f);
                var position = mouth.position - targetTop;
                return new Cannons.Mount
                {
                    Kind = index % 2 == 0 ? CannonKind.Fire : CannonKind.Air,
                    AngleDegrees = Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg,
                    Mouth = mouth
                };
            }).ToArray();
            Object.FindFirstObjectByType<Cannons>().ConfigureFishMounts(mounts, target.extents.x,
                LoadAsset<Material>("Assets/_Project/Data/TrainingRing/Band1.mat"), FishModelScale);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, level.ScenePath);
            Debug.Log($"[LevelArtSceneBuilder] Built {level.ScenePath}");
        }

        [MenuItem("Squishy Bump/Build Level Art/L4 (Frost Ring)")]
        public static void BuildL4()
        {
            IceSceneBuilder.BuildL4();
            var scene = EditorSceneManager.GetActiveScene();
            var level = LoadLevel(4);
            var iceProfile = LoadAsset<IceProfile>(IceSceneBuilder.ProfilePath);
            var (iceBounds, tileSize) = ComputeIceFieldBounds(iceProfile);

            var bakedMesh = BakeAndSaveL4TileMesh(Vector3.Scale(tileSize, new Vector3(0.975f, 1f, 0.975f)));
            var (root, model) = SpawnArt($"{ArtRoot}/L4/map 4.glb", "Creative L4 Art");
            var renderers = model.GetComponentsInChildren<Renderer>(true);

            var duplicateTiles = renderers.Where(r => L4StaticTileNames.Contains(r.name)).ToArray();
            if (duplicateTiles.Length != 37)
                throw new InvalidOperationException($"Expected 37 L4 static Ice Floor renderers, found {duplicateTiles.Length}.");

            FitArt(root, BoundsOf(duplicateTiles), iceBounds, coverDepth: false);
            UnityEngine.Physics.SyncTransforms();

            var palette = duplicateTiles.Select(tile =>
            {
                var c = tile.bounds.center;
                return new LevelArtBinder.IcePaletteEntry
                {
                    Xz = new Vector2(c.x, c.z),
                    Color = ReadArtColor(tile.sharedMaterial),
                };
            }).ToArray();

            if (palette.Select(e => e.Color).Distinct().Count() != 2)
                throw new InvalidOperationException("L4 expected two authored ice colors.");

            foreach (var tile in duplicateTiles) tile.enabled = false;
            foreach (var r in renderers.Where(r => r.sharedMaterials.Length > 0 &&
                r.sharedMaterials.All(m => m != null && m.name.StartsWith("COLLIDER", StringComparison.Ordinal))))
            {
                r.enabled = false;
            }
            var bottomMarker = renderers.SingleOrDefault(r => r.name == "Cylinder.037");
            if (bottomMarker != null) bottomMarker.enabled = false;

            var binder = root.AddComponent<LevelArtBinder>();
            binder.ConfigureIceMeshTiles(bakedMesh, palette);
            EditorUtility.SetDirty(binder);
            BuildSnowGlobe(renderers.Where(r => r.enabled).ToArray(), iceBounds);

            // Replace the imported ground slab and blend the authored snow banks into the new field.
            renderers.Single(r => r.name == "Cube").enabled = false;
            var snowMaterial = LoadAsset<Material>($"{ArtRoot}/L4/Snowfield.mat");
            foreach (var ground in renderers.Where(r => r.name is "Object_116" or "Object_120" or "Object_322" ||
                r.name.StartsWith("Object_116.", StringComparison.Ordinal)))
            {
                ground.sharedMaterial = snowMaterial;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, level.ScenePath);
            Debug.Log($"[LevelArtSceneBuilder] Built {level.ScenePath}");
        }

        [MenuItem("Squishy Bump/Build Level Art/L5 (Chaos Core)")]
        public static void BuildL5()
        {
            IceSceneBuilder.BuildL5();
            var scene = EditorSceneManager.GetActiveScene();
            var level = LoadLevel(5);
            var iceProfile = LoadAsset<IceProfile>(IceSceneBuilder.ProfilePath);
            var (iceBounds, _) = ComputeIceFieldBounds(iceProfile);

            var (root, model) = SpawnArt($"{ArtRoot}/L5/L5.glb", "Creative L5 Art");
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
                r.shadowCastingMode = ShadowCastingMode.Off;

            var board = renderers.Where(r => r.name.StartsWith("Brick2x", StringComparison.Ordinal)).ToArray();
            if (board.Length != 84)
                throw new InvalidOperationException($"Expected 84 Brick2x renderers on L5, found {board.Length}.");

            FitArt(root, BoundsOf(board), iceBounds, coverDepth: true);
            UnityEngine.Physics.SyncTransforms();
            // Art is fitted to the authored four-ring size; the Chaos field is wider and the extra cells are carriers.
            // The black knight stands on the east rim: no floor under his feet.
            var knight = root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.name == "375_mod_Color_382_0").Select(r => r.bounds).ToArray();
            var allBricks = board.Concat(AddBrickFrame(board, knight, out var boardColours)).ToArray();
            var entries = allBricks.Select(brick => new LevelArtBinder.IceBrickEntry
            {
                Renderer = brick,
                Color = boardColours.TryGetValue(brick, out var fixedColour) ? fixedColour : ReadArtColor(brick.sharedMaterial),
            }).ToArray();
            UnityEngine.Physics.SyncTransforms();

            // Object_20 and Object_20.001 are the authored cannons; two clones fill north and south. The third model stays decorative.
            Debug.Log("[LevelArtSceneBuilder] L5 non-brick renderers: " +
                string.Join(", ", renderers.Except(board).Select(renderer => renderer.name)));
            var fish = new[] { "Object_20", "Object_20.001" }
                .Select(name => renderers.Single(renderer => renderer.name == name))
                .OrderBy(renderer => renderer.bounds.center.x).ToList();
            fish.Add(CloneRenderer(fish[0], "Object_20 extra"));
            fish.Add(CloneRenderer(fish[1], "Object_20.001 extra"));
            var angles = new[] { 270f, 90f, 0f, 180f };
            var hazardProfile = LoadAsset<HazardProfile>($"{ProjectRoot}/Data/Hazards/HazardProfile.asset");
            var heights = fish.Select(renderer => renderer.bounds.size.y).ToArray(); // before any turn
            UnityEngine.Physics.SyncTransforms();
            var field = BoundsOf(allBricks);
            // The scenery baseplate sits far below the floating board; pillars stand on it.
            var ground = renderers.Single(r => r.name == "375_mod_Green_0");
            var mounts = fish.Select((renderer, index) =>
            {
                var angle = angles[index];
                // Clones turn with their new slot so the barrel still faces the centre.
                if (index >= 2) renderer.transform.RotateAround(renderer.bounds.center, Vector3.up, angle - angles[index - 2]);
                var mouth = new GameObject("Cannon mouth").transform;
                mouth.SetParent(renderer.transform, false);
                // Local centre of the barrel lip, measured on the imported cannon mesh.
                mouth.localPosition = new Vector3(-18.24646f, 19.10247f, 0f);
                // Fit the two authored models to the playable rim and keep the existing muzzle coordinates.
                renderer.transform.localScale *= L5CannonHeight / heights[index];
                // Just outside the board edge on each side.
                var half = RimHalfExtent(allBricks, Vector3.zero, Cannons.Compass(angle));
                var muzzle = Cannons.Compass(angle) * (half + L5CannonEdgeGap) +
                    Vector3.up * hazardProfile.CannonMuzzleHeight;
                renderer.transform.position += muzzle - mouth.position;
                AddPillar(renderer, ground.bounds.max.y, ground.sharedMaterial);
                return new Cannons.Mount
                {
                    Kind = index % 2 == 0 ? CannonKind.Air : CannonKind.Fire,
                    AngleDegrees = angle,
                    Mouth = mouth,
                };
            }).ToArray();
            Object.FindFirstObjectByType<Cannons>().ConfigureFishMounts(mounts, Mathf.Max(field.extents.x, field.extents.z),
                LoadAsset<Material>("Assets/_Project/Data/TrainingRing/Band1.mat"), L5NozzleScale);

            var binder = root.AddComponent<LevelArtBinder>();
            binder.ConfigureIceBricks(entries);
            EditorUtility.SetDirty(binder);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, level.ScenePath);
            Debug.Log($"[LevelArtSceneBuilder] Built {level.ScenePath}");
        }

        // How far the uneven rim reaches from the centre along one compass direction (where a cannon stands):
        // each side has its own reach, so a cannon never floats behind a notch or stands on a bump.
        private static float RimHalfExtent(Renderer[] bricks, Vector3 centre, Vector3 direction) =>
            bricks.Select(b => (Offset: b.bounds.center - centre, b.bounds.extents))
                .Where(b => Mathf.Abs(Vector3.Cross(direction, b.Offset).y) < b.extents.x * 2.2f) // the next column over also stands in a cannon's footprint
                .Max(b => Vector3.Dot(direction, b.Offset) + b.extents.x);

        // Bricks on the art's own square grid out to the uneven L5 rim, so new floor never overlaps the authored bricks.
        // Every gap the art left inside is filled too: only falling tiles open holes (D136). Frame cells overlapping a
        // scenery figure (keepClear, world bounds) are left out, then cells with fewer than two side neighbours are
        // pruned until none are left, so the rim has no one-brick spikes or isolated bricks.
        private static List<Renderer> AddBrickFrame(Renderer[] board, Bounds[] keepClear,
            out Dictionary<Renderer, Color> boardColours)
        {
            var minX = board.Min(b => b.bounds.center.x);
            var minZ = board.Min(b => b.bounds.center.z);
            var width = board.Max(b => b.bounds.center.x) - minX;
            var depth = board.Max(b => b.bounds.center.z) - minZ;
            // Bricks are square and sit one footprint apart.
            var footprint = board[0].bounds.size.x;
            var columns = Mathf.RoundToInt(width / footprint);
            var rows = Mathf.RoundToInt(depth / footprint);
            var pitch = new Vector2(width / columns, depth / rows);
            (int I, int J) Cell(Renderer b) => (Mathf.RoundToInt((b.bounds.center.x - minX) / pitch.x),
                Mathf.RoundToInt((b.bounds.center.z - minZ) / pitch.y));
            Vector2 Target(int i, int j) => new Vector2(minX + i * pitch.x, minZ + j * pitch.y);

            // The art breaks its own checker pattern (two middle rows alike): dark when i + j is even, light otherwise.
            bool IsDark(Renderer b) => ReadArtColor(b.sharedMaterial).grayscale < 0.5f;
            bool NeedsDark(int i, int j) => ((i + j) & 1) == 0;
            var dark = ReadArtColor(board.First(IsDark).sharedMaterial);
            var light = ReadArtColor(board.First(b => !IsDark(b)).sharedMaterial);
            var recolour = board.Where(b => IsDark(b) != NeedsDark(Cell(b).I, Cell(b).J))
                .ToDictionary(b => b, b => NeedsDark(Cell(b).I, Cell(b).J) ? dark : light);
            boardColours = recolour;

            var centre = new Vector2(minX + width * 0.5f, minZ + depth * 0.5f);
            var layers = Mathf.CeilToInt(L5RimMaxRadius / footprint);
            var taken = new HashSet<(int, int)>(board.Select(Cell));
            var wanted = new HashSet<(int, int)>();
            for (var i = -layers; i <= columns + layers; i++)
            for (var j = -layers; j <= rows + layers; j++)
            {
                if (taken.Contains((i, j))) continue;
                var target = Target(i, j);
                var beyondBoard = i < 0 || i > columns || j < 0 || j > rows;
                var offset = target - centre;
                if (beyondBoard)
                {
                    var degrees = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
                    if (offset.magnitude > L5RimAt(degrees)) continue;
                    var half = footprint * 0.5f + L5KnightClearance;
                    if (keepClear.Any(k => Mathf.Abs(target.x - k.center.x) < k.extents.x + half &&
                                           Mathf.Abs(target.y - k.center.z) < k.extents.z + half)) continue;
                }
                wanted.Add((i, j));
            }
            bool Solid((int I, int J) c) => taken.Contains(c) || wanted.Contains(c);
            int SideNeighbours(int i, int j) => (Solid((i + 1, j)) ? 1 : 0) + (Solid((i - 1, j)) ? 1 : 0) +
                                                (Solid((i, j + 1)) ? 1 : 0) + (Solid((i, j - 1)) ? 1 : 0);
            int pruned;
            do
            {
                var weak = wanted.Where(c => (c.Item1 < 0 || c.Item1 > columns || c.Item2 < 0 || c.Item2 > rows) &&
                                             SideNeighbours(c.Item1, c.Item2) < 2).ToArray();
                foreach (var c in weak) wanted.Remove(c);
                pruned = weak.Length;
            } while (pruned > 0);

            var frame = new List<Renderer>();
            for (var i = -layers; i <= columns + layers; i++)
            for (var j = -layers; j <= rows + layers; j++)
            {
                if (!wanted.Contains((i, j))) continue;
                var target = Target(i, j);
                // Same checker parity, and a brick the art got right, keep the colour and height pattern.
                var source = board.Where(b => ((Cell(b).I + Cell(b).J - i - j) & 1) == 0 && !recolour.ContainsKey(b))
                    .OrderBy(b => Vector2.Distance(new Vector2(b.bounds.center.x, b.bounds.center.z), target))
                    .ThenBy(b => b.name, StringComparer.Ordinal).First();
                var clone = CloneRenderer(source, $"Brick2x_frame_{frame.Count}");
                clone.transform.position += new Vector3(target.x - source.bounds.center.x, 0f,
                    target.y - source.bounds.center.z);
                frame.Add(clone);
            }
            return frame;
        }

        [MenuItem("Squishy Bump/Repair L1 Default Materials")]
        public static void RepairL1DefaultMaterials()
        {
            try
            {
                var scene = EditorSceneManager.OpenScene(LoadLevel(1).ScenePath, OpenSceneMode.Single);
                var changed = scene.GetRootGameObjects().Sum(BindL1DefaultMaterials);
                if (changed > 0) EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log($"[LevelArtSceneBuilder] Persisted default material on {changed} L1 renderers.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        private static int BindL1DefaultMaterials(GameObject root)
        {
            // Map1 Roundcube primitives omit material in the source glTF. The importer's
            // generated fallback is transient; a scene needs a persistent copy after reload.
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.name.StartsWith("Roundcube.", StringComparison.Ordinal) &&
                    (r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m => m == null || !EditorUtility.IsPersistent(m))))
                .ToArray();
            if (renderers.Length == 0) return 0;
            var path = $"{ArtRoot}/L1/MapDefault.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var fallback = GLTFast.Materials.MaterialGenerator.GetDefaultMaterialGenerator().GetDefaultMaterial();
                if (fallback == null) throw new InvalidOperationException("Missing glTF default material.");
                material = new Material(fallback) { name = "MapDefault", hideFlags = HideFlags.None };
                AssetDatabase.CreateAsset(material, path);
            }
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                if (materials.Length == 0) materials = new[] { material };
                else for (var i = 0; i < materials.Length; i++)
                    if (materials[i] == null || !EditorUtility.IsPersistent(materials[i])) materials[i] = material;
                renderer.sharedMaterials = materials;
                EditorUtility.SetDirty(renderer);
            }
            return renderers.Length;
        }

        private static void ConfigureL1SandMaterial(Material bandMat, string normalPath)
        {
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer)
            {
                var dirty = importer.textureType != TextureImporterType.NormalMap || importer.wrapMode != TextureWrapMode.Repeat;
                if (dirty)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.SaveAndReimport();
                }
            }
            var sandNormal = LoadAsset<Texture2D>(normalPath);
            // Creative cat vong 1..4 Sand material baseColorFactor (linear 0.800, 0.565, 0.125 -> sRGB).
            var sandColor = new Color(0.8001648f, 0.5653464f, 0.1247587f, 1f).gamma;
            bandMat.SetColor("_BaseColor", sandColor);
            bandMat.SetColor("_Color", sandColor);
            bandMat.SetTexture("_BumpMap", sandNormal);
            bandMat.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
            bandMat.SetTextureScale("_BumpMap", new Vector2(4f, 4f));
            bandMat.SetFloat("_BumpScale", 0.9f);
            bandMat.SetFloat("_Smoothness", 0.25f);
            bandMat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(bandMat);
        }

        private static Material LoadOrCreateL1WaterMaterial()
        {
            const string path = ArtRoot + "/L1/ActiveWater.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = LoadAsset<Shader>($"{ArtRoot}/L1/ActiveWater.shader");
            var material = new Material(shader) { name = "ActiveWater" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material LoadOrCreateL1StoneMaterial()
        {
            const string path = ArtRoot + "/L1/SupportStone.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader.");
            var stone = new Material(shader) { name = "SupportStone" };
            stone.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f).gamma);
            stone.SetFloat("_Metallic", 0f);
            stone.SetFloat("_Smoothness", 0.14f);
            AssetDatabase.CreateAsset(stone, path);
            return stone;
        }

        private static Material LoadOrCreateWoodMaterial(string matPath, string texturePath)
        {
            var woodTex = LoadAsset<Texture2D>(texturePath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit")
                    ?? throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader.");
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(matPath) };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", woodTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void FitL1SandToCollider(Mesh sand, MeshCollider collider, Transform visual, bool hasInnerEdge)
        {
            var surface = collider.sharedMesh;
            var top = surface.vertices;
            var triangles = new List<int>(surface.triangles);
            var vertices = new List<Vector3>(top.Length * 3);
            foreach (var vertex in top)
                vertices.Add(collider.transform.TransformPoint(vertex) + Vector3.up * L1SandTopOffset);

            var uvs = vertices.Select(vertex => new Vector2(vertex.x, vertex.z) * 0.02f).ToList();

            // Collider contours use alternating outer and inner vertices with matching angular samples.
            AppendSandSkirt(vertices, uvs, triangles, top.Length / 2, 0);
            if (hasInnerEdge) AppendSandSkirt(vertices, uvs, triangles, top.Length / 2, 1);

            sand.Clear();
            sand.SetVertices(vertices.Select(visual.InverseTransformPoint).ToList());
            sand.SetTriangles(triangles, 0);
            sand.SetUVs(0, uvs);
            sand.RecalculateNormals();
            sand.RecalculateTangents();
            sand.RecalculateBounds();
            EditorUtility.SetDirty(sand);
        }

        private static void AppendSandSkirt(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, int count, int edge)
        {
            var first = vertices.Count;
            for (var i = 0; i < count; i++)
            {
                var top = vertices[i * 2 + edge];
                vertices.Add(top);
                vertices.Add(top - Vector3.up * L1SandSkirtDepth);
                uvs.Add(new Vector2((float)i / count, 0f));
                uvs.Add(new Vector2((float)i / count, 0.08f));
            }
            for (var i = 0; i < count; i++)
            {
                var a = first + i * 2;
                var b = first + (i + 1) % count * 2;
                if (edge == 1) (a, b) = (b, a);
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(a + 1);
                triangles.Add(b);
                triangles.Add(b + 1);
                triangles.Add(a + 1);
            }
        }

        private static void AddL1PropCollider(MeshRenderer prop, float arenaRadius)
        {
            if (prop.name.StartsWith("Icosphere", StringComparison.Ordinal) ||
                prop.name.StartsWith("Sphere", StringComparison.Ordinal))
            {
                var bounds = prop.bounds;
                var nearest = bounds.ClosestPoint(new Vector3(0f, bounds.center.y, 0f));
                if (bounds.max.y > 0.05f && nearest.x * nearest.x + nearest.z * nearest.z < arenaRadius * arenaRadius)
                {
                    var rock = prop.gameObject.AddComponent<MeshCollider>();
                    rock.convex = true;
                    rock.sharedMesh = prop.GetComponent<MeshFilter>().sharedMesh;
                }
                return;
            }

            switch (prop.name)
            {
                case "Object_14":
                case "Object_14.001":
                    var bounds = prop.localBounds;
                    var chest = prop.gameObject.AddComponent<BoxCollider>();
                    // Use the chest body below its open lid.
                    var bodyHeight = bounds.size.y * 0.6f;
                    chest.size = new Vector3(bounds.size.x, bodyHeight, bounds.size.z);
                    chest.center = new Vector3(bounds.center.x, bounds.min.y + bodyHeight * 0.5f, bounds.center.z);
                    break;
                case "Low Poly Palm Tree":
                case "Low Poly Palm Tree.002":
                case "Low Poly Palm Tree.004":
                case "Low Poly Palm Tree.006":
                    // Endpoints measured on the trunk mesh in Unity local axes (glTF X mirrored).
                    var foot = new Vector3(6.75f, -21.68f, 0f);
                    var crown = new Vector3(-0.44f, 0.14f, 1.86f);
                    var trunk = new GameObject("Trunk Collider");
                    trunk.transform.SetParent(prop.transform, false);
                    trunk.transform.SetLocalPositionAndRotation((foot + crown) * 0.5f,
                        Quaternion.FromToRotation(Vector3.up, crown - foot));
                    var capsule = trunk.AddComponent<CapsuleCollider>();
                    capsule.radius = 1.75f;
                    capsule.height = Vector3.Distance(foot, crown) + 2f * capsule.radius;
                    break;
            }
        }

        private static GameObject CreateWaterPlane(float height, Transform parent = null)
        {
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(parent, false);
            water.transform.localPosition = new Vector3(0f, height, 0f);
            water.transform.localScale = WaterPlaneScale;
            water.GetComponent<Renderer>().sharedMaterial = LoadAsset<Material>($"{ArtRoot}/L1/Water.mat");
            return water;
        }

        private const float ArenaWaterY = -0.25f;

        private static void BuildSnowGlobe(Renderer[] scenery, Bounds iceBounds)
        {
            var bounds = BoundsOf(scenery);
            bounds.Encapsulate(iceBounds);
            var centre = new Vector3(iceBounds.center.x, bounds.center.y + 0.8f, iceBounds.center.z);
            var radius = scenery.Select(renderer => renderer.bounds).Append(iceBounds)
                .Max(part => Vector3.Max(part.max - centre, centre - part.min).magnitude) + 1.2f;
            var baseTop = bounds.min.y - 0.25f;
            var baseRadius = Mathf.Sqrt(radius * radius - Mathf.Pow(baseTop - centre.y, 2f));
            var globe = new GameObject("Snow Globe").transform;

            var glass = GlobePart("Glass shell", PrimitiveType.Sphere, globe, centre,
                Vector3.one * (radius * 2f), GlobeMaterial("SnowGlobeGlass",
                    LoadAsset<Shader>($"{ArtRoot}/L4/SnowGlobeGlass.shader"), new Color()));
            glass.shadowCastingMode = ShadowCastingMode.Off;
            glass.sharedMaterial.SetFloat("_BaseY", baseTop);
            EditorUtility.SetDirty(glass.sharedMaterial);

            var wood = LoadAsset<Material>($"{ArtRoot}/L1/WoodPlank.mat");
            GlobePart("Wooden base", PrimitiveType.Cylinder, globe,
                new Vector3(centre.x, baseTop - 0.7f, centre.z),
                new Vector3(baseRadius * 2.07f, 0.7f, baseRadius * 2.07f), wood);
            GlobePart("Base lip", PrimitiveType.Cylinder, globe,
                new Vector3(centre.x, baseTop - 0.22f, centre.z),
                new Vector3(baseRadius * 2.16f, 0.22f, baseRadius * 2.16f), wood);

            var waterRadius = Mathf.Sqrt(radius * radius - Mathf.Pow(ArenaWaterY - centre.y, 2f)) - 0.3f;
            var shoreRadius = Mathf.Max(iceBounds.extents.x, iceBounds.extents.z) + 1.7f;
            var pondRadius = shoreRadius + 0.95f;
            var water = GlobePart("Water", PrimitiveType.Cylinder, null,
                new Vector3(centre.x, ArenaWaterY - 0.02f, centre.z),
                new Vector3(pondRadius * 2f, 0.02f, pondRadius * 2f),
                LoadAsset<Material>($"{ArtRoot}/L1/Water.mat"));
            water.shadowCastingMode = ShadowCastingMode.Off;

            var snow = new GameObject("Falling snow").AddComponent<ParticleSystem>();
            snow.transform.SetParent(globe, false);
            snow.transform.position = centre + Vector3.up * Mathf.Min(radius * 0.42f, 8f);
            var main = snow.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.23f);
            main.gravityModifier = 0.047f;
            main.startColor = new Color(0.86f, 0.96f, 1f, 0.72f);
            main.maxParticles = 100;
            main.prewarm = true;
            var shape = snow.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.radius = radius * 0.73f;
            shape.radiusThickness = 0.86f;
            var drift = snow.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            drift.y = new ParticleSystem.MinMaxCurve(-0.16f, -0.03f);
            drift.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            var emission = snow.emission;
            emission.rateOverTime = 13f;
            snow.GetComponent<ParticleSystemRenderer>().sharedMaterial =
                GlobeMaterial("SnowGlobeFlakes", Shader.Find("Sprites/Default"), Color.white);
            BuildL4Snowfield(globe, centre, shoreRadius, waterRadius);
            BuildWinterDisplay(centre, radius, baseTop - 1.4f);
            Debug.Log($"[Snow Globe] centre {centre}, radius {radius:F2}, base {baseTop:F2}");
        }

        private static void BuildL4Snowfield(Transform globe, Vector3 centre, float shoreRadius,
            float outerRadius)
        {
            const int sections = 128;
            const int rings = 24;
            const string meshPath = ArtRoot + "/L4/Snowfield.asset";
            var field = new GameObject("L4 Snowfield");
            field.transform.SetParent(globe, false);
            field.transform.position = new Vector3(centre.x, ArenaWaterY, centre.z);

            // Bias rings toward the waterline so the bank rolls smoothly into the pond.
            var vertices = new Vector3[(rings + 1) * sections];
            var indices = new int[rings * sections * 6];
            for (var section = 0; section < sections; section++)
            {
                var angle = section * (2f * Mathf.PI / sections);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var shoreline = shoreRadius - 0.42f * Mathf.Cos(6f * angle) + 0.24f * Mathf.Sin(3f * angle);
                for (var ring = 0; ring <= rings; ring++)
                {
                    var fraction = ring / (float)rings;
                    var radius = Mathf.Lerp(shoreline, outerRadius, fraction * fraction);
                    var distance = radius - shoreline;
                    var edge = Mathf.SmoothStep(0f, 1f, distance / 2.2f);
                    var rim = Mathf.SmoothStep(0f, 1f, (outerRadius - radius) / 1.8f);
                    var drift = Mathf.PerlinNoise(direction.x * radius * 0.23f + 13f,
                        direction.y * radius * 0.23f + 27f);
                    // Rounded lip just behind the waterline so the snow does not end as a flat cut.
                    var bank = 0.38f * Mathf.Exp(-Mathf.Pow((distance - 0.75f) / 0.45f, 2f));
                    var height = Mathf.Lerp(-0.055f, 0.14f + drift * drift * 1.4f, edge * rim) + bank * rim;
                    var index = ring * sections + section;
                    vertices[index] = new Vector3(direction.x * radius, height, direction.y * radius);
                    if (ring == rings) continue;
                    var next = ring * sections + (section + 1) % sections;
                    var triangle = index * 6;
                    indices[triangle] = index;
                    indices[triangle + 1] = next;
                    indices[triangle + 2] = index + sections;
                    indices[triangle + 3] = next;
                    indices[triangle + 4] = next + sections;
                    indices[triangle + 5] = index + sections;
                }
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "L4 Snowfield" };
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            field.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = field.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GlobeMaterial("Snowfield", LoadAsset<Shader>($"{ArtRoot}/L4/Snowfield.shader"), Color.white);
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var wind = new GameObject("Ground snow gusts").AddComponent<ParticleSystem>();
            wind.transform.SetParent(field.transform, false);
            wind.transform.localPosition = Vector3.up * 0.68f;
            var main = wind.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.25f, 2.1f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startColor = new Color(1f, 1f, 1f, 0.75f);
            main.maxParticles = 32;
            main.prewarm = true;
            var emission = wind.emission;
            emission.rateOverTime = 18f;
            var shape = wind.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.radius = Mathf.Min(shoreRadius + 10f, outerRadius - 3f);
            shape.radiusThickness = 1f - (shoreRadius + 3f) / shape.radius;
            var motion = wind.velocityOverLifetime;
            motion.enabled = true;
            motion.x = new ParticleSystem.MinMaxCurve(1.1f, 2.4f);
            motion.y = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            motion.z = new ParticleSystem.MinMaxCurve(0.21f, 0.49f);
            var fade = wind.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.28f),
                    new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var particles = wind.GetComponent<ParticleSystemRenderer>();
            // Soft round sprite; the untextured flake material draws hard squares at gust size.
            var gust = GlobeMaterial("SnowfieldGusts", Shader.Find("Sprites/Default"), Color.white);
            if (gust.mainTexture == null)
            {
                // White with radial alpha: the built-in particle sprite shows a grey ring over snow.
                const int size = 64;
                var puff = new Texture2D(size, size) { name = "SnowfieldGust", wrapMode = TextureWrapMode.Clamp };
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var offset = new Vector2(x + 0.5f, y + 0.5f) * (2f / size) - Vector2.one;
                    var alpha = Mathf.SmoothStep(1f, 0f, offset.magnitude);
                    puff.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                puff.Apply();
                AssetDatabase.AddObjectToAsset(puff, gust);
                gust.mainTexture = puff;
                EditorUtility.SetDirty(gust);
            }
            particles.sharedMaterial = gust;
            particles.renderMode = ParticleSystemRenderMode.Stretch;
            particles.lengthScale = 2.4f;
            particles.velocityScale = 0.35f;
            particles.shadowCastingMode = ShadowCastingMode.Off;
            // Store the particle modules in a prefab to keep L4.unity below the repo size cap.
            PrefabUtility.SaveAsPrefabAssetAndConnect(field, $"{ArtRoot}/L4/Snowfield.prefab",
                InteractionMode.AutomatedAction);
        }

        private static void BuildWinterDisplay(Vector3 centre, float radius, float tableTop)
        {
            var room = new GameObject("Winter Toy Store").transform;
            room.position = new Vector3(centre.x, tableTop, centre.z);
            room.localScale = Vector3.one * radius;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var wood = GlobeMaterial("WinterDisplayWood", lit, new Color(0.74f, 0.52f, 0.34f));
            var wall = GlobeMaterial("WinterDisplayWall", lit, new Color(0.43f, 0.55f, 0.60f));
            var trim = GlobeMaterial("WinterDisplayTrim", lit, new Color(0.23f, 0.34f, 0.39f));
            var frame = GlobeMaterial("WinterDisplayFrame", lit, new Color(0.85f, 0.77f, 0.64f));
            var daylight = GlobeMaterial("WinterDisplayWindow", unlit, new Color(0.61f, 0.80f, 0.93f));
            var snowbank = GlobeMaterial("WinterDisplaySnowbank", unlit, new Color(0.84f, 0.91f, 0.99f));
            var lamp = GlobeMaterial("WinterDisplayLamp", unlit, new Color(1f, 0.80f, 0.42f));
            var coral = GlobeMaterial("WinterDisplayCoral", lit, new Color(0.69f, 0.30f, 0.33f));
            var mint = GlobeMaterial("WinterDisplayMint", lit, new Color(0.37f, 0.59f, 0.50f));
            var pine = GlobeMaterial("WinterDisplayPine", lit, new Color(0.14f, 0.38f, 0.26f));

            DisplayPart(room, "Display tabletop", new Vector3(0f, -0.06f, 0f), new Vector3(3.45f, 0.12f, 3.05f), wood);
            DisplayPart(room, "Display apron", new Vector3(0f, -0.24f, 0f), new Vector3(3.25f, 0.24f, 2.9f), wood);
            DisplayPart(room, "Shop floor", new Vector3(0f, -0.89f, 0f), new Vector3(5.0f, 0.12f, 5.0f), trim);
            DisplayPart(room, "Shop ceiling", new Vector3(0f, 2.41f, 0f), new Vector3(5.0f, 0.12f, 5.0f), wall);

            for (var side = 0; side < 4; side++)
            {
                var panel = new GameObject($"Shop wall {side + 1}").transform;
                panel.SetParent(room, false);
                panel.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                DisplayPart(panel, "Wall", new Vector3(0f, 0.77f, 2.47f), new Vector3(5f, 3.24f, 0.12f), wall);
                DisplayPart(panel, "Lower wall", new Vector3(0f, -0.25f, 2.397f), new Vector3(5f, 1.19f, 0.045f), trim);
                DisplayPart(panel, "Wall rail", new Vector3(0f, 0.34f, 2.365f), new Vector3(5f, 0.038f, 0.04f), frame);
                for (var i = 0; i < 17; i++)
                {
                    var x = (i - 8) * 0.26f;
                    var y = 1.86f - 0.18f * (1f - Mathf.Pow(x / 2.08f, 2f));
                    DisplayPart(panel, "Evergreen garland", new Vector3(x, y + 0.022f, 2.385f),
                        new Vector3(0.32f, 0.105f, 0.092f), pine, PrimitiveType.Sphere);
                    if (i % 4 == 1)
                        DisplayPart(panel, "Garland bauble", new Vector3(x, y - 0.047f, 2.332f),
                            Vector3.one * 0.068f, coral, PrimitiveType.Sphere);
                    DisplayPart(panel, "Warm string light", new Vector3(x, y, 2.35f),
                        Vector3.one * 0.04f, lamp, PrimitiveType.Sphere);
                    if (i == 16) continue;
                    var nextX = x + 0.26f;
                    var nextY = 1.86f - 0.18f * (1f - Mathf.Pow(nextX / 2.08f, 2f));
                    var cable = DisplayPart(panel, "Light cord", new Vector3((x + nextX) * 0.5f, (y + nextY) * 0.5f, 2.36f),
                        new Vector3(0.265f, 0.012f, 0.012f), trim);
                    cable.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(nextY - y, nextX - x) * Mathf.Rad2Deg);
                }
                if (side != 0) continue;
                DisplayPart(panel, "Winter window frame", new Vector3(0f, 1f, 2.37f), new Vector3(1.95f, 1.18f, 0.065f), frame);
                DisplayPart(panel, "Winter window glass", new Vector3(0f, 1f, 2.325f), new Vector3(1.81f, 1.04f, 0.028f), daylight);
                DisplayPart(panel, "Snow seen through window", new Vector3(0f, 0.63f, 2.302f), new Vector3(1.81f, 0.28f, 0.018f), snowbank);
                DisplayPart(panel, "Late winter sun", new Vector3(0.53f, 1.29f, 2.295f),
                    new Vector3(0.17f, 0.17f, 0.016f), lamp, PrimitiveType.Sphere);
                DisplayPart(panel, "Window mullion", new Vector3(0f, 1f, 2.273f), new Vector3(0.04f, 1.09f, 0.047f), frame);
                DisplayPart(panel, "Window sill", new Vector3(0f, 0.47f, 2.258f), new Vector3(2.02f, 0.047f, 0.15f), frame);
                AddWindowWreath(panel, pine, coral, lamp);
            }

            DisplayGift(room, "Coral gift", new Vector3(-1.33f, 0f, 0.59f), new Vector3(0.49f, 0.52f, 0.45f), -12f, coral, frame);
            DisplayGift(room, "Mint gift", new Vector3(-1.25f, 0f, 1.04f), new Vector3(0.36f, 0.33f, 0.36f), 14f, mint, frame);
            DisplayGift(room, "Tall mint gift", new Vector3(1.33f, 0f, -0.53f), new Vector3(0.46f, 0.60f, 0.41f), 12f, mint, frame);
            DisplayGift(room, "Small coral gift", new Vector3(1.28f, 0f, -1.02f), new Vector3(0.38f, 0.36f, 0.36f), -9f, coral, frame);
            AddDisplayTree(room, pine, coral, lamp, wood);
        }

        private static void AddWindowWreath(Transform wall, Material pine, Material coral, Material gold)
        {
            var wreath = new GameObject("Window wreath").transform;
            wreath.SetParent(wall, false);
            wreath.localPosition = new Vector3(0f, 1.16f, 2.213f);
            for (var i = 0; i < 18; i++)
            {
                var angle = i * Mathf.PI * 2f / 18f;
                var point = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.22f;
                DisplayPart(wreath, "Wreath foliage", point, new Vector3(0.118f, 0.118f, 0.08f), pine, PrimitiveType.Sphere);
                if (i % 3 == 0)
                    DisplayPart(wreath, "Wreath bauble", point - Vector3.forward * 0.047f, Vector3.one * 0.051f,
                        i % 2 == 0 ? gold : coral, PrimitiveType.Sphere);
            }
            for (var side = -1; side <= 1; side += 2)
            {
                var bow = DisplayPart(wreath, "Ribbon bow", new Vector3(side * 0.056f, 0.225f, -0.07f),
                    new Vector3(0.13f, 0.071f, 0.039f), coral, PrimitiveType.Sphere);
                bow.localRotation = Quaternion.Euler(0f, 0f, side * 24f);
            }
        }

        private static void AddDisplayTree(Transform room, Material pine, Material coral, Material gold, Material wood)
        {
            var tree = new GameObject("Christmas display tree").transform;
            tree.SetParent(room, false);
            tree.localPosition = new Vector3(1.72f, -0.83f, 1.67f);
            // Ceiling underside is 2.35; the topper reaches 2.112 before scaling.
            var targetHeight = (2.35f - tree.localPosition.y) * 0.90f;
            tree.localScale = new Vector3(1.16f, targetHeight / 2.112f, 1.16f);
            DisplayPart(tree, "Tree stand", new Vector3(0f, 0.095f, 0f), new Vector3(0.49f, 0.095f, 0.49f),
                coral, PrimitiveType.Cylinder);
            DisplayPart(tree, "Trunk", new Vector3(0f, 0.22f, 0f), new Vector3(0.17f, 0.15f, 0.17f),
                wood, PrimitiveType.Cylinder);

            var mesh = DisplayTreeCone();
            for (var tier = 0; tier < 4; tier++)
            {
                var radius = 0.57f - tier * 0.121f;
                var bottom = 0.31f + tier * 0.335f;
                var layer = new GameObject("Pine tier", typeof(MeshFilter), typeof(MeshRenderer));
                layer.transform.SetParent(tree, false);
                layer.transform.localPosition = Vector3.up * bottom;
                layer.transform.localScale = new Vector3(radius, 0.63f, radius);
                layer.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = layer.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = pine;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                for (var i = 0; i < 9; i++)
                {
                    var azimuth = (i + 0.31f * tier) * Mathf.PI * 2f / 9f;
                    var ring = new Vector3(Mathf.Sin(azimuth), 0f, Mathf.Cos(azimuth));
                    var at = ring * radius * 0.81f + Vector3.up * (bottom + 0.12f);
                    DisplayPart(tree, "Tree bauble", at, Vector3.one * 0.092f,
                        (i + tier) % 2 == 0 ? coral : gold, PrimitiveType.Sphere);
                }
            }
            DisplayPart(tree, "Gold topper", new Vector3(0f, 2.012f, 0f), new Vector3(0.17f, 0.2f, 0.17f),
                gold, PrimitiveType.Sphere);
        }

        private static Mesh DisplayTreeCone()
        {
            const string path = ArtRoot + "/L4/WinterDisplayTreeCone.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            const int sides = 18;
            var vertices = new Vector3[sides + 2];
            vertices[sides] = Vector3.up;
            var triangles = new int[sides * 6];
            for (var i = 0; i < sides; i++)
            {
                var angle = i * Mathf.PI * 2f / sides;
                vertices[i] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                var next = (i + 1) % sides;
                var start = i * 6;
                triangles[start] = sides;
                triangles[start + 1] = i;
                triangles[start + 2] = next;
                triangles[start + 3] = sides + 1;
                triangles[start + 4] = next;
                triangles[start + 5] = i;
            }
            var mesh = new Mesh { name = "Winter display tree cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void DisplayGift(Transform room, string name, Vector3 at, Vector3 size, float yaw, Material wrap, Material ribbon)
        {
            var gift = new GameObject(name).transform;
            gift.SetParent(room, false);
            gift.localPosition = at;
            gift.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var boxCentre = Vector3.up * (size.y * 0.5f);
            DisplayPart(gift, "Gift box", boxCentre, size, wrap);
            DisplayPart(gift, "Ribbon", boxCentre, new Vector3(size.x * 0.18f, size.y + 0.006f, size.z + 0.006f), ribbon);
            DisplayPart(gift, "Cross ribbon", boxCentre, new Vector3(size.x + 0.006f, size.y + 0.008f, size.z * 0.18f), ribbon);
        }

        private static Transform DisplayPart(Transform parent, string name, Vector3 position,
            Vector3 size, Material material, PrimitiveType type = PrimitiveType.Cube)
        {
            var part = GlobePart(name, type, parent, Vector3.zero, size, material);
            part.transform.localPosition = position;
            part.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        private static MeshRenderer GlobePart(string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.position = position;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Material GlobeMaterial(string name, Shader shader, Color tint)
        {
            var path = $"{ArtRoot}/L4/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader) { name = name };
            if (material.HasProperty("_Color")) material.color = tint;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static (GameObject Root, GameObject Model) SpawnArt(string assetPath, string rootName)
        {
            var asset = LoadAsset<GameObject>(assetPath);
            var root = new GameObject(rootName);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            StripNonVisuals(model);
            return (root, model);
        }

        private static void StripNonVisuals(GameObject root)
        {
            foreach (var cam in root.GetComponentsInChildren<Camera>(true)) cam.enabled = false;
            foreach (var light in root.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (var listener in root.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
            foreach (var col in root.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        }

        private static void CreateArenaBounds(LevelDefinition level, BalanceProfile balance)
        {
            var arena = new GameObject(level.ArenaName);
            var spawns = level.SpawnPoints.Select((p, i) =>
            {
                var t = new GameObject($"Spawn {i + 1}").transform;
                t.SetParent(arena.transform, false);
                t.position = p;
                return (Object)t;
            }).ToArray();
            var bounds = arena.AddComponent<TrainingRingBounds>();
            var so = new SerializedObject(bounds);
            so.FindProperty("outerRadius").floatValue = level.ArenaRadiusMeters;
            so.FindProperty("killPlaneY").floatValue = balance.KillPlaneY;
            var list = so.FindProperty("spawnPoints");
            list.arraySize = spawns.Length;
            for (var i = 0; i < spawns.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Mesh BakeAndSaveL2OuterRingMesh(Mesh source, float targetInnerLocalRadius)
        {
            var baked = Object.Instantiate(source);
            baked.name = "L2OuterRing";
            var vertices = baked.vertices;
            var uv0 = baked.uv;
            var uv1 = baked.uv2;
            var uvCenter = new Vector2(0.5f, 0.5f);

            for (var i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                var r = Mathf.Sqrt(v.x * v.x + v.z * v.z);
                if (r <= 0.001f || r >= 3.8f) continue;
                var scale = targetInnerLocalRadius / r;
                v.x *= scale;
                v.z *= scale;
                vertices[i] = v;
                if (uv0 != null && uv0.Length == vertices.Length)
                    uv0[i] = uvCenter + (uv0[i] - uvCenter) * scale;
                if (uv1 != null && uv1.Length == vertices.Length)
                    uv1[i] = uvCenter + (uv1[i] - uvCenter) * scale;
            }

            baked.vertices = vertices;
            if (uv0 != null && uv0.Length == vertices.Length) baked.uv = uv0;
            if (uv1 != null && uv1.Length == vertices.Length) baked.uv2 = uv1;
            baked.RecalculateBounds();
            baked.RecalculateTangents();

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(L2OuterRingMeshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(baked, existing);
                Object.DestroyImmediate(baked);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            EnsureFolder(Path.GetDirectoryName(L2OuterRingMeshPath));
            AssetDatabase.CreateAsset(baked, L2OuterRingMeshPath);
            return baked;
        }

        private static (Bounds FieldBounds, Vector3 TileSize) ComputeIceFieldBounds(IceProfile profile)
        {
            var width = profile.FlatToFlat;
            var radius = width / Mathf.Sqrt(3f);
            var tileSize = new Vector3(width, profile.Thickness, 2f * radius);
            var rules = IceRules.FromProfile(profile, 1f / 60f, false);
            var field = new IceField(rules, 0);

            var bounds = default(Bounds);
            for (var i = 0; i < field.Cells.Count; i++)
            {
                var h = field.Cells[i];
                var center = new Vector3(
                    width * (h.Q + h.R * 0.5f),
                    -profile.Thickness * 0.5f,
                    width * Mathf.Sqrt(3f) * 0.5f * h.R);
                var tileBounds = new Bounds(center, tileSize);
                if (i == 0) bounds = tileBounds;
                else bounds.Encapsulate(tileBounds);
            }
            return (bounds, tileSize);
        }

        private static Mesh BakeAndSaveL4TileMesh(Vector3 targetSize)
        {
            var tileAsset = LoadAsset<GameObject>($"{ArtRoot}/L4/cuc bang 2.glb");
            var temp = Object.Instantiate(tileAsset);
            Mesh baked;
            try
            {
                var source = temp.GetComponentInChildren<MeshFilter>(true)
                    ?? throw new InvalidOperationException("Missing MeshFilter on L4 cuc bang 2.glb.");
                baked = BakeTile(source, targetSize);
                baked.name = "L4CreativeIceTile";
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(IceTileMeshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(baked, existing);
                Object.DestroyImmediate(baked);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            EnsureFolder(Path.GetDirectoryName(IceTileMeshPath));
            AssetDatabase.CreateAsset(baked, IceTileMeshPath);
            return baked;
        }

        private static Mesh BakeTile(MeshFilter source, Vector3 targetSize)
        {
            var mesh = Object.Instantiate(source.sharedMesh);
            var matrix = source.transform.localToWorldMatrix;
            var vertices = mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertex in vertices) bounds.Encapsulate(vertex);

            var anchor = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            var scale = new Vector3(
                targetSize.x / bounds.size.x,
                targetSize.y / bounds.size.y,
                targetSize.z / bounds.size.z);
            mesh.vertices = vertices.Select(v => Vector3.Scale(v - anchor, scale)).ToArray();

            var normals = matrix.inverse.transpose;
            mesh.normals = mesh.normals.Select(n =>
            {
                var world = normals.MultiplyVector(n);
                return new Vector3(world.x / scale.x, world.y / scale.y, world.z / scale.z).normalized;
            }).ToArray();

            if (matrix.determinant < 0f)
            {
                var triangles = mesh.triangles;
                for (var i = 0; i < triangles.Length; i += 3)
                    (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                mesh.triangles = triangles;
            }

            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static void FitArt(GameObject root, Bounds source, Bounds target, bool coverDepth)
        {
            var scale = target.size.x / source.size.x;
            if (coverDepth) scale = Mathf.Max(scale, target.size.z / source.size.z);
            root.transform.localScale = Vector3.one * scale;
            var sourceTop = new Vector3(source.center.x, source.max.y, source.center.z);
            var targetTop = new Vector3(target.center.x, target.max.y, target.center.z);
            root.transform.position = targetTop - sourceTop * scale;
        }

        private static void AlignTop(Renderer art, Bounds target, float lift)
        {
            var source = art.bounds;
            art.transform.position += new Vector3(
                target.center.x - source.center.x,
                target.max.y - source.max.y + lift,
                target.center.z - source.center.z);
        }

        private static Bounds BoundsOf(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static Color ReadArtColor(Material material)
        {
            if (material == null) throw new InvalidOperationException("Cannot read authored color from null material.");
            if (material.HasProperty("baseColorFactor")) return material.GetColor("baseColorFactor");
            if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
            throw new InvalidOperationException($"Cannot read authored color from {material.name}.");
        }

        private static Transform FindChild(Transform parent, string name) =>
            parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        private static HashSet<string> CreateL4StaticTileNames()
        {
            var set = new HashSet<string>(StringComparer.Ordinal) { "Cylinder" };
            for (var i = 1; i <= 36; i++) set.Add($"Cylinder.{i:000}");
            return set;
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || Directory.Exists(path)) return;
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }

        private static T LoadAsset<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException($"Missing asset: {path}");

        private static LevelDefinition LoadLevel(int number) =>
            LoadAsset<LevelDefinition>($"{ProjectRoot}/Data/Levels/L{number}.asset");

        private static BalanceProfile LoadBalance() =>
            LoadAsset<BalanceProfile>($"{ProjectRoot}/Data/Balance/BalanceProfile.asset");

        private static HazardProfile LoadHazards() =>
            LoadAsset<HazardProfile>($"{ProjectRoot}/Data/Hazards/HazardProfile.asset");
    }
}
