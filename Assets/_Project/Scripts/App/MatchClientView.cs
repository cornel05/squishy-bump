using System;
using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;
using SquishyBump.Net.Sync;
using SquishyBump.Physics;
using SquishyBump.Presentation;
using Unity.Netcode;
using UnityEngine;

namespace SquishyBump.App
{
    /// <summary>
    /// Client side of a match: uploads local input at 60 Hz (last three commands per packet) and shows every
    /// fighter from host snapshots, 100 ms behind (GDD 10.4). View fighters are kinematic and never simulated:
    /// the client writes no gameplay state. No prediction yet (SB-22), so the own fruit is interpolated too.
    /// </summary>
    public sealed class MatchClientView : IDisposable
    {
        private readonly GameplayBootstrap bootstrap;
        private readonly NetworkManager manager;
        private readonly GameObject[] prefabs;
        private readonly CameraRig cameraRig;
        private readonly LocalPlayerInput input;
        private readonly SnapshotBuffer buffer;
        private readonly float tickSeconds;
        private readonly float fighterVisualScale;
        private readonly List<InputCommand> recent = new();
        private readonly Dictionary<ushort, GameObject> views = new();
        private readonly Dictionary<ushort, Renderer[]> visibleRenderers = new();
        private readonly Dictionary<ushort, RollVisual> visuals = new();

        public MatchClientView(GameplayBootstrap bootstrap, GameObject[] prefabs, CameraRig cameraRig,
            LocalPlayerInput input, BalanceProfile balance, float fighterVisualScale = 1f)
        {
            this.bootstrap = bootstrap;
            manager = bootstrap.GetComponent<NetworkManager>();
            this.prefabs = prefabs;
            this.cameraRig = cameraRig;
            this.input = input;
            this.fighterVisualScale = fighterVisualScale > 0f ? fighterVisualScale : 1f;
            tickSeconds = 1f / balance.FixedStepHz;
            buffer = new SnapshotBuffer(tickSeconds, balance.InterpolationBufferSeconds);
            bootstrap.Sync.SnapshotReceived += OnSnapshot;
        }

        private MarkRing markRing;

        public IReadOnlyDictionary<ushort, GameObject> Views => views;
        public SnapshotBuffer Buffer => buffer;
        public event Action<ushort, GameObject> ViewSpawned;

        /// <summary>Seconds since GO at the host time this client renders; false before GO.</summary>
        public bool TryPlayingSeconds(float now, out float seconds)
        {
            seconds = 0f;
            var newest = buffer.Newest;
            if (newest == null || newest.GoTick == 0) return false;
            seconds = buffer.RenderTime(now) - newest.GoTick * tickSeconds;
            return seconds >= 0f;
        }

        private void OnSnapshot(WorldSnapshot snapshot) => buffer.Add(snapshot, Time.time);

        public void FixedUpdate()
        {
            recent.Add(input.Sample());
            if (recent.Count > SyncCodec.CommandsPerPacket) recent.RemoveAt(0);
            bootstrap.Sync.SendInput(recent);
        }

        public void Update(float now)
        {
            var newest = buffer.Newest;
            if (newest == null) return;
            var own = (ushort)manager.LocalClientId;
            foreach (var f in newest.Fighters)
            {
                if (!views.TryGetValue(f.Id, out var view))
                {
                    if (f.Fruit >= prefabs.Length) continue;
                    view = UnityEngine.Object.Instantiate(prefabs[f.Fruit], f.Position, Quaternion.identity);
                    view.GetComponent<Rigidbody>().isKinematic = true;
                    foreach (var c in view.GetComponents<Collider>()) c.enabled = false;
                    views[f.Id] = view;
                    visibleRenderers[f.Id] = view.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    var visual = view.GetComponentInChildren<RollVisual>();
                    if (visual != null) visual.SetVisualScale(fighterVisualScale);
                    visuals[f.Id] = visual;
                    ViewSpawned?.Invoke(f.Id, view);
                    if (f.Id == own && cameraRig != null) cameraRig.Follow(view.transform);
                }
                var sampledOk = buffer.TrySample(f.Id, now, out var position, out var sampled);
                // Also hidden while the delayed render time is still before the respawn.
                const FighterFlags gone = FighterFlags.Out | FighterFlags.Respawning;
                var alive = ((f.Flags | sampled.Flags) & gone) == 0 &&
                    !bootstrap.MatchState.OutFighters.Contains((ulong)f.Id) && !bootstrap.MatchState.Eliminated.ContainsKey(f.Id);
                if (sampledOk)
                {
                    view.transform.position = position;
                    if (alive && visuals.TryGetValue(f.Id, out var visual) && visual != null)
                    {
                        visual.SetDashing((sampled.Flags & FighterFlags.Dashing) != 0);
                        // Newest, not interpolated: a warning must not wait for the buffer. Another fighter's aim is not
                        // sent, so its last movement stands in.
                        visual.SetCharging(f.DashCharge == 0 || bootstrap.MatchState.HasResult ? -1f : (f.DashCharge - 1) / 254f,
                            f.Id == own && recent.Count > 0 ? recent[^1].AimYaw : null);
                    }
                }
                view.SetActive(alive);
                var visible = (f.Flags & FighterFlags.Invulnerable) == 0 || Mathf.Repeat(now, 0.5f) < 0.25f;
                foreach (var renderer in visibleRenderers[f.Id]) renderer.enabled = visible;
            }
            ShowOwnMark(newest, own);
        }

        private void ShowOwnMark(WorldSnapshot newest, ushort own)
        {
            if (markRing == null) markRing = MarkRing.Create(null);
            GameObject target = null;
            ClassProfile holder = null;
            var ticks = 0;
            foreach (var f in newest.Fighters)
            {
                if (f.Id != own || f.MarkTarget == own || bootstrap.MatchState.HasResult) continue;
                if (views.TryGetValue(f.Id, out var view) && views.TryGetValue(f.MarkTarget, out target))
                    holder = view.GetComponent<PlayerMotor>().Class;
                ticks = f.MarkTicks;
            }
            markRing.Show(holder != null ? target.transform : null,
                holder != null ? target.GetComponent<SphereCollider>().radius * fighterVisualScale : 0f,
                ticks, holder, tickSeconds);
        }

        public void Dispose()
        {
            if (markRing != null) UnityEngine.Object.Destroy(markRing.gameObject);
            bootstrap.Sync.SnapshotReceived -= OnSnapshot;
            foreach (var v in views.Values)
                if (v != null) UnityEngine.Object.Destroy(v);
        }
    }
}
