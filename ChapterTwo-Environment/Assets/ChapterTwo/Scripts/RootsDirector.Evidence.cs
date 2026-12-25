using System.Collections.Generic;
using UnityEngine;
using ThatNight.ChapterOne;
using S = ThatNight.ChapterOne.SiteLayout;
using V = UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum Focus { None, Letter, Entrance, Case, Bedroom, Journal, Save, Necklace, Opening, Chest, Ammo }
        Focus focus, dragging;
        bool foundLetter, openedCase, readDiary;
        string lastObjectiveTask;
        float objectiveFlash;
        Transform leftDoor, rightDoor, roomDoor, lid, envelope, box;
        float entrance, bedroom, lidAngle, lineEnd;

        sealed class LootChest
        {
            public int id;
            public string label;
            public Focus key = Focus.Chest;
            public bool isGiftCase;
            public Transform root;
            public Transform lid;
            public float openAngle = 94f;
            public float fraction;        // 0 = closed, 1 = fully open
            public float dragStart;
            public bool dragOpening;
            public bool isOpen;
            public bool gliding;
            public float glideTarget;
            public float glideSpeed;
            public float openTimer;
            public V handleLocal;

            public void Apply()
            {
                if (!lid) return;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));
                lid.localEulerAngles = V.right * (openAngle * e);
            }

            public V WorldAim() => root ? root.TransformPoint(handleLocal) : V.zero;

            public V WorldLatch()
            {
                if (!lid || !root) return WorldAim();
                // Ride the front latch edge of the hinged lid as it swings open/closed (clamped so wrist stays natural).
                float clamped = Mathf.Min(64f, openAngle * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction)));
                V closedOffset = root.TransformPoint(handleLocal) - lid.position;
                V localOff = lid.parent ? lid.parent.InverseTransformVector(closedOffset) : closedOffset;
                V rotated = Quaternion.Euler(clamped, 0f, 0f) * localOff;
                return lid.parent ? lid.parent.TransformPoint(lid.localPosition + rotated) : lid.position + rotated;
            }
        }

        sealed class AmmoPickup
        {
            public int id;
            public Transform root;
            public int amount = 6;
            public bool collected;
            public System.Func<bool> isAccessible;
            public V WorldAim() => root ? root.position + V.up * .025f : V.zero;
        }

        readonly List<LootChest> chests = new();
        readonly List<AmmoPickup> ammoPickups = new();
        LootChest caseChest, hoveredChest, activeBox;
        AmmoPickup hoveredAmmo, handlingAmmo;
        Material ammoBrassMat, ammoCopperMat, ammoTrayMat, chestWoodMat, chestTrimMat;

        sealed class HingeOpening
        {
            public string label;
            public Focus key;
            public Transform panelA, panelB;
            public float openAngleA, openAngleB;
            public V anchorLocalOffset;
            public float fraction;        // 0 = closed, 1 = fully open
            public float dragStart;
            public bool dragOpening;
            public bool isOpen;
            public bool gliding;
            public float glideTarget;
            public float glideSpeed;
            public float openTimer;
            public bool isWindow;

            public void Apply()
            {
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));
                if (panelA) panelA.localRotation = Quaternion.Euler(0f, openAngleA * e, 0f);
                if (panelB) panelB.localRotation = Quaternion.Euler(0f, openAngleB * e, 0f);
            }

            public V WorldCenter()
            {
                if (panelA && panelB)
                    return (panelA.TransformPoint(anchorLocalOffset) + panelB.TransformPoint(new V(-anchorLocalOffset.x, anchorLocalOffset.y, anchorLocalOffset.z))) * 0.5f;
                if (panelA)
                    return panelA.TransformPoint(anchorLocalOffset);
                return V.zero;
            }

            public bool OwnsTransform(Transform t)
            {
                if (!t) return false;
                if (panelA && (t == panelA || t.IsChildOf(panelA))) return true;
                if (panelB && (t == panelB || t.IsChildOf(panelB))) return true;
                return false;
            }
        }

        readonly List<HingeOpening> openings = new();
        HingeOpening entranceOpening, bedroomOpening, hoveredOpening, activeOpening;

        // Auto-move into ideal hand reach when player holds LMB on an out-of-range interactable
        Focus pendingApproachFocus = Focus.None;
        HingeOpening pendingApproachOpening;
        LootChest pendingApproachBox;
        float pendingApproachTimer;
        float pendingApproachBestDist;
        float pendingApproachStuckTimer;
        const float PanelReach=.54f;
        static float ApproachDistance(Focus item)=>item switch
        {
            Focus.Letter=>.49f,
            Focus.Case=>.66f,
            Focus.Chest=>.76f,
            Focus.Ammo=>1.05f,
            Focus.Save=>2.95f,
            Focus.Journal=>2.95f,
            Focus.Necklace=>1.25f,
            _=>.79f
        };

        const float OpeningHoldThreshold = 0.40f;  // >= 40% completes full open/close; < 40% fails & swings back
        const float OpeningDragSpeed     = 0.22f;  // Slow, heavy aged Cambodian hardwood manual push/pull (~1.8s to hit 40%)
        const float OpeningGlideSpeed    = 0.24f;  // Slow weighty swing to finish opening/closing (~2.5s)
        const float OpeningFailSpeed     = 0.28f;  // Heavy fall-back swing when released under 40%
        const float OpeningAutoCloseSec  = 60.0f;  // Automatically closes itself after 1 minute left open
        const float OpeningAutoCloseSpd  = 0.18f;  // Very slow, eerie self-closing timber glide (~5.5s)

        V Aim(Focus item) => item switch
        {
            Focus.Save => ledger ? ledger.position : V.zero,
            Focus.Necklace => jewel ? jewel.position : V.zero,
            Focus.Letter => envelope ? envelope.position : V.zero,
            Focus.Entrance => entranceOpening != null ? entranceOpening.WorldCenter() : S.HousePoint(new V(0, 3.55f, -6.25f)),
            Focus.Bedroom => bedroomOpening != null ? bedroomOpening.WorldCenter() : S.HousePoint(new V(-3.75f, 3.52f, 1)),
            Focus.Opening => (activeOpening ?? hoveredOpening)?.WorldCenter() ?? V.zero,
            Focus.Chest => (activeBox ?? hoveredChest)?.WorldAim() ?? V.zero,
            Focus.Ammo => (handlingAmmo ?? hoveredAmmo)?.WorldAim() ?? V.zero,
            Focus.Case => caseChest != null ? caseChest.WorldAim() : (box ? box.position + V.up * .08f : V.zero),
            _ => diary ? diary.position + V.up * .04f : V.zero
        };

        void EnsurePanelCollider(Transform panel, V fallbackCenter, V fallbackSize)
        {
            if (!panel) return;
            foreach (var col in panel.GetComponentsInChildren<Collider>(true)) col.enabled = true;
            if (!panel.GetComponentInChildren<Collider>(true))
            {
                var bc = panel.gameObject.AddComponent<BoxCollider>();
                bc.center = fallbackCenter;
                bc.size = fallbackSize;
            }
        }

        void EnsureLootMaterials()
        {
            if (ammoBrassMat) return;
            ammoBrassMat = new Material(Shader.Find("Standard")) { name = "AmmoBrass", color = new Color(.88f, .70f, .26f) };
            ammoBrassMat.SetFloat("_Metallic", .78f);
            ammoBrassMat.SetFloat("_Glossiness", .62f);
            ammoCopperMat = new Material(Shader.Find("Standard")) { name = "AmmoCopper", color = new Color(.78f, .44f, .24f) };
            ammoCopperMat.SetFloat("_Metallic", .72f);
            ammoCopperMat.SetFloat("_Glossiness", .58f);
            ammoTrayMat = new Material(Shader.Find("Standard")) { name = "AmmoTray", color = new Color(.14f, .15f, .14f) };
            ammoTrayMat.SetFloat("_Glossiness", .18f);
            chestWoodMat = new Material(Shader.Find("Standard")) { name = "ChestWood", color = new Color(.25f, .15f, .09f) };
            chestWoodMat.SetFloat("_Glossiness", .20f);
            chestTrimMat = new Material(Shader.Find("Standard")) { name = "ChestTrim", color = new Color(.64f, .50f, .24f) };
            chestTrimMat.SetFloat("_Metallic", .62f);
            chestTrimMat.SetFloat("_Glossiness", .48f);
            if (Application.isPlaying)
            {
                villageMats.Add(ammoBrassMat);
                villageMats.Add(ammoCopperMat);
                villageMats.Add(ammoTrayMat);
                villageMats.Add(chestWoodMat);
                villageMats.Add(chestTrimMat);
            }
        }

        // Builds or binds a visible 6-round 9mm brass bullet tray (2x3 upright cartridges) inside a box or on a closet shelf.
        AmmoPickup CreateAmmoPack(int id, Transform parent, V localPos, Quaternion localRot, int amount, System.Func<bool> isAccessible)
        {
            string packName = "AmmoPack_6x9mm_" + id;
            var existing = parent ? parent.Find(packName) : null;
            if (existing)
            {
                existing.gameObject.SetActive(true);
                existing.localPosition = localPos;
                existing.localRotation = localRot;
                var bound = new AmmoPickup
                {
                    id = id,
                    root = existing,
                    amount = amount,
                    collected = false,
                    isAccessible = isAccessible
                };
                ammoPickups.Add(bound);
                return bound;
            }

            EnsureLootMaterials();
            var pack = Node(parent, packName, localPos);
            pack.localRotation = localRot;

            // Compact dark cartridge tray holding 6 upright gleaming 9mm brass bullets
            Box(pack, new V(0f, .009f, 0f), new V(.096f, .018f, .064f), ammoTrayMat);
            for (int r = 0; r < 2; r++)
            for (int c = 0; c < 3; c++)
            {
                float bx = (c - 1) * .026f;
                float bz = (r - 0.5f) * .026f;
                // Brass casing
                var casing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                casing.name = "BulletCase";
                SafeDestroy(casing.GetComponent<Collider>());
                casing.transform.SetParent(pack, false);
                casing.transform.localPosition = new V(bx, .027f, bz);
                casing.transform.localScale = new V(.0135f, .016f, .0135f);
                var cmr = casing.GetComponent<Renderer>();
                cmr.sharedMaterial = ammoBrassMat;
                cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Copper round-nose tip
                var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                tip.name = "BulletTip";
                SafeDestroy(tip.GetComponent<Collider>());
                tip.transform.SetParent(pack, false);
                tip.transform.localPosition = new V(bx, .044f, bz);
                tip.transform.localScale = new V(.0125f, .015f, .0125f);
                var tmr = tip.GetComponent<Renderer>();
                tmr.sharedMaterial = ammoCopperMat;
                tmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var r in pack.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var pickup = new AmmoPickup
            {
                id = id,
                root = pack,
                amount = amount,
                collected = false,
                isAccessible = isAccessible
            };
            ammoPickups.Add(pickup);
            return pickup;
        }

        // Replaces or binds an exact-bounds hollow hinged wooden box for a bedroom travel chest.
        LootChest ConvertToOpenableChest(int id, Transform sourceChest, string label, bool withSixAmmo, int ammoId)
        {
            if (!sourceChest) return null;

            var mf = sourceChest.GetComponent<MeshFilter>();
            var mr = sourceChest.GetComponent<MeshRenderer>();
            Bounds b = mf && mf.sharedMesh ? mf.sharedMesh.bounds : new Bounds(new V(0f, .24f, 0f), new V(.74f, .48f, .44f));
            float h = Mathf.Clamp(b.size.y, .28f, .72f);
            float d = Mathf.Clamp(b.size.z, .28f, .72f);
            float baseH = h * .76f;
            float floorY = b.min.y;

            var existingOpenable = sourceChest.Find(label + " Openable");
            if (existingOpenable)
            {
                if (mr) mr.enabled = false;
                var existingLid = existingOpenable.Find("ChestLidHinge");
                if (existingLid) existingLid.localRotation = Quaternion.identity;
                var boundChest = new LootChest
                {
                    id = id,
                    label = label,
                    key = Focus.Chest,
                    root = existingOpenable,
                    lid = existingLid,
                    openAngle = 94f,
                    fraction = 0f,
                    isOpen = false,
                    handleLocal = new V(b.center.x, floorY + baseH, b.center.z - d * .42f)
                };
                chests.Add(boundChest);
                if (withSixAmmo)
                {
                    CreateAmmoPack(ammoId, existingOpenable, new V(b.center.x, floorY + .038f, b.center.z),
                        Quaternion.Euler(0f, 18f, 0f), 6, () => boundChest.fraction > .35f);
                }
                return boundChest;
            }

            EnsureLootMaterials();
            Material wood = mr && mr.sharedMaterial ? mr.sharedMaterial : chestWoodMat;
            if (mr) mr.enabled = false;
            foreach (var col in sourceChest.GetComponents<Collider>()) col.enabled = false;

            float w = Mathf.Clamp(b.size.x, .36f, 1.05f);
            float lidH = h * .24f;
            float wall = .034f;

            var chestRoot = Node(sourceChest, label + " Openable", V.zero);
            // Solid floor & 4 hollow timber walls so opening the lid visibly reveals the inside!
            Box(chestRoot, new V(b.center.x, floorY + wall * .5f, b.center.z), new V(w, wall, d), wood);
            Box(chestRoot, new V(b.center.x, floorY + baseH * .5f, b.center.z - (d - wall) * .5f), new V(w, baseH, wall), wood);
            Box(chestRoot, new V(b.center.x, floorY + baseH * .5f, b.center.z + (d - wall) * .5f), new V(w, baseH, wall), wood);
            Box(chestRoot, new V(b.center.x - (w - wall) * .5f, floorY + baseH * .5f, b.center.z), new V(wall, baseH, d - wall * 2f), wood);
            Box(chestRoot, new V(b.center.x + (w - wall) * .5f, floorY + baseH * .5f, b.center.z), new V(wall, baseH, d - wall * 2f), wood);
            // Brass corner accent bands & front lock plate
            Box(chestRoot, new V(b.center.x, floorY + baseH - .03f, b.center.z - d * .5f - .005f), new V(.085f, .055f, .012f), chestTrimMat);
            var colBox = chestRoot.gameObject.AddComponent<BoxCollider>();
            colBox.center = new V(b.center.x, floorY + baseH * .5f, b.center.z);
            colBox.size = new V(w, baseH, d);

            // Hinged wooden lid pivoted along rear wall (+Z) so it swings cleanly open upward toward the wall!
            var chestLid = Node(chestRoot, "ChestLidHinge", new V(b.center.x, floorY + baseH, b.center.z + d * .5f));
            Box(chestLid, new V(0f, lidH * .5f, -d * .5f), new V(w + .01f, lidH, d + .01f), wood);
            Box(chestLid, new V(0f, .016f, -d - .006f), new V(.072f, .036f, .014f), chestTrimMat);

            foreach (var r in chestRoot.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var chest = new LootChest
            {
                id = id,
                label = label,
                key = Focus.Chest,
                root = chestRoot,
                lid = chestLid,
                openAngle = 94f,
                fraction = 0f,
                isOpen = false,
                handleLocal = new V(b.center.x, floorY + baseH, b.center.z - d * .42f)
            };
            chests.Add(chest);

            if (withSixAmmo)
            {
                CreateAmmoPack(ammoId, chestRoot, new V(b.center.x, floorY + wall + .004f, b.center.z),
                    Quaternion.Euler(0f, 18f, 0f), 6, () => chest.fraction > .35f);
            }
            return chest;
        }

        int GetLootMask()
        {
            int mask = 0;
            foreach (var c in chests) if (!c.isGiftCase && c.isOpen) mask |= 1 << c.id;
            foreach (var a in ammoPickups) if (a.collected) mask |= 1 << (4 + a.id);
            return mask;
        }

        void ApplyLootMask(int mask)
        {
            foreach (var c in chests)
            {
                if (c.isGiftCase) continue;
                c.isOpen = (mask & (1 << c.id)) != 0;
                c.fraction = c.isOpen ? 1f : 0f;
                c.gliding = false;
                c.openTimer = 0f;
                c.Apply();
            }
            foreach (var a in ammoPickups)
            {
                a.collected = (mask & (1 << (4 + a.id))) != 0;
                if (a.root) a.root.gameObject.SetActive(!a.collected);
            }
        }

        void SetEvidence()
        {
            openings.Clear();
            chests.Clear();
            ammoPickups.Clear();
            entranceOpening = bedroomOpening = hoveredOpening = activeOpening = null;
            caseChest = hoveredChest = activeBox = pendingApproachBox = null;
            hoveredAmmo = handlingAmmo = null;

            foreach (string old in new[] { "Muddy footprints to forest", "Forest footprints to tree" })
            {
                var trail = yard.Find(old);
                if (trail) SafeDestroy(trail.gameObject);
            }

            // Remove the welcome table in front of the wedding entrance (and do not spawn the front post/envelope).
            var welcomeTable = yard.Find("Investigation layout/Interrupted reception/Welcome table");
            if (welcomeTable) welcomeTable.gameObject.SetActive(false);
            envelope = null;

            Transform familyDoor = null;
            Transform winL1 = null, winL2 = null, winR1 = null, winR2 = null;
            Transform houseRoot = yard.Find("01 HOUSE - raised timber home");
            var wardrobes = new List<Transform>();

            foreach (var tr in yard.GetComponentsInChildren<Transform>(true))
            {
                switch (tr.name)
                {
                    case "Wedding fruit procession offering display - Chhoeng Phle Chheu":
                    case "Staircase Landing Lantern":
                    case "Veranda Porch Eaves Lantern":
                    case "Welcome table":
                        tr.gameObject.SetActive(false); continue;
                    case "Entrance door left": leftDoor = tr; break;
                    case "Entrance door right": rightDoor = tr; break;
                    case "Bedroom door bridal": roomDoor = tr; break;
                    case "Bedroom door family": familyDoor = tr; break;
                    case "Window -1 shutter -1": winL1 = tr; break;
                    case "Window -1 shutter 1": winL2 = tr; break;
                    case "Window 1 shutter -1": winR1 = tr; break;
                    case "Window 1 shutter 1": winR2 = tr; break;
                    case "Teak wardrobe with louvered doors":
                        if (!houseRoot || tr.IsChildOf(houseRoot)) wardrobes.Add(tr);
                        continue;
                    default: continue;
                }
                tr.localRotation = Quaternion.identity;
            }

            // Register all interactive heavy doors & wooden window shutters (all support open + close + hold + 1-min auto-close!)
            if (leftDoor || rightDoor)
            {
                EnsurePanelCollider(leftDoor, new V(.54f, 0f, 0f), new V(1.08f, 2.25f, .09f));
                EnsurePanelCollider(rightDoor, new V(-.54f, 0f, 0f), new V(1.08f, 2.25f, .09f));
                entranceOpening = new HingeOpening
                {
                    label = "Front doors", key = Focus.Entrance,
                    panelA = leftDoor, panelB = rightDoor,
                    openAngleA = -94f, openAngleB = 94f,
                    anchorLocalOffset = new V(.46f, 0f, 0f)
                };
                openings.Add(entranceOpening);
            }
            if (roomDoor)
            {
                EnsurePanelCollider(roomDoor, new V(.59f, 1.12f, 0f), new V(1.17f, 2.23f, .08f));
                bedroomOpening = new HingeOpening
                {
                    label = "Bridal bedroom door", key = Focus.Bedroom,
                    panelA = roomDoor, openAngleA = -93f,
                    anchorLocalOffset = new V(.56f, 1.05f, 0f)
                };
                openings.Add(bedroomOpening);
            }
            if (familyDoor)
            {
                EnsurePanelCollider(familyDoor, new V(-.59f, 1.12f, 0f), new V(1.17f, 2.23f, .08f));
                openings.Add(new HingeOpening
                {
                    label = "Family bedroom door", key = Focus.Opening,
                    panelA = familyDoor, openAngleA = 93f,
                    anchorLocalOffset = new V(-.56f, 1.05f, 0f)
                });
            }
            if (winL1 || winL2)
            {
                EnsurePanelCollider(winL1, new V(.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                EnsurePanelCollider(winL2, new V(-.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                openings.Add(new HingeOpening
                {
                    label = "Wooden window", key = Focus.Opening, isWindow = true,
                    panelA = winL1, panelB = winL2,
                    openAngleA = 112f, openAngleB = -112f,
                    anchorLocalOffset = new V(.32f, 0f, 0f)
                });
            }
            if (winR1 || winR2)
            {
                EnsurePanelCollider(winR1, new V(.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                EnsurePanelCollider(winR2, new V(-.36f, 0f, 0f), new V(.72f, 1.25f, .08f));
                openings.Add(new HingeOpening
                {
                    label = "Wooden window", key = Focus.Opening, isWindow = true,
                    panelA = winR1, panelB = winR2,
                    openAngleA = 112f, openAngleB = -112f,
                    anchorLocalOffset = new V(.32f, 0f, 0f)
                });
            }

            // Register BOTH bedroom closets (Teak wardrobes) cleanly, restyle their interiors to match the
            // warm carved Cambodian teak wood exterior (replacing gray charcoal & disabling skybox sheen),
            // orient Bedroom 2's wardrobe into the room if it was facing the outer wall, and place 6 bullets in each!
            int closetAmmoIdx = 2;
            Material wardShelfMat = null, wardBackMat = null, wardTrimMat = null;
            for (int w = 0; w < wardrobes.Count; w++)
            {
                var ward = wardrobes[w];
                // Bedroom 2's wardrobe sits along the +X wall beside the dressing table (92.6 deg) & chest (90 deg):
                // orient its carved doors at 90 deg into the room (instead of 270 deg into the wall) and nudge
                // z from 1.09 to 0.62 so its back-left corner stays cleanly clear of the house's corner timber stud.
                if (ward.parent && ward.parent.name == "Bedroom 2 - family room")
                {
                    if (Mathf.Abs(Mathf.DeltaAngle(ward.localEulerAngles.y, 270f)) < 20f ||
                        Mathf.Abs(Mathf.DeltaAngle(ward.localEulerAngles.y, 90f)) < 20f)
                    {
                        ward.localRotation = Quaternion.Euler(0f, 90f, 0f);
                        if (ward.localPosition.z > .72f)
                            ward.localPosition = new V(ward.localPosition.x, ward.localPosition.y, .62f);
                    }
                }

                var d1 = ward.Find("Wardrobe door -1");
                var d2 = ward.Find("Wardrobe door 1");
                if (d1) d1.localRotation = Quaternion.identity;
                if (d2) d2.localRotation = Quaternion.identity;
                if (!d1 && !d2) continue;
                EnsurePanelCollider(d1, new V(.46f, 0f, 0f), new V(.92f, 1.95f, .07f));
                EnsurePanelCollider(d2, new V(-.46f, 0f, 0f), new V(.92f, 1.95f, .07f));

                // Convert cold gray interior back & shelves to rich warm Khmer teak wood matching the carved doors
                if (!wardShelfMat)
                {
                    var extMr = ward.GetComponent<Renderer>();
                    Material[] extMats = extMr ? extMr.sharedMaterials : null;
                    Material plankBase = extMats != null && extMats.Length > 0 && extMats[0] ? extMats[0] : null;
                    Material carvedBase = null;
                    if (extMats != null)
                    {
                        for (int m = 0; m < extMats.Length; m++)
                            if (extMats[m] && extMats[m].name.Contains("Carved")) { carvedBase = extMats[m]; break; }
                    }

                    wardShelfMat = plankBase ? new Material(plankBase) : new Material(Shader.Find("Standard"));
                    wardShelfMat.name = "WardrobeWoodShelf";
                    wardShelfMat.color = new Color(.56f, .28f, .15f);
                    wardShelfMat.mainTextureScale = new Vector2(1.0f, 1.6f);
                    wardShelfMat.SetFloat("_Metallic", 0f);
                    wardShelfMat.SetFloat("_Glossiness", .08f);
                    wardShelfMat.SetFloat("_SpecularHighlights", 0f);
                    wardShelfMat.SetFloat("_GlossyReflections", 0f);
                    wardShelfMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    wardShelfMat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");

                    wardBackMat = plankBase ? new Material(plankBase) : new Material(Shader.Find("Standard"));
                    wardBackMat.name = "WardrobeWoodBack";
                    wardBackMat.color = new Color(.48f, .25f, .14f);
                    wardBackMat.mainTextureScale = new Vector2(1.1f, 1.3f);
                    wardBackMat.SetFloat("_Metallic", 0f);
                    wardBackMat.SetFloat("_Glossiness", .08f);
                    wardBackMat.SetFloat("_SpecularHighlights", 0f);
                    wardBackMat.SetFloat("_GlossyReflections", 0f);
                    wardBackMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    wardBackMat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");

                    wardTrimMat = (carvedBase ?? plankBase) ? new Material(carvedBase ?? plankBase) : new Material(Shader.Find("Standard"));
                    wardTrimMat.name = "WardrobeWoodTrimMat";
                    wardTrimMat.color = new Color(.62f, .33f, .18f);
                    wardTrimMat.SetFloat("_Metallic", 0f);
                    wardTrimMat.SetFloat("_Glossiness", .12f);
                    wardTrimMat.SetFloat("_SpecularHighlights", 0f);
                    wardTrimMat.SetFloat("_GlossyReflections", 0f);
                    wardTrimMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    wardTrimMat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");

                    if (Application.isPlaying)
                    {
                        villageMats.Add(wardShelfMat);
                        villageMats.Add(wardBackMat);
                        villageMats.Add(wardTrimMat);
                    }
                }
                var interior = ward.Find("Wardrobe interior") ?? ward;
                var shelfTransforms = new List<Transform>();
                foreach (var rend in interior.GetComponentsInChildren<Renderer>(true))
                {
                    if (!rend) continue;
                    if (rend.name == "Wardrobe shelf")
                    {
                        rend.sharedMaterial = wardShelfMat;
                        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        shelfTransforms.Add(rend.transform);
                    }
                    else if (rend.name == "Interior back")
                    {
                        rend.sharedMaterial = wardBackMat;
                        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                // Remove legacy misaligned WardrobeWoodTrim and build exact-fit wooden interior joinery
                var oldTrim = interior.Find("WardrobeWoodTrim");
                if (oldTrim) SafeDestroy(oldTrim.gameObject);
                var trim = interior.Find("WardrobeWoodTrim_V2");
                if (trim) SafeDestroy(trim.gameObject);
                trim = Node(interior, "WardrobeWoodTrim_V2", V.zero);
                // Flush inner left & right teak wood walls matching the real cavity bounds (X=±0.54, Y=[0.30,2.20], Z=[-0.24,0.24])
                foreach (int s in new[] { -1, 1 })
                {
                    var sideWall = Box(trim, new V(s * .524f, 1.25f, 0f), new V(.032f, 1.88f, .47f), wardBackMat);
                    sideWall.name = "WardrobeSideWood";
                    var stile = Box(trim, new V(s * .495f, 1.25f, .216f), new V(.036f, 1.84f, .024f), wardTrimMat);
                    stile.name = "WardrobeInnerStile";
                }
                // Center vertical teak back batten for handcrafted wooden cabinetry depth
                var centerBatten = Box(trim, new V(0f, 1.25f, .219f), new V(.044f, 1.84f, .018f), wardTrimMat);
                centerBatten.name = "WardrobeBackBatten";
                // Exact-height wooden front molding lips & under-shelf support cleats derived directly from real shelves
                foreach (var sh in shelfTransforms)
                {
                    float sy = sh.localPosition.y;
                    var lip = Box(trim, new V(0f, sy - .002f, -.234f), new V(1.06f, .046f, .020f), wardTrimMat);
                    lip.name = "WardrobeShelfLip";
                    if (sy > .6f && sy < 1.8f)
                    {
                        foreach (int s in new[] { -1, 1 })
                        {
                            var cleat = Box(trim, new V(s * .498f, sy - .032f, 0f), new V(.022f, .024f, .44f), wardTrimMat);
                            cleat.name = "WardrobeShelfCleat";
                        }
                    }
                }
                foreach (var r in trim.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var wardOp = new HingeOpening
                {
                    label = "Teak wardrobe", key = Focus.Opening, isWindow = true,
                    panelA = d1, panelB = d2,
                    openAngleA = 104f, openAngleB = -104f,
                    anchorLocalOffset = new V(.38f, 0f, 0f)
                };
                openings.Add(wardOp);

                // Place 6 visible 9mm bullets on the eye-level shelf inside each of the 2 closets!
                if (closetAmmoIdx < 4)
                {
                    float shelfX = closetAmmoIdx == 2 ? -.16f : .16f;
                    CreateAmmoPack(closetAmmoIdx, interior, new V(shelfX, 1.224f, -.04f),
                        Quaternion.Euler(0f, closetAmmoIdx == 2 ? -14f : 16f, 0f), 6, () => wardOp.fraction > .25f);
                    closetAmmoIdx++;
                }
            }

            // Box #1 (Main hall table inside the house): reuse existing scene box or build it, with 6 visible bullets inside!
            var existingBox = yard.Find("Bopha's necklace case");
            if (existingBox)
            {
                box = existingBox;
                lid = box.Find("Hinge");
                if (lid)
                {
                    lid.localPosition = new V(0f, .086f, .12f);
                    lid.localRotation = Quaternion.identity;
                }
            }
            else
            {
                box = Node(yard, "Bopha's necklace case", S.HousePoint(new V(-.6f, 3.19f, .45f)));
                box.rotation = S.HouseRotation * Quaternion.Euler(0, 12, 0);
                Box(box, V.up * .034f, new V(.346f, .068f, .244f), velvet);
                Box(box, V.up * .07f, new V(.314f, .008f, .209f), paper);
                Box(box, V.up * .075f, new V(.279f, .006f, .181f), velvet);
                lid = Node(box, "Hinge", new V(0, .086f, .12f));
                Box(lid, new V(0, .02f, -.12f), new V(.35f, .04f, .244f), velvet);
                Box(lid, new V(0, -.001f, -.12f), new V(.25f, .004f, .14f), paper);
                Box(lid, new V(0, .012f, -.248f), new V(.052f, .042f, .01f), paper);
            }
            caseChest = new LootChest
            {
                id = -1,
                label = "Gift table box",
                key = Focus.Case,
                isGiftCase = true,
                root = box,
                lid = lid,
                openAngle = 108f,
                fraction = 0f,
                isOpen = false,
                handleLocal = new V(0f, .098f, -.124f)
            };
            chests.Add(caseChest);
            CreateAmmoPack(0, box, new V(0f, .068f, 0f), Quaternion.Euler(0f, 8f, 0f), 6, () => caseChest.fraction > .35f);

            // Box #2 (Side room / Bedroom 2 - family room): openable chest with 6 collectible bullets inside!
            // Box #3 (Bride's room / Bedroom 1 - bridal suite): openable chest, empty (nothing inside)!
            if (houseRoot)
            {
                var sideRoom = houseRoot.Find("Bedroom 2 - family room");
                var sideChest = sideRoom ? sideRoom.Find("Cameraman style travel chest") : null;
                if (sideChest) ConvertToOpenableChest(0, sideChest, "Family room box", withSixAmmo: true, ammoId: 1);

                var bridalRoom = houseRoot.Find("Bedroom 1 - bridal suite");
                var bridalChest = bridalRoom ? bridalRoom.Find("Cameraman style travel chest") : null;
                if (bridalChest) ConvertToOpenableChest(1, bridalChest, "Bridal room box", withSixAmmo: false, ammoId: -1);

                // Subtle cool moonlight interior bounce on the raised timber house floor so rooms stay moody yet legible.
                V[] spots = { new V(0f, 4.35f, -1.2f), new V(-3.75f, 4.35f, 4.2f), new V(3.75f, 4.35f, 4.2f) };
                for (int i = 0; i < spots.Length; i++)
                {
                    var existingMoon = yard.Find("HouseMoonBounce_" + i);
                    Light moonBounce = existingMoon ? existingMoon.GetComponent<Light>() : null;
                    if (!moonBounce)
                    {
                        moonBounce = Practical(S.HousePoint(spots[i]), new Color(.52f, .68f, .94f), .22f, 7.6f);
                        moonBounce.gameObject.name = "HouseMoonBounce_" + i;
                        moonBounce.transform.SetParent(yard, true);
                        moonBounce.renderMode = LightRenderMode.ForceVertex;
                    }
                    else
                    {
                        moonBounce.color = new Color(.52f, .68f, .94f);
                        moonBounce.intensity = .22f;
                        moonBounce.range = 7.6f;
                    }
                }
            }

            Show(festoons, false);
            Physics.SyncTransforms();
        }

        static readonly Focus[] propItems={Focus.Journal,Focus.Save,Focus.Necklace};

        Focus FindFocus()
        {
            Focus best = Focus.None;
            hoveredOpening = null;
            hoveredChest = null;
            hoveredAmmo = null;
            float score = 0f;
            V eye = view.transform.position;
            V fwd = view.transform.forward;

            // 0. Check accessible visible 6-ammo packs inside open boxes and closets first
            for (int i = 0; i < ammoPickups.Count; i++)
            {
                var ammo = ammoPickups[i];
                if (ammo.collected || !ammo.root || (ammo.isAccessible != null && !ammo.isAccessible())) continue;
                V d = ammo.WorldAim() - eye;
                float range = d.magnitude;
                if (range > 3.20f || range < .001f) continue;
                float dot = V.Dot(fwd, d / range);
                float minDot = range > 2.0f ? .93f : .87f;
                if (dot < minDot || dot <= score) continue;
                if (Physics.Raycast(eye, d / range, out var hit, range - .12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Transform h = hit.transform;
                    if (!h.name.Contains("Openable") && !h.name.Contains("gift reception") && !h.name.Contains("Wardrobe"))
                        continue;
                }
                best = Focus.Ammo;
                hoveredAmmo = ammo;
                score = dot + .08f; // Clear priority over open box rim/lid so bullets inside are always easy to grab
            }

            // 1. Check story/clue props (natural interaction ranges so player doesn't click across rooms/roads)
            foreach (var item in propItems)
            {
                if (item == Focus.Save && (shrineOffered || prayingAtShrine)) continue;
                if (item == Focus.Necklace && !inForest) continue;
                V d = Aim(item) - eye;
                float range = d.magnitude;
                float maxRange = item == Focus.Journal ? 2.95f : item == Focus.Save ? 3.25f : 3.80f;
                if (range > maxRange || range < .001f) continue;
                float dot = V.Dot(fwd, d / range);
                float minDot = range > 2.3f ? .91f : .84f;
                if (dot < minDot || dot <= score) continue;
                if (Physics.Raycast(eye, d / range, out var hit, range - .17f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    bool allowedHit = false;
                    for (Transform cur = hit.transform; cur != null; cur = cur.parent)
                    {
                        string cn = cur.name.ToLowerInvariant();
                        if (item == Focus.Journal && (cur == diary || cn.Contains("diary") || cn.Contains("canopy bed") || cn.Contains("bolster") || cn.Contains("mattress") || cn.Contains("pillow")))
                        {
                            allowedHit = true;
                            break;
                        }
                        if (item == Focus.Save && (cn.Contains("spirit house") || cn.Contains("shrine") || cn.Contains("rong preah") || cn.Contains("incense")))
                        {
                            allowedHit = true;
                            break;
                        }
                    }
                    if (!allowedHit) continue;
                }
                best = item; hoveredAmmo = null; score = dot;
            }

            // 1b. Check ALL hinged boxes/chests (main gift box + both bedroom chests — exact same open/close Door Rule!)
            for (int i = 0; i < chests.Count; i++)
            {
                var chest = chests[i];
                if (chest.gliding || !chest.root) continue;
                V d = chest.WorldAim() - eye;
                float range = d.magnitude;
                if (range > 3.80f || range < .001f) continue;
                float dot = V.Dot(fwd, d / range);
                float minDot = range > 2.2f ? .91f : .84f;
                if (dot < minDot || dot <= score) continue;
                if (Physics.Raycast(eye, d / range, out var hit, range - .14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Transform h = hit.transform;
                    bool own = h == chest.root || h.IsChildOf(chest.root) || (chest.isGiftCase && h.name.Contains("gift reception"));
                    if (!own) continue;
                }
                best = chest.key;
                hoveredChest = chest;
                hoveredAmmo = null;
                score = dot;
            }

            // 2. Check ALL interactive doors, wooden windows, and BOTH closets
            for (int i = 0; i < openings.Count; i++)
            {
                var op = openings[i];
                if (op.gliding) continue;

                V targetPos = op.WorldCenter();
                V d = targetPos - eye;
                float range = d.magnitude;
                if (range > 4.10f || range < 0.25f) continue;
                float dot = V.Dot(fwd, d / range);
                float minDot = range > 2.6f ? .90f : .80f;
                if (dot < minDot || dot <= score) continue;

                if (Physics.Raycast(eye, d / range, out var hit, range - .12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (!op.OwnsTransform(hit.transform)) continue;
                }
                best = op.key;
                hoveredOpening = op;
                hoveredChest = null;
                hoveredAmmo = null;
                score = dot;
            }
            return best;
        }

        void Say(string id)
        {
            var line = lines[id];
            story.SetCinematicSubtitle(ChapterTwoSpeaker.Protagonist, "Opharn", line.english, id);
            lineEnd = Time.time + Mathf.Max(story.GetVoiceDuration(id) + .24f, story.GetReadableDuration(line.english, id));
        }

        void SyncOpeningFloats()
        {
            if (entranceOpening != null) entrance = entranceOpening.fraction;
            if (bedroomOpening != null) bedroom = bedroomOpening.fraction;
        }

        // Kept compatible with ReviewClues() and Save/Load RestoreRecord()
        void Push(Focus item, float seconds)
        {
            var op = item == Focus.Entrance ? entranceOpening : item == Focus.Bedroom ? bedroomOpening : activeOpening;
            if (op == null) return;
            op.gliding = false;
            op.fraction = Mathf.Clamp01(op.fraction + seconds / .60f);
            op.isOpen = op.fraction >= 0.99f;
            op.openTimer = 0f;
            op.Apply();
            SyncOpeningFloats();
        }

        void BeginOpeningDrag(HingeOpening op)
        {
            if (op == null || op.gliding) return;
            activeOpening = op;
            panelReleased=false;
            player.LockAction(true);
            dragging = op.key;
            op.dragStart = op.fraction;
            op.dragOpening = !op.isOpen;
            op.openTimer = 0f;
            StartDoor(op);
        }

        void FinishOpeningDrag(bool autoTriggered)
        {
            var op = activeOpening;
            if (op == null)
            {
                dragging = Focus.None;
                return;
            }

            float target = op.dragOpening ? 1f : 0f;
            float moved = Mathf.Abs(op.fraction - op.dragStart);
            bool succeeded = autoTriggered || moved >= OpeningHoldThreshold;

            op.gliding = true;
            if (succeeded)
            {
                op.glideTarget = target;
                op.glideSpeed = OpeningGlideSpeed;
                // Keep heavy creak playing softly while gliding to full open/close
            }
            else
            {
                // Below 30% -> failed! Swing heavily back to original state
                op.glideTarget = op.dragStart >= 0.5f ? 1f : 0f;
                op.glideSpeed = OpeningFailSpeed;
                if (hingeAudio) hingeAudio.Stop();
                if (effects && doorStop) effects.PlayOneShot(doorStop, .28f);
            }

            activeOpening = null;
            dragging = Focus.None;
        }

        void TickOpenings(float dt)
        {
            for (int i = 0; i < openings.Count; i++)
            {
                var op = openings[i];
                if (op == activeOpening) continue;

                if (op.gliding)
                {
                    op.fraction = Mathf.MoveTowards(op.fraction, op.glideTarget, op.glideSpeed * dt);
                    op.Apply();
                    if (Mathf.Abs(op.fraction - op.glideTarget) <= 0.001f)
                    {
                        op.fraction = op.glideTarget;
                        op.isOpen = op.fraction >= 0.5f;
                        op.gliding = false;
                        op.openTimer = 0f;
                        op.Apply();
                        if (hingeAudio && hingeAudio.isPlaying) hingeAudio.Stop();
                        if (effects && doorStop)
                        {
                            effects.pitch = op.isOpen ? 0.85f : 0.72f;
                            effects.PlayOneShot(doorStop, op.isOpen ? .28f : .42f);
                            effects.pitch = 1f;
                        }
                    }
                }
                else if (op.isOpen && !review)
                {
                    // Auto-close after 1 minute (60s) of being left open with slow heavy eerie creak
                    op.openTimer += dt;
                    if (op.openTimer >= OpeningAutoCloseSec)
                    {
                        op.openTimer = 0f;
                        op.gliding = true;
                        op.glideTarget = 0f;
                        op.glideSpeed = OpeningAutoCloseSpd;
                        if (hingeAudio && doorCreak && !hingeAudio.isPlaying)
                        {
                            hingeAudio.clip = doorCreak;
                            hingeAudio.volume = 0.34f;
                            hingeAudio.pitch = op.isWindow ? 0.82f : 0.60f;
                            hingeAudio.time = 0.05f;
                            hingeAudio.Play();
                        }
                    }
                }
            }
            SyncOpeningFloats();
        }

        void SyncBoxFloats()
        {
            if (caseChest != null)
            {
                openedCase = caseChest.isOpen;
                lidAngle = caseChest.fraction;
            }
        }

        void BeginBoxDrag(LootChest chest)
        {
            if (chest == null || chest.gliding) return;
            activeBox = chest;
            player.LockAction(true);
            dragging = chest.key;
            chest.dragStart = chest.fraction;
            chest.dragOpening = !chest.isOpen;
            chest.openTimer = 0f;
            if (hingeAudio && doorCreak)
            {
                hingeAudio.clip = doorCreak;
                hingeAudio.volume = .38f;
                hingeAudio.pitch = .96f;
                hingeAudio.time = .015f + chest.fraction * .24f;
                hingeAudio.Play();
            }
            if (chest.fraction < .02f || chest.fraction > .98f)
                if (effects && doorStop) effects.PlayOneShot(doorStop, .24f);
        }

        void FinishBoxDrag(bool autoTriggered)
        {
            var chest = activeBox;
            if (chest == null)
            {
                dragging = Focus.None;
                return;
            }
            float target = chest.dragOpening ? 1f : 0f;
            float moved = Mathf.Abs(chest.fraction - chest.dragStart);
            bool succeeded = autoTriggered || moved >= OpeningHoldThreshold;

            chest.gliding = true;
            if (succeeded)
            {
                chest.glideTarget = target;
                chest.glideSpeed = OpeningGlideSpeed;
            }
            else
            {
                // Released under 40% -> failed! Lid falls heavily back shut (exact same rule as doors!)
                chest.glideTarget = chest.dragStart >= 0.5f ? 1f : 0f;
                chest.glideSpeed = OpeningFailSpeed;
                if (hingeAudio) hingeAudio.Stop();
                if (effects && doorStop) effects.PlayOneShot(doorStop, .28f);
            }
            activeBox = null;
            dragging = Focus.None;
        }

        void TickBoxes(float dt)
        {
            for (int i = 0; i < chests.Count; i++)
            {
                var c = chests[i];
                if (c == activeBox) continue;

                if (c.gliding)
                {
                    c.fraction = Mathf.MoveTowards(c.fraction, c.glideTarget, c.glideSpeed * dt);
                    c.Apply();
                    if (Mathf.Abs(c.fraction - c.glideTarget) <= 0.001f)
                    {
                        c.fraction = c.glideTarget;
                        c.isOpen = c.fraction >= 0.5f;
                        c.gliding = false;
                        c.openTimer = 0f;
                        c.Apply();
                        if (hingeAudio && hingeAudio.isPlaying) hingeAudio.Stop();
                        if (effects && doorStop)
                        {
                            effects.pitch = c.isOpen ? 0.92f : 0.78f;
                            effects.PlayOneShot(doorStop, c.isOpen ? .26f : .36f);
                            effects.pitch = 1f;
                        }
                    }
                }
                else if (c.isOpen && !review)
                {
                    // Auto-close after 1 minute (60s) left open, matching the exact door rule!
                    c.openTimer += dt;
                    if (c.openTimer >= OpeningAutoCloseSec)
                    {
                        c.openTimer = 0f;
                        c.gliding = true;
                        c.glideTarget = 0f;
                        c.glideSpeed = OpeningAutoCloseSpd;
                        if (hingeAudio && doorCreak && !hingeAudio.isPlaying)
                        {
                            hingeAudio.clip = doorCreak;
                            hingeAudio.volume = 0.28f;
                            hingeAudio.pitch = 0.88f;
                            hingeAudio.time = 0.05f;
                            hingeAudio.Play();
                        }
                    }
                }
            }
            SyncBoxFloats();
        }

        void Examine(Focus item)
        {
            switch (item)
            {
                case Focus.Save: OpenPanel(Panel.Save); break;
                case Focus.Necklace:
                    discovered = true;
                    break;
                case Focus.Letter:
                    foundLetter = true; Fx("BedsheetRustle", .26f); Say("Clue_Tent");
                    {
                        player.SetReading(true);
                        diaryUI.Letter("បងអូផាន់ សូមមើលក្នុងប្រអប់លើតុទទួលភ្ញៀវក្នុងផ្ទះ។ បុប្ផា",
                            "Brother Opharn, look inside the box on the gift table in the house.\n\nBopha");
                    }
                    break;
                case Focus.Ammo:
                    if (handlingAmmo != null && !handlingAmmo.collected)
                    {
                        handlingAmmo.collected = true;
                        if (handlingAmmo.root) handlingAmmo.root.gameObject.SetActive(false);
                        CollectAmmo(handlingAmmo.amount);
                    }
                    handlingAmmo = null;
                    break;
                case Focus.Journal:
                    player.SetReading(true); steps.Stop(); story.ClearCinematicSubtitle();
                    diaryUI.Open(); Fx("BedsheetRustle", .25f); break;
            }
        }

        void Interact()
        {
            float dt = Time.deltaTime;
            TickOpenings(dt);
            TickBoxes(dt);

            if (Time.time >= lineEnd && story.IsPlaying) story.ClearCinematicSubtitle();
            if (handling != Focus.None) { TickHandling(); return; }

            // Handle smooth auto-walk into exact hand range:
            // - Doors, windows, closets, and boxes require holding LMB while approaching
            // - Uses true radial closing-distance stuck detection so sliding against beds/tables never stalls the player
            if (pendingApproachFocus != Focus.None || pendingApproachOpening != null || pendingApproachBox != null)
            {
                bool needsHold = pendingApproachOpening != null || pendingApproachBox != null;
                bool userMoved = Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.1f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f;
                pendingApproachTimer += dt;
                if (userMoved || pendingApproachTimer > 1.85f || Cursor.lockState != CursorLockMode.Locked
                    || (needsHold && !Input.GetMouseButton(0)))
                {
                    pendingApproachFocus = Focus.None;
                    pendingApproachOpening = null;
                    pendingApproachBox = null;
                    handlingAmmo = null;
                    player.LockAction(false);
                }
                else
                {
                    V targetWorld = pendingApproachOpening != null
                        ? pendingApproachOpening.WorldCenter()
                        : pendingApproachBox != null ? pendingApproachBox.WorldAim() : Aim(pendingApproachFocus);
                    float stopDist = pendingApproachOpening != null
                        ? PanelReach
                        : pendingApproachBox != null ? ApproachDistance(pendingApproachBox.key) : ApproachDistance(pendingApproachFocus);
                    player.LockAction(true);
                    bool arrived = player.StepTowardPoint(targetWorld, stopDist, dt);
                    // Measure real horizontal distance closing (catches sideways collider sliding where Pace stays > 0!)
                    V gap = targetWorld - view.transform.position;
                    gap.y = 0f;
                    float curDist = gap.magnitude;
                    if (curDist < pendingApproachBestDist - 0.015f)
                    {
                        pendingApproachBestDist = curDist;
                        pendingApproachStuckTimer = 0f;
                    }
                    else
                    {
                        pendingApproachStuckTimer += dt;
                    }
                    if (!arrived && pendingApproachStuckTimer >= 0.22f)
                    {
                        float maxReachWhenBlocked = pendingApproachOpening != null ? 1.25f : 1.75f;
                        if (curDist <= maxReachWhenBlocked)
                        {
                            arrived = true;
                        }
                        else
                        {
                            pendingApproachFocus = Focus.None;
                            pendingApproachOpening = null;
                            pendingApproachBox = null;
                            handlingAmmo = null;
                            player.LockAction(false);
                            return;
                        }
                    }
                    if (arrived && switchT >= 1)
                    {
                        var opToUse = pendingApproachOpening;
                        var boxToUse = pendingApproachBox;
                        var focusToUse = pendingApproachFocus;
                        pendingApproachFocus = Focus.None;
                        pendingApproachOpening = null;
                        pendingApproachBox = null;
                        player.LockAction(false);
                        if (opToUse != null)
                        {
                            if (Input.GetMouseButton(0)) BeginOpeningDrag(opToUse);
                        }
                        else if (boxToUse != null)
                        {
                            if (Input.GetMouseButton(0)) BeginBoxDrag(boxToUse);
                        }
                        else if (focusToUse != Focus.None)
                        {
                            BeginHandling(focusToUse);
                        }
                    }
                    return;
                }
            }

            focus = player.Aiming ? Focus.None : FindFocus();
            if (player.Aiming) { hoveredOpening = null; hoveredChest = null; hoveredAmmo = null; }
            bool held = Input.GetMouseButton(0);

            if (!held && activeOpening != null)
                FinishOpeningDrag(autoTriggered: false);
            if (!held && activeBox != null)
                FinishBoxDrag(autoTriggered: false);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (activeOpening != null) FinishOpeningDrag(autoTriggered: false);
                if (activeBox != null) FinishBoxDrag(autoTriggered: false);
                player.LockAction(false);
                return;
            }

            // Start dragging any hovered door, window, or closet on Left-Click hold
            if (held && activeOpening == null && activeBox == null && hoveredOpening != null && switchT >= 1)
            {
                V d = hoveredOpening.WorldCenter() - view.transform.position;
                d.y = 0f;
                if (d.magnitude > PanelReach + .045f)
                {
                    pendingApproachOpening = hoveredOpening;
                    pendingApproachBox = null;
                    pendingApproachFocus = Focus.None;
                    pendingApproachTimer = 0f;
                    pendingApproachBestDist = d.magnitude;
                    pendingApproachStuckTimer = 0f;
                    return;
                }
                BeginOpeningDrag(hoveredOpening);
            }
            // Start dragging any hovered hinged box/chest on Left-Click hold (exact same Door Rule!)
            else if (held && activeOpening == null && activeBox == null && hoveredChest != null && switchT >= 1)
            {
                V d = hoveredChest.WorldAim() - view.transform.position;
                d.y = 0f;
                if (d.magnitude > ApproachDistance(hoveredChest.key) + .05f)
                {
                    pendingApproachBox = hoveredChest;
                    pendingApproachOpening = null;
                    pendingApproachFocus = Focus.None;
                    pendingApproachTimer = 0f;
                    pendingApproachBestDist = d.magnitude;
                    pendingApproachStuckTimer = 0f;
                    return;
                }
                BeginBoxDrag(hoveredChest);
            }

            if (activeOpening != null)
            {
                if (V.Distance(view.transform.position, activeOpening.WorldCenter()) > 3.05f)
                {
                    FinishOpeningDrag(autoTriggered: false);
                }
                else
                {
                    float goal = activeOpening.dragOpening ? 1f : 0f;
                    if (handTravel >= .92f || panelReleased)
                        activeOpening.fraction = Mathf.MoveTowards(activeOpening.fraction, goal, OpeningDragSpeed * dt);
                    activeOpening.Apply();
                    SyncOpeningFloats();

                    // Hit >= 40% drag threshold -> auto-complete full slow heavy open/close swing!
                    float moved = Mathf.Abs(activeOpening.fraction - activeOpening.dragStart);
                    if (moved >= OpeningHoldThreshold)
                    {
                        FinishOpeningDrag(autoTriggered: true);
                    }
                }
            }
            else if (activeBox != null)
            {
                if (V.Distance(view.transform.position, activeBox.WorldAim()) > 3.05f)
                {
                    FinishBoxDrag(autoTriggered: false);
                }
                else
                {
                    float goal = activeBox.dragOpening ? 1f : 0f;
                    if (handTravel >= .85f)
                        activeBox.fraction = Mathf.MoveTowards(activeBox.fraction, goal, OpeningDragSpeed * dt);
                    activeBox.Apply();
                    SyncBoxFloats();

                    // Hit >= 40% drag threshold -> auto-complete full smooth lid open/close swing (exact Door Rule!)
                    float moved = Mathf.Abs(activeBox.fraction - activeBox.dragStart);
                    if (moved >= OpeningHoldThreshold)
                    {
                        FinishBoxDrag(autoTriggered: true);
                    }
                }
            }
            else if (Input.GetMouseButtonDown(0) && handling == Focus.None && focus != Focus.None && hoveredOpening == null && hoveredChest == null && switchT >= 1)
            {
                // Spirit House save shrine and Bopha's Diary interact directly on click with ZERO stuck auto-walking!
                if (focus == Focus.Save)
                {
                    Examine(Focus.Save);
                    return;
                }
                if (focus == Focus.Journal)
                {
                    BeginHandling(Focus.Journal);
                    return;
                }
                // Other pickups (ammo, letter, necklace) trigger on a single click
                if (focus == Focus.Ammo) handlingAmmo = hoveredAmmo;
                V d = Aim(focus) - view.transform.position;
                d.y = 0f;
                if (d.magnitude > ApproachDistance(focus) + .05f)
                {
                    pendingApproachFocus = focus;
                    pendingApproachOpening = null;
                    pendingApproachBox = null;
                    pendingApproachTimer = 0f;
                    pendingApproachBestDist = d.magnitude;
                    pendingApproachStuckTimer = 0f;
                    return;
                }
                BeginHandling(focus);
            }

            if (activeOpening != null) focus = activeOpening.key;
            else if (activeBox != null) focus = activeBox.key;
            player.LockAction(activeOpening != null || activeBox != null || handling != Focus.None || interviewing || discovered);
        }

        // Clean main-task-only Chapter 2 progression (displayed inside the Map UI, never cluttering the main HUD):
        // 1. Go to the wedding place
        // 2. Investigate at the wedding
        // 3. Find the giant tree in the forest
        // 4. Investigate around the giant tree / Pick up Bopha's necklace
        (V point, string kh, string task) Objective()
        {
            V eye = view ? view.transform.position : Trailhead;

            // Main Task 4: At the giant tree
            if (inForest && sawJewel)
                return (jewel.position,
                    "រើសខ្សែករបស់បុប្ផា",
                    "Pick up Bopha's necklace");

            if (inForest && sawTree)
                return (jewel.position,
                    "ស៊ើបអង្កេតនៅដើមឈើធំ",
                    "Investigate around the giant tree");

            // Main Task 3: After reading Bopha's diary
            if (readDiary)
                return (inForest ? (worldTree ? worldTree.position : jewel.position) : WoodLine,
                    "ស្វែងរកដើមឈើធំក្នុងព្រៃ",
                    "Find the giant tree in the forest");

            // Main Task 1: Road approach to the wedding place
            if (!visitedGate && !foundLetter && !inForest)
                return (S.HousePosition + new V(0f, 0f, -15.5f),
                    "ទៅកាន់កន្លែងរោងការ",
                    "Go to the wedding place");

            // Main Task 2: Investigating at the wedding (single main objective, zero clue spoilers)
            return (S.HousePosition,
                "ស៊ើបអង្កេតកន្លែងរោងការ",
                "Investigate at the wedding");
        }

        Texture2D dotCursor;
        Texture2D EnsureDotCursor()
        {
            if (dotCursor) return dotCursor;
            const int s = 16;
            dotCursor = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d <= 3.2f)
                {
                    float a = Mathf.Clamp01((3.2f - d) * 1.4f);
                    px[y * s + x] = new Color32(252, 250, 245, (byte)(235 * a));
                }
                else if (d <= 4.6f)
                {
                    float a = Mathf.Clamp01((4.6f - d) * 0.8f);
                    px[y * s + x] = new Color32(10, 12, 16, (byte)(155 * a));
                }
                else px[y * s + x] = new Color32(0, 0, 0, 0);
            }
            dotCursor.SetPixels32(px);
            dotCursor.Apply(false, false);
            return dotCursor;
        }

        void DrawInvestigation(Color gold)
        {
            if (!visiting) DrawVitals();
            if (interviewing || showingLead || prayingAtShrine) return;
            if (!visiting)
            {
                var (_, _, task) = Objective();
                if (task != lastObjectiveTask)
                {
                    bool hadPrevious = !string.IsNullOrEmpty(lastObjectiveTask);
                    lastObjectiveTask = task;
                    if (hadPrevious) objectiveFlash = 3.6f;
                }
                if (objectiveFlash > 0f && Event.current.type == EventType.Repaint)
                    objectiveFlash = Mathf.MoveTowards(objectiveFlash, 0f, Time.deltaTime);

                DrawGunHUD();
                DrawMapHudChip();
            }

            float w = Screen.width, hgt = Screen.height;
            var target = activeOpening != null ? activeOpening.key : activeBox != null ? activeBox.key : (handling != Focus.None ? handling : focus);
            if (target != Focus.None)
            {
                // Compact, crisp Unity-style hand/grab cursor + subtle golden hold-progress micro-bar for hinged doors/windows/closets/boxes
                bool holdingCursor = activeOpening != null || activeBox != null || handling != Focus.None
                    || (Input.GetMouseButton(0) && (hoveredOpening != null || hoveredChest != null));
                var icon = holdingCursor ? grabIcon : openIcon;
                float size = Mathf.Clamp(hgt * .026f, 18f, 26f);
                if (icon) GUI.DrawTexture(new Rect((w - size) * .5f, (hgt - size) * .5f, size, size), icon);
                float holdProg = ActiveHoldProgress();
                if (holdProg > 0.01f)
                {
                    float bw = Mathf.Clamp(hgt * .042f, 30f, 44f);
                    float bh = 3.5f;
                    float bx = (w - bw) * .5f;
                    float by = (hgt + size) * .5f + 7f;
                    Fill(new Rect(bx - 1f, by - 1f, bw + 2f, bh + 2f), new Color(.02f, .025f, .03f, .82f));
                    Fill(new Rect(bx, by, bw, bh), new Color(.22f, .23f, .24f, .78f));
                    Fill(new Rect(bx, by, bw * holdProg, bh), amber);
                }
            }
            else
            {
                // Crisp circular gameplay dot cursor
                var dot = EnsureDotCursor();
                const float ds = 10f;
                GUI.DrawTexture(new Rect((w - ds) * .5f, (hgt - ds) * .5f, ds, ds), dot);
            }

            if (elapsed < 8 && target == Focus.None && !visiting && !story.IsPlaying)
                Text("SHIFT   Run      F   Light      G   Pistol      HOLD LMB   Scope & Fire      R   Reload      M   Map & Task", .88f, 13, new Color(.94f, .91f, .84f, .82f));
        }
    }
}
