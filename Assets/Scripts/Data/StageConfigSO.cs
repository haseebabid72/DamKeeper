using System;
using UnityEngine;

namespace DamKeeper.Data
{
    public enum WeatherPhaseType
    {
        Calm,
        RainSurge,
        Drought,
        GreatFlood
    }

    [Serializable]
    public class WeatherEventData
    {
        public string label = "Rain Surge";
        public WeatherPhaseType phaseType = WeatherPhaseType.RainSurge;
        [Tooltip("Seconds into the stage when this weather event begins.")]
        public float startTimeSeconds = 25f;
        [Tooltip("Duration of this weather event in seconds.")]
        public float durationSeconds = 20f;
        [Tooltip("Multiplier applied to baseSourceFlow during this event.")]
        public float flowMultiplier = 1.55f;
    }

    /// <summary>
    /// Per-slot configuration inside a stage so each branch can host a specific wheel profile and unlock cost.
    /// </summary>
    [Serializable]
    public class StageWheelSlotData
    {
        public string slotLabel = "Wheel A";
        public WheelConfigSO wheelConfig;
        [Tooltip("Coins required to build the wheel on this empty slot.")]
        public double unlockCost = 10.0;
        [Tooltip("If true, the slot starts empty and must be bought by the player.")]
        public bool startEmpty = true;
    }

    /// <summary>
    /// Data-driven stage definition supporting all 10 Semester Project stages (Mountain Stream through Mega Dam Finale).
    /// </summary>
    [CreateAssetMenu(fileName = "StageConfig", menuName = "DamKeeper/Stage Config")]
    public class StageConfigSO : ScriptableObject
    {
        [Header("Stage Identity")]
        public int stageNumber = 1;
        public string stageName = "Mountain Stream";
        [TextArea(2, 4)]
        public string stageSubtitle = "TEACH: Drag the gate slider to balance water between two wheels.";

        [Header("Win & Fail Goals")]
        [Tooltip("Stage coin income needed during this stage run to clear the level.")]
        public double targetCoins = 500.0;

        [Tooltip("Bonus Meta Coins awarded when clearing this stage.")]
        public double clearBonusCoins = 100.0;

        [Tooltip("Stage time limit in seconds. Failing to reach targetCoins before 0 triggers Time Up fail.")]
        [Min(30f)]
        public float timeLimitSeconds = 180f;

        [Tooltip("Multiplier applied to in-stage wheel upgrade costs to pace late stages.")]
        [Min(1f)]
        public float stageUpgradeCostScale = 1f;

        [Header("3-Star Criteria")]
        [Tooltip("Target time (seconds) to earn 2+ stars.")]
        public float starTargetSeconds = 150f;

        [Tooltip("Maximum total seconds wheels may stay stalled/idle for 3 stars.")]
        public float maxIdleSecondsForThreeStars = 15f;

        [Tooltip("If true, earning 3 stars requires zero flood damage taken during the stage.")]
        public bool requireZeroDamageForThreeStars = false;

        [Tooltip("If true, earning 3 stars requires the reservoir never hitting empty during the stage.")]
        public bool requireReservoirNeverEmptyForThreeStars = false;

        [Header("River Source & Weather Timeline")]
        [Tooltip("Water flow entering from the mountains in units/sec.")]
        [Min(1f)]
        public float baseSourceFlow = 5.0f;

        [Tooltip("Enables wheel overload damage and destruction fail condition (off in Stage 1 tutorial).")]
        public bool allowFloodDamage = false;

        [Tooltip("How many seconds ahead the forecast bar displays upcoming weather.")]
        public float forecastHorizonSeconds = 30f;

        [Tooltip("Ordered weather events (Rain Surge, Drought, Great Flood).")]
        public WeatherEventData[] weatherTimeline = new WeatherEventData[0];

        // Legacy single-surge fields retained for backward compatibility with verification tests.
        [HideInInspector] public bool hasRainSurge = false;
        [HideInInspector] public float rainSurgeStartSeconds = 35f;
        [HideInInspector] public float rainSurgeDurationSeconds = 20f;
        [HideInInspector] public float rainSurgeMultiplier = 1.6f;

        [Header("Reservoir (Stages 3-10)")]
        public bool hasReservoir = false;
        public float baseReservoirCapacity = 40f;
        public float reservoirChargeRate = 2.5f;
        public float reservoirReleaseRate = 3.5f;

        [Header("Floating Debris Logs (Physics Hazard, Stages 6-10)")]
        public bool hasDebrisLogs = false;
        [Min(3f)]
        public float debrisSpawnInterval = 9f;
        public int maxActiveDebrisLogs = 3;

        [Header("Night Shift Twist (Boss Stages 5 & 10)")]
        public bool hasNightShift = false;
        public float nightShiftStartSeconds = 45f;
        public float nightShiftRealDurationSeconds = 10f;
        [Tooltip("Simulation speed multiplier during Night Shift (e.g., 12x = 120s in 10s).")]
        public float nightShiftSimMultiplier = 12f;

        [Header("Topology (1-3 Gates, 2-4 Wheels)")]
        [Tooltip("Number of active gates (1 = 2 wheels, 2 = 3 wheels, 3 = 4 wheels).")]
        [Range(1, 3)]
        public int activeGateCount = 1;

        [Range(0f, 1f)] public float defaultPrimaryGateSplit = 0.5f;
        [Range(0f, 1f)] public float defaultSecondaryGateSplit = 0.5f;
        [Range(0f, 1f)] public float defaultTertiaryGateSplit = 0.5f;

        [Tooltip("Configured wheel slots for this stage.")]
        public StageWheelSlotData[] wheelSlots = new StageWheelSlotData[0];
    }
}
