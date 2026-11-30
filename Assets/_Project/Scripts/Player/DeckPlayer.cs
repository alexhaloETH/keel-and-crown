using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Player
{
    public class DeckPlayer : MonoBehaviour
    {
        public Transform vehicle;
        public DeckArea deck;
        [Tooltip("Where you start on the deck, vehicle-local x/z.")]
        public Vector2 startPosition = new Vector2(0f, -2f);
        public float eyeHeight = 1.7f;
        public float walkSpeed = 3.5f;
        public float radius = 0.4f;
        [Tooltip("Degrees per pixel of mouse movement.")]
        public float lookSensitivity = 0.1f;
        public float maxLookPitch = 80f;

        public Vector2 Position { get; private set; }
        public float ViewYaw { get; private set; }
        public float ViewPitch { get; private set; }

        float DeckHeight => deck != null ? deck.deckHeight : 0f;
        public Vector3 EyeWorldPosition => vehicle.TransformPoint(new Vector3(Position.x, DeckHeight + eyeHeight, Position.y));
        public Quaternion EyeWorldRotation => vehicle.rotation * Quaternion.Euler(ViewPitch, ViewYaw, 0f);

        void Awake() => Position = Keep(startPosition);

        public void Board(Transform newVehicle, DeckArea newDeck)
        {
            vehicle = newVehicle;
            deck = newDeck;
            Position = Keep(startPosition);
            SetView(0f, 0f);
        }

        public void Walk(Vector2 input, float dt)
        {
            Vector3 dir = Quaternion.Euler(0f, ViewYaw, 0f) * new Vector3(input.x, 0f, input.y);
            Position = Keep(Position + new Vector2(dir.x, dir.z) * (walkSpeed * dt));
        }

        public void Look(Vector2 delta) =>
            SetView(ViewYaw + delta.x * lookSensitivity, ViewPitch - delta.y * lookSensitivity);

        public void SetView(float yaw, float pitch)
        {
            ViewYaw = Mathf.Repeat(yaw, 360f);
            ViewPitch = Mathf.Clamp(pitch, -maxLookPitch, maxLookPitch);
        }

        public void StandAt(Transform point)
        {
            Position = Keep(LocalPosition(point.position));
            SetView(LocalYaw(point), 0f);
        }

        public Vector2 LocalPosition(Vector3 world)
        {
            Vector3 local = vehicle.InverseTransformPoint(world);
            return new Vector2(local.x, local.z);
        }

        public float LocalYaw(Transform target)
        {
            Vector3 dir = vehicle.InverseTransformDirection(target.forward);
            return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }

        Vector2 Keep(Vector2 point) => deck != null ? deck.Clamp(point, radius) : point;
    }
}
