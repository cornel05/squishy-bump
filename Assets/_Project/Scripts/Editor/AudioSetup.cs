using System;
using SquishyBump.Core;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;

namespace SquishyBump.Editor
{
    /// <summary>Imports the approved mix and assigns clips to the presentation profile by enum.</summary>
    public static class AudioSetup
    {
        private const string ProfilePath = "Assets/_Project/Data/Presentation/PresentationProfile.asset";
        private const string MixPath = "Assets/_Project/Audio/FinalMix/";

        [MenuItem("Squishy Bump/Assign Audio Clips")]
        public static void Configure()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PresentationProfile>(ProfilePath);
            if (profile == null) throw new InvalidOperationException($"Missing audio profile at {ProfilePath}");

            var effects = Load<Sfx>("sfx", ".wav");
            var cues = Load<UiCue>("ui", ".wav");
            var music = Load<Music>("music", ".ogg", AudioClipLoadType.Streaming);
            var ambience = Load<Ambience>("amb", ".ogg", AudioClipLoadType.CompressedInMemory);
            var serialized = new SerializedObject(profile);
            Assign(serialized.FindProperty("sfx"), effects);
            Assign(serialized.FindProperty("ui"), cues);
            Assign(serialized.FindProperty("music"), music);
            Assign(serialized.FindProperty("ambience"), ambience);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static AudioClip[] Load<T>(string group, string extension, AudioClipLoadType? loadType = null)
            where T : Enum
        {
            var values = Enum.GetValues(typeof(T));
            var clips = new AudioClip[values.Length];
            foreach (T value in values)
            {
                var path = $"{MixPath}{group}_{value.ToString().ToLowerInvariant()}{extension}";
                if (loadType.HasValue && AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    var settings = importer.defaultSampleSettings;
                    if (settings.loadType != loadType.Value)
                    {
                        settings.loadType = loadType.Value;
                        importer.defaultSampleSettings = settings;
                        importer.SaveAndReimport();
                    }
                }
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) throw new InvalidOperationException($"Missing audio clip at {path}");
                clips[Convert.ToInt32(value)] = clip;
            }
            return clips;
        }

        private static void Assign(SerializedProperty list, AudioClip[] clips)
        {
            list.arraySize = clips.Length;
            for (var i = 0; i < clips.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }
    }
}
