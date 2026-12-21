using UnityEngine;

namespace SquishyBump.Core
{
    [CreateAssetMenu(menuName = "Squishy Bump/Lobby Profile")]
    public sealed class LobbyProfile : ScriptableObject
    {
        [SerializeField] private ClassProfile walkingClass;
        [SerializeField] private float countdownSeconds = 5;
        [SerializeField] private Vector3 firstSpawn = new(-5, 0, -6);
        [SerializeField] private float spawnSpacing = 2;
        [SerializeField] private float deskReach = 3;
        [Tooltip("Mouse-wheel zoom-out limit in the lobby (x camera distance): room to see STAR CATCHER, the GAME ZONE neon sign and the arcade.")]
        [SerializeField] private float cameraZoomMax = 7.0f;
        [Tooltip("Lobby-only multiplier on PresentationProfile.ZoomStep so zooming across the wider arcade range feels responsive.")]
        [SerializeField] private float cameraZoomStepScale = 1.5f;
        [Tooltip("Camera pose on entering the lobby: distance (x camera distance), pitch and yaw. Frames the claw machine and the arcade.")]
        [SerializeField] private float cameraStartZoom = 2.9f;
        [SerializeField] private float cameraStartPitch = 18f;
        [SerializeField] private float cameraStartYaw = 12f;
        public float CameraStartZoom => cameraStartZoom;
        public float CameraStartPitch => cameraStartPitch;
        public float CameraStartYaw => cameraStartYaw;
        public ClassProfile WalkingClass => walkingClass;
        public float CountdownSeconds => countdownSeconds;
        public Vector3 Spawn(int index) => firstSpawn + Vector3.right * (index * spawnSpacing);
        public float DeskReach => deskReach;
        public float CameraZoomMax => cameraZoomMax;
        public float CameraZoomStepScale => cameraZoomStepScale;
    }
}
