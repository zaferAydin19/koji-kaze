using System;
using System.IO;
using KojiKaze.Presentation;
using KojiKaze.Presentation.SpriteFrames;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KojiKaze.EditorTools.FrameByFrame
{
    /// <summary>
    /// Kare klasörlerinden Sprite Animation Clip'leri ve Animator Controller'ı üretir (ART_PIPELINE.md §11.3).
    /// Klipler yalnızca <c>SpriteRenderer.m_Sprite</c> eğrisi içerir; Transform eğrisi ve Animation Event yoktur.
    /// Controller'da geçiş oku yoktur: <see cref="KojiAnimationDriver"/> durumları aynı karede doğrudan oynatır.
    /// Aynı araç gerçek karelerle (G3) farklı klasör ve önekle kullanılır.
    /// </summary>
    public static class SpriteClipBuilder
    {
        /// <summary>Klip örnekleme hızı (kare zamanlarının çözünürlüğü, oynatma hızı değil).</summary>
        public const float FrameRate = 120f;

        public static readonly EditorCurveBinding SpriteBinding =
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");

        /// <summary>G2 (değişmedi): bütün klipler tek kare kümesinden.</summary>
        public static AnimatorController Build(string frameRoot, string prefix, string clipFolder, string controllerPath) =>
            Build(_ => new FrameSet(frameRoot, prefix), clipFolder, controllerPath);

        /// <summary>
        /// Her kare klasörü için kare kümesi <paramref name="source"/> ile seçilir (G3: gerçek Run + yer tutucu diğerleri).
        /// </summary>
        public static AnimatorController Build(Func<string, FrameSet> source, string clipFolder, string controllerPath)
        {
            Faz04SceneBuilder.EnsureFolder(clipFolder);

            if (File.Exists(controllerPath)) AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter(KojiAnimationDriver.ProgressParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(KojiAnimationDriver.RunRateParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter(KojiAnimationDriver.RollRateParameter, AnimatorControllerParameterType.Float);
            var root = controller.layers[0].stateMachine;
            var jump = root.AddStateMachine("Jump", new Vector3(550, 0, 0));
            var roll = root.AddStateMachine("GroundRoll", new Vector3(550, 120, 0));

            AnimatorState runState = null;
            int row = 0;
            foreach (var spec in SpriteFrameStandard.Clips)
            {
                var clip = BuildClip(source(spec.FrameFolder), clipFolder, spec);
                var sm = spec.Group == "Jump" ? jump : spec.Group == "GroundRoll" ? roll : root;
                var state = sm.AddState(spec.Name, new Vector3(300, 60 * row++, 0));
                state.motion = clip;
                state.writeDefaultValues = false;
                if (spec.Timing == SpriteClipTiming.Progress)
                {
                    state.timeParameterActive = true;
                    state.timeParameter = KojiAnimationDriver.ProgressParameter;
                }
                if (!string.IsNullOrEmpty(spec.SpeedParameter))
                {
                    state.speedParameterActive = true;
                    state.speedParameter = spec.SpeedParameter;
                }
                if (spec.Name == "Run") runState = state;
            }
            root.defaultState = runState;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[KOJI] Sprite klipleri üretildi: {clipFolder} ({SpriteFrameStandard.Clips.Length} klip)");
            return controller;
        }

        static AnimationClip BuildClip(FrameSet frames, string clipFolder, SpriteClipSpec spec)
        {
            string path = $"{clipFolder}/{spec.Name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = spec.Name };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
            clip.frameRate = FrameRate;

            float length = spec.Length;
            float[] times = spec.KeyTimes();
            var keys = new ObjectReferenceKeyframe[spec.Frames + 1];
            for (int k = 0; k < spec.Frames; k++)
                keys[k] = new ObjectReferenceKeyframe { time = times[k] * length, value = LoadFrame(frames, spec.FrameFolder, k) };
            // Son anahtar: son karenin tekrarı. Unity sprite eğrisinde klip uzunluğu = son anahtar + 1 örnek
            // (1 / frameRate) olduğundan son anahtar bir örnek önce konur; klip tam "length" uzunluğunda olur.
            keys[spec.Frames] = new ObjectReferenceKeyframe
            {
                time = length - 1f / FrameRate,
                value = keys[spec.Frames - 1].value
            };
            AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = spec.Timing == SpriteClipTiming.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static Sprite LoadFrame(FrameSet frames, string folder, int index)
        {
            string p = frames.FramePath(folder, index);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (sprite == null) throw new InvalidOperationException("Kare bulunamadı: " + p);
            return sprite;
        }
    }
}
