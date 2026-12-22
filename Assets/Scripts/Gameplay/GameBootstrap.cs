using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Gameplay
{
    /// <summary>
    /// Oyun açılışında kare hızı ve fizik adımını ayarlar (OD-17: hedef 60 FPS).
    /// Galaxy Tab S9 FE gibi 60 Hz'in üzerinde yenilenen ekranlarda oyun 60 FPS'e sabitlenir.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] KojiMovementSettings movementSettings;
        [SerializeField, Range(30, 120)] int targetFrameRate = 60;

        public void Bind(KojiMovementSettings settings) => movementSettings = settings;

        void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            int physicsRate = movementSettings != null ? movementSettings.physicsRate : 60;
            Time.fixedDeltaTime = 1f / physicsRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
