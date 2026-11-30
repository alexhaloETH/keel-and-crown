using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DisallowMultipleComponent]
    public class DeckArea : MonoBehaviour
    {
        [Tooltip("Walkable outline in the vehicle's local x/z, counter-clockwise seen from above.")]
        public Vector2[] outline = new Vector2[0];
        [Tooltip("Height of the deck surface in the vehicle's local space.")]
        public float deckHeight;

        public Vector2 Clamp(Vector2 point, float radius)
        {
            int count = outline.Length;
            if (count < 3)
                return point;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector2 a = outline[i];
                    Vector2 edge = (outline[(i + 1) % count] - a).normalized;
                    Vector2 inward = new Vector2(-edge.y, edge.x);
                    float depth = Vector2.Dot(point - a, inward);
                    if (depth < radius)
                        point += inward * (radius - depth);
                }
            }
            return point;
        }

        void OnDrawGizmosSelected()
        {
            if (outline.Length < 2)
                return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i];
                Vector2 b = outline[(i + 1) % outline.Length];
                Gizmos.DrawLine(
                    transform.TransformPoint(new Vector3(a.x, deckHeight + 0.05f, a.y)),
                    transform.TransformPoint(new Vector3(b.x, deckHeight + 0.05f, b.y)));
            }
        }
    }
}
