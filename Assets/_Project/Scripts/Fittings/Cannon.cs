using KeelAndCrown.Parts;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    public class Cannon : VehiclePart
    {
        public Transform yoke;
        public Transform barrel;
        public Transform muzzle;
        [Tooltip("How far the gun turns either side of straight out, degrees. A FiringArc on its socket can narrow this.")]
        public float traverseLimit = 60f;
        public float minElevation = -15f;
        public float maxElevation = 20f;

        public float Traverse { get; private set; }
        public float Elevation { get; private set; }
        public float TraverseLeft { get; private set; }
        public float TraverseRight { get; private set; }
        public float LowestElevation { get; private set; }
        public float HighestElevation { get; private set; }

        Quaternion _yokeRest, _barrelRest;

        void Awake()
        {
            if (yoke != null)
                _yokeRest = yoke.localRotation;
            if (barrel != null)
                _barrelRest = barrel.localRotation;
            FitArc(null);
        }

        protected override void OnAttached() => FitArc(Socket.GetComponent<FiringArc>());

        protected override void OnDetached() => FitArc(null);

        void FitArc(FiringArc arc)
        {
            TraverseLeft = traverseLimit;
            TraverseRight = traverseLimit;
            LowestElevation = minElevation;
            HighestElevation = maxElevation;
            if (arc == null)
                return;

            TraverseLeft = Mathf.Min(traverseLimit, arc.traverseLeft);
            TraverseRight = Mathf.Min(traverseLimit, arc.traverseRight);
            LowestElevation = Mathf.Max(minElevation, arc.minElevation);
            HighestElevation = Mathf.Min(maxElevation, arc.maxElevation);
        }

        public void Aim(float traverse, float elevation)
        {
            Traverse = Mathf.Clamp(traverse, -TraverseLeft, TraverseRight);
            Elevation = Mathf.Clamp(elevation, LowestElevation, HighestElevation);
            if (yoke != null)
                yoke.localRotation = _yokeRest * Quaternion.Euler(0f, Traverse, 0f);
            if (barrel != null)
                barrel.localRotation = _barrelRest * Quaternion.Euler(-Elevation, 0f, 0f);
        }
    }
}
