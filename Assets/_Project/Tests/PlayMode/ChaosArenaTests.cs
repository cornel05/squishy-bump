using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Hazards;
using SquishyBump.Match;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class ChaosArenaTests
    {
        private sealed class EmptyArena : IFighterPhysics, IGameEventSink
        {
            private uint id;
            public uint Tick;
            public readonly List<(uint sentAt, HazardEvent e)> Events = new();
            public IReadOnlyCollection<ulong> FighterIds { get; } = new ulong[0];
            public Vector3 GetPosition(ulong fighterId) => Vector3.zero;
            public bool TryGetFighter(Collider collider, out ulong fighterId) { fighterId = 0; return false; }
            public void AddImpulse(ulong fighterId, Vector3 impulse) { }
            public void ApplyHotFootHop(ulong fighterId, Vector3 lateralVelocity, float upSpeed) { }
            public uint NextEventId() => ++id;
            public void Publish(HazardEvent e) => Events.Add((Tick, e));
            public void Publish(MatchEvent e) { }
        }

        [UnityTest]
        public IEnumerator L5_RealSceneUses469TilesAndWestAirEastFire_AllSpawnsHaveFloor()
        {
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            var ice = Object.FindFirstObjectByType<IceTiles>();
            var cannons = Object.FindFirstObjectByType<Cannons>();
            var bounds = Object.FindFirstObjectByType<TrainingRingBounds>();
            Assert.That(ice, Is.Not.Null, "L5 phải được tạo bằng IceSceneBuilder.BuildL5.");
            Assert.That(ice.TileCount, Is.EqualTo(469));
            Assert.That(cannons, Is.Not.Null);
            Assert.That(cannons.Count, Is.EqualTo(6));
            Assert.That(cannons.Kind(0), Is.EqualTo(CannonKind.Air));
            Assert.That(cannons.Kind(1), Is.EqualTo(CannonKind.Fire));
            // Cannons stand just outside the uneven rim on the west-east axis, so the two sides differ a little.
            Assert.That(cannons.Muzzle(0).x, Is.LessThan(-13.5f));
            Assert.That(cannons.Muzzle(1).x, Is.EqualTo(-cannons.Muzzle(0).x).Within(2f));
            Assert.That(cannons.Muzzle(0).z, Is.EqualTo(0f).Within(0.001f));
            Assert.That(cannons.Muzzle(1).z, Is.EqualTo(0f).Within(0.001f));
            Assert.That(Object.FindObjectsByType<MovingGround>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<RingDrop>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(bounds.SpawnPoints.Count, Is.EqualTo(6));
            UnityEngine.Physics.SyncTransforms();
            foreach (var spawn in bounds.SpawnPoints)
            {
                Assert.That(new Vector2(spawn.position.x, spawn.position.z).magnitude,
                    Is.EqualTo(7.2f).Within(0.001f));
                Assert.That(UnityEngine.Physics.Raycast(spawn.position + Vector3.up, Vector3.down,
                    out var hit, 2f), Is.True);
                Assert.That(hit.collider.GetComponentInParent<IceTiles>(), Is.SameAs(ice));
                Assert.That(hit.collider.sharedMaterial.dynamicFriction, Is.EqualTo(0.6f), "L5 has no ice physics");
                Assert.That(ice.IsIce, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator L5_150Seconds_AppliesOverdriveAt105SecondsAndKeepsConnectivity()
        {
            yield return SceneManager.LoadSceneAsync("L5", LoadSceneMode.Single);
            var ice = Object.FindFirstObjectByType<IceTiles>();
            var cannons = Object.FindFirstObjectByType<Cannons>();
            Assert.That(ice, Is.Not.Null); Assert.That(cannons, Is.Not.Null);
            var arena = new EmptyArena();
            ice.SetSeed(18); ice.Bind(arena, arena); cannons.Bind(arena, arena);
            for (var tick = 1; tick <= 9000; tick++)
            {
                arena.Tick = (uint)tick;
                ice.StepOnHost(tick, (uint)tick, 1f / 60);
                cannons.StepOnHost(tick, (uint)tick, 1f / 60);
                var minSolid = tick < 6300 ? 37 : 28;
                Assert.That(ice.Field.ReservedSolidCount, Is.GreaterThanOrEqualTo(minSolid), $"tick {tick}");
                Assert.That(ice.Field.SolidConnected(true), Is.True, $"tick {tick}");
                for (var i = 0; i < ice.TileCount; i++)
                    Assert.That(ice.TileCollider(i).enabled, Is.EqualTo(
                        ice.Field.Stage(i) == IceStage.Solid || ice.Field.Stage(i) == IceStage.Cracking));
                if (tick % 60 == 0) yield return null;
            }
            var waves = arena.Events.Where(x => x.e.Kind == HazardEventKind.IceTileWarning)
                .GroupBy(x => x.sentAt).OrderBy(x => x.Key).ToArray();
            Assert.That(waves.Length, Is.EqualTo(48));
            for (var i = 0; i < waves.Length; i++)
            {
                var expectedTick = i < 29 ? 210u * (i + 1) : 6300u + 150u * (uint)(i - 29);
                Assert.That(waves[i].Key, Is.EqualTo(expectedTick));
                Assert.That(waves[i].Count(), Is.EqualTo(waves[i].Key < 2700 ? 2 : 3));
                Assert.That(waves[i].All(x => x.e.HostTick - x.sentAt == 90), Is.True);
            }
            var fired = arena.Events.Where(x => x.e.Kind == HazardEventKind.CannonFire).ToArray();
            var gusts = fired.Where(x => cannons.Kind(x.e.Index) == CannonKind.Air).ToArray();
            Assert.That(gusts, Is.Not.Empty);
            for (var i = 1; i < gusts.Length; i++)
            {
                Assert.That(gusts[i].e.HostTick - gusts[i - 1].e.HostTick, Is.EqualTo(240u), "one gust per Chaos period");
                Assert.That(gusts[i].e.Index, Is.Not.EqualTo(gusts[i - 1].e.Index));
            }
            for (var index = 0; index < cannons.Count; index++)
            {
                if (cannons.Kind(index) != CannonKind.Fire) continue;
                var shots = fired.Where(x => x.e.Index == index).Select(x => x.e.HostTick).ToArray();
                Assert.That(shots.Length, Is.GreaterThan(30));
                for (var i = 1; i < shots.Length; i++)
                {
                    var gap = shots[i] - shots[i - 1];
                    if (shots[i] <= 6300u) Assert.That(gap, Is.EqualTo(240u));
                    else if (shots[i - 1] >= 6300u) Assert.That(gap, Is.EqualTo(180u));
                    else Assert.That(gap, Is.InRange(60u, 240u));
                }
                foreach (var shot in shots)
                    Assert.That(arena.Events.Any(x => x.e.Kind == HazardEventKind.CannonAim &&
                        x.e.Index == index && x.e.HostTick == shot && shot - x.sentAt == 60), Is.True,
                        $"cannon {index}, shot {shot} phải có cảnh báo 1 giây");
            }
        }
    }
}
