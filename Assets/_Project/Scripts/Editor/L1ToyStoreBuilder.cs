using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SquishyBump.Editor
{
    internal static class L1ToyStoreBuilder
    {
        internal const string AssetFolder = "Assets/_Project/Art/Levels/L1/ToyStore";

        internal static void Instantiate(Transform parent, Vector3 waterSize)
        {
            if (!AssetDatabase.IsValidFolder(AssetFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Levels/L1", "ToyStore");

            var cream = Matte("Cream", new Color(0.76f, 0.70f, 0.61f));
            var floor = Matte("Warm Floor", new Color(0.67f, 0.56f, 0.46f));
            var mint = Matte("Mint", new Color(0.46f, 0.65f, 0.60f));
            var pool = Matte("Pool Blue", new Color(0.27f, 0.52f, 0.65f));
            var rail = Matte("Pool Lip", new Color(0.59f, 0.78f, 0.80f));
            var lilac = Matte("Lilac", new Color(0.54f, 0.50f, 0.66f));
            var peach = Matte("Peach", new Color(0.76f, 0.52f, 0.45f));
            var toyColors = new[] { mint, lilac, peach, cream };

            var root = new GameObject("Toy Store Backdrop");
            try
            {
                var halfX = waterSize.x * 0.5f;
                var halfZ = waterSize.z * 0.5f;
                BuildPool(root.transform, halfX, halfZ, pool, rail);

                var roomX = halfX + 9f;
                var roomZ = halfZ + 8f;
                Cube(root.transform, "Shop floor", new Vector3(0f, -1.65f, 0f),
                    new Vector3(roomX * 2f, 0.65f, roomZ * 2f), floor);
                for (var side = 0; side < 4; side++)
                {
                    var wall = new GameObject($"Wall {side}").transform;
                    wall.SetParent(root.transform, false);
                    wall.localRotation = Quaternion.Euler(0f, 90f * side, 0f);
                    var length = (side % 2 == 0 ? roomX : roomZ) * 2f;
                    var depth = side % 2 == 0 ? roomZ : roomX;
                    wall.localPosition = wall.localRotation * new Vector3(0f, 0f, depth);

                    Cube(wall, "Plaster", new Vector3(0f, 8.5f, 0f), new Vector3(length, 20f, 0.65f), cream);
                    Cube(wall, "Painted lower wall", new Vector3(0f, 1.3f, -0.37f),
                        new Vector3(length, 5.1f, 0.2f), mint);
                    Cube(wall, "Chair rail", new Vector3(0f, 3.95f, -0.48f),
                        new Vector3(length, 0.29f, 0.3f), rail);
                    Cube(wall, "Upper trim", new Vector3(0f, 14.8f, -0.38f),
                        new Vector3(length, 0.5f, 0.26f), rail);

                    BuildShelf(wall, "Left toy shelf", -length * 0.24f, 0, floor, cream, toyColors);
                    BuildShelf(wall, "Right toy shelf", length * 0.24f, side + 1, floor, cream, toyColors);
                }

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, AssetFolder + "/ToyStoreBackdrop.prefab");
                if (prefab == null) throw new InvalidOperationException("Could not save L1 toy store backdrop.");
                PrefabUtility.InstantiatePrefab(prefab, parent);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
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
                Cube(wall, "Inflatable wall", new Vector3(0f, -0.2f, 0f),
                    new Vector3(length + 0.72f, 2.4f, 0.9f), body);
                Cube(wall, "Soft top lip", new Vector3(0f, 1.13f, 0f),
                    new Vector3(length + 0.72f, 0.48f, 1.15f), lip);
            }
            for (var corner = 0; corner < 4; corner++)
            {
                var x = corner % 2 == 0 ? halfX : -halfX;
                var z = corner < 2 ? halfZ : -halfZ;
                Shape(rim, $"Rounded pool corner {corner}", PrimitiveType.Cylinder,
                    new Vector3(x, 1.13f, z), new Vector3(1.6f, 0.24f, 1.6f), lip);
            }
        }

        private static void BuildShelf(Transform wall, string name, float x, int variety, Material wood,
            Material trim, Material[] toys)
        {
            var rack = new GameObject(name).transform;
            rack.SetParent(wall, false);
            rack.localPosition = new Vector3(x, -1.3f, -2f);
            Cube(rack, "Backboard", new Vector3(0f, 5f, 1.42f), new Vector3(12f, 10f, 0.35f), wood);
            for (var side = 0; side < 2; side++)
                Cube(rack, $"Frame {side}", new Vector3(side == 0 ? -6f : 6f, 5f, 0f),
                    new Vector3(0.45f, 10.3f, 3.1f), trim);
            for (var row = 0; row < 4; row++)
                Cube(rack, $"Shelf board {row}", new Vector3(0f, row * 3.3f, 0f),
                    new Vector3(12.4f, 0.28f, 3.1f), trim);

            for (var row = 0; row < 3; row++)
            {
                var y = row * 3.3f + 0.14f;
                var toy = new GameObject($"Display toys {row}").transform;
                toy.SetParent(rack, false);
                toy.localPosition = new Vector3(0f, y, -0.24f);
                var first = toys[(variety + row) % toys.Length];
                var second = toys[(variety + row + 1) % toys.Length];
                var third = toys[(variety + row + 2) % toys.Length];

                var package = Cube(toy, "Toy box", new Vector3(-3.6f, 1.08f, 0f),
                    new Vector3(2.5f, 2.16f, 1.75f), first);
                package.localRotation = Quaternion.Euler(0f, (row - 1) * 9f, 0f);
                Cube(package, "Pastel package panel", new Vector3(0f, 0.02f, -0.51f),
                    new Vector3(0.69f, 0.63f, 0.035f), trim);
                if ((variety + row) % 2 == 0)
                {
                    Shape(toy, "Ball", PrimitiveType.Sphere, new Vector3(0.2f, 0.97f, 0f),
                        new Vector3(1.9f, 1.9f, 1.9f), second);
                    Shape(toy, "Stacking base", PrimitiveType.Cylinder, new Vector3(3.42f, 0.31f, 0f),
                        new Vector3(2.7f, 0.31f, 2.7f), third);
                    Shape(toy, "Stacking middle", PrimitiveType.Cylinder, new Vector3(3.42f, 0.91f, 0f),
                        new Vector3(2.05f, 0.29f, 2.05f), first);
                    Shape(toy, "Stacking cap", PrimitiveType.Sphere, new Vector3(3.42f, 1.57f, 0f),
                        new Vector3(1.25f, 0.83f, 1.25f), second);
                }
                else
                {
                    Cube(toy, "Block", new Vector3(0.15f, 0.65f, 0.12f),
                        new Vector3(2.1f, 1.3f, 1.65f), second);
                    var block = Cube(toy, "Top block", new Vector3(0.48f, 1.78f, 0.12f),
                        new Vector3(1.34f, 0.96f, 1.35f), third);
                    block.localRotation = Quaternion.Euler(0f, 17f, 0f);
                    Shape(toy, "Tumbler", PrimitiveType.Capsule, new Vector3(3.3f, 1.18f, 0.1f),
                        new Vector3(1.65f, 1.15f, 1.65f), first);
                }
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
