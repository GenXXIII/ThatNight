using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class KhmerHumanAnimator : MonoBehaviour
    {
        // =========================================================================
        // 6. CLAP CHEER, SAMPEAH BOW, BLESSING REACH, DESPERATE CALL
        // =========================================================================
        void ApplyClapCheer(float t, float damp)
        {
            float clap = Mathf.Abs(Mathf.Sin(t * 6.2f * personalCadence));
            float sway = Mathf.Sin(t * 2.0f);
            float bounce = Mathf.Abs(Mathf.Sin(t * 3.1f)) * 0.022f;

            BlendPelvis(new Vector3(sway * 0.030f, bounce - 0.01f, 0f), 2f, sway * 7f, -sway * 2.2f, damp);
            BlendBone(spine, spineRest, 3f, -sway * 5f, sway * 2f, damp);
            BlendBone(spine1, spine1Rest, 2f, sway * 4f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -3f + clap * 3.5f, sway * 6f, 0f, damp);
            ApplyHeadLook(-3f + clap * 3f, sway * 10f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 4f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -4f, 3f, damp);
            ClapHands(clap, damp);

            BlendBone(lThigh, lThighRest, -4f - bounce * 170f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -4f - bounce * 170f, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 8f + bounce * 320f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 8f + bounce * 320f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        void ClapHands(float phase, float damp)
        {
            if (!lUpperArm || !lForearm || !lHand || !rUpperArm || !rForearm || !rHand) return;
            float contact = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .95f, phase));
            float scale = transform.lossyScale.y;
            Vector3 up = transform.up, forward = transform.forward, right = transform.right;
            Vector3 centre = (lUpperArm.position + rUpperArm.position) * .5f
                + scale * (forward * (.28f + contact * .041f) - up * (.16f - contact * .035f));
            Vector3 gap = right * (scale * Mathf.Lerp(.153f, .018f, contact));
            Vector3 fingers = (up * .72f + forward * .69f).normalized;
            Vector3 down = scale * (forward * .08f - up * .27f);
            Vector3 outwards = right * (scale * .14f);
            float weight = damp >= .999f ? 1f : Mathf.Clamp01(modeBlendTimer * 2f);
            SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, centre - gap, lUpperArm.position + down - outwards,
                right, fingers, weight);
            SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, centre + gap, rUpperArm.position + down + outwards,
                -right, fingers, weight);
            BlendFingers(7f * (1f - contact), damp);
        }

        void ApplySampeahBow(float t, float damp)
        {
            // Authentic upright Khmer Sompeah: pelvis, lower back, and belly stay straight upright
            // (NO whole-body bending and NO waist/belly leaning forward!).
            // Palms press neatly together at chest/chin level with only a subtle, graceful neck & head inclination.
            float bow = Envelope(actionAge, .08f, .82f, 1.20f, 2.08f);
            float breath = Mathf.Sin(t * 1.6f * personalCadence);
            BlendPelvis(new Vector3(0f, breath * 0.003f, 0f), 0f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 0f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 0.5f + breath * 0.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + bow * 1.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 2.2f + bow * 3.5f, 0f, 0f, damp);
            ApplyHeadLook(3.2f + bow * 4.5f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);

            // Exact 2-bone IK flat palms pressed cleanly together at upper chest / chin height!
            ApplyAuthenticSompeahArms(chestLift: 0.055f + bow * 0.018f, forwardReach: 0.252f, damp: damp);

            BlendBone(lThigh, lThighRest, -1.5f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.5f, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 3.0f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 3.0f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        void ApplyBlessingReach(float t, float damp)
        {
            float wave = Mathf.Sin(t * 2.1f);
            BlendPelvis(new Vector3(0f, -0.018f, 0f), 6f, wave * 5f, 0f, damp);
            BlendBone(spine, spineRest, 8f, wave * 4f, 0f, damp);
            BlendBone(spine1, spine1Rest, 5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 5f, wave * 6f, 0f, damp);
            ApplyHeadLook(9f, wave * 8f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 4f, damp);
            BlendBone(lUpperArm, lUpperRest, -52f + wave * 12f, 16f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -58f - wave * 14f, -16f, 8f, damp);
            BlendBone(lForearm, lForeRest, -38f + wave * 10f, 10f, 0f, damp);
            BlendBone(rForearm, rForeRest, -42f - wave * 12f, -10f, 0f, damp);
            BlendBone(lHand, lHandRest, -6f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -6f, 0f, 0f, damp);
            BlendFingers(curlDeg: 10f, damp: damp);

            BlendBone(lThigh, lThighRest, -4f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -4f, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 8f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 8f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        /// <summary>Desperate alarmed lunge reaching out & shouting ("BOPHA!! NO!! STOP!!").</summary>
        void ApplyDesperateCall(float t, float damp)
        {
            float tremor = Mathf.Sin(t * 16f) * 2.5f;
            float heave = Mathf.Sin(t * 5.2f);

            BlendPelvis(new Vector3(0f, -0.055f, 0.04f), 14f, -8f, 0f, damp);
            BlendBone(spine, spineRest, 10f + heave * 2f, -6f, 0f, damp);
            BlendBone(spine1, spine1Rest, 7f, -4f, 0f, damp);
            BlendBone(spine2, spine2Rest, 5f, 4f, 0f, damp);
            BlendBone(neck, neckRest, -12f, 6f, 0f, damp);
            ApplyHeadLook(-8f + heave * 3f, 6f, damp);

            // Right arm flung forward desperately reaching out; left arm tense for balance!
            BlendBone(lClavicle, lClavRest, -4f, 6f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -8f, -14f, 8f, damp);
            BlendBone(lUpperArm, lUpperRest, -32f + tremor, 18f, -14f, damp);
            BlendBone(rUpperArm, rUpperRest, -78f - tremor, -14f, 12f, damp);
            BlendBone(lForearm, lForeRest, -44f, 10f, 0f, damp);
            BlendBone(rForearm, rForeRest, -16f, -6f, 0f, damp);
            BlendBone(lHand, lHandRest, -10f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -14f, 0f, 0f, damp);
            BlendFingers(curlDeg: -8f, damp: damp); // Open reaching fingers!

            // Staggered lunging stance ready to explode into a sprint!
            BlendBone(lThigh, lThighRest, -24f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, 14f, 4f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 32f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 18f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -8f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 14f, 0f, 0f, damp);
        }

        // =========================================================================
        // 7. CEREMONY, RECEPTION & SUPERNATURAL ACTING POSES
        // =========================================================================

        void ApplySeatedLegs(float damp)
        {
            // Natural seated chair posture (thighs ~82 deg forward, knees ~82 deg bent)
            BlendBone(lThigh, lThighRest, -82f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, -82f, 4f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 84f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 84f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -4f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -4f, 0f, 0f, damp);
        }

        void ApplyKneelingLegs(float damp)
        {
            // Traditional Khmer folded-kneeling ceremony posture on woven floor mats (Phat Pnean / Sampeah)
            BlendBone(lThigh, lThighRest, -48f, -12f, 0f, damp);
            BlendBone(rThigh, rThighRest, -48f, 12f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 118f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 118f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 24f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 24f, 0f, 0f, damp);
        }

        void ApplyKneelSampeah(float t, float damp)
        {
            // Authentic upright kneeling Khmer Sompeah (calm slow ceremonial breathing & gentle nod)
            float bow = Envelope(actionAge, .08f, .91f, 1.48f, 2.50f);
            float breath = Mathf.Sin(t * 1.10f * personalCadence);
            BlendPelvis(new Vector3(0f, -0.44f + breath * 0.003f, 0f), 0f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 0f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 0.5f + breath * 0.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.0f + bow * 1.2f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 2.5f + bow * 3.5f, 0f, 0f, damp);
            ApplyHeadLook(3.5f + bow * 4.5f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);

            // Exact 2-bone IK Sompeah palms pressed together cleanly at chest/chin level
            ApplyAuthenticSompeahArms(chestLift: 0.052f + bow * 0.018f, forwardReach: 0.250f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Calm, respectful Cambodian floor-sitting posture (Bot Cheung / Phat Pnean) with NO extra arm action:
        /// upright relaxed posture, hands resting peacefully on lap/knees, soft breathing &amp; attentive gaze.
        /// </summary>
        void ApplySeatedFloorNormal(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.45f * personalCadence);
            float glance = Mathf.Sin(t * 0.45f + phaseOffset) * 5.5f;
            float nod = Mathf.Sin(t * 0.85f + phaseOffset * 0.7f) * 2.0f;

            BlendPelvis(new Vector3(0f, -0.44f + breath * 0.003f, 0f), 1.5f, glance * 0.12f, 0f, damp);
            BlendBone(spine, spineRest, 1.5f + breath * 0.6f, -glance * 0.10f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.0f + breath * 0.5f, glance * 0.08f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + breath * 0.4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, nod * 0.4f, glance * 0.35f, 0f, damp);
            ApplyHeadLook(nod * 0.6f, glance * 0.65f, damp);

            BlendBone(lClavicle, lClavRest, -1f, 3f, -1.5f, damp);
            BlendBone(rClavicle, rClavRest, -1f, -3f, 1.5f, damp);

            // Hands resting naturally & peacefully on lap/thighs (zero waving or extra gesture!)
            BlendBone(lUpperArm, lUpperRest, -18f + breath * 0.8f, 12f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -18f + breath * 0.8f, -12f, 6f, damp);
            BlendBone(lForearm, lForeRest, -52f, 20f, 0f, damp);
            BlendBone(rForearm, rForeRest, -52f, -20f, 0f, damp);
            BlendBone(lHand, lHandRest, 8f, 0f, -5f, damp);
            BlendBone(rHand, rHandRest, 8f, 0f, 5f, damp);
            BlendFingers(curlDeg: 18f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Joyful Cambodian Bach Pka seated flower-throwing motion:
        /// Left hand cradles blossoms near waist while right arm smoothly scoops &amp; tosses Pka Sla petals
        /// upward and forward toward the Bride &amp; Groom!
        /// </summary>
        void ApplyBachPkaThrowSeated(float t, float damp)
        {
            // Asymmetric scoop-and-flick cycle (~1.15s per joyful blossom toss, staggered per guest!)
            float cyc = Mathf.Repeat(t * 0.88f * personalCadence + phaseOffset * 0.41f, 1f);
            // 0..0.38 = dip right hand to left palm/lap to scoop blossoms; 0.38..0.72 = joyful upward-forward throw; 0.72..1.0 = follow-through
            float scoop = cyc < 0.38f ? Mathf.Sin((cyc / 0.38f) * Mathf.PI) : 0f;
            float flick = (cyc >= 0.34f && cyc < 0.82f) ? Mathf.Sin(((cyc - 0.34f) / 0.48f) * Mathf.PI) : 0f;

            BlendPelvis(new Vector3(0f, -0.44f, 0f), 2f + flick * 4.5f, flick * 5.5f - scoop * 3f, 0f, damp);
            BlendBone(spine, spineRest, 2f + flick * 4.0f, flick * 5.0f - scoop * 3f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.5f + flick * 2.5f, flick * 3.5f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.0f + flick * 2.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -2f - flick * 4.5f, flick * 4f, 0f, damp);
            ApplyHeadLook(-2f - flick * 4f, flick * 5f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -5f - flick * 4f, -6f, 4f + flick * 5f, damp);

            // Left hand stays cupped gently near front lap holding a handful of Pka Sla blossoms
            BlendBone(lUpperArm, lUpperRest, -32f, 18f, -8f, damp);
            BlendBone(lForearm, lForeRest, -66f, 22f, 0f, damp);
            BlendBone(lHand, lHandRest, 12f, 0f, -14f, damp);
            BlendHandFingers(isLeft: true, curlDeg: 28f, damp: damp);

            // Right arm scoops from left palm then swings brightly UP & FORWARD releasing petals toward Bride & Groom!
            float rUpperPitch = -28f - scoop * 8f - flick * 54f;
            float rUpperYaw = -12f + scoop * 18f - flick * 10f;
            float rForePitch = -72f - scoop * 16f + flick * 46f;
            float rHandPitch = 8f + scoop * 10f - flick * 34f;
            BlendBone(rUpperArm, rUpperRest, rUpperPitch, rUpperYaw, 8f + flick * 10f, damp);
            BlendBone(rForearm, rForeRest, rForePitch, -8f, 0f, damp);
            BlendBone(rHand, rHandRest, rHandPitch, 0f, 6f, damp);
            // Fingers cup blossoms during scoop -> flick wide open to release petals on throw!
            BlendHandFingers(isLeft: false, curlDeg: Mathf.Lerp(34f, -10f, flick), damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Upright, dignified ceremonial chair-sitting posture for the 6-Chair Gaat Sah stage
        /// (Bride & Groom on the 2 center gold thrones, 6 attendants on the 6 flanking chairs).
        /// </summary>
        void ApplySeatedChairCalm(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.55f * personalCadence);
            float glance = Mathf.Sin(t * 0.52f + phaseOffset) * 11f;
            float nod = Mathf.Sin(t * 0.92f + 0.4f) * 3.0f;

            BlendPelvis(new Vector3(0f, -0.30f + breath * 0.004f, 0f), 2f, glance * 0.14f, 0f, damp);
            BlendBone(spine, spineRest, 1.5f + breath * 0.8f, -glance * 0.12f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.0f + breath * 0.6f, glance * 0.10f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, nod * 0.4f, glance * 0.35f, 0f, damp);
            ApplyHeadLook(nod * 0.6f, glance * 0.65f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);

            if (emotion == KhmerEmotion.Reverent)
            {
                // Gentle ceremonial Sompeah while seated on the gold throne during Gaat Sah blessing!
                ApplyAuthenticSompeahArms(chestLift: 0.025f + breath * 0.01f, forwardReach: 0.245f, damp: damp);
            }
            else
            {
                // Hands resting gracefully together over the lap on the ceremonial chair
                BlendBone(lUpperArm, lUpperRest, -20f + breath * 1.2f, 14f, -6f, damp);
                BlendBone(rUpperArm, rUpperRest, -20f + breath * 1.2f, -14f, 6f, damp);
                BlendBone(lForearm, lForeRest, -54f, 22f, 0f, damp);
                BlendBone(rForearm, rForeRest, -54f, -22f, 0f, damp);
                BlendBone(lHand, lHandRest, 8f, 0f, -6f, damp);
                BlendBone(rHand, rHandRest, 8f, 0f, 6f, damp);
                BlendFingers(curlDeg: 18f, damp: damp);
            }
            ApplySeatedLegs(damp);
        }

        /// <summary>
        /// Warm respectful seated Khmer Sampeah greeting (Bride/Groom greeting Mother when she enters the bridal suite).
        /// </summary>
        void ApplySeatedSampeahGreet(float t, float damp)
        {
            float bow = 0.5f + 0.5f * Mathf.Sin(t * 1.45f + phaseOffset);
            float breath = Mathf.Sin(t * 1.55f * personalCadence);
            BlendPelvis(new Vector3(0f, -0.30f + breath * 0.004f, 0.02f), 3.0f + bow * 2.0f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 2.5f + bow * 1.8f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.8f + bow * 1.2f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.2f + bow * 1.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 3.0f + bow * 3.8f, 0f, 0f, damp);
            ApplyHeadLook(4.0f + bow * 4.5f, 0f, damp);
            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);
            ApplyAuthenticSompeahArms(chestLift: 0.042f + bow * 0.016f, forwardReach: 0.248f, damp: damp);
            ApplySeatedLegs(damp);
        }

        /// <summary>
        /// Resident-Evil-style Supernatural Trance Walk -> Bolt (Bopha drawn out of the stilt house into the dark forest):
        /// Smoothly morphs from an eerie, uncanny dreamlike walk (limp splayed fingers, tilted head, floating sway)
        /// into an urgent entranced forest run as speed rises!
        /// </summary>
        void ApplyTranceWalkAndBolt(float t, float dt, float damp)
        {
            float effSpeed = Mathf.Max(0.15f, smoothedSpeed);
            float runBlend = Mathf.SmoothStep(0.95f, 2.85f, effSpeed);
            float strideLen = Mathf.Lerp(1.22f, 2.25f, runBlend);
            gaitPhase += lastGroundDistance / (strideLen / personalCadence) * Mathf.PI * 2f;

            float pL = Mathf.Repeat(gaitPhase, Mathf.PI * 2f);
            float pR = Mathf.Repeat(gaitPhase + Mathf.PI, Mathf.PI * 2f);

            EvaluateHumanWalkLeg(pL, out float wLT, out float wLK, out float wLA, out float wLToe);
            EvaluateHumanWalkLeg(pR, out float wRT, out float wRK, out float wRA, out float wRToe);
            EvaluateHumanRunLeg(pL, runBlend, out float rLT, out float rLK, out float rLA, out float rLToe);
            EvaluateHumanRunLeg(pR, runBlend, out float rRT, out float rRK, out float rRA, out float rRToe);

            float lThighP = Mathf.Lerp(wLT * 0.88f, rLT * 0.90f, runBlend);
            float rThighP = Mathf.Lerp(wRT * 0.88f, rRT * 0.90f, runBlend);
            float lKneeP  = Mathf.Lerp(wLK * 0.85f, rLK * 0.88f, runBlend);
            float rKneeP  = Mathf.Lerp(wRK * 0.85f, rRK * 0.88f, runBlend);
            float lAnkP   = Mathf.Lerp(wLA, rLA, runBlend);
            float rAnkP   = Mathf.Lerp(wRA, rRA, runBlend);

            float sway = Mathf.Sin(t * 1.45f + phaseOffset);
            float springFlight = -Mathf.Sin(gaitPhase * 2f - 0.45f);
            float pelvisY = Mathf.Lerp(-0.010f + Mathf.Sin(gaitPhase * 2f) * 0.012f, -0.048f + springFlight * 0.048f, runBlend);
            float fwdLean = Mathf.Lerp(5.5f, 17.5f, runBlend);
            float hipYaw  = Mathf.Cos(gaitPhase) * Mathf.Lerp(4.5f, 11.0f, runBlend);

            BlendPelvis(new Vector3(sway * 0.024f, pelvisY, 0f), fwdLean * 0.58f, hipYaw, sway * 3.2f, damp);
            BlendBone(spine,  spineRest,  fwdLean * 0.40f, -hipYaw * 0.6f, -sway * 2.2f, damp);
            BlendBone(spine1, spine1Rest, fwdLean * 0.25f, -hipYaw * 0.5f,  sway * 1.8f, damp);
            BlendBone(spine2, spine2Rest, fwdLean * 0.15f, 0f, sway * 2.4f, damp);

            // Uncanny RE trance head tilt (+6.5 deg side roll, fixed hollow forward stare)
            BlendBone(neck, neckRest, -fwdLean * 0.42f + 3.5f, sway * 2.5f, 4.5f + sway * 1.8f, damp);
            ApplyHeadLook(-fwdLean * 0.25f + 2.0f, sway * 2.0f, damp);

            // Limp trailing arms at low speed -> frantic trailing/pumping arms as she bolts into the dark woods!
            float armDrive = Mathf.Cos(gaitPhase - 0.28f); // Slightly phase-lagged uncanny follow-through
            float armArc   = Mathf.Lerp(12f, 42f, runBlend);
            float elbowFlex = Mathf.Lerp(-16f, -58f, runBlend);
            BlendBone(lClavicle, lClavRest, -2f, -armDrive * 5f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -armDrive * 5f,  3f, damp);
            BlendBone(lUpperArm, lUpperRest,  armDrive * armArc + 4f,  9f, -11f - (1f - runBlend) * 4f, damp);
            BlendBone(rUpperArm, rUpperRest, -armDrive * armArc + 4f, -9f,  11f + (1f - runBlend) * 4f, damp);
            BlendBone(lForearm,  Quaternion.identity, elbowFlex - Mathf.Clamp01(-armDrive) * 18f * runBlend, 0f, 0f, damp);
            BlendBone(rForearm,  Quaternion.identity, elbowFlex - Mathf.Clamp01( armDrive) * 18f * runBlend, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 10f * (1f - runBlend), 0f, -8f, damp);
            BlendBone(rHand, rHandRest, 10f * (1f - runBlend), 0f,  8f, damp);
            BlendFingers(curlDeg: Mathf.Lerp(6f, 28f, runBlend), damp: damp);

            BlendBone(lThigh, lThighRest, lThighP, -1.8f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP,  1.8f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  Mathf.Max(5f, lKneeP), 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  Mathf.Max(5f, rKneeP), 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  lAnkP, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  rAnkP, 0f, 0f, damp);
            BlendBone(lToe,   lToeRest,   Mathf.Lerp(wLToe, rLToe, runBlend), 0f, 0f, damp);
            BlendBone(rToe,   rToeRest,   Mathf.Lerp(wRToe, rRToe, runBlend), 0f, 0f, damp);
        }

        /// <summary>
        /// Vanna's desperate sprint-chase: full spring-mass athletic sprint while periodically lunging
        /// his right hand forward trying to reach Bopha ahead of him!
        /// </summary>
        void ApplyPanickedChaseReach(float t, float dt, float damp)
        {
            ApplyHumanRun(t, dt, damp, holdingFlashlight: false);
            float reachWave = Envelope(Mathf.Repeat(actionAge, 2.9f), .26f, .63f, .91f, 1.28f);
            if (reachWave > 0.08f && rUpperArm && rForearm && rHand)
            {
                Vector3 tgtWorld = pointWorldPos ?? lookWorldPos ?? (transform.position + transform.forward * 1.8f + Vector3.up * 1.32f);
                Vector3 dir = (tgtWorld - rUpperArm.position);
                if (dir.sqrMagnitude < 1e-4f) dir = transform.forward;
                dir.Normalize();
                Vector3 reachWrist = rUpperArm.position + dir * 0.50f + Vector3.up * (Mathf.Sin(t * 8.5f) * 0.018f);
                Vector3 elbowHint  = rUpperArm.position - transform.up * 0.20f + transform.right * 0.14f + dir * 0.18f;
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, reachWrist, elbowHint, palmNormalWorld: -transform.up, fingerDirWorld: dir, damp: damp * reachWave * 0.88f);
                BlendHandFingers(isLeft: false, curlDeg: Mathf.Lerp(46f, -4f, reachWave), damp: damp);
            }
        }

        /// <summary>
        /// Forest Discovery Climax Pose: Villager or Mother dropping onto knees in the dark forest mud,
        /// left hand reaching down softly to inspect/touch Bopha's fallen golden jasmine ornament while
        /// right hand aims the trembling flashlight (or touches heart in grief).
        /// </summary>
        void ApplyKneelSearchInspect(float t, float damp)
        {
            float breath = Mathf.Sin(t * 3.6f * personalCadence);
            float tremor = Mathf.Sin(t * 13.5f + phaseOffset) * 1.2f;

            BlendPelvis(new Vector3(0f, -0.43f + breath * 0.005f, 0.03f), 14f + breath * 1.4f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  12f + breath * 1.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest,  8f + breath * 1.0f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest,  5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   12f, tremor * 0.5f, 0f, damp);
            ApplyHeadLook(15f + breath * 1.5f, tremor * 0.6f, damp);

            BlendBone(lClavicle, lClavRest, -5f, 8f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f, 4f, damp);

            // Left hand reaches down gently toward the ground clue (or can be overridden by holdLeftHandWorldPos IK!)
            BlendBone(lUpperArm, lUpperRest, -48f + breath * 2f, 16f, -6f, damp);
            BlendBone(lForearm,  lForeRest,  -32f - breath * 2f, 14f, 0f, damp);
            BlendBone(lHand,     lHandRest,   12f, 0f, -6f, damp);
            BlendHandFingers(isLeft: true, curlDeg: 14f, damp: damp);

            // Right hand aims flashlight steadily forward-downward onto the discovered trace
            BlendBone(rUpperArm, rUpperRest, -46f + tremor * 0.6f, -12f, 8f, damp);
            BlendBone(rForearm,  rForeRest,  -42f, -6f, 0f, damp);
            BlendBone(rHand,     rHandRest,   14f, 0f, 4f, damp);
            BlendHandFingers(isLeft: false, curlDeg: 58f, damp: damp);

            ApplyKneelingLegs(damp);
        }

        bool IsCurrentlySpeaking()
        {
            var narr = ChapterOneNarrative.Instance;
            return narr != null && narr.IsCurrentSpeaker(dialogueRole, dialogueName);
        }

        ListenerResponse response;
        float listenerPitch, speechAccent;
        float tableTalk;
        Vector3? tablePartner;
        float tableOffset;

        public void JoinTableConversation(Vector3 partner, float offset)
        {
            tablePartner = partner;
            tableOffset = offset;
        }

        float thoughtGlance;
        void UpdateConversation(float dt)
        {
            var narr = ChapterOneNarrative.Instance;
            bool speaking = IsCurrentlySpeaking();
            float target = speaking ? Mathf.Clamp01(narr.CurrentVoiceAmplitude * 1.45f) : 0f;
            speechAccent = Mathf.Lerp(speechAccent, speaking ? narr.Performance.Accent : 0f, 1f - Mathf.Exp(-9f * dt));
            tableTalk = 0f;
            if (!speaking && tablePartner.HasValue && mode == KhmerAnimMode.SeatedConverse && emotion == KhmerEmotion.Joyful)
            {
                // Partners use the same clock, half a cycle apart, with a short gap between replies.
                float beat = Mathf.Repeat(Time.time + tableOffset, 8f);
                lookWorldPos = tablePartner;
                tableTalk = Mathf.SmoothStep(0f, 1f, beat / 0.36f) *
                            Mathf.SmoothStep(0f, 1f, (3.55f - beat) / 0.42f);
                target = tableTalk * 0.56f;
            }
            bool attentive = dialogueRole.HasValue && narr && narr.IsPlaying &&
                !speaking && (narr.CurrentLine.speaker != dialogueRole.Value ||
                 (dialogueRole == DialogueSpeaker.Guest && !string.IsNullOrEmpty(dialogueName) &&
                  !string.Equals(dialogueName, narr.CurrentLine.speakerName, System.StringComparison.OrdinalIgnoreCase))) &&
                (mode == KhmerAnimMode.SeatedConverse || mode == KhmerAnimMode.StandingConverse ||
                 mode == KhmerAnimMode.HoldNokiaPhone);
            listenerPitch = response.Pitch(narr ? narr.Performance : null, attentive, phaseOffset);
            float elapsed = narr && narr.IsPlaying ? narr.Performance.Elapsed : 0f;
            float glance = speaking ? Envelope(elapsed, .05f, .42f, .70f, 1.22f) :
                attentive ? Envelope(elapsed, 2.25f, 2.65f, 2.92f, 3.45f) * .60f : 0f;
            thoughtGlance = Mathf.Lerp(thoughtGlance, glance, 1f - Mathf.Exp(-9f * dt));
            float rate = target > speechGestureWeight ? 9f : 4f;
            speechGestureWeight = Mathf.Lerp(speechGestureWeight, target, 1f - Mathf.Exp(-rate * dt));
        }

        /// <summary>
        /// Real human seated conversation: automatically lifts hands off lap into warm expressive Khmer
        /// speaking gestures while talking, and settles into attentive listening nods when the partner speaks!
        /// </summary>
        void ApplySeatedConverse(float t, float damp)
        {
            float speaking = speechGestureWeight;
            float breath = Mathf.Sin(t * 1.60f * personalCadence);
            float g1 = Mathf.Sin(t * 2.45f + phaseOffset);
            float g2 = Mathf.Cos(t * 1.65f + phaseOffset * 1.3f);
            float listenNod = Mathf.Sin(t * 1.15f + phaseOffset) * 3.5f;

            float leanFwd = Mathf.Lerp(1.5f + breath * 0.6f, 4.5f + g2 * 1.8f, speaking);
            float torsoYaw = Mathf.Lerp(Mathf.Sin(t * 0.55f + phaseOffset) * 2.5f, g2 * 4.5f, speaking);

            BlendPelvis(new Vector3(g2 * Mathf.Lerp(0.005f, 0.012f, speaking), -0.30f + breath * 0.004f, speaking * 0.02f), leanFwd * 0.55f, torsoYaw * 0.4f, 0f, damp);
            BlendBone(spine, spineRest, leanFwd * 0.6f + breath * 0.7f, torsoYaw * 0.45f, g2 * Mathf.Lerp(0.5f, 1.6f, speaking), damp);
            BlendBone(spine1, spine1Rest, leanFwd * 0.4f, torsoYaw * 0.35f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.0f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, Mathf.Lerp(listenNod * 0.55f, 1.5f + g1 * 2.4f, speaking), speaking * g2 * 4f, Mathf.Lerp(2.2f, g1 * 2f, speaking), damp);
            ApplyHeadLook(Mathf.Lerp(listenNod, 1.0f + g1 * 2.8f, speaking), speaking * g2 * 5f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 2f, damp);

            ConversationHands(t, breath, true, damp);
            ApplySeatedLegs(damp);
        }

        /// <summary>
        /// Genuine joyful human seated laughter: rhythmic diaphragmatic shoulder/chest chuckle bounce,
        /// playful head tilt, and warm hand-to-chest (Bride) / open joyful gesture (Groom)!
        /// </summary>
        float LaughBurst()
        {
            float responseTime = actionAge - (isMale ? 0f : .54f);
            return Envelope(responseTime, .08f, .58f, 1.08f, 2.02f)
                 + .78f * Envelope(responseTime, 4.32f, 4.95f, 5.43f, 6.32f);
        }

        void ApplySeatedLaugh(float t, float damp)
        {
            float burst = LaughBurst();
            float chuckle = Mathf.Sin(t * 10.7f + phaseOffset) * burst;
            float wave = Mathf.Sin(t * 2.1f + phaseOffset) * (.16f + .84f * burst);
            float bounce = chuckle * 0.007f;

            BlendPelvis(new Vector3(wave * 0.014f, -0.30f + bounce, 0.015f), 2.5f + wave * 3.5f, wave * 5.5f, wave * 2.2f, damp);
            BlendBone(spine, spineRest, 3.5f + chuckle * 1.8f + wave * 2.5f, -wave * 3.5f, -wave * 1.8f, damp);
            BlendBone(spine1, spine1Rest, 2.5f + chuckle * 1.6f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.8f + chuckle * 1.4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -3.5f + wave * 5.5f + chuckle * 1.8f, wave * 5f, wave * 4.5f, damp);
            ApplyHeadLook(-4.0f + wave * 6.0f + chuckle * 2.2f, wave * 6f, damp);

            // Real human laughing shoulder lift on every chuckle pulse!
            BlendBone(lClavicle, lClavRest, -4f - chuckle * 2.5f, 5f, -3f - chuckle * 2.2f, damp);
            BlendBone(rClavicle, rClavRest, -4f - chuckle * 2.5f, -5f, 3f + chuckle * 2.2f, damp);

            ConversationHands(t, chuckle, true, damp);
            ApplySeatedLegs(damp);
        }

        /// <summary>Bride seated at her glowing makeup vanity gently adjusting her hairpin/earring in the mirror.</summary>
        void ApplyBrideMirrorTouchUp(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.55f * personalCadence);
            float touch = Mathf.Sin(t * 2.15f);

            BlendPelvis(new Vector3(0f, -0.30f + breath * 0.004f, 0.02f), 2.5f, 3f, 0f, damp);
            BlendBone(spine, spineRest, 2.0f + breath * 0.6f, 3f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.5f, 2f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.0f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -1.5f, 4f, 4.5f, damp);
            ApplyHeadLook(-1.5f + touch * 2.0f, 5f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -6f, -8f, 5f, damp);
            BlendBone(lUpperArm, lUpperRest, -22f, 15f, -6f, damp);
            BlendBone(lForearm, lForeRest, -58f, 20f, 0f, damp);
            BlendBone(lHand, lHandRest, 8f, 0f, -6f, damp);

            // Right hand gracefully touches earring / royal gold hairpin while glancing in mirror!
            BlendBone(rUpperArm, rUpperRest, -74f + touch * 4f, -26f, 18f, damp);
            BlendBone(rForearm, rForeRest, -108f + touch * 6f, -14f, 0f, damp);
            BlendBone(rHand, rHandRest, 12f, 0f, 14f, damp);
            BlendFingers(curlDeg: 22f, damp: damp);
            ApplySeatedLegs(damp);
        }

        // Give one hand the lead. Short accents lift the forearm, pauses let it settle.
        // The shoulder supplies lateral reach so the elbow only bends in one plane.
        void ConversationHands(float t, float breath, bool seated, float damp)
        {
            // Relax first. Phrase gestures are solved after the chest and shoulders have turned.
            float arm = seated ? -10f : -2f;
            float elbow = seated ? -36f : -11f;
            BlendBone(lUpperArm, lUpperRest, arm + breath, 4f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, arm - breath, -4f, 6f, damp);
            BlendBone(lForearm, lForeRest, elbow, 0, 0, damp);
            BlendBone(rForearm, rForeRest, elbow, 0, 0, damp);
            BlendBone(lHand, lHandRest, 4f, 0, -3f, damp);
            BlendBone(rHand, rHandRest, 4f, 0, 3f, damp);
            BlendFingers(17f, damp);
        }

        void ApplyStandingConverse(float t, float damp)
        {
            float speaking = speechGestureWeight;
            float breath = Mathf.Sin(t * 1.65f * personalCadence);
            float g1 = Mathf.Sin(t * 2.35f + phaseOffset);
            float g2 = Mathf.Cos(t * 1.60f + phaseOffset);

            float sway = Mathf.Sin(t * 0.55f + phaseOffset) * 0.020f;
            BlendPelvis(new Vector3(sway, breath * 0.004f, 0f), Mathf.Lerp(1.2f, 3f, speaking), sway * 160f + speaking * g2 * 4.5f, -sway * 80f, damp);
            BlendBone(spine, spineRest, Mathf.Lerp(1.4f, 3.2f, speaking) + breath * 0.7f, Mathf.Lerp(-sway * 100f, g2 * 3.5f, speaking), sway * 55f, damp);
            BlendBone(spine1, spine1Rest, Mathf.Lerp(1f, 2f, speaking), 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.2f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, Mathf.Lerp(Mathf.Sin(t * 1.2f + phaseOffset) * 2.6f, 1.8f + g1 * 2.5f, speaking), speaking * g2 * 4f, Mathf.Lerp(1.8f, g1 * 2.2f, speaking), damp);
            ApplyHeadLook(Mathf.Lerp(Mathf.Sin(t * 1.2f + phaseOffset) * 3.2f, 1.5f + g1 * 3f, speaking), speaking * g2 * 5f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 2f, damp);

            ConversationHands(t, breath, false, damp);

            BlendBone(lThigh, lThighRest, -1.5f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.0f, 2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 3.0f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 2.5f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        /// <summary>
        /// Real alarmed pointing alert (Auntie Sreymom pointing straight at the house to warn Mother,
        /// or Mother pointing desperately into the dark forest): right arm aims straight at lookWorldPos via 2-bone IK!
        /// </summary>
        void ApplyUrgentPointAlert(float t, float damp)
        {
            float tremor = Mathf.Sin(t * 14f) * 1.8f;
            float heave = Mathf.Sin(t * 5.0f);

            BlendPelvis(new Vector3(0f, -0.025f, 0.02f), 8f, -6f, 0f, damp);
            BlendBone(spine, spineRest, 6f + heave * 1.5f, -4f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4f, -3f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3f, 2f, 0f, damp);
            BlendBone(neck, neckRest, -4f, 4f, 0f, damp);
            ApplyHeadLook(-3f + heave * 2f, 4f, damp);

            // Left hand lifts urgently toward chest/partner's arm in alarm!
            BlendBone(lClavicle, lClavRest, -5f, 7f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -7f, -10f, 6f, damp);
            BlendBone(lUpperArm, lUpperRest, -44f + tremor, 20f, -10f, damp);
            BlendBone(lForearm, lForeRest, -74f, 16f, 0f, damp);
            BlendBone(lHand, lHandRest, -6f, 0f, -8f, damp);
            BlendHandFingers(isLeft: true, curlDeg: 10f, damp: damp);

            // Right arm aims straight out pointing at pointWorldPos (or lookWorldPos fallback) — e.g. stilt house / dark forest!
            if (rUpperArm && rForearm && rHand)
            {
                Vector3 tgtWorld = pointWorldPos ?? lookWorldPos ?? (transform.position + transform.forward * 4f + Vector3.up * 1.45f);
                Vector3 dir = (tgtWorld - rUpperArm.position);
                if (dir.sqrMagnitude < 1e-4f) dir = transform.forward;
                dir.Normalize();
                Vector3 pointWrist = rUpperArm.position + dir * 0.48f + Vector3.up * (Mathf.Sin(t * 9f) * 0.012f);
                Vector3 elbowHint = rUpperArm.position - transform.up * 0.22f + transform.right * 0.14f + dir * 0.18f;
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, pointWrist, elbowHint, palmNormalWorld: -transform.right, fingerDirWorld: dir, damp: Mathf.Max(damp, 0.80f));
                BlendHandFingers(isLeft: false, curlDeg: 4f, damp: damp);
            }

            BlendBone(lThigh, lThighRest, -10f, -3f, 0f, damp);
            BlendBone(rThigh, rThighRest, 6f, 3f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 16f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 10f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -4f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 4f, 0f, 0f, damp);
        }

        /// <summary>Real human shock recoil / gasp (hands fly up toward chest/mouth in horror, tense shoulders).</summary>
        void ApplyShockedGasp(float t, float damp)
        {
            float heave = Mathf.Sin(t * 5.8f + phaseOffset);
            float tremor = Mathf.Sin(t * 15f + phaseOffset) * 1.5f;

            BlendPelvis(new Vector3(0f, -0.022f, -0.025f), -3f, 0f, 0f, damp);
            BlendBone(spine, spineRest, -2.5f + heave * 1.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, -1.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.0f + heave * 1.2f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 3.0f, 0f, 0f, damp);
            ApplyHeadLook(2.0f, tremor * 0.8f, damp);

            // Tense raised shoulders + hands recoiling near chest / mouth in real shock!
            BlendBone(lClavicle, lClavRest, -6f, 6f, -6f, damp);
            BlendBone(rClavicle, rClavRest, -6f, -6f, 6f, damp);
            BlendBone(lUpperArm, lUpperRest, -46f + tremor, 26f, -12f, damp);
            BlendBone(rUpperArm, rUpperRest, -52f - tremor, -26f, 12f, damp);
            BlendBone(lForearm, lForeRest, -104f, 20f, 0f, damp);
            BlendBone(rForearm, rForeRest, -108f, -20f, 0f, damp);
            BlendBone(lHand, lHandRest, 12f, 0f, -10f, damp);
            BlendBone(rHand, rHandRest, 12f, 0f, 10f, damp);
            BlendFingers(curlDeg: 12f, damp: damp);

            BlendBone(lThigh, lThighRest, -6f, -3f, 0f, damp);
            BlendBone(rThigh, rThighRest, 4f, 3f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 12f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 8f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -3f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 3f, 0f, 0f, damp);
        }

        void ApplySeatedDining(float t, float damp)
        {
            float chat = Mathf.Sin(t * 1.35f * personalCadence + phaseOffset);
            float nod = Mathf.Sin(t * 2.15f + 0.7f + phaseOffset) * 5.0f;
            float lift = Envelope(Mathf.Repeat(t * personalCadence, 7.6f), .48f, 1.42f, 1.76f, 2.68f);
            float breath = Mathf.Sin(t * 1.7f * personalCadence);

            // Real seated diners lean gently toward the table, turn shoulders to chat with neighbors, and eat naturally!
            BlendPelvis(new Vector3(chat * 0.014f, -0.36f + breath * 0.004f, 0.03f), 5f + lift * 2.5f, chat * 6.5f, chat * 1.8f, damp);
            BlendBone(spine, spineRest, 4f + lift * 2f, -chat * 4.5f, -chat * 1.2f, damp);
            BlendBone(spine1, spine1Rest, 3f + breath * 0.7f, chat * 5.0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2f, 0f, 0f, damp);
            BlendBone(neck, neckRest, nod * 0.45f + lift * 2.5f, chat * 11f, chat * 2.2f, damp);
            ApplyHeadLook(nod * 0.6f + lift * 3f, chat * 18f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 2f, damp);
            BlendBone(lUpperArm, lUpperRest, -28f + chat * 4f, 14f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -34f - lift * 22f, -15f - lift * 6f, 10f, damp);
            BlendBone(lForearm, lForeRest, -56f + chat * 6f, 16f, 0f, damp);
            BlendBone(rForearm, rForeRest, -60f - lift * 30f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 10f + lift * 8f, 0f, 6f, damp);
            BlendFingers(curlDeg: 28f + lift * 12f, damp: damp);
            ApplySeatedLegs(damp);
        }
    }
}
