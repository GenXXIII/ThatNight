using UnityEngine;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Flexible, lifelike human procedural animation across the full 20-bone skeleton:
    /// - Smooth exponential bone damping across state changes (zero stiff snaps/pops!)
    /// - Natural standing posture matching player eye height (never overly hunched or tiny)
    /// - Full clavicle/shoulder/arm/wrist/pelvis/thigh/knee/ankle coordination
    /// - ThreatenLoom hover tension + Superman horizontal FlyingNeckGrab pose
    /// - Keeps the head angled cleanly so the front hair veil conceals the face in Chapter 1
    /// </summary>
    public sealed partial class ShadowGhostWoman
    {
        Vector3 pelvisRestPos;
        Quaternion pelvisRestRot;
        Quaternion spineRest, spine1Rest, spine2Rest, neckRest, headRest;
        Quaternion lClavRest, rClavRest;
        Quaternion lArmRest, rArmRest, lForeRest, rForeRest, lHandRest, rHandRest;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest, lFootRest, rFootRest;
        bool bonesCached;
        bool poseInitialized;
        [Tooltip("Enable for A-pose Biped rigs (e.g. Chapter 2 VeiledWoman) so arms rotate from their actual cached rest pose without clipping the chest.")]
        public bool useCachedRestArms;

        Vector3 curPelvisOff;
        float curBlendRate = 6.5f;

        public void CacheBones()
        {
            Transform searchRoot = modelRoot ? modelRoot : transform;

            if (!pelvis) pelvis = FindBone(searchRoot, "Bip01");
            if (!spine) spine = FindBone(searchRoot, "Bip01 Spine");
            if (!spine1) spine1 = FindBone(searchRoot, "Bip01 Spine1");
            if (!spine2) spine2 = FindBone(searchRoot, "Bip01 Spine2");
            if (!neck) neck = FindBone(searchRoot, "Bip01 Neck");
            if (!head) head = FindBone(searchRoot, "Bip01 Head");
            if (!lClavicle) lClavicle = FindBone(searchRoot, "Bip01 L Clavicle");
            if (!rClavicle) rClavicle = FindBone(searchRoot, "Bip01 R Clavicle");
            if (!lUpperArm) lUpperArm = FindBone(searchRoot, "Bip01 L UpperArm");
            if (!rUpperArm) rUpperArm = FindBone(searchRoot, "Bip01 R UpperArm");
            if (!lForearm) lForearm = FindBone(searchRoot, "Bip01 L Forearm");
            if (!rForearm) rForearm = FindBone(searchRoot, "Bip01 R Forearm");
            if (!lHand) lHand = FindBone(searchRoot, "Bip01 L Hand");
            if (!rHand) rHand = FindBone(searchRoot, "Bip01 R Hand");
            if (!lThigh) lThigh = FindBone(searchRoot, "Bip01 L Thigh");
            if (!rThigh) rThigh = FindBone(searchRoot, "Bip01 R Thigh");
            if (!lCalf) lCalf = FindBone(searchRoot, "Bip01 L Calf");
            if (!rCalf) rCalf = FindBone(searchRoot, "Bip01 R Calf");
            if (!lFoot) lFoot = FindBone(searchRoot, "Bip01 L Foot");
            if (!rFoot) rFoot = FindBone(searchRoot, "Bip01 R Foot");

            if (bonesCached) return;

            if (pelvis) { pelvisRestPos = pelvis.localPosition; pelvisRestRot = pelvis.localRotation; }
            if (spine) spineRest = spine.localRotation;
            if (spine1) spine1Rest = spine1.localRotation;
            if (spine2) spine2Rest = spine2.localRotation;
            if (neck) neckRest = neck.localRotation;
            if (head) headRest = head.localRotation;
            if (lClavicle) lClavRest = lClavicle.localRotation;
            if (rClavicle) rClavRest = rClavicle.localRotation;
            if (lUpperArm) lArmRest = lUpperArm.localRotation;
            if (rUpperArm) rArmRest = rUpperArm.localRotation;
            if (lForearm) lForeRest = lForearm.localRotation;
            if (rForearm) rForeRest = rForearm.localRotation;
            if (lHand) lHandRest = lHand.localRotation;
            if (rHand) rHandRest = rHand.localRotation;
            if (lThigh) lThighRest = lThigh.localRotation;
            if (rThigh) rThighRest = rThigh.localRotation;
            if (lCalf) lCalfRest = lCalf.localRotation;
            if (rCalf) rCalfRest = rCalf.localRotation;
            if (lFoot) lFootRest = lFoot.localRotation;
            if (rFoot) rFootRest = rFoot.localRotation;

            bonesCached = true;
        }

        void LateUpdate()
        {
            if (!bonesCached || State == GhostAnimState.Hidden) return;
            ApplyPose(Time.deltaTime);
        }

        void ApplyPose(float dt)
        {
            float t = stateTimer;
            float g = totalAnimTime;
            float breath = Mathf.Sin(g * 2.15f);
            float slowSway = Mathf.Sin(g * 0.85f);

            float damp = poseInitialized ? (1f - Mathf.Exp(-curBlendRate * Mathf.Max(0.001f, dt))) : 1f;
            poseInitialized = true;

            switch (State)
            {
                case GhostAnimState.Crying:
                {
                    curBlendRate = 5.5f;
                    float sobBreath = Mathf.Sin(g * 4.8f) * 0.55f + Mathf.Sin(g * 2.1f) * 0.45f;
                    float hitch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(g * 2.4f)), 4f);
                    float hipShift = slowSway * 0.016f;

                    BlendPelvis(new Vector3(hipShift, -0.006f + sobBreath * 0.004f, 0f), 0f, slowSway * 2.2f, -slowSway * 1.8f, damp);
                    BlendBone(spine, spineRest, 3.2f + sobBreath * 1.4f, -slowSway * 1.8f, slowSway * 1.4f, damp);
                    BlendBone(spine1, spine1Rest, 3.5f + hitch * 2.2f, 0f, 0f, damp);
                    BlendBone(spine2, spine2Rest, 4.2f + hitch * 2.6f, Mathf.Sin(g * 1.3f) * 1.8f, 0f, damp);
                    BlendBone(neck, neckRest, 5.5f + sobBreath * 1.5f, 0f, Mathf.Sin(g * 1.1f) * 2.5f, damp);
                    BlendBone(head, headRest, 8.5f + hitch * 3.8f, Mathf.Sin(g * 1.4f) * 3.5f, Mathf.Sin(g * 0.9f) * 3.0f, damp);

                    BlendBone(lClavicle, lClavRest, -2f - hitch * 4.5f, 0f, -3f - hitch * 3f, damp);
                    BlendBone(rClavicle, rClavRest, -2f - hitch * 4.5f, 0f, 3f + hitch * 3f, damp);

                    BlendArm(lUpperArm, -56f - hitch * 4f, 20f, -12f, damp);
                    BlendArm(rUpperArm, -52f - hitch * 3f, -18f, 11f, damp);
                    BlendBone(lForearm, lForeRest, -86f - sobBreath * 3f, 8f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -82f - sobBreath * 2.5f, -7f, 0f, damp);
                    BlendBone(lHand, lHandRest, -12f, 8f, 6f, damp);
                    BlendBone(rHand, rHandRest, -10f, -8f, -6f, damp);

                    BlendNaturalStance(weightShift: slowSway * 0.5f + 0.35f, damp);
                    break;
                }

                case GhostAnimState.Storytelling:
                {
                    curBlendRate = 4.2f;
                    float sway = Mathf.Sin(g * 1.45f);
                    float gesture = Mathf.Sin(g * 2.3f);
                    float tremble = Mathf.Sin(g * 7.2f) * 0.9f;

                    BlendPelvis(new Vector3(sway * 0.018f, -0.004f + breath * 0.004f, 0f), 0f, sway * 3.0f, -sway * 1.5f, damp);
                    BlendBone(spine, spineRest, 2.5f + breath * 0.8f, sway * 2.6f, sway * 1.2f, damp);
                    BlendBone(spine1, spine1Rest, 2.2f, sway * 1.8f, 0f, damp);
                    BlendBone(spine2, spine2Rest, 2.8f + tremble * 0.3f, sway * 2.2f, 0f, damp);
                    BlendBone(neck, neckRest, 4.0f, sway * 2.5f, sway * 2.0f, damp);
                    BlendBone(head, headRest, 6.5f + tremble * 0.6f, sway * 5.2f, sway * 3.8f, damp);

                    BlendBone(lClavicle, lClavRest, -1f + breath * 1.5f, 0f, -1.5f, damp);
                    BlendBone(rClavicle, rClavRest, -1f + breath * 1.5f, 0f, 1.5f, damp);

                    BlendArm(lUpperArm, -30f + gesture * 5f, 14f, -8f, damp);
                    BlendArm(rUpperArm, -10f - gesture * 4f, -6f, 6f, damp);
                    BlendBone(lForearm, lForeRest, -64f + gesture * 6f, 6f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -26f - gesture * 5f, -4f, 0f, damp);
                    BlendBone(lHand, lHandRest, -8f, 6f, 4f, damp);
                    BlendBone(rHand, rHandRest, 6f + gesture * 5f, -4f, -4f, damp);

                    BlendNaturalStance(weightShift: -0.25f + sway * 0.45f, damp);
                    break;
                }

                case GhostAnimState.AngerBuilding:
                {
                    curBlendRate = 4.8f;
                    float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.4f));
                    float shiver = Mathf.Sin(g * 22f) * (0.4f + rise * 1.8f);
                    float heavyBreath = Mathf.Sin(g * 5.2f) * (1.0f + rise * 1.4f);

                    BlendPelvis(new Vector3(0f, Mathf.Lerp(-0.005f, 0.004f, rise), 0f), 0f, 0f, 0f, damp);
                    BlendBone(spine, spineRest, Mathf.Lerp(3f, -1.0f, rise), 0f, shiver * 0.25f, damp);
                    BlendBone(spine1, spine1Rest, Mathf.Lerp(2.5f, -0.5f, rise) + heavyBreath * 0.5f, 0f, 0f, damp);
                    BlendBone(spine2, spine2Rest, Mathf.Lerp(3f, 0f, rise) + heavyBreath * 0.6f, 0f, -shiver * 0.25f, damp);
                    BlendBone(neck, neckRest, Mathf.Lerp(4f, 1f, rise), 0f, shiver * 0.6f, damp);
                    BlendBone(head, headRest, Mathf.Lerp(7f, 4f, rise), 0f, shiver * 0.9f, damp);

                    BlendBone(lClavicle, lClavRest, Mathf.Lerp(-1f, -4f, rise) + heavyBreath * 0.7f, 0f, Mathf.Lerp(-1.5f, 2f, rise), damp);
                    BlendBone(rClavicle, rClavRest, Mathf.Lerp(-1f, -4f, rise) + heavyBreath * 0.7f, 0f, Mathf.Lerp(1.5f, -2f, rise), damp);

                    BlendArm(lUpperArm, Mathf.Lerp(-24f, 5f, rise), Mathf.Lerp(10f, -2f, rise), -4f - rise * 3f, damp);
                    BlendArm(rUpperArm, Mathf.Lerp(-12f, 5f, rise), Mathf.Lerp(-6f, 2f, rise), 4f + rise * 3f, damp);
                    BlendBone(lForearm, lForeRest, Mathf.Lerp(-52f, -12f, rise), 0f, 0f, damp);
                    BlendBone(rForearm, rForeRest, Mathf.Lerp(-24f, -12f, rise), 0f, 0f, damp);
                    BlendBone(lHand, lHandRest, 10f * rise, 0f, 0f, damp);
                    BlendBone(rHand, rHandRest, 10f * rise, 0f, 0f, damp);

                    BlendNaturalStance(weightShift: Mathf.Lerp(-0.2f, 0f, rise), damp);
                    break;
                }

                case GhostAnimState.AngryTurnAndNeckCircle:
                {
                    curBlendRate = 7.2f;
                    float turnU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.30f) / 2.15f));
                    float turnVel = Mathf.Sin(turnU * Mathf.PI);
                    float twitch = Mathf.Sin(g * 28f) * 2.4f * Mathf.Clamp01(t / 1.4f);

                    float stepLift = Mathf.Sin(turnU * Mathf.PI);
                    BlendPelvis(new Vector3(turnVel * 0.025f, -0.012f * stepLift, 0f), 1.5f, -turnVel * 12f, turnVel * 3f, damp);
                    BlendBone(spine, spineRest, 2f, -turnVel * 10f, 4f * turnU + twitch * 0.15f, damp);
                    BlendBone(spine1, spine1Rest, 3f, -turnVel * 8f, -2f * turnU, damp);
                    BlendBone(spine2, spine2Rest, 4f, -turnVel * 6f, 4f * turnU - twitch * 0.2f, damp);

                    float circleU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.3f));
                    float angleRad = circleU * Mathf.PI * 2f;
                    float neckPitch = 6f + Mathf.Cos(angleRad) * 14f;
                    float neckRoll = Mathf.Sin(angleRad) * 32f + twitch;
                    BlendBone(neck, neckRest, neckPitch * 0.52f, Mathf.Sin(angleRad) * 10f - turnVel * 6f, neckRoll * 0.52f, damp);
                    BlendBone(head, headRest, neckPitch * 0.48f, -Mathf.Sin(angleRad) * 8f, neckRoll * 0.48f, damp);

                    BlendBone(lClavicle, lClavRest, -2f, -turnVel * 4f, -2f, damp);
                    BlendBone(rClavicle, rClavRest, -2f, turnVel * 4f, 2f, damp);

                    BlendArm(lUpperArm, -14f - turnVel * 12f, 8f, -7f, damp);
                    BlendArm(rUpperArm, 6f + turnVel * 8f, -8f, 7f, damp);
                    BlendBone(lForearm, lForeRest, -32f - turnVel * 12f, 0f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -18f, 0f, 0f, damp);
                    BlendBone(lHand, lHandRest, 12f, 4f, 4f, damp);
                    BlendBone(rHand, rHandRest, 12f, -4f, -4f, damp);

                    BlendBone(lThigh, lThighRest, -stepLift * 14f - 2f, -4f * stepLift, 0f, damp);
                    BlendBone(rThigh, rThighRest, stepLift * 8f - 1f, 5f * stepLift, 0f, damp);
                    BlendBone(lCalf, lCalfRest, 4f + stepLift * 24f, 0f, 0f, damp);
                    BlendBone(rCalf, rCalfRest, 4f + stepLift * 8f, 0f, 0f, damp);
                    BlendBone(lFoot, lFootRest, -stepLift * 10f, 0f, 0f, damp);
                    BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
                    break;
                }

                case GhostAnimState.ScaryWalk:
                {
                    curBlendRate = 8.5f;
                    float cycle = t * 3.4f;
                    float stride = Mathf.Sin(cycle);
                    float cosStride = Mathf.Cos(cycle);
                    float sharpTwitch = Mathf.Pow(Mathf.Abs(Mathf.Sin(g * 14.5f)), 5f) * (Mathf.Sin(g * 6.1f) >= 0f ? 1f : -1f);

                    float bobY = -0.022f + Mathf.Abs(stride) * 0.028f;
                    float hipSwayX = -cosStride * 0.028f;
                    float hipYaw = stride * 9f;
                    float hipRoll = -stride * 4.5f;

                    BlendPelvis(new Vector3(hipSwayX, bobY, 0f), 4f, hipYaw, hipRoll, damp);
                    BlendBone(spine, spineRest, 6f, -stride * 6f, stride * 3.5f, damp);
                    BlendBone(spine1, spine1Rest, 4.5f, -stride * 5f, -stride * 2.0f, damp);
                    BlendBone(spine2, spine2Rest, 4.0f, -stride * 4f, 5f + sharpTwitch * 4f, damp);

                    float eerieRoll = 26f + Mathf.Sin(g * 2.2f) * 6f + sharpTwitch * 9f;
                    float eeriePitch = 9f + Mathf.Cos(cycle) * 3.5f;
                    BlendBone(neck, neckRest, eeriePitch * 0.52f, -4f, eerieRoll * 0.52f, damp);
                    BlendBone(head, headRest, eeriePitch * 0.48f, 5f, eerieRoll * 0.48f, damp);

                    BlendBone(lClavicle, lClavRest, -1f + stride * 2f, -stride * 3f, -2f, damp);
                    BlendBone(rClavicle, rClavRest, -1f - stride * 2f, stride * 3f, 2f, damp);

                    BlendArm(lUpperArm, -26f + stride * 18f, 8f, -8f + sharpTwitch * 3f, damp);
                    BlendArm(rUpperArm, -14f - stride * 18f, -8f, 8f, damp);
                    BlendBone(lForearm, lForeRest, -32f + Mathf.Max(0f, -stride) * 14f, 0f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -24f + Mathf.Max(0f, stride) * 14f, 0f, 0f, damp);
                    BlendBone(lHand, lHandRest, 18f + cosStride * 8f, 0f, 4f, damp);
                    BlendBone(rHand, rHandRest, 18f - cosStride * 8f, 0f, -4f, damp);

                    float lSwing = Mathf.Clamp01(-cosStride);
                    float rSwing = Mathf.Clamp01(cosStride);
                    BlendBone(lThigh, lThighRest, -stride * 25f - 4f, -2f, 0f, damp);
                    BlendBone(rThigh, rThighRest, stride * 22f - 4f, 2f, 0f, damp);
                    BlendBone(lCalf, lCalfRest, 6f + lSwing * 38f + Mathf.Max(0f, stride) * 10f, 0f, 0f, damp);
                    BlendBone(rCalf, rCalfRest, 6f + rSwing * 36f + Mathf.Max(0f, -stride) * 10f, 0f, 0f, damp);
                    BlendBone(lFoot, lFootRest, -stride * 14f - lSwing * 8f, 0f, 0f, damp);
                    BlendBone(rFoot, rFootRest, stride * 14f - rSwing * 8f, 0f, 0f, damp);
                    break;
                }

                case GhostAnimState.ThreatenLoom:
                {
                    // Menacing coiled hover while delivering "You will pay back!" right before launching like Superman
                    curBlendRate = 7.5f;
                    float hoverLift = Mathf.SmoothStep(0f, 0.16f, Mathf.Clamp01(t / 1.4f)) + Mathf.Sin(g * 4.5f) * 0.015f;
                    float rageTremble = Mathf.Sin(g * 32f) * 2.6f;

                    BlendPelvis(new Vector3(0f, hoverLift, 0f), 14f, 0f, rageTremble * 0.35f, damp);
                    BlendBone(spine, spineRest, 10f, 0f, rageTremble * 0.25f, damp);
                    BlendBone(spine1, spine1Rest, 8f, 0f, 0f, damp);
                    BlendBone(spine2, spine2Rest, 6f, 0f, -rageTremble * 0.25f, damp);
                    // Head angled slightly forward so hair veil keeps face hidden in Ch 1
                    BlendBone(neck, neckRest, -4f, 0f, 14f + rageTremble * 0.8f, damp);
                    BlendBone(head, headRest, 12f, 0f, 12f + rageTremble, damp);

                    BlendBone(lClavicle, lClavRest, -6f, -6f, -4f, damp);
                    BlendBone(rClavicle, rClavRest, -6f, 6f, 4f, damp);
                    // Hands rise menacingly like claws ready to lunge for the throat
                    BlendArm(lUpperArm, -62f, 18f, -12f, damp);
                    BlendArm(rUpperArm, -62f, -18f, 12f, damp);
                    BlendBone(lForearm, lForeRest, -48f, 10f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -48f, -10f, 0f, damp);
                    BlendBone(lHand, lHandRest, -22f, 0f, 0f, damp);
                    BlendBone(rHand, rHandRest, -22f, 0f, 0f, damp);

                    // Feet subtly lifting off ground as supernatural levitation begins
                    BlendBone(lThigh, lThighRest, 8f, -3f, 0f, damp);
                    BlendBone(rThigh, rThighRest, 12f, 3f, 0f, damp);
                    BlendBone(lCalf, lCalfRest, 14f, 0f, 0f, damp);
                    BlendBone(rCalf, rCalfRest, 20f, 0f, 0f, damp);
                    BlendBone(lFoot, lFootRest, 26f, 0f, 0f, damp);
                    BlendBone(rFoot, rFootRest, 26f, 0f, 0f, damp);
                    break;
                }

                case GhostAnimState.FlyingNeckGrab:
                {
                    // SUPERMAN HORIZONTAL FLIGHT: body pitched ~78 deg forward horizontally in midair,
                    // legs streaming straight behind, BOTH ARMS stretched straight FORWARD horizontally
                    // with clawed hands converging directly to grab the player's neck!
                    curBlendRate = 16f;
                    float flutter = Mathf.Sin(g * 26f);

                    BlendPelvis(new Vector3(0f, 0.44f, 0f), 78f, 0f, flutter * 2.5f, damp);
                    BlendBone(spine, spineRest, -6f, 0f, 0f, damp);
                    BlendBone(spine1, spine1Rest, -6f, 0f, 0f, damp);
                    BlendBone(spine2, spine2Rest, -4f, 0f, 0f, damp);

                    // Head lifted just enough to aim forward while thick front hair veil still conceals face in Ch 1
                    BlendBone(neck, neckRest, -26f, 0f, flutter * 5f, damp);
                    BlendBone(head, headRest, -22f, 0f, -flutter * 4f, damp);

                    // BOTH ARMS aimed dead-horizontal FORWARD straight toward the player's neck (like Superman flying to grab throat!)
                    BlendBone(lClavicle, lClavRest, -4f, -10f, -4f, damp);
                    BlendBone(rClavicle, rClavRest, -4f, 10f, 4f, damp);
                    BlendArm(lUpperArm, -86f, 14f, -6f, damp);
                    BlendArm(rUpperArm, -86f, -14f, 6f, damp);
                    BlendBone(lForearm, lForeRest, -12f, 6f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -12f, -6f, 0f, damp);
                    // Open grasping hands aimed straight at player's neck
                    BlendBone(lHand, lHandRest, -18f, 8f, 0f, damp);
                    BlendBone(rHand, rHandRest, -18f, -8f, 0f, damp);

                    // Legs trailing straight back horizontally in midair with slight eerie flutter
                    BlendBone(lThigh, lThighRest, 8f + flutter * 3f, -4f, 0f, damp);
                    BlendBone(rThigh, rThighRest, 12f - flutter * 3f, 4f, 0f, damp);
                    BlendBone(lCalf, lCalfRest, 8f, 0f, 0f, damp);
                    BlendBone(rCalf, rCalfRest, 12f, 0f, 0f, damp);
                    BlendBone(lFoot, lFootRest, 38f, 0f, 0f, damp);
                    BlendBone(rFoot, rFootRest, 38f, 0f, 0f, damp);
                    break;
                }
            }
        }

        void BlendNaturalStance(float weightShift, float damp)
        {
            float lRelax = Mathf.Clamp01(weightShift);
            float rRelax = Mathf.Clamp01(-weightShift);
            BlendBone(lThigh, lThighRest, -2f - lRelax * 4.5f, -1.5f, lRelax * 1.5f, damp);
            BlendBone(rThigh, rThighRest, -2f - rRelax * 4.5f, 1.5f, -rRelax * 1.5f, damp);
            BlendBone(lCalf, lCalfRest, 3.5f + lRelax * 8.5f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 3.5f + rRelax * 8.5f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -lRelax * 3.5f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -rRelax * 3.5f, 0f, 0f, damp);
        }

        void BlendPelvis(Vector3 rootSpaceOffset, float pitchDeg, float yawDeg, float rollDeg, float damp)
        {
            if (!pelvis || !pelvis.parent) return;
            curPelvisOff = Vector3.Lerp(curPelvisOff, rootSpaceOffset, damp);
            pelvis.localPosition = pelvisRestPos + pelvis.parent.InverseTransformVector(transform.TransformVector(curPelvisOff));
            BlendBone(pelvis, pelvisRestRot, pitchDeg, yawDeg, rollDeg, damp);
        }

        void BlendArm(Transform arm, float pitchDeg, float yawDeg, float rollDeg, float damp)
        {
            if (!arm || !arm.parent) return;
            if (useCachedRestArms)
            {
                bool isLeft = arm == lUpperArm;
                Quaternion restLocal = isLeft ? lArmRest : rArmRest;
                // First drop A-pose arms (~42 deg out) smoothly down to a natural relaxed hanging angle (~8 deg clear of hips),
                // then apply pitch/yaw/roll in world space so negative pitch swings hanging arms cleanly FORWARD!
                float naturalDropRoll = isLeft ? 38f : -38f;
                Quaternion worldDelta = Quaternion.AngleAxis(yawDeg, transform.up)
                                      * Quaternion.AngleAxis(pitchDeg, transform.right)
                                      * Quaternion.AngleAxis(rollDeg + naturalDropRoll, transform.forward);
                Quaternion localDelta = Quaternion.Inverse(arm.parent.rotation) * worldDelta * arm.parent.rotation;
                Quaternion targetLocal = localDelta * restLocal;
                arm.localRotation = damp >= 0.999f ? targetLocal : Quaternion.Slerp(arm.localRotation, targetLocal, damp);
                return;
            }
            Vector3 euler = arm == lUpperArm ? new Vector3(5.35f, 277.5f, 354.74f) : new Vector3(354.65f, 82.5f, 354.74f);
            BlendBone(arm, Quaternion.Euler(euler), pitchDeg, yawDeg, rollDeg, damp);
        }

        void BlendBone(Transform bone, Quaternion restLocal, float pitchRightDeg, float yawUpDeg, float rollFwdDeg, float damp)
        {
            if (!bone || !bone.parent) return;
            Quaternion worldDelta = Quaternion.AngleAxis(yawUpDeg, transform.up)
                                  * Quaternion.AngleAxis(pitchRightDeg, transform.right)
                                  * Quaternion.AngleAxis(rollFwdDeg, transform.forward);
            Quaternion localDelta = Quaternion.Inverse(bone.parent.rotation) * worldDelta * bone.parent.rotation;
            Quaternion targetLocal = localDelta * restLocal;
            bone.localRotation = damp >= 0.999f ? targetLocal : Quaternion.Slerp(bone.localRotation, targetLocal, damp);
        }

        static Transform FindBone(Transform root, string name)
        {
            if (!root) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindBone(root.GetChild(i), name);
                if (found) return found;
            }
            return null;
        }
    }
}
