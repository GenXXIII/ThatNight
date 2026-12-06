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
        CinematicAAA = 0,       // Balanced Resident-Evil-style opening flow (1.0x)
        TrailerHookFast = 1,    // Snappier high-momentum rhythm (0.86x)
        AtmosphericSlow = 2,    // Lingering slow-burn psychological horror pace (1.14x)
    }

    /// <summary>
    /// Flexible, Inspector-tunable Resident-Evil-grade director configuration controlling pacing,
    /// camera operator weight, handheld adrenaline, horror foreshadowing, Khmer voice playback,
    /// bilingual Khmer+English subtitle display, and direct Act jumping.
    /// </summary>
    [Serializable]
    public struct OpeningFlowConfig
    {
        public OpeningStartAct startAct;
        public OpeningPacingPreset pacingPreset;
        [Range(0.4f, 1.6f)] public float cameraMotionScale;
        [Range(0f, 1.6f)]   public float handheldEnergy;
        [Range(0f, 1.2f)]   public float horrorForeshadowing;
        [Range(0f, 1.0f)]   public float backgroundAtmosphereMix;
        public bool enableKhmerVoiceAudio;
        public bool bilingualKhmerSubtitles;

        public static OpeningFlowConfig Default() => new()
        {
            startAct = OpeningStartAct.AllActs,
            pacingPreset = OpeningPacingPreset.CinematicAAA,
            cameraMotionScale = 1.0f,
            handheldEnergy = 1.05f,
            horrorForeshadowing = 1.0f,
            backgroundAtmosphereMix = 0.0f, // Clean voice & foley mix by default (zero unwanted drone)
            enableKhmerVoiceAudio = true,
            bilingualKhmerSubtitles = true
        };

        public float GetPacingMultiplier() => pacingPreset switch
        {
            OpeningPacingPreset.TrailerHookFast => 0.86f,
            OpeningPacingPreset.AtmosphericSlow => 1.14f,
            _ => 1.0f
        };
    }
}
