using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace KojiKaze.Player.Input
{
    /// <summary>
    /// Cihaz girdilerini (dokunmatik, Editor'da fare ve klavye) okur, seçili stratejiye (OD-26) iletir ve
    /// ortaya çıkan niyetleri yayınlar. Bu sınıf dışında hiçbir kod Input System'e doğrudan dokunmaz.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class KojiInputReader : MonoBehaviour
    {
        const int MousePointerId = -1;

        [SerializeField] KojiInputSettings settings;

        IGestureInterpreter interpreter;
        readonly HashSet<int> trackedTouches = new HashSet<int>();
        readonly List<int> releasedTouches = new List<int>();

        public event Action<InputIntent> IntentRecognized;

        public GestureStrategy ActiveStrategy { get; private set; }
        public KojiInputSettings Settings => settings;

        /// <summary>Dokunmatik parmak sayısı (hata ayıklama paneli için).</summary>
        public int ActiveTouchCount { get; private set; }

        public void Configure(KojiInputSettings inputSettings)
        {
            settings = inputSettings;
            BuildInterpreter(settings != null ? settings.strategy : GestureStrategy.FullScreenConvert);
        }

        /// <summary>OD-26 seçeneklerini çalışma anında değiştirir (asset'i değiştirmez).</summary>
        public void SetStrategy(GestureStrategy strategy) => BuildInterpreter(strategy);

        public void CycleStrategy() =>
            SetStrategy(ActiveStrategy == GestureStrategy.FullScreenConvert
                ? GestureStrategy.SplitScreen
                : GestureStrategy.FullScreenConvert);

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            if (interpreter == null && settings != null) BuildInterpreter(settings.strategy);
        }

        void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            trackedTouches.Clear();
            interpreter?.Reset();
        }

        void BuildInterpreter(GestureStrategy strategy)
        {
            if (settings == null) return;
            if (interpreter != null) interpreter.IntentRecognized -= Forward;
            interpreter = GestureInterpreterFactory.Create(strategy, settings);
            interpreter.IntentRecognized += Forward;
            ActiveStrategy = strategy;
            trackedTouches.Clear();
        }

        void Forward(InputIntent intent) => IntentRecognized?.Invoke(intent);

        void Update()
        {
            if (interpreter == null || settings == null) return;

            float now = Time.unscaledTime;
            bool hasTouchscreen = Touchscreen.current != null;

            if (hasTouchscreen) ReadTouches(now);
            else if (settings.enableMouse) ReadMouse(now);

            if (settings.enableKeyboard) ReadKeyboard(now);
        }

        void ReadTouches(float now)
        {
            var touches = EnhancedTouch.activeTouches;
            ActiveTouchCount = 0;
            releasedTouches.Clear();

            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                int id = touch.touchId;
                Vector2 screen = touch.screenPosition;
                var phase = touch.phase;

                bool ended = phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                             phase == UnityEngine.InputSystem.TouchPhase.Canceled;

                if (!trackedTouches.Contains(id))
                {
                    if (ended) continue;
                    trackedTouches.Add(id);
                    interpreter.PointerDown(id, ToMillimeters(screen), ToNormalized(screen), now);
                }

                if (ended)
                {
                    interpreter.PointerMove(id, ToMillimeters(screen), now);
                    interpreter.PointerUp(id, now);
                    releasedTouches.Add(id);
                }
                else
                {
                    ActiveTouchCount++;
                    interpreter.PointerMove(id, ToMillimeters(screen), now);
                }
            }

            foreach (int id in releasedTouches) trackedTouches.Remove(id);
        }

        void ReadMouse(float now)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 screen = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
                interpreter.PointerDown(MousePointerId, ToMillimeters(screen), ToNormalized(screen), now);
            if (mouse.leftButton.isPressed)
                interpreter.PointerMove(MousePointerId, ToMillimeters(screen), now);
            if (mouse.leftButton.wasReleasedThisFrame)
                interpreter.PointerUp(MousePointerId, now);
        }

        void ReadKeyboard(float now)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame)
                Forward(new InputIntent(IntentType.Tap, now));

            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                Forward(new InputIntent(IntentType.SwipeDown, now));
        }

        Vector2 ToMillimeters(Vector2 screenPixels)
        {
            float dpi = Screen.dpi > 1f ? Screen.dpi : settings.fallbackDpi;
            return screenPixels / dpi * 25.4f;
        }

        static Vector2 ToNormalized(Vector2 screenPixels) =>
            new Vector2(screenPixels.x / Mathf.Max(1, Screen.width), screenPixels.y / Mathf.Max(1, Screen.height));
    }
}
