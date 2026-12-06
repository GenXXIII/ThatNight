// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// FaceWashStation.cs — Traditional Khmer Kitchen Water Basin
//
// Interactive wash station in the outdoor kitchen.
// Player washes face 3 times with cool well water to wake up for the wedding.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed class FaceWashStation : WorldInteractable
    {
        public static FaceWashStation Instance { get; private set; }

        public int washCount = 0;
        public const int RequiredWashes = 3;
        bool isWashing = false;

        public override float Reach => 2.2f;
        public override bool CanUse => ChapterOneDirector.Instance != null && 
                                       ChapterOneDirector.Instance.currentScene == GameScene.Scene05_Preparation && 
                                       washCount < RequiredWashes && !isWashing;

        public override string Prompt => washCount < RequiredWashes 
            ? $"[Left Click] Wash Face ({washCount}/{RequiredWashes})" 
            : "Face Washed Clean";

        void Awake()
        {
            Instance = this;
        }

        public override void Use(PlayerInteraction player)
        {
            if (isWashing || washCount >= RequiredWashes) return;
            StartCoroutine(PerformWash(player));
        }

        IEnumerator PerformWash(PlayerInteraction player)
        {
            isWashing = true;
            washCount++;

            var cam = Camera.main;
            var explorer = cam ? cam.GetComponent<ForestExploration>() : null;
            bool prevMoveLock = explorer != null && explorer.MovementLocked;
            bool prevOverride = explorer != null && explorer.CinematicOverride;
            Vector3 startPos = cam ? cam.transform.position : Vector3.zero;
            Quaternion startRot = cam ? cam.transform.rotation : Quaternion.identity;

            if (explorer != null)
            {
                explorer.MovementLocked = true;
                explorer.CinematicOverride = true;
            }

            // Physical first-person water-basin dip -> splash blink -> refreshed head lift!
            var eyelids = FindFirstObjectByType<EyelidOverlay>();
            const float dipDur = 0.32f;
            for (float t = 0f; t < dipDur; t += Time.deltaTime)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / dipDur);
                if (cam)
                {
                    Vector3 dipPos = startPos + Vector3.down * (0.14f * s) + cam.transform.forward * (0.06f * s);
                    Quaternion dipRot = startRot * Quaternion.Euler(16f * s, 0f, Mathf.Sin(s * Mathf.PI) * 1.8f);
                    cam.transform.SetPositionAndRotation(dipPos, dipRot);
                }
                yield return null;
            }

            if (eyelids != null)
                eyelids.Blink(0.42f);

            if (ChapterOneDirector.Instance != null)
                ChapterOneDirector.Instance.objective = $"Go to the kitchen to wash your face ({washCount}/{RequiredWashes})";

            const float riseDur = 0.42f;
            for (float t = 0f; t < riseDur; t += Time.deltaTime)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / riseDur);
                if (cam)
                {
                    Vector3 risePos = Vector3.Lerp(startPos + Vector3.down * 0.14f, startPos, s);
                    // Subtle cold-water refresh shiver as head lifts back upright!
                    float shiverYaw = Mathf.Sin(s * Mathf.PI * 2f) * 2.4f * (1f - s);
                    Quaternion riseRot = Quaternion.Slerp(startRot * Quaternion.Euler(16f, 0f, 0f), startRot, s) * Quaternion.Euler(0f, shiverYaw, 0f);
                    cam.transform.SetPositionAndRotation(risePos, riseRot);
                }
                yield return null;
            }
            if (cam) cam.transform.SetPositionAndRotation(startPos, startRot);
            if (explorer != null)
            {
                explorer.CinematicOverride = prevOverride;
                explorer.MovementLocked = prevMoveLock;
            }

            // Monologue thought based on wash count
            string thought = washCount switch
            {
                1 => "The cold well water shocks the sleep from my eyes...",
                2 => "Mom stayed up all night preparing for today... I will make her proud.",
                3 => "My face is awake and refreshed. Now I must return to the bedroom mirror to do my makeup.",
                _ => ""
            };

            var narrative = ChapterOneNarrative.Instance;
            if (narrative != null && !string.IsNullOrEmpty(thought))
            {
                yield return narrative.PlayAndWait(new List<DialogueLine> {
                    new DialogueLine(DialogueSpeaker.Bride, "Bride", thought, 3.2f, voiceId: "Wash_0" + washCount)
                });
            }

            isWashing = false;

            if (washCount >= RequiredWashes && ChapterOneDirector.Instance != null)
            {
                ChapterOneDirector.Instance.OnFaceWashComplete();
            }
        }
    }
}
