using System;
using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Physics
{
    /// <summary>One fighter as the resolver sees it for a tick.</summary>
    public struct FighterBody
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Mass;
        public float Radius;
        public bool Dashing;
        public float DashHitBonus;
        public float PushBonus;
    }

    /// <summary>A received impulse of at least the hit threshold (GDD 6.3). Indices point into the resolved array.</summary>
    public readonly struct BodyHit
    {
        public BodyHit(int receiver, int other, float impulse)
        {
            Receiver = receiver;
            Other = other;
            Impulse = impulse;
        }

        public int Receiver { get; }
        public int Other { get; }
        public float Impulse { get; }
    }

    /// <summary>A hit between two registered fighters, for score (last touch) and feedback.</summary>
    public readonly struct FighterHit
    {
        public FighterHit(ulong receiverId, ulong otherId, float impulse)
        {
            ReceiverId = receiverId;
            OtherId = otherId;
            Impulse = impulse;
        }

        public ulong ReceiverId { get; }
        public ulong OtherId { get; }
        public float Impulse { get; }
    }

    /// <summary>
    /// Fighter-to-fighter contacts on the host (GDD 6.3, v1.5; PF05, PF06). PhysX never sees them:
    /// fighters sit on a layer that ignores itself, and every pair is tested here each tick.
    /// The host loop calls <see cref="Step"/> once per tick, after the motors.
    /// </summary>
    public sealed class CollisionResolver : MonoBehaviour
    {
        public const string FighterLayerName = "Fighter";

        [SerializeField] private BalanceProfile balance;

        private sealed class Entry
        {
            public ulong Id;
            public PlayerMotor Motor;
            public Rigidbody Body;
            public SphereCollider Sphere;
        }

        private readonly List<Entry> fighters = new List<Entry>();
        private readonly List<Entry> active = new List<Entry>();
        private readonly List<BodyHit> hits = new List<BodyHit>();
        private FighterBody[] bodies = Array.Empty<FighterBody>();

        public static int FighterLayer => LayerMask.NameToLayer(FighterLayerName);
        public float ForceScale = 1f;
        public float DashHitScale = 1f;

        /// <summary>Raised on the host for every hit, after stun was applied.</summary>
        public event Action<FighterHit> Hit;
        /// <summary>Mọi tiếp xúc quả-quả, kể cả xung lực dưới ngưỡng hit, cho luật chạm cuối.</summary>
        public event Action<ulong, ulong> Contact;

        private void Awake() => UnityEngine.Physics.IgnoreLayerCollision(FighterLayer, FighterLayer, true);

        public void Configure(BalanceProfile balanceProfile) => balance = balanceProfile;

        public void Register(ulong fighterId, PlayerMotor motor)
        {
            Unregister(fighterId);
            motor.gameObject.layer = FighterLayer;
            fighters.Add(new Entry
            {
                Id = fighterId,
                Motor = motor,
                Body = motor.GetComponent<Rigidbody>(),
                Sphere = motor.GetComponent<SphereCollider>(),
            });
        }

        public void Unregister(ulong fighterId) => fighters.RemoveAll(f => f.Id == fighterId);

        public void Step(float fixedDeltaTime)
        {
            active.Clear();
            foreach (var fighter in fighters)
                if (fighter.Motor != null && fighter.Motor.isActiveAndEnabled && !fighter.Motor.Invulnerable) active.Add(fighter);
            if (bodies.Length < active.Count) bodies = new FighterBody[active.Count];

            for (var a = 0; a < active.Count; a++)
            for (var b = a + 1; b < active.Count; b++)
            {
                var radius = active[a].Sphere.radius + active[b].Sphere.radius;
                var offset = active[a].Body.position + active[a].Sphere.center - active[b].Body.position - active[b].Sphere.center;
                if (offset.sqrMagnitude <= radius * radius) Contact?.Invoke(active[a].Id, active[b].Id);
            }

            for (var i = 0; i < active.Count; i++)
            {
                var fighter = active[i];
                var fighterClass = fighter.Motor.FighterClass;
                bodies[i] = new FighterBody
                {
                    Position = fighter.Body.position + fighter.Sphere.center,
                    Velocity = fighter.Body.linearVelocity,
                    Mass = fighter.Body.mass,
                    Radius = fighter.Sphere.radius,
                    Dashing = fighter.Motor.IsDashing,
                    DashHitBonus = fighterClass != null ? fighterClass.DashHitBonus : 1f,
                    PushBonus = fighterClass != null ? fighterClass.PushBonus : 1f,
                };
            }

            hits.Clear();
            ResolveAll(bodies, active.Count, balance, hits, ForceScale, DashHitScale);

            for (var i = 0; i < active.Count; i++)
            {
                active[i].Body.position = bodies[i].Position - active[i].Sphere.center;
                active[i].Body.linearVelocity = bodies[i].Velocity;
            }

            foreach (var hit in hits)
            {
                var receiver = active[hit.Receiver];
                receiver.Motor.Stun(balance.StunSeconds(hit.Impulse, receiver.Body.mass));
                Hit?.Invoke(new FighterHit(receiver.Id, active[hit.Other].Id, hit.Impulse));
            }
        }

        /// <summary>Tests every pair once, in index order (15 pairs for six fighters). Pure.</summary>
        public static void ResolveAll(FighterBody[] bodies, int count, BalanceProfile balance, List<BodyHit> hits,
            float forceScale = 1f, float dashHitScale = 1f)
        {
            for (var a = 0; a < count; a++)
            for (var b = a + 1; b < count; b++)
            {
                if (!Resolve(ref bodies[a], ref bodies[b], balance, out var impulseA, out var impulseB, forceScale, dashHitScale)) continue;
                if (impulseA >= balance.HitThreshold) hits.Add(new BodyHit(a, b, impulseA));
                if (impulseB >= balance.HitThreshold) hits.Add(new BodyHit(b, a, impulseB));
            }
        }

        /// <summary>
        /// One pair (v1.6): j = −(1 + e)(v_rel · n) / (1/m_A + 1/m_B), each side receives
        /// j · b_i · forceScale where b_i uses DashBonus · DashHitBonus when dashing else PushBonus, then 80% of overlap beyond slop is removed.
        /// Returns false when the spheres do not touch.
        /// </summary>
        public static bool Resolve(ref FighterBody a, ref FighterBody b, BalanceProfile balance,
            out float impulseA, out float impulseB, float forceScale = 1f, float dashHitScale = 1f)
        {
            impulseA = impulseB = 0f;
            var offset = b.Position - a.Position;
            var distance = offset.magnitude;
            var penetration = a.Radius + b.Radius - distance;
            if (penetration <= 0f) return false;

            // Same centre: any fixed direction separates them deterministically.
            var normal = distance > 0f ? offset / distance : Vector3.right;
            var inverseA = 1f / a.Mass;
            var inverseB = 1f / b.Mass;
            var inverseSum = inverseA + inverseB;

            var approach = Vector3.Dot(b.Velocity - a.Velocity, normal);
            if (approach < 0f)
            {
                var impulse = -(1f + balance.Restitution) * approach / inverseSum;
                var bonusA = b.Dashing
                    ? balance.DashBonus * (b.DashHitBonus > 0f ? b.DashHitBonus : 1f) * dashHitScale
                    : (b.PushBonus > 0f ? b.PushBonus : 1f);
                var bonusB = a.Dashing
                    ? balance.DashBonus * (a.DashHitBonus > 0f ? a.DashHitBonus : 1f) * dashHitScale
                    : (a.PushBonus > 0f ? a.PushBonus : 1f);
                impulseA = impulse * bonusA * forceScale;
                impulseB = impulse * bonusB * forceScale;
                a.Velocity -= impulseA * inverseA * normal;
                b.Velocity += impulseB * inverseB * normal;
            }

            var correction = Mathf.Max(penetration - balance.PenetrationSlopMeters, 0f)
                             * balance.PenetrationCorrection / inverseSum;
            a.Position -= correction * inverseA * normal;
            b.Position += correction * inverseB * normal;
            return true;
        }
    }
}
