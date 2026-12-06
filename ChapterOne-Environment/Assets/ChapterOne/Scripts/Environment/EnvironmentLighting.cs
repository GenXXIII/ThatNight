using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    public enum AtmosphereStage
    {
        Dawn4AM,              // Scene 01: 4:00 AM — Quiet pre-dawn
        MorningPeaceful,      // Scene 02-04: Morning — Peaceful daylight & preparations
        AfternoonCelebration, // Scene 05: Afternoon — Wedding ceremony & feast
        EveningWarm,          // Scene 06: Evening — Warm string lights & celebration
        NightHorror           // Scene 07-09: Night — Disappearance & supernatural horror
    }

    public sealed class EnvironmentLighting : MonoBehaviour
    {
        public Light key;
        public Light[] practicals;
        public Material sky;
        public bool daylight;
        public AtmosphereStage currentStage = AtmosphereStage.NightHorror;
        [Header("Forest night visibility")]
        [Tooltip("Exponential fog inside the dark forest (~0.0046 subtle moonlit silhouettes; open clearing lowers smoothly to ~0.0018).")]
        [Range(.001f,.09f)] public float nightFogDensity = .0046f;
        [Range(0,1.0f)] public float nightMoonIntensity = .48f;
        public float BaseStageFogDensity { get; private set; } = .0046f;

        Material runtimeSky;

        void OnDestroy()
        {
            if (runtimeSky)
            {
                if (RenderSettings.skybox == runtimeSky) RenderSettings.skybox = sky;
                Destroy(runtimeSky);
            }
        }

        void Start()
        {
            ApplyStage(currentStage);
        }

        public void Apply(bool day)
        {
            ApplyStage(day ? AtmosphereStage.AfternoonCelebration : AtmosphereStage.EveningWarm);
        }

        public void ApplyStage(AtmosphereStage stage)
        {
            currentStage = stage;
            daylight = (stage == AtmosphereStage.MorningPeaceful || stage == AtmosphereStage.AfternoonCelebration);

            if (sky != null)
            {
                // Play mode must never change the shared material asset.
                Material activeSky = sky;
                if (Application.isPlaying)
                {
                    if (!runtimeSky) runtimeSky = new Material(sky) { name = sky.name + " (runtime)" };
                    activeSky = runtimeSky;
                }
                RenderSettings.skybox = activeSky;
                float dayParam = stage switch
                {
                    AtmosphereStage.Dawn4AM => 0.15f,
                    AtmosphereStage.MorningPeaceful => 0.85f,
                    AtmosphereStage.AfternoonCelebration => 1.0f,
                    AtmosphereStage.EveningWarm => 0.35f,
                    AtmosphereStage.NightHorror => 0.0f,
                    _ => 0.5f
                };
                activeSky.SetFloat("_Day", dayParam);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;

            switch (stage)
            {
                case AtmosphereStage.Dawn4AM:
                    // 4:00 AM: Cold moonlit slate-teal pre-dawn mist across the Cambodian countryside
                    RenderSettings.ambientSkyColor = new Color(.11f, .165f, .22f);
                    RenderSettings.ambientEquatorColor = new Color(.075f, .11f, .14f);
                    RenderSettings.ambientGroundColor = new Color(.038f, .046f, .052f);
                    RenderSettings.fogColor = new Color(.078f, .132f, .168f);
                    RenderSettings.fogDensity = .0040f;
                    BaseStageFogDensity = .0040f;
                    RenderSettings.reflectionIntensity = .16f;

                    if (key != null)
                    {
                        key.color = new Color(.44f, .64f, .82f);
                        key.intensity = .32f;
                        key.transform.rotation = Quaternion.Euler(16, -145, 0);
                        key.shadowStrength = .48f;
                    }
                    SetPracticals(true, 0.48f);
                    break;

                case AtmosphereStage.MorningPeaceful:
                    // Morning: Fresh early sunlight, soft cool-warm countryside mist
                    RenderSettings.ambientSkyColor = new Color(.42f, .48f, .55f);
                    RenderSettings.ambientEquatorColor = new Color(.30f, .32f, .30f);
                    RenderSettings.ambientGroundColor = new Color(.15f, .14f, .11f);
                    RenderSettings.fogColor = new Color(.42f, .49f, .53f);
                    RenderSettings.fogDensity = .0026f;
                    BaseStageFogDensity = .0026f;
                    RenderSettings.reflectionIntensity = .45f;

                    if (key != null)
                    {
                        key.color = new Color(1.0f, .92f, .78f);
                        key.intensity = 1.05f;
                        key.transform.rotation = Quaternion.Euler(32, -45, 0);
                        key.shadowStrength = .65f;
                    }
                    SetPracticals(false, 0f);
                    break;

                case AtmosphereStage.AfternoonCelebration:
                    // Afternoon: High tropical sun, vibrant wedding colors, celebration
                    RenderSettings.ambientSkyColor = new Color(.48f, .54f, .60f);
                    RenderSettings.ambientEquatorColor = new Color(.35f, .36f, .32f);
                    RenderSettings.ambientGroundColor = new Color(.18f, .16f, .12f);
                    RenderSettings.fogColor = new Color(.52f, .56f, .58f);
                    RenderSettings.fogDensity = .005f;
                    BaseStageFogDensity = .005f;
                    RenderSettings.reflectionIntensity = .55f;

                    if (key != null)
                    {
                        key.color = new Color(1.0f, .97f, .86f);
                        key.intensity = 1.30f;
                        key.transform.rotation = Quaternion.Euler(58, -30, 0);
                        key.shadowStrength = .70f;
                    }
                    SetPracticals(false, 0f);
                    break;

                case AtmosphereStage.EveningWarm:
                    // Evening: Moody twilight mist, warm tungsten bulbs illuminating marquee
                    RenderSettings.ambientSkyColor = new Color(.22f, .22f, .30f);
                    RenderSettings.ambientEquatorColor = new Color(.16f, .16f, .20f);
                    RenderSettings.ambientGroundColor = new Color(.09f, .08f, .07f);
                    RenderSettings.fogColor = new Color(.10f, .12f, .16f);
                    RenderSettings.fogDensity = .0035f;
                    BaseStageFogDensity = .0035f;
                    RenderSettings.reflectionIntensity = .25f;

                    if (key != null)
                    {
                        key.color = new Color(1.0f, .65f, .40f);
                        key.intensity = .55f;
                        key.transform.rotation = Quaternion.Euler(14, -80, 0);
                        key.shadowStrength = .60f;
                    }
                    SetPracticals(true, 1.0f);
                    break;

                case AtmosphereStage.NightHorror:
                    // Deep cold moonlit blue-teal horror forest mist (Alan Wake 2 look):
                    // Dark high-contrast foreground silhouettes separating against glowing teal-slate fog!
                    RenderSettings.ambientSkyColor = new Color(.095f, .155f, .205f);
                    RenderSettings.ambientEquatorColor = new Color(.052f, .088f, .112f);
                    RenderSettings.ambientGroundColor = new Color(.022f, .034f, .036f);
                    RenderSettings.fogColor = new Color(.068f, .122f, .152f);
                    RenderSettings.fogDensity = nightFogDensity;
                    BaseStageFogDensity = nightFogDensity;
                    RenderSettings.reflectionIntensity = .10f;

                    if (key != null)
                    {
                        // Crisp silver-cyan moonlight aligned with the giant full moon behind the Big Tree
                        key.color = new Color(.58f, .84f, .98f);
                        key.intensity = nightMoonIntensity;
                        key.transform.rotation = Quaternion.Euler(19, 211, 0);
                        key.shadowStrength = .82f;
                    }
                    SetPracticals(true, 0.42f);
                    break;
            }

            if (key != null) RenderSettings.sun = key;
            WeddingEveningStageSwap.ApplyForAtmosphere(stage);
        }

        private void SetPracticals(bool enabled, float intensityMultiplier)
        {
            if (practicals == null) return;
            foreach (var lamp in practicals)
            {
                if (lamp == null) continue;
                lamp.enabled = enabled;
                if (enabled) lamp.intensity = Mathf.Max(0.5f, lamp.range * 0.4f * intensityMultiplier);
            }
        }
    }
}
