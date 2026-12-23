using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using KojiKaze.Presentation.SpriteFrames;
using UnityEngine;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// Ana tuval karesini (1312 × 1199, 565 px = 1 birim) Unity karesine (656 × 600, 282,5 PPU) çevirir (ART_PIPELINE §11.1):
    /// tuvalin altına 1 px saydam satır eklenir (1312 × 1200) ve tam %50 küçültülür (2 × 2 kutu, ön çarpımlı alfa).
    /// Germe yoktur; zemin y = 1180 → 590, pivot x = 810 → 405 birebir korunur. Görsel üretmez, yalnızca verilen kareyi çevirir.
    /// </summary>
    public static class MasterFrameExporter
    {
        public const int MasterWidth = 1312;
        public const int MasterHeight = 1199;
        /// <summary>Ana tuvalde ayakkabının en alt opak pikseli (karar A, 2026-12-23).</summary>
        public const int MasterSoleRow = 1179;
        public const string ManifestPath = "ArtSource/Koji/Frames/export-manifest.txt";

        public struct MasterInfo
        {
            public string Path;
            public int Width, Height;
            /// <summary>En alt opak (alfa ≥ 128) satır, üstten; boşsa −1.</summary>
            public int LowestOpaqueRow;
            public bool SizeOk => Width == MasterWidth && (Height == MasterHeight || Height == MasterHeight + 1);
        }

        public static MasterInfo AnalyzeMaster(string path)
        {
            var tex = Load(path);
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height, lowest = -1;
            for (int ty = 0; ty < h && lowest < 0; ty++) // alttan yukarı: ilk opak satır
            for (int x = 0; x < w; x++)
                if (px[ty * w + x].a >= FrameRegistrationChecker.OpaqueAlpha) { lowest = h - 1 - ty; break; }
            UnityEngine.Object.DestroyImmediate(tex);
            return new MasterInfo { Path = path, Width = w, Height = h, LowestOpaqueRow = lowest };
        }

        /// <summary>
        /// Alttan yukarı sıralı (Unity) pikselleri yarıya indirir. Yükseklik tekse alta 1 saydam satır eklenir.
        /// Ön çarpımlı ortalama: kenar yumuşatması korunur, saydam piksellerin rengi kenara karışmaz (hale olmaz).
        /// </summary>
        public static Color32[] Halve(Color32[] src, int w, int h, out int outW, out int outH)
        {
            if (w % 2 != 0) throw new ArgumentException("Genişlik çift olmalı: " + w);
            int pad = h % 2;
            outW = w / 2;
            outH = (h + pad) / 2;
            var dst = new Color32[outW * outH];
            for (int oy = 0; oy < outH; oy++)
            for (int ox = 0; ox < outW; ox++)
            {
                float a = 0f, r = 0f, g = 0f, b = 0f;
                for (int dy = 0; dy < 2; dy++)
                {
                    int sy = oy * 2 + dy - pad; // alttaki ek satır (sy = −1) saydam
                    if (sy < 0) continue;
                    for (int dx = 0; dx < 2; dx++)
                    {
                        var c = src[sy * w + ox * 2 + dx];
                        float ca = c.a / 255f;
                        a += ca; r += c.r * ca; g += c.g * ca; b += c.b * ca;
                    }
                }
                if (a <= 0f) { dst[oy * outW + ox] = new Color32(0, 0, 0, 0); continue; }
                dst[oy * outW + ox] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(r / a), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(g / a), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(b / a), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(a / 4f * 255f), 0, 255));
            }
            return dst;
        }

        /// <summary>
        /// Ana tuval karesini Unity karesine yazar. Hedefte bu aracın yazmadığı (manifestte olmayan) bir dosya varsa
        /// üzerine yazmaz ve hata verir.
        /// </summary>
        public static void Export(string masterPath, string assetPath)
        {
            var tex = Load(masterPath);
            if (tex.width != MasterWidth || (tex.height != MasterHeight && tex.height != MasterHeight + 1))
                throw new InvalidOperationException($"{masterPath}: {tex.width}×{tex.height}; beklenen {MasterWidth}×{MasterHeight}");
            var half = Halve(tex.GetPixels32(), tex.width, tex.height, out int ow, out int oh);
            UnityEngine.Object.DestroyImmediate(tex);
            if (ow != SpriteFrameStandard.CanvasWidth || oh != SpriteFrameStandard.CanvasHeight)
                throw new InvalidOperationException($"Çıktı {ow}×{oh}; beklenen {SpriteFrameStandard.CanvasWidth}×{SpriteFrameStandard.CanvasHeight}");

            var outTex = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
            outTex.SetPixels32(half);
            outTex.Apply();
            var bytes = outTex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(outTex);

            var manifest = ReadManifest();
            if (File.Exists(assetPath))
            {
                string existing = Sha256(File.ReadAllBytes(assetPath));
                if (!manifest.TryGetValue(assetPath, out var known) || known != existing)
                    throw new InvalidOperationException($"{assetPath} bu araçla üretilmemiş (elle konmuş olabilir); üzerine yazılmadı.");
                if (existing == Sha256(bytes)) return; // aynı içerik
            }
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath) ?? ".");
            File.WriteAllBytes(assetPath, bytes);
            manifest[assetPath] = Sha256(bytes);
            WriteManifest(manifest);
        }

        static Texture2D Load(string path)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("PNG okunamadı: " + path);
            return tex;
        }

        static string Sha256(byte[] data)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }

        static Dictionary<string, string> ReadManifest()
        {
            var d = new Dictionary<string, string>();
            if (!File.Exists(ManifestPath)) return d;
            foreach (var line in File.ReadAllLines(ManifestPath))
            {
                var parts = line.Split('\t');
                if (parts.Length == 2) d[parts[0]] = parts[1];
            }
            return d;
        }

        static void WriteManifest(Dictionary<string, string> d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ManifestPath) ?? ".");
            File.WriteAllLines(ManifestPath, d.OrderBy(kv => kv.Key).Select(kv => kv.Key + "\t" + kv.Value));
        }
    }
}
