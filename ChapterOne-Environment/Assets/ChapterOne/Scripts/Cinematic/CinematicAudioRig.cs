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
        readonly AudioSource musicCrossfadeOutSrc;
        readonly AudioLowPassFilter musicCrossfadeLowPass;
        readonly AudioSource ambSrc;
        readonly AudioSource ambLayer2Src;
        readonly AudioSource droneSrc;
        readonly AudioLowPassFilter droneLowPass;
        readonly AudioSource tensionSrc;
        readonly AudioLowPassFilter tensionLowPass;

        // Authored 44.1 kHz cinematic tracks
        readonly AudioClip phlengKarMorning;
        readonly AudioClip haeKonKomlosMarch;
        readonly AudioClip eveningGreetingSoft;
        readonly AudioClip khmerDiscoEvening;
        readonly AudioClip clayfaceHighTensionRiser;
        readonly AudioClip clayfacePulseLow;
        readonly AudioClip clayfaceCutOff;
        readonly AudioClip horrorShockStinger;
        readonly AudioClip nightHorrorEscalationBed;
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
        float targetMusicLowPassHz = 22000f;
        float targetDroneLowPassHz = 22000f;
        float targetTensionLowPassHz = 22000f;
        float targetTensionPitch = 1.0f;
        float musicFadeSpeed = 1.25f;
        float crossfadeOutSpeed = 1.15f;
        float droneFadeSpeed = 2.20f;
        float tensionFadeSpeed = 1.30f;
        float smoothedMusicVoiceDuck = 1.0f;
        float smoothedAmbVoiceDuck = 1.0f;
        bool pauseDroneWhenSilent;

        public CinematicAudioRig(Transform parent, ChapterOneDirector director)
        {
            root = new GameObject("Wedding Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            sfxSrc       = MakeSource("SfxFoleyDeck", loop: false);
            musicSrc     = MakeSource("KhmerMusicDeck", loop: true);
            musicLowPass = musicSrc.gameObject.AddComponent<AudioLowPassFilter>();
            musicLowPass.cutoffFrequency = 22000f;
            musicCrossfadeOutSrc  = MakeSource("KhmerMusicCrossfadeDeck", loop: true);
            musicCrossfadeLowPass = musicCrossfadeOutSrc.gameObject.AddComponent<AudioLowPassFilter>();
            musicCrossfadeLowPass.cutoffFrequency = 22000f;
            ambSrc       = MakeSource("PrimaryAmbienceDeck", loop: true);
            ambLayer2Src = MakeSource("SecondaryAmbienceDeck", loop: true);
            droneSrc     = MakeSource("HorrorSubDroneDeck", loop: true);
            droneLowPass = droneSrc.gameObject.AddComponent<AudioLowPassFilter>();
            droneLowPass.cutoffFrequency = 22000f;
            tensionSrc   = MakeSource("HorrorTensionDeck", loop: false);
            tensionLowPass = tensionSrc.gameObject.AddComponent<AudioLowPassFilter>();
            tensionLowPass.cutoffFrequency = 22000f;

            phlengKarMorning         = Resources.Load<AudioClip>("Audio/Cinematic/PhlengKarMorning");
            haeKonKomlosMarch        = Resources.Load<AudioClip>("Audio/Remake/HaeKonKomlosMarch");
            eveningGreetingSoft      = Resources.Load<AudioClip>("Audio/Remake/EveningGreetingSoft");
            khmerDiscoEvening        = Resources.Load<AudioClip>("Audio/Remake/KhmerDiscoEvening");
            clayfaceHighTensionRiser = Resources.Load<AudioClip>("Audio/Remake/ClayfaceHighTensionRiser");
            clayfacePulseLow         = Resources.Load<AudioClip>("Audio/Remake/ClayfacePulseLow");
            clayfaceCutOff           = Resources.Load<AudioClip>("Audio/Remake/ClayfaceCutOff");
            horrorShockStinger       = Resources.Load<AudioClip>("Audio/Remake/HorrorShockStinger");
            nightHorrorEscalationBed = Resources.Load<AudioClip>("Audio/Remake/NightHorrorEscalationBed");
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

            // Guarantee all primary music & Sompeah swell clips are synchronously preloaded so Beat 1 is NEVER silent!
            PreloadClip(haeKonKomlosMarch);
            PreloadClip(eveningGreetingSoft);
            PreloadClip(khmerDiscoEvening);
            PreloadClip(clayfacePulseLow);
            PreloadClip(clayfaceHighTensionRiser);
            PreloadClip(clayfaceCutOff);
            PreloadClip(horrorShockStinger);
            PreloadClip(nightHorrorEscalationBed);
            PreloadClip(mournfulTroLament);
        }

        static void PreloadClip(AudioClip clip)
        {
            if (clip && clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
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
            // Smooth dialogue ducking: clearly lowers songs under speech while keeping background songs audible!
            float wantMusicDuck = voiceSpeaking ? 0.46f : 1.0f;
            float wantAmbDuck   = voiceSpeaking ? 0.40f : 1.0f;
            float duckRate = voiceSpeaking ? 4.2f : 1.6f;
            smoothedMusicVoiceDuck = Mathf.MoveTowards(smoothedMusicVoiceDuck, wantMusicDuck, dt * duckRate);
            smoothedAmbVoiceDuck   = Mathf.MoveTowards(smoothedAmbVoiceDuck,   wantAmbDuck,   dt * duckRate);

            float mix      = Mathf.Max(0.28f, BackgroundMixScale);
            float musicMix = Mathf.Clamp(mix * 1.16f, 0.68f, 1.0f);

            if (musicSrc)
            {
                musicSrc.volume = Mathf.MoveTowards(musicSrc.volume, targetMusicVol * musicMix * smoothedMusicVoiceDuck, dt * musicFadeSpeed);
                if (targetMusicVol <= 0.002f && musicSrc.volume <= 0.003f && musicSrc.isPlaying)
                    musicSrc.Stop();
            }
            if (musicCrossfadeOutSrc && musicCrossfadeOutSrc.isPlaying)
            {
                musicCrossfadeOutSrc.volume = Mathf.MoveTowards(musicCrossfadeOutSrc.volume, 0f, dt * crossfadeOutSpeed);
                if (musicCrossfadeOutSrc.volume <= 0.003f)
                    musicCrossfadeOutSrc.Stop();
            }
            if (musicLowPass)
            {
                float logCur = Mathf.Log(Mathf.Clamp(musicLowPass.cutoffFrequency, 240f, 22000f));
                float logTgt = Mathf.Log(Mathf.Clamp(targetMusicLowPassHz, 240f, 22000f));
                musicLowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(logCur, logTgt, 1f - Mathf.Exp(-dt * 4.2f)));
            }
            if (ambSrc)       ambSrc.volume       = Mathf.MoveTowards(ambSrc.volume,       targetAmbVol     * mix * smoothedAmbVoiceDuck, dt * 0.85f);
            if (ambLayer2Src) ambLayer2Src.volume = Mathf.MoveTowards(ambLayer2Src.volume, targetAmb2Vol    * mix * smoothedAmbVoiceDuck, dt * 0.85f);
            if (droneSrc)
            {
                droneSrc.volume = Mathf.MoveTowards(droneSrc.volume, targetDroneVol * musicMix * (voiceSpeaking ? 0.48f : 1.0f), dt * droneFadeSpeed);
                if (targetDroneVol <= 0.003f && droneSrc.volume <= 0.004f && droneSrc.isPlaying)
                {
                    if (pauseDroneWhenSilent) droneSrc.Pause();
                    else droneSrc.Stop();
                }
            }
            if (droneLowPass)
            {
                float logCur = Mathf.Log(Mathf.Clamp(droneLowPass.cutoffFrequency, 260f, 22000f));
                float logTgt = Mathf.Log(Mathf.Clamp(targetDroneLowPassHz, 260f, 22000f));
                droneLowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(logCur, logTgt, 1f - Mathf.Exp(-dt * 5.2f)));
            }
            if (tensionSrc)
            {
                tensionSrc.volume = Mathf.MoveTowards(tensionSrc.volume, targetTensionVol * (voiceSpeaking ? 0.80f : 1.0f), dt * tensionFadeSpeed);
                tensionSrc.pitch  = Mathf.MoveTowards(tensionSrc.pitch, targetTensionPitch, dt * 0.22f);
                if (targetTensionVol <= 0.004f && tensionSrc.volume <= 0.005f && tensionSrc.isPlaying)
                    tensionSrc.Stop();
            }
            if (tensionLowPass)
            {
                float logCur = Mathf.Log(Mathf.Clamp(tensionLowPass.cutoffFrequency, 260f, 22000f));
                float logTgt = Mathf.Log(Mathf.Clamp(targetTensionLowPassHz, 260f, 22000f));
                tensionLowPass.cutoffFrequency = Mathf.Exp(Mathf.Lerp(logCur, logTgt, 1f - Mathf.Exp(-dt * 2.6f)));
            }
        }

        /// <summary>
        /// Smooth dual-deck music switcher: transfers any currently playing track onto musicCrossfadeOutSrc
        /// to fade out cleanly while the new track fades smoothly in on musicSrc (zero abrupt hard cuts!).
        /// </summary>
        void SwitchMusicSmooth(AudioClip clip, float vol, float lowPassHz, bool snapImmediate, float fadeSpeed)
        {
            musicFadeSpeed = Mathf.Max(0.22f, fadeSpeed);
            targetMusicVol = Mathf.Clamp01(vol);
            if (!musicSrc || !clip) return;

            bool switchingClip = (musicSrc.clip != clip);
            if (switchingClip)
            {
                // Hand off old playing track to crossfade-out deck for silky smooth musical transition!
                if (!snapImmediate && musicCrossfadeOutSrc && musicSrc.isPlaying && musicSrc.clip != null && musicSrc.volume > 0.01f)
                {
                    musicCrossfadeOutSrc.clip = musicSrc.clip;
                    musicCrossfadeOutSrc.time = Mathf.Clamp(musicSrc.time, 0f, Mathf.Max(0f, musicSrc.clip.length - 0.05f));
                    musicCrossfadeOutSrc.volume = musicSrc.volume;
                    if (musicCrossfadeLowPass && musicLowPass)
                        musicCrossfadeLowPass.cutoffFrequency = musicLowPass.cutoffFrequency;
                    crossfadeOutSpeed = Mathf.Max(0.35f, musicSrc.volume / 1.15f);
                    musicCrossfadeOutSrc.Play();
                }
                else if (musicCrossfadeOutSrc && musicCrossfadeOutSrc.isPlaying)
                {
                    musicCrossfadeOutSrc.Stop();
                }

                musicSrc.clip = clip;
                musicSrc.time = 0f;
                musicSrc.volume = 0f;
                SetMusicLowPass(lowPassHz, snapImmediate: true);
                musicSrc.Play();
            }
            else
            {
                SetMusicLowPass(lowPassHz, snapImmediate);
                if (!musicSrc.isPlaying) musicSrc.Play();
            }

            if (snapImmediate)
            {
                float musicMix = Mathf.Clamp(Mathf.Max(0.28f, BackgroundMixScale) * 1.16f, 0.68f, 1.0f);
                musicSrc.volume = Mathf.Clamp01(vol * musicMix * smoothedMusicVoiceDuck);
            }
        }

        // ---- Music Decks ----
        public void PlayPhlengKar(float vol = 0.34f, float lowPassHz = 22000f)
        {
            PlayHaeKonKomlosMarch(vol, lowPassHz, snapImmediate: false, fadeSpeed: 1.0f);
        }

        public void PlayHaeKonKomlosMarch(float vol = 0.52f, float lowPassHz = 22000f, bool snapImmediate = false, float fadeSpeed = 1.15f)
        {
            var clip = haeKonKomlosMarch ? haeKonKomlosMarch : (phlengKarMorning ? phlengKarMorning : weddingMusicFallback);
            SwitchMusicSmooth(clip, vol, lowPassHz, snapImmediate, fadeSpeed);
        }

        /// <summary>
        /// Soft, warm twilight Khmer guest-greeting song for the Evening Entrance greeting sequence (S21-S25C)
        /// and muffled softly upstairs in the Bridal Room before Neary Maksi begins downstairs!
        /// </summary>
        public void PlayEveningGreetingSoft(float vol = 0.42f, float lowPassHz = 8500f, bool snapImmediate = false, float fadeSpeed = 0.95f)
        {
            var clip = eveningGreetingSoft ? eveningGreetingSoft : (phlengKarMorning ? phlengKarMorning : weddingMusicFallback);
            SwitchMusicSmooth(clip, vol, lowPassHz, snapImmediate, fadeSpeed);
        }

        /// <summary>
        /// ONE smooth continuous Clayface tension sound for the Groom &amp; Bride staring sequence:
        /// Keeps the real morning Hae Jomnon clearly audible as warm muffled background (~720-850 Hz)
        /// while the single unbroken velvety Clayface sound glides smoothly from low + to low ++++++++!
        /// </summary>
        public void SetStareLowBeat(float level01, float haeBedVol = 0.28f, float haeLowPassHz = 1750f, float fadeSpeed = 2.0f)
        {
            float lvl = Mathf.Clamp01(level01);
            PlayHaeKonKomlosMarch(haeBedVol, lowPassHz: haeLowPassHz, snapImmediate: false, fadeSpeed: 1.35f);

            var clip = clayfacePulseLow ? clayfacePulseLow : horrorSubDroneWav;
            if (!droneSrc || !clip) return;
            pauseDroneWhenSilent = false;
            droneFadeSpeed = Mathf.Max(0.65f, fadeSpeed);
            targetDroneVol = Mathf.Lerp(0.36f, 0.72f, lvl);
            targetDroneLowPassHz = Mathf.Lerp(1150f, 11500f, lvl * lvl);

            if (droneSrc.clip != clip)
            {
                droneSrc.loop = true;
                droneSrc.clip = clip;
                droneSrc.time = 0f;
                droneSrc.volume = 0f;
                if (droneLowPass) droneLowPass.cutoffFrequency = targetDroneLowPassHz;
                droneSrc.Play();
            }
            else if (!droneSrc.isPlaying)
            {
                droneSrc.Play();
            }
        }

        /// <summary>
        /// Smooth continuous photo-beat transition during the staring sequence:
        /// Keeps the single smooth Clayface sound flowing unbroken (gentle breath dip, ZERO abrupt cut/pause!)
        /// while keeping morning Hae Jomnon clearly audible as warm background underneath the ceremony snapshot.
        /// </summary>
        public void TriggerStareOffBeat(float cutSfxVol = 0.0f, float haeOffVol = 0.24f)
        {
            pauseDroneWhenSilent = false;
            droneFadeSpeed = 1.6f;
            // Gentle smooth breath dip only — NEVER chop or silence the continuous Clayface tension sound!
            targetDroneVol = Mathf.Max(0.28f, targetDroneVol * 0.72f);

            musicFadeSpeed = 1.8f;
            targetMusicVol = Mathf.Clamp01(haeOffVol);
            SetMusicLowPass(1550f, snapImmediate: false);
        }

        /// <summary>
        /// Seamless musical handoff from low ++++++++ straight into Bride &amp; Groom Sompeah Climax:
        /// NEVER hard-cuts to silence before Sompeah! Crossfades ClayfacePulseLow smoothly into the
        /// key-matched ClayfaceHighTensionRiser swell (F#1 / C#2 / D4 / F#4 / A4) while melting the
        /// underwater morning bed away so the Sompeah climax blooms continuously into the final apex.
        /// </summary>
        public void BeginSompeahClimaxSwell(float vol = 0.96f)
        {
            // Gently melt the underwater morning bed out over ~1.8s
            musicFadeSpeed = 0.22f;
            targetMusicVol = 0f;
            SetMusicLowPass(320f, snapImmediate: false);

            // Gently fade ambience down so the Sompeah harmonic swell owns the frame
            DuckAmbience(0f);

            // Crossfade ClayfacePulseLow smoothly out over ~1.0s while the key-matched Sompeah swell takes over seamlessly!
            pauseDroneWhenSilent = false;
            droneFadeSpeed = 0.95f;
            targetDroneVol = 0f;

            var clip = clayfaceHighTensionRiser ? clayfaceHighTensionRiser : tensionClimb;
            if (!clip || !tensionSrc) return;
            tensionSrc.loop = false;
            targetTensionPitch = 1.0f;
            tensionSrc.pitch = 1.0f;
            targetTensionLowPassHz = 22000f;
            if (tensionLowPass) tensionLowPass.cutoffFrequency = 22000f;
            tensionFadeSpeed = 2.8f;
            targetTensionVol = Mathf.Clamp01(vol);
            tensionSrc.clip = clip;
            tensionSrc.time = 0f;
            tensionSrc.volume = Mathf.Clamp01(vol * 0.76f);
            tensionSrc.Play();
        }

        /// <summary>
        /// One continuous horror bed from the party alert through the forest discovery and title.
        /// </summary>
        public void SetScaryEscalation(float level01, float fadeSpeed = 0.42f)
        {
            float lvl = Mathf.Clamp01(level01);
            var clip = nightHorrorEscalationBed ? nightHorrorEscalationBed : (horrorShockStinger ? horrorShockStinger : tensionClimb);
            if (!clip || !tensionSrc) return;

            tensionFadeSpeed = Mathf.Max(0.14f, fadeSpeed);
            targetTensionVol = lvl;
            // Smooth dark low-pass climb: dark brooding 540 Hz at 30% -> full terrifying 22000 Hz at 80-100% Title peak!
            targetTensionLowPassHz = Mathf.Lerp(540f, 22000f, lvl * lvl);
            targetTensionPitch = Mathf.Lerp(0.95f, 1.07f, lvl);

            if (tensionSrc.clip != clip || !tensionSrc.isPlaying)
            {
                // Loop cleanly so the dark scary bed NEVER runs out early before S41 Title fades completely to black!
                tensionSrc.loop = true;
                tensionSrc.clip = clip;
                tensionSrc.time = 0f;
                tensionSrc.pitch = targetTensionPitch;
                if (tensionLowPass) tensionLowPass.cutoffFrequency = targetTensionLowPassHz;
                tensionSrc.volume = Mathf.Clamp01(lvl * 0.45f);
                tensionSrc.Play();
            }

            // The title remains on the same source; no second drone enters at the peak.
            targetDroneVol = 0f;
        }

        public void StopScaryEscalation(float fadeSpeed = 0.85f)
        {
            tensionFadeSpeed = Mathf.Max(0.2f, fadeSpeed);
            targetTensionVol = 0f;
            targetTensionLowPassHz = 420f;
            droneFadeSpeed = Mathf.Max(0.2f, fadeSpeed);
            targetDroneVol = 0f;
            targetDroneLowPassHz = 360f;
        }

        /// <summary>
        /// Clayface-style LOW beat (legacy wrapper routed through smooth low-pulse deck).
        /// </summary>
        public void SetClayfacePulseLow(float vol = 0.72f, bool snapImmediate = false)
        {
            var clip = clayfacePulseLow ? clayfacePulseLow : horrorSubDroneWav;
            if (!droneSrc || !clip) return;
            pauseDroneWhenSilent = true;
            droneFadeSpeed = snapImmediate ? 24f : 3.2f;
            targetDroneVol = Mathf.Clamp01(vol);
            targetDroneLowPassHz = 22000f;
            if (vol <= 0.005f)
            {
                if (snapImmediate) { droneSrc.volume = 0f; droneSrc.Pause(); }
                return;
            }
            if (droneSrc.clip != clip)
            {
                droneSrc.clip = clip;
                droneSrc.time = 0f;
                droneSrc.Play();
            }
            else if (!droneSrc.isPlaying)
            {
                droneSrc.UnPause();
                if (!droneSrc.isPlaying) droneSrc.Play();
            }
            if (snapImmediate)
            {
                float musicMix = Mathf.Clamp(Mathf.Max(0.28f, BackgroundMixScale) * 1.22f, 0.70f, 1.0f);
                droneSrc.volume = Mathf.Clamp01(vol * musicMix);
            }
        }

        /// <summary>
        /// Clayface-style OFF beat: smoothly cuts the brooding LOW pulse silent and fires the shutter cut hit.
        /// </summary>
        public void TriggerClayfaceCutOff(float vol = 0.62f)
        {
            TriggerStareOffBeat(cutSfxVol: vol, haeOffVol: 0.03f);
        }

        /// <summary>
        /// Visceral night-horror shock layer played on top of the low muffled evening Neary Maksi background
        /// right when Auntie Sreymom screams &amp; Bopha steps out / bolts down the stairs!
        /// </summary>
        public void PlayHorrorShock(float vol = 0.90f)
        {
            var clip = horrorShockStinger ? horrorShockStinger : tensionClimb;
            if (!clip || !tensionSrc) return;
            tensionFadeSpeed = 2.0f;
            targetTensionVol = Mathf.Clamp01(vol);
            tensionSrc.clip = clip;
            tensionSrc.time = 0f;
            tensionSrc.volume = Mathf.Clamp01(vol);
            tensionSrc.Play();
        }

        public void PlayKhmerDiscoEvening(float vol = 0.80f, bool instantHit = false, float lowPassHz = 22000f, float fadeSpeed = 1.05f)
        {
            var clip = khmerDiscoEvening ? khmerDiscoEvening : (romvongEvening ? romvongEvening : weddingMusicFallback);
            SwitchMusicSmooth(clip, vol, lowPassHz, snapImmediate: instantHit, fadeSpeed: fadeSpeed);
        }

        public void PlayMournfulTroLament(float vol = 0.72f)
        {
            var clip = mournfulTroLament ? mournfulTroLament : phlengKarMorning;
            SwitchMusicSmooth(clip, vol, 22000f, snapImmediate: false, fadeSpeed: 0.9f);
        }

        public void SetMusicLowPass(float cutoffHz, bool snapImmediate = false)
        {
            targetMusicLowPassHz = Mathf.Clamp(cutoffHz, 260f, 22000f);
            if (snapImmediate && musicLowPass)
                musicLowPass.cutoffFrequency = targetMusicLowPassHz;
        }

        public void PlayClayfaceHighTensionRiser(float vol = 0.96f)
        {
            BeginSompeahClimaxSwell(vol);
        }

        public void PlayWoodStairCreak(float vol = 0.78f)   { if (woodStairCreak && sfxSrc)   sfxSrc.PlayOneShot(woodStairCreak, vol); }
        public void PlaySilkWhipWhoosh(float vol = 0.62f)   { if (silkWhipWhoosh && sfxSrc)   sfxSrc.PlayOneShot(silkWhipWhoosh, vol); }
        public void PlayRingShimmer(float vol = 0.74f)      { if (ringShimmer && sfxSrc)      sfxSrc.PlayOneShot(ringShimmer, vol); }
        public void PlayTempleBellChime(float vol = 0.70f)  { if (templeBellChime && sfxSrc)  sfxSrc.PlayOneShot(templeBellChime, vol); }
        public void PlayTitleSlamCold(float vol = 0.92f)    { if (titleSlamCold && sfxSrc)    sfxSrc.PlayOneShot(titleSlamCold, vol); }

        public void PlayRomvong(float vol = 0.38f)
        {
            PlayKhmerDiscoEvening(vol, instantHit: false, lowPassHz: 22000f);
        }

        public void PlayHappyDanceSong(float vol = 0.44f)
            => PlayKhmerDiscoEvening(vol, instantHit: false, lowPassHz: 22000f);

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
            pauseDroneWhenSilent = false;
            droneFadeSpeed = 1.25f;
            targetDroneLowPassHz = 22000f;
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
            targetMusicLowPassHz = 22000f;
            targetDroneLowPassHz = 22000f;
            targetTensionLowPassHz = 22000f;
            targetTensionPitch = 1.0f;
            pauseDroneWhenSilent = false;
            if (sfxSrc)         sfxSrc.Stop();
            if (musicSrc)              { musicSrc.volume = 0f; musicSrc.Stop(); }
            if (musicLowPass)          musicLowPass.cutoffFrequency = 22000f;
            if (musicCrossfadeOutSrc)  { musicCrossfadeOutSrc.volume = 0f; musicCrossfadeOutSrc.Stop(); }
            if (musicCrossfadeLowPass) musicCrossfadeLowPass.cutoffFrequency = 22000f;
            if (ambSrc)         { ambSrc.volume = 0f; ambSrc.Stop(); }
            if (ambLayer2Src)   { ambLayer2Src.volume = 0f; ambLayer2Src.Stop(); }
            if (droneSrc)       { droneSrc.volume = 0f; droneSrc.Stop(); }
            if (droneLowPass)   droneLowPass.cutoffFrequency = 22000f;
            if (tensionSrc)     { tensionSrc.loop = false; tensionSrc.pitch = 1f; tensionSrc.volume = 0f; tensionSrc.Stop(); }
            if (tensionLowPass) tensionLowPass.cutoffFrequency = 22000f;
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
