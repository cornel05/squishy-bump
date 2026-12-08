using SquishyBump.Core;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Editor
{
    /// <summary>
    /// SB-94: puts the chosen clips into PresentationProfile, in enum order, and sets their import settings.
    /// Clips come from tools/audio/import_packs.py (CC0 packs) and tools/audio/make_sfx.py (kept placeholders).
    /// </summary>
    public static class AudioSetup
    {
        private const string ProfilePath = "Assets/_Project/Data/Presentation/PresentationProfile.asset";
        private const string Own = "Assets/_Project/Audio/SFX/";
        private const string Third = "Assets/ThirdParty/";
        private const string Duck = Third + "RubberduckSFX/";
        private const string Junkala = Third + "Junkala512/";
        private const string Kenney = Third + "KenneyInterface/";
        private const string Blast = Third + "Music3xBlast/";

        private static string SfxPath(Sfx id) => id switch
        {
            Sfx.Bump => Duck + "bump.wav",
            Sfx.SquishBump => Duck + "squish_bump.wav",
            Sfx.Dash => Own + "sfx_dash.wav",
            Sfx.Jump => Duck + "jump.wav",
            Sfx.Cannon => Duck + "cannon.wav",
            Sfx.IceCrack => Duck + "ice_crack.wav",
            Sfx.RingDrop => Duck + "ring_drop.wav",
            Sfx.ObstacleWhoosh => Own + "sfx_obstacle_whoosh.wav",
            Sfx.PusherHorn => Duck + "pusher_bell.wav",
            Sfx.FallOff => Duck + "fall_off.wav",
            Sfx.Respawn => Duck + "respawn.wav",
            Sfx.Win => Junkala + "win.wav",
            Sfx.Overdrive => Junkala + "overdrive.wav",
            Sfx.Land => Duck + "land.wav",
            Sfx.Step => Duck + "step.wav",
            Sfx.CharacterPick => Duck + "character_pick.wav",
            _ => throw new System.ArgumentOutOfRangeException(nameof(id)),
        };

        private static string MusicPath(Music track) => Blast + track switch
        {
            Music.Menu => "menu_lobby.ogg",
            Music.MatchEarly => "match_l1_l2.ogg",
            Music.MatchLate => "match_l3_l5.ogg",
            Music.Winner => "winner.ogg",
            _ => throw new System.ArgumentOutOfRangeException(nameof(track)),
        };

        [MenuItem("Squishy Bump/Assign Audio Clips")]
        public static void Configure()
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<PresentationProfile>(ProfilePath));
            Assign<Sfx>(so.FindProperty("sfx"), SfxPath);
            Assign<UiCue>(so.FindProperty("ui"), cue => Kenney + cue.ToString().ToLowerInvariant() + ".wav");
            Assign<Music>(so.FindProperty("music"), MusicPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach (Music track in System.Enum.GetValues(typeof(Music))) Stream(MusicPath(track));
            AssetDatabase.SaveAssets();
        }

        private static void Assign<T>(SerializedProperty list, System.Func<T, string> path) where T : System.Enum
        {
            var values = System.Enum.GetValues(typeof(T));
            list.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                var file = path((T)values.GetValue(i));
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(file);
                if (clip == null) Debug.LogError($"[AudioSetup] missing {file}");
                list.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }
        }

        // Music streams from disk; short effects keep the default (decompressed on load).
        private static void Stream(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.Streaming) return;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
