using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.UI
{
    public class GroundReadout : MonoBehaviour
    {
        public GroundVehicle vehicle;
        public bool show = true;

        Helm _helm;

        void OnEnable()
        {
            if (vehicle != null)
                vehicle.PartsChanged += FindHelm;
        }

        void OnDisable()
        {
            if (vehicle != null)
                vehicle.PartsChanged -= FindHelm;
        }

        void Start() => FindHelm();

        void FindHelm() => _helm = vehicle != null ? vehicle.Find<Helm>() : null;

        void OnGUI()
        {
            if (!show || vehicle == null || vehicle.Body == null)
                return;
            GroundMotor motor = vehicle.Motor;
            GroundStats stats = vehicle.Stats;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string state = vehicle.Contacts == 0 ? "   AIRBORNE" : "";
            GUI.Label(new Rect(12f, 12f, 900f, 100f),
                $"{notch}\n"
                + $"Speed {motor.Speed:0.0} m/s   Drift {motor.Drift:+0.0;-0.0} m/s   Climb {motor.VerticalSpeed:+0.0;-0.0} m/s   Slope {motor.Slope:+0;-0;0}°   Hdg {motor.Heading:000}°{state}\n"
                + $"Mass {vehicle.Mass:0} kg   Engine {stats.maxSpeed:0.0} m/s, {stats.driveForce:0} N   Wheels down {vehicle.Contacts}   Parts {vehicle.Contributors.Count}");
        }
    }
}
