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
        readonly AudioSource sfxSrc;
        readonly AudioClip footstepsDirt;
        readonly AudioClip tensionClimb;

        public CinematicAudioRig(Transform parent, ChapterOneDirector director)
        {
            root = new GameObject("Wedding Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            sfxSrc = MakeSource("SfxDeck", loop: false);
            footstepsDirt = Resources.Load<AudioClip>("Audio/Cinematic/FootstepsDirt");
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

        public void Tick(float dt) { }

        // Background ambient/music loops intentionally muted (clean audio with zero background drone/noise)
        public void PlayMorningBirds(float vol = 0f) { }
        public void PlayPhlengKar(float vol = 0f) { }
        public void PlayRomvong(float vol = 0f) { }
        public void PlayHappyDanceSong(float vol = 0f) { }
        public void PlayCrowdAmbience(float vol = 0f) { }
        public void PlayForestWind(float vol = 0f) { }
        public void SetHorrorDrone(float vol = 0f) { }
        public void DuckMusic(float vol = 0f) { }
        public void DuckAmbience(float vol = 0f) { }
        public void PlayWhisper(float vol = 0f) { }
        public void PlayFlashbackPulse(float vol = 0f) { }

        public void PlayFootsteps(float vol = 0.30f)
        {
            if (footstepsDirt && sfxSrc) sfxSrc.PlayOneShot(footstepsDirt, vol);
        }

        public void PlayTensionClimb(float vol = 0.24f)
        {
            if (tensionClimb && sfxSrc) sfxSrc.PlayOneShot(tensionClimb, vol);
        }

        public void HardSilenceAll()
        {
            if (sfxSrc) sfxSrc.Stop();
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root);
        }
    }
}
