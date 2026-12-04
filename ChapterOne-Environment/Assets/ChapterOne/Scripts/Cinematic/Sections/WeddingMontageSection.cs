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

        const float BeatBlack = 0.13f;
        const float BeatFadeIn = 0.24f;
        const float BeatFadeOut = 0.22f;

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

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_AncestorsAndHaircut());
            // Clean headroom framing showing Groom & Bride's full kneeling royal silhouettes & ancestor altar!
            Vector3 s8P0 = new(-2.55f, 24.96f, 21.65f);
            Vector3 s8P1 = new(-1.35f, 25.04f, 22.00f);
            Vector3 s8P2 = new(-0.15f, 24.96f, 21.55f);
            Vector3 s8Look = houseCenter + new Vector3(-0.08f, 0.98f, 0.26f);
            yield return ctx.RunShot("S08_Event_SienDoanTaa", 2.7f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s8P0, s8P1, s8P2, e);
                cam.SetLensTrack(Mathf.Lerp(35f, 40f, e), eye, s8Look, focusRange: 2.5f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, s8Look, Time.time, swayAmp: 0.007f, rollAmp: 0.16f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 2 — FIXED MORNING BRIDE WALK (MOTHER HOLDING HAND BESIDE + 3 SUB-BRIDES BEHIND!)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                ctx.Audio.PlayCrowdAmbience(0.14f);
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, 5.40f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S09_Anchor_BrideWalk_2", 2.1f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(5.40f, 3.70f, u);
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.10f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                // Flexible right-side 3/4 diagonal Steadicam sweep clearly framing Mother's clasped hand, Bride & 3 Sub-Brides!
                Vector3 eye = new(Mathf.Lerp(1.65f, 1.10f, e), gy + Mathf.Lerp(1.42f, 1.50f, e), leadZ - Mathf.Lerp(3.35f, 2.85f, e));
                Vector3 look = new(0.02f, gy + 1.32f, leadZ + 0.45f);
                cam.SetLensTrack(Mathf.Lerp(44f, 50f, e), eye, look, focusRange: 3.2f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.009f, rollAmp: 0.18f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 2 — GAAT SAH (HAIR-CUTTING BLESSING ON THE 6-CHAIR STAGE)
            // =====================================================================
            Vector3 stageCenter = new(13.20f, 21.24f, 2.15f);
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyLateMorning();
                ctx.Audio.PlayPhlengKar(0.38f);
                ctx.Audio.PlayCrowdAmbience(0.16f);
                ctx.SetBanner("8:15 AM  ·  MORNING CEREMONY", "GAAT SAH — Hair-Cutting Blessing",
                    "Flanked by six attendants on the ceremony stage, Mother and elders perform the hair-cutting blessing.");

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
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.GaatSahCut;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(14.32f, 21.24f, 1.32f), Quaternion.Euler(0f, -40f, 0f));
                }

                int seatIdx = 0, audIdx = 0;
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g) continue;
                    g.gameObject.SetActive(true);
                    if (i == 1)
                    {
                        g.mode = KhmerAnimMode.GaatSahCut;
                        g.emotion = KhmerEmotion.Joyful;
                        g.transform.SetPositionAndRotation(new Vector3(12.06f, 21.24f, 1.32f), Quaternion.Euler(0f, 40f, 0f));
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

            Vector3 s10P0 = new(15.35f, 22.35f, -1.95f);
            Vector3 s10P1 = new(13.20f, 22.64f, -2.55f);
            Vector3 s10P2 = new(11.15f, 22.84f, -1.85f);
            Vector3 s10Look = stageCenter + new Vector3(0f, 0.96f, -0.20f);
            yield return ctx.RunShot("S10_Event_GaatSah", 2.7f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s10P0, s10P1, s10P2, e);
                cam.SetLensTrack(Mathf.Lerp(42f, 48f, e), eye, s10Look, focusRange: 3.6f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, s10Look, Time.time, swayAmp: 0.008f, rollAmp: 0.18f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // ANCHOR 3 — FIXED MORNING GROOM WAITING IN FRONT (CURVED PORTRAIT ARC)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, 2.80f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S11_Anchor_GroomWait_1", 1.85f, (u, dt) =>
            {
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, Mathf.Lerp(2.80f, 2.10f, u), stageFlankingGuests: false, time: Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, MorningWeddingSection.WaitingGroomZ);
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : gPos + Vector3.up * 1.56f;
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(gPos, 1.85f, 1.55f, 76f, 102f, 1.52f, 1.55f, e);
                cam.SetLensTrack(Mathf.Lerp(72f, 82f, e), eye, gHead + Vector3.up * 0.02f, focusRange: 1.0f, bokehStrength: 0.54f);
                cam.SetCinemaPose(eye, gHead + Vector3.up * 0.02f, Time.time, swayAmp: 0.005f, rollAmp: 0.12f);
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

            // Clean elevated 3/4 side-over-shoulder arc framing Bride pouring tea, Groom, tea set, & Mother with ZERO clipping!
            Vector3 s12P0 = houseCenter + new Vector3( 2.05f, 1.32f, -1.10f);
            Vector3 s12P1 = houseCenter + new Vector3( 1.68f, 1.24f, -0.25f);
            Vector3 s12P2 = houseCenter + new Vector3( 1.28f, 1.18f,  0.55f);
            Vector3 s12Look = houseCenter + new Vector3(-0.18f, 0.80f, -0.05f);
            yield return ctx.RunShot("S12_Event_TeaCeremony", 2.6f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s12P0, s12P1, s12P2, e);
                cam.SetLensTrack(46f, eye, s12Look, focusRange: 2.2f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, s12Look, Time.time, swayAmp: 0.006f, rollAmp: 0.15f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
            if (teaSet) teaSet.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 4 — FIXED MORNING BRIDE WALK (LOW HERO ARC: MOTHER + BRIDE + 3 SUB-BRIDES!)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, 1.80f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S13_Anchor_BrideWalk_3", 2.05f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(1.80f, 0.10f, u);
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.10f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                // Low-to-eye sweeping hero arc framing Bride, Mother beside holding hand, & 3 Sub-Brides in sunlit depth!
                Vector3 eye = new(Mathf.Lerp(-1.55f, -0.80f, e), gy + Mathf.Lerp(1.06f, 1.48f, e), leadZ - Mathf.Lerp(3.55f, 3.05f, e));
                Vector3 look = new(0.0f, gy + 1.32f, leadZ + 0.55f);
                cam.SetLensTrack(Mathf.Lerp(38f, 44f, e), eye, look, focusRange: 3.4f, bokehStrength: 0.32f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.010f, rollAmp: 0.18f);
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
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.PopilPass;
                    Vector3 mp = senChangDaiPos + senOut * 1.25f + senRight * 0.55f; mp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                Vector2[] popilElders =
                {
                    new(-0.55f, 1.30f),
                    new( 1.50f, 0.85f),
                    new(-1.50f, 0.85f),
                    new( 1.85f, -0.15f),
                    new(-1.85f, -0.15f),
                };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < popilElders.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.PopilPass;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Reverent;
                    Vector3 ep = senChangDaiPos + senRight * popilElders[i].x + senOut * popilElders[i].y; ep.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.25f) - ep; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toC.normalized));
                }
                popilFlame = props.CreatePopilCandleHolder(senChangDaiPos + Vector3.up * 0.92f);
            });

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_AfternoonBlessings());
            float senOutYaw = Mathf.Atan2(senOut.z, senOut.x) * Mathf.Rad2Deg;
            yield return ctx.RunShot("S14_Event_BongvilPopil", 2.8f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.12f);
                float flameAng = Mathf.Lerp(-44f, 44f, e);
                if (popilFlame)
                {
                    Vector3 arcDir = Quaternion.Euler(0f, flameAng, 0f) * senOut;
                    Vector3 fp = senChangDaiPos + arcDir * 1.10f + Vector3.up * (0.90f + Mathf.Sin(u * 10f) * 0.025f);
                    popilFlame.transform.SetPositionAndRotation(fp, Quaternion.LookRotation((senChangDaiPos - fp).normalized));
                }
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(senChangDaiPos, 2.65f, 2.35f, senOutYaw - 24f, senOutYaw + 24f, 1.44f, 1.58f, e);
                Vector3 look = senChangDaiPos + Vector3.up * 0.88f;
                cam.SetLensTrack(36f, eye, look, focusRange: 2.8f, bokehStrength: 0.34f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.008f, rollAmp: 0.16f);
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
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, -2.60f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S15_Anchor_GroomOTS_Approach", 2.15f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(-2.60f, -4.40f, u);
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, MorningWeddingSection.WaitingGroomZ);
                Vector3 bPos = cast.Bride ? cast.Bride.transform.position : new Vector3(-0.24f, 20.90f, leadZ);
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                // Resident-Evil style over-the-shoulder anchored cleanly behind Vanna's golden shoulder, racking focus onto Bopha + Mother + Sub-Brides!
                Vector3 eye = gPos + new Vector3(Mathf.Lerp(0.68f, 0.88f, e), 1.54f, Mathf.Lerp(-1.78f, -1.32f, e));
                Vector3 look = Vector3.Lerp(bPos + new Vector3(0.14f, 1.32f, 0.2f), bPos + new Vector3(0.06f, 1.34f, 0.1f), e);
                float focusDist = Mathf.Lerp(1.85f, Vector3.Distance(eye, look), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.45f)));
                cam.SetLens(46f, focusDist, focusRange: 2.6f, bokehStrength: 0.40f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.008f, rollAmp: 0.16f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 5 — CHONG DAI (INTIMATE SHALLOW-DOF WRIST-TYING AT SEN CHANG DAI)
            // =====================================================================
            GameObject chongDaiBowl = null;
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyAfternoon();
                ctx.SetBanner("2:30 PM  ·  AFTERNOON CEREMONY", "CHONG DAI — Sacred Wrist-Tying",
                    "Mother and elders tie crimson blessing threads onto Bopha and Vanna's wrists.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.1f + Vector3.up * 2.0f;

                Quaternion faceRoom  = Quaternion.LookRotation(senOut);
                Quaternion faceAltar = Quaternion.LookRotation(senFwd);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.KneelSampeah;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.35f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.KneelSampeah;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.35f - senRight * 0.44f, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.WristTieBless;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    cast.Mother.transform.SetPositionAndRotation(senChangDaiPos + senOut * 0.95f + senRight * 0.46f, faceAltar);
                }
                chongDaiBowl = props.CreateChongDaiBowl(senChangDaiPos + senOut * 0.32f + senRight * 0.04f + Vector3.up * 0.01f);

                Vector2[] elderSlots = { new(-0.58f, 0.98f), new(1.55f, 0.65f), new(-1.55f, 0.65f) };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < elderSlots.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = i == 0 ? KhmerAnimMode.WristTieBless : KhmerAnimMode.KneelSampeah;
                    cast.CoreGuests[i].emotion = KhmerEmotion.Joyful;
                    Vector3 ep = senChangDaiPos + senRight * elderSlots[i].x + senOut * elderSlots[i].y; ep.y = 23.70f;
                    Vector3 toC = (senChangDaiPos + senFwd * 0.35f) - ep; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(ep, Quaternion.LookRotation(toC.normalized));
                }
            });

            // Pulled back cleanly with generous headroom so Groom's & Bride's full faces + Mother tying red threads are NEVER cropped!
            Vector3 s16P0 = senChangDaiPos + senOut * 2.75f + senRight * 1.15f + Vector3.up * 1.42f;
            Vector3 s16P1 = senChangDaiPos + senOut * 2.55f + senRight * 0.12f + Vector3.up * 1.52f;
            Vector3 s16P2 = senChangDaiPos + senOut * 2.35f - senRight * 0.72f + Vector3.up * 1.54f;
            Vector3 s16Look = senChangDaiPos + senFwd * 0.16f + senRight * 0.08f + Vector3.up * 0.98f;
            yield return ctx.RunShot("S16_Event_ChongDai", 2.7f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s16P0, s16P1, s16P2, e);
                cam.SetLensTrack(Mathf.Lerp(46f, 52f, e), eye, s16Look, focusRange: 2.2f, bokehStrength: 0.40f);
                cam.SetCinemaPose(eye, s16Look, Time.time, swayAmp: 0.006f, rollAmp: 0.14f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);
            if (chongDaiBowl) chongDaiBowl.SetActive(false);
            indoorKeyGo.SetActive(false);

            // =====================================================================
            // ANCHOR 6 — FIXED MORNING BRIDE WALK (CLOSE EMOTIONAL GLIDE WITH MOTHER & SUB-BRIDES)
            // =====================================================================
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                ctx.HideBanner();
                ctx.Light.ApplySunrise();
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, -6.40f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S17_Anchor_BrideWalk_4", 2.0f, (u, dt) =>
            {
                float leadZ = Mathf.Lerp(-6.40f, -8.10f, u);
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, leadZ, stageFlankingGuests: false, time: Time.time);
                float e = CinematicCameraRig.CinemaEase(u, 0.10f);
                float gy = CinematicCameraRig.GroundHeightAt(0f, leadZ, SiteLayout.HillElevation);
                Vector3 eye = new(Mathf.Lerp(1.25f, 0.65f, e), gy + 1.46f, leadZ - Mathf.Lerp(2.95f, 2.45f, e));
                Vector3 look = new(0.0f, gy + 1.36f, leadZ + 0.30f);
                cam.SetLensTrack(Mathf.Lerp(48f, 56f, e), eye, look, focusRange: 2.8f, bokehStrength: 0.38f);
                cam.SetCinemaPose(eye, look, Time.time, swayAmp: 0.008f, rollAmp: 0.16f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 6 — PKA SLA FLOWER SHOWER (SWEEPING HERO ARC THROUGH DRIFTING PETALS)
            // =====================================================================
            GameObject petalShower = null;
            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyGoldenHour();
                ctx.SetBanner("3:30 PM  ·  AFTERNOON CEREMONY", "PKA SLA — Ceremonial Flower Shower",
                    "Relatives shower golden-white Pka Sla blossoms over Bopha and Vanna.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.2f + Vector3.up * 2.05f;

                Quaternion faceRoom = Quaternion.LookRotation(senOut);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.mode = KhmerAnimMode.SampeahBow;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f + senRight * 0.44f, faceRoom);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.mode = KhmerAnimMode.SampeahBow;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(senChangDaiPos + senFwd * 0.25f - senRight * 0.44f, faceRoom);
                }
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.BlessingReach;
                    Vector3 mp = senChangDaiPos + senOut * 1.35f + senRight * 1.15f; mp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < 4;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.BlessingReach;
                    float ang = Mathf.Lerp(-65f, 65f, i / 3f);
                    Vector3 dirOut = Quaternion.Euler(0f, ang, 0f) * senOut;
                    Vector3 gp = senChangDaiPos + dirOut * 2.05f; gp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - gp; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                }
                petalShower = props.CreatePkaSlaPetalShower(senChangDaiPos + Vector3.up * 1.95f);
            });

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_FlowerShowerAndEntrance());
            Vector3 s18P0 = senChangDaiPos + senOut * 2.55f + senRight * 1.15f + Vector3.up * 1.28f;
            Vector3 s18P1 = senChangDaiPos + senOut * 2.70f + Vector3.up * 1.48f;
            Vector3 s18P2 = senChangDaiPos + senOut * 2.45f - senRight * 1.05f + Vector3.up * 1.56f;
            Vector3 s18Look = senChangDaiPos + Vector3.up * 1.34f;
            yield return ctx.RunShot("S18_Event_PkaSlaShower", 2.7f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s18P0, s18P1, s18P2, e);
                cam.SetLensTrack(36f, eye, s18Look, focusRange: 2.8f, bokehStrength: 0.30f);
                cam.SetCinemaPose(eye, s18Look, Time.time, swayAmp: 0.009f, rollAmp: 0.18f);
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
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, -10.50f, stageFlankingGuests: true, time: Time.time);
            });
            yield return ctx.RunShot("S19_Anchor_GroomWait_2", 1.75f, (u, dt) =>
            {
                MorningWeddingSection.StageAndUpdateBridalWalkParty(cast, Mathf.Lerp(-10.50f, -11.80f, u), stageFlankingGuests: false, time: Time.time);
                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : new Vector3(0f, 20.90f, MorningWeddingSection.WaitingGroomZ);
                Vector3 gHead = (cast.Groom && cast.Groom.HeadBone) ? cast.Groom.HeadBone.position : gPos + Vector3.up * 1.56f;
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                Vector3 eye = CinematicCameraRig.EvaluateOrbit(gPos, 1.58f, 1.28f, 102f, 82f, 1.54f, 1.56f, e);
                cam.SetLensTrack(Mathf.Lerp(80f, 90f, e), eye, gHead + Vector3.up * 0.02f, focusRange: 0.90f, bokehStrength: 0.56f);
                cam.SetCinemaPose(eye, gHead + Vector3.up * 0.02f, Time.time, swayAmp: 0.004f, rollAmp: 0.12f);
            }, fadeInDur: BeatFadeIn, fadeOutDur: BeatFadeOut);

            // =====================================================================
            // EVENT 7 — TONG SBAI (GROOM HOLDS GOLDEN KHMER DAV SWORD + GRABS BRIDE'S GOLDEN SBAI!)
            // Authentic Khmer custom: Bride leads in front wearing the golden Sbai;
            // Groom walks right behind her holding the sculpted golden ceremonial Khmer Sword (Dav)
            // in his LEFT hand (camera-facing side!) while grabbing & holding the end of her golden Sbai in his RIGHT hand!
            // =====================================================================
            GameObject brideSbai = null;
            Transform sbaiGrabPoint = null;
            GameObject groomDav = null;
            Transform davHiltGrip = null;
            const float walkRadius = 1.62f;

            void PlaceTongSbaiCouple(float brideAngDeg)
            {
                // BRIDE leads in front wearing the trailing golden silk Sbai!
                float bRad = brideAngDeg * Mathf.Deg2Rad;
                Vector3 bRadial = (senOut * Mathf.Cos(bRad) + senRight * Mathf.Sin(bRad)).normalized;
                Vector3 bTangent = (-senOut * Mathf.Sin(bRad) + senRight * Mathf.Cos(bRad)).normalized;
                Vector3 bPos = senChangDaiPos + bRadial * walkRadius; bPos.y = 23.70f;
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
                    cast.Bride.transform.SetPositionAndRotation(bPos, Quaternion.LookRotation(bTangent));
                }

                // GROOM walks close behind Bride (~27 deg arc lag = ~0.75m behind):
                // LEFT hand holds the golden ceremonial Dav sword hilt; RIGHT hand grabs Bride's trailing golden Sbai!
                float gRad = (brideAngDeg - 27f) * Mathf.Deg2Rad;
                Vector3 gRadial = (senOut * Mathf.Cos(gRad) + senRight * Mathf.Sin(gRad)).normalized;
                Vector3 gTangent = (-senOut * Mathf.Sin(gRad) + senRight * Mathf.Cos(gRad)).normalized;
                Vector3 gPos = senChangDaiPos + gRadial * walkRadius; gPos.y = 23.70f;
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.holdLeftHandWorldPos = null;
                    cast.Groom.holdRightHandWorldPos = null;
                    cast.Groom.holdLeftHandTarget = davHiltGrip;
                    cast.Groom.holdRightHandTarget = sbaiGrabPoint;
                    cast.Groom.lookWorldPos = bPos + Vector3.up * 1.45f;
                    cast.Groom.transform.SetPositionAndRotation(gPos, Quaternion.LookRotation(gTangent));
                }
            }

            yield return ctx.BlackBeat(BeatBlack, () =>
            {
                cast.ClearAllLookTargets();
                cast.ClearAllHandHolds();
                ctx.Light.ApplyGoldenHour();
                ctx.SetBanner("4:15 PM  ·  TONG SBAI CEREMONY", "HOLDING THE DAV & GOLDEN SBAI",
                    "Holding the golden ceremonial Khmer Dav sword in one hand, Vanna clasps Bopha's golden Sbai as she leads him around the altar.");

                indoorKeyGo.SetActive(true);
                indoorKeyGo.transform.position = senChangDaiPos + senOut * 1.4f + Vector3.up * 2.10f;
                if (cast.Bride)
                    brideSbai = props.CreateBrideSbaiSash(cast.Bride.transform, out sbaiGrabPoint);
                if (cast.Groom)
                    groomDav = props.CreateRoyalKhmerDav(cast.Groom.transform, out davHiltGrip);

                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.ClapCheer;
                    Vector3 mp = senChangDaiPos + senOut * 2.55f - senRight * 1.45f; mp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - mp; toC.y = 0f;
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.LookRotation(toC.normalized));
                }
                float[] cheerAngs = { -68f, 68f };
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    bool show = i < cheerAngs.Length;
                    cast.CoreGuests[i].gameObject.SetActive(show);
                    if (!show) continue;
                    cast.CoreGuests[i].mode = KhmerAnimMode.ClapCheer;
                    Vector3 d = Quaternion.Euler(0f, cheerAngs[i], 0f) * senOut;
                    Vector3 gp = senChangDaiPos + d * 2.85f; gp.y = 23.70f;
                    Vector3 toC = senChangDaiPos - gp; toC.y = 0f;
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.LookRotation(toC.normalized));
                }
                PlaceTongSbaiCouple(-54f);
            });

            // Clean headroom framing showing Groom's full smiling face + left hand holding golden Dav + right hand grabbing Bride's golden Sbai!
            Vector3 s20P0 = senChangDaiPos + senOut * 3.55f - senRight * 1.20f + Vector3.up * 1.48f;
            Vector3 s20P1 = senChangDaiPos + senOut * 3.70f + Vector3.up * 1.54f;
            Vector3 s20P2 = senChangDaiPos + senOut * 3.45f + senRight * 1.15f + Vector3.up * 1.52f;
            yield return ctx.RunShot("S20_Event_TongSbai_GroomGrabsBride", 3.0f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.14f);
                // Slow regal half-circle walk (~0.75 m/s) keeping Groom's golden Dav + Sbai hold unobstructed in profile!
                PlaceTongSbaiCouple(Mathf.Lerp(-54f, 62f, e));
                Vector3 mid = (cast.Bride && cast.Groom)
                    ? 0.5f * (cast.Bride.transform.position + cast.Groom.transform.position) + Vector3.up * 1.26f
                    : senChangDaiPos + Vector3.up * 1.26f;
                Vector3 eye = CinematicCameraRig.EvaluateBezier(s20P0, s20P1, s20P2, e);
                cam.SetLensTrack(Mathf.Lerp(32f, 36f, e), eye, mid, focusRange: 3.6f, bokehStrength: 0.24f);
                cam.SetCinemaPose(eye, mid, Time.time, swayAmp: 0.009f, rollAmp: 0.18f);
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
            Vector3 spP0 = new(-1.42f, archY + 1.38f, archThresholdZ - 2.45f);
            Vector3 spP1 = new(-1.58f, archY + 1.40f, archThresholdZ - 1.55f);
            Vector3 spP2 = new(-1.46f, archY + 1.42f, archThresholdZ - 0.65f);
            Vector3 spLook = sompeahCenter + Vector3.up * 1.38f;
            yield return ctx.RunShot("S21_Climax_BrideGroomSompeah", 3.8f, (u, dt) =>
            {
                float e = CinematicCameraRig.CinemaEase(u, 0.18f);
                Vector3 eye = CinematicCameraRig.EvaluateBezier(spP0, spP1, spP2, e);
                cam.SetLensTrack(Mathf.Lerp(40f, 45f, e), eye, spLook, focusRange: 2.2f, bokehStrength: 0.42f);
                cam.SetCinemaPose(eye, spLook, Time.time, swayAmp: 0.005f, rollAmp: 0.12f);
            }, fadeInDur: 0.30f, fadeOutDur: 0.45f);
        }
    }
}
