using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// ACT V — TOP-OF-FOREST VILLAGE SEARCH CLIMAX:
    /// Cuts DIRECTLY from watching Bopha & Groom disappear into the dark forest
    /// -> High TOP-OF-FOREST aerial view looking down through the dark forest canopy
    ///    as Mother and 10 uniquely dressed villagers search the dark woods with flashlights
    /// -> Final mysterious whisper -> Hard cut to black -> THAT NIGHT title card.
    /// (Big-tree arrival shots removed per direction — mystery stays completely preserved!)
    /// </summary>
    public sealed class ForestClimaxSection
    {
        public IEnumerator Play(WeddingCinematicContext ctx, EveningWeddingSection evening)
        {
            var cast = ctx.Cast;
            var props = ctx.Props;
            var cam = ctx.Cam;

            ctx.Director.currentScene = GameScene.Scene08_Disappearance;
            if (evening.BassRig) evening.BassRig.SetActive(false);

            // Keep ghost strictly hidden (never shown directly in opening!)
            if (ctx.Director.ghostWoman)
            {
                ctx.Director.ghostWoman.SetState(GhostAnimState.Hidden);
                ctx.Director.ghostWoman.gameObject.SetActive(false);
            }

            // =====================================================================
            // SHOT 028 — TOP-OF-FOREST AERIAL VIEW: VILLAGERS SEARCHING WITH FLASHLIGHTS!
            // =====================================================================
            var searchers = new List<(KhmerHumanAnimator anim, Vector3 startPos, Vector3 endPos)>();
            var flashlights = new List<GameObject>();
            // Deep inside the actual dense dark forest canopy behind the village!
            Vector3 searchZoneCenter = new(-26.0f, 20.90f, 70.0f);

            yield return ctx.QuickDissolve(() =>
            {
                ctx.Light.ApplyMoonlitHorrorForest();
                ctx.Audio.DuckMusic(0f);
                ctx.Audio.PlayForestWind(0.34f);
                ctx.Audio.SetHorrorDrone(0.44f);
                ctx.SetBanner("10:30 PM  ·  THE FOREST EDGE", "THE VILLAGE SEARCHES THE WOODS",
                    "Mother and villagers fan out through the dark forest canopy with flashlights, searching for Bopha and Vanna...");

                cast.ClearAllLookTargets();
                if (cast.Bride) cast.Bride.gameObject.SetActive(false);
                if (cast.Groom) cast.Groom.gameObject.SetActive(false);

                // Spread Mother + all 10 uniquely dressed villagers wide across the dark forest trees with crisp sweeping Spot lights!
                var allSearchActors = new List<KhmerHumanAnimator>();
                if (cast.Mother) allSearchActors.Add(cast.Mother);
                allSearchActors.AddRange(cast.CoreGuests);

                for (int i = 0; i < allSearchActors.Count; i++)
                {
                    var actor = allSearchActors[i];
                    if (!actor) continue;
                    actor.gameObject.SetActive(true);
                    actor.mode = KhmerAnimMode.SearchFlashlight;
                    actor.emotion = KhmerEmotion.Worried;

                    float fanAngle = Mathf.Lerp(-76f, 76f, i / (float)Mathf.Max(1, allSearchActors.Count - 1)) * Mathf.Deg2Rad;
                    float rowLag = (i % 3) * 6.5f;
                    Vector3 st = searchZoneCenter + new Vector3(Mathf.Sin(fanAngle) * (9.0f + rowLag * 0.7f), 0f, -14.0f - rowLag);
                    Vector3 en = searchZoneCenter + new Vector3(Mathf.Sin(fanAngle) * (24.0f + rowLag), 0f, 16.0f + Mathf.Cos(fanAngle) * 10.0f);
                    st.y = CinematicCameraRig.GroundHeightAt(st.x, st.z, SiteLayout.HillElevation) + 0.02f;
                    en.y = CinematicCameraRig.GroundHeightAt(en.x, en.z, SiteLayout.HillElevation) + 0.02f;

                    Vector3 dir = (en - st); dir.y = 0f;
                    actor.transform.SetPositionAndRotation(st, dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir.normalized) : Quaternion.identity);
                    actor.ResetMotionTracking();
                    flashlights.Add(props.CreateVillagerSearchFlashlight(actor.transform, i));
                    searchers.Add((actor, st, en));
                }
            });

            if (ctx.Narrative)
            {
                ctx.Narrative.PlaySequence(new List<DialogueLine>
                {
                    new(DialogueSpeaker.Mother, "Mother", "Bopha!! Vanna!! Where are you?! Someone check deeper in the trees!!", 4.5f)
                });
            }

            // Sweeping HIGH TOP-OF-FOREST aerial crane gliding above the dark treetops watching 11 flashlight pools search the forest!
            cam.SetLens(24f, focusDist: 38f, focusRange: 50f, bokehStrength: 0f);
            Vector3 aerialA = searchZoneCenter + new Vector3(-11.0f, 26.0f, -18.0f);
            Vector3 aerialB = searchZoneCenter + new Vector3(  8.0f, 38.0f,  -8.0f);
            bool silenced = false;
            bool finalWhisper = false;

            yield return ctx.RunShot("S28_Forest_TopOfForestVillageSearch", 6.5f, (u, dt) =>
            {
                float s = Mathf.SmoothStep(0f, 1f, u);
                for (int i = 0; i < searchers.Count; i++)
                {
                    var (anim, st, en) = searchers[i];
                    if (!anim) continue;
                    Vector3 p = Vector3.Lerp(st, en, s);
                    p.y = CinematicCameraRig.GroundHeightAt(p.x, p.z, SiteLayout.HillElevation) + 0.02f;
                    Vector3 dir = (en - st); dir.y = 0f;
                    float weaveYaw = Mathf.Sin(Time.time * 1.4f + i * 1.1f) * 22f;
                    anim.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, weaveYaw, 0f));
                }
                if (!silenced && u >= 0.78f)
                {
                    silenced = true;
                    ctx.Audio.HardSilenceAll();
                }
                if (!finalWhisper && u >= 0.85f)
                {
                    finalWhisper = true;
                    ctx.Audio.PlayWhisper(0.95f);
                }
                Vector3 eye = Vector3.Lerp(aerialA, aerialB, s);
                Vector3 look = searchZoneCenter + new Vector3(0f, 1.5f, Mathf.Lerp(-2f, 6f, s));
                cam.ApplyPose(eye, look, Time.time, 0.015f, 0.20f);
            }, captureAtU: 0.45f);

            foreach (var fl in flashlights) if (fl) fl.SetActive(false);

            // INSTANT HARD CUT TO PURE BLACK on the whisper's final breath!
            ctx.SetHardBlack();
            ctx.HideBanner();
            ctx.Director.SetCinematicLetterbox(false);
            yield return new WaitForSeconds(1.25f * ctx.DurationScale);

            // Title Card Reveal
            ctx.Director.SetTitleCard(true);
            yield return new WaitForSeconds(5.2f * ctx.DurationScale);
            ctx.Director.SetTitleCard(false);
        }
    }
}
