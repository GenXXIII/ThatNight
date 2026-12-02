using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT I — MORNING WEDDING (6:00 AM – 11:30 AM):
    /// 1. Village Sunrise Aerial
    /// 2. Hae Kon Komlos marching along the curved dirt HillRoad (2 kids Jerng Pean, poised Groom in front,
    ///    2 Sub-Grooms, 2 Pka holders, 40 unique guests in 2 rows)
    /// 3. Arrival & Mother's authentic Sompeah welcome at wedding entrance
    /// 4. NEW: Bopha gracefully walking down the wooden stilt house stairs & walking to meet Groom
    /// 5. Sien Doan Taa (Ancestor Ceremony) INSIDE the stilt house (01 HOUSE, y = 23.70)
    /// 6. Gaat Sah (Hair-Cutting) ON THE 6-CHAIR STAGE (y = 21.24, couple + all 6 flanking attendants seated!)
    /// 7. Family Blessings close-up on stage
    /// 8. Traditional Tea Ceremony INSIDE the stilt house (y = 23.70)
    /// 9. Family Gathering & Midday Lunch seated accurately on verified round banquet chairs.
    /// </summary>
    public sealed class MorningWeddingSection
    {
        // Exact curved dirt HillRoad centerline ending squarely IN FRONT OF THE ENTRANCE ARCHWAY (x = 0, z = -16.4 -> -14.8)!
        static readonly Vector3[] HillRoadSpline =
        {
            new(38f, 20.88f, -52f),
            new(32f, 20.88f, -44f),
            new(26f, 20.88f, -37f),
            new(20f, 20.88f, -31f),
            new(14f, 20.88f, -26f),
            new( 8f, 20.88f, -22.5f),
            new( 3f, 20.88f, -20.5f),
            new( 0f, 20.88f, -19.0f),
            new( 0f, 20.88f, -17.0f),
            new( 0f, 20.88f, -14.8f),
        };

        // Exact verified stilt house front wooden staircase path (veranda y = 23.70 -> mid-landing -> red carpet y = 21.02)
        public static readonly Vector3[] HouseStairPath =
        {
            new( 0.45f, 23.70f, 15.20f),
            new( 1.55f, 23.62f, 14.20f),
            new( 1.72f, 23.03f, 13.00f),
            new( 1.70f, 22.47f, 12.00f),
            new( 1.65f, 22.30f, 11.40f),
            new( 0.90f, 22.05f, 10.95f),
            new( 0.65f, 21.68f, 10.20f),
            new( 0.05f, 21.30f,  9.70f),
            new(-0.30f, 21.02f,  8.95f),
        };

        // Verified 6-Chair Gaat Sah Stage seat coordinates (y = 21.24)
        static readonly (Vector3 pos, float rotY)[] SixAttendantStageChairs =
        {
            (new(11.70f, 21.24f, 1.98f), 164f), // Bridesmaid 1
            (new(14.70f, 21.24f, 1.98f), 196f), // Groomsman 1
            (new(10.98f, 21.24f, 1.62f), 150f), // Bridesmaid 2
            (new(15.42f, 21.24f, 1.62f), 210f), // Groomsman 2
            (new(10.35f, 21.24f, 1.15f), 135f), // Bridesmaid 3
            (new(16.05f, 21.24f, 1.15f), 225f), // Groomsman 3
        };

        static readonly Vector3[] StageAudienceFrontSeats =
        {
            new(10.80f, 21.00f, -4.50f),
            new(11.90f, 21.00f, -4.50f),
            new(12.70f, 21.00f, -4.50f),
            new(13.70f, 21.00f, -4.50f),
        };

        struct RoadWalker
        {
            public KhmerHumanAnimator Anim;
            public float RelArcOffset; // meters ahead (+) or behind (-) Groom along HillRoad
            public float LatOffset;    // meters right (+) or left (-) perpendicular to HillRoad
            public float YawJitter;
            public KhmerAnimMode WalkMode;
            public KhmerAnimMode IdleMode;
            public bool BowOnArrive;
        }

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            ctx.Director.currentScene = GameScene.Scene06_Ceremony;
            ctx.Light.ApplySunrise();
            ctx.Audio.PlayMorningBirds(0.24f);

            // Remove house-floor fruit prop (Chhoeng Phle Chheu) during & after Hae Kon Komlos!
            cast.SetHouseFruitFloorPropVisible(false);

            float roadLen = CinematicCameraRig.MeasureSplineLength(HillRoadSpline);
            // Groom starts centered squarely IN FRONT of the wedding entrance approach (x = 0, z ~ -21.5 -> -15.2)
            // with all 40 guests curving gracefully behind him down the dirt HillRoad!
            float groomStartS = roadLen - 9.0f;
            var walkers = new List<RoadWalker>(48);
            var processionProps = new List<GameObject>();

            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.dignifiedGait = true;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                walkers.Add(new RoadWalker
                {
                    Anim = cast.Groom,
                    RelArcOffset = 0f,
                    LatOffset = 0f,
                    WalkMode = KhmerAnimMode.WalkNatural,
                    IdleMode = KhmerAnimMode.IdleWarm,
                    BowOnArrive = true
                });
            }
            if (cast.Bride) cast.Bride.gameObject.SetActive(false); // Bride waits inside stilt house until invited out
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.SampeahBow;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                Vector3 mp = new(-1.65f, CinematicCameraRig.GroundHeightAt(-1.65f, -13.2f, SiteLayout.HillElevation) + 0.02f, -13.2f);
                cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, 152f, 0f));
            }

            // A. 2 Kids in front of Groom holding ornate golden Jerng Pean
            float[] kidLat = { -0.82f, 0.82f };
            KhmerCharacterStyle[] kidStyles = { KhmerCharacterStyle.ChildJerngPeanBoy, KhmerCharacterStyle.ChildJerngPeanGirl };
            for (int k = 0; k < 2; k++)
            {
                var kid = cast.SpawnProcessionOnlyActor(male: k == 0, kidStyles[k], $"Hae Kon Komlos - Kid Jerng Pean {k + 1}", k * 0.61f, castShadows: true, uniqueVariantId: 22 + k);
                if (!kid) continue;
                processionProps.Add(props.CreateJerngPeanTray(kid.transform));
                walkers.Add(new RoadWalker
                {
                    Anim = kid,
                    RelArcOffset = 1.55f,
                    LatOffset = kidLat[k],
                    WalkMode = KhmerAnimMode.CarryTrayWalk,
                    IdleMode = KhmerAnimMode.CarryTrayWalk
                });
            }

            // B. Beside Groom — Inner Left & Inner Right: 2 Sub-Grooms (distinct outfits)
            float[] sgLat = { -1.18f, 1.18f };
            int[] sgVars = { 20, 21 };
            for (int s = 0; s < 2; s++)
            {
                var sg = cast.SpawnProcessionOnlyActor(male: true, KhmerCharacterStyle.SubGroom, $"Hae Kon Komlos - Sub-Groom {s + 1}", 1.1f + s * 0.55f, castShadows: true, uniqueVariantId: sgVars[s]);
                if (!sg) continue;
                sg.dignifiedGait = true;
                walkers.Add(new RoadWalker
                {
                    Anim = sg,
                    RelArcOffset = -0.25f,
                    LatOffset = sgLat[s],
                    WalkMode = KhmerAnimMode.WalkNatural,
                    IdleMode = KhmerAnimMode.IdleWarm,
                    BowOnArrive = true
                });
            }

            // C. Outer Left & Outer Right ("more aside"): 2 Ceremonial Pka Sla Holders
            float[] pkaLat = { -2.28f, 2.28f };
            KhmerCharacterStyle[] pkaStyles = { KhmerCharacterStyle.PkaBearerFemale, KhmerCharacterStyle.PkaBearerMale };
            int[] pkaVars = { 21, 23 };
            for (int p = 0; p < 2; p++)
            {
                var ph = cast.SpawnProcessionOnlyActor(male: p == 1, pkaStyles[p], $"Hae Kon Komlos - Pka Holder {p + 1}", 1.8f + p * 0.67f, castShadows: true, uniqueVariantId: pkaVars[p]);
                if (!ph) continue;
                processionProps.Add(props.CreateCeremonialPkaSla(ph.transform));
                walkers.Add(new RoadWalker
                {
                    Anim = ph,
                    RelArcOffset = -0.52f,
                    LatOffset = pkaLat[p],
                    WalkMode = KhmerAnimMode.HoldPkaWalk,
                    IdleMode = KhmerAnimMode.HoldPkaWalk
                });
            }

            // D. Behind Groom — 40 Uniquely Dressed Procession Guests in 2 Neat Rows following the curved HillRoad!
            const int processionCount = 40;
            KhmerCharacterStyle[] fStyles = { KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin, KhmerCharacterStyle.GuestFemale3_PeacockBobFriend, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama, KhmerCharacterStyle.GuestFemale5_PurpleElderAunt };
            KhmerCharacterStyle[] mStyles = { KhmerCharacterStyle.GuestMale1_ElderAcharWhite, KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama, KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses };
            int nextF = 5, nextM = 5;

            for (int i = 0; i < processionCount; i++)
            {
                int row = i / 2;
                bool isLeft = (i % 2 == 0);
                KhmerHumanAnimator gAnim;
                if (i < cast.CoreGuests.Count)
                {
                    gAnim = cast.CoreGuests[i];
                    gAnim.gameObject.SetActive(true);
                }
                else
                {
                    bool makeMale = ((row + (isLeft ? 0 : 1)) % 2 == 1);
                    int vId = makeMale ? nextM++ : nextF++;
                    var st = makeMale ? mStyles[vId % 5] : fStyles[vId % 5];
                    gAnim = cast.SpawnProcessionOnlyActor(makeMale, st, $"Hae Kon Komlos - Guest {i + 1}", i * 0.43f, castShadows: row < 7, uniqueVariantId: vId);
                    if (!gAnim) continue;
                }
                processionProps.Add(props.CreateKhmerOfferingTray(gAnim.transform, i, castShadows: row < 7));
                walkers.Add(new RoadWalker
                {
                    Anim = gAnim,
                    RelArcOffset = -2.15f - row * 1.05f + Mathf.Cos(i * 1.73f) * 0.07f,
                    LatOffset = (isLeft ? -1.12f : 1.12f) + Mathf.Sin(i * 2.17f) * 0.08f,
                    YawJitter = Mathf.Sin(i * 1.3f) * 3.0f,
                    WalkMode = KhmerAnimMode.CarryTrayWalk,
                    IdleMode = KhmerAnimMode.CarryTrayWalk
                });
            }

            void UpdateProcessionOnRoad(float groomArcS, bool walking, bool bowing)
            {
                for (int i = 0; i < walkers.Count; i++)
                {
                    var w = walkers[i];
                    if (!w.Anim) continue;
                    float sPos = groomArcS + w.RelArcOffset;
                    Vector3 center = CinematicCameraRig.SampleSplineAtDistance(HillRoadSpline, sPos, out Vector3 fwd);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = center + right * w.LatOffset;
                    p.y = CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                    Quaternion rot = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, w.YawJitter, 0f);
                    w.Anim.transform.SetPositionAndRotation(p, rot);
                    w.Anim.mode = (bowing && w.BowOnArrive) ? KhmerAnimMode.SampeahBow : (walking ? w.WalkMode : w.IdleMode);
                }
            }

            UpdateProcessionOnRoad(groomStartS, walking: true, bowing: false);
            cast.ResetAllMotionTrackers();
            foreach (var w in walkers) if (w.Anim) w.Anim.ResetMotionTracking();

            // =====================================================================
            // SHOT 001 — VILLAGE MORNING ESTABLISHING AERIAL (24mm)
            // =====================================================================
            ctx.SetBanner("6:00 AM  ·  MORNING CEREMONY", "VILLAGE SUNRISE",
                "Dawn breaks over the Cambodian countryside as the groom's procession gathers along the village road.");
            cam.SetLens(24f, focusDist: 38f, focusRange: 40f, bokehStrength: 0f);
            Vector3 s1A = new(36.0f, 38.5f, -56.0f);
            Vector3 s1B = new(22.0f, 32.5f, -40.0f);
            Vector3 s1Look = new(10.0f, 21.5f, -24.0f);
            cam.SnapPose(s1A, s1Look);
            yield return ctx.FadeFromBlack(1.1f);

            bool phlengStarted = false;
            yield return ctx.RunShot("S01_Morning_VillageSunrise", 4.6f, (u, dt) =>
            {
                if (!phlengStarted && u > 0.60f) { phlengStarted = true; ctx.Audio.PlayPhlengKar(0.32f); }
                float s = Mathf.SmoothStep(0f, 1f, u);
                // Procession already gently advancing smoothly during the opening aerial!
                UpdateProcessionOnRoad(groomStartS - 1.2f + u * 1.2f, walking: true, bowing: false);
                cam.ApplyPose(Vector3.Lerp(s1A, s1B, s), Vector3.Lerp(s1Look, new Vector3(4f, 21.8f, -21f), s), Time.time, 0.016f, 0.22f);
            });

            // =====================================================================
            // SHOT 002 — TOP EDGE OF WEDDING: HAE KON KOMLOS APPROACHING FRONT ENTRANCE (24mm)
            // =====================================================================
            ctx.SetBanner("6:15 AM  ·  MORNING CEREMONY", "HAE KON KOMLOS — Groom's Procession",
                "Following the village road straight to the front entrance, two children carrying Jerng Pean lead the groom, groomsmen, Pka bearers, and 40 relatives.");
            ctx.Audio.PlayCrowdAmbience(0.14f);
            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_MorningProcession());
            cam.SetLens(24f, focusDist: 16f, focusRange: 28f, bokehStrength: 0f);
            Vector3 s2A = new(2.0f, SiteLayout.HillElevation + 8.5f, SiteLayout.RoofFront - 0.10f);
            Vector3 s2B = new(-1.8f, SiteLayout.HillElevation + 8.1f, SiteLayout.RoofFront - 0.20f);
            Vector3 s2LookA = new(4.5f, SiteLayout.HillElevation + 0.9f, -23.5f);
            Vector3 s2LookB = new(1.2f, SiteLayout.HillElevation + 1.0f, -20.0f);
            cam.SnapPose(s2A, s2LookA);

            // Procession walks smoothly from u = 0 to u = 1 (zero stand-still pause before walking!)
            yield return ctx.RunShot("S02_Morning_HaeKonKomlos_TopEdge", 5.0f, (u, dt) =>
            {
                UpdateProcessionOnRoad(groomStartS + u * 2.2f, walking: true, bowing: false);
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s2A, s2B, s), Vector3.Lerp(s2LookA, s2LookB, s), Time.time, 0.010f, 0.24f);
            });

            // =====================================================================
            // SHOT 003 — LOW-ANGLE FOOTSTEPS & CEREMONIAL TRAYS ON DIRT ROAD (50mm)
            // =====================================================================
            ctx.Audio.PlayFootsteps(0.36f);
            cam.SetLens(50f, focusDist: 2.8f, focusRange: 2.2f, bokehStrength: 0.40f);
            yield return ctx.RunShot("S03_Morning_FootstepsAndTrays", 3.6f, (u, dt) =>
            {
                float curS = groomStartS + 2.2f + u * 2.0f;
                UpdateProcessionOnRoad(curS, walking: true, bowing: false);
                Vector3 roadPt = CinematicCameraRig.SampleSplineAtDistance(HillRoadSpline, curS + 1.2f, out Vector3 fwd);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = roadPt + fwd * 0.9f - right * 2.15f + Vector3.up * Mathf.Lerp(0.55f, 1.32f, s);
                Vector3 look = roadPt - fwd * 0.6f + Vector3.up * Mathf.Lerp(0.35f, 1.05f, s);
                cam.ApplyPose(eye, look, Time.time, 0.012f, 0.35f);
            });

            // =====================================================================
            // SHOT 004 — DEDICATED HERO TRACKING: POISED GROOM WALKING IN FRONT (50mm)
            // =====================================================================
            cam.SetLens(50f, focusDist: 3.1f, focusRange: 2.4f, bokehStrength: 0.34f);
            yield return ctx.RunShot("S04_Morning_GroomTracking", 4.6f, (u, dt) =>
            {
                float curS = groomStartS + 4.2f + u * 2.0f;
                UpdateProcessionOnRoad(curS, walking: true, bowing: false);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : CinematicCameraRig.SampleSplineAtDistance(HillRoadSpline, curS, out _);
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = Vector3.Cross(Vector3.up, gFwd).normalized;
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = gPos + gFwd * Mathf.Lerp(3.35f, 2.75f, s) + gRight * Mathf.Lerp(0.75f, -0.55f, s) + Vector3.up * 1.56f;
                Vector3 look = gPos + Vector3.up * 1.42f;
                cam.ApplyPose(eye, look, Time.time, 0.010f, 0.28f);
            });

            // =====================================================================
            // SHOT 005 — ARRIVAL SQUARELY IN FRONT OF WEDDING ENTRANCE ARCHWAY (40mm)
            // =====================================================================
            ctx.SetBanner("6:45 AM  ·  ARRIVAL AT THE WEDDING ENTRANCE", "WELCOMING THE PROCESSION",
                "Groom stands squarely in front of the wedding entrance as Mother greets his family with a respectful Sompeah.");
            yield return ctx.RunShot("S05_Morning_ArrivalOTS", 4.6f, (u, dt) =>
            {
                float walkPhase = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.45f));
                // Arrives dead-center at x = 0, z = -15.3 right in front of the entrance archway!
                float curS = groomStartS + 6.2f + walkPhase * 1.4f;
                UpdateProcessionOnRoad(curS, walking: u < 0.45f, bowing: u >= 0.45f);
                if (cast.Mother && cast.Groom)
                {
                    Vector3 toG = cast.Groom.transform.position - cast.Mother.transform.position; toG.y = 0f;
                    if (toG.sqrMagnitude > 0.01f) cast.Mother.transform.rotation = Quaternion.LookRotation(toG.normalized);
                }
                float focusD = Mathf.Lerp(1.35f, 3.8f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.55f)));
                cam.SetLens(40f, focusDist: focusD, focusRange: 2.5f, bokehStrength: 0.36f);
                Vector3 eye = new(Mathf.Lerp(-2.55f, -2.05f, u), SiteLayout.HillElevation + 1.54f, Mathf.Lerp(-12.1f, -12.65f, u));
                Vector3 look = cast.Groom ? cast.Groom.transform.position + Vector3.up * 1.32f : new Vector3(0.0f, 22.3f, -15.3f);
                cam.ApplyPose(eye, look, Time.time, 0.009f, 0.25f);
            });

            // =====================================================================
            // SHOT 005B & 005C — BOPHA & MOTHER (HOLDING HANDS) + 3 SUB-BRIDES
            // WALK DOWN STILT HOUSE STAIRS AND WALK TOWARD ENTRANCE / GROOM!
            // =====================================================================
            // 3 distinct female sub-brides (bridesmaids) from CoreGuests indices 0, 2, 4
            var subBrides = new List<KhmerHumanAnimator>(3);
            yield return ctx.QuickDissolve(() =>
            {
                foreach (var p in processionProps) if (p) Object.Destroy(p);
                processionProps.Clear();
                cast.CleanupProcessionOnlyCast();
                cast.ClearAllLookTargets();
                cast.SetHouseFrontDoorsOpen(true);

                ctx.SetBanner("6:55 AM  ·  MEETING THE GROOM", "THE BRIDE DESCENDS WITH MOTHER & SUB-BRIDES",
                    "Mother holds Bopha's hand guiding her gently down the timber stairs, followed by three bridesmaids toward the entrance.");

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.mode = KhmerAnimMode.WalkStairsDown;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(HouseStairPath[0], Quaternion.Euler(0f, 150f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.dignifiedGait = true;
                    cast.Mother.mode = KhmerAnimMode.WalkStairsDown;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(HouseStairPath[0] + new Vector3(-0.48f, 0f, -0.25f), Quaternion.Euler(0f, 150f, 0f));
                }
                // Groom stands squarely IN FRONT OF THE WEDDING ENTRANCE GATE (x = 0, z = -15.45, right outside Khlok Pka Sla arch at z = -14.0)!
                if (cast.Groom)
                {
                    Vector3 gp = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, -15.45f, SiteLayout.HillElevation) + 0.02f, -15.45f);
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.mode = KhmerAnimMode.IdleWarm;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, 0f, 0f));
                }

                // Pick 3 uniquely dressed female bridesmaids (indices 0, 2, 4) to walk right behind Bopha & Mother!
                int[] femaleIdx = { 0, 2, 4 };
                var usedSet = new HashSet<int>(femaleIdx);
                for (int k = 0; k < femaleIdx.Length; k++)
                {
                    int idx = femaleIdx[k];
                    if (idx < cast.CoreGuests.Count && cast.CoreGuests[idx])
                    {
                        var sb = cast.CoreGuests[idx];
                        sb.gameObject.SetActive(true);
                        sb.dignifiedGait = true;
                        sb.mode = KhmerAnimMode.WalkStairsDown;
                        sb.emotion = KhmerEmotion.Joyful;
                        subBrides.Add(sb);
                    }
                }
                // Remaining guests line the carpet welcoming Bopha toward the entrance
                int flankCount = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    if (usedSet.Contains(i)) continue;
                    bool show = flankCount < 6;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.ClapCheer;
                    float side = (flankCount % 2 == 0) ? -2.95f : 3.05f;
                    float z = -5.2f + (flankCount / 2) * 3.2f;
                    Vector3 gp = new(side, CinematicCameraRig.GroundHeightAt(side, z, SiteLayout.HillElevation) + 0.02f, z);
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, side < 0 ? 78f : -78f, 0f));
                    flankCount++;
                }

                // Mother gently holds Bopha's hand as they walk together!
                if (cast.Mother && cast.Bride)
                {
                    cast.Mother.holdRightHandTarget = cast.Bride.LeftHandBone;
                    cast.Bride.holdLeftHandTarget = cast.Mother.RightHandBone;
                }
                cast.ResetAllMotionTrackers();
            });

            // Helper placing Bopha, Mother holding her hand beside her, and 3 sub-brides trailing gracefully along stairs!
            void UpdateBridalStairDescent(float u01, float dt)
            {
                Vector3 bp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, u01, out Vector3 bDir);
                bp.y = CinematicCameraRig.StairOrHouseHeightAt(bp.x, bp.z, maxY: bp.y + 0.85f, fallbackY: bp.y) + 0.02f;
                Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;

                if (cast.Bride)
                {
                    cast.Bride.mode = u01 < 0.90f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    Vector3 bridePos = bp + bRight * 0.28f;
                    bridePos.y = CinematicCameraRig.StairOrHouseHeightAt(bridePos.x, bridePos.z, maxY: bp.y + 0.75f, fallbackY: bp.y) + 0.02f;
                    cast.Bride.transform.SetPositionAndRotation(bridePos, Quaternion.Slerp(cast.Bride.transform.rotation, Quaternion.LookRotation(bDir), 1f - Mathf.Exp(-8f * dt)));
                    if (cast.Groom) cast.Groom.lookWorldPos = bridePos + Vector3.up * 1.45f;
                }
                if (cast.Mother)
                {
                    // Mother steps right beside Bopha on her left side, holding her hand securely down each step!
                    float mU = Mathf.Clamp01(u01 + 0.035f);
                    Vector3 mp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, mU, out Vector3 mDir);
                    Vector3 mRight = Vector3.Cross(Vector3.up, mDir).normalized;
                    mp -= mRight * 0.30f;
                    mp.y = CinematicCameraRig.StairOrHouseHeightAt(mp.x, mp.z, maxY: mp.y + 0.85f, fallbackY: mp.y) + 0.02f;
                    cast.Mother.mode = mU < 0.90f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Slerp(cast.Mother.transform.rotation, Quaternion.LookRotation(mDir), 1f - Mathf.Exp(-8f * dt)));
                }
                // 3 Sub-Brides trailing gracefully in neat order right behind Bopha & Mother down the staircase!
                float[] lagU = { 0.14f, 0.26f, 0.38f };
                float[] latOff = { -0.22f, 0.24f, -0.05f };
                for (int k = 0; k < subBrides.Count; k++)
                {
                    float sU = Mathf.Clamp01(u01 - lagU[k]);
                    Vector3 sp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, sU, out Vector3 sDir);
                    Vector3 sRight = Vector3.Cross(Vector3.up, sDir).normalized;
                    sp += sRight * latOff[k];
                    sp.y = CinematicCameraRig.StairOrHouseHeightAt(sp.x, sp.z, maxY: sp.y + 0.85f, fallbackY: sp.y) + 0.02f;
                    subBrides[k].mode = sU > 0.02f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    subBrides[k].transform.SetPositionAndRotation(sp, Quaternion.Slerp(subBrides[k].transform.rotation, Quaternion.LookRotation(sDir), 1f - Mathf.Exp(-8f * dt)));
                }
            }

            // SHOT 005B: Camera watching Mother holding Bopha's hand down the stairs with 3 sub-brides behind! (40mm)
            cam.SetLens(40f, focusDist: 4.8f, focusRange: 4.5f, bokehStrength: 0.22f);
            Vector3 stCamA = new(-2.35f, 24.10f, 10.00f);
            Vector3 stCamB = new(-2.95f, 22.65f,  6.80f);
            yield return ctx.RunShot("S05B_Morning_BrideWalksDownStairs", 5.4f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                UpdateBridalStairDescent(s, dt);
                Vector3 focusPt = cast.Bride ? cast.Bride.transform.position + Vector3.up * 1.28f : HouseStairPath[4];
                cam.ApplyPose(Vector3.Lerp(stCamA, stCamB, s), focusPt, Time.time, 0.011f, 0.30f);
            });

            // SHOT 005C: Mother holding Bopha's hand + 3 Sub-Brides walk ALL THE WAY TO THE WEDDING ENTRANCE ARCHWAY (z = -14.0) to meet Groom!
            Vector3 carpetStart = new(-0.10f, 20.90f,   8.60f);
            Vector3 carpetEnd   = new( 0.00f, 20.90f, -14.05f);
            if (cast.Bride)
                cast.Bride.lookWorldPos = cast.Groom ? cast.Groom.transform.position + Vector3.up * 1.48f : carpetEnd + Vector3.up * 1.4f;
            cam.SetLens(45f, focusDist: 3.8f, focusRange: 3.6f, bokehStrength: 0.28f);
            yield return ctx.RunShot("S05C_Morning_BrideWalkToGroom", 5.8f, (u, dt) =>
            {
                float walkU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.78f));
                bool arrived = u >= 0.78f;
                Vector3 leadPt = Vector3.Lerp(carpetStart, carpetEnd, walkU);
                Vector3 dir = (carpetEnd - carpetStart).normalized; // South (-Z) all the way to the entrance archway!
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

                if (cast.Bride)
                {
                    if (arrived) { cast.Bride.holdLeftHandTarget = null; if (cast.Mother) cast.Mother.holdRightHandTarget = null; }
                    Vector3 bp = leadPt + right * 0.28f;
                    bp.y = CinematicCameraRig.GroundHeightAt(bp.x, bp.z, SiteLayout.HillElevation) + 0.02f;
                    cast.Bride.mode = arrived ? KhmerAnimMode.SampeahBow : KhmerAnimMode.WalkNatural;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(dir));
                }
                if (cast.Mother)
                {
                    Vector3 mp = leadPt - right * 0.34f - dir * (arrived ? 0.35f : 0.05f);
                    mp.y = CinematicCameraRig.GroundHeightAt(mp.x, mp.z, SiteLayout.HillElevation) + 0.02f;
                    cast.Mother.mode = arrived ? KhmerAnimMode.IdleWarm : KhmerAnimMode.WalkNatural;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(dir));
                }
                // 3 Sub-Brides walking smoothly in a graceful V-row behind Bopha & Mother right up to the entrance!
                Vector2[] sbOffsets = { new(-0.82f, -1.65f), new(0.82f, -1.65f), new(0.0f, -2.75f) };
                for (int k = 0; k < subBrides.Count; k++)
                {
                    Vector3 sp = leadPt + right * sbOffsets[k].x + dir * sbOffsets[k].y;
                    sp.y = CinematicCameraRig.GroundHeightAt(sp.x, sp.z, SiteLayout.HillElevation) + 0.02f;
                    subBrides[k].mode = arrived ? KhmerAnimMode.IdleWarm : KhmerAnimMode.WalkNatural;
                    subBrides[k].transform.SetPositionAndRotation(sp, Quaternion.LookRotation(dir));
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = u >= 0.74f ? KhmerAnimMode.SampeahBow : KhmerAnimMode.IdleWarm;
                    if (cast.Bride) cast.Groom.lookWorldPos = cast.Bride.transform.position + Vector3.up * 1.45f;
                }

                // Leading gliding camera moving back ahead of Mother + Bopha + 3 Sub-Brides straight to Groom at the entrance archway!
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = leadPt + dir * Mathf.Lerp(4.2f, 3.4f, s) + right * Mathf.Lerp(-1.15f, -1.85f, s) + Vector3.up * 1.62f;
                Vector3 look = Vector3.Lerp(leadPt + Vector3.up * 1.35f, new Vector3(0f, SiteLayout.HillElevation + 1.32f, -14.7f), s * 0.55f);
                cam.ApplyPose(eye, look, Time.time, 0.011f, 0.30f);
            }, captureAtU: 0.84f);
            if (cast.Bride) cast.Bride.holdLeftHandTarget = null;
            if (cast.Mother) cast.Mother.holdRightHandTarget = null;
            cast.SetHouseFrontDoorsOpen(false);

            // =====================================================================
            // SHOT 006 — SIEN DOAN TAA (ANCESTOR CEREMONY INSIDE 01 HOUSE, y = 23.70)
            // =====================================================================
            GameObject indoorKeyGo = new("IndoorHouseCeremonyKeyLight");
            props.AllCreated.Add(indoorKeyGo);
            var indoorKey = indoorKeyGo.AddComponent<Light>();
            indoorKey.type = LightType.Point;
            indoorKey.color = new Color(1.0f, 0.89f, 0.72f);
            indoorKey.intensity = 2.1f;
            indoorKey.range = 10.5f;
            indoorKey.shadows = LightShadows.None;

            // Central living room woven-mat floor inside 01 HOUSE: (-1.40, 23.70, 19.53)
            Vector3 houseCenter = new(-1.40f, 23.70f, 19.53f);
            Vector3 altarPos = new(-2.86f, 25.48f, 22.84f); // Authored Riean Preah ancestral altar!

            yield return ctx.QuickDissolve(() =>
            {
                cast.ClearAllLookTargets();
                ctx.Light.ApplyLateMorning();
                ctx.Audio.DuckMusic(0.22f);
                ctx.Audio.DuckAmbience(0.06f);
                ctx.SetBanner("7:15 AM  ·  INSIDE THE STILT HOUSE", "SIEN DOAN TAA — Ancestor Ceremony",
                    "Kneeling inside the raised timber home before the family altar, Bopha and Vanna honor their ancestors.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = new Vector3(-1.35f, 25.65f, 19.85f);

                Vector3 toAltar = altarPos - houseCenter; toAltar.y = 0f;
                Quaternion faceAltar = Quaternion.LookRotation(toAltar.normalized);
                Vector3 right = Vector3.Cross(Vector3.up, toAltar.normalized).normalized;

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(houseCenter + right * 0.44f + toAltar.normalized * 0.45f, faceAltar);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(houseCenter - right * 0.44f + toAltar.normalized * 0.45f, faceAltar);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    cast.Mother.transform.SetPositionAndRotation(houseCenter + right * 0.65f - toAltar.normalized * 0.95f, faceAltar);
                }
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < 4;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.KneelSampeah;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Reverent;
                    float lat = -1.35f + i * 0.90f;
                    Vector3 ep = houseCenter + right * lat - toAltar.normalized * 1.90f;
                    ep.y = 23.70f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, faceAltar);
                }
                cast.ResetAllMotionTrackers();
            });

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_AncestorsAndHaircut());
            // Clean interior front-three-quarter angle from the altar side looking warmly across Bopha & Vanna's Sompeah!
            Vector3 s6A = new(-3.15f, 24.92f, 21.65f);
            Vector3 s6B = new(-0.35f, 24.85f, 21.95f);
            Vector3 s6Look = houseCenter + new Vector3(-0.10f, 0.92f, 0.25f);
            yield return ctx.RunShot("S06_Morning_SienDoanTaa", 4.8f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.SetLens(45f, focusDist: 2.3f, focusRange: 2.4f, bokehStrength: 0.30f);
                cam.ApplyPose(Vector3.Lerp(s6A, s6B, s), s6Look, Time.time, 0.008f, 0.25f);
            });
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // SHOT 007 — GAAT SAH (HAIR-CUTTING ON THE REAL 6-CHAIR STAGE, y = 21.24!)
            // =====================================================================
            Vector3 stageCenter = new(13.20f, 21.24f, 2.15f);
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Audio.PlayPhlengKar(0.34f);
                ctx.Audio.PlayCrowdAmbience(0.14f);
                ctx.SetBanner("8:00 AM  ·  6-CHAIR CEREMONY STAGE", "GAAT SAH — Hair-Cutting Blessing",
                    "Seated upon the ceremonial stage flanked by six attendants, Mother and elders perform the symbolic hair-cutting.");

                // Couple seated cleanly on top of the 2 tall center golden throne cushions!
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(new Vector3(12.62f, 21.30f, 2.02f), Quaternion.Euler(0f, 180f, 0f));
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(new Vector3(13.78f, 21.38f, 2.02f), Quaternion.Euler(0f, 180f, 0f));
                }
                // Mother performing Gaat Sah beside Bopha on stage
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.GaatSahCut;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(14.32f, 21.24f, 1.32f), Quaternion.Euler(0f, -40f, 0f));
                }

                // Fill ALL 6 flanking attendant chairs (3 Bridesmaids + 3 Groomsmen) + Elder Achar + front audience chairs!
                int seatIdx = 0;
                int audIdx = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    if (i == 1)
                    {
                        // Elder Achar performing Gaat Sah beside Groom on stage
                        g.mode = KhmerAnimMode.GaatSahCut;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(new Vector3(12.06f, 21.24f, 1.32f), Quaternion.Euler(0f, 40f, 0f));
                    }
                    else if (seatIdx < SixAttendantStageChairs.Length)
                    {
                        var (cPos, cRotY) = SixAttendantStageChairs[seatIdx++];
                        Vector3 forward = Quaternion.Euler(0f, cRotY, 0f) * Vector3.forward;
                        g.mode = KhmerAnimMode.SeatedChairCalm;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(cPos + forward * 0.05f, Quaternion.Euler(0f, cRotY, 0f));
                    }
                    else if (audIdx < StageAudienceFrontSeats.Length)
                    {
                        Vector3 aPos = StageAudienceFrontSeats[audIdx++];
                        g.mode = KhmerAnimMode.SeatedChairCalm;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(aPos + Vector3.forward * 0.06f, Quaternion.identity);
                    }
                    else
                    {
                        g.gameObject.SetActive(false);
                    }
                }
                cast.ResetAllMotionTrackers();
            });

            // Wide-to-medium sweeping hero shot showcasing the FULL 6-Chair Stage, couple, 6 attendants & Mother/Achar!
            cam.SetLens(40f, focusDist: 4.5f, focusRange: 4.5f, bokehStrength: 0.22f);
            Vector3 s7A = new(15.6f, 22.85f, -2.55f);
            Vector3 s7B = new(10.8f, 22.80f, -2.45f);
            yield return ctx.RunShot("S07_Morning_GaatSah", 5.0f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s7A, s7B, s), stageCenter + new Vector3(0f, 0.92f, -0.30f), Time.time, 0.011f, 0.30f);
            });

            // =====================================================================
            // SHOT 008 — FAMILY BLESSINGS CLOSE-UP ON THE 6-CHAIR STAGE (85mm)
            // =====================================================================
            ctx.SetBanner("9:00 AM  ·  MORNING BLESSINGS", "FAMILY BLESSINGS",
                "Seated in ceremonial attire, Bopha and Vanna receive warm blessings with a respectful Sompeah.");
            if (cast.Mother) cast.Mother.mode = KhmerAnimMode.BlessingReach;
            cam.SetLens(85f, focusDist: 2.6f, focusRange: 1.6f, bokehStrength: 0.48f);
            Vector3 s8A = new(12.75f, 22.42f, -0.45f);
            Vector3 s8B = new(13.65f, 22.40f, -0.25f);
            yield return ctx.RunShot("S08_Morning_FamilyBlessings", 4.0f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s8A, s8B, s), stageCenter + new Vector3(0.10f, 0.96f, -0.05f), Time.time, 0.007f, 0.25f);
            });

            // =====================================================================
            // SHOT 009 — TRADITIONAL TEA CEREMONY INSIDE 01 HOUSE (y = 23.70)
            // =====================================================================
            GameObject teaSet = null;
            yield return ctx.QuickDissolve(() =>
            {
                ctx.SetBanner("9:45 AM  ·  INSIDE THE STILT HOUSE", "TRADITIONAL TEA CEREMONY",
                    "Inside the family living room, Bopha and Vanna kneel to serve ceremonial tea to Mother and elders.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = new Vector3(-1.35f, 25.65f, 19.60f);
                teaSet = props.CreateKhmerTeaService(houseCenter + new Vector3(-0.15f, 0.01f, -0.15f));

                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.TeaPourOffer;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(houseCenter + new Vector3(-0.55f, 0f, 0.55f), Quaternion.Euler(0f, 145f, 0f));
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(houseCenter + new Vector3(0.45f, 0f, 0.55f), Quaternion.Euler(0f, 200f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(houseCenter + new Vector3(-0.10f, 0f, -1.10f), Quaternion.Euler(0f, 5f, 0f));
                }
                cast.PlaceCoreGuestsInIndoorCircle(houseCenter, floorY: 23.70f, radius: 2.35f, startDeg: -160f, endDeg: -20f, KhmerAnimMode.KneelSampeah, maxCount: 6);
                cast.ResetAllMotionTrackers();
            });

            cam.SetLens(45f, focusDist: 2.5f, focusRange: 2.4f, bokehStrength: 0.34f);
            Vector3 s9A = houseCenter + new Vector3(2.05f, 1.25f, -0.75f);
            Vector3 s9B = houseCenter + new Vector3(-2.10f, 1.28f, -0.55f);
            yield return ctx.RunShot("S09_Morning_TeaCeremony", 4.6f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s9A, s9B, s), houseCenter + new Vector3(-0.05f, 0.85f, -0.10f), Time.time, 0.009f, 0.28f);
            });
            if (teaSet) teaSet.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // SHOT 010 — FAMILY GATHERING & MIDDAY LUNCH (EXACT VERIFIED CHAIRS!)
            // =====================================================================
            yield return ctx.QuickDissolve(() =>
            {
                ctx.SetBanner("11:00 AM  ·  FAMILY GATHERING", "VILLAGE LUNCH & FELLOWSHIP",
                    "Relatives and neighbors share a lively midday feast around the round banquet tables.");
                ctx.Audio.PlayCrowdAmbience(0.24f);
                ctx.Audio.DuckMusic(0.18f);

                cast.SeatGuestsAtVerifiedBanquetTables(10);
                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.IdleWarm;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = new(-7.70f, 21.00f, -1.75f);
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, 130f, 0f));
                }
                cast.ResetAllMotionTrackers();
            });

            cam.SetLens(32f, focusDist: 6.2f, focusRange: 7.5f, bokehStrength: 0.16f);
            Vector3 s10A = new(-2.10f, SiteLayout.HillElevation + 2.45f, -7.80f);
            Vector3 s10B = new(-11.80f, SiteLayout.HillElevation + 2.35f, -7.20f);
            yield return ctx.RunShot("S10_Morning_FamilyLunch", 4.5f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = Vector3.Lerp(s10A, s10B, s);
                Vector3 look = Vector3.Lerp(new Vector3(-6.8f, SiteLayout.HillElevation + 1.15f, -2.2f), new Vector3(-7.6f, SiteLayout.HillElevation + 1.15f, -1.2f), s);
                cam.ApplyPose(eye, look, Time.time, 0.012f, 0.30f);
            });
        }
    }
}
