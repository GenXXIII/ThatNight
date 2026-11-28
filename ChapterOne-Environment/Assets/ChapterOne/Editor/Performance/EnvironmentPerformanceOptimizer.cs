using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Applies rendering policy without changing authored transforms, meshes,
    /// materials, or object placement.
    /// </summary>
    public static class EnvironmentPerformanceOptimizer
    {
        const string MenuPath = "THAT NIGHT/Optimize current environment";
        const string AssetMenuPath = "THAT NIGHT/Optimize textures, materials & audio (Intel UHD)";

        [MenuItem(MenuPath)]
        public static void OptimizeCurrentScene()
        {
            var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var result = ApplyToScene(camera);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(result);
        }

        [MenuItem(AssetMenuPath)]
        public static string OptimizeProjectAssets()
        {
            int updatedTextures = OptimizeTextures();
            int updatedMaterials = WireRoughnessAndInstancing();
            int updatedAudio = OptimizeAudio();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string msg = $"PROJECT_ASSETS_OPTIMIZED textures={updatedTextures} materials={updatedMaterials} audio={updatedAudio}";
            Debug.Log(msg);
            return msg;
        }

        static int OptimizeTextures()
        {
            int changed = 0;
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ChapterOne" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;

                    bool dirty = false;
                    string lower = path.ToLowerInvariant();
                    bool isCursor = lower.Contains("/cursors/");
                    bool isNormal = ti.textureType == TextureImporterType.NormalMap || lower.Contains("normal");
                    bool isCharacterHead = lower.Contains("/characters/") && lower.Contains("head");
                    bool isCharacterOpacity = lower.Contains("/characters/") && lower.Contains("opacity");

                    int targetMax = isCursor ? 256 : (isCharacterHead ? 2048 : 1024);
                    if (ti.maxTextureSize > targetMax)
                    {
                        ti.maxTextureSize = targetMax;
                        dirty = true;
                    }

                    if (ti.textureCompression != TextureImporterCompression.Compressed)
                    {
                        ti.textureCompression = TextureImporterCompression.Compressed;
                        dirty = true;
                    }

                    // Crunch non-normal 3D textures (keeps normal maps and tiny UI cursors artifact-free).
                    bool wantCrunch = !isNormal && !isCursor && !isCharacterOpacity;
                    if (ti.crunchedCompression != wantCrunch)
                    {
                        ti.crunchedCompression = wantCrunch;
                        if (wantCrunch) ti.compressionQuality = 75;
                        dirty = true;
                    }
                    else if (wantCrunch && ti.compressionQuality != 75)
                    {
                        ti.compressionQuality = 75;
                        dirty = true;
                    }

                    // Mipmap streaming only applies to 3D mipmapped textures (not cursors/GUI).
                    bool wantMips = !isCursor;
                    if (ti.mipmapEnabled != wantMips)
                    {
                        ti.mipmapEnabled = wantMips;
                        dirty = true;
                    }
                    if (wantMips && !ti.streamingMipmaps)
                    {
                        ti.streamingMipmaps = true;
                        dirty = true;
                    }

                    // Roughness / AO / Metalness / Displacement are linear data, not sRGB color.
                    if (!isNormal && (lower.Contains("_roughness") || lower.Contains("_ambientocclusion") ||
                                      lower.Contains("_metalness") || lower.Contains("_displacement")))
                    {
                        if (ti.sRGBTexture)
                        {
                            ti.sRGBTexture = false;
                            dirty = true;
                        }
                    }

                    if (dirty)
                    {
                        ti.SaveAndReimport();
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return changed;
        }

        static int WireRoughnessAndInstancing()
        {
            int changed = 0;
            var fabricColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_Color.jpg");
            var fabricNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_NormalGL.jpg");
            var fabricRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_Roughness.jpg");
            var fabricAO = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_AmbientOcclusion.jpg");

            var woodColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Planks037A/Planks037A_1K-JPG_Color.jpg");
            var woodNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Planks037A/Planks037A_1K-JPG_NormalGL.jpg");
            var woodRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Planks037A/Planks037A_1K-JPG_Roughness.jpg");
            var woodAO = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Planks037A/Planks037A_1K-JPG_AmbientOcclusion.jpg");

            var metalColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Metal033/Metal033_1K-JPG_Color.jpg");
            var metalNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Metal033/Metal033_1K-JPG_NormalGL.jpg");
            var metalRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Metal033/Metal033_1K-JPG_Roughness.jpg");

            var groundColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_Color.jpg");
            var groundNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_NormalGL.jpg");
            var groundRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_Roughness.jpg");
            var groundAO = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_AmbientOcclusion.jpg");

            var guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/ChapterOne" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;

                bool dirty = false;
                string shaderName = mat.shader.name;

                if ((shaderName == "ThatNight/WeatheredSurface" ||
                     shaderName == "ThatNight/VillageGround" ||
                     shaderName == "ThatNight/ForestBark" ||
                     shaderName == "ThatNight/ForestFoliage" ||
                     shaderName == "Standard") && !mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    dirty = true;
                }

                if (shaderName == "ThatNight/WeatheredSurface")
                {
                    var mainTex = mat.GetTexture("_MainTex");
                    string n = mat.name.ToLowerInvariant();

                    // Give flat untextured materials real shared PBR detail (0 MB extra VRAM/disk!).
                    if (mainTex == null)
                    {
                        if (ContainsAny(n, "cloth", "silk", "velvet", "cotton", "cushion", "carpet", "scarf",
                                "sampot", "mat", "gauze", "ribbon", "brocade", "embroid", "lantern", "curtain", "lace", "wrap"))
                        {
                            AssignSharedPbr(mat, fabricColor, fabricNormal, fabricRough, fabricAO, 1.0f, 0.72f, new Vector2(3f, 3f));
                            dirty = true;
                        }
                        else if (ContainsAny(n, "wood", "teak", "cabinet", "chest", "cane", "rattan", "bamboo", "bark", "straw", "coconut shell"))
                        {
                            AssignSharedPbr(mat, woodColor, woodNormal, woodRough, woodAO, 0.85f, 0.75f, new Vector2(2f, 2f));
                            dirty = true;
                        }
                        else if (ContainsAny(n, "brass", "aluminum", "steel", "metal", "tin", "foil", "speaker", "bangle", "gold", "can"))
                        {
                            AssignSharedPbr(mat, metalColor, metalNormal, metalRough, null, 0.90f, 0.55f, new Vector2(2f, 2f));
                            dirty = true;
                        }
                        else if (ContainsAny(n, "cement", "rock", "granite", "earthenware", "soil", "earth", "clay"))
                        {
                            AssignSharedPbr(mat, groundColor, groundNormal, groundRough, groundAO, 0.95f, 0.65f, new Vector2(2f, 2f));
                            dirty = true;
                        }
                        mainTex = mat.GetTexture("_MainTex");
                    }

                    // Auto-wire matching ambientCG *_Roughness.jpg into WeatheredSurface materials.
                    if (mat.HasProperty("_RoughnessMap") && mainTex != null && mat.GetTexture("_RoughnessMap") == null)
                    {
                        string mainPath = AssetDatabase.GetAssetPath(mainTex);
                        if (!string.IsNullOrEmpty(mainPath) && mainPath.Contains("_Color."))
                        {
                            string roughPath = mainPath.Replace("_Color.", "_Roughness.");
                            var roughTex = AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
                            if (roughTex != null)
                            {
                                mat.SetTexture("_RoughnessMap", roughTex);
                                dirty = true;
                            }
                        }
                    }
                }

                if (dirty)
                {
                    EditorUtility.SetDirty(mat);
                    changed++;
                }
            }
            return changed;
        }

        static bool ContainsAny(string text, params string[] terms)
        {
            foreach (var t in terms)
                if (text.Contains(t)) return true;
            return false;
        }

        static void AssignSharedPbr(Material mat, Texture2D color, Texture2D normal, Texture2D rough, Texture2D ao,
            float desaturate, float bumpScale, Vector2 tiling)
        {
            if (color) { mat.SetTexture("_MainTex", color); mat.SetTextureScale("_MainTex", tiling); }
            if (normal && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", normal); mat.SetTextureScale("_BumpMap", tiling); }
            if (rough && mat.HasProperty("_RoughnessMap")) { mat.SetTexture("_RoughnessMap", rough); mat.SetTextureScale("_RoughnessMap", tiling); }
            if (ao && mat.HasProperty("_OcclusionMap")) { mat.SetTexture("_OcclusionMap", ao); mat.SetTextureScale("_OcclusionMap", tiling); }
            if (mat.HasProperty("_Desaturate")) mat.SetFloat("_Desaturate", desaturate);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
        }

        static int OptimizeAudio()
        {
            int changed = 0;
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/ChapterOne" });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var ai = AssetImporter.GetAtPath(path) as AudioImporter;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (ai == null || clip == null) continue;

                    var settings = ai.defaultSampleSettings;
                    AudioClipLoadType targetLoad = clip.length >= 8f
                        ? AudioClipLoadType.Streaming
                        : (clip.length >= 3f ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad);
                    float targetQuality = clip.length >= 8f ? 0.65f : 0.75f;

                    bool dirty = false;
                    if (settings.loadType != targetLoad) { settings.loadType = targetLoad; dirty = true; }
                    if (settings.compressionFormat != AudioCompressionFormat.Vorbis) { settings.compressionFormat = AudioCompressionFormat.Vorbis; dirty = true; }
                    if (Mathf.Abs(settings.quality - targetQuality) > 0.02f) { settings.quality = targetQuality; dirty = true; }

                    if (dirty)
                    {
                        ai.defaultSampleSettings = settings;
                        ai.SaveAndReimport();
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return changed;
        }

        public static string OptimizeLightsAndShadowsInOpenScene()
        {
            int disabledPointShadows = 0;
            int optimizedLights = 0;
            int trimmedClutterShadows = 0;

            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light == null || light.type == LightType.Directional) continue;

                // Point light real-time shadows cost 6 shadow-map render passes per frame each on Intel UHD.
                // Keep real-time shadows only on directional sun/moon and focused spotlights (flashlight, key bulbs).
                if (light.type == LightType.Point && light.shadows != LightShadows.None)
                {
                    light.shadows = LightShadows.None;
                    disabledPointShadows++;
                }

                light.renderMode = light.shadows == LightShadows.None
                    ? LightRenderMode.ForceVertex
                    : LightRenderMode.ForcePixel;
                EditorUtility.SetDirty(light);
                optimizedLights++;
            }

            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (renderer == null) continue;
                if (renderer.shadowCastingMode == ShadowCastingMode.Off) continue;

                string n = renderer.gameObject.name;
                if (IsLowImpactGroundClutter(n))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = true;
                    EditorUtility.SetDirty(renderer);
                    trimmedClutterShadows++;
                }
            }

            return $"SHADOWS_OPTIMIZED disabledPointShadows={disabledPointShadows} optimizedLights={optimizedLights} trimmedClutterShadows={trimmedClutterShadows}";
        }

        static bool IsLowImpactGroundClutter(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Leaf litter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Moss stones", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Undergrowth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Ground cover", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Fallen leaves", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Fern", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string ApplyToScene(Camera camera)
        {
            // SpatialRenderBatcher already produces the final render geometry.
            // Unity static batching would duplicate it again in the player data.
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetDynamicBatchingForPlatform(BuildTarget.StandaloneWindows64, true);

            if (camera != null)
                EnvironmentPerformance.Apply(camera);

            int distantRenderers = 0;
            var clearingCenter = new Vector3(0f, SiteLayout.HillElevation, 15f);

            foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer == null) continue;

                renderer.allowOcclusionWhenDynamic = true;

                if (!IsDistantEnvironment(renderer, clearingCenter)) continue;

                renderer.gameObject.layer = EnvironmentPerformance.DistantEnvironmentLayer;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                EditorUtility.SetDirty(renderer);
                distantRenderers++;
            }

            string shadowSummary = OptimizeLightsAndShadowsInOpenScene();
            string batching = SpatialRenderBatcher.Rebuild();
            if (camera != null) EditorUtility.SetDirty(camera);

            return $"ENVIRONMENT_OPTIMIZED distantRenderers={distantRenderers} " +
                   $"{shadowSummary} {batching} cullDistance=" +
                   EnvironmentPerformance.DistantEnvironmentCullDistance;
        }

        static bool IsDistantEnvironment(Renderer renderer, Vector3 clearingCenter)
        {
            var name = renderer.gameObject.name;

            if (name.StartsWith("Outer Forest ", StringComparison.Ordinal) ||
                name.StartsWith("Mountain Forest ", StringComparison.Ordinal) ||
                name.StartsWith("Colossal 20x Sacred World Tree", StringComparison.Ordinal))
                return true;

            return name == "Deep Forest Jungle Tree" &&
                   Vector3.Distance(renderer.bounds.center, clearingCenter) > 220f;
        }
    }
}
