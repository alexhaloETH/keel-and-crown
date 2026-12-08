using KeelAndCrown.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeelAndCrown.Cameras
{
    [DefaultExecutionOrder(100)]
    public class PlayerCamera : MonoBehaviour
    {
        public PlayerWalker player;

        [Header("Chase view (debug, C)")]
        public float chaseDistance = 45f;
        public float minChaseDistance = 12f;
        public float maxChaseDistance = 250f;
        public float chasePitch = 12f;

        bool _chase;

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.cKey.wasPressedThisFrame)
                _chase = !_chase;

            Mouse mouse = Mouse.current;
            if (!_chase || mouse == null)
                return;
            float scroll = mouse.scroll.ReadValue().y;
            if (!Mathf.Approximately(scroll, 0f))
                chaseDistance = Mathf.Clamp(chaseDistance * (scroll > 0f ? 0.9f : 1.1f), minChaseDistance, maxChaseDistance);
        }

        void LateUpdate()
        {
            if (player == null)
                return;

            if (!_chase)
            {
                transform.SetPositionAndRotation(player.EyeWorldPosition, player.EyeWorldRotation);
                return;
            }

            Transform vehicle = player.Vehicle != null ? player.Vehicle.transform : null;
            Vector3 forward = vehicle != null ? Vector3.ProjectOnPlane(vehicle.forward, Vector3.up) : Vector3.forward;
            float heading = forward.sqrMagnitude > 1e-6f ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : 0f;
            Quaternion orbit = Quaternion.Euler(Mathf.Clamp(chasePitch + player.ViewPitch, -60f, 80f), heading + player.ViewYaw, 0f);
            Vector3 focus = (vehicle != null ? vehicle.position : player.FeetPosition) + Vector3.up * 3f;
            transform.SetPositionAndRotation(focus - orbit * Vector3.forward * chaseDistance, orbit);
        }
    }
}
