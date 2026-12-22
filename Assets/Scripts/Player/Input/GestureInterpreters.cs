using System;
using System.Collections.Generic;
using UnityEngine;

namespace KojiKaze.Player.Input
{
    /// <summary>
    /// Ham parmak hareketlerini niyete (Tap, SwipeDown) çeviren strateji.
    /// Unity'nin girdi sisteminden bağımsızdır: konumlar milimetre, zaman saniye olarak verilir.
    /// Bu sayede birim testleriyle doğrulanabilir ve OD-26 kararına göre kolayca değiştirilebilir.
    /// </summary>
    public interface IGestureInterpreter
    {
        event Action<InputIntent> IntentRecognized;

        /// <param name="pointerId">Parmak kimliği.</param>
        /// <param name="positionMm">Ekrandaki konum, milimetre.</param>
        /// <param name="normalizedPosition">Ekrandaki konum, 0..1 (sol-alt = 0,0).</param>
        /// <param name="time">Saniye.</param>
        void PointerDown(int pointerId, Vector2 positionMm, Vector2 normalizedPosition, float time);
        void PointerMove(int pointerId, Vector2 positionMm, float time);
        void PointerUp(int pointerId, float time);
        void Reset();
    }

    /// <summary>Parmak takibi ve aşağı kaydırma algılama; iki strateji için ortak.</summary>
    public abstract class GestureInterpreterBase : IGestureInterpreter
    {
        protected sealed class Pointer
        {
            public float PressTime;
            public Vector2 OriginMm;
            public float OriginTime;
            public bool SwipeAllowed;
            public bool SwipeConsumed;
            public bool TapEmitted;
        }

        readonly Dictionary<int, Pointer> pointers = new Dictionary<int, Pointer>();
        protected readonly KojiInputSettings Settings;

        public event Action<InputIntent> IntentRecognized;

        protected GestureInterpreterBase(KojiInputSettings settings)
        {
            Settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
        }

        public void PointerDown(int pointerId, Vector2 positionMm, Vector2 normalizedPosition, float time)
        {
            var pointer = new Pointer
            {
                PressTime = time,
                OriginMm = positionMm,
                OriginTime = time
            };
            pointers[pointerId] = pointer;
            OnPointerDown(pointer, normalizedPosition, time);
        }

        public void PointerMove(int pointerId, Vector2 positionMm, float time)
        {
            if (!pointers.TryGetValue(pointerId, out var pointer)) return;
            if (!pointer.SwipeAllowed || pointer.SwipeConsumed) return;

            // Kayan pencere: yavaş sürüklemeler kaydırma sayılmaz, ama parmak bekleyip sonra hızla
            // aşağı çekilirse yine algılanır.
            if (time - pointer.OriginTime > Settings.swipeWindowSeconds)
            {
                pointer.OriginMm = positionMm;
                pointer.OriginTime = time;
                return;
            }

            Vector2 delta = positionMm - pointer.OriginMm;
            if (-delta.y < Settings.swipeDownThresholdMm) return;
            if (Vector2.Angle(delta, Vector2.down) > Settings.swipeMaxAngleDeg) return;

            pointer.SwipeConsumed = true; // Bir parmak = en fazla bir kaydırma.
            Emit(new InputIntent(IntentType.SwipeDown, time, ConvertsTap(pointer, time)));
        }

        public void PointerUp(int pointerId, float time) => pointers.Remove(pointerId);

        public void Reset() => pointers.Clear();

        protected void Emit(InputIntent intent) => IntentRecognized?.Invoke(intent);

        protected abstract void OnPointerDown(Pointer pointer, Vector2 normalizedPosition, float time);

        protected abstract bool ConvertsTap(Pointer pointer, float time);
    }

    /// <summary>
    /// OD-26 Seçenek A — tüm ekran + dönüştürme.
    /// Her dokunuş ANINDA Tap üretir (OD-01: ilk dokunuş geciktirilmez). Aynı parmak kısa süre içinde aşağı
    /// kayarsa üretilen SwipeDown "dönüştürme" olarak işaretlenir; hareket sistemi zıplamayı yerde taklaya çevirir.
    /// </summary>
    public sealed class FullScreenGestureInterpreter : GestureInterpreterBase
    {
        public FullScreenGestureInterpreter(KojiInputSettings settings) : base(settings) { }

        protected override void OnPointerDown(Pointer pointer, Vector2 normalizedPosition, float time)
        {
            pointer.SwipeAllowed = true;
            pointer.TapEmitted = true;
            Emit(new InputIntent(IntentType.Tap, time));
        }

        protected override bool ConvertsTap(Pointer pointer, float time) =>
            pointer.TapEmitted && time - pointer.PressTime <= Settings.conversionWindowSeconds;
    }

    /// <summary>
    /// OD-26 Seçenek B — bölünmüş ekran.
    /// Sol bölge: dokunuş ANINDA Tap üretir, kaydırma algılanmaz.
    /// Sağ bölge: dokunuş zıplatmaz; yalnızca aşağı kaydırma algılanır (ileride kesme kaydırmaları da burada).
    /// </summary>
    public sealed class SplitScreenGestureInterpreter : GestureInterpreterBase
    {
        public SplitScreenGestureInterpreter(KojiInputSettings settings) : base(settings) { }

        protected override void OnPointerDown(Pointer pointer, Vector2 normalizedPosition, float time)
        {
            bool leftZone = normalizedPosition.x < Settings.splitRatio;
            pointer.SwipeAllowed = !leftZone;
            if (leftZone)
            {
                pointer.TapEmitted = true;
                Emit(new InputIntent(IntentType.Tap, time));
            }
        }

        protected override bool ConvertsTap(Pointer pointer, float time) => false;
    }

    public static class GestureInterpreterFactory
    {
        public static IGestureInterpreter Create(GestureStrategy strategy, KojiInputSettings settings) =>
            strategy switch
            {
                GestureStrategy.SplitScreen => new SplitScreenGestureInterpreter(settings),
                _ => new FullScreenGestureInterpreter(settings)
            };
    }
}
