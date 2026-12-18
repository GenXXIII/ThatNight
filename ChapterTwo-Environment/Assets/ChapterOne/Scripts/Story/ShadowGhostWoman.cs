using System;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum GhostAnimState
    {
        Hidden,
        Crying,
        Storytelling,
        AngerBuilding,
        AngryTurnAndNeckCircle,
        ScaryWalk,
        ThreatenLoom,
        FlyingNeckGrab
    }

    public sealed partial class ShadowGhostWoman : MonoBehaviour
    {
        [Header("Audio")]
        public AudioSource crySource;
        public AudioSource sfxSource;
        public AudioSource tensionSource;
        public AudioClip cryingClip;
        public AudioClip neckCrackClip;
        public AudioClip screamClip;
        public AudioClip tensionClimbClip;

        [Header("Visuals & Lighting")]
        public Transform modelRoot;
        public Light backRimLight;
        public Light faceSilhouetteLight;
        [Tooltip("Chapter 1 rule: keep the ghost's face hidden behind hair and shadow.")]
        public bool concealFaceInChapterOne = true;

        [Header("Skeleton Bones")]
        public Transform pelvis;
        public Transform spine;
        public Transform spine1;
        public Transform spine2;
        public Transform neck;
        public Transform head;
        public Transform lClavicle;
        public Transform rClavicle;
        public Transform lUpperArm;
        public Transform rUpperArm;
        public Transform lForearm;
        public Transform rForearm;
        public Transform lHand;
        public Transform rHand;
        public Transform lThigh;
        public Transform rThigh;
        public Transform lCalf;
        public Transform rCalf;
        public Transform lFoot;
        public Transform rFoot;

        public GhostAnimState State { get; private set; } = GhostAnimState.Hidden;

        float stateTimer;
        float totalAnimTime;
        Quaternion turnStartRot;
        Quaternion turnTargetRot;
        Vector3 stalkTarget;
        float walkSpeed;
        float walkStopDistance = 2.4f;
        Vector3 flyStartPos;
        Vector3 flyTargetNeckPos;
        Action onFullScreenImpact;
        bool impactFired;
        bool audioCryingEnabled;

        Transform cryBeaconTransform;
        AudioLowPassFilter cryLowPass;
        float targetCryVolume;
        float targetCryCutoff = 650f;
        bool fadingOutCrying;
        float fadeOutSpeed = 1.6f;

        // Unified single-flow ghost horror soundscape state (0% -> 60% -> 0% -> 100%)
        AudioLowPassFilter tensionLowPass;
        bool tensionActive;
        float currentTension;
        float targetTension;
        float tensionSmoothRate = 1.0f;

        void Awake()
        {
            CacheBones();
            EnforceChapterOneFaceConcealment();
            SetupAudio();
        }

        public void EnforceChapterOneFaceConcealment()
        {
            if (concealFaceInChapterOne && faceSilhouetteLight)
            {
                faceSilhouetteLight.intensity = 0f;
                faceSilhouetteLight.enabled = false;
            }
        }

        void SetupAudio()
        {
            if (!crySource)
            {
                var go = new GameObject("Ghost Cry Audio Beacon");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 1.45f;
                crySource = go.AddComponent<AudioSource>();
            }
            cryBeaconTransform = crySource.transform;
            cryLowPass = crySource.GetComponent<AudioLowPassFilter>();
            if (!cryLowPass) cryLowPass = crySource.gameObject.AddComponent<AudioLowPassFilter>();
            cryLowPass.cutoffFrequency = 1750f;
            cryLowPass.lowpassResonanceQ = 1.0f;

            crySource.clip = cryingClip;
            crySource.loop = true;
            crySource.playOnAwake = false;
            crySource.spatialBlend = 0.85f;
            crySource.dopplerLevel = 0f;
            crySource.maxDistance = 801f;
            crySource.minDistance = 800f;
            crySource.rolloffMode = AudioRolloffMode.Linear;

            if (!sfxSource)
            {
                var go2 = new GameObject("Ghost SFX Audio");
                go2.transform.SetParent(transform, false);
                go2.transform.localPosition = Vector3.up * 1.55f;
                sfxSource = go2.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0.35f;
            sfxSource.minDistance = 2f;
            sfxSource.maxDistance = 40f;

            // Unified single-flow ghost horror soundscape (2D non-spatial so dread wraps seamlessly around player)
            if (!tensionSource)
            {
                var go3 = new GameObject("Ghost Horror Sound Flow");
                go3.transform.SetParent(transform, false);
                tensionSource = go3.AddComponent<AudioSource>();
            }
            tensionLowPass = tensionSource.GetComponent<AudioLowPassFilter>();
            if (!tensionLowPass) tensionLowPass = tensionSource.gameObject.AddComponent<AudioLowPassFilter>();
            tensionLowPass.cutoffFrequency = 175f;
            tensionLowPass.lowpassResonanceQ = 1.1f;
            tensionSource.clip = tensionClimbClip;
            tensionSource.loop = true;
            tensionSource.playOnAwake = false;
            tensionSource.spatialBlend = 0f;
            tensionSource.volume = 0f;
            tensionSource.pitch = 0.84f;
        }

        // =========================================================================
        // UNIFIED SINGLE-FLOW GHOST HORROR AUDIO (0% -> 60% -> 0% -> 100%)
        // =========================================================================

        public void StartHorrorTension(float initialIntensity01 = 0.0f)
        {
            if (!tensionSource) SetupAudio();
            if (!tensionClimbClip) return;

            tensionActive = true;
            currentTension = Mathf.Clamp01(initialIntensity01);
            targetTension = currentTension;
            tensionSmoothRate = 0.55f;

            if (tensionSource.clip != tensionClimbClip) tensionSource.clip = tensionClimbClip;
            if (!tensionSource.isPlaying)
            {
                tensionSource.time = 0f;
                tensionSource.Play();
            }
            UpdateHorrorTensionAudio();
        }

        public void SetHorrorTension(float intensity01, float smoothRate = 0.75f)
        {
            if (!tensionActive) StartHorrorTension(0.0f);
            targetTension = Mathf.Clamp01(intensity01);
            tensionSmoothRate = Mathf.Max(0.15f, smoothRate);
        }

        public void StopHorrorTension(bool immediate = true)
        {
            tensionActive = false;
            targetTension = 0f;
            if (immediate)
            {
                currentTension = 0f;
                if (tensionSource) { tensionSource.volume = 0f; if (tensionSource.isPlaying) tensionSource.Stop(); }
                if (sfxSource && sfxSource.isPlaying) sfxSource.Stop();
            }
        }

        void UpdateHorrorTensionAudio()
        {
            if (!tensionSource) return;
            if (!tensionActive && currentTension <= 0.001f)
            {
                if (tensionSource.isPlaying) tensionSource.Stop();
                return;
            }

            float dt = Time.deltaTime;
            float rate = tensionActive ? tensionSmoothRate : 3.2f;
            currentTension = Mathf.MoveTowards(currentTension, targetTension, rate * dt * 0.35f);
            currentTension = Mathf.Lerp(currentTension, targetTension, 1f - Mathf.Exp(-rate * dt));

            float t = Mathf.Clamp01(currentTension);

            // ONE continuous cohesive horror sound flow (plays ONLY once player reaches the ghost):
            // - 0% -> 60% smooth dread swell across Storytelling, Anger, Turn & ScaryWalk
            // - 60% -> 0% eerie vacuum hush during ThreatenLoom right before flying
            // - 0% -> 100% unified climax eruption on FlyingNeckGrab (harmonized with Scream.wav!)
            float vol = t <= 0.002f ? 0f : Mathf.Lerp(0f, 0.96f, Mathf.Pow(t, 1.25f));
            float pitch = Mathf.Lerp(0.84f, 1.18f, t);
            float cutoff = Mathf.Lerp(175f, 18000f, Mathf.Pow(t, 2.0f));

            tensionSource.volume = tensionActive ? vol : vol * Mathf.Clamp01(t * 4f);
            tensionSource.pitch = pitch;
            if (tensionLowPass)
            {
                tensionLowPass.cutoffFrequency = cutoff;
                tensionLowPass.lowpassResonanceQ = Mathf.Lerp(1.05f, 2.25f, t);
            }
        }

        // =========================================================================
        // CRYING AUDIO
        // =========================================================================

        public void SetCryProximity(float proximity01)
        {
            if (!crySource) SetupAudio();
            if (fadingOutCrying) return;
            float p = Mathf.Clamp01(proximity01);
            // Smooth low-to-high distance curve (20% lower overall: max 0.70f at 100%, 0.14f at 20% Big Tree, subtle distant whisper at wake-up)
            targetCryVolume = p <= 0.001f ? 0f : Mathf.Lerp(0.045f, 0.70f, p);
            targetCryCutoff = Mathf.Lerp(2200f, 14000f, p);
        }

        public void SetCryBeaconWorldPosition(Vector3 worldPos, float proximity01 = 0.0f)
        {
            if (!crySource) SetupAudio();
            cryBeaconTransform.position = worldPos;
            SetCryProximity(proximity01);
        }

        public void LockCryBeaconToBody(float proximity01 = 0.85f)
        {
            if (!crySource) SetupAudio();
            cryBeaconTransform.localPosition = Vector3.up * 1.45f;
            SetCryProximity(proximity01);
        }

        public void SetCryingAudioActive(bool active, float initialProximity01 = 0.0f, bool fadeInFromSilence = false)
        {
            audioCryingEnabled = active;
            fadingOutCrying = false;
            if (!crySource) SetupAudio();
            if (active)
            {
                if (cryingClip && crySource.clip != cryingClip) crySource.clip = cryingClip;
                SetCryProximity(initialProximity01);
                crySource.volume = fadeInFromSilence ? 0f : targetCryVolume;
                if (cryLowPass) cryLowPass.cutoffFrequency = targetCryCutoff;
                if (crySource.clip && !crySource.isPlaying) crySource.Play();
            }
            else
            {
                targetCryVolume = 0f;
                if (crySource.isPlaying) crySource.Stop();
            }
        }

        public void FadeOutAndStopCrying(float fadeDuration = 0.55f)
        {
            audioCryingEnabled = false;
            targetCryVolume = 0f;
            if (!crySource || !crySource.isPlaying)
            {
                fadingOutCrying = false;
                return;
            }
            if (fadeDuration <= 0.02f)
            {
                fadingOutCrying = false;
                crySource.volume = 0f;
                crySource.Stop();
                return;
            }
            fadingOutCrying = true;
            fadeOutSpeed = Mathf.Max(0.1f, crySource.volume / fadeDuration);
        }

        // =========================================================================
        // GHOST STATE MACHINE
        // =========================================================================

        public void UpdateStalkTarget(Vector3 targetPos, float stopDist = 2.45f)
        {
            stalkTarget = targetPos;
            walkStopDistance = Mathf.Max(1.0f, stopDist);
        }

        public void SetState(GhostAnimState next, Vector3 targetPos = default, Action impactCallback = null)
        {
            CacheBones();
            State = next;
            stateTimer = 0f;
            impactFired = false;

            if (next == GhostAnimState.Hidden)
            {
                SetCryingAudioActive(false);
                StopHorrorTension(immediate: true);
                if (modelRoot) modelRoot.gameObject.SetActive(false);
                if (backRimLight) backRimLight.enabled = false;
                if (faceSilhouetteLight) faceSilhouetteLight.enabled = false;
                return;
            }

            if (modelRoot) modelRoot.gameObject.SetActive(true);
            if (backRimLight) backRimLight.enabled = true;

            switch (next)
            {
                case GhostAnimState.Crying:
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = false;
                    if (audioCryingEnabled && crySource && crySource.clip && !crySource.isPlaying)
                        crySource.Play();
                    break;

                case GhostAnimState.Storytelling:
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = false;
                    FadeOutAndStopCrying(0.45f);
                    break;

                case GhostAnimState.AngerBuilding:
                    SetCryingAudioActive(false);
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = false;
                    SetHorrorTension(0.38f, 0.70f);
                    break;

                case GhostAnimState.AngryTurnAndNeckCircle:
                    SetCryingAudioActive(false);
                    turnStartRot = transform.rotation;
                    Vector3 toBride = targetPos - transform.position;
                    toBride.y = 0f;
                    turnTargetRot = toBride.sqrMagnitude > 0.01f
                        ? Quaternion.LookRotation(toBride.normalized)
                        : transform.rotation * Quaternion.Euler(0f, 180f, 0f);
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = !concealFaceInChapterOne;
                    // Climbs smoothly up toward 47% dread as she turns and glances at the player
                    SetHorrorTension(0.45f, 1.00f);
                    if (sfxSource && neckCrackClip)
                    {
                        sfxSource.spatialBlend = 0.35f;
                        sfxSource.PlayOneShot(neckCrackClip, 0.45f);
                    }
                    break;

                case GhostAnimState.ScaryWalk:
                    SetCryingAudioActive(false);
                    stalkTarget = targetPos;
                    walkSpeed = 1.05f;
                    onFullScreenImpact = impactCallback;
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = !concealFaceInChapterOne;
                    // Peaks smoothly at 50% tension while stalking forward as player stumbles back
                    SetHorrorTension(0.50f, 1.05f);
                    break;

                case GhostAnimState.ThreatenLoom:
                    SetCryingAudioActive(false);
                    stalkTarget = targetPos;
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = !concealFaceInChapterOne;
                    // CLASSIC HORROR VACUUM DROP: 50% -> 0% eerie dead silence while standing looming before flight!
                    SetHorrorTension(0.0f, 2.6f);
                    break;

                case GhostAnimState.FlyingNeckGrab:
                    SetCryingAudioActive(false);
                    flyStartPos = transform.position;
                    // Aim directly toward the player's neck/throat (just below eye level)
                    flyTargetNeckPos = targetPos - Vector3.up * 0.14f;
                    onFullScreenImpact = impactCallback;
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = !concealFaceInChapterOne;
                    // ONE UNIFIED HIGH-SCARE 0% -> 100% FLYING JUMPSCARE FLOW (stop background loop so zero muddy overlap!)
                    StopHorrorTension(immediate: true);
                    if (sfxSource && screamClip)
                    {
                        sfxSource.spatialBlend = 0f; // Full 2D surround 100% high-scare jumpscare!
                        sfxSource.pitch = 1.0f;
                        sfxSource.PlayOneShot(screamClip, 1.0f);
                    }
                    break;
            }
        }

        /// <summary>Returns the ghost's eye-level world position (or charging head/hands during Superman flight).</summary>
        public Vector3 GetHeadWorldPosition()
        {
            if (head) return head.position + (State == GhostAnimState.FlyingNeckGrab ? Vector3.zero : Vector3.up * 0.09f);
            return transform.position + Vector3.up * 1.62f;
        }

        void Update()
        {
            UpdateCryingAudio();
            UpdateHorrorTensionAudio();
            if (State == GhostAnimState.Hidden) return;

            float dt = Time.deltaTime;
            stateTimer += dt;
            totalAnimTime += dt;

            if (State == GhostAnimState.AngerBuilding)
            {
                float angerClimb = Mathf.Lerp(0.36f, 0.42f, Mathf.Clamp01(stateTimer / 3.0f));
                SetHorrorTension(angerClimb, 0.75f);
            }
            else if (State == GhostAnimState.AngryTurnAndNeckCircle)
            {
                float turnU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((stateTimer - 0.30f) / 2.15f));
                transform.rotation = Quaternion.Slerp(turnStartRot, turnTargetRot, turnU);

                // Builds steadily toward 47% dread as she glances directly at the player (peaking at 50% on ScaryWalk)
                float glanceClimb = Mathf.Lerp(0.42f, 0.47f, turnU);
                SetHorrorTension(glanceClimb, 1.15f);
            }
            else if (State == GhostAnimState.ScaryWalk)
            {
                Vector3 toTarget = stalkTarget - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist > 0.05f)
                {
                    Vector3 dir = toTarget / dist;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 6.5f);
                    if (dist > walkStopDistance)
                    {
                        float stridePhase = Mathf.Abs(Mathf.Sin(stateTimer * 3.4f));
                        float stepMomentum = 0.48f + 0.68f * Mathf.SmoothStep(0f, 1f, stridePhase);
                        transform.position += dir * (walkSpeed * stepMomentum * dt);
                    }
                }
            }
            else if (State == GhostAnimState.ThreatenLoom)
            {
                // Keep facing player steadily while delivering "You will pay back!"
                Vector3 toTarget = stalkTarget - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toTarget.normalized), dt * 8f);
            }
            else if (State == GhostAnimState.FlyingNeckGrab)
            {
                // Superman horizontal supernatural flight straight toward the player's throat/neck!
                // (Audio plays ONE clean high-scare Scream.wav flow triggered on state entry — zero loop overlap!)

                // Brief 0.14s eerie lift-off surge, then explosive accelerating horizontal flight
                float launchU = Mathf.Clamp01(stateTimer / 0.14f);
                Vector3 toNeck = flyTargetNeckPos - transform.position;
                Vector3 horiz = new(toNeck.x, 0f, toNeck.z);
                if (horiz.sqrMagnitude > 0.005f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(horiz.normalized), dt * 18f);

                float dist = toNeck.magnitude;
                if (dist > 0.05f)
                {
                    // Aim root height so her outstretched horizontal torso/hands fly straight at player's throat level
                    Vector3 desiredRootTarget = new(
                        flyTargetNeckPos.x,
                        Mathf.Lerp(flyStartPos.y + 0.35f, flyTargetNeckPos.y - 0.58f, launchU),
                        flyTargetNeckPos.z);
                    Vector3 flyVec = desiredRootTarget - transform.position;
                    float flyDist = flyVec.magnitude;
                    float speed = Mathf.Lerp(2.4f, 11.8f, Mathf.Pow(Mathf.Clamp01(stateTimer / 0.38f), 1.3f));
                    if (flyDist > 0.01f)
                        transform.position += (flyVec / flyDist) * Mathf.Min(flyDist, speed * dt);
                }

                // Trigger violent neck-grab impact the instant her flying hands reach the player's throat!
                Vector3 handFrontPos = head ? (head.position + transform.forward * 0.42f) : (transform.position + Vector3.up * 1.25f + transform.forward * 0.55f);
                if (!impactFired && (Vector3.Distance(handFrontPos, flyTargetNeckPos) <= 0.52f || horiz.magnitude <= 0.62f || stateTimer >= 1.35f))
                {
                    impactFired = true;
                    onFullScreenImpact?.Invoke();
                }
            }
        }

        void UpdateCryingAudio()
        {
            if (!crySource) return;
            if (fadingOutCrying)
            {
                crySource.volume = Mathf.MoveTowards(crySource.volume, 0f, fadeOutSpeed * Time.deltaTime);
                if (crySource.volume <= 0.002f)
                {
                    crySource.volume = 0f;
                    if (crySource.isPlaying) crySource.Stop();
                    fadingOutCrying = false;
                }
                return;
            }
            if (audioCryingEnabled && crySource.isPlaying)
            {
                crySource.volume = Mathf.Lerp(crySource.volume, targetCryVolume, Time.deltaTime * 3.0f);
                if (cryLowPass)
                    cryLowPass.cutoffFrequency = Mathf.Lerp(cryLowPass.cutoffFrequency, targetCryCutoff, Time.deltaTime * 3.0f);
            }
        }
    }
}
