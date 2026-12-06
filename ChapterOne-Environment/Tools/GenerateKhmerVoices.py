"""
GenerateKhmerVoices.py — Human-Performance Khmer Emotional Voice Pipeline for THAT NIGHT
========================================================================================
Produces natural, emotionally expressive, age-distinct 48 kHz Khmer character voice WAVs:

1. Human Overrides First (`Assets/ChapterOne/Resources/Audio/Voices/HumanOverrides/<id>.wav`):
   If you export a real human recording or custom voice-app clip into `HumanOverrides/`,
   this pipeline automatically masters it to 48 kHz and preserves it untouched by TTS!
2. Local OpenBMB VoxCPM2 Khmer (`--engine voxcpm2`):
   Supports zero-shot reference voice cloning (`--reference-dir` or per-role reference WAVs)
   and rich emotional style prompts when running with CUDA GPU.
3. Expressive Multi-Clause Humanized Neural Engine (`--engine neural`, fast on CPU):
   Eliminates flat "AI TTS" monotony via:
   - Clause-by-clause emotional prosody arcs (dynamic pitch/rate inflection across `...`, `!`, `?`, pauses),
   - True STFT Phase-Vocoder + Resampling Vocal-Tract Formant Sculpting (giving 21yo Bopha, 52yo Mother,
     48yo Auntie Sreymom, 25yo Vanna, 58yo Elder Uncle, 65yo Achar Om Seng, and 70yo Head Monk
     genuinely distinct human vocal-tract sizes and chest resonances!),
   - Subtle organic human breath intakes (gentle sighs, warm breaths, or panicked gasps) before emotional phrases,
   - Natural acoustic early reflections (Cambodian timber house / outdoor marquee / midnight jungle) + warm tube saturation.
"""
from __future__ import annotations

import argparse
import asyncio
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parents[2]
UNITY_PROJECT_DIR = Path(__file__).resolve().parents[1]
MANIFEST_PATH = Path(__file__).resolve().parent / "KhmerVoiceDialogue.json"
VOXCPM_REPO_DIR = ROOT_DIR / "voxcpm2-khmer-tts-"
VOXCPM_SCRIPT = VOXCPM_REPO_DIR / "scripts" / "khmer_tts.py"
VOICES_OUT_DIR = UNITY_PROJECT_DIR / "Assets" / "ChapterOne" / "Resources" / "Audio" / "Voices"
HUMAN_OVERRIDES_DIR = VOICES_OUT_DIR / "HumanOverrides"

# Distinct human vocal-tract & emotional performance profiles:
# formant > 1.0 = smaller/younger vocal tract; formant < 1.0 = deeper/older mature vocal tract!
ROLE_PROFILES: dict[str, dict] = {
    # Young Bride Bopha (~21yo, delicate youthful vocal tract, clear silky warmth)
    "bride_warm":       {"voice": "km-KH-SreymomNeural", "base_rate": -2,  "base_pitch": 4,   "formant": 1.035, "emotion": "tender",     "space": "timber_room", "gain": 1.00},
    "bride_joyful":     {"voice": "km-KH-SreymomNeural", "base_rate": 3,   "base_pitch": 7,   "formant": 1.040, "emotion": "joyful",     "space": "timber_room", "gain": 1.02},
    "bride_uneasy":     {"voice": "km-KH-SreymomNeural", "base_rate": -8,  "base_pitch": 2,   "formant": 1.030, "emotion": "uneasy",     "space": "intimate",    "gain": 0.96},
    "bride_breathless": {"voice": "km-KH-SreymomNeural", "base_rate": 5,   "base_pitch": 6,   "formant": 1.035, "emotion": "breathless", "space": "intimate",    "gain": 1.02},

    # Mother (~52yo Cambodian mother, warm fuller chest resonance — unmistakably distinct from Bopha!)
    "mother_warm":      {"voice": "km-KH-SreymomNeural", "base_rate": -5,  "base_pitch": -4,  "formant": 0.915, "emotion": "maternal",   "space": "timber_room", "gain": 1.03},
    "mother_soft":      {"voice": "km-KH-SreymomNeural", "base_rate": -10, "base_pitch": -6,  "formant": 0.910, "emotion": "tearful",    "space": "timber_room", "gain": 1.00},
    "mother_urgent":    {"voice": "km-KH-SreymomNeural", "base_rate": 7,   "base_pitch": -1,  "formant": 0.925, "emotion": "urgent",     "space": "timber_room", "gain": 1.08},
    "mother_panic":     {"voice": "km-KH-SreymomNeural", "base_rate": 11,  "base_pitch": 3,   "formant": 0.930, "emotion": "panic",      "space": "forest",      "gain": 1.12},
    "mother_scream":    {"voice": "km-KH-SreymomNeural", "base_rate": 13,  "base_pitch": 7,   "formant": 0.935, "emotion": "panic",      "space": "forest",      "gain": 1.16},
    "mother_broken":    {"voice": "km-KH-SreymomNeural", "base_rate": -14, "base_pitch": -5,  "formant": 0.908, "emotion": "broken",     "space": "forest_sob",  "gain": 1.00},

    # Auntie Sreymom (~48yo, lively crisp mid-register village auntie)
    "auntie_lively":    {"voice": "km-KH-SreymomNeural", "base_rate": 5,   "base_pitch": 1,   "formant": 0.965, "emotion": "joyful",     "space": "courtyard",   "gain": 1.02},
    "auntie_alarmed":   {"voice": "km-KH-SreymomNeural", "base_rate": 12,  "base_pitch": 6,   "formant": 0.970, "emotion": "panic",      "space": "courtyard",   "gain": 1.12},

    # Young Groom Vanna (~25yo, sincere warm young baritone)
    "groom_warm":       {"voice": "km-KH-PisethNeural",  "base_rate": -1,  "base_pitch": 2,   "formant": 1.020, "emotion": "tender",     "space": "timber_room", "gain": 1.02},
    "groom_tender":     {"voice": "km-KH-PisethNeural",  "base_rate": -6,  "base_pitch": 0,   "formant": 1.015, "emotion": "intimate",   "space": "intimate",    "gain": 1.00},
    "groom_joyful":     {"voice": "km-KH-PisethNeural",  "base_rate": 4,   "base_pitch": 4,   "formant": 1.025, "emotion": "joyful",     "space": "timber_room", "gain": 1.04},
    "groom_panic":      {"voice": "km-KH-PisethNeural",  "base_rate": 12,  "base_pitch": 9,   "formant": 1.025, "emotion": "panic",      "space": "forest",      "gain": 1.14},

    # Older Brother (2006 Nokia GSM mobile call voice)
    "brother_phone":    {"voice": "km-KH-PisethNeural",  "base_rate": -2,  "base_pitch": -3,  "formant": 0.985, "emotion": "tender",     "space": "nokia_phone", "gain": 0.98},

    # Ceremonial Elders & Buddhist Head Monk (distinct mature male vocal tracts!)
    "achar_ceremonial": {"voice": "km-KH-PisethNeural",  "base_rate": -4,  "base_pitch": -4,  "formant": 0.915, "emotion": "ceremonial", "space": "timber_hall", "gain": 1.06},
    "uncle_warm":       {"voice": "km-KH-PisethNeural",  "base_rate": -2,  "base_pitch": -2,  "formant": 0.940, "emotion": "maternal",   "space": "timber_hall", "gain": 1.04},
    "uncle_jovial":     {"voice": "km-KH-PisethNeural",  "base_rate": 4,   "base_pitch": 2,   "formant": 0.945, "emotion": "joyful",     "space": "courtyard",   "gain": 1.06},
    "monk_chant":       {"voice": "km-KH-PisethNeural",  "base_rate": -13, "base_pitch": -8,  "formant": 0.885, "emotion": "sacred",     "space": "sacred_hall", "gain": 1.05},

    # Male Wedding Guest & Forest Search Villager
    "villager_festive": {"voice": "km-KH-PisethNeural",  "base_rate": 6,   "base_pitch": -3,  "formant": 0.955, "emotion": "joyful",     "space": "courtyard",   "gain": 1.06},
    "villager_urgent":  {"voice": "km-KH-PisethNeural",  "base_rate": 10,  "base_pitch": 2,   "formant": 0.960, "emotion": "panic",      "space": "forest",      "gain": 1.12},
}


def find_venv_python() -> Path | None:
    user_profile = os.environ.get("USERPROFILE") or str(Path.home())
    candidates = [
        Path(user_profile) / "voxcpm2-khmer" / ".venv" / "Scripts" / "python.exe",
        VOXCPM_REPO_DIR / ".venv" / "Scripts" / "python.exe",
    ]
    for c in candidates:
        if c.exists():
            return c
    return None


def detect_voxcpm_cuda(py_exe: Path) -> bool:
    try:
        out = subprocess.check_output(
            [str(py_exe), "-c", "import torch, voxcpm; print('1' if torch.cuda.is_available() else '0')"],
            stderr=subprocess.DEVNULL, text=True, timeout=15,
        ).strip()
        return out == "1"
    except Exception:
        return False


def has_voxcpm_runtime(py_exe: Path | None) -> bool:
    if not py_exe or not VOXCPM_SCRIPT.exists():
        return False
    try:
        result = subprocess.run(
            [str(py_exe), "-c", "import importlib.util; assert importlib.util.find_spec('torch') and importlib.util.find_spec('voxcpm')"],
            stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=15,
        )
        return result.returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def infer_default_role(entry: dict) -> str:
    if entry.get("role_voice") in ROLE_PROFILES:
        return entry["role_voice"]
    sp = str(entry.get("speaker", "Bride"))
    sc = str(entry.get("scene", ""))
    if sp == "Bride":
        return "bride_warm"
    if sp == "Mother":
        return "mother_panic" if sc == "ForestHorror" else "mother_warm"
    if sp == "Groom":
        return "groom_panic" if sc == "ForestHorror" else "groom_warm"
    if sp == "Brother":
        return "brother_phone"
    return "villager_urgent" if sc == "ForestHorror" else "achar_ceremonial"


def split_emotional_clauses(text: str) -> list[tuple[str, float]]:
    """
    Splits Khmer dialogue into natural human breath/thought clauses with realistic pause durations (seconds).
    Preserves punctuation on each clause so neural prosody inflects naturally!
    """
    # Normalize ellipses
    cleaned = re.sub(r"\.{2,}", "...", text.strip())
    parts = re.split(r"(\.\.\.|[!?។៕])", cleaned)
    clauses: list[tuple[str, float]] = []
    cur = ""
    for tok in parts:
        if not tok:
            continue
        if tok in ("...", "!", "?", "។", "៕"):
            cur += tok
            pause = 0.24 if tok == "..." else (0.16 if tok in ("!", "?") else 0.19)
            if cur.strip():
                clauses.append((cur.strip(), pause))
            cur = ""
        else:
            cur += tok
    if cur.strip():
        clauses.append((cur.strip(), 0.0))

    # Further split any extra-long single clause on natural Khmer space pause if > 65 chars
    refined: list[tuple[str, float]] = []
    for cl, p in clauses:
        if len(cl) > 68 and " " in cl:
            words = cl.split(" ")
            mid = len(words) // 2
            left = " ".join(words[:mid]).strip()
            right = " ".join(words[mid:]).strip()
            if left and right:
                refined.append((left, 0.14))
                refined.append((right, p))
                continue
        refined.append((cl, p))
    # Merge very short interjections (e.g. "ឱ!", "ទេ!", "ហាស...") into the following clause so TTS always gets full phrases!
    merged: list[tuple[str, float]] = []
    carry = ""
    for cl, p in refined:
        comb = f"{carry} {cl}".strip() if carry else cl
        if len(comb) < 18:
            carry = comb
        else:
            merged.append((comb, p))
            carry = ""
    if carry:
        if merged:
            prev_cl, prev_p = merged[-1]
            merged[-1] = (f"{prev_cl} {carry}".strip(), prev_p)
        else:
            merged.append((carry, 0.0))
    return merged if merged else [(text.strip(), 0.0)]


def run_neural_engine_in_venv(py_exe: Path, selected: list[dict], overwrite: bool) -> int:
    if Path(sys.executable).resolve() != py_exe.resolve():
        with tempfile.NamedTemporaryFile("w", suffix=".json", encoding="utf-8", delete=False) as tf:
            json.dump(selected, tf, ensure_ascii=False, indent=2)
            tmp_manifest = Path(tf.name)
        try:
            cmd = [str(py_exe), str(Path(__file__).resolve()), "--internal-neural-batch", str(tmp_manifest)]
            if overwrite:
                cmd.append("--overwrite")
            return subprocess.call(cmd)
        finally:
            tmp_manifest.unlink(missing_ok=True)
    return asyncio.run(synthesize_neural_batch(selected, overwrite))


async def synthesize_neural_batch(selected: list[dict], overwrite: bool) -> int:
    import edge_tts
    import miniaudio
    import numpy as np
    import soundfile as sf
    from scipy import signal

    VOICES_OUT_DIR.mkdir(parents=True, exist_ok=True)
    HUMAN_OVERRIDES_DIR.mkdir(parents=True, exist_ok=True)
    target_sr = 48000
    manifest_summary: list[dict] = []

    def phase_vocoder_stretch(x: np.ndarray, rate: float) -> np.ndarray:
        """Clean Hann-window STFT phase vocoder time-stretch (rate > 1 = faster, rate < 1 = slower)."""
        if abs(rate - 1.0) < 0.012 or len(x) < 4096:
            return x
        n_fft = 2048
        hop = 256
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
            b0 = stft[idx]
            b1 = stft[min(idx + 1, n_frames - 1)]
            mag = (1.0 - frac) * np.abs(b0) + frac * np.abs(b1)

            dphi = np.angle(b1) - np.angle(b0) - omega
            dphi = dphi - 2.0 * np.pi * np.round(dphi / (2.0 * np.pi))
            phase_acc = phase_acc + omega + dphi

            grain = np.fft.irfft(mag * np.exp(1j * phase_acc), n=n_fft).astype(np.float32) * win
            pos = out_i * hop
            y[pos : pos + n_fft] += grain
            wsum[pos : pos + n_fft] += win * win

        valid = wsum > 1e-4
        y[valid] /= wsum[valid]
        trim = n_fft // 2
        return y[trim : max(trim + 1, len(y) - trim)]

    def shift_vocal_tract_formants(x: np.ndarray, sr: int, formant_ratio: float) -> np.ndarray:
        """
        Shifts vocal-tract formants (F1/F2/F3) by `formant_ratio` while preserving original tempo!
        Note: Resampling shifts both pitch & formants by `formant_ratio`; we compensate baseline F0
        in `base_pitch` so each character gets an authentic, age-true vocal tract size!
        """
        if abs(formant_ratio - 1.0) < 0.012 or len(x) < 2048:
            return x
        # 1. Time-stretch by formant_ratio first so subsequent resampling restores 100% exact speaking duration
        stretched = phase_vocoder_stretch(x, rate=1.0 / formant_ratio)
        # 2. Resample by 1/formant_ratio -> shifts formants by formant_ratio and restores exact length!
        up = int(round(1000 / formant_ratio))
        down = 1000
        from math import gcd
        g = gcd(up, down)
        shifted = signal.resample_poly(stretched, up // g, down // g).astype(np.float32)
        return shifted

    def synthesize_natural_breath(sr: int, emotion: str, seed_val: int) -> np.ndarray:
        """Generates a subtle, realistic human vocal-tract breath intake before emotional clauses."""
        rng = np.random.default_rng(seed_val)
        if emotion in ("panic", "breathless"):
            dur, amp = 0.125, 0.048
            f1, f2 = 620.0, 1780.0
        elif emotion in ("tearful", "broken", "uneasy"):
            dur, amp = 0.145, 0.030
            f1, f2 = 480.0, 1480.0
        elif emotion in ("intimate", "tender", "maternal"):
            dur, amp = 0.105, 0.019
            f1, f2 = 520.0, 1580.0
        else:
            dur, amp = 0.090, 0.015
            f1, f2 = 540.0, 1650.0

        n = int(sr * dur)
        wn = rng.standard_normal(n).astype(np.float32)
        # Vocal-tract open-glottis formant resonances (F1 + F2 aspiration)
        b1, a1 = signal.iirpeak(f1 / (sr * 0.5), Q=2.8)
        b2, a2 = signal.iirpeak(f2 / (sr * 0.5), Q=3.6)
        breath = 0.62 * signal.lfilter(b1, a1, wn) + 0.38 * signal.lfilter(b2, a2, wn)
        sos_lp = signal.butter(2, 4200.0 / (sr * 0.5), btype="lowpass", output="sos")
        breath = signal.sosfilt(sos_lp, breath).astype(np.float32)

        u = np.linspace(0.0, 1.0, n, dtype=np.float32)
        env = np.maximum(0.0, np.sin(u * np.pi)) ** 1.35
        breath *= env
        pk = float(np.max(np.abs(breath))) + 1e-6
        return (breath / pk) * amp

    def trim_clause_edges(x: np.ndarray, sr: int) -> np.ndarray:
        mask = np.abs(x) > 0.0045
        if not np.any(mask):
            return x
        idx = np.where(mask)[0]
        s0 = max(0, int(idx[0]) - int(sr * 0.018))
        s1 = min(len(x), int(idx[-1]) + int(sr * 0.028))
        seg = x[s0:s1].copy()
        fn = min(int(sr * 0.008), len(seg) // 4)
        if fn > 2:
            r = np.linspace(0.0, 1.0, fn, dtype=np.float32)
            seg[:fn] *= r
            seg[-fn:] *= r[::-1]
        return seg

    def clause_prosody_offsets(emotion: str, clause_idx: int, total_clauses: int, clause_text: str) -> tuple[int, int, float]:
        """Returns (rate_delta_pct, pitch_delta_hz, clause_gain) for human emotional phrasing."""
        is_question = "?" in clause_text or "ទេ" in clause_text[-4:] or "ឬ" in clause_text
        is_exclaim = "!" in clause_text
        is_trailing = clause_text.endswith("...")

        r_d, p_d, g_d = 0, 0, 1.0
        if emotion == "joyful":
            r_d = 3 if clause_idx == 0 else 1
            p_d = 3 if is_exclaim else (2 if clause_idx == 0 else 1)
            g_d = 1.04 if clause_idx == 0 else 1.00
        elif emotion in ("tearful", "broken"):
            r_d = -3 if clause_idx == 0 else -7
            p_d = 1 if clause_idx == 0 else -3
            g_d = 0.96 if clause_idx == 0 else 0.86
        elif emotion == "uneasy":
            r_d = -4 if is_trailing else -2
            p_d = 2 if is_question else -2
            g_d = 0.92 if clause_idx == 0 else 0.96
        elif emotion == "panic":
            r_d = 5 if clause_idx == 0 else 3
            p_d = 4 if is_exclaim else 2
            g_d = 1.06 if is_exclaim else 1.02
        elif emotion == "ceremonial":
            r_d = 2 if clause_idx == 0 else -3
            p_d = 2 if clause_idx == 0 else -1
            g_d = 1.04 if clause_idx == 0 else 0.98
        elif emotion == "sacred":
            r_d = -4 if clause_idx == 0 else -2
            p_d = -1 if clause_idx > 0 else 0
            g_d = 1.00
        else:  # tender / maternal / intimate
            r_d = 0 if clause_idx == 0 else -3
            p_d = 2 if is_question else (1 if clause_idx == 0 else -2)
            g_d = 1.00 if clause_idx == 0 else 0.94
        return r_d, p_d, g_d

    def apply_human_space_and_mastering(samples: np.ndarray, sr: int, space: str, emotion: str, gain: float) -> np.ndarray:
        x = samples.astype(np.float32)
        if x.ndim > 1:
            x = x.mean(axis=1)

        sos_hp = signal.butter(2, 72.0 / (sr * 0.5), btype="highpass", output="sos")
        x = signal.sosfilt(sos_hp, x)

        # Gentle emotional micro-tremor on broken/tearful voices so sorrow feels genuinely human
        if emotion in ("broken", "tearful"):
            t = np.arange(len(x), dtype=np.float32) / sr
            trem = 1.0 + (0.045 if emotion == "broken" else 0.022) * np.sin(2.0 * np.pi * 5.6 * t)
            x = x * trem

        if space == "nokia_phone":
            sos_bp = signal.butter(3, [340.0 / (sr * 0.5), 3350.0 / (sr * 0.5)], btype="bandpass", output="sos")
            x = signal.sosfilt(sos_bp, x)
            x = np.tanh(x * 1.45) * 0.78
        else:
            # Subtle warm chest body (210 Hz) + natural de-harshing above 10.8 kHz (removes digital TTS sheen!)
            b_warm, a_warm = signal.iirpeak(215.0 / (sr * 0.5), Q=1.1)
            x = x + 0.14 * signal.lfilter(b_warm, a_warm, x)
            sos_lp = signal.butter(2, 11200.0 / (sr * 0.5), btype="lowpass", output="sos")
            x = signal.sosfilt(sos_lp, x)
            # Soft analog harmonic warmth
            x = np.tanh(x * 1.18) / 1.12

            # Realistic early acoustic reflections matching each Cambodian scene environment!
            taps: list[tuple[float, float]] = []
            if space == "timber_room":
                taps = [(0.014, 0.065), (0.029, 0.038)]
            elif space == "timber_hall":
                taps = [(0.019, 0.085), (0.041, 0.050), (0.072, 0.025)]
            elif space == "sacred_hall":
                taps = [(0.024, 0.105), (0.053, 0.068), (0.095, 0.038)]
            elif space == "courtyard":
                taps = [(0.034, 0.065), (0.078, 0.032)]
            elif space in ("forest", "forest_sob"):
                taps = [(0.066, 0.125), (0.142, 0.062), (0.235, 0.028)]

            if taps:
                max_d = int(sr * max(d for d, _ in taps))
                padded = np.pad(x, (0, max_d))
                # Low-pass reflections slightly like real wood/foliage absorption
                sos_ref = signal.butter(1, 3800.0 / (sr * 0.5), btype="lowpass", output="sos")
                ref_sig = signal.sosfilt(sos_ref, x).astype(np.float32)
                for delay_s, mix in taps:
                    di = int(sr * delay_s)
                    padded[di : di + len(ref_sig)] += ref_sig * mix
                x = padded

        # Final clean pad + click-free fade + target loudness
        x = np.pad(x, (int(sr * 0.035), int(sr * 0.055)))
        fade_n = min(int(sr * 0.014), len(x) // 4)
        if fade_n > 4:
            ramp = np.linspace(0.0, 1.0, fade_n, dtype=np.float32)
            x[:fade_n] *= ramp
            x[-fade_n:] *= ramp[::-1]

        peak = float(np.max(np.abs(x))) if len(x) else 0.0
        if peak > 1e-5:
            target_peak = min(0.93, 0.80 * gain)
            x = x * (target_peak / peak)
        return np.clip(x, -0.98, 0.98).astype(np.float32)

    print(f"[KhmerVoices] Synthesizing {len(selected)} humanized emotional 48 kHz Khmer voice clips...")
    for idx, entry in enumerate(selected, start=1):
        vid = entry["id"]
        out_wav = VOICES_OUT_DIR / f"{vid}.wav"
        role_key = infer_default_role(entry)
        prof = ROLE_PROFILES[role_key]

        # 1. Respect HumanOverrides/<id>.wav if user supplied a real voice recording / external voice app clip!
        human_override = HUMAN_OVERRIDES_DIR / f"{vid}.wav"
        if human_override.exists():
            data, in_sr = sf.read(str(human_override), dtype="float32")
            if data.ndim > 1:
                data = data.mean(axis=1)
            if in_sr != target_sr:
                from math import gcd
                g = gcd(target_sr, in_sr)
                data = signal.resample_poly(data, target_sr // g, in_sr // g).astype(np.float32)
            sf.write(str(out_wav), data, target_sr, subtype="PCM_16")
            dur = round(len(data) / float(target_sr), 3)
            print(f"  [{idx:02d}/{len(selected):02d}] [HUMAN] {out_wav.name} ({dur:.2f}s, from HumanOverrides)")
            manifest_summary.append({"id": vid, "duration_sec": dur, "role": role_key, "speaker": entry.get("speaker"), "source": "human_override"})
            continue

        if out_wav.exists() and not overwrite:
            info = sf.info(str(out_wav))
            dur = round(float(info.duration), 3)
            print(f"  [{idx:02d}/{len(selected):02d}] [SKIP]  {out_wav.name} ({dur:.2f}s, {role_key})")
            manifest_summary.append({"id": vid, "duration_sec": dur, "role": role_key, "speaker": entry.get("speaker")})
            continue

        # 2. Split into emotional breath clauses & synthesize each clause with dynamic human inflection!
        clauses = split_emotional_clauses(entry["text"])
        assembled_parts: list[np.ndarray] = []

        # Compensate pitch for resampling formant shift: shifting formants by `f` also shifts F0 by `f` (~1200*log2(f) cents ≈ Hz)
        formant = float(prof["formant"])
        f0_comp_hz = int(round((1.0 - formant) * 145.0))

        # Subtle initial human breath on emotional/urgent/long lines
        if prof["emotion"] in ("panic", "breathless", "tearful", "broken", "uneasy") or len(clauses) > 1:
            assembled_parts.append(synthesize_natural_breath(target_sr, prof["emotion"], seed_val=idx * 97 + 13))
            assembled_parts.append(np.zeros(int(target_sr * 0.025), dtype=np.float32))

        for c_i, (c_text, pause_s) in enumerate(clauses):
            r_delta, p_delta, c_gain = clause_prosody_offsets(prof["emotion"], c_i, len(clauses), c_text)
            rate_val = int(prof["base_rate"]) + r_delta
            pitch_val = int(prof["base_pitch"]) + f0_comp_hz + p_delta
            rate_str = f"{rate_val:+d}%"
            pitch_str = f"{pitch_val:+d}Hz"

            mp3_chunks = bytearray()
            for attempt in range(4):
                try:
                    mp3_chunks.clear()
                    r_use = rate_str if attempt < 2 else "+0%"
                    p_use = pitch_str if attempt < 2 else "+0Hz"
                    comm = edge_tts.Communicate(text=c_text, voice=prof["voice"], rate=r_use, pitch=p_use)
                    async for chunk in comm.stream():
                        if chunk["type"] == "audio":
                            mp3_chunks.extend(chunk["data"])
                    if len(mp3_chunks) > 128:
                        break
                except Exception:
                    await asyncio.sleep(0.55 * (attempt + 1))
            await asyncio.sleep(0.08)

            if len(mp3_chunks) <= 128:
                raise RuntimeError(f"TTS returned empty audio for {vid}: {c_text}")

            decoded = miniaudio.decode(bytes(mp3_chunks), output_format=miniaudio.SampleFormat.FLOAT32, nchannels=1, sample_rate=target_sr)
            raw_clause = np.frombuffer(decoded.samples, dtype=np.float32).copy()
            trimmed = trim_clause_edges(raw_clause, target_sr) * c_gain
            assembled_parts.append(trimmed)

            if pause_s > 0.01 and c_i < len(clauses) - 1:
                if pause_s >= 0.18 and prof["emotion"] in ("tearful", "broken", "panic", "uneasy", "tender", "maternal"):
                    assembled_parts.append(np.zeros(int(target_sr * (pause_s * 0.35)), dtype=np.float32))
                    assembled_parts.append(synthesize_natural_breath(target_sr, prof["emotion"], seed_val=idx * 131 + c_i))
                    assembled_parts.append(np.zeros(int(target_sr * (pause_s * 0.25)), dtype=np.float32))
                else:
                    assembled_parts.append(np.zeros(int(target_sr * pause_s), dtype=np.float32))

        combined = np.concatenate(assembled_parts) if assembled_parts else np.zeros(int(target_sr * 0.5), dtype=np.float32)
        sculpted = shift_vocal_tract_formants(combined, target_sr, formant)
        mastered = apply_human_space_and_mastering(sculpted, target_sr, prof["space"], prof["emotion"], float(prof["gain"]))

        sf.write(str(out_wav), mastered, target_sr, subtype="PCM_16")
        dur = round(len(mastered) / float(target_sr), 3)
        print(f"  [{idx:02d}/{len(selected):02d}] [OK]    {out_wav.name} ({dur:.2f}s, {role_key}, clauses={len(clauses)}, formant={formant:.3f})")
        manifest_summary.append({"id": vid, "duration_sec": dur, "role": role_key, "speaker": entry.get("speaker")})

    summary_path = VOICES_OUT_DIR / "voice_durations.json"
    summary_path.write_text(json.dumps(manifest_summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[KhmerVoices] Done! Saved {len(manifest_summary)} humanized 48 kHz clips + {summary_path.name} into {VOICES_OUT_DIR}")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate THAT NIGHT humanized Khmer voices (HumanOverrides + VoxCPM2 + Emotional Formant Neural).")
    parser.add_argument("--scene", default="all", help="all, MorningCeremony, AfternoonCeremony, WakeUp, PhoneCall, LivingRoom, DressingTable, BridalRoom, NightParty, ForestHorror, or Cinematic")
    parser.add_argument("--engine", default="auto", choices=["auto", "neural", "voxcpm2"], help="Synthesis backend")
    parser.add_argument("--model", default="ravuthz/VoxCPM2-khmer", help="VoxCPM2 HuggingFace model id")
    parser.add_argument("--device", default="auto", choices=["auto", "cpu", "cuda"])
    parser.add_argument("--overwrite", action="store_true", help="Regenerate existing TTS WAV files (HumanOverrides are always preserved)")
    parser.add_argument("--dry-run", action="store_true", help="Validate manifest and environment without synthesizing")
    parser.add_argument("--internal-neural-batch", default=None, help=argparse.SUPPRESS)
    args = parser.parse_args()

    if args.internal_neural_batch:
        batch_items = json.loads(Path(args.internal_neural_batch).read_text(encoding="utf-8"))
        return asyncio.run(synthesize_neural_batch(batch_items, args.overwrite))

    if not MANIFEST_PATH.exists():
        print(f"[ERROR] Missing manifest: {MANIFEST_PATH}", file=sys.stderr)
        return 1

    entries = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    if args.scene.lower() == "all":
        selected = entries
    elif args.scene.lower() == "cinematic":
        selected = [
            e for e in entries
            if e.get("scene") in ("MorningCeremony", "AfternoonCeremony", "DressingTable", "BridalRoom", "NightParty", "ForestHorror")
        ]
    else:
        wanted = {s.strip().lower() for s in args.scene.split(",")}
        selected = [e for e in entries if str(e.get("scene", "")).lower() in wanted]

    if not selected:
        print(f"[ERROR] No dialogue entries matched --scene {args.scene}", file=sys.stderr)
        return 1

    py_exe = find_venv_python()
    has_voxcpm_runtime_installed = has_voxcpm_runtime(py_exe)
    has_voxcpm_cuda = detect_voxcpm_cuda(py_exe) if has_voxcpm_runtime_installed else False
    chosen_engine = args.engine
    if chosen_engine == "auto":
        chosen_engine = "voxcpm2" if has_voxcpm_cuda else "neural"

    print(f"Manifest entries selected : {len(selected)} / {len(entries)} (scene={args.scene})")
    print(f"Selected Khmer TTS Engine : {chosen_engine} (VoxCPM2 repo: {'OK' if VOXCPM_SCRIPT.exists() else 'MISSING'})")
    print(f"Python 3.11 TTS venv      : {py_exe if py_exe else 'NOT FOUND'}")
    print(f"Output directory          : {VOICES_OUT_DIR}")

    if chosen_engine == "voxcpm2" and not has_voxcpm_runtime_installed:
        print("[ERROR] Expressive VoxCPM2 is not installed in the selected Python environment.", file=sys.stderr)
        return 1

    if args.dry_run:
        existing = sum(1 for e in selected if (VOICES_OUT_DIR / f"{e['id']}.wav").exists())
        print(f"Existing WAVs already built: {existing} / {len(selected)}")
        print("[DRY RUN OK] Khmer voice manifest and synthesis pipeline verified.")
        return 0

    if not py_exe:
        print(f"[ERROR] Python venv not found at %USERPROFILE%\\voxcpm2-khmer\\.venv", file=sys.stderr)
        return 1

    VOICES_OUT_DIR.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(MANIFEST_PATH, VOICES_OUT_DIR / "khmer_dialogue.json")

    if chosen_engine == "neural":
        return run_neural_engine_in_venv(py_exe, selected, args.overwrite)

    # VoxCPM2 batch execution path
    if not VOXCPM_SCRIPT.exists():
        print(f"[ERROR] Missing VoxCPM2 script: {VOXCPM_SCRIPT}", file=sys.stderr)
        return 1

    device = "cuda" if (args.device == "auto" and has_voxcpm_cuda) else ("cpu" if args.device == "auto" else args.device)
    batch_items = [
        {
            "id": e["id"],
            "text": e["text"],
            "style": e.get("style", "Warm, natural Cambodian speaker"),
            "cfg_value": float(e.get("cfg_value", 2.1)),
            "inference_timesteps": int(e.get("inference_timesteps", 10)),
        }
        for e in selected
    ]
    with tempfile.NamedTemporaryFile("w", suffix=".json", encoding="utf-8", delete=False) as tf:
        json.dump(batch_items, tf, ensure_ascii=False, indent=2)
        batch_json_path = Path(tf.name)
    try:
        cmd = [str(py_exe), str(VOXCPM_SCRIPT), "--batch-json", str(batch_json_path), "--output-dir", str(VOICES_OUT_DIR), "--model", args.model, "--device", device]
        if device == "cpu":
            cmd.append("--no-optimize")
        if args.overwrite:
            cmd.append("--overwrite")
        return subprocess.call(cmd)
    finally:
        batch_json_path.unlink(missing_ok=True)


if __name__ == "__main__":
    raise SystemExit(main())
