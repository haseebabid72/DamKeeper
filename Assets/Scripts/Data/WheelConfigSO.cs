using UnityEngine;

namespace DamKeeper.Data
{
    /// <summary>
    /// Defines the performance characteristics and sweet spot limits for a water wheel type.
    /// </summary>
    [CreateAssetMenu(fileName = "WheelConfig", menuName = "DamKeeper/Wheel Config")]
    public class WheelConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public string wheelName = "Wooden Wheel";
        public Color accentColor = new Color(0.545f, 0.353f, 0.169f, 1f);

        [Header("Economy")]
        [Tooltip("Coins earned per effective unit of water per second at upgrade level 0.")]
        [Min(0.1f)]
        public double baseCoinsPerWaterUnit = 1.0;

        [Header("Flow Sweet Spot (units/sec)")]
        [Tooltip("Below this flow, the wheel stalls and produces 0 coins/sec.")]
        [Min(0f)]
        public float minFlow = 0.8f;

        [Tooltip("Maximum flow converted efficiently into power. Excess flow spills without extra base income.")]
        [Min(0.5f)]
        public float optimalFlow = 3.0f;

        [Tooltip("Above this flow (when flood damage is enabled), the wheel takes damage.")]
        [Min(0.5f)]
        public float maxSafeFlow = 3.8f;

        [Header("Rotation & Flood Damage")]
        [Tooltip("Visual rotation speed (degrees/sec) per unit of water flow.")]
        public float degreesPerSecondPerFlow = 55f;

        [Tooltip("Damage % added per second per unit of flow above maxSafeFlow.")]
        [Min(1f)]
        public float damagePercentPerExcessFlowPerSec = 18f;
    }
}
