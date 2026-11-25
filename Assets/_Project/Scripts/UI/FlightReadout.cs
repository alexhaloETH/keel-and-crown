using KeelAndCrown.Parts;
using KeelAndCrown.Ship;
using UnityEngine;

namespace KeelAndCrown.UI
{
    [RequireComponent(typeof(ShipMotor))]
    public class FlightReadout : MonoBehaviour
    {
        public bool show = true;

        ShipMotor _motor;
        ShipHelm _helm;
        ShipSocket[] _sockets;

        void Awake()
        {
            _motor = GetComponent<ShipMotor>();
            _sockets = GetComponentsInChildren<ShipSocket>(true);
        }

        void OnEnable()
        {
            foreach (ShipSocket socket in _sockets)
                socket.Changed += OnPartChanged;
        }

        void OnDisable()
        {
            foreach (ShipSocket socket in _sockets)
                socket.Changed -= OnPartChanged;
        }

        void Start() => FindHelm();

        void OnPartChanged(ShipSocket _) => FindHelm();

        void FindHelm() => _helm = GetComponentInChildren<ShipHelm>();

        void OnGUI()
        {
            if (!show)
                return;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string grounded = _motor.Grounded ? "   GROUNDED" : "";
            Vector3 wind = _motor.Wind;
            float windFrom = Mathf.Repeat(Mathf.Atan2(-wind.x, -wind.z) * Mathf.Rad2Deg, 360f);
            GUI.Label(new Rect(12f, 12f, 900f, 80f),
                $"{notch}\n"
                + $"Air {_motor.Speed:0.0} m/s   Ground {_motor.GroundSpeed:0.0} m/s   Drift {_motor.Drift:+0.0;-0.0} m/s   Climb {_motor.VerticalSpeed:+0.0;-0.0} m/s   Alt {_motor.Altitude:0} m   Hdg {_motor.Heading:000}°{grounded}\n"
                + $"Wind {new Vector2(wind.x, wind.z).magnitude:0.0} m/s from {windFrom:000}°   Draft {wind.y:+0.0;-0.0} m/s");
        }
    }
}
