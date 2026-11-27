using System.Collections.Generic;
using KeelAndCrown.Parts;
using KeelAndCrown.World;
using UnityEngine;

namespace KeelAndCrown.Ship
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ShipMotor))]
    // The ship's hub, on the hull root. Everything ship-wide goes through here: controls (from the helm),
    // wind, the list of sockets, and the contributors that shape flight. It forwards and lists; it doesn't do gameplay maths.
    public class Vessel : MonoBehaviour
    {
        public ShipHandling handling;
        [SerializeField] ShipMotor motor;
        [Tooltip("Every socket on this hull. Filled by the Wire Hull context menu.")]
        [SerializeField] ShipSocket[] sockets = new ShipSocket[0];

        public ShipMotor Motor => motor;
        public IReadOnlyList<ShipSocket> Sockets => sockets;
        public ShipStats Stats { get; private set; }
        public Vector3 Wind { get; private set; }
        public Vector3 Force { get; private set; }
        public bool IgnoreWind { get; set; }
        public float Throttle { get; private set; }
        public float Rudder { get; private set; }
        public float Climb { get; private set; }
        public IReadOnlyList<ShipContributor> Contributors => _contributors;
        public event System.Action PartsChanged;

        readonly List<ShipContributor> _contributors = new List<ShipContributor>();

        void Awake()
        {
            if (handling == null || motor == null)
            {
                Debug.LogError($"{name} needs a ShipHandling asset and its ShipMotor assigned.", this);
                enabled = false;
                return;
            }
            Stats = ShipStats.From(handling);
        }

        void OnEnable()
        {
            foreach (ShipSocket socket in sockets)
                socket.Changed += OnSocketChanged;
        }

        void OnDisable()
        {
            foreach (ShipSocket socket in sockets)
                socket.Changed -= OnSocketChanged;
        }

        void OnSocketChanged(ShipSocket _) => PartsChanged?.Invoke();

        // How parts reach each other: vessel.Find<ShipHelm>(). Loops the already-fitted parts, no Unity searches.
        public T Find<T>() where T : class
        {
            foreach (ShipSocket socket in sockets)
                foreach (ShipPart part in socket.Parts)
                    if (part is T match)
                        return match;
            return null;
        }

        public void SetControls(float throttle, float rudder, float climb)
        {
            Throttle = Mathf.Clamp(throttle, -1f, 1f);
            Rudder = Mathf.Clamp(rudder, -1f, 1f);
            Climb = Mathf.Clamp(climb, -1f, 1f);
        }

        public void Register(ShipContributor contributor)
        {
            if (!_contributors.Contains(contributor))
                _contributors.Add(contributor);
        }

        public void Unregister(ShipContributor contributor) => _contributors.Remove(contributor);

        void FixedUpdate() => Step(Time.fixedDeltaTime);

        // Every physics step: wind -> copy handling into stats -> parts Modify stats -> snapshot -> parts add Force -> motor moves the ship.
        void Step(float dt)
        {
            Wind = WindField.Active != null && !IgnoreWind ? WindField.Active.Sample(motor.SimPosition) : Vector3.zero;

            ShipStats stats = ShipStats.From(handling);
            foreach (ShipContributor contributor in _contributors)
                contributor.Modify(ref stats);
            Stats = stats;

            var conditions = new ShipConditions
            {
                stats = stats,
                wind = Wind,
                velocity = motor.Velocity,
                forward = motor.ForwardFlat,
                right = motor.RightFlat,
                speed = motor.Speed,
                drift = motor.Drift,
                verticalSpeed = motor.VerticalSpeed,
                altitude = motor.Altitude,
                heading = motor.Heading,
                yawRate = motor.YawRate,
                grounded = motor.Grounded,
                throttle = Throttle,
                rudder = Rudder,
                climb = Climb,
            };

            Vector3 force = Vector3.zero;
            foreach (ShipContributor contributor in _contributors)
                force += contributor.Force(conditions);
            Force = force;

            motor.Step(conditions, force, dt);
        }

        [ContextMenu("Toggle Wind")]
        void ToggleWind() => IgnoreWind = !IgnoreWind;

        [ContextMenu("Wire Hull")]
        // Editor helper (right-click the Vessel): saves the motor and every socket into the prefab, and points each socket back here.
        public void WireHull()
        {
            motor = GetComponent<ShipMotor>();
            sockets = GetComponentsInChildren<ShipSocket>(true);
            foreach (ShipSocket socket in sockets)
            {
                socket.vessel = this;
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(socket);
#endif
            }
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
