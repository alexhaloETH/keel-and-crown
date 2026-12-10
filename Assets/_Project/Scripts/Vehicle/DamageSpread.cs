using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [System.Serializable]
    public struct DamageSpread
    {
        [Tooltip("Damage taken right at the hit point.")]
        public float damage;
        [Tooltip("Parts further than this from the hit take none, m.")]
        public float radius;
        [Tooltip("How damage fades towards the radius: 1 fades evenly, higher keeps it near the hit (little spalling), lower spreads it wide (a blast).")]
        public float falloff;
    }
}
