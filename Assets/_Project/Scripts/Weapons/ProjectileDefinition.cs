using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Weapons
{
    [CreateAssetMenu(menuName = "Keel & Crown/Projectile", fileName = "Projectile")]
    public class ProjectileDefinition : ScriptableObject
    {
        [Tooltip("The shot in flight: its model plus the Projectile component.")]
        public Projectile prefab;
        [Tooltip("Speed out of the muzzle, m/s, on top of the firing vehicle's own speed there.")]
        public float speed = 90f;
        [Tooltip("How hard gravity pulls the shot: 1 falls like a ball, near 0 flies flat.")]
        public float gravityScale = 1f;
        [Tooltip("Push back on the firing vehicle at the cannon, N·s.")]
        public float recoil = 400f;
        [Tooltip("A hit takes this from the struck hull, and from its parts by their distance to the hit.")]
        public DamageSpread damage = new DamageSpread { damage = 60f, radius = 2.5f, falloff = 2f };
        [Tooltip("A shot that hasn't landed after this long is dropped, s.")]
        public float lifetime = 8f;
    }
}
