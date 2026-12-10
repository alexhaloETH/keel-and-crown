using UnityEngine;

namespace KeelAndCrown.Characters
{
    public abstract class TraitCondition : ScriptableObject
    {
        public abstract bool Holds(CrewMember crew);
    }
}
