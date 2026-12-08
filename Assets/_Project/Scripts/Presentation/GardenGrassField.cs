using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Builds a dense batched runtime 3D grass clump mesh over the Map 1 garden terrain without inflating serialized assets.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GardenGrassField : MonoBehaviour
    {
        private const float LawnY = 1.23f;
        public const float SeaLevelY = 0.35f;

        [SerializeField] private float halfX = 21.806f;
        [SerializeField] private float halfZ = 27f;
        [SerializeField] private float fenceX = 34.306f;
        [SerializeField] private float fenceZ = 39.5f;
        [SerializeField] private Vector3[] patioSpots = Array.Empty<Vector3>();
        [SerializeField] private float patioExcludeRadius = 3.55f;
        [SerializeField] private Vector2[] pathPoints = Array.Empty<Vector2>();
        [SerializeField] private float pathExcludeRadius = 1.15f;
        [SerializeField] private int seed = 90158;

        private Mesh _runtimeMesh;

        /// <summary>
        /// Signed distance to the Map 1 bay shoreline (> 0 on land/garden, 0 at waterline, &lt; 0 over sea).
        /// </summary>
        public static float SampleShoreSignedDist(float x, float z)
        {
            var westShoreX = -56.0f + 3.0f * Mathf.Sin(z * 0.042f) + 1.2f * Mathf.Cos(z * 0.095f);
            var dWest = x - westShoreX;

            var eastCurve = Mathf.Max(0f, x - 2.0f);
            var northShoreZ = 57.0f + 2.4f * Mathf.Sin(x * 0.055f + 0.4f) + eastCurve * 1.95f + eastCurve * eastCurve * 0.045f;
            var dNorth = northShoreZ - z;

            // Smooth crescent bay junction at NW corner while preserving sharp headland transition on East.
            var k = 14.0f;
            var h = Mathf.Clamp01(0.5f + 0.5f * (dNorth - dWest) / k);
            return Mathf.Lerp(dNorth, dWest, h) - k * h * (1f - h);
        }

        /// <summary>
        /// Samples the shared Map 1 elevation across the raised inner lawn, perimeter curb, sloping beach sand, town pad, and seabed.
        /// </summary>
        public static float SampleGardenHeight(float x, float z, float halfX, float halfZ, float fenceX,
            float fenceZ, Vector3[] patioSpots)
        {
            var fenceMinZ = -(halfZ + 11.5f);
            var edgeX = halfX + 0.74f;
            var edgeZ = halfZ + 0.74f;
            var dxPool = Mathf.Max(0f, Mathf.Abs(x) - edgeX);
            var dzPool = Mathf.Max(0f, Mathf.Abs(z) - edgeZ);
            var distPool = Mathf.Sqrt(dxPool * dxPool + dzPool * dzPool);

            // Blend smoothly from exact LawnY at the pool lip to gentle yard relief inside the fence.
            var poolEdgeBlend = Mathf.SmoothStep(0f, 1f, distPool / 1.4f);
            var n1 = Mathf.PerlinNoise(x * 0.065f + 13.7f, z * 0.065f + 27.4f) - 0.5f;
            var n2 = Mathf.PerlinNoise(x * 0.21f + 41.2f, z * 0.21f + 8.9f) - 0.5f;
            var yardRelief = (n1 * 0.42f + n2 * 0.14f) * poolEdgeBlend;

            var patioFlatten = 1f;
            if (patioSpots != null)
            {
                for (var i = 0; i < patioSpots.Length; i++)
                {
                    var d = Vector2.Distance(new Vector2(x, z), new Vector2(patioSpots[i].x, patioSpots[i].z));
                    patioFlatten = Mathf.Min(patioFlatten, Mathf.SmoothStep(0f, 1f, (d - 3.3f) / 2.2f));
                }
            }

            var dxFence = Mathf.Abs(Mathf.Abs(x) - fenceX);
            var dzFence = z >= 0f ? Mathf.Abs(z - fenceZ) : Mathf.Abs(z - fenceMinZ);
            var distToFenceLine = Mathf.Min(
                Mathf.Abs(x) <= fenceX + 2f ? dzFence : 999f,
                z >= fenceMinZ - 2f && z <= fenceZ + 2f ? dxFence : 999f);
            var fenceFlatten = Mathf.SmoothStep(0f, 1f, (distToFenceLine - 0.8f) / 1.8f);
            yardRelief *= patioFlatten * fenceFlatten;

            var cornerX = Mathf.Max(0f, Mathf.Abs(x) - (fenceX - 8.5f));
            var cornerZ = z >= 0f
                ? Mathf.Max(0f, z - (fenceZ - 8.5f))
                : Mathf.Max(0f, (fenceMinZ + 8.5f) - z);
            var dxOut = Mathf.Max(0f, Mathf.Abs(x) - fenceX);
            var dzOut = z >= 0f ? Mathf.Max(0f, z - fenceZ) : Mathf.Max(0f, fenceMinZ - z);
            var distOut = Mathf.Sqrt(dxOut * dxOut + dzOut * dzOut);

            var cornerMound = 0f;
            if (distOut < 0.25f && cornerX > 0f && cornerZ > 0f)
                cornerMound = 0.24f * Mathf.SmoothStep(0f, 1f, Mathf.Min(cornerX, cornerZ) / 4.5f) * fenceFlatten;

            var innerY = LawnY + yardRelief + cornerMound;
            if (distOut <= 0.001f)
                return innerY;

            // Outside the fence: step down to coastal beach/town level and slope smoothly to sea level.
            var shoreDist = SampleShoreSignedDist(x, z);
            float outerY;
            if (shoreDist < 0f)
            {
                var depthT = Mathf.Clamp01(-shoreDist / 26.0f);
                outerY = SeaLevelY - (depthT * depthT * (3f - 2f * depthT)) * 2.80f;
            }
            else
            {
                var beachSlope = Mathf.SmoothStep(0f, 1f, shoreDist / 16.0f);
                var sandRipple = (Mathf.PerlinNoise(x * 0.045f + 9.2f, z * 0.045f + 22.1f) - 0.5f) * 0.10f * beachSlope;
                var naturalBeachY = Mathf.Lerp(SeaLevelY, 1.08f, beachSlope) + sandRipple;

                // Level the East coastal avenue and Far-Right bayfront town headland so roads and buildings sit flush.
                var townEastT = Mathf.SmoothStep(0f, 1f, (x - (fenceX + 0.5f)) / 4.0f);
                var townNorthT = Mathf.SmoothStep(0f, 1f, (z - (fenceZ + 0.5f)) / 5.0f) * Mathf.SmoothStep(0f, 1f, (x - 4.0f) / 6.0f);
                var townMask = Mathf.Max(townEastT, townNorthT) * Mathf.SmoothStep(0f, 1f, (shoreDist - 3.5f) / 6.0f);
                outerY = Mathf.Lerp(naturalBeachY, 0.90f, townMask);
            }

            return Mathf.Lerp(innerY, outerY, Mathf.SmoothStep(0f, 1f, distOut / 0.9f));
        }

        /// <summary>
        /// Assigns placement bounds and immediately regenerates the batched grass clump mesh.
        /// </summary>
        public void Configure(float halfX, float halfZ, float fenceX, float fenceZ,
            Vector3[] patioSpots, float patioExcludeRadius, Vector2[] pathPoints, float pathExcludeRadius, int seed = 90158)
        {
            this.halfX = halfX;
            this.halfZ = halfZ;
            this.fenceX = fenceX;
            this.fenceZ = fenceZ;
            this.patioSpots = patioSpots ?? Array.Empty<Vector3>();
            this.patioExcludeRadius = patioExcludeRadius;
            this.pathPoints = pathPoints ?? Array.Empty<Vector2>();
            this.pathExcludeRadius = pathExcludeRadius;
            this.seed = seed;
            Rebuild();
        }

        private void OnEnable() => Rebuild();

        private void OnDisable()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh == _runtimeMesh)
                mf.sharedMesh = null;
            DestroyRuntimeMesh();
        }

        /// <summary>
        /// Builds the batched UInt32 grass clump mesh strictly inside the garden fence zones.
        /// </summary>
        public void Rebuild()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null) return;

            var rng = new System.Random(seed);
            var fenceMinZ = -(halfZ + 11.5f);
            var clumps = new List<(Vector3 pos, float yaw, float height, float width)>(3100);

            // Carpet the garden lawn strictly inside the fence (North, East, West, South).
            AddZoneClumps(clumps, rng, 1250, -(fenceX - 0.8f), fenceX - 0.8f, halfZ + 1.15f, fenceZ - 0.65f, 0.18f, 0.34f);
            AddZoneClumps(clumps, rng, 800, halfX + 1.15f, fenceX - 0.65f, -18f, 14f, 0.16f, 0.30f);
            AddZoneClumps(clumps, rng, 1050, -(fenceX - 0.8f), fenceX - 0.8f, fenceMinZ + 0.8f, halfZ + 1.15f, 0.17f, 0.32f);

            const int bladesPerClump = 7;
            const int vertsPerBlade = 5;
            var verts = new List<Vector3>(clumps.Count * bladesPerClump * vertsPerBlade);
            var colors = new List<Color>(clumps.Count * bladesPerClump * vertsPerBlade);
            var tris = new List<int>(clumps.Count * bladesPerClump * 9);

            for (var s = 0; s < clumps.Count; s++)
            {
                var (pos, baseYaw, baseH, baseW) = clumps[s];
                var huePick = ((s * 37) % 100) / 100f;
                var valShift = 0.86f + ((s * 53) % 100) * 0.0028f;
                var warmMix = ((s * 19) % 100) / 100f;

                var rootCol = Color.Lerp(new Color(0.08f, 0.20f, 0.05f, 0f), new Color(0.12f, 0.26f, 0.07f, 0f), huePick) * valShift;
                rootCol.a = 0f;
                var midCol = Color.Lerp(new Color(0.16f, 0.37f, 0.09f, 0.45f), new Color(0.24f, 0.46f, 0.11f, 0.45f), warmMix) * valShift;
                midCol.a = 0.45f;
                var tipCol = Color.Lerp(new Color(0.28f, 0.54f, 0.13f, 1f), new Color(0.42f, 0.64f, 0.16f, 1f), warmMix) * valShift;
                tipCol.a = 1f;

                for (var b = 0; b < bladesPerClump; b++)
                {
                    var ang = (baseYaw + b * (360f / bladesPerClump) + ((s * 13 + b * 29) % 27) - 13f) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    var side = new Vector3(-dir.z, 0f, dir.x);
                    var bladeH = baseH * (0.78f + ((s + b * 7) % 11) * 0.045f);
                    var bladeW = baseW * (0.85f + ((s + b * 3) % 7) * 0.05f);
                    var foot = pos + dir * (0.025f + (b % 3) * 0.022f);
                    var lean = bladeH * (0.48f + (b % 3) * 0.14f);
                    var v0 = verts.Count;

                    verts.Add(foot - side * (bladeW * 0.5f));
                    verts.Add(foot + side * (bladeW * 0.5f));
                    verts.Add(foot + dir * (lean * 0.42f) + Vector3.up * (bladeH * 0.56f) - side * (bladeW * 0.30f));
                    verts.Add(foot + dir * (lean * 0.42f) + Vector3.up * (bladeH * 0.56f) + side * (bladeW * 0.30f));
                    verts.Add(foot + dir * lean + Vector3.up * bladeH);

                    colors.Add(rootCol);
                    colors.Add(rootCol);
                    colors.Add(midCol);
                    colors.Add(midCol);
                    colors.Add(tipCol);

                    tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 1);
                    tris.Add(v0 + 1); tris.Add(v0 + 2); tris.Add(v0 + 3);
                    tris.Add(v0 + 2); tris.Add(v0 + 4); tris.Add(v0 + 3);
                }
            }

            if (_runtimeMesh == null)
            {
                _runtimeMesh = new Mesh
                {
                    name = "GardenGrassField_Runtime",
                    indexFormat = IndexFormat.UInt32,
                    hideFlags = HideFlags.DontSave
                };
            }
            else
            {
                _runtimeMesh.Clear();
                _runtimeMesh.indexFormat = IndexFormat.UInt32;
            }

            _runtimeMesh.SetVertices(verts);
            _runtimeMesh.SetColors(colors);
            _runtimeMesh.SetTriangles(tris, 0);
            _runtimeMesh.RecalculateNormals();
            _runtimeMesh.RecalculateBounds();
            mf.sharedMesh = _runtimeMesh;
        }

        private void AddZoneClumps(List<(Vector3 pos, float yaw, float height, float width)> dest,
            System.Random rng, int targetCount, float minX, float maxX, float minZ, float maxZ,
            float minH, float maxH)
        {
            var added = 0;
            for (var attempt = 0; attempt < targetCount * 4 && added < targetCount; attempt++)
            {
                var x = Mathf.Lerp(minX, maxX, (float)rng.NextDouble());
                var z = Mathf.Lerp(minZ, maxZ, (float)rng.NextDouble());
                if (IsExcluded(x, z)) continue;

                var distEdge = Mathf.Min(Mathf.Abs(Mathf.Abs(x) - fenceX), Mathf.Abs(Mathf.Abs(z) - fenceZ));
                var borderBoost = distEdge < 2.2f ? 1.25f : 1.0f;
                var h = Mathf.Lerp(minH, maxH, (float)rng.NextDouble()) * borderBoost;
                var w = Mathf.Lerp(0.044f, 0.072f, (float)rng.NextDouble());
                var y = SampleGardenHeight(x, z, halfX, halfZ, fenceX, fenceZ, patioSpots);
                dest.Add((new Vector3(x, y - 0.025f, z), (float)rng.NextDouble() * 360f, h, w));
                added++;
            }
        }

        private bool IsExcluded(float x, float z)
        {
            // Keep clumps out of the pool basin and immediate pool rim apron.
            if (Mathf.Abs(x) < halfX + 1.05f && Mathf.Abs(z) < halfZ + 1.05f) return true;

            var pt = new Vector2(x, z);
            if (patioSpots != null)
            {
                for (var i = 0; i < patioSpots.Length; i++)
                {
                    var dSq = (pt - new Vector2(patioSpots[i].x, patioSpots[i].z)).sqrMagnitude;
                    if (dSq < patioExcludeRadius * patioExcludeRadius) return true;
                }
            }

            if (pathPoints != null)
            {
                var pathRSq = pathExcludeRadius * pathExcludeRadius;
                for (var i = 0; i < pathPoints.Length; i++)
                {
                    if ((pt - pathPoints[i]).sqrMagnitude < pathRSq) return true;
                }
            }
            return false;
        }

        private void DestroyRuntimeMesh()
        {
            if (_runtimeMesh == null) return;
            if (Application.isPlaying) Destroy(_runtimeMesh);
            else DestroyImmediate(_runtimeMesh);
            _runtimeMesh = null;
        }
    }
}
