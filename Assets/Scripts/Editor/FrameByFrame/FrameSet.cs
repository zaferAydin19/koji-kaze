using System.Collections.Generic;
using System.IO;
using System.Linq;
using KojiKaze.Presentation.SpriteFrames;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// Bir kare kümesi: kök klasör + dosya öneki. Yer tutucu kareler (G2) <c>Placeholder/Frames</c> + <c>KojiPH_</c>,
    /// gerçek kareler (G3+) <c>Frames</c> + <c>Koji_</c> kullanır. Dosya yolu: &lt;kök&gt;/&lt;Klasör&gt;/&lt;önek&gt;&lt;Klasör&gt;_&lt;NN&gt;.png
    /// </summary>
    public sealed class FrameSet
    {
        public readonly string Root;
        public readonly string Prefix;

        public FrameSet(string root, string prefix)
        {
            Root = root;
            Prefix = prefix;
        }

        public string FramePath(string folder, int index) =>
            $"{Root}/{folder}/{SpriteFrameStandard.FrameName(Prefix, folder, index)}.png";

        public string FolderPath(string folder) => $"{Root}/{folder}";

        public List<string> Missing(string folder, int frames) =>
            Enumerable.Range(0, frames).Select(k => FramePath(folder, k)).Where(p => !File.Exists(p)).ToList();

        public bool HasAll(string folder, int frames) => Missing(folder, frames).Count == 0;

        /// <summary>Atlas grubunun bütün klasörlerinde bütün kareler var mı?</summary>
        public bool HasGroup(string atlasGroup) =>
            SpriteFrameStandard.Clips.Where(c => c.Atlas == atlasGroup)
                .GroupBy(c => c.FrameFolder).All(g => HasAll(g.Key, g.First().Frames));

        public override string ToString() => $"{Root} ({Prefix}*)";
    }
}
