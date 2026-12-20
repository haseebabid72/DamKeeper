using System.IO;
using UnityEditor;
using UnityEngine;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Generates seamless 256x256 tileable PBR Albedo and Tangent-Space Normal maps under Assets/Textures/PBR/
    /// so every surface (water, riverbed pebbles, grass, timber, masonry stone, roof tiles, foliage, metals)
    /// has rich micro-surface detail and specular highlights.
    /// </summary>
    public static class DamKeeperPBRTextureFactory
    {
        public const string PBRDir = "Assets/Textures/PBR";
        private const int Size = 256;

        public class PBRTextureSet
        {
            public Texture2D WaterNormal;
            public Texture2D WaterFoamNoise;
            public Texture2D GrassAlbedo;
            public Texture2D GrassNormal;
            public Texture2D RiverbedAlbedo;
            public Texture2D RiverbedNormal;
            public Texture2D WoodAlbedo;
            public Texture2D WoodNormal;
            public Texture2D StoneAlbedo;
            public Texture2D StoneNormal;
            public Texture2D RockAlbedo;
            public Texture2D RockNormal;
            public Texture2D RoofTileAlbedo;
            public Texture2D RoofTileNormal;
            public Texture2D FoliageAlbedo;
            public Texture2D FoliageNormal;
            public Texture2D MetalAlbedo;
            public Texture2D MetalNormal;
        }

        public static PBRTextureSet GenerateOrLoadAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures"))
                AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder(PBRDir))
                AssetDatabase.CreateFolder("Assets/Textures", "PBR");

            var set = new PBRTextureSet();

            // 1. Water Normal + Foam Noise
            float[,] waterH = GenerateWaterHeight();
            set.WaterNormal = SaveNormalFromHeight("Water_Normal", waterH, 3.2f);
            set.WaterFoamNoise = GenerateFoamNoise("Water_FoamNoise");

            // 2. Grass Albedo + Normal
            GenerateGrass(out set.GrassAlbedo, out set.GrassNormal);

            // 3. Riverbed Pebbles Albedo + Normal
            GenerateRiverbed(out set.RiverbedAlbedo, out set.RiverbedNormal);

            // 4. Wood Plank Grain Albedo + Normal
            GenerateWood(out set.WoodAlbedo, out set.WoodNormal);

            // 5. Stone Masonry Albedo + Normal (man-made dam/reservoir walls)
            GenerateStone(out set.StoneAlbedo, out set.StoneNormal);

            // 5b. Organic Alpine Rock Albedo + Normal (mountains, cliffs, boulders — zero brick lines!)
            GenerateOrganicRock(out set.RockAlbedo, out set.RockNormal);

            // 6. Roof Shingle Albedo + Normal
            GenerateRoofTiles(out set.RoofTileAlbedo, out set.RoofTileNormal);

            // 7. Foliage Dappled Albedo + Normal
            GenerateFoliage(out set.FoliageAlbedo, out set.FoliageNormal);

            // 8. Brushed Metal Albedo + Normal
            GenerateMetal(out set.MetalAlbedo, out set.MetalNormal);

            AssetDatabase.SaveAssets();
            return set;
        }

        private static float[,] GenerateWaterHeight()
        {
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float w1 = Mathf.Sin((u * 4f + v * 2f) * Mathf.PI * 2f);
                    float w2 = Mathf.Sin((u * 3f - v * 5f) * Mathf.PI * 2f + 1.1f) * 0.65f;
                    float w3 = Mathf.Cos((u * 7f + v * 6f) * Mathf.PI * 2f) * 0.35f;
                    float n = SeamlessFbm(u, v, 6, 17);
                    h[x, y] = 0.5f + 0.18f * (w1 + w2 + w3) * 0.5f + (n - 0.5f) * 0.45f;
                }
            }
            return h;
        }

        private static Texture2D GenerateFoamNoise(string name)
        {
            Color[] px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float fbm = SeamlessFbm(u, v, 8, 42);
                    float streak = SeamlessFbm(u * 2f, v * 0.5f, 6, 91);
                    float cell = 1f - SeamlessWorley(u, v, 10, 77);
                    float val = Mathf.Clamp01(fbm * 0.45f + streak * 0.30f + Mathf.Pow(cell, 2f) * 0.35f);
                    px[y * Size + x] = new Color(val, val, val, 1f);
                }
            }
            return SaveTexture(name, px, isNormal: false, sRGB: false);
        }

        private static void GenerateGrass(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float macro = SeamlessFbm(u, v, 4, 101);
                    float blade = SeamlessFbm(u * 2f, v * 2f, 16, 203);
                    float patch = Mathf.Clamp01(macro * 0.55f + blade * 0.45f);
                    Color col = Color.Lerp(new Color(0.76f, 0.82f, 0.72f), new Color(1.0f, 1.0f, 0.90f), patch);
                    px[y * Size + x] = col;
                    h[x, y] = patch;
                }
            }
            albedo = SaveTexture("Grass_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Grass_Normal", h, 1.8f);
        }

        private static void GenerateRiverbed(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float w1 = SeamlessWorley(u, v, 9, 311);
                    float w2 = SeamlessWorley(u, v, 18, 419);
                    float pebble = Mathf.Clamp01(1f - w1 * 1.45f);
                    float micro = Mathf.Clamp01(1f - w2 * 1.35f);
                    float sand = SeamlessFbm(u, v, 8, 509);

                    float combinedH = Mathf.Clamp01(pebble * 0.65f + micro * 0.25f + sand * 0.15f);
                    Color sandCol = new Color(0.56f, 0.47f, 0.36f);
                    Color slateCol = new Color(0.28f, 0.32f, 0.35f);
                    Color warmStone = new Color(0.50f, 0.46f, 0.40f);
                    Color col = Color.Lerp(sandCol, Color.Lerp(slateCol, warmStone, micro), pebble);
                    col *= (0.85f + 0.30f * sand);
                    px[y * Size + x] = col;
                    h[x, y] = combinedH;
                }
            }
            albedo = SaveTexture("Riverbed_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Riverbed_Normal", h, 3.6f);
        }

        private static void GenerateWood(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float plankIdx = Mathf.Floor(u * 4f);
                    float plankU = (u * 4f) - plankIdx;
                    float seam = Mathf.Clamp01(Mathf.Min(plankU, 1f - plankU) * 18f);

                    float grainNoise = SeamlessFbm(u * 3f + plankIdx * 0.17f, v * 0.4f, 6, 613);
                    float ring = 0.5f + 0.5f * Mathf.Sin((plankU * 14f + grainNoise * 3.5f) * Mathf.PI);
                    float shade = Mathf.Lerp(0.74f, 1.0f, ring) * Mathf.Lerp(0.45f, 1.0f, seam);

                    px[y * Size + x] = new Color(shade, shade * 0.96f, shade * 0.90f, 1f);
                    h[x, y] = seam * (0.35f + 0.65f * ring);
                }
            }
            albedo = SaveTexture("Wood_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Wood_Normal", h, 2.5f);
        }

        private static void GenerateStone(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float row = Mathf.Floor(v * 6f);
                    float rowV = (v * 6f) - row;
                    float offset = (row % 2f) * 0.5f;
                    float colU = ((u * 4f + offset) % 1f);

                    float mortarV = Mathf.Clamp01(Mathf.Min(rowV, 1f - rowV) * 14f);
                    float mortarU = Mathf.Clamp01(Mathf.Min(colU, 1f - colU) * 14f);
                    float blockMask = Mathf.Min(mortarU, mortarV);

                    float rockDetail = SeamlessFbm(u, v, 10, 701);
                    float blockTint = 0.86f + 0.14f * Hash2(Mathf.Floor(u * 4f + offset), row, 733);
                    float val = blockTint * Mathf.Lerp(0.62f, 1.0f, blockMask) * (0.85f + 0.25f * rockDetail);

                    px[y * Size + x] = new Color(val, val, val, 1f);
                    h[x, y] = blockMask * 0.72f + rockDetail * 0.28f;
                }
            }
            albedo = SaveTexture("Stone_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Stone_Normal", h, 2.8f);
        }

        private static void GenerateOrganicRock(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    // Organic stratified granite strata + fractured Worley crags (no rectangular bricks)
                    float strata = 0.5f + 0.5f * Mathf.Sin((v * 7f + SeamlessFbm(u, v, 4, 743) * 1.8f) * Mathf.PI);
                    float crag = 1f - SeamlessWorley(u, v, 7, 761);
                    float fine = SeamlessFbm(u * 2f, v * 2f, 12, 787);
                    float height = Mathf.Clamp01(crag * 0.45f + strata * 0.30f + fine * 0.25f);
                    float tone = Mathf.Lerp(0.68f, 1.05f, height);

                    px[y * Size + x] = new Color(tone, tone * 0.98f, tone * 0.96f, 1f);
                    h[x, y] = height;
                }
            }
            albedo = SaveTexture("Rock_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Rock_Normal", h, 3.2f);
        }

        private static void GenerateRoofTiles(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float row = Mathf.Floor(v * 8f);
                    float rowV = (v * 8f) - row;
                    float shift = (row % 2f) * 0.5f;
                    float colU = ((u * 8f + shift) % 1f);

                    float arch = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((colU - 0.5f) * 1.9f, 2f)));
                    float overlap = Mathf.Clamp01(rowV * 1.25f);
                    float weather = SeamlessFbm(u, v, 8, 829);
                    float tileH = Mathf.Clamp01(overlap * 0.6f + arch * 0.35f + weather * 0.15f);
                    float tone = Mathf.Lerp(0.72f, 1.02f, tileH);

                    px[y * Size + x] = new Color(tone, tone, tone, 1f);
                    h[x, y] = tileH;
                }
            }
            albedo = SaveTexture("RoofTile_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("RoofTile_Normal", h, 2.8f);
        }

        private static void GenerateFoliage(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float cluster = 1f - SeamlessWorley(u, v, 12, 911);
                    float dapple = SeamlessFbm(u, v, 8, 947);
                    float leaf = Mathf.Clamp01(cluster * 0.55f + dapple * 0.45f);
                    float tone = Mathf.Lerp(0.74f, 1.06f, leaf);
                    px[y * Size + x] = new Color(tone, tone, tone, 1f);
                    h[x, y] = leaf;
                }
            }
            albedo = SaveTexture("Foliage_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Foliage_Normal", h, 2.0f);
        }

        private static void GenerateMetal(out Texture2D albedo, out Texture2D normal)
        {
            Color[] px = new Color[Size * Size];
            float[,] h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            {
                float v = (float)y / Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size;
                    float brush = SeamlessFbm(u * 0.5f, v * 8f, 8, 1021);
                    float gridU = Mathf.Clamp01(Mathf.Min((u * 2f) % 1f, 1f - ((u * 2f) % 1f)) * 24f);
                    float gridV = Mathf.Clamp01(Mathf.Min((v * 2f) % 1f, 1f - ((v * 2f) % 1f)) * 24f);
                    float seam = Mathf.Min(gridU, gridV);
                    float val = Mathf.Lerp(0.84f, 1.02f, brush) * Mathf.Lerp(0.68f, 1.0f, seam);
                    px[y * Size + x] = new Color(val, val, val, 1f);
                    h[x, y] = seam * 0.5f + brush * 0.5f;
                }
            }
            albedo = SaveTexture("Metal_Albedo", px, isNormal: false, sRGB: true);
            normal = SaveNormalFromHeight("Metal_Normal", h, 1.8f);
        }

        private static Texture2D SaveNormalFromHeight(string name, float[,] h, float strength)
        {
            Color[] px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                int ym = (y - 1 + Size) % Size;
                int yp = (y + 1) % Size;
                for (int x = 0; x < Size; x++)
                {
                    int xm = (x - 1 + Size) % Size;
                    int xp = (x + 1) % Size;

                    float tl = h[xm, ym], t = h[x, ym], tr = h[xp, ym];
                    float l = h[xm, y], r = h[xp, y];
                    float bl = h[xm, yp], b = h[x, yp], br = h[xp, yp];

                    float dX = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dY = (bl + 2f * b + br) - (tl + 2f * t + tr);

                    Vector3 n = new Vector3(-dX * strength, -dY * strength, 1f).normalized;
                    px[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            return SaveTexture(name, px, isNormal: true, sRGB: false);
        }

        private static Texture2D SaveTexture(string name, Color[] pixels, bool isNormal, bool sRGB)
        {
            string path = $"{PBRDir}/{name}.png";
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, !sRGB);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = sRGB && !isNormal;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float SeamlessFbm(float u, float v, int basePeriod, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int period = basePeriod;
            for (int i = 0; i < 4; i++)
            {
                sum += amp * SeamlessValueNoise(u * period, v * period, period, seed + i * 37);
                norm += amp;
                amp *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        private static float SeamlessValueNoise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            int x0 = ((ix % period) + period) % period;
            int x1 = (x0 + 1) % period;
            int y0 = ((iy % period) + period) % period;
            int y1 = (y0 + 1) % period;

            float a = Hash2(x0, y0, seed);
            float b = Hash2(x1, y0, seed);
            float c = Hash2(x0, y1, seed);
            float d = Hash2(x1, y1, seed);

            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        private static float SeamlessWorley(float u, float v, int grid, int seed)
        {
            float gx = u * grid;
            float gy = v * grid;
            int ix = Mathf.FloorToInt(gx);
            int iy = Mathf.FloorToInt(gy);
            float minDist = 10f;

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = ((ix + dx) % grid + grid) % grid;
                    int cy = ((iy + dy) % grid + grid) % grid;
                    float jx = Hash2(cx, cy, seed);
                    float jy = Hash2(cx, cy, seed + 53);
                    float px = ix + dx + jx;
                    float py = iy + dy + jy;
                    float d = Mathf.Sqrt((px - gx) * (px - gx) + (py - gy) * (py - gy));
                    if (d < minDist) minDist = d;
                }
            }
            return Mathf.Clamp01(minDist);
        }

        private static float Hash2(float x, float y, int seed)
        {
            float n = Mathf.Sin(x * 127.1f + y * 311.7f + seed * 74.7f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }
    }
}
