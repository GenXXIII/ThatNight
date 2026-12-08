using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThatNight.ChapterOne
{
    /// <summary>
    /// Handles authentic Cambodian rural wedding (រោងការ) daytime-to-evening marquee transformation:
    /// - Daytime (Dawn / Morning / Afternoon):
    ///     Shows 'Right hair cutting ceremony zone - Gaat Sah' (Pinpeat traditional music ensemble,
    ///     Gaat Sah hair-cutting stage + 8 stage chairs + floral canopy, and all 45 audience chairs in front of the stage).
    /// - Evening &amp; Night (EveningWarm / NightHorror):
    ///     Removes the Pinpeat music ensemble, the ceremony stage, and all 45 chairs in front of the stage,
    ///     and places the towering Cambodian Wedding Bass &amp; Sound System (ធុងបាសការ — dual-18" subwoofers,
    ///     horn PA stacks, power-amp rack &amp; mixer table) right at the removed stage spot facing the open dance floor!
    /// </summary>
    public static class WeddingEveningStageSwap
    {
        const string CeremonyZoneName = "Right hair cutting ceremony zone - Gaat Sah";
        const string BatchRootName    = "09 RENDER BATCHES - generated performance geometry";
        const string BassRigName      = "Evening Wedding Bass System - Thung Bass";

        // Exact spot where the Gaat Sah ceremony stage stood (x = 13.20), set cleanly at the back of the cleared dance floor
        public static readonly Vector3 EveningBassStageOrigin = new(13.20f, 20.88f, 1.85f);

        static GameObject cachedCeremonyZone;
        static GameObject cachedBassRig;
        static Light cachedBassStageWash;
        static readonly List<Material> runtimeMats = new();

        public static void ApplyForAtmosphere(AtmosphereStage stage)
        {
            bool isEveningOrNight = (stage == AtmosphereStage.EveningWarm || stage == AtmosphereStage.NightHorror);

            var ceremonyZone = FindCeremonyZone();
            if (ceremonyZone != null)
            {
                // If static render batches still include the ceremony zone (before SpatialRenderBatcher.Rebuild runs),
                // restore individual authored renderers once so hiding the ceremony zone removes every mesh cleanly!
                if (Application.isPlaying && ceremonyZone.GetComponentInChildren<RenderBatchSource>(true) != null)
                    UnbatchSceneRenderSourcesRuntime();

                if (ceremonyZone.activeSelf == isEveningOrNight)
                    ceremonyZone.SetActive(!isEveningOrNight);
            }

            if (!Application.isPlaying)
                return;

            if (isEveningOrNight)
            {
                var bassRig = EnsureEveningBassRig();
                if (bassRig && !bassRig.activeSelf)
                    bassRig.SetActive(true);
                if (cachedBassStageWash)
                {
                    cachedBassStageWash.intensity = stage == AtmosphereStage.EveningWarm ? 1.25f : 0.28f;
                    cachedBassStageWash.color = stage == AtmosphereStage.EveningWarm
                        ? new Color(1.0f, 0.78f, 0.44f)
                        : new Color(0.45f, 0.62f, 0.84f);
                }
            }
            else if (cachedBassRig != null && cachedBassRig.activeSelf)
            {
                cachedBassRig.SetActive(false);
            }
        }

        static GameObject FindCeremonyZone()
        {
            if (cachedCeremonyZone != null) return cachedCeremonyZone;
            var weddingRoot = GameObject.Find("02 WEDDING - full marquee with seating dance and catering");
            if (weddingRoot != null)
            {
                var tr = FindChildRecursive(weddingRoot.transform, CeremonyZoneName);
                if (tr != null)
                {
                    cachedCeremonyZone = tr.gameObject;
                    return cachedCeremonyZone;
                }
            }
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, CeremonyZoneName, StringComparison.OrdinalIgnoreCase))
                {
                    cachedCeremonyZone = all[i].gameObject;
                    return cachedCeremonyZone;
                }
            }
            return null;
        }

        static Transform FindChildRecursive(Transform parent, string exactName)
        {
            if (string.Equals(parent.name, exactName, StringComparison.OrdinalIgnoreCase))
                return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        static void UnbatchSceneRenderSourcesRuntime()
        {
            var batchRoot = GameObject.Find(BatchRootName);
            if (batchRoot != null)
                batchRoot.SetActive(false);

            var markers = UnityEngine.Object.FindObjectsByType<RenderBatchSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < markers.Length; i++)
            {
                if (!markers[i]) continue;
                var mr = markers[i].GetComponent<MeshRenderer>();
                if (mr) mr.enabled = true;
                UnityEngine.Object.Destroy(markers[i]);
            }
        }

        static GameObject EnsureEveningBassRig()
        {
            if (cachedBassRig != null) return cachedBassRig;

            var weddingRoot = GameObject.Find("02 WEDDING - full marquee with seating dance and catering");
            cachedBassRig = new GameObject(BassRigName);
            if (weddingRoot != null)
                cachedBassRig.transform.SetParent(weddingRoot.transform, true);

            // Placed right at the removed stage spot facing South (-Z, 180 deg) toward the open dance floor!
            float gy = SiteLayout.HillHeight(EveningBassStageOrigin.x, EveningBassStageOrigin.z);
            cachedBassRig.transform.SetPositionAndRotation(
                new Vector3(EveningBassStageOrigin.x, gy, EveningBassStageOrigin.z),
                Quaternion.Euler(0f, 180f, 0f));

            Texture2D woodCol   = Resources.Load<Texture2D>("RemasterPBR/Planks037A_Color");
            Texture2D woodNorm  = Resources.Load<Texture2D>("RemasterPBR/Planks037A_Normal");
            Texture2D metalCol  = Resources.Load<Texture2D>("RemasterPBR/Metal033_Color");
            Texture2D metalNorm = Resources.Load<Texture2D>("RemasterPBR/Metal033_Normal");
            Texture2D fabCol    = Resources.Load<Texture2D>("RemasterPBR/Fabric035_Color");
            Texture2D fabNorm   = Resources.Load<Texture2D>("RemasterPBR/Fabric035_Normal");

            Material cabBlack   = CreatePbrMat("BassCabinetBlack",  new Color(0.11f, 0.115f, 0.125f), 0.24f, 0.14f, woodCol, woodNorm, 0.55f, Vector2.one * 2f);
            Material grilleDark = CreatePbrMat("BassGrilleSteel",   new Color(0.07f, 0.075f, 0.085f), 0.46f, 0.65f, metalCol, metalNorm, 0.70f, Vector2.one * 4f);
            Material coneMat    = CreatePbrMat("WooferConeCharcoal",new Color(0.15f, 0.155f, 0.165f), 0.26f, 0.08f, fabCol, fabNorm, 0.40f, Vector2.one * 2f);
            Material dustCapMat = CreatePbrMat("WooferDustCap",     new Color(0.56f, 0.58f, 0.62f),   0.74f, 0.82f, metalCol, metalNorm, 0.30f, Vector2.one * 2f);
            Material trimSteel  = CreatePbrMat("HardwareSteel",     new Color(0.28f, 0.30f, 0.33f),   0.64f, 0.78f, metalCol, metalNorm, 0.45f, Vector2.one * 2f);
            Material riserWood  = CreatePbrMat("SoundRiserPlanks",  new Color(0.34f, 0.23f, 0.14f),   0.22f, 0.0f,  woodCol, woodNorm, 0.80f, Vector2.one * 3f);
            Material tableCloth = CreatePbrMat("MixerTableCloth",   new Color(0.42f, 0.10f, 0.14f),   0.26f, 0.04f, fabCol, fabNorm, 0.72f, Vector2.one * 3f);
            Material strapOrange= CreatePbrMat("TieDownStrap",      new Color(0.76f, 0.34f, 0.10f),   0.24f, 0.0f,  fabCol, fabNorm, 0.60f, Vector2.one * 4f);
            Material ledGreen   = CreateEmissiveMat("AmpLedGreen", new Color(0.20f, 0.90f, 0.38f), 1.45f);
            Material ledAmber   = CreateEmissiveMat("AmpLedAmber", new Color(0.95f, 0.68f, 0.18f), 1.35f);
            Material ledRed     = CreateEmissiveMat("AmpLedRed",   new Color(0.92f, 0.22f, 0.18f), 1.45f);

            Transform root = cachedBassRig.transform;

            // 1. Low timber pallet riser keeping heavy subwoofer stacks & amp rack off the ground (4.50m x 0.14m x 1.38m)
            var riser = AddBox(root, "WoodenSoundRiserPlatform", new Vector3(0f, 0.07f, 0f), new Vector3(4.50f, 0.14f, 1.38f), riserWood, withCollider: true);
            AddBox(root, "RiserFrontTrim", new Vector3(0f, 0.07f, 0.695f), new Vector3(4.52f, 0.13f, 0.025f), trimSteel);

            // 2. Left & Right Towering Cambodian Wedding Bass Stacks ("ធុងបាសការ")
            BuildCambodianBassTower(root, "LeftBassTower",  new Vector3(-1.48f, 0.14f, 0.04f), -5f, cabBlack, grilleDark, coneMat, dustCapMat, trimSteel, strapOrange);
            BuildCambodianBassTower(root, "RightBassTower", new Vector3( 1.48f, 0.14f, 0.04f),  5f, cabBlack, grilleDark, coneMat, dustCapMat, trimSteel, strapOrange);

            // 3. Center Power Amplifier Flight-Case Rack & Live Sound Mixer Table
            BuildCenterAmpAndMixerDesk(root, new Vector3(0f, 0.14f, -0.04f), cabBlack, trimSteel, tableCloth, ledGreen, ledAmber, ledRed);

            // 4. Warm Festive Sound-Stage Wash Light
            var lightGo = new GameObject("BassStageWarmWash");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.95f, 1.15f);
            cachedBassStageWash = lightGo.AddComponent<Light>();
            cachedBassStageWash.type = LightType.Point;
            cachedBassStageWash.color = new Color(1.0f, 0.78f, 0.44f);
            cachedBassStageWash.intensity = 1.25f;
            cachedBassStageWash.range = 10.5f;
            cachedBassStageWash.shadows = LightShadows.None;

            return cachedBassRig;
        }

        static void BuildCambodianBassTower(
            Transform parent, string name, Vector3 localOrigin, float toeInYaw,
            Material cabBlack, Material grilleDark, Material coneMat, Material dustCapMat, Material trimSteel, Material strapMat)
        {
            var tower = new GameObject(name).transform;
            tower.SetParent(parent, false);
            tower.localPosition = localOrigin;
            tower.localRotation = Quaternion.Euler(0f, toeInYaw, 0f);

            // Single clean compound collider per speaker stack so players/NPCs never clip through
            var colGo = new GameObject("StackCollider");
            colGo.transform.SetParent(tower, false);
            colGo.transform.localPosition = new Vector3(0f, 1.22f, 0f);
            var boxCol = colGo.AddComponent<BoxCollider>();
            boxCol.size = new Vector3(1.48f, 2.44f, 0.78f);

            // Bottom Row: Twin Side-by-Side Dual-18" Subwoofer Bass Bins (total width 1.46m, height 1.12m, depth 0.76m)
            float[] subX = { -0.37f, 0.37f };
            for (int s = 0; s < 2; s++)
            {
                float sx = subX[s];
                AddBox(tower, $"SubBin_{s}", new Vector3(sx, 0.56f, 0f), new Vector3(0.71f, 1.12f, 0.76f), cabBlack);
                AddBox(tower, $"SubGrille_{s}", new Vector3(sx, 0.58f, 0.372f), new Vector3(0.63f, 0.94f, 0.022f), grilleDark);
                // Bottom bass-reflex port slot
                AddBox(tower, $"SubPort_{s}", new Vector3(sx, 0.075f, 0.375f), new Vector3(0.56f, 0.055f, 0.024f), trimSteel);
                // Side recessed handles
                AddBox(tower, $"SubHandleL_{s}", new Vector3(sx - 0.358f, 0.62f, 0f), new Vector3(0.015f, 0.18f, 0.12f), trimSteel);
                AddBox(tower, $"SubHandleR_{s}", new Vector3(sx + 0.358f, 0.62f, 0f), new Vector3(0.015f, 0.18f, 0.12f), trimSteel);

                // Dual 18-inch sculpted concave woofer cones stacked vertically inside each Bass Bin!
                float[] wy = { 0.34f, 0.80f };
                for (int w = 0; w < 2; w++)
                    AddWooferCone(tower, $"Woofer18_{s}_{w}", new Vector3(sx, wy[w], 0.390f), 1.0f, coneMat);
            }

            // Middle & Upper Stacked Line-Array / Horn Mid-High PA Cabinets (2 wide horizontal cabinets stacked on top of the subs!)
            for (int h = 0; h < 2; h++)
            {
                float cy = 1.12f + 0.31f + h * 0.62f;
                var midCab = new GameObject($"MidHighArrayCab_{h}").transform;
                midCab.SetParent(tower, false);
                midCab.localPosition = new Vector3(0f, cy, -0.02f);
                midCab.localRotation = Quaternion.Euler(h == 1 ? 5.5f : 2.5f, 0f, 0f); // Slight downward concert splay toward dancers!

                AddBox(midCab, "Body", Vector3.zero, new Vector3(1.38f, 0.59f, 0.58f), cabBlack);
                AddBox(midCab, "FrontGrille", new Vector3(0f, 0f, 0.284f), new Vector3(1.28f, 0.51f, 0.020f), grilleDark);
                AddBox(midCab, "CenterHornFlare", new Vector3(0f, 0f, 0.296f), new Vector3(0.32f, 0.38f, 0.018f), trimSteel);
                AddWooferCone(midCab, "MidDriverL", new Vector3(-0.40f, 0f, 0.298f), 0.80f, coneMat);
                AddWooferCone(midCab, "MidDriverR", new Vector3( 0.40f, 0f, 0.298f), 0.80f, coneMat);
            }

            // Classic Cambodian outdoor sound-rig orange ratchet tie-down strap securing the tall speaker stack
            AddBox(tower, "RatchetStrapTop",  new Vector3(0f, 2.37f, -0.02f), new Vector3(1.40f, 0.018f, 0.59f), strapMat);
            AddBox(tower, "RatchetStrapSideL",new Vector3(-0.71f, 1.19f, -0.02f), new Vector3(0.018f, 2.36f, 0.042f), strapMat);
            AddBox(tower, "RatchetStrapSideR",new Vector3( 0.71f, 1.19f, -0.02f), new Vector3(0.018f, 2.36f, 0.042f), strapMat);
        }

        static void BuildCenterAmpAndMixerDesk(
            Transform parent, Vector3 localOrigin,
            Material cabBlack, Material trimSteel, Material tableCloth, Material ledGreen, Material ledAmber, Material ledRed)
        {
            var desk = new GameObject("CenterAmpAndMixerDesk").transform;
            desk.SetParent(parent, false);
            desk.localPosition = localOrigin;

            // Draped control table (1.26m x 0.76m x 0.64m)
            AddBox(desk, "DrapedControlTable", new Vector3(0f, 0.38f, 0f), new Vector3(1.26f, 0.76f, 0.64f), tableCloth, withCollider: true);

            // Right side on table: Heavy 3-unit Power Amplifier Flight Rack
            var rack = new GameObject("PowerAmpFlightRack").transform;
            rack.SetParent(desk, false);
            rack.localPosition = new Vector3(-0.31f, 0.76f, -0.02f);
            AddBox(rack, "FlightCase", new Vector3(0f, 0.24f, 0f), new Vector3(0.52f, 0.48f, 0.50f), cabBlack);
            AddBox(rack, "RackRailsL", new Vector3(-0.24f, 0.24f, 0.252f), new Vector3(0.025f, 0.46f, 0.012f), trimSteel);
            AddBox(rack, "RackRailsR", new Vector3( 0.24f, 0.24f, 0.252f), new Vector3(0.025f, 0.46f, 0.012f), trimSteel);
            for (int u = 0; u < 3; u++)
            {
                float ay = 0.09f + u * 0.145f;
                AddBox(rack, $"AmpFaceplate_{u}", new Vector3(0f, ay, 0.254f), new Vector3(0.45f, 0.12f, 0.014f), trimSteel);
                AddBox(rack, $"AmpLedL_{u}", new Vector3(-0.08f, ay, 0.264f), new Vector3(0.024f, 0.018f, 0.008f), ledGreen);
                AddBox(rack, $"AmpLedR_{u}", new Vector3( 0.08f, ay, 0.264f), new Vector3(0.024f, 0.018f, 0.008f), u == 1 ? ledAmber : ledGreen);
                AddBox(rack, $"AmpPwr_{u}",  new Vector3( 0.18f, ay, 0.264f), new Vector3(0.016f, 0.022f, 0.008f), ledRed);
            }

            // Left side on table: Angled 16-Channel Live Sound Mixing Console
            var mixer = new GameObject("LiveSoundMixerConsole").transform;
            mixer.SetParent(desk, false);
            mixer.localPosition = new Vector3(0.30f, 0.81f, 0.02f);
            mixer.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            AddBox(mixer, "MixerChassis", Vector3.zero, new Vector3(0.52f, 0.08f, 0.42f), cabBlack);
            AddBox(mixer, "FaderBank", new Vector3(0f, 0.044f, 0.08f), new Vector3(0.44f, 0.012f, 0.16f), trimSteel);
            AddBox(mixer, "MeterBridgeLed1", new Vector3(0.14f, 0.048f, -0.12f), new Vector3(0.09f, 0.012f, 0.02f), ledGreen);
            AddBox(mixer, "MeterBridgeLed2", new Vector3(0.02f, 0.048f, -0.12f), new Vector3(0.06f, 0.012f, 0.02f), ledAmber);
        }

        static Material CreatePbrMat(string name, Color col, float smoothness, float metallic, Texture2D albedo, Texture2D normal, float bumpScale, Vector2 tiling)
        {
            var m = CreateMat(name, col, smoothness, metallic);
            if (albedo) { m.mainTexture = albedo; m.mainTextureScale = tiling; }
            if (normal) { m.SetTexture("_BumpMap", normal); m.SetTextureScale("_BumpMap", tiling); m.SetFloat("_BumpScale", bumpScale); m.EnableKeyword("_NORMALMAP"); }
            return m;
        }

        static void AddWooferCone(Transform parent, string name, Vector3 localPos, float scale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = KhmerMeshLibrary.SculptedConcaveWoofer();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Material CreateMat(string name, Color col, float smoothness, float metallic)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = col };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            runtimeMats.Add(m);
            return m;
        }

        static Material CreateEmissiveMat(string name, Color col, float intensity)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = col };
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * intensity);
            runtimeMats.Add(m);
            return m;
        }

        static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool withCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!withCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col) UnityEngine.Object.Destroy(col);
            }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            return go;
        }

        static void AddDisc(Transform parent, string name, Vector3 localPos, float radius, float thickness, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(radius * 2f, thickness * 0.5f, radius * 2f);
            var col = go.GetComponent<Collider>();
            if (col) UnityEngine.Object.Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void AddSphere(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col) UnityEngine.Object.Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
