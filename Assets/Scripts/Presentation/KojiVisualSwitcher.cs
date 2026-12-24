using KojiKaze.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KojiKaze.Presentation
{
    /// <summary>
    /// GEÇİCİ (Faz 04): Faz 03 kutu görseli, maket Koji, (varsa) kare kare sprite Koji, (varsa) skeletal rig Koji ve
    /// (varsa) 3D Koji (V001 prototip) arasında geçiş (karşılaştırma için).
    /// Editor: F3. Cihaz: sağ üstteki "Görsel" düğmesi.
    /// Not: Düğmeye dokunmak, girdi katmanı tarafından normal bir dokunuş olarak da okunur (Koji zıplayabilir).
    /// </summary>
    public sealed class KojiVisualSwitcher : MonoBehaviour
    {
        // Sıra korunur (sahnelerde sayı olarak kayıtlı): yeni modlar sona eklenir.
        public enum VisualMode { Mannequin, Graybox, Sprite, Rig, Model3D }

        [SerializeField] GameObject grayboxVisual;
        [SerializeField] GameObject mannequin;
        [SerializeField] GameObject sprite;
        [SerializeField] GameObject rig;
        [SerializeField] GameObject model3D;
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

        /// <summary>Skeletal rig Koji'yi geçişe ekler (OD-15 revizyon 2).</summary>
        public void BindRig(GameObject rigRoot)
        {
            rig = rigRoot;
            Apply();
        }

        public bool HasRig => rig != null;

        /// <summary>3D Koji'yi (V001 prototip, Humanoid + yay zinciri) geçişe ekler.</summary>
        public void Bind3D(GameObject modelRoot)
        {
            model3D = modelRoot;
            Apply();
        }

        public bool Has3D => model3D != null;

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
            // Döngü: 3D → Rig → Maket → Kutu → Sprite → 3D (olmayan modlar atlanır).
            var order = new[] { VisualMode.Model3D, VisualMode.Rig, VisualMode.Mannequin, VisualMode.Graybox, VisualMode.Sprite };
            int index = System.Array.IndexOf(order, mode);
            for (int i = 1; i <= order.Length; i++)
            {
                var candidate = order[(index + i) % order.Length];
                if (IsAvailable(candidate))
                {
                    SetMode(candidate);
                    return;
                }
            }
        }

        bool IsAvailable(VisualMode m)
        {
            switch (m)
            {
                case VisualMode.Sprite: return sprite != null;
                case VisualMode.Rig: return rig != null;
                case VisualMode.Model3D: return model3D != null;
                default: return true;
            }
        }

        void Apply()
        {
            if (grayboxVisual != null) grayboxVisual.SetActive(mode == VisualMode.Graybox);
            if (mannequin != null) mannequin.SetActive(mode == VisualMode.Mannequin);
            if (sprite != null) sprite.SetActive(mode == VisualMode.Sprite);
            if (rig != null) rig.SetActive(mode == VisualMode.Rig);
            if (model3D != null) model3D.SetActive(mode == VisualMode.Model3D);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) Toggle();
        }

        public static string Label(VisualMode m) =>
            m == VisualMode.Mannequin ? "Maket" : m == VisualMode.Sprite ? "Sprite" : m == VisualMode.Rig ? "Rig"
            : m == VisualMode.Model3D ? "3D" : "Kutu";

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
