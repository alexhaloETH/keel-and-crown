using UnityEngine;

namespace KeelAndCrown.Ship
{
    [RequireComponent(typeof(PartHealth))]
    // Example contributor: only uses Force. Pushes along the keel by the true wind from astern, scaled by its own health.
    public class SailContributor : ShipContributor
    {
        [Tooltip("Push along the keel per m/s of wind from astern, m/s² per m/s. A headwind pushes back.")]
        public float thrust = 0.15f;
        public PartHealth health;

        public override Vector3 Force(in ShipConditions conditions)
        {
            float tailwind = conditions.wind.x * conditions.forward.x + conditions.wind.z * conditions.forward.z;
            return new Vector3(0f, 0f, tailwind * thrust * health.HealthRatio);
        }
    }
}
