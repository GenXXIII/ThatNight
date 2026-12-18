using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class KhmerHumanAnimator : MonoBehaviour
    {
        void ApplyGaatSahCut(float t, float damp)
        {
            // Dignified upright Cambodian hair-cutting blessing beside the seated Bride & Groom (calm slow snipping!):
            float snip = Mathf.Sin(t * 1.55f);
            float breath = Mathf.Sin(t * 1.15f * personalCadence);
            BlendPelvis(new Vector3(0f, breath * 0.003f, 0f), 0f, 3f, 0f, damp);
            BlendBone(spine, spineRest, 2.5f, 2f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.5f, 2f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f, 1f, 0f, damp);
            BlendBone(neck, neckRest, 4.5f, 2f, 0f, damp);
            ApplyHeadLook(6.5f, 2f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 2f, damp);
            // Elbows stay comfortably tucked near ribcage; forearms lift cleanly to crown height holding comb & scissors!
            BlendBone(lUpperArm, lUpperRest, -22f + breath * 1.5f, 12f, -10f, damp);
            BlendBone(rUpperArm, rUpperRest, -30f + snip * 4.5f, -14f, 10f, damp);
            BlendBone(lForearm, lForeRest, -78f, 14f, 0f, damp);
            BlendBone(rForearm, rForeRest, -84f - snip * 7.0f, -14f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -6f, damp);
            BlendBone(rHand, rHandRest, -6f + snip * 9f, 0f, 6f, damp);
            BlendFingers(curlDeg: 44f, damp: damp);

            BlendBone(lThigh, lThighRest, -1.5f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.5f, 2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 3.0f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 3.0f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        void ApplyTeaPourOffer(float t, float damp)
        {
            float offer = 0.5f + 0.5f * Mathf.Sin(t * 0.85f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 10f + offer * 6f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 8f + offer * 6f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 6f + offer * 4f, 0f, 0f, damp);
            ApplyHeadLook(8f + offer * 4f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -5f, 6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f, 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -44f - offer * 12f, 16f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -44f - offer * 12f, -16f, 6f, damp);
            BlendBone(lForearm, lForeRest, -52f + offer * 14f, 14f, 0f, damp);
            BlendBone(rForearm, rForeRest, -52f + offer * 14f, -14f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, 6f, 0f, 8f, damp);
            BlendFingers(curlDeg: 26f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        void ApplyPopilPass(float t, float damp)
        {
            // Seated elders calmly passing the sacred Popil leaf-candle clockwise & wafting warm smoke inward
            float waft = Mathf.Sin(t * 1.25f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 6f, waft * 8f, 0f, damp);
            BlendBone(spine, spineRest, 6f, waft * 6f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 4f, waft * 6f, 0f, damp);
            ApplyHeadLook(6f, waft * 10f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 5f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -5f, 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -42f, 20f + waft * 14f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -54f + waft * 8f, -18f + waft * 14f, 10f, damp);
            BlendBone(lForearm, lForeRest, -60f, 14f, 0f, damp);
            BlendBone(rForearm, rForeRest, -48f - waft * 12f, -14f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f + waft * 16f, 0f, 0f, damp);
            BlendFingers(curlDeg: 14f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        void ApplyWristTieBless(float t, float damp)
        {
            // Kneeling attentively right beside Bride or Groom, calmly tying the crimson blessing thread around their wrist!
            float tie = Mathf.Sin(t * 1.45f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 8f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 7f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 9f, 0f, 0f, damp);
            ApplyHeadLook(12f, tie * 3f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 2f, damp);
            // Both hands reach forward-downward right onto the couple's wrists resting over the bolster pillow (y ~ 0.44m)
            BlendBone(lUpperArm, lUpperRest, -30f, 16f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -30f + tie * 5f, -16f, 6f, damp);
            BlendBone(lForearm, lForeRest, -38f, 16f, 0f, damp);
            BlendBone(rForearm, rForeRest, -40f - tie * 9f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, 10f, 0f, 8f, damp);
            BlendBone(rHand, rHandRest, 10f + tie * 7f, 0f, -8f, damp);
            BlendFingers(curlDeg: 40f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Authentic Chong Dai receiving posture for Bride &amp; Groom seated on the ceremonial floor mat:
        /// low kneeling posture with gentle forward inclination so BOTH wrists &amp; open palms rest comfortably
        /// right ON TOP OF the gold-and-crimson wrist-tying bolster pillows in front of them!
        /// </summary>
        void ApplyChongDaiReceive(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.5f * personalCadence);
            BlendPelvis(new Vector3(0f, -0.50f + breath * 0.003f, 0.04f), 6f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 5.5f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 3.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 4f, 0f, 0f, damp);
            ApplyHeadLook(5f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -5f, 7f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -7f, 2f, damp);
            // Forearms extend gracefully forward with palms open & wrists resting right on top of the bolster cushion!
            BlendBone(lUpperArm, lUpperRest, -32f + breath * 1.0f, 10f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -32f + breath * 1.0f, -10f, 6f, damp);
            BlendBone(lForearm, lForeRest, -30f, 12f, 0f, damp);
            BlendBone(rForearm, rForeRest, -30f, -12f, 0f, damp);
            BlendBone(lHand, lHandRest, 10f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, 10f, 0f, 8f, damp);
            BlendFingers(curlDeg: 8f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>
        /// Seated/kneeling family circle tossing Pka Sla blossoms gracefully toward Bride &amp; Groom in the center!
        /// </summary>
        void ApplyBlessingReachSeated(float t, float damp)
        {
            float toss = Mathf.Sin(t * 1.25f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 3f, toss * 4f, 0f, damp);
            BlendBone(spine, spineRest, 3f, toss * 3f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 2f, toss * 4f, 0f, damp);
            ApplyHeadLook(2f, toss * 5f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 5f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -5f, 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -32f + toss * 8f, 14f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -52f - toss * 14f, -14f, 8f, damp);
            BlendBone(lForearm, lForeRest, -48f + toss * 8f, 10f, 0f, damp);
            BlendBone(rForearm, rForeRest, -44f - toss * 16f, -10f, 0f, damp);
            BlendBone(lHand, lHandRest, 2f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f - toss * 10f, 0f, 0f, damp);
            BlendFingers(curlDeg: 6f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        /// <summary>Seated/kneeling family circle warmly clapping &amp; cheering during Tong Sbai.</summary>
        void ApplyClapCheerSeated(float t, float damp)
        {
            float clap = Mathf.Sin(t * 4.2f);
            float meet = Mathf.Clamp01(clap);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 2f, Mathf.Sin(t * 1.4f) * 3f, 0f, damp);
            BlendBone(spine, spineRest, 2f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -2f, 0f, 0f, damp);
            ApplyHeadLook(-2f, Mathf.Sin(t * 1.2f) * 6f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 5f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -36f, 20f + meet * 10f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -36f, -20f - meet * 10f, 8f, damp);
            BlendBone(lForearm, lForeRest, -68f, 26f + meet * 10f, 0f, damp);
            BlendBone(rForearm, rForeRest, -68f, -26f - meet * 10f, 0f, damp);
            BlendBone(lHand, lHandRest, 0f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, 0f, 0f, 8f, damp);
            BlendFingers(curlDeg: 4f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        void ApplyRingCakeExchange(float t, float damp)
        {
            float lean = 0.5f + 0.5f * Mathf.Sin(t * 1.4f);
            BlendPelvis(new Vector3(0f, -0.015f, 0f), 6f + lean * 5f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 6f + lean * 4f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 5f, 0f, 0f, damp);
            ApplyHeadLook(6f + lean * 3f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -36f - lean * 8f, 18f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -42f - lean * 10f, -18f, 6f, damp);
            BlendBone(lForearm, lForeRest, -58f, 16f, 0f, damp);
            BlendBone(rForearm, rForeRest, -54f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 0f, damp);
            BlendFingers(curlDeg: 24f, damp: damp);

            BlendBone(lThigh, lThighRest, -3f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -3f, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 6f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 6f, 0f, 0f, damp);
        }

        void ApplyMcSpeech(float t, float damp)
        {
            float gest = Mathf.Sin(t * 2.4f);
            float scan = Mathf.Sin(t * 0.9f) * 18f;
            BlendPelvis(new Vector3(gest * 0.015f, 0f, 0f), 2f, scan * 0.25f, 0f, damp);
            BlendBone(spine, spineRest, 2f, scan * 0.2f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -2f + gest * 3f, scan * 0.4f, 0f, damp);
            ApplyHeadLook(-2f + gest * 3f, scan * 0.6f, damp);

            // Right hand holds microphone up near chin, left hand gestures warmly to guests
            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -24f - Mathf.Abs(gest) * 18f, 14f + gest * 12f, -12f, damp);
            BlendBone(rUpperArm, rUpperRest, -52f, -24f, 8f, damp);
            BlendBone(lForearm, lForeRest, -42f + gest * 16f, 10f, 0f, damp);
            BlendBone(rForearm, rForeRest, -92f, -18f, 0f, damp);
            BlendBone(lHand, lHandRest, -10f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 8f, 0f, 0f, damp);
            BlendFingers(curlDeg: 38f, damp: damp);

            BlendBone(lThigh, lThighRest, -2f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -2f, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 4f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 4f, 0f, 0f, damp);
        }

        void ApplySaravanDance(float t, float damp)
        {
            // Energetic Khmer Saravan step-sway & joyful alternating raised hand flourishes
            float beat = t * 3.85f;
            float sinB = Mathf.Sin(beat);
            float cosB = Mathf.Cos(beat);
            float hop = Mathf.Abs(sinB) * 0.055f * personalEnergy;

            BlendPelvis(new Vector3(sinB * 0.07f, -0.025f + hop, 0f), 4f, sinB * 18f, -cosB * 7f, damp);
            BlendBone(spine, spineRest, 4f, -sinB * 12f, cosB * 5f, damp);
            BlendBone(spine1, spine1Rest, 2f, -sinB * 8f, cosB * 3f, damp);
            BlendBone(spine2, spine2Rest, 2f, sinB * 6f, -cosB * 2f, damp);
            BlendBone(neck, neckRest, -3f, -sinB * 8f, cosB * 5f, damp);
            ApplyHeadLook(-3f + cosB * 4f, sinB * 14f, damp);

            BlendBone(lClavicle, lClavRest, -4f, 6f, -8f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 8f, damp);
            BlendBone(lUpperArm, lUpperRest, -72f + sinB * 22f, 26f + cosB * 14f, -24f, damp);
            BlendBone(rUpperArm, rUpperRest, -72f - sinB * 22f, -26f + cosB * 14f, 24f, damp);
            BlendBone(lForearm, lForeRest, -44f - cosB * 18f, 16f, 0f, damp);
            BlendBone(rForearm, rForeRest, -44f + cosB * 18f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, -18f + sinB * 20f, 0f, -16f, damp);
            BlendBone(rHand, rHandRest, -18f - sinB * 20f, 0f, 16f, damp);
            BlendFingers(curlDeg: isMale ? 2f : -14f, damp: damp);

            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, -10f - lStep * 28f, -6f, 0f, damp);
            BlendBone(rThigh, rThighRest, -10f - rStep * 28f, 6f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 18f + lStep * 42f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 18f + rStep * 42f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -lStep * 14f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -rStep * 14f, 0f, 0f, damp);
        }

        void ApplyHappyPartyDance(float t, float damp)
        {
            // Lively, joyful Cambodian wedding freestyle party dance: clear upbeat bounce, happy shoulder/hip groove,
            // expressive cheerful swaying arms & joyful stepping (every dancer visibly dancing — NOT stiff standing!)
            float beat = t * 5.2f * personalCadence;
            float sinB = Mathf.Sin(beat);
            float cosB = Mathf.Cos(beat);
            float dblB = Mathf.Sin(beat * 2f);
            float hop = Mathf.Abs(sinB) * 0.064f * personalEnergy;

            BlendPelvis(new Vector3(sinB * 0.078f, -0.030f + hop, 0f), 3.5f + dblB * 2.2f, sinB * 18f, -cosB * 7.2f, damp);
            BlendBone(spine, spineRest, 3.2f, -sinB * 12f, cosB * 5.2f, damp);
            BlendBone(spine1, spine1Rest, 2.0f, -sinB * 8f, cosB * 3.4f, damp);
            BlendBone(spine2, spine2Rest, 1.8f, sinB * 6f, -cosB * 2.6f, damp);
            BlendBone(neck, neckRest, -2.5f + dblB * 3.5f, -sinB * 8f, cosB * 5.5f, damp);
            ApplyHeadLook(-2.5f + dblB * 4.5f, sinB * 15f, damp);

            // Lively, joyful raised party arms grooving naturally to Neary Maksi beat!
            BlendBone(lClavicle, lClavRest, -4f, 6f, -7f - Mathf.Max(0f, sinB) * 5f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f, 7f + Mathf.Max(0f, -sinB) * 5f, damp);
            BlendBone(lUpperArm, lUpperRest, -58f + sinB * 28f, 22f + cosB * 18f, -24f + sinB * 8f, damp);
            BlendBone(rUpperArm, rUpperRest, -58f - sinB * 28f, -22f + cosB * 18f, 24f + sinB * 8f, damp);
            BlendBone(lForearm, lForeRest, -54f - cosB * 24f, 18f + sinB * 12f, 0f, damp);
            BlendBone(rForearm, rForeRest, -54f + cosB * 24f, -18f + sinB * 12f, 0f, damp);
            BlendBone(lHand, lHandRest, -12f + dblB * 18f, 0f, -12f + cosB * 10f, damp);
            BlendBone(rHand, rHandRest, -12f - dblB * 18f, 0f, 12f + cosB * 10f, damp);
            BlendFingers(curlDeg: isMale ? 8f : -4f, damp: damp);

            // Upbeat stepping feet grooving actively in place!
            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, -10f - lStep * 28f, -5f, 0f, damp);
            BlendBone(rThigh, rThighRest, -10f - rStep * 28f, 5f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 20f + lStep * 42f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 20f + rStep * 42f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -lStep * 14f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -rStep * 14f, 0f, 0f, damp);
        }

        void ApplyNecklaceTouch(float t, float damp)
        {
            // Haunted still posture: right hand lifts gently to touch the mysterious antique necklace on her collarbone
            float breath = Mathf.Sin(t * 1.15f);
            BlendPelvis(new Vector3(0f, breath * 0.004f, 0f), 1.5f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 1.5f + breath * 0.8f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.0f + breath * 0.6f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, emotion == KhmerEmotion.Puzzled ? 3f : -1f, emotion == KhmerEmotion.Puzzled ? 8f : 0f, emotion == KhmerEmotion.Puzzled ? 4f : 0f, damp);
            ApplyHeadLook(emotion == KhmerEmotion.Entranced ? -3f : 2f, emotion == KhmerEmotion.Puzzled ? 12f : 0f, damp);

            BlendBone(lClavicle, lClavRest, 0f, 0f, -breath * 1.2f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f, 4f, damp);
            // Left arm hangs relaxed & still; right hand rests delicately against the antique pendant
            BlendBone(lUpperArm, lUpperRest, -6f, 8f, -5f, damp);
            BlendBone(lForearm, lForeRest, -18f, 8f, 0f, damp);
            BlendBone(rUpperArm, rUpperRest, -56f + breath * 1.2f, -32f, 10f, damp);
            BlendBone(rForearm, rForeRest, -104f, -24f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 12f, 0f, 14f, damp);
            BlendFingers(curlDeg: 18f, damp: damp);

            BlendBone(lThigh, lThighRest, -1.5f, -1.5f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.5f, 1.5f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 3f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 3f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        // =========================================================================
        // SHARED HUMAN UTILITIES (SOMPEAH 2-BONE IK, FINGERS, NATURAL BLINKS)
        // =========================================================================

        /// <summary>
        /// Solves exact two-bone analytical arm IK so BOTH flat palms press neatly together
        /// in front of the sternum/chin (1.6cm apart), thumbs toward chest, fingertips angled
        /// gracefully upward like a traditional Cambodian lotus-bud Sompeah, and elbows tucked naturally.
        /// </summary>
    }
}
