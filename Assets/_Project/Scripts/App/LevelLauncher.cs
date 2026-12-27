using System;
using System.Linq;
using System.Collections.Generic;
using SquishyBump.Core;
using SquishyBump.Hazards;
using SquishyBump.Match;
using SquishyBump.Presentation;
using SquishyBump.UI;
using SquishyBump.UI.Menus;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SquishyBump.App
{
    /// <summary>
    /// Scene flow (F01 → match): lives on the persistent bootstrap object. Builds the main menu when the menu
    /// scene loads and a match (camera rig, <see cref="MatchHost"/>, Esc menu) when a level scene loads.
    /// While hosting, levels load through NGO's scene manager so joined clients follow.
    /// </summary>
    public sealed class LevelLauncher : MonoBehaviour
    {
        public const ushort LanPort = 7777;
        public const string LobbyScenePath = "Assets/_Project/Scenes/Lobby.unity";

        private GameplayBootstrap bootstrap;
        private MatchSetup setup;
        private bool singlePlayer;
        private enum TutorialRoute { None, Lobby, ReplayMatch }
        private TutorialRoute tutorialRoute;
        private LocalPlayerInput tutorialInput;
        private CameraRig tutorialCamera;
        private bool tutorialFinished;
        private double perfSeconds;
        private string perfDir;
        private int forcedBotTier;
        private int perfMatches;
        private int perfMatchesCompleted;
        private NetworkSceneManager loadingThrough;
        private string pendingScene;
        private ScoreService scores;
        private uint matchSequence;
        private LanSurvivalRun survivalRun;
        private LanSurvivalRun.Decision survivalDecision;
        private bool survivalLaunchPending, survivalLoadPending, survivalFinished;
        private int evaluatedPeers = -1;
        private SinglePlayerRun singleRun;
        private uint singleSeed;
        private bool singleResultHandled, singleLoadPending;
        private bool singleWon;
        private readonly HashSet<int> enteredLevels = new();
        public SinglePlayerRun SingleRun => singleRun;

        private void ResetRankSession()
        {
            scores = new ScoreService(() => bootstrap.Session.CanSimulateGameplay,
                Mathf.RoundToInt(setup.Balance.LastTouchWindowSeconds * setup.Balance.FixedStepHz), setup.Balance.PointsPerRingOut);
            matchSequence = 0;
        }
        private string joinedAddress;

        public MainMenu Menu { get; private set; }
        public MatchHost Match { get; private set; }
        public PauseMenu Pause { get; private set; }
        public MatchOverlay Overlay { get; private set; }
        public AudioDirector Audio { get; private set; }
        public LobbyController Lobby { get; private set; }
        public TutorialSession Tutorial { get; private set; }

        /// <summary>Reads -level 1..5 (or L1..L5) from CLI args; returns 0 when omitted or invalid.</summary>
        public static int ReadStartLevel(string[] args)
        {
            if (args == null) return 0;
            int index = Array.IndexOf(args, "-level");
            if (index < 0) return 0;
            if (index + 1 < args.Length)
            {
                var raw = (args[index + 1] ?? string.Empty).Trim();
                if (raw.StartsWith("L", StringComparison.OrdinalIgnoreCase)) raw = raw.Substring(1);
                if (int.TryParse(raw, out int level) && level >= 1 && level <= 5) return level;
            }
            Debug.LogWarning("[LevelLauncher] Expected -level followed by 1..5 (or L1..L5).");
            return 0;
        }

        /// <summary>Reads optional -rule survival|rank from CLI args; returns null when omitted or invalid.</summary>
        public static MatchRule? ReadStartRule(string[] args)
        {
            if (args == null) return null;
            int index = Array.IndexOf(args, "-rule");
            if (index < 0) return null;
            if (index + 1 < args.Length)
            {
                var raw = (args[index + 1] ?? string.Empty).Trim();
                if (string.Equals(raw, "survival", StringComparison.OrdinalIgnoreCase)) return MatchRule.Survival;
                if (string.Equals(raw, "rank", StringComparison.OrdinalIgnoreCase)) return MatchRule.Rank;
            }
            Debug.LogWarning("[LevelLauncher] Expected -rule followed by survival or rank.");
            return null;
        }

        /// <summary>Reads optional -bot-tier 1..5 from CLI args; returns 0 when omitted or invalid.</summary>
        public static int ReadBotTier(string[] args)
        {
            if (args == null) return 0;
            int index = Array.IndexOf(args, "-bot-tier");
            if (index < 0) return 0;
            if (index + 1 < args.Length && int.TryParse(args[index + 1], out int tier) && tier >= 1 && tier <= 5)
                return tier;

            Debug.LogWarning("[LevelLauncher] Expected -bot-tier followed by 1..5.");
            return 0;
        }

        /// <summary>Reads optional -perf-matches &gt;= 1 from CLI args; returns 0 when omitted or invalid.</summary>
        public static int ReadPerfMatches(string[] args)
        {
            if (args == null) return 0;
            int index = Array.IndexOf(args, "-perf-matches");
            if (index < 0) return 0;
            if (index + 1 < args.Length && int.TryParse(args[index + 1], out int count) && count >= 1)
                return count;

            Debug.LogWarning("[LevelLauncher] Expected -perf-matches followed by a positive integer.");
            return 0;
        }

        public void Init(GameplayBootstrap owner, MatchSetup matchSetup)
        {
            bootstrap = owner;
            setup = matchSetup;
            var args = System.Environment.GetCommandLineArgs();
            perfSeconds = FrameStatsRecorder.ReadDuration(args);
            perfDir = FrameStatsRecorder.ReadOutputDirectory(args);
            forcedBotTier = ReadBotTier(args);
            perfMatches = ReadPerfMatches(args);
            SceneManager.sceneLoaded += OnSceneLoaded;
            bootstrap.Session.StateChanged += OnSessionStateChanged;
            // One director for the whole run, so music carries across scenes.
            var audioObject = new GameObject("Audio");
            audioObject.transform.SetParent(transform, false);
            Audio = audioObject.AddComponent<AudioDirector>();
            Audio.Configure(setup.Presentation);
            ApplyVolumes(bootstrap.Settings);
            bootstrap.Settings.Changed += ApplyVolumes;
            UiCues.Raised += Audio.PlayUi;
            UiCues.RaisedWithGain += Audio.PlayUi;
        }

        private void ApplyVolumes(GameSettings settings)
        {
            AudioListener.volume = settings.MasterVolume;
            Audio.SetVolumes(settings.MusicVolume, settings.SfxVolume);
        }

        private void OnDestroy()
        {
            if ((object)Audio != null)
            {
                UiCues.Raised -= Audio.PlayUi; // Unity's == would skip a destroyed child
                UiCues.RaisedWithGain -= Audio.PlayUi;
            }
            DisposeTutorial();
            StopWaitingForScene();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (bootstrap != null)
            {
                bootstrap.Session.StateChanged -= OnSessionStateChanged;
                bootstrap.Settings.Changed -= ApplyVolumes;
            }
        }

        private bool lobbyIntro;

        /// <summary>Called after the opening cutscene, including when it is skipped.</summary>
        public void EnterSinglePlayerLobby()
        {
            if (!BeginSinglePlayer()) return;
            lobbyIntro = true;
            if (setup.Tutorial == null || !TutorialFlow.ShouldRun(true, 1, bootstrap.Saved.TutorialCompleted, bootstrap.Saved.TutorialSkipped))
            {
                LoadLobby();
                return;
            }
            tutorialRoute = TutorialRoute.Lobby;
            LoadLevel(1);
        }

        /// <summary>Direct start of one level, no lobby (tests and tools).</summary>
        public void StartSinglePlayer(int level = 1, uint? seed = null, bool replayTutorial = false)
        {
            if (BeginSinglePlayer())
            {
                if (seed.HasValue) singleSeed = seed.Value;
                if (level == 1 && replayTutorial && setup.Tutorial != null) tutorialRoute = TutorialRoute.ReplayMatch;
                LoadLevel(level);
            }
        }

        private bool BeginSinglePlayer()
        {
            singlePlayer = true;
            DisposeTutorial();
            singleRun = null;
            enteredLevels.Clear();
            singleSeed = unchecked((uint)System.Environment.TickCount);
            singleResultHandled = singleLoadPending = false;
            ResetRankSession();
            return bootstrap.Session.State != SessionState.Idle || bootstrap.Session.Host(SessionMode.SinglePlayer);
        }

        public bool HostLan()
        {
            singlePlayer = false;
            ResetRankSession();
            var hosted = bootstrap.Session.Host(SessionMode.Lan);
            lobbyIntro = true;
            if (hosted) LoadLobby();
            return hosted;
        }

        public bool Join(string address, string password = null)
        {
            singlePlayer = false;
            joinedAddress = address;
            lobbyIntro = true; // entering from the menu; consumed by the first lobby, so not shown after a match
            return bootstrap.Session.Join(address, LanPort, password);
        }

        private void LoadLobby()
        {
            var manager = bootstrap.GetComponent<NetworkManager>();
            if (bootstrap.Session.CanSimulateGameplay && manager.NetworkConfig.EnableSceneManagement && manager.SceneManager != null)
                manager.SceneManager.LoadScene(LobbyScenePath, LoadSceneMode.Single);
            else SceneManager.LoadScene(LobbyScenePath, LoadSceneMode.Single);
        }
        private void LaunchLobby(LobbyState state)
        {
            if (!bootstrap.Session.CanSimulateGameplay) return;
            bootstrap.SetLobbySelection(state);
            if (!singlePlayer && state.Rule == MatchRule.Survival)
            {
                bootstrap.LockLanRoster();
                survivalRun = new LanSurvivalRun(state.FinalLevel, state.Players.Select(player => player.Id));
                survivalLaunchPending = true;
                return;
            }
            LoadLevel(1);
        }

        private void Update()
        {
            if (Tutorial != null)
            {
                if (!tutorialFinished) UpdateTutorialInput();
                else if (loadingThrough == null) ContinueAfterTutorial();
                return;
            }
            if (singlePlayer && singleRun != null && bootstrap.Session.CanSimulateGameplay)
            { UpdateSinglePlayer(); return; }
            if (survivalRun == null || survivalFinished || !bootstrap.Session.CanSimulateGameplay) return;
            if (survivalLaunchPending)
            {
                survivalLaunchPending = !TryLoadLevel(1);
                return;
            }
            if (survivalLoadPending || loadingThrough != null || Match == null || !Match.Initialized) return;

            var peers = bootstrap.Session.Peers;
            var result = Match.Director?.Phase == MatchPhase.Result ? Match.Director.Placements : null;
            if (evaluatedPeers == peers.Count && (result == null || survivalDecision != null)) return;
            evaluatedPeers = peers.Count;
            survivalDecision = survivalRun.Evaluate(peers, result);
            if (survivalDecision == null) return;
            if (survivalDecision.NextLevel == null)
            {
                survivalFinished = true;
                var sink = bootstrap.EventSink;
                sink.Publish(MatchEvent.SessionResult(sink.NextEventId(), bootstrap.Tick, survivalDecision.Standings));
                return;
            }
            Overlay.OfferResultAction(survivalDecision.NextLevel == survivalRun.Level ? "Rematch" : "Continue", ContinueSurvival);
        }

        private void UpdateSinglePlayer()
        {
            if (singleLoadPending || singleResultHandled || Match == null || !Match.Started || Match.Director.Phase != MatchPhase.Result) return;
            singleResultHandled = true;
            if (perfMatches > 0)
            {
                perfMatchesCompleted++;
                if (perfMatchesCompleted >= perfMatches)
                {
                    if (!Application.isEditor) Application.Quit();
                    return;
                }
                int level = singleRun.Level;
                singleRun = null;
                singleSeed = unchecked(singleSeed + 1);
                singleLoadPending = true;
                if (!TryLoadLevel(level)) singleLoadPending = false;
                return;
            }
            singleWon = singleRun.Rule == MatchRule.Rank || Match.Director.GetSinglePlayerOutcome(0) != SurvivalOutcome.Retry;
            if (singleWon && singleRun.Level == SinglePlayerRun.FinalLevel)
            {
                singleRun.Continue(true);
                var rows = singleRun.Rule == MatchRule.Rank
                    ? scores.Standings().Select(s => new MatchStanding(s.FighterId, s.Rank, s.Points, s.Lives, checked((int)s.SurvivalTicks))).ToArray()
                    : Match.Director.Placements.Select(p => new MatchStanding(p.FighterId, p.Rank, 0)).ToArray();
                var characters = Match.Fighters.ToDictionary(f => (ulong)f.Id, f => (int)f.Fruit);
                Overlay.ShowSessionResult(rows, id => setup.Roster[characters[id]].name, id => characters[id], singleRun.Rule);
                Audio.PlayMusic(Music.Winner);
                Overlay.ShowSinglePlayerSummary(singleRun.LevelsCleared, singleRun.Retries);
                Overlay.OfferResultAction("Next", ReturnToLobby);
                var leaders = rows.Where(row => row.Rank == 1).ToArray();
                int? winner = leaders.Length == 1 && characters.TryGetValue(leaders[0].FighterId, out var slot) ? slot : null;
                CupCutscene.Ending(Overlay.transform, winner.HasValue ? setup.Roster[winner.Value].name : null,
                    winner, singleRun.LevelsCleared);
            }
            else Overlay.OfferResultAction(singleWon ? "Continue" : "Retry", ContinueSinglePlayer);
        }

        private void ContinueSinglePlayer()
        {
            if (singleLoadPending || !singleResultHandled || singleRun.Finished || !bootstrap.Session.CanSimulateGameplay) return;
            var next = singleWon ? singleRun.Level + 1 : singleRun.Level;
            singleLoadPending = true;
            if (!TryLoadLevel(next)) { singleLoadPending = false; return; }
            singleRun.Continue(singleWon);
        }

        public void RetrySinglePlayerNow()
        {
            if (singleLoadPending || singleRun == null || singleRun.Finished ||
                singleRun.Rule != MatchRule.Survival || Match?.Director?.Phase != MatchPhase.Playing ||
                Match.Director.AliveFighters.Contains(0UL)) return;
            singleWon = false;
            singleResultHandled = true;
            ContinueSinglePlayer();
            if (!singleLoadPending) singleResultHandled = false;
        }

        private void ContinueSurvival()
        {
            if (survivalLoadPending || survivalFinished || !bootstrap.Session.CanSimulateGameplay ||
                survivalDecision?.NextLevel == null || evaluatedPeers != bootstrap.Session.Peers.Count) return;
            if (!TryLoadLevel(survivalDecision.NextLevel.Value)) return;
            survivalRun.Advance(survivalDecision);
            survivalLoadPending = true;
        }
        private string HostAddress()
        {
            if (singlePlayer) return "Single Player";
            if (!bootstrap.Session.CanSimulateGameplay) return $"{joinedAddress}:{LanPort}";
            var addresses = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a.Address))
                .Select(a => a.Address.ToString()).Distinct();
            return string.Join(", ", addresses.Select(a => $"{a}:{LanPort}"));
        }
        private GameObject[] MatchRoster()
        {
            var selection = bootstrap.LobbySelection;
            if (selection == null) return setup.Roster;
            if (singlePlayer) return setup.Roster;
            return selection.Players.OrderBy(p => p.Id).Select(p => setup.Roster[p.Fruit]).ToArray();
        }

        /// <summary>Host: every peer loads the level; the match starts when it is loaded here.</summary>
        public void LoadLevel(int number)
        {
            // Lối tắt công khai dành cho test/công cụ dev; UI production chỉ gọi từ lobby ở L1.
            if (singlePlayer && singleRun != null && singleRun.Level != number)
                singleRun = new SinglePlayerRun(singleRun.Current.Fruits[0], singleRun.Seed, singleRun.Rule, number);
            TryLoadLevel(number);
        }

        private bool TryLoadLevel(int number)
        {
            if (loadingThrough != null) return false;
            var level = setup.Levels.First(l => l.LevelNumber == number);
            var manager = bootstrap.GetComponent<NetworkManager>();
            var sceneManager = manager.NetworkConfig.EnableSceneManagement ? manager.SceneManager : null;
            if (bootstrap.Session.CanSimulateGameplay && sceneManager != null)
            {
                loadingThrough = sceneManager;
                pendingScene = System.IO.Path.GetFileNameWithoutExtension(level.ScenePath);
                loadingThrough.OnLoadEventCompleted += OnLevelReady;
                var status = sceneManager.LoadScene(level.ScenePath, LoadSceneMode.Single);
                if (status != SceneEventProgressStatus.Started)
                {
                    StopWaitingForScene();
                    if (status != SceneEventProgressStatus.SceneEventInProgress)
                        Debug.LogError($"[LevelLauncher] Could not load {level.ScenePath}: {status}");
                    return false;
                }
            }
            else
                SceneManager.LoadScene(level.ScenePath, LoadSceneMode.Single);
            return true;
        }

        private void OnLevelReady(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (sceneName != pendingScene) return;
            StopWaitingForScene();
            if (survivalRun != null && bootstrap.Session.CanSimulateGameplay)
            {
                var manager = bootstrap.GetComponent<NetworkManager>();
                foreach (var id in timedOut)
                    if (bootstrap.Session.Peers.Contains(id)) manager.DisconnectClient(id);
            }
            // Không mở scene event khác trong callback NGO. Chỉ cho phép vòng Update bắt đầu trận.
            if (Match != null && bootstrap.Session.CanSimulateGameplay) Match.StartWhenReady = true;
        }
        private void StopWaitingForScene()
        {
            if (loadingThrough != null) loadingThrough.OnLoadEventCompleted -= OnLevelReady;
            loadingThrough = null; pendingScene = null;
        }

        /// <summary>SB-91: NEXT on the WINNER page. Host only: the session stays up and clients follow the scene.</summary>
        public void ReturnToLobby()
        {
            if (loadingThrough != null || !bootstrap.Session.CanSimulateGameplay) return;
            survivalRun = null;
            survivalDecision = null;
            survivalLaunchPending = survivalLoadPending = survivalFinished = false;
            evaluatedPeers = -1;
            Overlay.OfferResultAction("Next", null); // one click only
            if (singlePlayer) BeginSinglePlayer();
            else { enteredLevels.Clear(); ResetRankSession(); }
            Time.timeScale = 1f;
            LoadLobby();
        }

        public void LeaveToMenu()
        {
            bootstrap.Session.Leave();
            LoadMenu();
        }

        private void LoadMenu()
        {
            DisposeTutorial();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            SceneManager.LoadScene(setup.MainMenuScene, LoadSceneMode.Single);
        }

        private void OnSessionStateChanged(SessionState state)
        {
            if (state == SessionState.Idle)
            {
                StopWaitingForScene();
                survivalRun = null;
                survivalDecision = null;
                survivalLaunchPending = survivalLoadPending = survivalFinished = false;
                evaluatedPeers = -1;
                singleRun = null;
                singleLoadPending = singleResultHandled = false;
                enteredLevels.Clear();
            }
            if (state != SessionState.Idle || bootstrap.Session.LastEndReason == SessionEndReason.LocalLeave)
                return;

            var activePath = SceneManager.GetActiveScene().path;
            if (activePath == LobbyScenePath || setup.Levels.Any(level => level.ScenePath == activePath))
                LoadMenu();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var arena = setup.Levels.FirstOrDefault(l => l.ScenePath == scene.path);
            if (arena != null || scene.path == LobbyScenePath || scene.path == setup.MainMenuScene)
            {
                Audio.StopEffects();
                Audio.PlayMusic(arena?.LevelNumber switch
                {
                    1 => Music.Level1,
                    2 => Music.Level2,
                    3 => Music.Level3,
                    4 => Music.Level4,
                    5 => Music.Level5,
                    _ => Music.Menu,
                });
                if (scene.path == LobbyScenePath)
                    Audio.SetAmbience(Ambience.Lobby, true, 0.30f);
                if (arena?.LevelNumber is 1 or 3)
                    Audio.SetAmbience(Ambience.Water, true, 0.35f);
                if (arena?.LevelNumber == 4)
                    Audio.SetAmbience(Ambience.Snow, true, 0.30f);
            }
            if (scene.path == LobbyScenePath && bootstrap.Session.CanSimulateGameplay) bootstrap.UnlockLanRoster();
            if (scene.path == setup.MainMenuScene) BuildMenu(scene);
            if (scene.path == LobbyScenePath)
            {
                if (bootstrap.Session.State == SessionState.Idle && bootstrap.Session.LastEndReason == SessionEndReason.HostLost)
                { LoadMenu(); return; }
                var go = new GameObject("Live 3D Lobby"); go.SetActive(false); SceneManager.MoveGameObjectToScene(go, scene);
                Lobby = go.AddComponent<LobbyController>();
                Lobby.Init(bootstrap, setup, singlePlayer, HostAddress(), LaunchLobby, LeaveToMenu, Audio, lobbyIntro);
                lobbyIntro = false;
                go.SetActive(true); return;
            }
            var level = setup.Levels.FirstOrDefault(l => l.ScenePath == scene.path);
            if (level == null) return;

            // A disconnect can finish before an in-flight network scene load reaches this callback.
            if (bootstrap.Session.State == SessionState.Idle && bootstrap.Session.LastEndReason == SessionEndReason.HostLost)
                LoadMenu();
            else if (level.LevelNumber == 1 && tutorialRoute != TutorialRoute.None)
                BuildTutorial(scene, level);
            else
                BuildMatch(scene, level);
        }

        private void BuildTutorial(Scene scene, LevelDefinition level)
        {
            var bounds = FindInScene<TrainingRingBounds>(scene);
            var normal = setup.Roster.FirstOrDefault(prefab => prefab.name == "Cat");
            var light = setup.Roster.FirstOrDefault(prefab => prefab.name == "Chick");
            var heavy = setup.Roster.FirstOrDefault(prefab => prefab.name == "Bear");
            var target = setup.Roster.FirstOrDefault(prefab => prefab.name == "Penguin");
            if (bounds == null || normal == null || light == null || heavy == null || target == null)
            {
                Debug.LogError("[LevelLauncher] Tutorial requires the Map 1 bounds and Cat, Chick, Bear and Penguin prefabs.");
                LeaveToMenu();
                return;
            }
            tutorialCamera = BuildCameraRig(scene, level, bounds.transform.position);
            tutorialInput = new LocalPlayerInput(tutorialCamera, bootstrap.Saved.Bindings);
            Tutorial = new TutorialSession(bootstrap, setup.Tutorial, setup.Balance, bounds, normal, light, heavy, target,
                tutorialCamera, tutorialCamera.transform, tutorialInput.Sample, FinishTutorial,
                level.PhysicsForceScale, level.MoveSpeedScale, level.DashHitScale, Audio, setup.Presentation);
        }

        // Mouse stays in the window while practising; Esc frees it for the Skip button, a click elsewhere takes it back.
        private void UpdateTutorialInput()
        {
            if (tutorialInput.MenuPressed) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (tutorialInput.ClickPressed && !Tutorial.PointerOverUi) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            tutorialInput.LookEnabled = Cursor.lockState == CursorLockMode.Locked;
            tutorialInput.UpdateLook();
        }

        private void FinishTutorial(bool skipped)
        {
            if (tutorialFinished) return;
            if (tutorialRoute == TutorialRoute.Lobby)
            {
                if (skipped) bootstrap.Saved.TutorialSkipped = true;
                else bootstrap.Saved.TutorialCompleted = true;
                bootstrap.WriteSave();
            }
            tutorialFinished = true;
        }

        private void ContinueAfterTutorial()
        {
            var route = tutorialRoute;
            DisposeTutorial();
            if (route == TutorialRoute.Lobby) LoadLobby();
            else
            {
                var scene = SceneManager.GetActiveScene();
                BuildMatch(scene, setup.Levels.First(level => level.ScenePath == scene.path));
            }
        }

        private void DisposeTutorial()
        {
            Tutorial?.Dispose();
            Tutorial = null;
            tutorialInput?.Dispose();
            tutorialInput = null;
            if (tutorialCamera != null)
            {
                tutorialCamera.gameObject.SetActive(false);
                Destroy(tutorialCamera.gameObject);
            }
            tutorialCamera = null;
            tutorialRoute = TutorialRoute.None;
            tutorialFinished = false;
        }

        private CameraRig BuildCameraRig(Scene scene, LevelDefinition level, Vector3 center)
        {
            var rigObject = new GameObject("Camera Rig");
            rigObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(rigObject, scene);
            var rig = rigObject.AddComponent<CameraRig>();
            rig.Configure(setup.Presentation, FindInScene<Camera>(scene));
            rig.ConfigureLevel(level.CameraDistanceOverride, level.CameraPitchOverride,
                level.CameraPitchMinOverride, level.CameraPitchMaxOverride, level.FaceCenterOnSpawn, center);
            rigObject.SetActive(true);
            return rig;
        }

        private void BuildMenu(Scene scene)
        {
            var go = new GameObject("Main Menu");
            SceneManager.MoveGameObjectToScene(go, scene);
            Menu = go.AddComponent<MainMenu>();
            Menu.Init(bootstrap.Session, bootstrap.Settings, $"v{Application.version}", setup.Levels, bootstrap.Discovery);
            if (bootstrap.Session.LastEndReason == SessionEndReason.HostLost)
                Menu.ShowPage("Multiplayer");
            Menu.SinglePlayerRequested += _ =>
            {
                if (go.GetComponentInChildren<CupCutscene>(true) == null)
                    CupCutscene.Opening(go.transform, EnterSinglePlayerLobby);
            };
            Menu.HostRequested += () => HostLan();
            Menu.JoinRequested += (address, password) => Join(address, password);
            Menu.QuitRequested += Application.Quit;
        }

        private void BuildMatch(Scene scene, LevelDefinition level)
        {
            bootstrap.MatchState.Reset();
            survivalLoadPending = false;
            survivalDecision = null;
            evaluatedPeers = -1;
            var bounds = FindInScene<TrainingRingBounds>(scene);
            if (bounds == null)
            {
                Debug.LogWarning($"[LevelLauncher] {scene.path} has no TrainingRingBounds yet; back to the menu.");
                // No match means no pause menu: return instead of leaving the player stuck on an empty level.
                LeaveToMenu();
                return;
            }

            var rig = BuildCameraRig(scene, level, bounds.transform.position);

            var hostObject = new GameObject("Match");
            hostObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(hostObject, scene);
            Match = hostObject.AddComponent<MatchHost>();
            var lanSurvival = !singlePlayer && bootstrap.LobbySelection?.Rule == MatchRule.Survival;
            var roster = lanSurvival ? setup.Roster : MatchRoster();
            var ringDrop = FindInScene<RingDrop>(scene);
            var iceTiles = FindInScene<IceTiles>(scene);
            if (ringDrop == null && level.CrumbleSeconds.Count > 0)
                ringDrop = iceTiles != null
                    ? iceTiles.CreateRingDrop(scene, bounds.transform.position, level.ArenaRadiusMeters, level.CrumbleSeconds)
                    : ArenaCrumble.Create(scene, setup.Balance, setup.Hazards, bounds.transform.position,
                        level.ArenaRadiusMeters, level.CrumbleSeconds);
            if (ringDrop != null)
            {
                FindInScene<MovingGround>(scene)?.SetRingDrop(ringDrop);
                FindInScene<PusherBlocks>(scene)?.SetRingDrop(ringDrop);
            }
            Match.Configure(bootstrap, setup.Balance, bounds, ringDrop, rig, roster,
                level.LevelNumber, autoHost: false);
            Match.SetLevelScale(level.FighterVisualScale, level.PhysicsForceScale, level.MoveSpeedScale, level.DashHitScale);
            if (lanSurvival)
            {
                var contestants = survivalRun == null ? null : bootstrap.LobbySelection.Players
                    .Where(player => survivalRun.Active.Contains(player.Id)).OrderBy(player => player.Id).ToArray();
                // A client gets no NEXT: it follows the host back to the lobby.
                Match.ConfigureLanSurvival(contestants, bootstrap.Session.CanSimulateGameplay ? ReturnToLobby : null);
            }
            Match.ConfigureRank(scores, ++matchSequence,
                !singlePlayer && bootstrap.Session.CanSimulateGameplay ? ReturnToLobby : null);
            Match.ConfigureBots(setup.DefaultBotProfile);
            if (singlePlayer)
            {
                singleRun ??= new SinglePlayerRun(bootstrap.LobbySelection?.Players.Single(p => p.Id == 0).Fruit ?? 0,
                    singleSeed, bootstrap.Settings.Rule, level.LevelNumber);
                Match.ConfigureSinglePlayer(singleRun.Current, setup);
                if (forcedBotTier > 0) Match.ConfigureBots(setup.BotProfile(forcedBotTier));
                singleResultHandled = singleLoadPending = false;
            }
            Pause = hostObject.AddComponent<PauseMenu>();
            Pause.Init(bootstrap.Settings, singlePlayer);
            Match.AttachPause(Pause, singlePlayer, LeaveToMenu, singlePlayer ? RetrySinglePlayerNow : null);
            Match.AttachAudio(Audio, setup.Presentation);
            Match.AttachEffects(setup.Presentation);
            Match.ConfigureFeedback(setup.Presentation.HitStopSeconds, setup.Presentation.WhooshDistance);
            Overlay = hostObject.AddComponent<MatchOverlay>();
            Overlay.Init();
            Overlay.FighterPrefabs = setup.Roster;
            Match.AttachOverlay(Overlay, setup.CardSeconds, setup.BannerSeconds, setup.FinalWarningSeconds);
            Match.ConfigureIntro(level.ArenaName, setup.CardLine(level.LevelNumber), level.OverviewRadius,
                level.OverviewHeight, setup.OverviewSeconds, enteredLevels.Add(level.LevelNumber), level.OverviewStartDistance);
            Match.ConfigureSpawnShield(level.SpawnShieldSeconds);
            if (perfSeconds > 0d)
                hostObject.AddComponent<FrameStatsRecorder>().Configure(setup.Presentation, perfSeconds, perfDir);
            hostObject.SetActive(true);
            // Host starts on its first frame (after Start); clients only show snapshots.
            Match.StartWhenReady = bootstrap.Session.CanSimulateGameplay && loadingThrough == null;
        }

        private static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).FirstOrDefault();
    }
}
