using System.Collections.Generic;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GroundMotor))]
    public class GroundVehicle : Vehicle
    {
        public GroundHandling handling;
        [SerializeField] GroundMotor motor;

        public GroundMotor Motor => motor;
        public GroundStats Stats { get; private set; }
        public int Contacts { get; private set; }
        public IReadOnlyList<GroundContributor> Contributors => _contributors;
        public override float Steering => motor.Steer;

        readonly List<GroundContributor> _contributors = new List<GroundContributor>();
        int _touching;

        void Awake()
        {
            if (handling == null || motor == null || Body == null)
            {
                Debug.LogError($"{name} needs a GroundHandling asset, its GroundMotor and its Rigidbody assigned.", this);
                enabled = false;
                return;
            }
            Stats = GroundStats.From(handling);
        }

        public void Register(GroundContributor contributor)
        {
            if (!_contributors.Contains(contributor))
                _contributors.Add(contributor);
        }

        public void Unregister(GroundContributor contributor) => _contributors.Remove(contributor);

        public void PushAt(Vector3 force, Vector3 point) => Body.AddForceAtPosition(force, point, ForceMode.Force);

        public void Touch() => _touching++;

        void FixedUpdate() => Step(Time.fixedDeltaTime);

        void Step(float dt)
        {
            GroundStats stats = GroundStats.From(handling);
            foreach (GroundContributor contributor in _contributors)
                contributor.Modify(ref stats);
            Stats = stats;

            bool grounded = Contacts > 0;
            motor.Step(stats, Throttle, Steer, grounded, dt);

            var conditions = new GroundConditions
            {
                stats = stats,
                velocity = motor.Velocity,
                forward = motor.ForwardFlat,
                right = motor.RightFlat,
                speed = motor.Speed,
                drift = motor.Drift,
                verticalSpeed = motor.VerticalSpeed,
                heading = motor.Heading,
                yawRate = motor.YawRate,
                grounded = grounded,
                throttle = Throttle,
                steer = motor.Steer,
                drive = motor.Drive,
            };

            _touching = 0;
            foreach (GroundContributor contributor in _contributors)
                contributor.Push(conditions, dt);
            Contacts = _touching;
        }

        protected override void WireMotor()
        {
            motor = GetComponent<GroundMotor>();
            motor.Wire(Body);
        }
    }
}
