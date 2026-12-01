using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        public void OnCeremonyInteraction()
        {
            if (currentScene == GameScene.Scene06_Ceremony)
                BeginSequence(PlayFullKhmerWeddingOpeningCinematic());
        }

        public void OnReceptionInteraction()
        {
            if (currentScene == GameScene.Scene07_Reception)
                BeginSequence(PlayFullKhmerWeddingOpeningCinematic());
        }

        // =========================================================================
        // FULL TRADITIONAL KHMER WEDDING OPENING CINEMATIC (AAA FLEXIBLE FLOW)
        // Morning (6:00 AM) -> Afternoon (12:00 PM) -> Evening Reception + Night
        // Stage Removal + Cambodian Bass Speaker Towers + 10+ Flexible Romvong
        // Dancers -> Front of House -> Young Bride Jumps -> Groom Screams & Chases
        // Into Forest -> 11 Villagers Search Forest Under Top-Down Aerial Camera!
        // =========================================================================
        IEnumerator PlayFullKhmerWeddingOpeningCinematic()
        {
            SequenceBusy = true;
            LockPlayer();
            objective = "";
            objectiveVisible = false;
            cinematicLetterbox = true;

            var cam = MainCam;
            if (explorer != null)
            {
                explorer.CinematicOverride = true;
                explorer.MovementLocked = true;
                explorer.ControlsLocked = true;
                explorer.GlanceLocked = true;
                explorer.LookClamped = false;
                explorer.IsSeated = false;
                explorer.MuteForestWind = true;
            }

            // Temporarily hide static primitive WeddingGuest placeholders so our 10+ realistic rigged Bip01 guests own the crowd!
            var staticGuests = FindObjectsByType<WeddingGuest>(FindObjectsSortMode.None);
            var staticGuestWasActive = new bool[staticGuests.Length];
            for (int i = 0; i < staticGuests.Length; i++)
            {
                staticGuestWasActive[i] = staticGuests[i].gameObject.activeSelf;
                staticGuests[i].gameObject.SetActive(false);
            }

            var tempObjects = new List<GameObject>();
            var tempMaterials = new List<Material>();
            var hiddenNightStageObjects = new List<GameObject>();

            // Spawn 10 realistic rigged Khmer Wedding Guests (5 female + 5 male skinned Bip01 rigs!)
            var riggedGuests = SpawnTenRealisticKhmerGuests(tempObjects, tempMaterials);
            // Spawn dedicated Young Khmer Bride (golden Chada crown, jasmine garland, long dark hair, gold Sbai — NOT Mother!)
            var brideActor = BuildYoungKhmerBride(tempObjects, tempMaterials);
            // Upgrade Groom AND Mother with temporary flexible KhmerHumanAnimators so ALL 13 characters move like real humans!
            KhmerHumanAnimator groomAnim = null;
            bool groomNpcWasEnabled = groom && groom.enabled;
            if (groom)
            {
                groom.enabled = false;
                KhmerCharacterStyler.ApplyStyle(groom.gameObject, KhmerCharacterStyle.RoyalGroom);
                groomAnim = groom.gameObject.AddComponent<KhmerHumanAnimator>();
                groomAnim.Initialize(maleRig: true, phase: 0.35f);
            }
            KhmerHumanAnimator motherAnim = null;
            bool motherNpcWasEnabled = mother && mother.enabled;
            if (mother)
            {
                mother.enabled = false;
                motherAnim = mother.gameObject.AddComponent<KhmerHumanAnimator>();
                motherAnim.Initialize(maleRig: false, phase: 0.85f);
            }

            void ResetAllMotionTrackers()
            {
                if (brideActor) brideActor.ResetMotionTracking();
                if (groomAnim) groomAnim.ResetMotionTracking();
                if (motherAnim) motherAnim.ResetMotionTracking();
                foreach (var g in riggedGuests) if (g) g.ResetMotionTracking();
            }

            try
            {
                yield return FadeToBlack(1.25f);

                // =================================================================
                // ACT I: MORNING CEREMONIES (6:00 AM – 11:30 AM)
                // BRIDE & GROOM ACTIVELY PARTICIPATE IN EVERY REAL KHMER RITUAL!
                // =================================================================
                currentScene = GameScene.Scene06_Ceremony;
                SetAtmosphere(AtmosphereStage.MorningPeaceful);
                if (ambience) ambience.SetScene(AmbienceScene.Ceremony);

                // --- 1. 6:00 AM | GROOM'S PROCESSION (HAI GOAN GOMLOH) WITH CEREMONIAL OFFERING TRAYS ---
                SetCinematicBanner("6:00 AM  ·  MORNING CEREMONY", "HAI GOAN GOMLOH — Groom's Procession",
                    "The groom and his family carry golden fruit trays to the bride's home with traditional Khmer music.");

                Vector3 procStart = new(0.2f, SiteLayout.HillElevation + 0.04f, -22.5f);
                Vector3 procEnd = new(0.2f, SiteLayout.HillElevation + 0.04f, -11.5f);
                if (groom)
                {
                    groom.gameObject.SetActive(true);
                    groom.transform.SetPositionAndRotation(procStart, Quaternion.identity);
                    if (groomAnim) groomAnim.mode = KhmerAnimMode.WalkNatural;
                }
                if (brideActor)
                {
                    // Young Khmer Bride stands welcoming at the entrance beside Mother performing Sampeah!
                    brideActor.gameObject.SetActive(true);
                    brideActor.mode = KhmerAnimMode.SampeahBow;
                    Vector3 bPos = new(0.55f, GroundHeightAt(0.55f, -9.6f, SiteLayout.HillElevation) + 0.02f, -9.6f);
                    brideActor.transform.SetPositionAndRotation(bPos, Quaternion.Euler(0f, 180f, 0f));
                }
                if (mother)
                {
                    mother.gameObject.SetActive(true);
                    if (motherAnim) motherAnim.mode = KhmerAnimMode.SampeahBow;
                    mother.transform.SetPositionAndRotation(new Vector3(-1.35f, SiteLayout.HillElevation + 0.04f, -9.8f), Quaternion.Euler(0f, 168f, 0f));
                }

                // Mount golden Khmer ceremonial gift/fruit trays onto procession walkers!
                var processionTrays = new List<GameObject>();
                for (int i = 0; i < riggedGuests.Count; i++)
                {
                    riggedGuests[i].gameObject.SetActive(true);
                    if (i < 6)
                    {
                        riggedGuests[i].mode = KhmerAnimMode.CarryTrayWalk;
                        var tray = CreateKhmerOfferingTray(riggedGuests[i].transform, tempMaterials);
                        processionTrays.Add(tray);
                        tempObjects.Add(tray);
                    }
                    else
                    {
                        riggedGuests[i].mode = KhmerAnimMode.SampeahBow;
                        float side = (i % 2 == 0) ? -2.9f : 2.9f;
                        Vector3 wp = new(side, SiteLayout.HillElevation, -10.5f - ((i - 6) / 2) * 2.1f);
                        wp.y = GroundHeightAt(wp.x, wp.z, SiteLayout.HillElevation) + 0.02f;
                        riggedGuests[i].transform.SetPositionAndRotation(wp, Quaternion.Euler(0f, side < 0 ? 78f : -78f, 0f));
                    }
                }
                ResetAllMotionTrackers();

                // Intimate over-the-Bride's-shoulder POV watching Groom & gift-tray procession approach her!
                Vector3 brideOtsStart = new(1.35f, SiteLayout.HillElevation + 1.62f, -8.3f);
                Vector3 brideOtsEnd = new(1.15f, SiteLayout.HillElevation + 1.58f, -9.4f);
                if (cam) cam.transform.SetPositionAndRotation(brideOtsStart, Quaternion.LookRotation((procStart + Vector3.up * 1.4f - brideOtsStart).normalized));

                yield return FadeFromBlack(1.0f);
                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_MorningProcession());

                yield return RunTimedShot(6.2f, (u, dt) =>
                {
                    float s = Mathf.SmoothStep(0f, 1f, u);
                    Vector3 gPos = Vector3.Lerp(procStart, procEnd, s);
                    gPos.y = GroundHeightAt(gPos.x, gPos.z, SiteLayout.HillElevation) + 0.02f;
                    if (groom) groom.transform.SetPositionAndRotation(gPos, Quaternion.Euler(0f, Mathf.Sin(u * 5f) * 2.5f, 0f));
                    if (u > 0.84f && groomAnim) groomAnim.mode = KhmerAnimMode.SampeahBow;

                    for (int i = 0; i < 6 && i < riggedGuests.Count; i++)
                    {
                        int row = i / 2;
                        float side = (i % 2 == 0) ? -1.30f : 1.30f;
                        Vector3 gp = gPos + new Vector3(side + Mathf.Sin(u * 4f + i) * 0.10f, 0f, -1.6f - row * 1.55f);
                        gp.y = GroundHeightAt(gp.x, gp.z, SiteLayout.HillElevation) + 0.02f;
                        riggedGuests[i].transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, 0f, 0f));
                    }

                    if (cam)
                    {
                        Vector3 eye = Vector3.Lerp(brideOtsStart, brideOtsEnd, s);
                        Vector3 lookPt = Vector3.Lerp(
                            (groom ? groom.transform.position : gPos) + Vector3.up * 1.42f,
                            (brideActor ? brideActor.transform.position : eye) + Vector3.up * 1.38f,
                            0.22f);
                        ApplyOrganicFirstPersonCamera(cam, eye, lookPt, Time.time, swayAmp: 0.015f, rollAmp: 0.55f);
                    }
                });
                foreach (var tr in processionTrays) if (tr) tr.SetActive(false);

                // --- 2. 7:00 AM – 8:45 AM | ANCESTOR CEREMONY (SIEN DOAN TAA) & HAIR-CUTTING (GAAT SAH) ---
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("7:00 AM – 8:45 AM  ·  MORNING CEREMONIES", "SIEN DOAN TAA & GAAT SAH — Ancestors & Hair-Cutting",
                        "Bride and groom perform Sampeah to honor ancestors while elders perform the symbolic hair-cutting blessing.");

                    Vector3 livingBase = SiteLayout.HousePoint(new Vector3(0.4f, 2.5f, -1.6f));
                    Vector3 altarLook = SiteLayout.HousePoint(new Vector3(-2.6f, 2.95f, -2.3f));
                    if (brideActor)
                    {
                        brideActor.gameObject.SetActive(true);
                        brideActor.mode = KhmerAnimMode.SampeahBow;
                        brideActor.transform.SetPositionAndRotation(
                            SiteLayout.HousePoint(new Vector3(0.55f, 2.48f, -1.1f)),
                            Quaternion.LookRotation((altarLook - livingBase).normalized));
                    }
                    if (groom)
                    {
                        groom.transform.SetPositionAndRotation(
                            SiteLayout.HousePoint(new Vector3(-0.35f, 2.48f, -1.1f)),
                            Quaternion.LookRotation((altarLook - livingBase).normalized));
                        if (groomAnim) groomAnim.mode = KhmerAnimMode.SampeahBow;
                    }
                    if (mother)
                    {
                        if (motherAnim) motherAnim.mode = KhmerAnimMode.BlessingReach;
                        mother.transform.SetPositionAndRotation(
                            SiteLayout.HousePoint(new Vector3(0.45f, 2.48f, -2.25f)),
                            Quaternion.LookRotation((livingBase - SiteLayout.HousePoint(new Vector3(0.45f, 2.48f, -2.25f))).normalized));
                    }
                    // Elder performing Gaat Sah hair-cutting blessing right beside the couple + 3 seated/standing elders
                    for (int i = 0; i < riggedGuests.Count; i++)
                    {
                        if (i < 4)
                        {
                            riggedGuests[i].gameObject.SetActive(true);
                            riggedGuests[i].mode = (i == 0) ? KhmerAnimMode.BlessingReach : KhmerAnimMode.SampeahBow;
                            Vector3 lp = (i == 0)
                                ? SiteLayout.HousePoint(new Vector3(-0.35f, 2.48f, -2.25f))
                                : SiteLayout.HousePoint(new Vector3(-2.4f + i * 1.45f, 2.48f, -4.0f));
                            Vector3 toCouple = livingBase - lp; toCouple.y = 0f;
                            riggedGuests[i].transform.SetPositionAndRotation(lp, Quaternion.LookRotation(toCouple.normalized));
                        }
                        else riggedGuests[i].gameObject.SetActive(false);
                    }
                });

                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_AncestorsAndHaircut());

                Vector3 ancCamA = SiteLayout.HousePoint(new Vector3(2.35f, 3.85f, -0.35f));
                Vector3 ancCamB = SiteLayout.HousePoint(new Vector3(1.85f, 3.72f, -3.15f));
                Vector3 coupleMid = SiteLayout.HousePoint(new Vector3(0.10f, 3.65f, -1.35f));

                yield return RunTimedShot(6.2f, (u, dt) =>
                {
                    if (!cam) return;
                    float s = Mathf.SmoothStep(0f, 1f, u);
                    ApplyOrganicFirstPersonCamera(cam, Vector3.Lerp(ancCamA, ancCamB, s), coupleMid, Time.time, swayAmp: 0.012f, rollAmp: 0.45f);
                });

                // --- 3. 9:30 AM – 11:30 AM | TEA OFFERINGS & FAMILY GATHERING ---
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("9:30 AM – 11:30 AM  ·  MORNING GATHERING", "TEA OFFERINGS & VILLAGE GATHERING",
                        "The bride and groom present ceremonial tea with gratitude as family and relatives gather.");

                    Vector3 yardCenter = new(-4.5f, SiteLayout.HillElevation + 0.04f, -4.5f);
                    if (brideActor)
                    {
                        brideActor.gameObject.SetActive(true);
                        brideActor.mode = KhmerAnimMode.BlessingReach; // Presenting tea to Mother!
                        brideActor.transform.SetPositionAndRotation(yardCenter + new Vector3(-0.2f, 0f, -0.2f), Quaternion.Euler(0f, -145f, 0f));
                    }
                    if (groom)
                    {
                        groom.transform.SetPositionAndRotation(yardCenter + new Vector3(0.85f, 0f, -0.4f), Quaternion.Euler(0f, -135f, 0f));
                        if (groomAnim) groomAnim.mode = KhmerAnimMode.SampeahBow;
                    }
                    if (mother)
                    {
                        if (motherAnim) motherAnim.mode = KhmerAnimMode.SampeahBow;
                        mother.transform.SetPositionAndRotation(yardCenter + new Vector3(-1.35f, 0f, -1.65f), Quaternion.Euler(0f, 35f, 0f));
                    }
                    PlaceRiggedGuestsInArc(riggedGuests, yardCenter, radius: 4.4f, startDeg: -165f, endDeg: -15f, KhmerAnimMode.IdleWarm);
                    ResetAllMotionTrackers();
                });

                Vector3 teaCamA = new(-1.8f, SiteLayout.HillElevation + 1.68f, -1.6f);
                Vector3 teaCamB = new(-6.4f, SiteLayout.HillElevation + 1.68f, -1.9f);
                Vector3 teaFocus = new(-4.6f, SiteLayout.HillElevation + 1.35f, -5.0f);
                yield return RunTimedShot(4.2f, (u, dt) =>
                {
                    if (!cam) return;
                    float s = Mathf.SmoothStep(0f, 1f, u);
                    ApplyOrganicFirstPersonCamera(cam, Vector3.Lerp(teaCamA, teaCamB, s), teaFocus, Time.time, 0.014f, 0.5f);
                });

                // =================================================================
                // ACT II: AFTERNOON CEREMONIES (12:00 PM – 5:00 PM)
                // =================================================================
                SetAtmosphere(AtmosphereStage.AfternoonCelebration);

                // --- 4. 12:00 PM | OUTFIT PREPARATION (BRIDE 1ST PERSON MIRROR GLANCE) ---
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("12:00 PM  ·  AFTERNOON PREPARATION", "TRADITIONAL KHMER SILK OUTFIT",
                        "Changing into shimmering afternoon silk Sampot and Sbai before the sacred blessings.");
                    if (brideActor) brideActor.gameObject.SetActive(false);
                    if (mother)
                    {
                        if (motherAnim) motherAnim.mode = KhmerAnimMode.IdleWarm;
                        mother.transform.SetPositionAndRotation(new Vector3(-5.10f, 23.70f, 24.48f), Quaternion.Euler(0f, 138f, 0f));
                    }
                    ResetAllMotionTrackers();
                });

                Vector3 mirrorSeatEye = new(-4.534f, 24.72f, 23.796f);
                Vector3 mirrorLook = new(-3.90f, 24.72f, 24.00f);
                Vector3 momMirrorLook = mother ? mother.GetHeadWorldPosition() : new Vector3(-5.1f, 25.1f, 24.48f);
                yield return RunTimedShot(3.0f, (u, dt) =>
                {
                    if (!cam) return;
                    Vector3 look = u < 0.58f ? mirrorLook : Vector3.Lerp(mirrorLook, momMirrorLook, Mathf.SmoothStep(0f, 1f, (u - 0.58f) / 0.42f));
                    ApplyOrganicFirstPersonCamera(cam, mirrorSeatEye, look, Time.time, 0.008f, 0.35f);
                });

                // --- 5. 1:00 PM – 3:00 PM | BONGVIL POPIL (CANDLE CIRCLE) & RED-STRING WRIST TYING ---
                GameObject popilFlame = null;
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("1:00 PM – 3:00 PM  ·  SACRED BLESSINGS", "BONGVIL POPIL & WRIST TYING (CHONG DAI)",
                        "Bride and groom perform Sampeah as elders pass the sacred Popil flame and tie red blessing strings.");

                    Vector3 bayCenter = new(0.2f, SiteLayout.HillElevation + 0.04f, -1.6f);
                    if (brideActor)
                    {
                        brideActor.gameObject.SetActive(true);
                        brideActor.mode = KhmerAnimMode.SampeahBow;
                        brideActor.transform.SetPositionAndRotation(bayCenter + new Vector3(0.45f, 0f, 0.1f), Quaternion.Euler(0f, 180f, 0f));
                    }
                    if (groom)
                    {
                        groom.transform.SetPositionAndRotation(bayCenter + new Vector3(-0.48f, 0f, 0.1f), Quaternion.Euler(0f, 180f, 0f));
                        if (groomAnim) groomAnim.mode = KhmerAnimMode.SampeahBow;
                    }
                    if (mother)
                    {
                        if (motherAnim) motherAnim.mode = KhmerAnimMode.BlessingReach;
                        mother.transform.SetPositionAndRotation(bayCenter + new Vector3(0.55f, 0f, -1.45f), Quaternion.Euler(0f, -15f, 0f));
                    }
                    PlaceRiggedGuestsInArc(riggedGuests, bayCenter, radius: 3.1f, startDeg: -175f, endDeg: -5f, KhmerAnimMode.BlessingReach);
                    ResetAllMotionTrackers();

                    popilFlame = CreatePopilCandleFlame(bayCenter + Vector3.up * 1.25f, tempMaterials);
                    tempObjects.Add(popilFlame);
                });

                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_AfternoonBlessings());

                Vector3 popilCenter = new(0.2f, SiteLayout.HillElevation + 1.15f, -1.6f);
                yield return RunTimedShot(6.2f, (u, dt) =>
                {
                    float ang = u * Mathf.PI * 2.2f - Mathf.PI * 0.6f;
                    Vector3 flamePos = popilCenter + new Vector3(Mathf.Cos(ang) * 1.65f, Mathf.Sin(u * 9f) * 0.06f, Mathf.Sin(ang) * 1.65f);
                    if (popilFlame) popilFlame.transform.position = flamePos;

                    if (cam)
                    {
                        // Smooth circular orbit framing the Bride & Groom performing Sampeah while the Popil flame orbits them!
                        float camAng = Mathf.Lerp(-2.3f, -0.8f, Mathf.SmoothStep(0f, 1f, u));
                        Vector3 eye = popilCenter + new Vector3(Mathf.Cos(camAng) * 3.8f, 0.72f, Mathf.Sin(camAng) * 3.8f);
                        ApplyOrganicFirstPersonCamera(cam, eye, popilCenter + Vector3.up * 0.25f, Time.time, 0.012f, 0.45f);
                    }
                });
                if (popilFlame) popilFlame.SetActive(false);

                // --- 6. 3:00 PM – 4:30 PM | FLOWER SHOWER (PKA SLA) & PHOTOS ---
                GameObject petalShower = null;
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("3:00 PM – 4:30 PM  ·  CELEBRATION", "PKA SLA — Ceremonial Flower Shower & Photos",
                        "Guests lift their hands showering golden-white Pka Sla blossoms over the bride and groom.");

                    if (brideActor) brideActor.mode = KhmerAnimMode.SampeahBow;
                    if (groomAnim) groomAnim.mode = KhmerAnimMode.SampeahBow;
                    foreach (var g in riggedGuests) g.mode = KhmerAnimMode.BlessingReach;
                    petalShower = CreatePkaSlaPetalShower(new Vector3(0.2f, SiteLayout.HillElevation + 3.2f, -1.6f));
                    tempObjects.Add(petalShower);
                });

                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_FlowerShowerAndEntrance());

                Vector3 flowerCamA = new(2.4f, SiteLayout.HillElevation + 1.65f, -4.4f);
                Vector3 flowerCamB = new(-1.8f, SiteLayout.HillElevation + 1.85f, -4.2f);
                Vector3 coupleFlowerFocus = new(0.0f, SiteLayout.HillElevation + 1.48f, -1.5f);
                yield return RunTimedShot(5.0f, (u, dt) =>
                {
                    if (!cam) return;
                    float s = Mathf.SmoothStep(0f, 1f, u);
                    ApplyOrganicFirstPersonCamera(cam, Vector3.Lerp(flowerCamA, flowerCamB, s), coupleFlowerFocus, Time.time, 0.014f, 0.55f);
                });
                if (petalShower) petalShower.SetActive(false);

                // =================================================================
                // ACT III: EVENING RECEPTION — REMOVE DAYTIME MUSIC PLACE & CHAIR STAGE,
                //          PLACE CAMBODIAN BASS SPEAKER TOWERS BESIDE DANCE FLOOR,
                //          GRAND ENTRANCE + CAKE CUTTING + 10+ FLEXIBLE ROMVONG DANCERS!
                // =================================================================
                currentScene = GameScene.Scene07_Reception;
                SetAtmosphere(AtmosphereStage.EveningWarm);
                if (ambience) ambience.SetScene(AmbienceScene.Reception);

                HideDaytimeStageChairsAndMusicArea(hiddenNightStageObjects);

                Vector3 danceCenter = new(11.2f, SiteLayout.HillElevation + 0.04f, -1.8f);
                GameObject bassRig = BuildCambodianBassSpeakerTowers(danceCenter, tempMaterials);
                tempObjects.Add(bassRig);

                // Build a tiered Khmer Wedding Cake table right at the marquee stage for the Evening Ring & Cake ceremony!
                Vector3 cakePos = new(4.8f, GroundHeightAt(4.8f, 2.2f, SiteLayout.HillElevation), 2.2f);
                GameObject weddingCake = CreateWeddingCakeTable(cakePos, tempMaterials);
                tempObjects.Add(weddingCake);

                // --- 7. 6:00 PM – 8:00 PM | GRAND ENTRANCE & WEDDING CAKE CUTTING ---
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("6:00 PM – 8:00 PM  ·  EVENING RECEPTION", "GRAND ENTRANCE, RING EXCHANGE & WEDDING CAKE",
                        "Bride and groom walk side-by-side past 10 cheering guests toward the evening banquet cake.");

                    Vector3 aisleStart = new(1.2f, SiteLayout.HillElevation + 0.04f, -10.5f);
                    if (brideActor)
                    {
                        brideActor.gameObject.SetActive(true);
                        brideActor.mode = KhmerAnimMode.WalkNatural;
                        brideActor.transform.SetPositionAndRotation(aisleStart + new Vector3(0.45f, 0f, 0f), Quaternion.identity);
                    }
                    if (groom)
                    {
                        groom.transform.SetPositionAndRotation(aisleStart + new Vector3(-0.45f, 0f, 0f), Quaternion.identity);
                        if (groomAnim) groomAnim.mode = KhmerAnimMode.WalkNatural;
                    }
                    if (mother)
                    {
                        if (motherAnim) motherAnim.mode = KhmerAnimMode.ClapCheer;
                        mother.transform.SetPositionAndRotation(new Vector3(3.6f, SiteLayout.HillElevation + 0.04f, 0.8f), Quaternion.Euler(0f, -145f, 0f));
                    }
                    for (int i = 0; i < riggedGuests.Count; i++)
                    {
                        riggedGuests[i].gameObject.SetActive(true);
                        riggedGuests[i].mode = KhmerAnimMode.ClapCheer;
                        float side = (i % 2 == 0) ? -2.6f : 3.2f;
                        float z = -9.5f + (i / 2) * 2.15f;
                        Vector3 gp = new(side, GroundHeightAt(side, z, SiteLayout.HillElevation) + 0.02f, z);
                        riggedGuests[i].transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, side < 0 ? 78f : -78f, 0f));
                    }
                    ResetAllMotionTrackers();
                });

                Vector3 coupleWalkStart = new(1.2f, SiteLayout.HillElevation + 0.02f, -10.5f);
                Vector3 coupleWalkEnd = new(4.3f, SiteLayout.HillElevation + 0.02f, 1.0f);
                yield return RunTimedShot(5.6f, (u, dt) =>
                {
                    float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.72f));
                    Vector3 mid = Vector3.Lerp(coupleWalkStart, coupleWalkEnd, s);
                    Vector3 walkDir = (coupleWalkEnd - coupleWalkStart).normalized;
                    Vector3 right = Vector3.Cross(Vector3.up, walkDir).normalized;

                    bool atCake = u >= 0.72f;
                    if (brideActor)
                    {
                        Vector3 bp = mid + right * 0.44f;
                        bp.y = GroundHeightAt(bp.x, bp.z, SiteLayout.HillElevation) + 0.02f;
                        brideActor.mode = atCake ? KhmerAnimMode.BlessingReach : KhmerAnimMode.WalkNatural;
                        brideActor.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(atCake ? (cakePos - bp).normalized : walkDir));
                    }
                    if (groom)
                    {
                        Vector3 gp = mid - right * 0.44f;
                        gp.y = GroundHeightAt(gp.x, gp.z, SiteLayout.HillElevation) + 0.02f;
                        if (groomAnim) groomAnim.mode = atCake ? KhmerAnimMode.BlessingReach : KhmerAnimMode.WalkNatural;
                        groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(atCake ? (cakePos - gp).normalized : walkDir));
                    }
                    if (cam)
                    {
                        // Leading camera gliding backward ahead of the Bride & Groom, then swinging smoothly to show them cutting the cake!
                        Vector3 leadCam = mid + walkDir * 3.8f + right * Mathf.Lerp(0.6f, 2.2f, u) + Vector3.up * 1.65f;
                        Vector3 look = mid + Vector3.up * 1.38f;
                        ApplyOrganicFirstPersonCamera(cam, leadCam, look, Time.time, 0.016f, 0.65f);
                    }
                });
                if (weddingCake) weddingCake.SetActive(false);

                // --- 8. 8:30 PM – 9:30 PM | FLEXIBLE KHMER ROMVONG DANCING BESIDE BOOMING BASS SPEAKERS! ---
                var circleDancers = new List<Transform>();
                yield return QuickDissolve(() =>
                {
                    SetCinematicBanner("8:30 PM – 9:30 PM  ·  EVENING CELEBRATION", "ROMVONG DANCE BESIDE THE BASS SPEAKERS",
                        "Daytime chairs cleared — the bride, groom, mother, and 10+ villagers dance freely to the bass!");

                    // Reveal our dedicated Young Khmer Bride (golden Chada crown + gold Sbai) dancing in the circle!
                    if (brideActor)
                    {
                        brideActor.gameObject.SetActive(true);
                        brideActor.mode = KhmerAnimMode.RomvongDance;
                        circleDancers.Add(brideActor.transform);
                    }
                    if (groom)
                    {
                        if (groomAnim) groomAnim.mode = KhmerAnimMode.RomvongDance;
                        circleDancers.Add(groom.transform);
                    }
                    if (mother)
                    {
                        if (motherAnim) motherAnim.mode = KhmerAnimMode.RomvongDance;
                        circleDancers.Add(mother.transform);
                    }
                    foreach (var g in riggedGuests)
                    {
                        g.gameObject.SetActive(true);
                        g.mode = KhmerAnimMode.RomvongDance;
                        circleDancers.Add(g.transform);
                    }
                    ResetAllMotionTrackers();
                });

                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_EveningDinnerAndRomvong());

                // Dynamic real-game-opening camera: low energetic sweep past the pulsing Cambodian bass speaker towers
                // into the heart of the 13-person Romvong dance circle, then smooth cinematic crane orbit!
                yield return RunTimedShot(9.2f, (u, dt) =>
                {
                    float baseAng = u * Mathf.PI * 1.28f;
                    for (int i = 0; i < circleDancers.Count; i++)
                    {
                        if (!circleDancers[i]) continue;
                        // Two natural concentric rings (inner couple + Mother, outer lively 10-guest Romvong ring!)
                        bool innerRing = i < 3;
                        float ringR = innerRing ? 1.85f : 3.95f + Mathf.Sin(Time.time * 1.8f + i) * 0.22f;
                        int ringIdx = innerRing ? i : (i - 3);
                        int ringCount = innerRing ? Mathf.Min(3, circleDancers.Count) : Mathf.Max(1, circleDancers.Count - 3);
                        float a = baseAng * (innerRing ? 1.08f : 0.96f) + (ringIdx / (float)ringCount) * Mathf.PI * 2f;

                        Vector3 dp = danceCenter + new Vector3(Mathf.Cos(a) * ringR, 0f, Mathf.Sin(a) * ringR);
                        dp.y = GroundHeightAt(dp.x, dp.z, SiteLayout.HillElevation) + 0.02f;

                        Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 inward = (danceCenter - dp).normalized;
                        Vector3 face = (tangent * 0.72f + inward * 0.42f).normalized;
                        circleDancers[i].SetPositionAndRotation(dp, Quaternion.LookRotation(face));
                    }

                    if (cam)
                    {
                        // Sweep from right beside the booming bass towers (showing speakers + dancing crowd!) into a lush wide crane orbit
                        float s = Mathf.SmoothStep(0f, 1f, u);
                        float camAng = Mathf.Lerp(-2.15f, -0.55f, s);
                        float camR = Mathf.Lerp(7.8f, 9.8f, Mathf.Sin(s * Mathf.PI * 0.7f));
                        float camH = Mathf.Lerp(1.65f, 3.85f, s);
                        Vector3 camPos = danceCenter + new Vector3(Mathf.Cos(camAng) * camR, camH, Mathf.Sin(camAng) * camR);
                        // Frame BOTH the dancing circle AND the stacked bass speaker towers on the right!
                        Vector3 lookPt = danceCenter + new Vector3(1.6f * (1f - s * 0.5f), 1.35f, 0f);
                        ApplyOrganicFirstPersonCamera(cam, camPos, lookPt, Time.time, swayAmp: 0.024f, rollAmp: 0.9f);
                    }
                });

                // =================================================================
                // ACT IV: NIGHT HORROR TURN — CAMERA MOVES TO FRONT OF HOUSE
                //         -> YOUNG BRIDE JUMPS FROM HOUSE -> GROOM SCREAMS & CHASES
                //         -> BOTH RUN AROUND & BEHIND THE HOUSE INTO THE BACK FOREST!
                // =================================================================
                yield return FadeToBlack(1.05f);

                currentScene = GameScene.Scene08_Disappearance;
                SetAtmosphere(AtmosphereStage.NightHorror);
                if (ambience) ambience.SetScene(AmbienceScene.Silent);
                if (explorer != null) { explorer.MuteForestWind = false; explorer.ClearingBlend = 0f; }
                if (mother) mother.IsDancingRomvong = false;
                if (bassRig) bassRig.SetActive(false);

                SetCinematicBanner("10:30 PM  ·  THAT NIGHT", "FRONT OF THE HOUSE — SHE FLEES BEHIND THE HOUSE",
                    "The music cuts out... the bride jumps from the stilt house and bolts behind the house into the dark forest.");

                // Exact world positions: Front of House veranda -> land -> curve around left side -> BEHIND THE HOUSE (+Z) into back forest!
                Vector3 verandaJumpStart = SiteLayout.HousePoint(new Vector3(-1.2f, 2.55f, -SiteLayout.HouseDepth * 0.5f - 0.15f));
                Vector3 houseFrontYardLand = SiteLayout.HousePoint(new Vector3(-2.4f, 0.0f, -SiteLayout.HouseDepth * 0.5f - 3.4f));
                houseFrontYardLand.y = GroundHeightAt(houseFrontYardLand.x, houseFrontYardLand.z, SiteLayout.HillElevation) + 0.02f;

                Vector3 groomHouseExit = SiteLayout.HousePoint(new Vector3(0.4f, 0.0f, -SiteLayout.HouseDepth * 0.5f - 1.5f));
                groomHouseExit.y = GroundHeightAt(groomHouseExit.x, groomHouseExit.z, SiteLayout.HillElevation) + 0.02f;

                Vector3 frontCamStart = SiteLayout.HousePoint(new Vector3(4.5f, 2.7f, -SiteLayout.HouseDepth * 0.5f - 10.6f));
                Vector3 frontCamPush = SiteLayout.HousePoint(new Vector3(2.2f, 2.3f, -SiteLayout.HouseDepth * 0.5f - 8.6f));
                Vector3 verandaLook = verandaJumpStart + Vector3.up * 0.85f;

                foreach (var g in riggedGuests) g.gameObject.SetActive(false);

                if (brideActor)
                {
                    brideActor.gameObject.SetActive(true);
                    brideActor.mode = KhmerAnimMode.IdleWarm;
                    Vector3 jumpDir = houseFrontYardLand - verandaJumpStart; jumpDir.y = 0f;
                    brideActor.transform.SetPositionAndRotation(verandaJumpStart, Quaternion.LookRotation(jumpDir.normalized));
                }
                if (groom)
                {
                    groom.gameObject.SetActive(true);
                    groom.transform.SetPositionAndRotation(groomHouseExit, Quaternion.LookRotation((houseFrontYardLand - groomHouseExit).normalized));
                    if (groomAnim) groomAnim.mode = KhmerAnimMode.IdleWarm;
                }
                if (cam) cam.transform.SetPositionAndRotation(frontCamStart, Quaternion.LookRotation((verandaLook - frontCamStart).normalized));

                if (sfx && clipRumble) sfx.PlayOneShot(clipRumble, 0.58f);
                yield return FadeFromBlack(0.95f);

                yield return RunTimedShot(1.70f, (u, dt) =>
                {
                    if (!cam) return;
                    Vector3 cp = Vector3.Lerp(frontCamStart, frontCamPush, Mathf.SmoothStep(0f, 1f, u));
                    ApplyOrganicFirstPersonCamera(cam, cp, verandaLook, Time.time, 0.018f, 0.7f);
                });

                // --- YOUNG BRIDE JUMPS ATHLETICALLY OFF THE ELEVATED STILT HOUSE VERANDA! ---
                if (sfx && clipShockGasp) sfx.PlayOneShot(clipShockGasp, 0.92f);
                if (brideActor) brideActor.mode = KhmerAnimMode.JumpLeap;

                yield return RunTimedShot(0.92f, (u, dt) =>
                {
                    Vector3 pos = Vector3.Lerp(verandaJumpStart, houseFrontYardLand, u);
                    pos.y += Mathf.Sin(u * Mathf.PI) * 1.25f;
                    if (brideActor)
                    {
                        brideActor.transform.position = pos;
                        brideActor.jumpProgress = u;
                    }
                    if (cam)
                    {
                        Vector3 look = pos + Vector3.up * 0.95f;
                        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation((look - cam.transform.position).normalized), dt * 11f);
                    }
                });

                // Landing tremor -> Groom desperately screams ("BOPHA!! NO!! STOP!!") then chases as BOTH run around & BEHIND THE HOUSE (+Z)!
                shake = 0.052f;
                if (sfx && clipRumble) sfx.PlayOneShot(clipRumble, 0.88f);
                if (brideActor)
                {
                    brideActor.mode = KhmerAnimMode.SprintRun;
                    brideActor.ResetMotionTracking();
                }
                if (groomAnim)
                {
                    groomAnim.mode = KhmerAnimMode.DesperateCall;
                    groomAnim.ResetMotionTracking();
                }
                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_GroomScreamsAndChases());

                // Smooth realistic human sprint path (~46m in 8.2s ~= 5.6 m/s) curving AROUND left side & BEHIND THE HOUSE (+Z) into back forest!
                Vector3[] chasePath =
                {
                    houseFrontYardLand,
                    new(-12.2f, GroundHeightAt(-12.2f, 16.5f, SiteLayout.HillElevation) + 0.02f, 16.5f),
                    new(-14.2f, GroundHeightAt(-14.2f, 25.5f, SiteLayout.HillElevation) + 0.02f, 25.5f),
                    new(-11.8f, GroundHeightAt(-11.8f, 36.0f, SiteLayout.HillElevation) + 0.02f, 36.0f),
                    new(-13.6f, GroundHeightAt(-13.6f, 47.0f, SiteLayout.HillElevation) + 0.02f, 47.0f),
                    new(-16.5f, GroundHeightAt(-16.5f, 58.0f, SiteLayout.HillElevation) + 0.02f, 58.0f),
                };

                yield return RunTimedShot(8.2f, (u, dt) =>
                {
                    shake = Mathf.MoveTowards(shake, 0.010f, dt * 0.06f);

                    Vector3 bridePos = SampleSmoothSpline(chasePath, Mathf.Clamp01(u * 1.01f), out Vector3 brideDir);
                    bridePos.y = GroundHeightAt(bridePos.x, bridePos.z, SiteLayout.HillElevation) + 0.02f;
                    if (brideActor)
                    {
                        Quaternion bRot = Quaternion.Slerp(brideActor.transform.rotation, Quaternion.LookRotation(brideDir), 1f - Mathf.Exp(-10f * dt));
                        brideActor.transform.SetPositionAndRotation(bridePos, bRot);
                    }

                    float groomU = Mathf.Clamp01((u - 0.14f) / 0.86f) * 0.90f;
                    if (groom)
                    {
                        if (u < 0.14f)
                        {
                            Vector3 toB = bridePos - groom.transform.position; toB.y = 0f;
                            if (toB.sqrMagnitude > 0.01f)
                                groom.transform.rotation = Quaternion.Slerp(groom.transform.rotation, Quaternion.LookRotation(toB.normalized), 1f - Mathf.Exp(-12f * dt));
                        }
                        else
                        {
                            if (groomAnim) groomAnim.mode = KhmerAnimMode.SprintRun;
                            Vector3 gPos = SampleSmoothSpline(chasePath, groomU, out Vector3 gDir);
                            gPos.y = GroundHeightAt(gPos.x, gPos.z, SiteLayout.HillElevation) + 0.02f;
                            Quaternion gRot = Quaternion.Slerp(groom.transform.rotation, Quaternion.LookRotation(gDir), 1f - Mathf.Exp(-10f * dt));
                            groom.transform.SetPositionAndRotation(gPos, gRot);
                        }
                    }

                    if (cam)
                    {
                        Vector3 focusPos = Vector3.Lerp(bridePos, groom ? groom.transform.position : bridePos, 0.45f);
                        Vector3 side = Vector3.Cross(Vector3.up, brideDir).normalized * Mathf.Lerp(-4.2f, -2.5f, u);
                        Vector3 desiredCam = focusPos - brideDir * Mathf.Lerp(5.8f, 8.0f, u) + side + Vector3.up * Mathf.Lerp(1.9f, 3.8f, u);
                        desiredCam.y = Mathf.Max(desiredCam.y, GroundHeightAt(desiredCam.x, desiredCam.z, SiteLayout.HillElevation) + 1.8f);
                        cam.transform.position = Vector3.Lerp(cam.transform.position, desiredCam, 1f - Mathf.Exp(-4.2f * dt));
                        Vector3 lookPt = Vector3.Lerp(bridePos, focusPos, 0.35f) + Vector3.up * 1.22f;
                        Quaternion targetR = Quaternion.LookRotation((lookPt - cam.transform.position).normalized);
                        targetR *= Quaternion.Euler(Mathf.Sin(Time.time * 7.2f) * 0.65f, 0f, Mathf.Cos(Time.time * 5.0f) * 1.15f);
                        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, targetR, 1f - Mathf.Exp(-6.0f * dt));
                    }
                });

                shake = 0f;
                if (brideActor) brideActor.gameObject.SetActive(false);
                if (groom) groom.gameObject.SetActive(false);

                // =================================================================
                // ACT V: 11 VILLAGERS + MOTHER SEARCH BEHIND THE HOUSE IN THE FOREST
                //        — SWEEPING TOP-DOWN AERIAL CAMERA ON TOP OF THE CANOPY!
                // =================================================================
                SetCinematicBanner("11:00 PM  ·  THE FOREST SEARCH", "THE VILLAGE SEARCHES THE DARK WOODS BEHIND THE HOUSE",
                    "Mother and 10 villagers rush behind the house into the misty forest with flashlights...");

                var searchers = new List<Transform>();
                var searchLanes = new List<Vector3[]>();

                if (mother)
                {
                    mother.gameObject.SetActive(true);
                    if (motherAnim) motherAnim.mode = KhmerAnimMode.SearchFlashlight;
                    searchers.Add(mother.transform);
                }
                foreach (var g in riggedGuests)
                {
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.SearchFlashlight;
                    searchers.Add(g.transform);
                }

                for (int i = 0; i < searchers.Count; i++)
                {
                    GameObject lamp = CreateVillagerSearchFlashlight(searchers[i], i, tempMaterials);
                    tempObjects.Add(lamp);

                    // Realistic urgent human search jog (~42m in 11.8s ~= 3.6 m/s) fanning BEHIND THE HOUSE (+Z) into the dark forest!
                    float spreadX = (i - (searchers.Count - 1) * 0.5f) * 3.8f;
                    float staggerZ = (i % 3) * 2.8f;
                    Vector3 s0 = new(-10.0f + spreadX * 0.45f, SiteLayout.HillElevation, 36f + staggerZ);
                    Vector3 s1 = new(-13.5f + spreadX * 0.88f, SiteLayout.HillElevation, 58f + staggerZ);
                    Vector3 s2 = new(-18.5f + spreadX * 1.35f, SiteLayout.HillElevation, 78f + staggerZ);
                    searchLanes.Add(new[] { s0, s1, s2 });

                    s0.y = GroundHeightAt(s0.x, s0.z, SiteLayout.HillElevation) + 0.02f;
                    searchers[i].SetPositionAndRotation(s0, Quaternion.LookRotation((s1 - s0).normalized));
                }
                ResetAllMotionTrackers();

                if (narrative) narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_VillagersForestSearch());
                if (sfx && clipRumble) sfx.PlayOneShot(clipRumble, 0.50f);

                Vector3 aerialStartPos = cam ? cam.transform.position : new Vector3(-12f, SiteLayout.HillElevation + 10f, 38f);
                Quaternion aerialStartRot = cam ? cam.transform.rotation : Quaternion.Euler(45f, 0f, 0f);

                yield return RunTimedShot(11.8f, (u, dt) =>
                {
                    Vector3 centroid = Vector3.zero;
                    int count = 0;
                    for (int i = 0; i < searchers.Count; i++)
                    {
                        if (!searchers[i]) continue;
                        float laneU = Mathf.Clamp01(u * (0.88f + (i % 4) * 0.045f));
                        Vector3 pos = SampleSmoothSpline(searchLanes[i], laneU, out Vector3 dir);
                        float weave = Mathf.Sin(Time.time * (1.25f + i * 0.16f) + i * 1.5f) * 1.8f;
                        Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
                        pos += side * weave;
                        pos.y = GroundHeightAt(pos.x, pos.z, SiteLayout.HillElevation) + 0.02f;
                        Vector3 lookDir = (dir + side * (Mathf.Cos(Time.time * 1.6f + i) * 0.30f)).normalized;
                        Quaternion sRot = Quaternion.Slerp(searchers[i].rotation, Quaternion.LookRotation(lookDir), 1f - Mathf.Exp(-7.5f * dt));
                        searchers[i].SetPositionAndRotation(pos, sRot);
                        centroid += pos;
                        count++;
                    }
                    if (count > 0) centroid /= count;

                    if (cam)
                    {
                        float liftU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.30f));
                        float heightAbove = Mathf.Lerp(14f, 48f, liftU) + u * 8f;
                        Vector3 topDownPos = centroid + new Vector3(Mathf.Sin(u * 1.4f) * 5.0f, heightAbove, -10.5f + u * 4.0f);
                        Vector3 camPos = u < 0.26f
                            ? Vector3.Lerp(aerialStartPos, topDownPos, Mathf.SmoothStep(0f, 1f, u / 0.26f))
                            : Vector3.Lerp(cam.transform.position, topDownPos, 1f - Mathf.Exp(-2.8f * dt));

                        Vector3 downTarget = centroid + new Vector3(0f, 0f, 6.5f);
                        Quaternion topDownRot = Quaternion.LookRotation((downTarget - camPos).normalized);
                        cam.transform.SetPositionAndRotation(
                            camPos,
                            u < 0.26f ? Quaternion.Slerp(aerialStartRot, topDownRot, Mathf.SmoothStep(0f, 1f, u / 0.26f))
                                      : Quaternion.Slerp(cam.transform.rotation, topDownRot, 1f - Mathf.Exp(-3.5f * dt)));
                    }
                });

                // Fade to pure black -> dramatic THAT NIGHT title reveal!
                cinematicCaptionAlpha = 0f;
                yield return FadeToBlack(2.2f);
                if (explorer != null) explorer.MuteForestWind = true;
                if (ambience) ambience.SetScene(AmbienceScene.Silent);
                cinematicLetterbox = false;

                yield return new WaitForSeconds(1.2f);
                titleCard = true;
                yield return new WaitForSeconds(6.0f);
            }
            finally
            {
                cinematicLetterbox = false;
                cinematicCaptionAlpha = 0f;
                cinematicTimeCaption = "";
                cinematicCeremonyTitle = "";
                cinematicCeremonyMeaning = "";
                shake = 0f;

                if (groomAnim) Destroy(groomAnim);
                if (groom) groom.enabled = groomNpcWasEnabled;
                if (motherAnim) Destroy(motherAnim);
                if (mother)
                {
                    mother.IsDancingRomvong = false;
                    mother.enabled = motherNpcWasEnabled;
                }

                // Restore daytime stage chairs & music objects cleanly
                foreach (var obj in hiddenNightStageObjects)
                    if (obj) obj.SetActive(true);

                // Restore static guests cleanly
                for (int i = 0; i < staticGuests.Length; i++)
                    if (staticGuests[i]) staticGuests[i].gameObject.SetActive(staticGuestWasActive[i]);

                foreach (var obj in tempObjects)
                    if (obj) Destroy(obj);
                foreach (var mat in tempMaterials)
                    if (mat) Destroy(mat);

                SequenceBusy = false;
            }
        }

        // =========================================================================
        // DEDICATED YOUNG KHMER BRIDE + 10 REALISTIC RIGGED KHMER GUESTS
        // =========================================================================

        KhmerHumanAnimator BuildYoungKhmerBride(List<GameObject> tempObjects, List<Material> tempMats)
        {
            if (!mother) return null;
            var clone = Instantiate(mother.gameObject);
            clone.name = "Young Khmer Bride (Bopha)";
            StripCharacterControllers(clone);

            // Apply full distinct Young Khmer Bride style: youthful 22yo face, golden Chada crown,
            // cascading black bridal hair, royal gold Sbai bodice & crimson-gold Sampot Hol (NOT Mother!)
            KhmerCharacterStyler.ApplyStyle(clone, KhmerCharacterStyle.YoungBride, tempMats);

            var anim = clone.AddComponent<KhmerHumanAnimator>();
            anim.Initialize(maleRig: false, phase: 0.0f);
            tempObjects.Add(clone);
            return anim;
        }

        List<KhmerHumanAnimator> SpawnTenRealisticKhmerGuests(List<GameObject> tempObjects, List<Material> tempMats)
        {
            var list = new List<KhmerHumanAnimator>();
            if (!mother && !groom) return list;

            KhmerCharacterStyle[] femaleGuestStyles =
            {
                KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid,
                KhmerCharacterStyle.GuestFemale2_LotusPinkCousin,
                KhmerCharacterStyle.GuestFemale3_PeacockBobFriend,
                KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama,
                KhmerCharacterStyle.GuestFemale5_PurpleElderAunt,
            };

            KhmerCharacterStyle[] maleGuestStyles =
            {
                KhmerCharacterStyle.GuestMale1_ElderAcharWhite,
                KhmerCharacterStyle.GuestMale2_YoungFriendNavy,
                KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama,
                KhmerCharacterStyle.GuestMale4_YoungCousinOlive,
                KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses,
            };

            for (int i = 0; i < 10; i++)
            {
                bool makeMale = (i % 2 == 1) && groom != null;
                if (!makeMale && !mother) makeMale = true;
                GameObject template = makeMale ? groom.gameObject : mother.gameObject;
                if (!template) continue;

                int idx = i / 2;
                KhmerCharacterStyle style = makeMale
                    ? maleGuestStyles[idx % maleGuestStyles.Length]
                    : femaleGuestStyles[idx % femaleGuestStyles.Length];

                var clone = Instantiate(template);
                clone.name = $"Khmer Wedding Guest - {style}";
                StripCharacterControllers(clone);

                // Every single guest gets a unique face, skin tone, clothing texture, height/build, 3D hairstyle & accessories!
                KhmerCharacterStyler.ApplyStyle(clone, style, tempMats);

                var anim = clone.AddComponent<KhmerHumanAnimator>();
                anim.Initialize(maleRig: makeMale, phase: i * 0.73f);
                tempObjects.Add(clone);
                list.Add(anim);
            }
            return list;
        }

        // =========================================================================
        // NIGHT RECEPTION: HIDE DAYTIME CHAIR STAGE / MUSIC AREA + CAMBODIAN BASS TOWERS
        // =========================================================================

        void HideDaytimeStageChairsAndMusicArea(List<GameObject> hiddenOut)
        {
            var weddingRoot = GameObject.Find("Wedding");
            if (!weddingRoot) return;

            foreach (var tr in weddingRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!tr || !tr.gameObject.activeSelf) continue;
                string n = tr.name;
                string low = n.ToLowerInvariant();

                // 1. Hide daytime photo chair stage ("Entrance guest photo corner" & "Ivory covered photo chair")
                if (low.Contains("photo chair") || low.Contains("photo corner"))
                {
                    tr.gameObject.SetActive(false);
                    hiddenOut.Add(tr.gameObject);
                    continue;
                }

                // 2. Hide daytime row of red chairs inside the Right Dance & Traditional Event Zone
                if (low.Contains("red plastic chair") && tr.position.x > 4.0f)
                {
                    tr.gameObject.SetActive(false);
                    hiddenOut.Add(tr.gameObject);
                    continue;
                }

                // 3. Hide daytime traditional brass music-area props inside the Wedding marquee
                if (low.Contains("old ceremonial brass"))
                {
                    tr.gameObject.SetActive(false);
                    hiddenOut.Add(tr.gameObject);
                }
            }
        }

        GameObject BuildCambodianBassSpeakerTowers(Vector3 danceCenter, List<Material> tempMats)
        {
            var root = new GameObject("Cambodian Night Wedding Bass Speaker Towers");

            var cabinetMat = MakeStdMat(new Color(0.06f, 0.06f, 0.07f), 0.22f, 0.1f, tempMats);
            var grilleMat  = MakeStdMat(new Color(0.14f, 0.15f, 0.17f), 0.45f, 0.6f, tempMats);
            var coneMat    = MakeStdMat(new Color(0.02f, 0.02f, 0.025f), 0.35f, 0.1f, tempMats);
            var trimMat    = MakeStdMat(new Color(0.85f, 0.20f, 0.18f), 0.65f, 0.4f, tempMats);

            var wooferCones = new List<Transform>();
            var partyLights = new List<Light>();

            // Iconic twin stacked Khmer wedding bass speaker towers placed cleanly right beside the dance floor!
            Vector3[] towerPositions =
            {
                new(17.6f, GroundHeightAt(17.6f, -5.0f, SiteLayout.HillElevation), -5.0f),
                new(17.6f, GroundHeightAt(17.6f,  1.4f, SiteLayout.HillElevation),  1.4f),
            };

            for (int tIdx = 0; tIdx < towerPositions.Length; tIdx++)
            {
                Vector3 tp = towerPositions[tIdx];
                var tower = new GameObject($"Khmer Bass Stack {tIdx + 1}");
                tower.transform.SetParent(root.transform, false);
                Vector3 faceDance = danceCenter - tp; faceDance.y = 0f;
                tower.transform.SetPositionAndRotation(tp, Quaternion.LookRotation(faceDance.normalized));

                // Dual stacked 18-inch Bass Subwoofer Cabinets (bottom + mid)
                for (int stack = 0; stack < 2; stack++)
                {
                    float y = 0.52f + stack * 1.04f;
                    AddVisualPart(tower.transform, $"SubCabinet_{stack}", new Vector3(0f, y, 0f), new Vector3(1.18f, 0.98f, 0.88f), cabinetMat, PrimitiveType.Cube);
                    AddVisualPart(tower.transform, $"SubTrim_{stack}", new Vector3(0f, y, 0.43f), new Vector3(1.10f, 0.90f, 0.04f), grilleMat, PrimitiveType.Cube);
                    // Big pulsing 18-inch subwoofer cone!
                    var cone = AddVisualPart(tower.transform, $"BassCone_{stack}", new Vector3(0f, y, 0.45f), new Vector3(0.68f, 0.08f, 0.68f), coneMat, PrimitiveType.Cylinder);
                    cone.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    wooferCones.Add(cone);
                    // Glowing LED accent strip
                    AddVisualPart(tower.transform, $"RedAccent_{stack}", new Vector3(0f, y + 0.44f, 0.45f), new Vector3(0.92f, 0.03f, 0.03f), trimMat, PrimitiveType.Cube);
                }

                // Top Mid-High Concert Horn Speaker Cabinet
                AddVisualPart(tower.transform, "TopHornCabinet", new Vector3(0f, 2.52f, 0f), new Vector3(0.92f, 0.86f, 0.72f), cabinetMat, PrimitiveType.Cube);
                var topCone = AddVisualPart(tower.transform, "MidCone", new Vector3(0f, 2.38f, 0.36f), new Vector3(0.46f, 0.07f, 0.46f), coneMat, PrimitiveType.Cylinder);
                topCone.localRotation = Quaternion.Euler(90f, 0f, 0f);
                wooferCones.Add(topCone);

                // Warm festive wedding dance light mounted on top of the bass stack!
                var lampGo = new GameObject($"BassPartyLight_{tIdx + 1}");
                lampGo.transform.SetParent(tower.transform, false);
                lampGo.transform.localPosition = new Vector3(0f, 3.15f, 0.35f);
                var light = lampGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = tIdx == 0 ? new Color(1.0f, 0.62f, 0.24f) : new Color(1.0f, 0.34f, 0.48f);
                light.intensity = 3.2f;
                light.range = 13f;
                light.shadows = LightShadows.None;
                partyLights.Add(light);
            }

            // Amplifier / Mixer Deck Table tucked neatly between the two bass stacks
            Vector3 ampPos = new(18.1f, GroundHeightAt(18.1f, -1.8f, SiteLayout.HillElevation), -1.8f);
            var amp = new GameObject("Khmer Wedding Sound Amp Rack");
            amp.transform.SetParent(root.transform, false);
            amp.transform.SetPositionAndRotation(ampPos, Quaternion.Euler(0f, -90f, 0f));
            AddVisualPart(amp.transform, "AmpRack", new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.05f, 0.65f), cabinetMat, PrimitiveType.Cube);
            AddVisualPart(amp.transform, "MixerPanel", new Vector3(0f, 1.12f, 0.04f), new Vector3(0.96f, 0.09f, 0.52f), grilleMat, PrimitiveType.Cube);

            var pulse = root.AddComponent<CambodianBassPulse>();
            pulse.Init(wooferCones.ToArray(), partyLights.ToArray());
            return root;
        }

        // =========================================================================
        // CINEMATIC HELPERS & CAMERA / PROP UTILITIES
        // =========================================================================

        static void ApplyOrganicFirstPersonCamera(Camera cam, Vector3 baseEye, Vector3 lookTarget, float t, float swayAmp, float rollAmp)
        {
            if (!cam) return;
            Vector3 eye = baseEye + new Vector3(
                Mathf.Sin(t * 1.15f) * swayAmp,
                Mathf.Sin(t * 2.05f) * (swayAmp * 0.7f),
                Mathf.Cos(t * 0.92f) * (swayAmp * 0.5f));
            Vector3 dir = lookTarget - eye;
            if (dir.sqrMagnitude < 0.0001f) dir = cam.transform.forward;
            Quaternion lookRot = Quaternion.LookRotation(dir.normalized);
            Quaternion microRoll = Quaternion.Euler(Mathf.Sin(t * 1.4f) * (rollAmp * 0.35f), 0f, Mathf.Sin(t * 0.85f) * rollAmp);
            cam.transform.SetPositionAndRotation(eye, lookRot * microRoll);
        }

        static void StripCharacterControllers(GameObject clone)
        {
            foreach (var c in clone.GetComponentsInChildren<MonoBehaviour>(true))
            {
                c.enabled = false;
                Destroy(c);
            }
            foreach (var anim in clone.GetComponentsInChildren<Animator>(true))
            {
                anim.enabled = false;
                Destroy(anim);
            }
            foreach (var col in clone.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
                Destroy(col);
            }
        }

        static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (!parent) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeepChild(parent.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }

        static Transform AddVisualPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>(); if (col) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr && mat) mr.sharedMaterial = mat;
            return go.transform;
        }

        static Material MakeStdMat(Color color, float smoothness, float metallic, List<Material> track)
        {
            var mat = new Material(Shader.Find("Standard")) { color = color };
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            track.Add(mat);
            return mat;
        }

        void PlaceRiggedGuestsInArc(List<KhmerHumanAnimator> guests, Vector3 center, float radius, float startDeg, float endDeg, KhmerAnimMode mode)
        {
            int count = guests.Count;
            for (int i = 0; i < count; i++)
            {
                if (!guests[i]) continue;
                guests[i].gameObject.SetActive(true);
                guests[i].mode = mode;
                float frac = count <= 1 ? 0.5f : i / (float)(count - 1);
                float ang = Mathf.Lerp(startDeg, endDeg, frac) * Mathf.Deg2Rad;
                float r = radius + (i % 2 == 0 ? 0f : 0.75f);
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                p.y = GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                Vector3 toC = center - p; toC.y = 0f;
                guests[i].transform.SetPositionAndRotation(p, toC.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toC.normalized) : Quaternion.identity);
            }
        }

        void SetCinematicBanner(string timeText, string titleText, string meaningText)
        {
            cinematicTimeCaption = timeText;
            cinematicCeremonyTitle = titleText;
            cinematicCeremonyMeaning = meaningText;
            cinematicCaptionAlpha = 1f;
        }

        IEnumerator QuickDissolve(System.Action onBlack)
        {
            yield return FadeToBlack(0.50f);
            onBlack?.Invoke();
            yield return new WaitForSeconds(0.10f);
            yield return FadeFromBlack(0.58f);
        }

        IEnumerator RunTimedShot(float duration, System.Action<float, float> onFrame)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                onFrame?.Invoke(u, dt);
                yield return null;
            }
        }

        /// <summary>
        /// Smooth Catmull-Rom spline sampler with arc-length-approximate parameterization so running and
        /// searching characters curve fluidly around corners (never snapping abruptly at waypoints).
        /// </summary>
        static Vector3 SampleSmoothSpline(Vector3[] pts, float u01, out Vector3 forwardDir)
        {
            forwardDir = Vector3.forward;
            if (pts == null || pts.Length == 0) return Vector3.zero;
            if (pts.Length == 1) return pts[0];
            if (pts.Length == 2)
            {
                Vector3 d = pts[1] - pts[0]; d.y = 0f;
                if (d.sqrMagnitude > 0.0001f) forwardDir = d.normalized;
                return Vector3.Lerp(pts[0], pts[1], Mathf.Clamp01(u01));
            }

            float totalLen = 0f;
            for (int i = 1; i < pts.Length; i++) totalLen += Vector3.Distance(pts[i - 1], pts[i]);
            float targetDist = Mathf.Clamp01(u01) * totalLen;

            int segIdx = pts.Length - 2;
            float segT = 1f;
            float accum = 0f;
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = Vector3.Distance(pts[i - 1], pts[i]);
                if (accum + seg >= targetDist && seg > 0.001f)
                {
                    segIdx = i - 1;
                    segT = Mathf.Clamp01((targetDist - accum) / seg);
                    break;
                }
                accum += seg;
            }

            Vector3 p0 = pts[Mathf.Max(0, segIdx - 1)];
            Vector3 p1 = pts[segIdx];
            Vector3 p2 = pts[Mathf.Min(pts.Length - 1, segIdx + 1)];
            Vector3 p3 = pts[Mathf.Min(pts.Length - 1, segIdx + 2)];

            Vector3 pos = CatmullRom(p0, p1, p2, p3, segT);
            Vector3 next = CatmullRom(p0, p1, p2, p3, Mathf.Min(1f, segT + 0.04f));
            Vector3 prev = CatmullRom(p0, p1, p2, p3, Mathf.Max(0f, segT - 0.04f));
            Vector3 tangent = next - prev;
            tangent.y = 0f;
            if (tangent.sqrMagnitude > 0.00001f) forwardDir = tangent.normalized;
            return pos;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        static GameObject CreateKhmerOfferingTray(Transform holder, List<Material> tempMats)
        {
            var go = new GameObject("Khmer Ceremonial Offering Tray");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 1.05f, 0.42f);
            var gold = MakeStdMat(new Color(0.92f, 0.74f, 0.22f), 0.8f, 0.75f, tempMats);
            var fruit = MakeStdMat(new Color(0.86f, 0.36f, 0.16f), 0.35f, 0f, tempMats);
            var leaf = MakeStdMat(new Color(0.18f, 0.48f, 0.20f), 0.2f, 0f, tempMats);
            AddVisualPart(go.transform, "Pedestal", new Vector3(0f, -0.06f, 0f), new Vector3(0.18f, 0.08f, 0.18f), gold, PrimitiveType.Cylinder);
            AddVisualPart(go.transform, "Platter", new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.03f, 0.42f), gold, PrimitiveType.Cylinder);
            AddVisualPart(go.transform, "BananaLeafCone", new Vector3(0f, 0.14f, 0f), new Vector3(0.26f, 0.18f, 0.26f), leaf, PrimitiveType.Capsule);
            AddVisualPart(go.transform, "FruitCluster", new Vector3(0.08f, 0.08f, 0.05f), new Vector3(0.15f, 0.11f, 0.15f), fruit, PrimitiveType.Sphere);
            return go;
        }

        static GameObject CreateWeddingCakeTable(Vector3 pos, List<Material> tempMats)
        {
            var go = new GameObject("Khmer Wedding Cake Table");
            go.transform.position = pos;
            var cloth = MakeStdMat(new Color(0.96f, 0.90f, 0.88f), 0.2f, 0f, tempMats);
            var cake = MakeStdMat(new Color(0.99f, 0.97f, 0.92f), 0.35f, 0f, tempMats);
            var gold = MakeStdMat(new Color(0.95f, 0.78f, 0.26f), 0.85f, 0.7f, tempMats);
            AddVisualPart(go.transform, "TableCloth", new Vector3(0f, 0.45f, 0f), new Vector3(1.05f, 0.45f, 1.05f), cloth, PrimitiveType.Cylinder);
            AddVisualPart(go.transform, "CakeTier1", new Vector3(0f, 1.02f, 0f), new Vector3(0.56f, 0.14f, 0.56f), cake, PrimitiveType.Cylinder);
            AddVisualPart(go.transform, "CakeTier2", new Vector3(0f, 1.24f, 0f), new Vector3(0.40f, 0.12f, 0.40f), cake, PrimitiveType.Cylinder);
            AddVisualPart(go.transform, "CakeTier3", new Vector3(0f, 1.42f, 0f), new Vector3(0.24f, 0.10f, 0.24f), cake, PrimitiveType.Cylinder);
            AddVisualPart(go.transform, "CakeGoldTrim", new Vector3(0f, 1.54f, 0f), new Vector3(0.10f, 0.08f, 0.10f), gold, PrimitiveType.Sphere);
            return go;
        }

        static GameObject CreatePopilCandleFlame(Vector3 pos, List<Material> tempMats)
        {
            var go = new GameObject("Cinematic Popil Sacred Flame");
            go.transform.position = pos;

            var mat = MakeStdMat(new Color(1f, 0.85f, 0.35f), 0.5f, 0f, tempMats);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.20f) * 3.5f);
            AddVisualPart(go.transform, "FlameOrb", Vector3.zero, new Vector3(0.06f, 0.11f, 0.06f), mat, PrimitiveType.Sphere);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.36f);
            light.intensity = 2.6f;
            light.range = 5.5f;
            light.shadows = LightShadows.None;
            return go;
        }

        static GameObject CreatePkaSlaPetalShower(Vector3 pos)
        {
            var go = new GameObject("Cinematic Pka Sla Flower Shower");
            go.transform.position = pos;
            var runner = go.AddComponent<PkaSlaPetalDrift>();
            runner.Init(pos);
            return go;
        }

        static GameObject CreateVillagerSearchFlashlight(Transform villagerRoot, int index, List<Material> tempMats)
        {
            Transform rHand = FindDeepChild(villagerRoot, "Bip01 R Hand");
            var holder = new GameObject("Villager Search Flashlight");
            holder.transform.SetParent(villagerRoot, false);
            holder.transform.localPosition = new Vector3(0.24f, 1.32f, 0.35f);
            holder.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            var bodyMat = MakeStdMat(new Color(0.08f, 0.09f, 0.10f), 0.55f, 0.7f, tempMats);
            var barrel = AddVisualPart(holder.transform, "FlashlightBody", new Vector3(0f, 0f, 0.08f), new Vector3(0.045f, 0.13f, 0.045f), bodyMat, PrimitiveType.Cylinder);
            barrel.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var spot = holder.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = (index % 2 == 0) ? new Color(1.0f, 0.90f, 0.72f) : new Color(0.95f, 0.96f, 0.86f);
            spot.intensity = 6.8f;
            spot.range = 34f;
            spot.spotAngle = 46f;
            spot.shadows = LightShadows.None;

            var mat = MakeStdMat(new Color(1f, 0.92f, 0.70f), 0.5f, 0f, tempMats);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.84f, 0.50f) * 4.4f);
            AddVisualPart(holder.transform, "LanternGlow", new Vector3(0f, 0f, 0.18f), Vector3.one * 0.16f, mat, PrimitiveType.Sphere);

            var tracker = holder.AddComponent<HandFlashlightAim>();
            var humanAnim = villagerRoot.GetComponent<KhmerHumanAnimator>();
            tracker.Init(villagerRoot, rHand, humanAnim ? humanAnim.phaseOffset : index * 0.73f);
            return holder;
        }
    }

    /// <summary>Locks a villager's flashlight neatly to their right hand while keeping the beam aimed forward cleanly as their arm sweeps.</summary>
    public sealed class HandFlashlightAim : MonoBehaviour
    {
        Transform ownerRoot, handBone;
        float phase;

        public void Init(Transform root, Transform hand, float phaseOffset)
        {
            ownerRoot = root;
            handBone = hand;
            phase = phaseOffset;
        }

        void LateUpdate()
        {
            if (!ownerRoot) return;
            if (handBone) transform.position = handBone.position;
            float sweep = Mathf.Sin(Time.time * 1.95f + phase) * 24f;
            float pitch = 11f + Mathf.Sin(Time.time * 3.1f + phase) * 3.5f;
            transform.rotation = ownerRoot.rotation * Quaternion.Euler(pitch, sweep, 0f);
        }
    }

    /// <summary>Pulses the Cambodian wedding subwoofer cones and warm party lights to the Romvong bass beat.</summary>
    public sealed class CambodianBassPulse : MonoBehaviour
    {
        Transform[] cones;
        Vector3[] baseScales;
        Light[] lights;

        public void Init(Transform[] wooferCones, Light[] partyLights)
        {
            cones = wooferCones;
            lights = partyLights;
            baseScales = new Vector3[cones.Length];
            for (int i = 0; i < cones.Length; i++)
                baseScales[i] = cones[i] ? cones[i].localScale : Vector3.one;
        }

        void Update()
        {
            if (cones == null) return;
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 6.2f)), 3.0f);
            for (int i = 0; i < cones.Length; i++)
            {
                if (!cones[i]) continue;
                Vector3 b = baseScales[i];
                cones[i].localScale = new Vector3(b.x * (1f + beat * 0.08f), b.y * (1f + beat * 0.45f), b.z * (1f + beat * 0.08f));
            }
            if (lights != null)
            {
                for (int i = 0; i < lights.Length; i++)
                {
                    if (!lights[i]) continue;
                    lights[i].intensity = 2.6f + beat * 1.4f + Mathf.Sin(Time.time * 2.2f + i * 2.1f) * 0.5f;
                }
            }
        }
    }

    /// <summary>Lightweight procedural golden-white Pka Sla blossom petal shower for the afternoon Khmer ceremony.</summary>
    public sealed class PkaSlaPetalDrift : MonoBehaviour
    {
        const int Count = 42;
        Transform[] petals;
        Vector3[] vels;
        float[] phases;
        Vector3 origin;
        Material petalMat;

        public void Init(Vector3 center)
        {
            origin = center;
            petals = new Transform[Count];
            vels = new Vector3[Count];
            phases = new float[Count];

            petalMat = new Material(Shader.Find("Standard")) { color = new Color(1.0f, 0.95f, 0.72f) };
            petalMat.EnableKeyword("_EMISSION");
            petalMat.SetColor("_EmissionColor", new Color(0.95f, 0.86f, 0.45f) * 0.65f);

            for (int i = 0; i < Count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Quad);
                p.name = "Petal";
                p.transform.SetParent(transform, false);
                var col = p.GetComponent<Collider>(); if (col) Destroy(col);
                var mr = p.GetComponent<MeshRenderer>(); if (mr) mr.sharedMaterial = petalMat;
                p.transform.localScale = new Vector3(Random.Range(0.05f, 0.09f), Random.Range(0.03f, 0.06f), 1f);
                p.transform.position = origin + new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(-0.5f, 1.8f), Random.Range(-1.8f, 1.8f));
                petals[i] = p.transform;
                vels[i] = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.75f, -0.35f), Random.Range(-0.22f, 0.22f));
                phases[i] = Random.Range(0f, Mathf.PI * 2f);
            }
        }

        void OnDestroy()
        {
            if (petalMat) Destroy(petalMat);
        }

        void Update()
        {
            if (petals == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < petals.Length; i++)
            {
                if (!petals[i]) continue;
                Vector3 pos = petals[i].position + vels[i] * dt;
                pos.x += Mathf.Sin(t * 2.4f + phases[i]) * 0.25f * dt;
                pos.z += Mathf.Cos(t * 2.1f + phases[i]) * 0.25f * dt;
                if (pos.y < origin.y - 3.3f)
                    pos = origin + new Vector3(Random.Range(-1.7f, 1.7f), Random.Range(0.2f, 1.4f), Random.Range(-1.7f, 1.7f));
                petals[i].position = pos;
                petals[i].rotation = Quaternion.Euler(t * 60f + phases[i] * 50f, t * 45f, phases[i] * 90f);
            }
        }
    }
}
