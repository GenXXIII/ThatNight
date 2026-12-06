using UnityEngine;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Remastered Resident-Evil-grade 22-bone realistic human facial synchronization engine
    /// for Bip01 rigs (Female_Adult_01 &amp; Male_Adult_01).
    ///
    /// Verified Bip01 Head local coordinate axes:
    ///   -X = UP   | +X = DOWN
    ///   +Y = FWD  | -Y = BACK
    ///   +Z = LEFT | -Z = RIGHT
    ///
    /// Drives:
    /// - Real-time dual-band Khmer voice waveform lip-sync (amplitude + zero-crossing formant brightness)
    ///   with Khmer Unicode &amp; Latin syllable fallback.
    /// - True downward upper-eyelid blinks (+X), double-blinks, turn-triggered blinks &amp; scleral horror widen.
    /// - Saccadic eyeball gaze tracking leading head turns (world-frame accurate at any head tilt).
    /// - Authentic Duchenne smiles, breathless sprinting/searching panting, jaw terror tremor,
    ///   unblinking supernatural trance, and grieving brow furrow.
    /// </summary>
    public sealed class KhmerFaceSyncRig
    {
        Transform head;
        Transform lEye, rEye;
        Transform lBlinkTop, rBlinkTop, lBlinkBot, rBlinkBot;
        Transform lInBrow, rInBrow, lOutBrow, rOutBrow, midBrow;
        Transform lCheek, rCheek;
        Transform lCorner, rCorner;
        Transform uLipMid, uLipL, uLipR;
        Transform bLipMid, bLipL, bLipR;
        Transform jaw;

        Quaternion lEyeRest, rEyeRest, jawRest;
        Vector3 lBlinkTopRest, rBlinkTopRest, lBlinkBotRest, rBlinkBotRest;
        Vector3 lInBrowRest, rInBrowRest, lOutBrowRest, rOutBrowRest, midBrowRest;
        Vector3 lCheekRest, rCheekRest;
        Vector3 lCornerRest, rCornerRest;
        Vector3 uLipMidRest, uLipLRest, uLipRRest;
        Vector3 bLipMidRest, bLipLRest, bLipRRest;
        Vector3 jawRestPos;

        bool cached;
        float seed;
        float blinkTimer = 2.0f;
        float blinkTimeLeft;
        float blinkDuration = 0.14f;
        bool pendingDoubleBlink;

        float saccadeTimer = 1.1f;
        float saccadeYaw;
        float saccadePitch;
        float curEyeYaw;
        float curEyePitch;
        float prevHeadYaw;

        float smoothedSmile;
        float smoothedWorry;
        float smoothedTerror;
        float smoothedTrance;
        float smoothedReverence;
        float smoothedJaw;
        float smoothedSpread;
        float smoothedPucker;
        float speechClock;
        string lastLineText;

        public bool IsCached => cached;

        public void CacheBones(Transform characterRoot, float randomSeed)
        {
            if (cached || !characterRoot) return;
            seed = randomSeed;
            blinkTimer = 1.1f + Mathf.Repeat(Mathf.Abs(seed) * 2.71f, 3.1f);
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

        public void UpdateFace(
            float dt,
            float clock,
            KhmerEmotion emotion,
            DialogueSpeaker dialogueRole,
            Vector3? lookWorldPos,
            float headYawDeg = 0f,
            float ambientTalkWeight = 0f,
            float forceShoutWeight = 0f,
            bool snapImmediate = false,
            float breathlessWeight = 0f)
        {
            var narrative = ChapterOneNarrative.Instance;
            UpdateFace(dt, clock, emotion,
                narrative != null && narrative.IsCurrentSpeaker(dialogueRole),
                lookWorldPos, headYawDeg, ambientTalkWeight, forceShoutWeight,
                snapImmediate, breathlessWeight);
        }

        public void UpdateFace(
            float dt,
            float clock,
            KhmerEmotion emotion,
            bool isSpeakingDialogue,
            Vector3? lookWorldPos,
            float headYawDeg = 0f,
            float ambientTalkWeight = 0f,
            float forceShoutWeight = 0f,
            bool snapImmediate = false,
            float breathlessWeight = 0f)
        {
            if (!cached || !head) return;

            float expFast = snapImmediate ? 1f : (1f - Mathf.Exp(-19f * dt));
            float expExpr = snapImmediate ? 1f : (1f - Mathf.Exp(-7.0f * dt));
            float expLip  = snapImmediate ? 1f : (1f - Mathf.Exp(-28f * dt));

            // 1. Real-time Khmer Voice Audio + Phoneme Lip-Sync
            float speechJaw = 0f;
            float speechSpread = 0f;
            float speechPucker = 0f;
            float speechBrowPulse = 0f;
            var narrative = ChapterOneNarrative.Instance;
            if (isSpeakingDialogue && narrative != null)
            {
                string txt = narrative.CurrentLine.text;
                if (txt != lastLineText)
                {
                    lastLineText = txt;
                    speechClock = 0f;
                }
                speechClock += dt;
                EvaluateSpeechViseme(txt, speechClock, out speechJaw, out speechSpread, out speechPucker, out speechBrowPulse);

                if (narrative.IsVoiceAudioPlaying)
                {
                    float amp = narrative.CurrentVoiceAmplitude;
                    float bright = narrative.CurrentVoiceBrightness;
                    // Open resonant Khmer vowels = high amp + low/mid ZCR -> wide jaw & warm rounded mouth;
                    // Dental/sibilant Khmer consonants = high ZCR -> wider lip spread & controlled jaw!
                    float audioJaw = Mathf.Clamp01(amp * Mathf.Lerp(1.32f, 0.72f, bright));
                    float audioSpread = Mathf.Clamp01(amp * (0.25f + bright * 0.85f));
                    float audioPucker = Mathf.Clamp01(amp * (1f - bright) * (0.55f + 0.35f * Mathf.Sin(speechClock * 6.4f)));

                    speechJaw = amp > 0.025f ? Mathf.Lerp(speechJaw * 0.22f, audioJaw, 0.84f) : 0.01f;
                    speechSpread = Mathf.Lerp(speechSpread, audioSpread, 0.78f);
                    speechPucker = Mathf.Lerp(speechPucker, audioPucker, 0.72f);
                    speechBrowPulse = Mathf.Max(speechBrowPulse * 0.5f, amp * 0.65f);
                }
            }
            else if (ambientTalkWeight > 0.01f)
            {
                float talkBurst = Mathf.SmoothStep(0.15f, 0.85f, 0.5f + 0.5f * Mathf.Sin(clock * 0.72f + seed * 3.1f));
                float syl = Mathf.Max(0f, Mathf.Sin(clock * 11.5f + seed * 5.7f) * 0.65f + Mathf.Sin(clock * 17.3f + seed) * 0.35f);
                speechJaw = syl * talkBurst * ambientTalkWeight * 0.48f;
                speechSpread = 0.20f * talkBurst * ambientTalkWeight;
                speechBrowPulse = talkBurst * ambientTalkWeight * 0.30f;
            }
            else
            {
                lastLineText = null;
            }

            // Breathless sprinting / forest searching open-mouth panting when not actively speaking a line!
            if (!isSpeakingDialogue && breathlessWeight > 0.02f)
            {
                float pant = 0.52f + 0.48f * Mathf.Sin(clock * 7.8f + seed * 2.1f);
                speechJaw = Mathf.Max(speechJaw, breathlessWeight * (0.22f + pant * 0.26f));
                speechSpread = Mathf.Max(speechSpread, breathlessWeight * 0.18f);
            }

            if (forceShoutWeight > 0.01f)
            {
                float shoutWave = 0.62f + 0.38f * Mathf.Sin(clock * 10.6f);
                speechJaw = Mathf.Max(speechJaw, forceShoutWeight * shoutWave * 1.18f);
                speechSpread = Mathf.Max(speechSpread, forceShoutWeight * 0.44f);
                speechBrowPulse = Mathf.Max(speechBrowPulse, forceShoutWeight * 0.90f);
            }

            // 2. Emotional & Resident Evil Horror Micro-Expression Weights
            float targetSmile = 0f;
            float targetWorry = 0f;
            float targetTerror = 0f;
            float targetTrance = 0f;
            float targetRev = 0f;

            switch (emotion)
            {
                case KhmerEmotion.Joyful:
                    targetSmile = 0.80f + 0.14f * Mathf.Sin(clock * 0.85f + seed);
                    break;
                case KhmerEmotion.Neutral:
                    targetSmile = 0.22f + 0.08f * Mathf.Sin(clock * 0.55f + seed);
                    break;
                case KhmerEmotion.Reverent:
                    targetSmile = 0.28f;
                    targetRev = 0.85f;
                    break;
                case KhmerEmotion.Puzzled:
                    targetWorry = 0.42f;
                    break;
                case KhmerEmotion.Uneasy:
                    targetWorry = 0.68f;
                    targetTerror = 0.18f;
                    break;
                case KhmerEmotion.Worried:
                    targetWorry = 0.94f;
                    targetTerror = 0.48f;
                    break;
                case KhmerEmotion.Terrified:
                    targetWorry = 1.0f;
                    targetTerror = 1.0f;
                    break;
                case KhmerEmotion.Entranced:
                    targetTrance = 1.0f;
                    break;
            }
            if (isSpeakingDialogue && targetWorry < 0.3f && targetTrance < 0.2f)
                targetSmile = Mathf.Max(targetSmile, 0.34f);

            smoothedSmile     = Mathf.Lerp(smoothedSmile, targetSmile, expExpr);
            smoothedWorry     = Mathf.Lerp(smoothedWorry, targetWorry, expExpr);
            smoothedTerror    = Mathf.Lerp(smoothedTerror, targetTerror, expExpr);
            smoothedTrance    = Mathf.Lerp(smoothedTrance, targetTrance, expExpr);
            smoothedReverence = Mathf.Lerp(smoothedReverence, targetRev, expExpr);

            // Eerie slack-parted mouth in supernatural trance; trembling jaw quiver in extreme terror!
            float tranceSlack = smoothedTrance * 0.18f;
            float terrorTremor = smoothedTerror > 0.35f ? (Mathf.Sin(clock * 23f + seed) * 0.035f * smoothedTerror) : 0f;
            smoothedJaw    = Mathf.Lerp(smoothedJaw, Mathf.Max(speechJaw, tranceSlack) + terrorTremor, expLip);
            smoothedSpread = Mathf.Lerp(smoothedSpread, speechSpread, expLip);
            smoothedPucker = Mathf.Lerp(smoothedPucker, speechPucker, expLip);

            // 3. Natural Blinking (+X = DOWN in Bip01 Head space) + Unblinking Trance / Wide-Eyed Terror
            float headTurnVelocity = Mathf.Abs(headYawDeg - prevHeadYaw) / Mathf.Max(0.001f, dt);
            prevHeadYaw = headYawDeg;

            float blinkRate = smoothedTrance > 0.5f ? 0.08f
                            : (smoothedTerror > 0.6f ? 1.45f : (emotion == KhmerEmotion.Uneasy ? 0.72f : 1.0f));
            blinkTimer -= dt * blinkRate;
            if ((blinkTimer <= 0f || (headTurnVelocity > 55f && blinkTimer < 1.8f && blinkTimeLeft <= 0f && smoothedTrance < 0.4f)) && !snapImmediate)
            {
                blinkDuration = smoothedTrance > 0.5f ? 0.26f : 0.13f;
                blinkTimeLeft = blinkDuration;
                if (pendingDoubleBlink)
                {
                    pendingDoubleBlink = false;
                    blinkTimer = 2.4f + Mathf.Repeat(Mathf.Abs(clock * 1.37f + seed * 2.13f), 3.2f);
                }
                else
                {
                    bool doDouble = Mathf.Repeat(Mathf.Abs(clock * 3.17f + seed), 1f) < (0.18f + smoothedTerror * 0.16f) && smoothedTrance < 0.3f;
                    pendingDoubleBlink = doDouble;
                    blinkTimer = doDouble ? 0.22f : (2.2f + Mathf.Repeat(Mathf.Abs(clock * 1.73f + seed * 1.91f), 3.0f));
                }
            }

            float blinkClose = smoothedReverence * 0.34f;
            if (blinkTimeLeft > 0f)
            {
                blinkTimeLeft = Mathf.Max(0f, blinkTimeLeft - dt);
                float u = 1f - (blinkTimeLeft / Mathf.Max(0.01f, blinkDuration));
                float wave = u < 0.40f
                    ? Mathf.Sin((u / 0.40f) * Mathf.PI * 0.5f)
                    : Mathf.Cos(((u - 0.40f) / 0.60f) * Mathf.PI * 0.5f);
                blinkClose = Mathf.Max(blinkClose, wave);
            }

            // 4. Saccadic Eyeball Tracking (frozen uncanny stare during Entranced; rapid darting micro-saccades in Terror!)
            saccadeTimer -= dt * (1f + smoothedTerror * 0.85f);
            if (saccadeTimer <= 0f)
            {
                saccadeTimer = 0.78f + Mathf.Repeat(Mathf.Abs(clock * 1.91f + seed * 4.1f), 1.9f);
                float hRand = Mathf.Sin(clock * 7.3f + seed * 11.7f);
                float vRand = Mathf.Cos(clock * 5.9f + seed * 8.3f);
                float amp = smoothedTrance > 0.5f ? 0.35f : (lookWorldPos.HasValue ? (2.4f + smoothedTerror * 2.2f) : 7.2f);
                saccadeYaw = hRand * amp;
                saccadePitch = vRand * (amp * 0.45f);
            }

            Vector3 headUp    = -head.right;
            Vector3 headFwd   =  head.up;
            Vector3 headRight = -head.forward;

            float wantEyeYaw = saccadeYaw;
            float wantEyePitch = saccadePitch + smoothedReverence * 4.5f - smoothedTrance * 2.2f;

            if (lookWorldPos.HasValue)
            {
                Vector3 toTarget = lookWorldPos.Value - head.position;
                if (toTarget.sqrMagnitude > 0.04f)
                {
                    Vector3 d = toTarget.normalized;
                    float fwdDot   = Vector3.Dot(d, headFwd);
                    float rightDot = Vector3.Dot(d, headRight);
                    float upDot    = Vector3.Dot(d, headUp);
                    if (fwdDot > 0.05f)
                    {
                        float targetYaw   = Mathf.Atan2(rightDot, fwdDot) * Mathf.Rad2Deg;
                        float targetPitch = -Mathf.Atan2(upDot, Mathf.Sqrt(fwdDot * fwdDot + rightDot * rightDot)) * Mathf.Rad2Deg + 8.2f;
                        wantEyeYaw   = Mathf.Clamp(targetYaw, -22f, 22f) + saccadeYaw * 0.30f;
                        wantEyePitch = Mathf.Clamp(targetPitch, -6.5f, 10.5f) + saccadePitch * 0.30f;
                    }
                }
            }

            curEyeYaw   = Mathf.Lerp(curEyeYaw, wantEyeYaw, expFast);
            curEyePitch = Mathf.Lerp(curEyePitch, wantEyePitch, expFast);

            // Eyelids: wide scleral horror/trance retraction (-0.22f) vs warm Duchenne eye squint!
            float lidGazeFollow = Mathf.Clamp(curEyePitch / 16f, -0.35f, 0.50f) * 0.25f;
            float horrorEyeWide = (smoothedTerror * 0.18f + smoothedTrance * 0.20f) * (1f - blinkClose);
            float upperLidClose = Mathf.Clamp(blinkClose + lidGazeFollow - horrorEyeWide - smoothedWorry * 0.08f, -0.24f, 1.05f);
            float lowerLidLift  = Mathf.Clamp01(smoothedSmile * 0.54f + blinkClose * 0.24f + smoothedWorry * 0.16f - smoothedTrance * 0.12f);

            Vector3 topOff = new Vector3( 0.0068f * upperLidClose, 0.0010f * Mathf.Max(0f, upperLidClose), 0f);
            Vector3 botOff = new Vector3(-0.0028f * lowerLidLift,  0.0005f * lowerLidLift, 0f);
            if (lBlinkTop) lBlinkTop.localPosition = lBlinkTopRest + topOff;
            if (rBlinkTop) rBlinkTop.localPosition = rBlinkTopRest + topOff;
            if (lBlinkBot) lBlinkBot.localPosition = lBlinkBotRest + botOff;
            if (rBlinkBot) rBlinkBot.localPosition = rBlinkBotRest + botOff;

            Quaternion eyeWorldDelta = Quaternion.AngleAxis(curEyeYaw, headUp) * Quaternion.AngleAxis(curEyePitch, headRight);
            Quaternion eyeLocalDelta = Quaternion.Inverse(head.rotation) * eyeWorldDelta * head.rotation;
            if (lEye) lEye.localRotation = eyeLocalDelta * lEyeRest;
            if (rEye) rEye.localRotation = eyeLocalDelta * rEyeRest;

            // 5. Expressive 5-Bone Eyebrows (grief/terror inner-brow oblique raise & pinch!)
            float browRaise = smoothedSmile * 0.0018f + speechBrowPulse * 0.0034f + smoothedTerror * 0.0016f;
            float innerLift = browRaise + smoothedWorry * 0.0044f - smoothedReverence * 0.0010f;
            float outerLift = browRaise - smoothedWorry * 0.0020f - smoothedReverence * 0.0010f;
            float browPinch = smoothedWorry * 0.0028f + smoothedTerror * 0.0012f;

            if (lInBrow)  lInBrow.localPosition  = lInBrowRest  + new Vector3(-innerLift, 0f, -browPinch);
            if (rInBrow)  rInBrow.localPosition  = rInBrowRest  + new Vector3(-innerLift, 0f,  browPinch);
            if (lOutBrow) lOutBrow.localPosition = lOutBrowRest + new Vector3(-outerLift, 0f, 0f);
            if (rOutBrow) rOutBrow.localPosition = rOutBrowRest + new Vector3(-outerLift, 0f, 0f);
            if (midBrow)  midBrow.localPosition  = midBrowRest  + new Vector3(-browRaise * 0.5f + smoothedWorry * 0.0024f, 0f, 0f);

            // 6. Cheeks & Mouth Corners
            float cheekLift = smoothedSmile * 0.0046f;
            if (lCheek) lCheek.localPosition = lCheekRest + new Vector3(-cheekLift, 0.0014f * smoothedSmile,  0.0016f * smoothedSmile);
            if (rCheek) rCheek.localPosition = rCheekRest + new Vector3(-cheekLift, 0.0014f * smoothedSmile, -0.0016f * smoothedSmile);

            float cornerUp   = smoothedSmile * 0.0050f - smoothedWorry * 0.0028f - smoothedTerror * 0.0016f - smoothedJaw * 0.0012f;
            float cornerWide = smoothedSmile * 0.0044f + smoothedSpread * 0.0038f - smoothedPucker * 0.0038f;
            float cornerBack = -smoothedSmile * 0.0022f + smoothedPucker * 0.0030f;
            if (lCorner) lCorner.localPosition = lCornerRest + new Vector3(-cornerUp, cornerBack,  cornerWide);
            if (rCorner) rCorner.localPosition = rCornerRest + new Vector3(-cornerUp, cornerBack, -cornerWide);

            // 7. Jaw & Lips (Articulated Khmer Lip-Sync + Natural Breathing Seal)
            float jawPitchDeg = Mathf.Clamp(smoothedJaw * 11.2f, 0f, 16.5f);
            if (jaw)
            {
                Quaternion jawWorldDelta = Quaternion.AngleAxis(jawPitchDeg, headRight);
                Quaternion jawLocalDelta = Quaternion.Inverse(head.rotation) * jawWorldDelta * head.rotation;
                jaw.localRotation = jawLocalDelta * jawRest;
                jaw.localPosition = jawRestPos + new Vector3(smoothedJaw * 0.0042f, -smoothedJaw * 0.0012f, 0f);
            }

            float upperLift = smoothedJaw * 0.0018f + smoothedSmile * 0.0009f + smoothedTerror * 0.0008f;
            float lipFwd    = smoothedPucker * 0.0038f;
            if (uLipMid) uLipMid.localPosition = uLipMidRest + new Vector3(-upperLift, lipFwd, 0f);
            if (uLipL)   uLipL.localPosition   = uLipLRest   + new Vector3(-upperLift * 0.72f, lipFwd * 0.72f, 0f);
            if (uLipR)   uLipR.localPosition   = uLipRRest   + new Vector3(-upperLift * 0.72f, lipFwd * 0.72f, 0f);

            float botDrop = smoothedJaw * 0.0068f;
            if (bLipMid) bLipMid.localPosition = bLipMidRest + new Vector3(botDrop, lipFwd - smoothedJaw * 0.0015f, 0f);
            if (bLipL)   bLipL.localPosition   = bLipLRest   + new Vector3(botDrop * 0.74f, lipFwd * 0.62f, 0f);
            if (bLipR)   bLipR.localPosition   = bLipRRest   + new Vector3(botDrop * 0.74f, lipFwd * 0.62f, 0f);
        }

        static void EvaluateSpeechViseme(string text, float elapsed, out float jawOpen, out float spread, out float pucker, out float browPulse)
        {
            const float charsPerSec = 13.8f;
            float fIdx = elapsed * charsPerSec;
            int idx = Mathf.FloorToInt(fIdx);
            if (idx >= text.Length)
            {
                jawOpen = spread = pucker = browPulse = 0f;
                return;
            }
            float frac = fIdx - idx;
            float env = Mathf.Sin(Mathf.Clamp01(frac) * Mathf.PI);
            char raw = text[idx];
            char c = char.ToLowerInvariant(raw);

            jawOpen = 0f;
            spread = 0f;
            pucker = 0f;
            browPulse = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 2.6f));

            // Khmer Unicode range (\u1780..\u17FF)
            if (raw >= '\u1780' && raw <= '\u17FF')
            {
                if (raw == '\u17D4' || raw == '\u17D5') // ។ ៕ Khmer full stops
                {
                    jawOpen = 0.02f;
                }
                else if (raw == '\u1798' || raw == '\u1794' || raw == '\u1796' || raw == '\u1797') // ម ប ព ភ bilabials
                {
                    jawOpen = 0.04f;
                }
                else if (raw == '\u17B6' || raw == '\u17C4' || raw == '\u17C5') // ា ោ ៅ wide vowels
                {
                    jawOpen = 0.86f * (0.45f + 0.55f * env);
                    pucker = raw == '\u17C4' ? 0.65f * env : 0.15f;
                }
                else if (raw >= '\u17B7' && raw <= '\u17BA') // ិ ី ឹ ឺ front vowels
                {
                    jawOpen = 0.48f * env;
                    spread = 0.68f * env;
                }
                else if (raw >= '\u17BB' && raw <= '\u17BD') // ុ ូ ួ rounded vowels
                {
                    jawOpen = 0.62f * env;
                    pucker = 0.78f * env;
                }
                else
                {
                    jawOpen = 0.44f * env;
                    spread = 0.22f * env;
                }
                return;
            }

            switch (c)
            {
                case 'a':
                    jawOpen = 0.88f * (0.45f + 0.55f * env);
                    spread = 0.25f;
                    break;
                case 'e':
                case 'i':
                case 'y':
                    jawOpen = 0.52f * (0.45f + 0.55f * env);
                    spread = 0.68f * env;
                    break;
                case 'o':
                case 'u':
                case 'w':
                    jawOpen = 0.66f * (0.45f + 0.55f * env);
                    pucker = 0.78f * env;
                    break;
                case 'm':
                case 'b':
                case 'p':
                    jawOpen = 0.04f;
                    break;
                case 'f':
                case 'v':
                    jawOpen = 0.18f * env;
                    spread = 0.20f;
                    break;
                case ' ':
                case ',':
                case '.':
                case '!':
                case '?':
                case '—':
                case '-':
                case '"':
                    jawOpen = 0.02f;
                    browPulse = c == '!' || c == '?' ? 0.85f : 0.12f;
                    break;
                default:
                    jawOpen = 0.34f * env;
                    spread = 0.16f * env;
                    break;
            }
        }
    }
}
