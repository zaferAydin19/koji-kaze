using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KojiKaze.Presentation.SpriteFrames;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.U2D;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// §11.6 atlas grupları için Sprite Atlas (V2) üretir ve Unity'nin gerçek paketleme sonucunu raporlar:
    /// atlas başına sayfa sayısı, sayfa boyutu, doku biçimi, doluluk ve bellek.
    /// </summary>
    public static class SpriteAtlasBuilder
    {
        public const int MaxAtlasSize = 2048;
        public const int Padding = 4;
        public const TextureImporterFormat AndroidFormat = TextureImporterFormat.ASTC_6x6;

        public sealed class AtlasReport
        {
            public string Name;
            public string Path;
            public int Sprites;
            public int ExpectedSprites;
            public int Pages;
            public List<Vector2Int> PageSizes = new List<Vector2Int>();
            public List<string> PageFormats = new List<string>();
            public long PackedArea;
            public long PageArea;
            public long MemoryActualBytes;
            public long MemoryAndroidBytes; // yapılandırılan Android biçimiyle (ASTC 6×6)
            public Vector2Int LargestSprite;
            public float Fill => PageArea > 0 ? PackedArea / (float)PageArea : 0f;
        }

        public const string PlaceholderAtlasPrefix = "KojiPH_Atlas_";

        /// <summary>Bir atlas hedefi: grup (§11.6), atlas dosyası ve karelerin alındığı küme.</summary>
        public sealed class AtlasTarget
        {
            public string Group;
            public string Path;
            public FrameSet Frames;
        }

        public static string AtlasPath(string atlasFolder, string group) => AtlasPath(atlasFolder, PlaceholderAtlasPrefix, group);

        public static string AtlasPath(string atlasFolder, string prefix, string group) => $"{atlasFolder}/{prefix}{group}.spriteatlasv2";

        public static string[] Groups => SpriteFrameStandard.Clips.Select(c => c.Atlas).Distinct().ToArray();

        /// <summary>G2: bütün gruplar için yer tutucu atlas hedefleri.</summary>
        public static List<AtlasTarget> PlaceholderTargets(string frameRoot, string atlasFolder) =>
            Groups.Select(g => new AtlasTarget
            {
                Group = g, Path = AtlasPath(atlasFolder, g), Frames = new FrameSet(frameRoot, SpriteFrameStandard.FramePrefixPlaceholder)
            }).ToList();

        /// <summary>G2 (değişmedi): yer tutucu karelerden 6 atlas.</summary>
        public static List<string> Build(string frameRoot, string atlasFolder) => Build(PlaceholderTargets(frameRoot, atlasFolder));

        /// <summary>Verilen hedefler için Sprite Atlas (V2) üretir; var olan aynı yoldaki atlas yeniden kurulur.</summary>
        public static List<string> Build(IEnumerable<AtlasTarget> targets)
        {
            var paths = new List<string>();
            foreach (var t in targets)
            {
                Faz04SceneBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(t.Path)?.Replace('\\', '/'));
                var folders = SpriteFrameStandard.Clips.Where(c => c.Atlas == t.Group).Select(c => c.FrameFolder).Distinct()
                    .Select(f => AssetDatabase.LoadAssetAtPath<DefaultAsset>(t.Frames.FolderPath(f)))
                    .Where(f => f != null).Cast<UnityEngine.Object>().ToArray();
                if (folders.Length == 0) throw new InvalidOperationException($"Atlas {t.Group}: kare klasörü yok ({t.Frames})");

                if (File.Exists(t.Path)) AssetDatabase.DeleteAsset(t.Path);
                var asset = new SpriteAtlasAsset();
                asset.Add(folders);
                SpriteAtlasAsset.Save(asset, t.Path);
                AssetDatabase.ImportAsset(t.Path, ImportAssetOptions.ForceSynchronousImport);

                var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(t.Path);
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    blockOffset = 1, padding = Padding, enableRotation = false, enableTightPacking = true
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear, anisoLevel = 1
                };
                var def = importer.GetPlatformSettings("DefaultTexturePlatform");
                def.maxTextureSize = MaxAtlasSize;
                def.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformSettings(def);
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "Android", overridden = true, maxTextureSize = MaxAtlasSize, format = AndroidFormat,
                    compressionQuality = 50, textureCompression = TextureImporterCompression.Compressed
                });
                importer.SaveAndReimport();
                paths.Add(t.Path);
            }
            AssetDatabase.SaveAssets();
            return paths;
        }

        /// <summary>G2 (değişmedi): yer tutucu atlasları paketler ve ölçer.</summary>
        public static List<AtlasReport> PackAndReport(string atlasFolder) =>
            PackAndReport(Groups.Select(g => new AtlasTarget { Group = g, Path = AtlasPath(atlasFolder, g) }).ToList());

        /// <summary>Atlasları Android için paketler ve sonucu ölçer (Unity'nin gerçek paketleme sonucu).</summary>
        public static List<AtlasReport> PackAndReport(IList<AtlasTarget> targets)
        {
            var reports = new List<AtlasReport>();
            var atlases = targets.Select(t => AssetDatabase.LoadAssetAtPath<SpriteAtlas>(t.Path)).ToArray();
            for (int i = 0; i < atlases.Length; i++)
                if (atlases[i] == null) throw new InvalidOperationException("Atlas eksik: " + targets[i].Path);
            SpriteAtlasUtility.PackAtlases(atlases, BuildTarget.Android, false);

            for (int i = 0; i < atlases.Length; i++)
            {
                var atlas = atlases[i];
                string group = targets[i].Group;
                var r = new AtlasReport
                {
                    Name = atlas.name,
                    Path = targets[i].Path,
                    Sprites = atlas.spriteCount,
                    ExpectedSprites = SpriteFrameStandard.Clips.Where(c => c.Atlas == group).GroupBy(c => c.FrameFolder).Sum(g => g.First().Frames)
                };
                var sprites = new Sprite[atlas.spriteCount];
                atlas.GetSprites(sprites);
                var pages = new HashSet<Texture2D>();
                foreach (var s in sprites)
                {
                    if (s == null) continue;
                    pages.Add(s.texture);
                    var tr = s.textureRect;
                    r.PackedArea += (long)(tr.width * tr.height);
                    r.LargestSprite = new Vector2Int(Mathf.Max(r.LargestSprite.x, (int)tr.width), Mathf.Max(r.LargestSprite.y, (int)tr.height));
                }
                foreach (var tex in pages)
                {
                    r.PageSizes.Add(new Vector2Int(tex.width, tex.height));
                    r.PageFormats.Add(tex.graphicsFormat.ToString());
                    r.PageArea += (long)tex.width * tex.height;
                    r.MemoryActualBytes += (long)GraphicsFormatUtility.ComputeMipmapSize(tex.width, tex.height, tex.graphicsFormat);
                    r.MemoryAndroidBytes += (long)GraphicsFormatUtility.ComputeMipmapSize(tex.width, tex.height, GraphicsFormat.RGBA_ASTC6X6_SRGB);
                }
                r.Pages = pages.Count;
                foreach (var s in sprites) if (s != null) UnityEngine.Object.DestroyImmediate(s);
                reports.Add(r);
            }
            return reports;
        }

        public static string Format(List<AtlasReport> reports)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Atlas | kare (beklenen) | sayfa | sayfa boyutu | biçim (editör) | doluluk | en büyük kırpılmış kare | bellek ASTC 6x6");
            long total = 0;
            foreach (var r in reports)
            {
                total += r.MemoryAndroidBytes;
                sb.AppendLine($"{r.Name} | {r.Sprites} ({r.ExpectedSprites}) | {r.Pages} | {string.Join(", ", r.PageSizes.Select(p => $"{p.x}x{p.y}"))} | " +
                              $"{string.Join(", ", r.PageFormats.Distinct())} | {r.Fill:P0} | {r.LargestSprite.x}x{r.LargestSprite.y} | " +
                              $"{r.MemoryAndroidBytes / (1024f * 1024f):F2} MiB");
            }
            sb.AppendLine($"Toplam: {reports.Count} atlas, {reports.Sum(r => r.Pages)} sayfa, {reports.Sum(r => r.Sprites)} kare, " +
                          $"ASTC 6x6 bellek {total / (1024f * 1024f):F2} MiB");
            return sb.ToString();
        }
    }
}
