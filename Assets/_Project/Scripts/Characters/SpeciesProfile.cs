using UnityEngine;

namespace KeelAndCrown.Characters
{
    [CreateAssetMenu(menuName = "Keel & Crown/Species Profile", fileName = "Species")]
    public class SpeciesProfile : ScriptableObject
    {
        [Tooltip("Shown to the player.")]
        public string displayName;
        [Tooltip("Shown to the player.")]
        [TextArea]
        public string description;

        [Header("Standard numbers, never changed at runtime")]
        public MovementStats movement = new MovementStats
        {
            walkSpeed = 3.5f,
            sprintSpeed = 6f,
            acceleration = 40f,
            airControl = 4f,
            jumpHeight = 0.6f,
        };
        public WorkStats work = new WorkStats
        {
            repair = 5f,
            firefighting = 5f,
            medicine = 5f,
            gunnery = 5f,
            piloting = 5f,
            rigging = 5f,
            learnRate = 1f,
        };
        public BodyStats body = new BodyStats { maxHealth = 100f };
        [Tooltip("Seconds of work at a job, at learn rate 1, for each point of skill gained.")]
        [Min(1f)]
        public float practicePerLevel = 180f;

        [Header("Traits")]
        [Tooltip("Every member of the species has these; they are never rolled or removed.")]
        public TraitDefinition[] lockedTraits = new TraitDefinition[0];
        [Tooltip("The traits a member of the species can roll at spawn. A trait missing here never comes up by chance.")]
        public TraitDefinition[] possibleTraits = new TraitDefinition[0];
    }
}
