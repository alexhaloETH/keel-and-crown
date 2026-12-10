using System;
using UnityEngine;

namespace KeelAndCrown.Characters
{
    [Serializable]
    public struct WorkStats
    {
        public const float Max = 10f;

        [Tooltip("Fixing broken parts and hull, 0 to 10. 5 is an average human.")]
        public float repair;
        [Tooltip("Putting out fires, 0 to 10.")]
        public float firefighting;
        [Tooltip("Healing crew, 0 to 10.")]
        public float medicine;
        [Tooltip("Aiming and reloading guns, 0 to 10.")]
        public float gunnery;
        [Tooltip("Steering at the helm, 0 to 10.")]
        public float piloting;
        [Tooltip("Handling sails and rigging, 0 to 10.")]
        public float rigging;
        [Tooltip("How fast practice turns into skill. 1 is an average human; 0 never learns.")]
        public float learnRate;

        public float this[Job job]
        {
            get => job switch
            {
                Job.Repair => repair,
                Job.Firefighting => firefighting,
                Job.Medicine => medicine,
                Job.Gunnery => gunnery,
                Job.Piloting => piloting,
                _ => rigging,
            };
            set
            {
                switch (job)
                {
                    case Job.Repair: repair = value; break;
                    case Job.Firefighting: firefighting = value; break;
                    case Job.Medicine: medicine = value; break;
                    case Job.Gunnery: gunnery = value; break;
                    case Job.Piloting: piloting = value; break;
                    default: rigging = value; break;
                }
            }
        }

        public static WorkStats operator +(WorkStats a, WorkStats b) => new WorkStats
        {
            repair = a.repair + b.repair,
            firefighting = a.firefighting + b.firefighting,
            medicine = a.medicine + b.medicine,
            gunnery = a.gunnery + b.gunnery,
            piloting = a.piloting + b.piloting,
            rigging = a.rigging + b.rigging,
            learnRate = a.learnRate + b.learnRate,
        };

        public WorkStats Clamped() => new WorkStats
        {
            repair = Mathf.Clamp(repair, 0f, Max),
            firefighting = Mathf.Clamp(firefighting, 0f, Max),
            medicine = Mathf.Clamp(medicine, 0f, Max),
            gunnery = Mathf.Clamp(gunnery, 0f, Max),
            piloting = Mathf.Clamp(piloting, 0f, Max),
            rigging = Mathf.Clamp(rigging, 0f, Max),
            learnRate = Mathf.Max(0f, learnRate),
        };
    }
}
