using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Unified Scene View navigation toolbar and interactive Game Map panel for THAT NIGHT
    /// (supports both Chapter 1 and Chapter 2 scenes, including direct navigation to Office,
    /// Manager Office, Aunt's House, Hill Road, Spirit House, Wedding, House, Forest, and Big Tree).
    /// </summary>
    [InitializeOnLoad]
    public static class SceneNavigation
    {
        const string Key = "ThatNight.Environment.EasyNavigation";
        const string HiddenKey = "ThatNight.Environment.HiddenBackground";
        const string OverlayVisibleKey = "ThatNight.Environment.ShowSceneOverlay";
        const string OverlayExpandedKey = "ThatNight.Environment.SceneOverlayExpanded";
        const string MapOpenKey = "ThatNight.Environment.SceneMapOpen";
        static int panningView;

        static bool IsSupportedScene()
        {
            string p = SceneManager.GetActiveScene().path ?? string.Empty;
            return p.Contains("ChapterOne") || p.Contains("ChapterTwo") || p.Contains("UnderTheRoots");
        }

        static bool IsChapterTwoScene()
        {
            string p = SceneManager.GetActiveScene().path ?? string.Empty;
            return p.Contains("ChapterTwo") || p.Contains("UnderTheRoots");
        }

        static SceneNavigation()
        {
            SceneView.duringSceneGui += Draw;
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || !IsSupportedScene()) return;
                if (!SessionState.GetBool(Key + "Initialized", false))
                {
                    SessionState.SetBool(Key + "Initialized", true);
                    LitPreviewFast();
                    if (SceneManager.GetActiveScene().path.Contains("ChapterOne"))
                        FrameHouse();
                }
            };
        }

        public static bool Enabled => EditorPrefs.GetBool(Key, true);
        static bool ShowOverlay
        {
            get => EditorPrefs.GetBool(OverlayVisibleKey, true);
            set => EditorPrefs.SetBool(OverlayVisibleKey, value);
        }
        static bool Expanded
        {
            get => EditorPrefs.GetBool(OverlayExpandedKey, true);
            set => EditorPrefs.SetBool(OverlayExpandedKey, value);
        }
        static bool MapOpen
        {
            get => EditorPrefs.GetBool(MapOpenKey, true);
            set => EditorPrefs.SetBool(MapOpenKey, value);
        }

        [MenuItem("THAT NIGHT/Scene View/Toggle Quick Nav Chip")]
        public static void ToggleOverlay()
        {
            ShowOverlay = !ShowOverlay;
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Toggle Map Panel")]
        public static void ToggleMapPanel()
        {
            ShowOverlay = true;
            MapOpen = !MapOpen;
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Lit Preview (Fast)")]
        public static void LitPreviewFast()
        {
            EditorPrefs.SetBool(Key, true);
            ApplyEditorAtmosphere(nightGameLook: false);
            foreach (SceneView view in SceneView.sceneViews) Apply(view, false, 2600f, gameFog: false);
            SetBackgroundHidden(false);
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Game Look (Night Fog & Lighting)")]
        public static void GameLookPreview()
        {
            EditorPrefs.SetBool(Key, true);
            ApplyEditorAtmosphere(nightGameLook: true);
            foreach (SceneView view in SceneView.sceneViews) Apply(view, false, 2600f, gameFog: true);
            SetBackgroundHidden(false);
            SceneView.RepaintAll();
        }

        static void ApplyEditorAtmosphere(bool nightGameLook)
        {
            if (!IsChapterTwoScene()) return;
            var sun = RenderSettings.sun;
            if (!sun)
            {
                foreach (var lt in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (lt.type == LightType.Directional) { sun = lt; break; }
            }
            if (nightGameLook)
            {
                if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Day"))
                    RenderSettings.skybox.SetFloat("_Day", 0f);
                if (sun)
                {
                    sun.transform.rotation = Quaternion.Euler(22f, 211f, 0f);
                    sun.color = new Color(.62f, .84f, .99f);
                    sun.intensity = .17f;
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.095f, .142f, .195f);
                RenderSettings.ambientEquatorColor = new Color(.058f, .082f, .114f);
                RenderSettings.ambientGroundColor = new Color(.028f, .038f, .054f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = new Color(.044f, .072f, .108f);
                RenderSettings.fogDensity = .016f;
            }
            else
            {
                if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Day"))
                    RenderSettings.skybox.SetFloat("_Day", 1f);
                if (sun)
                {
                    sun.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
                    sun.color = new Color(1f, .94f, .86f);
                    sun.intensity = 1.02f;
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.64f, .72f, .84f);
                RenderSettings.ambientEquatorColor = new Color(.52f, .49f, .45f);
                RenderSettings.ambientGroundColor = new Color(.32f, .29f, .26f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(.78f, .82f, .86f);
                RenderSettings.fogDensity = .0024f;
            }
        }

        [MenuItem("THAT NIGHT/Scene View/Focus Ghost & Big Tree")]
        public static void FocusGhostAndBigTree()
        {
            var ghost = UnityEngine.Object.FindFirstObjectByType<ShadowGhostWoman>(FindObjectsInactive.Include);
            var director = UnityEngine.Object.FindFirstObjectByType<ChapterOneDirector>(FindObjectsInactive.Include);
            if (director && director.forestNightmareRoot && !director.forestNightmareRoot.gameObject.activeSelf)
                director.forestNightmareRoot.gameObject.SetActive(true);

            Artwork();
            Vector3 focusPos = ghost ? (ghost.transform.position + Vector3.up * 1.15f) : new Vector3(-935f, 22.0f, 952f);
            foreach (SceneView view in SceneView.sceneViews)
            {
                view.LookAt(focusPos, Quaternion.Euler(10f, 38.9f, 0f), 6.5f);
                view.Repaint();
            }
        }

        [MenuItem("THAT NIGHT/Scene View/Unlit Edit")]
        public static void Enable()
        {
            EditorPrefs.SetBool(Key, true);
            foreach (SceneView view in SceneView.sceneViews) Apply(view, true, 1600f, gameFog: false);
            SetBackgroundHidden(true);
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Full Village & Forest")]
        public static void Artwork()
        {
            EditorPrefs.SetBool(Key, false);
            foreach (SceneView view in SceneView.sceneViews) Apply(view, false, 4500f, gameFog: true);
            SetBackgroundHidden(false);
            SceneView.RepaintAll();
        }

        static void Apply(SceneView view, bool unlitEasy, float farClip = 1800f, bool gameFog = false)
        {
            var settings = view.cameraSettings;
            settings.speedMin = 0.1f; settings.speedMax = 80f; settings.speed = unlitEasy ? 5f : 12f;
            settings.accelerationEnabled = true; settings.easingEnabled = false;
            settings.dynamicClip = false; settings.nearClip = 0.03f; settings.farClip = farClip;
            view.cameraSettings = settings;
            view.sceneLighting = !unlitEasy;
            view.sceneViewState.showFog = !unlitEasy && gameFog;
            view.sceneViewState.showImageEffects = !unlitEasy && gameFog;
            view.sceneViewState.showSkybox = !unlitEasy;
            view.sceneViewState.alwaysRefresh = false;
            view.drawGizmos = false; view.showGrid = false; view.in2DMode = false; view.orthographic = false;
        }

        static void EnsureSceneRootsVisible()
        {
            SetBackgroundHidden(false);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (!root) continue;
                if (SceneVisibilityManager.instance.IsHidden(root))
                    SceneVisibilityManager.instance.Show(root, true);
            }
        }

        static void SetBackgroundHidden(bool hidden)
        {
            var ids = new List<int>();
            foreach (string value in SessionState.GetString(HiddenKey, "").Split(','))
                if (int.TryParse(value, out int id)) ids.Add(id);

            if (!hidden)
            {
#if UNITY_6000_0_OR_NEWER
                foreach (int id in ids) if (EditorUtility.EntityIdToObject(id) is GameObject g) SceneVisibilityManager.instance.Show(g, true);
#else
                foreach (int id in ids) if (EditorUtility.InstanceIDToObject(id) is GameObject g) SceneVisibilityManager.instance.Show(g, true);
#endif
                SessionState.SetString(HiddenKey, "");
                return;
            }

            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name.StartsWith("05 VILLAGE")) Hide(root, ids);
                if (root.name.StartsWith("04 GROUND"))
                {
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (r.name.Contains("World Tree") || r.name.Contains("Sacred")) continue;
                        var p = r.bounds.center;
                        if (Mathf.Abs(p.x) > SiteLayout.HalfWidth + 6f || p.z > SiteLayout.Back + 6f || p.z < SiteLayout.Front - 8f)
                            Hide(r.gameObject, ids);
                    }
                }
            }
            SessionState.SetString(HiddenKey, string.Join(",", ids));
        }

        static void Hide(GameObject g, List<int> ids)
        {
            if (!SceneVisibilityManager.instance.IsHidden(g))
            {
                SceneVisibilityManager.instance.Hide(g, true);
                ids.Add(g.GetInstanceID());
            }
        }

        static Vector3 FindOfficeOrigin()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (root && root.name.Contains("Phnom Penh")) return root.transform.position;
            return new Vector3(3500f, 0f, 0f);
        }

        public static void FrameOffice()
        {
            EnsureSceneRootsVisible();
            Vector3 o = FindOfficeOrigin();
            Frame(o + new Vector3(-6.2f, 1.6f, -1.2f), Quaternion.Euler(18f, 32f, 0f), 11f);
        }

        public static void FrameManagerOffice()
        {
            EnsureSceneRootsVisible();
            Vector3 o = FindOfficeOrigin();
            Frame(o + new Vector3(7.5f, 1.5f, -9.05f), Quaternion.Euler(16f, 74f, 0f), 8.5f);
        }

        [MenuItem("THAT NIGHT/Scene View/Go To Aunt's House")]
        public static void FrameAuntHouse()
        {
            EnsureSceneRootsVisible();
            var aunt = GameObject.Find("05  |  Aunt's House (Svay Chrum)");
            if (aunt && !aunt.activeSelf) aunt.SetActive(true);
            Frame(new Vector3(2101.1f, 3.2f, 8.2f), Quaternion.Euler(18f, -14f, 0f), 17f);
        }

        public static void FrameRoad()
        {
            EnsureSceneRootsVisible();
            Frame(new Vector3(49.5f, 4.2f, -142f), Quaternion.Euler(16f, -12f, 0f), 18f);
        }

        public static void FrameSpiritHouse()
        {
            EnsureSceneRootsVisible();
            Frame(new Vector3(56.4f, 8.2f, -92.2f), Quaternion.Euler(18f, 65f, 0f), 10f);
        }

        public static void FrameWedding()
        {
            EnsureSceneRootsVisible();
            Frame(new Vector3(0f, 22.8f, -5.5f), Quaternion.Euler(20f, 12f, 0f), 19f);
        }

        public static void FrameHouse()
        {
            EnsureSceneRootsVisible();
            Frame(SiteLayout.HousePosition + Vector3.up * 3.4f, Quaternion.Euler(17f, -15f, 0f), 14.5f);
        }

        public static void FrameBridalRoom()
        {
            EnsureSceneRootsVisible();
            Frame(SiteLayout.HousePoint(new Vector3(-3.75f, 3.5f, 4.55f)), Quaternion.Euler(24f, 22f, 0f), 6.5f);
        }

        public static void FrameForest()
        {
            EnsureSceneRootsVisible();
            Frame(new Vector3(-16f, 22.8f, 52f), Quaternion.Euler(16f, -24f, 0f), 22f);
        }

        public static void FrameGiantTree()
        {
            EnsureSceneRootsVisible();
            Vector3 camPos = new(-780f, 42f, 880f);
            Vector3 target = new(-909f, 26f, 964f);
            Frame(target, Quaternion.LookRotation((target - camPos).normalized), 55f);
        }

        static void Frame(Vector3 pivot, Quaternion angle, float size)
        {
            var view = SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView : EditorWindow.GetWindow<SceneView>();
            if (!view) return;
            if (!view.sceneLighting) Apply(view, false, 2600f, gameFog: false);
            view.LookAtDirect(pivot, angle, size);
            view.Focus();
            view.Repaint();
        }

        static void FillRect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void OutlineRect(Rect r, float t, Color c)
        {
            FillRect(new Rect(r.x, r.y, r.width, t), c);
            FillRect(new Rect(r.x, r.yMax - t, r.width, t), c);
            FillRect(new Rect(r.x, r.y, t, r.height), c);
            FillRect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        static void DrawMapSegment(Vector2 a, Vector2 b, float thickness, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            int steps = Mathf.Max(2, Mathf.CeilToInt(len / 2.2f));
            float half = thickness * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                FillRect(new Rect(p.x - half, p.y - half, thickness, thickness), c);
            }
        }

        static void DrawInteractiveMap(SceneView view, Rect mapBox, bool isCh2)
        {
            Color bg = new(0.055f, 0.064f, 0.062f, 0.94f);
            Color gold = new(0.92f, 0.75f, 0.40f, 1f);
            Color goldDim = new(0.74f, 0.60f, 0.34f, 0.45f);
            Color parchment = new(0.11f, 0.125f, 0.112f, 1f);
            Color roadCol = new(0.68f, 0.44f, 0.27f, 0.95f);
            Color trailCol = new(0.58f, 0.72f, 0.54f, 0.80f);
            Color mint = new(0.40f, 0.96f, 0.80f, 1f);

            FillRect(mapBox, bg);
            OutlineRect(mapBox, 1.2f, goldDim);
            FillRect(new Rect(mapBox.x, mapBox.y, mapBox.width, 24f), new Color(0.09f, 0.105f, 0.098f, 0.98f));

            var headerStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 11 };
            headerStyle.normal.textColor = gold;
            GUI.Label(new Rect(mapBox.x + 8f, mapBox.y + 4f, mapBox.width - 52f, 18f),
                isCh2 ? "CHAPTER 2  •  GAME WORLD MAP" : "CHAPTER 1  •  GAME WORLD MAP", headerStyle);
            if (GUI.Button(new Rect(mapBox.xMax - 24f, mapBox.y + 3f, 20f, 18f), "×", EditorStyles.miniButton))
                MapOpen = false;

            // Main terrain canvas (Road -> Spirit House -> Wedding -> House -> Forest -> Big Tree)
            Rect canvas = new(mapBox.x + 8f, mapBox.y + 30f, mapBox.width - 16f, isCh2 ? 210f : 230f);
            FillRect(canvas, parchment);
            for (int i = 1; i < 6; i++)
            {
                FillRect(new Rect(canvas.x + i * (canvas.width / 6f), canvas.y, 1f, canvas.height), new Color(1f, 1f, 1f, 0.04f));
                FillRect(new Rect(canvas.x, canvas.y + i * (canvas.height / 6f), canvas.width, 1f), new Color(1f, 1f, 1f, 0.04f));
            }
            OutlineRect(canvas, 1f, new Color(0.75f, 0.62f, 0.36f, 0.35f));

            // Schematic map layout mirroring the in-game dossier map
            Vector2 pCar = new(canvas.x + canvas.width * 0.74f, canvas.yMax - 20f);
            Vector2 pSpirit = new(canvas.x + canvas.width * 0.78f, canvas.yMax - 64f);
            Vector2 pWedding = new(canvas.x + canvas.width * 0.56f, canvas.yMax - 112f);
            Vector2 pHouse = new(canvas.x + canvas.width * 0.50f, canvas.yMax - 144f);
            Vector2 pForest = new(canvas.x + canvas.width * 0.36f, canvas.y + 50f);
            Vector2 pTree = new(canvas.x + canvas.width * 0.16f, canvas.y + 24f);

            // Red dirt hill road & forest trail
            DrawMapSegment(pCar, pSpirit, 4.5f, roadCol);
            DrawMapSegment(pSpirit, pWedding, 4.5f, roadCol);
            DrawMapSegment(pWedding, pHouse, 4.0f, roadCol);
            DrawMapSegment(pHouse, pForest, 2.5f, trailCol);
            DrawMapSegment(pForest, pTree, 2.5f, trailCol);

            var pinStyle = new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(3, 3, 1, 1)
            };

            void MapPin(Vector2 pt, string label, Color dotCol, Action onClick, float w = 78f, float dx = 8f, float dy = -9f)
            {
                FillRect(new Rect(pt.x - 4.5f, pt.y - 4.5f, 9f, 9f), Color.black);
                FillRect(new Rect(pt.x - 3f, pt.y - 3f, 6f, 6f), dotCol);
                float bx = Mathf.Clamp(pt.x + dx, canvas.x + 3f, canvas.xMax - w - 3f);
                float by = Mathf.Clamp(pt.y + dy, canvas.y + 3f, canvas.yMax - 20f);
                Color prev = GUI.contentColor;
                GUI.contentColor = dotCol;
                if (GUI.Button(new Rect(bx, by, w, 18f), label, pinStyle)) onClick();
                GUI.contentColor = prev;
            }

            MapPin(pCar, "Road / Car", new Color(0.88f, 0.90f, 0.94f), FrameRoad, 74f, -82f, -9f);
            MapPin(pSpirit, "Spirit House", gold, FrameSpiritHouse, 82f, -90f, -9f);
            MapPin(pWedding, "Wedding", new Color(0.98f, 0.84f, 0.66f), FrameWedding, 68f, 8f, -9f);
            MapPin(pHouse, "Main House", new Color(0.95f, 0.95f, 0.90f), FrameHouse, 80f, 8f, -12f);
            MapPin(pForest, "Forest Trail", new Color(0.62f, 0.90f, 0.72f), FrameForest, 78f, 8f, -9f);
            MapPin(pTree, "Big Tree", new Color(1f, 0.78f, 0.36f), FrameGiantTree, 68f, 8f, -9f);

            // Highlight which zone the current Scene View camera is looking at
            Vector3 pivot = view.pivot;
            string currentZone;
            if (pivot.x > 3000f) currentZone = pivot.z < -5.5f ? "Manager Office" : "Phnom Penh Office";
            else if (pivot.x > 1600f && pivot.x < 2600f) currentZone = "Aunt's House (Svay Chrum)";
            else if (pivot.z > 400f || pivot.x < -300f) currentZone = "Sacred Big Tree";
            else if (pivot.z > 35f) currentZone = "Dark Forest";
            else if (pivot.z > 6f) currentZone = "Wedding House";
            else if (pivot.z > -28f) currentZone = "Wedding Grounds";
            else currentZone = "Hill Road";

            // Live camera dot on main map when inside the village/wedding/forest world
            if (pivot.x < 1200f)
            {
                Vector2 camPt;
                if (pivot.z > 45f || pivot.x < -30f)
                {
                    float t = Mathf.Clamp01(Vector2.Distance(new Vector2(pivot.x, pivot.z), new Vector2(-14f, 35f)) / 1300f);
                    camPt = Vector2.Lerp(pForest, pTree, t);
                }
                else if (pivot.z < -22f)
                {
                    float t = Mathf.Clamp01(Mathf.InverseLerp(-150f, -20f, pivot.z));
                    camPt = Vector2.Lerp(pCar, pWedding, t);
                }
                else
                {
                    float t = Mathf.Clamp01(Mathf.InverseLerp(-18f, 28f, pivot.z));
                    camPt = Vector2.Lerp(pWedding, pHouse, t);
                }
                FillRect(new Rect(camPt.x - 5f, camPt.y - 5f, 10f, 10f), Color.black);
                FillRect(new Rect(camPt.x - 3.5f, camPt.y - 3.5f, 7f, 7f), mint);
            }

            // Story Set Quick-Jump Strip (Office, Manager, Aunt's House, Bridal Room)
            if (isCh2)
            {
                float stripY = canvas.yMax + 6f;
                var subStyle = new GUIStyle(EditorStyles.miniLabel);
                subStyle.normal.textColor = new Color(0.80f, 0.76f, 0.66f);
                GUI.Label(new Rect(mapBox.x + 10f, stripY, mapBox.width - 20f, 15f), "STORY SETS & ROOMS  •  Now: " + currentZone, subStyle);

                float btnY = stripY + 17f;
                float bw = (mapBox.width - 24f) * 0.5f - 2f;
                if (GUI.Button(new Rect(mapBox.x + 8f, btnY, bw, 21f), "Phnom Penh Office", EditorStyles.miniButton)) FrameOffice();
                if (GUI.Button(new Rect(mapBox.x + 12f + bw, btnY, bw, 21f), "Manager Office", EditorStyles.miniButton)) FrameManagerOffice();
                btnY += 24f;
                Color oldBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(1f, 0.86f, 0.54f);
                if (GUI.Button(new Rect(mapBox.x + 8f, btnY, bw, 22f), "Aunt's House", EditorStyles.miniButton)) FrameAuntHouse();
                GUI.backgroundColor = oldBg;
                if (GUI.Button(new Rect(mapBox.x + 12f + bw, btnY, bw, 22f), "Bridal Bedroom", EditorStyles.miniButton)) FrameBridalRoom();
            }
        }

        static void Draw(SceneView view)
        {
            if (!IsSupportedScene()) return;
            bool isCh2 = IsChapterTwoScene();

            Rect barRect = !ShowOverlay
                ? Rect.zero
                : (Expanded ? new Rect(62f, 8f, isCh2 ? 690f : 500f, 24f) : new Rect(62f, 8f, 118f, 22f));
            Rect mapRect = (ShowOverlay && MapOpen)
                ? new Rect(62f, 36f, 268f, isCh2 ? 314f : 272f)
                : Rect.zero;

            var e = Event.current;
            bool overUI = barRect.Contains(e.mousePosition) || mapRect.Contains(e.mousePosition);
            int panControl = GUIUtility.GetControlID("ChapterOneScenePan".GetHashCode(), FocusType.Passive);

            if (Enabled && !e.alt && e.type == EventType.MouseDown && e.button == 2 && !overUI)
            {
                panningView = view.GetInstanceID();
                GUIUtility.hotControl = panControl;
                e.Use();
            }
            if (Enabled && panningView == view.GetInstanceID() && e.type == EventType.MouseDrag && e.button == 2)
            {
                float unitsPerPixel = Mathf.Max(0.0025f, 2f * view.cameraDistance * Mathf.Tan(view.camera.fieldOfView * Mathf.Deg2Rad * 0.5f) / Mathf.Max(1, view.camera.pixelHeight));
                view.pivot += (view.camera.transform.right * -e.delta.x + view.camera.transform.up * e.delta.y) * unitsPerPixel;
                e.Use();
                view.Repaint();
            }
            if (panningView == view.GetInstanceID() && (e.type == EventType.MouseUp || e.type == EventType.Ignore))
            {
                panningView = 0;
                GUIUtility.hotControl = 0;
                if (e.type == EventType.MouseUp) e.Use();
            }
            if (Enabled && e.type == EventType.ScrollWheel && !e.alt && !e.control && !overUI)
            {
                float size = view.size * Mathf.Exp(e.delta.y * 0.075f);
                if (size < 0.35f) { view.pivot += view.camera.transform.forward * (-e.delta.y * 0.14f); size = 0.35f; }
                view.size = Mathf.Clamp(size, 0.35f, 350f);
                e.Use();
                view.Repaint();
            }

            if (!ShowOverlay) return;

            Handles.BeginGUI();
            GUILayout.BeginArea(barRect);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Expanded ? "Nav ▾" : "Nav ▸", EditorStyles.miniButton, GUILayout.Width(50f)))
                Expanded = !Expanded;
            if (GUILayout.Button(MapOpen ? "Map ▾" : "Map ▸", EditorStyles.miniButton, GUILayout.Width(52f)))
                MapOpen = !MapOpen;

            if (Expanded)
            {
                if (GUILayout.Button("Lit", EditorStyles.miniButtonLeft, GUILayout.Width(32f))) LitPreviewFast();
                if (GUILayout.Button("Game", EditorStyles.miniButtonMid, GUILayout.Width(44f))) GameLookPreview();
                if (GUILayout.Button("Easy", EditorStyles.miniButtonMid, GUILayout.Width(38f))) Enable();
                if (GUILayout.Button("Full", EditorStyles.miniButtonRight, GUILayout.Width(34f))) Artwork();
                GUILayout.Space(4f);
                if (isCh2 && GUILayout.Button("Office", EditorStyles.miniButtonLeft)) FrameOffice();
                if (isCh2 && GUILayout.Button("Aunt", EditorStyles.miniButtonMid)) FrameAuntHouse();
                if (GUILayout.Button("Road", isCh2 ? EditorStyles.miniButtonMid : EditorStyles.miniButtonLeft)) FrameRoad();
                if (GUILayout.Button("Wedding", EditorStyles.miniButtonMid)) FrameWedding();
                if (GUILayout.Button("House", EditorStyles.miniButtonMid)) FrameHouse();
                if (GUILayout.Button("Forest", EditorStyles.miniButtonMid)) FrameForest();
                if (GUILayout.Button("Big Tree", EditorStyles.miniButtonRight)) FrameGiantTree();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (MapOpen)
                DrawInteractiveMap(view, mapRect, isCh2);

            Handles.EndGUI();
        }
    }
}
