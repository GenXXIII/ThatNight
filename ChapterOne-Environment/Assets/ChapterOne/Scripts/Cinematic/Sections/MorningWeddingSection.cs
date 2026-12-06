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
            Vector3 bridePos  = new(-0.30f, gy, leadZ);
            Vector3 motherPos = new( 0.32f, gy, leadZ + 0.05f);
            Vector3 groomPos  = new( 0.00f, CinematicCameraRig.GroundHeightAt(0f, WaitingGroomZ, SiteLayout.HillElevation) + 0.02f, WaitingGroomZ);

            // Shared stable world midpoint cleanly in the open space between Mother's right hand & Bride's left hand (both hands 100% visible!)
            float swayY = Mathf.Sin(time * 2.1f) * 0.012f;
            float swayZ = Mathf.Cos(time * 2.1f) * 0.014f;
            Vector3 handMid = new(0.01f, gy + 0.88f + swayY, leadZ - 0.22f + swayZ);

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
            // Start slightly further back along HillRoad so all 3 Hae Kon Komlos cameras (including Camera 3 Front)
            // stay 100% on the wide-open road outside the wedding entrance archway with ZERO archway/easel obstruction!
            float groomStartS = roadLen - 19.6f;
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

            // Pre-roll the entire 87-person procession smoothly in pure black BEFORE the camera starts
            // so the VERY FIRST visible frame shows everyone ALREADY marching up the mountain road in full natural stride!
            const float procSpeed = 0.96f; // Natural dignified Khmer ceremonial marching pace
            float preRollS = groomStartS - 1.4f;
            UpdateProcessionOnRoad(preRollS);
            cast.SnapAllPosesImmediate();
            for (int pre = 0; pre < 18; pre++)
            {
                float preU = (pre + 1) / 18f;
                UpdateProcessionOnRoad(Mathf.Lerp(preRollS, groomStartS, preU));
                yield return null;
            }

            // =====================================================================
            // HAE KON KOMLOS — CAMERA 1: TOP EDGE SWEEPING CRANE-DROP HOOK!
            // Sweeps smoothly down & forward from high above the marquee roof toward the 80-person
            // procession climbing the sunlit red-dirt road, immediately gripping the player!
            // =====================================================================
            ctx.SetBanner("", "Hae Kon Komlos", "");
            ctx.Audio.PlayPhlengKar(0.38f);
            ctx.Audio.PlayCrowdAmbience(0.20f);
            ctx.Audio.PlayMorningBirds(0.26f);

            Vector3 topP0 = new( 3.6f, SiteLayout.HillElevation + 9.2f, SiteLayout.RoofFront - 0.8f);
            Vector3 topP1 = new( 0.9f, SiteLayout.HillElevation + 7.6f, SiteLayout.RoofFront - 1.5f);
            Vector3 topP2 = new(-1.8f, SiteLayout.HillElevation + 6.4f, SiteLayout.RoofFront - 1.6f);
            Vector2 midRoad = SiteLayout.RoadCenter(0.76f);
            Vector2 nearRoad = SiteLayout.RoadCenter(0.89f);
            Vector3 topLookA = new(midRoad.x, SiteLayout.HillHeight(midRoad.x, midRoad.y) + 1.0f, midRoad.y);
            Vector3 topLookB = new(nearRoad.x, SiteLayout.HillHeight(nearRoad.x, nearRoad.y) + 1.25f, nearRoad.y);

            yield return ctx.RunShot("S01_HaeKonKomlos_TopEdge", 5.6f, (u, dt) =>
            {
                float curS = groomStartS + u * (5.6f * procSpeed);
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(topP0, topP1, topP2, e);
                Vector3 look = Vector3.Lerp(topLookA, topLookB, e);
                cam.SetLens(Mathf.Lerp(24f, 30f, e), focusDist: 18f, focusRange: 40f, bokehStrength: 0.04f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.11f);
            }, fadeInDur: 0.68f, fadeOutDur: 0f);

            // =====================================================================
            // HAE KON KOMLOS — CAMERA 2: LEFT EDGE (SLOW CALM WEST FLANK TRACK)
            // =====================================================================
            float cam2StartS = groomStartS + 5.6f * procSpeed;
            ctx.Audio.PlayFootsteps(0.24f);
            yield return ctx.RunShot("S02_HaeKonKomlos_LeftEdge", 5.0f, (u, dt) =>
            {
                float curS = cam2StartS + u * (5.0f * procSpeed);
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 anchor = CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS - Mathf.Lerp(4.2f, 1.4f, e), out Vector3 fwd);
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                float lat = Mathf.Lerp(4.70f, 4.25f, e);
                Vector3 eye = anchor - right * lat;
                float roadY = SiteLayout.HillHeight(anchor.x, anchor.z);
                float eyeTerrainY = SiteLayout.HillHeight(eye.x, eye.z);
                eye.y = Mathf.Max(roadY + Mathf.Lerp(2.25f, 2.05f, e), eyeTerrainY + 1.55f);
                Vector3 lookAnchor = CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS - Mathf.Lerp(10.5f, 5.5f, e), out _);
                Vector3 look = new(lookAnchor.x, SiteLayout.HillHeight(lookAnchor.x, lookAnchor.z) + 1.24f, lookAnchor.z);
                cam.SetLensTrack(Mathf.Lerp(38f, 42f, e), eye, look, focusRange: 8.5f, bokehStrength: 0.22f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.006f, rollAmp: 0.12f);
            });

            // =====================================================================
            // HAE KON KOMLOS — CAMERA 3: FRONT (UNOBSTRUCTED OPEN-ROAD HERO PULLBACK)
            // Tracks smoothly directly along the open curved HillRoad centerline ahead of Groom
            // and stops cleanly outside the entrance archway (z <= -14.90, x >= 0) so the left
            // gilded portrait easel (-2.80, -14.80), archway pillars, and Mother NEVER block the lens!
            // =====================================================================
            float cam3StartS = cam2StartS + 5.0f * procSpeed;
            yield return ctx.RunShot("S03_HaeKonKomlos_Front", 5.0f, (u, dt) =>
            {
                float curS = cam3StartS + u * (5.0f * procSpeed);
                UpdateProcessionOnRoad(curS);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : CinematicCameraRig.SampleSplineAtDistance(roadSpline, curS, out _);
                float camArcS = Mathf.Min(curS + Mathf.Lerp(5.25f, 4.40f, e), roadLen - 0.15f);
                Vector3 roadAhead = CinematicCameraRig.SampleSplineAtDistance(roadSpline, camArcS, out Vector3 aheadFwd);
                Vector3 aheadRight = Vector3.Cross(Vector3.up, aheadFwd).normalized;
                Vector3 eye = roadAhead + aheadRight * Mathf.Lerp(0.18f, -0.08f, e);
                float eyeGroundY = SiteLayout.HillHeight(eye.x, eye.z);
                eye.y = Mathf.Max(gPos.y + Mathf.Lerp(1.64f, 1.82f, e), eyeGroundY + 1.62f);
                Vector3 look = gPos + Vector3.up * Mathf.Lerp(1.32f, 1.38f, e);
                cam.SetLensTrack(Mathf.Lerp(37f, 41f, e), eye, look, focusRange: 4.8f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.10f);
            }, fadeInDur: 0f, fadeOutDur: 0.16f);

            // =====================================================================
            // ACT II — STAIR DESCENT GROUNDED ON TOP OF ACTUAL WOODEN STAIR TREADS!
            // =====================================================================
            var subBrides = new List<KhmerHumanAnimator>(3);
            var stairHits = new RaycastHit[16];

            float SampleTopStairSurfaceY(float x, float z, float splineY)
            {
                // Raycast straight down onto the physical wooden stair treads/landing so feet ALWAYS stand
                // ON TOP OF the wooden steps and NEVER sink inside the stairs!
                int n = Physics.RaycastNonAlloc(new Vector3(x, splineY + 0.95f, z), Vector3.down, stairHits, 1.85f);
                float bestY = -999f;
                for (int i = 0; i < n; i++)
                {
                    var col = stairHits[i].collider;
                    if (!col || col.isTrigger) continue;
                    if (col.GetComponentInParent<KhmerHumanAnimator>() || col.GetComponentInParent<MotherNPC>() || col.GetComponentInParent<GroomNPC>())
                        continue;
                    if (stairHits[i].normal.y < 0.65f) continue; // Only walkable horizontal stair treads/landings/ground!
                    float hy = stairHits[i].point.y;
                    if (hy >= splineY - 0.18f && hy <= splineY + 0.58f && hy > bestY)
                        bestY = hy;
                }
                // Upper-envelope safeguard: never drop below splineY + 0.04f on stairs so shoes clear every wooden nose!
                return bestY > -900f ? Mathf.Max(bestY + 0.015f, splineY + 0.03f) : (splineY + 0.06f);
            }

            void UpdateStairWalkers(float brideU, float time)
            {
                Vector3 bp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, brideU, out Vector3 bDir);
                Vector3 bRight = Vector3.Cross(Vector3.up, bDir).normalized;
                float bx = bp.x + bRight.x * 0.16f, bz = bp.z + bRight.z * 0.16f;
                float by = SampleTopStairSurfaceY(bx, bz, bp.y);
                Vector3 bridePos = new(bx, by, bz);

                float mU = Mathf.Clamp01(brideU - 0.032f);
                Vector3 mpRaw = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, mU, out Vector3 mDir);
                Vector3 mRight = Vector3.Cross(Vector3.up, mDir).normalized;
                float mx = mpRaw.x - mRight.x * 0.20f, mz = mpRaw.z - mRight.z * 0.20f;
                float my = SampleTopStairSurfaceY(mx, mz, mpRaw.y);
                Vector3 motherPos = new(mx, my, mz);

                // Shared stable world midpoint right between Bride's left palm & Mother's right palm!
                Vector3 handMid = 0.5f * (bridePos + motherPos) + Vector3.up * 0.88f + bDir * 0.06f + Vector3.up * Mathf.Sin(time * 1.4f) * 0.008f;

                if (cast.Bride)
                {
                    cast.Bride.mode = brideU < 0.91f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Bride.holdLeftHandTarget = null;
                    cast.Bride.holdRightHandTarget = null;
                    cast.Bride.holdRightHandWorldPos = null;
                    cast.Bride.holdLeftHandWorldPos = handMid - bRight * 0.010f;
                    cast.Bride.transform.SetPositionAndRotation(bridePos, Quaternion.LookRotation(bDir));
                    if (cast.Groom) cast.Groom.lookWorldPos = bridePos + Vector3.up * 1.48f;
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = mU < 0.91f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
                    cast.Mother.holdLeftHandTarget = null;
                    cast.Mother.holdRightHandTarget = null;
                    cast.Mother.holdLeftHandWorldPos = null;
                    cast.Mother.holdRightHandWorldPos = handMid + bRight * 0.010f;
                    cast.Mother.transform.SetPositionAndRotation(motherPos, Quaternion.LookRotation(mDir));
                }

                // 3 Sub-Brides walk cleanly ON TOP OF the wooden stairs behind Bride & Mother!
                float[] lagU = { 0.15f, 0.28f, 0.41f };
                for (int k = 0; k < subBrides.Count; k++)
                {
                    float sU = Mathf.Clamp01(brideU - lagU[k]);
                    Vector3 sp = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, sU, out Vector3 sDir);
                    sp.y = SampleTopStairSurfaceY(sp.x, sp.z, sp.y);
                    subBrides[k].mode = sU > 0.01f && sU < 0.91f ? KhmerAnimMode.WalkStairsDown : KhmerAnimMode.WalkNatural;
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

            // Soft golden portrait eye-catchlight fill for Groom's tight S05 close-up at the archway
            var groomEyeKeyGo = new GameObject("GroomCloseUpCatchlightFill");
            props.AllCreated.Add(groomEyeKeyGo);
            groomEyeKeyGo.transform.position = new Vector3(0.45f, SiteLayout.HillElevation + 1.85f, WaitingGroomZ + 1.45f);
            var groomEyeKey = groomEyeKeyGo.AddComponent<Light>();
            groomEyeKey.type = LightType.Point;
            groomEyeKey.color = new Color(1.0f, 0.92f, 0.76f);
            groomEyeKey.intensity = 0.85f;
            groomEyeKey.range = 4.2f;
            groomEyeKey.shadows = LightShadows.None;
            groomEyeKeyGo.SetActive(false);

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
                // Show text ONLY during actual wedding ceremony events (hide during stair walk!)
                ctx.HideBanner();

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

            // SHOT 04 — INTIMATE TELEPHOTO INSERT ON BRIDE'S GOLDEN KAENG SHOES & SILK SAMPOT DESCENDING TIMBER STAIRS
            ctx.Audio.PlayFootsteps(0.20f);
            Vector3 s4P0 = new(-2.45f, SiteLayout.HillElevation + 0.58f, 8.35f);
            Vector3 s4P1 = new(-2.52f, SiteLayout.HillElevation + 0.58f, 8.05f);
            Vector3 s4LookA = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, 0.66f, out _) + Vector3.up * 0.36f;
            Vector3 s4LookB = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, 0.82f, out _) + Vector3.up * 0.36f;
            yield return ctx.RunShot("S04_BrideStairs_LegsCloseUp", 4.6f, (u, dt) =>
            {
                // Slow stately descent along the open lower steps (0.66 -> 0.82 over 4.6s)
                float bU = Mathf.Lerp(0.66f, 0.82f, u);
                UpdateStairWalkers(bU, Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = Vector3.Lerp(s4P0, s4P1, e);
                Vector3 look = Vector3.Lerp(s4LookA, s4LookB, e);
                cam.SetLensTrack(Mathf.Lerp(62f, 66f, e), eye, look, focusRange: 2.0f, bokehStrength: 0.40f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.002f, rollAmp: 0.05f);
            }, fadeInDur: 0.14f, fadeOutDur: 0f);

            // SHOT 05 — CALM EMOTIONAL PORTRAIT CLOSE-UP ON GROOM'S FACE WATCHING HER (WITH WET EYE CATCHLIGHT)
            groomEyeKeyGo.SetActive(true);
            yield return ctx.RunShot("S05_GroomWatching_FaceCloseUp", 3.4f, (u, dt) =>
            {
                UpdateStairWalkers(Mathf.Lerp(0.82f, 0.85f, u), Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, WaitingGroomZ);
                Vector3 gFwd = cast.Groom ? cast.Groom.transform.forward : Vector3.forward;
                Vector3 gRight = Vector3.Cross(Vector3.up, gFwd).normalized;
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : gPos + Vector3.up * 1.56f;
                float e = CinematicCameraRig.CinemaEase(u, 0.22f);
                Vector3 p0 = gPos + gFwd * 1.48f + gRight * 0.28f; p0.y = gHead.y - 0.02f;
                Vector3 p1 = gPos + gFwd * 1.38f + gRight * 0.20f; p1.y = gHead.y - 0.01f;
                Vector3 p2 = gPos + gFwd * 1.30f + gRight * 0.14f; p2.y = gHead.y - 0.01f;
                Vector3 eye = CinematicCameraRig.EvaluateBezier(p0, p1, p2, e);
                Vector3 look = gHead + Vector3.up * 0.01f - gRight * 0.03f;
                cam.SetLensTrack(Mathf.Lerp(82f, 86f, e), eye, gHead, focusRange: 0.90f, bokehStrength: 0.56f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.002f, rollAmp: 0.06f);
            });
            groomEyeKeyGo.SetActive(false);

            // SHOT 06 — ROCK-STEADY LEVEL COURTYARD TRACKING SHOT (NEVER DIPS OR GOES DOWN THE STAIRS!)
            // Constant courtyard height (HillElevation + 1.50) & ultra-slow smooth horizontal glide + smooth fixed look target!
            Vector3 stP0 = new(-3.65f, SiteLayout.HillElevation + 1.50f, 7.60f);
            Vector3 stP1 = new(-3.10f, SiteLayout.HillElevation + 1.50f, 6.75f);
            Vector3 stP2 = new(-2.45f, SiteLayout.HillElevation + 1.50f, 6.00f);
            Vector3 s6LookA = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, 0.74f, out _) + Vector3.up * 1.24f;
            Vector3 s6LookB = CinematicCameraRig.SampleSmoothSpline(HouseStairPath, 0.97f, out _) + Vector3.up * 1.24f;
            yield return ctx.RunShot("S06_BrideWalkingDownStairs_Full", 5.4f, (u, dt) =>
            {
                float bU = Mathf.Lerp(0.74f, 0.97f, u);
                UpdateStairWalkers(bU, Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(stP0, stP1, stP2, e);
                Vector3 focus = Vector3.Lerp(s6LookA, s6LookB, e);
                cam.SetLensTrack(Mathf.Lerp(38f, 41f, e), eye, focus, focusRange: 5.0f, bokehStrength: 0.20f);
                cam.SetCinemaPose(eye, focus, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            });

            // SHOT 07 — SLOW STATELY LEADING STEADICAM PULLBACK DOWN THE SUNLIT RED CARPET
            stairFillGo.SetActive(false);
            ctx.HideBanner();
            StageAndUpdateBridalWalkParty(cast, 6.80f, stageFlankingGuests: true, time: Time.time);
            cast.SnapAllPosesImmediate();

            yield return ctx.RunShot("S07_BrideWalk_Anchor1", 4.2f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(6.80f, 4.70f, u); // Calm stately ~0.50 m/s bridal walk!
                StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                Vector3 eye = new(
                    Mathf.Lerp(-1.10f, -0.68f, e),
                    gy + 1.46f,
                    leadZ - Mathf.Lerp(3.35f, 3.10f, e));
                Vector3 look = new(0.02f, gy + 1.34f, leadZ + 0.25f);
                cam.SetLensTrack(Mathf.Lerp(42f, 45f, e), eye, look, focusRange: 3.4f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.09f);
            }, fadeInDur: 0f, fadeOutDur: 0.12f);

            cast.SetHouseFrontDoorsOpen(false);
        }
    }
}
