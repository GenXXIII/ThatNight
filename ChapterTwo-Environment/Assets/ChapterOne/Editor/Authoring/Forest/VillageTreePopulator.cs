using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Populates a dense GPU-instanced filler layer of realistic hardwood trees across the open grass
    /// around the village basin and eastern mountain bluff, strictly preserving the Wedding Compound
    /// and dirt entrance road surface.
    /// </summary>
    static class VillageTreePopulator
    {
        const string FillNodeName = "Instanced Village Density Fill";

        public static int Populate(Transform village, string instancedRootName, Mesh sharedTreeMesh, Material barkMat, Material leafMat)
        {
            var instRoot = village.Find(instancedRootName);
            if (!instRoot)
            {
                instRoot = new GameObject(instancedRootName).transform;
                instRoot.SetParent(village, false);
            }

            var oldFill = instRoot.Find(FillNodeName);
            if (oldFill) Object.DestroyImmediate(oldFill.gameObject);

            var existing = new List<Vector2>();
            foreach (var comp in instRoot.GetComponentsInChildren<InstancedForestTrees>(true))
            {
                if (comp.positions == null) continue;
                foreach (var p in comp.positions)
                {
                    if (p.x >= -260f && p.x <= 165f && p.z >= -170f && p.z <= 290f)
                        existing.Add(new Vector2(p.x, p.z));
                }
            }
            for (int i = 0; i < village.childCount; i++)
            {
                var c = village.GetChild(i);
                if (c.name == "Deep Forest Jungle Tree" || c.name == "Fat Village Tree" || c.name == "Slender Small Village Tree")
                {
                    var p = c.position;
                    if (p.x >= -260f && p.x <= 165f && p.z >= -170f && p.z <= 290f)
                        existing.Add(new Vector2(p.x, p.z));
                }
            }

            var newPos = new List<Vector3>();
            var newRs = new List<Vector3>();
            var prevState = Random.state;
            Random.InitState(20261205);

            try
            {
                const float step = 12.5f;
                for (float gx = -220f; gx <= 122f; gx += step)
                {
                    for (float gz = -148f; gz <= 262f; gz += step)
                    {
                        float x = gx + Random.Range(-5.2f, 5.2f);
                        float z = gz + Random.Range(-5.2f, 5.2f);

                        if (x >= -34f && x <= 34f && z >= -28f && z <= 58f) continue;
                        if (ForestTerrainLayout.IsInsideWeddingOrHouseZone(x, z, 11.5f)) continue;
                        if (ForestTerrainLayout.DistanceToHillRoad(new Vector2(x, z)) < 11.0f) continue;

                        float dxYard = Mathf.Max(0f, Mathf.Abs(x) - 24f);
                        float dzYard = z < -18f ? (-18f - z) : z > 48f ? (z - 48f) : 0f;
                        float distFromYard = Mathf.Sqrt(dxYard * dxYard + dzYard * dzYard);

                        bool onEastBluff = x > 35f;
                        float minSpacing = onEastBluff ? 14.5f : (distFromYard < 45f ? 14.0f : (distFromYard < 115f ? 12.5f : 14.5f));
                        float minSpacingSq = minSpacing * minSpacing;

                        bool tooClose = false;
                        for (int k = 0; k < existing.Count; k++)
                        {
                            float ex = existing[k].x - x;
                            float ez = existing[k].y - z;
                            if (ex * ex + ez * ez < minSpacingSq) { tooClose = true; break; }
                        }
                        if (tooClose) continue;

                        float scaleY, scaleXZ;
                        if (onEastBluff)
                        {
                            scaleY = Random.Range(1.55f, 2.75f);
                            scaleXZ = scaleY * Random.Range(0.76f, 0.92f);
                        }
                        else if (distFromYard < 42f)
                        {
                            scaleY = Random.Range(0.88f, 1.52f);
                            scaleXZ = scaleY * Random.Range(0.84f, 1.00f);
                        }
                        else if (distFromYard < 110f)
                        {
                            scaleY = Random.Range(1.45f, 2.48f);
                            scaleXZ = scaleY * Random.Range(0.78f, 0.94f);
                        }
                        else
                        {
                            scaleY = Random.Range(2.35f, 3.45f);
                            scaleXZ = scaleY * Random.Range(0.74f, 0.90f);
                        }

                        float groundY = ForestTerrainLayout.HillHeight(x, z);
                        float sink = onEastBluff ? 2.1f : 0.25f;

                        newPos.Add(new Vector3(x, groundY - sink, z));
                        newRs.Add(new Vector3(Random.Range(0f, 360f), scaleXZ, scaleY));
                        existing.Add(new Vector2(x, z));
                    }
                }
            }
            finally
            {
                Random.state = prevState;
            }

            if (newPos.Count == 0) return 0;

            Vector3 min = newPos[0], max = newPos[0];
            for (int i = 1; i < newPos.Count; i++)
            {
                min = Vector3.Min(min, newPos[i]);
                max = Vector3.Max(max, newPos[i]);
            }
            Vector3 mid = (min + max) * 0.5f;
            float radius = Vector3.Distance(min, max) * 0.5f + 45f;

            var cellGo = new GameObject(FillNodeName);
            cellGo.transform.SetParent(instRoot, false);
            cellGo.transform.position = mid;
            cellGo.layer = 0;

            var cell = cellGo.AddComponent<InstancedForestTrees>();
            cell.treeMesh = sharedTreeMesh;
            cell.barkMaterial = barkMat;
            cell.leafMaterial = leafMat;
            cell.positions = newPos.ToArray();
            cell.rotScale = newRs.ToArray();
            cell.cellCenter = mid;
            cell.cellRadius = radius;
            cell.playDrawDistance = 580f;
            cell.editDrawDistance = 950f;
            cell.shadowDrawDistance = 58f;
            EditorUtility.SetDirty(cellGo);
            return newPos.Count;
        }
    }
}
