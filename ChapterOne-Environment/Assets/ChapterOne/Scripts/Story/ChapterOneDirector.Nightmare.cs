using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        // Winding left-right forest trail far away from BOTH the Big Tree and the Wedding House.
        public static readonly Vector2[] ForestNightmareTrail =
        {
            new(-1240f, 560f),      // 0: Unconscious wake-up clearing deep in western jungle
            new(-1145f, 625f),      // 1: Bend 1 — curves RIGHT (East-Northeast)
            new(-1215f, 710f),      // 2: Bend 2 — curves LEFT (Northwest)
            new(-1055f, 775f),      // 3: Bend 3 — curves RIGHT (East-Northeast)
            new(-1110f, 865f),      // 4: Bend 4 — curves LEFT (Northwest)
            new(-935f,  910f),      // 5: Bend 5 — curves RIGHT toward Sacred Glade
            new(-946.3f, 938.0f),   // 6: Big Tree auto-walk cinematic trigger (dead-center front glade bay)
            new(-937.64f, 948.73f)  // 7: Stop position dead-center behind the tall Longvek crying woman's back
        };

        public static readonly Vector3 SacredTreeGhostPos = new(-935f, 20.88f, 952f);

        // ================================================================
        // SCENE 00 — OPENING NIGHTMARE IN THE HORROR FOREST
        // ================================================================
        IEnumerator Scene00_ForestNightmareSequence()
        {
            currentScene = GameScene.Scene00_ForestNightmare;
            isStandingUp = false;
            hasPickedUpFlashlightOnce = false;
            shadowScareFlash = 0f;
            LockPlayer();
            if (lighting)
            {
                lighting.nightMoonIntensity = 0.48f;
                lighting.nightFogDensity = 0.0046f;
            }
            SetAtmosphere(AtmosphereStage.NightHorror);
            RenderSettings.fogDensity = 0.0046f;
            // Silence AmbienceController during forest nightmare so ONLY Wind+Leaves and Ghost Crying play during the walk
            if (ambience) ambience.SetScene(AmbienceScene.Silent);

            if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(true);

            Vector2 spawnXZ = ForestNightmareTrail[0];
            float spawnGroundY = GroundHeightAt(spawnXZ.x, spawnXZ.y);
            Vector2 bend1XZ = ForestNightmareTrail[1];
            Vector3 toBend1 = new Vector3(bend1XZ.x - spawnXZ.x, 0f, bend1XZ.y - spawnXZ.y).normalized;
            float wakeYaw = Mathf.Atan2(toBend1.x, toBend1.z) * Mathf.Rad2Deg;

            // Place Ghost Woman cleanly IN FRONT & DEAD-CENTER facing the middle of the colossal Sacred World Tree (38.9 deg)
            Vector3 ghostWorldPos = new Vector3(SacredTreeGhostPos.x, GroundHeightAt(SacredTreeGhostPos.x, SacredTreeGhostPos.z), SacredTreeGhostPos.z);
            if (ghostWoman)
            {
                ghostWoman.transform.SetPositionAndRotation(ghostWorldPos, Quaternion.Euler(0f, 38.9f, 0f));
                if (clipWomanCrying && !ghostWoman.cryingClip) ghostWoman.cryingClip = clipWomanCrying;
                if (clipNeckCrack && !ghostWoman.neckCrackClip) ghostWoman.neckCrackClip = clipNeckCrack;
                if (clipScream && !ghostWoman.screamClip) ghostWoman.screamClip = clipScream;
                if (clipHorrorTensionClimb && !ghostWoman.tensionClimbClip) ghostWoman.tensionClimbClip = clipHorrorTensionClimb;
                ghostWoman.concealFaceInChapterOne = true;
                ghostWoman.EnforceChapterOneFaceConcealment();
                ghostWoman.SetState(GhostAnimState.Crying);
                ghostWoman.SetCryingAudioActive(false);
                ghostWoman.StopHorrorTension(immediate: true);
            }

            if (forestFlashlight) forestFlashlight.gameObject.SetActive(false);
            hasPickedUpFlashlightOnce = true;

            Vector2 toTreeXZ = (new Vector2(-880f, 1020f) - spawnXZ).normalized;
            if (explorer != null)
            {
                explorer.RestrictToCompound = false;
                explorer.FlashlightUnlocked = false;
                if (explorer.flashlight) explorer.flashlight.enabled = false;
                explorer.WalkSpeedMultiplier = 2.25f;
                explorer.SetOpenDreamZone(spawnXZ, toTreeXZ, backAllowance: 38f,
                    minX: -1650f, maxX: -560f, minZ: 460f, maxZ: 1380f);
            }

            // PHASE 1: UNCONSCIOUS ON FOREST FLOOR -> GLANCE CONFUSED & HEAR CRYING
            if (explorer != null) explorer.CinematicOverride = true;
            Vector3 lyingPos = new Vector3(spawnXZ.x, spawnGroundY + 0.30f, spawnXZ.y);
            Quaternion lyingRot = Quaternion.Euler(-12f, wakeYaw, -14f);
            var cam = MainCam;
            if (cam) cam.transform.SetPositionAndRotation(lyingPos, lyingRot);
            TeleportPlayer(lyingPos, lyingRot);

            fade = 0f;
            objective = "";

            float spawnDistToTree = Vector2.Distance(spawnXZ, new Vector2(-880f, 1020f));
            float bigTreeToGhostDist = Mathf.Max(20f, Vector2.Distance(new Vector2(-880f, 1020f), new Vector2(ghostWorldPos.x, ghostWorldPos.z)));
            if (explorer != null)
            {
                explorer.MuteForestWind = false;
                explorer.ClearingBlend = 0f; // Inside forest: real wind + leaves only!
            }
            if (ghostWoman)
            {
                // Wake-up spot starts gently near 0% (faint 3% distant crying) -> climbs 0%->20% to Big Tree dialog, then 20%->100% to Ghost!
                ghostWoman.LockCryBeaconToBody(0.03f);
                ghostWoman.SetCryingAudioActive(true, 0.03f, fadeInFromSilence: true);
                // Keep horror sound completely OFF during forest walk and Big Tree approach;
                // the unified horror sound flow begins ONLY at the betrayal dialogue!
                ghostWoman.StopHorrorTension(immediate: true);
            }

            if (eyelids)
            {
                fade = 1f;
                yield return WaitSecondsOrSkip(1.8f);
                fade = 0f;

                if (!SceneSkipRequested)
                {
                    bool awake = false;
                    Coroutine wakeCo = StartCoroutine(eyelids.PlayWakingSequence(onHalfAwake: null, onFullyAwake: () => { awake = true; }));
                    while (!awake && !SceneSkipRequested) yield return null;
                    if (SceneSkipRequested && wakeCo != null)
                    {
                        StopCoroutine(wakeCo);
                        eyelids.openAmount = 1f;
                        eyelids.drowsiness = 0f;
                    }
                }
            }
            else
            {
                fade = 1f;
                yield return WaitSecondsOrSkip(1.8f);
                if (!SceneSkipRequested) yield return FadeFromBlack(1.4f);
            }

            if (!SceneSkipRequested)
            {
                Vector3 proppedPos = new Vector3(spawnXZ.x, spawnGroundY + 0.58f, spawnXZ.y);
                Quaternion glanceLeft = Quaternion.Euler(-4f, wakeYaw - 48f, -5f);
                Quaternion glanceRight = Quaternion.Euler(-2f, wakeYaw + 54f, 4f);
                Quaternion glanceBackL = Quaternion.Euler(4f, wakeYaw - 28f, -2f);
                Quaternion lookTowardTrail = Quaternion.Euler(2f, wakeYaw, 0f);

                yield return GlideCamera(lyingPos, proppedPos, lyingRot, glanceLeft, 1.15f);
                yield return WaitSecondsOrSkip(0.20f);
                yield return GlideCamera(proppedPos, proppedPos, glanceLeft, glanceRight, 1.30f);
                yield return WaitSecondsOrSkip(0.18f);
                yield return GlideCamera(proppedPos, proppedPos, glanceRight, glanceBackL, 0.95f);

                if (narrative && !SceneSkipRequested) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene00_ForestWakeLines());

                Vector3 standPos = new Vector3(spawnXZ.x, spawnGroundY + ForestExploration.StandingEyeHeight, spawnXZ.y);
                Quaternion curRot = MainCam ? MainCam.transform.rotation : glanceBackL;
                yield return GlideCamera(proppedPos, standPos, curRot, lookTowardTrail, 1.25f);
                if (explorer != null) explorer.CinematicOverride = false;
                if (!SceneSkipRequested) TeleportPlayer(standPos, lookTowardTrail);
            }

            // PHASE 2: STAND UP & EXPLORE THE DARK FOREST
            if (!SceneSkipRequested)
            {
                isStandingUp = true;
                UnlockPlayer();
                if (explorer != null)
                {
                    explorer.RestrictToCompound = false;
                    explorer.FlashlightUnlocked = false;
                    if (explorer.flashlight) explorer.flashlight.enabled = false;
                    explorer.WalkSpeedMultiplier = 2.25f;
                    explorer.SetOpenDreamZone(spawnXZ, toTreeXZ, backAllowance: 38f,
                        minX: -1650f, maxX: -560f, minZ: 460f, maxZ: 1380f);
                }

                if (narrative && !SceneSkipRequested) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene00_AfterFlashlightLines());
            }

            // PHASE 3: OPEN FOREST EXPLORATION — WIND+LEAVES -> CLEAR WIND ONLY, 0%->60% TENSION & 3-STEP TASK FLOW
            objective = SceneSkipRequested ? "" : "Follow the crying sound";
            bool playedBigTreeZoom = false;
            bool playedCryingZoom = false;
            Vector3 treeBase = new(-880f, 20.88f, 1020f);
            Vector3 treeCenter = new(-880f, 118f, 1020f);
            Vector2 ghostXZ = new(ghostWorldPos.x, ghostWorldPos.z);
            Vector2 treeXZ = new(treeBase.x, treeBase.z);

            while (currentScene == GameScene.Scene00_ForestNightmare && !SceneSkipRequested)
            {
                cam = MainCam;
                if (cam)
                {
                    Vector3 cur = cam.transform.position;
                    Vector2 cur2 = new(cur.x, cur.z);
                    if (Vector2.Distance(cur2, spawnXZ) > 6f) hasMovedAround = true;

                    float distToGhost = Vector2.Distance(cur2, ghostXZ);
                    float distToTree = Vector2.Distance(cur2, treeXZ);

                    // Inside forest trees (distToTree > 340m): Grass-Wind + Leaves ONLY (ClearingBlend = 0)
                    // Open clear spot outside forest (distToTree <= 305m): Pure Wind ONLY (ClearingBlend = 1)
                    if (explorer != null)
                        explorer.ClearingBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(340f, 305f, distToTree));

                    if (ghostWoman)
                    {
                        // NO horror tension music during forest walk or Big Tree approach — ONLY wind + ghost crying!
                        // Two-stage low-to-high crying distance curve:
                        //   1) Wake-up spot -> Big Tree dialog (distToTree > 326m): 0% -> 20%
                        //   2) Big Tree dialog -> Ghost (distToTree <= 326m -> distToGhost 22m): 20% -> 100%
                        float cryLevel;
                        if (distToTree > 326f)
                        {
                            float uForest = Mathf.Clamp01((spawnDistToTree - distToTree) / Mathf.Max(10f, spawnDistToTree - 326f));
                            cryLevel = Mathf.Lerp(0.02f, 0.20f, uForest);
                        }
                        else
                        {
                            float clearingStartDistToGhost = Mathf.Max(22f, 326f - bigTreeToGhostDist);
                            float uClearing = Mathf.Clamp01((clearingStartDistToGhost - distToGhost) / Mathf.Max(10f, clearingStartDistToGhost - 22f));
                            cryLevel = Mathf.Lerp(0.20f, 1.00f, uClearing);
                        }
                        ghostWoman.LockCryBeaconToBody(cryLevel);
                    }

                    // Forest trees open toward the Sacred Big Tree clearing around ~300-326m.
                    // Trigger Big Tree zoom + "the crying sound is coming from under that giant tree..." -> Task: "Go to the big tree"
                    bool exitedForestClearing = distToTree <= 326f;
                    if (!playedBigTreeZoom && exitedForestClearing)
                    {
                        Vector2 fwd2 = new Vector2(cam.transform.forward.x, cam.transform.forward.z);
                        float horizAlign = fwd2.sqrMagnitude > 0.001f
                            ? Vector2.Dot(fwd2.normalized, (treeXZ - cur2).normalized)
                            : 0f;
                        float alignTree = Vector3.Dot(cam.transform.forward, (treeCenter - cur).normalized);
                        if ((horizAlign > 0.45f || alignTree > 0.35f || distToTree <= 290f) && HasClearLineOfSight(cur, treeCenter, minClearDist: 35f))
                        {
                            playedBigTreeZoom = true;
                            yield return CinematicZoomLookAt(
                                treeCenter,
                                36f,
                                ChapterOneNarrative.Scene00_ForestMidTrailLines(),
                                onPeakZoom: () => { objective = "Go to the big tree"; }
                            );
                        }
                    }

                    if (playedBigTreeZoom && !playedCryingZoom && distToGhost <= 68f)
                    {
                        Vector3 ghostTarget = ghostWorldPos + Vector3.up * 1.58f;
                        float lookAlign = Vector3.Dot(cam.transform.forward, (ghostTarget - cur).normalized);
                        if ((lookAlign > 0.55f || distToGhost <= 48f) && HasClearLineOfSight(cur, ghostTarget, minClearDist: Mathf.Max(10f, distToGhost - 4f)))
                        {
                            playedCryingZoom = true;
                            yield return CinematicZoomLookAt(
                                ghostTarget,
                                14f,
                                ChapterOneNarrative.Scene00_NearTreeCryingLines(),
                                onPeakZoom: () => { objective = "Discover what is under the big tree"; }
                            );
                        }
                    }

                    if (distToGhost <= 22f) break;
                }
                yield return null;
            }

            // PHASE 4: BIG TREE AUTO-WALK CINEMATIC & GHOST CONFRONTATION
            SequenceBusy = true;
            try
            {
                if (!SceneSkipRequested)
                {
                LockPlayer();
                objective = "";
                if (ghostWoman)
                {
                    // Reached the ghost: fade out and stop crying cleanly!
                    ghostWoman.FadeOutAndStopCrying(0.45f);
                    ghostWoman.SetState(GhostAnimState.Crying);
                    // Keep horror sound at 0% until the betrayal dialogue ("But he lied to me...") begins!
                    ghostWoman.StopHorrorTension(immediate: true);
                }

                Vector2 wpEntry = ForestNightmareTrail[ForestNightmareTrail.Length - 2];
                Vector2 wpStop = ForestNightmareTrail[ForestNightmareTrail.Length - 1];

                Vector3 curEye = MainCam ? MainCam.transform.position : new Vector3(wpEntry.x, spawnGroundY + ForestExploration.StandingEyeHeight, wpEntry.y);
                Vector3 midGladePos = new Vector3(wpEntry.x, GroundHeightAt(wpEntry.x, wpEntry.y) + ForestExploration.StandingEyeHeight, wpEntry.y);
                Vector3 stopBehindPos = new Vector3(wpStop.x, GroundHeightAt(wpStop.x, wpStop.y) + ForestExploration.StandingEyeHeight, wpStop.y);
                // Dead-level eye-to-eye look target (matches player standing eye height so player NEVER looks down at ghost)
                float levelEyeY = Mathf.Max(ghostWorldPos.y + ForestExploration.StandingEyeHeight, stopBehindPos.y);
                Vector3 ghostBackLook = new Vector3(ghostWorldPos.x, levelEyeY, ghostWorldPos.z);

                if (Vector2.Distance(new Vector2(curEye.x, curEye.z), wpStop) > 12f)
                    yield return AutoWalkCameraTo(midGladePos, ghostBackLook, 2.4f);

                yield return AutoWalkCameraTo(stopBehindPos, ghostBackLook, 2.8f);

                if (ghostWoman) ghostWoman.SetCryingAudioActive(false);

                cam = MainCam;
                float baseYaw = cam ? cam.transform.eulerAngles.y : 0f;
                if (explorer != null)
                {
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = false;
                    explorer.LookClamped = true;
                    explorer.ClampCenterYaw = baseYaw;
                    explorer.ClampYawRange = 18f;
                    explorer.GlanceLocked = false;
                }

                // PHASE 5: BRIDE ASKS -> LOVE & PROMISES (STILL 0%) -> BETRAYAL CUE STARTS SINGLE 0% -> 50% FLOW!
                if (narrative && !SceneSkipRequested) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene00_BrideAsksGhostLines());
                if (ghostWoman && !SceneSkipRequested)
                    ghostWoman.SetState(GhostAnimState.Storytelling);

                if (narrative && !SceneSkipRequested) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene00_GhostStory_LoveAndPromises());
                Vector3 s1Raw = Vector3.Lerp(stopBehindPos, new Vector3(ghostWorldPos.x, stopBehindPos.y, ghostWorldPos.z), 0.16f);
                Vector3 s1Pos = new Vector3(s1Raw.x, GroundHeightAt(s1Raw.x, s1Raw.z) + ForestExploration.StandingEyeHeight, s1Raw.z);
                if (!SceneSkipRequested) yield return AutoWalkCameraTo(s1Pos, new Vector3(ghostWorldPos.x, s1Pos.y, ghostWorldPos.z), 0.9f);

                // EXACT CUE ("But he lied to me..." / betrayal): start ONE continuous horror flow smoothly from 0% -> 50%!
                if (ghostWoman && !SceneSkipRequested)
                {
                    ghostWoman.StartHorrorTension(0.0f);
                    ghostWoman.SetHorrorTension(0.24f, 0.35f);
                }
                if (narrative && !SceneSkipRequested) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene00_GhostStory_BetrayalAndSuffering());
                Vector3 s2Raw = Vector3.Lerp(stopBehindPos, new Vector3(ghostWorldPos.x, stopBehindPos.y, ghostWorldPos.z), 0.30f);
                Vector3 s2Pos = new Vector3(s2Raw.x, GroundHeightAt(s2Raw.x, s2Raw.z) + ForestExploration.StandingEyeHeight, s2Raw.z);
                if (ghostWoman && !SceneSkipRequested) ghostWoman.SetHorrorTension(0.34f, 0.50f);
                if (!SceneSkipRequested) yield return AutoWalkCameraTo(s2Pos, new Vector3(ghostWorldPos.x, s2Pos.y, ghostWorldPos.z), 0.9f);

                if (ghostWoman && !SceneSkipRequested) ghostWoman.SetState(GhostAnimState.AngerBuilding);
                if (forestFlashlight && !SceneSkipRequested) forestFlashlight.SetHorrorFlicker(0.38f);
                yield return WaitSecondsOrSkip(0.55f);

                if (narrative && !SceneSkipRequested) yield return narrative.PlayAndWait(ChapterOneNarrative.Scene00_GhostStory_AngerAndSnap());

                // PHASE 6A: SLOW TURN & GLANCE AT PLAYER -> HORROR SOUND HITS MAX!
                yield return WaitSecondsOrSkip(0.20f);
                if (!SceneSkipRequested && explorer != null)
                {
                    explorer.CinematicOverride = true;
                    explorer.LookClamped = false;
                    explorer.ControlsLocked = true;
                    explorer.GlanceLocked = true;
                }
                if (forestFlashlight && !SceneSkipRequested) forestFlashlight.SetHorrorFlicker(0.75f);

                Vector3 brideEyePos = MainCam ? MainCam.transform.position : s2Pos;
                if (ghostWoman && !SceneSkipRequested) ghostWoman.SetState(GhostAnimState.AngryTurnAndNeckCircle, brideEyePos);

                float turnWatch = 0f;
                while (turnWatch < 2.55f && !SceneSkipRequested)
                {
                    turnWatch += Time.deltaTime;
                    if (MainCam && ghostWoman)
                    {
                        Vector3 lookPt = ghostWoman.GetHeadWorldPosition();
                        lookPt.y = Mathf.Max(lookPt.y, MainCam.transform.position.y - 0.04f);
                        Quaternion targetR = Quaternion.LookRotation((lookPt - MainCam.transform.position).normalized);
                        MainCam.transform.rotation = Quaternion.Slerp(MainCam.transform.rotation, targetR, Time.deltaTime * 5.5f);
                    }
                    shake = Mathf.Lerp(0.005f, 0.018f, turnWatch / 2.55f);
                    yield return null;
                }

                // PHASE 6B: GHOST SCARY-WALKS FORWARD A LITTLE WHILE PLAYER STUMBLES BACKWARD WITH DIALOGUE!
                if (!SceneSkipRequested)
                {
                    if (forestFlashlight) forestFlashlight.SetHorrorFlicker(0.92f);
                    Vector3 retreatStart = MainCam ? MainCam.transform.position : brideEyePos;
                    Vector3 awayFromGhost = retreatStart - (ghostWoman ? ghostWoman.transform.position : ghostWorldPos);
                    awayFromGhost.y = 0f;
                    awayFromGhost = awayFromGhost.sqrMagnitude > 0.01f ? awayFromGhost.normalized : -Vector3.forward;
                    Vector3 retreatRaw = retreatStart + awayFromGhost * 2.15f;
                    Vector3 retreatEnd = new Vector3(retreatRaw.x, GroundHeightAt(retreatRaw.x, retreatRaw.z) + ForestExploration.StandingEyeHeight, retreatRaw.z);

                    if (ghostWoman)
                    {
                        ghostWoman.SetState(GhostAnimState.ScaryWalk, retreatEnd);
                        ghostWoman.UpdateStalkTarget(retreatEnd, stopDist: 2.65f);
                    }

                    bool retreatDialogueDone = false;
                    if (narrative)
                        narrative.PlaySequence(ChapterOneNarrative.Scene00_BrideRetreatLines(), () => retreatDialogueDone = true);
                    else
                        retreatDialogueDone = true;

                    float retreatElapsed = 0f;
                    const float retreatDur = 2.60f;
                    while ((retreatElapsed < retreatDur || !retreatDialogueDone) && !SceneSkipRequested)
                    {
                        retreatElapsed += Time.deltaTime;
                        float u = Mathf.Clamp01(retreatElapsed / retreatDur);
                        float smooth = Mathf.SmoothStep(0f, 1f, u);

                        if (MainCam)
                        {
                            Vector3 camPos = Vector3.Lerp(retreatStart, retreatEnd, smooth);
                            camPos.y += Mathf.Sin(retreatElapsed * 9.5f) * 0.024f * (1f - u * 0.5f);
                            MainCam.transform.position = camPos;

                            if (ghostWoman)
                            {
                                ghostWoman.UpdateStalkTarget(camPos, stopDist: 2.55f);
                                Vector3 lookPt = ghostWoman.GetHeadWorldPosition();
                                lookPt.y = Mathf.Max(lookPt.y, camPos.y - 0.04f);
                                Quaternion targetR = Quaternion.LookRotation((lookPt - camPos).normalized);
                                MainCam.transform.rotation = Quaternion.Slerp(MainCam.transform.rotation, targetR, Time.deltaTime * 8f);
                            }
                        }
                        shake = Mathf.Lerp(0.014f, 0.026f, u);
                        if (retreatElapsed >= 4.2f) break;
                        yield return null;
                    }

                    // PHASE 6C: GHOST LOOMS & SAYS "YOU WILL PAY BACK!"
                    if (!SceneSkipRequested)
                    {
                        Vector3 finalPlayerEye = MainCam ? MainCam.transform.position : retreatEnd;
                        if (ghostWoman) ghostWoman.SetState(GhostAnimState.ThreatenLoom, finalPlayerEye);
                        if (forestFlashlight) forestFlashlight.SetHorrorFlicker(1.0f);

                        bool paybackDone = false;
                        if (narrative)
                            narrative.PlaySequence(ChapterOneNarrative.Scene00_GhostPayBackLine(), () => paybackDone = true);
                        else
                            paybackDone = true;

                        float paybackWatch = 0f;
                        while (!paybackDone && paybackWatch < 3.0f && !SceneSkipRequested)
                        {
                            paybackWatch += Time.deltaTime;
                            if (MainCam && ghostWoman)
                            {
                                Vector3 lookPt = ghostWoman.GetHeadWorldPosition();
                                Quaternion targetR = Quaternion.LookRotation((lookPt - MainCam.transform.position).normalized);
                                MainCam.transform.rotation = Quaternion.Slerp(MainCam.transform.rotation, targetR, Time.deltaTime * 9f);
                            }
                            shake = Mathf.Lerp(0.022f, 0.036f, Mathf.Clamp01(paybackWatch / 1.75f));
                            yield return null;
                        }

                        // PHASE 6D: GHOST FLIES HORIZONTALLY LIKE SUPERMAN STRAIGHT TO GRAB THE PLAYER'S NECK!
                        if (!SceneSkipRequested)
                        {
                            bool neckGrabImpact = false;
                            finalPlayerEye = MainCam ? MainCam.transform.position : retreatEnd;
                            if (ghostWoman)
                                ghostWoman.SetState(GhostAnimState.FlyingNeckGrab, finalPlayerEye, () => neckGrabImpact = true);

                            float flySafety = 0f;
                            while (!neckGrabImpact && flySafety < 1.65f && !SceneSkipRequested)
                            {
                                flySafety += Time.deltaTime;
                                if (MainCam && ghostWoman)
                                {
                                    Vector3 targetPt = ghostWoman.GetHeadWorldPosition();
                                    Quaternion targetR = Quaternion.LookRotation((targetPt - MainCam.transform.position).normalized);
                                    MainCam.transform.rotation = Quaternion.Slerp(MainCam.transform.rotation, targetR, Time.deltaTime * 16f);
                                }
                                shake = Mathf.Lerp(0.032f, 0.085f, Mathf.Clamp01(flySafety / 0.55f));
                                yield return null;
                            }

                            if (!SceneSkipRequested)
                            {
                                shadowScareFlash = 1.0f;
                                shake = 0.11f;
                                yield return WaitSecondsOrSkip(0.14f);
                            }
                        }
                    }
                }
                }

                // INSTANT SMASH-CUT TO PURE BLACK SCREEN & DEAD SILENCE FOR 2 FULL SECONDS!
                shadowScareFlash = 0f;
                shake = 0f;
                fade = 1.0f;
                objective = "";
                if (ghostWoman)
                {
                    ghostWoman.StopHorrorTension(immediate: true);
                    ghostWoman.SetCryingAudioActive(false);
                    ghostWoman.SetState(GhostAnimState.Hidden);
                }
                if (forestFlashlight) forestFlashlight.HideAfterNightmare(explorer);
                if (eyelids) { eyelids.openAmount = 1f; eyelids.drowsiness = 0f; }
                if (explorer != null) explorer.MuteForestWind = true;
                if (ambience) ambience.SetScene(AmbienceScene.Silent);

                // Hold pure black silence for 2.0 seconds before ringtone + Mom calling wake her in Scene 02!
                if (!ConsumeSceneSkip())
                    yield return WaitSecondsOrSkip(2.0f);
                ConsumeSceneSkip();

                if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(false);
                if (explorer != null)
                {
                    explorer.MuteForestWind = false;
                    explorer.ClearingBlend = 0f;
                    explorer.CinematicOverride = false;
                    explorer.GlanceLocked = false;
                    explorer.LookClamped = false;
                    explorer.ClearTrailCorridor();
                    explorer.RestrictToCompound = true;
                    explorer.FlashlightUnlocked = false;
                    explorer.WalkSpeedMultiplier = 1.0f;
                }
            }
            finally
            {
                shadowScareFlash = 0f;
                shake = 0f;
                if (ghostWoman)
                {
                    ghostWoman.StopHorrorTension(immediate: true);
                    ghostWoman.SetCryingAudioActive(false);
                }
                if (eyelids) { eyelids.openAmount = 1f; eyelids.drowsiness = 0f; }
                if (explorer != null)
                {
                    explorer.MuteForestWind = false;
                    explorer.CinematicOverride = false;
                }
                SequenceBusy = false;
            }
        }
    }
}
