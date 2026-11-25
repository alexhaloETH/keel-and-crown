using UnityEngine;

namespace KeelAndCrown.Ship
{
    public class PartHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float repairRate = 10f;
        public bool Invulnerable { get; private set; }
        // public float CurrentHealth { get; private set; }
        public float CurrentHealth;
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
                Destroyed?.Invoke(this);
        }

        public void RestoreHealth(float amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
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
