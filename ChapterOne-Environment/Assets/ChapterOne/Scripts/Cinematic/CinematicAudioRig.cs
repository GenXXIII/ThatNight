using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Multi-layer cinematic audio mixer supporting smooth music crossfades (Phleng Kar -> Romvong),
    /// environmental ambience (morning birds, crowd murmur, night forest wind), J-cuts/L-cuts,
    /// horror sub-drone swells, and crisp close-mic supernatural whispers.
    /// </summary>
    public sealed class CinematicAudioRig
    {
        readonly GameObject root;
        readonly AudioSource musicSrc;
        readonly AudioSource ambienceSrc;
        readonly AudioSource droneSrc;
        readonly AudioSource sfxSrc;

        readonly AudioClip phlengKar;
        readonly AudioClip romvong;
        readonly AudioClip whisper;
        readonly AudioClip subDrone;
        readonly AudioClip crowdAmb;
        readonly AudioClip footstepsDirt;
        readonly AudioClip morningBirds;
        readonly AudioClip rooster;
        readonly AudioClip forestWind;
        readonly AudioClip tensionClimb;

        float targetMusicVol, targetAmbVol, targetDroneVol;

        public CinematicAudioRig(Transform parent, ChapterOneDirector director)
        {
            root = new GameObject("Wedding Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            musicSrc    = MakeSource("MusicDeck", loop: true);
            ambienceSrc = MakeSource("AmbienceDeck", loop: true);
            droneSrc    = MakeSource("HorrorDroneDeck", loop: true);
            sfxSrc      = MakeSource("SfxAndWhisperDeck", loop: false);

            phlengKar     = Resources.Load<AudioClip>("Audio/Cinematic/PhlengKarMorning") ?? Resources.Load<AudioClip>("KhmerWeddingMusic");
            romvong       = Resources.Load<AudioClip>("Audio/Cinematic/RomvongEvening") ?? Resources.Load<AudioClip>("KhmerWeddingMusic");
            whisper       = Resources.Load<AudioClip>("Audio/Cinematic/SupernaturalWhisper");
            subDrone      = Resources.Load<AudioClip>("Audio/Cinematic/HorrorSubDrone");
            crowdAmb      = Resources.Load<AudioClip>("Audio/Cinematic/WeddingCrowdAmbience");
            footstepsDirt = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsDirt");
            forestWind    = Resources.Load<AudioClip>("ClearWindOnly");
            morningBirds  = director && director.ambience ? director.ambience.morningBirds : null;
            rooster       = director ? director.clipRooster : null;
            tensionClimb  = director ? director.clipHorrorTensionClimb : null;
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
            if (musicSrc)    musicSrc.volume    = Mathf.MoveTowards(musicSrc.volume, targetMusicVol, dt * 0.42f);
            if (ambienceSrc) ambienceSrc.volume = Mathf.MoveTowards(ambienceSrc.volume, targetAmbVol, dt * 0.45f);
            if (droneSrc)    droneSrc.volume    = Mathf.MoveTowards(droneSrc.volume, targetDroneVol, dt * 0.35f);
        }

        public void PlayMorningBirds(float vol = 0.24f)
        {
            SetLoop(ambienceSrc, morningBirds, vol, ref targetAmbVol);
            if (rooster && sfxSrc) sfxSrc.PlayOneShot(rooster, 0.36f);
        }

        public void PlayPhlengKar(float vol = 0.34f)
        {
            if (musicSrc) musicSrc.pitch = 1.0f;
            SetLoop(musicSrc, phlengKar, vol, ref targetMusicVol);
        }

        public void PlayRomvong(float vol = 0.42f)
        {
            if (musicSrc) musicSrc.pitch = 1.0f;
            SetLoop(musicSrc, romvong, vol, ref targetMusicVol);
        }

        /// <summary>Bright, lively upbeat happy dance song for evening wedding celebration!</summary>
        public void PlayHappyDanceSong(float vol = 0.44f)
        {
            if (musicSrc) musicSrc.pitch = 1.22f;
            SetLoop(musicSrc, romvong, vol, ref targetMusicVol);
        }

        public void PlayCrowdAmbience(float vol = 0.18f)
        {
            SetLoop(ambienceSrc, crowdAmb, vol, ref targetAmbVol);
        }

        public void PlayForestWind(float vol = 0.26f)
        {
            SetLoop(ambienceSrc, forestWind, vol, ref targetAmbVol);
        }

        public void SetHorrorDrone(float vol)
        {
            if (vol > 0.005f) SetLoop(droneSrc, subDrone, vol, ref targetDroneVol);
            else targetDroneVol = 0f;
        }

        public void DuckMusic(float vol) => targetMusicVol = Mathf.Clamp01(vol);
        public void DuckAmbience(float vol) => targetAmbVol = Mathf.Clamp01(vol);

        public void PlayFootsteps(float vol = 0.36f)
        {
            if (footstepsDirt && sfxSrc) sfxSrc.PlayOneShot(footstepsDirt, vol);
        }

        public void PlayWhisper(float vol = 0.78f)
        {
            if (whisper && sfxSrc) sfxSrc.PlayOneShot(whisper, vol);
        }

        public void PlayTensionClimb(float vol = 0.30f)
        {
            if (tensionClimb && sfxSrc) sfxSrc.PlayOneShot(tensionClimb, vol);
        }

        public void HardSilenceAll()
        {
            targetMusicVol = targetAmbVol = targetDroneVol = 0f;
            if (musicSrc)    { musicSrc.volume = 0f; musicSrc.Stop(); }
            if (ambienceSrc) { ambienceSrc.volume = 0f; ambienceSrc.Stop(); }
            if (droneSrc)    { droneSrc.volume = 0f; droneSrc.Stop(); }
            if (sfxSrc)      sfxSrc.Stop();
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root);
        }

        static void SetLoop(AudioSource src, AudioClip clip, float vol, ref float targetVol)
        {
            if (!src) return;
            if (!clip) { targetVol = 0f; return; }
            if (src.clip != clip)
            {
                src.clip = clip;
                src.Play();
            }
            else if (!src.isPlaying)
            {
                src.Play();
            }
            targetVol = vol;
        }
    }
}
