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
        [HideInInspector] public float bokehStrength;
        [HideInInspector] public float warmthShift;
        [HideInInspector] public float exposure = 1.02f;
        [HideInInspector] public float flashBoost;

        Camera cachedCam;

        void Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            cachedCam = GetComponent<Camera>();
            if (cachedCam) cachedCam.depthTextureMode |= DepthTextureMode.Depth;
            if (!gradeMaterial)
            {
                var sh = Shader.Find("ThatNight/CameraGrade");
                if (sh) gradeMaterial = new Material(sh);
            }
        }

        void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            if (!gradeMaterial)
            {
                Graphics.Blit(source, target);
                return;
            }
            gradeMaterial.SetFloat("_Horror", horrorBlend);
            gradeMaterial.SetFloat("_MistStrength", 0f);
            gradeMaterial.SetFloat("_FocusDist", focusDist);
            gradeMaterial.SetFloat("_FocusRange", focusRange);
            gradeMaterial.SetFloat("_BokehStrength", bokehStrength);
            gradeMaterial.SetFloat("_WarmthShift", warmthShift);
            gradeMaterial.SetFloat("_CinematicExposure", exposure);
            gradeMaterial.SetFloat("_FlashBoost", flashBoost);
            gradeMaterial.SetColor("_MistColor", RenderSettings.fogColor);
            gradeMaterial.SetColor("_MoonGlowColor", new Color(0.55f, 0.58f, 0.52f, 1f));
            gradeMaterial.SetVector("_MoonScreenPos", new Vector4(0.5f, 0.68f, 0f, 0f));
            Graphics.Blit(source, target, gradeMaterial);
        }
    }
}
