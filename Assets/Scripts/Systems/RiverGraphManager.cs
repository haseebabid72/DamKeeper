using System.Collections.Generic;
using UnityEngine;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Evaluates the river DAG from Mountain Source through 1-3 DamGates to 2-4 WheelSlots and downstream Village.
    /// </summary>
    public class RiverGraphManager : MonoBehaviour
    {
        [Header("Upstream Source")]
        [SerializeField] private RiverBranchVisual upstreamVisual;
        [SerializeField] private RiverBranchVisual downstreamVillageVisual;

        [Header("Gates")]
        [SerializeField] private DamGate primaryGate;
        [SerializeField] private DamGate secondaryGate;
        [SerializeField] private DamGate tertiaryGate;
        [SerializeField] private GameObject secondaryBranchGroup;
        [SerializeField] private GameObject tertiaryBranchGroup;

        [Header("Wheel Slots (0=A, 1=B, 2=C, 3=D)")]
        [SerializeField] private WheelSlot[] wheelSlots = new WheelSlot[4];

        [Header("Downstream Channel Visuals per Slot (0=A, 1=B, 2=C, 3=D)")]
        [SerializeField] private RiverBranchVisual[] slotAVisuals;
        [SerializeField] private RiverBranchVisual[] slotBVisuals;
        [SerializeField] private RiverBranchVisual[] slotCVisuals;
        [SerializeField] private RiverBranchVisual[] slotDVisuals;

        public DamGate PrimaryGate => primaryGate;
        public DamGate SecondaryGate => secondaryGate;
        public DamGate TertiaryGate => tertiaryGate;
        public float CurrentSourceFlow { get; private set; }
        public int ActiveGateCount { get; private set; } = 1;
        public int ActiveWheelCount { get; private set; } = 2;

        private readonly float[] _latestFlows = new float[4];

        public void Configure(
            RiverBranchVisual upstream,
            RiverBranchVisual village,
            DamGate gate1,
            DamGate gate2,
            DamGate gate3,
            GameObject gate2Group,
            GameObject gate3Group,
            WheelSlot[] slots,
            RiverBranchVisual[] slotAChain = null,
            RiverBranchVisual[] slotBChain = null,
            RiverBranchVisual[] slotCChain = null,
            RiverBranchVisual[] slotDChain = null)
        {
            upstreamVisual = upstream;
            downstreamVillageVisual = village;
            primaryGate = gate1;
            secondaryGate = gate2;
            tertiaryGate = gate3;
            secondaryBranchGroup = gate2Group;
            tertiaryBranchGroup = gate3Group;
            wheelSlots = slots;
            slotAVisuals = slotAChain;
            slotBVisuals = slotBChain;
            slotCVisuals = slotCChain;
            slotDVisuals = slotDChain;
        }

        /// <summary>
        /// Sets up gates and wheel slots according to StageConfigSO and current meta upgrades.
        /// </summary>
        public void ApplyStageConfig(
            StageConfigSO stage,
            EconomyConfigSO economy,
            double metaPowerMult = 1.0,
            float metaSafeFlowBonus = 0f,
            int evolutionTier = 0)
        {
            if (stage == null) return;

            ActiveGateCount = Mathf.Clamp(stage.activeGateCount, 1, 3);
            ActiveWheelCount = Mathf.Min(wheelSlots.Length, stage.wheelSlots != null ? stage.wheelSlots.Length : 2);

            if (secondaryBranchGroup != null) secondaryBranchGroup.SetActive(ActiveGateCount >= 2);
            if (tertiaryBranchGroup != null) tertiaryBranchGroup.SetActive(ActiveGateCount >= 3);

            if (primaryGate != null) primaryGate.SetSplit(stage.defaultPrimaryGateSplit, notify: false);

            if (secondaryGate != null)
            {
                secondaryGate.gameObject.SetActive(ActiveGateCount >= 2);
                secondaryGate.SetSplit(stage.defaultSecondaryGateSplit, notify: false);
            }

            if (tertiaryGate != null)
            {
                tertiaryGate.gameObject.SetActive(ActiveGateCount >= 3);
                tertiaryGate.SetSplit(stage.defaultTertiaryGateSplit, notify: false);
            }

            for (int i = 0; i < wheelSlots.Length; i++)
            {
                if (wheelSlots[i] == null) continue;
                bool active = i < ActiveWheelCount;
                wheelSlots[i].gameObject.SetActive(active);
                if (active && stage.wheelSlots != null && i < stage.wheelSlots.Length)
                {
                    wheelSlots[i].InitializeSlot(
                        stage.wheelSlots[i],
                        economy,
                        stage.allowFloodDamage,
                        stage.stageUpgradeCostScale,
                        metaPowerMult,
                        metaSafeFlowBonus,
                        evolutionTier);
                }
            }

            EvaluateGraph(stage.baseSourceFlow);
        }

        public void ApplyMetaBonusesToActiveSlots(double metaPowerMult, float metaSafeFlowBonus, int evolutionTier)
        {
            for (int i = 0; i < ActiveWheelCount && i < wheelSlots.Length; i++)
            {
                wheelSlots[i]?.ApplyMetaBonuses(metaPowerMult, metaSafeFlowBonus, evolutionTier);
            }
        }

        /// <summary>
        /// Propagates source flow through all active gates and stores flow assigned to each wheel slot.
        /// </summary>
        public void EvaluateGraph(float sourceFlowUnitsPerSec)
        {
            CurrentSourceFlow = Mathf.Max(0f, sourceFlowUnitsPerSec);

            if (upstreamVisual != null) upstreamVisual.SetFlow(CurrentSourceFlow);
            if (primaryGate == null) return;

            primaryGate.EvaluateFlow(CurrentSourceFlow);

            if (ActiveGateCount == 1)
            {
                // 1 Gate -> Wheel A (0) & Wheel B (1)
                AssignSlotFlow(0, primaryGate.LeftOutFlow);
                AssignSlotFlow(1, primaryGate.RightOutFlow);
            }
            else if (ActiveGateCount == 2)
            {
                // 2 Gates -> Wheel A (0), SecondaryGate -> Wheel B (1) & Wheel C (2)
                AssignSlotFlow(0, primaryGate.LeftOutFlow);
                if (secondaryGate != null)
                {
                    secondaryGate.EvaluateFlow(primaryGate.RightOutFlow);
                    AssignSlotFlow(1, secondaryGate.LeftOutFlow);
                    AssignSlotFlow(2, secondaryGate.RightOutFlow);
                }
            }
            else
            {
                // 3 Gates -> TertiaryGate (Left: Wheel A (0) & Wheel D (3)), SecondaryGate (Right: Wheel B (1) & Wheel C (2))
                if (tertiaryGate != null)
                {
                    tertiaryGate.EvaluateFlow(primaryGate.LeftOutFlow);
                    AssignSlotFlow(0, tertiaryGate.LeftOutFlow);
                    AssignSlotFlow(3, tertiaryGate.RightOutFlow);
                }
                if (secondaryGate != null)
                {
                    secondaryGate.EvaluateFlow(primaryGate.RightOutFlow);
                    AssignSlotFlow(1, secondaryGate.LeftOutFlow);
                    AssignSlotFlow(2, secondaryGate.RightOutFlow);
                }
            }

            if (downstreamVillageVisual != null) downstreamVillageVisual.SetFlow(CurrentSourceFlow);
        }

        private void AssignSlotFlow(int index, float flow)
        {
            if (index >= 0 && index < _latestFlows.Length) _latestFlows[index] = flow;

            RiverBranchVisual[] chain = index switch
            {
                0 => slotAVisuals,
                1 => slotBVisuals,
                2 => slotCVisuals,
                3 => slotDVisuals,
                _ => null
            };
            if (chain != null)
            {
                for (int i = 0; i < chain.Length; i++)
                {
                    if (chain[i] != null) chain[i].SetFlow(flow);
                }
            }
        }

        public float GetSlotFlow(int index)
        {
            return (index >= 0 && index < _latestFlows.Length) ? _latestFlows[index] : 0f;
        }

        public IReadOnlyList<WheelSlot> GetActiveSlots()
        {
            List<WheelSlot> active = new List<WheelSlot>(ActiveWheelCount);
            for (int i = 0; i < ActiveWheelCount && i < wheelSlots.Length; i++)
            {
                if (wheelSlots[i] != null && wheelSlots[i].gameObject.activeSelf)
                {
                    active.Add(wheelSlots[i]);
                }
            }
            return active;
        }
    }
}
