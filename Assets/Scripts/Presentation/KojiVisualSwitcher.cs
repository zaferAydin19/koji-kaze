using KojiKaze.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KojiKaze.Presentation
{
    /// <summary>
    /// GEÇİCİ (Faz 04): Faz 03 kutu görseli, maket Koji ve (varsa, G2 test sahnesi) kare kare sprite Koji arasında geçiş (karşılaştırma için).
    /// Editor: F3. Cihaz: sağ üstteki "Görsel" düğmesi.
    /// Not: Düğmeye dokunmak, girdi katmanı tarafından normal bir dokunuş olarak da okunur (Koji zıplayabilir).
    /// </summary>
    public sealed class KojiVisualSwitcher : MonoBehaviour
    {
        public enum VisualMode { Mannequin, Graybox, Sprite }

        [SerializeField] GameObject grayboxVisual;
        [SerializeField] GameObject mannequin;
        [SerializeField] GameObject sprite;
        [SerializeField] VisualMode mode = VisualMode.Mannequin;
        [SerializeField] PerformanceProbe probe;

        GUIStyle buttonStyle;

        public VisualMode Mode => mode;

        public void Bind(GameObject graybox, GameObject mannequinRoot, PerformanceProbe performanceProbe)
        {
            grayboxVisual = graybox;
            mannequin = mannequinRoot;
            probe = performanceProbe;
            Apply();
        }

        /// <summary>Kare kare sprite Koji'yi geçişe ekler (G2 test sahnesi).</summary>
        public void BindSprite(GameObject spriteRoot)
        {
            sprite = spriteRoot;
            Apply();
        }

        public bool HasSprite => sprite != null;

        void Awake() => Apply();

        public void SetMode(VisualMode newMode)
        {
            mode = newMode;
            Apply();
            Debug.Log($"[KOJI] Görsel: {Label(mode)}");
            if (probe != null) probe.ResetWindow();
        }

        public void Toggle()
        {
            var next = mode == VisualMode.Mannequin ? VisualMode.Graybox
                : mode == VisualMode.Graybox && sprite != null ? VisualMode.Sprite
                : VisualMode.Mannequin;
            SetMode(next);
        }

        void Apply()
        {
            if (grayboxVisual != null) grayboxVisual.SetActive(mode == VisualMode.Graybox);
            if (mannequin != null) mannequin.SetActive(mode == VisualMode.Mannequin);
            if (sprite != null) sprite.SetActive(mode == VisualMode.Sprite);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) Toggle();
        }

        public static string Label(VisualMode m) => m == VisualMode.Mannequin ? "Maket" : m == VisualMode.Sprite ? "Sprite" : "Kutu";

        void OnGUI()
        {
            if (buttonStyle == null) buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = Mathf.Max(12, Screen.height / 40);
            float w = Screen.height * 0.30f;
            float h = Screen.height * 0.075f;
            float pad = Screen.height * 0.015f;
            var rect = new Rect(Screen.width - w - pad, pad, w, h);
            if (GUI.Button(rect, $"Görsel: {Label(mode)}", buttonStyle)) Toggle();
        }
    }
}
