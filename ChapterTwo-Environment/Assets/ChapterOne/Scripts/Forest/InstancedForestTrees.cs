using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Ultra-lightweight GPU-instanced renderer for normal forest trees.
    /// Reuses ONE shared realistic tree mesh across hundreds/thousands of trees
    /// (varying only scale and Y-rotation) with fast distance + frustum culling
    /// and nearby-only shadows so Intel UHD runs smoothly in both Edit and Play Mode.
    /// </summary>
    [ExecuteAlways]
    public sealed class InstancedForestTrees : MonoBehaviour
    {
        // Runtime zone controls for locked 60 FPS across Chapter 1 & Chapter 2!
        public static float GlobalMaxDrawDistance = 580f;
        public static float GlobalShadowDistance = 58f;

        public Mesh treeMesh;
        public Material barkMaterial;
        public Material leafMaterial;

        [Tooltip("World-space root positions for every tree in this spatial cell.")]
        public Vector3[] positions;

        [Tooltip("x = yaw degrees, y = XZ scale, z = Y scale.")]
        public Vector3[] rotScale;

        public Vector3 cellCenter;
        public float cellRadius = 240f;
        public float playDrawDistance = 580f;
        public float editDrawDistance = 750f;
        public float shadowDrawDistance = 58f;

        Matrix4x4[] matrices;
        readonly Matrix4x4[] shadowBatch = new Matrix4x4[1023];
        readonly Matrix4x4[] farBatch = new Matrix4x4[1023];
        bool supportsInstancing;

        void OnEnable()
        {
            supportsInstancing = SystemInfo.supportsInstancing;
            matrices = null;
            Camera.onPreCull += RenderCell;
        }

        void OnDisable() => Camera.onPreCull -= RenderCell;
        void OnValidate() => matrices = null;

        void RenderCell(Camera cam)
        {
            if (!cam || !treeMesh || !barkMaterial || !leafMaterial) return;
            if (positions == null || rotScale == null || positions.Length == 0 || positions.Length != rotScale.Length) return;
            if ((cam.cullingMask & (1 << gameObject.layer)) == 0) return;

            float maxDist = Application.isPlaying
                ? Mathf.Min(playDrawDistance, Mathf.Min(GlobalMaxDrawDistance, cam.farClipPlane + 45f))
                : editDrawDistance;
            Vector3 camPos = cam.transform.position;
            float cdx = camPos.x - cellCenter.x;
            float cdz = camPos.z - cellCenter.z;
            float cellCull = maxDist + cellRadius;
            if (cdx * cdx + cdz * cdz > cellCull * cellCull) return;

            int len = positions.Length;
            if (matrices == null || matrices.Length != len)
            {
                matrices = new Matrix4x4[len];
                for (int i = 0; i < len; i++)
                {
                    Vector3 rs = rotScale[i];
                    matrices[i] = Matrix4x4.TRS(positions[i], Quaternion.Euler(0f, rs.x, 0f), new Vector3(rs.y, rs.z, rs.y));
                }
            }

            Vector3 camFwd = cam.transform.forward;
            float maxDistSq = maxDist * maxDist;
            float effShadowDist = Application.isPlaying ? Mathf.Min(shadowDrawDistance, GlobalShadowDistance) : shadowDrawDistance;
            float shadowDistSq = effShadowDist > 0.5f ? effShadowDist * effShadowDist : -1f;
            int layer = gameObject.layer;

            int nearCount = 0;
            int farCount = 0;

            for (int i = 0; i < len; i++)
            {
                Vector3 p = positions[i];
                float px = p.x - camPos.x;
                float py = (p.y + 28f) - camPos.y;
                float pz = p.z - camPos.z;
                float dSq = px * px + pz * pz;
                if (dSq > maxDistSq) continue;

                // Fast view-cone cull for trees more than 45m away (culls offscreen behind-camera trees!)
                if (dSq > 2025f)
                {
                    float dot = px * camFwd.x + py * camFwd.y + pz * camFwd.z;
                    if (dot < -42f) continue;
                }

                if (shadowDistSq > 0f && dSq <= shadowDistSq)
                {
                    shadowBatch[nearCount++] = matrices[i];
                    if (nearCount == 1023) { Flush(cam, shadowBatch, nearCount, layer, true); nearCount = 0; }
                }
                else
                {
                    farBatch[farCount++] = matrices[i];
                    if (farCount == 1023) { Flush(cam, farBatch, farCount, layer, false); farCount = 0; }
                }
            }

            if (nearCount > 0) Flush(cam, shadowBatch, nearCount, layer, true);
            if (farCount > 0) Flush(cam, farBatch, farCount, layer, false);
        }

        void Flush(Camera cam, Matrix4x4[] batch, int count, int layer, bool castShadows)
        {
            ShadowCastingMode barkShadow = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (supportsInstancing)
            {
                Graphics.DrawMeshInstanced(treeMesh, 0, barkMaterial, batch, count, null, barkShadow, true, layer, cam, LightProbeUsage.Off);
                Graphics.DrawMeshInstanced(treeMesh, 1, leafMaterial, batch, count, null, ShadowCastingMode.Off, true, layer, cam, LightProbeUsage.Off);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Graphics.DrawMesh(treeMesh, batch[i], barkMaterial, layer, cam, 0, null, barkShadow, true, null, LightProbeUsage.Off);
                    Graphics.DrawMesh(treeMesh, batch[i], leafMaterial, layer, cam, 1, null, ShadowCastingMode.Off, true, null, LightProbeUsage.Off);
                }
            }
        }
    }
}
