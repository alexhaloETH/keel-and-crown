using System.Globalization;
using System.IO;
using System.Text;
using KeelAndCrown.Parts;
using KeelAndCrown.Vehicles;
using UnityEngine;

namespace KeelAndCrown.Testing
{
    [DefaultExecutionOrder(-120)]
    public class ScenarioRunner : MonoBehaviour
    {
        public Vehicle[] vehicles = new Vehicle[0];
        public ScenarioCommand[] commands = new ScenarioCommand[0];
        public float duration = 15f;
        public float sampleInterval = 0.1f;
        [Tooltip("Results go to <outputPath>.samples.csv and <outputPath>.events.csv.")]
        public string outputPath = "Logs/Scenarios/scenario";

        readonly StringBuilder _samples = new StringBuilder("t,vehicle,x,y,z,pitch,yaw,roll,vx,vy,vz,speed,yawRate,grounded,altitude,lift,thrust,mass\n");
        readonly StringBuilder _events = new StringBuilder("t,vehicle,event,other,relativeSpeed,impulse,x,y,z\n");
        float[] _rudder;
        float[] _climb;
        int _next;
        float _nextSample;
        bool _done;

        void Start()
        {
            _rudder = new float[vehicles.Length];
            _climb = new float[vehicles.Length];
            System.Array.Sort(commands, (a, b) => a.time.CompareTo(b.time));
            foreach (Vehicle vehicle in vehicles)
            {
                vehicle.gameObject.AddComponent<CollisionRecorder>().Bind(this, vehicle.name);
                if (vehicle.TryGetComponent(out ImpactDamage impacts))
                {
                    string label = vehicle.name;
                    impacts.PartDamaged += (part, damage) => Damaged(label, part, damage);
                }
            }
        }

        void Damaged(string vehicle, PartHealth part, float damage)
        {
            string where = part.transform.parent != null ? part.transform.parent.name : part.name;
            Event(Time.fixedTime, vehicle, $"damage={F(damage)} left={F(part.CurrentHealth)}", where, 0f, 0f, part.transform.position);
        }

        void FixedUpdate()
        {
            if (_done)
                return;
            float t = Time.fixedTime;
            while (_next < commands.Length && commands[_next].time <= t)
                Apply(commands[_next++], t);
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
                    PartHealth health = FindHealth(vehicle, c.socket, c.copy);
                    if (health != null)
                        health.TakeDamage(c.value);
                    break;
                case ScenarioAction.Speed:
                    vehicle.Body.linearVelocity = vehicle.transform.forward * c.value;
                    break;
                case ScenarioAction.Sail:
                    Sail sail = vehicle.Find<Sail>();
                    if (sail != null)
                        sail.SetRaised(c.value);
                    break;
            }
            Event(t, vehicle.name, $"{c.action}={F(c.value)}{(string.IsNullOrEmpty(c.socket) ? "" : "@" + c.socket)}", "", 0f, 0f, vehicle.transform.position);
        }

        static PartHealth FindHealth(Vehicle vehicle, string socketName, int copy)
        {
            foreach (VehicleSocket socket in vehicle.Sockets)
                if (socket.name == socketName && copy < socket.Instances.Count)
                    return socket.Instances[copy].GetComponent<PartHealth>();
            return null;
        }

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

        void Event(float t, string vehicle, string kind, string other, float relativeSpeed, float impulse, Vector3 at)
        {
            _events.Append(F(t)).Append(',').Append(vehicle).Append(',').Append(kind).Append(',').Append(other).Append(',')
                .Append(F(relativeSpeed)).Append(',').Append(F(impulse)).Append(',')
                .Append(F(at.x)).Append(',').Append(F(at.y)).Append(',').Append(F(at.z)).Append('\n');
        }

        void Finish()
        {
            _done = true;
            string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(outputPath + ".samples.csv", _samples.ToString());
            File.WriteAllText(outputPath + ".events.csv", _events.ToString());
            Debug.Log($"[Scenario] finished, results in {Path.GetFullPath(outputPath)}.*.csv");
#if UNITY_EDITOR
            if (Application.isBatchMode)
                UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static string F(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
