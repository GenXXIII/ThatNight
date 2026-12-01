"""Deterministic procedural horror & crying audio for Chapter 1 Forest Nightmare."""
import math
import random
import struct
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[1] / "Assets/ChapterOne/Audio"
OUT.mkdir(parents=True, exist_ok=True)
RATE = 22050
CRY_RATE = 44100


def write_wav(name: str, samples, sample_rate: int = RATE) -> None:
    path = OUT / name
    arr = np.asarray(samples, dtype=np.float64)
    arr = np.clip(arr, -1.0, 1.0)
    pcm = (arr * 32767.0).astype("<i2")
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, sample_rate, len(pcm), "NONE", "not compressed"))
        stream.writeframes(pcm.tobytes())
    print(f"Generated {path} ({len(pcm) / sample_rate:.2f}s @ {sample_rate} Hz)")


def biquad_bandpass(samples: list[float], freq: float, q: float) -> list[float]:
    w0 = 2.0 * math.pi * freq / RATE
    alpha = math.sin(w0) / (2.0 * q)
    b0 = alpha
    b2 = -alpha
    a0 = 1.0 + alpha
    a1 = -2.0 * math.cos(w0)
    a2 = 1.0 - alpha
    x1 = x2 = y1 = y2 = 0.0
    out = [0.0] * len(samples)
    for i, x0 in enumerate(samples):
        y0 = (b0 * x0 + b2 * x2 - a1 * y1 - a2 * y2) / a0
        out[i] = y0
        x2, x1 = x1, x0
        y2, y1 = y1, y0
    return out


def add_forest_reverb(samples: list[float], wet: float = 0.35) -> list[float]:
    taps = [(int(0.095 * RATE), 0.45), (int(0.19 * RATE), 0.30), (int(0.33 * RATE), 0.18), (int(0.51 * RATE), 0.10)]
    out = list(samples)
    for delay, gain in taps:
        for i in range(delay, len(samples)):
            out[i] += samples[i - delay] * gain * wet
    return out


def _onepole_lowpass(x: np.ndarray, cutoff: float, sr: int) -> np.ndarray:
    a = math.exp(-2.0 * math.pi * cutoff / sr)
    b = 1.0 - a
    out = np.empty_like(x)
    y = 0.0
    for i in range(len(x)):
        y = b * x[i] + a * y
        out[i] = y
    return out


def _dynamic_formant(x: np.ndarray, freqs: np.ndarray, q: float, sr: int, block: int = 256) -> np.ndarray:
    """Time-varying resonant biquad bandpass updated smoothly every `block` samples."""
    n = len(x)
    out = np.empty(n, dtype=np.float64)
    x1 = x2 = y1 = y2 = 0.0
    for start in range(0, n, block):
        end = min(n, start + block)
        f = float(np.clip(freqs[(start + end) // 2], 80.0, sr * 0.44))
        w0 = 2.0 * math.pi * f / sr
        alpha = math.sin(w0) / (2.0 * q)
        b0 = alpha
        b2 = -alpha
        a0 = 1.0 + alpha
        a1 = -2.0 * math.cos(w0)
        a2 = 1.0 - alpha
        inv_a0 = 1.0 / a0
        b0 *= inv_a0
        b2 *= inv_a0
        a1 *= inv_a0
        a2 *= inv_a0
        for i in range(start, end):
            x0 = x[i]
            y0 = b0 * x0 + b2 * x2 - a1 * y1 - a2 * y2
            out[i] = y0
            x2, x1 = x1, x0
            y2, y1 = y1, y0
    return out


def _diffused_forest_reverb(x: np.ndarray, sr: int, wet: float = 0.34) -> np.ndarray:
    """Dark, misty open-forest early reflections + damped diffuse tail (non-metallic)."""
    n = len(x)
    # Prime-spaced early reflections (trees / damp clearing)
    early_taps = [
        (0.031, 0.32), (0.053, -0.26), (0.089, 0.24),
        (0.137, -0.19), (0.211, 0.16), (0.293, -0.13),
        (0.389, 0.10), (0.503, -0.07), (0.641, 0.05),
    ]
    ref = np.zeros(n, dtype=np.float64)
    for delay_s, gain in early_taps:
        d = int(delay_s * sr)
        if d < n:
            ref[d:] += x[:-d] * gain
    # Warm low-pass on reverb so distant forest reflections feel dark and eerie
    ref = _onepole_lowpass(ref, 1950.0, sr)
    # Second diffused pass for smooth misty tail
    tail = np.zeros(n, dtype=np.float64)
    for delay_s, gain in [(0.113, 0.42), (0.179, -0.34), (0.269, 0.24)]:
        d = int(delay_s * sr)
        if d < n:
            tail[d:] += ref[:-d] * gain
    tail = _onepole_lowpass(tail, 1350.0, sr)
    return x * (1.0 - wet * 0.25) + (ref * 0.65 + tail * 0.45) * wet


def _onepole_highpass(x: np.ndarray, cutoff: float, sr: int) -> np.ndarray:
    a = math.exp(-2.0 * math.pi * cutoff / sr)
    out = np.empty_like(x)
    y = 0.0
    prev_x = float(x[0]) if len(x) else 0.0
    for i in range(len(x)):
        xi = float(x[i])
        y = a * (y + xi - prev_x)
        prev_x = xi
        out[i] = y
    return out


def _read_mono_wav(path: Path) -> tuple[np.ndarray, int]:
    with wave.open(str(path), "rb") as w:
        sr = w.getframerate()
        ch = w.getnchannels()
        frames = w.readframes(w.getnframes())
    raw = np.frombuffer(frames, dtype="<i2").astype(np.float64) / 32768.0
    if ch > 1:
        raw = raw.reshape(-1, ch).mean(axis=1)
    return raw, sr


def _resample_speed(x: np.ndarray, speed: float) -> np.ndarray:
    """Smoothly changes playback speed/pitch (e.g. 0.89x lengthens real human crying breaths)."""
    n_out = int(len(x) / speed)
    src_idx = np.linspace(0.0, len(x) - 1.0, n_out, dtype=np.float64)
    return np.interp(src_idx, np.arange(len(x), dtype=np.float64), x)


def _compress_long_silences(x: np.ndarray, sr: int, max_gap_s: float = 1.45, thresh: float = 0.012) -> np.ndarray:
    """Shortens any long silent gaps (> max_gap_s) down to ~1.2s so crying flows continuously
    with natural 1-2 second breathing pauses (no dead air)."""
    win = int(0.05 * sr)
    n_blocks = len(x) // win
    if n_blocks < 4:
        return x
    blocks = x[: n_blocks * win].reshape(n_blocks, win)
    rms = np.sqrt(np.mean(blocks * blocks, axis=1))
    is_silent = rms < thresh

    max_silent_blocks = int(max_gap_s / 0.05)
    keep_chunks = []
    i = 0
    while i < n_blocks:
        if not is_silent[i]:
            j = i
            while j < n_blocks and not is_silent[j]:
                j += 1
            keep_chunks.append(x[i * win : j * win])
            i = j
        else:
            j = i
            while j < n_blocks and is_silent[j]:
                j += 1
            gap_blocks = j - i
            take = min(gap_blocks, max_silent_blocks)
            # Take half from start of gap + half from end of gap with smooth short crossfade
            half = take // 2
            if half > 0 and take < gap_blocks:
                a = x[i * win : (i + half) * win]
                b = x[(j - (take - half)) * win : j * win]
                xf = min(int(0.08 * sr), len(a), len(b))
                if xf > 8:
                    fo = np.cos(np.linspace(0.0, math.pi * 0.5, xf))
                    fi = np.sin(np.linspace(0.0, math.pi * 0.5, xf))
                    joined = np.concatenate([a[:-xf], a[-xf:] * fo + b[:xf] * fi, b[xf:]])
                    keep_chunks.append(joined)
                else:
                    keep_chunks.append(np.concatenate([a, b]))
            else:
                keep_chunks.append(x[i * win : (i + take) * win])
            i = j
    return np.concatenate(keep_chunks) if keep_chunks else x


def generate_woman_crying() -> None:
    """Pure, realistic human woman crying (CC0 Freesound #171946 by RebekahDay),
    cleanly processed into a soft, haunting Khmer-horror night-forest ghost crying loop
    with natural 1-2 second pauses, zero talking, and zero harsh distortion.
    """
    raw_source = Path(__file__).resolve().parent / "AudioSources" / "RebekahDay_171946_raw.wav"
    if not raw_source.exists():
        raise FileNotFoundError(f"Real CC0 source WAV not found at {raw_source}")

    x, sr = _read_mono_wav(raw_source)

    # 1. Clean sub-95Hz mic rumble while preserving 100% pure natural human voice
    x = _onepole_highpass(x, 95.0, sr)

    # 2. Trim leading & trailing silence so crying starts smoothly within ~0.35s
    env_win = int(0.05 * sr)
    active_idx = np.where(np.abs(x) > 0.015)[0]
    if len(active_idx) > 0:
        s0 = max(0, int(active_idx[0]) - int(0.35 * sr))
        s1 = min(len(x), int(active_idx[-1]) + int(0.95 * sr))
        x = x[s0:s1]

    # 3. Ensure pauses between crying phrases stay naturally short (1-2 seconds max)
    x = _compress_long_silences(x, sr, max_gap_s=1.45, thresh=0.012)

    # 4. Subtle mournful 0.94x slowdown: preserves 100% natural human crying voice
    # while lengthening each sorrowful weeping breath slightly for ghostly atmosphere
    slow = _resample_speed(x, speed=0.94)

    # 5. Clean, dark misty night-forest reverb (NO harsh distortion or clipping!)
    wet = _diffused_forest_reverb(slow, sr, wet=0.28)

    # 6. Seamless loop crossfade (1.2s) with comfortable, non-loud mastering peak (0.72)
    xfade = min(int(1.2 * sr), len(wet) // 6)
    body_len = len(wet) - xfade
    fade_out = np.cos(np.linspace(0.0, math.pi * 0.5, xfade))
    fade_in = np.sin(np.linspace(0.0, math.pi * 0.5, xfade))
    looped = wet[:body_len].copy()
    looped[:xfade] = looped[:xfade] * fade_in + wet[body_len : body_len + xfade] * fade_out

    # Soft peak ceiling (0.72) — clean, natural, haunting, and NEVER harsh or loud!
    peak = float(np.max(np.abs(looped))) or 1.0
    looped = looped / peak * 0.72

    write_wav("WomanCrying.wav", looped, sample_rate=sr)


def generate_neck_crack() -> None:
    """Realistic human bone & neck cracking SFX built from verified CC0 recordings
    (Freesound #621977 Multiple Bones Cracking by rydra_wong + #134025 Necksnap_build by danielrutterfilms)."""
    src_dir = Path(__file__).resolve().parent / "AudioSources"
    multi_path = src_dir / "BoneCrack_621977_raw.wav"
    snap_path = src_dir / "NeckSnap_134025_raw.wav"

    a, sr_a = _read_mono_wav(multi_path)
    b, sr_b = _read_mono_wav(snap_path)
    sr = sr_a
    if sr_b != sr:
        b = _resample_speed(b, speed=sr_b / float(sr))

    # Clean low rumble while keeping crisp real dry bone snap transients
    a = _onepole_highpass(a, 70.0, sr)
    b = _onepole_highpass(b, 70.0, sr)

    # Layer continuous multi-vertebra cracking (a) with a sharp wet neck-snap climax (b) at t=0.85s
    offset = int(0.85 * sr)
    total = max(len(a), offset + len(b)) + int(0.45 * sr)
    mix = np.zeros(total, dtype=np.float64)
    mix[: len(a)] += a * 0.92
    mix[offset : offset + len(b)] += b * 0.78

    # Subtle dark night-forest space (keeps bone snaps razor sharp, never washed out)
    wet = _diffused_forest_reverb(mix, sr, wet=0.14)
    # Soft fade-out at end
    fade_n = int(0.25 * sr)
    wet[-fade_n:] *= np.linspace(1.0, 0.0, fade_n)
    peak = float(np.max(np.abs(wet))) or 1.0
    write_wav("NeckCrack.wav", wet / peak * 0.88, sample_rate=sr)


def generate_shock_gasp() -> None:
    """Sharp startled wake-up gasp + pounding panicked heartbeat for waking from dream."""
    rng = random.Random(20060415)
    duration = 3.2
    n = int(RATE * duration)
    breath = [0.0] * n
    thumps = [0.0] * n

    for i in range(n):
        t = i / RATE
        # Sharp terrified inhale gasp (0.04s -> 0.55s) + shaky exhale (0.75s -> 1.5s)
        gasp_env = 0.0
        if 0.04 <= t <= 0.58:
            u = (t - 0.04) / 0.54
            gasp_env = math.sin(u * math.pi) ** 0.7 * 1.0
        elif 0.75 <= t <= 1.65:
            u = (t - 0.75) / 0.90
            gasp_env = math.sin(u * math.pi) * 0.42 * (0.75 + 0.25 * math.sin(2.0 * math.pi * 9.0 * u))
        vocal_catch = math.sin(2.0 * math.pi * 520.0 * t) * 0.14 if 0.08 <= t <= 0.36 else 0.0
        breath[i] = rng.uniform(-1.0, 1.0) * gasp_env + vocal_catch

        # Fast panicked heartbeat (lub-dub at ~135 BPM fading smoothly)
        beat = 0.0
        for b_t, amp in [(0.15, 0.95), (0.31, 0.65), (0.62, 0.85), (0.78, 0.55), (1.12, 0.70), (1.28, 0.45), (1.68, 0.52), (1.84, 0.32), (2.28, 0.35)]:
            if b_t <= t < b_t + 0.16:
                dt = t - b_t
                beat += math.sin(2.0 * math.pi * (62.0 - dt * 150.0) * dt) * math.exp(-dt * 26.0) * amp
        thumps[i] = beat

    gasp_bp = biquad_bandpass(breath, 1180.0, 1.8)
    out = [math.tanh((gasp_bp[i] * 0.95 + thumps[i] * 0.85) * 1.2) for i in range(n)]
    peak = max(abs(x) for x in out) or 1.0
    write_wav("ShockGasp.wav", [x / peak * 0.92 for x in out])


def generate_horror_tension_climb() -> None:
    """Genuinely terrifying, multi-layered Southeast Asian horror tension loop:
    - Low tension (filtered < 260Hz): subtle cold sub-bass tremor + distant ominous dread
    - Mid-to-high tension: dissonant bowed horror string clusters, waterphone metallic shrieks,
      irregular dark heartbeat pressure, and spectral ghostly whispers climbing to maximum terror."""
    sr = CRY_RATE
    duration = 16.0
    n = int(sr * duration)
    t = np.arange(n, dtype=np.float64) / sr
    rng = np.random.default_rng(20060417)

    # 1. Cavernous sub-bass abyss + unsettling irregular slow heartbeat tremor (seamless in 16s)
    sub = (
        0.58 * np.sin(2.0 * np.pi * 36.0 * t)
        + 0.44 * np.sin(2.0 * np.pi * 36.625 * t + 0.6)   # slow beating pressure
        + 0.34 * np.sin(2.0 * np.pi * 54.0 * t + 1.3)
        + 0.22 * np.sin(2.0 * np.pi * 72.0 * t)
    )
    # Dark heartbeat throb every 1.6s (10 beats in 16s -> seamless loop)
    beat_phase = (t * 10.0 / 16.0) % 1.0
    lub = np.exp(-((beat_phase - 0.06) / 0.045) ** 2) * np.sin(2.0 * np.pi * 48.0 * t)
    dub = np.exp(-((beat_phase - 0.22) / 0.055) ** 2) * np.sin(2.0 * np.pi * 41.0 * t) * 0.72
    sub = sub * (0.78 + 0.22 * np.sin(2.0 * np.pi * 0.25 * t)) + (lub + dub) * 0.46

    # 2. Razor-sharp dissonant Asian-horror bowed strings & pitch-bending dissonance
    bend_slow = 0.016 * np.sin(2.0 * np.pi * 0.25 * t) + 0.008 * np.sin(2.0 * np.pi * 0.625 * t)
    bend_fast = 0.012 * np.sin(2.0 * np.pi * 0.50 * t + 1.4) + 0.004 * np.sin(2.0 * np.pi * 4.5 * t)
    string_cluster = [
        (110.0, 0.26, bend_slow),    # low dread cello
        (116.5, 0.24, bend_fast),    # grinding minor-2nd clash
        (155.5, 0.24, bend_slow),    # tritone evil interval
        (220.0, 0.20, bend_fast),    # dark octave bow
        (233.0, 0.19, bend_slow),    # chilling upper minor-2nd rub
        (311.0, 0.16, bend_fast),    # screeching tritone bow
        (466.0, 0.14, bend_slow),    # terrified high violin dissonance (opens at mid/high tension)
        (622.0, 0.12, bend_fast),    # horror climax shriek overtone
        (932.0, 0.085, bend_slow),   # razor metallic horror screech (unleashed at MAX!)
    ]
    strings = np.zeros(n, dtype=np.float64)
    for f, amp, bend in string_cluster:
        ph = 2.0 * np.pi * f * (t + bend)
        # Bowed rosin grit via odd/even harmonic blend
        bow = np.sin(ph) + 0.42 * np.sin(2.0 * ph) + 0.24 * np.sin(3.0 * ph) + 0.12 * np.sin(5.0 * ph)
        strings += bow * amp
    strings *= 0.76 + 0.24 * np.sin(2.0 * np.pi * 0.375 * t + 0.4)

    # 3. Waterphone-style eerie metallic supernatural scrapes/shimmers (classic Asian horror terror!)
    wp_mod = np.sin(2.0 * np.pi * 0.3125 * t) * 0.5 + 0.5
    wp_fm = 18.0 * np.sin(2.0 * np.pi * 0.4375 * t + 0.8)
    waterphone = (
        0.16 * np.sin(2.0 * np.pi * (418.0 * t + 0.03 * wp_fm)) * (0.4 + 0.6 * wp_mod)
        + 0.14 * np.sin(2.0 * np.pi * (689.0 * t - 0.025 * wp_fm)) * (0.3 + 0.7 * (1.0 - wp_mod))
        + 0.10 * np.sin(2.0 * np.pi * (1142.0 * t + 0.04 * wp_fm)) * (wp_mod ** 2)
    )
    waterphone = _onepole_lowpass(waterphone, 2800.0, sr)

    # 4. Ghostly spectral whisper & breath hiss (formant-swept eerie air breathing behind the player)
    raw_noise = rng.standard_normal(n)
    f_sweep = 540.0 + 380.0 * np.sin(2.0 * np.pi * 0.25 * t + 0.9)
    whisper = _dynamic_formant(raw_noise, f_sweep, q=3.8, sr=sr) * 0.95
    hiss = _onepole_lowpass(_onepole_highpass(raw_noise, 1200.0, sr), 3800.0, sr) * 0.26
    breath_env = 0.45 + 0.55 * np.sin(2.0 * np.pi * 0.1875 * t + 1.5)
    spectral = (whisper + hiss) * breath_env * 0.52

    mix = sub * 0.64 + strings * 0.62 + waterphone * 0.42 + spectral * 0.44
    mix = _diffused_forest_reverb(mix, sr, wet=0.34)
    # Warm analog horror saturation for punchy, scary weight without harsh clipping
    mix = np.tanh(mix * 1.32)

    # Seamless 1.6s loop crossfade
    xfade = int(1.6 * sr)
    body_len = n - xfade
    fo = np.cos(np.linspace(0.0, math.pi * 0.5, xfade))
    fi = np.sin(np.linspace(0.0, math.pi * 0.5, xfade))
    looped = mix[:body_len].copy()
    looped[:xfade] = looped[:xfade] * fi + mix[body_len : body_len + xfade] * fo

    peak = float(np.max(np.abs(looped))) or 1.0
    write_wav("HorrorTensionClimb.wav", looped / peak * 0.92, sample_rate=sr)


if __name__ == "__main__":
    generate_woman_crying()
    generate_neck_crack()
    generate_shock_gasp()
    generate_horror_tension_climb()
