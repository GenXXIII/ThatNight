using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class KhmerHumanAnimator
    {
        struct Plant
        {
            public bool active;
            public Vector3 position;
        }

        Plant leftPlant, rightPlant;
        float walkStride, runStride;

        void RunContact(ref Plant foot, int side, float phase)
        {
            // Short support phase, rolling off the toe into flight. Preserve the animated recovery.
            if (phase >= .39f || runStride < .1f) { foot.active = false; return; }
            float stride = runStride / Mathf.Max(.5f, transform.lossyScale.y);
            float roll = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.17f, .34f, phase));
            Vector3 target = transform.TransformPoint(.094f * side, AnkleHeight + .089f * roll,
                Mathf.Clamp((.128f - phase) * stride, -.39f, .28f));
            if (!foot.active || (foot.position - target).sqrMagnitude > .12f) foot.position = target;
            foot.active = true;
            float weight = Envelope(phase, 0f, .045f, .226f, .39f) * Mathf.InverseLerp(.18f, .90f, smoothedSpeed);
            PlaceFoot(side, Vector3.Lerp(foot.position, target, roll), 32f * roll, weight);
        }
        Quaternion leftSole, rightSole;
        bool hasSoles;

        // The toe vector alone leaves ankle roll unconstrained. Use the same bind poses
        // as the wedding shoes so a planted sole is level even on a rotated actor.
        void CacheSoles()
        {
            if (!lFoot || !rFoot) return;
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!skin.sharedMesh) continue;
                var bones = skin.bones;
                int l = System.Array.IndexOf(bones, lFoot);
                int r = System.Array.IndexOf(bones, rFoot);
                if (l < 0 || r < 0) continue;
                var bind = skin.sharedMesh.bindposes;
                if (l >= bind.Length || r >= bind.Length) continue;
                var toRoot = transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                leftSole = (toRoot * bind[l].inverse).rotation;
                rightSole = (toRoot * bind[r].inverse).rotation;
                hasSoles = true;
                break;
            }
        }

        internal float partnerPhase;

        void ApplyWalkContacts()
        {
            if (walkStride <= 0f) return;
            float phase = Mathf.Repeat(gaitPhase / (2f * Mathf.PI), 1f);
            Step(ref leftPlant, -1, phase);
            Step(ref rightPlant, 1, Mathf.Repeat(phase + .5f, 1f));
        }

        // Chapter 2's heel strike, supported stance and toe-off, on authored level floors.
        // A foot stays in world space during support, even when the hips rotate.
        void Step(ref Plant plant, int side, float phase)
        {
            float weight = Mathf.InverseLerp(.05f, .42f, smoothedSpeed);
            float stride = walkStride / Mathf.Max(.5f, transform.lossyScale.y);
            float reach = Mathf.Min(.247f, stride * .218f);
            float swing = Mathf.InverseLerp(.55f, 1f, phase);
            float travel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, .96f, phase));
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.39f, .58f, phase));
            float roll = rise * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.64f, .88f, phase)));
            float heel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.85f, .98f, phase))
                       + 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .09f, phase));
            float lift = Mathf.Sin(Mathf.PI * swing);
            float forward = Mathf.Lerp(reach - Mathf.Min(.54f, phase) * stride, reach + (1f - phase) * stride, travel);
            Vector3 target = transform.TransformPoint(side * (.093f + lift * .014f),
                AnkleHeight + roll * .058f + lift * .038f, forward);
            if (phase < .54f)
            {
                if (!plant.active || (plant.position - target).sqrMagnitude > .09f)
                    plant.position = target;
                plant.active = true;
                target = Vector3.Lerp(plant.position, target, rise);
            }
            else plant.active = false;
            PlaceFoot(side, target, 23f * roll - 9f * heel, weight);
        }

        float AnkleHeight => isMale ? .102f : .097f;

        void PlaceFoot(int side, Vector3 target, float pitch, float weight)
        {
            var hip = side < 0 ? lThigh : rThigh;
            var knee = side < 0 ? lCalf : rCalf;
            var ankle = side < 0 ? lFoot : rFoot;
            var toe = side < 0 ? lToe : rToe;
            if (!hip || !knee || !ankle || !toe || weight <= 0f) return;
            Quaternion flat = hasSoles ? transform.rotation * (side < 0 ? leftSole : rightSole)
                : Quaternion.FromToRotation(toe.position - ankle.position,
                    transform.TransformDirection(new Vector3(side * .14f, -.73f, 1f))) * ankle.rotation;
            Quaternion rotation = Quaternion.Slerp(ankle.rotation, Quaternion.AngleAxis(pitch, transform.right) * flat, weight);
            Vector3 pole = hip.position + transform.forward + transform.right * (side * .065f);
            SolveTwoBoneLegIK(hip, knee, ankle, target, pole, transform.up, weight);
            ankle.rotation = rotation;
        }

        void ApplyPartnerDance(float damp)
        {
            bool saravan = mode == KhmerAnimMode.SaravanDance;
            bool romvong = mode == KhmerAnimMode.RomvongDance;
            // A compact eight-count for the paired floor. Three steps and a suspended
            // fourth count on each side. Keep the feet in place during the holds.
            float beat = Mathf.Repeat(Time.time * 1.68f + partnerPhase * (4f / Mathf.PI)
                + .09f * Mathf.Sin(phaseOffset), 8f);
            float phrase = beat * Mathf.PI * .25f;
            float energy = personalEnergy * (romvong ? .78f : saravan ? .91f : 1f);
            float pulse = Mathf.Sin(beat * Mathf.PI * 2f - .68f);
            float transfer = Support(Mathf.Repeat(beat + .56f, 8f)) - Support(Mathf.Repeat(beat + 4.56f, 8f));
            float turn = Mathf.Sin(phrase - .54f);
            float bend = .040f + (romvong ? .009f : .016f) * pulse * energy;
            BlendPelvis(new Vector3(.060f * transfer * energy, -bend, .026f * Mathf.Sin(phrase * 2f)),
                1f, turn * 9f, -transfer * 3f, damp);
            BlendBone(spine, spineRest, 1.5f + pulse * .65f, -turn * 5f, transfer * 2f, damp);
            BlendBone(spine1, spine1Rest, 1f, -turn * 6f, transfer * 1.5f, damp);
            BlendBone(spine2, spine2Rest, 1f, -turn * 4f, -transfer, damp);
            BlendBone(neck, neckRest, -2f + pulse, turn * 4f, transfer * 2f, damp);
            ApplyHeadLook(-2f + pulse * 1.3f, turn * 7f, damp);

            // Neighbours start on different measures and keep a shared pulse.
            float arms = phrase + phaseOffset * .74f;
            DanceArm(true, arms, energy, saravan, romvong, damp);
            DanceArm(false, arms + Mathf.PI, energy, saravan, romvong, damp);
            DanceStep(-1, beat, energy, romvong, damp);
            DanceStep(1, Mathf.Repeat(beat + 4f, 8f), energy, romvong, damp);
        }

        static float Support(float beat)
        {
            return Envelope(beat, 0f, .60f, .76f, 1.57f)
                 - Envelope(beat, .88f, 1.58f, 1.77f, 2.58f)
                 + Envelope(beat, 1.93f, 2.65f, 3.58f, 4f);
        }

        void DanceStep(int side, float beat, float energy, bool romvong, float damp)
        {
            // L-R-L-hold, R-L-R-hold. Each foot moves only on its three swing counts.
            float Forward(float a) => Mathf.SmoothStep(0f, 1f, (beat - a) / .81f);
            float Lift(float a) => Mathf.Sin(Mathf.PI * Mathf.Clamp01((beat - a) / .81f));
            float a = Forward(0), b = Forward(2), c = Forward(5);
            float swing = Lift(0) + Lift(2) + Lift(5);
            float step = romvong ? .104f : .063f;
            float z = .028f + (step - .028f) * a - (step + .093f) * b + .121f * c;
            float x = .105f + (romvong ? .018f : .074f) * (a - b) - .012f * (b - c);
            Vector3 target = transform.TransformPoint(side * x, AnkleHeight + swing * .052f * energy, z);
            BlendBone(side < 0 ? lToe : rToe, side < 0 ? lToeRest : rToeRest, -6f * swing, 0, 0, damp);
            PlaceFoot(side, target, swing * 9f, damp >= .999f ? 1f : Mathf.SmoothStep(0f, 1f, modeBlendTimer));
        }

        void DanceArm(bool left, float phase, float energy, bool saravan, bool romvong, float damp)
        {
            float sign = left ? -1f : 1f;
            float lift = .5f + .5f * Mathf.Sin(phase);
            float sweep = Mathf.Cos(phase - .34f);
            float wrist = Mathf.Sin(phase - .72f);
            float span = (isMale ? 1.07f : .96f) * energy;
            BlendBone(left ? lClavicle : rClavicle, left ? lClavRest : rClavRest,
                -2f - lift * 4f, -sign * 3f, sign * (2f + lift * 5f), damp);
            if (!(left ? lUpperArm && lForearm && lHand : rUpperArm && rForearm && rHand)) return;
            // Low hand crosses the waist as the high hand opens at shoulder level.
            float height = Mathf.Lerp(-.21f, saravan ? .22f : romvong ? .14f : .085f, lift);
            float width = Mathf.Lerp(.065f, .248f, lift) + sweep * .078f * span;
            float z = .298f + .069f * span * Mathf.Sin(phase * 2f - .58f);
            Vector3 target = spine2.position + transform.TransformVector(new Vector3(sign * width, height, z));
            Vector3 fingers = new Vector3(-sign * (.85f - .60f * lift), .26f + lift, .5f - wrist * .26f);
            Vector3 palm = new Vector3(-sign * (.5f + .49f * sweep), -.22f + .62f * wrist, .85f);
            Reach(left, target, transform.TransformDirection(palm), transform.TransformDirection(fingers), damp);
            float curl = (romvong || saravan ? -5f : 4f) - wrist * 5f;
            BlendArticulatedFingers(left, curl, curl + 10f + 3f * sweep, 2.6f + wrist, damp);
        }
    }
}
