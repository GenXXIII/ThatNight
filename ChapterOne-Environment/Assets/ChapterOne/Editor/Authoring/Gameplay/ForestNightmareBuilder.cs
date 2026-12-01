using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Authoritative setup for the Forest Nightmare Opening: cleans duplicate player bodies,
    /// places trail markers, flashlight pickup, and wires ShadowGhostWoman + audio onto ChapterOneDirector.
    /// </summary>
    public static class ForestNightmareBuilder
    {
        const string DirectorRootName = "12 CHAPTER ONE STORY DIRECTOR";
        const string NightmareRootName = "Forest Nightmare Opening";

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
            if (!director) throw new System.InvalidOperationException("ChapterOneDirector is missing from the scene.");

            var directorRoot = GameObject.Find(DirectorRootName);
            if (!directorRoot) throw new System.InvalidOperationException(DirectorRootName + " is missing from the scene.");

            int removedBodies = CleanupDuplicatePlayerBodies();

            foreach (var existing in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing && existing.name == NightmareRootName)
                    Object.DestroyImmediate(existing.gameObject);
            }

            var root = new GameObject(NightmareRootName).transform;
            root.SetParent(directorRoot.transform, false);

            Vector2 spawnXZ = ChapterOneDirector.ForestNightmareTrail[0];
            Vector2 bend1XZ = ChapterOneDirector.ForestNightmareTrail[1];
            Vector3 toBend1 = new Vector3(bend1XZ.x - spawnXZ.x, 0f, bend1XZ.y - spawnXZ.y).normalized;
            Vector3 rightDir = Vector3.Cross(Vector3.up, toBend1).normalized;
            float wakeYaw = Mathf.Atan2(toBend1.x, toBend1.z) * Mathf.Rad2Deg;

            Vector3 flashXZ = new Vector3(spawnXZ.x, 0f, spawnXZ.y) + toBend1 * 0.95f + rightDir * 0.28f;
            Vector3 flashPos = SnapToGround(flashXZ.x, flashXZ.z) + Vector3.up * 0.045f;
            var flashlightPickup = BuildFlashlightPickup(root, flashPos, Quaternion.Euler(0f, wakeYaw + 32f, 90f));

            BuildWindingTrailMarkers(root);

            Vector3 ghostPos = SnapToGround(ChapterOneDirector.SacredTreeGhostPos.x, ChapterOneDirector.SacredTreeGhostPos.z);
            var ghost = GhostWomanBuilder.Build(root, ghostPos);

            Undo.RecordObject(director, "Wire Forest Nightmare Opening");
            director.currentScene = GameScene.Scene00_ForestNightmare;
            director.forestNightmareRoot = root;
            director.forestFlashlight = flashlightPickup;
            director.ghostWoman = ghost;
            director.clipWomanCrying = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/WomanCrying.wav");
            director.clipNeckCrack = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NeckCrack.wav");
            director.clipShockGasp = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/ShockGasp.wav");
            director.clipHorrorTensionClimb = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/HorrorTensionClimb.wav");
            if (!director.clipRumble) director.clipRumble = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/DeepRumble.wav");
            if (!director.clipScream) director.clipScream = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/Scream.wav");
            if (!director.clipRooster) director.clipRooster = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/DistantRooster.wav");

            // Keep Forest Nightmare Opening active in Edit Mode so the Ghost model & trail features
            // remain visible in the Unity Scene View (Play Mode hides it after Scene 00 finishes).
            root.gameObject.SetActive(true);

            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"FOREST_NIGHTMARE_SETUP: Cleanly wired flashlight, winding trail, ghost, and audio (removed {removedBodies} duplicate player body).");
        }

        public static string UpgradeSceneGhostToRealHuman() => GhostWomanBuilder.UpgradeSceneGhostToRealHuman();

        public static Vector3 SnapToGround(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var hit, 200f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(x, 20.88f, z);
        }

        static int CleanupDuplicatePlayerBodies()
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

        static Material EnsureMat(string name, Color color, float smoothness = 0.1f, Color? emission = null)
        {
            const string folder = "Assets/ChapterOne/Gameplay/Materials/";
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
                var bendGo = new GameObject($"Trail Bend Marker {i}");
                bendGo.transform.SetParent(trailRoot, false);
                bendGo.transform.position = SnapToGround(wp.x, wp.y);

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

            void MakeCylinder(string name, Vector3 lPos, Vector3 lScale, Material mat)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                c.name = name;
                c.transform.SetParent(go.transform, false);
                c.transform.localPosition = lPos;
                c.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                c.transform.localScale = lScale;
                c.GetComponent<Renderer>().sharedMaterial = mat;
                Object.DestroyImmediate(c.GetComponent<Collider>());
            }

            MakeCylinder("Flashlight Handle", Vector3.zero, new Vector3(0.044f, 0.11f, 0.044f), metalMat);
            MakeCylinder("Flashlight Head", new Vector3(0f, 0f, 0.12f), new Vector3(0.064f, 0.03f, 0.064f), metalMat);
            MakeCylinder("Flashlight Lens", new Vector3(0f, 0f, 0.148f), new Vector3(0.052f, 0.004f, 0.052f), lensMat);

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

            var beamObj = new GameObject("Flashlight Beam");
            beamObj.transform.SetParent(go.transform, false);
            beamObj.transform.localPosition = new Vector3(0f, 0f, 0.16f);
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
    }
}
