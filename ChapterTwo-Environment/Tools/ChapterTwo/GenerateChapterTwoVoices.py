"""
GenerateChapterTwoVoices.py
Generates 48 kHz humanized emotional Khmer voice WAVs for THAT NIGHT Chapter 2
into Assets/ChapterTwo/Resources/ChapterTwo/Audio/Voices/.
Uses pure numpy + miniaudio + wave + edge_tts (no scipy/soundfile required).
"""
from __future__ import annotations

import asyncio
import json
import math
import shutil
import wave
from pathlib import Path

import edge_tts
import miniaudio
import numpy as np

PROJECT_DIR = Path(__file__).resolve().parents[2]
MANIFEST_PATH = Path(__file__).resolve().parent / "ChapterTwoVoiceDialogue.json"
VOICES_OUT_DIR = PROJECT_DIR / "Assets" / "ChapterTwo" / "Resources" / "ChapterTwo" / "Audio" / "Voices"

ROLE_PROFILES: dict[str, dict] = {
    "ghost": {"voice": "km-KH-SreymomNeural", "rate": -20, "pitch": 0, "formant": 1.0, "space": "outdoors", "emotion": "uneasy", "gain": 0.92},
    "protag_calm":         {"voice": "km-KH-PisethNeural",  "rate": -3,  "pitch": -2, "formant": 0.985, "space": "office",      "emotion": "calm",       "gain": 1.00},
    "protag_alarmed":      {"voice": "km-KH-PisethNeural",  "rate": 5,   "pitch": 1,  "formant": 0.985, "space": "hallway",     "emotion": "urgent",     "gain": 1.05},
    "protag_shocked":      {"voice": "km-KH-PisethNeural",  "rate": 6,   "pitch": 3,  "formant": 0.985, "space": "hallway",     "emotion": "shock",      "gain": 1.08},
    "protag_urgent":       {"voice": "km-KH-PisethNeural",  "rate": 4,   "pitch": 0,  "formant": 0.985, "space": "hallway",     "emotion": "urgent",     "gain": 1.04},
    "protag_determined":   {"voice": "km-KH-PisethNeural",  "rate": -1,  "pitch": -2, "formant": 0.985, "space": "hallway",     "emotion": "tender",     "gain": 1.02},
    "protag_formal":       {"voice": "km-KH-PisethNeural",  "rate": 1,   "pitch": -2, "formant": 0.985, "space": "office",      "emotion": "formal",     "gain": 1.02},
    "protag_quiet":        {"voice": "km-KH-PisethNeural",  "rate": -10, "pitch": -4, "formant": 0.985, "space": "intimate",    "emotion": "tender",     "gain": 0.94},
    "protag_uneasy":       {"voice": "km-KH-PisethNeural",  "rate": -8,  "pitch": -3, "formant": 0.985, "space": "outdoors",    "emotion": "uneasy",     "gain": 0.98},
    "coworker1_casual":    {"voice": "km-KH-PisethNeural",  "rate": 2,   "pitch": 3,  "formant": 1.025, "space": "hallway",     "emotion": "calm",       "gain": 0.98},
    "coworker1_serious":   {"voice": "km-KH-PisethNeural",  "rate": -1,  "pitch": 1,  "formant": 1.025, "space": "hallway",     "emotion": "calm",       "gain": 1.00},
    "coworker2_concerned": {"voice": "km-KH-SreymomNeural", "rate": -2,  "pitch": 2,  "formant": 1.030, "space": "hallway",     "emotion": "uneasy",     "gain": 0.98},
    "aunt_phone_shaky":    {"voice": "km-KH-SreymomNeural", "rate": -8,  "pitch": -5, "formant": 0.912, "space": "nokia_phone", "emotion": "tearful",    "gain": 1.00},
    "aunt_phone_crying":   {"voice": "km-KH-SreymomNeural", "rate": -12, "pitch": -6, "formant": 0.910, "space": "nokia_phone", "emotion": "broken",     "gain": 1.02},
    "aunt_home_grief":     {"voice": "km-KH-SreymomNeural", "rate": -10, "pitch": -5, "formant": 0.912, "space": "outdoors",    "emotion": "tearful",    "gain": 1.04},
    "leader_firm":         {"voice": "km-KH-PisethNeural",  "rate": -4,  "pitch": -6, "formant": 0.905, "space": "exec_office", "emotion": "formal",     "gain": 1.05},
    "leader_supportive":   {"voice": "km-KH-PisethNeural",  "rate": -5,  "pitch": -5, "formant": 0.905, "space": "exec_office", "emotion": "formal",     "gain": 1.04},
}


def fft_band_filter(x: np.ndarray, sr: int, low_hz: float | None = None, high_hz: float | None = None) -> np.ndarray:
    n = len(x)
    if n < 64:
        return x
    freqs = np.fft.rfftfreq(n, d=1.0 / sr)
    spec = np.fft.rfft(x)
    mask = np.ones_like(freqs, dtype=np.float32)
    if low_hz is not None and low_hz > 0:
        mask *= 1.0 / np.sqrt(1.0 + (low_hz / np.maximum(freqs, 1.0)) ** 6)
    if high_hz is not None and high_hz > 0:
        mask *= 1.0 / np.sqrt(1.0 + (freqs / high_hz) ** 6)
    return np.fft.irfft(spec * mask, n=n).astype(np.float32)


def phase_vocoder_stretch(x: np.ndarray, rate: float) -> np.ndarray:
    if abs(rate - 1.0) < 0.012 or len(x) < 4096:
        return x
    n_fft, hop = 2048, 256
    win = np.hanning(n_fft).astype(np.float32)
    pad_x = np.pad(x, (n_fft // 2, n_fft // 2))
    n_frames = 1 + (len(pad_x) - n_fft) // hop
    if n_frames < 4:
        return x
    frames = np.lib.stride_tricks.sliding_window_view(pad_x, n_fft)[::hop][:n_frames]
    stft = np.fft.rfft(frames * win, axis=1)
    omega = 2.0 * np.pi * hop * np.arange(stft.shape[1], dtype=np.float32) / n_fft
    time_steps = np.arange(0, n_frames - 1, rate, dtype=np.float32)
    out_len = int(len(time_steps) * hop + n_fft)
    y = np.zeros(out_len, dtype=np.float32)
    wsum = np.zeros(out_len, dtype=np.float32)
    phase_acc = np.angle(stft[0]).astype(np.float32)
    for out_i, t in enumerate(time_steps):
        idx = int(t)
        frac = t - idx
        b0, b1 = stft[idx], stft[min(idx + 1, n_frames - 1)]
        mag = (1.0 - frac) * np.abs(b0) + frac * np.abs(b1)
        dphi = np.angle(b1) - np.angle(b0) - omega
        dphi -= 2.0 * np.pi * np.round(dphi / (2.0 * np.pi))
        phase_acc = phase_acc + omega + dphi
        grain = np.fft.irfft(mag * np.exp(1j * phase_acc), n=n_fft).astype(np.float32) * win
        pos = out_i * hop
        y[pos : pos + n_fft] += grain
        wsum[pos : pos + n_fft] += win * win
    valid = wsum > 1e-4
    y[valid] /= wsum[valid]
    trim = n_fft // 2
    return y[trim : max(trim + 1, len(y) - trim)]


def shift_formants(x: np.ndarray, formant_ratio: float) -> np.ndarray:
    if abs(formant_ratio - 1.0) < 0.012 or len(x) < 2048:
        return x
    stretched = phase_vocoder_stretch(x, rate=1.0 / formant_ratio)
    out_len = max(256, int(round(len(stretched) / formant_ratio)))
    xp = np.linspace(0.0, 1.0, len(stretched), dtype=np.float64)
    xnew = np.linspace(0.0, 1.0, out_len, dtype=np.float64)
    return np.interp(xnew, xp, stretched).astype(np.float32)


def master_voice(x: np.ndarray, sr: int, space: str, emotion: str, gain: float) -> np.ndarray:
    x = fft_band_filter(x.astype(np.float32), sr, low_hz=75.0)

    if emotion in ("broken", "tearful"):
        t = np.arange(len(x), dtype=np.float32) / sr
        x = x * (1.0 + (0.042 if emotion == "broken" else 0.022) * np.sin(2.0 * np.pi * 5.4 * t))

    if space == "nokia_phone":
        x = fft_band_filter(x, sr, low_hz=340.0, high_hz=3250.0)
        x = np.tanh(x * 1.48) * 0.78
    else:
        x = fft_band_filter(x, sr, high_hz=11000.0)
        x = np.tanh(x * 1.14) / 1.08

        taps = {
            "office":      [(0.015, 0.065), (0.033, 0.038)],
            "hallway":     [(0.022, 0.100), (0.048, 0.058), (0.085, 0.028)],
            "exec_office": [(0.014, 0.055), (0.029, 0.030)],
            "outdoors":    [(0.055, 0.075), (0.125, 0.032)],
        }.get(space, [])
        if taps:
            max_d = int(sr * max(d for d, _ in taps))
            padded = np.pad(x, (0, max_d))
            ref_sig = fft_band_filter(x, sr, high_hz=3600.0)
            for delay_s, mix in taps:
                di = int(sr * delay_s)
                padded[di : di + len(ref_sig)] += ref_sig * mix
            x = padded

    x = np.pad(x, (int(sr * 0.035), int(sr * 0.055)))
    fn = min(int(sr * 0.014), len(x) // 4)
    if fn > 4:
        r = np.linspace(0.0, 1.0, fn, dtype=np.float32)
        x[:fn] *= r
        x[-fn:] *= r[::-1]
    pk = float(np.max(np.abs(x))) if len(x) else 0.0
    if pk > 1e-5:
        x = x * (min(0.92, 0.80 * gain) / pk)
    return np.clip(x, -0.98, 0.98).astype(np.float32)


def save_wav_pcm16(path: Path, samples: np.ndarray, sr: int) -> None:
    pcm = np.clip(samples * 32767.0, -32768, 32767).astype(np.int16)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())


async def run_all(only_ids: set[str] | None = None) -> int:
    VOICES_OUT_DIR.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(MANIFEST_PATH, VOICES_OUT_DIR / "khmer_dialogue_ch2.json")
    entries = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    # The new prologue is reserved for recorded performances in HumanOverrides.
    entries = [e for e in entries if e["role_voice"] != "human_override"]
    if only_ids:
        entries = [e for e in entries if e["id"] in only_ids]
    target_sr = 48000
    durations = []
    old = VOICES_OUT_DIR / "voice_durations_ch2.json"
    if only_ids and old.exists():
        durations = [d for d in json.loads(old.read_text(encoding="utf-8")) if d["id"] not in only_ids and d["id"] in {v["id"] for v in json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))}]

    print(f"[ChapterTwoVoices] Synthesizing {len(entries)} humanized 48 kHz Khmer voice lines...")
    for idx, e in enumerate(entries, 1):
        vid = e["id"]
        prof = ROLE_PROFILES[e["role_voice"]]
        formant = float(prof["formant"])
        f0_comp = int(round((1.0 - formant) * 145.0))
        rate_str = f"{int(prof['rate']):+d}%"
        pitch_str = f"{int(prof['pitch']) + f0_comp:+d}Hz"

        tts_text = e["text"].replace("?!", " ").replace("?...", " ").replace("!...", " ").replace("...", " ").replace("?", " ").replace("!", " ").strip()
        mp3 = bytearray()
        for attempt in range(12):
            try:
                mp3.clear()
                comm = edge_tts.Communicate(
                    text=tts_text,
                    voice=prof["voice"],
                    rate=rate_str,
                    pitch=pitch_str,
                )
                async for ch in comm.stream():
                    if ch["type"] == "audio":
                        mp3.extend(ch["data"])
                if len(mp3) > 128:
                    break
            except Exception as ex:
                print(f"    retry {attempt+1} for {vid}: {ex}")
            await asyncio.sleep(1.2)
        await asyncio.sleep(0.5)

        if len(mp3) <= 128:
            raise RuntimeError(f"Empty TTS audio for {vid}")

        dec = miniaudio.decode(bytes(mp3), output_format=miniaudio.SampleFormat.FLOAT32, nchannels=1, sample_rate=target_sr)
        raw = np.frombuffer(dec.samples, dtype=np.float32).copy()
        mask = np.abs(raw) > 0.004
        if np.any(mask):
            ii = np.where(mask)[0]
            raw = raw[max(0, int(ii[0]) - 600) : min(len(raw), int(ii[-1]) + 1000)]

        sculpted = shift_formants(raw, formant)
        mastered = master_voice(sculpted, target_sr, prof["space"], prof["emotion"], float(prof["gain"]))
        if e["role_voice"] == "ghost":
            noise = np.random.default_rng(902).normal(size=len(raw))
            envelope = np.sqrt(np.convolve(raw * raw, np.ones(740) / 740, "same"))
            hiss = noise - np.convolve(noise, np.ones(10) / 10, "same")
            mastered = np.pad(raw * 0.42 + np.convolve(hiss, np.ones(6) / 6, "same") * envelope * 1.9, (0, 36000)).astype(np.float32)
            for delay, g in [(1950, 0.35), (7010, 0.28), (15140, 0.20), (24600, 0.12)]:
                mastered[delay:] += mastered[:-delay] * g
            mastered *= 0.78 / (float(np.max(np.abs(mastered))) + 1e-8)

        out_path = VOICES_OUT_DIR / f"{vid}.wav"
        save_wav_pcm16(out_path, mastered, target_sr)
        dur = round(len(mastered) / float(target_sr), 3)
        durations.append({"id": vid, "duration_sec": dur, "speaker": e["speaker"]})
        print(f"  [{idx:02d}/{len(entries):02d}] [OK] {out_path.name} ({dur:.2f}s, {e['role_voice']})")

    (VOICES_OUT_DIR / "voice_durations_ch2.json").write_text(json.dumps(durations, indent=2), encoding="utf-8")
    print(f"[ChapterTwoVoices] Done! Saved {len(durations)} clips to {VOICES_OUT_DIR}")
    return 0


if __name__ == "__main__":
    import sys
    only = None
    if "--only" in sys.argv:
        i = sys.argv.index("--only")
        only = set(sys.argv[i + 1 :])
    raise SystemExit(asyncio.run(run_all(only)))
