using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Weapons
{
    public class Projectile : MonoBehaviour
    {
        [Tooltip("Debug marker: how long a landed shot stays where it hit, s.")]
        public float markerTime = 10f;

        public ProjectileDefinition Definition { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float Age { get; private set; }
        public RaycastHit Hit { get; private set; }
        public Vehicle Struck { get; private set; }
        public event System.Action<Projectile> Landed;

        static readonly RaycastHit[] Hits = new RaycastHit[16];
        Rigidbody _source;
        Vector3 _position;
        bool _landed;

        public void Launch(ProjectileDefinition definition, Vector3 position, Vector3 velocity, Rigidbody source)
        {
            Definition = definition;
            _position = position;
            Velocity = velocity;
            _source = source;
        }

        void FixedUpdate()
        {
            if (_landed)
                return;
            float dt = Time.fixedDeltaTime;
            Vector3 gravity = Physics.gravity * Definition.gravityScale;
            Vector3 next = _position + Velocity * dt + 0.5f * dt * dt * gravity;
            if (Cast(_position, next, out RaycastHit hit))
            {
                float along = hit.distance / Vector3.Distance(_position, next) * dt;
                Velocity += gravity * along;
                Age += along;
                Land(hit);
                return;
            }
            _position = next;
            Velocity += gravity * dt;
            Age += dt;
            transform.SetPositionAndRotation(_position, Quaternion.LookRotation(Velocity));
            if (Age >= Definition.lifetime)
                Destroy(gameObject);
        }

        bool Cast(Vector3 from, Vector3 to, out RaycastHit nearest)
        {
            nearest = default;
            Vector3 path = to - from;
            float length = path.magnitude;
            if (length <= 0f)
                return false;
            int count = Physics.RaycastNonAlloc(from, path / length, Hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (_source != null && Hits[i].rigidbody == _source)
                    continue;
                if (!found || Hits[i].distance < nearest.distance)
                {
                    nearest = Hits[i];
                    found = true;
                }
            }
            return found;
        }

        void Land(RaycastHit hit)
        {
            _landed = true;
            Hit = hit;
            Struck = Vehicle.Of(hit.rigidbody);
            transform.position = hit.point;
            if (hit.rigidbody != null)
                transform.SetParent(hit.rigidbody.transform, true);
            if (Struck != null && Struck.Damage != null)
                Struck.Damage.Apply(hit.point, Definition.damage);
            Landed?.Invoke(this);
            Destroy(gameObject, markerTime);
        }
    }
}
