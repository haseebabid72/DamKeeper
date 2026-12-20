using System;
using System.IO;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using DamKeeper.Core;
using DamKeeper.Data;
using DamKeeper.Systems;
using DamKeeper.UI;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Comprehensive Semester Project automated verification suite covering all 10 stages,
    /// Physics Debris Logs, Cinemachine camera/impulse, 3-state Animator, Daily Challenge REST + offline fallback,
    /// Meta Shop + Evolution, Reservoir, Object Pooling, AudioMixer, SaveSystem JSON, Mock Ad, Offline Earnings,
    /// and rendering Store Page screenshots.
    /// </summary>
    public static class DamKeeperVerifier
    {
        private const string ScenePath = "Assets/Scenes/DamKeeper.unity";

        [MenuItem("DamKeeper/Run Verification Suite")]
        public static void RunAllChecks()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SaveSystem.ResetAll();

            VerifySceneReferences();
            VerifyCinemachineAndAnimator();
            VerifyNumberFormatter();
            VerifyEconomyCurve();
            VerifyStage1GateAndUpgrades();
            VerifyStage2FloodFailAndRestart();
            VerifyStage3ReservoirAndDrought();
            VerifyAllTenStages();
            VerifyDebrisPhysicsAndPool();
            VerifyDailyChallengeFallback();
            VerifyMetaShopEvolutionAndSaveLoad();
            VerifyObjectPooling();
            VerifyAudioMixerSetup();
            VerifyOfflineEarnings();
            VerifyMockAdReward();

            SaveSystem.ResetAll();
            RenderStoreScreenshots();

            Debug.Log("[DamKeeperVerifier] ALL SEMESTER PROJECT CHECKS PASSED!");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("[DamKeeperVerifier] ASSERTION FAILED: " + message);
            }
        }

        private static void VerifySceneReferences()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            RiverGraphManager graph = UnityEngine.Object.FindFirstObjectByType<RiverGraphManager>();
            ReservoirSystem reservoir = UnityEngine.Object.FindFirstObjectByType<ReservoirSystem>();
            CoinPickupSpawner spawner = UnityEngine.Object.FindFirstObjectByType<CoinPickupSpawner>();
            DebrisSpawner debris = UnityEngine.Object.FindFirstObjectByType<DebrisSpawner>();
            OfflineEarningsManager offline = UnityEngine.Object.FindFirstObjectByType<OfflineEarningsManager>();
            DailyChallengeManager daily = UnityEngine.Object.FindFirstObjectByType<DailyChallengeManager>();
            FeedbackManager feedback = UnityEngine.Object.FindFirstObjectByType<FeedbackManager>();
            AudioManager audio = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            GameHUDController hud = UnityEngine.Object.FindFirstObjectByType<GameHUDController>();

            Assert(gm != null, "GameManager missing.");
            Assert(graph != null, "RiverGraphManager missing.");
            Assert(reservoir != null, "ReservoirSystem missing.");
            Assert(spawner != null, "CoinPickupSpawner missing.");
            Assert(debris != null, "DebrisSpawner missing.");
            Assert(offline != null, "OfflineEarningsManager missing.");
            Assert(daily != null, "DailyChallengeManager missing.");
            Assert(feedback != null, "FeedbackManager missing.");
            Assert(audio != null, "AudioManager missing.");
            Assert(hud != null, "GameHUDController missing.");
            Assert(gm.EconomyConfig != null, "EconomyConfigSO missing.");
            Assert(gm.StageCount == 10, "Expected 10 stages, found " + gm.StageCount);
            Assert(gm.MetaUpgrades != null && gm.MetaUpgrades.Length == 4, "Expected 4 meta upgrades.");
            Assert(graph.PrimaryGate != null && graph.SecondaryGate != null && graph.TertiaryGate != null, "Expected 3 DamGates.");
        }

        private static void VerifyCinemachineAndAnimator()
        {
            Camera cam = Camera.main;
            Assert(cam != null && cam.GetComponent<CinemachineBrain>() != null, "CinemachineBrain missing on Main Camera.");

            CinemachineVirtualCamera vcam = UnityEngine.Object.FindFirstObjectByType<CinemachineVirtualCamera>();
            Assert(vcam != null, "CinemachineVirtualCamera missing.");
            Assert(vcam.GetComponent<CinemachineImpulseListener>() != null, "CinemachineImpulseListener missing.");
            Assert(UnityEngine.Object.FindFirstObjectByType<CinemachineImpulseSource>() != null, "CinemachineImpulseSource missing.");

            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/WheelSlotAnimator.controller");
            Assert(ctrl != null, "WheelSlotAnimator.controller missing.");

            WheelSlot[] slots = UnityEngine.Object.FindObjectsByType<WheelSlot>(FindObjectsSortMode.None);
            Assert(slots.Length >= 4, "Expected 4 WheelSlots.");
            foreach (var s in slots)
            {
                Animator anim = s.GetComponent<Animator>();
                Assert(anim != null && anim.runtimeAnimatorController != null, $"Animator missing on {s.name}.");
            }
        }

        private static void VerifyNumberFormatter()
        {
            Assert(NumberFormatter.Format(0) == "0", "Format(0)");
            Assert(NumberFormatter.Format(999) == "999", "Format(999)");
            Assert(NumberFormatter.Format(1250) == "1.25K", "Format(1250)");
            Assert(NumberFormatter.Format(3400000) == "3.40M", "Format(3.4M)");
            Assert(NumberFormatter.Format(2100000000) == "2.10B", "Format(2.1B)");
        }

        private static void VerifyEconomyCurve()
        {
            EconomyConfigSO econ = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>("Assets/Data/EconomyConfig.asset");
            Assert(econ != null, "EconomyConfig.asset missing.");
            Assert(Math.Abs(econ.GetUpgradeCost(1) - 30) < 0.01, "Upgrade 1 expected 30");
            Assert(Math.Abs(econ.GetUpgradeCost(2) - 47) < 0.01, "Upgrade 2 expected 47");
            Assert(Math.Abs(econ.GetUpgradeCost(3) - 72) < 0.01, "Upgrade 3 expected 72");
            Assert(Math.Abs(econ.GetUpgradeCost(4) - 112) < 0.01, "Upgrade 4 expected 112");
            Assert(Math.Abs(econ.GetUpgradeCost(5) - 173) < 0.01, "Upgrade 5 expected 173");
        }

        private static void VerifyStage1GateAndUpgrades()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            SaveSystem.ResetAll();
            gm.LoadStage(0);

            Assert(gm.CurrentState == GameState.Playing, "Stage 1 should start Playing.");
            var slots = gm.RiverGraph.GetActiveSlots();
            Assert(slots.Count == 2, "Stage 1 should have 2 active wheel slots.");

            Assert(slots[0].TryBuy(gm), "Should afford Wheel A ($10).");
            gm.AddCoins(10.0);
            Assert(slots[1].TryBuy(gm), "Should afford Wheel B ($20).");

            gm.RiverGraph.PrimaryGate.SetSplit(0.60f, notify: false);
            gm.RiverGraph.EvaluateGraph(gm.CurrentStage.baseSourceFlow);
            slots[0].TickSimulation(gm.RiverGraph.GetSlotFlow(0), 0.1f, true);
            slots[1].TickSimulation(gm.RiverGraph.GetSlotFlow(1), 0.1f, true);
            double optIncome = slots[0].CurrentIncomePerSec + slots[1].CurrentIncomePerSec;
            Assert(Math.Abs(optIncome - 6.0) < 0.05, "60/40 split should yield 6.0/s, got " + optIncome);

            gm.RiverGraph.PrimaryGate.SetSplit(1.0f, notify: false);
            gm.RiverGraph.EvaluateGraph(gm.CurrentStage.baseSourceFlow);
            slots[0].TickSimulation(gm.RiverGraph.GetSlotFlow(0), 0.1f, true);
            slots[1].TickSimulation(gm.RiverGraph.GetSlotFlow(1), 0.1f, true);
            Assert(slots[1].Status == WheelFlowStatus.Stalled, "Wheel B should stall at 0 flow.");

            gm.AddCoins(30.0);
            gm.RiverGraph.PrimaryGate.SetSplit(0.60f, notify: false);
            gm.RiverGraph.EvaluateGraph(gm.CurrentStage.baseSourceFlow);
            Assert(slots[0].TryUpgrade(gm), "Wheel A upgrade 1 should succeed.");

            gm.AddCoins(500.0);
            Assert(gm.CurrentState == GameState.Won, "Stage 1 should win at 500 stage coins.");
            Assert(SaveSystem.Data.unlockedStageIndex >= 1, "Winning Stage 1 should unlock Stage 2.");

            gm.RestartStage();
            Assert(gm.CurrentState == GameState.Playing, "RestartStage resets to Playing.");
            Assert(Math.Abs(gm.StageEarnedCoins) < 0.01, "RestartStage resets StageEarnedCoins to 0.");
        }

        private static void VerifyStage2FloodFailAndRestart()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            gm.LoadStage(1);
            Assert(gm.CurrentStage.stageNumber == 2, "Stage 2 loaded.");

            var slots = gm.RiverGraph.GetActiveSlots();
            Assert(slots.Count == 3, "Stage 2 should have 3 wheels.");
            Assert(slots[0].TryBuy(gm), "Should afford Wheel A.");

            gm.RiverGraph.PrimaryGate.SetSplit(1.0f, notify: false);
            gm.RiverGraph.EvaluateGraph(gm.CurrentStage.baseSourceFlow);
            slots[0].TickSimulation(gm.RiverGraph.GetSlotFlow(0), 1.0f, true);
            Assert(slots[0].Status == WheelFlowStatus.Overflow, "Wheel A should overflow at 8.0 u/s.");
            Assert(slots[0].DamagePercent > 10f, "Flood damage should accumulate.");

            gm.AddCoins(50.0);
            Assert(slots[0].TryRepair(gm), "Repair should succeed.");
            Assert(slots[0].DamagePercent < 0.01f, "Damage should clear after repair.");

            for (int step = 0; step < 10 && gm.CurrentState == GameState.Playing; step++)
            {
                slots[0].TickSimulation(8.0f, 0.5f, true);
            }
            Assert(slots[0].IsBroken && gm.CurrentState == GameState.Failed, "Wheel destruction should trigger Fail.");

            gm.RestartStage();
            Assert(gm.CurrentState == GameState.Playing && !slots[0].IsBroken, "Restart after fail recovers cleanly.");
        }

        private static void VerifyStage3ReservoirAndDrought()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            gm.LoadStage(2);
            Assert(gm.CurrentStage.stageNumber == 3 && gm.CurrentStage.hasReservoir, "Stage 3 should enable Reservoir.");

            float startWater = gm.Reservoir.StoredWater;
            gm.Reservoir.SetMode(ReservoirMode.Store);
            float outStore = gm.Reservoir.ProcessFlow(6.0f, 2.0f);
            Assert(gm.Reservoir.StoredWater > startWater, "Store mode should increase stored water.");
            Assert(outStore < 6.0f, "Store mode should divert flow.");

            gm.Reservoir.SetMode(ReservoirMode.Release);
            float afterStore = gm.Reservoir.StoredWater;
            float outRelease = gm.Reservoir.ProcessFlow(2.1f, 2.0f);
            Assert(gm.Reservoir.StoredWater < afterStore, "Release mode should drain stored water.");
            Assert(outRelease > 2.1f, "Release mode should boost drought flow.");
        }

        private static void VerifyAllTenStages()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            for (int i = 0; i < 10; i++)
            {
                gm.LoadStage(i);
                Assert(gm.CurrentStage.stageNumber == i + 1, $"Expected stageNumber {i + 1}");
                Assert(gm.RiverGraph.GetActiveSlots().Count >= 2, $"Stage {i + 1} needs >= 2 active slots.");
            }
            Assert(gm.Stages[5].hasDebrisLogs && gm.Stages[9].hasDebrisLogs, "Stages 6-10 should enable Debris Logs.");
            Assert(gm.Stages[4].hasNightShift && gm.Stages[9].hasNightShift, "Stages 5 & 10 should enable Night Shift.");
        }

        private static void VerifyDebrisPhysicsAndPool()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            DebrisSpawner debris = gm.DebrisSpawner;
            gm.LoadStage(5); // Stage 6 (Debris Logs enabled)
            debris.ResetSpawner();
            int initialCreated = debris.PoolTotalCreated;
            Assert(initialCreated >= 5, "Debris pool should prewarm at least 5 logs.");

            DebrisLog log = debris.SpawnLogNow(true);
            Assert(log != null && log.GetComponent<Rigidbody>() != null, "DebrisLog needs Rigidbody.");
            double coinsBefore = gm.MetaCoins;
            log.ClearByPlayerTap();
            Assert(gm.MetaCoins > coinsBefore, "Tapping DebrisLog should award bonus coins.");

            DebrisLog log2 = debris.SpawnLogNow(false);
            Assert(debris.PoolTotalCreated == initialCreated, "Debris pool should reuse objects without extra Instantiate.");

            var slot0 = gm.RiverGraph.GetActiveSlots()[0];
            slot0.TryBuy(gm);
            slot0.ApplyDebrisImpact(25f);
            Assert(slot0.DamagePercent >= 25f, "Debris impact should damage built wheel.");
            log2.ClearByPlayerTap();
        }

        private static void VerifyDailyChallengeFallback()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            DailyChallengeManager daily = gm.DailyChallenge;
            SaveSystem.ResetAll();
            daily.BuildOfflineFallback("Offline test");
            Assert(daily.CurrentChallenge != null && daily.CurrentChallenge.rewardCoins >= 200.0, "Offline fallback challenge should populate.");
            Assert(!daily.IsClaimedToday(), "Daily challenge should start unclaimed.");
            double bonus = daily.ClaimDailyBonus(gm);
            Assert(bonus >= 200.0 && daily.IsClaimedToday(), "ClaimDailyBonus should grant coins once per day.");
            Assert(daily.ClaimDailyBonus(gm) == 0.0, "Second claim same day should return 0.");
        }

        private static void VerifyMetaShopEvolutionAndSaveLoad()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            SaveSystem.ResetAll();
            gm.SetStartingCoinsForTest(5000.0);

            Assert(gm.GetWheelEvolutionTier() == 0, "Initial evolution tier should be 0.");
            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower), "Buy TurbinePower Lv1");
            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower), "Buy TurbinePower Lv2");
            Assert(gm.GetWheelEvolutionTier() == 1, "Lv2 TurbinePower should evolve to Tier 1.");

            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower), "Buy TurbinePower Lv3");
            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower), "Buy TurbinePower Lv4");
            Assert(gm.GetWheelEvolutionTier() == 2, "Lv4 TurbinePower should evolve to Tier 2 (Hydro Station).");

            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.DamReinforcement), "Buy DamReinforcement");
            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.ReservoirCapacity), "Buy ReservoirCapacity");
            Assert(gm.TryBuyMetaUpgrade(MetaUpgradeType.NightShiftAutomation), "Buy NightShiftAutomation");

            double savedCoins = gm.MetaCoins;
            SaveSystem.Save();
            var reloaded = SaveSystem.Load();
            Assert(Math.Abs(reloaded.metaCoins - savedCoins) < 0.01, "MetaCoins should survive JSON Save/Load.");
            Assert(reloaded.upgradeLevels[(int)MetaUpgradeType.TurbinePower] == 4, "Upgrade level should survive Save/Load.");
        }

        private static void VerifyObjectPooling()
        {
            CoinPickupSpawner spawner = UnityEngine.Object.FindFirstObjectByType<CoinPickupSpawner>();
            spawner.ResetSpawner();
            int initialCreated = spawner.PoolTotalCreated;
            Assert(initialCreated >= 5, "Coin pool should prewarm at least 5 coins.");

            CoinPickup c1 = spawner.SpawnCoinNow();
            CoinPickup c2 = spawner.SpawnCoinNow();
            Assert(c1 != null && c2 != null, "Pooled coins should spawn.");
            c1.Collect();
            c2.Collect();
            spawner.SpawnCoinNow();
            Assert(spawner.PoolTotalCreated == initialCreated, "ObjectPool should reuse coins with zero extra allocations.");
        }

        private static void VerifyAudioMixerSetup()
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/DamKeeperMixer.mixer");
            Assert(mixer != null, "DamKeeperMixer.mixer missing.");
            Assert(mixer.FindMatchingGroups("Music").Length > 0, "Music mixer group missing.");
            Assert(mixer.FindMatchingGroups("SFX").Length > 0, "SFX mixer group missing.");
        }

        private static void VerifyOfflineEarnings()
        {
            OfflineEarningsManager offline = UnityEngine.Object.FindFirstObjectByType<OfflineEarningsManager>();
            OfflineRewardSummary? captured = null;
            offline.OnOfflineRewardAvailable += summary => captured = summary;

            offline.SimulateOfflineTime(120.0, 6.0, 0.6f, 1.0);
            Assert(captured.HasValue && Math.Abs(captured.Value.CoinsEarned - 720.0) < 0.01, "120s * 6/s = 720.");
        }

        private static void VerifyMockAdReward()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            gm.LoadStage(0);
            gm.AddCoins(500.0);
            double before = gm.MetaCoins;
            double claimed = gm.ClaimMockAdDoubleReward();
            Assert(claimed > 0.0 && Math.Abs(gm.MetaCoins - (before + claimed)) < 0.01, "Mock Ad should grant 2x coins once.");
            Assert(gm.ClaimMockAdDoubleReward() == 0.0, "Mock Ad should not grant duplicate reward in same run.");
        }

        private static void RenderStoreScreenshots()
        {
            GameManager gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();

            // Shot 1: Stage 1 clean valley (empty pads)
            gm.LoadStage(0);
            RenderCameraPreview("Logs/stage1_preview.png", 1080, 1920);
            RenderCameraPreview("Assets/Docs/StorePage/shot_1_stage1.png", 1080, 1920);

            // Shot 2: Stage 1 with Tier 0 Wooden Wheels built
            gm.SetStartingCoinsForTest(500.0);
            foreach (var s in gm.RiverGraph.GetActiveSlots()) s.TryBuy(gm);
            gm.RiverGraph.PrimaryGate.SetSplit(0.6f, false);
            gm.RiverGraph.EvaluateGraph(5.0f);
            RenderCameraPreview("Assets/Docs/StorePage/shot_2_wooden_wheels.png", 1080, 1920);

            // Shot 3: Stage 4 Monsoon Plains with Reservoir + 3 Gates + 4 Brass Tier 1 Wheels
            gm.LoadStage(3);
            gm.SetStartingCoinsForTest(5000.0);
            gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower);
            gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower);
            foreach (var s in gm.RiverGraph.GetActiveSlots()) s.TryBuy(gm);
            gm.RiverGraph.EvaluateGraph(10.0f);
            RenderCameraPreview("Assets/Docs/StorePage/shot_3_monsoon_reservoir.png", 1080, 1920);

            // Shot 4: Stage 10 Mega Dam Finale with Tier 2 Hydro Stations
            gm.LoadStage(9);
            gm.SetStartingCoinsForTest(10000.0);
            gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower);
            gm.TryBuyMetaUpgrade(MetaUpgradeType.TurbinePower);
            foreach (var s in gm.RiverGraph.GetActiveSlots()) s.TryBuy(gm);
            gm.RiverGraph.EvaluateGraph(16.0f);
            RenderCameraPreview("Assets/Docs/StorePage/shot_4_hydro_finale.png", 1080, 1920);

            // Capture UI verification previews (Level Select, Stage 5 Gameplay HUD, Stage Clear Result Modal)
            RenderUIVerificationScreenshots(gm);
        }

        private static void RenderUIVerificationScreenshots(GameManager gm)
        {
            GameHUDController hud = UnityEngine.Object.FindFirstObjectByType<GameHUDController>();
            if (hud == null) return;
            Canvas canvas = hud.GetComponent<Canvas>();
            Camera cam = Camera.main;
            if (canvas == null || cam == null) return;

            RenderMode origMode = canvas.renderMode;
            Camera origCam = canvas.worldCamera;
            float origDist = canvas.planeDistance;

            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1.0f;

                // 1. Level Select (Stages 1-10)
                SaveSystem.Data.unlockedStageIndex = 4;
                SaveSystem.Data.stageBestStars[0] = 3;
                SaveSystem.Data.stageBestStars[1] = 2;
                SaveSystem.Data.stageBestStars[2] = 1;
                hud.ShowScreen(UIScreenId.LevelSelect);
                Canvas.ForceUpdateCanvases();
                RenderCameraPreview("Logs/ui_verify_levelselect.png", 1080, 1920);

                // 2. Stage 5 Gameplay HUD (3 Gates + Reservoir + 4 Wheels)
                gm.LoadStage(4);
                gm.SetStartingCoinsForTest(12000.0);
                foreach (var s in gm.RiverGraph.GetActiveSlots()) s.TryBuy(gm);
                gm.RiverGraph.EvaluateGraph(12.0f);
                hud.ShowScreen(UIScreenId.Gameplay);
                Canvas.ForceUpdateCanvases();
                RenderCameraPreview("Logs/ui_verify_gameplay.png", 1080, 1920);

                // 3. Stage Clear Result Modal (3 Golden Graphic Stars)
                gm.AddCoins(30000.0);
                hud.ShowScreen(UIScreenId.Result);
                Canvas.ForceUpdateCanvases();
                RenderCameraPreview("Logs/ui_verify_result.png", 1080, 1920);
            }
            finally
            {
                canvas.renderMode = origMode;
                canvas.worldCamera = origCam;
                canvas.planeDistance = origDist;
                Canvas.ForceUpdateCanvases();
                SaveSystem.ResetAll();
            }
        }

        private static void RenderCameraPreview(string outputRelativePath, int width, int height)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            Texture2D screen = new Texture2D(width, height, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            screen.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            screen.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), outputRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, screen.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(screen);
            Debug.Log("[DamKeeperVerifier] Rendered preview to " + fullPath);
        }
    }
}
