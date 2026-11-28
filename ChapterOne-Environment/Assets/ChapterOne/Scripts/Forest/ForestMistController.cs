using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Ultra-lightweight Sons-of-the-Forest-style drifting ground mist and floating forest dust motes
    /// using pure GPU instancing (2 draw calls total, zero ParticleSystem module dependency, super fast on Intel UHD).
    /// </summary>
    public sealed class ForestMistController : MonoBehaviour
    {
        public EnvironmentLighting lighting;

        const int MistCount = 24;
        const int MoteCount = 44;

        struct Particle
        {
            public Vector3 offset;
            public Vector3 velocity;
            public float size;
            public float phase;
        }

        Particle[] mists;
        Particle[] motes;
        readonly Matrix4x4[] mistMatrices = new Matrix4x4[MistCount];
        readonly Matrix4x4[] moteMatrices = new Matrix4x4[MoteCount];

        Mesh quadMesh;
        Texture2D softCircleTex;
        Material mistMat;
        Material moteMat;
        bool ready;

        void Start()
        {
            if (!lighting) lighting = FindAnyObjectByType<EnvironmentLighting>();
            BuildQuadAndTexture();
            InitParticles();
            ready = true;
        }

        void OnDestroy()
        {
            if (quadMesh) Destroy(quadMesh);
            if (mistMat) Destroy(mistMat);
            if (moteMat) Destroy(moteMat);
            if (softCircleTex) Destroy(softCircleTex);
        }

        void Update()
        {
            if (!ready || mists == null || motes == null || !quadMesh || !mistMat || !moteMat) return;
            Vector3 p = transform.position;
            float distFromCompound = new Vector2(p.x, p.z - 15f).magnitude;
            bool inForest = distFromCompound > 42f;
            bool isDark = !lighting || lighting.currentStage == AtmosphereStage.NightHorror ||
                          lighting.currentStage == AtmosphereStage.Dawn4AM ||
                          lighting.currentStage == AtmosphereStage.EveningWarm;
            if (!inForest || !isDark) return;

            float dt = Time.deltaTime;
            float t = Time.time;
            Quaternion camRot = transform.rotation;

            // 1. Low drifting ground mist wisps
            for (int i = 0; i < MistCount; i++)
            {
                ref var m = ref mists[i];
                m.offset += m.velocity * dt;
                WrapBox(ref m.offset, 18f, 1.4f, 18f);
                float pulse = 0.85f + 0.15f * Mathf.Sin(t * 0.45f + m.phase);
                Vector3 pos = new Vector3(p.x + m.offset.x, p.y - 0.85f + m.offset.y, p.z + m.offset.z);
                Quaternion rot = camRot * Quaternion.Euler(0f, 0f, m.phase * 57.3f + t * 3f);
                mistMatrices[i] = Matrix4x4.TRS(pos, rot, Vector3.one * (m.size * pulse));
            }
            Graphics.DrawMeshInstanced(quadMesh, 0, mistMat, mistMatrices, MistCount, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);

            // 2. Subtle floating night forest dust motes & spores around player beam
            Vector3 moteCenter = p + transform.forward * 4.5f;
            for (int i = 0; i < MoteCount; i++)
            {
                ref var d = ref motes[i];
                d.offset += d.velocity * dt;
                d.offset.y += Mathf.Sin(t * 1.1f + d.phase) * 0.04f * dt;
                WrapBox(ref d.offset, 8.5f, 3.2f, 8.5f);
                Vector3 pos = moteCenter + d.offset;
                moteMatrices[i] = Matrix4x4.TRS(pos, camRot, Vector3.one * d.size);
            }
            Graphics.DrawMeshInstanced(quadMesh, 0, moteMat, moteMatrices, MoteCount, null, ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);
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
            Random.InitState(20261128);
            mists = new Particle[MistCount];
            for (int i = 0; i < MistCount; i++)
            {
                mists[i] = new Particle
                {
                    offset = new Vector3(Random.Range(-18f, 18f), Random.Range(-0.5f, 1.2f), Random.Range(-18f, 18f)),
                    velocity = new Vector3(Random.Range(0.22f, 0.55f), Random.Range(-0.02f, 0.03f), Random.Range(-0.18f, 0.18f)),
                    size = Random.Range(4.8f, 9.2f),
                    phase = Random.Range(0f, Mathf.PI * 2f)
                };
            }
            motes = new Particle[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                motes[i] = new Particle
                {
                    offset = new Vector3(Random.Range(-8.5f, 8.5f), Random.Range(-1.5f, 2.5f), Random.Range(-8.5f, 8.5f)),
                    velocity = new Vector3(Random.Range(-0.12f, 0.18f), Random.Range(0.02f, 0.09f), Random.Range(-0.12f, 0.12f)),
                    size = Random.Range(0.028f, 0.068f),
                    phase = Random.Range(0f, Mathf.PI * 2f)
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

            const int size = 128;
            softCircleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ForestMistWispyCloud",
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Organic wispy cloud mist (irregular smoky puffs, NOT a round white circle!)
                    float n1 = Mathf.PerlinNoise(x * 0.055f + 3.1f, y * 0.055f + 7.4f);
                    float n2 = Mathf.PerlinNoise(x * 0.12f + 19.3f, y * 0.12f + 11.7f);
                    float wisp = n1 * 0.68f + n2 * 0.32f;
                    float radial = Mathf.Clamp01(1f - r);
                    radial = radial * radial * radial;
                    float a = Mathf.Clamp01(radial * Mathf.SmoothStep(0.22f, 0.82f, wisp));
                    softCircleTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            softCircleTex.Apply(false, true);

            var shader = Shader.Find("ThatNight/ForestMist") ?? Shader.Find("Sprites/Default");
            mistMat = new Material(shader) { name = "ForestNightMistMat", mainTexture = softCircleTex, enableInstancing = true };
            // Dark natural night-mist tone (never glows like a bright blue light behind dark tree trunks!)
            mistMat.SetColor("_Color", new Color(0.08f, 0.13f, 0.18f, 0.065f));

            moteMat = new Material(shader) { name = "ForestDustMoteMat", mainTexture = softCircleTex, enableInstancing = true };
            moteMat.SetColor("_Color", new Color(0.20f, 0.28f, 0.32f, 0.11f));
        }
    }
}
