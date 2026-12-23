using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KojiKaze.Presentation;
using KojiKaze.Presentation.SpriteFrames;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// G3: gerçek Koji Run kareleri. Yalnızca Run gerçek karelerle değişir; diğer klipler G2 yer tutucularını kullanır.
    /// G2 dosyalarına (yer tutucu kareler, klipler, atlaslar, G2 test sahnesi) dokunmaz; Game.unity yalnızca kopyalanır.
    /// Gerçek kareler yoksa hiçbir şey üretmez; beklenen dosya adlarını raporlar.
    ///
    /// Kare kaynağı (öncelik sırasıyla):
    ///  1) Ana tuval: ArtSource/Koji/Frames/Run/Koji_Run_00..07.png (1312 × 1199) → araç %50 dışa aktarır.
    ///  2) Hazır Unity karesi: Assets/Art/Characters/Koji/Frames/Run/Koji_Run_00..07.png (656 × 600).
    /// Menü: KOJI KAZE > Frame-by-Frame (G3) > …
    /// </summary>
    public static class G3RealRunSetup
    {
        public const string RealPrefix = "Koji_";
        public const string MasterRoot = "ArtSource/Koji/Frames";
        public const string RealFrameRoot = "Assets/Art/Characters/Koji/Frames";
        public const string ClipFolder = "Assets/Animation/Koji/Sprite";
        public const string ControllerPath = ClipFolder + "/KojiSprite.controller";
        public const string AtlasFolder = "Assets/Art/Characters/Koji/Atlases";
        public const string AtlasPrefix = "KojiAtlas_";
        public const string TestScenePath = "Assets/Scenes/Tests/FrameByFrameG3.unity";
        public const string TestSceneName = "FrameByFrameG3";
        public const string ApkPath = "Builds/Android/KojiKaze-G3-Run.apk";
        public const string ReportFolder = "Logs/G3";
        public const string CheckFolder = "ArtSource/Koji/Checks/Frames/Run";

        /// <summary>G3 kapsamı: yalnızca Run gerçek karelerle değişir (karar 5).</summary>
        public static readonly string[] RealClips = { "Run" };

        public static FrameSet MasterFrames => new FrameSet(MasterRoot, RealPrefix);
        public static FrameSet RealFrames => new FrameSet(RealFrameRoot, RealPrefix);
        public static FrameSet PlaceholderFrames => new FrameSet(PlaceholderFrameGenerator.FrameRoot, SpriteFrameStandard.FramePrefixPlaceholder);

        static IEnumerable<SpriteClipSpec> RealSpecs => SpriteFrameStandard.Clips.Where(c => RealClips.Contains(c.Name));
        static IEnumerable<string> RealGroups => RealSpecs.Select(c => c.Atlas).Distinct();

        /// <summary>Klasör → kare kümesi: G3 kapsamındaki klipler gerçek, diğerleri yer tutucu.</summary>
        public static FrameSet SourceFor(string frameFolder)
        {
            var spec = SpriteFrameStandard.Clips.First(c => c.FrameFolder == frameFolder);
            return RealGroups.Contains(spec.Atlas) ? RealFrames : PlaceholderFrames;
        }

        public static List<SpriteAtlasBuilder.AtlasTarget> AtlasTargets() =>
            SpriteAtlasBuilder.Groups.Select(g => RealGroups.Contains(g)
                ? new SpriteAtlasBuilder.AtlasTarget { Group = g, Path = SpriteAtlasBuilder.AtlasPath(AtlasFolder, AtlasPrefix, g), Frames = RealFrames }
                : new SpriteAtlasBuilder.AtlasTarget { Group = g, Path = SpriteAtlasBuilder.AtlasPath(G2FrameTestSetup.AtlasFolder, g), Frames = PlaceholderFrames })
                .ToList();

        // ------------------------------------------------------------------ Ön kontrol

        public sealed class Preflight
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Info = new List<string>();
            /// <summary>"master", "unity" veya null (kare yok).</summary>
            public string Source;
            public List<FrameRegistrationChecker.FrameInfo> Frames = new List<FrameRegistrationChecker.FrameInfo>();
            public bool Ok => Errors.Count == 0;

            public string Format()
            {
                var sb = new StringBuilder();
                sb.AppendLine($"G3 ön kontrol: {(Ok ? "UYGUN" : "UYGUN DEĞİL")} (kaynak: {Source ?? "yok"})");
                foreach (var e in Errors) sb.AppendLine("  HATA: " + e);
                foreach (var w in Warnings) sb.AppendLine("  UYARI: " + w);
                foreach (var i in Info) sb.AppendLine("  " + i);
                return sb.ToString();
            }
        }

        /// <summary>Beklenen dosyalar (iki kaynak seçeneği için).</summary>
        public static IEnumerable<string> ExpectedFiles(FrameSet set) =>
            RealSpecs.SelectMany(s => Enumerable.Range(0, s.Frames).Select(k => set.FramePath(s.FrameFolder, k)));

        /// <summary>Hiçbir dosya yazmadan kaynak tespiti ve kare kontrolü.</summary>
        public static Preflight Check()
        {
            var p = new Preflight();

            // Yer tutucular (eksik klipler için) hazır mı?
            foreach (var spec in SpriteFrameStandard.Clips.Where(c => !RealClips.Contains(c.Name)))
                if (!PlaceholderFrames.HasAll(spec.FrameFolder, spec.Frames))
                    p.Errors.Add($"Yer tutucu {spec.FrameFolder} kareleri eksik; önce G2 kurulumu çalıştırılmalı.");
            foreach (var t in AtlasTargets().Where(t => t.Frames == null || t.Frames.Root == PlaceholderFrameGenerator.FrameRoot))
                if (!File.Exists(t.Path)) p.Errors.Add($"Yer tutucu atlas yok: {t.Path} (önce G2 kurulumu).");

            foreach (var spec in RealSpecs)
            {
                var masterMissing = MasterFrames.Missing(spec.FrameFolder, spec.Frames);
                var unityMissing = RealFrames.Missing(spec.FrameFolder, spec.Frames);
                if (masterMissing.Count == 0)
                {
                    p.Source = "master";
                    for (int k = 0; k < spec.Frames; k++)
                    {
                        var m = MasterFrameExporter.AnalyzeMaster(MasterFrames.FramePath(spec.FrameFolder, k));
                        string name = Path.GetFileName(m.Path);
                        if (!m.SizeOk) p.Errors.Add($"{name}: {m.Width}×{m.Height}; beklenen {MasterFrameExporter.MasterWidth}×{MasterFrameExporter.MasterHeight}.");
                        else if (m.LowestOpaqueRow < 0) p.Errors.Add($"{name}: boş kare.");
                        else if (spec.GroundContact && Mathf.Abs(m.LowestOpaqueRow - MasterFrameExporter.MasterSoleRow) > 2)
                            p.Errors.Add($"{name}: ayakkabının en alt pikseli y={m.LowestOpaqueRow}; beklenen {MasterFrameExporter.MasterSoleRow} (±2).");
                    }
                }
                else if (masterMissing.Count < spec.Frames)
                {
                    p.Errors.Add($"Ana tuval {spec.Name} kareleri eksik: {string.Join(", ", masterMissing.Select(Path.GetFileName))}.");
                }
                else if (unityMissing.Count == 0)
                {
                    p.Source = "unity";
                    p.Frames.AddRange(FrameRegistrationChecker.AnalyzeClip(RealFrames, spec));
                    CheckUnityFrames(p, spec, p.Frames);
                }
                else if (unityMissing.Count < spec.Frames)
                {
                    p.Errors.Add($"Unity {spec.Name} kareleri eksik: {string.Join(", ", unityMissing.Select(Path.GetFileName))}.");
                }
                else
                {
                    p.Errors.Add($"Gerçek {spec.Name} kareleri bulunamadı. Beklenen: {MasterFrames.FolderPath(spec.FrameFolder)}/" +
                                 $"{RealPrefix}{spec.FrameFolder}_00..{spec.Frames - 1:00}.png (1312×1199) veya " +
                                 $"{RealFrames.FolderPath(spec.FrameFolder)}/{RealPrefix}{spec.FrameFolder}_00..{spec.Frames - 1:00}.png (656×600).");
                }

                foreach (var root in new[] { MasterFrames.FolderPath(spec.FrameFolder), RealFrames.FolderPath(spec.FrameFolder) })
                {
                    if (!Directory.Exists(root)) continue;
                    var expected = new HashSet<string>(Enumerable.Range(0, spec.Frames)
                        .Select(k => SpriteFrameStandard.FrameName(RealPrefix, spec.FrameFolder, k) + ".png"));
                    foreach (var f in Directory.GetFiles(root, "*.png").Select(Path.GetFileName).Where(f => !expected.Contains(f)))
                        p.Warnings.Add($"{root}/{f}: beklenen adlarla eşleşmiyor, kullanılmayacak.");
                }
            }
            return p;
        }

        static void CheckUnityFrames(Preflight p, SpriteClipSpec spec, List<FrameRegistrationChecker.FrameInfo> frames)
        {
            foreach (var f in frames)
            {
                string name = Path.GetFileName(f.Path);
                if (f.Width != SpriteFrameStandard.CanvasWidth || f.Height != SpriteFrameStandard.CanvasHeight)
                    p.Errors.Add($"{name}: {f.Width}×{f.Height}; beklenen {SpriteFrameStandard.CanvasWidth}×{SpriteFrameStandard.CanvasHeight}.");
                if (f.Empty) { p.Errors.Add($"{name}: boş kare."); continue; }
                if (f.OpaqueCorner) p.Errors.Add($"{name}: arka plan şeffaf değil (köşe opak).");
                if (f.TouchesEdge) p.Errors.Add($"{name}: tuval kenarına değiyor (taşma).");
                if (spec.GroundContact && Mathf.Abs(f.SoleDeviation) > 1)
                    p.Errors.Add($"{name}: taban y={f.SoleY}, zemin {SpriteFrameStandard.GroundY} (sapma {f.SoleDeviation:+0;-0}, sınır ±1 px).");
                if (f.SoftEdgePixels == 0) p.Warnings.Add($"{name}: yarı saydam kenar pikseli yok (kenar yumuşatma kaybolmuş olabilir).");
                if (f.HaloPixels > 50) p.Warnings.Add($"{name}: {f.HaloPixels} açık renkli yarı saydam kenar pikseli (beyaz hale şüphesi).");
            }
            var valid = frames.Where(f => !f.Empty).ToList();
            if (valid.Count == 0) return;
            int topMin = valid.Min(f => f.Bounds.yMin), topMax = valid.Max(f => f.Bounds.yMin);
            int hMin = valid.Min(f => f.Bounds.height), hMax = valid.Max(f => f.Bounds.height);
            p.Info.Add($"{spec.Name}: üst sınır y {topMin}–{topMax} px, kutu yüksekliği {hMin}–{hMax} px, " +
                       $"genişlik {valid.Min(f => f.Bounds.width)}–{valid.Max(f => f.Bounds.width)} px (kareler arası değişim; gözle kontrol edilir).");
            if (topMin < 3) p.Warnings.Add($"{spec.Name}: saç üst kenara {topMin} px yakın.");
        }

        // ------------------------------------------------------------------ Kurulum

        [MenuItem("KOJI KAZE/Frame-by-Frame (G3)/Check Real Run Frames (no changes)")]
        public static void CheckFromMenu() => Debug.Log("[KOJI-G3]\n" + Check().Format());

        [MenuItem("KOJI KAZE/Frame-by-Frame (G3)/Import Real Run Frames and Build G3 Test Scene")]
        public static void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Run();
        }

        [MenuItem("KOJI KAZE/Frame-by-Frame (G3)/Build Android APK (G3 test scene)")]
        public static void BuildFromMenu() => BuildApk();

        public static void CheckFromCommandLine()
        {
            var p = Check();
            WriteReport("preflight.txt", p.Format());
            Debug.Log("[KOJI-G3]\n" + p.Format());
            EditorApplication.Exit(p.Ok ? 0 : 1);
        }

        public static void RunFromCommandLine() => EditorApplication.Exit(Run() ? 0 : 1);

        public static void BuildFromCommandLine()
        {
            var report = BuildApk();
            EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Ön kontrol → (ana tuvalden dışa aktarma) → import → atlas → klipler → rapor → kontrol görseli → test sahnesi.</summary>
        public static bool Run()
        {
            var pre = Check();
            WriteReport("preflight.txt", pre.Format());
            if (!pre.Ok)
            {
                Debug.LogError("[KOJI-G3] Kurulum yapılmadı; hiçbir dosya değiştirilmedi.\n" + pre.Format());
                return false;
            }

            var presentation = AssetDatabase.LoadAssetAtPath<KojiPresentationSettings>(Faz04SceneBuilder.PresentationSettingsPath);
            if (presentation == null) { Debug.LogError("[KOJI-G3] Sunum ayarları yok."); return false; }

            // 1) Ana tuvalden dışa aktarma (gerekiyorsa).
            if (pre.Source == "master")
            {
                foreach (var spec in RealSpecs)
                for (int k = 0; k < spec.Frames; k++)
                    MasterFrameExporter.Export(MasterFrames.FramePath(spec.FrameFolder, k), RealFrames.FramePath(spec.FrameFolder, k));
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var post = Check(); // dışa aktarılan Unity karelerini de ölç
                pre.Frames.Clear();
                foreach (var spec in RealSpecs)
                {
                    var frames = FrameRegistrationChecker.AnalyzeClip(RealFrames, spec);
                    pre.Frames.AddRange(frames);
                    CheckUnityFrames(post, spec, frames);
                }
                WriteReport("preflight.txt", pre.Format() + "\nDışa aktarma sonrası:\n" + post.Format());
                if (!post.Ok) { Debug.LogError("[KOJI-G3] Dışa aktarılan kareler uygun değil.\n" + post.Format()); return false; }
            }

            // 2) Import ayarları (§11.5).
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in ExpectedFiles(RealFrames)) PlaceholderFrameGenerator.ConfigureImporter(path);

            // 3) Gerçek atlas(lar); yer tutucu atlaslar G2'den olduğu gibi kullanılır.
            var targets = AtlasTargets();
            SpriteAtlasBuilder.Build(targets.Where(t => t.Frames.Root == RealFrameRoot));

            // 4) Klipler ve controller (gerçek Run + yer tutucu diğerleri).
            var controller = SpriteClipBuilder.Build(SourceFor, ClipFolder, ControllerPath);

            // 5) Raporlar.
            var reports = SpriteAtlasBuilder.PackAndReport(targets);
            WriteReport("atlas-report.txt", SpriteAtlasBuilder.Format(reports));
            WriteReport("frame-registration.txt", string.Join("\n", pre.Frames.Select(r =>
                $"{Path.GetFileNameWithoutExtension(r.Path)} | {r.Width}x{r.Height} | taban y={r.SoleY} (sapma {r.SoleDeviation:+0;-0;0}) | " +
                $"kutu x{r.Bounds.xMin}-{r.Bounds.xMax - 1} y{r.Bounds.yMin}-{r.Bounds.yMax - 1} ({r.Bounds.width}x{r.Bounds.height}) | " +
                $"kenar {r.TouchesEdge} | yumuşak kenar {r.SoftEdgePixels} | hale {r.HaloPixels}")));
            string check = WriteCheckImage();
            Debug.Log($"[KOJI-G3] Atlas raporu:\n{SpriteAtlasBuilder.Format(reports)}\nKontrol görseli: {check}");

            // 6) G3 test sahnesi (Game.unity'nin kopyası).
            var first = AssetDatabase.LoadAssetAtPath<Sprite>(RealFrames.FramePath("Run", 0));
            var atlases = targets.Select(t => AssetDatabase.LoadAssetAtPath<SpriteAtlas>(t.Path)).ToArray();
            bool ok = FrameTestSceneBuilder.Build(TestScenePath, presentation, controller, first, atlases);
            Debug.Log("[KOJI-G3] Kurulum " + (ok ? "tamamlandı." : "başarısız."));
            return ok;
        }

        static BuildReport BuildApk()
        {
            if (!File.Exists(TestScenePath))
            {
                Debug.LogError("[KOJI-G3] G3 test sahnesi yok; önce gerçek Run kareleriyle G3 kurulumu çalıştırılmalı.");
                return null;
            }
            return FrameTestSceneBuilder.BuildApk(TestScenePath, ApkPath, "G3");
        }

        static void WriteReport(string file, string text)
        {
            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(Path.Combine(ReportFolder, file), text);
        }

        /// <summary>
        /// Kontrol görseli (§11.7): 8 kare yan yana + üst üste bindirme (onion skin); zemin (yeşil) ve pivot (kırmızı) çizgili.
        /// Var olan görselin üzerine yazmaz; yeni sürüm numarası alır.
        /// </summary>
        static string WriteCheckImage()
        {
            var spec = SpriteFrameStandard.Find("Run");
            const int s = 2; // %50
            int cw = SpriteFrameStandard.CanvasWidth / s, ch = SpriteFrameStandard.CanvasHeight / s;
            int cells = spec.Frames + 1;
            var sheet = new Color32[cw * cells * ch];
            var bg = new Color32(226, 232, 238, 255);
            for (int i = 0; i < sheet.Length; i++) sheet[i] = bg;
            int W = cw * cells;

            void Blend(int x, int y, Color32 c, float alpha)
            {
                int i = y * W + x;
                var d = sheet[i];
                float a = c.a / 255f * alpha, k = 1f - a;
                sheet[i] = new Color32((byte)(c.r * a + d.r * k), (byte)(c.g * a + d.g * k), (byte)(c.b * a + d.b * k), 255);
            }

            for (int k = 0; k < spec.Frames; k++)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(RealFrames.FramePath("Run", k)));
                var px = MasterFrameExporter.Halve(tex.GetPixels32(), tex.width, tex.height, out int w, out int h);
                Object.DestroyImmediate(tex);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    if (c.a == 0) continue;
                    Blend(k * cw + x, y, c, 1f);
                    Blend(spec.Frames * cw + x, y, c, 1f / spec.Frames + 0.15f);
                }
            }
            int groundRow = (SpriteFrameStandard.CanvasHeight - SpriteFrameStandard.GroundY) / s; // alttan
            for (int x = 0; x < W; x++) Blend(x, groundRow, new Color32(0, 160, 0, 255), 0.8f);
            for (int c = 0; c < cells; c++)
            for (int y = 0; y < ch; y++)
            {
                Blend(c * cw + SpriteFrameStandard.PivotX / s, y, new Color32(220, 0, 0, 255), 0.6f);
                Blend(c * cw, y, new Color32(80, 80, 80, 255), 1f);
            }

            var outTex = new Texture2D(W, ch, TextureFormat.RGBA32, false);
            outTex.SetPixels32(sheet);
            outTex.Apply();
            Directory.CreateDirectory(CheckFolder);
            int v = 1;
            string path;
            do path = $"{CheckFolder}/koji-run-check_v{v++:000}.png"; while (File.Exists(path));
            File.WriteAllBytes(path, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
            return path;
        }
    }
}
