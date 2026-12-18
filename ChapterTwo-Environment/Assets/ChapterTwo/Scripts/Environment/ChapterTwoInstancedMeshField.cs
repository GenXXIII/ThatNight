using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// High-performance GPU-instanced renderer for thousands of 3D Cambodian rice stalk clusters
    /// and distant sculpted sugar palms across the driving world (works live in BOTH Unity Edit Mode & Play Mode!).
    /// </summary>
    [ExecuteAlways]
    public sealed class ChapterTwoInstancedMeshField : MonoBehaviour
    {
        public Mesh mesh;
        public Material[] materials;
        public Vector3[] positions;
        public Vector3[] rotScale; // x = yawDeg, y = scaleXZ, z = scaleY
        public float drawDistance = 420f;
        public bool castShadows;

        Matrix4x4[][] batches;
        int cachedCount;

        void OnEnable() => RebuildBatches();
        void OnValidate() => RebuildBatches();

        public void RebuildBatches()
        {
            if (positions == null || rotScale == null || positions.Length == 0 || positions.Length != rotScale.Length)
            {
                batches = null;
                cachedCount = 0;
                return;
            }
            int total = positions.Length;
            cachedCount = total;
            const int batchSize = 1023;
            int numBatches = (total + batchSize - 1) / batchSize;
            batches = new Matrix4x4[numBatches][];
            for (int b = 0; b < numBatches; b++)
            {
                int start = b * batchSize;
                int count = Mathf.Min(batchSize, total - start);
                var arr = new Matrix4x4[count];
                for (int i = 0; i < count; i++)
                {
                    int idx = start + i;
                    Vector3 rs = rotScale[idx];
                    arr[i] = Matrix4x4.TRS(positions[idx], Quaternion.Euler(0f, rs.x, 0f), new Vector3(rs.y, rs.z, rs.y));
                }
                batches[b] = arr;
            }
        }

        void Update()
        {
            if (!mesh || materials == null || materials.Length == 0) return;
            if (batches == null || cachedCount != (positions?.Length ?? 0)) RebuildBatches();
            if (batches == null) return;

            int subCount = Mathf.Min(mesh.subMeshCount, materials.Length);
            ShadowCastingMode shadowMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            for (int s = 0; s < subCount; s++)
            {
                var mat = materials[s];
                if (!mat) continue;
                if (!mat.enableInstancing) mat.enableInstancing = true;
                for (int b = 0; b < batches.Length; b++)
                    Graphics.DrawMeshInstanced(mesh, s, mat, batches[b], batches[b].Length, null, shadowMode, receiveShadows: true, layer: 0);
            }
        }
    }
}
