namespace KeelAndCrown.Vehicles
{
    public struct GroundStats
    {
        public float maxSpeed;
        public float driveForce;

        public float braking;
        public float rollingDrag;

        public float turnResponse;

        public float grip;
        public float friction;

        public static GroundStats From(GroundHandling h)
        {
            return new GroundStats
            {
                braking = h.braking,
                rollingDrag = h.rollingDrag,

                turnResponse = h.turnResponse,

                grip = h.grip,
                friction = h.friction,
            };
        }
    }
}
