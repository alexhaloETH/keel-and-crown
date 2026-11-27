namespace KeelAndCrown.Ship
{
    public struct GroundStats
    {
        public float maxSpeed;
        public float acceleration;
        public float traction;

        public float braking;
        public float rollingDrag;

        public float turnRate;
        public float fullTurnSpeed;
        public float turnResponse;

        public float sideGrip;

        public float gravity;
        public float liftOffSpeed;

        public float bodyRoll;
        public float attitudeResponse;
        public float flightPitchResponse;

        public static GroundStats From(GroundHandling h)
        {
            return new GroundStats
            {
                braking = h.braking,
                rollingDrag = h.rollingDrag,

                turnRate = h.turnRate,
                fullTurnSpeed = h.fullTurnSpeed,
                turnResponse = h.turnResponse,

                sideGrip = h.sideGrip,

                gravity = h.gravity,
                liftOffSpeed = h.liftOffSpeed,

                bodyRoll = h.bodyRoll,
                attitudeResponse = h.attitudeResponse,
                flightPitchResponse = h.flightPitchResponse,
            };
        }
    }
}
