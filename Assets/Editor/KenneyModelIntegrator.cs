using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Converts embedded materials on all imported Kenney CC0 FBX models to URP Lit assets
    /// and remaps them cleanly via ModelImporter.AddRemap so zero pink shaders appear.
    /// </summary>
    public static class KenneyModelIntegrator
    {
        public const string KenneyRoot = "Assets/Models/Kenney";
        public const string ExtractedMatsDir = "Assets/Models/Kenney/Materials";

        [MenuItem("DamKeeper/Upgrade Kenney FBX Materials to URP")]
        public static void UpgradeAllKenneyMaterials()
        {
            if (!AssetDatabase.IsValidFolder(ExtractedMatsDir))
            {
                AssetDatabase.CreateFolder(KenneyRoot, "Materials");
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader triplanarShader = Shader.Find("DamKeeper/TriplanarPBR") ?? urpLit;
            Shader waterShader = Shader.Find("DamKeeper/RealisticRiverWater") ?? urpLit;
            DamKeeperPBRTextureFactory.PBRTextureSet pbrTex = DamKeeperPBRTextureFactory.GenerateOrLoadAll();

            string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { KenneyRoot });
            Dictionary<string, Material> urpMatCache = new Dictionary<string, Material>();
            int modelCount = 0;

            foreach (string guid in fbxGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) continue;

                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                bool anyRemapped = false;

                foreach (Object sub in subAssets)
                {
                    Material srcMat = sub as Material;
                    if (srcMat == null) continue;

                    string safeName = SanitizeFileName(srcMat.name);
                    if (string.IsNullOrEmpty(safeName)) safeName = "KenneyMat";

                    if (!urpMatCache.TryGetValue(safeName, out Material urpMat))
                    {
                        string matPath = $"{ExtractedMatsDir}/{safeName}.mat";
                        urpMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                        Color albedo = Color.white;
                        if (srcMat.HasProperty("_BaseColor")) albedo = srcMat.GetColor("_BaseColor");
                        else if (srcMat.HasProperty("_Color")) albedo = srcMat.GetColor("_Color");
                        Texture mainTex = srcMat.HasProperty("_MainTex") ? srcMat.GetTexture("_MainTex") : null;

                        if (urpMat == null)
                        {
                            urpMat = new Material(urpLit);
                            AssetDatabase.CreateAsset(urpMat, matPath);
                        }
                        else
                        {
                            urpMat.shader = urpLit;
                        }

                        if (urpMat.HasProperty("_BaseColor")) urpMat.SetColor("_BaseColor", albedo);
                        if (urpMat.HasProperty("_Color")) urpMat.SetColor("_Color", albedo);
                        if (mainTex != null && urpMat.HasProperty("_BaseMap")) urpMat.SetTexture("_BaseMap", mainTex);

                        ApplyRealisticPBR(urpMat, safeName, pbrTex, triplanarShader, waterShader);
                        EditorUtility.SetDirty(urpMat);
                        urpMatCache[safeName] = urpMat;
                    }

                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(srcMat), urpMat);
                    anyRemapped = true;
                }

                if (anyRemapped)
                {
                    importer.SaveAndReimport();
                }
                modelCount++;
            }

            // Always upgrade ALL external Kenney material assets directly (even if FBX was already remapped on an earlier run)
            string[] extMatGuids = AssetDatabase.FindAssets("t:Material", new[] { ExtractedMatsDir });
            int upgradedCount = 0;
            foreach (string guid in extMatGuids)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) continue;
                ApplyRealisticPBR(mat, mat.name, pbrTex, triplanarShader, waterShader);
                EditorUtility.SetDirty(mat);
                upgradedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[KenneyModelIntegrator] Processed {modelCount} FBX models and upgraded {upgradedCount} shared PBR/URP materials.");
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name.Trim();
        }

        private static void ApplyRealisticPBR(
            Material mat, string matName, DamKeeperPBRTextureFactory.PBRTextureSet pbr, Shader triplanarShader, Shader waterShader)
        {
            string lower = matName.ToLowerInvariant();

            if (lower == "water")
            {
                mat.shader = waterShader;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.08f, 0.56f, 0.72f, 0.90f));
                if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.03f, 0.28f, 0.50f, 0.96f));
                if (mat.HasProperty("_WaveNormalMap") && pbr.WaterNormal != null) mat.SetTexture("_WaveNormalMap", pbr.WaterNormal);
                if (mat.HasProperty("_FoamNoiseTex") && pbr.WaterFoamNoise != null) mat.SetTexture("_FoamNoiseTex", pbr.WaterFoamNoise);
                if (mat.HasProperty("_EdgeFoamWidth")) mat.SetFloat("_EdgeFoamWidth", 0.04f);
                if (mat.HasProperty("_FlowIntensity")) mat.SetFloat("_FlowIntensity", 0.45f);
                if (mat.HasProperty("_FoamIntensity")) mat.SetFloat("_FoamIntensity", 0.35f);
                return;
            }

            if (mat.shader != triplanarShader) mat.shader = triplanarShader;

            Color tint;
            Texture2D albedo = pbr.StoneAlbedo;
            Texture2D normal = pbr.StoneNormal;
            float smoothness = 0.16f;
            float bumpScale = 0.85f;
            float triScale = 0.55f;
            bool enableSlopeSnow = false;
            float snowHeight = 3.0f;
            float snowBlend = 1.1f;
            Color rimColor = new Color(0.85f, 0.92f, 0.80f);
            float rimStrength = 0.10f;
            float groundAO = 0.34f;

            if (lower == "grass")
            {
                tint = new Color(0.36f, 0.62f, 0.28f);
                albedo = pbr.GrassAlbedo;
                normal = pbr.GrassNormal;
                smoothness = 0.12f;
                bumpScale = 0.65f;
                triScale = 0.42f;
            }
            else if (lower == "leafsgreen")
            {
                tint = new Color(0.26f, 0.56f, 0.23f);
                albedo = pbr.FoliageAlbedo;
                normal = pbr.FoliageNormal;
                smoothness = 0.18f;
                bumpScale = 0.65f;
                triScale = 0.80f;
                rimColor = new Color(0.76f, 0.94f, 0.52f);
                rimStrength = 0.24f;
                groundAO = 0.20f;
            }
            else if (lower == "leafsdark")
            {
                tint = new Color(0.15f, 0.38f, 0.20f);
                albedo = pbr.FoliageAlbedo;
                normal = pbr.FoliageNormal;
                smoothness = 0.14f;
                bumpScale = 0.65f;
                triScale = 0.80f;
                rimColor = new Color(0.56f, 0.82f, 0.46f);
                rimStrength = 0.22f;
                groundAO = 0.22f;
            }
            else if (lower == "dirt")
            {
                tint = new Color(0.56f, 0.44f, 0.33f);
                albedo = pbr.RockAlbedo;
                normal = pbr.RockNormal;
                smoothness = 0.14f;
                bumpScale = 1.05f;
                triScale = 0.34f;
                enableSlopeSnow = true;
                snowHeight = 3.0f;
                snowBlend = 1.1f;
            }
            else if (lower == "stone")
            {
                tint = new Color(0.76f, 0.78f, 0.80f);
                albedo = pbr.StoneAlbedo;
                normal = pbr.StoneNormal;
                smoothness = 0.24f;
                bumpScale = 0.85f;
                triScale = 0.55f;
                enableSlopeSnow = false;
            }
            else if (lower == "stonedark")
            {
                tint = new Color(0.50f, 0.53f, 0.58f);
                albedo = pbr.RockAlbedo;
                normal = pbr.RockNormal;
                smoothness = 0.20f;
                bumpScale = 1.0f;
                triScale = 0.38f;
                enableSlopeSnow = true;
                snowHeight = 3.0f;
                snowBlend = 1.1f;
            }
            else if (lower.Contains("woodbark"))
            {
                tint = lower.Contains("dark") ? new Color(0.34f, 0.23f, 0.15f) : new Color(0.48f, 0.34f, 0.21f);
                albedo = pbr.WoodAlbedo;
                normal = pbr.WoodNormal;
                smoothness = 0.10f;
                bumpScale = 1.0f;
                triScale = 1.05f;
            }
            else if (lower.Contains("wood"))
            {
                tint = lower.Contains("dark") ? new Color(0.46f, 0.28f, 0.15f)
                    : (lower.Contains("inner") ? new Color(0.84f, 0.68f, 0.46f) : new Color(0.68f, 0.46f, 0.26f));
                albedo = pbr.WoodAlbedo;
                normal = pbr.WoodNormal;
                smoothness = 0.24f;
                bumpScale = 0.85f;
                triScale = 1.15f;
            }
            else if (lower.Contains("roofred"))
            {
                tint = lower.Contains("light") ? new Color(0.84f, 0.36f, 0.26f) : new Color(0.72f, 0.24f, 0.18f);
                albedo = pbr.RoofTileAlbedo;
                normal = pbr.RoofTileNormal;
                smoothness = 0.30f;
                bumpScale = 1.0f;
                triScale = 1.25f;
            }
            else if (lower.Contains("roof"))
            {
                tint = lower.Contains("light") ? new Color(0.30f, 0.54f, 0.58f) : new Color(0.22f, 0.42f, 0.48f);
                albedo = pbr.RoofTileAlbedo;
                normal = pbr.RoofTileNormal;
                smoothness = 0.30f;
                bumpScale = 1.0f;
                triScale = 1.25f;
            }
            else if (lower == "hay")
            {
                tint = new Color(0.88f, 0.74f, 0.36f);
                albedo = pbr.WoodAlbedo;
                normal = pbr.WoodNormal;
                smoothness = 0.10f;
                bumpScale = 0.70f;
                triScale = 1.1f;
            }
            else if (lower == "colorred")
            {
                tint = new Color(0.82f, 0.22f, 0.18f);
                albedo = pbr.FoliageAlbedo;
                normal = pbr.FoliageNormal;
                smoothness = 0.25f;
            }
            else if (lower == "coloryellow")
            {
                tint = new Color(0.98f, 0.82f, 0.22f);
                albedo = pbr.FoliageAlbedo;
                normal = pbr.FoliageNormal;
                smoothness = 0.35f;
            }
            else
            {
                tint = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                smoothness = 0.20f;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_BaseMap") && albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_BumpMap") && normal != null) mat.SetTexture("_BumpMap", normal);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
            if (mat.HasProperty("_TriplanarScale")) mat.SetFloat("_TriplanarScale", triScale);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_EnableSlopeBlend")) mat.SetFloat("_EnableSlopeBlend", enableSlopeSnow ? 1f : 0f);
            if (mat.HasProperty("_TopColor")) mat.SetColor("_TopColor", new Color(0.32f, 0.58f, 0.25f));
            if (mat.HasProperty("_TopMap") && pbr.GrassAlbedo != null) mat.SetTexture("_TopMap", pbr.GrassAlbedo);
            if (mat.HasProperty("_SnowColor")) mat.SetColor("_SnowColor", new Color(0.96f, 0.98f, 1.0f));
            if (mat.HasProperty("_SnowHeight")) mat.SetFloat("_SnowHeight", snowHeight);
            if (mat.HasProperty("_SnowBlend")) mat.SetFloat("_SnowBlend", snowBlend);
            if (mat.HasProperty("_GroundAOStrength")) mat.SetFloat("_GroundAOStrength", groundAO);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", rimColor);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);
        }

        private static void LogSampleBounds(string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning("[KenneyModelIntegrator] Missing: " + assetPath);
                return;
            }

            GameObject temp = Object.Instantiate(prefab);
            Renderer[] rends = temp.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                Debug.Log($"[KenneyBounds] {Path.GetFileName(assetPath)} -> size=({b.size.x:F2}, {b.size.y:F2}, {b.size.z:F2}) center=({b.center.x:F2}, {b.center.y:F2}, {b.center.z:F2})");
            }
            Object.DestroyImmediate(temp);
        }
    }
}
