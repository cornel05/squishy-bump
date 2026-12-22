using NUnit.Framework;
using SquishyBump.Core;
using SquishyBump.Physics;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Tests.PlayMode
{
    public sealed class DashMarkTests
    {
        private GameObject root;
        private CollisionResolver resolver;

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{path}.asset");

        private static float Dt => Time.fixedDeltaTime;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("marks");
            resolver = root.AddComponent<CollisionResolver>();
            resolver.Configure(Load<BalanceProfile>("Balance/BalanceProfile"));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        private PlayerMotor Spawn(ulong id, string name, float z)
        {
            var go = new GameObject(name, typeof(Rigidbody), typeof(SphereCollider));
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(0f, 50f, z);
            go.GetComponent<Rigidbody>().position = go.transform.position;
            var motor = go.AddComponent<PlayerMotor>();
            motor.Configure(Load<BalanceProfile>("Balance/BalanceProfile"), Load<ClassProfile>("Classes/" + name));
            go.GetComponent<Rigidbody>().mass = motor.Class.Mass;
            resolver.Register(id, motor);
            return motor;
        }

        private static InputCommand Command(bool dash) => new InputCommand(1, Vector2.zero, false, dash, 0f);

        [Test]
        public void NormalHit_MarksTheTargetForTheWindow()
        {
            var normal = Spawn(0, "Normal", 0f);
            Spawn(1, "Light", 0.6f);
            normal.Step(Command(true), Dt); // Normal dashes at once (D131)
            resolver.Step(Dt);
            var window = Mathf.RoundToInt(normal.Class.RepeatDashWindowSeconds / Dt);

            Assert.That(resolver.TryGetMark(0, Dt, out var target, out var ticks), Is.True);
            Assert.That((target, ticks), Is.EqualTo((1UL, window)));

            normal.transform.position = normal.GetComponent<Rigidbody>().position = new Vector3(20f, 50f, 0f);
            for (var i = 0; i < window - 1; i++) resolver.Step(Dt);
            Assert.That(resolver.TryGetMark(0, Dt, out _, out _), Is.True, "last tick of the window");
            resolver.Step(Dt);
            Assert.That(resolver.TryGetMark(0, Dt, out _, out _), Is.False, "expired");
        }

        [Test]
        public void LightHit_ShowsNoMark()
        {
            var light = Spawn(0, "Light", 0f);
            Spawn(1, "Normal", 0.6f);
            light.Step(Command(true), Dt);
            light.Step(Command(false), Dt); // Light launches on release (D131)
            resolver.Step(Dt);

            Assert.That(resolver.TryGetMark(0, Dt, out _, out _), Is.False, "Light has no repeat-hit special (D138)");
        }

        [Test]
        public void TargetLeavingPlay_EndsTheMarkForGood()
        {
            var normal = Spawn(0, "Normal", 0f);
            var other = Spawn(1, "Light", 0.6f);
            normal.Step(Command(true), Dt);
            resolver.Step(Dt);
            Assert.That(resolver.TryGetMark(0, Dt, out _, out _), Is.True);

            resolver.Unregister(1);
            resolver.Register(1, other);

            Assert.That(resolver.TryGetMark(0, Dt, out _, out _), Is.False);
        }

        [Test]
        public void NormalHit_MarksTheAttackerUntilTheNextDashEnds()
        {
            var normal = Spawn(0, "Normal", 0.6f);
            var attacker = Spawn(1, "Light", 0f);
            attacker.Step(Command(true), Dt);
            attacker.Step(Command(false), Dt); // Light launches on release (D131)
            resolver.Step(Dt);

            Assert.That(resolver.TryGetMark(0, Dt, out var target, out var ticks), Is.True);
            Assert.That((target, ticks), Is.EqualTo((1UL, 0)));

            attacker.transform.position = attacker.GetComponent<Rigidbody>().position = new Vector3(20f, 50f, 0f);
            // Stun from the hit, then a dash that misses.
            for (var i = 0; i < 300; i++)
            {
                normal.Step(Command(i == 120), Dt);
                resolver.Step(Dt);
            }
            Assert.That(resolver.TryGetMark(0, Dt, out _, out _), Is.False);
        }
    }
}
