using System.Collections.Generic;
using KeelAndCrown.World;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AirMotor))]
    public class AirVehicle : Vehicle
    {
        public AirHandling handling;
        [SerializeField] AirMotor motor;

        public AirMotor Motor => motor;
        public AirStats Stats { get; private set; }
        public Vector3 Wind { get; private set; }
        public Vector3 PartForce { get; private set; }
        public bool IgnoreWind { get; set; }
        public IReadOnlyList<AirContributor> Contributors => _contributors;
        public override float Steering => Stats.turnRate > 0f ? Mathf.Clamp(motor.YawRate / Stats.turnRate, -1f, 1f) : 0f;

        readonly List<AirContributor> _contributors = new List<AirContributor>();
        Vector3 _partForce;

        void Awake()
        {
            if (handling == null || motor == null || Body == null)
            {
                Debug.LogError($"{name} needs an AirHandling asset, its AirMotor and its Rigidbody assigned.", this);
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

        public override void PushAt(Vector3 force, Vector3 point)
        {
            Body.AddForceAtPosition(force, point, ForceMode.Force);
            _partForce += force;
        }

        void FixedUpdate() => Step(Time.fixedDeltaTime);

        // Every physics step: wind -> copy handling into stats -> parts Modify stats -> motor sets lift, thrust, drag and turn -> parts push.
        void Step(float dt)
        {
            Wind = WindField.Active != null && !IgnoreWind ? WindField.Active.Sample(Body.position) : Vector3.zero;

            AirStats stats = AirStats.From(handling);
            foreach (AirContributor contributor in _contributors)
                contributor.Modify(ref stats);
            Stats = stats;

            motor.Step(stats, Throttle, Steer, Climb, Wind, dt);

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
                liftShare = motor.LiftShare,
                thrust = motor.Thrust,
            };

            _partForce = Vector3.zero;
            foreach (AirContributor contributor in _contributors)
                contributor.Push(conditions, dt);
            PartForce = _partForce;
        }

        [ContextMenu("Toggle Wind")]
        void ToggleWind() => IgnoreWind = !IgnoreWind;

        protected override void WireMotor()
        {
            motor = GetComponent<AirMotor>();
            motor.Wire(Body);
        }
    }
}
