using System;
using System.Collections.Generic;
using System.IO;
using KojiKaze.Player;
using KojiKaze.Presentation.SpriteFrames;
using UnityEditor;
using UnityEngine;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// G2: Kare kare altyapısını doğrulamak için YER TUTUCU kareler üretir (gerçek Koji görseli değildir).
    /// Her kare 656 × 600 px, ortak pivot (405, 590 üstten) ve ölçek (282,5 PPU) ile çizilir. Kareler numaralıdır;
    /// atkı ve kafa bandı uçları karenin içindedir. Flip ve GroundRoll dönüşleri karelerin içinde, §11.2'deki görsel
    /// dönüş merkezleri etrafında çizilir (kodla döndürme yok).
    /// </summary>
    public static class PlaceholderFrameGenerator
    {
        public const string FrameRoot = "Assets/Art/Characters/Koji/Placeholder/Frames";

        static readonly Color32 Navy = new Color32(33, 43, 92, 255);
        static readonly Color32 NavyDark = new Color32(20, 26, 56, 255);
        static readonly Color32 Orange = new Color32(255, 107, 26, 255);
        static readonly Color32 OrangeDark = new Color32(214, 74, 10, 255);
        static readonly Color32 Skin = new Color32(250, 209, 173, 255);
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Lavender = new Color32(214, 214, 240, 255);

        public static string FramePath(string folder, int index) =>
            $"{FrameRoot}/{folder}/{SpriteFrameStandard.FrameName(SpriteFrameStandard.FramePrefixPlaceholder, folder, index)}.png";

        /// <summary>Bütün yer tutucu kareleri üretir (önceki yer tutucuların üzerine yazar; yalnızca bu klasör).</summary>
        public static int GenerateAll(KojiMovementSettings movement)
        {
            var flipCenter = SpriteFrameStandard.FlipCenter(movement.bodySize.y);
            var rollCenter = SpriteFrameStandard.RollCenter(movement.RollHeight);
            float rollRadius = movement.RollHeight * 0.5f * SpriteFrameStandard.PixelsPerUnit;

            var written = new List<string>();
            var folders = new HashSet<string>();
            foreach (var spec in SpriteFrameStandard.Clips)
            {
                if (!folders.Add(spec.FrameFolder)) continue; // RollDrop, RollActive karelerini kullanır
                for (int k = 0; k < spec.Frames; k++)
                {
                    var c = new PixelCanvas(SpriteFrameStandard.CanvasWidth, SpriteFrameStandard.CanvasHeight);
                    float phase = k / (float)spec.Frames;
                    switch (spec.FrameFolder)
                    {
                        case "Run": DrawStanding(c, phase, StandPose.Run, k); break;
                        case "Land": DrawStanding(c, phase, StandPose.Land, k, 0.25f + 0.25f * k); break;
                        case "Rise": DrawStanding(c, phase, StandPose.Rise, k); break;
                        case "Apex": DrawStanding(c, phase, StandPose.Apex, k); break;
                        case "Fall": DrawStanding(c, phase, StandPose.Fall, k); break;
                        case "Slash": DrawStanding(c, phase, StandPose.Slash, k); break;
                        case "Flip": DrawBall(c, flipCenter, rollRadius * 1.25f, k * 360f / spec.Frames, k, phase); break;
                        case "RollActive": DrawBall(c, rollCenter, rollRadius, k * 360f / spec.Frames, k, phase); break;
                        case "RollStart": DrawBall(c, Vector2.Lerp(rollCenter, flipCenter, 0.35f - 0.2f * k), rollRadius * (1.12f - 0.06f * k), 20f * k, k, phase, groundY: SpriteFrameStandard.GroundY); break;
                        case "RollEnd": DrawBall(c, Vector2.Lerp(rollCenter, flipCenter, 0.15f + 0.2f * k), rollRadius * (1.06f + 0.06f * k), 330f + 15f * k, k, phase, groundY: SpriteFrameStandard.GroundY); break;
                        case "Dead": DrawDead(c, k); break;
                        default: throw new InvalidOperationException("Bilinmeyen klasör " + spec.FrameFolder);
                    }

                    string path = FramePath(spec.FrameFolder, k);
                    Directory.CreateDirectory(Path.GetDirectoryName(path) ?? FrameRoot);
                    File.WriteAllBytes(path, c.EncodePng());
                    written.Add(path);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in written) ConfigureImporter(path);
            return written.Count;
        }

        /// <summary>§11.5 import ayarları.</summary>
        public static void ConfigureImporter(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Import edilemedi: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = SpriteFrameStandard.PixelsPerUnit;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = SpriteFrameStandard.PivotNormalized;
            settings.spriteMeshType = SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ Figürler

        enum StandPose { Run, Land, Rise, Apex, Fall, Slash }

        const float HipY = 470f;
        const float LegLength = 106f;
        const float FootRadius = 14f;

        static void DrawStanding(PixelCanvas c, float phase, StandPose pose, int index, float crouch = 0f)
        {
            float px = SpriteFrameStandard.PivotX;
            float ground = SpriteFrameStandard.GroundY;
            float wave = Mathf.Sin(phase * Mathf.PI * 2f);

            // Bacak açıları (derece, aşağı = 0, + = ileri).
            float back = 0f, front = 0f, lift = 0f;
            switch (pose)
            {
                case StandPose.Run: back = -32f * wave; front = 32f * wave; break;
                case StandPose.Land: back = -12f; front = 18f; break;
                case StandPose.Rise: back = -25f; front = 45f; lift = 40f; break;
                case StandPose.Apex: back = 10f; front = 35f; lift = 55f; break;
                case StandPose.Fall: back = -10f; front = 15f; lift = 30f; break;
                case StandPose.Slash: back = -18f; front = 22f; break;
            }

            // Yerdeki pozlarda en alçak ayak zemine basar (ayak tabanı = zemin çizgisi).
            float legLen = LegLength * (1f - 0.35f * crouch);
            float legDrop = legLen * Mathf.Cos(Mathf.Deg2Rad * Mathf.Min(Mathf.Abs(back), Mathf.Abs(front)));
            float hipY = pose == StandPose.Run || pose == StandPose.Land || pose == StandPose.Slash
                ? ground - FootRadius - legDrop
                : HipY - lift;
           float bob = hipY - HipY;

            var hipBack = new Vector2(px - 18f, hipY);
            var hipFront = new Vector2(px + 12f, hipY);
            Vector2 Foot(Vector2 hip, float deg) => hip + new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * legLen;

            // Arkadan öne: atkı kuyruğu, bant uçları, arka bacak, gövde, ön bacak, baş.
            DrawScarfTail(c, new Vector2(px - 70f, 335f + bob * 0.6f), phase);
            DrawHeadbandTails(c, new Vector2(px - 100f, 200f + bob * 0.6f), phase);

            var fb = Foot(hipBack, back);
            c.Capsule(hipBack, Vector2.Lerp(hipBack, fb, 0.8f), 24f, NavyDark);
            c.Capsule(fb, fb + new Vector2(22f, 0f), FootRadius, OrangeDark);

            var shoulder = new Vector2(px + 8f, 345f + bob * 0.7f);
            c.Capsule(new Vector2(px - 2f, hipY - 10f), shoulder, 62f, Navy); // gövde
            c.Rect(px - 64f, hipY - 34f, 128f, 18f, Orange);                     // kemer
            c.Capsule(new Vector2(px - 50f, 318f + bob * 0.6f), new Vector2(px + 70f, 318f + bob * 0.6f), 24f, Orange); // atkı sargısı

            var ff = Foot(hipFront, front);
            c.Capsule(hipFront, Vector2.Lerp(hipFront, ff, 0.8f), 25f, Navy);
            c.Capsule(Vector2.Lerp(hipFront, ff, 0.55f), Vector2.Lerp(hipFront, ff, 0.85f), 21f, Lavender);
            c.Capsule(ff, ff + new Vector2(26f, 0f), FootRadius, Orange);

            // Kol (Slash'ta kılıç izi).
            var hand = shoulder + (pose == StandPose.Slash ? Rot(new Vector2(0f, 100f), -160f + 50f * index) : new Vector2(55f, 70f));
            c.Capsule(shoulder, hand, 18f, NavyDark);
            c.Circle(hand, 18f, Skin);
            if (pose == StandPose.Slash)
                c.Arc(shoulder, 150f, 10f, -200f + 50f * index, -150f + 50f * index, White);

            DrawHead(c, new Vector2(px + 10f, 215f + bob * 0.6f), 0f);
            c.Digit(index, new Vector2(px, 400f + bob * 0.7f), 7f, 0f, White);
        }

        /// <summary>Takla/yerde takla topu: bütün figür merkez etrafında açıyla dönmüş olarak çizilir.</summary>
        static void DrawBall(PixelCanvas c, Vector2 center, float radius, float angle, int index, float phase, float groundY = -1f)
        {
            if (groundY > 0f) center.y = groundY - radius; // yerdeki pozlar: top zemine oturur
            // Atkı ve bant uçları dönüşün arkasında (solda) kalır; dönmez, dalgalanır.
            DrawScarfTail(c, center + new Vector2(-radius * 0.55f, -radius * 0.25f), phase, 0.85f);
            DrawHeadbandTails(c, center + new Vector2(-radius * 0.75f, -radius * 0.75f), phase, 0.7f);

            c.Circle(center, radius, Navy);
            Vector2 P(float x, float y) => center + Rot(new Vector2(x, y) * radius, angle);
            // Dönüşü gösteren parçalar: yüz, bant, dizler, ayakkabı.
            c.Circle(P(0.35f, -0.35f), radius * 0.42f, Skin);
            c.Capsule(P(-0.15f, -0.7f), P(0.75f, -0.15f), radius * 0.1f, Orange);
            c.Circle(P(0.45f, 0.45f), radius * 0.32f, NavyDark);
            c.Capsule(P(0.15f, 0.7f), P(0.45f, 0.68f), radius * 0.12f, Orange);
            c.Digit(index, center, radius * 0.06f, angle, White);
        }

        static void DrawDead(PixelCanvas c, int index)
        {
            float ground = SpriteFrameStandard.GroundY;
            DrawScarfTail(c, new Vector2(330f, ground - 70f), 0.3f * index, 0.7f);
            c.Capsule(new Vector2(250f, ground - 40f - 6f * index), new Vector2(470f, ground - 40f), 40f, Navy);
            c.Capsule(new Vector2(470f, ground - 22f), new Vector2(560f, ground - 18f), 18f, Orange);
            DrawHead(c, new Vector2(200f, ground - 100f), -70f + 6f * index, 0.75f);
            c.Digit(index, new Vector2(360f, ground - 40f), 5f, 0f, White);
        }

        static void DrawHead(PixelCanvas c, Vector2 center, float angle, float scale = 1f)
        {
            Vector2 P(float x, float y) => center + Rot(new Vector2(x, y) * scale, angle);
            // Sivri saç: birkaç üçgen.
            for (int i = 0; i < 5; i++)
            {
                float a = -150f + 30f * i;
                c.Polygon(NavyDark, P(0f, 0f), P(130f * Mathf.Cos((a - 10f) * Mathf.Deg2Rad), 130f * Mathf.Sin((a - 10f) * Mathf.Deg2Rad)),
                    P(175f * Mathf.Cos(a * Mathf.Deg2Rad), 175f * Mathf.Sin(a * Mathf.Deg2Rad)),
                    P(130f * Mathf.Cos((a + 10f) * Mathf.Deg2Rad), 130f * Mathf.Sin((a + 10f) * Mathf.Deg2Rad)));
            }
            c.Circle(P(0f, 0f), 118f * scale, Navy);
            c.Circle(P(30f, 22f), 72f * scale, Skin);                     // yüz
           c.Capsule(P(-40f, 62f), P(90f, 58f), 34f * scale, NavyDark);  // maske
            c.Circle(P(55f, 15f), 16f * scale, White);                    // göz
            c.Circle(P(62f, 15f), 7f * scale, NavyDark);
            c.Capsule(P(-112f, -28f), P(112f, -42f), 17f * scale, Orange); // kafa bandı (sembol alanı boş)
        }

        static void DrawScarfTail(PixelCanvas c, Vector2 root, float phase, float scale = 1f)
        {
            // Geniş, uca doğru daralan kumaş; dalga kareye göre değişir (atkı karenin içinde çizilir).
            const int n = 14;
            var top = new Vector2[n];
            var bottom = new Vector2[n];
            float length = 290f * scale;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float x = root.x - length * u;
                float y = root.y + 25f * u + 22f * u * Mathf.Sin((u * 2.2f - phase) * Mathf.PI * 2f);
                float half = Mathf.Lerp(32f, 9f, u) * scale;
                top[i] = new Vector2(x, y - half);
                bottom[i] = new Vector2(x, y + half);
            }
            var poly = new Vector2[n * 2];
            for (int i = 0; i < n; i++) { poly[i] = top[i]; poly[n * 2 - 1 - i] = bottom[i]; }
            c.Polygon(OrangeDark, poly);
            for (int i = 0; i < n; i++) { poly[i] = top[i] + new Vector2(0f, 3f); poly[n * 2 - 1 - i] = Vector2.Lerp(top[i], bottom[i], 0.55f); }
            c.Polygon(Orange, poly);
        }

        static void DrawHeadbandTails(PixelCanvas c, Vector2 root, float phase, float scale = 1f)
        {
            for (int t = 0; t < 2; t++)
            {
                float off = t == 0 ? -12f : 14f;
                float w = 8f * Mathf.Sin((phase + t * 0.27f) * Mathf.PI * 2f);
                var a = root + new Vector2(0f, off) * scale;
                var tip = root + new Vector2(-95f + 10f * t, off + 18f * t + w) * scale;
                c.Polygon(Orange, a + new Vector2(0f, -9f) * scale, tip, a + new Vector2(0f, 9f) * scale);
            }
        }

        static Vector2 Rot(Vector2 v, float degrees)
        {
            // Ekran koordinatı (y aşağı): + açı = saat yönü.
            float r = degrees * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
            return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
        }

        // ------------------------------------------------------------------ Basit yumuşatmalı çizici

        sealed class PixelCanvas
        {
            const int SS = 3; // örnekleme (kenar yumuşatma)
            readonly int w, h;
            readonly float[] r, g, b, a;

            public PixelCanvas(int width, int height)
            {
                w = width; h = height;
                r = new float[w * h]; g = new float[w * h]; b = new float[w * h]; a = new float[w * h];
            }

            void Fill(Func<float, float, bool> inside, float x0, float y0, float x1, float y1, Color32 col)
            {
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(x0) - 1), iy0 = Mathf.Max(0, Mathf.FloorToInt(y0) - 1);
                int ix1 = Mathf.Min(w - 1, Mathf.CeilToInt(x1) + 1), iy1 = Mathf.Min(h - 1, Mathf.CeilToInt(y1) + 1);
                float cr = col.r / 255f, cg = col.g / 255f, cb = col.b / 255f;
                for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < SS; sy++)
                    for (int sx = 0; sx < SS; sx++)
                        if (inside(x + (sx + 0.5f) / SS, y + (sy + 0.5f) / SS)) hit++;
                    if (hit == 0) continue;
                    float cov = hit / (float)(SS * SS);
                    int i = y * w + x;
                    float k = 1f - cov;
                    r[i] = cr * cov + r[i] * k; g[i] = cg * cov + g[i] * k; b[i] = cb * cov + b[i] * k; a[i] = cov + a[i] * k;
                }
            }

            public void Circle(Vector2 c, float rad, Color32 col) =>
                Fill((x, y) => (x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) <= rad * rad, c.x - rad, c.y - rad, c.x + rad, c.y + rad, col);

            public void Capsule(Vector2 p, Vector2 q, float rad, Color32 col)
            {
                var d = q - p; float len2 = Mathf.Max(1e-6f, d.sqrMagnitude);
                Fill((x, y) =>
                {
                    float t = Mathf.Clamp01(((x - p.x) * d.x + (y - p.y) * d.y) / len2);
                    float dx = x - (p.x + d.x * t), dy = y - (p.y + d.y * t);
                    return dx * dx + dy * dy <= rad * rad;
                }, Mathf.Min(p.x, q.x) - rad, Mathf.Min(p.y, q.y) - rad, Mathf.Max(p.x, q.x) + rad, Mathf.Max(p.y, q.y) + rad, col);
            }

            public void Rect(float x, float y, float rw, float rh, Color32 col)
            {
                if (rw <= 0f || rh <= 0f) return;
                Fill((px, py) => px >= x && px <= x + rw && py >= y && py <= y + rh, x, y, x + rw, y + rh, col);
            }

            public void Polygon(Color32 col, params Vector2[] pts)
            {
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var p in pts) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
                Fill((x, y) =>
                {
                    bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                        if ((pts[i].y > y) != (pts[j].y > y) &&
                            x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                            inside = !inside;
                    return inside;
                }, x0, y0, x1, y1, col);
            }

            public void Arc(Vector2 c, float rad, float thick, float fromDeg, float toDeg, Color32 col)
            {
                Fill((x, y) =>
                {
                    float dx = x - c.x, dy = y - c.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - rad) > thick) return false;
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    for (int k = -1; k <= 1; k++)
                    {
                        float a2 = ang + 360f * k;
                        if (a2 >= fromDeg && a2 <= toDeg) return true;
                    }
                    return false;
                }, c.x - rad - thick, c.y - rad - thick, c.x + rad + thick, c.y + rad + thick, col);
            }

            static readonly string[] Font =
            {
                "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
                "111100111001111", "111100111101111", "111001010010010", "111101111101111", "111101111001111"
            };

            /// <summary>3×5 piksel rakam; hücre boyutu "cell", merkez etrafında açıyla.</summary>
            public void Digit(int value, Vector2 center, float cell, float angle, Color32 col)
            {
                string s = value.ToString();
                float totalW = (s.Length * 4 - 1) * cell;
                for (int n = 0; n < s.Length; n++)
                {
                    string glyph = Font[s[n] - '0'];
                    for (int gy = 0; gy < 5; gy++)
                    for (int gx = 0; gx < 3; gx++)
                    {
                        if (glyph[gy * 3 + gx] != '1') continue;
                        float lx = -totalW * 0.5f + (n * 4 + gx) * cell, ly = -2.5f * cell + gy * cell;
                        var p0 = center + Rot(new Vector2(lx, ly), angle);
                        var p1 = center + Rot(new Vector2(lx + cell, ly), angle);
                        var p2 = center + Rot(new Vector2(lx + cell, ly + cell), angle);
                        var p3 = center + Rot(new Vector2(lx, ly + cell), angle);
                        Polygon(col, p0, p1, p2, p3);
                    }
                }
            }

            public byte[] EncodePng()
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float al = a[i];
                    // Unity dokuları alttan başlar: satırı çevir.
                    int o = (h - 1 - y) * w + x;
                    if (al <= 0f) { px[o] = new Color32(0, 0, 0, 0); continue; }
                    px[o] = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(r[i] / al) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(g[i] / al) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(b[i] / al) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(al) * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply();
                var bytes = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);
                return bytes;
            }
        }
    }
}
