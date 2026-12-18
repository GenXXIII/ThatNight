using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Directs continuous time-of-day lighting and atmosphere across Morning Sunrise,
    /// Bright Tropical Afternoon, Golden Hour, Warm Twilight Evening, and Cold Moonlit Horror Forest.
    /// </summary>
    public sealed class CinematicLightingRig
    {
        readonly EnvironmentLighting lighting;
        readonly CinematicCameraRig camRig;

        public CinematicLightingRig(EnvironmentLighting envLighting, CinematicCameraRig cameraRig)
        {
            lighting = envLighting;
            camRig = cameraRig;
        }

        public void ApplySunrise()
        {
            if (lighting)
            {
                lighting.ApplyStage(AtmosphereStage.MorningPeaceful);
                if (lighting.key)
                {
                    lighting.key.color = new Color(1.0f, 0.86f, 0.66f);
                    lighting.key.intensity = 1.08f;
                    lighting.key.transform.rotation = Quaternion.Euler(22f, -55f, 0f);
                }
                RenderSettings.fogColor = new Color(0.56f, 0.54f, 0.48f);
                RenderSettings.fogDensity = 0.0022f;
            }
            camRig?.SetGrade(horrorBlend: 0f, warmthShift: 0.30f, exposure: 1.04f);
        }

        public void ApplyLateMorning()
        {
            if (lighting)
            {
                lighting.ApplyStage(AtmosphereStage.MorningPeaceful);
                if (lighting.key)
                {
                    lighting.key.color = new Color(1.0f, 0.94f, 0.82f);
                    lighting.key.intensity = 1.18f;
                    lighting.key.transform.rotation = Quaternion.Euler(38f, -40f, 0f);
                }
                RenderSettings.fogDensity = 0.0018f;
            }
            camRig?.SetGrade(horrorBlend: 0f, warmthShift: 0.14f, exposure: 1.05f);
        }

        public void ApplyAfternoon()
        {
            if (lighting)
            {
                lighting.ApplyStage(AtmosphereStage.AfternoonCelebration);
                RenderSettings.fogDensity = 0.0016f;
            }
            camRig?.SetGrade(horrorBlend: 0f, warmthShift: 0.12f, exposure: 1.06f);
        }

        public void ApplyGoldenHour()
        {
            if (lighting)
            {
                lighting.ApplyStage(AtmosphereStage.AfternoonCelebration);
                if (lighting.key)
                {
                    lighting.key.color = new Color(1.0f, 0.78f, 0.50f);
                    lighting.key.intensity = 1.05f;
                    lighting.key.transform.rotation = Quaternion.Euler(19f, -72f, 0f);
                }
                RenderSettings.fogColor = new Color(0.52f, 0.42f, 0.34f);
                RenderSettings.fogDensity = 0.0024f;
            }
            camRig?.SetGrade(horrorBlend: 0f, warmthShift: 0.38f, exposure: 1.04f);
        }

        public void ApplyEveningReception()
        {
            if (lighting)
            {
                lighting.ApplyStage(AtmosphereStage.EveningWarm);
                RenderSettings.fogDensity = 0.0028f;
            }
            camRig?.SetGrade(horrorBlend: 0.08f, warmthShift: 0.22f, exposure: 1.06f);
        }

        /// <summary>Smoothly shifts evening warmth toward cold psychological unease (0 = evening celebration, 1 = cold dread).</summary>
        public void BlendSupernaturalShift(float t01)
        {
            float t = Mathf.Clamp01(t01);
            if (lighting && lighting.key)
            {
                lighting.key.color = Color.Lerp(new Color(1.0f, 0.65f, 0.40f), new Color(0.58f, 0.80f, 0.96f), t);
                lighting.key.intensity = Mathf.Lerp(0.55f, 0.48f, t);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.22f, 0.22f, 0.30f), new Color(0.095f, 0.155f, 0.205f), t);
            RenderSettings.fogColor = Color.Lerp(new Color(0.10f, 0.12f, 0.16f), new Color(0.068f, 0.122f, 0.152f), t);
            RenderSettings.fogDensity = Mathf.Lerp(0.0028f, 0.0044f, t);
            camRig?.SetGrade(
                horrorBlend: Mathf.Lerp(0.08f, 0.92f, t),
                warmthShift: Mathf.Lerp(0.22f, -0.35f, t),
                exposure: Mathf.Lerp(1.06f, 0.98f, t));
        }

        public void ApplyMoonlitHorrorForest()
        {
            if (lighting)
            {
                lighting.nightMoonIntensity = 0.56f;
                lighting.nightFogDensity = 0.0042f;
                lighting.ApplyStage(AtmosphereStage.NightHorror);
            }
            camRig?.SetGrade(horrorBlend: 1.0f, warmthShift: -0.25f, exposure: 1.06f);
        }
    }
}
