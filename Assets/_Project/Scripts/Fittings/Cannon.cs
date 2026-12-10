using KeelAndCrown.Parts;
using KeelAndCrown.Weapons;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    public class Cannon : VehiclePart
    {
        public Transform yoke;
        public Transform barrel;
        public Transform muzzle;
        [Tooltip("How far the gun turns either side of straight out, degrees. A FiringArc on its socket can narrow this.")]
        public float traverseLimit = 60f;
        public float minElevation = -15f;
        public float maxElevation = 20f;
        [Tooltip("What this gun fires.")]
        public ProjectileDefinition projectile;
        [Tooltip("Time between shots, s.")]
        public float cooldown = 4f;
        [Tooltip("This gun's own health. A destroyed gun won't fire.")]
        [SerializeField] PartHealth health;

        public float Traverse { get; private set; }
        public float Elevation { get; private set; }
        public float TraverseLeft { get; private set; }
        public float TraverseRight { get; private set; }
        public float LowestElevation { get; private set; }
        public float HighestElevation { get; private set; }
        public float Reloading => Mathf.Max(0f, _ready - Time.time);
        public bool Broken => health != null && !health.IsFunctional;

        Quaternion _yokeRest, _barrelRest;
        float _ready;

        void Awake()
        {
            if (yoke != null)
                _yokeRest = yoke.localRotation;
            if (barrel != null)
                _barrelRest = barrel.localRotation;
            FitArc(null);
        }

        protected override void OnAttached() => FitArc(Socket.GetComponent<FiringArc>());

        protected override void OnDetached() => FitArc(null);

        void FitArc(FiringArc arc)
        {
            TraverseLeft = traverseLimit;
            TraverseRight = traverseLimit;
            LowestElevation = minElevation;
            HighestElevation = maxElevation;
            if (arc == null)
                return;

            TraverseLeft = Mathf.Min(traverseLimit, arc.traverseLeft);
            TraverseRight = Mathf.Min(traverseLimit, arc.traverseRight);
            LowestElevation = Mathf.Max(minElevation, arc.minElevation);
            HighestElevation = Mathf.Min(maxElevation, arc.maxElevation);
        }

        public void Aim(float traverse, float elevation)
        {
            Traverse = Mathf.Clamp(traverse, -TraverseLeft, TraverseRight);
            Elevation = Mathf.Clamp(elevation, LowestElevation, HighestElevation);
            if (yoke != null)
                yoke.localRotation = _yokeRest * Quaternion.Euler(0f, Traverse, 0f);
            if (barrel != null)
                barrel.localRotation = _barrelRest * Quaternion.Euler(-Elevation, 0f, 0f);
        }

        public Projectile Fire()
        {
            if (projectile == null || Vehicle == null || Broken || Time.time < _ready)
                return null;
            _ready = Time.time + cooldown;

            Vector3 tip = OnBody(muzzle.position);
            Vector3 direction = (tip - OnBody(barrel.position)).normalized;
            Projectile shot = Instantiate(projectile.prefab, tip, Quaternion.LookRotation(direction));
            shot.Launch(projectile, tip, Vehicle.Body.GetPointVelocity(tip) + direction * projectile.speed, Vehicle.Body);
            Vehicle.PushAt(-direction * (projectile.recoil / Time.fixedDeltaTime), OnBody(transform.position));
            return shot;
        }

        Vector3 OnBody(Vector3 world)
        {
            Transform hull = Vehicle.transform;
            Rigidbody body = Vehicle.Body;
            return body.position + body.rotation * (Quaternion.Inverse(hull.rotation) * (world - hull.position));
        }
    }
}
