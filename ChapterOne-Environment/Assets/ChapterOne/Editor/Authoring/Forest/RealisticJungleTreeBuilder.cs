using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Redesigns ALL normal forest & village trees using ONE single shared realistic Cambodian
    /// tropical rainforest tree mesh (organic curved fluted trunk, 7 sprawling grounded buttress
    /// roots + forks, curved forked branches, and lush double-sided Mango-leaf foliage sprays).
    /// Replaces the 19 heavy baked Outer/Mountain Forest chunks (~4.3M tris) with ultra-fast
    /// GPU-instanced spatial cells reusing that ONE shared mesh with varied size & rotation,
    /// dramatically improving BOTH realism and Intel UHD performance!
    /// </summary>
    public static class RealisticJungleTreeBuilder
    {
        const string AssetsRoot = "Assets/ChapterOne/Forest";
        const string MeshPath = AssetsRoot + "/Meshes/RealisticJungleTree.asset";
        const string InstancedRootName = "Instanced Realistic Forest Trees";
        const float UnitTreeHeight = RealisticJungleTreeMesh.UnitTreeHeight;

        public static string ApplyAndSave()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play before upgrading forest trees.");

            string msg = Apply();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log(msg);
            return msg;
        }

        public static string Apply()
        {
            GameObject village = null;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t && t.name.StartsWith("05 VILLAGE", StringComparison.Ordinal)) { village = t.gameObject; break; }
            if (!village)
                throw new InvalidOperationException("Could not find '05 VILLAGE' root in active scene.");

            Directory.CreateDirectory(AssetsRoot + "/Meshes");
            Directory.CreateDirectory(AssetsRoot + "/Materials");

            var prevRand = Random.state;
            Random.InitState(20261130);
            try
            {
                // 1. Build ONE shared realistic Cambodian tropical rainforest tree mesh (2 submeshes: bark + leaves)
                var barkMat = AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot + "/Materials/Forest trunk bark.mat");
                var leafMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ChapterOne/Materials/Mango leaves.mat");
                if (barkMat) { barkMat.enableInstancing = true; EditorUtility.SetDirty(barkMat); }
                if (leafMat) { leafMat.enableInstancing = true; EditorUtility.SetDirty(leafMat); }

                Mesh sharedTreeMesh = RealisticJungleTreeMesh.BuildAndSave(MeshPath);

                // 2. Replace all 280 individual normal tree objects in 05 VILLAGE with the ONE shared mesh + varied scale/rotation
                int replacedIndividual = 0;
                var chunkFilters = new List<MeshFilter>();
                var villageChildren = new List<Transform>();
                for (int i = 0; i < village.transform.childCount; i++)
                    villageChildren.Add(village.transform.GetChild(i));

                foreach (var child in villageChildren)
                {
                    if (!child) continue;
                    string n = child.name;
                    if (n == InstancedRootName) continue;
                    if (n.Contains("Sacred") || n.Contains("World Tree")) continue;

                    if (n.StartsWith("Outer Forest", StringComparison.Ordinal) || n.StartsWith("Mountain Forest", StringComparison.Ordinal))
                    {
                        var mf = child.GetComponent<MeshFilter>();
                        if (mf && mf.sharedMesh) chunkFilters.Add(mf);
                        continue;
                    }

                    if (n == "Deep Forest Jungle Tree" || n == "Fat Village Tree" || n == "Slender Small Village Tree")
                    {
                        var mf = child.GetComponent<MeshFilter>();
                        var mr = child.GetComponent<MeshRenderer>();
                        if (!mf || !mr) continue;

                        // Never rely on Renderer.bounds (which returns 0 when 05 VILLAGE is hidden!).
                        // Assign authentic target proportions directly by tree type, reusing the ONE shared realistic tree mesh.
                        float scaleY, scaleXZ;
                        if (n == "Deep Forest Jungle Tree")
                        {
                            // Matches surrounding Outer Forest instanced rainforest giants (~90m-124m tall) seamlessly!
                            scaleY = Random.Range(2.85f, 3.85f);
                            scaleXZ = scaleY * Random.Range(0.74f, 0.92f);
                        }
                        else if (n == "Fat Village Tree")
                        {
                            // Broad shady village mango/rain trees (~22m-28m tall)
                            scaleY = Random.Range(0.68f, 0.88f);
                            scaleXZ = Random.Range(0.92f, 1.22f);
                        }
                        else
                        {
                            // Slender Small Village Tree (~15m-20m tall)
                            scaleY = Random.Range(0.48f, 0.62f);
                            scaleXZ = Random.Range(0.48f, 0.64f);
                        }

                        // Anchor tree cleanly on the ground at its original XZ position
                        Vector3 pos = child.position;
                        float groundY = ForestTerrainLayout.HillHeight(pos.x, pos.z);
                        if (Mathf.Abs(pos.y - groundY) < 6f) pos.y = groundY - 0.15f;

                        mf.sharedMesh = sharedTreeMesh;
                        mr.sharedMaterials = new[] { barkMat, leafMat };
                        mr.shadowCastingMode = ShadowCastingMode.On;
                        mr.receiveShadows = true;
                        child.position = pos;
                        child.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                        child.localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
                        EditorUtility.SetDirty(child.gameObject);
                        replacedIndividual++;
                    }
                }

                // 3. Extract ALL exact tree positions & sizes from the 19 heavy Outer/Mountain Forest chunks
                //    (or preserve existing InstancedForestTrees data if chunks were already converted previously!)
                var existingInstRoot = village.transform.Find(InstancedRootName);
                int instancedTotal = 0;
                int cellCount = 0;

                if (chunkFilters.Count > 0)
                {
                    if (existingInstRoot) UnityEngine.Object.DestroyImmediate(existingInstRoot.gameObject);
                    var instRoot = new GameObject(InstancedRootName).transform;
                    instRoot.SetParent(village.transform, false);

                    // Group recovered trees into clean 320m x 320m spatial grid cells for ultra-fast culling
                    var cells = new Dictionary<Vector2Int, (List<Vector3> pos, List<Vector3> rs)>();
                    var globalSeen = new HashSet<Vector2Int>();

                    foreach (var mf in chunkFilters)
                    {
                        var mesh = mf.sharedMesh;
                        var verts = mesh.vertices;
                        var uv = mesh.uv;
                        bool isMountain = mf.name.StartsWith("Mountain Forest", StringComparison.Ordinal);

                        for (int i = 0; i + 10 < verts.Length; i++)
                        {
                            if (uv.Length != verts.Length || Mathf.Abs(uv[i].x) > .001f || Mathf.Abs(uv[i].y - 5f / 9f) > .001f || Mathf.Abs(uv[i + 10].x - 2f) > .001f)
                                continue;
                            bool ring = true;
                            Vector3 center = Vector3.zero;
                            for (int j = 0; j < 10; j++)
                            {
                                if (Mathf.Abs(verts[i + j].y - verts[i].y) > .001f || Mathf.Abs(uv[i + j].x - j * .2f) > .002f)
                                {
                                    ring = false;
                                    break;
                                }
                                center += verts[i + j];
                            }
                            if (!ring || (verts[i] - verts[i + 10]).sqrMagnitude > .001f) continue;

                            center = mf.transform.TransformPoint(center * 0.1f);
                            var dedupKey = new Vector2Int(Mathf.RoundToInt(center.x * 2f), Mathf.RoundToInt(center.z * 2f));
                            if (!globalSeen.Add(dedupKey)) { i += 10; continue; }

                            float trunkR = Vector3.Distance(center, mf.transform.TransformPoint(verts[i]));
                            // Snap base slightly into ground so realistic buttress roots grip even steep mountain slopes
                            float groundY = ForestTerrainLayout.HillHeight(center.x, center.z);
                            if (Mathf.Abs(center.y - groundY) < 4.5f) center.y = groundY - 0.25f;

                            // Natural size variation reusing the ONE shared realistic tree mesh!
                            // Original forest trees had trunkR ~1.45..4.85m and height ~85..135m
                            float scaleXZ = Mathf.Clamp(trunkR * 0.92f, 1.35f, 4.10f) * Random.Range(0.90f, 1.12f);
                            float scaleY = Mathf.Clamp(trunkR * (isMountain ? 1.25f : 1.18f), 2.15f, 4.35f) * Random.Range(0.88f, 1.15f);
                            float yaw = Random.Range(0f, 360f);

                            var cellKey = new Vector2Int(Mathf.FloorToInt(center.x / 320f), Mathf.FloorToInt(center.z / 320f));
                            if (!cells.TryGetValue(cellKey, out var bucket))
                            {
                                bucket = (new List<Vector3>(), new List<Vector3>());
                                cells[cellKey] = bucket;
                            }
                            bucket.pos.Add(center);
                            bucket.rs.Add(new Vector3(yaw, scaleXZ, scaleY));
                            instancedTotal++;
                            i += 10;
                        }
                    }

                    foreach (var kv in cells)
                    {
                        var posList = kv.Value.pos;
                        var rsList = kv.Value.rs;
                        if (posList.Count == 0) continue;

                        Vector3 min = posList[0], max = posList[0];
                        for (int k = 1; k < posList.Count; k++)
                        {
                            min = Vector3.Min(min, posList[k]);
                            max = Vector3.Max(max, posList[k]);
                        }
                        Vector3 mid = (min + max) * 0.5f;
                        float radius = Vector3.Distance(min, max) * 0.5f + 45f;

                        var cellGo = new GameObject($"Instanced Forest Cell [{kv.Key.x},{kv.Key.y}] ({posList.Count} trees)");
                        cellGo.transform.SetParent(instRoot, false);
                        cellGo.transform.position = mid;
                        cellGo.layer = 0;

                        var comp = cellGo.AddComponent<InstancedForestTrees>();
                        comp.treeMesh = sharedTreeMesh;
                        comp.barkMaterial = barkMat;
                        comp.leafMaterial = leafMat;
                        comp.positions = posList.ToArray();
                        comp.rotScale = rsList.ToArray();
                        comp.cellCenter = mid;
                        comp.cellRadius = radius;
                        comp.playDrawDistance = 580f;
                        comp.editDrawDistance = 950f;
                        comp.shadowDrawDistance = 58f;
                        EditorUtility.SetDirty(cellGo);
                        cellCount++;
                    }

                    // Delete the 19 bloated ~4.3M-tri baked forest chunks (frees ~900MB+ from scene file & VRAM!)
                    foreach (var mf in chunkFilters)
                    {
                        if (mf && mf.gameObject) UnityEngine.Object.DestroyImmediate(mf.gameObject);
                    }
                }
                else if (existingInstRoot)
                {
                    // Re-running after chunks were already converted: refresh the shared mesh & materials on all existing cells!
                    foreach (var comp in existingInstRoot.GetComponentsInChildren<InstancedForestTrees>(true))
                    {
                        comp.treeMesh = sharedTreeMesh;
                        comp.barkMaterial = barkMat;
                        comp.leafMaterial = leafMat;
                        EditorUtility.SetDirty(comp);
                        instancedTotal += comp.positions != null ? comp.positions.Length : 0;
                        cellCount++;
                    }
                }

                // 4. Convert ALL baked village & hillside trees inside '09 RENDER BATCHES' (paired Dark hardwood trunks + Mango leaves canopies)
                //    into the EXACT SAME ONE shared realistic GPU-instanced tree mesh (different only in size & rotation!),
                //    strictly protecting all House / Kitchen / Cattle Shed / Marquee batches and undergrowth!
                int batchTreesConverted = 0;
                int batchObjectsRemoved = 0;
                Transform renderBatchesRoot = null;
                foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (t && t.name.StartsWith("09 RENDER BATCHES", StringComparison.Ordinal)) { renderBatchesRoot = t; break; }

                if (renderBatchesRoot)
                {
                    var mangoBatchGos = new List<GameObject>();
                    var mangoBounds = new List<Bounds>();
                    var woodBatchFilters = new List<MeshFilter>();

                    for (int i = 0; i < renderBatchesRoot.childCount; i++)
                    {
                        var c = renderBatchesRoot.GetChild(i);
                        var mf = c.GetComponent<MeshFilter>();
                        var mr = c.GetComponent<MeshRenderer>();
                        if (!mf || !mf.sharedMesh || !mr || !mr.sharedMaterial) continue;
                        string matName = mr.sharedMaterial.name;
                        if (matName == "Mango leaves")
                        {
                            mangoBatchGos.Add(c.gameObject);
                            mangoBounds.Add(mf.sharedMesh.bounds);
                        }
                        else if (matName == "Dark hardwood")
                        {
                            var b = mf.sharedMesh.bounds;
                            // Strictly protect Wedding House, Kitchen, Marquee, and Cattle Shed wood
                            bool inHouseCompound = b.center.x > -18f && b.center.x < 22f && b.center.z > -8f && b.center.z < 50f && b.size.y < 14f;
                            // Strictly protect low ground undergrowth/fallen logs (size.y < 7.5m)
                            if (!inHouseCompound && b.size.y >= 7.5f)
                                woodBatchFilters.Add(mf);
                        }
                    }

                    // Keep only Dark hardwood batches that spatially pair with a Mango leaves tree canopy batch
                    var confirmedTreeWood = new List<MeshFilter>();
                    foreach (var mf in woodBatchFilters)
                    {
                        var wb = mf.sharedMesh.bounds;
                        bool paired = false;
                        foreach (var mb in mangoBounds)
                        {
                            Bounds expanded = mb;
                            expanded.Expand(new Vector3(45f, 40f, 45f));
                            if (expanded.Intersects(wb)) { paired = true; break; }
                        }
                        if (paired) confirmedTreeWood.Add(mf);
                    }

                    if (confirmedTreeWood.Count > 0)
                    {
                        var instRoot = village.transform.Find(InstancedRootName);
                        if (!instRoot)
                        {
                            instRoot = new GameObject(InstancedRootName).transform;
                            instRoot.SetParent(village.transform, false);
                        }

                        var batchCells = new Dictionary<Vector2Int, (List<Vector3> pos, List<Vector3> rs)>();
                        var seenTreePos = new HashSet<Vector2Int>();

                        foreach (var mf in confirmedTreeWood)
                        {
                            var mesh = mf.sharedMesh;
                            var verts = mesh.vertices;
                            var tris = mesh.triangles;
                            int n = verts.Length;
                            if (n == 0 || tris.Length == 0) continue;

                            int[] parent = new int[n];
                            for (int i = 0; i < n; i++) parent[i] = i;
                            int FindRoot(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
                            void UnionNodes(int a, int b) { a = FindRoot(a); b = FindRoot(b); if (a != b) parent[a] = b; }

                            for (int t = 0; t < tris.Length; t += 3)
                            {
                                UnionNodes(tris[t], tris[t + 1]);
                                UnionNodes(tris[t + 1], tris[t + 2]);
                            }

                            var compBounds = new Dictionary<int, Bounds>();
                            for (int i = 0; i < n; i++)
                            {
                                int r = FindRoot(i);
                                Vector3 wp = mf.transform.TransformPoint(verts[i]);
                                if (!compBounds.TryGetValue(r, out var cb)) compBounds[r] = new Bounds(wp, Vector3.zero);
                                else { cb.Encapsulate(wp); compBounds[r] = cb; }
                            }

                            // Merge nearby connected trunk + branch components of the same tree (within 5.5m XZ)
                            var clusters = new List<Bounds>();
                            foreach (var cb in compBounds.Values)
                            {
                                bool merged = false;
                                for (int k = 0; k < clusters.Count; k++)
                                {
                                    if (Vector2.Distance(new Vector2(clusters[k].center.x, clusters[k].center.z), new Vector2(cb.center.x, cb.center.z)) < 5.5f)
                                    {
                                        var tb = clusters[k];
                                        tb.Encapsulate(cb);
                                        clusters[k] = tb;
                                        merged = true;
                                        break;
                                    }
                                }
                                if (!merged) clusters.Add(cb);
                            }

                            foreach (var tb in clusters)
                            {
                                if (tb.size.y < 5.5f) continue;
                                Vector3 pos = new Vector3(tb.center.x, tb.min.y - 0.15f, tb.center.z);
                                // Keep Wedding House yard strictly clear
                                if (pos.x > -17f && pos.x < 21f && pos.z > -6f && pos.z < 47f) continue;

                                var dedup = new Vector2Int(Mathf.RoundToInt(pos.x * 0.5f), Mathf.RoundToInt(pos.z * 0.5f));
                                if (!seenTreePos.Add(dedup)) continue;

                                float origFullH = Mathf.Clamp(tb.size.y * 1.28f, 14f, 126f);
                                float scaleY = (origFullH / UnitTreeHeight) * Random.Range(0.94f, 1.06f);
                                float scaleXZ = scaleY * Random.Range(0.76f, 0.94f);
                                float yaw = Random.Range(0f, 360f);

                                var cellKey = new Vector2Int(Mathf.FloorToInt(pos.x / 320f), Mathf.FloorToInt(pos.z / 320f));
                                if (!batchCells.TryGetValue(cellKey, out var bucket))
                                {
                                    bucket = (new List<Vector3>(), new List<Vector3>());
                                    batchCells[cellKey] = bucket;
                                }
                                bucket.pos.Add(pos);
                                bucket.rs.Add(new Vector3(yaw, scaleXZ, scaleY));
                                batchTreesConverted++;
                            }
                        }

                        foreach (var kv in batchCells)
                        {
                            var posList = kv.Value.pos;
                            var rsList = kv.Value.rs;
                            if (posList.Count == 0) continue;

                            Vector3 min = posList[0], max = posList[0];
                            for (int k = 1; k < posList.Count; k++)
                            {
                                min = Vector3.Min(min, posList[k]);
                                max = Vector3.Max(max, posList[k]);
                            }
                            Vector3 mid = (min + max) * 0.5f;
                            float radius = Vector3.Distance(min, max) * 0.5f + 45f;

                            var cellGo = new GameObject($"Instanced Village Tree Cell [{kv.Key.x},{kv.Key.y}] ({posList.Count} trees)");
                            cellGo.transform.SetParent(instRoot, false);
                            cellGo.transform.position = mid;
                            cellGo.layer = 0;

                            var comp = cellGo.AddComponent<InstancedForestTrees>();
                            comp.treeMesh = sharedTreeMesh;
                            comp.barkMaterial = barkMat;
                            comp.leafMaterial = leafMat;
                            comp.positions = posList.ToArray();
                            comp.rotScale = rsList.ToArray();
                            comp.cellCenter = mid;
                            comp.cellRadius = radius;
                            comp.playDrawDistance = 580f;
                            comp.editDrawDistance = 950f;
                            comp.shadowDrawDistance = 58f;
                            EditorUtility.SetDirty(cellGo);
                            cellCount++;
                            instancedTotal += posList.Count;
                        }

                        // Remove the replaced old baked tree trunk & Mango-leaf batches from 09 RENDER BATCHES
                        foreach (var mf in confirmedTreeWood)
                        {
                            if (mf && mf.gameObject) { UnityEngine.Object.DestroyImmediate(mf.gameObject); batchObjectsRemoved++; }
                        }
                        foreach (var mg in mangoBatchGos)
                        {
                            if (mg) { UnityEngine.Object.DestroyImmediate(mg); batchObjectsRemoved++; }
                        }
                    }
                }

                // 5. Dense GPU-instanced filler trees across the open grass around the village basin & east hillside
                //    (reuses the EXACT same shared realistic tree mesh, varying only size & rotation, keeping house/yard/road surface clear!)
                int villageDensityAdded = VillageTreePopulator.Populate(village.transform, InstancedRootName, sharedTreeMesh, barkMat, leafMat);
                instancedTotal += villageDensityAdded;

                return $"REALISTIC_FOREST_UPGRADED sharedTris={sharedTreeMesh.triangles.Length / 3} individualReplaced={replacedIndividual} instancedTrees={instancedTotal} batchTreesConverted={batchTreesConverted} batchObjectsRemoved={batchObjectsRemoved} villageDensityAdded={villageDensityAdded} cells={cellCount} chunksRemoved={chunkFilters.Count}";
            }
            finally
            {
                Random.state = prevRand;
            }
        }
    }
}
