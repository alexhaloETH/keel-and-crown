using System.Collections.Generic;
using KeelAndCrown.Cameras;
using KeelAndCrown.Characters;
using KeelAndCrown.Clips;
using KeelAndCrown.Parts;
using KeelAndCrown.Player;
using KeelAndCrown.Vehicles;
using KeelAndCrown.Testing;
using KeelAndCrown.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace KeelAndCrown.EditorTools
{
    static class Scenarios
    {
        const string Root = "Assets/_Project/";
        const string ScenePath = Root + "Tests/ScenarioRun.unity";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const float WagonSpawnHeight = 4.2f;
        const float RampThickness = 1f;

        class Setup
        {
            public readonly List<Vehicle> vehicles = new List<Vehicle>();
            public readonly List<ScenarioCommand> commands = new List<ScenarioCommand>();
            public PlayerWalker player;
            public PlayerContext context;
            public float duration = 15f;
            public float clipYaw = 300f;
            public float clipPitch = 15f;
            public bool clipYawFollowsHeading;

            public int Wagon(string name, float x, float z, float heading, float ground = 0f, string prefab = "Wagon") =>
                Spawn($"Prefabs/{prefab}.prefab", name, new Vector3(x, ground + WagonSpawnHeight, z), heading);

            public int Skiff(string name, float x, float altitude, float z, float heading, string prefab = "Skiff")
            {
                string path = $"Prefabs/{prefab}.prefab";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + path);
                float keel = asset.GetComponent<AirMotor>().keelDepth;
                return Spawn(path, name, new Vector3(x, altitude + keel, z), heading);
            }

            public int WagonOnRamp(string name, float x, float z, float heading, float angle, float length, float along)
            {
                Quaternion tilt = Quaternion.Euler(-angle, heading, 0f);
                Vector3 at = RampMiddle(x, z, angle, length) + tilt * new Vector3(0f, RampThickness * 0.5f + WagonSpawnHeight, along - length * 0.5f);
                return Spawn("Prefabs/Wagon.prefab", name, at, tilt);
            }

            int Spawn(string path, string name, Vector3 at, float heading) => Spawn(path, name, at, Quaternion.Euler(0f, heading, 0f));

            int Spawn(string path, string name, Vector3 at, Quaternion rotation)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + path);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = name;
                go.transform.SetPositionAndRotation(at, rotation);
                vehicles.Add(go.GetComponent<Vehicle>());
                return vehicles.Count - 1;
            }

            public void Cruise(int vehicle, int notch, float speed)
            {
                At(0.2f, vehicle, ScenarioAction.Notch, notch);
                At(1f, vehicle, ScenarioAction.Speed, speed);
            }

            public void GustyWind() => new GameObject("Wind").AddComponent<WindField>().drawField = false;

            public void Wind(float fromHeading, float speed)
            {
                var wind = new GameObject("Wind").AddComponent<WindField>();
                wind.fromHeading = fromHeading;
                wind.speed = speed;
                wind.angleVariance = 0f;
                wind.speedVariance = 0f;
                wind.gustStrength = 0f;
                wind.tiltVariance = 0f;
                wind.drawField = false;
            }

            public void Fit(int vehicle, string socket, string part)
            {
                var definition = AssetDatabase.LoadAssetAtPath<PartDefinition>($"{Root}Data/Parts/{part}.asset");
                foreach (VehicleSocket mount in vehicles[vehicle].GetComponentsInChildren<VehicleSocket>())
                    if (mount.name == socket)
                    {
                        mount.startingPart = definition;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(mount);
                    }
            }

            public void At(float time, int vehicle, ScenarioAction action, float value = 0f, string socket = "", int copy = 0) =>
                commands.Add(new ScenarioCommand { time = time, vehicle = vehicle, action = action, value = value, socket = socket, copy = copy });

            public void Player(int vehicle, float x, float y, float z, float yaw)
            {
                Spot(vehicle, "PlayerStart", x, y, z, yaw);
                player = new GameObject("Player").AddComponent<PlayerWalker>();
                player.startOn = vehicles[vehicle];
                player.crew = player.gameObject.AddComponent<CrewMember>();
                player.crew.species = AssetDatabase.LoadAssetAtPath<SpeciesProfile>(Root + "Data/Species/Human.asset");
                Do(0f, ScenarioAction.Place, socket: "PlayerStart");
            }

            public void Spot(int vehicle, string name, float x, float y, float z, float yaw)
            {
                Transform spot = new GameObject(name).transform;
                spot.SetParent(vehicles[vehicle].transform, false);
                spot.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            }

            public void Do(float time, ScenarioAction action, float value = 0f, string socket = "") =>
                commands.Add(new ScenarioCommand { time = time, vehicle = -1, action = action, value = value, socket = socket });

            public void Context()
            {
                context = player.gameObject.AddComponent<PlayerContext>();
                context.menu = ActionReference("Global", "Menu");
                context.interact = ActionReference("Global", "Interact");
                context.repair = ActionReference("Global", "Repair");
                context.move = ActionReference("Player", "Move");
                context.look = ActionReference("Player", "Look");
                context.jump = ActionReference("Player", "Jump");
                context.sprint = ActionReference("Player", "Sprint");
            }

            public void Ramp(float x, float z, float heading, float angle, float length = 14f)
            {
                const float width = 8f;
                GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ramp.name = $"Ramp_{angle:0}";
                ramp.transform.SetPositionAndRotation(RampMiddle(x, z, angle, length), Quaternion.Euler(-angle, heading, 0f));
                ramp.transform.localScale = new Vector3(width, RampThickness, length);
            }

            public void Ridge(float x, float z, float angle, float length)
            {
                float rad = angle * Mathf.Deg2Rad;
                Ramp(x, z, 0f, angle, length);
                Ramp(x, z + length * Mathf.Cos(rad) - RampThickness * Mathf.Sin(rad), 180f, angle, length);
            }

            static Vector3 RampMiddle(float x, float z, float angle, float length)
            {
                float rad = angle * Mathf.Deg2Rad;
                return new Vector3(x, length * 0.5f * Mathf.Sin(rad) - RampThickness * 0.5f * Mathf.Cos(rad), z);
            }

            public void Raft(float height, float mass)
            {
                GameObject raft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                raft.name = "Raft";
                raft.transform.position = new Vector3(0f, height - 0.5f, 0f);
                raft.transform.localScale = new Vector3(30f, 1f, 30f);
                var body = raft.AddComponent<Rigidbody>();
                body.mass = mass;
                body.useGravity = false;
                body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            }
        }

        static readonly Dictionary<string, System.Action<Setup>> All = new Dictionary<string, System.Action<Setup>>
        {
            ["wagon-parked"] = s =>
            {
                s.Wagon("Wagon", 0f, 0f, 0f);
                s.duration = 10f;
            },
            ["wagon-drive"] = s =>
            {
                int w = s.Wagon("Wagon", 0f, 0f, 0f);
                s.At(0.2f, w, ScenarioAction.Notch, 6f);
                s.At(6f, w, ScenarioAction.Rudder, 1f);
                s.At(10f, w, ScenarioAction.Rudder, 0f);
                s.duration = 16f;
            },
            ["wagon-ramp"] = s =>
            {
                int w = s.Wagon("Wagon", 0f, 0f, 0f);
                s.Ramp(0f, 60f, 0f, 20f);
                s.At(0.2f, w, ScenarioAction.Notch, 6f);
                s.duration = 16f;
            },
            ["wagon-on-raft"] = s =>
            {
                s.Raft(5f, 1000f);
                s.Wagon("Wagon", 0f, 0f, 0f, 5f);
                s.duration = 8f;
            },
            ["warwagon-drive"] = s =>
            {
                int w = s.Wagon("WarWagon", 0f, 0f, 0f, prefab: "WarWagon");
                s.At(0.2f, w, ScenarioAction.Notch, 6f);
                s.At(6f, w, ScenarioAction.Rudder, 1f);
                s.At(10f, w, ScenarioAction.Rudder, 0f);
                s.duration = 16f;
            },
            ["wagon-brake"] = s =>
            {
                int brake = s.Wagon("Brake", -10f, 0f, 0f);
                int coast = s.Wagon("Coast", 10f, 0f, 0f);
                s.Cruise(brake, 6, 12f);
                s.Cruise(coast, 6, 12f);
                s.At(4f, brake, ScenarioAction.Notch, 0f);
                s.At(4f, coast, ScenarioAction.Notch, 2f);
                s.duration = 14f;
            },
            ["wagon-turns"] = s =>
            {
                int slow = s.Wagon("Slow", -100f, 0f, 0f);
                int half = s.Wagon("Half", 0f, 0f, 0f);
                int full = s.Wagon("Full", 100f, 0f, 0f);
                s.Cruise(slow, 3, 3f);
                s.Cruise(half, 4, 6f);
                s.Cruise(full, 6, 12f);
                foreach (int w in new[] { slow, half, full })
                    s.At(3f, w, ScenarioAction.Rudder, 1f);
                s.duration = 15f;
            },
            ["wagon-wheel-loss"] = s =>
            {
                int front = s.Wagon("FrontLeft", -30f, 0f, 0f);
                int rear = s.Wagon("RearRight", 30f, 0f, 0f);
                s.Cruise(front, 6, 12f);
                s.Cruise(rear, 6, 12f);
                s.At(4f, front, ScenarioAction.Damage, 100000f, "Socket_Wheels", 0);
                s.At(4f, rear, ScenarioAction.Damage, 100000f, "Socket_Wheels", 3);
                s.duration = 10f;
            },
            ["wagon-slopes"] = s =>
            {
                foreach (float angle in new[] { 5f, 10f, 15f })
                {
                    float x = (angle - 10f) * 6f;
                    s.Ramp(x, 0f, 0f, angle, 70f);
                    int w = s.WagonOnRamp($"Slope{angle:0}", x, 0f, 0f, angle, 70f, 35f);
                    s.At(6f, w, ScenarioAction.Notch, 6f);
                }
                s.duration = 12f;
            },
            ["wagon-jump"] = s =>
            {
                int w = s.Wagon("Wagon", 0f, 0f, 0f);
                s.Ridge(0f, 50f, 15f, 20f);
                s.Cruise(w, 6, 12f);
                s.duration = 12f;
            },

            ["skiff-climb"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 40f, 0f, 0f);
                s.At(2f, k, ScenarioAction.Climb, 1f);
                s.At(10f, k, ScenarioAction.Climb, 0f);
                s.At(16f, k, ScenarioAction.Climb, -1f);
                s.At(22f, k, ScenarioAction.Climb, 0f);
                s.duration = 30f;
            },
            ["skiff-sail"] = s =>
            {
                s.Wind(270f, 6f);
                int up = s.Skiff("SailUp", 0f, 40f, -20f, 90f);
                int down = s.Skiff("SailDown", 0f, 40f, 20f, 90f);
                s.At(0f, up, ScenarioAction.Sail, 1f);
                s.At(0f, down, ScenarioAction.Sail, 0f);
                s.At(25f, up, ScenarioAction.Notch, 6f);
                s.At(25f, down, ScenarioAction.Notch, 6f);
                s.At(55f, up, ScenarioAction.Sail, 0f);
                s.duration = 75f;
            },
            ["skiff-cell-loss"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 60f, 0f, 0f);
                s.At(5f, k, ScenarioAction.Damage, 100000f, "Socket_LiftCellStarboard");
                s.duration = 30f;
            },
            ["skiff-showcase"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 40f, 0f, 0f);
                s.At(0.2f, k, ScenarioAction.Notch, 6f);
                s.At(1f, k, ScenarioAction.Speed, 10f);
                s.At(3f, k, ScenarioAction.Rudder, 1f);
                s.At(7f, k, ScenarioAction.Rudder, 0f);
                s.At(10f, k, ScenarioAction.Damage, 100000f, "Socket_LiftCellStarboard");
                s.duration = 20f;
                s.clipYaw = 340f;
                s.clipPitch = 12f;
                s.clipYawFollowsHeading = true;
            },
            ["gunship-climb"] = s =>
            {
                int k = s.Skiff("Gunship", 0f, 40f, 0f, 0f, "Gunship");
                s.At(2f, k, ScenarioAction.Climb, 1f);
                s.At(10f, k, ScenarioAction.Climb, 0f);
                s.At(16f, k, ScenarioAction.Climb, -1f);
                s.At(22f, k, ScenarioAction.Climb, 0f);
                s.duration = 30f;
            },
            ["skiff-turns"] = s =>
            {
                int slow = s.Skiff("Slow", -400f, 40f, 0f, 0f);
                int half = s.Skiff("Half", 0f, 40f, 0f, 0f);
                int full = s.Skiff("Full", 400f, 40f, 0f, 0f);
                s.Cruise(slow, 3, 5.5f);
                s.Cruise(half, 4, 11f);
                s.Cruise(full, 6, 22f);
                foreach (int k in new[] { slow, half, full })
                {
                    s.At(0f, k, ScenarioAction.Sail, 0f);
                    s.At(3f, k, ScenarioAction.Rudder, 1f);
                }
                s.duration = 20f;
            },
            ["skiff-gusts"] = s =>
            {
                s.GustyWind();
                s.Skiff("Hover", 0f, 40f, 300f, 0f);
                int cross = s.Skiff("Cross", 0f, 40f, -300f, 0f);
                s.Cruise(cross, 4, 11f);
                s.duration = 40f;
            },
            ["skiff-engine-loss"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 40f, -400f, 0f);
                s.At(0f, k, ScenarioAction.Sail, 0f);
                s.Cruise(k, 6, 22f);
                s.At(5f, k, ScenarioAction.Damage, 100000f, "Socket_Engine");
                s.duration = 25f;
            },
            ["skiff-ceiling"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 40f, 0f, 0f);
                s.At(2f, k, ScenarioAction.Climb, 1f);
                s.duration = 70f;
            },
            ["air-touchdown"] = s =>
            {
                int k = s.Skiff("Skiff", -50f, 60f, 0f, 0f);
                int g = s.Skiff("Gunship", 50f, 60f, 0f, 0f, "Gunship");
                s.At(2f, k, ScenarioAction.Climb, -1f);
                s.At(2f, g, ScenarioAction.Climb, -1f);
                s.duration = 30f;
            },
            ["skiff-sail-wind"] = s =>
            {
                s.Wind(270f, 6f);
                int cross = s.Skiff("Cross", 0f, 40f, -100f, 0f);
                int head = s.Skiff("Head", 0f, 40f, 300f, 270f);
                foreach (int k in new[] { cross, head })
                {
                    s.At(0f, k, ScenarioAction.Sail, 1f);
                    s.At(20f, k, ScenarioAction.Notch, 6f);
                }
                s.duration = 45f;
            },

            ["wagons-headon"] = s =>
            {
                int a = s.Wagon("WagonA", 0f, -40f, 0f);
                int b = s.Wagon("WagonB", 0f, 40f, 180f);
                s.At(0.2f, a, ScenarioAction.Notch, 6f);
                s.At(0.2f, b, ScenarioAction.Notch, 6f);
                s.At(1f, a, ScenarioAction.Speed, 10f);
                s.At(1f, b, ScenarioAction.Speed, 10f);
                s.duration = 10f;
            },
            ["wagons-tbone"] = s =>
            {
                Glance(s, 90f);
                s.clipYaw = 290f;
                s.clipPitch = 14f;
            },
            ["skiffs-headon"] = s =>
            {
                int a = s.Skiff("SkiffA", 0f, 40f, -60f, 0f);
                int b = s.Skiff("SkiffB", 0f, 40f, 60f, 180f);
                s.At(0.2f, a, ScenarioAction.Notch, 6f);
                s.At(0.2f, b, ScenarioAction.Notch, 6f);
                s.At(1f, a, ScenarioAction.Speed, 12f);
                s.At(1f, b, ScenarioAction.Speed, 12f);
                s.duration = 12f;
            },
            ["skiff-rams-wagon"] = s =>
            {
                s.Wagon("Wagon", 0f, 30f, 90f);
                int k = s.Skiff("Skiff", 0f, 2f, -40f, 0f);
                s.At(0.2f, k, ScenarioAction.Notch, 6f);
                s.At(1f, k, ScenarioAction.Speed, 12f);
                s.duration = 10f;
                s.clipYaw = 290f;
                s.clipPitch = 10f;
            },
            ["skiff-lands-on-wagon"] = s =>
            {
                s.Wagon("Wagon", 0f, 0f, 0f);
                int k = s.Skiff("Skiff", 0f, 15f, 0f, 0f);
                s.At(2f, k, ScenarioAction.Climb, -1f);
                s.duration = 25f;
                s.clipYaw = 270f;
                s.clipPitch = 8f;
            },
            ["wagon-under-skiff"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 7f, 30f, 90f);
                int w = s.Wagon("Wagon", 0f, -20f, 0f);
                s.At(0.2f, w, ScenarioAction.Notch, 6f);
                s.At(1f, w, ScenarioAction.Speed, 10f);
                s.duration = 12f;
            },
            ["gunship-rams-warwagon"] = s =>
            {
                s.Wagon("WarWagon", 0f, 30f, 90f, prefab: "WarWagon");
                int k = s.Skiff("Gunship", 0f, 2f, -40f, 0f, "Gunship");
                s.At(0.2f, k, ScenarioAction.Notch, 6f);
                s.At(1f, k, ScenarioAction.Speed, 12f);
                s.duration = 10f;
            },
            ["wagons-glance-30"] = s => Glance(s, 30f),
            ["wagons-glance-60"] = s => Glance(s, 60f),
            ["gunship-rams-gunship"] = s =>
            {
                s.Skiff("Target", 0f, 20f, 0f, 90f, "Gunship");
                int rammer = s.Skiff("Rammer", 0f, 20f, -50f, 0f, "Gunship");
                s.Cruise(rammer, 6, 12f);
                s.duration = 12f;
            },

            ["player-jump-skiff"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 40f, 0f, 0f);
                s.Player(k, 0f, 0f, -4f, 0f);
                s.At(0f, k, ScenarioAction.Sail, 0f);
                s.At(0.2f, k, ScenarioAction.Notch, 6f);
                s.At(1f, k, ScenarioAction.Speed, 20f);
                s.Do(3f, ScenarioAction.Jump);
                s.At(4.5f, k, ScenarioAction.Rudder, 1f);
                s.Do(5.5f, ScenarioAction.Jump);
                s.At(7f, k, ScenarioAction.Rudder, 0f);
                s.At(8f, k, ScenarioAction.Climb, 1f);
                s.Do(8.3f, ScenarioAction.Jump);
                s.Do(9.5f, ScenarioAction.Jump);
                s.At(11f, k, ScenarioAction.Climb, 0f);
                s.Do(12f, ScenarioAction.Sprint, 1f);
                s.Do(12f, ScenarioAction.Move, 1f);
                s.Do(12.6f, ScenarioAction.Jump);
                s.Do(13.6f, ScenarioAction.Move, 0f);
                s.Do(13.6f, ScenarioAction.Sprint, 0f);
                s.duration = 16f;
            },
            ["player-jump-wagon"] = s =>
            {
                int w = s.Wagon("Wagon", 0f, 0f, 0f);
                s.Ramp(0f, 60f, 0f, 20f);
                s.Player(w, 0f, 0f, -2f, 0f);
                s.At(0.2f, w, ScenarioAction.Notch, 6f);
                for (int i = 2; i <= 13; i++)
                    s.Do(i, ScenarioAction.Jump);
                s.duration = 15f;
            },
            ["player-sprint-deck"] = s =>
            {
                int g = s.Skiff("Gunship", 0f, 40f, 0f, 0f, "Gunship");
                s.Player(g, 1.8f, 0f, -7f, 0f);
                s.At(0.2f, g, ScenarioAction.Notch, 6f);
                s.At(1f, g, ScenarioAction.Speed, 12f);
                s.At(2f, g, ScenarioAction.Rudder, 1f);
                s.Do(4f, ScenarioAction.Sprint, 1f);
                s.Do(4f, ScenarioAction.Move, 1f);
                s.Do(6f, ScenarioAction.Move, 0f);
                s.Do(6f, ScenarioAction.Sprint, 0f);
                s.duration = 9f;
            },
            ["player-stairs-sprint"] = s =>
            {
                int g = s.Skiff("Gunship", 0f, 40f, 0f, 0f, "Gunship");
                s.Player(g, 0f, 0f, 7f, 180f);
                s.Spot(g, "UnderHatch", 0f, -2.35f, 2f, 0f);
                s.At(0.2f, g, ScenarioAction.Notch, 6f);
                s.At(1f, g, ScenarioAction.Speed, 12f);
                s.At(1.5f, g, ScenarioAction.Rudder, 1f);
                s.Do(2f, ScenarioAction.Sprint, 1f);
                s.Do(2f, ScenarioAction.Move, 1f);
                s.Do(4f, ScenarioAction.Move, 0f);
                s.Do(5f, ScenarioAction.Face, 0f);
                s.Do(5f, ScenarioAction.Move, 1f);
                s.Do(7f, ScenarioAction.Move, 0f);
                s.Do(7f, ScenarioAction.Sprint, 0f);
                s.Do(8f, ScenarioAction.Place, socket: "UnderHatch");
                s.Do(9f, ScenarioAction.Jump);
                s.duration = 11f;
            },
            ["player-walk-off-wagon"] = s =>
            {
                int w = s.Wagon("Wagon", 0f, 0f, 0f);
                s.Player(w, 0f, 0f, -2f, 0f);
                s.Context();
                s.Do(2f, ScenarioAction.Face, 90f);
                s.Do(2f, ScenarioAction.Move, 1f);
                s.Do(3.5f, ScenarioAction.Move, 0f);
                s.Do(5f, ScenarioAction.Face, -90f);
                s.Do(5f, ScenarioAction.Sprint, 1f);
                s.Do(5f, ScenarioAction.Move, 1f);
                s.Do(6f, ScenarioAction.Move, 0f);
                s.Do(6f, ScenarioAction.Sprint, 0f);
                s.duration = 8f;
            },
            ["player-walk-off-skiff"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 40f, 0f, 0f);
                s.Player(k, 0f, 0f, -2f, 0f);
                s.Context();
                s.Do(2f, ScenarioAction.Face, 90f);
                s.Do(2f, ScenarioAction.Move, 1f);
                s.Do(3.5f, ScenarioAction.Move, 0f);
                s.Do(5f, ScenarioAction.Face, -90f);
                s.Do(5f, ScenarioAction.Sprint, 1f);
                s.Do(5f, ScenarioAction.Move, 1f);
                s.Do(6f, ScenarioAction.Move, 0f);
                s.Do(6f, ScenarioAction.Sprint, 0f);
                s.duration = 8f;
            },
            ["player-repair-wagon"] = s =>
            {
                int w = s.Wagon("Wagon", 0f, 0f, 0f);
                s.Player(w, 0f, 0f, -2f, 0f);
                s.Context();
                s.At(1f, w, ScenarioAction.Damage, 60f, "Socket_Engine");
                s.At(1f, w, ScenarioAction.Damage, 75f, "Socket_Wheels", 2);
                s.Do(2f, ScenarioAction.Repair, socket: "Socket_Helm");
                s.duration = 18f;
            },
            ["player-repair-skiff"] = s =>
            {
                int k = s.Skiff("Skiff", 0f, 60f, 0f, 0f);
                s.Player(k, 0f, 0f, -2f, 0f);
                s.Context();
                s.At(1f, k, ScenarioAction.Damage, 100000f, "Socket_LiftCellStarboard");
                s.At(1f, k, ScenarioAction.Damage, 50f, "Socket_Sail");
                s.Do(2f, ScenarioAction.Repair, socket: "Socket_Helm");
                s.Do(14f, ScenarioAction.Repair, socket: "Socket_Sail");
                s.duration = 22f;
            },
            ["gunships-broadside"] = s =>
            {
                int shooter = s.Skiff("Shooter", 0f, 20f, 0f, 0f, "Gunship");
                int target = s.Skiff("Target", 40f, 20f, 0f, 0f, "Gunship");
                s.Fit(shooter, "Socket_StarboardAft", "Cannon_ArcBolt");
                s.At(2f, shooter, ScenarioAction.Fire, 0f, "Socket_StarboardFore");
                s.At(2.5f, shooter, ScenarioAction.Fire, 0f, "Socket_StarboardFore");
                s.At(4f, shooter, ScenarioAction.Fire, 0f, "Socket_StarboardAft");
                s.At(6.5f, shooter, ScenarioAction.Fire, -7f, "Socket_StarboardFore");
                s.At(8f, shooter, ScenarioAction.Damage, 1000f, "Socket_StarboardAft");
                s.At(8.5f, shooter, ScenarioAction.Fire, 0f, "Socket_StarboardAft");
                s.At(9f, target, ScenarioAction.Damage, 1000f, "Hull");
                s.duration = 10f;
            },
            ["part-looks"] = s =>
            {
                int wagon = s.Wagon("Wagon", 0f, 0f, 0f);
                int skiff = s.Skiff("Skiff", 30f, 20f, 0f, 0f);
                s.At(1f, wagon, ScenarioAction.Damage, 60f, "Socket_Wheels");
                s.At(2f, wagon, ScenarioAction.Damage, 60f, "Socket_Wheels");
                s.At(3f, wagon, ScenarioAction.Restore, 100f, "Socket_Wheels");
                s.At(1f, skiff, ScenarioAction.Damage, 100f, "Socket_LiftCellPort");
                s.At(1f, skiff, ScenarioAction.Damage, 100f, "Socket_Engine");
                s.At(1f, skiff, ScenarioAction.Damage, 100f, "Socket_Helm");
                s.At(2f, skiff, ScenarioAction.Restore, 100f, "Socket_LiftCellPort");
                s.At(2f, skiff, ScenarioAction.Restore, 100f, "Socket_Engine");
                s.At(2f, skiff, ScenarioAction.Restore, 30f, "Socket_Helm");
                s.duration = 4f;
            },
            ["player-stations"] = s =>
            {
                int g = s.Skiff("Gunship", 0f, 40f, 0f, 0f, "Gunship");
                s.Player(g, 0f, 0f, -2f, 0f);
                s.Context();
                s.At(0f, g, ScenarioAction.Sail, 0f);
                s.Do(0.5f, ScenarioAction.Place, socket: "Socket_Helm");
                s.Do(1f, ScenarioAction.Press, 0.1f, "E");
                for (int i = 0; i < 5; i++)
                    s.Do(2f + 0.4f * i, ScenarioAction.Press, 0.1f, "W");
                s.At(4f, g, ScenarioAction.Speed, 22f);
                s.Do(6f, ScenarioAction.Press, 14.1f, "D");
                s.At(11.5f, g, ScenarioAction.Damage, 70f, "Socket_Helm");
                s.Do(16f, ScenarioAction.Press, 4.1f, "Space");
                s.Do(20f, ScenarioAction.Press, 0.1f, "E");
                s.Do(20.5f, ScenarioAction.Press, 1f, "W");
                s.Do(22f, ScenarioAction.Place, socket: "Socket_Sail");
                s.Do(22.5f, ScenarioAction.Press, 0.1f, "E");
                s.Do(23f, ScenarioAction.Press, 1f, "W");
                s.Do(24.5f, ScenarioAction.Press, 2f, "W");
                s.Do(27f, ScenarioAction.Press, 1f, "S");
                s.Do(28.5f, ScenarioAction.Press, 0.1f, "E");
                s.Do(29f, ScenarioAction.Place, socket: "Socket_StarboardFore");
                s.Do(29.5f, ScenarioAction.Press, 0.1f, "E");
                s.Do(30f, ScenarioAction.Look, 25f, "Right");
                s.Do(30f, ScenarioAction.Look, 15f, "Up");
                s.Do(30.5f, ScenarioAction.Press, 0.1f, "LeftButton");
                s.Do(31f, ScenarioAction.Look, -50f, "Right");
                s.Do(31f, ScenarioAction.Look, -30f, "Up");
                s.Do(35f, ScenarioAction.Press, 0.1f, "LeftButton");
                s.Do(36f, ScenarioAction.Press, 0.1f, "E");
                s.duration = 38f;
            },
            ["player-board"] = s =>
            {
                int home = s.Wagon("Home", 0f, 0f, 0f);
                int next = s.Wagon("Next", 5.2f, 3.75f, 0f);
                s.Player(home, 0f, 0f, -2f, 0f);
                s.Context();
                s.Do(2f, ScenarioAction.Board, next);
                s.Do(3.5f, ScenarioAction.Board, home);
                s.Do(5f, ScenarioAction.Face, 90f);
                s.Do(5f, ScenarioAction.Move, 1f);
                s.Do(6.2f, ScenarioAction.Move, 0f);
                s.duration = 9f;
            },
            ["cannon-arcs"] = s =>
            {
                int arc = s.Skiff("Arc", 0f, 10f, 0f, 0f, "Gunship");
                int free = s.Skiff("Free", 0f, 10f, 60f, 0f);
                foreach ((int vehicle, string gun) in new[] { (arc, "Socket_PortFore"), (free, "Socket_Port") })
                {
                    s.At(2f, vehicle, ScenarioAction.Fire, 0f, gun);
                    s.At(6f, vehicle, ScenarioAction.Aim, 25f, gun);
                    s.At(6.5f, vehicle, ScenarioAction.Fire, 15f, gun);
                    s.At(10.5f, vehicle, ScenarioAction.Aim, -80f, gun);
                    s.At(11f, vehicle, ScenarioAction.Fire, -30f, gun);
                }
                s.duration = 14f;
            },
            ["warwagon-broadside"] = s =>
            {
                int moving = s.Wagon("Moving", 0f, -120f, 0f, prefab: "WarWagon");
                int parked = s.Wagon("Parked", 0f, 60f, 0f, prefab: "WarWagon");
                s.Cruise(moving, 6, 12f);
                s.At(5f, moving, ScenarioAction.Fire, 5f, "Socket_StarboardFore");
                s.At(5f, parked, ScenarioAction.Fire, 5f, "Socket_StarboardFore");
                s.duration = 10f;
            },
            ["wagon-damaged"] = s =>
            {
                int sound = s.Wagon("Sound", -200f, 0f, 0f);
                int helm = s.Wagon("HurtHelm", 0f, 0f, 0f);
                int engine = s.Wagon("HurtEngine", 200f, 0f, 0f);
                s.At(0.5f, helm, ScenarioAction.Damage, 70f, "Socket_Helm");
                s.At(0.5f, engine, ScenarioAction.Damage, 50f, "Socket_Engine");
                foreach (int w in new[] { sound, helm, engine })
                    s.At(1f, w, ScenarioAction.Notch, 6f);
                s.At(8f, sound, ScenarioAction.Rudder, 1f);
                s.At(8f, helm, ScenarioAction.Rudder, 1f);
                s.duration = 16f;
            },
            ["skiff-damaged"] = s =>
            {
                int engine = s.Skiff("HurtEngine", -800f, 40f, 0f, 0f);
                int sound = s.Skiff("Sound", -400f, 40f, 0f, 0f);
                int helm = s.Skiff("HurtHelm", 0f, 40f, 0f, 0f);
                foreach (int k in new[] { engine, sound, helm })
                {
                    s.At(0f, k, ScenarioAction.Sail, 0f);
                    s.Cruise(k, 6, 22f);
                }
                s.At(0.5f, helm, ScenarioAction.Damage, 70f, "Socket_Helm");
                s.At(0.5f, engine, ScenarioAction.Damage, 50f, "Socket_Engine");
                s.At(3f, sound, ScenarioAction.Rudder, 1f);
                s.At(3f, helm, ScenarioAction.Rudder, 1f);
                s.duration = 25f;
            },
            ["skiff-torn-sail"] = s =>
            {
                s.Wind(270f, 6f);
                s.Skiff("Sound", 0f, 40f, -20f, 90f);
                int torn = s.Skiff("Torn", 0f, 40f, 20f, 90f);
                s.At(0f, torn, ScenarioAction.Damage, 50f, "Socket_Sail");
                s.duration = 20f;
            },
        };

        static void Glance(Setup s, float angle)
        {
            s.Wagon("WagonA", 0f, 0f, 90f);
            float heading = 90f - angle;
            float rad = heading * Mathf.Deg2Rad;
            int b = s.Wagon("WagonB", -40f * Mathf.Sin(rad), -40f * Mathf.Cos(rad), heading);
            s.Cruise(b, 6, 12f);
            s.duration = 10f;
        }

        public static void Run()
        {
            string name = Arg("-scenario");
            string output = Arg("-scenarioOut") ?? $"Logs/Scenarios/{name}";
            if (name == null || !All.ContainsKey(name))
            {
                Debug.LogError($"[Scenario] unknown scenario '{name}'. Known: {string.Join(", ", All.Keys)}");
                EditorApplication.Exit(2);
                return;
            }
            Build(name, output, Arg("-clipOut"), Arg("-clipView"));
            EditorApplication.EnterPlaymode();
        }

        const string GroundMenu = "Boat Game/Scenarios/Ground/";
        const string AirMenu = "Boat Game/Scenarios/Air/";
        const string CollisionsMenu = "Boat Game/Scenarios/Collisions/";
        const string PlayerMenu = "Boat Game/Scenarios/Player/";
        const string CombatMenu = "Boat Game/Scenarios/Combat/";

        [MenuItem(GroundMenu + "Wagon Parked")] static void WagonParked() => Play("wagon-parked");
        [MenuItem(GroundMenu + "Wagon Drive")] static void WagonDrive() => Play("wagon-drive");
        [MenuItem(GroundMenu + "Wagon Ramp")] static void WagonRamp() => Play("wagon-ramp");
        [MenuItem(GroundMenu + "Wagon On Raft")] static void WagonOnRaft() => Play("wagon-on-raft");
        [MenuItem(GroundMenu + "War Wagon Drive")] static void WarWagonDrive() => Play("warwagon-drive");
        [MenuItem(GroundMenu + "Wagon Brake")] static void WagonBrake() => Play("wagon-brake");
        [MenuItem(GroundMenu + "Wagon Turns")] static void WagonTurns() => Play("wagon-turns");
        [MenuItem(GroundMenu + "Wagon Wheel Loss")] static void WagonWheelLoss() => Play("wagon-wheel-loss");
        [MenuItem(GroundMenu + "Wagon Slopes")] static void WagonSlopes() => Play("wagon-slopes");
        [MenuItem(GroundMenu + "Wagon Jump")] static void WagonJump() => Play("wagon-jump");
        [MenuItem(GroundMenu + "Wagon Damaged")] static void WagonDamaged() => Play("wagon-damaged");

        [MenuItem(AirMenu + "Skiff Climb")] static void SkiffClimb() => Play("skiff-climb");
        [MenuItem(AirMenu + "Skiff Sail")] static void SkiffSail() => Play("skiff-sail");
        [MenuItem(AirMenu + "Skiff Cell Loss")] static void SkiffCellLoss() => Play("skiff-cell-loss");
        [MenuItem(AirMenu + "Skiff Showcase")] static void SkiffShowcase() => Play("skiff-showcase");
        [MenuItem(AirMenu + "Gunship Climb")] static void GunshipClimb() => Play("gunship-climb");
        [MenuItem(AirMenu + "Skiff Turns")] static void SkiffTurns() => Play("skiff-turns");
        [MenuItem(AirMenu + "Skiff Gusts")] static void SkiffGusts() => Play("skiff-gusts");
        [MenuItem(AirMenu + "Skiff Engine Loss")] static void SkiffEngineLoss() => Play("skiff-engine-loss");
        [MenuItem(AirMenu + "Skiff Ceiling")] static void SkiffCeiling() => Play("skiff-ceiling");
        [MenuItem(AirMenu + "Air Touchdown")] static void AirTouchdown() => Play("air-touchdown");
        [MenuItem(AirMenu + "Skiff Sail Wind")] static void SkiffSailWind() => Play("skiff-sail-wind");
        [MenuItem(AirMenu + "Skiff Damaged")] static void SkiffDamaged() => Play("skiff-damaged");
        [MenuItem(AirMenu + "Skiff Torn Sail")] static void SkiffTornSail() => Play("skiff-torn-sail");

        [MenuItem(CollisionsMenu + "Wagons Head-On")] static void WagonsHeadOn() => Play("wagons-headon");
        [MenuItem(CollisionsMenu + "Wagons T-Bone")] static void WagonsTBone() => Play("wagons-tbone");
        [MenuItem(CollisionsMenu + "Skiffs Head-On")] static void SkiffsHeadOn() => Play("skiffs-headon");
        [MenuItem(CollisionsMenu + "Skiff Rams Wagon")] static void SkiffRamsWagon() => Play("skiff-rams-wagon");
        [MenuItem(CollisionsMenu + "Skiff Lands On Wagon")] static void SkiffLandsOnWagon() => Play("skiff-lands-on-wagon");
        [MenuItem(CollisionsMenu + "Wagon Under Skiff")] static void WagonUnderSkiff() => Play("wagon-under-skiff");
        [MenuItem(CollisionsMenu + "Gunship Rams War Wagon")] static void GunshipRamsWarWagon() => Play("gunship-rams-warwagon");
        [MenuItem(CollisionsMenu + "Wagons Glance 30")] static void WagonsGlance30() => Play("wagons-glance-30");
        [MenuItem(CollisionsMenu + "Wagons Glance 60")] static void WagonsGlance60() => Play("wagons-glance-60");
        [MenuItem(CollisionsMenu + "Gunship Rams Gunship")] static void GunshipRamsGunship() => Play("gunship-rams-gunship");

        [MenuItem(PlayerMenu + "Jump On Skiff")] static void PlayerJumpSkiff() => Play("player-jump-skiff");
        [MenuItem(PlayerMenu + "Jump On Wagon")] static void PlayerJumpWagon() => Play("player-jump-wagon");
        [MenuItem(PlayerMenu + "Sprint Across Deck")] static void PlayerSprintDeck() => Play("player-sprint-deck");
        [MenuItem(PlayerMenu + "Stairs At A Sprint")] static void PlayerStairsSprint() => Play("player-stairs-sprint");
        [MenuItem(PlayerMenu + "Walk Off Wagon")] static void PlayerWalkOffWagon() => Play("player-walk-off-wagon");
        [MenuItem(PlayerMenu + "Walk Off Skiff")] static void PlayerWalkOffSkiff() => Play("player-walk-off-skiff");
        [MenuItem(PlayerMenu + "Repair Wagon")] static void PlayerRepairWagon() => Play("player-repair-wagon");
        [MenuItem(PlayerMenu + "Repair Skiff")] static void PlayerRepairSkiff() => Play("player-repair-skiff");
        [MenuItem(PlayerMenu + "Stations")] static void PlayerStations() => Play("player-stations");
        [MenuItem(PlayerMenu + "Board And Cross")] static void PlayerBoard() => Play("player-board");

        [MenuItem(CombatMenu + "Gunships Broadside")] static void GunshipsBroadside() => Play("gunships-broadside");
        [MenuItem(CombatMenu + "Part Looks")] static void PartLooks() => Play("part-looks");
        [MenuItem(CombatMenu + "Cannon Arcs")] static void CannonArcs() => Play("cannon-arcs");
        [MenuItem(CombatMenu + "War Wagon Broadside")] static void WarWagonBroadside() => Play("warwagon-broadside");

        static void Play(string name)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Build(name, $"Logs/Scenarios/{name}", null, null);
            EditorApplication.EnterPlaymode();
        }

        static void Build(string name, string output, string clip, string view)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(200f, 1f, 200f);

            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(70f, 45f, -70f), Quaternion.LookRotation(new Vector3(-70f, -40f, 70f)));

            var setup = new Setup();
            All[name](setup);

            var runner = new GameObject("ScenarioRunner").AddComponent<ScenarioRunner>();
            runner.vehicles = setup.vehicles.ToArray();
            runner.commands = setup.commands.ToArray();
            runner.duration = setup.duration;
            runner.outputPath = output;
            runner.player = setup.player;
            runner.context = setup.context;
            if (setup.player != null && clip == null)
                camera.gameObject.AddComponent<PlayerCamera>().player = setup.player;

            if (clip != null)
            {
                light.shadows = LightShadows.Soft;
                var capture = camera.gameObject.AddComponent<ClipCapture>();
                capture.view = camera;
                capture.ground = ground.GetComponent<Renderer>();
                capture.targets = setup.vehicles.ConvertAll(vehicle => vehicle.transform).ToArray();
                capture.framesPath = clip;
                capture.yaw = setup.clipYaw;
                capture.pitch = setup.clipPitch;
                capture.yawFollowsHeading = setup.clipYawFollowsHeading;
                if (view == "deck")
                {
                    capture.rideOn = setup.vehicles[0].transform;
                    capture.standPoint = HelmStand(setup.vehicles[0]);
                }
            }

            System.IO.Directory.CreateDirectory(Root + "Tests");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static InputActionReference ActionReference(string map, string action)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
                if (asset is InputActionReference reference && reference.action != null
                    && reference.action.actionMap.name == map && reference.action.name == action)
                    return reference;
            Debug.LogError($"[Scenario] no input action {map}/{action}");
            return null;
        }

        static Vector3 HelmStand(Vehicle vehicle)
        {
            foreach (VehicleSocket socket in vehicle.GetComponentsInChildren<VehicleSocket>())
            {
                GameObject part = socket.startingPart != null ? socket.startingPart.prefab : null;
                HelmInput helm = part != null ? part.GetComponent<HelmInput>() : null;
                if (helm == null)
                    continue;
                Vector3 inPart = Vector3.Scale(part.transform.localScale, part.transform.InverseTransformPoint(helm.Stand.position));
                return vehicle.transform.InverseTransformPoint(socket.transform.TransformPoint(inPart));
            }
            return Vector3.zero;
        }

        static string Arg(string key)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, key);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
