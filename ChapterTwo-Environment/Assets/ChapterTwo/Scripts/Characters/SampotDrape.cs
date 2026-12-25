using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    // Fit one continuous wrap around the final animated legs, after stair and walking IK.
    [DefaultExecutionOrder(120)]
    public sealed class SampotDrape : MonoBehaviour
    {
        public readonly struct Leg
        {
            public readonly Transform hip, knee, ankle;
            public Leg(Transform hip, Transform knee, Transform ankle)
            {
                this.hip = hip;
                this.knee = knee;
                this.ankle = ankle;
            }
            public bool Valid => hip && knee && ankle;
        }

        const int Rows = 28, Sides = 40, Stride = Sides + 1;
        readonly V[] points = new V[(Rows + 1) * Stride];
        readonly Vector2[] circle = new Vector2[Stride];
        Leg left, right;
        Mesh mesh;

        public void Bind(Leg leftLeg, Leg rightLeg, Material silk)
        {
            left = leftLeg;
            right = rightLeg;
            mesh = new Mesh { name = "Aunt Khmer sampot hol" };
            mesh.MarkDynamic();
            var uv = new Vector2[points.Length];
            var triangles = new int[Rows * Sides * 6];
            int n = 0;
            for (int j = 0; j <= Sides; j++)
            {
                float a = (j % Sides) * (2 * Mathf.PI / Sides);
                circle[j] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (int i = 0; i <= Rows; i++)
                {
                    int k = i * Stride + j;
                    uv[k] = new Vector2((float)j / Sides, 1f - (float)i / Rows);
                    if (i == Rows || j == Sides) continue;
                    triangles[n++] = k;
                    triangles[n++] = k + 1;
                    triangles[n++] = k + Stride;
                    triangles[n++] = k + 1;
                    triangles[n++] = k + Stride + 1;
                    triangles[n++] = k + Stride;
                }
            }
            Fit();
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = silk;
        }

        // Round the knee turn rather than creasing the cloth at the joint.
        static V Along(V hip, V knee, V ankle, float u)
        {
            V thigh = knee - hip, shin = ankle - knee;
            if (u <= .73f) return hip + thigh * u;
            if (u >= 1.27f) return knee + shin * (u - 1);
            float t = (u - .73f) / .54f;
            return knee + .27f * (shin * (t * t) - thigh * ((1 - t) * (1 - t)));
        }

        void Fit()
        {
            V Local(Transform bone) => transform.InverseTransformPoint(bone.position);
            V lh = Local(left.hip), lk = Local(left.knee), la = Local(left.ankle);
            V rh = Local(right.hip), rk = Local(right.knee), ra = Local(right.ankle);
            V thigh = (lk + rk - lh - rh).normalized;
            V shin = (la + ra - lk - rk).normalized;
            for (int i = 0; i <= Rows; i++)
            {
                float v = (float)i / Rows;
                float u = Mathf.Lerp(-.07f, 1.87f, v);
                float waist = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, 0, u));
                float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, 1.32f, u));
                V l = Along(lh, lk, la, Mathf.Max(0, u));
                V r = Along(rh, rk, ra, Mathf.Max(0, u));
                V centre = (l + r) * .5f + V.up * Mathf.Max(0, -u * .42f);
                V down = V.Slerp(V.Slerp(thigh, shin, turn), V.down, waist);
                V front = V.Cross(down, V.right).normalized;
                V span = (r - l) * .5f;
                float depth = Mathf.Lerp(.144f, .092f, Mathf.SmoothStep(0, 1, v)) - waist * .02f;
                float radius = Mathf.Lerp(.104f, .081f, v) - .016f * waist;
                // At full stride, the leading knee pushes the front out and the heel
                // draws the back out. Keep one connected band across the open stride.
                float advance = V.Dot(front, span);
                float breadth = Mathf.Max(.09f, span.x);
                for (int j = 0; j <= Sides; j++)
                {
                    float x = circle[j].x, z = circle[j].y;
                    float side = Mathf.Clamp(x * 1.46f + advance * z * 3.2f, -1, 1);
                    float overlap = z > 0 && x > .01f && x < .33f
                        ? .009f * Mathf.Sin((x - .01f) * Mathf.PI / .32f) : 0;
                    float drape = .003f * v * Mathf.Sin(j * Mathf.PI * .5f);
                    float along = advance * side + (depth + drape) * z + overlap;
                    float step = span.y * side * (.38f + .62f * turn);
                    points[i * Stride + j] = centre + V.right * ((breadth + radius) * x)
                        + front * along + V.up * step;
                }
            }
        }

        public void RefreshImmediate()
        {
            if (!mesh || !left.Valid || !right.Valid) return;
            Fit();
            mesh.vertices = points;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        void LateUpdate() => RefreshImmediate();

        void OnDestroy()
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
