using System;
using UnityEngine;
using DamKeeper.Core;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    public enum WheelFlowStatus
    {
        Empty,
        Stalled,
        Optimal,
        Overflow,
        Broken
    }

    /// <summary>
    /// Represents a buildable water wheel slot on a river branch.
    /// Supports visible 3D evolution (Wooden Wheel -> Dam Turbine -> Hydro Station),
    /// sweet spot payouts, flood damage, repair, and meta upgrade multipliers.
    /// </summary>
    public class WheelSlot : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private string slotLabel = "Wheel A";
        [SerializeField] private WheelConfigSO wheelConfig;
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private double unlockCost = 10.0;

        [Header("Visual References")]
        [SerializeField] private GameObject emptyPadVisual;
        [SerializeField] private GameObject builtWheelRoot;
        [SerializeField] private Transform wheelSpinPivot;
        [SerializeField] private Renderer wheelRingRenderer;
        [SerializeField] private Renderer padRenderer;
        [SerializeField] private ParticleSystem splashParticles;
        [SerializeField] private ParticleSystem overloadParticles;

        [Header("Evolution Tiers (Tier 0 = Wooden, Tier 1 = Dam Turbine, Tier 2 = Hydro Station)")]
        [SerializeField] private GameObject tier0Visual;
        [SerializeField] private GameObject tier1Visual;
        [SerializeField] private GameObject tier2Visual;

        [Header("Feedback & Animation")]
        [SerializeField] private Animator slotAnimator;
        [SerializeField] private float popupIntervalSeconds = 1.25f;
        [SerializeField] private float shakeAmplitude = 0.06f;

        private static readonly int AnimStateHash = Animator.StringToHash("AnimState");

        public string SlotLabel => slotLabel;
        public WheelConfigSO Config => wheelConfig;
        public double UnlockCost => unlockCost;
        public bool IsBuilt { get; private set; }
        public bool IsBroken { get; private set; }
        public int UpgradeLevel { get; private set; }
        public int EvolutionTier { get; private set; }
        public float CurrentFlow { get; private set; }
        public float DamagePercent { get; private set; }
        public double CurrentIncomePerSec { get; private set; }
        public WheelFlowStatus Status { get; private set; } = WheelFlowStatus.Empty;

        public float EffectiveMaxSafeFlow => wheelConfig != null
            ? wheelConfig.maxSafeFlow + _metaSafeFlowBonus
            : 4.5f;

        public event Action<WheelSlot> OnWheelDamagedDestroyed;
        public event Action<WheelSlot> OnWheelStateChanged;

        private bool _allowFloodDamage;
        private float _stageCostScale = 1f;
        private double _metaPowerMultiplier = 1.0;
        private float _metaSafeFlowBonus = 0f;
        private float _popupTimer;
        private double _pendingPopupCoins;
        private Vector3 _builtRootInitialLocalPos;
        private Material _wheelMat;
        private Material _padMat;
        private float _pulseTimer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (builtWheelRoot != null)
            {
                _builtRootInitialLocalPos = builtWheelRoot.transform.localPosition;
            }

            if (wheelRingRenderer != null)
                _wheelMat = Application.isPlaying ? wheelRingRenderer.material : wheelRingRenderer.sharedMaterial;
            if (padRenderer != null)
                _padMat = Application.isPlaying ? padRenderer.material : padRenderer.sharedMaterial;
        }

        public void ConfigureVisuals(
            GameObject emptyPad,
            GameObject wheelRoot,
            Transform spinPivot,
            Renderer ringRenderer,
            Renderer padRend,
            ParticleSystem splash,
            ParticleSystem overload,
            GameObject tier0 = null,
            GameObject tier1 = null,
            GameObject tier2 = null,
            Animator animator = null)
        {
            emptyPadVisual = emptyPad;
            builtWheelRoot = wheelRoot;
            wheelSpinPivot = spinPivot;
            wheelRingRenderer = ringRenderer;
            padRenderer = padRend;
            splashParticles = splash;
            overloadParticles = overload;
            tier0Visual = tier0;
            tier1Visual = tier1;
            tier2Visual = tier2;
            slotAnimator = animator;

            if (builtWheelRoot != null) _builtRootInitialLocalPos = builtWheelRoot.transform.localPosition;
            if (wheelRingRenderer != null)
                _wheelMat = Application.isPlaying ? wheelRingRenderer.material : wheelRingRenderer.sharedMaterial;
            if (padRenderer != null)
                _padMat = Application.isPlaying ? padRenderer.material : padRenderer.sharedMaterial;
        }

        /// <summary>
        /// Initializes or resets this slot from stage configuration data and current meta upgrades.
        /// </summary>
        public void InitializeSlot(
            StageWheelSlotData slotData,
            EconomyConfigSO economy,
            bool allowFlood,
            float stageCostScale = 1f,
            double metaPowerMult = 1.0,
            float metaSafeFlowBonus = 0f,
            int evolutionTier = 0)
        {
            economyConfig = economy;
            _allowFloodDamage = allowFlood;
            _stageCostScale = Mathf.Max(1f, stageCostScale);
            _metaPowerMultiplier = System.Math.Max(1.0, metaPowerMult);
            _metaSafeFlowBonus = Mathf.Max(0f, metaSafeFlowBonus);
            EvolutionTier = Mathf.Clamp(evolutionTier, 0, 2);

            if (slotData != null)
            {
                slotLabel = slotData.slotLabel;
                wheelConfig = slotData.wheelConfig;
                unlockCost = slotData.unlockCost;
                IsBuilt = !slotData.startEmpty;
            }
            else
            {
                IsBuilt = false;
            }

            IsBroken = false;
            UpgradeLevel = 0;
            DamagePercent = 0f;
            CurrentFlow = 0f;
            CurrentIncomePerSec = 0.0;
            _popupTimer = 0f;
            _pendingPopupCoins = 0.0;

            RefreshVisualState();
            UpdateStatusAndIncome();
            OnWheelStateChanged?.Invoke(this);
        }

        /// <summary>
        /// Updates meta upgrade multipliers & visible wheel evolution live without resetting the stage.
        /// </summary>
        public void ApplyMetaBonuses(double metaPowerMult, float metaSafeFlowBonus, int evolutionTier)
        {
            _metaPowerMultiplier = System.Math.Max(1.0, metaPowerMult);
            _metaSafeFlowBonus = Mathf.Max(0f, metaSafeFlowBonus);
            int clampedTier = Mathf.Clamp(evolutionTier, 0, 2);
            if (clampedTier != EvolutionTier)
            {
                EvolutionTier = clampedTier;
                _pulseTimer = 0.45f;
            }
            RefreshVisualState();
            UpdateStatusAndIncome();
            OnWheelStateChanged?.Invoke(this);
        }

        public double GetNextUpgradeCost()
        {
            double baseVal = economyConfig != null ? economyConfig.GetUpgradeCost(UpgradeLevel + 1) : 30.0;
            return System.Math.Round(baseVal * _stageCostScale, System.MidpointRounding.AwayFromZero);
        }

        public double GetRepairCost()
        {
            double baseRepair = (economyConfig != null ? economyConfig.repairBaseCost : 25.0) * _stageCostScale;
            return System.Math.Max(5.0, System.Math.Round(baseRepair * (DamagePercent / 100.0)));
        }

        public bool TryBuy(GameManager gameManager)
        {
            if (IsBuilt || gameManager == null) return false;
            if (!gameManager.TrySpendCoins(unlockCost)) return false;

            IsBuilt = true;
            IsBroken = false;
            DamagePercent = 0f;
            _pulseTimer = 0.35f;

            RefreshVisualState();
            UpdateStatusAndIncome();

            FeedbackManager.Instance?.PlayBuildFeedback(transform.position, $"{slotLabel} Built!");
            OnWheelStateChanged?.Invoke(this);
            return true;
        }

        public bool TryUpgrade(GameManager gameManager)
        {
            if (!IsBuilt || IsBroken || gameManager == null) return false;

            double cost = GetNextUpgradeCost();
            if (!gameManager.TrySpendCoins(cost)) return false;

            UpgradeLevel++;
            _pulseTimer = 0.35f;
            UpdateStatusAndIncome();

            FeedbackManager.Instance?.PlayUpgradeFeedback(transform.position, $"Lv.{UpgradeLevel + 1}!");
            OnWheelStateChanged?.Invoke(this);
            return true;
        }

        public bool TryRepair(GameManager gameManager)
        {
            if (!IsBuilt || DamagePercent <= 0.1f || gameManager == null) return false;

            double cost = GetRepairCost();
            if (!gameManager.TrySpendCoins(cost)) return false;

            DamagePercent = 0f;
            IsBroken = false;
            _pulseTimer = 0.3f;
            UpdateStatusAndIncome();

            FeedbackManager.Instance?.PlayUpgradeFeedback(transform.position, "Repaired!");
            OnWheelStateChanged?.Invoke(this);
            return true;
        }

        /// <summary>
        /// Called when a physics DebrisLog collides with this wheel slot via OnTriggerEnter.
        /// </summary>
        public void ApplyDebrisImpact(float impactDamagePercent)
        {
            if (!IsBuilt || IsBroken) return;

            DamagePercent = Mathf.Min(100f, DamagePercent + Mathf.Max(1f, impactDamagePercent));
            _pulseTimer = 0.35f;

            if (_allowFloodDamage && DamagePercent >= 100f)
            {
                IsBroken = true;
                Status = WheelFlowStatus.Broken;
                CurrentIncomePerSec = 0.0;
                FeedbackManager.Instance?.PlayDamageBreakFeedback(transform.position, $"{slotLabel} SMASHED!");
                OnWheelStateChanged?.Invoke(this);
                OnWheelDamagedDestroyed?.Invoke(this);
                return;
            }

            FeedbackManager.Instance?.PlayDamageBreakFeedback(transform.position, $"LOG HIT! -{impactDamagePercent:F0}%");
            UpdateStatusAndIncome();
            OnWheelStateChanged?.Invoke(this);
        }

        public double TickSimulation(float flowUnitsPerSec, float deltaTime, bool isPlaying)
        {
            CurrentFlow = Mathf.Max(0f, flowUnitsPerSec);
            UpdateStatusAndIncome();

            if (!IsBuilt || wheelConfig == null)
            {
                SetParticles(false, false);
                return 0.0;
            }

            if (!IsBroken && CurrentFlow >= wheelConfig.minFlow && wheelSpinPivot != null)
            {
                float spinSpeed = CurrentFlow * wheelConfig.degreesPerSecondPerFlow;
                wheelSpinPivot.Rotate(Vector3.right, spinSpeed * deltaTime, Space.Self);
            }

            if (_pulseTimer > 0f && builtWheelRoot != null)
            {
                _pulseTimer -= deltaTime;
                float scaleBump = 1f + Mathf.Sin(Mathf.Clamp01(_pulseTimer / 0.35f) * Mathf.PI) * 0.22f;
                builtWheelRoot.transform.localScale = Vector3.one * scaleBump;
            }
            else if (builtWheelRoot != null)
            {
                builtWheelRoot.transform.localScale = Vector3.one;
            }

            if (!isPlaying || IsBroken)
            {
                SetParticles(false, false);
                return 0.0;
            }

            float safeLimit = EffectiveMaxSafeFlow;
            if (_allowFloodDamage && CurrentFlow > safeLimit)
            {
                float excess = CurrentFlow - safeLimit;
                DamagePercent = Mathf.Min(100f, DamagePercent + excess * wheelConfig.damagePercentPerExcessFlowPerSec * deltaTime);

                if (builtWheelRoot != null)
                {
                    Vector3 shakeOffset = new Vector3(
                        UnityEngine.Random.Range(-shakeAmplitude, shakeAmplitude),
                        UnityEngine.Random.Range(-shakeAmplitude * 0.5f, shakeAmplitude * 0.5f),
                        0f);
                    builtWheelRoot.transform.localPosition = _builtRootInitialLocalPos + shakeOffset;
                }

                if (DamagePercent >= 100f && !IsBroken)
                {
                    IsBroken = true;
                    Status = WheelFlowStatus.Broken;
                    CurrentIncomePerSec = 0.0;
                    SetParticles(false, true);
                    FeedbackManager.Instance?.PlayDamageBreakFeedback(transform.position, $"{slotLabel} FLOODED!");
                    OnWheelStateChanged?.Invoke(this);
                    OnWheelDamagedDestroyed?.Invoke(this);
                    return 0.0;
                }
            }
            else if (builtWheelRoot != null)
            {
                builtWheelRoot.transform.localPosition = _builtRootInitialLocalPos;
            }

            bool isSpinning = CurrentFlow >= wheelConfig.minFlow;
            bool isOverloaded = _allowFloodDamage && CurrentFlow > safeLimit;
            SetParticles(isSpinning, isOverloaded);

            double earned = CurrentIncomePerSec * deltaTime;
            if (earned > 0.0)
            {
                _pendingPopupCoins += earned;
                _popupTimer += deltaTime;
                if (_popupTimer >= popupIntervalSeconds)
                {
                    _popupTimer = 0f;
                    if (_pendingPopupCoins >= 0.5)
                    {
                        FeedbackManager.Instance?.SpawnFloatingText(
                            transform.position + Vector3.up * 1.4f,
                            $"+{NumberFormatter.Format(_pendingPopupCoins, 1)}",
                            new Color(1f, 0.88f, 0.25f));
                        _pendingPopupCoins = 0.0;
                    }
                }
            }

            return earned;
        }

        private void UpdateStatusAndIncome()
        {
            if (!IsBuilt || wheelConfig == null)
            {
                Status = WheelFlowStatus.Empty;
                CurrentIncomePerSec = 0.0;
                ApplyStatusTint();
                return;
            }

            if (IsBroken)
            {
                Status = WheelFlowStatus.Broken;
                CurrentIncomePerSec = 0.0;
                ApplyStatusTint();
                return;
            }

            if (CurrentFlow < wheelConfig.minFlow)
            {
                Status = WheelFlowStatus.Stalled;
                CurrentIncomePerSec = 0.0;
                ApplyStatusTint();
                return;
            }

            float effectiveFlow = Mathf.Min(CurrentFlow, wheelConfig.optimalFlow);
            double stagePower = economyConfig != null ? economyConfig.GetPowerMultiplier(UpgradeLevel) : 1.0;
            CurrentIncomePerSec = effectiveFlow * wheelConfig.baseCoinsPerWaterUnit * stagePower * _metaPowerMultiplier;

            Status = (_allowFloodDamage && CurrentFlow > EffectiveMaxSafeFlow)
                ? WheelFlowStatus.Overflow
                : WheelFlowStatus.Optimal;

            ApplyStatusTint();
        }

        private void RefreshVisualState()
        {
            if (emptyPadVisual != null) emptyPadVisual.SetActive(!IsBuilt);
            if (builtWheelRoot != null) builtWheelRoot.SetActive(IsBuilt);

            if (tier0Visual != null) tier0Visual.SetActive(EvolutionTier == 0);
            if (tier1Visual != null) tier1Visual.SetActive(EvolutionTier == 1);
            if (tier2Visual != null) tier2Visual.SetActive(EvolutionTier >= 2);
            UpdateAnimatorState();
        }

        private void UpdateAnimatorState()
        {
            if (slotAnimator == null || !slotAnimator.isActiveAndEnabled || slotAnimator.runtimeAnimatorController == null) return;

            // 3-state AnimatorController: 0 = EmptyIdle, 1 = OptimalSpin, 2 = OverloadAlert
            int stateVal = 0;
            if (IsBuilt)
            {
                stateVal = (Status == WheelFlowStatus.Overflow || Status == WheelFlowStatus.Broken || DamagePercent > 20f) ? 2 : 1;
            }
            slotAnimator.SetInteger(AnimStateHash, stateVal);
        }

        private void ApplyStatusTint()
        {
            Color targetColor = wheelConfig != null ? wheelConfig.accentColor : new Color(0.55f, 0.35f, 0.17f);
            switch (Status)
            {
                case WheelFlowStatus.Stalled:
                    targetColor = Color.Lerp(targetColor, new Color(0.95f, 0.78f, 0.22f), 0.45f);
                    break;
                case WheelFlowStatus.Overflow:
                    targetColor = Color.Lerp(targetColor, new Color(0.92f, 0.22f, 0.18f), 0.65f);
                    break;
                case WheelFlowStatus.Broken:
                    targetColor = new Color(0.25f, 0.25f, 0.27f);
                    break;
            }

            SetRendererColor(_wheelMat, targetColor);
            if (_padMat != null)
            {
                SetRendererColor(_padMat, new Color(0.95f, 0.55f, 0.16f, 0.85f));
            }
            UpdateAnimatorState();
        }

        private static void SetRendererColor(Material mat, Color col)
        {
            if (mat == null) return;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, col);
            else if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, col);
        }

        private void SetParticles(bool splashActive, bool overloadActive)
        {
            if (splashParticles != null)
            {
                var emission = splashParticles.emission;
                emission.enabled = splashActive;
            }

            if (overloadParticles != null)
            {
                var emission = overloadParticles.emission;
                emission.enabled = overloadActive;
            }
        }
    }
}
