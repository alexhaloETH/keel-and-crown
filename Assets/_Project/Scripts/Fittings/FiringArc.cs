using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    public class FiringArc : MonoBehaviour
    {
        [Tooltip("How far a gun fitted here may turn to its left, degrees. Narrows the gun's own limit, never widens it.")]
        public float traverseLeft = 10f;
        [Tooltip("How far a gun fitted here may turn to its right, degrees.")]
        public float traverseRight = 10f;
        [Tooltip("Lowest a gun fitted here may point, degrees (negative is down).")]
        public float minElevation = -7f;
        [Tooltip("Highest a gun fitted here may point, degrees.")]
        public float maxElevation = 11f;

        [Header("Gizmo")]
        [Tooltip("Height of the gun's turning point above the socket, m.")]
        public float pivotHeight = 0.75f;
        [Tooltip("How far the wedge reaches, m.")]
        public float length = 2f;

        void OnDrawGizmosSelected()
        {
            Vector3 pivot = transform.TransformPoint(0f, pivotHeight, 0f);
            Vector3 Ray(float yaw, float pitch) => transform.rotation * Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * length;

            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Vector3 left = Ray(-traverseLeft, 0f), right = Ray(traverseRight, 0f);
            Gizmos.DrawLine(pivot, pivot + left);
            Gizmos.DrawLine(pivot, pivot + right);
            Gizmos.DrawLine(pivot + left, pivot + right);

            Gizmos.color = new Color(1f, 0.9f, 0.2f);
            Vector3 low = Ray(0f, minElevation), high = Ray(0f, maxElevation);
            Gizmos.DrawLine(pivot, pivot + low);
            Gizmos.DrawLine(pivot, pivot + high);
            Gizmos.DrawLine(pivot + low, pivot + high);
        }
    }
}
