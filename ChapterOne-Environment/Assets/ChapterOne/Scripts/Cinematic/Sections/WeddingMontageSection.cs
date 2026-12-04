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

        // Fast snappy Clayface-style black fades paired with calm, slow cinema camera & character speeds!
        const float BeatBlack = 0.08f;
        const float BeatFadeIn = 0.12f;
        const float BeatFadeOut = 0.12f;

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
            // EVENT 1 — SIEN DOAN TAA (ANCESTOR CEREMONY INSIDE STILT HOUSE)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.36f);
                ctx.Audio.DuckAmbience(0.08f);
                ctx.SetBanner("7:15 AM  ·  MORNING CEREMONY", "SIEN DOAN TAA — Honoring Ancestors",
                    "Kneeling before the family altar, Bopha and Vanna honor their ancestors with an upright Sompeah.");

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
                    Vector3 ep = houseCenter + right * lat - toAltar.normalized * 1.90f; ep.y = 23.70f;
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
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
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
                ctx.SetBanner("8:15 AM  ·  MORNING CEREMONY", "GAAT SAH — Hair-Cutting Blessing",
                    "Flanked by six attendants on the ceremony stage, Mother and elders bless Bopha and Vanna with golden scissors and comb.");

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
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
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
                ctx.SetBanner("9:45 AM  ·  MORNING CEREMONY", "TRADITIONAL TEA CEREMONY",
                    "Bopha and Vanna serve ceremonial tea to Mother and elders inside the family home.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = new Vector3(-1.35f, 25.65f, 19.60f);
                teaSet = props.CreateKhmerTeaService(houseCenter + new Vector3(-0.15f, 0.01f, -0.15f));

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.TeaPourOffer;
                    cast.Bride.emotion = KhmerEmotion.Reverent;
                    cast.Bride.transform.SetPositionAndRotation(houseCenter + new Vector3(-0.55f, 0f, 0.55f), Quaternion.Euler(0f, 145f, 0f));
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Reverent;
                    cast.Groom.transform.SetPositionAndRotation(houseCenter + new Vector3(0.45f, 0f, 0.55f), Quaternion.Euler(0f, 200f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.KneelSampeah;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(houseCenter + new Vector3(-0.10f, 0f, -1.10f), Quaternion.Euler(0f, 5f, 0f));
                }
                cast.PlaceCoreGuestsInIndoorCircle(houseCenter, floorY: 23.70f, radius: 2.35f, startDeg: -160f, endDeg: -20f, KhmerAnimMode.KneelSampeah, maxCount: 6);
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
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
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
                ctx.SetBanner("1:30 PM  ·  AFTERNOON CEREMONY", "BONGVIL POPIL — Passing the Sacred Flame",
                    "Seated elders pass the glowing brass Popil flame clockwise around Bopha and Vanna.");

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
                    cast.CoreGuests[i].mode = KhmerAnimMode.PopilPass;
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
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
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
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyAfternoon();
                ctx.SetBanner("2:30 PM  ·  AFTERNOON CEREMONY", "CHONG DAI — Sacred Wrist-Tying",
                    "Kneeling beside Bopha and Vanna at the pillows, Mother and Elder tie crimson blessing threads onto their wrists.");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.0f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.35f + Vector3.up * 2.15f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                Vector3 brideSeatPos = senChangDaiPos + senFwd * 0.28f + senRight * 0.48f; brideSeatPos.y = 23.70f;
                Vector3 groomSeatPos = senChangDaiPos + senFwd * 0.28f - senRight * 0.48f; groomSeatPos.y = 23.70f;
                Vector3 bridePillowPos = brideSeatPos + senOut * 0.34f;
                Vector3 groomPillowPos = groomSeatPos + senOut * 0.34f;

                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.ChongDaiReceive;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.lookWorldPos = bridePillowPos + Vector3.up * 0.35f;
                    cast.Bride.transform.SetPositionAndRotation(brideSeatPos, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.ChongDaiReceive;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.lookWorldPos = groomPillowPos + Vector3.up * 0.35f;
                    cast.Groom.transform.SetPositionAndRotation(groomSeatPos, faceRoom);
                }

                // Ornate gold-and-crimson Chong Dai wrist-tying bolster pillows + visible crimson silk threads + silver bowl!
                chongDaiPillows = props.CreateChongDaiWristPillowsAndThreads(bridePillowPos, groomPillowPos, faceRoom);
                chongDaiBowl    = props.CreateChongDaiBowl(senChangDaiPos + senOut * 0.56f + Vector3.up * 0.01f);

                // WOMAN (Mother) kneeling on the floor RIGHT BESIDE BRIDE tying her crimson wrist thread!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.WristTieBless;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = bridePillowPos + senRight * 0.50f + senOut * 0.10f; mp.y = 23.70f;
                    Vector3 toWr = bridePillowPos - mp; toWr.y = 0f;
                    cast.Mother.lookWorldPos = bridePillowPos + Vector3.up * 0.44f;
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
                        Vector3 ep = groomPillowPos - senRight * 0.50f + senOut * 0.10f; ep.y = 23.70f;
                        Vector3 toWr = groomPillowPos - ep; toWr.y = 0f;
                        g.lookWorldPos = groomPillowPos + Vector3.up * 0.44f;
                        g.transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toWr.normalized));
                    }
                    else if (circleSlot < outerCircleAngs.Length)
                    {
                        g.gameObject.SetActive(true);
                        g.mode = KhmerAnimMode.KneelSampeah;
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

            // Clean unobstructed elevated 3/4 front arc (slow calm camera movement!)
            Vector3 s16P0 = senChangDaiPos + senOut * 2.80f + senRight * 0.55f + Vector3.up * 1.58f;
            Vector3 s16P1 = senChangDaiPos + senOut * 2.86f + Vector3.up * 1.60f;
            Vector3 s16P2 = senChangDaiPos + senOut * 2.76f - senRight * 0.55f + Vector3.up * 1.58f;
            Vector3 s16Look = senChangDaiPos + senOut * 0.18f + Vector3.up * 0.68f;
            yield return ctx.RunShot("S16_Event_ChongDai", 3.8f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s16P0, s16P1, s16P2, e);
                cam.SetLensTrack(Mathf.Lerp(37f, 40f, e), eye, s16Look, focusRange: 2.8f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, s16Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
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
            // EVENT 6 — PKA SLA FLOWER SHOWER (EVERYONE SEATED ON FLOOR IN WIDE RESPECTFUL CIRCLE!)
            // =====================================================================
            GameObject petalShower = null;
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyGoldenHour();
                ctx.SetBanner("3:30 PM  ·  AFTERNOON CEREMONY", "PKA SLA — Ceremonial Flower Shower",
                    "Seated in a joyful circle around the couple, family showers golden-white Pka Sla blossoms over Bopha and Vanna.");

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
                    // Mother seated gracefully down on the wooden floor in the wide circle (radius 2.55m — NEVER standing in front of camera!)
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.BlessingReachSeated;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mDir = Quaternion.Euler(0f, 44f, 0f) * senOut;
                    Vector3 mp = senChangDaiPos + mDir * 2.55f; mp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                float[] pkaCircleAngs = { -44f, -72f, 72f, -96f, 96f };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < pkaCircleAngs.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.BlessingReachSeated;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Joyful;
                    Vector3 dirOut = Quaternion.Euler(0f, pkaCircleAngs[i], 0f) * senOut;
                    Vector3 gp = senChangDaiPos + dirOut * 2.60f; gp.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - gp; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                }
                petalShower = props.CreatePkaSlaPetalShower(senChangDaiPos + Vector3.up * 1.75f);
            });

            Vector3 s18P0 = senChangDaiPos + senOut * 3.18f + senRight * 0.62f + Vector3.up * 1.58f;
            Vector3 s18P1 = senChangDaiPos + senOut * 3.26f + Vector3.up * 1.62f;
            Vector3 s18P2 = senChangDaiPos + senOut * 3.12f - senRight * 0.62f + Vector3.up * 1.60f;
            Vector3 s18Look = senChangDaiPos + Vector3.up * 0.92f;
            yield return ctx.RunShot("S18_Event_PkaSlaShower", 3.7f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s18P0, s18P1, s18P2, e);
                cam.SetLensTrack(34f, eye, s18Look, focusRange: 3.4f, bokehStrength: 0.26f);
                cam.SetCinemaPose(eye, s18Look, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
            if (petalShower) petalShower.SetActive(false);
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
            // EVENT 7 — TONG SBAI (SIT -> HALF CIRCLE ONLY! CALM, SHORT & GRACEFUL!)
            // =====================================================================
            GameObject brideSbai = null;
            Transform sbaiGrabPoint = null;
            GameObject groomDav = null;
            Transform davHiltGrip = null;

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

                // Groom starts at his exact sitting spot (-0.75m behind Bride along the exact same departure path!)
                float groomDistS = Mathf.Max(0.02f, brideDistS - 0.74f);
                Vector3 gPos = CinematicCameraRig.SampleSplineAtDistance(tongSbaiPath, groomDistS, out Vector3 gFwd);
                if (brideDistS < 0.74f)
                {
                    // Smooth blend from Groom's exact sitting cushion (-senRight * 0.46) directly behind Bride!
                    float joinT = Mathf.Clamp01(brideDistS / 0.74f);
                    Vector3 groomSeat = senChangDaiPos + senFwd * 0.25f - senRight * 0.46f;
                    gPos = Vector3.Lerp(groomSeat, gPos, Mathf.SmoothStep(0f, 1f, joinT));
                    gFwd = (bPos - gPos); gFwd.y = 0f;
                }
                gPos.y = 23.70f; gFwd.y = 0f; if (gFwd.sqrMagnitude < 1e-4f) gFwd = bFwd; else gFwd.Normalize();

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
                    cast.Groom.holdLeftHandWorldPos = null;
                    cast.Groom.holdRightHandWorldPos = null;
                    // EXACT Photo 8 carry: RIGHT hand holds golden Dav sword (camera-facing side!), LEFT hand grabs Bride's trailing golden Sbai!
                    cast.Groom.holdRightHandTarget = davHiltGrip;
                    cast.Groom.holdLeftHandTarget  = sbaiGrabPoint;
                    cast.Groom.lookWorldPos = bPos + Vector3.up * 1.45f;
                    cast.Groom.transform.SetPositionAndRotation(gPos, Quaternion.LookRotation(gFwd));
                }
            }

            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyGoldenHour();
                ctx.SetBanner("4:15 PM  ·  TONG SBAI CEREMONY", "HOLDING THE DAV & GOLDEN SBAI",
                    "Rising from their ceremony mat, Vanna holds his golden Dav sword and Bopha's golden Sbai as she leads him in a joyful circle.");

                indoorKeyGo.SetActive(true);
                indoorKey.intensity = 1.0f;
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.4f + Vector3.up * 2.10f;
                if (cast.Bride)
                    brideSbai = props.CreateBrideSbaiSash(cast.Bride.transform, out sbaiGrabPoint);
                if (cast.Groom)
                    groomDav = props.CreateRoyalKhmerDav(cast.Groom.transform, out davHiltGrip);

                // Family sits warmly down on the wooden floor in a wide respectful circle clapping & cheering!
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.ClapCheerSeated;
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
                    cast.CoreGuests[i].mode = KhmerAnimMode.ClapCheerSeated;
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
            yield return ctx.RunShot("S20_Event_TongSbai_GroomGrabsBride", 4.2f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.16f);
                // Slow graceful walk starting right from their sitting mat -> half-circle (~0.55 m/s)!
                PlaceTongSbaiCouple(Mathf.Lerp(0.18f, tongSbaiLen - 0.10f, e));
                Vector3 mid = (cast.Bride && cast.Groom)
                    ? 0.5f * (cast.Bride.transform.position + cast.Groom.transform.position) + Vector3.up * 1.22f
                    : senChangDaiPos + Vector3.up * 1.22f;
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s20P0, s20P1, s20P2, e);
                cam.SetLensTrack(Mathf.Lerp(33f, 35f, e), eye, mid, focusRange: 3.8f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, mid, Time.time, swayAmp: 0.004f, rollAmp: 0.08f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
            if (cast.Groom)
            {
                cast.Groom.holdLeftHandTarget = null;
                cast.Groom.holdRightHandTarget = null;
            }
            if (groomDav) groomDav.SetActive(false);
            if (brideSbai) brideSbai.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // CLIMAX OF MONTAGE — BRIDE INSIDE & GROOM OUTSIDE ENTRANCE ARCHWAY SOMPEAH!
            // Groom stands OUTSIDE the floral entrance archway (z = -14.85, facing North +Z)
            // and Bride stands INSIDE the floral entrance archway (z = -13.15, facing South -Z),
            // both upright (NO whole-body or belly bending) framed cleanly waist/belly-to-top!
            // =====================================================================
            const float archThresholdZ = SiteLayout.RoofFront; // -14.0m exact entrance archway line
            float archY = CinematicCameraRig.GroundHeightAt(0.0f, archThresholdZ, SiteLayout.HillElevation) + 0.02f;
            Vector3 sompeahCenter = new(0.0f, archY, archThresholdZ);
            Vector3 groomOutsidePos = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, archThresholdZ - 0.85f, SiteLayout.HillElevation) + 0.02f, archThresholdZ - 0.85f);
            Vector3 brideInsidePos  = new(0.0f, CinematicCameraRig.GroundHeightAt(0.0f, archThresholdZ + 0.85f, SiteLayout.HillElevation) + 0.02f, archThresholdZ + 0.85f);

            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplySunrise();
                ctx.Audio.PlayPhlengKar(0.42f);
                ctx.Audio.DuckAmbience(0.10f);
                ctx.SetBanner("UNITED AT THE THRESHOLD", "SOMPEAH — Bride & Groom",
                    "Vanna stands outside the floral entrance archway and Bopha inside, offering a graceful upright Sompeah.");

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
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.SampeahBow;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    Vector3 mp = new(1.25f, archY, archThresholdZ + 2.45f);
                    cast.Mother.lookWorldPos = sompeahCenter + Vector3.up * 1.42f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, -162f, 0f));
                }
                // 3 Sub-Brides standing gracefully inside the marquee behind Bopha in soft golden bokeh
                Vector3[] sbPos =
                {
                    new( 0.85f, archY, archThresholdZ + 3.25f),
                    new(-0.85f, archY, archThresholdZ + 3.30f),
                    new( 0.05f, archY, archThresholdZ + 4.10f),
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

            // Clean waist/belly-to-top curved hero arc strictly inside the wide-open red carpet aisle
            // (100% clear of the left entrance photo easel & archway posts!):
            // Left rule-of-thirds = Groom OUTSIDE entrance; Right rule-of-thirds = Bride INSIDE entrance!
            Vector3 spP0 = new(-1.46f, archY + 1.38f, archThresholdZ - 2.05f);
            Vector3 spP1 = new(-1.54f, archY + 1.40f, archThresholdZ - 1.55f);
            Vector3 spP2 = new(-1.48f, archY + 1.41f, archThresholdZ - 1.05f);
            Vector3 spLook = sompeahCenter + Vector3.up * 1.38f;
            yield return ctx.RunShot("S21_Climax_BrideGroomSompeah", 4.6f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.20f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(spP0, spP1, spP2, e);
                cam.SetLensTrack(Mathf.Lerp(41f, 44f, e), eye, spLook, focusRange: 2.2f, bokehStrength: 0.42f);
                cam.SetCinemaPose(eye, spLook, Time.time, swayAmp: 0.003f, rollAmp: 0.07f);
            }, fadeInDur: 0.14f, fadeOutDur: 0.18f);
        }
    }
}
