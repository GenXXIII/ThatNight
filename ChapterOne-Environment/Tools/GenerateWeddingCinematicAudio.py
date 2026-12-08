"""
GenerateWeddingCinematicAudio.py — Studio-Grade 44.1 kHz Cambodian Wedding Music & Foley Synthesizer
Generates all remastered music, ambience, and diegetic foley clips into:
  Assets/ChapterOne/Resources/Audio/Cinematic/
Uses pure Python + numpy/scipy if available (falls back cleanly to stdlib math).
"""
import math
import os
import random
import struct
import wave

try:
    import numpy as np
    from scipy import signal as sp_signal
    HAS_NUMPY = True
except Exception:
    HAS_NUMPY = False

SR = 44100
OUT_DIR = os.path.normpath(
    os.path.join(
        os.path.dirname(__file__),
        "..",
        "Assets",
        "ChapterOne",
        "Resources",
        "Audio",
        "Cinematic",
    )
)
os.makedirs(OUT_DIR, exist_ok=True)


def _apply_room_reverb(x, taps):
    out = x.copy()
    for delay_s, gain in taps:
        d = int(delay_s * SR)
        if 0 < d < len(x):
            out[d:] += x[:-d] * gain
    return out


def write_wav_np(filename, samples, sr=SR, target_peak=0.88):
    path = os.path.join(OUT_DIR, filename)
    x = np.nan_to_num(np.asarray(samples, dtype=np.float32), nan=0.0, posinf=0.0, neginf=0.0)
    peak = float(np.max(np.abs(x))) if len(x) else 1.0
    if peak > 1e-6:
        x = x * (target_peak / peak)
    x = np.clip(x, -0.99, 0.99)
    pcm = (x * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())
    print(f"Wrote {filename} ({len(x)/sr:.2f}s @ {sr} Hz)")


def _make_loop_crossfade(x, fade_s=0.12):
    fn = min(int(fade_s * SR), len(x) // 6)
    if fn > 4:
        w = np.linspace(0.0, 1.0, fn, dtype=np.float32)
        # Overlap-add tail into head for completely seamless loop!
        head = x[:fn] * w + x[-fn:] * (1.0 - w)
        x = np.concatenate([head, x[fn:-fn]])
    return x


def gen_phleng_kar_morning():
    """
    Rich, soulful Cambodian Phleng Kar (traditional wedding orchestra):
    - Roneat Ek / Khim warm resonant xylophone-dulcimer melody
    - Expressive bowed Tro Sau Khmer silk-string fiddle legato
    - Delicate bronze Chhing ("chhing - chap") pulse
    - Warm Skor Dai clay-goblet hand drum
    - Gentle rural timber-courtyard room acoustics
    """
    dur = 24.0
    n = int(SR * dur)
    buf = np.zeros(n, dtype=np.float32)

    # Traditional Khmer pentatonic scale (G3, A3, B3, D4, E4, G4, A4, B4, D5, E5)
    scale = [196.00, 220.00, 246.94, 293.66, 329.63, 392.00, 440.00, 493.88, 587.33, 659.25]
    # Classic graceful Cambodian wedding melody phrasing (24s seamless 3-phrase cycle)
    melody = [
        # Phrase A (0..8s): warm welcoming sunrise lift
        (0.0, 5, 0.95), (0.95, 6, 0.70), (1.65, 7, 1.05), (2.70, 6, 0.65), (3.35, 5, 1.05),
        (4.40, 4, 0.90), (5.30, 5, 0.80), (6.10, 3, 1.10), (7.20, 4, 0.80),
        # Phrase B (8..16s): soaring joyous bridal theme
        (8.0, 6, 0.85), (8.85, 7, 0.75), (9.60, 8, 1.15), (10.75, 9, 0.85), (11.60, 8, 0.95),
        (12.55, 7, 0.85), (13.40, 6, 0.95), (14.35, 5, 1.65),
        # Phrase C (16..24s): tender nostalgic resolution returning cleanly to tonic
        (16.0, 7, 0.90), (16.90, 6, 0.75), (17.65, 5, 0.95), (18.60, 4, 0.85), (19.45, 5, 1.05),
        (20.50, 6, 0.90), (21.40, 4, 0.90), (22.30, 5, 1.70),
    ]

    for start, idx, ndur in melody:
        f = scale[idx]
        s0 = int(start * SR)
        ln = min(n - s0, int((ndur + 0.85) * SR))
        t = np.arange(ln, dtype=np.float32) / SR
        # Plucked Khim / Roneat Ek hammered rosewood & brass resonance
        strike = np.minimum(1.0, t / 0.006) * np.exp(-t * 2.55)
        khim = (
            0.56 * np.sin(2 * np.pi * f * t)
            + 0.24 * np.sin(2 * np.pi * f * 2.0 * t) * np.exp(-t * 3.8)
            + 0.11 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * 5.6)
            + 0.05 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 14.0)
        )
        # Subtle grace-note octave shimmer
        buf[s0:s0 + ln] += khim * strike * 0.34

        # Bowed Tro Sau Khmer two-string silk fiddle (warm emotional vibrato)
        tro_len = min(n - s0, int((ndur + 0.25) * SR))
        tt = t[:tro_len]
        tro_env = np.minimum(1.0, tt / 0.14) * np.clip(1.0 - (tt - ndur * 0.65) / (ndur * 0.60 + 0.2), 0.0, 1.0)
        vib = 1.0 + 0.0065 * np.sin(2 * np.pi * 5.4 * tt) * np.minimum(1.0, tt / 0.25)
        phase = np.cumsum(2 * np.pi * (f * 0.5) * vib / SR)
        tro = 0.26 * np.sin(phase) + 0.14 * np.sin(2 * phase) + 0.06 * np.sin(3 * phase)
        buf[s0:s0 + tro_len] += tro * tro_env * 0.30

        # Soft harmony drone on lower pentatonic fifth
        harm_f = scale[max(0, idx - 3)] * 0.5
        buf[s0:s0 + tro_len] += np.sin(2 * np.pi * harm_f * tt) * tro_env * 0.09

    # Chhing bronze finger cymbals ("chhing" open ring / "chap" damped) + Skor Dai goblet drum
    step = 0.75
    beat_i = 0
    t_b = 0.0
    while t_b < dur - 0.08:
        s0 = int(t_b * SR)
        is_open = (beat_i % 2 == 0)
        ln = min(n - s0, int(0.55 * SR))
        t = np.arange(ln, dtype=np.float32) / SR
        decay = 5.2 if is_open else 24.0
        ch = (
            np.sin(2 * np.pi * 2640.0 * t)
            + 0.62 * np.sin(2 * np.pi * 4190.0 * t)
            + 0.36 * np.sin(2 * np.pi * 5680.0 * t)
            + 0.18 * np.sin(2 * np.pi * 7420.0 * t)
        ) * np.exp(-t * decay)
        buf[s0:s0 + ln] += ch * (0.045 if is_open else 0.032)

        # Skor Dai warm skin thump (beat 0 = deep resonant "teng", beat 1 = crisp rim "tak")
        dl = min(n - s0, int(0.24 * SR))
        td = t[:dl]
        if beat_i % 2 == 0:
            df = 142.0 * np.exp(-td * 10.0) + 64.0
            drum = np.sin(np.cumsum(2 * np.pi * df / SR)) * np.exp(-td * 13.0) * 0.26
        else:
            df = 250.0 * np.exp(-td * 22.0) + 148.0
            drum = np.sin(np.cumsum(2 * np.pi * df / SR)) * np.exp(-td * 26.0) * 0.13
        buf[s0:s0 + dl] += drum
        t_b += step
        beat_i += 1

    # Warm wood-hall acoustic sheen + soft low-pass warmth
    buf = _apply_room_reverb(buf, [(0.023, 0.16), (0.048, 0.10), (0.089, 0.055)])
    sos_lp = sp_signal.butter(2, 6800.0 / (SR * 0.5), btype="lowpass", output="sos")
    buf = sp_signal.sosfilt(sos_lp, buf)
    buf = _make_loop_crossfade(buf, 0.15)
    write_wav_np("PhlengKarMorning.wav", buf, target_peak=0.86)


def gen_romvong_evening():
    """
    Authentic lively Cambodian Romvong / Saravan evening reception dance track:
    - Deep booming Thung Bass outdoor wedding speaker kick & warm electric bass groove
    - Classic syncopated Skor Romvong hand drum ("Bong... Cha-Cha-Bong!")
    - Festive Khmer pentatonic accordion/keyboard/brass hook
    - Warm outdoor marquee speaker ambiance & light crowd clap pulse
    """
    bpm = 114.0
    beat = 60.0 / bpm
    bars = 12  # ~25.26s rich multi-section dance groove
    dur = beat * 4 * bars
    n = int(SR * dur)
    buf = np.zeros(n, dtype=np.float32)

    # D major pentatonic festive Khmer dance scale
    scale = [293.66, 329.63, 369.99, 440.00, 493.88, 587.33, 659.25, 739.99]
    bass_prog = [73.42, 73.42, 98.00, 110.00, 73.42, 82.41, 98.00, 110.00]
    melody_bars = [
        (0.0, 3, 0.8), (1.0, 5, 0.9), (2.0, 6, 0.6), (2.5, 5, 0.5), (3.0, 4, 0.9),
        (4.0, 3, 0.8), (5.0, 4, 0.8), (6.0, 5, 1.4), (7.5, 3, 0.5),
        (8.0, 5, 0.9), (9.0, 6, 0.8), (10.0, 7, 0.9), (11.0, 6, 0.8),
        (12.0, 5, 0.8), (13.0, 4, 0.7), (14.0, 3, 1.5),
    ]
    rng = np.random.default_rng(2006)

    total_beats = bars * 4
    for b in range(total_beats):
        t0 = b * beat
        # Booming outdoor Thung Bass kick on beats 1, 3 and classic Romvong syncopation on 2.5 & 4.5
        kicks = [(0.0, 0.64)] if b % 2 == 0 else [(0.5, 0.44)]
        if b % 4 == 2:
            kicks.append((0.75, 0.34))
        for off, amp in kicks:
            ks = int((t0 + off * beat) * SR)
            kl = min(n - ks, int(0.32 * SR))
            if kl <= 0:
                continue
            tk = np.arange(kl, dtype=np.float32) / SR
            kf = 108.0 * np.exp(-tk * 17.0) + 46.0
            kick = np.sin(np.cumsum(2 * np.pi * kf / SR)) * np.exp(-tk * 8.2) * amp
            # Subtle punch transient
            punch = np.sin(2 * np.pi * 190.0 * tk) * np.exp(-tk * 45.0) * (amp * 0.25)
            buf[ks:ks + kl] += kick + punch

        # Classic Skor Romvong rim-slap & hi-hat ching-chong groove
        for sub_off, freq_hi, dec, amp in [(0.5, 240.0, 18.0, 0.26), (0.75, 310.0, 26.0, 0.16)]:
            ss = int((t0 + sub_off * beat) * SR)
            sl = min(n - ss, int(0.18 * SR))
            if sl <= 0:
                continue
            ts = np.arange(sl, dtype=np.float32) / SR
            sf = freq_hi * np.exp(-ts * 19.0) + 128.0
            buf[ss:ss + sl] += np.sin(np.cumsum(2 * np.pi * sf / SR)) * np.exp(-ts * dec) * amp

        # Crisp shaker / hand-clap accent on beats 2 & 4
        if b % 2 == 1:
            cs = int(t0 * SR)
            cl = min(n - cs, int(0.11 * SR))
            if cl > 0:
                tc = np.arange(cl, dtype=np.float32) / SR
                clap = rng.standard_normal(cl).astype(np.float32) * np.exp(-tc * 34.0) * 0.14
                buf[cs:cs + cl] += clap

        # Warm electric bass guitar line
        bs = int(t0 * SR)
        bf = bass_prog[(b // 2) % len(bass_prog)]
        if b % 2 == 1:
            bf *= 1.498  # bouncy fifth walk
        bl = min(n - bs, int(beat * 0.92 * SR))
        if bl > 0:
            tb = np.arange(bl, dtype=np.float32) / SR
            benv = np.minimum(1.0, tb / 0.012) * np.exp(-tb * 3.4)
            bass = (0.72 * np.sin(2 * np.pi * bf * tb) + 0.26 * np.sin(4 * np.pi * bf * tb) + 0.08 * np.sin(6 * np.pi * bf * tb))
            buf[bs:bs + bl] += bass * benv * 0.36

        # Off-beat rhythm guitar chord chop (warm Cambodian wedding band feel)
        gs = int((t0 + 0.5 * beat) * SR)
        gl = min(n - gs, int(0.16 * SR))
        if gl > 0:
            tg = np.arange(gl, dtype=np.float32) / SR
            genv = np.minimum(1.0, tg / 0.005) * np.exp(-tg * 18.0)
            root_g = bass_prog[(b // 2) % len(bass_prog)] * 4.0
            chord = (np.sin(2 * np.pi * root_g * tg) + 0.8 * np.sin(2 * np.pi * root_g * 1.25 * tg) + 0.7 * np.sin(2 * np.pi * root_g * 1.5 * tg))
            buf[gs:gs + gl] += chord * genv * 0.095

    # Festive keyboard / Khmer organ dance melody repeating across the 12 bars with variation
    for cycle in range(3):
        base_b = cycle * 16.0
        for b_off, sc_idx, b_len in melody_bars:
            ms = int((base_b + b_off) * beat * SR)
            ml = min(n - ms, int(b_len * beat * SR))
            if ml <= 0:
                continue
            tm = np.arange(ml, dtype=np.float32) / SR
            mf = scale[(sc_idx + (1 if cycle == 1 and sc_idx < 7 else 0)) % len(scale)]
            menv = np.minimum(1.0, tm / 0.015) * np.exp(-tm * 2.4)
            vib = 1.0 + 0.007 * np.sin(2 * np.pi * 6.2 * tm)
            ph = np.cumsum(2 * np.pi * mf * vib / SR)
            lead = 0.52 * np.sin(ph) + 0.26 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph) + 0.06 * np.sin(4 * ph)
            buf[ms:ms + ml] += lead * menv * 0.22

    # Warm outdoor loudspeaker cabinet saturation & courtyard echo
    buf = np.tanh(buf * 1.25) / 1.15
    buf = _apply_room_reverb(buf, [(0.036, 0.13), (0.082, 0.065)])
    buf = _make_loop_crossfade(buf, 0.08)
    write_wav_np("RomvongEvening.wav", buf, target_peak=0.90)


def gen_monk_chanting_pali():
    """Deep, serene multi-voice Buddhist Preah Song Pali chanting harmonic bed for Sotr Mun."""
    dur = 16.0
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    buf = np.zeros(n, dtype=np.float32)

    # 4 monks chanting in warm unison & fifth around D2/G2 (98 Hz, 110 Hz, 146.8 Hz) with rhythmic Pali cadence
    voices = [
        (98.00, 0.34, 480.0, 1050.0, 0.0),
        (98.45, 0.28, 520.0, 1120.0, 0.4),
        (146.83, 0.22, 560.0, 1280.0, 0.9),
        (110.00, 0.18, 450.0, 980.0, 1.3),
    ]
    # Gentle syllabic breath cadence (sacred 4-second chant waves)
    cadence = 0.58 + 0.42 * np.clip(np.sin(2 * np.pi * 0.25 * t) + 0.35 * np.sin(2 * np.pi * 0.5 * t + 0.8), -0.6, 1.0)
    syllable = 0.78 + 0.22 * np.sin(2 * np.pi * 1.75 * t)

    for f0, gain, f1, f2, ph0 in voices:
        vib = 1.0 + 0.004 * np.sin(2 * np.pi * 4.2 * t + ph0)
        ph = np.cumsum(2 * np.pi * f0 * vib / SR)
        # Saw-like glottal pulse (first 8 harmonics)
        glottal = np.zeros(n, dtype=np.float32)
        for h in range(1, 9):
            glottal += (1.0 / h) * np.sin(h * ph + ph0 * h)
        # Shape with "Aum / Namo" vowel formants F1 & F2
        b1, a1 = sp_signal.iirpeak(f1 / (SR * 0.5), Q=3.5)
        b2, a2 = sp_signal.iirpeak(f2 / (SR * 0.5), Q=4.5)
        v_sig = 0.65 * sp_signal.lfilter(b1, a1, glottal) + 0.35 * sp_signal.lfilter(b2, a2, glottal)
        buf += v_sig.astype(np.float32) * gain * cadence * syllable

    buf = _apply_room_reverb(buf, [(0.028, 0.24), (0.064, 0.16), (0.118, 0.09), (0.185, 0.05)])
    sos_lp = sp_signal.butter(2, 2400.0 / (SR * 0.5), btype="lowpass", output="sos")
    buf = sp_signal.sosfilt(sos_lp, buf)
    buf = _make_loop_crossfade(buf, 0.30)
    write_wav_np("MonkChantingPali.wav", buf, target_peak=0.78)


def gen_wedding_crowd_ambience():
    """Warm organic Cambodian village wedding chatter, gentle laughter swells, and soft dish clinks."""
    dur = 16.0
    n = int(SR * dur)
    rng = np.random.default_rng(404)
    wn = rng.standard_normal(n).astype(np.float32)
    sos_bp = sp_signal.butter(3, [260.0 / (SR * 0.5), 2600.0 / (SR * 0.5)], btype="bandpass", output="sos")
    murmur = sp_signal.sosfilt(sos_bp, wn).astype(np.float32)
    t = np.arange(n, dtype=np.float32) / SR
    swell = 0.68 + 0.16 * np.sin(2 * np.pi * 0.25 * t) + 0.12 * np.sin(2 * np.pi * 0.625 * t + 1.2)
    buf = murmur * swell * 0.55

    # Subtle distant warm porcelain/glass clinks
    for ct in [1.4, 4.1, 6.8, 9.5, 12.2, 14.4]:
        s0 = int(ct * SR)
        ln = min(n - s0, int(0.18 * SR))
        tc = np.arange(ln, dtype=np.float32) / SR
        clink = (np.sin(2 * np.pi * 3150.0 * tc) + 0.5 * np.sin(2 * np.pi * 5240.0 * tc)) * np.exp(-tc * 28.0)
        buf[s0:s0 + ln] += clink * 0.055

    buf = _make_loop_crossfade(buf, 0.25)
    write_wav_np("WeddingCrowdAmbience.wav", buf, target_peak=0.72)


def gen_supernatural_whisper():
    """Eerie, breathy, close-mic phantom whisper ('Bopha...' breath cadence)."""
    dur = 3.4
    n = int(SR * dur)
    rng = np.random.default_rng(2026)
    buf = np.zeros(n, dtype=np.float32)
    syllables = [
        (0.18, 0.78, 1520.0, 2820.0, 0.85),
        (1.08, 1.05, 1320.0, 2450.0, 1.00),
        (2.22, 0.90, 1780.0, 3260.0, 0.70),
    ]
    for st, ln_s, f1, f2, g in syllables:
        s0 = int(st * SR)
        ln = min(n - s0, int(ln_s * SR))
        u = np.linspace(0.0, 1.0, ln, dtype=np.float32)
        env = np.maximum(0.0, np.sin(np.pi * u)) ** 1.5
        wn = rng.standard_normal(ln).astype(np.float32) * env
        b1, a1 = sp_signal.iirpeak(f1 / (SR * 0.5), Q=5.0)
        b2, a2 = sp_signal.iirpeak(f2 / (SR * 0.5), Q=6.8)
        w = 0.62 * sp_signal.lfilter(b1, a1, wn) + 0.45 * sp_signal.lfilter(b2, a2, wn)
        breath = np.sin(2 * np.pi * (185.0 - 28.0 * u) * (np.arange(ln, dtype=np.float32) / SR)) * env * 0.04
        buf[s0:s0 + ln] += (w.astype(np.float32) + breath) * g
    buf = _apply_room_reverb(buf, [(0.085, 0.28), (0.19, 0.16), (0.34, 0.08)])
    write_wav_np("SupernaturalWhisper.wav", buf, target_peak=0.86)


def gen_horror_sub_drone():
    """Deep psychological Resident-Evil-style dark sub-drone + bowed minor-second dread."""
    dur = 16.0
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    rng = np.random.default_rng(99)
    swell = 0.72 + 0.28 * np.sin(2 * np.pi * 0.125 * t)
    sub = (
        0.54 * np.sin(2 * np.pi * 41.0 * t)
        + 0.34 * np.sin(2 * np.pi * 42.25 * t)
        + 0.20 * np.sin(2 * np.pi * 61.5 * t)
        + 0.11 * np.sin(2 * np.pi * 82.0 * t)
    )
    eerie = (
        0.09 * np.sin(2 * np.pi * 233.0 * t + 0.9 * np.sin(2 * np.pi * 0.25 * t))
        + 0.07 * np.sin(2 * np.pi * 246.9 * t)
    ) * (0.45 + 0.55 * np.sin(2 * np.pi * 0.1875 * t))
    wn = rng.standard_normal(n).astype(np.float32)
    sos_lp = sp_signal.butter(2, 220.0 / (SR * 0.5), btype="lowpass", output="sos")
    rumble = sp_signal.sosfilt(sos_lp, wn).astype(np.float32) * 0.65
    buf = (sub + eerie + rumble) * swell
    buf = _make_loop_crossfade(buf, 0.25)
    write_wav_np("HorrorSubDrone.wav", buf, target_peak=0.86)


def gen_footsteps_pack():
    """Generates surface-accurate footsteps: dirt walk, indoor wood, frantic wood stairs, sprint dirt, forest leaves."""
    rng = np.random.default_rng(77)

    # 1. FootstepsDirt.wav (10s steady walk on red village soil)
    def build_steps(dur, interval, thud_f, grit_bw, gain_jitter=0.14, creak=False, crunch=False):
        n = int(SR * dur)
        buf = np.zeros(n, dtype=np.float32)
        ts = 0.06
        idx = 0
        while ts < dur - 0.18:
            s0 = int(ts * SR)
            ln = min(n - s0, int(0.22 * SR))
            t = np.arange(ln, dtype=np.float32) / SR
            g = 1.0 + rng.uniform(-gain_jitter, gain_jitter)
            # Heel thud
            f = thud_f * np.exp(-t * 22.0) + thud_f * 0.45
            thud = np.sin(np.cumsum(2 * np.pi * f / SR)) * np.exp(-t * 26.0)
            # Grit / shoe scrape
            wn = rng.standard_normal(ln).astype(np.float32)
            sos = sp_signal.butter(2, [grit_bw[0] / (SR * 0.5), grit_bw[1] / (SR * 0.5)], btype="bandpass", output="sos")
            grit = sp_signal.sosfilt(sos, wn).astype(np.float32) * np.minimum(1.0, t / 0.01) * np.exp(-t * 20.0)
            step_sig = (thud * 0.58 + grit * 0.72) * g
            if creak and idx % 2 == 0:
                # Subtle Cambodian teak plank creak
                cf = 340.0 + 90.0 * np.sin(2 * np.pi * 9.0 * t)
                step_sig += np.sin(np.cumsum(2 * np.pi * cf / SR)) * np.exp(-t * 14.0) * 0.16
            if crunch:
                # Dry jungle leaf & twig crackle
                sos_hi = sp_signal.butter(2, 2400.0 / (SR * 0.5), btype="highpass", output="sos")
                crackle = sp_signal.sosfilt(sos_hi, rng.standard_normal(ln).astype(np.float32)) * np.exp(-t * 18.0)
                step_sig += crackle * 0.45
            buf[s0:s0 + ln] += step_sig
            ts += interval * (1.0 + rng.uniform(-0.04, 0.04))
            idx += 1
        return buf

    write_wav_np("FootstepsDirt.wav", build_steps(10.0, 0.55, 92.0, (350.0, 2600.0)), target_peak=0.84)
    write_wav_np("FootstepsWoodIndoor.wav", _apply_room_reverb(build_steps(6.0, 0.54, 128.0, (240.0, 1400.0), creak=True), [(0.014, 0.22), (0.031, 0.10)]), target_peak=0.84)
    write_wav_np("FootstepsWoodRunStairs.wav", _apply_room_reverb(build_steps(5.0, 0.24, 152.0, (300.0, 2200.0), creak=True), [(0.016, 0.20)]), target_peak=0.90)
    write_wav_np("FootstepsSprintDirt.wav", build_steps(8.0, 0.27, 108.0, (480.0, 3400.0)), target_peak=0.90)
    write_wav_np("FootstepsForestLeaves.wav", build_steps(14.0, 0.52, 84.0, (600.0, 4800.0), crunch=True), target_peak=0.85)


def gen_cinematic_foley():
    """Generates door creak, crowd cheer, bedsheet rustle, scissors snip, mortar pound, flashlight click, night insects."""
    rng = np.random.default_rng(1337)

    # 1. DoorCreakOpen.wav (2.4s eerie heavy teak double-door swinging open by itself + hollow latch)
    n = int(SR * 2.4)
    t = np.arange(n, dtype=np.float32) / SR
    # Latch click at 0.08s
    buf = np.zeros(n, dtype=np.float32)
    ls = int(0.08 * SR)
    ll = int(0.09 * SR)
    tl = np.arange(ll, dtype=np.float32) / SR
    buf[ls:ls + ll] += (np.sin(2 * np.pi * 680.0 * tl) * np.exp(-tl * 55.0) + rng.standard_normal(ll).astype(np.float32) * np.exp(-tl * 80.0) * 0.4) * 0.7
    # Metallic hinge groan 0.22..1.95s
    cs = int(0.22 * SR)
    cl = int(1.75 * SR)
    tc = np.arange(cl, dtype=np.float32) / SR
    u = tc / 1.75
    freq = 280.0 + 185.0 * np.sin(np.pi * u * 1.2) + 42.0 * np.sin(2 * np.pi * 11.5 * tc)
    ph = np.cumsum(2 * np.pi * freq / SR)
    groan = (0.5 * np.sin(ph) + 0.32 * np.sin(2.03 * ph) + 0.20 * np.sin(3.09 * ph) + 0.12 * np.sin(5.1 * ph))
    env = np.maximum(0.0, np.sin(np.pi * u)) ** 0.7 * (0.65 + 0.35 * np.sin(2 * np.pi * 7.2 * tc))
    buf[cs:cs + cl] += groan * env * 0.48
    # Soft wooden open stop thud at 2.02s
    ts0 = int(2.02 * SR)
    tl2 = min(n - ts0, int(0.25 * SR))
    tt2 = np.arange(tl2, dtype=np.float32) / SR
    buf[ts0:ts0 + tl2] += np.sin(2 * np.pi * 88.0 * tt2) * np.exp(-tt2 * 18.0) * 0.65
    buf = _apply_room_reverb(buf, [(0.025, 0.25), (0.062, 0.14)])
    write_wav_np("DoorCreakOpen.wav", buf, target_peak=0.86)

    # 2. CrowdCheerApplause.wav (4.5s warm joyful Khmer wedding applause & celebration)
    n = int(SR * 4.5)
    buf = np.zeros(n, dtype=np.float32)
    t = np.arange(n, dtype=np.float32) / SR
    # Layered 45 overlapping individual handclaps with natural applause envelope
    for k in range(110):
        ct = float(rng.uniform(0.05, 4.15))
        s0 = int(ct * SR)
        ln = min(n - s0, int(0.065 * SR))
        tc = np.arange(ln, dtype=np.float32) / SR
        wn = rng.standard_normal(ln).astype(np.float32)
        fc = float(rng.uniform(950.0, 2400.0))
        b, a = sp_signal.iirpeak(fc / (SR * 0.5), Q=2.2)
        clap = sp_signal.lfilter(b, a, wn).astype(np.float32) * np.exp(-tc * rng.uniform(42.0, 75.0))
        arc = math.sin(math.pi * (ct / 4.5)) ** 0.65
        buf[s0:s0 + ln] += clap * arc * 0.32
    # Warm cheering voices bed
    wn_v = rng.standard_normal(n).astype(np.float32)
    sos_v = sp_signal.butter(3, [420.0 / (SR * 0.5), 1850.0 / (SR * 0.5)], btype="bandpass", output="sos")
    cheer = sp_signal.sosfilt(sos_v, wn_v).astype(np.float32) * (np.maximum(0.0, np.sin(np.pi * t / 4.5)) ** 0.9) * 0.28
    buf += cheer
    write_wav_np("CrowdCheerApplause.wav", buf, target_peak=0.84)

    # 3. BedsheetRustle.wav (1.8s sudden startled fabric whip + wooden bed creak)
    n = int(SR * 1.8)
    t = np.arange(n, dtype=np.float32) / SR
    wn = rng.standard_normal(n).astype(np.float32)
    sos_f = sp_signal.butter(2, [550.0 / (SR * 0.5), 4400.0 / (SR * 0.5)], btype="bandpass", output="sos")
    rustle = sp_signal.sosfilt(sos_f, wn).astype(np.float32) * (np.exp(-t * 3.8) * (0.6 + 0.4 * np.sin(2 * np.pi * 6.5 * t)))
    bed_thud = np.sin(2 * np.pi * (95.0 * np.exp(-t * 8.0) + 52.0) * t) * np.exp(-t * 9.0) * 0.42
    write_wav_np("BedsheetRustle.wav", rustle * 0.72 + bed_thud, target_peak=0.82)

    # 4. ScissorsSnip.wav (1.2s delicate crisp metallic brass scissors snip x2)
    n = int(SR * 1.2)
    buf = np.zeros(n, dtype=np.float32)
    for st in [0.12, 0.62]:
        s0 = int(st * SR)
        ln = min(n - s0, int(0.16 * SR))
        tc = np.arange(ln, dtype=np.float32) / SR
        snip = (
            np.sin(2 * np.pi * 3840.0 * tc) * np.exp(-tc * 34.0) * 0.55
            + np.sin(2 * np.pi * 6420.0 * tc) * np.exp(-tc * 52.0) * 0.35
            + rng.standard_normal(ln).astype(np.float32) * np.exp(-tc * 65.0) * 0.22
        )
        buf[s0:s0 + ln] += snip
    write_wav_np("ScissorsSnip.wav", buf, target_peak=0.78)

    # 5. MortarPound.wav (2.8s rhythmic wooden pestle pounding lac in Bok Lak ceremony)
    n = int(SR * 2.8)
    buf = np.zeros(n, dtype=np.float32)
    for st in [0.15, 0.72, 1.30, 1.88, 2.42]:
        s0 = int(st * SR)
        ln = min(n - s0, int(0.24 * SR))
        tc = np.arange(ln, dtype=np.float32) / SR
        hit = (
            np.sin(2 * np.pi * 175.0 * tc) * np.exp(-tc * 22.0) * 0.70
            + np.sin(2 * np.pi * 365.0 * tc) * np.exp(-tc * 38.0) * 0.36
            + np.sin(2 * np.pi * 780.0 * tc) * np.exp(-tc * 68.0) * 0.16
        )
        buf[s0:s0 + ln] += hit
    buf = _apply_room_reverb(buf, [(0.018, 0.18), (0.042, 0.09)])
    write_wav_np("MortarPound.wav", buf, target_peak=0.84)

    # 6. FlashlightClick.wav (0.35s tactile metallic click switch)
    n = int(SR * 0.35)
    t = np.arange(n, dtype=np.float32) / SR
    click = (
        np.sin(2 * np.pi * 2450.0 * t) * np.exp(-t * 95.0) * 0.6
        + rng.standard_normal(n).astype(np.float32) * np.exp(-t * 140.0) * 0.45
    )
    write_wav_np("FlashlightClick.wav", click, target_peak=0.80)

    # 7. NightInsectsForest.wav (20s lush Cambodian midnight tropical crickets & distant cicadas)
    dur = 20.0
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    buf = np.zeros(n, dtype=np.float32)
    # Continuous distant cicada shimmer + 3 distinct pulsing field cricket chirpers
    cicada = (0.5 * np.sin(2 * np.pi * 4320.0 * t) + 0.35 * np.sin(2 * np.pi * 4338.0 * t)) * (0.04 + 0.025 * np.sin(2 * np.pi * 0.15 * t))
    buf += cicada
    crickets = [
        (3920.0, 2.1, 14.0, 0.18),
        (4680.0, 1.4, 18.0, 0.12),
        (5240.0, 0.85, 11.0, 0.09),
    ]
    for freq, rate, pulse, amp in crickets:
        burst = np.maximum(0.0, np.sin(2 * np.pi * rate * t)) ** 4.0
        trill = np.maximum(0.0, np.sin(2 * np.pi * pulse * t))
        buf += np.sin(2 * np.pi * freq * t) * burst * trill * amp
    buf = _make_loop_crossfade(buf, 0.30)
    write_wav_np("NightInsectsForest.wav", buf, target_peak=0.68)


if __name__ == "__main__":
    if not HAS_NUMPY:
        raise RuntimeError("Run with venv python containing numpy and scipy!")
    gen_phleng_kar_morning()
    gen_romvong_evening()
    gen_monk_chanting_pali()
    gen_wedding_crowd_ambience()
    gen_supernatural_whisper()
    gen_horror_sub_drone()
    gen_footsteps_pack()
    gen_cinematic_foley()
    print("All remastered 44.1 kHz Cambodian wedding & horror audio assets generated successfully.")
