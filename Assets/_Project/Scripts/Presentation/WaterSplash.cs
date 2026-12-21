using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Ring-out into water, on every peer. The fighter is hidden while still in the air, so a visual-only copy of its
    /// body keeps falling to the surface of the scene's "Water" and splashes there. No gameplay effect.
    /// </summary>
    public sealed class WaterSplash : MonoBehaviour
    {
        private const int Droplets = 18;
        private const float DropletSize = 0.35f;
        private const float DropletSeconds = 0.7f;
        private const float DropletOutSpeed = 3.5f;
        private const float DropletUpSpeed = 6f;

        private Transform water;
        private bool dry;
        private float killPlaneY;
        private AudioDirector audioDirector;
        private Vector3 velocity;
        private float gravity;
        private readonly Transform[] drops = new Transform[Droplets];
        private readonly Vector3[] dropVelocities = new Vector3[Droplets];
        private float splashAge = -1f;

        /// <summary>Drops a copy of the body. True when water will sound the splash later; dry levels fall to the kill plane.</summary>
        public static bool Spawn(Transform body, Vector3 velocity, float gravity, AudioDirector audio,
            float killPlaneY, out GameObject fall)
        {
            fall = null;
            var surface = GameObject.Find("Water");
            if (body == null) return false;
            var copy = Instantiate(body.gameObject, body.position, body.rotation);
            copy.transform.localScale = body.lossyScale;
            copy.SetActive(true);
            var splash = new GameObject("Water splash").AddComponent<WaterSplash>();
            fall = splash.gameObject;
            splash.transform.position = body.position;
            copy.transform.SetParent(splash.transform, true);
            splash.dry = surface == null;
            if (!splash.dry) splash.water = surface.transform;
            splash.killPlaneY = killPlaneY;
            splash.velocity = velocity;
            splash.gravity = gravity;
            splash.audioDirector = audio;
            return !splash.dry;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (splashAge < 0f)
            {
                velocity += Vector3.down * (gravity * dt);
                transform.position += velocity * dt;
                // The water level is read every frame: it rises on L1.
                if (dry)
                {
                    if (transform.position.y <= killPlaneY) Destroy(gameObject);
                }
                else if (water == null) Destroy(gameObject);
                else if (transform.position.y <= water.position.y) Splash();
                return;
            }
            splashAge += dt;
            var left = 1f - splashAge / DropletSeconds;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            for (var i = 0; i < Droplets; i++)
            {
                dropVelocities[i] += Vector3.down * (gravity * dt);
                drops[i].position += dropVelocities[i] * dt;
                drops[i].localScale = Vector3.one * (DropletSize * left);
            }
        }

        private void Splash()
        {
            splashAge = 0f;
            var at = new Vector3(transform.position.x, water.position.y, transform.position.z);
            foreach (Transform child in transform) Destroy(child.gameObject);
            var material = water.GetComponent<Renderer>().sharedMaterial;
            var foam = new MaterialPropertyBlock();
            foam.SetColor("_BaseColor", new Color(0.85f, 0.97f, 1f));
            for (var i = 0; i < Droplets; i++)
            {
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(drop.GetComponent<Collider>());
                drop.transform.SetParent(transform, false);
                drop.transform.position = at;
                drop.transform.localScale = Vector3.one * DropletSize;
                var renderer = drop.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.SetPropertyBlock(foam);
                drops[i] = drop.transform;
                var around = Quaternion.Euler(0f, i * 360f / Droplets, 0f) * Vector3.forward;
                // Alternate two rings so the crown has depth.
                var spread = i % 2 == 0 ? 1f : 0.5f;
                dropVelocities[i] = around * (DropletOutSpeed * spread) + Vector3.up * (DropletUpSpeed * (1.5f - spread * 0.5f));
            }
            if (audioDirector != null) audioDirector.Play(Sfx.FallOff, at);
        }
    }
}
