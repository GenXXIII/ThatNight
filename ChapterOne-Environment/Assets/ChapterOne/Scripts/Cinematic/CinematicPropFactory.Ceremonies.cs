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

            AddPart(doorArch.transform, "CarvedTeakHeader", new Vector3(0f, 2.38f, 0.04f), new Vector3(1.48f, 0.14f, 0.14f), darkTeak, PrimitiveType.Cube);
            AddPart(doorArch.transform, "GoldKbachMedallion", new Vector3(0f, 2.38f, 0.10f), new Vector3(0.32f, 0.16f, 0.04f), BrightGold, PrimitiveType.Sphere);
            AddPart(doorArch.transform, "GoldSilkValanceTop", new Vector3(0f, 2.22f, 0.06f), new Vector3(1.36f, 0.22f, 0.05f), goldDrape, PrimitiveType.Cube);
            // Tied-back crimson & gold doorway curtains leaving clear 1.1m walk-through into Bridal Room
            AddPart(doorArch.transform, "DoorCurtainTieLeft",  new Vector3(-0.58f, 1.18f, 0.06f), new Vector3(0.18f, 2.10f, 0.05f), CrimsonSilk, PrimitiveType.Cylinder);
            AddPart(doorArch.transform, "DoorCurtainTieRight", new Vector3( 0.58f, 1.18f, 0.06f), new Vector3(0.18f, 2.10f, 0.05f), CrimsonSilk, PrimitiveType.Cylinder);
            AddPart(doorArch.transform, "GoldTieSashL", new Vector3(-0.56f, 1.05f, 0.08f), new Vector3(0.22f, 0.05f, 0.08f), BrightGold, PrimitiveType.Cube);
            AddPart(doorArch.transform, "GoldTieSashR", new Vector3( 0.56f, 1.05f, 0.08f), new Vector3(0.22f, 0.05f, 0.08f), BrightGold, PrimitiveType.Cube);

            // 3. Flower-Strewn Bridal Bed Blessing Petals inside Bedroom 1 (-9.09, 24.32, 24.45)
            var bedDecor = new GameObject("BridalBedFlowerBlessing");
            bedDecor.transform.SetParent(root.transform, false);
            bedDecor.transform.SetPositionAndRotation(new Vector3(-8.85f, 24.34f, 24.40f), houseRot);
            for (int i = 0; i < 18; i++)
            {
                float a = (i / 18f) * Mathf.PI * 2f;
                // Heart/circle of jasmine & rose petals on the bridal bed coverlet
                float rx = Mathf.Sin(a) * 0.36f;
                float rz = Mathf.Cos(a) * 0.28f;
                AddPart(bedDecor.transform, $"BedPetal_{i}", new Vector3(rx, 0.02f, rz), new Vector3(0.045f, 0.012f, 0.045f), i % 2 == 0 ? CrimsonSilk : Jasmine, PrimitiveType.Sphere);
            }

            AllCreated.Add(root);
            return root;
        }

        /// <summary>
        /// Builds an ornate carved golden Cambodian ceremonial chair (កៅអីមាស — Images 1, 5, 7).
        /// </summary>
        public GameObject CreateOrnateGoldenThrone(Transform parent, string name, Vector3 localPos, Quaternion localRot)
        {
            var ch = new GameObject(name);
            ch.transform.SetParent(parent, false);
            ch.transform.localPosition = localPos;
            ch.transform.localRotation = localRot;

            Material cushionMat = MakeMat(new Color(0.96f, 0.90f, 0.74f), 0.42f, 0.08f);
            AddPart(ch.transform, "SeatFrame",   new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.08f, 0.56f), BrightGold, PrimitiveType.Cube);
            AddPart(ch.transform, "SeatCushion", new Vector3(0f, 0.47f, 0f), new Vector3(0.56f, 0.06f, 0.50f), cushionMat, PrimitiveType.Cube);
            // 4 cabriole golden legs
            float[] lx = { -0.26f, 0.26f, -0.26f, 0.26f };
            float[] lz = { -0.23f, -0.23f, 0.23f, 0.23f };
            for (int i = 0; i < 4; i++)
                AddPart(ch.transform, $"GoldLeg_{i}", new Vector3(lx[i], 0.21f, lz[i]), new Vector3(0.06f, 0.21f, 0.06f), Gold, PrimitiveType.Cylinder);

            // Tall carved golden backrest with Angkorian crest (Image 7!)
            AddPart(ch.transform, "BackFrame",   new Vector3(0f, 0.92f, -0.25f), new Vector3(0.60f, 0.92f, 0.06f), BrightGold, PrimitiveType.Cube);
            AddPart(ch.transform, "BackCushion", new Vector3(0f, 0.90f, -0.22f), new Vector3(0.48f, 0.74f, 0.05f), cushionMat, PrimitiveType.Cube);
            AddPart(ch.transform, "CrownCrest",  new Vector3(0f, 1.42f, -0.25f), new Vector3(0.36f, 0.18f, 0.07f), BrightGold, PrimitiveType.Sphere);
            AddPart(ch.transform, "ArmrestL",    new Vector3(-0.29f, 0.64f, -0.02f), new Vector3(0.06f, 0.05f, 0.46f), BrightGold, PrimitiveType.Cube);
            AddPart(ch.transform, "ArmrestR",    new Vector3( 0.29f, 0.64f, -0.02f), new Vector3(0.06f, 0.05f, 0.46f), BrightGold, PrimitiveType.Cube);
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
            // Pink & crimson floral tiers (Image 7!)
            AddPart(bs.transform, "CrimsonFloralTier", new Vector3(0f, 0.34f, 0f), new Vector3(0.42f, 0.09f, 0.42f), CrimsonSilk, PrimitiveType.Cylinder);
            AddPart(bs.transform, "PinkLotusTier1",    new Vector3(0f, 0.43f, 0f), new Vector3(0.37f, 0.07f, 0.37f), LotusPink, PrimitiveType.Cylinder);
            AddPart(bs.transform, "JasmineTier2",      new Vector3(0f, 0.50f, 0f), new Vector3(0.32f, 0.05f, 0.32f), Jasmine, PrimitiveType.Cylinder);
            // Lush green banana-leaf cone spire
            AddMeshPart(bs.transform, "BananaLeafCone", new Vector3(0f, 0.52f, 0f), new Vector3(1.45f, 1.65f, 1.45f), BananaLeaf, KhmerMeshLibrary.SculptedBaiseySpire());
            AddPart(bs.transform, "GoldTopFinial", new Vector3(0f, 0.96f, 0f), new Vector3(0.065f, 0.095f, 0.065f), BrightGold, PrimitiveType.Capsule);
            return bs;
        }

        /// <summary>
        /// Builds a carved golden cabriole-leg low ceremonial table (តុមាស — Image 5!).
        /// </summary>
        public GameObject CreateCarvedGoldenLowTable(Transform parent, string name, Vector3 localPos)
        {
            var tb = new GameObject(name);
            tb.transform.SetParent(parent, false);
            tb.transform.localPosition = localPos;

            AddPart(tb.transform, "GoldTableTop",   new Vector3(0f, 0.48f, 0f), new Vector3(1.68f, 0.06f, 0.74f), BrightGold, PrimitiveType.Cube);
            AddPart(tb.transform, "CarvedApron",    new Vector3(0f, 0.41f, 0f), new Vector3(1.58f, 0.10f, 0.66f), Gold, PrimitiveType.Cube);
            float[] lx = { -0.76f, 0.76f, -0.76f, 0.76f };
            float[] lz = { -0.30f, -0.30f, 0.30f, 0.30f };
            for (int i = 0; i < 4; i++)
                AddPart(tb.transform, $"CabrioleLeg_{i}", new Vector3(lx[i], 0.22f, lz[i]), new Vector3(0.08f, 0.22f, 0.08f), BrightGold, PrimitiveType.Cylinder);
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

            // Fruit counting trays on table & floor display
            float[] tx = { -0.60f, -0.32f, 0.32f, 0.60f };
            for (int i = 0; i < tx.Length; i++)
            {
                AddMeshPart(table.transform, $"TablePean_{i}", new Vector3(tx[i], 0.58f, 0f), new Vector3(0.65f, 0.65f, 0.65f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
                AddPart(table.transform, $"TableFruit_{i}", new Vector3(tx[i], 0.66f, 0f), new Vector3(0.18f, 0.12f, 0.18f), i % 2 == 0 ? FruitOrange : FruitRed, PrimitiveType.Sphere);
            }

            // 8 Counted Procession Trays arranged neatly in 2 rows on the woven mat for elders to inspect & count!
            for (int r = 0; r < 8; r++)
            {
                float fx = -1.05f + (r % 4) * 0.70f;
                float fz = 1.30f + (r / 4) * 0.46f;
                AddMeshPart(root.transform, $"CountedTray_{r}", new Vector3(fx, 0.09f, fz), new Vector3(0.75f, 0.75f, 0.75f), BrightGold, KhmerMeshLibrary.SculptedOfferingTray());
                AddPart(root.transform, $"CountedFruit_{r}", new Vector3(fx, 0.16f, fz), new Vector3(0.20f, 0.13f, 0.20f), r % 3 == 0 ? CrimsonSilk : (r % 2 == 0 ? FruitOrange : FruitRed), PrimitiveType.Sphere);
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
            // Twin green Bai Sei & fruit trays on left & right ends of the golden table (exact Image 5!)
            CreateGrandMultiTierBaiSei(table.transform, "LeftTableBaiSei",  new Vector3(-0.62f, 0.48f, 0f), 0.58f);
            CreateGrandMultiTierBaiSei(table.transform, "RightTableBaiSei", new Vector3( 0.62f, 0.48f, 0f), 0.58f);
            AddPart(table.transform, "FruitPileL", new Vector3(-0.62f, 0.56f, 0.14f), new Vector3(0.24f, 0.12f, 0.18f), FruitOrange, PrimitiveType.Sphere);
            AddPart(table.transform, "FruitPileR", new Vector3( 0.62f, 0.56f, 0.14f), new Vector3(0.24f, 0.12f, 0.18f), FruitRed, PrimitiveType.Sphere);

            // 4 Golden Covered Ceremonial Vessels (ពានមាសគ្រប — Image 5!) across center of table
            float[] px = { -0.32f, -0.11f, 0.11f, 0.32f };
            for (int i = 0; i < px.Length; i++)
            {
                AddMeshPart(table.transform, $"GoldPean_{i}", new Vector3(px[i], 0.58f, 0f), new Vector3(0.58f, 0.68f, 0.58f), BrightGold, KhmerMeshLibrary.SculptedJerngPeanBowl());
                AddPart(table.transform, $"PeanSpireLid_{i}", new Vector3(px[i], 0.72f, 0f), new Vector3(0.11f, 0.14f, 0.11f), BrightGold, PrimitiveType.Capsule);
            }
            // Flanking golden floral urns at front corners of table (Image 5!)
            AddMeshPart(root.transform, "FrontUrnL", new Vector3(-1.12f, 0.16f, 1.15f), new Vector3(0.95f, 0.95f, 0.95f), Gold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddPart(root.transform, "FrontFlowersL", new Vector3(-1.12f, 0.34f, 1.15f), new Vector3(0.38f, 0.26f, 0.38f), LotusPink, PrimitiveType.Sphere);
            AddMeshPart(root.transform, "FrontUrnR", new Vector3( 1.12f, 0.16f, 1.15f), new Vector3(0.95f, 0.95f, 0.95f), Gold, KhmerMeshLibrary.SculptedJerngPeanBowl());
            AddPart(root.transform, "FrontFlowersR", new Vector3( 1.12f, 0.34f, 1.15f), new Vector3(0.38f, 0.26f, 0.38f), LotusPink, PrimitiveType.Sphere);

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

            // 1. Carved Cambodian Wooden Mortar (ត្បាល់បុកល័ក្ដ) with deep crimson lac inside
            var mortar = new GameObject("WoodenLacMortar");
            mortar.transform.SetParent(root.transform, false);
            mortar.transform.localPosition = new Vector3(-0.42f, 0f, 0.46f);
            AddPart(mortar.transform, "MortarBase",  new Vector3(0f, 0.06f, 0f), new Vector3(0.28f, 0.06f, 0.28f), hardwood, PrimitiveType.Cylinder);
            AddPart(mortar.transform, "MortarWaist", new Vector3(0f, 0.18f, 0f), new Vector3(0.18f, 0.12f, 0.18f), hardwood, PrimitiveType.Cylinder);
            AddPart(mortar.transform, "MortarBowl",  new Vector3(0f, 0.32f, 0f), new Vector3(0.30f, 0.12f, 0.30f), hardwood, PrimitiveType.Cylinder);
            AddPart(mortar.transform, "RedLacDye",   new Vector3(0f, 0.43f, 0f), new Vector3(0.22f, 0.02f, 0.22f), CrimsonSilk, PrimitiveType.Cylinder);
            AddPart(mortar.transform, "GoldRibbon",  new Vector3(0f, 0.20f, 0f), new Vector3(0.20f, 0.025f, 0.20f), BrightGold, PrimitiveType.Cylinder);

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
            smoke.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            smoke.AddComponent<CeremonialSmokeDrift>().Init(count: 26, driftInwardDir: Vector3.up, riseSpeed: 0.18f);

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
    }

    /// <summary>Soft translucent rising incense / Popil candle smoke wisps.</summary>
    public sealed class CeremonialSmokeDrift : MonoBehaviour
    {
        Transform[] puffs;
        float[] phases;
        Material smokeMat;
        float speed;

        public void Init(int count, Vector3 driftInwardDir, float riseSpeed)
        {
            speed = riseSpeed;
            puffs = new Transform[count];
            phases = new float[count];
            Shader sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                     ?? Shader.Find("Particles/Standard Unlit")
                     ?? Shader.Find("Sprites/Default");
            smokeMat = new Material(sh);
            Color sc = new(0.92f, 0.90f, 0.86f, 0.12f);
            if (smokeMat.HasProperty("_TintColor")) smokeMat.SetColor("_TintColor", sc);
            if (smokeMat.HasProperty("_Color")) smokeMat.SetColor("_Color", sc);

            for (int i = 0; i < count; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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
        }

        void OnDestroy()
        {
            if (smokeMat) Destroy(smokeMat);
        }

        void Update()
        {
            if (puffs == null) return;
            float t = Time.time;
            for (int i = 0; i < puffs.Length; i++)
            {
                if (!puffs[i]) continue;
                float u = Mathf.Repeat(phases[i] + t * speed, 1f);
                float swirlX = Mathf.Sin(t * 1.4f + u * 5.2f + i) * 0.08f * u;
                float swirlZ = Mathf.Cos(t * 1.2f + u * 4.7f + i) * 0.08f * u;
                puffs[i].localPosition = new Vector3(swirlX, u * 0.88f, swirlZ);
                float sz = Mathf.Lerp(0.025f, 0.14f, u) * Mathf.Sin(u * Mathf.PI);
                puffs[i].localScale = new Vector3(sz, sz * 0.8f, sz);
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
