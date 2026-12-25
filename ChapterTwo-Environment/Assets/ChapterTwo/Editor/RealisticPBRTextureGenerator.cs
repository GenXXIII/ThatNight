using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterTwo.Editor
{
    /// <summary>
    /// Generates and imports seamless 512x512 realistic PBR texture sets (Albedo + NormalMap)
    /// into Assets/ChapterTwo/Resources/ChapterTwo/RealisticPBR/ and mirrors key 1K AmbientCG
    /// photo PBR packs into Resources so both Edit Mode scene sync and Play Mode share the
    /// exact same realistic materials with zero smooth untextured cartoon surfaces.
    /// </summary>
    public static class RealisticPBRTextureGenerator
    {
        public const string OutDir = "Assets/ChapterTwo/Resources/ChapterTwo/RealisticPBR";
        const int Size = 512;

        [MenuItem("THAT NIGHT/Chapter 2/Generate Realistic PBR Textures")]
        public static void EnsureAllTextures()
        {
            EnsureFolders();
            MirrorAmbientCGPacks();

            bool anyWritten = false;
            anyWritten |= GeneratePair("CeramicPorcelain", BuildCeramicPorcelain, 1.35f);
            anyWritten |= GeneratePair("CarPaintWeathered", BuildCarPaintWeathered, 1.15f);
            anyWritten |= GeneratePair("TireRubberTread", BuildTireRubberTread, 2.8f);
            anyWritten |= GeneratePair("CarGrilleMesh", BuildCarGrilleMesh, 3.2f);
            anyWritten |= GeneratePair("PebbledLeather", BuildPebbledLeather, 2.2f);
            anyWritten |= GeneratePair("PlasterStucco", BuildPlasterStucco, 1.75f);
            anyWritten |= GeneratePair("CorrugatedMetal", BuildCorrugatedMetal, 3.4f);
            anyWritten |= GeneratePair("DarkGranite", BuildDarkGranite, 1.4f);
            anyWritten |= GeneratePair("PaperFiber", BuildPaperFiber, 1.1f);
            anyWritten |= GeneratePair("EarthenwareClay", BuildEarthenwareClay, 2.1f);
            anyWritten |= GeneratePair("BambooCane", BuildBambooCane, 2.3f);
            anyWritten |= GeneratePair("OrganicFoliage", BuildOrganicFoliage, 1.85f);
            anyWritten |= GeneratePair("WaxCandle", BuildWaxCandle, 1.25f);
            anyWritten |= GeneratePair("TintedCarGlass", BuildTintedCarGlass, 0.85f);
            anyWritten |= GeneratePair("BrewedCoffee", BuildBrewedCoffee, 0.9f);

            if (anyWritten)
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAllImporters();
        }

        static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/ChapterTwo/Resources",
                "Assets/ChapterTwo/Resources/ChapterTwo",
                OutDir
            };
            foreach (string d in dirs)
            {
                if (AssetDatabase.IsValidFolder(d)) continue;
                AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
            }
        }

        static void MirrorAmbientCGPacks()
        {
            var copies = new (string src, string dst)[]
            {
                ("Assets/ChapterOne/Textures/RoofingTiles014B/RoofingTiles014B_1K-JPG_Color.jpg", OutDir + "/RoofingTiles014B_Color.jpg"),
                ("Assets/ChapterOne/Textures/RoofingTiles014B/RoofingTiles014B_1K-JPG_NormalGL.jpg", OutDir + "/RoofingTiles014B_Normal.jpg"),
                ("Assets/ChapterOne/Textures/WoodFloor051/WoodFloor051_1K-JPG_Color.jpg", OutDir + "/WoodFloor051_Color.jpg"),
                ("Assets/ChapterOne/Textures/WoodFloor051/WoodFloor051_1K-JPG_NormalGL.jpg", OutDir + "/WoodFloor051_Normal.jpg"),
                ("Assets/ChapterOne/Textures/Ground037/Ground037_1K-JPG_Color.jpg", OutDir + "/Ground037_Color.jpg"),
                ("Assets/ChapterOne/Textures/Ground037/Ground037_1K-JPG_NormalGL.jpg", OutDir + "/Ground037_Normal.jpg"),
                ("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_Color.jpg", OutDir + "/Ground054_Color.jpg"),
                ("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_NormalGL.jpg", OutDir + "/Ground054_Normal.jpg"),
                ("Assets/ChapterOne/Textures/Ground084/Ground084_1K-JPG_Color.jpg", OutDir + "/Ground084_Color.jpg"),
                ("Assets/ChapterOne/Textures/Ground084/Ground084_1K-JPG_NormalGL.jpg", OutDir + "/Ground084_Normal.jpg")
            };

            bool copied = false;
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            foreach (var (src, dst) in copies)
            {
                string absSrc = Path.Combine(projectRoot, src);
                string absDst = Path.Combine(projectRoot, dst);
                if (File.Exists(absSrc) && !File.Exists(absDst))
                {
                    File.Copy(absSrc, absDst, overwrite: false);
                    copied = true;
                }
            }
            if (copied)
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        static void ConfigureAllImporters()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string absOut = Path.Combine(projectRoot, OutDir);
            if (!Directory.Exists(absOut)) return;

            bool reimported = false;
            foreach (string file in Directory.GetFiles(absOut))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string rel = (OutDir + "/" + Path.GetFileName(file)).Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(rel) as TextureImporter;
                if (!ti) continue;
                string fileName = Path.GetFileNameWithoutExtension(file);
                bool isNormal = fileName.EndsWith("_Normal", StringComparison.OrdinalIgnoreCase);
                bool isCutout = fileName.Equals("RealisticGrassClump_Color", StringComparison.OrdinalIgnoreCase)
                             || fileName.Equals("RealisticPalmFrond_Color", StringComparison.OrdinalIgnoreCase)
                             || fileName.Equals("RealisticTropicalBush_Color", StringComparison.OrdinalIgnoreCase);
                bool isCutoutNorm = fileName.Equals("RealisticGrassClump_Normal", StringComparison.OrdinalIgnoreCase)
                                 || fileName.Equals("RealisticPalmFrond_Normal", StringComparison.OrdinalIgnoreCase)
                                 || fileName.Equals("RealisticTropicalBush_Normal", StringComparison.OrdinalIgnoreCase);
                bool dirty = false;
                if (isNormal && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    dirty = true;
                }
                else if (!isNormal && ti.textureType != TextureImporterType.Default)
                {
                    ti.textureType = TextureImporterType.Default;
                    dirty = true;
                }
                TextureWrapMode wantWrap = (isCutout || isCutoutNorm) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (ti.wrapMode != wantWrap) { ti.wrapMode = wantWrap; dirty = true; }
                if (isCutout)
                {
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    if (!ti.mipMapsPreserveCoverage) { ti.mipMapsPreserveCoverage = true; dirty = true; }
                    if (Mathf.Abs(ti.alphaTestReferenceValue - 0.36f) > 0.01f) { ti.alphaTestReferenceValue = 0.36f; dirty = true; }
                }
                if (ti.anisoLevel < 6) { ti.anisoLevel = 8; dirty = true; }
                if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
                if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; dirty = true; }
                if (dirty)
                {
                    ti.SaveAndReimport();
                    reimported = true;
                }
            }
            if (reimported) AssetDatabase.SaveAssets();
        }

        delegate void SurfaceBuilder(float u, float v, out Color albedo, out float height);

        static bool GeneratePair(string baseName, SurfaceBuilder builder, float normalStrength)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string colorRel = OutDir + "/" + baseName + "_Color.png";
            string normalRel = OutDir + "/" + baseName + "_Normal.png";
            string colorAbs = Path.Combine(projectRoot, colorRel);
            string normalAbs = Path.Combine(projectRoot, normalRel);
            if (File.Exists(colorAbs) && File.Exists(normalAbs)) return false;

            var albedos = new Color[Size * Size];
            var heights = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    builder(u, v, out Color c, out float h);
                    int idx = y * Size + x;
                    albedos[idx] = c;
                    heights[idx] = h;
                }
            }

            var colorTex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            colorTex.SetPixels(albedos);
            colorTex.Apply(false, false);
            File.WriteAllBytes(colorAbs, colorTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(colorTex);

            var normals = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                int ym = (y - 1 + Size) % Size;
                int yp = (y + 1) % Size;
                for (int x = 0; x < Size; x++)
                {
                    int xm = (x - 1 + Size) % Size;
                    int xp = (x + 1) % Size;
                    float hl = heights[y * Size + xm];
                    float hr = heights[y * Size + xp];
                    float hd = heights[ym * Size + x];
                    float hu = heights[yp * Size + x];
                    float dx = (hl - hr) * normalStrength;
                    float dy = (hd - hu) * normalStrength;
                    Vector3 n = new Vector3(dx, dy, 1f).normalized;
                    normals[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            var normTex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            normTex.SetPixels(normals);
            normTex.Apply(false, false);
            File.WriteAllBytes(normalAbs, normTex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(normTex);
            return true;
        }

        // Seamless tileable hash & value noise helpers (period = int cell count)
        static float Hash2(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00FFFFFFu) / 16777215f;
        }

        static float TileNoise(float u, float v, int period, int seed)
        {
            float fx = u * period;
            float fy = v * period;
            int x0 = ((int)Mathf.Floor(fx)) % period; if (x0 < 0) x0 += period;
            int y0 = ((int)Mathf.Floor(fy)) % period; if (y0 < 0) y0 += period;
            int x1 = (x0 + 1) % period;
            int y1 = (y0 + 1) % period;
            float tx = fx - Mathf.Floor(fx);
            float ty = fy - Mathf.Floor(fy);
            float sx = tx * tx * (3f - 2f * tx);
            float sy = ty * ty * (3f - 2f * ty);
            float a = Hash2(x0, y0, seed);
            float b = Hash2(x1, y0, seed);
            float c = Hash2(x0, y1, seed);
            float d = Hash2(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int p = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += TileNoise(u, v, p, seed + i * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                p *= 2;
            }
            return sum / norm;
        }

        // 1. Handcrafted speckled glazed stoneware / porcelain ceramic (cups, mugs, vases, bowls)
        static void BuildCeramicPorcelain(float u, float v, out Color c, out float h)
        {
            float baseTone = Fbm(u, v, 6, 4, 11);
            float wheelRing = Mathf.Sin(v * Mathf.PI * 2f * 26f + baseTone * 2.1f) * 0.5f + 0.5f;
            float microPore = TileNoise(u, v, 64, 43);
            float speckle = TileNoise(u, v, 96, 89);
            float fleck = speckle > 0.945f ? (speckle - 0.945f) * 14f : 0f;
            float glaze = 0.87f + (baseTone - 0.5f) * 0.08f + (wheelRing - 0.5f) * 0.025f - fleck * 0.24f;
            c = new Color(glaze, glaze * 0.985f, glaze * 0.955f);
            h = baseTone * 0.35f + wheelRing * 0.28f + microPore * 0.25f - fleck * 0.18f;
        }

        // 2. Weathered automotive metallic paint with micro-flake & clearcoat orange-peel + light road dust
        static void BuildCarPaintWeathered(float u, float v, out Color c, out float h)
        {
            float macro = Fbm(u, v, 6, 4, 101);
            float flake = TileNoise(u, v, 128, 137);
            float peel = Fbm(u, v, 24, 3, 173);
            float dust = Mathf.Clamp01((Fbm(u, v, 10, 4, 211) - 0.56f) * 2.8f);
            float scratch = Mathf.Clamp01((Mathf.Abs(TileNoise(u * 3f, v * 0.5f, 32, 241) - 0.5f) < 0.012f ? 1f : 0f) * 0.35f);
            float val = 0.86f + (macro - 0.5f) * 0.12f + (flake - 0.5f) * 0.09f + dust * 0.06f + scratch * 0.07f;
            c = new Color(val + dust * 0.06f, val + dust * 0.025f, val - dust * 0.035f);
            h = peel * 0.55f + flake * 0.20f + dust * 0.25f - scratch * 0.22f;
        }

        // 3. Sculpted dark vulcanized rubber tire tread & sidewall micro-grain
        static void BuildTireRubberTread(float u, float v, out Color c, out float h)
        {
            float grain = Fbm(u, v, 32, 4, 307);
            float rib = Mathf.Sin(u * Mathf.PI * 2f * 16f) > -0.35f ? 1f : 0f;
            float chevron = Mathf.Sin((u * 12f + Mathf.Abs(Mathf.Repeat(v * 2f, 1f) - 0.5f) * 8f) * Mathf.PI * 2f) > -0.25f ? 1f : 0f;
            float tread = Mathf.Lerp(rib, chevron, 0.55f);
            float dusty = Mathf.Clamp01((1f - tread) * 0.45f + (grain - 0.5f) * 0.35f);
            float val = 0.52f + tread * 0.18f + (grain - 0.5f) * 0.18f + dusty * 0.14f;
            c = new Color(val * 1.03f, val * 0.99f, val * 0.94f);
            h = tread * 0.68f + grain * 0.32f;
        }

        // 4. Automotive slatted / honeycomb dark radiator grille
        static void BuildCarGrilleMesh(float u, float v, out Color c, out float h)
        {
            float slat = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 2f * 12f));
            float vert = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f * 18f));
            float bar = Mathf.Max(slat > 0.72f ? 1f : 0f, vert > 0.84f ? 0.85f : 0f);
            float grain = Fbm(u, v, 24, 3, 353);
            float val = Mathf.Lerp(0.18f, 0.82f, bar) + (grain - 0.5f) * 0.10f;
            c = new Color(val, val, val * 1.02f);
            h = bar * 0.82f + grain * 0.18f;
        }

        // 5. Fine pebbled automotive / executive leather grain
        static void BuildPebbledLeather(float u, float v, out Color c, out float h)
        {
            float cell = TileNoise(u, v, 40, 409);
            float cell2 = TileNoise(u + 0.013f, v + 0.017f, 40, 421);
            float pebble = Mathf.SmoothStep(0.18f, 0.82f, (cell + cell2) * 0.5f);
            float crease = Fbm(u, v, 8, 4, 443);
            float val = 0.76f + (pebble - 0.5f) * 0.22f + (crease - 0.5f) * 0.14f;
            c = new Color(val, val * 0.98f, val * 0.96f);
            h = pebble * 0.65f + crease * 0.35f;
        }

        // 6. Troweled interior / tropical exterior concrete plaster stucco
        static void BuildPlasterStucco(float u, float v, out Color c, out float h)
        {
            float broad = Fbm(u, v, 4, 4, 503);
            float trowel = Fbm(u * 0.7f, v * 1.2f, 12, 4, 521);
            float sand = TileNoise(u, v, 96, 547);
            float val = 0.86f + (broad - 0.5f) * 0.12f + (trowel - 0.5f) * 0.09f + (sand - 0.5f) * 0.06f;
            c = new Color(val, val * 0.995f, val * 0.98f);
            h = broad * 0.30f + trowel * 0.45f + sand * 0.25f;
        }

        // 7. Corrugated galvanized zinc roofing sheet with tropical weathering & rust streaks
        static void BuildCorrugatedMetal(float u, float v, out Color c, out float h)
        {
            float wave = Mathf.Sin(u * Mathf.PI * 2f * 14f) * 0.5f + 0.5f;
            float streak = Fbm(u * 2f, v * 0.35f, 12, 4, 601);
            float grime = Fbm(u, v, 8, 4, 619);
            float rust = Mathf.Clamp01((streak - 0.58f) * 2.6f);
            float baseGray = 0.72f + (wave - 0.5f) * 0.16f + (grime - 0.5f) * 0.14f;
            Color zinc = new Color(baseGray * 0.96f, baseGray * 0.98f, baseGray * 1.02f);
            Color oxide = new Color(0.56f, 0.35f, 0.22f);
            c = Color.Lerp(zinc, oxide, rust * 0.65f);
            h = wave * 0.76f + grime * 0.14f + rust * 0.10f;
        }

        // 8. Speckled dark granite countertop stone
        static void BuildDarkGranite(float u, float v, out Color c, out float h)
        {
            float macro = Fbm(u, v, 8, 4, 701);
            float crystal1 = TileNoise(u, v, 64, 719);
            float crystal2 = TileNoise(u, v, 96, 733);
            float glint = (crystal1 > 0.82f ? 0.26f : 0f) + (crystal2 > 0.88f ? 0.22f : 0f);
            float val = 0.68f + (macro - 0.5f) * 0.20f + (crystal1 - 0.5f) * 0.14f + glint;
            c = new Color(val, val * 0.99f, val * 1.01f);
            h = macro * 0.45f + crystal1 * 0.35f + crystal2 * 0.20f;
        }

        // 9. Warm fibrous paper / parchment / cardstock
        static void BuildPaperFiber(float u, float v, out Color c, out float h)
        {
            float tone = Fbm(u, v, 6, 4, 809);
            float fiberA = TileNoise(u * 2f, v * 0.5f, 48, 823);
            float fiberB = TileNoise(u * 0.5f, v * 2f, 48, 839);
            float speck = TileNoise(u, v, 96, 853) > 0.93f ? -0.10f : 0f;
            float val = 0.90f + (tone - 0.5f) * 0.10f + ((fiberA + fiberB) * 0.5f - 0.5f) * 0.08f + speck;
            c = new Color(val, val * 0.985f, val * 0.95f);
            h = tone * 0.40f + fiberA * 0.30f + fiberB * 0.30f;
        }

        // 10. Hand-thrown Khmer earthenware clay water jar with potter's wheel ribs & kiln mottling
        static void BuildEarthenwareClay(float u, float v, out Color c, out float h)
        {
            float mottle = Fbm(u, v, 6, 4, 907);
            float rings = Mathf.Sin(v * Mathf.PI * 2f * 22f + mottle * 1.8f) * 0.5f + 0.5f;
            float grit = TileNoise(u, v, 72, 929);
            float damp = Mathf.Clamp01((Fbm(u, v, 4, 3, 947) - 0.48f) * 2.2f);
            float val = 0.78f + (mottle - 0.5f) * 0.24f + (rings - 0.5f) * 0.09f - damp * 0.18f;
            c = new Color(val * 1.04f, val * 0.95f, val * 0.88f);
            h = rings * 0.42f + mottle * 0.34f + grit * 0.24f;
        }

        // 11. Natural striated Cambodian bamboo cane with horizontal node rings
        static void BuildBambooCane(float u, float v, out Color c, out float h)
        {
            float stria = Fbm(u * 4f, v * 0.3f, 16, 4, 1013);
            float broad = Fbm(u, v, 6, 3, 1031);
            float nodePos = Mathf.Abs(Mathf.Repeat(v * 3f + 0.15f, 1f) - 0.5f);
            float nodeRing = Mathf.Clamp01(1f - nodePos * 28f);
            float val = 0.82f + (stria - 0.5f) * 0.22f + (broad - 0.5f) * 0.14f - nodeRing * 0.26f;
            c = new Color(val * 1.03f, val * 0.99f, val * 0.88f);
            h = stria * 0.52f + broad * 0.18f + nodeRing * 0.30f;
        }

        // 12. Organic botanical foliage / fruit rind cellular & vein grain
        static void BuildOrganicFoliage(float u, float v, out Color c, out float h)
        {
            float broad = Fbm(u, v, 6, 4, 1103);
            float vein = Mathf.Abs(Mathf.Sin((u * 8f + v * 3f + broad * 1.4f) * Mathf.PI));
            float fine = TileNoise(u, v, 64, 1129);
            float val = 0.80f + (broad - 0.5f) * 0.26f + (vein - 0.5f) * 0.12f + (fine - 0.5f) * 0.08f;
            c = new Color(val * 0.97f, val * 1.03f, val * 0.93f);
            h = vein * 0.42f + broad * 0.38f + fine * 0.20f;
        }

        // 13. Hand-dipped ceremonial wax with soft drip streaks
        static void BuildWaxCandle(float u, float v, out Color c, out float h)
        {
            float drip = Fbm(u * 2.5f, v * 0.45f, 8, 4, 1213);
            float soft = Fbm(u, v, 12, 3, 1231);
            float val = 0.88f + (drip - 0.5f) * 0.14f + (soft - 0.5f) * 0.08f;
            c = new Color(val, val * 0.98f, val * 0.96f);
            h = drip * 0.62f + soft * 0.38f;
        }

        // 14. Road-driven automotive tinted glass with faint dust & water-spot micro-detail
        static void BuildTintedCarGlass(float u, float v, out Color c, out float h)
        {
            float haze = Fbm(u, v, 6, 4, 1301);
            float speck = TileNoise(u, v, 64, 1327);
            float val = 0.88f + (haze - 0.5f) * 0.14f + (speck - 0.5f) * 0.06f;
            c = new Color(val * 0.96f, val * 0.99f, val * 1.02f);
            h = haze * 0.65f + speck * 0.35f;
        }

        // 15. Dark brewed Cambodian coffee with subtle golden crema swirl
        static void BuildBrewedCoffee(float u, float v, out Color c, out float h)
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx);
            float swirl = Fbm(u + Mathf.Cos(ang) * 0.08f, v + Mathf.Sin(ang) * 0.08f, 6, 4, 1409);
            float crema = Mathf.Clamp01((r - 0.26f) * 2.5f) * swirl;
            Color darkRoast = new Color(0.11f, 0.06f, 0.032f);
            Color goldenCrema = new Color(0.42f, 0.25f, 0.12f);
            c = Color.Lerp(darkRoast, goldenCrema, crema * 0.55f);
            h = swirl * 0.55f + crema * 0.45f;
        }
    }
}
