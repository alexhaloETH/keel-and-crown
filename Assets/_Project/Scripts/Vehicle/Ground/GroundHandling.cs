using UnityEngine;

namespace KeelAndCrown.Ship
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
        [Tooltip("Turn rate at full lock once it's moving fast enough, degrees/s.")]
        public float turnRate = 30f;
        [Tooltip("Speed at which turning reaches its full rate, m/s. Slower turns less, and a standstill can't turn.")]
        public float fullTurnSpeed = 4f;
        [Tooltip("How quickly the front wheels follow the helm, 1/s.")]
        public float turnResponse = 4f;

        [Header("Grip")]
        [Tooltip("How quickly a sideways slide dies away, 1/s. Higher grips harder.")]
        public float sideGrip = 8f;

        [Header("Ground")]
        [Tooltip("Pull down when off the ground and along slopes, m/s².")]
        public float gravity = 9.81f;
        [Tooltip("The ground must fall away faster than this before the wheels leave it, m/s. Higher sticks over bumps, lower launches off ramps sooner.")]
        public float liftOffSpeed = 1f;

        [Header("Body")]
        [Tooltip("Lean out of a turn, degrees per m/s² of sideways pull.")]
        public float bodyRoll = 0.4f;
        [Tooltip("How quickly the body settles onto the ground's tilt, 1/s.")]
        public float attitudeResponse = 6f;
        [Tooltip("How quickly the nose follows its arc in the air, 1/s. 0 keeps the take-off angle all the way down.")]
        public float flightPitchResponse = 1f;
    }
}
