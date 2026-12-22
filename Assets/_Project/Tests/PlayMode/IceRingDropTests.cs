using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Hazards;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class IceRingDropTests
    {
        private sealed class NoFighters : IFighterPhysics, IGameEventSink
        {
            private uint id;
            public IReadOnlyCollection<ulong> FighterIds { get; } = new ulong[0];
            public Vector3 GetPosition(ulong fighterId) => Vector3.zero;
            public bool TryGetFighter(Collider collider, out ulong fighterId) { fighterId = 0; return false; }
            public void AddImpulse(ulong fighterId, Vector3 impulse) { }
            public void ApplyHotFootHop(ulong fighterId, Vector3 lateralVelocity, float upSpeed) { }
            public uint NextEventId() => ++id;
            public void Publish(HazardEvent e) { }
            public void Publish(MatchEvent e) { }
        }

        [UnityTest]
        public IEnumerator RingDrops_RemoveTilesOutsideInAndKeepTheFloorOnePiece([Values(4, 5)] int number)
        {
            yield return SceneManager.LoadSceneAsync($"L{number}", LoadSceneMode.Single);
            yield return null;
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/L{number}.asset");
            Assert.That(level.CrumbleSeconds, Is.Not.Empty);
            var ice = Object.FindFirstObjectByType<IceTiles>();
            var stub = new NoFighters();
            ice.SetSeed(7);
            ice.Bind(stub, stub);
            var radius = level.ArenaRadiusMeters;
            var drop = ice.CreateRingDrop(SceneManager.GetActiveScene(), Vector3.zero, radius, level.CrumbleSeconds);
            var width = drop.BandWidth;
            foreach (var cannons in Object.FindObjectsByType<Cannons>(FindObjectsSortMode.None))
                Assert.That(cannons.StopSeconds, Is.EqualTo(level.CrumbleSeconds[level.CrumbleSeconds.Count - 2]),
                    "no cannon fire through the last two drops");
            var dt = Time.fixedDeltaTime;

            var tick = 0;
            for (var band = 0; band < level.CrumbleSeconds.Count; band++)
            {
                var until = Mathf.RoundToInt(level.CrumbleSeconds[band] / dt) + 1;
                for (; tick < until; tick++) ice.StepOnHost(tick + 1, (uint)tick + 1, dt);
                for (var i = 0; i < ice.TileCount; i++)
                {
                    var offset = ice.TileCenter(i);
                    var d = new Vector2(offset.x, offset.z).magnitude;
                    var tileBand = Mathf.Max(0, Mathf.FloorToInt((radius - d) / width));
                    if (tileBand <= band)
                        Assert.That(ice.TileCollider(i).enabled, Is.False, $"tile {i} at {d:0.0} m after drop {band}");
                }
                Assert.That(ice.Field.SolidConnected(true), Is.True, $"floor in one piece after drop {band}");
                Assert.That(ice.Field.ReservedSolidCount, Is.GreaterThan(0), $"floor left after drop {band}");
            }
            yield return null;
        }
    }
}
