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
        float attention, gesture, phaseOffset;

        void Start()
        {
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
            gesture = Mathf.Lerp(gesture, speaking ? narr.CurrentVoiceAmplitude : 0f, 1f - Mathf.Exp(-7f * dt));
            if (head)
            {
                Transform target = attention > 0.45f && !IsRunningSearch ? viewer : null;
                gaze.UpdatePose(transform, head, target);
                if (IsRunningSearch)
                    head.rotation = Quaternion.AngleAxis(Mathf.Sin(phase * 2.8f) * 28f, transform.up) * head.rotation;
                face?.UpdateFace(dt, phase, KhmerEmotion.Joyful, speaking,
                    target ? (Vector3?)target.position : null, 0f, 0f, 0f, false, 0f);
            }
            if (IsDancingRomvong)
            {
                // Graceful traditional Khmer Romvong circle-dance swaying arms
                float d = Time.time * 2.6f + transform.position.x * 0.4f;
                if (leftArm) leftArm.localRotation = Quaternion.Euler(-48f + Mathf.Sin(d) * 16f, Mathf.Cos(d) * 14f, 22f + Mathf.Sin(d * 0.5f) * 10f);
                if (rightArm) rightArm.localRotation = Quaternion.Euler(-52f - Mathf.Sin(d) * 16f, -Mathf.Cos(d) * 14f, -22f - Mathf.Sin(d * 0.5f) * 10f);
            }
            else if (IsRunningSearch)
            {
                // Running into forest holding a flashlight forward with right arm
                float r = Time.time * 9.5f + transform.position.x;
                if (leftArm) leftArm.localRotation = Quaternion.Euler(Mathf.Sin(r) * 32f, 0f, 8f);
                if (rightArm) rightArm.localRotation = Quaternion.Euler(-65f + Mathf.Sin(r * 0.5f) * 8f, Mathf.Sin(Time.time * 2.5f + transform.position.z) * 18f, -6f);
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
