using UnityEngine;

namespace KeelAndCrown.Parts
{
    [CreateAssetMenu(menuName = "Keel & Crown/Part", fileName = "Part")]
    public class PartDefinition : ScriptableObject
    {
        public string displayName;
        [Tooltip("Spawned into the socket: the model plus whatever makes the part work.")]
        public GameObject prefab;
        [Tooltip("Socket types this part can be fitted to.")]
        public SocketType[] fits = new SocketType[0];
        [Tooltip("Specific ID Of the part")]
        public int Id;
        [Tooltip("Weight of one fitted copy, kg. A wheel set counts once per wheel.")]
        public float mass;

        public bool Fits(SocketType type) => type != null && System.Array.IndexOf(fits, type) >= 0;
    }
}
