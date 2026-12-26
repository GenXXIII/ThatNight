// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// ChapterOneDirector.cs — Master Sequence Controller
//
// Sequence Flow:
// 1. 4:00 AM Dawn glide into bridal bedroom onto sleeping bride.
// 2. Bride wakes to the phone ringing on the bedroom mirror table.
// 3. Bride rises and answers Brother's call.
// 4. After the call, Mother calls from the living room; the bride goes to meet her.
// 5. The bride returns to the mirror table for wedding preparation.
// 7. Wedding preparations at dressing table -> Ceremony -> Reception -> Horror disappearance.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum GameScene
    {
        None,
        Scene00_ForestNightmare,    // Opening nightmare: wake in forest, discover, follow crying to big tree
        Scene01_Opening,            // Intro menu tour state
        Scene02_WakingUpAndPhone,   // Shock wake-up in bed and Brother's call at the bedroom mirror table
        Scene03_MotherCallsDoor,    // Mother calls, bride opens bedroom door
        Scene04_LivingRoom,         // Meet Mother in living room
        Scene05_Preparation,        // Dressing table with Mother
        Scene06_Ceremony,           // Traditional ceremony with Monk & Groom
        Scene07_Reception,          // Evening celebration
        Scene08_Disappearance,      // Horror climax in bedroom
        Scene09_Ending              // Final aerial shot & title drop
    }

    [DefaultExecutionOrder(-10)]
    public sealed partial class ChapterOneDirector : MonoBehaviour
    {
        public static ChapterOneDirector Instance { get; private set; }

        [Header("Current State")]
        public GameScene currentScene = GameScene.None;
        public string objective = "";

        [Header("Systems")]
        public EnvironmentCamera envCamera;
        public ForestExploration explorer;
        public PlayerInteraction player;
        public EnvironmentLighting lighting;
        public ChapterOneNarrative narrative;
        public EyelidOverlay eyelids;
        public AmbienceController ambience;

        [Header("Characters & Objects")]
        public MotherNPC mother;
        public GroomNPC groom;
        public NokiaHandPhone nokia;
        public WeddingPreparationStation preparationStation;
        HingedOpening bridalDoor;

        [Header("Forest Nightmare")]
        public ShadowGhostWoman ghostWoman;
        public ForestFlashlightPickup forestFlashlight;
        public Transform forestNightmareRoot;

        [Header("Audio")]
        public AudioSource sfx;
        public AudioClip clipRooster;
        public AudioClip clipClockTick;
        public AudioClip clipRumble;
        public AudioClip clipScream;
        public AudioClip clipDoorBurst;
        public AudioClip clipWomanCrying;
        public AudioClip clipNeckCrack;
        public AudioClip clipShockGasp;
        public AudioClip clipHorrorTensionClimb;

        [Header("Title / Intro Menu")]
        public bool showIntroMenu = true;
        public bool menuTransitioning = false;

        [Header("Quick Preview & Flexible Opening Config")]
        [Tooltip("Tick this (or press F6 anytime in Play Mode) to jump straight into the Full Khmer Wedding Opening Cinematic.")]
        public bool previewWeddingCinematicOnly = false;
        public ThatNight.ChapterOne.Cinematic.OpeningFlowConfig openingConfig = ThatNight.ChapterOne.Cinematic.OpeningFlowConfig.Default();

        float fade;
        float shake;
        float shadowScareFlash;
        bool titleCard;
        bool objectiveVisible = true;
        bool cinematicLetterbox;
        string cinematicTimeCaption = "";
        string cinematicCeremonyTitle = "";
        string cinematicCeremonyMeaning = "";
        float cinematicCaptionAlpha;
        public bool hasMovedAround = false;
        public bool hasPickedUpFlashlightOnce = false;
        public bool hasPickedUpPhoneOnce = false;
        public bool hasOpenedDoorOnce = false;
        public bool isStandingUp = false;
        public bool SequenceBusy { get; private set; }

        public void OnForestFlashlightPickedUp()
        {
            hasPickedUpFlashlightOnce = true;
            if (explorer != null) explorer.FlashlightUnlocked = true;
        }

        void BeginSequence(IEnumerator sequence)
        {
            if (SequenceBusy || (narrative && narrative.IsPlaying)) return;
            SequenceBusy = true;
            StartCoroutine(RunExclusive(sequence));
        }

        IEnumerator RunExclusive(IEnumerator sequence)
        {
            try { yield return sequence; }
            finally { SequenceBusy = false; }
        }

        static readonly Vector3 BedLocalPos = new(-3.45f, 2.5f, 4.2f);

        void Awake()
        {
            if (PreviewMode.SkipStory) { enabled = false; return; }
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            DiscoverSystems();
            if (currentScene == GameScene.None)
                currentScene = GameScene.Scene01_Opening;

            StartCoroutine(RunChapter());
        }

        void DiscoverSystems()
        {
            if (!envCamera)  envCamera  = FindFirstObjectByType<EnvironmentCamera>();
            if (!explorer)   explorer   = envCamera ? envCamera.GetComponent<ForestExploration>() : null;
            if (!player)     player     = envCamera ? envCamera.GetComponent<PlayerInteraction>() : null;
            if (!lighting)   lighting   = envCamera ? envCamera.lighting : FindFirstObjectByType<EnvironmentLighting>();
            if (!narrative)  narrative  = FindFirstObjectByType<ChapterOneNarrative>();
            if (!narrative && envCamera) narrative = envCamera.gameObject.AddComponent<ChapterOneNarrative>();
            if (!eyelids)    eyelids    = FindFirstObjectByType<EyelidOverlay>();
            if (!ambience)   ambience   = FindFirstObjectByType<AmbienceController>();
            if (!mother)     mother     = FindFirstObjectByType<MotherNPC>();
            if (!groom)      groom      = FindFirstObjectByType<GroomNPC>();
            if (!nokia)      nokia      = FindFirstObjectByType<NokiaHandPhone>();
            if (!preparationStation) preparationStation = FindFirstObjectByType<WeddingPreparationStation>();
            if (!bridalDoor)
            {
                foreach (var d in FindObjectsByType<HingedOpening>(FindObjectsSortMode.None))
                    if (d && d.triggerDirectorOnOpen) { bridalDoor = d; break; }
            }
            if (!ghostWoman) ghostWoman = FindFirstObjectByType<ShadowGhostWoman>(FindObjectsInactive.Include);
            if (!forestFlashlight) forestFlashlight = FindFirstObjectByType<ForestFlashlightPickup>(FindObjectsInactive.Include);
            if (!forestNightmareRoot)
            {
                var foundRoot = GameObject.Find("Forest Nightmare Opening");
                if (foundRoot) forestNightmareRoot = foundRoot.transform;
            }
            if (!sfx) { sfx = gameObject.AddComponent<AudioSource>(); sfx.spatialBlend = 0f; }
        }

        void LockPlayer()
        {
            if (explorer)
            {
                explorer.MovementLocked = true;
                explorer.ControlsLocked = true;
            }
        }

        void UnlockPlayer()
        {
            if (explorer)
            {
                explorer.CinematicOverride = false;
                explorer.ControlsLocked = false;
                explorer.MovementLocked = false;
                if (!explorer.Walking) explorer.SetWalking(true);
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void TeleportPlayer(Vector3 worldPos, Quaternion worldRot, bool seated = false)
        {
            var cam = MainCam;
            if (explorer != null && explorer.Walking)
            {
                explorer.MoveRigAndCamera(worldPos, worldRot, seated);
            }
            else
            {
                if (cam) cam.transform.SetPositionAndRotation(worldPos, worldRot);
                if (player) player.transform.SetPositionAndRotation(worldPos, worldRot);
            }
        }

        Camera MainCam => Camera.main ?? (envCamera ? envCamera.GetComponent<Camera>() : null);

        IEnumerator FadeToBlack(float duration = 1.5f)
        {
            float t = 0;
            while (t < 1f) { t += Time.deltaTime / duration; fade = Mathf.Lerp(0, 1, t); yield return null; }
            fade = 1f;
        }

        IEnumerator FadeFromBlack(float duration = 1.5f)
        {
            float t = 0;
            while (t < 1f) { t += Time.deltaTime / duration; fade = Mathf.Lerp(1, 0, t); yield return null; }
            fade = 0f;
        }

        IEnumerator ShakeCamera(float duration, float magnitude)
        {
            float elapsed = 0;
            while (elapsed < duration)
            {
                shake = magnitude * (1f - elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            shake = 0;
        }

        IEnumerator GlideCamera(Vector3 from, Vector3 to, Quaternion fromRot, Quaternion toRot, float duration)
        {
            var cam = MainCam;
            if (!cam || SceneSkipRequested) yield break;
            bool prevOverride = explorer != null && explorer.CinematicOverride;
            if (explorer != null) explorer.CinematicOverride = true;
            try
            {
                float t = 0;
                while (t < 1f && !SceneSkipRequested)
                {
                    t += Time.deltaTime / duration;
                    float s = Mathf.SmoothStep(0, 1, t);
                    cam.transform.position = Vector3.Lerp(from, to, s);
                    cam.transform.rotation = Quaternion.Slerp(fromRot, toRot, s);
                    yield return null;
                }
                if (!SceneSkipRequested)
                    cam.transform.SetPositionAndRotation(to, toRot);
            }
            finally
            {
                if (explorer != null) explorer.CinematicOverride = prevOverride;
            }
        }

        IEnumerator GlideCameraPath(Vector3[] positions, Quaternion[] rotations, float[] durations)
        {
            for (int i = 0; i < positions.Length - 1; i++)
            {
                yield return GlideCamera(
                    positions[i], positions[i + 1],
                    rotations[i], rotations[i + 1],
                    durations.Length > i ? durations[i] : 3.5f
                );
            }
        }

        void SetAtmosphere(AtmosphereStage stage)
        {
            if (lighting) lighting.ApplyStage(stage);
        }

        // ================================================================
        // MASTER CHAPTER FLOW
        // ================================================================

        Coroutine menuTourCoroutine = null;

        struct ScenicView
        {
            public Vector3 startPos;
            public Vector3 endPos;
            public Quaternion startRot;
            public Quaternion endRot;
            public float duration;

            public ScenicView(Vector3 sp, Vector3 ep, Quaternion sr, Quaternion er, float dur)
            {
                startPos = sp; endPos = ep; startRot = sr; endRot = er; duration = dur;
            }
        }

        IEnumerator RunChapter()
        {
            yield return new WaitForSeconds(0.1f);

            // Command-line visual review capture mode for verifying every shot of the remastered opening in standalone builds
            if (HasCommandLineArg("-captureWeddingRemaster"))
            {
                showIntroMenu = false;
                menuTransitioning = false;
                if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(false);
                if (ghostWoman) ghostWoman.SetState(GhostAnimState.Hidden);
                if (eyelids) { eyelids.openAmount = 1f; eyelids.drowsiness = 0f; }
                string outDir = GetCommandLineArgValue("-captureDir");
                if (string.IsNullOrEmpty(outDir))
                    outDir = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Captures", "OpeningRemasterV2");
                yield return PlayFullKhmerWeddingOpeningCinematic(captureReviewFrames: true, captureDir: outDir, startActOverride: ThatNight.ChapterOne.Cinematic.OpeningStartAct.AllActs);
                Debug.Log($"WEDDING_CINEMATIC_CAPTURE_COMPLETE dir={outDir}");
                Application.Quit(0);
                yield break;
            }

            if (previewWeddingCinematicOnly)
            {
                showIntroMenu = false;
                menuTransitioning = false;
                if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(false);
                if (ghostWoman) ghostWoman.SetState(GhostAnimState.Hidden);
                if (eyelids) { eyelids.openAmount = 1f; eyelids.drowsiness = 0f; }
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                yield return PlayFullKhmerWeddingOpeningCinematic();
                yield break;
            }

            if (showIntroMenu)
            {
                currentScene = GameScene.Scene01_Opening;
                if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(false);
                LockPlayer();
                SetAtmosphere(AtmosphereStage.Dawn4AM);

                if (ambience) ambience.SetScene(AmbienceScene.Dawn);
                fade = 0f;

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                // Start the scenic wedding tour loop in the background of the intro menu
                menuTourCoroutine = StartCoroutine(IntroMenuScenicTourLoop());

                while (showIntroMenu) yield return null;
            }
            else
            {
                switch (currentScene)
                {
                    case GameScene.Scene00_ForestNightmare:
                    case GameScene.Scene01_Opening:
                        yield return Scene00_ForestNightmareSequence();
                        // Unified Remastered Opening Film: Wake-Up Shock -> House Wedding -> Lost Bride & Groom (zero chore gameplay!)
                        yield return PlayFullKhmerWeddingOpeningCinematic(startActOverride: ThatNight.ChapterOne.Cinematic.OpeningStartAct.AllActs);
                        break;
                    case GameScene.Scene02_WakingUpAndPhone:
                        yield return PlayFullKhmerWeddingOpeningCinematic(startActOverride: ThatNight.ChapterOne.Cinematic.OpeningStartAct.AllActs);
                        break;
                    default:
                        SetAtmosphere(AtmosphereStage.AfternoonCelebration);
                        UnlockPlayer();
                        break;
                }
            }
        }

        IEnumerator IntroMenuScenicTourLoop()
        {
            // 5 Atmospheric scenic tour viewpoints across the wedding grounds:
            // 1. Front Wedding Arch & Red Carpet
            // 2. Left Banquet Marquee & Festive Dining Tables
            // 3. Wrist-Tying Mandap & Ceremony Stage
            // 4. Outdoor Traditional Khmer Kitchen
            // 5. High Aerial Overview of the Estate
            ScenicView[] views = new ScenicView[]
            {
                // 1. Reference Bamboo Gate & Glowing Wedding Courtyard looking toward the illuminated Stilt House
                new ScenicView(
                    new Vector3(0.40f, 22.82f, -21.80f), new Vector3(0.10f, 22.76f, -16.20f),
                    Quaternion.Euler(4f, 0f, 0f), Quaternion.Euler(5f, 0f, 0f), 7.5f),
                // 2. Left Banquet Marquee Tables
                new ScenicView(
                    new Vector3(-13.0f, 23.2f, -7.0f), new Vector3(-7.5f, 23.2f, 2.0f),
                    Quaternion.Euler(5f, 38f, 0f), Quaternion.Euler(6f, 48f, 0f), 7.0f),
                // 3. Ceremony Stage & Wrist-Tying Mandap
                new ScenicView(
                    new Vector3(6.5f, 23.4f, -4.5f), new Vector3(4.0f, 23.5f, -2.5f),
                    Quaternion.Euler(8f, -45f, 0f), Quaternion.Euler(9f, -30f, 0f), 6.5f),
                // 4. Outdoor Khmer Kitchen
                new ScenicView(
                    new Vector3(14.5f, 23.2f, 7.0f), new Vector3(12.5f, 23.2f, 13.0f),
                    Quaternion.Euler(6f, -15f, 0f), Quaternion.Euler(7f, -5f, 0f), 6.5f),
                // 5. High Aerial Overview of Estate
                new ScenicView(
                    new Vector3(32.0f, 38.0f, -38.0f), new Vector3(12.0f, 35.0f, -42.0f),
                    Quaternion.Euler(34f, -40f, 0f), Quaternion.Euler(32f, -15f, 0f), 7.5f)
            };

            var cam = MainCam;
            int viewIdx = 0;

            while (showIntroMenu && !menuTransitioning)
            {
                var v = views[viewIdx];
                if (cam) cam.transform.SetPositionAndRotation(v.startPos, v.startRot);

                // Constant cruising glide (continuous steady speed, overlapping cross-fades while in motion)
                float elapsed = 0f;
                float crossTime = 0.7f;
                while (elapsed < v.duration && showIntroMenu && !menuTransitioning)
                {
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / v.duration);

                    if (cam)
                    {
                        cam.transform.position = Vector3.Lerp(v.startPos, v.endPos, progress);
                        cam.transform.rotation = Quaternion.Slerp(v.startRot, v.endRot, progress);
                    }

                    float timeLeft = v.duration - elapsed;
                    if (elapsed < crossTime)
                    {
                        fade = Mathf.Clamp01(1f - (elapsed / crossTime)) * 0.85f;
                    }
                    else if (timeLeft < crossTime)
                    {
                        fade = Mathf.Clamp01(1f - (timeLeft / crossTime)) * 0.85f;
                    }
                    else
                    {
                        fade = 0f;
                    }

                    yield return null;
                }

                viewIdx = (viewIdx + 1) % views.Length;
            }
        }

        public void StartFromIntroMenu()
        {
            if (menuTransitioning) return;
            CleanupActiveWeddingCinematic();
            if (menuTourCoroutine != null) StopCoroutine(menuTourCoroutine);
            StartCoroutine(IntroMenuTransition());
        }

        IEnumerator IntroMenuTransition()
        {
            menuTransitioning = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (sfx && clipClockTick) sfx.PlayOneShot(clipClockTick, 0.7f);

            var cam = MainCam;
            Vector3 startPos = cam ? cam.transform.position : new Vector3(32.0f, 38.0f, -38.0f);
            Quaternion startRot = cam ? cam.transform.rotation : Quaternion.Euler(34f, -40f, 0f);
            Vector3 zoomTarget = startPos + (cam ? cam.transform.forward : Vector3.forward) * 6.0f;

            float duration = 2.0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float smoothT = Mathf.SmoothStep(0, 1, t);
                if (cam) cam.transform.position = Vector3.Lerp(startPos, zoomTarget, smoothT);
                fade = Mathf.Clamp01(t * 1.25f);
                yield return null;
            }
            fade = 1f;
            showIntroMenu = false;
            menuTransitioning = false;

            yield return new WaitForSeconds(0.4f);

            yield return Scene00_ForestNightmareSequence();
            // Seamless Remastered Opening Film from Wake-Up Shock all the way to Lost Bride & Groom!
            yield return PlayFullKhmerWeddingOpeningCinematic(startActOverride: ThatNight.ChapterOne.Cinematic.OpeningStartAct.AllActs);
        }

        Vector3 appliedShakeOffset;

        static bool HasCommandLineArg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static string GetCommandLineArgValue(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        // ================================================================
        // UNIFIED PER-SCENE HOLD-SPACE SKIP CONTROLLER (ALL CHAPTER 1 SCENES)
        // ================================================================
        const float SceneSkipHoldSeconds = 0.85f;
        float sceneSkipHoldTimer;
        bool waitForSpaceReleaseAfterSkip;
        public bool SceneSkipUIActive { get; private set; }
        public float SceneSkipProgress { get; private set; }
        public bool SceneSkipRequested { get; private set; }

        bool CanSkipCurrentScene()
        {
            if (showIntroMenu || menuTransitioning || cinematicBannerForceFullAlpha)
                return false;
            return currentScene == GameScene.Scene00_ForestNightmare || activeCinematicOrchestrator != null;
        }

        public bool ConsumeSceneSkip()
        {
            if (!SceneSkipRequested) return false;
            SceneSkipRequested = false;
            sceneSkipHoldTimer = 0f;
            SceneSkipProgress = 0f;
            return true;
        }

        public void ResetSceneSkipState()
        {
            SceneSkipRequested = false;
            sceneSkipHoldTimer = 0f;
            SceneSkipProgress = 0f;
            waitForSpaceReleaseAfterSkip = Input.GetKey(KeyCode.Space);
        }

        IEnumerator WaitSecondsOrSkip(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !SceneSkipRequested)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F6))
                JumpToWeddingCinematicPreview();

            if (CanSkipCurrentScene())
            {
                SceneSkipUIActive = true;
                if (waitForSpaceReleaseAfterSkip)
                {
                    if (!Input.GetKey(KeyCode.Space))
                        waitForSpaceReleaseAfterSkip = false;
                    sceneSkipHoldTimer = 0f;
                    SceneSkipProgress = 0f;
                }
                else if (Input.GetKey(KeyCode.Space))
                {
                    sceneSkipHoldTimer += Time.unscaledDeltaTime;
                    SceneSkipProgress = Mathf.Clamp01(sceneSkipHoldTimer / SceneSkipHoldSeconds);
                    if (sceneSkipHoldTimer >= SceneSkipHoldSeconds)
                    {
                        SceneSkipRequested = true;
                        sceneSkipHoldTimer = 0f;
                        SceneSkipProgress = 0f;
                        waitForSpaceReleaseAfterSkip = true;
                        if (narrative) narrative.RequestImmediateSkip();
                    }
                }
                else
                {
                    sceneSkipHoldTimer = Mathf.MoveTowards(sceneSkipHoldTimer, 0f, Time.unscaledDeltaTime * 3.5f);
                    SceneSkipProgress = Mathf.Clamp01(sceneSkipHoldTimer / SceneSkipHoldSeconds);
                }
            }
            else
            {
                SceneSkipUIActive = false;
                sceneSkipHoldTimer = 0f;
                SceneSkipProgress = 0f;
                waitForSpaceReleaseAfterSkip = false;
            }
        }

        public void JumpToWeddingCinematicPreview()
        {
            // Explicitly dispose any running cinematic cast/props BEFORE StopAllCoroutines()
            // so interrupting WakeUp/Opening NEVER leaves a second Bride stuck on the bed!
            CleanupActiveWeddingCinematic();
            StopAllCoroutines();
            ResetSceneSkipState();
            menuTourCoroutine = null;
            showIntroMenu = false;
            menuTransitioning = false;
            titleCard = false;
            fade = 0f;
            shake = 0f;
            shadowScareFlash = 0f;
            if (forestNightmareRoot) forestNightmareRoot.gameObject.SetActive(false);
            if (ghostWoman) ghostWoman.SetState(GhostAnimState.Hidden);
            if (eyelids) { eyelids.openAmount = 1f; eyelids.drowsiness = 0f; }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            StartCoroutine(PlayFullKhmerWeddingOpeningCinematic());
        }

        void OnDestroy()
        {
            CleanupActiveWeddingCinematic();
        }

        void LateUpdate()
        {
            var cam = MainCam;
            if (!cam) return;
            // Remove previous frame's shake offset before applying a new one so camera NEVER drifts!
            if (appliedShakeOffset.sqrMagnitude > 0f)
            {
                cam.transform.localPosition -= appliedShakeOffset;
                appliedShakeOffset = Vector3.zero;
            }
            if (shake > 0.001f)
            {
                appliedShakeOffset = UnityEngine.Random.insideUnitSphere * shake;
                cam.transform.localPosition += appliedShakeOffset;
            }
        }

    }
}
