using System;
using UnityEngine;

namespace KeelAndCrown.Characters
{
    [Serializable]
    public struct BodyStats
    {
        [Tooltip("Hit points.")]
        public float maxHealth;
        [Tooltip("Share of fire damage ignored, 0 to 1. 1 never burns.")]
        public float fireResistance;

        public static BodyStats operator +(BodyStats a, BodyStats b) => new BodyStats
        {
            maxHealth = a.maxHealth + b.maxHealth,
            fireResistance = a.fireResistance + b.fireResistance,
        };

        public BodyStats Clamped() => new BodyStats
        {
            maxHealth = Mathf.Max(1f, maxHealth),
            fireResistance = Mathf.Clamp01(fireResistance),
        };
    }
}
