using System.Collections.Generic;
using KojiKaze.Presentation.Koji3D;
using NUnit.Framework;
using UnityEngine;

namespace KojiKaze.Tests.Koji3D
{
    /// <summary>KojiSpringChain birim testleri: kare hızı bağımsızlığı, açı sınırı, duraklatma, kararlılık.</summary>
    public sealed class KojiSpringChainTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        (Transform head, KojiSpringChain chain) Make(KojiSpringSettings s, int links = 2)
        {
            var head = new GameObject("Head").transform;
            created.Add(head.gameObject);
            var bones = new Transform[links];
            Transform parent = head;
            for (int i = 0; i < links; i++)
            {
                var b = new GameObject("Hair_" + i).transform;
                b.SetParent(parent, false);
                b.localPosition = i == 0 ? new Vector3(0f, 0.1f, 0f) : new Vector3(0f, 0.06f, 0f);
                b.localRotation = Quaternion.Euler(0f, 0f, 20f);
                bones[i] = b;
                parent = b;
            }
            var chain = bones[0].gameObject.AddComponent<KojiSpringChain>();
            chain.enabled = false; // LateUpdate yerine Tick elle çağrılır
            chain.Configure(bones, s);
            return (head, chain);
        }

        /// <summary>Kafa önce 8 birim/sn ile koşar, 0,4 sn'de durur (doğrusal hareket: kare içi ara değer kesin).</summary>
        static Vector3 HeadAt(float t) => new Vector3(8f * Mathf.Min(t, 0.4f), 0f, 0f);

        static Quaternion[] Run(Transform head, KojiSpringChain c, float fps, float seconds, List<float> deflection = null)
        {
            float dt = 1f / fps, t = 0f;
            head.position = HeadAt(0f);
            c.Tick(0f);
            int n = Mathf.RoundToInt(seconds * fps);
            for (int i = 0; i < n; i++)
            {
                t += dt;
                head.position = HeadAt(t);
                c.Tick(dt);
                deflection?.Add(c.TipDeflection());
            }
            var r = new Quaternion[c.Bones.Length];
            for (int i = 0; i < r.Length; i++) r[i] = c.Bones[i].localRotation;
            return r;
        }

        [Test]
        public void SameResult_At30_60_144Fps()
        {
            var results = new List<Quaternion[]>();
            foreach (float fps in new[] { 30f, 60f, 144f, 240f })
            {
                var (h, c) = Make(KojiSpringSettings.BandTail, 3);
                // 0,3 sn: kafa hâlâ hareketli, zincir salınım ortasında (en hassas an). 30 ve 144 tam bölünür.
                results.Add(Run(h, c, fps, 0.3f));
            }
            float worst = 0f;
            for (int k = 1; k < results.Count; k++)
                for (int i = 0; i < results[0].Length; i++)
                    worst = Mathf.Max(worst, Quaternion.Angle(results[0][i], results[k][i]));
            Debug.Log($"[KOJI3D-TEST] Yay kare hızı bağımsızlığı (30/60/144/240 FPS, 0,3 sn): en büyük fark {worst:F4}°");
            Assert.Less(worst, 0.5f, "Kare hızı değişince zincir pozu değişmemeli.");
        }

        [Test]
        public void HairDeflection_NeverExceeds10Degrees()
        {
            var (h, c) = Make(KojiSpringSettings.Hair, 2);
            var d = new List<float>();
            Run(h, c, 60f, 2f, d);
            float max = 0f; foreach (var v in d) max = Mathf.Max(max, v);
            Debug.Log($"[KOJI3D-TEST] Saç ani durma testi: en büyük sapma {max:F2}°");
            Assert.LessOrEqual(max, 10.01f);
            Assert.Greater(max, 1f, "Zincir harekete tepki vermeli.");
        }

        [Test]
        public void SettlesToRest_WithoutRunawayOscillation()
        {
            var (h, c) = Make(KojiSpringSettings.BandTail, 3);
            var d = new List<float>();
            Run(h, c, 60f, 3f, d);
            float late = 0f; for (int i = d.Count - 60; i < d.Count; i++) late = Mathf.Max(late, d[i]);
            float peak = 0f; foreach (var v in d) peak = Mathf.Max(peak, v);
            Debug.Log($"[KOJI3D-TEST] Bant sönümü: tepe {peak:F2}°, durduktan 2,6 sn sonra {late:F3}°");
            Assert.Less(late, 0.5f, "Hareket bitince zincir dinlenme pozuna dönmeli (kaçak salınım yok).");
        }

        [Test]
        public void ZeroDeltaTime_FreezesChain()
        {
            var (h, c) = Make(KojiSpringSettings.BandTail, 3);
            Run(h, c, 60f, 0.2f);
            var frozen = c.Bones[2].localRotation;
            for (int i = 0; i < 30; i++) { h.position += new Vector3(0.1f, 0f, 0f); c.Tick(0f); }
            Assert.Less(Quaternion.Angle(frozen, c.Bones[2].localRotation), 1e-4f, "timeScale 0: zincir hareket etmemeli.");
            Assert.AreEqual(0, c.StepsLastFrame);
        }

        [Test]
        public void Teleport_ResetsToRest()
        {
            var (h, c) = Make(KojiSpringSettings.BandTail, 3);
            Run(h, c, 60f, 0.2f);
            h.position += new Vector3(-30f, 0f, 0f); // yeniden doğma
            c.Tick(1f / 60f);
            Assert.Less(c.TipDeflection(), 2f, "Işınlanmada zincir savrulmamalı.");
        }
    }
}
