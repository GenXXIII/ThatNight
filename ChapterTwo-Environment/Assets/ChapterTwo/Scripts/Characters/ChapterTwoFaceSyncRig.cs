using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public enum Ch2Emotion
    {
        Neutral,
        Focused,
        Curious,
        Shocked,
        Worried,
        Determined,
        Uneasy,
        Joyful
    }

    /// <summary>
    /// 22-bone Bip01 facial animation & real-time Khmer audio lip-sync engine for Chapter 2.
    /// Verified Bip01 Head local coordinate axes (matching Chapter 1 Male_Adult_01 / Female_Adult_01):
    ///   -X = UP | +X = DOWN | +Y = FWD | -Y = BACK | +Z = LEFT | -Z = RIGHT
    /// </summary>
    public sealed class ChapterTwoFaceSyncRig
    {
        // The eyes sit above the head pivot. Their bind rotation also points
        // slightly above head-local +Y. Aim from eye level using that optical axis.
        Vector3 EyeCenter => lEye && rEye ? (lEye.position + rEye.position) * 0.5f : head.position;
        Vector3 EyeForward => lEye ? head.rotation * (lEyeRest * Vector3.left) : head.up;

        Transform head, lEye, rEye, lBlinkTop, rBlinkTop, lBlinkBot, rBlinkBot;
        Transform lInBrow, rInBrow, lOutBrow, rOutBrow, midBrow;
        Transform lCheek, rCheek, lCorner, rCorner;
        Transform uLipMid, uLipL, uLipR, bLipMid, bLipL, bLipR, jaw;

        Quaternion lEyeRest, rEyeRest, jawRest;
        Vector3 lBlinkTopRest, rBlinkTopRest, lBlinkBotRest, rBlinkBotRest;
        Vector3 lInBrowRest, rInBrowRest, lOutBrowRest, rOutBrowRest, midBrowRest;
        Vector3 lCheekRest, rCheekRest, lCornerRest, rCornerRest;
        Vector3 uLipMidRest, uLipLRest, uLipRRest, bLipMidRest, bLipLRest, bLipRRest, jawRestPos;

        bool cached;
        float seed;
        float blinkTimer = 2.0f, blinkTimeLeft, blinkDuration = 0.13f;
        float saccadeTimer = 1.0f, saccadeYaw, saccadePitch, curEyeYaw, curEyePitch, prevHeadYaw;
        float stress, smile;
        float smFocus, smWorry, smShock, smJaw, smSpread, smPucker;

        public void CacheBones(Transform characterRoot, float randomSeed)
        {
            if (cached || !characterRoot) return;
            seed = randomSeed;
            blinkTimer = 1.2f + Mathf.Repeat(Mathf.Abs(seed) * 2.71f, 2.8f);
            saccadeTimer = 0.6f + Mathf.Repeat(Mathf.Abs(seed) * 1.43f, 1.8f);

            foreach (var tr in characterRoot.GetComponentsInChildren<Transform>(true))
            {
                switch (tr.name)
                {
                    case "Bip01 Head":            head = tr; break;
                    case "Bip01 LEye":            lEye = tr; break;
                    case "Bip01 REye":            rEye = tr; break;
                    case "Bip01 LEyeBlinkTop":    lBlinkTop = tr; break;
                    case "Bip01 REyeBlinkTop":    rBlinkTop = tr; break;
                    case "Bip01 LEyeBlinkBottom": lBlinkBot = tr; break;
                    case "Bip01 REyeBlinkBottom": rBlinkBot = tr; break;
                    case "Bip01 LInnerEyebrow":   lInBrow = tr; break;
                    case "Bip01 RInnerEyebrow":   rInBrow = tr; break;
                    case "Bip01 LOuterEyebrow":   lOutBrow = tr; break;
                    case "Bip01 ROuterEyebrow":   rOutBrow = tr; break;
                    case "Bip01 MMiddleEyebrow":  midBrow = tr; break;
                    case "Bip01 LCheek":          lCheek = tr; break;
                    case "Bip01 RCheek":          rCheek = tr; break;
                    case "Bip01 LMouthCorner":    lCorner = tr; break;
                    case "Bip01 RMouthCorner":    rCorner = tr; break;
                    case "Bip01 MUpperLip":       uLipMid = tr; break;
                    case "Bip01 LUpperlip":       uLipL = tr; break;
                    case "Bip01 RUpperlip":       uLipR = tr; break;
                    case "Bip01 MBottomLip":      bLipMid = tr; break;
                    case "Bip01 LMouthBottom":    bLipL = tr; break;
                    case "Bip01 RMouthBottom":    bLipR = tr; break;
                    case "Bip01 MJaw":            jaw = tr; break;
                }
            }

            if (lEye) lEyeRest = lEye.localRotation;
            if (rEye) rEyeRest = rEye.localRotation;
            if (lBlinkTop) lBlinkTopRest = lBlinkTop.localPosition;
            if (rBlinkTop) rBlinkTopRest = rBlinkTop.localPosition;
            if (lBlinkBot) lBlinkBotRest = lBlinkBot.localPosition;
            if (rBlinkBot) rBlinkBotRest = rBlinkBot.localPosition;
            if (lInBrow) lInBrowRest = lInBrow.localPosition;
            if (rInBrow) rInBrowRest = rInBrow.localPosition;
            if (lOutBrow) lOutBrowRest = lOutBrow.localPosition;
            if (rOutBrow) rOutBrowRest = rOutBrow.localPosition;
            if (midBrow) midBrowRest = midBrow.localPosition;
            if (lCheek) lCheekRest = lCheek.localPosition;
            if (rCheek) rCheekRest = rCheek.localPosition;
            if (lCorner) lCornerRest = lCorner.localPosition;
            if (rCorner) rCornerRest = rCorner.localPosition;
            if (uLipMid) uLipMidRest = uLipMid.localPosition;
            if (uLipL) uLipLRest = uLipL.localPosition;
            if (uLipR) uLipRRest = uLipR.localPosition;
            if (bLipMid) bLipMidRest = bLipMid.localPosition;
            if (bLipL) bLipLRest = bLipL.localPosition;
            if (bLipR) bLipRRest = bLipR.localPosition;
            if (jaw) { jawRest = jaw.localRotation; jawRestPos = jaw.localPosition; }
            cached = true;
        }

        public void UpdateFace(float dt, float clock, Ch2Emotion emotion, ChapterTwoSpeaker? role, Vector3? lookWorldPos, float headYawDeg = 0f, bool snapImmediate = false)
        {
            if (!cached || !head) return;
            float expFast = snapImmediate ? 1f : (1f - Mathf.Exp(-19f * dt));
            float expExpr = snapImmediate ? 1f : (1f - Mathf.Exp(-7.5f * dt));
            float expLip = snapImmediate ? 1f : (1f - Mathf.Exp(-26f * dt));

            var narr = ChapterTwoNarrative.Instance;
            bool speaking = narr != null && narr.IsCurrentSpeaker(role);

            float speechJaw = 0f, speechSpread = 0f, speechPucker = 0f, browPulse = 0f;
            if (speaking)
            {
                var performance = narr.Performance;
                speechJaw = performance.Jaw;
                speechSpread = performance.Spread;
                speechPucker = performance.Round;
                browPulse = performance.Accent;
            }
            float tgtFocus = 0f, tgtWorry = 0f, tgtShock = 0f;
            switch (emotion)
            {
                case Ch2Emotion.Focused:    tgtFocus = 0.75f; break;
                case Ch2Emotion.Curious:    tgtWorry = 0.28f; tgtShock = 0.22f; break;
                case Ch2Emotion.Shocked:    tgtWorry = 0.85f; tgtShock = 1.00f; break;
                case Ch2Emotion.Worried:    tgtWorry = 0.92f; tgtShock = 0.30f; break;
                case Ch2Emotion.Determined: tgtFocus = 0.95f; tgtWorry = 0.45f; break;
                case Ch2Emotion.Uneasy:     tgtWorry = 0.68f; tgtShock = 0.26f; break;
            }

            smile = Mathf.Lerp(smile,emotion==Ch2Emotion.Joyful?1:0,expExpr);
            stress = Mathf.Lerp(stress, browPulse, expExpr);
            smFocus = Mathf.Lerp(smFocus, tgtFocus, expExpr);
            smWorry = Mathf.Lerp(smWorry, tgtWorry, expExpr);
            smShock = Mathf.Lerp(smShock, tgtShock, expExpr);
            smJaw = Mathf.Lerp(smJaw, speaking ? speechJaw : smShock * 0.10f, expLip);
            smSpread = Mathf.Lerp(smSpread, speechSpread, expLip);
            smPucker = Mathf.Lerp(smPucker, speechPucker, expLip);

            // Natural blinking (+X = DOWN in Bip01 Head)
            float headVel = Mathf.Abs(headYawDeg - prevHeadYaw) / Mathf.Max(0.001f, dt);
            prevHeadYaw = headYawDeg;
            blinkTimer -= dt;
            if ((blinkTimer <= 0f || (headVel > 55f && blinkTimer < 1.6f && blinkTimeLeft <= 0f)) && !snapImmediate)
            {
                blinkTimeLeft = blinkDuration;
                blinkTimer = 2.3f + Mathf.Repeat(Mathf.Abs(clock * 1.73f + seed * 1.91f), 2.8f);
            }
            float blinkClose = 0f;
            if (blinkTimeLeft > 0f)
            {
                blinkTimeLeft = Mathf.Max(0f, blinkTimeLeft - dt);
                float u = 1f - (blinkTimeLeft / blinkDuration);
                blinkClose = u < 0.4f ? Mathf.Sin((u / 0.4f) * Mathf.PI * 0.5f) : Mathf.Cos(((u - 0.4f) / 0.6f) * Mathf.PI * 0.5f);
            }

            // Eyeball gaze tracking
            saccadeTimer -= dt;
            if (saccadeTimer <= 0f)
            {
                saccadeTimer = 0.8f + Mathf.Repeat(Mathf.Abs(clock * 1.91f + seed * 3.7f), 1.8f);
                float amp = lookWorldPos.HasValue ? 2.2f : 6.0f;
                saccadeYaw = Mathf.Sin(clock * 6.7f + seed) * amp;
                saccadePitch = Mathf.Cos(clock * 5.3f + seed) * (amp * 0.45f);
            }

            float wantEyeYaw = saccadeYaw;
            float wantEyePitch = saccadePitch;
            if (lookWorldPos.HasValue)
            {
                Vector3 toTgt = lookWorldPos.Value - EyeCenter;
                if (toTgt.sqrMagnitude > 0.04f)
                {
                    Vector3 d = toTgt.normalized;
                    Vector3 headFwd = EyeForward;
                    Vector3 headRight = -head.forward;
                    Vector3 headUp = Vector3.Cross(headFwd, headRight);
                    float fwdDot = Vector3.Dot(d, headFwd);
                    if (fwdDot > 0.05f)
                    {
                        wantEyeYaw = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(d, headRight), fwdDot) * Mathf.Rad2Deg, -20f, 20f) + saccadeYaw * 0.25f;
                        wantEyePitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, headUp), -1f, 1f)) * Mathf.Rad2Deg, -8f, 12f) + saccadePitch * 0.25f;
                    }
                }
            }
            curEyeYaw = Mathf.Lerp(curEyeYaw, wantEyeYaw, expFast);
            curEyePitch = Mathf.Lerp(curEyePitch, wantEyePitch, expFast);
            // Head-space axes are -X up and -Z right. Apply the correction before
            // each eye's own bind orientation, including mirrored rigs.
            Quaternion eyeOff = Quaternion.AngleAxis(-curEyeYaw, Vector3.right) *
                                Quaternion.AngleAxis(-curEyePitch, Vector3.forward);
            if (lEye) lEye.localRotation = eyeOff * lEyeRest;
            if (rEye) rEye.localRotation = eyeOff * rEyeRest;

            float gaze = curEyePitch * 0.00012f;
            float topLidX = Mathf.Lerp(gaze - smShock * 0.0014f + smFocus * 0.0012f, 0.0085f, blinkClose);
            float botLidX = Mathf.Lerp(-smWorry * 0.0008f + smShock * 0.0006f, -0.002f, blinkClose);
            if (lBlinkTop) lBlinkTop.localPosition = lBlinkTopRest + new Vector3(topLidX, 0f, 0f);
            if (rBlinkTop) rBlinkTop.localPosition = rBlinkTopRest + new Vector3(topLidX, 0f, 0f);
            if (lBlinkBot) lBlinkBot.localPosition = lBlinkBotRest + new Vector3(botLidX, 0f, 0f);
            if (rBlinkBot) rBlinkBot.localPosition = rBlinkBotRest + new Vector3(botLidX, 0f, 0f);

            // Eyebrows (-X = UP, +X = furrowed DOWN)
            float inBrowX = -smShock * 0.0052f - smWorry * 0.0028f + smFocus * 0.0032f - stress * 0.003f;
            float outBrowX = -smShock * 0.0040f + smWorry * 0.0022f + smFocus * 0.0020f;
            if (lInBrow) lInBrow.localPosition = lInBrowRest + new Vector3(inBrowX, 0f, -smWorry * 0.0020f - smFocus * 0.0016f);
            if (rInBrow) rInBrow.localPosition = rInBrowRest + new Vector3(inBrowX, 0f,  smWorry * 0.0020f + smFocus * 0.0016f);
            if (lOutBrow) lOutBrow.localPosition = lOutBrowRest + new Vector3(outBrowX, 0f, 0f);
            if (rOutBrow) rOutBrow.localPosition = rOutBrowRest + new Vector3(outBrowX, 0f, 0f);
            if (midBrow) midBrow.localPosition = midBrowRest + new Vector3(smFocus * 0.0026f + smWorry * 0.0018f - smShock * 0.0035f, 0f, 0f);

            // Jaw & lips
            float jawOpenDeg = Mathf.Clamp(smJaw * 11.5f, 0f, 17f);
            if (jaw)
            {
                jaw.localRotation = Quaternion.Euler(0f, 0f, -jawOpenDeg) * jawRest;
                jaw.localPosition = jawRestPos + new Vector3(smJaw * 0.0055f, -smJaw * 0.002f, 0f);
            }
            float cornerDropX = smWorry * 0.0025f - smile * .0045f;
            float cornerOutZ = smSpread * 0.0048f - smPucker * 0.0035f + smile * .0036f;
            if (lCorner) lCorner.localPosition = lCornerRest + new Vector3(cornerDropX, smPucker * 0.003f,  cornerOutZ);
            if (rCorner) rCorner.localPosition = rCornerRest + new Vector3(cornerDropX, smPucker * 0.003f, -cornerOutZ);
            if (uLipMid) uLipMid.localPosition = uLipMidRest + new Vector3(-smJaw * 0.0028f, smPucker * 0.0038f, 0f);
            if (uLipL)   uLipL.localPosition   = uLipLRest   + new Vector3(-smJaw * 0.0020f, smPucker * 0.0028f,  smSpread * 0.0018f);
            if (uLipR)   uLipR.localPosition   = uLipRRest   + new Vector3(-smJaw * 0.0020f, smPucker * 0.0028f, -smSpread * 0.0018f);
            // Lower lip bones are children of MJaw, whose axes differ from the head.
            Quaternion toJaw = jaw ? Quaternion.Inverse(jawRest) : Quaternion.identity;
            if (bLipMid) bLipMid.localPosition = bLipMidRest + toJaw * new Vector3( smJaw * 0.0055f, smPucker * 0.0032f, 0f);
            if (bLipL)   bLipL.localPosition   = bLipLRest   + new Vector3( smJaw * 0.0040f, smPucker * 0.0022f,  smSpread * 0.0016f);
            if (bLipR)   bLipR.localPosition   = bLipRRest   + new Vector3( smJaw * 0.0040f, smPucker * 0.0022f, -smSpread * 0.0016f);
            Vector3 tension = new Vector3(-0.0016f * smWorry - 0.001f * smFocus - smile * .003f, 0.0008f * smSpread, 0f);
            if (lCheek) lCheek.localPosition = lCheekRest + tension;
            if (rCheek) rCheek.localPosition = rCheekRest + tension;
        }
    }
}
