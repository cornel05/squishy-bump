using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;
using SquishyBump.AI;
using SquishyBump.Hazards;
using SquishyBump.Match;
using SquishyBump.Net.Sync;
using SquishyBump.Physics;
using SquishyBump.Presentation;
using SquishyBump.UI.Menus;
using Unity.Netcode;
using SquishyBump.UI;
using UnityEngine;

namespace SquishyBump.App
{
    /// <summary>
    /// One arena match on this peer (GDD 10.4).
    /// Host: each host tick every fighter's motor steps from its command (local input, a remote client's
    /// <see cref="InputInbox"/>, or idle for bot slots), then the collision resolver, then hazards, then ring-out
    /// sampling, then the match tick; every second tick a snapshot goes to the clients.
    /// Client: <see cref="MatchClientView"/> shows the host's snapshots and uploads local input.
    /// Wires modules through events; holds no rules of its own.
    /// </summary>
    public sealed class MatchHost : MonoBehaviour
    {
        /// <summary>Bot / idle slot ids start here so they never collide with NGO client ids.</summary>
        public const ushort FirstBotId = 1000;

        [SerializeField] private GameplayBootstrap bootstrap;
        [SerializeField] private BalanceProfile balance;
        [SerializeField] private TrainingRingBounds bounds;
        [Tooltip("Optional: the level's H01 floor.")]
        [SerializeField] private RingDrop ringDrop;
        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Roster slots, in order: host player, remote players, then idle slots.")]
        [SerializeField] private GameObject[] fighterPrefabs;
        [SerializeField] private int level = 1;
        [SerializeField] private uint seed;
        [Tooltip("GDD 3.6.")]
        [SerializeField] private int countdownSeconds = 3;
        [Tooltip("GDD 3.6: result confirmed this long after the last elimination.")]
        [SerializeField] private float resultConfirmSeconds = 0.5f;
        [Tooltip("Single Player: host and start the match on Start.")]
        [SerializeField] private bool autoHost = true;

        private readonly List<Fighter> fighters = new();
        private readonly Dictionary<ulong, InputInbox> inboxes = new();
        private CollisionResolver resolver;
        private MarkRing markRing;
        private LocalPlayerInput localInput;
        private MatchClientView clientView;
        private NetworkManager networkManager;
        private int snapshotEveryTicks;
        private PauseMenu pause;
        private readonly List<IHazard> hazardList = new();
        private readonly List<FloatBob> floats = new();
        private FighterPhysicsAdapter fighterPhysics;
        private uint goTick;
        private MatchOverlay overlay;
        private System.Action retryNow;
        private bool earlyRetryOffered;
        private float cardSeconds, overviewSeconds, overviewRadius, overviewHeight, bannerSeconds, finalWarningSeconds;
        private float overviewStartDistance;
        private float cardShowAt = float.PositiveInfinity;
        private string arenaName, arenaCardLine;
        private bool finalWarningShown;
        private uint? introStartTick;
        private bool overviewPlaying;
        private float spawnShieldSeconds;
        private readonly Dictionary<ulong, int> shieldUntil = new(); // playing ticks
        /// <summary>False while a menu or the intro flyover owns the camera.</summary>
        public bool LookEnabled => localInput != null && localInput.LookEnabled;
        private AudioDirector sfxPlayer;
        private EffectsDirector effects;
        private PresentationProfile audioProfile;
        private WorldSnapshot heardSnapshot;
        private int lastTickSecond;
        private float stepDistance;
        private readonly HashSet<Collider> nearBoxes = new();
        private GameObject goldenRingObject;
        private Material goldenRingMaterial;
        private bool hitStopping;
        private bool pausesGame;
        private readonly HashSet<ulong> pendingDisconnects = new();
        private readonly HashSet<ulong> disconnected = new();
        private bool lanSurvival;
        private bool survivalResult;
        private bool sessionFinished;
        private IReadOnlyList<LobbyPlayer> survivalRoster;
        private ushort? cameraFighter;
        private IReadOnlyList<MatchStanding> confirmedBoard = System.Array.Empty<MatchStanding>();
        private System.Action leaveCompletedSession;
        private float fighterVisualScale = 1f;
        private float physicsForceScale = 1f;
        private float moveSpeedScale = 1f;
        private float dashHitScale = 1f;
        public MatchHud Hud { get; private set; }
        private WorldSnapshot hudSnapshot;
        private ScoreService sessionScores;
        private uint matchId, simulationTick;
        public void ConfigureRank(ScoreService scores, uint id, System.Action finish = null)
        {
            sessionScores = scores;
            matchId = id;
            if (!lanSurvival) leaveCompletedSession = finish;
        }
        private BotProfile botProfile;
        private readonly Dictionary<ushort, BotProfile> singleProfiles = new();
        private IReadOnlyList<LobbyPlayer> singleRoster;
        private readonly Dictionary<ushort, BotBrain> bots = new();
        private BotNavigationWorld navigationWorld;
        private double nextNavigationTick;
        public IBotNavigationSnapshot BotNavigation { get; private set; }
        public IReadOnlyDictionary<ushort, BotBrain> Bots => bots;
        public void ConfigureBots(BotProfile profile)
        {
            botProfile = profile;
            // API cấu hình toàn bộ bot cho sandbox/test; launcher gán roster A.6 sau lệnh này.
            foreach (var id in singleProfiles.Keys.ToArray()) singleProfiles[id] = profile;
        }
        public void ConfigureSinglePlayer(SinglePlayerRun.Round round, MatchSetup setup)
        {
            seed = round.Seed;
            singleRoster = round.Fruits.Select((fruit, i) => new LobbyPlayer(i == 0 ? 0UL : (ulong)(FirstBotId + i), fruit, false)).ToArray();
            for (var i = 0; i < round.Tiers.Count; i++) singleProfiles[(ushort)(FirstBotId + i + 1)] = setup.BotProfile(round.Tiers[i]);
        }
        public MatchDirector Director { get; private set; }
        public IReadOnlyList<Fighter> Fighters => fighters;
        public MatchClientView ClientView => clientView;
        public bool Started => Director != null;
        internal bool Initialized => localInput != null;
        public IReadOnlyList<IHazard> Hazards => hazardList;
        /// <summary>Set by the launcher: start the match on the first frame after Start (host only).</summary>
        public bool StartWhenReady { get; set; }

        /// <summary>For matches built at runtime: call on an inactive object, before Start.</summary>
        public void Configure(GameplayBootstrap owner, BalanceProfile balanceProfile, TrainingRingBounds arenaBounds,
            RingDrop ringDropHazard, CameraRig rig, GameObject[] roster, int levelNumber, bool autoHost)
        {
            bootstrap = owner;
            balance = balanceProfile;
            bounds = arenaBounds;
            ringDrop = ringDropHazard;
            cameraRig = rig;
            fighterPrefabs = roster;
            level = levelNumber;
            this.autoHost = autoHost;
        }

        public void SetLevelScale(float visualScale, float forceScale = 1f, float speed = 1f, float dashHit = 1f)
        {
            fighterVisualScale = visualScale > 0f ? visualScale : 1f;
            physicsForceScale = forceScale > 0f ? forceScale : 1f;
            moveSpeedScale = speed > 0f ? speed : 1f;
            dashHitScale = dashHit > 0f ? dashHit : 1f;
        }

        public void ConfigureLanSurvival(IReadOnlyList<LobbyPlayer> contestants, System.Action leave)
        {
            lanSurvival = true;
            survivalRoster = contestants;
            leaveCompletedSession = leave;
        }

        /// <summary>Esc menu: pauses in Single Player, overlay only in Multiplayer (GDD 3.4).</summary>
        public void AttachPause(PauseMenu menu, bool singlePlayer, System.Action leave, System.Action retry = null)
        {
            pause = menu;
            pausesGame = singlePlayer;
            pause.OpenChanged += OnPauseChanged;
            pause.LeaveRequested += leave;
            retryNow = retry;
            Cursor.lockState = CursorLockMode.Locked;
        }

        /// <summary>Arena card before the countdown and hazard banners (GDD B.3, B.6). The host holds the intro for the card.</summary>
        public void AttachOverlay(MatchOverlay matchOverlay, float cardSeconds, float banner, float finalWarning)
        {
            overlay = matchOverlay;
            // Home never quits by itself: it opens the pause menu, whose Home / Exit Game leave to the main menu.
            if (pause != null) overlay.AttachHome(() => pause.SetOpen(true));
            this.cardSeconds = cardSeconds;
            bannerSeconds = banner;
            finalWarningSeconds = finalWarning;
        }

        public void ConfigureIntro(string name, string line, float radius, float height, float seconds, bool firstEntry,
            float startDistance = 0f)
        {
            overviewStartDistance = startDistance;
            arenaName = name;
            arenaCardLine = line;
            overviewRadius = radius;
            overviewHeight = height;
            overviewSeconds = firstEntry ? seconds : 0f;
        }

        public void ConfigureSpawnShield(float seconds) => spawnShieldSeconds = seconds;

        private void Shield(ulong id) =>
            shieldUntil[id] = Director.ElapsedTicks + Mathf.RoundToInt(spawnShieldSeconds / Time.fixedDeltaTime);

        public bool IsShielded(ulong id, int ticksAhead = 0) =>
            shieldUntil.TryGetValue(id, out var until) && Director.ElapsedTicks + ticksAhead < until;

        // Obstacle boxes are kinematic: skipping their impulse is not enough, contacts must be off too.
        private void SetObstacleContacts(Collider fighter, bool ignore)
        {
            foreach (var ground in hazardList.OfType<MovingGround>())
                foreach (var box in ground.GetComponentsInChildren<BoxCollider>())
                    UnityEngine.Physics.IgnoreCollision(fighter, box, ignore);
        }

        private void PresentIntro(float overviewDuration)
        {
            if (overviewDuration > 0f)
            {
                cameraRig?.PlayOverview(bounds.transform.position, overviewRadius, overviewHeight, overviewDuration, overviewStartDistance);
                overviewPlaying = true;
                UpdateInputMode();
                // Only the host's buttons end the intro, so clients get no hint.
                overlay.ShowSkipHint(Director != null);
            }
            cardShowAt = Time.time + Mathf.Max(0f, overviewDuration - cardSeconds);
            UpdateArenaCard();
        }

        private void UpdateArenaCard()
        {
            if (Time.time < cardShowAt) return;
            cardShowAt = float.PositiveInfinity;
            overlay.ShowCard(arenaName, arenaCardLine, cardSeconds);
        }

        /// <summary>SFX for this peer's events (GDD 12.7). Optional.</summary>
        public void AttachAudio(AudioDirector director, PresentationProfile profile = null)
        {
            sfxPlayer = director;
            audioProfile = profile;
        }

        /// <summary>Visual effects for this peer (SB-97). Optional.</summary>
        public void AttachEffects(PresentationProfile profile)
        {
            effects = gameObject.AddComponent<EffectsDirector>();
            effects.Configure(profile);
            effects.FlashEnabled = bootstrap.Settings.ScreenShake;
        }

        private Vector3 FighterPosition(ulong id)
        {
            var f = fighters.FirstOrDefault(x => x.Id == id);
            if (f != null) return f.Motor.transform.position;
            return clientView != null && clientView.Views.TryGetValue((ushort)id, out var v) && v != null
                ? v.transform.position : LocalFighterPosition();
        }

        private void Sound(Sfx id, Vector3 at) { if (sfxPlayer != null) sfxPlayer.Play(id, at); }

        // GDD 3.4: 40 ms hit-stop on a host-confirmed hit. Only when the local fruit is involved, so the host's
        // simulation is not slowed for every distant bump; never while paused.
        private System.Collections.IEnumerator HitStop()
        {
            if (hitStopping || Time.timeScale == 0f || sfxPlayer == null) yield break;
            hitStopping = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(setupHitStopSeconds);
            // Stay frozen only if the Esc menu really pauses (Single Player); a LAN menu never resumes time itself.
            if (!pausesGame || pause == null || !pause.IsOpen) Time.timeScale = 1f;
            hitStopping = false;
        }

        private float setupHitStopSeconds;

        /// <summary>B07 on L2–L5: true once, when the match clock reaches the last-seconds warning.</summary>
        public static bool FinalWarningDue(int level, float playingSeconds, float limitSeconds, float warningSeconds) =>
            level != 1 && playingSeconds >= limitSeconds - warningSeconds;

        private void OnPauseChanged(bool open)
        {
            if (pausesGame) Time.timeScale = open ? 0f : 1f;
            UpdateInputMode();
        }

        private void UpdateInputMode()
        {
            var paused = pause != null && pause.IsOpen;
            var cursorFree = paused || survivalResult || earlyRetryOffered;
            localInput.Suspended = paused || survivalResult;
            localInput.LookEnabled = !cursorFree && !overviewPlaying;
            Cursor.lockState = cursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursorFree;
        }

        private void ApplySettings(GameSettings settings)
        {
            AudioListener.volume = settings.MasterVolume;
            if (cameraRig == null) return;
            cameraRig.SensitivityScale = settings.MouseSensitivity;
            cameraRig.SetDistanceScale(settings.CameraDistance);
            cameraRig.ShakeEnabled = settings.ScreenShake;
            if (effects != null) effects.FlashEnabled = settings.ScreenShake;
        }

        public sealed class Fighter
        {
            public ushort Id;
            public byte Fruit;
            public PlayerMotor Motor;
            public RollVisual Visual;
            public Renderer[] VisibleRenderers;
            public bool Out;
            public int BotTier;
            public float FacingYaw;
            public Vector3 SpawnPosition;
        }

        private void Start()
        {
            if (bootstrap == null) bootstrap = FindAnyObjectByType<GameplayBootstrap>();
            networkManager = bootstrap.GetComponent<NetworkManager>();
            localInput = new LocalPlayerInput(cameraRig, bootstrap.Saved.Bindings);
            Hud = gameObject.AddComponent<MatchHud>();
            Hud.Init(balance, level);
            bootstrap.Sync.SnapshotReceived += RefreshClientHud;
            bootstrap.Sync.FloatsReceived += FollowFloats;
            // Every hazard of this level scene (H01 floor, moving ground, cannons…).
            foreach (var root in gameObject.scene.GetRootGameObjects())
                hazardList.AddRange(root.GetComponentsInChildren<IHazard>(true));
            // L1 floats: scene order is the same on every peer, so the index identifies a float.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                floats.AddRange(root.GetComponentsInChildren<FloatBob>(true));
            if (ringDrop != null && !hazardList.Contains(ringDrop)) hazardList.Add(ringDrop);
            if (ringDrop == null) ringDrop = hazardList.OfType<RingDrop>().FirstOrDefault();
            if (ringDrop != null) ringDrop.BandFallShown += OnBandFallShown;
            ApplySettings(bootstrap.Settings);
            bootstrap.Settings.Changed += ApplySettings;
            bootstrap.Session.StateChanged += OnSessionState;
            bootstrap.Events.HazardRaised += OnHazard;
            bootstrap.Events.MatchRaised += OnMatchEvent;
            confirmedBoard = bootstrap.MatchState.Scoreboard;
            RefreshBoard(); // Reliable event có thể đến trước lúc scene client dựng HUD.
            if (autoHost && bootstrap.Session.State == SessionState.Idle) bootstrap.Session.Host(SessionMode.SinglePlayer);
            if (autoHost && bootstrap.Session.State == SessionState.Hosting) StartMatch();
            if (bootstrap.Session.State == SessionState.Joined) OnSessionState(SessionState.Joined);
        }

        private void OnSessionState(SessionState state)
        {
            if (state != SessionState.Joined || clientView != null) return;
            clientView = new MatchClientView(bootstrap, fighterPrefabs, cameraRig, localInput, balance, fighterVisualScale);
            {
                clientView.ViewSpawned += (_, view) =>
                {
                    if (sfxPlayer != null) sfxPlayer.Listen(view.GetComponentInChildren<RollVisual>());
                    if (effects != null) effects.Listen(view.GetComponentInChildren<RollVisual>());
                };
                clientView.ViewSpawned += (id, view) =>
                {
                    if (id == (ushort)networkManager.LocalClientId)
                        Hud.SetFruit(view.GetComponent<FighterProfileApplier>()?.Fruit);
                    if (hudSnapshot != null) RefreshClientHud(hudSnapshot);
                    RefreshBoard();
                };
            }
        }

        /// <summary>Host: spawns the roster (host, connected clients, idle slots) and starts the countdown.</summary>
        public void StartMatch()
        {
            if (Started || !bootstrap.Session.CanSimulateGameplay) return;
            bootstrap.LockLanRoster();
            resolver = gameObject.AddComponent<CollisionResolver>();
            resolver.Configure(balance);
            resolver.ForceScale = physicsForceScale;
            resolver.DashHitScale = dashHitScale;
            fighterPhysics = new FighterPhysicsAdapter(resolver);
            snapshotEveryTicks = Mathf.Max(1, Mathf.RoundToInt(balance.InputRateHz / balance.SnapshotRateHz));

            var roster = singleRoster ?? survivalRoster ?? DefaultRoster();
            var spawns = bounds.SpawnPoints;
            for (var i = 0; i < roster.Count; i++)
            {
                var slot = roster[i];
                var id = (ushort)slot.Id;
                var spawn = spawns[i % spawns.Count];
                var prefab = fighterPrefabs[slot.Fruit];
                var spawnPosition = spawn.position + Vector3.up * (SpawnLift(prefab) * fighterVisualScale);
                var go = Instantiate(prefab, spawnPosition, Quaternion.identity);
                var f = new Fighter
                {
                    Id = id, Fruit = (byte)slot.Fruit, Motor = go.GetComponent<PlayerMotor>(),
                    Visual = go.GetComponentInChildren<RollVisual>(),
                    VisibleRenderers = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(),
                };
                var sphere = go.GetComponent<SphereCollider>();
                if (sphere != null) sphere.radius *= fighterVisualScale;
                if (f.Visual != null) f.Visual.SetVisualScale(fighterVisualScale);
                f.SpawnPosition = spawnPosition;
                f.Motor.DashScale = physicsForceScale;
                f.Motor.SpeedScale = moveSpeedScale;
                fighters.Add(f);
                var profile = singleProfiles.TryGetValue(id, out var assigned) ? assigned : botProfile;
                if (id >= FirstBotId && profile != null)
                { f.BotTier = profile.Tier; bots[id] = new BotBrain(profile, id, seed, f.Motor.FighterClass, balance, moveSpeedScale, physicsForceScale); }
                resolver.Register(f.Id, f.Motor);
                fighterPhysics.Add(f.Id, f.Motor);
                if (id != 0 && id < FirstBotId) inboxes[id] = new InputInbox();
            }

            Director = new MatchDirector(() => bootstrap.Session.CanSimulateGameplay, fighters.Select(f => (ulong)f.Id), level,
                seed, Mathf.RoundToInt(1f / Time.fixedDeltaTime), countdownSeconds, resultConfirmSeconds,
                Mathf.RoundToInt(balance.TimeLimitSeconds), bounds, bootstrap.Settings.Rule, balance, sessionScores, matchId, bootstrap.EventSink);
            Director.TryPlaceRespawn = TryRespawn;

            if (cameraRig != null) cameraRig.Follow(fighters[0].Motor.transform);
            Hud.SetFruit(fighters[0].Motor.GetComponent<FighterProfileApplier>()?.Fruit, fighters[0].Fruit);
            Hud.SetRemaining(fighters.Count, fighters.Count);
            bootstrap.Session.PeerLeft += OnPeerLeft;
            resolver.Hit += OnHit;
            resolver.Contact += OnContact;
            foreach (var f in fighters)
            {
                if (sfxPlayer != null) sfxPlayer.Listen(f.Visual);
                if (effects != null) effects.Listen(f.Visual);
            }
            Director.ResultConfirmed += _ =>
            {
                // Best Single Player Survival run: the player won this level outright.
                if (pausesGame && Director.Rule == MatchRule.Survival && Director.GetSinglePlayerOutcome(0) != SurvivalOutcome.Retry)
                    bootstrap.RecordSurvival(level);
                if (pausesGame && Director.Rule == MatchRule.Rank && level == 5) bootstrap.RecordRank(Director.Scores.Points(0));
            };
            foreach (var ice in hazardList.OfType<IceTiles>()) ice.SetSeed(seed);
            foreach (var cannons in hazardList.OfType<Cannons>()) cannons.SetSeed(seed);
            foreach (var h in hazardList) h.Bind(bootstrap.EventSink, fighterPhysics);
            if (bots.Count > 0) navigationWorld = new BotNavigationWorld(bounds.transform.position, balance, hazardList);
            bootstrap.Sync.InputReceived += OnRemoteInput;
            bootstrap.Clock.Ticked += OnTick;
        }

        private IReadOnlyList<LobbyPlayer> DefaultRoster()
        {
            var humans = new List<ulong> { 0 };
            humans.AddRange(bootstrap.Session.Peers.OrderBy(id => id).Take(fighterPrefabs.Length - 1));
            return Enumerable.Range(0, fighterPrefabs.Length).Select(i =>
                new LobbyPlayer(i < humans.Count ? humans[i] : (ulong)(FirstBotId + i), i, false)).ToArray();
        }

        private static float SpawnLift(GameObject prefab) => prefab.GetComponent<SphereCollider>().radius;

        private void Update()
        {
            if (bootstrap == null) return;
            if (StartWhenReady && !Started) StartMatch();
            var skippableIntro = overviewSeconds > 0f && Director?.Phase == MatchPhase.Intro;
            if (!skippableIntro && pause != null && localInput != null && localInput.MenuPressed) pause.Toggle();
            UpdateArenaCard();
            localInput?.UpdateLook();
            clientView?.Update(Time.time);
            if (clientView == null && Director != null && resolver != null && fighters.Count > 0) ShowOwnMark();
            if (Started || clientView != null) UpdateFighterCamera();
            Hud.ShowScoreboard(localInput != null && localInput.ScoreboardHeld && !survivalResult);
            foreach (var f in fighters)
            {
                if (f.Out) continue;
                var visible = Director == null || !Director.IsInvulnerable(f.Id) && !IsShielded(f.Id) || Mathf.Repeat(Time.time, 0.5f) < 0.25f;
                foreach (var renderer in f.VisibleRenderers) renderer.enabled = visible;
            }
            if (clientView != null && clientView.TryPlayingSeconds(Time.time, out var seconds))
                foreach (var h in hazardList) h.ShowAt(seconds);
            else if (Started) seconds = Director.ElapsedTicks * Time.fixedDeltaTime;
            else seconds = 0f;
            UpdateSounds();
            if (overlay != null && !survivalResult && !finalWarningShown &&
                FinalWarningDue(level, seconds, balance.TimeLimitSeconds, finalWarningSeconds))
            {
                finalWarningShown = true;
                overlay.ShowBanner($"{finalWarningSeconds:0} seconds left!", bannerSeconds);
            }
            // A tick per second through the last seconds (every level).
            var left = Mathf.CeilToInt(balance.TimeLimitSeconds - seconds);
            if (!survivalResult && sfxPlayer != null && seconds > 0f && left > 0 && left <= finalWarningSeconds && left != lastTickSecond)
            {
                lastTickSecond = left;
                sfxPlayer.PlayUi(UiCue.Tick);
            }
            // HUD for the host's local fighter (id 0); display only.
            if (overlay != null && Started && Director != null)
                overlay.ShowHud(Director.Lives(0), Director.Rule == MatchRule.Rank ? balance.Lives : 1);
            if (goldenRingMaterial != null)
            {
                var alpha = 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
                goldenRingMaterial.color = new Color(1f, 0.84f, 0.1f, alpha);
            }

        }

        private GameObject ownFall;

        private void UpdateFighterCamera()
        {
            if (cameraRig == null) return;
            var own = (ushort)networkManager.LocalClientId;
            var views = clientView != null ? clientView.Views : null;
            var ownView = views != null ? (views.TryGetValue(own, out var view) ? view : null) :
                fighters.FirstOrDefault(f => f.Id == own)?.Motor.gameObject;
            var rule = bootstrap.LobbySelection?.Rule ?? bootstrap.Settings.Rule;
            var lives = Director != null ? Director.Lives(own) : hudSnapshot?.Fighters.FirstOrDefault(f => f.Id == own).Lives ?? 0;
            // Rank: một quả ẩn để hồi sinh vẫn giữ quyền chơi và camera của mình.
            if (ownView != null && (ownView.activeSelf || (rule == MatchRule.Rank && lives > 0)))
            {
                FollowFighter(own, ownView);
                overlay?.ShowSpectating(false);
                return;
            }

            // Watch the own ring-out to the end before spectating someone else.
            if (ownFall != null && ownView != null)
            {
                FollowFighter(own, ownView);
                return;
            }

            var available = views != null
                ? views.Where(pair => pair.Value.activeSelf).OrderBy(pair => pair.Key).ToArray()
                : fighters.Where(f => !f.Out).Select(f => new KeyValuePair<ushort, GameObject>(f.Id, f.Motor.gameObject)).ToArray();
            overlay?.ShowSpectating(available.Length > 0);
            if (available.Length == 0) return;
            var current = System.Array.FindIndex(available, pair => pair.Key == cameraFighter);
            var index = current < 0 ? 0 : (current + localInput.SpectatorCycle + available.Length) % available.Length;
            var target = available[index];
            FollowFighter(target.Key, target.Value);
        }

        private void FollowFighter(ushort id, GameObject target)
        {
            if (cameraFighter == id) return;
            cameraFighter = id;
            cameraRig.Follow(target.transform);
        }

        private void FixedUpdate() => clientView?.FixedUpdate();

        // Host only: a client's commands steer only that client's own fighter.
        private void OnRemoteInput(ulong client, IReadOnlyList<InputCommand> commands)
        {
            if (disconnected.Contains(client)) return;
            if (inboxes.TryGetValue(client, out var inbox)) inbox.Offer(commands);
        }

        private void OnPeerLeft(ulong id)
        {
            if (!bootstrap.Session.CanSimulateGameplay || !disconnected.Add(id)) return;
            inboxes.Remove(id);
            var fighter = fighters.FirstOrDefault(f => f.Id == id);
            if (fighter == null) return;
            pendingDisconnects.Add(id);
            if (fighter.Out) return;
            // Đóng input/physics ngay; thứ hạng được commit cùng mọi lần rơi ở tick kế tiếp.
            fighter.Motor.enabled = false;
            var body = fighter.Motor.GetComponent<Rigidbody>(); body.linearVelocity = Vector3.zero; body.isKinematic = true;
            foreach (var collider in fighter.Motor.GetComponentsInChildren<Collider>()) collider.enabled = false;
            fighterPhysics.Remove(id);
        }

        private void OnTick(uint tick)
        {
            simulationTick = tick;
            var dt = Time.fixedDeltaTime;
            if (sessionFinished || (lanSurvival && Director.Phase == MatchPhase.Result)) return;
            if (singleRoster != null && Director.Phase == MatchPhase.Result)
            {
                StepSinglePlayerResult(dt);
                return;
            }
            foreach (var id in pendingDisconnects) Director.ReportDisconnect(id, tick);
            pendingDisconnects.Clear();
            if (Director.Phase == MatchPhase.Intro)
            {
                var overviewTicks = Mathf.RoundToInt(overviewSeconds / dt);
                if (!introStartTick.HasValue)
                {
                    introStartTick = tick;
                    if (overviewTicks > 0) localInput.ListenForIntroSkip();
                    if (arenaName != null)
                    {
                        var events = bootstrap.EventSink;
                        events.Publish(MatchEvent.Intro(events.NextEventId(), tick, overviewTicks));
                    }
                }
                var introTicks = overviewTicks > 0 ? overviewTicks : Mathf.RoundToInt(cardSeconds / dt);
                if (localInput.IntroSkipPressed || tick - introStartTick.Value >= introTicks)
                {
                    localInput.StopListeningForIntroSkip();
                    Director.FinishIntro(tick);
                }
                else Director.CompleteTick(tick);
            }
            var playing = Director.Phase == MatchPhase.Playing;
            var local = localInput.Sample();
            var sensedFighters = fighters.Select(f => new BotFighter(f.Id, f.Motor.transform.position,
                f.Motor.GetComponent<Rigidbody>().linearVelocity, !f.Out,
                f.Motor.GetComponent<Rigidbody>().mass, f.FacingYaw, f.Motor.IsDashing)).ToArray();
            var radius = bounds.OuterRadius;
            if (ringDrop != null && goTick != 0)
            {
                radius = ringDrop.RadiusAfterWarned(Director.ElapsedTicks * dt);
            }
            if (playing && navigationWorld != null && (BotNavigation == null || tick >= nextNavigationTick))
            {
                BotNavigation = navigationWorld.Capture(bounds.OuterRadius, Director.ElapsedTicks, dt);
                var fastest = bots.Values.Max(b => b.DecisionRateHz);
                var period = System.Math.Max(1d, 1d / (fastest * dt));
                if (nextNavigationTick == 0 || tick - nextNavigationTick > period) nextNavigationTick = tick;
                nextNavigationTick += period;
            }

            if (playing && goTick == 0 && spawnShieldSeconds > 0f)
                foreach (var f in fighters) Shield(f.Id);

            foreach (var f in fighters)
            {
                if (f.Out || disconnected.Contains(f.Id)) continue;
                if (lanSurvival && f.Id != 0 && f.Id < FirstBotId && !bootstrap.Session.Peers.Contains(f.Id))
                {
                    if (disconnected.Add(f.Id)) Director.ReportDisconnect(f.Id, tick);
                    continue;
                }
                // Before GO a fruit spawned against a box must not be squeezed out either.
                var shielded = spawnShieldSeconds > 0f && (!playing || IsShielded(f.Id, 1));
                f.Motor.Invulnerable = shielded || Director.IsInvulnerable(f.Id, 1);
                if (spawnShieldSeconds > 0f) SetObstacleContacts(f.Motor.GetComponent<SphereCollider>(), shielded);
                // Hazards are stationary until GO. Ignore the moving ground's predicted velocity here.
                f.Motor.UseSurfaceVelocity = playing;
                var input = f.Id == 0 ? local : inboxes.TryGetValue(f.Id, out var inbox) ? inbox.Take() : default;
                if (bots.TryGetValue(f.Id, out var brain))
                    input = brain.Step(bootstrap.Session.CanSimulateGameplay, playing, !f.Out,
                        f.Motor.IsDashing, f.Motor.DashReady, f.Motor.transform.position,
                        f.FacingYaw, bounds.transform.position, radius, sensedFighters, dt, BotNavigation,
                        balance.TimeLimitSeconds - Director.ElapsedTicks * dt, finalWarningSeconds, Director.ElapsedTicks * dt);
                // Countdown and idle slots send an empty command; motors still integrate gravity and traction.
                if (!playing || (f.Id >= FirstBotId && !bots.ContainsKey(f.Id)))
                    input = new InputCommand(input.Sequence, Vector2.zero, false, false, input.YawDegrees);
                f.FacingYaw = input.YawDegrees;
                bootstrap.TrySimulate(f.Motor, input);
                ShowDash(f, input);
            }
            resolver.Step(dt);
            if (playing)
            {
                if (goTick == 0) goTick = tick - (uint)Director.ElapsedTicks;
                foreach (var h in hazardList) h.StepOnHost(Director.ElapsedTicks + 1, tick, dt);
            }

            foreach (var f in fighters.Where(f => !f.Out))
                Director.SampleArena(f.Id, tick, f.Motor.transform.position);
            Director.CompleteTick(tick);

            foreach (var f in fighters.Where(f => !f.Out && !Director.AliveFighters.Contains(f.Id)))
            {
                f.Out = true;
                if (bots.TryGetValue(f.Id, out var eliminatedBot))
                    eliminatedBot.Step(true, playing, false, false, false, f.Motor.transform.position, 0,
                        bounds.transform.position, radius, sensedFighters, dt);
                resolver.Unregister(f.Id);
                fighterPhysics.Remove(f.Id);
                f.Motor.gameObject.SetActive(false);
            }

            Hud.SetClock(Director.ElapsedTicks * dt);
            Hud.SetRemaining(Director.AliveFighters.Count, fighters.Count);
            var localMotor = fighters[0].Motor;
            Hud.SetDash(localMotor.DashCooldownTicks * dt, localMotor.DashChargeProgress,
                balance.DashCooldownFor(localMotor.Class), localMotor.DashCharges, localMotor.Class.DashCapacity,
                localMotor.Class.HasDash);

            if (tick % snapshotEveryTicks == 0)
            {
                bootstrap.Sync.BroadcastSnapshot(Snapshot(tick));
                if (floats.Count > 0) bootstrap.Sync.BroadcastFloats(floats.Select(f => f.Pose).ToArray());
            }
        }

        private void FollowFloats(IReadOnlyList<Vector3> poses)
        {
            for (var i = 0; i < Mathf.Min(poses.Count, floats.Count); i++) floats[i].Follow(poses[i]);
        }

        private void StepSinglePlayerResult(float dt)
        {
            var local = localInput.Sample();
            foreach (var f in fighters)
            {
                if (f.Id != 0 && f.Out) continue;
                if (!f.Motor.gameObject.activeSelf)
                {
                    f.Motor.gameObject.SetActive(true);
                    f.Motor.ResetForRespawn(ResultSpawn(f));
                    resolver.Register(f.Id, f.Motor);
                }
                else if (bounds.IsRingOut(f.Motor.GetComponent<Rigidbody>().position))
                    f.Motor.ResetForRespawn(ResultSpawn(f));

                f.Motor.Invulnerable = false;
                f.Motor.UseSurfaceVelocity = false;
                var command = f.Id == 0 ? local : default;
                if (f.Id == 0) f.FacingYaw = command.YawDegrees;
                bootstrap.TrySimulate(f.Motor, command);
                ShowDash(f, command);
            }
            resolver.Step(dt);
        }

        private static void ShowDash(Fighter f, InputCommand command)
        {
            if (f.Visual == null) return;
            f.Visual.SetDashing(f.Motor.IsDashing);
            f.Visual.SetCharging(f.Motor.DashChargeProgress, command.AimYaw);
        }

        private Vector3 ResultSpawn(Fighter fighter)
        {
            var radius = fighter.Motor.GetComponent<SphereCollider>().radius;
            var lift = Vector3.up * radius;
            if (HasRespawnFloor(fighter.SpawnPosition - lift, radius)) return fighter.SpawnPosition;

            // A frozen hazard can leave the original spawn over water or a hole.
            var others = fighters.Where(other => other != fighter && !other.Out)
                .Select(other => other.Motor.transform.position).ToArray();
            if (RespawnPicker.TryPick(bounds.transform.position, bounds.OuterRadius - radius, others, null,
                out var safePosition, point => HasRespawnFloor(point, radius)))
                return safePosition + lift;
            return fighter.SpawnPosition;
        }

        public WorldSnapshot Snapshot(uint tick) => new(tick, goTick, fighters.Select(f =>
        {
            var body = f.Motor.GetComponent<Rigidbody>();
            var flags = (f.Motor.IsDashing ? FighterFlags.Dashing : 0) | (f.Motor.IsStunned ? FighterFlags.Stunned : 0)
                | (f.Out ? FighterFlags.Out : 0) | (Director.IsRespawning(f.Id) ? FighterFlags.Respawning : 0)
                | (Director.IsInvulnerable(f.Id) || IsShielded(f.Id) ? FighterFlags.Invulnerable : 0);
            var lastInput = inboxes.TryGetValue(f.Id, out var inbox) ? inbox.LastProcessed : 0u;
            return new FighterSnapshot(f.Id, f.Fruit, body.position, body.linearVelocity, (byte)Director.Lives(f.Id),
                flags, lastInput, (ushort)f.Motor.DashCooldownTicks,
                f.Motor.DashChargeProgress < 0f ? (byte)0 : (byte)(1 + Mathf.RoundToInt(f.Motor.DashChargeProgress * 254f)),
                (byte)f.Motor.DashCharges, Mark(f.Id).target, Mark(f.Id).ticks);
        }).ToArray());

        private (ushort target, ushort ticks) Mark(ulong holder) =>
            Director.Phase == MatchPhase.Playing && resolver.TryGetMark(holder, Time.fixedDeltaTime, out var target, out var ticks)
                ? ((ushort)target, (ushort)ticks) : (FighterSnapshot.NoMark, (ushort)0);

        // The host's own player sees the ring; clients draw theirs from the snapshot.
        private void ShowOwnMark()
        {
            var (targetId, ticks) = Mark(0);
            var target = fighters.FirstOrDefault(f => f.Id == targetId)?.Motor;
            if (markRing == null) markRing = MarkRing.Create(transform);
            markRing.Show(target != null ? target.transform : null,
                target != null ? target.GetComponent<SphereCollider>().radius : 0f,
                ticks, fighters[0].Motor.Class, Time.fixedDeltaTime);
        }

        private void OnContact(ulong a, ulong b)
        {
            Director.RecordTouch(a, b, simulationTick);
            Director.RecordTouch(b, a, simulationTick);
        }

        private bool TryRespawn(ulong id)
        {
            if (!bootstrap.Session.CanSimulateGameplay) return false;
            var f = fighters.FirstOrDefault(candidate => candidate.Id == id);
            if (f == null) return false;
            var sphere = f.Motor.GetComponent<SphereCollider>();
            var others = fighters.Where(other => other.Id != id && !other.Out).Select(other => other.Motor.transform.position).ToArray();
            var zones = new List<HazardZone>();
            foreach (var provider in hazardList.OfType<IHazardZones>())
                foreach (var zone in provider.ThreatenedZones(Director.ElapsedTicks, Time.fixedDeltaTime))
                    zones.Add(new HazardZone(zone.Center, zone.Radius + sphere.radius));
            foreach (var ground in hazardList.OfType<MovingGround>())
                foreach (var box in ground.Boxes)
                    zones.Add(new HazardZone(box.bounds.center, new Vector2(box.bounds.extents.x, box.bounds.extents.z).magnitude + sphere.radius));
            foreach (var pusher in hazardList.OfType<PusherBlocks>())
                foreach (var box in pusher.GetComponentsInChildren<BoxCollider>())
                    zones.Add(new HazardZone(box.bounds.center, new Vector2(box.bounds.extents.x, box.bounds.extents.z).magnitude + sphere.radius));
            var floorRadius = ringDrop != null
                ? ringDrop.RadiusAfterWarned(Director.ElapsedTicks * Time.fixedDeltaTime) : bounds.OuterRadius;
            var safeRadius = RespawnPicker.SafeRadius(floorRadius, Director.ElapsedTicks, balance, Time.fixedDeltaTime, false);
            if (!RespawnPicker.TryPick(bounds.transform.position, safeRadius, others, zones, out var position,
                point => HasRespawnFloor(point, sphere.radius),
                // A shrunk floor can lie wholly inside hazard zones: respawn on time at the least threatened point,
                // covered by the respawn invulnerability, rather than wait.
                allowThreatened: level != 1)) return false;
            f.Motor.ResetForRespawn(position + Vector3.up * sphere.radius);
            // Input queued while knocked out is stale.
            if (inboxes.TryGetValue(f.Id, out var inbox))
                while (inbox.Pending > 0) inbox.Take();
            f.Motor.Invulnerable = true;
            if (spawnShieldSeconds > 0f) Shield(f.Id);
            f.Motor.gameObject.SetActive(true);
            f.Out = false;
            resolver.Register(f.Id, f.Motor);
            fighterPhysics.Add(f.Id, f.Motor);
            return true;
        }

        private static bool HasRespawnFloor(Vector3 point, float fighterRadius)
        {
            var floorMask = UnityEngine.Physics.DefaultRaycastLayers & ~(1 << CollisionResolver.FighterLayer);
            var probeHeight = fighterRadius + 0.1f;
            return UnityEngine.Physics.Raycast(point + Vector3.up * probeHeight, Vector3.down, out var hit,
                2f * probeHeight, floorMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.5f;
        }

        private void RefreshClientHud(WorldSnapshot snapshot)
        {
            if (bootstrap.Session.State != SessionState.Joined) return;
            HearClientBumps(snapshot);
            hudSnapshot = snapshot;
            Hud.SetClock(snapshot.GoTick == 0 ? 0 : (snapshot.HostTick - snapshot.GoTick) / balance.FixedStepHz);
            Hud.SetRemaining(snapshot.Fighters.Count(f => (f.Flags & FighterFlags.Out) == 0), snapshot.Fighters.Count);
            var rule = bootstrap.LobbySelection?.Rule ?? bootstrap.Settings.Rule;
            foreach (var f in snapshot.Fighters)
            {
                if (f.Id == (ushort)networkManager.LocalClientId)
                {
                    var fighterClass = f.Fruit < fighterPrefabs.Length
                        ? fighterPrefabs[f.Fruit].GetComponent<PlayerMotor>().Class : null;
                    Hud.SetDash(f.DashCooldownTicks / balance.FixedStepHz,
                        f.DashCharge == 0 ? -1f : (f.DashCharge - 1) / 254f,
                        balance.DashCooldownFor(fighterClass), f.DashCharges, fighterClass?.DashCapacity ?? 1,
                        fighterClass?.HasDash ?? true);
                    overlay?.ShowHud(f.Lives, rule == MatchRule.Rank && !lanSurvival ? balance.Lives : 1);
                }
            }
            // Điểm/hạng cập nhật từ reliable event; ViewSpawned cập nhật tên/màu khi có avatar.
        }

        // A client gets no hit event, so bumps are read from the snapshots it already receives.
        private void HearClientBumps(WorldSnapshot snapshot)
        {
            var before = heardSnapshot;
            heardSnapshot = snapshot;
            if (sfxPlayer == null || audioProfile == null || before == null) return;
            const FighterFlags gone = FighterFlags.Out | FighterFlags.Respawning;
            foreach (var f in snapshot.Fighters)
            {
                var old = before.Fighters.FirstOrDefault(o => o.Id == f.Id);
                if (f.Fruit >= fighterPrefabs.Length || old.Id != f.Id || ((f.Flags | old.Flags) & gone) != 0) continue;
                var own = fighterPrefabs[f.Fruit].GetComponent<PlayerMotor>().Class;
                foreach (var other in snapshot.Fighters)
                {
                    if (other.Id == f.Id || other.Fruit >= fighterPrefabs.Length || (other.Flags & gone) != 0) continue;
                    var reach = (own.Radius + fighterPrefabs[other.Fruit].GetComponent<PlayerMotor>().Class.Radius) *
                        fighterVisualScale + audioProfile.ClientBumpReach;
                    var impulse = AudioCues.BumpImpulse(f.Position, old.Velocity, f.Velocity, own.Mass,
                        other.Position, reach, audioProfile.ClientBumpMinImpulse);
                    if (impulse <= 0f) continue;
                    sfxPlayer.PlayHit(impulse, f.Position);
                    if (effects != null)
                        effects.Hit(impulse, (f.Position + other.Position) * 0.5f, f.Id == (ushort)networkManager.LocalClientId || other.Id == (ushort)networkManager.LocalClientId);
                    break;
                }
            }
        }

        private void OnHit(FighterHit hit)
        {
            Director.RecordBump(hit.OtherId, hit.Impulse);
            foreach (var f in fighters)
                if ((f.Id == hit.ReceiverId || f.Id == hit.OtherId) && f.Visual != null) f.Visual.PlaySquash();
            if (hit.ReceiverId == 0 && cameraRig != null) cameraRig.Shake(hit.Impulse);
            var receiver = fighters.FirstOrDefault(f => f.Id == hit.ReceiverId);
            if (sfxPlayer != null && receiver != null) sfxPlayer.PlayHit(hit.Impulse, receiver.Motor.transform.position);
            if (effects != null && receiver != null)
                effects.Hit(hit.Impulse, (receiver.Motor.transform.position + FighterPosition(hit.OtherId)) * 0.5f, hit.ReceiverId == 0 || hit.OtherId == 0);
            if ((hit.ReceiverId == 0 || hit.OtherId == 0) && hit.Impulse >= balance.HitThreshold) StartCoroutine(HitStop());
        }

        private void OnMatchEvent(MatchEvent e)
        {
            if (e.Kind == MatchEventKind.Respawn) Sound(Sfx.Respawn, LocalFighterPosition());
            if (effects != null && e.Kind == MatchEventKind.Respawn) effects.Respawn(FighterPosition(e.FighterId));
            if (effects != null && e.Kind == MatchEventKind.MatchResult) effects.Win(LocalFighterPosition());
            if (e.Kind == MatchEventKind.RingOut) SplashFighter((ushort)e.FighterId);
            if (sfxPlayer != null)
            {
                if (e.Kind == MatchEventKind.Countdown) sfxPlayer.PlayUi(e.Value == 0 ? UiCue.Go : UiCue.Tick);
                if (e.Kind == MatchEventKind.MatchResult)
                {
                    sfxPlayer.DuckMusic();
                    Sound(Sfx.Win, cameraRig != null ? cameraRig.transform.position : Vector3.zero);
                }
                if (e.Kind == MatchEventKind.SessionResult) sfxPlayer.PlayMusic(Music.Winner);
            }
            if (e.Kind == MatchEventKind.Scoreboard || e.Kind == MatchEventKind.MatchResult || e.Kind == MatchEventKind.SessionResult)
            {
                confirmedBoard = e.Standings;
                RefreshBoard();
            }
            if (e.Kind == MatchEventKind.MatchResult || e.Kind == MatchEventKind.SessionResult)
            {
                Hud.ShowScoreboard(false);
                Hud.SetVisible(false);
                // The simulation may stop here, mid-charge.
                foreach (var f in fighters) if (f.Visual != null) f.Visual.SetCharging(-1f);
            }
            if (overlay == null) return;
            if (e.Kind == MatchEventKind.Elimination && e.FighterId == 0 && singleRoster != null &&
                Director?.Rule == MatchRule.Survival && retryNow != null)
            {
                earlyRetryOffered = true;
                UpdateInputMode();
                overlay.OfferResultAction("Retry", retryNow);
            }
            if (e.Kind == MatchEventKind.Intro)
                PresentIntro(e.Value * Time.fixedDeltaTime);
            if (e.Kind == MatchEventKind.Countdown)
            {
                cardShowAt = float.PositiveInfinity;
                overlay.HideCard();
                cameraRig?.StopOverview();
                overlay.ShowSkipHint(false);
                if (overviewPlaying)
                {
                    overviewPlaying = false;
                    UpdateInputMode();
                }
                overlay.ShowBanner(e.Value == 0 ? "GO!" : e.Value.ToString(), 1f);
            }
            if (e.Kind == MatchEventKind.MatchResult)
            {
                var own = networkManager.LocalClientId;
                var fruit = FighterFruit(own);
                var model = e.Standings.Any(s => s.FighterId == own) && fruit >= 0 && fruit < fighterPrefabs.Length
                    ? fighterPrefabs[fruit].transform.Find("Visual/Body/Model") : null;
                overlay.ShowResult(e.Standings, FighterLabel, FighterFruit, level, own, model != null ? model.gameObject : null, ActiveRule);
                // The result page covers the arena on every peer: free the cursor for NEXT and Home.
                survivalResult = true;
                earlyRetryOffered = false;
                UpdateInputMode();
                if (singleRoster == null && !lanSurvival) overlay.OfferResultAction("Next", leaveCompletedSession);
            }
            if (e.Kind != MatchEventKind.SessionResult && (!lanSurvival || e.Kind != MatchEventKind.MatchResult)) return;

            survivalResult = true;
            UpdateInputMode();
            if (e.Kind == MatchEventKind.SessionResult)
            {
                sessionFinished = true;
                overlay.ShowSessionResult(e.Standings, FighterLabel, FighterFruit, ActiveRule);
                overlay.OfferResultAction("Next", leaveCompletedSession);
            }
        }

        // Host fighters carry their own velocity; client views take it from the newest snapshot.
        private void SplashFighter(ushort id)
        {
            var fighter = fighters.FirstOrDefault(f => f.Id == id);
            var view = fighter?.Motor.gameObject;
            var velocity = fighter != null ? fighter.Motor.GetComponent<Rigidbody>().linearVelocity : Vector3.zero;
            if (fighter == null)
            {
                if (clientView == null || !clientView.Views.TryGetValue(id, out view)) return;
                velocity = clientView.Buffer.Newest?.Fighters.FirstOrDefault(f => f.Id == id).Velocity ?? Vector3.zero;
            }
            var visual = view.GetComponentInChildren<RollVisual>(true);
            // The body copy falls on every level. Over water the splash sounds on contact; elsewhere, now.
            GameObject fall = null;
            if (visual == null || !WaterSplash.Spawn(visual.Body, velocity, balance.Gravity, sfxPlayer, balance.KillPlaneY, out fall))
                Sound(Sfx.FallOff, view.transform.position);
            if (id == (ushort)networkManager.LocalClientId) ownFall = fall;
        }

        private MatchRule ActiveRule => bootstrap.LobbySelection?.Rule ?? bootstrap.Settings.Rule;

        private void RefreshBoard()
        {
            if (confirmedBoard.Count == 0) return;
            Hud.SetStandings(confirmedBoard, FighterLabel, id => FruitColor(FighterFruit(id)), ActiveRule, level,
                bootstrap.LobbySelection?.FinalLevel ?? SinglePlayerRun.FinalLevel, networkManager.LocalClientId);
        }

        private Color FruitColor(int fruit)
        {
            var definition = fruit >= 0 && fruit < fighterPrefabs.Length
                ? fighterPrefabs[fruit].GetComponent<FighterProfileApplier>()?.Fruit : null;
            return definition != null ? definition.Color : Color.white;
        }

        private int FighterFruit(ulong id)
        {
            if (lanSurvival && bootstrap.LobbySelection != null)
                foreach (var player in bootstrap.LobbySelection.Players)
                    if (player.Id == id) return player.Fruit;
            var hostFighter = fighters.FirstOrDefault(f => f.Id == id);
            if (hostFighter != null) return hostFighter.Fruit;
            if (clientView?.Buffer.Newest != null)
                foreach (var row in clientView.Buffer.Newest.Fighters)
                    if (row.Id == id) return row.Fruit;
            return (int)(id % 6);
        }

        private string FighterLabel(ulong id)
        {
            if (lanSurvival && bootstrap.LobbySelection != null)
                foreach (var player in bootstrap.LobbySelection.Players)
                    if (player.Id == id) return fighterPrefabs[player.Fruit].name;
            var hostFighter = fighters.FirstOrDefault(f => f.Id == id);
            if (hostFighter != null) return fighterPrefabs[hostFighter.Fruit].name;
            if (clientView != null && clientView.Views.TryGetValue((ushort)id, out var view) && view != null)
                return view.name.Replace("(Clone)", "");
            return $"Fruit {id}";
        }

        private void PlayHazardSound(HazardEvent e)
        {
            switch (e.Kind)
            {
                case HazardEventKind.RingDropWarning: Sound(Sfx.RingWarning, LocalFighterPosition()); break;
                case HazardEventKind.PusherDeparture: Sound(Sfx.PusherHorn, LocalFighterPosition()); break;
                case HazardEventKind.IceTileWarning: Sound(Sfx.IceCrack, LocalFighterPosition()); break;
                case HazardEventKind.CannonAim:
                case HazardEventKind.CannonFire:
                    foreach (var c in hazardList.OfType<Cannons>())
                    {
                        if (e.Index < 0 || e.Index >= c.Count) continue;
                        var muzzle = c.Muzzle(e.Index);
                        if (e.Kind == HazardEventKind.CannonAim)
                            Sound(Sfx.CannonCharge, muzzle);
                        else if (c.Kind(e.Index) == CannonKind.Air)
                            Sound(Sfx.Gust, muzzle);
                        else
                        {
                            Sound(Sfx.Cannon, muzzle);
                            sfxPlayer?.Play(Sfx.FireFlight, muzzle, 0.55f);
                        }
                    }
                    break;
                case HazardEventKind.OverdriveStart:
                    Sound(Sfx.Overdrive, LocalFighterPosition());
                    break;
            }
        }

        private void OnBandFallShown(int band) => Sound(Sfx.RingDrop, LocalFighterPosition());

        private Vector3 LocalFighterPosition()
        {
            if (clientView != null)
                return clientView.Views.TryGetValue((ushort)networkManager.LocalClientId, out var v) && v != null
                    ? v.transform.position : Vector3.zero;
            return fighters.Count > 0 ? fighters[0].Motor.transform.position : Vector3.zero;
        }

        // Every peer: whoosh when an H07 box comes within 2 m of the own fruit.
        private void UpdateSounds()
        {
            if (sfxPlayer == null) return;
            var me = LocalFighterPosition();
            var playing = Time.timeScale > 0f && (Director?.Phase == MatchPhase.Playing ||
                (clientView?.Buffer.Newest is { GoTick: > 0 } && !bootstrap.MatchState.HasResult && !survivalResult));
            sfxPlayer.SetAmbience(Ambience.Turntable, playing && level == 2, 0.45f);
            Vector3? patch = null;
            if (playing)
            {
                foreach (var cannon in hazardList.OfType<Cannons>())
                    if (cannon.TryGetBurningPatch(me, out var at) &&
                        (!patch.HasValue || (at - me).sqrMagnitude < (patch.Value - me).sqrMagnitude))
                        patch = at;
            }
            sfxPlayer.SetAmbience(Ambience.FirePatch, patch.HasValue, 0.60f, patch);
            UpdateMovementAudio(playing);

            foreach (var ground in hazardList.OfType<MovingGround>())
                foreach (var box in ground.Boxes)
                {
                    var near = Vector3.Distance(box.transform.position, me) <= audioWhoosh;
                    if (near && nearBoxes.Add(box)) Sound(Sfx.ObstacleWhoosh, box.transform.position);
                    else if (!near) nearBoxes.Remove(box);
                }
        }

        private void UpdateMovementAudio(bool playing)
        {
            const float minMoveSpeed = 0.75f;
            const float fullSlideVolumeSpeed = 6f;
            const float groundTolerance = 0.12f;
            var floorMask = UnityEngine.Physics.DefaultRaycastLayers & ~(1 << CollisionResolver.FighterLayer);
            if (!playing || audioProfile == null || !TryLocalAudioBody(out var position, out var velocity, out var radius) ||
                Mathf.Abs(velocity.y) > minMoveSpeed ||
                !UnityEngine.Physics.Raycast(position, Vector3.down, out var hit, radius + groundTolerance,
                    floorMask, QueryTriggerInteraction.Ignore))
            {
                stepDistance = 0f;
                sfxPlayer.SetAmbience(Ambience.IceSlide, false, 0f);
                return;
            }

            var surface = hit.collider.GetComponentInParent<ISurfaceMotion>();
            if (surface != null) velocity -= surface.VelocityAt(hit.point);
            var speed = new Vector2(velocity.x, velocity.z).magnitude;
            var onIce = level == 4 && hit.collider.GetComponentInParent<IceTiles>() != null;
            var sliding = onIce && speed >= minMoveSpeed;
            sfxPlayer.SetAmbience(Ambience.IceSlide, sliding,
                Mathf.Lerp(0.20f, 0.65f, Mathf.InverseLerp(minMoveSpeed, fullSlideVolumeSpeed, speed)), position);
            if (onIce || speed < minMoveSpeed)
            {
                stepDistance = 0f;
                return;
            }

            stepDistance += speed * Time.deltaTime;
            var stride = audioProfile.StepStride;
            if (stride <= 0f || stepDistance < stride) return;
            stepDistance %= stride;
            Sound(Sfx.Step, position);
        }

        private bool TryLocalAudioBody(out Vector3 position, out Vector3 velocity, out float radius)
        {
            position = velocity = default;
            radius = 0f;
            var own = networkManager.LocalClientId;
            if (clientView != null)
            {
                if (!clientView.Views.TryGetValue((ushort)own, out var avatar) || !avatar.activeSelf ||
                    !clientView.Buffer.TrySample((ushort)own, Time.time, out position, out var snapshot) ||
                    (snapshot.Flags & (FighterFlags.Out | FighterFlags.Respawning)) != 0) return false;
                velocity = snapshot.Velocity;
                radius = avatar.GetComponent<SphereCollider>().radius;
            }
            else
            {
                var fighter = fighters.FirstOrDefault(f => f.Id == own && !f.Out);
                if (fighter == null || !fighter.Motor.Grounded || Director.IsRespawning(fighter.Id)) return false;
                position = fighter.Motor.transform.position;
                velocity = fighter.Motor.GetComponent<Rigidbody>().linearVelocity;
                radius = fighter.Motor.GetComponent<SphereCollider>().radius;
            }
            return true;
        }

        private float audioWhoosh;

        public void ConfigureFeedback(float hitStopSeconds, float whooshDistance)
        {
            setupHitStopSeconds = hitStopSeconds;
            audioWhoosh = whooshDistance;
        }

        private void OnHazard(HazardEvent e)
        {
            if ((e.Kind == HazardEventKind.IceTileWarning || e.Kind == HazardEventKind.IceTileFading ||
                e.Kind == HazardEventKind.IceTileSolid) && clientView?.Buffer.Newest is { GoTick: > 0 } iceGo)
                foreach (var ice in hazardList.OfType<IceTiles>())
                    ice.ApplyEvent(e, (e.HostTick - iceGo.GoTick) * Time.fixedDeltaTime);
            // Clients replay pusher departures from the host tick they were scheduled for.
            if (e.Kind == HazardEventKind.PusherDeparture && clientView?.Buffer.Newest is { GoTick: > 0 } newest)
                foreach (var p in hazardList.OfType<PusherBlocks>())
                    p.ApplyDeparture(e.Index, (int)(e.HostTick - newest.GoTick));
            if (e.Kind == HazardEventKind.CannonAim && clientView?.Buffer.Newest is { GoTick: > 0 } go)
                foreach (var c in hazardList.OfType<Cannons>())
                    c.ApplyAim(e.Index, e.Aim, (int)(e.HostTick - go.GoTick));
            PlayHazardSound(e);
            if (e.Kind == HazardEventKind.OverdriveStart)
            {
                if (overlay != null) overlay.ShowBanner("OVERDRIVE!", bannerSeconds);
                return;
            }
            if (e.Kind == HazardEventKind.GoldenCentreRing)
            {
                ShowGoldenCentreRing();
                return;
            }
            if (e.Kind != HazardEventKind.RingDropWarning || ringDrop == null) return;
            // B07 on L1: one banner per flood, under the clock.
            if (overlay != null) overlay.ShowBanner($"{(ringDrop.WaterSurface != null ? "Flood" : "Ring falls")} in {balance.RingDropWarningSeconds:0} s!", bannerSeconds);
            // A client hears the event one trip late: start the telegraph as far in as the host time it renders.
            var elapsed = clientView?.Buffer.Newest != null
                ? RingDrop.TelegraphElapsed(e.HostTick, balance.RingDropWarningSeconds,
                    clientView.Buffer.RenderTime(Time.time), Time.fixedDeltaTime)
                : 0f;
            ringDrop.BeginWarning(e.Index, elapsed);
        }

        private void ShowGoldenCentreRing()
        {
            if (goldenRingObject != null) { goldenRingObject.SetActive(true); return; }
            var radius = balance != null ? balance.GoldenCentreRingRadius : 2.5f;
            var center = bounds != null ? bounds.transform.position : Vector3.zero;
            goldenRingObject = new GameObject("Golden Centre Ring", typeof(MeshFilter), typeof(MeshRenderer));
            goldenRingObject.transform.position = center + Vector3.up * 0.03f;
            goldenRingObject.GetComponent<MeshFilter>().sharedMesh = AnnulusMesh.Build(Mathf.Max(0.1f, radius - 0.18f), radius, 64);
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                goldenRingMaterial = new Material(shader) { color = new Color(1f, 0.84f, 0.1f, 0.85f) };
                goldenRingObject.GetComponent<MeshRenderer>().sharedMaterial = goldenRingMaterial;
            }
        }

        private void OnDestroy()
        {
            if (ringDrop != null) ringDrop.BandFallShown -= OnBandFallShown;
            if (goldenRingMaterial != null) Destroy(goldenRingMaterial);
            if (goldenRingObject != null) Destroy(goldenRingObject);
            if (bootstrap != null)
            {
                bootstrap.Session.StateChanged -= OnSessionState;
                bootstrap.Settings.Changed -= ApplySettings;
                bootstrap.Clock.Ticked -= OnTick;
                bootstrap.Events.HazardRaised -= OnHazard;
                bootstrap.Events.MatchRaised -= OnMatchEvent;
                bootstrap.Sync.InputReceived -= OnRemoteInput;
                bootstrap.Session.PeerLeft -= OnPeerLeft;
                bootstrap.Sync.SnapshotReceived -= RefreshClientHud;
                bootstrap.Sync.FloatsReceived -= FollowFloats;
            }
            if (pausesGame) Time.timeScale = 1f;
            clientView?.Dispose();
            localInput?.Dispose();
            Director?.Dispose();
        }
    }
}
