using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        // ================================================================
        // SCENE 04 — LIVING ROOM: WALK TO MIDDLE OF HOUSE -> AUTO-APPROACH SEATED MOTHER
        // ================================================================
        IEnumerator Scene04_LivingRoomSequence()
        {
            currentScene = GameScene.Scene04_LivingRoom;
            objective = "Walk out to the living room and talk to Mother";
            if (ambience) ambience.SetScene(AmbienceScene.Morning);

            if (mother)
            {
                mother.gameObject.SetActive(true);
                mother.MoveToPosition(MotherPosition.LivingRoom);
            }

            HingedOpening door = bridalDoor;

            // Wait until the Bride walks out of her room into the MIDDLE of the living room (or near Mother's chair)
            bool autoTriggered = false;
            while (!autoTriggered && currentScene == GameScene.Scene04_LivingRoom)
            {
                var cam = MainCam;
                if (cam != null && (door == null || door.isOpen))
                {
                    Vector3 p = cam.transform.position;
                    bool inMiddleOfLivingRoom = p.x > -4.6f && p.z < 21.6f && p.y > 24.4f;
                    float distToMother = mother != null
                        ? Vector2.Distance(new Vector2(p.x, p.z), new Vector2(mother.transform.position.x, mother.transform.position.z))
                        : 99f;

                    if (inMiddleOfLivingRoom || distToMother < 2.8f)
                    {
                        autoTriggered = true;
                        break;
                    }
                }
                yield return null;
            }

            if (currentScene == GameScene.Scene04_LivingRoom)
                yield return PlayLivingRoomCinematicAndDialogue();
        }

        public void OnMotherTalkedLivingRoom()
        {
            if (currentScene == GameScene.Scene04_LivingRoom)
                BeginSequence(PlayLivingRoomCinematicAndDialogue());
        }

        IEnumerator PlayLivingRoomCinematicAndDialogue()
        {
            objective = "Mother is speaking with you";
            LockPlayer();

            var cam = MainCam;
            if (cam != null && mother != null)
            {
                // Auto-walk smoothly over near Mother's teak armchair while looking warmly at Mother sitting
                Vector3 chairPos = MotherNPC.LivingRoomChairBase;
                Vector3 chairFwd = MotherNPC.LivingRoomChairForward;
                Vector3 targetP = chairPos + chairFwd * 1.48f;
                targetP.y = 23.71f + ForestExploration.StandingEyeHeight;

                Vector3 lookTarget = mother.GetHeadWorldPosition();
                Quaternion targetR = Quaternion.LookRotation((lookTarget - targetP).normalized);

                yield return AutoWalkCameraTo(targetP, lookTarget, 2.2f);
                TeleportPlayer(targetP, targetR);

                float centerYaw = targetR.eulerAngles.y;
                float centerPitch = Mathf.DeltaAngle(0f, targetR.eulerAngles.x);
                if (explorer != null)
                {
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = false;
                    explorer.LookClamped = true;
                    explorer.ClampCenterYaw = centerYaw;
                    explorer.ClampYawRange = 25f;
                    explorer.GlanceLocked = false;
                    explorer.SetLookDirection(centerYaw, centerPitch);
                }
            }

            // Living room seated conversation: why Mom woke up so early -> wedding prep -> tells Bride to go clean up
            if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene03_LivingAreaLines());

            // Mother STAYS SITTING on her living room chair while the player goes to wash her face!
            if (mother)
            {
                mother.gameObject.SetActive(true);
                mother.SetPoseState(MotherPoseState.Sitting);
            }

            if (explorer != null)
            {
                explorer.LookClamped = false;
                explorer.MovementLocked = false;
            }
            UnlockPlayer();

            currentScene = GameScene.Scene05_Preparation;
            objective = "Go to the kitchen to wash your face (0/3)";
        }

        public void OnFaceWashComplete()
        {
            // Player walks back to her bedroom and CLICKS on the dressing table (no premature doorway auto-trigger!)
            objective = "Return to your bedroom and click the dressing table";
            if (bridalDoor != null && !bridalDoor.isOpen)
                bridalDoor.Open();
        }

        // ================================================================
        // SCENE 05 — DRESSING TABLE: CLICK TABLE -> AUTO-SIT -> MOM WALKS IN TO LEFT -> AUTO-GLANCE & TALK
        // ================================================================
        public void OnPreparationStarted()
        {
            if (currentScene == GameScene.Scene05_Preparation)
                BeginSequence(PlayPreparationSequence());
        }

        IEnumerator PlayPreparationSequence()
        {
            objective = "Sitting at the dressing table";
            LockPlayer();

            var cam = MainCam;
            if (MakeupMirrorStation.Instance != null)
                MakeupMirrorStation.Instance.EnsureChair();

            // 1. Player smoothly walks to the Bridal Dressing Chair and AUTO-SITS facing the mirror
            Vector3 seatPos = new Vector3(-4.534f, 24.72f, 23.796f);
            Vector3 mirrorLookPt = new Vector3(-3.90f, 24.72f, 24.00f);
            Quaternion mirrorRot = Quaternion.LookRotation((mirrorLookPt - seatPos).normalized);

            if (cam != null)
            {
                Vector3 startP = cam.transform.position;
                Quaternion startR = cam.transform.rotation;
                Vector3 approachStand = new Vector3(-4.95f, 23.70f + ForestExploration.StandingEyeHeight, 23.62f);

                const float sitDur = 1.75f;
                for (float t = 0f; t < sitDur; t += Time.deltaTime)
                {
                    float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / sitDur));
                    Vector3 curP;
                    if (u < 0.55f)
                    {
                        float wu = u / 0.55f;
                        curP = Vector3.Lerp(startP, approachStand, wu);
                        curP.y += Mathf.Sin(wu * Mathf.PI * 3f) * 0.016f; // Natural human steps approaching chair
                    }
                    else
                    {
                        float su = (u - 0.55f) / 0.45f;
                        curP = Vector3.Lerp(approachStand, seatPos, Mathf.SmoothStep(0f, 1f, su));
                        curP.y -= Mathf.Sin(su * Mathf.PI) * 0.025f; // Natural seated cushion settle dip!
                    }
                    Quaternion curR = Quaternion.Slerp(startR, mirrorRot, u);

                    if (explorer != null)
                        explorer.MoveRigAndCamera(curP, curR, seated: u >= 0.55f);
                    else
                        cam.transform.SetPositionAndRotation(curP, curR);
                    yield return null;
                }
                TeleportPlayer(seatPos, mirrorRot, seated: true);
                if (explorer != null)
                {
                    explorer.CinematicOverride = true;
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = true;
                }
            }

            // 2. WHILE Bride sits facing the mirror, Mother stands up from her living room chair,
            //    walks through the bedroom door, walks BEHIND the Bride, and steps to her LEFT side!
            if (bridalDoor != null && !bridalDoor.isOpen)
                bridalDoor.Open();

            Vector3 motherLeftSpot = new Vector3(-5.10f, 23.70f, 24.48f); // Clean open floor right at Bride's LEFT side!
            if (mother != null)
            {
                mother.gameObject.SetActive(true);
                float distFromDoor = Vector2.Distance(
                    new Vector2(mother.transform.position.x, mother.transform.position.z),
                    new Vector2(-6.75f, 21.10f));
                if (distFromDoor > 6.5f)
                {
                    mother.SetPoseState(MotherPoseState.Standing);
                    mother.transform.position = new Vector3(-3.8f, 23.70f, 19.6f);
                }

                Vector3[] walkPath =
                {
                    new(-5.8f, 23.70f, 20.5f),   // Approach bridal bedroom door from living room
                    new(-6.75f, 23.70f, 21.25f), // Pass cleanly through bedroom doorway
                    new(-6.15f, 23.70f, 23.25f), // Walk BEHIND the seated Bride
                    new(-5.65f, 23.70f, 24.25f), // Curve around behind her left shoulder
                    motherLeftSpot               // Arrive right on the Bride's LEFT side on open floor!
                };

                yield return mother.WalkAlongPath(walkPath, seatPos, speed: 1.38f);
            }

            // 3. Player AUTO-GLANCES LEFT toward Mother standing beside her!
            if (cam != null && mother != null)
            {
                Vector3 momFace = mother.GetHeadWorldPosition();
                Quaternion glanceLeftRot = Quaternion.LookRotation((momFace - seatPos).normalized);
                yield return GlideCamera(seatPos, seatPos, cam.transform.rotation, glanceLeftRot, 0.95f);

                float momYaw = glanceLeftRot.eulerAngles.y;
                float momPitch = Mathf.DeltaAngle(0f, glanceLeftRot.eulerAngles.x);
                if (explorer != null)
                {
                    explorer.CinematicOverride = false;
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = false;
                    explorer.LookClamped = true;
                    explorer.ClampCenterYaw = momYaw;
                    explorer.ClampYawRange = 32f;
                    explorer.GlanceLocked = false;
                    explorer.SetLookDirection(momYaw, momPitch);
                }
            }

            // 4. Emotional heart-to-heart: Mom admires her beautiful daughter on her happy wedding day,
            //    gets gently sad/emotional, and Bride comforts her warmly.
            objective = "Talking with Mother at the dressing table";
            if (narrative) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene05_PreparationLines());

            // 5. Resident-Evil-style intimate vanity mirror push-in transition seamlessly into the Opening Cinematic!
            objective = "";
            LockPlayer();
            if (cam != null)
            {
                float origFov = cam.fieldOfView;
                if (explorer != null)
                {
                    explorer.CinematicOverride = true;
                    explorer.LookClamped = false;
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = true;
                }

                Quaternion fromRot = cam.transform.rotation;
                Vector3 mirrorPushEnd = seatPos + (mirrorLookPt - seatPos).normalized * 0.24f + Vector3.up * 0.02f;
                const float bridgeDur = 2.15f;
                for (float t = 0f; t < bridgeDur; t += Time.deltaTime)
                {
                    float u = Mathf.Clamp01(t / bridgeDur);
                    float turnU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.62f));
                    float pushU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.18f) / 0.82f));
                    Vector3 curP = Vector3.Lerp(seatPos, mirrorPushEnd, pushU);
                    curP.y += Mathf.Sin(t * 1.9f) * 0.004f; // Subtle calm bridal breath
                    Quaternion curR = Quaternion.Slerp(fromRot, mirrorRot, turnU);

                    if (explorer != null)
                        explorer.MoveRigAndCamera(curP, curR, seated: true);
                    else
                        cam.transform.SetPositionAndRotation(curP, curR);

                    cam.fieldOfView = Mathf.Lerp(origFov, Mathf.Max(38f, origFov - 9f), pushU);
                    if (u > 0.52f)
                        SetFadeImmediate(Mathf.SmoothStep(0f, 1f, (u - 0.52f) / 0.48f));

                    yield return null;
                }
                SetFadeImmediate(1f);
                cam.fieldOfView = origFov;
            }
            else
            {
                yield return FadeToBlack(1.05f);
            }
            yield return new WaitForSeconds(0.28f);
            yield return PlayFullKhmerWeddingOpeningCinematic();
        }
    }
}
