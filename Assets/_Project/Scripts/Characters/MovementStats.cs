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
    }
}
