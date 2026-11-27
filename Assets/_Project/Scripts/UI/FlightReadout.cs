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
            if (!show || ship == null || ship.Body == null)
                return;
            AirMotor motor = ship.Motor;
            AirStats stats = ship.Stats;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string grounded = motor.Grounded ? "   GROUNDED" : "";
            Vector3 wind = ship.Wind;
            float windFrom = Mathf.Repeat(Mathf.Atan2(-wind.x, -wind.z) * Mathf.Rad2Deg, 360f);
            GUI.Label(new Rect(12f, 12f, 900f, 100f),
                $"{notch}\n"
                + $"Air {motor.Speed:0.0} m/s   Ground {motor.GroundSpeed:0.0} m/s   Drift {motor.Drift:+0.0;-0.0} m/s   Climb {motor.VerticalSpeed:+0.0;-0.0} m/s   Alt {motor.Altitude:0} m   Hdg {motor.Heading:000}°{grounded}\n"
                + $"Wind {new Vector2(wind.x, wind.z).magnitude:0.0} m/s from {windFrom:000}°   Draft {wind.y:+0.0;-0.0} m/s\n"
                + $"Mass {ship.Mass:0} kg   Lift {stats.lift:0} kg at {motor.LiftShare:P0}   Thrust {motor.Thrust:0} of {stats.thrust:0} N   Parts {ship.Contributors.Count}");
        }
    }
}
