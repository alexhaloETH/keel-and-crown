using KeelAndCrown.Parts;
using KeelAndCrown.Player;
using KeelAndCrown.Ship;
using KeelAndCrown.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KeelAndCrown.EditorTools
{
    static class BuildWagon
    {
        const string Root = "Assets/_Project/";
        const string WagonPath = "Prefabs/Wagon.prefab";
        const string ScenePath = "Scenes/Drive.unity";
        const float WheelHubHeight = -3f;

        static readonly (string name, Vector3 at)[] WheelMounts =
        {
            ("Mount_FrontLeft", new Vector3(-2.6f, WheelHubHeight, 3.5f)),
            ("Mount_FrontRight", new Vector3(2.6f, WheelHubHeight, 3.5f)),
            ("Mount_RearLeft", new Vector3(-2.6f, WheelHubHeight, -4f)),
            ("Mount_RearRight", new Vector3(2.6f, WheelHubHeight, -4f)),
        };

        [MenuItem("Boat Game/Build Wagon")]
        static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + WagonPath) != null)
            {
                Debug.LogWarning("Wagon.prefab already exists. Delete it first to rebuild.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SocketType engineType = Create<SocketType>("Data/Sockets/Engine.asset", _ => { });
            SocketType wheelsType = Create<SocketType>("Data/Sockets/Wheels.asset", _ => { });
            SocketType helmType = Load<SocketType>("Data/Sockets/Helm.asset");
            SocketType broadsideType = Load<SocketType>("Data/Sockets/Broadside.asset");
            PartDefinition helmPart = Load<PartDefinition>("Data/Parts/Helm_Standard.asset");
            PartDefinition cannonPart = Load<PartDefinition>("Data/Parts/Cannon_Iron.asset");
            GroundHandling handling = Create<GroundHandling>("Data/Ships/Wagon_Handling.asset", _ => { });

            float radius = 1f;
            GameObject wheelPrefab = SavePrefab("Prefabs/Parts/Wheel_Wagon.prefab", "Wheel_Wagon", (root, scene) =>
            {
                Transform spinner = Group("Spinner", root.transform);
                GameObject model = Model("Art/Ships/Fittings/Wheel_Wagon.fbx", spinner, scene);
                Bounds bounds = BoundsOf(model);
                model.transform.localPosition = new Vector3(0f, -bounds.center.y, -bounds.center.z);
                radius = Mathf.Max(0.1f, bounds.extents.y);
                var health = root.AddComponent<PartHealth>();
                var wheel = root.AddComponent<Wheel>();
                wheel.radius = radius;
                wheel.spinner = spinner;
                wheel.health = health;
            });

            GameObject enginePrefab = SavePrefab("Prefabs/Parts/Engine_Wagon.prefab", "Engine_Wagon", (root, scene) =>
            {
                Model("Art/Ships/Engines/Engine_Nacelle.fbx", root.transform, scene);
                var health = root.AddComponent<PartHealth>();
                root.AddComponent<EngineContributor>().health = health;
            });

            PartDefinition wheelPart = Create<PartDefinition>("Data/Parts/Wheel_Wagon.asset", p =>
            {
                p.displayName = "Wagon Wheel";
                p.prefab = wheelPrefab;
                p.fits = new[] { wheelsType };
                p.Id = 6;
            });
            PartDefinition enginePart = Create<PartDefinition>("Data/Parts/Engine_Wagon.asset", p =>
            {
                p.displayName = "Wagon Engine";
                p.prefab = enginePrefab;
                p.fits = new[] { engineType };
                p.Id = 7;
            });

            SavePrefab(WagonPath, "Wagon", (root, scene) =>
            {
                var motor = root.AddComponent<GroundMotor>();
                motor.rideHeight = -WheelHubHeight + radius;
                motor.footprint = new Vector2(2.6f, 3.75f);
                var ship = root.AddComponent<GroundShip>();
                ship.handling = handling;
                var deck = root.AddComponent<DeckArea>();
                root.AddComponent<GroundReadout>().ship = ship;

                GameObject chassis = Model("Art/Ships/Hulls/Chassis_Wagon.fbx", Group("Model", root.transform), scene);
                Bounds hull = BoundsOf(chassis);
                const float inset = 0.3f;
                deck.deckHeight = 0f;
                deck.outline = new[]
                {
                    new Vector2(hull.min.x + inset, hull.min.z + inset),
                    new Vector2(hull.max.x - inset, hull.min.z + inset),
                    new Vector2(hull.max.x - inset, hull.max.z - inset),
                    new Vector2(hull.min.x + inset, hull.max.z - inset),
                };

                Transform sockets = Group("Sockets", root.transform);
                Socket<ShipSocket>("Socket_Helm", sockets, new Vector3(0f, 0f, hull.max.z - 1.5f), 0f, helmType, helmPart);
                Socket<ShipSocket>("Socket_Engine", sockets, new Vector3(0f, -1.5f, hull.min.z), 0f, engineType, enginePart);
                Socket<ShipSocket>("Socket_Port", sockets, new Vector3(hull.min.x + 0.6f, 0f, 0f), -90f, broadsideType, cannonPart);
                Socket<ShipSocket>("Socket_Starboard", sockets, new Vector3(hull.max.x - 0.6f, 0f, 0f), 90f, broadsideType, cannonPart);

                var wheels = Socket<MultiSocket>("Socket_Wheels", sockets, Vector3.zero, 0f, wheelsType, wheelPart);
                wheels.mounts = new Transform[WheelMounts.Length];
                for (int i = 0; i < WheelMounts.Length; i++)
                {
                    Transform mount = Group(WheelMounts[i].name, wheels.transform);
                    mount.SetLocalPositionAndRotation(WheelMounts[i].at, Quaternion.Euler(0f, WheelMounts[i].at.x < 0f ? 180f : 0f, 0f));
                    wheels.mounts[i] = mount;
                }

                ship.WireHull();
            });

            AssetDatabase.SaveAssets();
            BuildScene();
        }

        static void BuildScene()
        {
            if (!AssetDatabase.CopyAsset(Root + "Scenes/Flight.unity", Root + ScenePath))
            {
                Debug.LogError("Couldn't copy Flight.unity to Drive.unity.");
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(Root + ScenePath, OpenSceneMode.Single);
            GameObject wagonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + WagonPath);

            AirShip skiff = Object.FindAnyObjectByType<AirShip>();
            Vector3 at = skiff != null ? skiff.transform.position : Vector3.zero;
            Quaternion facing = Quaternion.Euler(0f, skiff != null ? skiff.transform.eulerAngles.y : 0f, 0f);
            if (skiff != null)
                Object.DestroyImmediate(skiff.gameObject);

            GameObject ground = GameObject.Find("Ground");
            float groundY = ground != null && ground.TryGetComponent(out Renderer groundRenderer) ? groundRenderer.bounds.max.y : 0f;
            at.y = groundY + wagonPrefab.GetComponent<GroundMotor>().rideHeight;

            var wagon = (GameObject)PrefabUtility.InstantiatePrefab(wagonPrefab, scene);
            wagon.transform.SetPositionAndRotation(at, facing);

            DeckPlayer player = Object.FindAnyObjectByType<DeckPlayer>();
            if (player != null)
            {
                player.ship = wagon.transform;
                player.deck = wagon.GetComponent<DeckArea>();
                EditorUtility.SetDirty(player);
            }

            Vector3 forward = facing * Vector3.forward;
            Ramp("Ramp_Gentle", at + forward * 40f, facing, 12f, groundY);
            Ramp("Ramp_Steep", at + forward * 100f, facing, 20f, groundY);

            EditorSceneManager.SaveScene(scene);
            Debug.Log("Built the Wagon, its wheel and engine parts, and the Drive scene. Delete BuildWagon.cs now.");
        }

        static void Ramp(string name, Vector3 at, Quaternion facing, float angle, float groundY)
        {
            const float length = 14f, width = 8f, thickness = 1f;
            float rad = angle * Mathf.Deg2Rad;
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            at.y = groundY + length * 0.5f * Mathf.Sin(rad) - thickness * 0.5f * Mathf.Cos(rad);
            ramp.transform.SetPositionAndRotation(at, facing * Quaternion.Euler(-angle, 0f, 0f));
            ramp.transform.localScale = new Vector3(width, thickness, length);
        }

        static T Socket<T>(string name, Transform parent, Vector3 position, float yaw, SocketType type, PartDefinition part) where T : ShipSocket
        {
            Transform t = Group(name, parent);
            t.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var socket = t.gameObject.AddComponent<T>();
            socket.type = type;
            socket.startingPart = part;
            return socket;
        }

        static GameObject SavePrefab(string path, string name, System.Action<GameObject, Scene> build)
        {
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(name);
                SceneManager.MoveGameObjectToScene(root, preview);
                build(root, preview);
                return PrefabUtility.SaveAsPrefabAsset(root, Root + path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        static GameObject Model(string fbx, Transform parent, Scene scene)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + fbx), scene);
            model.transform.SetParent(parent, false);
            return model;
        }

        static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Bounds BoundsOf(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers)
                bounds.Encapsulate(r.bounds);
            return bounds;
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Root + path);

        static T Create<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, Root + path);
            return asset;
        }
    }
}
