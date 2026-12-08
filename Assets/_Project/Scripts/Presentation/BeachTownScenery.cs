using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Generates batched collider-free meshes for Map 1's exterior coastal boulevard, seawall, and Vietnamese beach-town skyline.
    /// </summary>
    [ExecuteAlways]
    public sealed class BeachTownScenery : MonoBehaviour
    {
        private struct BuildingSpec
        {
            public float X;
            public float Z;
            public float Yaw;
            public float Width;
            public float Depth;
            public int Storeys;
            public bool PitchedRoof;
            public Color WallColor;
            public Color AwningColor;
        }

        private class MeshAcc
        {
            public readonly List<Vector3> Verts = new List<Vector3>(16384);
            public readonly List<Vector3> Normals = new List<Vector3>(16384);
            public readonly List<Vector2> Uvs = new List<Vector2>(16384);
            public readonly List<Color> Colors = new List<Color>(16384);
            public readonly List<int>[] SubTris;

            public MeshAcc(int subMeshCount)
            {
                SubTris = new List<int>[subMeshCount];
                for (var i = 0; i < subMeshCount; i++)
                    SubTris[i] = new List<int>(4096);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh
                {
                    name = name,
                    indexFormat = IndexFormat.UInt32,
                    hideFlags = HideFlags.DontSave,
                    subMeshCount = SubTris.Length
                };
                mesh.SetVertices(Verts);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uvs);
                mesh.SetColors(Colors);
                for (var i = 0; i < SubTris.Length; i++)
                    mesh.SetTriangles(SubTris[i], i, false);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        [SerializeField] private float halfX = 21.806f;
        [SerializeField] private float halfZ = 27f;
        [SerializeField] private float fenceX = 34.306f;
        [SerializeField] private float fenceMinZ = -38.5f;
        [SerializeField] private float fenceMaxZ = 39.5f;

        [SerializeField] private Material wallMat;
        [SerializeField] private Material trimMat;
        [SerializeField] private Material glassMat;
        [SerializeField] private Material roofMat;
        [SerializeField] private Material awningMat;
        [SerializeField] private Material sidewalkMat;
        [SerializeField] private Material asphaltMat;
        [SerializeField] private Material markingMat;

        private Mesh _buildingsMesh;
        private Mesh _roadMesh;

        /// <summary>
        /// Assigns bounds and materials, then rebuilds the coastal town and road meshes.
        /// </summary>
        public void Configure(
            float halfX, float halfZ, float fenceX, float fenceMinZ, float fenceMaxZ,
            Material wallMat, Material trimMat, Material glassMat, Material roofMat,
            Material awningMat, Material sidewalkMat, Material asphaltMat, Material markingMat)
        {
            this.halfX = halfX;
            this.halfZ = halfZ;
            this.fenceX = fenceX;
            this.fenceMinZ = fenceMinZ;
            this.fenceMaxZ = fenceMaxZ;
            this.wallMat = wallMat;
            this.trimMat = trimMat;
            this.glassMat = glassMat;
            this.roofMat = roofMat;
            this.awningMat = awningMat;
            this.sidewalkMat = sidewalkMat;
            this.asphaltMat = asphaltMat;
            this.markingMat = markingMat;
            Rebuild();
        }

        private void OnEnable() => Rebuild();

        private void OnDisable()
        {
            ClearChildMesh("TownBuildings", _buildingsMesh);
            ClearChildMesh("TownRoadAndSeawall", _roadMesh);
            DestroyRuntimeMesh(ref _buildingsMesh);
            DestroyRuntimeMesh(ref _roadMesh);
        }

        /// <summary>
        /// Rebuilds the batched runtime meshes for buildings and coastal streets.
        /// </summary>
        public void Rebuild()
        {
            if (wallMat == null || trimMat == null || glassMat == null || roofMat == null ||
                awningMat == null || sidewalkMat == null || asphaltMat == null || markingMat == null)
                return;

            DestroyRuntimeMesh(ref _buildingsMesh);
            DestroyRuntimeMesh(ref _roadMesh);

            _buildingsMesh = BuildBuildingsMesh();
            _roadMesh = BuildRoadAndSeawallMesh();

            AssignChild("TownBuildings", _buildingsMesh,
                new[] { wallMat, trimMat, glassMat, roofMat, awningMat }, ShadowCastingMode.On);
            AssignChild("TownRoadAndSeawall", _roadMesh,
                new[] { sidewalkMat, asphaltMat, markingMat, trimMat }, ShadowCastingMode.Off);
        }

        private void AssignChild(string childName, Mesh mesh, Material[] mats, ShadowCastingMode castMode)
        {
            var child = transform.Find(childName);
            GameObject go;
            if (child == null)
            {
                go = new GameObject(childName, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
            }
            else
            {
                go = child.gameObject;
            }

            var mf = go.GetComponent<MeshFilter>();
            var mr = go.GetComponent<MeshRenderer>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = mesh;
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = castMode;
            mr.receiveShadows = true;
        }

        private void ClearChildMesh(string childName, Mesh target)
        {
            var child = transform.Find(childName);
            if (child == null || target == null) return;
            var mf = child.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh == target)
                mf.sharedMesh = null;
        }

        private static void DestroyRuntimeMesh(ref Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
            mesh = null;
        }

        private Mesh BuildBuildingsMesh()
        {
            // Submeshes: 0 = Wall (pastel vertex color), 1 = Trim/Balcony, 2 = Glass, 3 = Terracotta Roof, 4 = Awning
            var acc = new MeshAcc(5);

            var cYellow = new Color(1.00f, 0.86f, 0.46f);
            var cWhite = new Color(0.96f, 0.97f, 0.95f);
            var cPeach = new Color(0.99f, 0.72f, 0.58f);
            var cSky = new Color(0.68f, 0.86f, 0.98f);
            var cCream = new Color(0.98f, 0.91f, 0.76f);
            var cMint = new Color(0.68f, 0.92f, 0.83f);

            var aTurq = new Color(0.08f, 0.74f, 0.78f);
            var aCoral = new Color(0.96f, 0.42f, 0.24f);
            var aSun = new Color(0.98f, 0.78f, 0.16f);
            var aNavy = new Color(0.14f, 0.44f, 0.78f);

            var specs = new[]
            {
                // Far-Right Crescent Bayfront — front row aligned to shopfront sidewalk (z ~ 63.2), visible with full rooflines in match, intro & wide
                new BuildingSpec { X = 13.5f, Z = 67.2f, Yaw = 192f, Width = 7.6f, Depth = 8.8f, Storeys = 3, PitchedRoof = true, WallColor = cYellow, AwningColor = aTurq },
                new BuildingSpec { X = 22.5f, Z = 68.5f, Yaw = 186f, Width = 8.6f, Depth = 9.6f, Storeys = 4, PitchedRoof = false, WallColor = cWhite, AwningColor = aCoral },
                new BuildingSpec { X = 31.8f, Z = 68.0f, Yaw = 181f, Width = 8.0f, Depth = 9.0f, Storeys = 2, PitchedRoof = true, WallColor = cPeach, AwningColor = aSun },
                new BuildingSpec { X = 41.2f, Z = 66.8f, Yaw = 174f, Width = 9.0f, Depth = 9.6f, Storeys = 4, PitchedRoof = false, WallColor = cSky, AwningColor = aNavy },
                new BuildingSpec { X = 50.2f, Z = 64.2f, Yaw = 164f, Width = 8.6f, Depth = 9.2f, Storeys = 3, PitchedRoof = true, WallColor = cCream, AwningColor = aCoral },
                new BuildingSpec { X = 58.6f, Z = 58.5f, Yaw = 225f, Width = 8.8f, Depth = 9.2f, Storeys = 5, PitchedRoof = false, WallColor = cMint, AwningColor = aTurq },

                // Far-Right Bayfront — taller second skyline tier set slightly further back so blue sky frames every roof in match
                new BuildingSpec { X = 22.0f, Z = 88.0f, Yaw = 185f, Width = 10.6f, Depth = 10.0f, Storeys = 5, PitchedRoof = false, WallColor = cWhite, AwningColor = aNavy },
                new BuildingSpec { X = 35.0f, Z = 89.0f, Yaw = 181f, Width = 11.4f, Depth = 10.4f, Storeys = 6, PitchedRoof = false, WallColor = cCream, AwningColor = aTurq },
                new BuildingSpec { X = 49.0f, Z = 86.5f, Yaw = 175f, Width = 10.2f, Depth = 10.0f, Storeys = 5, PitchedRoof = false, WallColor = cYellow, AwningColor = aCoral },
                new BuildingSpec { X = 62.5f, Z = 82.0f, Yaw = 210f, Width = 10.4f, Depth = 10.0f, Storeys = 6, PitchedRoof = false, WallColor = cPeach, AwningColor = aSun },

                // East Coastal Boulevard — front row (Yaw = -90 so +Z facade faces West toward street & pool)
                new BuildingSpec { X = 58.6f, Z = 46.5f, Yaw = -90f, Width = 9.0f, Depth = 9.6f, Storeys = 3, PitchedRoof = true, WallColor = cYellow, AwningColor = aTurq },
                new BuildingSpec { X = 58.6f, Z = 36.0f, Yaw = -90f, Width = 9.8f, Depth = 10.2f, Storeys = 6, PitchedRoof = false, WallColor = cWhite, AwningColor = aNavy },
                new BuildingSpec { X = 58.6f, Z = 25.0f, Yaw = -90f, Width = 8.8f, Depth = 9.2f, Storeys = 2, PitchedRoof = true, WallColor = cPeach, AwningColor = aSun },
                new BuildingSpec { X = 58.6f, Z = 14.0f, Yaw = -90f, Width = 10.0f, Depth = 10.2f, Storeys = 5, PitchedRoof = false, WallColor = cMint, AwningColor = aCoral },
                new BuildingSpec { X = 58.6f, Z = 2.5f,  Yaw = -90f, Width = 9.2f, Depth = 9.4f, Storeys = 3, PitchedRoof = true, WallColor = cCream, AwningColor = aTurq },
                new BuildingSpec { X = 58.6f, Z = -8.5f, Yaw = -90f, Width = 9.4f, Depth = 9.6f, Storeys = 4, PitchedRoof = false, WallColor = cSky, AwningColor = aSun },
                new BuildingSpec { X = 58.6f, Z = -19.5f,Yaw = -90f, Width = 8.6f, Depth = 9.0f, Storeys = 2, PitchedRoof = true, WallColor = cWhite, AwningColor = aCoral },

                // East Coastal Boulevard — taller second row behind shopfronts
                new BuildingSpec { X = 74.8f, Z = 42.0f, Yaw = -90f, Width = 10.8f, Depth = 10.2f, Storeys = 7, PitchedRoof = false, WallColor = cWhite, AwningColor = aNavy },
                new BuildingSpec { X = 74.8f, Z = 26.5f, Yaw = -90f, Width = 10.4f, Depth = 10.0f, Storeys = 5, PitchedRoof = false, WallColor = cYellow, AwningColor = aTurq },
                new BuildingSpec { X = 74.8f, Z = 11.0f, Yaw = -90f, Width = 10.8f, Depth = 10.2f, Storeys = 6, PitchedRoof = false, WallColor = cPeach, AwningColor = aCoral },
                new BuildingSpec { X = 74.8f, Z = -4.5f, Yaw = -90f, Width = 10.0f, Depth = 9.8f, Storeys = 4, PitchedRoof = true, WallColor = cMint, AwningColor = aSun },
                new BuildingSpec { X = 74.8f, Z = -19.0f,Yaw = -90f, Width = 9.6f, Depth = 9.4f, Storeys = 3, PitchedRoof = true, WallColor = cSky, AwningColor = aNavy },
            };

            for (var i = 0; i < specs.Length; i++)
                AppendBuilding(acc, specs[i]);

            return acc.ToMesh("TownBuildings_Runtime");
        }

        private void AppendBuilding(MeshAcc acc, BuildingSpec spec)
        {
            const float groundH = 3.5f;
            const float floorH = 3.0f;
            var totalH = groundH + (spec.Storeys - 1) * floorH;
            var hw = spec.Width * 0.5f;
            var hd = spec.Depth * 0.5f;

            var groundY = GardenGrassField.SampleGardenHeight(spec.X, spec.Z, halfX, halfZ, fenceX, fenceMaxZ, null);
            var baseY = Mathf.Max(groundY - 0.08f, 1.12f);
            var origin = new Vector3(spec.X, baseY, spec.Z);
            var rot = Quaternion.Euler(0f, spec.Yaw, 0f);
            var trimCol = new Color(0.95f, 0.95f, 0.92f);
            var glassCol = new Color(0.85f, 0.94f, 1.0f);
            var roofCol = new Color(0.96f, 0.88f, 0.82f);

            // Concrete plinth & main stucco volume
            AddLocalBox(acc, 1, origin, rot, Vector3.zero, new Vector3(spec.Width + 0.24f, 0.36f, spec.Depth + 0.24f), trimCol);
            AddLocalBox(acc, 0, origin, rot, Vector3.zero, new Vector3(spec.Width, totalH, spec.Depth), spec.WallColor);

            // Ground-floor shopfront: wide glass display + vertical frame pilasters + beach canopy awning (+Z front)
            var shopW = spec.Width * 0.80f;
            AddLocalBox(acc, 2, origin, rot, new Vector3(0f, 0.36f, hd + 0.02f), new Vector3(shopW, 2.55f, 0.08f), glassCol);
            var bayCols = spec.Width >= 9.4f ? 3 : 2;
            for (var c = 0; c <= bayCols; c++)
            {
                var cx = -shopW * 0.5f + c * (shopW / bayCols);
                AddLocalBox(acc, 1, origin, rot, new Vector3(cx, 0.36f, hd + 0.05f), new Vector3(0.24f, 2.68f, 0.14f), trimCol);
            }
            AddLocalBox(acc, 1, origin, rot, new Vector3(0f, 2.95f, hd + 0.05f), new Vector3(spec.Width + 0.16f, 0.22f, 0.20f), trimCol);

            // Sloped street-front awning
            AddAwningWedge(acc, 4, origin, rot,
                new Vector3(0f, 2.52f, hd + 0.02f), spec.Width * 0.88f, 1.38f, 0.48f, spec.AwningColor);

            // Side ground-floor café windows (+/-X)
            AddLocalBox(acc, 2, origin, rot, new Vector3(hw + 0.02f, 1.15f, 0f), new Vector3(0.08f, 1.45f, spec.Depth * 0.48f), glassCol);
            AddLocalBox(acc, 2, origin, rot, new Vector3(-hw - 0.02f, 1.15f, 0f), new Vector3(0.08f, 1.45f, spec.Depth * 0.48f), glassCol);

            // Upper storeys: crisp cornice bands, framed front & side windows, protruding balconies
            for (var s = 1; s < spec.Storeys; s++)
            {
                var fy = groundH + (s - 1) * floorH;
                AddLocalBox(acc, 1, origin, rot, new Vector3(0f, fy - 0.10f, 0f),
                    new Vector3(spec.Width + 0.24f, 0.20f, spec.Depth + 0.24f), trimCol);

                var frontBays = spec.Width >= 9.6f ? 3 : 2;
                var baySpan = spec.Width * 0.78f;
                var step = frontBays > 1 ? baySpan / (frontBays - 1) : 0f;
                var startX = frontBays > 1 ? -baySpan * 0.5f : 0f;
                for (var b = 0; b < frontBays; b++)
                {
                    var bx = startX + b * step;
                    var hasBalcony = (s + b) % 2 == 1 || spec.Storeys >= 4;
                    var winW = frontBays == 3 ? 1.85f : 2.15f;
                    var winH = hasBalcony ? 2.10f : 1.55f;
                    var winY = fy + (hasBalcony ? 0.18f : 0.72f);

                    // Window surround + recessed dark ocean-reflective glass + center mullion
                    AddLocalBox(acc, 1, origin, rot, new Vector3(bx, winY - 0.08f, hd + 0.05f),
                        new Vector3(winW + 0.24f, winH + 0.18f, 0.12f), trimCol);
                    AddLocalBox(acc, 2, origin, rot, new Vector3(bx, winY, hd + 0.08f),
                        new Vector3(winW, winH, 0.08f), glassCol);
                    AddLocalBox(acc, 1, origin, rot, new Vector3(bx, winY, hd + 0.10f),
                        new Vector3(0.08f, winH, 0.08f), trimCol);

                    if (hasBalcony)
                        AppendBalcony(acc, 1, origin, rot, bx, fy, hd, winW + 0.44f, 1.02f, trimCol);
                }

                // Side & rear windows so oblique angles show crisp architectural facade detail everywhere
                var sideBays = 2;
                var sideStartZ = -spec.Depth * 0.26f;
                var sideStep = spec.Depth * 0.52f;
                for (var sb = 0; sb < sideBays; sb++)
                {
                    var bz = sideStartZ + sb * sideStep;
                    AddLocalBox(acc, 1, origin, rot, new Vector3(hw + 0.04f, fy + 0.68f, bz), new Vector3(0.10f, 1.50f, 1.65f), trimCol);
                    AddLocalBox(acc, 2, origin, rot, new Vector3(hw + 0.07f, fy + 0.74f, bz), new Vector3(0.08f, 1.32f, 1.42f), glassCol);
                    AddLocalBox(acc, 1, origin, rot, new Vector3(-hw - 0.04f, fy + 0.68f, bz), new Vector3(0.10f, 1.50f, 1.65f), trimCol);
                    AddLocalBox(acc, 2, origin, rot, new Vector3(-hw - 0.07f, fy + 0.74f, bz), new Vector3(0.08f, 1.32f, 1.42f), glassCol);
                }
            }

            // Roofline
            AddLocalBox(acc, 1, origin, rot, new Vector3(0f, totalH - 0.12f, 0f),
                new Vector3(spec.Width + 0.48f, 0.28f, spec.Depth + 0.48f), trimCol);
            if (spec.PitchedRoof)
            {
                AddHippedRoof(acc, 3, origin, rot, totalH + 0.14f,
                    spec.Width + 0.75f, spec.Depth + 0.75f, 2.05f, 1.6f, roofCol);
            }
            else
            {
                // Parapet rim + rooftop coastal pergola/stair-head house
                var pThick = 0.28f;
                var pH = 0.80f;
                AddLocalBox(acc, 1, origin, rot, new Vector3(0f, totalH + 0.12f, hd - pThick * 0.5f),
                    new Vector3(spec.Width, pH, pThick), trimCol);
                AddLocalBox(acc, 1, origin, rot, new Vector3(0f, totalH + 0.12f, -hd + pThick * 0.5f),
                    new Vector3(spec.Width, pH, pThick), trimCol);
                AddLocalBox(acc, 1, origin, rot, new Vector3(-hw + pThick * 0.5f, totalH + 0.12f, 0f),
                    new Vector3(pThick, pH, spec.Depth - pThick * 2f), trimCol);
                AddLocalBox(acc, 1, origin, rot, new Vector3(hw - pThick * 0.5f, totalH + 0.12f, 0f),
                    new Vector3(pThick, pH, spec.Depth - pThick * 2f), trimCol);

                AddLocalBox(acc, 0, origin, rot, new Vector3(0f, totalH + 0.12f, -0.5f),
                    new Vector3(spec.Width * 0.48f, 2.15f, spec.Depth * 0.42f), spec.WallColor);
                AddLocalBox(acc, 1, origin, rot, new Vector3(0f, totalH + 2.25f, -0.5f),
                    new Vector3(spec.Width * 0.54f, 0.22f, spec.Depth * 0.48f), trimCol);
            }
        }

        private static void AppendBalcony(MeshAcc acc, int sub, Vector3 origin, Quaternion rot,
            float cx, float floorY, float frontZ, float width, float depth, Color col)
        {
            var cz = frontZ + depth * 0.5f;
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx, floorY - 0.04f, cz), new Vector3(width, 0.16f, depth), col);

            var railH = 0.88f;
            var outerZ = frontZ + depth - 0.05f;
            var hx = width * 0.5f - 0.05f;
            // Top & mid rails along front and two sides
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx, floorY + railH, outerZ), new Vector3(width, 0.08f, 0.09f), col);
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx, floorY + 0.45f, outerZ), new Vector3(width - 0.10f, 0.06f, 0.06f), col);
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx - hx, floorY + railH, cz), new Vector3(0.08f, 0.08f, depth), col);
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx + hx, floorY + railH, cz), new Vector3(0.08f, 0.08f, depth), col);
            // Baluster posts
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx - hx, floorY + 0.12f, outerZ), new Vector3(0.09f, railH - 0.08f, 0.09f), col);
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx, floorY + 0.12f, outerZ), new Vector3(0.07f, railH - 0.08f, 0.07f), col);
            AddLocalBox(acc, sub, origin, rot, new Vector3(cx + hx, floorY + 0.12f, outerZ), new Vector3(0.09f, railH - 0.08f, 0.09f), col);
        }

        private Mesh BuildRoadAndSeawallMesh()
        {
            // Submeshes: 0 = Sidewalk, 1 = Asphalt, 2 = Markings/Lamps glow, 3 = Cream Concrete Curb/Seawall/Poles
            var acc = new MeshAcc(4);
            var curbCol = new Color(0.95f, 0.94f, 0.90f);
            var sideCol = Color.white;
            var roadCol = Color.white;
            var markCol = Color.white;

            // 1. Clean concrete perimeter retaining curb separating raised green garden inside fence from beach/street outside
            var spanX = fenceX * 2f + 0.44f;
            var spanZ = (fenceMaxZ - fenceMinZ) + 0.44f;
            var midZ = (fenceMinZ + fenceMaxZ) * 0.5f;
            AddWorldBox(acc, 3, new Vector3(0f, 0.72f, fenceMaxZ), new Vector3(spanX, 0.58f, 0.44f), curbCol);
            AddWorldBox(acc, 3, new Vector3(0f, 0.72f, fenceMinZ), new Vector3(spanX, 0.58f, 0.44f), curbCol);
            AddWorldBox(acc, 3, new Vector3(fenceX, 0.72f, midZ), new Vector3(0.44f, 0.58f, spanZ), curbCol);
            AddWorldBox(acc, 3, new Vector3(-fenceX, 0.72f, midZ), new Vector3(0.44f, 0.58f, spanZ), curbCol);

            // 2. East coastal boulevard: Sidewalk (34.4..39.0), 2-lane Asphalt (39.0..47.8), Town Sidewalk (47.8..53.8)
            var roadStartZ = -52f;
            var roadEndZ = 52.5f;
            var roadLen = roadEndZ - roadStartZ;
            var roadMidZ = (roadStartZ + roadEndZ) * 0.5f;
            AddWorldBox(acc, 0, new Vector3(36.7f, 0.90f, roadMidZ), new Vector3(4.6f, 0.36f, roadLen), sideCol);
            AddWorldBox(acc, 1, new Vector3(43.4f, 0.84f, roadMidZ), new Vector3(8.8f, 0.32f, roadLen), roadCol);
            AddWorldBox(acc, 0, new Vector3(50.8f, 0.90f, roadMidZ), new Vector3(6.0f, 0.36f, roadLen), sideCol);

            // Solid edge lines + dashed white centerline + zebra pedestrian crossing on East avenue
            AddWorldBox(acc, 2, new Vector3(39.4f, 1.172f, roadMidZ), new Vector3(0.18f, 0.015f, roadLen - 4f), markCol);
            AddWorldBox(acc, 2, new Vector3(47.4f, 1.172f, roadMidZ), new Vector3(0.18f, 0.015f, roadLen - 4f), markCol);
            for (var z = -46f; z <= 48f; z += 5.5f)
                AddWorldBox(acc, 2, new Vector3(43.4f, 1.172f, z), new Vector3(0.18f, 0.015f, 2.7f), markCol);
            for (var x = 40.0f; x <= 46.8f; x += 1.05f)
                AddWorldBox(acc, 2, new Vector3(x, 1.174f, 14.0f), new Vector3(0.48f, 0.015f, 2.4f), markCol);

            // 3. Curved Far-Right waterfront promenade, seawall & road sweeping from NE junction to beach bayfront
            var curveNodes = new Vector2[]
            {
                new Vector2(43.4f, 51.2f),
                new Vector2(41.5f, 54.4f),
                new Vector2(36.5f, 56.2f),
                new Vector2(29.5f, 56.8f),
                new Vector2(21.5f, 56.8f),
                new Vector2(14.0f, 56.0f),
                new Vector2(8.0f,  54.6f),
            };
            for (var i = 0; i < curveNodes.Length - 1; i++)
            {
                var p0 = curveNodes[i];
                var p1 = curveNodes[i + 1];
                var mid = (p0 + p1) * 0.5f;
                var d = p1 - p0;
                var segLen = d.magnitude + 1.1f;
                var yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                var segRot = Quaternion.Euler(0f, yaw, 0f);
                var origin = new Vector3(mid.x, 0.84f, mid.y);

                AddLocalBox(acc, 1, origin, segRot, Vector3.zero, new Vector3(8.4f, 0.32f, segLen), roadCol);
                AddLocalBox(acc, 0, origin, segRot, new Vector3(-6.0f, 0.06f, 0f), new Vector3(3.6f, 0.36f, segLen + 0.6f), sideCol);
                AddLocalBox(acc, 0, origin, segRot, new Vector3(6.1f, 0.06f, 0f), new Vector3(3.8f, 0.36f, segLen + 0.6f), sideCol);
                AddLocalBox(acc, 2, origin, segRot, new Vector3(0f, 0.332f, 0f), new Vector3(0.18f, 0.015f, segLen * 0.56f), markCol);
                AddLocalBox(acc, 3, origin, segRot, new Vector3(-7.95f, -0.04f, 0f), new Vector3(0.50f, 0.86f, segLen + 0.8f), curbCol);
            }

            // Sea-facing plaza turnout & retaining seawall ending west of the Far-Right shopfront street
            AddWorldBox(acc, 0, new Vector3(4.0f, 0.90f, 54.0f), new Vector3(8.0f, 0.36f, 7.6f), sideCol);
            AddWorldBox(acc, 3, new Vector3(4.0f, 0.82f, 50.0f), new Vector3(8.4f, 0.84f, 0.50f), curbCol);

            // 4. Coastal promenade street lamps along East & Far-Right sidewalks
            var lampSpots = new (float x, float z, float yaw)[]
            {
                (38.1f, -26f, -90f),
                (38.1f, -10f, -90f),
                (38.1f, 6f,   -90f),
                (38.1f, 22f,  -90f),
                (38.1f, 38f,  -90f),
                (48.8f, 48f,  90f),
                (48.8f, 30f,  90f),
                (48.8f, 12f,  90f),
                (48.8f, -8f,  90f),
                (35.0f, 50.4f, 180f),
                (21.5f, 50.6f, 180f),
                (9.5f,  49.6f, 180f),
            };
            for (var i = 0; i < lampSpots.Length; i++)
            {
                var lp = lampSpots[i];
                var lOrigin = new Vector3(lp.x, 1.26f, lp.z);
                var lRot = Quaternion.Euler(0f, lp.yaw, 0f);
                AddLocalBox(acc, 3, lOrigin, lRot, Vector3.zero, new Vector3(0.28f, 0.45f, 0.28f), curbCol);
                AddLocalBox(acc, 3, lOrigin, lRot, new Vector3(0f, 0.45f, 0f), new Vector3(0.14f, 5.4f, 0.14f), curbCol);
                AddLocalBox(acc, 3, lOrigin, lRot, new Vector3(0f, 5.82f, -0.55f), new Vector3(0.12f, 0.12f, 1.25f), curbCol);
                AddLocalBox(acc, 2, lOrigin, lRot, new Vector3(0f, 5.66f, -1.05f), new Vector3(0.36f, 0.18f, 0.48f), markCol);
            }

            return acc.ToMesh("TownRoadAndSeawall_Runtime");
        }

        private static void AddWorldBox(MeshAcc acc, int sub, Vector3 baseCenter, Vector3 size, Color col) =>
            AddLocalBox(acc, sub, baseCenter, Quaternion.identity, Vector3.zero, size, col);

        private static void AddLocalBox(MeshAcc acc, int sub, Vector3 origin, Quaternion rot,
            Vector3 localBottomCenter, Vector3 size, Color col)
        {
            var hx = size.x * 0.5f;
            var hz = size.z * 0.5f;
            var x0 = localBottomCenter.x - hx;
            var x1 = localBottomCenter.x + hx;
            var y0 = localBottomCenter.y;
            var y1 = localBottomCenter.y + size.y;
            var z0 = localBottomCenter.z - hz;
            var z1 = localBottomCenter.z + hz;

            var p000 = origin + rot * new Vector3(x0, y0, z0);
            var p100 = origin + rot * new Vector3(x1, y0, z0);
            var p101 = origin + rot * new Vector3(x1, y0, z1);
            var p001 = origin + rot * new Vector3(x0, y0, z1);
            var p010 = origin + rot * new Vector3(x0, y1, z0);
            var p110 = origin + rot * new Vector3(x1, y1, z0);
            var p111 = origin + rot * new Vector3(x1, y1, z1);
            var p011 = origin + rot * new Vector3(x0, y1, z1);

            AddOrientedQuad(acc, sub, p011, p111, p101, p001, rot * Vector3.forward, size.x, size.y, col);
            AddOrientedQuad(acc, sub, p110, p010, p000, p100, rot * Vector3.back, size.x, size.y, col);
            AddOrientedQuad(acc, sub, p010, p011, p001, p000, rot * Vector3.left, size.z, size.y, col);
            AddOrientedQuad(acc, sub, p111, p110, p100, p101, rot * Vector3.right, size.z, size.y, col);
            AddOrientedQuad(acc, sub, p010, p110, p111, p011, rot * Vector3.up, size.x, size.z, col);
            AddOrientedQuad(acc, sub, p001, p101, p100, p000, rot * Vector3.down, size.x, size.z, col);
        }

        private static void AddAwningWedge(MeshAcc acc, int sub, Vector3 origin, Quaternion rot,
            Vector3 localTopEdgeCenter, float width, float outDepth, float dropHeight, Color col)
        {
            var hx = width * 0.5f;
            var zBack = localTopEdgeCenter.z;
            var zFront = localTopEdgeCenter.z + outDepth;
            var yTop = localTopEdgeCenter.y;
            var yBot = localTopEdgeCenter.y - dropHeight;

            var tL = origin + rot * new Vector3(-hx, yTop, zBack);
            var tR = origin + rot * new Vector3(hx, yTop, zBack);
            var fL = origin + rot * new Vector3(-hx, yBot, zFront);
            var fR = origin + rot * new Vector3(hx, yBot, zFront);
            var bL = origin + rot * new Vector3(-hx, yBot - 0.14f, zFront);
            var bR = origin + rot * new Vector3(hx, yBot - 0.14f, zFront);
            var kL = origin + rot * new Vector3(-hx, yBot - 0.14f, zBack);
            var kR = origin + rot * new Vector3(hx, yBot - 0.14f, zBack);

            var slopeN = rot * Vector3.Cross(tR - tL, fL - tL).normalized;
            if (Vector3.Dot(slopeN, rot * Vector3.up) < 0f) slopeN = -slopeN;

            AddOrientedQuad(acc, sub, tL, tR, fR, fL, slopeN, width, outDepth, col);
            AddOrientedQuad(acc, sub, fL, fR, bR, bL, rot * Vector3.forward, width, 0.14f, col);
            AddOrientedQuad(acc, sub, bL, bR, kR, kL, rot * Vector3.down, width, outDepth, col);
            AddOrientedQuad(acc, sub, tL, fL, bL, kL, rot * Vector3.left, outDepth, dropHeight, col);
            AddOrientedQuad(acc, sub, tR, fR, bR, kR, rot * Vector3.right, outDepth, dropHeight, col);
        }

        private static void AddHippedRoof(MeshAcc acc, int sub, Vector3 origin, Quaternion rot,
            float baseY, float width, float depth, float height, float ridgeInset, Color col)
        {
            var hx = width * 0.5f;
            var hz = depth * 0.5f;
            var rx = Mathf.Max(0.4f, hx - ridgeInset);
            var topY = baseY + height;

            var c00 = origin + rot * new Vector3(-hx, baseY, -hz);
            var c10 = origin + rot * new Vector3(hx, baseY, -hz);
            var c11 = origin + rot * new Vector3(hx, baseY, hz);
            var c01 = origin + rot * new Vector3(-hx, baseY, hz);
            var rL = origin + rot * new Vector3(-rx, topY, 0f);
            var rR = origin + rot * new Vector3(rx, topY, 0f);

            AddOrientedQuad(acc, sub, rL, rR, c11, c01, (rot * new Vector3(0f, hz, height)).normalized, width, hz, col);
            AddOrientedQuad(acc, sub, rR, rL, c00, c10, (rot * new Vector3(0f, hz, -height)).normalized, width, hz, col);
            AddOrientedTri(acc, sub, rL, c01, c00, (rot * new Vector3(-height, hx, 0f)).normalized, col);
            AddOrientedTri(acc, sub, rR, c10, c11, (rot * new Vector3(height, hx, 0f)).normalized, col);
            AddOrientedQuad(acc, sub, c00, c01, c11, c10, rot * Vector3.down, width, depth, col);
        }

        private static void AddOrientedQuad(MeshAcc acc, int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector3 desiredNormal, float uScale, float vScale, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), desiredNormal) < 0f)
                (b, d) = (d, b);

            var v0 = acc.Verts.Count;
            acc.Verts.Add(a); acc.Verts.Add(b); acc.Verts.Add(c); acc.Verts.Add(d);
            for (var i = 0; i < 4; i++)
            {
                acc.Normals.Add(desiredNormal);
                acc.Colors.Add(col);
            }
            acc.Uvs.Add(new Vector2(0f, vScale));
            acc.Uvs.Add(new Vector2(uScale, vScale));
            acc.Uvs.Add(new Vector2(uScale, 0f));
            acc.Uvs.Add(new Vector2(0f, 0f));

            var tris = acc.SubTris[sub];
            tris.Add(v0); tris.Add(v0 + 1); tris.Add(v0 + 2);
            tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 3);
        }

        private static void AddOrientedTri(MeshAcc acc, int sub, Vector3 a, Vector3 b, Vector3 c,
            Vector3 desiredNormal, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), desiredNormal) < 0f)
                (b, c) = (c, b);

            var v0 = acc.Verts.Count;
            acc.Verts.Add(a); acc.Verts.Add(b); acc.Verts.Add(c);
            for (var i = 0; i < 3; i++)
            {
                acc.Normals.Add(desiredNormal);
                acc.Colors.Add(col);
            }
            acc.Uvs.Add(new Vector2(0.5f, 1f));
            acc.Uvs.Add(new Vector2(0f, 0f));
            acc.Uvs.Add(new Vector2(1f, 0f));

            var tris = acc.SubTris[sub];
            tris.Add(v0); tris.Add(v0 + 1); tris.Add(v0 + 2);
        }
    }
}
