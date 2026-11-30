using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    // The vehicle's body: turns stats + controls into how hard the engines push and the cells lift, and applies air drag
    // and the turn. Knows nothing about parts. Only the AirVehicle calls Step.
    public class AirMotor : MonoBehaviour
    {
        [Tooltip("Height of the vehicle's origin above the bottom of its keel, m. Altitude is measured from the keel.")]
        public float keelDepth = 4f;
        [Tooltip("Where sideways air pushes, metres above the centre of mass. Higher leans the vehicle away from a side wind.")]
        public float dragHeight = 2f;
        [Tooltip("Layers the altitude ray can hit.")]
        public LayerMask groundMask = ~0;
        [Tooltip("Filled by Wire Hull.")]
        [SerializeField] Rigidbody body;

        public float LiftShare { get; private set; }
        public float Thrust { get; private set; }
        public float Altitude { get; private set; }
        public bool Grounded => Altitude < 0.3f;

        public Vector3 Velocity => body.linearVelocity;
        public Vector3 AirVelocity => Velocity - _wind;
        public Vector3 ForwardFlat => Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        public Vector3 RightFlat => Vector3.Cross(Vector3.up, ForwardFlat);
        public float Heading => Mathf.Repeat(Mathf.Atan2(ForwardFlat.x, ForwardFlat.z) * Mathf.Rad2Deg, 360f);
        public float Speed => Vector3.Dot(AirVelocity, ForwardFlat);
        public float Drift => Vector3.Dot(AirVelocity, RightFlat);
        public float GroundSpeed => new Vector2(Velocity.x, Velocity.z).magnitude;
        public float VerticalSpeed => Velocity.y;
        public float YawRate => body.angularVelocity.y * Mathf.Rad2Deg;

        const float ProbeDistance = 1000f;
        readonly RaycastHit[] _hits = new RaycastHit[8];
        Vector3 _wind;

        public void Wire(Rigidbody rigidbody)
        {
            body = rigidbody;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public void Step(in AirStats s, float throttle, float rudder, float climb, Vector3 wind, float dt)
        {
            _wind = wind;
            Altitude = MeasureAltitude();
            Thrust = EngineThrust(s, throttle);
            LiftShare = s.lift > 0f ? Mathf.Clamp01(LiftFor(TargetClimb(s, climb), VerticalSpeed, s, body.mass, Physics.gravity.magnitude)) : 0f;
            Drag(s);
            Turn(s, rudder);
        }

        float LiftFor(float targetClimb, float climb, in AirStats s, float mass, float gravity)
        {
            float available = s.lift * gravity;
            float weight = mass * gravity;
            float change = mass * (targetClimb - climb) * s.climbResponse;
            float drag = mass * s.verticalDrag * targetClimb;
            return (weight + change + drag) / available;
        }

        float EngineThrust(in AirStats s, float throttle)
        {
            float target = throttle * s.maxSpeed;
            if (target == 0f || s.thrust <= 0f)
                return 0f;
            float shortfall = Mathf.Abs(target) - Speed * Mathf.Sign(target);
            return shortfall > 0f ? Mathf.Sign(target) * s.thrust * Mathf.Clamp01(shortfall) : 0f;
        }

        void Drag(in AirStats s)
        {
            float mass = body.mass;
            Vector3 air = AirVelocity;
            Vector3 forward = ForwardFlat;
            Vector3 right = RightFlat;
            body.AddForce(-mass * (forward * (Vector3.Dot(air, forward) * s.forwardDrag) + Vector3.up * (air.y * s.verticalDrag)), ForceMode.Force);
            body.AddForceAtPosition(-mass * Vector3.Dot(air, right) * s.sideGrip * right, body.worldCenterOfMass + Vector3.up * dragHeight, ForceMode.Force);
        }

        void Turn(in AirStats s, float rudder)
        {
            float speed01 = s.maxSpeed > 0f ? Mathf.Clamp01(Mathf.Abs(Speed) / s.maxSpeed) : 0f;
            float authority = Mathf.Lerp(s.lowSpeedTurnAuthority, 1f, speed01);
            float target = Grounded ? 0f : rudder * s.turnRate * authority * Mathf.Deg2Rad;
            float current = body.angularVelocity.y;
            body.AddTorque(Vector3.up * ((target - current) * s.turnResponse + body.angularDamping * current), ForceMode.Acceleration);
        }

        float TargetClimb(in AirStats s, float climb)
        {
            float target = climb >= 0f ? climb * s.climbRate : climb * s.diveRate;

            float over = body.position.y - s.ceiling;
            if (over > 0f)
                target = Mathf.Min(target, -Mathf.Min(s.diveRate * 0.5f, 0.3f + over * 0.02f));

            if (Altitude < s.flareHeight && target < 0f)
                target = Mathf.Max(target, -Mathf.Lerp(s.touchdownSpeed, s.diveRate, Mathf.Clamp01(Altitude / s.flareHeight)));

            if (Grounded && climb <= 0f)
                target = -s.touchdownSpeed;

            return target;
        }

        float MeasureAltitude()
        {
            int count = Physics.RaycastNonAlloc(body.position, Vector3.down, _hits, ProbeDistance, groundMask, QueryTriggerInteraction.Ignore);
            float nearest = ProbeDistance;
            for (int i = 0; i < count; i++)
                if (_hits[i].rigidbody != body)
                    nearest = Mathf.Min(nearest, _hits[i].distance);
            return nearest - keelDepth;
        }
    }
}
