using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        struct PbrTexPair
        {
            public Texture2D color;
            public Texture2D normal;
            public float avgLum;
        }

        enum SurfaceKind
        {
            None,
            TimberPlank,
            Hardwood,
            WoodFloor,
            ClayRoofTile,
            CorrugatedTin,
            ConcreteStone,
            PlasterWall,
            DarkGranite,
            CeramicCup,
            BrewedCoffeeLiquid,
            EarthenwareJar,
            Bamboo,
            CarBodyPaint,
            CarGrille,
            TireRubber,
            Leather,
            BrushedMetal,
            BrassGold,
            WovenFabric,
            Paper,
            GrassMeadow,
            DirtSoil,
            TreeBark,
            OrganicPlant,
            Wax,
            CarGlass
        }

        readonly Dictionary<SurfaceKind, PbrTexPair> pbrTextures = new();
        readonly Dictionary<string, Material> pbrMaterialCache = new();
        bool pbrTexturesLoaded;

        void EnsurePbrTextures()
        {
            if (pbrTexturesLoaded && pbrTextures.TryGetValue(SurfaceKind.TimberPlank, out var probe) && probe.color && probe.normal
                && pbrTextures.TryGetValue(SurfaceKind.DarkGranite, out var probe2) && probe2.color && probe2.normal)
                return;
            pbrTextures.Clear();
            pbrTexturesLoaded = true;

            Texture2D LoadTex(string resPath)
            {
                var tex = Resources.Load<Texture2D>(resPath);
#if UNITY_EDITOR
                if (!tex)
                {
                    string[] exts = { ".png", ".jpg" };
                    string[] roots = { "Assets/ChapterTwo/Resources/", "Assets/ChapterOne/Resources/" };
                    foreach (string r in roots)
                    foreach (string e in exts)
                    {
                        tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(r + resPath + e);
                        if (tex) return tex;
                    }
                }
#endif
                return tex;
            }

            void Reg(SurfaceKind kind, string colorPath, string normalPath, float avgLum)
            {
                var c = LoadTex(colorPath);
                var n = LoadTex(normalPath);
                pbrTextures[kind] = new PbrTexPair { color = c, normal = n, avgLum = avgLum };
            }

            // Existing 1K AmbientCG PBR packs already in Resources/RemasterPBR
            Reg(SurfaceKind.TimberPlank, "RemasterPBR/Planks037A_Color", "RemasterPBR/Planks037A_Normal", 0.45f);
            Reg(SurfaceKind.Hardwood, "RemasterPBR/Wood066_Color", "RemasterPBR/Wood066_Normal", 0.54f);
            Reg(SurfaceKind.BrushedMetal, "RemasterPBR/Metal033_Color", "RemasterPBR/Metal033_Normal", 0.68f);
            Reg(SurfaceKind.BrassGold, "RemasterPBR/Metal033_Color", "RemasterPBR/Metal033_Normal", 0.68f);
            Reg(SurfaceKind.WovenFabric, "RemasterPBR/Fabric035_Color", "RemasterPBR/Fabric035_Normal", 0.74f);
            Reg(SurfaceKind.TreeBark, "RemasterPBR/Planks037A_Color", "RemasterPBR/Planks037A_Normal", 0.45f);

            // Mirrored 1K AmbientCG PBR packs + generated seamless realistic PBR packs
            const string P = "ChapterTwo/RealisticPBR/";
            Reg(SurfaceKind.ClayRoofTile, P + "RoofingTiles014B_Color", P + "RoofingTiles014B_Normal", 0.50f);
            Reg(SurfaceKind.WoodFloor, P + "WoodFloor051_Color", P + "WoodFloor051_Normal", 0.55f);
            Reg(SurfaceKind.GrassMeadow, P + "Ground037_Color", P + "Ground037_Normal", 0.44f);
            Reg(SurfaceKind.DirtSoil, P + "Ground054_Color", P + "Ground054_Normal", 0.46f);
            Reg(SurfaceKind.ConcreteStone, P + "Ground084_Color", P + "Ground084_Normal", 0.48f);

            Reg(SurfaceKind.CeramicCup, P + "CeramicPorcelain_Color", P + "CeramicPorcelain_Normal", 0.87f);
            Reg(SurfaceKind.CarBodyPaint, P + "CarPaintWeathered_Color", P + "CarPaintWeathered_Normal", 0.86f);
            Reg(SurfaceKind.TireRubber, P + "TireRubberTread_Color", P + "TireRubberTread_Normal", 0.62f);
            Reg(SurfaceKind.CarGrille, P + "CarGrilleMesh_Color", P + "CarGrilleMesh_Normal", 0.52f);
            Reg(SurfaceKind.Leather, P + "PebbledLeather_Color", P + "PebbledLeather_Normal", 0.76f);
            Reg(SurfaceKind.PlasterWall, P + "PlasterStucco_Color", P + "PlasterStucco_Normal", 0.86f);
            Reg(SurfaceKind.CorrugatedTin, P + "CorrugatedMetal_Color", P + "CorrugatedMetal_Normal", 0.72f);
            Reg(SurfaceKind.DarkGranite, P + "DarkGranite_Color", P + "DarkGranite_Normal", 0.72f);
            Reg(SurfaceKind.Paper, P + "PaperFiber_Color", P + "PaperFiber_Normal", 0.90f);
            Reg(SurfaceKind.EarthenwareJar, P + "EarthenwareClay_Color", P + "EarthenwareClay_Normal", 0.78f);
            Reg(SurfaceKind.Bamboo, P + "BambooCane_Color", P + "BambooCane_Normal", 0.82f);
            Reg(SurfaceKind.OrganicPlant, P + "OrganicFoliage_Color", P + "OrganicFoliage_Normal", 0.80f);
            Reg(SurfaceKind.Wax, P + "WaxCandle_Color", P + "WaxCandle_Normal", 0.88f);
            Reg(SurfaceKind.CarGlass, P + "TintedCarGlass_Color", P + "TintedCarGlass_Normal", 0.88f);
            Reg(SurfaceKind.BrewedCoffeeLiquid, P + "BrewedCoffee_Color", P + "BrewedCoffee_Normal", 0.95f);
        }

        /// <summary>
        /// Upgrades every smooth untextured or bump-less surface across the entire map
        /// (Phnom Penh HQ & coffee cups, Sedan car, Aunt's house, Spirit House, Wedding compound & props)
        /// into cached realistic PBR clones with real Albedo + Normal Maps and grounded roughness.
        /// </summary>
        public void UpgradeAllRealisticPBR()
        {
            pbrMaterialCache.Clear();
            EnsurePbrTextures();
            var scene = gameObject.scene.IsValid() ? gameObject.scene : SceneManager.GetActiveScene();
            if (!scene.IsValid()) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root) continue;
                if (root.name.Contains("Investigator") || root.name.Contains("Sun and moon") || root.name.Contains("CHAPTER II"))
                    continue;
                UpgradeHierarchyRealisticPBR(root.transform);
            }
            if (coffeeMug) UpgradeCoffeeMugPBR(coffeeMug);
        }

        void UpgradeCoffeeMugPBR(Transform mug)
        {
            if (!mug) return;
            EnsurePbrTextures();
            var stdShader = Shader.Find("Standard");

            Material MakeCupMat(string cleanName, SurfaceKind kind, Color tint, float gloss, float metal, float bumpScale, Vector2 tiling)
            {
                string key = "CUP_PBR3|" + cleanName;
                if (pbrMaterialCache.TryGetValue(key, out var cached) && cached) return cached;
                var m = new Material(stdShader) { name = cleanName };
                if (pbrTextures.TryGetValue(kind, out var pair))
                {
                    if (pair.color) { m.SetTexture("_MainTex", pair.color); m.SetTextureScale("_MainTex", tiling); }
                    if (pair.normal && m.HasProperty("_BumpMap"))
                    {
                        m.SetTexture("_BumpMap", pair.normal);
                        m.SetTextureScale("_BumpMap", tiling);
                        m.SetFloat("_BumpScale", bumpScale);
                        m.EnableKeyword("_NORMALMAP");
                    }
                }
                m.color = tint;
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                if (Application.isPlaying) villageMats.Add(m);
                pbrMaterialCache[key] = m;
                return m;
            }

            foreach (var r in mug.GetComponentsInChildren<Renderer>(true))
            {
                if (!r) continue;
                string n = r.name.ToLowerInvariant();
                var src = r.sharedMaterial;
                bool validClean = src != null && src.shader != null && src.shader.isSupported
                    && src.shader.name != "Hidden/InternalErrorShader"
                    && src.name.StartsWith("CoffeeCup_", StringComparison.Ordinal)
                    && src.name.Contains("_RPBR3");
                if (validClean) continue;

                if (n == "coffee")
                {
                    r.sharedMaterial = MakeCupMat("CoffeeCup_Liquid_RPBR3", SurfaceKind.BrewedCoffeeLiquid,
                        new Color(1f, 1f, 1f), 0.78f, 0.04f, 0.25f, new Vector2(1f, 1f));
                }
                else if (n == "spoon")
                {
                    r.sharedMaterial = MakeCupMat("CoffeeCup_Spoon_RPBR3", SurfaceKind.BrushedMetal,
                        new Color(0.84f, 0.86f, 0.88f), 0.68f, 0.78f, 0.35f, new Vector2(2f, 2f));
                }
                else if (n == "porcelain" || n == "saucer" || n == "handle")
                {
                    r.sharedMaterial = MakeCupMat("CoffeeCup_Porcelain_RPBR3", SurfaceKind.CeramicCup,
                        new Color(0.86f, 0.82f, 0.75f), 0.44f, 0.02f, 0.32f, new Vector2(1.8f, 1.8f));
                }
            }
        }

        void UpgradeHierarchyRealisticPBR(Transform root)
        {
            if (!root) return;
            EnsurePbrTextures();
            string rootLower = root.name.ToLowerInvariant();
            bool isSedanRoot = rootLower.Contains("sedan");
            bool isAuntRoot = rootLower.Contains("aunt");
            bool isHqRoot = rootLower.Contains("phnom penh");

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r || !(r is MeshRenderer)) continue;
                if (coffeeMug && r.transform.IsChildOf(coffeeMug)) continue;

                var mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                bool changed = false;

                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (!mat || !mat.shader) continue;
                    string sh = mat.shader.name;
                    // Skip text, UI, custom water, skybox, particles, photorealistic nature shaders, and already-upgraded PBR clones
                    if (sh.Contains("GUI") || sh.Contains("Text") || sh.Contains("Particle") || sh.Contains("Water") || sh.Contains("Print2001")
                        || sh.Contains("VillageGround") || sh.Contains("ForestFoliage") || sh.Contains("ForestBark") || sh.Contains("WildGrassBlade"))
                        continue;

                    string matName = mat.name ?? "";
                    string mlCheck = matName.ToLowerInvariant();
                    string olCheck = r.name.ToLowerInvariant();
                    // Unify ALL tree bark & leaves onto the ONE shared Forest trunk bark + Mango leaves materials (zero clones!)
                    if (mlCheck.Contains("rough bark") && (olCheck.Contains("orchard") || olCheck.Contains("mango") || olCheck.Contains("tree") || olCheck.Contains("canopy") || olCheck.Contains("verge")))
                    {
                        mats[m] = ChapterTwoRealisticNature.GetWeddingHardwoodBarkMaterial();
                        changed = true;
                        continue;
                    }
                    if (mlCheck.Contains("mango leaves") || mlCheck.Contains("mango_leaves"))
                    {
                        if (ChapterTwoRealisticNature.TryGetSharedTreeAsset(null, out _, out _, out var sharedLeaf) && sharedLeaf)
                        {
                            if (mats[m] != sharedLeaf) { mats[m] = sharedLeaf; changed = true; }
                        }
                        continue;
                    }
                    if (mlCheck.Contains("realisticpalm") || mlCheck.Contains("realisticmossyboulder") || mlCheck.Contains("realisticwildgrass") || mlCheck.Contains("realistictropicalbush") || mlCheck.Contains("weddingroughforestbark") || mlCheck.Contains("abandonedshrine") || mlCheck.Contains("realcar_"))
                        continue;

                    // Preserve Wedding House ThatNight/WeatheredSurface PBR materials untouched on Wedding, Aunt's House & Save Place!
                    if (sh.Contains("WeatheredSurface") && mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null)
                        continue;

                    if (!mat.HasProperty("_MainTex") || !mat.HasProperty("_Color")) continue;

                    if (matName.Contains("_RPBR3")) continue;

                    bool isLegacyRpbr = matName.Contains("_RPBR");
                    bool hasTex = !isLegacyRpbr && mat.GetTexture("_MainTex") != null;
                    bool hasBump = !isLegacyRpbr && mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") != null;
                    if (hasTex && hasBump) continue;

                    // Skip pure bright emissive light bulbs/flames/LED strips/glowing glass
                    bool highEmissive = mat.HasProperty("_EmissionColor") && mat.GetColor("_EmissionColor").maxColorComponent > 0.75f;
                    if (highEmissive) continue;
                    // Skip pure mirrors & custom signs/artwork/photos/license plates/whiteboards
                    string ml = matName.ToLowerInvariant();
                    string objLower = r.name.ToLowerInvariant();
                    string parentLower = r.transform.parent ? r.transform.parent.name.ToLowerInvariant() : "";
                    if (ml.Contains("mirror") || ml.Contains("photo") || ml.Contains("art_") || ml.Contains("sign_")
                        || ml.Contains("whiteboard") || ml.Contains("flag_") || ml.Contains("plate")
                        || ml.Contains("dashboard") || ml.Contains("police_") || ml.Contains("portrait")
                        || ml.Contains("font") || ml.Contains("phosphor") || ml.Contains("print stock")
                        || ml.Contains("office_evidence") || objLower.Contains("family photograph")
                        || objLower == "negative")
                        continue;

                    // If material ALREADY has an authentic photo albedo, ONLY attach a matching subtle NormalMap
                    if (hasTex && !hasBump)
                    {
                        SurfaceKind bumpKind = GuessBumpForTextured(ml, objLower, isHqRoot, isAuntRoot);
                        if (bumpKind != SurfaceKind.None)
                        {
                            float bs = bumpKind == SurfaceKind.DirtSoil || bumpKind == SurfaceKind.ConcreteStone ? 0.72f
                                : bumpKind == SurfaceKind.TimberPlank || bumpKind == SurfaceKind.Hardwood ? 0.65f
                                : bumpKind == SurfaceKind.GrassMeadow ? 0.60f : 0.45f;
                            mats[m] = GetOrBuildBumpOnlyMaterial(mat, bumpKind, bs);
                            changed = true;
                        }
                        continue;
                    }

                    // Untextured smooth flat-colored surface (or upgrading from _RPBR / _RPBR2 -> _RPBR3) -> classify & upgrade to real PBR!
                    if (isLegacyRpbr)
                    {
                        // Preserve genuine original photo textures that only received a bump pass (e.g. Road_RedLateriteDirt, CarvedTeak)
                        var existingTex = mat.GetTexture("_MainTex");
                        if (existingTex && !existingTex.name.Contains("_Color") && !existingTex.name.StartsWith("Standard"))
                        {
                            string keepKey = $"KEEP3|{mat.GetInstanceID()}";
                            if (!pbrMaterialCache.TryGetValue(keepKey, out var kept) || !kept)
                            {
                                kept = new Material(mat) { name = StripRpbr(matName) + "_RPBR3" };
                                if (Application.isPlaying) villageMats.Add(kept);
                                pbrMaterialCache[keepKey] = kept;
                            }
                            mats[m] = kept;
                            changed = true;
                            continue;
                        }
                    }
                    if (ClassifySurface(mat, ml, objLower, parentLower, isSedanRoot, isAuntRoot, isHqRoot, r.bounds.size,
                        out SurfaceKind kind, out Color tint, out float gloss, out float metal, out float bumpScale, out Vector2 tiling, out string tag))
                    {
                        mats[m] = GetOrBuildPbrMaterial(mat, kind, tint, gloss, metal, bumpScale, tiling, forceReplaceTex: isLegacyRpbr, tag: tag);
                        changed = true;
                    }
                }

                if (changed) r.sharedMaterials = mats;
            }
        }

        SurfaceKind GuessBumpForTextured(string ml, string ol, bool isHq, bool isAunt)
        {
            if (ml.Contains("carved") || ml.Contains("wardrobe")) return SurfaceKind.Hardwood;
            if (ml.Contains("plank") || ml.Contains("wood")) return SurfaceKind.TimberPlank;
            if (ml.Contains("laterite") || ol.Contains("roadbed") || ol.Contains("verge") || ol.Contains("soil") || ol.Contains("plinth") || ol.Contains("rut"))
                return SurfaceKind.DirtSoil;
            if (ml.Contains("precast") || ml.Contains("paver") || ml.Contains("curb") || ml.Contains("asphalt") || ml.Contains("slate"))
                return SurfaceKind.ConcreteStone;
            if (ml.Contains("terrazzo") || ml.Contains("architectural white")) return SurfaceKind.PlasterWall;
            if (ml.Contains("lawn") || ml.Contains("foliage")) return SurfaceKind.OrganicPlant;
            if (ml.Contains("drain") || ml.Contains("metal") || ml.Contains("gold") || ol.Contains("necklace") || ol.Contains("chain") || ol.Contains("spire"))
                return SurfaceKind.BrushedMetal;
            if (ml.Contains("curtain glass")) return SurfaceKind.CarGlass;
            return SurfaceKind.None;
        }

        bool ClassifySurface(
            Material mat, string ml, string ol, string pl,
            bool isSedan, bool isAunt, bool isHq, Vector3 worldSize,
            out SurfaceKind kind, out Color tint, out float gloss, out float metal,
            out float bumpScale, out Vector2 tiling, out string tag)
        {
            Color orig = mat.color;
            float origG = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.25f;
            float origM = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;
            float span = Mathf.Max(worldSize.x, Mathf.Max(worldSize.y, worldSize.z));

            kind = SurfaceKind.None;
            tint = orig;
            gloss = Mathf.Clamp(origG, 0.08f, 0.65f);
            metal = origM;
            bumpScale = 0.60f;
            tiling = Vector2.one;
            tag = "";

            // --- 1. ROADSIDE SEDAN (CAR) ---
            if (isSedan || ml.Contains("petrol enamel") || ml.Contains("sedan"))
            {
                if (ol.Contains("spoke") || ol.Contains("hub"))
                {
                    kind = SurfaceKind.BrushedMetal;
                    tint = new Color(0.76f, 0.78f, 0.80f);
                    gloss = 0.62f; metal = 0.78f; bumpScale = 0.40f; tiling = new Vector2(3f, 3f); tag = "CarAlloy";
                    return true;
                }
                if (ml.Contains("petrol enamel") || ol.Contains("chassis") || ol.Contains("bonnet") || ol.Contains("boot") || ol.Contains("roof") || ol.Contains("door") || ol.Contains("mirror") || ol.Contains("pillar"))
                {
                    if (ml.Contains("padded") || ol.Contains("a pillar") || ol.Contains("seat") || ol.Contains("fascia") || ol.Contains("leather"))
                    {
                        kind = SurfaceKind.Leather;
                        tint = new Color(0.16f, 0.17f, 0.18f);
                        gloss = 0.22f; metal = 0.02f; bumpScale = 0.68f; tiling = new Vector2(5f, 5f); tag = "CarLeather";
                        return true;
                    }
                    kind = SurfaceKind.CarBodyPaint;
                    tint = new Color(0.17f, 0.25f, 0.33f);
                    gloss = 0.52f; metal = 0.52f; bumpScale = 0.24f; tiling = new Vector2(5.5f, 5.5f); tag = "CarPaint";
                    return true;
                }
                if (ol.Contains("grille") || ol.Contains("vent"))
                {
                    kind = SurfaceKind.CarGrille;
                    tint = new Color(0.24f, 0.26f, 0.28f);
                    gloss = 0.32f; metal = 0.38f; bumpScale = 0.95f; tiling = new Vector2(2.4f, 1.6f); tag = "CarGrille";
                    return true;
                }
                if (ml.Contains("rubber") || ol.Contains("tyre") || ol.Contains("tire") || ol.Contains("cowl"))
                {
                    kind = SurfaceKind.TireRubber;
                    tint = new Color(0.20f, 0.20f, 0.21f);
                    gloss = 0.12f; metal = 0f; bumpScale = 1.05f; tiling = new Vector2(4f, 2f); tag = "CarTire";
                    return true;
                }
                if (ml.Contains("glass") || ml.Contains("smoked blue") || ol.Contains("glass"))
                {
                    kind = SurfaceKind.CarGlass;
                    tint = new Color(0.12f, 0.18f, 0.22f, orig.a);
                    gloss = 0.62f; metal = 0.18f; bumpScale = 0.22f; tiling = new Vector2(3f, 3f); tag = "CarGlass";
                    return true;
                }
                if (ml.Contains("padded") || ol.Contains("seat") || ol.Contains("headrest") || ol.Contains("fascia"))
                {
                    kind = SurfaceKind.Leather;
                    tint = new Color(0.16f, 0.17f, 0.18f);
                    gloss = 0.22f; metal = 0.02f; bumpScale = 0.68f; tiling = new Vector2(5f, 5f); tag = "CarLeather";
                    return true;
                }
                if (ml.Contains("pewter") || ml.Contains("metal") || ml.Contains("gold") || ml.Contains("darktrim") || ml.Contains("carbon") || ol.Contains("trim") || ol.Contains("details"))
                {
                    kind = SurfaceKind.BrushedMetal;
                    tint = LiftColor(orig, 0.68f, 1.15f);
                    gloss = Mathf.Clamp(origG, 0.36f, 0.62f); metal = Mathf.Max(origM, 0.52f); bumpScale = 0.45f; tiling = new Vector2(3f, 3f); tag = "CarMetal";
                    return true;
                }
            }

            // --- 2. AUNT'S HOUSE (SVAY CHRUM) ---
            if (isAunt)
            {
                if (ol.Contains("meadow") || (ol.Contains("ridge") && !ol.Contains("bridge") && !ol.Contains("roof")))
                {
                    kind = SurfaceKind.GrassMeadow;
                    tint = new Color(0.56f, 0.66f, 0.46f);
                    gloss = 0.06f; metal = 0f; bumpScale = 0.85f;
                    float rep = Mathf.Clamp(span * 0.28f, 4f, 22f);
                    tiling = new Vector2(rep, rep); tag = "AuntGrass";
                    return true;
                }
                if (ol.Contains("ditch"))
                {
                    kind = SurfaceKind.DirtSoil;
                    tint = new Color(0.26f, 0.34f, 0.30f);
                    gloss = 0.46f; metal = 0.04f; bumpScale = 0.55f; tiling = new Vector2(6f, 2f); tag = "AuntDitch";
                    return true;
                }
                if (ol.Contains("roof slope") || ol.Contains("roof ridge"))
                {
                    kind = SurfaceKind.ClayRoofTile;
                    // Aged, weathered dark rustic Cambodian clay tiles (matches realistic dark neighbor houses — NEVER cartoon red!)
                    tint = new Color(0.32f, 0.21f, 0.17f);
                    gloss = 0.08f; metal = 0f; bumpScale = 1.45f; tiling = new Vector2(8.5f, 5.5f); tag = "AuntRoofDark";
                    return true;
                }
                if (ol.Contains("awning") || ol.Contains("tin"))
                {
                    kind = SurfaceKind.CorrugatedTin;
                    // Heavily weathered oxidized dark zinc/rust veranda awning (NEVER bright cartoon silver-blue!)
                    tint = new Color(0.30f, 0.29f, 0.27f);
                    gloss = 0.18f; metal = 0.42f; bumpScale = 1.35f; tiling = new Vector2(6.5f, 2.8f); tag = "AuntTinAged";
                    return true;
                }
                if (ol.Contains("footing") || ol.Contains("concrete"))
                {
                    kind = SurfaceKind.ConcreteStone;
                    tint = new Color(0.38f, 0.36f, 0.33f);
                    gloss = 0.08f; metal = 0f; bumpScale = 1.05f; tiling = new Vector2(2f, 2f); tag = "AuntStoneDark";
                    return true;
                }
                if (ol.Contains("bamboo"))
                {
                    kind = SurfaceKind.Bamboo;
                    tint = new Color(0.46f, 0.38f, 0.25f);
                    gloss = 0.12f; metal = 0f; bumpScale = 0.90f; tiling = new Vector2(2.5f, 2f); tag = "AuntBambooAged";
                    return true;
                }
                if (ol.Contains("water jar") && !ol.Contains("lid"))
                {
                    kind = SurfaceKind.EarthenwareJar;
                    tint = new Color(0.34f, 0.25f, 0.19f);
                    gloss = 0.18f; metal = 0f; bumpScale = 1.15f; tiling = new Vector2(2.5f, 2.5f); tag = "AuntJarAged";
                    return true;
                }
                if (ol.Contains("reed mat") || ol.Contains("krama") || ol.Contains("sash") || ol.Contains("pillow"))
                {
                    kind = SurfaceKind.WovenFabric;
                    tint = LiftColor(orig, 0.74f, 0.92f);
                    gloss = 0.06f; metal = 0f; bumpScale = 0.95f; tiling = new Vector2(4f, 4f); tag = "AuntClothAged";
                    return true;
                }
                if (ol.Contains("finial") || ol.Contains("gold") || ol.Contains("brooch") || ol.Contains("lamp shade"))
                {
                    kind = SurfaceKind.Hardwood;
                    tint = new Color(0.34f, 0.24f, 0.16f);
                    gloss = 0.12f; metal = 0.06f; bumpScale = 0.85f; tiling = new Vector2(2f, 2f); tag = "AuntCarvedWood";
                    return true;
                }
                if (ol.Contains("stilt") || ol.Contains("joist") || ol.Contains("beam") || ol.Contains("facade") || ol.Contains("rail") || ol.Contains("stair") || ol.Contains("step") || ol.Contains("rafter"))
                {
                    kind = SurfaceKind.Hardwood;
                    tint = new Color(0.28f, 0.20f, 0.14f);
                    gloss = 0.10f; metal = 0f; bumpScale = 1.05f; tiling = new Vector2(2.2f, 2.8f); tag = "AuntHardwoodDark";
                    return true;
                }
                if (ol.Contains("wall") || ol.Contains("deck") || ol.Contains("bridge") || ol.Contains("fence") || ol.Contains("lid") || ol.Contains("arm") || ol.Contains("post") || ol.Contains("gable") || ol.Contains("door") || ol.Contains("shutter") || ol.Contains("table") || ol.Contains("bench") || ol.Contains("daybed") || ol.Contains("louver"))
                {
                    kind = SurfaceKind.TimberPlank;
                    // Authentic dark aged weathered Cambodian teak matching the neighbor stilt houses!
                    tint = new Color(0.42f, 0.31f, 0.22f);
                    gloss = 0.10f; metal = 0f; bumpScale = 1.10f;
                    float rep = Mathf.Clamp(span * 0.55f, 1.8f, 5.2f);
                    tiling = new Vector2(rep, Mathf.Max(1.6f, rep * 0.78f)); tag = "AuntPlankAged";
                    return true;
                }
                if (ol.Contains("trunk"))
                {
                    kind = SurfaceKind.TreeBark;
                    tint = new Color(0.54f, 0.42f, 0.32f);
                    gloss = 0.08f; metal = 0f; bumpScale = 0.95f; tiling = new Vector2(2f, 5f); tag = "AuntBark";
                    return true;
                }
                if (ol.Contains("frond") || ol.Contains("shrub") || ol.Contains("foliage") || ol.Contains("hibiscus") || ml.Contains("shrub"))
                {
                    kind = SurfaceKind.OrganicPlant;
                    tint = LiftColor(orig, 0.80f, 1.15f);
                    gloss = 0.12f; metal = 0f; bumpScale = 0.65f; tiling = new Vector2(2.5f, 2.5f); tag = "AuntPlant";
                    return true;
                }
            }

            // --- 3. SPIRIT HOUSE SAVE SHRINE (under yard) ---
            if (pl.Contains("spirit house") || pl.Contains("rong preah phum") || ml.Contains("shrine") || ol.Contains("incense") || ol.Contains("offeringcup") || ol.Contains("ceremonialcandle"))
            {
                if (ol.Contains("offeringcup") || ml.Contains("shrineporcelain"))
                {
                    kind = SurfaceKind.CeramicCup;
                    tint = new Color(0.88f, 0.85f, 0.78f);
                    gloss = 0.46f; metal = 0f; bumpScale = 0.36f; tiling = new Vector2(2f, 2f); tag = "ShrineCup";
                    return true;
                }
                if (ol.Contains("ceremonialcandle") || ml.Contains("shrinecandle"))
                {
                    kind = SurfaceKind.Wax;
                    tint = new Color(0.82f, 0.26f, 0.36f);
                    gloss = 0.24f; metal = 0f; bumpScale = 0.55f; tiling = new Vector2(2f, 2f); tag = "ShrineWax";
                    return true;
                }
                if (ol.Contains("incenseash") || ml.Contains("shrineash"))
                {
                    kind = SurfaceKind.DirtSoil;
                    tint = new Color(0.56f, 0.54f, 0.50f);
                    gloss = 0.04f; metal = 0f; bumpScale = 0.90f; tiling = new Vector2(3f, 3f); tag = "ShrineAsh";
                    return true;
                }
                if (ol.Contains("incensebowl") || ml.Contains("shrinegold") || ml.Contains("shrinebrass") || origM > 0.4f)
                {
                    kind = SurfaceKind.BrassGold;
                    tint = LiftColor(orig, 0.68f, 1.08f);
                    gloss = 0.48f; metal = Mathf.Max(origM, 0.65f); bumpScale = 0.50f; tiling = new Vector2(2.5f, 2.5f); tag = "ShrineBrass";
                    return true;
                }
                if (ml.Contains("shrineroof") || ml.Contains("shrineridge"))
                {
                    kind = SurfaceKind.ClayRoofTile;
                    tint = new Color(0.70f, 0.36f, 0.28f);
                    gloss = 0.16f; metal = 0f; bumpScale = 1.05f; tiling = new Vector2(4.2f, 2.8f); tag = "ShrineRoof";
                    return true;
                }
                if (ml.Contains("shrinestone"))
                {
                    kind = SurfaceKind.ConcreteStone;
                    tint = new Color(0.46f, 0.44f, 0.42f);
                    gloss = 0.12f; metal = 0f; bumpScale = 0.95f; tiling = new Vector2(2f, 2f); tag = "ShrineStone";
                    return true;
                }
                if (ml.Contains("shrinelotus") || orig.g > orig.r * 1.25f || (orig.r > 0.70f && orig.b > 0.50f))
                {
                    kind = SurfaceKind.OrganicPlant;
                    tint = LiftColor(orig, 0.80f, 1.08f);
                    gloss = 0.16f; metal = 0f; bumpScale = 0.55f; tiling = new Vector2(2f, 2f); tag = "ShrineLotus";
                    return true;
                }
                // Dark carved Khmer hardwood pillar, offering deck, rails, & walls
                kind = SurfaceKind.TimberPlank;
                tint = ml.Contains("shrinedeck") ? new Color(0.56f, 0.39f, 0.28f) : new Color(0.44f, 0.31f, 0.23f);
                gloss = 0.16f; metal = 0f; bumpScale = 0.80f; tiling = new Vector2(2.2f, 2.2f); tag = ml.Contains("shrinedeck") ? "ShrineDeck" : "ShrineWood";
                return true;
            }

            // --- 4. UNIVERSAL REALISTIC MATERIAL CLASSIFICATION (OFFICE, WEDDING HOUSE, FAMILY HOME, PROPS) ---

            // Ceramic, porcelain cups, vases, saucers, bowls
            if (ml.Contains("porcelain") || ol.Contains("cup") || ol.Contains("mug") || ol.Contains("saucer") || ol.Contains("vase"))
            {
                kind = SurfaceKind.CeramicCup;
                tint = new Color(0.84f, 0.81f, 0.74f);
                gloss = 0.44f; metal = 0.02f; bumpScale = 0.34f; tiling = new Vector2(2f, 2f); tag = "Porcelain";
                return true;
            }

            // Granite / dark stone counters (aspect-proportional tiling so flecks never stretch on long counters!)
            if (ml == "counter" || ml.StartsWith("counter_") || ol.Contains("counter top") || ol.Contains("black stone") || ml.Contains("obsidian"))
            {
                kind = SurfaceKind.DarkGranite;
                tint = new Color(0.22f, 0.22f, 0.24f);
                gloss = 0.50f; metal = 0.04f; bumpScale = 0.38f;
                float tx = Mathf.Clamp(worldSize.x * 1.55f, 1.5f, 12f);
                float tz = Mathf.Clamp(worldSize.z * 1.55f, 1.5f, 12f);
                tiling = new Vector2(tx, tz); tag = "Granite";
                return true;
            }

            // Interior plaster walls, ceilings, concrete footings, limewash
            if (ml.Contains("plaster") || ml.Contains("interior wall") || ml.Contains("interior ceiling") || ml.Contains("limewash") || ml.Contains("groundedpaintedfoot"))
            {
                kind = SurfaceKind.PlasterWall;
                tint = LiftColor(orig, 0.86f, 1.06f);
                gloss = 0.12f; metal = 0f; bumpScale = 0.55f;
                float rep = Mathf.Clamp(span * 0.45f, 2f, 8f);
                tiling = new Vector2(rep, rep); tag = "Plaster";
                return true;
            }

            // Leather: office chairs, desk blotter, diary cover, travel cases
            if (ml.Contains("leather") || ml.Contains("oxblood") || ml.Contains("diarycover") || ml.Contains("travel case") || ml.Contains("padded"))
            {
                kind = SurfaceKind.Leather;
                tint = LiftColor(orig, 0.76f, 1.18f);
                gloss = 0.24f; metal = 0.02f; bumpScale = 0.65f; tiling = new Vector2(4f, 4f); tag = "Leather";
                return true;
            }

            // Velvet, cloth, curtains, mosquito gauze, woven hats, krama
            if (ml.Contains("velvet") || ml.Contains("gauze") || ml.Contains("hat") || ml.Contains("silk") || ml.Contains("fabric") || ml.Contains("cord") || ol.Contains("ribbon"))
            {
                kind = SurfaceKind.WovenFabric;
                bool isVelvet = ml.Contains("velvet");
                tint = isVelvet ? new Color(0.46f, 0.10f, 0.16f) : LiftColor(orig, 0.74f, 1.08f);
                gloss = isVelvet ? 0.07f : 0.12f; metal = 0f;
                bumpScale = isVelvet ? 1.15f : 0.75f;
                tiling = isVelvet ? new Vector2(7.5f, 7.5f) : new Vector2(4f, 4f);
                tag = isVelvet ? "Velvet" : "Fabric";
                return true;
            }

            // Paper, diary pages, files, folders, calendars, newspapers, invitations (never photographic prints!)
            if (ml.Contains("paper") || ml.Contains("parchment") || ml.Contains("diarypages") || ml.Contains("news") || ml.Contains("calendar") || ml.Contains("folder") || ml == "ivory" || ml.Contains("ledger"))
            {
                kind = SurfaceKind.Paper;
                tint = LiftColor(orig, 0.90f, 1.02f);
                gloss = 0.10f; metal = 0f; bumpScale = 0.38f; tiling = new Vector2(2.5f, 2.5f); tag = "Paper";
                return true;
            }

            // Metals: brass, gold, copper, steel, chrome, pewter, iron, mullions, espresso machine, fan, ammo
            if (ml.Contains("gold") || ml.Contains("brass") || ml.Contains("copper") || ml.Contains("chesttrim"))
            {
                kind = SurfaceKind.BrassGold;
                tint = LiftColor(orig, 0.68f, 1.12f);
                gloss = Mathf.Clamp(origG, 0.42f, 0.64f); metal = Mathf.Max(origM, 0.62f); bumpScale = 0.45f; tiling = new Vector2(2.5f, 2.5f); tag = "Brass";
                return true;
            }
            if (ml.Contains("steel") || ml.Contains("chrome") || ml.Contains("iron") || ml.Contains("pewter") || ml.Contains("fascia") || ml.Contains("enamel") || ml.Contains("cabinet") || ml.Contains("lacquer") || ml.Contains("phone") || origM >= 0.30f)
            {
                kind = SurfaceKind.BrushedMetal;
                tint = LiftColor(orig, 0.68f, 1.18f);
                gloss = Mathf.Clamp(origG, 0.28f, 0.62f); metal = Mathf.Max(origM, isHq ? 0.42f : 0.32f); bumpScale = 0.40f; tiling = new Vector2(3f, 3f); tag = "Metal";
                return true;
            }

            // Rubber, dark polymer, ammo tray, dark plastic
            if (ml.Contains("rubber") || ml.Contains("carbon") || ml.Contains("ammotray") || ml.Contains("plastic") || ml.Contains("policeorange") || ml.Contains("policeyellow"))
            {
                kind = SurfaceKind.TireRubber;
                tint = LiftColor(orig, 0.62f, 1.20f);
                gloss = Mathf.Clamp(origG, 0.14f, 0.36f); metal = 0.04f; bumpScale = 0.55f; tiling = new Vector2(3.5f, 3.5f); tag = "Polymer";
                return true;
            }

            // Architectural glass & jade lamp & water jug
            if (ml.Contains("glass") || ml.Contains("jade") || ml.Contains("water jug") || ml.Contains("smoked blue"))
            {
                kind = SurfaceKind.CarGlass;
                tint = orig;
                gloss = Mathf.Clamp(origG, 0.65f, 0.85f); metal = Mathf.Clamp(origM, 0.10f, 0.35f); bumpScale = 0.18f; tiling = new Vector2(2.5f, 2.5f); tag = "Glass";
                return true;
            }

            // Organic fruits, vegetables, shrubs, ferns, lotus, incense
            if (ml.Contains("shrub") || ml.Contains("banana") || ml.Contains("lotus") || ml.Contains("orange") || ml.Contains("apple")
                || ml.Contains("watermelon") || ml.Contains("chili") || ml.Contains("garlic") || ml.Contains("longan") || ml.Contains("incense"))
            {
                kind = SurfaceKind.OrganicPlant;
                tint = LiftColor(orig, 0.80f, 1.12f);
                gloss = Mathf.Clamp(origG, 0.10f, 0.24f); metal = 0f; bumpScale = 0.58f; tiling = new Vector2(2.5f, 2.5f); tag = "Organic";
                return true;
            }

            // Catch-all for any remaining untextured non-emissive solid material -> fine matte plaster/surface grain so NOTHING stays cartoon-flat!
            if (orig.a > 0.9f && !ml.Contains("water"))
            {
                kind = SurfaceKind.PlasterWall;
                tint = LiftColor(orig, 0.86f, 1.08f);
                gloss = Mathf.Clamp(origG, 0.10f, 0.38f); metal = origM; bumpScale = 0.42f; tiling = new Vector2(2.5f, 2.5f); tag = "FineGrain";
                return true;
            }

            return false;
        }

        static Color LiftColor(Color orig, float texAvgLum, float extra = 1.0f)
        {
            float scale = Mathf.Clamp((1f / Mathf.Max(0.32f, texAvgLum)) * 0.82f * extra, 1.0f, 2.15f);
            return new Color(
                Mathf.Clamp01(orig.r * scale),
                Mathf.Clamp01(orig.g * scale),
                Mathf.Clamp01(orig.b * scale),
                orig.a);
        }

        static string StripRpbr(string n)
        {
            if (string.IsNullOrEmpty(n)) return "Mat";
            int idx = n.IndexOf("_RPBR", StringComparison.OrdinalIgnoreCase);
            return idx > 0 ? n.Substring(0, idx) : n;
        }

        Material GetOrBuildBumpOnlyMaterial(Material src, SurfaceKind bumpKind, float bumpScale)
        {
            string key = $"BUMP3|{src.GetInstanceID()}|{bumpKind}";
            if (pbrMaterialCache.TryGetValue(key, out var cached) && cached) return cached;

            var m = new Material(src) { name = StripRpbr(src.name) + "_RPBR3" };
            if (pbrTextures.TryGetValue(bumpKind, out var pair) && pair.normal && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", pair.normal);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (Application.isPlaying) villageMats.Add(m);
            pbrMaterialCache[key] = m;
            return m;
        }

        Material GetOrBuildPbrMaterial(
            Material src, SurfaceKind kind, Color tint, float gloss, float metal,
            float bumpScale, Vector2 tiling, bool forceReplaceTex, string tag)
        {
            string key = $"PBR3|{src.GetInstanceID()}|{kind}|{tag}|{tiling.x:F1}x{tiling.y:F1}";
            if (pbrMaterialCache.TryGetValue(key, out var cached) && cached) return cached;

            string baseName = StripRpbr(src.name);
            if (!string.IsNullOrEmpty(tag))
            {
                string suffix = "_" + tag;
                while (baseName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    baseName = baseName.Substring(0, baseName.Length - suffix.Length);
            }
            var m = new Material(src)
            {
                name = string.IsNullOrEmpty(tag) ? (baseName + "_RPBR3") : (baseName + "_" + tag + "_RPBR3")
            };
            // Ensure custom unlit/legacy shrub shaders still stay compatible while Standard shaders get full PBR
            if (pbrTextures.TryGetValue(kind, out var pair))
            {
                if (pair.color && (forceReplaceTex || m.GetTexture("_MainTex") == null))
                {
                    m.SetTexture("_MainTex", pair.color);
                    m.SetTextureScale("_MainTex", tiling);
                }
                if (pair.normal && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", pair.normal);
                    m.SetTextureScale("_BumpMap", tiling);
                    m.SetFloat("_BumpScale", bumpScale);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            m.color = tint;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (Application.isPlaying) villageMats.Add(m);
            pbrMaterialCache[key] = m;
            return m;
        }
    }
}
