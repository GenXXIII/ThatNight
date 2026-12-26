using System;
using System.Collections;
using System.IO;
using ThatNight.ChapterOne.Cinematic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        public void OnCeremonyInteraction()
        {
            if (currentScene == GameScene.Scene06_Ceremony)
                BeginSequence(PlayFullKhmerWeddingOpeningCinematic());
        }

        public void OnReceptionInteraction()
        {
            if (currentScene == GameScene.Scene07_Reception)
                BeginSequence(PlayFullKhmerWeddingOpeningCinematic());
        }

        /// <summary>
        /// Launches the flexible, modular AAA Khmer Wedding Opening Cinematic immediately after
        /// Bopha finishes her makeup conversation with Mother (also previewable via F6 in Play Mode).
        /// </summary>
        float cinematicBannerShownTime = -99f;
        bool cinematicBannerActive;
        bool cinematicBannerForceFullAlpha;
        WeddingCinematicOrchestrator activeCinematicOrchestrator;

        public void RegisterActiveOrchestrator(WeddingCinematicOrchestrator orchestrator)
        {
            activeCinematicOrchestrator = orchestrator;
        }

        public void UnregisterActiveOrchestrator(WeddingCinematicOrchestrator orchestrator)
        {
            if (activeCinematicOrchestrator == orchestrator)
                activeCinematicOrchestrator = null;
        }

        public void CleanupActiveWeddingCinematic()
        {
            if (activeCinematicOrchestrator != null)
            {
                var orch = activeCinematicOrchestrator;
                activeCinematicOrchestrator = null;
                orch.ForceCleanup();
            }
            if (ActivePictureOverlay)
                ActivePictureOverlay.Hide();
        }

        public bool IsCinematicLetterboxActive => cinematicLetterbox && !titleCard && !showIntroMenu;
        public bool IsHorrorBloodTitleActive => horrorBloodTitleActive && (horrorTitleBackdropAlpha > 0.004f || horrorTitleTextAlpha > 0.004f);
        public string ActiveTimeCaption => cinematicTimeCaption;
        public string ActiveCeremonyTitle => cinematicCeremonyTitle;
        public string ActiveCeremonyMeaning => cinematicCeremonyMeaning;

        public float EvaluateCeremonyBannerAlpha()
        {
            if (!cinematicBannerActive || string.IsNullOrEmpty(cinematicCeremonyTitle))
                return 0f;
            if (cinematicBannerForceFullAlpha)
                return 1f;
            float elapsed = Mathf.Max(0f, Time.time - cinematicBannerShownTime);
            const float fadeIn = 0.48f;
            const float hold = 8.2f;
            const float fadeOut = 0.85f;
            if (elapsed < fadeIn)
                return Mathf.SmoothStep(0f, 1f, elapsed / fadeIn);
            if (elapsed < fadeIn + hold)
                return 1f;
            if (elapsed < fadeIn + hold + fadeOut)
                return 1f - Mathf.SmoothStep(0f, 1f, (elapsed - fadeIn - hold) / fadeOut);
            return 0f;
        }

        IEnumerator PlayFullKhmerWeddingOpeningCinematic(
            bool captureReviewFrames = false,
            string captureDir = null,
            OpeningStartAct? startActOverride = null)
        {
            var cfg = openingConfig;
            if (cfg.cameraMotionScale <= 0.01f) cfg = OpeningFlowConfig.Default();
            if (cfg.backgroundAtmosphereMix <= 0.001f) cfg.backgroundAtmosphereMix = 0.62f;
            if (startActOverride.HasValue) cfg.startAct = startActOverride.Value;
            cinematicBannerForceFullAlpha = captureReviewFrames;
            try
            {
                var orchestrator = new WeddingCinematicOrchestrator();
                yield return orchestrator.RunFullOpeningCinematic(this, cfg, captureReviewFrames, captureDir);
            }
            finally
            {
                cinematicBannerForceFullAlpha = false;
            }
        }

        /// <summary>Runs the opening cinematic in fast visual-review capture mode, saving PNG frames for every shot.</summary>
        public void RunWeddingCinematicVisualReviewCapture(string outputDir = null, OpeningStartAct startAct = OpeningStartAct.AllActs)
        {
            CleanupActiveWeddingCinematic();
            StopAllCoroutines();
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

            string dir = string.IsNullOrEmpty(outputDir)
                ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures", "WeddingCinematicReview")
                : outputDir;
            StartCoroutine(RunCaptureThenLog(dir, startAct));
        }

        IEnumerator RunCaptureThenLog(string dir, OpeningStartAct startAct)
        {
            yield return PlayFullKhmerWeddingOpeningCinematic(captureReviewFrames: true, captureDir: dir, startActOverride: startAct);
            Debug.Log($"WEDDING_CINEMATIC_CAPTURE_COMPLETE dir={dir}");
        }

        // =========================================================================
        // CLEAN ORCHESTRATOR BRIDGE METHODS
        // =========================================================================

        public void PrepareForWeddingCinematic(bool entering)
        {
            if (entering)
            {
                SequenceBusy = true;
                LockPlayer();
                objective = "";
                objectiveVisible = false;
                cinematicLetterbox = true;
                if (explorer != null)
                {
                    explorer.CinematicOverride = true;
                    explorer.MovementLocked = true;
                    explorer.ControlsLocked = true;
                    explorer.GlanceLocked = true;
                    explorer.LookClamped = false;
                    explorer.IsSeated = false;
                    explorer.MuteForestWind = true;
                }
                // Guarantee Player visible body / Bride Full 3D Human Character stays hidden so a 2nd Bride never appears!
                var fpBody = FindFirstObjectByType<FirstPersonBody>(FindObjectsInactive.Include);
                if (fpBody && fpBody.lowerBody)
                    fpBody.lowerBody.gameObject.SetActive(false);
            }
            else
            {
                cinematicLetterbox = false;
                cinematicBannerActive = false;
                cinematicCaptionAlpha = 0f;
                cinematicTimeCaption = "";
                cinematicCeremonyTitle = "";
                cinematicCeremonyMeaning = "";
                horrorBloodTitleActive = false;
                horrorTitleBackdropAlpha = 0f;
                horrorTitleTextAlpha = 0f;
                horrorTitleAnimTime = 0f;
                cinematicEventKhmerName = "";
                cinematicEventEnglishName = "";
                cinematicEventNameActive = false;
                shake = 0f;
                SequenceBusy = false;
            }
        }

        public void SetCinematicBannerExternal(string timeText, string titleText, string meaningText)
        {
            bool changed = !cinematicBannerActive
                        || !string.Equals(cinematicCeremonyTitle, titleText, StringComparison.Ordinal)
                        || !string.Equals(cinematicTimeCaption, timeText, StringComparison.Ordinal);
            cinematicTimeCaption = timeText ?? "";
            cinematicCeremonyTitle = titleText ?? "";
            cinematicCeremonyMeaning = meaningText ?? "";
            cinematicBannerActive = !string.IsNullOrEmpty(cinematicCeremonyTitle);
            if (changed && cinematicBannerActive)
                cinematicBannerShownTime = Time.time;
            cinematicCaptionAlpha = cinematicBannerActive ? 1f : 0f;
        }

        public void HideCinematicBannerExternal()
        {
            cinematicBannerActive = false;
            cinematicCaptionAlpha = 0f;
            cinematicTimeCaption = "";
            cinematicCeremonyTitle = "";
            cinematicCeremonyMeaning = "";
        }

        public void SetFadeImmediate(float value) => fade = Mathf.Clamp01(value);
        public void SetCinematicLetterbox(bool enabled) => cinematicLetterbox = enabled;
        public void SetTitleCard(bool enabled) => titleCard = enabled;
        public void SetHorrorBloodTitle(bool active, float backdropAlpha, float textAlpha, float animTime)
        {
            horrorBloodTitleActive = active;
            horrorTitleBackdropAlpha = Mathf.Clamp(backdropAlpha, 0f, 0.85f);
            horrorTitleTextAlpha = Mathf.Clamp01(textAlpha);
            horrorTitleAnimTime = Mathf.Max(0f, animTime);
        }

        public void SetEventNameCaption(string khmerName, string englishName = null)
        {
            string kh = khmerName ?? "";
            string en = englishName ?? "";
            bool changed = !cinematicEventNameActive
                        || !string.Equals(cinematicEventKhmerName, kh, StringComparison.Ordinal)
                        || !string.Equals(cinematicEventEnglishName, en, StringComparison.Ordinal);
            cinematicEventKhmerName = kh;
            cinematicEventEnglishName = en;
            cinematicEventNameActive = !string.IsNullOrEmpty(kh);
            if (changed && cinematicEventNameActive)
                cinematicEventNameShownTime = Time.time;
        }

        public void ClearEventNameCaption()
        {
            cinematicEventNameActive = false;
            cinematicEventKhmerName = "";
            cinematicEventEnglishName = "";
        }
        public IEnumerator FadeToBlackExternal(float duration) => FadeToBlack(duration);
        public IEnumerator FadeFromBlackExternal(float duration) => FadeFromBlack(duration);
    }

    /// <summary>Lightweight procedural golden-white Pka Sla blossom petal shower for the afternoon Khmer ceremony.</summary>
    public sealed class PkaSlaPetalDrift : MonoBehaviour
    {
        const int Count = 84;
        Transform[] petals;
        Vector3[] vels;
        float[] phases;
        Vector3 origin;
        Material petalMat;

        public void Init(Vector3 center)
        {
            origin = center;
            petals = new Transform[Count];
            vels = new Vector3[Count];
            phases = new float[Count];

            petalMat = new Material(Shader.Find("Standard")) { color = new Color(1.0f, 0.96f, 0.78f) };
            petalMat.EnableKeyword("_EMISSION");
            petalMat.SetColor("_EmissionColor", new Color(0.98f, 0.88f, 0.50f) * 0.72f);

            Mesh petalMesh = KhmerMeshLibrary.SculptedFlowerPetal();
            for (int i = 0; i < Count; i++)
            {
                var p = new GameObject("Petal");
                p.transform.SetParent(transform, false);
                var mf = p.AddComponent<MeshFilter>(); mf.sharedMesh = petalMesh;
                var mr = p.AddComponent<MeshRenderer>(); mr.sharedMaterial = petalMat;
                p.transform.localScale = new Vector3(UnityEngine.Random.Range(0.026f, 0.044f), UnityEngine.Random.Range(0.022f, 0.038f), 1f);
                // Seed delicate jasmine blossoms gently across the couple's courtyard space (never giant discs over faces!)
                p.transform.position = origin + new Vector3(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(-1.3f, 1.1f), UnityEngine.Random.Range(-1.8f, 1.8f));
                petals[i] = p.transform;
                vels[i] = new Vector3(UnityEngine.Random.Range(-0.24f, 0.24f), UnityEngine.Random.Range(-0.72f, -0.34f), UnityEngine.Random.Range(-0.24f, 0.24f));
                phases[i] = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            }
        }

        void OnDestroy()
        {
            if (petalMat) Destroy(petalMat);
        }

        void Update()
        {
            if (petals == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < petals.Length; i++)
            {
                if (!petals[i]) continue;
                Vector3 pos = petals[i].position + vels[i] * dt;
                pos.x += Mathf.Sin(t * 2.4f + phases[i]) * 0.25f * dt;
                pos.z += Mathf.Cos(t * 2.1f + phases[i]) * 0.25f * dt;
                if (pos.y < origin.y - 3.3f)
                    pos = origin + new Vector3(UnityEngine.Random.Range(-1.7f, 1.7f), UnityEngine.Random.Range(0.2f, 1.4f), UnityEngine.Random.Range(-1.7f, 1.7f));
                petals[i].position = pos;
                petals[i].rotation = Quaternion.Euler(t * 60f + phases[i] * 50f, t * 45f, phases[i] * 90f);
            }
        }
    }
}
