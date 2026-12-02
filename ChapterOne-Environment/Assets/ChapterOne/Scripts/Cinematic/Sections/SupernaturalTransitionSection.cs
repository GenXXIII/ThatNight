using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT IV — FIXED CAKE-AREA OBSERVATION OF BOPHA & GROOM RUNNING INTO THE FOREST:
    /// - Cake table is REMOVED; Mother & guests joyfully run/dance across that cleared cake/dance area!
    /// - Camera stays anchored at a FIXED position right FROM THE CLEARED CAKE AREA (10.2, 23.15, 1.45),
    ///   looking northwest across the dancing party straight toward the stilt house stairs & dark forest!
    /// - The moment Bopha runs down the stilt house stairs and Groom bursts out calling & chasing her:
    ///   - The upbeat happy dance music cuts/drops abruptly!
    ///   - ALL NPCs (Mother, every dancing guest, AND every seated diner) IMMEDIATELY STOP dancing/eating,
    ///     turn toward the house/forest, and ALL GLANCE/STARE at Bopha & Groom running into the dark forest!
    /// </summary>
    public sealed class SupernaturalTransitionSection
    {
        static readonly Vector3[] HouseToForestRunSpline =
        {
            new(  0.45f, 23.70f, 15.20f), // 0: Top of stilt house front doorway
            new(  1.55f, 23.62f, 14.20f), // 1: Front veranda turn to stairs
            new(  1.72f, 23.03f, 13.00f), // 2: Upper stair flight
            new(  1.65f, 22.30f, 11.40f), // 3: Mid-landing
            new(  0.65f, 21.68f, 10.20f), // 4: Lower stair flight
            new( -0.30f, 21.02f,  8.95f), // 5: Bottom step onto yard
            new( -5.20f, 20.90f, 10.40f), // 6: Bolting past stilt house stilts
            new(-11.40f, 20.90f, 14.20f), // 7: Running across yard toward treeline
            new(-16.80f, 20.90f, 21.50f), // 8: Entering the dark treeline
            new(-22.50f, 20.90f, 32.00f), // 9: Disappearing deep into dark forest!
        };

        public IEnumerator Play(WeddingCinematicContext ctx, EveningWeddingSection evening)
        {
            var cast = ctx.Cast;
            var cam = ctx.Cam;
            ctx.HideBanner();
            cast.SetHouseFrontDoorsOpen(true);
            if (evening.CakeTable) evening.CakeTable.SetActive(false);

            // 4 diners seated at Table 1/3 + Mother & 6 guests dancing joyfully across the cleared cake/dance zone!
            cast.SeatGuestsAtVerifiedBanquetTables(4);
            var partyDancers = new List<KhmerHumanAnimator>();
            if (cast.Mother)
            {
                cast.Mother.gameObject.SetActive(true);
                cast.Mother.mode = KhmerAnimMode.HappyPartyDance;
                cast.Mother.emotion = KhmerEmotion.Joyful;
                partyDancers.Add(cast.Mother);
            }
            for (int i = 4; i < cast.CoreGuests.Count; i++)
            {
                var g = cast.CoreGuests[i];
                g.gameObject.SetActive(true);
                g.mode = KhmerAnimMode.HappyPartyDance;
                g.emotion = KhmerEmotion.Joyful;
                partyDancers.Add(g);
            }

            // Cleared cake area center where guests dance & run happily right in the foreground!
            Vector3 clearedCakeDanceCenter = new(6.4f, 20.92f, 3.8f);
            // FIXED CAMERA POSITION RIGHT AT THE CLEARED CAKE SPOT (10.2, 23.15, 1.45) looking straight toward the stilt house stairs & dark forest!
            Vector3 fixedCakeCamPos = new(10.20f, 23.15f, 1.45f);
            float danceAng = 0.6f;
            bool npcsStoppedAndGlancing = false;

            // Subtle cold moonlit rim light on the dark yard edge so both runners stay clearly readable from the cake area!
            var yardMoonGo = new GameObject("ForestEdgeMoonRimLight");
            ctx.Props.AllCreated.Add(yardMoonGo);
            yardMoonGo.transform.position = new Vector3(-9.5f, 25.8f, 14.5f);
            var yardMoon = yardMoonGo.AddComponent<Light>();
            yardMoon.type = LightType.Point;
            yardMoon.color = new Color(0.58f, 0.76f, 0.98f);
            yardMoon.intensity = 2.8f;
            yardMoon.range = 28f;
            yardMoon.shadows = LightShadows.None;

            void UpdateCrowdDanceOrFreeze(float dt, Vector3 glanceTargetWorld, bool freezeNow)
            {
                if (!freezeNow)
                {
                    danceAng += dt * 0.74f;
                    for (int i = 0; i < partyDancers.Count; i++)
                    {
                        var d = partyDancers[i];
                        if (!d) continue;
                        float a = danceAng + (i / (float)partyDancers.Count) * Mathf.PI * 2f;
                        Vector3 dp = clearedCakeDanceCenter + new Vector3(Mathf.Cos(a) * 2.55f, 0f, Mathf.Sin(a) * 2.55f);
                        dp.y = 20.92f;
                        Vector3 tan = new(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 inw = (clearedCakeDanceCenter - dp).normalized;
                        d.mode = KhmerAnimMode.HappyPartyDance;
                        d.transform.SetPositionAndRotation(dp, Quaternion.LookRotation((tan * 0.72f + inw * 0.42f).normalized));
                    }
                    return;
                }

                // ALL NPCs IMMEDIATELY STOP DANCING / EATING AND TURN TO GLANCE DIRECTLY AT BOPHA & GROOM RUNNING!
                if (!npcsStoppedAndGlancing)
                {
                    npcsStoppedAndGlancing = true;
                    ctx.Audio.DuckMusic(0.03f); // Party music drops into stunned silence!
                    ctx.Audio.SetHorrorDrone(0.38f);
                }
                for (int i = 0; i < partyDancers.Count; i++)
                {
                    var d = partyDancers[i];
                    if (!d) continue;
                    d.mode = KhmerAnimMode.IdleWarm;
                    d.emotion = KhmerEmotion.Worried;
                    d.lookWorldPos = glanceTargetWorld;
                    Vector3 toRun = glanceTargetWorld - d.transform.position; toRun.y = 0f;
                    if (toRun.sqrMagnitude > 0.04f)
                        d.transform.rotation = Quaternion.Slerp(d.transform.rotation, Quaternion.LookRotation(toRun.normalized), 1f - Mathf.Exp(-7f * dt));
                }
                // Seated diners at the banquet tables also stop eating and crane their heads to glance at them!
                for (int i = 0; i < 4 && i < cast.CoreGuests.Count; i++)
                {
                    var g = cast.CoreGuests[i];
                    if (!g || !g.gameObject.activeSelf) continue;
                    g.mode = KhmerAnimMode.SeatedChairCalm;
                    g.emotion = KhmerEmotion.Worried;
                    g.lookWorldPos = glanceTargetWorld;
                }
            }

            void PlaceRunnerOnSpline(KhmerHumanAnimator runner, float u01, float dt, bool isCallingOnVeranda = false)
            {
                if (!runner) return;
                float uClamped = Mathf.Clamp01(u01);
                Vector3 p = CinematicCameraRig.SampleSmoothSpline(HouseToForestRunSpline, uClamped, out Vector3 dir);
                p.y = (uClamped <= 0.54f)
                    ? CinematicCameraRig.StairOrHouseHeightAt(p.x, p.z, maxY: p.y + 0.85f, fallbackY: p.y) + 0.02f
                    : CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;

                if (isCallingOnVeranda)
                {
                    runner.mode = KhmerAnimMode.DesperateCall;
                    Vector3 toForest = (HouseToForestRunSpline[7] - p); toForest.y = 0f;
                    runner.transform.SetPositionAndRotation(p, Quaternion.LookRotation(toForest.normalized));
                }
                else
                {
                    runner.mode = uClamped < 0.52f ? KhmerAnimMode.RunStairsDown : KhmerAnimMode.SprintRun;
                    runner.transform.SetPositionAndRotation(p, Quaternion.Slerp(runner.transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-10f * dt)));
                }
            }

            // =====================================================================
            // SHOT 026 — FIXED VIEW FROM CLEARED CAKE AREA: BOPHA RUNS DOWN STAIRS -> ALL NPCS STOP & GLANCE!
            // =====================================================================
            ctx.Audio.PlayHappyDanceSong(0.38f);
            ctx.Audio.PlayForestWind(0.16f);

            if (cast.Bride)
            {
                cast.Bride.gameObject.SetActive(true);
                cast.Bride.transform.SetPositionAndRotation(HouseToForestRunSpline[0], Quaternion.Euler(0f, 150f, 0f));
                cast.Bride.mode = KhmerAnimMode.RunStairsDown;
                cast.Bride.emotion = KhmerEmotion.Entranced;
                cast.Bride.ResetMotionTracking();
            }
            if (cast.Groom) cast.Groom.gameObject.SetActive(false);

            yield return ctx.RunShot("S26_CakeView_BrideRuns_AllNpcStopGlance", 5.2f, (u, dt) =>
            {
                ctx.Light.BlendSupernaturalShift(u * 0.42f);

                float brideU = Mathf.Lerp(0.0f, 0.62f, Mathf.SmoothStep(0f, 1f, u));
                PlaceRunnerOnSpline(cast.Bride, brideU, dt);

                Vector3 bridePos = cast.Bride ? cast.Bride.transform.position + Vector3.up * 1.25f : HouseToForestRunSpline[3];
                // At u >= 0.22 (as Bopha bolts down the stairs into full view), ALL NPCs stop dancing & turn to stare at her!
                UpdateCrowdDanceOrFreeze(dt, bridePos, freezeNow: u >= 0.22f);

                Vector3 lookTarget = Vector3.Lerp(clearedCakeDanceCenter + Vector3.up * 1.35f, bridePos, Mathf.SmoothStep(0.06f, 0.30f, u));
                cam.SetLens(30f, focusDist: Vector3.Distance(fixedCakeCamPos, lookTarget), focusRange: 10.0f, bokehStrength: 0.14f);
                cam.ApplyPose(fixedCakeCamPos, lookTarget, Time.time, 0.010f, 0.25f);
            }, captureAtU: 0.56f);

            // =====================================================================
            // SHOT 027 — SAME FIXED VIEW FROM CLEARED CAKE AREA: GROOM CALLS & CHASES BOPHA INTO FOREST
            // WHILE EVERY SINGLE NPC STANDS FROZEN GLANCING AFTER BOTH OF THEM!
            // =====================================================================
            ctx.Audio.PlayForestWind(0.32f);
            ctx.Audio.SetHorrorDrone(0.44f);

            if (cast.Groom)
            {
                cast.Groom.gameObject.SetActive(true);
                cast.Groom.transform.SetPositionAndRotation(HouseToForestRunSpline[0], Quaternion.Euler(0f, 195f, 0f));
                cast.Groom.mode = KhmerAnimMode.DesperateCall;
                cast.Groom.emotion = KhmerEmotion.Worried;
                cast.Groom.ResetMotionTracking();
            }
            if (ctx.Narrative)
            {
                ctx.Narrative.PlaySequence(new List<DialogueLine>
                {
                    new(DialogueSpeaker.Groom, "Vanna", "Bopha!! Wait — Bopha, come back!!", 3.4f)
                });
            }

            yield return ctx.RunShot("S27_CakeView_GroomChasesBothIntoForest", 6.2f, (u, dt) =>
            {
                ctx.Light.BlendSupernaturalShift(0.42f + u * 0.54f);

                float brideU = Mathf.Lerp(0.62f, 1.00f, Mathf.SmoothStep(0f, 1f, u));
                PlaceRunnerOnSpline(cast.Bride, brideU, dt);

                if (u < 0.22f)
                {
                    float stepOut = Mathf.Lerp(0.00f, 0.11f, Mathf.SmoothStep(0f, 1f, u / 0.22f));
                    PlaceRunnerOnSpline(cast.Groom, stepOut, dt, isCallingOnVeranda: u >= 0.08f);
                }
                else
                {
                    float chaseU = Mathf.Lerp(0.11f, 0.96f, Mathf.SmoothStep(0f, 1f, (u - 0.22f) / 0.78f));
                    PlaceRunnerOnSpline(cast.Groom, chaseU, dt, isCallingOnVeranda: false);
                }

                Vector3 gPos = cast.Groom ? cast.Groom.transform.position : HouseToForestRunSpline[1];
                Vector3 bPos = cast.Bride ? cast.Bride.transform.position : HouseToForestRunSpline[8];
                Vector3 trackMid = Vector3.Lerp(gPos, bPos, Mathf.SmoothStep(0.15f, 0.68f, u)) + Vector3.up * 1.25f;

                // All NPCs stay frozen & keep tracking/glancing straight toward BOTH of them running into the dark woods!
                UpdateCrowdDanceOrFreeze(dt, trackMid, freezeNow: true);

                cam.SetLens(28f, focusDist: Vector3.Distance(fixedCakeCamPos, trackMid), focusRange: 12.0f, bokehStrength: 0.12f);
                cam.ApplyPose(fixedCakeCamPos, trackMid, Time.time, 0.010f, 0.25f);
            }, captureAtU: 0.66f);

            cast.SetHouseFrontDoorsOpen(false);
            if (yardMoonGo) yardMoonGo.SetActive(false);
        }
    }
}
