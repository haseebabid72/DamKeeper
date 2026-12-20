using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DamKeeper.Core;
using DamKeeper.Data;
using DamKeeper.Systems;

namespace DamKeeper.UI
{
    public enum UIScreenId
    {
        Splash,
        MainMenu,
        LevelSelect,
        Gameplay,
        Pause,
        Result,
        Shop,
        Settings,
        MockAd,
        DailyChallenge,
        Credits
    }

    [Serializable]
    public class WheelSlotCardUI
    {
        public GameObject root;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI statusText;
        public Image statusBadge;
        public Image damageFill;
        public GameObject damageBarRoot;
        public Button actionButton;
        public TextMeshProUGUI actionButtonText;
        public Image actionButtonImage;
        public Button repairButton;
        public TextMeshProUGUI repairButtonText;
    }

    [Serializable]
    public class LevelSelectCardUI
    {
        public GameObject root;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI infoText;
        public TextMeshProUGUI starsText;
        public Image[] starIcons;
        public Button playButton;
        public TextMeshProUGUI playButtonText;
        public Image playButtonImage;
    }

    [Serializable]
    public class ShopUpgradeCardUI
    {
        public GameObject root;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descText;
        public TextMeshProUGUI effectText;
        public Button buyButton;
        public TextMeshProUGUI buyButtonText;
        public Image buyButtonImage;
    }

    /// <summary>
    /// Controls Dam Keeper's complete Assignment 4 UI flow using TextMeshProUGUI:
    /// Splash, Main Menu, Level Select (5 stages), Gameplay HUD (Reservoir + 30s Forecast + Gates + Wheel Cards),
    /// Pause, Win/Lose Result, 3s Mock Rewarded Ad, Shop (4 SO upgrades), Settings (AudioMixer), and Offline Earnings.
    /// </summary>
    public class GameHUDController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameManager gameManager;

        [Header("Screen Roots")]
        [SerializeField] private GameObject splashPanel;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject resultModalRoot;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject mockAdPanel;
        [SerializeField] private GameObject offlineModalRoot;
        [SerializeField] private GameObject dailyChallengePanel;
        [SerializeField] private GameObject creditsPanel;

        [Header("Main Menu UI")]
        [SerializeField] private TextMeshProUGUI menuCoinsText;
        [SerializeField] private TextMeshProUGUI menuEvolutionText;
        [SerializeField] private Button menuPlayButton;
        [SerializeField] private Button menuDailyButton;
        [SerializeField] private Button menuShopButton;
        [SerializeField] private Button menuSettingsButton;
        [SerializeField] private Button menuCreditsButton;
        [SerializeField] private Button menuExitButton;

        [Header("Level Select UI")]
        [SerializeField] private LevelSelectCardUI[] levelCards = new LevelSelectCardUI[10];
        [SerializeField] private Button levelSelectBackButton;

        [Header("Gameplay Top HUD")]
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI incomeRateText;
        [SerializeField] private TextMeshProUGUI goalText;
        [SerializeField] private Image goalProgressFill;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI stageTitleText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button simulateOfflineButton;

        [Header("Weather & Forecast Banner")]
        [SerializeField] private GameObject weatherBannerRoot;
        [SerializeField] private Image weatherBannerImage;
        [SerializeField] private TextMeshProUGUI weatherBannerText;

        [Header("Reservoir HUD (Stages 3-5)")]
        [SerializeField] private GameObject reservoirHudRoot;
        [SerializeField] private Image reservoirFillImage;
        [SerializeField] private TextMeshProUGUI reservoirLabelText;
        [SerializeField] private Button reservoirStoreBtn;
        [SerializeField] private Button reservoirHoldBtn;
        [SerializeField] private Button reservoirReleaseBtn;

        [Header("Gate Sliders & Bottom Deck")]
        [SerializeField] private RectTransform bottomDeckRect;
        [SerializeField] private Slider primaryGateSlider;
        [SerializeField] private TextMeshProUGUI primaryGateLabel;
        [SerializeField] private GameObject secondaryGateGroup;
        [SerializeField] private Slider secondaryGateSlider;
        [SerializeField] private TextMeshProUGUI secondaryGateLabel;
        [SerializeField] private GameObject tertiaryGateGroup;
        [SerializeField] private Slider tertiaryGateSlider;
        [SerializeField] private TextMeshProUGUI tertiaryGateLabel;

        [Header("Wheel Cards")]
        [SerializeField] private WheelSlotCardUI[] wheelCards = new WheelSlotCardUI[4];

        [Header("Pause UI")]
        [SerializeField] private Button pauseResumeBtn;
        [SerializeField] private Button pauseSettingsBtn;
        [SerializeField] private Button pauseRestartBtn;
        [SerializeField] private Button pauseMenuBtn;

        [Header("Win / Lose Result UI")]
        [SerializeField] private TextMeshProUGUI resultTitleText;
        [SerializeField] private TextMeshProUGUI resultStarsText;
        [SerializeField] private Image[] resultStarIcons = new Image[3];
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private TextMeshProUGUI resultReasonText;
        [SerializeField] private TextMeshProUGUI resultStatsText;
        [SerializeField] private Button watchAdButton;
        [SerializeField] private TextMeshProUGUI watchAdButtonText;
        [SerializeField] private Button modalRestartButton;
        [SerializeField] private Button modalNextStageButton;
        [SerializeField] private TextMeshProUGUI modalNextStageButtonText;
        [SerializeField] private Button modalShopButton;
        [SerializeField] private Button modalMenuButton;

        [Header("Shop UI")]
        [SerializeField] private TextMeshProUGUI shopCoinsText;
        [SerializeField] private TextMeshProUGUI shopEvolutionText;
        [SerializeField] private ShopUpgradeCardUI[] shopCards = new ShopUpgradeCardUI[4];
        [SerializeField] private Button shopBackButton;

        [Header("Settings UI")]
        [SerializeField] private Slider masterVolSlider;
        [SerializeField] private Slider musicVolSlider;
        [SerializeField] private Slider sfxVolSlider;
        [SerializeField] private Button resetSaveButton;
        [SerializeField] private TextMeshProUGUI resetSaveButtonText;
        [SerializeField] private Button settingsBackButton;

        [Header("Mock Rewarded Ad UI")]
        [SerializeField] private TextMeshProUGUI adCountdownText;
        [SerializeField] private TextMeshProUGUI adRewardInfoText;
        [SerializeField] private Button adCloseButton;

        [Header("Offline Earnings Modal")]
        [SerializeField] private TextMeshProUGUI offlineDetailsText;
        [SerializeField] private TextMeshProUGUI offlineAmountText;
        [SerializeField] private Button offlineCollectButton;

        [Header("Daily Challenge & Credits UI")]
        [SerializeField] private TextMeshProUGUI dailyTitleText;
        [SerializeField] private TextMeshProUGUI dailySummaryText;
        [SerializeField] private TextMeshProUGUI dailyStatusText;
        [SerializeField] private Button dailyRefreshButton;
        [SerializeField] private Button dailyClaimButton;
        [SerializeField] private TextMeshProUGUI dailyClaimButtonText;
        [SerializeField] private Button dailyToggleModifierButton;
        [SerializeField] private TextMeshProUGUI dailyToggleModifierText;
        [SerializeField] private Button dailyBackButton;
        [SerializeField] private Button creditsBackButton;

        [Header("Palette")]
        [SerializeField] private Color affordableColor = new Color(0.24f, 0.70f, 0.34f, 1f);
        [SerializeField] private Color unaffordableColor = new Color(0.45f, 0.49f, 0.54f, 1f);
        [SerializeField] private Color optimalColor = new Color(0.20f, 0.68f, 0.36f, 1f);
        [SerializeField] private Color stalledColor = new Color(0.85f, 0.65f, 0.14f, 1f);
        [SerializeField] private Color overflowColor = new Color(0.88f, 0.22f, 0.18f, 1f);
        [SerializeField] private Color emptyColor = new Color(0.18f, 0.45f, 0.58f, 1f);

        private double _pendingOfflineCoins;
        private bool _suppressSliderCallbacks;
        private float _splashTimer = 1.1f;
        private bool _splashDone;
        private UIScreenId _shopReturnTarget = UIScreenId.MainMenu;
        private UIScreenId _settingsReturnTarget = UIScreenId.MainMenu;
        private float _mockAdRemaining;
        private bool _mockAdRunning;
        private bool _resetConfirmPending;

        public void ConfigureAll(
            GameManager gm,
            GameObject splash, GameObject mainMenu, GameObject levelSel, GameObject hudRoot,
            GameObject pause, GameObject resModal, GameObject shop, GameObject settings, GameObject mockAd, GameObject offModal,
            TextMeshProUGUI menuCoins, TextMeshProUGUI menuEvo, Button mPlay, Button mShop, Button mSettings,
            LevelSelectCardUI[] lvlCards, Button lvlBack,
            TextMeshProUGUI coins, TextMeshProUGUI rate, TextMeshProUGUI goal, Image goalFill, TextMeshProUGUI timer, TextMeshProUGUI stageTitle,
            Button pauseBtn, Button offlineBtn,
            GameObject weatherRoot, Image weatherImg, TextMeshProUGUI weatherTxt,
            GameObject resHud, Image resFill, TextMeshProUGUI resLabel, Button resStore, Button resHold, Button resRelease,
            RectTransform bDeckRect,
            Slider g1Slider, TextMeshProUGUI g1Txt,
            GameObject g2Grp, Slider g2Slider, TextMeshProUGUI g2Txt,
            GameObject g3Grp, Slider g3Slider, TextMeshProUGUI g3Txt,
            WheelSlotCardUI[] wCards,
            Button pResume, Button pSettings, Button pRestart, Button pMenu,
            TextMeshProUGUI rTitle, TextMeshProUGUI rStars, TextMeshProUGUI rReason, TextMeshProUGUI rStats,
            Button wAdBtn, TextMeshProUGUI wAdTxt, Button rRestart, Button rNext, TextMeshProUGUI rNextTxt, Button rShop, Button rMenu,
            TextMeshProUGUI sCoins, TextMeshProUGUI sEvo, ShopUpgradeCardUI[] sCards, Button sBack,
            Slider mVol, Slider musVol, Slider sfxVol, Button resetBtn, TextMeshProUGUI resetTxt, Button setBack,
            TextMeshProUGUI adCountTxt, TextMeshProUGUI adInfoTxt, Button adCloseBtn,
            TextMeshProUGUI offDetails, TextMeshProUGUI offAmount, Button offCollect,
            GameObject dailyPanel = null, GameObject credPanel = null,
            Button mDaily = null, Button mCredits = null,
            TextMeshProUGUI dTitle = null, TextMeshProUGUI dSummary = null, TextMeshProUGUI dStatus = null,
            Button dRefresh = null, Button dClaim = null, TextMeshProUGUI dClaimTxt = null,
            Button dModBtn = null, TextMeshProUGUI dModTxt = null, Button dBack = null, Button cBack = null,
            Image[] rStarIcons = null, Sprite starFilled = null, Sprite starEmpty = null, Button mExit = null)
        {
            gameManager = gm;
            splashPanel = splash;
            mainMenuPanel = mainMenu;
            levelSelectPanel = levelSel;
            gameplayHudRoot = hudRoot;
            pausePanel = pause;
            resultModalRoot = resModal;
            shopPanel = shop;
            settingsPanel = settings;
            mockAdPanel = mockAd;
            offlineModalRoot = offModal;

            menuCoinsText = menuCoins;
            menuEvolutionText = menuEvo;
            menuPlayButton = mPlay;
            menuShopButton = mShop;
            menuSettingsButton = mSettings;

            levelCards = lvlCards;
            levelSelectBackButton = lvlBack;

            coinsText = coins;
            incomeRateText = rate;
            goalText = goal;
            goalProgressFill = goalFill;
            timerText = timer;
            stageTitleText = stageTitle;
            pauseButton = pauseBtn;
            simulateOfflineButton = offlineBtn;

            weatherBannerRoot = weatherRoot;
            weatherBannerImage = weatherImg;
            weatherBannerText = weatherTxt;

            reservoirHudRoot = resHud;
            reservoirFillImage = resFill;
            reservoirLabelText = resLabel;
            reservoirStoreBtn = resStore;
            reservoirHoldBtn = resHold;
            reservoirReleaseBtn = resRelease;

            bottomDeckRect = bDeckRect;
            primaryGateSlider = g1Slider;
            primaryGateLabel = g1Txt;
            secondaryGateGroup = g2Grp;
            secondaryGateSlider = g2Slider;
            secondaryGateLabel = g2Txt;
            tertiaryGateGroup = g3Grp;
            tertiaryGateSlider = g3Slider;
            tertiaryGateLabel = g3Txt;

            wheelCards = wCards;

            pauseResumeBtn = pResume;
            pauseSettingsBtn = pSettings;
            pauseRestartBtn = pRestart;
            pauseMenuBtn = pMenu;

            resultTitleText = rTitle;
            resultStarsText = rStars;
            resultReasonText = rReason;
            resultStatsText = rStats;
            watchAdButton = wAdBtn;
            watchAdButtonText = wAdTxt;
            modalRestartButton = rRestart;
            modalNextStageButton = rNext;
            modalNextStageButtonText = rNextTxt;
            modalShopButton = rShop;
            modalMenuButton = rMenu;

            shopCoinsText = sCoins;
            shopEvolutionText = sEvo;
            shopCards = sCards;
            shopBackButton = sBack;

            masterVolSlider = mVol;
            musicVolSlider = musVol;
            sfxVolSlider = sfxVol;
            resetSaveButton = resetBtn;
            resetSaveButtonText = resetTxt;
            settingsBackButton = setBack;

            adCountdownText = adCountTxt;
            adRewardInfoText = adInfoTxt;
            adCloseButton = adCloseBtn;

            offlineDetailsText = offDetails;
            offlineAmountText = offAmount;
            offlineCollectButton = offCollect;

            dailyChallengePanel = dailyPanel;
            creditsPanel = credPanel;
            menuDailyButton = mDaily;
            menuCreditsButton = mCredits;
            dailyTitleText = dTitle;
            dailySummaryText = dSummary;
            dailyStatusText = dStatus;
            dailyRefreshButton = dRefresh;
            dailyClaimButton = dClaim;
            dailyClaimButtonText = dClaimTxt;
            dailyToggleModifierButton = dModBtn;
            dailyToggleModifierText = dModTxt;
            dailyBackButton = dBack;
            creditsBackButton = cBack;
            resultStarIcons = rStarIcons;
            starFilledSprite = starFilled;
            starEmptySprite = starEmpty;
            menuExitButton = mExit;
        }

        private void Awake()
        {
            BindListeners();
        }

        private void Start()
        {
            if (gameManager != null && gameManager.CurrentState == GameState.Menu)
            {
                ShowScreen(UIScreenId.Splash);
                _splashDone = false;
                _splashTimer = 1.0f;
            }
            else
            {
                _splashDone = true;
                ShowScreen(UIScreenId.Gameplay);
            }
        }

        private void OnDestroy()
        {
            if (gameManager != null)
            {
                gameManager.OnStageLoaded -= HandleStageLoaded;
                gameManager.OnStageEnded -= HandleStageEnded;
                gameManager.OnMetaDataChanged -= RefreshMetaScreens;
                if (gameManager.OfflineManager != null)
                {
                    gameManager.OfflineManager.OnOfflineRewardAvailable -= HandleOfflineReward;
                }
                if (gameManager.DailyChallenge != null)
                {
                    gameManager.DailyChallenge.OnChallengeUpdated -= HandleDailyChallengeUpdated;
                }
            }
        }

        private void BindListeners()
        {
            if (gameManager != null)
            {
                gameManager.OnStageLoaded += HandleStageLoaded;
                gameManager.OnStageEnded += HandleStageEnded;
                gameManager.OnMetaDataChanged += RefreshMetaScreens;
                if (gameManager.OfflineManager != null)
                {
                    gameManager.OfflineManager.OnOfflineRewardAvailable += HandleOfflineReward;
                }
                if (gameManager.DailyChallenge != null)
                {
                    gameManager.DailyChallenge.OnChallengeUpdated += HandleDailyChallengeUpdated;
                }
            }

            // Main Menu
            menuPlayButton?.onClick.AddListener(() => { ClickSfx(); ShowScreen(UIScreenId.LevelSelect); });
            menuDailyButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                ShowScreen(UIScreenId.DailyChallenge);
                gameManager?.DailyChallenge?.FetchDailyChallenge();
            });
            menuShopButton?.onClick.AddListener(() => { ClickSfx(); OpenShop(UIScreenId.MainMenu); });
            menuSettingsButton?.onClick.AddListener(() => { ClickSfx(); OpenSettings(UIScreenId.MainMenu); });
            menuCreditsButton?.onClick.AddListener(() => { ClickSfx(); ShowScreen(UIScreenId.Credits); });
            menuExitButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                SaveSystem.Save();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            // Daily Challenge & Credits
            dailyRefreshButton?.onClick.AddListener(() => { ClickSfx(); gameManager?.DailyChallenge?.FetchDailyChallenge(); });
            dailyClaimButton?.onClick.AddListener(() => { ClickSfx(); gameManager?.DailyChallenge?.ClaimDailyBonus(gameManager); });
            dailyToggleModifierButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                if (gameManager != null) gameManager.SetDailyChallengeModifier(!gameManager.IsDailyChallengeModifierActive);
            });
            dailyBackButton?.onClick.AddListener(() => { ClickSfx(); ShowScreen(UIScreenId.MainMenu); });
            creditsBackButton?.onClick.AddListener(() => { ClickSfx(); ShowScreen(UIScreenId.MainMenu); });

            // Level Select
            levelSelectBackButton?.onClick.AddListener(() => { ClickSfx(); ShowScreen(UIScreenId.MainMenu); });
            for (int i = 0; i < levelCards.Length; i++)
            {
                int stageIdx = i;
                levelCards[i]?.playButton?.onClick.AddListener(() =>
                {
                    ClickSfx();
                    gameManager?.LoadStage(stageIdx);
                });
            }

            // Gameplay Top & Reservoir
            pauseButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                gameManager?.PauseGame();
                ShowScreen(UIScreenId.Pause);
            });
            simulateOfflineButton?.onClick.AddListener(() => { ClickSfx(); gameManager?.TriggerOfflineSimulationDemo(2.0); });

            reservoirStoreBtn?.onClick.AddListener(() => gameManager?.Reservoir?.SetMode(ReservoirMode.Store));
            reservoirHoldBtn?.onClick.AddListener(() => gameManager?.Reservoir?.SetMode(ReservoirMode.Hold));
            reservoirReleaseBtn?.onClick.AddListener(() => gameManager?.Reservoir?.SetMode(ReservoirMode.Release));

            // Gate Sliders
            primaryGateSlider?.onValueChanged.AddListener(val =>
            {
                if (_suppressSliderCallbacks || gameManager?.RiverGraph?.PrimaryGate == null) return;
                if (gameManager.IsNightShiftActive) return;
                gameManager.RiverGraph.PrimaryGate.SetSplit(val);
                FeedbackManager.Instance?.PlayGateSlideFeedback();
            });
            secondaryGateSlider?.onValueChanged.AddListener(val =>
            {
                if (_suppressSliderCallbacks || gameManager?.RiverGraph?.SecondaryGate == null) return;
                if (gameManager.IsNightShiftActive) return;
                gameManager.RiverGraph.SecondaryGate.SetSplit(val);
                FeedbackManager.Instance?.PlayGateSlideFeedback();
            });
            tertiaryGateSlider?.onValueChanged.AddListener(val =>
            {
                if (_suppressSliderCallbacks || gameManager?.RiverGraph?.TertiaryGate == null) return;
                if (gameManager.IsNightShiftActive) return;
                gameManager.RiverGraph.TertiaryGate.SetSplit(val);
                FeedbackManager.Instance?.PlayGateSlideFeedback();
            });

            // Wheel Cards
            for (int i = 0; i < wheelCards.Length; i++)
            {
                int slotIndex = i;
                var card = wheelCards[i];
                if (card == null) continue;
                card.actionButton?.onClick.AddListener(() => OnWheelPrimaryAction(slotIndex));
                card.repairButton?.onClick.AddListener(() => OnWheelRepairAction(slotIndex));
            }

            // Pause
            pauseResumeBtn?.onClick.AddListener(() =>
            {
                ClickSfx();
                gameManager?.ResumeGame();
                ShowScreen(UIScreenId.Gameplay);
            });
            pauseSettingsBtn?.onClick.AddListener(() => { ClickSfx(); OpenSettings(UIScreenId.Pause); });
            pauseRestartBtn?.onClick.AddListener(() => { ClickSfx(); gameManager?.RestartStage(); });
            pauseMenuBtn?.onClick.AddListener(() =>
            {
                ClickSfx();
                gameManager?.EnterMenuMode();
                ShowScreen(UIScreenId.MainMenu);
            });

            // Win / Lose Result
            watchAdButton?.onClick.AddListener(() => { ClickSfx(); StartMockAd(); });
            modalRestartButton?.onClick.AddListener(() => { ClickSfx(); gameManager?.RestartStage(); });
            modalNextStageButton?.onClick.AddListener(() => { ClickSfx(); gameManager?.NextStage(); });
            modalShopButton?.onClick.AddListener(() => { ClickSfx(); OpenShop(UIScreenId.Result); });
            modalMenuButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                gameManager?.EnterMenuMode();
                ShowScreen(UIScreenId.MainMenu);
            });

            // Shop
            for (int i = 0; i < shopCards.Length; i++)
            {
                MetaUpgradeType type = (MetaUpgradeType)i;
                shopCards[i]?.buyButton?.onClick.AddListener(() =>
                {
                    gameManager?.TryBuyMetaUpgrade(type);
                    RefreshShopUI();
                });
            }
            shopBackButton?.onClick.AddListener(() => { ClickSfx(); ShowScreen(_shopReturnTarget); });

            // Settings
            masterVolSlider?.onValueChanged.AddListener(v => AudioManager.Instance?.SetMasterVolume(v));
            musicVolSlider?.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
            sfxVolSlider?.onValueChanged.AddListener(v => AudioManager.Instance?.SetSFXVolume(v));
            resetSaveButton?.onClick.AddListener(OnResetSaveClicked);
            settingsBackButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                _resetConfirmPending = false;
                ShowScreen(_settingsReturnTarget);
            });

            // Mock Ad
            adCloseButton?.onClick.AddListener(() =>
            {
                ClickSfx();
                _mockAdRunning = false;
                ShowScreen(UIScreenId.Result);
            });

            // Offline
            offlineCollectButton?.onClick.AddListener(CollectOfflineReward);
        }

        private static void ClickSfx() => AudioManager.Instance?.PlayButtonClick();

        public void ShowScreen(UIScreenId screen)
        {
            if (splashPanel != null) splashPanel.SetActive(screen == UIScreenId.Splash);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(screen == UIScreenId.MainMenu);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(screen == UIScreenId.LevelSelect);
            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(screen == UIScreenId.Gameplay || screen == UIScreenId.Pause || screen == UIScreenId.Result);
            if (pausePanel != null) pausePanel.SetActive(screen == UIScreenId.Pause);
            if (resultModalRoot != null) resultModalRoot.SetActive(screen == UIScreenId.Result);
            if (shopPanel != null) shopPanel.SetActive(screen == UIScreenId.Shop);
            if (settingsPanel != null) settingsPanel.SetActive(screen == UIScreenId.Settings);
            if (mockAdPanel != null) mockAdPanel.SetActive(screen == UIScreenId.MockAd);
            if (dailyChallengePanel != null) dailyChallengePanel.SetActive(screen == UIScreenId.DailyChallenge);
            if (creditsPanel != null) creditsPanel.SetActive(screen == UIScreenId.Credits);

            RefreshMetaScreens();
        }

        private void HandleDailyChallengeUpdated(DailyChallengeInfo info)
        {
            RefreshDailyChallengeUI();
        }

        private void RefreshDailyChallengeUI()
        {
            var daily = gameManager?.DailyChallenge;
            if (daily == null || daily.CurrentChallenge == null) return;
            var info = daily.CurrentChallenge;

            if (dailyTitleText != null) dailyTitleText.text = $"{info.title}  ({info.dateKey})";
            if (dailySummaryText != null) dailySummaryText.text = info.weatherSummary;
            if (dailyStatusText != null) dailyStatusText.text = info.statusMessage;

            bool claimed = daily.IsClaimedToday();
            if (dailyClaimButton != null) dailyClaimButton.interactable = !claimed;
            if (dailyClaimButtonText != null)
            {
                dailyClaimButtonText.text = claimed ? "CLAIMED TODAY" : $"CLAIM +{NumberFormatter.Format(info.rewardCoins)} COINS";
            }

            bool modActive = gameManager != null && gameManager.IsDailyChallengeModifierActive;
            if (dailyToggleModifierText != null)
            {
                dailyToggleModifierText.text = modActive
                    ? $"DAILY FLOW BONUS: ON (x{info.flowBonusMultiplier:F2})"
                    : $"ENABLE DAILY FLOW BONUS (x{info.flowBonusMultiplier:F2})";
            }
        }

        private void OpenShop(UIScreenId returnTarget)
        {
            _shopReturnTarget = returnTarget;
            ShowScreen(UIScreenId.Shop);
        }

        private void OpenSettings(UIScreenId returnTarget)
        {
            _settingsReturnTarget = returnTarget;
            _resetConfirmPending = false;
            if (resetSaveButtonText != null) resetSaveButtonText.text = "RESET SAVE DATA";

            var save = SaveSystem.Data;
            if (masterVolSlider != null) masterVolSlider.SetValueWithoutNotify(save.masterVolume);
            if (musicVolSlider != null) musicVolSlider.SetValueWithoutNotify(save.musicVolume);
            if (sfxVolSlider != null) sfxVolSlider.SetValueWithoutNotify(save.sfxVolume);

            ShowScreen(UIScreenId.Settings);
        }

        private void OnResetSaveClicked()
        {
            ClickSfx();
            if (!_resetConfirmPending)
            {
                _resetConfirmPending = true;
                if (resetSaveButtonText != null) resetSaveButtonText.text = "TAP AGAIN TO CONFIRM RESET";
                return;
            }

            _resetConfirmPending = false;
            SaveSystem.ResetAll();
            AudioManager.Instance?.ApplySavedVolumes();
            if (resetSaveButtonText != null) resetSaveButtonText.text = "SAVE RESET!";
            RefreshMetaScreens();
        }

        private void StartMockAd()
        {
            if (gameManager == null || gameManager.AdRewardClaimedThisRun) return;
            _mockAdRemaining = 3.0f;
            _mockAdRunning = true;
            if (adRewardInfoText != null)
            {
                adRewardInfoText.text = $"Watching Sponsor Ad for +{NumberFormatter.Format(gameManager.LastRunAdRewardAmount)} Coins";
            }
            ShowScreen(UIScreenId.MockAd);
        }

        private void HandleStageLoaded()
        {
            _splashDone = true;
            ShowScreen(UIScreenId.Gameplay);

            StageConfigSO stage = gameManager.CurrentStage;
            if (stage != null)
            {
                if (stageTitleText != null)
                {
                    stageTitleText.text = $"STAGE {stage.stageNumber}: {stage.stageName.ToUpper()}";
                }
                if (secondaryGateGroup != null) secondaryGateGroup.SetActive(stage.activeGateCount >= 2);
                if (tertiaryGateGroup != null) tertiaryGateGroup.SetActive(stage.activeGateCount >= 3);
                if (reservoirHudRoot != null) reservoirHudRoot.SetActive(stage.hasReservoir);

                // Rebuild BottomControlDeck layout cleanly via VerticalLayoutGroup + ContentSizeFitter
                if (bottomDeckRect != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(bottomDeckRect);
                }
            }

            _suppressSliderCallbacks = true;
            if (primaryGateSlider != null && gameManager.RiverGraph?.PrimaryGate != null)
                primaryGateSlider.value = gameManager.RiverGraph.PrimaryGate.LeftSplitRatio;
            if (secondaryGateSlider != null && gameManager.RiverGraph?.SecondaryGate != null)
                secondaryGateSlider.value = gameManager.RiverGraph.SecondaryGate.LeftSplitRatio;
            if (tertiaryGateSlider != null && gameManager.RiverGraph?.TertiaryGate != null)
                tertiaryGateSlider.value = gameManager.RiverGraph.TertiaryGate.LeftSplitRatio;
            _suppressSliderCallbacks = false;

            RefreshAllGameplayUI();
        }

        private void HandleStageEnded(StageResultSummary summary)
        {
            ShowScreen(UIScreenId.Result);

            if (resultTitleText != null)
            {
                resultTitleText.text = summary.Title;
                resultTitleText.color = summary.IsWin ? optimalColor : overflowColor;
            }

            int earnedStars = summary.IsWin ? Mathf.Clamp(summary.StarsEarned, 0, 3) : 0;
            ApplyStarIcons(resultStarIcons, earnedStars);
            if (resultStarsText != null)
            {
                bool hasIcons = resultStarIcons != null && resultStarIcons.Length > 0 && starFilledSprite != null;
                resultStarsText.gameObject.SetActive(!hasIcons);
                if (!hasIcons) resultStarsText.text = $"{earnedStars} / 3 STARS";
            }

            if (resultReasonText != null) resultReasonText.text = summary.Reason;

            if (resultStatsText != null)
            {
                resultStatsText.text =
                    $"Stage: {NumberFormatter.Format(summary.StageCoinsEarned)} / {NumberFormatter.Format(summary.TargetCoins)}  •  Wallet: {NumberFormatter.Format(gameManager.MetaCoins)}  •  {summary.ElapsedTime:F0}s";
            }

            if (watchAdButton != null)
            {
                bool canWatch = !gameManager.AdRewardClaimedThisRun && summary.AdDoubleRewardAmount > 0.0;
                watchAdButton.interactable = canWatch;
                if (watchAdButtonText != null)
                {
                    watchAdButtonText.text = canWatch
                        ? $"WATCH AD (+{NumberFormatter.Format(summary.AdDoubleRewardAmount)} COINS)"
                        : "2× AD REWARD CLAIMED";
                }
            }

            if (modalNextStageButton != null && gameManager != null)
            {
                bool nextUnlocked = (gameManager.CurrentStageIndex + 1) <= SaveSystem.Data.unlockedStageIndex;
                modalNextStageButton.interactable = nextUnlocked || !summary.IsWin;
                if (modalNextStageButtonText != null)
                {
                    int nextNum = ((gameManager.CurrentStageIndex + 1) % Mathf.Max(1, gameManager.StageCount)) + 1;
                    modalNextStageButtonText.text = $"STAGE {nextNum}";
                }
            }
        }

        private void HandleOfflineReward(OfflineRewardSummary summary)
        {
            if (offlineModalRoot == null) return;
            _pendingOfflineCoins = summary.CoinsEarned;
            offlineModalRoot.SetActive(true);

            TimeSpan span = TimeSpan.FromSeconds(summary.SecondsAway);
            string timeLabel = span.TotalHours >= 1
                ? $"{(int)span.TotalHours}h {span.Minutes}m"
                : (span.TotalMinutes >= 1 ? $"{span.Minutes}m {span.Seconds}s" : $"{span.Seconds}s");

            int leftPct = Mathf.RoundToInt(summary.SavedGateSplit * 100f);
            if (offlineDetailsText != null)
            {
                offlineDetailsText.text =
                    $"Away for {timeLabel}\nSaved Gate Setup ({leftPct}%/{100 - leftPct}%): {NumberFormatter.FormatRate(summary.SavedIncomePerSec)}";
            }

            if (offlineAmountText != null)
            {
                offlineAmountText.text = $"+{NumberFormatter.Format(summary.CoinsEarned)} COINS";
            }
        }

        private void CollectOfflineReward()
        {
            if (_pendingOfflineCoins > 0.0 && gameManager != null)
            {
                gameManager.AddMetaCoinsOnly(_pendingOfflineCoins);
                FeedbackManager.Instance?.PlayCoinFeedback(Vector3.zero, $"+{NumberFormatter.Format(_pendingOfflineCoins)}");
                _pendingOfflineCoins = 0.0;
            }
            if (offlineModalRoot != null) offlineModalRoot.SetActive(false);
        }

        private void OnWheelPrimaryAction(int slotIndex)
        {
            var slots = gameManager?.RiverGraph?.GetActiveSlots();
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count) return;

            WheelSlot slot = slots[slotIndex];
            if (!slot.IsBuilt) slot.TryBuy(gameManager);
            else if (slot.IsBroken) slot.TryRepair(gameManager);
            else slot.TryUpgrade(gameManager);
        }

        private void OnWheelRepairAction(int slotIndex)
        {
            var slots = gameManager?.RiverGraph?.GetActiveSlots();
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count) return;
            slots[slotIndex].TryRepair(gameManager);
        }

        private void Update()
        {
            if (!_splashDone)
            {
                _splashTimer -= Time.unscaledDeltaTime;
                if (_splashTimer <= 0f)
                {
                    _splashDone = true;
                    ShowScreen(UIScreenId.MainMenu);
                }
            }

            if (_mockAdRunning)
            {
                _mockAdRemaining -= Time.unscaledDeltaTime;
                if (adCountdownText != null)
                {
                    adCountdownText.text = $"Reward in {Mathf.CeilToInt(Mathf.Max(0f, _mockAdRemaining))}s...";
                }

                if (_mockAdRemaining <= 0f)
                {
                    _mockAdRunning = false;
                    double bonus = gameManager != null ? gameManager.ClaimMockAdDoubleReward() : 0.0;
                    if (watchAdButton != null) watchAdButton.interactable = false;
                    if (watchAdButtonText != null) watchAdButtonText.text = $"+{NumberFormatter.Format(bonus)} CLAIMED!";
                    ShowScreen(UIScreenId.Result);
                }
            }

            if (gameManager != null && gameManager.CurrentState == GameState.Playing)
            {
                RefreshAllGameplayUI();
            }
        }

        private void RefreshMetaScreens()
        {
            if (gameManager == null) return;

            string evoLabel = gameManager.GetWheelEvolutionTier() switch
            {
                0 => "Evolution Tier 1/3: Wooden Wheel",
                1 => "Evolution Tier 2/3: Dam Turbine",
                _ => "Evolution Tier 3/3: Hydro Power Station"
            };

            if (menuCoinsText != null) menuCoinsText.text = $"Coins: {NumberFormatter.Format(gameManager.MetaCoins)}";
            if (menuEvolutionText != null) menuEvolutionText.text = evoLabel;

            RefreshLevelSelectUI();
            RefreshShopUI(evoLabel);
            RefreshDailyChallengeUI();
        }

        private void RefreshLevelSelectUI()
        {
            if (gameManager == null || gameManager.Stages == null) return;
            var save = SaveSystem.Data;

            for (int i = 0; i < levelCards.Length; i++)
            {
                var card = levelCards[i];
                if (card == null || card.root == null) continue;

                bool hasStage = i < gameManager.Stages.Length && gameManager.Stages[i] != null;
                card.root.SetActive(hasStage);
                if (!hasStage) continue;

                StageConfigSO st = gameManager.Stages[i];
                bool unlocked = i <= save.unlockedStageIndex;
                int stars = save.stageBestStars[i];

                if (card.titleText != null) card.titleText.text = $"STAGE {st.stageNumber}: {st.stageName.ToUpper()}";
                if (card.infoText != null)
                {
                    string best = save.stageBestTime[i] > 0f ? $"Best: {save.stageBestTime[i]:F0}s" : "Not cleared";
                    card.infoText.text = $"Goal: {NumberFormatter.Format(st.targetCoins)}  •  {best}\n{st.stageSubtitle}";
                }
                ApplyStarIcons(card.starIcons, stars);
                if (card.starsText != null)
                {
                    bool hasIcons = card.starIcons != null && card.starIcons.Length > 0 && starFilledSprite != null;
                    card.starsText.gameObject.SetActive(!hasIcons);
                    if (!hasIcons) card.starsText.text = $"{stars}/3";
                }
                if (card.playButton != null) card.playButton.interactable = unlocked;
                if (card.playButtonText != null) card.playButtonText.text = unlocked ? "PLAY" : "LOCKED";
                if (card.playButtonImage != null) card.playButtonImage.color = unlocked ? affordableColor : unaffordableColor;
            }
        }

        private void ApplyStarIcons(Image[] icons, int earnedCount)
        {
            if (icons == null || starFilledSprite == null || starEmptySprite == null) return;
            for (int k = 0; k < icons.Length; k++)
            {
                if (icons[k] == null) continue;
                icons[k].sprite = k < earnedCount ? starFilledSprite : starEmptySprite;
                icons[k].color = Color.white;
            }
        }

        private void RefreshShopUI(string evoLabel = null)
        {
            if (gameManager == null) return;
            if (shopCoinsText != null) shopCoinsText.text = $"Coins: {NumberFormatter.Format(gameManager.MetaCoins)}";
            if (shopEvolutionText != null && !string.IsNullOrEmpty(evoLabel)) shopEvolutionText.text = evoLabel;

            for (int i = 0; i < shopCards.Length; i++)
            {
                var card = shopCards[i];
                if (card == null || card.root == null) continue;

                UpgradeDataSO data = gameManager.GetUpgradeConfig((MetaUpgradeType)i);
                if (data == null)
                {
                    card.root.SetActive(false);
                    continue;
                }

                card.root.SetActive(true);
                int lvl = SaveSystem.GetUpgradeLevel(data.upgradeType);
                bool maxed = lvl >= data.maxLevel;
                double cost = data.CostAt(lvl);
                bool canAfford = !maxed && gameManager.MetaCoins >= cost;

                if (card.titleText != null) card.titleText.text = $"{data.upgradeName}  (Lv.{lvl}/{data.maxLevel})";
                if (card.descText != null) card.descText.text = data.description;
                if (card.effectText != null) card.effectText.text = data.GetEffectSummary(lvl);
                if (card.buyButton != null) card.buyButton.interactable = canAfford;
                if (card.buyButtonText != null) card.buyButtonText.text = maxed ? "MAXED" : $"BUY ${NumberFormatter.Format(cost)}";
                if (card.buyButtonImage != null) card.buyButtonImage.color = canAfford ? affordableColor : unaffordableColor;
            }
        }

        private void RefreshAllGameplayUI()
        {
            StageConfigSO stage = gameManager.CurrentStage;
            if (stage == null) return;

            if (coinsText != null) coinsText.text = NumberFormatter.Format(gameManager.MetaCoins);
            if (incomeRateText != null) incomeRateText.text = "+" + NumberFormatter.FormatRate(gameManager.TotalIncomePerSec);
            if (goalText != null)
            {
                goalText.text = $"Stage Goal: {NumberFormatter.Format(gameManager.StageEarnedCoins)} / {NumberFormatter.Format(stage.targetCoins)}";
            }

            if (goalProgressFill != null)
            {
                goalProgressFill.fillAmount = stage.targetCoins > 0.0
                    ? Mathf.Clamp01((float)(gameManager.StageEarnedCoins / stage.targetCoins))
                    : 0f;
            }

            if (timerText != null)
            {
                int totalSec = Mathf.CeilToInt(gameManager.RemainingTime);
                timerText.text = $"{totalSec / 60:00}:{totalSec % 60:00}";
                timerText.color = gameManager.RemainingTime <= 20f ? overflowColor : Color.white;
            }

            RefreshWeatherBanner(stage);
            RefreshReservoirHUD(stage);
            RefreshGateControls();
            RefreshWheelCards(stage);
        }

        private void RefreshWeatherBanner(StageConfigSO stage)
        {
            if (weatherBannerRoot == null || weatherBannerText == null) return;

            if (gameManager.IsNightShiftActive)
            {
                weatherBannerText.text = $"NIGHT SHIFT ACTIVE ({gameManager.NightShiftRemainingRealSeconds:F0}s) — Gates Locked! Saved setup running";
                if (weatherBannerImage != null) weatherBannerImage.color = new Color(0.28f, 0.22f, 0.56f, 0.95f);
                return;
            }

            if (gameManager.CurrentWeatherPhase == WeatherPhaseType.GreatFlood || gameManager.CurrentWeatherPhase == WeatherPhaseType.RainSurge)
            {
                weatherBannerText.text = $"{gameManager.CurrentWeatherLabel.ToUpper()}! Flow {gameManager.CurrentSourceFlow:F1} u/s — Watch Flood Limits!";
                if (weatherBannerImage != null) weatherBannerImage.color = overflowColor;
                return;
            }

            if (gameManager.CurrentWeatherPhase == WeatherPhaseType.Drought)
            {
                weatherBannerText.text = $"DROUGHT! Flow {gameManager.CurrentSourceFlow:F1} u/s — Release Reservoir Water!";
                if (weatherBannerImage != null) weatherBannerImage.color = stalledColor;
                return;
            }

            WeatherEventData nextEvent = gameManager.GetUpcomingWeatherEvent(out float secUntil);
            if (nextEvent != null)
            {
                weatherBannerText.text = $"Flow {gameManager.CurrentSourceFlow:F1} u/s  •  Forecast: {nextEvent.label} in {secUntil:F0}s";
                if (weatherBannerImage != null) weatherBannerImage.color = new Color(0.82f, 0.50f, 0.12f, 0.92f);
                return;
            }

            weatherBannerText.text = stage.allowFloodDamage
                ? $"Flow {gameManager.CurrentSourceFlow:F1} u/s  •  Calm Weather"
                : $"Flow {gameManager.CurrentSourceFlow:F1} u/s  •  Safe Tutorial Mode";
            if (weatherBannerImage != null) weatherBannerImage.color = new Color(0.12f, 0.44f, 0.55f, 0.92f);
        }

        private void RefreshReservoirHUD(StageConfigSO stage)
        {
            if (reservoirHudRoot == null || gameManager.Reservoir == null) return;
            if (!stage.hasReservoir) return;

            var res = gameManager.Reservoir;
            if (reservoirFillImage != null) reservoirFillImage.fillAmount = res.NormalizedFill;
            if (reservoirLabelText != null)
            {
                reservoirLabelText.text = $"RESERVOIR: {res.StoredWater:F0} / {res.MaxCapacity:F0} ({res.Mode})";
            }

            Color activeModeCol = new Color(0.95f, 0.55f, 0.16f);
            Color idleModeCol = new Color(0.20f, 0.35f, 0.45f);
            if (reservoirStoreBtn != null) reservoirStoreBtn.GetComponent<Image>().color = res.Mode == ReservoirMode.Store ? activeModeCol : idleModeCol;
            if (reservoirHoldBtn != null) reservoirHoldBtn.GetComponent<Image>().color = res.Mode == ReservoirMode.Hold ? activeModeCol : idleModeCol;
            if (reservoirReleaseBtn != null) reservoirReleaseBtn.GetComponent<Image>().color = res.Mode == ReservoirMode.Release ? activeModeCol : idleModeCol;
        }

        private void RefreshGateControls()
        {
            var graph = gameManager.RiverGraph;
            if (graph == null) return;
            bool lockSliders = gameManager.IsNightShiftActive;

            if (primaryGateSlider != null) primaryGateSlider.interactable = !lockSliders;
            if (secondaryGateSlider != null) secondaryGateSlider.interactable = !lockSliders;
            if (tertiaryGateSlider != null) tertiaryGateSlider.interactable = !lockSliders;

            if (primaryGateLabel != null && graph.PrimaryGate != null)
            {
                DamGate g1 = graph.PrimaryGate;
                int lPct = Mathf.RoundToInt(g1.LeftSplitRatio * 100f);
                primaryGateLabel.text = $"GATE 1:  L {lPct}% ({g1.LeftOutFlow:F1} u/s)  |  R {100 - lPct}% ({g1.RightOutFlow:F1} u/s)";
            }

            if (secondaryGateLabel != null && graph.SecondaryGate != null && graph.ActiveGateCount >= 2)
            {
                DamGate g2 = graph.SecondaryGate;
                int lPct = Mathf.RoundToInt(g2.LeftSplitRatio * 100f);
                secondaryGateLabel.text = $"GATE 2 (East):  B {lPct}% ({g2.LeftOutFlow:F1})  |  C {100 - lPct}% ({g2.RightOutFlow:F1})";
            }

            if (tertiaryGateLabel != null && graph.TertiaryGate != null && graph.ActiveGateCount >= 3)
            {
                DamGate g3 = graph.TertiaryGate;
                int lPct = Mathf.RoundToInt(g3.LeftSplitRatio * 100f);
                tertiaryGateLabel.text = $"GATE 3 (West):  A {lPct}% ({g3.LeftOutFlow:F1})  |  D {100 - lPct}% ({g3.RightOutFlow:F1})";
            }
        }

        private void RefreshWheelCards(StageConfigSO stage)
        {
            IReadOnlyList<WheelSlot> slots = gameManager.RiverGraph?.GetActiveSlots();
            if (slots == null) return;

            for (int i = 0; i < wheelCards.Length; i++)
            {
                WheelSlotCardUI card = wheelCards[i];
                if (card == null || card.root == null) continue;

                bool active = i < slots.Count;
                card.root.SetActive(active);
                if (!active) continue;

                WheelSlot slot = slots[i];
                if (!slot.IsBuilt)
                {
                    card.titleText.text = $"{slot.SlotLabel} • EMPTY";
                    card.statusText.text = $"Flow: {slot.CurrentFlow:F1} u/s";
                    if (card.statusBadge != null) card.statusBadge.color = emptyColor;
                    if (card.damageBarRoot != null) card.damageBarRoot.SetActive(false);
                    if (card.repairButton != null) card.repairButton.gameObject.SetActive(false);

                    bool canBuy = gameManager.MetaCoins >= slot.UnlockCost;
                    card.actionButtonText.text = $"BUY ${NumberFormatter.Format(slot.UnlockCost)}";
                    if (card.actionButtonImage != null) card.actionButtonImage.color = canBuy ? affordableColor : unaffordableColor;
                    if (card.actionButton != null) card.actionButton.interactable = canBuy;
                }
                else
                {
                    card.titleText.text = $"{slot.SlotLabel} Lv.{slot.UpgradeLevel + 1} (+{NumberFormatter.FormatRate(slot.CurrentIncomePerSec)})";

                    string statusLabel = slot.Status switch
                    {
                        WheelFlowStatus.Stalled => $"STALLED ({slot.CurrentFlow:F1} < {slot.Config.minFlow:F1})",
                        WheelFlowStatus.Optimal => $"SWEET SPOT ({slot.CurrentFlow:F1} u/s)",
                        WheelFlowStatus.Overflow => $"FLOOD! ({slot.CurrentFlow:F1} > {slot.EffectiveMaxSafeFlow:F1})",
                        WheelFlowStatus.Broken => "DESTROYED!",
                        _ => "IDLE"
                    };

                    card.statusText.text = statusLabel;
                    if (card.statusBadge != null)
                    {
                        card.statusBadge.color = slot.Status switch
                        {
                            WheelFlowStatus.Optimal => optimalColor,
                            WheelFlowStatus.Stalled => stalledColor,
                            WheelFlowStatus.Overflow => overflowColor,
                            WheelFlowStatus.Broken => Color.black,
                            _ => emptyColor
                        };
                    }

                    bool showDamage = stage.allowFloodDamage && slot.DamagePercent > 0.5f;
                    if (card.damageBarRoot != null) card.damageBarRoot.SetActive(showDamage);
                    if (card.damageFill != null) card.damageFill.fillAmount = Mathf.Clamp01(slot.DamagePercent / 100f);

                    double upgradeCost = slot.GetNextUpgradeCost();
                    bool canUpgrade = !slot.IsBroken && gameManager.MetaCoins >= upgradeCost;
                    card.actionButtonText.text = slot.IsBroken ? "BROKEN" : $"UPGRADE ${NumberFormatter.Format(upgradeCost)}";
                    if (card.actionButtonImage != null) card.actionButtonImage.color = canUpgrade ? affordableColor : unaffordableColor;
                    if (card.actionButton != null) card.actionButton.interactable = canUpgrade;

                    if (card.repairButton != null)
                    {
                        bool showRepair = stage.allowFloodDamage && slot.DamagePercent > 5f && !slot.IsBroken;
                        card.repairButton.gameObject.SetActive(showRepair);
                        if (showRepair)
                        {
                            double repairCost = slot.GetRepairCost();
                            bool canRepair = gameManager.MetaCoins >= repairCost;
                            card.repairButton.interactable = canRepair;
                            if (card.repairButtonText != null) card.repairButtonText.text = $"FIX ${NumberFormatter.Format(repairCost)}";
                        }
                    }
                }
            }
        }
    }
}
