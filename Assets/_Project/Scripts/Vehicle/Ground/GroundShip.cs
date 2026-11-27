using System.Collections.Generic;
using UnityEngine;

namespace KeelAndCrown.Ship
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GroundMotor))]
    public class GroundShip : Vehicle
    {
        public GroundHandling handling;
        [SerializeField] GroundMotor motor;

        public GroundMotor Motor => motor;
        public GroundStats Stats { get; private set; }
        public Vector3 Force { get; private set; }
        public IReadOnlyList<GroundContributor> Contributors => _contributors;
        public override float Steering => motor.Steer;

        readonly List<GroundContributor> _contributors = new List<GroundContributor>();

        void Awake()
        {
            if (handling == null || motor == null)
            {
                Debug.LogError($"{name} needs a GroundHandling asset and its GroundMotor assigned.", this);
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

        void FixedUpdate() => Step(Time.fixedDeltaTime);

        void Step(float dt)
        {
            GroundStats stats = GroundStats.From(handling);
            foreach (GroundContributor contributor in _contributors)
                contributor.Modify(ref stats);
            Stats = stats;

            var conditions = new GroundConditions
            {
                stats = stats,
                velocity = motor.Velocity,
                forward = motor.ForwardFlat,
                right = motor.RightFlat,
                groundNormal = motor.GroundNormal,
                speed = motor.Speed,
                drift = motor.Drift,
                verticalSpeed = motor.VerticalSpeed,
                heading = motor.Heading,
                yawRate = motor.YawRate,
                grounded = motor.Grounded,
                throttle = Throttle,
                steer = Steer,
            };

            Vector3 force = Vector3.zero;
            foreach (GroundContributor contributor in _contributors)
                force += contributor.Force(conditions);
            Force = force;

            motor.Step(conditions, force, dt);
        }

        protected override void WireMotor() => motor = GetComponent<GroundMotor>();
    }
}
