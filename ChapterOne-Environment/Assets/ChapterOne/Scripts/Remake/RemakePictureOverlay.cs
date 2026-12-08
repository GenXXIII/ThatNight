using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne.Remake
{
    public enum PictureTransitionStyle
    {
        GoldLightLeak,
        WhipPanRight,
        IncenseSmokeWipe,
        ShutterBlink,
        PetalFlash,
        CrimsonSilkSwipe
    }

    /// <summary>
    /// Full-frame Cinema Picture Transition Overlay for Morning-to-Afternoon Wedding Event Gaps
    /// inside the Clayface-style Bride <-> Groom alternating staircase loop (Pic01..Pic06).
    /// Renders directly on a camera-locked unlit cinema quad (so it renders cleanly inside Play Mode,
    /// Standalone EXE, CameraGrade film grading, AND offscreen Camera.Render visual review captures!),
    /// with smooth Ken Burns zoom/pan and stylized gold/incense/crimson transition flashes.
    /// </summary>
    public sealed class RemakePictureOverlay : MonoBehaviour
    {
        readonly Dictionary<string, Texture2D> picCache = new Dictionary<string, Texture2D>();

        Texture2D activeTex;
        GameObject quadGo;
        Material quadMat;
        GameObject flashGo;
        Material flashMat;

        float elapsed;
        float duration;
        float zoomStart = 1.04f;
        float zoomEnd = 1.13f;
        Vector2 panDir = Vector2.zero;
        PictureTransitionStyle style = PictureTransitionStyle.GoldLightLeak;
        bool active;

        public bool IsShowing => active && activeTex != null;

        void EnsureQuads()
        {
            if (quadGo != null) return;
            quadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quadGo.name = "ClayfacePictureCinemaQuad";
            Destroy(quadGo.GetComponent<Collider>());
            quadGo.transform.SetParent(transform, false);
            quadMat = new Material(Shader.Find("Unlit/Texture"));
            var mr = quadGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = quadMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            quadGo.SetActive(false);

            flashGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flashGo.name = "ClayfacePictureTransitionFlash";
            Destroy(flashGo.GetComponent<Collider>());
            flashGo.transform.SetParent(transform, false);
            Shader fadeSh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            flashMat = new Material(fadeSh);
            var fmr = flashGo.GetComponent<MeshRenderer>();
            fmr.sharedMaterial = flashMat;
            fmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fmr.receiveShadows = false;
            flashGo.SetActive(false);
        }

        public void ShowPicture(string resourceName, float dur, PictureTransitionStyle transitionStyle, Vector2 pan, float zStart = 1.04f, float zEnd = 1.13f)
        {
            EnsureQuads();
            if (!picCache.TryGetValue(resourceName, out var tex) || tex == null)
            {
                tex = Resources.Load<Texture2D>($"Remake/WeddingEventPictures/{resourceName}");
                picCache[resourceName] = tex;
            }
            activeTex = tex;
            duration = Mathf.Max(0.2f, dur);
            elapsed = 0f;
            style = transitionStyle;
            panDir = pan;
            zoomStart = zStart;
            zoomEnd = zEnd;
            active = activeTex != null;

            if (active && quadMat != null)
            {
                quadMat.mainTexture = activeTex;
                quadGo.SetActive(true);
                SyncQuadToCamera();
            }
            else
            {
                Hide();
            }
        }

        public void Hide()
        {
            active = false;
            activeTex = null;
            if (quadGo) quadGo.SetActive(false);
            if (flashGo) flashGo.SetActive(false);
        }

        public void Advance(float dt)
        {
            if (!active) return;
            elapsed += dt;
            if (elapsed >= duration)
            {
                Hide();
                return;
            }
            SyncQuadToCamera();
        }

        void LateUpdate()
        {
            if (active) SyncQuadToCamera();
        }

        void SyncQuadToCamera()
        {
            if (!active || quadGo == null || activeTex == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            float dist = Mathf.Max(cam.nearClipPlane + 0.18f, 0.42f);
            float frustumH = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float frustumW = frustumH * cam.aspect;

            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float zoom = Mathf.Lerp(zoomStart, zoomEnd, Mathf.SmoothStep(0f, 1f, u));
            float imgAspect = (float)activeTex.width / Mathf.Max(1, activeTex.height);
            float quadW, quadH;
            if (cam.aspect > imgAspect)
            {
                quadW = frustumW * zoom;
                quadH = quadW / imgAspect;
            }
            else
            {
                quadH = frustumH * zoom;
                quadW = quadH * imgAspect;
            }

            float inAlpha = Mathf.Clamp01(elapsed / 0.14f);
            Vector2 panOff = panDir * (u - 0.5f) * (frustumW * 0.045f);
            if (style == PictureTransitionStyle.WhipPanRight && elapsed < 0.16f)
                panOff.x += (1f - inAlpha) * frustumW * 0.16f;

            quadGo.transform.position = cam.transform.position
                + cam.transform.forward * dist
                + cam.transform.right * panOff.x
                + cam.transform.up * panOff.y;
            quadGo.transform.rotation = cam.transform.rotation;
            quadGo.transform.localScale = new Vector3(quadW, quadH, 1f);

            // Subtle crisp entry/exit transition flash ONLY in first & last 0.14s (mid-shot 100% pure!)
            float flashPeak = Mathf.Max(
                elapsed < 0.14f ? Mathf.Sin((elapsed / 0.14f) * Mathf.PI) : 0f,
                (duration - elapsed) < 0.14f ? Mathf.Sin(((duration - elapsed) / 0.14f) * Mathf.PI) : 0f
            );
            if (flashGo != null && flashMat != null)
            {
                if (flashPeak > 0.02f)
                {
                    flashGo.SetActive(true);
                    flashGo.transform.position = cam.transform.position + cam.transform.forward * (dist - 0.015f);
                    flashGo.transform.rotation = cam.transform.rotation;
                    flashGo.transform.localScale = new Vector3(frustumW * 1.1f, frustumH * 1.1f, 1f);
                    Color fc = style switch
                    {
                        PictureTransitionStyle.GoldLightLeak    => new Color(1.0f, 0.80f, 0.36f, flashPeak * 0.34f),
                        PictureTransitionStyle.IncenseSmokeWipe => new Color(0.95f, 0.92f, 0.85f, flashPeak * 0.36f),
                        PictureTransitionStyle.PetalFlash       => new Color(1.0f, 0.92f, 0.62f, flashPeak * 0.34f),
                        PictureTransitionStyle.CrimsonSilkSwipe => new Color(0.68f, 0.10f, 0.14f, flashPeak * 0.40f),
                        PictureTransitionStyle.ShutterBlink     => new Color(0.02f, 0.01f, 0.01f, flashPeak * 0.56f),
                        _                                       => new Color(1.0f, 0.88f, 0.62f, flashPeak * 0.25f),
                    };
                    flashMat.color = fc;
                }
                else
                {
                    flashGo.SetActive(false);
                }
            }
        }

        // Kept as lightweight no-op for UI bridge compatibility (now rendered directly on camera quad!)
        public void DrawInsideLetterbox(Rect viewRect) { }
    }
}
