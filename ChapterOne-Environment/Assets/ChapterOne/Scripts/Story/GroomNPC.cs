// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// GroomNPC.cs — The Groom (Bride's Husband)
//
// Head-tracking NPC. Moves between ceremony, reception, and bedroom.
// ============================================================================

using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum GroomPosition
    {
        Ceremony,    // Scene 06: at the wedding ceremony
        Reception,   // Scene 07: at the evening reception
        Bedroom,     // Scene 08: retires with bride
    }

    [ExecuteAlways]
    public sealed class GroomNPC : WorldInteractable
    {
        [Header("Character")]
        public Transform head;
        public GroomPosition currentPosition = GroomPosition.Ceremony;

        Transform playerCam;
        readonly NpcLookPose lookPose = new NpcLookPose();
        readonly KhmerFaceSyncRig faceRig = new KhmerFaceSyncRig();

        public override float Reach => 1.35f;
        public override string Prompt => "Talk to Groom";

        [Header("Bones & Posing")]
        public Transform lUpperArm;
        public Transform rUpperArm;
        public Transform lForearm;
        public Transform rForearm;
        public Transform lThigh;
        public Transform rThigh;
        public Transform lCalf;
        public Transform rCalf;

        public bool IsDancingRomvong { get; set; }
        public bool IsScreamingCall { get; set; }
        public bool IsRunningChase { get; set; }

        bool bonesSearched;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest;
        bool legRestsCaptured;

        void Start()
        {
            var cam = Camera.main;
            if (cam) playerCam = cam.transform;
            CacheBones();
            if (Application.isPlaying)
                KhmerCharacterStyler.ApplyStyle(gameObject, KhmerCharacterStyle.RoyalGroom);
        }

        void CacheBones()
        {
            if (bonesSearched) return;
            bonesSearched = true;
            if (!head) head = FindBone(transform, "Bip01 Head");
            if (!lUpperArm) lUpperArm = FindBone(transform, "Bip01 L UpperArm");
            if (!rUpperArm) rUpperArm = FindBone(transform, "Bip01 R UpperArm");
            if (!lForearm) lForearm = FindBone(transform, "Bip01 L Forearm");
            if (!rForearm) rForearm = FindBone(transform, "Bip01 R Forearm");
            if (!lThigh) lThigh = FindBone(transform, "Bip01 L Thigh");
            if (!rThigh) rThigh = FindBone(transform, "Bip01 R Thigh");
            if (!lCalf) lCalf = FindBone(transform, "Bip01 L Calf");
            if (!rCalf) rCalf = FindBone(transform, "Bip01 R Calf");
            if (!legRestsCaptured)
            {
                if (lThigh) lThighRest = lThigh.localRotation;
                if (rThigh) rThighRest = rThigh.localRotation;
                if (lCalf) lCalfRest = lCalf.localRotation;
                if (rCalf) rCalfRest = rCalf.localRotation;
                legRestsCaptured = true;
            }
            faceRig.CacheBones(transform, 4.3f);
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

        void LateUpdate()
        {
            if (!bonesSearched) CacheBones();

            float dt = Application.isPlaying ? Mathf.Min(Time.deltaTime, 0.05f) : 0.05f;
            float damp = Application.isPlaying ? (1f - Mathf.Exp(-10f * dt)) : 1f;
            float t = Application.isPlaying ? Time.time : 0f;

            if (IsRunningChase && Application.isPlaying)
            {
                // Frantic desperate sprint chasing the Bride toward the dark forest!
                float stride = Mathf.Sin(t * 11.5f);
                float cosS = Mathf.Cos(t * 11.5f);
                SlerpEuler(lUpperArm, new Vector3(12f + stride * 36f, 277.5f, 345f), damp);
                SlerpEuler(rUpperArm, new Vector3(348f - stride * 36f, 82.5f, 345f), damp);
                SlerpEuler(lForearm,  new Vector3(1f, 345f, 48f), damp);
                SlerpEuler(rForearm,  new Vector3(359f, 15f, 48f), damp);
                if (lThigh) lThigh.localRotation = Quaternion.Slerp(lThigh.localRotation, lThighRest * Quaternion.Euler(0f, 0f, stride * 38f), damp);
                if (rThigh) rThigh.localRotation = Quaternion.Slerp(rThigh.localRotation, rThighRest * Quaternion.Euler(0f, 0f, -stride * 38f), damp);
                if (lCalf)  lCalf.localRotation  = Quaternion.Slerp(lCalf.localRotation,  lCalfRest * Quaternion.Euler(0f, 0f, -Mathf.Clamp01(-cosS) * 52f), damp);
                if (rCalf)  rCalf.localRotation  = Quaternion.Slerp(rCalf.localRotation,  rCalfRest * Quaternion.Euler(0f, 0f, -Mathf.Clamp01(cosS) * 52f), damp);
                faceRig.UpdateFace(dt, t, KhmerEmotion.Worried, DialogueSpeaker.Groom, null, forceShoutWeight: 0.45f);
                return;
            }
            if (IsScreamingCall && Application.isPlaying)
            {
                // Reaching arm forward desperately calling out "BOPHA!! STOP!!"
                float shake = Mathf.Sin(t * 18f) * 3.5f;
                SlerpEuler(lUpperArm, new Vector3(45f + shake, 270f, 325f), damp);
                SlerpEuler(rUpperArm, new Vector3(315f - shake, 90f, 305f), damp);
                SlerpEuler(lForearm,  new Vector3(1f, 352f, 18f), damp);
                SlerpEuler(rForearm,  new Vector3(359f, 8f, 12f), damp);
                ResetLegs(damp);
                faceRig.UpdateFace(dt, t, KhmerEmotion.Worried, DialogueSpeaker.Groom, null, forceShoutWeight: 1.0f);
                return;
            }
            if (IsDancingRomvong && Application.isPlaying)
            {
                // Graceful Khmer Romvong swaying dance arms & gentle rhythmic knee sway
                float d = t * 2.6f;
                SlerpEuler(lUpperArm, new Vector3(36f + Mathf.Sin(d) * 14f, 265f + Mathf.Cos(d) * 12f, 320f), damp);
                SlerpEuler(rUpperArm, new Vector3(324f - Mathf.Sin(d) * 14f, 95f - Mathf.Cos(d) * 12f, 320f), damp);
                SlerpEuler(lForearm,  new Vector3(4f, 340f, 32f + Mathf.Sin(d) * 10f), damp);
                SlerpEuler(rForearm,  new Vector3(356f, 20f, 32f - Mathf.Sin(d) * 10f), damp);
                ResetLegs(damp);
            }
            else
            {
                // Natural arm resting pose down beside hips with gentle breathing
                float breath = Application.isPlaying ? Mathf.Sin(t * 1.6f + 1f) * 1.2f : 0f;
                SlerpEuler(lUpperArm, new Vector3(5.35f + breath, 277.5f, 354.74f), damp);
                SlerpEuler(rUpperArm, new Vector3(354.65f - breath, 82.5f, 354.74f), damp);
                SlerpEuler(lForearm,  new Vector3(1.08f, 352.0f, 5.5f), damp);
                SlerpEuler(rForearm,  new Vector3(358.92f, 8.0f, 5.5f), damp);
                ResetLegs(damp);
            }

            if (!Application.isPlaying) return;
            if (!playerCam) { var cam = Camera.main; if (cam) playerCam = cam.transform; }
            if (head && playerCam)
                lookPose.UpdatePose(transform, head, playerCam);

            // Living 22-bone facial animation: natural downward blinks, warm eye gaze, & automatic lip-sync!
            faceRig.UpdateFace(dt, t, KhmerEmotion.Joyful, DialogueSpeaker.Groom, playerCam ? (Vector3?)playerCam.position : null);
        }

        static void SlerpEuler(Transform bone, Vector3 euler, float damp)
        {
            if (!bone) return;
            Quaternion target = Quaternion.Euler(euler);
            bone.localRotation = damp >= 0.999f ? target : Quaternion.Slerp(bone.localRotation, target, damp);
        }

        void ResetLegs(float damp)
        {
            if (!legRestsCaptured) return;
            if (lThigh) lThigh.localRotation = Quaternion.Slerp(lThigh.localRotation, lThighRest, damp);
            if (rThigh) rThigh.localRotation = Quaternion.Slerp(rThigh.localRotation, rThighRest, damp);
            if (lCalf)  lCalf.localRotation  = Quaternion.Slerp(lCalf.localRotation,  lCalfRest,  damp);
            if (rCalf)  rCalf.localRotation  = Quaternion.Slerp(rCalf.localRotation,  rCalfRest,  damp);
        }

        public override void Use(PlayerInteraction player)
        {
            var director = ChapterOneDirector.Instance;
            if (!director) return;

            switch (director.currentScene)
            {
                case GameScene.Scene06_Ceremony:
                    director.OnCeremonyInteraction();
                    break;
                case GameScene.Scene07_Reception:
                    director.OnReceptionInteraction();
                    break;
            }
        }

        public void MoveToPosition(GroomPosition pos)
        {
            currentPosition = pos;
            switch (pos)
            {
                case GroomPosition.Ceremony:
                    SetWorldPosition(new Vector3(0.5f, SiteLayout.HillElevation + 0.1f, -1.5f),
                                     Quaternion.Euler(0, 180, 0));
                    break;
                case GroomPosition.Reception:
                    SetWorldPosition(new Vector3(2, SiteLayout.HillElevation + 0.1f, 1),
                                     Quaternion.Euler(0, 200, 0));
                    break;
                case GroomPosition.Bedroom:
                    Vector3 bedPos = SiteLayout.HousePoint(new Vector3(-2.5f, 2.5f, 4.5f));
                    SetWorldPosition(bedPos, SiteLayout.HouseRotation * Quaternion.Euler(0, 160, 0));
                    break;
            }
        }

        void SetWorldPosition(Vector3 pos, Quaternion rot)
        {
            if (Physics.Raycast(pos + Vector3.up * 0.8f, Vector3.down, out var hit, 4f))
                pos = hit.point + Vector3.up * 0.02f;

            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
