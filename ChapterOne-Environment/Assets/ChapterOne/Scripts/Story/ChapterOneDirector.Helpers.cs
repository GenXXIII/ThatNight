using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        float GroundHeightAt(float x, float z, float fallbackY = 20.88f)
        {
            if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out var hit, 140f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return fallbackY;
        }

        IEnumerator AutoWalkCameraTo(Vector3 targetEyePos, Vector3 lookAtWorld, float duration)
        {
            var cam = MainCam;
            if (!cam) yield break;

            Vector3 startPos = cam.transform.position;
            Quaternion startRot = cam.transform.rotation;
            float elapsed = 0f;

            while (elapsed < duration && !SceneSkipRequested)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float smooth = Mathf.SmoothStep(0f, 1f, u);
                Vector3 pos = Vector3.Lerp(startPos, targetEyePos, smooth);

                // Realistic human stride head-bob + lateral hip weight shift + subtle natural stride roll!
                float stepEnvelope = Mathf.Sin(u * Mathf.PI); // Smooth ramp up from standstill & settle at stop
                float bob  = Mathf.Sin(elapsed * 8.6f) * 0.022f * stepEnvelope;
                float sway = Mathf.Cos(elapsed * 4.3f) * 0.016f * stepEnvelope;
                float roll = Mathf.Cos(elapsed * 4.3f) * 0.65f * stepEnvelope;
                Vector3 moveDir = (targetEyePos - startPos); moveDir.y = 0f;
                Vector3 sideVec = moveDir.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, moveDir.normalized) : cam.transform.right;
                pos += Vector3.up * bob + sideVec * sway;

                Vector3 lookDir = lookAtWorld - pos;
                Quaternion targetRot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir.normalized) : startRot;
                Quaternion rot = Quaternion.Slerp(startRot, targetRot, smooth) * Quaternion.Euler(bob * 24f, 0f, roll);

                if (explorer != null && explorer.Walking)
                    explorer.MoveRigAndCamera(pos, rot, seated: false);
                else
                    cam.transform.SetPositionAndRotation(pos, rot);

                yield return null;
            }

            if (SceneSkipRequested) yield break;
            Vector3 finalDir = (lookAtWorld - targetEyePos).normalized;
            Quaternion finalRot = finalDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(finalDir) : startRot;
            TeleportPlayer(targetEyePos, finalRot, seated: false);
        }

        static bool HasClearLineOfSight(Vector3 from, Vector3 to, float minClearDist)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.5f) return true;
            float checkDist = Mathf.Min(dist, minClearDist);
            Vector3 dir = delta / dist;
            return !Physics.Raycast(from + dir * 0.6f, dir, checkDist - 0.6f, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Smoothly frames and zooms camera FOV onto a distant point of interest (Big Tree or crying figure),
        /// plays the Bride's subtitle lines, then smoothly zooms back out and restores player control.
        /// </summary>
        IEnumerator CinematicZoomLookAt(Vector3 worldTarget, float zoomFov, List<DialogueLine> lines, Action onPeakZoom = null)
        {
            var cam = MainCam;
            if (!cam)
            {
                onPeakZoom?.Invoke();
                if (narrative && lines != null) yield return narrative.PlayAndWait(lines);
                yield break;
            }

            bool prevSeqBusy = SequenceBusy;
            SequenceBusy = true;
            if (explorer != null)
            {
                explorer.CinematicOverride = true;
                explorer.MovementLocked = true;
            }

            float origFov = cam.fieldOfView;
            Quaternion startRot = cam.transform.rotation;
            Vector3 lookVec = worldTarget - cam.transform.position;
            Quaternion targetRot = lookVec.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookVec.normalized) : startRot;

            try
            {
                const float zoomInDur = 1.15f;
                for (float t = 0f; t < zoomInDur && !SceneSkipRequested; t += Time.deltaTime)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / zoomInDur));
                    cam.transform.rotation = Quaternion.Slerp(startRot, targetRot, u);
                    cam.fieldOfView = Mathf.Lerp(origFov, zoomFov, u);
                    yield return null;
                }
                if (SceneSkipRequested) yield break;
                cam.transform.rotation = targetRot;
                cam.fieldOfView = zoomFov;

                onPeakZoom?.Invoke();

                if (narrative && lines != null && lines.Count > 0)
                    yield return narrative.PlayAndWait(lines);
                else
                    yield return WaitSecondsOrSkip(1.2f);
                if (SceneSkipRequested) yield break;

                const float zoomOutDur = 0.90f;
                for (float t = 0f; t < zoomOutDur && !SceneSkipRequested; t += Time.deltaTime)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / zoomOutDur));
                    cam.fieldOfView = Mathf.Lerp(zoomFov, origFov, u);
                    yield return null;
                }
                cam.fieldOfView = origFov;
            }
            finally
            {
                cam.fieldOfView = origFov;
                Vector3 eul = cam.transform.eulerAngles;
                float pitch = Mathf.DeltaAngle(0f, eul.x);
                if (explorer != null)
                {
                    explorer.SetLookDirection(eul.y, Mathf.Clamp(pitch, -75f, 75f));
                    explorer.CinematicOverride = false;
                    explorer.MovementLocked = false;
                }
                SequenceBusy = prevSeqBusy;
            }
        }
    }
}
