using System.Collections.Generic;
using KojiKaze.Player;
using KojiKaze.Presentation.Mannequin;
using UnityEngine;
using UnityEngine.Rendering;

namespace KojiKaze.Presentation.Rig
{
    /// <summary>
    /// Skeletal rig Koji'yi oyundaki Koji'ye bağlar (OD-15 revizyon 2). Maketle aynı sunum hiyerarşisi kullanılır:
    /// PresentationRig (KojiAnimationDriver) → Squash → Spin → Rig (Animator, SortingGroup) → KojiRig (PSD prefab'ı).
    ///
    /// Rig: sağa bakan profil PSD (Koji_Profile.psd, 2026-12-24). Yeni sürüm geldiğinde
    /// aynı kemik adlarıyla değiştirilir; sürücü, Animator, şeritler ve entegrasyon aynen kalır.
    /// Kafa bandı uçları PSD'de çizilidir (BandTails katmanı). Atkı kuyruğu parça sayfasında olmadığı için
    /// mevcut şerit (ClothChain) ile çizilir; bağlantı noktası rig'in Scarf_1 kemiğidir.
    /// </summary>
    public static class KojiRigFactory
    {
        /// <summary>Rig ölçeği: profil PSD 375 PPU ile içe aktarılır, karakter ≈ 1,66 birim (çarpışma kutusu 1,6); ek ölçek yok.</summary>
        public const float RigScale = 1f;
        public const string RootName = "PresentationRig";
        public const string RigInstanceName = "KojiRig";
        public const int SortingOrder = 20;
        public const int RibbonOrder = SortingOrder - 1;

        public sealed class Result
        {
            public GameObject Root;
            public KojiAnimationDriver Driver;
            public Animator Animator;
            public ClothChain Scarf;
            public ClothChain[] HeadbandTails;
        }

        /// <param name="rigInstance">Sahneye eklenmiş PSD prefab örneği (Editor'da PrefabUtility ile).</param>
        public static Result Build(KojiController koji, KojiPresentationSettings settings, GameObject rigInstance,
            RuntimeAnimatorController animatorController, Material lineMaterial)
        {
            float center = koji.Movement != null ? koji.Movement.bodySize.y * 0.5f : 0.8f;

            var root = new GameObject(RootName);
            root.transform.SetParent(koji.transform, false);
            var squash = Child("Squash", root.transform, Vector2.zero);
            var spin = Child("Spin", squash, new Vector2(0f, center));
            var rig = Child("Rig", spin, new Vector2(0f, -center));

            var group = rig.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrder;

            var animator = rig.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;

            rigInstance.name = RigInstanceName;
            rigInstance.transform.SetParent(rig, false);
            rigInstance.transform.localPosition = Vector3.zero;
            rigInstance.transform.localRotation = Quaternion.identity;
            rigInstance.transform.localScale = new Vector3(RigScale, RigScale, 1f);

            animator.Rebind(); // rig nesnesi Animator'dan sonra eklendi: kemik yollarını yeniden bağla.

            var renderers = new List<SpriteRenderer>(rigInstance.GetComponentsInChildren<SpriteRenderer>(true));

            var driver = root.AddComponent<KojiAnimationDriver>();
            driver.Bind(koji, settings, animator, squash, spin, rig, renderers.ToArray());

            var scarfAnchor = RigJointExerciser.FindDeep(rigInstance.transform, RigJointExerciser.BonePrefix + "Scarf_1");

            ClothChain scarf = null;
            var tails = new List<ClothChain>();
            if (scarfAnchor != null)
                scarf = MannequinFactory.Chain("Scarf", root.transform, settings, ClothChain.ChainKind.Scarf, scarfAnchor,
                    koji, 0f, RibbonOrder, lineMaterial);

            // Bind çağrıları OnEnable'dan sonra yapıldığı için olay aboneliklerini yenile.
            root.SetActive(false);
            root.SetActive(true);

            return new Result { Root = root, Driver = driver, Animator = animator, Scarf = scarf, HeadbandTails = tails.ToArray() };
        }

        static Transform Child(string name, Transform parent, Vector2 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }
    }
}
