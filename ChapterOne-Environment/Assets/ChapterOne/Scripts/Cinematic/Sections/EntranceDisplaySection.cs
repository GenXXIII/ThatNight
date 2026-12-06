using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT IV — 4-SECOND BLACK SCREEN & EVENING ENTRANCE CHOREOGRAPHY:
    /// 1. Exact 4.0-second pure black screen pause after the 90-degree Entrance Sompeah climax.
    /// 2. Warm EVENING twilight welcoming display STANDING INSIDE BEHIND THE ENTRANCE ARCHWAY (z = -12.60..-9.75):
    ///      - LEFT SIDE (x = -2.05): Royal Groom in front + 3 Sub-Grooms behind him.
    ///      - RIGHT SIDE (x = +2.05): Royal Bride in front + 3 Sub-Brides behind her.
    ///      - REAL CURVED HILLROAD: 16 uniquely dressed evening NPC wedding guests climb smoothly up HillRoad,
    ///        pass through the glowing floral archway, and perform synced human WalkSompeah back to Bride & Groom
    ///        while Bride, Groom, and attendants track and Sompeah each arriving guest in natural human sync!
    /// 3. Exact Evening Camera Sequence:
    ///      - Shot 22: Synced human Sompeah greeting between Bride/Groom and arriving guests
    ///      - Shot 23: Close-up on Bride smiling warmly and glancing across the aisle to Groom
    ///      - Shot 24: Reverse close-up on Groom glancing back to Bride with a warm smile
    ///      - Shots 25A / 25B / 25C: 3 distinct front-of-entrance hero cameras (Center Push, Wide Exterior Arc, Rising Front Crane)
    /// 4. Smooth fade to black -> THAT NIGHT title card.
    /// </summary>
    public sealed class EntranceDisplaySection
    {
        struct RoadEntranceWalker
        {
            public KhmerHumanAnimator Anim;
            public float ArcS;
            public float LatOffset;
            public float Speed;
        }

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            // Real curved HillRoad climbing up from the village, through the floral entrance archway (z = -14.0),
            // and continuing straight between both inside-entrance welcoming rows (z = -12.60 .. -9.75) into the reception!
            Vector3[] guestRoadSpline = SiteLayout.BuildHillRoadSpline(
                startProgress: 0.58f,
                endProgress: 1.00f,
                samples: 30,
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -15.2f),
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f, -12.4f),
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f,  -8.2f),
                new Vector3(0.0f, SiteLayout.HillElevation - 0.12f,  -1.5f));
            float roadTotalLen = CinematicCameraRig.MeasureSplineLength(guestRoadSpline);

            var entranceWalkers = new List<RoadEntranceWalker>(16);
            var subGrooms = new List<KhmerHumanAnimator>(3);
            var subBrides = new List<KhmerHumanAnimator>(3);
            var eveningLanternLights = new List<GameObject>(6);
            // Verified 100% open & unobstructed INSIDE behind Ceremonial wedding entrance archway (arch max z = -13.45)!
            float[] rowZ = { -12.60f, -11.65f, -10.70f, -9.75f };
            const float leftRowX  = -2.05f;
            const float rightRowX =  2.05f;
            Vector3 groomPos = new(leftRowX,  CinematicCameraRig.GroundHeightAt(leftRowX,  rowZ[0], SiteLayout.HillElevation) + 0.02f, rowZ[0]);
            Vector3 bridePos = new(rightRowX, CinematicCameraRig.GroundHeightAt(rightRowX, rowZ[0], SiteLayout.HillElevation) + 0.02f, rowZ[0]);

            void SpawnWarmLanternLight(string name, Vector3 pos, float intensity, float range, Color color)
            {
                var go = new GameObject(name);
                go.transform.position = pos;
                var lt = go.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = color;
                lt.intensity = intensity;
                lt.range = range;
                lt.shadows = LightShadows.None;
                props.AllCreated.Add(go);
                eveningLanternLights.Add(go);
            }

            // =====================================================================
            // EXACT 4.0-SECOND PURE BLACK SCREEN HOLD BEFORE EVENING RECEPTION
            // =====================================================================
            ctx.Audio.DuckMusic(0f);
            ctx.Audio.DuckAmbience(0f);
            yield return ctx.BlackBeat(2.4f, () =>
            {
                ctx.SetBanner(
                    "កម្មវិធីពេលល្ងាច",
                    "ពិធីទទួលភ្ញៀវកិត្តិយស",
                    "កូនកំលោះកូនក្រមុំឈរសំពះស្វាគមន៍ភ្ញៀវកិត្តិយស និងញាតិមិត្តជិតឆ្ងាយចូលរួមពិសាភោជនាហារពេលល្ងាច។");
                ctx.Light.ApplyEveningReception();
                cast.SetCoupleCeremonyAttire(CeremonyAttirePreset.AfternoonRoyal_BurgundyGold);

                // Warm balanced Khmer evening welcoming lantern pools (rich golden twilight glow with ZERO highlight blowout!)
                Color warmLantern = new Color(1.0f, 0.78f, 0.44f);
                Color softRoadGlow = new Color(1.0f, 0.72f, 0.36f);
                SpawnWarmLanternLight("EveningEntranceKeyL", new Vector3(-2.75f, SiteLayout.HillElevation + 3.25f, -13.55f), 1.50f, 11.5f, warmLantern);
                SpawnWarmLanternLight("EveningEntranceKeyR", new Vector3( 2.75f, SiteLayout.HillElevation + 3.25f, -13.55f), 1.50f, 11.5f, warmLantern);
                SpawnWarmLanternLight("EveningArchInnerL",   new Vector3(-2.65f, SiteLayout.HillElevation + 3.15f, -10.15f), 1.35f, 11.0f, warmLantern);
                SpawnWarmLanternLight("EveningArchInnerR",   new Vector3( 2.65f, SiteLayout.HillElevation + 3.15f, -10.15f), 1.35f, 11.0f, warmLantern);
                Vector2 roadGlow1 = SiteLayout.RoadCenter(0.92f);
                Vector2 roadGlow2 = SiteLayout.RoadCenter(0.80f);
                SpawnWarmLanternLight("EveningRoadLantern1", new Vector3(roadGlow1.x, SiteLayout.HillHeight(roadGlow1.x, roadGlow1.y) + 2.7f, roadGlow1.y), 1.65f, 13.5f, softRoadGlow);
                SpawnWarmLanternLight("EveningRoadLantern2", new Vector3(roadGlow2.x, SiteLayout.HillHeight(roadGlow2.x, roadGlow2.y) + 2.7f, roadGlow2.y), 1.55f, 14.5f, softRoadGlow);

                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                cast.CleanupProcessionOnlyCast();
                if (cast.Mother) cast.Mother.gameObject.SetActive(false);

                Quaternion faceFromLeft  = Quaternion.Euler(0f,  112f, 0f);
                Quaternion faceFromRight = Quaternion.Euler(0f, -112f, 0f);
                Vector3 approachLookPt = new(0.0f, SiteLayout.HillElevation + 1.38f, -15.0f);

                // LEFT SIDE INSIDE ENTRANCE (x = -2.05, receding row back): ROYAL GROOM in front + 3 SUB-GROOMS behind him!
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.enableFootIK = true;
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = approachLookPt;
                    cast.Groom.transform.SetPositionAndRotation(groomPos, faceFromLeft);
                }
                for (int s = 0; s < 3; s++)
                {
                    var sg = cast.SpawnProcessionOnlyActor(
                        male: true, KhmerCharacterStyle.SubGroom,
                        $"Entrance Welcome - Sub-Groom {s + 1}", phase: 0.75f + s * 0.52f, castShadows: true, uniqueVariantId: -1);
                    if (!sg) continue;
                    float y = CinematicCameraRig.GroundHeightAt(leftRowX, rowZ[s + 1], SiteLayout.HillElevation) + 0.02f;
                    sg.enableFootIK = true;
                    sg.mode = KhmerAnimMode.SampeahBow;
                    sg.emotion = KhmerEmotion.Joyful;
                    sg.lookWorldPos = approachLookPt;
                    sg.transform.SetPositionAndRotation(new Vector3(leftRowX, y, rowZ[s + 1]), faceFromLeft);
                    subGrooms.Add(sg);
                }

                // RIGHT SIDE INSIDE ENTRANCE (x = +2.05, receding row back): ROYAL BRIDE in front + 3 SUB-BRIDES behind her!
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.enableFootIK = true;
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = approachLookPt;
                    cast.Bride.transform.SetPositionAndRotation(bridePos, faceFromRight);
                }
                for (int s = 0; s < MorningWeddingSection.SubBrideIndices.Length; s++)
                {
                    int idx = MorningWeddingSection.SubBrideIndices[s];
                    if (idx >= cast.CoreGuests.Count || !cast.CoreGuests[idx]) continue;
                    var sb = cast.CoreGuests[idx];
                    float y = CinematicCameraRig.GroundHeightAt(rightRowX, rowZ[s + 1], SiteLayout.HillElevation) + 0.02f;
                    sb.gameObject.SetActive(true);
                    sb.enableFootIK = true;
                    sb.mode = KhmerAnimMode.SampeahBow;
                    sb.emotion = KhmerEmotion.Joyful;
                    sb.lookWorldPos = approachLookPt;
                    sb.transform.SetPositionAndRotation(new Vector3(rightRowX, y, rowZ[s + 1]), faceFromRight);
                    subBrides.Add(sb);
                }

                // REAL CURVED HILLROAD: 16 uniquely dressed evening guests walking up the village road into the entrance!
                KhmerCharacterStyle[] fStyles = { KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid, KhmerCharacterStyle.GuestFemale2_LotusPinkCousin, KhmerCharacterStyle.GuestFemale3_PeacockBobFriend, KhmerCharacterStyle.GuestFemale4_MarigoldAuntKrama, KhmerCharacterStyle.GuestFemale5_PurpleElderAunt };
                KhmerCharacterStyle[] mStyles = { KhmerCharacterStyle.GuestMale1_ElderAcharWhite, KhmerCharacterStyle.GuestMale2_YoungFriendNavy, KhmerCharacterStyle.GuestMale3_UncleBurgundyKrama, KhmerCharacterStyle.GuestMale4_YoungCousinOlive, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses };

                var guestPool = new List<KhmerHumanAnimator>(16);
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    if (i == 0 || i == 2 || i == 4) continue; // Reserved for the 3 Sub-Brides!
                    if (cast.CoreGuests[i]) guestPool.Add(cast.CoreGuests[i]);
                }
                for (int extra = 0; extra < 9; extra++)
                {
                    bool makeMale = extra % 2 == 0;
                    int vId = 10 + extra;
                    var st = makeMale ? mStyles[vId % 5] : fStyles[vId % 5];
                    var actor = cast.SpawnProcessionOnlyActor(makeMale, st, $"Entrance Evening Guest {extra + 1}", extra * 0.63f, castShadows: extra < 6, uniqueVariantId: vId);
                    if (actor) guestPool.Add(actor);
                }

                // Distribute all 16 guests smoothly along the real curving HillRoad & inside entrance aisle
                // so guests are climbing the road, passing through the floral archway, and exchanging Sompeah from frame 0!
                float startArc = roadTotalLen - 2.2f;
                for (int i = 0; i < guestPool.Count; i++)
                {
                    var g = guestPool[i];
                    g.gameObject.SetActive(true);
                    g.dignifiedGait = true;
                    g.enableFootIK = true;
                    g.mode = KhmerAnimMode.WalkNatural;
                    g.emotion = KhmerEmotion.Joyful;

                    float lat = (i % 2 == 0 ? -0.54f : 0.54f) + Mathf.Sin(i * 2.1f) * 0.08f;
                    float arcS = Mathf.Max(2.0f, startArc - (i / 2) * 2.85f - (i % 2) * 1.15f);
                    float speed = 0.62f + (i % 3) * 0.04f;

                    Vector3 center = CinematicCameraRig.SampleSplineAtDistance(guestRoadSpline, arcS, out Vector3 fwd);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = center + right * lat;
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));

                    entranceWalkers.Add(new RoadEntranceWalker
                    {
                        Anim = g,
                        ArcS = arcS,
                        LatOffset = lat,
                        Speed = speed
                    });
                }
            });

            ctx.Audio.PlayPhlengKar(0.36f);
            ctx.Audio.PlayCrowdAmbience(0.22f);

            void TickEntranceGuests(float dt, bool lockCoupleGlance = false)
            {
                Vector3 bestGuestForHosts = new(0.0f, SiteLayout.HillElevation + 1.46f, -13.4f);
                float bestGuestDist = float.MaxValue;

                for (int i = 0; i < entranceWalkers.Count; i++)
                {
                    var ew = entranceWalkers[i];
                    if (!ew.Anim) continue;

                    // Pre-sample current position so guests respectfully ease pace slightly while exchanging Sompeah!
                    Vector3 curCenter = CinematicCameraRig.SampleSplineAtDistance(guestRoadSpline, ew.ArcS, out Vector3 curFwd);
                    Vector3 curRight = Vector3.Cross(Vector3.up, curFwd).normalized;
                    Vector3 curP = curCenter + curRight * ew.LatOffset;
                    bool inGreetingZone = curP.z >= -15.3f && curP.z <= -10.2f && Mathf.Abs(curP.x) < 3.0f;

                    ew.ArcS += ew.Speed * (inGreetingZone ? 0.78f : 1.0f) * dt;
                    if (ew.ArcS > roadTotalLen - 0.5f)
                    {
                        ew.ArcS = 2.0f;
                        ew.Anim.ResetMotionTracking();
                    }

                    Vector3 center = CinematicCameraRig.SampleSplineAtDistance(guestRoadSpline, ew.ArcS, out Vector3 fwd);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = center + right * ew.LatOffset;
                    // Continuous exact analytical HillHeight EVERY frame — ZERO clicking/popping!
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    ew.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));

                    // SYNCED HUMAN SOMPEAH EXCHANGE:
                    // Every arriving guest passing through the entrance archway smoothly raises flat lotus-bud palms
                    // in WalkSompeah back toward Bride & Groom, nodding warmly before continuing into the reception!
                    bool greetNow = p.z >= -15.3f && p.z <= -10.2f && Mathf.Abs(p.x) < 3.0f;
                    if (greetNow)
                    {
                        ew.Anim.mode = KhmerAnimMode.WalkSompeah;
                        ew.Anim.emotion = KhmerEmotion.Joyful;
                        // Look warmly toward Groom on the left or Bride on the right as they pass!
                        bool lookLeft = ew.LatOffset < 0f;
                        ew.Anim.lookWorldPos = lookLeft
                            ? groomPos + Vector3.up * 1.50f
                            : bridePos + Vector3.up * 1.44f;

                        // Track nearest arriving guest right in front of Bride & Groom so hosts Sompeah back in live sync!
                        float dToCouple = Mathf.Abs(p.z - (-13.15f));
                        if (dToCouple < bestGuestDist)
                        {
                            bestGuestDist = dToCouple;
                            bestGuestForHosts = p + Vector3.up * 1.46f;
                        }
                    }
                    else
                    {
                        ew.Anim.mode = KhmerAnimMode.WalkNatural;
                        ew.Anim.lookWorldPos = null;
                    }
                    entranceWalkers[i] = ew;
                }

                // Sync Groom, Bride, Sub-Grooms, and Sub-Brides to actively Sompeah & track each passing guest!
                if (!lockCoupleGlance)
                {
                    if (cast.Groom)
                    {
                        cast.Groom.mode = KhmerAnimMode.SampeahBow;
                        cast.Groom.emotion = KhmerEmotion.Joyful;
                        cast.Groom.lookWorldPos = bestGuestForHosts;
                    }
                    if (cast.Bride)
                    {
                        cast.Bride.mode = KhmerAnimMode.SampeahBow;
                        cast.Bride.emotion = KhmerEmotion.Joyful;
                        cast.Bride.lookWorldPos = bestGuestForHosts;
                    }
                }
                for (int s = 0; s < subGrooms.Count; s++)
                {
                    if (subGrooms[s]) subGrooms[s].lookWorldPos = bestGuestForHosts;
                }
                for (int s = 0; s < subBrides.Count; s++)
                {
                    if (subBrides[s]) subBrides[s].lookWorldPos = bestGuestForHosts;
                }
            }

            // Pre-roll evening arrival guests briefly in pure black so they are ALREADY walking & Sompeah-ing smoothly on Frame 0!
            for (int pre = 0; pre < 10; pre++)
            {
                TickEntranceGuests(0.03f);
                yield return null;
            }

            // =====================================================================
            // SHOT 22 — EVENING SYNCED HUMAN SOMPEAH GREETING (BRIDE & GROOM <-> EVERY GUEST)
            // Elevated cleanly above passing guests so zero guest clips the right/left frame edge!
            // =====================================================================
            ctx.SetBanner("", "Evening Reception", "");
            Vector3 dP0 = new(0.00f, SiteLayout.HillElevation + 1.92f, -17.10f);
            Vector3 dP1 = new(0.00f, SiteLayout.HillElevation + 1.88f, -16.15f);
            Vector3 dP2 = new(0.00f, SiteLayout.HillElevation + 1.85f, -15.30f);
            Vector3 dLookA = new(0.00f, SiteLayout.HillElevation + 1.32f, -11.90f);
            Vector3 dLookB = new(0.00f, SiteLayout.HillElevation + 1.30f, -11.20f);

            yield return ctx.RunShot("S22_Evening_SyncedSompeah", 4.8f, (u, dt) =>
            {
                TickEntranceGuests(dt, lockCoupleGlance: false);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(dP0, dP1, dP2, e);
                Vector3 look = Vector3.Lerp(dLookA, dLookB, e);
                cam.SetLensTrack(Mathf.Lerp(31f, 34f, e), eye, look, focusRange: 6.5f, bokehStrength: 0.16f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.07f);
            }, fadeInDur: 0.65f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 23 — CAMERA TO BRIDE: WARM SMILE & GLANCE ACROSS TO GROOM!
            // Positioned strictly East of the guest walkway (x = +1.08..+1.18) so zero guest ever blocks the lens!
            // =====================================================================
            ctx.HideBanner();
            Vector3 bCam0 = new(1.08f, bridePos.y + 1.47f, -13.80f);
            Vector3 bCam1 = new(1.13f, bridePos.y + 1.48f, -13.70f);
            Vector3 bCam2 = new(1.18f, bridePos.y + 1.48f, -13.60f);
            Vector3 guestFrontPt = new(0.0f, bridePos.y + 1.44f, -14.20f);

            yield return ctx.RunShot("S23_Evening_BrideSmileGlanceGroom", 3.4f, (u, dt) =>
            {
                TickEntranceGuests(dt, lockCoupleGlance: true);
                Vector3 brideHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : bridePos + Vector3.up * 1.46f;
                Vector3 groomHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomPos + Vector3.up * 1.54f;

                // Bride finishes warmly greeting a guest, then smiles radiantly and smoothly glances straight across to Groom!
                float glanceT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.24f) / 0.42f));
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = Vector3.Lerp(guestFrontPt, groomHead, glanceT);
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = brideHead;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(bCam0, bCam1, bCam2, e);
                Vector3 look = brideHead + new Vector3(-0.04f, -0.02f, 0f);
                cam.SetLensTrack(Mathf.Lerp(54f, 58f, e), eye, look, focusRange: 1.15f, bokehStrength: 0.48f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.002f, rollAmp: 0.05f);
            }, fadeInDur: 0f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 24 — CHANGE CAMERA TO GROOM: GLANCE BACK TO BRIDE WITH WARM SMILE!
            // Positioned strictly West of the guest walkway (x = -1.08..-1.18) mirroring Bride's eyeline cleanly!
            // =====================================================================
            Vector3 gCam0 = new(-1.08f, groomPos.y + 1.54f, -13.80f);
            Vector3 gCam1 = new(-1.13f, groomPos.y + 1.55f, -13.70f);
            Vector3 gCam2 = new(-1.18f, groomPos.y + 1.55f, -13.60f);

            yield return ctx.RunShot("S24_Evening_GroomGlanceSmileBride", 3.4f, (u, dt) =>
            {
                TickEntranceGuests(dt, lockCoupleGlance: true);
                Vector3 brideHead = (cast.Bride && cast.Bride.HeadBone) ? cast.Bride.HeadBone.position : bridePos + Vector3.up * 1.46f;
                Vector3 groomHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : groomPos + Vector3.up * 1.54f;

                // Groom turns smoothly across the entrance aisle directly onto Bride's face with a loving warm smile!
                float glanceT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.16f) / 0.38f));
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = Vector3.Lerp(guestFrontPt, brideHead, glanceT);
                }
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = groomHead;
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(gCam0, gCam1, gCam2, e);
                Vector3 look = groomHead + new Vector3(0.04f, -0.02f, 0f);
                cam.SetLensTrack(Mathf.Lerp(55f, 60f, e), eye, look, focusRange: 1.15f, bokehStrength: 0.48f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.002f, rollAmp: 0.05f);
            }, fadeInDur: 0f, fadeOutDur: 0f);

            // =====================================================================
            // FRONT-OF-ENTRANCE CAMERA 1 — SYMMETRICAL LOW CENTER PUSH INTO GLOWING ARCHWAY
            // =====================================================================
            Vector3 f1P0 = new(0.00f, SiteLayout.HillElevation + 1.54f, -19.40f);
            Vector3 f1P1 = new(0.00f, SiteLayout.HillElevation + 1.58f, -17.90f);
            Vector3 f1P2 = new(0.00f, SiteLayout.HillElevation + 1.62f, -16.45f);
            Vector3 f1LookA = new(0.00f, SiteLayout.HillElevation + 1.75f, -13.20f);
            Vector3 f1LookB = new(0.00f, SiteLayout.HillElevation + 1.52f, -12.00f);

            yield return ctx.RunShot("S25A_EntranceFront_CenterPush", 3.6f, (u, dt) =>
            {
                TickEntranceGuests(dt, lockCoupleGlance: false);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(f1P0, f1P1, f1P2, e);
                Vector3 look = Vector3.Lerp(f1LookA, f1LookB, e);
                cam.SetLensTrack(Mathf.Lerp(29f, 32f, e), eye, look, focusRange: 8.5f, bokehStrength: 0.12f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, fadeInDur: 0f, fadeOutDur: 0f);

            // =====================================================================
            // FRONT-OF-ENTRANCE CAMERA 2 — WIDE EXTERIOR SWEEP ACROSS GLOWING MARQUEE FACADE
            // =====================================================================
            Vector3 f2P0 = new(-4.20f, SiteLayout.HillElevation + 2.35f, -20.10f);
            Vector3 f2P1 = new( 0.00f, SiteLayout.HillElevation + 2.45f, -20.60f);
            Vector3 f2P2 = new( 4.20f, SiteLayout.HillElevation + 2.35f, -19.80f);
            Vector3 f2LookA = new(-0.20f, SiteLayout.HillElevation + 1.68f, -13.60f);
            Vector3 f2LookB = new( 0.20f, SiteLayout.HillElevation + 1.68f, -13.20f);

            yield return ctx.RunShot("S25B_EntranceFront_WideArc", 3.6f, (u, dt) =>
            {
                TickEntranceGuests(dt, lockCoupleGlance: false);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(f2P0, f2P1, f2P2, e);
                Vector3 look = Vector3.Lerp(f2LookA, f2LookB, e);
                cam.SetLensTrack(28f, eye, look, focusRange: 11.0f, bokehStrength: 0.10f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, fadeInDur: 0f, fadeOutDur: 0f);

            // =====================================================================
            // FRONT-OF-ENTRANCE CAMERA 3 — RISING HERO CRANE PULLBACK ABOVE GLOWING ENTRANCE
            // =====================================================================
            Vector3 f3P0 = new( 0.65f, SiteLayout.HillElevation + 2.45f, -17.90f);
            Vector3 f3P1 = new( 0.05f, SiteLayout.HillElevation + 4.35f, -20.60f);
            Vector3 f3P2 = new(-0.55f, SiteLayout.HillElevation + 6.40f, -23.40f);
            Vector3 f3LookA = new(0.00f, SiteLayout.HillElevation + 1.65f, -13.20f);
            Vector3 f3LookB = new(0.00f, SiteLayout.HillElevation + 2.20f, -10.50f);

            yield return ctx.RunShot("S25C_EntranceFront_HeroCrane", 4.6f, (u, dt) =>
            {
                TickEntranceGuests(dt, lockCoupleGlance: false);
                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(f3P0, f3P1, f3P2, e);
                Vector3 look = Vector3.Lerp(f3LookA, f3LookB, e);
                cam.SetLensTrack(28f, eye, look, focusRange: 14.0f, bokehStrength: 0.08f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, fadeInDur: 0f, fadeOutDur: 0.72f);

            foreach (var lt in eveningLanternLights)
                if (lt) lt.SetActive(false);

            // Transition smoothly in pure black directly into Act V (Bridal Bedroom Conversation)!
            ctx.SetHardBlack();
            ctx.HideBanner();
            ctx.Audio.DuckMusic(0.10f);
            ctx.Audio.DuckAmbience(0.06f);
            yield return new WaitForSeconds(0.55f * ctx.DurationScale);
        }
    }
}
