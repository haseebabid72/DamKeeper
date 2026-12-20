using System;
using System.IO;
using UnityEngine;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Serializable player progression across all 10 stages, Shop upgrades, audio settings, and daily challenge record.
    /// </summary>
    [Serializable]
    public class DamKeeperSaveData
    {
        public const int TotalStages = 10;

        public double metaCoins = 20.0;
        public int unlockedStageIndex = 0;
        public int[] stageBestStars = new int[TotalStages];
        public float[] stageBestTime = new float[TotalStages];
        public double[] stageBestCoins = new double[TotalStages];
        public int[] upgradeLevels = new int[4];
        public float masterVolume = 0.85f;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.85f;
        public string lastExitTicksUtc = "";
        public double savedIncomePerSec = 0.0;
        public float savedGateSplit = 0.5f;
        public string lastDailyChallengeClaimedUtc = "";
    }

    /// <summary>
    /// Handles persistent JSON save/load in persistentDataPath + PlayerPrefs mirror with safe array sizing.
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveFileName = "damkeeper_save.json";
        private static DamKeeperSaveData _cachedData;

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static DamKeeperSaveData Data
        {
            get
            {
                if (_cachedData == null) Load();
                return _cachedData;
            }
        }

        public static DamKeeperSaveData Load()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    DamKeeperSaveData loaded = JsonUtility.FromJson<DamKeeperSaveData>(json);
                    if (loaded != null)
                    {
                        EnsureArraySizes(loaded);
                        _cachedData = loaded;
                        return _cachedData;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Failed to read save file, using defaults: " + ex.Message);
            }

            _cachedData = new DamKeeperSaveData();
            EnsureArraySizes(_cachedData);
            return _cachedData;
        }

        public static void Save()
        {
            if (_cachedData == null) _cachedData = new DamKeeperSaveData();
            EnsureArraySizes(_cachedData);

            try
            {
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(_cachedData, prettyPrint: true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Failed to write save file: " + ex.Message);
            }
        }

        public static void ResetAll()
        {
            _cachedData = new DamKeeperSaveData();
            EnsureArraySizes(_cachedData);

            try
            {
                if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Could not delete save file: " + ex.Message);
            }

            PlayerPrefs.DeleteKey("DamKeeper_LastTicks");
            PlayerPrefs.DeleteKey("DamKeeper_SavedIncomePerSec");
            PlayerPrefs.DeleteKey("DamKeeper_SavedPrimarySplit");
            PlayerPrefs.Save();
            Save();
        }

        public static int GetUpgradeLevel(MetaUpgradeType type)
        {
            int idx = (int)type;
            return (idx >= 0 && idx < Data.upgradeLevels.Length) ? Data.upgradeLevels[idx] : 0;
        }

        public static void SetUpgradeLevel(MetaUpgradeType type, int level)
        {
            int idx = (int)type;
            if (idx >= 0 && idx < Data.upgradeLevels.Length)
            {
                Data.upgradeLevels[idx] = Mathf.Max(0, level);
            }
        }

        public static void RecordStageClear(int stageIndex, int stars, float elapsedSeconds, double coinsEarned, int totalStageCount)
        {
            if (stageIndex < 0 || stageIndex >= Data.stageBestStars.Length) return;

            if (stars > Data.stageBestStars[stageIndex])
            {
                Data.stageBestStars[stageIndex] = stars;
            }

            if (Data.stageBestTime[stageIndex] <= 0f || elapsedSeconds < Data.stageBestTime[stageIndex])
            {
                Data.stageBestTime[stageIndex] = elapsedSeconds;
            }

            if (coinsEarned > Data.stageBestCoins[stageIndex])
            {
                Data.stageBestCoins[stageIndex] = coinsEarned;
            }

            int nextStage = Mathf.Min(totalStageCount - 1, stageIndex + 1);
            if (nextStage > Data.unlockedStageIndex)
            {
                Data.unlockedStageIndex = nextStage;
            }

            Save();
        }

        private static void EnsureArraySizes(DamKeeperSaveData data)
        {
            data.stageBestStars = ResizePreserve(data.stageBestStars, DamKeeperSaveData.TotalStages);
            data.stageBestTime = ResizePreserve(data.stageBestTime, DamKeeperSaveData.TotalStages);
            data.stageBestCoins = ResizePreserve(data.stageBestCoins, DamKeeperSaveData.TotalStages);
            data.upgradeLevels = ResizePreserve(data.upgradeLevels, 4);
        }

        private static T[] ResizePreserve<T>(T[] source, int length)
        {
            if (source != null && source.Length == length) return source;
            T[] result = new T[length];
            if (source != null)
            {
                Array.Copy(source, result, Mathf.Min(source.Length, length));
            }
            return result;
        }
    }
}
