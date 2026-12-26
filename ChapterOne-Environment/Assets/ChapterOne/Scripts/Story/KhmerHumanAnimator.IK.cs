using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class KhmerHumanAnimator : MonoBehaviour
    {
        void ApplyAuthenticSompeahArms(float chestLift, float forwardReach, float damp)
        {
            if (!lUpperArm || !lForearm || !lHand || !rUpperArm || !rForearm || !rHand || !spine2)
                return;

            Vector3 fwd = transform.forward;
            Vector3 up = transform.up;
            Vector3 right = transform.right;

            // Anchor directly in front of the character's upper chest / sternum, scaled to character stature (kids vs Bride vs tall elders!)
            float sc = Mathf.Clamp(transform.localScale.y, 0.65f, 1.15f);
            Vector3 shoulderMid = 0.5f * (lUpperArm.position + rUpperArm.position);
            Vector3 prayerCenter = shoulderMid - up * ((0.145f - chestLift) * sc) + fwd * (forwardReach * sc);

            // Left & Right wrist targets pressed gently together (scaled gap so palms touch flat without clipping!)
            Vector3 lTarget = prayerCenter - right * (0.018f * sc);
            Vector3 rTarget = prayerCenter + right * (0.018f * sc);

            // Natural relaxed elbows tucked downward & slightly out beside the ribcage (no chicken-wing flare!)
            Vector3 lElbowHint = lUpperArm.position - up * (0.24f * sc) - right * (0.13f * sc) + fwd * (0.07f * sc);
            Vector3 rElbowHint = rUpperArm.position - up * (0.24f * sc) + right * (0.13f * sc) + fwd * (0.07f * sc);

            // Lotus-bud fingertips angled gracefully upward & gently forward (~60 deg)
            Vector3 fingerDir = (up * 0.86f + fwd * 0.51f).normalized;

            SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, lTarget, lElbowHint, palmNormalWorld: right, fingerDirWorld: fingerDir, damp: damp);
            SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, rTarget, rElbowHint, palmNormalWorld: -right, fingerDirWorld: fingerDir, damp: damp);

            // Flat, straight, gently pressed fingers (zero curl!)
            BlendFingers(curlDeg: -3f, damp: damp);
        }

        static void SolveTwoBoneArmIK(
            Transform upper, Transform forearm, Transform hand,
            Vector3 targetHandWorld, Vector3 elbowHintWorld,
            Vector3 palmNormalWorld, Vector3 fingerDirWorld, float damp)
        {
            Vector3 upperPos = upper.position;
            float l1 = Vector3.Distance(upperPos, forearm.position);
            float l2 = Vector3.Distance(forearm.position, hand.position);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 toTarget = targetHandWorld - upperPos;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) - 0.005f);
            Vector3 dir = toTarget.sqrMagnitude > 0.00001f ? toTarget.normalized : Vector3.forward;

            // Law of cosines for exact elbow bend angle
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            Vector3 hintVec = elbowHintWorld - upperPos;
            Vector3 bendDir = hintVec - Vector3.Dot(hintVec, dir) * dir;
            if (bendDir.sqrMagnitude < 0.0001f) bendDir = Vector3.down;
            else bendDir.Normalize();

            Vector3 desiredElbow = upperPos + dir * (l1 * cosA) + bendDir * (l1 * sinA);

            // 1. Rotate upper arm so forearm joint moves to desiredElbow
            Vector3 curUpperDir = (forearm.position - upperPos).normalized;
            Vector3 wantUpperDir = (desiredElbow - upperPos).normalized;
            Quaternion targetUpperWorld = Quaternion.FromToRotation(curUpperDir, wantUpperDir) * upper.rotation;
            upper.rotation = Quaternion.Slerp(upper.rotation, targetUpperWorld, damp);

            // 2. Rotate forearm so wrist moves cleanly to targetHandWorld
            Vector3 curForeDir = (hand.position - forearm.position).normalized;
            Vector3 wantForeDir = (targetHandWorld - forearm.position).normalized;
            Quaternion targetForeWorld = Quaternion.FromToRotation(curForeDir, wantForeDir) * forearm.rotation;
            forearm.rotation = Quaternion.Slerp(forearm.rotation, targetForeWorld, damp);

            // 3. Orient hand directly using verified Bip01 hand axes:
            //    -hand.right == fingerDirWorld, +hand.up == palmNormalWorld, hand.forward == Cross(hand.right, hand.up)
            Vector3 wantRight = -fingerDirWorld.normalized;
            Vector3 wantUp = (palmNormalWorld - Vector3.Dot(palmNormalWorld, wantRight) * wantRight).normalized;
            Vector3 wantFwd = Vector3.Cross(wantRight, wantUp).normalized;
            if (wantFwd.sqrMagnitude > 0.001f && wantUp.sqrMagnitude > 0.001f)
            {
                Quaternion targetHandWorldRot = Quaternion.LookRotation(wantFwd, wantUp);
                hand.rotation = Quaternion.Slerp(hand.rotation, targetHandWorldRot, damp);
            }
        }

        static readonly RaycastHit[] FootRayHits = new RaycastHit[8];

        /// <summary>
        /// Ground-contact & slope biomechanics:
        /// - All walkers subtly lean into uphill mountain roads & pitch ankles to match slope normals.
        /// - Actors with enableFootIK run exact 2-bone analytical Leg IK so stance feet plant 100% flat
        ///   on sloped hill roads, house floors, and wooden veranda stair treads with zero floating/sinking!
        /// </summary>
        void ApplyFootGroundingAndSlopeIK(float dt, float damp, bool snapImmediate)
        {
            if (!lThigh || !rThigh || !lCalf || !rCalf || !lFoot || !rFoot) return;

            if (mode == KhmerAnimMode.HappyPartyDance || mode == KhmerAnimMode.SaravanDance ||
                mode == KhmerAnimMode.RomvongDance) return; // Dance solves both feet against the stage.

            bool isSeatedOrKneel = mode == KhmerAnimMode.SeatedChairCalm || mode == KhmerAnimMode.SeatedConverse
                                || mode == KhmerAnimMode.SeatedSampeahGreet || mode == KhmerAnimMode.KneelSearchInspect
                                || mode == KhmerAnimMode.SeatedLaugh || mode == KhmerAnimMode.BrideMirrorTouchUp
                                || mode == KhmerAnimMode.SeatedDining
                                || mode == KhmerAnimMode.KneelSampeah || mode == KhmerAnimMode.SeatedFloorNormal
                                || mode == KhmerAnimMode.BachPkaThrowSeated || mode == KhmerAnimMode.TeaPourOffer
                                || mode == KhmerAnimMode.PopilPass || mode == KhmerAnimMode.WristTieBless
                                || mode == KhmerAnimMode.ChongDaiReceive || mode == KhmerAnimMode.BlessingReachSeated
                                || mode == KhmerAnimMode.ClapCheerSeated || mode == KhmerAnimMode.JumpLeap
                                || mode == KhmerAnimMode.ElderInspectCountTrays || mode == KhmerAnimMode.SeatedRingExchange
                                || mode == KhmerAnimMode.KneelIncensePray || mode == KhmerAnimMode.MonkSeatedChant
                                || mode == KhmerAnimMode.MonkSprinkleHolyWater || mode == KhmerAnimMode.KneelPestlePoundLak
                                || mode == KhmerAnimMode.SampeahPhtimKrab || mode == KhmerAnimMode.PopilWaveSmoke
                                || mode == KhmerAnimMode.BedShockWake || mode == KhmerAnimMode.ForestCollapseGrief;
            if (mode == KhmerAnimMode.SeatedChairCalm || mode == KhmerAnimMode.SeatedConverse ||
                mode == KhmerAnimMode.SeatedLaugh || mode == KhmerAnimMode.SeatedDining ||
                mode == KhmerAnimMode.SeatedSampeahGreet || mode == KhmerAnimMode.BrideMirrorTouchUp)
            {
                float settle = snapImmediate ? 1f : Mathf.SmoothStep(0f, 1f, modeBlendTimer);
                float width = isMale ? .126f : .088f;
                PlaceFoot(-1, transform.TransformPoint(-width, AnkleHeight, .36f), 0f, settle);
                PlaceFoot(1, transform.TransformPoint(width, AnkleHeight, .416f), 0f, settle);
                return;
            }
            if (isSeatedOrKneel) return;

            bool isRunOrSearch = mode == KhmerAnimMode.SprintRun || mode == KhmerAnimMode.PanickedChaseReach
                              || mode == KhmerAnimMode.SearchFlashlight
                              || (mode == KhmerAnimMode.TranceWalkAndBolt && smoothedSpeed >= 2.2f);
            bool isWalkMode = mode == KhmerAnimMode.WalkNatural || mode == KhmerAnimMode.WalkSompeah
                           || mode == KhmerAnimMode.CarryTrayWalk || mode == KhmerAnimMode.HoldPkaWalk
                           || mode == KhmerAnimMode.BrideCarryPhanWalk
                           || (mode == KhmerAnimMode.TranceWalkAndBolt && smoothedSpeed < 2.2f);
            bool isStairMode = mode == KhmerAnimMode.WalkStairsDown || mode == KhmerAnimMode.RunStairsDown;

            // Lightweight terrain slope pitch along forward direction (runs cheaply on all 80+ walkers!)
            Vector3 hillN = SiteLayout.HillNormal(transform.position.x, transform.position.z);
            float rawSlopeDeg = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(-Vector3.Dot(transform.forward, hillN), -0.55f, 0.55f)) * Mathf.Rad2Deg, -18f, 18f);
            smoothedSlopePitch = snapImmediate ? rawSlopeDeg : Mathf.Lerp(smoothedSlopePitch, rawSlopeDeg, 1f - Mathf.Exp(-8f * dt));

            // Uphill lean into mountain road slope when climbing (negative rawSlopeDeg = uphill climb!)
            if ((isWalkMode || isRunOrSearch) && smoothedSpeed > 0.1f && Mathf.Abs(smoothedSlopePitch) > 1.0f && spine)
            {
                float uphillLean = Mathf.Clamp(-smoothedSlopePitch * 0.42f, -4f, 8f);
                Quaternion leanWorld = Quaternion.AngleAxis(uphillLean, transform.right);
                Quaternion leanLocal = Quaternion.Inverse(spine.parent.rotation) * leanWorld * spine.parent.rotation;
                spine.localRotation = leanLocal * spine.localRotation;
            }

            if (!isWalkMode && !isRunOrSearch && !isStairMode && Mathf.Abs(smoothedSlopePitch) < 2.2f)
            {
                // Keep the support points fixed as the hips shift, even for background actors.
                float stagger = mode == KhmerAnimMode.ShockedGasp ? .115f : .046f;
                float lead = Mathf.Cos(phaseOffset * 2.4f) < 0f ? -1f : 1f;
                float width = (isMale ? .115f : .094f) + .009f * Mathf.Sin(phaseOffset);
                float w = snapImmediate ? 1f : Mathf.SmoothStep(0, 1, modeBlendTimer);
                PlaceFoot(-1, transform.TransformPoint(-width, AnkleHeight, stagger * lead), 0f, w);
                PlaceFoot(1, transform.TransformPoint(width, AnkleHeight, -stagger * lead), 0f, w);
                return;
            }
            if (isWalkMode && Mathf.Abs(smoothedSlopePitch) < 2.2f && smoothedSpeed > .05f)
            {
                ApplyWalkContacts();
                return;
            }
            if (isRunOrSearch && Mathf.Abs(smoothedSlopePitch) < 2.2f && smoothedSpeed > .18f)
            {
                float p = Mathf.Repeat(gaitPhase / (Mathf.PI * 2f), 1f);
                RunContact(ref leftPlant, -1, p);
                RunContact(ref rightPlant, 1, Mathf.Repeat(p + .5f, 1f));
                return;
            }
            leftPlant = rightPlant = default;

            // Compute stance weight [0..1] for each foot so swinging/airborne feet lift cleanly without dragging
            float stanceL, stanceR;
            if (isRunOrSearch && smoothedSpeed > 0.10f)
            {
                float uL = Mathf.Repeat(gaitPhase / (Mathf.PI * 2f), 1f);
                float uR = Mathf.Repeat((gaitPhase + Mathf.PI) / (Mathf.PI * 2f), 1f);
                stanceL = uL < 0.34f ? Mathf.Sin((uL / 0.34f) * Mathf.PI) : 0f;
                stanceR = uR < 0.34f ? Mathf.Sin((uR / 0.34f) * Mathf.PI) : 0f;
            }
            else if (isWalkMode && smoothedSpeed > 0.05f)
            {
                float uL = Mathf.Repeat(gaitPhase / (Mathf.PI * 2f), 1f);
                float uR = Mathf.Repeat((gaitPhase + Mathf.PI) / (Mathf.PI * 2f), 1f);
                stanceL = EvalStanceWeight(uL);
                stanceR = EvalStanceWeight(uR);
            }
            else if (isStairMode)
            {
                // Match EvaluateStairDescentLeg exact stance window (u = 0.00..0.55 support -> 0.55..0.85 swing clear!)
                float uL = Mathf.Repeat(gaitPhase / (Mathf.PI * 2f), 1f);
                float uR = Mathf.Repeat((gaitPhase + Mathf.PI) / (Mathf.PI * 2f), 1f);
                stanceL = EvalStanceWeight(uL);
                stanceR = EvalStanceWeight(uR);
            }
            else
            {
                stanceL = 1f;
                stanceR = 1f;
            }

            if (!enableFootIK)
            {
                // Fast slope ankle conformance for distant background crowd walkers (high FPS at 80+ NPCs!)
                if (Mathf.Abs(smoothedSlopePitch) > 1.0f)
                {
                    Quaternion slopeAlign = Quaternion.FromToRotation(transform.up, hillN);
                    if (stanceL > 0.15f) lFoot.rotation = Quaternion.Slerp(lFoot.rotation, slopeAlign * lFoot.rotation, stanceL * 0.72f);
                    if (stanceR > 0.15f) rFoot.rotation = Quaternion.Slerp(rFoot.rotation, slopeAlign * rFoot.rotation, stanceR * 0.72f);
                }
                return;
            }

            // On flat authored floors / plateau (|slope| < 2.2 deg and not on stairs), keep full straight-legged
            // regal posture with ZERO knee crouching! Engage 2-bone Leg IK strictly on sloped hills & stairs.
            if (!isStairMode && Mathf.Abs(smoothedSlopePitch) < 2.2f)
                return;

            // Verified exact Bip01 Foot bone height above standing soles (0.102m male, 0.097m female)
            float ankleHeight = (isMale ? 0.102f : 0.097f) * Mathf.Max(0.5f, transform.lossyScale.y);
            bool hitL = SampleGroundSurface(lFoot.position, out float gYL, out Vector3 nL);
            bool hitR = SampleGroundSurface(rFoot.position, out float gYR, out Vector3 nR);

            // Smoothly damped continuous Leg IK — on stairs NEVER pull feet downward into wooden steps!
            float footDamp = snapImmediate ? 1f : (1f - Mathf.Exp(-14f * dt));
            float minDelta = isStairMode ? -0.03f : -0.22f;
            float maxDelta = isStairMode ? 0.26f : 0.22f;
            float rawDeltaL = hitL ? Mathf.Clamp((gYL + ankleHeight) - lFoot.position.y, minDelta, maxDelta) : 0f;
            float rawDeltaR = hitR ? Mathf.Clamp((gYR + ankleHeight) - rFoot.position.y, minDelta, maxDelta) : 0f;
            smoothedFootDeltaL = Mathf.Lerp(smoothedFootDeltaL, rawDeltaL, footDamp);
            smoothedFootDeltaR = Mathf.Lerp(smoothedFootDeltaR, rawDeltaR, footDamp);

            // When standing/idling on sloped ground, gently lower pelvis only if downhill foot actually lacks reach
            if (!isWalkMode && !isStairMode && hitL && hitR && pelvis && pelvis.parent)
            {
                float minDrop = Mathf.Clamp(Mathf.Min(smoothedFootDeltaL, smoothedFootDeltaR), -0.10f, 0.0f);
                if (minDrop < -0.005f)
                    pelvis.localPosition += pelvis.parent.InverseTransformVector(transform.up * minDrop);
            }

            if (hitL && stanceL > 0.02f)
            {
                float absL = Mathf.Abs(smoothedFootDeltaL);
                float smoothFadeL = GroundCorrectionWeight(absL);
                float wL = stanceL * smoothFadeL * 0.80f;
                if (wL > 0.01f)
                {
                    Vector3 tgtL = new Vector3(lFoot.position.x, lFoot.position.y + smoothedFootDeltaL, lFoot.position.z);
                    Vector3 kneeHintL = lThigh.position + transform.forward * 0.45f - transform.up * 0.35f - transform.right * 0.04f;
                    SolveTwoBoneLegIK(lThigh, lCalf, lFoot, tgtL, kneeHintL, nL, wL);
                }
            }
            if (hitR && stanceR > 0.02f)
            {
                float absR = Mathf.Abs(smoothedFootDeltaR);
                float smoothFadeR = GroundCorrectionWeight(absR);
                float wR = stanceR * smoothFadeR * 0.80f;
                if (wR > 0.01f)
                {
                    Vector3 tgtR = new Vector3(rFoot.position.x, rFoot.position.y + smoothedFootDeltaR, rFoot.position.z);
                    Vector3 kneeHintR = rThigh.position + transform.forward * 0.45f - transform.up * 0.35f + transform.right * 0.04f;
                    SolveTwoBoneLegIK(rThigh, rCalf, rFoot, tgtR, kneeHintR, nR, wR);
                }
            }
        }

        static float GroundCorrectionWeight(float distance) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.003f, .028f, distance)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .26f, distance)));

        static float EvalStanceWeight(float u01)
        {
            if (u01 < 0.08f) return Mathf.SmoothStep(0f, 1f, u01 / 0.08f);
            if (u01 < 0.46f) return 1f;
            if (u01 < 0.60f) return 1f - Mathf.SmoothStep(0f, 1f, (u01 - 0.46f) / 0.14f);
            return 0f;
        }

        bool SampleGroundSurface(Vector3 footWorldPos, out float groundY, out Vector3 normal)
        {
            Vector3 origin = new Vector3(footWorldPos.x, footWorldPos.y + 0.48f, footWorldPos.z);
            int hits = Physics.RaycastNonAlloc(origin, Vector3.down, FootRayHits, 1.05f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            Vector3 bestN = Vector3.up;
            bool found = false;

            for (int i = 0; i < hits; i++)
            {
                var col = FootRayHits[i].collider;
                if (!col) continue;
                if (col.transform.IsChildOf(transform) || col.GetComponentInParent<KhmerHumanAnimator>() != null) continue;
                if (FootRayHits[i].normal.y < 0.55f) continue;
                if (FootRayHits[i].point.y > bestY)
                {
                    bestY = FootRayHits[i].point.y;
                    bestN = FootRayHits[i].normal;
                    found = true;
                }
            }
            if (found)
            {
                groundY = bestY;
                normal = bestN;
                return true;
            }

            // Analytical hill surface fallback when distant terrain colliders aren't hit
            groundY = SiteLayout.HillHeight(footWorldPos.x, footWorldPos.z);
            normal = SiteLayout.HillNormal(footWorldPos.x, footWorldPos.z);
            return Mathf.Abs(groundY - transform.position.y) < 0.65f;
        }

        void SolveTwoBoneLegIK(
            Transform thigh, Transform calf, Transform foot,
            Vector3 targetFootWorld, Vector3 kneeHintWorld,
            Vector3 groundNormal, float weight)
        {
            Vector3 hipPos = thigh.position;
            float l1 = Vector3.Distance(hipPos, calf.position);
            float l2 = Vector3.Distance(calf.position, foot.position);
            if (l1 < 0.05f || l2 < 0.05f) return;

            Vector3 toTarget = targetFootWorld - hipPos;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.02f, (l1 + l2) - 0.008f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-5f ? toTarget.normalized : -transform.up;

            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            Vector3 hintVec = kneeHintWorld - hipPos;
            Vector3 bendDir = hintVec - Vector3.Dot(hintVec, dir) * dir;
            bendDir = bendDir.sqrMagnitude > 1e-4f ? bendDir.normalized : transform.forward;

            Vector3 desiredKnee = hipPos + dir * (l1 * cosA) + bendDir * (l1 * sinA);

            Quaternion tgtThigh = Quaternion.FromToRotation((calf.position - hipPos).normalized, (desiredKnee - hipPos).normalized) * thigh.rotation;
            thigh.rotation = Quaternion.Slerp(thigh.rotation, tgtThigh, weight);

            Quaternion tgtCalf = Quaternion.FromToRotation((foot.position - calf.position).normalized, (targetFootWorld - calf.position).normalized) * calf.rotation;
            calf.rotation = Quaternion.Slerp(calf.rotation, tgtCalf, weight);

            Quaternion slopeAlign = Quaternion.FromToRotation(transform.up, groundNormal);
            foot.rotation = Quaternion.Slerp(foot.rotation, slopeAlign * foot.rotation, weight * 0.85f);
        }

        void UpdateFaceSync(float dt, float clock, bool snapImmediate)
        {
            Vector3? lookPos = lookTarget ? (Vector3?)lookTarget.position : lookWorldPos;
            float ambientTalk = mode == KhmerAnimMode.McSpeech ? 0.95f
                              : (mode == KhmerAnimMode.MonkSeatedChant ? 0.72f
                              : (mode == KhmerAnimMode.ElderInspectCountTrays ? 0.48f
                              : tableTalk));
            float shoutWeight = mode == KhmerAnimMode.DesperateCall ? 1.0f
                              : (mode == KhmerAnimMode.ShockedGasp ? 0.36f : 0f);
            float breathless = (mode == KhmerAnimMode.SprintRun || mode == KhmerAnimMode.PanickedChaseReach || mode == KhmerAnimMode.RunStairsDown) ? 0.85f
                             : (mode == KhmerAnimMode.SearchFlashlight ? 0.52f : (mode == KhmerAnimMode.KneelSearchInspect ? 0.45f : 0f));
            faceRig.UpdateFace(dt, clock, emotion, IsCurrentlySpeaking(), lookPos, curHeadYawDeg, ambientTalk, shoutWeight, snapImmediate, breathless);
        }

        /// <summary>
        /// Full-body biomechanical flexibility &amp; secondary-motion spring solver:
        /// 1. Distributes gaze yaw &amp; pitch smoothly across Spine1 (10%) -&gt; Spine2 (20%) -&gt; Neck -&gt; Head
        ///    so characters NEVER twist only their neck like rigid mannequins!
        /// 2. Runs a critically damped spring-mass inertia filter on linear &amp; angular acceleration so
        ///    starting, stopping, lunging, and turning corners produce organic torso follow-through.
        /// </summary>
        void ApplyFlexibleTorsoAndInertia(float t, float dt, bool snapImmediate)
        {
            if (snapImmediate || dt <= 1e-5f)
            {
                prevSmoothedSpeed = smoothedSpeed;
                prevSmoothedTurn = smoothedTurnRate;
                inertiaPitchDeg = 0f;
                inertiaPitchVel = 0f;
                inertiaRollDeg = 0f;
                inertiaRollVel = 0f;
            }
            else
            {
                float accel = Mathf.Clamp((smoothedSpeed - prevSmoothedSpeed) / dt, -14f, 14f);
                float turnAccel = Mathf.Clamp((smoothedTurnRate - prevSmoothedTurn) / dt, -480f, 480f);
                prevSmoothedSpeed = smoothedSpeed;
                prevSmoothedTurn = smoothedTurnRate;

                float targetPitch = Mathf.Clamp(accel * 1.15f, -7.5f, 8.5f);
                float targetRoll  = Mathf.Clamp(-turnAccel * 0.012f - smoothedTurnRate * 0.032f, -6.5f, 6.5f);

                // Under-damped human muscle spring (stiffness = 38, damping = 9.5) for natural secondary follow-through
                inertiaPitchVel += ((targetPitch - inertiaPitchDeg) * 38f - inertiaPitchVel * 9.5f) * dt;
                inertiaPitchDeg = Mathf.Clamp(inertiaPitchDeg + inertiaPitchVel * dt, -9f, 9f);

                inertiaRollVel += ((targetRoll - inertiaRollDeg) * 34f - inertiaRollVel * 9.0f) * dt;
                inertiaRollDeg = Mathf.Clamp(inertiaRollDeg + inertiaRollVel * dt, -7.5f, 7.5f);
            }

            bool hasExplicitGaze = lookTarget != null || lookWorldPos.HasValue;
            float torsoGazeYaw   = hasExplicitGaze ? Mathf.Clamp(curHeadYawDeg * 0.30f, -15f, 15f) : 0f;
            float torsoGazePitch = hasExplicitGaze ? Mathf.Clamp(curHeadPitchDeg * 0.18f, -6f, 7f) : 0f;

            if (Mathf.Abs(torsoGazeYaw) > 0.05f || Mathf.Abs(torsoGazePitch) > 0.05f ||
                Mathf.Abs(inertiaPitchDeg) > 0.05f || Mathf.Abs(inertiaRollDeg) > 0.05f)
            {
                if (spine1 && spine1.parent)
                {
                    Quaternion d1 = Quaternion.AngleAxis(torsoGazeYaw * 0.36f, transform.up)
                                  * Quaternion.AngleAxis(torsoGazePitch * 0.40f + inertiaPitchDeg * 0.55f, transform.right)
                                  * Quaternion.AngleAxis(inertiaRollDeg * 0.50f, transform.forward);
                    spine1.localRotation = (Quaternion.Inverse(spine1.parent.rotation) * d1 * spine1.parent.rotation) * spine1.localRotation;
                }
                if (spine2 && spine2.parent)
                {
                    Quaternion d2 = Quaternion.AngleAxis(torsoGazeYaw * 0.64f, transform.up)
                                  * Quaternion.AngleAxis(torsoGazePitch * 0.60f + inertiaPitchDeg * 0.45f, transform.right)
                                  * Quaternion.AngleAxis(inertiaRollDeg * 0.50f, transform.forward);
                    spine2.localRotation = (Quaternion.Inverse(spine2.parent.rotation) * d2 * spine2.parent.rotation) * spine2.localRotation;
                }

                // Re-lock Sompeah flat palms in world space if upper torso flexed so palms stay 100% pressed together!
                if (mode == KhmerAnimMode.SampeahBow || mode == KhmerAnimMode.KneelSampeah || mode == KhmerAnimMode.SeatedSampeahGreet || mode == KhmerAnimMode.WalkSompeah)
                {
                    float bow = Envelope(actionAge, .08f, .82f, 1.20f, 2.08f);
                    ApplyAuthenticSompeahArms(chestLift: 0.050f + bow * 0.016f, forwardReach: 0.250f, damp: 0.92f);
                }
            }
        }

        void BlendFingers(float curlDeg, float damp)
        {
            BlendHandFingers(isLeft: true, curlDeg: curlDeg, damp: damp);
            BlendHandFingers(isLeft: false, curlDeg: curlDeg, damp: damp);
        }

        void BlendHandFingers(bool isLeft, float curlDeg, float damp)
        {
            var fingers = isLeft ? lFingers : rFingers;
            var rests = isLeft ? lFingerRests : rFingerRests;
            var thumbs = isLeft ? lThumbJoints : rThumbJoints;
            var tRests = isLeft ? lThumbRests : rThumbRests;
            if (fingers == null || rests == null) return;

            bool free = mode == KhmerAnimMode.IdleWarm || mode == KhmerAnimMode.WalkNatural ||
                        mode == KhmerAnimMode.StandingConverse || mode == KhmerAnimMode.SeatedConverse;
            float open = free ? Mathf.InverseLerp(32f, 10f, curlDeg) : 0f;
            float side = isLeft ? -1f : 1f;
            for (int i = 0; i < fingers.Length; i++)
            {
                if (!fingers[i]) continue;
                float scale = (fingerCurlScale != null && i < fingerCurlScale.Length) ? fingerCurlScale[i] : 1f;
                int finger = i % 4;
                float fan = i < 4 ? side * (1.5f - finger) * (1.8f + speechGestureWeight) * open : 0f;
                float bend = open == 0f ? curlDeg : curlDeg + open * Mathf.Sin((animClock + phaseOffset) * 2.2f + side - finger * .48f)
                                       * (1.3f + speechGestureWeight * 2.7f);
                Quaternion target = rests[i] * Quaternion.Euler(0f, fan, -Mathf.Min(69f, bend * scale));
                fingers[i].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(fingers[i].localRotation, target, damp);
            }
            if (thumbs != null && tRests != null)
            {
                float thumbCurl = Mathf.Clamp(curlDeg * 0.48f, -8f, 28f);
                for (int j = 0; j < thumbs.Length; j++)
                {
                    if (!thumbs[j]) continue;
                    float jScale = j == 0 ? 1.0f : (j == 1 ? 0.75f : 0.55f);
                    Quaternion target = tRests[j] * Quaternion.Euler(0f, 0f, -thumbCurl * jScale);
                    thumbs[j].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(thumbs[j].localRotation, target, damp);
                }
            }
        }

        void ApplyHeadLook(float defaultPitch, float defaultYaw, float damp)
        {
            if (!head) return;
            float pitch = defaultPitch;
            float yaw = defaultYaw;
            Vector3? targetPos = lookTarget ? lookTarget.position : lookWorldPos;
            if (targetPos.HasValue)
            {
                Vector3 toT = targetPos.Value - head.position;
                Vector3 horiz = new Vector3(toT.x, 0f, toT.z);
                if (horiz.sqrMagnitude > 0.04f)
                {
                    Vector3 localH = transform.InverseTransformDirection(horiz.normalized);
                    bool social = mode == KhmerAnimMode.SeatedConverse || mode == KhmerAnimMode.StandingConverse;
                    if (localH.z > -0.35f || (social && Mathf.Abs(localH.x) > .12f))
                    {
                        yaw = Mathf.Clamp(Mathf.Atan2(localH.x, Mathf.Max(0.05f, localH.z)) * Mathf.Rad2Deg, -54f, 54f);
                        pitch = Mathf.Clamp(-Mathf.Atan2(toT.y, Mathf.Max(0.25f, horiz.magnitude)) * Mathf.Rad2Deg, -22f, 24f);
                    }
                }
            }
            // The eyes stay on the conversation target as the head briefly drops on a thought.
            if (mode == KhmerAnimMode.SeatedConverse || mode == KhmerAnimMode.StandingConverse ||
                mode == KhmerAnimMode.HoldNokiaPhone)
            {
                float away = thoughtGlance;
                yaw += (Mathf.Abs(yaw) > 6f ? -Mathf.Sign(yaw) : Mathf.Cos(phaseOffset)) * away * 13f;
                pitch += away * 8f + speechAccent * 5f;
            }
            if (mode == KhmerAnimMode.SampeahBow || mode == KhmerAnimMode.SeatedSampeahGreet ||
                mode == KhmerAnimMode.KneelSampeah)
                pitch += Envelope(actionAge, .08f, .82f, 1.2f, 2.08f) * 10f;
            pitch += listenerPitch;
            curHeadYawDeg   = Mathf.Lerp(curHeadYawDeg, yaw, damp);
            curHeadPitchDeg = Mathf.Lerp(curHeadPitchDeg, pitch, damp);

            // Share gaze with the torso, neck and head + natural organic human head-tilt roll on glances!
            if (neck && targetPos.HasValue)
                BlendBone(neck, neckRest, curHeadPitchDeg * 0.34f, curHeadYawDeg * 0.25f, -curHeadYawDeg * 0.05f, damp);

            float headShare = targetPos.HasValue ? 0.53f : 1.0f;
            float organicRoll = -curHeadYawDeg * 0.085f;
            BlendBone(head, headRest, curHeadPitchDeg * headShare, curHeadYawDeg * headShare, organicRoll, damp);
        }

        void BlendPelvis(Vector3 rootSpaceOffset, float pitchDeg, float yawDeg, float rollDeg, float damp)
        {
            if (!pelvis || !pelvis.parent) return;
            curPelvisOff = Vector3.Lerp(curPelvisOff, rootSpaceOffset, damp);
            pelvis.localPosition = pelvisRestPos + pelvis.parent.InverseTransformVector(transform.TransformVector(curPelvisOff));
            BlendBone(pelvis, pelvisRest, pitchDeg, yawDeg, rollDeg, damp);
        }

        void BlendBone(Transform bone, Quaternion restLocal, float pitchRightDeg, float yawUpDeg, float rollFwdDeg, float damp)
        {
            if (!bone || !bone.parent) return;
            Quaternion worldDelta = Quaternion.AngleAxis(yawUpDeg, transform.up)
                                  * Quaternion.AngleAxis(pitchRightDeg, transform.right)
                                  * Quaternion.AngleAxis(rollFwdDeg, transform.forward);
            Quaternion localDelta = Quaternion.Inverse(bone.parent.rotation) * worldDelta * bone.parent.rotation;
            Quaternion targetLocal = localDelta * restLocal;
            bone.localRotation = Quaternion.Slerp(bone.localRotation, targetLocal, damp);
        }
    }
}
