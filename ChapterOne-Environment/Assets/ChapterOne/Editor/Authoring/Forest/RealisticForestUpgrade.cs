using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Upgrades the existing Horror Forest and Forest Nightmare trail toward a lush,
    /// Sons-of-the-Forest-style dark tropical woodland while keeping draw calls and
    /// GPU cost low for Intel UHD Graphics via GPU instancing.
    /// </summary>
    public static class RealisticForestUpgrade
    {
        const string MenuPath = "THAT NIGHT/Forest/Upgrade Forest to Realistic (Sons of the Forest Style)";
        const string LushRootName = "Realistic Forest Undergrowth & Details";
        const string AssetsRoot = "Assets/ChapterOne/Forest";

        [MenuItem(MenuPath)]
        public static string ApplyAndSave()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play before upgrading the forest.");

            string report = Apply();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log(report);
            return report;
        }

        public static string Apply()
        {
            var forestRoot = GameObject.Find("09 HORROR FOREST - ecology and exploration");
            if (!forestRoot)
                throw new InvalidOperationException("09 HORROR FOREST root was not found in the active scene.");

            Directory.CreateDirectory(AssetsRoot + "/Meshes");
            Directory.CreateDirectory(AssetsRoot + "/Materials");
            Directory.CreateDirectory(AssetsRoot + "/Textures");

            // 1. Upgrade forest PBR materials (vertical normal-mapped wet bark, mossy rocks, wet logs, dark leaf litter)
            UpgradeForestMaterials();

            // 2. Configure flashlights with clean native dual-angle smooth cone (reliable & bright on Intel UHD)
            int updatedFlashlights = ConfigureFlashlights();

            // 3. Attach lightweight ForestMistController to Main Camera (drifting ground mist + dust motes)
            var cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam && !cam.GetComponent<ForestMistController>())
            {
                var mist = cam.gameObject.AddComponent<ForestMistController>();
                mist.lighting = UnityEngine.Object.FindAnyObjectByType<EnvironmentLighting>();
                EditorUtility.SetDirty(cam.gameObject);
            }

            // 4. Build lush GPU-instanced prototypes (dense ferns+grass, tropical understory shrubs, saplings/branches)
            var prevState = Random.state;
            Random.InitState(20261128);
            int totalUndergrowth = 0, totalShrubs = 0, totalProps = 0;

            try
            {
                // Replace only our own upgrade container (never destroys original authored forest cells or colliders!)
                var oldLush = forestRoot.transform.Find(LushRootName);
                if (oldLush) UnityEngine.Object.DestroyImmediate(oldLush.gameObject);

                var lushRoot = new GameObject(LushRootName).transform;
                lushRoot.SetParent(forestRoot.transform, false);

                var fernMat = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Moonlit fern foliage.mat");
                var shrubMat = EnsureShrubMaterial();
                var barkMat = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Forest trunk bark.mat");
                var rockMat = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Mossy forest stone.mat");
                var logMat = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Wet fallen timber.mat");

                var fernMesh = BuildLushFernAndGrassPrototype();
                var shrubMesh = BuildTropicalUnderstoryShrubPrototype();
                var saplingMesh = BuildSlenderSaplingPrototype();

                // Populate dense, realistic multi-layered foliage along the ENTIRE Forest Nightmare trail
                // plus the Sacred Glade perimeter and primary exploration trail!
                var trail = ChapterOneDirector.ForestNightmareTrail;
                var trailPoints = SamplePolyline(trail, 8f);
                // Also include exploration trail from compound edge toward deep forest
                var exploreTrail = new Vector2[]
                {
                    new(-38, 52), new(-90, 90), new(-180, 180), new(-320, 300),
                    new(-500, 500), new(-700, 690), new(-860, 860), new(-866, 954)
                };
                trailPoints.AddRange(SamplePolyline(exploreTrail, 14f));

                // Group instanced placements into 64m spatial cells for fast culling on Intel UHD!
                var fernCells = new Dictionary<Vector2Int, List<Vector3>>();
                var shrubCells = new Dictionary<Vector2Int, List<Vector3>>();
                var saplingCells = new Dictionary<Vector2Int, List<Vector3>>();
                var detailWood = new Dictionary<Vector2Int, ForestMesh>();
                var detailRocks = new Dictionary<Vector2Int, ForestMesh>();

                Vector2 ghostPos = new(ChapterOneDirector.SacredTreeGhostPos.x, ChapterOneDirector.SacredTreeGhostPos.z);

                foreach (var tp in trailPoints)
                {
                    // Dense layered ferns & wild grass framing both sides of the winding trail (keep 3.6m clear walking center)
                    for (int i = 0; i < 24; i++)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float dist = Random.Range(3.4f, 26f);
                        float x = tp.x + Mathf.Cos(angle) * dist;
                        float z = tp.y + Mathf.Sin(angle) * dist;
                        if (ForestTerrainLayout.IsInsideWeddingOrHouseZone(x, z, 10f)) continue;
                        if (Vector2.Distance(new Vector2(x, z), ghostPos) < 5.5f) continue;
                        if (MinDistToPolyline(new Vector2(x, z), trail) < 3.0f) continue;

                        Vector3 p = SnapGround(x, z);
                        var key = CellKey(x, z);
                        GetOrAdd(fernCells, key).Add(p);
                        totalUndergrowth++;
                    }

                    // Broadleaf tropical understory bushes & wild ginger clumps
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float dist = Random.Range(4.8f, 28f);
                        float x = tp.x + Mathf.Cos(angle) * dist;
                        float z = tp.y + Mathf.Sin(angle) * dist;
                        if (ForestTerrainLayout.IsInsideWeddingOrHouseZone(x, z, 10f)) continue;
                        if (Vector2.Distance(new Vector2(x, z), ghostPos) < 8.5f) continue;
                        if (MinDistToPolyline(new Vector2(x, z), trail) < 4.2f) continue;

                        Vector3 p = SnapGround(x, z);
                        var key = CellKey(x, z);
                        GetOrAdd(shrubCells, key).Add(p);
                        totalShrubs++;
                    }

                    // Slender jungle saplings & hanging vine-like understory trees framing the corridor
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float dist = Random.Range(5.5f, 30f);
                        float x = tp.x + Mathf.Cos(angle) * dist;
                        float z = tp.y + Mathf.Sin(angle) * dist;
                        if (ForestTerrainLayout.IsInsideWeddingOrHouseZone(x, z, 12f)) continue;
                        if (Vector2.Distance(new Vector2(x, z), ghostPos) < 12f) continue;
                        if (MinDistToPolyline(new Vector2(x, z), trail) < 4.5f) continue;

                        Vector3 p = SnapGround(x, z);
                        var key = CellKey(x, z);
                        GetOrAdd(saplingCells, key).Add(p);
                        totalProps++;
                    }

                    // Occasional fallen mossy logs, dead branches, and mossy boulders near trail bends
                    if (Random.value < 0.55f)
                    {
                        float angle = Random.Range(0f, Mathf.PI * 2f);
                        float dist = Random.Range(4.8f, 20f);
                        float x = tp.x + Mathf.Cos(angle) * dist;
                        float z = tp.y + Mathf.Sin(angle) * dist;
                        if (!ForestTerrainLayout.IsInsideWeddingOrHouseZone(x, z, 12f) &&
                            Vector2.Distance(new Vector2(x, z), ghostPos) > 9f)
                        {
                            Vector3 p = SnapGround(x, z);
                            var key = CellKey(x, z);
                            if (Random.value < 0.55f)
                            {
                                float dirA = Random.Range(0f, Mathf.PI * 2f);
                                Vector3 end = SnapGround(x + Mathf.Sin(dirA) * Random.Range(2.8f, 5.2f), z + Mathf.Cos(dirA) * Random.Range(2.8f, 5.2f));
                                var wood = GetOrAddMesh(detailWood, key);
                                wood.Rod(p + Vector3.up * 0.16f, end + Vector3.up * 0.14f, 0.24f, 0.14f, new Color(0.68f, 0.76f, 0.62f), 7);
                                wood.Rod(Vector3.Lerp(p, end, 0.4f) + Vector3.up * 0.18f,
                                         Vector3.Lerp(p, end, 0.4f) + new Vector3(0.5f, 0.85f, 0.3f), 0.08f, 0.02f, Color.white, 5);
                                totalProps++;
                            }
                            else
                            {
                                var rocks = GetOrAddMesh(detailRocks, key);
                                Vector3 scale = new(Random.Range(0.55f, 1.45f), Random.Range(0.28f, 0.75f), Random.Range(0.65f, 1.55f));
                                rocks.Rock(p + Vector3.up * scale.y * 0.22f, scale, x * 0.13f + z * 0.07f);
                                totalProps++;
                            }
                        }
                    }
                }

                // Emit GPU-instanced ForestFoliageCells (fast on Intel UHD!)
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var kv in fernCells)
                        CreateInstancedCell(lushRoot, $"Lush Ferns [{kv.Key.x},{kv.Key.y}]", kv.Value, fernMesh, fernMat, 48f, 0.75f, 1.55f);
                    foreach (var kv in shrubCells)
                        CreateInstancedCell(lushRoot, $"Jungle Shrubs [{kv.Key.x},{kv.Key.y}]", kv.Value, shrubMesh, shrubMat, 56f, 0.85f, 1.65f);
                    foreach (var kv in saplingCells)
                        CreateInstancedCell(lushRoot, $"Understory Saplings [{kv.Key.x},{kv.Key.y}]", kv.Value, saplingMesh, barkMat, 75f, 0.80f, 1.45f);

                    foreach (var kv in detailWood)
                        CreateDetailCell(lushRoot, $"Trail Deadwood [{kv.Key.x},{kv.Key.y}]", kv.Key, kv.Value, logMat, false);
                    foreach (var kv in detailRocks)
                        CreateDetailCell(lushRoot, $"Trail Moss Rocks [{kv.Key.x},{kv.Key.y}]", kv.Key, kv.Value, rockMat, false);
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                // Also improve existing ForestFoliageCell meshes to use our denser upgraded fern+grass prototype!
                int upgradedOldCells = 0;
                foreach (var cell in forestRoot.GetComponentsInChildren<ForestFoliageCell>(true))
                {
                    if (cell.transform.IsChildOf(lushRoot)) continue;
                    if (cell.mesh != null && cell.mesh.name.Contains("fern", StringComparison.OrdinalIgnoreCase))
                    {
                        cell.mesh = fernMesh;
                        EditorUtility.SetDirty(cell);
                        upgradedOldCells++;
                    }
                }

                return $"REALISTIC_FOREST_UPGRADED undergrowth={totalUndergrowth} shrubs={totalShrubs} logsRocksSaplings={totalProps} upgradedOldFernCells={upgradedOldCells} flashlightsWithCookie={updatedFlashlights}";
            }
            finally
            {
                Random.state = prevState;
            }
        }

        static void UpgradeForestMaterials()
        {
            var woodColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_Color.jpg");
            var woodNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_NormalGL.jpg");
            var woodRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_Roughness.jpg");

            var groundColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground037/Ground037_1K-JPG_Color.jpg");
            var groundNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground037/Ground037_1K-JPG_NormalGL.jpg");
            var groundRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground037/Ground037_1K-JPG_Roughness.jpg");
            var groundAO = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground037/Ground037_1K-JPG_AmbientOcclusion.jpg");

            var litterColor = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground084/Ground084_1K-JPG_Color.jpg");
            var litterNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground084/Ground084_1K-JPG_NormalGL.jpg");
            var litterRough = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground084/Ground084_1K-JPG_Roughness.jpg");

            var bark = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Forest trunk bark.mat");
            if (bark)
            {
                bark.SetTexture("_MainTex", woodColor);
                if (bark.HasProperty("_BumpMap")) bark.SetTexture("_BumpMap", woodNormal);
                if (bark.HasProperty("_RoughnessMap")) bark.SetTexture("_RoughnessMap", woodRough);
                if (bark.HasProperty("_BumpScale")) bark.SetFloat("_BumpScale", 1.45f);
                if (bark.HasProperty("_MossAmount")) bark.SetFloat("_MossAmount", 0.50f);
                bark.color = new Color(0.62f, 0.58f, 0.49f, 1f);
                bark.enableInstancing = true;
                EditorUtility.SetDirty(bark);
            }

            var log = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Wet fallen timber.mat");
            if (log)
            {
                log.SetTexture("_MainTex", woodColor);
                if (log.HasProperty("_BumpMap")) log.SetTexture("_BumpMap", woodNormal);
                if (log.HasProperty("_RoughnessMap")) log.SetTexture("_RoughnessMap", woodRough);
                if (log.HasProperty("_BumpScale")) log.SetFloat("_BumpScale", 1.25f);
                if (log.HasProperty("_Glossiness")) log.SetFloat("_Glossiness", 0.34f);
                log.color = new Color(0.38f, 0.41f, 0.32f, 1f);
                log.enableInstancing = true;
                EditorUtility.SetDirty(log);
            }

            var rock = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Mossy forest stone.mat");
            if (rock)
            {
                rock.SetTexture("_MainTex", groundColor);
                if (rock.HasProperty("_BumpMap")) rock.SetTexture("_BumpMap", groundNormal);
                if (rock.HasProperty("_RoughnessMap")) rock.SetTexture("_RoughnessMap", groundRough);
                if (rock.HasProperty("_OcclusionMap")) rock.SetTexture("_OcclusionMap", groundAO);
                if (rock.HasProperty("_BumpScale")) rock.SetFloat("_BumpScale", 1.15f);
                if (rock.HasProperty("_Glossiness")) rock.SetFloat("_Glossiness", 0.28f);
                rock.color = new Color(0.42f, 0.47f, 0.39f, 1f);
                rock.enableInstancing = true;
                EditorUtility.SetDirty(rock);
            }

            var litter = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Forest leaf litter.mat");
            if (litter)
            {
                litter.SetTexture("_MainTex", litterColor);
                if (litter.HasProperty("_BumpMap")) litter.SetTexture("_BumpMap", litterNormal);
                if (litter.HasProperty("_RoughnessMap")) litter.SetTexture("_RoughnessMap", litterRough);
                if (litter.HasProperty("_Glossiness")) litter.SetFloat("_Glossiness", 0.22f);
                litter.color = new Color(0.30f, 0.26f, 0.18f, 1f);
                litter.enableInstancing = true;
                EditorUtility.SetDirty(litter);
            }

            var fern = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Moonlit fern foliage.mat");
            if (fern)
            {
                fern.color = new Color(0.34f, 0.50f, 0.28f, 1f);
                if (fern.HasProperty("_Wind")) fern.SetFloat("_Wind", 0.065f);
                fern.enableInstancing = true;
                EditorUtility.SetDirty(fern);
            }
        }

        static Material EnsureShrubMaterial()
        {
            string path = AssetsRoot + "/Materials/Tropical understory shrub.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("ThatNight/ForestFoliage"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = new Color(0.26f, 0.44f, 0.24f, 1f);
            if (mat.HasProperty("_Wind")) mat.SetFloat("_Wind", 0.045f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D EnsureMistyFlashlightCookie()
        {
            string path = AssetsRoot + "/Textures/FlashlightMistCookie.png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Organic misty cloud breakup feathers the outer beam so it NEVER looks like a hard white circle!
                    float n1 = Mathf.PerlinNoise(x * 0.032f + 4.7f, y * 0.032f + 9.2f);
                    float n2 = Mathf.PerlinNoise(x * 0.075f + 16.3f, y * 0.075f + 2.1f);
                    float mist = Mathf.Lerp(0.72f, 1.08f, n1 * 0.7f + n2 * 0.3f);

                    // Single continuous mist falloff with subtle organic cloud breakup (zero rings/banding!)
                    float falloff = Mathf.Pow(Mathf.Clamp01(1f - r / 0.96f), 2.5f);
                    float alpha = Mathf.Clamp01(falloff * mist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Cookie;
                ti.textureShape = TextureImporterShape.Texture2D;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static int ConfigureFlashlights()
        {
            string oldCookiePath = AssetsRoot + "/Textures/FlashlightCookie.png";
            if (File.Exists(oldCookiePath)) AssetDatabase.DeleteAsset(oldCookiePath);
            var mistyCookie = EnsureMistyFlashlightCookie();

            int count = 0;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.type != LightType.Spot) continue;
                string n = l.gameObject.name.ToLowerInvariant();
                if (n.Contains("flash") || n.Contains("beam"))
                {
                    l.cookie = mistyCookie;
                    l.spotAngle = 76f;
                    l.innerSpotAngle = 22f;
                    l.range = Mathf.Max(l.range, 40f);
                    l.intensity = 5.4f;
                    l.color = new Color(0.92f, 0.95f, 0.90f);
                    EditorUtility.SetDirty(l);
                    count++;
                }
            }
            return count;
        }

        static Mesh BuildLushFernAndGrassPrototype()
        {
            var m = new ForestMesh();
            // 7 arching sword-fern fronds with realistic leaflets
            for (int f = 0; f < 7; f++)
            {
                float a = f * (Mathf.PI * 2f / 7f) + Random.Range(-0.22f, 0.22f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = Vector3.Cross(dir, Vector3.up);
                float len = Random.Range(0.95f, 1.55f);
                float arch = Random.Range(0.55f, 0.90f);
                for (int l = 1; l <= 6; l++)
                {
                    float t = l / 7f;
                    var stem = dir * (t * len) + Vector3.up * (Mathf.Sin(t * 2.4f) * arch + 0.05f);
                    float w = Mathf.Sin(t * Mathf.PI) * len * 0.28f;
                    var tint = Color.Lerp(new Color(0.52f, 0.66f, 0.45f), new Color(1.05f, 1.12f, 0.84f), t);
                    m.Leaf(stem, stem + side * w + dir * 0.14f, dir * 0.075f, tint);
                    m.Leaf(stem, stem - side * w + dir * 0.14f, dir * 0.075f, tint);
                }
            }
            // 12 wild forest grass blades around the fern base
            for (int g = 0; g < 12; g++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var b = d * Random.Range(0.08f, 0.65f);
                var tint = Color.Lerp(new Color(0.56f, 0.66f, 0.36f), new Color(0.84f, 0.88f, 0.56f), Random.value);
                m.Leaf(b, b + d * Random.Range(0.25f, 0.55f) + Vector3.up * Random.Range(0.32f, 0.85f),
                    Vector3.Cross(d, Vector3.up) * 0.032f, tint);
            }
            return SavePrototypeMesh("LushFernAndGrass.asset", "Lush fern and forest grass", m);
        }

        static Mesh BuildTropicalUnderstoryShrubPrototype()
        {
            var m = new ForestMesh();
            // Broad tropical elephant-ear / jungle bush cluster (tall 1.2m - 2.3m)
            for (int s = 0; s < 9; s++)
            {
                float a = s * (Mathf.PI * 2f / 9f) + Random.Range(-0.25f, 0.25f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = Vector3.Cross(d, Vector3.up);
                float h = Random.Range(0.95f, 1.95f);
                float reach = Random.Range(0.65f, 1.35f);
                var tip = d * reach + Vector3.up * h;
                var stalkMid = d * (reach * 0.45f) + Vector3.up * (h * 0.62f);
                m.Rod(Vector3.zero, stalkMid, 0.025f, 0.015f, new Color(0.36f, 0.45f, 0.28f), 4);
                var leafTint = Color.Lerp(new Color(0.56f, 0.72f, 0.46f), new Color(0.95f, 1.05f, 0.76f), Random.value);
                m.Leaf(stalkMid, tip, side * Random.Range(0.16f, 0.28f), leafTint);
                m.Leaf(stalkMid + Vector3.up * 0.10f, tip - Vector3.up * 0.14f + side * 0.18f, side * 0.14f, leafTint * 0.92f);
            }
            return SavePrototypeMesh("TropicalShrub.asset", "Tropical understory shrub", m);
        }

        static Mesh BuildSlenderSaplingPrototype()
        {
            var m = new ForestMesh();
            // Slender gnarled Cambodian jungle sapling / understory tree trunk (4.5m - 6.5m) with branching limbs
            Vector3 p0 = Vector3.zero;
            Vector3 p1 = new(Random.Range(-0.18f, 0.18f), 1.9f, Random.Range(-0.18f, 0.18f));
            Vector3 p2 = p1 + new Vector3(Random.Range(-0.28f, 0.28f), 2.1f, Random.Range(-0.28f, 0.28f));
            Vector3 p3 = p2 + new Vector3(Random.Range(-0.35f, 0.35f), 1.8f, Random.Range(-0.35f, 0.35f));
            m.Rod(p0, p1, 0.14f, 0.10f, Color.white, 6);
            m.Rod(p1, p2, 0.10f, 0.07f, Color.white, 6);
            m.Rod(p2, p3, 0.07f, 0.03f, Color.white, 5);
            // Exposed flared ground roots
            for (int r = 0; r < 4; r++)
            {
                float ra = r * Mathf.PI * 0.5f + Random.Range(-0.3f, 0.3f);
                Vector3 rootEnd = new(Mathf.Cos(ra) * 0.58f, -0.05f, Mathf.Sin(ra) * 0.58f);
                m.Rod(Vector3.up * 0.42f, rootEnd, 0.07f, 0.02f, new Color(0.75f, 0.80f, 0.70f), 4);
            }
            // Side branches
            for (int b = 0; b < 3; b++)
            {
                float ba = b * 2.1f + 0.4f;
                Vector3 orig = b == 0 ? p1 : p2;
                Vector3 bend = orig + new Vector3(Mathf.Cos(ba) * 1.4f, 0.85f, Mathf.Sin(ba) * 1.4f);
                m.Rod(orig, bend, 0.045f, 0.015f, Color.white, 4);
            }
            return SavePrototypeMesh("JungleSapling.asset", "Jungle understory sapling", m);
        }

        static Mesh SavePrototypeMesh(string fileName, string meshName, ForestMesh builder)
        {
            string path = AssetsRoot + "/Meshes/" + fileName;
            var mesh = builder.Create(meshName, Vector3.zero);
            mesh.Optimize();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void CreateInstancedCell(Transform parent, string name, List<Vector3> pts, Mesh mesh, Material mat,
            float visibleDist, float minScale, float maxScale)
        {
            if (pts.Count == 0 || !mesh || !mat) return;
            Vector3 avg = Vector3.zero;
            foreach (var p in pts) avg += p;
            avg /= pts.Count;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = avg;

            var cell = go.AddComponent<ForestFoliageCell>();
            cell.mesh = mesh;
            cell.material = mat;
            cell.distance = visibleDist;
            cell.positions = pts.ToArray();
            cell.rotationScale = new Vector2[pts.Count];
            for (int i = 0; i < pts.Count; i++)
                cell.rotationScale[i] = new Vector2(Random.Range(0f, 360f), Random.Range(minScale, maxScale));
        }

        static void CreateDetailCell(Transform parent, string name, Vector2Int key, ForestMesh data, Material mat, bool castShadows)
        {
            if (data.VertexCount == 0 || !mat) return;
            Vector3 origin = SnapGround(key.x * 64f + 32f, key.y * 64f + 32f);
            string safeFile = name.Replace('[', '_').Replace(']', '_').Replace(',', '_').Replace(' ', '_') + ".asset";
            string path = AssetsRoot + "/Meshes/" + safeFile;
            var mesh = data.Create(name, origin);
            mesh.Optimize();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            else AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;

            var dc = go.AddComponent<ForestDetailCell>();
            dc.details = new Renderer[] { r };
            dc.visibleDistance = 115f;
        }

        static List<Vector2> SamplePolyline(Vector2[] pts, float step)
        {
            var result = new List<Vector2>();
            for (int i = 1; i < pts.Length; i++)
            {
                float d = Vector2.Distance(pts[i - 1], pts[i]);
                int count = Mathf.Max(1, Mathf.CeilToInt(d / step));
                for (int k = 0; k < count; k++)
                    result.Add(Vector2.Lerp(pts[i - 1], pts[i], k / (float)count));
            }
            if (pts.Length > 0) result.Add(pts[pts.Length - 1]);
            return result;
        }

        static float MinDistToPolyline(Vector2 p, Vector2[] poly)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < poly.Length; i++)
            {
                Vector2 a = poly[i - 1], b = poly[i], ab = b - a;
                float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) best = d;
            }
            return best;
        }

        static Vector2Int CellKey(float x, float z) => new(Mathf.FloorToInt(x / 64f), Mathf.FloorToInt(z / 64f));

        static List<Vector3> GetOrAdd(Dictionary<Vector2Int, List<Vector3>> dict, Vector2Int key)
        {
            if (!dict.TryGetValue(key, out var list)) { list = new List<Vector3>(); dict[key] = list; }
            return list;
        }

        static ForestMesh GetOrAddMesh(Dictionary<Vector2Int, ForestMesh> dict, Vector2Int key)
        {
            if (!dict.TryGetValue(key, out var m)) { m = new ForestMesh(); dict[key] = m; }
            return m;
        }

        static Vector3 SnapGround(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 220f, z), Vector3.down, out var hit, 400f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(x, ForestTerrainLayout.HillHeight(x, z), z);
        }
    }
}
