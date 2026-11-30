namespace KeelAndCrown.Vehicles
{
    public struct AirStats
    {
        public float maxSpeed;
        public float thrust;
        public float lift;

        public float forwardDrag;
        public float sideGrip;
        public float verticalDrag;

        public float turnRate;
        public float lowSpeedTurnAuthority;
        public float turnResponse;

        public float climbRate;
        public float diveRate;
        public float ceiling;
        public float climbResponse;

        public float flareHeight;
        public float touchdownSpeed;

        public static AirStats From(AirHandling h)
        {
            return new AirStats
            {
                forwardDrag = h.forwardDrag,
                sideGrip = h.sideGrip,
                verticalDrag = h.verticalDrag,

                turnRate = h.turnRate,
                lowSpeedTurnAuthority = h.lowSpeedTurnAuthority,
                turnResponse = h.turnResponse,

                climbRate = h.climbRate,
                diveRate = h.diveRate,
                ceiling = h.ceiling,
                climbResponse = h.climbResponse,

                flareHeight = h.flareHeight,
                touchdownSpeed = h.touchdownSpeed,
            };
        }
    }
}
