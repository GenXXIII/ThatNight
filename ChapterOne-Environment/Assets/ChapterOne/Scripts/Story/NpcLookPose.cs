using UnityEngine;

namespace ThatNight.ChapterOne
{
    // Rotates the NPC's head cleanly around the character's true world vertical UP axis (yaw)
    // and gently pitches toward the player's eyes — works accurately on Biped (Bip01 Head) rigs
    // without tilting or twisting the neck sideways.
    public sealed class NpcLookPose
    {
        Transform bone;
        Quaternion restLocal;
        float currentYaw;
        float currentPitch;

        public void UpdatePose(Transform root, Transform head, Transform target)
        {
            if (!root || !head || !head.parent) return;
            if (bone != head)
            {
                bone = head;
                restLocal = head.localRotation;
                currentYaw = 0f;
                currentPitch = 0f;
            }

            float targetYaw = 0f;
            float targetPitch = 0f;

            if (target)
            {
                Vector3 toTarget = target.position - head.position;
                float sqrDist = toTarget.sqrMagnitude;
                if (sqrDist > 0.04f && sqrDist < 42f) // Within ~6.5m
                {
                    Vector3 horiz = new Vector3(toTarget.x, 0f, toTarget.z);
                    if (horiz.sqrMagnitude > 0.01f)
                    {
                        Vector3 localHoriz = root.InverseTransformDirection(horiz.normalized);
                        // Track player across front & side glance cone so she looks cleanly at player
                        // both when seated in the living room and when standing beside the player
                        if (localHoriz.z > -0.25f)
                        {
                            float rawYaw = Mathf.Atan2(localHoriz.x, Mathf.Max(0.05f, localHoriz.z)) * Mathf.Rad2Deg;
                            targetYaw = Mathf.Clamp(rawYaw, -52f, 52f);

                            // Gentle natural eye-level pitch (positive = tilt down toward seated player, negative = glance slightly up)
                            float horizDist = horiz.magnitude;
                            float rawPitch = -Mathf.Atan2(toTarget.y, Mathf.Max(0.25f, horizDist)) * Mathf.Rad2Deg;
                            targetPitch = Mathf.Clamp(rawPitch, -16f, 22f);
                        }
                    }
                }
            }

            float smooth = 1f - Mathf.Exp(-5.5f * Time.deltaTime);
            currentYaw = Mathf.Lerp(currentYaw, targetYaw, smooth);
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, smooth);

            // Apply pure horizontal yaw around root.up first, then gentle pitch around the turned right axis —
            // ZERO sideways roll / crooked neck bend!
            Quaternion yawWorld = Quaternion.AngleAxis(currentYaw, root.up);
            Vector3 turnedRight = yawWorld * root.right;
            Quaternion pitchWorld = Quaternion.AngleAxis(currentPitch, turnedRight);
            Quaternion worldDelta = pitchWorld * yawWorld;

            Quaternion parentRot = head.parent.rotation;
            Quaternion localDelta = Quaternion.Inverse(parentRot) * worldDelta * parentRot;
            head.localRotation = localDelta * restLocal;
        }
    }
}
