using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum KhmerAnimMode
    {
        IdleWarm,
        WalkNatural,
        WalkStairsDown,
        RunStairsDown,
        CarryTrayWalk,
        HoldPkaWalk,
        ClapCheer,
        RomvongDance,
        SaravanDance,
        HappyPartyDance,
        SampeahBow,
        KneelSampeah,
        SeatedChairCalm,
        SeatedDining,
        GaatSahCut,
        TeaPourOffer,
        PopilPass,
        WristTieBless,
        RingCakeExchange,
        McSpeech,
        NecklaceTouch,
        BlessingReach,
        DesperateCall,
        JumpLeap,
        SprintRun,
        SearchFlashlight
    }

    public enum KhmerEmotion
    {
        Neutral,
        Joyful,
        Reverent,
        Puzzled,
        Uneasy,
        Entranced,
        Worried
    }

    /// <summary>
    /// Full-body biomechanical procedural human animator for 82-bone Bip01 characters
    /// (Young Khmer Bride, Groom, Mother, and 10+ realistic Khmer wedding guests).
    ///
    /// Built around real human locomotion physics:
    /// - Immutable standing skeleton rest pose (immune to cloning Mother while seated).
    /// - Velocity-locked stride phase (advances from true world displacement so feet never ice-skate
    ///   and smoothly decelerates to a natural weight-shifted stop when movement slows).
    /// - Walking: true 60/40 stance-swing asymmetry, double-peak knee curve (heel-strike shock
    ///   absorption + deep swing clearance), pelvis vault HIGHEST at mid-stance, lateral weight shift
    ///   over the planted foot, Trendelenburg hip drop, ribcage counter-twist, clavicle + phase-lagged
    ///   elbow/wrist swing, ankle heel-strike -> flat -> toe-off + Toe0 flex, and head stabilization.
    /// - Running / Sprinting: true spring-mass bounce (pelvis LOWEST at mid-stance impact, HIGHEST in
    ///   aerial flight), athletic forward lean, high knee drive + deep heel-to-glute fold, 90 deg
    ///   chin-to-hip elbow pump, turn banking into corners, and loose running fists.
    /// - Jumping: 4-phase anticipation crouch -> explosive takeoff -> airborne tuck -> heavy landing.
    /// - Khmer Ceremonies & Romvong: authentic Sampeah flat palms, graceful arched Kbach dance fingers,
    ///   figure-8 Romvong wrist/elbow waves synced to the bass beat, and natural periodic eye blinks.
    /// </summary>
    public sealed class KhmerHumanAnimator : MonoBehaviour
    {
        public KhmerAnimMode mode = KhmerAnimMode.IdleWarm;
        public KhmerEmotion emotion = KhmerEmotion.Neutral;
        public float phaseOffset;
        public float jumpProgress;
        public bool isMale;
        public bool dignifiedGait;
        public Transform lookTarget;
        public Vector3? lookWorldPos;
        /// <summary>Optional gentle hand-holding world target (e.g., Mother holding Bopha's hand while walking).</summary>
        public Transform holdLeftHandTarget;
        public Transform holdRightHandTarget;

        /// <summary>Optional speed override when caller wants fixed cadence; 0 = auto velocity-locked.</summary>
        public float forcedSpeed;

        KhmerAnimMode lastAppliedMode = KhmerAnimMode.IdleWarm;
        float modeBlendTimer = 1f;

        Transform pelvis, spine, spine1, spine2, neck, head;
        Transform lClavicle, rClavicle;
        Transform lUpperArm, rUpperArm, lForearm, rForearm, lHand, rHand;
        Transform lThigh, rThigh, lCalf, rCalf, lFoot, rFoot, lToe, rToe;
        Transform lBlinkTop, rBlinkTop, jawBone;

        Transform[] lFingers;
        Transform[] rFingers;
        Quaternion[] lFingerRests;
        Quaternion[] rFingerRests;
        Transform lThumb, rThumb;
        Quaternion lThumbRest, rThumbRest;

        Vector3 pelvisRestPos;
        Quaternion pelvisRest, spineRest, spine1Rest, spine2Rest, neckRest, headRest;
        Quaternion lClavRest, rClavRest;
        Quaternion lUpperRest, rUpperRest, lForeRest, rForeRest, lHandRest, rHandRest;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest, lFootRest, rFootRest, lToeRest, rToeRest;
        Vector3 lBlinkRestPos, rBlinkRestPos;
        Quaternion jawRest;

        Vector3 curPelvisOff;
        Vector3 prevWorldPos;
        Vector3 prevForward;
        float smoothedSpeed;
        float smoothedTurnRate;
        float gaitPhase;
        float animClock;
        float blinkTimer;
        float blinkDur;
        float personalCadence = 1f;
        float personalEnergy = 1f;
        bool initialized;
        bool hasPrevTransform;

        public Transform RightHandBone => rHand;
        public Transform LeftHandBone => lHand;
        public Transform HeadBone => head;

        public void Initialize(bool maleRig, float phase)
        {
            isMale = maleRig;
            phaseOffset = phase;
            // Subtle per-person organic variation so crowds never move like synchronized clones
            personalCadence = 0.94f + Mathf.Repeat(phase * 0.37f, 0.13f);
            personalEnergy  = 0.92f + Mathf.Repeat(phase * 0.61f, 0.17f);
            gaitPhase = phase * 2.1f;
            blinkTimer = 1.2f + Mathf.Repeat(phase * 2.9f, 3.2f);
            CacheBones();
        }

        public void ResetMotionTracking()
        {
            prevWorldPos = transform.position;
            prevForward = transform.forward;
            smoothedTurnRate = 0f;
            hasPrevTransform = true;
            // Pre-warm locomotion speed based on active mode so characters NEVER freeze/slide
            // at the start of a walking or running shot ("camera moves then character runs" glitch)!
            switch (mode)
            {
                case KhmerAnimMode.WalkNatural:
                case KhmerAnimMode.CarryTrayWalk:
                case KhmerAnimMode.HoldPkaWalk:
                case KhmerAnimMode.WalkStairsDown:
                    smoothedSpeed = 1.25f;
                    break;
                case KhmerAnimMode.RunStairsDown:
                    smoothedSpeed = 2.8f;
                    break;
                case KhmerAnimMode.SprintRun:
                    smoothedSpeed = 4.6f;
                    break;
                case KhmerAnimMode.SearchFlashlight:
                    smoothedSpeed = 2.4f;
                    break;
                default:
                    smoothedSpeed = 0f;
                    break;
            }
            lastAppliedMode = mode;
            modeBlendTimer = 1f;
        }

        void Awake()
        {
            CacheBones();
        }

        void CacheBones()
        {
            if (initialized) return;
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                switch (tr.name)
                {
                    case "Bip01":             pelvis = tr; break;
                    case "Bip01 Spine":       spine = tr; break;
                    case "Bip01 Spine1":      spine1 = tr; break;
                    case "Bip01 Spine2":      spine2 = tr; break;
                    case "Bip01 Neck":        neck = tr; break;
                    case "Bip01 Head":        head = tr; break;
                    case "Bip01 L Clavicle":  lClavicle = tr; break;
                    case "Bip01 R Clavicle":  rClavicle = tr; break;
                    case "Bip01 L UpperArm":  lUpperArm = tr; break;
                    case "Bip01 R UpperArm":  rUpperArm = tr; break;
                    case "Bip01 L Forearm":   lForearm = tr; break;
                    case "Bip01 R Forearm":   rForearm = tr; break;
                    case "Bip01 L Hand":      lHand = tr; break;
                    case "Bip01 R Hand":      rHand = tr; break;
                    case "Bip01 L Thigh":     lThigh = tr; break;
                    case "Bip01 R Thigh":     rThigh = tr; break;
                    case "Bip01 L Calf":      lCalf = tr; break;
                    case "Bip01 R Calf":      rCalf = tr; break;
                    case "Bip01 L Foot":      lFoot = tr; break;
                    case "Bip01 R Foot":      rFoot = tr; break;
                    case "Bip01 L Toe0":      lToe = tr; break;
                    case "Bip01 R Toe0":      rToe = tr; break;
                    case "Bip01 LEyeBlinkTop": lBlinkTop = tr; break;
                    case "Bip01 REyeBlinkTop": rBlinkTop = tr; break;
                    case "Bip01 MJaw":        jawBone = tr; break;
                }
            }

            // IMMUTABLE standing rest pose matching Female_Adult_01.fbx & Male_Adult_01.fbx
            // Crucial: NEVER read pelvis/spine from a cloned Mother who might currently be seated!
            float malePelvisY = (pelvis && pelvis.localPosition.y > 0.86f && pelvis.localPosition.y < 1.08f)
                ? pelvis.localPosition.y
                : 0.965f;
            pelvisRestPos = new Vector3(0f, isMale ? malePelvisY : 0.92329f, 0f);
            pelvisRest    = new Quaternion(-0.5f, 0.5f, 0.5f, 0.5f);
            spineRest     = new Quaternion(0f, 0f, 0.01090f, 0.99994f);
            spine1Rest    = new Quaternion(0f, 0f, 0.04302f, 0.99907f);
            spine2Rest    = new Quaternion(0f, 0f, 0.02614f, 0.99966f);
            neckRest      = new Quaternion(0f, 0f, -0.19071f, 0.98165f);
            headRest      = Quaternion.identity;

            lClavRest  = lClavicle ? lClavicle.localRotation : Quaternion.identity;
            rClavRest  = rClavicle ? rClavicle.localRotation : Quaternion.identity;

            // Relaxed arms-down standing rest rotations for Bip01 UpperArm (FBX bind pose is T-pose)
            lUpperRest = Quaternion.Euler(5.35f, 277.5f, 354.74f);
            rUpperRest = Quaternion.Euler(354.65f, 82.5f, 354.74f);
            lForeRest  = new Quaternion(0f, 0f, 0.20290f, 0.97920f);
            rForeRest  = new Quaternion(0f, 0f, 0.20290f, 0.97920f);
            lHandRest  = new Quaternion(-0.67395f, -0.09312f, -0.06877f, 0.72966f);
            rHandRest  = new Quaternion(0.67395f, 0.09312f, -0.06877f, 0.72966f);

            lThighRest = new Quaternion(0.04547f, 0.98888f, 0.13938f, 0.02488f);
            rThighRest = new Quaternion(0.04547f, 0.98888f, -0.13937f, -0.02488f);
            lCalfRest  = new Quaternion(0f, 0f, 0.00055f, 1f);
            rCalfRest  = new Quaternion(0f, 0f, 0.00055f, 1f);
            lFootRest  = new Quaternion(0.01478f, 0.02790f, -0.04091f, 0.99866f);
            rFootRest  = new Quaternion(-0.01478f, -0.02790f, -0.04091f, 0.99866f);
            lToeRest   = lToe ? lToe.localRotation : Quaternion.identity;
            rToeRest   = rToe ? rToe.localRotation : Quaternion.identity;

            if (lBlinkTop) lBlinkRestPos = lBlinkTop.localPosition;
            if (rBlinkTop) rBlinkRestPos = rBlinkTop.localPosition;
            if (jawBone) jawRest = jawBone.localRotation;

            // Cache all 10 articulated fingers for lifelike hands (fists when sprinting, arched Kbach in Romvong, flat in Sampeah)
            string[] lNames = { "Bip01 L Finger1", "Bip01 L Finger2", "Bip01 L Finger3", "Bip01 L Finger4", "Bip01 L Finger11", "Bip01 L Finger21", "Bip01 L Finger31", "Bip01 L Finger41" };
            string[] rNames = { "Bip01 R Finger1", "Bip01 R Finger2", "Bip01 R Finger3", "Bip01 R Finger4", "Bip01 R Finger11", "Bip01 R Finger21", "Bip01 R Finger31", "Bip01 R Finger41" };
            lFingerRests = new[]
            {
                new Quaternion(0.0319f, 0.0344f, -0.0258f, 0.9986f),
                new Quaternion(-0.1184f, 0.0782f, -0.0784f, 0.9868f),
                new Quaternion(-0.1389f, 0.0715f, -0.0891f, 0.9837f),
                new Quaternion(-0.2908f, 0.1116f, -0.1872f, 0.9316f),
                new Quaternion(0f, 0f, -0.1048f, 0.9945f),
                new Quaternion(0f, 0f, -0.0642f, 0.9979f),
                new Quaternion(0f, 0f, -0.0940f, 0.9956f),
                new Quaternion(0f, 0f, -0.0490f, 0.9988f),
            };
            rFingerRests = new[]
            {
                new Quaternion(-0.0319f, -0.0344f, -0.0258f, 0.9986f),
                new Quaternion(0.1184f, -0.0782f, -0.0784f, 0.9868f),
                new Quaternion(0.1389f, -0.0715f, -0.0891f, 0.9837f),
                new Quaternion(0.2908f, -0.1116f, -0.1872f, 0.9316f),
                new Quaternion(0f, 0f, -0.1048f, 0.9945f),
                new Quaternion(0f, 0f, -0.0642f, 0.9979f),
                new Quaternion(0f, 0f, -0.0940f, 0.9956f),
                new Quaternion(0f, 0f, -0.0490f, 0.9988f),
            };
            lFingers = new Transform[lNames.Length];
            rFingers = new Transform[rNames.Length];
            for (int i = 0; i < lNames.Length; i++)
            {
                lFingers[i] = FindDeep(transform, lNames[i]);
                rFingers[i] = FindDeep(transform, rNames[i]);
            }
            lThumb = FindDeep(transform, "Bip01 L Finger0");
            rThumb = FindDeep(transform, "Bip01 R Finger0");
            lThumbRest = new Quaternion(0.7068f, -0.3075f, 0.0160f, 0.6368f);
            rThumbRest = new Quaternion(-0.7068f, 0.3075f, 0.0160f, 0.6368f);

            prevWorldPos = transform.position;
            prevForward = transform.forward;
            hasPrevTransform = true;
            initialized = true;
        }

        static Transform FindDeep(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), targetName);
                if (found) return found;
            }
            return null;
        }

        void LateUpdate()
        {
            if (!initialized) CacheBones();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0.00001f) return;

            animClock += dt;
            float t = animClock + phaseOffset;

            // Measure real ground velocity & turn rate every frame so footsteps lock to ground movement!
            if (!hasPrevTransform)
            {
                prevWorldPos = transform.position;
                prevForward = transform.forward;
                hasPrevTransform = true;
            }
            Vector3 delta = transform.position - prevWorldPos;
            delta.y = 0f;
            float rawSpeed = delta.magnitude / dt;
            // Ignore sudden teleports between shots (> 14 m/s in a single frame)
            if (rawSpeed > 14f) rawSpeed = smoothedSpeed;

            float yawDelta = Vector3.SignedAngle(prevForward, transform.forward, Vector3.up);
            float rawTurn = Mathf.Clamp(yawDelta / dt, -260f, 260f);

            prevWorldPos = transform.position;
            prevForward = transform.forward;

            float velDamp = 1f - Mathf.Exp(-10f * dt);
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, forcedSpeed > 0.01f ? forcedSpeed : rawSpeed, velDamp);
            smoothedTurnRate = Mathf.Lerp(smoothedTurnRate, rawTurn, velDamp);

            if (mode != lastAppliedMode)
            {
                lastAppliedMode = mode;
                modeBlendTimer = 0f;
            }
            modeBlendTimer = Mathf.Min(1f, modeBlendTimer + dt * 2.4f);
            float transitionEase = Mathf.Lerp(5.8f, 13.5f, Mathf.SmoothStep(0f, 1f, modeBlendTimer));
            float damp = 1f - Mathf.Exp(-transitionEase * dt);

            switch (mode)
            {
                case KhmerAnimMode.IdleWarm:
                    ApplyIdleWarm(t, damp);
                    break;
                case KhmerAnimMode.WalkNatural:
                    ApplyHumanWalk(t, dt, damp, carryingTray: false, holdingPka: false);
                    break;
                case KhmerAnimMode.WalkStairsDown:
                    ApplyStairDescent(t, dt, damp, urgentRun: false);
                    break;
                case KhmerAnimMode.RunStairsDown:
                    ApplyStairDescent(t, dt, damp, urgentRun: true);
                    break;
                case KhmerAnimMode.CarryTrayWalk:
                    ApplyHumanWalk(t, dt, damp, carryingTray: true, holdingPka: false);
                    break;
                case KhmerAnimMode.HoldPkaWalk:
                    ApplyHumanWalk(t, dt, damp, carryingTray: false, holdingPka: true);
                    break;
                case KhmerAnimMode.ClapCheer:
                    ApplyClapCheer(t, damp);
                    break;
                case KhmerAnimMode.RomvongDance:
                    ApplyRomvongDance(t, dt, damp);
                    break;
                case KhmerAnimMode.SaravanDance:
                    ApplySaravanDance(t, damp);
                    break;
                case KhmerAnimMode.HappyPartyDance:
                    ApplyHappyPartyDance(t, damp);
                    break;
                case KhmerAnimMode.SampeahBow:
                    ApplySampeahBow(t, damp);
                    break;
                case KhmerAnimMode.KneelSampeah:
                    ApplyKneelSampeah(t, damp);
                    break;
                case KhmerAnimMode.SeatedChairCalm:
                    ApplySeatedChairCalm(t, damp);
                    break;
                case KhmerAnimMode.SeatedDining:
                    ApplySeatedDining(t, damp);
                    break;
                case KhmerAnimMode.GaatSahCut:
                    ApplyGaatSahCut(t, damp);
                    break;
                case KhmerAnimMode.TeaPourOffer:
                    ApplyTeaPourOffer(t, damp);
                    break;
                case KhmerAnimMode.PopilPass:
                    ApplyPopilPass(t, damp);
                    break;
                case KhmerAnimMode.WristTieBless:
                    ApplyWristTieBless(t, damp);
                    break;
                case KhmerAnimMode.RingCakeExchange:
                    ApplyRingCakeExchange(t, damp);
                    break;
                case KhmerAnimMode.McSpeech:
                    ApplyMcSpeech(t, damp);
                    break;
                case KhmerAnimMode.NecklaceTouch:
                    ApplyNecklaceTouch(t, damp);
                    break;
                case KhmerAnimMode.BlessingReach:
                    ApplyBlessingReach(t, damp);
                    break;
                case KhmerAnimMode.DesperateCall:
                    ApplyDesperateCall(t, damp);
                    break;
                case KhmerAnimMode.JumpLeap:
                    ApplyHumanJump(jumpProgress, damp);
                    break;
                case KhmerAnimMode.SprintRun:
                    ApplyHumanRun(t, dt, damp, holdingFlashlight: false);
                    break;
                case KhmerAnimMode.SearchFlashlight:
                    ApplyHumanRun(t, dt, damp, holdingFlashlight: true);
                    break;
            }

            // Optional tender hand-holding overlay (e.g., Mother holding Bopha's hand down the stairs & carpet!)
            if (holdLeftHandTarget && lUpperArm && lForearm && lHand)
            {
                Vector3 tgt = holdLeftHandTarget.position;
                Vector3 elbowHint = lUpperArm.position - transform.up * 0.24f - transform.right * 0.14f - transform.forward * 0.04f;
                Vector3 fDir = (tgt - lForearm.position).normalized;
                SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, tgt, elbowHint, palmNormalWorld: transform.right, fingerDirWorld: fDir, damp: damp);
            }
            if (holdRightHandTarget && rUpperArm && rForearm && rHand)
            {
                Vector3 tgt = holdRightHandTarget.position;
                Vector3 elbowHint = rUpperArm.position - transform.up * 0.24f + transform.right * 0.14f - transform.forward * 0.04f;
                Vector3 fDir = (tgt - rForearm.position).normalized;
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, tgt, elbowHint, palmNormalWorld: -transform.right, fingerDirWorld: fDir, damp: damp);
            }

            ApplyNaturalEyeBlink(dt);
        }

        // =========================================================================
        // 1. REALISTIC HUMAN STANDING IDLE (WEIGHT SHIFT + BREATHING + MICRO-GLANCES)
        // =========================================================================
        void ApplyIdleWarm(float t, float damp)
        {
            float breath = Mathf.Sin(t * 1.65f * personalCadence);
            float shift  = Mathf.Sin(t * 0.48f);
            float glance = Mathf.Sin(t * 0.42f + 1.3f) * 14f + Mathf.Sin(t * 1.13f) * 3.5f;
            float nod    = Mathf.Sin(t * 0.95f) * 3.5f;

            // Real humans subtly rest weight onto one hip (contrapposto stance) rather than standing symmetrically rigid!
            BlendPelvis(new Vector3(shift * 0.026f, breath * 0.004f - Mathf.Abs(shift) * 0.008f, 0f),
                        1.5f, shift * 4.5f, -shift * 2.2f, damp);
            BlendBone(spine, spineRest, 1.5f + breath * 0.9f, -shift * 3.2f, shift * 2.0f, damp);
            BlendBone(spine1, spine1Rest, 1.2f + breath * 0.8f, shift * 1.8f, shift * 0.8f, damp);
            BlendBone(spine2, spine2Rest, 1.0f + breath * 0.7f, shift * 2.5f, -shift * 0.8f, damp);
            BlendBone(neck, neckRest, nod * 0.4f, glance * 0.35f, -shift * 1.2f, damp);
            ApplyHeadLook(nod * 0.6f, glance * 0.65f, damp);

            // Subtle breathing clavicle rise
            BlendBone(lClavicle, lClavRest, 0f, 0f, -breath * 1.6f, damp);
            BlendBone(rClavicle, rClavRest, 0f, 0f,  breath * 1.6f, damp);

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
            BlendBone(rHand, rHandRest, 4f, 0f,  4f, damp);
            BlendFingers(curlDeg: 18f, damp: damp);

            // Contrapposto stance legs (one knee unlocked while the other supports weight)
            float lUnlock = Mathf.Clamp01(shift);
            float rUnlock = Mathf.Clamp01(-shift);
            BlendBone(lThigh, lThighRest, -1.5f - lUnlock * 3.5f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.5f - rUnlock * 3.5f,  2f, 0f, damp);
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
            // Lock gait phase directly to actual ground speed (typical human full stride = 1.38m)
            float effSpeed = smoothedSpeed > 0.05f ? smoothedSpeed : 0f;
            float strideLen = isMale ? 1.44f : 1.30f;
            float strideBlend = Mathf.Clamp01(effSpeed / 0.55f);

            if (effSpeed > 0.03f)
            {
                float cyclesPerSec = Mathf.Clamp(effSpeed / strideLen, 0.35f, 1.75f) * personalCadence;
                gaitPhase += dt * cyclesPerSec * Mathf.PI * 2f;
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

            // Scale amplitude gently with speed (slow stroll vs brisk walk); dignified Groom/Bride walk is calmer and more poised
            float amp = Mathf.Lerp(0.45f, dignifiedGait ? 0.88f : 1.08f, Mathf.Clamp01(effSpeed / 1.55f)) * strideBlend * personalEnergy;

            // TRUE human walk pelvis physics:
            // - Pelvis is HIGHEST at mid-stance (phase = 0.25*2pi & 0.75*2pi -> -cos(2*phase) > 0!)
            // - Pelvis is LOWEST at double-support heel strike (phase = 0 & pi)
            float midStanceVault = -Mathf.Cos(gaitPhase * 2f); // +1 at mid-stance, -1 at heel strike!
            float latShift       =  Mathf.Sin(gaitPhase);      // Shifts cleanly OVER the supporting foot!
            float hipTwist       =  Mathf.Cos(gaitPhase);      // Leading hip swings forward at heel strike!
            float bankDeg        = Mathf.Clamp(-smoothedTurnRate * 0.055f * effSpeed, -7f, 7f);

            float bobY = (-0.011f + midStanceVault * (dignifiedGait ? 0.019f : 0.024f)) * amp;
            float torsoPitch = dignifiedGait ? 1.0f : (2.5f + effSpeed * 1.8f);
            BlendPelvis(
                new Vector3(latShift * (dignifiedGait ? 0.020f : 0.026f) * amp, bobY, 0f),
                pitchDeg: torsoPitch * amp,
                yawDeg:   hipTwist * (dignifiedGait ? 5.8f : 7.5f) * amp,
                rollDeg:  (-latShift * (dignifiedGait ? 2.6f : 3.8f) * amp) + bankDeg, // Swing hip drops naturally (Trendelenburg)
                damp: damp);

            // Progressive spinal counter-rotation (dignified upright carriage for Groom & Bride!)
            float spineLift = dignifiedGait ? -1.4f : 1.5f;
            BlendBone(spine,  spineRest,  (dignifiedGait ? 0.6f : 2.0f + midStanceVault * 0.8f) * amp, -hipTwist * 4.2f * amp, latShift * 2.0f * amp + bankDeg * 0.4f, damp);
            BlendBone(spine1, spine1Rest, spineLift * amp,                                              -hipTwist * 4.8f * amp, latShift * 1.2f * amp, damp);
            BlendBone(spine2, spine2Rest, (dignifiedGait ? -1.0f : 1.2f) * amp,                         -hipTwist * 4.4f * amp, -latShift * 0.9f * amp, damp);

            // Vestibulo-ocular head stabilization (calm regal gaze for Groom & Bride, organic glances for crowd)
            BlendBone(neck, neckRest, -1.6f * amp - midStanceVault * 1.1f * amp, hipTwist * 3.6f * amp, -bankDeg * 0.5f, damp);
            float walkGlance = dignifiedGait ? Mathf.Sin(t * 0.52f) * 5.2f : Mathf.Sin(t * 0.75f) * 7.5f;
            ApplyHeadLook((dignifiedGait ? -0.6f : -1.5f) * amp, walkGlance + Mathf.Clamp(smoothedTurnRate * 0.14f, -22f, 22f), damp);

            if (carryingTray)
            {
                // Holding a ceremonial golden Khmer offering tray / Jerng Pean steadily in both hands while walking!
                float trayBob = midStanceVault * 2.2f * amp;
                BlendBone(lClavicle, lClavRest, -4f, 4f, -2f, damp);
                BlendBone(rClavicle, rClavRest, -4f, -4f, 2f, damp);
                BlendBone(lUpperArm, lUpperRest, -30f + trayBob, 14f, -8f, damp);
                BlendBone(rUpperArm, rUpperRest, -30f + trayBob, -14f, 8f, damp);
                BlendBone(lForearm, lForeRest, -66f - trayBob * 0.8f, 16f, 0f, damp);
                BlendBone(rForearm, rForeRest, -66f - trayBob * 0.8f, -16f, 0f, damp);
                BlendBone(lHand, lHandRest, 8f, 0f, -12f, damp);
                BlendBone(rHand, rHandRest, 8f, 0f,  12f, damp);
                BlendFingers(curlDeg: 28f, damp: damp);
            }
            else if (holdingPka)
            {
                // Holding tall ceremonial Cambodian Pka / Pka Sla flowers upright in front of the chest while walking!
                float pkaBob = midStanceVault * 2.0f * amp;
                BlendBone(lClavicle, lClavRest, -4f, 5f, -2f, damp);
                BlendBone(rClavicle, rClavRest, -4f, -5f, 2f, damp);
                BlendBone(lUpperArm, lUpperRest, -38f + pkaBob, 18f, -6f, damp);
                BlendBone(rUpperArm, rUpperRest, -42f + pkaBob, -18f, 6f, damp);
                BlendBone(lForearm, lForeRest, -78f - pkaBob * 0.7f, 22f, 0f, damp);
                BlendBone(rForearm, rForeRest, -82f - pkaBob * 0.7f, -22f, 0f, damp);
                BlendBone(lHand, lHandRest, 4f, 0f, -8f, damp);
                BlendBone(rHand, rHandRest, 4f, 0f,  8f, damp);
                BlendFingers(curlDeg: 46f, damp: damp);
            }
            else
            {
                // Natural opposite pendulum arm swing with clavicle follow + phase-lagged elbows & wrists!
                // Left arm swings FORWARD when RIGHT leg is forward (hipTwist < 0 -> negative pitch moves arm forward!)
                float armSwing  = Mathf.Cos(gaitPhase - 0.12f);
                float elbowLagL = Mathf.Cos(gaitPhase - 0.48f);
                float elbowLagR = Mathf.Cos(gaitPhase + Mathf.PI - 0.48f);
                float wristLag  = Mathf.Cos(gaitPhase - 0.75f);

                float armAmp = (dignifiedGait ? (isMale ? 17.5f : 14.5f) : (isMale ? 26f : 22f)) * amp;
                BlendBone(lClavicle, lClavRest, 0f, -armSwing * (dignifiedGait ? 3.0f : 4.5f) * amp, -1.5f, damp);
                BlendBone(rClavicle, rClavRest, 0f, -armSwing * (dignifiedGait ? 3.0f : 4.5f) * amp,  1.5f, damp);

                BlendBone(lUpperArm, lUpperRest,  armSwing * armAmp - 2f,  6f, -5f - Mathf.Max(0f, -armSwing) * 3.5f, damp);
                BlendBone(rUpperArm, rUpperRest, -armSwing * armAmp - 2f, -6f,  5f + Mathf.Max(0f,  armSwing) * 3.5f, damp);

                // Elbows bend naturally on forward swing and relax nearly straight on backswing!
                float elbowSwingScale = dignifiedGait ? 18f : 26f;
                BlendBone(lForearm, lForeRest, -12f - Mathf.Clamp01(-elbowLagL) * elbowSwingScale * amp - (isMale ? 2f : 6f), 4f, 0f, damp);
                BlendBone(rForearm, rForeRest, -12f - Mathf.Clamp01(-elbowLagR) * elbowSwingScale * amp - (isMale ? 2f : 6f), -4f, 0f, damp);

                BlendBone(lHand, lHandRest,  wristLag * 7f * amp, 0f, -4f, damp);
                BlendBone(rHand, rHandRest, -wristLag * 7f * amp, 0f,  4f, damp);
                BlendFingers(curlDeg: dignifiedGait ? 16f : 22f, damp: damp);
            }

            // Apply asymmetric real-human legs, ankles, and toes
            BlendBone(lThigh, lThighRest, lThighP * amp, -1.5f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP * amp,  1.5f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  Mathf.Max(2f, lKneeP * amp), 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  Mathf.Max(2f, rKneeP * amp), 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  lAnkleP * amp, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  rAnkleP * amp, 0f, 0f, damp);
            BlendBone(lToe,   lToeRest,   lToeP * amp, 0f, 0f, damp);
            BlendBone(rToe,   rToeRest,   rToeP * amp, 0f, 0f, damp);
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
        // 2B. STAIR DESCENT (GRACEFUL BRIDAL WALK DOWN STAIRS + URGENT ESCAPE RUN)
        // =========================================================================
        void ApplyStairDescent(float t, float dt, float damp, bool urgentRun)
        {
            float effSpeed = smoothedSpeed > 0.05f ? smoothedSpeed : (urgentRun ? 2.4f : 0.95f);
            float stepRate = urgentRun
                ? Mathf.Clamp(effSpeed / 0.85f, 1.35f, 2.35f) * personalCadence
                : Mathf.Clamp(effSpeed / 0.72f, 0.75f, 1.45f) * personalCadence;
            gaitPhase += dt * stepRate * Mathf.PI * 2f;

            float sinG = Mathf.Sin(gaitPhase);
            float cosG = Mathf.Cos(gaitPhase);
            float stepDrop = -Mathf.Abs(sinG) * (urgentRun ? 0.055f : 0.032f);

            // Stepping downward: controlled knee flexion absorbs each step, torso stays balanced and poised
            float leanFwd = urgentRun ? 13f : 5.5f;
            BlendPelvis(
                new Vector3(sinG * (urgentRun ? 0.022f : 0.026f), -0.022f + stepDrop, 0f),
                pitchDeg: leanFwd,
                yawDeg:   cosG * (urgentRun ? 10f : 6.5f),
                rollDeg:  -sinG * (urgentRun ? 5.0f : 3.5f),
                damp: damp);

            BlendBone(spine,  spineRest,  leanFwd * 0.45f, -cosG * 5.5f, sinG * 2.5f, damp);
            BlendBone(spine1, spine1Rest, leanFwd * 0.25f, -cosG * 4.5f, sinG * 1.4f, damp);
            BlendBone(spine2, spine2Rest, leanFwd * 0.15f, -cosG * 3.5f, -sinG * 1.0f, damp);
            BlendBone(neck,   neckRest,   urgentRun ? -6f : 5f, cosG * 3.5f, 0f, damp);
            ApplyHeadLook(urgentRun ? -4f : 7f, Mathf.Sin(t * 0.9f) * 6f, damp);

            if (urgentRun)
            {
                // Urgent escape down the wooden stairs: quick pumping arms + forward balance
                BlendBone(lClavicle, lClavRest, -5f, -cosG * 7f, -4f, damp);
                BlendBone(rClavicle, rClavRest, -5f, -cosG * 7f,  4f, damp);
                BlendBone(lUpperArm, lUpperRest,  cosG * 42f - 10f,  14f, -14f, damp);
                BlendBone(rUpperArm, rUpperRest, -cosG * 42f - 10f, -14f,  14f, damp);
                BlendBone(lForearm,  lForeRest,  -68f - Mathf.Clamp01(-cosG) * 22f,  8f, 0f, damp);
                BlendBone(rForearm,  rForeRest,  -68f - Mathf.Clamp01( cosG) * 22f, -8f, 0f, damp);
                BlendBone(lHand, lHandRest, -6f, 0f, -6f, damp);
                BlendBone(rHand, rHandRest, -6f, 0f,  6f, damp);
                BlendFingers(curlDeg: 40f, damp: damp);
            }
            else
            {
                // Graceful Khmer bride stepping down wooden stairs: one hand lifts silk Sampot lightly, other poised for handrail balance
                BlendBone(lClavicle, lClavRest, -2f, 2f, -2f, damp);
                BlendBone(rClavicle, rClavRest, -2f, -2f, 2f, damp);
                BlendBone(lUpperArm, lUpperRest, -18f + cosG * 9f,  14f, -10f, damp);
                BlendBone(rUpperArm, rUpperRest, -22f - cosG * 8f, -12f,  14f, damp);
                BlendBone(lForearm,  lForeRest,  -36f + cosG * 8f,  10f, 0f, damp);
                BlendBone(rForearm,  rForeRest,  -32f - cosG * 6f, -10f, 0f, damp);
                BlendBone(lHand, lHandRest,  8f, 0f, -8f, damp);
                BlendBone(rHand, rHandRest,  6f, 0f,  8f, damp);
                BlendFingers(curlDeg: 14f, damp: damp);
            }

            // Stair-descent legs: deeper controlled knee bend on supporting leg + pointed toe reaching cleanly down to next tread!
            float lSwing = Mathf.Clamp01(sinG);
            float rSwing = Mathf.Clamp01(-sinG);
            float strideScale = urgentRun ? 1.25f : 0.92f;
            BlendBone(lThigh, lThighRest, (-14f - lSwing * 30f + rSwing * 10f) * strideScale, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, (-14f - rSwing * 30f + lSwing * 10f) * strideScale,  2f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  (24f + lSwing * 44f + rSwing * 18f) * strideScale,   0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  (24f + rSwing * 44f + lSwing * 18f) * strideScale,   0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  lSwing * 18f - rSwing * 10f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  rSwing * 18f - lSwing * 10f, 0f, 0f, damp);
            BlendBone(lToe,   lToeRest,   -rSwing * 16f, 0f, 0f, damp);
            BlendBone(rToe,   rToeRest,   -lSwing * 16f, 0f, 0f, damp);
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
            float cyclesPerSec = Mathf.Clamp(effSpeed / strideLen, 0.85f, 2.35f) * personalCadence;
            gaitPhase += dt * cyclesPerSec * Mathf.PI * 2f;

            float pL = Mathf.Repeat(gaitPhase, Mathf.PI * 2f);
            float pR = Mathf.Repeat(gaitPhase + Mathf.PI, Mathf.PI * 2f);

            EvaluateHumanRunLeg(pL, runFactor, out float lThighP, out float lKneeP, out float lAnkleP, out float lToeP);
            EvaluateHumanRunLeg(pR, runFactor, out float rThighP, out float rKneeP, out float rAnkleP, out float rToeP);

            // TRUE spring-mass running bounce (OPPOSITE of walking!):
            // Pelvis compresses LOWEST during stance impact (u ~ 0.14 & 0.64) and springs HIGHEST during aerial flight (u ~ 0.40 & 0.90)!
            float springFlight = -Mathf.Sin(gaitPhase * 2f - 0.45f); // +1 airborne flight, -1 stance compression!
            float hipYaw       =  Mathf.Cos(gaitPhase);
            float hipRoll      =  Mathf.Sin(gaitPhase);
            float bankDeg      = Mathf.Clamp(-smoothedTurnRate * 0.09f * Mathf.Min(effSpeed, 6f), -16f, 16f);

            float forwardLean  = holdingFlashlight ? Mathf.Lerp(9f, 14f, runFactor) : Mathf.Lerp(12f, 21f, runFactor);
            float bounceAmp    = Mathf.Lerp(0.036f, 0.068f, runFactor);
            float pelvisY      = -0.042f - runFactor * 0.020f + springFlight * bounceAmp;

            BlendPelvis(
                new Vector3(hipRoll * 0.022f, pelvisY, 0f),
                pitchDeg: forwardLean * 0.62f,
                yawDeg:   hipYaw * Mathf.Lerp(9f, 14f, runFactor),
                rollDeg:  -hipRoll * 4.5f + bankDeg,
                damp: damp);

            // Athletic counter-rotating torso leaning cleanly into the sprint & turns
            BlendBone(spine,  spineRest,  forwardLean * 0.42f, -hipYaw * 8.5f,  hipRoll * 3.0f + bankDeg * 0.45f, damp);
            BlendBone(spine1, spine1Rest, forwardLean * 0.28f, -hipYaw * 8.0f,  hipRoll * 1.5f, damp);
            BlendBone(spine2, spine2Rest, forwardLean * 0.18f, -hipYaw * 6.5f, -hipRoll * 1.5f, damp);

            // Head counters forward torso lean so eyes look level straight down the path!
            float searchScanYaw = holdingFlashlight ? Mathf.Sin(t * 2.1f + phaseOffset) * 26f : Mathf.Clamp(smoothedTurnRate * 0.18f, -24f, 24f);
            BlendBone(neck, neckRest, -forwardLean * 0.55f, searchScanYaw * 0.35f + hipYaw * 5f, -bankDeg * 0.6f, damp);
            ApplyHeadLook(-forwardLean * 0.35f - springFlight * 2.5f, searchScanYaw * 0.65f, damp);

            // Athletic 90-degree pumping arms (or right hand holding & sweeping a flashlight beam through the woods!)
            float armDrive = Mathf.Cos(gaitPhase - 0.10f);
            float armArc   = Mathf.Lerp(36f, 54f, runFactor);

            BlendBone(lClavicle, lClavRest, -5f, -armDrive * 8f, -4f - Mathf.Max(0f, -armDrive) * 4f, damp);
            BlendBone(lUpperArm, lUpperRest, armDrive * armArc - 6f, 10f + Mathf.Clamp01(-armDrive) * 8f, -10f, damp);
            BlendBone(lForearm,  lForeRest, -72f - Mathf.Clamp01(-armDrive) * 28f, 8f, 0f, damp);
            BlendBone(lHand,     lHandRest, -6f, 0f, -8f, damp);

            if (holdingFlashlight)
            {
                // Right arm holds flashlight steadily forward, sweeping across the misty trees while absorbing jog bounce!
                float sweep = Mathf.Sin(t * 1.95f + phaseOffset) * 24f;
                float bounceComp = -springFlight * 5f;
                BlendBone(rClavicle, rClavRest, -4f, -6f + sweep * 0.18f, 4f, damp);
                BlendBone(rUpperArm, rUpperRest, -54f + bounceComp + armDrive * 6f, -12f + sweep * 0.72f, 8f, damp);
                BlendBone(rForearm,  rForeRest, -36f - bounceComp * 0.6f, sweep * 0.38f, 0f, damp);
                BlendBone(rHand,     rHandRest, 6f, 0f, 4f, damp);
                BlendFingers(curlDeg: 58f, damp: damp); // Gripping flashlight tightly!
            }
            else
            {
                BlendBone(rClavicle, rClavRest, -5f, -armDrive * 8f, 4f + Mathf.Max(0f, armDrive) * 4f, damp);
                BlendBone(rUpperArm, rUpperRest, -armDrive * armArc - 6f, -10f - Mathf.Clamp01(armDrive) * 8f, 10f, damp);
                BlendBone(rForearm,  rForeRest, -72f - Mathf.Clamp01(armDrive) * 28f, -8f, 0f, damp);
                BlendBone(rHand,     rHandRest, -6f, 0f, 8f, damp);
                BlendFingers(curlDeg: 50f, damp: damp); // Loose athletic running fists!
            }

            BlendBone(lThigh, lThighRest, lThighP, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP,  2f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  Mathf.Max(6f, lKneeP), 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  Mathf.Max(6f, rKneeP), 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  lAnkleP, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  rAnkleP, 0f, 0f, damp);
            BlendBone(lToe,   lToeRest,   lToeP, 0f, 0f, damp);
            BlendBone(rToe,   rToeRest,   rToeP, 0f, 0f, damp);
        }

        static void EvaluateHumanRunLeg(float phaseRad, float runFactor, out float thighDeg, out float kneeDeg, out float ankleDeg, out float toeDeg)
        {
            float u = Mathf.Repeat(phaseRad / (Mathf.PI * 2f), 1f);
            float maxFwd  = Mathf.Lerp(-38f, -58f, runFactor); // High athletic knee drive
            float maxBack = Mathf.Lerp(26f,   36f, runFactor); // Full hip extension push-off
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
                kneeDeg  = Mathf.Lerp(14f, peakFold, Mathf.SmoothStep(0f, 1f, s));
                ankleDeg = Mathf.Lerp(28f, 10f, s);
                toeDeg   = 0f;
            }
            else
            {
                // High knee drive forward -> downward paw-back toward ground strike!
                float s = (u - 0.68f) / 0.32f;
                thighDeg = s < 0.62f
                    ? Mathf.Lerp(maxFwd * 0.45f, maxFwd, Mathf.SmoothStep(0f, 1f, s / 0.62f))
                    : Mathf.Lerp(maxFwd, maxFwd * 0.72f, Mathf.SmoothStep(0f, 1f, (s - 0.62f) / 0.38f));
                kneeDeg  = Mathf.Lerp(peakFold, 22f, Mathf.SmoothStep(0f, 1f, s));
                ankleDeg = Mathf.Lerp(10f, -8f, s);
                toeDeg   = 0f;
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
            BlendBone(rThigh, rThighRest, -4f,  4f, 0f, damp);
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
            float takeoff   = (u >= 0.12f && u < 0.36f) ? Mathf.Sin(((u - 0.12f) / 0.24f) * Mathf.PI) : 0f;
            float air       = (u >= 0.16f && u < 0.80f) ? Mathf.Sin(((u - 0.16f) / 0.64f) * Mathf.PI) : 0f;
            float land      = Mathf.SmoothStep(0.74f, 1.0f, u);

            float pelvisY   = -0.15f * crouchPre + 0.05f * takeoff + 0.04f * air - 0.18f * land;
            float torsoFwd  = 18f * crouchPre + 8f * takeoff + 14f * air + 22f * land;

            BlendPelvis(new Vector3(0f, pelvisY, 0f), torsoFwd * 0.65f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  torsoFwd * 0.45f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, torsoFwd * 0.30f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, torsoFwd * 0.20f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   -torsoFwd * 0.55f, 0f, 0f, damp);
            ApplyHeadLook(-8f + 10f * land, 0f, damp);

            // Arms load back during crouch, whip UP on takeoff, spread out for airborne balance, brace on landing!
            float armPitch = 28f * crouchPre - 82f * takeoff - 62f * air - 32f * land;
            float armSpread = 10f + 36f * air + 20f * land;
            BlendBone(lClavicle, lClavRest, 0f, 0f, -12f * (takeoff + air), damp);
            BlendBone(rClavicle, rClavRest, 0f, 0f,  12f * (takeoff + air), damp);
            BlendBone(lUpperArm, lUpperRest, armPitch,  22f * air, -armSpread, damp);
            BlendBone(rUpperArm, rUpperRest, armPitch, -22f * air,  armSpread, damp);
            BlendBone(lForearm,  lForeRest, -26f - 28f * air - 20f * land, 0f, 0f, damp);
            BlendBone(rForearm,  rForeRest, -26f - 28f * air - 20f * land, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, -10f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f, 0f, 0f, damp);
            BlendFingers(curlDeg: 34f, damp: damp);

            // Asymmetric running-leap legs (left leg drives forward to land, right trails back then both compress on impact!)
            float lThighP = -46f * crouchPre + 10f * takeoff - 54f * air - 48f * land;
            float rThighP = -46f * crouchPre + 12f * takeoff - 10f * air - 44f * land;
            float lKneeP  =  64f * crouchPre +  8f * takeoff + 68f * air + 76f * land;
            float rKneeP  =  64f * crouchPre +  8f * takeoff + 52f * air + 74f * land;

            BlendBone(lThigh, lThighRest, lThighP, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, rThighP, 0f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  Mathf.Max(6f, lKneeP), 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  Mathf.Max(6f, rKneeP), 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  24f * takeoff + 14f * air - 18f * land, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  24f * takeoff + 20f * air - 18f * land, 0f, 0f, damp);
            BlendBone(lToe,   lToeRest,   -20f * takeoff, 0f, 0f, damp);
            BlendBone(rToe,   rToeRest,   -20f * takeoff, 0f, 0f, damp);
        }

        // =========================================================================
        // 5. AUTHENTIC CAMBODIAN ROMVONG DANCE (SYNCED TO BASS BEAT + KBACH HANDS)
        // =========================================================================
        void ApplyRomvongDance(float t, float dt, float damp)
        {
            // Traditional Khmer Romvong tempo (~116 BPM) with soft per-dancer personality!
            float beat = t * 3.04f;
            float sinB = Mathf.Sin(beat);
            float cosB = Mathf.Cos(beat);
            float dblB = Mathf.Sin(beat * 2f);
            float halfB = Mathf.Sin(beat * 0.5f);

            // Soft knee bounce synced to the Cambodian subwoofer bass pulse
            float dip = -0.028f + Mathf.Abs(sinB) * 0.044f * personalEnergy;

            // Fluid hip sway + opposite ribcage counter-twist (signature graceful Khmer circle dance!)
            BlendPelvis(new Vector3(cosB * 0.048f, dip, 0f), 2.5f, sinB * 14f * personalEnergy, -cosB * 5.8f, damp);
            BlendBone(spine,  spineRest,  2.5f + sinB * 2.5f, -sinB * 9.5f,  cosB * 4.2f, damp);
            BlendBone(spine1, spine1Rest, 1.8f,               -sinB * 7.5f,  cosB * 2.6f, damp);
            BlendBone(spine2, spine2Rest, 1.5f,                sinB * 5.5f, -cosB * 2.2f, damp);
            BlendBone(neck,   neckRest,  -2.0f + dblB * 2.8f, -sinB * 7.5f,  cosB * 4.5f, damp);
            ApplyHeadLook(-2f + halfB * 4f, sinB * 15f, damp);

            // Clavicles lift gracefully as alternating Romvong arms sweep up and down
            BlendBone(lClavicle, lClavRest, -3f,  cosB * 5f, -6f - Mathf.Max(0f, -sinB) * 5f, damp);
            BlendBone(rClavicle, rClavRest, -3f,  cosB * 5f,  6f + Mathf.Max(0f,  sinB) * 5f, damp);

            // Alternating high/low figure-8 Romvong arms + circular lotus-hand wrist flourishes!
            float lLift = -56f + sinB * 25f * personalEnergy;
            float rLift = -56f - sinB * 25f * personalEnergy;
            BlendBone(lUpperArm, lUpperRest, lLift,  28f + cosB * 18f, -18f + sinB * 10f, damp);
            BlendBone(rUpperArm, rUpperRest, rLift, -28f + cosB * 18f,  18f + sinB * 10f, damp);
            BlendBone(lForearm,  lForeRest, -50f + cosB * 18f,  18f + sinB * 14f, 0f, damp);
            BlendBone(rForearm,  rForeRest, -50f - cosB * 18f, -18f + sinB * 14f, 0f, damp);
            BlendBone(lHand,     lHandRest, -22f + dblB * 18f, 0f, -18f + cosB * 16f, damp);
            BlendBone(rHand,     rHandRest, -22f - dblB * 18f, 0f,  18f + cosB * 16f, damp);
            // Graceful arched-back Cambodian Kbach dance fingers!
            BlendFingers(curlDeg: isMale ? 4f : -14f, damp: damp);

            // Rhythmic heel-toe circle stepping synced to actual circle motion!
            float stepAmp = smoothedSpeed > 0.15f ? 1.15f : 0.78f;
            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, (-6f - lStep * 24f) * stepAmp, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, (-6f - rStep * 24f) * stepAmp,  4f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  (12f + lStep * 36f) * stepAmp, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  (12f + rStep * 36f) * stepAmp, 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  -lStep * 12f + rStep * 10f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  -rStep * 12f + lStep * 10f, 0f, 0f, damp);
            BlendBone(lToe,   lToeRest,   -rStep * 14f, 0f, 0f, damp);
            BlendBone(rToe,   rToeRest,   -lStep * 14f, 0f, 0f, damp);
        }

        // =========================================================================
        // 6. CLAP CHEER, SAMPEAH BOW, BLESSING REACH, DESPERATE CALL
        // =========================================================================
        void ApplyClapCheer(float t, float damp)
        {
            float clap   = Mathf.Abs(Mathf.Sin(t * 6.2f * personalCadence));
            float sway   = Mathf.Sin(t * 2.0f);
            float bounce = Mathf.Abs(Mathf.Sin(t * 3.1f)) * 0.022f;

            BlendPelvis(new Vector3(sway * 0.030f, bounce - 0.01f, 0f), 2f, sway * 7f, -sway * 2.2f, damp);
            BlendBone(spine,  spineRest,  3f, -sway * 5f, sway * 2f, damp);
            BlendBone(spine1, spine1Rest, 2f,  sway * 4f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2f,  0f, 0f, damp);
            BlendBone(neck,   neckRest,  -3f + clap * 3.5f, sway * 6f, 0f, damp);
            ApplyHeadLook(-3f + clap * 3f, sway * 10f, damp);

            BlendBone(lClavicle, lClavRest, -3f,  4f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -4f,  3f, damp);
            float spread = 11f + (1f - clap) * 19f;
            BlendBone(lUpperArm, lUpperRest, -36f,  24f - (1f - clap) * 8f, -12f, damp);
            BlendBone(rUpperArm, rUpperRest, -36f, -24f + (1f - clap) * 8f,  12f, damp);
            BlendBone(lForearm,  lForeRest,  -62f,  spread, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -62f, -spread, 0f, damp);
            BlendBone(lHand,     lHandRest,  -8f, 0f,  12f, damp);
            BlendBone(rHand,     rHandRest,  -8f, 0f, -12f, damp);
            BlendFingers(curlDeg: -4f, damp: damp); // Open clapping palms!

            BlendBone(lThigh, lThighRest, -4f - bounce * 170f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -4f - bounce * 170f, 0f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   8f + bounce * 320f, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   8f + bounce * 320f, 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest, 0f, 0f, 0f, damp);
        }

        void ApplySampeahBow(float t, float damp)
        {
            // Authentic Khmer Orn Sompeah: graceful UPPER-BODY half-bow (pelvis/hips stay upright;
            // only upper chest, neck & head incline gently in respect, NOT whole-body bending!)
            float bow = 0.5f + 0.5f * Mathf.Sin(t * 1.25f);
            BlendPelvis(new Vector3(0f, -0.008f * bow, 0f), 0.5f + bow * 1.5f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  1.5f + bow * 2.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.0f + bow * 3.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f + bow * 3.5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   4.0f + bow * 6.0f, 0f, 0f, damp);
            ApplyHeadLook(5.0f + bow * 7.0f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -3f,  5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f,  2f, damp);

            // Exact 2-bone IK flat palms pressed cleanly together at upper chest / chin height!
            ApplyAuthenticSompeahArms(chestLift: 0.045f + bow * 0.025f, forwardReach: 0.255f, damp: damp);

            BlendBone(lThigh, lThighRest, -2f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -2f, 0f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   4f, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   4f, 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   0f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   0f, 0f, 0f, damp);
        }

        void ApplyBlessingReach(float t, float damp)
        {
            float wave = Mathf.Sin(t * 2.1f);
            BlendPelvis(new Vector3(0f, -0.018f, 0f), 6f, wave * 5f, 0f, damp);
            BlendBone(spine,  spineRest,  8f, wave * 4f, 0f, damp);
            BlendBone(spine1, spine1Rest, 5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 4f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   5f, wave * 6f, 0f, damp);
            ApplyHeadLook(9f, wave * 8f, damp);

            BlendBone(lClavicle, lClavRest, -4f,  6f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f,  4f, damp);
            BlendBone(lUpperArm, lUpperRest, -52f + wave * 12f,  16f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -58f - wave * 14f, -16f,  8f, damp);
            BlendBone(lForearm,  lForeRest,  -38f + wave * 10f,  10f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -42f - wave * 12f, -10f, 0f, damp);
            BlendBone(lHand,     lHandRest,  -6f, 0f, 0f, damp);
            BlendBone(rHand,     rHandRest,  -6f, 0f, 0f, damp);
            BlendFingers(curlDeg: 10f, damp: damp);

            BlendBone(lThigh, lThighRest, -4f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -4f, 0f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   8f, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   8f, 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   0f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   0f, 0f, 0f, damp);
        }

        /// <summary>Desperate alarmed lunge reaching out & shouting ("BOPHA!! NO!! STOP!!").</summary>
        void ApplyDesperateCall(float t, float damp)
        {
            float tremor = Mathf.Sin(t * 16f) * 2.5f;
            float heave  = Mathf.Sin(t * 5.2f);

            BlendPelvis(new Vector3(0f, -0.055f, 0.04f), 14f, -8f, 0f, damp);
            BlendBone(spine,  spineRest,  10f + heave * 2f, -6f, 0f, damp);
            BlendBone(spine1, spine1Rest,  7f, -4f, 0f, damp);
            BlendBone(spine2, spine2Rest,  5f,  4f, 0f, damp);
            BlendBone(neck,   neckRest,  -12f,  6f, 0f, damp);
            ApplyHeadLook(-8f + heave * 3f, 6f, damp);

            // Right arm flung forward desperately reaching out; left arm tense for balance!
            BlendBone(lClavicle, lClavRest, -4f,  6f, -4f, damp);
            BlendBone(rClavicle, rClavRest, -8f, -14f, 8f, damp);
            BlendBone(lUpperArm, lUpperRest, -32f + tremor,  18f, -14f, damp);
            BlendBone(rUpperArm, rUpperRest, -78f - tremor, -14f,  12f, damp);
            BlendBone(lForearm,  lForeRest,  -44f, 10f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -16f, -6f, 0f, damp);
            BlendBone(lHand,     lHandRest,  -10f, 0f, 0f, damp);
            BlendBone(rHand,     rHandRest,  -14f, 0f, 0f, damp);
            BlendFingers(curlDeg: -8f, damp: damp); // Open reaching fingers!

            // Staggered lunging stance ready to explode into a sprint!
            BlendBone(lThigh, lThighRest, -24f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest,  14f,  4f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   32f,  0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   18f,  0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  -8f,   0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   14f,  0f, 0f, damp);

            // Open jaw slightly while shouting!
            if (jawBone)
            {
                float shout = 0.5f + 0.5f * Mathf.Sin(t * 9.5f);
                jawBone.localRotation = Quaternion.Slerp(jawBone.localRotation, jawRest * Quaternion.Euler(0f, 0f, -14f * shout), damp);
            }
        }

        // =========================================================================
        // 7. CEREMONY, RECEPTION & SUPERNATURAL ACTING POSES
        // =========================================================================

        void ApplySeatedLegs(float damp)
        {
            // Natural seated chair posture (thighs ~82 deg forward, knees ~82 deg bent)
            BlendBone(lThigh, lThighRest, -82f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, -82f,  4f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   84f,  0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   84f,  0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   -4f,  0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   -4f,  0f, 0f, damp);
        }

        void ApplyKneelingLegs(float damp)
        {
            // Traditional Khmer folded-kneeling ceremony posture on woven floor mats (Phat Pnean / Sampeah)
            BlendBone(lThigh, lThighRest, -48f, -12f, 0f, damp);
            BlendBone(rThigh, rThighRest, -48f,  12f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  118f,   0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  118f,   0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   24f,   0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   24f,   0f, 0f, damp);
        }

        void ApplyKneelSampeah(float t, float damp)
        {
            // Graceful upper-body half-bow while kneeling (hips/lower back stay poised & upright!)
            float bow = 0.5f + 0.5f * Mathf.Sin(t * 1.10f);
            BlendPelvis(new Vector3(0f, -0.44f - bow * 0.008f, 0f), 1.5f + bow * 2.0f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  2.0f + bow * 2.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.0f + bow * 3.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f + bow * 3.5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   4.0f + bow * 6.0f, 0f, 0f, damp);
            ApplyHeadLook(5.0f + bow * 6.5f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -3f,  5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f,  2f, damp);

            // Exact 2-bone IK Sompeah palms pressed together cleanly at chest/chin level
            ApplyAuthenticSompeahArms(chestLift: 0.042f + bow * 0.024f, forwardReach: 0.250f, damp: damp);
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
            float nod    = Mathf.Sin(t * 0.92f + 0.4f) * 3.0f;

            BlendPelvis(new Vector3(0f, -0.30f + breath * 0.004f, 0f), 2f, glance * 0.14f, 0f, damp);
            BlendBone(spine,  spineRest,  1.5f + breath * 0.8f, -glance * 0.12f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.0f + breath * 0.6f,  glance * 0.10f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   nod * 0.4f, glance * 0.35f, 0f, damp);
            ApplyHeadLook(nod * 0.6f, glance * 0.65f, damp);

            BlendBone(lClavicle, lClavRest, -2f,  4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f,  2f, damp);

            if (emotion == KhmerEmotion.Reverent)
            {
                // Gentle ceremonial Sompeah while seated on the gold throne during Gaat Sah blessing!
                ApplyAuthenticSompeahArms(chestLift: 0.025f + breath * 0.01f, forwardReach: 0.245f, damp: damp);
            }
            else
            {
                // Hands resting gracefully together over the lap on the ceremonial chair
                BlendBone(lUpperArm, lUpperRest, -20f + breath * 1.2f,  14f, -6f, damp);
                BlendBone(rUpperArm, rUpperRest, -20f + breath * 1.2f, -14f,  6f, damp);
                BlendBone(lForearm,  lForeRest,  -54f,  22f, 0f, damp);
                BlendBone(rForearm,  rForeRest,  -54f, -22f, 0f, damp);
                BlendBone(lHand, lHandRest,  8f, 0f, -6f, damp);
                BlendBone(rHand, rHandRest,  8f, 0f,  6f, damp);
                BlendFingers(curlDeg: 18f, damp: damp);
            }
            ApplySeatedLegs(damp);
        }

        void ApplySeatedDining(float t, float damp)
        {
            float chat   = Mathf.Sin(t * 1.35f * personalCadence + phaseOffset);
            float nod    = Mathf.Sin(t * 2.15f + 0.7f + phaseOffset) * 5.0f;
            float eatPh  = Mathf.Sin(t * 0.78f + phaseOffset * 1.7f);
            float lift   = Mathf.SmoothStep(0.15f, 0.95f, Mathf.Clamp01(eatPh));
            float breath = Mathf.Sin(t * 1.7f * personalCadence);

            // Real seated diners lean gently toward the table, turn shoulders to chat with neighbors, and eat naturally!
            BlendPelvis(new Vector3(chat * 0.014f, -0.36f + breath * 0.004f, 0.03f), 5f + lift * 2.5f, chat * 6.5f, chat * 1.8f, damp);
            BlendBone(spine,  spineRest,  4f + lift * 2f, -chat * 4.5f, -chat * 1.2f, damp);
            BlendBone(spine1, spine1Rest, 3f + breath * 0.7f, chat * 5.0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   nod * 0.45f + lift * 2.5f, chat * 11f, chat * 2.2f, damp);
            ApplyHeadLook(nod * 0.6f + lift * 3f, chat * 18f, damp);

            BlendBone(lClavicle, lClavRest, -2f,  4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f,  2f, damp);
            BlendBone(lUpperArm, lUpperRest, -28f + chat * 4f,  14f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -34f - lift * 22f, -15f - lift * 6f, 10f, damp);
            BlendBone(lForearm,  lForeRest,  -56f + chat * 6f,  16f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -60f - lift * 30f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 10f + lift * 8f, 0f, 6f, damp);
            BlendFingers(curlDeg: 28f + lift * 12f, damp: damp);
            ApplySeatedLegs(damp);
        }

        void ApplyGaatSahCut(float t, float damp)
        {
            float snip = Mathf.Sin(t * 3.4f);
            // Keep pelvis & legs firmly upright so both feet stay 100% planted flat on the stage floor;
            // bend gently at the waist/upper spine toward the seated couple!
            BlendPelvis(new Vector3(0f, -0.015f, 0f), 1.5f, 5f, 0f, damp);
            BlendBone(spine,  spineRest,  7f, 4f, 0f, damp);
            BlendBone(spine1, spine1Rest, 6f, 2f, 0f, damp);
            BlendBone(spine2, spine2Rest, 5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   9f, 4f, 0f, damp);
            ApplyHeadLook(12f, 4f, damp);

            BlendBone(lClavicle, lClavRest, -4f,  6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -6f, -8f,  4f, damp);
            // Left hand gently guides hair lock, right hand lifts symbolic ceremonial scissors
            BlendBone(lUpperArm, lUpperRest, -48f,  18f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -62f + snip * 6f, -18f, 10f, damp);
            BlendBone(lForearm,  lForeRest,  -46f,  12f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -58f - snip * 8f, -12f, 0f, damp);
            BlendBone(lHand, lHandRest, -4f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f + snip * 10f, 0f, 0f, damp);
            BlendFingers(curlDeg: 32f, damp: damp);

            BlendBone(lThigh, lThighRest, -2f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -2f,  2f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   4f,  0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   4f,  0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   0f,  0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   0f,  0f, 0f, damp);
        }

        void ApplyTeaPourOffer(float t, float damp)
        {
            float offer = 0.5f + 0.5f * Mathf.Sin(t * 1.4f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 10f + offer * 6f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  8f + offer * 6f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 4f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   6f + offer * 4f, 0f, 0f, damp);
            ApplyHeadLook(8f + offer * 4f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -5f,  6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f,  3f, damp);
            BlendBone(lUpperArm, lUpperRest, -44f - offer * 12f,  16f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -44f - offer * 12f, -16f,  6f, damp);
            BlendBone(lForearm,  lForeRest,  -52f + offer * 14f,  14f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -52f + offer * 14f, -14f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, 6f, 0f,  8f, damp);
            BlendFingers(curlDeg: 26f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        void ApplyPopilPass(float t, float damp)
        {
            // Seated elders passing the sacred Popil leaf-candle clockwise & wafting warm smoke inward
            float waft = Mathf.Sin(t * 2.3f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 6f, waft * 8f, 0f, damp);
            BlendBone(spine,  spineRest,  6f, waft * 6f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   4f, waft * 6f, 0f, damp);
            ApplyHeadLook(6f, waft * 10f, damp);

            BlendBone(lClavicle, lClavRest, -4f,  5f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -5f,  3f, damp);
            BlendBone(lUpperArm, lUpperRest, -42f,  20f + waft * 14f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -54f + waft * 8f, -18f + waft * 14f, 10f, damp);
            BlendBone(lForearm,  lForeRest,  -60f,  14f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -48f - waft * 12f, -14f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, -10f + waft * 16f, 0f, 0f, damp);
            BlendFingers(curlDeg: 14f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        void ApplyWristTieBless(float t, float damp)
        {
            float tie = Mathf.Sin(t * 2.8f);
            BlendPelvis(new Vector3(0f, -0.44f, 0f), 14f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  10f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest,  7f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest,  5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   12f, 0f, 0f, damp);
            ApplyHeadLook(14f, tie * 4f, damp);

            BlendBone(lClavicle, lClavRest, -6f,  8f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -6f, -8f,  3f, damp);
            BlendBone(lUpperArm, lUpperRest, -52f,  22f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -52f + tie * 5f, -22f, 6f, damp);
            BlendBone(lForearm,  lForeRest,  -56f,  18f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -58f - tie * 8f, -18f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f,  10f, damp);
            BlendBone(rHand, rHandRest, 6f, 0f, -10f, damp);
            BlendFingers(curlDeg: 34f, damp: damp);
            ApplyKneelingLegs(damp);
        }

        void ApplyRingCakeExchange(float t, float damp)
        {
            float lean = 0.5f + 0.5f * Mathf.Sin(t * 1.4f);
            BlendPelvis(new Vector3(0f, -0.015f, 0f), 6f + lean * 5f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  6f + lean * 4f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   5f, 0f, 0f, damp);
            ApplyHeadLook(6f + lean * 3f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -4f,  6f, -3f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f,  3f, damp);
            BlendBone(lUpperArm, lUpperRest, -36f - lean * 8f,  18f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -42f - lean * 10f, -18f, 6f, damp);
            BlendBone(lForearm,  lForeRest,  -58f,  16f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -54f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 0f, damp);
            BlendFingers(curlDeg: 24f, damp: damp);

            BlendBone(lThigh, lThighRest, -3f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -3f, 0f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   6f, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   6f, 0f, 0f, damp);
        }

        void ApplyMcSpeech(float t, float damp)
        {
            float gest = Mathf.Sin(t * 2.4f);
            float scan = Mathf.Sin(t * 0.9f) * 18f;
            BlendPelvis(new Vector3(gest * 0.015f, 0f, 0f), 2f, scan * 0.25f, 0f, damp);
            BlendBone(spine,  spineRest,  2f, scan * 0.2f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,  -2f + gest * 3f, scan * 0.4f, 0f, damp);
            ApplyHeadLook(-2f + gest * 3f, scan * 0.6f, damp);

            // Right hand holds microphone up near chin, left hand gestures warmly to guests
            BlendBone(lClavicle, lClavRest, -2f,  4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f,  3f, damp);
            BlendBone(lUpperArm, lUpperRest, -24f - Mathf.Abs(gest) * 18f,  14f + gest * 12f, -12f, damp);
            BlendBone(rUpperArm, rUpperRest, -52f, -24f, 8f, damp);
            BlendBone(lForearm,  lForeRest,  -42f + gest * 16f,  10f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -92f, -18f, 0f, damp);
            BlendBone(lHand, lHandRest, -10f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest,  8f,  0f, 0f, damp);
            BlendFingers(curlDeg: 38f, damp: damp);

            BlendBone(lThigh, lThighRest, -2f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -2f, 0f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   4f, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   4f, 0f, 0f, damp);
            if (jawBone)
            {
                float talk = 0.5f + 0.5f * Mathf.Sin(t * 8.5f);
                jawBone.localRotation = Quaternion.Slerp(jawBone.localRotation, jawRest * Quaternion.Euler(0f, 0f, -6.5f * talk), damp);
            }
        }

        void ApplySaravanDance(float t, float damp)
        {
            // Energetic Khmer Saravan step-sway & joyful alternating raised hand flourishes
            float beat = t * 3.85f;
            float sinB = Mathf.Sin(beat);
            float cosB = Mathf.Cos(beat);
            float hop  = Mathf.Abs(sinB) * 0.055f * personalEnergy;

            BlendPelvis(new Vector3(sinB * 0.07f, -0.025f + hop, 0f), 4f, sinB * 18f, -cosB * 7f, damp);
            BlendBone(spine,  spineRest,  4f, -sinB * 12f, cosB * 5f, damp);
            BlendBone(spine1, spine1Rest, 2f, -sinB * 8f,  cosB * 3f, damp);
            BlendBone(spine2, spine2Rest, 2f,  sinB * 6f, -cosB * 2f, damp);
            BlendBone(neck,   neckRest,  -3f, -sinB * 8f,  cosB * 5f, damp);
            ApplyHeadLook(-3f + cosB * 4f, sinB * 14f, damp);

            BlendBone(lClavicle, lClavRest, -4f,  6f, -8f, damp);
            BlendBone(rClavicle, rClavRest, -4f, -6f,  8f, damp);
            BlendBone(lUpperArm, lUpperRest, -72f + sinB * 22f,  26f + cosB * 14f, -24f, damp);
            BlendBone(rUpperArm, rUpperRest, -72f - sinB * 22f, -26f + cosB * 14f,  24f, damp);
            BlendBone(lForearm,  lForeRest,  -44f - cosB * 18f,  16f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -44f + cosB * 18f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, -18f + sinB * 20f, 0f, -16f, damp);
            BlendBone(rHand, rHandRest, -18f - sinB * 20f, 0f,  16f, damp);
            BlendFingers(curlDeg: isMale ? 2f : -14f, damp: damp);

            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, -10f - lStep * 28f, -6f, 0f, damp);
            BlendBone(rThigh, rThighRest, -10f - rStep * 28f,  6f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   18f + lStep * 42f,  0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   18f + rStep * 42f,  0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,  -lStep * 14f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,  -rStep * 14f, 0f, 0f, damp);
        }

        void ApplyHappyPartyDance(float t, float damp)
        {
            // Natural, relaxed happy wedding circle dance: comfortable shoulder/hip groove,
            // cheerful chest-level swaying arms & natural stepping around the circle (not stiff or formal Romvong!)
            float beat  = t * 4.6f * personalCadence;
            float sinB  = Mathf.Sin(beat);
            float cosB  = Mathf.Cos(beat);
            float dblB  = Mathf.Sin(beat * 2f);
            float hop   = Mathf.Abs(sinB) * 0.046f * personalEnergy;

            BlendPelvis(new Vector3(sinB * 0.052f, -0.022f + hop, 0f), 2.5f + dblB * 1.5f, sinB * 13f, -cosB * 5.0f, damp);
            BlendBone(spine,  spineRest,  2.5f, -sinB * 9f, cosB * 3.8f, damp);
            BlendBone(spine1, spine1Rest, 1.5f, -sinB * 6f, cosB * 2.4f, damp);
            BlendBone(spine2, spine2Rest, 1.2f,  sinB * 4f, -cosB * 2.0f, damp);
            BlendBone(neck,   neckRest,  -2f + dblB * 2.5f, -sinB * 6f, cosB * 4f, damp);
            ApplyHeadLook(-2f + dblB * 3f, sinB * 12f, damp);

            // Natural relaxed happy party arms swaying comfortably at chest/waist level!
            BlendBone(lClavicle, lClavRest, -3f,  5f, -5f - Mathf.Max(0f, sinB) * 3f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f,  5f + Mathf.Max(0f, -sinB) * 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -36f + sinB * 18f,  16f + cosB * 12f, -16f, damp);
            BlendBone(rUpperArm, rUpperRest, -36f - sinB * 18f, -16f + cosB * 12f,  16f, damp);
            BlendBone(lForearm,  lForeRest,  -62f - cosB * 16f,  16f, 0f, damp);
            BlendBone(rForearm,  rForeRest,  -62f + cosB * 16f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, -6f + dblB * 12f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, -6f - dblB * 12f, 0f,  8f, damp);
            BlendFingers(curlDeg: 14f, damp: damp);

            // Natural happy stepping feet moving cleanly around the dance circle
            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, -8f - lStep * 22f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, -8f - rStep * 22f,  4f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,  16f + lStep * 34f,  0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,  16f + rStep * 34f,  0f, 0f, damp);
            BlendBone(lFoot,  lFootRest, -lStep * 10f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest, -rStep * 10f, 0f, 0f, damp);
        }

        void ApplyNecklaceTouch(float t, float damp)
        {
            // Haunted still posture: right hand lifts gently to touch the mysterious antique necklace on her collarbone
            float breath = Mathf.Sin(t * 1.15f);
            BlendPelvis(new Vector3(0f, breath * 0.004f, 0f), 1.5f, 0f, 0f, damp);
            BlendBone(spine,  spineRest,  1.5f + breath * 0.8f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.0f + breath * 0.6f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + breath * 0.5f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,   emotion == KhmerEmotion.Puzzled ? 3f : -1f, emotion == KhmerEmotion.Puzzled ? 8f : 0f, emotion == KhmerEmotion.Puzzled ? 4f : 0f, damp);
            ApplyHeadLook(emotion == KhmerEmotion.Entranced ? -3f : 2f, emotion == KhmerEmotion.Puzzled ? 12f : 0f, damp);

            BlendBone(lClavicle, lClavRest, 0f, 0f, -breath * 1.2f, damp);
            BlendBone(rClavicle, rClavRest, -5f, -6f, 4f, damp);
            // Left arm hangs relaxed & still; right hand rests delicately against the antique pendant
            BlendBone(lUpperArm, lUpperRest, -6f, 8f, -5f, damp);
            BlendBone(lForearm,  lForeRest,  -18f, 8f, 0f, damp);
            BlendBone(rUpperArm, rUpperRest, -56f + breath * 1.2f, -32f, 10f, damp);
            BlendBone(rForearm,  rForeRest,  -104f, -24f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 12f, 0f, 14f, damp);
            BlendFingers(curlDeg: 18f, damp: damp);

            BlendBone(lThigh, lThighRest, -1.5f, -1.5f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.5f,  1.5f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   3f, 0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   3f, 0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   0f, 0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,   0f, 0f, 0f, damp);
        }

        // =========================================================================
        // SHARED HUMAN UTILITIES (SOMPEAH 2-BONE IK, FINGERS, NATURAL BLINKS)
        // =========================================================================

        /// <summary>
        /// Solves exact two-bone analytical arm IK so BOTH flat palms press neatly together
        /// in front of the sternum/chin (1.6cm apart), thumbs toward chest, fingertips angled
        /// gracefully upward like a traditional Cambodian lotus-bud Sompeah, and elbows tucked naturally.
        /// </summary>
        void ApplyAuthenticSompeahArms(float chestLift, float forwardReach, float damp)
        {
            if (!lUpperArm || !lForearm || !lHand || !rUpperArm || !rForearm || !rHand || !spine2)
                return;

            Vector3 fwd   = transform.forward;
            Vector3 up    = transform.up;
            Vector3 right = transform.right;

            // Anchor directly in front of the character's upper chest / sternum (works standing, kneeling, or seated!)
            Vector3 shoulderMid = 0.5f * (lUpperArm.position + rUpperArm.position);
            Vector3 prayerCenter = shoulderMid - up * (0.145f - chestLift) + fwd * forwardReach;

            // Left & Right wrist targets pressed gently together (1.8cm gap so palms touch flat without interpenetrating!)
            Vector3 lTarget = prayerCenter - right * 0.018f;
            Vector3 rTarget = prayerCenter + right * 0.018f;

            // Natural relaxed elbows tucked downward & slightly out beside the ribcage (no chicken-wing flare!)
            Vector3 lElbowHint = lUpperArm.position - up * 0.24f - right * 0.13f + fwd * 0.07f;
            Vector3 rElbowHint = rUpperArm.position - up * 0.24f + right * 0.13f + fwd * 0.07f;

            // Lotus-bud fingertips angled gracefully upward & gently forward (~60 deg)
            Vector3 fingerDir = (up * 0.86f + fwd * 0.51f).normalized;

            SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, lTarget, lElbowHint, palmNormalWorld: right,  fingerDirWorld: fingerDir, damp: damp);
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

        void ApplyNaturalEyeBlink(float dt)
        {
            if (jawBone && mode != KhmerAnimMode.DesperateCall && mode != KhmerAnimMode.McSpeech)
                jawBone.localRotation = Quaternion.Slerp(jawBone.localRotation, jawRest, 1f - Mathf.Exp(-12f * dt));

            if (!lBlinkTop && !rBlinkTop) return;
            // Entranced / uneasy characters blink much more slowly for eerie stillness
            float blinkRate = emotion == KhmerEmotion.Entranced ? 0.35f : (emotion == KhmerEmotion.Uneasy ? 0.6f : 1.0f);
            blinkTimer -= dt * blinkRate;
            if (blinkTimer <= 0f)
            {
                blinkDur = emotion == KhmerEmotion.Entranced ? 0.24f : 0.14f;
                blinkTimer = 2.6f + Mathf.Repeat((animClock + phaseOffset) * 1.73f, 2.8f);
            }
            float closeAmt = emotion == KhmerEmotion.Reverent ? 0.42f : 0f;
            if (blinkDur > 0f)
            {
                blinkDur = Mathf.Max(0f, blinkDur - dt);
                float maxDur = emotion == KhmerEmotion.Entranced ? 0.24f : 0.14f;
                closeAmt = Mathf.Max(closeAmt, Mathf.Sin((blinkDur / maxDur) * Mathf.PI));
            }
            // Gently lower upper eyelid along local X/Y blink travel
            Vector3 blinkOffset = new Vector3(-0.0045f * closeAmt, 0f, 0f);
            if (lBlinkTop) lBlinkTop.localPosition = lBlinkRestPos + blinkOffset;
            if (rBlinkTop) rBlinkTop.localPosition = rBlinkRestPos + blinkOffset;
        }

        void BlendFingers(float curlDeg, float damp)
        {
            if (lFingers == null || rFingers == null) return;
            Quaternion curlQ = Quaternion.Euler(0f, 0f, -curlDeg);
            for (int i = 0; i < lFingers.Length; i++)
            {
                if (lFingers[i])
                    lFingers[i].localRotation = Quaternion.Slerp(lFingers[i].localRotation, lFingerRests[i] * curlQ, damp);
                if (rFingers[i])
                    rFingers[i].localRotation = Quaternion.Slerp(rFingers[i].localRotation, rFingerRests[i] * curlQ, damp);
            }
            float thumbCurl = Mathf.Clamp(curlDeg * 0.45f, -8f, 26f);
            if (lThumb) lThumb.localRotation = Quaternion.Slerp(lThumb.localRotation, lThumbRest * Quaternion.Euler(0f, 0f, -thumbCurl), damp);
            if (rThumb) rThumb.localRotation = Quaternion.Slerp(rThumb.localRotation, rThumbRest * Quaternion.Euler(0f, 0f, -thumbCurl), damp);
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
                    if (localH.z > -0.25f)
                    {
                        yaw = Mathf.Clamp(Mathf.Atan2(localH.x, Mathf.Max(0.05f, localH.z)) * Mathf.Rad2Deg, -48f, 48f);
                        pitch = Mathf.Clamp(-Mathf.Atan2(toT.y, Mathf.Max(0.25f, horiz.magnitude)) * Mathf.Rad2Deg, -18f, 20f);
                    }
                }
            }
            BlendBone(head, headRest, pitch, yaw, 0f, damp);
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
