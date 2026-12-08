using System;
using System.Collections.Generic;
using System.Linq;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SquishyBump.Editor
{
    internal static class L1GardenBuilder
    {
        private const string AssetFolder = "Assets/_Project/Art/Levels/L1/Garden";
        private const string FenceAssetPath = "Assets/ThirdParty/FencesLowpoly/fences_-_lowpoly.glb";
        private const string PatioAssetPath = "Assets/ThirdParty/PatioSet/patio_set.glb";
        private const string CoconutPalmAssetPath = "Assets/ThirdParty/InnersceneCoconutPalm/coconut-palm-with-curved-trunk.glb";
        private const string RoseBushAssetPath = "Assets/ThirdParty/InnersceneRoseBush/flowering-rose-bush.glb";
        private const string RoundedShrubAssetPath = "Assets/ThirdParty/InnersceneRoundedShrub/rounded-landscape-shrub.glb";
        private const string FishingBoatAssetPath = "Assets/ThirdParty/InnersceneFishingBoat/fishing-boat.glb";
        private const string BeachUmbrellaAssetPath = "Assets/ThirdParty/InnersceneBeachUmbrella/beach-umbrella.glb";
        private const string SunLoungerAssetPath = "Assets/ThirdParty/InnersceneSunLounger/sun-lounger.glb";
        private const string PachiraAssetPath = "Assets/ThirdParty/PolyHavenPachiraAquatica/pachira_aquatica_01_1k.fbx";
        private const string Boulders01AssetPath = "Assets/ThirdParty/PolyHavenNamaqualandBoulders01/namaqualand_boulders_01_1k.fbx";
        private const string Boulder03AssetPath = "Assets/ThirdParty/PolyHavenNamaqualandBoulder03/namaqualand_boulder_03_1k.fbx";
        private const string UrsiniaAssetPath = "Assets/ThirdParty/PolyHavenFlowerUrsinia/flower_ursinia_1k.fbx";
        private const string FernAssetPath = "Assets/ThirdParty/PolyHavenFern02/fern_02_1k.gltf";
        private const string GazaniaAssetPath = "Assets/ThirdParty/PolyHavenFlowerGazania/flower_gazania_1k.gltf";
        private const string PottedPlantAssetPath = "Assets/ThirdParty/PolyHavenPottedPlant04/potted_plant_04_1k.gltf";

        private const string GrassDiffPath = "Assets/ThirdParty/AmbientCGGrass004/Grass004_1K-JPG_Color.jpg";
        private const string GrassNormalPath = "Assets/ThirdParty/AmbientCGGrass004/Grass004_1K-JPG_NormalGL.jpg";
        private const string GrassRoughPath = "Assets/ThirdParty/AmbientCGGrass004/Grass004_1K-JPG_Roughness.jpg";
        private const string CoastSandDiffPath = "Assets/ThirdParty/PolyHavenCoastSand/coast_sand_01_diff_1k.jpg";
        private const string CoastSandNormalPath = "Assets/ThirdParty/PolyHavenCoastSand/coast_sand_01_nor_gl_1k.jpg";
        private const string CobbleDiffPath = "Assets/ThirdParty/PolyHavenCobblestone/cobblestone_01_diff_1k.jpg";
        private const string CobbleNormalPath = "Assets/ThirdParty/PolyHavenCobblestone/cobblestone_01_nor_gl_1k.jpg";
        private const string AsphaltDiffPath = "Assets/ThirdParty/AmbientCGAsphalt012/Asphalt012_1K-JPG_Color.jpg";
        private const string AsphaltNormalPath = "Assets/ThirdParty/AmbientCGAsphalt012/Asphalt012_1K-JPG_NormalGL.jpg";
        private const string PlasterDiffPath = "Assets/ThirdParty/AmbientCGPlaster001/Plaster001_1K-JPG_Color.jpg";
        private const string PlasterNormalPath = "Assets/ThirdParty/AmbientCGPlaster001/Plaster001_1K-JPG_NormalGL.jpg";
        private const string PlasterRoughPath = "Assets/ThirdParty/AmbientCGPlaster001/Plaster001_1K-JPG_Roughness.jpg";
        private const string RoofTilesDiffPath = "Assets/ThirdParty/AmbientCGRoofingTiles010/RoofingTiles010_1K-JPG_Color.jpg";
        private const string RoofTilesNormalPath = "Assets/ThirdParty/AmbientCGRoofingTiles010/RoofingTiles010_1K-JPG_NormalGL.jpg";

        private const string FernDiffPath = "Assets/ThirdParty/PolyHavenFern02/textures/fern_02_diff_1k.jpg";
        private const string FernNormalPath = "Assets/ThirdParty/PolyHavenFern02/textures/fern_02_nor_gl_1k.jpg";
        private const string FernAlphaPath = "Assets/ThirdParty/PolyHavenFern02/textures/fern_02_alpha_1k.png";
        private const string GazaniaDiffPath = "Assets/ThirdParty/PolyHavenFlowerGazania/textures/flower_gazania_diff_1k.jpg";
        private const string GazaniaNormalPath = "Assets/ThirdParty/PolyHavenFlowerGazania/textures/flower_gazania_nor_gl_1k.jpg";
        private const string GazaniaAlphaPath = "Assets/ThirdParty/PolyHavenFlowerGazania/textures/flower_gazania_alpha_1k.png";
        private const string UrsiniaDiffPath = "Assets/ThirdParty/PolyHavenFlowerUrsinia/textures/flower_ursinia_diff_1k.jpg";
        private const string UrsiniaNormalPath = "Assets/ThirdParty/PolyHavenFlowerUrsinia/textures/flower_ursinia_nor_gl_1k.jpg";
        private const string UrsiniaAlphaPath = "Assets/ThirdParty/PolyHavenFlowerUrsinia/textures/flower_ursinia_alpha_1k.png";
        private const string PachiraBarkDiffPath = "Assets/ThirdParty/PolyHavenPachiraAquatica/textures/pachira_aquatica_01_bark_diff_1k.png";
        private const string PachiraBarkNormalPath = "Assets/ThirdParty/PolyHavenPachiraAquatica/textures/pachira_aquatica_01_bark_nor_gl_1k.jpg";
        private const string PachiraLeavesDiffPath = "Assets/ThirdParty/PolyHavenPachiraAquatica/textures/pachira_aquatica_01_leaves_diff_1k.png";
        private const string PachiraLeavesNormalPath = "Assets/ThirdParty/PolyHavenPachiraAquatica/textures/pachira_aquatica_01_leaves_nor_gl_1k.jpg";
        private const string PachiraLeavesAlphaPath = "Assets/ThirdParty/PolyHavenPachiraAquatica/textures/pachira_aquatica_01_leaves_alpha_1k.png";
        private const string Boulders01DiffPath = "Assets/ThirdParty/PolyHavenNamaqualandBoulders01/textures/namaqualand_boulders_01_diff_1k.jpg";
        private const string Boulders01NormalPath = "Assets/ThirdParty/PolyHavenNamaqualandBoulders01/textures/namaqualand_boulders_01_nor_gl_1k.jpg";
        private const string Boulder03DiffPath = "Assets/ThirdParty/PolyHavenNamaqualandBoulder03/textures/namaqualand_boulder_03_diff_1k.jpg";
        private const string Boulder03NormalPath = "Assets/ThirdParty/PolyHavenNamaqualandBoulder03/textures/namaqualand_boulder_03_nor_gl_1k.jpg";

        private const float LawnY = 1.23f;

        private static readonly string[] ObsoleteAssets =
        {
            $"{AssetFolder}/Fence 0.asset",
            $"{AssetFolder}/Fence 1.asset",
            $"{AssetFolder}/Fence 2.asset",
            $"{AssetFolder}/Fence 3.asset",
            $"{AssetFolder}/Fence Wood.mat",
            $"{AssetFolder}/Grass Stripe.mat",
            $"{AssetFolder}/Grass Tuft.asset",
            $"{AssetFolder}/Grass005_Color.jpg",
            $"{AssetFolder}/Hedge Leaves.mat",
            $"{AssetFolder}/Parasol Canvas.mat",
            $"{AssetFolder}/Patio Stone.mat",
            $"{AssetFolder}/GardenCoastalTree.asset",
            $"{AssetFolder}/GardenRocks.asset",
            $"{AssetFolder}/GardenRock.mat",
            $"{AssetFolder}/GardenShrub.mat",
            $"{AssetFolder}/GardenTreeBark.mat",
            $"{AssetFolder}/GardenTreeLeaf.mat",
            $"{AssetFolder}/GardenOakTree.prefab",
            $"{AssetFolder}/GardenOakTree_Leaf0.mat",
            $"{AssetFolder}/GardenOakTree_Leaf1.mat",
            $"{AssetFolder}/GardenOakTree_Leaf2.mat",
            $"{AssetFolder}/GardenOakTree_Bark.mat",
        };

        private static readonly Vector3[] PatioSpots =
        {
            new Vector3(-12.2f, LawnY, 33.4f),
            new Vector3(12.2f, LawnY, 33.4f),
            new Vector3(28.0f, LawnY, -3.5f),
            new Vector3(-28.0f, LawnY, 4.5f),
        };

        private static readonly float[] PatioYaws = { 168f, 192f, -90f, 90f };

        private static readonly Color[] PatioUmbrellaColors =
        {
            new Color(0.10f, 0.84f, 0.90f),
            new Color(0.98f, 0.38f, 0.18f),
            new Color(0.99f, 0.80f, 0.14f),
            new Color(0.96f, 0.30f, 0.56f),
        };

        private readonly struct FencePanelSpec
        {
            public readonly string MeshName;
            public readonly float Span;

            public FencePanelSpec(string meshName, float span)
            {
                MeshName = meshName;
                Span = span;
            }
        }

        private static readonly FencePanelSpec[] FencePanels =
        {
            new FencePanelSpec("Cylinder.031_FENCE_0", 2.94f),
            new FencePanelSpec("Cylinder.033_FENCE_0", 2.95f),
            new FencePanelSpec("Cylinder.034_FENCE_0", 2.97f),
        };

        internal static void Instantiate(Transform parent, Vector3 waterSize)
        {
            if (!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Levels/L1", "Garden");

            DeleteObsoleteAssets();
            ConfigureSky();

            var pool = Matte("Pool Blue", new Color(0.27f, 0.52f, 0.65f));
            var lip = Matte("Pool Lip", new Color(0.59f, 0.78f, 0.80f));
            var grassMat = ConfigureTerrainMaterial();
            var cobbleMat = CreateTexturedLitMaterial("GardenCobble", CobbleDiffPath, CobbleNormalPath,
                new Color(1.00f, 0.97f, 0.90f), 0.12f, 5.5f);

            var root = new GameObject("Garden Backdrop").transform;
            root.SetParent(parent, false);
            var halfX = waterSize.x * 0.5f;
            var halfZ = waterSize.z * 0.5f;

            var fenceMinX = -(halfX + 12.5f);
            var fenceMaxX = halfX + 12.5f;
            var fenceMinZ = -(halfZ + 11.5f);
            var fenceMaxZ = halfZ + 12.5f;

            BuildPool(root, halfX, halfZ, pool, lip);
            BuildGardenTerrain(root, halfX, halfZ, fenceMaxX, fenceMaxZ, grassMat);
            BuildOceanSea(root);
            BuildPerimeterFences(root, halfX, halfZ, fenceMinX, fenceMaxX, fenceMinZ, fenceMaxZ);
            BuildPatioSets(root, cobbleMat);
            var pathPoints = BuildSteppingPaths(root, halfX, halfZ, fenceMaxX, fenceMaxZ, cobbleMat);
            BuildGardenBoulders(root, halfX, halfZ, fenceMaxX, fenceMaxZ, pathPoints);
            BuildGardenFlora(root, halfX, halfZ, fenceMaxX, fenceMaxZ, pathPoints);
            BuildBeachTown(root, halfX, halfZ, fenceMaxX, fenceMinZ, fenceMaxZ);
            BuildBeachProps(root, halfX, halfZ, fenceMaxX, fenceMaxZ);
            BuildGardenTrees(root, halfX, halfZ, fenceMaxX, fenceMaxZ);
            BuildGrassTufts(root, halfX, halfZ, fenceMaxX, fenceMaxZ, pathPoints);
        }

        private static void DeleteObsoleteAssets()
        {
            foreach (var path in ObsoleteAssets)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        private static float SampleGardenHeight(float x, float z, float halfX, float halfZ, float fenceX, float fenceZ) =>
            GardenGrassField.SampleGardenHeight(x, z, halfX, halfZ, fenceX, fenceZ, PatioSpots);

        private static void BuildGardenTerrain(Transform root, float halfX, float halfZ,
            float fenceX, float fenceZ, Material grassMat)
        {
            const int perimCount = 144;
            const int ringCount = 26;
            const float maxExtent = 265f;
            const string meshPath = AssetFolder + "/GardenTerrain.asset";

            var edgeX = halfX + 0.74f;
            var edgeZ = halfZ + 0.74f;
            var perimeter = BuildPoolPerimeter(edgeX, edgeZ, perimCount);

            var vertices = new Vector3[(ringCount + 1) * perimCount];
            var colors = new Color[vertices.Length];
            var indices = new int[ringCount * perimCount * 6];

            for (var r = 0; r <= ringCount; r++)
            {
                var t = r / (float)ringCount;
                var dist = r == 0 ? 0f : Mathf.Pow(t, 2.65f) * (maxExtent - Mathf.Max(edgeX, edgeZ));
                for (var s = 0; s < perimCount; s++)
                {
                    var p = perimeter[s];
                    var posXZ = p.Point + p.Outward * dist;
                    var y = SampleGardenHeight(posXZ.x, posXZ.y, halfX, halfZ, fenceX, fenceZ);
                    var idx = r * perimCount + s;
                    vertices[idx] = new Vector3(posXZ.x, y, posXZ.y);
                    colors[idx] = SampleTerrainSplat(posXZ.x, posXZ.y, halfX, halfZ, fenceX, fenceZ, dist);

                    if (r == ringCount) continue;
                    var next = (s + 1) % perimCount;
                    var tri = idx * 6;
                    indices[tri] = idx;
                    indices[tri + 1] = idx + perimCount;
                    indices[tri + 2] = r * perimCount + next;
                    indices[tri + 3] = r * perimCount + next;
                    indices[tri + 4] = idx + perimCount;
                    indices[tri + 5] = (r + 1) * perimCount + next;
                }
            }

            var mesh = SaveOrReplaceMesh(meshPath, "GardenTerrain", vertices, indices, colors);
            var lawn = new GameObject("Grass lawn");
            lawn.transform.SetParent(root, false);
            var terrain = new GameObject("Garden terrain", typeof(MeshFilter), typeof(MeshRenderer));
            terrain.transform.SetParent(lawn.transform, false);
            terrain.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = terrain.GetComponent<MeshRenderer>();
            mr.sharedMaterial = grassMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private readonly struct PerimSample
        {
            public readonly Vector2 Point;
            public readonly Vector2 Outward;

            public PerimSample(Vector2 point, Vector2 outward)
            {
                Point = point;
                Outward = outward;
            }
        }

        private static PerimSample[] BuildPoolPerimeter(float edgeX, float edgeZ, int count)
        {
            var result = new PerimSample[count];
            var perimeterLen = (edgeX + edgeZ) * 4f;
            for (var i = 0; i < count; i++)
            {
                var d = (i / (float)count) * perimeterLen;
                Vector2 pt;
                if (d < edgeX * 2f)
                    pt = new Vector2(-edgeX + d, edgeZ);
                else if (d < edgeX * 2f + edgeZ * 2f)
                    pt = new Vector2(edgeX, edgeZ - (d - edgeX * 2f));
                else if (d < edgeX * 4f + edgeZ * 2f)
                    pt = new Vector2(edgeX - (d - edgeX * 2f - edgeZ * 2f), -edgeZ);
                else
                    pt = new Vector2(-edgeX, -edgeZ + (d - edgeX * 4f - edgeZ * 2f));

                var norm = new Vector2(
                    Mathf.Abs(pt.x / edgeX) > Mathf.Abs(pt.y / edgeZ) ? Mathf.Sign(pt.x) : pt.x / (edgeX * 1.4f),
                    Mathf.Abs(pt.y / edgeZ) >= Mathf.Abs(pt.x / edgeX) ? Mathf.Sign(pt.y) : pt.y / (edgeZ * 1.4f));
                result[i] = new PerimSample(pt, norm.normalized);
            }
            return result;
        }

        private static float SmoothRange(float edge0, float edge1, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, value));

        private static Color SampleTerrainSplat(float x, float z, float halfX, float halfZ,
            float fenceX, float fenceZ, float distFromPool)
        {
            var fenceMinZ = -(halfZ + 11.5f);
            var dxOut = Mathf.Max(0f, Mathf.Abs(x) - fenceX);
            var dzOut = z >= 0f ? Mathf.Max(0f, z - fenceZ) : Mathf.Max(0f, fenceMinZ - z);
            var distOut = Mathf.Sqrt(dxOut * dxOut + dzOut * dzOut);

            // Outside the fence: 100% golden coastal sand (zero lawn/grass leaks outside the fence curb).
            var outsideSand = SmoothRange(0.05f, 0.55f, distOut);
            var rimSand = (1f - SmoothRange(0.35f, 1.85f, distFromPool)) * 0.84f;
            var sand = Mathf.Clamp01(Mathf.Max(rimSand, outsideSand));

            // G: warm garden soil mulch in smooth radial flower-bed patches and along the inside fence base.
            var dxFence = Mathf.Abs(Mathf.Abs(x) - fenceX);
            var dzFence = z >= 0f ? Mathf.Abs(z - fenceZ) : Mathf.Abs(z - fenceMinZ);
            var fenceDist = Mathf.Min(
                Mathf.Abs(x) <= fenceX + 2f ? dzFence : 999f,
                z >= fenceMinZ - 2f && z <= fenceZ + 2f ? dxFence : 999f);
            var fenceSoil = (1f - SmoothRange(0.15f, 1.30f, fenceDist)) * 0.66f * (1f - outsideSand);
            var bedSoil = 0f;
            var p = new Vector2(x, z);
            var bedCenters = new[]
            {
                new Vector2(0f, halfZ + 7.2f),
                new Vector2(-21.8f, halfZ + 7.0f),
                new Vector2(21.8f, halfZ + 7.0f),
                new Vector2(28.8f, -7.8f),
                new Vector2(28.8f, 4.8f),
                new Vector2(-28.6f, -5.0f),
                new Vector2(-28.6f, 12.5f),
            };
            for (var i = 0; i < bedCenters.Length; i++)
            {
                var d = Vector2.Distance(p, bedCenters[i]);
                bedSoil = Mathf.Max(bedSoil, (1f - SmoothRange(1.4f, 3.0f, d)) * 0.78f);
            }
            var cornerX = Mathf.Max(0f, Mathf.Abs(x) - (fenceX - 8.2f));
            var cornerZ = z >= 0f
                ? Mathf.Max(0f, z - (fenceZ - 8.2f))
                : Mathf.Max(0f, (fenceMinZ + 8.2f) - z);
            if (distOut < 0.2f && cornerX > 0f && cornerZ > 0f)
                bedSoil = Mathf.Max(bedSoil, SmoothRange(0f, 3.6f, Mathf.Min(cornerX, cornerZ)) * 0.76f);
            var soil = Mathf.Clamp01(Mathf.Max(fenceSoil, bedSoil)) * (1f - outsideSand);

            // B: sunlit meadow tint bias.
            var warmth = Mathf.PerlinNoise(x * 0.055f + 91.3f, z * 0.055f + 17.8f);
            // A: soft AO hugging the pool lip and fence line.
            var ao = Mathf.Lerp(0.84f, 1.0f, SmoothRange(0f, 1.1f, distFromPool))
                     * Mathf.Lerp(0.88f, 1.0f, SmoothRange(0f, 0.9f, fenceDist));
            return new Color(sand, soil, warmth, ao);
        }

        private static void BuildPerimeterFences(Transform root, float halfX, float halfZ,
            float minX, float maxX, float minZ, float maxZ)
        {
            var subAssets = AssetDatabase.LoadAllAssetsAtPath(FenceAssetPath);
            var meshes = new Dictionary<string, Mesh>(StringComparer.Ordinal);
            Material sourceFenceMat = null;
            foreach (var asset in subAssets)
            {
                if (asset is Mesh m && m.name.StartsWith("Cylinder.", StringComparison.Ordinal))
                    meshes[m.name] = m;
                else if (sourceFenceMat == null && asset is Material mat && mat.name.Contains("FENCE"))
                    sourceFenceMat = mat;
            }

            if (meshes.Count == 0)
                throw new InvalidOperationException($"No fence panel meshes found inside {FenceAssetPath}.");

            var fenceMat = GetOrCreateFenceMaterial(sourceFenceMat);
            var corners = new[]
            {
                new Vector3(minX, 0f, maxZ),
                new Vector3(maxX, 0f, maxZ),
                new Vector3(maxX, 0f, minZ),
                new Vector3(minX, 0f, minZ),
            };

            for (var side = 0; side < 4; side++)
            {
                var start = corners[side];
                var end = corners[(side + 1) % 4];
                var delta = end - start;
                var totalLen = delta.magnitude;
                var dir = delta / totalLen;

                var fence = new GameObject($"Garden fence {side}").transform;
                fence.SetParent(root, false);
                fence.position = start;
                fence.rotation = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up);

                var cursor = 0f;
                var idx = 0;
                while (cursor < totalLen - 0.05f)
                {
                    var spec = FencePanels[(side * 5 + idx) % FencePanels.Length];
                    if (!meshes.TryGetValue(spec.MeshName, out var panelMesh))
                        panelMesh = meshes.Values.First();

                    var remaining = totalLen - cursor;
                    var panelLen = remaining < spec.Span * 1.15f ? remaining : spec.Span;
                    var segScale = panelLen / spec.Span;
                    var midWorld = start + dir * (cursor + panelLen * 0.5f);
                    var gy = SampleGardenHeight(midWorld.x, midWorld.z, halfX, halfZ, maxX, maxZ);

                    var seg = new GameObject($"Panel {idx}", typeof(MeshFilter), typeof(MeshRenderer));
                    seg.transform.SetParent(fence, false);
                    seg.transform.localPosition = new Vector3(cursor, gy - 0.06f, 0f);
                    seg.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
                    seg.transform.localScale = new Vector3(segScale, 1f, 1.32f);
                    seg.GetComponent<MeshFilter>().sharedMesh = panelMesh;
                    var mr = seg.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = fenceMat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;

                    cursor += panelLen;
                    idx++;
                }
            }
        }

        private static Material GetOrCreateFenceMaterial(Material source)
        {
            const string path = AssetFolder + "/GardenFence.mat";
            var urpLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader.");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit) { name = "GardenFence" };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.shader != urpLit) mat.shader = urpLit;

            if (source != null)
            {
                var baseTex = FindTexture(source, "baseColorTexture", "_BaseMap", "_MainTex");
                if (baseTex != null) mat.SetTexture("_BaseMap", baseTex);
                var normTex = FindTexture(source, "normalTexture", "_BumpMap");
                if (normTex != null)
                {
                    mat.SetTexture("_BumpMap", normTex);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }

            mat.SetColor("_BaseColor", new Color(0.96f, 0.94f, 0.90f, 1f));
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.35f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.20f);
            mat.EnableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildPatioSets(Transform root, Material cobbleMat)
        {
            var patioRoot = new GameObject("Poolside patio").transform;
            patioRoot.SetParent(root, false);

            var patioPrefab = LoadAsset<GameObject>(PatioAssetPath);
            var padMesh = BuildPatioPadMesh(3.25f);
            var umbrellaShader = LoadAsset<Shader>(AssetFolder + "/GardenUmbrella.shader");

            // Extract the original Patio_Umbrella textures once so only the cloth canopy shifts to beach hues.
            Texture2D srcUmbDiff = null;
            Texture2D srcUmbNorm = null;
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(patioPrefab);
            try
            {
                foreach (var mr in probe.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = mr.sharedMaterials.FirstOrDefault(x => x != null && x.name.Contains("Patio_Umbrella"));
                    if (m == null) continue;
                    srcUmbDiff = FindTexture(m, "diffuseTexture", "baseColorTexture", "_BaseMap", "_MainTex");
                    srcUmbNorm = FindTexture(m, "normalTexture", "_BumpMap");
                    break;
                }
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }

            for (var i = 0; i < PatioSpots.Length; i++)
            {
                var spot = PatioSpots[i];
                var pad = new GameObject($"Patio {i} Pad", typeof(MeshFilter), typeof(MeshRenderer));
                pad.transform.SetParent(patioRoot, false);
                pad.transform.position = new Vector3(spot.x, LawnY + 0.015f, spot.z);
                pad.transform.rotation = Quaternion.Euler(0f, i * 41f, 0f);
                pad.GetComponent<MeshFilter>().sharedMesh = padMesh;
                var padMr = pad.GetComponent<MeshRenderer>();
                padMr.sharedMaterial = cobbleMat;
                padMr.shadowCastingMode = ShadowCastingMode.Off;
                padMr.receiveShadows = true;

                var set = (GameObject)PrefabUtility.InstantiatePrefab(patioPrefab, patioRoot);
                set.name = $"Patio Set {i}";
                StripNonVisuals(set);
                EnableShadows(set);
                set.transform.localScale = Vector3.one * 0.020f;
                // Preserve glTFast's -90 X root rotation by pre-multiplying world Y yaw.
                set.transform.localRotation = Quaternion.Euler(0f, PatioYaws[i], 0f) * set.transform.localRotation;

                var umbMat = CreateOrUpdateUmbrellaMaterial($"GardenUmbrella_{i}", umbrellaShader,
                    srcUmbDiff, srcUmbNorm, PatioUmbrellaColors[i]);
                foreach (var mr in set.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    var changed = false;
                    for (var mi = 0; mi < mats.Length; mi++)
                    {
                        if (mats[mi] != null && mats[mi].name.Contains("Patio_Umbrella"))
                        {
                            mats[mi] = umbMat;
                            changed = true;
                        }
                    }
                    if (changed) mr.sharedMaterials = mats;
                }

                UnityEngine.Physics.SyncTransforms();
                var b = BoundsOfVisible(set);
                set.transform.position += new Vector3(spot.x - b.center.x, (LawnY + 0.055f) - b.min.y, spot.z - b.center.z);
            }
        }

        private static Material CreateOrUpdateUmbrellaMaterial(string name, Shader shader,
            Texture2D diff, Texture2D norm, Color canopyColor)
        {
            var path = $"{AssetFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.shader != shader) mat.shader = shader;
            if (diff != null) mat.SetTexture("_BaseMap", diff);
            if (norm != null) mat.SetTexture("_BumpMap", norm);
            mat.SetColor("_UmbrellaColor", canopyColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh BuildPatioPadMesh(float baseRadius)
        {
            const string path = AssetFolder + "/GardenPatioPad.asset";
            const int sides = 24;
            var verts = new Vector3[1 + sides * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[sides * 9];

            verts[0] = new Vector3(0f, 0.05f, 0f);
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < sides; i++)
            {
                var ang = i * Mathf.PI * 2f / sides;
                var r = baseRadius + 0.12f * Mathf.Sin(ang * 5f + 0.7f);
                var c = Mathf.Cos(ang);
                var s = Mathf.Sin(ang);
                verts[1 + i * 2] = new Vector3(c * r, 0.045f, s * r);
                uvs[1 + i * 2] = new Vector2(0.5f + c * 0.5f, 0.5f + s * 0.5f);
                verts[2 + i * 2] = new Vector3(c * (r + 0.30f), -0.09f, s * (r + 0.30f));
                uvs[2 + i * 2] = new Vector2(0.5f + c * 0.55f, 0.5f + s * 0.55f);
            }

            for (var i = 0; i < sides; i++)
            {
                var topA = 1 + i * 2;
                var botA = topA + 1;
                var next = (i + 1) % sides;
                var topB = 1 + next * 2;
                var botB = topB + 1;
                tris[i * 9] = 0; tris[i * 9 + 1] = topB; tris[i * 9 + 2] = topA;
                tris[i * 9 + 3] = topA; tris[i * 9 + 4] = topB; tris[i * 9 + 5] = botA;
                tris[i * 9 + 6] = topB; tris[i * 9 + 7] = botB; tris[i * 9 + 8] = botA;
            }
            return SaveOrReplaceMesh(path, "GardenPatioPad", verts, tris, null, uvs);
        }

        private static List<Vector2> BuildSteppingPaths(Transform root, float halfX, float halfZ,
            float fenceX, float fenceZ, Material cobbleMat)
        {
            const string path = AssetFolder + "/GardenSteppingStones.asset";
            var stoneCenters = new List<Vector2>();
            var specs = new List<(Vector3 pos, float yaw, float rx, float rz)>();

            // North walkway clearly visible across the full width of the match camera, linking NW and NE patios.
            const int northCount = 30;
            for (var i = 0; i < northCount; i++)
            {
                var t = i / (float)(northCount - 1);
                var x = Mathf.Lerp(-(halfX + 2.2f), halfX + 2.2f, t);
                var z = halfZ + 3.1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.42f;
                var y = SampleGardenHeight(x, z, halfX, halfZ, fenceX, fenceZ);
                specs.Add((new Vector3(x, y, z), i * 27f + 8f, 0.94f + (i % 3) * 0.06f, 0.72f + ((i + 1) % 2) * 0.08f));
                stoneCenters.Add(new Vector2(x, z));
            }

            // East continuous walkway curving from South-East to North-East through East close-up and past East Patio.
            const int eastCount = 28;
            for (var i = 0; i < eastCount; i++)
            {
                var t = i / (float)(eastCount - 1);
                var z = Mathf.Lerp(-22f, halfZ + 2.4f, t);
                var bend = z < 4f && z > -13f ? -0.35f : Mathf.Sin(t * Mathf.PI * 3.5f) * 0.45f;
                var x = halfX + 3.05f + bend;
                var y = SampleGardenHeight(x, z, halfX, halfZ, fenceX, fenceZ);
                specs.Add((new Vector3(x, y, z), i * 33f, 0.88f + (i % 2) * 0.10f, 0.76f + (i % 3) * 0.06f));
                stoneCenters.Add(new Vector2(x, z));
            }

            // West continuous walkway linking North-West corner down past West Patio.
            const int westCount = 26;
            for (var i = 0; i < westCount; i++)
            {
                var t = i / (float)(westCount - 1);
                var z = Mathf.Lerp(-20f, halfZ + 2.4f, t);
                var x = -(halfX + 3.05f + Mathf.Cos(t * Mathf.PI * 3.0f) * 0.40f);
                var y = SampleGardenHeight(x, z, halfX, halfZ, fenceX, fenceZ);
                specs.Add((new Vector3(x, y, z), i * 39f + 15f, 0.88f, 0.76f + (i % 3) * 0.05f));
                stoneCenters.Add(new Vector2(x, z));
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const int sides = 10;
            for (var s = 0; s < specs.Count; s++)
            {
                var (pos, yaw, rx, rz) = specs[s];
                var rot = Quaternion.Euler(0f, yaw, 0f);
                var centerIdx = verts.Count;
                verts.Add(pos + new Vector3(0f, 0.065f, 0f));
                uvs.Add(new Vector2(pos.x * 0.22f, pos.z * 0.22f));
                for (var i = 0; i < sides; i++)
                {
                    var a = i * Mathf.PI * 2f / sides;
                    var wobble = 0.90f + 0.14f * Mathf.Sin(a * 3f + s * 1.7f);
                    var localTop = rot * new Vector3(Mathf.Cos(a) * rx * wobble, 0.055f, Mathf.Sin(a) * rz * wobble);
                    var localBot = rot * new Vector3(Mathf.Cos(a) * rx * wobble * 1.12f, -0.09f, Mathf.Sin(a) * rz * wobble * 1.12f);
                    verts.Add(pos + localTop);
                    uvs.Add(new Vector2((pos.x + localTop.x) * 0.22f, (pos.z + localTop.z) * 0.22f));
                    verts.Add(pos + localBot);
                    uvs.Add(new Vector2((pos.x + localBot.x) * 0.22f, (pos.z + localBot.z) * 0.22f));
                }
                for (var i = 0; i < sides; i++)
                {
                    var topA = centerIdx + 1 + i * 2;
                    var botA = topA + 1;
                    var next = (i + 1) % sides;
                    var topB = centerIdx + 1 + next * 2;
                    var botB = topB + 1;
                    tris.Add(centerIdx); tris.Add(topB); tris.Add(topA);
                    tris.Add(topA); tris.Add(topB); tris.Add(botA);
                    tris.Add(topB); tris.Add(botB); tris.Add(botA);
                }
            }

            var mesh = SaveOrReplaceMesh(path, "GardenSteppingStones", verts.ToArray(), tris.ToArray(), null, uvs.ToArray());
            var go = new GameObject("Stepping paths", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = cobbleMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return stoneCenters;
        }

        private static void BuildGardenBoulders(Transform root, float halfX, float halfZ,
            float fenceX, float fenceZ, List<Vector2> pathPoints)
        {
            var rockRoot = new GameObject("Garden stones").transform;
            rockRoot.SetParent(root, false);

            // Warm light sandy limestone URP/Lit materials matching CC0 artist UVs (no stretching).
            var rockMatA = CreateTexturedLitMaterial("GardenRock01", Boulders01DiffPath, Boulders01NormalPath,
                new Color(1.28f, 1.21f, 1.06f), 0.10f, 1f);
            var rockMatB = CreateTexturedLitMaterial("GardenRock03", Boulder03DiffPath, Boulder03NormalPath,
                new Color(1.26f, 1.19f, 1.05f), 0.10f, 1f);

            var rockA = CreateChildPiecePrefab("GardenRockA", Boulders01AssetPath,
                new[] { "namaqualand_boulders_01_a_LOD0" }, rockMatA, targetScale: 1f);
            var rockB = CreateChildPiecePrefab("GardenRockB", Boulders01AssetPath,
                new[] { "namaqualand_boulders_01_b_LOD0" }, rockMatA, targetScale: 1f);
            var rockC = CreateChildPiecePrefab("GardenRockC", Boulder03AssetPath,
                new[] { "namaqualand_boulder_03_1k" }, rockMatB, targetScale: 1f);

            // Small warm sandstone accent rock clusters beside flower beds, patio margins, and fence corners.
            var placements = new (GameObject prefab, Vector2 xz, float yaw, float scale)[]
            {
                // North flower bed accents (visible in match camera)
                (rockC, new Vector2(-5.4f, halfZ + 7.2f), 25f, 0.36f),
                (rockA, new Vector2(-4.4f, halfZ + 6.4f), 90f, 1.55f),
                (rockB, new Vector2(4.9f, halfZ + 7.0f), 145f, 1.50f),
                (rockC, new Vector2(20.5f, halfZ + 6.6f), 210f, 0.34f),
                (rockA, new Vector2(21.4f, halfZ + 5.9f), 310f, 1.45f),
                (rockC, new Vector2(-21.2f, halfZ + 6.8f), 75f, 0.35f),
                (rockB, new Vector2(-22.1f, halfZ + 6.0f), 160f, 1.45f),
                // East close-up zone beside stepping path and East patio
                (rockC, new Vector2(30.4f, -6.2f), 40f, 0.34f),
                (rockA, new Vector2(29.4f, -7.1f), 125f, 1.55f),
                (rockB, new Vector2(31.1f, -5.5f), 220f, 1.30f),
                (rockC, new Vector2(29.2f, 2.8f), 300f, 0.33f),
                (rockA, new Vector2(28.3f, 3.6f), 15f, 1.40f),
                // West & corners
                (rockC, new Vector2(-30.0f, -4.5f), 50f, 0.36f),
                (rockB, new Vector2(-29.1f, -3.7f), 180f, 1.45f),
                (rockC, new Vector2(fenceX - 3.6f, fenceZ - 3.4f), 85f, 0.38f),
                (rockA, new Vector2(fenceX - 4.7f, fenceZ - 3.0f), 195f, 1.55f),
                (rockC, new Vector2(-(fenceX - 3.6f), fenceZ - 3.4f), 265f, 0.38f),
                (rockB, new Vector2(-(fenceX - 4.7f), fenceZ - 3.0f), 35f, 1.55f),
                (rockC, new Vector2(fenceX - 3.6f, -(fenceZ - 3.4f)), 110f, 0.36f),
                (rockC, new Vector2(-(fenceX - 3.6f), -(fenceZ - 3.4f)), 290f, 0.36f),
            };

            for (var i = 0; i < placements.Length; i++)
            {
                var (prefab, xz, yaw, scale) = placements[i];
                var safeXZ = PushClearOfPathsAndPatios(xz, pathPoints, 1.25f, 3.45f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rockRoot);
                go.name = $"Garden rock {i}";
                go.transform.localScale = Vector3.one * scale;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var gy = SampleGardenHeight(safeXZ.x, safeXZ.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(safeXZ.x, gy - 0.04f, safeXZ.y);
            }
        }

        private static void BuildGardenFlora(Transform root, float halfX, float halfZ,
            float fenceX, float fenceZ, List<Vector2> pathPoints)
        {
            var floraRoot = new GameObject("Garden flora").transform;
            floraRoot.SetParent(root, false);

            var foliageShader = LoadAsset<Shader>(AssetFolder + "/GardenFoliage.shader");

            // 1. Alpha-clipped bright fern, gazania, ursinia prefabs
            var fernMat = CreateFoliageMaterial("GardenFern", foliageShader,
                LoadTexture(FernDiffPath, false), LoadTexture(FernAlphaPath, false, linear: true),
                LoadTexture(FernNormalPath, true), new Color(1.22f, 1.52f, 0.98f), cutoff: 0.40f, lift: 0.08f);
            var gazaniaMat = CreateFoliageMaterial("GardenGazania", foliageShader,
                LoadTexture(GazaniaDiffPath, false), LoadTexture(GazaniaAlphaPath, false, linear: true),
                LoadTexture(GazaniaNormalPath, true), new Color(1.38f, 1.40f, 1.15f), cutoff: 0.44f, lift: 0.07f);
            var ursiniaMat = CreateFoliageMaterial("GardenUrsinia", foliageShader,
                LoadTexture(UrsiniaDiffPath, false), LoadTexture(UrsiniaAlphaPath, false, linear: true),
                LoadTexture(UrsiniaNormalPath, true), new Color(1.38f, 1.36f, 1.05f), cutoff: 0.40f, lift: 0.07f);

            var fernPrefabs = new[]
            {
                CreateChildPiecePrefab("GardenFernA", FernAssetPath, new[] { "fern_02_b" }, fernMat, 1f),
                CreateChildPiecePrefab("GardenFernB", FernAssetPath, new[] { "fern_02_c" }, fernMat, 1f),
            };
            var gazaniaPrefabs = new[]
            {
                CreateChildPiecePrefab("GardenGazaniaA", GazaniaAssetPath, new[] { "flower_gazania_h_LOD0" }, gazaniaMat, 1f),
                CreateChildPiecePrefab("GardenGazaniaB", GazaniaAssetPath, new[] { "flower_gazania_g_LOD0" }, gazaniaMat, 1f),
            };
            var ursiniaPrefabs = new[]
            {
                CreateChildPiecePrefab("GardenUrsiniaA", UrsiniaAssetPath, new[] { "flower_ursinia_a_LOD0" }, ursiniaMat, 1f),
                CreateChildPiecePrefab("GardenUrsiniaB", UrsiniaAssetPath, new[] { "flower_ursinia_b_LOD0" }, ursiniaMat, 1f),
            };

            // 2. Vibrant RoseBush color variants (crimson, coral-orange, sunny yellow, hot pink) + bright emerald leaves
            var roseLeafMat = CreateFoliageMaterial("GardenRoseLeaf", foliageShader,
                null, null, null, new Color(0.32f, 0.68f, 0.22f), cutoff: 0.01f, lift: 0.08f, windAmp: 0.02f);
            var roseBarkMat = CreateFoliageMaterial("GardenRoseBark", foliageShader,
                null, null, null, new Color(0.45f, 0.30f, 0.18f), cutoff: 0.01f, lift: 0.04f, windAmp: 0.01f);
            var rosePetals = new[]
            {
                CreateFoliageMaterial("GardenRoseCrimson", foliageShader, null, null, null, new Color(1.00f, 0.16f, 0.28f), 0.01f, 0.10f, 0.025f),
                CreateFoliageMaterial("GardenRoseCoral", foliageShader, null, null, null, new Color(1.00f, 0.44f, 0.16f), 0.01f, 0.10f, 0.025f),
                CreateFoliageMaterial("GardenRoseYellow", foliageShader, null, null, null, new Color(1.00f, 0.84f, 0.14f), 0.01f, 0.10f, 0.025f),
                CreateFoliageMaterial("GardenRosePink", foliageShader, null, null, null, new Color(1.00f, 0.22f, 0.70f), 0.01f, 0.10f, 0.025f),
            };
            var rosePrefabs = new[]
            {
                CreateRoseBushVariantPrefab("GardenRoseBushCrimson", roseBarkMat, roseLeafMat, rosePetals[0]),
                CreateRoseBushVariantPrefab("GardenRoseBushCoral", roseBarkMat, roseLeafMat, rosePetals[1]),
                CreateRoseBushVariantPrefab("GardenRoseBushYellow", roseBarkMat, roseLeafMat, rosePetals[2]),
                CreateRoseBushVariantPrefab("GardenRoseBushPink", roseBarkMat, roseLeafMat, rosePetals[3]),
            };
            var flowerBedPrefabs = new[]
            {
                CreateFlowerBedClusterPrefab("GardenFlowerBedA", rosePrefabs, ursiniaPrefabs, gazaniaPrefabs, seedOffset: 0),
                CreateFlowerBedClusterPrefab("GardenFlowerBedB", rosePrefabs, ursiniaPrefabs, gazaniaPrefabs, seedOffset: 2),
            };

            // 3. Lush bright green RoundedShrub prefab (brightened wrap-lit foliage replacing near-black mats)
            var shrubPrefab = CreateShrubVariantPrefab("GardenRoundedShrub", RoundedShrubAssetPath, foliageShader,
                new Color(0.28f, 0.56f, 0.17f), new Color(0.36f, 0.66f, 0.20f), new Color(0.48f, 0.76f, 0.25f));

            // 4. Potted succulents flanking all 4 Patio Sets
            var pottedPrefab = LoadAsset<GameObject>(PottedPlantAssetPath);
            var potOffsets = new[] { new Vector2(2.35f, -2.0f), new Vector2(2.35f, 2.0f) };
            for (var p = 0; p < PatioSpots.Length; p++)
            {
                var center = PatioSpots[p];
                var rot = Quaternion.Euler(0f, PatioYaws[p], 0f);
                for (var k = 0; k < potOffsets.Length; k++)
                {
                    var off = rot * new Vector3(potOffsets[k].x, 0f, potOffsets[k].y);
                    var worldXZ = new Vector2(center.x + off.x, center.z + off.z);
                    var pot = (GameObject)PrefabUtility.InstantiatePrefab(pottedPrefab, floraRoot);
                    pot.name = $"Potted succulent {p}_{k}";
                    StripNonVisuals(pot);
                    EnableShadows(pot);
                    pot.transform.localScale = Vector3.one * 3.4f;
                    pot.transform.localRotation = Quaternion.Euler(0f, p * 47f + k * 90f, 0f);
                    UnityEngine.Physics.SyncTransforms();
                    var b = BoundsOfVisible(pot);
                    var gy = SampleGardenHeight(worldXZ.x, worldXZ.y, halfX, halfZ, fenceX, fenceZ);
                    pot.transform.position += new Vector3(worldXZ.x - b.center.x, gy - b.min.y, worldXZ.y - b.center.z);
                }
            }

            // 5. Large colorful Flower Beds across North lawn (readable from match camera), East/West flanks & corners
            var bedCenters = new[]
            {
                new Vector2(0f, halfZ + 7.2f),        // North-Center hero bed between both North patios
                new Vector2(-21.8f, halfZ + 7.0f),    // North-West flower bed
                new Vector2(21.8f, halfZ + 7.0f),     // North-East flower bed
                new Vector2(28.8f, -7.8f),            // East foreground bed (after-ground.jpg)
                new Vector2(28.8f, 4.8f),             // East north-side bed
                new Vector2(-28.6f, -5.0f),           // West south bed
                new Vector2(-28.6f, 12.5f),           // West north bed
                new Vector2(fenceX - 5.2f, fenceZ - 4.4f),
                new Vector2(-(fenceX - 5.2f), fenceZ - 4.4f),
            };
            for (var bIdx = 0; bIdx < bedCenters.Length; bIdx++)
            {
                var pos = PushClearOfPathsAndPatios(bedCenters[bIdx], pathPoints, 1.85f, 3.85f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(flowerBedPrefabs[bIdx % flowerBedPrefabs.Length], floraRoot);
                go.name = $"Flower bed {bIdx}";
                var scale = bIdx < 3 ? 1.12f : 1.00f;
                go.transform.localScale = Vector3.one * scale;
                go.transform.localRotation = Quaternion.Euler(0f, bIdx * 57f, 0f);
                var gy = SampleGardenHeight(pos.x, pos.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(pos.x, gy - 0.04f, pos.y);
            }

            // 6. Bright alpha-clipped ferns framing East close-up, poolside beds, and corners
            var fernSpots = new[]
            {
                new Vector2(29.8f, -8.5f), new Vector2(26.4f, -7.1f), new Vector2(27.8f, -9.8f),
                new Vector2(30.6f, 2.0f), new Vector2(25.8f, 14.5f),
                new Vector2(-5.5f, halfZ + 6.4f), new Vector2(5.4f, halfZ + 6.5f),
                new Vector2(-17.8f, halfZ + 5.8f), new Vector2(17.8f, halfZ + 5.8f),
                new Vector2(-29.5f, -7.2f), new Vector2(-30.0f, 10.5f),
                new Vector2(fenceX - 3.6f, fenceZ - 3.9f), new Vector2(-(fenceX - 3.6f), fenceZ - 3.9f),
                new Vector2(fenceX - 3.6f, -(fenceZ - 3.9f)), new Vector2(-(fenceX - 3.6f), -(fenceZ - 3.9f)),
            };
            for (var i = 0; i < fernSpots.Length; i++)
            {
                var pos = PushClearOfPathsAndPatios(fernSpots[i], pathPoints, 1.25f, 3.45f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fernPrefabs[i % fernPrefabs.Length], floraRoot);
                go.name = $"Garden fern {i}";
                go.transform.localScale = Vector3.one * (1.35f + (i % 3) * 0.22f);
                go.transform.localRotation = Quaternion.Euler(0f, i * 53f, 0f);
                var gy = SampleGardenHeight(pos.x, pos.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(pos.x, gy - 0.025f, pos.y);
            }

            // 7. Full lush bright-green RoundedShrub bushes along all 4 interior fence lines
            var shrubSpots = new[]
            {
                new Vector2(-29f, fenceZ - 1.9f), new Vector2(-16.5f, fenceZ - 1.9f), new Vector2(-6.5f, fenceZ - 1.8f),
                new Vector2(6.5f, fenceZ - 1.8f), new Vector2(16.5f, fenceZ - 1.9f), new Vector2(29f, fenceZ - 1.9f),
                new Vector2(fenceX - 1.9f, 22f), new Vector2(fenceX - 1.9f, 9f), new Vector2(fenceX - 1.9f, -11f), new Vector2(fenceX - 1.9f, -24f),
                new Vector2(-(fenceX - 1.9f), 22f), new Vector2(-(fenceX - 1.9f), -8f), new Vector2(-(fenceX - 1.9f), -24f),
                new Vector2(-20f, -(fenceZ - 2.0f)), new Vector2(-6f, -(fenceZ - 2.0f)), new Vector2(6f, -(fenceZ - 2.0f)), new Vector2(20f, -(fenceZ - 2.0f)),
            };
            for (var i = 0; i < shrubSpots.Length; i++)
            {
                var pos = shrubSpots[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(shrubPrefab, floraRoot);
                go.name = $"Garden shrub {i}";
                go.transform.localScale = Vector3.one * (0.95f + (i % 3) * 0.22f);
                go.transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                var gy = SampleGardenHeight(pos.x, pos.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(pos.x, gy - 0.04f, pos.y);
            }
        }

        private static void BuildOceanSea(Transform root)
        {
            const int nx = 76;
            const int nz = 76;
            const float minX = -280f;
            const float maxX = 160f;
            const float minZ = -160f;
            const float maxZ = 280f;
            const string meshPath = AssetFolder + "/OceanSea.asset";
            const string matPath = AssetFolder + "/OceanSea.mat";

            var verts = new List<Vector3>((nx + 1) * (nz + 1));
            var colors = new List<Color>((nx + 1) * (nz + 1));
            var tris = new List<int>(nx * nz * 6);
            var gridIndices = new int[(nx + 1) * (nz + 1)];
            for (var i = 0; i < gridIndices.Length; i++) gridIndices[i] = -1;

            var cellDists = new float[(nx + 1) * (nz + 1)];
            for (var iz = 0; iz <= nz; iz++)
            {
                var tz = iz / (float)nz;
                var z = Mathf.Lerp(minZ, maxZ, tz);
                for (var ix = 0; ix <= nx; ix++)
                {
                    var tx = ix / (float)nx;
                    var x = Mathf.Lerp(minX, maxX, tx);
                    cellDists[iz * (nx + 1) + ix] = GardenGrassField.SampleShoreSignedDist(x, z);
                }
            }

            int GetOrAddVert(int ix, int iz)
            {
                var cell = iz * (nx + 1) + ix;
                if (gridIndices[cell] >= 0) return gridIndices[cell];
                var x = Mathf.Lerp(minX, maxX, ix / (float)nx);
                var z = Mathf.Lerp(minZ, maxZ, iz / (float)nz);
                var d = cellDists[cell];
                var depth01 = Mathf.Clamp01(-d / 26f);
                var surfFade = Mathf.Clamp01(-d / 5.5f);
                var vIdx = verts.Count;
                verts.Add(new Vector3(x, GardenGrassField.SeaLevelY, z));
                colors.Add(new Color(depth01, surfFade, 0f, 1f));
                gridIndices[cell] = vIdx;
                return vIdx;
            }

            for (var iz = 0; iz < nz; iz++)
            {
                for (var ix = 0; ix < nx; ix++)
                {
                    var d00 = cellDists[iz * (nx + 1) + ix];
                    var d10 = cellDists[iz * (nx + 1) + (ix + 1)];
                    var d01 = cellDists[(iz + 1) * (nx + 1) + ix];
                    var d11 = cellDists[(iz + 1) * (nx + 1) + (ix + 1)];
                    if (d00 > 4.0f && d10 > 4.0f && d01 > 4.0f && d11 > 4.0f) continue;

                    var v00 = GetOrAddVert(ix, iz);
                    var v10 = GetOrAddVert(ix + 1, iz);
                    var v01 = GetOrAddVert(ix, iz + 1);
                    var v11 = GetOrAddVert(ix + 1, iz + 1);
                    tris.Add(v00); tris.Add(v01); tris.Add(v10);
                    tris.Add(v10); tris.Add(v01); tris.Add(v11);
                }
            }

            var mesh = SaveOrReplaceMesh(meshPath, "OceanSea", verts.ToArray(), tris.ToArray(), colors.ToArray());
            var shader = LoadAsset<Shader>(AssetFolder + "/BeachSea.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "OceanSea" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetColor("_ShallowColor", new Color(0.22f, 0.80f, 0.82f, 1f));
            mat.SetColor("_MidColor", new Color(0.05f, 0.56f, 0.78f, 1f));
            mat.SetColor("_DeepColor", new Color(0.03f, 0.34f, 0.64f, 1f));
            mat.SetColor("_FoamColor", new Color(0.97f, 0.99f, 1.00f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.70f, 0.86f, 0.96f, 1f));
            EditorUtility.SetDirty(mat);

            var seaGo = new GameObject("Ocean sea", typeof(MeshFilter), typeof(MeshRenderer));
            seaGo.transform.SetParent(root, false);
            seaGo.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = seaGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void BuildBeachTown(Transform root, float halfX, float halfZ,
            float fenceX, float fenceMinZ, float fenceMaxZ)
        {
            var wallShader = LoadAsset<Shader>(AssetFolder + "/BeachBuildingWall.shader");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(AssetFolder + "/TownWall.mat");
            if (wallMat == null)
            {
                wallMat = new Material(wallShader) { name = "TownWall" };
                AssetDatabase.CreateAsset(wallMat, AssetFolder + "/TownWall.mat");
            }
            else if (wallMat.shader != wallShader)
            {
                wallMat.shader = wallShader;
            }
            wallMat.SetTexture("_BaseMap", LoadTexture(PlasterDiffPath, isNormal: false));
            wallMat.SetTexture("_BumpMap", LoadTexture(PlasterNormalPath, isNormal: true));
            wallMat.SetTexture("_RoughMap", LoadTexture(PlasterRoughPath, isNormal: false, linear: true));
            wallMat.SetFloat("_UVScale", 0.24f);
            wallMat.SetFloat("_ShadowLift", 0.20f);
            wallMat.SetColor("_HorizonColor", new Color(0.70f, 0.86f, 0.96f, 1f));
            EditorUtility.SetDirty(wallMat);

            var awningMat = AssetDatabase.LoadAssetAtPath<Material>(AssetFolder + "/TownAwning.mat");
            if (awningMat == null)
            {
                awningMat = new Material(wallShader) { name = "TownAwning" };
                AssetDatabase.CreateAsset(awningMat, AssetFolder + "/TownAwning.mat");
            }
            else if (awningMat.shader != wallShader)
            {
                awningMat.shader = wallShader;
            }
            awningMat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            awningMat.SetTexture("_BumpMap", null);
            awningMat.SetFloat("_UVScale", 1f);
            awningMat.SetFloat("_ShadowLift", 0.24f);
            awningMat.SetColor("_HorizonColor", new Color(0.70f, 0.86f, 0.96f, 1f));
            EditorUtility.SetDirty(awningMat);

            var trimMat = Matte("TownTrim", new Color(0.95f, 0.95f, 0.92f));
            trimMat.SetFloat("_Smoothness", 0.18f);
            var glassMat = Matte("TownGlass", new Color(0.11f, 0.29f, 0.42f));
            glassMat.SetFloat("_Smoothness", 0.88f);
            glassMat.SetFloat("_Metallic", 0.34f);
            var markingMat = Matte("TownMarkings", new Color(0.97f, 0.98f, 0.96f));
            markingMat.SetFloat("_Smoothness", 0.15f);

            var roofMat = CreateTexturedLitMaterial("TownRoof", RoofTilesDiffPath, RoofTilesNormalPath,
                new Color(1.52f, 0.74f, 0.50f), 0.16f, 0.32f);
            var sidewalkMat = CreateTexturedLitMaterial("TownSidewalk", CobbleDiffPath, CobbleNormalPath,
                new Color(1.08f, 1.04f, 0.96f), 0.14f, 0.22f);
            var asphaltMat = CreateTexturedLitMaterial("TownAsphalt", AsphaltDiffPath, AsphaltNormalPath,
                new Color(0.64f, 0.67f, 0.72f), 0.18f, 0.22f);

            var townGo = new GameObject("Beach town", typeof(BeachTownScenery));
            townGo.transform.SetParent(root, false);
            townGo.GetComponent<BeachTownScenery>().Configure(
                halfX, halfZ, fenceX, fenceMinZ, fenceMaxZ,
                wallMat, trimMat, glassMat, roofMat, awningMat, sidewalkMat, asphaltMat, markingMat);
        }

        private static void BuildBeachProps(Transform root, float halfX, float halfZ, float fenceX, float fenceZ)
        {
            var propsRoot = new GameObject("Beach props").transform;
            propsRoot.SetParent(root, false);

            // 1. CC0 Fishing boat normalized to ~9.2m bow (+Z) and seated at SeaLevelY waterline
            var boatPrefab = CreateNormalizedBoatPrefab("GardenFishingBoat", FishingBoatAssetPath, targetLength: 9.2f);
            var boatSpots = new[]
            {
                (new Vector2(-35.5f, 77.0f), 55f),
                (new Vector2(-72.0f, 10.0f), 22f),
            };
            for (var i = 0; i < boatSpots.Length; i++)
            {
                var (xz, yaw) = boatSpots[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(boatPrefab, propsRoot);
                go.name = $"Fishing boat {i}";
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.position = new Vector3(xz.x, GardenGrassField.SeaLevelY, xz.y);
            }

            // 2. Composed Beach Umbrella + 2 Sun Loungers sets along the Left & North-Left golden sandy beach
            var setAPrefab = CreateBeachUmbrellaSetPrefab("BeachUmbrellaSetA", new Color(0.08f, 0.80f, 0.86f));
            var setBPrefab = CreateBeachUmbrellaSetPrefab("BeachUmbrellaSetB", new Color(0.98f, 0.44f, 0.20f));
            var umbrellaSpots = new[]
            {
                (setAPrefab, new Vector2(-44.5f, -12.0f), -90f),
                (setBPrefab, new Vector2(-45.5f, 7.0f),  -92f),
                (setAPrefab, new Vector2(-44.0f, 25.0f), -85f),
                (setBPrefab, new Vector2(-33.5f, 47.0f), 0f),
                (setAPrefab, new Vector2(-20.0f, 47.5f), -6f),
                (setBPrefab, new Vector2(-6.5f,  48.0f), 8f),
            };
            for (var i = 0; i < umbrellaSpots.Length; i++)
            {
                var (pf, xz, yaw) = umbrellaSpots[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, propsRoot);
                go.name = $"Beach umbrella set {i}";
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var gy = SampleGardenHeight(xz.x, xz.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(xz.x, gy - 0.05f, xz.y);
            }
        }

        private static GameObject CreateNormalizedBoatPrefab(string prefabName, string glbPath, float targetLength)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var srcPrefab = LoadAsset<GameObject>(glbPath);
            var inner = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            var wrapper = new GameObject(prefabName);
            try
            {
                StripNonVisuals(inner);
                EnableShadows(inner);
                inner.transform.SetParent(wrapper.transform, false);
                UnityEngine.Physics.SyncTransforms();
                var rawBounds = BoundsOfVisible(inner);
                if (rawBounds.size.x > rawBounds.size.z)
                    inner.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                UnityEngine.Physics.SyncTransforms();
                rawBounds = BoundsOfVisible(inner);
                var scale = targetLength / Mathf.Max(0.01f, rawBounds.size.z);
                inner.transform.localScale = Vector3.one * scale;
                UnityEngine.Physics.SyncTransforms();
                var scaled = BoundsOfVisible(inner);
                var waterlineY = scaled.min.y + scaled.size.y * 0.16f;
                inner.transform.localPosition -= new Vector3(scaled.center.x, waterlineY, scaled.center.z);
                return SavePrefabAsset(prefabPath, wrapper);
            }
            finally
            {
                Object.DestroyImmediate(wrapper);
            }
        }

        private static GameObject CreateBeachUmbrellaSetPrefab(string prefabName, Color accentColor)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var umbSrc = LoadAsset<GameObject>(BeachUmbrellaAssetPath);
            var lngSrc = LoadAsset<GameObject>(SunLoungerAssetPath);
            var accentMat = Matte($"{prefabName}_Canopy", accentColor);
            accentMat.SetFloat("_Smoothness", 0.16f);

            var root = new GameObject(prefabName);
            try
            {
                // Ground-anchored beach umbrella scaled to 2.95m tall with vibrant beach accent canopy
                var umbWrap = new GameObject("Umbrella");
                umbWrap.transform.SetParent(root.transform, false);
                var umb = (GameObject)PrefabUtility.InstantiatePrefab(umbSrc, umbWrap.transform);
                StripNonVisuals(umb);
                EnableShadows(umb);
                UnityEngine.Physics.SyncTransforms();
                var ub = BoundsOfVisible(umb);
                var uScale = 2.95f / Mathf.Max(0.01f, ub.size.y);
                umb.transform.localScale = Vector3.one * uScale;
                UnityEngine.Physics.SyncTransforms();
                ub = BoundsOfVisible(umb);
                umb.transform.localPosition -= new Vector3(ub.center.x, ub.min.y + 0.08f, ub.center.z);
                foreach (var mr in umb.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    var changed = false;
                    for (var i = 0; i < mats.Length; i++)
                    {
                        var n = mats[i] != null ? mats[i].name.ToLowerInvariant() : string.Empty;
                        if (n.Contains("fabric") || n.Contains("canopy") || n.Contains("cloth") || n.Contains("umbrella"))
                        {
                            mats[i] = accentMat;
                            changed = true;
                        }
                    }
                    if (!changed && mats.Length > 0 && mr.bounds.center.y > 1.1f)
                    {
                        mats[0] = accentMat;
                        changed = true;
                    }
                    if (changed) mr.sharedMaterials = mats;
                }

                // Pair of reclining sun loungers on left and right facing the sea
                var xOffsets = new[] { -1.05f, 1.05f };
                for (var k = 0; k < xOffsets.Length; k++)
                {
                    var lngWrap = new GameObject($"Lounger_{k}");
                    lngWrap.transform.SetParent(root.transform, false);
                    var lng = (GameObject)PrefabUtility.InstantiatePrefab(lngSrc, lngWrap.transform);
                    StripNonVisuals(lng);
                    EnableShadows(lng);
                    UnityEngine.Physics.SyncTransforms();
                    var lb = BoundsOfVisible(lng);
                    if (lb.size.x > lb.size.z)
                        lng.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    UnityEngine.Physics.SyncTransforms();
                    lb = BoundsOfVisible(lng);
                    var lScale = 2.10f / Mathf.Max(0.01f, lb.size.z);
                    lng.transform.localScale = Vector3.one * lScale;
                    UnityEngine.Physics.SyncTransforms();
                    lb = BoundsOfVisible(lng);
                    lng.transform.localPosition = new Vector3(xOffsets[k] - lb.center.x, -lb.min.y, 0.2f - lb.center.z);
                }

                return SavePrefabAsset(prefabPath, root);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildGardenTrees(Transform root, float halfX, float halfZ, float fenceX, float fenceZ)
        {
            var treesRoot = new GameObject("Garden trees").transform;
            treesRoot.SetParent(root, false);

            var foliageShader = LoadAsset<Shader>(AssetFolder + "/GardenFoliage.shader");
            var palmPrefab = CreateCoconutPalmPrefab("GardenCoconutPalm", foliageShader);

            var pachiraLeafMat = CreateFoliageMaterial("GardenPachiraLeaf", foliageShader,
                LoadTexture(PachiraLeavesDiffPath, false), LoadTexture(PachiraLeavesAlphaPath, false, linear: true),
                LoadTexture(PachiraLeavesNormalPath, true), new Color(1.25f, 1.48f, 0.96f), cutoff: 0.38f, lift: 0.08f, windAmp: 0.025f);
            var pachiraBarkMat = CreateTexturedLitMaterial("GardenPachiraBark", PachiraBarkDiffPath, PachiraBarkNormalPath,
                new Color(0.96f, 0.90f, 0.84f), 0.14f, 1f);
            var pachiraD = CreatePachiraVariantPrefab("GardenPachiraTreeD",
                "pachira_aquatica_01_bark_d", "pachira_aquatica_01_leaves_d", pachiraBarkMat, pachiraLeafMat);
            var pachiraC = CreatePachiraVariantPrefab("GardenPachiraTreeC",
                "pachira_aquatica_01_bark_c", "pachira_aquatica_01_leaves_c", pachiraBarkMat, pachiraLeafMat);

            // Neat tropical Pachira street trees lined cleanly along the East coastal sidewalk & NE promenade
            var pachiras = new[]
            {
                (pachiraD, new Vector2(51.4f, -14.0f), 3.4f, 35f),
                (pachiraC, new Vector2(51.4f, -2.5f),  4.0f, 120f),
                (pachiraD, new Vector2(51.4f, 9.0f),   3.5f, 200f),
                (pachiraC, new Vector2(51.4f, 20.5f),  4.1f, 260f),
                (pachiraD, new Vector2(51.4f, 32.0f),  3.5f, 55f),
                (pachiraC, new Vector2(51.4f, 43.0f),  4.0f, 165f),
                (pachiraD, new Vector2(44.0f, 51.0f),  3.4f, 95f),
            };
            for (var i = 0; i < pachiras.Length; i++)
            {
                var (pf, xz, scale, yaw) = pachiras[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, treesRoot);
                go.name = $"Pachira tree {i}";
                go.transform.localScale = Vector3.one * scale;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var gy = SampleGardenHeight(xz.x, xz.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(xz.x, gy - 0.08f, xz.y);
            }

            // Curved Coconut Palms framing West sandy beach, North-Left bay beach, and Far-Right coastal promenade
            var palms = new[]
            {
                // West sandy beach palms leaning gracefully toward sea (-X)
                (new Vector2(-39.5f, -30.0f), 0.72f, 45f),
                (new Vector2(-41.0f, -18.5f), 0.78f, 95f),
                (new Vector2(-42.5f, -5.0f),  0.74f, 65f),
                (new Vector2(-40.5f, 9.0f),   0.80f, 110f),
                (new Vector2(-43.0f, 22.0f),  0.76f, 75f),
                (new Vector2(-41.5f, 34.5f),  0.82f, 125f),
                (new Vector2(-38.0f, 43.5f),  0.75f, 145f),
                // North-Left bay beach palms (leaving clean open sea window around x = -28..-8 for match camera)
                (new Vector2(-32.5f, 44.0f),  0.78f, 155f),
                (new Vector2(-13.5f, 44.5f),  0.76f, 200f),
                (new Vector2(2.5f,   45.5f),  0.80f, 185f),
                // Far-Right promenade palms framing the curving bayfront street
                (new Vector2(11.5f,  46.0f),  0.74f, 165f),
                (new Vector2(21.0f,  46.5f),  0.76f, 210f),
                (new Vector2(31.0f,  46.0f),  0.78f, 190f),
                (new Vector2(37.2f,  43.0f),  0.76f, 235f),
                // South beach edge accents
                (new Vector2(-24.0f, -43.5f), 0.74f, 340f),
                (new Vector2(22.0f,  -43.5f), 0.74f, 20f),
            };
            for (var i = 0; i < palms.Length; i++)
            {
                var (xz, scale, yaw) = palms[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(palmPrefab, treesRoot);
                go.name = $"Coconut palm {i}";
                go.transform.localScale = Vector3.one * scale;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var gy = SampleGardenHeight(xz.x, xz.y, halfX, halfZ, fenceX, fenceZ);
                go.transform.position = new Vector3(xz.x, gy - 0.12f, xz.y);
            }
        }

        private static void BuildGrassTufts(Transform root, float halfX, float halfZ,
            float fenceX, float fenceZ, List<Vector2> pathPoints)
        {
            const string meshPath = AssetFolder + "/GardenGrassTufts.asset";
            const string matPath = AssetFolder + "/GardenGrassTufts.mat";

            // Lightweight serialized fallback mesh (~12 tufts, < 20 KB); GardenGrassField builds 3,600 clumps at runtime.
            var fallbackVerts = new Vector3[3];
            var fallbackColors = new[] { Color.green, Color.green, Color.green };
            var fallbackTris = new[] { 0, 1, 2 };
            var fallbackMesh = SaveOrReplaceMesh(meshPath, "GardenGrassTufts", fallbackVerts, fallbackTris, fallbackColors);

            var shader = LoadAsset<Shader>(AssetFolder + "/GardenTuftWind.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "GardenGrassTufts" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            var go = new GameObject("Grass tufts", typeof(MeshFilter), typeof(MeshRenderer), typeof(GardenGrassField));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshFilter>().sharedMesh = fallbackMesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var field = go.GetComponent<GardenGrassField>();
            field.Configure(halfX, halfZ, fenceX, fenceZ, PatioSpots, 3.40f, pathPoints.ToArray(), 1.10f, 90158);
        }

        private static Vector2 PushClearOfPathsAndPatios(Vector2 xz, List<Vector2> pathPoints,
            float minPathDist, float minPatioDist)
        {
            for (var iter = 0; iter < 3; iter++)
            {
                foreach (var p in PatioSpots)
                {
                    var d = xz - new Vector2(p.x, p.z);
                    if (d.magnitude < minPatioDist && d.sqrMagnitude > 0.0001f)
                        xz = new Vector2(p.x, p.z) + d.normalized * minPatioDist;
                }
                foreach (var sc in pathPoints)
                {
                    var d = xz - sc;
                    if (d.magnitude < minPathDist)
                    {
                        var dir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
                        xz = sc + dir * minPathDist;
                    }
                }
            }
            return xz;
        }

        private static GameObject CreateChildPiecePrefab(string prefabName, string sourcePath,
            string[] childNames, Material overrideMat, float targetScale)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var srcPrefab = LoadAsset<GameObject>(sourcePath);
            var tempSrc = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            var wrapper = new GameObject(prefabName);
            try
            {
                var renderers = tempSrc.GetComponentsInChildren<MeshRenderer>(true);
                var combined = new Bounds();
                var hasBounds = false;
                var spawned = new List<GameObject>();

                foreach (var n in childNames)
                {
                    var mr = renderers.FirstOrDefault(r =>
                        r.name == n ||
                        (r.GetComponent<MeshFilter>() is MeshFilter filter &&
                         filter.sharedMesh != null && filter.sharedMesh.name == n))
                        ?? throw new InvalidOperationException($"Missing piece '{n}' in {sourcePath}.");
                    var mf = mr.GetComponent<MeshFilter>();
                    var child = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer));
                    child.transform.SetParent(wrapper.transform, false);
                    child.transform.position = mr.transform.position;
                    child.transform.rotation = mr.transform.rotation;
                    child.transform.localScale = mr.transform.lossyScale * targetScale;
                    child.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var dstMr = child.GetComponent<MeshRenderer>();
                    dstMr.sharedMaterials = Enumerable.Repeat(overrideMat, Mathf.Max(1, mf.sharedMesh.subMeshCount)).ToArray();
                    dstMr.shadowCastingMode = ShadowCastingMode.On;
                    dstMr.receiveShadows = true;
                    spawned.Add(child);
                }

                UnityEngine.Physics.SyncTransforms();
                foreach (var c in spawned)
                {
                    var b = c.GetComponent<MeshRenderer>().bounds;
                    if (!hasBounds) { combined = b; hasBounds = true; }
                    else combined.Encapsulate(b);
                }
                var shift = new Vector3(-combined.center.x, -combined.min.y, -combined.center.z);
                foreach (var c in spawned) c.transform.position += shift;

                return SavePrefabAsset(prefabPath, wrapper);
            }
            finally
            {
                Object.DestroyImmediate(tempSrc);
                Object.DestroyImmediate(wrapper);
            }
        }

        private static GameObject CreatePachiraVariantPrefab(string prefabName, string barkChild, string leafChild,
            Material barkMat, Material leafMat)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var srcPrefab = LoadAsset<GameObject>(PachiraAssetPath);
            var tempSrc = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            var wrapper = new GameObject(prefabName);
            try
            {
                var renderers = tempSrc.GetComponentsInChildren<MeshRenderer>(true);
                var list = new List<(string name, Material mat)> { (barkChild, barkMat), (leafChild, leafMat) };
                var combined = new Bounds();
                var hasBounds = false;
                var spawned = new List<GameObject>();

                foreach (var (cname, mat) in list)
                {
                    var mr = renderers.First(r => r.name == cname);
                    var mf = mr.GetComponent<MeshFilter>();
                    var child = new GameObject(cname, typeof(MeshFilter), typeof(MeshRenderer));
                    child.transform.SetParent(wrapper.transform, false);
                    child.transform.position = mr.transform.position;
                    child.transform.rotation = mr.transform.rotation;
                    child.transform.localScale = mr.transform.lossyScale;
                    child.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var dstMr = child.GetComponent<MeshRenderer>();
                    dstMr.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, mf.sharedMesh.subMeshCount)).ToArray();
                    dstMr.shadowCastingMode = ShadowCastingMode.On;
                    dstMr.receiveShadows = true;
                    spawned.Add(child);
                }

                UnityEngine.Physics.SyncTransforms();
                // Anchor horizontally by the trunk piece so crowns overhang naturally.
                var trunkBounds = spawned[0].GetComponent<MeshRenderer>().bounds;
                foreach (var c in spawned)
                {
                    var b = c.GetComponent<MeshRenderer>().bounds;
                    if (!hasBounds) { combined = b; hasBounds = true; }
                    else combined.Encapsulate(b);
                }
                var shift = new Vector3(-trunkBounds.center.x, -trunkBounds.min.y, -trunkBounds.center.z);
                foreach (var c in spawned) c.transform.position += shift;

                return SavePrefabAsset(prefabPath, wrapper);
            }
            finally
            {
                Object.DestroyImmediate(tempSrc);
                Object.DestroyImmediate(wrapper);
            }
        }

        private static GameObject CreateRoseBushVariantPrefab(string prefabName,
            Material barkMat, Material leafMat, Material petalMat)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var srcPrefab = LoadAsset<GameObject>(RoseBushAssetPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            try
            {
                StripNonVisuals(go);
                EnableShadows(go);
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    for (var i = 0; i < mats.Length; i++)
                    {
                        var n = mats[i] != null ? mats[i].name.ToLowerInvariant() : string.Empty;
                        if (n.Contains("petal")) mats[i] = petalMat;
                        else if (n.Contains("bark")) mats[i] = barkMat;
                        else mats[i] = leafMat;
                    }
                    mr.sharedMaterials = mats;
                }
                return SavePrefabAsset(prefabPath, go);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static GameObject CreateFlowerBedClusterPrefab(string prefabName,
            GameObject[] roses, GameObject[] ursinias, GameObject[] gazanias, int seedOffset)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var root = new GameObject(prefabName);
            try
            {
                var roseOffsets = new[]
                {
                    new Vector2(0.00f, 0.05f),
                    new Vector2(-0.98f, -0.45f),
                    new Vector2(0.96f, -0.38f),
                    new Vector2(-0.08f, 1.02f),
                };
                for (var r = 0; r < roseOffsets.Length; r++)
                {
                    var rp = roses[(r + seedOffset) % roses.Length];
                    var child = (GameObject)PrefabUtility.InstantiatePrefab(rp, root.transform);
                    child.name = $"Rose_{r}";
                    child.transform.localPosition = new Vector3(roseOffsets[r].x, 0f, roseOffsets[r].y);
                    child.transform.localRotation = Quaternion.Euler(0f, (r + seedOffset) * 78f, 0f);
                    child.transform.localScale = Vector3.one * (1.32f + ((r + seedOffset) % 3) * 0.08f);
                }

                var flowerOffsets = new[]
                {
                    new Vector2(-1.42f, -0.95f),
                    new Vector2(1.42f, -0.92f),
                    new Vector2(-1.35f, 0.95f),
                    new Vector2(1.38f, 0.92f),
                };
                for (var f = 0; f < flowerOffsets.Length; f++)
                {
                    var isUrsinia = (f + seedOffset) % 2 == 0;
                    var fp = isUrsinia ? ursinias[f % ursinias.Length] : gazanias[f % gazanias.Length];
                    var child = (GameObject)PrefabUtility.InstantiatePrefab(fp, root.transform);
                    child.name = $"BorderFlower_{f}";
                    child.transform.localPosition = new Vector3(flowerOffsets[f].x, 0f, flowerOffsets[f].y);
                    child.transform.localRotation = Quaternion.Euler(0f, f * 93f + seedOffset * 37f, 0f);
                    child.transform.localScale = Vector3.one * (isUrsinia ? 2.60f : 1.72f);
                }

                return SavePrefabAsset(prefabPath, root);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateShrubVariantPrefab(string prefabName, string glbPath, Shader foliageShader,
            Color tone0Color, Color tone1Color, Color tone2Color, float lift = 0.07f)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var m0 = CreateFoliageMaterial($"{prefabName}_Leaf0", foliageShader, null, null, null, tone0Color, 0.01f, lift, 0.025f);
            var m1 = CreateFoliageMaterial($"{prefabName}_Leaf1", foliageShader, null, null, null, tone1Color, 0.01f, lift, 0.025f);
            var m2 = CreateFoliageMaterial($"{prefabName}_Leaf2", foliageShader, null, null, null, tone2Color, 0.01f, lift, 0.025f);
            var bark = CreateFoliageMaterial($"{prefabName}_Bark", foliageShader, null, null, null,
                new Color(0.42f, 0.28f, 0.16f), 0.01f, 0.04f, 0.008f);

            var srcPrefab = LoadAsset<GameObject>(glbPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            try
            {
                StripNonVisuals(go);
                EnableShadows(go);
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    for (var i = 0; i < mats.Length; i++)
                    {
                        var n = mats[i] != null ? mats[i].name : string.Empty;
                        if (n.Contains("bark")) mats[i] = bark;
                        else if (n.Contains("0.048")) mats[i] = m0;
                        else if (n.Contains("0.083")) mats[i] = m1;
                        else mats[i] = m2;
                    }
                    mr.sharedMaterials = mats;
                }
                return SavePrefabAsset(prefabPath, go);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static GameObject CreateCoconutPalmPrefab(string prefabName, Shader foliageShader)
        {
            var prefabPath = $"{AssetFolder}/{prefabName}.prefab";
            var srcPrefab = LoadAsset<GameObject>(CoconutPalmAssetPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab);
            try
            {
                StripNonVisuals(go);
                EnableShadows(go);
                var leafletMat = CreateFoliageMaterial("GardenCoconutLeaflet", foliageShader, null, null, null,
                    new Color(0.32f, 0.64f, 0.18f), cutoff: 0.01f, lift: 0.08f, windAmp: 0.03f);
                var rachisMat = CreateFoliageMaterial("GardenCoconutRachis", foliageShader, null, null, null,
                    new Color(0.45f, 0.70f, 0.22f), cutoff: 0.01f, lift: 0.06f, windAmp: 0.025f);

                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    var changed = false;
                    for (var i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        var n = mats[i].name;
                        if (n.Contains("leaflet", StringComparison.OrdinalIgnoreCase))
                        {
                            mats[i] = leafletMat;
                            changed = true;
                        }
                        else if (n.Contains("rachis", StringComparison.OrdinalIgnoreCase))
                        {
                            mats[i] = rachisMat;
                            changed = true;
                        }
                    }
                    if (changed) mr.sharedMaterials = mats;
                }
                return SavePrefabAsset(prefabPath, go);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static GameObject SavePrefabAsset(string prefabPath, GameObject instance)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            if (existing != null) EditorUtility.SetDirty(saved);
            return saved;
        }

        private static Mesh SaveOrReplaceMesh(string path, string name, Vector3[] vertices, int[] triangles,
            Color[] colors = null, Vector2[] uvs = null)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            if (colors != null) mesh.colors = colors;
            if (uvs != null) mesh.uv = uvs;
            mesh.RecalculateNormals();
            if (uvs != null) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material ConfigureTerrainMaterial()
        {
            const string path = AssetFolder + "/Grass.mat";
            var shader = LoadAsset<Shader>(AssetFolder + "/GardenGrass.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = "Grass" };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            var grassDiff = LoadTexture(GrassDiffPath, isNormal: false);
            var grassNorm = LoadTexture(GrassNormalPath, isNormal: true);
            var grassRough = LoadTexture(GrassRoughPath, isNormal: false, linear: true);
            var sandDiff = LoadTexture(CoastSandDiffPath, isNormal: false);
            var sandNorm = LoadTexture(CoastSandNormalPath, isNormal: true);

            mat.SetColor("_BaseColor", new Color(0.82f, 1.06f, 0.78f, 1f));
            mat.SetColor("_SandColor", new Color(1.58f, 1.46f, 1.18f, 1f));
            mat.SetColor("_SoilColor", new Color(0.40f, 0.27f, 0.16f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.70f, 0.86f, 0.96f, 1f));
            mat.SetFloat("_SeaLevel", GardenGrassField.SeaLevelY);
            mat.SetTexture("_GrassMap", grassDiff);
            mat.SetTexture("_GrassNormal", grassNorm);
            mat.SetTexture("_GrassRough", grassRough);
            mat.SetTexture("_SandMap", sandDiff);
            mat.SetTexture("_SandNormal", sandNorm);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateFoliageMaterial(string name, Shader shader, Texture2D baseMap,
            Texture2D alphaMap, Texture2D normalMap, Color tint, float cutoff, float lift, float windAmp = 0.02f)
        {
            var path = $"{AssetFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", baseMap != null ? baseMap : Texture2D.whiteTexture);
            mat.SetTexture("_AlphaMap", alphaMap != null ? alphaMap : Texture2D.whiteTexture);
            mat.SetFloat("_UseAlphaMap", alphaMap != null ? 1f : 0f);
            mat.SetTexture("_BumpMap", normalMap);
            mat.SetFloat("_BumpScale", normalMap != null ? 0.9f : 0f);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Lift", lift);
            mat.SetFloat("_WindAmp", windAmp);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTexturedLitMaterial(string name, string diffPath, string normalPath,
            Color tint, float smoothness, float tiling)
        {
            var path = $"{AssetFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader.");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            var diff = LoadTexture(diffPath, isNormal: false);
            var norm = LoadTexture(normalPath, isNormal: true);
            mat.SetTexture("_BaseMap", diff);
            mat.SetTexture("_BumpMap", norm);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_BumpScale", 1.0f);
            mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
            mat.EnableKeyword("_NORMALMAP");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadTexture(string path, bool isNormal, bool linear = false)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter
                ?? throw new InvalidOperationException($"Missing texture: {path}");
            var targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var targetSrgb = !isNormal && !linear;
            if (importer.textureType != targetType ||
                importer.sRGBTexture != targetSrgb ||
                importer.wrapMode != TextureWrapMode.Repeat ||
                importer.anisoLevel != 8 ||
                !importer.mipmapEnabled ||
                importer.maxTextureSize < 2048)
            {
                importer.textureType = targetType;
                importer.sRGBTexture = targetSrgb;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D FindTexture(Material mat, params string[] nameFragments)
        {
            var shader = mat.shader;
            var count = shader.GetPropertyCount();
            for (var f = 0; f < nameFragments.Length; f++)
            {
                var frag = nameFragments[f];
                for (var i = 0; i < count; i++)
                {
                    if (shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                    var prop = shader.GetPropertyName(i);
                    if (prop.IndexOf(frag, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        mat.GetTexture(prop) is Texture2D tex)
                        return tex;
                }
            }
            return null;
        }

        private static void StripNonVisuals(GameObject root)
        {
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var cam in root.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(cam);
            foreach (var l in root.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            foreach (var a in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);
        }

        private static void EnableShadows(GameObject root)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
        }

        private static Bounds BoundsOfVisible(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(false);
            var b = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void BuildPool(Transform root, float halfX, float halfZ, Material body, Material lip)
        {
            var rim = new GameObject("Low pool rim").transform;
            rim.SetParent(root, false);
            for (var side = 0; side < 4; side++)
            {
                var isLong = side % 2 == 1;
                var edge = isLong ? halfX : halfZ;
                var length = (isLong ? halfZ : halfX) * 2f;
                var wall = new GameObject($"Pool side {side}").transform;
                wall.SetParent(rim, false);
                wall.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                wall.localPosition = wall.localRotation * new Vector3(0f, 0f, edge + 0.33f);
                Cube(wall, "Pool wall", new Vector3(0f, -0.2f, 0f),
                    new Vector3(length + 0.72f, 2.9f, 0.9f), body);
                Cube(wall, "Soft top lip", new Vector3(0f, 1.44f, 0f),
                    new Vector3(length + 0.72f, 0.48f, 1.15f), lip);
            }
            for (var corner = 0; corner < 4; corner++)
            {
                var x = corner % 2 == 0 ? halfX : -halfX;
                var z = corner < 2 ? halfZ : -halfZ;
                Shape(rim, $"Rounded pool corner {corner}", PrimitiveType.Cylinder,
                    new Vector3(x, 1.44f, z), Quaternion.identity, new Vector3(1.6f, 0.24f, 1.6f), lip);
            }
        }

        private static Transform Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material) =>
            Shape(parent, name, PrimitiveType.Cube, position, Quaternion.identity, scale, material);

        private static Transform Shape(Transform parent, string name, PrimitiveType primitive, Vector3 position,
            Quaternion rotation, Vector3 scale, Material material, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go.transform;
        }

        private static void ConfigureSky()
        {
            var path = AssetFolder + "/Garden Sky.mat";
            var shader = LoadAsset<Shader>(AssetFolder + "/GardenSky.shader");
            var clouds = LoadAsset<Texture2D>(AssetFolder + "/Garden Clouds.png");
            var sun = LoadAsset<Texture2D>(AssetFolder + "/Garden Sun.png");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "Garden Sky" };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            material.SetColor("_HorizonColor", new Color(0.70f, 0.86f, 0.96f, 1f));
            material.SetColor("_ZenithColor", new Color(0.20f, 0.56f, 0.92f, 1f));
            material.SetTexture("_CloudMap", clouds);
            material.SetTexture("_SunMap", sun);
            var sunLight = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional);
            if (sunLight != null)
                material.SetVector("_SunDirection", -sunLight.transform.forward);
            EditorUtility.SetDirty(material);
            RenderSettings.skybox = material;
        }

        private static Material Matte(string name, Color color)
        {
            var path = $"{AssetFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            material.color = color;
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T LoadAsset<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Missing asset: {path}");
    }
}
