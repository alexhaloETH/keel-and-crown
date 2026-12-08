using System.Collections.Generic;
using KeelAndCrown.Parts;
using KeelAndCrown.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeelAndCrown.Player
{
    public abstract class StationDriver : VehiclePart
    {
        [Tooltip("Shown in the prompt as \"E  <label>\".")]
        public string label = "use";
        [Tooltip("Where the player stands, facing along its forward.")]
        public Transform standPoint;

        [Tooltip("Parts this station controls and can repair.")]
        public PartHealth[] repairableParts;

        public Transform Stand => standPoint != null ? standPoint : transform;
        public abstract InputActionMap Map { get; }
        public virtual string Hud => null;

        public static IReadOnlyList<StationDriver> All => _all;
        static readonly List<StationDriver> _all = new List<StationDriver>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _all.Clear();

        protected virtual void OnEnable() => _all.Add(this);
        protected virtual void OnDisable() => _all.Remove(this);

        public abstract void Begin(PlayerWalker player);
        public abstract void Tick();
        public abstract void End();
    }
}
