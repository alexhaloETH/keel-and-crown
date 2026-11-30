using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public class LiftCell : AirContributor
    {
        [Tooltip("Weight this cell can hold up at full lift, kg.")]
        public float lift = 750f;
        public PartHealth health;

        float Condition => health != null ? health.HealthRatio : 1f;

        public override void Modify(ref AirStats stats) => stats.lift += lift * Condition;

        public override void Push(in AirConditions conditions, float dt)
        {
            float force = conditions.liftShare * lift * Condition * Physics.gravity.magnitude;
            AirVehicle.PushAt(Vector3.up * force, transform.position);
        }
    }
}
