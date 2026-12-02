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

        readonly List<GameObject> spawnedCore = new();
        readonly List<GameObject> spawnedProcessionOnly = new();
        readonly List<GameObject> hiddenSceneObjects = new();
        readonly List<(MeshFilter mf, Mesh origMesh, Mesh tempMesh)> trimmedBatchMeshes = new();
        readonly List<(Transform tr, Quaternion origRot)> openedHouseDoors = new();
        GameObject houseFruitFloorProp;
        bool houseFruitOrigActive = true;
        bool eveningStageRemoved;
        readonly CinematicPropFactory props;
        readonly WeddingGuest[] staticGuests;
        readonly bool[] staticGuestPrevActive;
        readonly bool groomPrevEnabled;
        readonly bool motherPrevEnabled;
        readonly List<(GameObject go, bool prevActive)> reactivatedGroomChildren = new();

        public CinematicCastManager(MotherNPC mother, GroomNPC groom, CinematicPropFactory propFactory)
        {
            MotherNpc = mother;
            GroomNpc = groom;
            props = propFactory;

            // Temporarily hide static primitive WeddingGuest placeholders so rigged Bip01 actors own every shot
            staticGuests = Object.FindObjectsByType<WeddingGuest>(FindObjectsSortMode.None);
            staticGuestPrevActive = new bool[staticGuests.Length];
            for (int i = 0; i < staticGuests.Length; i++)
            {
                staticGuestPrevActive[i] = staticGuests[i].gameObject.activeSelf;
                staticGuests[i].gameObject.SetActive(false);
            }

            // CRITICAL: Ensure Groom's child skinned mesh ("Realistic Humanoid Groom") is active BEFORE cloning male guests!
            groomPrevEnabled = groom && groom.enabled;
            if (groom)
            {
                groom.enabled = false;
                EnsureSkinnedMeshesActive(groom.gameObject, reactivatedGroomChildren);
                KhmerCharacterStyler.ApplyStyle(groom.gameObject, KhmerCharacterStyle.RoyalGroom, props.AllMaterials);
                Groom = groom.gameObject.AddComponent<KhmerHumanAnimator>();
                Groom.Initialize(maleRig: true, phase: 0.35f);
                Groom.dignifiedGait = true;
            }

            motherPrevEnabled = mother && mother.enabled;
            if (mother)
            {
                mother.enabled = false;
                EnsureSkinnedMeshesActive(mother.gameObject, null);
                Mother = mother.gameObject.AddComponent<KhmerHumanAnimator>();
                Mother.Initialize(maleRig: false, phase: 0.85f);
            }

            // Spawn dedicated Young Khmer Bride (Bopha) with Hero Mysterious Antique Necklace!
            if (mother)
            {
                var clone = Object.Instantiate(mother.gameObject);
                clone.name = "Young Khmer Bride (Bopha)";
                StripControllers(clone);
                EnsureSkinnedMeshesActive(clone, null);
                KhmerCharacterStyler.ApplyStyle(clone, KhmerCharacterStyle.YoungBride, props.AllMaterials);
                Bride = clone.AddComponent<KhmerHumanAnimator>();
                Bride.Initialize(maleRig: false, phase: 0f);
                Bride.dignifiedGait = true;
                HeroNecklace = props.AttachHeroAntiqueNecklace(clone.transform);
                // Keep the mysterious antique jewelry hidden during the wedding ceremonies!
                if (HeroNecklace && HeroNecklace.parent) HeroNecklace.parent.gameObject.SetActive(false);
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
                KhmerCharacterStyle.GuestMale1_ElderAcharWhite,
                KhmerCharacterStyle.GuestMale2_YoungFriendNavy,
                KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama,
                KhmerCharacterStyle.GuestMale4_YoungCousinOlive,
                KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses,
            };

            for (int i = 0; i < 10; i++)
            {
                bool makeMale = (i % 2 == 1) && GroomNpc != null;
                if (!makeMale && !MotherNpc) makeMale = true;
                GameObject tpl = makeMale ? GroomNpc.gameObject : MotherNpc.gameObject;
                if (!tpl) continue;

                int idx = i / 2; // 0..4 for female, 0..4 for male
                var style = makeMale ? mStyles[idx] : fStyles[idx];
                var clone = Object.Instantiate(tpl);
                clone.name = $"Khmer Wedding Guest {i + 1} ({style})";
                StripControllers(clone);
                EnsureSkinnedMeshesActive(clone, null);
                KhmerCharacterStyler.ApplyStyle(clone, style, props.AllMaterials, uniqueVariantId: idx);
                var anim = clone.AddComponent<KhmerHumanAnimator>();
                anim.Initialize(maleRig: makeMale, phase: i * 0.73f);
                spawnedCore.Add(clone);
                CoreGuests.Add(anim);
            }
        }

        public KhmerHumanAnimator SpawnProcessionOnlyActor(bool male, KhmerCharacterStyle style, string name, float phase, bool castShadows, int uniqueVariantId)
        {
            GameObject tpl = (male && GroomNpc != null) ? GroomNpc.gameObject : (MotherNpc != null ? MotherNpc.gameObject : (GroomNpc != null ? GroomNpc.gameObject : null));
            if (!tpl) return null;

            bool actualMale = tpl == (GroomNpc ? GroomNpc.gameObject : null);
            var clone = Object.Instantiate(tpl);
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

        public void HideAllCoreGuests()
        {
            foreach (var g in CoreGuests)
                if (g) g.gameObject.SetActive(false);
        }

        public void ResetAllMotionTrackers()
        {
            if (Bride) Bride.ResetMotionTracking();
            if (Groom) Groom.ResetMotionTracking();
            if (Mother) Mother.ResetMotionTracking();
            foreach (var g in CoreGuests) if (g) g.ResetMotionTracking();
        }

        public void ClearAllLookTargets()
        {
            if (Bride)  { Bride.lookTarget = null;  Bride.lookWorldPos = null; }
            if (Groom)  { Groom.lookTarget = null;  Groom.lookWorldPos = null; }
            if (Mother) { Mother.lookTarget = null; Mother.lookWorldPos = null; }
            foreach (var g in CoreGuests) if (g) { g.lookTarget = null; g.lookWorldPos = null; }
        }

        /// <summary>
        /// Verified exact world-space chair coordinates & their parent round banquet table centers.
        /// Guarantees every dining NPC sits squarely on a real chair facing their exact round table!
        /// </summary>
        static readonly (Vector3 chairPos, Vector3 tableCenter)[] VerifiedBanquetSeats =
        {
            // Table 1: (-5.50, 21.00, -4.00)
            (new(-4.33f, 21.00f, -3.54f), new(-5.50f, 21.00f, -4.00f)),
            (new(-5.69f, 21.00f, -5.25f), new(-5.50f, 21.00f, -4.00f)),
            (new(-6.67f, 21.00f, -4.46f), new(-5.50f, 21.00f, -4.00f)),
            // Table 2: (-5.50, 21.00, +0.50)
            (new(-4.33f, 21.00f,  0.96f), new(-5.50f, 21.00f,  0.50f)),
            (new(-5.69f, 21.00f, -0.75f), new(-5.50f, 21.00f,  0.50f)),
            (new(-6.48f, 21.00f,  1.29f), new(-5.50f, 21.00f,  0.50f)),
            // Table 3: (-9.90, 21.00, -4.00)
            (new(-8.73f, 21.00f, -3.54f), new(-9.90f, 21.00f, -4.00f)),
            (new(-10.09f, 21.00f, -5.25f), new(-9.90f, 21.00f, -4.00f)),
            // Table 4: (-9.90, 21.00, +0.50)
            (new(-8.73f, 21.00f,  0.96f), new(-9.90f, 21.00f,  0.50f)),
            (new(-10.88f, 21.00f,  1.29f), new(-9.90f, 21.00f,  0.50f)),
        };

        public void SeatGuestsAtVerifiedBanquetTables(int maxCount = 10)
        {
            int count = Mathf.Min(maxCount, Mathf.Min(CoreGuests.Count, VerifiedBanquetSeats.Length));
            for (int i = 0; i < CoreGuests.Count; i++)
            {
                var g = CoreGuests[i];
                if (!g) continue;
                bool active = i < count;
                g.gameObject.SetActive(active);
                if (!active) continue;

                var (chairPos, tableCenter) = VerifiedBanquetSeats[i];
                Vector3 toTable = tableCenter - chairPos;
                toTable.y = 0f;
                Vector3 dir = toTable.sqrMagnitude > 0.001f ? toTable.normalized : Vector3.forward;
                // Offset 0.06m inward toward table center so hips rest cleanly on the chair cushion
                Vector3 seatPos = chairPos + dir * 0.06f;
                seatPos.y = 21.00f;
                g.transform.SetPositionAndRotation(seatPos, Quaternion.LookRotation(dir));
                g.mode = KhmerAnimMode.SeatedDining;
                g.emotion = KhmerEmotion.Joyful;
                g.lookWorldPos = tableCenter + Vector3.up * 1.02f;
            }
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

        /// <summary>
        /// Completely removes the right-side daytime 6-chair Gaat Sah stage, floral canopy, audience chairs,
        /// AND traditional Pinpeat music ensemble for the Evening Reception — both authored GameObjects AND
        /// their static triangles inside '09 RENDER BATCHES - generated performance geometry' — while keeping
        /// the marquee roof, tent poles, red carpet, and left banquet tables 100% intact. Restored cleanly in Dispose().
        /// </summary>
        public void RemoveDaytimeStageAndMusicForEvening()
        {
            if (eveningStageRemoved) return;
            eveningStageRemoved = true;

            // 1. Hide authored GameObjects & colliders under the wedding marquee
            var weddingRoot = GameObject.Find("02 WEDDING - full marquee with seating dance and catering");
            if (weddingRoot)
            {
                foreach (Transform tr in weddingRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (!tr || !tr.gameObject.activeSelf) continue;
                    string low = tr.name.ToLowerInvariant();
                    if (low.Contains("hair cutting") || low.Contains("gaat sah") ||
                        low.Contains("pinpeat") || low.Contains("music ensemble") ||
                        low.Contains("audience chair") || low.Contains("ceremony chair") ||
                        low.Contains("bridesmaid chair") || low.Contains("groomsman chair") ||
                        low.Contains("photo chair") || low.Contains("photo corner") ||
                        (low.Contains("red plastic chair") && tr.position.x > 3.6f))
                    {
                        tr.gameObject.SetActive(false);
                        hiddenSceneObjects.Add(tr.gameObject);
                    }
                }
            }

            // 2. Non-destructively trim matching right-side daytime stage/music/audience triangles from 09 RENDER BATCHES
            var batchRoot = GameObject.Find("09 RENDER BATCHES - generated performance geometry");
            if (!batchRoot) return;

            var cutBox = new Bounds();
            cutBox.SetMinMax(new Vector3(3.85f, 21.015f, -11.2f), new Vector3(17.55f, 24.48f, 5.65f));
            // Extra low-height edge box to catch any outer right-edge pink ceremony chairs without touching tent poles!
            var chairEdgeBox = new Bounds();
            chairEdgeBox.SetMinMax(new Vector3(17.40f, 21.015f, -11.5f), new Vector3(19.60f, 22.45f, 5.65f));

            foreach (var mf in batchRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf ? mf.GetComponent<MeshRenderer>() : null;
                if (!mr || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                string lowName = mf.name.ToLowerInvariant();
                if (lowName.Contains("packed brown soil") || lowName.Contains("carpet")) continue;
                if (!mr.bounds.Intersects(cutBox) && !mr.bounds.Intersects(chairEdgeBox)) continue;

                Mesh orig = mf.sharedMesh;
                Vector3[] verts = orig.vertices;
                Transform tr = mf.transform;
                bool anyRemoved = false;
                int subCount = orig.subMeshCount;
                var newSubTris = new List<int>[subCount];

                for (int s = 0; s < subCount; s++)
                {
                    int[] tris = orig.GetTriangles(s);
                    var kept = new List<int>(tris.Length);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        Vector3 w0 = tr.TransformPoint(verts[tris[i]]);
                        Vector3 w1 = tr.TransformPoint(verts[tris[i + 1]]);
                        Vector3 w2 = tr.TransformPoint(verts[tris[i + 2]]);
                        Vector3 centroid = (w0 + w1 + w2) * (1f / 3f);
                        if (cutBox.Contains(centroid) || (!lowName.Contains("hardwood") && !lowName.Contains("teak") && chairEdgeBox.Contains(centroid)))
                        {
                            anyRemoved = true;
                            continue;
                        }
                        kept.Add(tris[i]);
                        kept.Add(tris[i + 1]);
                        kept.Add(tris[i + 2]);
                    }
                    newSubTris[s] = kept;
                }

                if (!anyRemoved) continue;

                Mesh cloned = Object.Instantiate(orig);
                cloned.name = orig.name + " (Evening Cleared)";
                for (int s = 0; s < subCount; s++)
                    cloned.SetTriangles(newSubTris[s], s, true);
                mf.sharedMesh = cloned;
                trimmedBatchMeshes.Add((mf, orig, cloned));
            }
        }

        public void Dispose()
        {
            CleanupProcessionOnlyCast();
            foreach (var go in spawnedCore) if (go) Object.Destroy(go);
            spawnedCore.Clear();

            if (Groom) Object.Destroy(Groom);
            foreach (var (go, prev) in reactivatedGroomChildren) if (go) go.SetActive(prev);
            reactivatedGroomChildren.Clear();
            if (GroomNpc) GroomNpc.enabled = groomPrevEnabled;
            if (Mother) Object.Destroy(Mother);
            if (MotherNpc)
            {
                MotherNpc.IsDancingRomvong = false;
                MotherNpc.enabled = motherPrevEnabled;
            }

            // Restore trimmed 09 RENDER BATCHES meshes & destroyed temporary meshes cleanly!
            foreach (var (mf, orig, temp) in trimmedBatchMeshes)
            {
                if (mf && orig) mf.sharedMesh = orig;
                if (temp) Object.Destroy(temp);
            }
            trimmedBatchMeshes.Clear();

            foreach (var obj in hiddenSceneObjects) if (obj) obj.SetActive(true);
            hiddenSceneObjects.Clear();

            if (houseFruitFloorProp) houseFruitFloorProp.SetActive(houseFruitOrigActive);
            SetHouseFrontDoorsOpen(false);
            openedHouseDoors.Clear();

            for (int i = 0; i < staticGuests.Length; i++)
                if (staticGuests[i]) staticGuests[i].gameObject.SetActive(staticGuestPrevActive[i]);

            KhmerCharacterStyler.ClearMaterialCache();
        }

        static void StripControllers(GameObject clone)
        {
            foreach (var c in clone.GetComponentsInChildren<MonoBehaviour>(true)) { c.enabled = false; Object.Destroy(c); }
            foreach (var a in clone.GetComponentsInChildren<Animator>(true))      { a.enabled = false; Object.Destroy(a); }
            foreach (var col in clone.GetComponentsInChildren<Collider>(true))  { col.enabled = false; Object.Destroy(col); }
        }
    }
}
