using System;
using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Physics
{
    /// <summary>One fighter as the resolver sees it for a tick.</summary>
    public struct FighterBody
    {
        public ulong Id;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Mass;
        public float Radius;
        public bool Dashing;
        public float RepayImpulse;
        public ulong RepaySource;
        public float DashCharge;
        public float RepeatDashImpactScale;
        /// <summary>Extra impact of the Heavy push stack on a non-dash hit (0.05 = +5%).</summary>
        public float PushStackBonus;
        public ClassProfile Class;
    }

    /// <summary>A received impulse of at least the hit threshold (GDD 6.3). Indices point into the resolved array.</summary>
    public readonly struct BodyHit
    {
        public BodyHit(int receiver, int other, float impulse, float stunMass = 0f)
        {
            Receiver = receiver;
            Other = other;
            Impulse = impulse;
            StunMass = stunMass;
        }

        public int Receiver { get; }
        public int Other { get; }
        public float Impulse { get; }
        public float StunMass { get; }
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

        /// <summary>Per-level multiplier on every received impulse (not on a stored Repay).</summary>
        public float ForceScale = 1f;
        /// <summary>Per-level multiplier on the dash-impact branch only.</summary>
        public float DashHitScale = 1f;

        private sealed class Entry
        {
            public ulong Id;
            public PlayerMotor Motor;
            public Rigidbody Body;
            public SphereCollider Sphere;
            public ulong LastHitDash;
            public ulong LastDashTarget;
            public int LastDashHitTick;
            public PushStack Stack;
        }

        private readonly List<Entry> fighters = new List<Entry>();
        private readonly List<Entry> active = new List<Entry>();
        private readonly List<BodyHit> hits = new List<BodyHit>();
        private FighterBody[] bodies = Array.Empty<FighterBody>();
        private int tick;

        public static int FighterLayer => LayerMask.NameToLayer(FighterLayerName);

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

        public void Unregister(ulong fighterId)
        {
            if (fighters.RemoveAll(f => f.Id == fighterId) == 0) return;
            // Leaving play ends every bonus aimed at this fighter (D123).
            foreach (var f in fighters)
            {
                if (f.LastDashTarget == fighterId) f.LastHitDash = 0;
                if (f.Stack.Targets(fighterId)) f.Stack.Clear();
                if (f.Motor != null) f.Motor.ForgetDashSource(fighterId);
            }
        }

        /// <summary>
        /// The dash bonus the holder still has: the marked fighter, and the ticks left of the repeat-dash window
        /// (0 for Repay, which has no timer). The countdown wins while it runs; Repay shows once it is gone (D138).
        /// </summary>
        public bool TryGetMark(ulong holderId, float fixedDeltaTime, out ulong targetId, out int ticksLeft)
        {
            targetId = 0;
            ticksLeft = 0;
            var holder = fighters.Find(f => f.Id == holderId);
            if (holder == null || holder.Motor == null) return false;
            var motor = holder.Motor;
            var profile = motor.FighterClass;
            if (profile.RepeatDashImpactScale > 1f && RepeatMark(holder, profile, fixedDeltaTime, out targetId, out ticksLeft)
                && fighters.Exists(f => f.Id == holder.LastDashTarget)) return true;
            targetId = 0;
            ticksLeft = 0;
            if (motor.StoredDashImpulse > 0f) targetId = motor.StoredDashSource;
            else if (motor.ActiveRepayImpulse > 0f && motor.IsDashing) targetId = motor.ActiveRepaySource;
            else return false;
            var target = targetId;
            return fighters.Exists(f => f.Id == target);
        }

        // Alive until the next dash has ended without a new hit, or the window has passed.
        private bool RepeatMark(Entry holder, ClassProfile profile, float fixedDeltaTime, out ulong targetId, out int ticksLeft)
        {
            targetId = 0;
            ticksLeft = 0;
            var sequence = holder.Motor.DashSequence;
            if (holder.LastHitDash == 0 || sequence != holder.LastHitDash &&
                !(sequence == holder.LastHitDash + 1 && holder.Motor.IsDashing)) return false;
            ticksLeft = Mathf.RoundToInt(profile.RepeatDashWindowSeconds / fixedDeltaTime) - (tick - holder.LastDashHitTick);
            if (ticksLeft <= 0) return false;
            targetId = holder.LastDashTarget;
            return true;
        }

        public void Step(float fixedDeltaTime)
        {
            tick++;
            active.Clear();
            foreach (var fighter in fighters)
                if (fighter.Motor != null && fighter.Motor.isActiveAndEnabled && !fighter.Motor.Invulnerable) active.Add(fighter);
            // A knocked-out, respawning or departed fighter ends every push stack it is part of (D129).
            foreach (var fighter in fighters)
            {
                if (active.Contains(fighter)) continue;
                fighter.Stack.Clear();
                foreach (var other in fighters)
                    if (other.Stack.Targets(fighter.Id)) other.Stack.Clear();
            }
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
                bodies[i] = new FighterBody
                {
                    Id = fighter.Id,
                    Position = fighter.Body.position + fighter.Sphere.center,
                    Velocity = fighter.Body.linearVelocity,
                    Mass = fighter.Body.mass,
                    Radius = fighter.Sphere.radius,
                    Dashing = fighter.Motor.IsDashing,
                    RepayImpulse = fighter.Motor.ActiveRepayImpulse,
                    RepaySource = fighter.Motor.ActiveRepaySource,
                    DashCharge = fighter.Motor.LaunchedDashCharge,
                    Class = fighter.Motor.FighterClass,
                };
            }

            hits.Clear();
            ResolveAll(bodies, active.Count, balance, hits, active, tick, fixedDeltaTime, ForceScale, DashHitScale);

            for (var i = 0; i < active.Count; i++)
            {
                active[i].Body.position = bodies[i].Position - active[i].Sphere.center;
                active[i].Body.linearVelocity = bodies[i].Velocity;
                if (bodies[i].RepayImpulse == 0f) active[i].Motor.ConsumeActiveRepay();
            }

            foreach (var hit in hits)
            {
                var receiver = active[hit.Receiver];
                var attacker = active[hit.Other];
                if (bodies[hit.Other].Dashing) receiver.Motor.StoreDashHit(attacker.Id, hit.Impulse);
                receiver.Motor.Stun(balance.StunSeconds(hit.Impulse, hit.StunMass));
                Hit?.Invoke(new FighterHit(receiver.Id, attacker.Id, hit.Impulse));
            }
        }

        /// <summary>Tests every pair once, in index order (15 pairs for six fighters). Pure.</summary>
        public static void ResolveAll(FighterBody[] bodies, int count, BalanceProfile balance, List<BodyHit> hits,
            float forceScale = 1f, float dashHitScale = 1f)
            => ResolveAll(bodies, count, balance, hits, null, 0, 0f, forceScale, dashHitScale);

        private static void ResolveAll(FighterBody[] bodies, int count, BalanceProfile balance, List<BodyHit> hits,
            List<Entry> entries, int tick, float fixedDeltaTime, float forceScale, float dashHitScale)
        {
            for (var a = 0; a < count; a++)
            for (var b = a + 1; b < count; b++)
            {
                if (entries != null)
                {
                    bodies[a].RepeatDashImpactScale = RepeatScale(entries[a], entries[b].Id, bodies[a].Dashing, tick, fixedDeltaTime);
                    bodies[b].RepeatDashImpactScale = RepeatScale(entries[b], entries[a].Id, bodies[b].Dashing, tick, fixedDeltaTime);
                    bodies[a].PushStackBonus = entries[a].Stack.Bonus(bodies[a].Class, entries[b].Id, tick, fixedDeltaTime);
                    bodies[b].PushStackBonus = entries[b].Stack.Bonus(bodies[b].Class, entries[a].Id, tick, fixedDeltaTime);
                }
                if (!Resolve(ref bodies[a], ref bodies[b], balance, out var impulseA, out var impulseB, forceScale, dashHitScale)) continue;
                if (impulseA >= balance.HitThreshold) hits.Add(new BodyHit(a, b, impulseA, bodies[a].Mass));
                if (impulseB >= balance.HitThreshold) hits.Add(new BodyHit(b, a, impulseB, bodies[b].Mass));
                if (entries != null)
                {
                    if (impulseA >= balance.HitThreshold && bodies[b].Dashing) RecordDashHit(entries[b], entries[a].Id, tick);
                    if (impulseB >= balance.HitThreshold && bodies[a].Dashing) RecordDashHit(entries[a], entries[b].Id, tick);
                    if (impulseA >= balance.HitThreshold && !bodies[b].Dashing)
                        entries[b].Stack.Record(bodies[b].Class, entries[a].Id, tick, fixedDeltaTime);
                    if (impulseB >= balance.HitThreshold && !bodies[a].Dashing)
                        entries[a].Stack.Record(bodies[a].Class, entries[b].Id, tick, fixedDeltaTime);
                }
            }
        }

        private static float RepeatScale(Entry attacker, ulong target, bool dashing, int tick, float fixedDeltaTime)
        {
            var fighter = attacker.Motor.Class;
            return dashing && attacker.LastHitDash != 0 && attacker.LastHitDash + 1 == attacker.Motor.DashSequence
                && attacker.LastDashTarget == target
                && tick - attacker.LastDashHitTick <= Mathf.RoundToInt(fighter.RepeatDashWindowSeconds / fixedDeltaTime)
                ? fighter.RepeatDashImpactScale : 1f;
        }

        private static void RecordDashHit(Entry attacker, ulong target, int tick)
        {
            var sequence = attacker.Motor.DashSequence;
            if (attacker.LastHitDash == sequence) return;
            attacker.LastHitDash = sequence;
            attacker.LastDashTarget = target;
            attacker.LastDashHitTick = tick;
        }

        private static float ImpactImpulse(ref FighterBody attacker, ulong targetId, BalanceProfile balance, float impulse,
            float forceScale, float dashHitScale)
        {
            if (!attacker.Dashing)
                return impulse * (attacker.Class != null ? attacker.Class.PushImpactScale : 1f) * (1f + attacker.PushStackBonus) * forceScale;
            var repeat = Mathf.Max(1f, attacker.RepeatDashImpactScale);
            var quick = impulse * balance.DashBonus * (attacker.Class != null ? attacker.Class.DashImpactScale : 1f) * dashHitScale;
            var repayHit = 0f;
            if (attacker.RepayImpulse > 0f && attacker.Class != null)
            {
                var repay = attacker.RepayImpulse;
                attacker.RepayImpulse = 0f;
                repayHit = targetId == attacker.RepaySource ? repay * attacker.Class.DashRepaySameTargetScale : repay;
                // Repay and the repeat-dash window never multiply: the larger of the two counts (D138).
                return repeat > 1f ? Mathf.Max(repayHit, quick * repeat * forceScale) : repayHit;
            }
            if (attacker.Class != null && attacker.Class.ChargedDashImpactImpulse > 0f)
            {
                var maximum = attacker.Class.ChargedDashImpactImpulse;
                var fullCharge = maximum * Mathf.Min(forceScale, 1f);
                return Mathf.Lerp(Mathf.Min(quick * forceScale, fullCharge), fullCharge, attacker.DashCharge) * repeat;
            }
            return quick * repeat * forceScale;
        }

        /// <summary>What a dashing fighter keeps of the reaction when its hit lands on a fighter that is not dashing (D138).</summary>
        private static float Recoil(in FighterBody dasher, in FighterBody hitter) =>
            dasher.Dashing && !hitter.Dashing && dasher.Class != null
                ? Mathf.Lerp(dasher.Class.DashRecoilScale, dasher.Class.ChargedDashRecoilScale, dasher.DashCharge) : 1f;

        /// <summary>
        /// One pair (v1.6): j = −(1 + e)(v_rel · n) / (1/m_A + 1/m_B), each side receives
        /// j scaled by the other fighter's dash or push profile, then 80% of overlap beyond slop is removed.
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
                var closingImpulse = -(1f + balance.Restitution) * approach;
                var baseImpulse = closingImpulse / inverseSum;
                impulseA = ImpactImpulse(ref b, a.Id, balance, baseImpulse, forceScale, dashHitScale) * Recoil(a, b);
                impulseB = ImpactImpulse(ref a, b.Id, balance, baseImpulse, forceScale, dashHitScale) * Recoil(b, a);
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
