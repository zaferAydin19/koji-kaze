using System.Collections.Generic;
using UnityEngine;

namespace KojiKaze.EditorTools.Rig
{
    /// <summary>
    /// Koji skeletal rig tanımı: sağa bakan profil (OD-15, 2026-12-24; ART_PIPELINE.md §9.12).
    /// Kaynak: ArtSource/Koji/Rig/Koji_Profile_v001.psd (Tools/ArtPrep ile parça sayfasından üretildi).
    /// Koordinatlar A sistemindedir: 700 × 760 tuval, sol üst başlangıç, y aşağı, piksel. 375 px = 1 birim
    /// (karakter ≈ 624 px ≈ 1,66 birim; çarpışma kutusu 1,6).
    /// </summary>
    public static class KojiRigDefinition
    {
        public const int CanvasWidth = 700;
        public const int CanvasHeight = 760;
        public const float PixelsPerUnit = 375f;

        /// <summary>
        /// Kemik nesnelerinin ad öneki. Kemik adı bir katman adıyla aynı olursa PSD Importer kemiğe "_1" ekler;
        /// tek tip önek bu çakışmayı önler ve animasyon yollarını sabit tutar (ör. `B_Head`).
        /// </summary>
        public const string BonePrefix = "B_";

        public static string ObjectName(string bone) => BonePrefix + bone;

        /// <summary>Ayak pivotu (A sistemi): iki ayakkabının ortası, taban satırı. Rig'in kökü ve prefab orijini.</summary>
        public static readonly Vector2 PivotA = new Vector2(430f, 664f);

        public sealed class Bone
        {
            public readonly string Name;
            public readonly string Parent;
            public readonly Vector2 StartA;
            public readonly Vector2 EndA;
            /// <summary>Konumu tahmini (bağlı katmanı yok veya ikincil hareket zinciri henüz ayarlanmadı).</summary>
            public readonly bool Estimated;

            public Bone(string name, string parent, float sx, float sy, float ex, float ey, bool estimated = false)
            {
                Name = name;
                Parent = parent;
                StartA = new Vector2(sx, sy);
                EndA = new Vector2(ex, ey);
                Estimated = estimated;
            }
        }

        /// <summary>35 kemik, ebeveynler önce gelecek sırada. Eklemler katman yerleşiminden ölçüldü
        /// (ArtSource/Koji/Rig/Checks/koji-profile-psd-report_v001.txt).</summary>
        public static readonly Bone[] Bones =
        {
            new Bone("Root", null, 430, 664, 430, 560),
            new Bone("Spin", "Root", 430, 560, 428, 468),
            new Bone("Hips", "Spin", 428, 468, 422, 410),
            new Bone("Spine", "Hips", 422, 410, 418, 332),
            new Bone("Neck", "Spine", 418, 332, 416, 300),
            new Bone("Head", "Neck", 416, 300, 416, 60),
            new Bone("Hair_1", "Head", 330, 140, 260, 110, true),
            new Bone("Hair_2", "Hair_1", 260, 110, 200, 100, true),
            new Bone("Hair_3", "Hair_2", 200, 100, 150, 95, true),
            new Bone("Hair_Front", "Head", 480, 180, 500, 250, true),
            new Bone("BandTail_U_1", "Head", 300, 235, 230, 225),
            new Bone("BandTail_U_2", "BandTail_U_1", 230, 225, 160, 225, true),
            new Bone("BandTail_U_3", "BandTail_U_2", 160, 225, 90, 235, true),
            new Bone("BandTail_L_1", "Head", 300, 250, 240, 290, true),
            new Bone("BandTail_L_2", "BandTail_L_1", 240, 290, 170, 330, true),
            new Bone("BandTail_L_3", "BandTail_L_2", 170, 330, 100, 365, true),
            new Bone("Scarf_1", "Spine", 335, 330, 290, 335, true),
            new Bone("Scarf_2", "Scarf_1", 290, 335, 245, 340, true),
            new Bone("Scarf_3", "Scarf_2", 245, 340, 200, 345, true),
            new Bone("Scarf_4", "Scarf_3", 200, 345, 155, 350, true),
            new Bone("Scarf_5", "Scarf_4", 155, 350, 110, 355, true),
            new Bone("Scarf_6", "Scarf_5", 110, 355, 65, 360, true),
            new Bone("Scabbard", "Spine", 420, 335, 260, 500),
            new Bone("UpperArm_R", "Spine", 424, 342, 424, 395),
            new Bone("Forearm_R", "UpperArm_R", 424, 395, 468, 428),
            new Bone("Hand_R", "Forearm_R", 468, 428, 512, 458),
            new Bone("UpperArm_L", "Spine", 366, 342, 366, 396),
            new Bone("Forearm_L", "UpperArm_L", 366, 396, 404, 430),
            new Bone("Hand_L", "Forearm_L", 404, 430, 446, 462),
            new Bone("Thigh_R", "Hips", 430, 465, 430, 540),
            new Bone("Shin_R", "Thigh_R", 430, 540, 430, 611),
            new Bone("Foot_R", "Shin_R", 430, 611, 495, 652),
            new Bone("Thigh_L", "Hips", 380, 468, 380, 545),
            new Bone("Shin_L", "Thigh_L", 380, 545, 380, 608),
            new Bone("Foot_L", "Shin_L", 380, 608, 445, 650),
        };

        /// <summary>PSD katmanı → bağlı kemik. Her parça tek kemiğe %100 bağlıdır (21 katman).</summary>
        public static readonly Dictionary<string, string> LayerBone = new Dictionary<string, string>
        {
            { "BandTails", "BandTail_U_1" },
            { "Hand_L", "Hand_L" }, { "Forearm_L", "Forearm_L" }, { "UpperArm_L", "UpperArm_L" },
            { "Foot_L", "Foot_L" }, { "Shin_L", "Shin_L" }, { "Thigh_L", "Thigh_L" },
            { "Scabbard", "Scabbard" }, { "Hair_Back", "Head" }, { "Torso", "Spine" }, { "Belt", "Hips" },
            { "Foot_R", "Foot_R" }, { "Shin_R", "Shin_R" }, { "Thigh_R", "Thigh_R" },
            { "Head", "Head" }, { "Hair", "Head" }, { "Headband", "Head" },
            { "Hand_R", "Hand_R" }, { "Forearm_R", "Forearm_R" }, { "UpperArm_R", "UpperArm_R" },
            { "Scarf_Wrap", "Spine" },
        };

        /// <summary>Rig'e alınmayan (boş veya kullanılmayan) katmanlar.</summary>
        public static readonly HashSet<string> IgnoredLayers = new HashSet<string> { "HeadbandSymbol" };

        /// <summary>Eklem testi: (dönen kemik, eklem adı). Eklem noktası kemiğin başlangıcıdır.</summary>
        public static readonly string[][] JointTests =
        {
            new[] { "Spine", "Bel" }, new[] { "Neck", "Boyun" },
            new[] { "UpperArm_R", "Omuz_R" }, new[] { "Forearm_R", "Dirsek_R" }, new[] { "Hand_R", "Bilek_R" },
            new[] { "UpperArm_L", "Omuz_L" }, new[] { "Forearm_L", "Dirsek_L" }, new[] { "Hand_L", "Bilek_L" },
            new[] { "Thigh_R", "Kalca_R" }, new[] { "Shin_R", "Diz_R" }, new[] { "Foot_R", "AyakBilegi_R" },
            new[] { "Thigh_L", "Kalca_L" }, new[] { "Shin_L", "Diz_L" }, new[] { "Foot_L", "AyakBilegi_L" },
        };

        /// <summary>A sistemi → karakter (tuval) pikseli: sol alt başlangıç, y yukarı.</summary>
        public static Vector2 ToCanvas(Vector2 a) => new Vector2(a.x, CanvasHeight - a.y);

        /// <summary>A sistemi → rig birimi (pivot başlangıç, y yukarı).</summary>
        public static Vector2 ToUnits(Vector2 a) => new Vector2(a.x - PivotA.x, PivotA.y - a.y) / PixelsPerUnit;

        public static Bone Find(string name)
        {
            foreach (var b in Bones) if (b.Name == name) return b;
            return null;
        }
    }
}
