using UnityEngine;

namespace KeelAndCrown.Ship
{
    public struct ShipStats
    {
        public float maxSpeed;
        public float acceleration;
        public float deceleration;

        public float turnRate;
        public float lowSpeedTurnAuthority;
        public float turnResponse;

        public float sideGrip;
        public float windLean;
        public float pushDrag;

        public float climbRate;
        public float diveRate;
        public float ceiling;
        public float climbResponse;

        public float groundFriction;
        public float flareHeight;
        public float touchdownSpeed;

        public float maxBank;
        public float maxPitch;
        public float attitudeResponse;
        public float swayFrequency;
        public float swayDamping;

        public float bobHeight;
        public float bobPeriod;
        public float idleRock;

        public static ShipStats From(ShipHandling h)
        {
            return new ShipStats
            {
                maxSpeed = h.maxSpeed,
                acceleration = h.acceleration,
                deceleration = h.deceleration,

                turnRate = h.turnRate,
                lowSpeedTurnAuthority = h.lowSpeedTurnAuthority,
                turnResponse = h.turnResponse,

                sideGrip = h.sideGrip,
                windLean = h.windLean,
                pushDrag = h.pushDrag,

                climbRate = h.climbRate,
                diveRate = h.diveRate,
                ceiling = h.ceiling,
                climbResponse = h.climbResponse,

                groundFriction = h.groundFriction,
                flareHeight = h.flareHeight,
                touchdownSpeed = h.touchdownSpeed,

                maxBank = h.maxBank,
                maxPitch = h.maxPitch,
                attitudeResponse = h.attitudeResponse,
                swayFrequency = h.swayFrequency,
                swayDamping = h.swayDamping,

                bobHeight = h.bobHeight,
                bobPeriod = h.bobPeriod,
                idleRock = h.idleRock,
            };
        }
    }
}
