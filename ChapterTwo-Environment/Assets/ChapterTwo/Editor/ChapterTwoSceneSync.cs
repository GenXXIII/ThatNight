using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterTwo.Editor
{
    /// <summary>
    /// Synchronizes UnderTheRoots.unity so every structure built by RootsDirector at runtime
    /// (Office doorways/portals/colonnade/desk photo, full Aunt's Khmer Stilt Homestead,
    /// Sedan trim/glass, Wooded hill road, Spirit House Save Shrine, grounded road props,
    /// solid roadside fence colliders, openable house boxes & closets with 6-ammo packs,
    /// welcome table removal, and Sacred Tree necklace glade) exists directly in Edit Mode
    /// with persisted Mesh & Material assets and zero runtime duplication.
    /// </summary>
    public static class ChapterTwoSceneSync
    {
        const string GenRoot = "Assets/ChapterTwo/Generated/SyncedScene";
        const string MatDir = GenRoot + "/Materials";
        const string MeshDir = GenRoot + "/Meshes";

        [MenuItem("THAT NIGHT/Chapter 2/Sync Scene To Match Game")]
        public static void SyncActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before syncing UnderTheRoots.unity.");

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.path.EndsWith("UnderTheRoots.unity", StringComparison.OrdinalIgnoreCase))
                scene = EditorSceneManager.OpenScene(InvestigationSet.Path, OpenSceneMode.Single);

            var director = UnityEngine.Object.FindFirstObjectByType<RootsDirector>(FindObjectsInactive.Include);
            if (!director)
                throw new InvalidOperationException("RootsDirector not found in UnderTheRoots.unity.");

            // Safety backup before modifying the scene
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string absScene = Path.Combine(projectRoot, scene.path);
            string backupDir = Path.Combine(projectRoot, "Logs");
            Directory.CreateDirectory(backupDir);
            string backupPath = Path.Combine(backupDir, "UnderTheRoots.before-sync.unity");
            if (File.Exists(absScene) && !File.Exists(backupPath))
                File.Copy(absScene, backupPath, overwrite: false);

            // Clean any temporary preview objects from older sessions
            var oldPreview = GameObject.Find("EditorPreview_AuntHouse");
            if (oldPreview) UnityEngine.Object.DestroyImmediate(oldPreview);

            EnsureFolders();

            // Generate / import all seamless realistic PBR textures & normal maps before syncing materials
            RealisticPBRTextureGenerator.EnsureAllTextures();

            // Run RootsDirector's exact single-source-of-truth structure builders + Realistic PBR upgrade in Edit Mode
            director.SyncSceneStructuresForEditor();

            // Persist every newly created in-memory Mesh and Material across EVERY scene root so nothing turns pink or vanishes
            var matCache = new Dictionary<Material, Material>();
            var meshCache = new Dictionary<Mesh, Mesh>();
            var roots = new List<Transform>();
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                if (!rootGo) continue;
                if (rootGo.name.Contains("Investigator") || rootGo.name.Contains("Sun and moon") || rootGo.name.Contains("CHAPTER II"))
                    continue;
                roots.Add(rootGo.transform);
            }
            var auntGo = GameObject.Find("05  |  Aunt's House (Svay Chrum)");

            int savedMats = 0, savedMeshes = 0;
            foreach (var r in roots)
                PersistAssetsUnder(r, matCache, meshCache, ref savedMats, ref savedMeshes);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Failed to save synced scene: " + scene.path);

            int pruned = PruneUnusedSyncedMaterials(roots);
            Debug.Log($"CHAPTER_TWO_SCENE_SYNC_OK mats={savedMats} pruned={pruned} meshes={savedMeshes} auntHouse={(auntGo != null)} spiritHouse={(director.yard && director.yard.Find("Cambodian Spirit House Save Shrine") != null)} woodedRoad={(director.yard && director.yard.Find("Wooded hill road") != null)}");
        }

        static int PruneUnusedSyncedMaterials(List<Transform> roots)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in roots)
            {
                if (!r) continue;
                foreach (var rend in r.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = rend.sharedMaterials;
                    if (ms == null) continue;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (!ms[i]) continue;
                        string p = AssetDatabase.GetAssetPath(ms[i]);
                        if (!string.IsNullOrEmpty(p)) used.Add(p.Replace('\\', '/'));
                    }
                }
            }
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string absMatDir = Path.Combine(projectRoot, MatDir);
            if (!Directory.Exists(absMatDir)) return 0;
            int pruned = 0;
            foreach (string file in Directory.GetFiles(absMatDir, "*.mat"))
            {
                string rel = (MatDir + "/" + Path.GetFileName(file)).Replace('\\', '/');
                if (!used.Contains(rel))
                {
                    if (AssetDatabase.DeleteAsset(rel)) pruned++;
                }
            }
            if (pruned > 0) AssetDatabase.SaveAssets();
            return pruned;
        }

        static void EnsureFolders()
        {
            string[] parts = { "Assets/ChapterTwo/Generated", GenRoot, MatDir, MeshDir };
            foreach (string p in parts)
            {
                if (AssetDatabase.IsValidFolder(p)) continue;
                string parent = Path.GetDirectoryName(p).Replace('\\', '/');
                string leaf = Path.GetFileName(p);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }

        static string Sanitize(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-')) chars[i] = '_';
            }
            string s = new string(chars).Trim('_');
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        static void PersistAssetsUnder(
            Transform root,
            Dictionary<Material, Material> matCache,
            Dictionary<Mesh, Mesh> meshCache,
            ref int savedMats,
            ref int savedMeshes)
        {
            if (!root) return;

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (!mesh || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh))) continue;
                if (!meshCache.TryGetValue(mesh, out var persisted))
                {
                    string safe = Sanitize(mesh.name, "Mesh");
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{MeshDir}/{safe}_{savedMeshes:000}.asset");
                    AssetDatabase.CreateAsset(mesh, path);
                    persisted = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    meshCache[mesh] = persisted;
                    savedMeshes++;
                }
                mf.sharedMesh = persisted;
            }

            foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true))
            {
                var mesh = mc.sharedMesh;
                if (!mesh || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh))) continue;
                if (!meshCache.TryGetValue(mesh, out var persisted))
                {
                    string safe = Sanitize(mesh.name, "ColliderMesh");
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{MeshDir}/{safe}_{savedMeshes:000}.asset");
                    AssetDatabase.CreateAsset(mesh, path);
                    persisted = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    meshCache[mesh] = persisted;
                    savedMeshes++;
                }
                mc.sharedMesh = persisted;
            }

            foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (!mat || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat))) continue;
                    if (!matCache.TryGetValue(mat, out var persisted))
                    {
                        string safe = Sanitize(mat.name, "SyncedMat");
                        string path = AssetDatabase.GenerateUniqueAssetPath($"{MatDir}/{safe}_{savedMats:000}.mat");
                        AssetDatabase.CreateAsset(mat, path);
                        persisted = AssetDatabase.LoadAssetAtPath<Material>(path);
                        matCache[mat] = persisted;
                        savedMats++;
                    }
                    mats[i] = persisted;
                    changed = true;
                }
                if (changed) rend.sharedMaterials = mats;
            }
        }
    }
}
