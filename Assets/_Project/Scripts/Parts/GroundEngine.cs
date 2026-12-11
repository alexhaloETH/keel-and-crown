using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public class GroundEngine : GroundContributor
    {
        [Tooltip("Top speed this engine gives at full throttle, m/s.")]
        public float topSpeed = 12f;
        [Tooltip("Push this engine gives at the wheels, N. Divide by the vehicle's mass for its acceleration.")]
        public float driveForce = 7000f;

        public override void Modify(ref GroundStats stats)
        {
            stats.maxSpeed = Mathf.Max(stats.maxSpeed, topSpeed * Condition);
            stats.driveForce += driveForce * Condition;
        }
    }
}
