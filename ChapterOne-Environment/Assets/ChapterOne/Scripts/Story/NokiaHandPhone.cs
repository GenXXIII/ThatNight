using System;
using System.Collections;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum PhoneState { Idle, Ringing, InspectingCall, InCall, Ended }

    public sealed partial class NokiaHandPhone : WorldInteractable
    {
        const float RingtoneVolume = 0.14f;
        const float CallEndedVolume = 0.22f;

        [Header("Audio")]
        public AudioSource ringSource;
        public AudioClip ringtoneClip;
        public AudioClip vibrationClip;
        public AudioClip callEndedClip;

        [Header("Visual")]
        public Light keypadBacklight;
        public Renderer screenRenderer;

        [Header("State")]
        public PhoneState currentState = PhoneState.Idle;
        public string callerName = "Brother";
        public string thoughtText = null;

        float callTimer;
        public bool isHeld { get; private set; }
        Transform originalParent;
        Vector3 originalPosition;
        Quaternion originalRotation;
        Coroutine ringLoop;

        public override float Reach => 2.2f;
        public override bool CanUse => currentState == PhoneState.Ringing || (currentState == PhoneState.InCall && isHeld);
        public override string Prompt => currentState switch
        {
            PhoneState.Ringing        => "[Left Click] Pick up Phone",
            PhoneState.InspectingCall => "[Left Click] Answer Call  •  [Right Click] Put Back",
            PhoneState.InCall         => "In Call",
            PhoneState.Ended          => "[Right Click] Put back on table",
            _                         => "Inspect Phone"
        };

        void Awake()
        {
            EnsureTablePosition();
            EnsureLcdScreen();
            if (ringSource)
            {
                ringSource.playOnAwake = false;
                ringSource.Stop();
            }
        }

        void Start()
        {
            EnsureTablePosition();
            EnsureLcdScreen();

            var mc = GetComponent<MeshCollider>();
            if (mc) Destroy(mc);

            var box = GetComponent<BoxCollider>();
            if (!box) box = gameObject.AddComponent<BoxCollider>();
            box.enabled = true;
            box.size = new Vector3(0.14f, 0.08f, 0.22f);
            box.center = new Vector3(0f, 0.035f, 0f);

            #if UNITY_EDITOR
            if (!ringtoneClip) ringtoneClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NokiaRingtone2006.wav");
            if (!vibrationClip) vibrationClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NokiaVibration.wav");
            if (!callEndedClip) callEndedClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ChapterOne/Audio/NokiaCallEnded.wav");
            #endif

            if (!ringtoneClip) ringtoneClip = Resources.Load<AudioClip>("NokiaRingtone2006");
            if (!vibrationClip) vibrationClip = Resources.Load<AudioClip>("NokiaVibration");
            if (!callEndedClip) callEndedClip = Resources.Load<AudioClip>("NokiaCallEnded");

            if (!ringSource)
            {
                ringSource = GetComponent<AudioSource>();
                if (!ringSource) ringSource = gameObject.AddComponent<AudioSource>();
            }
            ringSource.playOnAwake = false;
            ringSource.Stop();
            ringSource.spatialBlend = 0.65f;
            ringSource.minDistance = 1.6f;
            ringSource.maxDistance = 24f;
            ringSource.volume = RingtoneVolume;
            ringSource.rolloffMode = AudioRolloffMode.Linear;
            ringSource.clip = ringtoneClip;

            if (!keypadBacklight) keypadBacklight = GetComponentInChildren<Light>(true);
            if (keypadBacklight)
            {
                keypadBacklight.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                keypadBacklight.range = 0.85f;
                keypadBacklight.intensity = 0f;
                keypadBacklight.enabled = false;
                keypadBacklight.color = new Color(0.35f, 0.95f, 0.40f);
            }

            if (!screenRenderer)
            {
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name.Contains("LCD") || r.gameObject.name.Contains("Screen") || r.gameObject.name.Contains("phone") || (r.sharedMaterial != null && r.sharedMaterial.name.Contains("LCD")))
                    {
                        screenRenderer = r;
                        break;
                    }
                }
            }
            if (screenRenderer) cachedScreenMats = screenRenderer.materials;
            SetScreenGlow(0f);
        }

        public void EnsureTablePosition()
        {
            if (transform.parent == null || !transform.parent.name.Contains("dressing table"))
            {
                var tables = FindObjectsByType<Transform>(FindObjectsSortMode.None);
                foreach (var t in tables)
                {
                    if (t.name.Contains("Bridal dressing table") && t.position.x < 0)
                    {
                        transform.SetParent(t, false);
                        transform.localPosition = new Vector3(-0.06f, 0.742f, -0.06f);
                        transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
                        break;
                    }
                }
            }
            originalParent = transform.parent;
            originalPosition = transform.position;
            originalRotation = transform.rotation;
        }

        void Update()
        {
            Update3DLcdScreen();
            UpdateDisplayLighting();

            if (currentState == PhoneState.InspectingCall)
            {
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
                    PutBackOnTable();
                else if (Input.GetMouseButtonDown(0))
                    AnswerCall();
            }
            else if (currentState == PhoneState.InCall)
            {
                callTimer += Time.deltaTime;
            }
            else if (currentState == PhoneState.Ended && isHeld)
            {
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
                    PutDownPhone();
            }
        }

        public void TriggerIncomingCall()
        {
            EnsureTablePosition();
            if (currentState == PhoneState.InCall || currentState == PhoneState.InspectingCall) return;
            currentState = PhoneState.Ringing;
            if (ringLoop != null) StopCoroutine(ringLoop);
            ringLoop = StartCoroutine(RingLoop());
        }

        IEnumerator RingLoop()
        {
            while (currentState == PhoneState.Ringing || currentState == PhoneState.InspectingCall)
            {
                if (ringtoneClip && ringSource)
                {
                    ringSource.clip = ringtoneClip;
                    ringSource.loop = true;
                    ringSource.volume = RingtoneVolume;
                    ringSource.Play();
                    if (vibrationClip) ringSource.PlayOneShot(vibrationClip, RingtoneVolume * 0.85f);
                }

                float elapsed = 0f;
                while (elapsed < 3.8f && (currentState == PhoneState.Ringing || currentState == PhoneState.InspectingCall))
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                if (ringSource && (currentState == PhoneState.Ringing || currentState == PhoneState.InspectingCall))
                    ringSource.Stop();

                SetBacklight(false, 0f);
                SetScreenGlow(0f);

                float vibrationWait = 0f;
                while (vibrationWait < 1.0f && (currentState == PhoneState.Ringing || currentState == PhoneState.InspectingCall))
                {
                    vibrationWait += Time.deltaTime;
                    yield return null;
                }
            }
        }

        public override void Use(PlayerInteraction player)
        {
            if (currentState == PhoneState.Ringing)
                InspectCall(player);
            else if (currentState == PhoneState.Ended && isHeld)
                PutDownPhone();
        }

        public void InspectCall(PlayerInteraction player)
        {
            if (currentState != PhoneState.Ringing) return;
            currentState = PhoneState.InspectingCall;
            isHeld = true;
            thoughtText = "It is really Brother...";

            var explorer = Camera.main ? Camera.main.GetComponent<ForestExploration>() : null;
            if (explorer)
            {
                explorer.MovementLocked = true;
                explorer.LookClamped = true;
                explorer.ClampCenterYaw = explorer.CurrentYaw;
                explorer.ClampYawRange = 18f;
                explorer.GlanceLocked = false;
            }

            SetBacklight(true, 0.22f);
            SetScreenGlow(0.65f);
            StartCoroutine(LiftPhoneToView(null));
        }

        IEnumerator LiftPhoneToView(Action onLifted)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            Transform camTrans = Camera.main ? Camera.main.transform : null;
            if (camTrans != null)
            {
                transform.SetParent(camTrans, true);
                Vector3 targetLocalPos = new Vector3(0f, -0.04f, 0.23f);
                Quaternion targetLocalRot = Quaternion.Euler(-90f, 0f, 0f);

                const float liftDur = 0.35f;
                for (float t = 0f; t < 1f; t += Time.deltaTime / liftDur)
                {
                    float smooth = Mathf.SmoothStep(0f, 1f, t);
                    transform.localPosition = Vector3.Lerp(camTrans.InverseTransformPoint(startPos), targetLocalPos, smooth);
                    transform.localRotation = Quaternion.Slerp(Quaternion.Inverse(camTrans.rotation) * startRot, targetLocalRot, smooth);
                    yield return null;
                }
                transform.localPosition = targetLocalPos;
                transform.localRotation = targetLocalRot;
            }
            onLifted?.Invoke();
        }

        void PutBackOnTable()
        {
            if (!isHeld) return;
            isHeld = false;
            currentState = PhoneState.Ringing;
            thoughtText = null;

            var explorer = Camera.main ? Camera.main.GetComponent<ForestExploration>() : null;
            if (explorer)
            {
                explorer.MovementLocked = false;
                explorer.LookClamped = false;
            }

            StartCoroutine(LowerPhoneToTable(false));
        }

        void AnswerCall()
        {
            if (currentState != PhoneState.InspectingCall) return;
            currentState = PhoneState.InCall;
            callTimer = 0f;
            thoughtText = null;

            if (ringLoop != null) StopCoroutine(ringLoop);
            if (ringSource && ringSource.isPlaying) ringSource.Stop();

            var narrative = ChapterOneNarrative.Instance;
            if (narrative != null)
                narrative.PlaySequence(ChapterOneNarrative.Scene04_PhoneCallLines(), OnCallFinished);
            else
                StartCoroutine(FallbackCall());
        }

        IEnumerator FallbackCall()
        {
            yield return new WaitForSeconds(18f);
            OnCallFinished();
        }

        void OnCallFinished()
        {
            currentState = PhoneState.Ended;
            SetBacklight(false, 0f);
            SetScreenGlow(0f);

            if (ringSource && callEndedClip)
                ringSource.PlayOneShot(callEndedClip, CallEndedVolume);
        }

        void PutDownPhone()
        {
            if (!isHeld) return;
            isHeld = false;
            SetBacklight(false, 0f);
            SetScreenGlow(0f);
            currentState = PhoneState.Ended;

            var explorer = Camera.main ? Camera.main.GetComponent<ForestExploration>() : null;
            if (explorer)
            {
                explorer.MovementLocked = false;
                explorer.LookClamped = false;
            }

            StartCoroutine(LowerPhoneToTable(true));
        }

        IEnumerator LowerPhoneToTable(bool isCallCompleted)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            transform.SetParent(originalParent, true);

            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.40f)
            {
                float smooth = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(startPos, originalPosition, smooth);
                transform.rotation = Quaternion.Slerp(startRot, originalRotation, smooth);
                yield return null;
            }
            transform.position = originalPosition;
            transform.rotation = originalRotation;

            if (isCallCompleted)
                ChapterOneDirector.Instance?.OnPhoneCallComplete();
        }
    }
}
