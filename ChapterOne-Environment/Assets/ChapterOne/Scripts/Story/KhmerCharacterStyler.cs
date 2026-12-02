using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum KhmerCharacterStyle
    {
        YoungBride,
        RoyalGroom,
        SubGroom,
        ChildJerngPeanBoy,
        ChildJerngPeanGirl,
        PkaBearerFemale,
        PkaBearerMale,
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
        static readonly Dictionary<string, Material> SharedMatCache = new();
        static Shader cachedClothShader;

        // 24 distinct authentic Cambodian female silk blouse colors
        static readonly Color[] FemaleTopPalette =
        {
            new(0.14f, 0.56f, 0.36f), // Emerald silk
            new(0.88f, 0.44f, 0.56f), // Lotus pink
            new(0.16f, 0.50f, 0.58f), // Peacock teal
            new(0.90f, 0.64f, 0.20f), // Marigold saffron
            new(0.48f, 0.24f, 0.56f), // Royal purple
            new(0.84f, 0.36f, 0.32f), // Warm coral-red
            new(0.92f, 0.86f, 0.68f), // Champagne ivory
            new(0.24f, 0.42f, 0.72f), // Sapphire silk
            new(0.68f, 0.18f, 0.28f), // Ruby crimson
            new(0.64f, 0.46f, 0.74f), // Orchid lilac
            new(0.26f, 0.62f, 0.52f), // Jade mint
            new(0.86f, 0.54f, 0.36f), // Apricot silk
            new(0.74f, 0.30f, 0.48f), // Berry rose
            new(0.36f, 0.58f, 0.78f), // Sky cerulean
            new(0.82f, 0.70f, 0.34f), // Honey gold
            new(0.54f, 0.16f, 0.24f), // Deep burgundy
            new(0.78f, 0.42f, 0.34f), // Terracotta silk
            new(0.92f, 0.66f, 0.68f), // Blush rose
            new(0.16f, 0.44f, 0.38f), // Forest jade
            new(0.76f, 0.24f, 0.54f), // Royal magenta
            new(0.84f, 0.56f, 0.24f), // Warm amber
            new(0.42f, 0.46f, 0.68f), // Periwinkle silk
            new(0.34f, 0.64f, 0.38f), // Leaf green silk
            new(0.66f, 0.28f, 0.36f), // Rosewood silk
        };

        // 20 distinct Khmer Sampot Hol woven silk skirt colors
        static readonly Color[] FemaleBottomPalette =
        {
            new(0.48f, 0.12f, 0.18f), // Deep crimson Hol
            new(0.12f, 0.36f, 0.24f), // Forest emerald Hol
            new(0.34f, 0.16f, 0.42f), // Royal plum Hol
            new(0.58f, 0.36f, 0.12f), // Antique bronze Hol
            new(0.14f, 0.26f, 0.46f), // Indigo sapphire Hol
            new(0.62f, 0.18f, 0.32f), // Magenta-ruby Hol
            new(0.12f, 0.34f, 0.38f), // Deep peacock Hol
            new(0.52f, 0.24f, 0.14f), // Rust-copper Hol
            new(0.24f, 0.18f, 0.36f), // Midnight violet Hol
            new(0.42f, 0.34f, 0.14f), // Olive-gold Hol
            new(0.56f, 0.14f, 0.22f), // Wine maroon Hol
            new(0.18f, 0.40f, 0.34f), // Deep jade Hol
            new(0.46f, 0.22f, 0.36f), // Mulberry silk Hol
            new(0.30f, 0.22f, 0.16f), // Espresso-gold Hol
            new(0.18f, 0.30f, 0.50f), // Cobalt Hol
            new(0.64f, 0.30f, 0.18f), // Burnt sienna Hol
            new(0.36f, 0.14f, 0.28f), // Aubergine Hol
            new(0.22f, 0.38f, 0.20f), // Moss-emerald Hol
            new(0.50f, 0.28f, 0.24f), // Rosewood Hol
            new(0.26f, 0.26f, 0.42f), // Slate-indigo Hol
        };

        // 24 distinct Cambodian male formal silk shirt / Khmer Av Thom jacket colors
        static readonly Color[] MaleTopPalette =
        {
            new(0.92f, 0.90f, 0.84f), // Crisp ivory
            new(0.20f, 0.30f, 0.50f), // Royal navy
            new(0.52f, 0.18f, 0.22f), // Deep burgundy
            new(0.36f, 0.46f, 0.32f), // Sage olive
            new(0.86f, 0.78f, 0.56f), // Champagne gold
            new(0.34f, 0.44f, 0.56f), // Slate blue
            new(0.76f, 0.70f, 0.62f), // Warm sandstone
            new(0.22f, 0.44f, 0.42f), // Deep teal
            new(0.72f, 0.80f, 0.88f), // Pale sky silk
            new(0.42f, 0.34f, 0.28f), // Warm espresso
            new(0.78f, 0.62f, 0.42f), // Honey bronze
            new(0.28f, 0.30f, 0.34f), // Formal charcoal
            new(0.64f, 0.72f, 0.62f), // Soft mint-sage
            new(0.46f, 0.26f, 0.40f), // Muted plum
            new(0.88f, 0.82f, 0.74f), // Warm oatmeal
            new(0.24f, 0.42f, 0.28f), // Forest green
            new(0.68f, 0.32f, 0.28f), // Terracotta red
            new(0.54f, 0.56f, 0.64f), // Steel pewter
            new(0.82f, 0.74f, 0.46f), // Pale gold silk
            new(0.30f, 0.24f, 0.44f), // Deep indigo
            new(0.78f, 0.68f, 0.72f), // Dusty mauve-grey
            new(0.48f, 0.42f, 0.28f), // Warm khaki-gold
            new(0.18f, 0.34f, 0.44f), // Petrol blue
            new(0.84f, 0.86f, 0.82f), // Pearl silver
        };

        // 16 distinct male formal trouser / Chong Kben colors
        static readonly Color[] MaleBottomPalette =
        {
            new(0.14f, 0.15f, 0.18f), // Charcoal black
            new(0.14f, 0.20f, 0.32f), // Dark navy
            new(0.28f, 0.22f, 0.18f), // Deep brown
            new(0.22f, 0.24f, 0.22f), // Dark olive-charcoal
            new(0.32f, 0.14f, 0.18f), // Maroon Chong Kben
            new(0.20f, 0.22f, 0.28f), // Slate grey-blue
            new(0.34f, 0.28f, 0.20f), // Khaki-bronze
            new(0.16f, 0.26f, 0.24f), // Deep pine
            new(0.24f, 0.18f, 0.28f), // Dark plum
            new(0.26f, 0.26f, 0.28f), // Graphite
            new(0.36f, 0.24f, 0.16f), // Chestnut silk
            new(0.16f, 0.24f, 0.36f), // Midnight blue
            new(0.22f, 0.20f, 0.18f), // Dark taupe
            new(0.28f, 0.16f, 0.22f), // Deep wine
            new(0.18f, 0.28f, 0.20f), // Forest charcoal
            new(0.30f, 0.30f, 0.32f), // Medium slate
        };

        // Complementary sash / Sbai accent colors
        static readonly Color[] SashAccentPalette =
        {
            new(0.95f, 0.80f, 0.30f), // Royal gold
            new(0.92f, 0.50f, 0.62f), // Lotus pink
            new(0.76f, 0.18f, 0.22f), // Crimson Krama
            new(0.20f, 0.42f, 0.68f), // Indigo Krama
            new(0.24f, 0.62f, 0.48f), // Emerald silk
            new(0.94f, 0.88f, 0.72f), // Champagne silk
            new(0.72f, 0.36f, 0.62f), // Orchid silk
            new(0.88f, 0.56f, 0.26f), // Saffron gold
        };

        public static void ClearMaterialCache()
        {
            SharedMatCache.Clear();
        }

        public static void ApplyStyle(GameObject characterRoot, KhmerCharacterStyle style, List<Material> tempMats = null, int uniqueVariantId = -1)
        {
            if (!characterRoot) return;

            // Remove any prior style accessories cleanly (zero duplicates!)
            var oldAccessories = new List<GameObject>();
            foreach (var tr in characterRoot.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name == AccessoriesGroupName) oldAccessories.Add(tr.gameObject);
            foreach (var go in oldAccessories) Object.Destroy(go);

            string texKey = GetTextureKey(style);
            bool isFemale = IsFemaleStyle(style);
            bool useCustomVariant = uniqueVariantId >= 0;

            // 1. Apply distinct body height & build proportions so silhouettes never look cloned!
            Vector3 baseScale = GetBodyBuildScale(style);
            if (useCustomVariant)
            {
                float hVar = 0.955f + ((uniqueVariantId * 37) % 11) * 0.0095f; // ~0.955 .. 1.050
                float wVar = 0.935f + ((uniqueVariantId * 53) % 13) * 0.0115f; // ~0.935 .. 1.073
                baseScale = new Vector3(baseScale.x * wVar, baseScale.y * hVar, baseScale.z * wVar);
            }
            characterRoot.transform.localScale = baseScale;

            // Compute per-NPC unique outfit colors & skin warmth when uniqueVariantId >= 0
            Color topCol = Color.white;
            Color botCol = Color.white;
            Color skinWarmth = Color.white;
            if (useCustomVariant)
            {
                if (isFemale)
                {
                    topCol = FemaleTopPalette[uniqueVariantId % FemaleTopPalette.Length];
                    botCol = FemaleBottomPalette[(uniqueVariantId * 7 + 3) % FemaleBottomPalette.Length];
                }
                else
                {
                    topCol = MaleTopPalette[uniqueVariantId % MaleTopPalette.Length];
                    botCol = MaleBottomPalette[(uniqueVariantId * 5 + 2) % MaleBottomPalette.Length];
                }
                float skinDelta = ((uniqueVariantId * 29) % 9 - 4) * 0.016f; // -6.4% .. +6.4%
                skinWarmth = new Color(1f + skinDelta * 1.1f, 1f + skinDelta * 0.95f, 1f + skinDelta * 0.78f, 1f);
            }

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
                        Material skirtMat = useCustomVariant
                            ? MakeVariedClothMat(sampotTex, clothMode: 2, topCol, botCol, skinWarmth, smoothness: 0.30f, metallic: 0.05f, tempMats)
                            : MakeTexMat(sampotTex, smoothness: style == KhmerCharacterStyle.YoungBride ? 0.42f : 0.28f, metallic: style == KhmerCharacterStyle.YoungBride ? 0.14f : 0.04f, tempMats);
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
                            float bodyGloss = (style == KhmerCharacterStyle.YoungBride || style == KhmerCharacterStyle.RoyalGroom) ? 0.34f : 0.24f;
                            newMats[0] = useCustomVariant
                                ? MakeVariedClothMat(bodyTex, clothMode: isFemale ? 0 : 1, topCol, botCol, skinWarmth, smoothness: bodyGloss, metallic: 0.04f, tempMats)
                                : MakeTexMat(bodyTex, smoothness: bodyGloss, metallic: 0.05f, tempMats);
                        }
                        if (headTex)
                        {
                            newMats[1] = MakeTexMat(headTex, smoothness: 0.16f, metallic: 0.0f, tempMats, tint: useCustomVariant ? skinWarmth : Color.white);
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

            if (useCustomVariant)
            {
                BuildVariedHeadStyle(characterRoot.transform, headBone, isFemale, uniqueVariantId, tempMats);
                BuildVariedBodyAccessories(characterRoot.transform, chestBone, lFore, rFore, isFemale, uniqueVariantId, tempMats);
            }
            else
            {
                BuildHeadStyle(characterRoot.transform, headBone, style, tempMats);
                BuildBodyAccessories(characterRoot.transform, chestBone, lFore, rFore, style, tempMats);
            }
        }

        static string GetTextureKey(KhmerCharacterStyle style) => style switch
        {
            KhmerCharacterStyle.YoungBride                     => "Bride",
            KhmerCharacterStyle.RoyalGroom                     => "Groom",
            KhmerCharacterStyle.SubGroom                       => "Groom",
            KhmerCharacterStyle.ChildJerngPeanBoy              => "GuestM4",
            KhmerCharacterStyle.ChildJerngPeanGirl             => "GuestF2",
            KhmerCharacterStyle.PkaBearerFemale                => "GuestF1",
            KhmerCharacterStyle.PkaBearerMale                  => "GuestM2",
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
            style == KhmerCharacterStyle.ChildJerngPeanGirl ||
            style == KhmerCharacterStyle.PkaBearerFemale ||
            style == KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid ||
            style == KhmerCharacterStyle.GuestFemale2_LotusPinkCousin ||
            style == KhmerCharacterStyle.GuestFemale3_PeacockBobFriend ||
            style == KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama ||
            style == KhmerCharacterStyle.GuestFemale5_PurpleElderAunt;

        static Vector3 GetBodyBuildScale(KhmerCharacterStyle style) => style switch
        {
            KhmerCharacterStyle.YoungBride                     => new(0.93f, 0.96f, 0.93f), // Slender young Khmer bride
            KhmerCharacterStyle.RoyalGroom                     => new(1.04f, 1.05f, 1.04f), // Tall upright royal groom
            KhmerCharacterStyle.SubGroom                       => new(0.98f, 0.99f, 0.98f), // Groomsman standing beside groom
            KhmerCharacterStyle.ChildJerngPeanBoy              => new(0.70f, 0.70f, 0.70f), // Young boy carrying Jerng Pean
            KhmerCharacterStyle.ChildJerngPeanGirl             => new(0.69f, 0.69f, 0.69f), // Young girl carrying Jerng Pean
            KhmerCharacterStyle.PkaBearerFemale                => new(0.94f, 0.96f, 0.94f), // Ceremonial Pka Sla bearer (female)
            KhmerCharacterStyle.PkaBearerMale                  => new(0.98f, 1.00f, 0.98f), // Ceremonial Pka Sla bearer (male)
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
                    // Sleek high Khmer bridal chignon + delicate Golden Chada Crown perched cleanly ABOVE the hairline (never covering face!)
                    AddPart(group.transform, "BridalCrownCap", new Vector3(0f, 0.095f, -0.018f), new Vector3(0.188f, 0.160f, 0.195f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "BridalHighBun",  new Vector3(0f, 0.182f, -0.052f), new Vector3(0.112f, 0.112f, 0.112f), jetHair, PrimitiveType.Sphere);
                    // Refined sculpted Royal Khmer Chada Tiara & slender tapered spire (well above eyebrows!)
                    AddPart(group.transform, "ChadaBand",   new Vector3(0f, 0.168f, -0.004f), new Vector3(0.160f, 0.018f, 0.165f), goldMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "ChadaTier2",  new Vector3(0f, 0.212f, -0.014f), new Vector3(0.092f, 0.026f, 0.092f), goldMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "ChadaSpire",  new Vector3(0f, 0.278f, -0.018f), new Vector3(0.032f, 0.088f, 0.032f), goldMat, PrimitiveType.Capsule);
                    AddPart(group.transform, "JasmineRing", new Vector3(0f, 0.166f, -0.052f), new Vector3(0.128f, 0.022f, 0.128f), jasmineMat, PrimitiveType.Cylinder);
                    // Delicate gold Khmer bridal earrings
                    AddPart(group.transform, "EarringL", new Vector3(-0.084f, -0.008f, 0.004f), new Vector3(0.012f, 0.030f, 0.012f), goldMat, PrimitiveType.Capsule);
                    AddPart(group.transform, "EarringR", new Vector3( 0.084f, -0.008f, 0.004f), new Vector3(0.012f, 0.030f, 0.012f), goldMat, PrimitiveType.Capsule);
                    break;

                case KhmerCharacterStyle.RoyalGroom:
                case KhmerCharacterStyle.SubGroom:
                case KhmerCharacterStyle.PkaBearerMale:
                case KhmerCharacterStyle.ChildJerngPeanBoy:
                    // Neat sculpted Khmer ceremonial jet-black parted hair
                    AddPart(group.transform, "GroomHairTop", new Vector3(0f, 0.105f, -0.005f), new Vector3(0.185f, 0.115f, 0.205f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "GroomHairSweep", new Vector3(0.02f, 0.135f, 0.045f), new Vector3(0.135f, 0.055f, 0.11f), jetHair, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.ChildJerngPeanGirl:
                case KhmerCharacterStyle.PkaBearerFemale:
                    // Festive traditional Khmer floral top-bun with white jasmine flowers
                    AddPart(group.transform, "AttendantHairCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.17f, 0.20f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "AttendantBun", new Vector3(0f, 0.188f, -0.045f), new Vector3(0.118f, 0.112f, 0.112f), jetHair, PrimitiveType.Sphere);
                    AddPart(group.transform, "JasmineCrown", new Vector3(0f, 0.172f, -0.045f), new Vector3(0.135f, 0.028f, 0.135f), jasmineMat, PrimitiveType.Cylinder);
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
                    // Clean, unobstructed upper chest (so Hero Antique Necklace & painted gold silk blouse shine without boxy cubes!)
                    AddPart(group.transform, "BridalWaistBelt", new Vector3(0f, -0.228f, 0.0f), new Vector3(0.285f, 0.030f, 0.225f), crimsonMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "BridalBeltBuckle", new Vector3(0f, -0.228f, 0.116f), new Vector3(0.048f, 0.036f, 0.016f), goldMat, PrimitiveType.Sphere);
                    AddWristBangle(lFore, goldMat);
                    AddWristBangle(rFore, goldMat);
                    break;

                case KhmerCharacterStyle.RoyalGroom:
                    // Sleek Royal Gold Chest Brooch + slender Crimson-Gold Waist Belt (clean silhouette, zero bulky boxes!)
                    AddPart(group.transform, "GroomGoldMedallion", new Vector3(-0.078f, 0.095f, 0.122f), new Vector3(0.042f, 0.042f, 0.014f), goldMat, PrimitiveType.Sphere);
                    AddPart(group.transform, "GroomWaistBelt", new Vector3(0f, -0.23f, 0.0f), new Vector3(0.325f, 0.032f, 0.245f), crimsonMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "GroomBeltBuckle", new Vector3(0f, -0.23f, 0.126f), new Vector3(0.056f, 0.038f, 0.016f), goldMat, PrimitiveType.Cube);
                    break;

                case KhmerCharacterStyle.SubGroom:
                    AddPart(group.transform, "SubGroomBelt", new Vector3(0f, -0.23f, 0.0f), new Vector3(0.320f, 0.028f, 0.240f), crimsonMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "SubGroomPin", new Vector3(-0.078f, 0.095f, 0.122f), new Vector3(0.030f, 0.030f, 0.012f), goldMat, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.ChildJerngPeanBoy:
                case KhmerCharacterStyle.ChildJerngPeanGirl:
                    AddPart(group.transform, "ChildWaistBelt", new Vector3(0f, -0.225f, 0.0f), new Vector3(0.285f, 0.028f, 0.225f), goldMat, PrimitiveType.Cylinder);
                    break;

                case KhmerCharacterStyle.PkaBearerFemale:
                    AddWristBangle(lFore, goldMat);
                    AddWristBangle(rFore, goldMat);
                    break;

                case KhmerCharacterStyle.PkaBearerMale:
                    AddPart(group.transform, "PkaBearerPin", new Vector3(-0.078f, 0.095f, 0.122f), new Vector3(0.030f, 0.030f, 0.012f), goldMat, PrimitiveType.Sphere);
                    break;

                default:
                    AddWristBangle(rFore, goldMat);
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

        static Material MakeVariedClothMat(Texture2D tex, int clothMode, Color topCol, Color botCol, Color skinTone, float smoothness, float metallic, List<Material> track)
        {
            if (!cachedClothShader)
                cachedClothShader = Resources.Load<Shader>("Shaders/KhmerCharacterCloth") ?? Shader.Find("ThatNight/KhmerCharacterCloth");

            string key = $"VC:{(tex ? tex.name : "null")}:{clothMode}:{topCol.r:F2},{topCol.g:F2},{topCol.b:F2}:{botCol.r:F2},{botCol.g:F2},{botCol.b:F2}:{skinTone.r:F2}";
            if (SharedMatCache.TryGetValue(key, out var cached) && cached) return cached;

            var mat = new Material(cachedClothShader ? cachedClothShader : Shader.Find("Standard"))
            {
                mainTexture = tex,
                color = Color.white
            };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (cachedClothShader)
            {
                mat.SetFloat("_ClothMode", clothMode);
                mat.SetFloat("_ClothBlend", 0.94f);
                mat.SetColor("_TopColor", topCol);
                mat.SetColor("_BottomColor", botCol);
                mat.SetColor("_SkinTone", skinTone);
            }
            mat.enableInstancing = true;
            SharedMatCache[key] = mat;
            track?.Add(mat);
            return mat;
        }

        static void BuildVariedHeadStyle(Transform charRoot, Transform headBone, bool isFemale, int variantId, List<Material> tempMats)
        {
            if (!headBone) return;
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(headBone, false);
            group.transform.position = headBone.position;
            group.transform.rotation = charRoot.rotation;

            var jetHair    = MakeColorMat(new Color(0.025f, 0.022f, 0.020f), 0.42f, 0.04f, tempMats);
            var darkBrown  = MakeColorMat(new Color(0.075f, 0.050f, 0.036f), 0.36f, 0.02f, tempMats);
            var warmChest  = MakeColorMat(new Color(0.125f, 0.078f, 0.052f), 0.34f, 0.02f, tempMats);
            var silverHair = MakeColorMat(new Color(0.42f, 0.41f, 0.40f), 0.25f, 0.02f, tempMats);
            var goldMat    = MakeColorMat(new Color(0.96f, 0.80f, 0.24f), 0.88f, 0.85f, tempMats);
            var jasmineMat = MakeColorMat(new Color(0.98f, 0.97f, 0.92f), 0.18f, 0.0f, tempMats);
            var frameMat   = MakeColorMat(new Color(0.08f, 0.06f, 0.05f), 0.65f, 0.5f, tempMats);

            bool isElder = (variantId % 7 == 5);
            Material hairMat = isElder
                ? silverHair
                : ((variantId % 3) switch { 0 => jetHair, 1 => darkBrown, _ => warmChest });

            if (isFemale)
            {
                int hairStyle = (variantId * 3 + 1) % 6;
                switch (hairStyle)
                {
                    case 0: // Long flowing loose hair + gold hairpin
                        AddPart(group.transform, "VarLongTop", new Vector3(0f, 0.08f, -0.01f), new Vector3(0.195f, 0.175f, 0.205f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarLongBack", new Vector3(0f, -0.11f, -0.105f), new Vector3(0.205f, 0.38f, 0.085f), hairMat, PrimitiveType.Capsule);
                        AddPart(group.transform, "VarLongSideL", new Vector3(-0.095f, -0.06f, -0.02f), new Vector3(0.055f, 0.24f, 0.075f), hairMat, PrimitiveType.Capsule);
                        AddPart(group.transform, "VarLongSideR", new Vector3(0.095f, -0.06f, -0.02f), new Vector3(0.055f, 0.24f, 0.075f), hairMat, PrimitiveType.Capsule);
                        AddPart(group.transform, "VarGoldPin", new Vector3(0.075f, 0.125f, 0.02f), new Vector3(0.05f, 0.018f, 0.025f), goldMat, PrimitiveType.Sphere);
                        break;
                    case 1: // High side-pinned floral bun with jasmine
                        AddPart(group.transform, "VarSideCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.17f, 0.20f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarSideBun", new Vector3(0.048f, 0.185f, -0.055f), new Vector3(0.125f, 0.115f, 0.115f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarJas1", new Vector3(0.095f, 0.17f, -0.025f), new Vector3(0.048f, 0.048f, 0.048f), jasmineMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarJas2", new Vector3(0.085f, 0.135f, -0.045f), new Vector3(0.038f, 0.038f, 0.038f), jasmineMat, PrimitiveType.Sphere);
                        break;
                    case 2: // Sleek modern chin-length bob
                        AddPart(group.transform, "VarBobCap", new Vector3(0f, 0.085f, -0.015f), new Vector3(0.205f, 0.175f, 0.21f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarBobL", new Vector3(-0.098f, -0.02f, -0.015f), new Vector3(0.062f, 0.165f, 0.11f), hairMat, PrimitiveType.Capsule);
                        AddPart(group.transform, "VarBobR", new Vector3(0.098f, -0.02f, -0.015f), new Vector3(0.062f, 0.165f, 0.11f), hairMat, PrimitiveType.Capsule);
                        AddPart(group.transform, "VarBobBack", new Vector3(0f, -0.015f, -0.105f), new Vector3(0.195f, 0.165f, 0.075f), hairMat, PrimitiveType.Capsule);
                        break;
                    case 3: // Tall traditional Khmer top-chignon with gold comb
                        AddPart(group.transform, "VarChigCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.17f, 0.20f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarChigTop", new Vector3(0f, 0.195f, -0.045f), new Vector3(0.115f, 0.125f, 0.105f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarGoldComb", new Vector3(0f, 0.165f, 0.008f), new Vector3(0.088f, 0.024f, 0.022f), goldMat, PrimitiveType.Cube);
                        break;
                    case 4: // Low classic Khmer chignon at nape + jasmine ring
                        AddPart(group.transform, "VarLowCap", new Vector3(0f, 0.085f, -0.01f), new Vector3(0.195f, 0.17f, 0.20f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarLowBun", new Vector3(0f, 0.025f, -0.125f), new Vector3(0.12f, 0.105f, 0.105f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarLowJas", new Vector3(0f, 0.055f, -0.115f), new Vector3(0.128f, 0.024f, 0.08f), jasmineMat, PrimitiveType.Cylinder);
                        break;
                    default: // Short neat Khmer aunt / elder cut
                        AddPart(group.transform, "VarShortCap", new Vector3(0f, 0.088f, -0.015f), new Vector3(0.195f, 0.165f, 0.205f), hairMat, PrimitiveType.Sphere);
                        break;
                }
            }
            else
            {
                int hairStyle = (variantId * 3 + 2) % 5;
                switch (hairStyle)
                {
                    case 0: // Sculpted side-part formal hair
                        AddPart(group.transform, "VarMalePart", new Vector3(0f, 0.105f, -0.005f), new Vector3(0.185f, 0.115f, 0.205f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarMaleSweep", new Vector3(0.022f, 0.135f, 0.045f), new Vector3(0.135f, 0.055f, 0.11f), hairMat, PrimitiveType.Sphere);
                        break;
                    case 1: // Modern taller swept-up quiff
                        AddPart(group.transform, "VarQuiffBase", new Vector3(0f, 0.108f, -0.005f), new Vector3(0.185f, 0.12f, 0.205f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarQuiffTop", new Vector3(0f, 0.156f, 0.055f), new Vector3(0.128f, 0.068f, 0.112f), hairMat, PrimitiveType.Sphere);
                        break;
                    case 2: // Close-cropped neat formal cut
                        AddPart(group.transform, "VarCrop", new Vector3(0f, 0.094f, -0.01f), new Vector3(0.184f, 0.110f, 0.196f), hairMat, PrimitiveType.Sphere);
                        break;
                    case 3: // Opposite left-part wave
                        AddPart(group.transform, "VarLeftPart", new Vector3(0f, 0.104f, -0.005f), new Vector3(0.188f, 0.118f, 0.206f), hairMat, PrimitiveType.Sphere);
                        AddPart(group.transform, "VarLeftWave", new Vector3(-0.026f, 0.138f, 0.042f), new Vector3(0.132f, 0.058f, 0.112f), hairMat, PrimitiveType.Sphere);
                        break;
                    default: // Fuller classic combed-back hair
                        AddPart(group.transform, "VarCombBack", new Vector3(0f, 0.106f, -0.015f), new Vector3(0.194f, 0.126f, 0.214f), hairMat, PrimitiveType.Sphere);
                        break;
                }
            }

            if (isElder || variantId % 9 == 4)
                AddSpectacles(group.transform, frameMat);
        }

        static void BuildVariedBodyAccessories(Transform charRoot, Transform chestBone, Transform lFore, Transform rFore, bool isFemale, int variantId, List<Material> tempMats)
        {
            if (!chestBone) return;
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(chestBone, false);
            group.transform.position = chestBone.position;
            group.transform.rotation = charRoot.rotation;

            var goldMat   = MakeColorMat(new Color(0.95f, 0.79f, 0.26f), 0.85f, 0.80f, tempMats);
            var pearlMat  = MakeColorMat(new Color(0.97f, 0.96f, 0.93f), 0.82f, 0.20f, tempMats);
            var accentCol = SashAccentPalette[(variantId * 3 + 1) % SashAccentPalette.Length];
            var accentMat = MakeColorMat(accentCol, 0.42f, 0.12f, tempMats);

            // Refined, body-hugging Khmer jewelry & waist belts (zero chunky shoulder bricks!)
            if (isFemale)
            {
                int acc = variantId % 4;
                if (acc == 0 || acc == 2)
                {
                    AddPart(group.transform, "VarBelt", new Vector3(0f, -0.225f, 0f), new Vector3(0.285f, 0.026f, 0.225f), accentMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "VarBuckle", new Vector3(0f, -0.225f, 0.115f), new Vector3(0.036f, 0.028f, 0.014f), goldMat, PrimitiveType.Sphere);
                }
                if (acc == 1 || acc == 3)
                {
                    // Delicate 9-bead pearl or gold necklace resting cleanly below collarbone
                    Material beadMat = acc == 1 ? pearlMat : goldMat;
                    for (int b = 0; b < 9; b++)
                    {
                        float a = Mathf.Lerp(-55f, 55f, b / 8f) * Mathf.Deg2Rad;
                        AddPart(group.transform, $"Bead_{b}", new Vector3(Mathf.Sin(a) * 0.082f, 0.115f - Mathf.Cos(a) * 0.042f, 0.052f + Mathf.Cos(a) * 0.056f), Vector3.one * 0.012f, beadMat, PrimitiveType.Sphere);
                    }
                }
                if (acc % 2 == 0) AddWristBangle(rFore, goldMat);
                if (acc == 2) AddWristBangle(lFore, goldMat);
            }
            else
            {
                int acc = variantId % 3;
                if (acc == 0)
                {
                    AddPart(group.transform, "VarMaleBelt", new Vector3(0f, -0.23f, 0f), new Vector3(0.322f, 0.028f, 0.242f), accentMat, PrimitiveType.Cylinder);
                    AddPart(group.transform, "VarMaleBuckle", new Vector3(0f, -0.23f, 0.124f), new Vector3(0.048f, 0.032f, 0.014f), goldMat, PrimitiveType.Cube);
                }
                else if (acc == 1)
                {
                    AddPart(group.transform, "VarMalePin", new Vector3(-0.078f, 0.095f, 0.122f), new Vector3(0.032f, 0.032f, 0.012f), goldMat, PrimitiveType.Sphere);
                }
            }
        }

        static Material MakeTexMat(Texture2D tex, float smoothness, float metallic, List<Material> track, Color? tint = null)
        {
            Color c = tint ?? Color.white;
            string key = $"T:{(tex ? tex.name : "null")}:{smoothness:F2}:{metallic:F2}:{c.r:F2},{c.g:F2},{c.b:F2}";
            if (SharedMatCache.TryGetValue(key, out var cached) && cached) return cached;
            var mat = new Material(Shader.Find("Standard")) { mainTexture = tex, color = c };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            SharedMatCache[key] = mat;
            track?.Add(mat);
            return mat;
        }

        static Material MakeColorMat(Color col, float smoothness, float metallic, List<Material> track)
        {
            string key = $"C:{col.r:F3},{col.g:F3},{col.b:F3}:{smoothness:F2}:{metallic:F2}";
            if (SharedMatCache.TryGetValue(key, out var cached) && cached) return cached;
            var mat = new Material(Shader.Find("Standard")) { color = col };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            SharedMatCache[key] = mat;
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
