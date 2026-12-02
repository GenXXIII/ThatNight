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
        /// Launches the modular 5-act AAA Khmer Wedding Opening Cinematic immediately after
        /// Bopha finishes her makeup conversation with Mother (also previewable via F6 in Play Mode).
        /// </summary>
        IEnumerator PlayFullKhmerWeddingOpeningCinematic(bool captureReviewFrames = false, string captureDir = null)
        {
            var orchestrator = new WeddingCinematicOrchestrator();
            yield return orchestrator.RunFullOpeningCinematic(this, captureReviewFrames, captureDir);
        }

        /// <summary>Runs the full opening cinematic in fast visual-review capture mode, saving PNG frames for every shot.</summary>
        public void RunWeddingCinematicVisualReviewCapture(string outputDir = null)
        {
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
            StartCoroutine(RunCaptureThenLog(dir));
        }

        IEnumerator RunCaptureThenLog(string dir)
        {
            yield return PlayFullKhmerWeddingOpeningCinematic(captureReviewFrames: true, captureDir: dir);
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
            }
            else
            {
                cinematicLetterbox = false;
                cinematicCaptionAlpha = 0f;
                cinematicTimeCaption = "";
                cinematicCeremonyTitle = "";
                cinematicCeremonyMeaning = "";
                shake = 0f;
                SequenceBusy = false;
            }
        }

        public void SetCinematicBannerExternal(string timeText, string titleText, string meaningText)
        {
            cinematicTimeCaption = timeText;
            cinematicCeremonyTitle = titleText;
            cinematicCeremonyMeaning = meaningText;
            cinematicCaptionAlpha = 1f;
        }

        public void HideCinematicBannerExternal()
        {
            cinematicCaptionAlpha = 0f;
            cinematicTimeCaption = "";
            cinematicCeremonyTitle = "";
            cinematicCeremonyMeaning = "";
        }

        public void SetFadeImmediate(float value) => fade = Mathf.Clamp01(value);
        public void SetCinematicLetterbox(bool enabled) => cinematicLetterbox = enabled;
        public void SetTitleCard(bool enabled) => titleCard = enabled;
        public IEnumerator FadeToBlackExternal(float duration) => FadeToBlack(duration);
        public IEnumerator FadeFromBlackExternal(float duration) => FadeFromBlack(duration);
    }

    /// <summary>Pulses the Cambodian wedding subwoofer cones and warm party lights to the Romvong bass beat.</summary>
    public sealed class CambodianBassPulse : MonoBehaviour
    {
        Transform[] cones;
        Vector3[] baseScales;
        Light[] lights;

        public void Init(Transform[] wooferCones, Light[] partyLights)
        {
            cones = wooferCones;
            lights = partyLights;
            baseScales = new Vector3[cones.Length];
            for (int i = 0; i < cones.Length; i++)
                baseScales[i] = cones[i] ? cones[i].localScale : Vector3.one;
        }

        void Update()
        {
            if (cones == null) return;
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 6.2f)), 3.0f);
            for (int i = 0; i < cones.Length; i++)
            {
                if (!cones[i]) continue;
                Vector3 b = baseScales[i];
                cones[i].localScale = new Vector3(b.x * (1f + beat * 0.08f), b.y * (1f + beat * 0.45f), b.z * (1f + beat * 0.08f));
            }
            if (lights != null)
            {
                for (int i = 0; i < lights.Length; i++)
                {
                    if (!lights[i]) continue;
                    lights[i].intensity = 2.6f + beat * 1.4f + Mathf.Sin(Time.time * 2.2f + i * 2.1f) * 0.5f;
                }
            }
        }
    }

    /// <summary>Lightweight procedural golden-white Pka Sla blossom petal shower for the afternoon Khmer ceremony.</summary>
    public sealed class PkaSlaPetalDrift : MonoBehaviour
    {
        const int Count = 42;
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

            petalMat = new Material(Shader.Find("Standard")) { color = new Color(1.0f, 0.95f, 0.72f) };
            petalMat.EnableKeyword("_EMISSION");
            petalMat.SetColor("_EmissionColor", new Color(0.95f, 0.86f, 0.45f) * 0.65f);

            for (int i = 0; i < Count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Quad);
                p.name = "Petal";
                p.transform.SetParent(transform, false);
                var col = p.GetComponent<Collider>(); if (col) Destroy(col);
                var mr = p.GetComponent<MeshRenderer>(); if (mr) mr.sharedMaterial = petalMat;
                p.transform.localScale = new Vector3(UnityEngine.Random.Range(0.05f, 0.09f), UnityEngine.Random.Range(0.03f, 0.06f), 1f);
                p.transform.position = origin + new Vector3(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(-0.5f, 1.8f), UnityEngine.Random.Range(-1.8f, 1.8f));
                petals[i] = p.transform;
                vels[i] = new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), UnityEngine.Random.Range(-0.75f, -0.35f), UnityEngine.Random.Range(-0.22f, 0.22f));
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
