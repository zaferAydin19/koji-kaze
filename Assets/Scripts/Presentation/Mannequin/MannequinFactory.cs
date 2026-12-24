using System.Collections.Generic;
using KojiKaze.Player;
using UnityEngine;

namespace KojiKaze.Presentation.Mannequin
{
    /// <summary>
    /// GEÇİCİ (Faz 04): Parçalı maket Koji'yi kodla kurar. Son sanat değildir; doğru oranlar ve renk blokları ile
    /// animasyon hattını test eder. Hiyerarşi ART_PIPELINE.md §5'teki gibidir:
    /// Presentation (KojiAnimationDriver) → Squash → Spin → Rig (Animator) → Hips → …
    /// Atkı ve kafa bandı uçları Presentation altında ayrı nesnelerdir (dünya koordinatında çizilir).
    /// </summary>
    public static class MannequinFactory
    {
        public static readonly Color Navy = new Color(0.13f, 0.17f, 0.36f);
        public static readonly Color NavyDark = new Color(0.08f, 0.10f, 0.22f);
        public static readonly Color Black = new Color(0.07f, 0.08f, 0.11f);
        public static readonly Color BlackSoft = new Color(0.12f, 0.12f, 0.16f);
        public static readonly Color Skin = new Color(0.98f, 0.82f, 0.68f);
        public static readonly Color EyeWhite = new Color(1f, 1f, 1f);
        public static readonly Color Pupil = new Color(0.05f, 0.05f, 0.08f);
        public static readonly Color ScarfOrange = new Color(1.00f, 0.42f, 0.10f);
        public static readonly Color Headband = new Color(0.93f, 0.93f, 0.96f);

        // Çizim sırası (arkadan öne) — ART_PIPELINE.md §3.
        public const int OrderLegBack = 20;
        public const int OrderArmBack = 21;
        public const int OrderScarf = 22;
        public const int OrderTorso = 23;
        public const int OrderBelt = 24;
        public const int OrderNeckWrap = 25;
        public const int OrderHeadbandTails = 26;
        public const int OrderHead = 27;
        public const int OrderFace = 28;
        public const int OrderEyes = 29;
        public const int OrderPupils = 30;
        public const int OrderHeadband = 31;
        public const int OrderLegFront = 32;
        public const int OrderArmFront = 33;

        public sealed class Result
        {
            public GameObject Root;
            public KojiAnimationDriver Driver;
            public Animator Animator;
            public ClothChain Scarf;
            public ClothChain[] HeadbandTails;
        }

        public static Result Build(KojiController koji, KojiPresentationSettings settings, Sprite square,
            RuntimeAnimatorController animatorController, Material lineMaterial)
        {
            var renderers = new List<SpriteRenderer>();

            var root = new GameObject("Presentation");
            root.transform.SetParent(koji.transform, false);

            var squash = Child("Squash", root.transform, Vector2.zero);
            var spin = Child("Spin", squash, new Vector2(0f, 0.8f));
            var rig = Child("Rig", spin, new Vector2(0f, -0.8f));
            var animator = rig.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;

            var hips = Child("Hips", rig, new Vector2(0f, MannequinLayout.HipsY));

            Limb("LegBack", hips, new Vector2(0.05f, 0f), new Vector2(0.19f, MannequinLayout.LegLength), NavyDark,
                OrderLegBack, square, renderers);
            Limb("LegFront", hips, new Vector2(-0.04f, 0f), new Vector2(0.20f, MannequinLayout.LegLength), Navy,
                OrderLegFront, square, renderers);
            var torso = Child("Torso", hips, Vector2.zero);
            Box("TorsoSprite", torso, new Vector2(0f, MannequinLayout.TorsoLength * 0.5f + 0.01f),
                new Vector2(0.48f, MannequinLayout.TorsoLength + 0.06f), Navy, OrderTorso, square, renderers);
            Box("Belt", torso, new Vector2(0f, 0.05f), new Vector2(0.50f, 0.07f), Black, OrderBelt, square, renderers);

            Limb("ArmBack", torso, new Vector2(0.03f, MannequinLayout.ShoulderY), new Vector2(0.12f, MannequinLayout.ArmLength),
                Black, OrderArmBack, square, renderers);
            Limb("ArmFront", torso, new Vector2(-0.03f, MannequinLayout.ShoulderY), new Vector2(0.13f, MannequinLayout.ArmLength),
                BlackSoft, OrderArmFront, square, renderers);

            var neck = Child("Neck", torso, new Vector2(0f, MannequinLayout.TorsoLength));
            Box("NeckWrap", neck, new Vector2(-0.01f, 0.0f), new Vector2(0.46f, 0.11f), ScarfOrange, OrderNeckWrap, square,
                renderers);
            var scarfAnchor = Child("ScarfAnchor", neck, new Vector2(-0.20f, 0.0f));

            var head = Child("Head", neck, new Vector2(0f, 0.02f));
            Box("HeadSprite", head, new Vector2(0f, 0.23f), new Vector2(0.50f, 0.46f), Navy, OrderHead, square, renderers);
            Box("Face", head, new Vector2(0.06f, 0.24f), new Vector2(0.40f, 0.16f), Skin, OrderFace, square, renderers);
            Box("EyeBack", head, new Vector2(0.03f, 0.25f), new Vector2(0.09f, 0.11f), EyeWhite, OrderEyes, square, renderers);
            Box("EyeFront", head, new Vector2(0.17f, 0.25f), new Vector2(0.10f, 0.12f), EyeWhite, OrderEyes, square, renderers);
            Box("PupilBack", head, new Vector2(0.05f, 0.245f), new Vector2(0.045f, 0.075f), Pupil, OrderPupils, square, renderers);
            Box("PupilFront", head, new Vector2(0.195f, 0.245f), new Vector2(0.05f, 0.08f), Pupil, OrderPupils, square, renderers);
            Box("Headband", head, new Vector2(0f, 0.37f), new Vector2(0.52f, 0.075f), Headband, OrderHeadband, square, renderers);
            var tailAnchorUpper = Child("TailAnchorUpper", head, new Vector2(-0.25f, 0.385f));
            var tailAnchorLower = Child("TailAnchorLower", head, new Vector2(-0.25f, 0.355f));

            var driver = root.AddComponent<KojiAnimationDriver>();
            driver.Bind(koji, settings, animator, squash, spin, rig, renderers.ToArray());

            var scarf = Chain("Scarf", root.transform, settings, ClothChain.ChainKind.Scarf, scarfAnchor, koji, 0f,
                OrderScarf, lineMaterial);
            var tails = new[]
            {
                Chain("HeadbandTailUpper", root.transform, settings, ClothChain.ChainKind.HeadbandTail, tailAnchorUpper,
                    koji, 0f, OrderHeadbandTails, lineMaterial),
                Chain("HeadbandTailLower", root.transform, settings, ClothChain.ChainKind.HeadbandTail, tailAnchorLower,
                    koji, 1.7f, OrderHeadbandTails, lineMaterial)
            };

            // Bind çağrıları OnEnable'dan sonra yapıldığı için olay aboneliklerini yenile.
            root.SetActive(false);
            root.SetActive(true);

            return new Result { Root = root, Driver = driver, Animator = animator, Scarf = scarf, HeadbandTails = tails };
        }

        static Transform Child(string name, Transform parent, Vector2 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        /// <summary>Eklem noktasından aşağı uzanan uzuv: eklem dönerken sprite onunla döner.</summary>
        static void Limb(string name, Transform parent, Vector2 joint, Vector2 size, Color color, int order, Sprite square,
            List<SpriteRenderer> renderers)
        {
            var jointTransform = Child(name, parent, joint);
            Box(name + "Sprite", jointTransform, new Vector2(0f, -size.y * 0.5f + size.x * 0.25f), size, color, order,
                square, renderers);
        }

        static void Box(string name, Transform parent, Vector2 center, Vector2 size, Color color, int order, Sprite square,
            List<SpriteRenderer> renderers)
        {
            var t = Child(name, parent, center);
            t.localScale = new Vector3(size.x, size.y, 1f);
            var sr = t.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
            renderers.Add(sr);
        }

        /// <summary>Atkı / kafa bandı ucu şeridi (rig Koji de kullanır).</summary>
        internal static ClothChain Chain(string name, Transform parent, KojiPresentationSettings settings,
            ClothChain.ChainKind kind, Transform anchor, KojiController koji, float phase, int order, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sortingOrder = order;
            line.positionCount = 0;
            if (material != null) line.sharedMaterial = material;
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null) line.sharedMaterial = new Material(shader);
            }

            var chain = go.AddComponent<ClothChain>();
            chain.Bind(settings, kind, anchor, koji, phase);
            return chain;
        }
    }
}
