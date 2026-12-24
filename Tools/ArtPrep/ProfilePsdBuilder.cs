// KOJI KAZE — profil rig PSD hazırlayıcı (R2). Unity dışı araçtır; Windows PowerShell Add-Type ile derlenir (C# 5).
// Yalnızca kesme, ayırma ve yerleştirme yapar: büyütme, keskinleştirme, döndürme veya AI ile tamamlama YOK.
// Kaynak görsellerin üzerine yazmaz. Kullanım: Tools/ArtPrep/build-profile-psd.ps1
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public sealed class Img
{
    public int W, H;
    public byte[] P; // BGRA

    public Img(int w, int h) { W = w; H = h; P = new byte[w * h * 4]; }

    public static Img Load(string path)
    {
        using (var b = new Bitmap(path))
        {
            var img = new Img(b.Width, b.Height);
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < b.Height; y++)
                Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), img.P, y * b.Width * 4, b.Width * 4);
            b.UnlockBits(d);
            return img;
        }
    }

    public void Save(string path)
    {
        using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < H; y++)
                Marshal.Copy(P, y * W * 4, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), W * 4);
            b.UnlockBits(d);
            b.Save(path, ImageFormat.Png);
        }
    }

    public byte A(int x, int y) { return P[(y * W + x) * 4 + 3]; }
}

public sealed class Part
{
    public string Name;
    public Img Image;
    public int SrcX, SrcY;  // kaynak sayfadaki sol üst köşe
    public int X, Y;        // tuvaldeki sol üst köşe
    public bool Hidden;
    public override string ToString()
    {
        return string.Format("{0}: {1}x{2} kaynak ({3},{4}) tuval ({5},{6})", Name, Image.W, Image.H, SrcX, SrcY, X, Y);
    }
}

public static class Builder
{
    /// <summary>Saydam olmayan (alfa > 0) bağlı bileşenleri bulur (8 komşuluk). Küçük kırıntılar elenir.</summary>
    public static List<Part> Components(Img src, int minArea)
    {
        int W = src.W, H = src.H;
        var lab = new int[W * H];
        var parts = new List<Part>();
        var stack = new Stack<int>();
        var pix = new List<int>();
        int n = 0;
        for (int i = 0; i < W * H; i++)
        {
            if (lab[i] != 0 || src.P[i * 4 + 3] == 0) continue;
            n++;
            pix.Clear();
            int minx = W, miny = H, maxx = 0, maxy = 0;
            stack.Push(i);
            lab[i] = n;
            while (stack.Count > 0)
            {
                int p = stack.Pop();
                pix.Add(p);
                int x = p % W, y = p / W;
                if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                    int q = ny * W + nx;
                    if (lab[q] == 0 && src.P[q * 4 + 3] != 0) { lab[q] = n; stack.Push(q); }
                }
            }
            if (pix.Count < minArea) continue;
            var img = new Img(maxx - minx + 1, maxy - miny + 1);
            foreach (int p in pix)
            {
                int x = p % W - minx, y = p / W - miny;
                Buffer.BlockCopy(src.P, p * 4, img.P, (y * img.W + x) * 4, 4);
            }
            parts.Add(new Part { Name = "#" + parts.Count, Image = img, SrcX = minx, SrcY = miny });
        }
        return parts;
    }

    /// <summary>Parçayı bir düz çizgiyle ikiye keser: (x - cx) * nx + (y - cy) * ny >= 0 olan pikseller "ileri" parçaya gider.
    /// Koordinatlar parçanın kendi içindedir. Kesilen kenar olduğu gibi kalır (tamamlama yapılmaz).</summary>
    public static Part[] Cut(Part p, double cx, double cy, double nx, double ny, string backName, string frontName)
    {
        var a = new Img(p.Image.W, p.Image.H);
        var b = new Img(p.Image.W, p.Image.H);
        for (int y = 0; y < p.Image.H; y++)
        for (int x = 0; x < p.Image.W; x++)
        {
            int o = (y * p.Image.W + x) * 4;
            if (p.Image.P[o + 3] == 0) continue;
            bool front = (x - cx) * nx + (y - cy) * ny >= 0;
            Buffer.BlockCopy(p.Image.P, o, front ? b.P : a.P, o, 4);
        }
        return new[] { Trim(a, p, backName), Trim(b, p, frontName) };
    }

    static Part Trim(Img img, Part source, string name)
    {
        int minx = img.W, miny = img.H, maxx = -1, maxy = -1;
        for (int y = 0; y < img.H; y++)
        for (int x = 0; x < img.W; x++)
            if (img.A(x, y) != 0) { if (x < minx) minx = x; if (x > maxx) maxx = x; if (y < miny) miny = y; if (y > maxy) maxy = y; }
        var t = new Img(maxx - minx + 1, maxy - miny + 1);
        for (int y = 0; y < t.H; y++)
            Buffer.BlockCopy(img.P, ((y + miny) * img.W + minx) * 4, t.P, y * t.W * 4, t.W * 4);
        return new Part { Name = name, Image = t, SrcX = source.SrcX + minx, SrcY = source.SrcY + miny };
    }

    /// <summary>Renk sınıfına uyan piksellerin bir eksen boyunca izdüşüm aralığı (kesim çizgisini bulmak için).</summary>
    public static double[] Projection(Part p, double ax, double ay, Func<int, int, int, bool> match)
    {
        double min = double.MaxValue, max = double.MinValue;
        int count = 0;
        for (int y = 0; y < p.Image.H; y++)
        for (int x = 0; x < p.Image.W; x++)
        {
            int o = (y * p.Image.W + x) * 4;
            if (p.Image.P[o + 3] < 250) continue;
            if (!match(p.Image.P[o + 2], p.Image.P[o + 1], p.Image.P[o])) continue;
            double v = x * ax + y * ay;
            if (v < min) min = v; if (v > max) max = v;
            count++;
        }
        return new[] { min, max, count };
    }

    public static bool Skin(int r, int g, int b) { return r > 200 && g > 140 && b > 100 && r - b > 40 && r - g < 90; }
    public static bool Wrap(int r, int g, int b) { return r > 150 && g > 150 && b > 150 && Math.Abs(r - b) < 40; }

    /// <summary>Katmanları sırayla (arkadan öne) üst üste bindirir (normal alfa karışımı).</summary>
    public static Img Compose(int w, int h, IList<Part> layers, Img background)
    {
        var c = new Img(w, h);
        if (background != null) Buffer.BlockCopy(background.P, 0, c.P, 0, Math.Min(background.P.Length, c.P.Length));
        foreach (var l in layers)
        {
            if (l.Hidden) continue;
            for (int y = 0; y < l.Image.H; y++)
            for (int x = 0; x < l.Image.W; x++)
            {
                int cx = l.X + x, cy = l.Y + y;
                if (cx < 0 || cy < 0 || cx >= w || cy >= h) continue;
                int s = (y * l.Image.W + x) * 4, d = (cy * w + cx) * 4;
                double sa = l.Image.P[s + 3] / 255.0;
                if (sa <= 0) continue;
                double da = c.P[d + 3] / 255.0;
                double oa = sa + da * (1 - sa);
                for (int k = 0; k < 3; k++)
                {
                    double v = (l.Image.P[s + k] * sa + c.P[d + k] * da * (1 - sa)) / oa;
                    c.P[d + k] = (byte)Math.Round(v);
                }
                c.P[d + 3] = (byte)Math.Round(oa * 255);
            }
        }
        return c;
    }

    /// <summary>Yalnızca şablon (kılavuz) için: poz görselini küçültür. Katmanlara hiçbir zaman uygulanmaz.</summary>
    public static Img Downscale(Img src, double factor)
    {
        int w = (int)Math.Round(src.W * factor), h = (int)Math.Round(src.H * factor);
        string tmpIn = Path.GetTempFileName() + ".png", tmpOut = Path.GetTempFileName() + ".png";
        src.Save(tmpIn);
        using (var b = new Bitmap(tmpIn))
        using (var o = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(o))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            g.DrawImage(b, new Rectangle(0, 0, w, h));
            o.Save(tmpOut, ImageFormat.Png);
        }
        var r = Img.Load(tmpOut);
        File.Delete(tmpIn); File.Delete(tmpOut);
        return r;
    }

    /// <summary>Şablonu soluk gösterir ve üstüne katmanları çizer (yerleşim kontrolü).</summary>
    public static Img Overlay(Img template, int tx, int ty, int w, int h, IList<Part> layers, double templateAlpha)
    {
        var bg = new Img(w, h);
        for (int i = 0; i < w * h; i++) { bg.P[i * 4] = 235; bg.P[i * 4 + 1] = 240; bg.P[i * 4 + 2] = 235; bg.P[i * 4 + 3] = 255; }
        var t = new Part { Name = "_t", Image = Fade(template, templateAlpha), X = tx, Y = ty };
        var all = new List<Part> { t };
        all.AddRange(layers);
        return Compose(w, h, all, bg);
    }

    static Img Fade(Img src, double alpha)
    {
        var r = new Img(src.W, src.H);
        Buffer.BlockCopy(src.P, 0, r.P, 0, src.P.Length);
        for (int i = 0; i < r.W * r.H; i++) r.P[i * 4 + 3] = (byte)(r.P[i * 4 + 3] * alpha);
        return r;
    }

    // ---------------------------------------------------------------- PSD yazıcı (8 bit RGB + alfa, RAW kanal verisi)

    public static void WritePsd(string path, int w, int h, IList<Part> layers)
    {
        if (File.Exists(path)) throw new IOException("Var olan dosyanın üzerine yazılmaz: " + path);
        var composite = Compose(w, h, layers, null);
        using (var fs = new FileStream(path, FileMode.CreateNew))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write(Encoding.ASCII.GetBytes("8BPS"));
            U16(bw, 1); bw.Write(new byte[6]); U16(bw, 4); U32(bw, (uint)h); U32(bw, (uint)w); U16(bw, 8); U16(bw, 3);
            U32(bw, 0); // renk modu verisi
            U32(bw, 0); // görüntü kaynakları

            var layerInfo = new MemoryStream();
            var li = new BinaryWriter(layerInfo);
            I16(li, (short)-layers.Count); // negatif: ilk alfa kanalı birleşik görüntünün saydamlığıdır
            var channelData = new List<byte[][]>();
            foreach (var l in layers)
            {
                int top = l.Y, left = l.X, bottom = l.Y + l.Image.H, right = l.X + l.Image.W;
                I32(li, top); I32(li, left); I32(li, bottom); I32(li, right);
                U16(li, 4);
                var ch = Channels(l.Image);
                channelData.Add(ch);
                short[] ids = { -1, 0, 1, 2 };
                for (int c = 0; c < 4; c++) { I16(li, ids[c]); U32(li, (uint)(2 + ch[c].Length)); }
                li.Write(Encoding.ASCII.GetBytes("8BIMnorm"));
                li.Write((byte)255); li.Write((byte)0);
                li.Write((byte)(l.Hidden ? 2 : 0)); li.Write((byte)0);
                var extra = new MemoryStream();
                var ex = new BinaryWriter(extra);
                U32(ex, 0); // maske
                U32(ex, 0); // karışım aralıkları
                PascalName(ex, l.Name);
                // Unicode ad (luni)
                ex.Write(Encoding.ASCII.GetBytes("8BIMluni"));
                var uni = Encoding.BigEndianUnicode.GetBytes(l.Name);
                int len = 4 + uni.Length; int pad = len % 2;
                U32(ex, (uint)(len + pad)); U32(ex, (uint)l.Name.Length); ex.Write(uni); if (pad == 1) ex.Write((byte)0);
                U32(li, (uint)extra.Length);
                li.Write(extra.ToArray());
            }
            foreach (var ch in channelData)
                foreach (var c in ch) { U16(li, 0); li.Write(c); }
            if (layerInfo.Length % 2 == 1) li.Write((byte)0);

            U32(bw, (uint)(4 + layerInfo.Length + 4)); // katman ve maske bölümü
            U32(bw, (uint)layerInfo.Length);
            bw.Write(layerInfo.ToArray());
            U32(bw, 0); // genel katman maskesi

            // Birleşik görüntü: RAW, R G B A düzlemleri
            U16(bw, 0);
            int[] order = { 2, 1, 0, 3 };
            foreach (int k in order)
                for (int i = 0; i < w * h; i++) bw.Write(composite.P[i * 4 + k]);
        }
    }

    static byte[][] Channels(Img img)
    {
        int n = img.W * img.H;
        var r = new byte[4][];
        int[] map = { 3, 2, 1, 0 }; // A, R, G, B ← BGRA
        for (int c = 0; c < 4; c++)
        {
            r[c] = new byte[n];
            for (int i = 0; i < n; i++) r[c][i] = img.P[i * 4 + map[c]];
        }
        return r;
    }

    static void PascalName(BinaryWriter w, string name)
    {
        var b = Encoding.ASCII.GetBytes(name);
        int total = 1 + b.Length; int pad = (4 - total % 4) % 4;
        w.Write((byte)b.Length); w.Write(b); w.Write(new byte[pad]);
    }

    static void U16(BinaryWriter w, int v) { w.Write((byte)(v >> 8)); w.Write((byte)v); }
    static void I16(BinaryWriter w, short v) { U16(w, (ushort)v); }
    static void U32(BinaryWriter w, uint v) { w.Write((byte)(v >> 24)); w.Write((byte)(v >> 16)); w.Write((byte)(v >> 8)); w.Write((byte)v); }
    static void I32(BinaryWriter w, int v) { U32(w, (uint)v); }

    public static string Sha256(string path)
    {
        using (var s = System.Security.Cryptography.SHA256.Create())
        using (var f = File.OpenRead(path))
            return BitConverter.ToString(s.ComputeHash(f)).Replace("-", "").Substring(0, 16);
    }
}
