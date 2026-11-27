using System.Collections.Generic;
using KeelAndCrown.Ship;
using UnityEngine;
using UnityEngine.Serialization;

namespace KeelAndCrown.Parts
{
    [DisallowMultipleComponent]
    public class ShipSocket : MonoBehaviour
    {
        [FormerlySerializedAs("vessel")] public Vehicle vehicle;
        public SocketType type;
        public PartDefinition startingPart;

        public PartDefinition Fitted { get; private set; }
        public IReadOnlyList<GameObject> Instances => _instances;
        public IReadOnlyList<ShipPart> Parts => _parts;
        public int Count => MountCount;
        readonly List<GameObject> _instances = new List<GameObject>();
        readonly List<ShipPart> _parts = new List<ShipPart>();
        public event System.Action<ShipSocket> Changed;
        [SerializeField]
        public Dictionary<int, bool> OverridingParts = new();

        protected virtual int MountCount => 1;
        protected virtual Transform Mount(int index) => transform;

        void Awake()
        {
            if (startingPart != null)
                Fit(startingPart);
        }

        public bool Accepts(PartDefinition part)
        {
           if (part == null || part.prefab == null)
               return false;
           if (OverridingParts != null && OverridingParts.TryGetValue(part.Id, out bool allowed))
               return allowed;
           return part.Fits(type);
        }

        public bool Fit(PartDefinition part)
        {
            if (!Accepts(part))
            {
                Debug.LogWarning($"{name} ({(type != null ? type.name : "no type")}) can't take {(part != null ? part.name : "nothing")}.", this);
                return false;
            }
            Remove();
            Fitted = part;
            for (int i = 0; i < MountCount; i++)
            {
                Transform mount = Mount(i);
                if (mount == null)
                    continue;
                GameObject instance = Instantiate(part.prefab, mount);
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _instances.Add(instance);
                // Hand the new part its socket and ship. This is the only lookup, and it runs once per fit.
                _parts.AddRange(instance.GetComponents<ShipPart>());
            }
            foreach (ShipPart shipPart in _parts)
                shipPart.Attach(this);
            Changed?.Invoke(this);
            return true;
        }

        public void Clear()
        {
            Remove();
            Changed?.Invoke(this);
        }

        void Remove()
        {
            foreach (ShipPart shipPart in _parts)
                if (shipPart != null)
                    shipPart.Detach();
            _parts.Clear();
            foreach (GameObject instance in _instances)
            {
                if (instance == null)
                    continue;
                instance.SetActive(false);
                Destroy(instance);
            }
            _instances.Clear();
            Fitted = null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Fitted != null ? Color.green : Color.yellow;
            for (int i = 0; i < MountCount; i++)
            {
                Transform mount = Mount(i);
                if (mount == null)
                    continue;
                Gizmos.matrix = mount.localToWorldMatrix;
                Gizmos.DrawWireCube(new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.8f));
                Gizmos.DrawLine(Vector3.zero, Vector3.forward * 1.2f);
            }
            Gizmos.matrix = Matrix4x4.identity;
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.8f, type != null ? type.name : "untyped");
#endif
        }
    }
}
