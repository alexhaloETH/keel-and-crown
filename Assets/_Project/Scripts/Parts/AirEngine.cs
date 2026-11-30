using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public class AirEngine : AirContributor
    {
        [Tooltip("Top airspeed this engine gives at full throttle, m/s.")]
        public float topSpeed = 22f;
        [Tooltip("Push this engine gives at full power, N. Divide by the vehicle's mass for its acceleration.")]
        public float thrust = 2000f;
        [Tooltip("The child that spins about its local z with the engine's effort. Optional.")]
        public Transform propeller;
        [Tooltip("Propeller spin at full power, degrees/s.")]
        public float propellerSpin = 1080f;
        public PartHealth health;

        float Condition => health != null ? health.HealthRatio : 1f;
        float _effort;

        public override void Modify(ref AirStats stats)
        {
            stats.maxSpeed = Mathf.Max(stats.maxSpeed, topSpeed * Condition);
            stats.thrust += thrust * Condition;
        }

        public override void Push(in AirConditions conditions, float dt)
        {
            float mine = thrust * Condition;
            float share = conditions.stats.thrust > 0f ? mine / conditions.stats.thrust : 0f;
            float force = conditions.thrust * share;
            _effort = mine > 0f ? force / mine : 0f;
            AirVehicle.PushAt(transform.forward * force, transform.position);
        }

        void Update()
        {
            if (propeller != null)
                propeller.Rotate(0f, 0f, _effort * propellerSpin * Time.deltaTime, Space.Self);
        }
    }
}
