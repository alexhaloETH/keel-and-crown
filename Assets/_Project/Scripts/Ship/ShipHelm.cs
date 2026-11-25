using UnityEngine;

namespace KeelAndCrown.Ship
{
    [DefaultExecutionOrder(-110)]
    [DisallowMultipleComponent]
    public class ShipHelm : MonoBehaviour
    {
        public float[] throttleNotches = { -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 1f };
        public string[] notchNames = { "Half astern", "Slow astern", "Stop", "Slow ahead", "Half ahead", "Three-quarters", "Full ahead" };
        public int startNotch = 2;
        
        [Header("Wheel visual")]
        public Transform wheel;
        public float wheelLock = 135f;
        
        public int Notch { get; private set; }
        public float ThrottleSetting => throttleNotches.Length > 0 ? throttleNotches[Notch] : 0f;
        public string NotchName => Notch < notchNames.Length ? notchNames[Notch] : $"{ThrottleSetting:P0}";
        
        [Space(20)]
        public PartHealth health;

        public AnimationCurve HealthEffectRation;
        
        [Space(20)]
        ShipMotor _motor;
        float _rudder, _climb;
        Quaternion _wheelRest;

        void Awake()
        {
            _motor = GetComponentInParent<ShipMotor>();
            
            if (health == null)
                health = GetComponent<PartHealth>();
            
            if (_motor == null)
            {
                Debug.LogError($"{name} is not fitted to a ship.", this);
                enabled = false;
                return;
            }
            if (wheel != null)
                _wheelRest = wheel.localRotation;
            SetNotch(startNotch);
        }

        public void Steer(float rudder, float climb)
        {
            float rudderAuthority = health != null ? HealthEffectRation.Evaluate(health.HealthRatio) : 1f;
            
            Debug.Log(rudderAuthority);
            _rudder = Mathf.Clamp(rudder * rudderAuthority, -1f, 1f);
            _climb = Mathf.Clamp(climb, -1f, 1f);
        }

        public void SetNotch(int notch)
        {
            if (throttleNotches.Length > 0)
                Notch = Mathf.Clamp(notch, 0, throttleNotches.Length - 1);
        }

        public void StepThrottle(int direction) => SetNotch(Notch + direction);

        void FixedUpdate() => _motor.SetControls(ThrottleSetting, _rudder, _climb);

        void Update()
        {
            float turnRate = _motor.handling != null ? _motor.handling.turnRate : 0f;
            if (wheel != null && turnRate > 0f)
                wheel.localRotation = _wheelRest * Quaternion.Euler(0f, -_motor.YawRate / turnRate * wheelLock, 0f);
        }
    }
}
