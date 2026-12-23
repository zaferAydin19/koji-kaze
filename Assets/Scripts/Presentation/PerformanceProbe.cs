using UnityEngine;

namespace KojiKaze.Presentation
{
    /// <summary>
    /// GEÇİCİ (Faz 04): Cihaz performans ölçümü. 10 saniyelik pencerelerde ortalama FPS, en yavaş kare ve
    /// takılma (20 ms'yi aşan kare) sayısını hesaplar; sağ üstte gösterir ve "[KOJI-PERF]" ile log'a yazar
    /// (Android'de logcat'ten okunabilir). Oturum toplamı da tutulur.
    /// </summary>
    public sealed class PerformanceProbe : MonoBehaviour
    {
        [SerializeField] KojiVisualSwitcher switcher;
        [SerializeField, Min(1f)] float windowSeconds = 10f;
        [SerializeField, Min(1f)] float hitchThresholdMs = 20f;
        [SerializeField] bool visible = true;

        float windowTime;
        int windowFrames;
        float windowWorst;
        int windowHitches;

        float sessionTime;
        int sessionFrames;
        float sessionWorst;
        int sessionHitches;

        float skipFrames = 5; // açılıştaki ilk kareler (yükleme) ölçüme katılmaz
        GUIStyle style;

        public string LastWindowReport { get; private set; } = "Ölçülüyor…";
        public float SessionAverageFps => sessionTime > 0f ? sessionFrames / sessionTime : 0f;
        public float SessionWorstMs => sessionWorst * 1000f;
        public int SessionHitches => sessionHitches;
        public int SessionFrames => sessionFrames;

        public void Bind(KojiVisualSwitcher visualSwitcher) => switcher = visualSwitcher;

        public void ResetWindow()
        {
            windowTime = 0f;
            windowFrames = 0;
            windowWorst = 0f;
            windowHitches = 0;
            skipFrames = 3;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (skipFrames > 0) { skipFrames--; return; }

            bool hitch = dt * 1000f > hitchThresholdMs;
            windowTime += dt; windowFrames++; windowWorst = Mathf.Max(windowWorst, dt); if (hitch) windowHitches++;
            sessionTime += dt; sessionFrames++; sessionWorst = Mathf.Max(sessionWorst, dt); if (hitch) sessionHitches++;

            if (windowTime >= windowSeconds)
            {
                string visual = switcher != null ? KojiVisualSwitcher.Label(switcher.Mode) : "-";
                LastWindowReport =
                    $"Son {windowSeconds:F0} sn: ort {windowFrames / windowTime:F1} FPS, en yavaş {windowWorst * 1000f:F1} ms, " +
                    $"takılma {windowHitches} ({100f * windowHitches / Mathf.Max(1, windowFrames):F1}%)";
                Debug.Log($"[KOJI-PERF] {LastWindowReport} | oturum: ort {SessionAverageFps:F1} FPS, en yavaş " +
                          $"{SessionWorstMs:F1} ms, takılma {sessionHitches}/{sessionFrames} | görsel: {visual} | " +
                          $"cihaz: {SystemInfo.deviceModel} | çözünürlük {Screen.width}x{Screen.height}");
                windowTime = 0f; windowFrames = 0; windowWorst = 0f; windowHitches = 0;
            }
        }

        void OnGUI()
        {
            if (!visible) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, wordWrap = true };
            style.fontSize = Mathf.Max(11, Screen.height / 48);
            float pad = Screen.height * 0.015f;
            float w = Screen.width * 0.45f;
            var rect = new Rect(Screen.width - w - pad, pad + Screen.height * 0.09f, w, Screen.height * 0.2f);
            string text = $"{LastWindowReport}\nOturum: ort {SessionAverageFps:F1} FPS · en yavaş {SessionWorstMs:F1} ms · " +
                          $"takılma {sessionHitches}";
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
            GUI.color = old;
            GUI.Label(rect, text, style);
        }
    }
}
