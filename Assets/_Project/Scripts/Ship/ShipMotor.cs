using UnityEngine;

namespace KeelAndCrown.Ship
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    // The ship's body: turns stats + controls + pushes into position, heading and tilt. Knows nothing about parts.
    // Only the Vessel calls Step. Update just draws the pose smoothly between physics steps.
    public class ShipMotor : MonoBehaviour
    {
        [Tooltip("Height of the ship's origin when resting on the ground: keel depth plus a little.")]
        public float groundAltitude = 4f;
        public bool interpolate = true;

        public Vector3 SimPosition { get; private set; }
        public float Heading { get; private set; }
        public float Speed { get; private set; }
        public float Drift { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float YawRate { get; private set; }
        public float Bank { get; private set; }
        public float Pitch { get; private set; }
        public bool Grounded { get; private set; }

        public float Altitude => SimPosition.y - groundAltitude;
        public float GroundSpeed => new Vector2(_flatVelocity.x, _flatVelocity.z).magnitude;
        public Vector3 ForwardFlat => Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;
        public Vector3 RightFlat => Quaternion.Euler(0f, Heading, 0f) * Vector3.right;
        public Vector3 Velocity => _flatVelocity + Vector3.up * VerticalSpeed;

        ShipStats _stats;
        Vector3 _flatVelocity;
        float _pushAlong;
        float _bankVelocity, _pitchVelocity, _floatWeight = 1f;
        Vector3 _prevPos, _currPos;
        Quaternion _prevRot, _currRot;

        public void Teleport(Vector3 position, float heading)
        {
            Heading = Mathf.Repeat(heading, 360f);
            YawRate = 0f;
            Drift = 0f;
            _pushAlong = 0f;
            _flatVelocity = ForwardFlat * Speed;
            SimPosition = _prevPos = _currPos = position;
            _prevRot = _currRot = Quaternion.Euler(Pitch, Heading, Bank);
            transform.SetPositionAndRotation(_currPos, _currRot);
        }

        void Awake()
        {
            SimPosition = _prevPos = _currPos = transform.position;
            Heading = transform.eulerAngles.y;
            _prevRot = _currRot = Quaternion.Euler(0f, Heading, 0f);
        }

        public void Step(in ShipConditions c, Vector3 force, float dt)
        {
            _stats = c.stats;
            ShipStats h = _stats;

            YawRate = NextYawRate(c.rudder, dt);
            Heading = Mathf.Repeat(Heading + YawRate * dt, 360f);

            Vector3 windFlat = new Vector3(c.wind.x, 0f, c.wind.z);
            Vector3 forward = ForwardFlat;
            Vector3 right = RightFlat;

            if (Grounded)
            {
                _flatVelocity = Vector3.MoveTowards(_flatVelocity, Vector3.zero, h.groundFriction * dt);
                _pushAlong = 0f;
                Speed = Vector3.Dot(_flatVelocity, forward);
                Drift = Vector3.Dot(_flatVelocity, right);
            }
            else
            {
                Vector3 air = _flatVelocity - windFlat;
                float along = Vector3.Dot(air, forward);
                float side = Vector3.Dot(air, right);

                float engine = along - _pushAlong;
                float targetSpeed = c.throttle * h.maxSpeed;
                bool driving = targetSpeed != 0f && Mathf.Sign(targetSpeed - engine) == Mathf.Sign(targetSpeed);
                engine = Mathf.MoveTowards(engine, targetSpeed, (driving ? h.acceleration : h.deceleration) * dt);

                _pushAlong = (_pushAlong + force.z * dt) * Mathf.Exp(-h.pushDrag * dt);
                side = (side + force.x * dt) * Mathf.Exp(-h.sideGrip * dt);

                Speed = engine + _pushAlong;
                Drift = side;
                _flatVelocity = windFlat + forward * Speed + right * side;
            }

            float k = 1f - Mathf.Exp(-h.climbResponse * dt);
            float targetVs = TargetVerticalSpeed(c.climb);
            if (Grounded && targetVs > 0.1f)
                Grounded = false;
            VerticalSpeed = Grounded ? 0f : Mathf.Lerp(VerticalSpeed, targetVs, k) + force.y * dt;
            float draft = Grounded ? 0f : c.wind.y * Mathf.Clamp01(Altitude / h.flareHeight);

            float flow = h.maxSpeed > 0f ? Mathf.Clamp(Speed / h.maxSpeed, -1f, 1f) : 0f;
            float verticalReference = Mathf.Max(h.climbRate, h.diveRate);
            float targetBank = (h.turnRate > 0f ? -(YawRate / h.turnRate) * h.maxBank * flow : 0f) + Drift * h.windLean;
            float targetPitch = verticalReference > 0f ? -(VerticalSpeed / verticalReference) * h.maxPitch * flow : 0f;
            Bank = Sway(Bank, ref _bankVelocity, targetBank, dt);
            Pitch = Sway(Pitch, ref _pitchVelocity, targetPitch, dt);

            SimPosition += (Velocity + Vector3.up * draft) * dt;
            if (SimPosition.y <= groundAltitude && (VerticalSpeed + draft < 0f || Grounded))
            {
                SimPosition = new Vector3(SimPosition.x, groundAltitude, SimPosition.z);
                Grounded = true;
                VerticalSpeed = 0f;
            }

            _prevPos = _currPos;
            _prevRot = _currRot;
            _currPos = SimPosition;
            _currRot = Quaternion.Euler(Pitch, Heading, Bank);
        }

        float NextYawRate(float rudder, float dt)
        {
            ShipStats h = _stats;
            float speed01 = h.maxSpeed > 0f ? Mathf.Clamp01(Mathf.Abs(Speed) / h.maxSpeed) : 0f;
            float authority = Mathf.Lerp(h.lowSpeedTurnAuthority, 1f, speed01);
            float target = Grounded ? 0f : rudder * h.turnRate * authority;
            return Mathf.Lerp(YawRate, target, 1f - Mathf.Exp(-h.turnResponse * dt));
        }

        float Sway(float angle, ref float velocity, float target, float dt)
        {
            // TODO
            return Mathf.Lerp(angle, target, 1f - Mathf.Exp(-_stats.attitudeResponse * dt));
        }

        float TargetVerticalSpeed(float climb)
        {
            ShipStats h = _stats;
            float target = climb >= 0f ? climb * h.climbRate : climb * h.diveRate;

            float over = SimPosition.y - h.ceiling;
            if (over > 0f)
                target = Mathf.Min(target, -Mathf.Min(h.diveRate * 0.5f, 0.3f + over * 0.02f));

            if (Altitude < h.flareHeight && target < 0f)
                target = Mathf.Max(target, -Mathf.Lerp(h.touchdownSpeed, h.diveRate, Mathf.Clamp01(Altitude / h.flareHeight)));

            return target;
        }

        void Update()
        {
            ShipStats h = _stats;
            float alpha = interpolate ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime) : 1f;
            Vector3 position = Vector3.LerpUnclamped(_prevPos, _currPos, alpha);
            Quaternion rotation = Quaternion.SlerpUnclamped(_prevRot, _currRot, alpha);

            _floatWeight = Mathf.MoveTowards(_floatWeight, Grounded ? 0f : 1f, 0.5f * Time.deltaTime);
            if (_floatWeight > 0f && h.bobPeriod > 0f)
            {
                float t = Time.time * 2f * Mathf.PI / h.bobPeriod;
                position.y += _floatWeight * h.bobHeight * (Mathf.Sin(t) + 0.5f * Mathf.Sin(2.3f * t + 1f)) / 1.5f;
                rotation *= Quaternion.Euler(
                    _floatWeight * 0.5f * h.idleRock * Mathf.Sin(0.8f * t + 2f),
                    0f,
                    _floatWeight * h.idleRock * Mathf.Sin(1.3f * t));
            }

            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
