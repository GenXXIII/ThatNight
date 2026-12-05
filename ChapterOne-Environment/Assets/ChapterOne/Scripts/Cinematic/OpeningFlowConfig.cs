using System;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    public enum OpeningStartAct
    {
        AllActs = 0,
        Act1_MorningProcession = 1,
        Act2_CeremonyMontage = 2,
        Act3_EveningEntrance = 3,
        Act4_BridalRoom = 4,
        Act5_NightPartyAndForest = 5,
        Act6_HorrorAlertToForestOnly = 6,
    }

    public enum OpeningPacingPreset
    {
        CinematicAAA = 0,       // Balanced AAA horror-game opening flow (1.0x)
        TrailerHookFast = 1,    // Snappier high-momentum movie-trailer rhythm (0.82x)
        AtmosphericSlow = 2,    // Lingering slow-burn psychological horror pace (1.16x)
    }

    /// <summary>
    /// Flexible, Inspector-tunable director configuration controlling pacing, camera motion energy,
    /// horror foreshadowing, layered background sound volume, Khmer TTS playback, and direct Act jumping.
    /// </summary>
    [Serializable]
    public struct OpeningFlowConfig
    {
        public OpeningStartAct startAct;
        public OpeningPacingPreset pacingPreset;
        [Range(0.4f, 1.6f)] public float cameraMotionScale;
        [Range(0f, 1.5f)]   public float handheldEnergy;
        [Range(0f, 1.2f)]   public float horrorForeshadowing;
        public bool enableKhmerVoiceAudio;

        public static OpeningFlowConfig Default() => new()
        {
            startAct = OpeningStartAct.AllActs,
            pacingPreset = OpeningPacingPreset.CinematicAAA,
            cameraMotionScale = 1.0f,
            handheldEnergy = 1.0f,
            horrorForeshadowing = 1.0f,
            enableKhmerVoiceAudio = true
        };

        public float GetPacingMultiplier() => pacingPreset switch
        {
            OpeningPacingPreset.TrailerHookFast => 0.82f,
            OpeningPacingPreset.AtmosphericSlow => 1.16f,
            _ => 1.0f
        };
    }
}
