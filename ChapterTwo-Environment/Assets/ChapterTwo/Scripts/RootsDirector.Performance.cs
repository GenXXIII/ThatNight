using System;
using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum PerfZone { Office, Highway, AuntHouse, VillageRoad, DeepForest }

        struct CulledLight
        {
            public Light light;
            public V pos;
            public float maxRangeSq;
        }

        readonly List<CulledLight> managedLights = new();
        PerfZone activePerfZone = (PerfZone)(-1);
        float nextLightCullTime;
        bool lowPowerGpu;

        static bool DetectLowPowerGpu()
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

        void InitPerformance()
        {
            lowPowerGpu = DetectLowPowerGpu();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            QualitySettings.antiAliasing = 0;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.softParticles = false;
            QualitySettings.softVegetation = false;
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsAddAllCameras = true;
            QualitySettings.streamingMipmapsMemoryBudget = lowPowerGpu ? 256f : 512f;
            QualitySettings.anisotropicFiltering = lowPowerGpu ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            QualitySettings.lodBias = lowPowerGpu ? 0.72f : 0.85f;
            QualitySettings.shadowResolution = lowPowerGpu ? ShadowResolution.Low : ShadowResolution.Medium;

            if (view)
            {
                view.allowMSAA = false;
                view.allowHDR = false;
                view.useOcclusionCulling = true;
                view.layerCullSpherical = true;
            }

            OptimizeHierarchy(office, keepLargeShadows: true);
            OptimizeHierarchy(road, keepLargeShadows: false);
            OptimizeHierarchy(yard, keepLargeShadows: true);
            OptimizeHierarchy(sedan, keepLargeShadows: true);
            // Exclude the dark road and house before distance culling can relight them.
            Blackout(yard);
            RegisterManagedLights(yard);
        }

        static void OptimizeHierarchy(Transform root, bool keepLargeShadows)
        {
            if (!root) return;
            var mats = new List<Material>(4);
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (!mr) continue;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                mr.GetSharedMaterials(mats);
                for (int m = 0; m < mats.Count; m++)
                    if (mats[m] && !mats[m].enableInstancing)
                        mats[m].enableInstancing = true;

                if (!keepLargeShadows || mr.bounds.size.sqrMagnitude < 2.25f)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }

                string n = mr.name.ToLowerInvariant();
                bool noShadowByName =
                    n.Contains("leaf") || n.Contains("foliage") || n.Contains("fern") ||
                    n.Contains("shrub") || n.Contains("bush") || n.Contains("hibiscus") ||
                    n.Contains("undergrowth") || n.Contains("petal") || n.Contains("garland") ||
                    n.Contains("wire") || n.Contains("cable") || n.Contains("cord") ||
                    n.Contains("tape") || n.Contains("cone") || n.Contains("bulb") ||
                    n.Contains("droplet") || n.Contains("deadwood") || n.Contains("moss") ||
                    n.Contains("litter") || n.Contains("glass") || n.Contains("pane") ||
                    n.Contains("glazing") || n.Contains("rail") || n.Contains("bamboo") ||
                    n.Contains("palm") || n.Contains("banana") || n.Contains("orchard") ||
                    n.Contains("forest verge") || n.Contains("deep forest") || n.Contains("forest trunk");

                if (noShadowByName)
                    mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        void RegisterManagedLights(Transform root)
        {
            if (!root) return;
            foreach (var lt in root.GetComponentsInChildren<Light>(true))
            {
                if (!lt || !lt.enabled || lt.type == LightType.Directional) continue;
                lt.shadows = LightShadows.None;
                bool isShrineBeacon = lt.name == "Sanctuary light";
                if (isShrineBeacon) lt.renderMode = LightRenderMode.ForcePixel;
                else if (lt.renderMode != LightRenderMode.ForcePixel && lt.range < 7f) lt.renderMode = LightRenderMode.ForceVertex;
                float keepDist = isShrineBeacon ? 65f : Mathf.Max(28f, lt.range + 22f);
                managedLights.Add(new CulledLight
                {
                    light = lt,
                    pos = lt.transform.position,
                    maxRangeSq = keepDist * keepDist
                });
            }
        }

        void ApplyZonePerformance(PerfZone zone)
        {
            if (activePerfZone == zone) return;
            activePerfZone = zone;

            var cull = view ? view.layerCullDistances : null;
            switch (zone)
            {
                case PerfZone.Office:
                    QualitySettings.pixelLightCount = lowPowerGpu ? 2 : 3;
                    QualitySettings.shadowCascades = lowPowerGpu ? 0 : 2;
                    QualitySettings.shadowDistance = lowPowerGpu ? 18f : 28f;
                    if (sun) sun.shadows = lowPowerGpu ? LightShadows.Hard : LightShadows.Soft;
                    if (view) view.farClipPlane = 125f;
                    ForestDetailCell.GlobalMaxDistance = 55f;
                    ForestFoliageCell.GlobalMaxDistance = 45f;
                    break;

                case PerfZone.Highway:
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.shadowCascades = lowPowerGpu ? 0 : 2;
                    QualitySettings.shadowDistance = lowPowerGpu ? 20f : 32f;
                    if (sun) sun.shadows = lowPowerGpu ? LightShadows.None : LightShadows.Soft;
                    if (view) view.farClipPlane = 235f;
                    ForestDetailCell.GlobalMaxDistance = 60f;
                    ForestFoliageCell.GlobalMaxDistance = 45f;
                    break;

                case PerfZone.AuntHouse:
                    QualitySettings.pixelLightCount = lowPowerGpu ? 2 : 3;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = 24f;
                    // Nighttime scene: warm porch lamps & car headlights provide crisp illumination without directional shadow passes
                    if (sun) sun.shadows = LightShadows.None;
                    if (view) view.farClipPlane = 115f;
                    ForestDetailCell.GlobalMaxDistance = 60f;
                    ForestFoliageCell.GlobalMaxDistance = 45f;
                    break;

                case PerfZone.VillageRoad:
                    QualitySettings.pixelLightCount = lowPowerGpu ? 3 : 4;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = lowPowerGpu ? 20f : 28f;
                    // Player flashlight casts crisp dynamic shadows; disable dim moonlight cascades to double FPS!
                    if (sun) sun.shadows = LightShadows.None;
                    if (view)
                    {
                        view.farClipPlane = 155f;
                        if (cull != null)
                        {
                            cull[EnvironmentPerformance.DistantEnvironmentLayer] = lowPowerGpu ? 110f : 138f;
                            view.layerCullDistances = cull;
                        }
                    }
                    ForestDetailCell.GlobalMaxDistance = lowPowerGpu ? 64f : 78f;
                    ForestFoliageCell.GlobalMaxDistance = lowPowerGpu ? 46f : 60f;
                    break;

                case PerfZone.DeepForest:
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = lowPowerGpu ? 18f : 24f;
                    if (sun) sun.shadows = LightShadows.None;
                    if (view)
                    {
                        view.farClipPlane = 160f;
                        if (cull != null)
                        {
                            cull[EnvironmentPerformance.DistantEnvironmentLayer] = lowPowerGpu ? 105f : 132f;
                            view.layerCullDistances = cull;
                        }
                    }
                    ForestDetailCell.GlobalMaxDistance = lowPowerGpu ? 58f : 72f;
                    ForestFoliageCell.GlobalMaxDistance = lowPowerGpu ? 44f : 56f;
                    break;
            }
        }

        void TickPerformance()
        {
            if (!view || Time.time < nextLightCullTime) return;
            nextLightCullTime = Time.time + 0.22f;

            if (atVillage && !visiting && managedLights.Count > 0)
            {
                V eye = view.transform.position;
                for (int i = 0; i < managedLights.Count; i++)
                {
                    var item = managedLights[i];
                    if (!item.light) continue;
                    V d = item.pos - eye;
                    bool shouldEnable = d.x*d.x+d.z*d.z <= item.maxRangeSq;
                    if (item.light.enabled != shouldEnable)
                        item.light.enabled = shouldEnable;
                }
            }
        }

        static void CombineStaticGroup(Transform root)
        {
            if (!root) return;
            var mats = new List<Material>(4);
            var renderers = root.GetComponentsInChildren<MeshRenderer>(false);
            var statics = new List<GameObject>(renderers.Length);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (!mr) continue;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                mr.GetSharedMaterials(mats);
                for (int m = 0; m < mats.Count; m++)
                    if (mats[m] && !mats[m].enableInstancing)
                        mats[m].enableInstancing = true;
                statics.Add(mr.gameObject);
            }
            if (statics.Count > 1)
                StaticBatchingUtility.Combine(statics.ToArray(), root.gameObject);
        }
    }
}
