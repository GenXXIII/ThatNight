using System;
using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    public readonly struct CinematicCue
    {
        public readonly float StartU;
        public readonly DialogueSpeaker Speaker;
        public readonly string Name;
        public readonly string Text;
        public readonly string VoiceId;

        public CinematicCue(float startU, DialogueSpeaker speaker, string name, string text, string voiceId = null)
        {
            StartU = startU;
            Speaker = speaker;
            Name = name;
            Text = text;
            VoiceId = voiceId;
        }
    }

    public sealed class WeddingCinematicContext
    {
        public ChapterOneDirector Director;
        public ChapterOneNarrative Narrative;
        public CinematicCameraRig Cam;
        public CinematicLightingRig Light;
        public CinematicAudioRig Audio;
        public CinematicPropFactory Props;
        public CinematicCastManager Cast;
        public OpeningFlowConfig Config = OpeningFlowConfig.Default();
        public float DurationScale = 1.0f;
        public bool SkipRequested;

        public void SetBanner(string time, string title, string meaning) => Director.SetCinematicBannerExternal(time, title, meaning);
        public void HideBanner() => Director.HideCinematicBannerExternal();
        public void SetEventName(string khmerName, string englishName = null) => Director.SetEventNameCaption(khmerName, englishName);
        public void ClearEventName() => Director.ClearEventNameCaption();
        public void SetSubtitle(DialogueSpeaker speaker, string name, string text, string voiceId = null) => Narrative?.SetCinematicSubtitle(speaker, name, text, voiceId);
        public void ClearSubtitle() => Narrative?.ClearCinematicSubtitle();
        public void SetHardBlack() => Director.SetFadeImmediate(1f);

        /// <summary>
        /// Runs a timed shot while synchronizing dialogue subtitles, VoxCPM2 Khmer voice playback,
        /// and KhmerFaceSyncRig lip-sync &amp; speaking hand gestures to normalized shot time u [0..1].
        /// </summary>
        public IEnumerator RunDialogueShot(
            string shotId,
            float duration,
            CinematicCue[] cues,
            Action<float, float> onFrame,
            float captureAtU = 0.55f,
            float fadeInDur = 0f,
            float fadeOutDur = 0f,
            bool horrorFlashback = false)
        {
            int activeIdx = -1;
            // Keep each recorded performance audible until its next cue, including
            // the last line before the shot clears the subtitle and audio source.
            // Fast review captures intentionally keep their abbreviated timing.
            if (Narrative != null && DurationScale >= 0.5f && cues != null)
            {
                for (int i = 0; i < cues.Length; i++)
                {
                    float endU = i + 1 < cues.Length ? cues[i + 1].StartU : 1f;
                    float span = endU - cues[i].StartU;
                    float voiceSeconds = Narrative.GetVoiceDuration(cues[i].VoiceId);
                    float readableSeconds = Narrative.GetSubtitleReadingDuration(cues[i].Text, cues[i].VoiceId);
                    if (span > 0f)
                        duration = Mathf.Max(duration, Mathf.Max(voiceSeconds + 0.3f, readableSeconds) / (span * DurationScale));
                }
            }
            yield return RunShot(shotId, duration, (u, dt) =>
            {
                if (cues != null && cues.Length > 0)
                {
                    int best = -1;
                    for (int i = 0; i < cues.Length; i++)
                        if (u >= cues[i].StartU) best = i;
                    if (best != activeIdx)
                    {
                        activeIdx = best;
                        if (best >= 0)
                            SetSubtitle(cues[best].Speaker, cues[best].Name, cues[best].Text, cues[best].VoiceId);
                        else
                            ClearSubtitle();
                    }
                }
                onFrame?.Invoke(u, dt);
            }, fadeInDur, fadeOutDur, captureAtU, horrorFlashback);
            ClearSubtitle();
        }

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
            Cam?.ForceSnapNextFrame();
            // Let 2 clean rendered frames settle completely hidden in pure black (eliminates spawn hitch on fade-in!)
            yield return null;
            yield return null;
            if (holdSeconds > 0.001f)
                yield return new WaitForSeconds(holdSeconds * DurationScale);
            // Snap all actors right AFTER the black hold so walking smoothedSpeed NEVER decays to zero before frame 0!
            Cast.SnapAllPosesImmediate();
            Cam?.ForceSnapNextFrame();
        }

        /// <summary>
        /// Deterministic, zero-flicker cinema shot runner with Horror-Flashback &amp; 2026 Clayface-trailer
        /// film-shutter fade-in / fade-out curves:
        /// - Standard shots: crisp exponential reveal out of pure black.
        /// - Horror Flashback shots (horrorFlashback = true): involuntary memory shutter pulse — sharp snap
        ///   out of pure black, fleeting cold-desaturated dread memory flash settling into warm daylight,
        ///   and an abrupt haunting shutter drop back into darkness (pure visual horror memory, zero descriptions!).
        /// </summary>
        public IEnumerator RunShot(
            string shotId,
            float duration,
            Action<float, float> onFrame,
            float fadeInDur = 0f,
            float fadeOutDur = 0f,
            float captureAtU = 0.52f,
            bool horrorFlashback = false)
        {
            float scaledDur = Mathf.Max(0.24f, duration * DurationScale);
            float fIn  = Mathf.Min(fadeInDur  * DurationScale, scaledDur * 0.45f);
            float fOut = Mathf.Min(fadeOutDur * DurationScale, scaledDur * 0.45f);

            // Position camera & actors on frame 0 BEFORE revealing from black, resetting operator inertia across hard cuts!
            Director.SetFadeImmediate(fIn > 0.001f ? 1f : 0f);
            Cam?.ForceSnapNextFrame();
            onFrame?.Invoke(0f, 0.016f);

            float elapsed = 0f;
            bool captured = false;
            bool hadChill = false;
            while (elapsed < scaledDur)
            {
                float frameDt = Time.deltaTime;
                float dt = Mathf.Min(frameDt, 0.05f);
                // Shot progress must use the same real time as voice playback and actor
                // gestures. Capping elapsed time makes low frame rates desync dialogue and feet.
                elapsed += frameDt;
                float u = Mathf.Clamp01(elapsed / scaledDur);

                float inAlpha = 0f;
                if (fIn > 0.001f && elapsed < fIn)
                {
                    float t = Mathf.Clamp01(elapsed / fIn);
                    // Horror flashback snaps sharper out of pure black (Pow 3.4) with a subtle involuntary micro-flutter!
                    float baseFade = Mathf.Pow(1f - t, horrorFlashback ? 3.4f : 2.8f);
                    float flutter = horrorFlashback ? (Mathf.Sin(t * Mathf.PI * 3f) * 0.09f * (1f - t)) : 0f;
                    inAlpha = Mathf.Clamp01(baseFade + flutter);
                }
                float outAlpha = 0f;
                if (fOut > 0.001f && elapsed > scaledDur - fOut)
                {
                    float t = Mathf.Clamp01((elapsed - (scaledDur - fOut)) / fOut);
                    outAlpha = Mathf.Pow(t, horrorFlashback ? 2.8f : 2.4f);
                }
                Director.SetFadeImmediate(Mathf.Clamp01(Mathf.Max(inAlpha, outAlpha)));

                // Subtle haunting horror-flashback color memory chill on entry & exit of flashback beats!
                if (horrorFlashback && Cam != null)
                {
                    float entryChill = Mathf.Clamp01(1f - elapsed / (0.48f * DurationScale));
                    float exitChill  = fOut > 0.001f ? Mathf.Clamp01((elapsed - (scaledDur - fOut * 1.4f)) / Mathf.Max(0.05f, fOut * 1.4f)) : 0f;
                    float chill = Mathf.Max(entryChill * entryChill, exitChill * exitChill);
                    if (chill > 0.01f)
                    {
                        hadChill = true;
                        Cam.SetGrade(horrorBlend: chill * 0.44f, warmthShift: Mathf.Lerp(0.18f, -0.22f, chill), exposure: Mathf.Lerp(1.04f, 0.94f, chill));
                    }
                    else if (hadChill)
                    {
                        hadChill = false;
                        Cam.SetGrade(horrorBlend: 0f, warmthShift: 0.16f, exposure: 1.05f);
                    }
                }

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
        ChapterOneDirector activeDirector;
        CinematicCameraRig activeCamRig;
        CinematicAudioRig activeAudioRig;
        CinematicPropFactory activeProps;
        CinematicCastManager activeCast;
        bool prevSubtitles = true;
        bool prevBilingual = true;
        bool prevVoiceAudio = true;
        bool cleanedUp;

        /// <summary>
        /// Immediately disposes all spawned actors (including Bride on bed), props, lights, overlays,
        /// and audio rigs — safe to call before StopAllCoroutines() so restarting/switching openings
        /// NEVER leaves a duplicate Bride frozen in the scene!
        /// </summary>
        public void ForceCleanup()
        {
            if (cleanedUp) return;
            cleanedUp = true;

            if (activeDirector)
            {
                if (activeDirector.ActivePictureOverlay)
                    activeDirector.ActivePictureOverlay.Hide();
                if (activeDirector.narrative)
                {
                    activeDirector.narrative.ClearCinematicSubtitle();
                    activeDirector.narrative.ShowSubtitles = prevSubtitles;
                    activeDirector.narrative.ShowBilingualKhmerSubtitles = prevBilingual;
                    activeDirector.narrative.EnableKhmerVoiceAudio = prevVoiceAudio;
                }
            }
            if (activeCast != null)
            {
                activeCast.SetCoupleNightEscapeAttire(false);
                activeCast.SetHeroNecklaceVisible(false);
                activeCast.Dispose();
                activeCast = null;
            }
            if (activeAudioRig != null)
            {
                activeAudioRig.HardSilenceAll();
                activeAudioRig.Dispose();
                activeAudioRig = null;
            }
            if (activeProps != null)
            {
                activeProps.DisposeAll();
                activeProps = null;
            }
            if (activeCamRig != null)
            {
                activeCamRig.Restore();
                activeCamRig = null;
            }
            if (activeDirector)
            {
                activeDirector.PrepareForWeddingCinematic(false);
                activeDirector.UnregisterActiveOrchestrator(this);
                activeDirector = null;
            }
        }

        public IEnumerator RunFullOpeningCinematic(ChapterOneDirector director, bool captureReviewFrames = false, string captureDir = null)
            => RunFullOpeningCinematic(director, OpeningFlowConfig.Default(), captureReviewFrames, captureDir);

        public IEnumerator RunFullOpeningCinematic(
            ChapterOneDirector director,
            OpeningFlowConfig config,
            bool captureReviewFrames = false,
            string captureDir = null)
        {
            if (config.cameraMotionScale <= 0.01f) config = OpeningFlowConfig.Default();
            // Always clean up any previous interrupted cinematic session before spawning a fresh cast!
            director.CleanupActiveWeddingCinematic();

            cleanedUp = false;
            activeDirector = director;
            director.RegisterActiveOrchestrator(this);

            director.PrepareForWeddingCinematic(true);
            var cam = Camera.main ?? (director.envCamera ? director.envCamera.GetComponent<Camera>() : null);
            var camRig = new CinematicCameraRig(cam, director.envCamera)
            {
                CaptureFramesEnabled = captureReviewFrames,
                CaptureOutputDir = captureDir,
                MotionScale = config.cameraMotionScale,
                HandheldScale = config.handheldEnergy
            };
            var lightRig = new CinematicLightingRig(director.lighting, camRig);
            var audioRig = new CinematicAudioRig(director.transform, director)
            {
                BackgroundMixScale = config.backgroundAtmosphereMix
            };
            var props = new CinematicPropFactory();
            var cast = new CinematicCastManager(director.mother, director.groom, props);
            activeCamRig = camRig;
            activeAudioRig = audioRig;
            activeProps = props;
            activeCast = cast;

            cast.SetCoupleNightEscapeAttire(false);
            cast.SetHeroNecklaceVisible(false);

            var ctx = new WeddingCinematicContext
            {
                Director = director,
                Narrative = director.narrative,
                Cam = camRig,
                Light = lightRig,
                Audio = audioRig,
                Props = props,
                Cast = cast,
                Config = config,
                DurationScale = captureReviewFrames ? 0.16f : config.GetPacingMultiplier()
            };

            prevSubtitles = director.narrative ? director.narrative.ShowSubtitles : true;
            prevBilingual = director.narrative ? director.narrative.ShowBilingualKhmerSubtitles : true;
            prevVoiceAudio = director.narrative ? director.narrative.EnableKhmerVoiceAudio : true;
            try
            {
                if (director.narrative)
                {
                    director.narrative.ShowSubtitles = true;
                    director.narrative.ShowBilingualKhmerSubtitles = true;
                    director.narrative.EnableKhmerVoiceAudio = config.enableKhmerVoiceAudio;
                    director.narrative.StopAllCoroutines();
                }
                if (director.ambience) director.ambience.ForceSilenceImmediate();
                // Warm up all shaders synchronously before frame 0 to guarantee zero cyan async placeholders!
                Shader.WarmupAllShaders();
                props.CreateHouseCeremonyInteriorEnhancements();
                yield return ctx.FadeToBlack(0.24f);

                var wakeUp          = new WakeUpAndDawnSection();
                var clayfaceMontage = new ClayfaceWeddingMontageSection();
                var entrance        = new EntranceDisplaySection();
                var roomTalk        = new BridalRoomConversationSection();
                var nightEnd        = new NightPartyAndForestSection();

                int startIdx = (int)config.startAct;
                if (startIdx <= (int)OpeningStartAct.Act0_WakeUpShock)
                    yield return wakeUp.Play(ctx);
                if (startIdx <= (int)OpeningStartAct.Act2_CeremonyMontage)
                    yield return clayfaceMontage.Play(ctx);
                if (startIdx <= (int)OpeningStartAct.Act3_EveningEntrance)
                    yield return entrance.Play(ctx);
                if (startIdx <= (int)OpeningStartAct.Act4_BridalRoom)
                    yield return roomTalk.Play(ctx);
                yield return nightEnd.Play(ctx, startAtHorrorAlertOnly: config.startAct == OpeningStartAct.Act6_HorrorAlertToForestOnly);
            }
            finally
            {
                ForceCleanup();
            }
        }
    }
}
