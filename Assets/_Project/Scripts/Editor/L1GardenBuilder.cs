using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SquishyBump.Editor
{
    internal static class L1GardenBuilder
    {
        private const string AssetFolder = "Assets/_Project/Art/Levels/L1/Garden";

        internal static void Instantiate(Transform parent, Vector3 waterSize)
        {
            if (!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Levels/L1", "Garden");

            ConfigureSky();
            var grassTexture = LoadGrassTexture();
            var turf = Grass("Grass", new Color(0.33f, 0.55f, 0.23f), grassTexture);
            var stripe = Grass("Grass Stripe", new Color(0.37f, 0.59f, 0.26f), grassTexture);
            var timber = Matte("Fence Wood", new Color(0.54f, 0.34f, 0.19f));
            var pool = Matte("Pool Blue", new Color(0.27f, 0.52f, 0.65f));
            var cushion = Matte("Patio Stone", new Color(0.75f, 0.66f, 0.54f));
            var foliage = Matte("Hedge Leaves", new Color(0.20f, 0.40f, 0.20f));
            var canvas = Matte("Parasol Canvas", new Color(0.86f, 0.47f, 0.25f));
            var lip = Matte("Pool Lip", new Color(0.59f, 0.78f, 0.80f));

            var root = new GameObject("Garden Backdrop").transform;
            root.SetParent(parent, false);
            var halfX = waterSize.x * 0.5f;
            var halfZ = waterSize.z * 0.5f;
            BuildPool(root, halfX, halfZ, pool, lip);

            // The turf ends at the outer pool wall. The opening lets the water rise independently.
            const float lawnY = 1.23f;
            const float lawnExtent = 600f;
            var lawn = new GameObject("Grass lawn").transform;
            lawn.SetParent(root, false);
            var lawnEdgeX = halfX + 0.74f;
            var lawnEdgeZ = halfZ + 0.74f;
            var sideLength = lawnExtent - lawnEdgeX;
            var endLength = lawnExtent - lawnEdgeZ;
            foreach (var sign in new[] { -1f, 1f })
            {
                Cube(lawn, sign < 0f ? "West lawn" : "East lawn",
                    new Vector3(sign * (lawnEdgeX + sideLength * 0.5f), lawnY - 0.5f, 0f),
                    new Vector3(sideLength, 1f, lawnExtent * 2f), turf);
                Cube(lawn, sign < 0f ? "South lawn" : "North lawn",
                    new Vector3(0f, lawnY - 0.5f, sign * (lawnEdgeZ + endLength * 0.5f)),
                    new Vector3(lawnEdgeX * 2f, 1f, endLength), turf);
                for (var i = 0; i < 3; i++)
                    Cube(lawn, $"Lawn stripe {sign} {i}",
                        new Vector3(sign * (lawnEdgeX + 3.2f + i * 10f), lawnY + 0.01f, 0f),
                        new Vector3(4.7f, 0.01f, 138f), stripe);
            }

            BuildSeating(root, new Vector3(halfX + 3.6f, lawnY, -8f), timber, canvas, cushion);

            var tuftMesh = LoadGrassTuft();
            const float margin = 9f;
            for (var side = 0; side < 4; side++)
            {
                var fence = new GameObject($"Garden fence {side}").transform;
                fence.SetParent(root, false);
                fence.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                var frontOrBack = side % 2 == 0;
                var depth = (frontOrBack ? halfZ : halfX) + margin;
                var length = ((frontOrBack ? halfX : halfZ) + margin) * 2f;
                fence.localPosition = fence.localRotation * new Vector3(0f, lawnY, depth);
                BuildFence(fence, length, timber);
                CombineFence(fence, timber, side);

                var planter = new GameObject($"Planted border {side}").transform;
                planter.SetParent(root, false);
                planter.localRotation = fence.localRotation;
                planter.localPosition = fence.localPosition - fence.forward * 1.5f;
                var planterLength = length - 11f;
                Cube(planter, "Raised wooden planter", new Vector3(0f, 0.26f, 0f),
                    new Vector3(planterLength, 0.52f, 1.5f), timber);
                for (var i = 0; i < Mathf.CeilToInt(planterLength / 2.8f); i++)
                {
                    var x = (i + 0.5f) * 2.8f - planterLength * 0.5f;
                    Shape(planter, $"Clipped shrub {i}", PrimitiveType.Sphere, new Vector3(x, 0.94f, 0f),
                        new Vector3(3.1f, 1.06f + (i % 3) * 0.19f, 1.6f), foliage);
                }
                for (var i = 0; i < 6; i++)
                {
                    var x = Mathf.Lerp(-planterLength * 0.42f, planterLength * 0.42f, i / 5f);
                    Shape(planter, $"Grass rise {i}", PrimitiveType.Sphere, new Vector3(x, -0.055f, -1.28f),
                        new Vector3(3.6f, 0.24f, 1.22f), turf);

                    var tuft = new GameObject($"Grass tuft {i}", typeof(MeshFilter), typeof(MeshRenderer));
                    tuft.transform.SetParent(planter, false);
                    tuft.transform.localPosition = new Vector3(x + (i % 2 == 0 ? 0.32f : -0.44f), 0.05f, -1.42f);
                    tuft.transform.localRotation = Quaternion.Euler(0f, i * 37f + side * 19f, 0f);
                    tuft.GetComponent<MeshFilter>().sharedMesh = tuftMesh;
                    var renderer = tuft.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = i % 3 == 0 ? stripe : turf;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        private static void BuildSeating(Transform root, Vector3 position, Material wood, Material canvas, Material stone)
        {
            var seating = new GameObject("Poolside seating").transform;
            seating.SetParent(root, false);
            seating.localPosition = position;
            for (var i = 0; i < 2; i++)
            {
                var chair = new GameObject($"Sun lounger {i}").transform;
                chair.SetParent(seating, false);
                chair.localPosition = new Vector3(0f, 0f, (i * 2f - 1f) * 2.25f);
                chair.localRotation = Quaternion.Euler(0f, 90f, 0f);
                Cube(chair, "Wood frame", new Vector3(0f, 0.23f, 0f), new Vector3(1.13f, 0.46f, 2.65f), wood);
                Cube(chair, "Seat cushion", new Vector3(0f, 0.5f, 0.15f), new Vector3(1f, 0.16f, 1.8f), stone);
                var back = Cube(chair, "Reclined cushion", new Vector3(0f, 0.86f, -0.85f),
                    new Vector3(1f, 0.16f, 1.14f), stone);
                back.localRotation = Quaternion.Euler(32f, 0f, 0f);
            }

            Shape(seating, "Parasol foot", PrimitiveType.Cylinder, new Vector3(0.45f, 0.1f, 0f),
                new Vector3(0.8f, 0.1f, 0.8f), stone);
            Shape(seating, "Parasol pole", PrimitiveType.Cylinder, new Vector3(0.45f, 1.55f, 0f),
                new Vector3(0.11f, 1.5f, 0.11f), wood);
            Shape(seating, "Parasol canopy", PrimitiveType.Sphere, new Vector3(0.45f, 2.99f, 0f),
                new Vector3(3.6f, 0.55f, 3.6f), canvas);
        }

        private static void BuildFence(Transform fence, float length, Material wood)
        {
            const float picketHeight = 2.6f;
            var sections = Mathf.CeilToInt(length / 4f);
            var spacing = length / sections;
            for (var section = 0; section < sections; section++)
            {
                var start = -length * 0.5f + section * spacing;
                Cube(fence, $"Fence post {section}", new Vector3(start, 1.52f, 0f),
                    new Vector3(0.31f, 3.04f, 0.37f), wood);
                for (var picket = 1; picket <= 4; picket++)
                {
                    var x = start + spacing * picket / 5f;
                    Cube(fence, $"Picket {section}-{picket}", new Vector3(x, picketHeight * 0.5f, -0.12f),
                        new Vector3(0.56f, picketHeight, 0.18f), wood);
                    var tip = Cube(fence, $"Picket cap {section}-{picket}", new Vector3(x, picketHeight, -0.12f),
                        new Vector3(0.396f, 0.396f, 0.18f), wood);
                    tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
                }
            }
            foreach (var height in new[] { 0.72f, 1.95f })
                Cube(fence, $"Fence rail {height}", new Vector3(0f, height, 0.07f),
                    new Vector3(length, 0.23f, 0.22f), wood);
        }

        private static void CombineFence(Transform fence, Material wood, int side)
        {
            var filters = fence.GetComponentsInChildren<MeshFilter>();
            var parts = new CombineInstance[filters.Length];
            for (var i = 0; i < filters.Length; i++)
            {
                parts[i].mesh = filters[i].sharedMesh;
                parts[i].transform = fence.worldToLocalMatrix * filters[i].transform.localToWorldMatrix;
            }

            var combined = new Mesh { name = fence.name };
            combined.CombineMeshes(parts);
            var path = $"{AssetFolder}/Fence {side}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(combined, path);
                mesh = combined;
            }
            else
            {
                EditorUtility.CopySerialized(combined, mesh);
                Object.DestroyImmediate(combined);
            }

            foreach (var part in filters) Object.DestroyImmediate(part.gameObject);
            fence.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = fence.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = wood;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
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
                    new Vector3(x, 1.44f, z), new Vector3(1.6f, 0.24f, 1.6f), lip);
            }
        }

        private static Transform Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material) =>
            Shape(parent, name, PrimitiveType.Cube, position, scale, material);

        private static Transform Shape(Transform parent, string name, PrimitiveType primitive, Vector3 position,
            Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        private static Mesh LoadGrassTuft()
        {
            var path = AssetFolder + "/Grass Tuft.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            var vertices = new Vector3[33];
            var indices = new int[66];
            for (var i = 0; i < 11; i++)
            {
                var angle = i * 137.5f * Mathf.Deg2Rad;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var cross = Vector3.Cross(Vector3.up, direction);
                var foot = direction * (0.026f + i % 5 * 0.048f);
                var offset = i * 3;
                vertices[offset] = foot - cross * 0.022f;
                vertices[offset + 1] = foot + cross * 0.022f;
                vertices[offset + 2] = foot + direction * 0.12f + Vector3.up * (0.18f + i % 4 * 0.055f);
                var triangle = i * 6;
                indices[triangle] = indices[triangle + 3] = offset;
                indices[triangle + 1] = indices[triangle + 5] = offset + 1;
                indices[triangle + 2] = indices[triangle + 4] = offset + 2;
            }

            var mesh = new Mesh { name = "Grass Tuft", vertices = vertices, triangles = indices };
            var normals = new Vector3[vertices.Length];
            for (var i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void ConfigureSky()
        {
            const string materialPath = AssetFolder + "/Garden Sky.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetFolder + "/GardenSky.shader")
                ?? throw new InvalidOperationException("Missing Map 1 sky shader.");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (sky == null)
            {
                sky = new Material(shader) { name = "Garden Sky" };
                AssetDatabase.CreateAsset(sky, materialPath);
            }

            sky.SetTexture("_CloudMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder + "/Garden Clouds.png"));
            sky.SetTexture("_SunMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetFolder + "/Garden Sun.png"));
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
                sky.SetVector("_SunDirection", -sun.transform.forward);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }

        private static Texture2D LoadGrassTexture()
        {
            const string path = AssetFolder + "/Grass005_Color.jpg";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter
                ?? throw new InvalidOperationException("Missing Map 1 grass texture.");
            if (importer.wrapMode != TextureWrapMode.Repeat || importer.anisoLevel != 8 || !importer.mipmapEnabled)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Grass(string name, Color color, Texture2D texture)
        {
            var material = Matte(name, color);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetFolder + "/GardenGrass.shader")
                ?? throw new InvalidOperationException("Missing Map 1 grass shader.");
            if (material.shader != shader || material.GetTexture("_GrassMap") != texture)
            {
                material.shader = shader;
                material.SetColor("_BaseColor", color);
                material.SetTexture("_GrassMap", texture);
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static Material Matte(string name, Color color)
        {
            var path = $"{AssetFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader.");
            material = new Material(shader) { name = name, color = color };
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.16f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
