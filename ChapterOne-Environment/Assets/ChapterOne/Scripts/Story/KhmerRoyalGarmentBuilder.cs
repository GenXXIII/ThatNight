using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Builds real 3D SKINNED Cambodian royal wedding garments at runtime directly onto the
    /// character's existing Bip01 SkinnedMeshRenderer skeleton (using exact bindposes so they
    /// work seamlessly regardless of the character's current animation pose!):
    ///
    /// - YoungBride (matching Reference Photos 8 &amp; 9):
    ///     1. Smooths away Mother's polo shirt collar, chest pockets &amp; rolled sleeve cuffs from a cached body clone
    ///     2. Real 3D Skinned Strapless Golden Satin Bustier + One-Shoulder Diagonal Embroidered Golden Lace Sbai
    ///        (leaving right shoulder &amp; collarbone completely bare!)
    ///     3. Real 3D Skinned Left-Shoulder Golden Cape + Accordion-Pleated Sbai Train down her left flank/back
    ///     4. Real 3D Skinned Royal Gold Waist Belt (Kse Kravat) + Signature Folded Right-Hip Sampot Pleat Fan!
    ///
    /// - RoyalGroom (matching Reference Photo 8):
    ///     1. Smooths down Male_Adult_01's folded shirt collar on a cached body clone
    ///     2. Real 3D Skinned Standing Mandarin Collar (Av Thom) + Long Open-Front Royal Ceremonial Outer Robe
    ///        (Av Krov) with wide antique-gold embroidered lapels &amp; wide ceremonial sleeves
    ///     3. Real 3D Skinned Full-Length Draped Golden Sampot Chong Kben + Center Vertical Front Pleat Panel
    ///        (completely eliminating the knee-shorts + skinny-calves silhouette!)
    ///
    /// - SubGroom ("low fame"):
    ///     Clean 3D Skinned Full-Length Formal Trousers + crisp Mandarin collar (no royal outer coat!).
    /// </summary>
    public static partial class KhmerRoyalGarmentBuilder
    {
        public const string GarmentTagPrefix = "KhmerRoyalGarment_";

        static Mesh pristineFemaleAssetMesh;
        static Mesh pristineMaleAssetMesh;
        static Mesh cachedSmoothBrideBodyMesh;
        static Mesh cachedSmoothSubBrideBodyMesh;
        static Mesh cachedSmoothGroomBodyMesh;
        static Mesh cachedBaldMonkBodyMesh;

        public static Mesh PristineFemaleAssetMesh => pristineFemaleAssetMesh;
        public static Mesh PristineMaleAssetMesh => pristineMaleAssetMesh;

        public static void RegisterPristineAssetMesh(Mesh mesh, bool isMale)
        {
            if (!mesh) return;
            if (isMale) { if (!pristineMaleAssetMesh) pristineMaleAssetMesh = mesh; }
            else        { if (!pristineFemaleAssetMesh) pristineFemaleAssetMesh = mesh; }
        }

        public static void ClearCachedMeshes()
        {
            // Keep cached archetype body meshes alive for the Play Mode session so GroomNPC / templates
            // can NEVER end up pointing at a destroyed runtime mesh across cinematic restarts (F6 / menu)!
        }

        public static void RemoveExistingGarments(Transform characterRoot)
        {
            if (!characterRoot) return;
            var toRemove = new List<GameObject>();
            foreach (var tr in characterRoot.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name.StartsWith(GarmentTagPrefix))
                    toRemove.Add(tr.gameObject);
            foreach (var go in toRemove)
            {
                if (!go) continue;
                go.SetActive(false);
                go.transform.SetParent(null, false);
                Object.Destroy(go);
            }
        }

        /// <summary>
        /// Refines the base character body mesh (cached once per archetype) &amp; attaches real 3D skinned
        /// Cambodian wedding garments matching Reference Photos 8 &amp; 9!
        /// </summary>
        public static void BuildAndAttach(
            GameObject characterRoot,
            SkinnedMeshRenderer baseSmr,
            KhmerCharacterStyle style,
            List<Material> tempMats)
        {
            if (!characterRoot || !baseSmr || !baseSmr.sharedMesh || baseSmr.bones == null || baseSmr.bones.Length < 40)
                return;

            RemoveExistingGarments(characterRoot.transform);

            Transform modelRoot = baseSmr.transform.parent ? baseSmr.transform.parent : characterRoot.transform;
            Matrix4x4 smrToM = modelRoot.worldToLocalMatrix * baseSmr.transform.localToWorldMatrix;
            Matrix4x4 mToSmr = baseSmr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;

            if (style == KhmerCharacterStyle.YoungBride)
            {
                RegisterPristineAssetMesh(baseSmr.sharedMesh, isMale: false);
                if (!cachedSmoothBrideBodyMesh)
                    cachedSmoothBrideBodyMesh = BuildSmoothFemaleBodyMesh(pristineFemaleAssetMesh ?? baseSmr.sharedMesh, smrToM, mToSmr, removeCollarAndPockets: true);
                baseSmr.sharedMesh = cachedSmoothBrideBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                BuildBrideRoyalSbaiAndBelt(baseSmr, modelRoot, mToSmr, boneMap, bodyVerts, tempMats);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: true, new Color(0.95f, 0.78f, 0.26f), gloss: 0.82f, metal: 0.65f, tempMats, skinTone: new Color(0.84f, 0.63f, 0.48f));
            }
            else if (style == KhmerCharacterStyle.SubBride)
            {
                RegisterPristineAssetMesh(baseSmr.sharedMesh, isMale: false);
                if (!cachedSmoothSubBrideBodyMesh)
                    cachedSmoothSubBrideBodyMesh = BuildSmoothFemaleBodyMesh(pristineFemaleAssetMesh ?? baseSmr.sharedMesh, smrToM, mToSmr, removeCollarAndPockets: false);
                baseSmr.sharedMesh = cachedSmoothSubBrideBodyMesh;
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: true, new Color(0.86f, 0.72f, 0.38f), gloss: 0.68f, metal: 0.42f, tempMats, skinTone: new Color(0.80f, 0.59f, 0.44f));
            }
            else if (style == KhmerCharacterStyle.RoyalGroom || style == KhmerCharacterStyle.SubGroom
                  || style == KhmerCharacterStyle.AcharMaster || style == KhmerCharacterStyle.ElderSuitUncle)
            {
                RegisterPristineAssetMesh(baseSmr.sharedMesh, isMale: true);
                if (!cachedSmoothGroomBodyMesh)
                    cachedSmoothGroomBodyMesh = BuildSmoothMaleBodyMesh(pristineMaleAssetMesh ?? baseSmr.sharedMesh, smrToM, mToSmr);
                baseSmr.sharedMesh = cachedSmoothGroomBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                bool isRoyal = style == KhmerCharacterStyle.RoyalGroom;
                BuildGroomRoyalGarments(baseSmr, modelRoot, smrToM, mToSmr, boneMap, bodyVerts, isRoyal, tempMats, style);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: false, isRoyal ? new Color(0.06f, 0.05f, 0.045f) : new Color(0.08f, 0.07f, 0.065f), gloss: 0.68f, metal: 0.14f, tempMats);
            }
            else if (style == KhmerCharacterStyle.BuddhistMonk)
            {
                RegisterPristineAssetMesh(baseSmr.sharedMesh, isMale: true);
                if (!cachedBaldMonkBodyMesh)
                    cachedBaldMonkBodyMesh = BuildBaldMonkBodyMesh(pristineMaleAssetMesh ?? baseSmr.sharedMesh, smrToM, mToSmr);
                baseSmr.sharedMesh = cachedBaldMonkBodyMesh;

                var bodyVerts = ExtractModelSpaceVerts(baseSmr.sharedMesh, smrToM);
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                BuildMonkSaffronGarments(baseSmr, smrToM, mToSmr, boneMap, bodyVerts, tempMats);
            }
            else
            {
                // Ensure EVERY single wedding guest (female = Kaeng heels, male = formal oxfords) wears proper wedding shoes!
                bool isFemaleGuest = style == KhmerCharacterStyle.ChildJerngPeanGirl
                                  || style == KhmerCharacterStyle.PkaBearerFemale
                                  || style == KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid
                                  || style == KhmerCharacterStyle.GuestFemale2_LotusPinkCousin
                                  || style == KhmerCharacterStyle.GuestFemale3_PeacockBobFriend
                                  || style == KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama
                                  || style == KhmerCharacterStyle.GuestFemale5_PurpleElderAunt;
                var boneMap = BuildBoneIndexMap(baseSmr.bones);
                Color shoeCol = isFemaleGuest ? new Color(0.76f, 0.58f, 0.30f) : new Color(0.08f, 0.07f, 0.065f);
                AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale: isFemaleGuest, shoeCol, gloss: isFemaleGuest ? 0.62f : 0.60f, metal: isFemaleGuest ? 0.32f : 0.10f, tempMats, skinTone: new Color(0.74f, 0.54f, 0.39f));
            }
        }

        /// <summary>
        /// Attaches sculpted 3D skinned Cambodian Kaeng wedding high heels onto MotherNPC during ceremony shots.
        /// </summary>
        public static void AttachWeddingShoesOnly(GameObject characterRoot, bool isFemale, Color shoeColor, List<Material> tempMats)
        {
            if (!characterRoot) return;
            SkinnedMeshRenderer baseSmr = null;
            foreach (var smr in characterRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr && smr.sharedMesh && smr.bones != null && smr.bones.Length >= 40)
                {
                    baseSmr = smr;
                    break;
                }
            }
            if (!baseSmr) return;

            Transform modelRoot = baseSmr.transform.parent ? baseSmr.transform.parent : characterRoot.transform;
            Matrix4x4 smrToM = modelRoot.worldToLocalMatrix * baseSmr.transform.localToWorldMatrix;
            Matrix4x4 mToSmr = baseSmr.transform.worldToLocalMatrix * modelRoot.localToWorldMatrix;
            var boneMap = BuildBoneIndexMap(baseSmr.bones);
            AttachSkinnedWeddingShoes(baseSmr, smrToM, mToSmr, boneMap, isFemale, shoeColor, gloss: 0.64f, metal: 0.34f, tempMats, skinTone: new Color(0.62f, 0.41f, 0.28f));
        }

        // =========================================================================
        // 1. BODY MESH REFINEMENT (REMOVE POLO COLLAR / POCKETS / ROLLED SLEEVES)
        // =========================================================================

    }
}
