using KeelAndCrown.Parts;
using KeelAndCrown.Ship;
using UnityEditor;
using UnityEngine;

namespace KeelAndCrown.EditorTools
{
    static class RigWagon
    {
        const string Root = "Assets/_Project/";

        [MenuItem("Boat Game/Rig Wagon Physics")]
        static void Rig()
        {
            string path = Root + "Prefabs/Wagon.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!root.TryGetComponent(out Rigidbody body))
                    body = root.AddComponent<Rigidbody>();
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                body.linearDamping = 0.05f;
                body.angularDamping = 0.5f;

                Bounds hull = BoundsOf(root.transform.Find("Model").gameObject);
                if (!root.TryGetComponent(out BoxCollider box))
                    box = root.AddComponent<BoxCollider>();
                box.center = hull.center;
                box.size = hull.size;

                var ship = root.GetComponent<GroundShip>();
                ship.hullMass = 2000f;
                ship.centerOfMass = new Vector3(0f, hull.min.y, hull.center.z);
                ship.WireHull();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            SetMass("Data/Parts/Wheel_Wagon.asset", 80f);
            SetMass("Data/Parts/Engine_Wagon.asset", 250f);
            AssetDatabase.SaveAssets();
            Debug.Log("Wagon rigged: Rigidbody, hull box, 2000 kg hull, part masses. Delete RigWagon.cs now.");
        }

        static void SetMass(string path, float mass)
        {
            var part = AssetDatabase.LoadAssetAtPath<PartDefinition>(Root + path);
            if (part == null)
                return;
            part.mass = mass;
            EditorUtility.SetDirty(part);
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
