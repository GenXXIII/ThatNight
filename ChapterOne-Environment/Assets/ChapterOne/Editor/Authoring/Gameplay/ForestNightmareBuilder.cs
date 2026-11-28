// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// ForestNightmareBuilder.cs — Single Authoritative Setup for Forest Nightmare
//
// Places the Forest Nightmare Opening cleanly inside the active scene:
// - Removes any duplicate Player visible body or old Forest Nightmare objects.
// - Places ForestFlashlightPickup on the ground at the deep-forest wake spot.
// - Places subtle beeswax candles & jasmine petals along the winding S-curve bends.
// - Places ShadowGhostWoman beneath the Colossal Sacred World Tree facing the trunk
//   (so the approaching Bride sees ONLY her shadowy back until she turns in rage).
// - Wires all references and audio clips onto ChapterOneDirector cleanly.
// ============================================================================

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterOne.Editor
{
    public static class ForestNightmareBuilder
    {
        const string DirectorRootName = "12 CHAPTER ONE STORY DIRECTOR";
        const string NightmareRootName = "Forest Nightmare Opening";

        [MenuItem("THAT NIGHT/Chapter 1/Setup Forest Nightmare Opening")]
        public static void ApplyAndSave()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Stop Play before setting up the Forest Nightmare opening.");

            Apply();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        public static void Apply()
        {
            var director = Object.FindFirstObjectByType<ChapterOneDirector>();
            if (!director)
                throw new System.InvalidOperationException("ChapterOneDirector is missing from the scene.");

            var directorRoot = GameObject.Find(DirectorRootName);
            if (!directorRoot)
                throw new System.InvalidOperationException(DirectorRootName + " is missing from the scene.");

            // 0. Clean up any duplicate "Player visible body" objects in the scene!
            int removedBodies = CleanupDuplicatePlayerBodies(directorRoot.transform);

            // Remove ALL existing Forest Nightmare Opening roots so zero duplicates can accumulate
            foreach (var existing in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing && existing.name == NightmareRootName)
                    Object.DestroyImmediate(existing.gameObject);
            }

            var root = new GameObject(NightmareRootName).transform;
            root.SetParent(directorRoot.transform, false);

            // 1. Flashlight pickup lying on the dark forest floor beside Bride's wake-up spot
            Vector2 spawnXZ = ChapterOneDirector.ForestNightmareTrail[0];
            Vector2 bend1XZ = ChapterOneDirector.ForestNightmareTrail[1];
            Vector3 toBend1 = new Vector3(bend1XZ.x - spawnXZ.x, 0f, bend1XZ.y - spawnXZ.y).normalized;
            Vector3 rightDir = Vector3.Cross(Vector3.up, toBend1).normalized;
            float wakeYaw = Mathf.Atan2(toBend1.x, toBend1.z) * Mathf.Rad2Deg;

            Vector3 flashXZ = new Vector3(spawnXZ.x, 0f, spawnXZ.y) + toBend1 * 0.95f + rightDir * 0.28f;
            Vector3 flashPos = SnapToGround(flashXZ.x, flashXZ.z) + Vector3.up * 0.045f;
            var flashlightPickup = BuildFlashlightPickup(root, flashPos, Quaternion.Euler(0f, wakeYaw + 32f, 90f));

            // 2. Subtle eerie Cambodian candle & jasmine markers along the winding left-right bends
            BuildWindingTrailMarkers(root);

            // 3. Shadow Ghost Woman in the open moonlit glade bay beneath the Colossal Sacred Tree (facing trunk)
            Vector3 ghostPos = SnapToGround(ChapterOneDirector.SacredTreeGhostPos.x, ChapterOneDirector.SacredTreeGhostPos.z);
            var ghost = BuildShadowGhostWoman(root, ghostPos);

            // 4. Wire serialized references onto ChapterOneDirector
            Undo.RecordObject(director, "Wire Forest Nightmare Opening");
            director.currentScene = GameScene.Scene00_ForestNightmare;
            director.forestNightmareRoot = root;
            director.forestFlashlight = flashlightPickup;
            director.ghostWoman = ghost;
            director.clipWomanCrying = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/WomanCrying.wav");
            director.clipNeckCrack = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NeckCrack.wav");
            director.clipShockGasp = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/ShockGasp.wav");
            if (!director.clipRumble) director.clipRumble = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/DeepRumble.wav");
            if (!director.clipScream) director.clipScream = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/Scream.wav");
            if (!director.clipRooster) director.clipRooster = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/DistantRooster.wav");

            // Keep nightmare props deactivated in edit mode until Scene00 starts
            root.gameObject.SetActive(false);

            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"FOREST_NIGHTMARE_SETUP: Cleanly wired flashlight, winding trail, ghost, and audio (removed {removedBodies} duplicate player body).");
        }

        static int CleanupDuplicatePlayerBodies(Transform directorRoot)
        {
            var fpBody = Object.FindFirstObjectByType<FirstPersonBody>(FindObjectsInactive.Include);
            Transform keep = fpBody ? fpBody.lowerBody : null;
            int removed = 0;

            var bodies = new System.Collections.Generic.List<GameObject>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t && t.name == "Player visible body")
                    bodies.Add(t.gameObject);
            }

            if (keep == null && bodies.Count > 0) keep = bodies[0].transform;

            foreach (var go in bodies)
            {
                if (keep != null && go.transform == keep)
                {
                    go.SetActive(false);
                    continue;
                }
                Object.DestroyImmediate(go);
                removed++;
            }

            if (fpBody && keep != null)
            {
                fpBody.lowerBody = keep;
                EditorUtility.SetDirty(fpBody);
            }
            return removed;
        }

        static Vector3 SnapToGround(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(x, 20.88f, z);
        }

        static Material EnsureMat(string name, Color color, float smoothness = 0.1f, Color? emission = null)
        {
            string folder = "Assets/ChapterOne/Gameplay/Materials/";
            System.IO.Directory.CreateDirectory(folder);
            string path = folder + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildWindingTrailMarkers(Transform parent)
        {
            var trailRoot = new GameObject("Winding Trail Bend Markers").transform;
            trailRoot.SetParent(parent, false);

            var candleMat = EnsureMat("Nightmare Red Candle", new Color(0.68f, 0.10f, 0.10f), 0.35f);
            var flameMat = EnsureMat("Nightmare Flame", new Color(1.0f, 0.72f, 0.24f), 0f, new Color(2.4f, 1.1f, 0.35f));
            var jasmineMat = EnsureMat("Nightmare Clue Jasmine", new Color(0.95f, 0.94f, 0.88f), 0.1f, new Color(0.08f, 0.08f, 0.06f));

            var trail = ChapterOneDirector.ForestNightmareTrail;
            for (int i = 1; i <= 5 && i < trail.Length; i++)
            {
                Vector2 wp = trail[i];
                Vector3 pos = SnapToGround(wp.x, wp.y);

                var bendGo = new GameObject($"Trail Bend Marker {i}");
                bendGo.transform.SetParent(trailRoot, false);
                bendGo.transform.position = pos;

                var candle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                candle.name = "Ritual Candle";
                candle.transform.SetParent(bendGo.transform, false);
                candle.transform.localPosition = new Vector3(0f, 0.10f, 0f);
                candle.transform.localScale = new Vector3(0.05f, 0.10f, 0.05f);
                candle.GetComponent<Renderer>().sharedMaterial = candleMat;
                Object.DestroyImmediate(candle.GetComponent<Collider>());

                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "Candle Flame";
                flame.transform.SetParent(bendGo.transform, false);
                flame.transform.localPosition = new Vector3(0f, 0.23f, 0f);
                flame.transform.localScale = new Vector3(0.03f, 0.055f, 0.03f);
                flame.GetComponent<Renderer>().sharedMaterial = flameMat;
                Object.DestroyImmediate(flame.GetComponent<Collider>());

                var lightGo = new GameObject("Candle Glow");
                lightGo.transform.SetParent(bendGo.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.38f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1.0f, 0.56f, 0.22f);
                light.range = 8.5f;
                light.intensity = 1.35f;
                light.shadows = LightShadows.None;

                Vector2 nextWp = trail[Mathf.Min(i + 1, trail.Length - 1)];
                Vector3 nextDir = new Vector3(nextWp.x - wp.x, 0f, nextWp.y - wp.y).normalized;
                Vector3 perp = Vector3.Cross(Vector3.up, nextDir);
                for (int p = 0; p < 5; p++)
                {
                    var petal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    petal.name = "Jasmine Petal " + p;
                    petal.transform.SetParent(bendGo.transform, false);
                    float side = ((p % 2 == 0) ? 1f : -1f) * (0.22f + p * 0.10f);
                    petal.transform.localPosition = nextDir * (0.55f + p * 0.95f) + perp * side + Vector3.up * 0.025f;
                    petal.transform.localScale = new Vector3(0.075f, 0.02f, 0.075f);
                    petal.GetComponent<Renderer>().sharedMaterial = jasmineMat;
                    Object.DestroyImmediate(petal.GetComponent<Collider>());
                }
            }
        }

        static ForestFlashlightPickup BuildFlashlightPickup(Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("Forest Nightmare Flashlight");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);

            var metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Gameplay/Materials/Flashlight black metal.mat")
                        ?? EnsureMat("Nightmare Flashlight Body", new Color(0.08f, 0.09f, 0.10f), 0.55f);
            var lensMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Gameplay/Materials/Flashlight Lens Glass.mat")
                       ?? EnsureMat("Nightmare Flashlight Lens", new Color(0.85f, 0.88f, 0.80f), 0.9f, new Color(0.55f, 0.50f, 0.35f));

            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "Flashlight Handle";
            barrel.transform.SetParent(go.transform, false);
            barrel.transform.localPosition = Vector3.zero;
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.044f, 0.11f, 0.044f);
            barrel.GetComponent<Renderer>().sharedMaterial = metalMat;
            Object.DestroyImmediate(barrel.GetComponent<Collider>());

            var bezel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bezel.name = "Flashlight Head";
            bezel.transform.SetParent(go.transform, false);
            bezel.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            bezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bezel.transform.localScale = new Vector3(0.064f, 0.03f, 0.064f);
            bezel.GetComponent<Renderer>().sharedMaterial = metalMat;
            Object.DestroyImmediate(bezel.GetComponent<Collider>());

            var lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lens.name = "Flashlight Lens";
            lens.transform.SetParent(go.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.148f);
            lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lens.transform.localScale = new Vector3(0.052f, 0.004f, 0.052f);
            lens.GetComponent<Renderer>().sharedMaterial = lensMat;
            Object.DestroyImmediate(lens.GetComponent<Collider>());

            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.32f, 0.28f, 0.42f);
            box.center = new Vector3(0f, 0f, 0.04f);

            var glintObj = new GameObject("Flashlight Glint Light");
            glintObj.transform.SetParent(go.transform, false);
            glintObj.transform.localPosition = new Vector3(0f, 0.20f, 0.14f);
            var glint = glintObj.AddComponent<Light>();
            glint.type = LightType.Point;
            glint.color = new Color(1.0f, 0.88f, 0.65f);
            glint.range = 3.8f;
            glint.intensity = 1.25f;
            glint.shadows = LightShadows.None;

            // Single authoritative SpotLight attached to the held flashlight (explorer.flashlight stays OFF)
            var beamObj = new GameObject("Flashlight Beam");
            beamObj.transform.SetParent(go.transform, false);
            beamObj.transform.localPosition = new Vector3(0f, 0f, 0.16f);
            beamObj.transform.localRotation = Quaternion.identity;
            var beam = beamObj.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.color = new Color(1.0f, 0.92f, 0.80f);
            beam.range = 32f;
            beam.intensity = 4.2f;
            beam.spotAngle = 54f;
            beam.innerSpotAngle = 24f;
            beam.shadows = LightShadows.Soft;
            beam.enabled = false;

            var pickup = go.AddComponent<ForestFlashlightPickup>();
            pickup.groundGlintLight = glint;
            pickup.beamLight = beam;
            return pickup;
        }

        static ShadowGhostWoman BuildShadowGhostWoman(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Shadow Ghost Woman");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            // Face North-Northeast toward the giant tree trunk so ONLY her back is visible while crying
            root.transform.rotation = Quaternion.Euler(0f, 12f, 0f);

            var ghost = root.AddComponent<ShadowGhostWoman>();
            ghost.cryingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/WomanCrying.wav");
            ghost.neckCrackClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NeckCrack.wav");
            ghost.screamClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/Scream.wav");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, root.transform);
                inst.name = "Shadow Silhouette Model";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                ghost.modelRoot = inst.transform;

                var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (smr != null)
                {
                    smr.sharedMaterials = EnsureRealGhostMaterials();
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    smr.receiveShadows = true;
                }
            }

            // Cold moonlight rim light behind her illuminating the misty glade & giant tree bark
            var rimObj = new GameObject("Sacred Tree Shadow Rim Light");
            rimObj.transform.SetParent(parent, false);
            rimObj.transform.position = pos + new Vector3(-1.5f, 3.8f, 6.2f);
            var rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.56f, 0.80f, 0.98f);
            rim.range = 30f;
            rim.intensity = 3.2f;
            rim.shadows = LightShadows.None;
            ghost.backRimLight = rim;

            var faceLightObj = new GameObject("Shadow Face Rim Light");
            faceLightObj.transform.SetParent(root.transform, false);
            faceLightObj.transform.localPosition = new Vector3(0.25f, 1.80f, 1.25f);
            var faceRim = faceLightObj.AddComponent<Light>();
            faceRim.type = LightType.Point;
            faceRim.color = new Color(0.62f, 0.82f, 0.96f);
            faceRim.range = 5.0f;
            faceRim.intensity = 1.15f;
            faceRim.shadows = LightShadows.None;
            faceRim.enabled = false;
            ghost.faceSilhouetteLight = faceRim;

            ghost.CacheBones();
            return ghost;
        }

        public static Material[] EnsureRealGhostMaterials()
        {
            const string matDir = "Assets/ChapterOne/Gameplay/Materials/";
            const string texDir = "Assets/ChapterOne/Characters/Mother/";
            System.IO.Directory.CreateDirectory(matDir);

            var standard = Shader.Find("Standard");
            var bodyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "f001_body_color.tga");
            var bodyNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "f001_body_normal.tga");
            var headTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "f001_head_color.tga");
            var headNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "f001_head_normal.tga");
            var hairTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "f001_opacity_color.tga");

            Material LoadOrCreate(string fileName)
            {
                string path = matDir + fileName;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m)
                {
                    m = new Material(standard);
                    AssetDatabase.CreateAsset(m, path);
                }
                if (standard && m.shader != standard) m.shader = standard;
                return m;
            }

            // Slot 0: Real human body/dress in cold corpse-pale moonlit tone
            var bodyMat = LoadOrCreate("GhostRealBody.mat");
            bodyMat.SetFloat("_Mode", 0f);
            bodyMat.DisableKeyword("_ALPHATEST_ON");
            bodyMat.DisableKeyword("_ALPHABLEND_ON");
            bodyMat.renderQueue = -1;
            bodyMat.SetTexture("_MainTex", bodyTex);
            if (bodyNorm)
            {
                bodyMat.SetTexture("_BumpMap", bodyNorm);
                bodyMat.EnableKeyword("_NORMALMAP");
                bodyMat.SetFloat("_BumpScale", 1.0f);
            }
            bodyMat.color = new Color(0.46f, 0.52f, 0.58f, 1f);
            bodyMat.SetFloat("_Glossiness", 0.14f);
            bodyMat.SetFloat("_Metallic", 0f);
            bodyMat.EnableKeyword("_EMISSION");
            bodyMat.SetColor("_EmissionColor", new Color(0.032f, 0.044f, 0.056f));
            EditorUtility.SetDirty(bodyMat);

            // Slot 1: Real human head/face in terrifying pale moonlit corpse skin
            var headMat = LoadOrCreate("GhostRealHead.mat");
            headMat.SetFloat("_Mode", 0f);
            headMat.DisableKeyword("_ALPHATEST_ON");
            headMat.DisableKeyword("_ALPHABLEND_ON");
            headMat.renderQueue = -1;
            headMat.SetTexture("_MainTex", headTex);
            if (headNorm)
            {
                headMat.SetTexture("_BumpMap", headNorm);
                headMat.EnableKeyword("_NORMALMAP");
                headMat.SetFloat("_BumpScale", 1.15f);
            }
            headMat.color = new Color(0.70f, 0.78f, 0.84f, 1f);
            headMat.SetFloat("_Glossiness", 0.22f);
            headMat.SetFloat("_Metallic", 0f);
            headMat.EnableKeyword("_EMISSION");
            headMat.SetColor("_EmissionColor", new Color(0.052f, 0.072f, 0.090f));
            EditorUtility.SetDirty(headMat);

            // Slot 2: Damp dark human hair (Cutout alpha)
            var hairMat = LoadOrCreate("GhostRealHair.mat");
            hairMat.SetFloat("_Mode", 1f);
            hairMat.EnableKeyword("_ALPHATEST_ON");
            hairMat.DisableKeyword("_ALPHABLEND_ON");
            hairMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            hairMat.renderQueue = 2450;
            hairMat.SetTexture("_MainTex", hairTex);
            hairMat.color = new Color(0.06f, 0.07f, 0.09f, 1f);
            hairMat.SetFloat("_Cutoff", 0.42f);
            hairMat.SetFloat("_Glossiness", 0.08f);
            hairMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(hairMat);

            return new[] { bodyMat, headMat, hairMat };
        }

        static int ResetGhostBonesToPrefabRestPose(Transform ghostModelRoot)
        {
            if (!ghostModelRoot) return 0;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (!prefab) return 0;

            var refBones = new System.Collections.Generic.Dictionary<string, Transform>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                if (t && !refBones.ContainsKey(t.name)) refBones[t.name] = t;

            int reset = 0;
            foreach (var t in ghostModelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!t || t == ghostModelRoot) continue;
                if (refBones.TryGetValue(t.name, out var src))
                {
                    t.localPosition = src.localPosition;
                    t.localRotation = src.localRotation;
                    t.localScale = src.localScale;
                    EditorUtility.SetDirty(t);
                    reset++;
                }
            }
            return reset;
        }

        public static string UpgradeSceneGhostToRealHuman()
        {
            var ghost = Object.FindFirstObjectByType<ShadowGhostWoman>(FindObjectsInactive.Include);
            if (!ghost) return "GHOST_NOT_FOUND";

            // Position cleanly IN FRONT & DEAD-CENTER facing the middle of the colossal Big Tree (38.9 deg azimuth)
            Vector3 frontSpot = SnapToGround(SacredWorldTreeBuilder.GhostSpot.x, SacredWorldTreeBuilder.GhostSpot.z);
            ghost.transform.SetPositionAndRotation(frontSpot, Quaternion.Euler(0f, 38.9f, 0f));

            // Scale to full adult player height (~1.72m tall so the player looks straight across, never down at a small figure!)
            Transform mRoot = ghost.modelRoot ? ghost.modelRoot : ghost.transform;
            if (ghost.modelRoot)
            {
                ghost.modelRoot.localPosition = Vector3.zero;
                ghost.modelRoot.localRotation = Quaternion.identity;
                ghost.modelRoot.localScale = Vector3.one * 1.14f;
                EditorUtility.SetDirty(ghost.modelRoot);
            }

            int resetBones = ResetGhostBonesToPrefabRestPose(mRoot);

            var mats = EnsureRealGhostMaterials();
            int updatedRenderers = 0;
            foreach (var smr in ghost.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = mats;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                smr.receiveShadows = true;
                EditorUtility.SetDirty(smr);
                updatedRenderers++;
            }

            // Build & attach authentic Cambodian Longvek-period attire (long Sampot skirt, diagonal Sbai shawl, long loose hair)
            string longvekStatus = BuildLongvekPeriodCostume(ghost);

            if (ghost.backRimLight)
            {
                ghost.backRimLight.transform.position = frontSpot + new Vector3(1.8f, 3.2f, 3.6f);
                ghost.backRimLight.color = new Color(0.46f, 0.70f, 0.90f);
                ghost.backRimLight.range = 18f;
                ghost.backRimLight.intensity = 1.05f;
                EditorUtility.SetDirty(ghost.backRimLight);
            }
            if (ghost.faceSilhouetteLight)
            {
                ghost.faceSilhouetteLight.color = new Color(0.60f, 0.82f, 0.96f);
                ghost.faceSilhouetteLight.range = 5.4f;
                ghost.faceSilhouetteLight.intensity = 1.65f;
                ghost.faceSilhouetteLight.transform.localPosition = new Vector3(0.20f, 1.72f, 1.35f);
                EditorUtility.SetDirty(ghost.faceSilhouetteLight);
            }

            // Refresh audio clip reference so the new real CC0 NeckCrack.wav is always wired
            var realCrack = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NeckCrack.wav");
            if (realCrack) ghost.neckCrackClip = realCrack;
            EditorUtility.SetDirty(ghost);

            // Clean up obsolete flat black shadow materials (no dead duplicates)
            AssetDatabase.DeleteAsset("Assets/ChapterOne/Gameplay/Materials/GhostShadowBody.mat");
            AssetDatabase.DeleteAsset("Assets/ChapterOne/Gameplay/Materials/GhostShadowHair.mat");

            return $"GHOST_REAL_PBR_WIRED renderers={updatedRenderers} resetBones={resetBones} {longvekStatus}";
        }

        static string BuildLongvekPeriodCostume(ShadowGhostWoman ghost)
        {
            const string meshDir = "Assets/ChapterOne/Gameplay/Meshes/";
            const string matDir = "Assets/ChapterOne/Gameplay/Materials/";
            System.IO.Directory.CreateDirectory(meshDir);
            System.IO.Directory.CreateDirectory(matDir);

            // Clean up any previous Longvek costume pieces first (zero duplicates!)
            foreach (var old in ghost.GetComponentsInChildren<Transform>(true))
            {
                if (old && (old.name == "Longvek Sampot Skirt" || old.name == "Longvek Sbai Shawl" || old.name == "Longvek Long Hair"))
                    Object.DestroyImmediate(old.gameObject);
            }

            ghost.CacheBones();
            var fabricNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Fabric035/Fabric035_1K-JPG_NormalGL.jpg");
            var std = Shader.Find("Standard");

            Material MakeClothMat(string fileName, Color tint, float gloss, Color emission)
            {
                string path = matDir + fileName;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(std); AssetDatabase.CreateAsset(m, path); }
                if (std && m.shader != std) m.shader = std;
                // Clean solid aged Longvek Khmer silk + subtle woven fabric normal map (no modern plaid color pattern!)
                m.SetTexture("_MainTex", null);
                if (fabricNorm)
                {
                    m.SetTexture("_BumpMap", fabricNorm);
                    m.SetTextureScale("_BumpMap", new Vector2(6f, 6f));
                    m.EnableKeyword("_NORMALMAP");
                    m.SetFloat("_BumpScale", 0.65f);
                }
                m.color = tint;
                m.SetFloat("_Glossiness", gloss);
                m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                EditorUtility.SetDirty(m);
                return m;
            }

            // 1. Aged Longvek deep Khmer maroon-indigo traditional Sampot silk (weathered & ghostly!)
            var sampotMat = MakeClothMat("LongvekSampot.mat", new Color(0.22f, 0.10f, 0.13f, 1f), 0.18f, new Color(0.020f, 0.014f, 0.018f));
            // 2. Aged Longvek pale antique ivory-silver woven Sbai sash draped diagonally over shoulder & back
            var sbaiMat = MakeClothMat("LongvekSbai.mat", new Color(0.62f, 0.60f, 0.54f, 1f), 0.22f, new Color(0.044f, 0.052f, 0.058f));
            // 3. Long wet jet-black Khmer hair cascading down her back
            var hairMat = MakeClothMat("LongvekHair.mat", new Color(0.035f, 0.04f, 0.05f, 1f), 0.10f, Color.black);

            Mesh SaveMesh(Mesh m, string fileName)
            {
                string path = meshDir + fileName;
                var ex = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (ex) { EditorUtility.CopySerialized(m, ex); Object.DestroyImmediate(m); EditorUtility.SetDirty(ex); return ex; }
                AssetDatabase.CreateAsset(m, path);
                return m;
            }

            int parts = 0;

            // --- A. LONGVEK LONG SAMPOT SKIRT (waist to ankles, pleated draped wrap skirt) ---
            Transform pelvisBone = ghost.pelvis ? ghost.pelvis : ghost.transform;
            {
                const int rows = 14, segs = 28;
                var verts = new System.Collections.Generic.List<Vector3>();
                var uvs = new System.Collections.Generic.List<Vector2>();
                var tris = new System.Collections.Generic.List<int>();
                // Local space of ghost root -> convert into pelvisBone local space so it aligns cleanly with her body!
                Transform refRoot = ghost.modelRoot ? ghost.modelRoot : ghost.transform;
                for (int r = 0; r <= rows; r++)
                {
                    float u = r / (float)rows; // 0 = waist (y=0.96), 1 = ankle hem (y=0.06)
                    float y = Mathf.Lerp(0.97f, 0.06f, u);
                    // Graceful traditional Khmer Sampot silhouette: fitted waist -> soft hip curve -> draped pleated ankle hem
                    float rx = Mathf.Lerp(0.155f, 0.235f, Mathf.Pow(u, 0.72f)) + Mathf.Sin(u * Mathf.PI) * 0.025f;
                    float rz = Mathf.Lerp(0.125f, 0.205f, Mathf.Pow(u, 0.78f)) + Mathf.Sin(u * Mathf.PI) * 0.020f;
                    for (int s = 0; s <= segs; s++)
                    {
                        float a = (s % segs) * (Mathf.PI * 2f / segs);
                        // Soft vertical cloth pleats + front wrap fold
                        float pleat = 1f + 0.038f * Mathf.Sin(a * 12f) * u + 0.028f * Mathf.Cos(a * 5f + u * 2f) * u;
                        Vector3 modelPt = new(Mathf.Cos(a) * rx * pleat, y, Mathf.Sin(a) * rz * pleat - 0.01f);
                        Vector3 worldPt = refRoot.TransformPoint(modelPt);
                        verts.Add(pelvisBone.InverseTransformPoint(worldPt));
                        uvs.Add(new Vector2((s / (float)segs) * 2f, u * 2.5f));
                    }
                }
                int stride = segs + 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int i00 = r * stride + s, i10 = i00 + stride, i11 = i10 + 1, i01 = i00 + 1;
                        // Outer face
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                        // Inner face (double-sided cloth)
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                }
                var skirtMesh = new Mesh { name = "LongvekSampot" };
                skirtMesh.SetVertices(verts); skirtMesh.SetUVs(0, uvs); skirtMesh.SetTriangles(tris, 0);
                skirtMesh.RecalculateNormals(); skirtMesh.RecalculateTangents(); skirtMesh.RecalculateBounds();
                skirtMesh = SaveMesh(skirtMesh, "LongvekSampot.asset");

                var go = new GameObject("Longvek Sampot Skirt");
                go.transform.SetParent(pelvisBone, false);
                go.AddComponent<MeshFilter>().sharedMesh = skirtMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sampotMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                parts++;
            }

            // --- B. LONGVEK DIAGONAL SBAI SHAWL (wraps chest & left shoulder, drapes long down her back!) ---
            Transform chestBone = ghost.spine2 ? ghost.spine2 : (ghost.spine1 ? ghost.spine1 : ghost.transform);
            {
                Transform refRoot = ghost.modelRoot ? ghost.modelRoot : ghost.transform;
                var verts = new System.Collections.Generic.List<Vector3>();
                var uvs = new System.Collections.Generic.List<Vector2>();
                var tris = new System.Collections.Generic.List<int>();

                // 1) Fitted traditional Longvek bodice wrap across chest/torso
                const int bRows = 8, bSegs = 24;
                int bBase = verts.Count;
                for (int r = 0; r <= bRows; r++)
                {
                    float u = r / (float)bRows; // 0 = upper chest (y=1.28), 1 = waist (y=0.95)
                    float y = Mathf.Lerp(1.29f, 0.94f, u);
                    float rx = Mathf.Lerp(0.168f, 0.150f, u);
                    float rz = Mathf.Lerp(0.132f, 0.118f, u);
                    for (int s = 0; s <= bSegs; s++)
                    {
                        float a = (s % bSegs) * (Mathf.PI * 2f / bSegs);
                        // Diagonal top edge rises higher over her left shoulder (-X side)
                        float diagRise = Mathf.Clamp01(-Mathf.Cos(a) * 0.5f + 0.5f) * 0.08f * (1f - u);
                        Vector3 modelPt = new(Mathf.Cos(a) * rx, y + diagRise, Mathf.Sin(a) * rz - 0.008f);
                        verts.Add(chestBone.InverseTransformPoint(refRoot.TransformPoint(modelPt)));
                        uvs.Add(new Vector2(s / (float)bSegs, u));
                    }
                }
                int bStride = bSegs + 1;
                for (int r = 0; r < bRows; r++)
                {
                    for (int s = 0; s < bSegs; s++)
                    {
                        int i00 = bBase + r * bStride + s, i10 = i00 + bStride, i11 = i10 + 1, i01 = i00 + 1;
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                }

                // 2) Flowing Sbai sash over left shoulder draping long down her back to mid-thigh!
                const int sRows = 14, sCols = 5;
                int sBase = verts.Count;
                for (int r = 0; r <= sRows; r++)
                {
                    float t = r / (float)sRows; // 0 = front right hip -> 0.42 = over left shoulder -> 1.0 = trailing down back!
                    Vector3 center;
                    Vector3 widthAxis;
                    if (t < 0.42f)
                    {
                        float u = t / 0.42f;
                        center = new Vector3(Mathf.Lerp(0.14f, -0.14f, u), Mathf.Lerp(0.96f, 1.38f, u), Mathf.Lerp(0.13f, 0.06f, u));
                        widthAxis = new Vector3(0.05f, 0.03f, 0.02f).normalized;
                    }
                    else
                    {
                        float u = (t - 0.42f) / 0.58f;
                        // Flows gracefully over left shoulder and trails down the back in a ghostly ribbon!
                        float wave = Mathf.Sin(u * 4.5f) * 0.022f;
                        center = new Vector3(Mathf.Lerp(-0.14f, -0.05f, u) + wave, Mathf.Lerp(1.38f, 0.52f, u), Mathf.Lerp(-0.08f, -0.175f, Mathf.Pow(u, 0.6f)));
                        widthAxis = Vector3.right;
                    }
                    float halfW = Mathf.Lerp(0.085f, 0.115f, t);
                    for (int c = 0; c <= sCols; c++)
                    {
                        float cu = (c / (float)sCols) * 2f - 1f;
                        float curveZ = -0.015f * (1f - cu * cu);
                        Vector3 modelPt = center + widthAxis * (cu * halfW) + new Vector3(0f, 0f, curveZ);
                        verts.Add(chestBone.InverseTransformPoint(refRoot.TransformPoint(modelPt)));
                        uvs.Add(new Vector2(c / (float)sCols, t * 3f));
                    }
                }
                int sStride = sCols + 1;
                for (int r = 0; r < sRows; r++)
                {
                    for (int c = 0; c < sCols; c++)
                    {
                        int i00 = sBase + r * sStride + c, i10 = i00 + sStride, i11 = i10 + 1, i01 = i00 + 1;
                        // Single clean outward-facing mesh (no overlapping same-vertex reverse triangles!)
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                    }
                }

                var sbaiMesh = new Mesh { name = "LongvekSbai" };
                sbaiMesh.SetVertices(verts); sbaiMesh.SetUVs(0, uvs); sbaiMesh.SetTriangles(tris, 0);
                sbaiMesh.RecalculateNormals(); sbaiMesh.RecalculateTangents(); sbaiMesh.RecalculateBounds();
                sbaiMesh = SaveMesh(sbaiMesh, "LongvekSbai.asset");

                var go = new GameObject("Longvek Sbai Shawl");
                go.transform.SetParent(chestBone, false);
                go.AddComponent<MeshFilter>().sharedMesh = sbaiMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = sbaiMat;
                // Disable shadow casting on thin double-sided silk ribbon to eliminate self-shadow Z-fighting patches!
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                parts++;
            }

            // --- C. LONG LOOSE FLOWING DARK KHMER HAIR (covers modern top bun, cascades down back & shoulders!) ---
            Transform headBone = ghost.head ? ghost.head : ghost.transform;
            {
                Transform refRoot = ghost.modelRoot ? ghost.modelRoot : ghost.transform;
                var verts = new System.Collections.Generic.List<Vector3>();
                var uvs = new System.Collections.Generic.List<Vector2>();
                var tris = new System.Collections.Generic.List<int>();

                const int hRows = 12, hSegs = 22;
                for (int r = 0; r <= hRows; r++)
                {
                    float u = r / (float)hRows; // 0 = crown of head (y=1.63), 1 = long loose tips below shoulders (y=1.02)
                    float y = Mathf.Lerp(1.635f, 1.02f, u);
                    for (int s = 0; s <= hSegs; s++)
                    {
                        // Wraps around back & sides of head (leaving face cleanly open in front +Z!)
                        float su = s / (float)hSegs;
                        float a = Mathf.Lerp(-Mathf.PI * 0.20f, Mathf.PI * 1.20f, su); // covers sides & back (-Z)
                        float baseR = u < 0.25f ? Mathf.Lerp(0.055f, 0.118f, u / 0.25f) : Mathf.Lerp(0.118f, 0.172f, (u - 0.25f) / 0.75f);
                        float strandWave = 1f + 0.08f * Mathf.Sin(su * 24f + u * 5f) * u;
                        float x = Mathf.Cos(a) * baseR * strandWave;
                        // Hang smoothly behind her head & shoulders
                        float z = -Mathf.Sin(a) * baseR * strandWave - Mathf.Lerp(0.015f, 0.095f, u);
                        Vector3 modelPt = new(x, y, z);
                        verts.Add(headBone.InverseTransformPoint(refRoot.TransformPoint(modelPt)));
                        uvs.Add(new Vector2(su * 2f, u * 2f));
                    }
                }
                int hStride = hSegs + 1;
                for (int r = 0; r < hRows; r++)
                {
                    for (int s = 0; s < hSegs; s++)
                    {
                        int i00 = r * hStride + s, i10 = i00 + hStride, i11 = i10 + 1, i01 = i00 + 1;
                        tris.Add(i00); tris.Add(i01); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i10);
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                    }
                }

                var hairMesh = new Mesh { name = "LongvekLongHair" };
                hairMesh.SetVertices(verts); hairMesh.SetUVs(0, uvs); hairMesh.SetTriangles(tris, 0);
                hairMesh.RecalculateNormals(); hairMesh.RecalculateTangents(); hairMesh.RecalculateBounds();
                hairMesh = SaveMesh(hairMesh, "LongvekLongHair.asset");

                var go = new GameObject("Longvek Long Hair");
                go.transform.SetParent(headBone, false);
                go.AddComponent<MeshFilter>().sharedMesh = hairMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = hairMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                parts++;
            }

            return $"longvekParts={parts}";
        }
    }
}
