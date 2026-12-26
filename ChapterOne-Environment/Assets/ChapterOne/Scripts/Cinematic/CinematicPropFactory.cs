using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Shared-material PBR prop builder for all Khmer wedding ceremonies and the hero
    /// Mysterious Antique Necklace worn by Bopha.
    /// </summary>
    public sealed partial class CinematicPropFactory
    {
        public readonly List<GameObject> AllCreated = new();
        public readonly List<Material> AllMaterials = new();

        public readonly Material Gold, BrightGold, AntiqueGold, ObsidianStone, JadeAccent;
        public readonly Material Silver, BananaLeaf, Jasmine, Marigold, LotusPink, CrimsonSilk;
        public readonly Material FruitOrange, FruitRed, Porcelain, DarkTeak, BrocadeGold, VelvetIvory;

        readonly Texture2D texMetalColor, texMetalNorm, texFabricColor, texFabricNorm;
        readonly Texture2D texWoodColor, texWoodNorm, texCarvedTeak, texSbaiLace, texSbaiNorm, texFlashCookie;

        public CinematicPropFactory()
        {
            texMetalColor  = Resources.Load<Texture2D>("RemasterPBR/Metal033_Color");
            texMetalNorm   = Resources.Load<Texture2D>("RemasterPBR/Metal033_Normal");
            texFabricColor = Resources.Load<Texture2D>("RemasterPBR/Fabric035_Color");
            texFabricNorm  = Resources.Load<Texture2D>("RemasterPBR/Fabric035_Normal");
            texWoodColor   = Resources.Load<Texture2D>("RemasterPBR/Wood066_Color");
            texWoodNorm    = Resources.Load<Texture2D>("RemasterPBR/Wood066_Normal");
            texCarvedTeak  = Resources.Load<Texture2D>("RemasterPBR/CarvedTeak");
            texSbaiLace    = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace");
            texSbaiNorm    = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace_Normal");
            texFlashCookie = Resources.Load<Texture2D>("RemasterPBR/FlashlightMistCookie");

            Gold          = MakeTexturedMat(new Color(0.88f, 0.70f, 0.24f), 0.72f, 0.78f, texMetalColor, texMetalNorm, 0.45f, Vector2.one * 2f);
            BrightGold    = MakeTexturedMat(new Color(0.96f, 0.80f, 0.30f), 0.80f, 0.84f, texMetalColor, texMetalNorm, 0.35f, Vector2.one * 2f);
            AntiqueGold   = MakeTexturedMat(new Color(0.68f, 0.50f, 0.18f), 0.70f, 0.86f, texMetalColor, texMetalNorm, 0.65f, Vector2.one * 3f);
            ObsidianStone = MakeMat(new Color(0.04f, 0.07f, 0.08f), 0.92f, 0.25f);
            JadeAccent    = MakeMat(new Color(0.10f, 0.34f, 0.29f), 0.78f, 0.18f);
            Silver        = MakeTexturedMat(new Color(0.84f, 0.86f, 0.90f), 0.80f, 0.84f, texMetalColor, texMetalNorm, 0.40f, Vector2.one * 2f);
            BananaLeaf    = MakeTexturedMat(new Color(0.20f, 0.46f, 0.20f), 0.26f, 0.0f,  texFabricColor, texFabricNorm, 0.50f, Vector2.one * 3f);
            Jasmine       = MakeMat(new Color(0.97f, 0.95f, 0.89f), 0.20f, 0.0f);
            Marigold      = MakeMat(new Color(0.96f, 0.68f, 0.12f), 0.26f, 0.0f);
            LotusPink     = MakeMat(new Color(0.92f, 0.52f, 0.64f), 0.28f, 0.0f);
            CrimsonSilk   = MakeTexturedMat(new Color(0.68f, 0.12f, 0.15f), 0.36f, 0.08f, texFabricColor, texFabricNorm, 0.72f, Vector2.one * 3f);
            FruitOrange   = MakeMat(new Color(0.86f, 0.44f, 0.12f), 0.40f, 0.0f);
            FruitRed      = MakeMat(new Color(0.72f, 0.16f, 0.18f), 0.42f, 0.0f);
            Porcelain     = MakeMat(new Color(0.96f, 0.95f, 0.92f), 0.84f, 0.04f);
            DarkTeak      = MakeTexturedMat(new Color(0.38f, 0.24f, 0.14f), 0.34f, 0.02f, texCarvedTeak ? texCarvedTeak : texWoodColor, texWoodNorm, 0.75f, Vector2.one * 2f);
            BrocadeGold   = MakeTexturedMat(new Color(0.96f, 0.84f, 0.44f), 0.44f, 0.28f, texSbaiLace ? texSbaiLace : texFabricColor, texSbaiNorm ? texSbaiNorm : texFabricNorm, 0.80f, Vector2.one * 2f);
            VelvetIvory   = MakeTexturedMat(new Color(0.95f, 0.90f, 0.78f), 0.28f, 0.04f, texFabricColor, texFabricNorm, 0.68f, Vector2.one * 3f);
        }

        public Material MakeTexturedMat(Color c, float smoothness, float metallic, Texture2D albedo, Texture2D normal, float bumpScale, Vector2 tiling)
        {
            var m = MakeMat(c, smoothness, metallic);
            if (albedo)
            {
                m.mainTexture = albedo;
                m.mainTextureScale = tiling;
            }
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", tiling);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            return m;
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

        public Transform AddMeshPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat) mr.sharedMaterial = mat;
            return go.transform;
        }

        public static void AttachGripHandles(Transform propRoot, Vector3 leftLocalPos, Vector3 rightLocalPos)
        {
            var l = new GameObject("LeftGrip");
            l.transform.SetParent(propRoot, false);
            l.transform.localPosition = leftLocalPos;
            var r = new GameObject("RightGrip");
            r.transform.SetParent(propRoot, false);
            r.transform.localPosition = rightLocalPos;
        }

        public static void BindPropGrips(KhmerHumanAnimator anim, GameObject prop)
        {
            if (!anim) return;
            if (!prop)
            {
                anim.ClearPropGrips();
                return;
            }
            var lg = prop.transform.Find("LeftGrip");
            var rg = prop.transform.Find("RightGrip");
            anim.SetPropGrips(prop.transform, lg, rg);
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
            // Held proudly close at solar-plexus height; wrists sit behind & UNDERNEATH the golden lotus bowl belly
            // so open palms cradle straight upward from below (never touching the banana-leaf spire!)
            go.transform.localPosition = new Vector3(0f, 0.99f, 0.27f);
            go.transform.localScale = Vector3.one * 0.78f;
            AddMeshPart(go.transform, "LotusBowl",  Vector3.zero, Vector3.one, BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddMeshPart(go.transform, "BaiseyCone", new Vector3(0f, 0.03f, 0f), new Vector3(0.95f, 1.05f, 0.95f), BananaLeaf, KhmerMeshLibrary.SculptedBaiseySpire());
            AddMeshPart(go.transform, "JasmineRing", new Vector3(0f, 0.075f, 0f), new Vector3(1.85f, 1.45f, 1.85f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
            AddPart(go.transform, "MarigoldTop", new Vector3(0f, 0.32f, 0f), new Vector3(0.085f, 0.085f, 0.085f), Marigold, PrimitiveType.Sphere);
            AddPart(go.transform, "LotusAccent", new Vector3(0f, 0.16f, 0.105f), new Vector3(0.068f, 0.068f, 0.068f), LotusPink, PrimitiveType.Sphere);
            AttachGripHandles(go.transform, new Vector3(-0.130f, -0.095f, -0.105f), new Vector3(0.130f, -0.095f, -0.105f));
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Traditional Cambodian Ceremonial Wedding Umbrella (ឆ័ត្រប្រពៃណី) carried by the Lead Sub-Groom
        /// shading the Groom during Hae Jomnun / Hae Konlos. Tilted gracefully toward the Groom (-X local)
        /// with exact LeftGrip &amp; RightGrip shaft handles for two-handed Arm IK!
        /// </summary>
        public GameObject CreateCeremonialWeddingUmbrella(Transform holder, bool tiltTowardLeft = true)
        {
            var go = new GameObject("Khmer Ceremonial Wedding Umbrella");
            go.transform.SetParent(holder, false);
            float sideSign = tiltTowardLeft ? 1f : -1f;
            // Held comfortably in front of Sub-Groom's chest and tilted gently toward Groom beside him
            go.transform.localPosition = new Vector3(-0.12f * sideSign, 1.16f, 0.28f);
            go.transform.localRotation = Quaternion.Euler(7f, 0f, 18f * sideSign);

            // Warm ceremonial gold that gleams richly even in shaded undersides (avoids dark metallic sky reflection)
            Material warmTrimGold = MakeMat(new Color(0.98f, 0.80f, 0.28f), 0.56f, 0.34f);

            // Polished teak & gold wooden shaft (from waist handle bottom up to high canopy apex)
            AddPart(go.transform, "UmbrellaShaft", new Vector3(0f, 0.38f, 0f), new Vector3(0.022f, 0.80f, 0.022f), DarkTeak, PrimitiveType.Cylinder);
            AddPart(go.transform, "GripFerruleBottom", new Vector3(0f, -0.36f, 0f), new Vector3(0.032f, 0.06f, 0.032f), warmTrimGold, PrimitiveType.Cylinder);
            AddPart(go.transform, "GripFerruleMid",    new Vector3(0f,  0.05f, 0f), new Vector3(0.028f, 0.025f, 0.028f), warmTrimGold, PrimitiveType.Cylinder);
            AddPart(go.transform, "CanopyRunnerCollar",new Vector3(0f,  0.96f, 0f), new Vector3(0.044f, 0.035f, 0.044f), warmTrimGold, PrimitiveType.Cylinder);

            // Sculpted pleated crimson-gold brocade umbrella dome + gilded scalloped trim + Angkorian lotus finial!
            var canopyRoot = new GameObject("UmbrellaCanopy");
            canopyRoot.transform.SetParent(go.transform, false);
            canopyRoot.transform.localPosition = new Vector3(0f, 1.02f, 0f);
            AddMeshPart(canopyRoot.transform, "CanopyDome", Vector3.zero, Vector3.one, CrimsonSilk, KhmerMeshLibrary.SculptedCeremonialUmbrellaCanopy());
            AddMeshPart(canopyRoot.transform, "CanopyGoldInnerOverlay", new Vector3(0f, 0.006f, 0f), new Vector3(0.68f, 0.86f, 0.68f), BrocadeGold, KhmerMeshLibrary.SculptedCeremonialUmbrellaCanopy());
            // Golden trim band encircling outer rim + 12 delicate hanging golden tassels
            AddMeshPart(canopyRoot.transform, "GoldRimBand", new Vector3(0f, -0.008f, 0f), new Vector3(10.6f, 1.15f, 10.6f), warmTrimGold, KhmerMeshLibrary.SculptedJasmineGarland());
            for (int i = 0; i < 12; i++)
            {
                float a = (i / 12f) * Mathf.PI * 2f;
                float rx = Mathf.Cos(a) * 0.675f;
                float rz = Mathf.Sin(a) * 0.675f;
                AddPart(canopyRoot.transform, $"GoldTassel_{i}", new Vector3(rx, -0.105f, rz), new Vector3(0.016f, 0.045f, 0.016f), warmTrimGold, PrimitiveType.Capsule);
            }
            // Underside radiating golden spokes for realism from low angles
            for (int r = 0; r < 8; r++)
            {
                float a = (r / 8f) * Mathf.PI * 2f;
                var spoke = AddPart(canopyRoot.transform, $"Spoke_{r}", new Vector3(Mathf.Cos(a) * 0.30f, 0.04f, Mathf.Sin(a) * 0.30f), new Vector3(0.008f, 0.32f, 0.008f), warmTrimGold, PrimitiveType.Cylinder);
                spoke.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 78f);
            }
            // Golden Angkorian lotus finial spire on apex
            AddPart(canopyRoot.transform, "FinialBase", new Vector3(0f, 0.25f, 0f), new Vector3(0.068f, 0.032f, 0.068f), warmTrimGold, PrimitiveType.Sphere);
            AddPart(canopyRoot.transform, "FinialSpire", new Vector3(0f, 0.34f, 0f), new Vector3(0.022f, 0.10f, 0.022f), warmTrimGold, PrimitiveType.Capsule);

            // Two-handed grip handles directly on the wooden shaft (Left lower, Right higher)
            AttachGripHandles(go.transform, new Vector3(-0.012f, -0.06f, 0f), new Vector3(0.012f, 0.16f, 0f));
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Builds the lush jasmine, marigold &amp; pink-lotus flower garland geometry onto the given parent.
        /// Used identically on the Groom's Cheung Pean, during the animated exchange, and worn around Bride &amp; Groom's necks!
        /// </summary>
        void BuildWeddingFlowerGarlandVisuals(Transform parent)
        {
            // Main lush white jasmine garland loop
            AddMeshPart(parent, "JasmineGarlandLoop", Vector3.zero, Vector3.one, Jasmine, KhmerMeshLibrary.SculptedWeddingFlowerNecklace());

            // Alternating golden marigold & pink lotus blossom accents embedded along the front U-curve
            float[] accentPhis = { -1.15f, -0.78f, -0.42f, 0f, 0.42f, 0.78f, 1.15f };
            for (int i = 0; i < accentPhis.Length; i++)
            {
                float phi = accentPhis[i];
                float cosP = Mathf.Cos(phi);
                float sinP = Mathf.Sin(phi);
                float frontW = 0.5f * (1f + cosP);
                float x = sinP * Mathf.Lerp(0.088f, 0.104f, Mathf.Sin(frontW * Mathf.PI));
                float y = Mathf.Lerp(0.062f, -0.148f, Mathf.Pow(frontW, 1.35f));
                float z = Mathf.Lerp(-0.072f, 0.136f, Mathf.Pow(frontW, 0.88f)) + 0.010f;
                Material mat = (i == 3) ? LotusPink : (i % 2 == 0 ? Marigold : LotusPink);
                float sz = (i == 3) ? 0.034f : 0.026f;
                AddPart(parent, $"BlossomAccent_{i}", new Vector3(x, y, z), Vector3.one * sz, mat, PrimitiveType.Sphere);
            }

            // Iconic Cambodian wedding garland front tassel drop (ផ្កាចុងភួង — marigold + jasmine + pink rose bud)
            AddPart(parent, "TasselStem",     new Vector3(0f, -0.185f, 0.140f), new Vector3(0.020f, 0.042f, 0.020f), Jasmine, PrimitiveType.Capsule);
            AddPart(parent, "TasselMarigold", new Vector3(0f, -0.215f, 0.142f), new Vector3(0.032f, 0.026f, 0.032f), Marigold, PrimitiveType.Sphere);
            AddPart(parent, "TasselRoseTip",  new Vector3(0f, -0.244f, 0.142f), new Vector3(0.024f, 0.030f, 0.024f), CrimsonSilk, PrimitiveType.Sphere);
        }

        /// <summary>
        /// Groom's Golden Cheung Pean (ជើងពាន) carrying TWO lush Cambodian Wedding Flower Necklaces (កម្រងផ្កា)
        /// ready for the Hae Jomnun flower-exchange ceremony at the entrance!
        /// </summary>
        public GameObject CreateGroomCheungPeanWithFlowerNecklaces(
            Transform holder,
            out GameObject trayGarlandForBride,
            out GameObject trayGarlandForGroom)
        {
            var go = new GameObject("Groom Golden Cheung Pean with Flower Necklaces");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 1.00f, 0.29f);
            go.transform.localScale = Vector3.one * 0.94f;

            // Gleaming warm brass-gold Khmer footed lotus tray (ជើងពាន) that stays rich golden even in shadow
            Material cheungPeanGold = MakeTexturedMat(new Color(0.98f, 0.80f, 0.28f), 0.64f, 0.44f, texMetalColor, texMetalNorm, 0.35f, Vector2.one * 2f);
            AddMeshPart(go.transform, "CheungPeanGoldBowl", Vector3.zero, Vector3.one, cheungPeanGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddPart(go.transform, "CrimsonSilkTrayLiner", new Vector3(0f, 0.024f, 0f), new Vector3(0.28f, 0.014f, 0.28f), CrimsonSilk, PrimitiveType.Cylinder);
            AddMeshPart(go.transform, "GoldFloralRimTrim", new Vector3(0f, 0.046f, 0f), new Vector3(2.45f, 1.15f, 2.45f), BananaLeaf, KhmerMeshLibrary.SculptedJasmineGarland());

            // Flower Necklace #1 (for Bride) coiled naturally flat atop the right-front cushion of the Cheung Pean
            trayGarlandForBride = new GameObject("TrayFlowerNecklace_ForBride");
            trayGarlandForBride.transform.SetParent(go.transform, false);
            trayGarlandForBride.transform.localPosition = new Vector3(0.036f, 0.064f, 0.018f);
            trayGarlandForBride.transform.localRotation = Quaternion.Euler(-86f, 34f, 6f);
            trayGarlandForBride.transform.localScale = new Vector3(0.76f, 0.72f, 0.68f);
            BuildWeddingFlowerGarlandVisuals(trayGarlandForBride.transform);

            // Flower Necklace #2 (for Groom) coiled neatly beside it atop the left-back cushion of the Cheung Pean
            trayGarlandForGroom = new GameObject("TrayFlowerNecklace_ForGroom");
            trayGarlandForGroom.transform.SetParent(go.transform, false);
            trayGarlandForGroom.transform.localPosition = new Vector3(-0.036f, 0.072f, -0.012f);
            trayGarlandForGroom.transform.localRotation = Quaternion.Euler(-86f, -32f, -6f);
            trayGarlandForGroom.transform.localScale = new Vector3(0.76f, 0.72f, 0.68f);
            BuildWeddingFlowerGarlandVisuals(trayGarlandForGroom.transform);

            AttachGripHandles(go.transform, new Vector3(-0.135f, -0.090f, -0.105f), new Vector3(0.135f, -0.090f, -0.105f));
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Standalone animated Wedding Flower Garland held between both hands while placing it over Bride or Groom's neck!
        /// </summary>
        public GameObject CreateHandheldWeddingFlowerNecklace(string name)
        {
            var go = new GameObject(name);
            BuildWeddingFlowerGarlandVisuals(go.transform);
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Attaches a lush Cambodian wedding flower garland necklace worn around Bride or Groom's collarbone/shoulders
        /// (parented to Bip01 Spine2 so it breathes and bows naturally during Sampeah!).
        /// </summary>
        public GameObject AttachWornWeddingFlowerNecklace(Transform actorRoot, bool isMale)
        {
            if (!actorRoot) return null;
            Transform chestBone = FindDeep(actorRoot, "Bip01 Spine2") ?? actorRoot;
            var anchor = new GameObject(isMale ? "WornGroomFlowerNecklace" : "WornBrideFlowerNecklace");
            anchor.transform.SetParent(chestBone, false);
            anchor.transform.position = chestBone.position;
            anchor.transform.rotation = actorRoot.rotation;
            // Groom's royal brocade coat is fuller over the chest, so offset forward & slightly wider so zero jasmine petals sink into the coat!
            Vector3 worldOffset = actorRoot.TransformVector(isMale
                ? new Vector3(0f, 0.164f, 0.044f)
                : new Vector3(0f, 0.134f, 0.020f));
            anchor.transform.position = chestBone.position + worldOffset;
            anchor.transform.localScale = isMale
                ? new Vector3(1.18f, 1.06f, 1.24f)
                : new Vector3(0.98f, 0.96f, 1.00f);
            BuildWeddingFlowerGarlandVisuals(anchor.transform);
            AllCreated.Add(anchor);
            return anchor;
        }

        public GameObject CreateCeremonialPkaSla(Transform holder)
        {
            var go = new GameObject("Khmer Ceremonial Pka Sla");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 1.02f, 0.29f);
            AddMeshPart(go.transform, "BrassVase", Vector3.zero, Vector3.one, BrightGold, KhmerMeshLibrary.SculptedPkaVase());
            AddMeshPart(go.transform, "SilkRibbon", new Vector3(0f, 0.045f, 0f), new Vector3(0.75f, 1.15f, 0.75f), CrimsonSilk, KhmerMeshLibrary.SculptedJasmineGarland());
            AddMeshPart(go.transform, "LeafCrown", new Vector3(0f, 0.18f, 0f), new Vector3(0.88f, 1.10f, 0.88f), BananaLeaf, KhmerMeshLibrary.SculptedBaiseySpire());
            AddMeshPart(go.transform, "JasmineGarland", new Vector3(0f, 0.21f, 0f), new Vector3(1.38f, 1.25f, 1.38f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
            var sL = AddPart(go.transform, "PkaSprayL", new Vector3(-0.10f, 0.36f, 0.02f), new Vector3(0.075f, 0.15f, 0.075f), Marigold, PrimitiveType.Capsule);
            sL.localRotation = Quaternion.Euler(0f, 0f, 26f);
            var sR = AddPart(go.transform, "PkaSprayR", new Vector3( 0.10f, 0.36f, 0.02f), new Vector3(0.075f, 0.15f, 0.075f), Marigold, PrimitiveType.Capsule);
            sR.localRotation = Quaternion.Euler(0f, 0f, -26f);
            AddPart(go.transform, "PkaSprayF",   new Vector3(0f, 0.34f, 0.10f), new Vector3(0.085f, 0.12f, 0.085f), LotusPink,  PrimitiveType.Sphere);
            AddPart(go.transform, "PkaCrownTip", new Vector3(0f, 0.50f, 0f),    new Vector3(0.078f, 0.078f, 0.078f), BrightGold, PrimitiveType.Sphere);
            AttachGripHandles(go.transform, new Vector3(-0.020f, -0.095f, -0.010f), new Vector3(0.020f, -0.020f, -0.010f));
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateKhmerOfferingTray(Transform holder, int variantIndex, bool castShadows)
        {
            var go = new GameObject("Khmer Ceremonial Offering Tray");
            go.transform.SetParent(holder, false);
            // Proud Cambodian waist/solar-plexus carry: wrists sit behind & UNDERNEATH the platter rim so open palms
            // and fingers slide flat underneath the golden platter bevel (ZERO fingers touching cones, fruit, or gift boxes!)
            go.transform.localPosition = new Vector3(0f, 1.03f, 0.29f);
            AddMeshPart(go.transform, "SculptedPlatter", Vector3.zero, Vector3.one, BrightGold, KhmerMeshLibrary.SculptedOfferingTray());

            int style = variantIndex % 3;
            if (style == 0)
            {
                AddMeshPart(go.transform, "BananaLeafBaisey", new Vector3(0f, 0.01f, 0f), new Vector3(0.95f, 0.92f, 0.95f), BananaLeaf, KhmerMeshLibrary.SculptedBaiseySpire());
                AddMeshPart(go.transform, "JasmineCollar", new Vector3(0f, 0.045f, 0f), new Vector3(1.65f, 1.25f, 1.65f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
                AddPart(go.transform, "FruitCluster",   new Vector3(0.09f, 0.055f, 0.06f), new Vector3(0.11f, 0.085f, 0.11f), FruitOrange, PrimitiveType.Sphere);
            }
            else if (style == 1)
            {
                AddPart(go.transform, "GiftSilkWrap", new Vector3(0f, 0.080f, 0f), new Vector3(0.24f, 0.12f, 0.21f), CrimsonSilk, PrimitiveType.Cube);
                AddPart(go.transform, "GiftGoldRibbonX", new Vector3(0f, 0.082f, 0f), new Vector3(0.246f, 0.124f, 0.032f), BrocadeGold, PrimitiveType.Cube);
                AddPart(go.transform, "GiftGoldRibbonZ", new Vector3(0f, 0.082f, 0f), new Vector3(0.032f, 0.124f, 0.216f), BrocadeGold, PrimitiveType.Cube);
                AddMeshPart(go.transform, "GiftGoldBow", new Vector3(0f, 0.150f, 0f), new Vector3(0.85f, 1.05f, 0.85f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland());
            }
            else
            {
                AddMeshPart(go.transform, "FruitPyramid", new Vector3(0f, 0.015f, 0f), new Vector3(1.18f, 1.15f, 1.18f), variantIndex % 2 == 0 ? FruitOrange : FruitRed, KhmerMeshLibrary.SculptedFruitCluster());
                AddMeshPart(go.transform, "FruitJasmineRim", new Vector3(0f, 0.030f, 0f), new Vector3(1.95f, 1.05f, 1.95f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
            }

            AttachGripHandles(go.transform, new Vector3(-0.145f, -0.058f, -0.122f), new Vector3(0.145f, -0.058f, -0.122f));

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
            var leaf = AddPart(go.transform, "PopilBrassLeaf", new Vector3(0f, -0.03f, -0.035f), new Vector3(0.088f, 0.125f, 0.011f), BrightGold, PrimitiveType.Capsule);
            leaf.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            AddPart(go.transform, "CandleStick", new Vector3(0f, -0.04f, 0.02f), new Vector3(0.026f, 0.09f, 0.026f), Jasmine, PrimitiveType.Cylinder);

            var flameMat = MakeMat(new Color(1f, 0.80f, 0.30f), 0.35f, 0f);
            flameMat.EnableKeyword("_EMISSION");
            flameMat.SetColor("_EmissionColor", new Color(1f, 0.65f, 0.18f) * 1.10f);
            AddPart(go.transform, "FlameOrb", new Vector3(0f, 0.048f, 0.02f), new Vector3(0.020f, 0.042f, 0.020f), flameMat, PrimitiveType.Sphere);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.76f, 0.34f);
            light.intensity = 0.52f;
            light.range = 3.4f;
            light.shadows = LightShadows.None;
            AllCreated.Add(go);
            return go;
        }

        public GameObject CreateChongDaiBowl(Vector3 worldPos)
        {
            var go = new GameObject("Chong Dai Silver Thread Bowl");
            go.transform.position = worldPos;
            AddMeshPart(go.transform, "SilverLotusBowl", new Vector3(0f, 0.14f, 0f), new Vector3(0.75f, 0.78f, 0.75f), Silver, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddPart(go.transform, "RedThreads", new Vector3(0f, 0.18f, 0f), new Vector3(0.17f, 0.055f, 0.17f), CrimsonSilk, PrimitiveType.Sphere);
            AddMeshPart(go.transform, "JasmineMix", new Vector3(0f, 0.19f, 0f), new Vector3(1.25f, 1.10f, 1.25f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Attaches sculpted 3D Golden Ceremonial Scissors (Right Hand) and Golden Comb (Left Hand) to Mother/Elder
        /// during Gaat Sah so their hair-cutting hands look authentic (never waving empty claws!).
        /// </summary>
        public List<GameObject> AttachGaatSahTools(Transform actorRoot)
        {
            var created = new List<GameObject>(2);
            Transform rHand = FindDeep(actorRoot, "Bip01 R Hand");
            Transform lHand = FindDeep(actorRoot, "Bip01 L Hand");

            if (rHand)
            {
                var scRoot = new GameObject("GaatSahGoldenScissors");
                scRoot.transform.SetParent(rHand, false);
                scRoot.transform.localPosition = new Vector3(-0.075f, 0.015f, 0.0f);
                scRoot.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                var b1 = AddPart(scRoot.transform, "Blade1", new Vector3(-0.075f, 0f,  0.012f), new Vector3(0.16f, 0.008f, 0.014f), BrightGold, PrimitiveType.Cube);
                b1.localRotation = Quaternion.Euler(0f,  14f, 0f);
                var b2 = AddPart(scRoot.transform, "Blade2", new Vector3(-0.075f, 0f, -0.012f), new Vector3(0.16f, 0.008f, 0.014f), BrightGold, PrimitiveType.Cube);
                b2.localRotation = Quaternion.Euler(0f, -14f, 0f);
                AddPart(scRoot.transform, "Ring1", new Vector3(0.025f, 0f,  0.022f), new Vector3(0.036f, 0.008f, 0.036f), Gold, PrimitiveType.Cylinder);
                AddPart(scRoot.transform, "Ring2", new Vector3(0.025f, 0f, -0.022f), new Vector3(0.036f, 0.008f, 0.036f), Gold, PrimitiveType.Cylinder);
                AllCreated.Add(scRoot);
                created.Add(scRoot);
            }
            if (lHand)
            {
                var combRoot = new GameObject("GaatSahGoldenComb");
                combRoot.transform.SetParent(lHand, false);
                combRoot.transform.localPosition = new Vector3(-0.065f, 0.012f, 0.0f);
                AddPart(combRoot.transform, "CombSpine", new Vector3(-0.04f, 0f, 0.014f), new Vector3(0.135f, 0.009f, 0.016f), BrightGold, PrimitiveType.Cube);
                for (int t = 0; t < 7; t++)
                    AddPart(combRoot.transform, $"Tooth_{t}", new Vector3(-0.095f + t * 0.018f, 0f, -0.008f), new Vector3(0.005f, 0.006f, 0.032f), Gold, PrimitiveType.Cube);
                AllCreated.Add(combRoot);
                created.Add(combRoot);
            }
            return created;
        }

        /// <summary>
        /// Authentic Cambodian Chong Dai Wrist-Tying ceremonial setup: two ornate gold-and-crimson bolster pillows
        /// (Khnery Chong Dai) directly beneath Bride &amp; Groom's extended wrists + visible crimson blessing threads!
        /// </summary>
        public GameObject CreateChongDaiWristPillowsAndThreads(Vector3 bridePillowWorld, Vector3 groomPillowWorld, Quaternion rot)
        {
            var root = new GameObject("Chong Dai Wrist-Tying Pillows & Crimson Threads");
            root.transform.position = 0.5f * (bridePillowWorld + groomPillowWorld);
            root.transform.rotation = rot;

            void BuildBolsterPillow(string label, Vector3 worldPos)
            {
                var p = new GameObject(label);
                p.transform.SetParent(root.transform, true);
                p.transform.position = worldPos;
                p.transform.rotation = rot;
                // Carved Khmer teak & gilded tray plinth + sculpted pleated crimson silk bolster (Khnery Chong Dai)
                AddPart(p.transform, "TeakPlinth",    new Vector3(0f, 0.075f, 0f), new Vector3(0.50f, 0.15f, 0.30f), DarkTeak, PrimitiveType.Cube);
                AddPart(p.transform, "GoldPlinthRim", new Vector3(0f, 0.154f, 0f), new Vector3(0.52f, 0.022f, 0.32f), BrightGold, PrimitiveType.Cube);
                AddMeshPart(p.transform, "SculptedBolster", new Vector3(0f, 0.285f, 0f), new Vector3(1.02f, 1.05f, 1.05f), CrimsonSilk, KhmerMeshLibrary.SculptedBolsterCushion());
                // Gold brocade end-caps & draped Khmer lace silk cover across top of bolster
                AddMeshPart(p.transform, "GoldTasselL", new Vector3(-0.265f, 0.285f, 0f), new Vector3(0.85f, 0.85f, 0.85f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland()).localRotation = Quaternion.Euler(0f, 0f, 90f);
                AddMeshPart(p.transform, "GoldTasselR", new Vector3( 0.265f, 0.285f, 0f), new Vector3(0.85f, 0.85f, 0.85f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland()).localRotation = Quaternion.Euler(0f, 0f, 90f);
                var cover = AddMeshPart(p.transform, "GoldBrocadeDrape", new Vector3(0f, 0.402f, 0f), new Vector3(0.28f, 0.30f, 0.28f), BrocadeGold, KhmerMeshLibrary.SculptedCatenarySilkDrape());
                cover.localRotation = Quaternion.Euler(90f, 0f, 0f);
                // Delicate braided sacred crimson cotton threads (អំបោះក្រហម — fine 5mm cords, NEVER thick wooden planks!)
                for (int tc = 0; tc < 3; tc++)
                {
                    float zOff = (tc - 1) * 0.022f;
                    var cord = AddPart(p.transform, $"SacredRedThread_{tc}", new Vector3(0f, 0.415f, zOff), new Vector3(0.0055f, 0.185f, 0.0055f), CrimsonSilk, PrimitiveType.Cylinder);
                    cord.localRotation = Quaternion.Euler(0f, (tc - 1) * 14f, 90f);
                }
            }

            BuildBolsterPillow("BrideWristPillow", bridePillowWorld);
            BuildBolsterPillow("GroomWristPillow", groomPillowWorld);
            AllCreated.Add(root);
            return root;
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
        /// Real-time dynamically draped golden silk Sbai sash for Tong Sbai:
        /// Smoothly connects Bride's actual left shoulder (Bip01 Spine2) in a natural gravity catenary curve
        /// straight through Groom's actual left hand (Bip01 L Hand) with a graceful trailing tassel below his grip!
        /// </summary>
        public GameObject CreateBrideSbaiSash(Transform brideRoot, Transform groomRoot)
        {
            var root = new GameObject("Ceremonial Bride Golden Sbai Sash");
            var mf = root.AddComponent<MeshFilter>();
            var mr = root.AddComponent<MeshRenderer>();
            Texture2D sbaiTex = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace");
            var sbaiMat = MakeMat(new Color(0.98f, 0.84f, 0.34f), 0.56f, 0.32f);
            if (sbaiTex) sbaiMat.mainTexture = sbaiTex;
            Texture2D sbaiBump = Resources.Load<Texture2D>("Characters/Bride_RoyalSbaiLace_Normal");
            if (sbaiBump)
            {
                sbaiMat.SetTexture("_BumpMap", sbaiBump);
                sbaiMat.SetFloat("_BumpScale", 0.85f);
                sbaiMat.EnableKeyword("_NORMALMAP");
            }
            mr.sharedMaterial = sbaiMat;
            mr.shadowCastingMode = ShadowCastingMode.On;

            // Image 6 Detail: Crimson-red silk border lining along the underside/edge of the held Sbai tail!
            var liningGo = new GameObject("SbaiCrimsonEdgeLining");
            liningGo.transform.SetParent(root.transform, false);
            var lMf = liningGo.AddComponent<MeshFilter>();
            var lMr = liningGo.AddComponent<MeshRenderer>();
            lMr.sharedMaterial = CrimsonSilk;
            lMr.shadowCastingMode = ShadowCastingMode.Off;

            var tether = root.AddComponent<DynamicSbaiHoldRibbon>();
            tether.Init(
                mf,
                brideRoot,
                FindDeep(brideRoot, "Bip01 Spine2"),
                groomRoot,
                FindDeep(groomRoot, "Bip01 L Hand"),
                FindDeep(groomRoot, "Bip01 L Finger2"),
                lMf);

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Traditional Royal Golden Ceremonial Khmer Sword (Dav / Preah Khan) in its sculpted filigree scabbard.
        /// Locks the ornate hilt directly inside Groom's actual RIGHT PALM CENTER (between wrist &amp; middle knuckle)
        /// at a natural regal upright-forward carry angle along his right hip (never floating or twisting awkwardly!).
        /// </summary>
        public GameObject CreateRoyalKhmerDav(Transform groomRoot)
        {
            var root = new GameObject("Royal Golden Khmer Dav Sword");
            AddMeshPart(root.transform, "DavScabbard", Vector3.zero, Vector3.one, Gold, KhmerMeshLibrary.SculptedKhmerDavScabbard());
            AddMeshPart(root.transform, "DavHilt",     Vector3.zero, Vector3.one, BrightGold, KhmerMeshLibrary.SculptedKhmerDavHilt());

            var mount = root.AddComponent<GroomHandSwordMount>();
            mount.Init(groomRoot, FindDeep(groomRoot, "Bip01 R Hand"), FindDeep(groomRoot, "Bip01 R Finger2"));

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Spawns joyful parabolic arcs of golden-white Pka Sla blossoms launched directly from every seated
        /// guest's throwing hand toward Bride &amp; Groom during the Bach Pka moment!
        /// </summary>
        public GameObject CreateBachPkaThrownPetals(Transform[] throwerRoots, Vector3 coupleTarget)
        {
            var go = new GameObject("Cinematic Bach Pka Thrown Petals");
            go.transform.position = coupleTarget;
            var burst = go.AddComponent<BachPkaThrowPetalBurst>();
            burst.Init(throwerRoots, coupleTarget);
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Attaches a realistic handheld villager search flashlight directly to Bip01 R Hand,
        /// complete with dark body, silver reflector bezel, glowing lens, subtle visible light cone,
        /// and a real sweeping SpotLight beam for dark forest searches!
        /// </summary>
        public GameObject AttachVillagerFlashlight(Transform actorRoot, bool addSpotLight = true)
        {
            Transform rHand = FindDeep(actorRoot, "Bip01 R Hand") ?? actorRoot;
            var root = new GameObject("Villager Search Flashlight");
            root.transform.SetParent(actorRoot, false);

            var bodyMat = MakeTexturedMat(new Color(0.08f, 0.09f, 0.11f), 0.42f, 0.72f, texMetalColor, texMetalNorm, 0.75f, Vector2.one * 4f);
            var lensMat = MakeMat(new Color(0.95f, 0.98f, 1.0f), 0.95f, 0.10f);
            lensMat.EnableKeyword("_EMISSION");
            lensMat.SetColor("_EmissionColor", new Color(1.5f, 1.65f, 1.85f));

            var handle = AddPart(root.transform, "Handle", new Vector3(0f, 0f, 0.04f), new Vector3(0.032f, 0.105f, 0.032f), bodyMat, PrimitiveType.Cylinder);
            handle.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var head = AddPart(root.transform, "Head", new Vector3(0f, 0f, 0.155f), new Vector3(0.052f, 0.032f, 0.052f), Silver, PrimitiveType.Cylinder);
            head.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lens = AddPart(root.transform, "Lens", new Vector3(0f, 0f, 0.188f), new Vector3(0.044f, 0.008f, 0.044f), lensMat, PrimitiveType.Cylinder);
            lens.localRotation = Quaternion.Euler(90f, 0f, 0f);

            if (addSpotLight)
            {
                var lGo = new GameObject("FlashlightSpot");
                lGo.transform.SetParent(root.transform, false);
                lGo.transform.localPosition = new Vector3(0f, 0f, 0.20f);
                var lt = lGo.AddComponent<Light>();
                lt.type = LightType.Spot;
                lt.color = new Color(0.92f, 0.96f, 1.0f);
                lt.intensity = 1.65f;
                lt.range = 16.5f;
                lt.spotAngle = 38f;
                lt.shadows = LightShadows.None;
                if (texFlashCookie) lt.cookie = texFlashCookie;
            }

            // Soft feathered translucent volumetric flashlight mist cone (smooth falloff, never harsh triangle!)
            var coneGo = new GameObject("VolumetricBeamCone");
            coneGo.transform.SetParent(root.transform, false);
            coneGo.transform.localPosition = new Vector3(0f, 0f, 0.19f);
            var coneMf = coneGo.AddComponent<MeshFilter>();
            coneMf.sharedMesh = BuildVolumetricFlashlightConeMesh(length: 7.4f, rStart: 0.024f, rEnd: 1.48f);
            AllCreated.Add(coneGo);
            var coneMr = coneGo.AddComponent<MeshRenderer>();
            Shader beamSh = Shader.Find("Legacy Shaders/Particles/Additive")
                         ?? Shader.Find("Particles/Standard Unlit")
                         ?? Shader.Find("Sprites/Default");
            var beamMat = new Material(beamSh);
            if (beamMat.HasProperty("_TintColor"))
                beamMat.SetColor("_TintColor", new Color(0.76f, 0.88f, 1.0f, 0.075f));
            if (beamMat.HasProperty("_Color"))
                beamMat.SetColor("_Color", new Color(0.76f, 0.88f, 1.0f, 0.075f));
            AllMaterials.Add(beamMat);
            coneMr.sharedMaterial = beamMat;
            coneMr.shadowCastingMode = ShadowCastingMode.Off;
            coneMr.receiveShadows = false;

            var tracker = root.AddComponent<DynamicFlashlightBeam>();
            tracker.Init(actorRoot, rHand);
            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Forest Search Climax Trace: Bopha's fallen golden jasmine hair garland, scattered white jasmine buds,
        /// and torn golden silk ribbon resting on the wet forest floor where the villager's flashlight finds it.
        /// </summary>
        public GameObject CreateDroppedBridalJasmineOrnament(Vector3 worldPos)
        {
            var root = new GameObject("Dropped Bridal Jasmine Hair Ornament");
            root.transform.position = worldPos;
            root.transform.rotation = Quaternion.Euler(6f, 34f, -8f);

            // Fallen golden Kbach hair pin + jasmine ring resting in the damp forest litter
            var garland = AddMeshPart(root.transform, "FallenJasmineGarland", new Vector3(0f, 0.024f, 0f), new Vector3(1.22f, 1.15f, 1.22f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
            garland.localRotation = Quaternion.Euler(8f, 0f, 12f);

            var crescent = AddMeshPart(root.transform, "FallenGoldHairPin", new Vector3(0.035f, 0.032f, -0.015f), new Vector3(1.15f, 1.15f, 1.15f), BrightGold, KhmerMeshLibrary.SculptedKhmerHairCrescent());
            crescent.localRotation = Quaternion.Euler(78f, 24f, 15f);

            // Sculpted wavy torn golden Khmer silk Sbai ribbon & crimson trim draped organically across damp forest moss!
            var ribbonGold = AddMeshPart(root.transform, "TornSilkSbaiGold", new Vector3(0.02f, 0.008f, 0.02f), Vector3.one * 1.18f, BrocadeGold, KhmerMeshLibrary.SculptedDrapedRibbonOnGround());
            ribbonGold.localRotation = Quaternion.Euler(0f, -14f, 0f);
            var ribbonTrim = AddMeshPart(root.transform, "TornSilkSbaiCrimson", new Vector3(-0.04f, 0.006f, 0.05f), new Vector3(0.92f, 1.0f, 0.85f), CrimsonSilk, KhmerMeshLibrary.SculptedDrapedRibbonOnGround());
            ribbonTrim.localRotation = Quaternion.Euler(0f, 18f, 0f);

            // Scattered sculpted jasmine & marigold petals leading deeper toward the dark trees
            Vector3[] buds =
            {
                new( 0.11f, 0.014f, -0.07f),
                new(-0.09f, 0.013f, -0.10f),
                new( 0.19f, 0.014f,  0.07f),
                new(-0.24f, 0.013f,  0.18f),
                new(-0.36f, 0.014f,  0.27f),
                new(-0.48f, 0.015f,  0.38f),
                new( 0.05f, 0.013f,  0.14f),
                new(-0.16f, 0.013f,  0.04f),
            };
            for (int i = 0; i < buds.Length; i++)
            {
                var p = AddMeshPart(root.transform, $"ScatteredPetal_{i}", buds[i], new Vector3(0.052f, 0.042f, 0.052f), i % 3 == 2 ? Marigold : Jasmine, KhmerMeshLibrary.SculptedFlowerPetal());
                p.localRotation = Quaternion.Euler(82f + (i % 3) * 6f, i * 47f, 0f);
            }

            // Subtle bounce fill light when flashlight hits the gold filigree so close-ups read with crisp clarity!
            var glintGo = new GameObject("OrnamentFlashlightGlint");
            glintGo.transform.SetParent(root.transform, false);
            glintGo.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            var glint = glintGo.AddComponent<Light>();
            glint.type = LightType.Point;
            glint.color = new Color(1.0f, 0.90f, 0.62f);
            glint.intensity = 0.28f;
            glint.range = 1.35f;
            glint.shadows = LightShadows.None;

            AllCreated.Add(root);
            return root;
        }

        static Mesh BuildVolumetricFlashlightConeMesh(float length, float rStart, float rEnd)
        {
            const int segs = 18;
            const int rings = 5;
            var verts = new Vector3[(rings + 1) * segs];
            var cols  = new Color[(rings + 1) * segs];
            var uvs   = new Vector2[(rings + 1) * segs];
            var tris  = new List<int>(rings * segs * 6);

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float z = t * length;
                float rad = Mathf.Lerp(rStart, rEnd, Mathf.Pow(t, 0.94f));
                // Smooth soft fade near nozzle and smooth exponential falloff into dark jungle mist
                float alpha = Mathf.SmoothStep(0f, 0.14f, t) * Mathf.Pow(1f - t, 1.85f);
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    int idx = r * segs + s;
                    verts[idx] = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, z);
                    cols[idx]  = new Color(0.82f, 0.90f, 1.0f, alpha * 0.42f);
                    uvs[idx]   = new Vector2(s / (float)segs, t);
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    int i00 = r * segs + s, i01 = r * segs + sn;
                    int i10 = (r + 1) * segs + s, i11 = (r + 1) * segs + sn;
                    // Double-sided cone so beam reads naturally from both outside and inside angles
                    tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    tris.Add(i00); tris.Add(i11); tris.Add(i01);
                    tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    tris.Add(i00); tris.Add(i01); tris.Add(i11);
                }
            }
            var mesh = new Mesh { name = "VolumetricFlashlightCone" };
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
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
    /// Keeps Groom's royal golden Dav sword hilt seated directly inside his right palm while orienting the
    /// scabbard smoothly along his natural right-hip carry angle (immune to FBX hand-bone axis twist!).
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class GroomHandSwordMount : MonoBehaviour
    {
        Transform groomRoot, rightHand, rightMidKnuckle;

        public void Init(Transform groom, Transform rHand, Transform rFinger2)
        {
            groomRoot = groom;
            rightHand = rHand;
            rightMidKnuckle = rFinger2;
        }

        void LateUpdate()
        {
            if (!groomRoot) return;
            // Regal upright-forward ceremonial Khmer Dav carry: hilt rises cleanly above Groom's closed right fist,
            // golden scabbard hangs smoothly downward & slightly backward along his right hip/thigh!
            Quaternion swordRot = groomRoot.rotation * Quaternion.Euler(26f, -10f, -8f);
            Vector3 palmCenter;
            if (rightHand && rightMidKnuckle)
                palmCenter = Vector3.Lerp(rightHand.position, rightMidKnuckle.position, 0.58f);
            else if (rightHand)
                palmCenter = rightHand.position - rightHand.right * 0.058f;
            else
                palmCenter = groomRoot.position + groomRoot.TransformVector(new Vector3(0.24f, 1.02f, 0.26f));

            // Offset along -up by 0.082m so the exact center of the sculpted Dav hilt grip sits INSIDE his curled fingers!
            transform.SetPositionAndRotation(palmCenter - (swordRot * Vector3.up) * 0.082f, swordRot);
        }
    }

    /// <summary>
    /// Dynamically updates a smooth double-sided golden silk Sbai ribbon every frame from Bride's actual
    /// left shoulder -> gentle gravity sag -> straight through Groom's closed left PALM -> trailing 16cm tassel.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class DynamicSbaiHoldRibbon : MonoBehaviour
    {
        const int SpanSegs = 16;
        const int TailSegs = 5;
        const int TotalSegs = SpanSegs + TailSegs;

        MeshFilter meshFilter;
        MeshFilter liningMeshFilter;
        Mesh dynMesh;
        Mesh liningMesh;
        Transform brideRoot, brideChest, groomRoot, groomLeftHand, groomLeftMidKnuckle;
        Vector3[] verts;
        Vector3[] liningVerts;
        Vector2[] uvs;
        int[] tris;

        public void Init(MeshFilter mf, Transform bride, Transform bChest, Transform groom, Transform gLHand, Transform gLFinger2, MeshFilter liningMf = null)
        {
            meshFilter = mf;
            liningMeshFilter = liningMf;
            brideRoot = bride;
            brideChest = bChest;
            groomRoot = groom;
            groomLeftHand = gLHand;
            groomLeftMidKnuckle = gLFinger2;

            int rowVerts = (TotalSegs + 1) * 2;
            verts = new Vector3[rowVerts * 2];
            uvs   = new Vector2[rowVerts * 2];
            tris  = new int[TotalSegs * 12];

            int backBase = rowVerts;
            for (int i = 0; i <= TotalSegs; i++)
            {
                float v = i / (float)TotalSegs;
                uvs[i * 2] = new Vector2(0f, v * 2.2f);
                uvs[i * 2 + 1] = new Vector2(1f, v * 2.2f);
                uvs[backBase + i * 2] = new Vector2(0f, v * 2.2f);
                uvs[backBase + i * 2 + 1] = new Vector2(1f, v * 2.2f);
            }
            int ti = 0;
            for (int i = 0; i < TotalSegs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                int ba = backBase + a, bb = backBase + b, bc = backBase + c, bd = backBase + d;
                tris[ti++] = ba; tris[ti++] = bc; tris[ti++] = bb;
                tris[ti++] = bb; tris[ti++] = bc; tris[ti++] = bd;
            }

            dynMesh = new Mesh { name = "DynamicTongSbaiRibbon" };
            dynMesh.MarkDynamic();
            dynMesh.vertices = verts;
            dynMesh.uv = uvs;
            dynMesh.triangles = tris;
            meshFilter.sharedMesh = dynMesh;

            if (liningMeshFilter)
            {
                liningVerts = new Vector3[verts.Length];
                liningMesh = new Mesh { name = "DynamicTongSbaiCrimsonLining" };
                liningMesh.MarkDynamic();
                liningMesh.vertices = liningVerts;
                liningMesh.uv = uvs;
                liningMesh.triangles = tris;
                liningMeshFilter.sharedMesh = liningMesh;
            }
        }

        void OnDestroy()
        {
            if (dynMesh) Destroy(dynMesh);
            if (liningMesh) Destroy(liningMesh);
        }

        void LateUpdate()
        {
            if (!dynMesh || !brideRoot || !groomRoot) return;

            // Anchor seamlessly on Bride's back-left shoulder crest -> smooth catenary -> Groom's left palm -> soft dangling end!
            Vector3 pStart = brideChest
                ? brideChest.position + brideRoot.TransformVector(new Vector3(-0.115f, 0.135f, -0.095f))
                : brideRoot.position + brideRoot.TransformVector(new Vector3(-0.12f, 1.36f, -0.10f));

            Vector3 pGrip;
            if (groomLeftHand && groomLeftMidKnuckle)
                pGrip = Vector3.Lerp(groomLeftHand.position, groomLeftMidKnuckle.position, 0.58f);
            else if (groomLeftHand)
                pGrip = groomLeftHand.position - groomLeftHand.right * 0.058f;
            else
                pGrip = groomRoot.position + groomRoot.TransformVector(new Vector3(-0.16f, 1.04f, 0.34f));

            // Quadratic Bezier midpoint with natural silk gravity droop
            Vector3 pMid = Vector3.Lerp(pStart, pGrip, 0.52f) + Vector3.down * 0.11f;
            Vector3 pTailEnd = pGrip + Vector3.down * 0.17f - groomRoot.forward * 0.04f;
            Vector3 pTailMid = Vector3.Lerp(pGrip, pTailEnd, 0.5f) - groomRoot.forward * 0.02f;

            int backBase = (TotalSegs + 1) * 2;
            Vector3 worldRightRef = brideRoot.right;

            for (int i = 0; i <= TotalSegs; i++)
            {
                Vector3 center, tangent;
                float halfW;
                if (i <= SpanSegs)
                {
                    float t = i / (float)SpanSegs;
                    float omt = 1f - t;
                    center = omt * omt * pStart + 2f * omt * t * pMid + t * t * pGrip;
                    tangent = (2f * omt * (pMid - pStart) + 2f * t * (pGrip - pMid)).normalized;
                    // Smooth silk width: ~5.2cm at shoulder, tapering neatly to ~2.4cm pinched inside Groom's closed fingers!
                    halfW = Mathf.Lerp(0.052f, 0.022f, Mathf.SmoothStep(0.35f, 1f, t));
                }
                else
                {
                    float t = (i - SpanSegs) / (float)TailSegs;
                    float omt = 1f - t;
                    center = omt * omt * pGrip + 2f * omt * t * pTailMid + t * t * pTailEnd;
                    tangent = (2f * omt * (pTailMid - pGrip) + 2f * t * (pTailEnd - pTailMid)).normalized;
                    // Soft flared golden end below Groom's fingers!
                    halfW = Mathf.Lerp(0.022f, 0.044f, t);
                }

                if (tangent.sqrMagnitude < 1e-5f) tangent = -brideRoot.forward;
                Vector3 side = Vector3.Cross(tangent, Vector3.up);
                if (side.sqrMagnitude < 1e-4f) side = worldRightRef;
                else side.Normalize();
                Vector3 upN = Vector3.Cross(side, tangent).normalized;

                Vector3 vL = center - side * halfW;
                Vector3 vR = center + side * halfW;
                Vector3 thickOff = upN * 0.0025f;

                verts[i * 2]            = vL + thickOff;
                verts[i * 2 + 1]        = vR + thickOff;
                verts[backBase + i * 2]     = vL - thickOff;
                verts[backBase + i * 2 + 1] = vR - thickOff;

                if (liningVerts != null)
                {
                    Vector3 vLL = center - side * (halfW * 1.12f) - upN * 0.0045f;
                    Vector3 vRL = center + side * (halfW * 1.12f) - upN * 0.0045f;
                    liningVerts[i * 2]            = vLL + upN * 0.0012f;
                    liningVerts[i * 2 + 1]        = vRL + upN * 0.0012f;
                    liningVerts[backBase + i * 2]     = vLL - upN * 0.0012f;
                    liningVerts[backBase + i * 2 + 1] = vRL - upN * 0.0012f;
                }
            }

            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            dynMesh.vertices = verts;
            dynMesh.RecalculateNormals();
            dynMesh.RecalculateBounds();
            if (liningMesh != null)
            {
                liningMesh.vertices = liningVerts;
                liningMesh.RecalculateNormals();
                liningMesh.RecalculateBounds();
            }
        }
    }

    /// <summary>
    /// Launches real parabolic arcs of golden-white Pka Sla blossoms directly from each seated guest's throwing hand
    /// toward Bride &amp; Groom during the Bach Pka celebration!
    /// </summary>
    public sealed class BachPkaThrowPetalBurst : MonoBehaviour
    {
        struct ThrownPetal
        {
            public Transform Tr;
            public Vector3 Start;
            public Vector3 Control;
            public Vector3 End;
            public float Phase;
            public float Speed;
            public Vector3 Spin;
        }

        readonly List<ThrownPetal> petals = new();
        readonly List<Material> mats = new();

        public void Init(Transform[] throwerRoots, Vector3 coupleTarget)
        {
            if (throwerRoots == null || throwerRoots.Length == 0) return;

            Color[] colors =
            {
                new(0.99f, 0.96f, 0.84f), // Creamy Pka Sla palm blossom
                new(0.98f, 0.88f, 0.42f), // Warm golden blossom
                new(0.99f, 0.98f, 0.94f), // White jasmine petal
                new(0.97f, 0.80f, 0.56f), // Soft marigold petal
            };
            foreach (var c in colors)
            {
                var m = new Material(Shader.Find("Standard")) { color = c };
                m.SetFloat("_Glossiness", 0.35f);
                mats.Add(m);
            }

            for (int tIdx = 0; tIdx < throwerRoots.Length; tIdx++)
            {
                var root = throwerRoots[tIdx];
                if (!root) continue;
                Transform hand = FindHand(root, "Bip01 R Hand");
                Vector3 origin = hand ? hand.position : (root.position + Vector3.up * 0.72f + root.forward * 0.30f);

                // 10 crisp blossoms per seated thrower arcing smoothly toward Bride & Groom!
                for (int k = 0; k < 10; k++)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    go.name = $"BachPkaPetal_{tIdx}_{k}";
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(Random.Range(0.036f, 0.062f), Random.Range(0.026f, 0.048f), 1f);
                    var col = go.GetComponent<Collider>();
                    if (col) Destroy(col);
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr) mr.sharedMaterial = mats[(tIdx + k) % mats.Count];

                    Vector3 start = origin + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.06f, 0.10f), Random.Range(-0.14f, 0.14f));
                    Vector3 end = coupleTarget + new Vector3(Random.Range(-0.75f, 0.75f), Random.Range(0.18f, 0.92f), Random.Range(-0.55f, 0.55f));
                    Vector3 ctrl = Vector3.Lerp(start, end, 0.48f) + Vector3.up * Random.Range(0.85f, 1.45f);

                    petals.Add(new ThrownPetal
                    {
                        Tr = go.transform,
                        Start = start,
                        Control = ctrl,
                        End = end,
                        Phase = Random.Range(0f, 1f),
                        Speed = Random.Range(0.55f, 0.92f),
                        Spin = new Vector3(Random.Range(-220f, 220f), Random.Range(-240f, 240f), Random.Range(-180f, 180f))
                    });
                }
            }
        }

        static Transform FindHand(Transform p, string n)
        {
            if (p.name == n) return p;
            for (int i = 0; i < p.childCount; i++)
            {
                var f = FindHand(p.GetChild(i), n);
                if (f) return f;
            }
            return null;
        }

        void OnDestroy()
        {
            foreach (var m in mats) if (m) Destroy(m);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < petals.Count; i++)
            {
                var p = petals[i];
                if (!p.Tr) continue;
                p.Phase = (p.Phase + dt * p.Speed) % 1f;
                float u = p.Phase;
                float omt = 1f - u;
                Vector3 pos = omt * omt * p.Start + 2f * omt * u * p.Control + u * u * p.End;
                // Gentle flutter on descent
                pos.x += Mathf.Sin(Time.time * 4.5f + i) * 0.045f * u;
                pos.z += Mathf.Cos(Time.time * 4.0f + i * 1.3f) * 0.045f * u;
                p.Tr.position = pos;
                p.Tr.Rotate(p.Spin * dt, Space.Self);
                petals[i] = p;
            }
        }
    }

    /// <summary>
    /// Anchors a villager's 3D flashlight cleanly inside Bip01 R Hand (post-IK ExecutionOrder 55!)
    /// and aims the volumetric beam either across dark forest mist OR directly onto a discovered ground clue.
    /// </summary>
    [DefaultExecutionOrder(55)]
    public sealed class DynamicFlashlightBeam : MonoBehaviour
    {
        Transform actorRoot;
        Transform rightHand;
        float phase;
        public Vector3? FocusWorldTarget;

        public void Init(Transform actor, Transform rHand)
        {
            actorRoot = actor;
            rightHand = rHand;
            phase = actor ? (actor.GetInstanceID() * 0.37f) : 0f;
        }

        void LateUpdate()
        {
            if (!actorRoot) return;
            Vector3 handPos = rightHand
                ? rightHand.position - rightHand.right * 0.048f
                : actorRoot.position + actorRoot.forward * 0.38f + actorRoot.right * 0.18f + Vector3.up * 1.18f;

            Quaternion aim;
            if (FocusWorldTarget.HasValue)
            {
                Vector3 toTgt = FocusWorldTarget.Value - handPos;
                float tremorX = Mathf.Sin(Time.time * 8.5f + phase) * 0.7f;
                float tremorY = Mathf.Cos(Time.time * 7.1f + phase) * 0.7f;
                aim = toTgt.sqrMagnitude > 1e-4f
                    ? Quaternion.LookRotation(toTgt.normalized) * Quaternion.Euler(tremorX, tremorY, 0f)
                    : actorRoot.rotation;
            }
            else
            {
                float sweepYaw = Mathf.Sin(Time.time * 1.85f + phase) * 28f + Mathf.Sin(Time.time * 4.3f + phase) * 3.5f;
                float sweepPitch = 6f + Mathf.Cos(Time.time * 1.40f + phase) * 6.5f;
                aim = actorRoot.rotation * Quaternion.Euler(sweepPitch, sweepYaw, 0f);
            }
            transform.SetPositionAndRotation(handPos, aim);
        }
    }
}
