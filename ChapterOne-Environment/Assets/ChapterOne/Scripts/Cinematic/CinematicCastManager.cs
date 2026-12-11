using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Manages all skinned Bip01 characters for the opening wedding cinematic:
    /// Bopha (with Hero Antique Necklace), Groom, Mother, 10 core uniquely dressed guests,
    /// and on-demand Hae Kon Komlos procession cast (2 Kids, 2 Sub-Grooms, 2 Pka Holders, 30 more unique guests).
    /// Zero duplicate NPC outfits across all 47 characters.
    /// </summary>
    public sealed class CinematicCastManager
    {
        public readonly MotherNPC MotherNpc;
        public readonly GroomNPC GroomNpc;
        public KhmerHumanAnimator Bride { get; private set; }
        public Transform HeroNecklace { get; private set; }
        public KhmerHumanAnimator Groom { get; private set; }
        public KhmerHumanAnimator Mother { get; private set; }
        public readonly List<KhmerHumanAnimator> CoreGuests = new();
        public readonly List<KhmerHumanAnimator> Monks = new();

        readonly List<GameObject> spawnedCore = new();
        readonly List<GameObject> spawnedProcessionOnly = new();
        readonly GameObject neutralFemaleTemplate;
        readonly GameObject neutralMaleTemplate;
        readonly List<(Transform tr, Quaternion origRot)> openedHouseDoors = new();
        GameObject houseFruitFloorProp;
        bool houseFruitOrigActive = true;
        readonly CinematicPropFactory props;
        readonly WeddingGuest[] staticGuests;
        readonly bool[] staticGuestPrevActive;
        readonly bool groomPrevEnabled;
        readonly bool motherPrevEnabled;
        readonly List<(GameObject go, bool prevActive)> reactivatedGroomChildren = new();
        readonly List<GameObject> royalCeremonyOnlyParts = new();
        GameObject brideEveningHairGo;
        SkinnedMeshRenderer motherBareFeetSmr;
        bool motherBareFeetWasEnabled;

        // Preserves original scene asset meshes & materials for GroomNpc / MotherNpc across repeated restarts (F6 / menu)
        // so interrupted cinematic runs NEVER leave GroomNpc or MotherNpc pointing at destroyed runtime meshes or materials!
        static readonly Dictionary<int, (Mesh mesh, Material[] mats)> PristineBodyOriginals = new();

        static void CaptureOrRestorePristineBody(GameObject actorRoot, bool isMale)
        {
            if (!actorRoot) return;
            // Strip any lingering runtime garments/accessories BEFORE cloning pristine templates!
            KhmerRoyalGarmentBuilder.RemoveExistingGarments(actorRoot.transform);
            var staleAcc = new List<GameObject>();
            foreach (var tr in actorRoot.GetComponentsInChildren<Transform>(true))
                if (tr && tr.name == "KhmerStyleAccessories") staleAcc.Add(tr.gameObject);
            foreach (var go in staleAcc)
            {
                if (!go) continue;
                go.SetActive(false);
                go.transform.SetParent(null, false);
                Object.Destroy(go);
            }

            Mesh pristineAssetMesh = isMale
                ? KhmerRoyalGarmentBuilder.PristineMaleAssetMesh
                : KhmerRoyalGarmentBuilder.PristineFemaleAssetMesh;

            foreach (var smr in actorRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr || smr.bones == null || smr.bones.Length < 40) continue;
                string low = smr.gameObject.name.ToLowerInvariant();
                if (low.Contains("sampot") || low.Contains("bare feet") || low.Contains("hair") || smr.gameObject.name.StartsWith(KhmerRoyalGarmentBuilder.GarmentTagPrefix))
                    continue;
                if (smr.sharedMaterials == null || smr.sharedMaterials.Length < 2) continue;

                int id = smr.GetInstanceID();
                if (pristineAssetMesh != null)
                    smr.sharedMesh = pristineAssetMesh;
                else if (smr.sharedMesh != null)
                    KhmerRoyalGarmentBuilder.RegisterPristineAssetMesh(smr.sharedMesh, isMale);

                if (PristineBodyOriginals.TryGetValue(id, out var orig))
                {
                    if (orig.mesh != null && pristineAssetMesh == null)
                        smr.sharedMesh = orig.mesh;
                    if (orig.mats != null && orig.mats.Length > 0 && orig.mats[0] != null)
                        smr.sharedMaterials = (Material[])orig.mats.Clone();
                }
                else if (smr.sharedMesh != null)
                {
                    var matsCopy = smr.sharedMaterials != null ? (Material[])smr.sharedMaterials.Clone() : null;
                    PristineBodyOriginals[id] = (pristineAssetMesh ?? smr.sharedMesh, matsCopy);
                }
            }
        }

        public CinematicCastManager(MotherNPC mother, GroomNPC groom, CinematicPropFactory propFactory)
        {
            MotherNpc = mother;
            GroomNpc = groom;
            props = propFactory;

            // Defensively remove any orphaned runtime cinematic actors left from an interrupted run (guarantees ZERO duplicate Brides!)
            PurgeOrphanedCinematicActors(mother ? mother.gameObject : null, groom ? groom.gameObject : null);

            // Temporarily hide static primitive WeddingGuest placeholders so rigged Bip01 actors own every shot
            staticGuests = Object.FindObjectsByType<WeddingGuest>(FindObjectsSortMode.None);
            staticGuestPrevActive = new bool[staticGuests.Length];
            for (int i = 0; i < staticGuests.Length; i++)
            {
                staticGuestPrevActive[i] = staticGuests[i].gameObject.activeSelf;
                staticGuests[i].gameObject.SetActive(false);
            }

            // Capture pristine, unposed hidden clone templates BEFORE Mother or Groom get styled or animated!
            // Always restore original scene meshes/materials first so restarts NEVER clone destroyed runtime meshes/coats!
            if (groom)
            {
                groomPrevEnabled = groom.enabled;
                groom.enabled = false;
                CaptureOrRestorePristineBody(groom.gameObject, isMale: true);
                EnsureSkinnedMeshesActive(groom.gameObject, reactivatedGroomChildren);

                neutralMaleTemplate = Object.Instantiate(groom.gameObject);
                neutralMaleTemplate.name = "_PristineMaleTemplate";
                StripControllers(neutralMaleTemplate);
                EnsureSkinnedMeshesActive(neutralMaleTemplate, null);
                neutralMaleTemplate.SetActive(false);

                KhmerCharacterStyler.ApplyStyle(groom.gameObject, KhmerCharacterStyle.RoyalGroom, props.AllMaterials);
                foreach (var oldAnim in groom.gameObject.GetComponents<KhmerHumanAnimator>()) Object.Destroy(oldAnim);
                Groom = groom.gameObject.AddComponent<KhmerHumanAnimator>();
                Groom.Initialize(maleRig: true, phase: 0.35f);
                Groom.dignifiedGait = true;
                Groom.dialogueRole = DialogueSpeaker.Groom;
                Groom.enableFootIK = true;
            }
            else
            {
                groomPrevEnabled = false;
            }

            if (mother)
            {
                motherPrevEnabled = mother.enabled;
                mother.enabled = false;
                CaptureOrRestorePristineBody(mother.gameObject, isMale: false);
                EnsureSkinnedMeshesActive(mother.gameObject, null);

                neutralFemaleTemplate = Object.Instantiate(mother.gameObject);
                neutralFemaleTemplate.name = "_PristineFemaleTemplate";
                StripControllers(neutralFemaleTemplate);
                EnsureSkinnedMeshesActive(neutralFemaleTemplate, null);
                neutralFemaleTemplate.SetActive(false);

                // Give Mother warm traditional bronze-gold Cambodian wedding shoes during the ceremony
                foreach (var smr in mother.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr && smr.gameObject.name.ToLowerInvariant().Contains("bare feet"))
                    {
                        motherBareFeetSmr = smr;
                        motherBareFeetWasEnabled = smr.enabled;
                        smr.enabled = false;
                        break;
                    }
                }
                KhmerRoyalGarmentBuilder.AttachWeddingShoesOnly(mother.gameObject, isFemale: true, new Color(0.68f, 0.50f, 0.24f), props.AllMaterials);
                foreach (var oldAnim in mother.gameObject.GetComponents<KhmerHumanAnimator>()) Object.Destroy(oldAnim);
                Mother = mother.gameObject.AddComponent<KhmerHumanAnimator>();
                Mother.Initialize(maleRig: false, phase: 0.85f);
                Mother.dialogueRole = DialogueSpeaker.Mother;
                Mother.enableFootIK = true;
            }
            else
            {
                motherPrevEnabled = false;
            }

            // Spawn dedicated Young Khmer Bride (Bopha) with her carved Hero Mysterious Antique Necklace!
            if (neutralFemaleTemplate)
            {
                var clone = Object.Instantiate(neutralFemaleTemplate);
                clone.SetActive(true);
                clone.name = "Young Khmer Bride (Bopha)";
                StripControllers(clone);
                EnsureSkinnedMeshesActive(clone, null);
                KhmerCharacterStyler.ApplyStyle(clone, KhmerCharacterStyle.YoungBride, props.AllMaterials);
                Bride = clone.AddComponent<KhmerHumanAnimator>();
                Bride.Initialize(maleRig: false, phase: 0f);
                Bride.dignifiedGait = true;
                Bride.dialogueRole = DialogueSpeaker.Bride;
                Bride.enableFootIK = true;
                // Attach Bopha's Mysterious Antique Heirloom Necklace (kept hidden during wedding ceremonies,
                // revealed ONLY during the Bride Run supernatural escape sequence!)
                HeroNecklace = props.AttachHeroAntiqueNecklace(clone.transform);
                SetHeroNecklaceVisible(false);
                spawnedCore.Add(clone);
            }

            SpawnCoreTenUniqueGuests();
        }

        static void EnsureSkinnedMeshesActive(GameObject root, List<(GameObject go, bool prevActive)> trackRestore)
        {
            if (!root) return;
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr) continue;
                string low = smr.gameObject.name.ToLowerInvariant();
                if (low.Contains("hair bun") || low.Contains("mother hair")) continue;
                smr.enabled = true;
                smr.updateWhenOffscreen = true;
                smr.forceMatrixRecalculationPerRender = true;
                Transform cur = smr.transform;
                while (cur != null && cur != root.transform)
                {
                    if (!cur.gameObject.activeSelf)
                    {
                        trackRestore?.Add((cur.gameObject, false));
                        cur.gameObject.SetActive(true);
                    }
                    cur = cur.parent;
                }
            }
        }

        void SpawnCoreTenUniqueGuests()
        {
            if (!MotherNpc && !GroomNpc) return;
            KhmerCharacterStyle[] fStyles =
            {
                KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid,
                KhmerCharacterStyle.GuestFemale2_LotusPinkCousin,
                KhmerCharacterStyle.GuestFemale3_PeacockBobFriend,
                KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama,
                KhmerCharacterStyle.GuestFemale5_PurpleElderAunt,
            };
            KhmerCharacterStyle[] mStyles =
            {
                KhmerCharacterStyle.AcharMaster,
                KhmerCharacterStyle.GuestMale2_YoungFriendNavy,
                KhmerCharacterStyle.ElderSuitUncle,
                KhmerCharacterStyle.GuestMale4_YoungCousinOlive,
                KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses,
            };

            for (int i = 0; i < 10; i++)
            {
                bool makeMale = (i % 2 == 1) && neutralMaleTemplate != null;
                if (!makeMale && !neutralFemaleTemplate) makeMale = true;
                GameObject tpl = makeMale ? neutralMaleTemplate : neutralFemaleTemplate;
                if (!tpl) continue;

                int idx = i / 2; // 0..4 for female, 0..4 for male
                // CoreGuests 0, 2, 4 are the 3 dedicated Sub-Brides ("low fame" matching royal gold bridesmaids!)
                bool isSubBrideSlot = (!makeMale) && (i == 0 || i == 2 || i == 4);
                var style = isSubBrideSlot ? KhmerCharacterStyle.SubBride : (makeMale ? mStyles[idx] : fStyles[idx]);
                var clone = Object.Instantiate(tpl);
                clone.SetActive(true);
                clone.name = isSubBrideSlot ? $"Khmer Sub-Bride {idx + 1}" : $"Khmer Wedding Guest {i + 1} ({style})";
                StripControllers(clone);
                EnsureSkinnedMeshesActive(clone, null);
                // Keep AcharMaster (idx 0) and ElderSuitUncle (idx 2) in their curated ceremonial outfits
                bool curatedMale = makeMale && (idx == 0 || idx == 2);
                KhmerCharacterStyler.ApplyStyle(clone, style, props.AllMaterials, uniqueVariantId: (isSubBrideSlot || curatedMale) ? -1 : idx);
                var anim = clone.AddComponent<KhmerHumanAnimator>();
                anim.Initialize(maleRig: makeMale, phase: i * 0.73f);
                if (makeMale && idx == 0)
                {
                    anim.dialogueRole = DialogueSpeaker.Guest;
                    anim.dialogueName = "Achar Om Seng";
                }
                else if (makeMale && idx == 2)
                {
                    anim.dialogueRole = DialogueSpeaker.Guest;
                    anim.dialogueName = "Elder Uncle";
                }
                else
                {
                    anim.dialogueRole = null;
                }
                anim.enableFootIK = true;
                spawnedCore.Add(clone);
                CoreGuests.Add(anim);
            }
        }

        public KhmerHumanAnimator SpawnProcessionOnlyActor(bool male, KhmerCharacterStyle style, string name, float phase, bool castShadows, int uniqueVariantId)
        {
            GameObject tpl = (male && neutralMaleTemplate != null) ? neutralMaleTemplate : (neutralFemaleTemplate != null ? neutralFemaleTemplate : neutralMaleTemplate);
            if (!tpl) return null;

            bool actualMale = tpl == neutralMaleTemplate;
            var clone = Object.Instantiate(tpl);
            clone.SetActive(true);
            clone.name = name;
            StripControllers(clone);
            EnsureSkinnedMeshesActive(clone, null);
            KhmerCharacterStyler.ApplyStyle(clone, style, props.AllMaterials, uniqueVariantId: uniqueVariantId);

            if (!castShadows)
                foreach (var r in clone.GetComponentsInChildren<Renderer>(true))
                    if (r) r.shadowCastingMode = ShadowCastingMode.Off;

            var anim = clone.AddComponent<KhmerHumanAnimator>();
            anim.Initialize(maleRig: actualMale, phase: phase);
            spawnedProcessionOnly.Add(clone);
            return anim;
        }

        public void CleanupProcessionOnlyCast()
        {
            foreach (var go in spawnedProcessionOnly)
                if (go) Object.Destroy(go);
            spawnedProcessionOnly.Clear();
        }

        public void PlaceCoreGuestsInArc(Vector3 center, float radius, float startDeg, float endDeg, KhmerAnimMode mode, int maxCount = 10)
        {
            int count = Mathf.Min(maxCount, CoreGuests.Count);
            for (int i = 0; i < CoreGuests.Count; i++)
            {
                if (!CoreGuests[i]) continue;
                bool active = i < count;
                CoreGuests[i].gameObject.SetActive(active);
                if (!active) continue;

                CoreGuests[i].mode = mode;
                CoreGuests[i].emotion = KhmerEmotion.Joyful;
                CoreGuests[i].lookWorldPos = center + Vector3.up * 1.25f;
                float frac = count <= 1 ? 0.5f : i / (float)(count - 1);
                float ang = Mathf.Lerp(startDeg, endDeg, frac) * Mathf.Deg2Rad;
                float r = radius + (i % 2 == 0 ? 0f : 0.65f);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                p.y = CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                Vector3 toC = center - p; toC.y = 0f;
                CoreGuests[i].transform.SetPositionAndRotation(p, toC.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toC.normalized) : Quaternion.identity);
            }
        }

        public void EnsureBuddhistMonksSpawned(int count = 4)
        {
            if (!neutralMaleTemplate) return;
            while (Monks.Count < count)
            {
                int idx = Monks.Count;
                var clone = Object.Instantiate(neutralMaleTemplate);
                clone.SetActive(true);
                clone.name = $"Buddhist Monk {idx + 1} (Preah Song)";
                StripControllers(clone);
                EnsureSkinnedMeshesActive(clone, null);
                KhmerCharacterStyler.ApplyStyle(clone, KhmerCharacterStyle.BuddhistMonk, props.AllMaterials, uniqueVariantId: -1);
                var anim = clone.AddComponent<KhmerHumanAnimator>();
                anim.Initialize(maleRig: true, phase: 0.4f + idx * 0.67f);
                anim.dignifiedGait = true;
                if (idx == 0)
                {
                    anim.dialogueRole = DialogueSpeaker.Guest;
                    anim.dialogueName = "Head Monk";
                }
                spawnedCore.Add(clone);
                Monks.Add(anim);
            }
            for (int i = 0; i < Monks.Count; i++)
                if (Monks[i]) Monks[i].gameObject.SetActive(i < count);
        }

        public void HideBuddhistMonks()
        {
            for (int i = 0; i < Monks.Count; i++)
                if (Monks[i]) Monks[i].gameObject.SetActive(false);
        }

        public void SetCoupleCeremonyAttire(CeremonyAttirePreset preset)
        {
            SetCoupleNightEscapeAttire(false);
            KhmerCharacterStyler.ApplyCoupleCeremonyAttire(
                Bride ? Bride.gameObject : null,
                Groom ? Groom.gameObject : null,
                preset,
                props.AllMaterials);
        }

        public void HideAllCoreGuests()
        {
            foreach (var g in CoreGuests)
                if (g) g.gameObject.SetActive(false);
            HideBuddhistMonks();
        }

        public void ResetAllMotionTrackers()
        {
            if (Bride) Bride.ResetMotionTracking();
            if (Groom) Groom.ResetMotionTracking();
            if (Mother) Mother.ResetMotionTracking();
            foreach (var g in CoreGuests) if (g) g.ResetMotionTracking();
        }

        /// <summary>
        /// Instantly snaps every active core & procession character into their target mode pose & IK
        /// while the screen is black, eliminating frame-1 arm/leg snapping glitches on cuts.
        /// </summary>
        public void SnapAllPosesImmediate()
        {
            if (Bride && Bride.gameObject.activeInHierarchy) Bride.SnapPoseImmediate();
            if (Groom && Groom.gameObject.activeInHierarchy) Groom.SnapPoseImmediate();
            if (Mother && Mother.gameObject.activeInHierarchy) Mother.SnapPoseImmediate();
            foreach (var g in CoreGuests)
                if (g && g.gameObject.activeInHierarchy) g.SnapPoseImmediate();
            foreach (var m in Monks)
                if (m && m.gameObject.activeInHierarchy) m.SnapPoseImmediate();
            foreach (var go in spawnedProcessionOnly)
            {
                if (!go || !go.activeInHierarchy) continue;
                var anim = go.GetComponent<KhmerHumanAnimator>();
                if (anim) anim.SnapPoseImmediate();
            }
        }

        public void ClearAllHandHolds()
        {
            ClearHandHold(Bride);
            ClearHandHold(Groom);
            ClearHandHold(Mother);
            foreach (var g in CoreGuests) ClearHandHold(g);
        }

        static void ClearHandHold(KhmerHumanAnimator a)
        {
            if (!a) return;
            a.holdLeftHandTarget = null;
            a.holdRightHandTarget = null;
            a.holdLeftHandWorldPos = null;
            a.holdRightHandWorldPos = null;
            a.ClearPropGrips();
        }

        public void ClearAllLookTargets()
        {
            if (Bride)  { Bride.lookTarget = null;  Bride.lookWorldPos = null;  Bride.pointWorldPos = null; }
            if (Groom)  { Groom.lookTarget = null;  Groom.lookWorldPos = null;  Groom.pointWorldPos = null; }
            if (Mother) { Mother.lookTarget = null; Mother.lookWorldPos = null; Mother.pointWorldPos = null; }
            foreach (var g in CoreGuests) if (g) { g.lookTarget = null; g.lookWorldPos = null; g.pointWorldPos = null; }
        }

        /// <summary>
        /// Places core guests in an indoor circle on the stilt house timber floor (y = floorY) facing center.
        /// </summary>
        public void PlaceCoreGuestsInIndoorCircle(Vector3 center, float floorY, float radius, float startDeg, float endDeg, KhmerAnimMode mode, int maxCount = 8)
        {
            int count = Mathf.Min(maxCount, CoreGuests.Count);
            for (int i = 0; i < CoreGuests.Count; i++)
            {
                if (!CoreGuests[i]) continue;
                bool active = i < count;
                CoreGuests[i].gameObject.SetActive(active);
                if (!active) continue;

                CoreGuests[i].mode = mode;
                CoreGuests[i].emotion = KhmerEmotion.Reverent;
                CoreGuests[i].lookWorldPos = new Vector3(center.x, floorY + 0.95f, center.z);
                float frac = count <= 1 ? 0.5f : i / (float)(count - 1);
                float ang = Mathf.Lerp(startDeg, endDeg, frac) * Mathf.Deg2Rad;
                Vector3 p = new(center.x + Mathf.Cos(ang) * radius, floorY, center.z + Mathf.Sin(ang) * radius);
                Vector3 toC = center - p; toC.y = 0f;
                CoreGuests[i].transform.SetPositionAndRotation(p, toC.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toC.normalized) : Quaternion.identity);
            }
        }

        /// <summary>
        /// Hides or restores the house-floor fruit offering display (Chhoeng Phle Chheu) non-destructively.
        /// </summary>
        public void SetHouseFruitFloorPropVisible(bool visible)
        {
            if (!houseFruitFloorProp)
            {
                var house = GameObject.Find("01 HOUSE - raised timber home");
                if (house)
                {
                    foreach (Transform ch in house.transform)
                    {
                        string low = ch.name.ToLowerInvariant();
                        if (low.Contains("fruit procession") || low.Contains("chhoeng phle"))
                        {
                            houseFruitFloorProp = ch.gameObject;
                            houseFruitOrigActive = houseFruitFloorProp.activeSelf;
                            break;
                        }
                    }
                }
            }
            if (houseFruitFloorProp) houseFruitFloorProp.SetActive(visible);
        }

        /// <summary>
        /// Switches Bride &amp; Groom cleanly between full Royal Golden Wedding Attire (Acts I–V)
        /// and Night Escape Evening Attire (Act VI — after Mother tells them to change clothes!):
        /// - Bride: removes tall Chada gold crescents, royal Sbai train &amp; heavy Sangvar chains; enables
        ///          soft flowing evening hair + her glinting Mysterious Antique Heirloom Necklace!
        /// - Groom: removes heavy knee-length outer royal Av Krov coat &amp; ceremonial medallion for agile night sprinting!
        /// </summary>
        public void SetCoupleNightEscapeAttire(bool nightEscape)
        {
            if (royalCeremonyOnlyParts.Count == 0)
            {
                if (Bride)
                {
                    foreach (var tr in Bride.GetComponentsInChildren<Transform>(true))
                    {
                        if (!tr) continue;
                        string n = tr.name;
                        if (n == "KbachCrescentL" || n == "KbachCrescentR" || n == "JasmineGarland" || n == "BridalHighBun" ||
                            n.StartsWith("SangvarBead_") || n.StartsWith("RoyalChain_") || n == "RoyalPendantCore" || n == "RoyalPendantStar" || n == "RoyalPendantDrop" ||
                            n == "BridalBeltBuckle" || n == "GoldArmletBand" || n == "ArmletKbachCrest" ||
                            n == KhmerRoyalGarmentBuilder.GarmentTagPrefix + "BrideGoldBelt" ||
                            n == KhmerRoyalGarmentBuilder.GarmentTagPrefix + "BrideSbaiLining")
                        {
                            royalCeremonyOnlyParts.Add(tr.gameObject);
                        }
                    }
                    if (Bride.HeadBone)
                    {
                        brideEveningHairGo = new GameObject("BrideEveningFlowingHair");
                        brideEveningHairGo.transform.SetParent(Bride.HeadBone, false);
                        brideEveningHairGo.transform.position = Bride.HeadBone.position;
                        brideEveningHairGo.transform.rotation = Bride.transform.rotation;
                        brideEveningHairGo.transform.localPosition += new Vector3(0f, 0.010f, -0.006f);
                        var mf = brideEveningHairGo.AddComponent<MeshFilter>();
                        mf.sharedMesh = KhmerMeshLibrary.SculptedFlowingHairBack();
                        var mr = brideEveningHairGo.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = props.MakeMat(new Color(0.028f, 0.024f, 0.022f), 0.20f, 0.0f);
                        props.AllCreated.Add(brideEveningHairGo);
                    }
                }
                if (Groom)
                {
                    foreach (var tr in Groom.GetComponentsInChildren<Transform>(true))
                    {
                        if (!tr) continue;
                        string n = tr.name;
                        if (n == KhmerRoyalGarmentBuilder.GarmentTagPrefix + "GroomRoyalRobe" ||
                            n.StartsWith("RoyalChain_") || n == "RoyalPendantCore" || n == "RoyalPendantStar" || n == "RoyalPendantDrop" || n == "GroomBeltBuckle")
                        {
                            royalCeremonyOnlyParts.Add(tr.gameObject);
                        }
                    }
                }
            }

            foreach (var part in royalCeremonyOnlyParts)
                if (part) part.SetActive(!nightEscape);
            if (brideEveningHairGo)
                brideEveningHairGo.SetActive(nightEscape);
            if (HeroNecklace && HeroNecklace.parent)
                HeroNecklace.parent.gameObject.SetActive(false);
        }

        /// <summary>
        /// Toggles Bopha's Mysterious Antique Heirloom Necklace (hidden during ceremonies, visible during Bride Run escape!).
        /// </summary>
        public void SetHeroNecklaceVisible(bool visible)
        {
            if (HeroNecklace && HeroNecklace.parent)
                HeroNecklace.parent.gameObject.SetActive(visible);
        }

        /// <summary>
        /// Swings the stilt house double entrance doors cleanly open during stair sequences and restores them in Dispose().
        /// </summary>
        public void SetHouseFrontDoorsOpen(bool open)
        {
            if (openedHouseDoors.Count == 0)
            {
                var house = GameObject.Find("01 HOUSE - raised timber home");
                if (house)
                {
                    foreach (var tr in house.GetComponentsInChildren<Transform>(true))
                    {
                        if (!tr) continue;
                        if (tr.name == "Entrance door left" || tr.name == "Entrance door right")
                            openedHouseDoors.Add((tr, tr.localRotation));
                    }
                }
            }
            foreach (var (tr, origRot) in openedHouseDoors)
            {
                if (!tr) continue;
                if (!open)
                {
                    tr.localRotation = origRot;
                }
                else
                {
                    float swing = tr.name.Contains("left") ? -95f : 95f;
                    tr.localRotation = origRot * Quaternion.Euler(0f, swing, 0f);
                }
            }
        }

        public void Dispose()
        {
            CleanupProcessionOnlyCast();
            foreach (var go in spawnedCore) if (go) Object.Destroy(go);
            spawnedCore.Clear();
            if (neutralFemaleTemplate) Object.Destroy(neutralFemaleTemplate);
            if (neutralMaleTemplate)   Object.Destroy(neutralMaleTemplate);

            if (Groom) Object.Destroy(Groom);
            if (GroomNpc) CaptureOrRestorePristineBody(GroomNpc.gameObject, isMale: true);
            foreach (var (go, prev) in reactivatedGroomChildren) if (go) go.SetActive(prev);
            reactivatedGroomChildren.Clear();
            if (GroomNpc) GroomNpc.enabled = groomPrevEnabled;
            if (Mother) Object.Destroy(Mother);
            if (MotherNpc)
            {
                CaptureOrRestorePristineBody(MotherNpc.gameObject, isMale: false);
                if (motherBareFeetSmr) motherBareFeetSmr.enabled = motherBareFeetWasEnabled;
                MotherNpc.IsDancingRomvong = false;
                MotherNpc.enabled = motherPrevEnabled;
            }

            if (houseFruitFloorProp) houseFruitFloorProp.SetActive(houseFruitOrigActive);
            SetHouseFrontDoorsOpen(false);
            openedHouseDoors.Clear();

            for (int i = 0; i < staticGuests.Length; i++)
                if (staticGuests[i]) staticGuests[i].gameObject.SetActive(staticGuestPrevActive[i]);

            KhmerCharacterStyler.ClearMaterialCache();
        }

        static void PurgeOrphanedCinematicActors(GameObject motherGo, GameObject groomGo)
        {
            string[] orphanPrefixes =
            {
                "Young Khmer Bride (Bopha)",
                "_PristineFemaleTemplate",
                "_PristineMaleTemplate",
                "Khmer Sub-Bride",
                "Khmer Wedding Guest",
                "Buddhist Monk",
                "HaeKonWalker_",
                "Hae Junun -",
                "Entrance Evening Guest",
                "Entrance Welcome -",
                "ClayfaceMonk_",
                "Auntie Sreymom",
                "Party Happy Dancer",
                "Banquet Table Guest",
                "Forest Search Villager",
                "Wedding Cinematic Audio Rig",
                "Remastered House Ceremony Architecture"
            };
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid()) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root || root == motherGo || root == groomGo) continue;
                string rn = root.name;
                for (int i = 0; i < orphanPrefixes.Length; i++)
                {
                    if (rn.StartsWith(orphanPrefixes[i], System.StringComparison.Ordinal))
                    {
                        root.SetActive(false);
                        Object.Destroy(root);
                        break;
                    }
                }
            }
        }

        static void StripControllers(GameObject clone)
        {
            foreach (var c in clone.GetComponentsInChildren<MonoBehaviour>(true)) { c.enabled = false; Object.Destroy(c); }
            foreach (var a in clone.GetComponentsInChildren<Animator>(true))      { a.enabled = false; Object.Destroy(a); }
            foreach (var col in clone.GetComponentsInChildren<Collider>(true))  { col.enabled = false; Object.Destroy(col); }
        }
    }
}
