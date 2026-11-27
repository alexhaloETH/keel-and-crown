using KeelAndCrown.Parts;
using UnityEngine;

namespace KeelAndCrown.Ship
{
    // A ShipPart that changes how the ship FLIES (sail, engine, lift cell). Use this instead of ShipPart when the part
    // affects movement. It registers with the AirShip automatically, and the AirShip calls it every physics step.
    public abstract class AirContributor : ShipPart
    {
        protected override void OnAttached()
        {
            if (isActiveAndEnabled && Vehicle is AirShip ship)
                ship.Register(this);
        }

        protected override void OnDetached()
        {
            if (Vehicle is AirShip ship)
                ship.Unregister(this);
        }

        protected virtual void OnEnable()
        {
            if (Vehicle is AirShip ship)
                ship.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (Vehicle is AirShip ship)
                ship.Unregister(this);
        }

        // Change the ship's NUMBERS for this step (an engine sets maxSpeed, a damaged rudder lowers turnRate).
        // Runs first, on a fresh copy of the handling asset, so changes never stick between steps.
        public virtual void Modify(ref AirStats stats)
        {
        }

        // PUSH the ship this step, in m/s², ship-local: x = right, y = up, z = forward (a sail pushes +z in a tailwind).
        // Return Vector3.zero if the part only uses Modify.
        public abstract Vector3 Force(in AirConditions conditions);
    }
}
