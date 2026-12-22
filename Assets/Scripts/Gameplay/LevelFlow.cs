using System.Collections;
using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Gameplay
{
    /// <summary>
    /// Bölüm akışı (graybox): başlangıç, ölüm → hızlı yeniden başlama, bitiş.
    /// Checkpoint yok: her ölümde Koji bölümün en başına döner (GDD §8).
    /// </summary>
    public sealed class LevelFlow : MonoBehaviour
    {
        [SerializeField] KojiController koji;
        [SerializeField] Transform spawnPoint;
        [SerializeField] CameraFollow cameraFollow;

        [Tooltip("Koji bu yüksekliğin altına düşerse çukura düşmüş sayılır.")]
        [SerializeField] float killY = -6f;

        [Tooltip("Ölümden sonra yeniden başlamaya kadar geçen süre (sn). OD-13 önerisi: toplam ≤ 1,5 sn.")]
        [SerializeField] float restartDelay = 0.5f;

        [Tooltip("Bitişten sonra bölümün yeniden başlama süresi (sn).")]
        [SerializeField] float completeRestartDelay = 1.0f;

        float attemptStartTime;
        bool restarting;

        public int Attempt { get; private set; }
        public int Completions { get; private set; }
        public string LastResult { get; private set; } = "-";
        public KojiController Koji => koji;

        public void Bind(KojiController kojiController, Transform spawn, CameraFollow follow)
        {
            koji = kojiController;
            spawnPoint = spawn;
            cameraFollow = follow;
        }

        void OnEnable()
        {
            if (koji != null) koji.Died += OnDied;
        }

        void OnDisable()
        {
            if (koji != null) koji.Died -= OnDied;
        }

        void Start() => Restart();

        void Update()
        {
            if (koji == null || restarting) return;
            if (koji.State != KojiState.Dead && koji.transform.position.y < killY)
                koji.Die(DeathCause.Pit);
        }

        public void CompleteLevel()
        {
            if (restarting || koji == null || koji.State == KojiState.Dead) return;
            Completions++;
            float duration = Time.time - attemptStartTime;
            LastResult = $"TAMAMLANDI ({duration:F1} sn)";
            Debug.Log($"[KOJI] Bölüm tamamlandı. Deneme {Attempt}, süre {duration:F1} sn.");
            StartCoroutine(RestartAfter(completeRestartDelay));
        }

        void OnDied(DeathCause cause)
        {
            float duration = Time.time - attemptStartTime;
            LastResult = $"Ölüm: {cause} (x={koji.transform.position.x:F1}, {duration:F1} sn)";
            Debug.Log($"[KOJI] {LastResult}. Deneme {Attempt}.");
            StartCoroutine(RestartAfter(restartDelay));
        }

        IEnumerator RestartAfter(float delay)
        {
            restarting = true;
            yield return new WaitForSecondsRealtime(delay);
            Restart();
        }

        public void Restart()
        {
            restarting = false;
            if (koji == null) return;
            Attempt++;
            attemptStartTime = Time.time;
            Vector2 spawn = spawnPoint != null ? (Vector2)spawnPoint.position : Vector2.zero;
            koji.Respawn(spawn);
            if (cameraFollow != null) cameraFollow.SnapToTarget();
        }
    }
}
