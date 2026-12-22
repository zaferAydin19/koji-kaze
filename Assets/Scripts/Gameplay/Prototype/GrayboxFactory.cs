using KojiKaze.Obstacles;
using KojiKaze.Player;
using KojiKaze.Player.Input;
using KojiKaze.Player.Motor;
using UnityEngine;

namespace KojiKaze.Gameplay.Prototype
{
    /// <summary>
    /// GEÇİCİ (Faz 03): Koji'yi ve basit geometrik nesneleri kodla oluşturur.
    /// Editor'daki seviye kurucu ve otomatik testler aynı kodu kullanır.
    /// Tüm nesneler 1x1 birimlik kare sprite'ın ölçeklenmesiyle çizilir.
    /// </summary>
    public static class GrayboxFactory
    {
        public static readonly Color GroundColor = new Color(0.30f, 0.32f, 0.36f);
        public static readonly Color PlatformColor = new Color(0.40f, 0.45f, 0.55f);
        public static readonly Color HazardColor = new Color(0.85f, 0.15f, 0.15f);
        public static readonly Color LowHazardColor = new Color(0.60f, 0.10f, 0.30f);
        public static readonly Color FinishColor = new Color(0.20f, 0.80f, 0.35f);
        public static readonly Color ScarfColor = new Color(1.00f, 0.42f, 0.10f);

        /// <summary>Tehlikenin çarpışma alanının görselinden her kenarda ne kadar küçük olduğu (birim).</summary>
        public const float HazardInset = 0.06f;

        public static KojiController CreateKoji(Vector2 feetPosition, KojiMovementSettings movement,
            KojiInputSettings input, Sprite square, Transform parent = null)
        {
            var root = new GameObject("Koji");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = feetPosition;

            root.AddComponent<Rigidbody2D>();
            root.AddComponent<BoxCollider2D>();

            var hurtboxGo = new GameObject("Hurtbox");
            hurtboxGo.transform.SetParent(root.transform, false);
            var hurtboxCollider = hurtboxGo.AddComponent<BoxCollider2D>();
            hurtboxCollider.isTrigger = true;
            hurtboxGo.AddComponent<KojiHurtbox>();

            root.AddComponent<HybridCharacterMotor>();
            root.AddComponent<KojiInputReader>();
            var controller = root.AddComponent<KojiController>();

            // Görsel (geçici graybox)
            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(root.transform, false);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(visualGo.transform, false);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(pivot, false);
            var bodyRenderer = bodyGo.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = square;
            bodyRenderer.sortingOrder = 10;

            var scarfGo = new GameObject("Scarf");
            scarfGo.transform.SetParent(pivot, false);
            var scarfRenderer = scarfGo.AddComponent<SpriteRenderer>();
            scarfRenderer.sprite = square;
            scarfRenderer.color = ScarfColor;
            scarfRenderer.sortingOrder = 11;

            var visual = visualGo.AddComponent<KojiGrayboxVisual>();
            visual.Bind(controller, pivot, bodyGo.transform, bodyRenderer, scarfGo.transform);

            controller.Configure(movement, input);

            // Bind çağrısı OnEnable'dan sonra yapıldığı için olay aboneliğini yenile.
            visual.enabled = false;
            visual.enabled = true;

            return controller;
        }

        /// <summary>Katı blok (zemin, platform). center ve size dünya birimi.</summary>
        public static GameObject CreateSolid(string name, Transform parent, Vector2 center, Vector2 size,
            Color color, Sprite square)
        {
            var go = CreateBox(name, parent, center, size, color, square, 0);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
            return go;
        }

        /// <summary>Ölümcül engel. Çarpışma alanı görselinden biraz küçüktür.</summary>
        public static Hazard CreateHazard(string name, Transform parent, Vector2 center, Vector2 size,
            HazardKind kind, Sprite square)
        {
            var color = kind == HazardKind.Low ? LowHazardColor : HazardColor;
            var go = CreateBox(name, parent, center, size, color, square, 5);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(
                Mathf.Max(0.1f, 1f - 2f * HazardInset / size.x),
                Mathf.Max(0.1f, 1f - 2f * HazardInset / size.y));
            var hazard = go.AddComponent<Hazard>();
            hazard.Kind = kind;
            return hazard;
        }

        public static FinishLine CreateFinish(Transform parent, Vector2 center, Vector2 size, Sprite square,
            LevelFlow flow)
        {
            var go = CreateBox("Finish", parent, center, size, FinishColor, square, 1);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = Vector2.one;
            var finish = go.AddComponent<FinishLine>();
            finish.Bind(flow);
            return finish;
        }

        static GameObject CreateBox(string name, Transform parent, Vector2 center, Vector2 size, Color color,
            Sprite square, int sortingOrder)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return go;
        }

        /// <summary>Kenarlarından (sol, alt, sağ, üst) blok merkezini ve boyutunu hesaplar.</summary>
        public static (Vector2 center, Vector2 size) FromEdges(float left, float bottom, float right, float top) =>
            (new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f), new Vector2(right - left, top - bottom));
    }
}
