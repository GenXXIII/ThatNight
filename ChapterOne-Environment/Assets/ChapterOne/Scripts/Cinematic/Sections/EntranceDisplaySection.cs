using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT IV — 2-SECOND BLACK SCREEN & EVENING INSIDE-ENTRANCE GUEST-WELCOMING DISPLAY:
    /// 1. Exact 2.0-second pure black screen pause.
    /// 2. Warm EVENING twilight welcoming display STANDING INSIDE BEHIND THE ENTRANCE ARCHWAY (z = -12.60..-9.75):
    ///      - LEFT SIDE (x = -2.05, receding row back inside entrance): Royal Groom in front + 3 low-fame Sub-Grooms behind him.
    ///      - RIGHT SIDE (x = +2.05, receding row back inside entrance): Royal Bride in front + 3 low-fame Sub-Brides behind her.
    ///      - All 8 hosts stand in authentic upright Khmer Sompeah (NO whole-body or belly bending!).
    ///      - REAL CURVED HILLROAD: 16 uniquely dressed evening NPC wedding guests climb smoothly UP the real
    ///        mountain road (SiteLayout.HillRoad, continuous analytical height — zero clicking!), pass through
    ///        the glowing floral archway, and walk straight between both welcoming rows inside the marquee!
    /// 3. Smooth fade to black -> THAT NIGHT title card.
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
            var eveningLanternLights = new List<GameObject>(6);
            // Verified 100% open & unobstructed INSIDE behind Ceremonial wedding entrance archway (arch max z = -13.45)!
            float[] rowZ = { -12.60f, -11.65f, -10.70f, -9.75f };
            const float leftRowX  = -2.05f;
            const float rightRowX =  2.05f;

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
            // EXACT 2.0-SECOND PURE BLACK SCREEN HOLD
            // =====================================================================
            yield return ctx.BlackBeat(2.0f, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplyEveningReception();
                ctx.Audio.PlayPhlengKar(0.36f);
                ctx.Audio.PlayCrowdAmbience(0.24f);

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
                Vector3 approachLookPt = new(0.0f, SiteLayout.HillElevation + 1.38f, -15.4f);

                // LEFT SIDE INSIDE ENTRANCE (x = -2.05, receding row back): ROYAL GROOM in front + 3 LOW-FAME SUB-GROOMS behind him!
                if (cast.Groom)
                {
                    float y = CinematicCameraRig.GroundHeightAt(leftRowX, rowZ[0], SiteLayout.HillElevation) + 0.02f;
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.enableFootIK = true;
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = approachLookPt;
                    cast.Groom.transform.SetPositionAndRotation(new Vector3(leftRowX, y, rowZ[0]), faceFromLeft);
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
                }

                // RIGHT SIDE INSIDE ENTRANCE (x = +2.05, receding row back): ROYAL BRIDE in front + 3 LOW-FAME SUB-BRIDES behind her!
                if (cast.Bride)
                {
                    float y = CinematicCameraRig.GroundHeightAt(rightRowX, rowZ[0], SiteLayout.HillElevation) + 0.02f;
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.enableFootIK = true;
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = approachLookPt;
                    cast.Bride.transform.SetPositionAndRotation(new Vector3(rightRowX, y, rowZ[0]), faceFromRight);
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
                // so guests are climbing the road, passing through the floral archway, and walking between both rows from frame 0!
                float startArc = roadTotalLen - 2.2f;
                for (int i = 0; i < guestPool.Count; i++)
                {
                    var g = guestPool[i];
                    g.gameObject.SetActive(true);
                    g.dignifiedGait = true;
                    g.enableFootIK = true;
                    g.mode = KhmerAnimMode.WalkNatural;
                    g.emotion = KhmerEmotion.Joyful;

                    float lat = (i % 2 == 0 ? -0.56f : 0.56f) + Mathf.Sin(i * 2.1f) * 0.10f;
                    float arcS = Mathf.Max(2.0f, startArc - (i / 2) * 3.05f - (i % 2) * 1.15f);
                    // Calm dignified evening arrival walk pace!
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

            void TickEntranceGuests(float dt)
            {
                for (int i = 0; i < entranceWalkers.Count; i++)
                {
                    var ew = entranceWalkers[i];
                    if (!ew.Anim) continue;
                    ew.ArcS += ew.Speed * dt;
                    if (ew.ArcS > roadTotalLen - 0.5f)
                    {
                        ew.ArcS = 2.0f;
                        ew.Anim.ResetMotionTracking();
                    }

                    Vector3 center = CinematicCameraRig.SampleSplineAtDistance(guestRoadSpline, ew.ArcS, out Vector3 fwd);
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    Vector3 p = center + right * ew.LatOffset;
                    // Continuous exact analytical HillHeight EVERY frame — ZERO 0.4m clicking/popping!
                    p.y = SiteLayout.HillHeight(p.x, p.z) + 0.01f;
                    ew.Anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));
                    ew.Anim.mode = KhmerAnimMode.WalkNatural;

                    // Guests warmly glance toward Groom (left) or Bride (right) as they walk between both inside-entrance rows!
                    if (p.z >= -14.2f && p.z <= -8.8f && Mathf.Abs(p.x) < 3.0f)
                    {
                        float lookSideX = ew.LatOffset < 0f ? leftRowX : rightRowX;
                        ew.Anim.lookWorldPos = new Vector3(lookSideX, p.y + 1.44f, -11.4f);
                    }
                    else
                    {
                        ew.Anim.lookWorldPos = null;
                    }
                    entranceWalkers[i] = ew;
                }
            }

            // =====================================================================
            // SHOT 22 — EVENING ENTRANCE STEADICAM DOLLY THROUGH ARCHWAY TO INSIDE SOMPEAH ROWS!
            // =====================================================================
            ctx.SetBanner("EVENING RECEPTION  ·  THE ENTRANCE", "WELCOMING THE VILLAGE",
                "Inside the illuminated entrance archway, Groom with three groomsmen on the left and Bride with three bridesmaids on the right welcome evening guests climbing the road.");
            Vector3 dP0 = new(-0.55f, SiteLayout.HillElevation + 1.78f, -17.90f);
            Vector3 dP1 = new( 0.00f, SiteLayout.HillElevation + 1.70f, -16.40f);
            Vector3 dP2 = new( 0.25f, SiteLayout.HillElevation + 1.65f, -15.10f);
            Vector3 dLookA = new(0.00f, SiteLayout.HillElevation + 1.38f, -11.60f);
            Vector3 dLookB = new(0.00f, SiteLayout.HillElevation + 1.36f, -11.00f);

            yield return ctx.RunShot("S22_EntranceDisplay_CenterDolly", 6.4f, (u, dt) =>
            {
                TickEntranceGuests(dt);
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(dP0, dP1, dP2, e);
                Vector3 look = Vector3.Lerp(dLookA, dLookB, e);
                cam.SetLensTrack(Mathf.Lerp(30f, 33f, e), eye, look, focusRange: 7.5f, bokehStrength: 0.14f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: 0.20f, fadeOutDur: 0f);

            // =====================================================================
            // SHOT 23 — EVENING ELEVATED CRANE INSIDE MARQUEE (SLOW CALM GLIDE!)
            // =====================================================================
            Vector3 cP0 = new( 1.05f, SiteLayout.HillElevation + 2.25f, -7.05f);
            Vector3 cP1 = new( 0.00f, SiteLayout.HillElevation + 2.75f, -6.65f);
            Vector3 cP2 = new(-1.05f, SiteLayout.HillElevation + 3.20f, -6.25f);
            Vector3 cLookA = new(0.00f, SiteLayout.HillElevation + 1.28f, -11.80f);
            Vector3 cLookB = new(0.75f, SiteLayout.HillElevation + 1.18f, -14.60f);

            yield return ctx.RunShot("S23_EntranceDisplay_CraneReveal", 6.0f, (u, dt) =>
            {
                TickEntranceGuests(dt);
                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(cP0, cP1, cP2, e);
                Vector3 look = Vector3.Lerp(cLookA, cLookB, e);
                cam.SetLensTrack(29f, eye, look, focusRange: 10.5f, bokehStrength: 0.10f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: 0f, fadeOutDur: 0.42f);

            foreach (var lt in eveningLanternLights)
                if (lt) lt.SetActive(false);

            // Clean opening title card reveal
            ctx.SetHardBlack();
            ctx.HideBanner();
            ctx.Audio.DuckMusic(0f);
            ctx.Audio.DuckAmbience(0f);
            ctx.Director.SetCinematicLetterbox(false);
            yield return new WaitForSeconds(0.95f * ctx.DurationScale);

            ctx.Director.SetTitleCard(true);
            yield return new WaitForSeconds(4.2f * ctx.DurationScale);
            ctx.Director.SetTitleCard(false);
        }
    }
}
