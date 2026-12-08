using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Remastered Cinema-Grade Cambodian Wedding &amp; Psychological Horror Sound Mixer:
    /// - Loads true 44.1 kHz authored tracks (PhlengKarMorning, RomvongEvening, MonkChantingPali,
    ///   WeddingCrowdAmbience, NightInsectsForest, HorrorSubDrone, surface-accurate footsteps,
    ///   wooden door creak, crowd applause, bedsheet rustle, scissors snip, mortar pound, flashlight click).
    /// - Multi-layer ambient architecture: primary + secondary ambient decks (e.g., ForestWind + NightInsects,
    ///   or MorningBirds + WeddingCrowd) plus dedicated controllable Tension deck (NEVER leaks across cuts!).
    /// - Automatically ducks music &amp; ambience smoothly whenever spoken Khmer dialogue plays.
    /// </summary>
    public sealed class CinematicAudioRig
    {
        readonly GameObject root;
        readonly AudioSource sfxSrc;
        readonly AudioSource musicSrc;
        readonly AudioLowPassFilter musicLowPass;
        readonly AudioSource ambSrc;
        readonly AudioSource ambLayer2Src;
        readonly AudioSource droneSrc;
        readonly AudioSource tensionSrc;

        // Authored 44.1 kHz cinematic tracks
        readonly AudioClip phlengKarMorning;
        readonly AudioClip haeKonKomlosMarch;
        readonly AudioClip khmerDiscoEvening;
        readonly AudioClip clayfaceHighTensionRiser;
        readonly AudioClip mournfulTroLament;
        readonly AudioClip woodStairCreak;
        readonly AudioClip silkWhipWhoosh;
        readonly AudioClip ringShimmer;
        readonly AudioClip templeBellChime;
        readonly AudioClip titleSlamCold;
        readonly AudioClip romvongEvening;
        readonly AudioClip monkChantingPali;
        readonly AudioClip weddingMusicFallback;
        readonly AudioClip crowdAmbienceWav;
        readonly AudioClip nightInsectsWav;
        readonly AudioClip forestWind;
        readonly AudioClip horrorSubDroneWav;
        readonly AudioClip whisper;

        // Surface-accurate footsteps & foley
        readonly AudioClip footstepsDirt;
        readonly AudioClip footstepsWoodIndoor;
        readonly AudioClip footstepsWoodRunStairs;
        readonly AudioClip footstepsSprintDirt;
        readonly AudioClip footstepsForestLeaves;
        readonly AudioClip doorCreakOpen;
        readonly AudioClip crowdCheerApplause;
        readonly AudioClip bedsheetRustle;
        readonly AudioClip scissorsSnip;
        readonly AudioClip mortarPound;
        readonly AudioClip flashlightClick;

        // Director clips
        readonly AudioClip tensionClimb;
        readonly AudioClip deepRumble;
        readonly AudioClip shockGasp;
        readonly AudioClip distantCrying;
        readonly AudioClip distantRooster;
        readonly AudioClip nokiaRingtone;
        readonly AudioClip nokiaVibration;
        readonly AudioClip nokiaCallEnded;

        // Crisp procedural accents
        readonly AudioClip woodenKnockClip;
        readonly AudioClip morningBirdsClip;
        readonly AudioClip sacredBellClip;
        readonly AudioClip waterSprinkleClip;

        public float BackgroundMixScale = 0.68f;
        float targetMusicVol;
        float targetAmbVol;
        float targetAmb2Vol;
        float targetDroneVol;
        float targetTensionVol;

        public CinematicAudioRig(Transform parent, ChapterOneDirector director)
        {
            root = new GameObject("Wedding Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            sfxSrc       = MakeSource("SfxFoleyDeck", loop: false);
            musicSrc     = MakeSource("KhmerMusicDeck", loop: true);
            musicLowPass = musicSrc.gameObject.AddComponent<AudioLowPassFilter>();
            musicLowPass.cutoffFrequency = 22000f;
            ambSrc       = MakeSource("PrimaryAmbienceDeck", loop: true);
            ambLayer2Src = MakeSource("SecondaryAmbienceDeck", loop: true);
            droneSrc     = MakeSource("HorrorSubDroneDeck", loop: true);
            tensionSrc   = MakeSource("HorrorTensionDeck", loop: false);

            phlengKarMorning         = Resources.Load<AudioClip>("Audio/Cinematic/PhlengKarMorning");
            haeKonKomlosMarch        = Resources.Load<AudioClip>("Audio/Remake/HaeKonKomlosMarch");
            khmerDiscoEvening        = Resources.Load<AudioClip>("Audio/Remake/KhmerDiscoEvening");
            clayfaceHighTensionRiser = Resources.Load<AudioClip>("Audio/Remake/ClayfaceHighTensionRiser");
            mournfulTroLament        = Resources.Load<AudioClip>("Audio/Remake/MournfulTroLament");
            woodStairCreak           = Resources.Load<AudioClip>("Audio/Remake/WoodStairCreak");
            silkWhipWhoosh           = Resources.Load<AudioClip>("Audio/Remake/SilkWhipWhoosh");
            ringShimmer              = Resources.Load<AudioClip>("Audio/Remake/RingShimmer");
            templeBellChime          = Resources.Load<AudioClip>("Audio/Remake/TempleBellChime");
            titleSlamCold            = Resources.Load<AudioClip>("Audio/Remake/TitleSlamCold");
            romvongEvening           = Resources.Load<AudioClip>("Audio/Cinematic/RomvongEvening");
            monkChantingPali       = Resources.Load<AudioClip>("Audio/Cinematic/MonkChantingPali");
            weddingMusicFallback   = Resources.Load<AudioClip>("KhmerWeddingMusic");
            crowdAmbienceWav       = Resources.Load<AudioClip>("Audio/Cinematic/WeddingCrowdAmbience");
            nightInsectsWav        = Resources.Load<AudioClip>("Audio/Cinematic/NightInsectsForest");
            horrorSubDroneWav      = Resources.Load<AudioClip>("Audio/Cinematic/HorrorSubDrone");
            whisper                = Resources.Load<AudioClip>("Audio/Cinematic/SupernaturalWhisper");
            forestWind             = Resources.Load<AudioClip>("ClearWindOnly");

            footstepsDirt          = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsDirt");
            footstepsWoodIndoor    = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsWoodIndoor");
            footstepsWoodRunStairs = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsWoodRunStairs");
            footstepsSprintDirt    = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsSprintDirt");
            footstepsForestLeaves  = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsForestLeaves");
            doorCreakOpen          = Resources.Load<AudioClip>("Audio/Cinematic/DoorCreakOpen");
            crowdCheerApplause     = Resources.Load<AudioClip>("Audio/Cinematic/CrowdCheerApplause");
            bedsheetRustle         = Resources.Load<AudioClip>("Audio/Cinematic/BedsheetRustle");
            scissorsSnip           = Resources.Load<AudioClip>("Audio/Cinematic/ScissorsSnip");
            mortarPound            = Resources.Load<AudioClip>("Audio/Cinematic/MortarPound");
            flashlightClick        = Resources.Load<AudioClip>("Audio/Cinematic/FlashlightClick");

            tensionClimb   = director ? director.clipHorrorTensionClimb : null;
            deepRumble     = director ? director.clipRumble : null;
            shockGasp      = director ? director.clipShockGasp : null;
            distantCrying  = director ? director.clipWomanCrying : null;
            distantRooster = director ? director.clipRooster : null;
            if (director && director.nokia)
            {
                nokiaRingtone  = director.nokia.ringtoneClip;
                nokiaVibration = director.nokia.vibrationClip;
                nokiaCallEnded = director.nokia.callEndedClip;
            }
            if (!nokiaRingtone)  nokiaRingtone  = Resources.Load<AudioClip>("Audio/Cinematic/NokiaRingtone2006");
            if (!nokiaVibration) nokiaVibration = Resources.Load<AudioClip>("Audio/Cinematic/NokiaVibration");
            if (!nokiaCallEnded) nokiaCallEnded = Resources.Load<AudioClip>("Audio/Cinematic/NokiaCallEnded");
            if (!distantRooster) distantRooster = Resources.Load<AudioClip>("Audio/Cinematic/DistantRooster");
            #if UNITY_EDITOR
            if (!nokiaRingtone)  nokiaRingtone  = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NokiaRingtone2006.wav");
            if (!nokiaVibration) nokiaVibration = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NokiaVibration.wav");
            if (!nokiaCallEnded) nokiaCallEnded = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NokiaCallEnded.wav");
            if (!distantRooster) distantRooster = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/DistantRooster.wav");
            #endif

            woodenKnockClip   = SynthesizeWoodenDoorKnock();
            morningBirdsClip  = SynthesizeMorningBirdsLoop();
            sacredBellClip    = SynthesizeSacredBellChime();
            waterSprinkleClip = SynthesizeHolyWaterSprinkle();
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
            float musicDuck = voiceSpeaking ? 0.24f : 1.0f;
            float ambDuck   = voiceSpeaking ? 0.34f : 1.0f;
            float mix = Mathf.Max(0.20f, BackgroundMixScale);

            if (musicSrc)     musicSrc.volume     = Mathf.MoveTowards(musicSrc.volume,     targetMusicVol   * mix * musicDuck, dt * 0.72f);
            if (ambSrc)       ambSrc.volume       = Mathf.MoveTowards(ambSrc.volume,       targetAmbVol     * mix * ambDuck,   dt * 0.72f);
            if (ambLayer2Src) ambLayer2Src.volume = Mathf.MoveTowards(ambLayer2Src.volume, targetAmb2Vol    * mix * ambDuck,   dt * 0.72f);
            if (droneSrc)     droneSrc.volume     = Mathf.MoveTowards(droneSrc.volume,     targetDroneVol   * mix * (voiceSpeaking ? 0.50f : 1.0f), dt * 0.55f);
            if (tensionSrc)
            {
                tensionSrc.volume = Mathf.MoveTowards(tensionSrc.volume, targetTensionVol * (voiceSpeaking ? 0.45f : 1.0f), dt * 1.1f);
                if (targetTensionVol <= 0.004f && tensionSrc.volume <= 0.005f && tensionSrc.isPlaying)
                    tensionSrc.Stop();
            }
        }

        // ---- Music Decks ----
        public void PlayPhlengKar(float vol = 0.34f, float lowPassHz = 22000f)
        {
            SetMusicLowPass(lowPassHz);
            SetOptionalLoop(musicSrc, phlengKarMorning ? phlengKarMorning : weddingMusicFallback, vol, ref targetMusicVol);
        }

        public void PlayHaeKonKomlosMarch(float vol = 0.72f)
        {
            SetMusicLowPass(22000f);
            SetOptionalLoop(musicSrc, haeKonKomlosMarch ? haeKonKomlosMarch : phlengKarMorning, vol, ref targetMusicVol);
        }

        public void PlayKhmerDiscoEvening(float vol = 0.88f, bool instantHit = false, float lowPassHz = 22000f)
        {
            SetMusicLowPass(lowPassHz);
            var clip = khmerDiscoEvening ? khmerDiscoEvening : (romvongEvening ? romvongEvening : weddingMusicFallback);
            targetMusicVol = vol;
            if (!musicSrc || !clip) return;
            if (musicSrc.clip != clip || instantHit)
            {
                musicSrc.clip = clip;
                musicSrc.time = 0f;
                if (instantHit) musicSrc.volume = Mathf.Clamp01(vol * Mathf.Max(0.25f, BackgroundMixScale));
                musicSrc.Play();
            }
            else if (!musicSrc.isPlaying) musicSrc.Play();
        }

        public void PlayMournfulTroLament(float vol = 0.72f)
        {
            SetMusicLowPass(22000f);
            SetOptionalLoop(musicSrc, mournfulTroLament ? mournfulTroLament : phlengKarMorning, vol, ref targetMusicVol);
        }

        public void SetMusicLowPass(float cutoffHz)
        {
            if (musicLowPass) musicLowPass.cutoffFrequency = Mathf.Clamp(cutoffHz, 260f, 22000f);
        }

        public void PlayClayfaceHighTensionRiser(float vol = 0.92f)
        {
            var clip = clayfaceHighTensionRiser ? clayfaceHighTensionRiser : tensionClimb;
            if (!clip || !tensionSrc) return;
            targetTensionVol = Mathf.Clamp01(vol);
            tensionSrc.clip = clip;
            tensionSrc.time = 0f;
            tensionSrc.volume = Mathf.Clamp01(vol);
            tensionSrc.Play();
        }

        public void PlayWoodStairCreak(float vol = 0.78f)   { if (woodStairCreak && sfxSrc)   sfxSrc.PlayOneShot(woodStairCreak, vol); }
        public void PlaySilkWhipWhoosh(float vol = 0.62f)   { if (silkWhipWhoosh && sfxSrc)   sfxSrc.PlayOneShot(silkWhipWhoosh, vol); }
        public void PlayRingShimmer(float vol = 0.74f)      { if (ringShimmer && sfxSrc)      sfxSrc.PlayOneShot(ringShimmer, vol); }
        public void PlayTempleBellChime(float vol = 0.70f)  { if (templeBellChime && sfxSrc)  sfxSrc.PlayOneShot(templeBellChime, vol); }
        public void PlayTitleSlamCold(float vol = 0.92f)    { if (titleSlamCold && sfxSrc)    sfxSrc.PlayOneShot(titleSlamCold, vol); }

        public void PlayRomvong(float vol = 0.38f)
        {
            SetMusicLowPass(22000f);
            SetOptionalLoop(musicSrc, romvongEvening ? romvongEvening : weddingMusicFallback, vol, ref targetMusicVol);
        }

        public void PlayHappyDanceSong(float vol = 0.44f)
            => SetOptionalLoop(musicSrc, romvongEvening ? romvongEvening : weddingMusicFallback, vol, ref targetMusicVol);

        public void PlayMonkChanting(float vol = 0.36f)
            => SetOptionalLoop(musicSrc, monkChantingPali ? monkChantingPali : phlengKarMorning, vol, ref targetMusicVol);

        // ---- Ambient Decks (Dual-Layer Support) ----
        public void PlayMorningBirds(float vol = 0.24f)
            => SetOptionalLoop(ambSrc, morningBirdsClip, vol, ref targetAmbVol);

        public void PlayCrowdAmbience(float vol = 0.24f)
            => SetOptionalLoop(ambLayer2Src, crowdAmbienceWav ? crowdAmbienceWav : morningBirdsClip, vol, ref targetAmb2Vol);

        public void PlayForestWind(float vol = 0.30f)
        {
            SetOptionalLoop(ambSrc, forestWind ? forestWind : morningBirdsClip, vol, ref targetAmbVol);
            if (nightInsectsWav)
                SetOptionalLoop(ambLayer2Src, nightInsectsWav, vol * 0.68f, ref targetAmb2Vol);
        }

        public void PlayNightInsects(float vol = 0.24f)
            => SetOptionalLoop(ambLayer2Src, nightInsectsWav ? nightInsectsWav : morningBirdsClip, vol, ref targetAmb2Vol);

        public void SetHorrorDrone(float vol = 0.24f)
        {
            if (vol <= 0.005f) { targetDroneVol = 0f; return; }
            SetOptionalLoop(droneSrc, horrorSubDroneWav, vol, ref targetDroneVol);
        }

        public void DuckMusic(float vol = 0f) => targetMusicVol = Mathf.Clamp01(vol);
        public void DuckAmbience(float vol = 0f) { targetAmbVol = Mathf.Clamp01(vol); targetAmb2Vol = Mathf.Clamp01(vol * 0.7f); }

        // ---- Controllable Tension Climb (NEVER leaks past cuts!) ----
        public void PlayTensionClimb(float vol = 0.36f)
        {
            if (!tensionClimb || !tensionSrc) return;
            targetTensionVol = Mathf.Clamp01(vol);
            tensionSrc.clip = tensionClimb;
            tensionSrc.time = 0f;
            tensionSrc.volume = Mathf.Clamp01(vol * 0.55f);
            tensionSrc.Play();
        }

        public void StopTensionClimb(bool immediate = false)
        {
            targetTensionVol = 0f;
            if (immediate && tensionSrc) { tensionSrc.volume = 0f; tensionSrc.Stop(); }
        }

        // ---- Diegetic One-Shot Foley ----
        public void PlayWoodenDoorKnock(float vol = 0.72f)  { if (woodenKnockClip && sfxSrc)        sfxSrc.PlayOneShot(woodenKnockClip, vol); }
        public void PlaySacredBellChime(float vol = 0.40f)  { if (sacredBellClip && sfxSrc)         sfxSrc.PlayOneShot(sacredBellClip, vol); }
        public void PlayHolyWaterSprinkle(float vol = 0.44f){ if (waterSprinkleClip && sfxSrc)      sfxSrc.PlayOneShot(waterSprinkleClip, vol); }
        public void PlayFootsteps(float vol = 0.34f)        { if (footstepsDirt && sfxSrc)          sfxSrc.PlayOneShot(footstepsDirt, vol); }
        public void PlayWoodFootsteps(float vol = 0.38f)    { if (footstepsWoodIndoor && sfxSrc)    sfxSrc.PlayOneShot(footstepsWoodIndoor, vol); }
        public void PlayWoodStairRun(float vol = 0.52f)     { if (footstepsWoodRunStairs && sfxSrc) sfxSrc.PlayOneShot(footstepsWoodRunStairs, vol); }
        public void PlaySprintDirt(float vol = 0.52f)       { if (footstepsSprintDirt && sfxSrc)    sfxSrc.PlayOneShot(footstepsSprintDirt, vol); }
        public void PlayForestFootsteps(float vol = 0.42f)  { if (footstepsForestLeaves && sfxSrc)  sfxSrc.PlayOneShot(footstepsForestLeaves, vol); }
        public void PlayDoorCreakOpen(float vol = 0.54f)    { if (doorCreakOpen && sfxSrc)          sfxSrc.PlayOneShot(doorCreakOpen, vol); }
        public void PlayCrowdCheer(float vol = 0.46f)       { if (crowdCheerApplause && sfxSrc)     sfxSrc.PlayOneShot(crowdCheerApplause, vol); }
        public void PlayBedsheetRustle(float vol = 0.58f)   { if (bedsheetRustle && sfxSrc)         sfxSrc.PlayOneShot(bedsheetRustle, vol); }
        public void PlayScissorsSnip(float vol = 0.48f)     { if (scissorsSnip && sfxSrc)           sfxSrc.PlayOneShot(scissorsSnip, vol); }
        public void PlayMortarPound(float vol = 0.46f)      { if (mortarPound && sfxSrc)            sfxSrc.PlayOneShot(mortarPound, vol); }
        public void PlayFlashlightClick(float vol = 0.46f)  { if (flashlightClick && sfxSrc)        sfxSrc.PlayOneShot(flashlightClick, vol); }
        public void PlayDistantRooster(float vol = 0.32f)   { if (distantRooster && sfxSrc)         sfxSrc.PlayOneShot(distantRooster, vol); }
        public void PlayNokiaRing(float vol = 0.28f)        { if (nokiaRingtone && sfxSrc)          sfxSrc.PlayOneShot(nokiaRingtone, vol); if (nokiaVibration && sfxSrc) sfxSrc.PlayOneShot(nokiaVibration, vol * 0.72f); }
        public void PlayNokiaCallEnded(float vol = 0.36f)   { if (nokiaCallEnded && sfxSrc)         sfxSrc.PlayOneShot(nokiaCallEnded, vol); }
        public void PlayShockGasp(float vol = 0.65f)        { if (shockGasp && sfxSrc)              sfxSrc.PlayOneShot(shockGasp, vol); }
        public void PlayFlashbackPulse(float vol = 0.24f)   { if (deepRumble && sfxSrc)             sfxSrc.PlayOneShot(deepRumble, Mathf.Clamp01(vol * 0.75f)); }
        public void PlayRumble(float vol = 0.38f)           { if (deepRumble && sfxSrc)             sfxSrc.PlayOneShot(deepRumble, vol); }
        public void PlayWhisper(float vol = 0.48f)
        {
            if (whisper && sfxSrc) sfxSrc.PlayOneShot(whisper, vol);
            else if (distantCrying && sfxSrc) sfxSrc.PlayOneShot(distantCrying, vol * 0.35f);
        }

        public void HardSilenceAll()
        {
            targetMusicVol = targetAmbVol = targetAmb2Vol = targetDroneVol = targetTensionVol = 0f;
            if (sfxSrc)       sfxSrc.Stop();
            if (musicSrc)     { musicSrc.volume = 0f; musicSrc.Stop(); }
            if (ambSrc)       { ambSrc.volume = 0f; ambSrc.Stop(); }
            if (ambLayer2Src) { ambLayer2Src.volume = 0f; ambLayer2Src.Stop(); }
            if (droneSrc)     { droneSrc.volume = 0f; droneSrc.Stop(); }
            if (tensionSrc)   { tensionSrc.volume = 0f; tensionSrc.Stop(); }
        }

        public void Dispose()
        {
            if (woodenKnockClip) Object.Destroy(woodenKnockClip);
            if (morningBirdsClip) Object.Destroy(morningBirdsClip);
            if (sacredBellClip) Object.Destroy(sacredBellClip);
            if (waterSprinkleClip) Object.Destroy(waterSprinkleClip);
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
            int total = sr * 8;
            float[] data = new float[total];
            uint rng = 198407u;
            float lp = 0f;
            for (int i = 0; i < total; i++)
            {
                rng = rng * 1664525u + 1013904223u;
                float n = ((rng & 0xFFFF) / 32768f - 1f);
                lp = lp * 0.96f + n * 0.04f;
                float seam = Mathf.Sin((i / (float)total) * Mathf.PI);
                data[i] = lp * 0.055f * (0.4f + 0.6f * seam);
            }
            float[] chirpTimes = { 0.45f, 0.62f, 1.75f, 1.92f, 2.08f, 3.35f, 3.55f, 4.80f, 5.02f, 6.25f, 6.46f, 7.20f };
            float[] chirpBaseF = { 2350f, 2680f, 1980f, 2240f, 2450f, 2750f, 2520f, 2120f, 2390f, 2580f, 2810f, 2260f };
            for (int c = 0; c < chirpTimes.Length; c++)
            {
                int s0 = (int)(chirpTimes[c] * sr);
                int len = (int)(0.14f * sr);
                float phase = 0f;
                for (int i = 0; i < len && (s0 + i) < total; i++)
                {
                    float u = i / (float)len;
                    float f = chirpBaseF[c] * (1f + 0.20f * Mathf.Sin(u * Mathf.PI * 2f));
                    phase += (Mathf.PI * 2f * f) / sr;
                    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-2.4f * u);
                    data[s0 + i] += Mathf.Sin(phase) * env * 0.16f;
                }
            }
            var clip = AudioClip.Create("CambodianMorningBirds", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip SynthesizeSacredBellChime()
        {
            const int sr = 44100;
            int total = (int)(sr * 1.85f);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float s = Mathf.Sin(t * Mathf.PI * 2f * 1046.5f) * Mathf.Exp(-2.2f * t) * 0.45f
                        + Mathf.Sin(t * Mathf.PI * 2f * 2098.0f) * Mathf.Exp(-4.0f * t) * 0.22f
                        + Mathf.Sin(t * Mathf.PI * 2f * 3148.0f) * Mathf.Exp(-7.2f * t) * 0.12f;
                data[i] = s * Mathf.Clamp01(t / 0.006f);
            }
            var clip = AudioClip.Create("SacredKhmerChime", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip SynthesizeHolyWaterSprinkle()
        {
            const int sr = 44100;
            int total = (int)(sr * 1.15f);
            float[] data = new float[total];
            uint rng = 551923u;
            float[] splashT = { 0.05f, 0.38f, 0.72f };
            for (int k = 0; k < splashT.Length; k++)
            {
                int s0 = (int)(splashT[k] * sr);
                int len = (int)(0.25f * sr);
                float hpPrev = 0f;
                for (int i = 0; i < len && (s0 + i) < total; i++)
                {
                    rng = rng * 1664525u + 1013904223u;
                    float wn = ((rng & 0xFFFF) / 32768f - 1f);
                    float hp = wn - hpPrev * 0.78f;
                    hpPrev = wn;
                    float u = i / (float)len;
                    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-4.6f * u);
                    data[s0 + i] += hp * env * 0.20f;
                }
            }
            var clip = AudioClip.Create("HolyWaterSprinkle", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
