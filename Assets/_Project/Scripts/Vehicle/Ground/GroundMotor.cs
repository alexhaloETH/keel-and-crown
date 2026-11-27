using UnityEngine;

namespace KeelAndCrown.Ship
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class GroundMotor : MonoBehaviour
    {
        [Tooltip("Height of the vehicle's origin above the ground when it stands on its wheels, m.")]
        public float rideHeight = 4f;
        [Tooltip("Half the track width (x) and half the wheelbase (y), m. The body tilts to the ground under these four corners.")]
        public Vector2 footprint = new Vector2(2.6f, 3.75f);
        [Tooltip("Layers the wheels can stand on.")]
        public LayerMask groundMask = ~0;
        public bool interpolate = true;

        public Vector3 SimPosition { get; private set; }
        public float Heading { get; private set; }
        public float Speed { get; private set; }
        public float Drift { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float YawRate { get; private set; }
        public float Steer { get; private set; }
        public float Pitch { get; private set; }
        public float Roll { get; private set; }
        public bool Grounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;

        public Vector3 ForwardFlat => Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;
        public Vector3 RightFlat => Quaternion.Euler(0f, Heading, 0f) * Vector3.right;
        public Vector3 Velocity => ForwardFlat * Speed + RightFlat * Drift + Vector3.up * VerticalSpeed;
        public float Slope => -Mathf.Atan2(Vector3.Dot(GroundNormal, ForwardFlat), GroundNormal.y) * Mathf.Rad2Deg;

        const float ProbeDistance = 1000f;

        GroundStats _stats;
        Vector3 _prevPos, _currPos;
        Quaternion _prevRot, _currRot;

        void Awake()
        {
            SimPosition = _prevPos = _currPos = transform.position;
            Heading = transform.eulerAngles.y;
            _prevRot = _currRot = Quaternion.Euler(0f, Heading, 0f);
        }

        public void Step(in GroundConditions c, Vector3 force, float dt)
        {
            _stats = c.stats;

            Steer = Mathf.Lerp(Steer, c.steer, 1f - Mathf.Exp(-_stats.turnResponse * dt));
            if (Grounded)
                YawRate = TurnRate();
            Heading = Mathf.Repeat(Heading + YawRate * dt, 360f);

            if (Grounded)
                Drive(c.throttle, force, dt);

            Vector3 next = SimPosition + (ForwardFlat * Speed + RightFlat * Drift) * dt;
            FollowGround(ref next, dt);
            SimPosition = next;

            Tilt(dt);

            _prevPos = _currPos;
            _prevRot = _currRot;
            _currPos = SimPosition;
            _currRot = Quaternion.Euler(Pitch, Heading, Roll);
        }

        float TurnRate()
        {
            GroundStats s = _stats;
            float rolling = s.fullTurnSpeed > 0f ? Mathf.Clamp01(Mathf.Abs(Speed) / s.fullTurnSpeed) : 1f;
            return Steer * s.turnRate * s.traction * rolling * (Speed < 0f ? -1f : 1f);
        }

        void Drive(float throttle, Vector3 force, float dt)
        {
            GroundStats s = _stats;
            float target = throttle * s.maxSpeed;
            float rate;
            if (target == 0f)
                rate = s.rollingDrag;
            else if (Speed != 0f && Mathf.Sign(target) != Mathf.Sign(Speed))
                rate = s.braking * s.traction;
            else if (Mathf.Abs(Speed) < Mathf.Abs(target))
                rate = s.acceleration * s.traction;
            else
                rate = s.rollingDrag;

            Speed = Mathf.MoveTowards(Speed, target, rate * dt);
            Speed += (force.z + s.gravity * Vector3.Dot(GroundNormal, ForwardFlat)) * dt;
            Drift = (Drift + (force.x + s.gravity * Vector3.Dot(GroundNormal, RightFlat)) * dt) * Mathf.Exp(-s.sideGrip * dt);
        }

        void FollowGround(ref Vector3 next, float dt)
        {
            GroundStats s = _stats;
            float freeSpeed = VerticalSpeed - s.gravity * dt;
            float freeY = SimPosition.y + freeSpeed * dt;
            bool hit = Probe(next, out float groundY, out Vector3 normal);
            float rest = groundY + rideHeight;

            bool holds = hit && (Grounded
                ? freeSpeed - (rest - SimPosition.y) / dt <= s.liftOffSpeed
                : rest >= freeY);

            if (holds)
            {
                Grounded = true;
                GroundNormal = normal;
                next.y = rest;
                Vector3 flat = new Vector3(next.x - SimPosition.x, 0f, next.z - SimPosition.z) / dt;
                VerticalSpeed = -Vector3.Dot(flat, normal) / Mathf.Max(normal.y, 0.1f);
            }
            else
            {
                Grounded = false;
                GroundNormal = Vector3.up;
                next.y = freeY;
                VerticalSpeed = freeSpeed;
            }
        }

        void Tilt(float dt)
        {
            GroundStats s = _stats;
            if (Grounded)
            {
                Quaternion yaw = Quaternion.Euler(0f, Heading, 0f);
                float frontLeft = Support(yaw * new Vector3(-footprint.x, 0f, footprint.y));
                float frontRight = Support(yaw * new Vector3(footprint.x, 0f, footprint.y));
                float rearLeft = Support(yaw * new Vector3(-footprint.x, 0f, -footprint.y));
                float rearRight = Support(yaw * new Vector3(footprint.x, 0f, -footprint.y));
                float pitch = -Mathf.Atan2(frontLeft + frontRight - rearLeft - rearRight, 4f * footprint.y) * Mathf.Rad2Deg;
                float roll = Mathf.Atan2(frontRight + rearRight - frontLeft - rearLeft, 4f * footprint.x) * Mathf.Rad2Deg
                    + s.bodyRoll * Speed * YawRate * Mathf.Deg2Rad;
                Settle(pitch, roll, s.attitudeResponse, dt);
                return;
            }

            float backwards = Speed < 0f ? -1f : 1f;
            float arc = -Mathf.Atan2(VerticalSpeed, Mathf.Max(Mathf.Abs(Speed), 1f)) * Mathf.Rad2Deg * backwards;
            Settle(arc, Roll, s.flightPitchResponse, dt);
        }

        void Settle(float targetPitch, float targetRoll, float response, float dt)
        {
            float k = 1f - Mathf.Exp(-response * dt);
            Pitch = Mathf.Lerp(Pitch, targetPitch, k);
            Roll = Mathf.Lerp(Roll, targetRoll, k);
        }

        float Support(Vector3 offset)
        {
            Vector3 n = GroundNormal;
            float planeY = SimPosition.y - rideHeight - (n.x * offset.x + n.z * offset.z) / Mathf.Max(n.y, 0.1f);
            return Probe(SimPosition + offset, out float y, out _) ? Mathf.Max(y, planeY) : planeY;
        }

        bool Probe(Vector3 at, out float groundY, out Vector3 normal)
        {
            Vector3 from = new Vector3(at.x, SimPosition.y, at.z);
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, ProbeDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                normal = hit.normal;
                return true;
            }
            groundY = 0f;
            normal = Vector3.up;
            return false;
        }

        void Update()
        {
            float alpha = interpolate ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime) : 1f;
            transform.SetPositionAndRotation(
                Vector3.LerpUnclamped(_prevPos, _currPos, alpha),
                Quaternion.SlerpUnclamped(_prevRot, _currRot, alpha));
        }
    }
}
