using UnityEngine;

namespace KeelAndCrown.Ship
{
    [CreateAssetMenu(menuName = "Keel & Crown/Ship Handling", fileName = "ShipHandling")]
    public class ShipHandling : ScriptableObject
    {
        [Header("Speed")]
        [Tooltip("Top airspeed at full ahead, m/s.")]
        public float maxSpeed = 22f;
        [Tooltip("How hard the engine pushes towards the telegraph speed, m/s².")]
        public float acceleration = 2f;
        [Tooltip("How fast the ship coasts down when the engine eases off, m/s².")]
        public float deceleration = 1f;

        [Header("Turning")]
        [Tooltip("Turn rate at full rudder and full speed, degrees/s.")]
        public float turnRate = 12f;
        [Tooltip("Share of the turn rate left at a standstill.")]
        [Range(0f, 1f)] public float lowSpeedTurnAuthority = 0.35f;
        [Tooltip("How quickly the turn builds and dies away, 1/s. Lower is heavier.")]
        public float turnResponse = 0.6f;

        [Header("Air")]
        [Tooltip("How quickly sideways slip through the air dies away, 1/s. Lower drifts more.")]
        public float sideGrip = 0.5f;
        [Tooltip("Lean from air pushing on the envelope, degrees per m/s of sideways airflow.")]
        public float windLean = 0.8f;
        [Tooltip("How quickly speed from parts pushing the ship (sails, impacts) dies away, 1/s.")]
        public float pushDrag = 0.5f;

        [Header("Climb")]
        public float climbRate = 6f;
        public float diveRate = 6f;
        [Tooltip("No climbing above this height, m.")]
        public float ceiling = 300f;
        [Tooltip("How quickly vertical speed follows the controls, 1/s.")]
        public float climbResponse = 1.2f;

        [Header("Landing")]
        public float groundFriction = 6f;
        [Tooltip("A dive eases off over this many metres above the ground.")]
        public float flareHeight = 30f;
        public float touchdownSpeed = 1.2f;

        [Header("Swing")]
        public float maxBank = 14f;
        public float maxPitch = 8f;
        public float attitudeResponse = 1.5f;
        [Tooltip("Swings per second of the hanging hull.")]
        public float swayFrequency = 0.3f;
        [Tooltip("0 swings forever, 1 settles with no overshoot.")]
        [Range(0f, 1f)] public float swayDamping = 0.3f;

        [Header("Idle float")]
        public float bobHeight = 0.4f;
        public float bobPeriod = 7f;
        public float idleRock = 1.2f;
    }
}
