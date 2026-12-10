using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    [System.Serializable]
    public struct PartLook
    {
        [Tooltip("This look shows while health is at or below this fraction of max health: 1 for intact, 0 for destroyed.")]
        public float health;
        [Tooltip("Shown in this look, hidden in every other.")]
        public Renderer[] renderers;
    }
}
