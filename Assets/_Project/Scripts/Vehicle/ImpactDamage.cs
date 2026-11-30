using System.Collections.Generic;
using KeelAndCrown.Parts;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [RequireComponent(typeof(Vehicle))]
    public class ImpactDamage : MonoBehaviour
    {
        [Tooltip("Filled when the component is added, or by Wire.")]
        [SerializeField] Vehicle vehicle;
        [Tooltip("A hit that changes the hull's speed by less than this does no damage, m/s.")]
        public float threshold = 3f;
        [Tooltip("Damage a part right at the hit takes for each m/s of speed change above the threshold.")]
        public float damagePerSpeed = 10f;
        [Tooltip("Parts further than this from the hit take no damage, m.")]
        public float reach = 6f;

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

        void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0)
                return;
            Vector3 point = Vector3.zero;
            for (int i = 0; i < collision.contactCount; i++)
                point += collision.GetContact(i).point;
            point /= collision.contactCount;
            float speedChange = collision.impulse.magnitude / vehicle.Mass;

            foreach (PartHealth part in _parts)
            {
                if (!part.IsFunctional)
                    continue;
                float damage = DamageFor(speedChange, Vector3.Distance(point, part.transform.position));
                if (damage <= 0f)
                    continue;
                part.TakeDamage(damage);
                PartDamaged?.Invoke(part, damage);
            }
        }

        float DamageFor(float speedChange, float distance)
        {
            // TODO
            return 0f;
        }

        void Reset() => Wire();

        [ContextMenu("Wire")]
        public void Wire()
        {
            vehicle = GetComponent<Vehicle>();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
