using KeelAndCrown.Ship;
using UnityEngine;
using UnityEngine.Serialization;

namespace KeelAndCrown.UI
{
    public class FlightReadout : MonoBehaviour
    {
        [FormerlySerializedAs("vessel")] public AirShip ship;
        public bool show = true;

        ShipHelm _helm;

        void OnEnable()
        {
            if (ship != null)
                ship.PartsChanged += FindHelm;
        }

        void OnDisable()
        {
            if (ship != null)
                ship.PartsChanged -= FindHelm;
        }

        void Start() => FindHelm();

        void FindHelm() => _helm = ship != null ? ship.Find<ShipHelm>() : null;

        void OnGUI()
        {
            if (!show || ship == null)
                return;
            AirMotor motor = ship.Motor;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string grounded = motor.Grounded ? "   GROUNDED" : "";
            Vector3 wind = ship.Wind;
            Vector3 push = ship.Force;
            float windFrom = Mathf.Repeat(Mathf.Atan2(-wind.x, -wind.z) * Mathf.Rad2Deg, 360f);
            GUI.Label(new Rect(12f, 12f, 900f, 100f),
                $"{notch}\n"
                + $"Air {motor.Speed:0.0} m/s   Ground {motor.GroundSpeed:0.0} m/s   Drift {motor.Drift:+0.0;-0.0} m/s   Climb {motor.VerticalSpeed:+0.0;-0.0} m/s   Alt {motor.Altitude:0} m   Hdg {motor.Heading:000}°{grounded}\n"
                + $"Wind {new Vector2(wind.x, wind.z).magnitude:0.0} m/s from {windFrom:000}°   Draft {wind.y:+0.0;-0.0} m/s\n"
                + $"Parts {ship.Contributors.Count}   Push fwd {push.z:+0.00;-0.00} side {push.x:+0.00;-0.00} up {push.y:+0.00;-0.00} m/s²");
        }
    }
}
