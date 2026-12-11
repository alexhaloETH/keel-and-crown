using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public static class Rays
    {
        static readonly RaycastHit[] Hits = new RaycastHit[16];

        public static bool Nearest(Vector3 from, Vector3 direction, float distance, int mask, Rigidbody skip, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(from, direction, Hits, distance, mask, QueryTriggerInteraction.Ignore);
            nearest = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (skip != null && Hits[i].rigidbody == skip)
                    continue;
                if (!found || Hits[i].distance < nearest.distance)
                {
                    nearest = Hits[i];
                    found = true;
                }
            }
            return found;
        }
    }
}
