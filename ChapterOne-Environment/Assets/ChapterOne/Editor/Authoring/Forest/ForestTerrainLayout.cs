using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Editor terrain helper delegating directly to runtime SiteLayout so terrain authoring
    /// and runtime cinematics always share one exact HillRoad and HillHeight source of truth.
    /// </summary>
    public static class ForestTerrainLayout
    {
        public static float HillHeight(float x, float z) => SiteLayout.HillHeight(x, z);
        public static float DistanceToHillRoad(Vector2 p) => SiteLayout.DistanceToHillRoad(p);
        public static bool IsInsideWeddingOrHouseZone(float x, float z, float buffer = 8.0f) =>
            SiteLayout.IsInsideWeddingOrHouseZone(x, z, buffer);
    }
}
