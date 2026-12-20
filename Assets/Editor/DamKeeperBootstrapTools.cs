using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Imports TextMeshPro Essential Resources and creates Assets/Audio/DamKeeperMixer.mixer cleanly in batchmode.
    /// </summary>
    public static class DamKeeperBootstrapTools
    {
        public static void EnsureTMPAndAudioMixer()
        {
            ImportTMPIfMissing();
            CreateAudioMixerIfMissing();
        }

        private static void ImportTMPIfMissing()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                Debug.Log("[Bootstrap] TMP Essential Resources already present.");
                return;
            }

            string pkgCache = Path.Combine(Directory.GetCurrentDirectory(), "Library", "PackageCache");
            string[] candidates = Directory.GetFiles(pkgCache, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
            if (candidates.Length == 0)
            {
                Debug.LogError("[Bootstrap] Could not find TMP Essential Resources.unitypackage in Library/PackageCache.");
                return;
            }

            AssetDatabase.ImportPackage(candidates[0], interactive: false);
            AssetDatabase.Refresh();
            Debug.Log("[Bootstrap] Imported TMP Essential Resources from " + candidates[0]);
        }

        private static void CreateAudioMixerIfMissing()
        {
            const string audioDir = "Assets/Audio";
            const string mixerPath = audioDir + "/DamKeeperMixer.mixer";

            if (!AssetDatabase.IsValidFolder(audioDir))
            {
                AssetDatabase.CreateFolder("Assets", "Audio");
            }

            AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath);
            if (existing != null)
            {
                Debug.Log("[Bootstrap] AudioMixer already exists at " + mixerPath);
                return;
            }

            Type controllerType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Array.Empty<Type>(); }
                })
                .FirstOrDefault(t => t.Name == "AudioMixerController");

            if (controllerType == null)
            {
                Debug.LogError("[Bootstrap] AudioMixerController type not found.");
                return;
            }

            MethodInfo createMethod = controllerType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
            if (createMethod == null)
            {
                Debug.LogError("[Bootstrap] CreateMixerControllerAtPath method not found.");
                return;
            }

            object mixerObj = createMethod.Invoke(null, new object[] { mixerPath });
            AudioMixer mixer = mixerObj as AudioMixer;
            if (mixer == null)
            {
                Debug.LogError("[Bootstrap] Failed to create AudioMixer at " + mixerPath);
                return;
            }

            // Inspect masterGroup and create Music + SFX child groups + expose volume parameters
            PropertyInfo masterProp = controllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.Instance);
            object masterGroup = masterProp?.GetValue(mixerObj);

            MethodInfo createGroupMethod = controllerType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo addChildMethod = controllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.Instance);

            object musicGroup = createGroupMethod?.Invoke(mixerObj, new object[] { "Music", false });
            object sfxGroup = createGroupMethod?.Invoke(mixerObj, new object[] { "SFX", false });

            if (masterGroup != null && addChildMethod != null)
            {
                if (musicGroup != null) addChildMethod.Invoke(mixerObj, new[] { musicGroup, masterGroup });
                if (sfxGroup != null) addChildMethod.Invoke(mixerObj, new[] { sfxGroup, masterGroup });
            }

            // Expose volume parameters via AudioMixerGroupController.GetGUIDForVolume() + AddExposedParameter
            Type groupType = masterGroup?.GetType();
            MethodInfo getVolGuid = groupType?.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo addExposed = controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "AddExposedParameter" && m.GetParameters().Length == 1);

            ExposeGroupVolume(mixerObj, masterGroup, "MasterVol", getVolGuid, addExposed, controllerType);
            ExposeGroupVolume(mixerObj, musicGroup, "MusicVol", getVolGuid, addExposed, controllerType);
            ExposeGroupVolume(mixerObj, sfxGroup, "SFXVol", getVolGuid, addExposed, controllerType);

            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Bootstrap] Created AudioMixer with Master/Music/SFX groups at " + mixerPath);
        }

        private static void ExposeGroupVolume(
            object mixerObj,
            object groupObj,
            string exposedName,
            MethodInfo getVolGuid,
            MethodInfo addExposed,
            Type controllerType)
        {
            if (mixerObj == null || groupObj == null || getVolGuid == null) return;

            object guidObj = getVolGuid.Invoke(groupObj, null);
            Type exposedType = controllerType.Assembly.GetType("UnityEditor.Audio.ExposedAudioParameter");
            if (exposedType == null) return;

            object paramStruct = Activator.CreateInstance(exposedType);
            FieldInfo guidField = exposedType.GetField("guid");
            FieldInfo nameField = exposedType.GetField("name");
            guidField?.SetValue(paramStruct, guidObj);
            nameField?.SetValue(paramStruct, exposedName);

            PropertyInfo exposedParamsProp = controllerType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.Instance);
            if (exposedParamsProp != null)
            {
                Array current = exposedParamsProp.GetValue(mixerObj) as Array;
                int oldLen = current != null ? current.Length : 0;
                Array updated = Array.CreateInstance(exposedType, oldLen + 1);
                if (current != null) Array.Copy(current, updated, oldLen);
                updated.SetValue(paramStruct, oldLen);
                exposedParamsProp.SetValue(mixerObj, updated);
            }
        }
    }
}
