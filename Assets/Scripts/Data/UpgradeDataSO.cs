using System;
using UnityEngine;

namespace DamKeeper.Data
{
    public enum MetaUpgradeType
    {
        TurbinePower = 0,
        DamReinforcement = 1,
        ReservoirCapacity = 2,
        NightShiftAutomation = 3
    }

    /// <summary>
    /// Data-driven ScriptableObject defining a permanent meta-shop upgrade with exponential cost growth.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeData", menuName = "DamKeeper/Meta Upgrade Data")]
    public class UpgradeDataSO : ScriptableObject
    {
        [Header("Identity")]
        public MetaUpgradeType upgradeType = MetaUpgradeType.TurbinePower;
        public string upgradeName = "Turbine Power";
        [TextArea(2, 3)]
        public string description = "Increases water wheel coin output (+25%/lv) and evolves wheel models.";

        [Header("Cost Curve: cost = baseCost * costGrowth^level")]
        [Min(1)]
        public double baseCost = 50.0;
        public double costGrowth = 1.55;
        public float valuePerLevel = 0.25f;
        [Min(1)]
        public int maxLevel = 10;

        /// <summary>
        /// Returns the coin cost to upgrade from currentLevel to currentLevel + 1.
        /// </summary>
        public double CostAt(int currentLevel)
        {
            if (currentLevel >= maxLevel) return 0.0;
            return Math.Round(baseCost * Math.Pow(costGrowth, currentLevel), MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Returns the cumulative bonus value at the given upgrade level.
        /// </summary>
        public float BonusAt(int currentLevel)
        {
            return Mathf.Clamp(currentLevel, 0, maxLevel) * valuePerLevel;
        }

        public string GetEffectSummary(int currentLevel)
        {
            switch (upgradeType)
            {
                case MetaUpgradeType.TurbinePower:
                    return $"+{Mathf.RoundToInt(BonusAt(currentLevel) * 100f)}% Output  (Tier {GetEvolutionTier(currentLevel) + 1}/3)";
                case MetaUpgradeType.DamReinforcement:
                    return $"+{BonusAt(currentLevel):F1} u/s Safe Flow";
                case MetaUpgradeType.ReservoirCapacity:
                    return $"+{Mathf.RoundToInt(BonusAt(currentLevel))} Reservoir Cap";
                case MetaUpgradeType.NightShiftAutomation:
                    return $"+{Mathf.RoundToInt(BonusAt(currentLevel) * 100f)}% Offline Rate";
                default:
                    return $"+{BonusAt(currentLevel):F2}";
            }
        }

        /// <summary>
        /// Maps Turbine Power level to visible 3D evolution stage:
        /// Tier 0 (Lv 0-1): Wooden Wheel, Tier 1 (Lv 2-3): Reinforced Dam Turbine, Tier 2 (Lv 4+): Hydro Power Station.
        /// </summary>
        public static int GetEvolutionTier(int turbinePowerLevel)
        {
            if (turbinePowerLevel >= 4) return 2;
            if (turbinePowerLevel >= 2) return 1;
            return 0;
        }
    }
}
