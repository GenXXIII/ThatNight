using System;
using System.Collections.Generic;
using System.IO;
using ThatNight.ChapterOne;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterTwo.Editor
{
    /// <summary>
    /// Synchronizes UnderTheRoots.unity so every structure built by RootsDirector at runtime
    /// (Office, Aunt's realistic Khmer Homestead & terrain/road/mountain ridges/palms/bushes/grass,
    /// Sedan, Wooded hill road, Spirit House Save Shrine, Wedding & Forest Image-1 soil/grass/boulders,
    /// Wedding-style rough tree bark across all zones, solid fence colliders, and Sacred Tree glade)
    /// exists directly in Edit Mode 1:1 with persisted Mesh & Material assets and zero runtime duplication.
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

            var oldPreview = GameObject.Find("EditorPreview_AuntHouse");
            if (oldPreview) UnityEngine.Object.DestroyImmediate(oldPreview);

            EnsureFolders();

            // 1. Generate / import all seamless realistic PBR & alpha-cutout textures + normal maps
            RealisticPBRTextureGenerator.EnsureAllTextures();
            EnsureCarNormalMapsImported();

            // 2. Remodel shared nature meshes & materials IN-PLACE on disk so EVERY scene/prefab GUID updates automatically!
            UpgradeSharedNatureAssetsOnDisk(director);

            // 3. Run RootsDirector's single-source-of-truth builders + Realistic PBR upgrade in Edit Mode
            director.SyncSceneStructuresForEditor();

            // 3b. Upgrade Opharn's Office & HQ framed pictures (real Angkor Wat sunrise, 2010 Svay Chrum family photo,
            //     and 4 authentic Cambodian documentary photographs across Opharn's Evidence Board — 1 shared material!)
            UpgradeOfficePictures(scene);

            // 4. Unify ALL normal trees across the entire scene onto the ONE shared RealisticJungleTree mesh
            //    + ONE shared Forest trunk bark.mat + ONE shared Mango leaves.mat (eliminating ~500 duplicate mats!)
            int unifiedTrees = UnifyAllSceneTrees(scene);

            // 5. Bake 60 FPS scene optimizations directly into UnderTheRoots.unity (strip clutter shadow casters,
            //    disable rogue SpotLight shadows, enable GPU instancing on every shared material!)
            int optRenderers = OptimizeSceneFor60Fps(scene);

            // 5b. Bake 1:1 world-accurate top-down map visuals (Svay Chrum Village & Sacred Tree Forest)
            //     for the 50%-black 10m fog-of-war exploration map overlay!
            BakeTopDownMaps(scene, director);

            // 6. Persist every newly created in-memory Mesh and Material (including Instanced Fields & Grass Grid!)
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

            int prunedMats = PruneUnusedSyncedMaterials(roots);
            int prunedMeshes = PruneUnusedSyncedMeshes(roots);
            Debug.Log($"CHAPTER_TWO_SCENE_SYNC_OK mats={savedMats} prunedMats={prunedMats} meshes={savedMeshes} prunedMeshes={prunedMeshes} unifiedTrees={unifiedTrees} optRenderers={optRenderers} auntHouse={(auntGo != null)} spiritHouse={(director.yard && director.yard.Find("Cambodian Spirit House Save Shrine") != null)} woodedRoad={(director.yard && director.yard.Find("Wooded hill road") != null)}");
        }

        static int OptimizeSceneFor60Fps(Scene scene)
        {
            int changed = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                if (!rootGo) continue;
                bool isStringLights = rootGo.name.Contains("strings of lights");
                bool isSedan = rootGo.name.Contains("Roadside sedan");
                bool isFamilyHome = rootGo.name.Contains("Family home");

                // Disable realtime shadows on all non-directional, non-flashlight lights (eliminates rogue SpotLight shadow passes!)
                foreach (var lt in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (!lt || lt.type == LightType.Directional) continue;
                    if (lt.name.Contains("Flashlight")) continue;
                    if (lt.shadows != LightShadows.None)
                    {
                        lt.shadows = LightShadows.None;
                        EditorUtility.SetDirty(lt);
                        changed++;
                    }
                }

                // Strip shadow casting & reflection probes on small clutter, foliage, wires, bulbs & string lights!
                bool isHqRoot = rootGo.name.Contains("Phnom Penh");
                foreach (var mr in rootGo.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr) continue;
                    bool mrDirty = false;
                    if (mr.reflectionProbeUsage != UnityEngine.Rendering.ReflectionProbeUsage.Off)
                    {
                        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                        mrDirty = true;
                    }
                    if (mr.lightProbeUsage != UnityEngine.Rendering.LightProbeUsage.Off)
                    {
                        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                        mrDirty = true;
                    }

                    var ms = mr.sharedMaterials;
                    if (ms != null)
                    {
                        for (int i = 0; i < ms.Length; i++)
                            if (ms[i] && !ms[i].enableInstancing)
                                ms[i].enableInstancing = true;
                    }

                    if (mr.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                    {
                        string n = mr.name.ToLowerInvariant();
                        bool disableShadow = isStringLights || isSedan || isFamilyHome
                            || mr.bounds.size.sqrMagnitude < 4.5f
                            || n.Contains("leaf") || n.Contains("foliage") || n.Contains("fern")
                            || n.Contains("shrub") || n.Contains("bush") || n.Contains("bulb")
                            || n.Contains("wire") || n.Contains("cable") || n.Contains("cord")
                            || n.Contains("glass") || n.Contains("pane") || n.Contains("chair")
                            || n.Contains("desk") || n.Contains("paper") || n.Contains("lamp")
                            || n.Contains("curtain") || n.Contains("frame") || n.Contains("fence")
                            || n.Contains("rail") || n.Contains("garland") || n.Contains("litter")
                            || n.Contains("deadwood") || n.Contains("moss") || n.Contains("tree")
                            || (isHqRoot && (n.Contains("slat") || n.Contains("mullion") || n.Contains("floorboard")
                                || n.Contains("binder") || n.Contains("volume") || n.Contains("picket")
                                || n.Contains("skirting") || n.Contains("blind") || n.Contains("ceiling")
                                || n.Contains("sill") || n.Contains("trim") || n.Contains("step")
                                || n.Contains("plinth") || n.Contains("canopy") || n.Contains("louver")
                                || n.Contains("pipe") || n.Contains("negative") || n.Contains("page")
                                || n.Contains("led") || n.Contains("rug") || n.Contains("mat")
                                || n.Contains("window") || n.Contains("curb") || n.Contains("tile")));
                        if (disableShadow)
                        {
                            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            mrDirty = true;
                        }
                    }

                    if (mrDirty)
                    {
                        EditorUtility.SetDirty(mr);
                        changed++;
                    }
                }
            }
            return changed;
        }

        static Mesh BuildFrontPhotoQuadMesh(string name, float u0, float v0, float u1, float v1)
        {
            var mesh = new Mesh { name = name };
            // Front face looks toward -Z (matching Unity PrimitiveType.Quad inside the 180-deg Evidence Board!)
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            });
            mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetUVs(0, new[]
            {
                new Vector2(u0, v0),
                new Vector2(u1, v0),
                new Vector2(u1, v1),
                new Vector2(u0, v1)
            });
            mesh.SetTriangles(new[] { 0, 3, 2, 0, 2, 1 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void UpgradeOfficePictures(Scene scene)
        {
            const string texRoot = "Assets/ChapterTwo/Resources/ChapterTwo/Textures/";
            var angkorTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texRoot + "Art_AngkorWatHallway.png");
            var fam2010Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texRoot + "Photo_FamilySvayChrum2010.png");
            var evTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texRoot + "Office_EvidencePhotos.png");

            // 1. Clean crisp gallery finish on Art_AngkorWatHallway.mat (Opharn's Office, Director's Office & Lounge)
            var angkorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterTwo/Materials/Roots/Art_AngkorWatHallway.mat");
            if (angkorMat && angkorTex)
            {
                angkorMat.shader = Shader.Find("Standard");
                angkorMat.color = Color.white;
                angkorMat.mainTexture = angkorTex;
                angkorMat.SetFloat("_Glossiness", 0.14f);
                angkorMat.SetFloat("_Metallic", 0f);
                if (angkorMat.HasProperty("_BumpMap")) angkorMat.SetTexture("_BumpMap", null);
                angkorMat.DisableKeyword("_NORMALMAP");
                angkorMat.EnableKeyword("_EMISSION");
                angkorMat.SetTexture("_EmissionMap", angkorTex);
                angkorMat.SetColor("_EmissionColor", Color.white * 0.22f);
                angkorMat.enableInstancing = true;
                EditorUtility.SetDirty(angkorMat);
            }

            // 2. Persisted smooth photographic material for Opharn's 2010 Svay Chrum desk photograph
            Material famMat = null;
            if (fam2010Tex)
            {
                const string famMatPath = "Assets/ChapterTwo/Materials/Roots/FamilyPhoto_SvayChrum2010.mat";
                famMat = AssetDatabase.LoadAssetAtPath<Material>(famMatPath);
                if (!famMat)
                {
                    famMat = new Material(Shader.Find("Standard")) { name = "FamilyPhoto_SvayChrum2010" };
                    AssetDatabase.CreateAsset(famMat, famMatPath);
                }
                famMat.shader = Shader.Find("Standard");
                famMat.color = Color.white;
                famMat.mainTexture = fam2010Tex;
                famMat.SetFloat("_Glossiness", 0.34f);
                famMat.SetFloat("_Metallic", 0f);
                if (famMat.HasProperty("_BumpMap")) famMat.SetTexture("_BumpMap", null);
                famMat.DisableKeyword("_NORMALMAP");
                famMat.EnableKeyword("_EMISSION");
                famMat.SetTexture("_EmissionMap", fam2010Tex);
                famMat.SetColor("_EmissionColor", Color.white * 0.42f);
                famMat.enableInstancing = true;
                EditorUtility.SetDirty(famMat);
            }

            // 3. Single shared material + 4 crisp UV-quadrant quad meshes for Opharn's Evidence Board photos (ZERO extra draw calls!)
            Material evMat = null;
            Mesh[] evQuads = null;
            if (evTex)
            {
                const string evMatPath = "Assets/ChapterTwo/Materials/Roots/Office_EvidencePhotos.mat";
                evMat = AssetDatabase.LoadAssetAtPath<Material>(evMatPath);
                if (!evMat)
                {
                    evMat = new Material(Shader.Find("Standard")) { name = "Office_EvidencePhotos" };
                    AssetDatabase.CreateAsset(evMat, evMatPath);
                }
                evMat.shader = Shader.Find("Standard");
                evMat.color = Color.white;
                evMat.mainTexture = evTex;
                evMat.SetFloat("_Glossiness", 0.28f);
                evMat.SetFloat("_Metallic", 0f);
                if (evMat.HasProperty("_BumpMap")) evMat.SetTexture("_BumpMap", null);
                evMat.DisableKeyword("_NORMALMAP");
                evMat.EnableKeyword("_EMISSION");
                evMat.SetTexture("_EmissionMap", evTex);
                evMat.SetColor("_EmissionColor", Color.white * 0.24f);
                evMat.enableInstancing = true;
                EditorUtility.SetDirty(evMat);

                // Quadrant UVs (with 1.5% inner trim so no adjacent quadrant edge ever bleeds through!)
                var rects = new[]
                {
                    new Rect(0.015f, 0.515f, 0.470f, 0.470f), // Top-left: misty red-dirt forest road
                    new Rect(0.515f, 0.515f, 0.470f, 0.470f), // Top-right: Cambodian wooden stilt house at dusk
                    new Rect(0.015f, 0.015f, 0.470f, 0.470f), // Bottom-left: colossal ancient banyan tree roots
                    new Rect(0.515f, 0.015f, 0.470f, 0.470f)  // Bottom-right: abandoned one-leg Khmer spirit house
                };
                evQuads = new Mesh[4];
                for (int q = 0; q < 4; q++)
                {
                    string qName = "OfficeEvidencePhotoQuad_" + q;
                    string qPath = MeshDir + "/" + qName + ".asset";
                    var fresh = BuildFrontPhotoQuadMesh(qName, rects[q].xMin, rects[q].yMin, rects[q].xMax, rects[q].yMax);
                    UpdateMeshAsset(qPath, fresh, qName);
                    evQuads[q] = AssetDatabase.LoadAssetAtPath<Mesh>(qPath);
                }
            }

            // Apply across Phnom Penh HQ (Opharn's Office, Director's Office & Lounge)
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                if (!rootGo || !rootGo.name.Contains("Phnom Penh")) continue;
                int evIdx = 0;
                foreach (var tr in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (!tr) continue;
                    if (tr.name == "Print date")
                    {
                        var tm = tr.GetComponent<TextMesh>();
                        if (tm)
                        {
                            tm.text = "SVAY CHRUM   2010";
                            EditorUtility.SetDirty(tm);
                        }
                    }
                    else if (tr.name == "Family photograph" && famMat)
                    {
                        var mr = tr.GetComponent<MeshRenderer>();
                        if (mr)
                        {
                            mr.sharedMaterial = famMat;
                            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            EditorUtility.SetDirty(mr);
                        }
                    }
                    else if (tr.name == "Art_AngkorWatHallway" && angkorMat)
                    {
                        var mr = tr.GetComponent<MeshRenderer>();
                        if (mr)
                        {
                            mr.sharedMaterial = angkorMat;
                            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            EditorUtility.SetDirty(mr);
                        }
                    }
                    else if (tr.name == "Negative" && evMat && evQuads != null)
                    {
                        var mf = tr.GetComponent<MeshFilter>();
                        var mr = tr.GetComponent<MeshRenderer>();
                        if (mf && mr)
                        {
                            mf.sharedMesh = evQuads[evIdx % 4];
                            tr.localPosition = new Vector3(0f, 0.04f, -0.008f);
                            tr.localScale = new Vector3(0.295f, 0.275f, 1f);
                            mr.sharedMaterial = evMat;
                            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            EditorUtility.SetDirty(mf);
                            EditorUtility.SetDirty(mr);
                            evIdx++;
                        }
                    }
                }

                // 4. Add matching realistic framed documentary photographs to Senior Manager Executive Office
                //    (cleanly mirroring Opharn's Office photo wall quality with 1 shared material = 0 extra draw calls!)
                var dirOffice = rootGo.transform.Find("Senior Manager Executive Office");
                if (dirOffice && evMat && evQuads != null)
                {
                    var oldDirPhotos = dirOffice.Find("DirectorFramedCasePhotos");
                    if (oldDirPhotos) UnityEngine.Object.DestroyImmediate(oldDirPhotos.gameObject);

                    var frameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterTwo/Materials/Roots/Dark oak.mat");
                    if (!frameMat)
                    {
                        var artFrame = dirOffice.Find("Director art frame");
                        if (artFrame) frameMat = artFrame.GetComponent<Renderer>()?.sharedMaterial;
                    }
                    var gallery = new GameObject("DirectorFramedCasePhotos").transform;
                    gallery.SetParent(dirOffice, false);

                    // Pair of matching framed Phnom Penh / Svay Chrum documentary photographs flanking the South briefing board
                    // + framed desktop keepsake photo beside the Director's credenza (all sharing evMat!)
                    var spots = new[]
                    {
                        new { pos = new Vector3(3.45f, 2.02f, -12.18f), rot = new Vector3(0f, 180f, 0f), w = 0.72f, h = 0.56f, q = 0 },
                        new { pos = new Vector3(9.45f, 2.02f, -12.18f), rot = new Vector3(0f, 180f, 0f), w = 0.72f, h = 0.56f, q = 1 },
                        new { pos = new Vector3(11.18f, 1.15f, -7.75f), rot = new Vector3(-8f, 68f, 0f),  w = 0.28f, h = 0.22f, q = 3 }
                    };
                    for (int sp = 0; sp < spots.Length; sp++)
                    {
                        var s = spots[sp];
                        var grp = new GameObject("DirectorPhoto_" + sp).transform;
                        grp.SetParent(gallery, false);
                        grp.localPosition = s.pos;
                        grp.localEulerAngles = s.rot;

                        var backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        backing.name = "Frame";
                        UnityEngine.Object.DestroyImmediate(backing.GetComponent<Collider>());
                        backing.transform.SetParent(grp, false);
                        backing.transform.localPosition = new Vector3(0f, 0f, 0.018f);
                        backing.transform.localScale = new Vector3(s.w + 0.06f, s.h + 0.06f, 0.032f);
                        var bmr = backing.GetComponent<MeshRenderer>();
                        if (frameMat) bmr.sharedMaterial = frameMat;
                        bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        bmr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                        bmr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

                        var quad = new GameObject("PhotoPrint");
                        quad.transform.SetParent(grp, false);
                        quad.transform.localPosition = new Vector3(0f, 0f, -0.002f);
                        quad.transform.localScale = new Vector3(s.w, s.h, 1f);
                        quad.AddComponent<MeshFilter>().sharedMesh = evQuads[s.q];
                        var qmr = quad.AddComponent<MeshRenderer>();
                        qmr.sharedMaterial = evMat;
                        qmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        qmr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                        qmr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    }
                }
            }
        }

        static void EnsureCarNormalMapsImported()
        {
            string[] normals =
            {
                "Assets/ChapterTwo/Resources/ChapterTwo/RealisticPBR/RealCarPaint_Normal.png",
                "Assets/ChapterTwo/Resources/ChapterTwo/RealisticPBR/RealCarLens_Normal.png",
                "Assets/ChapterTwo/Resources/ChapterTwo/RealisticPBR/RealCarTire_Normal.png"
            };
            foreach (string p in normals)
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.mipmapEnabled = true;
                    imp.SaveAndReimport();
                }
            }
        }

        static int UnifyAllSceneTrees(Scene scene)
        {
            var sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ChapterOne/Forest/Meshes/RealisticJungleTree.asset");
            var sharedBark = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/Forest trunk bark.mat");
            var sharedLeaf = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/Mango leaves.mat");
            if (!sharedMesh || !sharedBark || !sharedLeaf) return 0;

            sharedBark.enableInstancing = true;
            sharedLeaf.enableInstancing = true;

            int count = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                if (!rootGo) continue;
                foreach (var mf in rootGo.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!mf || !mf.sharedMesh) continue;
                    string mn = mf.sharedMesh.name;
                    if (mn == "RealisticJungleTree" || mn.StartsWith("KhmerSugarPalm"))
                    {
                        if (mf.sharedMesh != sharedMesh) mf.sharedMesh = sharedMesh;
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr)
                        {
                            var ms = mr.sharedMaterials;
                            if (ms == null || ms.Length != 2 || ms[0] != sharedBark || ms[1] != sharedLeaf)
                            {
                                mr.sharedMaterials = new[] { sharedBark, sharedLeaf };
                                count++;
                            }
                        }
                    }
                }
                foreach (var ift in rootGo.GetComponentsInChildren<InstancedForestTrees>(true))
                {
                    if (!ift) continue;
                    if (ift.treeMesh != sharedMesh || ift.barkMaterial != sharedBark || ift.leafMaterial != sharedLeaf)
                    {
                        ift.treeMesh = sharedMesh;
                        ift.barkMaterial = sharedBark;
                        ift.leafMaterial = sharedLeaf;
                        EditorUtility.SetDirty(ift);
                        count++;
                    }
                }
                foreach (var field in rootGo.GetComponentsInChildren<ChapterTwoInstancedMeshField>(true))
                {
                    if (!field || !field.mesh) continue;
                    if (field.mesh.name == "RealisticJungleTree")
                    {
                        field.mesh = sharedMesh;
                        field.materials = new[] { sharedBark, sharedLeaf };
                        EditorUtility.SetDirty(field);
                        count++;
                    }
                }
            }
            return count;
        }

        static void UpdateMeshAsset(string assetPath, Mesh fresh, string meshName)
        {
            fresh.name = meshName;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing)
            {
                existing.Clear(false);
                existing.indexFormat = fresh.indexFormat;
                existing.SetVertices(fresh.vertices);
                if (fresh.normals != null && fresh.normals.Length == fresh.vertexCount) existing.SetNormals(fresh.normals);
                if (fresh.tangents != null && fresh.tangents.Length == fresh.vertexCount) existing.SetTangents(fresh.tangents);
                if (fresh.uv != null && fresh.uv.Length == fresh.vertexCount) existing.SetUVs(0, fresh.uv);
                if (fresh.colors != null && fresh.colors.Length == fresh.vertexCount) existing.SetColors(fresh.colors);
                existing.subMeshCount = fresh.subMeshCount;
                for (int sm = 0; sm < fresh.subMeshCount; sm++)
                    existing.SetTriangles(fresh.GetTriangles(sm), sm);
                existing.RecalculateBounds();
                existing.UploadMeshData(false);
                existing.name = meshName;
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(fresh);
            }
            else
            {
                string dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(dir))
                    Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(Application.dataPath), dir));
                AssetDatabase.CreateAsset(fresh, assetPath);
                EditorUtility.SetDirty(fresh);
            }
        }

        static void UpgradeSharedNatureAssetsOnDisk(RootsDirector director)
        {
            // A. Persist ONE single shared Square 20cm Wild Grass Patch mesh & static material across the entire game!
            UpdateMeshAsset("Assets/ChapterTwo/Meshes/RealisticWildGrassPatch.asset",
                ChapterTwoRealisticNature.BuildGrassTuftMesh(), "RealisticWildGrassPatch");
            {
                const string grassMatPath = "Assets/ChapterTwo/Materials/RealisticWildGrass.mat";
                var freshGrassMat = ChapterTwoRealisticNature.CreateGrassTuftMaterial();
                var existingGrassMat = AssetDatabase.LoadAssetAtPath<Material>(grassMatPath);
                if (existingGrassMat)
                {
                    EditorUtility.CopySerialized(freshGrassMat, existingGrassMat);
                    existingGrassMat.name = "RealisticWildGrass";
                    existingGrassMat.enableInstancing = true;
                    EditorUtility.SetDirty(existingGrassMat);
                    UnityEngine.Object.DestroyImmediate(freshGrassMat);
                }
                else
                {
                    string dir = Path.GetDirectoryName(grassMatPath).Replace('\\', '/');
                    if (!AssetDatabase.IsValidFolder(dir))
                        Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(Application.dataPath), dir));
                    AssetDatabase.CreateAsset(freshGrassMat, grassMatPath);
                    EditorUtility.SetDirty(freshGrassMat);
                }
            }

            // B. Remodel TropicalShrub.asset & LushFernAndGrass.asset (matching asset filenames so zero Unity warnings!)
            UpdateMeshAsset("Assets/ChapterOne/Forest/Meshes/TropicalShrub.asset",
                ChapterTwoRealisticNature.BuildTropicalBushMesh(lushFernStyle: false), "TropicalShrub");
            UpdateMeshAsset("Assets/ChapterOne/Forest/Meshes/LushFernAndGrass.asset",
                ChapterTwoRealisticNature.BuildTropicalBushMesh(lushFernStyle: true), "LushFernAndGrass");

            // C. Upgrade shared Ground / Soil materials across Forest, Wedding & Hill Road (ZERO smooth green spots!)
            foreach (string matPath in new[] {
                "Assets/ChapterOne/Materials/Packed brown soil.mat",
                "Assets/ChapterOne/Materials/Garden earth.mat" })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat)
                {
                    ChapterTwoRealisticNature.ConfigureGroundMaterial(mat, isMountainRidge: false);
                    EditorUtility.SetDirty(mat);
                }
            }

            // D. Upgrade shared Tropical Shrub & Forest Fern materials (zero wind animation!)
            var shrubMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/Tropical understory shrub.mat");
            if (shrubMat)
            {
                ChapterTwoRealisticNature.ConfigureCutoutFoliageMaterial(
                    shrubMat, "RealisticTropicalBush_Color", "RealisticTropicalBush_Normal",
                    new Color(0.92f, 0.98f, 0.88f, 1f), 0f, 0.36f);
                EditorUtility.SetDirty(shrubMat);
            }
            var fernMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/Moonlit fern foliage.mat");
            if (fernMat)
            {
                ChapterTwoRealisticNature.ConfigureCutoutFoliageMaterial(
                    fernMat, "RealisticTropicalBush_Color", "RealisticTropicalBush_Normal",
                    new Color(0.94f, 1.00f, 0.90f, 1f), 0f, 0.36f);
                EditorUtility.SetDirty(fernMat);
            }

            // E. Upgrade Mossy forest stone to our photorealistic cliff rock PBR texture
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/Mossy forest stone.mat");
            if (stoneMat)
            {
                var rc = ChapterTwoRealisticNature.LoadPbrTex("RealisticCliffRock_Color");
                var rn = ChapterTwoRealisticNature.LoadPbrTex("RealisticCliffRock_Normal");
                if (rc) stoneMat.SetTexture("_MainTex", rc);
                if (rn && stoneMat.HasProperty("_BumpMap")) stoneMat.SetTexture("_BumpMap", rn);
                if (stoneMat.HasProperty("_BumpScale")) stoneMat.SetFloat("_BumpScale", 1.65f);
                stoneMat.color = new Color(0.76f, 0.80f, 0.74f, 1f);
                stoneMat.enableInstancing = true;
                EditorUtility.SetDirty(stoneMat);
            }

            // F. Configure ONE shared Tree Bark ('Forest trunk bark.mat'), ONE shared Tree Leaf ('Mango leaves.mat'),
            //    and properly scaled Colossal 20x Sacred World Tree bark ('SacredAncientBark.mat', _BarkTiling=0.12 -> deep rough bark!)
            var weddingBark = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/Forest trunk bark.mat");
            var bcTex = ChapterTwoRealisticNature.LoadPbrTex("RealisticTreeBark_Color");
            var bnTex = ChapterTwoRealisticNature.LoadPbrTex("RealisticTreeBark_Normal");
            if (weddingBark)
            {
                if (bcTex) weddingBark.SetTexture("_MainTex", bcTex);
                if (bnTex && weddingBark.HasProperty("_BumpMap")) weddingBark.SetTexture("_BumpMap", bnTex);
                if (weddingBark.HasProperty("_BumpScale")) weddingBark.SetFloat("_BumpScale", 2.25f);
                if (weddingBark.HasProperty("_BarkTiling")) weddingBark.SetFloat("_BarkTiling", 1.0f);
                if (weddingBark.HasProperty("_MossAmount")) weddingBark.SetFloat("_MossAmount", 0.34f);
                weddingBark.color = new Color(0.88f, 0.85f, 0.78f, 1f);
                weddingBark.enableInstancing = true;
                EditorUtility.SetDirty(weddingBark);
            }
            var mangoLeaf = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/Mango leaves.mat");
            if (mangoLeaf)
            {
                var leafN = ChapterTwoRealisticNature.LoadPbrTex("OrganicFoliage_Normal");
                if (leafN && mangoLeaf.HasProperty("_BumpMap") && mangoLeaf.GetTexture("_BumpMap") == null)
                {
                    mangoLeaf.SetTexture("_BumpMap", leafN);
                    if (mangoLeaf.HasProperty("_BumpScale")) mangoLeaf.SetFloat("_BumpScale", 0.45f);
                    mangoLeaf.EnableKeyword("_NORMALMAP");
                }
                mangoLeaf.enableInstancing = true;
                EditorUtility.SetDirty(mangoLeaf);
            }
            var sacredBark = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Forest/Materials/SacredAncientBark.mat");
            if (sacredBark)
            {
                var fbShader = Shader.Find("ThatNight/ForestBark");
                if (fbShader) sacredBark.shader = fbShader;
                if (bcTex) sacredBark.SetTexture("_MainTex", bcTex);
                if (bnTex && sacredBark.HasProperty("_BumpMap")) sacredBark.SetTexture("_BumpMap", bnTex);
                if (sacredBark.HasProperty("_BumpScale")) sacredBark.SetFloat("_BumpScale", 2.65f);
                // 20x giant tree local coordinates span ~200m -> _BarkTiling=0.12 gives bold, crisp cracked bark (ZERO smooth skin!)
                if (sacredBark.HasProperty("_BarkTiling")) sacredBark.SetFloat("_BarkTiling", 0.12f);
                if (sacredBark.HasProperty("_MossAmount")) sacredBark.SetFloat("_MossAmount", 0.28f);
                sacredBark.color = new Color(0.84f, 0.80f, 0.72f, 1f);
                sacredBark.enableInstancing = true;
                EditorUtility.SetDirty(sacredBark);
            }
            if (director && director.road && weddingBark)
            {
                foreach (var mr in director.road.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var ms = mr.sharedMaterials;
                    if (ms == null) continue;
                    bool ch = false;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (ms[i] && ms[i].name.ToLowerInvariant().Contains("rough bark"))
                        {
                            ms[i] = weddingBark;
                            ch = true;
                        }
                    }
                    if (ch) mr.sharedMaterials = ms;
                }
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("THAT NIGHT/Chapter 2/Capture Environment Verification Shots")]
        public static void CaptureEnvironmentVerificationShots()
        {
            const string outDir = @"C:\Users\USER\.gemini\antigravity\brain\71d2ceab-1616-442e-87fb-fe076873e408\scratch";
            Directory.CreateDirectory(outDir);

            var director = UnityEngine.Object.FindFirstObjectByType<RootsDirector>(FindObjectsInactive.Include);
            var auntGo = GameObject.Find("05  |  Aunt's House (Svay Chrum)");
            var yardGo = director && director.yard ? director.yard.gameObject : GameObject.Find("03   |   Chapter One wedding and forest");
            var officeGo = director && director.office ? director.office.gameObject : null;
            var roadGo = director && director.road ? director.road.gameObject : null;

            bool prevAunt = auntGo && auntGo.activeSelf;
            bool prevYard = yardGo && yardGo.activeSelf;
            bool prevOffice = officeGo && officeGo.activeSelf;
            bool prevRoad = roadGo && roadGo.activeSelf;

            // Save lighting state so we leave the scene 100% untouched afterward
            var sun = director ? director.sun : null;
            float prevSunInt = sun ? sun.intensity : 1f;
            Color prevSunCol = sun ? sun.color : Color.white;
            Quaternion prevSunRot = sun ? sun.transform.rotation : Quaternion.identity;
            Color prevAmbSky = RenderSettings.ambientSkyColor;
            Color prevAmbEq = RenderSettings.ambientEquatorColor;
            Color prevAmbGnd = RenderSettings.ambientGroundColor;
            bool prevFog = RenderSettings.fog;
            float prevFogDen = RenderSettings.fogDensity;
            Color prevFogCol = RenderSettings.fogColor;

            var camGo = new GameObject("TempEnvVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 520f;
            cam.clearFlags = CameraClearFlags.Skybox;

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                // Clean natural daylight for clear visual inspection of ground, meshes, bark, foliage, roads, and hills!
                if (sun)
                {
                    sun.enabled = true;
                    sun.intensity = 1.12f;
                    sun.color = new Color(1f, 0.96f, 0.88f);
                    sun.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.80f);
                RenderSettings.ambientEquatorColor = new Color(0.50f, 0.48f, 0.43f);
                RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.24f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.76f, 0.81f, 0.84f);
                RenderSettings.fogDensity = 0.0022f;

                if (officeGo) officeGo.SetActive(false);
                if (roadGo) roadGo.SetActive(false);

                void Shoot(string filename, Vector3 pos, Vector3 lookAt, float fov = 55f)
                {
                    cam.fieldOfView = fov;
                    cam.transform.position = pos;
                    cam.transform.LookAt(lookAt);
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    tex.Apply(false, false);
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(outDir, filename), tex.EncodeToPNG());
                }

                // --- AUNT'S HOUSE & VILLAGE SHOTS (X = 2100) ---
                if (yardGo) yardGo.SetActive(false);
                if (auntGo) auntGo.SetActive(true);
                Vector3 vc = new Vector3(2100f, 0f, 0f);

                // 1. Aunt's House front close-up matching Image 4 (Wedding PBR wood/clay tiles/gable, real soil, 20cm grass!)
                Shoot("verify_01_aunt_front.png", vc + new Vector3(0.4f, 6.2f, -3.2f), vc + new Vector3(1.1f, 3.2f, 11.2f), 56f);
                // 2. Steep 45° close-up aimed right at a lush 20cm square grass carpet bed on brown soil (verify ZERO '+' crosses!)
                Shoot("verify_02_grass_closeup.png", vc + new Vector3(-12.5f, 2.5f, 5.0f), vc + new Vector3(-9.5f, 0.05f, 9.2f), 46f);
                // 3. Elevated wide view of Aunt's Village showing EVERY house (Aunt + 4 neighbors) with its own individual fence!
                Shoot("verify_03_aunt_village_fences.png", vc + new Vector3(0.0f, 36.0f, -38.0f), vc + new Vector3(1.0f, 0.5f, 4.0f), 64f);

                // --- WEDDING, SAVE PLACE, BIG TREE & HORROR FOREST SHOTS ---
                if (auntGo) auntGo.SetActive(false);
                if (yardGo) yardGo.SetActive(true);
                var detailCells = yardGo ? yardGo.GetComponentsInChildren<ForestDetailCell>(true) : Array.Empty<ForestDetailCell>();

                // 4. Crisp 3/4 architectural close-up of the remodeled ONE-LEG ABANDONED KHMER SAVE PLACE (NO smooth skin!)
                var shrineTr = yardGo ? yardGo.transform.Find("Cambodian Spirit House Save Shrine") : null;
                if (shrineTr)
                {
                    Vector3 shrineCam = shrineTr.position - shrineTr.right * 2.55f - shrineTr.forward * 1.15f + Vector3.up * 1.82f;
                    foreach (var c in detailCells) c.SetVisible(shrineCam);
                    Shoot("verify_04_save_place.png", shrineCam, shrineTr.position + Vector3.up * 1.44f, 50f);
                }

                // 5. Matching Image 2: mid-range low-angle view of Colossal 20x Sacred World Tree trunk, roots & forest behind!
                var bigTreeTr = yardGo ? yardGo.transform.Find("09 HORROR FOREST - endless deep jungle canopy/Colossal 20x Sacred World Tree") : null;
                Vector3 btPos = bigTreeTr ? bigTreeTr.position : new Vector3(-880f, 20.88f, 1020f);
                Vector3 btCam = btPos + new Vector3(-38f, 8.0f, -66f);
                btCam.y = SiteLayout.HillHeight(btCam.x, btCam.z) + 6.5f;
                foreach (var c in detailCells) c.SetVisible(btCam);
                Shoot("verify_05_big_tree_bark.png", btCam, btPos + Vector3.up * 32f, 58f);

                // 6. Matching Image 3: Deep Horror Forest floor among dense trees (verify crisp brown soil + plush 20cm grass everywhere!)
                Vector3 deepForestCam = new Vector3(-420f, SiteLayout.HillHeight(-420f, 480f) + 5.2f, 480f);
                foreach (var c in detailCells) c.SetVisible(deepForestCam);
                Shoot("verify_06_deep_forest_floor.png", deepForestCam, new Vector3(-436f, SiteLayout.HillHeight(-436f, 502f) + 0.4f, 502f), 58f);

                // 7. Sacred World Tree Glade floor & surrounding smooth 20cm wild grass carpet
                Vector3 glade = director && director.jewel ? director.jewel.position : new Vector3(-899f, 20.88f, 966.6f);
                Vector3 gladeCam = glade + new Vector3(11.5f, 3.2f, -13.5f);
                gladeCam.y = SiteLayout.HillHeight(gladeCam.x, gladeCam.z) + 2.8f;
                foreach (var c in detailCells) c.SetVisible(gladeCam);
                Shoot("verify_07_glade_forest.png", gladeCam, glade + Vector3.up * 1.0f, 58f);

                // 8. Unobstructed Wedding House (01 HOUSE) side-by-side reference & surrounding 20cm grass/soil
                Vector3 wedCam = new Vector3(-11.0f, 23.4f, 8.5f);
                foreach (var c in detailCells) c.SetVisible(wedCam);
                Shoot("verify_08_wedding_compare.png", wedCam, new Vector3(-2.5f, 23.8f, 22.0f), 56f);
            }
            finally
            {
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(camGo);

                if (auntGo) auntGo.SetActive(prevAunt);
                if (yardGo) yardGo.SetActive(prevYard);
                if (officeGo) officeGo.SetActive(prevOffice);
                if (roadGo) roadGo.SetActive(prevRoad);
                if (sun)
                {
                    sun.intensity = prevSunInt;
                    sun.color = prevSunCol;
                    sun.transform.rotation = prevSunRot;
                }
                RenderSettings.ambientSkyColor = prevAmbSky;
                RenderSettings.ambientEquatorColor = prevAmbEq;
                RenderSettings.ambientGroundColor = prevAmbGnd;
                RenderSettings.fog = prevFog;
                RenderSettings.fogDensity = prevFogDen;
                RenderSettings.fogColor = prevFogCol;
            }

            Debug.Log("CAPTURE_ENV_VERIFY_OK 8 shots written to " + outDir);
        }

        // Bakes 1:1 world-aligned orthographic top-down visuals of the real Unity scene
        // (Svay Chrum Village/Hill Road + Sacred Tree Forest) into Resources so the runtime
        // M-key map reveals the real map visual in a 10m radius around wherever the player walks!
        static void BakeTopDownMaps(Scene scene, RootsDirector director)
        {
            if (!director || !director.yard) return;
            const string texDir = "Assets/ChapterTwo/Resources/ChapterTwo/Textures";
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string absDir = Path.Combine(projectRoot, texDir);
            Directory.CreateDirectory(absDir);

            var yardGo = director.yard.gameObject;
            var sedanGo = director.sedan ? director.sedan.gameObject : null;
            var officeGo = director.office ? director.office.gameObject : null;
            var roadGo = director.road ? director.road.gameObject : null;
            var auntGo = GameObject.Find("05  |  Aunt's House (Svay Chrum)");

            bool prevYard = yardGo.activeSelf;
            bool prevSedan = sedanGo && sedanGo.activeSelf;
            bool prevOffice = officeGo && officeGo.activeSelf;
            bool prevRoad = roadGo && roadGo.activeSelf;
            bool prevAunt = auntGo && auntGo.activeSelf;

            var sun = director.sun;
            bool prevSunEn = sun && sun.enabled;
            float prevSunInt = sun ? sun.intensity : 1f;
            Color prevSunCol = sun ? sun.color : Color.white;
            Quaternion prevSunRot = sun ? sun.transform.rotation : Quaternion.identity;
            LightShadows prevSunSh = sun ? sun.shadows : LightShadows.Soft;
            Color prevAmbSky = RenderSettings.ambientSkyColor;
            Color prevAmbEq = RenderSettings.ambientEquatorColor;
            Color prevAmbGnd = RenderSettings.ambientGroundColor;
            Color prevAmbFlat = RenderSettings.ambientLight;
            var prevAmbMode = RenderSettings.ambientMode;
            bool prevFog = RenderSettings.fog;

            var instancedTrees = yardGo.GetComponentsInChildren<InstancedForestTrees>(true);
            var prevTreeDist = new float[instancedTrees.Length];
            for (int i = 0; i < instancedTrees.Length; i++)
            {
                prevTreeDist[i] = instancedTrees[i].editDrawDistance;
                instancedTrees[i].editDrawDistance = 1650f;
            }
            var detailCells = yardGo.GetComponentsInChildren<ForestDetailCell>(true);
            var allFields = UnityEngine.Object.FindObjectsByType<ChapterTwoInstancedMeshField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var allFieldsPrev = new bool[allFields.Length];
            for (int i = 0; i < allFields.Length; i++) allFieldsPrev[i] = allFields[i].enabled;
            var allGrids = UnityEngine.Object.FindObjectsByType<ChapterTwoProceduralGrassGrid>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var allGridsPrev = new bool[allGrids.Length];
            for (int i = 0; i < allGrids.Length; i++) allGridsPrev[i] = allGrids[i].enabled;

            var camGo = new GameObject("TempTopDownMapBaker");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 950f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);

            try
            {
                if (officeGo) officeGo.SetActive(false);
                if (roadGo) roadGo.SetActive(false);
                if (auntGo) auntGo.SetActive(false);
                yardGo.SetActive(true);
                if (sedanGo) sedanGo.SetActive(true);

                // Uniform shadow-free top-down lighting so silhouette masks capture crisp real shapes of houses, trees & Big Tree
                if (sun)
                {
                    sun.enabled = true;
                    sun.intensity = 1.10f;
                    sun.color = Color.white;
                    sun.transform.rotation = Quaternion.Euler(85f, -20f, 0f);
                    sun.shadows = LightShadows.None;
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.82f, 0.82f, 0.82f);
                RenderSettings.fog = false;

                var allInstTrees = UnityEngine.Object.FindObjectsByType<InstancedForestTrees>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var allInstPrev = new bool[allInstTrees.Length];
                for (int i = 0; i < allInstTrees.Length; i++) allInstPrev[i] = allInstTrees[i].enabled;

                for (int i = 0; i < allFields.Length; i++) allFields[i].enabled = false;
                for (int i = 0; i < allGrids.Length; i++) allGrids[i].enabled = false;

                // Partition scene MeshRenderers cleanly into:
                // - structRenderers: Houses, Wedding Marquee, Kitchen, Cattle Shelter, Spirit House, Parked Sedan
                // - treeRenderers: Static/batched Trees, Forest Canopies, and Colossal 20x Sacred World Tree
                // - otherRenderers: Terrain chunks, soil, ground, fences, rocks (hidden during silhouette passes -> clean flat 75%-black land!)
                var allSceneRenderers = new List<MeshRenderer>(2048);
                var allOrigEnabled = new List<bool>(2048);
                var structRenderers = new List<MeshRenderer>(512);
                var treeRenderers = new List<MeshRenderer>(512);

                void ClassifyUnder(Transform root, bool forceStructure)
                {
                    if (!root) return;
                    foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (!mr) continue;
                        allSceneRenderers.Add(mr);
                        allOrigEnabled.Add(mr.enabled);
                        if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;

                        if (forceStructure)
                        {
                            structRenderers.Add(mr);
                            continue;
                        }

                        // Walk ancestors to classify accurately into exact user layers:
                        // - structRenderers (80% black): Houses, Wedding Marquee, Kitchen, Cattle Shelter, Spirit House, Parked Sedan, AND Colossal Big Tree
                        // - treeRenderers (90% black): Normal Forest & Hillside Trees
                        // - ground/props: Hidden during silhouette passes -> clean 100% black open space
                        bool isStruct = false, isTree = false, isGroundOrProp = false;
                        for (Transform cur = mr.transform; cur != null && cur != yardGo.transform; cur = cur.parent)
                        {
                            string cn = cur.name.ToLowerInvariant();
                            if (cn.Contains("01 house") || cn.Contains("02 wedding") || cn.Contains("03 kitchen")
                                || cn.Contains("08 cattle") || cn.Contains("spirit house") || cn.Contains("rong preah")
                                || cn.Contains("roadside sedan") || cn.Contains("sacred world tree"))
                            {
                                isStruct = true;
                                break;
                            }
                            if (cn.Contains("wooded hill road") || cn.Contains("jungle tree") || cn.Contains("hill tree"))
                            {
                                isTree = true;
                                break;
                            }
                            if (cn.Contains("terrain region") || cn.Contains("fence") || cn.Contains("power line") || cn.Contains("police"))
                            {
                                isGroundOrProp = true;
                                break;
                            }
                        }

                        if (!isStruct && !isTree && !isGroundOrProp)
                        {
                            string mn = mr.name.ToLowerInvariant();
                            var mf = mr.GetComponent<MeshFilter>();
                            string meshN = (mf && mf.sharedMesh) ? mf.sharedMesh.name.ToLowerInvariant() : "";
                            if (mn.Contains("tree") || mn.Contains("mango") || mn.Contains("canopy") || mn.Contains("trunk")
                                || meshN.Contains("tree") || meshN.Contains("palm"))
                            {
                                isTree = true;
                            }
                            else
                            {
                                var ms = mr.sharedMaterials;
                                if (ms != null)
                                {
                                    for (int k = 0; k < ms.Length; k++)
                                    {
                                        if (!ms[k]) continue;
                                        string mname = ms[k].name.ToLowerInvariant();
                                        if (mname.Contains("sacredancientbark"))
                                        {
                                            isStruct = true;
                                            break;
                                        }
                                        if (mname.Contains("mango") || mname.Contains("forest trunk bark"))
                                        {
                                            isTree = true;
                                            break;
                                        }
                                    }
                                }
                            }
                        }

                        if (isStruct) structRenderers.Add(mr);
                        else if (isTree) treeRenderers.Add(mr);
                    }
                }

                foreach (var c in detailCells) c.SetVisible(new Vector3(0f, 20f, 0f));
                ClassifyUnder(yardGo.transform, forceStructure: false);
                if (sedanGo) ClassifyUnder(sedanGo.transform, forceStructure: true);

                void CaptureStyledWholeMap(string fileName, int texW, int texH, float centerX, float centerZ, float halfHeight, float camY, bool includeRoad)
                {
                    var localRt = new RenderTexture(texW, texH, 24, RenderTextureFormat.ARGB32);
                    var treeTex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
                    var structTex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
                    var outTex = new Texture2D(texW, texH, TextureFormat.RGB24, false);
                    try
                    {
                        foreach (var c in detailCells) c.SetVisible(new Vector3(centerX, 20f, centerZ));
                        cam.targetTexture = localRt;
                        cam.aspect = (float)texW / texH;
                        cam.orthographicSize = halfHeight;
                        cam.transform.SetPositionAndRotation(new Vector3(centerX, camY, centerZ), Quaternion.Euler(90f, 0f, 0f));

                        // Disable every scene renderer first so each silhouette pass captures ONLY its exact layer against pure (0,0,0,0)
                        for (int i = 0; i < allSceneRenderers.Count; i++) if (allSceneRenderers[i]) allSceneRenderers[i].enabled = false;

                        // Pass 1: Forest, Trees & Colossal Big Tree ONLY
                        for (int i = 0; i < allInstTrees.Length; i++) allInstTrees[i].enabled = allInstPrev[i];
                        for (int i = 0; i < treeRenderers.Count; i++) if (treeRenderers[i]) treeRenderers[i].enabled = true;
                        cam.Render();
                        RenderTexture.active = localRt;
                        treeTex.ReadPixels(new Rect(0, 0, texW, texH), 0, 0);
                        RenderTexture.active = null;

                        // Pass 2: Houses, Wedding Marquee, Kitchen, Cattle Shelter, Spirit House & Parked Car ONLY
                        for (int i = 0; i < allInstTrees.Length; i++) allInstTrees[i].enabled = false;
                        for (int i = 0; i < treeRenderers.Count; i++) if (treeRenderers[i]) treeRenderers[i].enabled = false;
                        for (int i = 0; i < structRenderers.Count; i++) if (structRenderers[i]) structRenderers[i].enabled = true;
                        cam.Render();
                        RenderTexture.active = localRt;
                        structTex.ReadPixels(new Rect(0, 0, texW, texH), 0, 0);
                        RenderTexture.active = null;

                        var tPx = treeTex.GetPixels32();
                        var sPx = structTex.GetPixels32();
                        var dst = new Color32[texW * texH];
                        float halfW = halfHeight * ((float)texW / texH);

                        // Exact user-specified night-map monochrome palette (strict darkness %):
                        // - Open Space (not road): 95% black (5% brightness = rgb 13)
                        // - Forest / Normal Trees: 90% black (10% brightness = rgb 26)
                        // - Houses & Big Tree:     85% black (15% brightness = rgb 38)
                        // - Road:                  80% black (20% brightness = rgb 51)
                        const float spaceVal  = 0.05f; // 95% black
                        const float forestVal = 0.10f; // 90% black
                        const float houseVal  = 0.15f; // 85% black
                        const float roadVal   = 0.20f; // 80% black

                        for (int y = 0; y < texH; y++)
                        {
                            float wz = (centerZ - halfHeight) + (y / (float)(texH - 1)) * (halfHeight * 2f);
                            int row = y * texW;
                            for (int x = 0; x < texW; x++)
                            {
                                int i = row + x;
                                var sp = sPx[i];
                                var tp = tPx[i];
                                bool hasStruct = sp.a > 12 || (sp.r + sp.g + sp.b) > 16;
                                bool hasTree = tp.a > 12 || (tp.r + tp.g + tp.b) > 16;

                                float v = spaceVal;
                                if (hasTree) v = forestVal;

                                if (includeRoad)
                                {
                                    float wx = (centerX - halfW) + (x / (float)(texW - 1)) * (halfW * 2f);
                                    float roadDist = SiteLayout.DistanceToHillRoad(new Vector2(wx, wz));
                                    float roadFactor = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.0f, 4.1f, roadDist));
                                    if (roadFactor > 0.001f)
                                        v = Mathf.Lerp(v, roadVal, roadFactor);
                                }

                                // Houses, Wedding Marquee, Spirit House, Car & Giant Big Tree sit cleanly at 80% black
                                if (hasStruct) v = houseVal;

                                byte c = (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
                                dst[i] = new Color32(c, c, c, 255);
                            }
                        }

                        outTex.SetPixels32(dst);
                        outTex.Apply(false, false);
                        File.WriteAllBytes(Path.Combine(absDir, fileName), outTex.EncodeToPNG());
                    }
                    finally
                    {
                        for (int i = 0; i < allSceneRenderers.Count; i++) if (allSceneRenderers[i]) allSceneRenderers[i].enabled = allOrigEnabled[i];
                        for (int i = 0; i < allInstTrees.Length; i++) if (allInstTrees[i]) allInstTrees[i].enabled = allInstPrev[i];
                        cam.targetTexture = null;
                        UnityEngine.Object.DestroyImmediate(outTex);
                        UnityEngine.Object.DestroyImmediate(structTex);
                        UnityEngine.Object.DestroyImmediate(treeTex);
                        UnityEngine.Object.DestroyImmediate(localRt);
                    }
                }

                // Tight playable-only full-map bounds (ZERO blank out-of-map sides!) shared 1:1 with RootsDirector.Notebook.cs:
                // 1) Playable Svay Chrum Village + Hill Road + Wedding Compound: X [-72..+88] (160m), Z [-168..+56] (224m) -> 768x1075 (aspect 0.714)
                CaptureStyledWholeMap("Map_Village_TopDown.png", 768, 1075, 8f, -56f, 112f, 220f, includeRoad: true);
                // 2) Playable Sacred Tree Forest (Wedding Compound to Giant Big Tree): X [-1010..+50] (1060m), Z [-20..+1150] (1170m) -> 1024x1130 (aspect 0.906)
                CaptureStyledWholeMap("Map_Forest_TopDown.png", 1024, 1130, -480f, 565f, 585f, 540f, includeRoad: true);
            }
            finally
            {
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(camGo);

                for (int i = 0; i < instancedTrees.Length; i++)
                    instancedTrees[i].editDrawDistance = prevTreeDist[i];
                for (int i = 0; i < allFields.Length; i++) if (allFields[i]) allFields[i].enabled = allFieldsPrev[i];
                for (int i = 0; i < allGrids.Length; i++) if (allGrids[i]) allGrids[i].enabled = allGridsPrev[i];

                yardGo.SetActive(prevYard);
                if (sedanGo) sedanGo.SetActive(prevSedan);
                if (officeGo) officeGo.SetActive(prevOffice);
                if (roadGo) roadGo.SetActive(prevRoad);
                if (auntGo) auntGo.SetActive(prevAunt);
                if (sun)
                {
                    sun.enabled = prevSunEn;
                    sun.intensity = prevSunInt;
                    sun.color = prevSunCol;
                    sun.transform.rotation = prevSunRot;
                    sun.shadows = prevSunSh;
                }
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbFlat;
                RenderSettings.ambientSkyColor = prevAmbSky;
                RenderSettings.ambientEquatorColor = prevAmbEq;
                RenderSettings.ambientGroundColor = prevAmbGnd;
                RenderSettings.fog = prevFog;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string fn in new[] { "Map_Village_TopDown.png", "Map_Forest_TopDown.png" })
            {
                string assetPath = texDir + "/" + fn;
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.isReadable = true;
                    imp.mipmapEnabled = false;
                    imp.npotScale = TextureImporterNPOTScale.None;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.maxTextureSize = 2048;
                    imp.SaveAndReimport();
                }
            }
            Debug.Log("BAKE_TOPDOWN_MAPS_OK Map_Village_TopDown + Map_Forest_TopDown");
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
                foreach (var field in r.GetComponentsInChildren<ChapterTwoInstancedMeshField>(true))
                {
                    if (!field || field.materials == null) continue;
                    for (int i = 0; i < field.materials.Length; i++)
                    {
                        if (!field.materials[i]) continue;
                        string p = AssetDatabase.GetAssetPath(field.materials[i]);
                        if (!string.IsNullOrEmpty(p)) used.Add(p.Replace('\\', '/'));
                    }
                }
                foreach (var grid in r.GetComponentsInChildren<ChapterTwoProceduralGrassGrid>(true))
                {
                    if (!grid || !grid.grassMaterial) continue;
                    string p = AssetDatabase.GetAssetPath(grid.grassMaterial);
                    if (!string.IsNullOrEmpty(p)) used.Add(p.Replace('\\', '/'));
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

        static int PruneUnusedSyncedMeshes(List<Transform> roots)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void MarkMesh(Mesh m)
            {
                if (!m) return;
                string p = AssetDatabase.GetAssetPath(m);
                if (!string.IsNullOrEmpty(p)) used.Add(p.Replace('\\', '/'));
            }
            foreach (var r in roots)
            {
                if (!r) continue;
                foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true)) MarkMesh(mf.sharedMesh);
                foreach (var mc in r.GetComponentsInChildren<MeshCollider>(true)) MarkMesh(mc.sharedMesh);
                foreach (var field in r.GetComponentsInChildren<ChapterTwoInstancedMeshField>(true)) MarkMesh(field.mesh);
                foreach (var grid in r.GetComponentsInChildren<ChapterTwoProceduralGrassGrid>(true)) MarkMesh(grid.grassMesh);
            }
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string absMeshDir = Path.Combine(projectRoot, MeshDir);
            if (!Directory.Exists(absMeshDir)) return 0;
            int pruned = 0;
            foreach (string file in Directory.GetFiles(absMeshDir, "*.asset"))
            {
                string rel = (MeshDir + "/" + Path.GetFileName(file)).Replace('\\', '/');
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
            if (s.Length > 48) s = s.Substring(0, 48).TrimEnd('_');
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

            int localSavedMeshes = savedMeshes;
            int localSavedMats = savedMats;

            Mesh PersistMesh(Mesh mesh, string fallback)
            {
                if (!mesh || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh))) return mesh;
                if (!meshCache.TryGetValue(mesh, out var persisted))
                {
                    string safe = Sanitize(mesh.name, fallback);
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{MeshDir}/{safe}_{localSavedMeshes:000}.asset");
                    AssetDatabase.CreateAsset(mesh, path);
                    persisted = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    meshCache[mesh] = persisted;
                    localSavedMeshes++;
                }
                return persisted;
            }

            Material PersistMat(Material mat, string fallback)
            {
                if (!mat || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat))) return mat;
                if (!matCache.TryGetValue(mat, out var persisted))
                {
                    string safe = Sanitize(mat.name, fallback);
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{MatDir}/{safe}_{localSavedMats:000}.mat");
                    AssetDatabase.CreateAsset(mat, path);
                    persisted = AssetDatabase.LoadAssetAtPath<Material>(path);
                    matCache[mat] = persisted;
                    localSavedMats++;
                }
                return persisted;
            }

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var p = PersistMesh(mf.sharedMesh, "Mesh");
                if (p != mf.sharedMesh) mf.sharedMesh = p;
            }

            foreach (var mc in root.GetComponentsInChildren<MeshCollider>(true))
            {
                var p = PersistMesh(mc.sharedMesh, "ColliderMesh");
                if (p != mc.sharedMesh) mc.sharedMesh = p;
            }

            foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var p = PersistMat(mats[i], "SyncedMat");
                    if (p != mats[i]) { mats[i] = p; changed = true; }
                }
                if (changed) rend.sharedMaterials = mats;
            }

            foreach (var field in root.GetComponentsInChildren<ChapterTwoInstancedMeshField>(true))
            {
                if (!field) continue;
                var pm = PersistMesh(field.mesh, "InstancedMesh");
                if (pm != field.mesh) field.mesh = pm;
                if (field.materials != null)
                {
                    for (int i = 0; i < field.materials.Length; i++)
                    {
                        var p = PersistMat(field.materials[i], "InstancedMat");
                        if (p != field.materials[i]) field.materials[i] = p;
                    }
                }
                EditorUtility.SetDirty(field);
            }

            foreach (var grid in root.GetComponentsInChildren<ChapterTwoProceduralGrassGrid>(true))
            {
                if (!grid) continue;
                var pm = PersistMesh(grid.grassMesh, "ProceduralGrassMesh");
                if (pm != grid.grassMesh) grid.grassMesh = pm;
                var pmat = PersistMat(grid.grassMaterial, "ProceduralGrassMat");
                if (pmat != grid.grassMaterial) grid.grassMaterial = pmat;
                EditorUtility.SetDirty(grid);
            }

            savedMeshes = localSavedMeshes;
            savedMats = localSavedMats;
        }
    }
}
