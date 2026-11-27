using KeelAndCrown.Ship;
using UnityEngine;

namespace KeelAndCrown.Parts
{
    // Base for anything that sits in a socket and needs to know which ship it's on.
    // Use it for parts that DO something but don't change how the ship flies (helm, cannon, a future inventory hatch).
    // Put it on the ROOT of the part prefab: the socket hands it Socket + Vessel when fitted (Attach) and takes them back when removed (Detach).
    public abstract class ShipPart : MonoBehaviour
    {
        public ShipSocket Socket { get; private set; }
        public Vessel Vessel { get; private set; }

        public void Attach(ShipSocket socket)
        {
            Socket = socket;
            Vessel = socket.vessel;
            OnAttached();
        }

        public void Detach()
        {
            OnDetached();
            Socket = null;
            Vessel = null;
        }

        // Override these instead of Awake/OnDestroy when you need the ship: Vessel is only set from here on.
        protected virtual void OnAttached()
        {
        }

        protected virtual void OnDetached()
        {
        }
    }
}
