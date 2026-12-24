using System.Collections.Generic;
using UnityEngine;

namespace KojiKaze.Presentation.Rig
{
    /// <summary>
    /// GEÇİCİ (R1): Rig test sahnesinde eklemleri sinüs dalgasıyla sallar. Animasyon değildir; Sprite Skin deformasyonunun
    /// cihazdaki maliyetini ölçmek ve eklemlerde boşluk olup olmadığını gözle görmek içindir. Oyun durumunu okumaz, yazmaz.
    /// </summary>
    public sealed class RigJointExerciser : MonoBehaviour
    {
        [Tooltip("Sallanma genliği (derece).")]
        [Range(0f, 60f)] public float amplitude = 30f;

        [Tooltip("Sallanma sıklığı (tur/sn).")]
        [Min(0f)] public float frequency = 0.6f;

        [Tooltip("Birden fazla Koji aynı anda farklı pozda olsun diye faz kaydırması (tur).")]
        public float phaseOffset;

        static readonly string[] Joints =
        {
            "Spine", "Neck", "UpperArm_R", "Forearm_R", "Hand_R", "UpperArm_L", "Forearm_L", "Hand_L",
            "Thigh_R", "Shin_R", "Foot_R", "Thigh_L", "Shin_L", "Foot_L",
            "Hair_1", "Hair_2", "Hair_3", "BandTail_U_1", "BandTail_U_2", "BandTail_U_3",
            "BandTail_L_1", "BandTail_L_2", "BandTail_L_3",
            "Scarf_1", "Scarf_2", "Scarf_3", "Scarf_4", "Scarf_5", "Scarf_6"
        };

        /// <summary>Kemik nesnelerinin ad öneki (KojiRigDefinition.BonePrefix ile aynı).</summary>
        public const string BonePrefix = "B_";

        readonly List<Transform> bones = new List<Transform>();
        readonly List<Quaternion> rest = new List<Quaternion>();

        public int BoundBoneCount => bones.Count;

        void Awake()
        {
            foreach (var name in Joints)
            {
                var t = FindDeep(transform, BonePrefix + name);
                if (t == null) continue;
                bones.Add(t);
                rest.Add(t.localRotation);
            }
        }

        void LateUpdate()
        {
            float t = Time.time * frequency + phaseOffset;
            for (int i = 0; i < bones.Count; i++)
            {
                float a = amplitude * Mathf.Sin((t + i * 0.13f) * Mathf.PI * 2f);
                bones[i].localRotation = rest[i] * Quaternion.Euler(0f, 0f, a);
            }
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
