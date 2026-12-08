using System;
using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Player
{
    public class PlayerWalker : MonoBehaviour
    {
        [Tooltip("The vehicle you start on, at its board point. Empty starts you where this object stands.")]
        public Vehicle startOn;
        [Tooltip("Capsule height, m. The test hulls' stairs leave about 1.95 m under their hatch edges, so 1.8 catches your head.")]
        public float height = 1.6f;
        public float radius = 0.4f;
        public float eyeHeight = 1.5f;
        public float walkSpeed = 3.5f;
        [Tooltip("Steepest surface you can stand on, degrees. The stair ramps are about 38°.")]
        public float maxSlope = 50f;
        [Tooltip("How far below your feet a floor still holds you, m. Keeps you on ramps on the way down.")]
        public float snapDistance = 0.3f;
        [Tooltip("Pull toward the floor of whatever you stand on, m/s².")]
        public float gravity = 9.81f;
        [Tooltip("Colliders you stand on and bump into.")]
        public LayerMask solid = Physics.DefaultRaycastLayers;
        [Tooltip("Degrees per pixel of mouse movement.")]
        public float lookSensitivity = 0.1f;
        public float maxLookPitch = 80f;

        public Vehicle Vehicle { get; private set; }
        public bool Grounded { get; private set; }
        public float ViewYaw { get; private set; }
        public float ViewPitch { get; private set; }
        public event Action<Vehicle> SteppedOff;

        public Vector3 FeetPosition => ToWorld(RenderLocal);
        public Vector3 EyeWorldPosition => ToWorld(RenderLocal + Vector3.up * eyeHeight);
        public Quaternion EyeWorldRotation => FrameRotation * Quaternion.Euler(ViewPitch, ViewYaw, 0f);

        const float Skin = 0.02f;
        const float FloorLift = 0.25f;

        Vector3 _local, _previousLocal, _velocity;
        Vector2 _input;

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
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Pose frame = PhysicsPose();
            Vector3 up = frame.rotation * Vector3.up;
            Vector3 feet = frame.position + frame.rotation * _local;

            if (!Grounded)
                _velocity += Vector3.down * (gravity * dt);
            Vector3 walk = Quaternion.Euler(0f, ViewYaw, 0f) * new Vector3(_input.x, 0f, _input.y) * walkSpeed;
            feet = Slide(feet, up, frame.rotation * ((walk + _velocity) * dt));

            Grounded = Probe(feet, up, out RaycastHit floor);
            if (Grounded)
            {
                feet += up * (FloorLift + Skin - floor.distance);
                _velocity = Vector3.zero;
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
            // TODO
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

        Vector3 Slide(Vector3 feet, Vector3 up, Vector3 move)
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
                Vector3 flat = Vector3.ProjectOnPlane(normal, up);
                if (Vector3.Dot(normal, up) < FloorDot && flat.sqrMagnitude > 1e-6f)
                    normal = flat.normalized;
                move = Vector3.ProjectOnPlane(direction * (distance - travel), normal);
            }
            return feet;
        }

        bool Probe(Vector3 feet, Vector3 up, out RaycastHit floor) =>
            Physics.SphereCast(feet + up * (radius + FloorLift), radius, -up, out floor, FloorLift + snapDistance,
                solid, QueryTriggerInteraction.Ignore)
            && Vector3.Dot(floor.normal, up) >= FloorDot;

        void LateUpdate() =>
            transform.SetPositionAndRotation(FeetPosition, FrameRotation * Quaternion.Euler(0f, ViewYaw, 0f));
    }
}
