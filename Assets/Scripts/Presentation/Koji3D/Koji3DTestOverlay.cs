using UnityEngine;

namespace KojiKaze.Presentation.Koji3D
{
    /// <summary>
    /// R2 test sahnesi paneli (yalnızca test sahnesinde, ana oyunda yok). Sağ altta:
    /// zaman ölçeği (1 / 0,25 / 0 = duraklat), hit-stop denemesi (0,12 sn timeScale 0) ve yay zinciri maliyeti.
    /// Kare süresi istatistiği PerformanceProbe panelindedir.
    /// </summary>
    public sealed class Koji3DTestOverlay : MonoBehaviour
    {
        [SerializeField] float hitStopDuration = 0.12f;
        float hitStopUntil = -1f;
        float scaleBeforeHitStop = 1f;
        float springAvg;
        GUIStyle style;

        public bool HitStopActive => hitStopUntil > 0f;

        public void HitStop()
        {
            if (HitStopActive) return;
            scaleBeforeHitStop = Time.timeScale;
            Time.timeScale = 0f;
            hitStopUntil = Time.unscaledTime + hitStopDuration;
        }

        void Update()
        {
            if (HitStopActive && Time.unscaledTime >= hitStopUntil)
            {
                Time.timeScale = scaleBeforeHitStop;
                hitStopUntil = -1f;
            }
            springAvg = Mathf.Lerp(springAvg, KojiSpringChain.LastFrameCostMs, 0.05f);
        }

        void OnDisable()
        {
            if (HitStopActive) Time.timeScale = scaleBeforeHitStop;
            hitStopUntil = -1f;
        }

        void OnGUI()
        {
            float s = Screen.height / 720f;
            style ??= new GUIStyle(GUI.skin.button);
            style.fontSize = Mathf.RoundToInt(22 * s);
            float w = 150 * s, h = 60 * s, pad = 10 * s;
            float x = Screen.width - (w + pad) * 4, y = Screen.height - h - pad;
            if (GUI.Button(new Rect(x, y, w, h), "Hız 1", style)) Time.timeScale = 1f;
            if (GUI.Button(new Rect(x + (w + pad), y, w, h), "Hız 0,25", style)) Time.timeScale = 0.25f;
            if (GUI.Button(new Rect(x + (w + pad) * 2, y, w, h), Time.timeScale == 0f && !HitStopActive ? "Devam" : "Duraklat", style))
                Time.timeScale = Time.timeScale == 0f && !HitStopActive ? 1f : 0f;
            if (GUI.Button(new Rect(x + (w + pad) * 3, y, w, h), "Hit-stop", style)) HitStop();
            var label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * s) };
            label.normal.textColor = Color.black;
            GUI.Label(new Rect(x, y - 34 * s, w * 4, 30 * s),
                $"Koji 3D V001 · timeScale {Time.timeScale:0.##} · yay zinciri {springAvg:0.000} ms/kare", label);
        }
    }
}
