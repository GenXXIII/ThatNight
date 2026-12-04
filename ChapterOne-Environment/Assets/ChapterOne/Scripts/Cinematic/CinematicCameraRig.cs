using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ThatNight.ChapterOne.Cinematic
{
    /// <summary>
    /// Professional AAA camera controller driving focal length (mm -> Unity vertical FOV),
    /// smooth handheld/Steadicam breathing, depth-based Rack Focus (DoF), exposure/warmth/flash,
    /// Catmull-Rom splines, and optional visual-review PNG frame capture.
    /// </summary>
    public sealed class CinematicCameraRig
    {
        public readonly Camera Cam;
        public readonly EnvironmentCamera EnvCam;
        readonly float originalFov;
        readonly float originalNearClip;

        public bool CaptureFramesEnabled;
        public string CaptureOutputDir;

        public CinematicCameraRig(Camera cam, EnvironmentCamera envCam)
        {
            Cam = cam;
            EnvCam = envCam;
            originalFov = cam ? cam.fieldOfView : 60f;
            originalNearClip = cam ? cam.nearClipPlane : 0.1f;
            if (Cam)
            {
                Cam.depthTextureMode |= DepthTextureMode.Depth;
                Cam.nearClipPlane = 0.06f; // Allow tight 100mm macro shots on the antique necklace without clipping!
            }
            if (EnvCam)
            {
                EnvCam.cinematicGradeOverride = true;
                EnvCam.cinematicHorrorBlend = 0f;
                EnvCam.cinematicBokehStrength = 0f;
                EnvCam.cinematicWarmthShift = 0f;
                EnvCam.cinematicExposure = 1f;
                EnvCam.cinematicFlashBoost = 0f;
            }
        }

        public void Restore()
        {
            if (Cam)
            {
                Cam.fieldOfView = originalFov;
                Cam.nearClipPlane = originalNearClip;
            }
            if (EnvCam)
            {
                EnvCam.cinematicGradeOverride = false;
                EnvCam.cinematicBokehStrength = 0f;
                EnvCam.cinematicWarmthShift = 0f;
                EnvCam.cinematicExposure = 1f;
                EnvCam.cinematicFlashBoost = 0f;
            }
        }

        /// <summary>Converts standard 35mm full-frame cinema focal length (24mm, 35mm, 50mm, 85mm, 100mm) to Unity vertical FOV.</summary>
        public static float FocalLengthToFov(float focalMm)
        {
            // Full-frame 35mm vertical sensor height = 24mm
            float fov = 2f * Mathf.Atan(24f / (2f * Mathf.Max(14f, focalMm))) * Mathf.Rad2Deg;
            return Mathf.Clamp(fov, 16f, 78f);
        }

        public void SetLens(float focalMm, float focusDist = 8f, float focusRange = 5f, float bokehStrength = 0f)
        {
            if (Cam) Cam.fieldOfView = FocalLengthToFov(focalMm);
            if (EnvCam)
            {
                EnvCam.cinematicFocusDist = Mathf.Max(0.25f, focusDist);
                EnvCam.cinematicFocusRange = Mathf.Max(0.25f, focusRange);
                EnvCam.cinematicBokehStrength = Mathf.Clamp01(bokehStrength);
            }
        }

        /// <summary>Automatically locks depth-of-field focus directly onto the live subject distance each frame.</summary>
        public void SetLensTrack(float focalMm, Vector3 eye, Vector3 subjectPos, float focusRange = 2.4f, float bokehStrength = 0.34f)
        {
            SetLens(focalMm, Vector3.Distance(eye, subjectPos), focusRange, bokehStrength);
        }

        public void SetGrade(float horrorBlend, float warmthShift, float exposure = 1f, float flashBoost = 0f)
        {
            if (!EnvCam) return;
            EnvCam.cinematicHorrorBlend = Mathf.Clamp01(horrorBlend);
            EnvCam.cinematicWarmthShift = Mathf.Clamp(warmthShift, -1f, 1f);
            EnvCam.cinematicExposure = Mathf.Clamp(exposure, 0.5f, 1.8f);
            EnvCam.cinematicFlashBoost = Mathf.Clamp01(flashBoost);
        }

        /// <summary>
        /// Resident-Evil / AAA cinema camera placement: analytical Bezier/orbit tracking with zero lag whip
        /// and 2-octave organic Perlin-noise Steadicam breathing instead of mechanical sine-wave wobble.
        /// </summary>
        public void SetCinemaPose(Vector3 baseEye, Vector3 lookTarget, float time, float swayAmp = 0.010f, float rollAmp = 0.22f, float dutchDeg = 0f)
        {
            if (!Cam) return;
            // Two-octave organic Steadicam micro-drift (smooth cinema operator breathing, zero mechanical oscillation)
            float nx = (Mathf.PerlinNoise(time * 0.38f, 1.7f) - 0.5f) * 1.4f + (Mathf.PerlinNoise(time * 1.05f, 7.3f) - 0.5f) * 0.45f;
            float ny = (Mathf.PerlinNoise(3.1f, time * 0.44f) - 0.5f) * 1.4f + (Mathf.PerlinNoise(9.4f, time * 1.15f) - 0.5f) * 0.40f;
            float nz = (Mathf.PerlinNoise(time * 0.31f, 14.2f) - 0.5f) * 1.0f;
            float nr = (Mathf.PerlinNoise(time * 0.35f, 21.8f) - 0.5f) * 1.6f;

            Vector3 desiredEye = baseEye + new Vector3(nx * swayAmp, ny * swayAmp * 0.72f, nz * swayAmp * 0.55f);
            Vector3 dir = lookTarget - desiredEye;
            if (dir.sqrMagnitude < 0.0001f) dir = Cam.transform.forward;
            Quaternion lookRot = Quaternion.LookRotation(dir.normalized);
            Quaternion microRoll = Quaternion.Euler(ny * rollAmp * 0.22f, 0f, dutchDeg + nr * rollAmp);
            Cam.transform.SetPositionAndRotation(desiredEye, lookRot * microRoll);
        }

        public void ApplyPose(Vector3 baseEye, Vector3 lookTarget, float time, float swayAmp = 0.010f, float rollAmp = 0.22f)
            => SetCinemaPose(baseEye, lookTarget, time, swayAmp, rollAmp, 0f);

        public void ForceSnapNextFrame() { }

        public void SnapPose(Vector3 eye, Vector3 lookTarget)
        {
            if (!Cam) return;
            Vector3 dir = lookTarget - eye;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(dir.normalized));
        }

        /// <summary>Quadratic Bezier curve for fluid crane sweeps, sweeping dollies, and arcing Steadicam moves.</summary>
        public static Vector3 EvaluateBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = Mathf.Clamp01(t);
            float inv = 1f - u;
            return inv * inv * p0 + 2f * inv * u * p1 + u * u * p2;
        }

        /// <summary>Cubic Bezier curve for S-shaped cinema tracking and sweeping reveals.</summary>
        public static Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = Mathf.Clamp01(t);
            float inv = 1f - u;
            return inv * inv * inv * p0 + 3f * inv * inv * u * p1 + 3f * inv * u * u * p2 + u * u * u * p3;
        }

        /// <summary>Continuous smooth circular camera orbit around a hero pivot with optional radius & elevation glide.</summary>
        public static Vector3 EvaluateOrbit(Vector3 pivot, float rStart, float rEnd, float angStartDeg, float angEndDeg, float yStart, float yEnd, float t)
        {
            float u = Mathf.Clamp01(t);
            float r = Mathf.Lerp(rStart, rEnd, u);
            float rad = Mathf.Lerp(angStartDeg, angEndDeg, u) * Mathf.Deg2Rad;
            float y = Mathf.Lerp(yStart, yEnd, u);
            return new Vector3(pivot.x + Mathf.Cos(rad) * r, pivot.y + y, pivot.z + Mathf.Sin(rad) * r);
        }

        /// <summary>
        /// Filmic continuous-momentum easing: keeps camera gliding steadily through cut points
        /// instead of braking to a dead stop at the start and end of every short shot.
        /// </summary>
        public static float CinemaEase(float u, float blendSmooth = 0.25f)
        {
            float c = Mathf.Clamp01(u);
            float smooth = c * c * (3f - 2f * c);
            return Mathf.Lerp(c, smooth, Mathf.Clamp01(blendSmooth));
        }

        public IEnumerator RunShot(string shotId, float duration, Action<float, float> onFrame, float captureAtU = 0.55f)
        {
            bool captured = false;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                onFrame?.Invoke(u, dt);

                if (CaptureFramesEnabled && !captured && !string.IsNullOrEmpty(shotId) && u >= captureAtU)
                {
                    captured = true;
                    yield return new WaitForEndOfFrame();
                    CaptureFrameNow(shotId);
                    continue;
                }
                yield return null;
            }
        }

        public void CaptureFrameNow(string shotId)
        {
            if (!Cam || string.IsNullOrEmpty(CaptureOutputDir)) return;
            try
            {
                Directory.CreateDirectory(CaptureOutputDir);
                const int w = 1280, h = 720;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prevTarget = Cam.targetTexture;
                var prevActive = RenderTexture.active;
                Cam.targetTexture = rt;
                Cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(CaptureOutputDir, $"{shotId}.png"), tex.EncodeToPNG());
                Cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                UnityEngine.Object.Destroy(tex);
                rt.Release();
                UnityEngine.Object.Destroy(rt);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CinematicCameraRig] Failed capture {shotId}: {ex.Message}");
            }
        }

        public static float GroundHeightAt(float x, float z, float fallbackY = 20.88f)
        {
            // Inside the authored flat Wedding / House / Courtyard plateau, ALWAYS return exact flat ground (20.88m)
            // so raycasts never hit marquee roofs, banquet tables, or ceremony chairs!
            if (Mathf.Abs(x) <= 23.5f && z >= -18.0f && z <= 48.0f)
                return SiteLayout.HillElevation - 0.12f;

            // Authoritative analytical mountain road & hill elevation (eliminates 100% of mid-air floating & prop-hopping!)
            float analyticalY = SiteLayout.HillHeight(x, z);

            var hits = Physics.RaycastAll(new Vector3(x, Mathf.Max(140f, analyticalY + 40f), z), Vector3.down, 220f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (!col) continue;
                string low = col.gameObject.name.ToLowerInvariant();
                // Accept ONLY true ground/road/terrain colliders within ±0.25m of SiteLayout.HillHeight
                // so walkers NEVER snap onto rocks, bushes, logs, or decorative props!
                bool isGroundSurface = low.Contains("terrain") || low.Contains("road") || low.Contains("ground") || low.Contains("hill") || low.Contains("dirt");
                if (!isGroundSurface) continue;
                if (Mathf.Abs(hits[i].point.y - analyticalY) <= 0.25f && hits[i].point.y > bestY)
                    bestY = hits[i].point.y;
            }
            return bestY > -1000f ? bestY : analyticalY;
        }

        /// <summary>
        /// Exact vertical surface query for walking on the wooden stilt house staircase or raised floor (y = 21.0..23.70).
        /// Casts downward from maxY ignoring characters, roofs, foliage, and decorations so feet land cleanly on every step.
        /// </summary>
        public static float StairOrHouseHeightAt(float x, float z, float maxY = 24.45f, float fallbackY = 21.02f)
        {
            var hits = Physics.RaycastAll(new Vector3(x, maxY, z), Vector3.down, 6.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (!col) continue;
                if (col.GetComponentInParent<GroomNPC>() || col.GetComponentInParent<MotherNPC>() || col.GetComponentInParent<KhmerHumanAnimator>())
                    continue;
                string low = col.gameObject.name.ToLowerInvariant();
                if (low.Contains("roof") || low.Contains("canopy") || low.Contains("lantern") ||
                    low.Contains("door") || low.Contains("wall") || low.Contains("rail") ||
                    low.Contains("post") || low.Contains("tree") || low.Contains("foliage") ||
                    low.Contains("arch") || low.Contains("swag") || low.Contains("curtain") ||
                    low.Contains("chair") || low.Contains("table"))
                    continue;
                if (hits[i].point.y > bestY && hits[i].point.y <= maxY - 0.10f)
                    bestY = hits[i].point.y;
            }
            return bestY > -1000f ? bestY : fallbackY;
        }

        /// <summary>
        /// Computes total polyline arc-length in meters for road/procession spline parameterization.
        /// </summary>
        public static float MeasureSplineLength(Vector3[] pts)
        {
            if (pts == null || pts.Length < 2) return 0f;
            float total = 0f;
            for (int i = 1; i < pts.Length; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
            return total;
        }

        /// <summary>
        /// Samples a smooth Catmull-Rom spline at an exact arc-length distance (meters from start).
        /// Ideal for routing all 47 Hae Kon Komlos walkers along the curved dirt HillRoad!
        /// </summary>
        public static Vector3 SampleSplineAtDistance(Vector3[] pts, float distanceMeters, out Vector3 forwardDir)
        {
            float total = MeasureSplineLength(pts);
            if (total < 0.001f)
            {
                forwardDir = Vector3.forward;
                return pts != null && pts.Length > 0 ? pts[0] : Vector3.zero;
            }
            if (distanceMeters < 0f)
            {
                Vector3 d0 = (pts[1] - pts[0]); d0.y = 0f;
                forwardDir = d0.sqrMagnitude > 0.0001f ? d0.normalized : Vector3.forward;
                return pts[0] + forwardDir * distanceMeters;
            }
            if (distanceMeters > total)
            {
                Vector3 dEnd = (pts[pts.Length - 1] - pts[pts.Length - 2]); dEnd.y = 0f;
                forwardDir = dEnd.sqrMagnitude > 0.0001f ? dEnd.normalized : Vector3.forward;
                return pts[pts.Length - 1] + forwardDir * (distanceMeters - total);
            }
            return SampleSmoothSpline(pts, distanceMeters / total, out forwardDir);
        }

        public static Vector3 SampleSmoothSpline(Vector3[] pts, float u01, out Vector3 forwardDir)
        {
            forwardDir = Vector3.forward;
            if (pts == null || pts.Length == 0) return Vector3.zero;
            if (pts.Length == 1) return pts[0];
            if (pts.Length == 2)
            {
                Vector3 d = pts[1] - pts[0]; d.y = 0f;
                if (d.sqrMagnitude > 0.0001f) forwardDir = d.normalized;
                return Vector3.Lerp(pts[0], pts[1], Mathf.Clamp01(u01));
            }

            float totalLen = 0f;
            for (int i = 1; i < pts.Length; i++) totalLen += Vector3.Distance(pts[i - 1], pts[i]);
            float targetDist = Mathf.Clamp01(u01) * totalLen;

            int segIdx = pts.Length - 2;
            float segT = 1f;
            float accum = 0f;
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = Vector3.Distance(pts[i - 1], pts[i]);
                if (accum + seg >= targetDist && seg > 0.001f)
                {
                    segIdx = i - 1;
                    segT = Mathf.Clamp01((targetDist - accum) / seg);
                    break;
                }
                accum += seg;
            }

            Vector3 p0 = pts[Mathf.Max(0, segIdx - 1)];
            Vector3 p1 = pts[segIdx];
            Vector3 p2 = pts[Mathf.Min(pts.Length - 1, segIdx + 1)];
            Vector3 p3 = pts[Mathf.Min(pts.Length - 1, segIdx + 2)];

            Vector3 pos = CatmullRom(p0, p1, p2, p3, segT);
            Vector3 next = CatmullRom(p0, p1, p2, p3, Mathf.Min(1f, segT + 0.04f));
            Vector3 prev = CatmullRom(p0, p1, p2, p3, Mathf.Max(0f, segT - 0.04f));
            Vector3 tangent = next - prev; tangent.y = 0f;
            if (tangent.sqrMagnitude > 0.00001f) forwardDir = tangent.normalized;
            return pos;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
