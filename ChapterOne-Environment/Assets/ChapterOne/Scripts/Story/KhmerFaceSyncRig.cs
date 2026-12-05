using UnityEngine;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Shared 22-bone realistic human facial synchronization engine for Bip01 rigs
    /// (Female_Adult_01 & Male_Adult_01) used by KhmerHumanAnimator, MotherNPC, and GroomNPC.
    ///
    /// Verified Bip01 Head local coordinate axes:
    ///   -X = UP   | +X = DOWN
    ///   +Y = FWD  | -Y = BACK
    ///   +Z = LEFT | -Z = RIGHT
    ///
    /// Drives:
    /// - True downward upper-eyelid blinks (+X), double-blinks, turn-triggered blinks, & lower-lid squint (-X).
    /// - Saccadic eyeball gaze tracking leading head turns (world-frame accurate at any head tilt).
    /// - Authentic Duchenne smiles (lifting cheeks, mouth corners, and soft eye crinkle together).
    /// - Expressive 5-bone eyebrows (inner/outer/middle) synced to emotion & speaking emphasis.
    /// - Automatic syllable-paced lip-sync (jaw + upper/lower lips + corners) driven directly by
    ///   ChapterOneNarrative.Instance whenever this character's DialogueSpeaker is speaking.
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
            DialogueSpeaker? dialogueRole,
            Vector3? lookWorldPos,
            float headYawDeg = 0f,
            float ambientTalkWeight = 0f,
            float forceShoutWeight = 0f,
            bool snapImmediate = false)
        {
            if (!cached || !head) return;

            float expFast = snapImmediate ? 1f : (1f - Mathf.Exp(-18f * dt));
            float expExpr = snapImmediate ? 1f : (1f - Mathf.Exp(-6.5f * dt));
            float expLip  = snapImmediate ? 1f : (1f - Mathf.Exp(-24f * dt));

            // 1. Check automatic dialogue lip-sync from ChapterOneNarrative.Instance
            float speechJaw = 0f;
            float speechSpread = 0f;
            float speechPucker = 0f;
            float speechBrowPulse = 0f;
            bool isSpeakingDialogue = false;

            var narrative = ChapterOneNarrative.Instance;
            if (narrative != null && narrative.IsPlaying && dialogueRole.HasValue &&
                narrative.CurrentLine.speaker == dialogueRole.Value &&
                !string.IsNullOrEmpty(narrative.CurrentLine.text))
            {
                isSpeakingDialogue = true;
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
                    speechJaw = Mathf.Lerp(speechJaw * 0.35f, Mathf.Clamp01(amp * 1.15f), 0.72f);
                    speechBrowPulse = Mathf.Max(speechBrowPulse, amp * 0.45f);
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

            if (forceShoutWeight > 0.01f)
            {
                float shoutWave = 0.55f + 0.45f * Mathf.Sin(clock * 10.2f);
                speechJaw = Mathf.Max(speechJaw, forceShoutWeight * shoutWave * 1.15f);
                speechSpread = Mathf.Max(speechSpread, forceShoutWeight * 0.40f);
                speechBrowPulse = Mathf.Max(speechBrowPulse, forceShoutWeight * 0.85f);
            }

            // 2. Smooth emotional weights (warm Duchenne smile, serene reverence, anxious furrow)
            float targetSmile = 0f;
            float targetWorry = 0f;
            float targetRev   = 0f;
            switch (emotion)
            {
                case KhmerEmotion.Joyful:
                    targetSmile = 0.78f + 0.14f * Mathf.Sin(clock * 0.85f + seed);
                    break;
                case KhmerEmotion.Neutral:
                    targetSmile = 0.24f + 0.08f * Mathf.Sin(clock * 0.55f + seed);
                    break;
                case KhmerEmotion.Reverent:
                    targetSmile = 0.28f;
                    targetRev = 0.85f;
                    break;
                case KhmerEmotion.Puzzled:
                    targetWorry = 0.38f;
                    break;
                case KhmerEmotion.Uneasy:
                    targetWorry = 0.62f;
                    break;
                case KhmerEmotion.Worried:
                    targetWorry = 0.92f;
                    break;
                case KhmerEmotion.Entranced:
                    targetSmile = 0.05f;
                    targetRev = 0.30f;
                    break;
            }
            if (isSpeakingDialogue && targetWorry < 0.3f)
                targetSmile = Mathf.Max(targetSmile, 0.35f);

            smoothedSmile     = Mathf.Lerp(smoothedSmile, targetSmile, expExpr);
            smoothedWorry     = Mathf.Lerp(smoothedWorry, targetWorry, expExpr);
            smoothedReverence = Mathf.Lerp(smoothedReverence, targetRev, expExpr);
            smoothedJaw       = Mathf.Lerp(smoothedJaw, speechJaw, expLip);
            smoothedSpread    = Mathf.Lerp(smoothedSpread, speechSpread, expLip);
            smoothedPucker    = Mathf.Lerp(smoothedPucker, speechPucker, expLip);

            // 3. Natural Blinking (+X = DOWN in Bip01 Head space!) + Turn-Triggered Blinks + Double-Blinks
            float headTurnVelocity = Mathf.Abs(headYawDeg - prevHeadYaw) / Mathf.Max(0.001f, dt);
            prevHeadYaw = headYawDeg;

            float blinkRate = emotion == KhmerEmotion.Entranced ? 0.32f
                            : (emotion == KhmerEmotion.Uneasy ? 0.65f : 1.0f);
            blinkTimer -= dt * blinkRate;
            if ((blinkTimer <= 0f || (headTurnVelocity > 55f && blinkTimer < 1.8f && blinkTimeLeft <= 0f)) && !snapImmediate)
            {
                blinkDuration = emotion == KhmerEmotion.Entranced ? 0.22f : 0.135f;
                blinkTimeLeft = blinkDuration;
                if (pendingDoubleBlink)
                {
                    pendingDoubleBlink = false;
                    blinkTimer = 2.4f + Mathf.Repeat(Mathf.Abs(clock * 1.37f + seed * 2.13f), 3.2f);
                }
                else
                {
                    bool doDouble = Mathf.Repeat(Mathf.Abs(clock * 3.17f + seed), 1f) < 0.16f && emotion != KhmerEmotion.Entranced;
                    pendingDoubleBlink = doDouble;
                    blinkTimer = doDouble ? 0.24f : (2.3f + Mathf.Repeat(Mathf.Abs(clock * 1.73f + seed * 1.91f), 3.1f));
                }
            }

            float blinkClose = smoothedReverence * 0.34f;
            if (blinkTimeLeft > 0f)
            {
                blinkTimeLeft = Mathf.Max(0f, blinkTimeLeft - dt);
                float u = 1f - (blinkTimeLeft / Mathf.Max(0.01f, blinkDuration));
                // Fast natural downward snap (first 40%) and slightly softer upward open (last 60%)
                float wave = u < 0.40f
                    ? Mathf.Sin((u / 0.40f) * Mathf.PI * 0.5f)
                    : Mathf.Cos(((u - 0.40f) / 0.60f) * Mathf.PI * 0.5f);
                blinkClose = Mathf.Max(blinkClose, wave);
            }

            // 4. Saccadic Eyeball Tracking (Eyes lead head turns, micro-saccades keep gaze alive!)
            saccadeTimer -= dt;
            if (saccadeTimer <= 0f)
            {
                saccadeTimer = 0.85f + Mathf.Repeat(Mathf.Abs(clock * 1.91f + seed * 4.1f), 2.1f);
                float hRand = Mathf.Sin(clock * 7.3f + seed * 11.7f);
                float vRand = Mathf.Cos(clock * 5.9f + seed * 8.3f);
                float amp = emotion == KhmerEmotion.Entranced ? 1.2f : (lookWorldPos.HasValue ? 2.6f : 7.5f);
                saccadeYaw = hRand * amp;
                saccadePitch = vRand * (amp * 0.45f);
            }

            // Head world orthonormal frame: -head.right = UP, +head.up = FWD, -head.forward = RIGHT
            Vector3 headUp    = -head.right;
            Vector3 headFwd   =  head.up;
            Vector3 headRight = -head.forward;

            float wantEyeYaw = saccadeYaw;
            float wantEyePitch = saccadePitch + smoothedReverence * 4.5f;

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
                        // Compensate for Bip01 Head's natural -8.5 deg forward-tilt rest axis so straight-ahead gaze stays dead-center!
                        float targetPitch = -Mathf.Atan2(upDot, Mathf.Sqrt(fwdDot * fwdDot + rightDot * rightDot)) * Mathf.Rad2Deg + 8.2f;
                        wantEyeYaw   = Mathf.Clamp(targetYaw, -20f, 20f) + saccadeYaw * 0.30f;
                        wantEyePitch = Mathf.Clamp(targetPitch, -5.5f, 9.5f) + saccadePitch * 0.30f;
                    }
                }
            }

            curEyeYaw   = Mathf.Lerp(curEyeYaw, wantEyeYaw, expFast);
            curEyePitch = Mathf.Lerp(curEyePitch, wantEyePitch, expFast);

            // Eyelids follow vertical gaze slightly (classic human oculomotor realism!)
            float lidGazeFollow = Mathf.Clamp(curEyePitch / 16f, -0.35f, 0.50f) * 0.25f;
            float upperLidClose = Mathf.Clamp(blinkClose + lidGazeFollow - smoothedWorry * 0.10f, -0.18f, 1.05f);
            float lowerLidLift  = Mathf.Clamp01(smoothedSmile * 0.52f + blinkClose * 0.24f + smoothedWorry * 0.14f);

            // Apply eyelids (+X = DOWN, -X = UP, +Y = slightly forward over eyeball curve)
            Vector3 topOff = new Vector3( 0.0068f * upperLidClose, 0.0010f * Mathf.Max(0f, upperLidClose), 0f);
            Vector3 botOff = new Vector3(-0.0028f * lowerLidLift,  0.0005f * lowerLidLift, 0f);
            if (lBlinkTop) lBlinkTop.localPosition = lBlinkTopRest + topOff;
            if (rBlinkTop) rBlinkTop.localPosition = rBlinkTopRest + topOff;
            if (lBlinkBot) lBlinkBot.localPosition = lBlinkBotRest + botOff;
            if (rBlinkBot) rBlinkBot.localPosition = rBlinkBotRest + botOff;

            // Apply eyeballs via exact head-frame world delta (100% immune to rig Euler conventions)
            Quaternion eyeWorldDelta = Quaternion.AngleAxis(curEyeYaw, headUp) * Quaternion.AngleAxis(curEyePitch, headRight);
            Quaternion eyeLocalDelta = Quaternion.Inverse(head.rotation) * eyeWorldDelta * head.rotation;
            if (lEye) lEye.localRotation = eyeLocalDelta * lEyeRest;
            if (rEye) rEye.localRotation = eyeLocalDelta * rEyeRest;

            // 5. Expressive Eyebrows (-X = UP, +X = DOWN, +Z = LEFT, -Z = RIGHT)
            float browRaise = smoothedSmile * 0.0018f + speechBrowPulse * 0.0032f;
            float innerLift = browRaise + smoothedWorry * 0.0038f - smoothedReverence * 0.0010f;
            float outerLift = browRaise - smoothedWorry * 0.0018f - smoothedReverence * 0.0010f;
            float browPinch = smoothedWorry * 0.0024f;

            if (lInBrow)  lInBrow.localPosition  = lInBrowRest  + new Vector3(-innerLift, 0f, -browPinch);
            if (rInBrow)  rInBrow.localPosition  = rInBrowRest  + new Vector3(-innerLift, 0f,  browPinch);
            if (lOutBrow) lOutBrow.localPosition = lOutBrowRest + new Vector3(-outerLift, 0f, 0f);
            if (rOutBrow) rOutBrow.localPosition = rOutBrowRest + new Vector3(-outerLift, 0f, 0f);
            if (midBrow)  midBrow.localPosition  = midBrowRest  + new Vector3(-browRaise * 0.5f + smoothedWorry * 0.0022f, 0f, 0f);

            // 6. Cheeks & Mouth Corners (Duchenne smile warmth + worry/speech modulation)
            float cheekLift = smoothedSmile * 0.0044f;
            if (lCheek) lCheek.localPosition = lCheekRest + new Vector3(-cheekLift, 0.0014f * smoothedSmile,  0.0016f * smoothedSmile);
            if (rCheek) rCheek.localPosition = rCheekRest + new Vector3(-cheekLift, 0.0014f * smoothedSmile, -0.0016f * smoothedSmile);

            float cornerUp   = smoothedSmile * 0.0048f - smoothedWorry * 0.0024f - smoothedJaw * 0.0012f;
            float cornerWide = smoothedSmile * 0.0042f + smoothedSpread * 0.0034f - smoothedPucker * 0.0036f;
            float cornerBack = -smoothedSmile * 0.0022f + smoothedPucker * 0.0028f;
            if (lCorner) lCorner.localPosition = lCornerRest + new Vector3(-cornerUp, cornerBack,  cornerWide);
            if (rCorner) rCorner.localPosition = rCornerRest + new Vector3(-cornerUp, cornerBack, -cornerWide);

            // 7. Jaw & Lips (Automatic Lip-Sync + Natural Breathing Mouth Seal)
            float jawPitchDeg = Mathf.Clamp(smoothedJaw * 9.0f, 0f, 15f);
            if (jaw)
            {
                Quaternion jawWorldDelta = Quaternion.AngleAxis(jawPitchDeg, headRight);
                Quaternion jawLocalDelta = Quaternion.Inverse(head.rotation) * jawWorldDelta * head.rotation;
                jaw.localRotation = jawLocalDelta * jawRest;
                jaw.localPosition = jawRestPos + new Vector3(smoothedJaw * 0.0038f, -smoothedJaw * 0.0010f, 0f);
            }

            float upperLift = smoothedJaw * 0.0016f + smoothedSmile * 0.0008f;
            float lipFwd    = smoothedPucker * 0.0036f;
            if (uLipMid) uLipMid.localPosition = uLipMidRest + new Vector3(-upperLift, lipFwd, 0f);
            if (uLipL)   uLipL.localPosition   = uLipLRest   + new Vector3(-upperLift * 0.7f, lipFwd * 0.7f, 0f);
            if (uLipR)   uLipR.localPosition   = uLipRRest   + new Vector3(-upperLift * 0.7f, lipFwd * 0.7f, 0f);

            float botDrop = smoothedJaw * 0.0064f;
            if (bLipMid) bLipMid.localPosition = bLipMidRest + new Vector3(botDrop, lipFwd - smoothedJaw * 0.0014f, 0f);
            if (bLipL)   bLipL.localPosition   = bLipLRest   + new Vector3(botDrop * 0.72f, lipFwd * 0.6f, 0f);
            if (bLipR)   bLipR.localPosition   = bLipRRest   + new Vector3(botDrop * 0.72f, lipFwd * 0.6f, 0f);
        }

        /// <summary>
        /// Text-driven syllable viseme estimator: inspects the current character position in the
        /// spoken subtitle line (~13.5 chars/sec natural speech rate) so vowels open the jaw,
        /// bilabial consonants (m/p/b) close the lips, rounded vowels (o/u/w) pucker, and commas/periods pause!
        /// </summary>
        static void EvaluateSpeechViseme(string text, float elapsed, out float jawOpen, out float spread, out float pucker, out float browPulse)
        {
            const float charsPerSec = 13.5f;
            float fIdx = elapsed * charsPerSec;
            int idx = Mathf.FloorToInt(fIdx);
            if (idx >= text.Length)
            {
                jawOpen = spread = pucker = browPulse = 0f;
                return;
            }
            float frac = fIdx - idx;
            float env = Mathf.Sin(Mathf.Clamp01(frac) * Mathf.PI); // Smooth open-close curve per phoneme
            char c = char.ToLowerInvariant(text[idx]);

            jawOpen = 0f;
            spread = 0f;
            pucker = 0f;
            browPulse = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 2.6f));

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
                    jawOpen = 0.04f; // Bilabial lip closure!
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
