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

                // VIOLENT SHOCKED WAKE-UP: loud gasp + panicked camera jolt + rapid wide-eyed snap open!
                fade = 0f;
                if (sfx && clipShockGasp) sfx.PlayOneShot(clipShockGasp, 1.0f);
                StartCoroutine(ShakeCamera(0.75f, 0.055f));

                Vector3 shockBoltPos = pillowPos + new Vector3(0.08f, 0.16f, -0.04f);
                Quaternion shockBoltRot = Quaternion.Euler(4f, 138f, -5f);
                Quaternion panicLeft = Quaternion.Euler(2f, 114f, -3f);
                Quaternion panicRight = Quaternion.Euler(3f, 158f, 3f);

                if (eyelids)
                {
                    bool shockDone = false;
                    StartCoroutine(eyelids.PlayShockWakeSequence(
                        onEyesOpen: () => { objective = "Wedding Day — 4:00 AM"; },
                        onFullyAwake: () => { shockDone = true; }
                    ));
                    // Sharp jolt upright + frantic panicked glance left/right in bed as eyes fly open
                    yield return GlideCamera(pillowPos, shockBoltPos, pillowRot, shockBoltRot, 0.24f);
                    yield return GlideCamera(shockBoltPos, shockBoltPos, shockBoltRot, panicLeft, 0.32f);
                    yield return GlideCamera(shockBoltPos, shockBoltPos, panicLeft, panicRight, 0.38f);
                    yield return GlideCamera(shockBoltPos, pillowPos, panicRight, pillowRot, 0.42f);
                    while (!shockDone) yield return null;
                }
                else
                {
                    yield return FadeFromBlack(0.25f);
                    objective = "Wedding Day — 4:00 AM";
                    yield return GlideCamera(pillowPos, shockBoltPos, pillowRot, shockBoltRot, 0.24f);
                    yield return GlideCamera(shockBoltPos, pillowPos, shockBoltRot, pillowRot, 0.40f);
                }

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
                Vector3 pillowPos = new Vector3(-9.79f, 24.55f, 25.05f);
                Quaternion pillowRot = Quaternion.Euler(-6f, 138f, 0f);
                Vector3 sitPos = new Vector3(-9.15f, 24.85f, 24.75f);
                Quaternion sitRot = Quaternion.Euler(15f, 105f, 0f);
                Vector3 edgePos = new Vector3(-8.20f, 24.95f, 24.45f);
                Quaternion edgeRot = Quaternion.Euler(12f, 82f, 0f);
                Vector3 standPos = new Vector3(-7.40f, 23.70f + ForestExploration.StandingEyeHeight + 0.03f, 24.20f);
                Quaternion standRot = Quaternion.Euler(4f, 82f, 0f);

                yield return GlideCamera(pillowPos, sitPos, pillowRot, sitRot, 1.4f);
                yield return new WaitForSeconds(0.15f);
                yield return GlideCamera(sitPos, edgePos, sitRot, edgeRot, 1.3f);
                yield return new WaitForSeconds(0.15f);
                yield return GlideCamera(edgePos, standPos, edgeRot, standRot, 1.5f);

                if (explorer != null) explorer.FreezeRigPosition = false;
                TeleportPlayer(standPos, standRot);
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
