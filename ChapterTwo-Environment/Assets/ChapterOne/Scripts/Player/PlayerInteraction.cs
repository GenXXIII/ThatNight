using System;
using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    [DefaultExecutionOrder(20)]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        public FirstPersonBody body;
        public ForestExploration explorer;
        public Transform arrival;
        public PickupItem HeldItem { get; private set; }
        public WorldInteractable Focus { get; private set; }
        public bool Busy { get; private set; }
        public WeddingGuest Speaker { get; private set; }
        string speech;
        GUIStyle text, title, prompt, button;
        HingedOpening activeDoorGrab = null;
        readonly RaycastHit[] hitBuffer = new RaycastHit[16];

        [Header("Cursor Icons")]
        public Texture2D handOpenIcon;
        public Texture2D handGrabIcon;
        public Texture2D talkCursorIcon;

        // Cached fallback reticle textures (Open Hand, Closed Grab Hand, Dialogue Talk Cursor)
        static Texture2D _handOpenTexture;
        static Texture2D _handGrabTexture;
        static Texture2D _talkCursorTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCursorCache()
        {
            _handOpenTexture = null;
            _handGrabTexture = null;
            _talkCursorTexture = null;
        }

        static Texture2D LoadCursorTexture(ref Texture2D cache, string fileName)
        {
            if (cache != null) return cache;
            string assetPath = "Assets/ChapterOne/Textures/Cursors/" + fileName;
            #if UNITY_EDITOR
            cache = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (cache != null) return cache;
            #endif
            string diskPath = Application.dataPath + "/ChapterOne/Textures/Cursors/" + fileName;
            if (System.IO.File.Exists(diskPath))
            {
                byte[] bytes = System.IO.File.ReadAllBytes(diskPath);
                cache = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                cache.filterMode = FilterMode.Bilinear;
                cache.LoadImage(bytes);
                return cache;
            }
            return Texture2D.whiteTexture;
        }

        public static Texture2D GetHandOpenTexture() => LoadCursorTexture(ref _handOpenTexture, "UnityHandOpen.png");
        public static Texture2D GetHandGrabTexture() => LoadCursorTexture(ref _handGrabTexture, "UnityHandGrab.png");
        public static Texture2D GetTalkCursorTexture() => LoadCursorTexture(ref _talkCursorTexture, "UnityTalkCursor.png");

        Texture2D ResolveHandOpenTexture() => handOpenIcon != null ? handOpenIcon : GetHandOpenTexture();
        Texture2D ResolveHandGrabTexture() => handGrabIcon != null ? handGrabIcon : GetHandGrabTexture();
        Texture2D ResolveTalkCursorTexture() => talkCursorIcon != null ? talkCursorIcon : GetTalkCursorTexture();

        void Start()
        {
            if (PreviewMode.EnvironmentPreview || PreviewMode.EnvironmentReview || PreviewMode.ForestPreview || ChapterOneDirector.Instance != null) return;
            if (!Array.Exists(Environment.GetCommandLineArgs(), x => x == "-forestPreview")) EnterGameplay();
        }

        public void EnterGameplay()
        {
            if (arrival == null)
            {
                var spawn = GameObject.Find("PlayerArrival") ?? GameObject.Find("02 ARRIVAL - bridal arrival vehicle");
                if (spawn) arrival = spawn.transform;
            }
            if (explorer && arrival != null)
            {
                explorer.SetWalking(false);
                transform.SetPositionAndRotation(arrival.position, arrival.rotation);
            }
            var envCam = GetComponent<EnvironmentCamera>();
            if (envCam && envCam.lighting) envCam.lighting.ApplyStage(AtmosphereStage.AfternoonCelebration);
            if (explorer) explorer.SetWalking(true);
        }

        public void OnDoorAutoReleased()
        {
            activeDoorGrab = null;
            ReleaseGrabMovementLock();
        }

        public void ReleaseGrabMovementLock()
        {
            if (explorer)
            {
                explorer.MovementLocked = false;
                explorer.GlanceLocked = false;
                explorer.LookClamped = false;
            }
        }

        void Update()
        {
            if (GameplayReview.IsRunning) return;
            if (Input.GetKeyDown(KeyCode.F7) && !Busy && ChapterOneDirector.Instance == null) { CloseDialogue(); EnterGameplay(); }
            if (!explorer || !explorer.Walking) { CloseDialogue(); Focus = null; return; }
            if (!Speaker && ChapterOneNarrative.Instance && ChapterOneNarrative.Instance.IsPlaying)
            { Focus = null; return; }
            if (ChapterOneDirector.Instance && ChapterOneDirector.Instance.SequenceBusy)
            { Focus = null; return; }
            if (Speaker)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) CloseDialogue();
                if (Input.GetKeyDown(KeyCode.Alpha1)) Choose(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) Choose(1);
                return;
            }

            // Handle active door grab: Hold Left Mouse Button ONLY to swing, release to spring back
            if (activeDoorGrab != null)
            {
                Vector3 handleWorld = activeDoorGrab.transform.TransformPoint(activeDoorGrab.handleLocal);
                Vector3 playerFeet = (explorer && explorer.Body) ? explorer.Body.transform.position : (transform.position - Vector3.up * ForestExploration.StandingEyeHeight);
                float distToHandle = Vector3.Distance(new Vector3(playerFeet.x, handleWorld.y, playerFeet.z), handleWorld);

                if (Input.GetKeyDown(KeyCode.Escape) || distToHandle > 2.6f)
                {
                    var door = activeDoorGrab;
                    activeDoorGrab = null;
                    door.ExitGrab(this);
                    ReleaseGrabMovementLock();
                    return;
                }

                if (Input.GetMouseButton(0) && Cursor.lockState == CursorLockMode.Locked)
                {
                    activeDoorGrab.HoldMove(this, Time.deltaTime);
                }
                else
                {
                    // Released mouse button before auto-completing: spring back!
                    var door = activeDoorGrab;
                    activeDoorGrab = null;
                    door.OnHoldReleased();
                    ReleaseGrabMovementLock();
                }
                return;
            }

            // Put back held item with [Esc], [Q], or [Right Click]
            if (HeldItem && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q) || Input.GetMouseButtonDown(1)))
            {
                ReturnHeldItem();
                return;
            }

            if (Busy) return;

            // Direct point-specific raycast targeting using NonAlloc buffers (zero per-frame GC!)
            const float maxInteractReach = 2.6f;
            Ray ray = new Ray(transform.position, transform.forward);
            WorldInteractable bestTarget = FindClosestInteractable(ray, maxInteractReach, 0f)
                                        ?? FindClosestInteractable(ray, maxInteractReach, 0.08f);

            Focus = bestTarget;

            // WORLD INTERACTION FOCUSES ON LEFT MOUSE CLICK ONLY (Key E is reserved for decisions like answering phone)
            if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked && Focus)
            {
                var target = Focus;
                if (target is HingedOpening door)
                {
                    if (ChapterOneDirector.Instance != null) ChapterOneDirector.Instance.hasOpenedDoorOnce = true;
                    activeDoorGrab = door;
                    door.Grab(this);
                    if (explorer)
                    {
                        // Enable player movement during hold open/close door
                        explorer.MovementLocked = false;
                    }
                }
                else if (target is NokiaHandPhone phone)
                {
                    if (ChapterOneDirector.Instance != null) ChapterOneDirector.Instance.hasPickedUpPhoneOnce = true;
                    phone.InspectCall(this);
                }
                else
                {
                    target.Use(this);
                }
            }
        }

        WorldInteractable FindClosestInteractable(Ray ray, float maxDist, float sphereRadius)
        {
            int count = sphereRadius > 0f
                ? Physics.SphereCastNonAlloc(ray, sphereRadius, hitBuffer, maxDist, ~(1 << 2), QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(ray, hitBuffer, maxDist, ~(1 << 2), QueryTriggerInteraction.Ignore);

            WorldInteractable best = null;
            float bestDist = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var h = hitBuffer[i];
                if (h.distance >= bestDist || !h.collider) continue;
                var interactable = h.collider.GetComponentInParent<WorldInteractable>();
                if (interactable != null && interactable.CanUse && h.distance <= interactable.Reach)
                {
                    best = interactable;
                    bestDist = h.distance;
                }
            }
            return best;
        }

        public void ReturnHeldItem()
        {
            if (!HeldItem) return;
            var item = HeldItem;
            ReachAndAct(transform.position, () =>
            {
                item.PutBack();
                HeldItem = null;
            });
        }

        public void ReachAndAct(Vector3 target, Action action)
        {
            if (Busy || Speaker) return;
            action?.Invoke();
        }

        public void Hold(PickupItem item)
        {
            HeldItem = item;
            if (body && body.holdSocket) item.Attach(body.holdSocket);
        }

        public void Talk(WeddingGuest guest)
        {
            Speaker = guest;
            speech = guest.greeting;
            ShowGuestSubtitle();
            if (explorer)
            {
                explorer.MovementLocked = true;
                explorer.LookClamped = true;
                explorer.ClampCenterYaw = explorer.transform.eulerAngles.y;
                explorer.ClampYawRange = 35f;
            }
        }

        public void Choose(int choice)
        {
            if (Speaker) speech = choice == 0 ? Speaker.weddingAnswer : Speaker.helpAnswer;
            ShowGuestSubtitle();
        }

        void ShowGuestSubtitle()
        {
            if (!Speaker) return;
            var narrative = ChapterOneNarrative.Instance;
            if (!narrative) return;
            narrative.ShowBilingualKhmerSubtitles = true;
            narrative.SetCinematicSubtitle(DialogueSpeaker.Guest, Speaker.displayName, speech);
        }

        public void CloseDialogue()
        {
            if (!Speaker) return;
            var narrative = ChapterOneNarrative.Instance;
            if (narrative && narrative.CurrentLine.speakerName == Speaker.displayName &&
                narrative.CurrentLine.text == speech)
                narrative.ClearCinematicSubtitle();
            Speaker = null;
            if (explorer)
            {
                explorer.ControlsLocked = false;
                explorer.MovementLocked = false;
                explorer.LookClamped = false;
            }
        }

        void LateUpdate()
        {
            if (HeldItem && body && body.holdSocket)
            {
                HeldItem.transform.position = body.holdSocket.position;
                HeldItem.transform.rotation = body.holdSocket.rotation;
            }
            if (explorer && explorer.Walking)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void OnDisable()
        {
            CloseDialogue();
            StopAllCoroutines();
            Busy = false;
            if (activeDoorGrab != null)
            {
                activeDoorGrab.ExitGrab(this);
                activeDoorGrab = null;
            }
            ReleaseGrabMovementLock();
            if (explorer) explorer.ControlsLocked = false;
        }

        void OnGUI()
        {
            if (!explorer || !explorer.Walking) return;
            if (text == null)
            {
                text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
                text.normal.textColor = new Color(.91f, .89f, .81f);
                title = new GUIStyle(text) { fontSize = 22, fontStyle = FontStyle.Bold };
                prompt = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
                button = new GUIStyle(GUI.skin.button) { fontSize = 17, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(15, 12, 8, 8) };
            }
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float w = Screen.width / scale, h = Screen.height / scale;

            if (!Speaker)
            {
                const float cursorSize = 17f; // Subtle, neat Unity hand cursor size (17x17 pixels)
                float cx = w * 0.5f - cursorSize * 0.5f;
                float cy = h * 0.5f - cursorSize * 0.5f;

                if (activeDoorGrab != null)
                {
                    // While holding Left Mouse to open/close door: Small Grab Hand icon (17x17), NO text underneath
                    var grabTex = ResolveHandGrabTexture();
                    GUI.color = new Color(1f, 1f, 1f, 0.95f);
                    GUI.DrawTexture(new Rect(cx, cy, cursorSize, cursorSize), grabTex);
                    GUI.color = Color.white;
                }
                else if (Focus != null)
                {
                    // Hovering NPC/Speaker: Talk / Speech Bubble cursor. Hovering object/door: Open Hand cursor (17x17), NO text underneath
                    bool isTalkTarget = Focus is WeddingGuest || (Focus.displayName != null && (Focus.displayName.Contains("Mother") || Focus.displayName.Contains("Guest")));
                    Texture2D cursorTex = isTalkTarget ? ResolveTalkCursorTexture() : ResolveHandOpenTexture();

                    GUI.color = new Color(1f, 1f, 1f, 0.95f);
                    GUI.DrawTexture(new Rect(cx, cy, cursorSize, cursorSize), cursorTex);
                    GUI.color = Color.white;
                }
                else
                {
                    // Normal state (not pointing at an object): Subtle, clean 2x2 white dot
                    GUI.color = new Color(0.95f, 0.95f, 0.95f, 0.70f);
                    GUI.DrawTexture(new Rect(w * 0.5f - 1f, h * 0.5f - 1f, 2f, 2f), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }

                if (HeldItem)
                {
                    GUI.Label(new Rect(28, h - 75, 600, 35), HeldItem.displayName + "   •   [Right Click / Esc] Put back", text);
                }
            }
            else
            {
                float x = (w - 800) * .5f, y = h - 360;
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 24, y + 18, 752, 32), Speaker.displayName + "  /  " + Speaker.role, title);
                if (GUI.Button(new Rect(x + 24, y + 140, 365, 40), "1  About the wedding", button)) Choose(0);
                if (GUI.Button(new Rect(x + 411, y + 140, 365, 40), "2  Can you help me?", button)) Choose(1);
                if (GUI.Button(new Rect(x + 24, y + 190, 752, 32), "E / Esc   Leave conversation", button)) CloseDialogue();
            }
            GUI.matrix = previous;
        }
    }
}
