using UnityEngine;
namespace ThatNight.ChapterOne
{
    public sealed class WeddingGuest : WorldInteractable
    {
        public string role;
        [TextArea]public string greeting, weddingAnswer, helpAnswer;
        public Transform head,leftArm,rightArm;
        public bool IsDancingRomvong { get; set; }
        public bool IsRunningSearch { get; set; }
        public override string Prompt=>"Talk to "+displayName+" · "+role;
        public override void Use(PlayerInteraction player)=>player.Talk(this);
        readonly NpcLookPose gaze = new();
        KhmerFaceSyncRig face;
        Transform viewer;
        Quaternion leftRest, rightRest;
        float attention, gesture, phaseOffset, distancePhase;
        Vector3 lastPosition;

        void Start()
        {
            lastPosition = transform.position;
            phaseOffset = Mathf.Repeat(transform.position.x * 3.4f + transform.position.z, 6.28f);
            if (leftArm) leftRest = leftArm.localRotation;
            if (rightArm) rightRest = rightArm.localRotation;
            if (head && head.name == "Bip01 Head")
            {
                face = new KhmerFaceSyncRig();
                face.CacheBones(transform, phaseOffset);
            }
        }

        void LateUpdate()
        {
            float phase = Time.time + phaseOffset;
            float travel = Vector3.Distance(lastPosition, transform.position);
            if (travel < 1.25f) distancePhase += travel * Mathf.PI;
            lastPosition = transform.position;
            float dt = Time.deltaTime;
            var narr = ChapterOneNarrative.Instance;
            bool speaking = narr && narr.IsCurrentSpeaker(DialogueSpeaker.Guest, displayName);
            if (!viewer || !viewer.gameObject.activeInHierarchy)
            {
                var cam = Camera.main;
                viewer = cam ? cam.transform : null;
            }
            bool engage = false;
            if (head && viewer && !IsRunningSearch && !IsDancingRomvong)
            {
                Vector3 toViewer = viewer.position - head.position;
                float range = attention > 0.45f ? 3.7f : 3.1f;
                engage = speaking || (toViewer.sqrMagnitude < range * range &&
                    Vector3.Dot(transform.forward, toViewer.normalized) > 0.32f &&
                    Mathf.Sin(phase * 0.95f) > -0.40f);
            }
            attention = Mathf.MoveTowards(attention, engage ? 1f : 0f, dt * 4f);
            float emphasis = 0f;
            if (speaking)
            {
                float elapsed = Mathf.Repeat(narr.Performance.Elapsed, 2.83f);
                emphasis = Mathf.SmoothStep(0, 1, elapsed / .46f) *
                    Mathf.SmoothStep(1, 0, (elapsed - 1.15f) / .62f) * (.56f + narr.Performance.Accent);
            }
            gesture = Mathf.Lerp(gesture, emphasis, 1f - Mathf.Exp(-7f * dt));
            if (head)
            {
                Transform target = attention > 0.45f && !IsRunningSearch ? viewer : null;
                gaze.UpdatePose(transform, head, target);
                if (IsRunningSearch)
                    head.rotation = Quaternion.AngleAxis(Mathf.Sin(phase * 2.8f) * 28f, transform.up) * head.rotation;
                face?.UpdateFace(dt, phase, IsRunningSearch ? KhmerEmotion.Worried : KhmerEmotion.Joyful, speaking,
                    target ? (Vector3?)target.position : null, 0f, 0f, 0f, false, 0f);
            }
            float follow = 1f - Mathf.Exp(-10f * dt);
            if (IsDancingRomvong)
            {
                float d = Time.time * 1.68f * Mathf.PI / 4f + phaseOffset;
                float lift = Mathf.Sin(d);
                float open = Mathf.Cos(d - .50f);
                if (leftArm) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation,
                    leftRest * Quaternion.Euler(-45f - lift * 19f, open * 11f, 16f + lift * 8f), follow);
                if (rightArm) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation,
                    rightRest * Quaternion.Euler(-45f + lift * 19f, open * 11f, -16f + lift * 8f), follow);
            }
            else if (IsRunningSearch)
            {
                if (leftArm) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation,
                    leftRest * Quaternion.Euler(Mathf.Sin(distancePhase) * 32f, 0f, 8f), follow);
                if (rightArm) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation,
                    rightRest * Quaternion.Euler(-65f + Mathf.Sin(distancePhase * 2f) * 4f, Mathf.Sin(phase * 1.55f) * 16f, -6f), follow);
            }
            else
            {
                float blend = 1f - Mathf.Exp(-7f * dt);
                float breath = Mathf.Sin(phase * 1.5f) * 1.6f;
                if (leftArm) leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation,
                    leftRest * Quaternion.Euler(breath - gesture * 10f, 0f, 4f + gesture * 3f), blend);
                if (rightArm) rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation,
                    rightRest * Quaternion.Euler(breath - gesture * 27f, 0f, -4f - gesture * 7f), blend);
            }
        }
    }
}
