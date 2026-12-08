using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum CeremonyAttirePreset
    {
        MorningProcession_GoldMaroon,
        RingExchange_SilverBlue,
        MonkAndAncestor_WhiteTurquoise,
        HairCutting_PeachGold,
        AfternoonRoyal_BurgundyGold
    }

    public enum KhmerCharacterStyle
    {
        YoungBride,
        RoyalGroom,
        SubBride,
        SubGroom,
        BuddhistMonk,
        AcharMaster,
        ElderSuitUncle,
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
            KhmerRoyalGarmentBuilder.ClearCachedMeshes();
        }

        public static void ApplyStyle(GameObject characterRoot, KhmerCharacterStyle style, List<Material> tempMats = null, int uniqueVariantId = -1)
        {
            if (!characterRoot) return;

            // Remove any prior style accessories & skinned royal garments cleanly (zero duplicates or leaked coats on clones!)
            var oldAccessories = new List<GameObject>();
            foreach (var tr in characterRoot.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name == AccessoriesGroupName) oldAccessories.Add(tr.gameObject);
            foreach (var go in oldAccessories) Object.Destroy(go);
            KhmerRoyalGarmentBuilder.RemoveExistingGarments(characterRoot.transform);

            string texKey = GetTextureKey(style);
            bool isFemale = IsFemaleStyle(style);
            // Keep Royal Couple, matching SubBride/SubGroom, Monks, Achar, and ElderSuitUncle locked to their curated palettes!
            bool preserveCuratedPalette = style == KhmerCharacterStyle.YoungBride || style == KhmerCharacterStyle.RoyalGroom
                                       || style == KhmerCharacterStyle.SubBride   || style == KhmerCharacterStyle.SubGroom
                                       || style == KhmerCharacterStyle.BuddhistMonk || style == KhmerCharacterStyle.AcharMaster
                                       || style == KhmerCharacterStyle.ElderSuitUncle;
            bool useCustomVariant = uniqueVariantId >= 0 && !preserveCuratedPalette;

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
            if (texKey == "ElderSuit" && !headTex)
                headTex = Resources.Load<Texture2D>("Characters/GuestM3_Head");
            Texture2D sampotTex = isFemale ? Resources.Load<Texture2D>($"Characters/{texKey}_Sampot") : null;
            SkinnedMeshRenderer mainBodySmr = null;

            foreach (var smr in characterRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr) continue;
                string objLow = smr.gameObject.name.ToLowerInvariant();
                if (smr.gameObject.name.StartsWith(KhmerRoyalGarmentBuilder.GarmentTagPrefix)) continue;

                // Hide Mother's old low silver hair bun & bare feet on Bride & female guests (replaced by unique hair + 3D wedding shoes!)
                if (objLow.Contains("hair bun") || objLow.Contains("mother hair") || objLow.Contains("bare feet"))
                {
                    smr.enabled = false;
                    continue;
                }

                // Replace the 3D skinned Sampot Hol skirt texture with each female character's unique woven Khmer silk!
                if (objLow.Contains("sampot"))
                {
                    if (sampotTex)
                    {
                        Texture customSkirtBump = Resources.Load<Texture2D>($"Characters/{texKey}_Sampot_Normal");
                        Texture origSkirtBump = customSkirtBump != null ? customSkirtBump
                            : (smr.sharedMaterial && smr.sharedMaterial.HasProperty("_BumpMap")
                                ? smr.sharedMaterial.GetTexture("_BumpMap")
                                : null);
                        float skirtGloss = style == KhmerCharacterStyle.YoungBride ? 0.50f : 0.32f;
                        float skirtMetal = style == KhmerCharacterStyle.YoungBride ? 0.20f : 0.06f;
                        float silkSheen = style == KhmerCharacterStyle.YoungBride ? 0.44f : 0.28f;
                        Material skirtMat = useCustomVariant
                            ? MakeKhmerMat(sampotTex, origSkirtBump, clothMode: 2, clothBlend: 0.94f, topCol, botCol, skinWarmth, skirtGloss, skirtMetal, silkSheen, bumpScale: 0.65f, tempMats)
                            : MakeKhmerMat(sampotTex, origSkirtBump, clothMode: 2, clothBlend: 0f, Color.white, Color.white, Color.white, skirtGloss, skirtMetal, silkSheen, bumpScale: 0.78f, tempMats);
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
                        mainBodySmr = smr;
                        var newMats = (Material[])mats.Clone();
                        Texture origBodyBump = mats[0] && mats[0].HasProperty("_BumpMap") ? mats[0].GetTexture("_BumpMap") : null;
                        Texture origHeadBump = mats[1] && mats[1].HasProperty("_BumpMap") ? mats[1].GetTexture("_BumpMap") : null;
                        bool isHeroCouple = style == KhmerCharacterStyle.YoungBride || style == KhmerCharacterStyle.RoyalGroom;
                        // CRITICAL YOUTH FIX: NEVER copy MotherNPC's 55-year-old forehead/eye/mouth wrinkle normal map onto
                        // the ~21yo YoungBride, SubBrides, or young female guests!
                        bool isElderFemale = style == KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama
                                          || style == KhmerCharacterStyle.GuestFemale5_PurpleElderAunt
                                          || (useCustomVariant && uniqueVariantId % 7 == 5);
                        bool stripWrinkleBump = isFemale && !isElderFemale;

                        if (bodyTex)
                        {
                            // Strip Mother's shirt-pocket/collar normal map on YoungBride so her bare shoulders & collarbone are smooth!
                            Texture useBodyBump = style == KhmerCharacterStyle.YoungBride ? null : origBodyBump;
                            float useBodyBumpScale = style == KhmerCharacterStyle.YoungBride ? 0.0f : 0.65f;
                            float bodyGloss = isHeroCouple ? 0.34f : 0.26f;
                            float bodyMetal = style == KhmerCharacterStyle.YoungBride ? 0.02f : (style == KhmerCharacterStyle.RoyalGroom ? 0.08f : 0.04f);
                            float silkSheen = style == KhmerCharacterStyle.YoungBride ? 0.14f : (isHeroCouple ? 0.36f : 0.26f);
                            newMats[0] = useCustomVariant
                                ? MakeKhmerMat(bodyTex, useBodyBump, clothMode: isFemale ? 0 : 1, clothBlend: 0.94f, topCol, botCol, skinWarmth, bodyGloss, bodyMetal, silkSheen, bumpScale: useBodyBumpScale, tempMats)
                                : MakeKhmerMat(bodyTex, useBodyBump, clothMode: isFemale ? 0 : 1, clothBlend: 0f, Color.white, Color.white, Color.white, bodyGloss, bodyMetal, silkSheen, bumpScale: useBodyBumpScale, tempMats);
                        }
                        if (headTex)
                        {
                            newMats[1] = MakeKhmerMat(
                                headTex,
                                stripWrinkleBump ? null : origHeadBump,
                                clothMode: 3,
                                clothBlend: 0f,
                                Color.white,
                                Color.white,
                                useCustomVariant ? skinWarmth : Color.white,
                                smoothness: stripWrinkleBump ? 0.26f : 0.20f,
                                metallic: 0.0f,
                                silkSheen: 0.0f,
                                bumpScale: stripWrinkleBump ? 0.0f : 0.72f,
                                tempMats);
                        }
                        smr.sharedMaterials = newMats;
                    }
                }
            }

            // 2B. Attach real 3D SKINNED Cambodian wedding garments (Bride's one-shoulder golden lace Sbai,
            //     shoulder cape, waist belt & hip pleat fan; Groom's open-front Av Krov robe & full-length Chong Kben!)
            if (mainBodySmr)
                KhmerRoyalGarmentBuilder.BuildAndAttach(characterRoot, mainBodySmr, style, tempMats);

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
            KhmerCharacterStyle.SubBride                       => "SubBride",
            KhmerCharacterStyle.SubGroom                       => "SubGroom",
            KhmerCharacterStyle.BuddhistMonk                   => "Monk",
            KhmerCharacterStyle.AcharMaster                    => "GuestM1",
            KhmerCharacterStyle.ElderSuitUncle                 => "ElderSuit",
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
            style == KhmerCharacterStyle.SubBride ||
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
            KhmerCharacterStyle.SubBride                       => new(0.92f, 0.94f, 0.92f), // Graceful modest bridesmaid
            KhmerCharacterStyle.SubGroom                       => new(0.98f, 0.99f, 0.98f), // Groomsman standing beside groom
            KhmerCharacterStyle.BuddhistMonk                   => new(0.97f, 0.98f, 0.97f), // Serene Cambodian Buddhist monk
            KhmerCharacterStyle.AcharMaster                    => new(1.00f, 0.98f, 1.00f), // Dignified wedding Achar
            KhmerCharacterStyle.ElderSuitUncle                 => new(1.05f, 1.01f, 1.05f), // Distinguished elder uncle in suit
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

            var jetHair    = MakeColorMat(new Color(0.028f, 0.024f, 0.022f), 0.18f, 0.0f, tempMats);
            var darkBrown  = MakeColorMat(new Color(0.068f, 0.048f, 0.036f), 0.16f, 0.0f, tempMats);
            var silverHair = MakeColorMat(new Color(0.42f, 0.41f, 0.40f), 0.14f, 0.0f, tempMats);
            var goldMat    = MakeColorMat(new Color(0.96f, 0.80f, 0.24f), 0.88f, 0.85f, tempMats);
            var jasmineMat = MakeColorMat(new Color(0.98f, 0.97f, 0.92f), 0.18f, 0.0f, tempMats);
            var frameMat   = MakeColorMat(new Color(0.08f, 0.06f, 0.05f), 0.65f, 0.5f, tempMats);

            switch (style)
            {
                case KhmerCharacterStyle.YoungBride:
                    // Sleek high Khmer bridal chignon + Twin Angkorian Gold Kbach Hair Crescents (matches Reference Photo 1!)
                    AddMeshPart(group.transform, "BridalCrownCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "BridalHighBun",  new Vector3(0f, 0.186f, -0.048f), new Vector3(1.10f, 1.08f, 1.10f), jetHair, KhmerMeshLibrary.SculptedHairBun());
                    var crL = AddMeshPart(group.transform, "KbachCrescentL", new Vector3(-0.012f, 0.172f, -0.046f), Vector3.one, goldMat, KhmerMeshLibrary.SculptedKhmerHairCrescent());
                    crL.localRotation = Quaternion.Euler(-8f, 14f, 108f);
                    var crR = AddMeshPart(group.transform, "KbachCrescentR", new Vector3( 0.012f, 0.172f, -0.046f), Vector3.one, goldMat, KhmerMeshLibrary.SculptedKhmerHairCrescent());
                    crR.localRotation = Quaternion.Euler(-8f, -14f, 22f);
                    AddMeshPart(group.transform, "JasmineGarland", new Vector3(0f, 0.168f, -0.048f), new Vector3(0.96f, 0.96f, 0.96f), goldMat, KhmerMeshLibrary.SculptedJasmineGarland());
                    // Delicate sculpted gold Khmer bridal drop earrings
                    AddMeshPart(group.transform, "EarringL", new Vector3(-0.084f, -0.010f, 0.004f), new Vector3(0.11f, 0.28f, 0.11f), goldMat, KhmerMeshLibrary.SculptedHairBun());
                    AddMeshPart(group.transform, "EarringR", new Vector3( 0.084f, -0.010f, 0.004f), new Vector3(0.11f, 0.28f, 0.11f), goldMat, KhmerMeshLibrary.SculptedHairBun());
                    break;

                case KhmerCharacterStyle.SubBride:
                    // Low-fame matching bridesmaid hair: sleek Khmer chignon + delicate white jasmine ring (NO gold bridal crown!)
                    AddMeshPart(group.transform, "SubBrideCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "SubBrideBun", new Vector3(0f, 0.180f, -0.052f), new Vector3(0.96f, 0.94f, 0.96f), jetHair, KhmerMeshLibrary.SculptedHairBun());
                    AddMeshPart(group.transform, "SubBrideJasmine", new Vector3(0f, 0.166f, -0.052f), new Vector3(0.92f, 0.92f, 0.92f), jasmineMat, KhmerMeshLibrary.SculptedJasmineGarland());
                    break;

                case KhmerCharacterStyle.RoyalGroom:
                case KhmerCharacterStyle.SubGroom:
                case KhmerCharacterStyle.BuddhistMonk:
                case KhmerCharacterStyle.AcharMaster:
                case KhmerCharacterStyle.ElderSuitUncle:
                case KhmerCharacterStyle.PkaBearerMale:
                case KhmerCharacterStyle.ChildJerngPeanBoy:
                case KhmerCharacterStyle.GuestMale1_ElderAcharWhite:
                case KhmerCharacterStyle.GuestMale2_YoungFriendNavy:
                    // Male_Adult_01.fbx already has crisp 3D head topology (shaven scalp on Monk_Head, sculpted hair on others)
                    break;

                case KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses:
                    // Real 3D silver-grey sculpted hair via GuestM5_Head.png + crisp hollow round spectacles!
                    AddSpectacles(group.transform, frameMat);
                    break;

                case KhmerCharacterStyle.ChildJerngPeanGirl:
                case KhmerCharacterStyle.PkaBearerFemale:
                    // Festive traditional Khmer floral chignon with sculpted white jasmine garland
                    AddMeshPart(group.transform, "AttendantHairCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "AttendantBun", new Vector3(0f, 0.186f, -0.048f), new Vector3(1.04f, 1.02f, 1.04f), jetHair, KhmerMeshLibrary.SculptedHairBun());
                    AddMeshPart(group.transform, "JasmineCrown", new Vector3(0f, 0.170f, -0.048f), new Vector3(1.05f, 1.05f, 1.05f), jasmineMat, KhmerMeshLibrary.SculptedJasmineGarland());
                    break;

                case KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid:
                    // Sculpted long flowing black hair cascading smoothly down her back + golden hairpin
                    AddMeshPart(group.transform, "LongHairTop", new Vector3(0f, 0.080f, -0.004f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "LongHairBack", new Vector3(0f, 0.010f, -0.006f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedFlowingHairBack());
                    AddPart(group.transform, "GoldHairPin", new Vector3(0.075f, 0.125f, 0.02f), new Vector3(0.048f, 0.016f, 0.022f), goldMat, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.GuestFemale2_LotusPinkCousin:
                    // High side-pinned sculpted floral chignon with jasmine garland
                    AddMeshPart(group.transform, "CousinHairCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, darkBrown, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "HighSideBun", new Vector3(0.042f, 0.184f, -0.052f), new Vector3(1.05f, 1.00f, 1.05f), darkBrown, KhmerMeshLibrary.SculptedHairBun());
                    AddMeshPart(group.transform, "JasmineGarland", new Vector3(0.042f, 0.168f, -0.052f), new Vector3(1.02f, 1.02f, 1.02f), jasmineMat, KhmerMeshLibrary.SculptedJasmineGarland());
                    break;

                case KhmerCharacterStyle.GuestFemale3_PeacockBobFriend:
                    // Sculpted chin-length sleek Cambodian bob haircut
                    AddMeshPart(group.transform, "BobCap", new Vector3(0f, 0.080f, -0.004f), new Vector3(1.02f, 1.00f, 1.02f), jetHair, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "BobShell", new Vector3(0f, 0.004f, -0.004f), Vector3.one, jetHair, KhmerMeshLibrary.SculptedBobShell());
                    break;

                case KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama:
                    // Tall traditional Khmer sculpted top-chignon with delicate gold comb
                    AddMeshPart(group.transform, "AuntCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, darkBrown, KhmerMeshLibrary.SculptedHairCap());
                    AddMeshPart(group.transform, "AuntTopKnot", new Vector3(0f, 0.192f, -0.045f), new Vector3(1.02f, 1.12f, 0.98f), darkBrown, KhmerMeshLibrary.SculptedHairBun());
                    AddMeshPart(group.transform, "GoldHairComb", new Vector3(0f, 0.165f, -0.012f), new Vector3(0.88f, 0.72f, 0.88f), goldMat, KhmerMeshLibrary.SculptedJasmineGarland());
                    break;

                case KhmerCharacterStyle.GuestFemale5_PurpleElderAunt:
                    // Neat sculpted silver-grey elder hair + classic round spectacles
                    AddMeshPart(group.transform, "ElderShortHair", new Vector3(0f, 0.082f, -0.004f), new Vector3(0.99f, 0.96f, 0.99f), silverHair, KhmerMeshLibrary.SculptedHairCap());
                    AddSpectacles(group.transform, frameMat);
                    break;
            }
        }

        static void AddSpectacles(Transform headGroup, Material frameMat)
        {
            // Verified Bip01 Head -> LEye offset is (±0.031, +0.094, +0.082): place hollow round glasses cleanly over EYES!
            var lRim = AddMeshPart(headGroup, "GlassRimL", new Vector3(-0.032f, 0.094f, 0.102f), Vector3.one, frameMat, KhmerMeshLibrary.SculptedSpectacleRim());
            lRim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rRim = AddMeshPart(headGroup, "GlassRimR", new Vector3( 0.032f, 0.094f, 0.102f), Vector3.one, frameMat, KhmerMeshLibrary.SculptedSpectacleRim());
            rRim.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddPart(headGroup, "GlassBridge", new Vector3(0f, 0.096f, 0.103f), new Vector3(0.024f, 0.004f, 0.004f), frameMat, PrimitiveType.Cube);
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
                    // Image 8 Royal Khmer Bridal Jewelry:
                    // Parent waist buckle directly onto Bip01 Pelvis so it stays locked to the belt during deep Sampeah bows!
                    Transform bridePelvis = FindDeep(charRoot, "Bip01 Pelvis") ?? group.transform;
                    var bridePelvisAcc = new GameObject(AccessoriesGroupName);
                    bridePelvisAcc.transform.SetParent(bridePelvis, false);
                    bridePelvisAcc.transform.position = bridePelvis.position;
                    bridePelvisAcc.transform.rotation = charRoot.rotation;
                    AddDiamondGoldBuckle(bridePelvisAcc.transform, "BridalBeltBuckle", new Vector3(0f, 0.065f, 0.132f), goldMat);
                    Transform rUpperArm = FindDeep(charRoot, "Bip01 R UpperArm");
                    AddRightUpperArmlet(rUpperArm, goldMat);
                    AddWristBangle(lFore, goldMat, stackedCount: 4);
                    AddWristBangle(rFore, goldMat, stackedCount: 4);
                    break;

                case KhmerCharacterStyle.SubBride:
                    // Low-fame matching bridesmaid: single thin modest wrist bangle (no royal Sbai train or heavy necklace!)
                    AddWristBangle(rFore, goldMat, stackedCount: 1);
                    break;

                case KhmerCharacterStyle.RoyalGroom:
                    // Image 8 Royal Groom Jewelry:
                    // Sculpted 8-point Angkorian Gold Star Chest Medallion (បន្តោងមាស) + Diamond Gold Belt Buckle!
                    AddRoyalNecklace(group.transform, goldMat, isGroom: true);
                    Transform groomPelvis = FindDeep(charRoot, "Bip01 Pelvis") ?? group.transform;
                    var groomPelvisAcc = new GameObject(AccessoriesGroupName);
                    groomPelvisAcc.transform.SetParent(groomPelvis, false);
                    groomPelvisAcc.transform.position = groomPelvis.position;
                    groomPelvisAcc.transform.rotation = charRoot.rotation;
                    AddDiamondGoldBuckle(groomPelvisAcc.transform, "GroomBeltBuckle", new Vector3(0f, 0.072f, 0.125f), goldMat);
                    break;

                case KhmerCharacterStyle.BuddhistMonk:
                    // Monks wear zero jewelry (pure saffron robes built in KhmerRoyalGarmentBuilder)
                    break;

                case KhmerCharacterStyle.AcharMaster:
                    // Traditional Cambodian Achar white/gold ceremonial Krama sash across left shoulder
                    for (int s = 0; s < 9; s++)
                    {
                        float st = s / 8f;
                        Vector3 sp = new(Mathf.Lerp(-0.105f, 0.095f, st), Mathf.Lerp(0.185f, -0.175f, st), 0.105f + Mathf.Sin(st * Mathf.PI) * 0.042f);
                        var seg = AddPart(group.transform, $"AcharSash_{s}", sp, new Vector3(0.052f, 0.068f, 0.012f), s % 2 == 0 ? goldSbaiMat : pearlMat, PrimitiveType.Cube);
                        seg.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    }
                    break;

                case KhmerCharacterStyle.ElderSuitUncle:
                    // Silver-gold tie clip on formal suit
                    AddPart(group.transform, "SuitTieClip", new Vector3(0f, 0.015f, 0.132f), new Vector3(0.032f, 0.006f, 0.008f), goldMat, PrimitiveType.Cube);
                    break;

                case KhmerCharacterStyle.SubGroom:
                    // Low-fame matching groomsman: tiny understated gold pin only (NO royal necklace or outer robe!)
                    AddPart(group.transform, "SubGroomPin", new Vector3(-0.072f, 0.095f, 0.118f), new Vector3(0.022f, 0.022f, 0.008f), goldMat, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.ChildJerngPeanBoy:
                case KhmerCharacterStyle.ChildJerngPeanGirl:
                    AddPart(group.transform, "ChildGoldPin", new Vector3(-0.072f, 0.090f, 0.116f), new Vector3(0.026f, 0.026f, 0.010f), goldMat, PrimitiveType.Sphere);
                    break;

                case KhmerCharacterStyle.PkaBearerFemale:
                    AddWristBangle(lFore, goldMat, stackedCount: 1);
                    AddWristBangle(rFore, goldMat, stackedCount: 1);
                    break;

                case KhmerCharacterStyle.PkaBearerMale:
                    AddPart(group.transform, "PkaBearerPin", new Vector3(-0.078f, 0.095f, 0.120f), new Vector3(0.028f, 0.028f, 0.010f), goldMat, PrimitiveType.Sphere);
                    break;

                default:
                    AddWristBangle(rFore, goldMat, stackedCount: 1);
                    break;
            }
        }

        static void AddRoyalNecklace(Transform chestGroup, Material goldMat, bool isGroom)
        {
            // Delicate curved golden royal chain + ornate Khmer lotus medallion pendant (matches Reference Photo 1!)
            const int beads = 11;
            float spread = isGroom ? 0.078f : 0.074f;
            float baseY  = isGroom ? 0.135f : 0.125f;
            float fwdZ   = isGroom ? 0.068f : 0.058f;
            for (int i = 0; i < beads; i++)
            {
                float a = Mathf.Lerp(-52f, 52f, i / (float)(beads - 1)) * Mathf.Deg2Rad;
                AddPart(chestGroup, $"RoyalChain_{i}",
                    new Vector3(Mathf.Sin(a) * spread, baseY - Mathf.Cos(a) * 0.060f, fwdZ + Mathf.Cos(a) * 0.058f),
                    Vector3.one * 0.010f, goldMat, PrimitiveType.Sphere);
            }
            // Ornate Khmer 8-point star / lotus medallion pendant resting over sternum (Image 8!)
            float pY = baseY - (isGroom ? 0.078f : 0.070f);
            float pZ = fwdZ + 0.064f;
            var d1 = AddPart(chestGroup, "RoyalPendantCore", new Vector3(0f, pY, pZ), new Vector3(0.046f, 0.046f, 0.011f), goldMat, PrimitiveType.Cube);
            d1.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var d2 = AddPart(chestGroup, "RoyalPendantStar", new Vector3(0f, pY, pZ - 0.001f), new Vector3(0.044f, 0.044f, 0.009f), goldMat, PrimitiveType.Cube);
            d2.localRotation = Quaternion.identity;
            AddPart(chestGroup, "RoyalPendantDrop", new Vector3(0f, pY - 0.036f, pZ), new Vector3(0.016f, 0.022f, 0.010f), goldMat, PrimitiveType.Sphere);
        }

        static void AddDiamondGoldBuckle(Transform chestGroup, string name, Vector3 localPos, Material goldMat)
        {
            // Signature Image-8 rotated square/diamond Angkorian Kbach waist belt buckle (ក្បាលខ្សែក្រវាត់មាសរាងពេជ្រ)
            var root = new GameObject(name);
            root.transform.SetParent(chestGroup, false);
            root.transform.localPosition = localPos;
            var sq = AddPart(root.transform, "DiamondPlate", Vector3.zero, new Vector3(0.058f, 0.058f, 0.012f), goldMat, PrimitiveType.Cube);
            sq.localRotation = Quaternion.Euler(0f, 0f, 45f);
            AddPart(root.transform, "CenterGemBoss", new Vector3(0f, 0f, 0.005f), new Vector3(0.026f, 0.026f, 0.012f), goldMat, PrimitiveType.Sphere);
        }

        static void AddRightUpperArmlet(Transform upperArmBone, Material goldMat)
        {
            if (!upperArmBone) return;
            // Signature Image-8 Khmer gold upper-armlet (ស្នាប់ដៃមាស) with upward flame finial on bare right upper arm!
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(upperArmBone, false);
            group.transform.localPosition = Vector3.zero;
            var band = AddMeshPart(group.transform, "GoldArmletBand", new Vector3(-0.115f, 0f, 0f), new Vector3(0.27f, 0.38f, 0.30f), goldMat, KhmerMeshLibrary.SculptedWaistBelt());
            band.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var crest = AddPart(group.transform, "ArmletKbachCrest", new Vector3(-0.105f, 0.038f, 0.006f), new Vector3(0.030f, 0.030f, 0.010f), goldMat, PrimitiveType.Cube);
            crest.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        /// <summary>
        /// Dynamically updates Bride &amp; Groom's ceremony-specific Cambodian silk colors &amp; outer garments
        /// across all 9 traditional Morning &amp; Afternoon ceremonies (matching Reference Images 1–8!).
        /// </summary>
        public static void ApplyCoupleCeremonyAttire(
            GameObject brideRoot,
            GameObject groomRoot,
            CeremonyAttirePreset preset,
            List<Material> tempMats)
        {
            KhmerRoyalGarmentBuilder.ApplyCeremonyAttireVariant(brideRoot, groomRoot, preset, tempMats);
        }

        static void AddWristBangle(Transform forearmBone, Material goldMat, int stackedCount = 1)
        {
            if (!forearmBone) return;
            // Verified LHand/RHand localPosition in Forearm is (-0.240, 0, 0) — place snug gold bangles cleanly at WRIST!
            var group = new GameObject(AccessoriesGroupName);
            group.transform.SetParent(forearmBone, false);
            group.transform.localPosition = Vector3.zero;
            for (int k = 0; k < stackedCount; k++)
            {
                float xOff = -0.214f + k * 0.011f;
                var b = AddMeshPart(group.transform, $"GoldBangle_{k}", new Vector3(xOff, 0f, 0f), new Vector3(0.22f, 0.34f, 0.26f), goldMat, KhmerMeshLibrary.SculptedWaistBelt());
                b.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }

        static Transform AddMeshPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat) mr.sharedMaterial = mat;
            return go.transform;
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

        static Material MakeKhmerMat(
            Texture2D tex, Texture bumpMap, int clothMode, float clothBlend,
            Color topCol, Color botCol, Color skinTone,
            float smoothness, float metallic, float silkSheen, float bumpScale,
            List<Material> track)
        {
            if (!cachedClothShader)
                cachedClothShader = Resources.Load<Shader>("Shaders/KhmerCharacterCloth") ?? Shader.Find("ThatNight/KhmerCharacterCloth");

            string bumpKey = bumpMap ? bumpMap.name : "nobump";
            string key = $"KM:{(tex ? tex.name : "null")}:{bumpKey}:{clothMode}:{clothBlend:F2}:{topCol.r:F2},{topCol.g:F2},{topCol.b:F2}:{botCol.r:F2},{botCol.g:F2},{botCol.b:F2}:{skinTone.r:F2}:{smoothness:F2}";
            if (SharedMatCache.TryGetValue(key, out var cached) && cached) return cached;

            var mat = new Material(cachedClothShader ? cachedClothShader : Shader.Find("Standard"))
            {
                mainTexture = tex,
                color = Color.white
            };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (bumpMap && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", bumpMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else if (mat.HasProperty("_BumpScale"))
            {
                mat.SetFloat("_BumpScale", 0f);
            }
            if (cachedClothShader)
            {
                mat.SetFloat("_ClothMode", clothMode);
                mat.SetFloat("_ClothBlend", clothBlend);
                mat.SetColor("_TopColor", topCol);
                mat.SetColor("_BottomColor", botCol);
                mat.SetColor("_SkinTone", skinTone);
                mat.SetFloat("_SilkSheen", silkSheen);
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

            var jetHair    = MakeColorMat(new Color(0.028f, 0.024f, 0.022f), 0.18f, 0.0f, tempMats);
            var darkBrown  = MakeColorMat(new Color(0.075f, 0.050f, 0.036f), 0.16f, 0.0f, tempMats);
            var warmChest  = MakeColorMat(new Color(0.125f, 0.078f, 0.052f), 0.16f, 0.0f, tempMats);
            var silverHair = MakeColorMat(new Color(0.42f, 0.41f, 0.40f), 0.14f, 0.0f, tempMats);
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
                        AddMeshPart(group.transform, "VarLongTop", new Vector3(0f, 0.080f, -0.004f), Vector3.one, hairMat, KhmerMeshLibrary.SculptedHairCap());
                        AddMeshPart(group.transform, "VarLongBack", new Vector3(0f, 0.010f, -0.006f), Vector3.one, hairMat, KhmerMeshLibrary.SculptedFlowingHairBack());
                        AddPart(group.transform, "VarGoldPin", new Vector3(0.075f, 0.125f, 0.02f), new Vector3(0.048f, 0.016f, 0.022f), goldMat, PrimitiveType.Sphere);
                        break;
                    case 1: // High side-pinned sculpted floral bun with jasmine garland
                        AddMeshPart(group.transform, "VarSideCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, hairMat, KhmerMeshLibrary.SculptedHairCap());
                        AddMeshPart(group.transform, "VarSideBun", new Vector3(0.044f, 0.184f, -0.052f), new Vector3(1.04f, 1.00f, 1.04f), hairMat, KhmerMeshLibrary.SculptedHairBun());
                        AddMeshPart(group.transform, "VarSideJas", new Vector3(0.044f, 0.168f, -0.052f), Vector3.one, jasmineMat, KhmerMeshLibrary.SculptedJasmineGarland());
                        break;
                    case 2: // Sleek modern chin-length sculpted bob
                        AddMeshPart(group.transform, "VarBobCap", new Vector3(0f, 0.080f, -0.004f), new Vector3(1.02f, 1.00f, 1.02f), hairMat, KhmerMeshLibrary.SculptedHairCap());
                        AddMeshPart(group.transform, "VarBobShell", new Vector3(0f, 0.004f, -0.004f), Vector3.one, hairMat, KhmerMeshLibrary.SculptedBobShell());
                        break;
                    case 3: // Tall traditional Khmer top-chignon with gold comb
                        AddMeshPart(group.transform, "VarChigCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, hairMat, KhmerMeshLibrary.SculptedHairCap());
                        AddMeshPart(group.transform, "VarChigTop", new Vector3(0f, 0.192f, -0.045f), new Vector3(1.02f, 1.12f, 0.98f), hairMat, KhmerMeshLibrary.SculptedHairBun());
                        AddMeshPart(group.transform, "VarGoldComb", new Vector3(0f, 0.166f, -0.012f), new Vector3(0.88f, 0.70f, 0.88f), goldMat, KhmerMeshLibrary.SculptedJasmineGarland());
                        break;
                    case 4: // Low classic Khmer chignon at nape + jasmine garland
                        AddMeshPart(group.transform, "VarLowCap", new Vector3(0f, 0.080f, -0.004f), Vector3.one, hairMat, KhmerMeshLibrary.SculptedHairCap());
                        AddMeshPart(group.transform, "VarLowBun", new Vector3(0f, 0.032f, -0.118f), new Vector3(1.02f, 0.94f, 0.94f), hairMat, KhmerMeshLibrary.SculptedHairBun());
                        var lj = AddMeshPart(group.transform, "VarLowJas", new Vector3(0f, 0.042f, -0.106f), new Vector3(0.95f, 0.95f, 0.95f), jasmineMat, KhmerMeshLibrary.SculptedJasmineGarland());
                        lj.localRotation = Quaternion.Euler(72f, 0f, 0f);
                        break;
                    default: // Short neat Khmer aunt / elder cut
                        AddMeshPart(group.transform, "VarShortCap", new Vector3(0f, 0.082f, -0.004f), new Vector3(0.99f, 0.96f, 0.99f), hairMat, KhmerMeshLibrary.SculptedHairCap());
                        break;
                }
            }
            else
            {
                // Male_Adult_01.fbx already has crisp sculpted 3D layered hair baked into its head mesh!
                // Leaving it unobstructed gives natural layered bangs and zero plastic cap seams from any angle.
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

            // Sculpted body-hugging Khmer jewelry (clean tailored silhouette, zero bulky donut waist rings!)
            if (isFemale)
            {
                int acc = variantId % 4;
                if (acc == 1 || acc == 3)
                {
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
                if (variantId % 3 == 1)
                    AddPart(group.transform, "VarMalePin", new Vector3(-0.078f, 0.095f, 0.120f), new Vector3(0.028f, 0.028f, 0.010f), goldMat, PrimitiveType.Sphere);
            }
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
