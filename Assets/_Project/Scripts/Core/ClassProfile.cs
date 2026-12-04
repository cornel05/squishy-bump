using UnityEngine;

namespace SquishyBump.Core
{
    public enum FruitWeightClass { Normal, Heavy, Light }
    /// <summary>Weight-class values of GDD 6.1 (Heavy / Normal / Light).</summary>
    [CreateAssetMenu(menuName = "Squishy Bump/Class Profile")]
    public sealed class ClassProfile : ScriptableObject
    {
        [SerializeField] private FruitWeightClass category;
        [SerializeField] private float mass;
        [SerializeField] private float radius;
        [SerializeField] private float maxSpeed;
        [Tooltip("Traction factor c in a_max = c·μ·g.")]
        [SerializeField] private float traction;
        [Header("Dash & Push Tuning")]
        [SerializeField] private float dashImpulseScale = 1f;
        [SerializeField] private float dashHitBonus = 1f;
        [SerializeField] private float pushBonus = 1f;

        public float Mass => mass;
        public float Radius => radius;
        public float MaxSpeed => maxSpeed;
        public float Traction => traction;
        public FruitWeightClass Category => category;
        public float DashImpulseScale => dashImpulseScale > 0f ? dashImpulseScale : 1f;
        public float DashHitBonus => dashHitBonus > 0f ? dashHitBonus : 1f;
        public float PushBonus => pushBonus > 0f ? pushBonus : 1f;
    }
}
