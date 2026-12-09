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

        [Tooltip("Parts of this station's own prefab it repairs. Parts in other sockets come from a SocketRepairSection on this station's socket.")]
        public PartHealth[] repairableParts;

        public Transform Stand => standPoint != null ? standPoint : transform;
        public abstract InputActionMap Map { get; }
        public virtual string Hud => null;
        public string DisplayName => Socket != null && Socket.Fitted != null ? Socket.Fitted.displayName : name;

        public IReadOnlyList<(PartHealth health, string name)> Repairs
        {
            get
            {
                if (_stale)
                    Collect();
                return _repairs;
            }
        }

        public int Damaged
        {
            get
            {
                int count = 0;
                foreach (var (health, _) in Repairs)
                    if (health != null && health.HealthRatio < 1f)
                        count++;
                return count;
            }
        }

        public bool Worst(out PartHealth worst, out string worstName)
        {
            worst = null;
            worstName = null;
            float lowest = 1f;
            foreach (var (health, partName) in Repairs)
            {
                if (health != null && health.HealthRatio < lowest)
                {
                    worst = health;
                    worstName = partName;
                    lowest = health.HealthRatio;
                }
            }
            return worst != null;
        }

        public static IReadOnlyList<StationDriver> All => _all;
        static readonly List<StationDriver> _all = new List<StationDriver>();

        readonly List<(PartHealth health, string name)> _repairs = new List<(PartHealth, string)>();
        SocketRepairSection _section;
        bool _stale = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _all.Clear();

        protected virtual void OnEnable() => _all.Add(this);
        protected virtual void OnDisable() => _all.Remove(this);

        protected override void OnAttached()
        {
            Socket.TryGetComponent(out _section);
            if (Vehicle != null)
                Vehicle.PartsChanged += MarkStale;
            _stale = true;
        }

        protected override void OnDetached()
        {
            if (Vehicle != null)
                Vehicle.PartsChanged -= MarkStale;
            _section = null;
            _stale = true;
        }

        void MarkStale() => _stale = true;

        void Collect()
        {
            _stale = false;
            _repairs.Clear();
            if (repairableParts != null)
                foreach (PartHealth part in repairableParts)
                    if (part != null)
                        _repairs.Add((part, DisplayName));
            if (_section == null)
                return;
            foreach (VehicleSocket socket in _section.sockets)
            {
                if (socket == null || socket.Fitted == null)
                    continue;
                foreach (GameObject instance in socket.Instances)
                    if (instance != null && instance.TryGetComponent(out PartHealth health))
                        _repairs.Add((health, socket.Fitted.displayName));
            }
        }

        public abstract void Begin(PlayerWalker player);
        public abstract void Tick();
        public abstract void End();
    }
}
