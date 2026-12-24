using System.Collections.Generic;
using KojiKaze.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace KojiKaze.Presentation.Koji3D
{
    /// <summary>
    /// R2 (Koji 3D): 3D model örneğini Koji'nin görsel katmanı olarak kurar. Hiyerarşi, maket ve 2D rig ile aynıdır,
    /// böylece KojiAnimationDriver değişmeden çalışır:
    ///   PresentationModel3D → Squash (ayak pivotlu) → Spin (gövde merkezi) → Rig (SortingGroup) → model (Animator)
    /// Model -Z'ye bakar (Blender -Y); Y ekseninde -90° döndürülerek sağa (+X) baktırılır. Yakın taraf = sağ taraf.
    /// Animator kök hareketi uygulamaz; Rigidbody2D, collider ve hareket motoru yalnızca KojiController'dadır.
    /// </summary>
    public static class Koji3DVisualFactory
    {
        public const string RootName = "PresentationModel3D";
        public const string RigName = "Rig";
        public const float FacingYaw = -90f;
        public const int SortingOrder = 20;

        public static readonly string[][] HairChains =
        {
            new[] { "Hair_Top_1", "Hair_Top_2" },
            new[] { "Hair_Back_1", "Hair_Back_2" },
            new[] { "Hair_Front_1", "Hair_Front_2" },
        };
        public static readonly string[][] BandChains =
        {
            new[] { "BandTail.L_1", "BandTail.L_2", "BandTail.L_3" },
            new[] { "BandTail.R_1", "BandTail.R_2", "BandTail.R_3" },
        };

        /// <summary>
        /// Takla kaldırma verisi (kurulumda modelden hesaplanır; bkz. KojiRollLift): dış sınıra yakın köşeler,
        /// mesh (bind) uzayındaki konumları ve köşe başına 4 deri etkisi.
        /// </summary>
        public sealed class RollData
        {
            public string[] BoneNames;
            public Matrix4x4[] Bindposes;
            public Vector3[] Points;
            public int[] InfluenceBone;
            public float[] InfluenceWeight;
        }

        public sealed class Result
        {
            public GameObject Root;
            public Animator Animator;
            public KojiAnimationDriver Driver;
            public readonly List<KojiSpringChain> Hair = new List<KojiSpringChain>();
            public readonly List<KojiSpringChain> Bands = new List<KojiSpringChain>();
            public SkinnedMeshRenderer Renderer;
            public KojiRollLift RollLift;
            public Koji3DStateTint Tint;
        }

        /// <param name="modelInstance">Model FBX'inin sahneye konmuş örneği (Animator + Humanoid Avatar).</param>
        /// <param name="roll">Takla kaldırma verisi; yoksa takla kaldırması uygulanmaz.</param>
        public static Result Build(KojiController koji, KojiPresentationSettings settings, GameObject modelInstance,
            RuntimeAnimatorController controller, Avatar avatar, Material material, RollData roll = null)
        {
            var existing = koji.transform.Find(RootName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var r = new Result();
            r.Root = new GameObject(RootName);
            r.Root.transform.SetParent(koji.transform, false);
            var squash = Child(r.Root.transform, "Squash");
            var spin = Child(squash, "Spin");
            var rig = Child(spin, RigName);
            var group = rig.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrder;

            modelInstance.name = "Koji3D_V001";
            modelInstance.transform.SetParent(rig, false);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.Euler(0f, FacingYaw, 0f);
            modelInstance.transform.localScale = Vector3.one;

            r.Animator = modelInstance.GetComponent<Animator>();
            if (r.Animator == null) r.Animator = modelInstance.AddComponent<Animator>();
            r.Animator.avatar = avatar;
            r.Animator.runtimeAnimatorController = controller;
            r.Animator.applyRootMotion = false;
            r.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            r.Animator.updateMode = AnimatorUpdateMode.Normal; // ölçekli zaman: timeScale = 0 animasyonu durdurur

            r.Renderer = modelInstance.GetComponentInChildren<SkinnedMeshRenderer>();
            if (r.Renderer != null)
            {
                if (material != null) r.Renderer.sharedMaterial = material;
                r.Renderer.shadowCastingMode = ShadowCastingMode.Off;
                r.Renderer.receiveShadows = false;
                r.Renderer.skinnedMotionVectors = false;
                r.Renderer.updateWhenOffscreen = false;
            }

            foreach (var chain in HairChains) r.Hair.Add(AddChain(modelInstance, chain, KojiSpringSettings.Hair));
            foreach (var chain in BandChains) r.Bands.Add(AddChain(modelInstance, chain, KojiSpringSettings.BandTail));

            r.Driver = r.Root.AddComponent<KojiAnimationDriver>();
            r.Driver.Bind(koji, settings, r.Animator, squash, spin, rig, new SpriteRenderer[0]);
            r.Tint = r.Root.AddComponent<Koji3DStateTint>();
            r.Tint.Configure(koji, r.Renderer);
            r.RollLift = r.Root.AddComponent<KojiRollLift>();
            if (roll != null)
            {
                var bones = new Transform[roll.BoneNames.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i] = FindDeep(modelInstance.transform, roll.BoneNames[i]);
                    if (bones[i] == null) throw new System.InvalidOperationException("Koji 3D kemiği yok: " + roll.BoneNames[i]);
                }
                r.RollLift.Configure(koji, squash, bones, roll.Bindposes, roll.Points, roll.InfluenceBone, roll.InfluenceWeight);
            }
            else r.RollLift.Configure(koji, squash, null, null, null, null, null);
            return r;
        }

        static KojiSpringChain AddChain(GameObject model, string[] names, KojiSpringSettings s)
        {
            var bones = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                bones[i] = FindDeep(model.transform, names[i]);
                if (bones[i] == null) throw new System.InvalidOperationException("Koji 3D kemiği yok: " + names[i]);
            }
            var chain = bones[0].gameObject.AddComponent<KojiSpringChain>();
            chain.Configure(bones, s);
            return chain;
        }

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
