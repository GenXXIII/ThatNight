using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        // ================================================================
        // SCENE 02 — TERRIFIED WAKE UP IN BED -> RINGTONE + MOM SHOUTS OUTSIDE -> ANSWER PHONE
        // ================================================================
        IEnumerator Scene02_WakeUpToPhoneCall(bool fromNightmare = false)
        {
            currentScene = GameScene.Scene02_WakingUpAndPhone;
            isStandingUp = false;

            SetAtmosphere(AtmosphereStage.Dawn4AM);
            if (ambience) ambience.SetScene(AmbienceScene.Dawn);
            if (explorer != null)
            {
                explorer.CinematicOverride = true;
                explorer.FreezeRigPosition = true;
                explorer.ClearTrailCorridor();
                explorer.RestrictToCompound = true;
                explorer.FlashlightUnlocked = false;
                if (explorer.flashlight) explorer.flashlight.enabled = false;
                explorer.WalkSpeedMultiplier = 1.0f;
            }
            if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(false);
            if (ghostWoman) ghostWoman.SetState(GhostAnimState.Hidden);
            if (forestFlashlight) forestFlashlight.HideAfterNightmare(explorer);
            if (mother)
            {
                mother.gameObject.SetActive(true);
                mother.MoveToPosition(MotherPosition.LivingRoom);
            }

            Vector3 pillowPos = new Vector3(-9.79f, 24.55f, 25.05f);
            Quaternion pillowRot = Quaternion.Euler(-6f, 138f, 0f);
            var cam = MainCam;
            if (cam) cam.transform.SetPositionAndRotation(pillowPos, pillowRot);
            TeleportPlayer(pillowPos, pillowRot);

            if (fromNightmare)
            {
                // Keep pure black screen after the 2-second nightmare silence:
                // 1) Ringtone starts ringing in the dark -> 2) Hear Mom calling -> 3) Snap eyes open in VERY SHOCK!
                fade = 1.0f;
                if (eyelids) { eyelids.openAmount = 0f; eyelids.drowsiness = 0.85f; }

                if (nokia) nokia.TriggerIncomingCall();
                yield return new WaitForSeconds(0.75f);

                // Hear Mom calling from outside while eyes are still closed in the dark
                if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene02_MomCallInDark());
                yield return new WaitForSeconds(0.18f);

                // VIOLENT AAA SHOCKED WAKE-UP: loud gasp + adrenaline FOV surge + fading nightmare dread grade + rapid panting glance!
                fade = 0f;
                if (sfx && clipShockGasp) sfx.PlayOneShot(clipShockGasp, 1.0f);
                StartCoroutine(ShakeCamera(0.85f, 0.052f));

                float baseFov = cam ? cam.fieldOfView : 60f;
                bool hadGradeOverride = envCamera && envCamera.cinematicGradeOverride;
                if (envCamera)
                {
                    envCamera.cinematicGradeOverride = true;
                    envCamera.cinematicHorrorBlend = 0.62f;
                    envCamera.cinematicWarmthShift = -0.24f;
                    envCamera.cinematicExposure = 0.96f;
                }

                bool shockDone = false;
                if (eyelids)
                {
                    StartCoroutine(eyelids.PlayShockWakeSequence(
                        onEyesOpen: () => { objective = "Wedding Day — 4:00 AM"; },
                        onFullyAwake: () => { shockDone = true; }
                    ));
                }
                else
                {
                    objective = "Wedding Day — 4:00 AM";
                    shockDone = true;
                }

                // Single fluid organic horror wake-up reaction (1.65s): bolt upright -> frantic glance toward door -> glance toward ringing phone -> heavy panting settle!
                const float wakeAnimDur = 1.68f;
                float wakeElapsed = 0f;
                while (wakeElapsed < wakeAnimDur)
                {
                    wakeElapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(wakeElapsed / wakeAnimDur);

                    // Sharp bolt upright then gradual exhausted sink back toward pillow
                    float bolt = u < 0.16f
                        ? Mathf.SmoothStep(0f, 1f, u / 0.16f)
                        : Mathf.Lerp(1f, 0.25f, Mathf.SmoothStep(0f, 1f, (u - 0.16f) / 0.84f));
                    // Rapid panicked panting chest-heave tapering down
                    float pant = Mathf.Sin(wakeElapsed * 10.5f) * 0.016f * (1f - u * 0.65f);
                    Vector3 curPos = pillowPos + new Vector3(0.08f * bolt, 0.17f * bolt + pant, -0.04f * bolt);

                    // Fluid panicked head sweep: center jolt -> sharp left toward bedroom door -> sharp right toward glowing phone -> settle
                    float yawOff;
                    float rollDeg;
                    float pitchOff;
                    if (u < 0.20f)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, u / 0.20f);
                        yawOff = 0f; pitchOff = Mathf.Lerp(0f, 9f, k); rollDeg = Mathf.Lerp(0f, -5.5f, k);
                    }
                    else if (u < 0.48f)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (u - 0.20f) / 0.28f);
                        yawOff = Mathf.Lerp(0f, -26f, k); pitchOff = Mathf.Lerp(9f, 5f, k); rollDeg = Mathf.Lerp(-5.5f, -3.2f, k);
                    }
                    else if (u < 0.78f)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (u - 0.48f) / 0.30f);
                        yawOff = Mathf.Lerp(-26f, 22f, k); pitchOff = Mathf.Lerp(5f, 4f, k); rollDeg = Mathf.Lerp(-3.2f, 3.6f, k);
                    }
                    else
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (u - 0.78f) / 0.22f);
                        yawOff = Mathf.Lerp(22f, 0f, k); pitchOff = Mathf.Lerp(4f, 0f, k); rollDeg = Mathf.Lerp(3.6f, 0f, k);
                    }
                    Quaternion curRot = Quaternion.Euler(-6f + pitchOff + pant * 75f, 138f + yawOff, rollDeg);
                    if (cam)
                    {
                        cam.transform.SetPositionAndRotation(curPos, curRot);
                        // Adrenaline FOV widen (+9.5 deg) snapping open then easing back to normal!
                        float fovPulse = Mathf.Sin(Mathf.Min(1f, u * 1.45f) * Mathf.PI) * 9.5f * (1f - u * 0.45f);
                        cam.fieldOfView = baseFov + fovPulse;
                    }
                    // Cold nightmare dread grade slowly bleeds out into real 4 AM bedroom warmth!
                    if (envCamera)
                    {
                        float dread = Mathf.Pow(1f - u, 1.8f);
                        envCamera.cinematicHorrorBlend = dread * 0.62f;
                        envCamera.cinematicWarmthShift = Mathf.Lerp(0f, -0.24f, dread);
                        envCamera.cinematicExposure = Mathf.Lerp(1f, 0.96f, dread);
                    }
                    yield return null;
                }
                if (cam) cam.fieldOfView = baseFov;
                if (envCamera && !hadGradeOverride)
                {
                    envCamera.cinematicGradeOverride = false;
                    envCamera.cinematicHorrorBlend = 0f;
                    envCamera.cinematicWarmthShift = 0f;
                    envCamera.cinematicExposure = 1f;
                }
                while (!shockDone) yield return null;

                if (explorer != null)
                {
                    explorer.CinematicOverride = false;
                    explorer.SetLookDirection(138f, -6f);
                    explorer.ClampCenterYaw = 138f;
                    explorer.ClampYawRange = 30f;
                    explorer.LookClamped = true;
                    explorer.GlanceLocked = false;
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = false;
                }

                if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene02_TerrifiedWakeAndMomShout());
            }
            else
            {
                fade = 0f;
                if (eyelids)
                {
                    bool fullyDone = false;
                    yield return eyelids.PlayWakingSequence(
                        onHalfAwake: () =>
                        {
                            objective = "Wedding Day — 4:00 AM";
                            if (nokia) nokia.TriggerIncomingCall();
                        },
                        onFullyAwake: () => { fullyDone = true; }
                    );
                    while (!fullyDone) yield return null;
                }
                else
                {
                    yield return FadeFromBlack(1.6f);
                    objective = "Wedding Day — 4:00 AM";
                    if (nokia) nokia.TriggerIncomingCall();
                }

                if (explorer != null)
                {
                    explorer.SetLookDirection(138f, -6f);
                    explorer.ClampCenterYaw = 138f;
                    explorer.ClampYawRange = 25f;
                    explorer.LookClamped = true;
                    explorer.GlanceLocked = false;
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = false;
                }

                if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene01_WakingDialogue());
            }

            if (explorer != null)
            {
                explorer.LookClamped = false;
                explorer.ControlsLocked = true;
            }

            yield return RiseFromBed();

            isStandingUp = true;
            UnlockPlayer();

            if (fromNightmare)
            {
                // Spoken right as she steps out of bed onto the floor:
                // "Why did I have a dream like that...?" / "Who is calling me? Brother...?"
                if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene02_AfterGettingOutOfBed());
            }
            else
            {
                if (explorer != null) explorer.MovementLocked = true;
                objective = "Look around";

                float lookActiveTime = 0f;
                float lookSafety = 0f;
                while (lookActiveTime < 2.0f && lookSafety < 10.0f)
                {
                    lookSafety += Time.deltaTime;
                    float mouseDelta = Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y"));
                    if (mouseDelta > 0.02f) lookActiveTime += Time.deltaTime;
                    yield return null;
                }

                if (explorer != null) explorer.MovementLocked = false;
            }

            hasMovedAround = true;
            objective = "Answer Brother's call at the bedroom mirror table";
            yield return new WaitUntil(() => currentScene != GameScene.Scene02_WakingUpAndPhone);
        }

        IEnumerator RiseFromBed()
        {
            var cam = MainCam;
            if (!cam) yield break;

            if (explorer != null)
            {
                explorer.CinematicOverride = true;
                explorer.FreezeRigPosition = true;
            }
            try
            {
                // Single continuous organic AAA first-person rising-from-bed motion (ZERO robotic stop-start pauses!):
                // Phase 1 (0..0.38): Push upright off pillow with subtle left-hand mattress weight roll
                // Phase 2 (0.38..0.68): Swing legs smoothly to the east bed edge with slight downward weight dip
                // Phase 3 (0.68..1.00): Push up cleanly onto feet facing the glowing ringing Nokia phone!
                Vector3 p0 = new Vector3(-9.79f, 24.55f, 25.05f);
                Vector3 p1 = new Vector3(-9.12f, 24.86f, 24.76f);
                Vector3 p2 = new Vector3(-8.22f, 24.90f, 24.44f);
                Vector3 p3 = new Vector3(-7.40f, 23.70f + ForestExploration.StandingEyeHeight + 0.03f, 24.20f);
                Quaternion r0 = Quaternion.Euler(-6f, 138f, 0f);
                Quaternion r1 = Quaternion.Euler(14f, 108f, -4.2f);
                Quaternion r2 = Quaternion.Euler(16f,  84f,  3.2f);
                Quaternion r3 = Quaternion.Euler( 4f,  82f,  0f);

                const float totalDur = 3.45f;
                float elapsed = 0f;
                while (elapsed < totalDur)
                {
                    elapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(elapsed / totalDur);
                    Vector3 pos;
                    Quaternion rot;
                    if (u < 0.36f)
                    {
                        float s = Mathf.SmoothStep(0f, 1f, u / 0.36f);
                        pos = Vector3.Lerp(p0, p1, s);
                        rot = Quaternion.Slerp(r0, r1, s);
                    }
                    else if (u < 0.68f)
                    {
                        float s = Mathf.SmoothStep(0f, 1f, (u - 0.36f) / 0.32f);
                        pos = Vector3.Lerp(p1, p2, s);
                        pos.y -= Mathf.Sin(s * Mathf.PI) * 0.055f; // Natural hip-swing dip on bed edge!
                        rot = Quaternion.Slerp(r1, r2, s);
                    }
                    else
                    {
                        float s = Mathf.SmoothStep(0f, 1f, (u - 0.68f) / 0.32f);
                        pos = Vector3.Lerp(p2, p3, s);
                        pos.y += Mathf.Sin(s * Mathf.PI) * 0.035f; // Gentle push-off momentum before settling!
                        rot = Quaternion.Slerp(r2, r3, s);
                    }
                    // Subtle organic human post-nightmare breathing micro-sway
                    float breath = Mathf.Sin(elapsed * 3.8f) * 0.008f;
                    pos.y += breath;
                    cam.transform.SetPositionAndRotation(pos, rot);
                    yield return null;
                }

                if (explorer != null) explorer.FreezeRigPosition = false;
                TeleportPlayer(p3, r3);
            }
            finally
            {
                if (explorer != null)
                {
                    explorer.FreezeRigPosition = false;
                    explorer.CinematicOverride = false;
                }
            }
        }

        // ================================================================
        // SCENE 03 — AFTER PHONE CALL: MOTHER CALLS FROM OUTSIDE
        // ================================================================
        public void OnPhoneCallComplete()
        {
            if (currentScene != GameScene.Scene02_WakingUpAndPhone) return;
            BeginSequence(MotherCallsMorningSequence());
        }

        IEnumerator MotherCallsMorningSequence()
        {
            currentScene = GameScene.Scene03_MotherCallsDoor;
            objective = "";

            yield return new WaitForSeconds(1.2f);
            if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene02_MorningLines());

            objective = "Open the bedroom door and meet Mother";
            if (bridalDoor && bridalDoor.isOpen) OnBedroomDoorOpened();
        }

        public void OnBedroomDoorOpened()
        {
            if (currentScene == GameScene.Scene03_MotherCallsDoor)
                StartCoroutine(Scene04_LivingRoomSequence());
        }
    }
}
