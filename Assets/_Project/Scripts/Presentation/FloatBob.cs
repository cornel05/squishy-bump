using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Decorative floats on water: bob, slow spin and free drifting that bounces off the pool edge, solid floor and
    /// sibling floats. Presentation only: the floats have no colliders and nothing here touches gameplay.
    /// </summary>
    public sealed class FloatBob : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.15f;
        [SerializeField] private float speed = 1.2f;
        [SerializeField] private float spinDegPerSec = 8f;
        [SerializeField] private float phase;
        [SerializeField] private float minDrift = 0.5f;
        [SerializeField] private float maxDrift = 1.4f;
        [Tooltip("How hard the current turns a float, m/s².")]
        [SerializeField] private float wander = 0.3f;

        private float baseLocalY;
        private Renderer water;          // none: bob in place
        private Vector3 centre, velocity; // the float seen from above, flat on the floor plane
        private float radius;
        private bool follower;           // client: the host's path replaces the local drift
        private Vector3 target;          // host pose: x, z, yaw degrees
        private const float FollowRate = 12f;

        /// <summary>Flat centre (x, z) and yaw, the pose the host replicates (D127).</summary>
        public Vector3 Pose => new Vector3(centre.x, centre.z, transform.eulerAngles.y);

        /// <summary>Client: stop drifting locally and glide to the host's pose. Bobbing stays local.</summary>
        public void Follow(Vector3 hostPose)
        {
            follower = true;
            target = hostPose;
        }

        public void Configure(float bobAmplitude, float bobSpeed, float spinDegreesPerSecond, float phaseOffset)
        {
            amplitude = bobAmplitude;
            speed = bobSpeed;
            spinDegPerSec = spinDegreesPerSecond;
            phase = phaseOffset;
        }

        private void Start()
        {
            baseLocalY = transform.localPosition.y;
            var surface = GameObject.Find("Water");
            var parts = GetComponentsInChildren<Renderer>();
            if (surface == null || parts.Length == 0) return;
            water = surface.GetComponent<Renderer>();
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            centre = new Vector3(bounds.center.x, 0f, bounds.center.z);
            radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            velocity = Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * minDrift;
        }

        private void Update()
        {
            // A long frame must not carry a float past an obstacle.
            var dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (follower && water != null) Glide(dt);
            else
            {
                transform.RotateAround(water != null ? centre : transform.position, Vector3.up, spinDegPerSec * dt);
                if (water != null) Drift(dt);
            }
            var local = transform.localPosition;
            local.y = baseLocalY + Mathf.Sin(Time.time * speed + phase) * amplitude;
            transform.localPosition = local;
        }

        private void Glide(float dt)
        {
            var blend = 1f - Mathf.Exp(-FollowRate * dt);
            transform.RotateAround(centre, Vector3.up, Mathf.DeltaAngle(transform.eulerAngles.y, target.z) * blend);
            var next = Vector3.Lerp(centre, new Vector3(target.x, 0f, target.y), blend);
            transform.position += next - centre;
            centre = next;
        }

        private void Drift(float dt)
        {
            var heading = Mathf.PerlinNoise(Time.time * 0.15f, phase) * 4f * Mathf.PI;
            velocity += new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading)) * (wander * dt);
            velocity = velocity.normalized * Mathf.Clamp(velocity.magnitude, minDrift, maxDrift);
            var next = centre + velocity * dt;

            // The arena floor is at y = 0 around the origin and loses rings, so ask physics what is still solid.
            if (UnityEngine.Physics.CheckSphere(next, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var away = next.normalized;
                if (Vector3.Dot(velocity, away) < 0f) velocity = Vector3.Reflect(velocity, away);
                next = centre + away * (maxDrift * dt);
            }

            foreach (var other in transform.parent.GetComponentsInChildren<FloatBob>())
            {
                if (other == this || other.water == null) continue;
                var apart = next - other.centre;
                var overlap = radius + other.radius - apart.magnitude;
                if (overlap <= 0f) continue;
                var normal = apart.normalized;
                var closing = Vector3.Dot(velocity - other.velocity, normal);
                if (closing < 0f)
                {
                    // Equal weights: swap the speed along the line between them.
                    velocity -= normal * closing;
                    other.velocity += normal * closing;
                }
                next += normal * Mathf.Min(overlap, maxDrift * dt);
            }

            var pool = water.bounds;
            if (next.x < pool.min.x + radius) velocity.x = Mathf.Abs(velocity.x);
            if (next.x > pool.max.x - radius) velocity.x = -Mathf.Abs(velocity.x);
            if (next.z < pool.min.z + radius) velocity.z = Mathf.Abs(velocity.z);
            if (next.z > pool.max.z - radius) velocity.z = -Mathf.Abs(velocity.z);
            next.x = Mathf.Clamp(next.x, pool.min.x + radius, pool.max.x - radius);
            next.z = Mathf.Clamp(next.z, pool.min.z + radius, pool.max.z - radius);

            transform.position += next - centre;
            centre = next;
        }
    }
}
