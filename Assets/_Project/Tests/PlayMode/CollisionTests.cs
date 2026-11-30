#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Physics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SquishyBump.Tests.PlayMode
{
    /// <summary>SB-12: CollisionResolver on real fighter prefabs (T02, pure-physics knockback, velocity stun, charge cancel).</summary>
    public sealed class CollisionTests
    {
        const string Root = "Assets/_Project";
        readonly List<GameObject> spawned = new List<GameObject>();
        CollisionResolver resolver;

        static BalanceProfile Balance =>
            AssetDatabase.LoadAssetAtPath<BalanceProfile>($"{Root}/Data/Balance/BalanceProfile.asset");

        [SetUp]
        public void CreateResolver()
        {
            var host = new GameObject("Resolver");
            spawned.Add(host);
            resolver = host.AddComponent<CollisionResolver>();
            resolver.Configure(Balance);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            foreach (var go in spawned) Object.Destroy(go);
            spawned.Clear();
            yield return null;
        }

        Rigidbody Spawn(ulong id, string fruit, float x, float velocityX)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Fighters/{fruit}.prefab");
            var fighter = Object.Instantiate(prefab, new Vector3(x, 5f, 0f), Quaternion.identity);
            spawned.Add(fighter);
            var body = fighter.GetComponent<Rigidbody>();
            body.useGravity = false;
            body.linearVelocity = new Vector3(velocityX, 0f, 0f);
            resolver.Register(id, fighter.GetComponent<PlayerMotor>());
            return body;
        }

        [UnityTest]
        public IEnumerator HeadOn_KnownSpeeds_MatchesFormulaWithinTwoPercent()
        {
            var a = Spawn(1, "Cat", 0f, 5f);
            var b = Spawn(2, "Penguin", 0.9f, -3f);
            var hits = new List<FighterHit>();
            resolver.Hit += hits.Add;
            yield return null;

            resolver.Step(Time.fixedDeltaTime);

            Assert.That(a.linearVelocity.x, Is.EqualTo(-1.4f).Within(1.4f * 0.02f));
            Assert.That(b.linearVelocity.x, Is.EqualTo(3.4f).Within(3.4f * 0.02f));
            Assert.That(hits, Has.Count.EqualTo(2));
            Assert.That(a.GetComponent<PlayerMotor>().IsStunned, Is.True);
        }

        [UnityTest]
        public IEnumerator Hit_StunsForVelocityScaledDurationAndIgnoresInput()
        {
            var a = Spawn(1, "Cat", 0f, 5f);
            Spawn(2, "Penguin", 0.9f, -3f);
            var motor = a.GetComponent<PlayerMotor>();
            var hits = new List<FighterHit>();
            resolver.Hit += hits.Add;
            yield return null;

            resolver.Step(Time.fixedDeltaTime);

            var hitOnA = hits.First(h => h.ReceiverId == 1);
            var stunTicks = Mathf.RoundToInt(Balance.StunSeconds(hitOnA.Impulse, a.mass) / Time.fixedDeltaTime);
            for (var i = 0; i < stunTicks; i++)
            {
                Assert.That(motor.IsStunned, Is.True, $"tick {i}");
                motor.Step(default, Time.fixedDeltaTime);
            }
            Assert.That(motor.IsStunned, Is.False);
        }

        [UnityTest]
        public IEnumerator OverlappingFighters_AreNotSeparatedByPhysX()
        {
            var a = Spawn(1, "Cat", 0f, 0f);
            var b = Spawn(2, "Penguin", 0.5f, 0f);

            for (var i = 0; i < 10; i++) yield return new WaitForFixedUpdate();

            Assert.That(a.position.x, Is.Zero.Within(1e-4f));
            Assert.That(b.position.x, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(a.linearVelocity, Is.EqualTo(Vector3.zero));
        }

        [UnityTest]
        public IEnumerator HitOverThreshold_CancelsActiveSquishChargeAndSetsRecoveryCooldown()
        {
            var a = Spawn(1, "Cat", 0f, 0f);
            var radius = a.GetComponent<SphereCollider>().radius;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, 5f - radius - 0.5f, 0f);
            floor.transform.localScale = new Vector3(6f, 1f, 6f);
            spawned.Add(floor);
            UnityEngine.Physics.SyncTransforms();

            var motorA = a.GetComponent<PlayerMotor>();
            // Charge A past tap threshold (0.15 s = 9 ticks -> 12 ticks).
            var hold = new InputCommand(0, Vector2.zero, false, true, false, 0f);
            for (var i = 0; i < 12; i++) motorA.Step(hold, Time.fixedDeltaTime);
            Assert.That(motorA.IsCharging, Is.True);

            var b = Spawn(2, "Penguin", 0.9f, -6f);
            yield return null;
            resolver.Step(Time.fixedDeltaTime);

            Assert.That(motorA.IsCharging, Is.False);
            Assert.That(motorA.DashCooldownTicks, Is.EqualTo(Mathf.RoundToInt(Balance.ChargeInterruptCooldownSeconds / Time.fixedDeltaTime)));
        }
    }
}
#endif
