using System;
using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public enum ChapterTwoSpeaker
    {
        Protagonist,
        Coworker1,
        Coworker2,
        Aunt,
        TeamLeader,
        Ghost,
        Vendor,
        Neighbour
    }

    [Serializable]
    public struct ChapterTwoDialogueLine
    {
        public ChapterTwoSpeaker speaker;
        public string speakerName;
        public string text;
        public string voiceId;

        public ChapterTwoDialogueLine(ChapterTwoSpeaker speaker, string name, string text, string voiceId = null)
        {
            this.speaker = speaker;
            this.speakerName = name;
            this.text = text;
            this.voiceId = voiceId;
        }
    }

    /// <summary>
    /// Dedicated Chapter 2 dialogue, Khmer voice playback, real-time lip-sync analyzer,
    /// and shaped Khmer + English cinema subtitle renderer.
    /// Completely separated from ChapterOneNarrative so Chapter 1 and Chapter 2 never collide.
    /// </summary>
    public sealed class ChapterTwoNarrative : MonoBehaviour
    {
        public static ChapterTwoNarrative Instance { get; private set; }

        public bool ShowSubtitles { get; set; } = true;
        public bool ShowBilingualSubtitles { get; set; } = true;
        public bool EnableKhmerVoiceAudio { get; set; } = true;

        public ChapterTwoDialogueLine CurrentLine { get; private set; }
        public bool IsPlaying { get; private set; }
        public float CurrentSubtitleAlpha => lineAlpha;
        public bool IsVoiceAudioPlaying => voiceSource != null && voiceSource.isPlaying;
        internal readonly DialoguePerformance Performance = new();
        public float CurrentVoiceAmplitude => Performance.Amplitude;
        public float CurrentVoiceBrightness => Performance.Brightness;

        readonly Dictionary<string, AudioClip> cachedClips = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> khmerTextById = new(StringComparer.OrdinalIgnoreCase);
        AudioSource voiceSource;
        bool manifestLoaded;
        float lineAlpha;

        GUIStyle outlineStyle;
        GUIStyle lineStyle;
        ChapterTwoSpeaker lastSpeaker;
        string lastName, lastText, lastVoiceId;
        string cachedKhmerLine;
        string cachedOutlineEng = "";
        string cachedColoredEng = "";
        Color cachedTint = Color.white;

        [Serializable]
        sealed class ManifestEntry { public string id; public string text; public string english; }
        [Serializable]
        sealed class ManifestWrapper { public ManifestEntry[] lines; }

        void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (IsPlaying) Performance.Tick(voiceSource, Time.deltaTime);
            else Performance.Silence();
        }

        void EnsureManifestLoaded()
        {
            if (manifestLoaded) return;
            manifestLoaded = true;
            var asset = Resources.Load<TextAsset>("ChapterTwo/Audio/Voices/khmer_dialogue_ch2");
            if (!asset || string.IsNullOrEmpty(asset.text)) return;
            try
            {
                string raw = asset.text.Trim();
                string json = raw.StartsWith("[", StringComparison.Ordinal) ? "{\"lines\":" + raw + "}" : raw;
                var parsed = JsonUtility.FromJson<ManifestWrapper>(json);
                if (parsed?.lines == null) return;
                for (int i = 0; i < parsed.lines.Length; i++)
                {
                    var item = parsed.lines[i];
                    if (item != null && !string.IsNullOrEmpty(item.id) && !string.IsNullOrEmpty(item.text))
                        khmerTextById[item.id] = item.text;
                }
            }
            catch (Exception) { }
        }

        public string GetKhmerText(string voiceId)
        {
            if (string.IsNullOrEmpty(voiceId)) return null;
            EnsureManifestLoaded();
            return khmerTextById.TryGetValue(voiceId, out var kh) ? kh : null;
        }

        public AudioClip ResolveClip(string voiceId)
        {
            if (!EnableKhmerVoiceAudio || string.IsNullOrEmpty(voiceId)) return null;
            if (!cachedClips.TryGetValue(voiceId, out var clip))
            {
                clip = Resources.Load<AudioClip>("ChapterTwo/Audio/Voices/HumanOverrides/" + voiceId);
                if (!clip) clip = Resources.Load<AudioClip>("ChapterTwo/Audio/Voices/" + voiceId);
                cachedClips[voiceId] = clip;
            }
            return clip;
        }

        public float GetVoiceDuration(string voiceId)
        {
            var c = ResolveClip(voiceId);
            return c ? c.length : 0f;
        }

        public float GetReadableDuration(string english, string voiceId)
        {
            string kh = GetKhmerText(voiceId);
            return Mathf.Max(2.4f, (english?.Length ?? 0) / 16f + 0.55f, (kh?.Length ?? 0) / 21f + 0.55f);
        }

        public bool IsCurrentSpeaker(ChapterTwoSpeaker? role)
        {
            if (!IsPlaying || !role.HasValue || CurrentLine.speaker != role.Value || string.IsNullOrEmpty(CurrentLine.text))
                return false;
            if (ResolveClip(CurrentLine.voiceId) != null && !IsVoiceAudioPlaying)
                return false;
            return true;
        }

        public void SetCinematicSubtitle(ChapterTwoSpeaker speaker, string speakerName, string text, string voiceId = null)
        {
            ShowSubtitles = true;
            if (string.IsNullOrEmpty(text))
            {
                ClearCinematicSubtitle();
                return;
            }
            CurrentLine = new ChapterTwoDialogueLine(speaker, speakerName, text, voiceId);
            IsPlaying = true;
            lineAlpha = 1f;

            var clip = ResolveClip(voiceId);
            if (!voiceSource)
            {
                var go = new GameObject("ChapterTwo Dialogue Voice");
                go.transform.SetParent(transform, false);
                voiceSource = go.AddComponent<AudioSource>();
                voiceSource.playOnAwake = false;
                voiceSource.spatialBlend = 0f;
            }
            voiceSource.Stop();
            Performance.Begin(clip, GetKhmerText(voiceId) ?? text);
            if (clip)
            {
                voiceSource.clip = clip;
                voiceSource.volume = 1f;
                voiceSource.Play();
            }
        }

        public void ClearCinematicSubtitle()
        {
            if (voiceSource && voiceSource.isPlaying) voiceSource.Stop();
            Performance.Silence();
            IsPlaying = false;
            CurrentLine = default;
            lineAlpha = 0f;
        }

        public static Color GetSpeakerColor(ChapterTwoSpeaker speaker) => speaker switch
        {
            ChapterTwoSpeaker.Protagonist => new Color(0.76f, 0.90f, 1.00f),
            ChapterTwoSpeaker.Coworker1   => new Color(0.88f, 0.92f, 0.78f),
            ChapterTwoSpeaker.Coworker2   => new Color(0.98f, 0.84f, 0.88f),
            ChapterTwoSpeaker.Aunt        => new Color(1.00f, 0.86f, 0.62f),
            ChapterTwoSpeaker.TeamLeader  => new Color(0.95f, 0.88f, 0.66f),
            ChapterTwoSpeaker.Ghost       => new Color(0.86f, 0.34f, 0.34f),
            _                             => Color.white
        };

        public static string GetKhmerSpeakerName(ChapterTwoSpeaker speaker, string voiceId = null) => speaker switch
        {
            ChapterTwoSpeaker.Protagonist => "អូផាន់",
            ChapterTwoSpeaker.Vendor => "អ្នកលក់ផ្លែឈើ",
            ChapterTwoSpeaker.Neighbour => "អ្នកជិតខាង",
            ChapterTwoSpeaker.Coworker1   => "ដារ៉ា",
            ChapterTwoSpeaker.Coworker2   => "ស្រីមុំ",
            ChapterTwoSpeaker.Aunt        => (!string.IsNullOrEmpty(voiceId) && (voiceId.StartsWith("CH2_S03_", StringComparison.OrdinalIgnoreCase)||voiceId.StartsWith("MC_Call")))
                                             ? "មីង (តាមទូរស័ព្ទ)"
                                             : "មីង",
            ChapterTwoSpeaker.TeamLeader  => "លោកប្រធានក្រុម",
            ChapterTwoSpeaker.Ghost       => "សំឡេងខ្សឹប",
            _                             => ""
        };

        public string GetActiveShapedKhmerSubtitle(out Color tint, out string englishLine)
        {
            tint = Color.white;
            englishLine = null;
            if (!ShowSubtitles || !IsPlaying || string.IsNullOrEmpty(CurrentLine.text)) return null;
            tint = GetSpeakerColor(CurrentLine.speaker);
            string disp = string.IsNullOrEmpty(CurrentLine.speakerName) ? CurrentLine.speaker.ToString() : CurrentLine.speakerName;
            englishLine = $"{disp}: {CurrentLine.text}";
            string kh = GetKhmerText(CurrentLine.voiceId);
            if (string.IsNullOrEmpty(kh)) return null;
            return $"{GetKhmerSpeakerName(CurrentLine.speaker, CurrentLine.voiceId)}៖ {kh}";
        }

        void OnGUI()
        {
            if (!ShowSubtitles || !IsPlaying || string.IsNullOrEmpty(CurrentLine.text)) return;
            GUI.depth = -10;

            if (outlineStyle == null)
            {
                Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                outlineStyle = new GUIStyle(GUI.skin.label)
                {
                    font = f,
                    fontSize = 14,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.UpperCenter,
                    wordWrap = true,
                    richText = true
                };
                lineStyle = new GUIStyle(outlineStyle);
            }

            if (lastSpeaker != CurrentLine.speaker || lastName != CurrentLine.speakerName ||
                lastText != CurrentLine.text || lastVoiceId != CurrentLine.voiceId)
            {
                lastSpeaker = CurrentLine.speaker;
                lastName = CurrentLine.speakerName;
                lastText = CurrentLine.text;
                lastVoiceId = CurrentLine.voiceId;

                string disp = string.IsNullOrEmpty(lastName) ? lastSpeaker.ToString() : lastName;
                cachedTint = GetSpeakerColor(lastSpeaker);
                string hex = ColorUtility.ToHtmlStringRGB(cachedTint);
                string kh = GetKhmerText(lastVoiceId);
                cachedKhmerLine = !string.IsNullOrEmpty(kh) ? $"{GetKhmerSpeakerName(lastSpeaker, lastVoiceId)}៖ {kh}" : null;
                cachedOutlineEng = $"<b>{disp}:</b> {lastText}";
                cachedColoredEng = $"<color=#{hex}><b>{disp}:</b></color> {lastText}";
            }

            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float sw = Screen.width / scale;
            float sh = Screen.height / scale;

            const float boxW = 1000f;
            float engH = lineStyle.CalcHeight(new GUIContent(cachedColoredEng), boxW);
            float engY = sh - 68f - engH;

            if (!string.IsNullOrEmpty(cachedKhmerLine))
            {
                var plate = KhmerShapedTextRenderer.GetOrCreatePlate(
                    cachedKhmerLine, KhmerFontRole.BodyAndSubtitle, 16, 1040,
                    Color.Lerp(cachedTint, Color.white, 0.35f), Color.white, true);
                if (plate.IsValid)
                {
                    float khY = engY - plate.LogicalHeight - 10f;
                    KhmerShapedTextRenderer.DrawPlate(
                        new Vector2(sw * 0.5f, khY), cachedKhmerLine,
                        KhmerFontRole.BodyAndSubtitle, 16, 1040,
                        Color.Lerp(cachedTint, Color.white, 0.35f), Color.white, lineAlpha, true);
                }
            }

            if (ShowBilingualSubtitles || string.IsNullOrEmpty(cachedKhmerLine))
            {
                Rect r = new Rect((sw - boxW) * 0.5f, engY, boxW, engH);
                outlineStyle.normal.textColor = new Color(0f, 0f, 0f, 0.96f);
                GUI.color = new Color(1f, 1f, 1f, lineAlpha);
                const float o = 1.0f;
                GUI.Label(new Rect(r.x - o, r.y - o, r.width, r.height), cachedOutlineEng, outlineStyle);
                GUI.Label(new Rect(r.x + o, r.y - o, r.width, r.height), cachedOutlineEng, outlineStyle);
                GUI.Label(new Rect(r.x - o, r.y + o, r.width, r.height), cachedOutlineEng, outlineStyle);
                GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), cachedOutlineEng, outlineStyle);
                lineStyle.normal.textColor = new Color(0.97f, 0.96f, 0.92f, 1f);
                GUI.Label(r, cachedColoredEng, lineStyle);
                GUI.color = Color.white;
            }

            // Subtle Chapter-1 style Space skip cue whenever any character is speaking
            {
                var skipStyle = new GUIStyle(outlineStyle) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
                Rect sr = new Rect(0f, sh - 24f, sw, 18f);
                skipStyle.normal.textColor = new Color(0f, 0f, 0f, 0.85f * lineAlpha);
                GUI.Label(new Rect(sr.x + 1f, sr.y + 1f, sr.width, sr.height), "SPACE  Skip", skipStyle);
                skipStyle.normal.textColor = new Color(0.92f, 0.86f, 0.72f, 0.78f * lineAlpha);
                GUI.Label(sr, "SPACE  Skip", skipStyle);
            }

            GUI.matrix = prev;
        }
    }
}
