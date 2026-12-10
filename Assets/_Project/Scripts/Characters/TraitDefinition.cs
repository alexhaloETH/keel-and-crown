using UnityEngine;

namespace KeelAndCrown.Characters
{
    [CreateAssetMenu(menuName = "Keel & Crown/Trait", fileName = "Trait")]
    public class TraitDefinition : ScriptableObject
    {
        [Tooltip("Shown to the player.")]
        public string displayName;
        [Tooltip("Shown to the player.")]
        [TextArea]
        public string description;
        [Tooltip("How often this trait comes up when traits are rolled, against the species' other possible traits.")]
        [Min(0f)]
        public float weight = 1f;
        [Tooltip("Traits a character can't have alongside this one.")]
        public TraitDefinition[] incompatible = new TraitDefinition[0];

        [Header("Added to the species' numbers; negative takes away")]
        public MovementStats movement;
        public WorkStats work;
        public BodyStats body;
    }
}
