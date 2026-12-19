using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    [ExecuteAlways]
    public sealed class ForestFoliageCell : MonoBehaviour
    {
        public static float GlobalMaxDistance = 180f;

        public Mesh mesh;
        public Material material;
        public Vector3[] positions;
        public Vector2[] rotationScale;
        public float distance = 180;

        Matrix4x4[] matrices;
        readonly Matrix4x4[] batch = new Matrix4x4[1023];
        Vector3 cachedCellPos;
        bool supportsInstancing;

        void OnEnable()
        {
            cachedCellPos = transform.position;
            supportsInstancing = SystemInfo.supportsInstancing;
            matrices = null;
            Camera.onPreCull += Render;
        }

        void OnDisable() => Camera.onPreCull -= Render;
        void OnValidate() { matrices = null; cachedCellPos = transform.position; }

        void Render(Camera camera)
        {
            if (!mesh || !material || positions == null || rotationScale == null || positions.Length != rotationScale.Length) return;

            float activeDist = Application.isPlaying ? Mathf.Min(distance, GlobalMaxDistance) : Mathf.Min(distance, 55f);
            if (activeDist <= 1f) return;

            Transform camT = camera.transform;
            Vector3 camPos = camT.position;
            float dx = cachedCellPos.x - camPos.x;
            float dz = cachedCellPos.z - camPos.z;
            float cullR = activeDist + 48f;
            float cellDistSq = dx * dx + dz * dz;
            if (cellDistSq > cullR * cullR) return;

            // Fast behind-camera cell rejection when outside immediate cell radius
            Vector3 camFwd = camT.forward;
            if (cellDistSq > 48f * 48f && (dx * camFwd.x + dz * camFwd.z) < -44f) return;

            int len = positions.Length;
            if (matrices == null || matrices.Length != len)
            {
                matrices = new Matrix4x4[len];
                for (int i = 0; i < len; i++)
                    matrices[i] = Matrix4x4.TRS(positions[i], Quaternion.Euler(0, rotationScale[i].x, 0), Vector3.one * rotationScale[i].y);
            }

            if (supportsInstancing && !material.enableInstancing)
                material.enableInstancing = true;

            float distSq = activeDist * activeDist;
            float fx = camFwd.x, fy = camFwd.y, fz = camFwd.z;
            int layer = gameObject.layer;
            int count = 0;
            for (int i = 0; i < len; i++)
            {
                Vector3 p = positions[i];
                float px = p.x - camPos.x;
                float py = p.y - camPos.y;
                float pz = p.z - camPos.z;
                float d2 = px * px + py * py + pz * pz;
                if (d2 > distSq) continue;

                // Frustum cone reject: skip foliage clearly behind the player (>6m away behind camera)
                if (d2 > 36f && (px * fx + py * fy + pz * fz) < -3.5f) continue;

                batch[count++] = matrices[i];
                if (count == 1023)
                {
                    Draw(camera, count, layer);
                    count = 0;
                }
            }
            if (count > 0) Draw(camera, count, layer);
        }

        void Draw(Camera camera, int count, int layer)
        {
            if (supportsInstancing)
                Graphics.DrawMeshInstanced(mesh, 0, material, batch, count, null, ShadowCastingMode.Off, false, layer, camera, LightProbeUsage.Off);
            else
                for (int i = 0; i < count; i++)
                    Graphics.DrawMesh(mesh, batch[i], material, layer, camera, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }
    }
}
