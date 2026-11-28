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
    /// Builds the truly COLOSSAL (~195m tall) Sacred World Tree matching the atmospheric
    /// horror reference: massive deeply fluted gnarled trunk, sprawling mossy buttress roots
    /// with a clear moonlit front bay for the Longvek crying woman, huge crooked spreading
    /// branches silhouetted across the full moon, dark hanging moss vines, an organic dark
    /// reflective rain-pool, and soft even natural moonlight with zero bright root glare.
    /// </summary>
    public static class SacredWorldTreeBuilder
    {
        const string MenuPath = "THAT NIGHT/Forest/Build Reference Sacred Big Tree & Moonlit Glade";
        const string TreeName = "Colossal 20x Sacred World Tree";
        const string RigName = "Sacred Big Tree Moonlit Glade Rig";
        const string AssetsRoot = "Assets/ChapterOne/Forest";

        // EXACT MIDDLE of the circular forest clearing!
        public static readonly Vector3 TreeBasePos = new(-880f, 20.88f, 1020f);
        // Cleanly IN FRONT of the massive front roots inside the circular clearing on the 38.9 deg approach midline!
        public static readonly Vector3 GhostSpot = new(-935f, 20.88f, 952f);
        // With the real ~180m x 220m mesh uploaded cleanly to GPU: (1.15, 1.65, 1.15) = ~297m tall x ~255m wide!
        static readonly Vector3 TreeWorldScale = new(1.15f, 1.65f, 1.15f);

        [MenuItem(MenuPath)]
        public static string ApplyAndSave()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play before rebuilding the Sacred Big Tree.");

            string msg = Apply();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log(msg);
            return msg;
        }

        public static string Apply()
        {
            GameObject treeGo = null;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t && t.name == TreeName) { treeGo = t.gameObject; break; }
            }
            if (!treeGo)
                throw new InvalidOperationException($"Could not find '{TreeName}' in the active scene.");

            Directory.CreateDirectory(AssetsRoot + "/Meshes");
            Directory.CreateDirectory(AssetsRoot + "/Materials");

            var prev = Random.state;
            Random.InitState(20261129);
            try
            {
                // 1. Build sculpted gnarled ancient spirit tree mesh + collect exact branch tip/canopy anchors!
                var canopyAnchors = new List<(Vector3 pos, float radius)>();
                var vineAnchors = new List<Vector3>();
                var barkMesh = BuildGnarledSacredTreeMesh(canopyAnchors, vineAnchors);
                string meshPath = AssetsRoot + "/Meshes/SacredGnarledBigTree.asset";
                SaveMeshAsset(barkMesh, meshPath, out var savedTreeMesh);

                // Keep tree on Default layer so it NEVER gets culled by DistantEnvironmentLayer at night!
                // Centered right in the middle of the circular clearing!
                treeGo.layer = 0;
                treeGo.transform.position = TreeBasePos;
                treeGo.transform.rotation = Quaternion.identity;
                treeGo.transform.localScale = TreeWorldScale;

                var mf = treeGo.GetComponent<MeshFilter>() ?? treeGo.AddComponent<MeshFilter>();
                mf.sharedMesh = savedTreeMesh;

                var barkMat = EnsureAncientBarkMaterial();
                var mr = treeGo.GetComponent<MeshRenderer>() ?? treeGo.AddComponent<MeshRenderer>();
                if (barkMat) mr.sharedMaterials = new[] { barkMat };
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                EditorUtility.SetDirty(treeGo);

                // Clean up old rig before rebuilding
                var oldRig = treeGo.transform.Find(RigName);
                if (oldRig) UnityEngine.Object.DestroyImmediate(oldRig.gameObject);

                var rig = new GameObject(RigName).transform;
                rig.SetParent(treeGo.transform, false);

                // 2. Build dense, lush full tropical canopy directly anchored to every limb & sub-branch + hanging moss!
                var canopyMesh = BuildBranchCanopyAndVinesMesh(canopyAnchors, vineAnchors);
                string canopyPath = AssetsRoot + "/Meshes/SacredBigTreeVinesAndLeaves.asset";
                SaveMeshAsset(canopyMesh, canopyPath, out var savedCanopyMesh);

                var canopyGo = new GameObject("Sacred Tree Hanging Moss & Canopy");
                canopyGo.transform.SetParent(rig, false);
                canopyGo.AddComponent<MeshFilter>().sharedMesh = savedCanopyMesh;
                var canopyMr = canopyGo.AddComponent<MeshRenderer>();
                // Exact same lush real alpha-cutout tropical leaf material as the surrounding forest trees!
                var foliageMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/Mango leaves.mat")
                              ?? AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Tropical understory shrub.mat");
                if (foliageMat) canopyMr.sharedMaterial = foliageMat;
                canopyMr.shadowCastingMode = ShadowCastingMode.Off;
                canopyMr.receiveShadows = true;

                // Clean up obsolete broccoli canopy material (no unused duplicates)
                AssetDatabase.DeleteAsset(AssetsRoot + "/Materials/SacredCanopyFoliage.mat");

                // 3. Subtle organic dark reflective rain-pool tucked alongside the front roots
                BuildMoonlitWaterPool(rig);

                // 4. Soft, natural, realistic moonlight bathing the circular clearing around the Big Tree
                BuildMoonlightClearingRig(rig);

                // 5. Simple trunk collision capsule (local space of 2.2x scaled tree -> ~60m core trunk radius)
                var oldCol = treeGo.GetComponent<Collider>();
                if (oldCol) UnityEngine.Object.DestroyImmediate(oldCol);
                var cap = treeGo.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 48f, 0f);
                cap.radius = 28f;
                cap.height = 100f;

                // 6. Reposition & upgrade scene Shadow Ghost Woman (front of tree, tall as player, Longvek attire!)
                string ghostStatus = ForestNightmareBuilder.UpgradeSceneGhostToRealHuman();

                return $"SACRED_BIG_TREE_CENTERED verts={savedTreeMesh.vertexCount} tris={savedTreeMesh.triangles.Length / 3} canopyTris={savedCanopyMesh.triangles.Length / 3} worldHeight={savedTreeMesh.bounds.size.y * TreeWorldScale.y:F0}m worldWidth={savedTreeMesh.bounds.size.x * TreeWorldScale.x:F0}m | {ghostStatus}";
            }
            finally
            {
                Random.state = prev;
            }
        }

        static Mesh BuildGnarledSacredTreeMesh(List<(Vector3 pos, float radius)> canopyAnchors, List<Vector3> vineAnchors)
        {
            var m = new TreeMeshBuilder();

            // A. MASSIVE DEEPLY FLUTED GNARLED TRUNK (sits proudly in the middle of the circular clearing!)
            const int rings = 30;
            const int segs = 44;
            float height = 92f;
            var ringVerts = new Vector3[rings + 1, segs];

            for (int r = 0; r <= rings; r++)
            {
                float u = r / (float)rings;
                float y = u * height - 2.5f;
                // Wide buttressed bell curve at the bottom (~33 local units * 2.2 = ~72m base diameter inside ~350m clearing!)
                float baseFlare = Mathf.Pow(1f - u, 2.55f) * 18.5f;
                float crownSpread = Mathf.Pow(Mathf.Max(0f, u - 0.65f) / 0.35f, 1.8f) * 9.5f;
                float coreRadius = Mathf.Lerp(14.5f, 10.5f, u) + baseFlare + crownSpread;

                float leanX = Mathf.Sin(u * 2.2f) * 2.0f;
                float leanZ = Mathf.Cos(u * 1.8f) * 1.5f;

                for (int s = 0; s < segs; s++)
                {
                    float a = s * (Mathf.PI * 2f / segs);
                    float twist = u * 1.1f;
                    float rib = Mathf.Sin(a * 11f + twist) * (0.16f + 0.18f * (1f - u))
                              + Mathf.Cos(a * 19f - twist * 1.4f) * 0.055f
                              + Mathf.Sin(u * 12f + a * 6f) * 0.04f;
                    float rad = coreRadius * (1f + rib);
                    ringVerts[r, s] = new Vector3(leanX + Mathf.Cos(a) * rad, y, leanZ + Mathf.Sin(a) * rad);
                }
            }

            m.AddSmoothClosedGrid(ringVerts, uTile: 12f, vTile: 10f,
                new Color(0.24f, 0.32f, 0.22f), new Color(0.42f, 0.44f, 0.42f));

            // B. 26 TERRIFYING WRITHING, CLAW-LIKE BUTTRESS ROOTS + ARCHED LOOPS + SKELETAL ROOT SPURS!
            //    Sprawl dramatically 62-104 local units across the clearing while framing the crying woman's bay like a dark ribcage!
            Vector2 ghostLocalXZ = new((GhostSpot.x - TreeBasePos.x) / TreeWorldScale.x, (GhostSpot.z - TreeBasePos.z) / TreeWorldScale.z);
            Vector2 ghostDir2 = ghostLocalXZ.normalized;
            for (int i = 0; i < 26; i++)
            {
                float baseAngle = i * (Mathf.PI * 2f / 26f) + Random.Range(-0.07f, 0.07f);
                Vector2 dir2 = new(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle));

                float alignGhost = Vector2.Dot(dir2, ghostDir2);
                // Keep direct center spot where the crying woman stands clear, while letting adjacent roots frame her dramatically!
                if (alignGhost > 0.965f) continue;
                bool framingGhost = alignGhost > 0.84f;
                float length = framingGhost ? Random.Range(42f, 54f) : Random.Range(64f, 104f);
                float startY = Random.Range(20f, 40f);
                float startR = Random.Range(4.0f, 6.6f);

                var pts = new List<Vector3>();
                var radii = new List<float>();
                int steps = 13;
                float wigglePhase = Random.Range(0f, 6.28f);
                float wiggleAmp = framingGhost ? Random.Range(2.5f, 4.5f) : Random.Range(5.0f, 11.5f);
                float humpFreq = Random.Range(2.4f, 3.8f);
                float humpAmp = Random.Range(2.2f, 5.2f);
                Vector2 perp2 = new(-dir2.y, dir2.x);
                // Gently curve framing roots outward away from the ghost's exact center
                float awaySign = framingGhost ? Mathf.Sign(Vector2.Dot(perp2, ghostDir2)) * -1f : 0f;

                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float dist = Mathf.Lerp(11f, length, t);
                    float sideOff = Mathf.Sin(t * Mathf.PI * 2.4f + wigglePhase) * wiggleAmp * Mathf.Sin(t * Mathf.PI)
                                  + awaySign * Mathf.Sin(t * Mathf.PI) * 6.5f;
                    Vector2 p2 = dir2 * dist + perp2 * sideOff;

                    // Scary gnarled rib-cage arch erupting from trunk, then plunging & bursting in serpentine humps over ground!
                    float trunkDrop = Mathf.Pow(1f - t, 2.25f) * startY;
                    float serpentHump = Mathf.Abs(Mathf.Sin(t * Mathf.PI * humpFreq + wigglePhase * 0.4f)) * humpAmp * (1f - t * 0.45f);
                    float archY = trunkDrop + serpentHump - 0.35f;
                    // Some outer tips curl eerily upward like skeletal claws, others plunge deep into the earth
                    if (k == steps) archY = (i % 3 == 0 && !framingGhost) ? Random.Range(2.2f, 4.8f) : -1.6f;
                    pts.Add(new Vector3(p2.x, archY, p2.y));
                    // Knobby gnarled thickening at elbows
                    float knob = 1f + 0.18f * Mathf.Sin(t * 14f + i);
                    radii.Add(Mathf.Lerp(startR, 0.35f, Mathf.Pow(t, 0.72f)) * knob);
                }
                m.AddTube(pts, radii, 8, new Color(0.20f, 0.25f, 0.19f), new Color(0.26f, 0.26f, 0.24f));

                // 3 crooked secondary & claw-like tertiary root forks per buttress root
                for (int fork = 0; fork < 3; fork++)
                {
                    int splitIdx = fork == 0 ? 4 : (fork == 1 ? 7 : 10);
                    Vector3 origin = pts[splitIdx];
                    float forkSign = (fork % 2 == 0) ? 1f : -1f;
                    float forkAng = baseAngle + forkSign * Random.Range(0.38f, 0.88f);
                    Vector2 fDir = new(Mathf.Cos(forkAng), Mathf.Sin(forkAng));
                    // Never poke a fork straight into the crying woman's exact feet
                    Vector2 tipCheck = new Vector2(origin.x, origin.z) + fDir * 16f;
                    if (Vector2.Distance(tipCheck, ghostLocalXZ) < 12f) continue;

                    bool clawSpur = (fork == 2 && i % 2 == 0); // Upward-curling gnarled skeletal claw bursting from ground!
                    float fLen = clawSpur ? Random.Range(10f, 18f) : Random.Range(18f, 34f);
                    var fPts = new List<Vector3>();
                    var fRad = new List<float>();
                    for (int k = 0; k <= 6; k++)
                    {
                        float t = k / 6f;
                        Vector2 p2 = new Vector2(origin.x, origin.z)
                                   + fDir * (t * fLen)
                                   + new Vector2(-fDir.y, fDir.x) * (Mathf.Sin(t * 5.2f + fork) * 2.4f);
                        float fy = clawSpur
                            ? Mathf.Lerp(Mathf.Max(0.2f, origin.y), Random.Range(3.5f, 7.2f), Mathf.Pow(t, 1.3f))
                            : Mathf.Lerp(origin.y, -1.1f, Mathf.Pow(t, 0.72f)) + Mathf.Sin(t * Mathf.PI * 2f) * 1.4f;
                        fPts.Add(new Vector3(p2.x, fy, p2.y));
                        fRad.Add(Mathf.Lerp(radii[splitIdx] * 0.62f, clawSpur ? 0.14f : 0.22f, t));
                    }
                    m.AddTube(fPts, fRad, 6, new Color(0.18f, 0.24f, 0.18f), new Color(0.24f, 0.24f, 0.22f));
                }
            }

            // C. 14 GIGANTIC CROOKED SPREADING LIMBS + TWISTED SUB-BRANCHES (towering to ~195m tall & ~170m wide!)
            for (int b = 0; b < 14; b++)
            {
                float a = b * (Mathf.PI * 2f / 14f) + Random.Range(-0.18f, 0.18f);
                bool majorWide = (b % 2 == 0);
                float startY = majorWide ? Random.Range(68f, 84f) : Random.Range(76f, 92f);
                float reach = majorWide ? Random.Range(76f, 112f) : Random.Range(54f, 82f);
                float rise = majorWide ? Random.Range(38f, 66f) : Random.Range(58f, 92f);
                float baseR = majorWide ? Random.Range(5.2f, 7.2f) : Random.Range(3.8f, 5.4f);

                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 perp = new(-dir.z, 0f, dir.x);
                var bPts = new List<Vector3>();
                var bRad = new List<float>();
                int seg = 9;
                float crookSeed = Random.Range(0f, 6.28f);

                for (int k = 0; k <= seg; k++)
                {
                    float t = k / (float)seg;
                    float crookSide = Mathf.Sin(t * 5.2f + crookSeed) * 8.5f * t;
                    float crookUp = Mathf.Sin(t * 4.1f + crookSeed * 0.7f) * 6.0f * Mathf.Sin(t * Mathf.PI);
                    float y = startY + rise * Mathf.Pow(t, 0.85f) + crookUp;
                    Vector3 pt = dir * (11f + reach * t) + perp * crookSide + Vector3.up * y;
                    bPts.Add(pt);
                    bRad.Add(Mathf.Lerp(baseR, 0.55f, Mathf.Pow(t, 0.78f)));
                }
                m.AddTube(bPts, bRad, 7, new Color(0.38f, 0.40f, 0.38f), new Color(0.32f, 0.34f, 0.34f));

                // Record lush foliage cloud anchors along the outer half of every primary limb & hanging vine points!
                vineAnchors.Add(bPts[4]);
                vineAnchors.Add(bPts[6]);
                vineAnchors.Add(bPts[8]);
                canopyAnchors.Add((bPts[6], 20f));
                canopyAnchors.Add((bPts[8], 26f));
                canopyAnchors.Add((bPts[9], 28f));

                // 3 crooked sub-branches splitting off every primary limb
                for (int sub = 0; sub < 3; sub++)
                {
                    int idx = 3 + sub * 2;
                    Vector3 orig = bPts[idx];
                    float subA = a + (sub % 2 == 0 ? 1f : -1f) * Random.Range(0.45f, 0.95f);
                    Vector3 sDir = new(Mathf.Cos(subA), Random.Range(0.22f, 0.65f), Mathf.Sin(subA));
                    sDir.Normalize();
                    float sLen = Random.Range(26f, 48f);
                    var sPts = new List<Vector3>();
                    var sRad = new List<float>();
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = k / 5f;
                        Vector3 wobble = new(Mathf.Sin(t * 6f + sub) * 3.2f, Mathf.Cos(t * 5f + b) * 2.8f, Mathf.Sin(t * 5f - sub) * 3.2f);
                        sPts.Add(orig + sDir * (t * sLen) + wobble * t);
                        sRad.Add(Mathf.Lerp(bRad[idx] * 0.62f, 0.25f, t));
                    }
                    m.AddTube(sPts, sRad, 5, new Color(0.34f, 0.36f, 0.34f), new Color(0.28f, 0.30f, 0.30f));
                    canopyAnchors.Add((sPts[3], 18f));
                    canopyAnchors.Add((sPts[5], 24f));
                    vineAnchors.Add(sPts[3]);
                }
            }

            // Crown summit anchors so the top of the tree forms a rich, monumental ancient banyan dome!
            canopyAnchors.Add((new Vector3(0f, 152f, 0f), 46f));
            for (int c = 0; c < 10; c++)
            {
                float a = c * (Mathf.PI * 2f / 10f);
                canopyAnchors.Add((new Vector3(Mathf.Cos(a) * 42f, Random.Range(136f, 160f), Mathf.Sin(a) * 42f), 32f));
            }

            return m.ToMesh("SacredGnarledBigTree");
        }

        static Mesh BuildBranchCanopyAndVinesMesh(List<(Vector3 pos, float radius)> canopyAnchors, List<Vector3> vineAnchors)
        {
            var fm = new ForestMesh();

            // 1. Long dramatic hanging moss vines dangling beneath the wide crooked limbs (matches your preferred look!)
            foreach (var vPos in vineAnchors)
            {
                if (vPos.y > 142f) continue;
                for (int v = 0; v < 2; v++)
                {
                    Vector3 top = vPos + new Vector3(Random.Range(-5f, 5f), Random.Range(-2f, 1f), Random.Range(-5f, 5f));
                    float vineLen = Random.Range(22f, 48f);
                    Vector3 bot = top + new Vector3(Random.Range(-1.2f, 1.2f), -vineLen, Random.Range(-1.2f, 1.2f));
                    float ang = Random.Range(0f, Mathf.PI);
                    Vector3 side = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(0.55f, 1.15f);
                    fm.Leaf(top, bot, side, new Color(0.14f, 0.24f, 0.14f));
                    fm.Leaf(top, bot, -side, new Color(0.12f, 0.20f, 0.12f));
                }
            }

            // 2. Airy, moderate dark-green leaf clusters strictly framing the outer/upper crooked branch tips
            //    so ALL the scary gnarled limbs & forks remain clearly visible (never a solid fluffy canopy ball!)
            foreach (var anchor in canopyAnchors)
            {
                // Skip inner crown dome blobs — keep leaves framing the outer crooked limbs & high tips!
                if (new Vector2(anchor.pos.x, anchor.pos.z).magnitude < 34f && anchor.pos.y < 148f) continue;
                int sprays = Mathf.Clamp(Mathf.RoundToInt(anchor.radius * 0.24f), 4, 8);
                for (int s = 0; s < sprays; s++)
                {
                    Vector3 off = Random.insideUnitSphere;
                    off.y *= 0.42f;
                    Vector3 root = anchor.pos + off * (anchor.radius * 0.65f);
                    float shade = Random.Range(0.75f, 1.12f);
                    Color leafCol = new(0.14f * shade, 0.26f * shade, 0.13f * shade);

                    float la = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 d = new Vector3(Mathf.Cos(la), Random.Range(-0.20f, 0.40f), Mathf.Sin(la)).normalized;
                    Vector3 side = Vector3.Cross(d, Vector3.up);
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    side = side.normalized * Random.Range(4.0f, 7.2f);
                    float len = Random.Range(9f, 16f);
                    fm.Leaf(root - d * 1.5f, root + d * len, side, leafCol);
                    fm.Leaf(root - d * 1.5f, root + d * len, -side, leafCol * 0.85f);
                }
            }

            return fm.Create("SacredBigTreeVinesAndLeaves", Vector3.zero);
        }

        static Material EnsureAncientBarkMaterial()
        {
            string matPath = AssetsRoot + "/Materials/SacredAncientBark.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var barkShader = Shader.Find("ThatNight/ForestBark") ?? Shader.Find("Standard");
            if (!mat)
            {
                mat = new Material(barkShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (barkShader && mat.shader != barkShader) mat.shader = barkShader;

            var colorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_Color.jpg");
            var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_NormalGL.jpg");
            var roughTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Wood066/Wood066_1K-JPG_Roughness.jpg");

            mat.SetTexture("_MainTex", colorTex);
            if (normTex) mat.SetTexture("_BumpMap", normTex);
            if (roughTex) mat.SetTexture("_RoughnessMap", roughTex);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.45f);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.24f, 0.26f, 0.24f, 1f));
            if (mat.HasProperty("_MossColor")) mat.SetColor("_MossColor", new Color(0.08f, 0.16f, 0.09f, 1f));
            if (mat.HasProperty("_MossAmount")) mat.SetFloat("_MossAmount", 0.62f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildMoonlitWaterPool(Transform rig)
        {
            string matPath = AssetsRoot + "/Materials/SacredMoonlitWater.mat";
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!waterMat)
            {
                waterMat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(waterMat, matPath);
            }
            waterMat.color = new Color(0.012f, 0.028f, 0.042f, 1f);
            waterMat.SetFloat("_Metallic", 0.42f);
            waterMat.SetFloat("_Glossiness", 0.92f);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChapterOne/Textures/Ground054/Ground054_1K-JPG_NormalGL.jpg");
            if (normal)
            {
                waterMat.SetTexture("_BumpMap", normal);
                waterMat.SetTextureScale("_BumpMap", new Vector2(22f, 22f));
                waterMat.EnableKeyword("_NORMALMAP");
                waterMat.SetFloat("_BumpScale", 0.10f);
            }
            waterMat.enableInstancing = true;
            EditorUtility.SetDirty(waterMat);

            const int spokes = 36;
            const int rings = 3;
            var verts = new List<Vector3> { new Vector3(0f, 0.035f, 0f) };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int r = 1; r <= rings; r++)
            {
                float rf = r / (float)rings;
                float y = r == rings ? -0.14f : Mathf.Lerp(0.035f, 0.02f, rf);
                for (int s = 0; s < spokes; s++)
                {
                    float a = s * (Mathf.PI * 2f / spokes);
                    float organic = 1f + 0.18f * Mathf.Sin(a * 3f + 0.7f) + 0.11f * Mathf.Cos(a * 5f - 1.1f);
                    float rx = 28f * rf * organic;
                    float rz = 16f * rf * organic;
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, y, Mathf.Sin(a) * rz));
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * rf * 0.5f, 0.5f + Mathf.Sin(a) * rf * 0.5f));
                }
            }
            for (int s = 0; s < spokes; s++)
            {
                int s1 = (s + 1) % spokes;
                tris.Add(0); tris.Add(1 + s1); tris.Add(1 + s);
            }
            for (int r = 1; r < rings; r++)
            {
                int base0 = 1 + (r - 1) * spokes;
                int base1 = 1 + r * spokes;
                for (int s = 0; s < spokes; s++)
                {
                    int s1 = (s + 1) % spokes;
                    tris.Add(base0 + s); tris.Add(base0 + s1); tris.Add(base1 + s1);
                    tris.Add(base0 + s); tris.Add(base1 + s1); tris.Add(base1 + s);
                }
            }
            var pondMesh = new Mesh { name = "SacredMoonlitPondMesh" };
            pondMesh.SetVertices(verts);
            pondMesh.SetUVs(0, uvs);
            pondMesh.SetTriangles(tris, 0);
            pondMesh.RecalculateNormals();
            pondMesh.RecalculateTangents();
            pondMesh.RecalculateBounds();
            SaveMeshAsset(pondMesh, AssetsRoot + "/Meshes/SacredMoonlitPond.asset", out var savedPondMesh);

            // Placed cleanly along the front-right root apron at true flat ground scale (unscaled by 7.75x Y!)
            var pool = new GameObject("Sacred Moonlit Water Mirror");
            pool.transform.SetParent(rig, false);
            pool.transform.position = GhostSpot + new Vector3(44f, 0.02f, -18f);
            pool.transform.localScale = new Vector3(1.4f / TreeWorldScale.x, 1f / TreeWorldScale.y, 1.4f / TreeWorldScale.z);
            pool.AddComponent<MeshFilter>().sharedMesh = savedPondMesh;
            var mr = pool.AddComponent<MeshRenderer>();
            mr.sharedMaterial = waterMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        static void BuildMoonlightClearingRig(Transform rig)
        {
            // 1. High, soft, even overhead moonlight beam bathing the wide circular glade in front of the colossal tree
            var gladeSpotGo = new GameObject("Sacred Tree Moonbeam Overhead");
            gladeSpotGo.transform.SetParent(rig, false);
            gladeSpotGo.transform.position = GhostSpot + new Vector3(24f, 180f, 36f);
            gladeSpotGo.transform.rotation = Quaternion.Euler(82f, 200f, 0f);
            var spot = gladeSpotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.46f, 0.70f, 0.90f);
            spot.range = 340f;
            spot.spotAngle = 115f;
            spot.intensity = 1.15f;
            spot.shadows = LightShadows.None;
            spot.renderMode = LightRenderMode.ForcePixel;

            // 2. Gentle moonlight fill right over the crying woman's open front clearing (soft, realistic — never blinding!)
            var ghostMoonGo = new GameObject("Sacred Glade Ghost Moonpool");
            ghostMoonGo.transform.SetParent(rig, false);
            ghostMoonGo.transform.position = GhostSpot + new Vector3(-3f, 16f, -5f);
            var ghostLight = ghostMoonGo.AddComponent<Light>();
            ghostLight.type = LightType.Point;
            ghostLight.color = new Color(0.52f, 0.76f, 0.94f);
            ghostLight.range = 46f;
            ghostLight.intensity = 1.15f;
            ghostLight.shadows = LightShadows.None;
        }

        static void SaveMeshAsset(Mesh mesh, string path, out Mesh saved)
        {
            mesh.Optimize();
            // Always replace the asset cleanly instead of CopySerialized (which leaves Unity 6 GPU mesh buffers stale!)
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            saved = mesh;
        }

        sealed class TreeMeshBuilder
        {
            readonly List<Vector3> verts = new();
            readonly List<Vector2> uvs = new();
            readonly List<Color> cols = new();
            readonly List<int> tris = new();
            readonly List<(int seamStart, int rows, int segs)> seamGroups = new();

            public void AddSmoothClosedGrid(Vector3[,] grid, float uTile, float vTile, Color botCol, Color topCol)
            {
                int rows = grid.GetLength(0);
                int segs = grid.GetLength(1);
                int baseIdx = verts.Count;
                int stride = segs + 1;
                seamGroups.Add((baseIdx, rows, segs));

                for (int r = 0; r < rows; r++)
                {
                    float v = r / (float)(rows - 1);
                    Color c = Color.Lerp(botCol, topCol, Mathf.Clamp01(v * 2.0f));
                    for (int s = 0; s <= segs; s++)
                    {
                        int srcS = s % segs;
                        verts.Add(grid[r, srcS]);
                        uvs.Add(new Vector2((s / (float)segs) * uTile, v * vTile));
                        cols.Add(c);
                    }
                }
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int i00 = baseIdx + r * stride + s;
                        int i10 = baseIdx + (r + 1) * stride + s;
                        int i11 = i10 + 1;
                        int i01 = i00 + 1;
                        tris.Add(i00); tris.Add(i10); tris.Add(i11);
                        tris.Add(i00); tris.Add(i11); tris.Add(i01);
                    }
                }
            }

            public void AddTube(List<Vector3> pts, List<float> radii, int sides, Color startCol, Color endCol)
            {
                int count = pts.Count;
                if (count < 2) return;
                var rings = new Vector3[count, sides];
                for (int k = 0; k < count; k++)
                {
                    Vector3 fwd = k == 0 ? (pts[1] - pts[0]) : (k == count - 1 ? (pts[k] - pts[k - 1]) : (pts[k + 1] - pts[k - 1]));
                    if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.up;
                    fwd.Normalize();
                    Vector3 right = Vector3.Cross(fwd, Mathf.Abs(fwd.y) > 0.92f ? Vector3.forward : Vector3.up).normalized;
                    Vector3 up = Vector3.Cross(fwd, right);
                    float r = radii[k];
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * (Mathf.PI * 2f / sides);
                        float gnarl = 1f + 0.14f * Mathf.Sin(a * 3f + k * 1.1f);
                        rings[k, s] = pts[k] + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (r * gnarl);
                    }
                }
                AddSmoothClosedGrid(rings, uTile: 2.5f, vTile: 5.5f, startCol, endCol);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(cols);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();

                // Weld seam normals so there is ZERO bright vertical normal-crease stripe down the trunk or roots!
                var normals = mesh.normals;
                foreach (var g in seamGroups)
                {
                    int stride = g.segs + 1;
                    for (int r = 0; r < g.rows; r++)
                    {
                        int a = g.seamStart + r * stride;
                        int b = a + g.segs;
                        Vector3 avg = (normals[a] + normals[b]).normalized;
                        normals[a] = avg;
                        normals[b] = avg;
                    }
                }
                mesh.normals = normals;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
