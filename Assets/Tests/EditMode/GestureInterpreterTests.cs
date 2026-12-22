using System.Collections.Generic;
using KojiKaze.Player.Input;
using NUnit.Framework;
using UnityEngine;

namespace KojiKaze.Tests
{
    public sealed class GestureInterpreterTests
    {
        KojiInputSettings settings;
        readonly List<InputIntent> intents = new List<InputIntent>();

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<KojiInputSettings>();
            settings.swipeDownThresholdMm = 7f;
            settings.swipeMaxAngleDeg = 35f;
            settings.swipeWindowSeconds = 0.25f;
            settings.conversionWindowSeconds = 0.12f;
            settings.splitRatio = 0.5f;
            intents.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(settings);

        IGestureInterpreter Create(GestureStrategy strategy)
        {
            var interpreter = GestureInterpreterFactory.Create(strategy, settings);
            interpreter.IntentRecognized += intents.Add;
            return interpreter;
        }

        static readonly Vector2 Left = new Vector2(0.25f, 0.5f);
        static readonly Vector2 Right = new Vector2(0.75f, 0.5f);

        [Test]
        public void FullScreen_Press_EmitsTapImmediately()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Right, 1.0f);

            Assert.AreEqual(1, intents.Count);
            Assert.AreEqual(IntentType.Tap, intents[0].Type);
            Assert.AreEqual(1.0f, intents[0].Time, 1e-5f, "Dokunuş geciktirilmemeli (OD-01).");
        }

        [Test]
        public void FullScreen_QuickSwipeDown_ConvertsTap()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(50, 46), 1.03f);
            g.PointerMove(1, new Vector2(50, 42.5f), 1.06f);

            Assert.AreEqual(2, intents.Count);
            Assert.AreEqual(IntentType.SwipeDown, intents[1].Type);
            Assert.IsTrue(intents[1].ConvertsPreviousTap);
        }

        [Test]
        public void FullScreen_LateSwipeDown_DoesNotConvert()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(50, 50), 1.20f);   // parmak bekledi (pencere kayar)
            g.PointerMove(1, new Vector2(50, 50), 1.30f);
            g.PointerMove(1, new Vector2(50, 42), 1.35f);   // sonra hızla aşağı

            Assert.AreEqual(2, intents.Count);
            Assert.AreEqual(IntentType.SwipeDown, intents[1].Type);
            Assert.IsFalse(intents[1].ConvertsPreviousTap);
        }

        [Test]
        public void Swipe_BelowThreshold_IsIgnored()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(50, 44), 1.05f); // 6 mm < 7 mm

            Assert.AreEqual(1, intents.Count);
        }

        [Test]
        public void Swipe_TooDiagonal_IsIgnored()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(60, 42), 1.05f); // ~51° sapma

            Assert.AreEqual(1, intents.Count);
        }

        [Test]
        public void Swipe_SameFinger_EmitsOnlyOnce()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(50, 42), 1.05f);
            g.PointerMove(1, new Vector2(50, 30), 1.10f);

            Assert.AreEqual(1, intents.FindAll(i => i.Type == IntentType.SwipeDown).Count);
        }

        [Test]
        public void Swipe_UpwardOrSlowDrag_IsIgnored()
        {
            var g = Create(GestureStrategy.FullScreenConvert);
            g.PointerDown(1, new Vector2(50, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(50, 60), 1.05f); // yukarı
            g.PointerUp(1, 1.1f);

            g.PointerDown(2, new Vector2(50, 50), Left, 2.0f);
            g.PointerMove(2, new Vector2(50, 47), 2.2f);
            g.PointerMove(2, new Vector2(50, 44), 2.4f);  // pencere kaydı: her 0,25 sn'de 3 mm
            g.PointerMove(2, new Vector2(50, 41), 2.6f);

            Assert.AreEqual(0, intents.FindAll(i => i.Type == IntentType.SwipeDown).Count);
        }

        [Test]
        public void Split_LeftPress_EmitsTap_AndNoSwipe()
        {
            var g = Create(GestureStrategy.SplitScreen);
            g.PointerDown(1, new Vector2(30, 50), Left, 1.0f);
            g.PointerMove(1, new Vector2(30, 40), 1.05f);

            Assert.AreEqual(1, intents.Count);
            Assert.AreEqual(IntentType.Tap, intents[0].Type);
        }

        [Test]
        public void Split_RightPress_DoesNotJump_ButSwipes()
        {
            var g = Create(GestureStrategy.SplitScreen);
            g.PointerDown(1, new Vector2(150, 50), Right, 1.0f);
            Assert.AreEqual(0, intents.Count, "Sağ bölgede dokunmak zıplatmamalı.");

            g.PointerMove(1, new Vector2(150, 42), 1.05f);
            Assert.AreEqual(1, intents.Count);
            Assert.AreEqual(IntentType.SwipeDown, intents[0].Type);
            Assert.IsFalse(intents[0].ConvertsPreviousTap);
        }

        [Test]
        public void Split_TwoThumbs_WorkIndependently()
        {
            var g = Create(GestureStrategy.SplitScreen);
            g.PointerDown(1, new Vector2(150, 50), Right, 1.00f);
            g.PointerDown(2, new Vector2(30, 50), Left, 1.01f);
            g.PointerMove(1, new Vector2(150, 41), 1.04f);

            Assert.AreEqual(2, intents.Count);
            Assert.AreEqual(IntentType.Tap, intents[0].Type);
            Assert.AreEqual(IntentType.SwipeDown, intents[1].Type);
        }
    }
}
