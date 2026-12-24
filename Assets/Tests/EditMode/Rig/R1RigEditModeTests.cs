using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using KojiKaze.EditorTools.Rig;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace KojiKaze.Tests.Rig
{
    /// <summary>R1: içe aktarılan rig prefab'ının yapısı (kemikler, hiyerarşi, konumlar, parça–kemik bağları) ve kaynak güvenliği.</summary>
    public sealed class R1RigEditModeTests
    {
        GameObject prefab;

        [SetUp]
        public void SetUp()
        {
            prefab = R1RigImportSetup.LoadPrefab();
            if (prefab == null) Assert.Ignore("R1 rig prefab'ı yok (R1RigImportSetup çalıştırılmadı).");
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }

        [Test]
        public void Definition_Has35UniqueBones_ParentsDeclaredFirst()
        {
            var seen = new HashSet<string>();
            foreach (var b in KojiRigDefinition.Bones)
            {
                Assert.IsTrue(seen.Add(b.Name), $"Kemik adı tekrar ediyor: {b.Name}");
                if (b.Parent != null) Assert.IsTrue(seen.Contains(b.Parent), $"{b.Name} ebeveyninden ({b.Parent}) önce tanımlanmış.");
            }
            Assert.AreEqual(35, KojiRigDefinition.Bones.Length);
        }

        [Test]
        public void Prefab_HasEveryBone_WithExpectedParentAndPosition()
        {
            foreach (var b in KojiRigDefinition.Bones)
            {
                var t = Find(prefab.transform, KojiRigDefinition.ObjectName(b.Name));
                Assert.IsNotNull(t, $"Kemik yok: {b.Name}");
                string expectedParent = b.Parent == null ? prefab.name : KojiRigDefinition.ObjectName(b.Parent);
                Assert.AreEqual(expectedParent, t.parent.name, $"{b.Name} ebeveyni yanlış.");
                Vector2 u = KojiRigDefinition.ToUnits(b.StartA);
                Assert.That(Vector2.Distance(u, t.position), Is.LessThan(0.002f), $"{b.Name} konumu yanlış: {t.position} ≠ {u}");
            }
        }

        [Test]
        public void Prefab_BoneNames_DoNotCollideWithLayerNames()
        {
            var all = prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
            Assert.IsFalse(all.Any(n => n.StartsWith(KojiRigDefinition.BonePrefix) && n.EndsWith("_1") &&
                                        KojiRigDefinition.Find(n.Substring(2, n.Length - 4)) != null),
                "PSD Importer bir kemiğe çakışma eki eklemiş.");
            Assert.AreEqual(all.Count, all.Distinct().Count(), "Prefab'da aynı adlı iki nesne var.");
        }

        [Test]
        public void Prefab_EveryLayer_IsSkinnedToExactlyOneExpectedBone()
        {
            var skins = prefab.GetComponentsInChildren<SpriteSkin>(true);
            Assert.AreEqual(KojiRigDefinition.LayerBone.Count, skins.Length, "Sprite Skin sayısı katman sayısıyla aynı değil.");
            foreach (var skin in skins)
            {
                Assert.IsTrue(KojiRigDefinition.LayerBone.TryGetValue(skin.name, out string bone), $"Beklenmeyen parça: {skin.name}");
                var bones = skin.boneTransforms;
                Assert.AreEqual(1, bones.Length, $"{skin.name} tek kemiğe bağlı değil.");
                Assert.AreEqual(KojiRigDefinition.ObjectName(bone), bones[0].name, $"{skin.name} yanlış kemiğe bağlı.");
                var weights = skin.GetComponent<SpriteRenderer>().sprite.GetVertexAttribute<BoneWeight>(UnityEngine.Rendering.VertexAttribute.BlendWeight);
                foreach (var w in weights) Assert.AreEqual(1f, w.weight0, 1e-4f, $"{skin.name} ağırlığı %100 değil.");
            }
        }

        [Test]
        public void Prefab_UnusedSymbolLayer_IsNotImported()
        {
            Assert.IsNull(Find(prefab.transform, "HeadbandSymbol"), "Kullanılmayan HeadbandSymbol katmanı rig'e girmiş.");
        }

        [Test]
        public void Copy_IsIdenticalToSourcePsd_SourceUntouched()
        {
            Assert.IsTrue(File.Exists(R1RigImportSetup.SourcePsd), "Kaynak PSD yok.");
            Assert.AreEqual(Hash(R1RigImportSetup.SourcePsd), Hash(R1RigImportSetup.PsdPath), "Test kopyası kaynaktan farklı.");
        }

        [Test]
        public void Prefab_PivotIsAtFootSole()
        {
            var root = Find(prefab.transform, KojiRigDefinition.ObjectName("Root"));
            Assert.That(root.position.magnitude, Is.LessThan(0.001f), "Root kemiği prefab orijininde (ayak pivotu) değil.");
        }

        static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                return System.BitConverter.ToString(sha.ComputeHash(f));
        }
    }
}
