using System;
using System.IO;
using ThatNight.ChapterOne;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Chapter 2 Cinema Camera Rig: 35mm full-frame focal lengths (24mm..100mm),
    /// smooth Bezier/orbit tracking, organic Steadicam breathing, car road vibration,
    /// damped shock impulses, and 1280x720 automated PNG review frame capture with
    /// letterbox bars + shaped Khmer & English subtitles stamped cleanly onto every frame.
    /// </summary>
    public sealed class ChapterTwoCameraRig
    {
        public readonly Camera Cam;
        public readonly ChapterTwoCameraGrade Grade;
        readonly float origFov;
        readonly float origNear;

        public bool CaptureFramesEnabled;
        public string CaptureOutputDir;

        bool snapNext = true;
        Quaternion prevRot = Quaternion.identity;
        float prevTime = -1f;
        float impulseAmp, impulseRoll, impulseStart = -99f;

        public ChapterTwoCameraRig(Camera cam, ChapterTwoCameraGrade grade)
        {
            Cam = cam;
            Grade = grade;
            origFov = cam ? cam.fieldOfView : 60f;
            origNear = cam ? cam.nearClipPlane : 0.1f;
            if (Cam)
            {
                Cam.depthTextureMode |= DepthTextureMode.Depth;
                Cam.nearClipPlane = 0.05f;
            }
            if (Grade)
            {
                Grade.horrorBlend = 0f;
                Grade.bokehStrength = 0f;
                Grade.warmthShift = 0f;
                Grade.exposure = 1.02f;
                Grade.flashBoost = 0f;
            }
        }

        public void Restore()
        {
            if (Cam) { Cam.fieldOfView = origFov; Cam.nearClipPlane = origNear; }
            if (Grade)
            {
                Grade.bokehStrength = 0f;
                Grade.warmthShift = 0f;
                Grade.exposure = 1f;
                Grade.flashBoost = 0f;
                Grade.uiBlurStrength = 0f;
                Grade.horrorBlend = 0.12f;
            }
        }

        public static float FocalLengthToFov(float focalMm)
            => Mathf.Clamp(2f * Mathf.Atan(24f / (2f * Mathf.Max(14f, focalMm))) * Mathf.Rad2Deg, 16f, 78f);

        public void SetLens(float focalMm, float focusDist = 6f, float focusRange = 4.5f, float bokeh = 0f)
        {
            if (Cam) Cam.fieldOfView = FocalLengthToFov(focalMm);
            if (Grade)
            {
                Grade.focusDist = Mathf.Max(0.25f, focusDist);
                Grade.focusRange = Mathf.Max(0.25f, focusRange);
                Grade.bokehStrength = Mathf.Clamp01(bokeh);
            }
        }

        public void SetLensTrack(float focalMm, Vector3 eye, Vector3 subject, float focusRange = 2.4f, float bokeh = 0.28f)
            => SetLens(focalMm, Vector3.Distance(eye, subject), focusRange, bokeh);

        public void SetGrade(float horrorBlend, float warmthShift, float exposure = 1.02f, float flashBoost = 0f)
        {
            if (!Grade) return;
            Grade.horrorBlend = Mathf.Clamp01(horrorBlend);
            Grade.warmthShift = Mathf.Clamp(warmthShift, -1f, 1f);
            Grade.exposure = Mathf.Clamp(exposure, 0.5f, 1.8f);
            Grade.flashBoost = Mathf.Clamp01(flashBoost);
        }

        public void TriggerImpulse(float posMeters = 0.032f, float rollDeg = 1.8f)
        {
            impulseAmp = Mathf.Max(impulseAmp*Mathf.Exp(-6.2f*Mathf.Max(0,Time.time-impulseStart)),posMeters);
            impulseRoll = rollDeg;
            impulseStart = Time.time;
        }

        public void ForceSnapNextFrame() => snapNext = true;

        public void SetPose(Vector3 baseEye, Vector3 lookTarget, float time, float swayAmp = 0.008f, float rollAmp = 0.16f, float dutchDeg = 0f, float roadVibAmp = 0f)
        {
            if (!Cam) return;
            float nx = (Mathf.PerlinNoise(time * 0.42f, 1.7f) - 0.5f) * 1.4f;
            float ny = (Mathf.PerlinNoise(3.1f, time * 0.46f) - 0.5f) * 1.4f;
            float nr = (Mathf.PerlinNoise(time * 0.36f, 21.8f) - 0.5f) * 1.5f;

            Vector3 vib = roadVibAmp > 0.0001f
                ? new Vector3(Mathf.Sin(time * 19f) * roadVibAmp * 0.4f, Mathf.Sin(time * 27f) * roadVibAmp, 0f)
                : Vector3.zero;

            Vector3 impOff = Vector3.zero;
            float impRoll = 0f;
            float impDt = time - impulseStart;
            if (impDt >= 0f && impDt < 0.9f)
            {
                float env = Mathf.Exp(-6.2f * impDt);
                impOff = new Vector3(Mathf.Sin(impDt * 30f) * impulseAmp * env, Mathf.Cos(impDt * 24f) * impulseAmp * env, 0f);
                impRoll = Mathf.Sin(impDt * 22f) * impulseRoll * env;
            }

            Vector3 axis=lookTarget-baseEye;
            Quaternion basis=axis.sqrMagnitude>.0001f?Quaternion.LookRotation(axis):Cam.transform.rotation;
            Vector3 drift=new Vector3(nx*swayAmp,ny*swayAmp*.7f,0);
            Vector3 eye=baseEye+basis*(drift+vib+impOff);
            Vector3 dir = lookTarget - eye;
            if (dir.sqrMagnitude < 1e-4f) dir = Cam.transform.forward;
            Quaternion rawRot = Quaternion.LookRotation(dir.normalized);

            float frameDt = prevTime >= 0f ? Mathf.Clamp(time - prevTime, 0.001f, 0.05f) : 0.016f;
            prevTime = time;
            Quaternion rot;
            if (snapNext)
            {
                snapNext = false;
                rot = rawRot;
            }
            else
            {
                // Catch up smoothly through a whip-pan instead of snapping at an angular threshold.
                float follow=Mathf.Lerp(14,32,Mathf.InverseLerp(3,35,Quaternion.Angle(prevRot,rawRot)));
                rot = Quaternion.Slerp(prevRot,rawRot,1f-Mathf.Exp(-follow*frameDt));
            }
            prevRot = rot;
            Cam.transform.SetPositionAndRotation(eye, rot * Quaternion.Euler(0f, 0f, dutchDeg + nr * rollAmp + impRoll));
        }

        public static Vector3 EvalBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = Mathf.Clamp01(t), inv = 1f - u;
            return inv * inv * p0 + 2f * inv * u * p1 + u * u * p2;
        }

        public static float CinemaEase(float u, float smooth = 0.25f)
        {
            float c = Mathf.Clamp01(u);
            return Mathf.Lerp(c, c * c * (3f - 2f * c), smooth);
        }

        internal static void DrawFilmOverlay(string actBannerTitle, float fade = 0f)
        {
            const int w=1280, h=720;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, h, 0f);
            float barH = h * 0.072f;
            Graphics.DrawTexture(new Rect(0f, 0f, w, barH), Texture2D.blackTexture);
            Graphics.DrawTexture(new Rect(0f, h - barH, w, barH), Texture2D.blackTexture);

            if (!string.IsNullOrEmpty(actBannerTitle))
            {
                var pAct = KhmerShapedTextRenderer.GetOrCreatePlate(
                    actBannerTitle, KhmerFontRole.CeremonyHeader, 16, 700,
                    new Color(1f, 0.92f, 0.68f, 1f), new Color(0.86f, 0.70f, 0.36f, 1f), false);
                if (pAct.IsValid)
                    Graphics.DrawTexture(new Rect(48f, barH + 16f, pAct.LogicalWidth, pAct.LogicalHeight), pAct.Texture);
            }

            var narr = ChapterTwoNarrative.Instance;
            if (narr != null)
            {
                string kh = narr.GetActiveShapedKhmerSubtitle(out Color tint, out string eng);
                if (!string.IsNullOrEmpty(kh))
                {
                    var pKh = KhmerShapedTextRenderer.GetOrCreatePlate(
                        kh, KhmerFontRole.BodyAndSubtitle, 17, 1060,
                        Color.Lerp(tint, Color.white, 0.35f), Color.white, true);
                    if (pKh.IsValid)
                        Graphics.DrawTexture(new Rect((w - pKh.LogicalWidth) * 0.5f, h - 122f, pKh.LogicalWidth, pKh.LogicalHeight), pKh.Texture);
                }
                if (!string.IsNullOrEmpty(eng))
                {
                    var pEng = KhmerShapedTextRenderer.GetOrCreatePlate(
                        eng, KhmerFontRole.BodyAndSubtitle, 13, 1040,
                        Color.white, new Color(0.92f, 0.90f, 0.85f, 1f), true);
                    if (pEng.IsValid)
                        Graphics.DrawTexture(new Rect((w - pEng.LogicalWidth) * 0.5f, h - 82f, pEng.LogicalWidth, pEng.LogicalHeight), pEng.Texture);
                }
            }
            if(fade>0)
                Graphics.DrawTexture(new Rect(0,0,w,h),Texture2D.blackTexture,new Rect(0,0,1,1),
                    0,0,0,0,new Color(0,0,0,Mathf.Clamp01(fade)*.5f));
            GL.PopMatrix();
        }

        public void CaptureFrameNow(string shotId, bool letterboxActive, string actBannerTitle = null)
        {
            if (!Cam || string.IsNullOrEmpty(CaptureOutputDir)) return;
            try
            {
                Directory.CreateDirectory(CaptureOutputDir);
                const int w = 1280, h = 720;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prevTarget = Cam.targetTexture;
                var prevActive = RenderTexture.active;
                Texture2D tex = null;
                try
                {
                    Cam.targetTexture = rt;
                    Cam.Render();
                    RenderTexture.active = rt;

                    if (letterboxActive)
                    {
                        DrawFilmOverlay(actBannerTitle);
                    }

                    tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(CaptureOutputDir, $"{shotId}.png"), tex.EncodeToPNG());
                }
                finally
                {
                    Cam.targetTexture = prevTarget;
                    RenderTexture.active = prevActive;
                    UnityEngine.Object.Destroy(tex);
                    rt.Release();
                    UnityEngine.Object.Destroy(rt);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ChapterTwoCameraRig] Failed capture {shotId}: {ex.Message}");
            }
        }
    }
}
