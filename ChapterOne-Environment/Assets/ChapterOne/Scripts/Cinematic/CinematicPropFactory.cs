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
        public readonly Material FruitOrange, FruitRed, Porcelain;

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
                AddPart(go.transform, "GiftSilkWrap", new Vector3(0f, 0.085f, 0f), new Vector3(0.24f, 0.13f, 0.21f), CrimsonSilk, PrimitiveType.Cube);
                AddMeshPart(go.transform, "GiftGoldBow", new Vector3(0f, 0.155f, 0f), new Vector3(0.85f, 1.05f, 0.85f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland());
            }
            else
            {
                AddPart(go.transform, "FruitMain",  new Vector3(0f, 0.085f, 0f), new Vector3(0.20f, 0.12f, 0.20f), FruitRed, PrimitiveType.Sphere);
                AddPart(go.transform, "FruitSideL", new Vector3(-0.095f, 0.065f, 0.055f), new Vector3(0.115f, 0.088f, 0.115f), Marigold, PrimitiveType.Sphere);
                AddPart(go.transform, "FruitSideR", new Vector3( 0.095f, 0.065f, 0.045f), new Vector3(0.115f, 0.088f, 0.115f), BananaLeaf, PrimitiveType.Sphere);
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

            var flameMat = MakeMat(new Color(1f, 0.85f, 0.35f), 0.5f, 0f);
            flameMat.EnableKeyword("_EMISSION");
            flameMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.20f) * 3.8f);
            AddPart(go.transform, "FlameOrb", new Vector3(0f, 0.055f, 0.02f), new Vector3(0.045f, 0.095f, 0.045f), flameMat, PrimitiveType.Sphere);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.36f);
            light.intensity = 1.45f;
            light.range = 5.5f;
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
                // Low ornate carved gold-trimmed ceremonial pillow plinth + plush crimson bolster pillow
                // (top surface at y = 0.42m directly beneath seated Bride & Groom's extended wrists!)
                AddPart(p.transform, "PillowBaseMat", new Vector3(0f, 0.08f, 0f), new Vector3(0.46f, 0.16f, 0.28f), Gold, PrimitiveType.Cube);
                var core = AddPart(p.transform, "PillowBody", new Vector3(0f, 0.28f, 0f), new Vector3(0.26f, 0.24f, 0.26f), CrimsonSilk, PrimitiveType.Cylinder);
                core.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var capL = AddPart(p.transform, "GoldCapL", new Vector3(-0.245f, 0.28f, 0f), new Vector3(0.268f, 0.024f, 0.268f), BrightGold, PrimitiveType.Cylinder);
                capL.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var capR = AddPart(p.transform, "GoldCapR", new Vector3( 0.245f, 0.28f, 0f), new Vector3(0.268f, 0.024f, 0.268f), BrightGold, PrimitiveType.Cylinder);
                capR.localRotation = Quaternion.Euler(0f, 0f, 90f);
                // Ornate draped golden brocade cover strip across top of cushion
                AddPart(p.transform, "GoldRunner", new Vector3(0f, 0.412f, 0f), new Vector3(0.34f, 0.012f, 0.18f), Gold, PrimitiveType.Cube);
                // Visible crimson silk wrist-tying blessing threads draped prominently across cushion top!
                var thr1 = AddPart(p.transform, "CrimsonBlessingThread1", new Vector3(0f, 0.428f, 0.025f), new Vector3(0.40f, 0.014f, 0.014f), CrimsonSilk, PrimitiveType.Cube);
                thr1.localRotation = Quaternion.Euler(0f, 12f, 0f);
                var thr2 = AddPart(p.transform, "CrimsonBlessingThread2", new Vector3(0f, 0.428f, -0.025f), new Vector3(0.38f, 0.014f, 0.014f), CrimsonSilk, PrimitiveType.Cube);
                thr2.localRotation = Quaternion.Euler(0f, -15f, 0f);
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
        /// Traditional trailing golden silk Sbai sash draped from Bride's shoulder/back backward
        /// so Groom can gently grab and hold the end (grabPoint) while walking behind her in Tong Sbai!
        /// </summary>
        public GameObject CreateBrideSbaiSash(Transform brideRoot, out Transform grabPoint)
        {
            var root = new GameObject("Ceremonial Bride Golden Sbai Sash");
            root.transform.SetParent(brideRoot, false);
            root.transform.localPosition = new Vector3(0f, 1.04f, 0f);
            root.transform.localRotation = Quaternion.identity;

            // Graceful curved 3D catenary silk ribbon draping from Bride's left shoulder back to Groom's holding hand
            AddMeshPart(root.transform, "SbaiSilkRibbon", Vector3.zero, Vector3.one, BrightGold, KhmerMeshLibrary.SculptedSbaiRibbon());

            // Embroidered gold tassel & exact grip target at the trailing tip where Groom's hand closes around it
            var endTip = AddPart(root.transform, "SbaiGoldTrimEnd", new Vector3(0.020f, -0.05f, -0.58f), new Vector3(0.088f, 0.016f, 0.058f), Gold, PrimitiveType.Sphere);
            grabPoint = endTip;
            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Traditional Royal Golden Ceremonial Khmer Sword (Dav / Preah Khan) in its sculpted filigree scabbard
        /// (matches Reference Photo 8!). Exposes a HiltGrip handle so Groom's RIGHT hand physically clasps the hilt
        /// while his LEFT hand grabs Bride's trailing golden Sbai during Tong Sbai!
        /// </summary>
        public GameObject CreateRoyalKhmerDav(Transform groomRoot, out Transform hiltGrip)
        {
            var root = new GameObject("Royal Golden Khmer Dav Sword");
            root.transform.SetParent(groomRoot, false);
            // Positioned gracefully along Groom's RIGHT hip/thigh angled diagonally forward-outward (EXACT Photo 8 carry & camera-facing side in Tong Sbai!)
            root.transform.localPosition = new Vector3(0.21f, 0.98f, 0.22f);
            root.transform.localRotation = Quaternion.Euler(-26f, -14f, 16f);

            AddMeshPart(root.transform, "DavScabbard", Vector3.zero, Vector3.one, Gold, KhmerMeshLibrary.SculptedKhmerDavScabbard());
            AddMeshPart(root.transform, "DavHilt",     Vector3.zero, Vector3.one, BrightGold, KhmerMeshLibrary.SculptedKhmerDavHilt());

            var grip = new GameObject("DavHiltGrip");
            grip.transform.SetParent(root.transform, false);
            grip.transform.localPosition = new Vector3(0f, 0.095f, 0f);
            hiltGrip = grip.transform;

            AllCreated.Add(root);
            return root;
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
}
