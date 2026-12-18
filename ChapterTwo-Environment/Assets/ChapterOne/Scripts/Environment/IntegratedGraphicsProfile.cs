using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    [DefaultExecutionOrder(100)]
    public sealed class IntegratedGraphicsProfile : MonoBehaviour
    {
        public bool autoDetectHardware = true;
        public bool lowPower = true;

        Camera view;
        EnvironmentLighting lighting;
        ForestDetailCell[] details;
        ForestFoliageCell[] foliage;
        AtmosphereStage previous;
        bool initialized;

        void Start()
        {
            view = GetComponent<Camera>();
            var envCam = GetComponent<EnvironmentCamera>();
            lighting = envCam ? envCam.lighting : FindAnyObjectByType<EnvironmentLighting>();
            details = FindObjectsByType<ForestDetailCell>(FindObjectsSortMode.None);
            foliage = FindObjectsByType<ForestFoliageCell>(FindObjectsSortMode.None);

            if (autoDetectHardware)
                lowPower = IsIntegratedOrLowMemoryGpu();

            initialized = true;
            Apply();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F6))
            {
                autoDetectHardware = false;
                lowPower = !lowPower;
                Apply();
            }
            if (initialized && lighting && previous != lighting.currentStage)
                ApplyDistances();
        }

        static bool IsIntegratedOrLowMemoryGpu()
        {
            string gpu = SystemInfo.graphicsDeviceName ?? string.Empty;
            if (gpu.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0 &&
                gpu.IndexOf("Arc", StringComparison.OrdinalIgnoreCase) < 0)
                return true;

            if (gpu.IndexOf("Radeon(TM) Graphics", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gpu.IndexOf("Vega", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            return SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize <= 2048;
        }

        public void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = lowPower ? 30 : 60;
            QualitySettings.antiAliasing = 0;
            QualitySettings.pixelLightCount = lowPower ? 2 : 3;
            QualitySettings.shadows = lowPower ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = lowPower ? ShadowResolution.Low : ShadowResolution.Medium;
            QualitySettings.shadowCascades = lowPower ? 0 : 2;
            QualitySettings.lodBias = lowPower ? 0.65f : 0.90f;
            QualitySettings.anisotropicFiltering = lowPower ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.softParticles = false;
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsAddAllCameras = true;
            QualitySettings.streamingMipmapsMemoryBudget = lowPower ? 256f : 512f;
            QualitySettings.streamingMipmapsMaxLevelReduction = lowPower ? 2 : 1;

            if (view)
            {
                view.allowHDR = !lowPower;
                view.allowMSAA = false;
                view.useOcclusionCulling = true;
            }

            if (!Application.isEditor)
                Screen.SetResolution(lowPower ? 960 : 1280, lowPower ? 540 : 720, FullScreenMode.Windowed);

            var explorer = GetComponent<ForestExploration>();
            var flash = explorer ? explorer.flashlight : null;
            if (flash)
            {
                flash.shadows = lowPower ? LightShadows.Hard : LightShadows.Soft;
                flash.shadowResolution = lowPower ? LightShadowResolution.Low : LightShadowResolution.Medium;
                flash.shadowBias = 0.03f;
                flash.shadowNormalBias = 0.35f;
            }

            ApplyDistances();
        }

        void ApplyDistances()
        {
            bool night = lighting && lighting.currentStage == AtmosphereStage.NightHorror;
            if (lighting) previous = lighting.currentStage;

            // Keep night shadows concentrated near the player & flashlight so they stay sharp on Intel UHD.
            QualitySettings.shadowDistance = night
                ? (lowPower ? 22f : 36f)
                : (lowPower ? 20f : 40f);

            if (view)
            {
                var distances = view.layerCullDistances;
                distances[EnvironmentPerformance.DistantEnvironmentLayer] = night ? 95f : (lowPower ? 360f : 700f);
                view.layerCullDistances = distances;
                view.layerCullSpherical = true;
                // Keep sky-piercing ~1,330m Sacred Big Tree & moonlit crying woman unclipped across the night sky!
                view.farClipPlane = night ? 2200f : (lowPower ? 900f : 2200f);
            }

            if (details != null)
                foreach (var cell in details)
                    if (cell) cell.visibleDistance = night ? 105f : (lowPower ? 145f : 205f);

            if (foliage != null)
                foreach (var cell in foliage)
                    if (cell) cell.distance = night ? 45f : (lowPower ? 80f : 180f);
        }
    }
}
