using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class GroundMotor : MonoBehaviour
    {
        [Tooltip("Layers the wheels can stand on.")]
        public LayerMask groundMask = ~0;
        [Tooltip("Filled by Wire Hull.")]
        [SerializeField] Rigidbody body;

        public float Steer { get; private set; }
        public float Drive { get; private set; }

        public Vector3 Velocity => body.linearVelocity;
        public Vector3 ForwardFlat => Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        public Vector3 RightFlat => Vector3.Cross(Vector3.up, ForwardFlat);
        public float Heading => Mathf.Repeat(Mathf.Atan2(ForwardFlat.x, ForwardFlat.z) * Mathf.Rad2Deg, 360f);
        public float Speed => Vector3.Dot(Velocity, transform.forward);
        public float Drift => Vector3.Dot(Velocity, transform.right);
        public float VerticalSpeed => Velocity.y;
        public float YawRate => body.angularVelocity.y * Mathf.Rad2Deg;
        public float Slope => -Mathf.DeltaAngle(0f, transform.eulerAngles.x);

        readonly RaycastHit[] _hits = new RaycastHit[8];

        public void Wire(Rigidbody rigidbody)
        {
            body = rigidbody;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public void Step(in GroundStats s, float throttle, float steer, bool grounded, float dt)
        {
            Steer = Mathf.Lerp(Steer, steer, 1f - Mathf.Exp(-s.turnResponse * dt));
            Drive = grounded ? DriveForce(s, throttle, dt) : 0f;
        }

        float DriveForce(in GroundStats s, float throttle, float dt)
        {
            float speed = Speed;
            float target = throttle * s.maxSpeed;
            if (target == 0f)
                return -Mathf.Sign(speed) * Mathf.Min(s.rollingDrag, Mathf.Abs(speed) / dt) * body.mass;
            if (speed * target < 0f)
                return Mathf.Sign(target) * s.braking * body.mass;
            float shortfall = Mathf.Abs(target) - Mathf.Abs(speed);
            if (shortfall > 0f)
                return Mathf.Sign(target) * s.driveForce * Mathf.Clamp01(shortfall);
            return -Mathf.Sign(speed) * s.rollingDrag * body.mass;
        }

        public bool Probe(Vector3 from, Vector3 direction, float distance, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(from, direction, _hits, distance, groundMask, QueryTriggerInteraction.Ignore);
            nearest = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].rigidbody == body || (found && _hits[i].distance >= nearest.distance))
                    continue;
                nearest = _hits[i];
                found = true;
            }
            return found;
        }
    }
}
