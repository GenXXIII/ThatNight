using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Resident-Evil-grade cinematic foley, traditional Phleng Kar music, and living Cambodian ambience mixer:
    /// - Crisp diegetic foley (3-tap wooden bedroom door knock, dirt/timber footsteps, sacred brass Popil bell chime,
    ///   holy-water sprinkle droplets, startled gasps, subterranean dread thuds, and midnight whispers).
    /// - Living morning birdsong, warm village wedding murmur, and subtle psychological horror tension drone,
    ///   all automatically ducking smoothly to 22% whenever spoken human Khmer dialogue plays!
    /// </summary>
    public sealed class CinematicAudioRig
    {
        readonly GameObject root;
        readonly AudioSource sfxSrc;
        readonly AudioSource musicSrc;
        readonly AudioSource ambSrc;
        readonly AudioSource droneSrc;

        readonly AudioClip footstepsDirt;
        readonly AudioClip tensionClimb;
        readonly AudioClip deepRumble;
        readonly AudioClip shockGasp;
        readonly AudioClip whisper;
        readonly AudioClip distantCrying;
        readonly AudioClip weddingMusic;
        readonly AudioClip forestWind;

        readonly AudioClip woodenKnockClip;
        readonly AudioClip morningBirdsClip;
        readonly AudioClip crowdMurmurClip;
        readonly AudioClip sacredBellClip;
        readonly AudioClip waterSprinkleClip;
        readonly AudioClip horrorDroneClip;

        public float BackgroundMixScale = 0.62f;
        float targetMusicVol;
        float targetAmbVol;
        float targetDroneVol;

        public CinematicAudioRig(Transform parent, ChapterOneDirector director)
        {
            root = new GameObject("Wedding Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            sfxSrc   = MakeSource("SfxFoleyDeck", loop: false);
            musicSrc = MakeSource("PhlengKarMusicDeck", loop: true);
            ambSrc   = MakeSource("VillageAmbienceDeck", loop: true);
            droneSrc = MakeSource("HorrorSubDroneDeck", loop: true);

            footstepsDirt = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsDirt");
            whisper       = Resources.Load<AudioClip>("Audio/Cinematic/SupernaturalWhisper");
            weddingMusic  = Resources.Load<AudioClip>("KhmerWeddingMusic");
            forestWind    = Resources.Load<AudioClip>("ClearWindOnly");

            tensionClimb  = director ? director.clipHorrorTensionClimb : null;
            deepRumble    = director ? director.clipRumble : null;
            shockGasp     = director ? director.clipShockGasp : null;
            distantCrying = director ? director.clipWomanCrying : null;

            woodenKnockClip   = SynthesizeWoodenDoorKnock();
            morningBirdsClip  = SynthesizeMorningBirdsLoop();
            crowdMurmurClip   = SynthesizeWarmCrowdMurmurLoop();
            sacredBellClip    = SynthesizeSacredBellChime();
            waterSprinkleClip = SynthesizeHolyWaterSprinkle();
            horrorDroneClip   = SynthesizeSubHorrorDroneLoop();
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
            float duck = voiceSpeaking ? 0.22f : 1.0f;
            float mix = Mathf.Max(0.15f, BackgroundMixScale);
            if (musicSrc) musicSrc.volume = Mathf.MoveTowards(musicSrc.volume, targetMusicVol * mix * duck, dt * 0.65f);
            if (ambSrc)   ambSrc.volume   = Mathf.MoveTowards(ambSrc.volume,   targetAmbVol   * mix * duck, dt * 0.65f);
            if (droneSrc) droneSrc.volume = Mathf.MoveTowards(droneSrc.volume, targetDroneVol * mix * (voiceSpeaking ? 0.45f : 1.0f), dt * 0.50f);
        }

        public void PlayMorningBirds(float vol = 0.22f) => SetOptionalLoop(ambSrc, morningBirdsClip, vol, ref targetAmbVol);
        public void PlayCrowdAmbience(float vol = 0.18f) => SetOptionalLoop(ambSrc, crowdMurmurClip, vol, ref targetAmbVol);
        public void SetHorrorDrone(float vol = 0.20f)
        {
            if (vol <= 0.005f)
            {
                targetDroneVol = 0f;
                return;
            }
            SetOptionalLoop(droneSrc, horrorDroneClip, vol, ref targetDroneVol);
        }

        public void PlayPhlengKar(float vol = 0.26f) => SetOptionalLoop(musicSrc, weddingMusic, vol, ref targetMusicVol);
        public void PlayRomvong(float vol = 0.28f) => SetOptionalLoop(musicSrc, weddingMusic, vol, ref targetMusicVol);
        public void PlayHappyDanceSong(float vol = 0.30f) => SetOptionalLoop(musicSrc, weddingMusic, vol, ref targetMusicVol);
        public void PlayForestWind(float vol = 0.24f) => SetOptionalLoop(ambSrc, forestWind ? forestWind : morningBirdsClip, vol, ref targetAmbVol);

        public void DuckMusic(float vol = 0f) => targetMusicVol = Mathf.Clamp01(vol);
        public void DuckAmbience(float vol = 0f) => targetAmbVol = Mathf.Clamp01(vol);

        public void PlayWoodenDoorKnock(float vol = 0.72f)
        {
            if (woodenKnockClip && sfxSrc) sfxSrc.PlayOneShot(woodenKnockClip, vol);
        }

        public void PlaySacredBellChime(float vol = 0.36f)
        {
            if (sacredBellClip && sfxSrc) sfxSrc.PlayOneShot(sacredBellClip, vol);
        }

        public void PlayHolyWaterSprinkle(float vol = 0.40f)
        {
            if (waterSprinkleClip && sfxSrc) sfxSrc.PlayOneShot(waterSprinkleClip, vol);
        }

        public void PlayFootsteps(float vol = 0.30f)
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
            targetMusicVol = targetAmbVol = targetDroneVol = 0f;
            if (sfxSrc) sfxSrc.Stop();
            if (musicSrc) { musicSrc.volume = 0f; musicSrc.Stop(); }
            if (ambSrc)   { ambSrc.volume = 0f; ambSrc.Stop(); }
            if (droneSrc) { droneSrc.volume = 0f; droneSrc.Stop(); }
        }

        public void Dispose()
        {
            if (woodenKnockClip) Object.Destroy(woodenKnockClip);
            if (morningBirdsClip) Object.Destroy(morningBirdsClip);
            if (crowdMurmurClip) Object.Destroy(crowdMurmurClip);
            if (sacredBellClip) Object.Destroy(sacredBellClip);
            if (waterSprinkleClip) Object.Destroy(waterSprinkleClip);
            if (horrorDroneClip) Object.Destroy(horrorDroneClip);
            if (root) Object.Destroy(root);
        }

        void SetOptionalLoop(AudioSource src, AudioClip clip, float vol, ref float tgt)
        {
            tgt = vol;
            if (!src || !clip) return;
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

        static AudioClip SynthesizeMorningBirdsLoop()
        {
            const int sr = 24000;
            int total = sr * 6;
            float[] data = new float[total];
            uint rng = 198407u;
            float lp = 0f;
            for (int i = 0; i < total; i++)
            {
                rng = rng * 1664525u + 1013904223u;
                float n = ((rng & 0xFFFF) / 32768f - 1f);
                lp = lp * 0.96f + n * 0.04f;
                float seam = Mathf.Sin((i / (float)total) * Mathf.PI);
                data[i] = lp * 0.06f * (0.4f + 0.6f * seam);
            }
            float[] chirpTimes = { 0.45f, 0.62f, 1.75f, 1.92f, 2.08f, 3.35f, 3.55f, 4.80f, 5.02f };
            float[] chirpBaseF = { 2350f, 2680f, 1980f, 2240f, 2450f, 2750f, 2520f, 2120f, 2390f };
            for (int c = 0; c < chirpTimes.Length; c++)
            {
                int s0 = (int)(chirpTimes[c] * sr);
                int len = (int)(0.13f * sr);
                float phase = 0f;
                for (int i = 0; i < len && (s0 + i) < total; i++)
                {
                    float u = i / (float)len;
                    float f = chirpBaseF[c] * (1f + 0.18f * Mathf.Sin(u * Mathf.PI * 2f));
                    phase += (Mathf.PI * 2f * f) / sr;
                    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-2.5f * u);
                    data[s0 + i] += Mathf.Sin(phase) * env * 0.14f;
                }
            }
            var clip = AudioClip.Create("CambodianMorningBirds", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip SynthesizeWarmCrowdMurmurLoop()
        {
            const int sr = 24000;
            int total = sr * 5;
            float[] data = new float[total];
            uint rng = 77319u;
            float b0 = 0f, b1 = 0f;
            for (int i = 0; i < total; i++)
            {
                rng = rng * 1664525u + 1013904223u;
                float wn = ((rng & 0xFFFF) / 32768f - 1f);
                b0 = b0 * 0.93f + wn * 0.07f;
                b1 = b1 * 0.985f + b0 * 0.015f;
                float t = i / (float)sr;
                float mod = 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f * 0.4f) * Mathf.Cos(t * Mathf.PI * 2f * 0.6f);
                data[i] = (b0 - b1) * 0.22f * mod;
            }
            var clip = AudioClip.Create("WarmWeddingCrowdMurmur", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip SynthesizeSacredBellChime()
        {
            const int sr = 44100;
            int total = (int)(sr * 1.65f);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float s = Mathf.Sin(t * Mathf.PI * 2f * 1046.5f) * Mathf.Exp(-2.4f * t) * 0.45f
                        + Mathf.Sin(t * Mathf.PI * 2f * 2098.0f) * Mathf.Exp(-4.2f * t) * 0.22f
                        + Mathf.Sin(t * Mathf.PI * 2f * 3148.0f) * Mathf.Exp(-7.5f * t) * 0.12f;
                data[i] = s * Mathf.Clamp01(t / 0.006f);
            }
            var clip = AudioClip.Create("SacredKhmerChime", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip SynthesizeHolyWaterSprinkle()
        {
            const int sr = 44100;
            int total = (int)(sr * 1.1f);
            float[] data = new float[total];
            uint rng = 551923u;
            float[] splashT = { 0.05f, 0.38f, 0.72f };
            for (int k = 0; k < splashT.Length; k++)
            {
                int s0 = (int)(splashT[k] * sr);
                int len = (int)(0.24f * sr);
                float hpPrev = 0f;
                for (int i = 0; i < len && (s0 + i) < total; i++)
                {
                    rng = rng * 1664525u + 1013904223u;
                    float wn = ((rng & 0xFFFF) / 32768f - 1f);
                    float hp = wn - hpPrev * 0.78f;
                    hpPrev = wn;
                    float u = i / (float)len;
                    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-4.8f * u);
                    data[s0 + i] += hp * env * 0.18f;
                }
            }
            var clip = AudioClip.Create("HolyWaterSprinkle", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip SynthesizeSubHorrorDroneLoop()
        {
            const int sr = 24000;
            int total = sr * 6;
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                // Seamless 6s loop (integer harmonics of 1/6 Hz) — eerie Resident Evil sub-bass + minor-second shimmer
                float sub = Mathf.Sin(t * Mathf.PI * 2f * 46.0f) * 0.42f
                          + Mathf.Sin(t * Mathf.PI * 2f * 46.5f) * 0.32f
                          + Mathf.Sin(t * Mathf.PI * 2f * 93.0f) * 0.14f
                          + Mathf.Sin(t * Mathf.PI * 2f * 138.5f) * (0.06f + 0.04f * Mathf.Sin(t * Mathf.PI * 2f / 3f));
                data[i] = sub * 0.45f;
            }
            var clip = AudioClip.Create("ResidentEvilSubDrone", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
