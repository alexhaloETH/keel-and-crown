using KeelAndCrown.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KeelAndCrown.Player
{
    [RequireComponent(typeof(Sail))]
    public class SailInput : StationDriver
    {
        public InputActionReference look;
        public InputActionReference hoist;

        [SerializeField] Sail _sail;
        PlayerWalker _player;

        public override InputActionMap Map => hoist.action.actionMap;

        public override void Begin(PlayerWalker player) => _player = player;

        public override void Tick()
        {
            _player.Look(look.action.ReadValue<Vector2>());
            _sail.Hoist(hoist.action.ReadValue<float>(), Time.deltaTime);
        }

        public override void End() => _player = null;

        public override string Hud =>
            $"<b>At the sail</b>   raised {_sail.Raised:P0}   apparent wind astern {_sail.ApparentTailwind:+0.0;-0.0;0.0} m/s\n"
            + "W/S raise/lower   Mouse look   E let go";

        void Reset() => _sail = GetComponent<Sail>();
    }
}
