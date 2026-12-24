using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KojiKaze.EditorTools.FrameByFrame;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.PSD;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace KojiKaze.EditorTools.Rig
{
    /// <summary>
    /// R1 (ART_PIPELINE.md §7): katmanlı A-pose PSD'nin bir KOPYASINI ayrı test klasöründe PSD Importer ile içe aktarır,
    /// §9.10'daki 35 kemiği kurar ve gövde parçalarını tek kemiğe %100 bağlar. Orijinal PSD'ye, Game.unity'ye ve
    /// Faz 03/04/G2 dosyalarına dokunmaz. Var olan dosyaların üzerine yazmaz.
    /// </summary>
    public static class R1RigImportSetup
    {
        public const string SourcePsd = "ArtSource/Koji/Rig/Koji_Profile_v001.psd";
        public const string TestFolder = "Assets/Art/Characters/Koji/Rig/Profile";
        public const string PsdPath = TestFolder + "/Koji_Profile.psd";
        public const string ScenePath = "Assets/Scenes/Tests/RigTest.unity";
        public const string ApkPath = "Builds/Android/KojiKaze-RigTest.apk";
        public const string ReportFolder = "Logs/Rig";

        // ---------------------------------------------------------------- komut satırı

        public static void ImportFromCommandLine() => Exit(Import());
        public static void RigFromCommandLine() => Exit(Rig());
        public static void SceneFromCommandLine() => Exit(BuildScene());

        public static void BuildApkFromCommandLine()
        {
            var report = FrameTestSceneBuilder.BuildApk(ScenePath, ApkPath, "R1 rig testi");
            Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded);
        }

        static void Exit(bool ok)
        {
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("KOJI KAZE/Rig (R1)/1. PSD kopyasını içe aktar")]
        public static bool Import()
        {
            if (!File.Exists(SourcePsd)) return Fail($"Kaynak PSD yok: {SourcePsd}");
            string sourceHash = Sha256(SourcePsd);

            if (File.Exists(PsdPath))
            {
                string copyHash = Sha256(PsdPath);
                if (copyHash != sourceHash)
                    return Fail($"{PsdPath} zaten var ve kaynaktan farklı; üzerine yazılmadı.");
                Debug.Log($"[KOJI-R1] Kopya zaten var ve kaynakla aynı (SHA-256 {sourceHash.Substring(0, 12)}…).");
            }
            else
            {
                Directory.CreateDirectory(TestFolder);
                File.Copy(SourcePsd, PsdPath, false);
                Debug.Log($"[KOJI-R1] Kopyalandı: {SourcePsd} → {PsdPath} (SHA-256 {sourceHash.Substring(0, 12)}…).");
            }

            AssetDatabase.ImportAsset(PsdPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetDatabase.GetImporterOverride(PsdPath) != typeof(PSDImporter))
                AssetDatabase.SetImporterOverride<PSDImporter>(PsdPath);

            var importer = AssetImporter.GetAtPath(PsdPath) as PSDImporter;
            if (importer == null) return Fail("PSD Importer atanamadı.");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.useMosaicMode = true;
            importer.useCharacterMode = true;
            importer.spritePixelsPerUnit = KojiRigDefinition.PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;

            var so = new SerializedObject(importer);
            SetBool(so, "m_ImportHiddenLayers", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            var def = importer.GetImporterPlatformSettings(BuildTarget.NoTarget);
            def.maxTextureSize = 4096;
            importer.SetImporterPlatformSettings(def);

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            if (!Directory.Exists(ReportFolder)) Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(Path.Combine(ReportFolder, "import.txt"), Describe(importer), Encoding.UTF8);
            Debug.Log("[KOJI-R1] İçe aktarma tamam.\n" + Describe(importer));
            return true;
        }

        [MenuItem("KOJI KAZE/Rig (R1)/2. Kemikleri ve ağırlıkları kur")]
        public static bool Rig()
        {
            var importer = AssetImporter.GetAtPath(PsdPath) as PSDImporter;
            if (importer == null) return Fail("Önce içe aktarma yapılmalı (PSD Importer bulunamadı).");

            var dp = (ISpriteEditorDataProvider)importer;
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            var characterProvider = dp.GetDataProvider<ICharacterDataProvider>();
            var boneProvider = dp.GetDataProvider<ISpriteBoneDataProvider>();
            var meshProvider = dp.GetDataProvider<ISpriteMeshDataProvider>();
            if (characterProvider == null || boneProvider == null || meshProvider == null)
                return Fail("Karakter/kemik/mesh veri sağlayıcısı yok (karakter modu kapalı olabilir).");

            var cd = characterProvider.GetCharacterData();

            // 1) Karakter kemikleri (tuval pikseli, sol alt başlangıç, y yukarı).
            var defs = KojiRigDefinition.Bones;
            var index = new Dictionary<string, int>();
            for (int i = 0; i < defs.Length; i++) index[defs[i].Name] = i;
            var worldPos = new Vector2[defs.Length];
            var worldRot = new Quaternion[defs.Length];
            var spriteBones = new SpriteBone[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var b = defs[i];
                Vector2 s = KojiRigDefinition.ToCanvas(b.StartA), e = KojiRigDefinition.ToCanvas(b.EndA);
                Vector2 d = e - s;
                worldPos[i] = s;
                worldRot[i] = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                int parent = b.Parent == null ? -1 : index[b.Parent];
                Vector3 pos;
                Quaternion rot;
                if (parent < 0)
                {
                    pos = s;
                    rot = worldRot[i];
                }
                else
                {
                    var inv = Quaternion.Inverse(worldRot[parent]);
                    pos = inv * (Vector3)(s - worldPos[parent]);
                    rot = inv * worldRot[i];
                }
                spriteBones[i] = new SpriteBone
                {
                    name = KojiRigDefinition.ObjectName(b.Name),
                    guid = DeterministicGuid(b.Name),
                    parentId = parent,
                    position = new Vector3(pos.x, pos.y, 0f),
                    rotation = rot,
                    length = d.magnitude,
                    color = BoneColor(b.Name)
                };
            }
            cd.bones = spriteBones;
            cd.pivot = new Vector2(KojiRigDefinition.PivotA.x / KojiRigDefinition.CanvasWidth,
                (KojiRigDefinition.CanvasHeight - KojiRigDefinition.PivotA.y) / KojiRigDefinition.CanvasHeight);

            // 2) Parçalar: her sprite tek kemiğe %100 bağlı, dikdörtgen mesh.
            var log = new StringBuilder();
            var unmapped = new List<string>();
            var parts = cd.parts;
            for (int p = 0; p < parts.Length; p++)
            {
                var rect = rects.FirstOrDefault(r => r.spriteID.ToString() == parts[p].spriteId);
                if (rect == null) continue;
                string layer = rect.name;
                if (KojiRigDefinition.IgnoredLayers.Contains(layer))
                {
                    parts[p].bones = new int[0];
                    log.AppendLine($"  {layer}: atlandı (kullanılmayan katman)");
                    continue;
                }
                if (!KojiRigDefinition.LayerBone.TryGetValue(layer, out string boneName))
                {
                    unmapped.Add(layer);
                    continue;
                }
                int bi = index[boneName];
                parts[p].bones = new[] { bi };

                Vector2 partPos = parts[p].spritePosition.position;
                var local = new SpriteBone
                {
                    name = spriteBones[bi].name,
                    guid = spriteBones[bi].guid,
                    parentId = -1,
                    position = (Vector3)(worldPos[bi] - partPos),
                    rotation = worldRot[bi],
                    length = spriteBones[bi].length,
                    color = spriteBones[bi].color
                };
                boneProvider.SetBones(rect.spriteID, new List<SpriteBone> { local });

                float w = rect.rect.width, h = rect.rect.height;
                var weight = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
                meshProvider.SetVertices(rect.spriteID, new[]
                {
                    new Vertex2DMetaData { position = new Vector2(0f, 0f), boneWeight = weight },
                    new Vertex2DMetaData { position = new Vector2(w, 0f), boneWeight = weight },
                    new Vertex2DMetaData { position = new Vector2(w, h), boneWeight = weight },
                    new Vertex2DMetaData { position = new Vector2(0f, h), boneWeight = weight },
                });
                meshProvider.SetIndices(rect.spriteID, new[] { 0, 1, 2, 0, 2, 3 });
                meshProvider.SetEdges(rect.spriteID, new[]
                {
                    new Vector2Int(0, 1), new Vector2Int(1, 2), new Vector2Int(2, 3), new Vector2Int(3, 0)
                });
                log.AppendLine($"  {layer} → {boneName} (parça konumu {partPos}, boyut {w}×{h})");
            }
            if (unmapped.Count > 0) return Fail("Eşlenmemiş katmanlar: " + string.Join(", ", unmapped));

            cd.parts = parts;
            characterProvider.SetCharacterData(cd);
            dp.Apply();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            string summary = $"[KOJI-R1] Rig kuruldu: {spriteBones.Length} kemik, {parts.Length} parça.\n{log}" +
                             "\n" + VerifyPrefab();
            File.WriteAllText(Path.Combine(ReportFolder, "rig.txt"), summary, Encoding.UTF8);
            Debug.Log(summary);
            return true;
        }

        [MenuItem("KOJI KAZE/Rig (R1)/3. Test sahnesini kur")]
        public static bool BuildScene()
        {
            var prefab = LoadPrefab();
            if (prefab == null) return Fail("Rig prefab'ı bulunamadı; önce 1 ve 2 çalıştırılmalı.");
            if (File.Exists(ScenePath)) return Fail($"{ScenePath} zaten var; üzerine yazılmadı.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f; // oyundaki kamera yüksekliği (11 birim)
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.66f, 0.55f);
            camGo.transform.position = new Vector3(0f, 2.5f, -10f);

            // Gerçek oyun ölçeğinde 3 Koji (biri durgun A-pose, ikisi eklem egzersizinde) — çizim maliyetini ölçmek için.
            for (int i = 0; i < 3; i++)
            {
                var koji = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                koji.name = i == 0 ? "Koji_Rig_Rest" : $"Koji_Rig_Exercise_{i}";
                koji.transform.position = new Vector3(-3f + 3f * i, 0f, 0f);
                if (i > 0)
                {
                    var ex = koji.AddComponent<KojiKaze.Presentation.Rig.RigJointExerciser>();
                    ex.phaseOffset = i * 0.37f;
                }
            }

            var probes = new GameObject("RigTestProbe");
            probes.AddComponent<KojiKaze.Presentation.Rig.RigTestProbe>();
            probes.AddComponent<KojiKaze.Presentation.PerformanceProbe>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes/Tests");
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[KOJI-R1] Test sahnesi: {ScenePath} ({(saved ? "kaydedildi" : "KAYDEDİLEMEDİ")}).");
            return saved;
        }

        // ---------------------------------------------------------------- doğrulama ve rapor

        public static GameObject LoadPrefab() => AssetDatabase.LoadAssetAtPath<GameObject>(PsdPath);

        public static void DumpFromCommandLine()
        {
            var prefab = LoadPrefab();
            var sb = new StringBuilder();
            if (prefab != null) Dump(prefab.transform, 0, sb);
            sb.AppendLine(VerifyPrefab());
            File.WriteAllText(Path.Combine(ReportFolder, "hierarchy.txt"), sb.ToString(), Encoding.UTF8);
            Exit(prefab != null);
        }

        static void Dump(Transform t, int depth, StringBuilder sb)
        {
            var comps = string.Join(",", t.GetComponents<Component>().Where(c => !(c is Transform)).Select(c => c.GetType().Name));
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name} lp=({t.localPosition.x:F3},{t.localPosition.y:F3}) rz={t.localEulerAngles.z:F1} [{comps}]");
            foreach (Transform c in t) Dump(c, depth + 1, sb);
        }

        public static string VerifyPrefab()
        {
            var prefab = LoadPrefab();
            if (prefab == null) return "Prefab yok.";
            var sb = new StringBuilder();
            var skins = prefab.GetComponentsInChildren<SpriteSkin>(true);
            var renderers = prefab.GetComponentsInChildren<SpriteRenderer>(true);
            sb.AppendLine($"Prefab '{prefab.name}': {renderers.Length} SpriteRenderer, {skins.Length} SpriteSkin.");
            foreach (var b in KojiRigDefinition.Bones)
            {
                var t = FindDeep(prefab.transform, KojiRigDefinition.ObjectName(b.Name));
                string parent = t == null || t.parent == null ? "—" : t.parent.name;
                string expected = b.Parent == null ? "(kök)" : KojiRigDefinition.ObjectName(b.Parent);
                Vector2 u = KojiRigDefinition.ToUnits(b.StartA);
                string pos = t == null ? "YOK" : $"({t.position.x:F3}, {t.position.y:F3}) beklenen ({u.x:F3}, {u.y:F3})";
                sb.AppendLine($"  kemik {b.Name}: ebeveyn {parent} (beklenen {expected}) konum {pos}{(b.Estimated ? " [tahmini]" : "")}");
            }
            foreach (var s in skins)
            {
                var bones = s.boneTransforms;
                string names = bones == null ? "—" : string.Join(",", bones.Select(x => x == null ? "null" : x.name));
                sb.AppendLine($"  skin {s.name}: kemikler [{names}] kök {(s.rootBone == null ? "null" : s.rootBone.name)}");
            }
            return sb.ToString();
        }

        static string Describe(PSDImporter importer)
        {
            var sb = new StringBuilder();
            var dp = (ISpriteEditorDataProvider)importer;
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            var cdp = dp.GetDataProvider<ICharacterDataProvider>();
            var tex = AssetDatabase.LoadAllAssetsAtPath(PsdPath).OfType<Texture2D>().FirstOrDefault();
            sb.AppendLine($"Doku: {(tex == null ? "yok" : $"{tex.width}×{tex.height} {tex.format}")}, sprite: {rects.Length}, PPU {importer.spritePixelsPerUnit}");
            if (cdp != null)
            {
                var cd = cdp.GetCharacterData();
                sb.AppendLine($"Tuval: {cd.dimension}, pivot {cd.pivot}, parça {cd.parts?.Length ?? 0}, kemik {cd.bones?.Length ?? 0}");
                if (cd.parts != null)
                    foreach (var p in cd.parts)
                    {
                        var r = rects.FirstOrDefault(x => x.spriteID.ToString() == p.spriteId);
                        sb.AppendLine($"  {(r == null ? p.spriteId : r.name)}: konum {p.spritePosition.position} boyut {p.spritePosition.size}");
                    }
            }
            return sb.ToString();
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        static void SetBool(SerializedObject so, string prop, bool value)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.boolValue = value;
            else Debug.LogWarning($"[KOJI-R1] PSD Importer alanı bulunamadı: {prop}");
        }

        static string DeterministicGuid(string name)
        {
            using (var md5 = MD5.Create())
            {
                byte[] h = md5.ComputeHash(Encoding.UTF8.GetBytes("KojiRig/" + name));
                return new GUID(BitConverter.ToString(h).Replace("-", "").ToLowerInvariant()).ToString();
            }
        }

        static Color32 BoneColor(string name)
        {
            if (name.StartsWith("Scarf") || name.StartsWith("BandTail")) return new Color32(255, 140, 0, 255);
            if (name.StartsWith("Hair")) return new Color32(140, 120, 255, 255);
            if (name.EndsWith("_R")) return new Color32(80, 200, 255, 255);
            if (name.EndsWith("_L")) return new Color32(255, 90, 160, 255);
            return new Color32(230, 230, 230, 255);
        }

        static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
        }

        static bool Fail(string message)
        {
            Debug.LogError("[KOJI-R1] " + message);
            return false;
        }
    }
}
