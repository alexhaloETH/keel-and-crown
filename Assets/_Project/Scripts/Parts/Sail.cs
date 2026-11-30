using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [RequireComponent(typeof(PartHealth))]
    // Example contributor: only uses Push. Pushes along the keel by the true wind from astern, at the sail, scaled by its own health.
    public class Sail : AirContributor
    {
        [Tooltip("Push along the keel per m/s of wind from astern, N per m/s. A headwind pushes back.")]
        public float thrust = 150f;
        public PartHealth health;

        public override void Push(in AirConditions conditions, float dt)
        {
            float tailwind = conditions.wind.x * conditions.forward.x + conditions.wind.z * conditions.forward.z;
            AirVehicle.PushAt(conditions.forward * (tailwind * thrust * health.HealthRatio), transform.position);
        }
    }
}
