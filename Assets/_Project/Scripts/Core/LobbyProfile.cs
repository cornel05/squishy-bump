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
        public ClassProfile WalkingClass => walkingClass;
        public float CountdownSeconds => countdownSeconds;
        public Vector3 Spawn(int index) => firstSpawn + Vector3.right * (index * spawnSpacing);
        public float DeskReach => deskReach;
        public float CameraZoomMax => cameraZoomMax;
        public float CameraZoomStepScale => cameraZoomStepScale;
    }
}
