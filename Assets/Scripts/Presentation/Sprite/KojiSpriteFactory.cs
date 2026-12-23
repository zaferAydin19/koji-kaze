using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Presentation.SpriteFrames
{
    /// <summary>
    /// Kare kare sprite Koji'nin sunum hiyerarşisini kurar (ART_PIPELINE.md §5):
    /// <code>
    /// Koji
    /// └─ PresentationSprite   ← KojiAnimationDriver (dönüş kodla yapılmaz)
    ///    └─ Squash            ← ayak pivotlu ölçek (destekleyici efekt)
    ///       └─ Sprite         ← tek SpriteRenderer + Animator (klipler yalnızca sprite değiştirir)
    /// </code>
    /// Atkı ve kafa bandı uçları karelerin içindedir; ClothChain eklenmez.
    /// </summary>
    public static class KojiSpriteFactory
    {
        public const string RootName = "PresentationSprite";
        public const int SortingOrder = 25;

        public sealed class Result
        {
            public GameObject Root;
            public KojiAnimationDriver Driver;
            public Animator Animator;
            public SpriteRenderer Renderer;
            public Transform Squash;
        }

        public static Result Build(KojiController koji, KojiPresentationSettings settings,
            RuntimeAnimatorController animatorController, Sprite initialSprite)
        {
            var root = new GameObject(RootName);
            root.transform.SetParent(koji.transform, false);

            var squash = new GameObject("Squash").transform;
            squash.SetParent(root.transform, false);

            var spriteObject = new GameObject("Sprite");
            spriteObject.transform.SetParent(squash, false);
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = initialSprite;
            renderer.sortingOrder = SortingOrder;

            var animator = spriteObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal; // zaman ölçeğiyle durur (hit-stop)

            var driver = root.AddComponent<KojiAnimationDriver>();
            driver.Bind(koji, settings, animator, squash, renderer, useCodeRotation: false);

            // Bind çağrısı OnEnable'dan sonra yapıldığı için olay aboneliklerini yenile.
            root.SetActive(false);
            root.SetActive(true);

            return new Result { Root = root, Driver = driver, Animator = animator, Renderer = renderer, Squash = squash };
        }
    }
}
