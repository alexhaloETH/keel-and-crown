using Unity.Mathematics;
using UnityEngine;

namespace KeelAndCrown.World
{
    [DisallowMultipleComponent]
    public class WindField : MonoBehaviour
    {
        public static WindField Active { get; private set; }

        [Header("Prevailing wind")]
        [Tooltip("Compass heading the wind blows from, degrees.")]
        public float fromHeading = 270f;
        [Tooltip("Mean wind speed, m/s.")]
        public float speed = 6f;

        [Header("Flow field")]
        [Tooltip("Picks which pattern of swirls, gusts and drafts you get. Same seed, same wind.")]
        public int seed;
        [Tooltip("Size of one swirl in the field, m.")]
        public float cellSize = 500f;
        [Tooltip("How far you climb before the flow pattern changes, m.")]
        public float layerHeight = 200f;
        [Tooltip("How far the local flow turns away from the prevailing direction, ± degrees.")]
        public float angleVariance = 50f;
        [Tooltip("How much the local strength varies, ± share of the mean.")]
        [Range(0f, 1f)] public float speedVariance = 0.4f;
        [Tooltip("How fast the field reshapes itself, noise units per second.")]
        public float evolveRate = 0.01f;

        [Header("Gusts")]
        [Tooltip("Gusts and lulls along the flow, ± m/s.")]
        public float gustStrength = 3f;
        [Tooltip("Size of one gust front, m.")]
        public float gustCellSize = 80f;
        [Tooltip("How fast gusts come and go, noise units per second.")]
        public float gustRate = 0.12f;

        [Header("Tilt")]
        [Tooltip("How far the flow tilts up or down, ± degrees. Rising air lifts the vehicle, sinking air drops it.")]
        public float tiltVariance = 15f;
        [Tooltip("How many times smaller tilt features are than the swirls.")]
        public float tiltDetail = 3f;
        [Tooltip("How many times faster tilt changes than the swirls.")]
        public float tiltPace = 4f;

        [Header("Debug")]
        public bool drawField = true;
        public int gizmoGrid = 15;
        public float gizmoSpacing = 40f;
        [Tooltip("Height of the lowest layer of arrows, m.")]
        public float gizmoHeight = 1f;
        [Tooltip("How many stacked layers of arrows to draw. 1 draws a single plane.")]
        public int gizmoLayers = 4;
        [Tooltip("Vertical gap between layers, m.")]
        public float gizmoLayerSpacing = 60f;

        enum Channel { Heading, Strength, Gust, Tilt }

        const float ChannelSpacing = 101.3f;
        const float SeedRange = 256f;
        static readonly float3 SeedSpread = new float3(37.719f, 61.137f, 83.321f);

        void OnEnable() => Active = this;

        void OnDisable()
        {
            if (Active == this)
                Active = null;
        }

        public Vector3 Sample(Vector3 position) => Sample(position, Time.time);

        public Vector3 Sample(Vector3 position, float time)
        {
            float toward = fromHeading + 180f;
            Vector3 carried = Direction(toward) * (speed * time);
            float px = position.x - carried.x;
            float pz = position.z - carried.z;

            float x = px / cellSize;
            float y = position.y / layerHeight;
            float z = pz / cellSize;
            float evolve = time * evolveRate;
            float angle = toward + Noise(Channel.Heading, x, y, z + evolve) * angleVariance;
            float strength = speed * (1f + Noise(Channel.Strength, x, y, z - evolve) * speedVariance);

            float gust = gustStrength * Noise(Channel.Gust, px / gustCellSize, position.y / gustCellSize, pz / gustCellSize + time * gustRate);

            float tilt = Noise(Channel.Tilt, x * tiltDetail, y * tiltDetail, z * tiltDetail + evolve * tiltPace) * tiltVariance;
            return Quaternion.Euler(-tilt, angle, 0f) * Vector3.forward * Mathf.Max(0f, strength + gust);
        }

        float Noise(Channel channel, float x, float y, float z)
        {
            var shift = new float3(
                (int)channel * ChannelSpacing + Mathf.Repeat(seed * SeedSpread.x, SeedRange),
                Mathf.Repeat(seed * SeedSpread.y, SeedRange),
                Mathf.Repeat(seed * SeedSpread.z, SeedRange));
            return noise.cnoise(new float3(x, y, z) + shift);
        }

        static Vector3 Direction(float heading) => Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        
        void OnDrawGizmos()
        {
            if (!drawField || gizmoGrid <= 0 || gizmoSpacing <= 0f)
                return;
            Camera cam = Camera.current;
            if (cam == null)
                return;

            int half = gizmoGrid / 2;
            float reach = half * gizmoSpacing;
            Vector3 eye = cam.transform.position;
            Vector3 dir = cam.transform.forward;
            Vector3 look = new Vector3(dir.x, 0f, dir.z);
            float lookLength = look.magnitude;
            float ahead = reach;
            if (dir.y < -0.01f)
                ahead = Mathf.Min(reach, (eye.y - gizmoHeight) / -dir.y * lookLength);
            Vector3 center = eye + (lookLength > 1e-4f ? look / lookLength * ahead : Vector3.zero);
            center.x = Mathf.Round(center.x / gizmoSpacing) * gizmoSpacing;
            center.y = gizmoHeight;
            center.z = Mathf.Round(center.z / gizmoSpacing) * gizmoSpacing;

            float time = Application.isPlaying ? Time.time : 0f;
            float scale = gizmoSpacing * 0.8f / Mathf.Max(0.1f, speed * 1.5f);
            int layers = Mathf.Max(1, gizmoLayers);
            for (int layer = 0; layer < layers; layer++)
            {
                float height = gizmoHeight + layer * gizmoLayerSpacing;
                float fade = layers > 1 ? Mathf.Lerp(1f, 0.35f, layer / (layers - 1f)) : 1f;
                for (int i = -half; i <= half; i++)
                {
                    for (int j = -half; j <= half; j++)
                    {
                        Vector3 p = center + new Vector3(i * gizmoSpacing, 0f, j * gizmoSpacing);
                        p.y = height;
                        Vector3 w = Sample(p, time);
                        float force = w.magnitude;
                        Color arrow = Color.Lerp(Color.cyan, Color.red, Mathf.InverseLerp(0f, speed * 2f, force));
                        arrow.a = fade;
                        Gizmos.color = arrow;
                        Vector3 tip = p + w * scale;
                        Gizmos.DrawLine(p, tip);
                        if (force > 1e-2f)
                        {
                            Vector3 heading = w / force;
                            Vector3 side = Vector3.Cross(heading, Vector3.up);
                            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
                            float head = gizmoSpacing * 0.15f;
                            Color lift = w.y > 0f ? Color.green : Color.magenta;
                            lift.a = fade;
                            Gizmos.color = lift;
                            Gizmos.DrawLine(tip, tip - heading * head + side * (head * 0.45f));
                            Gizmos.DrawLine(tip, tip - heading * head - side * (head * 0.45f));
                        }
                    }
                }
            }
        }
    }
}
