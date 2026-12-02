using UnityEngine;

namespace KeelAndCrown.Vehicles
{
    public class PartHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float repairRate = 10f;
        [Tooltip("Hidden while the part is destroyed, shown again once it has health. Wire fills it.")]
        public Renderer[] models = new Renderer[0];
        public bool Invulnerable { get; private set; }
        public float CurrentHealth { get; private set; }
        public float HealthRatio => maxHealth > 0 ? CurrentHealth / maxHealth : 0f;
        public bool IsFunctional => HealthRatio > 0f;
        public bool IsRepairing { get; private set; }
        public event System.Action<PartHealth> Damaged;   // called every time TakeDamage() hits
        public event System.Action<PartHealth> Destroyed; // called when health hits 0
        
        void Awake() => CurrentHealth = maxHealth;

        public void TakeDamage(float amount)
        {
            if  (Invulnerable)
                return;
            
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            Damaged?.Invoke(this);
            if (CurrentHealth <= 0f)
            {
                Show(false);
                Destroyed?.Invoke(this);
            }
        }

        public void RestoreHealth(float amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            Show(CurrentHealth > 0f);
        }

        void Show(bool shown)
        {
            foreach (Renderer model in models)
                if (model != null)
                    model.enabled = shown;
        }

        void Reset() => Wire();

        [ContextMenu("Wire")]
        public void Wire()
        {
            models = GetComponentsInChildren<Renderer>(true);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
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
