using System;
using System.Collections;
using System.IO;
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
        bool pendingSmoothReveal;

        public void SetBanner(string time, string title, string meaning) => Director.SetCinematicBannerExternal(time, title, meaning);
        public void HideBanner() => Director.HideCinematicBannerExternal();
        public void SetHardBlack() { pendingSmoothReveal = false; Director.SetFadeImmediate(1f); }

        public IEnumerator FadeToBlack(float dur) => Director.FadeToBlackExternal(dur * DurationScale);
        public IEnumerator FadeFromBlack(float dur) => Director.FadeFromBlackExternal(dur * DurationScale);

        /// <summary>
        /// Smooth AAA transition: fades out to black, places & pre-warms characters while black
        /// so their pose/walk/run is ALREADY running smoothly, and defers the fade-in reveal until
        /// the next RunShot has already positioned the new camera on frame 0 (zero old-camera flash!).
        /// </summary>
        public IEnumerator QuickDissolve(Action onBlack)
        {
            yield return FadeToBlack(0.42f);
            onBlack?.Invoke();
            // Let animators settle cleanly into their live stride/pose while still black!
            yield return new WaitForSeconds(0.18f * DurationScale);
            Cam.ForceSnapNextFrame();
            pendingSmoothReveal = true;
        }

        public IEnumerator RunShot(string shotId, float duration, Action<float, float> onFrame, float captureAtU = 0.55f)
        {
            float scaledDur = Mathf.Max(0.24f, duration * DurationScale);
            // Pre-tick frame 0 BEFORE revealing from black so the new camera & live character movement
            // are already running smoothly when the fade-in opens!
            onFrame?.Invoke(0f, 0.016f);
            if (pendingSmoothReveal)
            {
                pendingSmoothReveal = false;
                Director.StartCoroutine(FadeFromBlack(0.46f));
            }
            return Cam.RunShot(shotId, scaledDur, (u, dt) =>
            {
                Audio.Tick(dt);
                onFrame?.Invoke(u, dt);
            }, captureAtU);
        }
    }

    /// <summary>
    /// Master orchestrator for the AAA Khmer Wedding Opening Cinematic (5 modular sections:
    /// MorningWedding -> AfternoonWedding -> EveningWedding -> SupernaturalTransition -> ForestClimax).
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

            try
            {
                if (director.ambience) director.ambience.SetScene(AmbienceScene.Silent);
                yield return ctx.FadeToBlack(1.0f);

                var morning = new MorningWeddingSection();
                var afternoon = new AfternoonWeddingSection();
                var evening = new EveningWeddingSection();
                var transition = new SupernaturalTransitionSection();
                var climax = new ForestClimaxSection();

                yield return morning.Play(ctx);
                yield return afternoon.Play(ctx);
                yield return evening.Play(ctx);
                yield return transition.Play(ctx, evening);
                yield return climax.Play(ctx, evening);
            }
            finally
            {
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
