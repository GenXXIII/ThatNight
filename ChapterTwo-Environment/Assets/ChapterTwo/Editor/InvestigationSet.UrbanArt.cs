using System.IO;
using UnityEditor;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        const string UrbanTexDir = "Assets/ChapterTwo/Resources/ChapterTwo/Textures/";

        struct UrbanPalette
        {
            public Material asphalt;
            public Material paver;
            public Material curb;
            public Material precast;
            public Material precastDark;
            public Material whiteTrim;
            public Material fasciaDark;
            public Material curtainGlass;
            public Material lobbyGlass;
            public Material interiorWall;
            public Material interiorSlab;
            public Material atriumLit;
            public Material lawn;
            public Material ironFence;
            public Material drainGrate;
            public Material warmLight;
            public Material coolLight;
            public Material chrome;
            public Material darkGlass;
        }

        static UrbanPalette urban;

        static void EnsureUrbanAssets()
        {
            GenerateUrbanTexturesIfMissing();
            urban = new UrbanPalette
            {
                asphalt = MakeUrbanMat("HQ Asphalt Plaza", "ffffff", .26f, .05f, "HQ_AsphaltPlaza", 16f, 16f),
                paver = MakeUrbanMat("HQ Concrete Paver", "efefe9", .22f, .02f, "HQ_ConcretePaver", 8f, 8f),
                curb = MakeUrbanMat("HQ Concrete Curb", "ddddda", .20f, .02f, "HQ_ConcretePaver", 2f, 2f),
                precast = MakeUrbanMat("HQ Precast Stone", "e9ecf0", .28f, .04f, "HQ_PrecastStone", 3f, 2f),
                precastDark = MakeUrbanMat("HQ Precast Slate", "9aa2ac", .30f, .06f, "HQ_PrecastStone", 2f, 2f),
                whiteTrim = MakeUrbanMat("HQ Architectural White", "f4f6f8", .46f, .10f, "HQ_PrecastStone", 1f, 1f),
                fasciaDark = MakeUrbanMat("HQ Charcoal Fascia", "20262e", .42f, .36f),
                curtainGlass = MakeTransparentGlassMat("HQ Curtain Glass", new Color(.22f, .44f, .58f, .58f), .94f, .42f, "HQ_CurtainGlass"),
                lobbyGlass = MakeTransparentGlassMat("HQ Lobby Glass", new Color(.24f, .40f, .52f, .42f), .95f, .36f, null),
                interiorWall = MakeUrbanMat("HQ Interior Wall", "2d353e", .16f, .04f),
                interiorSlab = MakeUrbanMat("HQ Interior Ceiling", "b8c2cc", .20f, .04f),
                atriumLit = MakeUrbanMat("HQ Atrium Glow", "f0f6ff", .30f, 0f, null, 1f, 1f, 1.85f),
                lawn = MakeUrbanMat("HQ Manicured Lawn", "ffffff", .07f, 0f, "HQ_ManicuredLawn", 8f, 8f),
                ironFence = MakeUrbanMat("HQ Wrought Iron", "1a1e23", .50f, .56f),
                drainGrate = MakeUrbanMat("HQ Drain Grate", "b8bec4", .38f, .48f, "HQ_DrainGrate", 6f, 1f),
                warmLight = MakeUrbanMat("HQ Warm Fixture", "ffdfa8", .25f, 0f, null, 1f, 1f, 1.55f),
                coolLight = MakeUrbanMat("HQ Office Ceiling Light", "e4f4ff", .28f, 0f, null, 1f, 1f, 1.55f),
                chrome = MakeUrbanMat("HQ Brushed Chrome", "d5dce2", .88f, .86f),
                darkGlass = MakeUrbanMat("HQ Architectural Glass Dark", "233849", .92f, .52f),
            };
        }

        static Material MakeUrbanMat(string name, string hex, float smooth, float metal = 0f, string tex = null, float repeatX = 1f, float repeatY = 1f, float emission = 0f)
        {
            string path = Art + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !m;
            if (created) m = new Material(Shader.Find("Standard")) { name = name };
            else m.shader = Shader.Find("Standard");
            m.SetFloat("_Mode", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            m.SetInt("_ZWrite", 1);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = -1;
            m.color = ColorOf(hex);
            m.enableInstancing = true;
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(UrbanTexDir + tex + ".png");
                if (t)
                {
                    m.mainTexture = t;
                    m.mainTextureScale = new Vector2(repeatX, repeatY);
                }
            }
            else m.mainTexture = null;
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * emission);
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static Material MakeTransparentGlassMat(string name, Color tint, float smooth, float metal, string tex)
        {
            string path = Art + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !m;
            if (created) m = new Material(Shader.Find("Standard")) { name = name };
            else m.shader = Shader.Find("Standard");
            m.SetFloat("_Mode", 3f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            m.color = tint;
            m.enableInstancing = true;
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(UrbanTexDir + tex + ".png");
                if (t) { m.mainTexture = t; m.mainTextureScale = Vector2.one; }
            }
            else m.mainTexture = null;
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static Material EnsureDaytimeSkyMaterial()
        {
            string path = Art + "PhnomPenhDaySky.mat";
            var shader = Shader.Find("ThatNight/ChapterTwoSky")
                ?? AssetDatabase.LoadAssetAtPath<Shader>(Art + "ChapterTwoSky.shader")
                ?? SharedMat("Village sky").shader;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !m;
            if (created) m = new Material(shader) { name = "PhnomPenhDaySky" };
            else m.shader = shader;
            m.SetFloat("_Day", 0.98f);
            if (created) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            return m;
        }

        static void GenerateUrbanTexturesIfMissing()
        {
            bool anyWritten = false;
            anyWritten |= WriteProceduralTexture("HQ_AsphaltPlaza.png", 512, GenAsphalt);
            anyWritten |= WriteProceduralTexture("HQ_ConcretePaver.png", 512, GenConcretePaver);
            anyWritten |= WriteProceduralTexture("HQ_PrecastStone.png", 512, GenPrecastStone);
            anyWritten |= WriteProceduralTexture("HQ_ManicuredLawn.png", 512, GenManicuredLawn);
            anyWritten |= WriteProceduralTexture("HQ_CurtainGlass.png", 512, GenCurtainGlass);
            anyWritten |= WriteProceduralTexture("HQ_DrainGrate.png", 256, GenDrainGrate);
            if (anyWritten) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        static bool WriteProceduralTexture(string filename, int size, System.Func<float, float, int, int, Color> sampler)
        {
            string assetPath = UrbanTexDir + filename;
            string fullPath = System.IO.Path.GetFullPath(assetPath);
            if (File.Exists(fullPath)) return false;

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath));
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    pixels[y * size + x] = (Color32)sampler(u, v, x, y);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 4;
                imp.maxTextureSize = size;
                imp.SaveAndReimport();
            }
            return true;
        }

        static float Hash2(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
        }

        static float TileNoise(float u, float v, int period, int seed)
        {
            float fx = u * period;
            float fy = v * period;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int ix0 = ((x0 % period) + period) % period;
            int iy0 = ((y0 % period) + period) % period;
            int ix1 = (ix0 + 1) % period;
            int iy1 = (iy0 + 1) % period;
            float a = Mathf.Lerp(Hash2(ix0, iy0, seed), Hash2(ix1, iy0, seed), tx);
            float b = Mathf.Lerp(Hash2(ix0, iy1, seed), Hash2(ix1, iy1, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        static Color GenAsphalt(float u, float v, int x, int y)
        {
            float broad = TileNoise(u, v, 6, 11) * 0.55f + TileNoise(u, v, 14, 23) * 0.45f;
            float grain = Hash2(x, y, 37) * 0.085f + TileNoise(u, v, 64, 41) * 0.055f;
            float baseV = 0.25f + (broad - 0.5f) * 0.09f + (grain - 0.07f);
            return new Color(baseV * 0.98f, baseV * 1.00f, baseV * 1.04f, 1f);
        }

        static Color GenConcretePaver(float u, float v, int x, int y)
        {
            float broad = TileNoise(u, v, 5, 51) * 0.6f + TileNoise(u, v, 16, 67) * 0.4f;
            float speck = (Hash2(x, y, 71) - 0.5f) * 0.045f;
            float cellU = (u * 2f) % 1f;
            float cellV = (v * 2f) % 1f;
            bool seam = cellU < 0.016f || cellV < 0.016f;
            bool edgeBevel = !seam && (cellU < 0.032f || cellV < 0.032f);
            float c = 0.74f + (broad - 0.5f) * 0.10f + speck;
            if (seam) c *= 0.64f;
            else if (edgeBevel) c *= 1.04f;
            return new Color(c * 1.00f, c * 0.99f, c * 0.96f, 1f);
        }

        static Color GenPrecastStone(float u, float v, int x, int y)
        {
            float broad = TileNoise(u, v, 4, 83) * 0.65f + TileNoise(u, v, 12, 89) * 0.35f;
            float fine = (Hash2(x, y, 97) - 0.5f) * 0.035f;
            float row = (v * 4f) % 1f;
            float col = (u * 2f) % 1f;
            bool hJoint = row < 0.022f;
            bool vJoint = col < 0.012f;
            float shade = 0.80f + (broad - 0.5f) * 0.08f + fine;
            if (hJoint) shade *= 0.66f;
            else if (vJoint) shade *= 0.76f;
            else if (row > 0.96f) shade *= 0.94f;
            return new Color(shade * 0.98f, shade * 0.99f, shade * 1.01f, 1f);
        }

        static Color GenManicuredLawn(float u, float v, int x, int y)
        {
            float patch = TileNoise(u, v, 6, 101) * 0.6f + TileNoise(u, v, 18, 107) * 0.4f;
            float blade = TileNoise(u, v, 64, 113) * 0.5f + Hash2(x, y, 127) * 0.5f;
            float stripe = Mathf.Sin(u * Mathf.PI * 4f) * 0.03f;
            float r = 0.24f + patch * 0.11f + blade * 0.06f + stripe;
            float g = 0.39f + patch * 0.14f + blade * 0.08f + stripe * 1.2f;
            float b = 0.15f + patch * 0.06f + blade * 0.04f;
            return new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
        }

        static Color GenCurtainGlass(float u, float v, int x, int y)
        {
            float skyGrad = Mathf.SmoothStep(0.05f, 0.95f, v);
            float cloud = TileNoise(u * 0.8f + v * 0.25f, v * 0.7f, 4, 139);
            float sheen = Mathf.SmoothStep(0.42f, 0.82f, cloud) * (0.30f + 0.48f * skyGrad);
            float r = 0.38f + skyGrad * 0.24f + sheen * 0.24f;
            float g = 0.58f + skyGrad * 0.24f + sheen * 0.22f;
            float b = 0.72f + skyGrad * 0.20f + sheen * 0.18f;
            return new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
        }

        static Color GenDrainGrate(float u, float v, int x, int y)
        {
            float slot = (u * 14f) % 1f;
            float cross = (v * 3f) % 1f;
            bool bar = slot < 0.36f || cross < 0.14f || v < 0.08f || v > 0.92f;
            float grit = (Hash2(x, y, 191) - 0.5f) * 0.06f;
            float val = bar ? 0.34f + grit : 0.08f + grit * 0.4f;
            return new Color(val, val * 1.01f, val * 1.04f, 1f);
        }

        static void BuildCampusBollardLight(Transform parent, V pos)
        {
            var b = Group("Path bollard", pos, parent);
            Drum("Post", new V(0f, .42f, 0f), .16f, .84f, urban.fasciaDark, b);
            Drum("Lens", new V(0f, .76f, 0f), .15f, .12f, urban.warmLight, b);
            Drum("Cap", new V(0f, .85f, 0f), .17f, .05f, urban.fasciaDark, b);
        }

        static void BuildOrganicHedge(Transform parent, V start, V end, int count, float scale = .62f)
        {
            for (int i = 0; i < count; i++)
            {
                float u = count <= 1 ? .5f : i / (float)(count - 1);
                V p = V.Lerp(start, end, u);
                plants.SpawnShrub(parent, "Landscape hedge", p, scale * (0.90f + 0.18f * ((i * 7) % 3) * .5f), (i * 73f) % 360f);
            }
        }
    }
}
