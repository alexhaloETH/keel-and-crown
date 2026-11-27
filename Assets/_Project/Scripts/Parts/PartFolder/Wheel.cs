using UnityEngine;

namespace KeelAndCrown.Ship
{
    public class Wheel : GroundContributor
    {
        [Tooltip("Rolling radius, m.")]
        public float radius = 1f;
        [Tooltip("How far the wheel turns at full helm, degrees. Only wheels mounted ahead of the vehicle's middle steer.")]
        public float steerLock = 25f;
        [Tooltip("How far the hub can travel up and down, m. At rest the spring sits halfway.")]
        public float travel = 0.6f;
        [Tooltip("0 bounces forever, 1 settles with no bounce.")]
        [Range(0f, 1f)] public float damping = 0.4f;
        [Tooltip("The child that spins about its local x. Empty spins this whole object.")]
        public Transform spinner;
        public PartHealth health;

        public bool Touching { get; private set; }

        Transform _mount;
        bool _steers;
        float _direction = 1f;
        float _compression;
        float _rollSpeed;
        float _spin;
        float _hub;
        Quaternion _spinnerRest = Quaternion.identity;

        void Awake()
        {
            if (spinner != null)
                _spinnerRest = spinner.localRotation;
        }

        protected override void OnAttached()
        {
            base.OnAttached();
            if (Ship == null)
                return;
            _mount = transform.parent;
            Transform hull = Ship.transform;
            _steers = hull.InverseTransformPoint(_mount.position).z > 0f;
            _direction = Vector3.Dot(_mount.forward, hull.forward) >= 0f ? 1f : -1f;
        }

        public override void Push(in GroundConditions c, float dt)
        {
            Touching = false;
            if (health != null && !health.IsFunctional)
            {
                _hub = -travel * 0.5f;
                return;
            }

            Vector3 up = _mount.up;
            Vector3 anchor = _mount.position + up * (travel * 0.5f);
            float reach = travel + radius;
            if (!Ship.Motor.Probe(anchor, -up, reach, out RaycastHit hit))
            {
                _compression = 0f;
                _hub = -travel * 0.5f;
                return;
            }

            Rigidbody body = Ship.Body;
            float share = body.mass / Mathf.Max(1, Socket.Count);
            float compression = Mathf.Clamp01((reach - hit.distance) / travel);
            float stiffness = 2f * share * Physics.gravity.magnitude / travel;
            float damper = 2f * damping * Mathf.Sqrt(stiffness * share);
            float load = Mathf.Max(0f, stiffness * compression * travel + damper * (compression - _compression) * travel / dt);
            _compression = compression;
            _hub = travel * 0.5f - (hit.distance - radius);

            Quaternion turn = Quaternion.AngleAxis(_steers ? c.steer * steerLock : 0f, up);
            Vector3 forward = Vector3.ProjectOnPlane(turn * Ship.transform.forward, hit.normal).normalized;
            Vector3 side = Vector3.Cross(hit.normal, forward);
            Vector3 velocity = body.GetPointVelocity(hit.point);
            float limit = c.stats.friction * load;
            float sideways = Mathf.Clamp(-Vector3.Dot(velocity, side) * share / dt * c.stats.grip, -limit, limit);
            float along = Mathf.Clamp(c.drive / Mathf.Max(1, Socket.Count), -limit, limit);

            Ship.PushAt(up * load + side * sideways + forward * along, hit.point);
            Ship.Touch();
            Touching = true;
            _rollSpeed = Vector3.Dot(velocity, forward);
        }

        void Update()
        {
            if (Ship == null)
                return;
            _spin = Mathf.Repeat(_spin + _direction * _rollSpeed / radius * Mathf.Rad2Deg * Time.deltaTime, 360f);
            Quaternion steer = Quaternion.Euler(0f, _steers ? Ship.Steering * steerLock : 0f, 0f);
            Quaternion roll = Quaternion.Euler(_spin, 0f, 0f);
            transform.localPosition = Vector3.up * _hub;
            if (spinner == null)
            {
                transform.localRotation = steer * roll;
                return;
            }
            transform.localRotation = steer;
            spinner.localRotation = _spinnerRest * roll;
        }
    }
}
