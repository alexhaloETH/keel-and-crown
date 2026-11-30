using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.UI
{
    public class AirReadout : MonoBehaviour
    {
        public AirVehicle vehicle;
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
            AirMotor motor = vehicle.Motor;
            AirStats stats = vehicle.Stats;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string grounded = motor.Grounded ? "   GROUNDED" : "";
            Vector3 wind = vehicle.Wind;
            float windFrom = Mathf.Repeat(Mathf.Atan2(-wind.x, -wind.z) * Mathf.Rad2Deg, 360f);
            GUI.Label(new Rect(12f, 12f, 900f, 100f),
                $"{notch}\n"
                + $"Air {motor.Speed:0.0} m/s   Ground {motor.GroundSpeed:0.0} m/s   Drift {motor.Drift:+0.0;-0.0} m/s   Climb {motor.VerticalSpeed:+0.0;-0.0} m/s   Alt {motor.Altitude:0} m   Hdg {motor.Heading:000}°{grounded}\n"
                + $"Wind {new Vector2(wind.x, wind.z).magnitude:0.0} m/s from {windFrom:000}°   Draft {wind.y:+0.0;-0.0} m/s\n"
                + $"Mass {vehicle.Mass:0} kg   Lift {stats.lift:0} kg at {motor.LiftShare:P0}   Thrust {motor.Thrust:0} of {stats.thrust:0} N   Parts {vehicle.Contributors.Count}");
        }
    }
}
