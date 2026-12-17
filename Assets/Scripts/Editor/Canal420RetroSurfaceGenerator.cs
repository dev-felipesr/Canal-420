#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Canal420.Core;

namespace Canal420.EditorTools
{
    internal struct RetroSurfaceTextures
    {
        public Texture2D plaster;
        public Texture2D floorWood;
        public Texture2D woodGrain;
        public Texture2D tileGrid;
        public Texture2D sofaUpholstery;
        public Texture2D rugCarpet;
        public Texture2D bedQuilt;
        public Texture2D curtainLinen;
        public Texture2D woolCoat;
        public Texture2D mattePaperCarpet;
        public Texture2D brushedMetal;
        public Texture2D microWear;
    }

    internal struct GeneratedLightCookies
    {
        public Texture2D flashlight;
        public Texture2D ceilingPlafon;
        public Texture2D bankerHood;
        public Texture2D vanityBar;
        public Texture2D crtScreen;
        public Cubemap bedsideShade;
        public Cubemap floorShade;
    }

    /// <summary>
    /// Generates distinct, seamless, low-resolution (128x128) retro PS1/VHS diffuse surface textures
    /// tailored per physical material category (plaster, floorboards, wood veneer, ceramic tile,
    /// woven upholstery, tufted rug, quilted bed blanket, draped curtain linen, brushed wool cloth, matte paper).
    /// R carries height at linear mean 0.50, GB store wrapped derivatives so LowPolyDirtyLit preserves room exposure
    /// without requiring complex PBR maps.
    /// </summary>
    internal static class Canal420RetroSurfaceGenerator
    {
        public const string Folder = Canal420AssetPaths.RetroSurfaceTexturesFolder;
        private const int Size = 128;

        public static RetroSurfaceTextures GenerateAllAndLoad()
        {
            EnsureFolder();

            Texture2D plaster = SaveLinearTilePng("Tex_Retro_Plaster", BuildPlasterField());
            Texture2D floorWood = SaveLinearTilePng("Tex_Retro_FloorWood", BuildFloorWoodField());
            Texture2D woodGrain = SaveLinearTilePng("Tex_Retro_WoodGrain", BuildWoodGrainField());
            Texture2D tileGrid = SaveLinearTilePng("Tex_Retro_TileGrid", BuildTileGridField(), TileGridPrint);
            Texture2D sofaUpholstery = SaveLinearTilePng("Tex_Retro_SofaUpholstery", BuildSofaUpholsteryField());
            Texture2D rugCarpet = SaveLinearTilePng("Tex_Retro_RugCarpet", BuildRugCarpetField(), RugCarpetPrint);
            Texture2D bedQuilt = SaveLinearTilePng("Tex_Retro_BedQuilt", BuildBedQuiltField(), BedQuiltPrint);
            Texture2D curtainLinen = SaveLinearTilePng("Tex_Retro_CurtainLinen", BuildCurtainLinenField());
            Texture2D woolCoat = SaveLinearTilePng("Tex_Retro_WoolCoat", BuildWoolCoatField());
            Texture2D mattePaper = SaveLinearTilePng("Tex_Retro_MattePaperCarpet", BuildMattePaperCarpetField());
            Texture2D brushedMetal = SaveLinearTilePng("Tex_Retro_BrushedMetal", BuildBrushedMetalField());
            Texture2D microWear = SaveLinearTilePng("Tex_Retro_MicroWear", BuildMicroWearField());

            // Ensure every RetroSurface PNG (including legacy Tex_Retro_FabricWeave) stays Uncompressed with anisoLevel=4.
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                bool d = false;
                if (ti.sRGBTexture) { ti.sRGBTexture = false; d = true; }
                if (ti.anisoLevel != 4) { ti.anisoLevel = 4; d = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; d = true; }
                if (d) ti.SaveAndReimport();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return new RetroSurfaceTextures
            {
                plaster = plaster,
                floorWood = floorWood,
                woodGrain = woodGrain,
                tileGrid = tileGrid,
                sofaUpholstery = sofaUpholstery,
                rugCarpet = rugCarpet,
                bedQuilt = bedQuilt,
                curtainLinen = curtainLinen,
                woolCoat = woolCoat,
                mattePaperCarpet = mattePaper,
                brushedMetal = brushedMetal,
                microWear = microWear
            };
        }

        private static void EnsureFolder()
        {
            Canal420AssetPaths.EnsureFolderExists(Folder);
        }

        private static byte PackSlope(float delta) =>
            (byte)Mathf.Clamp(128 + Mathf.RoundToInt(127f * delta), 1, 255);

        // Printed decoration lives in alpha, independent of height and slope. The raised
        // glaze and the weave continue uninterrupted underneath the faded pigment.
        private static float SmoothStep01(float min, float max, float x)
        {
            float t = Mathf.InverseLerp(min, max, x);
            return t * t * (3f - 2f * t);
        }

        private static float TileGridPrint(int x, int y)
        {
            int tx = x / 32, ty = y / 32;
            if ((tx + 2 * ty) % 4 != 1) return 0f;
            float u = (x % 32 - 16f) / 16f, v = (y % 32 - 16f) / 16f;
            float r = Mathf.Sqrt(u * u + v * v);
            float lobes = Mathf.Cos(4f * Mathf.Atan2(v, u));
            float edge = Mathf.Abs(r - 0.40f - 0.19f * lobes);
            float petal = 1f - SmoothStep01(0.023f, 0.105f, edge);
            float pip = 1f - SmoothStep01(0.055f, 0.120f, r);
            float pinstripe = 1f - SmoothStep01(0.009f, 0.066f, Mathf.Abs(r - 0.73f + lobes * 0.046f));
            return Mathf.Max(petal, pip) + 0.68f * pinstripe;
        }

        private static float BedQuiltPrint(int x, int y)
        {
            // Offset the rows of tiny five-petal cotton prints by half a repeat.
            float u = ((x + 16 * (y / 32)) % 32 - 16f) / 16f;
            float v = (y % 32 - 16f) / 16f;
            float r = Mathf.Sqrt(u * u + v * v);
            float rim = 0.36f + 0.106f * Mathf.Cos(5f * Mathf.Atan2(v, u) + (y / 32) * 1.9f);
            return SmoothStep01(0.04f, 0.15f, r) * (1f - SmoothStep01(rim - 0.08f, rim, r));
        }

        private static float RugCarpetPrint(int x, int y)
        {
            // Stepped, loom-woven lozenges with a hollow center.
            int diamond = Mathf.Abs(x / 4 % 16 - 8) + Mathf.Abs(y / 4 % 16 - 8);
            return diamond == 6 || diamond == 2 ? 1f : (diamond == 4 ? 0.45f : 0f);
        }

        private static Texture2D SaveLinearTilePng(string fileName, float[] values, System.Func<int, int, float> print = null)
        {
            NormalizeMeanToHalf(values);

            Color32[] pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(values[i] * 255f), 0, 255);
                // Central differences wrap the tile. Linear filtering and mips then filter the slope too.
                int x = i % Size, row = i - x;
                float du = values[row + (x + 1) % Size] - values[row + (x + Size - 1) % Size];
                float dv = values[(i + Size) % values.Length] - values[(i + values.Length - Size) % values.Length];
                float coverage = print == null ? 0f : Mathf.Clamp01(print(x, i / Size)) * (0.82f + 0.18f * values[i]);
                pixels[i] = new Color32(v, PackSlope(du), PackSlope(dv), (byte)Mathf.RoundToInt(255f * (1f - coverage)));
            }

            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, linear: true);
            tex.name = fileName;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string assetPath = $"{Folder}/{fileName}.png";
            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (importer.sRGBTexture) { importer.sRGBTexture = false; dirty = true; }
                var alpha = print == null ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
                if (importer.alphaSource != alpha) { importer.alphaSource = alpha; dirty = true; }
                if (importer.alphaIsTransparency) { importer.alphaIsTransparency = false; dirty = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
                if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                if (importer.maxTextureSize != Size) { importer.maxTextureSize = Size; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void NormalizeMeanToHalf(float[] data)
        {
            double sum = 0.0;
            for (int i = 0; i < data.Length; i++)
                sum += data[i];
            float delta = 0.50f - (float)(sum / data.Length);
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.Clamp(data[i] + delta, 0.06f, 0.94f);
        }

        private static float TileNoise(int x, int y, int periodX, int periodY, int seed)
        {
            int ix = ((x % periodX) + periodX) % periodX;
            int iy = ((y % periodY) + periodY) % periodY;
            unchecked
            {
                uint h = (uint)(ix * 374761393 + iy * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        private static float SmoothTileNoise(float u, float v, int cellsX, int cellsY, int seed)
        {
            float fx = u * cellsX;
            float fy = v * cellsY;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            float n00 = TileNoise(x0, y0, cellsX, cellsY, seed);
            float n10 = TileNoise(x0 + 1, y0, cellsX, cellsY, seed);
            float n01 = TileNoise(x0, y0 + 1, cellsX, cellsY, seed);
            float n11 = TileNoise(x0 + 1, y0 + 1, cellsX, cellsY, seed);

            float nx0 = Mathf.Lerp(n00, n10, tx);
            float nx1 = Mathf.Lerp(n01, n11, tx);
            return Mathf.Lerp(nx0, nx1, ty);
        }

        // 1. Matte roller-painted 1990s Brazilian plaster wall (fine stucco stipple + soft aged clouding)
        internal static float[] BuildPlasterField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float cloud = SmoothTileNoise(u, v, 3, 3, 101) * 0.45f
                                + SmoothTileNoise(u, v, 7, 7, 103) * 0.35f
                                + SmoothTileNoise(u, v, 16, 16, 107) * 0.20f;
                    float stipple = SmoothTileNoise(u, v, 32, 32, 109) - 0.5f;
                    float microSand = TileNoise(x, y, Size, Size, 113) - 0.5f;

                    f[y * Size + x] = 0.50f
                                    + (cloud - 0.5f) * 0.28f
                                    + stipple * 0.16f
                                    + microSand * 0.14f;
                }
            }
            return f;
        }

        // 2. Staggered Brazilian hardwood floorboards (tábua corrida) with clean bevel joints & fine wood fiber
        internal static float[] BuildFloorWoodField()
        {
            float[] f = new float[Size * Size];
            const int plankRows = 4;
            int rowH = Size / plankRows;

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                int row = y / rowH;
                int localY = y % rowH;
                int jointX = ((row * 49 + 21) % Size);
                float rowTone = (TileNoise(row, 1, 16, 16, 201) - 0.5f) * 0.22f;

                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    bool isHorizSeam = localY == 0;
                    bool isHorizBevel = localY == 1 || localY == rowH - 1;
                    int dxJoint = Mathf.Min(Mathf.Abs(x - jointX), Size - Mathf.Abs(x - jointX));
                    bool isVertSeam = dxJoint == 0;

                    float segTone = (x >= jointX) ? 0.055f : -0.055f;
                    float warp = (SmoothTileNoise(u, v, 4, 8, 209) - 0.5f) * 0.045f;
                    float grain = SmoothTileNoise(u, v + warp, 3, 28, 211) * 0.62f
                                + SmoothTileNoise(u, v, 6, 56, 217) * 0.38f;
                    float pore = TileNoise(x, y, Size, Size, 227) - 0.5f;

                    float val = 0.52f + rowTone + segTone
                              + (grain - 0.5f) * 0.26f
                              + pore * 0.05f;

                    if (isHorizSeam) val -= 0.34f;
                    else if (isVertSeam) val -= 0.26f;
                    else if (isHorizBevel) val -= 0.06f;

                    f[y * Size + x] = val;
                }
            }
            return f;
        }

        // 3. Crisp vertical imbuia/walnut wood veneer grain for doors, cabinets, tables, baseboards
        internal static float[] BuildWoodGrainField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float warp = (SmoothTileNoise(u, v, 3, 2, 307) - 0.5f) * 0.065f
                               + (SmoothTileNoise(u, v, 7, 4, 309) - 0.5f) * 0.025f;
                    float uw = u + warp;
                    float ringWave = Mathf.Sin(uw * Mathf.PI * 18f + Mathf.Sin(v * Mathf.PI * 2f) * 0.65f);
                    // Sharper latewood bands with smoother earlywood between them
                    float ring = Mathf.Pow(0.5f + 0.5f * ringWave, 1.55f);
                    float fineFiber = SmoothTileNoise(uw, v, 56, 6, 311);
                    float fineStreak = (TileNoise(x, y / 4, Size, Size / 4, 317) - 0.5f) * 0.09f;
                    float microPore = (TileNoise(x, y, Size, Size, 313) - 0.5f) * 0.055f;

                    f[y * Size + x] = 0.50f
                                    + (ring - 0.45f) * 0.24f
                                    + (fineFiber - 0.5f) * 0.18f
                                    + fineStreak
                                    + microPore;
                }
            }
            return f;
        }

        // 4. Clean 4x4 1990s ceramic square tile grid with thin recessed grout & subtle porcelain glaze
        internal static float[] BuildTileGridField()
        {
            float[] f = new float[Size * Size];
            const int tiles = 4;
            int cell = Size / tiles;

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                int ty = y / cell;
                int ly = y % cell;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    int tx = x / cell;
                    int lx = x % cell;

                    bool grout = lx == 0 || ly == 0;
                    bool bevel = !grout && (lx == 1 || ly == 1 || lx == cell - 1 || ly == cell - 1);

                    float tileTone = (TileNoise(tx, ty, tiles, tiles, 401) - 0.5f) * 0.09f;
                    float glaze = (SmoothTileNoise(u, v, 6, 6, 409) - 0.5f) * 0.12f;
                    float micro = (TileNoise(x, y, Size, Size, 419) - 0.5f) * 0.035f;

                    float val = 0.53f + tileTone + glaze + micro;
                    if (grout) val = 0.115f + micro + (SmoothTileNoise(u, v, 11, 11, 423) - 0.5f) * 0.065f;
                    else if (bevel) val -= 0.086f;

                    f[y * Size + x] = val;
                }
            }
            return f;
        }

        // 5. Genuine soft woven sofa/armchair chenille-tweed upholstery (fine irregular micro-threads, zero blocky zigzag)
        internal static float[] BuildSofaUpholsteryField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                float weftSlub = (TileNoise(1, y, 4, Size, 521) - 0.5f) * 0.13f;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float warpSlub = (TileNoise(x, 1, Size, 4, 523) - 0.5f) * 0.11f;

                    // Authentic fine 2px plain linen/chenille weave modulated by organic slub threads
                    bool cross = ((x + y) & 1) == 0;
                    float microWeave = cross ? 0.045f : -0.045f;
                    float softWarp = (SmoothTileNoise(u, v, 48, 8, 531) - 0.5f) * 0.14f;
                    float softWeft = (SmoothTileNoise(u, v, 8, 48, 541) - 0.5f) * 0.14f;
                    float clothWear = (SmoothTileNoise(u, v, 5, 5, 547) - 0.5f) * 0.22f;
                    float nap = (TileNoise(x, y, Size, Size, 557) - 0.5f) * 0.08f;

                    f[y * Size + x] = 0.50f + microWeave + weftSlub * 0.6f + warpSlub * 0.6f
                                    + softWarp + softWeft + clothWear + nap;
                }
            }
            return f;
        }

        // 6. Authentic low-pile tufted/braided woven rug carpet (distinct horizontal yarn rows + pile tuft speckle)
        internal static float[] BuildRugCarpetField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                int rowBand = y % 4;
                float braidedRow = rowBand == 0 ? -0.10f : (rowBand == 2 ? 0.08f : 0.01f);
                float rowShade = (TileNoise(3, y / 4, 8, Size / 4, 601) - 0.5f) * 0.10f;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    int knot = (x + (y / 4) * 2) % 6;
                    float knotBump = (knot == 0 ? -0.07f : (knot == 3 ? 0.06f : 0f));
                    float pileNoise = (SmoothTileNoise(u, v, 32, 32, 607) - 0.5f) * 0.18f;
                    float trafficWear = (SmoothTileNoise(u, v, 4, 4, 613) - 0.5f) * 0.22f;
                    float fuzz = (TileNoise(x, y, Size, Size, 617) - 0.5f) * 0.14f;

                    f[y * Size + x] = 0.50f + braidedRow + rowShade + knotBump + pileNoise + trafficWear + fuzz;
                }
            }
            return f;
        }

        // 7. Soft quilted cotton bed blanket / bedspread (subtle stitched diamond quilting + gentle fabric folds)
        internal static float[] BuildBedQuiltField()
        {
            float[] f = new float[Size * Size];
            const int cell = 32;
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    // Diagonal quilt seam coordinates (seamless on 128x128 with period 32)
                    int d1 = ((x + y) % cell + cell) % cell;
                    int d2 = ((x - y) % cell + cell) % cell;
                    float dist1 = Mathf.Min(d1, cell - d1) / (cell * 0.5f); // 0 at seam, 1 at diamond center
                    float dist2 = Mathf.Min(d2, cell - d2) / (cell * 0.5f);
                    float seamDist = Mathf.Min(dist1, dist2);

                    // Soft pillowing puff inside each diamond + symmetric dashed stitch along BOTH diagonals
                    float puff = Mathf.Sin(Mathf.Clamp01(dist1) * Mathf.PI * 0.5f)
                               * Mathf.Sin(Mathf.Clamp01(dist2) * Mathf.PI * 0.5f);
                    int alongCoord = dist1 < dist2 ? (x - y) : (x + y);
                    bool stitchDash = ((alongCoord & 3) < 2);
                    float stitchCrease = seamDist < 0.075f ? (stitchDash ? -0.14f : -0.045f) : 0f;

                    float wrinkle = (SmoothTileNoise(u, v, 5, 5, 701) - 0.5f) * 0.24f;
                    float cotton = (SmoothTileNoise(u, v, 36, 36, 709) - 0.5f) * 0.10f
                                 + (TileNoise(x, y, Size, Size, 719) - 0.5f) * 0.055f;

                    f[y * Size + x] = 0.45f + puff * 0.14f + stitchCrease + wrinkle + cotton;
                }
            }
            return f;
        }

        // 8. Vertical woven linen curtain drape (soft vertical gravity folds + fine vertical slub threads)
        internal static float[] BuildCurtainLinenField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                float crossThread = (TileNoise(2, y, 4, Size, 809) - 0.5f) * 0.06f;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float verticalFold = Mathf.Sin(u * Mathf.PI * 6f + (SmoothTileNoise(u, v, 4, 4, 811) - 0.5f) * 0.9f) * 0.14f;
                    float verticalSlub = (SmoothTileNoise(u, v, 42, 6, 821) - 0.5f) * 0.22f;
                    float linenWeave = ((x & 1) == 0 ? 0.03f : -0.03f) + crossThread;
                    float grain = (TileNoise(x, y, Size, Size, 827) - 0.5f) * 0.05f;

                    f[y * Size + x] = 0.50f + verticalFold + verticalSlub + linenWeave + grain;
                }
            }
            return f;
        }

        // 9. Brushed heathered wool / worn cotton garment cloth (for Margaret's coat, shirts, trousers, nightgown)
        internal static float[] BuildWoolCoatField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    // Subtle diagonal twill + heathered wool fleece mottling
                    int twill = ((x + y) % 3);
                    float twillStep = twill == 0 ? -0.045f : (twill == 1 ? 0.035f : 0.01f);
                    float heather = (SmoothTileNoise(u, v, 14, 14, 907) - 0.5f) * 0.20f
                                  + (SmoothTileNoise(u, v, 32, 32, 911) - 0.5f) * 0.14f;
                    float drape = (SmoothTileNoise(u, v, 4, 6, 919) - 0.5f) * 0.18f;
                    float woolFiber = (TileNoise(x, y, Size, Size, 929) - 0.5f) * 0.10f;

                    f[y * Size + x] = 0.50f + twillStep + heather + drape + woolFiber;
                }
            }
            return f;
        }

        // 10. Delicate matte fibrous paper / kraft folder texture
        internal static float[] BuildMattePaperCarpetField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float pulp = (SmoothTileNoise(u, v, 8, 8, 1009) - 0.5f) * 0.16f
                               + (SmoothTileNoise(u, v, 24, 24, 1013) - 0.5f) * 0.12f;
                    float fiber = (TileNoise(x, y, Size, Size, 1019) - 0.5f) * 0.12f;

                    f[y * Size + x] = 0.50f + pulp + fiber;
                }
            }
            return f;
        }

        // 11. Directional hairline brushed metal streaks + subtle patina mottling & tiny pitting
        internal static float[] BuildBrushedMetalField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                float rowStreak = (TileNoise(1, y, 4, Size, 1103) - 0.5f) * 0.14f;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float hairline = (SmoothTileNoise(u, v, 4, 56, 1109) - 0.5f) * 0.24f;
                    float longScratch = (TileNoise(x / 6, y, Size / 6, Size, 1117) - 0.5f) * 0.12f;
                    float patina = (SmoothTileNoise(u, v, 6, 6, 1123) - 0.5f) * 0.16f;
                    float pitSample = TileNoise(x, y, Size, Size, 1129);
                    float pitting = pitSample < 0.025f ? -0.18f : (pitSample - 0.5f) * 0.04f;

                    f[y * Size + x] = 0.50f + rowStreak + hairline + longScratch + patina + pitting;
                }
            }
            return f;
        }

        // 12. Ultra-fine mottled scuff & pebble grain for glazed porcelain and 1990s ABS plastic
        internal static float[] BuildMicroWearField()
        {
            float[] f = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float mottle = (SmoothTileNoise(u, v, 6, 6, 1201) - 0.5f) * 0.22f
                                 + (SmoothTileNoise(u, v, 18, 18, 1213) - 0.5f) * 0.18f;
                    float pebble = (SmoothTileNoise(u, v, 36, 36, 1217) - 0.5f) * 0.12f;
                    float microSpeckle = (TileNoise(x, y, Size, Size, 1223) - 0.5f) * 0.09f;

                    f[y * Size + x] = 0.50f + mottle + pebble + microSpeckle;
                }
            }
            return f;
        }
    }

    public static class Canal420LightCookieGenerator
    {
        public const string Folder = Canal420AssetPaths.GeneratedTexturesFolder;
        public const string FlashlightCookiePath = Folder + "/Tex_Cookie_Flashlight.png";
        public const string CeilingPlafonCookiePath = Folder + "/Tex_Cookie_CeilingPlafon.png";
        public const string BankerHoodCookiePath = Folder + "/Tex_Cookie_BankerHood.png";

        private const int CookieSize = 256;

        internal static GeneratedLightCookies GenerateAllAndLoad()
        {
            EnsureFolder();

            Texture2D flashlight = SaveSpotCookiePng("Tex_Cookie_Flashlight", BuildFlashlightCookieField());
            Texture2D ceilingPlafon = SaveSpotCookiePng("Tex_Cookie_CeilingPlafon", BuildCeilingPlafonCookieField());
            Texture2D bankerHood = SaveSpotCookiePng("Tex_Cookie_BankerHood", BuildBankerHoodCookieField());
            Texture2D vanity = SaveSpotCookiePng("Tex_Cookie_VanityBar", SpotField((u, v) =>
                Mathf.Exp(-1.10f * u * u * (0.70f + 0.30f * u * u) - 2.85f * v * v)));
            Texture2D crt = SaveSpotCookiePng("Tex_Cookie_CRT", SpotField((u, v) =>
                Mathf.Exp(-1.05f * u * u - 1.85f * v * v)));
            Vector2 bedsideFlux = Canal420.Effects.AtmosphericParticlesController.BedsideTransmission;
            Vector2 floorFlux = Canal420.Effects.AtmosphericParticlesController.FloorTransmission;
            Cubemap bedside = SaveShadeCookie("Tex_Cookie_Abajur", 0.051f, 0.11f, 0.067f, 0.064f, 0.063f, bedsideFlux.x, bedsideFlux.y);
            Cubemap floor = SaveShadeCookie("Tex_Cookie_Coluna", 0.14f, 0.188f, 0.14f, 0.14f, 0.074f, floorFlux.x, floorFlux.y);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return new GeneratedLightCookies
            {
                flashlight = flashlight,
                ceilingPlafon = ceilingPlafon,
                bankerHood = bankerHood,
                vanityBar = vanity,
                crtScreen = crt,
                bedsideShade = bedside,
                floorShade = floor
            };
        }

        private static void EnsureFolder()
        {
            Canal420AssetPaths.EnsureFolderExists(Folder);
        }

        private static Texture2D SaveSpotCookiePng(string fileName, float[] values)
        {
            Color32[] pixels = new Color32[CookieSize * CookieSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(values[i]) * 255f), 0, 255);
                pixels[i] = new Color32(v, v, v, v);
            }

            Texture2D tex = new Texture2D(CookieSize, CookieSize, TextureFormat.RGBA32, false, linear: true);
            tex.name = fileName;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);

            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string assetPath = $"{Folder}/{fileName}.png";
            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Cookie) { importer.textureType = TextureImporterType.Cookie; dirty = true; }
                if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
                if (importer.sRGBTexture) { importer.sRGBTexture = false; dirty = true; }
                if (importer.alphaSource != TextureImporterAlphaSource.FromGrayScale) { importer.alphaSource = TextureImporterAlphaSource.FromGrayScale; dirty = true; }
                if (importer.alphaIsTransparency) { importer.alphaIsTransparency = false; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (importer.maxTextureSize != CookieSize) { importer.maxTextureSize = CookieSize; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) importer.SaveAndReimport();

                // TextureImporterCookieLightType is internal in Unity 6; enforce Spot (0) via SerializedObject.
                using (SerializedObject serializedImporter = new SerializedObject(importer))
                {
                    SerializedProperty cookieLightTypeProp = serializedImporter.FindProperty("cookieLightType");
                    if (cookieLightTypeProp != null && cookieLightTypeProp.intValue != 0)
                    {
                        cookieLightTypeProp.intValue = 0;
                        serializedImporter.ApplyModifiedPropertiesWithoutUndo();
                        importer.SaveAndReimport();
                    }
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static float SmoothStep01(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        private static float SmoothPolarNoise(float u, float v, float scale, int seed)
        {
            float fx = (u * 0.5f + 0.5f) * scale;
            float fy = (v * 0.5f + 0.5f) * scale;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            float n00 = Hash2D(x0, y0, seed);
            float n10 = Hash2D(x0 + 1, y0, seed);
            float n01 = Hash2D(x0, y0 + 1, seed);
            float n11 = Hash2D(x0 + 1, y0 + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, tx), Mathf.Lerp(n01, n11, tx), ty);
        }

        // Calibrate the two escape angles from each bulb to the inner rims (metres).
        // A finite filament and the weave soften the transition to lateral transmission.
        private static Cubemap SaveShadeCookie(string name, float lowerHeight, float lowerRadius,
            float upperHeight, float upperRadius, float cloth, float lowerFlux, float upperFlux)
        {
            const int size = 64;
            string path = $"{Folder}/{name}.asset";
            Cubemap cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if (cube == null)
            {
                cube = new Cubemap(size, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                    UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain) { name = name };
                AssetDatabase.CreateAsset(cube, path);
            }
            cube.filterMode = FilterMode.Bilinear;
            cube.wrapMode = TextureWrapMode.Clamp;
            float lower = lowerHeight / Mathf.Sqrt(lowerHeight * lowerHeight + lowerRadius * lowerRadius);
            float upper = upperHeight / Mathf.Sqrt(upperHeight * upperHeight + upperRadius * upperRadius);
            Color[] pixels = new Color[size * size];
            for (int face = 0; face < 6; face++)
            {
                var side = (CubemapFace)face;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * (2f / size) - 1f;
                    float v = (y + 0.5f) * (2f / size) - 1f;
                    float axis = side == CubemapFace.PositiveY ? 1f : side == CubemapFace.NegativeY ? -1f : -v;
                    float elevation = axis / Mathf.Sqrt(1f + u * u + v * v);
                    float down = SmoothStep01(lower - 0.31f, lower + 0.29f, -elevation);
                    float up = SmoothStep01(upper - 0.33f, upper + 0.23f, elevation);
                    // Restrained upper escape flux prevents scorching plaster walls only 17-26cm behind
                    // the shade while keeping a warm linen glow and usable downward pool.
                    float flux = cloth + (lowerFlux - cloth) * down + (upperFlux - cloth) * up;
                    pixels[y * size + x] = Color.white * flux;
                }
                cube.SetPixels(pixels, side);
            }
            cube.Apply(true, false);
            EditorUtility.SetDirty(cube);
            return cube;
        }

        private static float[] SpotField(Func<float, float, float> profile)
        {
            float[] pixels = new float[CookieSize * CookieSize];
            for (int y = 0; y < CookieSize; y++)
            for (int x = 0; x < CookieSize; x++)
            {
                float u = (x + 0.5f) * (2f / CookieSize) - 1f;
                float v = (y + 0.5f) * (2f / CookieSize) - 1f;
                float edge = 1f - SmoothStep01(0.56f, 0.99f, u * u + v * v);
                pixels[y * CookieSize + x] = Mathf.Clamp01(profile(u, v) * edge);
            }
            return pixels;
        }

        internal static float[] BuildFlashlightCookieField() => SpotField((u, v) =>
        {
            // Slightly off-axis incandescent filament, parabolic reflector and faint lens ring;
            // hotspot peak balanced so close white plaster/paper stays below optical bloom threshold.
            float r2 = u * u + v * v;
            float core = (u - 0.014f) * (u - 0.014f) + (v + 0.009f) * (v + 0.009f);
            float shoulder = Mathf.Sqrt(r2) - 0.49f;
            float glass = 0.965f + 0.07f * SmoothPolarNoise(u, v, 8f, 420);
            return (0.45f * Mathf.Exp(-8.2f * core) + 0.37f * Mathf.Exp(-1.9f * r2)
                + 0.035f * Mathf.Exp(-66f * shoulder * shoulder)) * glass;
        });

        internal static float[] BuildCeilingPlafonCookieField() => SpotField((u, v) =>
        {
            // The spot already squares the angular fade. Let the frosted glass
            // transmit its shoulders instead of applying a second narrow beam.
            float r2 = u * u + v * v;
            float angle = Mathf.Atan2(v, u);
            float rimMask = SmoothStep01(0.46f, 0.88f, r2);
            float clips = 1f - 0.055f * rimMask * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(3f * angle)), 6f);
            return (0.93f + 0.06f * SmoothStep01(0.025f, 0.34f, r2))
                * clips
                * (0.975f + 0.05f * SmoothPolarNoise(u, v, 4f, 94));
        });

        internal static float[] BuildBankerHoodCookieField() => SpotField((u, v) =>
        {
            // Local X follows the long edge of the green hood; baffle rear lip cleanly over the desk.
            float u2 = u * u;
            return Mathf.Exp(-1.40f * u2 * u2 - 3.85f * v * v) * (0.88f + 0.12f * v);
        });
    }
}
#endif
