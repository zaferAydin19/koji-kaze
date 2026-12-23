using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.U2D;

namespace KojiKaze.Presentation.SpriteFrames
{
    /// <summary>
    /// GEÇİCİ (G2): Kare kare sprite Koji'nin cihazdaki doku belleğini ölçer. Atlas sayfalarını gerçek biçim ve boyutlarıyla
    /// hesaplar; toplam ayrılan bellek ve cihaz bilgisiyle birlikte sol altta gösterir ve "[KOJI-MEM]" ile log'a yazar.
    /// </summary>
    public sealed class SpriteMemoryProbe : MonoBehaviour
    {
        [SerializeField] SpriteAtlas[] atlases;
        [SerializeField, Min(1f)] float logIntervalSeconds = 10f;

        GUIStyle style;
        float timer;

        public string Report { get; private set; } = "Ölçülüyor…";
        public long AtlasBytes { get; private set; }
        public int AtlasPages { get; private set; }

        public void Bind(SpriteAtlas[] spriteAtlases) => atlases = spriteAtlases;

        void Start() => Measure();

        void Measure()
        {
            var pages = new HashSet<Texture2D>();
            long profilerBytes = 0;
            if (atlases != null)
            {
                foreach (var atlas in atlases)
                {
                    if (atlas == null) continue;
                    var sprites = new Sprite[atlas.spriteCount];
                    atlas.GetSprites(sprites);
                    foreach (var s in sprites)
                    {
                        if (s == null) continue;
                        pages.Add(s.texture);
                        Destroy(s);
                    }
                }
            }
            long bytes = 0;
            var formats = new HashSet<string>();
            foreach (var tex in pages)
            {
                bytes += (long)GraphicsFormatUtility.ComputeMipmapSize(tex.width, tex.height, tex.graphicsFormat);
                profilerBytes += Profiler.GetRuntimeMemorySizeLong(tex);
                formats.Add($"{tex.width}x{tex.height} {tex.graphicsFormat}");
            }
            AtlasBytes = bytes;
            AtlasPages = pages.Count;
            Report = $"Koji atlas: {atlases?.Length ?? 0} atlas, {pages.Count} sayfa, {bytes / (1024f * 1024f):F2} MiB " +
                     $"(profiler {profilerBytes / (1024f * 1024f):F2} MiB) [{string.Join("; ", formats)}]";
        }

        void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < logIntervalSeconds) return;
            timer = 0f;
            Debug.Log($"[KOJI-MEM] {Report} | {Totals()} | cihaz: {SystemInfo.deviceModel}, RAM {SystemInfo.systemMemorySize} MB, " +
                      $"GPU {SystemInfo.graphicsDeviceName}, ASTC {SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_6x6)}");
        }

        static string Totals() =>
            $"ayrılan {Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f):F1} MiB, " +
            $"rezerve {Profiler.GetTotalReservedMemoryLong() / (1024f * 1024f):F1} MiB, " +
            $"mono {Profiler.GetMonoUsedSizeLong() / (1024f * 1024f):F1} MiB";

        void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft, wordWrap = true };
            style.fontSize = Mathf.Max(11, Screen.height / 52);
            float pad = Screen.height * 0.015f;
            var rect = new Rect(pad, Screen.height * 0.78f, Screen.width * 0.6f, Screen.height * 0.2f);
            string text = $"{Report}\n{Totals()}";
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
            GUI.color = old;
            GUI.Label(rect, text, style);
        }
    }
}
