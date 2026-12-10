using System;
using UnityEngine;

namespace KeelAndCrown.Characters
{
    [Serializable]
    public struct MovementStats
    {
        [Tooltip("m/s.")]
        public float walkSpeed;
        [Tooltip("m/s while sprinting.")]
        public float sprintSpeed;
        [Tooltip("How quickly you reach your speed or come to a stop on a floor, m/s².")]
        public float acceleration;
        [Tooltip("How much you can change your speed in the air, m/s².")]
        public float airControl;
        [Tooltip("How high your feet rise on a jump, m.")]
        public float jumpHeight;

        public static MovementStats operator +(MovementStats a, MovementStats b) => new MovementStats
        {
            walkSpeed = a.walkSpeed + b.walkSpeed,
            sprintSpeed = a.sprintSpeed + b.sprintSpeed,
            acceleration = a.acceleration + b.acceleration,
            airControl = a.airControl + b.airControl,
            jumpHeight = a.jumpHeight + b.jumpHeight,
        };

        public MovementStats Clamped() => new MovementStats
        {
            walkSpeed = Mathf.Max(0f, walkSpeed),
            sprintSpeed = Mathf.Max(walkSpeed, sprintSpeed, 0f),
            acceleration = Mathf.Max(0f, acceleration),
            airControl = Mathf.Max(0f, airControl),
            jumpHeight = Mathf.Max(0f, jumpHeight),
        };
    }
}
