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

            float t = Application.isPlaying ? Time.time : 0f;
            if (IsRunningChase && Application.isPlaying)
            {
                // Frantic desperate sprint chasing the Bride toward the dark forest!
                float stride = Mathf.Sin(t * 11.5f);
                float cosS = Mathf.Cos(t * 11.5f);
                if (lUpperArm) lUpperArm.localEulerAngles = new Vector3(12f + stride * 36f, 277.5f, 345f);
                if (rUpperArm) rUpperArm.localEulerAngles = new Vector3(348f - stride * 36f, 82.5f, 345f);
                if (lForearm) lForearm.localEulerAngles = new Vector3(1f, 345f, 48f);
                if (rForearm) rForearm.localEulerAngles = new Vector3(359f, 15f, 48f);
                if (lThigh) lThigh.localRotation = lThighRest * Quaternion.Euler(0f, 0f, stride * 38f);
                if (rThigh) rThigh.localRotation = rThighRest * Quaternion.Euler(0f, 0f, -stride * 38f);
                if (lCalf) lCalf.localRotation = lCalfRest * Quaternion.Euler(0f, 0f, -Mathf.Clamp01(-cosS) * 52f);
                if (rCalf) rCalf.localRotation = rCalfRest * Quaternion.Euler(0f, 0f, -Mathf.Clamp01(cosS) * 52f);
                return;
            }
            if (IsScreamingCall && Application.isPlaying)
            {
                // Reaching arm forward desperately calling out "BOPHA!! STOP!!"
                float shake = Mathf.Sin(t * 18f) * 3.5f;
                if (lUpperArm) lUpperArm.localEulerAngles = new Vector3(45f + shake, 270f, 325f);
                if (rUpperArm) rUpperArm.localEulerAngles = new Vector3(315f - shake, 90f, 305f);
                if (lForearm) lForearm.localEulerAngles = new Vector3(1f, 352f, 18f);
                if (rForearm) rForearm.localEulerAngles = new Vector3(359f, 8f, 12f);
                ResetLegs();
                return;
            }
            if (IsDancingRomvong && Application.isPlaying)
            {
                // Graceful Khmer Romvong swaying dance arms & gentle rhythmic knee sway
                float d = t * 2.6f;
                if (lUpperArm) lUpperArm.localEulerAngles = new Vector3(36f + Mathf.Sin(d) * 14f, 265f + Mathf.Cos(d) * 12f, 320f);
                if (rUpperArm) rUpperArm.localEulerAngles = new Vector3(324f - Mathf.Sin(d) * 14f, 95f - Mathf.Cos(d) * 12f, 320f);
                if (lForearm) lForearm.localEulerAngles = new Vector3(4f, 340f, 32f + Mathf.Sin(d) * 10f);
                if (rForearm) rForearm.localEulerAngles = new Vector3(356f, 20f, 32f - Mathf.Sin(d) * 10f);
                ResetLegs();
            }
            else
            {
                // Natural arm resting pose down beside hips
                float breath = Application.isPlaying ? Mathf.Sin(t * 1.6f + 1f) * 1.1f : 0f;
                if (lUpperArm) lUpperArm.localEulerAngles = new Vector3(5.35f + breath, 277.5f, 354.74f);
                if (rUpperArm) rUpperArm.localEulerAngles = new Vector3(354.65f - breath, 82.5f, 354.74f);
                if (lForearm) lForearm.localEulerAngles = new Vector3(1.08f, 352.0f, 2.98f);
                if (rForearm) rForearm.localEulerAngles = new Vector3(358.92f, 8.0f, 2.98f);
                ResetLegs();
            }

            if (!Application.isPlaying) return;
            if (!playerCam) { var cam = Camera.main; if (cam) playerCam = cam.transform; }
            if (!head || !playerCam) return;

            lookPose.UpdatePose(transform, head, playerCam);
        }

        void ResetLegs()
        {
            if (!legRestsCaptured) return;
            if (lThigh) lThigh.localRotation = lThighRest;
            if (rThigh) rThigh.localRotation = rThighRest;
            if (lCalf) lCalf.localRotation = lCalfRest;
            if (rCalf) rCalf.localRotation = rCalfRest;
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
