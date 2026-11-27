using KeelAndCrown.Parts;

namespace KeelAndCrown.Ship
{
    public abstract class GroundContributor : ShipPart
    {
        protected GroundShip Ship { get; private set; }

        protected override void OnAttached()
        {
            Ship = Vehicle as GroundShip;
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

        public virtual void Modify(ref GroundStats stats)
        {
        }

        public virtual void Push(in GroundConditions conditions, float dt)
        {
        }
    }
}
