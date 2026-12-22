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
        public IEnumerator NormalRepay_RecordsDashHitAndReturnsOnePointFiveTimesToSource()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(floor);
            floor.transform.localScale = new Vector3(10f, 1f, 10f);
            floor.transform.position = Vector3.down * 0.5f;
            var light = Spawn(1, "Chick", 0f, 0f);
            var normal = Spawn(2, "Cat", 0.8f, 0f);
            var lightMotor = light.GetComponent<PlayerMotor>();
            var normalMotor = normal.GetComponent<PlayerMotor>();
            var dt = Time.fixedDeltaTime;
            var received = 0f;
            var returned = 0f;
            resolver.Hit += hit =>
            {
                if (hit.ReceiverId == 2 && received == 0f) received = hit.Impulse;
                if (hit.ReceiverId == 1) returned = hit.Impulse;
            };
            light.position = Vector3.up * 0.45f;
            normal.position = new Vector3(0.8f, 0.45f, 0f);
            UnityEngine.Physics.SyncTransforms();
            lightMotor.Step(new InputCommand(0, Vector2.right, false, true, 0f), dt);
            lightMotor.Step(new InputCommand(0, Vector2.right, false, false, 0f), dt); // release launches Light (D131)
            resolver.Step(dt);
            Assert.That(received, Is.GreaterThan(0f));

            for (var tick = 0; tick < 40; tick++)
            {
                lightMotor.Step(default, dt);
                normalMotor.Step(default, dt);
            }
            light.position = Vector3.up * 0.45f;
            normal.position = new Vector3(0.8f, 0.45f, 0f);
            light.linearVelocity = normal.linearVelocity = Vector3.zero;
            normalMotor.Step(new InputCommand(0, Vector2.left, false, true, 0f), dt);
            Assert.That(normalMotor.IsDashing, Is.True, "Normal dashes at once (D131)");
            resolver.Step(dt);
            Assert.That(returned, Is.EqualTo(received * 1.5f).Within(0.01f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NormalDash_AtFourSeconds_RaisesSecondImpulse() => AssertNormalRepeat(240, true);

        [UnityTest]
        public IEnumerator NormalDash_AfterFourSeconds_UsesBaseImpulse() => AssertNormalRepeat(241, false);

        private IEnumerator AssertNormalRepeat(int ticksBetweenHits, bool raised)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(floor);
            floor.transform.localScale = new Vector3(10f, 1f, 10f);
            floor.transform.position = Vector3.down * 0.5f;
            var attacker = Spawn(1, "Cat", 0f, 0f);
            var target = Spawn(2, "Cat", 0.8f, 0f);
            var motor = attacker.GetComponent<PlayerMotor>();
            var multiplier = raised ? motor.Class.RepeatDashImpactScale : 1f;
            var impulses = new List<float>();
            resolver.Hit += hit => { if (hit.ReceiverId == 2) impulses.Add(hit.Impulse); };

            for (var dash = 0; dash < 2; dash++)
            {
                attacker.position = Vector3.up * 0.45f;
                target.position = new Vector3(0.8f, 0.45f, 0f);
                attacker.linearVelocity = target.linearVelocity = Vector3.zero;
                UnityEngine.Physics.SyncTransforms();
                motor.Step(default, Time.fixedDeltaTime);
                motor.Step(new InputCommand(0, Vector2.right, false, true, 0f), Time.fixedDeltaTime);
                attacker.linearVelocity = Vector3.right * 7f;
                resolver.Step(Time.fixedDeltaTime);
                if (dash == 0)
                {
                    target.position = new Vector3(8f, 0.45f, 0f);
                    for (var tick = 1; tick < ticksBetweenHits; tick++)
                    {
                        motor.Step(default, Time.fixedDeltaTime);
                        resolver.Step(Time.fixedDeltaTime);
                    }
                }
            }

            Assert.That(motor.DashCharges, Is.Zero);
            Assert.That(impulses, Has.Count.EqualTo(2));
            Assert.That(impulses[1], Is.EqualTo(multiplier * impulses[0]).Within(0.01f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SandAndIce_DashAndReceivedPushKeepWeightOrder()
        {
            Object.DontDestroyOnLoad(resolver.gameObject);
            var classes = new[] { "Heavy", "Normal", "Light" }
                .Select(name => AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Root}/Data/Classes/{name}.asset")).ToArray();
            var dt = Time.fixedDeltaTime;
            foreach (var level in new[] { "L1", "L4" })
            {
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(level);
                yield return new WaitForFixedUpdate();
                Assert.That(UnityEngine.Physics.Raycast(Vector3.up * 2f, Vector3.down, out var hit, 3f), Is.True);
                var friction = hit.collider.sharedMaterial != null
                    ? hit.collider.sharedMaterial.dynamicFriction : Balance.FloorFriction;
                Assert.That(friction, Is.EqualTo(level == "L4" ? Balance.IceFriction : Balance.FloorFriction).Within(0.01f));
                var floor = new GroundInfo(friction, Vector3.zero);
                foreach (var moving in new[] { false, true })
                {
                    var speeds = new float[3];
                    var travel = new float[3];
                    var move = moving ? Vector2.up : Vector2.zero;
                    var press = new InputCommand(0, move, false, true, 0f);
                    var release = new InputCommand(0, move, false, false, 0f);
                    for (var i = 0; i < classes.Length; i++)
                    {
                        var profile = classes[i];
                        var cruise = moving ? profile.MaxSpeed : 0f;
                        var state = new MotorState { Velocity = Vector3.forward * cruise };
                        if (profile.DashChargeSeconds > 0f)
                            for (var tick = 0; tick <= Mathf.CeilToInt(profile.DashChargeSeconds / dt); tick++)
                                PlayerMotor.Tick(ref state, press, floor, Balance, profile, dt);
                        PlayerMotor.Tick(ref state, profile.DashChargeSeconds > 0f ? release : press, floor, Balance, profile, dt);
                        while (state.DashWindupTicks > 0)
                            PlayerMotor.Tick(ref state, release, floor, Balance, profile, dt);
                        speeds[i] = state.Velocity.z;
                        // The dash itself only: the progressive brake after it (D138) is extra slide.
                        for (var tick = 0; tick < 160 && state.DashStateTicks > 0 && state.Velocity.z > cruise; tick++)
                        {
                            travel[i] += (state.Velocity.z - cruise) * dt;
                            PlayerMotor.Tick(ref state, release, floor, Balance, profile, dt);
                        }
                    }
                    Assert.That(speeds[2], Is.GreaterThan(speeds[1]));
                    // Heavy has no dash (D129); Normal's quick dash and Light's full charge fix the other two.
                    if (!moving) Assert.That(travel[0], Is.Zero);
                    if (!moving) Assert.That(travel[1], Is.EqualTo(classes[1].QuickDashDistance).Within(0.015f));
                    if (!moving) Assert.That(travel[2], Is.EqualTo(classes[2].ChargedDashDistance).Within(0.015f));
                    Debug.Log($"WEIGHT_DASH {level} running={moving} Heavy/Normal/Light={travel[0]:F2}/{travel[1]:F2}/{travel[2]:F2} m");
                }

                var slide = new float[3];
                for (var i = 0; i < classes.Length; i++)
                {
                    var profile = classes[i];
                    var attacker = new FighterBody { Mass = classes[1].Mass, Radius = classes[1].Radius,
                        Velocity = Vector3.forward * 6f, Class = classes[1] };
                    var target = new FighterBody { Mass = profile.Mass, Radius = profile.Radius,
                        Position = Vector3.forward * 0.75f, Class = profile };
                    CollisionResolver.Resolve(ref attacker, ref target, Balance, out _, out _);
                    var state = new MotorState { Velocity = target.Velocity };
                    for (var tick = 0; tick < 160 && state.Velocity.z > 0f; tick++)
                    {
                        slide[i] += state.Velocity.z * dt;
                        PlayerMotor.Tick(ref state, default, floor, Balance, profile, dt);
                    }
                }
                Assert.That(slide[0], Is.LessThan(slide[1]));
                Assert.That(slide[1], Is.LessThan(slide[2]));
                Debug.Log($"WEIGHT_PUSH {level} Heavy/Normal/Light={slide[0]:F2}/{slide[1]:F2}/{slide[2]:F2} m");
            }
        }

        [UnityTest]
        public IEnumerator Map1Sand_NormalPushTravelsFurther()
        {
            Object.DontDestroyOnLoad(resolver.gameObject);
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("L1");

            var striker = Spawn(2, "Penguin", -2f, 0f);
            var receiver = Spawn(3, "Penguin", 0f, 0f);
            var motor = receiver.GetComponent<PlayerMotor>();
            var radius = receiver.GetComponent<SphereCollider>().radius;
            striker.position = new Vector3(-radius * 1.94f, radius + 0.015f, 0f);
            receiver.position = new Vector3(0f, radius + 0.015f, 0f);
            receiver.useGravity = true;
            UnityEngine.Physics.SyncTransforms();
            motor.Step(default, Time.fixedDeltaTime);
            Assert.That(motor.Grounded, Is.True);
            striker.linearVelocity = Vector3.right * 6f;
            resolver.Step(Time.fixedDeltaTime);
            Assert.That(receiver.linearVelocity.x, Is.EqualTo(6.3f).Within(0.01f));
            var start = receiver.position.x;
            for (var tick = 0; tick < 60; tick++)
            {
                motor.Step(default, Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            var travel = receiver.position.x - start;
            Assert.That(travel, Is.GreaterThan(1.6f));
            Debug.Log($"MAP1_NORMAL_PUSH travel={travel:F2}");
        }

        [Test]
        public void OrdinaryPush_LightBoostIsLargerButTransmitsLessAtEqualSpeed()
        {
            var profiles = new[] { "Heavy", "Normal", "Light" }
                .Select(name => AssetDatabase.LoadAssetAtPath<ClassProfile>($"{Root}/Data/Classes/{name}.asset")).ToArray();
            Assert.That(profiles[2].PushImpactScale, Is.GreaterThan(profiles[1].PushImpactScale));
            foreach (var target in profiles)
            {
                var pushes = profiles.Select(profile =>
                {
                    var a = new FighterBody { Mass = profile.Mass, Radius = profile.Radius,
                        Velocity = Vector3.right * 6f, Class = profile };
                    var b = new FighterBody { Mass = target.Mass, Radius = target.Radius,
                        Position = Vector3.right * 0.5f, Class = target };
                    CollisionResolver.Resolve(ref a, ref b, Balance, out _, out var push);
                    return push;
                }).ToArray();
                Assert.That(pushes[2], Is.LessThan(pushes[0]).And.LessThan(pushes[1]));
            }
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

            Assert.That(a.linearVelocity.x, Is.EqualTo(-3.4f).Within(0.08f));
            Assert.That(b.linearVelocity.x, Is.EqualTo(5.4f).Within(0.12f));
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
    }
}
#endif
