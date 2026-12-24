using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KojiKaze.EditorTools.Koji3D
{
    /// <summary>
    /// R1 — Koji 3D V001 FBX'ini Humanoid ve Generic olarak içe aktarır, Avatar eşlemesini ve
    /// iki rig tipinde test kliplerinin ne kadar aynı oynadığını ölçer. Sahne, prefab veya
    /// Animator Controller oluşturmaz; klipler bellekte PlayableGraph ile örneklenir.
    /// Komut satırı: -executeMethod KojiKaze.EditorTools.Koji3D.Koji3DR1Probe.RunFromCommandLine
    /// </summary>
    public static class Koji3DR1Probe
    {
        public const string SourceFbx = "ArtSource/Koji3D/V001/Export/Koji3D_V001.fbx";
        public const string Folder = "Assets/Art/Characters/Koji3D/V001";
        public const string HumanoidPath = Folder + "/Koji3D_V001.fbx";
        public const string GenericPath = Folder + "/_R1Test/Koji3D_V001_Generic.fbx";
        public const string ReportPath = "Logs/Koji3D/r1-unity-report.txt";
        const float Fps = 24f;

        static readonly (string human, string bone)[] HumanMap =
        {
            ("Hips", "Hips"), ("Spine", "Spine"), ("Chest", "Chest"), ("Neck", "Neck"), ("Head", "Head"),
            ("LeftShoulder", "Shoulder.L"), ("LeftUpperArm", "UpperArm.L"), ("LeftLowerArm", "Forearm.L"), ("LeftHand", "Hand.L"),
            ("RightShoulder", "Shoulder.R"), ("RightUpperArm", "UpperArm.R"), ("RightLowerArm", "Forearm.R"), ("RightHand", "Hand.R"),
            ("LeftUpperLeg", "UpperLeg.L"), ("LeftLowerLeg", "LowerLeg.L"), ("LeftFoot", "Foot.L"),
            ("RightUpperLeg", "UpperLeg.R"), ("RightLowerLeg", "LowerLeg.R"), ("RightFoot", "Foot.R"),
        };

        static readonly string[] Probes =
        {
            "Hand.R", "Hand.L", "Forearm.R", "Foot.R", "Foot.L", "LowerLeg.R", "Head", "Chest",
            "Hair_Top_2", "Hair_Back_2", "BandTail.R_3", "BandTail.L_3", "Scabbard",
        };

        public static void RunFromCommandLine()
        {
            var log = new StringBuilder();
            try { Run(log); }
            catch (System.Exception e) { log.AppendLine("HATA: " + e); Debug.LogError(e); }
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, log.ToString(), new UTF8Encoding(true));
            Debug.Log("[KOJI3D-R1]\n" + log);
            EditorApplication.Exit(log.ToString().Contains("HATA") ? 1 : 0);
        }

        static void Run(StringBuilder log)
        {
            Copy(SourceFbx, HumanoidPath);
            Copy(SourceFbx, GenericPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // ---- Generic
            var gen = (ModelImporter)AssetImporter.GetAtPath(GenericPath);
            Common(gen);
            gen.animationType = ModelImporterAnimationType.Generic;
            gen.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            gen.SaveAndReimport();

            // ---- Humanoid: önce Unity'nin otomatik eşlemesi, sonra açık eşleme
            var hum = (ModelImporter)AssetImporter.GetAtPath(HumanoidPath);
            Common(hum);
            hum.animationType = ModelImporterAnimationType.Human;
            hum.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            hum.SaveAndReimport();
            var auto = hum.humanDescription.human;
            log.AppendLine($"Humanoid otomatik eşleme: {auto.Length} kemik eşlendi.");
            int autoOk = 0;
            foreach (var (h, b) in HumanMap)
            {
                var m = auto.FirstOrDefault(x => x.humanName == h);
                bool ok = m.boneName == b; if (ok) autoOk++;
                if (!ok) log.AppendLine($"  otomatik farklı: {h} -> '{m.boneName}' (beklenen {b})");
            }
            log.AppendLine($"  beklenen 19 eşlemeden {autoOk} tanesi otomatik doğru.");

            var desc = hum.humanDescription;
            desc.human = HumanMap.Select(p => new HumanBone
            {
                humanName = p.human, boneName = p.bone, limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
            hum.humanDescription = desc;
            hum.SaveAndReimport();

            var humAvatar = AssetDatabase.LoadAllAssetsAtPath(HumanoidPath).OfType<Avatar>().FirstOrDefault();
            var genAvatar = AssetDatabase.LoadAllAssetsAtPath(GenericPath).OfType<Avatar>().FirstOrDefault();
            log.AppendLine($"Humanoid Avatar: geçerli={humAvatar != null && humAvatar.isValid}, insan={humAvatar != null && humAvatar.isHuman}");
            log.AppendLine($"Generic Avatar: geçerli={genAvatar != null && genAvatar.isValid}, insan={genAvatar != null && genAvatar.isHuman}");

            // ---- Model bilgisi
            var humGo = AssetDatabase.LoadAssetAtPath<GameObject>(HumanoidPath);
            var smr = humGo.GetComponentInChildren<SkinnedMeshRenderer>();
            var b0 = smr.sharedMesh.bounds;
            log.AppendLine($"Mesh: {smr.sharedMesh.vertexCount} köşe, {smr.sharedMesh.triangles.Length / 3} üçgen, {smr.bones.Length} kemik, " +
                           $"materyal {smr.sharedMaterials.Length} ({string.Join(", ", smr.sharedMaterials.Select(m => m ? m.shader.name : "yok"))})");
            var inst0 = Object.Instantiate(humGo);
            var baked = new Mesh(); inst0.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(baked, true);
            var wb = baked.bounds;
            log.AppendLine($"Dinlenme pozu sınırları: min {wb.min:F3} max {wb.max:F3} (boy {wb.size.y:F3})");
            Vector3 P(string n) => FindDeep(inst0.transform, n).position;
            log.AppendLine($"Kemikler: Foot.R {P("Foot.R"):F3}, Foot.L {P("Foot.L"):F3}, Hand.R {P("Hand.R"):F3}, Head {P("Head"):F3}");
            var sm = inst0.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            float zMin = sm.vertices.Min(v => v.z), zMax = sm.vertices.Max(v => v.z);
            log.AppendLine($"Mesh z aralığı {zMin:F3}..{zMax:F3} (burun/kemer düğümü tarafı = karakterin önü; saç arkada daha uzun)");
            log.AppendLine($"Sağ el x işareti: {(P("Hand.R").x > 0 ? "+X" : "-X")} (Unity'de +Z'ye bakan karakter için sağ = +X)");
            Object.DestroyImmediate(baked); Object.DestroyImmediate(inst0);

            // ---- Klipler
            foreach (var path in new[] { GenericPath, HumanoidPath })
            {
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
                log.AppendLine($"{Path.GetFileName(path)} klipleri: {string.Join(", ", clips.Select(c => $"{c.name} ({c.length * Fps:F0} kare, humanMotion={c.humanMotion})"))}");
            }

            // ---- Generic ve Humanoid oynatma karşılaştırması (Generic = Blender'daki poz)
            var genGo = AssetDatabase.LoadAssetAtPath<GameObject>(GenericPath);
            foreach (var clipName in new[] { "R1_BendTests", "R1_ChainTests" })
            {
                var cg = FindClip(GenericPath, clipName); var ch = FindClip(HumanoidPath, clipName);
                if (cg == null || ch == null) { log.AppendLine($"HATA: {clipName} klibi bulunamadı"); continue; }
                log.AppendLine($"\n{clipName}: kare başına Humanoid - Generic kemik konum farkı (birim; karakter 1,6 birim)");
                int tests = Mathf.RoundToInt(cg.length * Fps / 10f) + 1;
                var worstAll = 0f;
                var rest = Sample(genGo, genAvatar, cg, 4 / Fps);
                for (int i = 0; i < tests; i++)
                {
                    float t = (i * 10 + 4) / Fps;
                    var pg = Sample(genGo, genAvatar, cg, t);
                    var ph = Sample(humGo, humAvatar, ch, t);
                    var parts = new List<string>(); float worst = 0; string wn = "";
                    foreach (var p in Probes)
                    {
                        float d = Vector3.Distance(pg[p], ph[p]);
                        if (d > worst) { worst = d; wn = p; }
                        if (d > 0.01f) parts.Add($"{p} {d:F3}");
                    }
                    worstAll = Mathf.Max(worstAll, worst);
                    float moved = 0; string mn = "";
                    foreach (var p in Probes) { float d = Vector3.Distance(pg[p], rest[p]); if (d > moved) { moved = d; mn = p; } }
                    log.AppendLine($"  test {i,2}: Generic hareket {moved:F3} ({mn}) | Humanoid farkı {worst:F3} ({wn}){(parts.Count > 0 ? "  >0,01: " + string.Join(", ", parts) : "")}");
                }
                log.AppendLine($"  {clipName} en büyük fark: {worstAll:F3}");
            }
        }

        static void Common(ModelImporter mi)
        {
            mi.globalScale = 1f; mi.useFileScale = true; mi.bakeAxisConversion = true;
            mi.importAnimation = true; mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
            mi.optimizeGameObjects = false; mi.importConstraints = false;
            mi.resampleCurves = false;
            mi.animationCompression = ModelImporterAnimationCompression.Off;
        }

        static void Copy(string src, string dst)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            if (File.Exists(dst)) { Debug.Log($"[KOJI3D-R1] {dst} zaten var, kopyalanmadı."); return; }
            File.Copy(src, dst);
        }

        static AnimationClip FindClip(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name.EndsWith(name));

        static Dictionary<string, Vector3> Sample(GameObject prefab, Avatar avatar, AnimationClip clip, float t)
        {
            var go = Object.Instantiate(prefab);
            var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            anim.avatar = avatar; anim.applyRootMotion = false;
            anim.Rebind();
            // Düzenleme modunda PlayableGraph pozu uygulamıyor; SampleAnimation Humanoid klipleri de
            // Animator'daki Avatar üzerinden çözer.
            clip.SampleAnimation(go, t);
            var res = new Dictionary<string, Vector3>();
            var root = go.transform;
            foreach (var p in Probes)
            {
                var tr = FindDeep(root, p);
                res[p] = tr != null ? root.InverseTransformPoint(tr.position) : Vector3.positiveInfinity;
            }
            Object.DestroyImmediate(go);
            return res;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }
    }
}
