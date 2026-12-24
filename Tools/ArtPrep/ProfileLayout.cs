// KOJI KAZE — profil rig yerleşimi (R2). ProfilePsdBuilder.cs ile birlikte derlenir.
// Parça sayfasındaki 22 bileşeni adlandırır, bilek ve ayak bileğini keser, parçaları döndürmeden nötr poz şablonuna yerleştirir.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

public static class Layout
{
    public const int CanvasW = 700, CanvasH = 760;
    public const double TemplateScale = 0.617;   // poz → parça ölçeği (saç genişliği 315 ≈ 319 px)
    public const int TemplateX = -100, TemplateY = 40;
    /// <summary>Ayakkabı tabanının alt satırı (tuval px, y aşağı). Rig pivotu bu satırdadır.</summary>
    public const int Ground = 664;

    // Parça sayfasındaki bileşen sırası (Components, alfa > 0, 8 komşuluk) → katman adı. null = kullanılmaz.
    static readonly string[] SheetNames =
    {
        "Hair", "Hair_Back", "Head", "BandTails", null /*tek uç (üst)*/, "Headband", null /*tek uç (alt)*/,
        "Scarf_Wrap", "Torso", null /*düğümlü uç çifti, kopya*/, "UpperArm_L", "UpperArm_R", "Scabbard", "Belt",
        "Forearm_R+Hand_R", "Forearm_L+Hand_L", null /*yatay pantolon*/, null /*yatay pantolon*/,
        "Thigh_R", "Thigh_L", "Shin_R+Foot_R", "Shin_L+Foot_L"
    };

    // Arkadan öne çizim sırası.
    static readonly string[] Order =
    {
        "BandTails", "Hand_L", "Forearm_L", "UpperArm_L", "Foot_L", "Shin_L", "Thigh_L", "Scabbard", "Hair_Back",
        "Torso", "Belt", "Foot_R", "Shin_R", "Thigh_R", "Head", "Hair", "Headband",
        "Hand_R", "Forearm_R", "UpperArm_R", "Scarf_Wrap"
    };

    public const double EndScaleRatio = 1.35;

    public static readonly StringBuilder Log = new StringBuilder();

    public static Dictionary<string, Part> Cut(string sheetPath)
    {
        var sheet = Img.Load(sheetPath);
        var comps = Builder.Components(sheet, 300);
        if (comps.Count != SheetNames.Length)
            throw new InvalidOperationException("Beklenen " + SheetNames.Length + " parça, bulunan " + comps.Count);
        var parts = new Dictionary<string, Part>();
        for (int i = 0; i < comps.Count; i++)
        {
            if (SheetNames[i] == null) { Log.AppendLine("kullanılmadı: " + comps[i]); continue; }
            comps[i].Name = SheetNames[i];
            parts[SheetNames[i]] = comps[i];
        }

        foreach (var side in new[] { "R", "L" })
        {
            // Bilek: ön kol çapraz (sol üst → sağ alt). Eksen boyunca, eksenin ileri yarısındaki ilk ten pikseli yumruğun başıdır.
            var arm = parts["Forearm_" + side + "+Hand_" + side];
            parts.Remove(arm.Name);
            double ax = 0.78, ay = 0.62;
            double full = arm.Image.W * ax + arm.Image.H * ay;
            double cut = FirstMatch(arm, ax, ay, full * 0.45, Builder.Skin);
            var a = Builder.Cut(arm, 0, cut / ay, ax, ay, "Forearm_" + side, "Hand_" + side);
            parts[a[0].Name] = a[0];
            parts[a[1].Name] = a[1];
            Log.AppendLine(string.Format("bilek {0}: eksen ({1},{2}) kesim {3:F1} → {4} | {5}", side, ax, ay, cut, a[0], a[1]));

            // Ayak bileği: baldır dik. Sargının (açık gri) üst %70'teki en alt satırının altı ayakkabıdır.
            var leg = parts["Shin_" + side + "+Foot_" + side];
            parts.Remove(leg.Name);
            int wrapBottom = LastWrapRow(leg, 0.70);
            var l = Builder.Cut(leg, 0, wrapBottom + 1, 0, 1, "Shin_" + side, "Foot_" + side);
            parts[l[0].Name] = l[0];
            parts[l[1].Name] = l[1];
            Log.AppendLine(string.Format("ayak bileği {0}: kesim satırı {1} → {2} | {3}", side, wrapBottom + 1, l[0], l[1]));
        }
        return parts;
    }

    static double FirstMatch(Part p, double ax, double ay, double from, Func<int, int, int, bool> match)
    {
        double best = double.MaxValue;
        for (int y = 0; y < p.Image.H; y++)
        for (int x = 0; x < p.Image.W; x++)
        {
            int o = (y * p.Image.W + x) * 4;
            if (p.Image.P[o + 3] < 250) continue;
            double v = x * ax + y * ay;
            if (v < from) continue;
            if (match(p.Image.P[o + 2], p.Image.P[o + 1], p.Image.P[o]) && v < best) best = v;
        }
        return best;
    }

    static int LastWrapRow(Part p, double limit)
    {
        int last = -1;
        int maxRow = (int)(p.Image.H * limit);
        for (int y = 0; y < maxRow; y++)
        {
            int count = 0;
            for (int x = 0; x < p.Image.W; x++)
            {
                int o = (y * p.Image.W + x) * 4;
                if (p.Image.P[o + 3] < 250) continue;
                if (Builder.Wrap(p.Image.P[o + 2], p.Image.P[o + 1], p.Image.P[o])) count++;
            }
            if (count >= 6) last = y;
        }
        return last;
    }

    /// <summary>Yalnızca küçültme (factor ≤ 1). Uzuvlar poz oranına uydurulurken kullanılır.</summary>
    public static Part Shrink(Part p, double factor)
    {
        if (factor >= 0.999) return p;
        if (factor > 1) throw new ArgumentException("Büyütme yapılmaz.");
        var img = Builder.Downscale(p.Image, factor);
        return new Part { Name = p.Name, Image = img, SrcX = p.SrcX, SrcY = p.SrcY };
    }

    /// <summary>Eklem noktası (parçanın kendi içinde) ve tuvaldeki hedefi.</summary>
    struct Pin { public double px, py, cx, cy; public Pin(double a, double b, double c, double d) { px = a; py = b; cx = c; cy = d; } }

    public static List<Part> Place(Dictionary<string, Part> src, double limbScale)
    {
        var parts = new Dictionary<string, Part>();
        foreach (var kv in src)
        {
            bool end = kv.Key.StartsWith("Hand") || kv.Key.StartsWith("Foot");
            bool limb = end || kv.Key.StartsWith("UpperArm") || kv.Key.StartsWith("Forearm") ||
                        kv.Key.StartsWith("Thigh") || kv.Key.StartsWith("Shin");
            // Sayfada yumruk ve ayakkabı uzuvlara göre küçük çizilmiş: pozdaki boyuta yaklaşmak için daha az küçültülür.
            double f = end ? Math.Min(1.0, limbScale * EndScaleRatio) : limbScale;
            parts[kv.Key] = limb ? Shrink(kv.Value, f) : kv.Value;
        }
        double s = limbScale;

        // Gövde ve baş: şablondaki işaretlere göre (tuval px, sol üst başlangıç).
        Put(parts["Hair"], 213, 40);
        Put(parts["Hair_Back"], 222, 62);
        Put(parts["Head"], 319, 131);
        Put(parts["Headband"], 300, 150);
        Put(parts["BandTails"], 70, 207);
        Put(parts["Scarf_Wrap"], 330, 300);
        Put(parts["Torso"], 330, 320);
        Put(parts["Belt"], 330, 403);
        Put(parts["Scabbard"], 245, 324);

        // Kollar: omuz → dirsek → bilek zinciri, döndürmeden. Üst kolun üst ortası omuzdadır.
        Chain(parts, "R", 424, 342, s);
        Chain(parts, "L", 366, 342, s);

        // Bacaklar: kalça → diz → ayak bileği; ayakkabı tabanı zemin çizgisinde.
        Leg(parts, "R", 430, 470, s);
        Leg(parts, "L", 380, 470, s);

        var ordered = new List<Part>();
        foreach (var n in Order) ordered.Add(parts[n]);
        return ordered;
    }

    static void Put(Part p, int x, int y) { p.X = x; p.Y = y; }

    static void Chain(Dictionary<string, Part> parts, string side, int shoulderX, int shoulderY, double s)
    {
        var upper = parts["UpperArm_" + side];
        var fore = parts["Forearm_" + side];
        var hand = parts["Hand_" + side];
        upper.X = shoulderX - upper.Image.W / 2;
        upper.Y = shoulderY - (int)(10 * s);
        // Dirsek: üst kolun alt ortası; ön kolun sol üst yuvarlak ucu oraya gelir.
        int elbowX = shoulderX, elbowY = upper.Y + upper.Image.H - (int)(14 * s);
        fore.X = elbowX - (int)(14 * s);
        fore.Y = elbowY - (int)(14 * s);
        // El: kesildiği yerde, ön kolla aynı kaynak hizasında kalır.
        hand.X = fore.X + (int)Math.Round((hand.SrcX - fore.SrcX) * s);
        hand.Y = fore.Y + (int)Math.Round((hand.SrcY - fore.SrcY) * s);
    }

    static void Leg(Dictionary<string, Part> parts, string side, int hipX, int hipY, double s)
    {
        var thigh = parts["Thigh_" + side];
        var shin = parts["Shin_" + side];
        var foot = parts["Foot_" + side];
        thigh.X = hipX - thigh.Image.W / 2;
        thigh.Y = hipY - (int)(20 * s);
        int kneeY = thigh.Y + thigh.Image.H - (int)(30 * s);
        shin.X = hipX - shin.Image.W / 2;
        shin.Y = kneeY - (int)(20 * s);
        foot.X = shin.X + (int)Math.Round((foot.SrcX - shin.SrcX) * s);
        foot.Y = shin.Y + (int)Math.Round((foot.SrcY - shin.SrcY) * s);
        // Ayakkabı tabanı zemin çizgisine: bacak zinciri birlikte kaydırılır.
        int shift = Ground - (foot.Y + foot.Image.H);
        thigh.Y += shift; shin.Y += shift; foot.Y += shift;
    }

    public static void Preview(string posePath, List<Part> layers, string outPath)
    {
        var template = Builder.Downscale(Img.Load(posePath), TemplateScale);
        var side = Builder.Overlay(template, TemplateX, TemplateY, CanvasW, CanvasH, new List<Part>(), 1.0);
        var over = Builder.Overlay(template, TemplateX, TemplateY, CanvasW, CanvasH, layers, 0.25);
        var plain = Builder.Overlay(template, TemplateX, TemplateY, CanvasW, CanvasH, layers, 0.0);
        var sheet = new Img(CanvasW * 3, CanvasH);
        Blit(side, sheet, 0); Blit(over, sheet, CanvasW); Blit(plain, sheet, CanvasW * 2);
        sheet.Save(outPath);
    }

    static void Blit(Img src, Img dst, int ox)
    {
        for (int y = 0; y < src.H; y++)
            Buffer.BlockCopy(src.P, y * src.W * 4, dst.P, (y * dst.W + ox) * 4, src.W * 4);
    }
}
