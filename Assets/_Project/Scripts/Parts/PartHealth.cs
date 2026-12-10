using System.Collections.Generic;
using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public class PartHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float repairRate = 10f;
        [Tooltip("How the part looks as its health drops. Wire fills it: every renderer up to full health, and the renderers under a child named *_Broken once destroyed.")]
        public PartLook[] looks = new PartLook[0];
        public bool Invulnerable { get; private set; }
        public float CurrentHealth { get; private set; }
        public float HealthRatio => maxHealth > 0 ? CurrentHealth / maxHealth : 0f;
        public bool IsFunctional => HealthRatio > 0f;
        public bool IsRepairing { get; private set; }
        public int Look { get; private set; } = -1;
        public event System.Action<PartHealth> Damaged;   // called every time TakeDamage() hits
        public event System.Action<PartHealth> Destroyed; // called when health hits 0

        void Awake()
        {
            CurrentHealth = maxHealth;
            ShowLook();
        }

        public void TakeDamage(float amount)
        {
            if  (Invulnerable)
                return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            ShowLook();
            Damaged?.Invoke(this);
            if (CurrentHealth <= 0f)
                Destroyed?.Invoke(this);
        }

        public void RestoreHealth(float amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            ShowLook();
        }

        void ShowLook()
        {
            if (looks.Length == 0)
                return;
            int look = LookFor(HealthRatio);
            if (look == Look)
                return;
            Look = look;
            for (int i = 0; i < looks.Length; i++)
                if (i != look)
                    Show(looks[i].renderers, false);
            if (look >= 0)
                Show(looks[look].renderers, true);
        }

        int LookFor(float ratio)
        {
            for (int i = looks.Length - 1; i >= 0; i--)
                if (looks[i].health >= ratio)
                    return i;
            return 0;
        }

        static void Show(Renderer[] renderers, bool shown)
        {
            foreach (Renderer renderer in renderers)
                if (renderer != null)
                    renderer.enabled = shown;
        }

        void Reset() => Wire();

        [ContextMenu("Wire")]
        public void Wire()
        {
            var intact = new List<Renderer>();
            var broken = new List<Renderer>();
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                (IsBroken(renderer.transform) ? broken : intact).Add(renderer);
            looks = new[]
            {
                new PartLook { health = 1f, renderers = intact.ToArray() },
                new PartLook { health = 0f, renderers = broken.ToArray() },
            };
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        bool IsBroken(Transform child)
        {
            for (; child != transform; child = child.parent)
                if (child.name.EndsWith("_Broken", System.StringComparison.Ordinal))
                    return true;
            return false;
        }

        public void StartRepair()
        {
            IsRepairing = true;
        }

        public void StopRepair()
        {
            IsRepairing = false;
        }
    }
}
