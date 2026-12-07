using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [RequireComponent(typeof(PartHealth))]
    // Example contributor: only uses Push. Pushes along the keel by the apparent wind from astern, at the sail, scaled by how far it's raised and its health.
    public class Sail : AirContributor
    {
        [Tooltip("Push along the keel per m/s of apparent wind from astern, N per m/s. Apparent wind is the wind minus the vehicle's own velocity, so outrunning the wind or sailing into it pushes back.")]
        public float thrust = 150f;
        [Tooltip("How fast the sail raises or lowers, share of full per second.")]
        public float hoistSpeed = 0.5f;
        [Tooltip("How far the sail starts raised, 0 furled to 1 full.")]
        [Range(0f, 1f)] public float startRaised = 1f;
        [Tooltip("The sail cloth. It shortens toward its top edge as the sail is lowered.")]
        public Transform cloth;
        public PartHealth health;

        public float Raised { get; private set; }
        public float ApparentTailwind { get; private set; }
        public float Force { get; private set; }

        Vector3 _clothPosition, _clothScale;

        void Awake()
        {
            if (cloth != null)
            {
                _clothPosition = cloth.localPosition;
                _clothScale = cloth.localScale;
            }
            SetRaised(startRaised);
        }

        public void Hoist(float direction, float dt) => SetRaised(Raised + direction * hoistSpeed * dt);

        public void SetRaised(float amount)
        {
            Raised = Mathf.Clamp01(amount);
            if (cloth == null)
                return;
            float shown = Mathf.Max(Raised, 0.05f);
            float top = _clothPosition.y + _clothScale.y * 0.5f;
            cloth.localScale = new Vector3(_clothScale.x, _clothScale.y * shown, _clothScale.z);
            cloth.localPosition = new Vector3(_clothPosition.x, top - _clothScale.y * shown * 0.5f, _clothPosition.z);
        }

        public override void Push(in AirConditions conditions, float dt)
        {
            Vector3 apparent = conditions.wind - conditions.velocity;
            ApparentTailwind = apparent.x * conditions.forward.x + apparent.z * conditions.forward.z;
            Force = ApparentTailwind * thrust * Raised * health.HealthRatio;
            AirVehicle.PushAt(conditions.forward * Force, transform.position);
        }
    }
}
