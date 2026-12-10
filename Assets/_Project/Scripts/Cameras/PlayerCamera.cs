using KeelAndCrown.Player;
using UnityEngine;

namespace KeelAndCrown.Cameras
{
    [DefaultExecutionOrder(100)]
    public class PlayerCamera : MonoBehaviour
    {
        public PlayerWalker player;

        void LateUpdate()
        {
            if (player == null)
                return;

            transform.SetPositionAndRotation(player.EyeWorldPosition, player.EyeWorldRotation);
        }
    }
}
