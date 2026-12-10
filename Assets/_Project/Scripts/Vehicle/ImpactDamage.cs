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
        [Tooltip("How the damage fades towards the reach: 1 fades evenly, higher keeps it near the hit.")]
        public float falloff = 1f;

        void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount == 0 || vehicle.Damage == null)
                return;
            float damage = (collision.impulse.magnitude / vehicle.Mass - threshold) * damagePerSpeed;
            if (damage <= 0f)
                return;
            Vector3 point = Vector3.zero;
            for (int i = 0; i < collision.contactCount; i++)
                point += collision.GetContact(i).point;
            point /= collision.contactCount;
            vehicle.Damage.Apply(point, new DamageSpread { damage = damage, radius = reach, falloff = falloff });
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
