using System.Collections.Generic;
using KeelAndCrown.Parts;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    // The vehicle's hub, on the hull root: controls (from the helm), the list of sockets and the vehicle's weight.
    // It forwards and lists; it doesn't do gameplay maths.
    public abstract class Vehicle : MonoBehaviour
    {
        [Tooltip("Every socket on this hull. Filled by the Wire Hull context menu.")]
        [SerializeField] VehicleSocket[] sockets = new VehicleSocket[0];
        [Tooltip("Weight of the bare hull, kg. Fitted parts add theirs.")]
        public float hullMass = 1000f;
        [Tooltip("Centre of mass in the hull's local space. Lower is steadier.")]
        public Vector3 centerOfMass;
        [Tooltip("Filled by Wire Hull. Empty on a vehicle that doesn't use physics.")]
        [SerializeField] Rigidbody body;
        [Tooltip("Where boarding puts you, facing along its forward. Wire Hull fills it from a child named BoardPoint.")]
        [SerializeField] Transform boardPoint;
        [Tooltip("Takes hits on this vehicle to its hull and the parts near them. Filled by Wire Hull.")]
        [SerializeField] VehicleDamage damage;

        public IReadOnlyList<VehicleSocket> Sockets => sockets;
        public Rigidbody Body => body;
        public Transform BoardPoint => boardPoint;
        public VehicleDamage Damage => damage;
        public float Mass => body != null ? body.mass : hullMass;
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public float Climb { get; private set; }
        public abstract float Steering { get; }
        public event System.Action PartsChanged;

        static readonly Dictionary<Rigidbody, Vehicle> _byBody = new Dictionary<Rigidbody, Vehicle>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _byBody.Clear();

        public static Vehicle Of(Rigidbody body) =>
            body != null && _byBody.TryGetValue(body, out Vehicle vehicle) ? vehicle : null;

        protected virtual void OnEnable()
        {
            if (body != null)
                _byBody[body] = this;
            foreach (VehicleSocket socket in sockets)
                socket.Changed += OnSocketChanged;
        }

        protected virtual void OnDisable()
        {
            if (body != null)
                _byBody.Remove(body);
            foreach (VehicleSocket socket in sockets)
                socket.Changed -= OnSocketChanged;
        }

        protected virtual void Start() => Weigh();

        void OnSocketChanged(VehicleSocket _)
        {
            Weigh();
            PartsChanged?.Invoke();
        }

        void Weigh()
        {
            if (body == null)
                return;
            float mass = hullMass;
            foreach (VehicleSocket socket in sockets)
                if (socket.Fitted != null)
                    mass += socket.Fitted.mass * socket.Instances.Count;
            body.mass = Mathf.Max(1f, mass);
            body.centerOfMass = centerOfMass;
        }

        // How parts reach each other: vehicle.Find<Helm>(). Loops the already-fitted parts, no Unity searches.
        public T Find<T>() where T : class
        {
            foreach (VehicleSocket socket in sockets)
                foreach (VehiclePart part in socket.Parts)
                    if (part is T match)
                        return match;
            return null;
        }

        public void FindAll<T>(List<T> results) where T : class
        {
            results.Clear();
            foreach (VehicleSocket socket in sockets)
                foreach (VehiclePart part in socket.Parts)
                    if (part is T match)
                        results.Add(match);
        }

        public void SetControls(float throttle, float steer, float climb)
        {
            Throttle = Mathf.Clamp(throttle, -1f, 1f);
            Steer = Mathf.Clamp(steer, -1f, 1f);
            Climb = Mathf.Clamp(climb, -1f, 1f);
        }

        public virtual void PushAt(Vector3 force, Vector3 point) => body.AddForceAtPosition(force, point, ForceMode.Force);

        [ContextMenu("Wire Hull")]
        // Editor helper (right-click the vehicle): saves the body, motor and every socket into the prefab, and points each socket back here.
        public void WireHull()
        {
            body = GetComponent<Rigidbody>();
            boardPoint = transform.Find("BoardPoint");
            damage = GetComponent<VehicleDamage>();
            WireMotor();
            sockets = GetComponentsInChildren<VehicleSocket>(true);
            foreach (VehicleSocket socket in sockets)
            {
                socket.vehicle = this;
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(socket);
#endif
            }
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        protected abstract void WireMotor();
    }
}
