using UnityEngine;

namespace KeelAndCrown.Ship
{
    public class Wheel : GroundContributor
    {
        [Tooltip("Rolling radius, m. Sets how fast the wheel spins.")]
        public float radius = 1f;
        [Tooltip("How far the wheel turns at full helm, degrees. Only wheels mounted ahead of the vehicle's middle steer.")]
        public float steerLock = 25f;
        [Tooltip("The child that spins about its local x. Empty spins this whole object.")]
        public Transform spinner;
        public PartHealth health;

        GroundShip _ship;
        bool _steers;
        float _direction = 1f;
        float _spin;
        Quaternion _spinnerRest = Quaternion.identity;

        void Awake()
        {
            if (spinner != null)
                _spinnerRest = spinner.localRotation;
        }

        protected override void OnAttached()
        {
            base.OnAttached();
            _ship = Vehicle as GroundShip;
            if (_ship == null)
                return;
            Transform hull = _ship.transform;
            _steers = hull.InverseTransformPoint(transform.position).z > 0f;
            _direction = Vector3.Dot(transform.forward, hull.forward) >= 0f ? 1f : -1f;
        }

        protected override void OnDetached()
        {
            base.OnDetached();
            _ship = null;
        }

        public override void Modify(ref GroundStats stats)
        {
            float condition = health != null ? health.HealthRatio : 1f;
            stats.traction += condition / Mathf.Max(1, Socket.Count);
        }

        void Update()
        {
            if (_ship == null)
                return;
            _spin = Mathf.Repeat(_spin + _direction * _ship.Motor.Speed / radius * Mathf.Rad2Deg * Time.deltaTime, 360f);
            Quaternion steer = Quaternion.Euler(0f, _steers ? _ship.Steering * steerLock : 0f, 0f);
            Quaternion roll = Quaternion.Euler(_spin, 0f, 0f);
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
