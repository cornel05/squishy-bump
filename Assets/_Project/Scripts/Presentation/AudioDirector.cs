using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Presentation
{
    /// <summary>Gameplay effects, in the order of <see cref="PresentationProfile"/>'s list.</summary>
    public enum Sfx
    {
        Bump, SquishBump, Dash, Jump, Cannon, IceCrack, RingDrop, ObstacleWhoosh, PusherHorn, FallOff, Respawn, Win,
        Overdrive, Land, Step, CharacterPick,
        CannonCharge, RingWarning, Gust, FireFlight,
    }

    /// <summary>Background tracks, in the order of <see cref="PresentationProfile"/>'s list.</summary>
    public enum Music { Menu, Level1, Level2, Level3, Level4, Level5, Winner }

    public enum Ambience { Lobby, Turntable, Water, Snow, FirePatch, IceSlide }

    /// <summary>
    /// Plays effects, interface cues and music on this peer (GDD 12.7). Presentation only: App calls it from events,
    /// it never touches game state. A small pool of 3D-ish sources so overlapping sounds do not cut each other,
    /// limited per clip so a pile-up stays soft.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private const int Voices = 12;
        private const int VoicesPerClip = 3;
        private const float RepeatSeconds = 0.05f;
        // Mostly 2D so the toy sounds stay readable from the follow camera, with a little positional cue.
        private const float SpatialBlend = 0.4f;
        private const float FadeSeconds = 0.4f;

        [SerializeField] private PresentationProfile profile;
        private AudioSource[] voices;
        private int next;
        private readonly float[] lastSfxAt = new float[System.Enum.GetValues(typeof(Sfx)).Length];
        private readonly float[] lastCueAt = new float[System.Enum.GetValues(typeof(UiCue)).Length];
        private AudioSource uiMain, uiSoft, music;
        private AudioSource[] loops;
        private float[] loopGains;
        private Music? wanted;
        private bool ducked;
        private float duckUntil, fade, duck = 1f;
        private float musicVolume = 1f, sfxVolume = 1f;

        public Sfx? LastPlayed { get; private set; }
        public float LastPitch { get; private set; }
        public UiCue? LastCue { get; private set; }
        public Music? CurrentMusic => wanted;

        public void Configure(PresentationProfile presentationProfile) => profile = presentationProfile;

        private void Awake()
        {
            voices = new AudioSource[Voices];
            for (var i = 0; i < Voices; i++)
            {
                voices[i] = NewSource($"Voice {i}");
                voices[i].spatialBlend = SpatialBlend;
            }
            uiMain = NewSource("UI");
            uiSoft = NewSource("UI soft");
            music = NewSource("Music");
            music.loop = true;
            music.priority = 0; // never stolen by effects
            loops = new AudioSource[System.Enum.GetValues(typeof(Ambience)).Length];
            loopGains = new float[loops.Length];
            for (var i = 0; i < loops.Length; i++)
            {
                loops[i] = NewSource(((Ambience)i).ToString());
                loops[i].loop = true;
            }
            for (var i = 0; i < lastSfxAt.Length; i++) lastSfxAt[i] = float.NegativeInfinity;
            for (var i = 0; i < lastCueAt.Length; i++) lastCueAt[i] = float.NegativeInfinity;
        }

        private AudioSource NewSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        /// <summary>Music and effects sliders; Master is the listener volume.</summary>
        public void SetVolumes(float musicLevel, float effectsLevel)
        {
            musicVolume = Mathf.Clamp01(musicLevel);
            sfxVolume = Mathf.Clamp01(effectsLevel);
            for (var i = 0; i < loops.Length; i++) loops[i].volume = loopGains[i] * sfxVolume;
        }

        /// <summary>Starts or stops an ambience layer on this peer without restarting a running loop.</summary>
        public void SetAmbience(Ambience id, bool active, float gain, Vector3? position = null)
        {
            var index = (int)id;
            var source = loops[index];
            if (!active)
            {
                if (source.isPlaying) source.Stop();
                return;
            }

            loopGains[index] = Mathf.Clamp01(gain);
            source.volume = loopGains[index] * sfxVolume;
            source.spatialBlend = position.HasValue ? SpatialBlend : 0f;
            if (position.HasValue) source.transform.position = position.Value;
            var clip = profile != null ? profile.Clip(id) : null;
            if (source.clip != clip) source.clip = clip;
            if (clip != null && !source.isPlaying) source.Play();
        }

        public void Play(Sfx id, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            LastPlayed = id;
            LastPitch = pitch;
            var clip = profile != null ? profile.Clip(id) : null;
            if (clip == null) return;
            if (id == Sfx.Win) duckUntil = Time.unscaledTime + clip.length;
            if (Time.unscaledTime - lastSfxAt[(int)id] < RepeatSeconds) return;
            var playing = 0;
            foreach (var v in voices)
                if (v.isPlaying && v.clip == clip) playing++;
            if (playing >= VoicesPerClip) return;
            lastSfxAt[(int)id] = Time.unscaledTime;
            var voice = voices[next];
            next = (next + 1) % voices.Length;
            voice.transform.position = position;
            voice.pitch = pitch;
            voice.volume = Mathf.Clamp01(volume) * sfxVolume;
            voice.clip = clip;
            voice.Play();
        }

        /// <summary>One source per kind of cue, restarted: mashing a button never stacks.</summary>
        public void PlayUi(UiCue cue) => PlayUi(cue, 1f);

        /// <summary>Plays a UI cue scaled by <paramref name="gain"/> relative to the effects level.</summary>
        public void PlayUi(UiCue cue, float gain)
        {
            if (Time.unscaledTime - lastCueAt[(int)cue] < RepeatSeconds) return;
            lastCueAt[(int)cue] = Time.unscaledTime;
            LastCue = cue;
            var clip = profile != null ? profile.Clip(cue) : null;
            if (clip == null) return;
            var source = cue == UiCue.Hover || cue == UiCue.Scroll ? uiSoft : uiMain;
            source.clip = clip;
            source.volume = Mathf.Clamp01(sfxVolume * gain);
            source.Play();
        }

        /// <summary>Fades the current track out, then the new one in; the same track keeps playing.</summary>
        public void PlayMusic(Music track)
        {
            wanted = track;
            ducked = false;
        }

        /// <summary>Keeps the track but lowers it (round results).</summary>
        public void DuckMusic() => ducked = true;

        /// <summary>A new screen: effects of the old one stop, music carries on.</summary>
        public void StopEffects()
        {
            foreach (var v in voices) v.Stop();
            foreach (var source in loops) source.Stop();
            ducked = false;
            duckUntil = 0f;
        }

        private void Update()
        {
            if (profile == null || wanted == null) return;
            var clip = profile.Clip(wanted.Value);
            var step = Time.unscaledDeltaTime / FadeSeconds;
            if (music.clip != clip)
            {
                fade = music.clip == null ? 0f : Mathf.MoveTowards(fade, 0f, step);
                if (fade <= 0f)
                {
                    music.Stop();
                    music.clip = clip;
                    if (clip != null) music.Play();
                }
            }
            else fade = Mathf.MoveTowards(fade, 1f, step);
            duck = Mathf.MoveTowards(duck, ducked || Time.unscaledTime < duckUntil ? profile.MusicDuck : 1f, step);
            music.volume = profile.MusicLevel * musicVolume * fade * duck;
        }

        /// <summary>Bump (GDD 3.4, 12.7): soft bump below the strong-hit impulse, else a squish whose pitch rises with it.</summary>
        public void PlayHit(float impulse, Vector3 position)
        {
            if (impulse < profile.StrongHitImpulse)
                Play(Sfx.Bump, position, impulse / profile.StrongHitImpulse);
            else
                Play(Sfx.SquishBump, position, 1f, SquishPitch(impulse, profile));
        }

        public static float SquishPitch(float impulse, PresentationProfile p) =>
            Mathf.Lerp(p.SquishPitch.x, p.SquishPitch.y,
                Mathf.InverseLerp(p.StrongHitImpulse, p.SquishTopImpulse, impulse));

        /// <summary>Jump, landing and dash of one fighter, host or client view.</summary>
        public void Listen(RollVisual visual)
        {
            if (visual == null) return;
            visual.TookOff += v => { if (this != null) Play(Sfx.Jump, v.transform.position); };
            visual.Landed += v => { if (this != null) Play(Sfx.Land, v.transform.position); };
            visual.DashStarted += v => { if (this != null) Play(Sfx.Dash, v.transform.position); };
        }
    }
}
