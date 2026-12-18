using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Spawns, scales, and remodels the Chapter 1 Khmer Ghost Woman
    /// (realistic human proportions matching player height, skinned Khmer strapless chest wrap
    /// &amp; Sampot Chong Kben, bare shoulders/arms/calves/feet, and Chapter-1 face-concealing hair veil).
    /// </summary>
    public static class GhostWomanBuilder
    {
        // Native Female_Adult_01 eye height is 1.61m (total ~1.71m). At 1.015x, eyes sit at ~1.634m —
        // dead eye-to-eye level with the player's grounded camera (~1.63m).
        public const float PlayerMatchedScale = 1.015f;

        public static ShadowGhostWoman Build(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Shadow Ghost Woman");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 38.9f, 0f);

            var ghost = root.AddComponent<ShadowGhostWoman>();
            ghost.cryingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/WomanCrying.wav");
            ghost.neckCrackClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NeckCrack.wav");
            ghost.screamClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/Scream.wav");
            ghost.tensionClimbClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/HorrorTensionClimb.wav");
            ghost.concealFaceInChapterOne = true;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, root.transform);
                inst.name = "Shadow Silhouette Model";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * PlayerMatchedScale;
                ghost.modelRoot = inst.transform;
            }

            var rimObj = new GameObject("Sacred Tree Shadow Rim Light");
            rimObj.transform.SetParent(parent, false);
            rimObj.transform.position = pos + new Vector3(1.6f, 2.75f, 3.2f);
            var rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.54f, 0.72f, 0.88f);
            rim.range = 16f;
            rim.intensity = 1.45f;
            rim.shadows = LightShadows.None;
            ghost.backRimLight = rim;

            // Keep face light disabled in Chapter 1 so the ghost's face is NOT revealed yet
            var faceLightObj = new GameObject("Shadow Face Rim Light");
            faceLightObj.transform.SetParent(root.transform, false);
            faceLightObj.transform.localPosition = new Vector3(0.20f, 1.62f, 1.25f);
            var faceRim = faceLightObj.AddComponent<Light>();
            faceRim.type = LightType.Point;
            faceRim.color = new Color(0.45f, 0.62f, 0.78f);
            faceRim.range = 4.0f;
            faceRim.intensity = 0f;
            faceRim.shadows = LightShadows.None;
            faceRim.enabled = false;
            ghost.faceSilhouetteLight = faceRim;

            KhmerGhostCostumeBuilder.BuildAndAttach(ghost);
            ghost.CacheBones();
            return ghost;
        }

        public static string UpgradeSceneGhostToRealHuman()
        {
            var ghost = Object.FindFirstObjectByType<ShadowGhostWoman>(FindObjectsInactive.Include);
            if (!ghost) return "GHOST_NOT_FOUND";

            Vector3 frontSpot = ForestNightmareBuilder.SnapToGround(SacredWorldTreeBuilder.GhostSpot.x, SacredWorldTreeBuilder.GhostSpot.z);
            ghost.transform.SetPositionAndRotation(frontSpot, Quaternion.Euler(0f, 38.9f, 0f));

            Transform mRoot = ghost.modelRoot ? ghost.modelRoot : ghost.transform;
            if (ghost.modelRoot)
            {
                ghost.modelRoot.localPosition = Vector3.zero;
                ghost.modelRoot.localRotation = Quaternion.identity;
                ghost.modelRoot.localScale = Vector3.one * PlayerMatchedScale;
                EditorUtility.SetDirty(ghost.modelRoot);
            }

            // Reset skeleton to clean FBX rest pose BEFORE building skinned cloth bindposes
            int resetBones = ResetBonesToPrefabRestPose(mRoot);

            string costumeStatus = KhmerGhostCostumeBuilder.BuildAndAttach(ghost);

            if (ghost.backRimLight)
            {
                ghost.backRimLight.transform.position = frontSpot + new Vector3(1.6f, 2.75f, 3.2f);
                ghost.backRimLight.color = new Color(0.54f, 0.72f, 0.88f);
                ghost.backRimLight.range = 16f;
                ghost.backRimLight.intensity = 1.45f;
                EditorUtility.SetDirty(ghost.backRimLight);
            }
            if (ghost.faceSilhouetteLight)
            {
                ghost.faceSilhouetteLight.intensity = 0f;
                ghost.faceSilhouetteLight.enabled = false;
                EditorUtility.SetDirty(ghost.faceSilhouetteLight);
            }

            ghost.concealFaceInChapterOne = true;

            var cry = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/WomanCrying.wav");
            if (cry) ghost.cryingClip = cry;
            var realCrack = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NeckCrack.wav");
            if (realCrack) ghost.neckCrackClip = realCrack;
            var scream = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/Scream.wav");
            if (scream) ghost.screamClip = scream;
            var climb = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/HorrorTensionClimb.wav");
            if (climb) ghost.tensionClimbClip = climb;

            ghost.CacheBones();
            EditorUtility.SetDirty(ghost);

            return $"KHMER_GHOST_REMODELED scale={PlayerMatchedScale:F3} resetBones={resetBones} {costumeStatus}";
        }

        static int ResetBonesToPrefabRestPose(Transform ghostModelRoot)
        {
            if (!ghostModelRoot) return 0;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (!prefab) return 0;

            var refBones = new Dictionary<string, Transform>();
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
    }
}
