using System.Collections.Generic;
using KeelAndCrown.World;
using UnityEngine;

namespace KeelAndCrown.Ship
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AirMotor))]
    public class AirShip : Vehicle
    {
        public AirHandling handling;
        [SerializeField] AirMotor motor;

        public AirMotor Motor => motor;
        public AirStats Stats { get; private set; }
        public Vector3 Wind { get; private set; }
        public Vector3 Force { get; private set; }
        public bool IgnoreWind { get; set; }
        public IReadOnlyList<AirContributor> Contributors => _contributors;
        public override float Steering => Stats.turnRate > 0f ? Mathf.Clamp(motor.YawRate / Stats.turnRate, -1f, 1f) : 0f;

        readonly List<AirContributor> _contributors = new List<AirContributor>();

        void Awake()
        {
            if (handling == null || motor == null)
            {
                Debug.LogError($"{name} needs an AirHandling asset and its AirMotor assigned.", this);
                enabled = false;
                return;
            }
            Stats = AirStats.From(handling);
        }

        public void Register(AirContributor contributor)
        {
            if (!_contributors.Contains(contributor))
                _contributors.Add(contributor);
        }

        public void Unregister(AirContributor contributor) => _contributors.Remove(contributor);

        void FixedUpdate() => Step(Time.fixedDeltaTime);

        // Every physics step: wind -> copy handling into stats -> parts Modify stats -> snapshot -> parts add Force -> motor moves the ship.
        void Step(float dt)
        {
            Wind = WindField.Active != null && !IgnoreWind ? WindField.Active.Sample(motor.SimPosition) : Vector3.zero;

            AirStats stats = AirStats.From(handling);
            foreach (AirContributor contributor in _contributors)
                contributor.Modify(ref stats);
            Stats = stats;

            var conditions = new AirConditions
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
                rudder = Steer,
                climb = Climb,
            };

            Vector3 force = Vector3.zero;
            foreach (AirContributor contributor in _contributors)
                force += contributor.Force(conditions);
            Force = force;

            motor.Step(conditions, force, dt);
        }

        [ContextMenu("Toggle Wind")]
        void ToggleWind() => IgnoreWind = !IgnoreWind;

        protected override void WireMotor() => motor = GetComponent<AirMotor>();
    }
}
