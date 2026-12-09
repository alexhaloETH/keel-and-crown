using System.Collections.Generic;
using System.Text;
using KeelAndCrown.Characters;
using UnityEngine;
using UnityEngine.InputSystem;
using KeelAndCrown.Vehicles;

namespace KeelAndCrown.Player
{
    [RequireComponent(typeof(PlayerWalker))]
    public class PlayerContext : MonoBehaviour
    {
        [Tooltip("Menu, Interact and Repair live in the always-on map.")]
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
        [Tooltip("Debug: in Play mode, right-click this component and pick Board Target to move onto this vehicle. Damage Vehicle hurts every part your vehicle's stations repair.")]
        public Vehicle boardTarget;

        [Header("Falling off")]
        [Tooltip("Seconds to fade to black after you step off your vehicle.")]
        public float fadeOut = 0.35f;
        [Tooltip("Seconds the screen stays black once you're back on board.")]
        public float blackHold = 0.15f;
        [Tooltip("Seconds to fade back in. Input returns once it's clear.")]
        public float fadeIn = 0.35f;

        public StationDriver Station { get; private set; }
        public bool MenuOpen { get; private set; }
        public bool Respawning { get; private set; }
        public StationDriver RepairingAt { get; private set; }
        public PartHealth RepairingPart { get; private set; }
        public string RepairingName { get; private set; }
        public bool Walking => !MenuOpen && !Respawning && Station == null && RepairingAt == null;

        public float Blackout
        {
            get
            {
                if (!Respawning)
                    return 0f;
                if (_respawnTime < fadeOut)
                    return Mathf.InverseLerp(0f, fadeOut, _respawnTime);
                float clearing = _respawnTime - fadeOut - blackHold;
                return clearing <= 0f ? 1f : 1f - Mathf.InverseLerp(0f, fadeIn, clearing);
            }
        }

        PlayerWalker _player;
        InputActionMap _global, _walk, _stationMap;
        StationDriver _nearest;
        GUIStyle _hudStyle, _centerStyle, _listStyle;

        Vehicle _fallenFrom;
        float _respawnTime;
        bool _reboarded;

        readonly List<StationDriver> _stations = new List<StationDriver>();
        readonly StringBuilder _text = new StringBuilder();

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
            StopRepair();
            Respawning = false;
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
            if (Respawning)
            {
                TickRespawn();
                return;
            }

            _nearest = Station == null && RepairingAt == null ? Nearest() : null;
            if (interact.action.WasPressedThisFrame())
            {
                if (RepairingAt != null)
                    StopRepair();
                else if (Station != null)
                    Leave();
                else if (_nearest != null)
                    Enter(_nearest);
            }
            if (repair.action.WasPressedThisFrame())
            {
                if (RepairingAt != null)
                    StopRepair();
                else
                    RepairAt(Station != null ? Station : _nearest);
            }

            if (RepairingAt != null)
            {
                TickRepair();
                Practice(Job.Repair);
                _player.Walk(Vector2.zero);
                _player.Look(look.action.ReadValue<Vector2>());
                return;
            }
            if (Station != null)
            {
                _player.Walk(Vector2.zero);
                Station.Tick();
                Practice(JobAt(Station));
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
            StopRepair();
            _nearest = null;
            _player.Board(vehicle);
        }

        public bool RepairAt(StationDriver station)
        {
            if (station == null || Respawning || !station.Worst(out PartHealth part, out string partName))
                return false;
            if (Station != null)
                Leave();
            RepairingAt = station;
            _nearest = null;
            _player.StandAt(station.Stand);
            Work(part, partName);
            return true;
        }

        void Work(PartHealth part, string partName)
        {
            RepairingPart = part;
            RepairingName = partName;
            part.StartRepair();
        }

        void TickRepair()
        {
            PartHealth part = RepairingPart;
            if (part != null)
            {
                part.RestoreHealth(part.repairRate * Time.deltaTime);
                if (part.HealthRatio < 1f)
                    return;
                part.StopRepair();
            }
            if (RepairingAt != null && RepairingAt.Worst(out PartHealth next, out string nextName))
                Work(next, nextName);
            else
                StopRepair();
        }

        void StopRepair()
        {
            if (RepairingPart != null)
                RepairingPart.StopRepair();
            RepairingPart = null;
            RepairingName = null;
            RepairingAt = null;
        }

        void OnSteppedOff(Vehicle vehicle)
        {
            Debug.Log($"[Player] stepped off {vehicle.name}");
            if (Station != null)
                Leave();
            StopRepair();
            _fallenFrom = vehicle;
            _respawnTime = 0f;
            _reboarded = false;
            _nearest = null;
            _player.Walk(Vector2.zero);
            _player.Sprint(false);
            Respawning = true;
            Apply();
        }

        void TickRespawn()
        {
            _respawnTime += Time.deltaTime;
            if (!_reboarded && _respawnTime >= fadeOut)
            {
                _reboarded = true;
                if (_fallenFrom != null)
                    Board(_fallenFrom);
            }
            if (_respawnTime < fadeOut + blackHold + fadeIn)
                return;
            Respawning = false;
            _fallenFrom = null;
            Apply();
        }

        [ContextMenu("Board Target")]
        void BoardTarget()
        {
            if (Application.isPlaying && boardTarget != null)
                Board(boardTarget);
        }

        [ContextMenu("Damage Vehicle")]
        void DamageVehicle()
        {
            if (!Application.isPlaying || _player.Vehicle == null)
                return;
            _player.Vehicle.FindAll(_stations);
            foreach (StationDriver station in _stations)
                foreach (var (health, _) in station.Repairs)
                    if (health != null)
                        health.TakeDamage(health.maxHealth * Random.Range(0.2f, 0.8f));
        }

        void SetMenu(bool open)
        {
            MenuOpen = open;
            Time.timeScale = open ? 0f : 1f;
            Apply();
        }

        void Apply()
        {
            bool playing = !MenuOpen && !Respawning;
            Toggle(_walk, playing && Station == null);
            if (_stationMap != null)
                Toggle(_stationMap, playing);
            Cursor.lockState = MenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = MenuOpen;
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
            GUI.depth = -10;
            _hudStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, richText = true, fontSize = 18 };
            _centerStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, fontSize = 18 };
            _listStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, richText = true, fontSize = 16 };

            if (!MenuOpen && !Respawning)
                DrawHud();
            DrawBlackout();
            if (MenuOpen)
                DrawMenu();
        }

        void DrawMenu()
        {
            Rect box = new Rect(Screen.width / 2f - 130f, Screen.height / 2f - 70f, 260f, 140f);
            GUI.Box(box, "Menu");
            if (GUI.Button(new Rect(box.x + 50f, box.y + 45f, 160f, 32f), "Resume"))
                SetMenu(false);
            GUI.Label(new Rect(box.x, box.y + 85f, box.width, 40f), "Esc to resume", _centerStyle);
        }

        void DrawHud()
        {
            GUI.Label(new Rect(Screen.width / 2f - 10f, Screen.height / 2f - 12f, 20f, 24f), "+", _centerStyle);
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height - 24f), Prompt(), _hudStyle);
            if (RepairingAt != null)
                DrawRepairBar();
            DrawDamageList();
        }

        string Prompt()
        {
            if (RepairingAt != null)
                return "<b>G</b> or <b>E</b>   stop repairing   Mouse look";
            if (Station != null)
                return Station.Hud + RepairHint(Station, "\n");
            if (_nearest != null)
            {
                string covers = Coverage(_nearest);
                return $"<b>E</b>   {_nearest.label}{RepairHint(_nearest, "      ")}"
                    + (covers.Length > 0 ? $"\n<size=14>{covers}</size>" : "");
            }
            return "WASD walk   Shift sprint   Space jump   Mouse look   E use   G repair   Esc menu";
        }

        static string RepairHint(StationDriver station, string separator) =>
            station.Worst(out PartHealth part, out string partName)
                ? $"{separator}<b>G</b>   repair {partName} ({Condition(part)})"
                : "";

        static string Condition(PartHealth part) => part.IsFunctional ? part.HealthRatio.ToString("P0") : "destroyed";

        string Coverage(StationDriver station)
        {
            IReadOnlyList<(PartHealth health, string name)> parts = station.Repairs;
            if (parts.Count == 0)
                return "";
            _text.Clear().Append("repairs ");
            for (int i = 0; i < parts.Count;)
            {
                int same = 1;
                while (i + same < parts.Count && parts[i + same].name == parts[i].name)
                    same++;
                if (i > 0)
                    _text.Append(" · ");
                _text.Append(parts[i].name);
                if (same > 1)
                    _text.Append(" ×").Append(same);
                i += same;
            }
            if (station.Damaged == 0)
                _text.Append(", all sound");
            return _text.ToString();
        }

        void DrawRepairBar()
        {
            if (RepairingPart == null)
                return;
            float ratio = RepairingPart.HealthRatio;
            int after = RepairingAt.Damaged - 1;
            Rect bar = new Rect(Screen.width / 2f - 150f, Screen.height - 96f, 300f, 14f);
            GUI.Label(new Rect(0f, bar.y - 30f, Screen.width, 26f),
                $"Repairing <b>{RepairingName}</b>   {ratio:P0}" + (after > 0 ? $"   ({after} more after)" : ""), _centerStyle);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = new Color(0.45f, 0.85f, 0.4f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void DrawDamageList()
        {
            Vehicle vehicle = _player.Vehicle;
            if (vehicle == null)
                return;
            vehicle.FindAll(_stations);
            _text.Clear();
            foreach (StationDriver station in _stations)
                foreach ((PartHealth health, string partName) in station.Repairs)
                    if (health != null && health.HealthRatio < 1f)
                        _text.Append('\n').Append(partName).Append("   ").Append(Condition(health))
                            .Append("   at the ").Append(station.DisplayName);
            if (_text.Length > 0)
                GUI.Label(new Rect(Screen.width - 572f, 12f, 560f, Screen.height / 2f), "<b>Damaged</b>" + _text, _listStyle);
        }

        void DrawBlackout()
        {
            float alpha = Blackout;
            if (alpha <= 0f)
                return;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
