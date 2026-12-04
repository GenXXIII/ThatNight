using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT I & ACT II — HAE KON KOMLOS (80 BEHIND NPCs, 3 FLEXIBLE CAMERAS) & SLOW BRIDAL STAIR DESCENT:
    /// 1. Hae Kon Komlos: 2 Kids (Jerng Pean), Groom, 2 Sub-Grooms, 2 Pka Sla bearers, and 80 unique guests behind
    ///    (40 front + 40 added behind) filmed across 3 fluid curved Resident-Evil-style cameras:
    ///      - Camera 1: Top Edge (Bezier crane sweep along top front marquee edge revealing all 80 relatives)
    ///      - Camera 2: Left Edge (smooth Steadicam side-flank track along the open left edge of the column)
    ///      - Camera 3: Front (hero front-facing rising pullback ahead of Groom & 80 followers)
    /// 2. Slow Regal Bridal Stair Descent & Groom Watching (Fixed Golden Morning Time, NEVER running!):
    ///      - Shot 4: Low close-up on Bride's stepping legs & silk Sampot descending the timber stairs
    ///      - Shot 5: Tight emotional close-up on Groom's face watching her from the entrance
    ///      - Shot 6: Curved crane-down reveal of Bride walking down stairs with Mother holding her hand & 3 Sub-Brides behind
    ///      - Shot 7: Leading Steadicam glide of Bride walking forward (Mother beside holding hand + 3 Sub-Brides behind)
    ///                seamlessly launching the Clayface-trailer rhythmic montage!
    /// </summary>
    public sealed class MorningWeddingSection
    {
        // Real authored red-dirt mountain HillRoad spline built directly from SiteLayout.HillRoad
        // (~95m climbing smoothly from Southeast (51.5,-94) up to the wedding entrance archway (0,-14.8))
        static Vector3[] BuildProcessionRoadSpline() =>
            SiteLayout.BuildHillRoadSpline(
                startProgress: 0.30f,
                endProgress: 1.00f,
                samples: 40,
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -14.8f));

        // EXACT Unity-raycast verified L-shaped Wooden Entrance Staircase centerline:
        // Upper flight SE (1.30, 13.85, 23.59) -> Mid-Landing (2.05, 11.85..11.30, 22.30) -> Lower flight W-SW (-0.48, 9.78, 21.07) -> Red Carpet!
        public static readonly Vector3[] HouseStairPath =
        {
            new( 1.30f, 23.59f, 13.85f),
            new( 1.50f, 23.22f, 13.45f),
            new( 1.70f, 22.85f, 12.95f),
            new( 1.90f, 22.66f, 12.45f),
            new( 2.05f, 22.30f, 11.85f),
            new( 2.05f, 22.30f, 11.30f),
            new( 1.65f, 22.30f, 11.02f),
            new( 1.25f, 22.25f, 10.82f),
            new( 0.90f, 21.92f, 10.65f),
            new( 0.55f, 21.73f, 10.45f),
            new( 0.20f, 21.55f, 10.25f),
            new(-0.15f, 21.18f, 10.05f),
            new(-0.48f, 21.07f,  9.78f),
            new(-0.35f, 20.90f,  8.85f),
        };

        public const float WaitingGroomZ = -14.45f;
        public static readonly int[] SubBrideIndices = { 0, 2, 4 };

        sealed class RoadWalker
        {
            public KhmerHumanAnimator Anim;
            public float RelArcOffset;
            public float LatOffset;
            public float YawJitter;
            public KhmerAnimMode WalkMode;
        }

        /// <summary>
        /// Shared jitter-free placement for the Fixed-Morning Bridal Walk Anchor:
        /// Bride walking South (-Z) down the red carpet, Mother walking right beside her on her LEFT (+X)
        /// holding her hand via a single stable world-space midpoint IK, 3 Sub-Brides trailing cleanly behind
        /// in V-formation, 6 clapping guests flanking the red carpet, and Groom waiting ahead at the entrance!
        /// </summary>
        public static void StageAndUpdateBridalWalkParty(
            CinematicCastManager cast, float leadZ, bool stageFlankingGuests, float time)
        {
            Vector3 walkDir = Vector3.back; // South (-Z) toward Groom at the entrance
            Quaternion faceSouth = Quaternion.Euler(0f, 180f, 0f);
            float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation) + 0.02f;

            // Bride slightly right of carpet centerline (-X = Bride's right when facing South); Mother beside her on her LEFT (+X)
            Vector3 bridePos  = new(-0.24f, gy, leadZ);
            Vector3 motherPos = new( 0.28f, gy, leadZ + 0.06f);
            Vector3 groomPos  = new( 0.00f, CinematicCameraRig.GroundHeightAt(0f, WaitingGroomZ, SiteLayout.HillElevation) + 0.02f, WaitingGroomZ);

            // Shared stable world midpoint between Mother's right hand and Bride's left hand (visibly clasped!)
            float swayY = Mathf.Sin(time * 2.1f) * 0.012f;
            float swayZ = Mathf.Cos(time * 2.1f) * 0.014f;
            Vector3 handMid = new(0.02f, gy + 0.85f + swayY, leadZ - 0.16f + swayZ);

            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.dignifiedGait = true;
                cast.Bride.mode = KhmerAnimMode.WalkNatural;
                cast.Bride.emotion = KhmerEmotion.Joyful;
                cast.Bride.holdRightHandTarget = null;
                cast.Bride.holdRightHandWorldPos = null;
                cast.Bride.holdLeftHandTarget = null;
                cast.Bride.holdLeftHandWorldPos = handMid + new Vector3(0.012f, 0f, 0f);
                cast.Bride.lookWorldPos = groomPos + Vector3.up * 1.48f;
                cast.Bride.transform.SetPositionAndRotation(bridePos, faceSouth);
            }
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.dignifiedGait = true;
                cast.Mother.mode = KhmerAnimMode.WalkNatural;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                cast.Mother.holdLeftHandTarget = null;
                cast.Mother.holdLeftHandWorldPos = null;
                cast.Mother.holdRightHandTarget = null;
                cast.Mother.holdRightHandWorldPos = handMid + new Vector3(-0.012f, 0f, 0f);
                cast.Mother.lookWorldPos = bridePos + Vector3.up * 1.42f + walkDir * 2.2f;
                cast.Mother.transform.SetPositionAndRotation(motherPos, faceSouth);
            }
            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.dignifiedGait = true;
                cast.Groom.mode = KhmerAnimMode.IdleWarm;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                cast.Groom.holdLeftHandTarget = null;
                cast.Groom.holdRightHandTarget = null;
                cast.Groom.holdLeftHandWorldPos = null;
                cast.Groom.holdRightHandWorldPos = null;
                cast.Groom.lookWorldPos = bridePos + Vector3.up * 1.46f;
                cast.Groom.transform.SetPositionAndRotation(groomPos, Quaternion.identity);
            }

            // 3 Uniquely dressed Sub-Brides (Bridesmaids) walking gracefully right behind Bride & Mother!
            Vector2[] sbOffsets =
            {
                new(-0.78f, 1.55f),
                new( 0.80f, 1.60f),
                new( 0.02f, 2.70f),
            };
            for (int k = 0; k < SubBrideIndices.Length; k++)
            {
                int idx = SubBrideIndices[k];
                if (idx >= cast.CoreGuests.Count || !cast.CoreGuests[idx]) continue;
                var sb = cast.CoreGuests[idx];
                sb.gameObject.SetActive(true);
                sb.dignifiedGait = true;
                sb.mode = KhmerAnimMode.WalkNatural;
                sb.emotion = KhmerEmotion.Joyful;
                sb.holdLeftHandTarget = null;
                sb.holdRightHandTarget = null;
                sb.holdLeftHandWorldPos = null;
                sb.holdRightHandWorldPos = null;
                float sz = leadZ + sbOffsets[k].y;
                float sy = CinematicCameraRig.GroundHeightAt(sbOffsets[k].x, sz, SiteLayout.HillElevation) + 0.02f;
                sb.transform.SetPositionAndRotation(new Vector3(sbOffsets[k].x, sy, sz), faceSouth);
                sb.lookWorldPos = bridePos + Vector3.up * 1.42f;
            }

            if (stageFlankingGuests)
            {
                int flankCount = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    if (i == 0 || i == 2 || i == 4) continue;
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    bool show = flankCount < 6;
                    g.gameObject.SetActive(show);
                    if (!show) continue;
                    g.mode = KhmerAnimMode.ClapCheer;
                    g.emotion = KhmerEmotion.Joyful;
                    float side = (flankCount % 2 == 0) ? -3.15f : 3.15f;
                    float gz = -8.5f + (flankCount / 2) * 5.2f;
                    float ggy = CinematicCameraRig.GroundHeightAt(side, gz, SiteLayout.HillElevation) + 0.02f;
                    g.transform.SetPositionAndRotation(new Vector3(side, ggy, gz), Quaternion.Euler(0f, side < 0 ? 82f : -82f, 0f));
                    g.lookWorldPos = bridePos + Vector3.up * 1.38f;
                    flankCount++;
                }
            }
            else
            {
                // Keep flanking guests' gaze naturally tracking Bopha as she walks past
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    if (i == 0 || i == 2 || i == 4) continue;
                    var g = cast.CoreGuests[i];
                    if (g && g.gameObject.activeSelf)
                        g.lookWorldPos = bridePos + Vector3.up * 1.38f;
                }
            }
        }

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            ctx.Director.currentScene = GameScene.Scene06_Ceremony;
            ctx.Light.ApplySunrise();
            ctx.Audio.PlayMorningBirds(0.24f);
            cast.SetHouseFruitFloorPropVisible(false);

            Vector3[] roadSpline = BuildProcessionRoadSpline();
            float roadLen = CinematicCameraRig.MeasureSplineLength(roadSpline);
            // Natural real human walking pace (~1.05 m/s across S01 + S02 + S03 = 13.2m total travel up HillRoad!)
            float groomStartS = roadLen - 16.5f;
            var walkers = new List<RoadWalker>(88);
            var processionProps = new List<GameObject>(88);

            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.dignifiedGait = true;
                cast.Groom.enableFootIK = true;
                cast.Groom.emotion = KhmerEmotion.Joyful;
                walkers.Add(new RoadWalker
                {
                    Anim = cast.Groom,
                    RelArcOffset = 0f,
                    LatOffset = 0f,
                    WalkMode = KhmerAnimMode.WalkNatural
                });
            }
            if (cast.Bride) cast.Bride.gameObject.SetActive(false);
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.SampeahBow;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                Vector3 mp = new(-1.65f, CinematicCameraRig.GroundHeightAt(-1.65f, -13.2f, SiteLayout.HillElevation) + 0.02f, -13.2f);
                cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, 152f, 0f));
            }

            // A. 2 Kids in front of Groom holding ornate sculpted golden Jerng Pean (hands locked onto bowl rim via IK!)
            float[] kidLat = { -0.78f, 0.78f };
            KhmerCharacterStyle[] kidStyles = { KhmerCharacterStyle.ChildJerngPeanBoy, KhmerCharacterStyle.ChildJerngPeanGirl };
            for (int k = 0; k < 2; k++)
            {
                var kid = cast.SpawnProcessionOnlyActor(male: k == 0, kidStyles[k], $"Hae Kon Komlos - Kid Jerng Pean {k + 1}", k * 0.61f, castShadows: true, uniqueVariantId: 22 + k);
                if (!kid) continue;
                kid.dignifiedGait = true;
                kid.enableFootIK = true;
                var jp = props.CreateJerngPeanTray(kid.transform);
                CinematicPropFactory.BindPropGrips(kid, jp);
                processionProps.Add(jp);
                walkers.Add(new RoadWalker
                {
                    Anim = kid,
                    RelArcOffset = 1.55f,
                    LatOffset = kidLat[k],
                    WalkMode = KhmerAnimMode.CarryTrayWalk
                });
            }

            // B. Beside Groom — 2 Matching Low-Fame Sub-Grooms
            float[] sgLat = { -1.16f, 1.16f };
            for (int s = 0; s < 2; s++)
            {
                var sg = cast.SpawnProcessionOnlyActor(male: true, KhmerCharacterStyle.SubGroom, $"Hae Kon Komlos - Sub-Groom {s + 1}", 1.1f + s * 0.55f, castShadows: true, uniqueVariantId: -1);
                if (!sg) continue;
                sg.dignifiedGait = true;
                sg.enableFootIK = true;
                walkers.Add(new RoadWalker
                {
                    Anim = sg,
                    RelArcOffset = -0.25f,
                    LatOffset = sgLat[s],
                    WalkMode = KhmerAnimMode.WalkNatural
                });
            }

            // C. Outer Flanks — 2 Ceremonial Pka Sla Holders (hands locked onto brass vase stem via IK!)
            float[] pkaLat = { -2.08f, 2.08f };
            KhmerCharacterStyle[] pkaStyles = { KhmerCharacterStyle.PkaBearerFemale, KhmerCharacterStyle.PkaBearerMale };
            int[] pkaVars = { 21, 23 };
            for (int p = 0; p < 2; p++)
            {
                var ph = cast.SpawnProcessionOnlyActor(male: p == 1, pkaStyles[p], $"Hae Kon Komlos - Pka Holder {p + 1}", 1.8f + p * 0.67f, castShadows: true, uniqueVariantId: pkaVars[p]);
                if (!ph) continue;
                ph.dignifiedGait = true;
                ph.enableFootIK = true;
                var pka = props.CreateCeremonialPkaSla(ph.transform);
                CinematicPropFactory.BindPropGrips(ph, pka);
                processionProps.Add(pka);
                walkers.Add(new RoadWalker
                {
                    Anim = ph,
                    RelArcOffset = -0.52f,
                    LatOffset = pkaLat[p],
                    WalkMode = KhmerAnimMode.HoldPkaWalk
                });
            }

            // D. Behind Groom — 80 Uniquely Dressed Procession Guests (40 front + 40 added behind = 80 total in 2 rows x 40 deep!)
            const int processionCount = 80;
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
                    gAnim = cast.SpawnProcessionOnlyActor(makeMale, st, $"Hae Kon Komlos - Guest {i + 1}", i * 0.43f, castShadows: row < 6, uniqueVariantId: vId);
                    if (!gAnim) continue;
                }
                gAnim.dignifiedGait = true;
                gAnim.enableFootIK = row < 6;
                var tray = props.CreateKhmerOfferingTray(gAnim.transform, i, castShadows: row < 6);
                CinematicPropFactory.BindPropGrips(gAnim, tray);
                processionProps.Add(tray);
                walkers.Add(new RoadWalker
                {
                    Anim = gAnim,
                    RelArcOffset = -2.15f - row * 0.94f + Mathf.Cos(i * 1.73f) * 0.06f,
                    LatOffset = (isLeft ? -1.06f : 1.06f) + Mathf.Sin(i * 2.17f) * 0.07f,
                    YawJitter = Mathf.Sin(i * 1.3f) * 2.5f,
                    WalkMode = KhmerAnimMode.CarryTrayWalk
                });
            }

            void UpdateProcessionOnRoad(float groomArcS)
            {
                for (int i = 0; i < walkers.Count; i++)
                {
                    var w = walkers[i];
                    if (!w.Anim) continue;
                    float sPos = groomArcS + w.RelArcOffset;
                    Vector3 center = CinematicCameraRig.SampleSplineAtDistance(roadSpline, sPos, out Vector3 fwd);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = center + right * w.LatOffset;
                    // Continuous exact analytical HillHeight EVERY frame (zero 0.4m vertical pop/clicking stutter!)
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    w.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, w.YawJitter, 0f));
                    w.Anim.mode = w.WalkMode;
                }
            }

            // Pre-place & snap all 87 walkers into mid-stride while black so frame 0 has zero jump!
            UpdateProcessionOnRoad(groomStartS);
            cast.SnapAllPosesImmediate();

            // =====================================================================
            // HAE KON KOMLOS — CAMERA 1: TOP EDGE (HIGH BEZIER CRANE SWEEP OVER CURVED HILLROAD)
            // =====================================================================
            ctx.SetBanner("6:15 AM  ·  MORNING CEREMONY", "HAE KON KOMLOS — Groom's Procession",
                "Eighty relatives bearing ceremonial gifts wind up the mountain road behind the groom.");
            ctx.Audio.PlayPhlengKar(0.36f);
            ctx.Audio.PlayCrowdAmbience(0.16f);
            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_MorningProcession());

            Vector3 topP0 = new( 5.4f, SiteLayout.HillElevation + 9.2f, SiteLayout.RoofFront - 1.0f);
            Vector3 topP1 = new( 1.2f, SiteLayout.HillElevation + 8.0f, SiteLayout.RoofFront - 1.6f);
            Vector3 topP2 = new(-3.2f, SiteLayout.HillElevation + 6.9f, SiteLayout.RoofFront - 1.2f);
            Vector2 midRoad = SiteLayout.RoadCenter(0.74f);
            Vector2 nearRoad = SiteLayout.RoadCenter(0.90f);
            Vector3 topLookA = new(midRoad.x, SiteLayout.HillHeight(midRoad.x, midRoad.y) + 1.0f, midRoad.y);
            Vector3 topLookB = new(nearRoad.x, SiteLayout.HillHeight(nearRoad.x, nearRoad.y) + 1.1f, nearRoad.y);

            yield return ctx.RunShot("S01_HaeKonKomlos_TopEdge", 4.6f, (u, dt) =>
            {
                float curS = groomStartS + u * 4.8f; // ~1.04 m/s natural human walking pace!
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(topP0, topP1, topP2, e);
                Vector3 look = Vector3.Lerp(topLookA, topLookB, e);
                cam.SetLens(Mathf.Lerp(24f, 28f, e), focusDist: 20f, focusRange: 40f, bokehStrength: 0f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.008f, rollAmp: 0.16f);
            }, fadeInDur: 0.75f, fadeOutDur: 0f);

            // =====================================================================
            // HAE KON KOMLOS — CAMERA 2: LEFT EDGE (HIGH-CLEARANCE OPEN WEST FLANK TRACK)
            // =====================================================================
            ctx.Audio.PlayFootsteps(0.30f);
            yield return ctx.RunShot("S02_HaeKonKomlos_LeftEdge", 4.0f, (u, dt) =>
            {
                float curS = groomStartS + 4.8f + u * 4.2f; // ~1.05 m/s natural walking pace!
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 anchor = CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS - Mathf.Lerp(5.8f, 0.4f, e), out Vector3 fwd);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                float lat = Mathf.Lerp(5.10f, 4.15f, e);
                Vector3 eye = anchor - right * lat;
                float roadY = SiteLayout.HillHeight(anchor.x, anchor.z);
                float eyeTerrainY = SiteLayout.HillHeight(eye.x, eye.z);
                eye.y = Mathf.Max(roadY + Mathf.Lerp(2.45f, 1.95f, e), eyeTerrainY + 1.55f);
                Vector3 lookAnchor = CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS - Mathf.Lerp(13.5f, 4.2f, e), out _);
                Vector3 look = new(lookAnchor.x, SiteLayout.HillHeight(lookAnchor.x, lookAnchor.z) + 1.28f, lookAnchor.z);
                cam.SetLensTrack(Mathf.Lerp(36f, 44f, e), eye, look, focusRange: 8.5f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.010f, rollAmp: 0.20f);
            });

            // =====================================================================
            // HAE KON KOMLOS — CAMERA 3: FRONT (HERO RISING STEADICAM PULLBACK)
            // =====================================================================
            yield return ctx.RunShot("S03_HaeKonKomlos_Front", 4.0f, (u, dt) =>
            {
                float curS = groomStartS + 9.0f + u * 4.2f; // ~1.05 m/s natural walking pace!
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS, out _);
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = Vector3.Cross(Vector3.up, gFwd).normalized;
                Vector3 eye = gPos + gFwd * Mathf.Lerp(5.35f, 4.05f, e) + gRight * Mathf.Lerp(0.62f, -0.46f, e);
                float eyeGroundY = SiteLayout.HillHeight(eye.x, eye.z);
                eye.y = Mathf.Max(gPos.y + Mathf.Lerp(1.42f, 1.88f, e), eyeGroundY + 1.38f);
                Vector3 look = gPos + Vector3.up * Mathf.Lerp(1.30f, 1.44f, e);
                cam.SetLensTrack(Mathf.Lerp(36f, 44f, e), eye, look, focusRange: 4.4f, bokehStrength: 0.28f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.010f, rollAmp: 0.18f);
            }, fadeInDur: 0f, fadeOutDur: 0.36f);

            // =====================================================================
            // ACT II — SLOW REGAL STAIR DESCENT ON EXACT L-SHAPED STAIRCASE (ZERO CLIPPING INSIDE STAIRS!)
            // =====================================================================
            var subBrides = new List<KhmerHumanAnimator>(3);
            float SafeStairY(Vector3 samplePos, float splineY)
            {
                float hitY = CinematicCameraRig.StairOrHouseHeightAt(samplePos.x, samplePos.z, maxY: splineY + 0.55f, fallbackY: splineY);
                // Strictly clamp to the real tread envelope [splineY - 0.10, splineY + 0.12] so NO walker can ever fall inside the stairs!
                return Mathf.Clamp(hitY, splineY - 0.10f, splineY + 0.12f) + 0.02f;
            }

            void UpdateStairWalkers(float brideU, float time)
            {
                Vector3 bp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, brideU, out Vector3 bDir);
                Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;
                // Keep Bride & Mother snugly INSIDE the 1.10m stair width (±0.18m max — ZERO clipping into wooden railings or steps!)
                Vector3 bridePos = bp + bRight * 0.16f;
                bridePos.y = SafeStairY(bridePos, bp.y);

                float mU = Mathf.Clamp01(brideU - 0.032f);
                Vector3 mpRaw = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, mU, out Vector3 mDir);
                Vector3 mRight = Vector3.Cross(Vector3.up, mDir).normalized;
                Vector3 motherPos = mpRaw - mRight * 0.20f;
                motherPos.y = SafeStairY(motherPos, mpRaw.y);

                // Shared stable world midpoint right between Bride's left hand & Mother's right hand (palm-to-palm clasp!)
                Vector3 handMid = 0.5f * (bridePos + motherPos) + Vector3.up * 0.85f + bDir * 0.02f + Vector3.up * Mathf.Sin(time * 1.9f) * 0.010f;

                if (cast.Bride)
                {
                    cast.Bride.mode = brideU < 0.90f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Bride.holdLeftHandTarget = null;
                    cast.Bride.holdRightHandTarget = null;
                    cast.Bride.holdRightHandWorldPos = null;
                    cast.Bride.holdLeftHandWorldPos = handMid - bRight * 0.010f;
                    cast.Bride.transform.SetPositionAndRotation(bridePos, Quaternion.LookRotation(bDir));
                    if (cast.Groom) cast.Groom.lookWorldPos = bridePos + Vector3.up * 1.48f;
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = mU < 0.90f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Mother.holdLeftHandTarget = null;
                    cast.Mother.holdRightHandTarget = null;
                    cast.Mother.holdLeftHandWorldPos = null;
                    cast.Mother.holdRightHandWorldPos = handMid + bRight * 0.010f;
                    cast.Mother.transform.SetPositionAndRotation(motherPos, Quaternion.LookRotation(mDir));
                }

                // 3 Sub-Brides walk cleanly SINGLE-FILE down the exact verified staircase centerline (ZERO clipping inside stairs!)
                float[] lagU = { 0.15f, 0.28f, 0.41f };
                for (int k = 0; k < subBrides.Count; k++)
                {
                    float sU = Mathf.Clamp01(brideU - lagU[k]);
                    Vector3 sp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, sU, out Vector3 sDir);
                    sp.y = SafeStairY(sp, sp.y);
                    subBrides[k].mode = sU > 0.01f && sU < 0.90f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    subBrides[k].transform.SetPositionAndRotation(sp, Quaternion.LookRotation(sDir));
                }
            }

            // Warm morning fill light softly illuminating the timber stairs under the veranda overhang (S04 & S06)
            var stairFillGo = new GameObject("StairMorningFillLight");
            props.AllCreated.Add(stairFillGo);
            stairFillGo.transform.position = new Vector3(-0.35f, 23.05f, 9.20f);
            var stairFill = stairFillGo.AddComponent<Light>();
            stairFill.type = LightType.Point;
            stairFill.color = new Color(1.0f, 0.88f, 0.68f);
            stairFill.intensity = 1.45f;
            stairFill.range = 8.5f;
            stairFill.shadows = LightShadows.None;
            stairFillGo.SetActive(false);

            yield return ctx.BlackBeat(0.18f, () =>
            {
                stairFillGo.SetActive(true);
                foreach (var p in processionProps) if (p) Object.Destroy(p);
                processionProps.Clear();
                cast.CleanupProcessionOnlyCast();
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.SetHouseFrontDoorsOpen(true);

                ctx.Light.ApplySunrise();
                ctx.SetBanner("6:50 AM  ·  THE BRIDE EMERGES", "DESCENDING THE STAIRS",
                    "Mother holds Bopha's hand down the timber stairs, followed by three bridesmaids toward Vanna.");

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.dignifiedGait = true;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                }
                if (cast.Groom)
                {
                    Vector3 gp = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, WaitingGroomZ, SiteLayout.HillElevation) + 0.02f, WaitingGroomZ);
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.mode = KhmerAnimMode.IdleWarm;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.identity);
                }

                subBrides.Clear();
                for (int k = 0; k < SubBrideIndices.Length; k++)
                {
                    int idx = SubBrideIndices[k];
                    if (idx < cast.CoreGuests.Count && cast.CoreGuests[idx])
                    {
                        var sb = cast.CoreGuests[idx];
                        sb.gameObject.SetActive(true);
                        sb.dignifiedGait = true;
                        sb.emotion = KhmerEmotion.Joyful;
                        subBrides.Add(sb);
                    }
                }
                int flankCount = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    if (i == 0 || i == 2 || i == 4) continue;
                    bool show = flankCount < 6;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.ClapCheer;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Joyful;
                    float side = (flankCount % 2 == 0) ? -3.15f : 3.15f;
                    float gz = -8.5f + (flankCount / 2) * 5.2f;
                    Vector3 gp = new(side, CinematicCameraRig.GroundHeightAt(side, gz, SiteLayout.HillElevation) + 0.02f, gz);
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, side < 0 ? 82f : -82f, 0f));
                    flankCount++;
                }

                UpdateStairWalkers(0.56f, Time.time);
            });

            // SHOT 04 — SLOW REGAL CLOSE-UP ON BRIDE'S LEGS WALKING DOWN STAIRS (UNOBSTRUCTED OPEN-FRONT STAIR VIEW!)
            ctx.Audio.PlayFootsteps(0.22f);
            yield return ctx.RunShot("S04_BrideStairs_LegsCloseUp", 3.3f, (u, dt) =>
            {
                // Slow regal stair walk down the open lower flight (0.56 -> 0.74 along real lower treads!)
                float bU = Mathf.Lerp(0.56f, 0.74f, u);
                UpdateStairWalkers(bU, Time.time);
                Vector3 bp = cast.Bride ? cast.Bride.transform.position : HouseStairPath[9];
                Vector3 bDir = cast.Bride ? cast.Bride.transform.forward : Vector3.left;
                // Positioned cleanly inside the open foot of the lower staircase looking gently up at her stepping feet & golden Sampot!
                Vector3 eye = bp + bDir * Mathf.Lerp(1.75f, 1.50f, u) - Vector3.up * 0.14f;
                eye.y = Mathf.Max(eye.y, SiteLayout.HillElevation + 0.34f);
                Vector3 look = bp + Vector3.up * 0.36f;
                cam.SetLensTrack(52f, eye, look, focusRange: 1.35f, bokehStrength: 0.40f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.14f);
            }, fadeInDur: 0.36f, fadeOutDur: 0f);

            // SHOT 05 — EMOTIONAL PORTRAIT CLOSE-UP ON GROOM'S FACE WATCHING HER (85mm -> 92mm)
            yield return ctx.RunShot("S05_GroomWatching_FaceCloseUp", 2.6f, (u, dt) =>
            {
                UpdateStairWalkers(Mathf.Lerp(0.74f, 0.80f, u), Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, WaitingGroomZ);
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = Vector3.Cross(Vector3.up, gFwd).normalized;
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : gPos + Vector3.up * 1.56f;
                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 p0 = gPos + gFwd * 1.52f + gRight * 0.40f; p0.y = gHead.y - 0.04f;
                Vector3 p1 = gPos + gFwd * 1.34f + gRight * 0.24f; p1.y = gHead.y - 0.02f;
                Vector3 p2 = gPos + gFwd * 1.16f + gRight * 0.14f; p2.y = gHead.y - 0.01f;
                Vector3 eye = CinematicCameraRig.EvaluateBezier(p0, p1, p2, e);
                Vector3 look = gHead + Vector3.up * 0.02f;
                cam.SetLensTrack(Mathf.Lerp(82f, 92f, e), eye, look, focusRange: 0.85f, bokehStrength: 0.56f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.12f);
            });

            // SHOT 06 — CURVED BEZIER CRANE-DOWN REVEAL: BRIDE + MOTHER (HOLDING HAND) + 3 SUB-BRIDES ON L-STAIRCASE!
            Vector3 stP0 = new(-2.55f, 23.80f,  9.20f);
            Vector3 stP1 = new(-3.15f, 23.00f,  7.70f);
            Vector3 stP2 = new(-2.30f, 22.30f,  6.20f);
            yield return ctx.RunShot("S06_BrideWalkingDownStairs_Full", 3.9f, (u, dt) =>
            {
                // Continues smoothly down the real lower steps onto the red carpet (0.76 -> 0.99!)
                float bU = Mathf.Lerp(0.76f, 0.99f, u);
                UpdateStairWalkers(bU, Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.15f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(stP0, stP1, stP2, e);
                Vector3 focus = cast.Bride ? cast.Bride.transform.position + Vector3.up * 1.24f : HouseStairPath[10];
                cam.SetLensTrack(Mathf.Lerp(34f, 40f, e), eye, focus, focusRange: 4.5f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, focus, Time.time, swayAmp: 0.009f, rollAmp: 0.18f);
            });

            // SHOT 07 — BRIDE WALKING FORWARD ON RED CARPET (MOTHER HOLDING HAND BESIDE + 3 SUB-BRIDES BEHIND!)
            // Starts cleanly clear of the bottom stair post (leadZ = 6.80 -> 5.00) so all 3 Sub-Brides walk unobstructed!
            stairFillGo.SetActive(false);
            ctx.HideBanner();
            StageAndUpdateBridalWalkParty(cast, 6.80f, stageFlankingGuests: true, time: Time.time);
            cast.SnapAllPosesImmediate();

            yield return ctx.RunShot("S07_BrideWalk_Anchor1", 3.2f, (u, dt) =>
            {
                // Slow graceful Khmer bridal stride (~0.75 m/s)
                float leadZ = Mathf.Lerp(6.80f, 5.00f, u);
                StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.12f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                // Fluid 3/4 front-right Steadicam glide showing Bride, Mother holding her hand beside her, AND 3 Sub-Brides behind!
                Vector3 eye = new(
                    Mathf.Lerp(-1.65f, -1.15f, e),
                    gy + Mathf.Lerp(1.52f, 1.44f, e),
                    leadZ - Mathf.Lerp(3.65f, 3.15f, e));
                Vector3 look = new(0.05f, gy + 1.32f, leadZ + 0.35f);
                cam.SetLensTrack(Mathf.Lerp(40f, 46f, e), eye, look, focusRange: 3.4f, bokehStrength: 0.32f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.010f, rollAmp: 0.20f);
            }, fadeInDur: 0f, fadeOutDur: 0.24f);

            cast.SetHouseFrontDoorsOpen(false);
        }
    }
}
