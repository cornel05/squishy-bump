using System.Collections.Generic;
using SquishyBump.Core;
using SquishyBump.Physics;
using UnityEngine;

namespace SquishyBump.App
{
    /// <summary>Gives hazards host-side access to fighters through Core's <see cref="IFighterPhysics"/> (ADR-0003).</summary>
    public sealed class FighterPhysicsAdapter : IFighterPhysics
    {
        private readonly CollisionResolver resolver;
        private readonly Dictionary<Collider, ulong> byCollider = new();
        private readonly Dictionary<ulong, Rigidbody> bodies = new();
        private readonly Dictionary<ulong, PlayerMotor> motors = new();

        public FighterPhysicsAdapter(CollisionResolver resolver) => this.resolver = resolver;

        public void Add(ulong id, PlayerMotor motor)
        {
            byCollider[motor.GetComponent<SphereCollider>()] = id;
            bodies[id] = motor.GetComponent<Rigidbody>();
            motors[id] = motor;
        }

        public void Remove(ulong id)
        {
            if (!bodies.Remove(id, out var body)) return;
            byCollider.Remove(body.GetComponent<SphereCollider>());
            motors.Remove(id);
        }

        public IReadOnlyCollection<ulong> FighterIds => bodies.Keys;

        public Vector3 GetPosition(ulong fighterId) => bodies.TryGetValue(fighterId, out var b) ? b.position : Vector3.zero;

        public bool TryGetFighter(Collider collider, out ulong fighterId) => byCollider.TryGetValue(collider, out fighterId);

        public void AddImpulse(ulong fighterId, Vector3 impulse)
        {
            if (bodies.TryGetValue(fighterId, out var body) && !motors[fighterId].Invulnerable)
                body.linearVelocity += impulse / body.mass;
        }

        public void CancelCharge(ulong fighterId)
        {
            if (motors.TryGetValue(fighterId, out var motor) && !motor.Invulnerable)
                motor.CancelCharge();
        }

        public void MarkInBurningPatch(ulong fighterId)
        {
            if (motors.TryGetValue(fighterId, out var motor) && !motor.Invulnerable)
                motor.MarkInBurningPatch();
        }

        public void ApplyHotFootHop(ulong fighterId, Vector3 horizontalNudge, float verticalSpeed)
        {
            if (bodies.TryGetValue(fighterId, out var body) && !motors[fighterId].Invulnerable)
            {
                var v = body.linearVelocity;
                v.y = verticalSpeed;
                v.x += horizontalNudge.x;
                v.z += horizontalNudge.z;
                body.linearVelocity = v;
            }
        }
    }
}
