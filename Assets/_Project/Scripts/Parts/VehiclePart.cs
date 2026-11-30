using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Parts
{
    // Base for anything that sits in a socket and needs to know which vehicle it's on.
    // Use it for parts that DO something but don't change how the vehicle moves (helm, cannon, a future inventory hatch).
    // Put it on the ROOT of the part prefab: the socket hands it Socket + Vehicle when fitted (Attach) and takes them back when removed (Detach).
    public abstract class VehiclePart : MonoBehaviour
    {
        public VehicleSocket Socket { get; private set; }
        public Vehicle Vehicle { get; private set; }

        public void Attach(VehicleSocket socket)
        {
            Socket = socket;
            Vehicle = socket.vehicle;
            OnAttached();
        }

        public void Detach()
        {
            OnDetached();
            Socket = null;
            Vehicle = null;
        }

        // Override these instead of Awake/OnDestroy when you need the vehicle: Vehicle is only set from here on.
        protected virtual void OnAttached()
        {
        }

        protected virtual void OnDetached()
        {
        }
    }
}
