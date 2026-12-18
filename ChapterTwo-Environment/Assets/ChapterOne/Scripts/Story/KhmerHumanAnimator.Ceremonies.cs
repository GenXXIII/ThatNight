using UnityEngine;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Resident Evil-grade conversational hand/finger body language + all 9 authentic
    /// Cambodian wedding ceremony postures for KhmerHumanAnimator.
    /// </summary>
    public sealed partial class KhmerHumanAnimator
    {
        float smoothedAudioPulse;
        float listenerNodWeight;

        /// <summary>
        /// Automatic live-speech human hand, wrist, finger, and torso gesture overlay + active listener head nods:
        /// - Whenever ANY character speaks a dialogue line (unless hands are occupied carrying props, sprinting,
        ///   or locked in sacred Sampeah), their arms, wrists, and individual fingers animate naturally in sync
        ///   with voice syllable energy, formant brightness, and emotional subtext.
        /// - Nearby attentive listeners automatically give subtle human acknowledgment nods.
        /// </summary>
        void ApplyLiveSpeechHandAndListenerOverlay(float t, float dt, float damp)
        {
            var narr = ChapterOneNarrative.Instance;
            bool speakingNow = IsCurrentlySpeaking();

            // Modes where hands are strictly occupied with ritual props, prayer palms, or athletic sprinting
            bool handsOccupied = mode == KhmerAnimMode.CarryTrayWalk
                              || mode == KhmerAnimMode.HoldPkaWalk
                              || mode == KhmerAnimMode.BrideCarryPhanWalk
                              || mode == KhmerAnimMode.WalkSompeah
                              || mode == KhmerAnimMode.SampeahBow
                              || mode == KhmerAnimMode.KneelSampeah
                              || mode == KhmerAnimMode.SeatedSampeahGreet
                              || mode == KhmerAnimMode.SampeahPhtimKrab
                              || mode == KhmerAnimMode.KneelIncensePray
                              || mode == KhmerAnimMode.MonkSeatedChant
                              || mode == KhmerAnimMode.MonkSprinkleHolyWater
                              || mode == KhmerAnimMode.KneelPestlePoundLak
                              || mode == KhmerAnimMode.PopilPass
                              || mode == KhmerAnimMode.PopilWaveSmoke
                              || mode == KhmerAnimMode.WristTieBless
                              || mode == KhmerAnimMode.ChongDaiReceive
                              || mode == KhmerAnimMode.GaatSahCut
                              || mode == KhmerAnimMode.SprintRun
                              || mode == KhmerAnimMode.PanickedChaseReach
                              || mode == KhmerAnimMode.RunStairsDown
                              || mode == KhmerAnimMode.TranceWalkAndBolt
                              || mode == KhmerAnimMode.SearchFlashlight
                              || mode == KhmerAnimMode.BedShockWake
                              || mode == KhmerAnimMode.HoldNokiaPhone
                              || mode == KhmerAnimMode.MirrorAdjustSbai
                              || mode == KhmerAnimMode.ForestCollapseGrief
                              || propLeftGrip != null || propRightGrip != null
                              || holdLeftHandTarget != null || holdRightHandTarget != null
                              || holdLeftHandWorldPos.HasValue || holdRightHandWorldPos.HasValue;

            float voiceAmp = (speakingNow && narr != null && narr.IsVoiceAudioPlaying)
                ? Mathf.Clamp01(narr.CurrentVoiceAmplitude * 3.8f)
                : (speakingNow ? (0.45f + 0.35f * Mathf.Abs(Mathf.Sin(t * 5.2f + phaseOffset))) : 0f);
            float voiceBright = (speakingNow && narr != null && narr.IsVoiceAudioPlaying)
                ? narr.CurrentVoiceBrightness
                : 0.45f;

            smoothedAudioPulse = Mathf.Lerp(smoothedAudioPulse, voiceAmp, 1f - Mathf.Exp(-14f * dt));
            float talkW = GetSpeechGestureWeight();

            // 1. Active Listener Empathetic Nods when someone else is speaking in the scene
            bool someoneElseSpeaking = !speakingNow && narr != null && narr.IsDialogueActive
                                    && emotion != KhmerEmotion.Entranced
                                    && (lookTarget != null || lookWorldPos.HasValue);
            listenerNodWeight = Mathf.Lerp(listenerNodWeight, someoneElseSpeaking ? 1f : 0f, 1f - Mathf.Exp(-4f * dt));
            if (listenerNodWeight > 0.03f && head && neck)
            {
                float nodWave = Mathf.Sin(t * 2.35f + phaseOffset * 2.7f) * Mathf.Max(0f, Mathf.Sin(t * 0.62f + phaseOffset));
                float nodDeg = nodWave * 3.2f * listenerNodWeight;
                Quaternion headNod = Quaternion.AngleAxis(nodDeg, transform.right);
                head.rotation = headNod * head.rotation;
            }

            if (talkW < 0.03f || handsOccupied)
                return;

            // Reduce overlay scale slightly if already in SeatedConverse / StandingConverse so gestures enrich rather than double up
            bool alreadyConverseMode = mode == KhmerAnimMode.SeatedConverse || mode == KhmerAnimMode.StandingConverse;
            float scale = talkW * (alreadyConverseMode ? 0.52f : 0.92f);

            // Phrase-level gesture selector: cycles smoothly between open-palm explanation, chest sincerity, and asymmetric emphasis
            float phraseCycle = t * 0.42f + phaseOffset * 1.9f;
            float beatFast = Mathf.Sin(t * 3.6f + phaseOffset);
            float beatMed = Mathf.Sin(t * 2.05f + phaseOffset * 1.4f);
            float syllableLift = smoothedAudioPulse * (0.65f + 0.35f * voiceBright);

            bool heartfelt = emotion == KhmerEmotion.Worried || emotion == KhmerEmotion.Uneasy
                          || emotion == KhmerEmotion.Reverent
                          || Mathf.Sin(phraseCycle * Mathf.PI) > 0.62f;

            // Subtle upper-torso & head speech emphasis synced to live voice amplitude!
            if (spine2 && head)
            {
                float chestPitch = (1.6f + syllableLift * 2.8f) * scale;
                float chestYaw = beatMed * 2.8f * scale;
                Quaternion torsoDelta = Quaternion.AngleAxis(chestYaw, transform.up)
                                      * Quaternion.AngleAxis(chestPitch, transform.right);
                spine2.rotation = torsoDelta * spine2.rotation;

                Quaternion headBeat = Quaternion.AngleAxis((syllableLift * 3.4f + beatFast * 1.4f) * scale, transform.right)
                                    * Quaternion.AngleAxis(beatMed * 2.2f * scale, transform.forward);
                head.rotation = headBeat * head.rotation;
            }

            if (!lUpperArm || !rUpperArm || !lForearm || !rForearm || !lHand || !rHand)
                return;

            // Arm placement belongs to the base pose. Adding rotation every frame
            // accumulates against its damped recovery and pushes both hands upward.

            // Articulated human finger phrasing: open expressive spread on bright stressed syllables, soft natural curve on pauses!
            float openFactor = Mathf.Clamp01(syllableLift * 1.15f);
            float rIndex = Mathf.Lerp(18f, 3f, openFactor);
            float rPinky = Mathf.Lerp(32f, 14f, openFactor);
            float lIndex = heartfelt ? 12f : Mathf.Lerp(20f, 7f, openFactor);
            float lPinky = heartfelt ? 22f : Mathf.Lerp(34f, 18f, openFactor);
            float spread = Mathf.Lerp(1.0f, 4.5f, openFactor) * scale;

            BlendArticulatedFingers(isLeft: true, indexDeg: lIndex, pinkyDeg: lPinky, spreadDeg: spread * 0.7f, damp: Mathf.Max(damp, 0.45f));
            BlendArticulatedFingers(isLeft: false, indexDeg: rIndex, pinkyDeg: rPinky, spreadDeg: spread, damp: Mathf.Max(damp, 0.45f));
        }

        /// <summary>
        /// Graduated 4-finger + 3-joint thumb curl &amp; splay so hands look organically human in close-ups
        /// (index finger leads more open, middle/ring/pinky cascade into a soft anatomical arc).
        /// </summary>
        void BlendArticulatedFingers(bool isLeft, float indexDeg, float pinkyDeg, float spreadDeg, float damp)
        {
            var fingers = isLeft ? lFingers : rFingers;
            var rests = isLeft ? lFingerRests : rFingerRests;
            var thumbs = isLeft ? lThumbJoints : rThumbJoints;
            var tRests = isLeft ? lThumbRests : rThumbRests;
            if (fingers == null || rests == null) return;

            float sideSign = isLeft ? 1f : -1f;
            for (int i = 0; i < fingers.Length; i++)
            {
                if (!fingers[i]) continue;
                int fingerIdx = i % 4;   // 0 = index .. 3 = pinky
                int jointRow = i / 4;    // 0 = knuckle, 1 = mid, 2 = tip
                float u = fingerIdx / 3f;
                float baseCurl = Mathf.Lerp(indexDeg, pinkyDeg, u);
                float rowWeight = jointRow == 0 ? 0.92f : (jointRow == 1 ? 1.05f : 0.78f);
                float splay = jointRow == 0 ? (fingerIdx - 1.35f) * spreadDeg * sideSign : 0f;
                Quaternion target = rests[i] * Quaternion.Euler(0f, splay, -baseCurl * rowWeight);
                fingers[i].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(fingers[i].localRotation, target, damp);
            }

            if (thumbs != null && tRests != null)
            {
                float thumbCurl = Mathf.Clamp((indexDeg * 0.6f + pinkyDeg * 0.25f) * 0.52f, -10f, 28f);
                for (int j = 0; j < thumbs.Length; j++)
                {
                    if (!thumbs[j]) continue;
                    float jScale = j == 0 ? 1.0f : (j == 1 ? 0.72f : 0.50f);
                    Quaternion target = tRests[j] * Quaternion.Euler(0f, spreadDeg * 0.4f * sideSign, -thumbCurl * jScale);
                    thumbs[j].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(thumbs[j].localRotation, target, damp);
                }
            }
        }

        // =========================================================================
        // NEW AUTHENTIC KHMER CEREMONY MODES (ALL 9 MORNING & AFTERNOON RITUALS)
        // =========================================================================

        /// <summary>
        /// Event 2 (ពិធីរាប់ផ្លែឈើ): Seated elder / Achar inspecting and counting the wedding fruit trays
        /// with warm pointing hand sweeps and approving nods.
        /// </summary>
        void ApplyElderInspectCountTrays(float t, float damp)
        {
            float countSweep = Mathf.Sin(t * 1.35f + phaseOffset);
            float pointBeat = Mathf.Abs(Mathf.Sin(t * 2.70f + phaseOffset));
            float breath = Mathf.Sin(t * 1.50f * personalCadence);

            BlendPelvis(new Vector3(countSweep * 0.015f, -0.30f + breath * 0.004f, 0.03f), 6.5f + pointBeat * 2.0f, countSweep * 7.5f, 0f, damp);
            BlendBone(spine, spineRest, 5.5f + breath * 0.6f, countSweep * 6.0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4.0f, countSweep * 4.0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 6.0f + pointBeat * 3.5f, countSweep * 8.0f, 0f, damp);
            ApplyHeadLook(8.5f + pointBeat * 3.5f, countSweep * 12f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -7f, 4f, damp);

            // Left hand rests warmly over knee/thigh; right hand extends forward counting across the fruit trays!
            BlendBone(lUpperArm, lUpperRest, -22f + breath, 14f, -6f, damp);
            BlendBone(lForearm, lForeRest, -54f, 18f, 0f, damp);
            BlendBone(lHand, lHandRest, 8f, 0f, -6f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 16f, pinkyDeg: 28f, spreadDeg: 1.5f, damp: damp);

            BlendBone(rUpperArm, rUpperRest, -44f - pointBeat * 10f, -8f + countSweep * 18f, 10f, damp);
            BlendBone(rForearm, rForeRest, -38f + pointBeat * 12f, -6f + countSweep * 8f, 0f, damp);
            BlendBone(rHand, rHandRest, -8f - pointBeat * 10f, 0f, 10f, damp);
            // Index finger extended gracefully to count each tray while outer fingers curve softly!
            BlendArticulatedFingers(isLeft: false, indexDeg: 3f, pinkyDeg: 36f, spreadDeg: 2.5f, damp: damp);

            ApplySeatedLegs(damp);
        }

        /// <summary>
        /// Event 2 (ពិធីបំពាក់ចិញ្ចៀន, Photo 7): Couple seated on ornate golden thrones turning warmly toward
        /// each other to slip wedding rings onto the left ring finger, then smiling proudly toward family.
        /// </summary>
        void ApplySeatedRingExchange(float t, float damp)
        {
            // Smooth 8-second cycle: 0..0.62 = intimate ring placement toward partner; 0.62..1.0 = proud warm smile forward showing ring!
            float cyc = Mathf.Repeat(t * 0.14f, 1f);
            float showPose = Mathf.SmoothStep(0.58f, 0.76f, cyc) * (1f - Mathf.SmoothStep(0.90f, 1.0f, cyc));
            float breath = Mathf.Sin(t * 1.55f * personalCadence);
            float gentlePulse = Mathf.Sin(t * 2.1f);

            // Groom sits on left (+yaw turns right toward Bride); Bride sits on right (-yaw turns left toward Groom)
            float turnSign = isMale ? 1f : -1f;
            float turnYaw = Mathf.Lerp(16f * turnSign, 4f * turnSign, showPose);

            BlendPelvis(new Vector3(turnSign * 0.018f * (1f - showPose), -0.30f + breath * 0.004f, 0.025f), 4.5f * (1f - showPose) + 1.5f, turnYaw * 0.45f, 0f, damp);
            BlendBone(spine, spineRest, 4.0f * (1f - showPose) + 1.2f, turnYaw * 0.55f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.5f, turnYaw * 0.45f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.5f, turnYaw * 0.35f, 0f, damp);
            BlendBone(neck, neckRest, Mathf.Lerp(6.5f, -1.5f, showPose), turnYaw * 0.55f, -turnSign * 2.5f, damp);
            ApplyHeadLook(Mathf.Lerp(7.5f, -1.5f, showPose), turnYaw * 0.75f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 3f, damp);

            if (showPose > 0.5f)
            {
                // Photo 7 pose: left hand raised gracefully near chest displaying the gleaming wedding ring!
                BlendBone(lUpperArm, lUpperRest, -46f + breath * 1.5f, 22f, -10f, damp);
                BlendBone(lForearm, lForeRest, -88f, 18f, 0f, damp);
                BlendBone(lHand, lHandRest, -12f, 0f, 16f, damp);
                BlendArticulatedFingers(isLeft: true, indexDeg: 2f, pinkyDeg: 8f, spreadDeg: 3.5f, damp: damp);

                BlendBone(rUpperArm, rUpperRest, -24f, -14f, 6f, damp);
                BlendBone(rForearm, rForeRest, -58f, -18f, 0f, damp);
                BlendBone(rHand, rHandRest, 6f, 0f, 6f, damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 14f, pinkyDeg: 24f, spreadDeg: 1.5f, damp: damp);
            }
            else
            {
                // Intimate ring exchange: extending hands gently toward the shared centerline between the two thrones!
                BlendBone(lUpperArm, lUpperRest, -38f, isMale ? -8f : 22f, -8f, damp);
                BlendBone(lForearm, lForeRest, -56f, 12f, 0f, damp);
                BlendBone(lHand, lHandRest, 4f, 0f, -8f, damp);
                BlendArticulatedFingers(isLeft: true, indexDeg: 6f, pinkyDeg: 14f, spreadDeg: 2.0f, damp: damp);

                BlendBone(rUpperArm, rUpperRest, -42f + gentlePulse * 2.5f, isMale ? -22f : 8f, 8f, damp);
                BlendBone(rForearm, rForeRest, -62f - gentlePulse * 3.5f, -12f, 0f, damp);
                BlendBone(rHand, rHandRest, -4f, 0f, 8f, damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 22f, pinkyDeg: 38f, spreadDeg: 1.0f, damp: damp);
            }

            ApplySeatedLegs(damp);
        }

        /// <summary>
        /// Event 3 (ពិធីសែនដូនតា): Kneeling reverently before the ancestral shrine holding glowing incense sticks
        /// between pressed Sampeah palms raised to brow/forehead height with a slow 3-bow prayer rhythm.
        /// </summary>
        void ApplyKneelIncensePray(float t, float damp)
        {
            float bow = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.05f), 1.4f);
            float breath = Mathf.Sin(t * 1.20f * personalCadence);

            BlendPelvis(new Vector3(0f, -0.44f + breath * 0.003f, 0.02f), 3.0f + bow * 7.5f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 3.5f + bow * 7.0f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.5f + bow * 5.0f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f + bow * 3.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 5.0f + bow * 8.5f, 0f, 0f, damp);
            ApplyHeadLook(6.0f + bow * 9.0f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 4f, damp);

            // Ancestral Sampeah Ti 3/4: palms pressed higher near chin/brow holding lit incense sticks!
            ApplyAuthenticSompeahArms(chestLift: 0.135f + bow * 0.025f, forwardReach: 0.245f, damp: Mathf.Max(damp, 0.85f));
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Cross-legged Theravada Buddhist monk sitting posture (ពត់ភ្នែន — knees splayed wide onto cushion, shins folded inward).
        /// </summary>
        void ApplyCrossLeggedMonkLegs(float damp)
        {
            BlendBone(lThigh, lThighRest, -68f, -42f, 24f, damp);
            BlendBone(rThigh, rThighRest, -68f, 42f, -24f, damp);
            BlendBone(lCalf, lCalfRest, 112f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 112f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 12f, 18f, 0f, damp);
            BlendBone(rFoot, rFootRest, 12f, -18f, 0f, damp);
        }

        /// <summary>
        /// Event 4 (ពិធីសូត្រមន្ត, Photo 2): Saffron-robed Buddhist Monk seated cross-legged on the raised dais,
        /// palms pressed in serene chest-level Sampeah while chanting Pali blessings.
        /// </summary>
        void ApplyMonkSeatedChant(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.15f * personalCadence + phaseOffset);
            float sway = Mathf.Sin(t * 0.55f + phaseOffset) * 1.2f;

            BlendPelvis(new Vector3(0f, -0.49f + breath * 0.003f, 0f), 1.0f, sway * 0.4f, 0f, damp);
            BlendBone(spine, spineRest, 1.0f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 0.8f + breath * 0.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.6f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 3.5f + breath * 0.8f, sway * 0.6f, 0f, damp);
            ApplyHeadLook(4.5f + breath * 0.8f, sway, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);

            ApplyAuthenticSompeahArms(chestLift: 0.045f + breath * 0.006f, forwardReach: 0.242f, damp: Mathf.Max(damp, 0.82f));
            ApplyCrossLeggedMonkLegs(damp);
        }

        /// <summary>
        /// Event 4 (ប្រោះទឹកមន្ត, Photo 2): Head Buddhist Monk seated cross-legged, dipping the lotus-bud whisk
        /// into the silver holy-water bowl on his left and flicking sacred water blessings over the bowing couple!
        /// </summary>
        void ApplyMonkSprinkleHolyWater(float t, float damp)
        {
            // 1.75s cycle: 0..0.38 = dip whisk into silver Phtil bowl near left knee; 0.38..0.82 = arc up & flick blessing forward!
            float cyc = Mathf.Repeat(t * 0.58f, 1f);
            float dip = cyc < 0.38f ? Mathf.Sin((cyc / 0.38f) * Mathf.PI) : 0f;
            float sprinkle = cyc >= 0.35f ? Mathf.Sin(((cyc - 0.35f) / 0.65f) * Mathf.PI) : 0f;
            float flickSnap = cyc >= 0.52f && cyc <= 0.86f ? Mathf.Sin(((cyc - 0.52f) / 0.34f) * Mathf.PI) : 0f;
            float sweepYaw = Mathf.Sin(t * 0.85f) * 10f;

            BlendPelvis(new Vector3(0f, -0.49f, 0f), 2.5f + sprinkle * 3.0f, sweepYaw * 0.35f, 0f, damp);
            BlendBone(spine, spineRest, 2.0f + sprinkle * 2.5f, sweepYaw * 0.45f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.5f, sweepYaw * 0.35f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.2f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 4.5f - sprinkle * 2.0f, sweepYaw * 0.55f, 0f, damp);
            ApplyHeadLook(5.5f - sprinkle * 2.5f, sweepYaw * 0.85f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -5f - sprinkle * 4f, -6f, 4f + sprinkle * 4f, damp);

            // Left hand steadies the rim of the silver holy-water bowl near left front lap
            BlendBone(lUpperArm, lUpperRest, -28f, 18f, -8f, damp);
            BlendBone(lForearm, lForeRest, -56f, 18f, 0f, damp);
            BlendBone(lHand, lHandRest, 8f, 0f, -8f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 24f, pinkyDeg: 34f, spreadDeg: 1f, damp: damp);

            // Right hand dips inward-downward into the bowl -> lifts & snaps wrist forward to sprinkle droplets!
            float rPitch = -32f - dip * 6f - sprinkle * 36f;
            float rYaw = -10f + dip * 24f + sweepYaw * 0.8f;
            float rFore = -62f - dip * 12f + sprinkle * 28f;
            float rWrist = 6f + dip * 14f - sprinkle * 18f + flickSnap * 26f;

            BlendBone(rUpperArm, rUpperRest, rPitch, rYaw, 8f + sprinkle * 6f, damp);
            BlendBone(rForearm, rForeRest, rFore, -10f, 0f, damp);
            BlendBone(rHand, rHandRest, rWrist, 0f, 6f, damp);
            BlendArticulatedFingers(isLeft: false, indexDeg: 46f, pinkyDeg: 56f, spreadDeg: 0f, damp: damp);

            ApplyCrossLeggedMonkLegs(damp);
        }

        /// <summary>
        /// Event 6 (ពិធីបុកល័ក្ដ): Kneeling behind the wooden lac mortar, gripping the long vertical wooden pestle
        /// and pounding auspicious red lac in a graceful ceremonial rhythm.
        /// </summary>
        void ApplyKneelPestlePoundLak(float t, float damp)
        {
            float cyc = Mathf.Repeat(t * 0.92f + phaseOffset, 1f);
            // Smooth lift (0..0.55) -> crisp auspicious downward pound stroke (0.55..0.82) -> settle (0.82..1.0)
            float lift = cyc < 0.55f ? Mathf.Sin((cyc / 0.55f) * Mathf.PI * 0.5f)
                       : (cyc < 0.82f ? Mathf.Cos(((cyc - 0.55f) / 0.27f) * Mathf.PI * 0.5f) : 0f);
            float strike = (cyc >= 0.55f && cyc < 0.88f) ? Mathf.Sin(((cyc - 0.55f) / 0.33f) * Mathf.PI) : 0f;

            BlendPelvis(new Vector3(0f, -0.44f - strike * 0.012f, 0.02f), 5.0f + strike * 4.5f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 4.5f + strike * 4.0f - lift * 2.0f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 3.0f + strike * 2.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 7.0f + strike * 3.0f, 0f, 0f, damp);
            ApplyHeadLook(9.0f + strike * 3.0f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -3f - lift * 3f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f, 4f + lift * 4f, damp);

            // Right hand grips upper shaft of vertical pestle, left hand guides lower shaft right above mortar!
            BlendBone(rUpperArm, rUpperRest, -48f - lift * 24f + strike * 10f, -18f, 8f, damp);
            BlendBone(rForearm, rForeRest, -74f + strike * 18f, -18f, 0f, damp);
            BlendBone(rHand, rHandRest, 6f, 0f, 14f, damp);

            BlendBone(lUpperArm, lUpperRest, -38f - lift * 18f + strike * 8f, 18f, -8f, damp);
            BlendBone(lForearm, lForeRest, -68f + strike * 16f, 18f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f, -14f, damp);

            BlendArticulatedFingers(isLeft: true, indexDeg: 52f, pinkyDeg: 62f, spreadDeg: 0f, damp: damp);
            BlendArticulatedFingers(isLeft: false, indexDeg: 54f, pinkyDeg: 64f, spreadDeg: 0f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Event 7 (ពិធីសំពះផ្ទឹម, Photo 4): Authentic Cambodian Krab Phtim prostration bow onto the twin
        /// crimson-and-gold bolster pillows before parents &amp; elders, rising gracefully back to lotus Sampeah!
        /// </summary>
        void ApplySampeahPhtimKrab(float t, float damp)
        {
            // Reverent slow 5.5s cycle: upright Sampeah -> deep graceful bow toward bolster pillow -> rise!
            float bow = Mathf.SmoothStep(0.08f, 0.92f, 0.5f + 0.5f * Mathf.Sin(t * 1.12f - 0.6f));
            float breath = Mathf.Sin(t * 1.35f * personalCadence);

            BlendPelvis(new Vector3(0f, -0.48f - bow * 0.035f, bow * 0.05f), 5.0f + bow * 16.0f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 4.5f + bow * 14.0f + breath * 0.4f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 3.0f + bow * 10.0f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f + bow * 6.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 5.0f + bow * 8.0f, 0f, 0f, damp);
            ApplyHeadLook(6.0f + bow * 9.0f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 3f, damp);

            // Hands stay pressed in sacred lotus Sampeah, gliding forward over the crimson bolster pillow as they bow!
            ApplyAuthenticSompeahArms(
                chestLift: Mathf.Lerp(0.055f, -0.025f, bow),
                forwardReach: Mathf.Lerp(0.248f, 0.315f, bow),
                damp: Mathf.Max(damp, 0.88f));
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Event 8 (ពិធីបង្វិលពពិល, Photo 3): Seated circle elder cradling the lit brass Popil leaf-candle
        /// upright in the left hand while the right open palm sweeps sacred smoke inward toward the couple!
        /// </summary>
        void ApplyPopilWaveSmoke(float t, float damp)
        {
            float sweep = Mathf.Sin(t * 2.35f + phaseOffset);
            float inward = Mathf.Clamp01(sweep); // Positive stroke = sweeping warm candle smoke inward toward couple!
            float breath = Mathf.Sin(t * 1.45f * personalCadence);

            BlendPelvis(new Vector3(0f, -0.44f + breath * 0.003f, 0.02f), 5.5f + inward * 2.0f, sweep * 4.5f, 0f, damp);
            BlendBone(spine, spineRest, 5.0f + breath * 0.5f, sweep * 4.0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 3.5f, sweep * 2.5f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 4.5f + inward * 2.5f, sweep * 4.0f, 0f, damp);
            ApplyHeadLook(6.0f + inward * 2.5f, sweep * 5.5f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f, 4f + inward * 3f, damp);

            // Left hand holds brass Popil handle steady in front of chest
            BlendBone(lUpperArm, lUpperRest, -42f, 22f, -8f, damp);
            BlendBone(lForearm, lForeRest, -68f, 18f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f, -6f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 48f, pinkyDeg: 58f, spreadDeg: 0f, damp: damp);

            // Right open palm sweeps gracefully over the candle flame inward toward the couple in the center!
            BlendBone(rUpperArm, rUpperRest, -48f - inward * 14f, -24f + sweep * 20f, 10f, damp);
            BlendBone(rForearm, rForeRest, -62f + inward * 18f, -12f + sweep * 14f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f + sweep * 22f, 0f, 14f, damp);
            BlendArticulatedFingers(isLeft: false, indexDeg: 2f, pinkyDeg: 10f, spreadDeg: 3.5f, damp: damp);

            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Event 9 (តោងស្បៃចូលបន្ទប់មង្គល, Photo 6): Bride leading her Groom into the Bridal Chamber with regal
        /// dignified Khmer walk while both hands cradle the golden Phan Phka Sla pedestal vessel at waist/chest height.
        /// </summary>
        void ApplyBrideCarryPhanWalk(float t, float dt, float damp)
        {
            ApplyHumanWalk(t, dt, damp, carryingTray: false, holdingPka: true);
            if (!propLeftGrip || !propRightGrip)
            {
                float breath = Mathf.Sin(t * 1.55f * personalCadence);
                BlendBone(lClavicle, lClavRest, -3f, 5f, -2f, damp);
                BlendBone(rClavicle, rClavRest, -3f, -5f, 2f, damp);
                BlendBone(lUpperArm, lUpperRest, -32f + breath * 1.2f, 18f, -6f, damp);
                BlendBone(rUpperArm, rUpperRest, -32f + breath * 1.2f, -18f, 6f, damp);
                BlendBone(lForearm, lForeRest, -74f, 22f, 0f, damp);
                BlendBone(rForearm, rForeRest, -74f, -22f, 0f, damp);
                BlendBone(lHand, lHandRest, 10f, 0f, -12f, damp);
                BlendBone(rHand, rHandRest, 10f, 0f, 12f, damp);
                BlendArticulatedFingers(isLeft: true, indexDeg: 22f, pinkyDeg: 34f, spreadDeg: 1.5f, damp: damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 22f, pinkyDeg: 34f, spreadDeg: 1.5f, damp: damp);
            }
        }

        // =========================================================================
        // REMASTERED OPENING ACTING POSES (WAKE-UP SHOCK, NOKIA CALL, MIRROR, GRIEF)
        // =========================================================================

        /// <summary>
        /// Act 0 Wake-Up Shock on Bridal Bed: sitting bolted upright with rapid panting heave,
        /// right hand clutching chest over racing heart, left hand braced on mattress, frantic glances!
        /// </summary>
        void ApplyBedShockWake(float t, float damp)
        {
            float pant = Mathf.Sin(t * 5.8f + phaseOffset);
            float glance = Mathf.Sin(t * 1.15f + phaseOffset) * 14f;

            BlendPelvis(new Vector3(0f, -0.31f + pant * 0.005f, 0.04f), 8.0f + pant * 1.6f, glance * 0.22f, 0f, damp);
            BlendBone(spine, spineRest, 6.5f + pant * 2.0f, glance * 0.25f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4.5f + pant * 1.6f, glance * 0.18f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3.0f + pant * 1.4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -2.5f + pant * 1.8f, glance * 0.45f, Mathf.Sin(t * 1.8f) * 2.5f, damp);
            ApplyHeadLook(-3.0f + pant * 1.8f, glance * 0.60f, damp);

            BlendBone(lClavicle, lClavRest, -4f - pant * 1.4f, 5f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -5f - pant * 1.6f, -7f, 4f, damp);

            // Left arm braced gently downward onto bed mattress to steady herself sitting upright
            BlendBone(lUpperArm, lUpperRest, 8f, 18f, -18f, damp);
            BlendBone(lForearm, lForeRest, -22f, 10f, 0f, damp);
            BlendBone(lHand, lHandRest, -28f, 0f, -6f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 10f, pinkyDeg: 18f, spreadDeg: 3f, damp: damp);

            // Right hand pressed naturally over sternum/heart (using smooth 2-bone Arm IK so hand NEVER floats up by ear!)
            if (rUpperArm && rForearm && rHand && spine2)
            {
                Vector3 fwd = transform.forward;
                Vector3 up = transform.up;
                Vector3 right = transform.right;
                Vector3 heartTgt = spine2.position + fwd * (0.145f + pant * 0.006f) + up * 0.035f + right * 0.015f;
                Vector3 rElbow = rUpperArm.position - up * 0.25f + right * 0.14f - fwd * 0.04f;
                Vector3 palmIn = (-fwd * 0.85f - right * 0.45f).normalized;
                Vector3 fingIn = (-right * 0.78f + up * 0.56f + fwd * 0.22f).normalized;
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, heartTgt - fingIn * 0.042f, rElbow, palmIn, fingIn, Mathf.Max(damp, 0.75f));
                BlendArticulatedFingers(isLeft: false, indexDeg: 12f, pinkyDeg: 22f, spreadDeg: 1.8f, damp: damp);
            }
            else
            {
                BlendBone(rUpperArm, rUpperRest, -34f + pant * 2f, -26f, 10f, damp);
                BlendBone(rForearm, rForeRest, -84f + pant * 2f, -20f, 0f, damp);
                BlendBone(rHand, rHandRest, 10f, 0f, 10f, damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 14f, pinkyDeg: 24f, spreadDeg: 1.5f, damp: damp);
            }

            // Legs seated/drawn slightly forward on bed coverlet
            BlendBone(lThigh, lThighRest, -74f, -10f, 0f, damp);
            BlendBone(rThigh, rThighRest, -76f,  10f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 62f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 66f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 12f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 14f, 0f, 0f, damp);
        }

        /// <summary>
        /// Act 0 Answering Brother's Call on 2006 Nokia phone: 2-bone Arm IK places right hand &amp; Nokia cleanly
        /// beside Bopha's right ear/cheek while her left arm rests gently across her waist!
        /// </summary>
        void ApplyHoldNokiaPhone(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.45f * personalCadence);
            float sway = Mathf.Sin(t * 0.55f + phaseOffset) * 0.011f;
            float speak = GetSpeechGestureWeight();
            float nod = Mathf.Sin(t * 1.65f + phaseOffset) * Mathf.Lerp(2.4f, 1.2f, speak);

            BlendPelvis(new Vector3(sway, breath * 0.003f, 0f), 1.2f, sway * 90f, -sway * 40f, damp);
            BlendBone(spine, spineRest, 1.5f + breath * 0.5f, -sway * 50f, sway * 28f, damp);
            BlendBone(spine1, spine1Rest, 1.0f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.7f + breath * 0.4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 1.5f + nod * 0.5f, 3f, 4.5f + Mathf.Sin(t * 0.8f) * 1.8f, damp);
            ApplyHeadLook(2.0f + nod, 4f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -6f, -8f, 6f, damp);

            // Left arm resting relaxed near waist
            BlendBone(lUpperArm, lUpperRest, -16f + breath, 12f, -8f, damp);
            BlendBone(lForearm, lForeRest, -46f, 14f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -6f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 18f, pinkyDeg: 28f, spreadDeg: 1.2f, damp: damp);

            // Right hand raised naturally via 2-bone IK pressing the 2006 Nokia cleanly beside her right ear/cheek (100% clear of right eye!)
            if (rUpperArm && rForearm && rHand && head)
            {
                Vector3 fwd = transform.forward;
                Vector3 up = transform.up;
                Vector3 right = transform.right;
                Vector3 earTarget = head.position + right * 0.155f + up * 0.012f + fwd * 0.010f + up * (breath * 0.004f);
                Vector3 rElbow = rUpperArm.position - up * 0.25f + right * 0.22f + fwd * 0.06f;
                Vector3 palmToCheek = (-right * 0.94f - fwd * 0.34f).normalized;
                Vector3 fingUpEar   = (up * 0.94f - fwd * 0.22f - right * 0.15f).normalized;
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, earTarget - fingUpEar * 0.038f, rElbow, palmToCheek, fingUpEar, Mathf.Max(damp, 0.82f));
                BlendArticulatedFingers(isLeft: false, indexDeg: 46f, pinkyDeg: 56f, spreadDeg: 0.5f, damp: damp);
            }
            else
            {
                BlendBone(rUpperArm, rUpperRest, -68f + breath * 1.2f, -6f, 16f, damp);
                BlendBone(rForearm, rForeRest, -118f, -6f, -4f, damp);
                BlendBone(rHand, rHandRest, 10f, 0f, 14f, damp);
                BlendArticulatedFingers(isLeft: false, indexDeg: 44f, pinkyDeg: 54f, spreadDeg: 0f, damp: damp);
            }

            BlendBone(lThigh, lThighRest, -1.5f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.0f,  2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 3f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 2.5f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        /// <summary>
        /// Act 0 Mother standing lovingly beside seated Bopha at the dressing mirror,
        /// gently smoothing her daughter's golden Sbai shoulder and adjusting her heirloom jewelry!
        /// </summary>
        void ApplyMirrorAdjustSbai(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.50f * personalCadence);
            float smooth = Mathf.Sin(t * 1.95f + phaseOffset);

            BlendPelvis(new Vector3(0f, -0.02f + breath * 0.004f, 0.03f), 7.5f, -4f, 0f, damp);
            BlendBone(spine, spineRest, 6.5f + breath * 0.6f, -3f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4.5f, -2f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 7.5f + smooth * 1.8f, 4f, -3.5f, damp);
            ApplyHeadLook(9.0f + smooth * 2.0f, 6f, damp);

            BlendBone(lClavicle, lClavRest, -5f, 8f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -6f, -8f, 4f, damp);

            // Both maternal hands gently extended forward smoothing daughter's gold Sbai & shoulder!
            BlendBone(lUpperArm, lUpperRest, -44f + smooth * 5f, 16f, -8f, damp);
            BlendBone(lForearm, lForeRest, -52f - smooth * 6f, 12f, 0f, damp);
            BlendBone(lHand, lHandRest, -10f + smooth * 6f, 0f, -8f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 10f, pinkyDeg: 18f, spreadDeg: 2.2f, damp: damp);

            BlendBone(rUpperArm, rUpperRest, -48f - smooth * 6f, -18f, 8f, damp);
            BlendBone(rForearm, rForeRest, -56f + smooth * 7f, -12f, 0f, damp);
            BlendBone(rHand, rHandRest, -8f - smooth * 8f, 0f, 8f, damp);
            BlendArticulatedFingers(isLeft: false, indexDeg: 8f, pinkyDeg: 16f, spreadDeg: 2.5f, damp: damp);

            BlendBone(lThigh, lThighRest, -3f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -2f,  2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 5f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 4f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        /// <summary>
        /// Act IV Climax: Heartbroken Mother collapsed to her knees in the midnight forest moss,
        /// trembling sobs shaking her shoulders as one hand reaches desperately toward Bopha's fallen jasmine ornament
        /// and the other clutches her chest in raw maternal grief!
        /// </summary>
        void ApplyForestCollapseGrief(float t, float damp)
        {
            float sob = Mathf.Sin(t * 5.8f + phaseOffset);
            float tremor = Mathf.Sin(t * 14.0f) * 1.4f;

            BlendPelvis(new Vector3(0f, -0.49f + sob * 0.008f, 0.04f), 20f + sob * 2.5f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 15f + sob * 3.0f, 0f, sob * 1.4f, damp);
            BlendBone(spine1, spine1Rest, 10f + sob * 2.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 6f + sob * 2.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 6f + sob * 2.5f, 0f, sob * 2.5f, damp);
            ApplyHeadLook(12f + sob * 2.8f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -8f - sob * 2.5f, 10f, -6f, damp);
            BlendBone(rClavicle, rClavRest, -10f - sob * 2.0f, -10f, 6f, damp);

            // Left hand clutching chest in grief; right hand reaching trembling downward toward fallen jasmine clue!
            BlendBone(lUpperArm, lUpperRest, -54f + sob * 3f, 28f, -10f, damp);
            BlendBone(lForearm, lForeRest, -104f, 24f, 0f, damp);
            BlendBone(lHand, lHandRest, 14f, 0f, -14f, damp);
            BlendArticulatedFingers(isLeft: true, indexDeg: 28f, pinkyDeg: 40f, spreadDeg: 1.0f, damp: damp);

            BlendBone(rUpperArm, rUpperRest, -46f + tremor, -8f, 8f, damp);
            BlendBone(rForearm, rForeRest, -26f + sob * 5f, -4f, 0f, damp);
            BlendBone(rHand, rHandRest, -18f + tremor, 0f, 6f, damp);
            BlendArticulatedFingers(isLeft: false, indexDeg: 10f, pinkyDeg: 22f, spreadDeg: 3.5f, damp: damp);

            ApplyKneelingLegs(damp);
        }
    }
}
