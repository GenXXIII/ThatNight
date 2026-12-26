using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class KhmerHumanAnimator
    {
        float gesture, gestureSide;
        int gestureTurn = -1;

        static float Envelope(float time, float start, float peak, float release, float end)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, time))
                 * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release, end, time));
        }

        // Solve from the final rib cage. Explicit grips and shared world targets take priority afterwards.
        void ApplyPerformance(float t, float damp)
        {
            if (!head || !neck || !spine2 || !lHand || !rHand || !lForearm || !rForearm || !lUpperArm || !rUpperArm) return;
            float blend = damp >= .999f ? 1f : Mathf.SmoothStep(0f, 1f, modeBlendTimer);
            Vector3 f = transform.forward, u = transform.up, r = transform.right;
            float scale = transform.lossyScale.y;
            Vector3 chest = spine2.position;
            switch (mode)
            {
                case KhmerAnimMode.SeatedConverse:
                case KhmerAnimMode.StandingConverse:
                    PerformDialogue(t, blend, damp);
                    break;
                case KhmerAnimMode.BedShockWake:
                    // Use the shoulder line and the chest, not the actor root, as she sits up.
                    Vector3 right = (rUpperArm.position - lUpperArm.position).normalized;
                    Vector3 up = (neck.position - chest).normalized;
                    Vector3 outwards = Vector3.Cross(right, up).normalized;
                    Vector3 wrist = chest + scale * (right * .086f + outwards * .204f + up * .006f);
                    Vector3 elbow = rUpperArm.position + scale * (right * .23f - up * .30f + outwards * .13f);
                    SolveTwoBoneArmIK(rUpperArm, rForearm, rHand, wrist, elbow, -outwards,
                        -right * .82f + up * .53f - outwards * .12f, 1f);
                    break;
                case KhmerAnimMode.HoldNokiaPhone:
                    // -X is the finger axis. The handset sits between the cheek and palm.
                    Vector3 across = Quaternion.AngleAxis(curHeadYawDeg, u) * r;
                    Vector3 front = Vector3.Cross(across, u);
                    Vector3 ear = head.position + (across * .137f + front * .056f - u * .016f) * scale;
                    Vector3 low = chest + (f * .315f + r * .105f - u * .078f) * scale;
                    Vector3 direction = Vector3.Slerp(u * .86f + f * .33f, u * .68f - front * .74f, phoneRaised).normalized;
                    Vector3 contact = Vector3.Lerp(low, ear, phoneRaised) + f * (.11f * Mathf.Sin(phoneRaised * Mathf.PI));
                    Reach(false, contact - direction * (.081f * scale), Vector3.Slerp(-f, -across, phoneRaised), direction, 1f);
                    break;
                case KhmerAnimMode.MirrorAdjustSbai:
                    if (dressShoulder.HasValue)
                    {
                        float stroke = Envelope(actionAge, .2f, 1.8f, 2.2f, 3.1f);
                        Vector3 cloth = dressShoulder.Value;
                        Reach(false, cloth + u * (.05f - .06f * stroke) - f * .082f, -u, f - u * .24f, blend);
                        Reach(true, cloth - r * .10f + u * .042f - f * .065f, -u, f + r * .18f, blend);
                    }
                    break;
                case KhmerAnimMode.BrideMirrorTouchUp:
                    float dab = Envelope(Mathf.Repeat(actionAge, 4.6f), .08f, .64f, 1.75f, 2.42f);
                    Vector3 side = -head.forward;
                    Vector3 cheek = head.position + (side * .125f + head.up * .079f - u * .054f) * scale;
                    Reach(false, Vector3.Lerp(transform.TransformPoint(.18f, .805f, .28f),
                        cheek - u * (.058f + .009f * Mathf.Sin(t * 5f)), dab),
                        Vector3.Slerp(-u, -side, dab), Vector3.Slerp(f, u - side * .32f, dab), blend);
                    break;
                case KhmerAnimMode.SeatedLaugh:
                    float laugh = LaughBurst();
                    Reach(true, transform.TransformPoint(-.128f, .773f + .046f * laugh, .252f), -u, f + r * .28f, blend);
                    Vector3 lap = transform.TransformPoint(.126f, .782f, .245f);
                    Vector3 coverMouth = head.position + scale * (r * .068f + f * .166f - u * .076f);
                    Reach(false, Vector3.Lerp(lap, isMale ? chest + f * .24f + r * .085f : coverMouth, laugh),
                        Vector3.Slerp(-u, -f, laugh), Vector3.Slerp(f, u * .8f - r * .72f, laugh), blend);
                    break;
                case KhmerAnimMode.SeatedDining:
                    // A bite, a pause to chew, then a return to the place setting.
                    float bite = Envelope(Mathf.Repeat(t * personalCadence, 7.6f), .48f, 1.42f, 1.76f, 2.68f);
                    Vector3 table = transform.TransformPoint(.14f, .806f, .397f);
                    Vector3 lips = head.position + (r * .072f + f * .158f - u * .041f) * scale;
                    Reach(false, Vector3.Lerp(table, lips, bite) + f * (.044f * Mathf.Sin(bite * Mathf.PI)),
                        Vector3.Slerp(-u, -r, bite), Vector3.Slerp(f, -r - f * .64f + u * .40f, bite), blend);
                    Reach(true, transform.TransformPoint(-.16f, .797f, .338f), -u, f + r * .28f, blend);
                    break;
                case KhmerAnimMode.ShockedGasp:
                    float startle = Envelope(actionAge, 0f, .19f, .41f, 1.2f);
                    bool cover = Mathf.Sin(phaseOffset * 3.2f) > -.18f;
                    Vector3 mouth = head.position + (r * .052f + f * .148f - u * .063f) * scale;
                    Vector3 heart = chest + (r * .07f + f * .166f) * scale;
                    Reach(false, cover ? Vector3.Lerp(heart, mouth, .72f + .28f * startle) : heart,
                        -f, u * .78f - r * .54f, blend);
                    Reach(true, chest + (-r * (.22f + .08f * startle) - u * .16f + f * (.21f + .10f * startle)) * scale,
                        r - u * .4f, f - u * .34f, blend);
                    break;
            }
        }

        void PerformDialogue(float t, float blend, float damp)
        {
            var n = ChapterOneNarrative.Instance;
            bool speaking = n && IsCurrentlySpeaking();
            bool seated = mode == KhmerAnimMode.SeatedConverse;
            int turn = speaking ? n.Performance.Turn : Mathf.FloorToInt((Time.time + tableOffset) / 8f);
            float elapsed = speaking ? n.Performance.Elapsed : Mathf.Repeat(Time.time + tableOffset, 8f);
            if (gestureTurn != turn && (speaking || tableTalk > .05f))
            {
                gestureTurn = turn;
                gestureSide = Mathf.Sin(turn * 2.41f + phaseOffset) > .35f ? -1f : 1f;
            }
            float phrase = Envelope(elapsed, .1f, .56f, 1.12f, 1.78f)
                         + .73f * Envelope(elapsed, 2.12f, 2.52f, 3.15f, 3.86f)
                         + .60f * Envelope(elapsed, 4.52f, 5f, 5.8f, 6.48f);
            float intent = speaking ? .65f + Mathf.Clamp01(speechAccent * 4f) * .35f : tableTalk * .75f;
            gesture = Mathf.Lerp(gesture, phrase * intent, damp * .68f);
            GestureHand(-1, seated, blend, t);
            GestureHand(1, seated, blend, t);
        }

        void GestureHand(int side, bool seated, float blend, float t)
        {
            bool left = side < 0;
            float lift = gesture * (side == gestureSide ? 1f : .23f);
            Vector3 rest = seated
                ? new Vector3(side * .116f, isMale ? .804f : .764f, .224f)
                : new Vector3(side * .217f, isMale ? .94f : .90f, .104f);
            Vector3 raised = new Vector3(side * (.163f + .042f * Mathf.Sin(t * 2.1f)),
                (seated ? 1.01f : 1.28f) + speechAccent * .17f, .39f);
            Vector3 pos = Vector3.Lerp(rest, raised, lift);
            pos.z += .046f * Mathf.Sin(Mathf.PI * lift);
            Vector3 palm = new Vector3(-side * .72f, (seated ? -.9f : -.2f) + 1.7f * lift, .14f);
            Vector3 fingers = new Vector3(-side * .23f, (seated ? -.16f : -1.15f) + (seated ? .58f : 1.6f) * lift, seated ? 1f : .38f + lift);
            Reach(left, transform.TransformPoint(pos), transform.TransformDirection(palm), transform.TransformDirection(fingers), blend);
            BlendArticulatedFingers(left, 14f - lift * 12f, 24f - lift * 14f, 1.4f + 2f * lift, blend);
        }

        void Reach(bool left, Vector3 wrist, Vector3 normal, Vector3 fingers, float weight)
        {
            Transform upper = left ? lUpperArm : rUpperArm;
            Vector3 pole = upper.position - transform.up * .32f + transform.right * (left ? -.15f : .15f) - transform.forward * .085f;
            if (mode == KhmerAnimMode.HoldNokiaPhone && !left)
                pole = upper.position - transform.up * .40f + transform.right * .075f + transform.forward * .19f;
            SolveTwoBoneArmIK(upper, left ? lForearm : rForearm, left ? lHand : rHand, wrist, pole, normal, fingers, weight);
        }
    }
}
