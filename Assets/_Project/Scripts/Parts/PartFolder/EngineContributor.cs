using UnityEngine;

namespace KeelAndCrown.Ship
{
    public class EngineContributor : GroundContributor
    {
        [Tooltip("Top speed this engine gives at full throttle, m/s.")]
        public float topSpeed = 12f;
        [Tooltip("Acceleration this engine gives, m/s².")]
        public float power = 2.5f;
        public PartHealth health;

        public override void Modify(ref GroundStats stats)
        {
            float condition = health != null ? health.HealthRatio : 1f;
            stats.maxSpeed += topSpeed * condition;
            stats.acceleration += power * condition;
        }
    }
}
