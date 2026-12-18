// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// AmbienceController.cs — Environmental Audio Manager
//
// Manages ambient soundscapes for each phase of Chapter 1:
// Dawn, Morning, Ceremony, Reception, Horror.
// 2006 rural Cambodia — Battambang countryside.
// ============================================================================

using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum AmbienceScene
    {
        Silent,
        Dawn,       // 4:00 AM — crickets, distant rooster, pre-dawn stillness
        Morning,    // Early morning — birds, light breeze, household sounds
        Ceremony,   // Afternoon — Phleng Kar music, crowd murmur, celebration
        Reception,  // Evening — festive ambience, music, talking, laughter
        Horror      // Night — silence, distant insects, unsettling atmosphere
    }

    public sealed class AmbienceController : MonoBehaviour
    {
        [Header("Audio Sources")]
        public AudioSource baseLayer;    // Primary ambient loop
        public AudioSource musicLayer;   // Music or secondary loop

        [Header("Clips")]
        public AudioClip dawnAmbience;
        public AudioClip morningBirds;
        public AudioClip ceremonyMusic;
        public AudioClip receptionMusic;
        public AudioClip horrorAmbience;

        AmbienceScene current = AmbienceScene.Silent;
        float targetBaseVolume;
        float targetMusicVolume;

        void Start()
        {
            if (!ceremonyMusic) ceremonyMusic = Resources.Load<AudioClip>("Audio/Remake/HaeKonKomlosMarch") ?? Resources.Load<AudioClip>("Audio/Cinematic/PhlengKarMorning") ?? Resources.Load<AudioClip>("KhmerWeddingMusic");
            if (!receptionMusic) receptionMusic = Resources.Load<AudioClip>("Audio/Remake/KhmerDiscoEvening") ?? Resources.Load<AudioClip>("Audio/Cinematic/RomvongEvening") ?? ceremonyMusic;
            if (!dawnAmbience) dawnAmbience = Resources.Load<AudioClip>("Audio/Cinematic/NightInsectsForest");
            if (!horrorAmbience) horrorAmbience = Resources.Load<AudioClip>("Audio/Cinematic/HorrorSubDrone");

            if (!baseLayer)
            {
                var go1 = new GameObject("Ambience Base").transform;
                go1.SetParent(transform, false);
                baseLayer = go1.gameObject.AddComponent<AudioSource>();
                baseLayer.loop = true;
                baseLayer.spatialBlend = 0;
                baseLayer.playOnAwake = false;
            }

            if (!musicLayer)
            {
                var go2 = new GameObject("Ambience Music").transform;
                go2.SetParent(transform, false);
                musicLayer = go2.gameObject.AddComponent<AudioSource>();
                musicLayer.loop = true;
                musicLayer.spatialBlend = 0;
                musicLayer.playOnAwake = false;
            }
        }

        void Update()
        {
            // Smooth volume transitions
            if (baseLayer)
            {
                baseLayer.volume = Mathf.MoveTowards(baseLayer.volume, targetBaseVolume, Time.deltaTime * 0.5f);
                if (targetBaseVolume <= 0.001f && baseLayer.volume <= 0.002f && baseLayer.isPlaying)
                    baseLayer.Stop();
            }
            if (musicLayer)
            {
                musicLayer.volume = Mathf.MoveTowards(musicLayer.volume, targetMusicVolume, Time.deltaTime * 0.5f);
                if (targetMusicVolume <= 0.001f && musicLayer.volume <= 0.002f && musicLayer.isPlaying)
                    musicLayer.Stop();
            }
        }

        public void ForceSilenceImmediate()
        {
            current = AmbienceScene.Silent;
            targetBaseVolume = 0f;
            targetMusicVolume = 0f;
            if (baseLayer) { baseLayer.volume = 0f; baseLayer.Stop(); }
            if (musicLayer) { musicLayer.volume = 0f; musicLayer.Stop(); }
        }

        public void SetScene(AmbienceScene scene)
        {
            if (scene == current) return;
            current = scene;

            AudioClip wantBase = null;
            AudioClip wantMusic = null;
            switch (scene)
            {
                case AmbienceScene.Dawn:
                    wantBase = dawnAmbience;
                    targetBaseVolume = 0.14f;
                    targetMusicVolume = 0f;
                    break;
                case AmbienceScene.Morning:
                    wantBase = morningBirds ? morningBirds : dawnAmbience;
                    targetBaseVolume = 0.16f;
                    targetMusicVolume = 0f;
                    break;
                case AmbienceScene.Ceremony:
                    wantBase = morningBirds;
                    wantMusic = ceremonyMusic;
                    targetBaseVolume = 0.10f;
                    targetMusicVolume = 0.18f;
                    break;
                case AmbienceScene.Reception:
                    wantBase = dawnAmbience;
                    wantMusic = receptionMusic;
                    targetBaseVolume = 0.10f;
                    targetMusicVolume = 0.22f;
                    break;
                case AmbienceScene.Horror:
                    wantBase = horrorAmbience ? horrorAmbience : dawnAmbience;
                    targetBaseVolume = 0.22f;
                    targetMusicVolume = 0f;
                    break;
                default:
                    targetBaseVolume = 0f;
                    targetMusicVolume = 0f;
                    break;
            }

            if (baseLayer && wantBase && baseLayer.clip != wantBase)
            {
                baseLayer.clip = wantBase;
                if (targetBaseVolume > 0.001f) baseLayer.Play();
            }
            else if (baseLayer && wantBase && targetBaseVolume > 0.001f && !baseLayer.isPlaying)
                baseLayer.Play();

            if (musicLayer && wantMusic && musicLayer.clip != wantMusic)
            {
                musicLayer.clip = wantMusic;
                if (targetMusicVolume > 0.001f) musicLayer.Play();
            }
            else if (musicLayer && wantMusic && targetMusicVolume > 0.001f && !musicLayer.isPlaying)
                musicLayer.Play();
        }
    }
}
