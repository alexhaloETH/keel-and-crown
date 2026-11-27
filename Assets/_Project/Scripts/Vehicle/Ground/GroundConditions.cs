using UnityEngine;

namespace KeelAndCrown.Ship
{
    public struct GroundConditions
    {
        public GroundStats stats;
        public Vector3 velocity;
        public Vector3 forward;
        public Vector3 right;
        public Vector3 groundNormal;
        public float speed;
        public float drift;
        public float verticalSpeed;
        public float heading;
        public float yawRate;
        public bool grounded;
        public float throttle;
        public float steer;
    }
}
