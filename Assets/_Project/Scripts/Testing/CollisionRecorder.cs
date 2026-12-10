using System.Collections.Generic;
using UnityEngine;

namespace KeelAndCrown.Testing
{
    public class CollisionRecorder : MonoBehaviour
    {
        ScenarioRunner _runner;
        string _label;
        readonly Dictionary<Collider, float> _peak = new Dictionary<Collider, float>();

        public void Bind(ScenarioRunner runner, string label)
        {
            _runner = runner;
            _label = label;
        }

        void OnCollisionEnter(Collision collision)
        {
            float impulse = collision.impulse.magnitude;
            _peak[collision.collider] = impulse;
            _runner.Contact(_label, "hit", collision, impulse);
        }

        void OnCollisionStay(Collision collision)
        {
            float impulse = collision.impulse.magnitude;
            if (_peak.TryGetValue(collision.collider, out float peak) && impulse > peak)
                _peak[collision.collider] = impulse;
        }

        void OnCollisionExit(Collision collision)
        {
            _peak.TryGetValue(collision.collider, out float peak);
            _peak.Remove(collision.collider);
            _runner.Contact(_label, "separate", collision, peak);
        }

        public void Flush()
        {
            foreach (KeyValuePair<Collider, float> touch in _peak)
                if (touch.Key != null)
                    _runner.Touching(_label, touch.Key, touch.Value);
            _peak.Clear();
        }
    }
}
