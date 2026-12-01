using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum KhmerCharacterStyle
    {
        YoungBride,
        RoyalGroom,
        GuestFemale1_EmeraldBridesmaid,
        GuestFemale2_LotusPinkCousin,
        GuestFemale3_PeacockBobFriend,
        GuestFemale4_MarigoldAuntKrama,
        GuestFemale5_PurpleElderAunt,
        GuestMale1_ElderAcharWhite,
        GuestMale2_YoungFriendNavy,
        GuestMale3_UncleBurgundyKrama,
        GuestMale4_YoungCousinOlive,
        GuestMale5_SeniorUncleGlasses
    }

    /// <summary>
    /// Transforms the Bride, Groom, and all 10 Wedding Guests into genuinely distinct Cambodian
    /// characters — each with unique UV-mapped face/hair/clothing textures loaded from
    /// Resources/Characters/, distinct body proportions/heights, distinct 3D hairstyles
    /// (Crown + cascading hair, loose long hair, floral bun, modern bob, elder grey cut),
    /// spectacles, jewelry, golden Sbai sashes, and red/blue Cambodian Krama scarves.
    /// Keeps MotherNPC completely distinct in her original mature 55yo champagne-and-burgundy look.
    /// </summary>
    public static class KhmerCharacterStyler
    {
        const string AccessoriesGroupName = "KhmerStyleAccessories";

        public static void ApplyStyle(GameObject characterRoot, KhmerCharacterStyle style, List<Material> tempMats = null)
        {
            if (!characterRoot) return;

            // Remove any prior style accessories cleanly (zero duplicates!)
            var oldAccessories = new List<GameObject>();
            foreach (var tr in characterRoot.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name == AccessoriesGroupName) oldAccessories.Add(tr.gameObject);
            foreach (var go in oldAccessories) Object.Destroy(go);

            string texKey = GetTextureKey(style);
            bool isFemale = IsFemaleStyle(style);

            // 1. Apply distinct body height & build proportions so silhouettes never look cloned!
            characterRoot.transform.localScale = GetBodyBuildScale(style);

            // 2. Swap base SkinnedMeshRenderer Body & Head materials + Female Sampot Hol skirt + hide Mother's bun
            Texture2D bodyTex = Resources.Load<Texture2D>($"Characters/{texKey}_Body");
            Texture2D headTex = Resources.Load<Texture2D>($"Characters/{texKey}_Head");
            Texture2D sampotTex = isFemale ? Resources.Load<Texture2D>($"Characters/{texKey}_Sampot") : null;

            foreach (var smr in characterRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr) continue;
                string objLow = smr.gameObject.name.ToLowerInvariant();

                // Hide Mother's old low silver hair bun on Bride & all female guests so each gets her own 3D hairstyle!
                if (objLow.Contains("hair bun") || objLow.Contains("mother hair"))
                {
                    smr.enabled = false;
                    continue;
                }

                // Replace the 3D skinned Sampot Hol skirt texture with each female character's unique woven Khmer silk!
                if (objLow.Contains("sampot"))
                {
                    if (sampotTex)
                    {
                        var skirtMat = MakeTexMat(sampotTex, smoothness: style == KhmerCharacterStyle.YoungBride ? 0.42f : 0.28f, metallic: style == KhmerCharacterStyle.YoungBride ? 0.14f : 0.04f, tempMats);
                        smr.sharedMaterial = skirtMat;
                    }
                    continue;
                }

                // Main human character mesh (Slot 0 = Body, Slot 1 = Head, Slot 2 = Eyelashes/Opacity)
                if (smr.bones != null && smr.bones.Length >= 40)
                {
                    var mats = smr.sharedMaterials;
                    if (mats != null && mats.Length >= 2)
                    {
                        var newMats = (Material[])mats.Clone();
                        if (bodyTex)
                        {
                            float bodyGloss = (style == KhmerCharacterStyle.YoungBride || style == KhmerCharacterStyle.RoyalGroom) ? 0.34f : 0.22f;
                            newMats[0] = MakeTexMat(bodyTex, smoothness: bodyGloss, metallic: 0.05f, tempMats);
                        }
                        if (headTex)
                        {
                            newMats[1] = MakeTexMat(headTex, smoothness: 0.16f, metallic: 0.0f, tempMats);
                        }
                        smr.sharedMaterials = newMats;
                    }
                }
            }

            // 3. Build character-specific 3D hairstyles, crowns, jewelry, glasses, Sbai sashes & Cambodian Krama scarves!
            Transform headBone = FindDeep(characterRoot.transform, "Bip01 Head");
            Transform chestBone = FindDeep(characterRoot.transform, "Bip01 Spine2");
            Transform lFore = FindDeep(characterRoot.transform, "Bip01 L Forearm");
            Transform rFore = FindDeep(characterRoot.transform, "Bip01 R Forearm");

            BuildHeadStyle(characterRoot.transform, headBone, style, tempMats);
            BuildBodyAccessories(characterRoot.transform, chestBone, lFore, rFore, style, tempMats);
        }

        static string GetTextureKey(KhmerCharacterStyle style) => style switch
        {
            KhmerCharacterStyle.YoungBride                     => "Bride",
            KhmerCharacterStyle.RoyalGroom                     => "Groom",
            KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid => "GuestF1",
            KhmerCharacterStyle.GuestFemale2_LotusPinkCousin   => "GuestF2",
            KhmerCharacterStyle.GuestFemale3_PeacockBobFriend  => "GuestF3",
            KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama => "GuestF4",
            KhmerCharacterStyle.GuestFemale5_PurpleElderAunt   => "GuestF5",
            KhmerCharacterStyle.GuestMale1_ElderAcharWhite     => "GuestM1",
            KhmerCharacterStyle.GuestMale2_YoungFriendNavy     => "GuestM2",
            KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama  => "GuestM3",
            KhmerCharacterStyle.GuestMale4_YoungCousinOlive    => "GuestM4",
            KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses  => "GuestM5",
            _ => "GuestM2"
        };

        static bool IsFemaleStyle(KhmerCharacterStyle style) =>
            style == KhmerCharacterStyle.YoungBride ||
            style == KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid ||
            style == KhmerCharacterStyle.GuestFemale2_LotusPinkCousin ||
            style == KhmerCharacterStyle.GuestFemale3_PeacockBobFriend ||
            style == KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama ||
            style == KhmerCharacterStyle.GuestFemale5_PurpleElderAunt;

        static Vector3 GetBodyBuildScale(KhmerCharacterStyle style) => style switch
        {
            KhmerCharacterStyle.YoungBride                     => new(0.93f, 0.96f, 0.93f), // Slender young Khmer bride
            KhmerCharacterStyle.RoyalGroom                     => new(1.03f, 1.04f, 1.03f), // Tall upright royal groom
            KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid => new(0.92f, 0.95f, 0.92f), // Slim young bridesmaid
            KhmerCharacterStyle.GuestFemale2_LotusPinkCousin   => new(0.97f, 0.99f, 0.97f), // Medium-tall cousin
            KhmerCharacterStyle.GuestFemale3_PeacockBobFriend  => new(0.94f, 0.92f, 0.94f), // Petite young friend
            KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama => new(1.05f, 0.96f, 1.05f), // Fuller warm aunt silhouette
            KhmerCharacterStyle.GuestFemale5_PurpleElderAunt   => new(1.02f, 0.93f, 1.02f), // Shorter elder aunt
            KhmerCharacterStyle.GuestMale1_ElderAcharWhite     => new(0.99f, 0.97f, 0.99f), // Dignified elder Achar
            KhmerCharacterStyle.GuestMale2_YoungFriendNavy     => new(0.99f, 1.05f, 0.99f), // Tall lean young friend
            KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama  => new(1.08f, 1.00f, 1.07f), // Broad sturdy uncle
            KhmerCharacterStyle.GuestMale4_YoungCousinOlive    => new(0.94f, 0.98f, 0.94f), // Slim younger cousin
            KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses  => new(1.04f, 0.96f, 1.04f), // Senior uncle
            _ => Vector3.one
        };

        // =========================================================================
        // DISTINCT 3D HAIRSTYLES, KHMER BRIDAL CHADA CROWN & SPECTACLES
        // =========================================================================
        static void BuildHeadStyle(Transform charRoot, Transform headBone, KhmerCharacterStyle style, List<Material> tempMats)
        {
            if (!headBone) return;
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(headBone, false);
            group.transform.position = headBone.position;
            group.transform.rotation = charRoot.rotation;

            var jetHair    = MakeColorMat(new Color(0.025f, 0.022f, 0.020f), 0.42f, 0.04f, tempMats);
            var darkBrown  = MakeColorMat(new Color(0.065f, 0.045f, 0.035f), 0.36f, 0.02f, tempMats);
            var silverHair = MakeColorMat(new Color(0.42f, 0.41f, 0.40f), 0.25f, 0.02f, tempMats);
            var goldMat    = MakeColorMat(new Color(0.96f, 0.80f, 0.24f), 0.88f, 0.85f, tempMats);
            var jasmineMat = MakeColorMat(new Color(0.98f, 0.97f, 0.92f), 0.18f, 0.0f, tempMats);
            var frameMat   = MakeColorMat(new Color(0.08f, 0.06f, 0.05f), 0.65f, 0.5f, tempMats);

            switch (style)
            {
                case KhmerCharacterStyle.YoungBride:
                    // Sleek high Khmer bridal chignon + long cascading jet-black hair + iconic Golden Chada Crown & Jasmine Garland!
                    AddPart(group.transform, "BridalCrownCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.175f, 0.205f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "BridalHighBun", new Vector3(0f, 0.185f, -0.045f), new Vector3(0.115f, 0.115f, 0.115f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "BridalLongCascadingHair", new Vector3(0f, -0.10f, -0.105f), new Vector3(0.175f, 0.34f, 0.075f), jetHair, PrimitiveType.Capsule);
                    // Multi-tier Royal Khmer Golden Chada Diadem & Spire
                    AddPart(group.transform, "ChadaDiadem", new Vector3(0f, 0.145f, 0.025f), new Vector3(0.19f, 0.042f, 0.19f), goldMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "ChadaTier2", new Vector3(0f, 0.205f, 0.005f), new Vector3(0.11f, 0.038f, 0.11f), goldMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "ChadaSpire", new Vector3(0f, 0.285f, -0.005f), new Vector3(0.045f, 0.115f, 0.045f), goldMat, PrimitiveType.Capsule);
                    AddPart(group.transform, "JasmineGarland", new Vector3(0f, 0.168f, -0.045f), new Vector3(0.145f, 0.032f, 0.145f), jasmineMat, PrimitiveType.Cylinder);
                    // Gold dangling Khmer bridal earrings
                    AddPart(group.transform, "EarringL", new Vector3(-0.088f, -0.005f, 0.005f), new Vector3(0.018f, 0.042f, 0.018f), goldMat, PrimitiveType.Capsule);
                    AddPart(group.transform, "EarringR", new Vector3(0.088f, -0.005f, 0.005f), new Vector3(0.018f, 0.042f, 0.018f), goldMat, PrimitiveType.Capsule);
                    break;

                case KhmerCharacterStyle.RoyalGroom:
                    // Neat sculpted royal groom jet-black parted hair
                    AddPart(group.transform, "GroomHairTop", new Vector3(0f, 0.105f, -0.005f), new Vector3(0.185f, 0.115f, 0.205f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "GroomHairSweep", new Vector3(0.02f, 0.135f, 0.045f), new Vector3(0.135f, 0.055f, 0.11f), jetHair, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid:
                    // LONG FLOWING LOOSE BLACK HAIR down her back + golden hairpin (completely different from Mother's bun!)
                    AddPart(group.transform, "LongHairTop", new Vector3(0f, 0.08f, -0.01f), new Vector3(0.195f, 0.175f, 0.205f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "LongHairBack", new Vector3(0f, -0.11f, -0.105f), new Vector3(0.205f, 0.38f, 0.085f), jetHair, PrimitiveType.Capsule);
                    AddPart(group.transform, "LongHairSideL", new Vector3(-0.095f, -0.06f, -0.02f), new Vector3(0.055f, 0.24f, 0.075f), jetHair, PrimitiveType.Capsule);
                    AddPart(group.transform, "LongHairSideR", new Vector3(0.095f, -0.06f, -0.02f), new Vector3(0.055f, 0.24f, 0.075f), jetHair, PrimitiveType.Capsule);
                    AddPart(group.transform, "GoldHairPin", new Vector3(0.075f, 0.125f, 0.02f), new Vector3(0.05f, 0.018f, 0.025f), goldMat, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.GuestFemale2_LotusPinkCousin:
                    // HIGH SIDE-PINNED FLORAL BUN with bright white jasmine blossoms!
                    AddPart(group.transform, "CousinHairCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.17f, 0.20f), darkBrown, PrimitiveType.Sphere);
                    AddPart(group.transform, "HighSideBun", new Vector3(0.045f, 0.185f, -0.055f), new Vector3(0.125f, 0.115f, 0.115f), darkBrown, PrimitiveType.Sphere);
                    AddPart(group.transform, "JasmineFlower1", new Vector3(0.095f, 0.17f, -0.025f), new Vector3(0.048f, 0.048f, 0.048f), jasmineMat, PrimitiveType.Sphere);
                    AddPart(group.transform, "JasmineFlower2", new Vector3(0.085f, 0.135f, -0.045f), new Vector3(0.038f, 0.038f, 0.038f), jasmineMat, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.GuestFemale3_PeacockBobFriend:
                    // MODERN CHIN-LENGTH SLEEK BOB HAIRCUT (clearly youthful friend silhouette!)
                    AddPart(group.transform, "BobCap", new Vector3(0f, 0.085f, -0.015f), new Vector3(0.205f, 0.175f, 0.21f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "BobLeft", new Vector3(-0.098f, -0.02f, -0.015f), new Vector3(0.062f, 0.165f, 0.11f), jetHair, PrimitiveType.Capsule);
                    AddPart(group.transform, "BobRight", new Vector3(0.098f, -0.02f, -0.015f), new Vector3(0.062f, 0.165f, 0.11f), jetHair, PrimitiveType.Capsule);
                    AddPart(group.transform, "BobBack", new Vector3(0f, -0.015f, -0.105f), new Vector3(0.195f, 0.165f, 0.075f), jetHair, PrimitiveType.Capsule);
                    break;

                case KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama:
                    // TALL TRADITIONAL KHMER TOP-CHIGNON with gold comb
                    AddPart(group.transform, "AuntCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.17f, 0.20f), darkBrown, PrimitiveType.Sphere);
                    AddPart(group.transform, "AuntTopKnot", new Vector3(0f, 0.195f, -0.045f), new Vector3(0.11f, 0.12f, 0.105f), darkBrown, PrimitiveType.Sphere);
                    AddPart(group.transform, "GoldHairComb", new Vector3(0f, 0.165f, 0.005f), new Vector3(0.085f, 0.022f, 0.02f), goldMat, PrimitiveType.Cube);
                    break;

                case KhmerCharacterStyle.GuestFemale5_PurpleElderAunt:
                    // SHORT SILVER-GREY ELDER KHMER HAIR + CLASSIC ROUND SPECTACLES!
                    AddPart(group.transform, "ElderShortHair", new Vector3(0f, 0.088f, -0.015f), new Vector3(0.195f, 0.165f, 0.205f), silverHair, PrimitiveType.Sphere);
                    AddSpectacles(group.transform, frameMat);
                    break;

                case KhmerCharacterStyle.GuestMale1_ElderAcharWhite:
                    // Neat close-cropped silver-grey elder Achar hair
                    AddPart(group.transform, "AcharHair", new Vector3(0f, 0.095f, -0.01f), new Vector3(0.185f, 0.115f, 0.198f), silverHair, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.GuestMale2_YoungFriendNavy:
                    // Taller styled swept-up modern young man hair
                    AddPart(group.transform, "YoungHairBase", new Vector3(0f, 0.108f, -0.005f), new Vector3(0.185f, 0.12f, 0.205f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "YoungHairQuiff", new Vector3(0f, 0.155f, 0.055f), new Vector3(0.125f, 0.065f, 0.11f), jetHair, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses:
                    // Salt-and-pepper uncle hair + classic round glasses!
                    AddPart(group.transform, "SeniorHair", new Vector3(0f, 0.095f, -0.01f), new Vector3(0.185f, 0.115f, 0.20f), silverHair, PrimitiveType.Sphere);
                    AddSpectacles(group.transform, frameMat);
                    break;
            }
        }

        static void AddSpectacles(Transform headGroup, Material frameMat)
        {
            // Left & right thin glasses rims + bridge resting cleanly on nose bridge
            var lRim = AddPart(headGroup, "GlassRimL", new Vector3(-0.036f, 0.026f, 0.108f), new Vector3(0.038f, 0.008f, 0.038f), frameMat, PrimitiveType.Cylinder);
            lRim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rRim = AddPart(headGroup, "GlassRimR", new Vector3(0.036f, 0.026f, 0.108f), new Vector3(0.038f, 0.008f, 0.038f), frameMat, PrimitiveType.Cylinder);
            rRim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(headGroup, "GlassBridge", new Vector3(0f, 0.028f, 0.110f), new Vector3(0.032f, 0.007f, 0.007f), frameMat, PrimitiveType.Cube);
        }

        // =========================================================================
        // DISTINCT 3D KHMER GARMENTS: ROYAL SBAI, KRAMA SCARVES, JEWELRY & BANGLES
        // =========================================================================
        static void BuildBodyAccessories(Transform charRoot, Transform chestBone, Transform lFore, Transform rFore, KhmerCharacterStyle style, List<Material> tempMats)
        {
            if (!chestBone) return;
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(chestBone, false);
            group.transform.position = chestBone.position;
            group.transform.rotation = charRoot.rotation;

            var goldMat      = MakeColorMat(new Color(0.95f, 0.79f, 0.26f), 0.85f, 0.80f, tempMats);
            var goldSbaiMat  = MakeColorMat(new Color(0.96f, 0.82f, 0.34f), 0.62f, 0.38f, tempMats);
            var crimsonMat   = MakeColorMat(new Color(0.70f, 0.12f, 0.16f), 0.50f, 0.15f, tempMats);
            var pinkSbaiMat  = MakeColorMat(new Color(0.92f, 0.48f, 0.62f), 0.45f, 0.12f, tempMats);
            var pearlMat     = MakeColorMat(new Color(0.97f, 0.96f, 0.93f), 0.82f, 0.2f, tempMats);
            var kramaRedMat  = MakeColorMat(new Color(0.76f, 0.18f, 0.18f), 0.15f, 0.0f, tempMats);
            var kramaBlueMat = MakeColorMat(new Color(0.18f, 0.34f, 0.62f), 0.15f, 0.0f, tempMats);

            switch (style)
            {
                case KhmerCharacterStyle.YoungBride:
                    // Shimmering Royal Gold Diagonal Sbai Sash + Ornate Khmer Gold Collar (Srang Kor) + Crimson-Gold Waist Belt!
                    var bSash = AddPart(group.transform, "BridalGoldSbai", new Vector3(-0.015f, 0.03f, 0.015f), new Vector3(0.145f, 0.43f, 0.225f), goldSbaiMat, PrimitiveType.Cube);
                    bSash.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    AddPart(group.transform, "BridalGoldCollar", new Vector3(0f, 0.155f, 0.02f), new Vector3(0.24f, 0.034f, 0.22f), goldMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "BridalWaistBelt", new Vector3(0f, -0.225f, 0.0f), new Vector3(0.305f, 0.048f, 0.245f), crimsonMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "BridalBeltBuckle", new Vector3(0f, -0.225f, 0.125f), new Vector3(0.068f, 0.055f, 0.025f), goldMat, PrimitiveType.Sphere);
                    // Gold bangles on wrists
                    AddWristBangle(lFore, goldMat);
                    AddWristBangle(rFore, goldMat);
                    break;

                case KhmerCharacterStyle.RoyalGroom:
                    // Diagonal Royal Crimson-Gold Ceremonial Groom Sash + Gold Royal Chest Brooch + Gold Belt Buckle!
                    var gSash = AddPart(group.transform, "GroomRoyalSash", new Vector3(0.01f, 0.02f, 0.015f), new Vector3(0.115f, 0.48f, 0.255f), goldSbaiMat, PrimitiveType.Cube);
                    gSash.localRotation = Quaternion.Euler(0f, 0f, -26f);
                    AddPart(group.transform, "GroomGoldMedallion", new Vector3(-0.085f, 0.105f, 0.135f), new Vector3(0.055f, 0.055f, 0.018f), goldMat, PrimitiveType.Sphere);
                    AddPart(group.transform, "GroomWaistBelt", new Vector3(0f, -0.23f, 0.0f), new Vector3(0.345f, 0.046f, 0.265f), crimsonMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "GroomBeltBuckle", new Vector3(0f, -0.23f, 0.135f), new Vector3(0.072f, 0.052f, 0.024f), goldMat, PrimitiveType.Cube);
                    break;

                case KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid:
                    AddPart(group.transform, "BridesmaidGoldNecklace", new Vector3(0f, 0.155f, 0.02f), new Vector3(0.21f, 0.022f, 0.20f), goldMat, PrimitiveType.Cylinder);
                    AddWristBangle(rFore, goldMat);
                    break;

                case KhmerCharacterStyle.GuestFemale2_LotusPinkCousin:
                    // Flowing Lotus-Pink Sbai Shoulder Sash!
                    var pSash = AddPart(group.transform, "LotusSbaiSash", new Vector3(-0.015f, 0.03f, 0.012f), new Vector3(0.125f, 0.42f, 0.22f), pinkSbaiMat, PrimitiveType.Cube);
                    pSash.localRotation = Quaternion.Euler(0f, 0f, 22f);
                    break;

                case KhmerCharacterStyle.GuestFemale3_PeacockBobFriend:
                    AddPart(group.transform, "SilverChoker", new Vector3(0f, 0.16f, 0.018f), new Vector3(0.185f, 0.02f, 0.185f), pearlMat, PrimitiveType.Cylinder);
                    break;

                case KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama:
                    // Classic Cambodian Red Krama Shawl draped warmly over left shoulder!
                    var auntKrama = AddPart(group.transform, "AuntKramaShawl", new Vector3(-0.105f, 0.04f, 0.018f), new Vector3(0.085f, 0.40f, 0.235f), kramaRedMat, PrimitiveType.Cube);
                    auntKrama.localRotation = Quaternion.Euler(0f, 0f, 8f);
                    break;

                case KhmerCharacterStyle.GuestFemale5_PurpleElderAunt:
                    // Classic White Pearl Necklace for Elder Aunt!
                    AddPart(group.transform, "PearlNecklace", new Vector3(0f, 0.145f, 0.025f), new Vector3(0.22f, 0.026f, 0.21f), pearlMat, PrimitiveType.Cylinder);
                    break;

                case KhmerCharacterStyle.GuestMale1_ElderAcharWhite:
                    // Ceremonial Red Krama draped across Achar's white jacket shoulder!
                    var acharKrama = AddPart(group.transform, "AcharRedKrama", new Vector3(0.115f, 0.04f, 0.02f), new Vector3(0.088f, 0.44f, 0.265f), kramaRedMat, PrimitiveType.Cube);
                    acharKrama.localRotation = Quaternion.Euler(0f, 0f, -7f);
                    break;

                case KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama:
                    // Classic Blue Cambodian Krama draped over Uncle's shoulder!
                    var blueKrama = AddPart(group.transform, "UncleBlueKrama", new Vector3(-0.115f, 0.04f, 0.02f), new Vector3(0.085f, 0.42f, 0.26f), kramaBlueMat, PrimitiveType.Cube);
                    blueKrama.localRotation = Quaternion.Euler(0f, 0f, 7f);
                    break;

                case KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses:
                    // Classic Red Krama neatly folded around collar/shoulder!
                    var senKrama = AddPart(group.transform, "SeniorRedKrama", new Vector3(0.11f, 0.04f, 0.02f), new Vector3(0.082f, 0.40f, 0.255f), kramaRedMat, PrimitiveType.Cube);
                    senKrama.localRotation = Quaternion.Euler(0f, 0f, -6f);
                    break;
            }
        }

        static void AddWristBangle(Transform forearmBone, Material goldMat)
        {
            if (!forearmBone) return;
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(forearmBone, false);
            group.transform.localPosition = new Vector3(0.19f, 0f, 0f);
            var b = AddPart(group.transform, "GoldBangle", Vector3.zero, new Vector3(0.024f, 0.068f, 0.068f), goldMat, PrimitiveType.Cylinder);
            b.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        static Transform AddPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr && mat) mr.sharedMaterial = mat;
            return go.transform;
        }

        static Material MakeTexMat(Texture2D tex, float smoothness, float metallic, List<Material> track)
        {
            var mat = new Material(Shader.Find("Standard")) { mainTexture = tex, color = Color.white };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            track?.Add(mat);
            return mat;
        }

        static Material MakeColorMat(Color col, float smoothness, float metallic, List<Material> track)
        {
            var mat = new Material(Shader.Find("Standard")) { color = col };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            track?.Add(mat);
            return mat;
        }

        static Transform FindDeep(Transform root, string targetName)
        {
            if (!root) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }
    }
}
