using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Generates a real 3-state AnimatorController (EmptyIdle -> OptimalSpin -> OverloadAlert)
    /// for WheelSlots to satisfy Week 13 Animation integration cleanly.
    /// </summary>
    public static class DamKeeperAnimatorFactory
    {
        private const string AnimDir = "Assets/Animations";
        private const string ControllerPath = AnimDir + "/WheelSlotAnimator.controller";

        public static RuntimeAnimatorController GetOrCreateWheelAnimator()
        {
            if (!AssetDatabase.IsValidFolder(AnimDir))
            {
                AssetDatabase.CreateFolder("Assets", "Animations");
            }

            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("AnimState", AnimatorControllerParameterType.Int);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Clip 1: EmptyIdle (gentle breathing pulse)
            AnimationClip idleClip = CreateScaleClip("Anim_WheelEmptyIdle", 1.0f, 1.04f, 1.4f);
            // Clip 2: OptimalSpin (steady energized working pulse)
            AnimationClip activeClip = CreateScaleClip("Anim_WheelOptimalActive", 1.0f, 1.06f, 0.7f);
            // Clip 3: OverloadAlert (rapid warning throb)
            AnimationClip alertClip = CreateScaleClip("Anim_WheelOverloadAlert", 0.94f, 1.12f, 0.25f);

            AssetDatabase.CreateAsset(idleClip, AnimDir + "/Anim_WheelEmptyIdle.anim");
            AssetDatabase.CreateAsset(activeClip, AnimDir + "/Anim_WheelOptimalActive.anim");
            AssetDatabase.CreateAsset(alertClip, AnimDir + "/Anim_WheelOverloadAlert.anim");

            AnimatorState sIdle = sm.AddState("EmptyIdle");
            sIdle.motion = idleClip;
            sm.defaultState = sIdle;

            AnimatorState sActive = sm.AddState("OptimalSpin");
            sActive.motion = activeClip;

            AnimatorState sAlert = sm.AddState("OverloadAlert");
            sAlert.motion = alertClip;

            AddIntTransition(sIdle, sActive, 1);
            AddIntTransition(sIdle, sAlert, 2);
            AddIntTransition(sActive, sIdle, 0);
            AddIntTransition(sActive, sAlert, 2);
            AddIntTransition(sAlert, sIdle, 0);
            AddIntTransition(sAlert, sActive, 1);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip CreateScaleClip(string clipName, float minScale, float maxScale, float periodSeconds)
        {
            AnimationClip clip = new AnimationClip { name = clipName };
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, minScale),
                new Keyframe(periodSeconds * 0.5f, maxScale),
                new Keyframe(periodSeconds, minScale));

            clip.SetCurve("", typeof(Transform), "localScale.x", curve);
            clip.SetCurve("", typeof(Transform), "localScale.y", curve);
            clip.SetCurve("", typeof(Transform), "localScale.z", curve);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static void AddIntTransition(AnimatorState from, AnimatorState to, int targetVal)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.12f;
            t.AddCondition(AnimatorConditionMode.Equals, targetVal, "AnimState");
        }
    }
}
