using KeelAndCrown.Parts;

namespace KeelAndCrown.Ship
{
    // A ShipPart that changes how the ship FLIES (sail, engine, lift cell). Use this instead of ShipPart when the part
    // affects movement. It registers with the AirShip automatically, and the AirShip calls it every physics step.
    public abstract class AirContributor : ShipPart
    {
        protected AirShip Ship { get; private set; }

        protected override void OnAttached()
        {
            Ship = Vehicle as AirShip;
            if (isActiveAndEnabled && Ship != null)
                Ship.Register(this);
        }

        protected override void OnDetached()
        {
            if (Ship != null)
                Ship.Unregister(this);
            Ship = null;
        }

        protected virtual void OnEnable()
        {
            if (Ship != null)
                Ship.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (Ship != null)
                Ship.Unregister(this);
        }

        // Change the ship's NUMBERS for this step (an engine adds thrust, a lift cell adds lift).
        // Runs first, on a fresh copy of the handling asset, so changes never stick between steps.
        public virtual void Modify(ref AirStats stats)
        {
        }

        // PUSH the ship this step through Ship.PushAt(force in N, world point). Where you push decides how it tilts.
        public virtual void Push(in AirConditions conditions, float dt)
        {
        }
    }
}
