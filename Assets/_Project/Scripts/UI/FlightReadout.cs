using KeelAndCrown.Ship;
using UnityEngine;

namespace KeelAndCrown.UI
{
    public class FlightReadout : MonoBehaviour
    {
        public Vessel vessel;
        public bool show = true;

        ShipHelm _helm;

        void OnEnable()
        {
            if (vessel != null)
                vessel.PartsChanged += FindHelm;
        }

        void OnDisable()
        {
            if (vessel != null)
                vessel.PartsChanged -= FindHelm;
        }

        void Start() => FindHelm();

        void FindHelm() => _helm = vessel != null ? vessel.Find<ShipHelm>() : null;

        void OnGUI()
        {
            if (!show || vessel == null)
                return;
            ShipMotor motor = vessel.Motor;
            string notch = _helm != null ? _helm.NotchName : "No helm fitted";
            string grounded = motor.Grounded ? "   GROUNDED" : "";
            Vector3 wind = vessel.Wind;
            Vector3 push = vessel.Force;
            float windFrom = Mathf.Repeat(Mathf.Atan2(-wind.x, -wind.z) * Mathf.Rad2Deg, 360f);
            GUI.Label(new Rect(12f, 12f, 900f, 100f),
                $"{notch}\n"
                + $"Air {motor.Speed:0.0} m/s   Ground {motor.GroundSpeed:0.0} m/s   Drift {motor.Drift:+0.0;-0.0} m/s   Climb {motor.VerticalSpeed:+0.0;-0.0} m/s   Alt {motor.Altitude:0} m   Hdg {motor.Heading:000}°{grounded}\n"
                + $"Wind {new Vector2(wind.x, wind.z).magnitude:0.0} m/s from {windFrom:000}°   Draft {wind.y:+0.0;-0.0} m/s\n"
                + $"Parts {vessel.Contributors.Count}   Push fwd {push.z:+0.00;-0.00} side {push.x:+0.00;-0.00} up {push.y:+0.00;-0.00} m/s²");
        }
    }
}
