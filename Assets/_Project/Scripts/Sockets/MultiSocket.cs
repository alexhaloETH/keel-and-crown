using UnityEngine;

namespace KeelAndCrown.Parts
{
    public class MultiSocket : VehicleSocket
    {
        [Tooltip("One copy of the fitted part goes on each mount. Mounts on the left are turned 180° so the part faces out.")]
        public Transform[] mounts = new Transform[0];

        protected override int MountCount => mounts.Length;
        protected override Transform Mount(int index) => mounts[index];
    }
}
