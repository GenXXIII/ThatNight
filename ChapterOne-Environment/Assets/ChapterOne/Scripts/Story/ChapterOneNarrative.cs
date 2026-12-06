// ============================================================================
// THAT NIGHT — Chapter 1: The Wedding
// ChapterOneNarrative.cs — Dialogue System & Subtitle Controller
//
// Contains all authored dialogue for Chapter 1 and handles subtitle display
// with speaker identification, color-coded names, and timed progression.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    // ── Speaker identification ─────────────────────────────────────────────
    public enum DialogueSpeaker
    {
        Bride,
        Mother,
        Brother,
        Groom,
        Guest,
        GhostWoman
    }

    // ── Single dialogue line ───────────────────────────────────────────────
    [Serializable]
    public struct DialogueLine
    {
        public DialogueSpeaker speaker;
        public string speakerName;
        public string text;
        public float duration;
        public AudioClip audioClip;
        public string voiceId;

        public DialogueLine(DialogueSpeaker speaker, string name, string text,
                            float duration = 3.5f, AudioClip clip = null, string voiceId = null)
        {
            this.speaker = speaker;
            this.speakerName = name;
            this.text = text;
            this.duration = duration;
            this.audioClip = clip;
            this.voiceId = voiceId;
        }
    }

    // ── Narrative controller ───────────────────────────────────────────────
    public sealed class ChapterOneNarrative : MonoBehaviour
    {
        public static ChapterOneNarrative Instance { get; private set; }

        // ── State ──────────────────────────────────────────────────────────
        public bool ShowSubtitles { get; set; } = true;
        public bool ShowBilingualKhmerSubtitles { get; set; } = true;
        public bool EnableKhmerVoiceAudio { get; set; } = true;
        public DialogueLine CurrentLine { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsVoiceAudioPlaying => voice != null && voice.isPlaying;
        public float CurrentVoiceAmplitude { get; private set; }
        public float CurrentVoiceBrightness { get; private set; }

        Coroutine activeSequence;
        float lineAlpha; // For fade in/out of subtitles
        readonly Queue<(List<DialogueLine> lines, Action complete)> pending = new();
        readonly Dictionary<string, AudioClip> cachedVoiceClips = new();
        readonly Dictionary<string, string> khmerTextByVoiceId = new(StringComparer.OrdinalIgnoreCase);
        bool khmerManifestLoaded;
        readonly float[] voiceSamples = new float[256];
        AudioSource voice;
        Transform motherSpeaker, groomSpeaker, ghostSpeaker;
        bool advanceLine;
        bool skipAll;
        int playbackGeneration;
        float spaceHoldTimer;
        const float SpaceHoldToSkipAll = 2.0f;

        void Update()
        {
            if (voice != null && voice.isPlaying)
            {
                voice.GetOutputData(voiceSamples, 0);
                float sumSq = 0f;
                int zeroCrossings = 0;
                for (int i = 0; i < voiceSamples.Length; i++)
                {
                    float s = voiceSamples[i];
                    sumSq += s * s;
                    if (i > 0 && ((voiceSamples[i - 1] >= 0f && s < 0f) || (voiceSamples[i - 1] < 0f && s >= 0f)))
                        zeroCrossings++;
                }
                CurrentVoiceAmplitude = Mathf.Clamp01(Mathf.Sqrt(sumSq / voiceSamples.Length) * 5.2f);
                // Normalized zero-crossing rate [0..1]: low = open resonant Khmer vowel (jaw wide), high = sibilant/dental consonant (lip spread)
                CurrentVoiceBrightness = Mathf.Clamp01(zeroCrossings / (voiceSamples.Length * 0.28f));
            }
            else
            {
                CurrentVoiceAmplitude = 0f;
                CurrentVoiceBrightness = 0f;
            }

            if (IsPlaying)
            {
                // Clicking Space does NOT skip: only holding Space skips the sequence!
                if (Input.GetKey(KeyCode.Space))
                {
                    spaceHoldTimer += Time.deltaTime;
                    if (spaceHoldTimer >= SpaceHoldToSkipAll)
                    {
                        skipAll = true;
                        spaceHoldTimer = 0f;
                    }
                }
                else
                {
                    spaceHoldTimer = 0f;
                }
            }
            else
            {
                spaceHoldTimer = 0f;
            }
        }

        void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }
        }

        [Serializable]
        sealed class KhmerManifestEntry { public string id; public string text; }
        [Serializable]
        sealed class KhmerManifestWrapper { public KhmerManifestEntry[] lines; }

        void EnsureKhmerManifestLoaded()
        {
            if (khmerManifestLoaded) return;
            khmerManifestLoaded = true;
            var asset = Resources.Load<TextAsset>("Audio/Voices/khmer_dialogue");
            if (!asset || string.IsNullOrEmpty(asset.text)) return;
            try
            {
                string raw = asset.text.Trim();
                string json = raw.StartsWith("[", StringComparison.Ordinal) ? "{\"lines\":" + raw + "}" : raw;
                var parsed = JsonUtility.FromJson<KhmerManifestWrapper>(json);
                if (parsed?.lines == null) return;
                for (int i = 0; i < parsed.lines.Length; i++)
                {
                    var item = parsed.lines[i];
                    if (item != null && !string.IsNullOrEmpty(item.id) && !string.IsNullOrEmpty(item.text))
                        khmerTextByVoiceId[item.id] = item.text;
                }
            }
            catch (Exception) { }
        }

        public string GetKhmerLineText(string voiceId)
        {
            if (string.IsNullOrEmpty(voiceId)) return null;
            EnsureKhmerManifestLoaded();
            return khmerTextByVoiceId.TryGetValue(voiceId, out var kh) ? kh : null;
        }

        public bool IsCurrentSpeaker(DialogueSpeaker? role, string actorName = null)
        {
            if (!IsPlaying || !role.HasValue || CurrentLine.speaker != role.Value ||
                string.IsNullOrEmpty(CurrentLine.text)) return false;

            // Several visible actors share the Guest role. Only the actor named by the cue may speak.
            if (role.Value == DialogueSpeaker.Guest &&
                (string.IsNullOrEmpty(actorName) ||
                 !string.Equals(actorName, CurrentLine.speakerName, StringComparison.OrdinalIgnoreCase)))
                return false;

            // The subtitle can remain for reading after a recorded line ends. The face and hands cannot.
            if (ResolveVoiceClip(CurrentLine) && !IsVoiceAudioPlaying) return false;
            return true;
        }

        AudioClip ResolveVoiceClip(DialogueLine line)
        {
            if (!EnableKhmerVoiceAudio) return null;
            if (line.audioClip != null) return line.audioClip;
            if (string.IsNullOrEmpty(line.voiceId)) return null;
            if (!cachedVoiceClips.TryGetValue(line.voiceId, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/Voices/" + line.voiceId);
                cachedVoiceClips[line.voiceId] = clip;
            }
            return clip;
        }

        // ================================================================
        // PLAY DIALOGUE
        // ================================================================

        /// <summary>Play a sequence and invoke onComplete when finished.</summary>
        public void PlaySequence(List<DialogueLine> lines, Action onComplete = null)
        {
            if (lines == null || lines.Count == 0) { onComplete?.Invoke(); return; }
            pending.Enqueue((new List<DialogueLine>(lines), onComplete));
            if (IsPlaying) return;
            IsPlaying = true;
            activeSequence = StartCoroutine(RunQueue());
        }

        /// <summary>Play a sequence as a coroutine you can yield on.</summary>
        public IEnumerator PlayAndWait(List<DialogueLine> lines)
        {
            bool done = false;
            int generation = playbackGeneration;
            PlaySequence(lines, () => done = true);
            yield return new WaitUntil(() => done || generation != playbackGeneration);
        }

        /// <summary>
        /// Directly displays a timed cinematic subtitle line without blocking coroutines,
        /// automatically playing matching VoxCPM2 Khmer voice audio (when generated in Resources/Audio/Voices/)
        /// and driving KhmerFaceSyncRig real-time lip-sync &amp; speaking hand gestures.
        /// </summary>
        public void SetCinematicSubtitle(DialogueSpeaker speaker, string speakerName, string text, string voiceId = null)
        {
            ShowSubtitles = true;
            if (string.IsNullOrEmpty(text))
            {
                ClearCinematicSubtitle();
                return;
            }
            var line = new DialogueLine(speaker, speakerName, text, 99f, null, voiceId);
            CurrentLine = line;
            IsPlaying = true;
            lineAlpha = 1f;
            PlayVoice(line, force2D: true);
        }

        public void ClearCinematicSubtitle()
        {
            if (voice && voice.isPlaying) voice.Stop();
            CurrentVoiceAmplitude = 0f;
            CurrentVoiceBrightness = 0f;
            IsPlaying = false;
            CurrentLine = default;
            lineAlpha = 0f;
        }

        IEnumerator RunQueue()
        {
            while (pending.Count > 0)
            {
                var request = pending.Dequeue();
                yield return RunSequence(request.lines, request.complete);
            }
            IsPlaying = false;
            activeSequence = null;
        }

        void PlayVoice(DialogueLine line, bool force2D = false)
        {
            var resolvedClip = ResolveVoiceClip(line);
            if (!voice)
            {
                var source = new GameObject("Dialogue voice");
                source.transform.SetParent(transform, false);
                voice = source.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.minDistance = 1f;
                voice.maxDistance = 16f;
                voice.rolloffMode = AudioRolloffMode.Linear;
            }
            voice.Stop();
            if (!resolvedClip) return;

            if (force2D)
            {
                voice.spatialBlend = 0f;
                voice.transform.SetParent(transform, false);
                voice.transform.localPosition = Vector3.zero;
            }
            else
            {
                if (!motherSpeaker)
                {
                    var actor = FindFirstObjectByType<MotherNPC>();
                    if (actor) motherSpeaker = actor.head ? actor.head : actor.transform;
                }
                if (!groomSpeaker)
                {
                    var actor = FindFirstObjectByType<GroomNPC>();
                    if (actor) groomSpeaker = actor.head ? actor.head : actor.transform;
                }
                if (!ghostSpeaker)
                {
                    var actor = FindFirstObjectByType<ShadowGhostWoman>();
                    if (actor) ghostSpeaker = actor.head ? actor.head : actor.transform;
                }
                Transform speaker = line.speaker == DialogueSpeaker.Mother ? motherSpeaker :
                    line.speaker == DialogueSpeaker.Groom ? groomSpeaker :
                    line.speaker == DialogueSpeaker.GhostWoman ? ghostSpeaker : null;
                voice.spatialBlend = speaker ? 0.85f : 0f;
                voice.transform.SetParent(speaker ? speaker : transform, false);
                voice.transform.localPosition = Vector3.zero;
            }
            voice.volume = 1.0f;
            voice.clip = resolvedClip;
            voice.Play();
        }

        void OnDisable()
        {
            StopAllCoroutines();
            pending.Clear();
            if (voice) voice.Stop();
            activeSequence = null;
            CurrentLine = default;
            IsPlaying = false;
            lineAlpha = 0;
            playbackGeneration++;
        }

        IEnumerator RunSequence(List<DialogueLine> lines, Action onComplete)
        {
            IsPlaying = true;
            skipAll = false;

            // Lock walking movement during dialogue so player cannot wander off
            var explorer = Camera.main ? Camera.main.GetComponent<ForestExploration>() : null;
            if (explorer) explorer.MovementLocked = true;

            try
            {
                foreach (var line in lines)
                {
                    if (skipAll) break;

                    CurrentLine = line;
                    advanceLine = false;
                    PlayVoice(line);

                    // Fade in subtitle
                    lineAlpha = 0;
                    float fadeIn = 0;
                    while (fadeIn < 1f && !skipAll && !advanceLine)
                    {
                        fadeIn += Time.deltaTime / 0.15f;
                        lineAlpha = Mathf.Clamp01(fadeIn);
                        yield return null;
                    }
                    lineAlpha = 1f;

                    // Hold for duration minus fade times (respects VoxCPM2 Khmer audio length when generated!)
                    float readingTime = Mathf.Max(line.duration, (line.text?.Length ?? 0) / 17f + 0.5f);
                    var resolvedAudio = ResolveVoiceClip(line);
                    float duration = resolvedAudio ? Mathf.Max(readingTime, resolvedAudio.length + 0.15f) : readingTime;
                    float hold = Mathf.Max(0.1f, duration - 0.3f);
                    for (float elapsed = 0; elapsed < hold; elapsed += Time.deltaTime)
                    {
                        if (skipAll) break;
                        if (advanceLine && elapsed >= 0.12f) break;
                        yield return null;
                    }

                    // Fade out subtitle
                    float fadeOut = 0;
                    while (fadeOut < 1f && !skipAll)
                    {
                        fadeOut += Time.deltaTime / 0.15f;
                        lineAlpha = 1f - Mathf.Clamp01(fadeOut);
                        yield return null;
                    }
                    lineAlpha = 0;
                    if (voice) voice.Stop();
                }
            }
            finally
            {
                if (voice) voice.Stop();
                lineAlpha = 0;
                CurrentLine = default;
                bool phoneHeld = (ChapterOneDirector.Instance != null && ChapterOneDirector.Instance.nokia != null && ChapterOneDirector.Instance.nokia.isHeld);
                if (explorer && !phoneHeld) explorer.MovementLocked = false;
                onComplete?.Invoke();
            }
        }

        // ================================================================
        // SUBTITLE RENDERING (Clean outlined inline text — ZERO background box!)
        // Format: "Bopha: ..." with crisp 8-direction solid black outline
        // ================================================================

        GUIStyle cachedOutlineStyle;
        GUIStyle cachedLineStyle;
        DialogueSpeaker lastRawSpeakerEnum;
        string lastRawSpeaker;
        string lastRawText;
        string lastRawVoiceId;
        bool lastBilingualState;
        string cachedOutlineLine = "";
        string cachedColoredLine = "";

        static string ResolveDisplaySpeakerName(DialogueSpeaker speaker, string rawName)
        {
            if (speaker == DialogueSpeaker.Bride && (string.IsNullOrEmpty(rawName) || rawName.Equals("Bride", StringComparison.OrdinalIgnoreCase)))
                return "Bopha";
            return string.IsNullOrEmpty(rawName) ? speaker.ToString() : rawName;
        }

        void OnGUI()
        {
            if (!ShowSubtitles || !IsPlaying || string.IsNullOrEmpty(CurrentLine.text))
                return;

            // Render subtitles above black fade & eyelid overlays (so Mom calling in the dark is readable!)
            GUI.depth = -10;

            if (cachedOutlineStyle == null)
            {
                Font khmerCapableFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Khmer OS Battambang", "Khmer OS Siemreap", "Leelawadee UI", "Segoe UI", "Arial" }, 21);
                if (khmerCapableFont) khmerCapableFont.hideFlags = HideFlags.HideAndDontSave;
                cachedOutlineStyle = new GUIStyle(GUI.skin.label)
                {
                    font = khmerCapableFont,
                    fontSize = 21,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    richText = true
                };
                cachedLineStyle = new GUIStyle(cachedOutlineStyle);
            }

            if (lastRawSpeakerEnum != CurrentLine.speaker ||
                lastRawSpeaker != CurrentLine.speakerName ||
                lastRawText != CurrentLine.text ||
                lastRawVoiceId != CurrentLine.voiceId ||
                lastBilingualState != ShowBilingualKhmerSubtitles)
            {
                lastRawSpeakerEnum = CurrentLine.speaker;
                lastRawSpeaker = CurrentLine.speakerName;
                lastRawText = CurrentLine.text;
                lastRawVoiceId = CurrentLine.voiceId;
                lastBilingualState = ShowBilingualKhmerSubtitles;

                string displayName = ResolveDisplaySpeakerName(CurrentLine.speaker, CurrentLine.speakerName);
                string hex = ColorUtility.ToHtmlStringRGB(GetSpeakerColor(CurrentLine.speaker));
                string khmerLine = ShowBilingualKhmerSubtitles ? GetKhmerLineText(CurrentLine.voiceId) : null;

                if (!string.IsNullOrEmpty(khmerLine))
                {
                    cachedOutlineLine = $"<b>{displayName}:</b> {khmerLine}\n<size=17><b>{displayName}:</b> {lastRawText}</size>";
                    cachedColoredLine = $"<color=#{hex}><b>{displayName}:</b></color> {khmerLine}\n<size=17><color=#E6E2D6><b>{displayName}:</b> {lastRawText}</color></size>";
                }
                else
                {
                    cachedOutlineLine = $"<b>{displayName}:</b> {lastRawText}";
                    cachedColoredLine = $"<color=#{hex}><b>{displayName}:</b></color> {lastRawText}";
                }
            }

            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);

            float sw = Screen.width / scale;
            float sh = Screen.height / scale;
            const float boxW = 980f, boxH = 98f;
            float x = (sw - boxW) * 0.5f;
            float y = sh - 132f;
            Rect r = new Rect(x, y, boxW, boxH);

            float alpha = lineAlpha;

            // Crisp 8-direction solid black text outline + soft drop shadow (ZERO background box!)
            cachedOutlineStyle.normal.textColor = new Color(0f, 0f, 0f, 0.96f);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            const float o = 1.6f;
            GUI.Label(new Rect(r.x - o, r.y - o, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x,     r.y - o, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x + o, r.y - o, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x - o, r.y,     r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x + o, r.y,     r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x - o, r.y + o, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x,     r.y + o, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);
            GUI.Label(new Rect(r.x,     r.y + 2.6f, r.width, r.height), cachedOutlineLine, cachedOutlineStyle);

            // Clean foreground inline text: "Bopha: ..."
            cachedLineStyle.normal.textColor = new Color(0.97f, 0.96f, 0.92f, 1f);
            GUI.Label(r, cachedColoredLine, cachedLineStyle);

            GUI.color = Color.white;
            float progress = Mathf.Clamp01(spaceHoldTimer / SpaceHoldToSkipAll);
            CircleSkipUI.Draw(sw - 200f, sh - 52f, progress, "Hold Space to Skip");

            GUI.matrix = prev;
            GUI.color = Color.white;
        }

        static Color GetSpeakerColor(DialogueSpeaker speaker) => speaker switch
        {
            DialogueSpeaker.Bride        => new Color(0.92f, 0.82f, 0.45f),  // Gold
            DialogueSpeaker.Mother       => new Color(0.95f, 0.70f, 0.65f),  // Warm rose
            DialogueSpeaker.Brother      => new Color(0.55f, 0.78f, 0.95f),  // Soft sky blue
            DialogueSpeaker.Groom        => new Color(0.65f, 0.90f, 0.70f),  // Soft green
            DialogueSpeaker.Guest        => new Color(0.85f, 0.85f, 0.85f),  // Light grey
            DialogueSpeaker.GhostWoman   => new Color(0.74f, 0.84f, 0.95f),  // Cold pale mist blue
            _                            => Color.white
        };

        // ================================================================
        // ALL CHAPTER 1 DIALOGUE DATA
        // ================================================================

        public static List<DialogueLine> Scene00_ForestWakeLines() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "Where... where am I?", 2.5f),
            new(DialogueSpeaker.Bride, "Bride", "How did I end up out here in the forest...?", 3.2f),
            new(DialogueSpeaker.Bride, "Bride", "Wait... what is that sound? Someone is crying...", 3.4f)
        };

        public static List<DialogueLine> Scene00_AfterFlashlightLines() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "It's so dark out here... I need to follow that sound and find a way out.", 3.4f)
        };

        public static List<DialogueLine> Scene00_ForestMidTrailLines() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "Wait... a giant tree?", 2.6f),
            new(DialogueSpeaker.Bride, "Bride", "Why am I here...? How did I end up in this forest?", 3.4f),
            new(DialogueSpeaker.Bride, "Bride", "Wait... I hear the crying sound coming from under that giant tree...", 3.8f)
        };

        public static List<DialogueLine> Scene00_NearTreeCryingLines() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "Wait... there's something over there, beneath that giant tree...", 3.4f)
        };

        public static List<DialogueLine> Scene00_BrideAsksGhostLines() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "Excuse me... why are you crying out here alone?", 3.2f),
            new(DialogueSpeaker.Bride, "Bride", "Are you hurt? What happened?", 2.6f)
        };

        // Emotional Stage 1 & 2: Remembering their love & his promises (reliving the pain, back turned)
        public static List<DialogueLine> Scene00_GhostStory_LoveAndPromises() => new()
        {
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "I loved him so much...", 3.2f),
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "I believed every word he told me.", 3.4f),
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "He promised that we would always be together.", 3.6f),
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "I trusted him... I gave him everything.", 3.6f),
            new(DialogueSpeaker.Bride,      "Bride",        "I'm so sorry... what happened to him?", 3.0f)
        };

        // Emotional Stage 3 & 4: The betrayal & her suffering (Bride's sympathy turns to unease/fear)
        public static List<DialogueLine> Scene00_GhostStory_BetrayalAndSuffering() => new()
        {
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "But he lied to me...", 3.2f),
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "He betrayed me... and left me alone.", 3.6f),
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "Why did he do this to me?", 3.2f),
            new(DialogueSpeaker.GhostWoman, "Crying Woman", "The person I trusted most in this world... was the one who tore me apart.", 4.2f),
            new(DialogueSpeaker.Bride,      "Bride",        "Wait... are you okay? Your voice...", 2.8f)
        };

        // Emotional Stage 5: Crying stops completely -> sadness becomes hatred & anger
        public static List<DialogueLine> Scene00_GhostStory_AngerAndSnap() => new()
        {
            new(DialogueSpeaker.GhostWoman, "Shadow", "I waited for him... I suffered for him...", 3.4f),
            new(DialogueSpeaker.GhostWoman, "Shadow", "And now... I cannot forgive him!", 3.0f),
            new(DialogueSpeaker.GhostWoman, "Shadow", "Why do you get to be happy?!", 2.6f)
        };

        // Bride stumbles backward in terror as the ghost takes creepy steps toward her
        public static List<DialogueLine> Scene00_BrideRetreatLines() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "N-no... stay back! Stay away from me!", 2.5f)
        };

        // Ghost looms right before flying horizontally like Superman to grab the player's neck
        public static List<DialogueLine> Scene00_GhostPayBackLine() => new()
        {
            new(DialogueSpeaker.GhostWoman, "Shadow", "You will pay back!", 1.75f)
        };

        // Heard while screen is still black right after the 2-second silence & Nokia ringtone starts
        public static List<DialogueLine> Scene02_MomCallInDark() => new()
        {
            new(DialogueSpeaker.Mother, "Mother", "Bopha!! Wake up, daughter! Your phone is ringing!", 2.6f, null, "S02_MomDark_01")
        };

        // Waking up VERY shocked in bed right after eyes snap open
        public static List<DialogueLine> Scene02_TerrifiedWakeAndMomShout() => new()
        {
            new(DialogueSpeaker.Bride,  "Bride",  "Hah...! Hah...! My room...?! It was just a nightmare...", 3.1f, null, "S02_Wake_01"),
            new(DialogueSpeaker.Mother, "Mother", "Bopha!! Are you awake?! Today is your wedding day—hurry up and answer your phone!", 3.8f, null, "S02_Wake_02"),
            new(DialogueSpeaker.Bride,  "Bride",  "I'm awake, Mom! I hear it—I'm getting up right now!", 2.8f, null, "S02_Wake_03")
        };

        // Spoken right as she walks/steps out of bed onto the bedroom floor
        public static List<DialogueLine> Scene02_AfterGettingOutOfBed() => new()
        {
            new(DialogueSpeaker.Bride,  "Bride",  "Why did I have a dream like that...?", 2.9f, null, "S02_OutBed_01"),
            new(DialogueSpeaker.Bride,  "Bride",  "Who is calling me? Brother...?", 2.6f, null, "S02_OutBed_02")
        };

        public static List<DialogueLine> Scene01_WakingDialogue() => new()
        {
            new(DialogueSpeaker.Bride, "Bride", "The phone... already?", 2.5f),
            new(DialogueSpeaker.Bride, "Bride", "Brother?", 2.0f)
        };

        public static List<DialogueLine> Scene02_MorningLines() => new()
        {
            new(DialogueSpeaker.Mother, "Mother", "You're awake already?", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Yes, Mom. I'm coming.", 2.5f),
            new(DialogueSpeaker.Mother, "Mother", "Today is your big day. Don't stay in bed too long.", 3.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "I know, Mom.", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Come downstairs when you're ready. We still have so much to do.", 4.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Okay!", 2.0f),
        };

        // Living Room Chair Talk (Mom sitting on Cambodian teak armchair):
        public static List<DialogueLine> Scene03_LivingAreaLines() => new()
        {
            new(DialogueSpeaker.Bride,  "Bride",  "Mom? Why are you awake so early? It's only four in the morning.", 3.5f, null, "S03_Living_01"),
            new(DialogueSpeaker.Mother, "Mother", "Because today is your wedding day, sweetheart. How could I sleep when my daughter is getting married?", 4.4f, null, "S03_Living_02"),
            new(DialogueSpeaker.Bride,  "Bride",  "Then why are you sitting here in the chair? Are you okay, Mom?", 3.4f, null, "S03_Living_03"),
            new(DialogueSpeaker.Mother, "Mother", "I've been up preparing everything since three o'clock—checking the kitchen, the fruit trays, and the flowers. I got a little tired, so I'm just sitting here to rest for a few minutes.", 5.2f, null, "S03_Living_04"),
            new(DialogueSpeaker.Bride,  "Bride",  "You work too hard, Mom... Please sit and rest as long as you need.", 3.4f, null, "S03_Living_05"),
            new(DialogueSpeaker.Mother, "Mother", "Don't worry about me, Bopha. Go to the kitchen and wash your face to freshen up first, then head back to your dressing table. Once I catch my breath, I'll come help you get ready.", 5.0f, null, "S03_Living_06"),
            new(DialogueSpeaker.Bride,  "Bride",  "Okay, Mom. I'll go clean up right now.", 2.8f, null, "S03_Living_07"),
        };

        public static List<DialogueLine> Scene04_PhoneCallLines() => new()
        {
            new(DialogueSpeaker.Bride,   "Bopha",    "Hello?", 2.0f, null, "S04_Phone_01"),
            new(DialogueSpeaker.Brother, "Brother",  "Hey, little sister. Are you awake?", 2.5f, null, "S04_Phone_02"),
            new(DialogueSpeaker.Bride,   "Bopha",    "Brother! I've been waiting for your call! Where are you?", 3.0f, null, "S04_Phone_03"),
            new(DialogueSpeaker.Brother, "Brother",  "Happy wedding day, Bopha.", 2.5f, null, "S04_Phone_04"),
            new(DialogueSpeaker.Bride,   "Bopha",    "That's all? You aren't even here yet! You promised you'd be here before the ceremony!", 3.5f, null, "S04_Phone_05"),
            new(DialogueSpeaker.Brother, "Brother",  "I'm sorry, Bopha... I wanted to be there. More than anything.", 3.0f, null, "S04_Phone_06"),
            new(DialogueSpeaker.Bride,   "Bopha",    "Then why aren't you here? Mom and everyone have been asking for you.", 3.5f, null, "S04_Phone_07"),
            new(DialogueSpeaker.Brother, "Brother",  "Something came up with my work in the city. I can't leave right now, but I promise I'll come see you as soon as I can.", 4.5f, null, "S04_Phone_08"),
            new(DialogueSpeaker.Bride,   "Bopha",    "You always have something urgent. It doesn't feel right having my wedding without my big brother.", 4.0f, null, "S04_Phone_09"),
            new(DialogueSpeaker.Brother, "Brother",  "I know I keep disappointing you. Don't let me ruin your day. Smile, okay? You're going to be a beautiful bride.", 4.5f, null, "S04_Phone_10"),
            new(DialogueSpeaker.Bride,   "Bopha",    "I wish you were here, brother.", 2.5f, null, "S04_Phone_11"),
            new(DialogueSpeaker.Brother, "Brother",  "I wish I was too. Take care of yourself, little sister... and congratulations.", 3.5f, null, "S04_Phone_12"),
        };

        // Bedroom Dressing Table Talk (Bride sitting on chair, Mom standing on her left):
        public static List<DialogueLine> Scene05_PreparationLines() => new()
        {
            new(DialogueSpeaker.Mother, "Mother", "Look at you, my daughter... You look so beautiful today.", 3.6f, null, "S05_Prep_01"),
            new(DialogueSpeaker.Mother, "Mother", "Today is your happiest day, Bopha. Everything we dreamed of for you is finally here.", 4.2f, null, "S05_Prep_02"),
            new(DialogueSpeaker.Bride,  "Bride",  "Thank you, Mom... Wait—your eyes are glistening. Are you sad?", 3.4f, null, "S05_Prep_03"),
            new(DialogueSpeaker.Mother, "Mother", "Oh, sweetheart... It just feels like yesterday you were a little girl running around this house.", 4.3f, null, "S05_Prep_04"),
            new(DialogueSpeaker.Mother, "Mother", "After today, you're starting a new life with your own family... This house is going to feel so quiet without you.", 4.6f, null, "S05_Prep_05"),
            new(DialogueSpeaker.Bride,  "Bride",  "Mom, please don't be sad... I will always be your little girl.", 3.4f, null, "S05_Prep_06"),
            new(DialogueSpeaker.Bride,  "Bride",  "I'm not leaving you behind. I promise I'll come home and visit you every week.", 3.8f, null, "S05_Prep_07"),
            new(DialogueSpeaker.Mother, "Mother", "Hearing you say that makes my heart so warm, Bopha.", 3.4f, null, "S05_Prep_08"),
            new(DialogueSpeaker.Bride,  "Bride",  "Smile for me today, okay? It's our happiest day together.", 3.2f, null, "S05_Prep_09"),
            new(DialogueSpeaker.Mother, "Mother", "You're right, my sweet child... No more tears. Let's finish getting you ready.", 3.8f, null, "S05_Prep_10"),
            new(DialogueSpeaker.Bride,  "Bride",  "I love you so much, Mom.", 2.6f, null, "S05_Prep_11"),
            new(DialogueSpeaker.Mother, "Mother", "I love you too, my daughter.", 2.8f, null, "S05_Prep_12"),
        };

        public static List<DialogueLine> Scene06_CeremonyLines() => new()
        {
            new(DialogueSpeaker.Mother, "Mother", "Are you ready?", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "I think so.", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Don't be nervous. Just smile.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "You're staying with me, right?", 2.5f),
            new(DialogueSpeaker.Mother, "Mother", "Of course. I'm right here.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Thank you, Mom.", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Now go. Everyone is waiting.", 3.0f),
            new(DialogueSpeaker.Groom,  "Groom",  "You look beautiful.", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "Thank you.", 2.0f),
            new(DialogueSpeaker.Groom,  "Groom",  "Are you nervous?", 2.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "A little. What about you?", 2.5f),
            new(DialogueSpeaker.Groom,  "Groom",  "Honestly? Very.", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "I thought you would be confident.", 2.5f),
            new(DialogueSpeaker.Groom,  "Groom",  "Not when I'm standing in front of you.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Haha. You're silly.", 2.0f),
            new(DialogueSpeaker.Groom,  "Groom",  "But I'm happy.", 2.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Me too.", 2.0f),
        };

        public static List<DialogueLine> Scene07_ReceptionLines() => new()
        {
            new(DialogueSpeaker.Mother, "Mother", "Are you enjoying yourself?", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "Yes, Mom. It's been wonderful.", 3.0f),
            new(DialogueSpeaker.Mother, "Mother", "I'm glad.", 2.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "I wish everyone could be here.", 3.0f),
            new(DialogueSpeaker.Mother, "Mother", "I know who you're thinking about.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "He really wanted to come.", 2.5f),
            new(DialogueSpeaker.Mother, "Mother", "I'm sure he did. Don't be sad today.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "I know.", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Today is your day. Enjoy every moment.", 3.5f),
            new(DialogueSpeaker.Groom,  "Groom",  "You've been smiling all evening.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "It's my wedding. I'm allowed to.", 3.0f),
            new(DialogueSpeaker.Groom,  "Groom",  "You look tired, though.", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "A little.", 2.0f),
            new(DialogueSpeaker.Groom,  "Groom",  "It's been a long day. Shall we go inside?", 3.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "Okay. Just let me say goodbye to Mom.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Mom, we're going inside now.", 2.5f),
            new(DialogueSpeaker.Mother, "Mother", "Alright, sweetheart. Get some rest.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "You should rest too.", 2.5f),
            new(DialogueSpeaker.Mother, "Mother", "I will. Don't worry about me.", 3.0f),
            new(DialogueSpeaker.Bride,  "Bride",  "Goodnight, Mom.", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Goodnight, my daughter.", 2.5f),
        };

        public static List<DialogueLine> Scene08_DisappearanceLines() => new()
        {
            // Phase 1: Quiet moment
            new(DialogueSpeaker.Groom,  "Groom",  "Finally, some quiet.", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "It's been a long day.", 2.5f),
            new(DialogueSpeaker.Groom,  "Groom",  "A good one, though.", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "The best.", 2.0f),
            // Phase 2: Disturbance
            new(DialogueSpeaker.Groom,  "Groom",  "Did you hear that?", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "Hear what?", 2.0f),
            new(DialogueSpeaker.Groom,  "Groom",  "I thought someone was outside.", 2.5f),
            new(DialogueSpeaker.Bride,  "Bride",  "Maybe it's just the guests.", 2.5f),
            new(DialogueSpeaker.Groom,  "Groom",  "Wait...", 1.5f),
            // Phase 4: Guest reactions after blackout
            new(DialogueSpeaker.Guest,  "Guest",  "What was that?!", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "That came from their room!", 2.5f),
            new(DialogueSpeaker.Guest,  "Guest",  "Open the door!", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Where is my daughter?!", 2.5f),
            new(DialogueSpeaker.Mother, "Mother", "Sweetheart?!", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "Please answer me!", 2.5f),
            new(DialogueSpeaker.Guest,  "Guest",  "They're not here!", 2.0f),
            new(DialogueSpeaker.Mother, "Mother", "No... no, this can't be happening...", 3.5f),
        };

        // ================================================================
        // FULL TRADITIONAL KHMER WEDDING OPENING CINEMATIC DIALOGUE
        // ================================================================
        public static List<DialogueLine> WeddingCinematic_MorningProcession() => new()
        {
            new(DialogueSpeaker.Guest,  "Achar Om Seng", "The groom's procession has arrived! Welcome to the bride's home!", 3.2f),
            new(DialogueSpeaker.Groom,  "Groom",         "With full respect to your parents and elders, I come to ask for Bopha's hand.", 3.6f),
        };

        public static List<DialogueLine> WeddingCinematic_AncestorsAndHaircut() => new()
        {
            new(DialogueSpeaker.Mother, "Mother", "Ancestors, please watch over our children and bless their marriage with peace.", 3.6f),
            new(DialogueSpeaker.Guest,  "Achar Om Seng", "May every sorrow be cut away today... begin a pure, joyful new life together.", 3.6f),
        };

        public static List<DialogueLine> WeddingCinematic_AfternoonBlessings() => new()
        {
            new(DialogueSpeaker.Guest,  "Venerable Monk", "Pass the sacred Popil flame around them — may prosperity and protection surround this couple.", 3.8f),
            new(DialogueSpeaker.Mother, "Mother", "This red thread binds your wrists in love, health, and lifelong happiness.", 3.4f),
        };

        public static List<DialogueLine> WeddingCinematic_FlowerShowerAndEntrance() => new()
        {
            new(DialogueSpeaker.Groom,  "Groom", "You're glowing under the Pka Sla blossoms, Bopha... I've never been happier.", 3.4f),
            new(DialogueSpeaker.Bride,  "Bride", "Everything feels like a dream come true...", 2.6f),
        };

        public static List<DialogueLine> WeddingCinematic_EveningDinnerAndRomvong() => new()
        {
            new(DialogueSpeaker.Guest,  "Achar Om Seng", "Raise your glasses to the bride and groom! Now let us dance Romvong together!", 3.4f),
            new(DialogueSpeaker.Mother, "Mother", "Look at everyone smiling... enjoy your night, my daughter.", 3.0f),
        };

        public static List<DialogueLine> WeddingCinematic_GroomScreamsAndChases() => new()
        {
            new(DialogueSpeaker.Groom, "Groom", "BOPHA!! NO!! WHAT ARE YOU DOING?!", 2.2f),
            new(DialogueSpeaker.Groom, "Groom", "BOPHA!! STOP!! DON'T GO INTO THE FOREST!!", 2.4f),
            new(DialogueSpeaker.Groom, "Groom", "BOPHA!! COME BACK!! WAIT FOR ME!!", 2.4f),
        };

        public static List<DialogueLine> WeddingCinematic_VillagersForestSearch() => new()
        {
            new(DialogueSpeaker.Mother, "Mother",   "BOPHA!! MY DAUGHTER!! WHERE DID THEY GO?!", 2.8f),
            new(DialogueSpeaker.Guest,  "Villager", "She jumped from the house and ran straight into the woods — he went after her!", 3.4f),
            new(DialogueSpeaker.Guest,  "Villager", "Bring the flashlights!! Spread out into the forest — find them before midnight!", 3.6f),
            new(DialogueSpeaker.Mother, "Mother",   "Bopha... please answer me...!", 3.0f),
        };
    }
}
