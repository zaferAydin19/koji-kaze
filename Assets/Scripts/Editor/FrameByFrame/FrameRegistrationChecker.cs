using System.Collections.Generic;
using System.IO;
using KojiKaze.Presentation.SpriteFrames;
using UnityEngine;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// Kare hizalama kontrolü (ART_PIPELINE.md §11.7): tuval boyutu, ayak tabanının zemin çizgisinden sapması,
    /// tuvalden taşma ve kırpılmış boyut. PNG doğrudan okunur (import ayarlarından bağımsız). G3'te gerçek karelerle de
    /// aynı araç kullanılır.
    /// </summary>
    public static class FrameRegistrationChecker
    {
        public const byte OpaqueAlpha = 128;

        public struct FrameInfo
        {
            public string Path;
            public int Width, Height;
            /// <summary>Opak (alfa ≥ 128) en alt pikselin alt kenarı, üstten piksel. Zemine basan karede = GroundY.</summary>
            public int SoleY;
            /// <summary>Opak sınır kutusu (üstten, x0..x1, y0..y1 dahil).</summary>
            public RectInt Bounds;
            /// <summary>Tuvalin kenar satır/sütunlarında opak piksel var (taşma şüphesi).</summary>
            public bool TouchesEdge;
            public bool Empty;
            /// <summary>Tuvalin dört köşesinden biri opak: arka plan şeffaf değil.</summary>
            public bool OpaqueCorner;
            /// <summary>Yarı saydam kenar piksellerinden açık renkli olanlar (beyaz hale şüphesi).</summary>
            public int HaloPixels;
            /// <summary>Yarı saydam (0 &lt; alfa &lt; 255) piksel sayısı (kenar yumuşatma var mı).</summary>
            public int SoftEdgePixels;

            public int SoleDeviation => SoleY - SpriteFrameStandard.GroundY;
        }

        public static FrameInfo Analyze(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(path));
            var info = new FrameInfo { Path = path, Width = tex.width, Height = tex.height };
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height;
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            info.OpaqueCorner = px[0].a >= OpaqueAlpha || px[w - 1].a >= OpaqueAlpha ||
                                px[(h - 1) * w].a >= OpaqueAlpha || px[h * w - 1].a >= OpaqueAlpha;
            for (int ty = 0; ty < h; ty++)
            for (int x = 0; x < w; x++)
            {
                var c = px[ty * w + x];
                if (c.a > 0 && c.a < 255)
                {
                    info.SoftEdgePixels++;
                    if (c.a < 200 && c.r > 225 && c.g > 225 && c.b > 225) info.HaloPixels++;
                }
                if (c.a < OpaqueAlpha) continue;
                int y = h - 1 - ty; // üstten
                if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
            }
            Object.DestroyImmediate(tex);
            info.Empty = x1 < 0;
            if (info.Empty) return info;
            info.Bounds = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            info.SoleY = y1 + 1;
            info.TouchesEdge = x0 == 0 || y0 == 0 || x1 == w - 1 || y1 == h - 1;
            return info;
        }

        /// <summary>Bir klibin bütün karelerini ölçer (eksik kareler atlanır; eksikleri <see cref="FrameSet.Missing"/> verir).</summary>
        public static List<FrameInfo> AnalyzeClip(FrameSet frames, SpriteClipSpec spec)
        {
            var list = new List<FrameInfo>();
            for (int k = 0; k < spec.Frames; k++)
            {
                string p = frames.FramePath(spec.FrameFolder, k);
                if (File.Exists(p)) list.Add(Analyze(p));
            }
            return list;
        }

        public static List<FrameInfo> AnalyzeAll(string frameRoot, string prefix)
        {
            var list = new List<FrameInfo>();
            var seen = new HashSet<string>();
            foreach (var spec in SpriteFrameStandard.Clips)
            {
                if (!seen.Add(spec.FrameFolder)) continue;
                for (int k = 0; k < spec.Frames; k++)
                    list.Add(Analyze($"{frameRoot}/{spec.FrameFolder}/{SpriteFrameStandard.FrameName(prefix, spec.FrameFolder, k)}.png"));
            }
            return list;
        }
    }
}
