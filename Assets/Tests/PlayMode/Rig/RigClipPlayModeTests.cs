using System.Collections;
using System.IO;
using KojiKaze.Presentation;
using KojiKaze.Presentation.Rig;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KojiKaze.Tests.Rig
{
    /// <summary>
    /// Geçici rig klipleri: her durum Animator'da var mı, pozlar rig'i gerçekten değiştiriyor mu, ayak tabanı zeminde mi.
    /// Ayrıca pozların temas sayfasını Logs/Rig/clips.png olarak kaydeder (görsel kontrol için).
    /// </summary>
    public sealed class RigClipPlayModeTests
    {
        const string PrefabPath = "Assets/Art/Characters/Koji/Rig/Profile/Koji_Profile.psd";
        const string ControllerPath = "Assets/Animation/Koji/Rig/KojiRig.controller";
        const int Tile = 300;
        const float PixelsPerUnit = 130f;

        static readonly (string state, float time)[] Sheet =
        {
            ("Run", 0f), ("Run", 0.25f), ("Run", 0.5f), ("Run", 0.75f), ("Land", 0f), ("Rise", 0f),
            ("Apex", 0f), ("Fall", 0f), ("Flip", 0.5f), ("RollStart", 0.5f), ("RollActive", 0f), ("Dead", 0f)
        };

        GameObject rigRoot;
        Animator animator;
        Camera cam;
        RenderTexture rt;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
#else
            GameObject prefab = null;
            RuntimeAnimatorController controller = null;
#endif
            if (prefab == null || controller == null) Assert.Ignore("Rig prefab'ı veya rig controller'ı yok.");

            rigRoot = new GameObject("Rig");
            animator = rigRoot.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            var instance = Object.Instantiate(prefab, rigRoot.transform);
            instance.name = KojiRigFactory.RigInstanceName;
            instance.transform.localScale = new Vector3(KojiRigFactory.RigScale, KojiRigFactory.RigScale, 1f);
            animator.Rebind(); // Animator, rig nesnesinden önce eklendi: kemik yollarını yeniden bağla.

            cam = new GameObject("RigClipCamera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Tile / PixelsPerUnit * 0.5f;
            cam.aspect = 1f;
            cam.transform.position = new Vector3(0f, cam.orthographicSize - 0.25f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.86f, 0.90f, 0.86f);
            rt = new RenderTexture(Tile, Tile, 24);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (rigRoot != null) Object.Destroy(rigRoot);
            if (cam != null) Object.Destroy(cam.gameObject);
            if (rt != null) { rt.Release(); Object.Destroy(rt); }
        }

        IEnumerator Pose(string state, float time)
        {
            animator.speed = 1f;
            animator.SetFloat(KojiAnimationDriver.ProgressParameter, time);
            animator.SetFloat(KojiAnimationDriver.RunRateParameter, 0f);
            animator.Play(state, 0, time);
            animator.Update(0f);
            animator.speed = 0f;
            yield return null;
            yield return null;
        }

        [Test]
        public void Controller_HasEveryAnimState()
        {
            foreach (KojiAnimState s in System.Enum.GetValues(typeof(KojiAnimState)))
                Assert.IsTrue(animator.HasState(0, Animator.StringToHash("Base Layer." + KojiAnimStateResolver.StateName(s))),
                    $"Durum yok: {s}");
        }

        [UnityTest]
        public IEnumerator Clips_MoveBones_AndRunKeepsFeetNearGround()
        {
            var thigh = RigJointExerciser.FindDeep(rigRoot.transform, "B_Thigh_R");
            var footL = RigJointExerciser.FindDeep(rigRoot.transform, "B_Foot_L");
            var footR = RigJointExerciser.FindDeep(rigRoot.transform, "B_Foot_R");
            yield return Pose("Run", 0f);
            float a = thigh.eulerAngles.z;
            float lowest = Mathf.Min(footL.position.y, footR.position.y);
            yield return Pose("Run", 0.5f);
            float b = thigh.eulerAngles.z;
            Debug.Log($"[KOJI-RIG-TEST] Run temas A/B uyluk açısı {a:F1}/{b:F1}, en alçak ayak bileği y {lowest:F3}");
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(a, b)), 40f, "Koşu klibi uyluğu döndürmüyor.");
            Assert.That(lowest, Is.InRange(-0.05f, 0.35f), "Koşu temasında ayak zeminden çok uzak.");

            yield return Pose("RollActive", 0f);
            var head = RigJointExerciser.FindDeep(rigRoot.transform, "B_Head");
            Debug.Log($"[KOJI-RIG-TEST] Top pozu baş yüksekliği {head.position.y:F3}");
            Assert.Less(head.position.y, 0.9f, "Top pozunda baş yeterince aşağı inmiyor.");
        }

        [UnityTest]
        public IEnumerator Clips_ContactSheet()
        {
            const int columns = 6;
            int rows = (Sheet.Length + columns - 1) / columns;
            var sheet = new Texture2D(Tile * columns, Tile * rows, TextureFormat.RGB24, false);
            var tile = new Texture2D(Tile, Tile, TextureFormat.RGB24, false);
            for (int i = 0; i < Sheet.Length; i++)
            {
                yield return Pose(Sheet[i].state, Sheet[i].time);
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tile.ReadPixels(new Rect(0, 0, Tile, Tile), 0, 0);
                tile.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;
                int cx = i % columns, cy = rows - 1 - i / columns;
                sheet.SetPixels(cx * Tile, cy * Tile, Tile, Tile, tile.GetPixels());
            }
            sheet.Apply();
            Directory.CreateDirectory("Logs/Rig");
            File.WriteAllBytes("Logs/Rig/clips.png", sheet.EncodeToPNG());
            Object.Destroy(sheet);
            Object.Destroy(tile);
            Assert.IsTrue(File.Exists("Logs/Rig/clips.png"));
        }
    }
}
