using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// High-performance GPU-instanced renderer for thousands of 3D wild grass tufts,
    /// weathered boulders, tree stumps, and mountain-ridge trees across Aunt's House,
    /// Wedding Compound, Hill Road, and Horror Forest (works identically in Edit Mode,
    /// offscreen verification cameras, and Play Mode via Camera.onPreCull!).
    /// </summary>
    [ExecuteAlways]
    public sealed class ChapterTwoInstancedMeshField : MonoBehaviour
    {
        public Mesh mesh;
        public Material[] materials;
        public Vector3[] positions;
        public Vector3[] rotScale; // x = yawDeg, y = scaleXZ, z = scaleY
        public float drawDistance = 120f;
        public bool castShadows;

        Matrix4x4[][] batches;
        int cachedCount;
        Vector3 boundsCenter;
        float boundsRadius;
        float[] batchX, batchY, batchZ;
        float[] batchRad;
        Bounds[] batchBounds;
        readonly Plane[] frustumPlanes = new Plane[6];

        void OnEnable()
        {
            RebuildBatches();
            Camera.onPreCull += RenderForCamera;
        }

        void OnDisable()
        {
            Camera.onPreCull -= RenderForCamera;
        }

        void OnValidate() => RebuildBatches();

        public void RebuildBatches()
        {
            if (positions == null || rotScale == null || positions.Length == 0 || positions.Length != rotScale.Length)
            {
                batches = null;
                cachedCount = 0;
                boundsRadius = 0f;
                return;
            }

            int total = positions.Length;
            cachedCount = total;
            Vector3 min = positions[0], max = positions[0];
            for (int i = 1; i < total; i++)
            {
                min = Vector3.Min(min, positions[i]);
                max = Vector3.Max(max, positions[i]);
            }
            boundsCenter = (min + max) * 0.5f;
            boundsRadius = Vector3.Distance(min, max) * 0.5f + 16f;

            // Spatial grid bucketing (256 instances per sub-batch) so distant/behind-camera grass culls cheaply for high FPS!
            const int batchSize = 512;
            int numBatches = (total + batchSize - 1) / batchSize;
            batches = new Matrix4x4[numBatches][];
            batchX = new float[numBatches];
            batchY = new float[numBatches];
            batchZ = new float[numBatches];
            batchRad = new float[numBatches];
            batchBounds = new Bounds[numBatches];
            for (int b = 0; b < numBatches; b++)
            {
                int start = b * batchSize;
                int count = Mathf.Min(batchSize, total - start);
                var arr = new Matrix4x4[count];
                Vector3 bMin = positions[start], bMax = positions[start];
                for (int i = 0; i < count; i++)
                {
                    int idx = start + i;
                    Vector3 p = positions[idx];
                    bMin = Vector3.Min(bMin, p);
                    bMax = Vector3.Max(bMax, p);
                    Vector3 rs = rotScale[idx];
                    arr[i] = Matrix4x4.TRS(p, Quaternion.Euler(0f, rs.x, 0f), new Vector3(rs.y, rs.z, rs.y));
                }
                Vector3 bc = (bMin + bMax) * 0.5f;
                batchX[b] = bc.x; batchY[b] = bc.y; batchZ[b] = bc.z;
                batchRad[b] = Vector3.Distance(bMin, bMax) * 0.5f + 6f;
                batchBounds[b] = new Bounds(bc, (bMax - bMin) + new Vector3(8f, 18f, 8f));
                batches[b] = arr;
            }
        }

        void RenderForCamera(Camera cam)
        {
            if (!cam || !mesh || materials == null || materials.Length == 0) return;
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            if (batches == null || cachedCount != (positions?.Length ?? 0)) RebuildBatches();
            if (batches == null) return;

            Vector3 camPos = cam.transform.position;
            float maxDist = drawDistance + boundsRadius;
            if ((camPos - boundsCenter).sqrMagnitude > maxDist * maxDist)
                return;

            GeometryUtility.CalculateFrustumPlanes(cam, frustumPlanes);

            int subCount = Mathf.Min(mesh.subMeshCount, materials.Length);
            ShadowCastingMode shadowMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            int layer = gameObject.layer;
            for (int b = 0; b < batches.Length; b++)
            {
                float dx = batchX[b] - camPos.x;
                float dy = batchY[b] - camPos.y;
                float dz = batchZ[b] - camPos.z;
                float lim = drawDistance + batchRad[b];
                if (dx * dx + dy * dy + dz * dz > lim * lim) continue;
                if (batchBounds != null && !GeometryUtility.TestPlanesAABB(frustumPlanes, batchBounds[b])) continue;

                for (int s = 0; s < subCount; s++)
                {
                    var mat = materials[s];
                    if (!mat) continue;
                    if (!mat.enableInstancing) mat.enableInstancing = true;
                    Graphics.DrawMeshInstanced(mesh, s, mat, batches[b], batches[b].Length, null, shadowMode, receiveShadows: true, layer: layer, camera: cam, lightProbeUsage: LightProbeUsage.Off);
                }
            }
        }
    }
}
