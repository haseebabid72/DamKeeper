using System;
using System.Collections.Generic;
using UnityEngine;
using DamKeeper.Core;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        Won,
        Failed
    }

    public struct StageResultSummary
    {
        public bool IsWin;
        public string Title;
        public string Reason;
        public int StarsEarned;
        public double StageCoinsEarned;
        public double ClearBonusCoins;
        public double TargetCoins;
        public float ElapsedTime;
        public double AdDoubleRewardAmount;
    }

    /// <summary>
    /// Central coordinator for Dam Keeper's complete game loop:
    /// Menu/Pause/Win/Fail state machine, persistent MetaCoins, 5 stages, weather timeline & forecast,
    /// reservoir, Night Shift fast-forward, Meta Shop upgrades, SaveSystem, and 2x Rewarded Ad bonus.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Data Configuration")]
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private StageConfigSO[] stages = new StageConfigSO[0];
        [SerializeField] private UpgradeDataSO[] metaUpgrades = new UpgradeDataSO[0];
        [SerializeField] private bool startInMenu = true;

        [Header("Scene Systems")]
        [SerializeField] private RiverGraphManager riverGraph;
        [SerializeField] private ReservoirSystem reservoir;
        [SerializeField] private CoinPickupSpawner coinSpawner;
        [SerializeField] private DebrisSpawner debrisSpawner;
        [SerializeField] private OfflineEarningsManager offlineManager;
        [SerializeField] private DailyChallengeManager dailyChallengeManager;

        public EconomyConfigSO EconomyConfig => economyConfig;
        public StageConfigSO[] Stages => stages;
        public UpgradeDataSO[] MetaUpgrades => metaUpgrades;
        public StageConfigSO CurrentStage => (stages != null && stages.Length > 0) ? stages[CurrentStageIndex] : null;
        public int CurrentStageIndex { get; private set; }
        public int StageCount => stages != null ? stages.Length : 0;
        public RiverGraphManager RiverGraph => riverGraph;
        public ReservoirSystem Reservoir => reservoir;
        public DebrisSpawner DebrisSpawner => debrisSpawner;
        public OfflineEarningsManager OfflineManager => offlineManager;
        public DailyChallengeManager DailyChallenge => dailyChallengeManager;
        public bool IsDailyChallengeModifierActive { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Menu;

        /// <summary>Persistent Meta Coin balance stored in SaveSystem.</summary>
        public double MetaCoins
        {
            get => SaveSystem.Data.metaCoins;
            private set => SaveSystem.Data.metaCoins = Math.Max(0.0, value);
        }

        /// <summary>Alias kept compatible with Assignment 3 HUD & verification callers.</summary>
        public double CurrentCoins => MetaCoins;

        /// <summary>Coins accumulated specifically during the active stage run toward targetCoins.</summary>
        public double StageEarnedCoins { get; private set; }
        public double TotalIncomePerSec { get; private set; }
        public float ElapsedTime { get; private set; }
        public float RemainingTime { get; private set; }
        public float CurrentSourceFlow { get; private set; }
        public WeatherPhaseType CurrentWeatherPhase { get; private set; } = WeatherPhaseType.Calm;
        public string CurrentWeatherLabel { get; private set; } = "Calm";
        public bool IsRainSurgeActive => CurrentWeatherPhase == WeatherPhaseType.RainSurge || CurrentWeatherPhase == WeatherPhaseType.GreatFlood;
        public bool IsNightShiftActive { get; private set; }
        public float NightShiftRemainingRealSeconds { get; private set; }
        public bool AdRewardClaimedThisRun { get; private set; }
        public double LastRunAdRewardAmount { get; private set; }

        public event Action OnStageLoaded;
        public event Action<StageResultSummary> OnStageEnded;
        public event Action OnMetaDataChanged;

        private float _totalWheelIdleSeconds;
        private bool _anyDamageTaken;
        private float _snapshotTimer;
        private bool _nightShiftCompleted;

        public void Configure(
            EconomyConfigSO economy,
            StageConfigSO[] stageConfigs,
            UpgradeDataSO[] upgradeConfigs,
            RiverGraphManager graph,
            ReservoirSystem res,
            CoinPickupSpawner spawner,
            OfflineEarningsManager offline,
            bool bootToMenu = true,
            DebrisSpawner debris = null,
            DailyChallengeManager daily = null)
        {
            economyConfig = economy;
            stages = stageConfigs;
            metaUpgrades = upgradeConfigs;
            riverGraph = graph;
            reservoir = res;
            coinSpawner = spawner;
            offlineManager = offline;
            startInMenu = bootToMenu;
            debrisSpawner = debris;
            dailyChallengeManager = daily;
        }

        private void Start()
        {
            SaveSystem.Load();
            AudioManager.Instance?.ApplySavedVolumes();

            if (startInMenu)
            {
                EnterMenuMode();
            }
            else
            {
                LoadStage(0);
            }

            if (offlineManager != null)
            {
                offlineManager.CheckOfflineEarningsOnStart(GetMetaOfflineMultiplier());
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveOfflineSnapshot();
                SaveSystem.Save();
            }
        }

        private void OnApplicationQuit()
        {
            SaveOfflineSnapshot();
            SaveSystem.Save();
        }

        public void EnterMenuMode()
        {
            Time.timeScale = 1f;
            CurrentState = GameState.Menu;
            IsNightShiftActive = false;
            FeedbackManager.Instance?.ReleaseAllPopups();
            coinSpawner?.ResetSpawner();
            debrisSpawner?.ResetSpawner();

            // Show scenic Stage 1 background behind Main Menu
            if (stages != null && stages.Length > 0 && riverGraph != null)
            {
                riverGraph.ApplyStageConfig(
                    stages[0],
                    economyConfig,
                    GetMetaPowerMultiplier(),
                    GetMetaSafeFlowBonus(),
                    GetWheelEvolutionTier());
            }
            reservoir?.Initialize(false, 40f, 2f, 3f);
            OnMetaDataChanged?.Invoke();
        }

        public void LoadStage(int index)
        {
            if (stages == null || stages.Length == 0)
            {
                Debug.LogError("[DamKeeper] No StageConfigSO assets assigned to GameManager.");
                return;
            }

            Time.timeScale = 1f;
            CurrentStageIndex = Mathf.Clamp(index, 0, stages.Length - 1);
            StageConfigSO stage = CurrentStage;

            CurrentState = GameState.Playing;
            StageEarnedCoins = 0.0;
            TotalIncomePerSec = 0.0;
            ElapsedTime = 0f;
            RemainingTime = stage.timeLimitSeconds;
            CurrentWeatherPhase = WeatherPhaseType.Calm;
            CurrentWeatherLabel = "Calm";
            IsNightShiftActive = false;
            NightShiftRemainingRealSeconds = 0f;
            _nightShiftCompleted = false;
            _totalWheelIdleSeconds = 0f;
            _anyDamageTaken = false;
            _snapshotTimer = 0f;
            AdRewardClaimedThisRun = false;
            LastRunAdRewardAmount = 0.0;

            // Ensure the player never soft-locks if they spent all MetaCoins in the shop before starting a stage.
            double minStart = stage.wheelSlots != null && stage.wheelSlots.Length > 0
                ? stage.wheelSlots[0].unlockCost
                : (economyConfig != null ? economyConfig.startingCoins : 20.0);
            if (MetaCoins < minStart)
            {
                MetaCoins = minStart;
                SaveSystem.Save();
            }

            if (reservoir != null)
            {
                reservoir.Initialize(
                    stage.hasReservoir,
                    stage.baseReservoirCapacity + GetMetaReservoirBonus(),
                    stage.reservoirChargeRate,
                    stage.reservoirReleaseRate);
            }

            if (riverGraph != null)
            {
                riverGraph.ApplyStageConfig(
                    stage,
                    economyConfig,
                    GetMetaPowerMultiplier(),
                    GetMetaSafeFlowBonus(),
                    GetWheelEvolutionTier());
                SubscribeSlotEvents();
            }

            FeedbackManager.Instance?.ReleaseAllPopups();
            coinSpawner?.ResetSpawner();
            debrisSpawner?.ResetSpawner();

            OnStageLoaded?.Invoke();
            OnMetaDataChanged?.Invoke();
        }

        public void SetStartingCoinsForTest(double amount)
        {
            MetaCoins = amount;
            SaveSystem.Save();
            OnMetaDataChanged?.Invoke();
        }

        public void RestartStage()
        {
            Time.timeScale = 1f;
            LoadStage(CurrentStageIndex);
        }

        public void NextStage()
        {
            Time.timeScale = 1f;
            int next = (CurrentStageIndex + 1) % Mathf.Max(1, StageCount);
            LoadStage(next);
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            CurrentState = GameState.Paused;
            Time.timeScale = 0f;
            SaveOfflineSnapshot();
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
        }

        public void AddCoins(double amount)
        {
            if (amount <= 0.0) return;
            MetaCoins += amount;
            if (CurrentState == GameState.Playing)
            {
                StageEarnedCoins += amount;
                CheckWinCondition();
            }
            else
            {
                SaveSystem.Save();
            }
            OnMetaDataChanged?.Invoke();
        }

        public void AddMetaCoinsOnly(double amount)
        {
            if (amount <= 0.0) return;
            MetaCoins += amount;
            SaveSystem.Save();
            OnMetaDataChanged?.Invoke();
        }

        public bool TrySpendCoins(double amount)
        {
            if (CurrentState != GameState.Playing && CurrentState != GameState.Menu) return false;
            if (MetaCoins + 0.0001 < amount) return false;
            MetaCoins = Math.Max(0.0, MetaCoins - amount);
            SaveSystem.Save();
            OnMetaDataChanged?.Invoke();
            return true;
        }

        public bool TryBuyMetaUpgrade(MetaUpgradeType type)
        {
            UpgradeDataSO data = GetUpgradeConfig(type);
            if (data == null) return false;

            int currentLevel = SaveSystem.GetUpgradeLevel(type);
            if (currentLevel >= data.maxLevel) return false;

            double cost = data.CostAt(currentLevel);
            if (MetaCoins + 0.0001 < cost) return false;

            MetaCoins -= cost;
            SaveSystem.SetUpgradeLevel(type, currentLevel + 1);
            SaveSystem.Save();

            AudioManager.Instance?.PlayUpgrade();
            riverGraph?.ApplyMetaBonusesToActiveSlots(
                GetMetaPowerMultiplier(),
                GetMetaSafeFlowBonus(),
                GetWheelEvolutionTier());

            OnMetaDataChanged?.Invoke();
            return true;
        }

        public double ClaimMockAdDoubleReward()
        {
            if (AdRewardClaimedThisRun || LastRunAdRewardAmount <= 0.0) return 0.0;
            AdRewardClaimedThisRun = true;
            double reward = LastRunAdRewardAmount;
            AddMetaCoinsOnly(reward);
            AudioManager.Instance?.PlayAdReward();
            return reward;
        }

        public void TriggerOfflineSimulationDemo(double minutes = 2.0)
        {
            if (offlineManager == null || riverGraph == null) return;
            float split = riverGraph.PrimaryGate != null ? riverGraph.PrimaryGate.LeftSplitRatio : 0.5f;
            offlineManager.SimulateOfflineTime(minutes * 60.0, TotalIncomePerSec, split, GetMetaOfflineMultiplier());
        }

        public UpgradeDataSO GetUpgradeConfig(MetaUpgradeType type)
        {
            if (metaUpgrades == null) return null;
            foreach (var u in metaUpgrades)
            {
                if (u != null && u.upgradeType == type) return u;
            }
            return null;
        }

        public double GetMetaPowerMultiplier()
        {
            var data = GetUpgradeConfig(MetaUpgradeType.TurbinePower);
            int lvl = SaveSystem.GetUpgradeLevel(MetaUpgradeType.TurbinePower);
            return 1.0 + (data != null ? data.BonusAt(lvl) : lvl * 0.25);
        }

        public float GetMetaSafeFlowBonus()
        {
            var data = GetUpgradeConfig(MetaUpgradeType.DamReinforcement);
            int lvl = SaveSystem.GetUpgradeLevel(MetaUpgradeType.DamReinforcement);
            return data != null ? data.BonusAt(lvl) : lvl * 0.6f;
        }

        public float GetMetaReservoirBonus()
        {
            var data = GetUpgradeConfig(MetaUpgradeType.ReservoirCapacity);
            int lvl = SaveSystem.GetUpgradeLevel(MetaUpgradeType.ReservoirCapacity);
            return data != null ? data.BonusAt(lvl) : lvl * 15f;
        }

        public double GetMetaOfflineMultiplier()
        {
            var data = GetUpgradeConfig(MetaUpgradeType.NightShiftAutomation);
            int lvl = SaveSystem.GetUpgradeLevel(MetaUpgradeType.NightShiftAutomation);
            return 1.0 + (data != null ? data.BonusAt(lvl) : lvl * 0.20);
        }

        public int GetWheelEvolutionTier()
        {
            int lvl = SaveSystem.GetUpgradeLevel(MetaUpgradeType.TurbinePower);
            return UpgradeDataSO.GetEvolutionTier(lvl);
        }

        public WeatherEventData GetUpcomingWeatherEvent(out float secondsUntil)
        {
            secondsUntil = 0f;
            StageConfigSO stage = CurrentStage;
            if (stage == null || stage.weatherTimeline == null) return null;

            float horizon = stage.forecastHorizonSeconds > 0f ? stage.forecastHorizonSeconds : 30f;
            foreach (var ev in stage.weatherTimeline)
            {
                if (ev == null) continue;
                if (ev.startTimeSeconds > ElapsedTime && (ev.startTimeSeconds - ElapsedTime) <= horizon)
                {
                    secondsUntil = ev.startTimeSeconds - ElapsedTime;
                    return ev;
                }
            }
            return null;
        }

        private void SubscribeSlotEvents()
        {
            if (riverGraph == null) return;
            foreach (WheelSlot slot in riverGraph.GetActiveSlots())
            {
                slot.OnWheelDamagedDestroyed -= HandleWheelDestroyed;
                slot.OnWheelDamagedDestroyed += HandleWheelDestroyed;
            }
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing || CurrentStage == null || riverGraph == null) return;

            float realDt = Time.deltaTime;
            float simDt = realDt;

            // Stage 5 Night Shift: fast-forward saved gate setup while locking controls briefly
            if (CurrentStage.hasNightShift && !_nightShiftCompleted && !IsNightShiftActive &&
                ElapsedTime >= CurrentStage.nightShiftStartSeconds)
            {
                IsNightShiftActive = true;
                NightShiftRemainingRealSeconds = CurrentStage.nightShiftRealDurationSeconds;
            }

            if (IsNightShiftActive)
            {
                NightShiftRemainingRealSeconds -= realDt;
                simDt = realDt * Mathf.Max(1f, CurrentStage.nightShiftSimMultiplier);
                if (NightShiftRemainingRealSeconds <= 0f)
                {
                    IsNightShiftActive = false;
                    _nightShiftCompleted = true;
                }
            }

            ElapsedTime += simDt;
            RemainingTime = Mathf.Max(0f, RemainingTime - realDt);

            UpdateWeatherAndSourceFlow();
            float gateInputFlow = reservoir != null
                ? reservoir.ProcessFlow(CurrentSourceFlow, simDt)
                : CurrentSourceFlow;

            riverGraph.EvaluateGraph(gateInputFlow);

            double incomeRateSum = 0.0;
            IReadOnlyList<WheelSlot> slots = riverGraph.GetActiveSlots();
            bool anyWheelIdle = false;

            for (int i = 0; i < slots.Count; i++)
            {
                WheelSlot slot = slots[i];
                float flow = riverGraph.GetSlotFlow(i);
                double earned = slot.TickSimulation(flow, simDt, isPlaying: true);
                MetaCoins += earned;
                StageEarnedCoins += earned;
                incomeRateSum += slot.CurrentIncomePerSec;

                if (slot.IsBuilt && slot.Status == WheelFlowStatus.Stalled) anyWheelIdle = true;
                if (slot.DamagePercent > 0.5f) _anyDamageTaken = true;
            }

            TotalIncomePerSec = incomeRateSum;
            if (anyWheelIdle) _totalWheelIdleSeconds += realDt;

            _snapshotTimer += realDt;
            if (_snapshotTimer >= 3f)
            {
                _snapshotTimer = 0f;
                SaveOfflineSnapshot();
            }

            if (CheckWinCondition()) return;

            if (RemainingTime <= 0f)
            {
                EndStage(
                    isWin: false,
                    title: "TIME UP!",
                    reason: $"Earned {NumberFormatter.Format(StageEarnedCoins)} / {NumberFormatter.Format(CurrentStage.targetCoins)} stage coins before time expired.");
            }
        }

        public void SetDailyChallengeModifier(bool enabled)
        {
            IsDailyChallengeModifierActive = enabled;
            OnMetaDataChanged?.Invoke();
        }

        private void UpdateWeatherAndSourceFlow()
        {
            StageConfigSO stage = CurrentStage;
            CurrentWeatherPhase = WeatherPhaseType.Calm;
            CurrentWeatherLabel = "Calm";
            float mult = 1f;

            if (stage.weatherTimeline != null && stage.weatherTimeline.Length > 0)
            {
                foreach (var ev in stage.weatherTimeline)
                {
                    if (ev == null) continue;
                    if (ElapsedTime >= ev.startTimeSeconds && ElapsedTime < (ev.startTimeSeconds + ev.durationSeconds))
                    {
                        CurrentWeatherPhase = ev.phaseType;
                        CurrentWeatherLabel = ev.label;
                        mult = ev.flowMultiplier;
                        break;
                    }
                }
            }
            else if (stage.hasRainSurge &&
                     ElapsedTime >= stage.rainSurgeStartSeconds &&
                     ElapsedTime < (stage.rainSurgeStartSeconds + stage.rainSurgeDurationSeconds))
            {
                CurrentWeatherPhase = WeatherPhaseType.RainSurge;
                CurrentWeatherLabel = "Rain Surge";
                mult = stage.rainSurgeMultiplier;
            }

            if (IsDailyChallengeModifierActive && dailyChallengeManager?.CurrentChallenge != null)
            {
                mult *= dailyChallengeManager.CurrentChallenge.flowBonusMultiplier;
            }

            // Gentle natural alpine snowmelt current fluctuation on Stages 2+ so the river stays dynamic.
            if (stage.stageNumber >= 2)
            {
                float wave = 1f + Mathf.Sin(ElapsedTime * 0.22f) * 0.09f;
                mult *= wave;
            }

            CurrentSourceFlow = stage.baseSourceFlow * mult;
        }

        private bool CheckWinCondition()
        {
            if (CurrentState != GameState.Playing || CurrentStage == null) return false;
            if (StageEarnedCoins < CurrentStage.targetCoins) return false;

            int stars = 1;
            if (ElapsedTime <= CurrentStage.starTargetSeconds)
            {
                stars = 2;
                bool threeStarOk = true;
                if (CurrentStage.requireZeroDamageForThreeStars && _anyDamageTaken) threeStarOk = false;
                if (CurrentStage.requireReservoirNeverEmptyForThreeStars && reservoir != null && reservoir.WasEverEmptyAfterFill) threeStarOk = false;
                if (!CurrentStage.requireZeroDamageForThreeStars && !CurrentStage.requireReservoirNeverEmptyForThreeStars &&
                    _totalWheelIdleSeconds > CurrentStage.maxIdleSecondsForThreeStars) threeStarOk = false;

                if (threeStarOk) stars = 3;
            }

            double clearBonus = CurrentStage.clearBonusCoins;
            MetaCoins += clearBonus;
            SaveSystem.RecordStageClear(CurrentStageIndex, stars, ElapsedTime, StageEarnedCoins, StageCount);

            EndStage(
                isWin: true,
                title: "STAGE CLEAR!",
                reason: $"Reached {NumberFormatter.Format(CurrentStage.targetCoins)} stage coins in {ElapsedTime:F0}s! (+{NumberFormatter.Format(clearBonus)} Bonus)",
                stars: stars,
                clearBonus: clearBonus);
            return true;
        }

        private void HandleWheelDestroyed(WheelSlot brokenSlot)
        {
            if (CurrentState != GameState.Playing) return;

            EndStage(
                isWin: false,
                title: "FLOOD FAILURE!",
                reason: $"{brokenSlot.SlotLabel} was destroyed by excess water flow! Balance your gates next time.");
        }

        private void EndStage(bool isWin, string title, string reason, int stars = 0, double clearBonus = 0.0)
        {
            CurrentState = isWin ? GameState.Won : GameState.Failed;
            IsNightShiftActive = false;
            LastRunAdRewardAmount = Math.Max(25.0, Math.Round(StageEarnedCoins + clearBonus));

            SaveOfflineSnapshot();
            SaveSystem.Save();

            if (isWin) FeedbackManager.Instance?.PlayWinFeedback();
            else FeedbackManager.Instance?.PlayFailFeedback();

            OnStageEnded?.Invoke(new StageResultSummary
            {
                IsWin = isWin,
                Title = title,
                Reason = reason,
                StarsEarned = stars,
                StageCoinsEarned = StageEarnedCoins,
                ClearBonusCoins = clearBonus,
                TargetCoins = CurrentStage != null ? CurrentStage.targetCoins : 0.0,
                ElapsedTime = ElapsedTime,
                AdDoubleRewardAmount = LastRunAdRewardAmount
            });
            OnMetaDataChanged?.Invoke();
        }

        private void SaveOfflineSnapshot()
        {
            if (offlineManager == null || riverGraph == null) return;
            float split = riverGraph.PrimaryGate != null ? riverGraph.PrimaryGate.LeftSplitRatio : 0.5f;
            offlineManager.SaveSessionSnapshot(TotalIncomePerSec, split);
        }
    }
}
