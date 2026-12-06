using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT III — CLAYFACE-TRAILER RHYTHMIC DAYTIME MONTAGE (ZERO EVENING EVENTS):
    /// Alternates via crisp, zero-flicker black-screen beats between:
    ///   - FIXED GOLDEN MORNING ANCHOR TIMELINE:
    ///       Bopha walking continuously forward down the red carpet with Mother right beside her holding her hand,
    ///       3 uniquely dressed Sub-Brides walking behind them, and Vanna waiting ahead at the entrance watching her
    ///       (always FIXED warm morning sunlight — NEVER jumping to night!).
    ///   - 7 CAREFULLY COMPOSED DAYTIME CEREMONY VIEWS:
    ///       1. Sien Doan Taa (Ancestor Ceremony inside Stilt House)
    ///       2. Gaat Sah (Hair-Cutting Blessing on the 6-Chair Stage)
    ///       3. Traditional Tea Ceremony (inside Stilt House)
    ///       4. Bongvil Popil (Sacred Candle Circle at Sen Chang Dai)
    ///       5. Chong Dai (Sacred Red-Thread Wrist-Tying at Sen Chang Dai)
    ///       6. Pka Sla Flower Shower (Drifting golden-white petals at Sen Chang Dai)
    ///       7. Tong Sbai (Bride leads in front; Groom walks behind grabbing/holding her golden Sbai!)
    ///   - MONTAGE CLIMAX:
    ///       Bopha reaches Vanna in golden morning light; Groom & Bride face each other performing authentic
    ///       upright Khmer Sompeah (NO whole-body or belly bending — framed cleanly waist/belly-to-top!).
    /// </summary>
    public sealed class WeddingMontageSection
    {
        // Verified 6-Chair Gaat Sah Stage seat coordinates (y = 21.24)
        static readonly (Vector3 pos, float rotY)[] SixAttendantStageChairs =
        {
            (new(11.70f, 21.24f, 1.98f), 164f),
            (new(14.70f, 21.24f, 1.98f), 196f),
            (new(10.98f, 21.24f, 1.62f), 150f),
            (new(15.42f, 21.24f, 1.62f), 210f),
            (new(10.35f, 21.24f, 1.15f), 135f),
            (new(16.05f, 21.24f, 1.15f), 225f),
        };

        static readonly Vector3[] StageAudienceFrontSeats =
        {
            new(10.80f, 21.00f, -4.50f),
            new(11.90f, 21.00f, -4.50f),
            new(12.70f, 21.00f, -4.50f),
            new(13.70f, 21.00f, -4.50f),
        };

        // Sharp horror-flashback memory snaps paired with calm golden-morning anchor walks!
        const float BeatBlack = 0.11f;
        const float BeatFadeIn = 0.16f;
        const float BeatFadeOut = 0.10f;
        const float FlashbackFadeIn = 0.14f;
        const float FlashbackFadeOut = 0.11f;

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            Vector3 houseCenter = new(-1.40f, 23.70f, 19.53f);
            Vector3 altarPos = new(-2.86f, 25.48f, 22.84f);

            // Authored wrist-tying altar inside 01 HOUSE ('Sen Chang Dai', rotY = 66 deg)
            Vector3 senChangDaiPos = new(4.50f, 23.70f, 22.13f);
            Vector3 senFwd   = Quaternion.Euler(0f, 66f, 0f) * Vector3.forward;
            Vector3 senOut   = -senFwd;
            Vector3 senRight = Vector3.Cross(Vector3.up, senOut).normalized;

            var indoorKeyGo = new GameObject("DaytimeHouseCeremonyLight");
            props.AllCreated.Add(indoorKeyGo);
            var indoorKey = indoorKeyGo.AddComponent<Light>();
            indoorKey.type = LightType.Point;
            indoorKey.color = new Color(1.0f, 0.90f, 0.74f);
            indoorKey.intensity = 1.05f;
            indoorKey.range = 10.5f;
            indoorKey.shadows = LightShadows.None;
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // EVENT 1 — SIEN DOAN TAA (HORROR-FLASHBACK MEMORY INSIDE STILT HOUSE)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.36f);
                ctx.Audio.DuckAmbience(0.08f);
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Sien Doan Taa", "");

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
                    cast.Bride.lookWorldPos = altarPos;
                    cast.Bride.transform.SetPositionAndRotation(houseCenter + right * 0.44f + toAltar.normalized * 0.45f, faceAltar);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.lookWorldPos = altarPos;
                    cast.Groom.transform.SetPositionAndRotation(houseCenter - right * 0.44f + toAltar.normalized * 0.45f, faceAltar);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    cast.Mother.transform.SetPositionAndRotation(houseCenter + right * 0.65f - toAltar.normalized * 0.95f, faceAltar);
                }
                // Cleanly stagger seated guests around Mother (+0.65m) so nobody's head overlaps behind her!
                float[] sienGuestLat = { -1.65f, -0.60f, 1.48f, 2.38f };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < sienGuestLat.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.SeatedFloorNormal;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Reverent;
                    float lat = sienGuestLat[i];
                    Vector3 ep = houseCenter + right * lat - toAltar.normalized * 1.95f; ep.y = 23.70f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, faceAltar);
                }
            });

            // Clean headroom framing showing Groom & Bride's full kneeling royal silhouettes & ancestor altar (slow calm glide!)
            Vector3 s8P0 = new(-2.05f, 24.98f, 21.82f);
            Vector3 s8P1 = new(-1.35f, 25.02f, 21.96f);
            Vector3 s8P2 = new(-0.65f, 24.98f, 21.78f);
            Vector3 s8Look = houseCenter + new Vector3(-0.08f, 0.98f, 0.26f);
            yield return ctx.RunShot("S08_Event_SienDoanTaa", 3.5f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s8P0, s8P1, s8P2, e);
                cam.SetLensTrack(Mathf.Lerp(36f, 39f, e), eye, s8Look, focusRange: 2.5f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, s8Look, Time.time, swayAmp: 0.004f, rollAmp: 0.09f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 2 — FIXED MORNING BRIDE WALK (SLOW CALM GLIDE WITH MOTHER & 3 SUB-BRIDES!)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                ctx.Audio.PlayCrowdAmbience(0.14f);
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, 4.60f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S09_Anchor_BrideWalk_2", 2.8f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(4.60f, 3.20f, u); // Calm ~0.50 m/s walk!
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                Vector3 eye = new(Mathf.Lerp(1.42f, 1.15f, e), gy + 1.46f, leadZ - Mathf.Lerp(3.25f, 3.00f, e));
                Vector3 look = new(0.02f, gy + 1.32f, leadZ + 0.40f);
                cam.SetLensTrack(Mathf.Lerp(44f, 47f, e), eye, look, focusRange: 3.2f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.09f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 2 — GAAT SAH (HAIR-CUTTING BLESSING ON THE 6-CHAIR STAGE)
            // Upright dignified side stance with REAL 3D golden ceremonial scissors & comb!
            // =====================================================================
            Vector3 stageCenter = new(13.20f, 21.24f, 2.15f);
            var gaatSahTools = new System.Collections.Generic.List<GameObject>(4);
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.38f);
                ctx.Audio.PlayCrowdAmbience(0.16f);
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Gaat Sah", "");

                Vector3 groomChairPos = new(12.62f, 21.30f, 2.02f);
                Vector3 brideChairPos = new(13.78f, 21.38f, 2.02f);
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(groomChairPos, Quaternion.Euler(0f, 180f, 0f));
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.SeatedChairCalm;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(brideChairPos, Quaternion.Euler(0f, 180f, 0f));
                }
                if (cast.Mother)
                {
                    // Stand gracefully upright right BESIDE Bride's throne angled 3/4 inward holding real golden scissors & comb!
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.GaatSahCut;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.lookWorldPos = brideChairPos + Vector3.up * 1.24f;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(14.34f, 21.24f, 1.88f), Quaternion.Euler(0f, -72f, 0f));
                    gaatSahTools.AddRange(props.AttachGaatSahTools(cast.Mother.transform));
                }

                int seatIdx = 0, audIdx = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    if (i == 1)
                    {
                        // Elder Achar stands gracefully upright right BESIDE Groom's throne holding real golden scissors & comb!
                        g.mode = KhmerAnimMode.GaatSahCut;
                        g.emotion = KhmerEmotion.Joyful;
                        g.lookWorldPos = groomChairPos + Vector3.up * 1.28f;
                        g.transform.SetPositionAndRotation(new Vector3(12.04f, 21.24f, 1.88f), Quaternion.Euler(0f, 72f, 0f));
                        gaatSahTools.AddRange(props.AttachGaatSahTools(g.transform));
                    }
                    else if (seatIdx < SixAttendantStageChairs.Length)
                    {
                        var (cPos, cRotY) = SixAttendantStageChairs[seatIdx++];
                        Vector3 fwd = Quaternion.Euler(0f, cRotY, 0f) * Vector3.forward;
                        g.mode = KhmerAnimMode.SeatedChairCalm;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(cPos + fwd * 0.05f, Quaternion.Euler(0f, cRotY, 0f));
                    }
                    else if (audIdx < StageAudienceFrontSeats.Length)
                    {
                        g.mode = KhmerAnimMode.SeatedChairCalm;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(StageAudienceFrontSeats[audIdx++] + Vector3.forward * 0.06f, Quaternion.identity);
                    }
                    else
                    {
                        g.gameObject.SetActive(false);
                    }
                }
            });

            Vector3 s10P0 = new(14.35f, 22.48f, -2.10f);
            Vector3 s10P1 = new(13.20f, 22.58f, -2.35f);
            Vector3 s10P2 = new(12.05f, 22.64f, -2.05f);
            Vector3 s10Look = stageCenter + new Vector3(0f, 0.96f, -0.15f);
            yield return ctx.RunShot("S10_Event_GaatSah", 3.6f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s10P0, s10P1, s10P2, e);
                cam.SetLensTrack(Mathf.Lerp(41f, 44f, e), eye, s10Look, focusRange: 3.6f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, s10Look, Time.time, swayAmp: 0.004f, rollAmp: 0.09f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            foreach (var tool in gaatSahTools) if (tool) tool.SetActive(false);

            // =====================================================================
            // ANCHOR 3 — FIXED MORNING GROOM WAITING IN FRONT (SLOW CALM PORTRAIT ARC)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, 2.80f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S11_Anchor_GroomWait_1", 2.5f, (u, dt) =>
            {
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, Mathf.Lerp(2.80f, 2.10f, u), stageFlankingGuests: false, time: Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, MorningWeddingSection.WaitingGroomZ);
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : gPos + Vector3.up * 1.56f;
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(gPos, 1.78f, 1.62f, 82f, 96f, 1.53f, 1.55f, e);
                cam.SetLensTrack(Mathf.Lerp(74f, 79f, e), eye, gHead + Vector3.up * 0.02f, focusRange: 1.0f, bokehStrength: 0.54f);
                cam.SetCinemaPose(eye, gHead + Vector3.up * 0.02f, Time.time, swayAmp: 0.003f, rollAmp: 0.07f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 3 — TRADITIONAL TEA CEREMONY INSIDE STILT HOUSE (LOW INTIMATE SLIDER)
            // =====================================================================
            GameObject teaSet = null;
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Tea Ceremony", "");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = new Vector3(-1.35f, 25.65f, 19.60f);
                teaSet = props.CreateKhmerTeaService(houseCenter + new Vector3(-0.15f, 0.01f, -0.15f));

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.TeaPourOffer;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.lookWorldPos = houseCenter + new Vector3(-0.10f, 0.92f, -1.10f);
                    cast.Bride.transform.SetPositionAndRotation(houseCenter + new Vector3(-0.55f, 0f, 0.55f), Quaternion.Euler(0f, 145f, 0f));
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.lookWorldPos = houseCenter + new Vector3(-0.10f, 0.92f, -1.10f);
                    cast.Groom.transform.SetPositionAndRotation(houseCenter + new Vector3(0.45f, 0f, 0.55f), Quaternion.Euler(0f, 200f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(houseCenter + new Vector3(-0.10f, 0f, -1.10f), Quaternion.Euler(0f, 5f, 0f));
                }
                cast.PlaceCoreGuestsInIndoorCircle(houseCenter, floorY: 23.70f, radius: 2.35f, startDeg: -160f, endDeg: -20f, KhmerAnimMode.SeatedFloorNormal, maxCount: 6);
            });

            // Clean elevated 3/4 side-over-shoulder arc (slow calm slide!)
            Vector3 s12P0 = houseCenter + new Vector3( 1.92f, 1.28f, -0.68f);
            Vector3 s12P1 = houseCenter + new Vector3( 1.68f, 1.24f, -0.22f);
            Vector3 s12P2 = houseCenter + new Vector3( 1.44f, 1.20f,  0.22f);
            Vector3 s12Look = houseCenter + new Vector3(-0.18f, 0.80f, -0.05f);
            yield return ctx.RunShot("S12_Event_TeaCeremony", 3.5f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s12P0, s12P1, s12P2, e);
                cam.SetLensTrack(46f, eye, s12Look, focusRange: 2.2f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, s12Look, Time.time, swayAmp: 0.004f, rollAmp: 0.09f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            if (teaSet) teaSet.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 4 — FIXED MORNING BRIDE WALK (SLOW CALM HERO ARC: MOTHER + BRIDE + 3 SUB-BRIDES!)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, 1.60f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S13_Anchor_BrideWalk_3", 2.8f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(1.60f, 0.20f, u); // Calm ~0.50 m/s walk!
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                Vector3 eye = new(Mathf.Lerp(-1.35f, -0.95f, e), gy + Mathf.Lerp(1.22f, 1.40f, e), leadZ - Mathf.Lerp(3.40f, 3.15f, e));
                Vector3 look = new(0.0f, gy + 1.32f, leadZ + 0.50f);
                cam.SetLensTrack(Mathf.Lerp(39f, 42f, e), eye, look, focusRange: 3.4f, bokehStrength: 0.32f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.005f, rollAmp: 0.09f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 4 — BONGVIL POPIL (SACRED CANDLE CIRCLE ORBIT AT SEN CHANG DAI)
            // =====================================================================
            GameObject popilFlame = null;
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyAfternoon();
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Bongvil Popil", "");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 0.45f; // Soft candlelight ambiance so golden silk & faces never blow out!
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.15f + Vector3.up * 2.0f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.30f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.30f - senRight * 0.44f, faceRoom);
                }
                if (cast.Mother)
                {
                    // Respectful wide seated floor circle (2.45m from couple — never crowding Bride & Groom!)
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.PopilPass;
                    cast.Mother.emotion = KhmerEmotion.Reverent;
                    Vector3 mDir = Quaternion.Euler(0f, 34f, 0f) * senOut;
                    Vector3 mp = senChangDaiPos + mDir * 2.45f; mp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                float[] popilCircleAngs = { -34f, -64f, 64f, -88f, 88f };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < popilCircleAngs.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    // Front elder passes the Popil candle; other relatives sit calmly & respectfully watching!
                    cast.CoreGuests[i].mode = (i == 0) ? KhmerAnimMode.PopilPass : KhmerAnimMode.SeatedFloorNormal;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Reverent;
                    Vector3 dir = Quaternion.Euler(0f, popilCircleAngs[i], 0f) * senOut;
                    Vector3 ep = senChangDaiPos + dir * 2.50f; ep.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - ep; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toC.normalized));
                }
                popilFlame = props.CreatePopilCandleHolder(senChangDaiPos + Vector3.up * 0.92f);
            });

            float senOutYaw = Mathf.Atan2(senOut.z, senOut.x) * Mathf.Rad2Deg;
            yield return ctx.RunShot("S14_Event_BongvilPopil", 3.6f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                float flameAng = Mathf.Lerp(-38f, 38f, e);
                if (popilFlame)
                {
                    Vector3 arcDir = Quaternion.Euler(0f, flameAng, 0f) * senOut;
                    Vector3 fp = senChangDaiPos + arcDir * 1.45f + Vector3.up * (0.86f + Mathf.Sin(u * 6f) * 0.018f);
                    popilFlame.transform.SetPositionAndRotation(fp, Quaternion.LookRotation((senChangDaiPos - fp).normalized));
                }
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(senChangDaiPos, 3.25f, 3.12f, senOutYaw - 12f, senOutYaw + 12f, 1.68f, 1.74f, e);
                Vector3 look = senChangDaiPos + Vector3.up * 0.85f;
                cam.SetLensTrack(34f, eye, look, focusRange: 3.4f, bokehStrength: 0.28f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            if (popilFlame) popilFlame.SetActive(false);
            indoorKey.intensity = 1.05f;
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 5 — FIXED MORNING OVER-THE-SHOULDER PAST GROOM TO APPROACHING BRIDE PARTY!
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, -2.80f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S15_Anchor_GroomOTS_Approach", 2.8f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(-2.80f, -4.20f, u); // Calm ~0.50 m/s walk!
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, MorningWeddingSection.WaitingGroomZ);
                Vector3 bPos = cast.Bride ? cast.Bride.transform.position : new Vector3(-0.24f, 20.90f, leadZ);
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = gPos + new Vector3(Mathf.Lerp(0.72f, 0.84f, e), 1.54f, Mathf.Lerp(-1.62f, -1.38f, e));
                Vector3 look = Vector3.Lerp(bPos + new Vector3(0.12f, 1.32f, 0.2f), bPos + new Vector3(0.06f, 1.34f, 0.1f), e);
                float focusDist = Mathf.Lerp(1.85f, Vector3.Distance(eye, look), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.50f)));
                cam.SetLens(46f, focusDist, focusRange: 2.6f, bokehStrength: 0.40f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.09f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 5 — CHONG DAI (AUTHENTIC WRIST-TYING AT SEN CHANG DAI!)
            // Bride & Groom sit directly on the ceremonial mat resting their wrists forward over twin golden
            // wrist-tying bolster pillows; Mother (woman) kneels on the floor RIGHT BESIDE Bride tying her wrist,
            // Elder (man) kneels on the floor RIGHT BESIDE Groom tying his wrist, and family sits down on the
            // floor in a respectful wide circle farther back around them!
            // =====================================================================
            GameObject chongDaiBowl = null;
            GameObject chongDaiPillows = null;
            Vector3 cdBrideSeatPos   = senChangDaiPos + senFwd * 0.24f + senRight * 0.48f; cdBrideSeatPos.y = 23.70f;
            Vector3 cdGroomSeatPos   = senChangDaiPos + senFwd * 0.24f - senRight * 0.48f; cdGroomSeatPos.y = 23.70f;
            Vector3 cdBridePillowPos = cdBrideSeatPos + senOut * 0.27f;
            Vector3 cdGroomPillowPos = cdGroomSeatPos + senOut * 0.27f;
            Vector3 brideLeftPillowWrist  = cdBridePillowPos + Vector3.up * 0.440f - senRight * 0.062f;
            Vector3 brideRightPillowWrist = cdBridePillowPos + Vector3.up * 0.440f + senRight * 0.062f;
            Vector3 groomLeftPillowWrist  = cdGroomPillowPos + Vector3.up * 0.440f - senRight * 0.064f;
            Vector3 groomRightPillowWrist = cdGroomPillowPos + Vector3.up * 0.440f + senRight * 0.064f;
            KhmerHumanAnimator chongDaiElder = (cast.CoreGuests.Count > 1) ? cast.CoreGuests[1] : null;

            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyAfternoon();
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Chong Dai", "");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.0f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.35f + Vector3.up * 2.15f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.ChongDaiReceive;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = cdBridePillowPos + Vector3.up * 0.44f;
                    // Both open palms physically resting directly ON TOP OF the crimson bolster pillow in front of her!
                    cast.Bride.holdLeftHandWorldPos  = brideLeftPillowWrist;
                    cast.Bride.holdRightHandWorldPos = brideRightPillowWrist;
                    cast.Bride.transform.SetPositionAndRotation(cdBrideSeatPos, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.ChongDaiReceive;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = cdGroomPillowPos + Vector3.up * 0.44f;
                    // Both open palms physically resting directly ON TOP OF the crimson bolster pillow in front of him!
                    cast.Groom.holdLeftHandWorldPos  = groomLeftPillowWrist;
                    cast.Groom.holdRightHandWorldPos = groomRightPillowWrist;
                    cast.Groom.transform.SetPositionAndRotation(cdGroomSeatPos, faceRoom);
                }

                // Ornate gold-and-crimson Chong Dai wrist-tying bolster pillows + visible crimson silk threads + silver bowl!
                chongDaiPillows = props.CreateChongDaiWristPillowsAndThreads(cdBridePillowPos, cdGroomPillowPos, faceRoom);
                chongDaiBowl    = props.CreateChongDaiBowl(senChangDaiPos + senOut * 0.56f + Vector3.up * 0.01f);

                // WOMAN (Mother) kneeling on the floor RIGHT BESIDE BRIDE tying the crimson thread directly over Bride's wrist!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.WristTieBless;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = cdBridePillowPos + senRight * 0.48f + senOut * 0.12f; mp.y = 23.70f;
                    Vector3 toWr = cdBridePillowPos - mp; toWr.y = 0f;
                    cast.Mother.lookWorldPos = brideRightPillowWrist;
                    cast.Mother.holdLeftHandWorldPos  = brideRightPillowWrist + Vector3.up * 0.036f - senOut * 0.028f;
                    cast.Mother.holdRightHandWorldPos = brideRightPillowWrist + Vector3.up * 0.042f + senOut * 0.028f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toWr.normalized));
                }

                // MAN (CoreGuests[1] — Elder Achar) kneeling on the floor RIGHT BESIDE GROOM tying his crimson wrist thread,
                // PLUS 5 other relatives sitting down on the floor in a respectful wide circle FARTHER BACK around them!
                float[] outerCircleAngs = { -78f, -48f, 48f, 78f, -104f };
                int circleSlot = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    if (i == 1)
                    {
                        g.gameObject.SetActive(true);
                        g.mode = KhmerAnimMode.WristTieBless;
                        g.emotion = KhmerEmotion.Joyful;
                        Vector3 ep = cdGroomPillowPos - senRight * 0.48f + senOut * 0.12f; ep.y = 23.70f;
                        Vector3 toWr = cdGroomPillowPos - ep; toWr.y = 0f;
                        g.lookWorldPos = groomLeftPillowWrist;
                        g.holdLeftHandWorldPos  = groomLeftPillowWrist + Vector3.up * 0.036f + senOut * 0.028f;
                        g.holdRightHandWorldPos = groomLeftPillowWrist + Vector3.up * 0.042f - senOut * 0.028f;
                        g.transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toWr.normalized));
                    }
                    else if (circleSlot < outerCircleAngs.Length)
                    {
                        g.gameObject.SetActive(true);
                        g.mode = KhmerAnimMode.SeatedFloorNormal;
                        g.emotion = KhmerEmotion.Joyful;
                        Vector3 dir = Quaternion.Euler(0f, outerCircleAngs[circleSlot++], 0f) * senOut;
                        Vector3 gp = senChangDaiPos + dir * 2.65f; gp.y = 23.70f;
                        Vector3 toC = (senChangDaiPos + senFwd * 0.10f) - gp; toC.y = 0f;
                        g.lookWorldPos = senChangDaiPos + Vector3.up * 0.72f;
                        g.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                    }
                    else
                    {
                        g.gameObject.SetActive(false);
                    }
                }
            });

            // Clean unobstructed elevated 3/4 front arc clearly showcasing hands resting on pillows & wrists being tied!
            Vector3 s16P0 = senChangDaiPos + senOut * 2.68f + senRight * 0.52f + Vector3.up * 1.54f;
            Vector3 s16P1 = senChangDaiPos + senOut * 2.74f + Vector3.up * 1.56f;
            Vector3 s16P2 = senChangDaiPos + senOut * 2.64f - senRight * 0.52f + Vector3.up * 1.54f;
            Vector3 s16Look = senChangDaiPos + senOut * 0.22f + Vector3.up * 0.62f;
            yield return ctx.RunShot("S16_Event_ChongDai", 3.8f, (u, dt) =>
            {
                // Gentle live crimson-thread knotting motion directly over Bride & Groom's pillow-supported wrists!
                float knot = Mathf.Sin(Time.time * 3.0f);
                float knotCos = Mathf.Cos(Time.time * 3.0f);
                if (cast.Mother)
                {
                    cast.Mother.holdLeftHandWorldPos  = brideRightPillowWrist + Vector3.up * (0.036f + knot * 0.008f) - senOut * (0.026f + knotCos * 0.010f);
                    cast.Mother.holdRightHandWorldPos = brideRightPillowWrist + Vector3.up * (0.042f - knot * 0.008f) + senOut * (0.026f + knotCos * 0.012f);
                }
                if (chongDaiElder)
                {
                    chongDaiElder.holdLeftHandWorldPos  = groomLeftPillowWrist + Vector3.up * (0.036f - knot * 0.008f) + senOut * (0.026f + knotCos * 0.010f);
                    chongDaiElder.holdRightHandWorldPos = groomLeftPillowWrist + Vector3.up * (0.042f + knot * 0.008f) - senOut * (0.026f + knotCos * 0.012f);
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s16P0, s16P1, s16P2, e);
                cam.SetLensTrack(Mathf.Lerp(37f, 40f, e), eye, s16Look, focusRange: 2.8f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, s16Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            cast.ClearAllHandHolds();
            if (chongDaiBowl) chongDaiBowl.SetActive(false);
            if (chongDaiPillows) chongDaiPillows.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 6 — FIXED MORNING BRIDE WALK (SLOW CALM EMOTIONAL GLIDE)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, -6.50f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S17_Anchor_BrideWalk_4", 2.7f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(-6.50f, -7.85f, u); // Calm ~0.50 m/s walk!
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                Vector3 eye = new(Mathf.Lerp(1.08f, 0.78f, e), gy + 1.46f, leadZ - Mathf.Lerp(2.85f, 2.60f, e));
                Vector3 look = new(0.0f, gy + 1.36f, leadZ + 0.25f);
                cam.SetLensTrack(Mathf.Lerp(49f, 52f, e), eye, look, focusRange: 2.8f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 6 — PKA SLA -> BACH PKA FLOWER SHOWER
            // Family sits calmly & normally first (SeatedFloorNormal, NO action),
            // then at Bach Pka ALL seated guests joyfully throw Pka Sla blossoms toward Bride & Groom!
            // =====================================================================
            GameObject petalShower = null;
            GameObject bachPkaThrowBurst = null;
            var pkaThrowerRoots = new System.Collections.Generic.List<Transform>(6);
            bool bachPkaTriggered = false;
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyGoldenHour();
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Pka Sla", "");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 0.95f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.35f + Vector3.up * 2.10f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f + senRight * 0.46f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f - senRight * 0.46f, faceRoom);
                }
                if (cast.Mother)
                {
                    // Start sitting completely calmly (SeatedFloorNormal) — NO action until Bach Pka!
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.SeatedFloorNormal;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mDir = Quaternion.Euler(0f, 44f, 0f) * senOut;
                    Vector3 mp = senChangDaiPos + mDir * 2.55f; mp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                    pkaThrowerRoots.Add(cast.Mother.transform);
                }
                float[] pkaCircleAngs = { -44f, -72f, 72f, -96f, 96f };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < pkaCircleAngs.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    // Start sitting completely calmly (SeatedFloorNormal) — NO action until Bach Pka!
                    cast.CoreGuests[i].mode = KhmerAnimMode.SeatedFloorNormal;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Joyful;
                    Vector3 dirOut = Quaternion.Euler(0f, pkaCircleAngs[i], 0f) * senOut;
                    Vector3 gp = senChangDaiPos + dirOut * 2.60f; gp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - gp; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                    pkaThrowerRoots.Add(cast.CoreGuests[i].transform);
                }
            });

            Vector3 s18P0 = senChangDaiPos + senOut * 3.18f + senRight * 0.62f + Vector3.up * 1.58f;
            Vector3 s18P1 = senChangDaiPos + senOut * 3.26f + Vector3.up * 1.62f;
            Vector3 s18P2 = senChangDaiPos + senOut * 3.12f - senRight * 0.62f + Vector3.up * 1.60f;
            Vector3 s18Look = senChangDaiPos + Vector3.up * 0.92f;
            yield return ctx.RunShot("S18_Event_PkaSlaShower", 4.4f, (u, dt) =>
            {
                // At u >= 0.26 -> BACH PKA! Every seated family member throws Pka Sla blossoms toward Bride & Groom!
                if (!bachPkaTriggered && u >= 0.26f)
                {
                    bachPkaTriggered = true;
                    ctx.SetBanner("", "Bach Pka", "");
                    if (cast.Mother) cast.Mother.mode = KhmerAnimMode.BachPkaThrowSeated;
                    for (int i = 0; i < 5 && i < cast.CoreGuests.Count; i++)
                        if (cast.CoreGuests[i] && cast.CoreGuests[i].gameObject.activeSelf)
                            cast.CoreGuests[i].mode = KhmerAnimMode.BachPkaThrowSeated;

                    bachPkaThrowBurst = props.CreateBachPkaThrownPetals(pkaThrowerRoots.ToArray(), senChangDaiPos + senFwd * 0.25f + Vector3.up * 0.65f);
                    petalShower = props.CreatePkaSlaPetalShower(senChangDaiPos + Vector3.up * 1.75f);
                }

                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s18P0, s18P1, s18P2, e);
                cam.SetLensTrack(34f, eye, s18Look, focusRange: 3.4f, bokehStrength: 0.26f);
                cam.SetCinemaPose(eye, s18Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            if (petalShower) petalShower.SetActive(false);
            if (bachPkaThrowBurst) bachPkaThrowBurst.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 7 — FIXED MORNING GROOM REACTION AS BRIDE ARRIVES JUST AHEAD
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, -10.60f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S19_Anchor_GroomWait_2", 2.4f, (u, dt) =>
            {
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, Mathf.Lerp(-10.60f, -11.65f, u), stageFlankingGuests: false, time: Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, MorningWeddingSection.WaitingGroomZ);
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : gPos + Vector3.up * 1.56f;
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(gPos, 1.52f, 1.38f, 96f, 86f, 1.54f, 1.56f, e);
                cam.SetLensTrack(Mathf.Lerp(82f, 86f, e), eye, gHead + Vector3.up * 0.02f, focusRange: 0.90f, bokehStrength: 0.56f);
                cam.SetCinemaPose(eye, gHead + Vector3.up * 0.02f, Time.time, swayAmp: 0.003f, rollAmp: 0.06f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 7 — TONG SBAI (SIT -> HALF CIRCLE! NATURAL SWORD HOLD & LIVE DRAPED SBAI!)
            // =====================================================================
            GameObject brideSbai = null;
            GameObject groomDav = null;

            // Short clean SIT -> HALF-CIRCLE arc starting RIGHT FROM their sitting cushions at Sen Chang Dai!
            Vector3[] tongSbaiPath =
            {
                senChangDaiPos + senFwd * 0.25f + senRight * 0.42f, // Exact Bride sitting spot on the mat!
                senChangDaiPos + senOut * 0.85f + senRight * 0.82f, // Stepping smoothly off the mat
                senChangDaiPos + senOut * 1.48f + senRight * 0.18f, // Graceful front curve
                senChangDaiPos + senOut * 1.35f - senRight * 0.72f, // Clean HALF-CIRCLE completion!
            };
            for (int k = 0; k < tongSbaiPath.Length; k++) tongSbaiPath[k].y = 23.70f;
            float tongSbaiLen = CinematicCameraRig.MeasureSplineLength(tongSbaiPath);

            void PlaceTongSbaiCouple(float brideDistS)
            {
                Vector3 bPos = CinematicCameraRig.SampleSplineAtDistance(tongSbaiPath, brideDistS, out Vector3 bFwd);
                bPos.y = 23.70f; bFwd.y = 0f; if (bFwd.sqrMagnitude < 1e-4f) bFwd = senOut; else bFwd.Normalize();

                // Groom walks comfortably 0.62m behind Bride so his left hand naturally holds her draped golden Sbai!
                float groomDistS = Mathf.Max(0.02f, brideDistS - 0.62f);
                Vector3 gPos = CinematicCameraRig.SampleSplineAtDistance(tongSbaiPath, groomDistS, out Vector3 gFwd);
                if (brideDistS < 0.62f)
                {
                    float joinT = Mathf.Clamp01(brideDistS / 0.62f);
                    Vector3 groomSeat = senChangDaiPos + senFwd * 0.25f - senRight * 0.46f;
                    gPos = Vector3.Lerp(groomSeat, gPos, Mathf.SmoothStep(0f, 1f, joinT));
                    gFwd = (bPos - gPos); gFwd.y = 0f;
                }
                gPos.y = 23.70f; gFwd.y = 0f; if (gFwd.sqrMagnitude < 1e-4f) gFwd = bFwd; else gFwd.Normalize();
                Vector3 gRight = Vector3.Cross(Vector3.up, gFwd).normalized;

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.mode = KhmerAnimMode.WalkNatural;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.holdRightHandTarget = null;
                    cast.Bride.holdLeftHandTarget = null;
                    cast.Bride.holdRightHandWorldPos = null;
                    cast.Bride.holdLeftHandWorldPos = null;
                    cast.Bride.transform.SetPositionAndRotation(bPos, Quaternion.LookRotation(bFwd));
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.holdLeftHandTarget = null;
                    cast.Groom.holdRightHandTarget = null;
                    // Natural relaxed bent-elbow holds (NO over-reach or awkward arm twist!):
                    // - RIGHT hand rests comfortably forward of right hip holding the royal golden Dav sword hilt!
                    // - LEFT hand rests comfortably forward-left holding Bride's live gravity-draped golden Sbai!
                    float walkBreath = Mathf.Sin(Time.time * 2.2f) * 0.010f;
                    cast.Groom.holdRightHandWorldPos = gPos + gFwd * 0.28f + gRight * 0.24f + Vector3.up * (1.02f + walkBreath);
                    cast.Groom.holdLeftHandWorldPos  = gPos + gFwd * 0.34f - gRight * 0.16f + Vector3.up * (1.05f - walkBreath);
                    cast.Groom.lookWorldPos = bPos + Vector3.up * 1.45f;
                    cast.Groom.transform.SetPositionAndRotation(gPos, Quaternion.LookRotation(gFwd));
                }
            }

            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyGoldenHour();
                ctx.Audio.PlayFlashbackPulse(0.22f);
                ctx.SetBanner("", "Tong Sbai", "");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.0f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.4f + Vector3.up * 2.10f;
                if (cast.Bride && cast.Groom)
                    brideSbai = props.CreateBrideSbaiSash(cast.Bride.transform, cast.Groom.transform);
                if (cast.Groom)
                    groomDav = props.CreateRoyalKhmerDav(cast.Groom.transform);

                // Family sits calmly & warmly on the wooden floor watching Tong Sbai!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.SeatedFloorNormal;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mDir = Quaternion.Euler(0f, 52f, 0f) * senOut;
                    Vector3 mp = senChangDaiPos + mDir * 2.85f; mp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                float[] cheerAngs = { -52f, -82f, 82f };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < cheerAngs.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.SeatedFloorNormal;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Joyful;
                    Vector3 d = Quaternion.Euler(0f, cheerAngs[i], 0f) * senOut;
                    Vector3 gp = senChangDaiPos + d * 2.90f; gp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - gp; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                }
                PlaceTongSbaiCouple(0.35f);
            });

            Vector3 s20P0 = senChangDaiPos + senOut * 3.55f + senRight * 0.65f + Vector3.up * 1.56f;
            Vector3 s20P1 = senChangDaiPos + senOut * 3.65f + Vector3.up * 1.58f;
            Vector3 s20P2 = senChangDaiPos + senOut * 3.48f - senRight * 0.65f + Vector3.up * 1.56f;
            bool s20ForeshadowFired = false;
            yield return ctx.RunShot("S20_Event_TongSbai_GroomGrabsBride", 4.2f, (u, dt) =>
            {
                // Razor-subtle supernatural whisper + micro lens shudder right before the 90-degree Entrance Sompeah -> 4s dark hold!
                if (!s20ForeshadowFired && u > 0.72f && ctx.Config.horrorForeshadowing > 0.05f)
                {
                    s20ForeshadowFired = true;
                    ctx.Audio.PlayWhisper(0.24f * ctx.Config.horrorForeshadowing);
                    cam.TriggerImpulse(0.012f * ctx.Config.horrorForeshadowing, -0.75f, 2.4f);
                }
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                // Slow graceful walk starting right from their sitting mat -> half-circle (~0.55 m/s)!
                PlaceTongSbaiCouple(Mathf.Lerp(0.18f, tongSbaiLen - 0.10f, e));
                Vector3 mid = (cast.Bride && cast.Groom)
                    ? 0.5f * (cast.Bride.transform.position + cast.Groom.transform.position) + Vector3.up * 1.22f
                    : senChangDaiPos + Vector3.up * 1.22f;
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s20P0, s20P1, s20P2, e);
                cam.SetLensTrack(Mathf.Lerp(33f, 35f, e), eye, mid, focusRange: 3.8f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, mid, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: FlashbackFadeIn, fadeOutDur: FlashbackFadeOut, horrorFlashback: true);
            if (cast.Groom)
            {
                cast.Groom.holdLeftHandTarget = null;
                cast.Groom.holdRightHandTarget = null;
                cast.Groom.holdLeftHandWorldPos = null;
                cast.Groom.holdRightHandWorldPos = null;
            }
            if (groomDav) groomDav.SetActive(false);
            if (brideSbai) brideSbai.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // CLIMAX AT ENTRANCE — BRIDE & GROOM SOMPEAH EACH OTHER AT EXACT 90-DEGREE ANGLE!
            // Placed right inside the wide-open red-carpet entrance corridor (z = -12.30, 1.70m clear
            // of the front wooden archway columns at z = -14.00 and 2.50m clear of the welcome easel!).
            // Camera locks at an EXACT 90.0-degree perpendicular side profile (z = -12.30, x = +2.40 -> +2.16),
            // showing Groom cleanly on the LEFT and Bride cleanly on the RIGHT performing upright Sompeah
            // directly to each other before cutting to a 4-second pure black hold into Evening!
            // =====================================================================
            const float archThresholdZ = -12.30f; // Wide-open red-carpet entrance corridor (100% clear of z=-14.0 pillars!)
            float archY = CinematicCameraRig.GroundHeightAt(0.0f, archThresholdZ, SiteLayout.HillElevation) + 0.02f;
            Vector3 sompeahCenter   = new(0.0f, archY, archThresholdZ);
            Vector3 groomOutsidePos = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, archThresholdZ - 0.74f, SiteLayout.HillElevation) + 0.02f, archThresholdZ - 0.74f);
            Vector3 brideInsidePos  = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, archThresholdZ + 0.74f, SiteLayout.HillElevation) + 0.02f, archThresholdZ + 0.74f);

            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplySunrise();
                ctx.Audio.PlayPhlengKar(0.42f);
                ctx.Audio.DuckAmbience(0.10f);
                ctx.SetBanner("", "Sompeah", "");

                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = brideInsidePos + Vector3.up * 1.44f;
                    cast.Groom.transform.SetPositionAndRotation(groomOutsidePos, Quaternion.identity); // Facing North (+Z) into archway!
                }
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = groomOutsidePos + Vector3.up * 1.50f;
                    cast.Bride.transform.SetPositionAndRotation(brideInsidePos, Quaternion.Euler(0f, 180f, 0f)); // Facing South (-Z) out through archway!
                }
                if (cast.Mother)
                {
                    // Kept softly on the far (-X) side deeper inside marquee, completely clear of the +X 90-degree camera!
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.SampeahBow;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = new(-1.25f, archY, archThresholdZ + 2.65f);
                    cast.Mother.lookWorldPos = sompeahCenter + Vector3.up * 1.42f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, 162f, 0f));
                }
                // 3 Sub-Brides standing gracefully deeper inside the marquee on the far side in soft golden bokeh
                Vector3[] sbPos =
                {
                    new(-1.15f, archY, archThresholdZ + 3.55f),
                    new(-0.35f, archY, archThresholdZ + 3.85f),
                    new( 0.45f, archY, archThresholdZ + 4.25f),
                };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    int sbSlot = System.Array.IndexOf(MorningWeddingSection.SubBrideIndices, i);
                    if (sbSlot >= 0)
                    {
                        var sb = cast.CoreGuests[i];
                        sb.gameObject.SetActive(true);
                        sb.mode = KhmerAnimMode.SampeahBow;
                        sb.emotion = KhmerEmotion.Joyful;
                        Vector3 p = sbPos[sbSlot]; p.y = CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                        Vector3 toC = sompeahCenter - p; toC.y = 0f;
                        sb.lookWorldPos = sompeahCenter + Vector3.up * 1.42f;
                        sb.transform.SetPositionAndRotation(p, Quaternion.LookRotation(toC.normalized));
                    }
                    else
                    {
                        cast.CoreGuests[i].gameObject.SetActive(false);
                    }
                }
            });

            // EXACT 90.0-DEGREE PERPENDICULAR SIDE-PROFILE CAMERA AT THE WEDDING ENTRANCE!
            // Strictly on z = archThresholdZ (-12.30), looking pure -X (100% clear of all archway columns!):
            //   - Left third  = Groom (facing right/+Z) performing upright Sompeah
            //   - Right third = Bride (facing left/-Z) performing upright Sompeah
            Vector3 spP0 = new(2.40f, archY + 1.32f, archThresholdZ);
            Vector3 spP1 = new(2.28f, archY + 1.33f, archThresholdZ);
            Vector3 spP2 = new(2.16f, archY + 1.34f, archThresholdZ);
            Vector3 spLook = sompeahCenter + Vector3.up * 1.32f;
            yield return ctx.RunShot("S21_Climax_BrideGroomSompeah", 4.6f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(spP0, spP1, spP2, e);
                cam.SetLensTrack(Mathf.Lerp(32f, 35f, e), eye, spLook, focusRange: 2.2f, bokehStrength: 0.36f);
                cam.SetCinemaPose(eye, spLook, Time.time, swayAmp: 0.002f, rollAmp: 0.05f);
            }, fadeInDur: 0.16f, fadeOutDur: 0.24f);
        }
    }
}
