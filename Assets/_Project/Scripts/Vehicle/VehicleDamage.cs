using System.Collections.Generic;
using KeelAndCrown.Parts;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Vehicle))]
    public class VehicleDamage : MonoBehaviour
    {
        [Tooltip("Filled when the component is added, or by Wire.")]
        [SerializeField] Vehicle vehicle;
        [Tooltip("The hull's own health on this root. It takes every hit as if it stood at the hit point. Filled by Wire.")]
        [SerializeField] PartHealth hull;

        public PartHealth Hull => hull;
        public event System.Action<PartHealth, float> PartDamaged;

        readonly List<PartHealth> _parts = new List<PartHealth>();

        void OnEnable() => vehicle.PartsChanged += Collect;

        void OnDisable() => vehicle.PartsChanged -= Collect;

        void Start() => Collect();

        void Collect()
        {
            _parts.Clear();
            foreach (VehicleSocket socket in vehicle.Sockets)
                foreach (GameObject instance in socket.Instances)
                    _parts.AddRange(instance.GetComponentsInChildren<PartHealth>());
        }

        public void Apply(Vector3 point, DamageSpread spread)
        {
            Rigidbody body = vehicle.Body;
            Vector3 hit = Quaternion.Inverse(body.rotation) * (point - body.position);
            if (hull != null)
                Hit(hull, spread, 0f);
            foreach (PartHealth part in _parts)
                Hit(part, spread, Vector3.Distance(hit, Quaternion.Inverse(transform.rotation) * (part.transform.position - transform.position)));
        }

        void Hit(PartHealth part, DamageSpread spread, float distance)
        {
            if (!part.IsFunctional)
                return;
            float damage = DamageFor(spread, distance);
            if (damage <= 0f)
                return;
            part.TakeDamage(damage);
            PartDamaged?.Invoke(part, damage);
        }

        float DamageFor(DamageSpread spread, float distance)
        {
            if (distance >= spread.radius)
                return distance <= 0f ? spread.damage : 0f;
            return spread.damage * Mathf.Pow(1f - distance / spread.radius, spread.falloff);
        }

        void Reset() => Wire();

        [ContextMenu("Wire")]
        public void Wire()
        {
            vehicle = GetComponent<Vehicle>();
            hull = GetComponent<PartHealth>();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
