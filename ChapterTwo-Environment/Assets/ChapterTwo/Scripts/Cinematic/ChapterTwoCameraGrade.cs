using ThatNight.ChapterOne;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Clean dedicated cinema post-processing & DoF color-grading component for Chapter 2.
    /// Uses the same CameraGrade shader as Chapter 1 without Chapter 1's debug HUD or fog override.
    /// </summary>
    public sealed class ChapterTwoCameraGrade : MonoBehaviour
    {
        public EnvironmentLighting lighting;
        public Material gradeMaterial;

        [HideInInspector] public float horrorBlend;
        [HideInInspector] public float focusDist = 10f;
        [HideInInspector] public float focusRange = 6f;
        [HideInInspector] public float bokehStrength, forestMist;
        [HideInInspector] public float warmthShift;
        [HideInInspector] public float exposure = 1.02f;
        [HideInInspector] public float flashBoost;
        [HideInInspector] public float uiBlurStrength;

        Camera cachedCam;
        Material blurMaterial;

        void Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            cachedCam = GetComponent<Camera>();
            if (cachedCam)
            {
                cachedCam.allowMSAA = false;
                cachedCam.allowHDR = false;
                cachedCam.depthTextureMode = DepthTextureMode.None;
            }
            if (!gradeMaterial)
            {
                var sh = Shader.Find("ThatNight/CameraGrade");
                if (sh) gradeMaterial = new Material(sh);
            }
        }

        void OnPreRender()
        {
            // Only enable full-scene depth prepass when Depth-of-Field bokeh is actually active!
            // Disabling DepthTextureMode.Depth during normal gameplay eliminates an entire scene render pass every frame.
            if (!cachedCam) return;
            DepthTextureMode desired = bokehStrength > 0.01f ? DepthTextureMode.Depth : DepthTextureMode.None;
            if (cachedCam.depthTextureMode != desired)
                cachedCam.depthTextureMode = desired;
        }

        void OnDestroy()
        {
            if (blurMaterial) Destroy(blurMaterial);
            blurMaterial = null;
        }

        void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            if (!gradeMaterial)
            {
                Graphics.Blit(source, target);
                return;
            }
            gradeMaterial.SetFloat("_Horror", horrorBlend);
            gradeMaterial.SetFloat("_MistStrength", bokehStrength>.01f ? forestMist : 0f);
            gradeMaterial.SetFloat("_FocusDist", focusDist);
            gradeMaterial.SetFloat("_FocusRange", focusRange);
            gradeMaterial.SetFloat("_BokehStrength", bokehStrength);
            gradeMaterial.SetFloat("_WarmthShift", warmthShift);
            gradeMaterial.SetFloat("_CinematicExposure", exposure);
            gradeMaterial.SetFloat("_FlashBoost", flashBoost);
            gradeMaterial.SetColor("_MistColor", forestMist>0 ? new Color(.115f,.17f,.225f) : RenderSettings.fogColor);
            gradeMaterial.SetColor("_MoonGlowColor", new Color(0.55f, 0.58f, 0.52f, 1f));
            gradeMaterial.SetVector("_MoonScreenPos", new Vector4(0.5f, 0.68f, 0f, 0f));

            if (uiBlurStrength <= 0.001f)
            {
                Graphics.Blit(source, target, gradeMaterial);
                return;
            }

            if (!blurMaterial)
            {
                var blurSh = Resources.Load<Shader>("ChapterTwo/MapFrostedBlur") ?? Shader.Find("ThatNight/MapFrostedBlur");
                if (blurSh) blurMaterial = new Material(blurSh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (!blurMaterial)
            {
                Graphics.Blit(source, target, gradeMaterial);
                return;
            }

            int w = source.width, h = source.height;
            int w1 = Mathf.Max(2, w / 2), h1 = Mathf.Max(2, h / 2);
            int w2 = Mathf.Max(2, w / 4), h2 = Mathf.Max(2, h / 4);
            int w3 = Mathf.Max(2, w / 8), h3 = Mathf.Max(2, h / 8);

            RenderTexture graded = RenderTexture.GetTemporary(w, h, 0, source.format);
            RenderTexture rt1 = RenderTexture.GetTemporary(w1, h1, 0, source.format);
            RenderTexture rt2 = RenderTexture.GetTemporary(w2, h2, 0, source.format);
            RenderTexture rt3 = RenderTexture.GetTemporary(w3, h3, 0, source.format);
            try
            {
                graded.filterMode = rt1.filterMode = rt2.filterMode = rt3.filterMode = FilterMode.Bilinear;
                graded.wrapMode = rt1.wrapMode = rt2.wrapMode = rt3.wrapMode = TextureWrapMode.Clamp;

                Graphics.Blit(source, graded, gradeMaterial);

                blurMaterial.SetFloat("_BlurOffset", 1.15f);
                Graphics.Blit(graded, rt1, blurMaterial, 0);
                blurMaterial.SetFloat("_BlurOffset", 1.65f);
                Graphics.Blit(rt1, rt2, blurMaterial, 0);
                blurMaterial.SetFloat("_BlurOffset", 2.15f);
                Graphics.Blit(rt2, rt3, blurMaterial, 0);

                blurMaterial.SetFloat("_BlurOffset", 1.85f);
                Graphics.Blit(rt3, rt2, blurMaterial, 1);
                blurMaterial.SetFloat("_BlurOffset", 1.45f);
                Graphics.Blit(rt2, rt1, blurMaterial, 1);

                blurMaterial.SetTexture("_OrigTex", graded);
                blurMaterial.SetFloat("_BlurMix", Mathf.Clamp01(uiBlurStrength));
                blurMaterial.SetFloat("_BlurOffset", 1.15f);
                Graphics.Blit(rt1, target, blurMaterial, 2);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt3);
                RenderTexture.ReleaseTemporary(rt2);
                RenderTexture.ReleaseTemporary(rt1);
                RenderTexture.ReleaseTemporary(graded);
            }
        }
    }
}
