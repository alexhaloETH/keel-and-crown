using KeelAndCrown.World;
using UnityEngine;

namespace KeelAndCrown.Characters
{
    [CreateAssetMenu(menuName = "Keel & Crown/Conditions/Time of Day", fileName = "TimeOfDay")]
    public class TimeOfDayCondition : TraitCondition
    {
        [Tooltip("On: holds at night. Off: holds by day.")]
        public bool night = true;

        public override bool Holds(CrewMember crew) => DayNightCycle.IsNight == night;
    }
}
