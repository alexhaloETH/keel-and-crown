using System;
using UnityEngine;

namespace KeelAndCrown.World
{
    public class DayNightCycle : MonoBehaviour
    {
        [Tooltip("Real seconds for one full day and night.")]
        [Min(1f)]
        public float dayLength = 600f;
        [Tooltip("Hour of day when play starts, 0 to 24.")]
        [Range(0f, 24f)]
        public float startHour = 8f;
        [Tooltip("Hour night begins.")]
        [Range(0f, 24f)]
        public float duskHour = 20f;
        [Tooltip("Hour night ends.")]
        [Range(0f, 24f)]
        public float dawnHour = 6f;

        public static float Hour { get; private set; } = 12f;
        public static bool IsNight { get; private set; }
        public static event Action NightChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Hour = 12f;
            IsNight = false;
            NightChanged = null;
        }

        void OnEnable() => SetHour(startHour);

        void Update() => SetHour(Hour + 24f * Time.deltaTime / dayLength);

        public void SetHour(float hour)
        {
            Hour = Mathf.Repeat(hour, 24f);
            bool night = duskHour > dawnHour ? Hour >= duskHour || Hour < dawnHour : Hour >= duskHour && Hour < dawnHour;
            if (night == IsNight)
                return;
            IsNight = night;
            NightChanged?.Invoke();
        }
    }
}
