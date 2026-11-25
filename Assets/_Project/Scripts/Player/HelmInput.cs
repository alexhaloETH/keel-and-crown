using KeelAndCrown.Ship;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeelAndCrown.Player
{
    [RequireComponent(typeof(ShipHelm))]
    public class HelmInput : StationDriver
    {
        public InputActionReference look;
        public InputActionReference rudder;
        public InputActionReference climb;
        public InputActionReference throttleUp;
        public InputActionReference throttleDown;

        ShipHelm _helm;
        DeckPlayer _player;

        public override InputActionMap Map => rudder.action.actionMap;

        void Awake() => _helm = GetComponent<ShipHelm>();

        public override void Begin(DeckPlayer player) => _player = player;

        public override void Tick()
        {
            _player.Look(look.action.ReadValue<Vector2>());
            _helm.Steer(rudder.action.ReadValue<float>(), climb.action.ReadValue<float>());
            if (throttleUp.action.WasPressedThisFrame())
                _helm.StepThrottle(1);
            if (throttleDown.action.WasPressedThisFrame())
                _helm.StepThrottle(-1);
        }

        public override void End()
        {
            _helm.Steer(0f, 0f);
            _player = null;
        }

        public override string Hud =>
            $"<b>At the helm</b>   {_helm.NotchName}\n"
            + "W/S throttle   A/D rudder   Space/Ctrl climb/dive   Mouse look   E let go";
    }
}
