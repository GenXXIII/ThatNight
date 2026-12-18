using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class KhmerHumanAnimator : MonoBehaviour
    {
        void ApplyIdleWarm(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.65f * personalCadence);
            // Multi-octave organic Perlin sway so no two standing humans ever repeat identically
            float organicShift = (Mathf.PerlinNoise(t * 0.16f + phaseOffset * 3.1f, 0.37f) - 0.5f) * 2f;
            float shift = Mathf.Lerp(Mathf.Sin(t * 0.48f), organicShift, 0.55f);
            float glance = Mathf.Sin(t * 0.42f + 1.3f) * 12f + (Mathf.PerlinNoise(t * 0.22f + phaseOffset, 1.7f) - 0.5f) * 12f;
            float nod = Mathf.Sin(t * 0.95f) * 3.2f;

            // Real humans subtly rest weight onto one hip (contrapposto stance) rather than standing symmetrically rigid!
            BlendPelvis(new Vector3(shift * 0.026f, breath * 0.004f - Mathf.Abs(shift) * 0.008f, 0f),
                        1.5f, shift * 4.5f, -shift * 2.2f, damp);
            BlendBone(spine, spineRest, 1.5f + breath * 0.9f, -shift * 3.2f, shift * 2.0f, damp);
            BlendBone(spine1, spine1Rest, 1.2f + breath * 0.8f, shift * 1.8f, shift * 0.8f, damp);
            // Eye -> Head -> Upper-Chest kinetic anticipation follow!
            float chestLookFollow = Mathf.Clamp(curHeadYawDeg * 0.18f, -7f, 7f);
            BlendBone(spine2, spine2Rest, 1.0f + breath * 0.7f, shift * 2.5f + chestLookFollow, -shift * 0.8f, damp);
            BlendBone(neck, neckRest, nod * 0.4f, glance * 0.35f + curHeadYawDeg * 0.28f, -shift * 1.2f, damp);
            ApplyHeadLook(nod * 0.6f, glance * 0.65f, damp);

            // Subtle breathing clavicle rise
            BlendBone(lClavicle, lClavRest, 0f, 0f, -breath * 1.6f, damp);
            BlendBone(rClavicle, rClavRest, 0f, 0f, breath * 1.6f, damp);

            if (!isMale)
            {
                BlendBone(lUpperArm, lUpperRest, -9f + breath * 1.2f, 11f, -6f, damp);
                BlendBone(rUpperArm, rUpperRest, -9f + breath * 1.2f, -11f, 6f, damp);
                BlendBone(lForearm, lForeRest, -26f + shift * 3.5f, 12f, 0f, damp);
                BlendBone(rForearm, rForeRest, -26f - shift * 3.5f, -12f, 0f, damp);
            }
            else
            {
                BlendBone(lUpperArm, lUpperRest, -2f + shift * 2.2f, 4f, -4f, damp);
                BlendBone(rUpperArm, rUpperRest, -2f - shift * 2.2f, -4f, 4f, damp);
                BlendBone(lForearm, lForeRest, -13f + breath * 1.8f, 3f, 0f, damp);
                BlendBone(rForearm, rForeRest, -13f + breath * 1.8f, -3f, 0f, damp);
            }
            BlendBone(lHand, lHandRest, 4f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 4f, damp);
            BlendFingers(curlDeg: 18f, damp: damp);

            // Contrapposto stance legs (one knee unlocked while the other supports weight)
            float lUnlock = Mathf.Clamp01(shift);
            float rUnlock = Mathf.Clamp01(-shift);
            BlendBone(lThigh, lThighRest, -1.5f - lUnlock * 3.5f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.5f - rUnlock * 3.5f, 2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 2.5f + lUnlock * 6.5f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 2.5f + rUnlock * 6.5f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -lUnlock * 2.5f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -rUnlock * 2.5f, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, 0f, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, 0f, 0f, 0f, damp);
        }

        // =========================================================================
        // 2. TRUE BIOMECHANICAL HUMAN WALK (VELOCITY-LOCKED, ZERO SKATING)
        // =========================================================================
        void ApplyHumanWalk(float t, float dt, float damp, bool carryingTray, bool holdingPka = false)
        {
            // Lock gait phase directly to actual ground speed (graceful Khmer stride ~1.36-1.50m)
            float effSpeed = smoothedSpeed > 0.05f ? smoothedSpeed : 0f;
            float strideLen = dignifiedGait ? (isMale ? 1.50f : 1.44f) : (isMale ? 1.44f : 1.32f);
            float strideBlend = Mathf.SmoothStep(0f, 1f, effSpeed / 0.55f);
            // Shorter steps on a slow approach keep the cadence alive without a full stride.
            strideLen *= Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(0.18f, 1.12f, effSpeed));

            if (effSpeed > 0.03f || lastGroundDistance > 0f)
            {
                // Root translation owns the stride. A timer or smoothed velocity keeps the
                // legs cycling after the actor stops and makes feet slide on variable paths.
                gaitPhase += lastGroundDistance / (strideLen / personalCadence) * Mathf.PI * 2f;
            }
            else
            {
                // Smoothly ease straight into real human standing idle — while KEEPING arms raised if holding a tray or Pka!
                ApplyIdleWarm(t, damp);
                if (carryingTray)
                {
                    float idleBob = Mathf.Sin(t * 1.65f * personalCadence) * 1.1f;
                    BlendBone(lClavicle, lClavRest, -4f, 4f, -2f, damp);
                    BlendBone(rClavicle, rClavRest, -4f, -4f, 2f, damp);
                    BlendBone(lUpperArm, lUpperRest, -30f + idleBob, 14f, -8f, damp);
                    BlendBone(rUpperArm, rUpperRest, -30f + idleBob, -14f, 8f, damp);
                    BlendBone(lForearm, lForeRest, -66f - idleBob * 0.6f, 16f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -66f - idleBob * 0.6f, -16f, 0f, damp);
                    BlendBone(lHand, lHandRest, 8f, 0f, -12f, damp);
                    BlendBone(rHand, rHandRest, 8f, 0f, 12f, damp);
                    BlendFingers(curlDeg: 28f, damp: damp);
                }
                else if (holdingPka)
                {
                    float sway = Mathf.Sin(t * 1.5f * personalCadence) * 1.4f;
                    BlendBone(lClavicle, lClavRest, -4f, 5f, -2f, damp);
                    BlendBone(rClavicle, rClavRest, -4f, -5f, 2f, damp);
                    BlendBone(lUpperArm, lUpperRest, -38f + sway, 18f, -6f, damp);
                    BlendBone(rUpperArm, rUpperRest, -42f + sway, -18f, 6f, damp);
                    BlendBone(lForearm, lForeRest, -78f, 22f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -82f, -22f, 0f, damp);
                    BlendBone(lHand, lHandRest, 4f, 0f, -8f, damp);
                    BlendBone(rHand, rHandRest, 4f, 0f, 8f, damp);
                    BlendFingers(curlDeg: 46f, damp: damp);
                }
                return;
            }

            float pL = Mathf.Repeat(gaitPhase, Mathf.PI * 2f);
            float pR = Mathf.Repeat(gaitPhase + Mathf.PI, Mathf.PI * 2f);

            // Asymmetric real human walk curves for each leg (0 = heel strike, 0.6*2pi = toe-off, 0.8*2pi = peak swing)
            EvaluateHumanWalkLeg(pL, out float lThighP, out float lKneeP, out float lAnkleP, out float lToeP);
            EvaluateHumanWalkLeg(pR, out float rThighP, out float rKneeP, out float rAnkleP, out float rToeP);

            // Scale amplitude smoothly with real walking speed so arms & legs swing naturally (never stiff/frozen!)
            float amp = Mathf.Lerp(0.62f, dignifiedGait ? 0.92f : 1.05f, Mathf.Clamp01(effSpeed / 1.25f)) * strideBlend * personalEnergy;

            // EXACT biomechanical arm-to-leg coupling derived directly from real leg swing!
            // When LEFT leg is forward (lThighP < 0, rThighP > 0) => legSwingNorm ≈ -1:
            //   - Pelvis twists LEFT hip forward (+yaw), Ribcage twists RIGHT shoulder forward (-yaw)
            //   - RIGHT arm swings FORWARD (-pitch), LEFT arm swings BACKWARD (+pitch) — 100% locked opposite-limb human gait!
            float legSwingNorm = Mathf.Clamp((lThighP - rThighP) / 42f, -1.15f, 1.15f);
            float midStanceVault = -Mathf.Cos(gaitPhase * 2f); // +1 at mid-stance, -1 at double-support heel strike!
            float latShift = Mathf.Sin(gaitPhase);      // Shifts smoothly over supporting foot!
            float bankDeg = Mathf.Clamp(-smoothedTurnRate * 0.045f * effSpeed, -6f, 6f);

            float bobY = (-0.008f + midStanceVault * (dignifiedGait ? 0.015f : 0.022f)) * amp;
            float torsoPitch = dignifiedGait ? 1.2f : (2.4f + effSpeed * 1.4f);
            // Weight shifts OVER the supporting stance foot (-X at Left mid-stance, +X at Right mid-stance!)
            BlendPelvis(
                new Vector3(-latShift * (dignifiedGait ? 0.018f : 0.022f) * amp, bobY, 0f),
                pitchDeg: torsoPitch * amp,
                yawDeg: -legSwingNorm * (dignifiedGait ? 5.8f : 7.8f) * amp,
                rollDeg: (latShift * (dignifiedGait ? 2.1f : 3.0f) * amp) + bankDeg,
                damp: damp);

            // Progressive spinal counter-rotation & shoulder-leveling counter-roll synced 100% to opposite-limb walk!
            float spineLift = dignifiedGait ? -1.0f : 1.4f;
            BlendBone(spine, spineRest, (dignifiedGait ? 0.8f : 2.0f + midStanceVault * 0.8f) * amp, legSwingNorm * 4.8f * amp, -latShift * 1.8f * amp + bankDeg * 0.4f, damp);
            BlendBone(spine1, spine1Rest, spineLift * amp, legSwingNorm * 5.2f * amp, -latShift * 1.0f * amp, damp);
            BlendBone(spine2, spine2Rest, (dignifiedGait ? -0.8f : 1.2f) * amp, legSwingNorm * 4.5f * amp, latShift * 0.7f * amp, damp);

            // Vestibulo-ocular head stabilization (calm natural gaze)
            BlendBone(neck, neckRest, -1.4f * amp - midStanceVault * 1.0f * amp, -legSwingNorm * 4.2f * amp, -bankDeg * 0.5f, damp);
            float walkGlance = dignifiedGait ? Mathf.Sin(t * 0.52f) * 4.5f : Mathf.Sin(t * 0.75f) * 7.0f;
            ApplyHeadLook((dignifiedGait ? -0.6f : -1.4f) * amp, walkGlance + Mathf.Clamp(smoothedTurnRate * 0.14f, -22f, 22f), damp);

            if (carryingTray)
            {
                BlendBone(lClavicle, lClavRest, -2f, 3f, -2f, damp);
                BlendBone(rClavicle, rClavRest, -2f, -3f, 2f, damp);
                // When exact 2-bone Arm IK prop grips are bound, DO NOT fight IK with hardcoded high arm poses!
                if (!propLeftGrip || !propRightGrip)
                {
                    float trayBob = midStanceVault * 1.4f * amp;
                    BlendBone(lUpperArm, lUpperRest, -18f + trayBob, 10f, -6f, damp);
                    BlendBone(rUpperArm, rUpperRest, -18f + trayBob, -10f, 6f, damp);
                    BlendBone(lForearm, lForeRest, -74f - trayBob * 0.5f, 12f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -74f - trayBob * 0.5f, -12f, 0f, damp);
                    BlendBone(lHand, lHandRest, 6f, 0f, -10f, damp);
                    BlendBone(rHand, rHandRest, 6f, 0f, 10f, damp);
                    BlendFingers(curlDeg: 10f, damp: damp);
                }
            }
            else if (holdingPka)
            {
                BlendBone(lClavicle, lClavRest, -3f, 4f, -2f, damp);
                BlendBone(rClavicle, rClavRest, -3f, -4f, 2f, damp);
                if (!propLeftGrip || !propRightGrip)
                {
                    float pkaBob = midStanceVault * 1.4f * amp;
                    BlendBone(lUpperArm, lUpperRest, -34f + pkaBob, 16f, -6f, damp);
                    BlendBone(rUpperArm, rUpperRest, -38f + pkaBob, -16f, 6f, damp);
                    BlendBone(lForearm, lForeRest, -76f - pkaBob * 0.4f, 20f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -80f - pkaBob * 0.4f, -20f, 0f, damp);
                    BlendBone(lHand, lHandRest, 4f, 0f, -8f, damp);
                    BlendBone(rHand, rHandRest, 4f, 0f, 8f, damp);
                    BlendFingers(curlDeg: 46f, damp: damp);
                }
            }
            else
            {
                // REAL HUMAN OPPOSITE-LIMB PENDULUM ARM SWING (verified against exact Bip01 bone axes!):
                // Neutralizes the +5 deg forward & inward bias of lUpperRest AND uses neutral Quaternion.identity
                // for Forearms (eliminating the 28-deg inward-belly tuck of lForeRest!) so arms swing cleanly
                // forward & backward beside the hips in exact 180-deg opposition to the legs!
                float armAmp = (dignifiedGait ? (isMale ? 17f : 14f) : (isMale ? 23f : 20f)) * amp;
                float lArmPitch = 5.0f - legSwingNorm * armAmp; // negative = forward, positive = backward behind hip!
                float rArmPitch = 5.0f + legSwingNorm * armAmp;
                float lFwdAmt = Mathf.Clamp01(legSwingNorm); // 1 when LEFT arm swings forward
                float rFwdAmt = Mathf.Clamp01(-legSwingNorm); // 1 when RIGHT arm swings forward

                // Clavicles glide forward smoothly with the swinging shoulder
                BlendBone(lClavicle, lClavRest, 0f, legSwingNorm * 4.5f * amp, -1.5f, damp);
                BlendBone(rClavicle, rClavRest, 0f, legSwingNorm * 4.5f * amp, 1.5f, damp);

                // Upper arms swing purely fore-and-aft beside the hips (yaw = 0, roll = ±8.5 deg cancels inward rest bias!)
                BlendBone(lUpperArm, lUpperRest, lArmPitch, 0f, -8.5f + lFwdAmt * 2.0f, damp);
                BlendBone(rUpperArm, rUpperRest, rArmPitch, 0f, 8.5f - rFwdAmt * 2.0f, damp);

                // Forearms built from true neutral straight arm (Quaternion.identity):
                // gentle -7 deg backswing extension -> crisp -32/-36 deg sagittal forward elbow flex (ZERO belly-tuck!)
                float elbowBend = isMale ? 28f : 24f;
                BlendBone(lForearm, Quaternion.identity, -7.5f - lFwdAmt * elbowBend * amp, 0f, 0f, damp);
                BlendBone(rForearm, Quaternion.identity, -7.5f - rFwdAmt * elbowBend * amp, 0f, 0f, damp);

                // Neutralized wrists with soft phase-lagged pendulum follow-through so hands never look locked to forearms!
                float wristFollow = Mathf.Sin(gaitPhase - 0.42f) * 9.5f * amp;
                BlendBone(lHand, lHandRest, wristFollow, 0f, -11.5f + lFwdAmt * 2.5f, damp);
                BlendBone(rHand, rHandRest, -wristFollow, 0f, 11.5f - rFwdAmt * 2.5f, damp);
                BlendArticulatedFingers(isLeft: true, indexDeg: 13f, pinkyDeg: 25f, spreadDeg: 1.5f, damp: damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 13f, pinkyDeg: 25f, spreadDeg: 1.5f, damp: damp);
            }

            // Apply asymmetric real-human legs, ankles, and toes (dignified silk Sampot keeps graceful subtle knee fold!)
            float legThighScale = (dignifiedGait && !isMale) ? 0.84f : 1.0f;
            float legKneeScale = (dignifiedGait && !isMale) ? 0.72f : (dignifiedGait ? 0.86f : 0.96f);
            BlendBone(lThigh, lThighRest, lThighP * amp * legThighScale, -1.5f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP * amp * legThighScale, 1.5f, 0f, damp);
            BlendBone(lCalf, lCalfRest, Mathf.Max(2f, lKneeP * amp * legKneeScale), 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, Mathf.Max(2f, rKneeP * amp * legKneeScale), 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, lAnkleP * amp * 0.85f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, rAnkleP * amp * 0.85f, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, lToeP * amp * 0.80f, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, rToeP * amp * 0.80f, 0f, 0f, damp);
        }

        /// <summary>
        /// Evaluates a single leg's real human walking angles across cycle phase [0 .. 2*PI]:
        ///   u = 0.00 : Heel Strike (thigh forward -26 deg, knee nearly straight 5 deg, ankle dorsiflexed -11 deg)
        ///   u = 0.14 : Loading Response (shock-absorbing 15 deg knee flex as body weight lands!)
        ///   u = 0.34 : Mid-Stance (thigh vertical, knee extends to 4 deg vaulting body upward)
        ///   u = 0.58 : Push-Off / Toe-Off (thigh trailing +18 deg, ankle plantarflexes +22 deg, toes bend!)
        ///   u = 0.78 : Mid-Swing (knee folds deeply to 58 deg so foot clears the ground cleanly)
        ///   u = 0.94 : Terminal Swing (thigh swings forward -27 deg, knee extends preparing heel strike)
        /// </summary>
        static void EvaluateHumanWalkLeg(float phaseRad, out float thighDeg, out float kneeDeg, out float ankleDeg, out float toeDeg)
        {
            float u = Mathf.Repeat(phaseRad / (Mathf.PI * 2f), 1f);

            // Thigh pitch (negative = forward, positive = backward)
            if (u < 0.58f)
            {
                // Stance: linear-smooth sweep from front (-25 deg) back past vertical to push-off (+18 deg)
                float s = u / 0.58f;
                thighDeg = Mathf.Lerp(-25f, 18f, s + Mathf.Sin(s * Mathf.PI) * 0.06f);
            }
            else
            {
                // Swing: crisp acceleration from trailing (+18 deg) forward to (-26 deg) with slight terminal overshoot
                float s = (u - 0.58f) / 0.42f;
                float ease = Mathf.SmoothStep(0f, 1f, s);
                thighDeg = Mathf.Lerp(18f, -25f, ease) - Mathf.Sin(s * Mathf.PI) * 4.5f;
            }

            // Double-peak human knee curve (positive = backward anatomical knee bend)
            if (u < 0.14f)
                kneeDeg = Mathf.Lerp(5f, 16f, Mathf.SmoothStep(0f, 1f, u / 0.14f));      // Loading response absorption!
            else if (u < 0.36f)
                kneeDeg = Mathf.Lerp(16f, 4f, Mathf.SmoothStep(0f, 1f, (u - 0.14f) / 0.22f)); // Mid-stance vault!
            else if (u < 0.58f)
                kneeDeg = Mathf.Lerp(4f, 34f, Mathf.SmoothStep(0f, 1f, (u - 0.36f) / 0.22f)); // Pre-swing heel lift
            else if (u < 0.77f)
                kneeDeg = Mathf.Lerp(34f, 60f, Mathf.SmoothStep(0f, 1f, (u - 0.58f) / 0.19f)); // Peak swing clearance!
            else
                kneeDeg = Mathf.Lerp(60f, 5f, Mathf.SmoothStep(0f, 1f, (u - 0.77f) / 0.23f));  // Terminal extension!

            // Ankle roll (negative = toe lifted for heel strike, positive = toe pushing off ground)
            if (u < 0.10f)
                ankleDeg = Mathf.Lerp(-12f, 2f, u / 0.10f);
            else if (u < 0.44f)
                ankleDeg = Mathf.Lerp(2f, -6f, (u - 0.10f) / 0.34f); // Tibia rolls over flat foot
            else if (u < 0.62f)
                ankleDeg = Mathf.Lerp(-6f, 22f, Mathf.SmoothStep(0f, 1f, (u - 0.44f) / 0.18f)); // Toe push-off!
            else if (u < 0.84f)
                ankleDeg = Mathf.Lerp(22f, -10f, Mathf.SmoothStep(0f, 1f, (u - 0.62f) / 0.22f)); // Clear toes!
            else
                ankleDeg = Mathf.Lerp(-10f, -12f, (u - 0.84f) / 0.16f);

            // Toe bend right at push-off (u = 0.46 .. 0.64)
            float pushWindow = Mathf.Sin(Mathf.Clamp01((u - 0.44f) / 0.20f) * Mathf.PI);
            toeDeg = (u >= 0.44f && u <= 0.64f) ? -26f * pushWindow : 0f;
        }

        // =========================================================================
        // 2B. REAL HUMAN STAIR DESCENT (100% SYNCED OPPOSITE ARMS + CONTROLLED TREAD STEP-DOWN!)
        // =========================================================================
        static void EvaluateStairDescentLeg(float phaseRad, bool urgentRun, out float thighDeg, out float kneeDeg, out float ankleDeg, out float toeDeg)
        {
            float u = Mathf.Repeat(phaseRad / (Mathf.PI * 2f), 1f);
            float scale = urgentRun ? 1.45f : 1.0f;

            // Real human descending stairs:
            //   u = 0.00..0.55 (Support / Controlled Lowering): foot planted on upper tread, knee bends progressively
            //                   from 14 deg -> 48 deg lowering body smoothly onto the next step down!
            //   u = 0.55..0.82 (Swing Clear): trailing foot lifts off upper step, knee stays bent ~40 deg clearing riser
            //   u = 0.82..1.00 (Reach-Down Forefoot Touch): thigh reaches slightly forward (-16 deg), knee extends to 14 deg,
            //                   and toes point gently downward (+14 deg plantarflexion) so forefoot meets lower tread softly!
            if (u < 0.55f)
            {
                float s = u / 0.55f;
                thighDeg = Mathf.Lerp(-16f, 6f, Mathf.SmoothStep(0f, 1f, s)) * scale;
                kneeDeg = Mathf.Lerp(14f, 46f, Mathf.SmoothStep(0f, 1f, s)) * scale;
                ankleDeg = Mathf.Lerp(12f, -14f, Mathf.SmoothStep(0f, 1f, s)); // Forefoot settles flat -> tibia rolls forward over ankle
                toeDeg = Mathf.Lerp(-8f, -14f, s);
            }
            else if (u < 0.80f)
            {
                float s = (u - 0.55f) / 0.25f;
                thighDeg = Mathf.Lerp(6f, -12f, Mathf.SmoothStep(0f, 1f, s)) * scale;
                kneeDeg = Mathf.Lerp(46f, 38f, s) * scale;
                ankleDeg = Mathf.Lerp(-14f, 8f, Mathf.SmoothStep(0f, 1f, s));
                toeDeg = 0f;
            }
            else
            {
                float s = (u - 0.80f) / 0.20f;
                thighDeg = Mathf.Lerp(-12f, -16f, Mathf.SmoothStep(0f, 1f, s)) * scale;
                kneeDeg = Mathf.Lerp(38f, 14f, Mathf.SmoothStep(0f, 1f, s)) * scale;
                ankleDeg = Mathf.Lerp(8f, 12f, s); // Gentle downward toe reach for next step!
                toeDeg = -6f * s;
            }
        }

        void ApplyStairDescent(float t, float dt, float damp, bool urgentRun)
        {
            if (urgentRun)
            {
                // A complete left/right cycle spans two stair treads.
                gaitPhase += lastStepDist3D / 0.76f * Mathf.PI * 2f;
            }
            else
            {
                // EXACT 1:1 STEP-DISTANCE SYNC: each stair tread diagonal is ~0.38m -> advance gaitPhase by PI (1 step)
                // directly locked to actual 3D body descent so legs & body NEVER go out of sync on the stairs!
                if (lastStepDist3D > 0.0002f)
                    gaitPhase += (lastStepDist3D / 0.38f) * Mathf.PI;
            }

            float pL = Mathf.Repeat(gaitPhase, Mathf.PI * 2f);
            float pR = Mathf.Repeat(gaitPhase + Mathf.PI, Mathf.PI * 2f);

            EvaluateStairDescentLeg(pL, urgentRun, out float lThighP, out float lKneeP, out float lAnkleP, out float lToeP);
            EvaluateStairDescentLeg(pR, urgentRun, out float rThighP, out float rKneeP, out float rAnkleP, out float rToeP);

            // Derive opposite-arm swing & torso counter-twist DIRECTLY from the real legs (ZERO 90-deg phase mismatch!)
            float stairSwingNorm = Mathf.Clamp((lThighP - rThighP) / 24f, -1.1f, 1.1f);
            float latShift = Mathf.Sin(gaitPhase); // Shifts subtly onto supporting stance leg
            // Smooth controlled stance lowering synchronized 1:1 with the bending stance knee
            float stepCushion = -Mathf.Abs(Mathf.Sin(gaitPhase)) * (urgentRun ? 0.045f : 0.012f);

            float leanFwd = urgentRun ? 11f : 3.2f;
            // Weight shifts OVER the supporting stance leg on each stair tread (-X on left stance, +X on right stance!)
            BlendPelvis(
                new Vector3(-latShift * (urgentRun ? 0.020f : 0.015f), (urgentRun ? -0.022f : -0.016f) + stepCushion, 0f),
                pitchDeg: leanFwd,
                yawDeg: -stairSwingNorm * (urgentRun ? 9.0f : 4.8f),
                rollDeg: latShift * (urgentRun ? 3.8f : 2.0f),
                damp: damp);

            BlendBone(spine, spineRest, leanFwd * 0.40f, stairSwingNorm * (urgentRun ? 5.5f : 3.6f), -latShift * 1.4f, damp);
            BlendBone(spine1, spine1Rest, leanFwd * 0.22f, stairSwingNorm * (urgentRun ? 4.5f : 3.2f), -latShift * 0.8f, damp);
            BlendBone(spine2, spine2Rest, leanFwd * 0.12f, stairSwingNorm * (urgentRun ? 3.5f : 2.6f), latShift * 0.6f, damp);
            BlendBone(neck, neckRest, urgentRun ? -5f : 3.8f, -stairSwingNorm * 2.5f, 0f, damp);
            ApplyHeadLook(urgentRun ? -3f : 6.2f, Mathf.Sin(t * 0.65f) * 3.5f, damp);

            if (urgentRun)
            {
                BlendBone(lClavicle, lClavRest, -5f, stairSwingNorm * 7f, -4f, damp);
                BlendBone(rClavicle, rClavRest, -5f, stairSwingNorm * 7f, 4f, damp);
                BlendBone(lUpperArm, lUpperRest, -stairSwingNorm * 40f - 8f, 10f, -12f, damp);
                BlendBone(rUpperArm, rUpperRest, stairSwingNorm * 40f - 8f, -10f, 12f, damp);
                BlendBone(lForearm, lForeRest, -58f - Mathf.Clamp01(stairSwingNorm) * 24f, 6f, 0f, damp);
                BlendBone(rForearm, rForeRest, -58f - Mathf.Clamp01(-stairSwingNorm) * 24f, -6f, 0f, damp);
                BlendBone(lHand, lHandRest, -6f, 0f, -6f, damp);
                BlendBone(rHand, rHandRest, -6f, 0f, 6f, damp);
                BlendFingers(curlDeg: 40f, damp: damp);
            }
            else
            {
                // REAL HUMAN STAIR-DESCENT ARM BALANCE (true neutral elbow base — ZERO inward thigh tuck!):
                // When LEFT leg reaches down (stairSwingNorm < 0) -> RIGHT arm balances forward, LEFT arm trails back!
                float armAmp = isMale ? 22f : 19f;
                float lFwdAmt = Mathf.Clamp01(stairSwingNorm);
                float rFwdAmt = Mathf.Clamp01(-stairSwingNorm);

                BlendBone(lClavicle, lClavRest, -1.0f, stairSwingNorm * 3.5f, -1.5f, damp);
                BlendBone(rClavicle, rClavRest, -1.0f, stairSwingNorm * 3.5f, 1.5f, damp);
                BlendBone(lUpperArm, lUpperRest, 4.5f - stairSwingNorm * armAmp, 0f, -9.5f + lFwdAmt * 2.0f, damp);
                BlendBone(rUpperArm, rUpperRest, 4.5f + stairSwingNorm * armAmp, 0f, 9.5f - rFwdAmt * 2.0f, damp);
                BlendBone(lForearm, Quaternion.identity, -10f - lFwdAmt * 20f, 0f, 0f, damp);
                BlendBone(rForearm, Quaternion.identity, -10f - rFwdAmt * 20f, 0f, 0f, damp);
                BlendBone(lHand, lHandRest, stairSwingNorm * 6f, 0f, -11.5f, damp);
                BlendBone(rHand, rHandRest, -stairSwingNorm * 6f, 0f, 11.5f, damp);
                BlendFingers(curlDeg: 15f, damp: damp);
            }

            BlendBone(lThigh, lThighRest, lThighP, -1.5f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP, 1.5f, 0f, damp);
            BlendBone(lCalf, lCalfRest, Mathf.Max(6f, lKneeP), 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, Mathf.Max(6f, rKneeP), 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, lAnkleP, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, rAnkleP, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, lToeP, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, rToeP, 0f, 0f, damp);
        }

        // =========================================================================
        // 3. TRUE SPRING-MASS ATHLETIC HUMAN RUN / PANIC SPRINT / FOREST SEARCH JOG
        // =========================================================================
        void ApplyHumanRun(float t, float dt, float damp, bool holdingFlashlight)
        {
            float effSpeed = smoothedSpeed > 0.08f ? smoothedSpeed : 0f;
            if (effSpeed < 0.08f)
            {
                if (holdingFlashlight)
                    ApplySearchIdleScan(t, damp);
                else
                    ApplyIdleWarm(t, damp);
                return;
            }

            // Real human run stride length scales naturally with speed (~1.9m jog -> ~2.6m full sprint)
            float runFactor = Mathf.Clamp01((effSpeed - 1.2f) / 3.8f); // 0 = jog, 1 = full sprint
            float strideLen = Mathf.Lerp(1.75f, 2.55f, runFactor) * (isMale ? 1.04f : 0.96f);
            gaitPhase += lastGroundDistance / (strideLen / personalCadence) * Mathf.PI * 2f;

            float pL = Mathf.Repeat(gaitPhase, Mathf.PI * 2f);
            float pR = Mathf.Repeat(gaitPhase + Mathf.PI, Mathf.PI * 2f);

            EvaluateHumanRunLeg(pL, runFactor, out float lThighP, out float lKneeP, out float lAnkleP, out float lToeP);
            EvaluateHumanRunLeg(pR, runFactor, out float rThighP, out float rKneeP, out float rAnkleP, out float rToeP);

            // TRUE spring-mass running bounce (OPPOSITE of walking!):
            // Pelvis compresses LOWEST during stance impact (u ~ 0.14 & 0.64) and springs HIGHEST during aerial flight (u ~ 0.40 & 0.90)!
            float springFlight = -Mathf.Sin(gaitPhase * 2f - 0.45f); // +1 airborne flight, -1 stance compression!
            float hipYaw = Mathf.Cos(gaitPhase);
            float hipRoll = Mathf.Sin(gaitPhase);
            float bankDeg = Mathf.Clamp(-smoothedTurnRate * 0.09f * Mathf.Min(effSpeed, 6f), -16f, 16f);

            float forwardLean = holdingFlashlight ? Mathf.Lerp(9f, 14f, runFactor) : Mathf.Lerp(12f, 21f, runFactor);
            float bounceAmp = Mathf.Lerp(0.036f, 0.068f, runFactor);
            float pelvisY = -0.042f - runFactor * 0.020f + springFlight * bounceAmp;

            BlendPelvis(
                new Vector3(hipRoll * 0.022f, pelvisY, 0f),
                pitchDeg: forwardLean * 0.62f,
                yawDeg: hipYaw * Mathf.Lerp(9f, 14f, runFactor),
                rollDeg: -hipRoll * 4.5f + bankDeg,
                damp: damp);

            // Athletic counter-rotating torso leaning cleanly into the sprint & turns
            BlendBone(spine, spineRest, forwardLean * 0.42f, -hipYaw * 8.5f, hipRoll * 3.0f + bankDeg * 0.45f, damp);
            BlendBone(spine1, spine1Rest, forwardLean * 0.28f, -hipYaw * 8.0f, hipRoll * 1.5f, damp);
            BlendBone(spine2, spine2Rest, forwardLean * 0.18f, -hipYaw * 6.5f, -hipRoll * 1.5f, damp);

            // Head counters forward torso lean so eyes look level straight down the path!
            float searchScanYaw = holdingFlashlight ? Mathf.Sin(t * 2.1f + phaseOffset) * 26f : Mathf.Clamp(smoothedTurnRate * 0.18f, -24f, 24f);
            BlendBone(neck, neckRest, -forwardLean * 0.55f, searchScanYaw * 0.35f + hipYaw * 5f, -bankDeg * 0.6f, damp);
            ApplyHeadLook(-forwardLean * 0.35f - springFlight * 2.5f, searchScanYaw * 0.65f, damp);

            // Athletic 90-degree pumping arms (or right hand holding & sweeping a flashlight beam through the woods!)
            float armDrive = Mathf.Cos(gaitPhase - 0.10f);
            float armArc = Mathf.Lerp(36f, 54f, runFactor);

            BlendBone(lClavicle, lClavRest, -5f, -armDrive * 8f, -4f - Mathf.Max(0f, -armDrive) * 4f, damp);
            BlendBone(lUpperArm, lUpperRest, armDrive * armArc - 6f, 10f + Mathf.Clamp01(-armDrive) * 8f, -10f, damp);
            BlendBone(lForearm, lForeRest, -72f - Mathf.Clamp01(-armDrive) * 28f, 8f, 0f, damp);
            BlendBone(lHand, lHandRest, -6f, 0f, -8f, damp);

            if (holdingFlashlight)
            {
                // Right arm holds flashlight steadily forward, sweeping across the misty trees while absorbing jog bounce!
                float sweep = Mathf.Sin(t * 1.95f + phaseOffset) * 24f;
                float bounceComp = -springFlight * 5f;
                BlendBone(rClavicle, rClavRest, -4f, -6f + sweep * 0.18f, 4f, damp);
                BlendBone(rUpperArm, rUpperRest, -54f + bounceComp + armDrive * 6f, -12f + sweep * 0.72f, 8f, damp);
                BlendBone(rForearm, rForeRest, -36f - bounceComp * 0.6f, sweep * 0.38f, 0f, damp);
                BlendBone(rHand, rHandRest, 6f, 0f, 4f, damp);
                BlendFingers(curlDeg: 58f, damp: damp); // Gripping flashlight tightly!
            }
            else
            {
                float wristPump = Mathf.Sin(gaitPhase - 0.35f) * 8f;
                BlendBone(rClavicle, rClavRest, -5f, -armDrive * 8f, 4f + Mathf.Max(0f, armDrive) * 4f, damp);
                BlendBone(rUpperArm, rUpperRest, -armDrive * armArc - 6f, -10f - Mathf.Clamp01(armDrive) * 8f, 10f, damp);
                BlendBone(rForearm, rForeRest, -72f - Mathf.Clamp01(armDrive) * 28f, -8f, 0f, damp);
                BlendBone(lHand, lHandRest, -6f + wristPump, 0f, -8f, damp);
                BlendBone(rHand, rHandRest, -6f - wristPump, 0f, 8f, damp);
                BlendArticulatedFingers(isLeft: true, indexDeg: 44f, pinkyDeg: 58f, spreadDeg: 0f, damp: damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 44f, pinkyDeg: 58f, spreadDeg: 0f, damp: damp);
            }

            BlendBone(lThigh, lThighRest, lThighP, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP, 2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, Mathf.Max(6f, lKneeP), 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, Mathf.Max(6f, rKneeP), 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, lAnkleP, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, rAnkleP, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, lToeP, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, rToeP, 0f, 0f, damp);
        }

        static void EvaluateHumanRunLeg(float phaseRad, float runFactor, out float thighDeg, out float kneeDeg, out float ankleDeg, out float toeDeg)
        {
            float u = Mathf.Repeat(phaseRad / (Mathf.PI * 2f), 1f);
            float maxFwd = Mathf.Lerp(-38f, -58f, runFactor); // High athletic knee drive
            float maxBack = Mathf.Lerp(26f, 36f, runFactor); // Full hip extension push-off
            float peakFold = Mathf.Lerp(74f, 104f, runFactor); // Deep heel-to-glute recovery fold!

            // Stance is shorter in running (~36% of cycle), swing + flight is ~64%
            if (u < 0.36f)
            {
                float s = u / 0.36f;
                thighDeg = Mathf.Lerp(maxFwd * 0.72f, maxBack, s);
                // Mid-stance knee absorbs impact (~34 deg) then extends explosively at toe-off (~16 deg)
                kneeDeg = u < 0.16f
                    ? Mathf.Lerp(22f, 38f, Mathf.SmoothStep(0f, 1f, u / 0.16f))
                    : Mathf.Lerp(38f, 14f, Mathf.SmoothStep(0f, 1f, (u - 0.16f) / 0.20f));
                ankleDeg = u < 0.18f
                    ? Mathf.Lerp(-8f, -12f, u / 0.18f)
                    : Mathf.Lerp(-12f, 28f, Mathf.SmoothStep(0f, 1f, (u - 0.18f) / 0.18f));
                toeDeg = (u > 0.22f) ? -32f * Mathf.Sin(((u - 0.22f) / 0.14f) * Mathf.PI) : 0f;
            }
            else if (u < 0.68f)
            {
                // Recovery fold: heel whips up toward hip while thigh snaps forward!
                float s = (u - 0.36f) / 0.32f;
                thighDeg = Mathf.Lerp(maxBack, maxFwd * 0.45f, Mathf.SmoothStep(0f, 1f, s));
                kneeDeg = Mathf.Lerp(14f, peakFold, Mathf.SmoothStep(0f, 1f, s));
                ankleDeg = Mathf.Lerp(28f, 10f, s);
                toeDeg = 0f;
            }
            else
            {
                // High knee drive forward -> downward paw-back toward ground strike!
                float s = (u - 0.68f) / 0.32f;
                thighDeg = s < 0.62f
                    ? Mathf.Lerp(maxFwd * 0.45f, maxFwd, Mathf.SmoothStep(0f, 1f, s / 0.62f))
                    : Mathf.Lerp(maxFwd, maxFwd * 0.72f, Mathf.SmoothStep(0f, 1f, (s - 0.62f) / 0.38f));
                kneeDeg = Mathf.Lerp(peakFold, 22f, Mathf.SmoothStep(0f, 1f, s));
                ankleDeg = Mathf.Lerp(10f, -8f, s);
                toeDeg = 0f;
            }
        }

        void ApplySearchIdleScan(float t, float damp)
        {
            float sweep = Mathf.Sin(t * 1.8f + phaseOffset) * 28f;
            float breath = Mathf.Sin(t * 3.2f);
            BlendPelvis(new Vector3(0f, -0.015f + breath * 0.005f, 0f), 6f, sweep * 0.25f, 0f, damp);
            BlendBone(spine, spineRest, 5f, sweep * 0.22f, 0f, damp);
            BlendBone(spine1, spine1Rest, 3f, sweep * 0.2f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2f, sweep * 0.18f, 0f, damp);
            BlendBone(neck, neckRest, -4f, sweep * 0.35f, 0f, damp);
            ApplyHeadLook(-3f, sweep * 0.55f, damp);
            BlendBone(lClavicle, lClavRest, 0f, 0f, 0f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -4f, 4f, damp);
            BlendBone(lUpperArm, lUpperRest, -12f, 8f, -6f, damp);
            BlendBone(lForearm, lForeRest, -26f, 0f, 0f, damp);
            BlendBone(rUpperArm, rUpperRest, -56f, -10f + sweep * 0.65f, 8f, damp);
            BlendBone(rForearm, rForeRest, -32f, sweep * 0.35f, 0f, damp);
            BlendBone(lHand, lHandRest, 0f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 6f, 0f, 0f, damp);
            BlendFingers(curlDeg: 54f, damp: damp);
            BlendBone(lThigh, lThighRest, -6f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, -4f, 4f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 10f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 8f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -4f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -4f, 0f, 0f, damp);
        }

        // =========================================================================
        // 4. REAL 4-PHASE ATHLETIC HUMAN JUMP (CROUCH -> TAKEOFF -> FLIGHT -> LAND)
        // =========================================================================
        void ApplyHumanJump(float u01, float damp)
        {
            float u = Mathf.Clamp01(u01);

            float crouchPre = u < 0.16f ? Mathf.Sin((u / 0.16f) * Mathf.PI) : 0f;
            float takeoff = (u >= 0.12f && u < 0.36f) ? Mathf.Sin(((u - 0.12f) / 0.24f) * Mathf.PI) : 0f;
            float air = (u >= 0.16f && u < 0.80f) ? Mathf.Sin(((u - 0.16f) / 0.64f) * Mathf.PI) : 0f;
            float land = Mathf.SmoothStep(0.74f, 1.0f, u);

            float pelvisY = -0.15f * crouchPre + 0.05f * takeoff + 0.04f * air - 0.18f * land;
            float torsoFwd = 18f * crouchPre + 8f * takeoff + 14f * air + 22f * land;

            BlendPelvis(new Vector3(0f, pelvisY, 0f), torsoFwd * 0.65f, 0f, 0f, damp);
            BlendBone(spine, spineRest, torsoFwd * 0.45f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, torsoFwd * 0.30f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, torsoFwd * 0.20f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -torsoFwd * 0.55f, 0f, 0f, damp);
            ApplyHeadLook(-8f + 10f * land, 0f, damp);

            // Arms load back during crouch, whip UP on takeoff, spread out for airborne balance, brace on landing!
            float armPitch = 28f * crouchPre - 82f * takeoff - 62f * air - 32f * land;
            float armSpread = 10f + 36f * air + 20f * land;
            BlendBone(lClavicle, lClavRest, 0f, 0f, -12f * (takeoff + air), damp);
            BlendBone(rClavicle, rClavRest, 0f, 0f, 12f * (takeoff + air), damp);
            BlendBone(lUpperArm, lUpperRest, armPitch, 22f * air, -armSpread, damp);
            BlendBone(rUpperArm, rUpperRest, armPitch, -22f * air, armSpread, damp);
            BlendBone(lForearm, lForeRest, -26f - 28f * air - 20f * land, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -26f - 28f * air - 20f * land, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, -10f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f, 0f, 0f, damp);
            BlendFingers(curlDeg: 34f, damp: damp);

            // Asymmetric running-leap legs (left leg drives forward to land, right trails back then both compress on impact!)
            float lThighP = -46f * crouchPre + 10f * takeoff - 54f * air - 48f * land;
            float rThighP = -46f * crouchPre + 12f * takeoff - 10f * air - 44f * land;
            float lKneeP = 64f * crouchPre + 8f * takeoff + 68f * air + 76f * land;
            float rKneeP = 64f * crouchPre + 8f * takeoff + 52f * air + 74f * land;

            BlendBone(lThigh, lThighRest, lThighP, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, Mathf.Max(6f, lKneeP), 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, Mathf.Max(6f, rKneeP), 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 24f * takeoff + 14f * air - 18f * land, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 24f * takeoff + 20f * air - 18f * land, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, -20f * takeoff, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, -20f * takeoff, 0f, 0f, damp);
        }

        // =========================================================================
        // 5. AUTHENTIC CAMBODIAN ROMVONG DANCE (SYNCED TO BASS BEAT + KBACH HANDS)
        // =========================================================================
    }
}
