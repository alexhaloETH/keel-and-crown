using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    public class Cannon : MonoBehaviour
    {
        public Transform yoke;
        public Transform barrel;
        public Transform muzzle;
        [Tooltip("How far the gun turns either side of straight out, degrees.")]
        public float traverseLimit = 60f;
        public float minElevation = -15f;
        public float maxElevation = 20f;

        public float Traverse { get; private set; }
        public float Elevation { get; private set; }

        Quaternion _yokeRest, _barrelRest;

        void Awake()
        {
            if (yoke != null)
                _yokeRest = yoke.localRotation;
            if (barrel != null)
                _barrelRest = barrel.localRotation;
        }

        public void Aim(float traverse, float elevation)
        {
            Traverse = Mathf.Clamp(traverse, -traverseLimit, traverseLimit);
            Elevation = Mathf.Clamp(elevation, minElevation, maxElevation);
            if (yoke != null)
                yoke.localRotation = _yokeRest * Quaternion.Euler(0f, Traverse, 0f);
            if (barrel != null)
                barrel.localRotation = _barrelRest * Quaternion.Euler(-Elevation, 0f, 0f);
        }
    }
}
