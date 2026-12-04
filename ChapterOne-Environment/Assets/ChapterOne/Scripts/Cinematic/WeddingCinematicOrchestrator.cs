using System;
using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    public sealed class WeddingCinematicContext
    {
        public ChapterOneDirector Director;
        public ChapterOneNarrative Narrative;
        public CinematicCameraRig Cam;
        public CinematicLightingRig Light;
        public CinematicAudioRig Audio;
        public CinematicPropFactory Props;
        public CinematicCastManager Cast;
        public float DurationScale = 1.0f;

        public void SetBanner(string time, string title, string meaning) => Director.SetCinematicBannerExternal(time, title, meaning);
        public void HideBanner() => Director.HideCinematicBannerExternal();
        public void SetHardBlack() => Director.SetFadeImmediate(1f);

        public IEnumerator FadeToBlack(float dur) => Director.FadeToBlackExternal(dur * DurationScale);
        public IEnumerator FadeFromBlack(float dur) => Director.FadeFromBlackExternal(dur * DurationScale);

        /// <summary>
        /// Crisp Clayface-trailer black beat (or dramatic multi-second dark hold):
        /// keeps screen pure black while staging the next shot, snapping every active actor's bones & IK
        /// immediately into mid-motion/pose so frame 0 fades in with ZERO twitching, popping, or flash!
        /// </summary>
        public IEnumerator BlackBeat(float holdSeconds, Action onBlack)
        {
            Director.SetFadeImmediate(1f);
            onBlack?.Invoke();
            if (holdSeconds > 0.001f)
                yield return new WaitForSeconds(holdSeconds * DurationScale);
            // Snap all actors right AFTER the black hold so walking smoothedSpeed NEVER decays to zero before frame 0!
            Cast.SnapAllPosesImmediate();
        }

        /// <summary>
        /// Deterministic, zero-flicker cinema shot runner with built-in frame-accurate Clayface fade-in / fade-out.
        /// Drives screen fade synchronously per frame (no competing coroutines!) while camera and characters
        /// stay smoothly in continuous motion through both the fade-in and fade-out ramps.
        /// </summary>
        public IEnumerator RunShot(
            string shotId,
            float duration,
            Action<float, float> onFrame,
            float fadeInDur = 0f,
            float fadeOutDur = 0f,
            float captureAtU = 0.52f)
        {
            float scaledDur = Mathf.Max(0.24f, duration * DurationScale);
            float fIn  = Mathf.Min(fadeInDur  * DurationScale, scaledDur * 0.45f);
            float fOut = Mathf.Min(fadeOutDur * DurationScale, scaledDur * 0.45f);

            // Position camera & actors on frame 0 BEFORE revealing from black (zero stale-frame flash!)
            Director.SetFadeImmediate(fIn > 0.001f ? 1f : 0f);
            onFrame?.Invoke(0f, 0.016f);

            float elapsed = 0f;
            bool captured = false;
            while (elapsed < scaledDur)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / scaledDur);

                // Smooth cinema quadratic fade ramps driven deterministically every frame
                float inAlpha = 0f;
                if (fIn > 0.001f && elapsed < fIn)
                {
                    float t = Mathf.Clamp01(elapsed / fIn);
                    float easeOut = 1f - (1f - t) * (1f - t);
                    inAlpha = 1f - easeOut;
                }
                float outAlpha = 0f;
                if (fOut > 0.001f && elapsed > scaledDur - fOut)
                {
                    float t = Mathf.Clamp01((elapsed - (scaledDur - fOut)) / fOut);
                    outAlpha = t * t;
                }
                Director.SetFadeImmediate(Mathf.Clamp01(Mathf.Max(inAlpha, outAlpha)));

                Audio.Tick(dt);
                onFrame?.Invoke(u, dt);

                if (Cam.CaptureFramesEnabled && !captured && !string.IsNullOrEmpty(shotId) && u >= captureAtU)
                {
                    captured = true;
                    yield return new WaitForEndOfFrame();
                    Cam.CaptureFrameNow(shotId);
                    continue;
                }
                yield return null;
            }

            if (fOut > 0.001f)
                Director.SetFadeImmediate(1f);
            else
                Director.SetFadeImmediate(0f);
        }
    }

    /// <summary>
    /// Master orchestrator for the Redesigned Daytime Khmer Wedding Opening Cinematic
    /// (Clayface-trailer rhythmic montage + Resident-Evil-style flexible cinema cameras — zero evening events):
    ///   1. MorningWeddingSection  : Hae Kon Komlos (80 behind NPCs, 3 cameras) + Slow Stair Descent & Groom Watching
    ///   2. WeddingMontageSection  : Fixed-morning Bride Walk (w/ Mother holding hand + 3 Sub-Brides behind)
    ///                               & Groom waiting in front <-> 7 Daytime Ceremony Views -> Upright Sompeah Climax
    ///   3. EntranceDisplaySection : 2.0s black screen -> Symmetrical Entrance Display (Groom+3 Sub-Grooms Left,
    ///                               Bride+3 Sub-Brides Right, 16 NPCs walking through) -> THAT NIGHT title card.
    /// Triggered directly after Bopha's makeup conversation with Mother (and via F6 in Play Mode).
    /// </summary>
    public sealed class WeddingCinematicOrchestrator
    {
        public IEnumerator RunFullOpeningCinematic(ChapterOneDirector director, bool captureReviewFrames = false, string captureDir = null)
        {
            director.PrepareForWeddingCinematic(true);
            var cam = Camera.main ?? (director.envCamera ? director.envCamera.GetComponent<Camera>() : null);
            var camRig = new CinematicCameraRig(cam, director.envCamera)
            {
                CaptureFramesEnabled = captureReviewFrames,
                CaptureOutputDir = captureDir
            };
            var lightRig = new CinematicLightingRig(director.lighting, camRig);
            var audioRig = new CinematicAudioRig(director.transform, director);
            var props = new CinematicPropFactory();
            var cast = new CinematicCastManager(director.mother, director.groom, props);

            var ctx = new WeddingCinematicContext
            {
                Director = director,
                Narrative = director.narrative,
                Cam = camRig,
                Light = lightRig,
                Audio = audioRig,
                Props = props,
                Cast = cast,
                DurationScale = captureReviewFrames ? 0.16f : 1.0f
            };

            bool prevSubtitles = director.narrative ? director.narrative.ShowSubtitles : true;
            try
            {
                // Pure visual & musical opening cinematic: nobody speaks / ZERO subtitles displayed!
                if (director.narrative)
                {
                    director.narrative.ShowSubtitles = false;
                    director.narrative.StopAllCoroutines();
                }
                if (director.ambience) director.ambience.SetScene(AmbienceScene.Silent);
                yield return ctx.FadeToBlack(0.26f);

                var morning  = new MorningWeddingSection();
                var montage  = new WeddingMontageSection();
                var entrance = new EntranceDisplaySection();

                yield return morning.Play(ctx);
                yield return montage.Play(ctx);
                yield return entrance.Play(ctx);
            }
            finally
            {
                if (director.narrative) director.narrative.ShowSubtitles = prevSubtitles;
                audioRig.HardSilenceAll();
                audioRig.Dispose();
                cast.Dispose();
                props.DisposeAll();
                camRig.Restore();
                director.PrepareForWeddingCinematic(false);
            }
        }
    }
}
