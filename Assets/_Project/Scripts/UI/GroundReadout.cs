using KeelAndCrown.Ship;
using UnityEngine;

namespace KeelAndCrown.UI
{
    public class GroundReadout : MonoBehaviour
    {
        public GroundShip ship;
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
            GroundMotor motor = ship.Motor;
            GroundStats stats = ship.Stats;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string state = ship.Contacts == 0 ? "   AIRBORNE" : "";
            GUI.Label(new Rect(12f, 12f, 900f, 100f),
                $"{notch}\n"
                + $"Speed {motor.Speed:0.0} m/s   Drift {motor.Drift:+0.0;-0.0} m/s   Climb {motor.VerticalSpeed:+0.0;-0.0} m/s   Slope {motor.Slope:+0;-0;0}°   Hdg {motor.Heading:000}°{state}\n"
                + $"Mass {ship.Mass:0} kg   Engine {stats.maxSpeed:0.0} m/s, {stats.driveForce:0} N   Wheels down {ship.Contacts}   Parts {ship.Contributors.Count}");
        }
    }
}
