using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SquishyBump.Hazards
{
    /// <summary>
    /// H01 for the floors of L2–L5: cuts the level's own floor art and colliders into the bands of a
    /// <see cref="RingDrop"/>; ice tiles fall whole. Runs on every peer from the same scene, so the pieces match.
    /// </summary>
    [RequireComponent(typeof(RingDrop))]
    public sealed class ArenaCrumble : MonoBehaviour
    {
        private const float Skin = 0.25f;

        private readonly List<Mesh> meshes = new();
        private Scene scene;
        private RingDrop drop;
        private HazardProfile hazards;
        private bool cut;

        public static RingDrop Create(Scene scene, BalanceProfile balance, HazardProfile hazards, Vector3 center,
            float radius, IReadOnlyList<float> dropSeconds)
        {
            var go = new GameObject("Arena Crumble");
            go.SetActive(false);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = center;
            var drop = go.AddComponent<RingDrop>();
            // L1 ratios: every band is one L1 band wide, relative to the arena.
            drop.Configure(balance, hazards, radius, radius / balance.RingDropSeconds.Count, dropSeconds);
            var crumble = go.AddComponent<ArenaCrumble>();
            crumble.scene = scene;
            crumble.drop = drop;
            crumble.hazards = hazards;
            go.SetActive(true);
            return drop;
        }

        // LateUpdate: the level art is bound to the runtime floors in Start.
        private void LateUpdate()
        {
            if (cut) return;
            cut = true;
            Cut();
        }

        private float Inner(int band) => drop.OuterRadius - (band + 1) * drop.BandWidth;
        private float Remaining => Inner(drop.BandCount - 1);

        private IEnumerable<T> InScene<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>());

        private void Cut()
        {
            CutColliders();
            CutArt();
            var tiles = InScene<IceTiles>().ToArray();
            var ground = InScene<MovingGround>().ToArray();
            var pushers = InScene<PusherBlocks>().ToArray();
            drop.BandFell += band =>
            {
                foreach (var pusher in pushers) DropPushers(pusher, band);
                foreach (var ice in tiles) DropTiles(ice, band);
                foreach (var moving in ground) DropBoxes(moving, band);
            };
        }

        private void CutColliders()
        {
            foreach (var floor in InScene<MeshCollider>().ToArray())
            {
                if (!floor.enabled || floor.isTrigger || floor.GetComponentInParent<IceTiles>() != null) continue;
                if (Mathf.Abs(floor.bounds.max.y - transform.position.y) > 0.1f) continue;
                Extent(floor.sharedMesh, floor.transform, out var min, out var max);
                if (max > drop.OuterRadius + Skin || max <= Remaining + Skin) continue;

                for (var band = 0; band < drop.BandCount; band++)
                    if (Piece(floor, Mathf.Max(min, Inner(band)), Mathf.Min(max, drop.OuterRadius - band * drop.BandWidth))
                        is { } piece) drop.AddCollider(band, piece);
                Piece(floor, min, Mathf.Min(max, Remaining));
                floor.enabled = false;
            }
        }

        private Collider Piece(MeshCollider floor, float inner, float outer)
        {
            if (outer - inner < 0.01f) return null;
            var go = new GameObject($"Floor {inner:0.##}-{outer:0.##}") { layer = floor.gameObject.layer };
            go.transform.position = transform.position;
            go.transform.SetParent(floor.transform, true); // rides L2's rotation; world scale stays 1
            var mesh = AnnulusMesh.Build(inner, outer, 64);
            meshes.Add(mesh);
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.sharedMaterial = floor.sharedMaterial;
            return collider;
        }

        private void Extent(Mesh mesh, Transform at, out float min, out float max)
        {
            min = float.MaxValue;
            max = 0f;
            foreach (var vertex in mesh.vertices)
            {
                var offset = at.TransformPoint(vertex) - transform.position;
                var r = new Vector2(offset.x, offset.z).magnitude;
                min = Mathf.Min(min, r);
                max = Mathf.Max(max, r);
            }
        }

        private void CutArt()
        {
            foreach (var renderer in InScene<MeshRenderer>().ToArray())
            {
                if (!renderer.enabled || renderer.forceRenderingOff || renderer.GetComponentInParent<IceTiles>() != null) continue;
                if (!renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null ||
                    !filter.sharedMesh.isReadable) continue;
                // Floor only: centred on the arena, inside it, top at floor level or below, and crossing a band.
                var bounds = renderer.bounds;
                var offset = bounds.center - transform.position;
                if (new Vector2(offset.x, offset.z).magnitude > 1f || bounds.max.y > transform.position.y + 0.1f)
                    continue;
                Extent(filter.sharedMesh, renderer.transform, out _, out var max);
                if (max > drop.OuterRadius + Skin || max <= Remaining + Skin) continue;

                var mesh = filter.sharedMesh;
                var toWorld = renderer.transform.localToWorldMatrix;
                for (var band = 0; band < drop.BandCount; band++)
                {
                    MeshSlicer.Split(mesh, toWorld, transform.position, Inner(band), out var inner, out var outer);
                    meshes.Add(inner);
                    if (outer.vertexCount > 0) drop.AddArt(band, ArtPiece(renderer, outer));
                    else Destroy(outer);
                    mesh = inner;
                    toWorld = Matrix4x4.identity;
                }
                ArtPiece(renderer, mesh);
                renderer.enabled = false;
            }
        }

        /// <summary>A renderer for a world-space mesh that keeps the source's material and parent (L2 rotation).</summary>
        private MeshRenderer ArtPiece(MeshRenderer source, Mesh mesh)
        {
            meshes.Add(mesh);
            var go = new GameObject(source.name + " piece", typeof(MeshFilter), typeof(MeshRenderer));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetParent(source.transform.parent, true);
            // Vertices are in world space: cancel the parent's pose.
            if (go.transform.parent != null)
            {
                var vertices = mesh.vertices;
                for (var i = 0; i < vertices.Length; i++) vertices[i] = go.transform.InverseTransformPoint(vertices[i]);
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            CopyTint(source, renderer);
            return renderer;
        }

        private static void CopyTint(Renderer from, Renderer to)
        {
            var block = new MaterialPropertyBlock();
            from.GetPropertyBlock(block);
            to.SetPropertyBlock(block);
        }

        private void DropTiles(IceTiles ice, int band)
        {
            var outer = drop.OuterRadius - band * drop.BandWidth;
            for (var i = 0; i < ice.TileCount; i++)
            {
                if (ice.IsPermanentHole(i)) continue;
                var offset = ice.TileCenter(i) - transform.position;
                var r = new Vector2(offset.x, offset.z).magnitude;
                if (r <= Inner(band) || band > 0 && r > outer) continue;

                // A tile already down (cracked away) has nothing left to sink.
                if (ice.TileCollider(i).enabled)
                {
                    var visual = ice.TileCollider(i).transform.Find("Visual").gameObject;
                    var clone = Instantiate(visual, visual.transform.position, visual.transform.rotation, transform);
                    var sources = visual.GetComponentsInChildren<Renderer>(true);
                    var copies = clone.GetComponentsInChildren<Renderer>(true);
                    for (var k = 0; k < copies.Length; k++)
                    {
                        copies[k].forceRenderingOff = sources[k].forceRenderingOff;
                        CopyTint(sources[k], copies[k]);
                        if (copies[k] is LineRenderer) copies[k].enabled = false;
                        else if (copies[k] is MeshRenderer mesh && mesh.enabled && !mesh.forceRenderingOff) drop.AddArt(band, mesh);
                    }
                }
                ice.MarkPermanentHole(i);
            }
        }

        private void DropBoxes(MovingGround moving, int band)
        {
            foreach (var box in moving.Boxes)
            {
                var offset = box.bounds.center - transform.position;
                if (!box.enabled || new Vector2(offset.x, offset.z).magnitude <= Inner(band)) continue;
                box.enabled = false;
                foreach (var renderer in box.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.enabled) drop.AddArt(band, renderer);
            }
        }

        // A block runs the whole lane, so it goes with the first band the lane reaches into.
        private void DropPushers(PusherBlocks pushers, int band)
        {
            if (hazards.PusherDockX <= Inner(band) || !pushers.GetBlockCollider(0).enabled) return;
            pushers.Fall();
            for (var i = 0; i < pushers.Count; i++)
                foreach (var renderer in pushers.GetBlockCollider(i).GetComponentsInChildren<MeshRenderer>())
                    if (renderer.enabled) drop.AddArt(band, renderer);
        }

        private void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
        }
    }
}
