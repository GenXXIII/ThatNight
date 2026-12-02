using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT III — EVENING WEDDING RECEPTION (5:00 PM – 10:00 PM):
    /// - COMPLETELY REMOVES the daytime 6-chair stage, audience chairs, and Pinpeat music ensemble!
    /// - REPLACES that cleared right-side area with the Cambodian bass speaker music rig, wedding cake table,
    ///   and open evening dance floor!
    /// - Evening Hall Establishing -> Guests Arriving -> Grand Entrance -> MC Speeches -> Ring Exchange
    ///   -> Cake Cutting (in cleared right zone) -> Wedding Dinner (exact verified round-table chairs!)
    ///   -> Mother & Guests dancing/circling joyfully around the banquet tables & cleared dance floor!
    /// </summary>
    public sealed class EveningWeddingSection
    {
        public GameObject BassRig { get; private set; }
        public GameObject CakeTable { get; private set; }

        // Wide-open right-side evening zone where the daytime 6-chair stage & Pinpeat music were cleanly removed!
        public Vector3 DanceCenter => new(9.8f, CinematicCameraRig.GroundHeightAt(9.8f, -1.6f, SiteLayout.HillElevation) + 0.02f, -1.6f);
        // Banquet table circle center (around Table 2 at (-5.50, 0.50) — direct sightline up to stilt house stairs!)
        public Vector3 TableCircleCenter => new(-5.50f, 21.00f, 0.50f);

        public IEnumerator Play(WeddingCinematicContext ctx)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            ctx.Director.currentScene = GameScene.Scene07_Reception;
            Vector3 danceCenter = DanceCenter;
            GameObject mcMic = null;

            // =====================================================================
            // SHOT 017 — EVENING HALL ESTABLISHING (STAGE & PINPEAT REMOVED -> BASS & CAKE TABLE!)
            // =====================================================================
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Light.ApplyEveningReception();

                // COMPLETELY remove the 6-chair stage, audience chairs & traditional Pinpeat music!
                cast.RemoveDaytimeStageAndMusicForEvening();

                // Replace that cleared right-side zone with Bass Music Rig & Wedding Cake Table!
                BassRig   = props.CreateCambodianBassSpeakerTowers(danceCenter);
                CakeTable = props.CreateWeddingCakeTable(new Vector3(10.6f, 20.90f, 1.85f));
                mcMic     = props.CreateMcMicrophoneStand(new Vector3(12.3f, 20.90f, 1.35f));

                ctx.Audio.PlayCrowdAmbience(0.22f);
                ctx.Audio.PlayPhlengKar(0.24f);
                ctx.SetBanner("5:30 PM  ·  EVENING RECEPTION", "THE EVENING WEDDING HALL",
                    "The daytime ceremony stage is cleared away — replaced with bass music stacks, the cake table, and glowing lanterns.");

                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.SampeahBow;
                    Vector3 mp = new(-2.1f, CinematicCameraRig.GroundHeightAt(-2.1f, -12.2f, SiteLayout.HillElevation) + 0.02f, -12.2f);
                    cast.Mother.transform.SetPositionAndRotation(mp, Quaternion.Euler(0f, 145f, 0f));
                }
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    cast.CoreGuests[i].gameObject.SetActive(true);
                    cast.CoreGuests[i].mode = KhmerAnimMode.WalkNatural;
                    float side = (i % 2 == 0) ? -1.1f : 1.1f;
                    float z = -17.5f - (i / 2) * 2.0f;
                    Vector3 gp = new(side, CinematicCameraRig.GroundHeightAt(side, z, SiteLayout.HillElevation) + 0.02f, z);
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.identity);
                }
                cast.ResetAllMotionTrackers();
            });

            cam.SetLens(28f, focusDist: 16f, focusRange: 25f, bokehStrength: 0f);
            Vector3 s17A = new(0.5f, SiteLayout.HillElevation + 4.8f, -14.5f);
            Vector3 s17B = new(4.8f, SiteLayout.HillElevation + 3.0f, -9.2f);
            yield return ctx.RunShot("S17_Evening_HallEstablishing", 4.4f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    Vector3 p = cast.CoreGuests[i].transform.position + Vector3.forward * (dt * 0.9f);
                    p.y = CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                    cast.CoreGuests[i].transform.position = p;
                }
                // Pan across the cleared right-side hall clearly revealing the new bass towers & wedding cake table!
                cam.ApplyPose(Vector3.Lerp(s17A, s17B, s), Vector3.Lerp(new Vector3(6.5f, 22.5f, -1.5f), new Vector3(11.8f, 22.3f, 0.8f), s), Time.time, 0.014f, 0.28f);
            });

            // =====================================================================
            // SHOT 018 — GUESTS ARRIVING & GREETING MOTHER (35mm Track)
            // =====================================================================
            ctx.SetBanner("5:50 PM  ·  EVENING RECEPTION", "GUESTS ARRIVING",
                "Friends and relatives greet Mother warmly at the illuminated entrance.");
            cam.SetLens(35f, focusDist: 4.0f, focusRange: 4.0f, bokehStrength: 0.25f);
            Vector3 s18A = new(-2.85f, SiteLayout.HillElevation + 1.58f, -15.2f);
            Vector3 s18B = new(-1.75f, SiteLayout.HillElevation + 1.60f, -10.8f);
            yield return ctx.RunShot("S18_Evening_GuestsArriving", 3.8f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    Vector3 p = cast.CoreGuests[i].transform.position + Vector3.forward * (dt * 1.05f);
                    p.y = CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                    cast.CoreGuests[i].transform.position = p;
                }
                cam.ApplyPose(Vector3.Lerp(s18A, s18B, s), new Vector3(-0.3f, SiteLayout.HillElevation + 1.35f, -11.8f + s * 3.5f), Time.time, 0.013f, 0.36f);
            });

            // =====================================================================
            // SHOT 019 — BRIDE & GROOM GRAND ENTRANCE (40mm Reverse Leading Track)
            // =====================================================================
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Audio.PlayRomvong(0.32f);
                ctx.SetBanner("6:15 PM  ·  EVENING RECEPTION", "GRAND ENTRANCE",
                    "Bopha and Vanna walk side-by-side down the glowing red carpet toward the reception floor.");

                Vector3 start = new(0.2f, CinematicCameraRig.GroundHeightAt(0.2f, -11.5f, SiteLayout.HillElevation) + 0.02f, -11.5f);
                if (cast.Bride)
                {
                    cast.Bride.gameObject.SetActive(true);
                    cast.Bride.dignifiedGait = true;
                    cast.Bride.mode = KhmerAnimMode.WalkNatural;
                    cast.Bride.emotion = KhmerEmotion.Joyful;
                    cast.Bride.transform.SetPositionAndRotation(start + new Vector3(0.45f, 0f, 0f), Quaternion.identity);
                }
                if (cast.Groom)
                {
                    cast.Groom.gameObject.SetActive(true);
                    cast.Groom.dignifiedGait = true;
                    cast.Groom.mode = KhmerAnimMode.WalkNatural;
                    cast.Groom.emotion = KhmerEmotion.Joyful;
                    cast.Groom.transform.SetPositionAndRotation(start + new Vector3(-0.45f, 0f, 0f), Quaternion.identity);
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.ClapCheer;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(7.6f, 20.90f, -0.5f), Quaternion.Euler(0f, -135f, 0f));
                }
                for (int i = 0; i < cast.CoreGuests.Count; i++)
                {
                    cast.CoreGuests[i].gameObject.SetActive(true);
                    cast.CoreGuests[i].mode = KhmerAnimMode.ClapCheer;
                    float side = (i % 2 == 0) ? -2.75f : 3.05f;
                    float z = -9.8f + (i / 2) * 2.15f;
                    Vector3 gp = new(side, CinematicCameraRig.GroundHeightAt(side, z, SiteLayout.HillElevation) + 0.02f, z);
                    cast.CoreGuests[i].transform.SetPositionAndRotation(gp, Quaternion.Euler(0f, side < 0 ? 78f : -78f, 0f));
                }
                cast.ResetAllMotionTrackers();
            });

            cam.SetLens(40f, focusDist: 3.6f, focusRange: 3.0f, bokehStrength: 0.28f);
            Vector3 walkA = new(0.2f, SiteLayout.HillElevation + 0.02f, -11.5f);
            Vector3 walkB = new(6.8f, SiteLayout.HillElevation + 0.02f, -1.2f);
            yield return ctx.RunShot("S19_Evening_GrandEntrance", 4.8f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 mid = Vector3.Lerp(walkA, walkB, s);
                Vector3 dir = (walkB - walkA).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
                if (cast.Bride)
                {
                    Vector3 bp = mid + right * 0.44f; bp.y = 20.90f;
                    cast.Bride.transform.SetPositionAndRotation(bp, Quaternion.LookRotation(dir));
                }
                if (cast.Groom)
                {
                    Vector3 gp = mid - right * 0.44f; gp.y = 20.90f;
                    cast.Groom.transform.SetPositionAndRotation(gp, Quaternion.LookRotation(dir));
                }
                Vector3 eye = mid + dir * 3.65f + right * 0.35f + Vector3.up * 1.58f;
                cam.ApplyPose(eye, mid + Vector3.up * 1.38f, Time.time, 0.013f, 0.42f);
            });

            // =====================================================================
            // SHOT 020 — MC WELCOME & FAMILY SPEECHES IN CLEARED MUSIC/CAKE ZONE (50mm)
            // =====================================================================
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Audio.DuckMusic(0.18f);
                ctx.SetBanner("6:45 PM  ·  EVENING RECEPTION", "MC WELCOME & SPEECHES",
                    "Achar Om Seng leads a joyful toast beside the cake table and evening sound system.");

                if (cast.CoreGuests.Count > 1)
                {
                    var mc = cast.CoreGuests[1];
                    mc.gameObject.SetActive(true);
                    mc.mode = KhmerAnimMode.McSpeech;
                    mc.transform.SetPositionAndRotation(new Vector3(12.55f, 20.90f, 1.75f), Quaternion.Euler(0f, 205f, 0f));
                }
                if (cast.Bride)
                {
                    cast.Bride.mode = KhmerAnimMode.IdleWarm;
                    cast.Bride.transform.SetPositionAndRotation(new Vector3(11.10f, 20.90f, 2.85f), Quaternion.Euler(0f, 184f, 0f));
                }
                if (cast.Groom)
                {
                    cast.Groom.mode = KhmerAnimMode.IdleWarm;
                    cast.Groom.transform.SetPositionAndRotation(new Vector3(10.15f, 20.90f, 2.85f), Quaternion.Euler(0f, 174f, 0f));
                }
                if (cast.Mother)
                {
                    cast.Mother.mode = KhmerAnimMode.ClapCheer;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(8.95f, 20.90f, 2.15f), Quaternion.Euler(0f, 140f, 0f));
                }
                cast.ResetAllMotionTrackers();
            });

            if (ctx.Narrative) ctx.Narrative.PlaySequence(ChapterOneNarrative.WeddingCinematic_EveningDinnerAndRomvong());
            cam.SetLens(45f, focusDist: 3.6f, focusRange: 3.0f, bokehStrength: 0.30f);
            Vector3 s20A = new(13.2f, SiteLayout.HillElevation + 1.56f, -1.55f);
            Vector3 s20B = new(10.4f, SiteLayout.HillElevation + 1.58f, -1.25f);
            yield return ctx.RunShot("S20_Evening_McSpeeches", 4.2f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 look = Vector3.Lerp(new Vector3(12.4f, 22.35f, 1.65f), new Vector3(10.6f, 22.30f, 2.65f), s);
                cam.ApplyPose(Vector3.Lerp(s20A, s20B, s), look, Time.time, 0.011f, 0.32f);
            });
            if (mcMic) mcMic.SetActive(false);

            // =====================================================================
            // SHOT 021 & 022 — RING EXCHANGE & WEDDING CAKE CUTTING IN CLEARED RIGHT ZONE
            // =====================================================================
            ctx.SetBanner("7:15 PM  ·  EVENING RECEPTION", "RING EXCHANGE & WEDDING CAKE",
                "Under warm lanterns beside the bass speakers, Bopha and Vanna exchange rings and cut their wedding cake.");
            if (cast.Bride)
            {
                cast.Bride.mode = KhmerAnimMode.RingCakeExchange;
                cast.Bride.transform.SetPositionAndRotation(new Vector3(11.02f, 20.90f, 2.68f), Quaternion.Euler(0f, 195f, 0f));
            }
            if (cast.Groom)
            {
                cast.Groom.mode = KhmerAnimMode.RingCakeExchange;
                cast.Groom.transform.SetPositionAndRotation(new Vector3(10.18f, 20.90f, 2.68f), Quaternion.Euler(0f, 165f, 0f));
            }
            cam.SetLens(50f, focusDist: 3.2f, focusRange: 2.8f, bokehStrength: 0.30f);
            Vector3 s22A = new(9.2f, SiteLayout.HillElevation + 1.64f, -1.05f);
            Vector3 s22B = new(12.2f, SiteLayout.HillElevation + 1.68f, -0.85f);
            yield return ctx.RunShot("S22_Evening_CakeCutting", 4.4f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s22A, s22B, s), new Vector3(10.6f, 22.22f, 2.10f), Time.time, 0.011f, 0.32f);
            });

            // REMOVE the wedding cake table right after cake cutting ends so NPCs can run & dance freely across that space!
            if (CakeTable) CakeTable.SetActive(false);

            // =====================================================================
            // SHOT 023 — WEDDING DINNER BANQUET (ALL GUESTS ON VERIFIED CHAIRS!)
            // =====================================================================
            yield return ctx.QuickDissolve(() =>
            {
                ctx.SetBanner("7:45 PM  ·  EVENING RECEPTION", "WEDDING DINNER BANQUET",
                    "Guests feast and share laughter around the illuminated round tables as upbeat celebration music rises.");
                ctx.Audio.PlayCrowdAmbience(0.26f);

                cast.SeatGuestsAtVerifiedBanquetTables(10);
                if (cast.Bride) cast.Bride.gameObject.SetActive(false); // Bopha briefly steps up into the stilt house
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.IdleWarm;
                    cast.Mother.transform.SetPositionAndRotation(new Vector3(-7.70f, 21.00f, -1.65f), Quaternion.Euler(0f, 115f, 0f));
                }
                cast.ResetAllMotionTrackers();
            });

            cam.SetLens(32f, focusDist: 6.2f, focusRange: 7.5f, bokehStrength: 0.16f);
            Vector3 s23A = new(-2.10f, SiteLayout.HillElevation + 2.45f, -7.80f);
            Vector3 s23B = new(-11.80f, SiteLayout.HillElevation + 2.35f, -7.20f);
            bool danceJCut = false;
            yield return ctx.RunShot("S23_Evening_WeddingDinner", 4.2f, (u, dt) =>
            {
                if (!danceJCut && u > 0.60f) { danceJCut = true; ctx.Audio.PlayHappyDanceSong(0.44f); }
                float s = Mathf.SmoothStep(0f, 1f, u);
                cam.ApplyPose(Vector3.Lerp(s23A, s23B, s), Vector3.Lerp(new Vector3(-6.8f, 22.15f, -2.2f), new Vector3(-7.6f, 22.15f, -1.2f), s), Time.time, 0.012f, 0.30f);
            });

            // =====================================================================
            // SHOT 024 & 025 — HAPPY PARTY DANCE (UPBEAT SONG, NOT ROMVONG!) ACROSS CLEARED CAKE AREA!
            // =====================================================================
            var partyDancers = new List<Transform>();
            Vector3 clearedCakeSpot = new(10.6f, 20.92f, 1.55f);
            yield return ctx.QuickDissolve(() =>
            {
                ctx.Audio.PlayHappyDanceSong(0.46f);
                ctx.SetBanner("8:45 PM  ·  EVENING CELEBRATION", "HAPPY WEDDING DANCE",
                    "With the cake table cleared away, Mother and guests dance joyfully to upbeat party music beside the bass speakers!");

                // Keep 4 diners eating happily at Table 1 & Table 3 while Mother & 6 guests run/dance across the cleared cake space!
                cast.SeatGuestsAtVerifiedBanquetTables(4);
                if (cast.Mother)
                {
                    cast.Mother.gameObject.SetActive(true);
                    cast.Mother.mode = KhmerAnimMode.HappyPartyDance;
                    cast.Mother.emotion = KhmerEmotion.Joyful;
                    partyDancers.Add(cast.Mother.transform);
                }
                for (int i = 4; i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    g.gameObject.SetActive(true);
                    g.mode = KhmerAnimMode.HappyPartyDance;
                    g.emotion = KhmerEmotion.Joyful;
                    partyDancers.Add(g.transform);
                }
                cast.ResetAllMotionTrackers();
            });

            void UpdateHappyPartyCircle(float baseAng, Vector3 circleCenter, float radius)
            {
                for (int i = 0; i < partyDancers.Count; i++)
                {
                    if (!partyDancers[i]) continue;
                    float a = baseAng + (i / (float)partyDancers.Count) * Mathf.PI * 2f;
                    float r = radius + Mathf.Sin(Time.time * 2.5f + i) * 0.28f;
                    Vector3 dp = circleCenter + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    dp.y = 20.92f;
                    Vector3 tangent = new(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 inward = (circleCenter - dp).normalized;
                    partyDancers[i].SetPositionAndRotation(dp, Quaternion.LookRotation((tangent * 0.72f + inward * 0.42f).normalized));
                }
            }

            // SHOT 024: Lively sweep across the cleared cake spot & pulsing bass stacks as guests dance happily!
            cam.SetLens(32f, focusDist: 6.2f, focusRange: 8.5f, bokehStrength: 0.16f);
            float danceAng = 0f;
            yield return ctx.RunShot("S24_Evening_HappyDanceClearedCakeArea", 4.6f, (u, dt) =>
            {
                danceAng += dt * 0.72f;
                UpdateHappyPartyCircle(danceAng, clearedCakeSpot, radius: 2.85f);
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = Vector3.Lerp(new Vector3(4.2f, 22.65f, -5.8f), new Vector3(7.4f, 22.95f, -4.5f), s);
                Vector3 look = Vector3.Lerp(new Vector3(11.4f, 22.25f, 1.2f), new Vector3(10.5f, 22.15f, 1.5f), s);
                cam.ApplyPose(eye, look, Time.time, 0.016f, 0.55f);
            });

            // SHOT 025: Joyful party dancing & circling around the banquet table too before glancing toward the house!
            cam.SetLens(35f, focusDist: 4.8f, focusRange: 5.5f, bokehStrength: 0.20f);
            yield return ctx.RunShot("S25_Evening_HappyDanceCircleTable", 4.4f, (u, dt) =>
            {
                danceAng += dt * 0.76f;
                UpdateHappyPartyCircle(danceAng, TableCircleCenter, radius: 2.35f);
                float s = Mathf.SmoothStep(0f, 1f, u);
                Vector3 eye = Vector3.Lerp(new Vector3(-1.4f, 22.65f, -2.9f), new Vector3(-2.4f, 22.55f, -3.3f), s);
                cam.ApplyPose(eye, TableCircleCenter + Vector3.up * 1.25f, Time.time, 0.015f, 0.50f);
            });
        }
    }
}
