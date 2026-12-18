using UnityEngine;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Multi-deck cinema sound mixer for Chapter 2 Opening Cinematic:
    /// automatically ducks underscore & ambience under spoken Khmer voices,
    /// and drives office ambience, phone tones, packing foley, car engine/highway/dirt-stop audio,
    /// and the eerie silent arrival wind outside the Chapter 1 wedding house.
    /// </summary>
    public sealed class ChapterTwoAudioRig
    {
        readonly GameObject root;
        readonly AudioSource sfxSrc;
        readonly AudioSource musicSrc;
        readonly AudioSource ambSrc;
        readonly AudioSource droneSrc;

        readonly AudioClip officeAmbience;
        readonly AudioClip keyboardTyping;
        readonly AudioClip officeFootsteps;
        readonly AudioClip phoneDial;
        readonly AudioClip phoneHangup;
        readonly AudioClip doorKnock;
        readonly AudioClip deskPacking;
        readonly AudioClip carUnlockDoor;
        readonly AudioClip carDoorExit;
        readonly AudioClip carEngineStart;
        readonly AudioClip carHighwayLoop;
        readonly AudioClip carDirtStop;
        readonly AudioClip weddingEerieWind;
        readonly AudioClip dreadDrone;
        readonly AudioClip mysteryScore;

        float targetMusicVol, targetAmbVol, targetDroneVol;
        float voiceDuck = 1f;

        public ChapterTwoAudioRig(Transform parent)
        {
            root = new GameObject("ChapterTwo Cinematic Audio Rig");
            if (parent) root.transform.SetParent(parent, false);

            sfxSrc = MakeSrc("SfxDeck", false);
            musicSrc = MakeSrc("ScoreDeck", true);
            ambSrc = MakeSrc("AmbienceDeck", true);
            droneSrc = MakeSrc("DreadDroneDeck", true);

            officeAmbience   = LoadClip("OfficeAmbienceLoop");
            keyboardTyping   = LoadClip("KeyboardTypingSave");
            officeFootsteps  = LoadClip("OfficeFootstepsTile");
            phoneDial        = LoadClip("PhoneDialAndConnect");
            phoneHangup      = LoadClip("PhoneHangupBeep");
            doorKnock        = LoadClip("OfficeDoorKnockOpen");
            deskPacking      = LoadClip("DeskPackingFoley");
            carUnlockDoor    = LoadClip("CarUnlockAndDoor");
            carDoorExit      = LoadClip("CarDoorExit");
            carEngineStart   = LoadClip("CarEngineStartIdle");
            carHighwayLoop   = LoadClip("CarDrivingHighwayLoop");
            carDirtStop      = LoadClip("CarDirtRoadAndStop");
            weddingEerieWind = LoadClip("WeddingArrivalEerieWind");
            dreadDrone       = LoadClip("ChapterTwoDreadDrone");
            mysteryScore     = LoadClip("ChapterTwoMysteryScore");
        }

        static AudioClip LoadClip(string name)
            => Resources.Load<AudioClip>("ChapterTwo/Audio/Cinematic/" + name);

        AudioSource MakeSrc(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        public void Tick(float dt)
        {
            bool speaking = ChapterTwoNarrative.Instance != null && ChapterTwoNarrative.Instance.IsVoiceAudioPlaying;
            voiceDuck = Mathf.MoveTowards(voiceDuck, speaking ? 0.42f : 1.0f, dt * (speaking ? 4.5f : 1.8f));

            if (musicSrc)
            {
                musicSrc.volume = Mathf.MoveTowards(musicSrc.volume, targetMusicVol * voiceDuck, dt * 0.85f);
                if (targetMusicVol <= 0.002f && musicSrc.volume <= 0.003f && musicSrc.isPlaying) musicSrc.Stop();
            }
            if (ambSrc)
            {
                ambSrc.volume = Mathf.MoveTowards(ambSrc.volume, targetAmbVol * voiceDuck, dt * 0.95f);
                if (targetAmbVol <= 0.002f && ambSrc.volume <= 0.003f && ambSrc.isPlaying) ambSrc.Stop();
            }
            if (droneSrc)
            {
                droneSrc.volume = Mathf.MoveTowards(droneSrc.volume, targetDroneVol * (speaking ? 0.55f : 1f), dt * 0.9f);
                if (targetDroneVol <= 0.002f && droneSrc.volume <= 0.003f && droneSrc.isPlaying) droneSrc.Stop();
            }
        }

        void SwitchLoop(AudioSource src, AudioClip clip, float vol, ref float targetVol)
        {
            targetVol = Mathf.Clamp01(vol);
            if (!src || !clip) return;
            if (src.clip != clip)
            {
                src.clip = clip;
                src.time = 0f;
                src.Play();
            }
            else if (!src.isPlaying && vol > 0.005f)
            {
                src.Play();
            }
        }

        public void PlayMysteryScore(float vol = 0.28f) => SwitchLoop(musicSrc, mysteryScore, vol, ref targetMusicVol);
        public void StopMusic() => targetMusicVol = 0f;
        public void PlayOfficeAmbience(float vol = 0.34f) => SwitchLoop(ambSrc, officeAmbience, vol, ref targetAmbVol);
        public void PlayCarHighwayAmbience(float vol = 0.42f) => SwitchLoop(ambSrc, carHighwayLoop, vol, ref targetAmbVol);
        public void PlayWeddingEerieWind(float vol = 0.36f) => SwitchLoop(ambSrc, weddingEerieWind, vol, ref targetAmbVol);
        public void StopAmbience() => targetAmbVol = 0f;
        public void SetDreadDrone(float vol) => SwitchLoop(droneSrc, dreadDrone, vol, ref targetDroneVol);

        void OneShot(AudioClip clip, float vol) { if (sfxSrc && clip) sfxSrc.PlayOneShot(clip, Mathf.Clamp01(vol)); }
        public void PlayTypingSave(float vol = 0.58f) => OneShot(keyboardTyping, vol);
        public void PlayOfficeFootsteps(float vol = 0.42f) => OneShot(officeFootsteps, vol);
        public void PlayPhoneDial(float vol = 0.52f) => OneShot(phoneDial, vol);
        public void PlayPhoneHangup(float vol = 0.48f) => OneShot(phoneHangup, vol);
        public void PlayDoorKnock(float vol = 0.55f) => OneShot(doorKnock, vol);
        public void PlayDeskPacking(float vol = 0.56f) => OneShot(deskPacking, vol);
        public void PlayCarUnlockDoor(float vol = 0.66f) => OneShot(carUnlockDoor, vol);
        public void PlayCarDoorExit(float vol = 0.66f) => OneShot(carDoorExit ? carDoorExit : carUnlockDoor, vol);
        public void PlayCarEngineStart(float vol = 0.64f) => OneShot(carEngineStart, vol);
        public void PlayCarDirtStop(float vol = 0.68f) => OneShot(carDirtStop, vol);

        public void SilenceAll()
        {
            targetMusicVol = targetAmbVol = targetDroneVol = 0f;
            if (sfxSrc) sfxSrc.Stop();
            if (musicSrc) musicSrc.Stop();
            if (ambSrc) ambSrc.Stop();
            if (droneSrc) droneSrc.Stop();
        }

        public void Dispose()
        {
            SilenceAll();
            if (root) Object.Destroy(root);
        }
    }
}
