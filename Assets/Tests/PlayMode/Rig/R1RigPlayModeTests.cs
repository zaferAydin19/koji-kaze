using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using KojiKaze.Presentation.Rig;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KojiKaze.Tests.Rig
{
    /// <summary>
    /// R1 rig testleri: Sprite Skin deformasyonu oyun modunda çalışıyor mu, eklemler ±15° / ±30° dönünce eklem çekirdeğinde
    /// arka plan görünüyor mu (boşluk). Sonuçlar ve görüntüler Logs/R1 altına yazılır.
    /// </summary>
    public sealed class R1RigPlayModeTests
    {
        const string PrefabPath = "Assets/Art/Characters/Koji/Rig/Profile/Koji_Profile.psd";
        const string ReportFolder = "Logs/Rig";
        const float PixelsPerUnit = 400f;      // görüntü ölçeği (ana tuvalin ≈ %71'i)
        const float CoreRadius = 0.05f;        // eklem çekirdeği yarıçapı (birim) ≈ 28 ana tuval pikseli
        static readonly Color32 Background = new Color32(255, 0, 255, 255);

        static readonly string[][] Joints =
        {
            new[] { "Spine", "Bel" }, new[] { "Neck", "Boyun" },
            new[] { "UpperArm_R", "Omuz_R" }, new[] { "Forearm_R", "Dirsek_R" }, new[] { "Hand_R", "Bilek_R" },
            new[] { "UpperArm_L", "Omuz_L" }, new[] { "Forearm_L", "Dirsek_L" }, new[] { "Hand_L", "Bilek_L" },
            new[] { "Thigh_R", "Kalca_R" }, new[] { "Shin_R", "Diz_R" }, new[] { "Foot_R", "AyakBilegi_R" },
            new[] { "Thigh_L", "Kalca_L" }, new[] { "Shin_L", "Diz_L" }, new[] { "Foot_L", "AyakBilegi_L" },
        };

        static readonly float[] Angles = { -30f, -15f, 15f, 30f };

        GameObject koji;
        Camera cam;
        RenderTexture rt;
        Texture2D readback;
        const int Width = 960, Height = 1000;

        static GameObject LoadPrefab()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#else
            return null;
#endif
        }

        [SetUp]
        public void SetUp()
        {
            var prefab = LoadPrefab();
            if (prefab == null) Assert.Ignore("R1 rig prefab'ı yok (R1RigImportSetup çalıştırılmadı).");
            koji = Object.Instantiate(prefab);
            koji.transform.position = Vector3.zero;

            var camGo = new GameObject("R1TestCamera");
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Height / PixelsPerUnit * 0.5f;
            cam.aspect = (float)Width / Height;
            cam.transform.position = new Vector3(0.05f, Height / PixelsPerUnit * 0.5f - 0.05f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            rt = new RenderTexture(Width, Height, 24);
            readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Directory.CreateDirectory(Path.Combine(ReportFolder, "joints"));
        }

        [TearDown]
        public void TearDown()
        {
            if (koji != null) Object.Destroy(koji);
            if (cam != null) Object.Destroy(cam.gameObject);
            if (rt != null) { rt.Release(); Object.Destroy(rt); }
            if (readback != null) Object.Destroy(readback);
        }

        Color32[] Render(string saveName = null)
        {
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            readback.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            if (saveName != null) File.WriteAllBytes(Path.Combine(ReportFolder, saveName), readback.EncodeToPNG());
            return readback.GetPixels32();
        }

        Vector2Int ToPixel(Vector3 world)
        {
            var v = cam.WorldToViewportPoint(world);
            return new Vector2Int(Mathf.RoundToInt(v.x * Width), Mathf.RoundToInt(v.y * Height));
        }

        static bool IsBackground(Color32 c) => c.r > 200 && c.g < 60 && c.b > 200;

        [UnityTest]
        public IEnumerator Rig_RestPose_RendersCharacterOverFootPivot()
        {
            yield return null;
            yield return null;
            var px = Render("rest.png");
            int filled = 0, minY = Height;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (!IsBackground(px[y * Width + x])) { filled++; if (y < minY) minY = y; }

            var pivot = ToPixel(Vector3.zero);
            Debug.Log($"[KOJI-R1-TEST] Dinlenme pozu: {filled} karakter pikseli, en alt satır {minY}, pivot satırı {pivot.y}");
            Assert.Greater(filled, 50000, "Karakter görünmüyor (Sprite Skin deformasyonu veya çizim başarısız).");
            // Ayakkabı tabanı pivotun ≈ 1 ana tuval pikseli altında/üstünde olmalı (ölçekte ±3 px tolerans).
            Assert.That(Mathf.Abs(minY - pivot.y), Is.LessThanOrEqualTo(4), "Ayak tabanı pivot satırında değil.");
        }

        [UnityTest]
        public IEnumerator Rig_BoneRotation_DeformsSkinnedPart()
        {
            yield return null;
            var rest = Render();
            var bone = RigJointExerciser.FindDeep(koji.transform, "B_Forearm_R");
            Assert.IsNotNull(bone, "B_Forearm_R kemiği yok.");
            bone.localRotation *= Quaternion.Euler(0f, 0f, 60f);
            yield return null;
            yield return null;
            var moved = Render();
            int changed = 0;
            for (int i = 0; i < rest.Length; i++)
                if (rest[i].r != moved[i].r || rest[i].g != moved[i].g || rest[i].b != moved[i].b) changed++;
            Debug.Log($"[KOJI-R1-TEST] Ön kol 60° döndü: {changed} piksel değişti");
            Assert.Greater(changed, 3000, "Kemik dönünce sprite deforme olmadı.");
        }

        [UnityTest]
        public IEnumerator Rig_JointGapTest_Report()
        {
            yield return null;
            yield return null;
            var rest = Render();
            var sb = new StringBuilder();
            sb.AppendLine($"Eklem boşluk testi (çekirdek yarıçapı {CoreRadius:F2} birim ≈ {CoreRadius * 565f:F0} ana tuval px, görüntü {PixelsPerUnit} px/birim)");
            sb.AppendLine("Değer = dinlenme pozunda dolu olup dönünce arka plan görünen çekirdek pikseli sayısı.");
            int measured = 0, withGap = 0;
            int radius = Mathf.RoundToInt(CoreRadius * PixelsPerUnit);

            foreach (var joint in Joints)
            {
                var bone = RigJointExerciser.FindDeep(koji.transform, "B_" + joint[0]);
                Assert.IsNotNull(bone, $"B_{joint[0]} kemiği yok.");
                var center = ToPixel(bone.position);
                var restRot = bone.localRotation;
                var line = new StringBuilder($"  {joint[1],-13}");
                bool gap = false;
                foreach (float angle in Angles)
                {
                    bone.localRotation = restRot * Quaternion.Euler(0f, 0f, angle);
                    yield return null;
                    yield return null;
                    string save = Mathf.Abs(angle) >= 30f ? $"joints/{joint[1]}_{(angle > 0 ? "p" : "m")}30.png" : null;
                    var px = Render(save);
                    int holes = 0;
                    for (int dy = -radius; dy <= radius; dy++)
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (dx * dx + dy * dy > radius * radius) continue;
                        int x = center.x + dx, y = center.y + dy;
                        if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                        int i = y * Width + x;
                        if (!IsBackground(rest[i]) && IsBackground(px[i])) holes++;
                    }
                    if (holes > 0) gap = true;
                    line.Append($" {angle,4:+0;-0}°: {holes,4}");
                }
                bone.localRotation = restRot;
                yield return null;
                measured++;
                if (gap) withGap++;
                sb.AppendLine(line.ToString() + (gap ? "  ⚠" : "  ✓"));
            }
            sb.AppendLine($"Sonuç: {measured} eklem ölçüldü, {withGap} eklemde boşluk var.");
            File.WriteAllText(Path.Combine(ReportFolder, "joint-gaps.txt"), sb.ToString(), Encoding.UTF8);
            Debug.Log("[KOJI-R1-TEST] " + sb);
            Assert.AreEqual(Joints.Length, measured);
        }

        [UnityTest]
        public IEnumerator Rig_Exerciser_FindsAllAnimatedBones()
        {
            var ex = koji.AddComponent<RigJointExerciser>();
            yield return null;
            Assert.AreEqual(29, ex.BoundBoneCount, "Egzersiz bileşeni bütün eklem kemiklerini bulamadı.");
        }
    }
}
