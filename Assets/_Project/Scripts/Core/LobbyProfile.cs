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
        [Tooltip("\"Press any key\" shot on entering a room: the whole claw machine and the arcade (world pose, 40 degree lens).")]
        [SerializeField] private Vector3 introCameraPosition = new(-18.40f, 13.94f, -52.26f);
        [SerializeField] private Vector3 introCameraAngles = new(15.67f, 16.14f, 0f);
        [Tooltip("Follow view after the intro: distance (x camera distance) and pitch. Shows the stands and fighters.")]
        [SerializeField] private float cameraStartZoom = 1.9f;
        [SerializeField] private float cameraStartPitch = 30f;
        public float CameraStartZoom => cameraStartZoom;
        public float CameraStartPitch => cameraStartPitch;
        public Vector3 IntroCameraPosition => introCameraPosition;
        public Quaternion IntroCameraRotation => Quaternion.Euler(introCameraAngles);
        public ClassProfile WalkingClass => walkingClass;
        public float CountdownSeconds => countdownSeconds;
        public Vector3 Spawn(int index) => firstSpawn + Vector3.right * (index * spawnSpacing);
        public float DeskReach => deskReach;
        public float CameraZoomMax => cameraZoomMax;
        public float CameraZoomStepScale => cameraZoomStepScale;
    }
}
