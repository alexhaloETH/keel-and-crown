using KeelAndCrown.Ship;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeelAndCrown.Player
{
    [RequireComponent(typeof(Cannon))]
    public class CannonInput : StationDriver
    {
        public InputActionReference look;
        public InputActionReference fire;
        public float shotFlash = 0.4f;

        Cannon _cannon;
        DeckPlayer _player;
        float _flash;

        public override InputActionMap Map => fire.action.actionMap;

        void Awake() => _cannon = GetComponent<Cannon>();

        public override void Begin(DeckPlayer player)
        {
            _player = player;
            _flash = 0f;
            _player.SetView(_player.LocalYaw(transform), 0f);
        }

        public override void Tick()
        {
            _player.Look(look.action.ReadValue<Vector2>());
            float mount = _player.LocalYaw(transform);
            _cannon.Aim(Mathf.DeltaAngle(mount, _player.ViewYaw), -_player.ViewPitch);
            _player.SetView(mount + _cannon.Traverse, -_cannon.Elevation);

            if (fire.action.WasPressedThisFrame())
                _flash = shotFlash;
            _flash = Mathf.Max(0f, _flash - Time.unscaledDeltaTime);
        }

        public override void End() => _player = null;

        public override string Hud =>
            (_flash > 0f ? "<size=40><b>SHOOT!</b></size>\n" : "")
            + $"<b>At the cannon</b>   traverse {_cannon.Traverse:+0;-0;0}°   elevation {_cannon.Elevation:+0;-0;0}°\n"
            + "Mouse aim   Left click fire   E let go";
    }
}
