using KeelAndCrown.Characters;
using UnityEngine;
using UnityEngine.InputSystem;
using KeelAndCrown.Vehicles;

namespace KeelAndCrown.Player
{
    [RequireComponent(typeof(PlayerWalker))]
    public class PlayerContext : MonoBehaviour
    {
        [Tooltip("Menu and Interact live in the always-on map.")]
        public InputActionReference menu;
        public InputActionReference interact;
        public InputActionReference repair;
        [Tooltip("Move, Look, Jump and Sprint live in the Player map, which is on while you walk.")]
        public InputActionReference move;
        public InputActionReference look;
        public InputActionReference jump;
        public InputActionReference sprint;
        [Tooltip("How close you must be to a station's stand point to use it, m.")]
        public float reach = 2f;
        [Tooltip("Debug: in Play mode, right-click this component and pick Board Target to move onto this vehicle.")]
        public Vehicle boardTarget;

        public StationDriver Station { get; private set; }
        public bool MenuOpen { get; private set; }

        PlayerWalker _player;
        InputActionMap _global, _walk, _stationMap;
        StationDriver _nearest;
        GUIStyle _hudStyle, _centerStyle;

        PartHealth _repairingPart;
        StationDriver _repairingStation;

        void Awake()
        {
            _player = GetComponent<PlayerWalker>();
            _global = menu.action.actionMap;
            _walk = move.action.actionMap;
        }

        void OnEnable()
        {
            foreach (InputActionMap map in _global.asset.actionMaps)
                map.Disable();
            _global.Enable();
            _player.SteppedOff += OnSteppedOff;
            Apply();
        }

        void OnDisable()
        {
            _player.SteppedOff -= OnSteppedOff;
            if (Station != null)
                Leave();
            _walk.Disable();
            _global.Disable();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            if (_stationMap != null && Station == null)
                Leave();

            if (menu.action.WasPressedThisFrame())
                SetMenu(!MenuOpen);
            if (MenuOpen)
                return;

            _nearest = Station == null ? Nearest() : null;
            if (interact.action.WasPressedThisFrame())
            {
                if (Station != null)
                    Leave();
                else if (_nearest != null)
                    Enter(_nearest);
            }
            
            if (repair.action.WasPressedThisFrame())
            {
                if (_repairingPart != null)
                {
                    _repairingPart.StopRepair();
                    _repairingPart = null;
                }
                else if (_nearest != null && _nearest.repairableParts != null)
                {
                    PartHealth worst = null;
                    float worstRatio = 1f;
                    
                    Debug.Log(_nearest.repairableParts.Length);
                    
                    foreach (PartHealth p in _nearest.repairableParts)
                    {
                        if (p != null && p.HealthRatio < worstRatio)
                        {
                            worst = p;
                            worstRatio = p.HealthRatio;
                        }
                    }
                    if (worst != null && worstRatio < 1f)
                    {
                        _repairingPart = worst;
                        worst.StartRepair();
                    }
                }
            }

            if (_repairingPart != null)
            {
                _repairingPart.RestoreHealth(_repairingPart.repairRate * Time.deltaTime);
                if (_repairingPart.HealthRatio >= 1f)
                {
                    _repairingPart.StopRepair();
                    _repairingPart = null;
                }
            }

            if (Station != null)
            {
                _player.Walk(Vector2.zero);
                Station.Tick();
                Practice(JobAt(Station));
                return;
            }
            if (_repairingPart != null)
            {
                _player.Walk(Vector2.zero);
                Practice(Job.Repair);
                return;
            }
            _player.Look(look.action.ReadValue<Vector2>());
            _player.Walk(move.action.ReadValue<Vector2>());
            _player.Sprint(sprint.action.IsPressed());
            if (jump.action.WasPressedThisFrame())
                _player.Jump();
        }

        void Practice(Job? job)
        {
            if (job != null && _player.crew != null)
                _player.crew.Practice(job.Value, Time.deltaTime);
        }

        static Job? JobAt(StationDriver station) => station switch
        {
            HelmInput => Job.Piloting,
            CannonInput => Job.Gunnery,
            SailInput => Job.Rigging,
            _ => null,
        };

        void Enter(StationDriver station)
        {
            Station = station;
            _stationMap = station.Map;
            _nearest = null;
            _player.StandAt(station.Stand);
            station.Begin(_player);
            Apply();
        }

        void Leave()
        {
            StationDriver station = Station;
            InputActionMap map = _stationMap;
            Station = null;
            _stationMap = null;
            map?.Disable();
            if (station != null)
                station.End();
            Apply();
        }

        public void Board(Vehicle vehicle)
        {
            if (Station != null)
                Leave();
            if (_repairingPart != null)
            {
                _repairingPart.StopRepair();
                _repairingPart = null;
            }
            _nearest = null;
            _player.Board(vehicle);
        }

        void OnSteppedOff(Vehicle vehicle) => Debug.Log($"[Player] stepped off {vehicle.name}");

        [ContextMenu("Board Target")]
        void BoardTarget()
        {
            if (Application.isPlaying && boardTarget != null)
                Board(boardTarget);
        }

        void SetMenu(bool open)
        {
            MenuOpen = open;
            Time.timeScale = open ? 0f : 1f;
            Apply();
        }

        void Apply()
        {
            bool playing = !MenuOpen;
            Toggle(_walk, playing && Station == null);
            if (_stationMap != null)
                Toggle(_stationMap, playing);
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
        }

        static void Toggle(InputActionMap map, bool on)
        {
            if (on)
                map.Enable();
            else
                map.Disable();
        }

        StationDriver Nearest()
        {
            StationDriver best = null;
            float bestDistSq = reach * reach;
            Vector3 playerPos = _player.FeetPosition;
            foreach (StationDriver station in StationDriver.All)
            {
                if (station.Vehicle == null || station.Vehicle != _player.Vehicle)
                    continue;
                float distSq = (playerPos - station.Stand.position).sqrMagnitude;
                if (distSq <= bestDistSq )
                {
                    // Debug.Log("");
                    // Debug.Log(Vector3.Dot(_player.transform.forward.normalized, (playerPos - _player.LocalPosition(station.Stand.position)).normalized));

                    best = station;
                    bestDistSq = distSq;
                }
            }
            return best;
        }

        void OnGUI()
        {
            _hudStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, richText = true, fontSize = 18 };
            _centerStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 18 };

            if (MenuOpen)
            {
                Rect box = new Rect(Screen.width / 2f - 130f, Screen.height / 2f - 70f, 260f, 140f);
                GUI.Box(box, "Menu");
                if (GUI.Button(new Rect(box.x + 50f, box.y + 45f, 160f, 32f), "Resume"))
                    SetMenu(false);
                GUI.Label(new Rect(box.x, box.y + 85f, box.width, 40f), "Esc to resume", _centerStyle);
                return;
            }

            GUI.Label(new Rect(Screen.width / 2f - 10f, Screen.height / 2f - 12f, 20f, 24f), "+", _centerStyle);
            string text = Station != null ? Station.Hud
                : _nearest != null ? $"<b>E</b>   {_nearest.label}"
                : "WASD walk   Shift sprint   Space jump   Mouse look   E use   Esc menu";
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height - 24f), text ?? "", _hudStyle);
            
            if (_repairingPart != null)
                GUI.Label(new Rect(Screen.width / 2f - 50f, Screen.height - 30f, 100f, 20f),
                    $"Repairing: {_repairingPart.HealthRatio:P0}", _centerStyle);
        }
    }
}
