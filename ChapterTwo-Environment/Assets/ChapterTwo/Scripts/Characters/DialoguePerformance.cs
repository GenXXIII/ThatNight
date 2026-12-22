using UnityEngine;

namespace ThatNight.ChapterTwo
{
    // One analyser per dialogue channel. Facial rigs only read its current pose.
    internal sealed class DialoguePerformance
    {
        readonly float[] window = new float[1024];
        public float Amplitude { get; private set; }
        public float Brightness { get; private set; }
        public float Jaw { get; private set; }
        public float Spread { get; private set; }
        public float Round { get; private set; }
        public float Accent { get; private set; }
        public float Elapsed { get; private set; }
        public int Turn { get; private set; }
        public bool Recorded { get; private set; }
        string fallback;
        float phraseEnergy;

        public void Begin(AudioClip clip, string text)
        {
            Turn++;
            Recorded = clip;
            fallback = text;
            Elapsed = phraseEnergy = 0f;
            Silence();
        }

        public void Silence()
        {
            Amplitude = Brightness = Jaw = Spread = Round = Accent = 0f;
        }

        public void Tick(AudioSource source, float dt)
        {
            Elapsed += dt;
            if (!Recorded)
            {
                if (string.IsNullOrEmpty(fallback)) { Silence(); return; }
                EvaluateSpeechViseme(fallback, Elapsed, out float jaw, out float spread, out float round, out float accent);
                Amplitude = Jaw = jaw;
                Spread = spread;
                Round = round;
                Accent = accent * jaw;
                return;
            }
            // An offline render advances one simulation frame per image regardless of device playback.
            bool offline = Time.captureFramerate > 0;
            if (!source || (!offline && !source.isPlaying) || !source.clip) { Silence(); return; }

            // Sample a short distance ahead of playback to compensate for the lip rig's damping.
            // Never let GetData wrap the start of the next syllable into the end of a line.
            var clip = source.clip;
            int rate = clip.frequency;
            int frames = window.Length / clip.channels;
            int cursor = offline ? Mathf.RoundToInt(Elapsed * rate) : source.timeSamples;
            bool readable = clip.loadType == AudioClipLoadType.DecompressOnLoad &&
                            clip.loadState == AudioDataLoadState.Loaded && clip.samples >= frames;
            if (readable && cursor + rate / 125 >= clip.samples) { Silence(); return; }
            if (!readable || !clip.GetData(window, Mathf.Min(cursor + rate / 125, clip.samples - frames)))
            {
                source.GetOutputData(window, 0);
                rate = AudioSettings.outputSampleRate;
                Analyse(1, rate, dt);
            }
            else Analyse(clip.channels, rate, dt);
        }

        // Energy controls opening, spectral balance suggests rounding vs spreading.
        // Slow phrase energy separates isolated stresses from sustained vowels.
        void Analyse(int channels, int rate, float dt)
        {
            float energy = 0f, deltaEnergy = 0f, previous = window[0];
            for (int i = 0; i < window.Length; i += channels)
            {
                float sample = window[i], diff = sample - previous;
                energy += sample * sample;
                deltaEnergy += diff * diff;
                previous = sample;
            }
            float rms = Mathf.Sqrt(energy * channels / window.Length);
            float gate = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.004f, 0.020f, rms));
            float slope = Mathf.Sqrt(deltaEnergy / Mathf.Max(energy, 0.00001f)) * rate / 48000f;
            Brightness = Mathf.InverseLerp(0.07f, 0.42f, slope) * gate;
            Amplitude = gate * Mathf.Sqrt(Mathf.Clamp01(rms * 3.8f));
            phraseEnergy = Mathf.Lerp(phraseEnergy, Amplitude, 1f - Mathf.Exp(-5f * dt));
            Accent = Mathf.Clamp01(Amplitude - phraseEnergy - 0.08f);
            Jaw = Amplitude * Mathf.Lerp(0.94f, 0.22f, Brightness);
            Spread = Amplitude * Mathf.Lerp(0.08f, 0.86f, Brightness);
            Round = Amplitude * 0.48f * (1f - Mathf.InverseLerp(0.045f, 0.16f, slope));
        }

        static void EvaluateSpeechViseme(string text, float elapsed, out float jawOpen, out float spread, out float pucker, out float browPulse)
        {
            const float charsPerSec = 13.8f;
            float fIdx = elapsed * charsPerSec;
            int idx = Mathf.FloorToInt(fIdx);
            if (idx >= text.Length)
            {
                jawOpen = spread = pucker = browPulse = 0f;
                return;
            }
            float frac = fIdx - idx;
            float env = Mathf.Sin(Mathf.Clamp01(frac) * Mathf.PI);
            char raw = text[idx];
            char c = char.ToLowerInvariant(raw);

            jawOpen = 0f;
            spread = 0f;
            pucker = 0f;
            browPulse = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 2.6f));

            // Khmer Unicode range (\u1780..\u17FF)
            if (raw >= '\u1780' && raw <= '\u17FF')
            {
                if (raw == '\u17D4' || raw == '\u17D5') // ។ ៕ Khmer full stops
                {
                    jawOpen = 0.02f;
                }
                else if (raw == '\u1798' || raw == '\u1794' || raw == '\u1796' || raw == '\u1797') // ម ប ព ភ bilabials
                {
                    jawOpen = 0.04f;
                }
                else if (raw == '\u17B6' || raw == '\u17C4' || raw == '\u17C5') // ា ោ ៅ wide vowels
                {
                    jawOpen = 0.86f * (0.45f + 0.55f * env);
                    pucker = raw == '\u17C4' ? 0.65f * env : 0.15f;
                }
                else if (raw >= '\u17B7' && raw <= '\u17BA') // ិ ី ឹ ឺ front vowels
                {
                    jawOpen = 0.48f * env;
                    spread = 0.68f * env;
                }
                else if (raw >= '\u17BB' && raw <= '\u17BD') // ុ ូ ួ rounded vowels
                {
                    jawOpen = 0.62f * env;
                    pucker = 0.78f * env;
                }
                else
                {
                    jawOpen = 0.44f * env;
                    spread = 0.22f * env;
                }
                return;
            }

            switch (c)
            {
                case 'a':
                    jawOpen = 0.88f * (0.45f + 0.55f * env);
                    spread = 0.25f;
                    break;
                case 'e':
                case 'i':
                case 'y':
                    jawOpen = 0.52f * (0.45f + 0.55f * env);
                    spread = 0.68f * env;
                    break;
                case 'o':
                case 'u':
                case 'w':
                    jawOpen = 0.66f * (0.45f + 0.55f * env);
                    pucker = 0.78f * env;
                    break;
                case 'm':
                case 'b':
                case 'p':
                    jawOpen = 0.04f;
                    break;
                case 'f':
                case 'v':
                    jawOpen = 0.18f * env;
                    spread = 0.20f;
                    break;
                case ' ':
                case ',':
                case '.':
                case '!':
                case '?':
                case '\u2014':
                case '-':
                case '"':
                    jawOpen = 0.02f;
                    browPulse = c == '!' || c == '?' ? 0.85f : 0.12f;
                    break;
                default:
                    jawOpen = 0.34f * env;
                    spread = 0.16f * env;
                    break;
            }
        }
    }

    // Each turn gets its own minimum screen time. Map playback back into the
    // original normalized shot so blocking and cut points still hit their cues.
    internal sealed class DialogueTiming
    {
        readonly float[] marks, seconds;
        public float Duration => seconds[seconds.Length - 1];

        public DialogueTiming(int count, float lead)
        {
            marks = new float[count + 1];
            seconds = new float[count + 1];
            marks[0] = lead;
        }

        public void Schedule(int i, float end, float original, float minimum)
        {
            if (i == 0) seconds[0] = original * marks[0];
            marks[i + 1] = end;
            seconds[i + 1] = seconds[i] + Mathf.Max(original * (end - marks[i]), minimum);
        }

        public float ShotTime(float u)
        {
            float time = u * Duration;
            if (time < seconds[0]) return marks[0] * time / seconds[0];
            for (int i = 1; i < seconds.Length; i++)
                if (time < seconds[i])
                    return Mathf.Lerp(marks[i - 1], marks[i], Mathf.InverseLerp(seconds[i - 1], seconds[i], time));
            return 1f;
        }
    }

    // A listener gives a single delayed acknowledgment. A fresh turn or cut
    // cancels the previous response. The result is a pose target, never additive drift.
    internal struct ListenerResponse
    {
        int turn;
        float onset;
        public float Pitch(DialoguePerformance speech, bool attentive, float personality)
        {
            if (speech == null || !attentive) { onset = -1f; return 0f; }
            if (turn != speech.Turn)
            {
                turn = speech.Turn;
                onset = -1f;
            }
            if (onset < 0f && speech.Amplitude > 0.18f)
                onset = speech.Elapsed + 0.33f + Mathf.Repeat(personality * 0.37f, 0.43f);
            if (onset < 0f) return 0f;
            float u = Mathf.Clamp01((speech.Elapsed - onset) / 0.56f);
            return 4.2f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * Mathf.PI * 1.45f);
        }
    }
}
