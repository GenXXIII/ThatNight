using UnityEngine;

namespace ThatNight.ChapterOne
{
    // Shared by the builders, inspection cameras, and runtime cinematics so terrain, road, and site stay 100% aligned.
    public static class SiteLayout
    {
        public const float HalfWidth = 22, Front = -18, Back = 46, HillElevation = 21;
        public const float Width = HalfWidth * 2, Depth = Back - Front;
        public const float RoadZ = Front - 4.5f, SideLaneX = HalfWidth + 4.4f;
        public const float HouseWidth = 15, HouseDepth = 12.5f, HouseScale = 1.08f;
        public const float WeddingFront = -12, WeddingRear = 10.5f, RoofFront = -14, WeddingEave = 4.5f;
        public const float EntranceHalfWidth = 3f;
        public const float EntranceSideFront = WeddingFront + 1.5f;
        public const float CateringLeft = 12, CateringRight = 22, CateringBack = 27.5f;
        public const float CanopyWidth = 44, CanopyDepth = WeddingRear - RoofFront;
        public const float KitchenWidth = 7.5f, KitchenDepth = 8.2f;
        public const float CattleShelterWidth = 3.6f, CattleShelterDepth = 12;
        public static readonly Vector3 HousePosition = new Vector3(-2.5f, HillElevation, 22);
        public static readonly Quaternion HouseRotation = Quaternion.Euler(0, -24, 0);
        public static readonly Vector3 WeddingPosition = new Vector3(0, HillElevation, (RoofFront + WeddingRear) / 2);

        public static bool InWeddingRoof(float x, float z, float margin = 0) =>
            (Mathf.Abs(x) <= HalfWidth + margin && z >= RoofFront - margin && z <= WeddingRear + margin) ||
            (x >= CateringLeft - margin && x <= CateringRight + margin && z >= WeddingRear - margin && z <= CateringBack + margin);

        public static readonly Vector3 KitchenPosition = new Vector3(-2.5f, HillElevation, 39);
        public static readonly Vector3 CattleShelterPosition = new Vector3(18.2f, HillElevation, 38.5f);
        public static Vector3 HousePoint(Vector3 local) => HousePosition + HouseRotation * (local * HouseScale);
        public static Vector3 HouseLocal(Vector3 world) => Quaternion.Inverse(HouseRotation) * (world - HousePosition) / HouseScale;

        // =========================================================================
        // AUTHORITATIVE MOUNTAIN ROAD & HILL TERRAIN MATH (SHARED EDITOR + RUNTIME)
        // =========================================================================
        public static readonly Vector2[] HillRoad =
        {
            new Vector2(48f, -165f),   new Vector2(48f, -150f),   new Vector2(48f, -135f),
            new Vector2(48f, -122f),   new Vector2(48f, -111.5f),
            new Vector2(52f, -99f),    new Vector2(50.5f, -86.5f),
            new Vector2(47f, -74f),    new Vector2(44f, -63f),    new Vector2(39f, -54f),
            new Vector2(34f, -46f),    new Vector2(29f, -39f),    new Vector2(24f, -33f),
            new Vector2(20f, -28f),    new Vector2(15f, -23f),    new Vector2(11f, -20f),
            new Vector2(6f, -18f),     new Vector2(1f, -15.5f)
        };

        // Pre-sampled road polyline for fast O(1) runtime ClosestRoadProgress queries
        const int RoadLookupSamples = 120;
        static Vector2[] roadLookup;

        static void EnsureRoadLookup()
        {
            if (roadLookup != null) return;
            roadLookup = new Vector2[RoadLookupSamples + 1];
            for (int i = 0; i <= RoadLookupSamples; i++)
                roadLookup[i] = RoadCenter(i / (float)RoadLookupSamples);
        }

        public static Vector2 RoadCenter(float t)
        {
            float clamped = Mathf.Clamp01(t);
            float scaled = clamped * (HillRoad.Length - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, HillRoad.Length - 2);
            float u = scaled - i;

            Vector2 p0 = HillRoad[Mathf.Max(i - 1, 0)];
            Vector2 p1 = HillRoad[i];
            Vector2 p2 = HillRoad[i + 1];
            Vector2 p3 = HillRoad[Mathf.Min(i + 2, HillRoad.Length - 1)];

            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * u +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * (u * u) +
                (-p0 + 3f * p1 - 3f * p2 + p3) * (u * u * u)
            );
        }

        /// <summary>
        /// Builds a grounded 3D spline climbing smoothly along the real red dirt HillRoad
        /// from startProgress to endProgress (0 = bottom at (48,-165), 1 = top at (1,-15.5)),
        /// optionally appending entrance/courtyard continuation waypoints.
        /// </summary>
        public static Vector3[] BuildHillRoadSpline(float startProgress, float endProgress, int samples, params Vector3[] tailPoints)
        {
            int count = Mathf.Max(2, samples);
            int extra = tailPoints != null ? tailPoints.Length : 0;
            var pts = new Vector3[count + extra];
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Lerp(startProgress, endProgress, i / (float)(count - 1));
                Vector2 c = RoadCenter(t);
                pts[i] = new Vector3(c.x, HillHeight(c.x, c.y), c.y);
            }
            for (int j = 0; j < extra; j++)
            {
                Vector3 tp = tailPoints[j];
                pts[count + j] = new Vector3(tp.x, HillHeight(tp.x, tp.z), tp.z);
            }
            return pts;
        }

        /// <summary>Returns the exact terrain surface normal at (x, z) via central finite differences.</summary>
        public static Vector3 HillNormal(float x, float z)
        {
            if (Mathf.Abs(x) <= 23.0f && z >= -18.0f && z <= 48.0f)
                return Vector3.up;

            const float eps = 0.45f;
            float hL = HillHeight(x - eps, z);
            float hR = HillHeight(x + eps, z);
            float hD = HillHeight(x, z - eps);
            float hU = HillHeight(x, z + eps);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }

        public static float HillHeight(float x, float z)
        {
            float flat = HillElevation - 0.12f; // 20.88m exact wedding and house ground level
            if (Mathf.Abs(x) <= 23.0f && z >= -18.0f && z <= 48.0f)
                return flat;

            var p = new Vector2(x, z);
            float roadDist;
            float roadProgress = ClosestRoadProgress(p, out roadDist);
            float lowland = 3.55f;
            Vector2 roadCenter = RoadCenter(roadProgress);

            float dxWedding = Mathf.Max(0f, Mathf.Abs(x) - 23.0f);
            float dzWedding = z < -18.0f ? (-18.0f - z) : z > 48.0f ? (z - 48.0f) : 0f;
            float distFromYard = Mathf.Sqrt(dxWedding * dxWedding + dzWedding * dzWedding);
            float yardFactor = Mathf.Clamp01(distFromYard / 8.0f);

            float leftLandHeight = flat;
            if (z < -130.0f)
            {
                float southExit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-165.0f, -130.0f, z));
                leftLandHeight = Mathf.Lerp(lowland, flat, southExit);
            }

            float naturalRoll = (Mathf.Sin(x * 0.045f + 1.2f) * 0.55f + Mathf.Cos(z * 0.055f) * 0.45f) * yardFactor * Mathf.Clamp01(-z / 25.0f);

            float climb = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.96f, roadProgress));
            float roadHeight = Mathf.Lerp(lowland, flat, climb);
            float roadInfluence = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.5f, 16.0f, roadDist));

            float rightHillRise = 0f;
            float roadStartX = roadCenter.x + 12.0f;
            float yardStartX = 32.5f;
            float hillStartX = z >= -18.0f
                ? yardStartX
                : Mathf.Max(yardStartX, Mathf.Lerp(roadStartX, yardStartX, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-70.0f, -18.0f, z))));

            if (p.x > hillStartX)
            {
                float dist = p.x - hillStartX;
                float toeBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dist / 6.0f));
                float northRamp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(70.0f, 1100.0f, z));
                float heightMultiplier = Mathf.Lerp(1.0f, 4.4f, northRamp);

                float steepWall = Mathf.Clamp01(dist / 10.0f);
                float wallRise = Mathf.Pow(steepWall, 0.70f) * 28.5f * heightMultiplier;
                float upperSlope = Mathf.Clamp01(Mathf.Max(0f, dist - 10.0f) / 45.0f);
                float ridgeRise = Mathf.Pow(upperSlope, 1.10f) * 26.0f * heightMultiplier;

                float highDist = Mathf.Max(0f, dist - 12.0f);
                float verticalClefts = -Mathf.Pow(Mathf.Abs(Mathf.Sin(p.y * 0.075f + p.x * 0.035f)), 1.8f) * 4.5f * Mathf.SmoothStep(0f, 1f, highDist / 8.0f) * heightMultiplier;
                float rockSpurs = (Mathf.Sin(p.y * 0.052f + 0.9f) * 4.5f + Mathf.Cos(p.y * 0.11f) * 2.2f) * Mathf.SmoothStep(0f, 1f, highDist / 6.0f) * heightMultiplier;
                float ledges = Mathf.Sin(dist * 0.22f + p.y * 0.045f) * 2.5f * Mathf.SmoothStep(0f, 1f, highDist / 8.0f) * heightMultiplier;
                float cragRoughness = (Mathf.PerlinNoise(p.x * 0.18f + 50f, p.y * 0.18f + 110f) - 0.5f) * 1.5f * Mathf.SmoothStep(0f, 1f, dist / 6.0f) * heightMultiplier;

                rightHillRise = (wallRise + ridgeRise + verticalClefts + rockSpurs + ledges + cragRoughness) * toeBlend;
            }

            float westHillRise = 0f;
            const float westStartX = -1440.0f;
            if (x < westStartX)
            {
                float distW = westStartX - x;
                float toeBlendW = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distW / 6.0f));
                float wallRiseW = Mathf.Pow(Mathf.Clamp01(distW / 10.0f), 0.70f) * 30.0f;
                float upperSlopeW = Mathf.Clamp01(Mathf.Max(0f, distW - 10.0f) / 180.0f);
                float ridgeRiseW = Mathf.Pow(upperSlopeW, 0.88f) * 140.0f + Mathf.Pow(upperSlopeW, 1.4f) * 80.0f;
                float highDistW = Mathf.Max(0f, distW - 12.0f);
                float verticalCleftsW = -Mathf.Pow(Mathf.Abs(Mathf.Sin(z * 0.035f + x * 0.015f)), 1.8f) * 16.0f * Mathf.SmoothStep(0f, 1f, highDistW / 10.0f);
                float rockSpursW = (Mathf.Sin(z * 0.022f + 0.9f) * 20.0f + Mathf.Cos(z * 0.048f) * 10.0f) * Mathf.SmoothStep(0f, 1f, highDistW / 8.0f);
                float ledgesW = Mathf.Sin(distW * 0.14f + z * 0.035f) * 12.0f * Mathf.SmoothStep(0f, 1f, highDistW / 10.0f);
                float cragRoughnessW = (Mathf.PerlinNoise(x * 0.035f + 40f, z * 0.035f + 80f) - 0.5f) * 15.0f * Mathf.SmoothStep(0f, 1f, distW / 8.0f);
                westHillRise = (wallRiseW + ridgeRiseW + verticalCleftsW + rockSpursW + ledgesW + cragRoughnessW) * toeBlendW;
            }

            float northHillRise = 0f;
            const float northStartZ = 1560.0f;
            if (z > northStartZ)
            {
                float distN = z - northStartZ;
                float toeBlendN = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distN / 6.0f));
                float wallRiseN = Mathf.Pow(Mathf.Clamp01(distN / 10.0f), 0.70f) * 30.0f;
                float upperSlopeN = Mathf.Clamp01(Mathf.Max(0f, distN - 10.0f) / 180.0f);
                float ridgeRiseN = Mathf.Pow(upperSlopeN, 0.88f) * 140.0f + Mathf.Pow(upperSlopeN, 1.4f) * 80.0f;
                float highDistN = Mathf.Max(0f, distN - 12.0f);
                float verticalCleftsN = -Mathf.Pow(Mathf.Abs(Mathf.Sin(x * 0.035f + z * 0.015f)), 1.8f) * 16.0f * Mathf.SmoothStep(0f, 1f, highDistN / 10.0f);
                float rockSpursN = (Mathf.Sin(x * 0.022f + 0.9f) * 20.0f + Mathf.Cos(x * 0.048f) * 10.0f) * Mathf.SmoothStep(0f, 1f, highDistN / 8.0f);
                float ledgesN = Mathf.Sin(distN * 0.14f + x * 0.035f) * 12.0f * Mathf.SmoothStep(0f, 1f, highDistN / 10.0f);
                float cragRoughnessN = (Mathf.PerlinNoise(x * 0.035f + 60f, z * 0.035f + 120f) - 0.5f) * 15.0f * Mathf.SmoothStep(0f, 1f, distN / 8.0f);
                northHillRise = (wallRiseN + ridgeRiseN + verticalCleftsN + rockSpursN + ledgesN + cragRoughnessN) * toeBlendN;
            }

            float outerMountainRise = Mathf.Max(westHillRise, northHillRise) + Mathf.Min(westHillRise, northHillRise) * 0.35f;
            float micro = (Mathf.PerlinNoise(x * 0.30f + 15f, z * 0.30f + 25f) - 0.5f) * 0.06f * yardFactor;
            float terrainBase = leftLandHeight + naturalRoll + rightHillRise + outerMountainRise + micro;

            return Mathf.Lerp(terrainBase, roadHeight, roadInfluence);
        }

        public static float DistanceToHillRoad(Vector2 p)
        {
            ClosestRoadProgress(p, out float distance);
            return distance;
        }

        public static float ClosestRoadProgress(Vector2 p, out float distance)
        {
            EnsureRoadLookup();
            distance = 1000f;
            float progress = 0f;
            Vector2 a = roadLookup[0];
            for (int i = 1; i <= RoadLookupSamples; i++)
            {
                Vector2 b = roadLookup[i];
                Vector2 segment = b - a;
                float sqrLen = segment.sqrMagnitude;
                float along = sqrLen > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, segment) / sqrLen) : 0f;
                float candidate = Vector2.Distance(p, a + segment * along);
                if (candidate < distance)
                {
                    distance = candidate;
                    progress = (i - 1 + along) / RoadLookupSamples;
                }
                a = b;
            }
            return progress;
        }

        public static bool IsInsideWeddingOrHouseZone(float x, float z, float buffer = 8.0f)
        {
            if (x >= -21.0f - buffer && x <= 7.0f + buffer && z >= -15.0f - buffer && z <= 11.0f + buffer)
                return true;
            if (x >= 8.0f - buffer && x <= 23.0f + buffer && z >= 11.0f - buffer && z <= 28.0f + buffer)
                return true;
            if (x >= -11.5f - buffer && x <= 6.5f + buffer && z >= 13.0f - buffer && z <= 31.0f + buffer)
                return true;
            if (x >= -7.0f - buffer && x <= 2.0f + buffer && z >= 34.0f - buffer && z <= 44.0f + buffer)
                return true;
            if (x >= 15.0f - buffer && x <= 22.0f + buffer && z >= 31.0f - buffer && z <= 45.0f + buffer)
                return true;
            if (Mathf.Abs(x) <= 4.5f + buffer && z >= -18.0f - buffer && z <= -13.0f - buffer)
                return true;
            if (x >= -15.0f && x <= 10.0f && z >= 30.0f && z <= 56.0f)
                return true;
            return false;
        }
    }
}
