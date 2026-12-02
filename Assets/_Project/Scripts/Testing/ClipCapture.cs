using System.IO;
using KeelAndCrown.Player;
using KeelAndCrown.Vehicles;
using UnityEngine;
using UnityEngine.Rendering;

namespace KeelAndCrown.Testing
{
    public class ClipCapture : MonoBehaviour
    {
        public Camera view;
        public Transform[] targets = new Transform[0];
        [Tooltip("Gets a checker material at start so motion reads on screen.")]
        public Renderer ground;
        [Tooltip("Frames are written here as 00000.jpg, 00001.jpg, ...")]
        public string framesPath = "Logs/Clips/clip";
        public int frameRate = 30;
        public int width = 1920;
        public int height = 1080;
        [Range(1, 100)] public int quality = 95;
        [Tooltip("Rides on this vehicle at its helm, first person, instead of following from outside.")]
        public Vehicle rideOn;
        public float eyeHeight = 1.7f;
        [Tooltip("How far the deck view looks down, in degrees.")]
        public float lookDown;
        [Tooltip("Vertical field of view on the deck, degrees.")]
        public float deckFieldOfView = 72f;
        [Tooltip("Compass heading the camera looks along, in degrees.")]
        public float yaw = 300f;
        [Tooltip("Adds the first target's heading to yaw, so the camera keeps its angle as the vehicle turns.")]
        public bool yawFollowsHeading;
        [Tooltip("How far the camera looks down, in degrees.")]
        public float pitch = 15f;
        public float minDistance = 24f;
        [Tooltip("Camera distance per metre of spread between the targets.")]
        public float spreadDistance = 1f;
        [Tooltip("Seconds the camera takes to settle into a new distance or angle.")]
        public float smoothing = 0.6f;
        public float aimHeight = 1.5f;
        [Tooltip("Metres per checker square on the ground.")]
        public float checkerSize = 5f;

        RenderTexture _target;
        Texture2D _readback;
        Transform _stand;
        Vector3 _focus;
        float _distance;
        float _distanceVelocity;
        float _yaw;
        float _yawVelocity;
        int _frame;

        void Awake()
        {
            Time.captureFramerate = frameRate;
            _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _readback = new Texture2D(width, height, TextureFormat.RGB24, false);
            view.targetTexture = _target;
            view.enabled = false;
            Directory.CreateDirectory(framesPath);
            if (ground != null)
                ground.material = Checker(ground);
            Measure(out _focus, out _distance);
            _yaw = Heading();
            Place();
        }

        void Start()
        {
            if (rideOn != null)
            {
                StationDriver helm = rideOn.Find<HelmInput>();
                _stand = helm != null ? helm.Stand : rideOn.transform;
                view.fieldOfView = deckFieldOfView;
            }
        }

        void LateUpdate()
        {
            if (_stand != null)
                Ride();
            else
            {
                Measure(out _focus, out float distance);
                _distance = Mathf.SmoothDamp(_distance, distance, ref _distanceVelocity, smoothing);
                _yaw = Mathf.SmoothDampAngle(_yaw, Heading(), ref _yawVelocity, smoothing);
                Place();
            }
            Render();
            Save();
        }

        void Ride()
        {
            Transform deck = rideOn.transform;
            Quaternion look = Quaternion.LookRotation(deck.forward, deck.up) * Quaternion.Euler(lookDown, 0f, 0f);
            view.transform.SetPositionAndRotation(_stand.position + deck.up * eyeHeight, look);
        }

        float Heading() => yawFollowsHeading ? yaw + targets[0].eulerAngles.y : yaw;

        void Measure(out Vector3 focus, out float distance)
        {
            var bounds = new Bounds(targets[0].position, Vector3.zero);
            foreach (Transform target in targets)
                bounds.Encapsulate(target.position);
            focus = bounds.center + Vector3.up * aimHeight;
            distance = Mathf.Max(minDistance, bounds.size.magnitude * spreadDistance);
        }

        void Place()
        {
            Quaternion look = Quaternion.Euler(pitch, _yaw, 0f);
            view.transform.SetPositionAndRotation(_focus - look * Vector3.forward * _distance, look);
        }

        void Render()
        {
            var request = new RenderPipeline.StandardRequest { destination = _target };
            if (RenderPipeline.SupportsRenderRequest(view, request))
                RenderPipeline.SubmitRenderRequest(view, request);
            else
                view.Render();
        }

        void Save()
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _target;
            _readback.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(framesPath, $"{_frame++:00000}.jpg"), _readback.EncodeToJPG(quality));
        }

        Material Checker(Renderer surface)
        {
            const int size = 64;
            var light = new Color32(168, 172, 160, 255);
            var dark = new Color32(132, 138, 126, 255);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = (x / (size / 2) + y / (size / 2)) % 2 == 0 ? light : dark;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                filterMode = FilterMode.Trilinear,
                anisoLevel = 16,
                wrapMode = TextureWrapMode.Repeat,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            var material = new Material(surface.sharedMaterial) { mainTexture = texture, color = Color.white };
            Vector3 extent = surface.bounds.size;
            material.mainTextureScale = new Vector2(extent.x, extent.z) / (checkerSize * 2f);
            return material;
        }
    }
}
