using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThatNight.ChapterOne.Editor
{
    /// <summary>
    /// Lightweight Scene View navigation helper with a tiny collapsible corner chip (collapsed by default
    /// so the Scene View stays completely uncluttered) plus smooth wheel zoom and middle-drag panning.
    /// </summary>
    [InitializeOnLoad]
    public static class SceneNavigation
    {
        const string Key = "ThatNight.Environment.EasyNavigation";
        const string HiddenKey = "ThatNight.Environment.HiddenBackground";
        const string OverlayVisibleKey = "ThatNight.Environment.ShowSceneOverlay";
        const string OverlayExpandedKey = "ThatNight.Environment.SceneOverlayExpanded";
        static int panningView;

        static bool IsSupportedScene()
        {
            string p = SceneManager.GetActiveScene().path ?? string.Empty;
            return p.Contains("ChapterOne") || p.Contains("ChapterTwo") || p.Contains("UnderTheRoots");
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
                    if (SceneManager.GetActiveScene().path.Contains("ChapterOne"))
                    {
                        LitPreviewFast();
                        FrameHouse();
                    }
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

        [MenuItem("THAT NIGHT/Scene View/Toggle Quick Nav Chip")]
        public static void ToggleOverlay()
        {
            ShowOverlay = !ShowOverlay;
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Lit Preview (Fast)")]
        public static void LitPreviewFast()
        {
            EditorPrefs.SetBool(Key, true);
            foreach (SceneView view in SceneView.sceneViews) Apply(view, false, 2400f);
            SetBackgroundHidden(false);
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Focus Ghost & Big Tree")]
        public static void FocusGhostAndBigTree()
        {
            var ghost = Object.FindFirstObjectByType<ShadowGhostWoman>(FindObjectsInactive.Include);
            var director = Object.FindFirstObjectByType<ChapterOneDirector>(FindObjectsInactive.Include);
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
            foreach (SceneView view in SceneView.sceneViews) Apply(view, true, 1400f);
            SetBackgroundHidden(true);
            SceneView.RepaintAll();
        }

        [MenuItem("THAT NIGHT/Scene View/Full Village & Forest")]
        public static void Artwork()
        {
            EditorPrefs.SetBool(Key, false);
            foreach (SceneView view in SceneView.sceneViews) Apply(view, false, 4500f);
            SetBackgroundHidden(false);
            SceneView.RepaintAll();
        }

        static void Apply(SceneView view, bool unlitEasy, float farClip = 1400f)
        {
            var settings = view.cameraSettings;
            settings.speedMin = 0.1f; settings.speedMax = 60f; settings.speed = unlitEasy ? 4f : 10f;
            settings.accelerationEnabled = true; settings.easingEnabled = false;
            settings.dynamicClip = false; settings.nearClip = 0.03f; settings.farClip = farClip;
            view.cameraSettings = settings;
            view.sceneLighting = !unlitEasy;
            view.sceneViewState.showFog = !unlitEasy;
            view.sceneViewState.showImageEffects = !unlitEasy;
            view.sceneViewState.showSkybox = !unlitEasy;
            view.sceneViewState.alwaysRefresh = false;
            view.drawGizmos = false; view.showGrid = false; view.in2DMode = false; view.orthographic = false;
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

        public static void FrameOffice() => Frame(new Vector3(3500f, 1.8f, 0.5f), Quaternion.Euler(14f, 16f, 0f), 9.5f);
        public static void FrameHouse() => Frame(SiteLayout.HousePosition + Vector3.up * 3.4f, Quaternion.Euler(17f, -15f, 0f), 13.5f);
        public static void FrameRoad() => Frame(new Vector3(50f, 5.2f, -102f), Quaternion.Euler(17f, 178f, 0f), 20f);
        public static void FrameGiantTree()
        {
            Vector3 camPos = new(-740f, 40f, 860f);
            Vector3 target = new(-880f, 180f, 1020f);
            Frame(target, Quaternion.LookRotation((target - camPos).normalized), 75f);
        }

        static void Frame(Vector3 pivot, Quaternion angle, float size)
        {
            var view = SceneView.lastActiveSceneView ? SceneView.lastActiveSceneView : EditorWindow.GetWindow<SceneView>();
            view.LookAtDirect(pivot, angle, size);
            view.Focus();
            view.Repaint();
        }

        static void Draw(SceneView view)
        {
            if (!IsSupportedScene()) return;
            bool isCh2 = SceneManager.GetActiveScene().path.Contains("ChapterTwo") || SceneManager.GetActiveScene().path.Contains("UnderTheRoots");

            Rect panel = !ShowOverlay ? Rect.zero : (Expanded ? new Rect(62f, 8f, isCh2 ? 520f : 445f, 24f) : new Rect(62f, 8f, 64f, 22f));
            var e = Event.current;
            int panControl = GUIUtility.GetControlID("ChapterOneScenePan".GetHashCode(), FocusType.Passive);

            if (Enabled && !e.alt && e.type == EventType.MouseDown && e.button == 2 && !panel.Contains(e.mousePosition))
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
            if (Enabled && e.type == EventType.ScrollWheel && !e.alt && !e.control && !panel.Contains(e.mousePosition))
            {
                float size = view.size * Mathf.Exp(e.delta.y * 0.075f);
                if (size < 0.35f) { view.pivot += view.camera.transform.forward * (-e.delta.y * 0.14f); size = 0.35f; }
                view.size = Mathf.Clamp(size, 0.35f, 350f);
                e.Use();
                view.Repaint();
            }

            if (!ShowOverlay) return;

            Handles.BeginGUI();
            GUILayout.BeginArea(panel);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Expanded ? "Nav ▾" : "Nav ▸", EditorStyles.miniButton, GUILayout.Width(54f)))
                Expanded = !Expanded;

            if (Expanded)
            {
                if (GUILayout.Button("Lit", EditorStyles.miniButtonLeft)) LitPreviewFast();
                if (GUILayout.Button("Easy Edit", EditorStyles.miniButtonMid)) Enable();
                if (GUILayout.Button("Full", EditorStyles.miniButtonRight)) Artwork();
                GUILayout.Space(4f);
                if (isCh2 && GUILayout.Button("Office", EditorStyles.miniButtonLeft)) FrameOffice();
                if (GUILayout.Button("House", isCh2 ? EditorStyles.miniButtonMid : EditorStyles.miniButtonLeft)) FrameHouse();
                if (GUILayout.Button("Road", EditorStyles.miniButtonMid)) FrameRoad();
                if (GUILayout.Button("Big Tree", EditorStyles.miniButtonRight)) FrameGiantTree();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            Handles.EndGUI();
        }
    }
}
