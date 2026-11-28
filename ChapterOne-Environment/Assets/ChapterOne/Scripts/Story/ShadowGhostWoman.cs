// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// ShadowGhostWoman.cs — Crying Shadow Apparition at the Sacred Tree
//
// Starts beneath the colossal Sacred Tree with ONLY her back visible to the
// Bride while weeping and reliving her tragic betrayal. When her sadness turns
// into fury, crying stops, she slowly turns around with an unnatural circling
// neck, and stalks toward the Bride in a terrifying shadow pose — her dark
// shadowed face clearly silhouetted — until she fills the entire screen.
// ============================================================================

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
        FullScreenLunge
    }

    public sealed class ShadowGhostWoman : MonoBehaviour
    {
        [Header("Audio")]
        public AudioSource crySource;
        public AudioSource sfxSource;
        public AudioClip cryingClip;
        public AudioClip neckCrackClip;
        public AudioClip screamClip;

        [Header("Visuals & Lighting")]
        public Transform modelRoot;
        public Light backRimLight;
        public Light faceSilhouetteLight;

        [Header("Skeleton Bones")]
        public Transform pelvis;
        public Transform spine;
        public Transform spine1;
        public Transform spine2;
        public Transform neck;
        public Transform head;
        public Transform lUpperArm;
        public Transform rUpperArm;
        public Transform lForearm;
        public Transform rForearm;
        public Transform lThigh;
        public Transform rThigh;
        public Transform lCalf;
        public Transform rCalf;

        public GhostAnimState State { get; private set; } = GhostAnimState.Hidden;

        Vector3 pelvisRestPos;
        Quaternion pelvisRestRot;
        Quaternion spineRest, spine1Rest, spine2Rest, neckRest, headRest;
        Quaternion lArmRest, rArmRest, lForeRest, rForeRest;
        Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest;
        bool bonesCached;

        float stateTimer;
        float nextWalkCrackTime;
        Quaternion turnStartRot;
        Quaternion turnTargetRot;
        Vector3 stalkTarget;
        float walkSpeed;
        float lungeSpeed;
        Action onFullScreenImpact;
        bool impactFired;
        bool audioCryingEnabled;

        Transform cryBeaconTransform;
        AudioLowPassFilter cryLowPass;
        float targetCryVolume;
        float targetCryCutoff = 650f;
        bool fadingOutCrying;
        float fadeOutSpeed = 1.6f;

        void Awake()
        {
            CacheBones();
            ApplyShadowMaterials();
            SetupAudio();
        }

        public void CacheBones()
        {
            if (bonesCached) return;
            Transform searchRoot = modelRoot ? modelRoot : transform;

            if (!pelvis) pelvis = FindBone(searchRoot, "Bip01");
            if (!spine) spine = FindBone(searchRoot, "Bip01 Spine");
            if (!spine1) spine1 = FindBone(searchRoot, "Bip01 Spine1");
            if (!spine2) spine2 = FindBone(searchRoot, "Bip01 Spine2");
            if (!neck) neck = FindBone(searchRoot, "Bip01 Neck");
            if (!head) head = FindBone(searchRoot, "Bip01 Head");
            if (!lUpperArm) lUpperArm = FindBone(searchRoot, "Bip01 L UpperArm");
            if (!rUpperArm) rUpperArm = FindBone(searchRoot, "Bip01 R UpperArm");
            if (!lForearm) lForearm = FindBone(searchRoot, "Bip01 L Forearm");
            if (!rForearm) rForearm = FindBone(searchRoot, "Bip01 R Forearm");
            if (!lThigh) lThigh = FindBone(searchRoot, "Bip01 L Thigh");
            if (!rThigh) rThigh = FindBone(searchRoot, "Bip01 R Thigh");
            if (!lCalf) lCalf = FindBone(searchRoot, "Bip01 L Calf");
            if (!rCalf) rCalf = FindBone(searchRoot, "Bip01 R Calf");

            if (pelvis) { pelvisRestPos = pelvis.localPosition; pelvisRestRot = pelvis.localRotation; }
            if (spine) spineRest = spine.localRotation;
            if (spine1) spine1Rest = spine1.localRotation;
            if (spine2) spine2Rest = spine2.localRotation;
            if (neck) neckRest = neck.localRotation;
            if (head) headRest = head.localRotation;
            if (lUpperArm) lArmRest = lUpperArm.localRotation;
            if (rUpperArm) rArmRest = rUpperArm.localRotation;
            if (lForearm) lForeRest = lForearm.localRotation;
            if (rForearm) rForeRest = rForearm.localRotation;
            if (lThigh) lThighRest = lThigh.localRotation;
            if (rThigh) rThighRest = rThigh.localRotation;
            if (lCalf) lCalfRest = lCalf.localRotation;
            if (rCalf) rCalfRest = rCalf.localRotation;

            bonesCached = true;
        }

        public void ApplyShadowMaterials()
        {
            var standardShader = Shader.Find("Standard");
            if (!standardShader) return;

            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = smr.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                // Keep her looking like a REAL, terrifying corpse-pale human ghost (real skin/face normals
                // and wet dark hair lit by cold moonlight — NOT a flat black unlit cutout!).
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    var mat = src != null ? new Material(src) : new Material(standardShader);
                    if (mat.shader == null || mat.shader.name.StartsWith("Unlit/", StringComparison.Ordinal))
                        mat.shader = standardShader;

                    if (i == 2)
                    {
                        // Slot 2: Hair / eyelashes alpha cutout — damp jet-black hair
                        mat.name = "GhostRealHair_Runtime";
                        mat.SetFloat("_Mode", 1f); // Cutout
                        mat.EnableKeyword("_ALPHATEST_ON");
                        mat.DisableKeyword("_ALPHABLEND_ON");
                        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                        mat.renderQueue = 2450;
                        mat.color = new Color(0.06f, 0.07f, 0.09f, 1f);
                        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.42f);
                        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.08f);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                    }
                    else if (i == 1)
                    {
                        // Slot 1: Real human head/face — deathly corpse-pale cold moonlit skin
                        mat.name = "GhostRealHead_Runtime";
                        mat.color = new Color(0.70f, 0.78f, 0.84f, 1f);
                        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.22f);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                        if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.15f);
                        // Faint cold pale moonlight luminescence so her eerie face stays readable in the glade
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(0.052f, 0.072f, 0.090f));
                    }
                    else
                    {
                        // Slot 0: Real human body & funeral-pale darkened garments
                        mat.name = "GhostRealBody_Runtime";
                        mat.color = new Color(0.46f, 0.52f, 0.58f, 1f);
                        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.14f);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(0.032f, 0.044f, 0.056f));
                    }
                    mats[i] = mat;
                }
                smr.sharedMaterials = mats;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                smr.receiveShadows = true;
            }
        }

        void SetupAudio()
        {
            if (!crySource)
            {
                var go = new GameObject("Ghost Cry Audio Beacon");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * 1.15f;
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
            // Clear 3D directional panning straight toward the ghost from spawn (~560m) with
            // guaranteed zero hidden Unity rolloff loss; SetCryProximity() controls exact volume!
            crySource.spatialBlend = 0.85f;
            crySource.dopplerLevel = 0f;
            crySource.maxDistance = 801f;
            crySource.minDistance = 800f;
            crySource.rolloffMode = AudioRolloffMode.Linear;

            if (!sfxSource)
            {
                var go2 = new GameObject("Ghost SFX Audio");
                go2.transform.SetParent(transform, false);
                go2.transform.localPosition = Vector3.up * 1.45f;
                sfxSource = go2.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0.45f;
            sfxSource.minDistance = 2f;
            sfxSource.maxDistance = 40f;
        }

        /// <summary>
        /// Sets how close the player is to the ghost (0 = far away, barely audible & muffled;
        /// 1 = right behind her, clear & chillingly close). Volume and low-pass clarity
        /// glide smoothly every frame so the player hears it grow little by little.
        /// </summary>
        public void SetCryProximity(float proximity01)
        {
            if (!crySource) SetupAudio();
            if (fadingOutCrying) return;
            float p = Mathf.Clamp01(proximity01);
            // Clearly audible haunting start (0.22) before waking -> smoothly builds little by little to 0.82 up close
            float eased = Mathf.Pow(p, 1.25f);
            targetCryVolume = Mathf.Lerp(0.22f, 0.82f, eased);
            // Distant forest muffling at spawn (2,200 Hz) -> crystal clear 12,000 Hz right behind her
            targetCryCutoff = Mathf.Lerp(2200f, 12000f, Mathf.Pow(p, 1.15f));
        }

        /// <summary>
        /// Moves the 3D crying audio source to guide the player around each winding forest bend,
        /// then snaps it back onto the Ghost Woman at the Sacred Tree.
        /// </summary>
        public void SetCryBeaconWorldPosition(Vector3 worldPos, float proximity01 = 0.0f)
        {
            if (!crySource) SetupAudio();
            cryBeaconTransform.position = worldPos;
            SetCryProximity(proximity01);
        }

        public void LockCryBeaconToBody(float proximity01 = 0.85f)
        {
            if (!crySource) SetupAudio();
            cryBeaconTransform.localPosition = Vector3.up * 1.15f;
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

        /// <summary>
        /// Smoothly fades out and completely stops the crying audio once the player reaches the ghost.
        /// </summary>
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

        public void SetState(GhostAnimState next, Vector3 targetPos = default, Action impactCallback = null)
        {
            CacheBones();
            State = next;
            stateTimer = 0f;
            impactFired = false;

            if (next == GhostAnimState.Hidden)
            {
                SetCryingAudioActive(false);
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
                    // Crying has already stopped when the player reached the ghost.
                    FadeOutAndStopCrying(0.35f);
                    break;

                case GhostAnimState.AngerBuilding:
                    // Crying stops completely as grief turns to cold hatred (still facing away)
                    SetCryingAudioActive(false);
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = false;
                    break;

                case GhostAnimState.AngryTurnAndNeckCircle:
                    SetCryingAudioActive(false);
                    turnStartRot = transform.rotation;
                    Vector3 toBride = targetPos - transform.position;
                    toBride.y = 0f;
                    turnTargetRot = toBride.sqrMagnitude > 0.01f
                        ? Quaternion.LookRotation(toBride.normalized)
                        : transform.rotation * Quaternion.Euler(0f, 180f, 0f);
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = true;
                    if (sfxSource && neckCrackClip) sfxSource.PlayOneShot(neckCrackClip, 1.0f);
                    break;

                case GhostAnimState.ScaryWalk:
                    SetCryingAudioActive(false);
                    stalkTarget = targetPos;
                    walkSpeed = 1.12f;
                    nextWalkCrackTime = 0.65f;
                    onFullScreenImpact = impactCallback;
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = true;
                    break;

                case GhostAnimState.FullScreenLunge:
                    SetCryingAudioActive(false);
                    stalkTarget = targetPos;
                    lungeSpeed = 6.2f;
                    onFullScreenImpact = impactCallback;
                    if (faceSilhouetteLight) faceSilhouetteLight.enabled = true;
                    if (sfxSource && screamClip) sfxSource.PlayOneShot(screamClip, 1.0f);
                    break;
            }
        }

        public Vector3 GetHeadWorldPosition()
        {
            if (head) return head.position;
            return transform.position + Vector3.up * 1.52f;
        }

        void Update()
        {
            UpdateCryingAudio();
            if (State == GhostAnimState.Hidden) return;
            stateTimer += Time.deltaTime;

            if (State == GhostAnimState.AngryTurnAndNeckCircle)
            {
                // Slowly rise & turn around toward the Bride between t=0.55s and t=2.65s
                float turnU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((stateTimer - 0.55f) / 2.1f));
                transform.rotation = Quaternion.Slerp(turnStartRot, turnTargetRot, turnU);
            }
            else if (State == GhostAnimState.ScaryWalk)
            {
                // Occasional sickening joint/bone crack as her contorted body lurches forward!
                if (neckCrackClip && sfxSource && stateTimer >= nextWalkCrackTime)
                {
                    sfxSource.pitch = UnityEngine.Random.Range(0.92f, 1.12f);
                    sfxSource.PlayOneShot(neckCrackClip, 0.55f);
                    nextWalkCrackTime = stateTimer + UnityEngine.Random.Range(1.75f, 2.55f);
                }

                Vector3 toTarget = stalkTarget - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist > 0.05f)
                {
                    Quaternion look = Quaternion.LookRotation(toTarget.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 6f);
                    // Uncanny stop-start stuttering lurch (pauses slightly then jerks forward weirdly!)
                    float stutter = Mathf.Pow(Mathf.Abs(Mathf.Sin(stateTimer * 3.8f)), 0.55f);
                    float lurch = 0.28f + 1.05f * stutter;
                    float paceBoost = Mathf.Lerp(1.0f, 1.60f, Mathf.InverseLerp(6.0f, 1.4f, dist));
                    transform.position += toTarget.normalized * (walkSpeed * lurch * paceBoost * Time.deltaTime);
                }

                // When very close, transition seamlessly into the final lunge that fills the screen
                if (!impactFired && dist <= 1.35f)
                {
                    SetState(GhostAnimState.FullScreenLunge, stalkTarget, onFullScreenImpact);
                }
            }
            else if (State == GhostAnimState.FullScreenLunge)
            {
                Vector3 toTarget = stalkTarget - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist > 0.05f)
                {
                    transform.rotation = Quaternion.LookRotation(toTarget.normalized);
                    transform.position += toTarget.normalized * (lungeSpeed * Time.deltaTime);
                }
                // Stop right in front of the camera so her dark shadowed face fills the full screen!
                if (!impactFired && dist <= 0.42f)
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

        void LateUpdate()
        {
            if (!bonesCached || State == GhostAnimState.Hidden) return;
            ApplyPose();
        }

        void ApplyPose()
        {
            float t = stateTimer;
            switch (State)
            {
                case GhostAnimState.Crying:
                {
                    // Standing full-height (tall as the player!) facing the giant tree, shoulders hunched & sobbing
                    // with hands raised to her bowed face — never shrunk tiny onto the ground!
                    float sob = Mathf.Sin(t * 7.2f) * 0.5f + Mathf.Sin(t * 3.1f) * 0.5f;
                    SetPelvisOffset(new Vector3(0f, -0.02f, 0f), 0f, 0f, 0f);
                    SetBone(spine, spineRest, 12f + sob * 2.2f, 0f, 0f);
                    SetBone(spine1, spine1Rest, 10f + sob * 1.8f, 0f, 0f);
                    SetBone(spine2, spine2Rest, 10f, 0f, 0f);
                    SetBone(neck, neckRest, 18f, 0f, 0f);
                    SetBone(head, headRest, 22f + sob * 3.5f, Mathf.Sin(t * 2.1f) * 4f, 0f);

                    SetArmPose(lUpperArm, lArmRest, -72f, 18f, -10f);
                    SetArmPose(rUpperArm, rArmRest, -72f, -18f, 10f);
                    SetBone(lForearm, lForeRest, -104f, 0f, 0f);
                    SetBone(rForearm, rForeRest, -104f, 0f, 0f);

                    SetBone(lThigh, lThighRest, -2f, 0f, 0f);
                    SetBone(rThigh, rThighRest, -2f, 0f, 0f);
                    SetBone(lCalf, lCalfRest, 4f, 0f, 0f);
                    SetBone(rCalf, rCalfRest, 4f, 0f, 0f);
                    break;
                }

                case GhostAnimState.Storytelling:
                {
                    // Standing full-height facing away, gently swaying & trembling with grief while speaking
                    float sway = Mathf.Sin(t * 2.0f);
                    float tremble = Mathf.Sin(t * 8.2f) * 1.4f;
                    SetPelvisOffset(new Vector3(0f, -0.02f, 0f), 0f, 0f, 0f);
                    SetBone(spine, spineRest, 10f + tremble * 0.6f, sway * 3.5f, 0f);
                    SetBone(spine1, spine1Rest, 8f, 0f, 0f);
                    SetBone(spine2, spine2Rest, 8f, sway * 2.5f, 0f);
                    SetBone(neck, neckRest, 12f, 0f, 0f);
                    SetBone(head, headRest, 14f + tremble, sway * 6f, sway * 4f);

                    SetArmPose(lUpperArm, lArmRest, -42f, 12f, -10f);
                    SetArmPose(rUpperArm, rArmRest, -42f, -12f, 10f);
                    SetBone(lForearm, lForeRest, -72f, 0f, 0f);
                    SetBone(rForearm, rForeRest, -72f, 0f, 0f);

                    SetBone(lThigh, lThighRest, -2f, 0f, 0f);
                    SetBone(rThigh, rThighRest, -2f, 0f, 0f);
                    SetBone(lCalf, lCalfRest, 4f, 0f, 0f);
                    SetBone(rCalf, rCalfRest, 4f, 0f, 0f);
                    break;
                }

                case GhostAnimState.AngerBuilding:
                {
                    // Crying stops — she slowly straightens tall and rigid, trembling with cold hatred, STILL back turned
                    float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.2f));
                    float shiver = Mathf.Sin(t * 26f) * (1.2f + rise * 2.5f);
                    SetPelvisOffset(new Vector3(0f, -0.02f, 0f), 0f, 0f, 0f);
                    SetBone(spine, spineRest, Mathf.Lerp(10f, 2f, rise), 0f, shiver * 0.35f);
                    SetBone(spine1, spine1Rest, Mathf.Lerp(8f, 3f, rise), 0f, 0f);
                    SetBone(spine2, spine2Rest, Mathf.Lerp(8f, 3f, rise), 0f, -shiver * 0.35f);
                    SetBone(neck, neckRest, Mathf.Lerp(12f, -4f, rise), 0f, shiver * 0.8f);
                    SetBone(head, headRest, Mathf.Lerp(14f, -6f, rise), 0f, shiver);

                    SetArmPose(lUpperArm, lArmRest, Mathf.Lerp(-32f, 4f, rise), 0f, -6f);
                    SetArmPose(rUpperArm, rArmRest, Mathf.Lerp(-32f, 4f, rise), 0f, 6f);
                    SetBone(lForearm, lForeRest, Mathf.Lerp(-60f, -14f, rise), 0f, 0f);
                    SetBone(rForearm, rForeRest, Mathf.Lerp(-60f, -14f, rise), 0f, 0f);

                    SetBone(lThigh, lThighRest, 0f, 0f, 0f);
                    SetBone(rThigh, rThighRest, 0f, 0f, 0f);
                    SetBone(lCalf, lCalfRest, 4f, 0f, 0f);
                    SetBone(rCalf, rCalfRest, 4f, 0f, 0f);
                    break;
                }

                case GhostAnimState.AngryTurnAndNeckCircle:
                {
                    // Standing firmly on both feet, slowly turning toward the Bride with violent bone-cracking head snaps!
                    float snapStep = Mathf.Floor(t * 2.2f);
                    float snapTwitch = Mathf.Sin(t * 34f) * 4.5f;
                    SetPelvisOffset(new Vector3(0f, -0.02f, 0f), 0f, 0f, 0f);
                    SetBone(lThigh, lThighRest, 0f, 0f, 0f);
                    SetBone(rThigh, rThighRest, 0f, 0f, 0f);
                    SetBone(lCalf, lCalfRest, 4f, 0f, 0f);
                    SetBone(rCalf, rCalfRest, 4f, 0f, 0f);

                    // Unnatural asymmetric hunched/twisted upper torso as she turns
                    SetBone(spine, spineRest, 4f, 6f, 8f + snapTwitch * 0.25f);
                    SetBone(spine1, spine1Rest, 6f, -4f, -5f);
                    SetBone(spine2, spine2Rest, 8f, 0f, 6f - snapTwitch * 0.30f);

                    // One shoulder hunched crookedly forward, the other hanging dead-limp at her side
                    SetArmPose(lUpperArm, lArmRest, -26f, 10f, -6f);
                    SetArmPose(rUpperArm, rArmRest, 6f, -8f, 6f);
                    SetBone(lForearm, lForeRest, -54f, 0f, 0f);
                    SetBone(rForearm, rForeRest, -20f, 0f, 0f);

                    // Creepy jerky broken-neck snap & circular twist synced with real bone-cracking sound
                    float circleU = Mathf.Clamp01(t / 2.5f);
                    float jerkAngle = Mathf.Lerp(circleU * 360f, snapStep * 68f, 0.35f);
                    float rad = jerkAngle * Mathf.Deg2Rad;
                    float neckPitch = -10f + Mathf.Cos(rad) * 24f;
                    float neckRoll = 42f * Mathf.Sin(rad) + snapTwitch;
                    SetBone(neck, neckRest, neckPitch * 0.55f, Mathf.Sin(rad) * 18f, neckRoll * 0.55f);
                    SetBone(head, headRest, neckPitch * 0.45f, -Mathf.Sin(rad) * 14f, neckRoll * 0.50f);
                    break;
                }

                case GhostAnimState.ScaryWalk:
                {
                    // Uncanny weird horror-movie human walk (Ju-On / Khmer spirit style):
                    // feet planted firmly on the ground with a stiff asymmetric limp, while her upper torso
                    // hunches/twists weirdly, her head snaps sideways ~44 deg with sudden bone twitches,
                    // and her arms reach/drag asymmetrically!
                    float cycle = t * 3.8f;
                    float stride = Mathf.Sin(cycle);
                    float sharpTwitch = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 19.5f)), 4f) * (Mathf.Sin(t * 7.3f) >= 0f ? 1f : -1f);
                    float limpDrop = Mathf.Max(0f, stride) * 0.055f;
                    float upperSwayZ = 10f + Mathf.Sin(cycle * 0.5f) * 7f;

                    // Pelvis stays UPRIGHT (zero pitch/roll tilt!) so both feet always stay grounded!
                    SetPelvisOffset(new Vector3(Mathf.Sin(cycle) * 0.03f, -0.04f - limpDrop, 0f), 0f, stride * 8f, 0f);
                    SetBone(spine, spineRest, 18f, stride * 8f, upperSwayZ);
                    SetBone(spine1, spine1Rest, 12f, -stride * 6f, -upperSwayZ * 0.55f);
                    SetBone(spine2, spine2Rest, 10f, 5f, 8f + sharpTwitch * 6f);

                    // Head snapped weirdly sideways (~44 deg) staring dead-locked at the Bride with sudden bone twitches!
                    float brokenRoll = 42f + Mathf.Sin(t * 2.4f) * 8f + sharpTwitch * 14f;
                    float eeriePitch = -18f + Mathf.Cos(cycle) * 6f;
                    SetBone(neck, neckRest, eeriePitch * 0.55f, -8f, brokenRoll * 0.52f);
                    SetBone(head, headRest, eeriePitch * 0.45f, 10f, brokenRoll * 0.48f);

                    // Weird asymmetric human horror arms: left arm crookedly raised reaching toward Bride,
                    // right arm hanging dead-limp & slightly twisted back — never T-posing sideways!
                    SetArmPose(lUpperArm, lArmRest, -58f + stride * 12f, 14f, -8f + sharpTwitch * 5f);
                    SetArmPose(rUpperArm, rArmRest, -12f - stride * 14f, -10f, 10f);
                    SetBone(lForearm, lForeRest, -48f + Mathf.Sin(t * 11f) * 9f, 0f, 0f);
                    SetBone(rForearm, rForeRest, -32f - Mathf.Cos(t * 9f) * 8f, 0f, 0f);

                    // Stiff, dragged asymmetric horror limp (right leg drags awkwardly while left leg steps!)
                    SetBone(lThigh, lThighRest, -stride * 26f - 6f, -3f, 0f);
                    SetBone(rThigh, rThighRest, stride * 16f - 2f, 6f, 0f);
                    SetBone(lCalf, lCalfRest, Mathf.Max(6f, stride * 38f + 12f), 0f, 0f);
                    SetBone(rCalf, rCalfRest, Mathf.Max(4f, -stride * 18f + 8f), 0f, 0f);
                    break;
                }

                case GhostAnimState.FullScreenLunge:
                {
                    // Terrifying final surge right into the camera lens so her dark shadow face fills the screen
                    float cycle = t * 18f;
                    float stride = Mathf.Sin(cycle);
                    SetPelvisOffset(new Vector3(0f, -0.04f + Mathf.Abs(stride) * 0.05f, 0f), 10f, 0f, 0f);
                    SetBone(spine, spineRest, 16f, stride * 6f, 0f);
                    SetBone(spine1, spine1Rest, 8f, 0f, 0f);
                    SetBone(spine2, spine2Rest, 6f, 0f, 0f);
                    SetBone(neck, neckRest, -12f, 0f, Mathf.Sin(t * 32f) * 16f);
                    SetBone(head, headRest, -8f, 0f, Mathf.Cos(t * 28f) * 14f);

                    SetArmPose(lUpperArm, lArmRest, -86f, 12f, -10f);
                    SetArmPose(rUpperArm, rArmRest, -86f, -12f, 10f);
                    SetBone(lForearm, lForeRest, -18f, 0f, 0f);
                    SetBone(rForearm, rForeRest, -18f, 0f, 0f);

                    SetBone(lThigh, lThighRest, -stride * 44f, 0f, 0f);
                    SetBone(rThigh, rThighRest, stride * 44f, 0f, 0f);
                    SetBone(lCalf, lCalfRest, Mathf.Max(6f, stride * 56f + 18f), 0f, 0f);
                    SetBone(rCalf, rCalfRest, Mathf.Max(6f, -stride * 56f + 18f), 0f, 0f);
                    break;
                }
            }
        }

        void SetPelvisOffset(Vector3 rootSpaceOffset, float pitchDeg, float yawDeg, float rollDeg)
        {
            if (!pelvis || !pelvis.parent) return;
            pelvis.localPosition = pelvisRestPos + pelvis.parent.InverseTransformVector(transform.TransformVector(rootSpaceOffset));
            SetBone(pelvis, pelvisRestRot, pitchDeg, yawDeg, rollDeg);
        }

        void SetArmPose(Transform arm, Quaternion restLocal, float pitchDeg, float yawDeg, float rollDeg)
        {
            if (!arm || !arm.parent) return;
            Vector3 euler = arm == lUpperArm ? new Vector3(5.35f, 277.5f, 354.74f) : new Vector3(354.65f, 82.5f, 354.74f);
            Quaternion armsDown = Quaternion.Euler(euler);
            SetBone(arm, armsDown, pitchDeg, yawDeg, rollDeg);
        }

        void SetBone(Transform bone, Quaternion restLocal, float pitchRightDeg, float yawUpDeg, float rollFwdDeg)
        {
            if (!bone || !bone.parent) return;
            Quaternion worldDelta = Quaternion.AngleAxis(yawUpDeg, transform.up)
                                  * Quaternion.AngleAxis(pitchRightDeg, transform.right)
                                  * Quaternion.AngleAxis(rollFwdDeg, transform.forward);
            Quaternion localDelta = Quaternion.Inverse(bone.parent.rotation) * worldDelta * bone.parent.rotation;
            bone.localRotation = localDelta * restLocal;
        }

        static Transform FindBone(Transform root, string name)
        {
            if (!root) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindBone(root.GetChild(i), name);
                if (found) return found;
            }
            return null;
        }
    }
}
