using UnityEngine;

namespace KeelAndCrown.Parts
{
    [DisallowMultipleComponent]
    public class SocketRepairSection : MonoBehaviour
    {
        [Tooltip("The station fitted in this socket also repairs the parts fitted in these sockets.")]
        public VehicleSocket[] sockets = new VehicleSocket[0];
    }
}
