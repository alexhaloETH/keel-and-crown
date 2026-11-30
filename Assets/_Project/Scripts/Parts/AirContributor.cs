using KeelAndCrown.Parts;

namespace KeelAndCrown.Vehicles
{
    // A VehiclePart that changes how the vehicle FLIES (sail, engine, lift cell). Use this instead of VehiclePart when the part
    // affects movement. It registers with the AirVehicle automatically, and the AirVehicle calls it every physics step.
    public abstract class AirContributor : VehiclePart
    {
        protected AirVehicle AirVehicle { get; private set; }

        protected override void OnAttached()
        {
            AirVehicle = Vehicle as AirVehicle;
            if (isActiveAndEnabled && AirVehicle != null)
                AirVehicle.Register(this);
        }

        protected override void OnDetached()
        {
            if (AirVehicle != null)
                AirVehicle.Unregister(this);
            AirVehicle = null;
        }

        protected virtual void OnEnable()
        {
            if (AirVehicle != null)
                AirVehicle.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (AirVehicle != null)
                AirVehicle.Unregister(this);
        }

        // Change the vehicle's NUMBERS for this step (an engine adds thrust, a lift cell adds lift).
        // Runs first, on a fresh copy of the handling asset, so changes never stick between steps.
        public virtual void Modify(ref AirStats stats)
        {
        }

        // PUSH the vehicle this step through AirVehicle.PushAt(force in N, world point). Where you push decides how it tilts.
        public virtual void Push(in AirConditions conditions, float dt)
        {
        }
    }
}
