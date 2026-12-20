using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DamKeeper.Editor
{
    /// <summary>
    /// Generates stylized low-poly 3D Mesh assets, 9-sliced rounded UI Sprites, and reusable Prefabs
    /// matching Dam Keeper's Assignment 2 moodboard (blue/warm-wood/low-poly cartoon palette).
    /// </summary>
    public static class DamKeeperAssetFactory
    {
        public const string ModelsDir = "Assets/Models";
        public const string PrefabsDir = "Assets/Prefabs";
        public const string UIDir = "Assets/Textures/UI";

        public class AssetBundle
        {
            public Sprite RoundedCard;
            public Sprite Pill;
            public Sprite Knob;
            public Sprite StarFilled;
            public Sprite StarEmpty;
            public Mesh WheelRimMesh;
            public Mesh ConeMesh;
            public Mesh PitchedRoofMesh;
            public Mesh RockMesh;
            public Mesh RiverSurfaceMesh;
            public Mesh RiverbedTroughMesh;
            public Mesh ValleyTerrainMesh;
            public Mesh WaterDiscMesh;
            public GameObject PineTreePrefab;
            public GameObject VillageHousePrefab;
            public GameObject SnowMountainPrefab;
            public GameObject RiverRockPrefab;
        }

        public static AssetBundle GenerateAllAssets(
            Material grassMat, Material treeDarkMat, Material treeLightMat, Material woodMat,
            Material mountainMat, Material snowMat, Material rockMat,
            Material wallMat, Material roofMat, Material windowMat, Material concreteMat)
        {
            EnsureFolder("Assets", "Models");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Textures");
            EnsureFolder("Assets/Textures", "UI");

            var bundle = new AssetBundle
            {
                RoundedCard = CreateRoundedRectSprite(UIDir + "/UI_RoundedCard.png", 128, 128, 24),
                Pill = CreateGlossyButtonSprite(UIDir + "/UI_Pill.png", 128, 96, 28),
                Knob = CreateCircleKnobSprite(UIDir + "/UI_Knob.png", 128),
                StarFilled = CreateStarSprite(UIDir + "/UI_StarFilled.png", 128, true),
                StarEmpty = CreateStarSprite(UIDir + "/UI_StarEmpty.png", 128, false),
                WheelRimMesh = SaveMeshAsset(ModelsDir + "/Mesh_WheelRim.asset", BuildWheelRimMesh(12, 0.78f, 0.62f, 0.28f)),
                ConeMesh = SaveMeshAsset(ModelsDir + "/Mesh_LowPolyCone.asset", BuildFacetedConeMesh(7, 0.65f, 1.3f)),
                PitchedRoofMesh = SaveMeshAsset(ModelsDir + "/Mesh_PitchedRoof.asset", BuildPitchedRoofMesh(1.55f, 0.72f, 1.60f)),
                RockMesh = SaveMeshAsset(ModelsDir + "/Mesh_LowPolyRock.asset", BuildLowPolyBoulderMesh()),
                RiverSurfaceMesh = SaveMeshAsset(ModelsDir + "/Mesh_RiverSurface.asset", BuildRiverPlaneMesh(10, 24)),
                RiverbedTroughMesh = SaveMeshAsset(ModelsDir + "/Mesh_RiverbedTrough.asset", BuildRiverbedTroughMesh(14, 16)),
                ValleyTerrainMesh = SaveMeshAsset(ModelsDir + "/Mesh_ValleyTerrain.asset", BuildValleyTerrainMesh()),
                WaterDiscMesh = SaveMeshAsset(ModelsDir + "/Mesh_WaterDisc.asset", BuildWaterDiscMesh(24))
            };

            bundle.PineTreePrefab = BuildPineTreePrefab(bundle.ConeMesh, woodMat, treeDarkMat, treeLightMat);
            bundle.VillageHousePrefab = BuildVillageHousePrefab(bundle.PitchedRoofMesh, wallMat, roofMat, woodMat, windowMat, concreteMat);
            bundle.SnowMountainPrefab = BuildSnowMountainPrefab(bundle.ConeMesh, mountainMat, snowMat);
            bundle.RiverRockPrefab = BuildRiverRockPrefab(bundle.RockMesh, rockMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return bundle;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Sprite CreateRoundedRectSprite(string path, int w, int h, int radius)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 2f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1); // 0 = bottom, 1 = top
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - r - 1f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - r - 1f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);

                    // Subtle frosted vertical depth gradient + crisp luminous border rim
                    float grad = Mathf.Lerp(0.86f, 1.04f, ny);
                    bool isOuterRim = dist > -3.0f && dist <= 0.5f;
                    bool isTopHighlight = dist > -5.0f && dist <= -2.5f && ny > 0.78f;

                    float lum = grad;
                    if (isOuterRim) lum = Mathf.Lerp(0.74f, 1.22f, ny);
                    else if (isTopHighlight) lum = 1.18f;

                    tex.SetPixel(x, y, new Color(Mathf.Min(1f, lum), Mathf.Min(1f, lum), Mathf.Min(1f, lum), alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(radius + 4, radius + 4, radius + 4, radius + 4);
                imp.spritePixelsPerUnit = 100f;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateGlossyButtonSprite(string path, int w, int h, int radius)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 2f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - r - 1f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - r - 1f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);

                    // Tactile 3D button bevel: darker bottom lip, clean mid, glossy upper highlight
                    float lum = ny < 0.14f
                        ? Mathf.Lerp(0.68f, 0.88f, ny / 0.14f)
                        : (ny > 0.56f ? Mathf.Lerp(1.00f, 1.15f, (ny - 0.56f) / 0.44f) : Mathf.Lerp(0.92f, 1.00f, (ny - 0.14f) / 0.42f));

                    if (dist > -2.5f && dist <= 0.5f)
                        lum *= ny > 0.5f ? 1.08f : 0.82f;

                    tex.SetPixel(x, y, new Color(Mathf.Min(1f, lum), Mathf.Min(1f, lum), Mathf.Min(1f, lum), alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
                imp.spritePixelsPerUnit = 100f;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateCircleKnobSprite(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = size * 0.5f;
            float outerR = center - 4f;
            float bezelR = outerR - 8f;
            float dotR = outerR * 0.34f;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(outerR - dist + 0.8f);

                    Color col;
                    if (dist <= dotR)
                        col = Color.Lerp(new Color(0.92f, 0.45f, 0.10f), new Color(1.0f, 0.68f, 0.24f), ny);
                    else if (dist <= bezelR)
                        col = Color.Lerp(new Color(0.84f, 0.89f, 0.93f), Color.white, ny);
                    else
                        col = Color.Lerp(new Color(0.68f, 0.74f, 0.80f), Color.white, ny);

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.spritePixelsPerUnit = 100f;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateStarSprite(string path, int size, bool filled)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = size * 0.5f;
            float outerR = size * 0.44f;
            float innerR = outerR * 0.44f;

            Vector2[] poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = (i % 2 == 0) ? outerR : innerR;
                poly[i] = new Vector2(c + Mathf.Cos(ang) * r, c + Mathf.Sin(ang) * r);
            }

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float sd = SignedDistanceToPolygon(p, poly);
                    float alpha = Mathf.Clamp01(0.8f - sd);

                    Color col;
                    if (filled)
                    {
                        bool border = sd > -5.0f;
                        col = border
                            ? new Color(0.82f, 0.52f, 0.06f, alpha)
                            : Color.Lerp(new Color(0.98f, 0.74f, 0.12f, alpha), new Color(1.0f, 0.94f, 0.42f, alpha), ny);
                    }
                    else
                    {
                        bool border = sd > -4.5f;
                        col = border
                            ? new Color(0.32f, 0.44f, 0.54f, alpha * 0.90f)
                            : new Color(0.10f, 0.18f, 0.25f, alpha * 0.78f);
                    }
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.spritePixelsPerUnit = 100f;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float SignedDistanceToPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.SqrMagnitude(p - v[0]);
            float s = 1f;
            int n = v.Length;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-5f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));

                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s *= -1f;
            }
            return s * Mathf.Sqrt(d);
        }

        private static Mesh SaveMeshAsset(string path, Mesh mesh)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.triangles = mesh.triangles;
                existing.uv = mesh.uv;
                existing.RecalculateNormals();
                existing.RecalculateBounds();
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Mesh BuildWheelRimMesh(int segments, float outerRadius, float innerRadius, float width)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            float halfW = width * 0.5f;

            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;

                Vector3 o0L = new Vector3(-halfW, Mathf.Cos(a0) * outerRadius, Mathf.Sin(a0) * outerRadius);
                Vector3 o1L = new Vector3(-halfW, Mathf.Cos(a1) * outerRadius, Mathf.Sin(a1) * outerRadius);
                Vector3 o0R = new Vector3(halfW, Mathf.Cos(a0) * outerRadius, Mathf.Sin(a0) * outerRadius);
                Vector3 o1R = new Vector3(halfW, Mathf.Cos(a1) * outerRadius, Mathf.Sin(a1) * outerRadius);

                Vector3 i0L = new Vector3(-halfW, Mathf.Cos(a0) * innerRadius, Mathf.Sin(a0) * innerRadius);
                Vector3 i1L = new Vector3(-halfW, Mathf.Cos(a1) * innerRadius, Mathf.Sin(a1) * innerRadius);
                Vector3 i0R = new Vector3(halfW, Mathf.Cos(a0) * innerRadius, Mathf.Sin(a0) * innerRadius);
                Vector3 i1R = new Vector3(halfW, Mathf.Cos(a1) * innerRadius, Mathf.Sin(a1) * innerRadius);

                // Outer face
                AddQuad(verts, tris, o0L, o1L, o1R, o0R);
                // Inner face
                AddQuad(verts, tris, i0R, i1R, i1L, i0L);
                // Left side
                AddQuad(verts, tris, i0L, i1L, o1L, o0L);
                // Right side
                AddQuad(verts, tris, o0R, o1R, i1R, i0R);
            }

            Mesh m = new Mesh { name = "Mesh_WheelRim" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildFacetedConeMesh(int sides, float radius, float height)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            Vector3 apex = new Vector3(0f, height, 0f);
            Vector3 baseCenter = Vector3.zero;

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);

                AddTri(verts, tris, p0, apex, p1);
                AddTri(verts, tris, baseCenter, p0, p1);
            }

            Mesh m = new Mesh { name = "Mesh_LowPolyCone" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildPitchedRoofMesh(float width, float height, float depth)
        {
            float hw = width * 0.5f;
            float hd = depth * 0.5f;

            Vector3 fl = new Vector3(-hw, 0f, -hd);
            Vector3 fr = new Vector3(hw, 0f, -hd);
            Vector3 bl = new Vector3(-hw, 0f, hd);
            Vector3 br = new Vector3(hw, 0f, hd);
            Vector3 ridgeF = new Vector3(0f, height, -hd);
            Vector3 ridgeB = new Vector3(0f, height, hd);

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            AddQuad(verts, tris, bl, ridgeB, ridgeF, fl); // Left slope (outward-up)
            AddQuad(verts, tris, ridgeF, ridgeB, br, fr); // Right slope (outward-up)
            AddTri(verts, tris, fl, ridgeF, fr);          // Front gable (-Z)
            AddTri(verts, tris, br, ridgeB, bl);          // Back gable (+Z)
            AddQuad(verts, tris, fl, fr, br, bl);         // Bottom (-Y)

            Mesh m = new Mesh { name = "Mesh_PitchedRoof" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLowPolyBoulderMesh()
        {
            Vector3[] raw =
            {
                new Vector3(0f, 0.7f, 0f),
                new Vector3(0.75f, 0.15f, 0.45f),
                new Vector3(-0.65f, 0.2f, 0.55f),
                new Vector3(-0.55f, 0.1f, -0.65f),
                new Vector3(0.65f, 0.25f, -0.55f),
                new Vector3(0f, -0.4f, 0f)
            };

            int[] idx =
            {
                0, 2, 1,
                0, 3, 2,
                0, 4, 3,
                0, 1, 4,
                5, 1, 2,
                5, 2, 3,
                5, 3, 4,
                5, 4, 1
            };

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < idx.Length; i += 3)
            {
                AddTri(verts, tris, raw[idx[i]], raw[idx[i + 1]], raw[idx[i + 2]]);
            }

            Mesh m = new Mesh { name = "Mesh_LowPolyRock" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildRiverPlaneMesh(int xSegments, int zSegments)
        {
            int xVerts = xSegments + 1;
            int zVerts = zSegments + 1;
            Vector3[] verts = new Vector3[xVerts * zVerts];
            Vector2[] uvs = new Vector2[xVerts * zVerts];
            Vector4[] tangents = new Vector4[xVerts * zVerts];
            int[] tris = new int[xSegments * zSegments * 6];

            for (int z = 0; z < zVerts; z++)
            {
                float tz = (float)z / zSegments;
                for (int x = 0; x < xVerts; x++)
                {
                    float tx = (float)x / xSegments;
                    int idx = z * xVerts + x;
                    verts[idx] = new Vector3(tx - 0.5f, 0f, tz - 0.5f);
                    uvs[idx] = new Vector2(tx, tz);
                    tangents[idx] = new Vector4(1f, 0f, 0f, 1f);
                }
            }

            int ti = 0;
            for (int z = 0; z < zSegments; z++)
            {
                for (int x = 0; x < xSegments; x++)
                {
                    int i0 = z * xVerts + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + xVerts;
                    int i3 = i2 + 1;

                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            Mesh m = new Mesh { name = "Mesh_RiverSurface" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.SetTangents(tangents);
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildRiverbedTroughMesh(int xSegments, int zSegments)
        {
            int xVerts = xSegments + 1;
            int zVerts = zSegments + 1;
            Vector3[] verts = new Vector3[xVerts * zVerts];
            Vector2[] uvs = new Vector2[xVerts * zVerts];
            int[] tris = new int[xSegments * zSegments * 6];

            for (int z = 0; z < zVerts; z++)
            {
                float tz = (float)z / zSegments;
                for (int x = 0; x < xVerts; x++)
                {
                    float tx = (float)x / xSegments;
                    float nx = (tx - 0.5f) * 2f; // -1 to +1
                    float absX = Mathf.Abs(nx);
                    // Taper raised side berms down near both ends (tz=0, tz=1) so branch junctions never clip across water
                    float endTaper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(tz, 1f - tz) / 0.18f));
                    float bankCrest = Mathf.Lerp(-0.025f, 0.025f, endTaper);
                    float y = absX < 0.72f
                        ? Mathf.Lerp(-0.14f, bankCrest, Mathf.Pow(absX / 0.72f, 2.0f))
                        : Mathf.Lerp(bankCrest, -0.18f, (absX - 0.72f) / 0.28f);
                    float px = nx * 0.76f;

                    int idx = z * xVerts + x;
                    verts[idx] = new Vector3(px, y, tz - 0.5f);
                    uvs[idx] = new Vector2(tx * 1.4f, tz * 3.0f);
                }
            }

            int ti = 0;
            for (int z = 0; z < zSegments; z++)
            {
                for (int x = 0; x < xSegments; x++)
                {
                    int i0 = z * xVerts + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + xVerts;
                    int i3 = i2 + 1;

                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            Mesh m = new Mesh { name = "Mesh_RiverbedTrough" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildValleyTerrainMesh()
        {
            int segX = 64, segZ = 64;
            float width = 38f, depth = 40f;
            int xVerts = segX + 1, zVerts = segZ + 1;
            Vector3[] verts = new Vector3[xVerts * zVerts];
            Vector2[] uvs = new Vector2[xVerts * zVerts];
            int[] tris = new int[segX * segZ * 6];

            for (int z = 0; z < zVerts; z++)
            {
                float tz = (float)z / segZ;
                float wz = (tz - 0.5f) * depth;
                for (int x = 0; x < xVerts; x++)
                {
                    float tx = (float)x / segX;
                    float wx = (tx - 0.5f) * width;

                    // Keep playable valley basin flat at y=0 so cottages, wheels, and riverbeds rest cleanly
                    float sideExcess = Mathf.Max(0f, Mathf.Abs(wx) - 6.8f);
                    float sideRise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sideExcess / 5.5f));
                    float hillWave = 0.65f + 0.35f * Mathf.Sin(wz * 0.42f + (wx > 0 ? 1.2f : -0.8f)) * Mathf.Cos(wx * 0.35f);
                    float y = sideRise * 3.2f * hillWave;

                    float backExcess = Mathf.Max(0f, wz - 9.8f);
                    float backRise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(backExcess / 6.0f));
                    y += backRise * 2.3f * (0.75f + 0.25f * Mathf.Sin(wx * 0.45f));

                    int idx = z * xVerts + x;
                    verts[idx] = new Vector3(wx, y, wz);
                    uvs[idx] = new Vector2(tx * 12f, tz * 12f);
                }
            }

            int ti = 0;
            for (int z = 0; z < segZ; z++)
            {
                for (int x = 0; x < segX; x++)
                {
                    int i0 = z * xVerts + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + xVerts;
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            Mesh m = new Mesh { name = "Mesh_ValleyTerrain" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildWaterDiscMesh(int segments)
        {
            Vector3[] verts = new Vector3[segments + 1];
            Vector2[] uvs = new Vector2[segments + 1];
            Vector4[] tangents = new Vector4[segments + 1];
            int[] tris = new int[segments * 3];

            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            tangents[0] = new Vector4(1f, 0f, 0f, 1f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang) * 0.5f;
                float cz = Mathf.Sin(ang) * 0.5f;
                verts[i + 1] = new Vector3(cx, 0f, cz);
                uvs[i + 1] = new Vector2(0.5f + cx, 0.5f + cz);
                tangents[i + 1] = new Vector4(1f, 0f, 0f, 1f);

                int next = (i + 1) % segments + 1;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next;
                tris[i * 3 + 2] = i + 1;
            }

            Mesh m = new Mesh { name = "Mesh_WaterDisc" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.SetTangents(tangents);
            m.RecalculateBounds();
            return m;
        }

        private static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddTri(verts, tris, a, b, c);
            AddTri(verts, tris, a, c, d);
        }

        private static GameObject BuildPineTreePrefab(Mesh coneMesh, Material woodMat, Material darkGreen, Material lightGreen)
        {
            GameObject root = new GameObject("PF_PineTree");
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(root.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            trunk.transform.localScale = new Vector3(0.28f, 0.45f, 0.28f);
            trunk.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(trunk.GetComponent<CapsuleCollider>());

            CreateMeshPart("Leaves_Bottom", root.transform, coneMesh, darkGreen, new Vector3(0f, 0.72f, 0f), new Vector3(1.2f, 1.0f, 1.2f));
            CreateMeshPart("Leaves_Mid", root.transform, coneMesh, lightGreen, new Vector3(0f, 1.35f, 0f), new Vector3(0.92f, 0.95f, 0.92f));
            CreateMeshPart("Leaves_Top", root.transform, coneMesh, darkGreen, new Vector3(0f, 1.92f, 0f), new Vector3(0.62f, 0.85f, 0.62f));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/PF_PineTree.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildVillageHousePrefab(
            Mesh roofMesh, Material wallMat, Material roofMat, Material woodMat, Material windowMat, Material concreteMat)
        {
            GameObject root = new GameObject("PF_VillageHouse");

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Walls";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            body.transform.localScale = new Vector3(1.30f, 1.16f, 1.35f);
            body.GetComponent<Renderer>().sharedMaterial = wallMat;

            CreateMeshPart("Roof", root.transform, roofMesh, roofMat, new Vector3(0f, 1.16f, 0f), Vector3.one);

            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Door";
            door.transform.SetParent(root.transform, false);
            door.transform.localPosition = new Vector3(0f, 0.35f, -0.68f);
            door.transform.localScale = new Vector3(0.32f, 0.60f, 0.08f);
            door.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(door.GetComponent<BoxCollider>());

            GameObject winL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            winL.name = "Window_L";
            winL.transform.SetParent(root.transform, false);
            winL.transform.localPosition = new Vector3(-0.38f, 0.72f, -0.68f);
            winL.transform.localScale = new Vector3(0.22f, 0.22f, 0.08f);
            winL.GetComponent<Renderer>().sharedMaterial = windowMat;
            Object.DestroyImmediate(winL.GetComponent<BoxCollider>());

            GameObject winR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            winR.name = "Window_R";
            winR.transform.SetParent(root.transform, false);
            winR.transform.localPosition = new Vector3(0.38f, 0.72f, -0.68f);
            winR.transform.localScale = new Vector3(0.22f, 0.22f, 0.08f);
            winR.GetComponent<Renderer>().sharedMaterial = windowMat;
            Object.DestroyImmediate(winR.GetComponent<BoxCollider>());

            GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chimney.name = "Chimney";
            chimney.transform.SetParent(root.transform, false);
            chimney.transform.localPosition = new Vector3(0.38f, 1.55f, 0.25f);
            chimney.transform.localScale = new Vector3(0.22f, 0.55f, 0.22f);
            chimney.GetComponent<Renderer>().sharedMaterial = concreteMat;
            Object.DestroyImmediate(chimney.GetComponent<BoxCollider>());

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/PF_VillageHouse.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildSnowMountainPrefab(Mesh coneMesh, Material mountainMat, Material snowMat)
        {
            GameObject root = new GameObject("PF_SnowMountain");
            CreateMeshPart("RockPeak", root.transform, coneMesh, mountainMat, Vector3.zero, new Vector3(4.2f, 3.8f, 4.2f));
            CreateMeshPart("SnowCap", root.transform, coneMesh, snowMat, new Vector3(0f, 3.15f, 0f), new Vector3(1.55f, 1.45f, 1.55f));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/PF_SnowMountain.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildRiverRockPrefab(Mesh rockMesh, Material rockMat)
        {
            GameObject root = new GameObject("PF_RiverRock");
            CreateMeshPart("Boulder", root.transform, rockMesh, rockMat, new Vector3(0f, 0.25f, 0f), new Vector3(0.75f, 0.65f, 0.75f));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabsDir + "/PF_RiverRock.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateMeshPart(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 scale)
        {
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
