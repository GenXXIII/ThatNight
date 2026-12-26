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
            leftPlant = rightPlant = default;
            speechGestureWeight = smoothedAudioPulse = speechAccent = listenerPitch = tableTalk = 0f;
            response = default;
            gestureTurn = -1;
            gesture = thoughtGlance = 0f;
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
            actionAge = 0f;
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
                RestoreBasePose();
                EvaluateActiveMode(t, 0.016f, 1f);
                SaveBasePose();
                ApplyFlexibleTorsoAndInertia(t, 0.016f, snapImmediate: true);
                ApplyPerformance(t, 1f);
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
            CacheSoles();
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

        // Keep the filtered base pose separate from this frame's additive
        // torso and speech rotations. Feeding them back makes posture depend on FPS.
        // Keep IK, prop contact, inertia and additive gestures out of the next frame's input.
        // Otherwise the previous elbow twist and slope correction accumulate over long shots.
        Transform[] poseBones;
        Quaternion[] baseRotations;
        bool hasBasePose;
        float actionAge;
        internal float phoneRaised = 1f;
        internal float wakeRise = 1f;
        internal Vector3? dressShoulder;
        internal float escortGrip = 1f;
        internal float comfortGrip;

        void RestoreBasePose()
        {
            if (!hasBasePose) return;
            for (int i = 0; i < poseBones.Length; ++i)
                if (poseBones[i]) poseBones[i].localRotation = baseRotations[i];
            hasBasePose = false;
        }

        void SaveBasePose()
        {
            if (poseBones == null)
            {
                poseBones = new[] { spine, spine1, spine2, neck, head, lClavicle, rClavicle,
                    lUpperArm, rUpperArm, lForearm, rForearm, lHand, rHand,
                    lThigh, rThigh, lCalf, rCalf, lFoot, rFoot, lToe, rToe };
                baseRotations = new Quaternion[poseBones.Length];
            }
            for (int i = 0; i < poseBones.Length; ++i)
                if (poseBones[i]) baseRotations[i] = poseBones[i].localRotation;
            hasBasePose = true;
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
                leftPlant = rightPlant = default;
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
                leftPlant = rightPlant = default;
                actionAge = 0f;
                lastAppliedMode = mode;
                modeBlendTimer = 0f;
                speechGestureWeight = 0f;
            }
            actionAge += frameDt;
            modeBlendTimer = Mathf.Min(1f, modeBlendTimer + frameDt * 2.6f);
            float transitionEase = Mathf.Lerp(6.2f, 14.0f, Mathf.SmoothStep(0f, 1f, modeBlendTimer));
            float damp = 1f - Mathf.Exp(-transitionEase * Mathf.Min(frameDt, .12f));

            RestoreBasePose();
            UpdateConversation(dt);
            EvaluateActiveMode(t, dt, damp);
            SaveBasePose();
            ApplyLiveSpeechHandAndListenerOverlay(t, dt, damp);
            ApplyFlexibleTorsoAndInertia(t, dt, snapImmediate: false);
            ApplyPerformance(t, damp);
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
                case KhmerAnimMode.SaravanDance:
                case KhmerAnimMode.HappyPartyDance:
                    ApplyPartnerDance(damp);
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
            float grip = mode == KhmerAnimMode.WalkStairsDown || mode == KhmerAnimMode.WalkNatural ? escortGrip : 1f;
            bool wristTie = mode == KhmerAnimMode.WristTieBless;
            bool comfort = comfortGrip > 0f && (mode == KhmerAnimMode.SeatedConverse || mode == KhmerAnimMode.StandingConverse);
            if (comfort) grip = comfortGrip;
            Vector3? lTarget = holdLeftHandWorldPos ?? (holdLeftHandTarget ? (Vector3?)holdLeftHandTarget.position : null);
            if (lTarget.HasValue && lUpperArm && lForearm && lHand)
            {
                Vector3 tgt = lTarget.Value;
                Vector3 elbowHint = lUpperArm.position - transform.up * 0.28f - transform.right * 0.14f - transform.forward * 0.06f;
                Vector3 fDir = palmUpRest ? transform.forward : (tgt - lForearm.position);
                fDir = fDir.sqrMagnitude > 1e-4f ? fDir.normalized : transform.forward;
                Vector3 pNorm = comfort ? -transform.up : palmUpRest ? transform.up : (wristTie ? -transform.up : transform.right);
                if (comfort) fDir = transform.forward;
                Vector3 wristTgt = tgt - fDir * (palmUpRest ? 0.045f : palmOffset);
                SolveTwoBoneArmIK(lUpperArm, lForearm, lHand, wristTgt, elbowHint, palmNormalWorld: pNorm, fingerDirWorld: fDir, damp: grip);
                BlendHandFingers(isLeft: true, curlDeg: palmUpRest ? 10f : (wristTie ? 38f : 30f), damp: grip);
            }
            Vector3? rTarget = holdRightHandWorldPos ?? (holdRightHandTarget ? (Vector3?)holdRightHandTarget.position : null);
            if (rTarget.HasValue && rUpperArm && rForearm && rHand)
            {
                Vector3 tgt = rTarget.Value;
                Vector3 elbowHint = rUpperArm.position - transform.up * 0.28f + transform.right * 0.14f - transform.forward * 0.06f;
                Vector3 fDir = palmUpRest ? transform.forward : (tgt - rForearm.position);
                fDir = fDir.sqrMagnitude > 1e-4f ? fDir.normalized : transform.forward;
                Vector3 pNorm = comfort || palmUpRest ? transform.up : (wristTie ? -transform.up : -transform.right);
                if (comfort) fDir = transform.forward;
                Vector3 wristTgt = tgt - fDir * (palmUpRest ? 0.045f : palmOffset);
                SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, wristTgt, elbowHint, palmNormalWorld: pNorm, fingerDirWorld: fDir, damp: grip);
                BlendHandFingers(isLeft: false, curlDeg: palmUpRest ? 10f : (wristTie ? 42f : 32f), damp: grip);
            }
        }

        // =========================================================================
        // 1. REALISTIC HUMAN STANDING IDLE (WEIGHT SHIFT + BREATHING + MICRO-GLANCES)
        // =========================================================================
    }
}
