using KeelAndCrown.Parts;
using KeelAndCrown.Ship;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KeelAndCrown.EditorTools
{
    static class RigSkiff
    {
        const string Root = "Assets/_Project/";

        [MenuItem("Boat Game/Rig Skiff Physics")]
        static void Rig()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Parts/Engine_Propeller.prefab") != null)
            {
                Debug.LogWarning("Engine_Propeller.prefab already exists. The Skiff looks rigged already.");
                return;
            }

            var engineType = ScriptableObject.CreateInstance<SocketType>();
            AssetDatabase.CreateAsset(engineType, Root + "Data/Sockets/AirEngine.asset");

            GameObject enginePrefab = SavePrefab("Prefabs/Parts/Engine_Propeller.prefab", "Engine_Propeller", (root, scene) =>
            {
                Transform spinner = Group("Propeller", root.transform);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Art/Ships/Engines/Propeller_Standard.fbx"), scene);
                model.transform.SetParent(spinner, false);
                Bounds bounds = BoundsOf(model);
                model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.center.y, 0f);
                var health = root.AddComponent<PartHealth>();
                var engine = root.AddComponent<AirEngine>();
                engine.propeller = spinner;
                engine.health = health;
            });

            var enginePart = ScriptableObject.CreateInstance<PartDefinition>();
            enginePart.displayName = "Propeller Engine";
            enginePart.prefab = enginePrefab;
            enginePart.fits = new[] { engineType };
            enginePart.Id = 8;
            enginePart.mass = 75f;
            AssetDatabase.CreateAsset(enginePart, Root + "Data/Parts/Engine_Propeller.asset");

            EditPrefab("Prefabs/Parts/LiftCell_Standard.prefab", root =>
            {
                if (!root.TryGetComponent(out PartHealth health))
                    health = root.AddComponent<PartHealth>();
                if (!root.TryGetComponent(out LiftCell cell))
                    cell = root.AddComponent<LiftCell>();
                cell.lift = 750f;
                cell.health = health;
            });
            SetMass("Data/Parts/AirCell_Standard.asset", 25f);

            EditPrefab("Prefabs/Parts/Sail_Standard.prefab", root => root.GetComponent<SailContributor>().thrust = 150f);

            EditPrefab("Prefabs/Skiff.prefab", root =>
            {
                if (!root.TryGetComponent(out Rigidbody body))
                    body = root.AddComponent<Rigidbody>();
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                body.linearDamping = 0f;
                body.angularDamping = 1f;

                Bounds hull = BoundsOf(root.transform.Find("Model").gameObject);
                if (!root.TryGetComponent(out BoxCollider box))
                    box = root.AddComponent<BoxCollider>();
                box.center = hull.center;
                box.size = hull.size;

                root.GetComponent<AirMotor>().keelDepth = -hull.min.y;

                Transform sockets = root.transform.Find("Sockets");
                Transform slot = Group("Socket_Engine", sockets);
                slot.SetLocalPositionAndRotation(new Vector3(0f, -1f, hull.min.z - 0.3f), Quaternion.identity);
                var socket = slot.gameObject.AddComponent<ShipSocket>();
                socket.type = engineType;
                socket.startingPart = enginePart;

                var ship = root.GetComponent<AirShip>();
                ship.hullMass = 900f;
                ship.centerOfMass = new Vector3(0f, hull.min.y * 0.5f, hull.center.z);
                ship.WireHull();
            });

            AssetDatabase.SaveAssets();
            Debug.Log("Skiff rigged: Rigidbody, hull box, 900 kg hull, two 750 kg lift cells, a propeller engine. Delete RigSkiff.cs now.");
        }

        static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(Root + path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, Root + path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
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

        static void SetMass(string path, float mass)
        {
            var part = Load<PartDefinition>(path);
            if (part == null)
                return;
            part.mass = mass;
            EditorUtility.SetDirty(part);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Root + path);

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
                return new Bounds(go.transform.position, Vector3.one);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers)
                bounds.Encapsulate(r.bounds);
            return bounds;
        }
    }
}
