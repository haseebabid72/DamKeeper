using System.IO;
using Cinemachine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DamKeeper.Data;
using DamKeeper.Systems;
using DamKeeper.UI;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Procedurally generates Dam Keeper's low-poly 3D assets, rounded UI sprites, 5 Stage ScriptableObjects,
    /// 4 Meta Upgrades, AudioMixer wiring, and clean mobile-portrait UGUI screens.
    /// </summary>
    public static class DamKeeperSceneBuilder
    {
        private const string DataDir = "Assets/Data";
        private const string WheelsDir = "Assets/Data/Wheels";
        private const string StagesDir = "Assets/Data/Stages";
        private const string UpgradesDir = "Assets/Data/Upgrades";
        private const string MaterialsDir = "Assets/Materials";
        private const string TexturesDir = "Assets/Textures";
        private const string MixerPath = "Assets/Audio/DamKeeperMixer.mixer";
        private const string ScenePath = "Assets/Scenes/DamKeeper.unity";

        [MenuItem("DamKeeper/Build Greybox Scene & Data")]
        public static void BuildAll()
        {
            EnsureFolders();
            DamKeeperBootstrapTools.EnsureTMPAndAudioMixer();

            PlayerSettings.productName = "Dam Keeper";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;

            Texture2D riverTex = CreateOrLoadRiverTexture();
            Sprite uiWhiteSprite = CreateOrLoadWhiteUISprite();
            DamKeeperPBRTextureFactory.PBRTextureSet pbr = DamKeeperPBRTextureFactory.GenerateOrLoadAll();
            KenneyModelIntegrator.UpgradeAllKenneyMaterials();
            MaterialSet mats = CreateMaterials(riverTex, pbr);

            DamKeeperAssetFactory.AssetBundle assets = DamKeeperAssetFactory.GenerateAllAssets(
                mats.Grass, mats.TreeDark, mats.TreeLight, mats.Wood,
                mats.Mountain, mats.Snow, mats.Rock,
                mats.VillageWall, mats.VillageRoof, mats.WindowGlow, mats.Concrete);

            EconomyConfigSO economy = CreateEconomyConfig();

            WheelConfigSO wheelA = CreateWheelConfig("WheelA_Timber", "Wheel A (Timber)", new Color(0.55f, 0.35f, 0.17f), 1.0, 0.8f, 3.0f, 4.5f, 12f);
            WheelConfigSO wheelB = CreateWheelConfig("WheelB_Brass", "Wheel B (Brass)", new Color(0.78f, 0.56f, 0.18f), 1.5, 0.8f, 2.0f, 4.2f, 12f);
            WheelConfigSO wheelC = CreateWheelConfig("WheelC_Iron", "Wheel C (Iron)", new Color(0.38f, 0.45f, 0.52f), 1.4, 0.8f, 2.5f, 4.2f, 12f);
            WheelConfigSO wheelCanal = CreateWheelConfig("WheelE_Canal", "Canal Wheel", new Color(0.24f, 0.54f, 0.62f), 6.5, 1.0f, 3.5f, 5.0f, 11f);
            WheelConfigSO wheelSawmill = CreateWheelConfig("WheelD_Sawmill", "Sawmill (Narrow)", new Color(0.72f, 0.28f, 0.20f), 18.0, 1.8f, 2.6f, 3.2f, 15f);
            WheelConfigSO wheelDelta = CreateWheelConfig("WheelF_Delta", "Delta Hydro", new Color(0.18f, 0.68f, 0.65f), 26.0, 1.2f, 3.5f, 5.6f, 10f);

            StageConfigSO stage1 = CreateStage1(wheelA, wheelB);
            StageConfigSO stage2 = CreateStage2(wheelA, wheelB, wheelC);
            StageConfigSO stage3 = CreateStage3(wheelCanal, wheelB);
            StageConfigSO stage4 = CreateStage4(wheelCanal, wheelC, wheelSawmill);
            StageConfigSO stage5 = CreateStage5(wheelDelta, wheelSawmill);
            StageConfigSO stage6 = CreateStage6(wheelDelta, wheelDelta);
            StageConfigSO stage7 = CreateStage7(wheelDelta, wheelCanal, wheelSawmill);
            StageConfigSO stage8 = CreateStage8(wheelSawmill, wheelDelta);
            StageConfigSO stage9 = CreateStage9(wheelDelta, wheelDelta);
            StageConfigSO stage10 = CreateStage10(wheelDelta, wheelSawmill);

            UpgradeDataSO[] metaUpgrades = CreateMetaUpgrades();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildScene(mats, assets, uiWhiteSprite, economy,
                new[] { stage1, stage2, stage3, stage4, stage5, stage6, stage7, stage8, stage9, stage10 }, metaUpgrades);
            AddSceneToBuildSettings(ScenePath);

            Debug.Log("[DamKeeperSceneBuilder] Built polished low-poly Dam Keeper scene & clean mobile UI at " + ScenePath);
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "Data");
            CreateFolderIfMissing("Assets/Data", "Wheels");
            CreateFolderIfMissing("Assets/Data", "Stages");
            CreateFolderIfMissing("Assets/Data", "Upgrades");
            CreateFolderIfMissing("Assets", "Materials");
            CreateFolderIfMissing("Assets", "Textures");
            CreateFolderIfMissing("Assets", "Scenes");
        }

        private static void CreateFolderIfMissing(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full)) AssetDatabase.CreateFolder(parent, child);
        }

        private class MaterialSet
        {
            public Material Grass;
            public Material TreeDark;
            public Material TreeLight;
            public Material Mountain;
            public Material Snow;
            public Material Rock;
            public Material Bank;
            public Material River;
            public Material WaterfallFoam;
            public Material Riverbed;
            public Material CloudSoft;
            public Material Concrete;
            public Material GateOrange;
            public Material Wood;
            public Material Brass;
            public Material HydroCyan;
            public Material VillageWall;
            public Material VillageRoof;
            public Material WindowGlow;
            public Material CoinGold;
            public Material Particle;
            public Material EmptyPad;
        }

        private static Texture2D CreateOrLoadRiverTexture()
        {
            string path = TexturesDir + "/RiverFlowTex.png";
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color deepWater = new Color(0.11f, 0.46f, 0.62f, 1f);
            Color midWater = new Color(0.20f, 0.66f, 0.80f, 1f);
            Color foam = new Color(0.86f, 0.98f, 1.0f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;

                    // Soft shoreline foam along left & right edges of each channel
                    float edgeDist = Mathf.Min(u, 1f - u);
                    float edgeFoam = Mathf.Clamp01((0.12f - edgeDist) / 0.12f);

                    // Long vertical flowing current ribbons (no dot-grid artifacts)
                    float wobble = Mathf.Sin(v * Mathf.PI * 2f) * 0.06f;
                    float ribbon1 = Mathf.Pow(Mathf.Clamp01(Mathf.Sin((u + wobble) * Mathf.PI * 6f)), 3f);
                    float ribbon2 = Mathf.Pow(Mathf.Clamp01(Mathf.Sin((u - wobble * 1.3f) * Mathf.PI * 4f + 1.2f)), 4f);
                    float dash = 0.55f + 0.45f * Mathf.Sin((v * 2f + u * 0.5f) * Mathf.PI * 2f);

                    Color col = Color.Lerp(deepWater, midWater, 0.35f + ribbon1 * 0.65f);
                    float foamMask = Mathf.Clamp01(edgeFoam * 0.85f + ribbon2 * dash * 0.55f);
                    tex.SetPixel(x, y, Color.Lerp(col, foam, foamMask));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite CreateOrLoadWhiteUISprite()
        {
            string path = TexturesDir + "/WhiteUI.png";
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 100f;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static MaterialSet CreateMaterials(Texture2D riverTex, DamKeeperPBRTextureFactory.PBRTextureSet pbr)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader waterShader = Shader.Find("DamKeeper/RealisticRiverWater") ?? litShader;
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");

            Material riverMat = CreateWaterMaterial("Mat_RiverWater", waterShader, pbr,
                new Color(0.14f, 0.54f, 0.56f, 0.45f),
                new Color(0.04f, 0.23f, 0.36f, 0.86f),
                0.95f, 0.85f, 0.72f, 0.13f);

            Material waterfallMat = CreateWaterMaterial("Mat_WaterfallFoam", waterShader, pbr,
                new Color(0.52f, 0.84f, 0.90f, 0.86f),
                new Color(0.14f, 0.50f, 0.66f, 0.94f),
                2.10f, 1.65f, 1.45f, 0.26f);

            Material riverbedMat = CreateMaterial("Mat_Riverbed", Shader.Find("DamKeeper/TriplanarPBR") ?? litShader, new Color(0.82f, 0.74f, 0.60f), 0.0f, 0.25f,
                pbr.RiverbedAlbedo, pbr.RiverbedNormal, 0.50f, Vector2.one);
            if (riverbedMat.HasProperty("_TriplanarScale")) riverbedMat.SetFloat("_TriplanarScale", 0.95f);
            if (riverbedMat.HasProperty("_GroundAOStrength")) riverbedMat.SetFloat("_GroundAOStrength", 0.0f);

            Material grassMat = CreateMaterial("Mat_ValleyGrass", Shader.Find("DamKeeper/TriplanarPBR") ?? litShader, new Color(0.50f, 0.44f, 0.34f), 0f, 0.12f,
                pbr.RockAlbedo, pbr.GrassNormal, 0.55f, Vector2.one);
            if (grassMat.HasProperty("_TriplanarScale")) grassMat.SetFloat("_TriplanarScale", 0.25f);
            if (grassMat.HasProperty("_EnableSlopeBlend")) grassMat.SetFloat("_EnableSlopeBlend", 1f);
            if (grassMat.HasProperty("_TopColor")) grassMat.SetColor("_TopColor", new Color(0.38f, 0.66f, 0.28f));
            if (grassMat.HasProperty("_TopMap") && pbr.GrassAlbedo != null) grassMat.SetTexture("_TopMap", pbr.GrassAlbedo);
            if (grassMat.HasProperty("_SnowHeight")) grassMat.SetFloat("_SnowHeight", 6.5f);
            if (grassMat.HasProperty("_GroundAOStrength")) grassMat.SetFloat("_GroundAOStrength", 0.0f);

            Material concreteMat = CreateMaterial("Mat_DamConcrete", litShader, new Color(0.84f, 0.86f, 0.88f), 0f, 0.28f,
                pbr.StoneAlbedo, pbr.StoneNormal, 0.80f, new Vector2(2f, 2f));

            Material woodMat = CreateMaterial("Mat_WheelWood", litShader, new Color(0.62f, 0.41f, 0.20f), 0f, 0.25f,
                pbr.WoodAlbedo, pbr.WoodNormal, 0.75f, new Vector2(1.5f, 1.5f));

            Material brassMat = CreateMaterial("Mat_WheelBrass", litShader, new Color(0.90f, 0.70f, 0.24f), 0.65f, 0.78f,
                pbr.MetalAlbedo, pbr.MetalNormal, 0.55f, new Vector2(2f, 2f));

            Material hydroMat = CreateMaterial("Mat_HydroCyan", litShader, new Color(0.24f, 0.86f, 0.98f), 0.48f, 0.88f,
                pbr.MetalAlbedo, pbr.MetalNormal, 0.50f, new Vector2(2f, 2f));
            hydroMat.EnableKeyword("_EMISSION");
            if (hydroMat.HasProperty("_EmissionColor")) hydroMat.SetColor("_EmissionColor", new Color(0.10f, 0.65f, 0.85f) * 1.4f);

            Material windowMat = CreateMaterial("Mat_WindowGlow", litShader, new Color(1.0f, 0.88f, 0.42f), 0f, 0.6f, null, null, 0.5f, Vector2.one);
            windowMat.EnableKeyword("_EMISSION");
            if (windowMat.HasProperty("_EmissionColor")) windowMat.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.32f) * 1.6f);

            Material particleMat = CreateMaterial("Mat_WaterParticle", particleShader, Color.white, 0f, 0f);

            return new MaterialSet
            {
                Grass = grassMat,
                TreeDark = CreateMaterial("Mat_TreeDark", litShader, new Color(0.14f, 0.36f, 0.19f), 0f, 0.12f, pbr.FoliageAlbedo, pbr.FoliageNormal, 0.55f, new Vector2(2f, 2f)),
                TreeLight = CreateMaterial("Mat_TreeLight", litShader, new Color(0.24f, 0.54f, 0.22f), 0f, 0.15f, pbr.FoliageAlbedo, pbr.FoliageNormal, 0.55f, new Vector2(2f, 2f)),
                Mountain = CreateMaterial("Mat_MountainRock", litShader, new Color(0.56f, 0.58f, 0.62f), 0f, 0.22f, pbr.StoneAlbedo, pbr.StoneNormal, 0.85f, new Vector2(2f, 2f)),
                Snow = CreateMaterial("Mat_SnowCap", litShader, new Color(0.95f, 0.98f, 1.0f), 0f, 0.32f),
                Rock = CreateMaterial("Mat_RiverRock", litShader, new Color(0.55f, 0.58f, 0.62f), 0f, 0.30f, pbr.StoneAlbedo, pbr.StoneNormal, 0.85f, Vector2.one),
                Bank = CreateMaterial("Mat_CanyonBank", litShader, new Color(0.68f, 0.52f, 0.38f), 0f, 0.15f, pbr.StoneAlbedo, pbr.StoneNormal, 0.85f, new Vector2(3f, 6f)),
                River = riverMat,
                WaterfallFoam = waterfallMat,
                Riverbed = riverbedMat,
                CloudSoft = CreateMaterial("Mat_CloudSoft", litShader, new Color(0.97f, 0.98f, 1.0f), 0f, 0.05f),
                Concrete = concreteMat,
                GateOrange = CreateMaterial("Mat_GateOrange", litShader, new Color(0.95f, 0.55f, 0.16f), 0.12f, 0.58f, pbr.MetalAlbedo, pbr.MetalNormal, 0.4f, Vector2.one),
                Wood = woodMat,
                Brass = brassMat,
                HydroCyan = hydroMat,
                VillageWall = CreateMaterial("Mat_VillageWall", litShader, new Color(0.95f, 0.89f, 0.72f), 0f, 0.18f, pbr.StoneAlbedo, pbr.StoneNormal, 0.45f, Vector2.one),
                VillageRoof = CreateMaterial("Mat_VillageRoof", litShader, new Color(0.74f, 0.27f, 0.21f), 0f, 0.28f, pbr.RoofTileAlbedo, pbr.RoofTileNormal, 0.85f, new Vector2(3f, 3f)),
                WindowGlow = windowMat,
                CoinGold = CreateMaterial("Mat_CoinGold", litShader, new Color(0.98f, 0.80f, 0.18f), 0.65f, 0.84f, pbr.MetalAlbedo, pbr.MetalNormal, 0.4f, Vector2.one),
                EmptyPad = CreateMaterial("Mat_EmptySlotPad", litShader, new Color(0.95f, 0.55f, 0.16f), 0.08f, 0.45f, pbr.StoneAlbedo, pbr.StoneNormal, 0.6f, Vector2.one),
                Particle = particleMat
            };
        }

        private static Material CreateWaterMaterial(
            string matName, Shader shader, DamKeeperPBRTextureFactory.PBRTextureSet pbr,
            Color shallow, Color deep, float flowSpeed, float flowIntensity, float foamIntensity, float edgeFoamWidth)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", shallow);
            if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", deep);
            if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", new Color(0.95f, 0.99f, 1.0f, 1.0f));
            if (mat.HasProperty("_SkyReflectColor")) mat.SetColor("_SkyReflectColor", new Color(0.62f, 0.86f, 1.0f, 1.0f));
            if (mat.HasProperty("_WaveNormalMap") && pbr.WaterNormal != null) mat.SetTexture("_WaveNormalMap", pbr.WaterNormal);
            if (mat.HasProperty("_FoamNoiseTex") && pbr.WaterFoamNoise != null) mat.SetTexture("_FoamNoiseTex", pbr.WaterFoamNoise);
            if (mat.HasProperty("_FlowSpeed")) mat.SetFloat("_FlowSpeed", flowSpeed);
            if (mat.HasProperty("_FlowIntensity")) mat.SetFloat("_FlowIntensity", flowIntensity);
            if (mat.HasProperty("_FoamIntensity")) mat.SetFloat("_FoamIntensity", foamIntensity);
            if (mat.HasProperty("_EdgeFoamWidth")) mat.SetFloat("_EdgeFoamWidth", edgeFoamWidth);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateMaterial(
            string matName, Shader shader, Color color, float metallic, float smoothness,
            Texture2D albedoMap = null, Texture2D normalMap = null, float bumpScale = 0.75f, Vector2? tiling = null)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            Vector2 uvScale = tiling ?? Vector2.one;
            if (albedoMap != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", albedoMap);
                mat.SetTextureScale("_BaseMap", uvScale);
            }
            if (normalMap != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", uvScale);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static EconomyConfigSO CreateEconomyConfig()
        {
            string path = DataDir + "/EconomyConfig.asset";
            EconomyConfigSO asset = LoadOrCreateSO<EconomyConfigSO>(path);
            asset.startingCoins = 20.0;
            asset.upgradeBaseCost = 30.0;
            asset.upgradeCostGrowth = 1.55;
            asset.upgradePowerStep = 0.25;
            asset.repairBaseCost = 25.0;
            asset.coinPickupValue = 5.0;
            asset.coinPickupSpawnInterval = 7f;
            asset.maxActiveCoinPickups = 3;
            asset.minOfflineSeconds = 5.0;
            asset.maxOfflineHours = 8.0;
            asset.offlineIncomeMultiplier = 1.0;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static WheelConfigSO CreateWheelConfig(
            string fileName, string displayName, Color tint, double payout,
            float minFlow, float optFlow, float maxSafe, float dmgRate)
        {
            string path = $"{WheelsDir}/{fileName}.asset";
            WheelConfigSO asset = LoadOrCreateSO<WheelConfigSO>(path);
            asset.wheelName = displayName;
            asset.accentColor = tint;
            asset.baseCoinsPerWaterUnit = payout;
            asset.minFlow = minFlow;
            asset.optimalFlow = optFlow;
            asset.maxSafeFlow = maxSafe;
            asset.degreesPerSecondPerFlow = 58f;
            asset.damagePercentPerExcessFlowPerSec = dmgRate;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static UpgradeDataSO[] CreateMetaUpgrades()
        {
            var u0 = CreateUpgradeSO("Upgrade_TurbinePower", MetaUpgradeType.TurbinePower, "Turbine Power",
                "Boosts all wheel income (+25%/lv) and evolves wheels: Timber -> Dam Turbine -> Hydro Station.", 50, 1.55, 0.25f, 8);
            var u1 = CreateUpgradeSO("Upgrade_DamReinforcement", MetaUpgradeType.DamReinforcement, "Dam Reinforcement",
                "Increases safe flow limit (+0.6 u/s per level) before wheels take flood damage.", 65, 1.60, 0.6f, 8);
            var u2 = CreateUpgradeSO("Upgrade_ReservoirCapacity", MetaUpgradeType.ReservoirCapacity, "Reservoir Tank",
                "Expands reservoir capacity (+15 u per level) for surviving long droughts.", 80, 1.55, 15f, 8);
            var u3 = CreateUpgradeSO("Upgrade_NightShift", MetaUpgradeType.NightShiftAutomation, "Night Shift Tech",
                "Increases offline earnings rate (+20% per level) based on your saved gate setup.", 70, 1.60, 0.20f, 8);
            return new[] { u0, u1, u2, u3 };
        }

        private static UpgradeDataSO CreateUpgradeSO(
            string fileName, MetaUpgradeType type, string title, string desc,
            double baseCost, double growth, float valuePerLevel, int maxLvl)
        {
            string path = $"{UpgradesDir}/{fileName}.asset";
            UpgradeDataSO asset = LoadOrCreateSO<UpgradeDataSO>(path);
            asset.upgradeType = type;
            asset.upgradeName = title;
            asset.description = desc;
            asset.baseCost = baseCost;
            asset.costGrowth = growth;
            asset.valuePerLevel = valuePerLevel;
            asset.maxLevel = maxLvl;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static StageConfigSO CreateStage1(WheelConfigSO wheelA, WheelConfigSO wheelB)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage1_MountainStream.asset");
            s.stageNumber = 1;
            s.stageName = "Mountain Stream";
            s.stageSubtitle = "TEACH: Buy wheels & drag the gate slider (~60/40) for peak output.";
            s.targetCoins = 500.0;
            s.clearBonusCoins = 120.0;
            s.timeLimitSeconds = 180f;
            s.stageUpgradeCostScale = 1.0f;
            s.starTargetSeconds = 130f;
            s.maxIdleSecondsForThreeStars = 15f;
            s.requireZeroDamageForThreeStars = false;
            s.requireReservoirNeverEmptyForThreeStars = false;
            s.baseSourceFlow = 5.0f;
            s.allowFloodDamage = false;
            s.hasReservoir = false;
            s.hasNightShift = false;
            s.forecastHorizonSeconds = 30f;
            s.weatherTimeline = new WeatherEventData[0];
            s.activeGateCount = 1;
            s.defaultPrimaryGateSplit = 0.88f; // Starts skewed so Wheel B stalls until player drags gate to ~60/40
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Wheel A", wheelConfig = wheelA, unlockCost = 10.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Wheel B", wheelConfig = wheelB, unlockCost = 20.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage2(WheelConfigSO wheelA, WheelConfigSO wheelB, WheelConfigSO wheelC)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage2_Village.asset");
            s.stageNumber = 2;
            s.stageName = "Village";
            s.stageSubtitle = "TEST: 3 wheels, sweet spots, and a Rain Surge. Avoid flood damage!";
            s.targetCoins = 950.0;
            s.clearBonusCoins = 280.0;
            s.timeLimitSeconds = 240f;
            s.stageUpgradeCostScale = 1.15f;
            s.starTargetSeconds = 175f;
            s.requireZeroDamageForThreeStars = true;
            s.requireReservoirNeverEmptyForThreeStars = false;
            s.baseSourceFlow = 8.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = false;
            s.hasNightShift = false;
            s.forecastHorizonSeconds = 30f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Rain Surge", phaseType = WeatherPhaseType.RainSurge, startTimeSeconds = 28f, durationSeconds = 18f, flowMultiplier = 1.30f }
            };
            s.activeGateCount = 2;
            s.defaultPrimaryGateSplit = 0.65f;   // Skewed so player must balance Gate 1 & Gate 2 before surge hits
            s.defaultSecondaryGateSplit = 0.20f; // Wheel B stalled until Gate 2 is balanced
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Wheel A", wheelConfig = wheelA, unlockCost = 10.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Wheel B", wheelConfig = wheelB, unlockCost = 20.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Wheel C", wheelConfig = wheelC, unlockCost = 35.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage3(WheelConfigSO wheelCanal, WheelConfigSO wheelB)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage3_CanalColony.asset");
            s.stageNumber = 3;
            s.stageName = "Canal Colony";
            s.stageSubtitle = "TEACH: Store water in the Reservoir before the Drought hits!";
            s.targetCoins = 4000.0;
            s.clearBonusCoins = 600.0;
            s.timeLimitSeconds = 240f;
            s.stageUpgradeCostScale = 3.0f;
            s.starTargetSeconds = 185f;
            s.requireZeroDamageForThreeStars = false;
            s.requireReservoirNeverEmptyForThreeStars = true;
            s.baseSourceFlow = 6.0f;
            s.allowFloodDamage = false;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 40f;
            s.reservoirChargeRate = 2.5f;
            s.reservoirReleaseRate = 3.5f;
            s.hasNightShift = false;
            s.forecastHorizonSeconds = 30f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Drought", phaseType = WeatherPhaseType.Drought, startTimeSeconds = 22f, durationSeconds = 25f, flowMultiplier = 0.35f }
            };
            s.activeGateCount = 1;
            s.defaultPrimaryGateSplit = 0.14f; // Starts starving Canal A until player balances gate!
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Canal A", wheelConfig = wheelCanal, unlockCost = 40.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Canal B", wheelConfig = wheelB, unlockCost = 70.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage4(WheelConfigSO wheelCanal, WheelConfigSO wheelC, WheelConfigSO wheelSawmill)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage4_MonsoonPlains.asset");
            s.stageNumber = 4;
            s.stageName = "Monsoon Plains";
            s.stageSubtitle = "TEST: 4 wheels (Sawmill narrow sweet spot) under Rain & Drought cycles.";
            s.targetCoins = 10000.0;
            s.clearBonusCoins = 1400.0;
            s.timeLimitSeconds = 300f;
            s.stageUpgradeCostScale = 5.0f;
            s.starTargetSeconds = 230f;
            s.requireZeroDamageForThreeStars = true;
            s.requireReservoirNeverEmptyForThreeStars = false;
            s.baseSourceFlow = 10.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 45f;
            s.reservoirChargeRate = 3.0f;
            s.reservoirReleaseRate = 4.5f;
            s.hasNightShift = false;
            s.forecastHorizonSeconds = 30f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Rain Surge", phaseType = WeatherPhaseType.RainSurge, startTimeSeconds = 22f, durationSeconds = 18f, flowMultiplier = 1.40f },
                new WeatherEventData { label = "Drought", phaseType = WeatherPhaseType.Drought, startTimeSeconds = 52f, durationSeconds = 20f, flowMultiplier = 0.35f },
                new WeatherEventData { label = "Monsoon Burst", phaseType = WeatherPhaseType.RainSurge, startTimeSeconds = 88f, durationSeconds = 18f, flowMultiplier = 1.42f }
            };
            s.activeGateCount = 3;
            s.defaultPrimaryGateSplit = 0.78f;
            s.defaultSecondaryGateSplit = 0.18f;
            s.defaultTertiaryGateSplit = 0.82f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Plains A", wheelConfig = wheelCanal, unlockCost = 60.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Plains B", wheelConfig = wheelC, unlockCost = 90.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Plains C", wheelConfig = wheelCanal, unlockCost = 120.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Sawmill D", wheelConfig = wheelSawmill, unlockCost = 150.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage5(WheelConfigSO wheelDelta, WheelConfigSO wheelSawmill)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage5_IndusDelta.asset");
            s.stageNumber = 5;
            s.stageName = "Indus Delta (Boss)";
            s.stageSubtitle = "TWIST: Night Shift locks gates (2m fast-fwd), then survive the Great Flood!";
            s.targetCoins = 25000.0;
            s.clearBonusCoins = 3500.0;
            s.timeLimitSeconds = 420f;
            s.stageUpgradeCostScale = 10.0f;
            s.starTargetSeconds = 320f;
            s.requireZeroDamageForThreeStars = true;
            s.requireReservoirNeverEmptyForThreeStars = false;
            s.baseSourceFlow = 12.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 55f;
            s.reservoirChargeRate = 3.5f;
            s.reservoirReleaseRate = 5.5f;
            s.hasNightShift = true;
            s.nightShiftStartSeconds = 45f;
            s.nightShiftRealDurationSeconds = 10f;
            s.nightShiftSimMultiplier = 12f;
            s.forecastHorizonSeconds = 15f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Dry Spell", phaseType = WeatherPhaseType.Drought, startTimeSeconds = 20f, durationSeconds = 16f, flowMultiplier = 0.40f },
                new WeatherEventData { label = "GREAT FLOOD", phaseType = WeatherPhaseType.GreatFlood, startTimeSeconds = 175f, durationSeconds = 25f, flowMultiplier = 1.75f }
            };
            s.activeGateCount = 3;
            s.defaultPrimaryGateSplit = 0.22f;
            s.defaultSecondaryGateSplit = 0.82f;
            s.defaultTertiaryGateSplit = 0.18f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Delta A", wheelConfig = wheelDelta, unlockCost = 100.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Delta B", wheelConfig = wheelDelta, unlockCost = 160.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Delta C", wheelConfig = wheelDelta, unlockCost = 220.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Sawmill D", wheelConfig = wheelSawmill, unlockCost = 280.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage6(WheelConfigSO wheelA, WheelConfigSO wheelB)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage6_CedarGorge.asset");
            s.stageNumber = 6;
            s.stageName = "Cedar Gorge";
            s.stageSubtitle = "TEACH (Rest Beat): Tap drifting Debris Logs before they smash your wheels!";
            s.targetCoins = 28000.0;
            s.clearBonusCoins = 4200.0;
            s.timeLimitSeconds = 260f;
            s.stageUpgradeCostScale = 10.0f;
            s.starTargetSeconds = 185f;
            s.requireZeroDamageForThreeStars = true;
            s.baseSourceFlow = 8.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 50f;
            s.reservoirChargeRate = 3.0f;
            s.reservoirReleaseRate = 4.5f;
            s.hasDebrisLogs = true;
            s.debrisSpawnInterval = 9f;
            s.maxActiveDebrisLogs = 2;
            s.forecastHorizonSeconds = 30f;
            s.weatherTimeline = new WeatherEventData[0];
            s.activeGateCount = 1;
            s.defaultPrimaryGateSplit = 0.78f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Gorge A", wheelConfig = wheelA, unlockCost = 140.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Gorge B", wheelConfig = wheelB, unlockCost = 200.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage7(WheelConfigSO wheelDelta, WheelConfigSO wheelCanal, WheelConfigSO wheelSawmill)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage7_TerraceAqueducts.asset");
            s.stageNumber = 7;
            s.stageName = "Terrace Aqueducts";
            s.stageSubtitle = "TEST: Debris Logs + Rain Surge across 3 gates and 4 aqueduct wheels.";
            s.targetCoins = 42000.0;
            s.clearBonusCoins = 6000.0;
            s.timeLimitSeconds = 300f;
            s.stageUpgradeCostScale = 12.0f;
            s.starTargetSeconds = 230f;
            s.requireZeroDamageForThreeStars = true;
            s.baseSourceFlow = 11.5f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 55f;
            s.reservoirChargeRate = 3.5f;
            s.reservoirReleaseRate = 5.0f;
            s.hasDebrisLogs = true;
            s.debrisSpawnInterval = 8f;
            s.maxActiveDebrisLogs = 3;
            s.forecastHorizonSeconds = 25f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Rain Surge", phaseType = WeatherPhaseType.RainSurge, startTimeSeconds = 30f, durationSeconds = 18f, flowMultiplier = 1.35f },
                new WeatherEventData { label = "Rain Surge", phaseType = WeatherPhaseType.RainSurge, startTimeSeconds = 85f, durationSeconds = 18f, flowMultiplier = 1.38f }
            };
            s.activeGateCount = 3;
            s.defaultPrimaryGateSplit = 0.72f;
            s.defaultSecondaryGateSplit = 0.24f;
            s.defaultTertiaryGateSplit = 0.76f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Terrace A", wheelConfig = wheelDelta, unlockCost = 180.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Terrace B", wheelConfig = wheelCanal, unlockCost = 240.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Terrace C", wheelConfig = wheelDelta, unlockCost = 300.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Sawmill D", wheelConfig = wheelSawmill, unlockCost = 360.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage8(WheelConfigSO wheelSawmill, WheelConfigSO wheelDelta)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage8_SiltBasin.asset");
            s.stageNumber = 8;
            s.stageName = "Silt Basin";
            s.stageSubtitle = "TEST: Twin narrow-range Sawmills + Drought + Debris Logs!";
            s.targetCoins = 60000.0;
            s.clearBonusCoins = 8500.0;
            s.timeLimitSeconds = 320f;
            s.stageUpgradeCostScale = 14.0f;
            s.starTargetSeconds = 245f;
            s.requireZeroDamageForThreeStars = true;
            s.baseSourceFlow = 12.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 60f;
            s.reservoirChargeRate = 3.5f;
            s.reservoirReleaseRate = 5.5f;
            s.hasDebrisLogs = true;
            s.debrisSpawnInterval = 7.5f;
            s.maxActiveDebrisLogs = 3;
            s.forecastHorizonSeconds = 22f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Drought", phaseType = WeatherPhaseType.Drought, startTimeSeconds = 35f, durationSeconds = 20f, flowMultiplier = 0.38f },
                new WeatherEventData { label = "Flash Surge", phaseType = WeatherPhaseType.RainSurge, startTimeSeconds = 95f, durationSeconds = 18f, flowMultiplier = 1.40f }
            };
            s.activeGateCount = 3;
            s.defaultPrimaryGateSplit = 0.28f;
            s.defaultSecondaryGateSplit = 0.76f;
            s.defaultTertiaryGateSplit = 0.24f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Basin A", wheelConfig = wheelDelta, unlockCost = 220.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Basin B", wheelConfig = wheelSawmill, unlockCost = 300.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Basin C", wheelConfig = wheelDelta, unlockCost = 380.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Sawmill D", wheelConfig = wheelSawmill, unlockCost = 440.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage9(WheelConfigSO wheelA, WheelConfigSO wheelDelta)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage9_GlacierHeadwaters.asset");
            s.stageNumber = 9;
            s.stageName = "Glacier Headwaters";
            s.stageSubtitle = "REST BEAT: High-yield Glacier turbines before the Final Dam Boss!";
            s.targetCoins = 75000.0;
            s.clearBonusCoins = 12000.0;
            s.timeLimitSeconds = 300f;
            s.stageUpgradeCostScale = 16.0f;
            s.starTargetSeconds = 235f;
            s.requireReservoirNeverEmptyForThreeStars = true;
            s.baseSourceFlow = 12.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 65f;
            s.reservoirChargeRate = 4.0f;
            s.reservoirReleaseRate = 6.0f;
            s.hasDebrisLogs = true;
            s.debrisSpawnInterval = 10f;
            s.maxActiveDebrisLogs = 2;
            s.forecastHorizonSeconds = 25f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Freeze Drought", phaseType = WeatherPhaseType.Drought, startTimeSeconds = 40f, durationSeconds = 20f, flowMultiplier = 0.45f }
            };
            s.activeGateCount = 2;
            s.defaultPrimaryGateSplit = 0.72f;
            s.defaultSecondaryGateSplit = 0.24f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Glacier A", wheelConfig = wheelDelta, unlockCost = 260.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Glacier B", wheelConfig = wheelDelta, unlockCost = 360.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Glacier C", wheelConfig = wheelA, unlockCost = 460.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static StageConfigSO CreateStage10(WheelConfigSO wheelDelta, WheelConfigSO wheelSawmill)
        {
            StageConfigSO s = LoadOrCreateSO<StageConfigSO>(StagesDir + "/Stage10_MegaDamFinale.asset");
            s.stageNumber = 10;
            s.stageName = "Mega Dam Finale (Boss)";
            s.stageSubtitle = "FINAL BOSS: Debris Logs + Drought + Night Shift + Mega Flood!";
            s.targetCoins = 125000.0;
            s.clearBonusCoins = 25000.0;
            s.timeLimitSeconds = 450f;
            s.stageUpgradeCostScale = 18.0f;
            s.starTargetSeconds = 350f;
            s.requireZeroDamageForThreeStars = true;
            s.baseSourceFlow = 13.0f;
            s.allowFloodDamage = true;
            s.hasReservoir = true;
            s.baseReservoirCapacity = 70f;
            s.reservoirChargeRate = 4.0f;
            s.reservoirReleaseRate = 6.5f;
            s.hasDebrisLogs = true;
            s.debrisSpawnInterval = 7.5f;
            s.maxActiveDebrisLogs = 3;
            s.hasNightShift = true;
            s.nightShiftStartSeconds = 50f;
            s.nightShiftRealDurationSeconds = 10f;
            s.nightShiftSimMultiplier = 12f;
            s.forecastHorizonSeconds = 15f;
            s.weatherTimeline = new[]
            {
                new WeatherEventData { label = "Dry Spell", phaseType = WeatherPhaseType.Drought, startTimeSeconds = 22f, durationSeconds = 16f, flowMultiplier = 0.40f },
                new WeatherEventData { label = "MEGA FLOOD", phaseType = WeatherPhaseType.GreatFlood, startTimeSeconds = 185f, durationSeconds = 25f, flowMultiplier = 1.65f }
            };
            s.activeGateCount = 3;
            s.defaultPrimaryGateSplit = 0.20f;
            s.defaultSecondaryGateSplit = 0.84f;
            s.defaultTertiaryGateSplit = 0.18f;
            s.wheelSlots = new[]
            {
                new StageWheelSlotData { slotLabel = "Apex A", wheelConfig = wheelDelta, unlockCost = 320.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Apex B", wheelConfig = wheelDelta, unlockCost = 420.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Apex C", wheelConfig = wheelDelta, unlockCost = 520.0, startEmpty = true },
                new StageWheelSlotData { slotLabel = "Sawmill D", wheelConfig = wheelSawmill, unlockCost = 620.0, startEmpty = true }
            };
            EditorUtility.SetDirty(s);
            return s;
        }

        private static T LoadOrCreateSO<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void BuildScene(
            MaterialSet mats,
            DamKeeperAssetFactory.AssetBundle assets,
            Sprite uiWhiteSprite,
            EconomyConfigSO economy,
            StageConfigSO[] stages,
            UpgradeDataSO[] metaUpgrades)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.87f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.72f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.36f, 0.28f);
            RenderSettings.skybox = CreateOrLoadSkyboxMaterial();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.64f, 0.84f, 0.96f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 78f;

            GameObject lightObj = new GameObject("Directional Light");
            Light sun = lightObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.55f;
            sun.color = new Color(1.0f, 0.95f, 0.84f);
            sun.shadows = LightShadows.Soft;
            sun.shadowNormalBias = 0.4f;
            lightObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.58f, 0.83f, 0.98f);
            cam.fieldOfView = 52f;
            cam.allowHDR = true;
            camObj.transform.position = new Vector3(0.0f, 25.5f, -15.2f);
            camObj.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CinemachineBrain>();
            camObj.AddComponent<DamKeeper.Core.PortraitWindowEnforcer>();

            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camData.requiresDepthOption = CameraOverrideOption.On;
            camData.requiresColorOption = CameraOverrideOption.On;

            // Global URP Post-Processing (ACES Tonemapping, Bloom, Color Grading, Subtle Vignette)
            GameObject volObj = new GameObject("GlobalPostProcessVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = CreateOrLoadPostProcessProfile();

            // Cinemachine Virtual Camera + Impulse Listener (Week 9 Camera Requirement)
            GameObject vcamObj = new GameObject("CM_ValleyCam");
            vcamObj.transform.position = camObj.transform.position;
            vcamObj.transform.rotation = camObj.transform.rotation;
            CinemachineVirtualCamera vcam = vcamObj.AddComponent<CinemachineVirtualCamera>();
            vcam.m_Lens.FieldOfView = 52f;
            vcam.Priority = 10;
            vcamObj.AddComponent<CinemachineImpulseListener>();

            BuildEnvironment(mats, assets);

            // River System + 3 Gates + Reservoir + 4 Evolvable Wheel Slots
            GameObject riverRoot = new GameObject("RiverSystem");
            RiverGraphManager graph = riverRoot.AddComponent<RiverGraphManager>();

            RiverBranchVisual upstream = CreateRiverSegment("River_Upstream", riverRoot.transform,
                new Vector3(0f, 0.168f, 7.6f), new Vector3(1.55f, 1f, 5.4f), Quaternion.identity, mats, assets);

            ReservoirSystem reservoir = CreateReservoirBasin(riverRoot.transform, new Vector3(-3.8f, 0.1f, 7.0f), mats);

            DamGate gate1 = CreateDamGate("Gate_1_Primary", riverRoot.transform, new Vector3(0f, 0.35f, 4.6f), mats, assets, isMainDam: true);

            RiverBranchVisual leftIn = CreateRiverSegment("River_Left_In", riverRoot.transform,
                new Vector3(-1.65f, 0.162f, 2.5f), new Vector3(1.15f, 1f, 4.8f), Quaternion.Euler(0f, 38f, 0f), mats, assets);
            RiverBranchVisual leftBed = CreateRiverSegment("River_Left_WheelBed", riverRoot.transform,
                new Vector3(-3.2f, 0.165f, -1.0f), new Vector3(1.15f, 1f, 3.6f), Quaternion.identity, mats, assets);
            RiverBranchVisual leftRejoin = CreateRiverSegment("River_Left_Rejoin", riverRoot.transform,
                new Vector3(-1.65f, 0.160f, -4.4f), new Vector3(1.15f, 1f, 4.8f), Quaternion.Euler(0f, -38f, 0f), mats, assets);

            RiverBranchVisual rightIn = CreateRiverSegment("River_Right_In", riverRoot.transform,
                new Vector3(1.35f, 0.162f, 2.9f), new Vector3(1.15f, 1f, 3.8f), Quaternion.Euler(0f, -36f, 0f), mats, assets);
            RiverBranchVisual rightBed = CreateRiverSegment("River_Right_MidBed", riverRoot.transform,
                new Vector3(2.4f, 0.165f, -1.0f), new Vector3(1.15f, 1f, 4.8f), Quaternion.identity, mats, assets);
            RiverBranchVisual rightRejoin = CreateRiverSegment("River_Right_Rejoin", riverRoot.transform,
                new Vector3(1.25f, 0.160f, -4.5f), new Vector3(1.15f, 1f, 4.3f), Quaternion.Euler(0f, 34f, 0f), mats, assets);

            GameObject secondaryGroup = new GameObject("SecondaryBranchGroup");
            secondaryGroup.transform.SetParent(riverRoot.transform, false);
            DamGate gate2 = CreateDamGate("Gate_2_Secondary", secondaryGroup.transform, new Vector3(2.55f, 0.35f, 1.55f), mats, assets, isMainDam: false);
            RiverBranchVisual g2Left = CreateRiverSegment("River_G2_Left", secondaryGroup.transform,
                new Vector3(2.4f, 0.172f, 0.3f), new Vector3(0.95f, 1f, 2.4f), Quaternion.Euler(0f, 6f, 0f), mats, assets);
            RiverBranchVisual g2Right = CreateRiverSegment("River_G2_Right", secondaryGroup.transform,
                new Vector3(3.75f, 0.172f, 0.45f), new Vector3(0.95f, 1f, 3.3f), Quaternion.Euler(0f, -44f, 0f), mats, assets);
            RiverBranchVisual farRightBed = CreateRiverSegment("River_FarRight_Bed", secondaryGroup.transform,
                new Vector3(4.8f, 0.165f, -1.3f), new Vector3(1.0f, 1f, 3.2f), Quaternion.identity, mats, assets);
            RiverBranchVisual farRightRejoin = CreateRiverSegment("River_FarRight_Rejoin", secondaryGroup.transform,
                new Vector3(3.2f, 0.158f, -4.2f), new Vector3(1.0f, 1f, 4.9f), Quaternion.Euler(0f, 48f, 0f), mats, assets);

            GameObject tertiaryGroup = new GameObject("TertiaryBranchGroup");
            tertiaryGroup.transform.SetParent(riverRoot.transform, false);
            DamGate gate3 = CreateDamGate("Gate_3_Tertiary", tertiaryGroup.transform, new Vector3(-2.75f, 0.35f, 1.55f), mats, assets, isMainDam: false);
            RiverBranchVisual g3Left = CreateRiverSegment("River_G3_Left", tertiaryGroup.transform,
                new Vector3(-3.0f, 0.172f, 0.3f), new Vector3(0.95f, 1f, 2.4f), Quaternion.Euler(0f, -8f, 0f), mats, assets);
            RiverBranchVisual g3Right = CreateRiverSegment("River_G3_Right", tertiaryGroup.transform,
                new Vector3(-4.15f, 0.172f, 0.45f), new Vector3(0.95f, 1f, 3.3f), Quaternion.Euler(0f, 44f, 0f), mats, assets);
            RiverBranchVisual farLeftBed = CreateRiverSegment("River_FarLeft_Bed", tertiaryGroup.transform,
                new Vector3(-5.1f, 0.165f, -1.3f), new Vector3(1.0f, 1f, 3.2f), Quaternion.identity, mats, assets);
            RiverBranchVisual farLeftRejoin = CreateRiverSegment("River_FarLeft_Rejoin", tertiaryGroup.transform,
                new Vector3(-3.4f, 0.158f, -4.2f), new Vector3(1.0f, 1f, 4.9f), Quaternion.Euler(0f, -48f, 0f), mats, assets);

            RiverBranchVisual villageChannel = CreateRiverSegment("River_VillageOut", riverRoot.transform,
                new Vector3(0f, 0.168f, -7.8f), new Vector3(1.65f, 1f, 4.2f), Quaternion.identity, mats, assets);

            // Smooth circular water junction pools at key river splits & bends (wired to downstream flow!)
            Vector3[] poolPositions =
            {
                new Vector3(0.0f, 0.163f, 4.1f),
                new Vector3(-3.2f, 0.163f, 0.9f),
                new Vector3(2.4f, 0.163f, 1.0f),
                new Vector3(-3.2f, 0.161f, -2.7f),
                new Vector3(2.4f, 0.161f, -2.7f),
                new Vector3(0.0f, 0.163f, -6.0f)
            };
            float[] poolRadii = { 2.0f, 1.55f, 1.55f, 1.55f, 1.55f, 2.15f };
            RiverBranchVisual[] pools = new RiverBranchVisual[poolPositions.Length];
            for (int i = 0; i < poolPositions.Length; i++)
            {
                pools[i] = CreateWaterJunctionPool($"RiverPool_{i + 1}", riverRoot.transform, poolPositions[i], poolRadii[i], mats, assets);
            }

            // Warm golden accent point lights at main dam bridge & village square
            CreateAccentPointLight("DamWarmLight", riverRoot.transform, new Vector3(0f, 2.2f, 4.4f), new Color(1.0f, 0.80f, 0.45f), 2.0f, 6.0f);
            CreateAccentPointLight("VillageWarmLight", riverRoot.transform, new Vector3(0f, 2.1f, -7.8f), new Color(1.0f, 0.78f, 0.42f), 2.2f, 7.0f);

            gate1.Configure("Main Gate", gate1.transform.Find("DividerPaddle"), leftIn, rightIn);
            gate2.Configure("East Gate", gate2.transform.Find("DividerPaddle"), g2Left, g2Right);
            gate3.Configure("West Gate", gate3.transform.Find("DividerPaddle"), g3Left, g3Right);

            WheelSlot slotA = CreateWheelSlot("WheelSlot_A", riverRoot.transform, new Vector3(-3.2f, 0.4f, -1.0f), mats, assets);
            WheelSlot slotB = CreateWheelSlot("WheelSlot_B", riverRoot.transform, new Vector3(2.4f, 0.4f, -1.1f), mats, assets);
            WheelSlot slotC = CreateWheelSlot("WheelSlot_C", riverRoot.transform, new Vector3(4.8f, 0.4f, -1.3f), mats, assets);
            WheelSlot slotD = CreateWheelSlot("WheelSlot_D", riverRoot.transform, new Vector3(-5.1f, 0.4f, -1.3f), mats, assets);

            graph.Configure(
                upstream, villageChannel, gate1, gate2, gate3, secondaryGroup, tertiaryGroup,
                new[] { slotA, slotB, slotC, slotD },
                slotAChain: new[] { leftBed, leftRejoin, pools[1], pools[3] },
                slotBChain: new[] { rightBed, rightRejoin, pools[2], pools[4] },
                slotCChain: new[] { farRightBed, farRightRejoin },
                slotDChain: new[] { farLeftBed, farLeftRejoin });

            Transform[] coinPoints = new Transform[4];
            Vector3[] coinCoords =
            {
                new Vector3(-1.4f, 0.55f, 6.2f),
                new Vector3(1.5f, 0.55f, 5.9f),
                new Vector3(-1.6f, 0.55f, -1.5f),
                new Vector3(0.1f, 0.55f, -2.6f)
            };
            GameObject coinAnchorsRoot = new GameObject("CoinSpawnPoints");
            for (int i = 0; i < coinCoords.Length; i++)
            {
                GameObject pt = new GameObject("CoinAnchor_" + (i + 1));
                pt.transform.SetParent(coinAnchorsRoot.transform, false);
                pt.transform.position = coinCoords[i];
                coinPoints[i] = pt.transform;
            }

            GameObject managersRoot = new GameObject("GameManagers");
            GameManager gm = managersRoot.AddComponent<GameManager>();
            CoinPickupSpawner spawner = managersRoot.AddComponent<CoinPickupSpawner>();
            DebrisSpawner debrisSpawner = managersRoot.AddComponent<DebrisSpawner>();
            OfflineEarningsManager offline = managersRoot.AddComponent<OfflineEarningsManager>();
            DailyChallengeManager dailyChallenge = managersRoot.AddComponent<DailyChallengeManager>();
            FeedbackManager feedback = managersRoot.AddComponent<FeedbackManager>();
            WeatherAtmosphereController atmosphere = managersRoot.AddComponent<WeatherAtmosphereController>();
            CinemachineImpulseSource impulseSource = managersRoot.AddComponent<CinemachineImpulseSource>();
            AudioManager audioMgr = managersRoot.AddComponent<AudioManager>();

            ParticleSystem rainFX = CreateRainParticleSystem(managersRoot.transform, mats.Particle);
            atmosphere.Configure(gm, cam, sun, rainFX);

            AudioSource musicSource = managersRoot.AddComponent<AudioSource>();
            AudioSource sfxSource = managersRoot.AddComponent<AudioSource>();
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            AudioMixerGroup musicGroup = null;
            AudioMixerGroup sfxGroup = null;
            if (mixer != null)
            {
                var mGroups = mixer.FindMatchingGroups("Music");
                var sGroups = mixer.FindMatchingGroups("SFX");
                if (mGroups.Length > 0) musicGroup = mGroups[0];
                if (sGroups.Length > 0) sfxGroup = sGroups[0];
            }
            audioMgr.Configure(mixer, musicGroup, sfxGroup, musicSource, sfxSource);

            ParticleSystem globalBurst = CreateBurstParticleSystem(managersRoot.transform, mats.Particle);

            spawner.Configure(gm, economy, cam, coinPoints, mats.CoinGold);
            debrisSpawner.Configure(gm, mats.Wood, LoadKenney("Nature/log.fbx"));
            offline.Configure(economy);
            gm.Configure(economy, stages, metaUpgrades, graph, reservoir, spawner, offline, bootToMenu: true, debris: debrisSpawner, daily: dailyChallenge);

            GameObject eventSysObj = new GameObject("EventSystem");
            eventSysObj.AddComponent<EventSystem>();
            eventSysObj.AddComponent<InputSystemUIInputModule>();

            BuildHUDCanvas(gm, feedback, impulseSource, cam, globalBurst, uiWhiteSprite, assets);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static ReservoirSystem CreateReservoirBasin(Transform parent, Vector3 pos, MaterialSet mats)
        {
            GameObject root = new GameObject("ReservoirBasin");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            CreateBlock("Wall_Back", root.transform, new Vector3(0f, 0.72f, 1.38f), new Vector3(2.75f, 1.44f, 0.24f), mats.Concrete);
            CreateBlock("Wall_Front", root.transform, new Vector3(0f, 0.72f, -1.38f), new Vector3(2.75f, 1.44f, 0.24f), mats.Concrete);
            CreateBlock("Wall_Left", root.transform, new Vector3(-1.28f, 0.72f, 0f), new Vector3(0.24f, 1.44f, 2.75f), mats.Concrete);
            CreateBlock("Wall_Right", root.transform, new Vector3(1.28f, 0.72f, 0f), new Vector3(0.24f, 1.44f, 2.75f), mats.Concrete);

            // Kenney stone corner pillars and lanterns framing the reservoir basin
            Vector3[] corners =
            {
                new Vector3(-1.35f, 0f, -1.35f), new Vector3(1.35f, 0f, -1.35f),
                new Vector3(-1.35f, 0f, 1.35f), new Vector3(1.35f, 0f, 1.35f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                SpawnKenney("Town/pillarStone.fbx", root.transform, corners[i], Quaternion.identity, new Vector3(1.45f, 1.75f, 1.45f));
            }
            SpawnKenney("Town/lantern.fbx", root.transform, new Vector3(1.35f, 1.72f, -1.35f), Quaternion.identity, Vector3.one * 1.15f);

            GameObject basinFloor = CreateBlock("BasinFloor", root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(2.42f, 0.08f, 2.58f), mats.Riverbed);
            Object.DestroyImmediate(basinFloor.GetComponent<BoxCollider>());

            GameObject waterFill = CreateBlock("ReservoirWaterFill", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(2.35f, 1.0f, 2.5f), mats.River);
            Object.DestroyImmediate(waterFill.GetComponent<BoxCollider>());

            ReservoirSystem res = root.AddComponent<ReservoirSystem>();
            res.ConfigureVisuals(root, waterFill.transform);
            return res;
        }

        private static Material CreateOrLoadSkyboxMaterial()
        {
            string path = $"{MaterialsDir}/Mat_ValleySkybox.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader skyShader = Shader.Find("DamKeeper/GradientSky") ?? Shader.Find("Skybox/Procedural");
            if (skyShader == null) return null;

            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = skyShader;
            }

            if (mat.HasProperty("_TopColor")) mat.SetColor("_TopColor", new Color(0.22f, 0.56f, 0.88f));
            if (mat.HasProperty("_HorizonColor")) mat.SetColor("_HorizonColor", new Color(0.68f, 0.87f, 0.98f));
            if (mat.HasProperty("_LowerColor")) mat.SetColor("_LowerColor", new Color(0.52f, 0.76f, 0.92f));
            if (mat.HasProperty("_SunGlowColor")) mat.SetColor("_SunGlowColor", new Color(1.0f, 0.95f, 0.82f));
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static RiverBranchVisual CreateWaterJunctionPool(
            string name, Transform parent, Vector3 pos, float diameter, MaterialSet mats, DamKeeperAssetFactory.AssetBundle assets)
        {
            GameObject bed = new GameObject(name + "_Bed", typeof(MeshFilter), typeof(MeshRenderer));
            bed.transform.SetParent(parent, false);
            bed.transform.localPosition = new Vector3(pos.x, 0.025f, pos.z);
            bed.transform.localScale = new Vector3(diameter * 1.12f, 1f, diameter * 1.12f);
            bed.GetComponent<MeshFilter>().sharedMesh = assets.WaterDiscMesh;
            bed.GetComponent<MeshRenderer>().sharedMaterial = mats.Riverbed;

            GameObject water = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            water.transform.SetParent(parent, false);
            water.transform.localPosition = pos;
            water.transform.localScale = new Vector3(diameter, 1f, diameter);
            water.GetComponent<MeshFilter>().sharedMesh = assets.WaterDiscMesh;
            Renderer r = water.GetComponent<Renderer>();
            r.sharedMaterial = mats.River;
            r.shadowCastingMode = ShadowCastingMode.Off;

            RiverBranchVisual vis = water.AddComponent<RiverBranchVisual>();
            vis.Configure(r, null, junctionPool: true);
            return vis;
        }

        private static void CreateAccentPointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static VolumeProfile CreateOrLoadPostProcessProfile()
        {
            CreateFolderIfMissing("Assets", "Settings");
            string path = "Assets/Settings/DamKeeperVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (sub != null && sub != profile) Object.DestroyImmediate(sub, true);
            }
            profile.components.Clear();

            Tonemapping tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            AssetDatabase.AddObjectToAsset(tm, profile);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.18f);
            bloom.scatter.Override(0.45f);
            bloom.clamp.Override(3.5f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.10f);
            ca.contrast.Override(10f);
            ca.saturation.Override(12f);
            AssetDatabase.AddObjectToAsset(ca, profile);

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.40f);
            AssetDatabase.AddObjectToAsset(vig, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static GameObject LoadKenney(string relPath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Kenney/{relPath}");
        }

        private static GameObject SpawnKenney(
            string relPath, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, bool stripColliders = true, Material overrideMat = null)
        {
            GameObject prefab = LoadKenney(relPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[DamKeeperSceneBuilder] Missing Kenney model: Assets/Models/Kenney/{relPath}");
                return null;
            }
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
            inst.transform.localScale = scale;

            if (stripColliders)
            {
                foreach (Collider col in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);
            }

            if (overrideMat != null)
            {
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    int count = Mathf.Max(1, r.sharedMaterials.Length);
                    Material[] matsArr = new Material[count];
                    for (int i = 0; i < count; i++) matsArr[i] = overrideMat;
                    r.sharedMaterials = matsArr;
                }
            }
            return inst;
        }

        private static GameObject CreateKenneyCottage(string name, Transform parent, Vector3 pos, Quaternion rot, float scale, bool usePointRoof)
        {
            GameObject house = new GameObject(name);
            house.transform.SetParent(parent, false);
            house.transform.localPosition = pos;
            house.transform.localRotation = rot;
            house.transform.localScale = Vector3.one * scale;

            // Kenney Fantasy Town walls sit at x = -0.45 facing -X; rotating 0/90/180/270 forms a 1x1x1 cottage
            SpawnKenney("Town/wallDoor.fbx", house.transform, Vector3.zero, Quaternion.Euler(0f, 270f, 0f), Vector3.one);
            SpawnKenney("Town/wallWindowGlass.fbx", house.transform, Vector3.zero, Quaternion.Euler(0f, 0f, 0f), Vector3.one);
            SpawnKenney("Town/wallWindowGlass.fbx", house.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            SpawnKenney("Town/wall.fbx", house.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);

            string roofPath = usePointRoof ? "Town/roofPoint.fbx" : "Town/roofHighGable.fbx";
            SpawnKenney(roofPath, house.transform, new Vector3(0f, 0.98f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnKenney("Town/chimney.fbx", house.transform, new Vector3(0.28f, 1.38f, 0.22f), Quaternion.identity, Vector3.one * 0.95f);
            SpawnKenney("Town/lantern.fbx", house.transform, new Vector3(-0.32f, 0.65f, -0.58f), Quaternion.identity, Vector3.one * 0.85f);
            return house;
        }

        private static void BuildEnvironment(MaterialSet mats, DamKeeperAssetFactory.AssetBundle assets)
        {
            GameObject env = new GameObject("Environment");

            // Sculpted 3D valley terrain (flat playable basin with undulating hills & alpine foothills)
            GameObject ground = new GameObject("ValleyTerrain", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            ground.transform.SetParent(env.transform, false);
            ground.transform.position = Vector3.zero;
            ground.GetComponent<MeshFilter>().sharedMesh = assets.ValleyTerrainMesh;
            ground.GetComponent<MeshRenderer>().sharedMaterial = mats.Grass;
            ground.GetComponent<MeshCollider>().sharedMesh = assets.ValleyTerrainMesh;

            // Sculpted Kenney alpine mountain range at top horizon (snow blended organically via DamKeeper/TriplanarPBR!)
            SpawnKenney("Nature/rock_tallA.fbx", env.transform, new Vector3(-6.2f, -0.1f, 11.4f), Quaternion.Euler(0f, 22f, 0f), new Vector3(4.8f, 5.4f, 4.4f));
            SpawnKenney("Nature/rock_tallB.fbx", env.transform, new Vector3(-2.5f, -0.1f, 12.1f), Quaternion.Euler(0f, -15f, 0f), new Vector3(5.4f, 6.4f, 4.8f));
            SpawnKenney("Nature/rock_tallB.fbx", env.transform, new Vector3(1.9f, -0.1f, 11.9f), Quaternion.Euler(0f, 145f, 0f), new Vector3(5.2f, 6.0f, 4.6f));
            SpawnKenney("Nature/rock_tallA.fbx", env.transform, new Vector3(6.0f, -0.1f, 11.2f), Quaternion.Euler(0f, -28f, 0f), new Vector3(4.6f, 5.2f, 4.4f));
            SpawnKenney("Nature/cliff_large_rock.fbx", env.transform, new Vector3(-8.8f, 0.2f, 10.6f), Quaternion.Euler(0f, 40f, 0f), new Vector3(4.5f, 4.6f, 4.5f));
            SpawnKenney("Nature/cliff_large_rock.fbx", env.transform, new Vector3(8.6f, 0.2f, 10.5f), Quaternion.Euler(0f, -40f, 0f), new Vector3(4.5f, 4.6f, 4.5f));

            // Charming Kenney Fantasy Town village cottages at bottom
            CreateKenneyCottage("VillageCottage_1", env.transform, new Vector3(-3.0f, 0f, -7.8f), Quaternion.Euler(0f, 18f, 0f), 1.55f, false);
            CreateKenneyCottage("VillageCottage_2", env.transform, new Vector3(-4.9f, 0f, -9.4f), Quaternion.Euler(0f, -12f, 0f), 1.40f, true);
            CreateKenneyCottage("VillageCottage_3", env.transform, new Vector3(3.0f, 0f, -7.6f), Quaternion.Euler(0f, -20f, 0f), 1.55f, false);
            CreateKenneyCottage("VillageCottage_4", env.transform, new Vector3(4.8f, 0f, -9.5f), Quaternion.Euler(0f, 14f, 0f), 1.45f, true);

            // Village props (fountain, log stacks, fences)
            SpawnKenney("Town/fountainRound.fbx", env.transform, new Vector3(-1.65f, 0f, -9.9f), Quaternion.identity, Vector3.one * 0.85f);
            SpawnKenney("Nature/log_stack.fbx", env.transform, new Vector3(2.25f, 0f, -9.2f), Quaternion.Euler(0f, 32f, 0f), Vector3.one * 1.55f);
            SpawnKenney("Town/fence.fbx", env.transform, new Vector3(-4.1f, 0f, -6.6f), Quaternion.Euler(0f, 82f, 0f), Vector3.one * 1.15f);
            SpawnKenney("Town/fence.fbx", env.transform, new Vector3(4.1f, 0f, -6.5f), Quaternion.Euler(0f, -82f, 0f), Vector3.one * 1.15f);

            // Diverse Kenney Nature forest framing the valley
            string[] treeModels =
            {
                "Nature/tree_pineTallA.fbx",
                "Nature/tree_pineRoundA.fbx",
                "Nature/tree_oak.fbx",
                "Nature/tree_pineRoundB.fbx",
                "Nature/tree_detailed.fbx",
                "Nature/tree_pineDefaultA.fbx"
            };
            Vector3[] treeCoords =
            {
                new Vector3(-6.4f, 0f, 6.2f), new Vector3(-5.8f, 0f, 4.1f), new Vector3(-6.8f, 0f, -3.5f),
                new Vector3(-6.0f, 0f, -6.5f), new Vector3(6.2f, 0f, 6.5f), new Vector3(6.8f, 0f, 3.8f),
                new Vector3(6.4f, 0f, -3.8f), new Vector3(6.0f, 0f, -6.8f), new Vector3(0.0f, 0f, -1.2f),
                new Vector3(-0.3f, 0f, 0.7f), new Vector3(-6.1f, 0f, 8.3f), new Vector3(4.2f, 0f, 8.0f),
                new Vector3(-5.6f, 0f, 1.2f), new Vector3(5.8f, 0f, 1.0f), new Vector3(-6.6f, 0f, -1.1f),
                new Vector3(6.6f, 0f, -1.2f)
            };
            for (int i = 0; i < treeCoords.Length; i++)
            {
                float s = 1.95f + (i % 3) * 0.28f;
                SpawnKenney(treeModels[i % treeModels.Length], env.transform, treeCoords[i], Quaternion.Euler(0f, i * 47f, 0f), Vector3.one * s);
            }

            // Grass tufts, wildflowers, and stumps for natural ground richness
            Vector3[] floraCoords =
            {
                new Vector3(-1.8f, 0f, 4.5f), new Vector3(1.9f, 0f, 4.7f),
                new Vector3(-0.6f, 0f, -0.3f), new Vector3(0.7f, 0f, -2.1f),
                new Vector3(-4.2f, 0f, -5.8f), new Vector3(4.1f, 0f, -5.9f),
                new Vector3(-1.6f, 0f, -6.7f), new Vector3(1.8f, 0f, -6.8f),
                new Vector3(-5.2f, 0f, 5.1f), new Vector3(5.0f, 0f, 5.4f)
            };
            string[] floraModels = { "Nature/grass_large.fbx", "Nature/flower_yellowA.fbx", "Nature/flower_redA.fbx", "Nature/stump_old.fbx" };
            for (int i = 0; i < floraCoords.Length; i++)
            {
                SpawnKenney(floraModels[i % floraModels.Length], env.transform, floraCoords[i], Quaternion.Euler(0f, i * 71f, 0f), Vector3.one * 1.85f);
            }

            // Kenney river boulders along the banks & partially submerged in water for realistic foam rings
            string[] rockModels = { "Nature/rock_largeA.fbx", "Nature/rock_largeB.fbx", "Nature/stone_largeA.fbx" };
            Vector3[] rockCoords =
            {
                new Vector3(-1.35f, 0f, 8.4f), new Vector3(1.30f, 0f, 7.3f),
                new Vector3(-2.45f, 0f, 3.6f), new Vector3(2.35f, 0f, 4.0f),
                new Vector3(-1.25f, 0f, -5.8f), new Vector3(1.35f, 0f, -6.0f),
                new Vector3(0.45f, -0.05f, 8.9f), new Vector3(-0.55f, -0.05f, 6.4f),
                new Vector3(-0.45f, -0.05f, -8.8f), new Vector3(0.48f, -0.05f, -6.4f)
            };
            for (int i = 0; i < rockCoords.Length; i++)
            {
                float rs = i >= 6 ? 0.72f : (1.25f + (i % 2) * 0.35f);
                SpawnKenney(rockModels[i % rockModels.Length], env.transform, rockCoords[i], Quaternion.Euler(0f, i * 63f, 0f), Vector3.one * rs);
            }

            // Organic alpine rock ridges & hillside boulders replacing boxy cliff blocks
            string[] ridgeModels = { "Nature/cliff_large_rock.fbx", "Nature/rock_tallA.fbx", "Nature/rock_tallB.fbx", "Nature/rock_largeA.fbx" };
            int ridgeIdx = 0;
            for (int z = -9; z <= 9; z += 3)
            {
                float jitter = (ridgeIdx % 2 == 0) ? 0.55f : -0.35f;
                float rotL = 70f + (ridgeIdx * 29f) % 50f;
                float rotR = -70f - (ridgeIdx * 31f) % 50f;
                string mL = ridgeModels[ridgeIdx % ridgeModels.Length];
                string mR = ridgeModels[(ridgeIdx + 2) % ridgeModels.Length];

                SpawnKenney(mL, env.transform, new Vector3(-8.8f + jitter, 0.25f, z), Quaternion.Euler(0f, rotL, 0f), new Vector3(2.8f, 2.5f + (ridgeIdx % 2) * 0.7f, 2.8f));
                SpawnKenney(mR, env.transform, new Vector3(8.8f - jitter, 0.25f, z), Quaternion.Euler(0f, rotR, 0f), new Vector3(2.8f, 2.5f + ((ridgeIdx + 1) % 2) * 0.7f, 2.8f));

                // Extra conifer pines perched naturally along upper valley ridges
                if (ridgeIdx % 2 == 0)
                {
                    SpawnKenney("Nature/tree_pineTallA.fbx", env.transform, new Vector3(-8.1f, 0.85f, z + 1.2f), Quaternion.Euler(0f, ridgeIdx * 43f, 0f), Vector3.one * 2.25f);
                    SpawnKenney("Nature/tree_pineRoundA.fbx", env.transform, new Vector3(8.1f, 0.85f, z - 1.1f), Quaternion.Euler(0f, ridgeIdx * 57f, 0f), Vector3.one * 2.15f);
                }
                ridgeIdx++;
            }

            // Kenney Wooden Plank Footbridge crossing the village channel cleanly above water surface
            GameObject vBridge = new GameObject("VillageFootbridge");
            vBridge.transform.SetParent(env.transform, false);
            vBridge.transform.localPosition = new Vector3(0f, 0.38f, -7.2f);
            SpawnKenney("Town/planks.fbx", vBridge.transform, Vector3.zero, Quaternion.identity, new Vector3(2.85f, 1.35f, 1.55f));
            SpawnKenney("Town/pillarWood.fbx", vBridge.transform, new Vector3(-1.18f, -0.38f, -0.68f), Quaternion.identity, new Vector3(1.25f, 1.35f, 1.25f));
            SpawnKenney("Town/pillarWood.fbx", vBridge.transform, new Vector3(1.18f, -0.38f, -0.68f), Quaternion.identity, new Vector3(1.25f, 1.35f, 1.25f));
            SpawnKenney("Town/pillarWood.fbx", vBridge.transform, new Vector3(-1.18f, -0.38f, 0.68f), Quaternion.identity, new Vector3(1.25f, 1.35f, 1.25f));
            SpawnKenney("Town/pillarWood.fbx", vBridge.transform, new Vector3(1.18f, -0.38f, 0.68f), Quaternion.identity, new Vector3(1.25f, 1.35f, 1.25f));
            SpawnKenney("Town/fence.fbx", vBridge.transform, new Vector3(0f, 0.08f, -0.66f), Quaternion.identity, new Vector3(2.15f, 1.10f, 1.10f));
            SpawnKenney("Town/fence.fbx", vBridge.transform, new Vector3(0f, 0.08f, 0.66f), Quaternion.identity, new Vector3(2.15f, 1.10f, 1.10f));

            // Soft organic drifting cumulus clouds floating cleanly in the upper sky
            CreateCloudCluster("Cloud_1", env.transform, new Vector3(-7.5f, 9.8f, 12.2f), 1.10f, 0.42f, mats.CloudSoft);
            CreateCloudCluster("Cloud_2", env.transform, new Vector3(4.5f, 10.4f, 12.8f), 1.30f, 0.32f, mats.CloudSoft);
            CreateCloudCluster("Cloud_3", env.transform, new Vector3(-1.5f, 10.0f, 10.8f), 0.90f, 0.50f, mats.CloudSoft);
        }

        private static void CreateCloudCluster(string name, Transform parent, Vector3 pos, float scale, float speed, Material mat)
        {
            GameObject cloud = new GameObject(name);
            cloud.transform.SetParent(parent, false);
            cloud.transform.localPosition = pos;
            cloud.transform.localScale = Vector3.one * scale;

            Vector3[] puffs =
            {
                Vector3.zero,
                new Vector3(-0.85f, -0.14f, 0.12f),
                new Vector3(0.92f, -0.10f, -0.10f),
                new Vector3(0.18f, 0.34f, 0f),
                new Vector3(-0.35f, 0.24f, -0.22f)
            };
            Vector3[] scales =
            {
                new Vector3(1.65f, 0.92f, 1.25f),
                new Vector3(1.22f, 0.74f, 1.02f),
                new Vector3(1.28f, 0.78f, 1.06f),
                new Vector3(1.12f, 0.72f, 0.98f),
                new Vector3(1.05f, 0.66f, 0.92f)
            };
            for (int i = 0; i < puffs.Length; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = "Puff_" + i;
                p.transform.SetParent(cloud.transform, false);
                p.transform.localPosition = puffs[i];
                p.transform.localScale = scales[i];
                p.GetComponent<Renderer>().sharedMaterial = mat;
                Object.DestroyImmediate(p.GetComponent<SphereCollider>());
            }

            CloudDrifter drifter = cloud.AddComponent<CloudDrifter>();
            drifter.Configure(speed, 13.5f);
        }

        private static ParticleSystem CreateRainParticleSystem(Transform parent, Material mat)
        {
            GameObject go = new GameObject("StormRainParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 14f, 1f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 16f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.76f, 0.90f, 1f, 0.65f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 1f, 22f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static GameObject SpawnPrefab(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, float scale)
        {
            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, parent);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        private static GameObject CreateBlock(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static RiverBranchVisual CreateRiverSegment(
            string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, MaterialSet mats, DamKeeperAssetFactory.AssetBundle assets)
        {
            // Carved pebble/stone riverbed channel stationary underneath the dynamic water surface
            GameObject bed = new GameObject(name + "_Bed", typeof(MeshFilter), typeof(MeshRenderer));
            bed.transform.SetParent(parent, false);
            bed.transform.localPosition = new Vector3(pos.x, pos.y - 0.005f, pos.z);
            bed.transform.localRotation = rot;
            bed.transform.localScale = new Vector3(scale.x, 1f, scale.z);
            bed.GetComponent<MeshFilter>().sharedMesh = assets.RiverbedTroughMesh;
            bed.GetComponent<MeshRenderer>().sharedMaterial = mats.Riverbed;

            // Subdivided flowing URP water surface mesh
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(scale.x, 1f, scale.z);
            go.GetComponent<MeshFilter>().sharedMesh = assets.RiverSurfaceMesh;

            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mats.River;
            rend.shadowCastingMode = ShadowCastingMode.Off;

            RiverBranchVisual visual = go.AddComponent<RiverBranchVisual>();
            visual.Configure(rend, null);
            return visual;
        }

        private static DamGate CreateDamGate(
            string name, Transform parent, Vector3 pos, MaterialSet mats, DamKeeperAssetFactory.AssetBundle assets, bool isMainDam)
        {
            GameObject gateObj = new GameObject(name);
            gateObj.transform.SetParent(parent, false);
            gateObj.transform.localPosition = pos;

            // Kenney masonry piers & stone arch bridge over the sluice channel
            SpawnKenney("Town/pillarStone.fbx", gateObj.transform, new Vector3(-1.22f, -0.05f, 0f), Quaternion.identity, new Vector3(1.6f, 1.45f, 1.6f));
            SpawnKenney("Town/pillarStone.fbx", gateObj.transform, new Vector3(1.22f, -0.05f, 0f), Quaternion.identity, new Vector3(1.6f, 1.45f, 1.6f));
            SpawnKenney("Town/planks.fbx", gateObj.transform, new Vector3(0f, 1.12f, 0f), Quaternion.identity, new Vector3(2.85f, 1.2f, 1.15f));
            SpawnKenney("Town/lantern.fbx", gateObj.transform, new Vector3(-1.22f, 1.35f, -0.35f), Quaternion.identity, Vector3.one * 0.95f);
            SpawnKenney("Town/lantern.fbx", gateObj.transform, new Vector3(1.22f, 1.35f, -0.35f), Quaternion.identity, Vector3.one * 0.95f);

            // Warm emissive lantern glow bulbs for Bloom punch
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = side < 0 ? "LanternBulb_L" : "LanternBulb_R";
                bulb.transform.SetParent(gateObj.transform, false);
                bulb.transform.localPosition = new Vector3(side * 1.22f, 1.56f, -0.35f);
                bulb.transform.localScale = Vector3.one * 0.16f;
                bulb.GetComponent<Renderer>().sharedMaterial = mats.WindowGlow;
                Object.DestroyImmediate(bulb.GetComponent<SphereCollider>());
            }

            // Frothy whitewater spillway pouring out under the sluice gate
            GameObject spillway = new GameObject("SpillwayWhitewater", typeof(MeshFilter), typeof(MeshRenderer));
            spillway.transform.SetParent(gateObj.transform, false);
            spillway.transform.localPosition = new Vector3(0f, -0.04f, -0.58f);
            spillway.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            spillway.transform.localScale = new Vector3(1.85f, 1f, 0.85f);
            spillway.GetComponent<MeshFilter>().sharedMesh = assets.RiverSurfaceMesh;
            Renderer spillRend = spillway.GetComponent<Renderer>();
            spillRend.sharedMaterial = mats.WaterfallFoam;
            spillRend.shadowCastingMode = ShadowCastingMode.Off;

            if (isMainDam)
            {
                SpawnKenney("Town/wallBlock.fbx", gateObj.transform, new Vector3(-2.15f, -0.05f, 0.35f), Quaternion.Euler(0f, 108f, 0f), new Vector3(1.3f, 1.35f, 2.2f));
                SpawnKenney("Town/wallBlock.fbx", gateObj.transform, new Vector3(2.15f, -0.05f, 0.35f), Quaternion.Euler(0f, 72f, 0f), new Vector3(1.3f, 1.35f, 2.2f));
            }

            // Bright orange sluice divider paddle (kept named "DividerPaddle" for DamGate animation)
            GameObject paddle = CreateBlock("DividerPaddle", gateObj.transform, new Vector3(0f, 0.28f, -0.15f), new Vector3(0.24f, 0.90f, 1.45f), mats.GateOrange);
            Object.DestroyImmediate(paddle.GetComponent<BoxCollider>());

            return gateObj.AddComponent<DamGate>();
        }

        private static WheelSlot CreateWheelSlot(
            string name, Transform parent, Vector3 pos, MaterialSet mats, DamKeeperAssetFactory.AssetBundle assets)
        {
            GameObject slotObj = new GameObject(name);
            slotObj.transform.SetParent(parent, false);
            slotObj.transform.localPosition = pos;

            BoxCollider clickCollider = slotObj.AddComponent<BoxCollider>();
            clickCollider.size = new Vector3(2.1f, 1.8f, 2.1f);

            GameObject emptyPad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            emptyPad.name = "EmptyPad";
            emptyPad.transform.SetParent(slotObj.transform, false);
            emptyPad.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            emptyPad.transform.localScale = new Vector3(1.65f, 0.16f, 1.65f);
            Renderer padRenderer = emptyPad.GetComponent<Renderer>();
            padRenderer.sharedMaterial = mats.EmptyPad;
            Object.DestroyImmediate(emptyPad.GetComponent<BoxCollider>());

            GameObject builtRoot = new GameObject("BuiltWheelRoot");
            builtRoot.transform.SetParent(slotObj.transform, false);

            // Whitewater foam bed churning under the waterwheel blades
            GameObject wheelFoam = new GameObject("WheelChurnFoam", typeof(MeshFilter), typeof(MeshRenderer));
            wheelFoam.transform.SetParent(builtRoot.transform, false);
            wheelFoam.transform.localPosition = new Vector3(0.05f, -0.21f, 0f);
            wheelFoam.transform.localScale = new Vector3(1.05f, 1f, 1.85f);
            wheelFoam.GetComponent<MeshFilter>().sharedMesh = assets.RiverSurfaceMesh;
            Renderer wfRend = wheelFoam.GetComponent<Renderer>();
            wfRend.sharedMaterial = mats.WaterfallFoam;
            wfRend.shadowCastingMode = ShadowCastingMode.Off;

            // Compact Kenney wooden mill house beside the waterwheel
            GameObject millHouse = new GameObject("MillHouse");
            millHouse.transform.SetParent(builtRoot.transform, false);
            millHouse.transform.localPosition = new Vector3(-0.98f, -0.10f, 0f);
            millHouse.transform.localScale = Vector3.one * 0.92f;
            SpawnKenney("Town/wallWoodDoor.fbx", millHouse.transform, Vector3.zero, Quaternion.Euler(0f, 270f, 0f), Vector3.one);
            SpawnKenney("Town/wallWoodWindowGlass.fbx", millHouse.transform, Vector3.zero, Quaternion.Euler(0f, 0f, 0f), Vector3.one);
            SpawnKenney("Town/wallWood.fbx", millHouse.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            SpawnKenney("Town/wallWood.fbx", millHouse.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            SpawnKenney("Town/roofGable.fbx", millHouse.transform, new Vector3(0f, 0.98f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);

            GameObject spinPivot = new GameObject("WheelSpinPivot");
            spinPivot.transform.SetParent(builtRoot.transform, false);
            spinPivot.transform.localPosition = new Vector3(0.05f, 0.55f, 0f);

            // Status axle hub (tinted by WheelSlot to show Sweet Spot / Overload / Broken)
            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "WheelAxleHub";
            hub.transform.SetParent(spinPivot.transform, false);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hub.transform.localScale = new Vector3(0.38f, 0.48f, 0.38f);
            Renderer ringRend = hub.GetComponent<Renderer>();
            ringRend.sharedMaterial = mats.Wood;
            Object.DestroyImmediate(hub.GetComponent<CapsuleCollider>());

            // Tier 0: Authentic Kenney Wooden Watermill Wheel
            GameObject tier0 = new GameObject("Tier0_WoodenWheel");
            tier0.transform.SetParent(spinPivot.transform, false);
            SpawnKenney("Town/watermill.fbx", tier0.transform, Vector3.zero, Quaternion.identity, Vector3.one * 0.92f);

            // Tier 1: Heavy Brass Dam Turbine (dual-offset Kenney watermills in gleaming brass)
            GameObject tier1 = new GameObject("Tier1_DamTurbine");
            tier1.transform.SetParent(spinPivot.transform, false);
            SpawnKenney("Town/watermill.fbx", tier1.transform, Vector3.zero, Quaternion.identity, Vector3.one * 1.02f, true, mats.Brass);
            SpawnKenney("Town/watermill.fbx", tier1.transform, Vector3.zero, Quaternion.Euler(22.5f, 0f, 0f), new Vector3(0.75f, 1.02f, 1.02f), true, mats.Brass);
            tier1.SetActive(false);

            // Tier 2: Hydro Power Station (Kenney high-tech cyan turbine + glowing core)
            GameObject tier2 = new GameObject("Tier2_HydroStation");
            tier2.transform.SetParent(spinPivot.transform, false);
            SpawnKenney("Town/windmill.fbx", tier2.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.65f, true, mats.HydroCyan);
            SpawnKenney("Town/watermill.fbx", tier2.transform, Vector3.zero, Quaternion.identity, new Vector3(1.15f, 0.85f, 0.85f), true, mats.HydroCyan);
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "HydroCoreDome";
            dome.transform.SetParent(tier2.transform, false);
            dome.transform.localScale = new Vector3(0.68f, 0.68f, 0.68f);
            dome.GetComponent<Renderer>().sharedMaterial = mats.HydroCyan;
            Object.DestroyImmediate(dome.GetComponent<SphereCollider>());
            tier2.SetActive(false);

            ParticleSystem splash = CreateSlotParticles("SplashParticles", builtRoot.transform, new Color(0.65f, 0.92f, 1f, 0.9f), mats.Particle, 18f);
            ParticleSystem overload = CreateSlotParticles("OverloadParticles", builtRoot.transform, new Color(0.98f, 0.28f, 0.16f, 0.95f), mats.Particle, 28f);

            Animator slotAnimator = slotObj.AddComponent<Animator>();
            slotAnimator.runtimeAnimatorController = DamKeeperAnimatorFactory.GetOrCreateWheelAnimator();

            WheelSlot slot = slotObj.AddComponent<WheelSlot>();
            slot.ConfigureVisuals(emptyPad, builtRoot, spinPivot.transform, ringRend, padRenderer, splash, overload, tier0, tier1, tier2, slotAnimator);
            return slot;
        }

        private static ParticleSystem CreateSlotParticles(string name, Transform parent, Color color, Material mat, float rate)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.4f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.55f;
            main.startSpeed = 2.4f;
            main.startSize = 0.22f;
            main.startColor = color;
            main.gravityModifier = 0.9f;

            var emission = ps.emission;
            emission.rateOverTime = rate;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static ParticleSystem CreateBurstParticleSystem(Transform parent, Material mat)
        {
            GameObject go = new GameObject("GlobalBurstParticles");
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 4.2f;
            main.startSize = 0.24f;
            main.gravityModifier = 1.1f;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        private static void BuildHUDCanvas(
            GameManager gm, FeedbackManager feedback, CinemachineImpulseSource impulseSource, Camera cam, ParticleSystem globalBurst, Sprite uiWhiteSprite, DamKeeperAssetFactory.AssetBundle assets)
        {
            Sprite cardSprite = assets.RoundedCard;
            Sprite pillSprite = assets.Pill;
            Sprite knobSprite = assets.Knob;

            GameObject canvasObj = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform flashRect = CreatePanel("ScreenFlashOverlay", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(1f, 0f, 0f, 0f), null);
            Image flashImg = flashRect.GetComponent<Image>();
            flashImg.raycastTarget = false;
            flashImg.enabled = false;

            RectTransform popupLayer = CreateRect("FloatingPopupsLayer", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            feedback.Configure(cam, popupLayer, globalBurst, flashImg, impulseSource);

            // ---------------- 1. SLEEK, UNCLUTTERED GAMEPLAY HUD ----------------
            RectTransform hudRoot = CreateRect("GameplayHUDRoot", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform topBar = CreatePanel("TopBar", hudRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-32f, 156f), new Color(0.07f, 0.17f, 0.24f, 0.92f), cardSprite);

            // Row 1: Stage Title (single-line ellipsis, never wraps onto Coins!)
            TextMeshProUGUI stageTitle = CreateTMP("StageTitleText", topBar, 22, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0.03f, 1f), new Vector2(0.82f, 1f), new Vector2(0f, -24f), new Vector2(0f, 30f), new Color(0.62f, 0.90f, 0.96f), "STAGE 1: MOUNTAIN STREAM");
            stageTitle.textWrappingMode = TextWrappingModes.NoWrap;
            stageTitle.overflowMode = TextOverflowModes.Ellipsis;

            // Row 2: Coins, Income/s, Timer
            TextMeshProUGUI coinsTxt = CreateTMP("CoinsText", topBar, 36, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0.03f, 1f), new Vector2(0.34f, 1f), new Vector2(0f, -68f), new Vector2(0f, 46f), new Color(1f, 0.86f, 0.25f), "20");
            coinsTxt.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI rateTxt = CreateTMP("IncomeRateText", topBar, 26, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0.34f, 1f), new Vector2(0.62f, 1f), new Vector2(0f, -68f), new Vector2(0f, 44f), new Color(0.55f, 0.96f, 0.65f), "+0.0/s");
            rateTxt.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI timerTxt = CreateTMP("TimerText", topBar, 30, FontStyles.Bold, TextAlignmentOptions.Right,
                new Vector2(0.62f, 1f), new Vector2(0.82f, 1f), new Vector2(0f, -68f), new Vector2(0f, 44f), Color.white, "03:00");
            timerTxt.textWrappingMode = TextWrappingModes.NoWrap;

            Button pauseBtn = CreateButton("PauseBtn", topBar, 24, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-60f, -48f), new Vector2(88f, 58f), new Color(0.95f, 0.55f, 0.16f), "||", pillSprite, out _);

            // Row 3: Goal Progress Bar
            RectTransform progBg = CreatePanel("GoalProgressBg", topBar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(-36f, 32f), new Color(0.04f, 0.10f, 0.14f, 1f), pillSprite);
            Image goalFill = CreateFillBar("GoalProgressFill", progBg, new Color(0.95f, 0.55f, 0.16f, 1f), uiWhiteSprite);
            TextMeshProUGUI goalTxt = CreateTMP("GoalText", progBg, 19, FontStyles.Bold, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, "0 / 500");

            // Slim Weather / Forecast Pill
            RectTransform weatherRoot = CreatePanel("WeatherBanner", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -178f), new Vector2(800f, 42f), new Color(0.12f, 0.44f, 0.55f, 0.90f), pillSprite);
            Image weatherImg = weatherRoot.GetComponent<Image>();
            TextMeshProUGUI weatherTxt = CreateTMP("WeatherText", weatherRoot, 20, FontStyles.Bold, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, "Flow: 5.0 u/s");

            // Compact Reservoir Pill Strip (Stages 3-10 only)
            RectTransform resHud = CreatePanel("ReservoirStrip", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -228f), new Vector2(960f, 56f), new Color(0.08f, 0.20f, 0.28f, 0.92f), pillSprite);
            RectTransform resBg = CreatePanel("ReservoirBarBg", resHud, new Vector2(0f, 0.5f), new Vector2(0.45f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(-18f, 34f), new Color(0.04f, 0.10f, 0.14f, 1f), pillSprite);
            Image resFill = CreateFillBar("ReservoirFill", resBg, new Color(0.32f, 0.80f, 0.94f, 1f), uiWhiteSprite);
            TextMeshProUGUI resLabel = CreateTMP("ReservoirLabel", resBg, 17, FontStyles.Bold, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, "TANK: 20/40");

            Button resStoreBtn = CreateButton("ResStoreBtn", resHud, 18, new Vector2(0.54f, 0.5f), new Vector2(0.54f, 0.5f),
                Vector2.zero, new Vector2(130f, 38f), new Color(0.20f, 0.35f, 0.45f), "STORE", pillSprite, out _);
            Button resHoldBtn = CreateButton("ResHoldBtn", resHud, 18, new Vector2(0.71f, 0.5f), new Vector2(0.71f, 0.5f),
                Vector2.zero, new Vector2(124f, 38f), new Color(0.95f, 0.55f, 0.16f), "HOLD", pillSprite, out _);
            Button resReleaseBtn = CreateButton("ResReleaseBtn", resHud, 18, new Vector2(0.89f, 0.5f), new Vector2(0.89f, 0.5f),
                Vector2.zero, new Vector2(144f, 38f), new Color(0.20f, 0.35f, 0.45f), "RELEASE", pillSprite, out _);
            resHud.gameObject.SetActive(false);

            // Auto-sizing Bottom Control Deck (VerticalLayoutGroup + ContentSizeFitter: sliders ALWAYS cleanly above wheel cards!)
            RectTransform bottomDeck = CreatePanel("BottomControlDeck", hudRoot, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(-32f, 240f), new Color(0.07f, 0.17f, 0.24f, 0.92f), cardSprite);
            VerticalLayoutGroup deckVlg = bottomDeck.gameObject.AddComponent<VerticalLayoutGroup>();
            deckVlg.padding = new RectOffset(14, 14, 12, 12);
            deckVlg.spacing = 10f;
            deckVlg.childControlWidth = true;
            deckVlg.childControlHeight = true;
            deckVlg.childForceExpandWidth = true;
            deckVlg.childForceExpandHeight = false;
            ContentSizeFitter deckCsf = bottomDeck.gameObject.AddComponent<ContentSizeFitter>();
            deckCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform slidersStack = CreateRect("GateSlidersStack", bottomDeck, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            VerticalLayoutGroup vlg = slidersStack.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateGateSliderRow("Gate1Row", slidersStack, "GATE 1: L 50% | R 50%", new Color(0.96f, 0.89f, 0.70f), pillSprite, knobSprite, out _, out Slider g1Slider, out TextMeshProUGUI g1Label);
            CreateGateSliderRow("Gate2Row", slidersStack, "GATE 2 (East): B 50% | C 50%", new Color(0.56f, 0.83f, 0.88f), pillSprite, knobSprite, out GameObject g2Grp, out Slider g2Slider, out TextMeshProUGUI g2Label);
            CreateGateSliderRow("Gate3Row", slidersStack, "GATE 3 (West): A 50% | D 50%", new Color(0.68f, 0.92f, 0.68f), pillSprite, knobSprite, out GameObject g3Grp, out Slider g3Slider, out TextMeshProUGUI g3Label);

            RectTransform cardsGrid = CreateRect("WheelCardsGrid", bottomDeck, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GridLayoutGroup grid = cardsGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(492f, 102f);
            grid.spacing = new Vector2(12f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            WheelSlotCardUI[] wCards = new WheelSlotCardUI[4];
            for (int i = 0; i < 4; i++) wCards[i] = CreateCompactWheelCard(cardsGrid, cardSprite, pillSprite, uiWhiteSprite, i + 1);

            // ---------------- 2. SPLASH SCREEN ----------------
            RectTransform splashPanel = CreatePanel("SplashPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.08f, 0.18f, 0.25f, 1f), null);
            CreateTMP("SplashTitle", splashPanel, 76, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 40f), new Vector2(-40f, 100f), new Color(0.56f, 0.83f, 0.88f), "DAM KEEPER");
            CreateTMP("SplashSub", splashPanel, 30, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -40f), new Vector2(-40f, 60f), new Color(0.96f, 0.89f, 0.70f), "Control the River. Beat the Flood.");

            // ---------------- 3. MAIN MENU ----------------
            RectTransform mainMenu = CreatePanel("MainMenuPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.12f, 0.18f, 0.65f), null);
            RectTransform menuCard = CreatePanel("MainMenuCard", mainMenu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(840f, 1060f), new Color(0.09f, 0.20f, 0.28f, 0.94f), cardSprite);

            CreateTMP("MenuTitle", menuCard, 66, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -86f), new Vector2(-40f, 90f), new Color(0.56f, 0.83f, 0.88f), "DAM KEEPER");
            CreateTMP("MenuSub", menuCard, 25, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -150f), new Vector2(-60f, 44f), Color.white, "Idle Hydro Tycoon • 10 Stages");
            TextMeshProUGUI menuCoins = CreateTMP("MenuCoins", menuCard, 36, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -220f), new Vector2(-60f, 52f), new Color(1f, 0.86f, 0.25f), "Coins: 20");
            TextMeshProUGUI menuEvo = CreateTMP("MenuEvo", menuCard, 24, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -276f), new Vector2(-60f, 40f), new Color(0.55f, 0.96f, 0.65f), "Evolution Tier 1/3: Wooden Wheel");

            Button mPlayBtn = CreateButton("MenuPlayBtn", menuCard, 35, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 70f), new Vector2(580f, 102f), new Color(0.95f, 0.55f, 0.16f), "PLAY STAGES (1-10)", pillSprite, out _);
            Button mDailyBtn = CreateButton("MenuDailyBtn", menuCard, 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -48f), new Vector2(580f, 92f), new Color(0.20f, 0.62f, 0.42f), "DAILY CHALLENGE (ONLINE)", pillSprite, out _);
            Button mShopBtn = CreateButton("MenuShopBtn", menuCard, 32, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -160f), new Vector2(580f, 92f), new Color(0.18f, 0.52f, 0.65f), "UPGRADE SHOP", pillSprite, out _);
            Button mSettingsBtn = CreateButton("MenuSettingsBtn", menuCard, 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-148f, -275f), new Vector2(278f, 88f), new Color(0.28f, 0.38f, 0.46f), "SETTINGS", pillSprite, out _);
            Button mCreditsBtn = CreateButton("MenuCreditsBtn", menuCard, 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(148f, -275f), new Vector2(278f, 88f), new Color(0.32f, 0.36f, 0.48f), "CREDITS", pillSprite, out _);
            Button mExitBtn = CreateButton("MenuExitBtn", menuCard, 28, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -392f), new Vector2(580f, 82f), new Color(0.72f, 0.24f, 0.22f), "EXIT GAME", pillSprite, out _);
            mainMenu.gameObject.SetActive(false);

            // ---------------- 4. LEVEL SELECT (10 STAGES SCROLLABLE) ----------------
            RectTransform levelSel = CreatePanel("LevelSelectPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.12f, 0.18f, 0.92f), null);
            CreateTMP("LevelSelectHeader", levelSel, 48, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -80f), new Vector2(-40f, 70f), new Color(0.56f, 0.83f, 0.88f), "SELECT STAGE (1-10)");

            RectTransform scrollArea = CreatePanel("LevelScrollView", levelSel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 18f), new Vector2(980f, 1420f), new Color(0f, 0f, 0f, 0f), null);
            ScrollRect scrollRect = scrollArea.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            RectTransform viewport = CreatePanel("Viewport", scrollArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.01f), null);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            RectTransform lvlStack = CreateRect("LevelCardsStack", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(0f, 1900f));
            lvlStack.pivot = new Vector2(0.5f, 1f);
            VerticalLayoutGroup lvlVlg = lvlStack.gameObject.AddComponent<VerticalLayoutGroup>();
            lvlVlg.spacing = 18f;
            lvlVlg.padding = new RectOffset(10, 10, 10, 14);
            lvlVlg.childControlWidth = true;
            lvlVlg.childControlHeight = true;
            lvlVlg.childForceExpandWidth = true;
            lvlVlg.childForceExpandHeight = false;
            ContentSizeFitter csf = lvlStack.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = lvlStack;

            LevelSelectCardUI[] lvlCards = new LevelSelectCardUI[10];
            for (int i = 0; i < 10; i++)
            {
                lvlCards[i] = CreateLevelSelectCard(lvlStack, cardSprite, pillSprite, assets.StarEmpty, i + 1);
                LayoutElement le = lvlCards[i].root.AddComponent<LayoutElement>();
                le.minHeight = 168f;
                le.preferredHeight = 168f;
            }

            Button lvlBackBtn = CreateButton("LevelSelectBackBtn", levelSel, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 80f), new Vector2(400f, 88f), new Color(0.28f, 0.38f, 0.46f), "BACK", pillSprite, out _);
            levelSel.gameObject.SetActive(false);

            // ---------------- 5. PAUSE PANEL (+ Simulate Offline cleanly tucked here) ----------------
            RectTransform pausePanel = CreatePanel("PausePanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.04f, 0.08f, 0.12f, 0.82f), null);
            RectTransform pauseCard = CreatePanel("PauseCard", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 840f), new Color(0.11f, 0.23f, 0.31f, 0.98f), cardSprite);
            CreateTMP("PauseHeader", pauseCard, 52, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(-40f, 70f), Color.white, "PAUSED");

            Button pResume = CreateButton("PauseResumeBtn", pauseCard, 32, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 180f), new Vector2(480f, 88f), new Color(0.20f, 0.68f, 0.36f), "RESUME", pillSprite, out _);
            Button pSettings = CreateButton("PauseSettingsBtn", pauseCard, 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 74f), new Vector2(480f, 82f), new Color(0.18f, 0.50f, 0.62f), "SETTINGS", pillSprite, out _);
            Button pRestart = CreateButton("PauseRestartBtn", pauseCard, 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -32f), new Vector2(480f, 82f), new Color(0.95f, 0.55f, 0.16f), "RESTART STAGE", pillSprite, out _);
            Button offlineTestBtn = CreateButton("OfflineTestBtn", pauseCard, 26, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -138f), new Vector2(480f, 78f), new Color(0.28f, 0.44f, 0.56f), "TEST OFFLINE (+2m)", pillSprite, out _);
            Button pMenu = CreateButton("PauseMenuBtn", pauseCard, 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -244f), new Vector2(480f, 82f), new Color(0.32f, 0.40f, 0.48f), "MAIN MENU", pillSprite, out _);
            pausePanel.gameObject.SetActive(false);

            // ---------------- 6. WIN / LOSE RESULT MODAL ----------------
            RectTransform resModal = CreatePanel("ResultModal", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.03f, 0.08f, 0.13f, 0.88f), null);
            RectTransform resCard = CreatePanel("ResultCard", resModal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 780f), new Color(0.10f, 0.22f, 0.30f, 0.98f), cardSprite);

            TextMeshProUGUI resTitle = CreateTMP("ResultTitle", resCard, 54, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -70f), new Vector2(-40f, 72f), Color.white, "STAGE CLEAR!");
            TextMeshProUGUI resStars = CreateTMP("ResultStars", resCard, 36, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -152f), new Vector2(-40f, 52f), new Color(1f, 0.85f, 0.2f), "");
            resStars.gameObject.SetActive(false);

            Image[] resStarIcons = CreateStarRow("ResultStarRow", resCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -154f), 68f, 84f, assets.StarFilled);

            TextMeshProUGUI resReason = CreateTMP("ResultReason", resCard, 27, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 92f), new Vector2(-60f, 100f), Color.white, "Reached target!");
            TextMeshProUGUI resStats = CreateTMP("ResultStats", resCard, 24, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 12f), new Vector2(-60f, 48f), new Color(0.75f, 0.90f, 0.95f), "Coins: 500");

            Button watchAdBtn = CreateButton("WatchAdBtn", resCard, 28, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -80f), new Vector2(640f, 88f), new Color(0.92f, 0.58f, 0.14f), "WATCH AD (+500 COINS)", pillSprite, out TextMeshProUGUI watchAdTxt);

            Button resRestartBtn = CreateButton("ModalRestartBtn", resCard, 28, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-190f, 170f), new Vector2(340f, 80f), new Color(0.95f, 0.55f, 0.16f), "RETRY", pillSprite, out _);
            Button resNextBtn = CreateButton("ModalNextStageBtn", resCard, 28, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(190f, 170f), new Vector2(340f, 80f), new Color(0.20f, 0.68f, 0.36f), "STAGE 2", pillSprite, out TextMeshProUGUI resNextTxt);
            Button resShopBtn = CreateButton("ModalShopBtn", resCard, 28, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-190f, 70f), new Vector2(340f, 80f), new Color(0.18f, 0.52f, 0.65f), "SHOP", pillSprite, out _);
            Button resMenuBtn = CreateButton("ModalMenuBtn", resCard, 28, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(190f, 70f), new Vector2(340f, 80f), new Color(0.32f, 0.40f, 0.48f), "MAIN MENU", pillSprite, out _);
            resModal.gameObject.SetActive(false);

            // ---------------- 7. SHOP PANEL ----------------
            RectTransform shopPanel = CreatePanel("ShopPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.12f, 0.18f, 0.95f), null);
            CreateTMP("ShopHeader", shopPanel, 48, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -76f), new Vector2(-40f, 68f), new Color(0.56f, 0.83f, 0.88f), "DAM UPGRADE SHOP");
            TextMeshProUGUI shopCoins = CreateTMP("ShopCoinsText", shopPanel, 34, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -140f), new Vector2(-40f, 46f), new Color(1f, 0.86f, 0.25f), "Coins: 20");
            TextMeshProUGUI shopEvo = CreateTMP("ShopEvoText", shopPanel, 24, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -190f), new Vector2(-40f, 40f), new Color(0.55f, 0.96f, 0.65f), "Evolution Tier 1/3: Wooden Wheel");

            RectTransform shopStack = CreateRect("ShopCardsStack", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(960f, 1180f));
            VerticalLayoutGroup shopVlg = shopStack.gameObject.AddComponent<VerticalLayoutGroup>();
            shopVlg.spacing = 20f;
            shopVlg.childControlWidth = true;
            shopVlg.childControlHeight = true;
            shopVlg.childForceExpandWidth = true;
            shopVlg.childForceExpandHeight = true;

            ShopUpgradeCardUI[] sCards = new ShopUpgradeCardUI[4];
            for (int i = 0; i < 4; i++) sCards[i] = CreateShopCard(shopStack, cardSprite, pillSprite, i + 1);

            Button shopBackBtn = CreateButton("ShopBackBtn", shopPanel, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 82f), new Vector2(400f, 88f), new Color(0.28f, 0.38f, 0.46f), "BACK", pillSprite, out _);
            shopPanel.gameObject.SetActive(false);

            // ---------------- 8. SETTINGS PANEL ----------------
            RectTransform settingsPanel = CreatePanel("SettingsPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.12f, 0.18f, 0.94f), null);
            RectTransform setCard = CreatePanel("SettingsCard", settingsPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(840f, 860f), new Color(0.11f, 0.23f, 0.31f, 0.98f), cardSprite);

            CreateTMP("SettingsHeader", setCard, 48, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -68f), new Vector2(-40f, 66f), Color.white, "SETTINGS");

            CreateTMP("MasterVolLabel", setCard, 26, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(60f, -170f), new Vector2(-120f, 38f), Color.white, "Master Volume");
            Slider mVol = CreateChunkySlider("MasterVolSlider", setCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -220f), new Vector2(-120f, 44f), pillSprite, knobSprite);

            CreateTMP("MusicVolLabel", setCard, 26, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(60f, -295f), new Vector2(-120f, 38f), Color.white, "Music Volume");
            Slider musVol = CreateChunkySlider("MusicVolSlider", setCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -345f), new Vector2(-120f, 44f), pillSprite, knobSprite);

            CreateTMP("SFXVolLabel", setCard, 26, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(60f, -420f), new Vector2(-120f, 38f), Color.white, "SFX Volume");
            Slider sfxVol = CreateChunkySlider("SFXVolSlider", setCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -470f), new Vector2(-120f, 44f), pillSprite, knobSprite);

            Button resetBtn = CreateButton("ResetSaveBtn", setCard, 26, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 200f), new Vector2(460f, 82f), new Color(0.80f, 0.24f, 0.20f), "RESET SAVE DATA", pillSprite, out TextMeshProUGUI resetTxt);
            Button setBackBtn = CreateButton("SettingsBackBtn", setCard, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 85f), new Vector2(400f, 86f), new Color(0.28f, 0.38f, 0.46f), "BACK", pillSprite, out _);
            settingsPanel.gameObject.SetActive(false);

            // ---------------- 9. MOCK REWARDED AD PANEL ----------------
            RectTransform mockAd = CreatePanel("MockAdPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.08f, 0.96f), null);
            RectTransform adCard = CreatePanel("MockAdCard", mockAd, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 640f), new Color(0.14f, 0.18f, 0.28f, 1f), cardSprite);
            CreateTMP("AdBadge", adCard, 26, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -54f), new Vector2(-40f, 44f), new Color(1f, 0.85f, 0.25f), "SPONSORED REWARDED AD (SIMULATED)");
            TextMeshProUGUI adInfo = CreateTMP("AdRewardInfo", adCard, 32, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 55f), new Vector2(-60f, 110f), Color.white, "Watching Ad for 2x Coins...");
            TextMeshProUGUI adCountdown = CreateTMP("AdCountdown", adCard, 56, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -55f), new Vector2(-60f, 80f), new Color(0.55f, 0.96f, 0.65f), "Reward in 3s...");
            Button adCloseBtn = CreateButton("AdCloseBtn", adCard, 26, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 75f), new Vector2(400f, 76f), new Color(0.45f, 0.48f, 0.54f), "CLOSE (No Reward)", pillSprite, out _);
            mockAd.gameObject.SetActive(false);

            // ---------------- 10. OFFLINE EARNINGS MODAL ----------------
            RectTransform offModal = CreatePanel("OfflineModal", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.04f, 0.08f, 0.12f, 0.84f), null);
            RectTransform offCard = CreatePanel("OfflineCard", offModal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(760f, 480f), new Color(0.11f, 0.23f, 0.31f, 0.98f), cardSprite);
            CreateTMP("OfflineHeader", offCard, 44, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -62f), new Vector2(-40f, 64f), new Color(0.56f, 0.83f, 0.88f), "OFFLINE EARNINGS");
            TextMeshProUGUI offDetails = CreateTMP("OfflineDetails", offCard, 26, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 42f), new Vector2(-60f, 110f), Color.white, "Saved gate setup worked while away!");
            TextMeshProUGUI offAmount = CreateTMP("OfflineAmount", offCard, 48, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -45f), new Vector2(-60f, 68f), new Color(1f, 0.86f, 0.25f), "+500 COINS");
            Button offCollectBtn = CreateButton("OfflineCollectBtn", offCard, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 70f), new Vector2(320f, 82f), new Color(0.20f, 0.68f, 0.36f), "COLLECT", pillSprite, out _);
            offModal.gameObject.SetActive(false);

            // ---------------- 11. DAILY CHALLENGE PANEL (ONLINE REST + OFFLINE FALLBACK) ----------------
            RectTransform dailyPanel = CreatePanel("DailyChallengePanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.12f, 0.18f, 0.94f), null);
            RectTransform dailyCard = CreatePanel("DailyCard", dailyPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 940f), new Color(0.11f, 0.23f, 0.31f, 0.98f), cardSprite);
            CreateTMP("DailyHeader", dailyCard, 44, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -70f), new Vector2(-40f, 64f), new Color(0.56f, 0.83f, 0.88f), "DAILY RIVER DISPATCH");
            TextMeshProUGUI dailyTitle = CreateTMP("DailyTitle", dailyCard, 32, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -165f), new Vector2(-60f, 56f), Color.white, "Daily Valley Challenge");
            TextMeshProUGUI dailySummary = CreateTMP("DailySummary", dailyCard, 25, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -265f), new Vector2(-70f, 120f), new Color(0.84f, 0.94f, 0.98f), "Fetching live Islamabad river weather...");
            TextMeshProUGUI dailyStatus = CreateTMP("DailyStatus", dailyCard, 21, FontStyles.Italic, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -370f), new Vector2(-70f, 56f), new Color(0.96f, 0.89f, 0.70f), "Status: Ready");

            Button dRefreshBtn = CreateButton("DailyRefreshBtn", dailyCard, 28, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -35f), new Vector2(560f, 84f), new Color(0.18f, 0.52f, 0.65f), "REFRESH LIVE WEATHER (REST)", pillSprite, out _);
            Button dClaimBtn = CreateButton("DailyClaimBtn", dailyCard, 28, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -140f), new Vector2(560f, 88f), new Color(0.24f, 0.70f, 0.34f), "CLAIM +250 COINS", pillSprite, out TextMeshProUGUI dClaimTxt);
            Button dModBtn = CreateButton("DailyModifierBtn", dailyCard, 25, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -245f), new Vector2(560f, 84f), new Color(0.95f, 0.55f, 0.16f), "ENABLE DAILY FLOW BONUS", pillSprite, out TextMeshProUGUI dModTxt);
            Button dBackBtn = CreateButton("DailyBackBtn", dailyCard, 30, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 75f), new Vector2(360f, 82f), new Color(0.28f, 0.38f, 0.46f), "BACK", pillSprite, out _);
            dailyPanel.gameObject.SetActive(false);

            // ---------------- 12. CREDITS PANEL ----------------
            RectTransform creditsPanel = CreatePanel("CreditsPanel", canvasObj.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.12f, 0.18f, 0.94f), null);
            RectTransform credCard = CreatePanel("CreditsCard", creditsPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 940f), new Color(0.11f, 0.23f, 0.31f, 0.98f), cardSprite);
            CreateTMP("CreditsHeader", credCard, 46, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(-40f, 64f), new Color(0.56f, 0.83f, 0.88f), "CREDITS & LICENSES");
            CreateTMP("CreditsBody", credCard, 23, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 15f), new Vector2(-70f, 620f), Color.white,
                "DAM KEEPER — CG223 Semester Project\n" +
                "Developer: Haseeb Abid (Roll No. 242023)\n" +
                "Air University Islamabad • Dept. of Computer Games Development\n\n" +
                "Engine & Unity Packages (Licensed under Unity Companion License):\n" +
                "• Unity 6000.3.18f1 (URP 17.3, Input System 1.19)\n" +
                "• TextMeshPro / UGUI & LiberationSans SDF Font\n" +
                "• Cinemachine 2.10.7 (Virtual Camera & Impulse Shake)\n\n" +
                "3D Models, UI Sprites & Audio:\n" +
                "• Kenney Nature Kit 2.1 & Fantasy Town Kit (CC0 1.0 — kenney.nl)\n" +
                "• Custom UI Sprites & Shaders (DamKeeperAssetFactory)\n" +
                "• Procedural Pentatonic River BGM & 10 Synth SFX (AudioManager)\n\n" +
                "Online Weather Seed:\n" +
                "• Open-Meteo Public Weather REST API (CC-BY 4.0)");
            Button cBackBtn = CreateButton("CreditsBackBtn", credCard, 30, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 75f), new Vector2(360f, 82f), new Color(0.28f, 0.38f, 0.46f), "BACK", pillSprite, out _);
            creditsPanel.gameObject.SetActive(false);

            GameHUDController hud = canvasObj.AddComponent<GameHUDController>();
            hud.ConfigureAll(
                gm,
                splashPanel.gameObject, mainMenu.gameObject, levelSel.gameObject, hudRoot.gameObject,
                pausePanel.gameObject, resModal.gameObject, shopPanel.gameObject, settingsPanel.gameObject, mockAd.gameObject, offModal.gameObject,
                menuCoins, menuEvo, mPlayBtn, mShopBtn, mSettingsBtn,
                lvlCards, lvlBackBtn,
                coinsTxt, rateTxt, goalTxt, goalFill, timerTxt, stageTitle,
                pauseBtn, offlineTestBtn,
                weatherRoot.gameObject, weatherImg, weatherTxt,
                resHud.gameObject, resFill, resLabel, resStoreBtn, resHoldBtn, resReleaseBtn,
                bottomDeck,
                g1Slider, g1Label, g2Grp, g2Slider, g2Label, g3Grp, g3Slider, g3Label,
                wCards,
                pResume, pSettings, pRestart, pMenu,
                resTitle, resStars, resReason, resStats,
                watchAdBtn, watchAdTxt, resRestartBtn, resNextBtn, resNextTxt, resShopBtn, resMenuBtn,
                shopCoins, shopEvo, sCards, shopBackBtn,
                mVol, musVol, sfxVol, resetBtn, resetTxt, setBackBtn,
                adCountdown, adInfo, adCloseBtn,
                offDetails, offAmount, offCollectBtn,
                dailyPanel.gameObject, creditsPanel.gameObject, mDailyBtn, mCreditsBtn,
                dailyTitle, dailySummary, dailyStatus, dRefreshBtn, dClaimBtn, dClaimTxt,
                dModBtn, dModTxt, dBackBtn, cBackBtn,
                resStarIcons, assets.StarFilled, assets.StarEmpty, mExitBtn);
        }

        private static Image[] CreateStarRow(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, float starSize, float spacing, Sprite initialSprite)
        {
            RectTransform row = CreateRect(name, parent, anchorMin, anchorMax, anchoredPos, new Vector2(spacing * 3f, starSize));
            Image[] icons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject sObj = new GameObject($"Star_{i + 1}", typeof(RectTransform), typeof(Image));
                sObj.transform.SetParent(row, false);
                RectTransform r = sObj.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0.5f, 0.5f);
                r.anchorMax = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2((i - 1) * spacing, 0f);
                r.sizeDelta = new Vector2(starSize, starSize);
                Image img = sObj.GetComponent<Image>();
                img.sprite = initialSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                icons[i] = img;
            }
            return icons;
        }

        private static void CreateGateSliderRow(
            string name, Transform parent, string initialLabel, Color labelCol, Sprite pillSprite, Sprite knobSprite,
            out GameObject rowObj, out Slider slider, out TextMeshProUGUI label)
        {
            RectTransform row = CreateRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 68f));
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 68f;
            le.preferredHeight = 68f;
            rowObj = row.gameObject;

            label = CreateTMP("Label", row, 20, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -13f), new Vector2(0f, 24f), labelCol, initialLabel);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            slider = CreateChunkySlider("Slider", row, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 20f), new Vector2(-48f, 32f), pillSprite, knobSprite);
        }

        private static WheelSlotCardUI CreateCompactWheelCard(Transform parent, Sprite cardSprite, Sprite pillSprite, Sprite uiWhiteSprite, int index)
        {
            GameObject cardObj = new GameObject($"WheelCard_{index}", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(parent, false);
            Image cardBg = cardObj.GetComponent<Image>();
            cardBg.sprite = cardSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color(0.13f, 0.27f, 0.36f, 0.96f);
            RectTransform rect = cardObj.GetComponent<RectTransform>();

            TextMeshProUGUI title = CreateTMP("Title", rect, 19, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0.60f, 1f), new Vector2(14f, -22f), new Vector2(-12f, 28f), Color.white, $"Wheel {index}");
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform badgeRect = CreatePanel("StatusBadge", rect, new Vector2(0f, 0f), new Vector2(0.58f, 0f), new Vector2(0.5f, 0f),
                new Vector2(10f, 14f), new Vector2(-16f, 34f), new Color(0.18f, 0.45f, 0.58f, 1f), pillSprite);
            TextMeshProUGUI statusTxt = CreateTMP("StatusText", badgeRect, 15, FontStyles.Bold, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, "EMPTY");
            statusTxt.textWrappingMode = TextWrappingModes.NoWrap;
            statusTxt.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform dmgBg = CreatePanel("DamageBarBg", rect, new Vector2(0f, 0.5f), new Vector2(0.58f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(10f, 6f), new Vector2(-16f, 7f), new Color(0.08f, 0.1f, 0.12f, 1f), pillSprite);
            Image dmgFill = CreateFillBar("DamageFill", dmgBg, new Color(0.92f, 0.22f, 0.18f, 1f), uiWhiteSprite);
            dmgBg.gameObject.SetActive(false);

            Button actionBtn = CreateButton("ActionBtn", rect, 18, new Vector2(0.60f, 0.5f), new Vector2(0.98f, 0.5f),
                new Vector2(-4f, 0f), new Vector2(-10f, 58f), new Color(0.24f, 0.70f, 0.34f), "BUY $10", pillSprite, out TextMeshProUGUI actionTxt);

            Button repairBtn = CreateButton("RepairBtn", rect, 14, new Vector2(0.79f, 1f), new Vector2(0.79f, 1f),
                new Vector2(0f, -15f), new Vector2(120f, 24f), new Color(0.88f, 0.36f, 0.16f), "FIX $10", pillSprite, out TextMeshProUGUI repairTxt);
            repairBtn.gameObject.SetActive(false);

            return new WheelSlotCardUI
            {
                root = cardObj,
                titleText = title,
                statusText = statusTxt,
                statusBadge = badgeRect.GetComponent<Image>(),
                damageBarRoot = dmgBg.gameObject,
                damageFill = dmgFill,
                actionButton = actionBtn,
                actionButtonText = actionTxt,
                actionButtonImage = actionBtn.GetComponent<Image>(),
                repairButton = repairBtn,
                repairButtonText = repairTxt
            };
        }

        private static LevelSelectCardUI CreateLevelSelectCard(Transform parent, Sprite cardSprite, Sprite pillSprite, Sprite starEmpty, int index)
        {
            GameObject cardObj = new GameObject($"LevelCard_{index}", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(parent, false);
            Image bg = cardObj.GetComponent<Image>();
            bg.sprite = cardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.11f, 0.23f, 0.32f, 0.96f);
            RectTransform rect = cardObj.GetComponent<RectTransform>();

            // Left column (0..0.68): non-overlapping Title top + Info below
            TextMeshProUGUI title = CreateTMP("Title", rect, 25, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0.68f, 1f), new Vector2(24f, -30f), new Vector2(-36f, 36f), Color.white, $"STAGE {index}");
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;

            TextMeshProUGUI info = CreateTMP("Info", rect, 19, FontStyles.Normal, TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f), new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero, new Color(0.82f, 0.91f, 0.96f), "Goal & details");
            info.rectTransform.offsetMin = new Vector2(24f, 14f);
            info.rectTransform.offsetMax = new Vector2(-12f, -56f);

            // Right column: 3 crisp graphic Star icons at top + Play/Locked button below
            TextMeshProUGUI stars = CreateTMP("Stars", rect, 22, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -32f), new Vector2(160f, 32f), new Color(1f, 0.85f, 0.2f), "");
            stars.gameObject.SetActive(false);

            Image[] starIcons = CreateStarRow("StarsRow", rect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-124f, -34f), 34f, 42f, starEmpty);

            Button playBtn = CreateButton("PlayBtn", rect, 24, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-124f, 52f), new Vector2(196f, 64f), new Color(0.24f, 0.70f, 0.34f), "PLAY", pillSprite, out TextMeshProUGUI playTxt);

            return new LevelSelectCardUI
            {
                root = cardObj,
                titleText = title,
                starsText = stars,
                starIcons = starIcons,
                infoText = info,
                playButton = playBtn,
                playButtonText = playTxt,
                playButtonImage = playBtn.GetComponent<Image>()
            };
        }

        private static ShopUpgradeCardUI CreateShopCard(Transform parent, Sprite cardSprite, Sprite pillSprite, int index)
        {
            GameObject cardObj = new GameObject($"ShopCard_{index}", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(parent, false);
            Image bg = cardObj.GetComponent<Image>();
            bg.sprite = cardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.12f, 0.24f, 0.33f, 0.96f);
            RectTransform rect = cardObj.GetComponent<RectTransform>();

            TextMeshProUGUI title = CreateTMP("Title", rect, 28, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 1f), new Vector2(0.72f, 1f), new Vector2(14f, -36f), new Vector2(-32f, 44f), Color.white, $"Upgrade {index}");
            TextMeshProUGUI effect = CreateTMP("Effect", rect, 22, FontStyles.Bold, TextAlignmentOptions.Left,
                new Vector2(0f, 0.5f), new Vector2(0.72f, 0.5f), new Vector2(14f, 2f), new Vector2(-32f, 34f), new Color(0.55f, 0.96f, 0.65f), "+25% Output");
            TextMeshProUGUI desc = CreateTMP("Desc", rect, 19, FontStyles.Normal, TextAlignmentOptions.Left,
                new Vector2(0f, 0f), new Vector2(0.72f, 0.44f), new Vector2(14f, 14f), new Vector2(-32f, 0f), new Color(0.84f, 0.92f, 0.96f), "Description");

            Button buyBtn = CreateButton("BuyBtn", rect, 24, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-130f, 0f), new Vector2(215f, 96f), new Color(0.24f, 0.70f, 0.34f), "BUY $50", pillSprite, out TextMeshProUGUI buyTxt);

            return new ShopUpgradeCardUI
            {
                root = cardObj,
                titleText = title,
                effectText = effect,
                descText = desc,
                buyButton = buyBtn,
                buyButtonText = buyTxt,
                buyButtonImage = buyBtn.GetComponent<Image>()
            };
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            Image img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                Shadow sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.28f);
                sh.effectDistance = new Vector2(0f, -4f);
            }
            return rect;
        }

        private static Image CreateFillBar(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 0f;
            return img;
        }

        private static TextMeshProUGUI CreateTMP(
            string name, Transform parent, float fontSize, FontStyles style, TextAlignmentOptions align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color color, string initialText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp.font == null) tmp.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.text = initialText;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            string name, Transform parent, float fontSize, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor, string label, Sprite sprite, out TextMeshProUGUI labelComp)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                Shadow sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
                sh.effectDistance = new Vector2(0f, -4f);
            }

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            labelComp = CreateTMP("Label", rect, fontSize, FontStyles.Bold, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, label);
            return btn;
        }

        private static Slider CreateChunkySlider(
            string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Sprite pillSprite, Sprite knobSprite)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = anchorMin;
            rootRect.anchorMax = anchorMax;
            rootRect.anchoredPosition = anchoredPos;
            rootRect.sizeDelta = sizeDelta;

            CreatePanel("Background", rootRect, new Vector2(0f, 0.22f), new Vector2(1f, 0.78f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.84f, 0.48f, 0.16f, 0.85f), pillSprite);

            RectTransform fillArea = CreateRect("Fill Area", rootRect, new Vector2(0f, 0.22f), new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero);
            RectTransform fill = CreatePanel("Fill", fillArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.78f, 0.92f, 1f), pillSprite);

            RectTransform handleArea = CreateRect("Handle Slide Area", rootRect, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-40f, 0f));
            // Unity Slider forces handle anchorMin.y=0, anchorMax.y=1, so keep sizeDelta.y small (8f) + preserveAspect=true for a crisp 40x40 circle!
            RectTransform handle = CreatePanel("Handle", handleArea, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(40f, 8f), Color.white, null);
            Image knobImg = handle.GetComponent<Image>();
            if (knobSprite != null)
            {
                knobImg.sprite = knobSprite;
                knobImg.type = Image.Type.Simple;
                knobImg.preserveAspect = true;
                Shadow kSh = handle.gameObject.AddComponent<Shadow>();
                kSh.effectColor = new Color(0f, 0f, 0f, 0.42f);
                kSh.effectDistance = new Vector2(0f, -3f);
            }

            Slider slider = root.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.5f;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knobImg;
            slider.direction = Slider.Direction.LeftToRight;
            ColorBlock cb = slider.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.96f, 0.88f, 1f);
            cb.pressedColor = new Color(0.95f, 0.88f, 0.75f, 1f);
            cb.disabledColor = new Color(0.75f, 0.80f, 0.85f, 0.90f);
            slider.colors = cb;
            return slider;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
        }
    }
}
