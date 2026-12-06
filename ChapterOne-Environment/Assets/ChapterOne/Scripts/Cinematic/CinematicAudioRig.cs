using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Resident-Evil-grade cinematic foley &amp; atmosphere mixer:
    /// - Crisp diegetic foley (3-tap wooden bedroom door knock, dirt/timber footsteps, startled gasps,
    ///   subterranean dread thuds, horror tension climbs, and distant midnight whispers).
    /// - Respects clean drone-free audio by default while allowing optional background atmosphere scaling
    ///   via OpeningFlowConfig.backgroundAtmosphereMix, with automatic voice ducking when Khmer lines play.
    /// </summary>
    public sealed class CinematicAudioRig
    {
        readonly GameObject root;
        readonly AudioSource sfxSrc;
        readonly AudioSource musicSrc;
        readonly AudioSource ambSrc;

        readonly AudioClip footstepsDirt;
        readonly AudioClip tensionClimb;
        readonly AudioClip deepRumble;
        readonly AudioClip shockGasp;
        readonly AudioClip whisper;
        readonly AudioClip distantCrying;
        readonly AudioClip woodenKnockClip;
        readonly AudioClip weddingMusic;
        readonly AudioClip forestWind;

        public float BackgroundMixScale = 0.0f;
        float targetMusicVol;
        float targetAmbVol;

        public CinematicAudioRig(Transform parent, ChapterOneDirector director)
        {
            root = new GameObject("Wedding Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            sfxSrc   = MakeSource("SfxFoleyDeck", loop: false);
            musicSrc = MakeSource("OptionalMusicDeck", loop: true);
            ambSrc   = MakeSource("OptionalAmbienceDeck", loop: true);

            footstepsDirt = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsDirt");
            whisper       = Resources.Load<AudioClip>("Audio/Cinematic/SupernaturalWhisper");
            weddingMusic  = Resources.Load<AudioClip>("KhmerWeddingMusic");
            forestWind    = Resources.Load<AudioClip>("ClearWindOnly");

            tensionClimb  = director ? director.clipHorrorTensionClimb : null;
            deepRumble    = director ? director.clipRumble : null;
            shockGasp     = director ? director.clipShockGasp : null;
            distantCrying = director ? director.clipWomanCrying : null;

            woodenKnockClip = SynthesizeWoodenDoorKnock();
        }

        AudioSource MakeSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        public void Tick(float dt)
        {
            bool voiceSpeaking = ChapterOneNarrative.Instance != null && ChapterOneNarrative.Instance.IsVoiceAudioPlaying;
            float duck = voiceSpeaking ? 0.28f : 1.0f;
            if (musicSrc) musicSrc.volume = Mathf.MoveTowards(musicSrc.volume, targetMusicVol * BackgroundMixScale * duck, dt * 0.55f);
            if (ambSrc)   ambSrc.volume   = Mathf.MoveTowards(ambSrc.volume,   targetAmbVol   * BackgroundMixScale * duck, dt * 0.55f);
        }

        public void PlayMorningBirds(float vol = 0f) { targetAmbVol = 0f; }
        public void PlayCrowdAmbience(float vol = 0f) { targetAmbVol = 0f; }
        public void SetHorrorDrone(float vol = 0f) { }

        public void PlayPhlengKar(float vol = 0.25f) => SetOptionalLoop(musicSrc, weddingMusic, vol, ref targetMusicVol);
        public void PlayRomvong(float vol = 0.28f) => SetOptionalLoop(musicSrc, weddingMusic, vol, ref targetMusicVol);
        public void PlayHappyDanceSong(float vol = 0.30f) => SetOptionalLoop(musicSrc, weddingMusic, vol, ref targetMusicVol);
        public void PlayForestWind(float vol = 0.22f) => SetOptionalLoop(ambSrc, forestWind, vol, ref targetAmbVol);

        public void DuckMusic(float vol = 0f) => targetMusicVol = Mathf.Clamp01(vol);
        public void DuckAmbience(float vol = 0f) => targetAmbVol = Mathf.Clamp01(vol);

        /// <summary>Authentic 3-tap knuckles knock on solid Cambodian teak bedroom door.</summary>
        public void PlayWoodenDoorKnock(float vol = 0.72f)
        {
            if (woodenKnockClip && sfxSrc) sfxSrc.PlayOneShot(woodenKnockClip, vol);
        }

        public void PlayFootsteps(float vol = 0.32f)
        {
            if (footstepsDirt && sfxSrc) sfxSrc.PlayOneShot(footstepsDirt, vol);
        }

        public void PlayShockGasp(float vol = 0.52f)
        {
            if (shockGasp && sfxSrc) sfxSrc.PlayOneShot(shockGasp, vol);
        }

        public void PlayFlashbackPulse(float vol = 0.20f)
        {
            if (deepRumble && sfxSrc) sfxSrc.PlayOneShot(deepRumble, Mathf.Clamp01(vol * 0.75f));
        }

        public void PlayRumble(float vol = 0.34f)
        {
            if (deepRumble && sfxSrc) sfxSrc.PlayOneShot(deepRumble, vol);
        }

        public void PlayTensionClimb(float vol = 0.34f)
        {
            if (tensionClimb && sfxSrc) sfxSrc.PlayOneShot(tensionClimb, vol);
        }

        public void PlayWhisper(float vol = 0.42f)
        {
            if (whisper && sfxSrc) sfxSrc.PlayOneShot(whisper, vol);
            else if (distantCrying && sfxSrc) sfxSrc.PlayOneShot(distantCrying, vol * 0.35f);
        }

        public void HardSilenceAll()
        {
            targetMusicVol = targetAmbVol = 0f;
            if (sfxSrc) sfxSrc.Stop();
            if (musicSrc) { musicSrc.volume = 0f; musicSrc.Stop(); }
            if (ambSrc)   { ambSrc.volume = 0f; ambSrc.Stop(); }
        }

        public void Dispose()
        {
            if (woodenKnockClip) Object.Destroy(woodenKnockClip);
            if (root) Object.Destroy(root);
        }

        void SetOptionalLoop(AudioSource src, AudioClip clip, float vol, ref float tgt)
        {
            tgt = vol;
            if (BackgroundMixScale <= 0.005f || !src || !clip) return;
            if (src.clip != clip) { src.clip = clip; src.Play(); }
            else if (!src.isPlaying) src.Play();
        }

        static AudioClip SynthesizeWoodenDoorKnock()
        {
            const int sr = 44100;
            int total = (int)(sr * 0.62f);
            float[] data = new float[total];
            float[] tapTimes = { 0.02f, 0.20f, 0.39f };
            float[] tapGains = { 0.78f, 0.90f, 1.00f };

            for (int k = 0; k < tapTimes.Length; k++)
            {
                int s0 = (int)(tapTimes[k] * sr);
                int len = (int)(0.13f * sr);
                for (int i = 0; i < len && (s0 + i) < total; i++)
                {
                    float t = i / (float)sr;
                    // Hollow teak door body resonance (142 Hz + 286 Hz + crisp 920 Hz knuckle transient)
                    float body = Mathf.Sin(t * Mathf.PI * 2f * 142f) * Mathf.Exp(-36f * t) * 0.68f
                               + Mathf.Sin(t * Mathf.PI * 2f * 286f) * Mathf.Exp(-58f * t) * 0.38f
                               + Mathf.Sin(t * Mathf.PI * 2f * 920f) * Mathf.Exp(-160f * t) * 0.28f;
                    data[s0 + i] += body * tapGains[k];
                }
            }
            var clip = AudioClip.Create("WoodenDoorKnock3Tap", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
