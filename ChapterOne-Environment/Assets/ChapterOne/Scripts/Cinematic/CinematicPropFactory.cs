using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Shared-material PBR prop builder for all Khmer wedding ceremonies and the hero
    /// Mysterious Antique Necklace worn by Bopha.
    /// </summary>
    public sealed class CinematicPropFactory
    {
        public readonly List<GameObject> AllCreated = new();
        public readonly List<Material> AllMaterials = new();

        public readonly Material Gold, BrightGold, AntiqueGold, ObsidianStone, JadeAccent;
        public readonly Material Silver, BananaLeaf, Jasmine, Marigold, LotusPink, CrimsonSilk;
        public readonly Material FruitOrange, FruitRed, Porcelain, CakeCream, TableCloth;
        public readonly Material CabinetBlack, GrilleGrey, ConeDark, RedLed;

        public CinematicPropFactory()
        {
            Gold          = MakeMat(new Color(0.92f, 0.74f, 0.22f), 0.82f, 0.78f);
            BrightGold    = MakeMat(new Color(0.98f, 0.84f, 0.30f), 0.88f, 0.85f);
            AntiqueGold   = MakeMat(new Color(0.68f, 0.52f, 0.18f), 0.76f, 0.88f);
            ObsidianStone = MakeMat(new Color(0.05f, 0.08f, 0.09f), 0.92f, 0.25f);
            JadeAccent    = MakeMat(new Color(0.10f, 0.32f, 0.28f), 0.78f, 0.18f);
            Silver        = MakeMat(new Color(0.84f, 0.86f, 0.90f), 0.86f, 0.85f);
            BananaLeaf    = MakeMat(new Color(0.18f, 0.48f, 0.20f), 0.22f, 0.0f);
            Jasmine       = MakeMat(new Color(0.98f, 0.97f, 0.92f), 0.18f, 0.0f);
            Marigold      = MakeMat(new Color(0.98f, 0.72f, 0.12f), 0.25f, 0.0f);
            LotusPink     = MakeMat(new Color(0.94f, 0.56f, 0.68f), 0.28f, 0.0f);
            CrimsonSilk   = MakeMat(new Color(0.76f, 0.14f, 0.18f), 0.45f, 0.10f);
            FruitOrange   = MakeMat(new Color(0.88f, 0.42f, 0.14f), 0.35f, 0.0f);
            FruitRed      = MakeMat(new Color(0.76f, 0.18f, 0.18f), 0.38f, 0.0f);
            Porcelain     = MakeMat(new Color(0.96f, 0.96f, 0.94f), 0.82f, 0.05f);
            CakeCream     = MakeMat(new Color(0.86f, 0.82f, 0.74f), 0.28f, 0.0f);
            TableCloth    = MakeMat(new Color(0.82f, 0.74f, 0.72f), 0.18f, 0.0f);
            CabinetBlack  = MakeMat(new Color(0.06f, 0.06f, 0.07f), 0.22f, 0.10f);
            GrilleGrey    = MakeMat(new Color(0.14f, 0.15f, 0.17f), 0.45f, 0.60f);
            ConeDark      = MakeMat(new Color(0.02f, 0.02f, 0.025f), 0.35f, 0.10f);
            RedLed        = MakeMat(new Color(0.85f, 0.20f, 0.18f), 0.65f, 0.40f);
        }

        public Material MakeMat(Color c, float smoothness, float metallic)
        {
            var m = new Material(Shader.Find("Standard")) { color = c };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            AllMaterials.Add(m);
            return m;
        }

        public Transform AddPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr && mat) mr.sharedMaterial = mat;
            return go.transform;
        }

        /// <summary>
        /// Hero prop: Mysterious Antique Khmer Necklace worn by Bopha over her collarbone.
        /// Crafted with aged gold filigree, dark obsidian-jade carved amulet, and subtle moonlight gleam
        /// so 100mm macro extreme close-ups look mysterious and unforgettable.
        /// </summary>
        public Transform AttachHeroAntiqueNecklace(Transform brideRoot)
        {
            Transform chestBone = FindDeep(brideRoot, "Bip01 Spine2") ?? brideRoot;
            var anchor = new GameObject("Hero Mysterious Antique Necklace");
            anchor.transform.SetParent(chestBone, false);
            anchor.transform.position = chestBone.position;
            anchor.transform.rotation = brideRoot.rotation;
            AllCreated.Add(anchor);

            // Delicate aged-gold chain curving around collarbone
            const int beads = 14;
            for (int i = 0; i < beads; i++)
            {
                float a = Mathf.Lerp(-72f, 72f, i / (float)(beads - 1)) * Mathf.Deg2Rad;
                float x = Mathf.Sin(a) * 0.095f;
                float y = 0.125f - Mathf.Cos(a) * 0.065f;
                float z = 0.055f + Mathf.Cos(a) * 0.068f;
                AddPart(anchor.transform, $"ChainLink_{i}", new Vector3(x, y, z), new Vector3(0.011f, 0.011f, 0.011f), AntiqueGold, PrimitiveType.Sphere);
            }

            // Central Antique Khmer Carved Amulet Pendant resting cleanly on upper sternum (unobstructed!)
            var pendant = new GameObject("AntiqueAmuletPendant");
            pendant.transform.SetParent(anchor.transform, false);
            pendant.transform.localPosition = new Vector3(0f, 0.056f, 0.122f);

            // Ornate Khmer lotus-spire gold bezel frame (flat sculpted backing — zero horizontal lip!)
            AddPart(pendant.transform, "AmuletOuterHalo", new Vector3(0f, 0f, -0.001f), new Vector3(0.050f, 0.066f, 0.006f), AntiqueGold, PrimitiveType.Sphere);
            AddPart(pendant.transform, "AmuletBezel",     new Vector3(0f, 0f,  0.001f), new Vector3(0.042f, 0.056f, 0.008f), AntiqueGold, PrimitiveType.Capsule);
            // Dark ancient obsidian-jade inlaid stone at heart of amulet
            AddPart(pendant.transform, "ObsidianCore", new Vector3(0f, 0f, 0.005f), new Vector3(0.028f, 0.038f, 0.008f), ObsidianStone, PrimitiveType.Sphere);
            // Subtle eerie antique emerald-gold rune engraving (barely catches moonlight!)
            var runeMat = MakeMat(new Color(0.36f, 0.62f, 0.54f), 0.90f, 0.45f);
            runeMat.EnableKeyword("_EMISSION");
            runeMat.SetColor("_EmissionColor", new Color(0.18f, 0.42f, 0.38f) * 0.85f);
            AddPart(pendant.transform, "AncientEngraving", new Vector3(0f, 0.002f, 0.0095f), new Vector3(0.009f, 0.017f, 0.003f), runeMat, PrimitiveType.Capsule);
            // Top Khmer crown finial & bottom teardrop gold tassel
            AddPart(pendant.transform, "TopSpire", new Vector3(0f, 0.037f, 0.002f), new Vector3(0.012f, 0.018f, 0.009f), BrightGold, PrimitiveType.Capsule);
            AddPart(pendant.transform, "BottomDrop", new Vector3(0f, -0.038f, 0.002f), new Vector3(0.011f, 0.016f, 0.009f), AntiqueGold, PrimitiveType.Sphere);
            AddPart(pendant.transform, "SideWingL", new Vector3(-0.026f, 0.004f, 0.002f), new Vector3(0.009f, 0.022f, 0.006f), AntiqueGold, PrimitiveType.Capsule);
            AddPart(pendant.transform, "SideWingR", new Vector3( 0.026f, 0.004f, 0.002f), new Vector3(0.009f, 0.022f, 0.006f), AntiqueGold, PrimitiveType.Capsule);

            return pendant.transform;
        }

        public GameObject CreateJerngPeanTray(Transform holder)
        {
            var go = new GameObject("Khmer Jerng Pean");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 0.94f, 0.36f);
            go.transform.localScale = Vector3.one * 0.76f;
            AddPart(go.transform, "FootBase",    new Vector3(0f, -0.15f, 0f), new Vector3(0.24f, 0.03f, 0.24f), BrightGold, PrimitiveType.Cylinder);
            AddPart(go.transform, "Stem",        new Vector3(0f, -0.07f, 0f), new Vector3(0.09f, 0.09f, 0.09f), Gold,       PrimitiveType.Cylinder);
            AddPart(go.transform, "BowlLower",   new Vector3(0f,  0.01f, 0f), new Vector3(0.32f, 0.04f, 0.32f), Gold,       PrimitiveType.Cylinder);
            AddPart(go.transform, "BowlRim",     new Vector3(0f,  0.05f, 0f), new Vector3(0.46f, 0.03f, 0.46f), BrightGold, PrimitiveType.Cylinder);
            AddPart(go.transform, "BaiseyCone",  new Vector3(0f,  0.19f, 0f), new Vector3(0.22f, 0.19f, 0.22f), BananaLeaf, PrimitiveType.Capsule);
            AddPart(go.transform, "JasmineRing", new Vector3(0f,  0.12f, 0f), new Vector3(0.34f, 0.045f,0.34f), Jasmine,    PrimitiveType.Cylinder);
            AddPart(go.transform, "MarigoldTop", new Vector3(0f,  0.34f, 0f), new Vector3(0.11f, 0.11f, 0.11f), Marigold,   PrimitiveType.Sphere);
            AddPart(go.transform, "LotusAccent", new Vector3(0f,  0.22f, 0.12f), new Vector3(0.08f, 0.08f, 0.08f), LotusPink, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateCeremonialPkaSla(Transform holder)
        {
            var go = new GameObject("Khmer Ceremonial Pka Sla");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 1.06f, 0.38f);
            AddPart(go.transform, "GoldStem",    new Vector3(0f, 0.08f, 0f), new Vector3(0.055f, 0.30f, 0.055f), BrightGold,  PrimitiveType.Cylinder);
            AddPart(go.transform, "SilkRibbon",  new Vector3(0f, 0.18f, 0f), new Vector3(0.11f,  0.055f,0.11f),  CrimsonSilk, PrimitiveType.Cylinder);
            AddPart(go.transform, "LeafCollar",  new Vector3(0f, 0.32f, 0f), new Vector3(0.28f,  0.07f, 0.28f),  BananaLeaf,  PrimitiveType.Cylinder);
            AddPart(go.transform, "PkaCenter",   new Vector3(0f, 0.54f, 0f), new Vector3(0.14f,  0.22f, 0.14f),  Jasmine,     PrimitiveType.Capsule);
            var sL = AddPart(go.transform, "PkaSprayL", new Vector3(-0.13f, 0.48f, 0.02f), new Vector3(0.09f, 0.18f, 0.09f), Marigold, PrimitiveType.Capsule);
            sL.localRotation = Quaternion.Euler(0f, 0f, 26f);
            var sR = AddPart(go.transform, "PkaSprayR", new Vector3( 0.13f, 0.48f, 0.02f), new Vector3(0.09f, 0.18f, 0.09f), Marigold, PrimitiveType.Capsule);
            sR.localRotation = Quaternion.Euler(0f, 0f, -26f);
            AddPart(go.transform, "PkaSprayF",   new Vector3(0f, 0.46f, 0.12f), new Vector3(0.10f, 0.15f, 0.10f), LotusPink,  PrimitiveType.Sphere);
            AddPart(go.transform, "PkaCrownTip", new Vector3(0f, 0.74f, 0f),    new Vector3(0.10f, 0.10f, 0.10f), BrightGold, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateKhmerOfferingTray(Transform holder, int variantIndex, bool castShadows)
        {
            var go = new GameObject("Khmer Ceremonial Offering Tray");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 1.05f, 0.42f);
            AddPart(go.transform, "Pedestal", new Vector3(0f, -0.06f, 0f), new Vector3(0.18f, 0.08f, 0.18f), Gold, PrimitiveType.Cylinder);
            AddPart(go.transform, "Platter",  new Vector3(0f,  0.02f, 0f), new Vector3(0.42f, 0.03f, 0.42f), BrightGold, PrimitiveType.Cylinder);

            int style = variantIndex % 3;
            if (style == 0)
            {
                AddPart(go.transform, "BananaLeafCone", new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.18f, 0.24f), BananaLeaf, PrimitiveType.Capsule);
                AddPart(go.transform, "FruitCluster",   new Vector3(0.08f, 0.08f, 0.05f), new Vector3(0.14f, 0.11f, 0.14f), FruitOrange, PrimitiveType.Sphere);
                AddPart(go.transform, "JasmineAccent",  new Vector3(-0.07f, 0.09f, 0.06f), new Vector3(0.10f, 0.08f, 0.10f), Jasmine, PrimitiveType.Sphere);
            }
            else if (style == 1)
            {
                AddPart(go.transform, "GiftSilkWrap", new Vector3(0f, 0.12f, 0f), new Vector3(0.28f, 0.16f, 0.24f), CrimsonSilk, PrimitiveType.Cube);
                AddPart(go.transform, "GiftRibbon",   new Vector3(0f, 0.21f, 0f), new Vector3(0.10f, 0.06f, 0.10f), BrightGold,  PrimitiveType.Sphere);
            }
            else
            {
                AddPart(go.transform, "FruitMain",  new Vector3(0f, 0.11f, 0f), new Vector3(0.24f, 0.14f, 0.24f), FruitRed, PrimitiveType.Sphere);
                AddPart(go.transform, "FruitSideL", new Vector3(-0.10f, 0.08f, 0.06f), new Vector3(0.13f, 0.10f, 0.13f), Marigold, PrimitiveType.Sphere);
                AddPart(go.transform, "FruitSideR", new Vector3( 0.10f, 0.08f, 0.04f), new Vector3(0.13f, 0.10f, 0.13f), BananaLeaf, PrimitiveType.Sphere);
            }

            if (!castShadows)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    if (r) r.shadowCastingMode = ShadowCastingMode.Off;

            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateGaatSahTray(Vector3 worldPos)
        {
            var go = new GameObject("Gaat Sah Scissors & Blessing Tray");
            go.transform.position = worldPos;
            AddPart(go.transform, "Pedestal", new Vector3(0f, 0.30f, 0f), new Vector3(0.32f, 0.30f, 0.32f), Gold, PrimitiveType.Cylinder);
            AddPart(go.transform, "SilverTray", new Vector3(0f, 0.62f, 0f), new Vector3(0.48f, 0.025f, 0.48f), Silver, PrimitiveType.Cylinder);
            var scL = AddPart(go.transform, "ScissorsBlade1", new Vector3(-0.04f, 0.66f, 0.02f), new Vector3(0.02f, 0.01f, 0.20f), BrightGold, PrimitiveType.Cube);
            scL.localRotation = Quaternion.Euler(0f, 18f, 0f);
            var scR = AddPart(go.transform, "ScissorsBlade2", new Vector3(0.04f, 0.66f, 0.02f), new Vector3(0.02f, 0.01f, 0.20f), BrightGold, PrimitiveType.Cube);
            scR.localRotation = Quaternion.Euler(0f, -18f, 0f);
            AddPart(go.transform, "PerfumeBottle", new Vector3(0.12f, 0.70f, -0.05f), new Vector3(0.07f, 0.10f, 0.07f), LotusPink, PrimitiveType.Cylinder);
            AddPart(go.transform, "JasminePetals", new Vector3(-0.11f, 0.65f, -0.04f), new Vector3(0.12f, 0.03f, 0.12f), Jasmine, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateKhmerTeaService(Vector3 worldPos)
        {
            var go = new GameObject("Khmer Ceremonial Tea Service");
            go.transform.position = worldPos;
            AddPart(go.transform, "BrassTray", new Vector3(0f, 0.14f, 0f), new Vector3(0.54f, 0.025f, 0.38f), BrightGold, PrimitiveType.Cube);
            AddPart(go.transform, "TeapotBody", new Vector3(-0.09f, 0.24f, 0f), new Vector3(0.15f, 0.14f, 0.15f), Gold, PrimitiveType.Sphere);
            AddPart(go.transform, "TeapotLid",  new Vector3(-0.09f, 0.32f, 0f), new Vector3(0.07f, 0.04f, 0.07f), BrightGold, PrimitiveType.Sphere);
            AddPart(go.transform, "Cup1", new Vector3(0.10f, 0.19f,  0.07f), new Vector3(0.065f, 0.045f, 0.065f), Porcelain, PrimitiveType.Cylinder);
            AddPart(go.transform, "Cup2", new Vector3(0.10f, 0.19f, -0.07f), new Vector3(0.065f, 0.045f, 0.065f), Porcelain, PrimitiveType.Cylinder);
            AddPart(go.transform, "Cup3", new Vector3(0.19f, 0.19f,  0.00f), new Vector3(0.065f, 0.045f, 0.065f), Porcelain, PrimitiveType.Cylinder);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreatePopilCandleHolder(Vector3 worldPos)
        {
            var go = new GameObject("Sacred Popil Brass Leaf Candle");
            go.transform.position = worldPos;
            var leaf = AddPart(go.transform, "PopilBrassLeaf", new Vector3(0f, -0.04f, -0.04f), new Vector3(0.13f, 0.18f, 0.015f), BrightGold, PrimitiveType.Capsule);
            leaf.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            AddPart(go.transform, "CandleStick", new Vector3(0f, -0.04f, 0.02f), new Vector3(0.026f, 0.09f, 0.026f), Jasmine, PrimitiveType.Cylinder);

            var flameMat = MakeMat(new Color(1f, 0.85f, 0.35f), 0.5f, 0f);
            flameMat.EnableKeyword("_EMISSION");
            flameMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.20f) * 3.8f);
            AddPart(go.transform, "FlameOrb", new Vector3(0f, 0.055f, 0.02f), new Vector3(0.045f, 0.095f, 0.045f), flameMat, PrimitiveType.Sphere);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.36f);
            light.intensity = 2.8f;
            light.range = 6.0f;
            light.shadows = LightShadows.None;
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateChongDaiBowl(Vector3 worldPos)
        {
            var go = new GameObject("Chong Dai Silver Thread Bowl");
            go.transform.position = worldPos;
            AddPart(go.transform, "BowlBase", new Vector3(0f, 0.06f, 0f), new Vector3(0.24f, 0.07f, 0.24f), Silver, PrimitiveType.Cylinder);
            AddPart(go.transform, "RedThreads", new Vector3(0f, 0.12f, 0f), new Vector3(0.19f, 0.06f, 0.19f), CrimsonSilk, PrimitiveType.Sphere);
            AddPart(go.transform, "JasmineMix", new Vector3(0.04f, 0.15f, 0.02f), new Vector3(0.08f, 0.04f, 0.08f), Jasmine, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateMcMicrophoneStand(Vector3 worldPos)
        {
            var go = new GameObject("Wedding MC Microphone Stand");
            go.transform.position = worldPos;
            AddPart(go.transform, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(0.32f, 0.03f, 0.32f), CabinetBlack, PrimitiveType.Cylinder);
            AddPart(go.transform, "Pole", new Vector3(0f, 0.74f, 0f), new Vector3(0.025f, 0.72f, 0.025f), Silver, PrimitiveType.Cylinder);
            AddPart(go.transform, "MicHead", new Vector3(0f, 1.48f, 0.05f), new Vector3(0.06f, 0.08f, 0.06f), Silver, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateWeddingCakeTable(Vector3 pos)
        {
            var go = new GameObject("Khmer Wedding Cake Table");
            go.transform.position = pos;
            AddPart(go.transform, "TableCloth",   new Vector3(0f, 0.45f, 0f), new Vector3(1.05f, 0.45f, 1.05f), TableCloth, PrimitiveType.Cylinder);
            AddPart(go.transform, "CakeTier1",    new Vector3(0f, 1.02f, 0f), new Vector3(0.56f, 0.14f, 0.56f), CakeCream,  PrimitiveType.Cylinder);
            AddPart(go.transform, "CakeTier2",    new Vector3(0f, 1.24f, 0f), new Vector3(0.40f, 0.12f, 0.40f), CakeCream,  PrimitiveType.Cylinder);
            AddPart(go.transform, "CakeTier3",    new Vector3(0f, 1.42f, 0f), new Vector3(0.24f, 0.10f, 0.24f), CakeCream,  PrimitiveType.Cylinder);
            AddPart(go.transform, "CakeGoldTrim", new Vector3(0f, 1.54f, 0f), new Vector3(0.10f, 0.08f, 0.10f), BrightGold, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreatePkaSlaPetalShower(Vector3 pos)
        {
            var go = new GameObject("Cinematic Pka Sla Flower Shower");
            go.transform.position = pos;
            var runner = go.AddComponent<PkaSlaPetalDrift>();
            runner.Init(pos);
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Traditional trailing golden silk Sbai sash draped from Groom's shoulder/waist backward
        /// so Bopha can gently hold the end (grabPoint) while walking the ceremonial half-circle!
        /// </summary>
        public GameObject CreateGroomSbaiSash(Transform groomRoot, out Transform grabPoint)
        {
            var root = new GameObject("Ceremonial Groom Golden Sbai Sash");
            root.transform.SetParent(groomRoot, false);
            root.transform.localPosition = new Vector3(0f, 1.06f, 0f);
            root.transform.localRotation = Quaternion.identity;

            // Sleek continuous golden silk Sbai ribbon draping smoothly from Groom's back/shoulder to Bopha's hand
            var upperDrape = AddPart(root.transform, "SbaiUpperDrape", new Vector3(-0.04f, 0.14f, -0.26f), new Vector3(0.095f, 0.008f, 0.36f), BrightGold, PrimitiveType.Cube);
            upperDrape.localRotation = Quaternion.Euler(24f, -4f, -6f);

            var lowerTail = AddPart(root.transform, "SbaiLowerTail", new Vector3(0.01f, -0.02f, -0.54f), new Vector3(0.092f, 0.008f, 0.36f), BrightGold, PrimitiveType.Cube);
            lowerTail.localRotation = Quaternion.Euler(14f, 4f, 2f);

            // Soft gold embroidered trim at the exact point Bopha's hand holds!
            var endTip = AddPart(root.transform, "SbaiGoldTrimEnd", new Vector3(0.03f, -0.06f, -0.68f), new Vector3(0.095f, 0.014f, 0.07f), Gold, PrimitiveType.Cube);
            grabPoint = endTip;
            AllCreated.Add(root);
            return root;
        }

        public GameObject CreateCambodianBassSpeakerTowers(Vector3 danceCenter)
        {
            var root = new GameObject("Cambodian Night Wedding Bass Speaker Towers");
            var wooferCones = new List<Transform>();
            var partyLights = new List<Light>();

            // Placed cleanly inside the cleared right-side zone (where the 6-chair stage & Pinpeat music were removed!)
            Vector3[] towerPositions =
            {
                new(14.8f, CinematicCameraRig.GroundHeightAt(14.8f,  2.6f, SiteLayout.HillElevation),  2.6f),
                new(14.8f, CinematicCameraRig.GroundHeightAt(14.8f, -2.6f, SiteLayout.HillElevation), -2.6f),
            };

            for (int tIdx = 0; tIdx < towerPositions.Length; tIdx++)
            {
                Vector3 tp = towerPositions[tIdx];
                var tower = new GameObject($"Khmer Bass Stack {tIdx + 1}");
                tower.transform.SetParent(root.transform, false);
                Vector3 faceDance = danceCenter - tp; faceDance.y = 0f;
                tower.transform.SetPositionAndRotation(tp, Quaternion.LookRotation(faceDance.normalized));

                for (int stack = 0; stack < 2; stack++)
                {
                    float y = 0.52f + stack * 1.04f;
                    AddPart(tower.transform, $"SubCabinet_{stack}", new Vector3(0f, y, 0f), new Vector3(1.18f, 0.98f, 0.88f), CabinetBlack, PrimitiveType.Cube);
                    AddPart(tower.transform, $"SubTrim_{stack}", new Vector3(0f, y, 0.43f), new Vector3(1.10f, 0.90f, 0.04f), GrilleGrey, PrimitiveType.Cube);
                    var cone = AddPart(tower.transform, $"BassCone_{stack}", new Vector3(0f, y, 0.45f), new Vector3(0.68f, 0.08f, 0.68f), ConeDark, PrimitiveType.Cylinder);
                    cone.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    wooferCones.Add(cone);
                    AddPart(tower.transform, $"RedAccent_{stack}", new Vector3(0f, y + 0.44f, 0.45f), new Vector3(0.92f, 0.03f, 0.03f), RedLed, PrimitiveType.Cube);
                }

                AddPart(tower.transform, "TopHornCabinet", new Vector3(0f, 2.52f, 0f), new Vector3(0.92f, 0.86f, 0.72f), CabinetBlack, PrimitiveType.Cube);
                var topCone = AddPart(tower.transform, "MidCone", new Vector3(0f, 2.38f, 0.36f), new Vector3(0.46f, 0.07f, 0.46f), ConeDark, PrimitiveType.Cylinder);
                topCone.localRotation = Quaternion.Euler(90f, 0f, 0f);
                wooferCones.Add(topCone);

                var lampGo = new GameObject($"BassPartyLight_{tIdx + 1}");
                lampGo.transform.SetParent(tower.transform, false);
                lampGo.transform.localPosition = new Vector3(0f, 3.15f, 0.35f);
                var light = lampGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = tIdx == 0 ? new Color(1.0f, 0.62f, 0.24f) : new Color(1.0f, 0.34f, 0.48f);
                light.intensity = 3.6f;
                light.range = 16f;
                light.shadows = LightShadows.None;
                partyLights.Add(light);
            }

            Vector3 ampPos = new(15.2f, CinematicCameraRig.GroundHeightAt(15.2f, 0.0f, SiteLayout.HillElevation), 0.0f);
            var amp = new GameObject("Khmer Wedding Sound Amp Rack");
            amp.transform.SetParent(root.transform, false);
            amp.transform.SetPositionAndRotation(ampPos, Quaternion.Euler(0f, -90f, 0f));
            AddPart(amp.transform, "AmpRack", new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.05f, 0.65f), CabinetBlack, PrimitiveType.Cube);
            AddPart(amp.transform, "MixerPanel", new Vector3(0f, 1.12f, 0.04f), new Vector3(0.96f, 0.09f, 0.52f), GrilleGrey, PrimitiveType.Cube);

            var pulse = root.AddComponent<CambodianBassPulse>();
            pulse.Init(wooferCones.ToArray(), partyLights.ToArray());
            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Handheld villager flashlight with bright glowing lens & wide sweeping beam for the dark forest search!
        /// </summary>
        public GameObject CreateVillagerSearchFlashlight(Transform villagerRoot, int idx)
        {
            Transform hand = FindDeep(villagerRoot, "Bip01 R Hand") ?? villagerRoot;
            var go = new GameObject($"Villager Search Flashlight {idx + 1}");
            go.transform.SetParent(hand, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var body = AddPart(go.transform, "TorchBody", new Vector3(0f, 0f, 0.07f), new Vector3(0.045f, 0.045f, 0.22f), CabinetBlack, PrimitiveType.Cylinder);
            body.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var bulbMat = MakeMat(new Color(1f, 0.96f, 0.85f), 0.9f, 0f);
            bulbMat.EnableKeyword("_EMISSION");
            bulbMat.SetColor("_EmissionColor", new Color(1.0f, 0.94f, 0.78f) * 5.0f);
            AddPart(go.transform, "TorchLens", new Vector3(0f, 0f, 0.19f), new Vector3(0.065f, 0.065f, 0.03f), bulbMat, PrimitiveType.Sphere);

            // Clean real Spot light pool cutting through the dark forest floor & trunks (no opaque fake cylinder!)
            var spot = go.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.92f, 0.74f);
            spot.intensity = 3.2f;
            spot.range = 24f;
            spot.spotAngle = 36f;
            spot.shadows = LightShadows.None;

            var aim = go.AddComponent<HandFlashlightAim>();
            aim.Init(villagerRoot, idx * 1.17f);
            AllCreated.Add(go);
            return go;
        }

        public void DisposeAll()
        {
            foreach (var go in AllCreated) if (go) Object.Destroy(go);
            foreach (var m in AllMaterials) if (m) Object.Destroy(m);
            AllCreated.Clear();
            AllMaterials.Clear();
        }

        static Transform FindDeep(Transform parent, string targetName)
        {
            if (!parent) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeep(parent.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }
    }

    /// <summary>
    /// Aims a villager's handheld search flashlight forward along their walk direction
    /// with a realistic side-to-side sweeping search beam through the dark forest mist.
    /// </summary>
    public sealed class HandFlashlightAim : MonoBehaviour
    {
        Transform ownerRoot;
        float sweepPhase;

        public void Init(Transform root, float phase)
        {
            ownerRoot = root;
            sweepPhase = phase;
        }

        void LateUpdate()
        {
            if (!ownerRoot) return;
            float yaw = Mathf.Sin(Time.time * 1.9f + sweepPhase) * 26f;
            float pitch = 10f + Mathf.Sin(Time.time * 1.15f + sweepPhase * 0.7f) * 5f;
            transform.rotation = ownerRoot.rotation * Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
