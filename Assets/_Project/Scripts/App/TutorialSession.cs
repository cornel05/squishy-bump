using System;
using SquishyBump.Core;
using SquishyBump.Match;
using SquishyBump.Physics;
using SquishyBump.Presentation;
using SquishyBump.UI;
using UnityEngine;

namespace SquishyBump.App
{
    /// <summary>Wiring bài tập trước trận: không có Director, score, hazard hoặc roster bot.</summary>
    public sealed class TutorialSession : IDisposable
    {
        private const ulong PlayerId = 0, ToyId = ulong.MaxValue - 1, DashTargetId = ulong.MaxValue - 2;
        private const float DashImpactPreviewSeconds = 0.45f;
        private const float DemonstrationLeadSeconds = 0.65f;
        private readonly GameplayBootstrap app;
        private readonly TutorialProfile profile;
        private readonly TrainingRingBounds arena;
        private readonly PlayerMotor toy, dashTarget;
        private PlayerMotor player;
        private readonly GameObject normalPrefab, lightPrefab, heavyPrefab;
        private readonly CameraRig camera;
        private readonly CollisionResolver resolver;
        private MarkRing markRing;
        private readonly Func<InputCommand> sample;
        private readonly Action<bool> finished;
        private readonly GameObject root, marker;
        private readonly TutorialPanel panel;
        private readonly Material markerMaterial, toyMaterial;
        private readonly float toyRadius;
        private float playerRadius;
        private readonly float forceScale, speedScale;
        private float dashImpactPreview;
        private float demonstrationLead, lightComboSeconds;
        private bool lightFirstHitPending, incomingDashStarted, incomingDashHit, repayReady;
        private SquishyBump.Presentation.AudioDirector sounds;
        private bool touchedToy, hitDashTarget, disposed, waitForDashRelease;
        public TutorialFlow Flow { get; }
        public bool PointerOverUi => panel.PointerOver;
        public PlayerMotor Player => player;
        public PlayerMotor Toy => toy;
        public PlayerMotor DashTarget => dashTarget;
        public TutorialSession(GameplayBootstrap owner, TutorialProfile data, BalanceProfile balance,
            TrainingRingBounds bounds, GameObject normal, GameObject light, GameObject heavy, GameObject targetPrefab,
            CameraRig camera, Transform parent,
            Func<InputCommand> input, Action<bool> onFinished,
            float levelForceScale = 1f, float levelSpeedScale = 1f, float levelDashHitScale = 1f, SquishyBump.Presentation.AudioDirector audio = null)
        {
            forceScale = levelForceScale; speedScale = levelSpeedScale;
            app = owner; profile = data; arena = bounds; sample = input; finished = onFinished;
            root = new GameObject("Tutorial props (không thuộc roster)"); root.transform.SetParent(parent, false);
            normalPrefab = normal; lightPrefab = light; heavyPrefab = heavy; this.camera = camera;
            resolver = root.AddComponent<CollisionResolver>(); resolver.Configure(balance);
            resolver.ForceScale = levelForceScale; resolver.DashHitScale = levelDashHitScale;
            SpawnPlayer(normalPrefab);
            dashTarget = UnityEngine.Object.Instantiate(targetPrefab, root.transform).GetComponent<PlayerMotor>();
            dashTarget.DashScale = forceScale; dashTarget.SpeedScale = speedScale;
            resolver.Register(DashTargetId, dashTarget);
            sounds = audio;
            resolver.Hit += OnHit;
            dashTarget.gameObject.SetActive(false);
            var ball = new GameObject("Đồ chơi tập màu cam");
            ball.transform.SetParent(root.transform, false);
            toyRadius = player.Class.Radius;
            ball.AddComponent<SphereCollider>().radius = toyRadius;
            var toyVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            toyVisual.transform.SetParent(ball.transform, false); toyVisual.transform.localScale = Vector3.one * (toyRadius * 2);
            var visualCollider = toyVisual.GetComponent<Collider>(); visualCollider.enabled = false; UnityEngine.Object.Destroy(visualCollider);
            var body = ball.AddComponent<Rigidbody>(); body.mass = player.Class.Mass;
            body.useGravity = true;
            toy = ball.AddComponent<PlayerMotor>(); toy.Configure(balance, player.Class);
            resolver.Register(ToyId, toy);
            toyMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            toyMaterial.SetColor("_BaseColor", new Color(1, 0.55f, 0.15f));
            toyVisual.GetComponent<Renderer>().sharedMaterial = toyMaterial;
            ResetToy(); ball.SetActive(false);
            marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder); marker.name = "Dấu tròn bài tập";
            marker.transform.SetParent(root.transform, false);
            marker.transform.localScale = new Vector3(profile.MarkerRadius * 2, 0.01f, profile.MarkerRadius * 2);
            var markerCollider = marker.GetComponent<Collider>(); markerCollider.enabled = false; UnityEngine.Object.Destroy(markerCollider);
            markerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            markerMaterial.SetColor("_BaseColor", new Color(1f, 0.718f, 0.012f)); marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
            marker.transform.position = arena.transform.TransformPoint(profile.MoveMarker) + Vector3.up * 0.015f;
            var ui = new GameObject("Tutorial UI"); ui.transform.SetParent(root.transform, false);
            panel = ui.AddComponent<TutorialPanel>();
            panel.Init();
            Flow = new TutorialFlow(() => app.Session.CanSimulateGameplay);
            Flow.Changed += OnStep; panel.SkipRequested += Flow.Skip;
            app.Clock.Ticked += OnTick; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        private void OnTick(uint tick)
        {
            if (disposed || Flow.Finished || !app.Session.CanSimulateGameplay) return;
            var beforeGrounded = player.Grounded; var beforeDash = player.IsDashing;
            var command = sample();
            var sampledDash = command.Dash;
            var dashLesson = Flow.Step is TutorialStep.LightDash or TutorialStep.HeavyDash or TutorialStep.NormalDash;
            var waitingForRepay = Flow.Step == TutorialStep.NormalDash && !repayReady;
            if (waitingForRepay)
                command = new InputCommand(command.Sequence, Vector2.zero, false, false, command.YawDegrees);
            else if (!dashLesson || waitForDashRelease || hitDashTarget || lightFirstHitPending)
                command = new InputCommand(command.Sequence, command.Move, command.Jump, false, command.YawDegrees);
            app.TrySimulate(player, command);
            if (toy.gameObject.activeSelf)
            {
                app.TrySimulate(toy, default);
                touchedToy |= (toy.transform.position - player.transform.position).sqrMagnitude <=
                    (playerRadius + toyRadius) * (playerRadius + toyRadius);
            }
            var targetWasDashing = dashTarget.IsDashing;
            if (dashTarget.gameObject.activeSelf) app.TrySimulate(dashTarget, TargetCommand(waitingForRepay));
            resolver.Step(Time.fixedDeltaTime);
            ShowOwnMark();
            var fell = Outside(player.transform.position);
            if (sounds != null && !beforeDash && player.IsDashing) sounds.Play(SquishyBump.Presentation.Sfx.Dash, player.transform.position);
            var dashEnded = beforeDash && !player.IsDashing;
            if (hitDashTarget || lightFirstHitPending || incomingDashHit) dashImpactPreview -= Time.fixedDeltaTime;
            if (lightComboSeconds > 0f) lightComboSeconds -= Time.fixedDeltaTime;
            var completedDash = dashLesson && !fell && !player.IsDashing && hitDashTarget && dashImpactPreview <= 0f;
            if (fell)
            {
                ResetPlayer();
                Flow.PlayerReset();
                waitForDashRelease = true;
                if (Flow.Step == TutorialStep.Push) StartPush();
            }
            if (dashLesson && !completedDash)
            {
                if (fell || !hitDashTarget && !lightFirstHitPending && dashEnded ||
                    waitingForRepay && targetWasDashing && !dashTarget.IsDashing && !incomingDashHit ||
                    lightComboSeconds <= 0f && lightFirstHitPending)
                    ResetDashPractice();
                else if (lightFirstHitPending && !player.IsDashing && dashImpactPreview <= 0f)
                {
                    lightFirstHitPending = false;
                    RepositionForDash();
                }
                else if (waitingForRepay && incomingDashHit && !dashTarget.IsDashing && dashImpactPreview <= 0f)
                {
                    repayReady = true;
                    RepositionForDash();
                }
            }
            var toyOut = toy.gameObject.activeSelf && Outside(toy.transform.position);
            if (toyOut && !touchedToy) ResetToy();
            var target = arena.transform.TransformPoint(profile.MoveMarker);
            var offset = player.transform.position - target; offset.y = 0;
            Flow.Observe(offset.sqrMagnitude <= profile.MarkerRadius * profile.MarkerRadius,
                beforeGrounded && command.Jump && player.GetComponent<Rigidbody>().linearVelocity.y > 0,
                player.Grounded,
                completedDash,
                toyOut && touchedToy);
            if (!sampledDash) waitForDashRelease = false;
            if (!disposed) panel.Show(Flow.Step, player.DashReady, player.DashCooldownTicks * Time.fixedDeltaTime,
                player.DashChargeProgress, player.IsPreparingDash, Mathf.Max(0f, lightComboSeconds), repayReady);
        }
        private bool Outside(Vector3 p)
        {
            var d = p - arena.transform.position;
            return p.y < arena.KillPlaneY || d.x * d.x + d.z * d.z > arena.OuterRadius * arena.OuterRadius;
        }
        private void ResetPlayer() => player.ResetForRespawn(arena.transform.TransformPoint(profile.TrainingPoint) + Vector3.up * playerRadius);
        private void SpawnPlayer(GameObject prefab)
        {
            if (player != null)
            {
                player.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(player.gameObject);
            }
            player = UnityEngine.Object.Instantiate(prefab, root.transform).GetComponent<PlayerMotor>();
            playerRadius = player.GetComponent<SphereCollider>().radius;
            player.DashScale = forceScale; player.SpeedScale = speedScale;
            if (sounds != null) sounds.Listen(player.GetComponentInChildren<SquishyBump.Presentation.RollVisual>());
            ResetPlayer();
            resolver.Register(PlayerId, player);
            if (camera != null) camera.Follow(player.transform);
            waitForDashRelease = true;
        }
        private void ResetToy() => toy.ResetForRespawn(arena.transform.position +
            Vector3.forward * (arena.OuterRadius - profile.ToyInset) + Vector3.up * toyRadius);
        private void StartPush()
        {
            touchedToy = false;
            toy.gameObject.SetActive(true);
            ResetToy();
            player.ResetForRespawn(toy.transform.position - Vector3.forward * profile.ApproachGap + Vector3.up * (playerRadius - toyRadius));
        }
        private void ResetDashPractice()
        {
            hitDashTarget = false;
            lightFirstHitPending = false;
            lightComboSeconds = 0f;
            incomingDashStarted = incomingDashHit = repayReady = false;
            demonstrationLead = DemonstrationLeadSeconds;
            ResetPlayer();
            RepositionForDash();
        }
        private void RepositionForDash()
        {
            waitForDashRelease = true;
            var playerBody = player.GetComponent<Rigidbody>();
            playerBody.position = arena.transform.TransformPoint(profile.TrainingPoint) + Vector3.up * playerRadius;
            playerBody.linearVelocity = Vector3.zero;
            var heading = Vector3.ProjectOnPlane(profile.DashMarker - profile.TrainingPoint, Vector3.up).normalized;
            var targetPosition = arena.transform.TransformPoint(profile.TrainingPoint + heading * profile.DashTargetDistance);
            dashTarget.ResetForRespawn(targetPosition + Vector3.up * dashTarget.Class.Radius);
            dashTarget.gameObject.SetActive(true);
            marker.transform.position = targetPosition + Vector3.up * 0.015f;
        }
        private InputCommand TargetCommand(bool waitingForRepay)
        {
            if (!waitingForRepay || incomingDashStarted) return default;
            demonstrationLead -= Time.fixedDeltaTime;
            if (demonstrationLead > 0f) return default;
            incomingDashStarted = true;
            var towardPlayer = player.transform.position - dashTarget.transform.position;
            var yaw = Mathf.Atan2(towardPlayer.x, towardPlayer.z) * Mathf.Rad2Deg;
            return new InputCommand(0, Vector2.zero, false, true, yaw);
        }
        private void OnHit(FighterHit hit)
        {
            if (sounds != null && player != null) sounds.PlayHit(hit.Impulse, player.transform.position);
            if (Flow.Step == TutorialStep.NormalDash && !incomingDashHit &&
                hit.ReceiverId == PlayerId && hit.OtherId == DashTargetId && dashTarget.IsDashing)
            {
                incomingDashHit = true;
                dashImpactPreview = DashImpactPreviewSeconds;
                return;
            }
            if (hitDashTarget || lightFirstHitPending || hit.ReceiverId != DashTargetId ||
                hit.OtherId != PlayerId || !player.IsDashing ||
                Flow.Step == TutorialStep.HeavyDash && player.LaunchedDashCharge < 1f ||
                Flow.Step == TutorialStep.NormalDash && !repayReady)
                return;
            if (Flow.Step == TutorialStep.LightDash && lightComboSeconds <= 0f)
            {
                lightFirstHitPending = true;
                lightComboSeconds = player.Class.RepeatDashWindowSeconds;
            }
            else hitDashTarget = true;
            dashImpactPreview = DashImpactPreviewSeconds;
        }
        private void OnStep(TutorialStep step)
        {
            var dashLesson = step is TutorialStep.LightDash or TutorialStep.HeavyDash or TutorialStep.NormalDash;
            marker.SetActive(step == TutorialStep.Move || step == TutorialStep.Jump || dashLesson);
            if (step == TutorialStep.Jump) markerMaterial.SetColor("_BaseColor", new Color(0.2f, 0.95f, 0.55f));
            if (dashLesson)
            {
                toy.gameObject.SetActive(false);
                SpawnPlayer(step == TutorialStep.LightDash ? lightPrefab : step == TutorialStep.HeavyDash ? heavyPrefab : normalPrefab);
                ResetDashPractice();
                markerMaterial.SetColor("_BaseColor", new Color(1f, 0.718f, 0.012f));
            }
            if (step == TutorialStep.Push) StartPush();
            if (Flow.Finished) finished(step == TutorialStep.Skipped);
        }
        private void ShowOwnMark()
        {
            var marked = resolver.TryGetMark(PlayerId, Time.fixedDeltaTime, out var id, out var ticks);
            var target = !marked ? null : id == ToyId ? toy : dashTarget;
            if (markRing == null) markRing = MarkRing.Create(root.transform);
            markRing.Show(target != null ? target.transform : null,
                target != null ? target.GetComponent<SphereCollider>().radius : 0f,
                ticks, player.Class, Time.fixedDeltaTime);
        }

        public void Dispose()
        {
            if (disposed) return; disposed = true;
            app.Clock.Ticked -= OnTick; Flow.Changed -= OnStep;
            panel.SkipRequested -= Flow.Skip;
            resolver.Hit -= OnHit;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            // Collider biến mất ngay trước khi roster thật được spawn ở frame kế tiếp.
            root.SetActive(false); UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(markerMaterial); UnityEngine.Object.Destroy(toyMaterial);
        }
    }
}
