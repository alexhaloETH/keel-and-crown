using System;
using KeelAndCrown.Characters;
using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Player
{
    public class PlayerWalker : MonoBehaviour
    {
        [Tooltip("The vehicle you start on, at its board point. Empty starts you where this object stands.")]
        public Vehicle startOn;
        [Tooltip("Who is walking: species and traits. Movement is read from them every step.")]
        public CrewMember crew;
        [Tooltip("Capsule height, m. The test hulls' stairs leave about 1.95 m under their hatch edges, so 1.8 catches your head.")]
        public float height = 1.6f;
        public float radius = 0.4f;
        public float eyeHeight = 1.5f;
        [Tooltip("Steepest surface you can stand on, degrees. The stair ramps are about 38°.")]
        public float maxSlope = 50f;
        [Tooltip("How far below your feet a floor still holds you, m. Keeps you on ramps on the way down.")]
        public float snapDistance = 0.3f;
        [Tooltip("Pull toward the floor of whatever you stand on, m/s².")]
        public float gravity = 9.81f;
        [Tooltip("How long a jump press waits for a floor, and how long after leaving one you can still jump, s.")]
        public float jumpGrace = 0.1f;
        [Tooltip("Colliders you stand on and bump into.")]
        public LayerMask solid = Physics.DefaultRaycastLayers;
        [Tooltip("Degrees per pixel of mouse movement.")]
        public float lookSensitivity = 0.1f;
        public float maxLookPitch = 80f;

        public Vehicle Vehicle { get; private set; }
        public bool Grounded { get; private set; }
        public float ViewYaw { get; private set; }
        public float ViewPitch { get; private set; }
        public Vector3 LocalFeet => _local;
        public Vector3 LocalVelocity => _velocity;
        public event Action<Vehicle> SteppedOff;

        public Vector3 FeetPosition => ToWorld(RenderLocal);
        public Vector3 EyeWorldPosition => ToWorld(RenderLocal + Vector3.up * eyeHeight);
        public Quaternion EyeWorldRotation => FrameRotation * Quaternion.Euler(ViewPitch, ViewYaw, 0f);

        const float Skin = 0.02f;
        const float FloorLift = 0.25f;
        const float RestSpeed = 0.01f;

        Vector3 _local, _previousLocal, _velocity;
        Vector2 _input;
        bool _sprint;
        float _jumpAt = float.NegativeInfinity, _groundedAt = float.NegativeInfinity;

        Transform Frame => Vehicle != null ? Vehicle.transform : null;
        Quaternion FrameRotation => Frame != null ? Frame.rotation : Quaternion.identity;
        Vector3 RenderLocal => Vector3.Lerp(_previousLocal, _local, Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
        Vector3 ToWorld(Vector3 local) => Frame != null ? Frame.TransformPoint(local) : local;
        float FloorDot => Mathf.Cos(maxSlope * Mathf.Deg2Rad);

        void Start()
        {
            if (startOn != null)
                Board(startOn);
            else
                Place(transform.position);
        }

        public void Walk(Vector2 input) => _input = Vector2.ClampMagnitude(input, 1f);

        public void Sprint(bool held) => _sprint = held;

        public void Jump() => _jumpAt = Time.time;

        public void Look(Vector2 delta) =>
            SetView(ViewYaw + delta.x * lookSensitivity, ViewPitch - delta.y * lookSensitivity);

        public void SetView(float yaw, float pitch)
        {
            ViewYaw = Mathf.Repeat(yaw, 360f);
            ViewPitch = Mathf.Clamp(pitch, -maxLookPitch, maxLookPitch);
        }

        public void Board(Vehicle vehicle)
        {
            Transform point = vehicle.BoardPoint != null ? vehicle.BoardPoint : vehicle.transform;
            Vehicle = vehicle;
            Place(vehicle.transform.InverseTransformPoint(point.position));
            SetView(LocalYaw(point), 0f);
        }

        public void StandAt(Transform point)
        {
            Place(Frame != null ? Frame.InverseTransformPoint(point.position) : point.position);
            SetView(LocalYaw(point), 0f);
        }

        public float LocalYaw(Transform target)
        {
            Vector3 dir = Frame != null ? Frame.InverseTransformDirection(target.forward) : target.forward;
            return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }

        void Place(Vector3 local)
        {
            _local = _previousLocal = local;
            _velocity = Vector3.zero;
            Grounded = false;
            _jumpAt = _groundedAt = float.NegativeInfinity;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float now = Time.fixedTime;
            MovementStats stats = crew.Movement;
            Pose frame = PhysicsPose();
            Vector3 up = frame.rotation * Vector3.up;
            Vector3 feet = frame.position + frame.rotation * _local;

            bool wasGrounded = Grounded;
            
            Vector3 deck = Steer(new Vector3(_velocity.x, 0f, _velocity.z), _input, _sprint, Grounded, stats, dt);
            
            float rise = _velocity.y;
            bool jump = now - _jumpAt <= jumpGrace && now - _groundedAt <= jumpGrace;
            if (jump)
            {
                rise = Mathf.Sqrt(2f * gravity * stats.jumpHeight);
                _jumpAt = _groundedAt = float.NegativeInfinity;
            }
            float fall = jump || !Grounded ? gravity * dt : 0f;
            _velocity = new Vector3(deck.x, rise - fall, deck.z);

            Vector3 velocity = frame.rotation * _velocity;
            Vector3 move = frame.rotation * new Vector3(deck.x, rise - 0.5f * fall, deck.z) * dt;
            feet = Slide(feet, up, move, ref velocity);
            _velocity = Quaternion.Inverse(frame.rotation) * velocity;

            RaycastHit floor = default;
            Grounded = _velocity.y <= RestSpeed && Probe(feet, up, wasGrounded ? snapDistance : 2f * Skin, out floor);
            if (Grounded)
            {
                feet += up * (FloorLift + Skin - floor.distance);
                _velocity.y = 0f;
                _groundedAt = now;
            }

            Vehicle before = Vehicle;
            UpdateFrame(Grounded, Grounded ? Vehicle.Of(floor.rigidbody) : null, feet);
            frame = PhysicsPose();
            Vector3 local = Quaternion.Inverse(frame.rotation) * (feet - frame.position);
            _previousLocal = Vehicle == before ? _local : local;
            _local = local;
        }

        void UpdateFrame(bool grounded, Vehicle under, Vector3 feet)
        {
            if (Vehicle == null)
                return;
            bool stillOn = grounded ? under == Vehicle : Over(Vehicle, feet);
            if (stillOn)
                return;
            Vehicle left = Vehicle;
            SwitchTo(null, feet);
            SteppedOff?.Invoke(left);
        }

        bool Over(Vehicle vehicle, Vector3 feet)
        {
            Vector3 up = PhysicsPose().rotation * Vector3.up;
            return Physics.Raycast(feet + up * Skin, -up, out RaycastHit hit, Mathf.Infinity, solid, QueryTriggerInteraction.Ignore)
                && Vehicle.Of(hit.rigidbody) == vehicle;
        }

        void SwitchTo(Vehicle next, Vector3 feet)
        {
            Vector3 world = PhysicsPose().rotation * _velocity + PointVelocity(Vehicle, feet);
            Vehicle = next;
            _velocity = Quaternion.Inverse(PhysicsPose().rotation) * (world - PointVelocity(next, feet));
        }

        static Vector3 PointVelocity(Vehicle vehicle, Vector3 point) =>
            vehicle != null && vehicle.Body != null ? vehicle.Body.GetPointVelocity(point) : Vector3.zero;

        Pose PhysicsPose()
        {
            if (Vehicle == null)
                return Pose.identity;
            Rigidbody body = Vehicle.Body;
            return body != null
                ? new Pose(body.position, body.rotation)
                : new Pose(Vehicle.transform.position, Vehicle.transform.rotation);
        }

        Vector3 Slide(Vector3 feet, Vector3 up, Vector3 move, ref Vector3 velocity)
        {
            for (int i = 0; i < 4; i++)
            {
                float distance = move.magnitude;
                if (distance < 1e-5f)
                    break;
                Vector3 direction = move / distance;
                if (!Physics.CapsuleCast(feet + up * radius, feet + up * (height - radius), radius, direction,
                        out RaycastHit hit, distance + Skin, solid, QueryTriggerInteraction.Ignore))
                    return feet + move;

                float travel = Mathf.Max(0f, hit.distance - Skin);
                feet += direction * travel;
                Vector3 normal = hit.normal;
                float facing = Vector3.Dot(normal, up);
                float rising = Vector3.Dot(velocity, up);
                if (facing >= FloorDot && rising < -RestSpeed)
                    return feet;
                if (facing < 0f && rising > RestSpeed)
                    velocity -= up * rising;
                Vector3 flat = Vector3.ProjectOnPlane(normal, up);
                if (facing < FloorDot && flat.sqrMagnitude > 1e-6f)
                {
                    normal = flat.normalized;
                    velocity -= normal * Mathf.Min(0f, Vector3.Dot(velocity, normal));
                }
                move = Vector3.ProjectOnPlane(direction * (distance - travel), normal);
            }
            return feet;
        }

        bool Probe(Vector3 feet, Vector3 up, float reach, out RaycastHit floor) =>
            Physics.SphereCast(feet + up * (radius + FloorLift), radius, -up, out floor, FloorLift + reach,
                solid, QueryTriggerInteraction.Ignore)
            && Vector3.Dot(floor.normal, up) >= FloorDot;

        Vector3 Steer(Vector3 velocity, Vector2 input, bool sprint, bool grounded, MovementStats stats, float dt)
        {
            if (!grounded && input == Vector2.zero)
                return velocity;

            var movementSpeed = sprint && input.y > 0 ? stats.sprintSpeed : stats.walkSpeed;
            var target = OnDeck(input) * movementSpeed;
            var rate = grounded ? stats.acceleration : stats.airControl;

            return Vector3.MoveTowards(velocity, target, rate * dt);
        }

        Vector3 OnDeck(Vector2 input) => Quaternion.Euler(0f, ViewYaw, 0f) * new Vector3(input.x, 0f, input.y);

        void LateUpdate() =>
            transform.SetPositionAndRotation(FeetPosition, FrameRotation * Quaternion.Euler(0f, ViewYaw, 0f));
    }
}
