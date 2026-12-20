using System;
using UnityEngine;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Result data passed to the UI when the player returns after being offline.
    /// </summary>
    public struct OfflineRewardSummary
    {
        public double SecondsAway;
        public double SavedIncomePerSec;
        public float SavedGateSplit;
        public double CoinsEarned;
    }

    /// <summary>
    /// Persists DateTime.UtcNow.Ticks and saved gate-setup income rate in SaveSystem + PlayerPrefs,
    /// applying the NightShiftAutomation meta upgrade multiplier when computing offline earnings.
    /// </summary>
    public class OfflineEarningsManager : MonoBehaviour
    {
        private const string LastTicksKey = "DamKeeper_LastTicks";
        private const string SavedRateKey = "DamKeeper_SavedIncomePerSec";
        private const string SavedSplitKey = "DamKeeper_SavedPrimarySplit";

        [SerializeField] private EconomyConfigSO economyConfig;

        public event Action<OfflineRewardSummary> OnOfflineRewardAvailable;

        public void Configure(EconomyConfigSO economy)
        {
            economyConfig = economy;
        }

        public void CheckOfflineEarningsOnStart(double metaOfflineBonusMult = 1.0)
        {
            var save = SaveSystem.Data;
            string tickStr = !string.IsNullOrEmpty(save.lastExitTicksUtc)
                ? save.lastExitTicksUtc
                : PlayerPrefs.GetString(LastTicksKey, "");

            if (string.IsNullOrEmpty(tickStr) || !long.TryParse(tickStr, out long savedTicks)) return;

            double savedRate = save.savedIncomePerSec > 0.0
                ? save.savedIncomePerSec
                : (double.TryParse(PlayerPrefs.GetString(SavedRateKey, "0"), out double r) ? r : 0.0);
            float savedSplit = save.savedIncomePerSec > 0.0
                ? save.savedGateSplit
                : PlayerPrefs.GetFloat(SavedSplitKey, 0.5f);

            if (savedRate <= 0.0) return;

            double elapsedSeconds = (DateTime.UtcNow - new DateTime(savedTicks, DateTimeKind.Utc)).TotalSeconds;
            TryDispatchReward(elapsedSeconds, savedRate * metaOfflineBonusMult, savedSplit);
        }

        public void SaveSessionSnapshot(double currentIncomePerSec, float primaryGateSplit)
        {
            string nowTicks = DateTime.UtcNow.Ticks.ToString();

            SaveSystem.Data.lastExitTicksUtc = nowTicks;
            SaveSystem.Data.savedIncomePerSec = currentIncomePerSec;
            SaveSystem.Data.savedGateSplit = primaryGateSplit;
            SaveSystem.Save();

            PlayerPrefs.SetString(LastTicksKey, nowTicks);
            PlayerPrefs.SetString(SavedRateKey, currentIncomePerSec.ToString("R"));
            PlayerPrefs.SetFloat(SavedSplitKey, primaryGateSplit);
            PlayerPrefs.Save();
        }

        public void SimulateOfflineTime(double secondsAway, double activeIncomePerSec, float currentGateSplit, double metaOfflineBonusMult = 1.0)
        {
            double rateToUse = (activeIncomePerSec > 0.0 ? activeIncomePerSec : 1.0) * metaOfflineBonusMult;
            TryDispatchReward(secondsAway, rateToUse, currentGateSplit, ignoreMinThreshold: true);
        }

        private void TryDispatchReward(double rawSeconds, double ratePerSec, float splitRatio, bool ignoreMinThreshold = false)
        {
            double minSeconds = economyConfig != null ? economyConfig.minOfflineSeconds : 5.0;
            double maxSeconds = (economyConfig != null ? economyConfig.maxOfflineHours : 8.0) * 3600.0;
            double multiplier = economyConfig != null ? economyConfig.offlineIncomeMultiplier : 1.0;

            if (!ignoreMinThreshold && rawSeconds < minSeconds) return;

            double clampedSeconds = Math.Max(0.0, Math.Min(rawSeconds, maxSeconds));
            double earned = clampedSeconds * ratePerSec * multiplier;
            if (earned < 1.0) return;

            OnOfflineRewardAvailable?.Invoke(new OfflineRewardSummary
            {
                SecondsAway = clampedSeconds,
                SavedIncomePerSec = ratePerSec,
                SavedGateSplit = splitRatio,
                CoinsEarned = Math.Floor(earned)
            });
        }
    }
}
