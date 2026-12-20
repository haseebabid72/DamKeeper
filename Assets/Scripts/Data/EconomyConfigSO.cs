using UnityEngine;

namespace DamKeeper.Data
{
    /// <summary>
    /// Global economy, upgrade curve, coin pickup, and offline earnings configuration.
    /// All numbers are exposed in the Inspector with zero hardcoded magic values in gameplay scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "DamKeeper/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Starting Balance")]
        [Tooltip("Coins given at the start of a stage so the player can immediately buy the first wheel.")]
        public double startingCoins = 20.0;

        [Header("Upgrade Cost Curve: cost = baseCost * growth^(level - 1)")]
        [Tooltip("Cost of the 1st power upgrade on a wheel (Assignment 2: 30 coins).")]
        public double upgradeBaseCost = 30.0;

        [Tooltip("Exponential multiplier per upgrade level (Assignment 2: 1.55).")]
        public double upgradeCostGrowth = 1.55;

        [Tooltip("Fraction of base wheel payout added per upgrade (+0.25 = +25% per level).")]
        public double upgradePowerStep = 0.25;

        [Header("Repair")]
        [Tooltip("Base cost to repair a damaged wheel in flood stages.")]
        public double repairBaseCost = 25.0;

        [Header("River Coin Pickups")]
        [Tooltip("Coins awarded when tapping a floating river coin pickup (Assignment 2: +5).")]
        public double coinPickupValue = 5.0;

        [Tooltip("Seconds between coin pickup spawns along the river.")]
        [Min(1f)]
        public float coinPickupSpawnInterval = 7f;

        [Tooltip("Maximum uncollected coin pickups allowed in the scene at once.")]
        [Min(1)]
        public int maxActiveCoinPickups = 3;

        [Header("Offline Earnings")]
        [Tooltip("Minimum seconds away before offline earnings popup triggers.")]
        [Min(1f)]
        public double minOfflineSeconds = 5.0;

        [Tooltip("Maximum hours of offline earnings accumulated per session.")]
        [Min(0.1f)]
        public double maxOfflineHours = 8.0;

        [Tooltip("Multiplier applied to saved gate-based income/sec while offline.")]
        [Range(0.1f, 2.0f)]
        public double offlineIncomeMultiplier = 1.0;

        /// <summary>
        /// Computes upgrade cost for the given next upgrade step (n = 1 for first upgrade).
        /// </summary>
        public double GetUpgradeCost(int nextUpgradeNumber)
        {
            int exponent = Mathf.Max(0, nextUpgradeNumber - 1);
            return System.Math.Round(
                upgradeBaseCost * System.Math.Pow(upgradeCostGrowth, exponent),
                System.MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Computes payout multiplier for a wheel at the given upgrade level (level 0 = 1.0x).
        /// </summary>
        public double GetPowerMultiplier(int upgradeLevel)
        {
            return 1.0 + Mathf.Max(0, upgradeLevel) * upgradePowerStep;
        }
    }
}
