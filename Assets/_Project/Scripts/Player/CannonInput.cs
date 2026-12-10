using KeelAndCrown.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeelAndCrown.Player
{
    [RequireComponent(typeof(Cannon))]
    public class CannonInput : StationDriver
    {
        public InputActionReference look;
        public InputActionReference fire;

        [SerializeField] Cannon _cannon;
        PlayerWalker _player;

        public override InputActionMap Map => fire.action.actionMap;

        public override void Begin(PlayerWalker player)
        {
            _player = player;
            _player.SetView(_player.LocalYaw(transform), 0f);
        }

        public override void Tick()
        {
            _player.Look(look.action.ReadValue<Vector2>());
            float mount = _player.LocalYaw(transform);
            _cannon.Aim(Mathf.DeltaAngle(mount, _player.ViewYaw), -_player.ViewPitch);
            _player.SetView(mount + _cannon.Traverse, -_cannon.Elevation);

            if (fire.action.WasPressedThisFrame())
                _cannon.Fire();
        }

        public override void End() => _player = null;

        public override string Hud =>
            $"<b>At the cannon</b>   traverse {_cannon.Traverse:+0;-0;0}°   elevation {_cannon.Elevation:+0;-0;0}°   {Status}\n"
            + "Mouse aim   Left click fire   E let go";

        string Status => _cannon.Broken ? "<b>broken</b>" : _cannon.Reloading > 0f ? $"reloading {_cannon.Reloading:0.0} s" : "<b>ready</b>";
    }
}
