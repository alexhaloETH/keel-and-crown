using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public struct AirConditions
    {
        public AirStats stats;
        public Vector3 wind;
        public Vector3 velocity;
        public Vector3 forward;
        public Vector3 right;
        public float speed;
        public float drift;
        public float verticalSpeed;
        public float altitude;
        public float heading;
        public float yawRate;
        public bool grounded;
        public float throttle;
        public float rudder;
        public float climb;
        public float liftShare;
        public float thrust;
    }
}
