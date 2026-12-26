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
        public float MotionScale = 1.0f;
        public float HandheldScale = 1.0f;

        // Damped spring-physics visceral camera impulse (screams, gasps, door knocks, horror snaps!)
        float impulsePosAmp;
        float impulseRollDeg;
        float impulseFovMm;
        float impulseStartTime = -99f;
        float lastFocalMm = 35f;

        // Resident-Evil organic camera operator inertia state (auto-snaps cleanly across shot cuts!)
        bool snapOperatorNextPose = true;
        Quaternion prevOperatorLookRot = Quaternion.identity;
        float prevOperatorTime = -1f;
        float smoothedPanBankDeg;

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
            lastFocalMm = focalMm;
            float fovPunch = EvaluateImpulseFovPunch(Time.time);
            if (Cam) Cam.fieldOfView = FocalLengthToFov(Mathf.Max(14f, focalMm + fovPunch));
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

        /// <summary>Smooth cinema Rack Focus pull shifting sharp focus from one subject distance to another.</summary>
        public void SetRackFocus(float focalMm, Vector3 eye, Vector3 fromSubject, Vector3 toSubject, float blend01, float focusRange = 2.0f, float bokehStrength = 0.44f)
        {
            float dA = Vector3.Distance(eye, fromSubject);
            float dB = Vector3.Distance(eye, toSubject);
            float focusD = Mathf.Lerp(dA, dB, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blend01)));
            SetLens(focalMm, focusD, focusRange, bokehStrength);
        }

        /// <summary>Rule-of-Thirds looking-room helper: offsets look target subtly toward the character's gaze/travel direction.</summary>
        public static Vector3 OffsetLookForThirds(Vector3 subjectPos, Vector3 gazeTargetPos, float leadMeters = 0.22f)
        {
            Vector3 d = gazeTargetPos - subjectPos;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return subjectPos;
            return subjectPos + d.normalized * leadMeters;
        }

        /// <summary>Triggers a crisp damped visceral camera impulse (screams, gasps, sudden shock reveals).</summary>
        public void TriggerImpulse(float posMeters = 0.042f, float rollDeg = 2.4f, float fovPunchMm = 5.0f)
        {
            impulsePosAmp = Mathf.Max(impulsePosAmp, posMeters);
            impulseRollDeg = rollDeg;
            impulseFovMm = fovPunchMm;
            impulseStartTime = Time.time;
        }

        float EvaluateImpulseFovPunch(float time)
        {
            float dt = time - impulseStartTime;
            if (dt < 0f || dt > 1.2f) return 0f;
            return impulseFovMm * Mathf.Exp(-4.8f * dt) * Mathf.Sin(Mathf.Min(1f, dt / 0.16f) * Mathf.PI * 0.5f);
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
        /// Resident-Evil / AAA cinema camera placement: analytical Bezier/orbit tracking with zero lag whip,
        /// 2-octave organic Steadicam breathing, psychological Dutch tilt, and damped visceral shock impulses.
        /// </summary>
        public void SetCinemaPose(Vector3 baseEye, Vector3 lookTarget, float time, float swayAmp = 0.010f, float rollAmp = 0.22f, float dutchDeg = 0f)
        {
            if (!Cam) return;
            float nx = (Mathf.PerlinNoise(time * 0.38f, 1.7f) - 0.5f) * 1.4f + (Mathf.PerlinNoise(time * 1.05f, 7.3f) - 0.5f) * 0.45f;
            float ny = (Mathf.PerlinNoise(3.1f, time * 0.44f) - 0.5f) * 1.4f + (Mathf.PerlinNoise(9.4f, time * 1.15f) - 0.5f) * 0.40f;
            float nz = (Mathf.PerlinNoise(time * 0.31f, 14.2f) - 0.5f) * 1.0f;
            float nr = (Mathf.PerlinNoise(time * 0.35f, 21.8f) - 0.5f) * 1.6f;

            // Damped harmonic impulse decay for visceral horror jolts (auto-decays smoothly to zero!)
            float impDt = time - impulseStartTime;
            Vector3 impOff = Vector3.zero;
            float impRoll = 0f;
            if (impDt >= 0f && impDt < 1.1f)
            {
                float env = Mathf.Exp(-5.8f * impDt);
                impOff = new Vector3(
                    Mathf.Sin(impDt * 31f) * impulsePosAmp * env,
                    Mathf.Cos(impDt * 25f) * impulsePosAmp * 0.85f * env,
                    0f);
                impRoll = Mathf.Sin(impDt * 22f) * impulseRollDeg * env;
            }

            float sAmp = swayAmp * Mathf.Clamp(MotionScale, 0.2f, 2.0f);
            float rAmp = rollAmp * Mathf.Clamp(MotionScale, 0.2f, 2.0f);
            Vector3 desiredEye = baseEye + new Vector3(nx * sAmp, ny * sAmp * 0.72f, nz * sAmp * 0.55f) + impOff;
            Vector3 dir = lookTarget - desiredEye;
            if (dir.sqrMagnitude < 0.0001f) dir = Cam.transform.forward;
            Quaternion rawLookRot = Quaternion.LookRotation(dir.normalized);

            // Resident-Evil Steadicam/handheld operator rotational inertia & subtle pan-coupled horizon roll!
            float frameDt = (prevOperatorTime >= 0f && time > prevOperatorTime)
                ? Mathf.Clamp(time - prevOperatorTime, 0.001f, 0.10f)
                : Mathf.Clamp(Time.deltaTime, 0.001f, 0.10f);
            prevOperatorTime = time;
            Quaternion lookRot;
            if (CaptureFramesEnabled || snapOperatorNextPose || Quaternion.Angle(prevOperatorLookRot, rawLookRot) > 28f)
            {
                snapOperatorNextPose = false;
                lookRot = rawLookRot;
                smoothedPanBankDeg = 0f;
            }
            else
            {
                float yawDelta = Mathf.DeltaAngle(prevOperatorLookRot.eulerAngles.y, rawLookRot.eulerAngles.y);
                float yawSpeed = Mathf.Clamp(yawDelta / frameDt, -120f, 120f);
                smoothedPanBankDeg = Mathf.Lerp(smoothedPanBankDeg, -yawSpeed * 0.018f, 1f - Mathf.Exp(-7f * frameDt));
                lookRot = Quaternion.Slerp(prevOperatorLookRot, rawLookRot, 1f - Mathf.Exp(-14f * frameDt));
            }
            prevOperatorLookRot = lookRot;

            Quaternion microRoll = Quaternion.Euler(ny * rAmp * 0.24f, 0f, dutchDeg + smoothedPanBankDeg + nr * rAmp + impRoll);
            Cam.transform.SetPositionAndRotation(desiredEye, lookRot * microRoll);
        }

        /// <summary>
        /// Shoulder-mounted AAA chase &amp; search handheld camera rig: real running footstep-cadence bounce,
        /// bilateral operator stride weight shift, turn banking, and raw horror adrenaline tremor!
        /// </summary>
        public void SetChaseHandheldPose(
            Vector3 baseEye, Vector3 lookTarget, float time,
            float strideSpeed = 4.2f, float bankDeg = 0f, float dutchDeg = 0f, float panicAmp = 1.0f)
        {
            float p = panicAmp * Mathf.Clamp(HandheldScale, 0f, 1.8f);
            float stepFreq = Mathf.Clamp(strideSpeed * 2.55f, 4.2f, 12.5f);
            float stepBounce = Mathf.Abs(Mathf.Sin(time * stepFreq)) * 0.042f * p;
            float strideSide = Mathf.Cos(time * stepFreq * 0.5f) * 0.032f * p;
            float strideRoll = Mathf.Cos(time * stepFreq * 0.5f) * 1.15f * p;
            Vector3 fwd = (lookTarget - baseEye); fwd.y = 0f;
            Vector3 right = fwd.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, fwd.normalized) : Vector3.right;
            Vector3 chaseEye = baseEye + Vector3.up * stepBounce + right * strideSide;
            SetCinemaPose(chaseEye, lookTarget, time, swayAmp: 0.018f * p, rollAmp: 0.45f * p, dutchDeg: dutchDeg + bankDeg + strideRoll);
        }

        /// <summary>
        /// Computes dynamic Over-the-Shoulder (OTS) dialogue camera framing past the listener's foreground shoulder
        /// onto the speaker's face (automatically respects the 180-degree cinematic eyeline rule).
        /// </summary>
        public static Vector3 ComputeOTSPose(
            Vector3 speakerHead, Vector3 listenerHead, float sideSign = 1f,
            float backFromListener = 0.72f, float sideOffset = 0.46f, float heightOffset = 0.04f)
        {
            Vector3 line = speakerHead - listenerHead;
            line.y = 0f;
            if (line.sqrMagnitude < 1e-4f) line = Vector3.forward;
            line.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, line).normalized;
            Vector3 eye = listenerHead - line * backFromListener + right * (sideOffset * Mathf.Sign(sideSign == 0f ? 1f : sideSign));
            eye.y = listenerHead.y + heightOffset;
            return eye;
        }

        /// <summary>
        /// Motivated horror Whip-Pan: rapid exponential snap turn from one focal point to another
        /// with a natural subtle human settle (zero robotic linear swivel!).
        /// </summary>
        public static Vector3 EvaluateWhipPan(Vector3 fromLook, Vector3 toLook, float u, float sharpness = 4.8f)
        {
            float c = Mathf.Clamp01(u);
            float snap = 1f - Mathf.Exp(-sharpness * c) * (1f - c);
            return Vector3.Lerp(fromLook, toLook, Mathf.Clamp01(snap));
        }

        /// <summary>
        /// Classic Hitchcock / Vertigo Dolly-Zoom horror reveal: physically dollies camera distance while
        /// proportionally compensating lens focal length so the foreground subject stays locked in size
        /// while the dark background visibly stretches or looms inward!
        /// </summary>
        public void SetDollyZoomPose(
            Vector3 subjectAnchor, Vector3 lookTarget, Vector3 cameraForwardFromSubject,
            float startDist, float endDist, float startFocalMm, float u, float time,
            float heightOffset = 0.14f, float sideOffset = 0f, float swayAmp = 0.008f,
            float rollAmp = 0.20f, float dutchDeg = 0f, float focusRange = 4.5f, float bokehStrength = 0.28f)
        {
            float e = CinemaEase(u, 0.24f);
            float dist = Mathf.Lerp(startDist, endDist, e);
            float ratio = dist / Mathf.Max(0.25f, startDist);
            float focalMm = Mathf.Clamp(startFocalMm * ratio, 18f, 95f);

            Vector3 fwd = cameraForwardFromSubject;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            Vector3 eye = subjectAnchor + fwd * dist + right * sideOffset + Vector3.up * heightOffset;
            SetLensTrack(focalMm, eye, lookTarget, focusRange, bokehStrength);
            SetCinemaPose(eye, lookTarget, time, swayAmp, rollAmp, dutchDeg);
        }

        public void ApplyPose(Vector3 baseEye, Vector3 lookTarget, float time, float swayAmp = 0.010f, float rollAmp = 0.22f)
            => SetCinemaPose(baseEye, lookTarget, time, swayAmp, rollAmp, 0f);

        public void ForceSnapNextFrame() => snapOperatorNextPose = true;

        public void SnapPose(Vector3 eye, Vector3 lookTarget)
        {
            if (!Cam) return;
            Vector3 dir = lookTarget - eye;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            prevOperatorLookRot = Quaternion.LookRotation(dir.normalized);
            snapOperatorNextPose = false;
            smoothedPanBankDeg = 0f;
            Cam.transform.SetPositionAndRotation(eye, prevOperatorLookRot);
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
                StampCinematicHudOntoActiveRT(w, h);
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

        static void StampCinematicHudOntoActiveRT(int w, int h)
        {
            var dir = ChapterOneDirector.Instance;
            if (!dir) return;
            if (dir.IsHorrorBloodTitleActive)
            {
                dir.StampHorrorBloodTitleOntoActiveRT(w, h);
                return;
            }
            if (!dir.IsCinematicLetterboxActive) return;

            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, h, 0f);

            float barH = h * 0.075f;
            Graphics.DrawTexture(new Rect(0f, 0f, w, barH), Texture2D.blackTexture);
            Graphics.DrawTexture(new Rect(0f, h - barH, w, barH), Texture2D.blackTexture);

            if (!string.IsNullOrEmpty(dir.ActiveCeremonyTitle))
            {
                float curX = 52f;
                float curY = barH + 16f;
                if (!string.IsNullOrEmpty(dir.ActiveTimeCaption))
                {
                    var pProg = KhmerShapedTextRenderer.GetOrCreatePlate(
                        $"✦  {dir.ActiveTimeCaption}  ✦", KhmerFontRole.CeremonyHeader, 15, 640,
                        new Color(1.00f, 0.90f, 0.56f, 1f), new Color(0.84f, 0.66f, 0.28f, 1f), false);
                    if (pProg.IsValid)
                    {
                        Graphics.DrawTexture(new Rect(curX, curY, pProg.LogicalWidth, pProg.LogicalHeight), pProg.Texture);
                        curY += Mathf.Max(22f, pProg.LogicalHeight - 6f);
                    }
                }

                var pTitle = KhmerShapedTextRenderer.GetOrCreatePlate(
                    dir.ActiveCeremonyTitle, KhmerFontRole.RoyalMuolTitle, 23, 740,
                    new Color(1.00f, 0.95f, 0.74f, 1f), new Color(0.86f, 0.63f, 0.22f, 1f), false);
                if (pTitle.IsValid)
                {
                    Graphics.DrawTexture(new Rect(curX, curY, pTitle.LogicalWidth, pTitle.LogicalHeight), pTitle.Texture);
                    curY += Mathf.Max(30f, pTitle.LogicalHeight - 4f) + 5f;
                }

                if (!string.IsNullOrEmpty(dir.ActiveCeremonyMeaning))
                {
                    var pMean = KhmerShapedTextRenderer.GetOrCreatePlate(
                        dir.ActiveCeremonyMeaning, KhmerFontRole.BodyAndSubtitle, 15, 700,
                        new Color(0.98f, 0.96f, 0.90f, 1f), new Color(0.88f, 0.84f, 0.75f, 1f), false);
                    if (pMean.IsValid)
                        Graphics.DrawTexture(new Rect(curX, curY, pMean.LogicalWidth, pMean.LogicalHeight), pMean.Texture);
                }
            }

            var narr = ChapterOneNarrative.Instance;
            if (narr != null)
            {
                string khSub = narr.GetActiveShapedKhmerSubtitle(out Color spCol);
                if (!string.IsNullOrEmpty(khSub))
                {
                    Color topKh = Color.Lerp(spCol, Color.white, 0.35f);
                    Color botKh = Color.Lerp(spCol, new Color(0.95f, 0.92f, 0.84f), 0.55f);
                    var pSub = KhmerShapedTextRenderer.GetOrCreatePlate(
                        khSub, KhmerFontRole.BodyAndSubtitle, 19, 1020, topKh, botKh, true);
                    if (pSub.IsValid)
                        Graphics.DrawTexture(new Rect((w - pSub.LogicalWidth) * 0.5f, h - 146f, pSub.LogicalWidth, pSub.LogicalHeight), pSub.Texture);
                }
            }

            GL.PopMatrix();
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
