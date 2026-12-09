using System;
using System.Collections.Generic;
using System.Linq;
using SquishyBump.Hazards;
using UnityEngine;

namespace SquishyBump.App
{
    public enum LevelArtMode { None, MovingGround, IceMeshTiles, IceBricks }

    /// <summary>
    /// Binds pre-placed Creative arena art to runtime-generated hazard visuals (L2 MovingGround, L4/L5 IceTiles).
    /// Runs on every peer without AssetDatabase so standalone builds mirror Editor scenes.
    /// </summary>
    public sealed class LevelArtBinder : MonoBehaviour
    {
        [Serializable]
        public struct IcePaletteEntry
        {
            public Vector2 Xz;
            public Color Color;
        }

        [Serializable]
        public struct IceBrickEntry
        {
            public Renderer Renderer;
            public Color Color;
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private LevelArtMode mode;

        [Header("Moving Ground (L2)")]
        [SerializeField] private Transform turntableArt;
        [SerializeField] private Transform ringArt;
        [SerializeField] private float turntableLift = 0.002f;
        [SerializeField] private Transform[] obstacleArts;
        [SerializeField] private float obstacleScaleMultiplier = 1.55f;
        [SerializeField] private Transform[] pusherArts;
        [SerializeField] private float pusherScaleMultiplier = 1f;

        [Header("Ice Tiles (L4 / L5)")]
        [SerializeField] private Mesh bakedTileMesh;
        [SerializeField] private IcePaletteEntry[] palette;
        [SerializeField] private IceBrickEntry[] bricks;

        private Material runtimeMaterial;
        private readonly List<Mesh> carrierMeshes = new();
        private readonly List<(Renderer Carrier, Renderer Art, Color BaseColor)> skins = new();
        private readonly List<(Transform Art, BoxCollider Box, Vector3 OriginalCenter, Vector3 OriginalSize)> boundObstacles = new();
        private MaterialPropertyBlock carrierBlock;
        private MaterialPropertyBlock artBlock;

        public bool IsBound { get; private set; }
        public int BoundTileCount => skins.Count;
        public int MatchedIceCarrierCount { get; private set; }
        public int BoundObstacleCount { get; private set; }

        public void ConfigureMovingGround(Transform turntableVisual, Transform ringVisual, float lift = 0.002f, Transform[] obstacles = null, float obstacleScale = 1.55f)
        {
            mode = LevelArtMode.MovingGround;
            turntableArt = turntableVisual;
            ringArt = ringVisual;
            turntableLift = lift;
            obstacleArts = obstacles;
            obstacleScaleMultiplier = obstacleScale;
        }

        public void ConfigurePusherArt(Transform[] visuals, float scaleMultiplier)
        {
            pusherArts = visuals;
            pusherScaleMultiplier = scaleMultiplier;
        }

        public void ConfigureIceMeshTiles(Mesh tileMesh, IcePaletteEntry[] tilePalette)
        {
            mode = LevelArtMode.IceMeshTiles;
            bakedTileMesh = tileMesh;
            palette = tilePalette;
        }

        public void ConfigureIceBricks(IceBrickEntry[] boardBricks)
        {
            mode = LevelArtMode.IceBricks;
            bricks = boardBricks;
        }

        private void Start()
        {
            switch (mode)
            {
                case LevelArtMode.MovingGround:
                    BindMovingGround();
                    break;
                case LevelArtMode.IceMeshTiles:
                    BindIceMeshTiles();
                    break;
                case LevelArtMode.IceBricks:
                    BindIceBricks();
                    break;
            }
        }

        private void LateUpdate()
        {
            if (mode == LevelArtMode.IceMeshTiles || mode == LevelArtMode.IceBricks)
                SyncTileSkins();
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
            foreach (var mesh in carrierMeshes) Destroy(mesh);
        }

        private void BindMovingGround()
        {
            var moving = FindInScene<MovingGround>();
            if (moving == null || turntableArt == null || ringArt == null) return;

            var turntableTransform = moving.transform.Find("Turntable");
            var ringTransform = moving.transform.Find("Obstacle Ring");
            if (turntableTransform == null || ringTransform == null) return;

            var turntable = turntableTransform.GetComponent<Renderer>();
            var ring = ringTransform.GetComponent<Renderer>();
            if (turntable == null || ring == null) return;

            var centerRenderer = turntableArt.GetComponent<Renderer>();
            if (centerRenderer != null && centerRenderer.bounds.size.x > 0f)
            {
                var target = turntable.bounds;
                var current = centerRenderer.bounds;
                turntableArt.position += new Vector3(target.center.x - current.center.x,
                    target.max.y - current.max.y + turntableLift, target.center.z - current.center.z);
            }

            var ringRenderer = ringArt.GetComponent<Renderer>();
            if (ringRenderer != null && ringRenderer.bounds.size.x > 0f)
            {
                var target = ring.bounds;
                var current = ringRenderer.bounds;
                ringArt.position += new Vector3(target.center.x - current.center.x,
                    target.max.y - current.max.y, target.center.z - current.center.z);
            }

            turntableArt.SetParent(turntable.transform, true);
            ringArt.SetParent(ring.transform, true);
            turntable.enabled = false;
            ring.enabled = false;

            BoundObstacleCount = 0;
            boundObstacles.Clear();
            if (obstacleArts != null)
            {
                for (var i = 0; i < obstacleArts.Length; i++)
                {
                    var art = obstacleArts[i];
                    var box = ringTransform.Find($"Box {i}");
                    if (art == null || box == null) continue;
                    var boxCollider = box.GetComponent<BoxCollider>();
                    if (boxCollider == null) continue;
                    var originalCenter = boxCollider.center;
                    var originalSize = boxCollider.size;

                    foreach (var r in box.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                    FitObstacleToBox(art, boxCollider, obstacleScaleMultiplier);
                    art.SetParent(box, true);
                    FitBoxColliderToArt(art, boxCollider);
                    boundObstacles.Add((art, boxCollider, originalCenter, originalSize));
                    BoundObstacleCount++;
                }
            }

            var pushers = FindInScene<PusherBlocks>();
            if (pushers != null && pusherArts != null)
            {
                for (var i = 0; i < Mathf.Min(pushers.Count, pusherArts.Length); i++)
                {
                    var art = pusherArts[i];
                    if (art == null) continue;
                    var box = pushers.GetBlockCollider(i);
                    FitObstacleToBox(art, box, pusherScaleMultiplier);
                    box.GetComponent<Renderer>().enabled = false;
                    art.SetParent(box.transform, true);
                }
            }

            IsBound = true;
        }

        public void ApplyObstacleScale(float multiplier)
        {
            obstacleScaleMultiplier = Mathf.Max(0.1f, multiplier);
            for (var i = 0; i < boundObstacles.Count; i++)
            {
                var (art, box, originalCenter, originalSize) = boundObstacles[i];
                if (art == null || box == null) continue;
                box.center = originalCenter;
                box.size = originalSize;
                FitObstacleToBox(art, box, obstacleScaleMultiplier);
                FitBoxColliderToArt(art, box);
            }
        }

        private static void FitObstacleToBox(Transform art, BoxCollider box, float scaleMultiplier)
        {
            var artRenderers = art.GetComponentsInChildren<Renderer>(true);
            if (artRenderers.Length == 0) return;

            var boxWorldSize = Vector3.Scale(box.size, box.transform.lossyScale);
            var targetExtent = Mathf.Max(boxWorldSize.x, boxWorldSize.y, boxWorldSize.z);
            var targetCenter = box.transform.TransformPoint(box.center);
            var targetBottomY = targetCenter.y - boxWorldSize.y * 0.5f;

            var current = EncapsulateBounds(artRenderers);
            var maxExtent = Mathf.Max(current.size.x, current.size.y, current.size.z);
            if (maxExtent > 1e-4f)
            {
                var factor = (targetExtent * scaleMultiplier) / maxExtent;
                art.localScale *= factor;
                current = EncapsulateBounds(artRenderers);
            }

            art.position += new Vector3(
                targetCenter.x - current.center.x,
                targetBottomY - current.min.y,
                targetCenter.z - current.center.z);
        }

        // The tumblers are round: a box over their bounding box is wider than the body at the corners. The footprint
        // is shrunk by this factor to sit between the flat sides and the rounded corners.
        private const float RoundedFootprintInset = 0.9f;

        private static void FitBoxColliderToArt(Transform art, BoxCollider box)
        {
            var renderers = art.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            var min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            void Include(Vector3 world)
            {
                var local = box.transform.InverseTransformPoint(world);
                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }

            foreach (var r in renderers)
            {
                // Real vertices give the true silhouette; renderer bounds are padded and ballooned by rotation.
                if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null && filter.sharedMesh.isReadable)
                {
                    foreach (var v in filter.sharedMesh.vertices) Include(r.transform.TransformPoint(v));
                    continue;
                }
                var lb = r.localBounds;
                var c = lb.center;
                var e = lb.extents;
                for (var sx = -1; sx <= 1; sx += 2)
                for (var sy = -1; sy <= 1; sy += 2)
                for (var sz = -1; sz <= 1; sz += 2)
                    Include(r.transform.TransformPoint(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
            }

            var center = (min + max) * 0.5f;
            var size = max - min;
            size.x *= RoundedFootprintInset;
            size.z *= RoundedFootprintInset;
            box.center = center;
            box.size = size;
        }

        private static Bounds EncapsulateBounds(Renderer[] renderers)
        {
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private void BindIceMeshTiles()
        {
            var ice = FindInScene<IceTiles>();
            if (ice == null || ice.TileCount == 0 || bakedTileMesh == null || palette == null || palette.Length == 0)
                return;

            var carriers = CollectIceCarriers(ice);
            if (carriers.Length == 0) return;

            runtimeMaterial = CreateIceMaterial(carriers[0].sharedMaterial, "L4 Creative Ice Runtime");
            for (var i = 0; i < carriers.Length; i++)
            {
                var carrier = carriers[i];
                if (carrier == null) continue;
                carrier.forceRenderingOff = true;

                var tile = new GameObject("CreativeIceTile");
                tile.transform.SetParent(carrier.transform, false);
                tile.AddComponent<MeshFilter>().sharedMesh = bakedTileMesh;
                var art = tile.AddComponent<MeshRenderer>();
                art.sharedMaterial = runtimeMaterial;

                var center = carrier.bounds.center;
                var bestColor = palette[0].Color;
                var bestDist = float.MaxValue;
                for (var p = 0; p < palette.Length; p++)
                {
                    var dx = palette[p].Xz.x - center.x;
                    var dz = palette[p].Xz.y - center.z;
                    var dist = dx * dx + dz * dz;
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestColor = palette[p].Color;
                    }
                }
                skins.Add((carrier, art, bestColor));
            }

            SyncTileSkins();
            IsBound = skins.Count > 0;
        }

        private void BindIceBricks()
        {
            var ice = FindInScene<IceTiles>();
            if (ice == null || ice.TileCount == 0 || bricks == null || bricks.Length == 0) return;

            var carriers = CollectIceCarriers(ice);
            if (carriers.Length == 0) return;

            runtimeMaterial = CreateIceMaterial(carriers[0].sharedMaterial, "L5 Creative Lego Runtime");
            var matched = new List<Renderer>[carriers.Length];
            var colours = new Dictionary<Renderer, Color>();
            var maxMatchDistance = 0.6f * ice.TilePitch;
            for (var i = 0; i < carriers.Length; i++)
                if (carriers[i] != null) carriers[i].forceRenderingOff = true;

            for (var i = 0; i < bricks.Length; i++)
            {
                var brick = bricks[i].Renderer;
                if (brick == null) continue;

                var brickCenter = brick.bounds.center;
                var nearestIndex = -1;
                var bestDist = float.MaxValue;
                for (var c = 0; c < carriers.Length; c++)
                {
                    var carrier = carriers[c];
                    if (carrier == null) continue;
                    var cc = carrier.bounds.center;
                    var dx = cc.x - brickCenter.x;
                    var dz = cc.z - brickCenter.z;
                    var dist = dx * dx + dz * dz;
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        nearestIndex = c;
                    }
                }
                if (nearestIndex < 0 || bestDist > maxMatchDistance * maxMatchDistance) continue;
                var nearest = carriers[nearestIndex];
                (matched[nearestIndex] ??= new List<Renderer>()).Add(brick);

                brick.sharedMaterial = runtimeMaterial;
                brick.transform.position += Vector3.up * (nearest.bounds.max.y - brick.bounds.max.y);
                brick.transform.SetParent(nearest.transform, true);
                colours[brick] = bricks[i].Color;
            }

            // The ice rules only drop tiles while the floor is one piece: hand stray carriers' bricks to the main one.
            MergeStrayCarriers(ice, carriers, matched);

            // Match by scene geometry and fixed tile index on every peer.
            for (var i = 0; i < matched.Length; i++)
            {
                if (matched[i] == null)
                {
                    ice.MarkPermanentHole(i);
                    continue;
                }
                MatchedIceCarrierCount++;
                foreach (var brick in matched[i]) skins.Add((carriers[i], brick, colours[brick]));
                FitColliderToBricks((MeshCollider)ice.TileCollider(i), matched[i]);
            }
            SyncTileSkins();
            IsBound = skins.Count > 0;
        }

        private static void MergeStrayCarriers(IceTiles ice, Renderer[] carriers, List<Renderer>[] matched)
        {
            var cells = ice.Field.Cells;
            bool Adjacent(int a, int b)
            {
                int q = cells[a].Q - cells[b].Q, r = cells[a].R - cells[b].R;
                return Mathf.Max(Mathf.Abs(q), Mathf.Abs(r), Mathf.Abs(q + r)) == 1;
            }

            var left = Enumerable.Range(0, matched.Length).Where(i => matched[i] != null).ToList();
            var main = new List<int>();
            while (left.Count > 0)
            {
                var group = new List<int> { left[0] };
                left.RemoveAt(0);
                for (var g = 0; g < group.Count; g++)
                {
                    var next = left.Where(i => Adjacent(i, group[g])).ToArray();
                    group.AddRange(next);
                    left.RemoveAll(next.Contains);
                }
                if (group.Count > main.Count) main = group;
            }

            for (var i = 0; i < matched.Length; i++)
            {
                if (matched[i] == null || main.Contains(i)) continue;
                var target = main.OrderBy(m => (ice.TileCenter(m) - ice.TileCenter(i)).sqrMagnitude).ThenBy(m => m).First();
                foreach (var brick in matched[i]) brick.transform.SetParent(carriers[target].transform, true);
                matched[target].AddRange(matched[i]);
                matched[i] = null;
            }
        }

        // The hex prism is wider than its bricks: rebuild the collider so art gaps are real holes.
        private void FitColliderToBricks(MeshCollider floor, List<Renderer> covering)
        {
            var depth = floor.sharedMesh.bounds.size.y;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var brick in covering)
            {
                var local = brick.localBounds;
                var min = new Vector3(float.MaxValue, 0f, float.MaxValue);
                var max = new Vector3(float.MinValue, 0f, float.MinValue);
                for (var corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                    var p = floor.transform.InverseTransformPoint(
                        brick.transform.TransformPoint(local.center + Vector3.Scale(local.extents, sign)));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
                AddBox(vertices, triangles, new Vector3(min.x, -depth, min.z), new Vector3(max.x, 0f, max.z));
            }
            var mesh = new Mesh { name = "L5 brick collider" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            carrierMeshes.Add(mesh);
            floor.sharedMesh = mesh;
        }

        private static void AddBox(List<Vector3> vertices, List<int> triangles, Vector3 min, Vector3 max)
        {
            var first = vertices.Count;
            // Corner bits: 1 = +x, 2 = +y, 4 = +z. Faces are wound outward.
            for (var i = 0; i < 8; i++)
                vertices.Add(new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
            foreach (var i in new[] { 2, 6, 7, 2, 7, 3, 0, 1, 5, 0, 5, 4, 0, 4, 6, 0, 6, 2,
                         1, 3, 7, 1, 7, 5, 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6 })
                triangles.Add(first + i);
        }

        private void SyncTileSkins()
        {
            if (skins.Count == 0) return;
            carrierBlock ??= new MaterialPropertyBlock();
            artBlock ??= new MaterialPropertyBlock();

            for (var i = 0; i < skins.Count; i++)
            {
                var (carrier, art, baseColor) = skins[i];
                if (carrier == null || art == null) continue;
                art.enabled = carrier.enabled;

                Color applied;
                if (carrier.HasPropertyBlock())
                {
                    carrier.GetPropertyBlock(carrierBlock);
                    var state = carrierBlock.GetColor(BaseColorId);
                    bool redFlash = state.r > state.b;
                    applied = redFlash ? state : baseColor;
                    applied.a = state.a > 0f || redFlash || state != default ? state.a : 1f;
                }
                else
                {
                    applied = baseColor;
                    applied.a = 1f;
                }
                artBlock.SetColor(BaseColorId, applied);
                art.SetPropertyBlock(artBlock);
            }
        }

        private static Renderer[] CollectIceCarriers(IceTiles ice)
        {
            var carriers = new Renderer[ice.TileCount];
            for (var i = 0; i < ice.TileCount; i++)
            {
                var visual = ice.TileCollider(i).transform.Find("Visual");
                if (visual != null) carriers[i] = visual.GetComponent<Renderer>();
            }
            return carriers;
        }

        private static Material CreateIceMaterial(Material template, string name) =>
            template != null
                ? new Material(template) { name = name }
                : new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };

        private T FindInScene<T>() where T : Component
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
