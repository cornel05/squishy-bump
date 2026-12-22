using System.Collections.Generic;
using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>
    /// Visual effects of one peer (issue SB-97): soft dust on landing, a smoke trail on dash, rally smoke
    /// while a dash charges (D142), bubbles on respawn,
    /// confetti on a win, and comic streaks + BOP!/POW! on bumps. Presentation only: App calls it from events every
    /// peer already gets, it never touches game state. Particles come from a few shared, capped systems; the comic
    /// pops are a small fixed pool, so six fighters brawling cannot pile up objects.
    /// </summary>
    public sealed class EffectsDirector : MonoBehaviour
    {
        // Tuning, in one place.
        private const int DustPuffs = 9;
        private const float DashSeconds = 0.3f, DashPuffEvery = 0.035f;
        private const int Bubbles = 14;
        private const int ConfettiWaves = 3, ConfettiPerWave = 40;
        private const float ConfettiWaveGap = 0.7f, ConfettiHeight = 9f, ConfettiHalfWidth = 7f, ConfettiSeconds = 4f;
        private const int PopPool = 6, StreaksLight = 5, StreaksStrong = 12, MaxStreaks = StreaksStrong;
        private const float PopLightGap = 0.12f, PopStrongGap = 0.08f;
        private const float StreakSeconds = 0.25f, RingSeconds = 0.3f;
        private const float TextLightSeconds = 0.55f, TextStrongSeconds = 0.7f;
        private const float FlashSeconds = 0.08f, FlashAlpha = 0.45f, FlashMinGap = 0.5f; // GDD 11: flash <= 2 Hz

        private static readonly Color[] Pastels =
        {
            new Color(1f, 0.62f, 0.8f), new Color(0.6f, 0.9f, 0.88f), new Color(1f, 0.88f, 0.5f),
            new Color(0.78f, 0.68f, 1f), new Color(0.75f, 0.95f, 0.65f),
        };

        private sealed class Pop
        {
            public GameObject Root;
            public SpriteRenderer[] Streaks;
            public Vector2[] Dirs;
            public SpriteRenderer Ring;
            public TextMesh Text, Shadow;
            public float Age = float.PositiveInfinity, Life, Tilt;
            public bool Strong;
            public int StreakCount;
        }

        private sealed class Trail { public RollVisual Visual; public Vector3 Last; public float Until, NextPuff; }

        private sealed class Charger { public RollVisual Visual; public float NextPuff; }

        private ParticleSystem dust, smoke, chargeSmoke, bubbles, confetti;
        private Sprite streakSprite, ringSprite, softSprite;
        private Material spriteMaterial;
        private Font font;
        private Texture2D white;
        private readonly Pop[] pops = new Pop[PopPool];
        private readonly List<Trail> trails = new List<Trail>();
        private readonly List<Charger> chargers = new List<Charger>();
        private PresentationProfile tuning;
        private int nextPop, confettiLeft;
        private float confettiAt;
        private Vector3 confettiCenter;
        private float lastLightAt = float.NegativeInfinity, lastStrongAt = float.NegativeInfinity;
        private float lastFlashAt = float.NegativeInfinity, flashStart = float.NegativeInfinity;
        private float strongImpulse = 1f;

        /// <summary>Off with the Screen shake setting: the white flash is the one effect that can bother.</summary>
        public bool FlashEnabled { get; set; } = true;

        public void Configure(PresentationProfile profile)
        {
            tuning = profile;
            strongImpulse = profile.StrongHitImpulse;
        }

        private void Awake()
        {
            var shader = Shader.Find("Sprites/Default");
            spriteMaterial = new Material(shader) { name = "Effects sprite" };
            softSprite = MakeSprite(32, 32, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Radial(x, y)), 1.6f));
            ringSprite = MakeSprite(64, 64, (x, y) =>
            {
                var d = Radial(x, y);
                return Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.14f) + (d < 0.82f ? 0.08f : 0f);
            });
            // Long thin streak, pointed at both ends, 4:1.
            streakSprite = MakeSprite(64, 16, (x, y) =>
                Mathf.Clamp01(1f - Mathf.Abs(y * 2f - 1f)) * Mathf.Clamp01(1.4f - Mathf.Abs(x * 2f - 1f) * 1.4f), 64f);
            var square = MakeSprite(8, 8, (x, y) => 1f);
            dust = MakeSystem("Dust", softSprite, 120, 0f, true, 0.7f, 1.6f);
            smoke = MakeSystem("Dash smoke", softSprite, 60, 0f, true, 0.6f, 1.5f);
            // A soft toy puff with a slightly darker rim, so it also shows on snow and pale floors.
            var puff = MakeSprite(48, 48, (x, y) => Mathf.Clamp01((1f - Radial(x, y)) / 0.5f), shade: (x, y) =>
                Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(0.3f, 0.9f, Radial(x, y))));
            chargeSmoke = MakeSystem("Charge smoke", puff, 200, 0f, true, 0.8f, 1.4f);
            // Left on automatic, a system seen again after a pause catches up at once and swallows the first puffs.
            var chargeMain = chargeSmoke.main;
            chargeMain.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            bubbles = MakeSystem("Bubbles", ringSprite, 60, -0.02f, false, 1f, 1f);
            confetti = MakeSystem("Confetti", square, 160, 0.25f, false, 1f, 1f);
            font = Resources.Load<Font>("Fonts/Sleeping");
            white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
            for (var i = 0; i < pops.Length; i++) pops[i] = BuildPop();
        }

        private void OnDestroy()
        {
            Destroy(spriteMaterial);
            Destroy(white);
        }

        private static float Radial(float x, float y) => Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f)) * 2f;

        private static Sprite MakeSprite(int w, int h, System.Func<float, float, float> alpha, float pixelsPerUnit = 0f,
            System.Func<float, float, float> shade = null)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h, light = shade?.Invoke(u, v) ?? 1f;
                    pixels[y * w + x] = new Color(light, light, light, alpha(u, v));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), pixelsPerUnit > 0f ? pixelsPerUnit : w);
        }

        private ParticleSystem MakeSystem(string name, Sprite sprite, int max, float gravity, bool grow, float fadeFrom, float endScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, fadeFrom - 0.5f > 0f ? fadeFrom - 0.5f : 0.3f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            if (grow)
            {
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, endScale)));
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var material = new Material(spriteMaterial) { mainTexture = sprite.texture };
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private Pop BuildPop()
        {
            var pop = new Pop { Root = new GameObject("Pop"), Streaks = new SpriteRenderer[MaxStreaks], Dirs = new Vector2[MaxStreaks] };
            pop.Root.transform.SetParent(transform, false);
            for (var i = 0; i < MaxStreaks; i++) pop.Streaks[i] = NewSprite(pop.Root, streakSprite);
            pop.Ring = NewSprite(pop.Root, ringSprite);
            pop.Shadow = NewText(pop.Root, new Color(0.25f, 0.05f, 0.5f), 0);
            pop.Text = NewText(pop.Root, Color.white, 1);
            pop.Root.SetActive(false);
            return pop;
        }

        private SpriteRenderer NewSprite(GameObject parent, Sprite sprite)
        {
            var go = new GameObject("part");
            go.transform.SetParent(parent.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = spriteMaterial;
            r.sortingOrder = 10;
            return r;
        }

        private TextMesh NewText(GameObject parent, Color color, int order)
        {
            var go = new GameObject("text");
            go.transform.SetParent(parent.transform, false);
            var t = go.AddComponent<TextMesh>();
            t.font = font;
            t.fontSize = 64;
            t.characterSize = 0.05f;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = color;
            var r = go.GetComponent<MeshRenderer>();
            if (font != null) r.sharedMaterial = font.material;
            r.sortingOrder = 11 + order;
            return t;
        }

        // ---- events -------------------------------------------------------------------------------------------

        /// <summary>Landing dust, charge and dash smoke of one fighter, host or client view.</summary>
        public void Listen(RollVisual visual)
        {
            if (visual == null) return;
            chargers.Add(new Charger { Visual = visual });
            visual.Landed += v => { if (this != null && v != null) Land(Foot(v)); };
            visual.DashStarted += v =>
            {
                if (this == null || v == null) return;
                trails.Add(new Trail { Visual = v, Last = v.transform.position, Until = Time.time + DashSeconds });
            };
        }

        private static Vector3 Foot(RollVisual v)
        {
            var sphere = v.GetComponentInParent<SphereCollider>();
            var radius = sphere != null ? sphere.radius * sphere.transform.lossyScale.x : 0.4f;
            return v.transform.position + Vector3.down * radius;
        }

        public void Land(Vector3 foot)
        {
            for (var i = 0; i < DustPuffs; i++)
            {
                var a = (i + Random.value * 0.5f) * Mathf.PI * 2f / DustPuffs;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Emit(dust, foot + dir * 0.25f + Vector3.up * 0.08f, dir * Random.Range(1.4f, 2.4f) + Vector3.up * 0.25f,
                    Random.Range(0.5f, 0.8f), Random.Range(0.45f, 0.75f), new Color(1f, 1f, 1f, 0.75f));
            }
        }

        public void Respawn(Vector3 at)
        {
            for (var i = 0; i < Bubbles; i++)
            {
                var offset = Random.insideUnitCircle * 0.6f;
                Emit(bubbles, at + new Vector3(offset.x, Random.Range(-0.3f, 0.2f), offset.y),
                    new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(1.6f, 2.8f), Random.Range(-0.25f, 0.25f)),
                    Random.Range(0.8f, 1.3f), Random.Range(0.2f, 0.4f), new Color(0.8f, 0.97f, 1f, 0.9f));
            }
        }

        public void Win(Vector3 center)
        {
            confettiCenter = center;
            confettiLeft = ConfettiWaves;
            confettiAt = Time.time;
        }

        /// <summary>
        /// A bump at <paramref name="point"/>. Light below the strong-hit impulse (BOP!), strong above (POW!, ring, flash).
        /// <paramref name="involvesLocal"/>: the local fighter is one of the two, which is what earns the flash.
        /// </summary>
        public void Hit(float impulse, Vector3 point, bool involvesLocal)
        {
            var strong = impulse >= strongImpulse;
            var now = Time.time;
            if (now - (strong ? lastStrongAt : lastLightAt) < (strong ? PopStrongGap : PopLightGap)) return;
            if (strong) lastStrongAt = now; else lastLightAt = now;
            StartPop(point, strong);
            if (strong && involvesLocal && FlashEnabled && now - lastFlashAt >= FlashMinGap)
            {
                lastFlashAt = flashStart = now;
            }
        }

        // ---- particles ----------------------------------------------------------------------------------------

        private static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, float life, float size, Color color,
            float rotation = 0f, float spin = 0f)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position, velocity = velocity, startLifetime = life, startSize = size,
                startColor = color, rotation = rotation, angularVelocity = spin,
            };
            ps.Emit(p, 1);
        }

        private void Update()
        {
            var now = Time.time;
            for (var i = trails.Count - 1; i >= 0; i--)
            {
                var trail = trails[i];
                if (trail.Visual == null || now > trail.Until) { trails.RemoveAt(i); continue; }
                if (now < trail.NextPuff) continue;
                trail.NextPuff = now + DashPuffEvery;
                var at = trail.Visual.transform.position;
                var back = trail.Last - at;
                back.y = 0f;
                trail.Last = at;
                if (back.sqrMagnitude < 1e-6f) back = -trail.Visual.transform.forward;
                back.Normalize();
                Emit(smoke, at + back * 0.3f + Random.insideUnitSphere * 0.1f, back * 0.6f + Vector3.up * 0.2f,
                    Random.Range(0.35f, 0.55f), Random.Range(0.3f, 0.5f), new Color(1f, 1f, 1f, 0.65f));
            }
            SmokeChargers(now);
            if (confettiLeft > 0 && now >= confettiAt)
            {
                confettiLeft--;
                confettiAt = now + ConfettiWaveGap;
                for (var i = 0; i < ConfettiPerWave; i++)
                {
                    var at = confettiCenter + new Vector3(Random.Range(-ConfettiHalfWidth, ConfettiHalfWidth), ConfettiHeight + Random.value * 2f,
                        Random.Range(-ConfettiHalfWidth, ConfettiHalfWidth));
                    Emit(confetti, at, new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-3f, -1.5f), Random.Range(-0.8f, 0.8f)),
                        ConfettiSeconds, Random.Range(0.18f, 0.3f), Pastels[Random.Range(0, Pastels.Length)],
                        Random.value * 360f, Random.Range(-240f, 240f));
                }
            }
            AnimatePops(now);
        }

        // Two puffs at a time, as from the rear wheels of a car spinning on the spot.
        private void SmokeChargers(float now)
        {
            for (var i = chargers.Count - 1; i >= 0; i--)
            {
                var charger = chargers[i];
                var visual = charger.Visual;
                if (visual == null) { chargers.RemoveAt(i); continue; }
                if (visual.Charge < 0f || now < charger.NextPuff) continue;
                charger.NextPuff = now + Mathf.Lerp(tuning.ChargePuffSeconds.x, tuning.ChargePuffSeconds.y, visual.Charge);
                var radius = visual.Radius;
                var size = radius * Mathf.Lerp(tuning.ChargePuffSize.x, tuning.ChargePuffSize.y, visual.Charge);
                var speed = radius * Mathf.Lerp(tuning.ChargePuffSpeed.x, tuning.ChargePuffSpeed.y, visual.Charge);
                var back = -visual.Aim;
                var side = Vector3.Cross(Vector3.up, back);
                // Half a puff above the floor, so none is cut by it.
                var rear = visual.transform.position + back * (radius * 0.8f) + Vector3.down * (radius - size * 0.5f);
                for (var wheel = -1; wheel <= 1; wheel += 2)
                    Emit(chargeSmoke, rear + side * (wheel * Random.Range(0.2f, 0.7f) * radius),
                        (back * Random.Range(0.4f, 1f) + side * (wheel * Random.Range(-0.1f, 0.5f)) + Vector3.up * Random.Range(0.1f, 0.5f)) * speed,
                        tuning.ChargePuffLife * Random.Range(0.8f, 1.2f), size * Random.Range(0.6f, 1.3f), tuning.ChargePuffColor);
            }
        }

        // ---- comic pops ---------------------------------------------------------------------------------------

        private void StartPop(Vector3 point, bool strong)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var pop = pops[nextPop];
            nextPop = (nextPop + 1) % pops.Length;
            // The point sits inside the two bodies: pull it toward the camera so nothing hides it.
            pop.Root.transform.position = point + (cam.transform.position - point).normalized * 0.9f;
            pop.Age = 0f;
            pop.Strong = strong;
            pop.Life = strong ? TextStrongSeconds : TextLightSeconds;
            pop.Tilt = Random.Range(-12f, 12f);
            pop.StreakCount = strong ? StreaksStrong : StreaksLight;
            var offset = Random.value * Mathf.PI * 2f;
            for (var i = 0; i < MaxStreaks; i++)
            {
                var a = offset + i * Mathf.PI * 2f / pop.StreakCount + Random.Range(-0.1f, 0.1f);
                pop.Dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                pop.Streaks[i].enabled = i < pop.StreakCount;
            }
            pop.Ring.enabled = strong;
            var label = strong ? "POW!" : "BOP!";
            pop.Text.text = pop.Shadow.text = label;
            pop.Text.color = strong ? new Color(1f, 0.85f, 0.25f) : Color.white;
            pop.Root.SetActive(true);
        }

        private void AnimatePops(float now)
        {
            var cam = Camera.main;
            foreach (var pop in pops)
            {
                if (float.IsPositiveInfinity(pop.Age)) continue;
                pop.Age += Time.deltaTime;
                if (pop.Age >= pop.Life || cam == null)
                {
                    pop.Age = float.PositiveInfinity;
                    pop.Root.SetActive(false);
                    continue;
                }
                var face = cam.transform.rotation;
                pop.Root.transform.rotation = face;
                var scale = pop.Strong ? 1.5f : 1f;
                var ts = Mathf.Clamp01(pop.Age / StreakSeconds);
                for (var i = 0; i < pop.StreakCount; i++)
                {
                    var s = pop.Streaks[i];
                    var dir = pop.Dirs[i];
                    var distance = (0.35f + 1.1f * (1f - (1f - ts) * (1f - ts))) * scale;
                    s.transform.localPosition = new Vector3(dir.x, dir.y, 0f) * distance;
                    s.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    s.transform.localScale = Vector3.one * ((0.6f + 0.5f * (1f - ts)) * scale);
                    s.color = new Color(1f, 1f, 1f, ts >= 1f ? 0f : 1f - ts * ts);
                }
                if (pop.Strong)
                {
                    var tr = Mathf.Clamp01(pop.Age / RingSeconds);
                    pop.Ring.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 3f, 1f - (1f - tr) * (1f - tr));
                    pop.Ring.color = new Color(1f, 0.95f, 0.7f, 1f - tr);
                }
                var tt = pop.Age / pop.Life;
                var pop01 = Mathf.Clamp01(tt * 6f);
                var size = (pop.Strong ? 1.5f : 0.9f) * (pop01 < 1f ? Mathf.Sin(pop01 * Mathf.PI * 0.5f) * 1.25f : 1.25f - 0.25f * Mathf.Clamp01((tt - 0.17f) * 6f));
                var fade = 1f - Mathf.Clamp01((tt - 0.6f) / 0.4f);
                var textAt = new Vector3(0f, (pop.Strong ? 1.3f : 0.95f) + tt * 0.5f, 0f);
                for (var k = 0; k < 2; k++)
                {
                    var t = k == 0 ? pop.Text : pop.Shadow;
                    var tf = t.transform;
                    tf.localPosition = textAt + (t == pop.Shadow ? new Vector3(0.04f, -0.04f, 0.01f) : Vector3.zero);
                    tf.localRotation = Quaternion.Euler(0f, 0f, pop.Tilt);
                    tf.localScale = Vector3.one * size;
                    var c = t.color;
                    c.a = fade;
                    t.color = c;
                }
            }
        }

        private void OnGUI()
        {
            var t = (Time.time - flashStart) / FlashSeconds;
            if (t < 0f || t >= 1f || white == null) return;
            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, FlashAlpha * (1f - t));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), white);
            GUI.color = previous;
        }
    }
}
