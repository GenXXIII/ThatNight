using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum KhmerAnimMode
    {
        IdleWarm,
        WalkNatural,
        WalkSompeah,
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
        SeatedFloorNormal,
        BachPkaThrowSeated,
        SeatedChairCalm,
        SeatedConverse,
        SeatedSampeahGreet,
        SeatedLaugh,
        BrideMirrorTouchUp,
        StandingConverse,
        UrgentPointAlert,
        ShockedGasp,
        SeatedDining,
        GaatSahCut,
        TeaPourOffer,
        PopilPass,
        WristTieBless,
        ChongDaiReceive,
        BlessingReachSeated,
        ClapCheerSeated,
        RingCakeExchange,
        McSpeech,
        NecklaceTouch,
        BlessingReach,
        DesperateCall,
        JumpLeap,
        TranceWalkAndBolt,
        PanickedChaseReach,
        SprintRun,
        SearchFlashlight,
        KneelSearchInspect,
        ElderInspectCountTrays,
        SeatedRingExchange,
        KneelIncensePray,
        MonkSeatedChant,
        MonkSprinkleHolyWater,
        KneelPestlePoundLak,
        SampeahPhtimKrab,
        PopilWaveSmoke,
        BrideCarryPhanWalk,
        BedShockWake,
        HoldNokiaPhone,
        MirrorAdjustSbai,
        ForestCollapseGrief
    }

    public enum KhmerEmotion
    {
        Neutral,
        Joyful,
        Reverent,
        Puzzled,
        Uneasy,
        Entranced,
        Worried,
        Terrified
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
    public sealed partial class KhmerHumanAnimator : MonoBehaviour
    {
        public KhmerAnimMode mode = KhmerAnimMode.IdleWarm;
        public KhmerEmotion emotion = KhmerEmotion.Neutral;
        public float phaseOffset;
        public float jumpProgress;
        public bool isMale;
        public bool dignifiedGait;
        public Transform lookTarget;
        public Vector3? lookWorldPos;
        /// <summary>Optional narrative speaker role for automatic dialogue lip-sync (Bride, Groom, Mother, Guest).</summary>
        public DialogueSpeaker? dialogueRole;
        /// <summary>Exact cue name for actors sharing a dialogue role, such as individual guests.</summary>
        public string dialogueName;
        /// <summary>Enables 2-bone analytical Leg IK & exact terrain/stair foot grounding (enable on heroes, front rows & stair walkers).</summary>
        public bool enableFootIK;
        /// <summary>Optional gentle hand-holding world target (e.g., Groom grabbing Bride's golden Sbai).</summary>
        public Transform holdLeftHandTarget;
        public Transform holdRightHandTarget;
        /// <summary>Stable world-space midpoint hand-holding targets (prevents circular IK feedback when two actors hold hands!).</summary>
        public Vector3? holdLeftHandWorldPos;
        public Vector3? holdRightHandWorldPos;
        /// <summary>Independent world target for UrgentPointAlert arm IK so a character can look at one person while pointing at the house/forest!</summary>
        public Vector3? pointWorldPos;

        KhmerAnimMode lastAppliedMode = KhmerAnimMode.IdleWarm;
        float modeBlendTimer = 1f;

        Transform pelvis, spine, spine1, spine2, neck, head;
        Transform lClavicle, rClavicle;
        Transform lUpperArm, rUpperArm, lForearm, rForearm, lHand, rHand;
        Transform lThigh, rThigh, lCalf, rCalf, lFoot, rFoot, lToe, rToe;

        // Full 30-joint finger articulation (12 finger phalanges + 3 thumb joints per hand)
        Transform[] lFingers;
        Transform[] rFingers;
        Quaternion[] lFingerRests;
        Quaternion[] rFingerRests;
        float[] fingerCurlScale;
        Transform[] lThumbJoints;
        Transform[] rThumbJoints;
        Quaternion[] lThumbRests;
        Quaternion[] rThumbRests;

        // Shared 22-bone facial animation & dialogue lip-sync rig
        readonly KhmerFaceSyncRig faceRig = new();
        float speechGestureWeight;

        // Optional carried ceremonial prop with physical LeftGrip / RightGrip handles for Arm IK
        Transform carriedPropRoot;
        Transform propLeftGrip;
        Transform propRightGrip;
        Vector3 propRestLocalPos;
        Quaternion propRestLocalRot = Quaternion.identity;

        Vector3 pelvisRestPos;
        Quaternion pelvisRest, spineRest, spine1Rest, spine2Rest, neckRest, headRest;
        Quaternion lClavRest, rClavRest;
        Quaternion lUpperRest, rUpperRest, lForeRest, rForeRest, lHandRest, rHandRest;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest, lFootRest, rFootRest, lToeRest, rToeRest;

        Vector3 curPelvisOff;
        Vector3 prevWorldPos;
        Vector3 prevForward;
        float smoothedSpeed;
        float lastGroundDistance;
        float lastStepDist3D;
        float smoothedTurnRate;
        float smoothedSlopePitch;
        float smoothedFootDeltaL;
        float smoothedFootDeltaR;
        float curHeadYawDeg;
        float curHeadPitchDeg;
        float prevSmoothedSpeed;
        float prevSmoothedTurn;
        float inertiaPitchDeg;
        float inertiaPitchVel;
        float inertiaRollDeg;
        float inertiaRollVel;
        float gaitPhase;
        float animClock;
        float personalCadence = 1f;
        float personalEnergy = 1f;
        bool initialized;
        bool hasPrevTransform;

        public Transform RightHandBone => rHand;
        public Transform LeftHandBone => lHand;
        public Transform HeadBone => head;

        public void SetPropGrips(Transform propRoot, Transform leftGrip, Transform rightGrip)
        {
            carriedPropRoot = propRoot;
            propLeftGrip = leftGrip;
            propRightGrip = rightGrip;
            if (propRoot)
            {
                propRestLocalPos = propRoot.localPosition;
                propRestLocalRot = propRoot.localRotation;
            }
        }

        public void ClearPropGrips()
        {
            if (carriedPropRoot)
            {
                carriedPropRoot.localPosition = propRestLocalPos;
                carriedPropRoot.localRotation = propRestLocalRot;
            }
            carriedPropRoot = null;
            propLeftGrip = null;
            propRightGrip = null;
        }

        public void Initialize(bool maleRig, float phase)
        {
            isMale = maleRig;
            phaseOffset = phase;
            // Subtle per-person organic variation so crowds never move like synchronized clones
            personalCadence = 0.93f + Mathf.Repeat(phase * 0.37f, 0.14f);
            personalEnergy = 0.90f + Mathf.Repeat(phase * 0.61f, 0.20f);
            gaitPhase = phase * 2.1f;
            CacheBones();
        }

        public void ResetMotionTracking()
        {
            prevWorldPos = transform.position;
            prevForward = transform.forward;
            lastGroundDistance = 0f;
            lastStepDist3D = 0f;
            smoothedTurnRate = 0f;
            prevSmoothedTurn = 0f;
            inertiaPitchDeg = 0f;
            inertiaPitchVel = 0f;
            inertiaRollDeg = 0f;
            inertiaRollVel = 0f;
            smoothedFootDeltaL = 0f;
            smoothedFootDeltaR = 0f;
            hasPrevTransform = true;
            // Pre-warm locomotion speed accurately to match real human walk / stair descent speeds
            switch (mode)
            {
                case KhmerAnimMode.WalkNatural:
                    smoothedSpeed = dignifiedGait ? 0.96f : 1.12f;
                    break;
                case KhmerAnimMode.WalkSompeah:
                    smoothedSpeed = 0.65f;
                    break;
                case KhmerAnimMode.CarryTrayWalk:
                case KhmerAnimMode.HoldPkaWalk:
                case KhmerAnimMode.BrideCarryPhanWalk:
                    smoothedSpeed = 1.00f;
                    break;
                case KhmerAnimMode.WalkStairsDown:
                    smoothedSpeed = 0.62f;
                    break;
                case KhmerAnimMode.RunStairsDown:
                    smoothedSpeed = 2.4f;
                    break;
                case KhmerAnimMode.TranceWalkAndBolt:
                    smoothedSpeed = 2.6f;
                    break;
                case KhmerAnimMode.SprintRun:
                case KhmerAnimMode.PanickedChaseReach:
                    smoothedSpeed = 4.6f;
                    break;
                case KhmerAnimMode.SearchFlashlight:
                    smoothedSpeed = 2.2f;
                    break;
                default:
                    smoothedSpeed = 0f;
                    break;
            }
            prevSmoothedSpeed = smoothedSpeed;
            lastAppliedMode = mode;
            modeBlendTimer = 1f;
        }

        /// <summary>
        /// Immediately settles all skeleton bones & IK into the current mode's target pose (called while
        /// screen is black between cuts so frame 0 fades in smoothly with ZERO arm/leg snapping glitches!).
        /// </summary>
        public void SnapPoseImmediate()
        {
            if (!initialized) CacheBones();
            ResetMotionTracking();
            float t = animClock + phaseOffset;
            // Two instant passes so multi-bone chains + 2-bone analytical Arm/Leg IK & Face settle to 100% accuracy!
            for (int pass = 0; pass < 2; pass++)
            {
                EvaluateActiveMode(t, 0.016f, 1f);
                ApplyFlexibleTorsoAndInertia(t, 0.016f, snapImmediate: true);
                ApplyPropAndHandOverlays(t, 1f);
                ApplyFootGroundingAndSlopeIK(0.016f, 1f, snapImmediate: true);
            }
            UpdateFaceSync(0.016f, t, snapImmediate: true);
        }

        void CacheBones()
        {
            if (initialized) return;
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                switch (tr.name)
                {
                    case "Bip01": pelvis = tr; break;
                    case "Bip01 Spine": spine = tr; break;
                    case "Bip01 Spine1": spine1 = tr; break;
                    case "Bip01 Spine2": spine2 = tr; break;
                    case "Bip01 Neck": neck = tr; break;
                    case "Bip01 Head": head = tr; break;
                    case "Bip01 L Clavicle": lClavicle = tr; break;
                    case "Bip01 R Clavicle": rClavicle = tr; break;
                    case "Bip01 L UpperArm": lUpperArm = tr; break;
                    case "Bip01 R UpperArm": rUpperArm = tr; break;
                    case "Bip01 L Forearm": lForearm = tr; break;
                    case "Bip01 R Forearm": rForearm = tr; break;
                    case "Bip01 L Hand": lHand = tr; break;
                    case "Bip01 R Hand": rHand = tr; break;
                    case "Bip01 L Thigh": lThigh = tr; break;
                    case "Bip01 R Thigh": rThigh = tr; break;
                    case "Bip01 L Calf": lCalf = tr; break;
                    case "Bip01 R Calf": rCalf = tr; break;
                    case "Bip01 L Foot": lFoot = tr; break;
                    case "Bip01 R Foot": rFoot = tr; break;
                    case "Bip01 L Toe0": lToe = tr; break;
                    case "Bip01 R Toe0": rToe = tr; break;
                }
            }

            // Cache all 22 facial expression, eye, eyelid, brow, cheek, lip & jaw bones
            faceRig.CacheBones(transform, phaseOffset + (isMale ? 3.7f : 1.1f));

            // IMMUTABLE standing rest pose matching Female_Adult_01.fbx & Male_Adult_01.fbx
            // Crucial: NEVER read pelvis/spine from a cloned Mother who might currently be seated!
            float malePelvisY = (pelvis && pelvis.localPosition.y > 0.86f && pelvis.localPosition.y < 1.08f)
                ? pelvis.localPosition.y
                : 0.965f;
            pelvisRestPos = new Vector3(0f, isMale ? malePelvisY : 0.92329f, 0f);
            pelvisRest = new Quaternion(-0.5f, 0.5f, 0.5f, 0.5f);
            spineRest = new Quaternion(0f, 0f, 0.01090f, 0.99994f);
            spine1Rest = new Quaternion(0f, 0f, 0.04302f, 0.99907f);
            spine2Rest = new Quaternion(0f, 0f, 0.02614f, 0.99966f);
            neckRest = new Quaternion(0f, 0f, -0.19071f, 0.98165f);
            headRest = Quaternion.identity;

            lClavRest = lClavicle ? lClavicle.localRotation : Quaternion.identity;
            rClavRest = rClavicle ? rClavicle.localRotation : Quaternion.identity;

            // Relaxed arms-down standing rest rotations for Bip01 UpperArm (FBX bind pose is T-pose)
            lUpperRest = Quaternion.Euler(5.35f, 277.5f, 354.74f);
            rUpperRest = Quaternion.Euler(354.65f, 82.5f, 354.74f);
            lForeRest = new Quaternion(0f, 0f, 0.20290f, 0.97920f);
            rForeRest = new Quaternion(0f, 0f, 0.20290f, 0.97920f);
            lHandRest = new Quaternion(-0.67395f, -0.09312f, -0.06877f, 0.72966f);
            rHandRest = new Quaternion(0.67395f, 0.09312f, -0.06877f, 0.72966f);

            lThighRest = new Quaternion(0.04547f, 0.98888f, 0.13938f, 0.02488f);
            rThighRest = new Quaternion(0.04547f, 0.98888f, -0.13937f, -0.02488f);
            lCalfRest = new Quaternion(0f, 0f, 0.00055f, 1f);
            rCalfRest = new Quaternion(0f, 0f, 0.00055f, 1f);
            lFootRest = new Quaternion(0.01478f, 0.02790f, -0.04091f, 0.99866f);
            rFootRest = new Quaternion(-0.01478f, -0.02790f, -0.04091f, 0.99866f);
            lToeRest = lToe ? lToe.localRotation : Quaternion.identity;
            rToeRest = rToe ? rToe.localRotation : Quaternion.identity;

            // Cache ALL 30 articulated finger phalanges (proximal + intermediate + distal + 3-joint thumbs)
            // with graduated anatomical curl weights (index straighter, pinky curls slightly tighter!)
            string[] lNames =
            {
                "Bip01 L Finger1",  "Bip01 L Finger2",  "Bip01 L Finger3",  "Bip01 L Finger4",
                "Bip01 L Finger11", "Bip01 L Finger21", "Bip01 L Finger31", "Bip01 L Finger41",
                "Bip01 L Finger12", "Bip01 L Finger22", "Bip01 L Finger32", "Bip01 L Finger42",
            };
            string[] rNames =
            {
                "Bip01 R Finger1",  "Bip01 R Finger2",  "Bip01 R Finger3",  "Bip01 R Finger4",
                "Bip01 R Finger11", "Bip01 R Finger21", "Bip01 R Finger31", "Bip01 R Finger41",
                "Bip01 R Finger12", "Bip01 R Finger22", "Bip01 R Finger32", "Bip01 R Finger42",
            };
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
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity,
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
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity,
            };
            fingerCurlScale = new[]
            {
                0.86f, 1.00f, 1.10f, 1.22f, // Proximal knuckles (index -> pinky)
                0.92f, 1.05f, 1.14f, 1.24f, // Middle phalanges
                0.76f, 0.88f, 0.95f, 1.04f, // Distal fingertips
            };
            lFingers = new Transform[lNames.Length];
            rFingers = new Transform[rNames.Length];
            for (int i = 0; i < lNames.Length; i++)
            {
                lFingers[i] = FindDeep(transform, lNames[i]);
                rFingers[i] = FindDeep(transform, rNames[i]);
            }
            lThumbJoints = new[]
            {
                FindDeep(transform, "Bip01 L Finger0"),
                FindDeep(transform, "Bip01 L Finger01"),
                FindDeep(transform, "Bip01 L Finger02"),
            };
            rThumbJoints = new[]
            {
                FindDeep(transform, "Bip01 R Finger0"),
                FindDeep(transform, "Bip01 R Finger01"),
                FindDeep(transform, "Bip01 R Finger02"),
            };
            lThumbRests = new[]
            {
                new Quaternion(0.7068f, -0.3075f, 0.0160f, 0.6368f),
                Quaternion.identity,
                Quaternion.identity,
            };
            rThumbRests = new[]
            {
                new Quaternion(-0.7068f, 0.3075f, 0.0160f, 0.6368f),
                Quaternion.identity,
                Quaternion.identity,
            };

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
            float frameDt = Time.deltaTime;
            float dt = Mathf.Min(frameDt, 0.05f);
            if (dt <= 0.00001f) return;

            // Keep dance and gesture time aligned with real time during a slow frame.
            animClock += frameDt;
            float t = animClock + phaseOffset;

            // Measure real ground velocity & turn rate every frame so footsteps lock to ground movement!
            if (!hasPrevTransform)
            {
                prevWorldPos = transform.position;
                prevForward = transform.forward;
                hasPrevTransform = true;
            }
            Vector3 delta3D = transform.position - prevWorldPos;
            float dist3D = delta3D.magnitude;
            Vector3 delta = new Vector3(delta3D.x, 0f, delta3D.z);
            float rawSpeed = delta.magnitude / frameDt;
            // Ignore huge shot-cut teleports (> 14 m/s), while keeping natural walk speeds cleanly locked even under fast review capture!
            bool highSpeedMode = mode == KhmerAnimMode.SprintRun || mode == KhmerAnimMode.PanickedChaseReach
                              || mode == KhmerAnimMode.RunStairsDown || mode == KhmerAnimMode.TranceWalkAndBolt;
            float maxPlausible = highSpeedMode ? 18f : 12f;
            if (rawSpeed > maxPlausible || dist3D > maxPlausible * frameDt)
            {
                rawSpeed = 0f;
                dist3D = 0f;
            }
            lastGroundDistance = rawSpeed > 0f ? delta.magnitude : 0f;
            lastStepDist3D = dist3D;
            // Keep walking cadence within calm natural human range
            if (mode == KhmerAnimMode.WalkNatural || mode == KhmerAnimMode.CarryTrayWalk
                || mode == KhmerAnimMode.HoldPkaWalk || mode == KhmerAnimMode.BrideCarryPhanWalk)
                rawSpeed = Mathf.Min(rawSpeed, 1.45f);
            else if (mode == KhmerAnimMode.WalkStairsDown)
                rawSpeed = Mathf.Min(rawSpeed, 0.80f);

            float yawDelta = Vector3.SignedAngle(prevForward, transform.forward, Vector3.up);
            float rawTurn = Mathf.Clamp(yawDelta / frameDt, -220f, 220f);

            prevWorldPos = transform.position;
            prevForward = transform.forward;

            float velDamp = 1f - Mathf.Exp(-9f * dt);
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, velDamp);
            smoothedTurnRate = Mathf.Lerp(smoothedTurnRate, rawTurn, velDamp);

            if (mode != lastAppliedMode)
            {
                lastAppliedMode = mode;
                modeBlendTimer = 0f;
                speechGestureWeight = 0f;
            }
            modeBlendTimer = Mathf.Min(1f, modeBlendTimer + dt * 2.6f);
            float transitionEase = Mathf.Lerp(6.2f, 14.0f, Mathf.SmoothStep(0f, 1f, modeBlendTimer));
            float damp = 1f - Mathf.Exp(-transitionEase * dt);

            EvaluateActiveMode(t, dt, damp);
            ApplyLiveSpeechHandAndListenerOverlay(t, dt, damp);
            ApplyFlexibleTorsoAndInertia(t, dt, snapImmediate: false);
            ApplyPropAndHandOverlays(t, damp);
            ApplyFootGroundingAndSlopeIK(dt, damp, snapImmediate: false);
            UpdateFaceSync(dt, t, snapImmediate: false);
        }

        void EvaluateActiveMode(float t, float dt, float damp)
        {
            switch (mode)
            {
                case KhmerAnimMode.IdleWarm:
                    ApplyIdleWarm(t, damp);
                    break;
                case KhmerAnimMode.WalkNatural:
                    ApplyHumanWalk(t, dt, damp, carryingTray: false, holdingPka: false);
                    break;
                case KhmerAnimMode.WalkSompeah:
                    ApplyHumanWalk(t, dt, damp, carryingTray: false, holdingPka: false);
                    BlendBone(neck, neckRest, 3.0f + Mathf.Sin(t * 1.45f + phaseOffset) * 2.2f, 0f, 0f, damp);
                    ApplyAuthenticSompeahArms(
                        chestLift: 0.048f + Mathf.Sin(t * 1.45f + phaseOffset) * 0.014f,
                        forwardReach: 0.250f,
                        damp: Mathf.Max(damp, 0.72f));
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
                case KhmerAnimMode.SeatedFloorNormal:
                    ApplySeatedFloorNormal(t, damp);
                    break;
                case KhmerAnimMode.BachPkaThrowSeated:
                    ApplyBachPkaThrowSeated(t, damp);
                    break;
                case KhmerAnimMode.SeatedChairCalm:
                    ApplySeatedChairCalm(t, damp);
                    break;
                case KhmerAnimMode.SeatedConverse:
                    ApplySeatedConverse(t, damp);
                    break;
                case KhmerAnimMode.SeatedSampeahGreet:
                    ApplySeatedSampeahGreet(t, damp);
                    break;
                case KhmerAnimMode.SeatedLaugh:
                    ApplySeatedLaugh(t, damp);
                    break;
                case KhmerAnimMode.BrideMirrorTouchUp:
                    ApplyBrideMirrorTouchUp(t, damp);
                    break;
                case KhmerAnimMode.StandingConverse:
                    ApplyStandingConverse(t, damp);
                    break;
                case KhmerAnimMode.UrgentPointAlert:
                    ApplyUrgentPointAlert(t, damp);
                    break;
                case KhmerAnimMode.ShockedGasp:
                    ApplyShockedGasp(t, damp);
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
                case KhmerAnimMode.ChongDaiReceive:
                    ApplyChongDaiReceive(t, damp);
                    break;
                case KhmerAnimMode.BlessingReachSeated:
                    ApplyBlessingReachSeated(t, damp);
                    break;
                case KhmerAnimMode.ClapCheerSeated:
                    ApplyClapCheerSeated(t, damp);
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
                case KhmerAnimMode.TranceWalkAndBolt:
                    ApplyTranceWalkAndBolt(t, dt, damp);
                    break;
                case KhmerAnimMode.PanickedChaseReach:
                    ApplyPanickedChaseReach(t, dt, damp);
                    break;
                case KhmerAnimMode.SprintRun:
                    ApplyHumanRun(t, dt, damp, holdingFlashlight: false);
                    break;
                case KhmerAnimMode.SearchFlashlight:
                    ApplyHumanRun(t, dt, damp, holdingFlashlight: true);
                    break;
                case KhmerAnimMode.KneelSearchInspect:
                    ApplyKneelSearchInspect(t, damp);
                    break;
                case KhmerAnimMode.ElderInspectCountTrays:
                    ApplyElderInspectCountTrays(t, damp);
                    break;
                case KhmerAnimMode.SeatedRingExchange:
                    ApplySeatedRingExchange(t, damp);
                    break;
                case KhmerAnimMode.KneelIncensePray:
                    ApplyKneelIncensePray(t, damp);
                    break;
                case KhmerAnimMode.MonkSeatedChant:
                    ApplyMonkSeatedChant(t, damp);
                    break;
                case KhmerAnimMode.MonkSprinkleHolyWater:
                    ApplyMonkSprinkleHolyWater(t, damp);
                    break;
                case KhmerAnimMode.KneelPestlePoundLak:
                    ApplyKneelPestlePoundLak(t, damp);
                    break;
                case KhmerAnimMode.SampeahPhtimKrab:
                    ApplySampeahPhtimKrab(t, damp);
                    break;
                case KhmerAnimMode.PopilWaveSmoke:
                    ApplyPopilWaveSmoke(t, damp);
                    break;
                case KhmerAnimMode.BrideCarryPhanWalk:
                    ApplyBrideCarryPhanWalk(t, dt, damp);
                    break;
                case KhmerAnimMode.BedShockWake:
                    ApplyBedShockWake(t, damp);
                    break;
                case KhmerAnimMode.HoldNokiaPhone:
                    ApplyHoldNokiaPhone(t, damp);
                    break;
                case KhmerAnimMode.MirrorAdjustSbai:
                    ApplyMirrorAdjustSbai(t, damp);
                    break;
                case KhmerAnimMode.ForestCollapseGrief:
                    ApplyForestCollapseGrief(t, damp);
                    break;
            }
        }

        void ApplyPropAndHandOverlays(float t, float damp)
        {
            // Offset from Bip01 Hand (wrist joint) to the true closed palm/finger grip center (~6.2cm forward along fingers)
            // so hands grip DIRECTLY ON every tray, Jerng Pean bowl, Pka Sla stem, sword hilt, Sbai ribbon & clasped hand!
            const float palmOffset = 0.062f;

            // 1. Lock BOTH palms physically onto carried ceremonial prop rims/stems via zero-lag 2-bone Arm IK
            if ((mode == KhmerAnimMode.CarryTrayWalk || mode == KhmerAnimMode.HoldPkaWalk || mode == KhmerAnimMode.BrideCarryPhanWalk) && propLeftGrip && propRightGrip)
            {
                if (carriedPropRoot)
                {
                    float walkAmt = Mathf.Clamp01(smoothedSpeed / 0.55f);
                    float counterBob = walkAmt > 0.05f
                        ? (Mathf.Cos(gaitPhase * 2f) * 0.008f * walkAmt)
                        : (Mathf.Sin(t * 1.65f * personalCadence) * 0.0035f);
                    float counterSway = walkAmt > 0.05f ? (-Mathf.Sin(gaitPhase) * 0.006f * walkAmt) : 0f;
                    carriedPropRoot.localPosition = propRestLocalPos + new Vector3(counterSway, counterBob, 0f);
                }

                Vector3 fwd = transform.forward;
                Vector3 up = transform.up;
                Vector3 right = transform.right;
                bool isTray = mode == KhmerAnimMode.CarryTrayWalk;
                // Full immediate IK lock (1.0f) so palms NEVER lag behind moving props!
                const float ikDamp = 1.0f;

                if (lUpperArm && lForearm && lHand)
                {
                    Vector3 lElbow = lUpperArm.position - up * 0.30f - right * 0.08f - fwd * 0.09f;
                    Vector3 lPalm = isTray ? (up * 0.96f + right * 0.28f).normalized : right;
                    Vector3 lFing = isTray ? (fwd * 0.90f + right * 0.40f + up * 0.16f).normalized : (fwd * 0.88f + right * 0.45f).normalized;
                    Vector3 lWristTarget = propLeftGrip.position - lFing * palmOffset;
                    SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, lWristTarget, lElbow, lPalm, lFing, ikDamp);
                    BlendHandFingers(isLeft: true, curlDeg: isTray ? 18f : 56f, damp: ikDamp);
                }
                if (rUpperArm && rForearm && rHand)
                {
                    Vector3 rElbow = rUpperArm.position - up * 0.30f + right * 0.08f - fwd * 0.09f;
                    Vector3 rPalm = isTray ? (up * 0.96f - right * 0.28f).normalized : -right;
                    Vector3 rFing = isTray ? (fwd * 0.90f - right * 0.40f + up * 0.16f).normalized : (fwd * 0.88f - right * 0.45f).normalized;
                    Vector3 rWristTarget = propRightGrip.position - rFing * palmOffset;
                    SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, rWristTarget, rElbow, rPalm, rFing, ikDamp);
                    BlendHandFingers(isLeft: false, curlDeg: isTray ? 18f : 56f, damp: ikDamp);
                }
            }

            // 2. Direct-palm Hand-holding / Pillow Resting (Chong Dai) / Golden Sbai / Sword holding IK overlays (zero lag!)
            bool palmUpRest = mode == KhmerAnimMode.ChongDaiReceive;
            bool wristTie = mode == KhmerAnimMode.WristTieBless;
            Vector3? lTarget = holdLeftHandWorldPos ?? (holdLeftHandTarget ? (Vector3?)holdLeftHandTarget.position : null);
            if (lTarget.HasValue && lUpperArm && lForearm && lHand)
            {
                Vector3 tgt = lTarget.Value;
                Vector3 elbowHint = lUpperArm.position - transform.up * 0.28f - transform.right * 0.14f - transform.forward * 0.06f;
                Vector3 fDir = palmUpRest ? transform.forward : (tgt - lForearm.position);
                fDir = fDir.sqrMagnitude > 1e-4f ? fDir.normalized : transform.forward;
                Vector3 pNorm = palmUpRest ? transform.up : (wristTie ? -transform.up : transform.right);
                Vector3 wristTgt = tgt - fDir * (palmUpRest ? 0.045f : palmOffset);
                SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, wristTgt, elbowHint, palmNormalWorld: pNorm, fingerDirWorld: fDir, damp: 1.0f);
                BlendHandFingers(isLeft: true, curlDeg: palmUpRest ? 10f : (wristTie ? 38f : 58f), damp: 1.0f);
            }
            Vector3? rTarget = holdRightHandWorldPos ?? (holdRightHandTarget ? (Vector3?)holdRightHandTarget.position : null);
            if (rTarget.HasValue && rUpperArm && rForearm && rHand)
            {
                Vector3 tgt = rTarget.Value;
                Vector3 elbowHint = rUpperArm.position - transform.up * 0.28f + transform.right * 0.14f - transform.forward * 0.06f;
                Vector3 fDir = palmUpRest ? transform.forward : (tgt - rForearm.position);
                fDir = fDir.sqrMagnitude > 1e-4f ? fDir.normalized : transform.forward;
                Vector3 pNorm = palmUpRest ? transform.up : (wristTie ? -transform.up : -transform.right);
                Vector3 wristTgt = tgt - fDir * (palmUpRest ? 0.045f : palmOffset);
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, wristTgt, elbowHint, palmNormalWorld: pNorm, fingerDirWorld: fDir, damp: 1.0f);
                BlendHandFingers(isLeft: false, curlDeg: palmUpRest ? 10f : (wristTie ? 42f : 60f), damp: 1.0f);
            }
        }

        // =========================================================================
        // 1. REALISTIC HUMAN STANDING IDLE (WEIGHT SHIFT + BREATHING + MICRO-GLANCES)
        // =========================================================================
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
            float strideBlend = Mathf.Clamp01(effSpeed / 0.45f);

            if (effSpeed > 0.03f)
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
                float armAmp = (dignifiedGait ? (isMale ? 28.0f : 24.0f) : (isMale ? 34.0f : 29.0f)) * amp;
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
            BlendBone(spine, spineRest, 2.5f + sinB * 2.5f, -sinB * 9.5f, cosB * 4.2f, damp);
            BlendBone(spine1, spine1Rest, 1.8f, -sinB * 7.5f, cosB * 2.6f, damp);
            BlendBone(spine2, spine2Rest, 1.5f, sinB * 5.5f, -cosB * 2.2f, damp);
            BlendBone(neck, neckRest, -2.0f + dblB * 2.8f, -sinB * 7.5f, cosB * 4.5f, damp);
            ApplyHeadLook(-2f + halfB * 4f, sinB * 15f, damp);

            // Clavicles lift gracefully as alternating Romvong arms sweep up and down
            BlendBone(lClavicle, lClavRest, -3f, cosB * 5f, -6f - Mathf.Max(0f, -sinB) * 5f, damp);
            BlendBone(rClavicle, rClavRest, -3f, cosB * 5f, 6f + Mathf.Max(0f, sinB) * 5f, damp);

            // Alternating high/low figure-8 Romvong arms + circular lotus-hand wrist flourishes!
            float lLift = -56f + sinB * 25f * personalEnergy;
            float rLift = -56f - sinB * 25f * personalEnergy;
            BlendBone(lUpperArm, lUpperRest, lLift, 28f + cosB * 18f, -18f + sinB * 10f, damp);
            BlendBone(rUpperArm, rUpperRest, rLift, -28f + cosB * 18f, 18f + sinB * 10f, damp);
            BlendBone(lForearm, lForeRest, -50f + cosB * 18f, 18f + sinB * 14f, 0f, damp);
            BlendBone(rForearm, rForeRest, -50f - cosB * 18f, -18f + sinB * 14f, 0f, damp);
            BlendBone(lHand, lHandRest, -22f + dblB * 18f, 0f, -18f + cosB * 16f, damp);
            BlendBone(rHand, rHandRest, -22f - dblB * 18f, 0f, 18f + cosB * 16f, damp);
            // Graceful arched-back Cambodian Kbach dance fingers!
            BlendFingers(curlDeg: isMale ? 4f : -14f, damp: damp);

            // Rhythmic heel-toe circle stepping synced to actual circle motion!
            float stepAmp = smoothedSpeed > 0.15f ? 1.15f : 0.78f;
            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, (-6f - lStep * 24f) * stepAmp, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, (-6f - rStep * 24f) * stepAmp, 4f, 0f, damp);
            BlendBone(lCalf, lCalfRest, (12f + lStep * 36f) * stepAmp, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, (12f + rStep * 36f) * stepAmp, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -lStep * 12f + rStep * 10f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -rStep * 12f + lStep * 10f, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, -rStep * 14f, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, -lStep * 14f, 0f, 0f, damp);
        }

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
            float spread = 11f + (1f - clap) * 19f;
            BlendBone(lUpperArm, lUpperRest, -36f, 24f - (1f - clap) * 8f, -12f, damp);
            BlendBone(rUpperArm, rUpperRest, -36f, -24f + (1f - clap) * 8f, 12f, damp);
            BlendBone(lForearm, lForeRest, -62f, spread, 0f, damp);
            BlendBone(rForearm, rForeRest, -62f, -spread, 0f, damp);
            BlendBone(lHand, lHandRest, -8f, 0f, 12f, damp);
            BlendBone(rHand, rHandRest, -8f, 0f, -12f, damp);
            BlendFingers(curlDeg: -4f, damp: damp); // Open clapping palms!

            BlendBone(lThigh, lThighRest, -4f - bounce * 170f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, -4f - bounce * 170f, 0f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 8f + bounce * 320f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 8f + bounce * 320f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        void ApplySampeahBow(float t, float damp)
        {
            // Authentic upright Khmer Sompeah: pelvis, lower back, and belly stay straight upright
            // (NO whole-body bending and NO waist/belly leaning forward!).
            // Palms press neatly together at chest/chin level with only a subtle, graceful neck & head inclination.
            float bow = 0.5f + 0.5f * Mathf.Sin(t * 1.15f);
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
            float bow = 0.5f + 0.5f * Mathf.Sin(t * 0.68f);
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
            float reachWave = Mathf.SmoothStep(0.15f, 0.85f, 0.5f + 0.5f * Mathf.Sin(t * 2.8f + phaseOffset));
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

        float GetSpeechGestureWeight()
        {
            var narr = ChapterOneNarrative.Instance;
            float target = IsCurrentlySpeaking()
                ? (narr.IsVoiceAudioPlaying ? Mathf.Clamp01(narr.CurrentVoiceAmplitude * 3.5f) : 0.65f)
                : 0f;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float response = target > speechGestureWeight ? 9f : 3.5f;
            speechGestureWeight = Mathf.Lerp(speechGestureWeight, target, 1f - Mathf.Exp(-response * dt));
            return speechGestureWeight;
        }

        /// <summary>
        /// Real human seated conversation: automatically lifts hands off lap into warm expressive Khmer
        /// speaking gestures while talking, and settles into attentive listening nods when the partner speaks!
        /// </summary>
        void ApplySeatedConverse(float t, float damp)
        {
            float speaking = GetSpeechGestureWeight();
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

            float emph = 0.5f + 0.5f * Mathf.Sin(t * 1.95f + phaseOffset);
            // Expressive organic human speaking hand gestures synced to speech & cadence (never frozen in lap!)
            float phraseAccent = Mathf.SmoothStep(0.15f, 1.0f, 0.5f + 0.5f * Mathf.Sin(t * 1.25f + phaseOffset));
            float voiceBoost = 0.42f + smoothedAudioPulse * 0.58f;
            float armGesture = speaking * Mathf.Clamp01(phraseAccent * voiceBoost * 0.88f);
            BlendBone(lUpperArm, lUpperRest, Mathf.Lerp(-20f + breath * 1.4f, -30f - emph * 10f + g2 * 5f, armGesture), Mathf.Lerp(14f, 16f + g1 * 5f, armGesture), Mathf.Lerp(-6f, -9f, armGesture), damp);
            BlendBone(rUpperArm, rUpperRest, Mathf.Lerp(-20f + breath * 1.4f, -38f - emph * 18f - g1 * 8f, armGesture), Mathf.Lerp(-14f, -18f + g2 * 7f, armGesture), Mathf.Lerp(6f, 12f + emph * 5f, armGesture), damp);
            BlendBone(lForearm, lForeRest, Mathf.Lerp(-54f + breath * 2f, -68f - g2 * 12f, armGesture), Mathf.Lerp(22f, 16f, armGesture), 0f, damp);
            BlendBone(rForearm, rForeRest, Mathf.Lerp(-54f + breath * 2f, -74f + g1 * 18f, armGesture), Mathf.Lerp(-22f, -14f, armGesture), 0f, damp);
            BlendBone(lHand, lHandRest, Mathf.Lerp(8f, -4f + g2 * 10f, armGesture), 0f, Mathf.Lerp(-6f, -10f, armGesture), damp);
            BlendBone(rHand, rHandRest, Mathf.Lerp(8f, -12f - g1 * 15f, armGesture), 0f, Mathf.Lerp(6f, 12f, armGesture), damp);
            BlendFingers(curlDeg: Mathf.Lerp(16f, 8f, armGesture), damp: damp);
            ApplySeatedLegs(damp);
        }

        /// <summary>
        /// Genuine joyful human seated laughter: rhythmic diaphragmatic shoulder/chest chuckle bounce,
        /// playful head tilt, and warm hand-to-chest (Bride) / open joyful gesture (Groom)!
        /// </summary>
        void ApplySeatedLaugh(float t, float damp)
        {
            float chuckle = Mathf.Sin(t * 9.2f + phaseOffset);
            float wave = Mathf.Sin(t * 2.1f + phaseOffset);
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

            if (!isMale)
            {
                // Graceful shy/joyful Cambodian bridal laugh: right hand rises softly near collarbone/mouth, left rests warmly!
                BlendBone(lUpperArm, lUpperRest, -22f, 15f, -7f, damp);
                BlendBone(lForearm, lForeRest, -56f, 20f, 0f, damp);
                BlendBone(lHand, lHandRest, 8f, 0f, -6f, damp);
                BlendBone(rUpperArm, rUpperRest, -52f + chuckle * 3.5f, -28f, 10f, damp);
                BlendBone(rForearm, rForeRest, -102f + chuckle * 4.0f, -18f, 0f, damp);
                BlendBone(rHand, rHandRest, 14f, 0f, 12f, damp);
                BlendFingers(curlDeg: 14f, damp: damp);
            }
            else
            {
                // Warm open joyful groom laugh leaning playfully forward!
                BlendBone(lUpperArm, lUpperRest, -28f + wave * 6f, 16f, -9f, damp);
                BlendBone(rUpperArm, rUpperRest, -34f - wave * 8f, -16f, 11f, damp);
                BlendBone(lForearm, lForeRest, -58f + chuckle * 5f, 16f, 0f, damp);
                BlendBone(rForearm, rForeRest, -52f - chuckle * 6f, -14f, 0f, damp);
                BlendBone(lHand, lHandRest, -6f, 0f, -8f, damp);
                BlendBone(rHand, rHandRest, -10f, 0f, 10f, damp);
                BlendFingers(curlDeg: 8f, damp: damp);
            }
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

        /// <summary>
        /// Expressive standing human conversation (Mother in bedroom, Mother &amp; Auntie Sreymom at evening party):
        /// automatically gestures warmly with open palms when speaking and nods attentively while listening!
        /// </summary>
        void ApplyStandingConverse(float t, float damp)
        {
            float speaking = GetSpeechGestureWeight();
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

            float lift = 0.5f + 0.5f * Mathf.Sin(t * 1.85f + phaseOffset);
            // Natural lively Cambodian standing conversation gestures (open warm hands while speaking!)
            float phraseAccent = Mathf.SmoothStep(0.15f, 1.0f, 0.5f + 0.5f * Mathf.Sin(t * 1.30f + phaseOffset));
            float voiceBoost = 0.44f + smoothedAudioPulse * 0.56f;
            float armGesture = speaking * Mathf.Clamp01(phraseAccent * voiceBoost * 0.86f);
            BlendBone(lUpperArm, lUpperRest, Mathf.Lerp(-4f + breath * 1.2f, -26f - lift * 12f + g2 * 6f, armGesture), Mathf.Lerp(10f, 15f, armGesture), Mathf.Lerp(-5f, -9f, armGesture), damp);
            BlendBone(rUpperArm, rUpperRest, Mathf.Lerp(-4f + breath * 1.2f, -36f - lift * 18f - g1 * 8f, armGesture), Mathf.Lerp(-10f, -18f, armGesture), Mathf.Lerp(5f, 12f + lift * 5f, armGesture), damp);
            BlendBone(lForearm, lForeRest, Mathf.Lerp(-14f, -64f + g2 * 12f, armGesture), 16f, 0f, damp);
            BlendBone(rForearm, rForeRest, Mathf.Lerp(-14f, -70f - g1 * 18f, armGesture), Mathf.Lerp(-16f, -14f, armGesture), 0f, damp);
            BlendBone(lHand, lHandRest, Mathf.Lerp(8f, -6f + g2 * 10f, armGesture), 0f, Mathf.Lerp(-6f, -10f, armGesture), damp);
            BlendBone(rHand, rHandRest, Mathf.Lerp(8f, -12f - g1 * 14f, armGesture), 0f, Mathf.Lerp(6f, 12f, armGesture), damp);
            BlendFingers(curlDeg: Mathf.Lerp(16f, 6f, armGesture), damp: damp);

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
            float eatPh = Mathf.Sin(t * 0.78f + phaseOffset * 1.7f);
            float lift = Mathf.SmoothStep(0.15f, 0.95f, Mathf.Clamp01(eatPh));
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
            // Natural, relaxed happy wedding circle dance: comfortable shoulder/hip groove,
            // cheerful chest-level swaying arms & natural stepping around the circle (not stiff or formal Romvong!)
            float beat = t * 4.6f * personalCadence;
            float sinB = Mathf.Sin(beat);
            float cosB = Mathf.Cos(beat);
            float dblB = Mathf.Sin(beat * 2f);
            float hop = Mathf.Abs(sinB) * 0.046f * personalEnergy;

            BlendPelvis(new Vector3(sinB * 0.052f, -0.022f + hop, 0f), 2.5f + dblB * 1.5f, sinB * 13f, -cosB * 5.0f, damp);
            BlendBone(spine, spineRest, 2.5f, -sinB * 9f, cosB * 3.8f, damp);
            BlendBone(spine1, spine1Rest, 1.5f, -sinB * 6f, cosB * 2.4f, damp);
            BlendBone(spine2, spine2Rest, 1.2f, sinB * 4f, -cosB * 2.0f, damp);
            BlendBone(neck, neckRest, -2f + dblB * 2.5f, -sinB * 6f, cosB * 4f, damp);
            ApplyHeadLook(-2f + dblB * 3f, sinB * 12f, damp);

            // Natural relaxed happy party arms swaying comfortably at chest/waist level!
            BlendBone(lClavicle, lClavRest, -3f, 5f, -5f - Mathf.Max(0f, sinB) * 3f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 5f + Mathf.Max(0f, -sinB) * 3f, damp);
            BlendBone(lUpperArm, lUpperRest, -36f + sinB * 18f, 16f + cosB * 12f, -16f, damp);
            BlendBone(rUpperArm, rUpperRest, -36f - sinB * 18f, -16f + cosB * 12f, 16f, damp);
            BlendBone(lForearm, lForeRest, -62f - cosB * 16f, 16f, 0f, damp);
            BlendBone(rForearm, rForeRest, -62f + cosB * 16f, -16f, 0f, damp);
            BlendBone(lHand, lHandRest, -6f + dblB * 12f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, -6f - dblB * 12f, 0f, 8f, damp);
            BlendFingers(curlDeg: 14f, damp: damp);

            // Natural happy stepping feet moving cleanly around the dance circle
            float lStep = Mathf.Clamp01(sinB);
            float rStep = Mathf.Clamp01(-sinB);
            BlendBone(lThigh, lThighRest, -8f - lStep * 22f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, -8f - rStep * 22f, 4f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 16f + lStep * 34f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 16f + rStep * 34f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -lStep * 10f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -rStep * 10f, 0f, 0f, damp);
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
                float smoothFadeL = Mathf.SmoothStep(0.003f, 0.028f, absL) * (1f - Mathf.SmoothStep(0.18f, 0.26f, absL));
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
                float smoothFadeR = Mathf.SmoothStep(0.003f, 0.028f, absR) * (1f - Mathf.SmoothStep(0.18f, 0.26f, absR));
                float wR = stanceR * smoothFadeR * 0.80f;
                if (wR > 0.01f)
                {
                    Vector3 tgtR = new Vector3(rFoot.position.x, rFoot.position.y + smoothedFootDeltaR, rFoot.position.z);
                    Vector3 kneeHintR = rThigh.position + transform.forward * 0.45f - transform.up * 0.35f + transform.right * 0.04f;
                    SolveTwoBoneLegIK(rThigh, rCalf, rFoot, tgtR, kneeHintR, nR, wR);
                }
            }
        }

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
                              : (mode == KhmerAnimMode.SeatedDining ? 0.55f : 0f)));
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
                    float bow = 0.5f + 0.5f * Mathf.Sin(t * 1.15f);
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

            for (int i = 0; i < fingers.Length; i++)
            {
                if (!fingers[i]) continue;
                float scale = (fingerCurlScale != null && i < fingerCurlScale.Length) ? fingerCurlScale[i] : 1f;
                Quaternion target = rests[i] * Quaternion.Euler(0f, 0f, -curlDeg * scale);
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
                    if (localH.z > -0.35f)
                    {
                        yaw = Mathf.Clamp(Mathf.Atan2(localH.x, Mathf.Max(0.05f, localH.z)) * Mathf.Rad2Deg, -54f, 54f);
                        pitch = Mathf.Clamp(-Mathf.Atan2(toT.y, Mathf.Max(0.25f, horiz.magnitude)) * Mathf.Rad2Deg, -22f, 24f);
                    }
                }
            }
            curHeadYawDeg   = Mathf.Lerp(curHeadYawDeg, yaw, damp);
            curHeadPitchDeg = Mathf.Lerp(curHeadPitchDeg, pitch, damp);

            // Distribute neck (34%) + head (66%) + natural organic human head-tilt roll on glances!
            if (neck && targetPos.HasValue)
                BlendBone(neck, neckRest, curHeadPitchDeg * 0.34f, curHeadYawDeg * 0.34f, -curHeadYawDeg * 0.05f, damp);

            float headShare = targetPos.HasValue ? 0.68f : 1.0f;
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
