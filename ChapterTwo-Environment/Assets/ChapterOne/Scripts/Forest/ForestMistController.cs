using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// GPU-instanced two-tier volumetric-feel drifting moonlit mist + night dust motes
    /// (3 draw calls total, zero ParticleSystem overhead, depth-softened via ThatNight/ForestMist).
    /// Active in BOTH the Forest Nightmare (full density in trees, lighter in the open clear spot)
    /// and Chapter One outdoors (pre-dawn / evening / horror mist, automatically cleared inside the house).
    /// </summary>
    public sealed class ForestMistController : MonoBehaviour
    {
        public EnvironmentLighting lighting;

        const int GroundMistCount = 44;
        const int CanopyMistCount = 26;
        const int MoteCount = 44;

        struct Particle
        {
            public Vector3 offset;
            public Vector3 velocity;
            public float size;
            public float aspectY;
            public float phase;
            public float rotSpeed;
        }

        Particle[] groundMists;
        Particle[] canopyMists;
        Particle[] motes;
        readonly Matrix4x4[] groundMatrices = new Matrix4x4[GroundMistCount];
        readonly Matrix4x4[] canopyMatrices = new Matrix4x4[CanopyMistCount];
        readonly Matrix4x4[] moteMatrices = new Matrix4x4[MoteCount];

        Mesh quadMesh;
        Texture2D wispyCloudTex;
        Material groundMistMat;
        Material canopyMistMat;
        Material moteMat;
        ForestExploration explorer;
        float smoothedClearing;
        float smoothedIndoor;
        bool ready;

        public static bool IsInsideMainHouse(Vector3 worldPos, float margin = 0.6f)
        {
            Vector3 local = SiteLayout.HouseLocal(worldPos);
            return Mathf.Abs(local.x) <= SiteLayout.HouseWidth * 0.5f + margin &&
                   Mathf.Abs(local.z) <= SiteLayout.HouseDepth * 0.5f + margin &&
                   local.y >= 1.5f && local.y <= 7.2f;
        }

        void Start()
        {
            if (!lighting) lighting = FindAnyObjectByType<EnvironmentLighting>();
            explorer = GetComponent<ForestExploration>();
            var cam = GetComponent<Camera>();
            if (cam) cam.depthTextureMode |= DepthTextureMode.Depth;

            BuildQuadAndTexture();
            InitParticles();
            ready = true;
        }

        void OnDestroy()
        {
            if (quadMesh) Destroy(quadMesh);
            if (groundMistMat) Destroy(groundMistMat);
            if (canopyMistMat) Destroy(canopyMistMat);
            if (moteMat) Destroy(moteMat);
            if (wispyCloudTex) Destroy(wispyCloudTex);
        }

        void Update()
        {
            if (!ready || groundMists == null || canopyMists == null || motes == null ||
                !quadMesh || !groundMistMat || !canopyMistMat || !moteMat)
                return;

            if (!lighting) lighting = FindAnyObjectByType<EnvironmentLighting>();
            if (!explorer) explorer = GetComponent<ForestExploration>();

            AtmosphereStage stage = lighting ? lighting.currentStage : AtmosphereStage.NightHorror;
            // Skip thick mist during bright afternoon wedding ceremony
            if (stage == AtmosphereStage.AfternoonCelebration) return;

            Vector3 p = transform.position;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float t = Time.time;

            bool inNightmare = ChapterOneDirector.Instance != null &&
                               ChapterOneDirector.Instance.currentScene == GameScene.Scene00_ForestNightmare;
            float targetClearing = (inNightmare && explorer != null) ? Mathf.Clamp01(explorer.ClearingBlend) : 0f;
            smoothedClearing = Mathf.MoveTowards(smoothedClearing, targetClearing, dt * 0.7f);

            bool playerIndoors = !inNightmare && IsInsideMainHouse(p, margin: 0.25f);
            smoothedIndoor = Mathf.MoveTowards(smoothedIndoor, playerIndoors ? 1f : 0f, dt * 1.8f);

            // Base mist intensity & palette per time-of-day stage
            float stageStrength;
            Color mistTint;
            Color moonGlow;
            switch (stage)
            {
                case AtmosphereStage.NightHorror:
                    // Alan Wake 2-style cold moonlit teal-blue horror mist:
                    // Full lush mist inside dense trees -> smoothly lowered (~32%) in the open clear spot!
                    stageStrength = inNightmare ? Mathf.Lerp(1.0f, 0.32f, smoothedClearing) : 0.88f;
                    mistTint = new Color(0.24f, 0.42f, 0.50f, 1f);
                    moonGlow = new Color(0.58f, 0.86f, 0.96f, 1f);
                    break;

                case AtmosphereStage.Dawn4AM:
                    // Cool pre-dawn Cambodian village mist across compound & trees (cleanly lowered indoors)
                    stageStrength = 0.70f;
                    mistTint = new Color(0.26f, 0.42f, 0.52f, 1f);
                    moonGlow = new Color(0.54f, 0.78f, 0.92f, 1f);
                    break;

                case AtmosphereStage.EveningWarm:
                    stageStrength = 0.42f;
                    mistTint = new Color(0.28f, 0.30f, 0.38f, 1f);
                    moonGlow = new Color(0.68f, 0.56f, 0.46f, 1f);
                    break;

                case AtmosphereStage.MorningPeaceful:
                default:
                    stageStrength = 0.24f;
                    mistTint = new Color(0.56f, 0.66f, 0.70f, 1f);
                    moonGlow = new Color(0.88f, 0.92f, 0.86f, 1f);
                    break;
            }

            // Gently attenuate when player is inside house rooms (exterior mist still visible out windows!)
            float indoorAtten = Mathf.Lerp(1f, 0.22f, smoothedIndoor);
            float finalStrength = stageStrength * indoorAtten;
            if (finalStrength <= 0.01f) return;

            Vector3 moonDir = (lighting && lighting.key) ? lighting.key.transform.forward : new Vector3(-0.5f, -0.32f, -0.8f).normalized;

            Color groundCol = new Color(mistTint.r, mistTint.g, mistTint.b, 0.085f * finalStrength);
            Color canopyCol = new Color(mistTint.r * 0.92f, mistTint.g * 0.98f, mistTint.b * 1.04f, 0.058f * finalStrength);
            Color moteCol = new Color(moonGlow.r, moonGlow.g, moonGlow.b, 0.09f * finalStrength);

            groundMistMat.SetColor("_Color", groundCol);
            groundMistMat.SetColor("_MoonColor", moonGlow);
            groundMistMat.SetVector("_MoonDir", moonDir);

            canopyMistMat.SetColor("_Color", canopyCol);
            canopyMistMat.SetColor("_MoonColor", moonGlow);
            canopyMistMat.SetVector("_MoonDir", moonDir);

            moteMat.SetColor("_Color", moteCol);
            moteMat.SetColor("_MoonColor", moonGlow);
            moteMat.SetVector("_MoonDir", moonDir);

            Quaternion camRot = transform.rotation;
            // Anchor ground mist height to actual terrain/compound elevation under player
            float floorY = p.y - ForestExploration.StandingEyeHeight;

            // 1. Low ground-hugging drifting mist sheets (weaves around grass, tree roots, and village yard)
            int groundDrawn = 0;
            for (int i = 0; i < GroundMistCount; i++)
            {
                ref var m = ref groundMists[i];
                m.offset += m.velocity * dt;
                WrapBox(ref m.offset, 34f, 1.6f, 34f);

                Vector3 pos = new Vector3(p.x + m.offset.x, floorY + 1.15f + m.offset.y, p.z + m.offset.z);
                if (!inNightmare && IsInsideMainHouse(pos, margin: 1.6f)) continue;

                float pulse = 0.88f + 0.12f * Mathf.Sin(t * 0.36f + m.phase);
                Quaternion rot = camRot * Quaternion.Euler(0f, 0f, m.phase * 57.3f + t * m.rotSpeed);
                Vector3 scl = new Vector3(m.size * pulse, m.size * m.aspectY * pulse, 1f);
                groundMatrices[groundDrawn++] = Matrix4x4.TRS(pos, rot, scl);
            }
            if (groundDrawn > 0)
                Graphics.DrawMeshInstanced(quadMesh, 0, groundMistMat, groundMatrices, groundDrawn, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);

            // 2. Mid-canopy moonlit haze banks (weaves between upper tree trunks & silhouettes!)
            int canopyDrawn = 0;
            for (int i = 0; i < CanopyMistCount; i++)
            {
                ref var c = ref canopyMists[i];
                c.offset += c.velocity * dt;
                WrapBox(ref c.offset, 50f, 4.5f, 50f);

                Vector3 pos = new Vector3(p.x + c.offset.x, floorY + 6.8f + c.offset.y, p.z + c.offset.z);
                if (!inNightmare && IsInsideMainHouse(pos, margin: 3.5f)) continue;

                float pulse = 0.90f + 0.10f * Mathf.Sin(t * 0.24f + c.phase);
                Quaternion rot = camRot * Quaternion.Euler(0f, 0f, c.phase * 57.3f + t * c.rotSpeed);
                Vector3 scl = new Vector3(c.size * pulse, c.size * c.aspectY * pulse, 1f);
                canopyMatrices[canopyDrawn++] = Matrix4x4.TRS(pos, rot, scl);
            }
            if (canopyDrawn > 0)
                Graphics.DrawMeshInstanced(quadMesh, 0, canopyMistMat, canopyMatrices, canopyDrawn, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);

            // 3. Subtle floating night dust motes catching moonlight (only outdoors in dark stages)
            if (stage == AtmosphereStage.NightHorror || stage == AtmosphereStage.Dawn4AM)
            {
                Vector3 moteCenter = p + transform.forward * 5.0f;
                int motesDrawn = 0;
                for (int i = 0; i < MoteCount; i++)
                {
                    ref var d = ref motes[i];
                    d.offset += d.velocity * dt;
                    d.offset.y += Mathf.Sin(t * 1.05f + d.phase) * 0.04f * dt;
                    WrapBox(ref d.offset, 9.5f, 3.4f, 9.5f);
                    Vector3 pos = moteCenter + d.offset;
                    if (!inNightmare && IsInsideMainHouse(pos, margin: 0.4f)) continue;
                    moteMatrices[motesDrawn++] = Matrix4x4.TRS(pos, camRot, Vector3.one * d.size);
                }
                if (motesDrawn > 0)
                    Graphics.DrawMeshInstanced(quadMesh, 0, moteMat, moteMatrices, motesDrawn, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);
            }
        }

        static void WrapBox(ref Vector3 v, float hx, float hy, float hz)
        {
            if (v.x > hx) v.x -= hx * 2f; else if (v.x < -hx) v.x += hx * 2f;
            if (v.y > hy) v.y -= hy * 2f; else if (v.y < -hy) v.y += hy * 2f;
            if (v.z > hz) v.z -= hz * 2f; else if (v.z < -hz) v.z += hz * 2f;
        }

        void InitParticles()
        {
            var prev = Random.state;
            Random.InitState(20261201);

            groundMists = new Particle[GroundMistCount];
            for (int i = 0; i < GroundMistCount; i++)
            {
                groundMists[i] = new Particle
                {
                    offset = new Vector3(Random.Range(-34f, 34f), Random.Range(-0.9f, 1.5f), Random.Range(-34f, 34f)),
                    velocity = new Vector3(Random.Range(0.28f, 0.72f), Random.Range(-0.02f, 0.025f), Random.Range(-0.22f, 0.24f)),
                    size = Random.Range(9.0f, 16.5f),
                    aspectY = Random.Range(0.46f, 0.68f), // Wide horizontal low mist sheets!
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    rotSpeed = Random.Range(-1.8f, 1.8f)
                };
            }

            canopyMists = new Particle[CanopyMistCount];
            for (int i = 0; i < CanopyMistCount; i++)
            {
                canopyMists[i] = new Particle
                {
                    offset = new Vector3(Random.Range(-50f, 50f), Random.Range(-3.5f, 4.2f), Random.Range(-50f, 50f)),
                    velocity = new Vector3(Random.Range(0.18f, 0.48f), Random.Range(-0.015f, 0.015f), Random.Range(-0.16f, 0.16f)),
                    size = Random.Range(17.0f, 29.0f),
                    aspectY = Random.Range(0.58f, 0.85f),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    rotSpeed = Random.Range(-1.1f, 1.1f)
                };
            }

            motes = new Particle[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                motes[i] = new Particle
                {
                    offset = new Vector3(Random.Range(-9.5f, 9.5f), Random.Range(-1.6f, 2.8f), Random.Range(-9.5f, 9.5f)),
                    velocity = new Vector3(Random.Range(-0.10f, 0.16f), Random.Range(0.02f, 0.08f), Random.Range(-0.10f, 0.10f)),
                    size = Random.Range(0.026f, 0.062f),
                    aspectY = 1f,
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    rotSpeed = 0f
                };
            }

            Random.state = prev;
        }

        void BuildQuadAndTexture()
        {
            quadMesh = new Mesh { name = "ForestMistQuad" };
            quadMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            };
            quadMesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            quadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quadMesh.RecalculateNormals();
            quadMesh.RecalculateBounds();

            // 256x256 3-octave wispy organic volumetric mist cloud (silky feathered edges -> zero hard borders!)
            const int size = 256;
            wispyCloudTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ForestVolumetricMistCloud",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float n1 = Mathf.PerlinNoise(x * 0.022f + 2.7f, y * 0.022f + 6.3f);
                    float n2 = Mathf.PerlinNoise(x * 0.052f + 17.4f, y * 0.052f + 11.1f);
                    float n3 = Mathf.PerlinNoise(x * 0.105f + 31.8f, y * 0.105f + 23.5f);
                    float fbm = n1 * 0.56f + n2 * 0.30f + n3 * 0.14f;
                    float radial = Mathf.Clamp01(1f - r);
                    radial = radial * radial * (3f - 2f * radial);
                    radial *= radial; // ultra-feathered perimeter
                    float a = Mathf.Clamp01(radial * Mathf.SmoothStep(0.18f, 0.84f, fbm));
                    wispyCloudTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            wispyCloudTex.Apply(false, true);

            var shader = Shader.Find("ThatNight/ForestMist") ?? Shader.Find("Sprites/Default");

            groundMistMat = new Material(shader) { name = "ForestGroundMistMat", mainTexture = wispyCloudTex, enableInstancing = true };
            groundMistMat.SetFloat("_SoftFactor", 0.32f);
            groundMistMat.SetFloat("_NearFadeStart", 2.2f);
            groundMistMat.SetFloat("_NearFadeEnd", 8.5f);

            canopyMistMat = new Material(shader) { name = "ForestCanopyMistMat", mainTexture = wispyCloudTex, enableInstancing = true };
            canopyMistMat.SetFloat("_SoftFactor", 0.18f);
            canopyMistMat.SetFloat("_NearFadeStart", 5.5f);
            canopyMistMat.SetFloat("_NearFadeEnd", 16.0f);

            moteMat = new Material(shader) { name = "ForestDustMoteMat", mainTexture = wispyCloudTex, enableInstancing = true };
            moteMat.SetFloat("_SoftFactor", 1.8f);
            moteMat.SetFloat("_NearFadeStart", 0.5f);
            moteMat.SetFloat("_NearFadeEnd", 2.0f);
        }
    }
}
