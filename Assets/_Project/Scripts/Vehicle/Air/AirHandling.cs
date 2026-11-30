using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [CreateAssetMenu(menuName = "Keel & Crown/Air Handling", fileName = "AirHandling")]
    public class AirHandling : ScriptableObject
    {
        [Header("Drag")]
        [Tooltip("How quickly airspeed along the keel dies away with the engine off, 1/s.")]
        public float forwardDrag = 0.05f;
        [Tooltip("How quickly sideways slip through the air dies away, 1/s. Lower drifts more.")]
        public float sideGrip = 0.5f;
        [Tooltip("How quickly climbing or sinking through the air dies away, 1/s. Sets how slowly a vehicle short of lift sinks.")]
        public float verticalDrag = 0.75f;

        [Header("Turning")]
        [Tooltip("Turn rate at full rudder and full speed, degrees/s.")]
        public float turnRate = 12f;
        [Tooltip("Share of the turn rate left at a standstill.")]
        [Range(0f, 1f)] public float lowSpeedTurnAuthority = 0.35f;
        [Tooltip("How quickly the turn builds and dies away, 1/s. Lower is heavier.")]
        public float turnResponse = 0.6f;

        [Header("Climb")]
        public float climbRate = 6f;
        public float diveRate = 6f;
        [Tooltip("No climbing above this height, m.")]
        public float ceiling = 300f;
        [Tooltip("How quickly vertical speed follows the controls, 1/s.")]
        public float climbResponse = 1.2f;

        [Header("Landing")]
        [Tooltip("A dive eases off over this many metres above the ground.")]
        public float flareHeight = 30f;
        public float touchdownSpeed = 1.2f;
    }
}
