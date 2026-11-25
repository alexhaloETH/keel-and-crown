using System.Collections.Generic;
using UnityEngine;

namespace KeelAndCrown.Parts
{
    [DisallowMultipleComponent]
    public class ShipSocket : MonoBehaviour
    {
        public SocketType type;
        public PartDefinition startingPart;

        public PartDefinition Fitted { get; private set; }
        public GameObject Part { get; private set; }
        public event System.Action<ShipSocket> Changed;
        [SerializeField]
        public Dictionary<int, bool> OverridingParts = new();

        void Awake()
        {
            if (startingPart != null)
                Fit(startingPart);
        }

        public bool Accepts(PartDefinition part)
        {
           if (OverridingParts.ContainsKey(part.Id))
               return OverridingParts[part.Id];
           
           return part != null && part.prefab != null && part.Fits(type);
        } 

        public bool Fit(PartDefinition part)
        {
            if (!Accepts(part))
            {
                Debug.LogWarning($"{name} ({(type != null ? type.name : "no type")}) can't take {(part != null ? part.name : "nothing")}.", this);
                return false;
            }
            Remove();
            Part = Instantiate(part.prefab, transform);
            Part.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Fitted = part;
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
            if (Part != null)
            {
                Part.SetActive(false);
                Destroy(Part);
            }
            Part = null;
            Fitted = null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Fitted != null ? Color.green : Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.5f, 0.8f));
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * 1.2f);
            Gizmos.matrix = Matrix4x4.identity;
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.8f, type != null ? type.name : "untyped");
#endif
        }
    }
}
