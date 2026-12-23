using System;
using UnityEngine;

namespace KojiKaze.Presentation.SpriteFrames
{
    /// <summary>Bir sprite klibinin zaman türü (ART_PIPELINE.md §11.3).</summary>
    public enum SpriteClipTiming
    {
        /// <summary>Döngü; hız bir Animator parametresiyle ölçeklenir (Run, RollActive) veya sabittir.</summary>
        Loop,
        /// <summary>Oyundaki ilerleme (0..1) ile sürülür (Land, Flip, RollStart, RollEnd).</summary>
        Progress,
        /// <summary>Bir kez oynar ve son karede kalır (Slash, Dead).</summary>
        Hold
    }

    /// <summary>Bir sprite klibinin tanımı: ad, kare klasörü, kare sayısı ve zamanlama.</summary>
    public sealed class SpriteClipSpec
    {
        public string Name;
        /// <summary>Karelerin alındığı klasör adı (RollDrop, RollActive karelerini kullanır).</summary>
        public string FrameFolder;
        public int Frames;
        public SpriteClipTiming Timing;
        /// <summary>Loop/Hold kliplerinde saniyedeki kare sayısı (hız parametresi yoksa).</summary>
        public float Fps;
        /// <summary>Loop kliplerinde hız parametresi (boşsa sabit hız). Klip uzunluğu 1 sn = 1 döngü.</summary>
        public string SpeedParameter;
        /// <summary>Alt durum makinesi (Jump, GroundRoll) veya boş (kök).</summary>
        public string Group;
        /// <summary>Atlas grubu (§11.6).</summary>
        public string Atlas;
        /// <summary>Ayak tabanı zemin çizgisine basmalı mı (hizalama kontrolü).</summary>
        public bool GroundContact;

        /// <summary>Karelerin normalleştirilmiş başlangıç zamanları (0..1).</summary>
        public float[] KeyTimes() => Name == "Flip" ? SpriteFrameMath.EaseInOutKeyTimes(Frames) : SpriteFrameMath.UniformKeyTimes(Frames);

        /// <summary>Klip uzunluğu (sn).</summary>
        public float Length => Timing == SpriteClipTiming.Progress || !string.IsNullOrEmpty(SpeedParameter) ? 1f : Frames / Fps;
    }

    /// <summary>
    /// Kare kare animasyonun ortak standardı (ART_PIPELINE.md §11). Bütün kareler aynı tuval, pivot ve ölçeği kullanır.
    /// Koordinatlar Unity karesinde, piksel, sol üst başlangıçlı (y aşağı) verilir; pivot ayrıca Unity'nin sol alt
    /// başlangıçlı biçiminde de verilir.
    /// </summary>
    public static class SpriteFrameStandard
    {
        public const int CanvasWidth = 656;
        public const int CanvasHeight = 600;
        public const float PixelsPerUnit = 282.5f;

        /// <summary>Zemin çizgisi (üstten piksel). Ayak tabanı bu çizgiye basar.</summary>
        public const int GroundY = 590;
        /// <summary>Karakter pivotu (ayak ortası), x (soldan piksel).</summary>
        public const int PivotX = 405;

        /// <summary>Unity sprite pivotu (sol alttan piksel).</summary>
        public static Vector2 PivotPixels => new Vector2(PivotX, CanvasHeight - GroundY);
        /// <summary>Unity sprite pivotu (normalleştirilmiş).</summary>
        public static Vector2 PivotNormalized => new Vector2(PivotX / (float)CanvasWidth, (CanvasHeight - GroundY) / (float)CanvasHeight);

        /// <summary>Flip görsel dönüş merkezi (üstten piksel): ayaktaki çarpışma kutusunun merkezi.</summary>
        public static Vector2 FlipCenter(float bodyHeight) => new Vector2(PivotX, GroundY - bodyHeight * 0.5f * PixelsPerUnit);
        /// <summary>GroundRoll görsel dönüş merkezi (üstten piksel): yerde takla kutusunun merkezi.</summary>
        public static Vector2 RollCenter(float rollHeight) => new Vector2(PivotX, GroundY - rollHeight * 0.5f * PixelsPerUnit);

        public const string FramePrefixPlaceholder = "KojiPH_";

        /// <summary>Kare dosya adı: &lt;önek&gt;&lt;Klip&gt;_&lt;NN&gt; (ör. KojiPH_Run_03).</summary>
        public static string FrameName(string prefix, string folder, int index) => $"{prefix}{folder}_{index:00}";

        public const string RunRateParameter = "RunRate";
        public const string RollRateParameter = "RollRate";

        /// <summary>Klip listesi (§11.3, §11.6). Kare sayıları başlangıç önerisidir.</summary>
        public static readonly SpriteClipSpec[] Clips =
        {
            new SpriteClipSpec { Name = "Run", FrameFolder = "Run", Frames = 8, Timing = SpriteClipTiming.Loop, SpeedParameter = RunRateParameter, Atlas = "Run", GroundContact = true },
            new SpriteClipSpec { Name = "Land", FrameFolder = "Land", Frames = 3, Timing = SpriteClipTiming.Progress, Atlas = "Air", GroundContact = true },
            new SpriteClipSpec { Name = "Rise", FrameFolder = "Rise", Frames = 2, Timing = SpriteClipTiming.Loop, Fps = 8f, Group = "Jump", Atlas = "Air" },
            new SpriteClipSpec { Name = "Apex", FrameFolder = "Apex", Frames = 2, Timing = SpriteClipTiming.Loop, Fps = 8f, Group = "Jump", Atlas = "Air" },
            new SpriteClipSpec { Name = "Fall", FrameFolder = "Fall", Frames = 2, Timing = SpriteClipTiming.Loop, Fps = 8f, Group = "Jump", Atlas = "Air" },
            new SpriteClipSpec { Name = "Flip", FrameFolder = "Flip", Frames = 8, Timing = SpriteClipTiming.Progress, Atlas = "Flip" },
            new SpriteClipSpec { Name = "RollStart", FrameFolder = "RollStart", Frames = 2, Timing = SpriteClipTiming.Progress, Group = "GroundRoll", Atlas = "RollMisc", GroundContact = true },
            new SpriteClipSpec { Name = "RollActive", FrameFolder = "RollActive", Frames = 8, Timing = SpriteClipTiming.Loop, SpeedParameter = RollRateParameter, Group = "GroundRoll", Atlas = "RollActive", GroundContact = true },
            new SpriteClipSpec { Name = "RollEnd", FrameFolder = "RollEnd", Frames = 2, Timing = SpriteClipTiming.Progress, Group = "GroundRoll", Atlas = "RollMisc", GroundContact = true },
            new SpriteClipSpec { Name = "RollDrop", FrameFolder = "RollActive", Frames = 8, Timing = SpriteClipTiming.Loop, SpeedParameter = RollRateParameter, Group = "GroundRoll", Atlas = "RollActive", GroundContact = true },
            new SpriteClipSpec { Name = "Slash", FrameFolder = "Slash", Frames = 6, Timing = SpriteClipTiming.Hold, Fps = 18f, Atlas = "Slash", GroundContact = true },
            new SpriteClipSpec { Name = "Dead", FrameFolder = "Dead", Frames = 2, Timing = SpriteClipTiming.Hold, Fps = 6f, Atlas = "RollMisc", GroundContact = true },
        };

        public static SpriteClipSpec Find(string name) => Array.Find(Clips, c => c.Name == name);
    }

    /// <summary>Kare seçimi ve zamanlama hesapları (saf C#, test edilebilir).</summary>
    public static class SpriteFrameMath
    {
        /// <summary>Eski kod dönüşündeki ease-in-out: 3t² − 2t³.</summary>
        public static float EaseInOut(float t) => t * t * (3f - 2f * t);

        public static float[] UniformKeyTimes(int frames)
        {
            var t = new float[frames];
            for (int k = 0; k < frames; k++) t[k] = k / (float)frames;
            return t;
        }

        /// <summary>Eşit açılı kareler için başlangıç zamanları: EaseInOut(t_k) = k / n.</summary>
        public static float[] EaseInOutKeyTimes(int frames)
        {
            var t = new float[frames];
            for (int k = 0; k < frames; k++)
            {
                float target = k / (float)frames, lo = 0f, hi = 1f;
                for (int i = 0; i < 40; i++)
                {
                    float m = (lo + hi) * 0.5f;
                    if (EaseInOut(m) < target) lo = m; else hi = m;
                }
                t[k] = k == 0 ? 0f : (lo + hi) * 0.5f;
            }
            return t;
        }

        /// <summary>İlerlemeye (0..1) göre gösterilecek kare: başlangıç zamanı ilerlemeyi aşmayan son kare.</summary>
        public static int IndexAt(float[] keyTimes, float progress)
        {
            int index = 0;
            for (int k = 1; k < keyTimes.Length; k++)
                if (progress >= keyTimes[k]) index = k;
            return index;
        }

        /// <summary>Döngüde normalleştirilmiş zamana göre kare.</summary>
        public static int LoopIndexAt(int frames, float normalizedTime)
        {
            float f = normalizedTime - Mathf.Floor(normalizedTime);
            return Mathf.Clamp(Mathf.FloorToInt(f * frames), 0, frames - 1);
        }

        /// <summary>Yerde takla döngü hızı (tur/sn): kat edilen mesafe = topun çevresi (π × yükseklik).</summary>
        public static float RollRate(float runSpeed, float rollHeight) => runSpeed / (Mathf.PI * rollHeight);

        /// <summary>"KojiPH_Run_03" → 3; uyumsuz adda −1.</summary>
        public static int FrameIndexFromName(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return -1;
            int u = spriteName.LastIndexOf('_');
            return u >= 0 && int.TryParse(spriteName.Substring(u + 1), out int i) ? i : -1;
        }

        /// <summary>"KojiPH_Run_03" → "Run".</summary>
        public static string FolderFromName(string spriteName, string prefix)
        {
            if (string.IsNullOrEmpty(spriteName) || !spriteName.StartsWith(prefix)) return null;
            int u = spriteName.LastIndexOf('_');
            return u > prefix.Length ? spriteName.Substring(prefix.Length, u - prefix.Length) : null;
        }
    }
}
