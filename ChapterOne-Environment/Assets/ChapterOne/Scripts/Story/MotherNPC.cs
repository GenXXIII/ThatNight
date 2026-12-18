// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// MotherNPC.cs — Mother of the Bride (Biological Mother)
//
// STRICT CANON: This is the bride's BIOLOGICAL MOTHER, NOT an aunt.
// Supports realistic seated pose (living room teak armchair), natural human
// walking animation across waypoints, warm standing idle, and eye/head tracking.
// ============================================================================

using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum MotherPosition
    {
        LivingRoom,  // Seated on the Cambodian teak armchair in the living room
        Bedroom,     // Standing on the Bride's left side beside the dressing table
        Ceremony,    // Beside the bride at ceremony
        Reception,   // At the reception celebration
    }

    public enum MotherPoseState
    {
        Standing,
        Sitting,
        Walking
    }

    [ExecuteAlways]
    public sealed class MotherNPC : WorldInteractable
    {
        // Exact 4-leg centerline & straight-forward facing (323.0 deg) of Salon Chheu's right teak armchair
        public static readonly Vector3 LivingRoomChairBase = new(1.2899f, 23.7130f, 16.7407f);
        public static readonly Vector3 LivingRoomChairForward = new Vector3(-0.6018f, 0f, 0.7986f).normalized;
        public static readonly Quaternion LivingRoomChairRot = Quaternion.Euler(0f, 323f, 0f);
        // Exact symmetric wrist positions so both OPEN, FLAT PALMS & ALL 5 FINGERTIPS rest cleanly ON TOP OF the wooden armrests
        public static readonly Vector3 RightArmrestRestPos = new(1.436f, 24.448f, 17.044f);
        public static readonly Vector3 LeftArmrestRestPos  = new(0.958f, 24.448f, 16.684f);

        [Header("Character")]
        public Transform head;
        public MotherPosition currentPosition = MotherPosition.LivingRoom;
        public MotherPoseState poseState = MotherPoseState.Sitting;

        Transform playerCam;
        readonly NpcLookPose lookPose = new NpcLookPose();
        readonly KhmerFaceSyncRig faceRig = new KhmerFaceSyncRig();

        public override float Reach => 1.85f;
        public override string Prompt => "Talk to Mother";
        public override bool CanUse => ChapterOneDirector.Instance &&
            (ChapterOneDirector.Instance.currentScene == GameScene.Scene04_LivingRoom ||
             ChapterOneDirector.Instance.currentScene == GameScene.Scene06_Ceremony ||
             ChapterOneDirector.Instance.currentScene == GameScene.Scene07_Reception);

        [Header("Skeleton Bones")]
        public Transform pelvis;
        public Transform spine;
        public Transform spine1;
        public Transform spine2;
        public Transform neck;
        public Transform lUpperArm;
        public Transform rUpperArm;
        public Transform lForearm;
        public Transform rForearm;
        public Transform lHand;
        public Transform rHand;
        public Transform lThigh;
        public Transform rThigh;
        public Transform lCalf;
        public Transform rCalf;
        public Transform lFoot;
        public Transform rFoot;

        Transform[] lFingerRoots;
        Transform[] rFingerRoots;
        Quaternion[] lFingerRests;
        Quaternion[] rFingerRests;
        Transform lThumbRoot, rThumbRoot;
        Quaternion lThumbRest, rThumbRest;

        Vector3 pelvisRestPos;
        Quaternion pelvisRestRot;
        Quaternion spineRest, spine1Rest, spine2Rest, neckRest;
        Quaternion lForeRest, rForeRest, lHandRest, rHandRest;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest, lFootRest, rFootRest;
        bool bonesCached;
        bool poseInitialized;
        Vector3 curPelvisOff;
        float walkCycle, gestureWeight;

        public bool IsWalking => poseState == MotherPoseState.Walking;
        public bool IsDancingRomvong { get; set; }

        void Start()
        {
            var cam = Camera.main;
            if (cam) playerCam = cam.transform;
            CacheBones();
        }

        public void CacheBones()
        {
            if (!pelvis) pelvis = FindBone(transform, "Bip01");
            if (!spine) spine = FindBone(transform, "Bip01 Spine");
            if (!spine1) spine1 = FindBone(transform, "Bip01 Spine1");
            if (!spine2) spine2 = FindBone(transform, "Bip01 Spine2");
            if (!neck) neck = FindBone(transform, "Bip01 Neck");
            if (!head) head = FindBone(transform, "Bip01 Head");
            if (!lUpperArm) lUpperArm = FindBone(transform, "Bip01 L UpperArm");
            if (!rUpperArm) rUpperArm = FindBone(transform, "Bip01 R UpperArm");
            if (!lForearm) lForearm = FindBone(transform, "Bip01 L Forearm");
            if (!rForearm) rForearm = FindBone(transform, "Bip01 R Forearm");
            if (!lHand) lHand = FindBone(transform, "Bip01 L Hand");
            if (!rHand) rHand = FindBone(transform, "Bip01 R Hand");
            if (!lThigh) lThigh = FindBone(transform, "Bip01 L Thigh");
            if (!rThigh) rThigh = FindBone(transform, "Bip01 R Thigh");
            if (!lCalf) lCalf = FindBone(transform, "Bip01 L Calf");
            if (!rCalf) rCalf = FindBone(transform, "Bip01 R Calf");
            if (!lFoot) lFoot = FindBone(transform, "Bip01 L Foot");
            if (!rFoot) rFoot = FindBone(transform, "Bip01 R Foot");

            if (bonesCached) return;

            // Immutable standing rest pose from Female_Adult_01.fbx so [ExecuteAlways], scene saves,
            // domain reloads, and Play Mode NEVER double-apply seated offsets onto already-posed bones.
            pelvisRestPos = new Vector3(0f, 0.92329f, 0f);
            pelvisRestRot = new Quaternion(-0.5f, 0.5f, 0.5f, 0.5f);
            spineRest     = new Quaternion(0f, 0f, 0.01090f, 0.99994f);
            spine1Rest    = new Quaternion(0f, 0f, 0.04302f, 0.99907f);
            spine2Rest    = new Quaternion(0f, 0f, 0.02614f, 0.99966f);
            neckRest      = new Quaternion(0f, 0f, -0.19071f, 0.98165f);
            lForeRest     = new Quaternion(0f, 0f, 0.20290f, 0.97920f);
            rForeRest     = new Quaternion(0f, 0f, 0.20290f, 0.97920f);
            lHandRest     = new Quaternion(-0.67395f, -0.09312f, -0.06877f, 0.72966f);
            rHandRest     = new Quaternion(0.67395f, 0.09312f, -0.06877f, 0.72966f);
            lThighRest    = new Quaternion(0.04547f, 0.98888f, 0.13938f, 0.02488f);
            rThighRest    = new Quaternion(0.04547f, 0.98888f, -0.13937f, -0.02488f);
            lCalfRest     = new Quaternion(0f, 0f, 0.00055f, 1f);
            rCalfRest     = new Quaternion(0f, 0f, 0.00055f, 1f);
            lFootRest     = new Quaternion(0.01478f, 0.02790f, -0.04091f, 0.99866f);
            rFootRest     = new Quaternion(-0.01478f, -0.02790f, -0.04091f, 0.99866f);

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
            lFingerRoots = new Transform[lNames.Length];
            rFingerRoots = new Transform[rNames.Length];
            for (int i = 0; i < lNames.Length; i++)
            {
                lFingerRoots[i] = FindBone(transform, lNames[i]);
                rFingerRoots[i] = FindBone(transform, rNames[i]);
            }
            lThumbRoot = FindBone(transform, "Bip01 L Finger0");
            rThumbRoot = FindBone(transform, "Bip01 R Finger0");
            lThumbRest = new Quaternion(0.7068f, -0.3075f, 0.0160f, 0.6368f);
            rThumbRest = new Quaternion(-0.7068f, 0.3075f, 0.0160f, 0.6368f);

            faceRig.CacheBones(transform, 1.7f);
            bonesCached = true;
        }

        static Transform FindBone(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindBone(parent.GetChild(i), name);
                if (found) return found;
            }
            return null;
        }

        public Vector3 GetHeadWorldPosition()
        {
            if (head) return head.position;
            return transform.position + Vector3.up * (poseState == MotherPoseState.Sitting ? 1.12f : 1.50f);
        }

        public void SetPoseState(MotherPoseState state)
        {
            poseState = state;
        }

        /// <summary>
        /// Smoothly stands up from the chair (if seated), walks along waypoints with natural human stride,
        /// and turns smoothly to face finalLookAt on arrival.
        /// </summary>
        public IEnumerator WalkAlongPath(Vector3[] waypoints, Vector3 finalLookAt, float speed = 1.25f)
        {
            if (waypoints == null || waypoints.Length == 0) yield break;

            // Stand up gracefully from the living room chair first
            if (poseState == MotherPoseState.Sitting)
            {
                poseState = MotherPoseState.Standing;
                Vector3 standStep = transform.position + transform.forward * 0.42f;
                Vector3 startP = transform.position;
                for (float t = 0f; t < 0.65f; t += Time.deltaTime)
                {
                    float u = Mathf.SmoothStep(0f, 1f, t / 0.65f);
                    transform.position = Vector3.Lerp(startP, standStep, u);
                    yield return null;
                }
                transform.position = standStep;
            }

            poseState = MotherPoseState.Walking;
            float velocity = 0f;
            speed = Mathf.Max(0.1f, speed);

            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector3 wp = waypoints[i];
                while (true)
                {
                    float dt = Time.deltaTime;

                    Vector3 toWp = wp - transform.position;
                    toWp.y = 0f;
                    float dist = toWp.magnitude;
                    if (dist <= 0.005f) { transform.position = wp; break; }

                    Vector3 dir = toWp / dist;
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-7.5f * dt));

                    float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, dir));
                    float approach = i == waypoints.Length - 1 ? Mathf.Sqrt(4.2f * dist) : speed;
                    velocity = Mathf.MoveTowards(velocity, Mathf.Min(speed, approach) * alignment, 2.6f * dt);
                    float step = Mathf.Min(dist, velocity * dt);
                    transform.position = Vector3.Lerp(transform.position, wp, step / dist);
                    walkCycle += (step / 1.30f) * Mathf.PI * 2f;
                    yield return null;
                }
            }

            poseState = MotherPoseState.Standing;

            // Smoothly turn to face her daughter warmly on arrival
            Vector3 toLook = finalLookAt - transform.position;
            toLook.y = 0f;
            if (toLook.sqrMagnitude > 0.005f)
            {
                Quaternion startR = transform.rotation;
                Quaternion endR = Quaternion.LookRotation(toLook.normalized);
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    transform.rotation = Quaternion.Slerp(startR, endR, Mathf.SmoothStep(0f, 1f, t / 0.45f));
                    yield return null;
                }
                transform.rotation = endR;
            }
        }

        void LateUpdate()
        {
            if (!bonesCached) CacheBones();
            float dt = Application.isPlaying ? Mathf.Min(Time.deltaTime, 0.05f) : 0.05f;
            ApplyBodyPose(dt);

            if (!Application.isPlaying) return;
            if (!playerCam) { var cam = Camera.main; if (cam) playerCam = cam.transform; }

            // Warm head tracking toward daughter when stationary
            if (head) lookPose.UpdatePose(transform, head, poseState == MotherPoseState.Walking ? null : playerCam);

            // Living 22-bone facial animation: natural downward blinks, eye tracking, warm smile, & dialogue lip-sync!
            Vector3? lookPos = (poseState != MotherPoseState.Walking && playerCam) ? (Vector3?)playerCam.position : null;
            faceRig.UpdateFace(dt, Time.time, KhmerEmotion.Joyful, DialogueSpeaker.Mother, lookPos);
        }

        void ApplyBodyPose(float dt)
        {
            float breath = Application.isPlaying ? Mathf.Sin(Time.time * 1.85f) : 0f;
            float damp = (Application.isPlaying && poseInitialized)
                ? (1f - Mathf.Exp(-7.5f * Mathf.Max(0.001f, dt)))
                : 1f;
            poseInitialized = true;

            if (poseState == MotherPoseState.Sitting)
            {
                // Anatomically grounded seated posture ON TOP OF the 0.472m teak seat plank:
                // - Hip center sits ~11cm above seat surface (pelvis -0.305m) so ZERO thigh/skirt bulges underneath the chair!
                // - Thighs angle gently down (-74 deg) to the front seat edge, calves hang straight down (+74 deg) -> bare feet FLAT ON FLOOR!
                // - Exact 2-bone analytical IK places BOTH hands cleanly grabbing the left & right wooden armrests!
                BlendPelvis(new Vector3(0f, -0.305f, 0.02f), -4f, 0f, 0f, damp);
                BlendBone(spine, spineRest, -2f + breath * 0.5f, 0f, 0f, damp);
                BlendBone(spine1, spine1Rest, -2f, 0f, 0f, damp);
                BlendBone(spine2, spine2Rest, 2f + breath * 0.4f, 0f, 0f, damp);
                BlendBone(neck, neckRest, 3f, 0f, 0f, damp);

                // Thighs gently sloped (-74 deg) & calves straight vertical (+74 deg) planting both bare feet flat on floor
                BlendBone(lThigh, lThighRest, -74f, -3f, 2f, damp);
                BlendBone(rThigh, rThighRest, -74f, 3f, -2f, damp);
                BlendBone(lCalf, lCalfRest, 74f, 0f, 0f, damp);
                BlendBone(rCalf, rCalfRest, 74f, 0f, 0f, damp);
                BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
                BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);

                // Solve BOTH arms symmetrically so forearms & open flat palms rest gently ON TOP of the two wooden armrests!
                if (lUpperArm && lForearm && lHand)
                {
                    Vector3 lPole = lUpperArm.position - transform.forward * 0.34f - transform.up * 0.44f - transform.right * 0.14f;
                    SolveArmIK(lUpperArm, lForearm, lHand, LeftArmrestRestPos, lPole, isLeft: true);
                }
                if (rUpperArm && rForearm && rHand)
                {
                    Vector3 rPole = rUpperArm.position - transform.forward * 0.34f - transform.up * 0.44f + transform.right * 0.14f;
                    SolveArmIK(rUpperArm, rForearm, rHand, RightArmrestRestPos, rPole, isLeft: false);
                }
                // Open, flat, relaxed resting fingers level on top of the wooden armrest (zero wood clipping, zero floating)
                BlendRelaxedFingers(curlDeg: -10f, damp: damp, liftThumbForArmrest: true);
            }
            else if (poseState == MotherPoseState.Walking)
            {
                // True biomechanical human walk cycle:
                // Pelvis vaults HIGHEST at mid-stance (-cos(2*c)), shifts laterally OVER the planted stance leg,
                // ribcage counter-rotates against hips, elbows lag behind shoulders, and knees follow real double-peak flexion!
                float c = walkCycle;
                float midVault = -Mathf.Cos(c * 2f);
                float latShift =  Mathf.Sin(c);
                float hipTwist =  Mathf.Cos(c);
                float bob = -0.011f + midVault * 0.022f;

                BlendPelvis(new Vector3(latShift * 0.022f, bob, 0f), 2.8f, hipTwist * 6.8f, -latShift * 3.2f, damp);
                BlendBone(spine,  spineRest,  2.2f + midVault * 0.7f, -hipTwist * 4.2f, latShift * 2.0f, damp);
                BlendBone(spine1, spine1Rest, 1.5f,                   -hipTwist * 5.0f, latShift * 1.2f, damp);
                BlendBone(spine2, spine2Rest, 1.2f,                   -hipTwist * 4.2f, -latShift * 0.8f, damp);
                BlendBone(neck,   neckRest,  -1.5f - midVault * 1.2f,  hipTwist * 3.5f, 0f, damp);

                // Graceful natural motherly arm swing with phase-lagged elbows & relaxed curved fingers
                float armSwing  = Mathf.Cos(c - 0.12f);
                float elbowLagL = Mathf.Cos(c - 0.48f);
                float elbowLagR = Mathf.Cos(c + Mathf.PI - 0.48f);
                BlendArm(lUpperArm,  armSwing * 20f - 2f,  6f, -5f, damp);
                BlendArm(rUpperArm, -armSwing * 20f - 2f, -6f,  5f, damp);
                BlendBone(lForearm, lForeRest, -16f - Mathf.Clamp01(-elbowLagL) * 20f, 4f, 0f, damp);
                BlendBone(rForearm, rForeRest, -16f - Mathf.Clamp01(-elbowLagR) * 20f, -4f, 0f, damp);
                BlendBone(lHand, lHandRest,  armSwing * 7f, 0f, -4f, damp);
                BlendBone(rHand, rHandRest, -armSwing * 7f, 0f,  4f, damp);
                BlendRelaxedFingers(curlDeg: 20f, damp: damp);

                // Asymmetric 60/40 stance-swing real human legs (double-peak knee absorption + swing clearance + ankle roll)
                EvalWalkLeg(Mathf.Repeat(c, Mathf.PI * 2f), out float lThighP, out float lKneeP, out float lAnkleP);
                EvalWalkLeg(Mathf.Repeat(c + Mathf.PI, Mathf.PI * 2f), out float rThighP, out float rKneeP, out float rAnkleP);
                BlendBone(lThigh, lThighRest, lThighP, -1.5f, 0f, damp);
                BlendBone(rThigh, rThighRest, rThighP,  1.5f, 0f, damp);
                BlendBone(lCalf,  lCalfRest,  lKneeP,   0f,   0f, damp);
                BlendBone(rCalf,  rCalfRest,  rKneeP,   0f,   0f, damp);
                BlendBone(lFoot,  lFootRest,  lAnkleP,  0f,   0f, damp);
                BlendBone(rFoot,  rFootRest,  rAnkleP,  0f,   0f, damp);
            }
            else
            {
                if (IsDancingRomvong && Application.isPlaying)
                {
                    // Graceful Khmer Romvong swaying dance posture
                    float d = Time.time * 2.6f + 1.2f;
                    BlendPelvis(new Vector3(Mathf.Sin(d * 0.5f) * 0.02f, Mathf.Abs(Mathf.Sin(d)) * 0.018f, 0f), 0f, Mathf.Sin(d) * 8f, 0f, damp);
                    BlendBone(spine, spineRest, 2f, -Mathf.Sin(d) * 6f, 0f, damp);
                    BlendBone(spine1, spine1Rest, 1f, Mathf.Sin(d) * 4f, 0f, damp);
                    BlendBone(spine2, spine2Rest, 1f, 0f, 0f, damp);
                    BlendBone(neck, neckRest, 0f, 0f, 0f, damp);

                    BlendArm(lUpperArm, -42f + Mathf.Sin(d) * 14f, 18f + Mathf.Cos(d) * 10f, -12f, damp);
                    BlendArm(rUpperArm, -44f - Mathf.Sin(d) * 14f, -18f - Mathf.Cos(d) * 10f, 12f, damp);
                    BlendBone(lForearm, lForeRest, -36f + Mathf.Sin(d) * 10f, 6f, 0f, damp);
                    BlendBone(rForearm, rForeRest, -36f - Mathf.Sin(d) * 10f, -6f, 0f, damp);
                    BlendBone(lHand, lHandRest, -14f, 0f, -12f, damp);
                    BlendBone(rHand, rHandRest, -14f, 0f, 12f, damp);
                    BlendRelaxedFingers(curlDeg: 8f, damp: damp);
                }
                else
                {
                    // Warm, expressive living standing posture: automatically gestures affectionately with hands
                    // when Mother is speaking to Bride (e.g. dressing table heart-to-heart!), and listens tenderly when quiet!
                    var narr = ChapterOneNarrative.Instance;
                    bool isTalking = Application.isPlaying && narr && narr.IsCurrentSpeaker(DialogueSpeaker.Mother);
                    float effort = isTalking ? Mathf.Clamp01(narr.CurrentVoiceAmplitude * 1.5f) : 0f;
                    gestureWeight = Mathf.Lerp(gestureWeight, effort, 1f - Mathf.Exp(-5f * dt));
                    float gest = Application.isPlaying ? Mathf.Sin(Time.time * 2.35f) : 0f;
                    float gest2 = Application.isPlaying ? Mathf.Cos(Time.time * 1.65f) : 0f;
                    float talkW = gestureWeight;

                    BlendPelvis(new Vector3(gest2 * 0.012f * talkW, breath * 0.003f, 0f), talkW * 2.5f, gest2 * 3.5f * talkW, 0f, damp);
                    BlendBone(spine, spineRest, 1.5f + breath * 0.6f + talkW * 2.2f, gest2 * 2.8f * talkW, 0f, damp);
                    BlendBone(spine1, spine1Rest, 1.0f + talkW * 1.2f, 0f, 0f, damp);
                    BlendBone(spine2, spine2Rest, 1.5f + breath * 0.5f, 0f, 0f, damp);
                    BlendBone(neck, neckRest, talkW * (1.8f + gest * 2.2f), gest2 * 3.5f * talkW, 0f, damp);

                    if (talkW > 0.14f)
                    {
                        // Gentle motherly open-palm expressive speaking gestures near waist/chest!
                        BlendArm(lUpperArm, -20f + gest * 7f,  12f, -6f, damp);
                        BlendArm(rUpperArm, -28f - gest * 9f, -14f,  8f, damp);
                        BlendBone(lForearm, lForeRest, -52f + gest2 * 10f,  14f, 0f, damp);
                        BlendBone(rForearm, rForeRest, -58f - gest  * 12f, -14f, 0f, damp);
                        BlendBone(lHand, lHandRest, -4f + gest * 8f, 0f, -8f, damp);
                        BlendBone(rHand, rHandRest, -8f - gest * 10f, 0f,  8f, damp);
                        BlendRelaxedFingers(curlDeg: 10f, damp: damp);
                    }
                    else
                    {
                        // Relaxed affectionate listening posture (hands softly clasped near waist, gentle attentive breath)
                        BlendArm(lUpperArm, -10f + breath * 1.0f,  8f, -5f, damp);
                        BlendArm(rUpperArm, -10f + breath * 1.0f, -8f,  5f, damp);
                        BlendBone(lForearm, lForeRest, -32f,  12f, 0f, damp);
                        BlendBone(rForearm, rForeRest, -32f, -12f, 0f, damp);
                        BlendBone(lHand, lHandRest, 6f, 0f, -6f, damp);
                        BlendBone(rHand, rHandRest, 6f, 0f,  6f, damp);
                        BlendRelaxedFingers(curlDeg: 16f, damp: damp);
                    }
                }

                BlendBone(lThigh, lThighRest, -1f, 0f, 0f, damp);
                BlendBone(rThigh, rThighRest, -1f, 0f, 0f, damp);
                BlendBone(lCalf, lCalfRest, 2f, 0f, 0f, damp);
                BlendBone(rCalf, rCalfRest, 2f, 0f, 0f, damp);
                BlendBone(lFoot, lFootRest, 0f, 0f, 0f, damp);
                BlendBone(rFoot, rFootRest, 0f, 0f, 0f, damp);
            }
        }

        /// <summary>
        /// Exact 2-bone analytical IK solver that places Mother's wrist directly on the wooden armrest
        /// with her elbow resting naturally behind/outside and her palm gripping down onto the armrest bar.
        /// </summary>
        void SolveArmIK(Transform upper, Transform fore, Transform hand, Vector3 targetWorld, Vector3 poleWorld, bool isLeft)
        {
            // Start from relaxed neutral arm so consecutive frames remain rock-steady
            Vector3 restEuler = isLeft ? new Vector3(5.35f, 277.5f, 354.74f) : new Vector3(354.65f, 82.5f, 354.74f);
            upper.localRotation = Quaternion.Euler(restEuler);
            fore.localRotation = isLeft ? lForeRest : rForeRest;
            hand.localRotation = isLeft ? lHandRest : rHandRest;

            Vector3 a = upper.position;
            Vector3 b = fore.position;
            Vector3 c = hand.position;

            float lenAB = Vector3.Distance(a, b);
            float lenBC = Vector3.Distance(b, c);
            if (lenAB < 0.01f || lenBC < 0.01f) return;

            Vector3 toTarget = targetWorld - a;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(lenAB - lenBC) + 0.01f, (lenAB + lenBC) - 0.008f);
            Vector3 dirAT = toTarget.normalized;

            // Law of cosines for shoulder angle to elbow
            float cosA = Mathf.Clamp((lenAB * lenAB + dist * dist - lenBC * lenBC) / (2f * lenAB * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            // Bend direction toward natural elbow pole
            Vector3 toPole = poleWorld - a;
            Vector3 bendDir = toPole - dirAT * Vector3.Dot(toPole, dirAT);
            bendDir = bendDir.sqrMagnitude > 1e-6f ? bendDir.normalized : -transform.up;

            Vector3 desiredElbow = a + (dirAT * cosA + bendDir * sinA) * lenAB;

            // 1. Aim upper arm bone from shoulder to desired elbow
            Vector3 curUpperDir = (fore.position - upper.position).normalized;
            Vector3 newUpperDir = (desiredElbow - upper.position).normalized;
            upper.rotation = Quaternion.FromToRotation(curUpperDir, newUpperDir) * upper.rotation;

            // 2. Aim forearm bone from elbow to exact armrest grasp target
            Vector3 curForeDir = (hand.position - fore.position).normalized;
            Vector3 newForeDir = (targetWorld - fore.position).normalized;
            fore.rotation = Quaternion.FromToRotation(curForeDir, newForeDir) * fore.rotation;

            // 3. Orient hand OPEN & EXACTLY LEVEL PALM-DOWN on top of the horizontal wooden armrest.
            // Measure the TRUE palm plane from index (Finger1), middle (Finger2), and pinky (Finger4) knuckles
            // so index, middle, ring, and pinky ALL sit level on top of the wood (eliminating the ~9 deg pinky droop!).
            Transform idxBone = isLeft ? (lFingerRoots != null && lFingerRoots.Length > 0 ? lFingerRoots[0] : null)
                                       : (rFingerRoots != null && rFingerRoots.Length > 0 ? rFingerRoots[0] : null);
            Transform midBone = isLeft ? (lFingerRoots != null && lFingerRoots.Length > 1 ? lFingerRoots[1] : null)
                                       : (rFingerRoots != null && rFingerRoots.Length > 1 ? rFingerRoots[1] : null);
            Transform pnkBone = isLeft ? (lFingerRoots != null && lFingerRoots.Length > 3 ? lFingerRoots[3] : null)
                                       : (rFingerRoots != null && rFingerRoots.Length > 3 ? rFingerRoots[3] : null);

            Vector3 curHandFwd = midBone ? (midBone.position - hand.position).normalized : -hand.right;
            Vector3 wantFwd = (transform.forward * 0.9995f + transform.up * 0.032f).normalized;
            hand.rotation = Quaternion.FromToRotation(curHandFwd, wantFwd) * hand.rotation;

            Vector3 curPalmDown = hand.up;
            if (idxBone && midBone && pnkBone)
            {
                Vector3 fwdV = (midBone.position - hand.position).normalized;
                Vector3 acrossV = (idxBone.position - pnkBone.position).normalized; // pinky -> index
                // True outward palm normal pointing DOWN toward the wood on both left & right hands
                Vector3 geomPalm = isLeft ? Vector3.Cross(acrossV, fwdV) : Vector3.Cross(fwdV, acrossV);
                if (geomPalm.sqrMagnitude > 1e-4f) curPalmDown = geomPalm.normalized;
            }
            Vector3 projCur = Vector3.ProjectOnPlane(curPalmDown, wantFwd);
            Vector3 projWant = Vector3.ProjectOnPlane(-transform.up, wantFwd);
            if (projCur.sqrMagnitude > 1e-4f && projWant.sqrMagnitude > 1e-4f)
            {
                float rollFix = Vector3.SignedAngle(projCur.normalized, projWant.normalized, wantFwd);
                hand.rotation = Quaternion.AngleAxis(rollFix, wantFwd) * hand.rotation;
            }
        }

        void BlendRelaxedFingers(float curlDeg, float damp, bool liftThumbForArmrest = false)
        {
            if (lFingerRoots == null || rFingerRoots == null) return;
            Quaternion curlQ = Quaternion.Euler(0f, 0f, -curlDeg);
            for (int i = 0; i < lFingerRoots.Length; i++)
            {
                if (lFingerRoots[i])
                {
                    Quaternion target = lFingerRests[i] * curlQ;
                    lFingerRoots[i].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(lFingerRoots[i].localRotation, target, damp);
                }
                if (rFingerRoots[i])
                {
                    Quaternion target = rFingerRests[i] * curlQ;
                    rFingerRoots[i].localRotation = damp >= 0.999f ? target : Quaternion.Slerp(rFingerRoots[i].localRotation, target, damp);
                }
            }
            if (lThumbRoot)
            {
                Quaternion tTarget = liftThumbForArmrest ? lThumbRest * Quaternion.Euler(0f, 18f, 16f) : lThumbRest;
                lThumbRoot.localRotation = damp >= 0.999f ? tTarget : Quaternion.Slerp(lThumbRoot.localRotation, tTarget, damp);
            }
            if (rThumbRoot)
            {
                Quaternion tTarget = liftThumbForArmrest ? rThumbRest * Quaternion.Euler(0f, -18f, 16f) : rThumbRest;
                rThumbRoot.localRotation = damp >= 0.999f ? tTarget : Quaternion.Slerp(rThumbRoot.localRotation, tTarget, damp);
            }
        }

        static void EvalWalkLeg(float phaseRad, out float thighDeg, out float kneeDeg, out float ankleDeg)
        {
            float u = Mathf.Repeat(phaseRad / (Mathf.PI * 2f), 1f);
            if (u < 0.58f)
            {
                float s = u / 0.58f;
                thighDeg = Mathf.Lerp(-22f, 16f, s + Mathf.Sin(s * Mathf.PI) * 0.05f);
            }
            else
            {
                float s = (u - 0.58f) / 0.42f;
                thighDeg = Mathf.Lerp(16f, -22f, Mathf.SmoothStep(0f, 1f, s)) - Mathf.Sin(s * Mathf.PI) * 3.5f;
            }

            if (u < 0.14f)      kneeDeg = Mathf.Lerp(5f, 15f, Mathf.SmoothStep(0f, 1f, u / 0.14f));
            else if (u < 0.36f) kneeDeg = Mathf.Lerp(15f, 4f, Mathf.SmoothStep(0f, 1f, (u - 0.14f) / 0.22f));
            else if (u < 0.58f) kneeDeg = Mathf.Lerp(4f, 30f, Mathf.SmoothStep(0f, 1f, (u - 0.36f) / 0.22f));
            else if (u < 0.77f) kneeDeg = Mathf.Lerp(30f, 54f, Mathf.SmoothStep(0f, 1f, (u - 0.58f) / 0.19f));
            else                kneeDeg = Mathf.Lerp(54f, 5f, Mathf.SmoothStep(0f, 1f, (u - 0.77f) / 0.23f));

            if (u < 0.10f)      ankleDeg = Mathf.Lerp(-11f, 2f, u / 0.10f);
            else if (u < 0.44f) ankleDeg = Mathf.Lerp(2f, -5f, (u - 0.10f) / 0.34f);
            else if (u < 0.62f) ankleDeg = Mathf.Lerp(-5f, 20f, Mathf.SmoothStep(0f, 1f, (u - 0.44f) / 0.18f));
            else if (u < 0.84f) ankleDeg = Mathf.Lerp(20f, -9f, Mathf.SmoothStep(0f, 1f, (u - 0.62f) / 0.22f));
            else                ankleDeg = Mathf.Lerp(-9f, -11f, (u - 0.84f) / 0.16f);
        }

        void BlendPelvis(Vector3 rootSpaceOffset, float pitchDeg, float yawDeg, float rollDeg, float damp)
        {
            if (!pelvis || !pelvis.parent) return;
            curPelvisOff = Vector3.Lerp(curPelvisOff, rootSpaceOffset, damp);
            pelvis.localPosition = pelvisRestPos + pelvis.parent.InverseTransformVector(transform.TransformVector(curPelvisOff));
            BlendBone(pelvis, pelvisRestRot, pitchDeg, yawDeg, rollDeg, damp);
        }

        void BlendArm(Transform arm, float pitchDeg, float yawDeg, float rollDeg, float damp)
        {
            if (!arm || !arm.parent) return;
            Vector3 euler = arm == lUpperArm ? new Vector3(5.35f, 277.5f, 354.74f) : new Vector3(354.65f, 82.5f, 354.74f);
            BlendBone(arm, Quaternion.Euler(euler), pitchDeg, yawDeg, rollDeg, damp);
        }

        void BlendBone(Transform bone, Quaternion restLocal, float pitchRightDeg, float yawUpDeg, float rollFwdDeg, float damp)
        {
            if (!bone || !bone.parent) return;
            Quaternion worldDelta = Quaternion.AngleAxis(yawUpDeg, transform.up)
                                  * Quaternion.AngleAxis(pitchRightDeg, transform.right)
                                  * Quaternion.AngleAxis(rollFwdDeg, transform.forward);
            Quaternion localDelta = Quaternion.Inverse(bone.parent.rotation) * worldDelta * bone.parent.rotation;
            Quaternion targetLocal = localDelta * restLocal;
            bone.localRotation = damp >= 0.999f ? targetLocal : Quaternion.Slerp(bone.localRotation, targetLocal, damp);
        }

        public override void Use(PlayerInteraction player)
        {
            var director = ChapterOneDirector.Instance;
            if (!director) return;

            switch (director.currentScene)
            {
                case GameScene.Scene04_LivingRoom:
                    director.OnMotherTalkedLivingRoom();
                    break;
                case GameScene.Scene06_Ceremony:
                    director.OnCeremonyInteraction();
                    break;
                case GameScene.Scene07_Reception:
                    director.OnReceptionInteraction();
                    break;
            }
        }

        public void MoveToPosition(MotherPosition pos)
        {
            currentPosition = pos;
            switch (pos)
            {
                case MotherPosition.LivingRoom:
                    // Seated cleanly on the carved Cambodian teak armchair in the living room
                    poseState = MotherPoseState.Sitting;
                    transform.SetPositionAndRotation(LivingRoomChairBase, LivingRoomChairRot);
                    break;
                case MotherPosition.Bedroom:
                    // Standing cleanly on the open bedroom floor on the Bride's LEFT side (clear of storage chest!)
                    poseState = MotherPoseState.Standing;
                    transform.SetPositionAndRotation(new Vector3(-5.10f, 23.70f, 24.48f),
                                                     Quaternion.Euler(0f, 138f, 0f));
                    break;
                case MotherPosition.Ceremony:
                    poseState = MotherPoseState.Standing;
                    SetWorldPosition(new Vector3(-2, SiteLayout.HillElevation + 0.1f, -1),
                                     Quaternion.Euler(0, 0, 0));
                    break;
                case MotherPosition.Reception:
                    poseState = MotherPoseState.Standing;
                    SetWorldPosition(new Vector3(-3, SiteLayout.HillElevation + 0.1f, 2),
                                     Quaternion.Euler(0, 160, 0));
                    break;
            }
        }

        void SetWorldPosition(Vector3 pos, Quaternion rot)
        {
            if (Physics.Raycast(pos + Vector3.up * 0.8f, Vector3.down, out var hit, 4f))
                pos = hit.point + Vector3.up * 0.01f;

            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
