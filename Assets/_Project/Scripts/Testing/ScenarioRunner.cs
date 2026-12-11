using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using KeelAndCrown.Parts;
using KeelAndCrown.Player;
using KeelAndCrown.Vehicles;
using KeelAndCrown.Weapons;
using UnityEngine;

namespace KeelAndCrown.Testing
{
    [DefaultExecutionOrder(-120)]
    public class ScenarioRunner : MonoBehaviour
    {
        public Vehicle[] vehicles = new Vehicle[0];
        [Tooltip("Driven by the commands whose vehicle is -1. Its rows go to <outputPath>.player.csv, in its vehicle's space.")]
        public PlayerWalker player;
        public ScenarioCommand[] commands = new ScenarioCommand[0];
        public float duration = 15f;
        public float sampleInterval = 0.1f;
        [Tooltip("Results go to <outputPath>.samples.csv and <outputPath>.events.csv.")]
        public string outputPath = "Logs/Scenarios/scenario";
        [Tooltip("Optional: the player's PlayerContext, for falling off and repairs. Move and Sprint only reach the player while it takes walking input.")]
        public PlayerContext context;

        readonly StringBuilder _samples = new StringBuilder("t,vehicle,x,y,z,pitch,yaw,roll,vx,vy,vz,speed,yawRate,grounded,altitude,lift,thrust,mass\n");
        readonly StringBuilder _events = new StringBuilder("t,vehicle,event,other,relativeSpeed,impulse,x,y,z\n");
        readonly StringBuilder _player = new StringBuilder("t,on,x,y,z,vx,vy,vz,speed,grounded,yaw\n");
        readonly List<CollisionRecorder> _recorders = new List<CollisionRecorder>();
        float[] _rudder;
        float[] _climb;
        int _next;
        float _nextSample;
        bool _done;
        bool _wasGrounded, _inAir;
        Vector3 _floor, _takeoff;
        float _takeoffAt, _apex;

        string PlayerOn => player.Vehicle != null ? player.Vehicle.name : "";

        Vector2 _walk;
        bool _sprint;
        Vehicle _steppedOff, _riding, _trackedOn;
        float _steppedOffAt, _steppedOffY, _lowestOff;
        bool _wasBlack, _wasRespawning, _wasWalking = true;
        PartHealth _repairing;
        string _repairingName;
        float _repairStart;
        StationDriver _station;
        readonly ScenarioInput _input = new ScenarioInput();
        bool _walks;
        readonly List<Fitting> _fittings = new List<Fitting>();

        class Fitting
        {
            public Vehicle vehicle;
            public VehiclePart part;
            public string socket;
            public float last, from, since = -1f;
        }

        void Awake()
        {
            if (Application.isBatchMode && Time.captureDeltaTime == 0f)
                Time.captureDeltaTime = Time.fixedDeltaTime;
        }

        void Start()
        {
            _rudder = new float[vehicles.Length];
            _climb = new float[vehicles.Length];
            System.Array.Sort(commands, (a, b) => a.time.CompareTo(b.time));
            foreach (ScenarioCommand c in commands)
                _walks |= c.vehicle < 0 && (c.action == ScenarioAction.Move || c.action == ScenarioAction.Sprint);
            foreach (Vehicle vehicle in vehicles)
            {
                foreach (VehicleSocket socket in vehicle.Sockets)
                    foreach (VehiclePart part in socket.Parts)
                        if (part is Cannon || part is Helm || part is Sail)
                            _fittings.Add(new Fitting { vehicle = vehicle, part = part, socket = socket.name, last = Reading(part) });
                var recorder = vehicle.gameObject.AddComponent<CollisionRecorder>();
                recorder.Bind(this, vehicle.name);
                _recorders.Add(recorder);
                if (vehicle.Damage == null)
                    continue;
                vehicle.Damage.PartDamaged += (part, damage) => Damaged(vehicle, part, damage);
                if (vehicle.Damage.Hull != null)
                    vehicle.Damage.Hull.Destroyed += _ => Event(Time.fixedTime, vehicle.name, "wrecked", "", 0f, 0f, vehicle.transform.position);
            }
            if (player != null)
            {
                player.SteppedOff += vehicle =>
                {
                    _steppedOff = vehicle;
                    _steppedOffAt = Time.fixedTime;
                    _wasGrounded = _inAir = false;
                };
                _riding = _trackedOn = player.Vehicle;
            }
        }

        void Damaged(Vehicle vehicle, PartHealth part, float damage)
        {
            string where = part == vehicle.Damage.Hull ? "Hull" : part.transform.parent != null ? part.transform.parent.name : part.name;
            Event(Time.fixedTime, vehicle.name, $"damage={F(damage)} left={F(part.CurrentHealth)}", where, 0f, 0f, part.transform.position);
        }

        void Landed(string shooter, Projectile shot)
        {
            RaycastHit hit = shot.Hit;
            Vector3 carried = hit.rigidbody != null ? hit.rigidbody.GetPointVelocity(hit.point) : Vector3.zero;
            string target = shot.Struck != null ? $"{shot.Struck.name}/{hit.collider.name}" : hit.collider.name;
            Event(Time.fixedTime, shooter, $"landed {shot.Definition.name} flight={F(shot.Age)}", target, (shot.Velocity - carried).magnitude, 0f, hit.point);
        }

        void FixedUpdate()
        {
            if (_done)
                return;
            float t = Time.fixedTime;
            _input.Tick(t);
            while (_next < commands.Length && commands[_next].time <= t)
                Apply(commands[_next++], t);
            WatchFittings(t);
            if (player != null)
            {
                if (_walks && (context == null || context.Walking))
                {
                    player.Walk(_walk);
                    player.Sprint(_sprint);
                }
                if (player.Vehicle != _trackedOn || context != null && context.Station != _station)
                    _wasGrounded = _inAir = false;
                _trackedOn = player.Vehicle;
                Track(t);
                Watch(t);
            }
            if (t >= _nextSample)
            {
                Sample(t);
                _nextSample += sampleInterval;
            }
            if (t >= duration)
                Finish();
        }

        void Apply(in ScenarioCommand c, float t)
        {
            if (c.vehicle < 0)
            {
                Drive(c, t);
                return;
            }
            Vehicle vehicle = vehicles[c.vehicle];
            Helm helm = vehicle.Find<Helm>();
            switch (c.action)
            {
                case ScenarioAction.Notch:
                    if (helm != null)
                        helm.SetNotch((int)c.value);
                    break;
                case ScenarioAction.Rudder:
                    _rudder[c.vehicle] = c.value;
                    if (helm != null)
                        helm.Steer(_rudder[c.vehicle], _climb[c.vehicle]);
                    break;
                case ScenarioAction.Climb:
                    _climb[c.vehicle] = c.value;
                    if (helm != null)
                        helm.Steer(_rudder[c.vehicle], _climb[c.vehicle]);
                    break;
                case ScenarioAction.Damage:
                    PartHealth health = HealthAt(vehicle, c);
                    if (health != null)
                    {
                        health.TakeDamage(c.value);
                        Looked(t, vehicle, c.socket, health);
                    }
                    break;
                case ScenarioAction.Speed:
                    vehicle.Body.linearVelocity = vehicle.transform.forward * c.value;
                    break;
                case ScenarioAction.Sail:
                    Sail sail = vehicle.Find<Sail>();
                    if (sail != null)
                        sail.SetRaised(c.value);
                    break;
                case ScenarioAction.Fire:
                    Cannon cannon = Find<Cannon>(vehicle, c.socket, c.copy);
                    Projectile shot = null;
                    if (cannon != null)
                    {
                        cannon.Aim(cannon.Traverse, c.value);
                        shot = cannon.Fire();
                    }
                    if (shot != null)
                        shot.Landed += landed => Landed(vehicle.name, landed);
                    else
                        Event(t, vehicle.name, cannon == null ? "refused (no cannon)" : cannon.Broken ? "refused (broken)" : $"refused (reloading {F(cannon.Reloading)} s)", c.socket, 0f, 0f, vehicle.transform.position);
                    break;
                case ScenarioAction.Aim:
                    Cannon aimed = Find<Cannon>(vehicle, c.socket, c.copy);
                    if (aimed != null)
                        aimed.Aim(c.value, aimed.Elevation);
                    break;
                case ScenarioAction.Restore:
                    PartHealth restored = HealthAt(vehicle, c);
                    if (restored != null)
                    {
                        restored.RestoreHealth(c.value);
                        Looked(t, vehicle, c.socket, restored);
                    }
                    break;
            }
            Event(t, vehicle.name, $"{c.action}={F(c.value)}{(string.IsNullOrEmpty(c.socket) ? "" : "@" + c.socket)}", "", 0f, 0f, vehicle.transform.position);
        }

        void Drive(in ScenarioCommand c, float t)
        {
            switch (c.action)
            {
                case ScenarioAction.Place:
                    StationDriver at = player.Vehicle != null ? FindStation(player.Vehicle, c.socket) : null;
                    Transform spot = at != null ? at.Stand : player.Vehicle != null ? player.Vehicle.transform.Find(c.socket) : null;
                    if (spot != null)
                        player.StandAt(spot);
                    _wasGrounded = _inAir = false;
                    break;
                case ScenarioAction.Press:
                    if (!_input.Press(c.socket, c.value, t))
                        PlayerEvent(t, $"no key {c.socket}");
                    break;
                case ScenarioAction.Look:
                    Vector2 degrees = c.socket == "Up" ? new Vector2(0f, c.value) : new Vector2(c.value, 0f);
                    _input.MoveMouse(degrees / player.lookSensitivity);
                    break;
                case ScenarioAction.Board:
                    Vehicle target = vehicles[(int)c.value];
                    if (context != null)
                        context.Board(target);
                    else
                        player.Board(target);
                    _wasGrounded = _inAir = false;
                    break;
                case ScenarioAction.Face:
                    player.SetView(c.value, 0f);
                    break;
                case ScenarioAction.Move:
                    _walk = new Vector2(0f, c.value);
                    break;
                case ScenarioAction.Sprint:
                    _sprint = c.value > 0.5f;
                    break;
                case ScenarioAction.Jump:
                    player.Jump();
                    break;
                case ScenarioAction.Repair:
                    StationDriver station = player.Vehicle != null ? FindStation(player.Vehicle, c.socket) : null;
                    if (station == null)
                        PlayerEvent(t, $"no station at {c.socket}");
                    else if (context == null || !context.RepairAt(station))
                        PlayerEvent(t, $"nothing to repair at the {station.DisplayName}");
                    _wasGrounded = _inAir = false;
                    break;
            }
            Event(t, player.name, $"{c.action}={F(c.value)}{(string.IsNullOrEmpty(c.socket) ? "" : "@" + c.socket)}", PlayerOn, 0f, 0f, player.LocalFeet);
        }

        void Track(float t)
        {
            bool grounded = player.Grounded;
            Vector3 at = player.LocalFeet;
            if (grounded && _inAir)
            {
                Vector3 offset = at - _takeoff;
                Event(t, player.name, $"land air={F(t - _takeoffAt)} apex={F(_apex - _takeoff.y)} offset={F(new Vector2(offset.x, offset.z).magnitude)} drop={F(-offset.y)}",
                    PlayerOn, 0f, 0f, at);
                _inAir = false;
            }
            else if (!grounded && _wasGrounded)
            {
                _inAir = true;
                _takeoff = _floor;
                _takeoffAt = t;
                _apex = at.y;
                Event(t, player.name, "takeoff", PlayerOn, 0f, 0f, _floor);
            }
            if (grounded)
                _floor = at;
            else
                _apex = Mathf.Max(_apex, at.y);
            _wasGrounded = grounded;

            Vector3 v = player.LocalVelocity;
            _player.Append(F(t)).Append(',').Append(PlayerOn).Append(',')
                .Append(F(at.x)).Append(',').Append(F(at.y)).Append(',').Append(F(at.z)).Append(',')
                .Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(',')
                .Append(F(new Vector2(v.x, v.z).magnitude)).Append(',')
                .Append(grounded ? "1" : "0").Append(',').Append(F(player.ViewYaw)).Append('\n');
        }

        static PartHealth HealthAt(Vehicle vehicle, in ScenarioCommand c) =>
            c.socket == "Hull" && vehicle.Damage != null ? vehicle.Damage.Hull : Find<PartHealth>(vehicle, c.socket, c.copy);

        void Looked(float t, Vehicle vehicle, string socket, PartHealth health)
        {
            if (health.looks.Length == 0)
                return;
            var shown = new StringBuilder();
            foreach (PartLook look in health.looks)
            {
                int on = 0;
                foreach (Renderer renderer in look.renderers)
                    if (renderer != null && renderer.enabled)
                        on++;
                shown.Append(shown.Length > 0 ? " " : "").Append(on).Append('/').Append(look.renderers.Length);
            }
            Event(t, vehicle.name, $"look={health.Look} health={F(health.CurrentHealth)} shown={shown}", socket, 0f, 0f, health.transform.position);
        }

        static T Find<T>(Vehicle vehicle, string socketName, int copy) where T : Component
        {
            foreach (VehicleSocket socket in vehicle.Sockets)
                if (socket.name == socketName && copy < socket.Instances.Count)
                    return socket.Instances[copy].GetComponent<T>();
            return null;
        }

        static StationDriver FindStation(Vehicle vehicle, string socketName)
        {
            foreach (VehicleSocket socket in vehicle.Sockets)
                if (socket.name == socketName)
                    foreach (VehiclePart part in socket.Parts)
                        if (part is StationDriver station)
                            return station;
            return null;
        }

        void Watch(float t)
        {
            if (_steppedOff != null)
            {
                _steppedOffY = _lowestOff = player.FeetPosition.y;
                Event(_steppedOffAt, player.name, "stepped off", _steppedOff.name, 0f, 0f, player.LocalFeet);
                _steppedOff = null;
            }
            Vehicle riding = player.Vehicle;
            if (riding == null)
                _lowestOff = Mathf.Min(_lowestOff, player.FeetPosition.y);
            if (context == null)
                return;

            bool black = context.Blackout >= 0.999f;
            if (black && !_wasBlack)
                PlayerEvent(t, $"black {F(t - _steppedOffAt)}s after stepping off");
            _wasBlack = black;

            if (riding != null && riding != _riding)
                PlayerEvent(t, $"boarded {F(OffBoardPoint(riding))} m from its BoardPoint"
                    + (_riding == null && t > 0.1f ? $" after falling {F(_steppedOffY - _lowestOff)} m" : ""));
            _riding = riding;

            if (_wasRespawning && !context.Respawning)
                PlayerEvent(t, $"clear {F(t - _steppedOffAt)}s after stepping off and {F(riding != null ? OffBoardPoint(riding) : -1f)} m from the BoardPoint");
            _wasRespawning = context.Respawning;

            if (context.Walking != _wasWalking)
                PlayerEvent(t, context.Walking ? "walking input on" : "walking input off");
            _wasWalking = context.Walking;

            if (context.Station != _station)
                PlayerEvent(t, context.Station != null ? $"at the {context.Station.DisplayName}" : $"left the {_station.DisplayName}");
            _station = context.Station;

            PartHealth part = context.RepairingPart;
            if (part == _repairing)
                return;
            if (_repairing != null)
                PlayerEvent(t, $"repaired {_repairingName} to {F(_repairing.HealthRatio * 100f)}% in {F(t - _repairStart)}s");
            if (part != null)
                PlayerEvent(t, $"repairing {context.RepairingName} from {F(part.HealthRatio * 100f)}% at the {context.RepairingAt.DisplayName}");
            else if (_repairing != null)
                PlayerEvent(t, "repair finished");
            _repairing = part;
            _repairingName = context.RepairingName;
            _repairStart = t;
        }

        float OffBoardPoint(Vehicle vehicle)
        {
            Transform point = vehicle.BoardPoint != null ? vehicle.BoardPoint : vehicle.transform;
            return Vector3.Distance(vehicle.transform.InverseTransformPoint(player.FeetPosition), vehicle.transform.InverseTransformPoint(point.position));
        }

        void PlayerEvent(float t, string kind) =>
            Event(t, player.name, kind, PlayerOn, 0f, 0f, player.LocalFeet);

        static float Reading(VehiclePart part) => part switch
        {
            Cannon cannon => cannon.Reloading,
            Helm helm => helm.Notch,
            Sail sail => sail.Raised,
            _ => 0f
        };

        void WatchFittings(float t)
        {
            foreach (Fitting f in _fittings)
            {
                float now = Reading(f.part);
                switch (f.part)
                {
                    case Cannon cannon when now > f.last + 0.01f:
                        Event(t, f.vehicle.name, $"fired traverse={F(cannon.Traverse)} elevation={F(cannon.Elevation)}", f.socket, 0f, 0f, OnBody(f.vehicle, cannon.muzzle.position));
                        break;
                    case Helm _ when now != f.last:
                        Event(t, f.vehicle.name, $"throttle notch={F(now)}", f.socket, 0f, 0f, f.vehicle.transform.position);
                        break;
                    case Sail _:
                        bool moving = !Mathf.Approximately(now, f.last);
                        if (moving && f.since < 0f)
                        {
                            f.since = t;
                            f.from = f.last;
                        }
                        else if (!moving && f.since >= 0f)
                        {
                            Event(t, f.vehicle.name, $"sail went from {F(f.from * 100f)}% to {F(now * 100f)}% in {F(t - f.since)}s", f.socket, 0f, 0f, f.vehicle.transform.position);
                            f.since = -1f;
                        }
                        break;
                }
                f.last = now;
            }
        }

        static Vector3 OnBody(Vehicle vehicle, Vector3 world)
        {
            Transform hull = vehicle.transform;
            Rigidbody body = vehicle.Body;
            return body.position + body.rotation * (Quaternion.Inverse(hull.rotation) * (world - hull.position));
        }

        void OnDestroy() => _input.Disconnect();

        void Sample(float t)
        {
            foreach (Vehicle vehicle in vehicles)
            {
                Rigidbody body = vehicle.Body;
                Vector3 p = body.position;
                Vector3 e = body.rotation.eulerAngles;
                Vector3 v = body.linearVelocity;
                float speed = Vector3.Dot(v, vehicle.transform.forward);
                float yawRate = body.angularVelocity.y * Mathf.Rad2Deg;
                string grounded, altitude, lift, thrust;
                switch (vehicle)
                {
                    case AirVehicle air:
                        grounded = air.Motor.Grounded ? "1" : "0";
                        altitude = F(air.Motor.Altitude);
                        lift = F(air.Motor.LiftShare);
                        thrust = F(air.Motor.Thrust);
                        break;
                    case GroundVehicle ground:
                        grounded = ground.Contacts.ToString(CultureInfo.InvariantCulture);
                        altitude = "";
                        lift = "";
                        thrust = F(ground.Motor.Drive);
                        break;
                    default:
                        grounded = altitude = lift = thrust = "";
                        break;
                }
                _samples.Append(F(t)).Append(',').Append(vehicle.name).Append(',')
                    .Append(F(p.x)).Append(',').Append(F(p.y)).Append(',').Append(F(p.z)).Append(',')
                    .Append(F(Mathf.DeltaAngle(0f, e.x))).Append(',').Append(F(e.y)).Append(',').Append(F(Mathf.DeltaAngle(0f, e.z))).Append(',')
                    .Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(',')
                    .Append(F(speed)).Append(',').Append(F(yawRate)).Append(',')
                    .Append(grounded).Append(',').Append(altitude).Append(',').Append(lift).Append(',').Append(thrust).Append(',')
                    .Append(F(body.mass)).Append('\n');
            }
        }

        public void Contact(string vehicle, string kind, Collision collision, float impulse)
        {
            Rigidbody other = collision.collider.attachedRigidbody;
            string otherName = other != null ? other.name : collision.collider.name;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
            Event(Time.fixedTime, vehicle, kind, otherName, collision.relativeVelocity.magnitude, impulse, point);
        }

        public void Touching(string vehicle, Collider collider, float peak)
        {
            Rigidbody other = collider.attachedRigidbody;
            Event(Time.fixedTime, vehicle, "touching", other != null ? other.name : collider.name, 0f, peak, collider.bounds.center);
        }

        void Event(float t, string vehicle, string kind, string other, float relativeSpeed, float impulse, Vector3 at)
        {
            _events.Append(F(t)).Append(',').Append(vehicle).Append(',').Append(kind).Append(',').Append(other).Append(',')
                .Append(F(relativeSpeed)).Append(',').Append(F(impulse)).Append(',')
                .Append(F(at.x)).Append(',').Append(F(at.y)).Append(',').Append(F(at.z)).Append('\n');
        }

        void Finish()
        {
            _done = true;
            foreach (CollisionRecorder recorder in _recorders)
                recorder.Flush();
            string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(outputPath + ".samples.csv", _samples.ToString());
            File.WriteAllText(outputPath + ".events.csv", _events.ToString());
            if (player != null)
                File.WriteAllText(outputPath + ".player.csv", _player.ToString());
            Debug.Log($"[Scenario] finished, results in {Path.GetFullPath(outputPath)}.*.csv");
#if UNITY_EDITOR
            if (Application.isBatchMode)
                UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
