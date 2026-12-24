using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;

namespace KojiKaze.Presentation.Rig
{
    /// <summary>
    /// GEÇİCİ (R1): Rig test sahnesindeki karakter dokularının belleğini (gerçek biçim ve boyutla hesaplanır) ve toplam
    /// ayrılan belleği sol altta gösterir, "[KOJI-RIG]" ile log'a yazar. FPS ölçümü ayrı PerformanceProbe bileşenindedir.
    /// </summary>
    public sealed class RigTestProbe : MonoBehaviour
    {
        [SerializeField, Min(1f)] float logIntervalSeconds = 10f;

        GUIStyle style;
        float timer;

        public string Report { get; private set; } = "Ölçülüyor…";
        public long TextureBytes { get; private set; }

        void Start() => Measure();

        void Measure()
        {
            var textures = new HashSet<Texture2D>();
            int renderers = 0;
            foreach (var r in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
            {
                renderers++;
                if (r.sprite != null && r.sprite.texture != null) textures.Add(r.sprite.texture);
            }

            long bytes = 0;
            var names = new List<string>();
            foreach (var t in textures)
            {
                long b = (long)(GraphicsFormatUtility.ComputeMipmapSize(t.width, t.height, t.graphicsFormat));
                bytes += b;
                names.Add($"{t.width}×{t.height} {t.graphicsFormat}");
            }
            TextureBytes = bytes;

            Report = $"Rig dokusu: {textures.Count} sayfa ({string.Join(", ", names)}), {bytes / 1048576f:F2} MiB · " +
                     $"{renderers} SpriteRenderer · ayrılan {Profiler.GetTotalAllocatedMemoryLong() / 1048576f:F0} MiB, " +
                     $"ayrılmış {Profiler.GetTotalReservedMemoryLong() / 1048576f:F0} MiB";
            Debug.Log($"[KOJI-RIG] {Report} | cihaz: {SystemInfo.deviceModel}, GPU {SystemInfo.graphicsDeviceName}");
        }

        void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < logIntervalSeconds) return;
            timer = 0f;
            Measure();
        }

        void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft, wordWrap = true };
            style.fontSize = Mathf.Max(11, Screen.height / 52);
            float pad = Screen.height * 0.015f;
            var rect = new Rect(pad, Screen.height * 0.75f, Screen.width * 0.6f, Screen.height * 0.25f - pad);
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), Report, style);
            GUI.color = old;
            GUI.Label(rect, Report, style);
        }
    }
}
