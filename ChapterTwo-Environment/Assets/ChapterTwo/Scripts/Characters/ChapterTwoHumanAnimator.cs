using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public enum Ch2AnimMode
    {
        IdleOffice,
        DeskTyping,
        StandingConverse,
        WalkNatural,
        WalkCarryBag,
        HoldPhoneCall,
        SeatedExecutive,
        SeatedDaybed,
        PackDesk,
        InspectPhoto,
        CarDriving,
        StandOutsideCar,
        WalkFlashlight,
        Kneel,
        Struggle,
        MakeCoffee,
        DrinkCoffee,
        RideBike
    }

    /// <summary>
    /// Full-body 82-bone Bip01 biomechanical animator for Chapter 2 characters.
    /// Enforces true human joint constraints:
    /// - Shoulders (clavicle + upper arm) carry abduction/adduction & reach.
    /// - Elbows act strictly as 1-DOF anatomical hinges (no sideways elbow twisting/pinching).
    /// - Wrists stay within natural physiological flexion near rest orientation (no broken 90-deg snaps).
    /// - 2-bone Arm IK uses forward-outward pole vectors so elbows never fold behind or through the torso.
    /// </summary>
    public sealed partial class ChapterTwoHumanAnimator : MonoBehaviour
    {
        public Ch2AnimMode mode = Ch2AnimMode.IdleOffice;
        public Ch2Emotion emotion = Ch2Emotion.Neutral;
        public ChapterTwoSpeaker? dialogueRole;
        public float phaseOffset;
        public bool isMale = true;
        public Transform lookTarget;
        public Vector3? lookWorldPos;
        public Transform leftHandIkTarget;
        public Transform rightHandIkTarget;
        internal Transform handset;
        public float phoneRaise = 1f;
        internal bool phoneDialing;
        public float steeringAngleDeg;
        internal int Footfall { get; private set; }
        internal float braking;
        float fear, worry, curPhoneRaise = 1f;

        Transform pelvis, spine, spine1, spine2, neck, head;
        Transform lClavicle, rClavicle;
        Transform lUpperArm, rUpperArm, lForearm, rForearm, lHand, rHand;
        Transform lThigh, rThigh, lCalf, rCalf, lFoot, rFoot, lToe, rToe;

        Transform[] lFingers, rFingers, lThumbs, rThumbs;
        Quaternion[] lFingerRests, rFingerRests, lThumbRests, rThumbRests;
        float[] fingerCurlScale;

        Vector3 pelvisRestPos, curPelvisOff, prevWorldPos;
        Quaternion pelvisRest, spineRest, spine1Rest, spine2Rest, neckRest, headRest;
        Quaternion lClavRest, rClavRest, lUpperRest, rUpperRest, lForeRest, rForeRest, lHandRest, rHandRest;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest, lFootRest, rFootRest, lToeRest, rToeRest;

        readonly ChapterTwoFaceSyncRig faceRig = new();
        float animClock, gaitPhase, smoothedSpeed, curHeadYaw, curHeadPitch, speechGestureWeight;
        bool initialized, hasPrevPos;
        ListenerResponse response;
        float listenerPitch, speechAccent, bank, previousYaw;
        bool IsWalking => mode == Ch2AnimMode.WalkNatural || mode == Ch2AnimMode.WalkCarryBag || mode == Ch2AnimMode.WalkFlashlight;
        bool CanPivot => mode == Ch2AnimMode.StandingConverse || mode == Ch2AnimMode.HoldPhoneCall ||
                         mode == Ch2AnimMode.IdleOffice || mode == Ch2AnimMode.StandOutsideCar;

        public Transform HeadBone => head;
        public Transform RightHandBone => rHand;
        public Transform LeftHandBone => lHand;

        public void Initialize(bool maleRig, float phase)
        {
            isMale = maleRig;
            phaseOffset = phase;
            gaitPhase = phase * 2.1f;
            CacheBones();
        }

        public void ResetMotionTracking()
        {
            ResetContacts();
            prevWorldPos = transform.position;
            hasPrevPos = true;
            previousYaw = transform.eulerAngles.y;
            bank = smoothedSpeed = speechGestureWeight = listenerPitch = speechAccent = 0f;
            curPhoneRaise = phoneRaise;
            response = default;
        }

        public void PrimeWalk(float speed)
        {
            if (!initialized) CacheBones();
            smoothedSpeed = Mathf.Max(0f, speed);
            strideBlend = 1f;
            contactWeight = Mathf.InverseLerp(.04f, .45f, smoothedSpeed);
            prevWorldPos = transform.position;
            hasPrevPos = true;
            previousYaw = transform.eulerAngles.y;
        }

        public void SnapPoseImmediate()
        {
            if (!initialized) CacheBones();
            ResetMotionTracking();
            float t = animClock + phaseOffset;
            for (int pass = 0; pass < 2; pass++)
                EvaluatePose(t, 0.016f, 1f);
            var drape = GetComponentInChildren<SampotDrape>(true);
            if (drape) drape.RefreshImmediate();
            faceRig.UpdateFace(0.016f, t, emotion, dialogueRole, lookTarget ? lookTarget.position : lookWorldPos, curHeadYaw, snapImmediate: true);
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

            faceRig.CacheBones(transform, phaseOffset + (isMale ? 3.7f : 1.3f));

            float malePelvisY = (pelvis && pelvis.localPosition.y > 0.86f && pelvis.localPosition.y < 1.08f) ? pelvis.localPosition.y : 0.965f;
            pelvisRestPos = new Vector3(0f, isMale ? malePelvisY : 0.92329f, 0f);
            pelvisRest = new Quaternion(-0.5f, 0.5f, 0.5f, 0.5f);
            spineRest = new Quaternion(0f, 0f, 0.01090f, 0.99994f);
            spine1Rest = new Quaternion(0f, 0f, 0.04302f, 0.99907f);
            spine2Rest = new Quaternion(0f, 0f, 0.02614f, 0.99966f);
            neckRest = new Quaternion(0f, 0f, -0.19071f, 0.98165f);
            headRest = Quaternion.identity;

            lClavRest = lClavicle ? lClavicle.localRotation : Quaternion.identity;
            rClavRest = rClavicle ? rClavicle.localRotation : Quaternion.identity;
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

            string[] lN = { "Bip01 L Finger1", "Bip01 L Finger2", "Bip01 L Finger3", "Bip01 L Finger4", "Bip01 L Finger11", "Bip01 L Finger21", "Bip01 L Finger31", "Bip01 L Finger41", "Bip01 L Finger12", "Bip01 L Finger22", "Bip01 L Finger32", "Bip01 L Finger42" };
            string[] rN = { "Bip01 R Finger1", "Bip01 R Finger2", "Bip01 R Finger3", "Bip01 R Finger4", "Bip01 R Finger11", "Bip01 R Finger21", "Bip01 R Finger31", "Bip01 R Finger41", "Bip01 R Finger12", "Bip01 R Finger22", "Bip01 R Finger32", "Bip01 R Finger42" };
            lFingerRests = new[]
            {
                new Quaternion(0.0319f, 0.0344f, -0.0258f, 0.9986f), new Quaternion(-0.1184f, 0.0782f, -0.0784f, 0.9868f),
                new Quaternion(-0.1389f, 0.0715f, -0.0891f, 0.9837f), new Quaternion(-0.2908f, 0.1116f, -0.1872f, 0.9316f),
                new Quaternion(0f, 0f, -0.1048f, 0.9945f), new Quaternion(0f, 0f, -0.0642f, 0.9979f),
                new Quaternion(0f, 0f, -0.0940f, 0.9956f), new Quaternion(0f, 0f, -0.0490f, 0.9988f),
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity
            };
            rFingerRests = new[]
            {
                new Quaternion(-0.0319f, -0.0344f, -0.0258f, 0.9986f), new Quaternion(0.1184f, -0.0782f, -0.0784f, 0.9868f),
                new Quaternion(0.1389f, -0.0715f, -0.0891f, 0.9837f), new Quaternion(0.2908f, -0.1116f, -0.1872f, 0.9316f),
                new Quaternion(0f, 0f, -0.1048f, 0.9945f), new Quaternion(0f, 0f, -0.0642f, 0.9979f),
                new Quaternion(0f, 0f, -0.0940f, 0.9956f), new Quaternion(0f, 0f, -0.0490f, 0.9988f),
                Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.identity
            };
            fingerCurlScale = new[] { 0.86f, 1.0f, 1.1f, 1.22f, 0.92f, 1.05f, 1.14f, 1.24f, 0.76f, 0.88f, 0.95f, 1.04f };
            lFingers = new Transform[lN.Length];
            rFingers = new Transform[rN.Length];
            for (int i = 0; i < lN.Length; i++)
            {
                lFingers[i] = ChapterTwoCharacterStyler.FindDeep(transform, lN[i]);
                rFingers[i] = ChapterTwoCharacterStyler.FindDeep(transform, rN[i]);
            }
            lThumbs = new[] { ChapterTwoCharacterStyler.FindDeep(transform, "Bip01 L Finger0"), ChapterTwoCharacterStyler.FindDeep(transform, "Bip01 L Finger01"), ChapterTwoCharacterStyler.FindDeep(transform, "Bip01 L Finger02") };
            rThumbs = new[] { ChapterTwoCharacterStyler.FindDeep(transform, "Bip01 R Finger0"), ChapterTwoCharacterStyler.FindDeep(transform, "Bip01 R Finger01"), ChapterTwoCharacterStyler.FindDeep(transform, "Bip01 R Finger02") };
            lThumbRests = new[] { new Quaternion(0.7068f, -0.3075f, 0.0160f, 0.6368f), Quaternion.identity, Quaternion.identity };
            rThumbRests = new[] { new Quaternion(-0.7068f, 0.3075f, 0.0160f, 0.6368f), Quaternion.identity, Quaternion.identity };

            prevWorldPos = transform.position;
            hasPrevPos = true;
            initialized = true;
        }

        void LateUpdate() => AdvancePose(Time.deltaTime);

        void AdvancePose(float frameDt)
        {
            if (!initialized) CacheBones();
            float dt = Mathf.Min(frameDt, 0.05f);
            if (dt <= 0.00001f) return;

            animClock += frameDt;
            float t = animClock + phaseOffset;

            if (!hasPrevPos) ResetMotionTracking();
            Vector3 position = transform.position;
            Vector3 delta = position - prevWorldPos;
            prevWorldPos = position;
            delta.y = 0f;
            float distance = delta.magnitude;
            float yaw = transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(previousYaw, yaw) / frameDt;
            previousYaw = yaw;

            bool pivot = CanPivot && Mathf.Abs(turn) > 6f;
            if ((IsWalking || pivot) && distance <= Mathf.Max(0.12f, 5f * frameDt))
            {
                float travel = Mathf.Max(distance, Mathf.Abs(turn) * frameDt * .0042f);
                smoothedSpeed = Mathf.Lerp(smoothedSpeed, travel / frameDt, 1f - Mathf.Exp(-11f * frameDt));
                float stride = pivot ? .62f : WalkStride;
                float previousPhase = gaitPhase;
                gaitPhase = Mathf.Repeat(gaitPhase + travel * (2f * Mathf.PI) / stride, 2f * Mathf.PI);
                if ((previousPhase < Mathf.PI) != (gaitPhase < Mathf.PI)) Footfall++;
                bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 0.03f, -4f, 4f), 1f - Mathf.Exp(-6f * dt));
            }
            else
            {
                smoothedSpeed = Mathf.MoveTowards(smoothedSpeed, 0f, dt * 6f);
                bank = Mathf.MoveTowards(bank, 0f, dt * 18f);
            }

            float damp = 1f - Mathf.Exp(-12f * dt);
            EvaluatePose(t, dt, damp);
            UpdateFootContacts(pivot || !IsWalking, dt);
            faceRig.UpdateFace(dt, t, emotion, dialogueRole, lookTarget ? lookTarget.position : lookWorldPos, curHeadYaw, snapImmediate: false);
        }

        float GetSpeakWeight(float dt)
        {
            var narr = ChapterTwoNarrative.Instance;
            bool sp = narr != null && narr.IsCurrentSpeaker(dialogueRole);
            bool canListen = dialogueRole.HasValue && narr && narr.IsPlaying &&
                narr.CurrentLine.speaker != dialogueRole.Value &&
                (mode == Ch2AnimMode.StandingConverse || mode == Ch2AnimMode.SeatedExecutive ||
                 mode == Ch2AnimMode.SeatedDaybed || mode == Ch2AnimMode.HoldPhoneCall ||
                 mode == Ch2AnimMode.StandOutsideCar || mode == Ch2AnimMode.MakeCoffee || mode == Ch2AnimMode.DrinkCoffee);
            listenerPitch = response.Pitch(narr ? narr.Performance : null, canListen, phaseOffset);
            float tgt = sp ? Mathf.Clamp01(narr.CurrentVoiceAmplitude * 1.45f) : 0f;
            speechAccent = Mathf.Lerp(speechAccent, sp ? narr.Performance.Accent : 0f, 1f - Mathf.Exp(-9f * dt));
            speechGestureWeight = Mathf.Lerp(speechGestureWeight, tgt, 1f - Mathf.Exp(-(tgt > speechGestureWeight ? 9f : 4f) * dt));
            return speechGestureWeight;
        }

        void EvaluatePose(float t, float dt, float damp)
        {
            float speak = GetSpeakWeight(dt);
            fear=Mathf.Lerp(fear,emotion==Ch2Emotion.Shocked?1:0,1-Mathf.Exp(-9*dt));
            worry=Mathf.Lerp(worry,emotion==Ch2Emotion.Worried||emotion==Ch2Emotion.Uneasy?1:0,1-Mathf.Exp(-4*dt));
            if (!IsWalking)
            {
                BlendBone(lToe, lToeRest, 0f, 0f, 0f, damp);
                BlendBone(rToe, rToeRest, 0f, 0f, 0f, damp);
            }
            switch (mode)
            {
                case Ch2AnimMode.DeskTyping:       ApplyDeskTyping(t, damp); break;
                case Ch2AnimMode.WalkNatural:      ApplyWalk(t, damp, carryBag: false, holdFlashlight: false); break;
                case Ch2AnimMode.WalkCarryBag:     ApplyWalk(t, damp, carryBag: true,  holdFlashlight: false); break;
                case Ch2AnimMode.WalkFlashlight:   ApplyWalk(t, damp, carryBag: false, holdFlashlight: true);  break;
                case Ch2AnimMode.StandingConverse: ApplyStandingConverse(t, damp, speak); break;
                case Ch2AnimMode.HoldPhoneCall:    ApplyHoldPhoneCall(t, damp, speak); break;
                case Ch2AnimMode.SeatedExecutive:  ApplySeatedExecutive(t, damp, speak); break;
                case Ch2AnimMode.SeatedDaybed:     ApplySeatedDaybed(t, damp, speak); break;
                case Ch2AnimMode.Kneel:            ApplyGroundPose(t, damp, panic: false); break;
                case Ch2AnimMode.Struggle:         ApplyGroundPose(t, damp, panic: true); break;
                case Ch2AnimMode.PackDesk:         ApplyPackDesk(t, damp); break;
                case Ch2AnimMode.InspectPhoto:     ApplyInspectPhoto(t, damp); break;
                case Ch2AnimMode.RideBike: ApplyRide(t,damp);break;
                case Ch2AnimMode.CarDriving:       ApplyCarDriving(t, damp); break;
                case Ch2AnimMode.StandOutsideCar:  ApplyStandOutsideCar(t, damp, speak); break;
                case Ch2AnimMode.MakeCoffee:       ApplyMakeCoffee(t, damp, speak); break;
                case Ch2AnimMode.DrinkCoffee:      ApplyDrinkCoffee(t, damp, speak); break;
                default:                           ApplyIdleOffice(t, damp); break;
            }

            // Optional world hand IK locks with anatomically safe outward-downward elbow pole hints
            // and gentle wrist alignment (NEVER forces unnatural 90-degree wrist breaks or torso clipping).
            if (leftHandIkTarget && lUpperArm && lForearm && lHand)
            {
                Vector3 elbow = lUpperArm.position - transform.up * 0.24f - transform.right * 0.26f + transform.forward * 0.04f;
                SolveNaturalArmIK(lUpperArm, lForearm, lHand, lHandRest, leftHandIkTarget.position, elbow, isLeft: true, damp: 1f);
                BlendHandFingers(true, mode == Ch2AnimMode.CarDriving ? 50f : 38f, 1f);
            }
            if (rightHandIkTarget && rUpperArm && rForearm && rHand)
            {
                Vector3 elbow = rUpperArm.position - transform.up * 0.24f + transform.right * 0.26f + transform.forward * 0.04f;
                SolveNaturalArmIK(rUpperArm, rForearm, rHand, rHandRest, rightHandIkTarget.position, elbow, isLeft: false, damp: 1f);
                BlendHandFingers(false, mode == Ch2AnimMode.CarDriving ? 50f : 36f, 1f);
            }
        }

        void ApplySeatedLegs(float damp, float pelvisDrop = -0.34f)
        {
            BlendPelvis(new Vector3(0f, pelvisDrop, 0f), 2f, 0f, 0f, damp);
            BlendBone(lThigh, lThighRest, -84f, -4f, 0f, damp);
            BlendBone(rThigh, rThighRest, -84f,  4f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 86f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 86f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, -3f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, -3f, 0f, 0f, damp);
        }

        void ApplyIdleOffice(float t, float damp)
        {
            float b = Mathf.Sin(t * 1.5f);
            float sway = Mathf.Sin(t * 0.48f) * 0.012f;
            BlendPelvis(new Vector3(sway, b * 0.0035f, -.021f*fear), 0.8f, sway * 60f, 0f, damp);
            BlendBone(spine, spineRest, 1.0f + b * 0.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 0.7f + b * 0.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 0f, 0f, 0f, damp);
            ApplyHeadLook(0f, Mathf.Sin(t * 0.42f) * 4f, damp);

            BlendBone(lClavicle, lClavRest, 0f, 1f, -1f, damp);
            BlendBone(rClavicle, rClavRest, 0f, -1f, 1f, damp);
            BlendBone(lUpperArm, lUpperRest, -2f + b * 0.8f, 3f, -4f, damp);
            BlendBone(rUpperArm, rUpperRest, -2f + b * 0.8f, -3f, 4f, damp);
            BlendBone(lForearm, lForeRest, -12f, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -12f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 3f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 3f, 0f, 0f, damp);
            BlendFingers(14f, damp);
            ApplyStandingLegs(damp);
        }

        void ApplyDeskTyping(float t, float damp)
        {
            float b = Mathf.Sin(t * 1.55f);
            float typing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.60f, -0.10f, Mathf.Sin(t * 1.35f + phaseOffset)));
            typing *= 1f - speechGestureWeight;
            float typeL = Mathf.Sin(t * 9.0f) * 2.6f * typing;
            float typeR = Mathf.Cos(t * 10.6f) * 2.6f * typing;
            ApplySeatedLegs(damp, -0.34f);
            BlendBone(spine, spineRest, 6.0f + b * 0.6f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 4.5f + b * 0.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -3f, 0f, 0f, damp);
            ApplyHeadLook(3f + Mathf.Sin(t * 0.85f) * 1.4f, Mathf.Sin(t * 0.55f) * 3f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);
            // Shoulders carry natural forward reach & inward angle; elbows hinge cleanly with zero sideways twist.
            BlendBone(lUpperArm, lUpperRest, -26f + typeL * 0.3f, 10f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -26f + typeR * 0.3f, -10f, 6f, damp);
            BlendBone(lForearm, lForeRest, -62f - typeL, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -62f - typeR, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f + typeL * 1.1f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 6f + typeR * 1.1f, 0f, 4f, damp);
            BlendHandFingers(true, 12, damp, typing);
            BlendHandFingers(false, 12, damp, typing);
        }

        void ApplyMakeCoffee(float t, float damp, float speak)
        {
            // Natural human standing posture at office coffee counter:
            // Left hand rests gently near/holding the warm ceramic mug; right hand slowly stirs coffee with a smooth circular rhythm.
            float b = Mathf.Sin(t * 1.55f);
            float stirX = Mathf.Sin(t * 4.2f);
            float stirZ = Mathf.Cos(t * 4.2f);
            BlendPelvis(new Vector3(Mathf.Sin(t * 0.6f) * 0.008f, b * 0.003f, 0f), 2.5f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 3.5f + b * 0.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 5f, 0f, 0f, damp);
            ApplyHeadLook(14f, speak * 4f, damp);

            BlendBone(lClavicle, lClavRest, -1f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -5f, 2f, damp);
            // Left arm relaxed forward steadying mug on counter
            BlendBone(lUpperArm, lUpperRest, -22f, 10f, -5f, damp);
            BlendBone(lForearm, lForeRest, -58f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -4f, damp);
            BlendHandFingers(true, 34f, damp);
            // Right arm gently stirring coffee cup in natural small circle
            BlendBone(rUpperArm, rUpperRest, -28f + stirZ * 2.5f, -12f + stirX * 2.5f, 6f, damp);
            BlendBone(rForearm, rForeRest, -68f - stirZ * 4.0f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 6f + stirX * 4f, 0f, 4f, damp);
            BlendHandFingers(false, 48f, damp);
            ApplyStandingLegs(damp);
        }

        void ApplyDrinkCoffee(float t, float damp, float speak)
        {
            float b = Mathf.Sin(t * 1.5f);
            float sip = Mathf.SmoothStep(0f, 1f, Mathf.Sin(t * 1.15f) * 0.5f + 0.5f) * (1f - speak);
            BlendPelvis(new Vector3(Mathf.Sin(t * 0.5f) * 0.008f, b * 0.003f, 0f), 1.0f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 1.2f + b * 0.4f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 0.8f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.6f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -1f, 0f, 0f, damp);
            ApplyHeadLook(Mathf.Lerp(0f, 4f, sip), 0f, damp);

            BlendBone(lClavicle, lClavRest, 0f, 2f, -1f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);
            // Left arm hangs relaxed at side
            BlendBone(lUpperArm, lUpperRest, -3f, 4f, -4f, damp);
            BlendBone(lForearm, lForeRest, -14f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, 0f, damp);
            BlendHandFingers(true, 16f, damp);
            // Right arm holds coffee mug comfortably at chest height, lifting smoothly for a sip
            BlendBone(rUpperArm, rUpperRest, Mathf.Lerp(-24f, -38f, sip), -10f, 6f, damp);
            BlendBone(rForearm, rForeRest, Mathf.Lerp(-68f, -92f, sip), 0f, 0f, damp);
            BlendBone(rHand, rHandRest, Mathf.Lerp(4f, -6f, sip), 0f, 5f, damp);
            BlendHandFingers(false, 52f, damp);
            ApplyStandingLegs(damp);
        }

        void ApplyWalk(float t, float damp, bool carryBag, bool holdFlashlight = false)
        {
            float weight = Mathf.SmoothStep(0f, 1f, smoothedSpeed / 0.52f);
            float reach = weight * Mathf.Lerp(0.48f, 1f, Mathf.InverseLerp(0.22f, 1.35f, smoothedSpeed));
            float sL = Mathf.Cos(gaitPhase) * reach;
            float cL = -Mathf.Sin(gaitPhase) * reach;
            float bob = (-0.024f - Mathf.Cos(2f * gaitPhase + .95f) * 0.019f) * reach +
                        Mathf.Sin(t * 1.6f) * 0.0035f * (1f - weight);

            BlendPelvis(new Vector3(cL * 0.016f, bob, 0f), 1.2f + 1.8f * weight, sL * 5.0f, -cL * 2.0f + bank * weight, damp);
            BlendBone(spine, spineRest, 2.2f, -sL * 4.0f, cL * 1.4f, damp);
            BlendBone(spine1, spine1Rest, 1.3f, -sL * 3.0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -1.2f, -sL * 1.5f, 0f, damp);
            ApplyHeadLook(0f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -1f, 2f, -1f, damp);
            BlendBone(rClavicle, rClavRest, -1f, -2f, 1f, damp);

            // Lead the damped shoulders so the opposite hand reaches forward at heel strike,
            // with outward clearance so swinging hands never brush the shirt or thighs.
            float swing = Mathf.Cos(gaitPhase + .72f) * reach;
            float armArc = carryBag ? 12f : 16f;
            float clearRoll = isMale ? 8.5f : 9.8f;
            BlendBone(lUpperArm, lUpperRest, swing * armArc + 5f, -1.5f, -clearRoll, damp);
            BlendBone(lForearm, lForeRest, -10f - Mathf.Max(0f, -swing) * 11f, 0f, 0f, damp);
            float handSwing = Mathf.Cos(gaitPhase + .27f) * reach;
            BlendBone(lHand, lHandRest, 4f - handSwing * 5, 0f, -2f - cL * 2, damp);
            BlendHandFingers(true, 12f - handSwing * 3, damp);

            if (holdFlashlight)
            {
                BlendBone(rUpperArm, rUpperRest, -18f + sL * 2.5f, -3f, 8f, damp);
                BlendBone(rForearm, rForeRest, -42f + cL * 2.0f, 0f, 0f, damp);
                BlendBone(rHand, rHandRest, 12f, 0f, 4f, damp);
                BlendHandFingers(false, 54f, damp);
            }
            else if (carryBag)
            {
                BlendBone(rUpperArm, rUpperRest, -3f - sL * 4.5f, -2f, 9.5f, damp);
                BlendBone(rForearm, rForeRest, -10f, 0f, 0f, damp);
                BlendBone(rHand, rHandRest, 4f, 0f, 4f, damp);
                BlendHandFingers(false, 60f, damp);
            }
            else
            {
                BlendBone(rUpperArm, rUpperRest, -swing * armArc + 5f, 1.5f, clearRoll, damp);
                BlendBone(rForearm, rForeRest, -10f - Mathf.Max(0f, swing) * 11f, 0f, 0f, damp);
                BlendBone(rHand, rHandRest, 4f + handSwing * 5, 0f, 2f - cL * 2, damp);
                BlendHandFingers(false, 12f + handSwing * 3, damp);
            }

            EvaluateHumanWalkLeg(gaitPhase, out float lt, out float lk, out float la, out float lp);
            EvaluateHumanWalkLeg(gaitPhase + Mathf.PI, out float rt, out float rk, out float ra, out float rp);
            BlendBone(lThigh, lThighRest, Mathf.Lerp(-2f, lt, reach), -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, Mathf.Lerp(-2f, rt, reach),  2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, Mathf.Lerp(4f, lk, reach), 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, Mathf.Lerp(4f, rk, reach), 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, la * reach, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, ra * reach, 0f, 0f, damp);
            BlendBone(lToe, lToeRest, lp * reach, 0f, 0f, damp);
            BlendBone(rToe, rToeRest, rp * reach, 0f, 0f, damp);
        }

        static void EvaluateHumanWalkLeg(float phaseRad, out float thighDeg, out float kneeDeg, out float ankleDeg, out float toeDeg)
        {
            float u = Mathf.Repeat(phaseRad / (Mathf.PI * 2f), 1f);
            if (u < 0.58f)
            {
                float s = u / 0.58f;
                thighDeg = Mathf.Lerp(-25f, 18f, s + Mathf.Sin(s * Mathf.PI) * 0.06f);
            }
            else
            {
                float s = (u - 0.58f) / 0.42f;
                float ease = Mathf.SmoothStep(0f, 1f, s);
                thighDeg = Mathf.Lerp(18f, -25f, ease) - Mathf.Sin(s * Mathf.PI) * 4.5f;
            }

            if (u < 0.14f)
                kneeDeg = Mathf.Lerp(5f, 16f, Mathf.SmoothStep(0f, 1f, u / 0.14f));
            else if (u < 0.36f)
                kneeDeg = Mathf.Lerp(16f, 4f, Mathf.SmoothStep(0f, 1f, (u - 0.14f) / 0.22f));
            else if (u < 0.58f)
                kneeDeg = Mathf.Lerp(4f, 34f, Mathf.SmoothStep(0f, 1f, (u - 0.36f) / 0.22f));
            else if (u < 0.77f)
                kneeDeg = Mathf.Lerp(34f, 60f, Mathf.SmoothStep(0f, 1f, (u - 0.58f) / 0.19f));
            else
                kneeDeg = Mathf.Lerp(60f, 5f, Mathf.SmoothStep(0f, 1f, (u - 0.77f) / 0.23f));

            if (u < 0.10f)
                ankleDeg = Mathf.Lerp(-12f, 2f, u / 0.10f);
            else if (u < 0.44f)
                ankleDeg = Mathf.Lerp(2f, -6f, (u - 0.10f) / 0.34f);
            else if (u < 0.62f)
                ankleDeg = Mathf.Lerp(-6f, 22f, Mathf.SmoothStep(0f, 1f, (u - 0.44f) / 0.18f));
            else if (u < 0.84f)
                ankleDeg = Mathf.Lerp(22f, -10f, Mathf.SmoothStep(0f, 1f, (u - 0.62f) / 0.22f));
            else
                ankleDeg = Mathf.Lerp(-10f, -12f, (u - 0.84f) / 0.16f);

            float pushWindow = Mathf.Sin(Mathf.Clamp01((u - 0.44f) / 0.20f) * Mathf.PI);
            toeDeg = (u >= 0.44f && u <= 0.64f) ? -26f * pushWindow : 0f;
        }

        void ApplyStandingConverse(float t, float damp, float speak)
        {
            float b = Mathf.Sin(t * (1.55f+worry*.46f+fear*1.1f));
            float g1 = Mathf.Sin(t * 2.2f);
            float g2 = Mathf.Cos(t * 1.6f);
            float lead = Mathf.Repeat(phaseOffset*.81f,1);
            speak *= (.35f+.65f*Mathf.Clamp01(speechAccent*5))*(1-.68f*fear);
            float left = speak * Mathf.Lerp(0.18f, 0.85f, lead);
            float right = speak * Mathf.Lerp(0.85f, 0.18f, lead);
            float sway = Mathf.Sin(t * 0.50f) * 0.012f;

            BlendPelvis(new Vector3(sway, b * 0.0035f, -.021f*fear), Mathf.Lerp(0.8f, 2.4f, speak), speak * g2 * 3f, 0f, damp);
            BlendBone(spine, spineRest, Mathf.Lerp(1.0f, 2.5f, speak) + b * (.5f+worry*.55f)+worry*2-fear*5, speak * g2 * 2.2f, 0f, damp);
            BlendBone(spine1, spine1Rest, Mathf.Lerp(0.8f, 1.5f, speak), 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f + b * 0.3f, 0f, 0f, damp);
            BlendBone(neck, neckRest, speak * g1 * 2.0f, speak * g2 * 2.5f, 0f, damp);
            ApplyHeadLook(Mathf.Lerp(Mathf.Sin(t * 1.0f) * 1.8f, 1.0f + g1 * 2.0f, speak), speak * g2 * 3.5f, damp);

            BlendBone(lClavicle, lClavRest, -1f, 2f, -1f, damp);
            BlendBone(rClavicle, rClavRest, -1f, -2f, 1f, damp);
            // Relaxed natural arms with pure hinge elbow bend (NO sideways elbow pinch!)
            BlendBone(lUpperArm, lUpperRest, Mathf.Lerp(-3f, -20f + g2 * 5f, left), Mathf.Lerp(4f, 10f, left), -5f, damp);
            BlendBone(rUpperArm, rUpperRest, Mathf.Lerp(-3f, -26f - g1 * 7f, right), Mathf.Lerp(-4f, -12f, right), 5f, damp);
            BlendBone(lForearm, lForeRest, Mathf.Lerp(-12f, -52f + g2 * 8f, left), 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, Mathf.Lerp(-12f, -60f - g1 * 10f, right), 0f, 0f, damp);
            BlendBone(lHand, lHandRest, Mathf.Lerp(4f, -4f, left), 0f, -3f, damp);
            BlendBone(rHand, rHandRest, Mathf.Lerp(4f, -6f, right), 0f, 3f, damp);
            BlendFingers(Mathf.Lerp(16f, 10f, speak), damp);
            ApplyStandingLegs(damp);
        }

        void ApplyHoldPhoneCall(float t, float damp, float speak)
        {
            curPhoneRaise = damp >= 0.999f ? Mathf.Clamp01(phoneRaise) : Mathf.Lerp(curPhoneRaise, Mathf.Clamp01(phoneRaise), damp * 0.72f);
            float r = Mathf.SmoothStep(0f, 1f, curPhoneRaise);
            float dialLook = 1f - r;

            float b = Mathf.Sin(t * (1.65f + worry * 0.45f + fear * 0.9f));
            float g1 = Mathf.Sin(t * 2.05f);
            float g2 = Mathf.Cos(t * 1.45f);
            float sway = Mathf.Sin(t * 0.48f) * 0.011f;
            float accentSpeak = speak * (0.45f + 0.55f * Mathf.Clamp01(speechAccent * 4.5f));

            BlendPelvis(new Vector3(sway, b * 0.0035f, -0.016f * fear), 1.4f + dialLook * 2.2f + accentSpeak * 1.0f, -2.0f * r + accentSpeak * g2 * 1.8f, sway * 35f, damp);
            BlendBone(spine, spineRest, 1.8f + dialLook * 3.8f + b * (0.5f + worry * 0.45f) + worry * 1.6f - fear * 3.5f, -1.4f * r + accentSpeak * g2 * 1.4f, 0f, damp);
            BlendBone(spine1, spine1Rest, 1.1f + dialLook * 2.4f + accentSpeak * 0.8f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.9f + dialLook * 1.6f + b * 0.25f, 0f, 0f, damp);
            // Natural slight head tilt toward the phone-holding ear while talking/listening
            float earTilt = r * (3.6f + accentSpeak * 1.1f);
            BlendBone(neck, neckRest, 1.0f + dialLook * 8.5f + b * 0.4f, -1.5f * r + accentSpeak * g2 * 1.6f, earTilt, damp);
            ApplyHeadLook(dialLook * 12f + r * (1.2f + accentSpeak * 1.8f + g1 * accentSpeak * 1.2f), -1.8f * r + accentSpeak * g2 * 2.0f, damp);

            BlendBone(lClavicle, lClavRest, -1f, 2f, -1f, damp);
            BlendBone(rClavicle, rClavRest, -3.2f * r - 1.2f * dialLook, -3.5f, 2.4f * r + 1.0f, damp);

            // Free left hand reflects real phone body language: relaxed at side when listening,
            // subtle expressive gestures while speaking, slightly drawn inward when tense or shocked.
            float tenseHold = Mathf.Clamp01(worry * 0.45f + fear * 0.85f) * r;
            float lPitch = Mathf.Lerp(-5f, -20f + g1 * 4.5f, accentSpeak) - tenseHold * 10f - dialLook * 6f;
            float lYaw = Mathf.Lerp(3f, 9f, Mathf.Max(accentSpeak, tenseHold * 0.7f));
            float lBend = Mathf.Lerp(-14f, -44f + g2 * 7f, accentSpeak) - tenseHold * 22f - dialLook * 12f;
            BlendBone(lUpperArm, lUpperRest, lPitch, lYaw, -6.5f, damp);
            BlendBone(lForearm, lForeRest, lBend, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, Mathf.Lerp(4f, -3f, accentSpeak), 0f, -3f, damp);
            BlendHandFingers(true, Mathf.Lerp(18f, 11f, accentSpeak), damp);

            // Right hand smoothly dials at chest (r = 0), arcs cleanly up around the chin,
            // and cradles the handset flush against the right ear/jawline (r = 1) with elbow dropped naturally.
            if (head && rUpperArm && rForearm && rHand)
            {
                Vector3 hRight = -head.forward;
                Vector3 hUp = -head.right;
                Vector3 hFwd = head.up;
                float hs = isMale ? 1.0f : 0.91f;

                Vector3 earAlong = (hUp * 0.84f - hFwd * 0.54f).normalized;
                Vector3 earFace = Vector3.ProjectOnPlane(-hRight - hFwd * 0.14f, earAlong).normalized;
                Vector3 earCenter = head.position + hRight * (0.105f * hs) + hUp * (0.056f * hs) + hFwd * (0.031f * hs);
                Vector3 earWrist = earCenter - earAlong * 0.085f + hRight * 0.032f - hFwd * 0.010f;
                Vector3 earElbow = rUpperArm.position - transform.up * 0.21f + transform.right * 0.24f + transform.forward * 0.45f;

                Vector3 chestAnchor = spine2 ? spine2.position : (head.position - transform.up * 0.30f);
                float tap = phoneDialing ? Mathf.Sin(t * 21f) * 0.0045f : 0f;
                Vector3 dialCenter = chestAnchor + transform.forward * 0.27f + transform.right * 0.082f - transform.up * 0.055f + transform.up * tap;
                Vector3 dialAlong = (transform.forward * 0.62f + transform.up * 0.78f).normalized;
                Vector3 dialFace = Vector3.ProjectOnPlane(-transform.forward * 0.78f + transform.up * 0.62f, dialAlong).normalized;
                Vector3 dialWrist = dialCenter - dialAlong * 0.068f - dialFace * 0.022f + transform.right * 0.018f;
                Vector3 dialElbow = rUpperArm.position - transform.up * 0.42f + transform.right * 0.16f + transform.forward * 0.06f;

                float arc = Mathf.Sin(r * Mathf.PI);
                Vector3 targetCenter = Vector3.Lerp(dialCenter, earCenter, r) + transform.right * (0.042f * arc) + transform.forward * (0.022f * arc);
                Vector3 targetWrist = Vector3.Lerp(dialWrist, earWrist, r) + transform.right * (0.048f * arc) + transform.forward * (0.020f * arc);
                Vector3 targetElbow = Vector3.Lerp(dialElbow, earElbow, r);

                const float ikDamp = 1f;
                SolveNaturalArmIK(rUpperArm, rForearm, rHand, rHandRest, targetWrist, targetElbow, isLeft: false, damp: ikDamp);
                // Gently align the right palm to cradle the outer back of the handset naturally
                Quaternion dialRot = Quaternion.LookRotation(dialFace, dialAlong);
                Quaternion earRot = Quaternion.LookRotation(earFace, earAlong);
                Quaternion phoneRot = Quaternion.Slerp(dialRot, earRot, r);
                Vector3 gripAlong = phoneRot * Vector3.up;
                Vector3 gripPalm = phoneRot * Vector3.forward;
                Vector3 gripZ = Vector3.Cross(-gripAlong, gripPalm);
                if (gripZ.sqrMagnitude > 1e-4f)
                {
                    Quaternion gripRot = Quaternion.LookRotation(gripZ.normalized, gripPalm);
                    rHand.rotation = Quaternion.Slerp(rHand.rotation, gripRot, 0.68f);
                }
                BlendHandFingers(false, phoneDialing ? 34f : 52f, damp);
                if (phoneDialing && rThumbs != null && rThumbs.Length > 0 && rThumbs[0])
                {
                    float thumbTap = Mathf.Sin(t * 21f) * 7f;
                    rThumbs[0].localRotation = rThumbRests[0] * Quaternion.Euler(0f, 0f, -14f + thumbTap);
                }
                if (handset)
                {
                    Vector3 handBound = rHand.position + (targetCenter - targetWrist);
                    Vector3 finalPos = Vector3.Lerp(handBound, targetCenter, r * r);
                    handset.SetPositionAndRotation(finalPos, phoneRot);
                }
            }
            ApplyStandingLegs(damp);
        }

        void ApplySeatedExecutive(float t, float damp, float speak)
        {
            // Authentic human executive seated behind desk:
            // - Pelvis settled comfortably into leather seat cushion (y ~ 0.50m) with natural asymmetric leg stance.
            // - Forearms & palms rest naturally ON the desk blotter (y ~ 0.79m) while listening/reading,
            //   with elbows angled cleanly over the chair armrests.
            // - When speaking, right hand lifts smoothly off the desk to make grounded human emphasis gestures
            //   while left hand stays relaxed on the desk/brief, then settles gently back onto the blotter!
            float b = Mathf.Sin(t * 1.42f);
            float g1 = Mathf.Sin(t * 2.15f);
            float g2 = Mathf.Cos(t * 1.55f);
            float accent = speak * (0.45f + 0.55f * Mathf.Clamp01(speechAccent * 4.5f));
            float sway = Mathf.Sin(t * 0.42f) * 1.1f;

            // Grounded seated hips + natural asymmetric human leg posture under desk
            BlendPelvis(new Vector3(0f, -0.415f + b * 0.0025f, 0.02f), 4.5f + accent * 2.5f, sway * 0.5f, 0f, damp);
            BlendBone(lThigh, lThighRest, -86f, -6f, 0f, damp);
            BlendBone(rThigh, rThighRest, -84f,  7f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   89f,  0f, 0f, damp);
            BlendBone(rCalf,  rCalfRest,   83f,  0f, 0f, damp);
            BlendBone(lFoot,  lFootRest,   -4f,  0f, 0f, damp);
            BlendBone(rFoot,  rFootRest,    2f,  0f, 0f, damp);

            // Slight natural forward engagement over desk when speaking, relaxed lumbar curve when listening
            BlendBone(spine,  spineRest,  5.0f + accent * 3.8f + b * 0.5f, sway + accent * g2 * 1.6f, 0f, damp);
            BlendBone(spine1, spine1Rest, 3.2f + accent * 2.2f + b * 0.35f, accent * g2 * 1.0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 2.0f + accent * 1.2f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,  -2.5f - accent * 1.2f, 0f, 0f, damp);
            ApplyHeadLook(1.2f + accent * 1.6f, Mathf.Sin(t * 0.46f) * 2.4f + accent * g2 * 2.2f, damp);

            // Relaxed dropped executive shoulders
            BlendBone(lClavicle, lClavRest, -2.5f,  4.0f, -2.0f, damp);
            BlendBone(rClavicle, rClavRest, -2.5f - accent * 1.8f, -4.0f,  2.0f, damp);

            // Natural 2-bone arm IK placing BOTH hands squarely onto the executive desk blotter (local y = 0.805m)
            // with elbows resting naturally outward over the chair armrests (ZERO floating mid-air robot arms!)
            if (lUpperArm && lForearm && lHand)
            {
                float lLift = accent * 0.018f * Mathf.Max(0f, g2);
                Vector3 lWrist = transform.TransformPoint(new Vector3(-0.155f, 0.808f + lLift + b * 0.002f, 0.405f + accent * 0.018f));
                Vector3 lElbow = transform.TransformPoint(new Vector3(-0.325f, 0.710f, 0.135f));
                SolveNaturalArmIK(lUpperArm, lForearm, lHand, lHandRest, lWrist, lElbow, isLeft: true, damp: damp);
                // Gently pronate left palm downward to rest naturally on the desk brief
                Vector3 lAlong = (lWrist - lForearm.position).normalized;
                Vector3 lDown = -transform.up;
                Vector3 lZ = Vector3.Cross(-lAlong, lDown);
                if (lZ.sqrMagnitude > 1e-4f)
                    lHand.rotation = Quaternion.Slerp(lHand.rotation, Quaternion.LookRotation(lZ.normalized, lDown), 0.55f);
                BlendHandFingers(true, Mathf.Lerp(17f, 12f, accent), damp);
            }
            if (rUpperArm && rForearm && rHand)
            {
                // Right hand rests comfortably beside left hand on desk blotter, then lifts smoothly to gesture while speaking!
                float gestureLift = accent * (0.085f + 0.038f * g1);
                float gestureOut  = accent * (0.045f + 0.025f * g2);
                float gestureFwd  = accent * (0.028f * g1);
                Vector3 rWrist = transform.TransformPoint(new Vector3(0.145f + gestureOut, 0.808f + gestureLift + b * 0.002f, 0.415f + gestureFwd));
                Vector3 rElbow = transform.TransformPoint(new Vector3(0.325f + gestureOut * 0.4f, 0.710f + gestureLift * 0.25f, 0.145f));
                SolveNaturalArmIK(rUpperArm, rForearm, rHand, rHandRest, rWrist, rElbow, isLeft: false, damp: damp);
                // Palm faces down on desk at rest, rotates softly inward-open while speaking!
                Vector3 rAlong = (rWrist - rForearm.position).normalized;
                Vector3 rPalmDir = Vector3.Slerp(-transform.up, (-transform.right * 0.72f + transform.up * 0.45f).normalized, accent);
                Vector3 rZ = Vector3.Cross(-rAlong, rPalmDir);
                if (rZ.sqrMagnitude > 1e-4f)
                    rHand.rotation = Quaternion.Slerp(rHand.rotation, Quaternion.LookRotation(rZ.normalized, rPalmDir), 0.58f);
                BlendHandFingers(false, Mathf.Lerp(18f, 9f, accent), damp);
            }
        }

        void ApplySeatedDaybed(float t, float damp, float speak)
        {
            // Authentic human elder sitting on a traditional wooden Cambodian daybed (kre) under a stilt house:
            // - Pelvis seated squarely on the woven reed mat (y ~ 0.56m) with modest relaxed knees & feet grounded.
            // - Soft, weary slight forward torso curvature (no backrest!) with gentle worried breathing.
            // - Left hand rests naturally downward onto the daybed / outer left thigh for support;
            //   right hand rests softly across her lap / thighs with gently curved fingers (ZERO invisible desk!).
            float b = Mathf.Sin(t * 1.38f);
            float worryBreath = Mathf.Sin(t * 2.15f) * worry * 0.003f;
            float sway = Mathf.Sin(t * 0.44f) * 1.2f;

            // Grounded hips squarely ON TOP of the 0.56m wooden daybed reed mat (ZERO plank clipping!)
            // with relaxed modest seated knees over the front edge and shoes planted cleanly on the dirt ground!
            BlendPelvis(new Vector3(0f, -0.255f + b * 0.0025f, 0.02f), 5.5f, sway * 0.6f, 0f, damp);
            BlendBone(lThigh, lThighRest, -84f,  3.5f, 0f, damp);
            BlendBone(rThigh, rThighRest, -82f, -3.5f, 0f, damp);
            BlendBone(lCalf,  lCalfRest,   78f,  0f,   0f, damp);
            BlendBone(rCalf,  rCalfRest,   75f,  0f,   0f, damp);
            BlendBone(lFoot,  lFootRest,    6f,  0f,   0f, damp);
            BlendBone(rFoot,  rFootRest,    4f,  0f,   0f, damp);

            // Weary, thoughtful seated spine posture (natural gentle forward curve on an open daybed)
            BlendBone(spine,  spineRest,  7.5f + worry * 2.0f + b * 0.6f, sway * 0.8f, 0f, damp);
            BlendBone(spine1, spine1Rest, 5.0f + worry * 1.2f + b * 0.4f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3.0f, 0f, 0f, damp);
            BlendBone(neck,   neckRest,  -4.5f, 0f, 0f, damp);
            ApplyHeadLook(3.5f + worry * 2.5f + b * 0.6f, Mathf.Sin(t * 0.38f) * 3.0f, damp);

            BlendBone(lClavicle, lClavRest, -1.5f,  2.5f, -1.5f, damp);
            BlendBone(rClavicle, rClavRest, -1.5f, -2.5f,  1.5f, damp);

            // Real human seated hands: left palm resting gently on the daybed reed mat beside her left thigh,
            // right hand resting warmly across her lap/right thigh (natural relaxed fingers, ZERO floating arms!)
            if (lUpperArm && lForearm && lHand)
            {
                Vector3 lWrist = transform.TransformPoint(new Vector3(-0.235f, 0.625f + worryBreath, 0.125f));
                Vector3 lElbow = transform.TransformPoint(new Vector3(-0.285f, 0.875f, -0.020f));
                SolveNaturalArmIK(lUpperArm, lForearm, lHand, lHandRest, lWrist, lElbow, isLeft: true, damp: damp);
                Vector3 lAlong = (lWrist - lForearm.position).normalized;
                Vector3 lDown = -transform.up;
                Vector3 lZ = Vector3.Cross(-lAlong, lDown);
                if (lZ.sqrMagnitude > 1e-4f)
                    lHand.rotation = Quaternion.Slerp(lHand.rotation, Quaternion.LookRotation(lZ.normalized, lDown), 0.55f);
                BlendHandFingers(true, 18f, damp);
            }
            if (rUpperArm && rForearm && rHand)
            {
                float subtleShift = Mathf.Sin(t * 0.72f) * 0.012f;
                Vector3 rWrist = transform.TransformPoint(new Vector3(0.085f + subtleShift, 0.725f + worryBreath, 0.255f));
                Vector3 rElbow = transform.TransformPoint(new Vector3(0.255f, 0.875f, 0.055f));
                SolveNaturalArmIK(rUpperArm, rForearm, rHand, rHandRest, rWrist, rElbow, isLeft: false, damp: damp);
                Vector3 rAlong = (rWrist - rForearm.position).normalized;
                Vector3 rDown = (-transform.up * 0.85f - transform.right * 0.35f).normalized;
                Vector3 rZ = Vector3.Cross(-rAlong, rDown);
                if (rZ.sqrMagnitude > 1e-4f)
                    rHand.rotation = Quaternion.Slerp(rHand.rotation, Quaternion.LookRotation(rZ.normalized, rDown), 0.55f);
                BlendHandFingers(false, 24f, damp);
            }
        }

        void ApplyGroundPose(float t, float damp, bool panic)
        {
            float jerk = panic ? Mathf.Sin(t * 14f) + 0.45f * Mathf.Sin(t * 21f) : 0f;
            float low = (!panic && rightHandIkTarget) ? Mathf.InverseLerp(0.75f, 0.16f, rightHandIkTarget.position.y - transform.position.y) : 0f;
            float lean = panic ? -8f : Mathf.Lerp(8f, 24f, low);
            float hips = panic ? -4f : 26f * low;
            float bend = hips + lean;
            BlendPelvis(new Vector3(0f, -0.449f + jerk * 0.011f, 0f), hips, jerk * 3.5f, 0f, damp);
            BlendBone(lThigh, lThighRest, -96f - bend, -10f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 100f, 0f, 0f, damp);
            BlendBone(rThigh, rThighRest, 2f - bend, 4f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 91f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 42f, 0f, 0f, damp);
            BlendBone(spine, spineRest, lean, 0f, jerk * 3f, damp);
            BlendBone(spine1, spine1Rest, lean * 0.85f, -jerk * 5f, 0f, damp);
            BlendBone(spine2, spine2Rest, lean * 0.6f, jerk * 4.5f, 0f, damp);

            if (panic)
            {
                // Choked by an INVISIBLE force: head forced slightly back gasping,
                // BOTH hands naturally raised in front of throat gripping/prying at his own neck with elbows outward!
                BlendBone(neck, neckRest, -12f + jerk * 2f, 0f, -jerk * 4f, damp);
                BlendBone(head, headRest, -10f + jerk * 2.5f, jerk * 5f, jerk * 3f, damp);
                BlendBone(lClavicle, lClavRest, -8f, 10f, -6f, damp);
                BlendBone(rClavicle, rClavRest, -8f, -10f, 6f, damp);
                BlendBone(lUpperArm, lUpperRest, -36f + jerk * 3.5f, 24f, -12f, damp);
                BlendBone(rUpperArm, rUpperRest, -36f - jerk * 3.5f, -24f, 12f, damp);
                BlendBone(lForearm, lForeRest, -94f + jerk * 4.5f, 0f, 0f, damp);
                BlendBone(rForearm, rForeRest, -94f - jerk * 4.5f, 0f, 0f, damp);
                BlendBone(lHand, lHandRest, -10f, 0f, -8f, damp);
                BlendBone(rHand, rHandRest, -10f, 0f, 8f, damp);
                if(neck && lHand && rHand)
                {
                    Vector3 center=neck.position+transform.forward*.108f;
                    Vector3 side=transform.right*(.079f+jerk*.008f);
                    SolveNaturalArmIK(lUpperArm,lForearm,lHand,lHandRest,center-side-transform.up*.06f,
                        lUpperArm.position-transform.up*.3f-transform.right*.18f,true,.86f);
                    SolveNaturalArmIK(rUpperArm,rForearm,rHand,rHandRest,center+side-transform.up*.022f,
                        rUpperArm.position-transform.up*.3f+transform.right*.18f,false,.86f);
                }
                BlendFingers(46f + jerk * 8f, damp);
                return;
            }

            BlendBone(neck, neckRest, low > 0.65f ? -12f : 2f, 0f, 0f, damp);
            if (low > 0.65f)
                BlendBone(head, headRest, -8f, 0f, 0f, damp);
            else
                ApplyHeadLook(8f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 4f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -4f, 2f, damp);
            // Left hand rests steadily on left knee while kneeling; right arm reaches naturally forward
            BlendBone(lUpperArm, lUpperRest, -32f, 10f, -6f, damp);
            BlendBone(lForearm, lForeRest, -44f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f, -4f, damp);
            BlendBone(rUpperArm, rUpperRest, -34f, -10f, 6f, damp);
            BlendBone(rForearm, rForeRest, -38f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 4f, damp);
            BlendFingers(28f, damp);
        }

        void ApplyPackDesk(float t, float damp)
        {
            float reach = 0.5f + 0.5f * Mathf.Sin(t * 2.0f);
            BlendPelvis(new Vector3(0f, -0.04f, 0.02f), 10f + reach * 3f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 10f + reach * 2.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 6f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 4f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 8f, 0f, 0f, damp);
            ApplyHeadLook(15f, Mathf.Sin(t * 1.2f) * 6f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -5f, 2f, damp);
            BlendBone(lUpperArm, lUpperRest, -34f - reach * 8f, 10f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -36f + reach * 6f, -10f, 6f, damp);
            BlendBone(lForearm, lForeRest, -46f + reach * 12f, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -48f - reach * 10f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 6f, 0f, -4f, damp);
            BlendBone(rHand, rHandRest, 6f, 0f, 4f, damp);
            BlendFingers(30f, damp);
            ApplyStandingLegs(damp);
        }

        void ApplyInspectPhoto(float t, float damp)
        {
            float b = Mathf.Sin(t * 1.45f);
            BlendPelvis(new Vector3(0f, b * 0.003f, 0f), 3f, 0f, 0f, damp);
            BlendBone(spine, spineRest, 3.5f + b * 0.5f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2.5f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 1.5f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 8f, 0f, 0f, damp);
            ApplyHeadLook(16f, 0f, damp);

            BlendBone(lClavicle, lClavRest, -2f, 5f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -2f, -5f, 2f, damp);
            // Both hands cradle Bopha's framed photo cleanly at chest level (pure hinge elbows)
            BlendBone(lUpperArm, lUpperRest, -34f, 18f, -6f, damp);
            BlendBone(rUpperArm, rUpperRest, -34f, -18f, 6f, damp);
            BlendBone(lForearm, lForeRest, -80f, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -80f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -8f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 8f, damp);
            BlendFingers(32f, damp);
            ApplyStandingLegs(damp);
        }

        void ApplyRide(float t,float damp)
        {
            BlendBone(spine1,spine1Rest,1,0,0,damp);
            BlendBone(spine2,spine2Rest,1,0,0,damp);
            ApplyHeadLook(-2,1,damp);
            BlendBone(lClavicle,lClavRest,-2,4,0,damp);
            BlendBone(rClavicle,rClavRest,-2,-4,0,damp);
            BlendFingers(47,damp);
            BlendPelvis(new Vector3(0,-.12f+.003f*Mathf.Sin(17*t),0),5+3*braking,0,0,damp);
            BlendBone(spine,spineRest,5+braking*4,0,0,damp);
            BlendBone(neck,neckRest,-8-braking*4,0,0,damp);
            BlendBone(lThigh,lThighRest,-84,-8,-16,damp);
            BlendBone(rThigh,rThighRest,-84,8,16,damp);
            BlendBone(lCalf,lCalfRest,98,0,0,damp);
            BlendBone(rCalf,rCalfRest,98,0,0,damp);
            BlendBone(lFoot,lFootRest,-13,0,0,damp);
            BlendBone(rFoot,rFootRest,-13,0,0,damp);
        }

        void ApplyCarDriving(float t, float damp)
        {
            float micro = Mathf.Sin(t * 2.2f) * 2.0f + steeringAngleDeg * 0.25f;
            float vib = Mathf.Sin(t * 16f) * 0.002f;
            BlendPelvis(new Vector3(0f, -0.38f + vib, 0f), -6f, 0f, 0f, damp);
            BlendBone(spine, spineRest, -4f, 0f, 0f, damp);
            BlendBone(spine1, spine1Rest, 2f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 3f, 0f, 0f, damp);
            BlendBone(neck, neckRest, 1f, 0f, 0f, damp);
            ApplyHeadLook(0f, Mathf.Sin(t * 0.65f) * 4.0f, damp);

            BlendBone(lClavicle, lClavRest, -3f, 6f, -2f, damp);
            BlendBone(rClavicle, rClavRest, -3f, -6f, 2f, damp);
            BlendBone(lUpperArm, lUpperRest, -52f + micro, 12f, -8f, damp);
            BlendBone(rUpperArm, rUpperRest, -52f - micro, -12f, 8f, damp);
            BlendBone(lForearm, lForeRest, -34f, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -34f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, -6f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 6f, damp);
            BlendFingers(50f, damp);

            BlendBone(lThigh, lThighRest, -82f, -6f, 0f, damp);
            BlendBone(rThigh, rThighRest, -82f,  6f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 46f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 46f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 6f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 10f, 0f, 0f, damp);
        }

        void ApplyStandOutsideCar(float t, float damp, float speak)
        {
            float b = Mathf.Sin(t * 1.45f);
            float scan = Mathf.Sin(t * 0.52f) * 12f;
            BlendPelvis(new Vector3(0f, b * 0.0035f, 0f), 1.2f, scan * 0.14f, 0f, damp);
            BlendBone(spine, spineRest, 1.2f + b * 0.5f, scan * 0.16f, 0f, damp);
            BlendBone(spine1, spine1Rest, 0.8f, 0f, 0f, damp);
            BlendBone(spine2, spine2Rest, 0.8f, 0f, 0f, damp);
            BlendBone(neck, neckRest, -1.2f, scan * 0.32f, 0f, damp);
            ApplyHeadLook(-1.5f, scan * 0.60f, damp);

            BlendBone(lClavicle, lClavRest, -1f, 2f, -1f, damp);
            BlendBone(rClavicle, rClavRest, -1f, -2f, 1f, damp);
            BlendBone(lUpperArm, lUpperRest, -4f - speak * 6f, 5f, -4f, damp);
            BlendBone(rUpperArm, rUpperRest, -4f - speak * 9f, -5f, 4f, damp);
            BlendBone(lForearm, lForeRest, -12f - speak * 12f, 0f, 0f, damp);
            BlendBone(rForearm, rForeRest, -12f - speak * 15f, 0f, 0f, damp);
            BlendBone(lHand, lHandRest, 4f, 0f, 0f, damp);
            BlendBone(rHand, rHandRest, 4f, 0f, 0f, damp);
            BlendFingers(16f, damp);
            ApplyStandingLegs(damp);
        }

        void ApplyStandingLegs(float damp)
        {
            BlendBone(lThigh, lThighRest, -1.5f, -2f, 0f, damp);
            BlendBone(rThigh, rThighRest, -1.0f,  2f, 0f, damp);
            BlendBone(lCalf, lCalfRest, 2.5f, 0f, 0f, damp);
            BlendBone(rCalf, rCalfRest, 2.0f, 0f, 0f, damp);
            BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
            BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
        }

        void ApplyHeadLook(float defPitch, float defYaw, float damp)
        {
            if (!head) return;
            float pitch = defPitch, yaw = defYaw;
            Vector3? tgt = lookTarget ? lookTarget.position : lookWorldPos;
            if (tgt.HasValue)
            {
                Vector3 toT = tgt.Value - head.position;
                Vector3 horiz = new Vector3(toT.x, 0f, toT.z);
                if (horiz.sqrMagnitude > 0.04f)
                {
                    Vector3 lh = transform.InverseTransformDirection(horiz.normalized);
                    if (lh.z > -0.35f)
                    {
                        yaw = Mathf.Clamp(Mathf.Atan2(lh.x, Mathf.Max(0.05f, lh.z)) * Mathf.Rad2Deg, -52f, 52f);
                        pitch = Mathf.Clamp(-Mathf.Atan2(toT.y, Mathf.Max(0.25f, horiz.magnitude)) * Mathf.Rad2Deg, -22f, 24f);
                    }
                }
            }
            if (tgt.HasValue) { pitch += defPitch * 0.25f; yaw += defYaw * 0.18f; }
            pitch += listenerPitch + 2.1f * speechAccent + 3.6f*worry - 2.4f*fear;
            curHeadYaw = Mathf.Lerp(curHeadYaw, yaw, damp);
            curHeadPitch = Mathf.Lerp(curHeadPitch, pitch, damp);
            if (neck && tgt.HasValue)
                BlendBone(neck, neckRest, curHeadPitch * 0.34f, curHeadYaw * 0.34f, -curHeadYaw * 0.05f, damp);
            float share = tgt.HasValue ? 0.68f : 1.0f;
            BlendBone(head, headRest, curHeadPitch * share, curHeadYaw * share, -curHeadYaw * 0.08f, damp);
        }

        void BlendPelvis(Vector3 rootOff, float pitch, float yaw, float roll, float damp)
        {
            if (!pelvis || !pelvis.parent) return;
            curPelvisOff = Vector3.Lerp(curPelvisOff, rootOff, damp);
            pelvis.localPosition = pelvisRestPos + pelvis.parent.InverseTransformVector(transform.TransformVector(curPelvisOff));
            BlendBone(pelvis, pelvisRest, pitch, yaw, roll, damp);
        }

        void BlendBone(Transform bone, Quaternion restLocal, float pitchRightDeg, float yawUpDeg, float rollFwdDeg, float damp)
        {
            if (!bone || !bone.parent) return;
            Quaternion worldDelta = Quaternion.AngleAxis(yawUpDeg, transform.up)
                                  * Quaternion.AngleAxis(pitchRightDeg, transform.right)
                                  * Quaternion.AngleAxis(rollFwdDeg, transform.forward);
            Quaternion localDelta = Quaternion.Inverse(bone.parent.rotation) * worldDelta * bone.parent.rotation;
            bone.localRotation = Quaternion.Slerp(bone.localRotation, localDelta * restLocal, damp);
        }

        void BlendFingers(float curlDeg, float damp)
        {
            BlendHandFingers(true, curlDeg, damp);
            BlendHandFingers(false, curlDeg, damp);
        }

        internal void PoseGrip(float curl)=>BlendHandFingers(false,curl,1);

        internal void PosePacketGrip(Quaternion packet,float release,float retract)
        {
            BlendHandFingers(false,Mathf.Lerp(37,3,release)+11*retract,1);
            // Keep the thumb on the back of the paper, clear of the exposed incense.
            if(rThumbs==null||release>=1)return;
            for(int j=0;j<rThumbs.Length;j++)
            {
                var thumb=rThumbs[j];
                if(!thumb)continue;
                Vector3 axis=packet*new Vector3(1,-.17f,j==0?-.09f:0);
                Vector3 local=thumb.parent.InverseTransformDirection(axis);
                Quaternion grip=Quaternion.FromToRotation(rThumbRests[j]*Vector3.left,local)*rThumbRests[j];
                thumb.localRotation=Quaternion.Slerp(grip,thumb.localRotation,release);
            }
        }

        void BlendHandFingers(bool isLeft, float curlDeg, float damp, float typing = 0)
        {
            var fingers = isLeft ? lFingers : rFingers;
            var rests = isLeft ? lFingerRests : rFingerRests;
            var thumbs = isLeft ? lThumbs : rThumbs;
            var tRests = isLeft ? lThumbRests : rThumbRests;
            if (fingers == null || rests == null) return;
            float time = animClock + phaseOffset;
            float open = Mathf.InverseLerp(32, 10, curlDeg);
            float side = isLeft ? -1 : 1;
            float beat = time * 7.1f;
            int key = Mathf.FloorToInt(beat);
            bool strike = typing > 0 && ((key & 1) == 0) == isLeft;
            float pulse = strike ? Mathf.Sin((beat - key) * Mathf.PI) * typing : 0;
            for (int i = 0; i < fingers.Length; i++)
            {
                if (!fingers[i]) continue;
                float sc = (fingerCurlScale != null && i < fingerCurlScale.Length) ? fingerCurlScale[i] : 1f;
                int finger = i % 4;
                float motion = Mathf.Sin(time * 2.2f + side - finger * .48f) * (1.3f + speechGestureWeight * 2.7f);
                float bend = curlDeg + open * motion;
                if (finger == (key / 2) % 4) bend += 12 * pulse;
                float fan = i < 4 ? side * (1.5f - finger) * (1.8f + speechGestureWeight) * open : 0;
                Quaternion target = rests[i] * Quaternion.Euler(0f, fan, -Mathf.Min(69, bend * sc));
                fingers[i].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(fingers[i].localRotation, target, damp);
            }
            if (thumbs != null && tRests != null)
            {
                float tc = Mathf.Clamp(curlDeg * 0.48f, -8f, 28f);
                for (int j = 0; j < thumbs.Length; j++)
                {
                    if (!thumbs[j]) continue;
                    float js = j == 0 ? 1f : (j == 1 ? 0.75f : 0.55f);
                    Quaternion target = tRests[j] * Quaternion.Euler(0f, 0f, -tc * js);
                    thumbs[j].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(thumbs[j].localRotation, target, damp);
                }
            }
        }

        /// <summary>
        /// Anatomically safe 2-bone analytical arm IK:
        /// - Moves upper arm and forearm cleanly toward target using an outward-downward elbow pole vector.
        /// - Keeps the wrist smoothly aligned to its natural Bip01 hand rest rotation (no broken 90-deg snaps).
        /// </summary>
        static void SolveNaturalArmIK(
            Transform upper, Transform forearm, Transform hand, Quaternion handRestLocal,
            Vector3 targetHandWorld, Vector3 elbowHintWorld, bool isLeft, float damp)
        {
            Vector3 upperPos = upper.position;
            float l1 = Vector3.Distance(upperPos, forearm.position);
            float l2 = Vector3.Distance(forearm.position, hand.position);
            if (l1 < 0.01f || l2 < 0.01f) return;

            Vector3 toTarget = targetHandWorld - upperPos;
            float minReach = Mathf.Max(Mathf.Abs(l1 - l2) + 0.08f, (l1 + l2) * 0.34f);
            float maxReach = (l1 + l2) * 0.96f;
            float dist = Mathf.Clamp(toTarget.magnitude, minReach, maxReach);
            Vector3 dir = toTarget.sqrMagnitude > 1e-5f ? toTarget.normalized : Vector3.forward;

            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 hintVec = elbowHintWorld - upperPos;
            Vector3 bendDir = hintVec - Vector3.Dot(hintVec, dir) * dir;
            bendDir = bendDir.sqrMagnitude < 1e-4f ? Vector3.down : bendDir.normalized;
            Vector3 desiredElbow = upperPos + dir * (l1 * cosA) + bendDir * (l1 * sinA);

            Quaternion tgtUpper = Quaternion.FromToRotation((forearm.position - upperPos).normalized, (desiredElbow - upperPos).normalized) * upper.rotation;
            upper.rotation = damp >= 0.999f ? tgtUpper : Quaternion.Slerp(upper.rotation, tgtUpper, damp);

            Vector3 clampedHandTarget = upperPos + dir * dist;
            Quaternion tgtFore = Quaternion.FromToRotation((hand.position - forearm.position).normalized, (clampedHandTarget - forearm.position).normalized) * forearm.rotation;
            forearm.rotation = damp >= 0.999f ? tgtFore : Quaternion.Slerp(forearm.rotation, tgtFore, damp);

            // Keep wrist strictly in natural anatomical alignment relative to the forearm!
            Quaternion naturalWrist = handRestLocal * Quaternion.Euler(0f, 0f, isLeft ? -6f : 6f);
            hand.localRotation = damp >= 0.999f ? naturalWrist : Quaternion.Slerp(hand.localRotation, naturalWrist, damp);
        }
    }
}
