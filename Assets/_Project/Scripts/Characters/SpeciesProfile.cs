using UnityEngine;

namespace KeelAndCrown.Characters
{
    [CreateAssetMenu(menuName = "Keel & Crown/Species Profile", fileName = "Species")]
    public class SpeciesProfile : ScriptableObject
    {
        [Tooltip("The species' standard movement. Never changed at runtime: each walker works from its own copy.")]
        public MovementStats movement = new MovementStats
        {
            walkSpeed = 3.5f,
            sprintSpeed = 6f,
            acceleration = 40f,
            airControl = 4f,
            jumpHeight = 0.6f,
        };
    }
}
