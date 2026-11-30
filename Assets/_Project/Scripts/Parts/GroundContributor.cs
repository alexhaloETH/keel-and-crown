using KeelAndCrown.Parts;

namespace KeelAndCrown.Vehicles
{
    public abstract class GroundContributor : VehiclePart
    {
        protected GroundVehicle GroundVehicle { get; private set; }

        protected override void OnAttached()
        {
            GroundVehicle = Vehicle as GroundVehicle;
            if (isActiveAndEnabled && GroundVehicle != null)
                GroundVehicle.Register(this);
        }

        protected override void OnDetached()
        {
            if (GroundVehicle != null)
                GroundVehicle.Unregister(this);
            GroundVehicle = null;
        }

        protected virtual void OnEnable()
        {
            if (GroundVehicle != null)
                GroundVehicle.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (GroundVehicle != null)
                GroundVehicle.Unregister(this);
        }

        public virtual void Modify(ref GroundStats stats)
        {
        }

        public virtual void Push(in GroundConditions conditions, float dt)
        {
        }
    }
}
