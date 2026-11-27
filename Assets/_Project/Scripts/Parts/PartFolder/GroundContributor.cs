using KeelAndCrown.Parts;
using UnityEngine;

namespace KeelAndCrown.Ship
{
    public abstract class GroundContributor : ShipPart
    {
        protected override void OnAttached()
        {
            if (isActiveAndEnabled && Vehicle is GroundShip ship)
                ship.Register(this);
        }

        protected override void OnDetached()
        {
            if (Vehicle is GroundShip ship)
                ship.Unregister(this);
        }

        protected virtual void OnEnable()
        {
            if (Vehicle is GroundShip ship)
                ship.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (Vehicle is GroundShip ship)
                ship.Unregister(this);
        }

        public virtual void Modify(ref GroundStats stats)
        {
        }

        public virtual Vector3 Force(in GroundConditions conditions) => Vector3.zero;
    }
}
