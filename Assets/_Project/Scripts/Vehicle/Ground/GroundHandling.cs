using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [CreateAssetMenu(menuName = "Keel & Crown/Ground Handling", fileName = "GroundHandling")]
    public class GroundHandling : ScriptableObject
    {
        [Header("Drive")]
        [Tooltip("How hard the wheels slow it when the throttle is set against its motion, m/s².")]
        public float braking = 6f;
        [Tooltip("How fast it coasts down with the engine at stop or above the throttle speed, m/s².")]
        public float rollingDrag = 1.5f;

        [Header("Steering")]
        [Tooltip("How quickly the front wheels follow the helm, 1/s.")]
        public float turnResponse = 4f;

        [Header("Tyres")]
        [Tooltip("Share of a wheel's sideways slide it kills each step, 0..1. Higher grips harder.")]
        [Range(0f, 1f)] public float grip = 0.5f;
        [Tooltip("Most a wheel can push sideways or along, as a share of the weight on it. 1 is dry road.")]
        public float friction = 1f;
    }
}
