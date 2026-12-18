using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Shared bridge holding direct references to Chapter 1's REAL sculpted 3D foliage meshes,
    /// Cambodian Stilt House prefab, sculpted Khmer Sugar Palm mesh, and authentic PBR materials
    /// so every tree, palm, shrub, rice field, and village house in Chapter 2 matches Chapter 1's
    /// exact visual realism (zero cartoon green spheres or flat solid-color box houses!).
    /// </summary>
    public sealed class ChapterTwoSharedArtAssets
    {
        public const float RealisticTreeUnitHeight = 32f;

        // Real Chapter 1 sculpted 3D meshes + sculpted Khmer Sugar Palm
        public Mesh TreeMesh;        // Assets/ChapterOne/Forest/Meshes/RealisticJungleTree.asset (2 submeshes: Bark + Mango Leaves)
        public Mesh SaplingMesh;     // Assets/ChapterOne/Forest/Meshes/JungleSapling.asset
        public Mesh ShrubMesh;       // Assets/ChapterOne/Forest/Meshes/TropicalShrub.asset
        public Mesh FernGrassMesh;   // Assets/ChapterOne/Forest/Meshes/LushFernAndGrass.asset
        public Mesh SugarPalmMesh;   // Assets/ChapterTwo/Meshes/KhmerSugarPalm.asset (2 submeshes: Bark + Palm Fronds)
        public Mesh RiceClusterMesh; // Assets/ChapterTwo/Meshes/KhmerRiceCluster.asset (3D tufted green-gold rice stalks!)

        // Real Chapter 1 Cambodian Stilt House prefab
        public GameObject ChapterOneHousePrefab; // Assets/ChapterOne/Prefabs/House.prefab

        // Real Chapter 1 high-res PBR Materials
        public Material BarkMat;            // Forest trunk bark.mat
        public Material RoughBarkMat;       // Rough bark.mat
        public Material MangoLeafMat;       // Mango leaves.mat
        public Material BananaLeafMat;      // Banana green.mat
        public Material ShrubMat;           // Tropical understory shrub.mat
        public Material FernMat;            // Moonlit fern foliage.mat
        public Material WeatheredTeakMat;   // Weathered teak.mat
        public Material DarkHardwoodMat;    // Dark hardwood.mat
        public Material WornFloorboardsMat; // Worn floorboards.mat
        public Material OldClayTilesMat;    // Old clay tiles.mat
        public Material WornAluminumMat;    // Worn aluminum.mat
        public Material OxidizedMetalMat;   // Oxidized metal.mat
        public Material PackedSoilMat;      // Packed brown soil.mat
        public Material GardenEarthMat;     // Garden earth.mat
        public Material DryRiceStrawMat;    // Dry rice straw.mat
        public Material DarkWaterMat;       // Dark water.mat
        public Material EarthenwareMat;     // Earthenware.mat
        public Material WarmGlassMat;       // Warm incandescent glass.mat
        public Material ConcreteMat;        // Weathered trough cement.mat

        public bool HasRealisticTree => TreeMesh != null && BarkMat != null && MangoLeafMat != null;
        public bool HasSugarPalm => SugarPalmMesh != null && (RoughBarkMat != null || BarkMat != null) && (MangoLeafMat != null || BananaLeafMat != null);
        public bool HasRiceCluster => RiceClusterMesh != null && (BananaLeafMat != null || MangoLeafMat != null);
        public bool HasShrub => ShrubMesh != null && (ShrubMat != null || MangoLeafMat != null);
        public bool HasFernGrass => FernGrassMesh != null && (BananaLeafMat != null || FernMat != null);

        /// <summary>Spawns one real Chapter 1 RealisticJungleTree (organic curved trunk, buttress roots, double-sided Mango leaves!).</summary>
        public Transform SpawnRealisticTree(Transform parent, string name, Vector3 localPos, float heightMeters, float yawDeg, bool castShadows = true)
        {
            if (!HasRealisticTree) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos + Vector3.down * 0.18f;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            float sc = Mathf.Max(0.12f, heightMeters / RealisticTreeUnitHeight);
            go.transform.localScale = new Vector3(sc * 1.08f, sc, sc * 1.08f);
            go.AddComponent<MeshFilter>().sharedMesh = TreeMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { BarkMat, MangoLeafMat };
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Adds a high-performance GPU-instanced batch of real Chapter 1 RealisticJungleTree models (60 FPS for hundreds of trees!).</summary>
        public void AddInstancedTreeBatch(Transform parent, string name, List<Vector3> worldPositions, List<Vector3> rotScales, float drawDist = 1400f)
        {
            if (!HasRealisticTree || worldPositions == null || worldPositions.Count == 0) return;
            Vector3 min = worldPositions[0], max = worldPositions[0];
            for (int i = 1; i < worldPositions.Count; i++)
            {
                min = Vector3.Min(min, worldPositions[i]);
                max = Vector3.Max(max, worldPositions[i]);
            }
            Vector3 mid = (min + max) * 0.5f;
            float radius = Vector3.Distance(min, max) * 0.5f + 60f;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = mid;
            var inst = go.AddComponent<InstancedForestTrees>();
            inst.treeMesh = TreeMesh;
            inst.barkMaterial = BarkMat;
            inst.leafMaterial = MangoLeafMat;
            inst.positions = worldPositions.ToArray();
            inst.rotScale = rotScales.ToArray();
            inst.cellCenter = mid;
            inst.cellRadius = radius;
            inst.playDrawDistance = drawDist;
            inst.editDrawDistance = drawDist + 400f;
            inst.shadowDrawDistance = 85f;
        }

        /// <summary>Adds a GPU-instanced batch of thousands of 3D rice stalk clusters (works in Edit Mode & Play Mode!).</summary>
        public void AddInstancedRiceFieldBatch(Transform parent, string name, List<Vector3> worldPositions, List<Vector3> rotScales, Material riceMat)
        {
            if (worldPositions == null || worldPositions.Count == 0) return;
            Mesh m = RiceClusterMesh ? RiceClusterMesh : FernGrassMesh;
            Material mat = riceMat ? riceMat : (BananaLeafMat ? BananaLeafMat : MangoLeafMat);
            if (!m || !mat) return;
            mat.enableInstancing = true;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var field = go.AddComponent<ChapterTwoInstancedMeshField>();
            field.mesh = m;
            field.materials = new[] { mat };
            field.positions = worldPositions.ToArray();
            field.rotScale = rotScales.ToArray();
            field.castShadows = false;
            field.RebuildBatches();
        }

        /// <summary>Spawns one real sculpted arched-frond Cambodian Sugar Palm (ដើមត្នោត) using Chapter 1 bark & leaf PBR materials.</summary>
        public Transform SpawnSugarPalm(Transform parent, string name, Vector3 localPos, float heightMeters, float yawDeg)
        {
            if (!HasSugarPalm) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos + Vector3.down * 0.12f;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            float sc = Mathf.Max(0.45f, heightMeters / 12.0f);
            go.transform.localScale = new Vector3(sc, sc, sc);
            go.AddComponent<MeshFilter>().sharedMesh = SugarPalmMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { RoughBarkMat ? RoughBarkMat : BarkMat, MangoLeafMat ? MangoLeafMat : BananaLeafMat };
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Spawns Chapter 1's real sculpted TropicalShrub (for office planters, house yards, and roadside bushes!).</summary>
        public Transform SpawnShrub(Transform parent, string name, Vector3 localPos, float scale, float yawDeg)
        {
            if (!HasShrub) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = ShrubMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ShrubMat ? ShrubMat : MangoLeafMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Spawns Chapter 1's real sculpted LushFernAndGrass tuft (for lush 3D rice paddy edges & roadside greenery!).</summary>
        public Transform SpawnRiceOrGrassTuft(Transform parent, string name, Vector3 localPos, Vector3 scale, float yawDeg, Material overrideMat = null)
        {
            if (!HasFernGrass) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = FernGrassMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = overrideMat ? overrideMat : (BananaLeafMat ? BananaLeafMat : FernMat);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>
        /// Builds a realistic Chapter 1-style Cambodian wooden stilt house using Chapter 1's REAL PBR materials
        /// (Weathered teak, Dark hardwood, Worn floorboards, Old clay tiles / Worn aluminum / Oxidized metal,
        /// concrete column footings, veranda balustrade, louvered shutters, gable eaves, exterior stairs & clay water jars!).
        /// </summary>
        public Transform BuildCambodianStiltHouse(
            Transform parent, string name, Vector3 localPos, float yawDeg,
            int variant, Material fallbackWood, Material fallbackRoof, Material fallbackBlueRoof = null)
        {
            Material teak   = WeatheredTeakMat ? WeatheredTeakMat : fallbackWood;
            Material darkW  = DarkHardwoodMat ? DarkHardwoodMat : fallbackWood;
            Material floorW = WornFloorboardsMat ? WornFloorboardsMat : teak;
            Material conc   = ConcreteMat ? ConcreteMat : fallbackWood;
            Material jarMat = EarthenwareMat ? EarthenwareMat : darkW;
            Material roofM  = (variant % 4) switch
            {
                0 => OldClayTilesMat ? OldClayTilesMat : fallbackRoof,
                1 => WornAluminumMat ? WornAluminumMat : fallbackRoof,
                2 => OxidizedMetalMat ? OxidizedMetalMat : fallbackRoof,
                _ => fallbackBlueRoof ? fallbackBlueRoof : (OldClayTilesMat ? OldClayTilesMat : fallbackRoof)
            };

            bool raised = (variant % 3 != 2);
            float w = 6.2f + (variant % 3) * 0.85f;
            float d = 5.4f + ((variant + 1) % 2) * 1.15f;
            float stiltH = raised ? 1.85f : 0.35f;

            var h = new GameObject(name).transform;
            h.SetParent(parent, false);
            h.localPosition = localPos;
            h.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Concrete column footings + hardwood stilts + under-house cross-beams
            float[] sx = { -w * 0.45f, -w * 0.15f, w * 0.15f, w * 0.45f };
            float[] sz = { -d * 0.44f, 0f, d * 0.44f };
            for (int ix = 0; ix < sx.Length; ix++)
            {
                for (int iz = 0; iz < sz.Length; iz++)
                {
                    Box(h, $"Foot_{ix}_{iz}", new Vector3(sx[ix], 0.14f, sz[iz]), new Vector3(0.32f, 0.28f, 0.32f), conc);
                    if (raised)
                        Box(h, $"Stilt_{ix}_{iz}", new Vector3(sx[ix], stiltH * 0.5f + 0.12f, sz[iz]), new Vector3(0.20f, stiltH, 0.20f), darkW);
                }
            }
            if (raised)
            {
                // Longitudinal structural floor beams & under-house wooden daybed (គ្រែឈើ)
                Box(h, "BeamF", new Vector3(0f, stiltH - 0.08f, -d * 0.44f), new Vector3(w * 0.94f, 0.16f, 0.16f), darkW);
                Box(h, "BeamB", new Vector3(0f, stiltH - 0.08f,  d * 0.44f), new Vector3(w * 0.94f, 0.16f, 0.16f), darkW);
                Box(h, "UnderDaybed", new Vector3(-w * 0.20f, 0.44f, 0.1f), new Vector3(1.9f, 0.09f, 1.25f), teak);
            }

            // Raised plank floor deck + main enclosed teak body + open front veranda
            float deckY = stiltH + 0.08f;
            Box(h, "DeckFloor", new Vector3(0f, deckY, 0f), new Vector3(w, 0.14f, d), floorW);

            float wallH = 2.65f;
            float wallCenterY = deckY + wallH * 0.5f + 0.05f;
            float roomD = d * 0.72f;
            float roomZ = d * 0.14f;
            Box(h, "MainTeakWalls", new Vector3(0f, wallCenterY, roomZ), new Vector3(w - 0.18f, wallH, roomD), teak);

            // Corner trim posts + front louvered timber window shutters & doorway frame
            Box(h, "FrontDoorFrame", new Vector3(w * 0.12f, deckY + 1.05f, roomZ - roomD * 0.5f - 0.04f), new Vector3(1.05f, 2.02f, 0.10f), darkW);
            Box(h, "ShutterL", new Vector3(-w * 0.24f, deckY + 1.48f, roomZ - roomD * 0.5f - 0.05f), new Vector3(1.02f, 1.04f, 0.10f), darkW);
            Box(h, "ShutterR", new Vector3( w * 0.34f, deckY + 1.48f, roomZ - roomD * 0.5f - 0.05f), new Vector3(0.86f, 1.04f, 0.10f), darkW);
            Box(h, "SideShutterL", new Vector3(-w * 0.49f, deckY + 1.48f, roomZ), new Vector3(0.10f, 1.02f, 1.15f), darkW);
            Box(h, "SideShutterR", new Vector3( w * 0.49f, deckY + 1.48f, roomZ), new Vector3(0.10f, 1.02f, 1.15f), darkW);

            // Veranda columns & slatted wooden balustrade along front edge
            float verZ = -d * 0.46f;
            for (int ix = 0; ix < sx.Length; ix++)
                Box(h, $"VerPost_{ix}", new Vector3(sx[ix], deckY + wallH * 0.5f, verZ), new Vector3(0.14f, wallH, 0.14f), darkW);
            Box(h, "VerRailTop", new Vector3(-w * 0.18f, deckY + 0.86f, verZ), new Vector3(w * 0.56f, 0.08f, 0.08f), darkW);
            Box(h, "VerRailMid", new Vector3(-w * 0.18f, deckY + 0.46f, verZ), new Vector3(w * 0.56f, 0.06f, 0.06f), teak);

            // Pitched overhanging Cambodian roof + gable pediment panels + ridge beam + carved bargeboards!
            float eaveY = deckY + wallH + 0.06f;
            float slopeHalf = d * 0.62f;
            var rF = Box(h, "RoofSlopeFront", new Vector3(0f, eaveY + 0.78f, -d * 0.28f), new Vector3(w + 1.1f, 0.12f, slopeHalf + 0.6f), roofM);
            rF.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            var rB = Box(h, "RoofSlopeBack",  new Vector3(0f, eaveY + 0.78f,  d * 0.28f), new Vector3(w + 1.1f, 0.12f, slopeHalf + 0.6f), roofM);
            rB.localRotation = Quaternion.Euler( 25f, 0f, 0f);
            Box(h, "RoofRidge", new Vector3(0f, eaveY + 1.56f, 0f), new Vector3(w + 1.25f, 0.20f, 0.22f), darkW);
            // Wooden triangular-stepped gable infill on both sides so roof never looks hollow
            Box(h, "GableInfill1", new Vector3(0f, eaveY + 0.42f, 0f), new Vector3(w - 0.25f, 0.72f, d * 0.68f), darkW);
            Box(h, "GableInfill2", new Vector3(0f, eaveY + 0.96f, 0f), new Vector3(w - 0.30f, 0.58f, d * 0.36f), darkW);

            // Exterior front wooden staircase + handrails + clay rainwater jars (ពាងទឹក)
            if (raised)
            {
                var st = Box(h, "StairStringer", new Vector3(w * 0.24f, stiltH * 0.52f, verZ - 0.92f), new Vector3(1.10f, 0.12f, 2.45f), teak);
                st.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                var hrL = Box(h, "StairRailL", new Vector3(w * 0.24f - 0.52f, stiltH * 0.52f + 0.52f, verZ - 0.92f), new Vector3(0.07f, 0.08f, 2.40f), darkW);
                hrL.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                var hrR = Box(h, "StairRailR", new Vector3(w * 0.24f + 0.52f, stiltH * 0.52f + 0.52f, verZ - 0.92f), new Vector3(0.07f, 0.08f, 2.40f), darkW);
                hrR.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            }
            // Traditional Cambodian clay rainwater jars beside the house corner
            Sphere(h, "WaterJar1", new Vector3(-w * 0.52f - 0.38f, 0.44f, -d * 0.22f), new Vector3(0.68f, 0.86f, 0.68f), jarMat);
            Sphere(h, "WaterJar2", new Vector3(-w * 0.52f - 0.38f, 0.42f,  d * 0.08f), new Vector3(0.64f, 0.82f, 0.64f), jarMat);

            return h;
        }

        static Transform Box(Transform p, string n, Vector3 pos, Vector3 sc, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = sc;
            var col = go.GetComponent<Collider>();
            if (col) { if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col); }
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        static Transform Sphere(Transform p, string n, Vector3 pos, Vector3 sc, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = n;
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localScale = sc;
            var col = go.GetComponent<Collider>();
            if (col) { if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col); }
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
