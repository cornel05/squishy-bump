using System;
using SquishyBump.App;
using SquishyBump.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SessionState = UnityEditor.SessionState;

namespace SquishyBump.Editor
{
    /// <summary>Editor Play Mode entry points to inject directly into L1–L5 via LevelLauncher.</summary>
    public static class LevelPlayCommands
    {
        [MenuItem("Squishy Bump/Play Level/L1 (Training Ring)")]
        private static void MenuL1() => PlayLevel(1);

        [MenuItem("Squishy Bump/Play Level/L2 (Moving Ground)")]
        private static void MenuL2() => PlayLevel(2);

        [MenuItem("Squishy Bump/Play Level/L3 (Cannon Court)")]
        private static void MenuL3() => PlayLevel(3);

        [MenuItem("Squishy Bump/Play Level/L4 (Frost Ring)")]
        private static void MenuL4() => PlayLevel(4);

        [MenuItem("Squishy Bump/Play Level/L5 (Chaos Core)")]
        private static void MenuL5() => PlayLevel(5);

        public static string PlayL1() => PlayLevel(1);
        public static string PlayL2() => PlayLevel(2);
        public static string PlayL3() => PlayLevel(3);
        public static string PlayL4() => PlayLevel(4);
        public static string PlayL5() => PlayLevel(5);

        public static string PlayLevel(int level)
        {
            if (level < 1 || level > 5)
                throw new ArgumentOutOfRangeException(nameof(level), "Level must be between 1 and 5.");
            if (!Application.isPlaying)
                throw new InvalidOperationException("Enter Play Mode from Boot.unity before calling PlayLevel.");
            var launcher = UnityEngine.Object.FindFirstObjectByType<LevelLauncher>();
            if (launcher == null)
                throw new InvalidOperationException("LevelLauncher not found. Start Play Mode from Boot.unity.");
            launcher.StartSinglePlayer(level);
            return $"Loaded L{level}.";
        }

        // Ring drop preview: watch every drop of one level without playing up to it.
        private const string PreviewKey = "SquishyBump.PreviewRingDrop";
        private const float SkipSpeed = 20f, LeadSeconds = 4f, WatchSeconds = 8f;

        [MenuItem("Squishy Bump/Preview Ring Drop/L1")]
        private static void PreviewL1() => PreviewRingDrop(1);

        [MenuItem("Squishy Bump/Preview Ring Drop/L2")]
        private static void PreviewL2() => PreviewRingDrop(2);

        [MenuItem("Squishy Bump/Preview Ring Drop/L3")]
        private static void PreviewL3() => PreviewRingDrop(3);

        [MenuItem("Squishy Bump/Preview Ring Drop/L4")]
        private static void PreviewL4() => PreviewRingDrop(4);

        [MenuItem("Squishy Bump/Preview Ring Drop/L5")]
        private static void PreviewL5() => PreviewRingDrop(5);

        public static void PreviewRingDrop(int level)
        {
            if (Application.isPlaying)
                throw new InvalidOperationException("Leave Play Mode before starting a ring drop preview.");
            SessionState.SetInt(PreviewKey, level);
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/Boot.unity");
            HookPreview();
            EditorApplication.isPlaying = true;
        }

        // Entering Play Mode reloads the domain, so the hook is restored from SessionState.
        [InitializeOnLoadMethod]
        private static void HookPreview()
        {
            if (SessionState.GetInt(PreviewKey, 0) == 0) return;
            EditorApplication.update -= StepPreview;
            EditorApplication.update += StepPreview;
            EditorApplication.playModeStateChanged -= EndPreview;
            EditorApplication.playModeStateChanged += EndPreview;
        }

        private static void EndPreview(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            SessionState.EraseInt(PreviewKey);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.update -= StepPreview;
            EditorApplication.playModeStateChanged -= EndPreview;
            previewLoading = false;
            previewPhase = null;
        }

        private static bool previewLoading;
        private static float? previewPhase;

        private static void StepPreview()
        {
            if (!EditorApplication.isPlaying) return;
            var level = SessionState.GetInt(PreviewKey, 0);
            var launcher = UnityEngine.Object.FindFirstObjectByType<LevelLauncher>();
            if (launcher == null) return;
            if (!previewLoading)
            {
                // Boot moves on to the main menu by itself; loading earlier would be overwritten.
                if (SceneManager.GetActiveScene().name == "Boot") return;
                previewLoading = true;
                launcher.StartSinglePlayer(level);
                return;
            }
            var match = launcher.Match;
            if (match == null || !match.Started || SceneManager.GetActiveScene().name != $"L{level}") return;

            // Nobody on the floor: no ring-out, so the match cannot end before the last drop.
            foreach (var fighter in match.Fighters) fighter.Motor.gameObject.SetActive(false);
            var definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/L{level}.asset");
            var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>("Assets/_Project/Data/Balance/BalanceProfile.asset");
            ShowWholeArena(definition.ArenaRadiusMeters);

            var drops = definition.CrumbleSeconds.Count > 0 ? definition.CrumbleSeconds : balance.RingDropSeconds;
            var elapsed = match.Director.ElapsedTicks * Time.fixedDeltaTime;
            // 1x around a drop, fast between drops, frozen once the last one has fallen.
            var speed = 0f;
            foreach (var drop in drops)
            {
                if (elapsed >= drop + WatchSeconds) continue;
                speed = elapsed >= drop - LeadSeconds ? 1f : SkipSpeed;
                break;
            }
            if (speed == previewPhase) return; // Set on changes only, so the pause menu keeps working.
            previewPhase = speed;
            Time.timeScale = speed;
            Debug.Log($"Ring drop preview L{level}: {elapsed:0} s, speed {speed}x.");
        }

        private static void ShowWholeArena(float radius)
        {
            var camera = Camera.main;
            if (camera == null) return;
            if (camera.GetComponent("CinemachineBrain") is Behaviour brain) brain.enabled = false;
            // Steep enough to stay inside the L5 castle walls.
            camera.transform.position = new Vector3(0f, radius * 2.4f, -radius * 0.8f);
            camera.transform.LookAt(Vector3.zero);
            camera.fieldOfView = 50f;
        }
    }
}
