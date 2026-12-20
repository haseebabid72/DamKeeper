using UnityEditor;
using UnityEngine;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Forces Mobile Portrait orientation lock via PlayerSettings before the main scene build.
    /// Run once: DamKeeper → Apply Portrait Settings
    /// </summary>
    public static class DamKeeperOrientationFixer
    {
        [MenuItem("DamKeeper/Apply Portrait Settings & Rebuild Scene")]
        public static void ApplyAndRebuild()
        {
            // Lock orientation: portrait only (home button at bottom)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Mobile-first resolution
            PlayerSettings.defaultScreenWidth  = 1080;
            PlayerSettings.defaultScreenHeight = 1920;

            // Target phone / tablet
#if UNITY_ANDROID || UNITY_IOS
            PlayerSettings.SetAspectRatio(AspectRatio.AspectPortrait, true);
            PlayerSettings.SetAspectRatio(AspectRatio.Aspect16by9, true);
#endif

            AssetDatabase.SaveAssets();
            Debug.Log("[DamKeeper] Portrait orientation locked. Building scene...");

            DamKeeperSceneBuilder.BuildAll();
        }
    }
}
