using KojiKaze.Player;
using KojiKaze.Player.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KojiKaze.Gameplay
{
    /// <summary>
    /// GEÇİCİ geliştirici paneli (Faz 03). Oyun arayüzü değildir; cihaz testleri için ölçüm gösterir:
    /// FPS, en yavaş kare, Koji'nin durumu, yerde takla aşaması, OD-26 seçeneği, deneme sayısı.
    /// - 3 parmakla 1 sn basılı tut (veya F2): OD-26 seçeneğini değiştir (A tüm ekran ↔ B bölünmüş ekran).
    /// - F1: paneli aç/kapat.
    /// </summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        [SerializeField] LevelFlow levelFlow;
        [SerializeField] bool visible = true;

        const float SampleWindow = 0.5f;
        const float HoldToSwitch = 1f;

        float sampleTime;
        int sampleFrames;
        float worstFrame;
        float fps;
        float worstFrameMs;
        float threeFingerTime;
        bool switchedThisHold;
        GUIStyle style;

        public void Bind(LevelFlow flow) => levelFlow = flow;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            sampleTime += dt;
            sampleFrames++;
            worstFrame = Mathf.Max(worstFrame, dt);
            if (sampleTime >= SampleWindow)
            {
                fps = sampleFrames / sampleTime;
                worstFrameMs = worstFrame * 1000f;
                sampleTime = 0f;
                sampleFrames = 0;
                worstFrame = 0f;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.f1Key.wasPressedThisFrame) visible = !visible;
                if (keyboard.f2Key.wasPressedThisFrame) CycleStrategy();
            }

            var reader = levelFlow != null && levelFlow.Koji != null ? levelFlow.Koji.InputReader : null;
            if (reader != null && reader.ActiveTouchCount >= 3)
            {
                threeFingerTime += dt;
                if (threeFingerTime >= HoldToSwitch && !switchedThisHold)
                {
                    CycleStrategy();
                    switchedThisHold = true;
                }
            }
            else
            {
                threeFingerTime = 0f;
                switchedThisHold = false;
            }
        }

        void CycleStrategy()
        {
            var reader = levelFlow != null && levelFlow.Koji != null ? levelFlow.Koji.InputReader : null;
            if (reader == null) return;
            reader.CycleStrategy();
            Debug.Log($"[KOJI] OD-26 seçeneği: {StrategyLabel(reader.ActiveStrategy)}");
        }

        static string StrategyLabel(GestureStrategy strategy) =>
            strategy == GestureStrategy.SplitScreen ? "B - Bölünmüş ekran" : "A - Tüm ekran + dönüştürme";

        void OnGUI()
        {
            if (!visible || levelFlow == null || levelFlow.Koji == null) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { richText = true };
            }
            style.fontSize = Mathf.Max(12, Screen.height / 42);

            var koji = levelFlow.Koji;
            var reader = koji.InputReader;
            string state = koji.State.ToString();
            if (koji.State == KojiState.Rolling) state += $" / {koji.Roll.Phase}";
            if (koji.State == KojiState.Airborne && koji.Flip.IsFlipping) state += " / Flip";

            string fpsColor = fps >= 58f ? "#7CFC00" : fps >= 50f ? "#FFD700" : "#FF4500";
            string text =
                $"<color={fpsColor}>FPS {fps:F0}</color>  en yavaş kare {worstFrameMs:F1} ms\n" +
                $"Durum: {state}\n" +
                $"OD-26: {(reader != null ? StrategyLabel(reader.ActiveStrategy) : "-")}\n" +
                $"Deneme {levelFlow.Attempt}  Bitiş {levelFlow.Completions}\n" +
                $"Son: {levelFlow.LastResult}";

            if (reader != null && reader.ActiveStrategy == GestureStrategy.SplitScreen)
            {
                float splitX = Screen.width * (reader.Settings != null ? reader.Settings.splitRatio : 0.5f);
                var lineColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.25f);
                GUI.DrawTexture(new Rect(splitX - 1f, 0f, 2f, Screen.height), Texture2D.whiteTexture);
                GUI.color = lineColor;
            }

            float pad = Screen.height * 0.015f;
            var shadow = new Rect(pad + 1f, pad + 1f, Screen.width * 0.6f, Screen.height * 0.3f);
            var rect = new Rect(pad, pad, Screen.width * 0.6f, Screen.height * 0.3f);
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.Label(shadow, StripColor(text), style);
            GUI.color = old;
            GUI.Label(rect, text, style);
        }

        static string StripColor(string s) =>
            System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", string.Empty);
    }
}
