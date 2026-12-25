using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Ultra-lightweight, zero-scene-bloat, two-tier GPU-instanced streaming wild grass grid covering
    /// the ENTIRE Horror Forest, Sacred World Tree Glade, Hill Road slopes, and Wedding outskirts using
    /// ONE single shared grass mesh asset and ONE single shared static material.
    /// - Near tier (0..95m): full lush organic multi-height wild grass (10cm wispy edges -> 60cm wild clumps).
    /// - Far tier (95..215m): lightweight 1/3-density wider-scaled instanced grass bridging seamlessly into forest fog
    ///   so there is NEVER a bare brown soil cutoff line or missing forest grass (works in Edit Mode & Play Mode!).
    /// </summary>
    [ExecuteAlways]
    public sealed class ChapterTwoProceduralGrassGrid : MonoBehaviour
    {
        // Runtime zone/GPU throttles controlled by RootsDirector.Performance for locked 60 FPS!
        public static float GlobalNearDistance = 76f;
        public static float GlobalFarDistance = 175f;

        public Mesh grassMesh;
        public Material grassMaterial;
        public float tileSize = 32f;
        public float drawDistance = 76f;
        public float farDrawDistance = 175f;
        public float patchSpacing = 1.34f;
        public Vector3 sacredTreeCenter = new Vector3(-880f, 20.88f, 1020f);
        public Vector3 sacredGladeCenter = new Vector3(-899f, 20.88f, 966.6f);

        // World bounds of Chapter 1 Wedding + Hill Road + Horror Forest terrain chunks
        public float minX = -1820f;
        public float maxX = 230f;
        public float minZ = -165f;
        public float maxZ = 1920f;

        struct TileData
        {
            public Matrix4x4[] nearMatrices;
            public Matrix4x4[] farMatrices;
            public Bounds worldBounds;
            public Vector3 center;
            public float radius;
            public int lastUsedFrame;
        }

        readonly Dictionary<long, TileData> tileCache = new Dictionary<long, TileData>(160);
        readonly List<long> evictScratch = new List<long>(32);
        readonly Plane[] frustumPlanes = new Plane[6];
        int renderTick;

        void OnEnable()
        {
            tileCache.Clear();
            Camera.onPreCull += RenderForCamera;
        }

        void OnDisable()
        {
            Camera.onPreCull -= RenderForCamera;
            tileCache.Clear();
        }

        void OnValidate() => tileCache.Clear();

        static long TileKey(int tx, int tz) => ((long)tx << 32) ^ (uint)tz;

        static uint Hash2(int a, int b)
        {
            uint h = (uint)(a * 374761393) ^ (uint)(b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        static float Rand01(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0x00FFFFFFu) / 16777216f;
        }

        TileData BuildTile(int tx, int tz)
        {
            float x0 = tx * tileSize;
            float z0 = tz * tileSize;
            float cx = x0 + tileSize * 0.5f;
            float cz = z0 + tileSize * 0.5f;

            if (cx < minX || cx > maxX || cz < minZ || cz > maxZ)
            {
                return new TileData
                {
                    nearMatrices = System.Array.Empty<Matrix4x4>(),
                    farMatrices = System.Array.Empty<Matrix4x4>(),
                    center = new Vector3(cx, 20f, cz),
                    radius = tileSize * 0.8f
                };
            }

            int steps = Mathf.Max(4, Mathf.RoundToInt(tileSize / Mathf.Max(0.8f, patchSpacing)));
            float cell = tileSize / steps;
            var nearList = new List<Matrix4x4>(steps * steps);
            var farList = new List<Matrix4x4>(steps * steps / 3);

            float minY = 1e6f, maxY = -1e6f;
            float stX = sacredTreeCenter.x, stZ = sacredTreeCenter.z;
            float glX = sacredGladeCenter.x, glZ = sacredGladeCenter.z;

            for (int iz = 0; iz < steps; iz++)
            {
                for (int ix = 0; ix < steps; ix++)
                {
                    uint rng = Hash2(tx * 131 + ix, tz * 137 + iz) ^ 0x51A7F32Du;
                    float jx = (Rand01(ref rng) - 0.5f) * cell * 0.78f;
                    float jz = (Rand01(ref rng) - 0.5f) * cell * 0.78f;
                    float x = x0 + (ix + 0.5f) * cell + jx;
                    float z = z0 + (iz + 0.5f) * cell + jz;

                    // Multi-scale organic meadow density wave (rich wild grass with small organic brown-soil pockets & soft feathered edges!)
                    float macroBed = Mathf.PerlinNoise(x * 0.042f + 13.7f, z * 0.042f + 29.4f);
                    float midPatch = Mathf.PerlinNoise(x * 0.145f + 4.1f, z * 0.145f + 8.9f);
                    float fineTuft = Mathf.PerlinNoise(x * 0.34f + 51.2f, z * 0.34f + 17.6f);
                    float density = macroBed * 0.55f + midPatch * 0.32f + fineTuft * 0.13f;

                    // Smooth probabilistic feathering into small natural soil pockets (rich lush meadow, only a little brown soil peeks through!)
                    float keepProb = Mathf.SmoothStep(0.10f, 0.98f, Mathf.InverseLerp(0.15f, 0.40f, density));
                    if (Rand01(ref rng) > keepProb) continue;

                    // Keep Wedding compound interior clear under tents, house, porch, and central aisle
                    bool nearWedding = (x > -26f && x < 26f && z > -24f && z < 48f);
                    if (nearWedding)
                    {
                        if (SiteLayout.InWeddingRoof(x, z, 1.35f)) continue;
                        if (x > -12.5f && x < 8.5f && z > 10.5f && z < 32f) continue; // Main Wedding House
                        if (x > -7.8f && x < 3.2f && z > 33.2f && z < 45f) continue;  // Back kitchen/structures
                        if (x > 14.2f && x < 22.2f && z > 31.2f && z < 46f) continue; // East house/shed
                        if (Mathf.Abs(x) < 4.5f && z > -18f && z < 11f) continue;     // Central walkway
                        if (x > -17f && x < 17f && z > -16.5f && z < 28f && Rand01(ref rng) > 0.48f) continue;
                    }

                    // Keep Hill Road dirt track clear while letting grass hug natural roadside banks!
                    float dRoad = 999f;
                    if (z < 20f && x > -30f && x < 105f)
                    {
                        dRoad = SiteLayout.DistanceToHillRoad(new Vector2(x, z));
                        if (dRoad < 2.85f) continue;
                        if (dRoad < 3.85f && Rand01(ref rng) > 0.54f) continue;
                    }

                    // Keep Colossal 20x Sacred World Tree trunk footprint & stone glade center clear
                    float dxT = x - stX, dzT = z - stZ;
                    if (dxT * dxT + dzT * dzT < 22f * 22f) continue;
                    float dxG = x - glX, dzG = z - glZ;
                    if (dxG * dxG + dzG * dzG < 4.2f * 4.2f) continue;

                    // Sample exact terrain height + local slope (covers natural grassy hillsides up to ~43°, keeps sheer cliffs rock)
                    float y = SiteLayout.HillHeight(x, z);
                    float hx = SiteLayout.HillHeight(x + 0.9f, z);
                    float hz = SiteLayout.HillHeight(x, z + 0.9f);
                    float slopeSq = (hx - y) * (hx - y) + (hz - y) * (hz - y);
                    if (slopeSq > 0.72f) continue;

                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;

                    // DRAMATIC NATURAL UNEVEN WILD GRASS HEIGHT VARIATION (NEVER the same flat height everywhere!):
                    // Combines broad wild overgrown waves + medium tuft mounds + per-patch wild variation + edge taper near bare soil!
                    float heightWave = Mathf.PerlinNoise(x * 0.062f + 71.3f, z * 0.062f + 19.8f);
                    float clumpMound = Mathf.PerlinNoise(x * 0.22f + 3.4f, z * 0.22f + 44.1f);
                    float edgeTaper = Mathf.Lerp(0.38f, 1.12f, Mathf.InverseLerp(0.15f, 0.54f, density));
                    float patchRand = Rand01(ref rng);

                    float yaw = Rand01(ref rng) * 360f;
                    float sXZ, sY;
                    if (nearWedding)
                    {
                        // Tidy uneven village compound edges (short 10cm wisps -> 34cm tufts)
                        sXZ = Mathf.Lerp(0.92f, 1.18f, Rand01(ref rng));
                        sY = Mathf.Lerp(0.30f, 0.96f, heightWave * 0.52f + patchRand * 0.48f) * edgeTaper;
                    }
                    else if (dRoad < 10.5f)
                    {
                        // Roadside verges: very short near wheel ruts -> medium-tall wild grass climbing up the bank!
                        float bankT = Mathf.Clamp01((dRoad - 2.85f) / 7.2f);
                        sXZ = Mathf.Lerp(0.95f, 1.24f, Rand01(ref rng));
                        sY = Mathf.Lerp(0.32f, 1.38f, bankT * 0.52f + heightWave * 0.28f + patchRand * 0.20f) * edgeTaper;
                    }
                    else
                    {
                        // Deep Horror Forest & Glade: TRUE dramatic natural wild forest uneven heights!
                        // Short 10-18cm low wisps, rolling 26-40cm meadow waves, and bold 48-72cm tall wild overgrown clumps!
                        float wildHeight = heightWave * 0.48f + clumpMound * 0.28f + patchRand * 0.24f;
                        // Steep S-curve creates unmistakable low clearings & tall wild woodland grass billows!
                        float shaped = wildHeight * wildHeight * (3f - 2f * wildHeight);
                        sXZ = Mathf.Lerp(0.98f, 1.38f, Rand01(ref rng));
                        sY = Mathf.Lerp(0.30f, 1.85f, shaped) * edgeTaper;
                        // Occasional dramatic extra-tall wild woodland grass clump right in lush hollows
                        if (wildHeight > 0.74f && patchRand > 0.62f) sY *= 1.26f;
                    }

                    Vector3 normal = new Vector3(y - hx, 0.9f, y - hz).normalized;
                    Quaternion slopeRot = Quaternion.FromToRotation(Vector3.up, normal);
                    Quaternion rot = slopeRot * Quaternion.Euler(0f, yaw, 0f);

                    if (nearList.Count < 1020)
                        nearList.Add(Matrix4x4.TRS(new Vector3(x, y, z), rot, new Vector3(sXZ, sY, sXZ)));

                    // Lightweight Far-Tier (every 3rd patch scaled 1.65x wider in XZ -> smooth lush horizon into fog at 1/3 GPU cost!)
                    if (((ix + iz * 2) % 3 == 0) && farList.Count < 380)
                        farList.Add(Matrix4x4.TRS(new Vector3(x, y, z), rot, new Vector3(sXZ * 1.68f, sY * 1.05f, sXZ * 1.68f)));
                }
            }

            float midY = nearList.Count > 0 ? (minY + maxY) * 0.5f : SiteLayout.HillHeight(cx, cz);
            float halfY = nearList.Count > 0 ? Mathf.Max(2.5f, (maxY - minY) * 0.5f + 2.0f) : 4f;
            float rad = Mathf.Sqrt(tileSize * tileSize * 0.5f + halfY * halfY) + 3f;
            return new TileData
            {
                nearMatrices = nearList.ToArray(),
                farMatrices = farList.ToArray(),
                worldBounds = new Bounds(new Vector3(cx, midY, cz), new Vector3(tileSize + 4f, halfY * 2f, tileSize + 4f)),
                center = new Vector3(cx, midY, cz),
                radius = rad,
                lastUsedFrame = renderTick
            };
        }

        void RenderForCamera(Camera cam)
        {
            if (!cam || !grassMesh || !grassMaterial) return;
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            if ((cam.cullingMask & (1 << gameObject.layer)) == 0) return;

            Vector3 camPos = cam.transform.position;
            float effNear = Application.isPlaying ? Mathf.Min(drawDistance, GlobalNearDistance) : drawDistance;
            float effFar = Application.isPlaying ? Mathf.Min(farDrawDistance, GlobalFarDistance) : farDrawDistance;
            float maxRange = Mathf.Max(effNear, effFar);
            if (maxRange <= 1f) return;
            if (camPos.x < minX - maxRange || camPos.x > maxX + maxRange ||
                camPos.z < minZ - maxRange || camPos.z > maxZ + maxRange)
                return;

            renderTick++;
            if (!grassMaterial.enableInstancing) grassMaterial.enableInstancing = true;

            // Exact 6-plane camera frustum culling -> skips ~70% of offscreen tiles for blazing 60 FPS!
            GeometryUtility.CalculateFrustumPlanes(cam, frustumPlanes);

            int minTx = Mathf.FloorToInt((camPos.x - maxRange) / tileSize);
            int maxTx = Mathf.FloorToInt((camPos.x + maxRange) / tileSize);
            int minTz = Mathf.FloorToInt((camPos.z - maxRange) / tileSize);
            int maxTz = Mathf.FloorToInt((camPos.z + maxRange) / tileSize);

            int layer = gameObject.layer;

            for (int tz = minTz; tz <= maxTz; tz++)
            {
                for (int tx = minTx; tx <= maxTx; tx++)
                {
                    float tcx = (tx + 0.5f) * tileSize;
                    float tcz = (tz + 0.5f) * tileSize;
                    float hdx = tcx - camPos.x;
                    float hdz = tcz - camPos.z;
                    float hDistSq = hdx * hdx + hdz * hdz;
                    float farLim = maxRange + 24f;
                    if (hDistSq > farLim * farLim) continue;

                    // Quick frustum test BEFORE touching tileCache (using conservative vertical span for hills)
                    var quickBounds = new Bounds(new Vector3(tcx, camPos.y, tcz), new Vector3(tileSize + 6f, 220f, tileSize + 6f));
                    if (!GeometryUtility.TestPlanesAABB(frustumPlanes, quickBounds)) continue;

                    long key = TileKey(tx, tz);
                    if (!tileCache.TryGetValue(key, out TileData td))
                    {
                        td = BuildTile(tx, tz);
                        tileCache[key] = td;
                    }
                    else
                    {
                        td.lastUsedFrame = renderTick;
                        tileCache[key] = td;
                    }

                    if (!GeometryUtility.TestPlanesAABB(frustumPlanes, td.worldBounds)) continue;

                    float nearLim = effNear + td.radius;
                    bool isNear = (hDistSq <= nearLim * nearLim);
                    Matrix4x4[] batch = isNear ? td.nearMatrices : td.farMatrices;
                    if (batch == null || batch.Length == 0) continue;

                    Graphics.DrawMeshInstanced(
                        grassMesh, 0, grassMaterial, batch, batch.Length,
                        null, ShadowCastingMode.Off, receiveShadows: isNear, layer: layer,
                        camera: cam, lightProbeUsage: LightProbeUsage.Off);
                }
            }

            // Generous LRU cache keeps ~150 recent tiles hot in RAM (zero stutter while flying across the forest!)
            if (tileCache.Count > 165)
            {
                evictScratch.Clear();
                foreach (var kv in tileCache)
                    if (renderTick - kv.Value.lastUsedFrame > 90) evictScratch.Add(kv.Key);
                for (int i = 0; i < evictScratch.Count; i++)
                    tileCache.Remove(evictScratch[i]);
            }
        }
    }
}
