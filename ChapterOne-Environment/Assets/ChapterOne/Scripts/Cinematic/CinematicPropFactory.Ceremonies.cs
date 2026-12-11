using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// House Interior Ceremonial Architecture Enhancements &amp; Authentic Cambodian Ritual Props
    /// for all 9 Traditional Khmer Morning &amp; Afternoon Ceremonies (matching Reference Photos 1–8).
    /// </summary>
    public sealed partial class CinematicPropFactory
    {
        Texture2D cachedWovenMatTex;

        Texture2D GetKhmerWovenMatTexture()
        {
            if (cachedWovenMatTex) return cachedWovenMatTex;
            const int sz = 256;
            cachedWovenMatTex = new Texture2D(sz, sz, TextureFormat.RGB24, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            Color crimson = new(0.58f, 0.12f, 0.14f);
            Color goldStraw = new(0.86f, 0.72f, 0.42f);
            Color deepWine = new(0.32f, 0.08f, 0.10f);
            var cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = (x % 32) / 32f - 0.5f;
                    float v = (y % 32) / 32f - 0.5f;
                    float d = Mathf.Abs(u) + Mathf.Abs(v);
                    bool border = x < 14 || x > sz - 15 || y < 14 || y > sz - 15;
                    bool motif = Mathf.Abs(d - 0.36f) < 0.075f || d < 0.11f;
                    float weave = ((x + y) % 4 < 2) ? 1.04f : 0.94f;
                    Color c = border ? deepWine : (motif ? goldStraw : crimson);
                    cols[y * sz + x] = new Color(c.r * weave, c.g * weave, c.b * weave, 1f);
                }
            }
            cachedWovenMatTex.SetPixels(cols);
            cachedWovenMatTex.Apply(true, false);
            return cachedWovenMatTex;
        }

        Material MakeWovenMatMaterial()
        {
            var m = MakeMat(Color.white, 0.22f, 0.0f);
            m.mainTexture = GetKhmerWovenMatTexture();
            m.mainTextureScale = new Vector2(3.5f, 3.5f);
            return m;
        }

        /// <summary>
        /// Upgrades the raised wooden stilt-house interior architecture for the wedding ceremonies:
        /// - Traditional patterned crimson-gold Khmer reed mats (កន្ទេលក្រហមខ្មែរ, Images 2 &amp; 4) across the hall,
        /// - Carved wooden lintel &amp; golden silk tie-back curtains framing the Bridal Chamber doorway (បន្ទប់មង្គល),
        /// - Bridal Canopy Bed jasmine garlands &amp; scattered marigold/rose petals ready for Tong Sbai entry!
        /// </summary>
        public GameObject CreateHouseCeremonyInteriorEnhancements()
        {
            var root = new GameObject("Remastered House Ceremony Architecture & Bridal Room Decor");
            Material matReed = MakeWovenMatMaterial();
            Material darkTeak = MakeMat(new Color(0.24f, 0.13f, 0.08f), 0.38f, 0.02f);
            Material goldDrape = MakeMat(new Color(0.94f, 0.80f, 0.42f), 0.46f, 0.18f);

            // 1. Woven Khmer Ceremonial Floor Mats inside Living Hall (y = 23.704f — zero Z-fighting with timber planks!)
            Quaternion houseRot = SiteLayout.HouseRotation;
            var matMain = AddPart(root.transform, "MainHallWovenKhmerMat", new Vector3(-1.35f, 23.705f, 19.65f), new Vector3(5.6f, 0.008f, 4.8f), matReed, PrimitiveType.Cube);
            matMain.rotation = houseRot;

            var matSen = AddPart(root.transform, "SenChangDaiWovenKhmerMat", new Vector3(3.15f, 23.706f, 21.45f), new Vector3(4.8f, 0.008f, 4.6f), matReed, PrimitiveType.Cube);
            matSen.rotation = Quaternion.Euler(0f, 66f, 0f);

            // 2. Bridal Chamber Doorway (បន្ទប់មង្គល at (-6.62, 23.70, 21.25)) Golden Silk Valance & Carved Khmer Header
            var doorArch = new GameObject("BridalChamberDoorwaySilkFrame");
            doorArch.transform.SetParent(root.transform, false);
            doorArch.transform.SetPositionAndRotation(new Vector3(-6.62f, 23.70f, 21.25f), houseRot);

            AddPart(doorArch.transform, "CarvedTeakHeader", new Vector3(0f, 2.38f, 0.04f), new Vector3(1.52f, 0.14f, 0.14f), DarkTeak, PrimitiveType.Cube);
            AddMeshPart(doorArch.transform, "GoldKbachMedallion", new Vector3(0f, 2.40f, 0.11f), new Vector3(0.92f, 0.72f, 0.92f), BrightGold, KhmerMeshLibrary.SculptedKhmerHairCrescent());
            AddMeshPart(doorArch.transform, "GoldSilkValanceTop", new Vector3(0f, 2.34f, 0.07f), new Vector3(1.42f, 0.85f, 1.0f), BrocadeGold, KhmerMeshLibrary.SculptedCatenarySilkDrape());
            // Sculpted pleated tie-back crimson curtains leaving clear 1.1m walk-through into Bridal Room
            AddPart(doorArch.transform, "DoorCurtainTieLeft",  new Vector3(-0.60f, 1.18f, 0.06f), new Vector3(0.16f, 2.12f, 0.06f), CrimsonSilk, PrimitiveType.Cylinder);
            AddPart(doorArch.transform, "DoorCurtainTieRight", new Vector3( 0.60f, 1.18f, 0.06f), new Vector3(0.16f, 2.12f, 0.06f), CrimsonSilk, PrimitiveType.Cylinder);
            AddMeshPart(doorArch.transform, "GoldTieSashL", new Vector3(-0.58f, 1.05f, 0.08f), new Vector3(1.20f, 1.20f, 1.20f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland());
            AddMeshPart(doorArch.transform, "GoldTieSashR", new Vector3( 0.58f, 1.05f, 0.08f), new Vector3(1.20f, 1.20f, 1.20f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland());

            // 3. Flower-Strewn Bridal Bed Blessing Petals inside Bedroom 1 (-9.09, 24.32, 24.45)
            var bedDecor = new GameObject("BridalBedFlowerBlessing");
            bedDecor.transform.SetParent(root.transform, false);
            bedDecor.transform.SetPositionAndRotation(new Vector3(-8.85f, 24.34f, 24.40f), houseRot);
            for (int i = 0; i < 24; i++)
            {
                float a = (i / 24f) * Mathf.PI * 2f;
                float rx = Mathf.Sin(a) * 0.38f;
                float rz = Mathf.Cos(a) * 0.30f;
                var bp = AddMeshPart(bedDecor.transform, $"BedPetal_{i}", new Vector3(rx, 0.02f, rz), new Vector3(0.065f, 0.055f, 0.065f), i % 2 == 0 ? CrimsonSilk : Jasmine, KhmerMeshLibrary.SculptedFlowerPetal());
                bp.localRotation = Quaternion.Euler(86f, i * 28f, 0f);
            }

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Builds an ornate carved teak-and-gold Cambodian ceremonial chair (កៅអីមាស) using sculpted Angkorian crest &amp; cabriole legs.
        /// </summary>
        public GameObject CreateOrnateGoldenThrone(Transform parent, string name, Vector3 localPos, Quaternion localRot)
        {
            var ch = new GameObject(name);
            ch.transform.SetParent(parent, false);
            ch.transform.localPosition = localPos;
            ch.transform.localRotation = localRot;

            // Carved dark-teak inner frame gilded with brushed gold trim + plush Fabric035 ivory-brocade cushion
            AddPart(ch.transform, "SeatFrameTeak",  new Vector3(0f, 0.415f, 0f), new Vector3(0.62f, 0.075f, 0.56f), DarkTeak, PrimitiveType.Cube);
            AddPart(ch.transform, "SeatGoldMolding",new Vector3(0f, 0.452f, 0f), new Vector3(0.64f, 0.020f, 0.58f), Gold, PrimitiveType.Cube);
            AddPart(ch.transform, "SeatCushion",    new Vector3(0f, 0.482f, 0f), new Vector3(0.55f, 0.062f, 0.49f), VelvetIvory, PrimitiveType.Cube);

            // 4 sculpted lathe-turned Khmer cabriole legs
            float[] lx = { -0.26f, 0.26f, -0.26f, 0.26f };
            float[] lz = { -0.23f, -0.23f, 0.23f, 0.23f };
            for (int i = 0; i < 4; i++)
                AddMeshPart(ch.transform, $"CabrioleLeg_{i}", new Vector3(lx[i], 0f, lz[i]), new Vector3(1.05f, 0.96f, 1.05f), Gold, KhmerMeshLibrary.SculptedCabrioleLeg());

            // Sculpted Angkorian Kbach arched backrest + upholstered silk insert
            AddMeshPart(ch.transform, "SculptedBackFrame", new Vector3(0f, 0.44f, -0.255f), Vector3.one, BrightGold, KhmerMeshLibrary.SculptedKhmerThroneBack());
            AddMeshPart(ch.transform, "SculptedBackCushion", new Vector3(0f, 0.48f, -0.228f), new Vector3(0.80f, 0.78f, 0.65f), VelvetIvory, KhmerMeshLibrary.SculptedKhmerThroneBack());
            // Carved armrests with upright balusters
            AddPart(ch.transform, "ArmrestL",  new Vector3(-0.295f, 0.65f, -0.01f), new Vector3(0.055f, 0.042f, 0.48f), Gold, PrimitiveType.Cube);
            AddPart(ch.transform, "ArmrestR",  new Vector3( 0.295f, 0.65f, -0.01f), new Vector3(0.055f, 0.042f, 0.48f), Gold, PrimitiveType.Cube);
            AddMeshPart(ch.transform, "ArmPostL", new Vector3(-0.295f, 0.44f, 0.20f), new Vector3(0.62f, 0.48f, 0.62f), DarkTeak, KhmerMeshLibrary.SculptedCabrioleLeg());
            AddMeshPart(ch.transform, "ArmPostR", new Vector3( 0.295f, 0.44f, 0.20f), new Vector3(0.62f, 0.48f, 0.62f), DarkTeak, KhmerMeshLibrary.SculptedCabrioleLeg());
            return ch;
        }

        /// <summary>
        /// Builds a tall multi-tiered green banana-leaf &amp; pink/crimson floral Bai Sei (បាយសីធំ — Image 7 foreground!).
        /// </summary>
        public GameObject CreateGrandMultiTierBaiSei(Transform parent, string name, Vector3 localPos, float scale = 1f)
        {
            var bs = new GameObject(name);
            bs.transform.SetParent(parent, false);
            bs.transform.localPosition = localPos;
            bs.transform.localScale = Vector3.one * scale;

            AddMeshPart(bs.transform, "GoldPedestalPhan", new Vector3(0f, 0.22f, 0f), new Vector3(1.35f, 1.45f, 1.35f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            // Layered floral garland rings (sculpted rippled torus garlands instead of flat cylinders!)
            AddMeshPart(bs.transform, "CrimsonFloralGarland", new Vector3(0f, 0.34f, 0f), new Vector3(3.10f, 3.40f, 3.10f), CrimsonSilk, KhmerMeshLibrary.SculptedJasmineGarland());
            AddMeshPart(bs.transform, "PinkLotusGarland",     new Vector3(0f, 0.43f, 0f), new Vector3(2.65f, 3.00f, 2.65f), LotusPink, KhmerMeshLibrary.SculptedJasmineGarland());
            AddMeshPart(bs.transform, "JasmineGarlandRing",   new Vector3(0f, 0.50f, 0f), new Vector3(2.25f, 2.60f, 2.25f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
            // Lush folded green banana-leaf cone spire + sculpted golden Angkorian lotus finial
            AddMeshPart(bs.transform, "BananaLeafCone", new Vector3(0f, 0.52f, 0f), new Vector3(1.45f, 1.65f, 1.45f), BananaLeaf, KhmerMeshLibrary.SculptedBaiseySpire());
            AddMeshPart(bs.transform, "GoldTopFinial", new Vector3(0f, 0.90f, 0f), new Vector3(0.45f, 0.52f, 0.45f), BrightGold, KhmerMeshLibrary.SculptedLotusPeanLid());
            return bs;
        }

        /// <summary>
        /// Builds a carved teak-and-gold cabriole-leg low ceremonial table with brocade runner.
        /// </summary>
        public GameObject CreateCarvedGoldenLowTable(Transform parent, string name, Vector3 localPos)
        {
            var tb = new GameObject(name);
            tb.transform.SetParent(parent, false);
            tb.transform.localPosition = localPos;

            AddPart(tb.transform, "TeakTableTop",    new Vector3(0f, 0.48f, 0f),  new Vector3(1.68f, 0.055f, 0.74f), DarkTeak, PrimitiveType.Cube);
            AddPart(tb.transform, "GoldBevelTrim",   new Vector3(0f, 0.482f, 0f), new Vector3(1.71f, 0.025f, 0.77f), Gold, PrimitiveType.Cube);
            AddPart(tb.transform, "BrocadeRunner",   new Vector3(0f, 0.512f, 0f), new Vector3(1.46f, 0.010f, 0.54f), BrocadeGold, PrimitiveType.Cube);
            AddPart(tb.transform, "CarvedApron",     new Vector3(0f, 0.415f, 0f), new Vector3(1.56f, 0.090f, 0.64f), DarkTeak, PrimitiveType.Cube);
            float[] lx = { -0.74f, 0.74f, -0.74f, 0.74f };
            float[] lz = { -0.29f, -0.29f, 0.29f, 0.29f };
            for (int i = 0; i < 4; i++)
                AddMeshPart(tb.transform, $"CabrioleLeg_{i}", new Vector3(lx[i], 0f, lz[i]), new Vector3(1.22f, 1.04f, 1.22f), Gold, KhmerMeshLibrary.SculptedCabrioleLeg());
            return tb;
        }

        /// <summary>
        /// Event 2 (ពិធីរាប់ផ្លែឈើ និងពិធីបំពាក់ចិញ្ចៀន — Image 7 &amp; Image 5):
        /// 4 Ornate Golden Thrones, 4 Grand Multi-Tier Bai Sei in foreground, Carved Golden Table with
        /// Fruit Trays for counting, and Crimson Velvet Wedding Ring Box!
        /// </summary>
        public GameObject CreateFruitCountingAndRingSet(Vector3 centerPos, Quaternion rot)
        {
            var root = new GameObject("Event 2 - Fruit Counting & Ring Exchange Stage Set");
            root.transform.SetPositionAndRotation(centerPos, rot);

            // 4 Ornate Golden Thrones (Groom center-left, Bride center-right, Mother right, Elder Uncle left — exact Image 7!)
            CreateOrnateGoldenThrone(root.transform, "GroomGoldChair",  new Vector3(-0.44f, 0f, -0.35f), Quaternion.Euler(0f,  6f, 0f));
            CreateOrnateGoldenThrone(root.transform, "BrideGoldChair",  new Vector3( 0.44f, 0f, -0.35f), Quaternion.Euler(0f, -6f, 0f));
            CreateOrnateGoldenThrone(root.transform, "ElderLeftChair",  new Vector3(-1.38f, 0f, -0.22f), Quaternion.Euler(0f, 16f, 0f));
            CreateOrnateGoldenThrone(root.transform, "MotherRightChair",new Vector3( 1.38f, 0f, -0.22f), Quaternion.Euler(0f, -16f, 0f));

            // Carved Golden Table in front with fruit trays & velvet ring box
            var table = CreateCarvedGoldenLowTable(root.transform, "RingCeremonyGoldTable", new Vector3(0f, 0f, 0.62f));
            // Velvet ring box center
            AddPart(table.transform, "VelvetRingBoxBase", new Vector3(0f, 0.54f, 0.04f), new Vector3(0.14f, 0.055f, 0.12f), CrimsonSilk, PrimitiveType.Cube);
            var lid = AddPart(table.transform, "VelvetRingBoxLid", new Vector3(0f, 0.60f, -0.02f), new Vector3(0.14f, 0.08f, 0.02f), CrimsonSilk, PrimitiveType.Cube);
            lid.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            AddPart(table.transform, "GoldRingSlot1", new Vector3(-0.026f, 0.575f, 0.04f), new Vector3(0.024f, 0.024f, 0.008f), BrightGold, PrimitiveType.Sphere);
            AddPart(table.transform, "GoldRingSlot2", new Vector3( 0.026f, 0.575f, 0.04f), new Vector3(0.024f, 0.024f, 0.008f), BrightGold, PrimitiveType.Sphere);

            // Fruit counting trays on table & floor display (multi-fruit clusters instead of giant spheres!)
            float[] tx = { -0.60f, -0.32f, 0.32f, 0.60f };
            for (int i = 0; i < tx.Length; i++)
            {
                AddMeshPart(table.transform, $"TablePean_{i}", new Vector3(tx[i], 0.60f, 0f), new Vector3(0.68f, 0.68f, 0.68f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
                AddMeshPart(table.transform, $"TableFruit_{i}", new Vector3(tx[i], 0.625f, 0f), new Vector3(0.95f, 0.92f, 0.95f), i % 2 == 0 ? FruitOrange : FruitRed, KhmerMeshLibrary.SculptedFruitCluster());
            }

            // 8 Counted Procession Trays arranged neatly in 2 rows on the woven mat for elders to inspect & count!
            for (int r = 0; r < 8; r++)
            {
                float fx = -1.05f + (r % 4) * 0.70f;
                float fz = 1.30f + (r / 4) * 0.46f;
                AddMeshPart(root.transform, $"CountedTray_{r}", new Vector3(fx, 0.09f, fz), new Vector3(0.78f, 0.78f, 0.78f), BrightGold, KhmerMeshLibrary.SculptedOfferingTray());
                AddMeshPart(root.transform, $"CountedFruit_{r}", new Vector3(fx, 0.105f, fz), new Vector3(1.12f, 1.05f, 1.12f), r % 3 == 0 ? Marigold : (r % 2 == 0 ? FruitOrange : FruitRed), KhmerMeshLibrary.SculptedFruitCluster());
            }

            // 4 Grand Multi-Tier Bai Sei across foreground (Image 7 iconic framing!)
            float[] bx = { -1.26f, -0.45f, 0.45f, 1.26f };
            for (int b = 0; b < 4; b++)
                CreateGrandMultiTierBaiSei(root.transform, $"ForegroundBaiSei_{b}", new Vector3(bx[b], 0f, 1.98f), b == 1 || b == 2 ? 0.92f : 0.84f);

            AllCreated.Add(root);
            return root;
        }

        public List<GameObject> AttachWeddingRings(Transform brideRoot, Transform groomRoot)
        {
            var rings = new List<GameObject>(2);
            void AttachOne(Transform root, string label)
            {
                if (!root) return;
                Transform finger = FindDeep(root, "Bip01 L Finger31") ?? FindDeep(root, "Bip01 L Finger3");
                if (!finger) return;
                var go = new GameObject(label);
                go.transform.SetParent(finger, false);
                go.transform.localPosition = new Vector3(-0.012f, 0f, 0f);
                var band = AddPart(go.transform, "GoldBand", Vector3.zero, new Vector3(0.006f, 0.020f, 0.020f), BrightGold, PrimitiveType.Cylinder);
                band.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var gem = AddPart(go.transform, "DiamondSolitaire", new Vector3(0f, 0.011f, 0f), new Vector3(0.008f, 0.008f, 0.008f), Porcelain, PrimitiveType.Sphere);
                AllCreated.Add(go);
                rings.Add(go);
            }
            AttachOne(brideRoot, "BrideWeddingRing");
            AttachOne(groomRoot, "GroomWeddingRing");
            return rings;
        }

        /// <summary>
        /// Event 3 (ពិធីសែនដូនតា): Ancestral Offering Table with Brass Censer, Glowing Candles, Offerings &amp; Rising Incense Smoke!
        /// </summary>
        public GameObject CreateAncestralOfferingAltarSet(Vector3 worldPos, Quaternion rot)
        {
            var root = new GameObject("Event 3 - Sien Doan Taa Ancestral Offering Set");
            root.transform.SetPositionAndRotation(worldPos, rot);

            Material darkWood = MakeMat(new Color(0.28f, 0.15f, 0.08f), 0.45f, 0.02f);
            Material emberMat = MakeMat(new Color(1f, 0.38f, 0.08f), 0.4f, 0f);
            emberMat.EnableKeyword("_EMISSION");
            emberMat.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.06f) * 4.2f);

            // Low carved wooden ancestral offering table in front of Riean Preah
            AddPart(root.transform, "AncestralTableTop", new Vector3(0f, 0.42f, 0f), new Vector3(1.36f, 0.05f, 0.64f), darkWood, PrimitiveType.Cube);
            AddPart(root.transform, "GoldSilkRunner",    new Vector3(0f, 0.448f, 0f), new Vector3(1.18f, 0.01f, 0.48f), CrimsonSilk, PrimitiveType.Cube);
            float[] lx = { -0.60f, 0.60f, -0.60f, 0.60f };
            float[] lz = { -0.25f, -0.25f, 0.25f, 0.25f };
            for (int i = 0; i < 4; i++)
                AddPart(root.transform, $"TableLeg_{i}", new Vector3(lx[i], 0.21f, lz[i]), new Vector3(0.06f, 0.21f, 0.06f), darkWood, PrimitiveType.Cylinder);

            // Central Brass Lotus Incense Censer (ជើងធូប) + planted glowing incense sticks + rising smoke!
            AddMeshPart(root.transform, "BrassIncenseCenser", new Vector3(0f, 0.54f, 0.08f), new Vector3(0.68f, 0.72f, 0.68f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            for (int s = -2; s <= 2; s++)
            {
                var st = AddPart(root.transform, $"AltarIncense_{s}", new Vector3(s * 0.018f, 0.68f, 0.08f), new Vector3(0.005f, 0.12f, 0.005f), CrimsonSilk, PrimitiveType.Cylinder);
                st.localRotation = Quaternion.Euler(0f, 0f, s * -4f);
                AddPart(root.transform, $"IncenseEmber_{s}", new Vector3(s * 0.026f, 0.80f, 0.08f), Vector3.one * 0.012f, emberMat, PrimitiveType.Sphere);
            }

            // Twin flickering ancestral candles & fruit/food bowls
            CreatePopilCandleHolder(worldPos + rot * new Vector3(-0.36f, 0.54f, 0.06f)).transform.SetParent(root.transform, true);
            CreatePopilCandleHolder(worldPos + rot * new Vector3( 0.36f, 0.54f, 0.06f)).transform.SetParent(root.transform, true);
            AddPart(root.transform, "FruitOfferingL", new Vector3(-0.48f, 0.52f, -0.08f), new Vector3(0.24f, 0.14f, 0.24f), FruitOrange, PrimitiveType.Sphere);
            AddPart(root.transform, "FruitOfferingR", new Vector3( 0.48f, 0.52f, -0.08f), new Vector3(0.24f, 0.14f, 0.24f), FruitRed, PrimitiveType.Sphere);
            AddPart(root.transform, "TeaCup1", new Vector3(-0.14f, 0.48f, 0.20f), new Vector3(0.055f, 0.04f, 0.055f), Porcelain, PrimitiveType.Cylinder);
            AddPart(root.transform, "TeaCup2", new Vector3( 0.00f, 0.48f, 0.20f), new Vector3(0.055f, 0.04f, 0.055f), Porcelain, PrimitiveType.Cylinder);
            AddPart(root.transform, "TeaCup3", new Vector3( 0.14f, 0.48f, 0.20f), new Vector3(0.055f, 0.04f, 0.055f), Porcelain, PrimitiveType.Cylinder);

            // Rising translucent sacred incense smoke wisps!
            var smokeGo = new GameObject("SacredIncenseSmokeWisps");
            smokeGo.transform.SetParent(root.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0.80f, 0.08f);
            smokeGo.AddComponent<CeremonialSmokeDrift>().Init(count: 22, driftInwardDir: Vector3.up, riseSpeed: 0.26f);

            AllCreated.Add(root);
            return root;
        }

        public List<GameObject> AttachLitIncenseSticks(Transform actorRoot)
        {
            var list = new List<GameObject>(1);
            if (!actorRoot) return list;
            Transform rHand = FindDeep(actorRoot, "Bip01 R Hand");
            if (!rHand) return list;

            Material emberMat = MakeMat(new Color(1f, 0.42f, 0.10f), 0.4f, 0f);
            emberMat.EnableKeyword("_EMISSION");
            emberMat.SetColor("_EmissionColor", new Color(1f, 0.36f, 0.08f) * 4.5f);

            var holder = new GameObject("HeldLitIncenseSticks");
            holder.transform.SetParent(rHand, false);
            // Aligned along fingertips (-X in Bip01 Hand space) so 3 glowing sticks rise cleanly from pressed Sampeah palms!
            holder.transform.localPosition = new Vector3(-0.085f, 0.012f, 0f);
            holder.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int i = -1; i <= 1; i++)
            {
                AddPart(holder.transform, $"Stick_{i}", new Vector3(i * 0.006f, 0.11f, 0f), new Vector3(0.004f, 0.11f, 0.004f), CrimsonSilk, PrimitiveType.Cylinder);
                AddPart(holder.transform, $"Ember_{i}", new Vector3(i * 0.006f, 0.225f, 0f), Vector3.one * 0.010f, emberMat, PrimitiveType.Sphere);
            }
            AllCreated.Add(holder);
            list.Add(holder);
            return list;
        }

        /// <summary>
        /// Event 4 (ពិធីសូត្រមន្ត — Image 2):
        /// Raised Saffron-Trimmed Monk Blessing Dais for 4 Monks, 4 Golden Offering Boxes with Pink Envelopes
        /// (ប្រអប់បច្ច័យ/ទេយ្យទានមាស), and Embossed Silver Holy-Water Bowl (ផ្តិលទឹកមន្តប្រាក់)!
        /// </summary>
        public GameObject CreateMonkBlessingDaisSet(Vector3 centerPos, Quaternion rot)
        {
            var root = new GameObject("Event 4 - Sotr Mun Monk Chanting & Water Blessing Set");
            root.transform.SetPositionAndRotation(centerPos, rot);

            Material saffronMat = MakeMat(new Color(0.92f, 0.48f, 0.08f), 0.28f, 0.02f);
            Material pinkEnv    = MakeMat(new Color(0.96f, 0.72f, 0.78f), 0.25f, 0.0f);

            // Low raised monk blessing platform carpeted in crimson & saffron border
            AddPart(root.transform, "MonkDaisPlatform", new Vector3(0f, 0.06f, -0.55f), new Vector3(3.45f, 0.12f, 1.15f), CrimsonSilk, PrimitiveType.Cube);
            AddPart(root.transform, "MonkDaisGoldTrim", new Vector3(0f, 0.122f, -0.02f), new Vector3(3.48f, 0.02f, 0.06f), BrightGold, PrimitiveType.Cube);

            // 4 Monk Cushions + 4 Golden Offering Boxes with Pink Envelopes directly in front (exact Image 2!)
            for (int m = 0; m < 4; m++)
            {
                float mx = -1.20f + m * 0.80f;
                AddPart(root.transform, $"MonkCushion_{m}", new Vector3(mx, 0.14f, -0.55f), new Vector3(0.62f, 0.05f, 0.58f), saffronMat, PrimitiveType.Cube);

                // Golden rectangular offering box (ប្រអប់បច្ច័យមាស) + pink envelope on top (Image 2!)
                var box = AddPart(root.transform, $"GoldOfferingBox_{m}", new Vector3(mx, 0.075f, 0.34f), new Vector3(0.36f, 0.13f, 0.24f), BrightGold, PrimitiveType.Cube);
                box.localRotation = Quaternion.Euler(0f, -8f + m * 5f, 0f);
                var env = AddPart(root.transform, $"PinkPachayEnvelope_{m}", new Vector3(mx, 0.145f, 0.34f), new Vector3(0.20f, 0.010f, 0.11f), pinkEnv, PrimitiveType.Cube);
                env.localRotation = Quaternion.Euler(0f, 12f, 0f);
            }

            // Embossed Silver Holy-Water Alms Bowl (ផ្តិលទឹកមន្តប្រាក់) beside Head Monk
            AddMeshPart(root.transform, "SilverHolyWaterBowl", new Vector3(-0.82f, 0.24f, 0.02f), new Vector3(0.86f, 0.92f, 0.86f), Silver, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddPart(root.transform, "LotusPetalsInWater", new Vector3(-0.82f, 0.29f, 0.02f), new Vector3(0.18f, 0.02f, 0.18f), LotusPink, PrimitiveType.Cylinder);

            AllCreated.Add(root);
            return root;
        }

        public GameObject AttachMonkHolyWaterWhisk(Transform headMonkRoot)
        {
            if (!headMonkRoot) return null;
            Transform rHand = FindDeep(headMonkRoot, "Bip01 R Hand");
            if (!rHand) return null;

            var whisk = new GameObject("MonkLotusWaterWhisk");
            whisk.transform.SetParent(rHand, false);
            whisk.transform.localPosition = new Vector3(-0.08f, 0.01f, 0f);
            whisk.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddPart(whisk.transform, "BoundStems", new Vector3(0f, 0.04f, 0f), new Vector3(0.026f, 0.09f, 0.026f), BananaLeaf, PrimitiveType.Cylinder);
            AddPart(whisk.transform, "GoldTie",    new Vector3(0f, 0.02f, 0f), new Vector3(0.032f, 0.015f, 0.032f), BrightGold, PrimitiveType.Cylinder);
            for (int k = 0; k < 5; k++)
            {
                float a = (k - 2) * 14f;
                var leaf = AddPart(whisk.transform, $"WhiskLeaf_{k}", new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.03f, 0.15f, 0f), new Vector3(0.018f, 0.08f, 0.012f), k == 2 ? Jasmine : BananaLeaf, PrimitiveType.Capsule);
                leaf.localRotation = Quaternion.Euler(0f, 0f, -a);
            }
            AllCreated.Add(whisk);
            return whisk;
        }

        public GameObject CreateHolyWaterSprinkleParticles(Transform headMonkRoot, Vector3 coupleTarget)
        {
            var go = new GameObject("Cinematic Holy Water Sprinkle Droplets");
            go.transform.position = coupleTarget;
            go.AddComponent<HolyWaterDropletBurst>().Init(headMonkRoot, coupleTarget);
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Event 5 (ពិធីកាត់សក់បង្កក់សិរី — Image 1 &amp; Image 5):
        /// Carved Golden Low Table directly in front of the Bride &amp; Groom's stage thrones, laden with
        /// twin green Bai Sei cones, fruit bowls, golden Krob Pean spires, and flanking purple/pink floral urns!
        /// </summary>
        public GameObject CreateHairCuttingGoldenTableSet(Vector3 stageCenter)
        {
            var root = new GameObject("Event 5 - Gaat Sah Golden Table & Bai Sei Set");
            root.transform.SetPositionAndRotation(stageCenter, Quaternion.Euler(0f, 180f, 0f));

            var table = CreateCarvedGoldenLowTable(root.transform, "GaatSahCarvedGoldTable", new Vector3(0f, 0f, 0.96f));
            // Twin green Bai Sei & sculpted fruit pyramids on left & right ends of the golden table
            CreateGrandMultiTierBaiSei(table.transform, "LeftTableBaiSei",  new Vector3(-0.62f, 0.51f, 0f), 0.58f);
            CreateGrandMultiTierBaiSei(table.transform, "RightTableBaiSei", new Vector3( 0.62f, 0.51f, 0f), 0.58f);
            AddMeshPart(table.transform, "FruitPileL", new Vector3(-0.62f, 0.52f, 0.16f), new Vector3(0.95f, 0.90f, 0.95f), FruitOrange, KhmerMeshLibrary.SculptedFruitCluster());
            AddMeshPart(table.transform, "FruitPileR", new Vector3( 0.62f, 0.52f, 0.16f), new Vector3(0.95f, 0.90f, 0.95f), FruitRed, KhmerMeshLibrary.SculptedFruitCluster());

            // 4 Golden Covered Ceremonial Vessels (ពានមាសគ្រប) with sculpted Angkorian lotus spire lids!
            float[] px = { -0.32f, -0.11f, 0.11f, 0.32f };
            for (int i = 0; i < px.Length; i++)
            {
                AddMeshPart(table.transform, $"GoldPean_{i}", new Vector3(px[i], 0.60f, 0f), new Vector3(0.58f, 0.68f, 0.58f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
                AddMeshPart(table.transform, $"PeanSpireLid_{i}", new Vector3(px[i], 0.63f, 0f), new Vector3(0.92f, 0.95f, 0.92f), BrightGold, KhmerMeshLibrary.SculptedLotusPeanLid());
            }
            // Flanking golden floral urns with layered lotus garland blooms (replaces solid pink balls!)
            foreach (float side in new[] { -1.12f, 1.12f })
            {
                string tag = side < 0 ? "L" : "R";
                AddMeshPart(root.transform, $"FrontUrn{tag}", new Vector3(side, 0.16f, 1.15f), new Vector3(0.95f, 0.95f, 0.95f), Gold, KhmerMeshLibrary.SculptedJerngPeanBowl());
                AddMeshPart(root.transform, $"FrontGarlandA{tag}", new Vector3(side, 0.25f, 1.15f), new Vector3(2.45f, 2.35f, 2.45f), LotusPink, KhmerMeshLibrary.SculptedJasmineGarland());
                AddMeshPart(root.transform, $"FrontGarlandB{tag}", new Vector3(side, 0.33f, 1.15f), new Vector3(1.85f, 2.10f, 1.85f), Jasmine, KhmerMeshLibrary.SculptedJasmineGarland());
                AddMeshPart(root.transform, $"FrontTopBloom{tag}", new Vector3(side, 0.37f, 1.15f), new Vector3(1.10f, 1.10f, 1.10f), Marigold, KhmerMeshLibrary.SculptedFruitCluster());
            }

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Event 6 (ពិធីបុកល័ក្ដ និងបាចផ្កាស្លា — Image 4):
        /// Traditional Carved Wooden Mortar &amp; Pestle (ត្បាល់បុកល័ក្ដ) + Iconic Fan-Spread Ivory Palm-Blossom Sheaf (ផ្កាស្លាធំ)!
        /// </summary>
        public GameObject CreateBokLakAndPkaSlaSet(Vector3 centerPos, Quaternion rot, Transform pestleHolderRoot = null)
        {
            var root = new GameObject("Event 6 - Bok Lak Mortar & Pka Sla Palm Blossom Set");
            root.transform.SetPositionAndRotation(centerPos, rot);

            Material hardwood = MakeMat(new Color(0.34f, 0.18f, 0.09f), 0.42f, 0.02f);
            Material ivoryBlossom = MakeMat(new Color(0.99f, 0.96f, 0.84f), 0.28f, 0.02f);

            // 1. Carved Cambodian Wooden Mortar (ត្បាល់បុកល័ក្ដ) using sculpted waisted lathe mesh & CarvedTeak PBR!
            var mortar = new GameObject("WoodenLacMortar");
            mortar.transform.SetParent(root.transform, false);
            mortar.transform.localPosition = new Vector3(-0.42f, 0f, 0.46f);
            AddMeshPart(mortar.transform, "SculptedMortarBody", Vector3.zero, Vector3.one, DarkTeak, KhmerMeshLibrary.SculptedCarvedMortar());
            AddPart(mortar.transform, "RedLacDye",  new Vector3(0f, 0.355f, 0f), new Vector3(0.22f, 0.02f, 0.22f), CrimsonSilk, PrimitiveType.Cylinder);
            AddMeshPart(mortar.transform, "GoldWaistRibbon", new Vector3(0f, 0.17f, 0f), new Vector3(1.48f, 1.35f, 1.48f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland());

            if (pestleHolderRoot)
            {
                Transform rHand = FindDeep(pestleHolderRoot, "Bip01 R Hand");
                if (rHand)
                {
                    var pestle = new GameObject("HeldWoodenPestle");
                    pestle.transform.SetParent(rHand, false);
                    pestle.transform.localPosition = new Vector3(-0.06f, 0f, 0f);
                    pestle.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    AddPart(pestle.transform, "PestleShaft", new Vector3(0f, -0.08f, 0f), new Vector3(0.036f, 0.36f, 0.036f), hardwood, PrimitiveType.Cylinder);
                    AddPart(pestle.transform, "RedSilkTie",  new Vector3(0f,  0.08f, 0f), new Vector3(0.044f, 0.025f, 0.044f), CrimsonSilk, PrimitiveType.Cylinder);
                    AllCreated.Add(pestle);
                }
            }

            // 2. Iconic Fan-Spread Ivory-White Areca Palm Blossom Sheaf (ផ្កាស្លាធំ — exact Image 4 centerpiece!)
            var sheaf = new GameObject("GrandPkaSlaBlossomSheaf");
            sheaf.transform.SetParent(root.transform, false);
            sheaf.transform.localPosition = new Vector3(0.08f, 0f, 0.42f);
            AddMeshPart(sheaf.transform, "GoldenPhanBase", new Vector3(0f, 0.16f, 0f), new Vector3(0.88f, 0.92f, 0.88f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            for (int f = -6; f <= 6; f++)
            {
                float ang = f * 5.2f;
                float len = 0.28f - Mathf.Abs(f) * 0.011f;
                var strand = AddPart(sheaf.transform, $"PkaSlaStrand_{f}", new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * 0.12f, 0.44f, (f % 2) * 0.015f), new Vector3(0.018f, len, 0.014f), ivoryBlossom, PrimitiveType.Capsule);
                strand.localRotation = Quaternion.Euler(0f, 0f, -ang);
            }

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Event 8 (ពិធីបង្វិលពពិល — Image 3):
        /// Lush Floral Candle &amp; Incense Centerpiece + Inward-Drifting Sacred Popil Candle Smoke Wisps!
        /// </summary>
        public GameObject CreatePopilFloralCenterpieceAndSmoke(Vector3 centerPos)
        {
            var root = new GameObject("Event 8 - Bongvil Popil Floral Centerpiece & Sacred Smoke");
            root.transform.position = centerPos;

            // Lush mound of jasmine, pink lotus & yellow marigolds with tall beeswax candles (exact Image 3!)
            AddMeshPart(root.transform, "CenterSilverTray", new Vector3(0f, 0.12f, 0f), new Vector3(1.10f, 0.85f, 1.10f), Silver, KhmerMeshLibrary.SculptedOfferingTray());
            for (int i = 0; i < 14; i++)
            {
                float a = (i / 14f) * Mathf.PI * 2f;
                float r = (i % 2 == 0) ? 0.18f : 0.09f;
                Material fm = (i % 3 == 0) ? LotusPink : (i % 3 == 1 ? Marigold : Jasmine);
                AddPart(root.transform, $"CenterFlower_{i}", new Vector3(Mathf.Cos(a) * r, 0.18f + (r < 0.12f ? 0.04f : 0f), Mathf.Sin(a) * r), new Vector3(0.095f, 0.065f, 0.095f), fm, PrimitiveType.Sphere);
            }
            AddPart(root.transform, "TallWaxCandle1", new Vector3(-0.04f, 0.34f, 0f), new Vector3(0.018f, 0.14f, 0.018f), Marigold, PrimitiveType.Cylinder);
            AddPart(root.transform, "TallWaxCandle2", new Vector3( 0.04f, 0.32f, 0.02f), new Vector3(0.018f, 0.13f, 0.018f), Marigold, PrimitiveType.Cylinder);

            var smoke = new GameObject("PopilSacredSmokeDrift");
            smoke.transform.SetParent(root.transform, false);
            smoke.transform.localPosition = new Vector3(0f, 0.46f, 0f);
            smoke.AddComponent<CeremonialSmokeDrift>().Init(count: 12, driftInwardDir: Vector3.up, riseSpeed: 0.16f, height: 0.72f, puffSize: 0.12f, alpha: 0.06f);

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Event 9 (តោងស្បៃចូលបន្ទប់មង្គល — Image 6):
        /// Sculpted Golden Phan Phka Sla Pedestal Vessel carried in both hands by the Bride as she leads the Groom into the Bridal Room!
        /// </summary>
        public GameObject CreateBrideHandheldGoldenPhan(Transform brideRoot)
        {
            var go = new GameObject("Bride Handheld Golden Phan Phka Sla");
            go.transform.SetParent(brideRoot, false);
            go.transform.localPosition = new Vector3(0f, 1.02f, 0.27f);
            go.transform.localScale = Vector3.one * 0.68f;
            AddMeshPart(go.transform, "GoldPhanBowl", new Vector3(0f, 0f, 0f), Vector3.one, BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            for (int f = -2; f <= 2; f++)
            {
                var sp = AddPart(go.transform, $"GoldenPkaSpire_{f}", new Vector3(f * 0.028f, 0.19f, 0f), new Vector3(0.028f, 0.13f, 0.024f), BrightGold, PrimitiveType.Capsule);
                sp.localRotation = Quaternion.Euler(0f, 0f, f * -6f);
            }
            AttachGripHandles(go.transform, new Vector3(-0.115f, -0.065f, -0.065f), new Vector3(0.115f, -0.065f, -0.065f));
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Event 7 (ពិធីពិសាស្លា — Families share betel leaf &amp; areca nut):
        /// Low ornate golden betel-and-areca tray set (កន្ត្រកស្លាម្លូ), porcelain teapot, cups, and green betel bundles!
        /// </summary>
        public GameObject CreateBetelAndArecaSharingSet(Vector3 centerPos, Quaternion rot)
        {
            var root = new GameObject("Event 7 - Pisa Sla Betel & Areca Sharing Set");
            root.transform.SetPositionAndRotation(centerPos, rot);

            // Central golden betel & areca ceremonial tray (ពានស្លាម្លូ)
            AddMeshPart(root.transform, "BetelGoldTrayCenter", new Vector3(0f, 0.14f, 0.25f), new Vector3(1.05f, 0.90f, 1.05f), BrightGold, KhmerMeshLibrary.SculptedOfferingTray());
            // Green folded betel-leaf cones (ម្លូ) & cut areca nuts (ស្លា)
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                var leaf = AddPart(root.transform, $"BetelLeaf_{i}", new Vector3(Mathf.Cos(a) * 0.14f, 0.21f, 0.25f + Mathf.Sin(a) * 0.14f), new Vector3(0.055f, 0.085f, 0.032f), BananaLeaf, PrimitiveType.Capsule);
                leaf.localRotation = Quaternion.Euler(35f, i * 60f, 18f);
            }
            AddMeshPart(root.transform, "ArecaNutBowl", new Vector3(0f, 0.21f, 0.25f), new Vector3(0.55f, 0.55f, 0.55f), Silver, KhmerMeshLibrary.SculptedJerngPeanBowl());
            // Flanking family betel trays & porcelain tea service
            foreach (float sx in new[] { -0.68f, 0.68f })
            {
                string tag = sx < 0 ? "L" : "R";
                AddMeshPart(root.transform, $"FamilyBetelTray{tag}", new Vector3(sx, 0.11f, 0.34f), new Vector3(0.76f, 0.72f, 0.76f), BrightGold, KhmerMeshLibrary.SculptedOfferingTray());
                AddPart(root.transform, $"BetelBundle{tag}", new Vector3(sx - 0.06f, 0.18f, 0.34f), new Vector3(0.11f, 0.09f, 0.11f), BananaLeaf, PrimitiveType.Sphere);
                AddPart(root.transform, $"LimePot{tag}",     new Vector3(sx + 0.08f, 0.18f, 0.34f), new Vector3(0.058f, 0.075f, 0.058f), Silver, PrimitiveType.Cylinder);
            }
            AddPart(root.transform, "PorcelainTeapot", new Vector3(0f, 0.18f, 0.72f), new Vector3(0.12f, 0.11f, 0.12f), Porcelain, PrimitiveType.Sphere);
            for (int c = -1; c <= 1; c++)
                AddPart(root.transform, $"TeaCup_{c}", new Vector3(c * 0.14f, 0.11f, 0.86f), new Vector3(0.052f, 0.042f, 0.052f), Porcelain, PrimitiveType.Cylinder);

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Event 10 (ពិធីបើកវាំងនន — Curtain-opening ceremony):
        /// Grand golden-and-crimson parted ceremonial silk curtains with Angkorian arch header framing the Bride!
        /// </summary>
        public GameObject CreateCurtainOpeningArchSet(Vector3 centerPos, Quaternion rot)
        {
            var root = new GameObject("Event 10 - Boek Veang Non Curtain Opening Set");
            root.transform.SetPositionAndRotation(centerPos, rot);

            // Tall carved golden curtain frame with parted crimson-and-gold silk drapes
            AddPart(root.transform, "CurtainHeaderBeam", new Vector3(0f, 2.35f, 0f), new Vector3(2.45f, 0.14f, 0.14f), BrightGold, PrimitiveType.Cube);
            AddMeshPart(root.transform, "CurtainGoldCrest", new Vector3(0f, 2.46f, 0.08f), new Vector3(1.15f, 0.90f, 1.0f), BrightGold, KhmerMeshLibrary.SculptedKhmerHairCrescent());
            AddMeshPart(root.transform, "CurtainTopValance", new Vector3(0f, 2.26f, 0.06f), new Vector3(2.25f, 1.05f, 1.0f), BrocadeGold, KhmerMeshLibrary.SculptedCatenarySilkDrape());
            AddPart(root.transform, "CurtainPostL", new Vector3(-1.18f, 1.18f, 0f), new Vector3(0.09f, 2.36f, 0.09f), DarkTeak, PrimitiveType.Cylinder);
            AddPart(root.transform, "CurtainPostR", new Vector3( 1.18f, 1.18f, 0f), new Vector3(0.09f, 2.36f, 0.09f), DarkTeak, PrimitiveType.Cylinder);

            // Parted flowing silk curtains swept gracefully left & right so Bride shines center-frame!
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                var upper = AddPart(root.transform, $"CurtainUpper{tag}", new Vector3(side * 0.88f, 1.72f, 0.05f), new Vector3(0.58f, 1.15f, 0.08f), CrimsonSilk, PrimitiveType.Cylinder);
                upper.localRotation = Quaternion.Euler(0f, 0f, side * -14f);
                var lower = AddPart(root.transform, $"CurtainLower{tag}", new Vector3(side * 1.00f, 0.58f, 0.05f), new Vector3(0.42f, 1.15f, 0.08f), CrimsonSilk, PrimitiveType.Cylinder);
                lower.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
                AddMeshPart(root.transform, $"CurtainGoldSash{tag}", new Vector3(side * 0.96f, 1.12f, 0.08f), new Vector3(1.55f, 1.55f, 1.55f), BrightGold, KhmerMeshLibrary.SculptedJasmineGarland());
                CreateGrandMultiTierBaiSei(root.transform, $"CurtainFlankBaiSei{tag}", new Vector3(side * 1.12f, 0f, 0.42f), 0.72f);
            }

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Event 14 (ពិធីបាចផ្កាស្លា — Showering the couple with areca palm blossoms):
        /// Frozen mid-air cloud of delicate ivory-white &amp; golden Pka Sla petals cascading over the kneeling couple!
        /// </summary>
        public GameObject CreateFrozenPkaSlaBlossomShowerSet(Vector3 centerPos)
        {
            var root = new GameObject("Event 14 - Bach Pka Sla Frozen Blossom Shower");
            root.transform.position = centerPos;
            Mesh petalMesh = KhmerMeshLibrary.SculptedFlowerPetal();
            for (int i = 0; i < 68; i++)
            {
                float ang = i * 2.39996f; // golden angle spiral for natural organic scatter
                float rad = 0.18f + (i % 9) * 0.15f;
                float py = 0.35f + (i / 68f) * 1.55f;
                Vector3 lp = new(Mathf.Cos(ang) * rad, py, Mathf.Sin(ang) * rad * 0.85f);
                var pt = AddMeshPart(root.transform, $"PkaBlossom_{i}", lp, new Vector3(0.036f, 0.030f, 0.036f), i % 3 == 0 ? Marigold : Jasmine, petalMesh);
                pt.localRotation = Quaternion.Euler(i * 41f, i * 67f, i * 29f);
            }
            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Gleaming 3D gold diamond wedding ring placed right at the couple's joined hand contact point for Event #8!
        /// </summary>
        public GameObject CreateCeremonyRingProp(Vector3 worldPos)
        {
            var go = new GameObject("Event 8 - Held Ceremonial Gold Diamond Ring");
            go.transform.position = worldPos;
            var band = AddPart(go.transform, "RingBand", Vector3.zero, new Vector3(0.030f, 0.010f, 0.030f), BrightGold, PrimitiveType.Cylinder);
            band.localRotation = Quaternion.Euler(32f, 20f, 0f);
            Material diamondMat = MakeMat(new Color(0.98f, 0.99f, 1.0f), 0.98f, 0.25f);
            diamondMat.EnableKeyword("_EMISSION");
            diamondMat.SetColor("_EmissionColor", new Color(0.85f, 0.92f, 1.0f) * 1.4f);
            AddPart(go.transform, "DiamondGem", new Vector3(0f, 0.014f, 0.008f), Vector3.one * 0.018f, diamondMat, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Gleaming 3D golden Cambodian ceremonial hair-cutting scissors held right beside Bride/Groom's crown for Event #9!
        /// </summary>
        public GameObject CreateCeremonyScissorsProp(Vector3 worldPos, Quaternion rot)
        {
            var go = new GameObject("Event 9 - Golden Ceremonial Scissors");
            go.transform.SetPositionAndRotation(worldPos, rot);
            var blade1 = AddPart(go.transform, "BladeA", new Vector3(0.012f, 0.010f, 0.065f), new Vector3(0.008f, 0.014f, 0.14f), BrightGold, PrimitiveType.Cube);
            blade1.localRotation = Quaternion.Euler(0f, 12f, 0f);
            var blade2 = AddPart(go.transform, "BladeB", new Vector3(-0.012f, -0.006f, 0.065f), new Vector3(0.008f, 0.014f, 0.14f), Silver, PrimitiveType.Cube);
            blade2.localRotation = Quaternion.Euler(0f, -12f, 0f);
            AddPart(go.transform, "HandleL", new Vector3(-0.018f, 0f, -0.035f), new Vector3(0.026f, 0.026f, 0.032f), BrightGold, PrimitiveType.Sphere);
            AddPart(go.transform, "HandleR", new Vector3( 0.018f, 0f, -0.035f), new Vector3(0.026f, 0.026f, 0.032f), BrightGold, PrimitiveType.Sphere);
            AllCreated.Add(go);
            return go;
        }

        /// <summary>
        /// Clean low ceremonial Hair-Cutting table (NO tall dark cones blocking Bride &amp; Groom's bodies!)
        /// </summary>
        public GameObject CreateCleanHairCuttingStageSet(Vector3 stageCenter)
        {
            var root = new GameObject("Event 9 - Clean Hair Cutting Golden Stage Set");
            root.transform.SetPositionAndRotation(stageCenter, Quaternion.Euler(0f, 180f, 0f));

            // Twin ornate thrones for Bride & Groom + wide flanking Bai Sei completely clear of their chests/faces!
            CreateOrnateGoldenThrone(root.transform, "BrideCutChair", new Vector3( 0.42f, 0f, 0.02f), Quaternion.Euler(0f, -6f, 0f));
            CreateOrnateGoldenThrone(root.transform, "GroomCutChair", new Vector3(-0.42f, 0f, 0.02f), Quaternion.Euler(0f,  6f, 0f));

            // Low silver fragrance & comb tray neatly below knee level (y = 0.48m max — ZERO chest occlusion!)
            var table = CreateCarvedGoldenLowTable(root.transform, "LowFragranceTable", new Vector3(0f, -0.08f, 1.05f));
            AddMeshPart(table.transform, "SilverPerfumeBowlL", new Vector3(-0.34f, 0.54f, 0f), new Vector3(0.56f, 0.52f, 0.56f), Silver, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddMeshPart(table.transform, "SilverPerfumeBowlR", new Vector3( 0.34f, 0.54f, 0f), new Vector3(0.56f, 0.52f, 0.56f), Silver, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddMeshPart(table.transform, "CenterJasmineDish",  new Vector3( 0.00f, 0.52f, 0f), new Vector3(0.75f, 0.65f, 0.75f), BrightGold, KhmerMeshLibrary.SculptedOfferingTray());
            AddPart(table.transform, "JasmineMound", new Vector3(0f, 0.57f, 0f), new Vector3(0.18f, 0.08f, 0.18f), Jasmine, PrimitiveType.Sphere);

            // Grand Bai Sei placed cleanly on outer left & right flanks (x = ±1.42) framing the photo without blocking anyone!
            CreateGrandMultiTierBaiSei(root.transform, "StageFlankBaiSeiL", new Vector3(-1.42f, 0f, 0.65f), 0.78f);
            CreateGrandMultiTierBaiSei(root.transform, "StageFlankBaiSeiR", new Vector3( 1.42f, 0f, 0.65f), 0.78f);

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Twin crimson-and-gold Khmer Phtim bolster pillows (ខ្នើយផ្ទឹម) + optional silver red-thread tray &amp; wrist blessing ribbons!
        /// </summary>
        public GameObject CreateSompeahAndWristTieCushions(Vector3 centerPos, Quaternion rot, bool withRedThreads, Vector3? brideWristWorld = null, Vector3? groomWristWorld = null)
        {
            var root = new GameObject(withRedThreads ? "Event 13 - Chong Dai Bolsters & Red Threads" : "Event 11 - Sompeah Phtim Bolster Pillows");
            root.transform.SetPositionAndRotation(centerPos, rot);

            // Twin crimson silk cylindrical bolster pillows with gold brocade end-caps right in front of kneeling couple!
            foreach (float sx in new[] { -0.36f, 0.36f })
            {
                string tag = sx < 0 ? "L" : "R";
                var bol = AddPart(root.transform, $"CrimsonBolster{tag}", new Vector3(sx, 0.20f, 0.42f), new Vector3(0.24f, 0.28f, 0.24f), CrimsonSilk, PrimitiveType.Cylinder);
                bol.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var capA = AddPart(root.transform, $"GoldCapA{tag}", new Vector3(sx - 0.28f, 0.20f, 0.42f), new Vector3(0.25f, 0.025f, 0.25f), BrightGold, PrimitiveType.Cylinder);
                capA.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var capB = AddPart(root.transform, $"GoldCapB{tag}", new Vector3(sx + 0.28f, 0.20f, 0.42f), new Vector3(0.25f, 0.025f, 0.25f), BrightGold, PrimitiveType.Cylinder);
                capB.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            if (withRedThreads)
            {
                // Silver ceremonial tray holding coils of bright crimson silk blessing strings (អំបោះក្រហមចងដៃ)
                AddMeshPart(root.transform, "RedThreadSilverTray", new Vector3(0f, 0.10f, 0.78f), new Vector3(0.86f, 0.78f, 0.86f), Silver, KhmerMeshLibrary.SculptedOfferingTray());
                Material redThreadMat = MakeMat(new Color(0.88f, 0.08f, 0.10f), 0.35f, 0.05f);
                redThreadMat.EnableKeyword("_EMISSION");
                redThreadMat.SetColor("_EmissionColor", new Color(0.35f, 0.02f, 0.02f));
                for (int k = -2; k <= 2; k++)
                    AddPart(root.transform, $"ThreadCoil_{k}", new Vector3(k * 0.045f, 0.15f, 0.78f), new Vector3(0.055f, 0.018f, 0.055f), redThreadMat, PrimitiveType.Cylinder);

                void AddWristThreadLoop(Vector3 wPos, string name)
                {
                    var loop = new GameObject(name);
                    loop.transform.SetParent(root.transform, true);
                    loop.transform.position = wPos;
                    AddPart(loop.transform, "RedWristLoop", Vector3.zero, new Vector3(0.068f, 0.014f, 0.068f), redThreadMat, PrimitiveType.Cylinder);
                    var tail1 = AddPart(loop.transform, "RedTailA", new Vector3(0.04f, -0.05f, 0.02f), new Vector3(0.008f, 0.07f, 0.008f), redThreadMat, PrimitiveType.Cylinder);
                    tail1.localRotation = Quaternion.Euler(14f, 0f, -22f);
                    var tail2 = AddPart(loop.transform, "RedTailB", new Vector3(-0.04f, -0.05f, 0.02f), new Vector3(0.008f, 0.07f, 0.008f), redThreadMat, PrimitiveType.Cylinder);
                    tail2.localRotation = Quaternion.Euler(14f, 0f, 22f);
                }
                if (brideWristWorld.HasValue) AddWristThreadLoop(brideWristWorld.Value, "BrideRedBlessingThread");
                if (groomWristWorld.HasValue) AddWristThreadLoop(groomWristWorld.Value, "GroomRedBlessingThread");
            }

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Gleaming golden silk Sbai scarf ribbon draped cleanly from Bride's left shoulder/back right into Groom's hand for Event #15!
        /// </summary>
        public GameObject CreateGoldenSbaiHoldLink(Vector3 fromBrideShoulder, Vector3 toGroomHand)
        {
            var root = new GameObject("Event 15 - Golden Sbai Silk Scarf Link");
            const int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                float u0 = i / (float)segs;
                float u1 = (i + 1) / (float)segs;
                Vector3 p0 = Vector3.Lerp(fromBrideShoulder, toGroomHand, u0) + Vector3.down * (Mathf.Sin(u0 * Mathf.PI) * 0.14f);
                Vector3 p1 = Vector3.Lerp(fromBrideShoulder, toGroomHand, u1) + Vector3.down * (Mathf.Sin(u1 * Mathf.PI) * 0.14f);
                Vector3 mid = 0.5f * (p0 + p1);
                Vector3 dir = p1 - p0;
                float len = Mathf.Max(0.02f, dir.magnitude);
                var seg = AddPart(root.transform, $"SbaiRibbonSeg_{i}", mid, new Vector3(0.11f, 0.012f, len * 1.12f), BrocadeGold, PrimitiveType.Cube);
                seg.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            AllCreated.Add(root);
            return root;
        }
    }

    /// <summary>Soft feathered billboard incense / Popil / cauldron smoke wisps (replaces solid sphere blobs).</summary>
    public sealed class CeremonialSmokeDrift : MonoBehaviour
    {
        static Texture2D cachedSmokeTex;
        Transform[] puffs;
        float[] phases;
        Material smokeMat;
        float speed;
        float riseHeight = 0.95f;
        float maxScale = 0.24f;

        static Texture2D GetSoftSmokeTexture()
        {
            if (cachedSmokeTex) return cachedSmokeTex;
            const int sz = 64;
            cachedSmokeTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x / (float)(sz - 1)) * 2f - 1f;
                    float dy = (y / (float)(sz - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float wisp = 0.85f + 0.15f * Mathf.Sin(dx * 5.2f + dy * 3.8f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.15f) * wisp;
                    px[y * sz + x] = new Color(0.95f, 0.93f, 0.90f, a);
                }
            }
            cachedSmokeTex.SetPixels(px);
            cachedSmokeTex.Apply(false, true);
            return cachedSmokeTex;
        }

        public void Init(int count, Vector3 driftInwardDir, float riseSpeed, float height = 0.95f, float puffSize = 0.24f, float alpha = 0.20f)
        {
            speed = riseSpeed;
            riseHeight = height;
            maxScale = puffSize;
            puffs = new Transform[count];
            phases = new float[count];
            Shader sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                     ?? Shader.Find("Particles/Standard Unlit")
                     ?? Shader.Find("Sprites/Default");
            smokeMat = new Material(sh) { mainTexture = GetSoftSmokeTexture() };
            Color sc = new(0.94f, 0.92f, 0.88f, alpha);
            if (smokeMat.HasProperty("_TintColor")) smokeMat.SetColor("_TintColor", sc);
            if (smokeMat.HasProperty("_Color")) smokeMat.SetColor("_Color", sc);

            for (int i = 0; i < count; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"SmokeWisp_{i}";
                q.transform.SetParent(transform, false);
                var col = q.GetComponent<Collider>();
                if (col) Destroy(col);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = smokeMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                phases[i] = i / (float)count;
                puffs[i] = q.transform;
            }
            // Position & scale all smoke wisps immediately on Frame 0 so synchronous snapshot renders NEVER see stacked 1m white quads!
            ApplySmokeFrame(0f);
        }

        void OnDestroy()
        {
            if (smokeMat) Destroy(smokeMat);
        }

        void Update()
        {
            ApplySmokeFrame(Time.time);
        }

        void ApplySmokeFrame(float t)
        {
            if (puffs == null) return;
            Camera cam = Camera.main;
            Quaternion camRot = cam ? cam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < puffs.Length; i++)
            {
                if (!puffs[i]) continue;
                float u = Mathf.Repeat(phases[i] + t * speed, 1f);
                float swirlX = Mathf.Sin(t * 1.3f + u * 4.8f + i) * 0.08f * u;
                float swirlZ = Mathf.Cos(t * 1.1f + u * 4.2f + i) * 0.08f * u;
                puffs[i].localPosition = new Vector3(swirlX, u * riseHeight, swirlZ);
                puffs[i].rotation = camRot * Quaternion.Euler(0f, 0f, i * 37f + u * 40f);
                float sz = Mathf.Lerp(maxScale * 0.25f, maxScale, u) * Mathf.Sin(u * Mathf.PI);
                puffs[i].localScale = new Vector3(sz, sz, sz);
            }
        }
    }

    /// <summary>Shimmering holy-water droplets arcing from the Head Monk's whisk onto the bowing couple during Sotr Mun!</summary>
    public sealed class HolyWaterDropletBurst : MonoBehaviour
    {
        Transform monkRoot;
        Transform monkHand;
        Vector3 targetCenter;
        Transform[] drops;
        float[] phases;
        Material waterMat;

        public void Init(Transform monk, Vector3 coupleCenter)
        {
            monkRoot = monk;
            monkHand = FindHand(monk, "Bip01 R Hand");
            targetCenter = coupleCenter;
            const int count = 28;
            drops = new Transform[count];
            phases = new float[count];
            waterMat = new Material(Shader.Find("Standard")) { color = new Color(0.86f, 0.95f, 1.0f) };
            waterMat.SetFloat("_Glossiness", 0.96f);
            waterMat.EnableKeyword("_EMISSION");
            waterMat.SetColor("_EmissionColor", new Color(0.55f, 0.72f, 0.86f) * 0.45f);

            for (int i = 0; i < count; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                d.name = $"HolyWaterDrop_{i}";
                d.transform.SetParent(transform, false);
                var col = d.GetComponent<Collider>();
                if (col) Destroy(col);
                var mr = d.GetComponent<MeshRenderer>();
                mr.sharedMaterial = waterMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                d.transform.localScale = new Vector3(0.012f, 0.018f, 0.012f);
                phases[i] = Random.Range(0f, 1f);
                drops[i] = d.transform;
            }
        }

        static Transform FindHand(Transform p, string n)
        {
            if (!p) return null;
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
            if (waterMat) Destroy(waterMat);
        }

        void Update()
        {
            if (drops == null) return;
            Vector3 origin = monkHand
                ? monkHand.position - monkHand.right * 0.14f
                : (monkRoot ? monkRoot.position + Vector3.up * 0.95f + monkRoot.forward * 0.35f : targetCenter + Vector3.up * 1.4f);

            float dt = Time.deltaTime;
            for (int i = 0; i < drops.Length; i++)
            {
                if (!drops[i]) continue;
                phases[i] = (phases[i] + dt * 1.15f) % 1f;
                float u = phases[i];
                float spreadX = Mathf.Sin(i * 2.3f) * 0.52f;
                float spreadZ = Mathf.Cos(i * 1.7f) * 0.36f;
                Vector3 end = targetCenter + new Vector3(spreadX, 0.65f, spreadZ);
                Vector3 ctrl = Vector3.Lerp(origin, end, 0.45f) + Vector3.up * 0.68f;
                float omt = 1f - u;
                drops[i].position = omt * omt * origin + 2f * omt * u * ctrl + u * u * end;
            }
        }
    }
}
