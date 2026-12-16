#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SquishyBump.App;
using SquishyBump.Match;
using SquishyBump.Presentation;
using SquishyBump.UI.Menus;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CoreSession = SquishyBump.Core.SessionState;

namespace SquishyBump.Tests.PlayMode
{
    /// <summary>SB-31: Boot → main menu → Single Player on L1 → Esc pause → leave to the menu.</summary>
    public sealed class MenuFlowTests
    {
        const string Root = "Assets/_Project";
        GameplayBootstrap app;
        GameplayBootstrap host;
        GameplayBootstrap remainingClient;

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.timeScale = 1f;
            if (host != null)
                Object.Destroy(host.gameObject);
            if (remainingClient != null)
                Object.Destroy(remainingClient.gameObject);
            if (app != null)
            {
                app.Session.Leave();
                Object.Destroy(app.gameObject);
            }
            // Never leave a level floor loaded under later tests.
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/MainMenu.unity", LoadSceneMode.Single);
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float seconds = 10f)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }

        [UnityTest]
        public IEnumerator Menu_SinglePlayer_PauseAndLeave()
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            // Bootstraps of earlier tests may survive (NGO keeps NetworkManager across loads): take Boot's own.
            app = System.Linq.Enumerable.First(Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None),
                b => b.gameObject.scene.name == "DontDestroyOnLoad" && b.Launcher != null);
            // Never write the player's real save from a test.
            app.Store = new LocalSave(System.IO.Path.Combine(Application.temporaryCachePath, "sb-tests"));
            // Bài này kiểm tra menu/pause; tutorial có bộ kiểm thử riêng.
            app.Saved.TutorialCompleted = true;
            Assert.That(app.Launcher, Is.Not.Null, "Boot carries the match setup");

            SceneManager.LoadScene($"{Root}/Scenes/MainMenu.unity", LoadSceneMode.Single);
            yield return WaitFor(() => app.Launcher.Menu != null);
            var menu = app.Launcher.Menu;
            Assert.That(menu.CurrentPage, Is.EqualTo("Main"));
            foreach (var page in new[] { "Single Player", "Multiplayer", "Settings", "Credits", "Main" })
            {
                menu.ShowPage(page);
                Assert.That(menu.CurrentPage, Is.EqualTo(page));
            }

            // Single đi qua lobby rồi bắt đầu L1, không có đường chọn tắt L2–L5.
            menu.ShowPage("Single Player");
            var picks = menu.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Select(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text).ToArray();
            Assert.That(picks, Does.Contain("Enter Lobby"));
            Assert.That(picks.Any(t => t.StartsWith("L2")), Is.False);

            app.Launcher.EnterSinglePlayerLobby();
            yield return WaitFor(() => app.Launcher.Lobby != null && app.Launcher.Lobby.Coordinator != null && app.Launcher.Lobby.Motors.Count == 1);
            var lobby = app.Launcher.Lobby;
            var layout = SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == "Store aisle").transform;
            // Fully zoomed out, the purple walls and ceiling pull the camera in; only the glass front (-Z) lets it out.
            var lobbyRig = Object.FindAnyObjectByType<CameraRig>();
            var view = SceneManager.GetActiveScene().GetRootGameObjects().Select(g => g.GetComponent<Camera>()).First(c => c != null);
            var floor = layout.Find("Floor").GetComponent<Collider>().bounds;
            var top = layout.Find("Colliders/Wall back").GetComponent<Collider>().bounds.max.y;
            var walls = GameObject.Find("Camera walls").transform;
            var left = walls.Find("Left").GetComponent<Collider>().bounds.max.x;
            var right = walls.Find("Right").GetComponent<Collider>().bounds.min.x;
            var back = walls.Find("Back").GetComponent<Collider>().bounds.min.z;
            var sensitivity = UnityEditor.AssetDatabase.LoadAssetAtPath<PresentationProfile>(
                $"{Root}/Data/Presentation/PresentationProfile.asset").LookSensitivity * lobbyRig.SensitivityScale;
            lobby.Motors[0].GetComponent<Rigidbody>().position = floor.center + Vector3.up;
            lobbyRig.Zoom(-100f);
            var wentOutFront = false;
            foreach (var pitchPush in new[] { 10000f, -10000f })
                for (var step = 0; step < 12; step++)
                {
                    lobbyRig.Orbit(new Vector2(30f / sensitivity, pitchPush));
                    yield return null;
                    yield return null;
                    var eye = view.transform.position;
                    if (eye.z < floor.min.z) { wentOutFront = true; continue; }
                    Assert.That(eye.x, Is.InRange(left, right), $"camera through a side wall at {eye}");
                    Assert.That(eye.z, Is.LessThanOrEqualTo(back), $"camera through the back wall at {eye}");
                    Assert.That(eye.y, Is.LessThanOrEqualTo(top), $"camera above the walls at {eye}");
                }
            Assert.That(wentOutFront, Is.True, "the glass front lets the camera leave the room");
            Assert.That(lobbyRig.Distance, Is.GreaterThan(30f), "lobby zoom-out reaches past the global limit to frame the machine");
            lobbyRig.Zoom(100f);
            lobby.Motors[0].GetComponent<Rigidbody>().position = layout.Find("Fruit stands/Stand 1/Pick volume").GetComponent<BoxCollider>().bounds.center;
            yield return WaitFor(() => lobby.Coordinator.State.Players[0].Fruit == 0);
            lobby.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text == "Start").onClick.Invoke();
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Assert.That(app.Launcher.Overlay.CardVisible, Is.False, "overview plays before the card");
            Assert.That(match.Director.Phase, Is.EqualTo(MatchPhase.Intro), "countdown waits for the card");
            yield return WaitFor(() => app.Launcher.Overlay.CardVisible, 8f);
            yield return WaitFor(() => match.Director.Phase != MatchPhase.Intro, 8f);
            Assert.That(match.Started, Is.True, "L1 match started from the menu");
            Assert.That(app.Session.State, Is.EqualTo(CoreSession.Hosting));
            Assert.That(match.Director.Phase, Is.Not.EqualTo(MatchPhase.Intro));

            var rig = Object.FindAnyObjectByType<CameraRig>();
            app.Settings.ScreenShake = false;
            app.Settings.CameraDistance = 1.5f;
            app.Settings.NotifyChanged();
            Assert.That(rig.ShakeEnabled, Is.False);
            Assert.That(rig.Distance, Is.EqualTo(15.525f).Within(1e-4f));

            var pause = app.Launcher.Pause;
            pause.Toggle();
            Assert.That(pause.IsOpen && Time.timeScale == 0f, "Esc pauses Single Player");
            pause.Toggle();
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            app.Launcher.LeaveToMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().path.EndsWith("MainMenu.unity") && app.Launcher.Menu != null
                && app.Launcher.Menu != menu);
            Assert.That(SceneManager.GetActiveScene().path, Does.EndWith("MainMenu.unity"));
            yield return WaitFor(() => app.Session.State == CoreSession.Idle, 3f);
            Assert.That(app.Session.State, Is.EqualTo(CoreSession.Idle));
        }

        [UnityTest]
        public IEnumerator LanHostLeaves_ClientInLevelReturnsToMenuWithHostLostMessage()
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).First(b => b.Launcher != null);
            app.Store = null;
            host = new GameObject("Test LAN host").AddComponent<GameplayBootstrap>();
            // The loopback peers share Unity's scene list in this process.
            foreach (var peer in new[] { app, host })
            {
                var config = peer.GetComponent<NetworkManager>().NetworkConfig;
                config.EnableSceneManagement = false;
                config.ForceSamePrefabs = false;
            }
            Assert.That(host.Session.Host(Core.SessionMode.Lan), Is.True);
            Assert.That(app.Launcher.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => app.Session.State == CoreSession.Joined, 7f);
            Assert.That(app.Session.State, Is.EqualTo(CoreSession.Joined));

            app.Launcher.LoadLevel(1);
            yield return WaitFor(() => app.Launcher.Match != null);
            Assert.That(SceneManager.GetActiveScene().path, Does.EndWith("/L1.unity"));

            host.Session.Leave();
            yield return WaitFor(() => app.Launcher.Menu != null, 3f);
            Assert.That(app.Session.State, Is.EqualTo(CoreSession.Idle));
            Assert.That(app.Session.LastEndReason, Is.EqualTo(Core.SessionEndReason.HostLost));
            Assert.That(SceneManager.GetActiveScene().path, Does.EndWith("/MainMenu.unity"));
            Assert.That(app.Launcher.Menu.CurrentPage, Is.EqualTo("Multiplayer"));
            yield return null;
            Assert.That(app.Launcher.Menu.GetComponentsInChildren<UnityEngine.UI.Text>().Select(label => label.text),
                Does.Contain(MainMenu.ErrorText(Core.SessionEndReason.HostLost)));
        }

        [UnityTest]
        public IEnumerator T11_ClientLeaves_RemoteInputStopsAndLobbyReopensAdmission()
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).First(b => b.Launcher != null);
            app.Store = null;
            host = new GameObject("SB30 test client").AddComponent<GameplayBootstrap>();
            foreach (var peer in new[] { app, host })
            {
                peer.GetComponent<NetworkManager>().NetworkConfig.EnableSceneManagement = false;
                peer.GetComponent<NetworkManager>().NetworkConfig.ForceSamePrefabs = false;
            }
            Assert.That(app.Session.Host(Core.SessionMode.Lan), Is.True);
            Assert.That(host.Session.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => host.Session.State == CoreSession.Joined, 7);
            Assert.That(host.Session.State, Is.EqualTo(CoreSession.Joined));
            var remoteId = app.Session.Peers.Single();
            app.Launcher.LoadLevel(1);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Assert.That(app.AcceptingPlayers, Is.False);
            yield return WaitFor(() => match.Director.Phase == MatchPhase.Playing, 8);
            var remote = match.Fighters.Single(f => f.Id == remoteId);
            var initialZ = remote.Motor.transform.position.z;
            host.Sync.SendInput(new[] {
                new Core.InputCommand(1, Vector2.up, false, false, 0),
                new Core.InputCommand(2, Vector2.up, false, false, 0),
                new Core.InputCommand(3, Vector2.up, false, false, 0) });
            yield return WaitFor(() => remote.Motor.transform.position.z > initialZ + 0.01f);
            uint? eventTick = null;
            app.Events.MatchRaised += e =>
            { if (e.Kind == Core.MatchEventKind.Elimination && e.FighterId == remoteId) eventTick = e.HostTick; };
            host.Session.Leave();
            yield return WaitFor(() => match.Director.DisconnectedAt(remoteId).HasValue);
            Assert.That(eventTick, Is.EqualTo(match.Director.DisconnectedAt(remoteId)));
            Assert.That(match.Director.AliveFighters, Has.No.Member(remoteId));
            Assert.That(remote.Out, Is.True); Assert.That(remote.Motor.enabled, Is.False);
            Assert.That(remote.Motor.GetComponent<Rigidbody>().isKinematic, Is.True);
            var stopped = remote.Motor.transform.position;
            for (var i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Assert.That(Vector3.Distance(stopped, remote.Motor.transform.position), Is.LessThan(0.001f));
            Assert.That(match.Director.Phase, Is.EqualTo(MatchPhase.Playing), "Các slot còn lại tiếp tục trận.");
            // Luồng kết quả→lobby tự động còn thuộc session flow; kiểm tra điểm vào scene mở lại admission.
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Lobby.unity", LoadSceneMode.Single);
            Assert.That(app.AcceptingPlayers, Is.True);
            yield return WaitFor(() => host.Session.State == CoreSession.Idle);
            Assert.That(host.Session.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => host.Session.State == CoreSession.Joined, 7);
            Assert.That(host.Session.State, Is.EqualTo(CoreSession.Joined));
        }

        [UnityTest]
        public IEnumerator T11_RankClientLeaves_KeepsPlacementAndPointsAndCanRejoinLobby()
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            app = Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None).Single(b => b.Launcher != null);
            app.Store = null;
            host = new GameObject("T11 departing Rank client").AddComponent<GameplayBootstrap>();
            remainingClient = new GameObject("T11 remaining Rank client").AddComponent<GameplayBootstrap>();
            foreach (var peer in new[] { app, host, remainingClient })
            {
                Object.DontDestroyOnLoad(peer.gameObject);
                var config = peer.GetComponent<NetworkManager>().NetworkConfig;
                config.EnableSceneManagement = false;
                config.ForceSamePrefabs = false;
            }

            Assert.That(app.Session.Host(Core.SessionMode.Lan), Is.True);
            Assert.That(host.Session.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => host.Session.State == CoreSession.Joined && app.Session.Peers.Count == 1);
            Assert.That(host.Session.State, Is.EqualTo(CoreSession.Joined));
            var departingId = app.Session.Peers.Single();
            Assert.That(remainingClient.Session.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => remainingClient.Session.State == CoreSession.Joined && app.Session.Peers.Count == 2);
            Assert.That(remainingClient.Session.State, Is.EqualTo(CoreSession.Joined));
            var remainingId = app.Session.Peers.Single(id => id != departingId);
            app.SetLobbySelection(new Core.LobbyState(1, Core.MatchRule.Rank, 5, 0, true,
                new[] { new Core.LobbyPlayer(0, 0, true), new Core.LobbyPlayer(departingId, 1, true),
                    new Core.LobbyPlayer(remainingId, 2, true) }));
            app.Launcher.LoadLevel(1);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);
            var match = app.Launcher.Match;
            Assert.That(match, Is.Not.Null);
            Assert.That(match.Started, Is.True);
            var director = match.Director;
            Assert.That(director.Rule, Is.EqualTo(Core.MatchRule.Rank));
            Assert.That(app.AcceptingPlayers, Is.False);
            yield return WaitFor(() => director.Phase == MatchPhase.Playing);
            Assert.That(director.Phase, Is.EqualTo(MatchPhase.Playing));

            // Seed a scored ring-out through the host rules before the transport disconnect.
            director.RecordTouch(remainingId, departingId, app.Tick + 1);
            director.ReportRingOut(remainingId, app.Tick + 1);
            yield return WaitFor(() => director.Scores.Points(departingId) > 0);
            var points = director.Scores.Points(departingId);
            Assert.That(points, Is.GreaterThan(0));
            yield return WaitFor(() => director.AliveFighters.Contains(remainingId));
            Assert.That(director.AliveFighters, Has.Member(remainingId));

            var events = new System.Collections.Generic.List<Core.MatchEvent>();
            app.Events.MatchRaised += events.Add;
            uint? expectedTick = null;
            app.Session.PeerLeft += id => { if (id == departingId) expectedTick = app.Tick + 1; };
            host.Session.Leave();
            yield return WaitFor(() => director.DisconnectedAt(departingId).HasValue);
            Assert.That(expectedTick, Is.Not.Null);
            Assert.That(director.DisconnectedAt(departingId), Is.EqualTo(expectedTick));
            var drop = events.Single(e => e.Kind == Core.MatchEventKind.Elimination && e.FighterId == departingId);
            Assert.That(drop.HostTick, Is.EqualTo(expectedTick));
            Assert.That(drop.Value, Is.EqualTo(3));
            Assert.That(events.Any(e => e.Kind == Core.MatchEventKind.RingOut && e.FighterId == departingId), Is.False);
            Assert.That(director.Lives(departingId), Is.Zero);
            Assert.That(director.IsRespawning(departingId), Is.False);
            Assert.That(director.Scores.Points(departingId), Is.EqualTo(points));
            Assert.That(director.Phase, Is.EqualTo(MatchPhase.Playing));
            Assert.That(director.AliveFighters, Is.EquivalentTo(new[] { 0UL, remainingId }));

            // Finish with the remaining players so final placement and lobby rejoin are both observable.
            while (director.Lives(remainingId) > 0)
            {
                yield return WaitFor(() => director.AliveFighters.Contains(remainingId));
                Assert.That(director.AliveFighters, Has.Member(remainingId));
                var lives = director.Lives(remainingId);
                director.ReportRingOut(remainingId, app.Tick + 1);
                yield return WaitFor(() => director.Lives(remainingId) < lives);
                Assert.That(director.Lives(remainingId), Is.EqualTo(lives - 1));
            }
            yield return WaitFor(() => director.Phase == MatchPhase.Result);
            Assert.That(director.Phase, Is.EqualTo(MatchPhase.Result));
            var result = events.Single(e => e.Kind == Core.MatchEventKind.MatchResult);
            var row = result.Standings.Single(s => s.FighterId == departingId);
            Assert.That(row.Rank, Is.EqualTo(drop.Value));
            Assert.That(row.Points, Is.EqualTo(points));
            Assert.That(events.Any(e => e.Kind == Core.MatchEventKind.Respawn && e.FighterId == departingId), Is.False);

            UnityEngine.UI.Button nextButton = null;
            yield return WaitFor(() =>
            {
                nextButton = app.Launcher.Overlay.GetComponentsInChildren<UnityEngine.UI.Button>()
                    .SingleOrDefault(button => button.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "Next");
                return nextButton != null;
            });
            Assert.That(nextButton, Is.Not.Null, "Host LAN Rank result screen offers Next.");
            nextButton.onClick.Invoke();
            yield return WaitFor(() => app.Launcher.Lobby != null && app.AcceptingPlayers);
            Assert.That(app.Launcher.Lobby, Is.Not.Null);
            Assert.That(app.AcceptingPlayers, Is.True);
            Assert.That(app.Session.State, Is.EqualTo(CoreSession.Hosting));
            Assert.That(remainingClient.Session.State, Is.EqualTo(CoreSession.Joined));
            yield return WaitFor(() => host.Session.State == CoreSession.Idle);
            Assert.That(host.Session.Join("127.0.0.1"), Is.True);
            yield return WaitFor(() => host.Session.State == CoreSession.Joined && app.Session.Peers.Count == 2);
            Assert.That(host.Session.State, Is.EqualTo(CoreSession.Joined));
            Assert.That(app.Session.Peers, Has.Count.EqualTo(2));
            Assert.That(app.Session.Peers, Has.Member(remainingId));
        }

        [UnityTest]
        public IEnumerator Level_StartsWithItsHazard([Values(2, 3)] int level)
        {
            yield return SceneManager.LoadSceneAsync($"{Root}/Scenes/Boot.unity", LoadSceneMode.Single);
            app = System.Linq.Enumerable.First(Object.FindObjectsByType<GameplayBootstrap>(FindObjectsSortMode.None),
                b => b.gameObject.scene.name == "DontDestroyOnLoad" && b.Launcher != null);
            // Never write the player's real save from a test.
            app.Store = new LocalSave(System.IO.Path.Combine(Application.temporaryCachePath, "sb-tests"));
            Assert.That(app.Session.Host(Core.SessionMode.SinglePlayer), Is.True);
            app.Launcher.LoadLevel(level);
            yield return WaitFor(() => app.Launcher.Match != null && app.Launcher.Match.Started);

            var match = app.Launcher.Match;
            Assert.That(match.Fighters, Has.Count.EqualTo(6));
            // SB-49: a strong hit squishes with a higher pitch, a light one bumps.
            var sfx = app.Launcher.Audio;
            sfx.PlayHit(10f, Vector3.zero);
            Assert.That(sfx.LastPlayed, Is.EqualTo(SquishyBump.Presentation.Sfx.Bump));
            sfx.PlayHit(150f, Vector3.zero);
            Assert.That(sfx.LastPlayed, Is.EqualTo(SquishyBump.Presentation.Sfx.SquishBump));
            Assert.That(sfx.LastPitch, Is.GreaterThan(1f));
            Assert.That(level == 2 ? System.Linq.Enumerable.OfType<SquishyBump.Hazards.MovingGround>(match.Hazards).Count()
                : System.Linq.Enumerable.OfType<SquishyBump.Hazards.Cannons>(match.Hazards).Count(), Is.EqualTo(1));
            for (var i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.That(System.Linq.Enumerable.All(match.Fighters, f => f.Motor.transform.position.y > 0f),
                "all six spawns stand on the floor");
        }

        [Test]
        public void StatusText_ShowsHostAndPeers() =>
            Assert.That(MainMenu.StatusText(CoreSession.Hosting, 2), Does.Contain("2 joined"));
    }
}
#endif
