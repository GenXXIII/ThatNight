"""
GenerateWeddingCinematicAudio.py
Synthesizes authentic, atmospheric WAV audio assets for the THAT NIGHT Chapter 1
AAA Khmer Wedding Opening Cinematic into Assets/ChapterOne/Resources/Audio/Cinematic/.
Pure Python standard library (zero external dependencies).
"""
import math
import os
import random
import struct
import wave

SR = 22050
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


def write_wav(filename, samples, sr=SR):
    path = os.path.join(OUT_DIR, filename)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.88 / peak if peak > 0.88 else 1.0
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        frames = bytearray()
        for s in samples:
            v = max(-1.0, min(1.0, s * scale))
            frames += struct.pack("<h", int(v * 32767))
        wf.writeframes(frames)
    print(f"Wrote {path} ({len(samples)/sr:.2f}s)")


def gen_phleng_kar_morning():
    """Gentle traditional Khmer pentatonic Phleng Kar (Khim plucked dulcimer + soft Tro + Chhing bells)."""
    dur = 16.0
    n = int(SR * dur)
    buf = [0.0] * n
    # Khmer pentatonic scale (C4, D4, E4, G4, A4, C5, D5, E5)
    scale = [261.63, 293.66, 329.63, 392.00, 440.00, 523.25, 587.33, 659.25]
    melody = [
        (0.0, 4, 0.9), (0.9, 5, 0.7), (1.6, 6, 1.0), (2.6, 5, 0.6), (3.2, 4, 1.0),
        (4.2, 3, 0.9), (5.1, 4, 0.8), (5.9, 2, 1.2), (7.1, 3, 0.9),
        (8.0, 5, 0.9), (8.9, 6, 0.8), (9.7, 7, 1.1), (10.8, 6, 0.7), (11.5, 5, 1.0),
        (12.5, 4, 0.8), (13.3, 3, 0.9), (14.2, 4, 1.8),
    ]
    # Plucked Khim hammer dulcimer notes
    for start, idx, ndur in melody:
        f = scale[idx]
        s0 = int(start * SR)
        ln = int(min(dur - start, ndur + 0.6) * SR)
        for i in range(ln):
            t = i / SR
            env = min(1.0, t / 0.008) * math.exp(-t * 2.6)
            val = (
                0.55 * math.sin(2 * math.pi * f * t)
                + 0.25 * math.sin(2 * math.pi * f * 2.0 * t) * math.exp(-t * 3.5)
                + 0.12 * math.sin(2 * math.pi * f * 3.0 * t) * math.exp(-t * 5.0)
            )
            buf[s0 + i] += val * env * 0.36
            # Soft bowed Tro legato accompaniment
            tro_env = min(1.0, t / 0.12) * max(0.0, 1.0 - t / (ndur + 0.15))
            vib = 1.0 + 0.004 * math.sin(2 * math.pi * 5.2 * t)
            tro = 0.20 * math.sin(2 * math.pi * (f * 0.5) * vib * t) + 0.08 * math.sin(2 * math.pi * f * vib * t)
            buf[s0 + i] += tro * tro_env * 0.28

    # Delicate Chhing finger-cymbal ("chhing - chap") pulse every 0.8s + soft Skor hand-drum
    step = 0.8
    t_beat = 0.0
    beat_i = 0
    while t_beat < dur - 0.1:
        s0 = int(t_beat * SR)
        is_open = (beat_i % 2 == 0)
        decay = 5.5 if is_open else 22.0
        ln = int(min(dur - t_beat, 0.5) * SR)
        for i in range(ln):
            t = i / SR
            env = math.exp(-t * decay)
            ch = (
                math.sin(2 * math.pi * 2480.0 * t)
                + 0.6 * math.sin(2 * math.pi * 3920.0 * t)
                + 0.35 * math.sin(2 * math.pi * 5310.0 * t)
            )
            buf[s0 + i] += ch * env * (0.055 if is_open else 0.04)
            # Warm Skor drum thump on beat 0 & 2
            if beat_i % 2 == 0 and t < 0.22:
                df = 148.0 * math.exp(-t * 9.0) + 62.0
                buf[s0 + i] += math.sin(2 * math.pi * df * t) * math.exp(-t * 14.0) * 0.26
        t_beat += step
        beat_i += 1

    # Smooth loop fade
    fade = int(0.08 * SR)
    for i in range(fade):
        w = i / fade
        buf[i] *= w
        buf[-1 - i] *= w
    write_wav("PhlengKarMorning.wav", buf)


def gen_romvong_evening():
    """Lively Cambodian Romvong / Saravan evening reception dance groove with warm wedding bass."""
    bpm = 114.0
    beat = 60.0 / bpm
    bars = 8
    dur = beat * 4 * bars
    n = int(SR * dur)
    buf = [0.0] * n
    scale = [293.66, 329.63, 392.00, 440.00, 493.88, 587.33, 659.25]  # D pentatonic
    bass_notes = [73.42, 73.42, 98.00, 110.00]  # D2, D2, G2, A2
    hook = [2, 3, 5, 4, 3, 2, 3, 5, 6, 5, 3, 2, 1, 2, 3, 2]

    total_beats = bars * 4
    for b in range(total_beats):
        t0 = b * beat
        s0 = int(t0 * SR)
        # Warm booming Cambodian wedding bass speaker kick on 1 & 3, syncopated on 2.5
        for sub_off, amp in [(0.0, 0.55), (0.5 if b % 2 == 1 else -1.0, 0.35)]:
            if sub_off < 0:
                continue
            ks = int((t0 + sub_off * beat) * SR)
            kl = min(n - ks, int(0.28 * SR))
            for i in range(kl):
                t = i / SR
                f = 92.0 * math.exp(-t * 16.0) + 46.0
                buf[ks + i] += math.sin(2 * math.pi * f * t) * math.exp(-t * 9.5) * amp

        # Classic Romvong Skor drum slap on upbeat
        ss = int((t0 + 0.5 * beat) * SR)
        sl = min(n - ss, int(0.16 * SR))
        for i in range(sl):
            t = i / SR
            f = 220.0 * math.exp(-t * 18.0) + 125.0
            buf[ss + i] += math.sin(2 * math.pi * f * t) * math.exp(-t * 18.0) * 0.24

        # Warm electric bass pulse
        bf = bass_notes[(b // 2) % len(bass_notes)]
        bl = min(n - s0, int(beat * 0.9 * SR))
        for i in range(bl):
            t = i / SR
            env = min(1.0, t / 0.01) * math.exp(-t * 3.8)
            buf[s0 + i] += (0.75 * math.sin(2 * math.pi * bf * t) + 0.25 * math.sin(4 * math.pi * bf * t)) * env * 0.34

        # Cheerful Khmer keyboard / flute dance melody
        mf = scale[hook[b % len(hook)]]
        ml = min(n - s0, int(beat * 0.85 * SR))
        for i in range(ml):
            t = i / SR
            env = min(1.0, t / 0.012) * math.exp(-t * 3.2)
            vib = 1.0 + 0.005 * math.sin(2 * math.pi * 6.0 * t)
            m = 0.55 * math.sin(2 * math.pi * mf * vib * t) + 0.22 * math.sin(2 * math.pi * mf * 2.0 * t)
            buf[s0 + i] += m * env * 0.25

    fade = int(0.05 * SR)
    for i in range(fade):
        w = i / fade
        buf[i] *= w
        buf[-1 - i] *= w
    write_wav("RomvongEvening.wav", buf)


def gen_supernatural_whisper():
    """Eerie, breathy, layered supernatural whisper ('Bopha...' phantom breath cadence) — subtle & chilling."""
    random.seed(2026)
    dur = 3.2
    n = int(SR * dur)
    # 3 whispered breath syllables with formant-filtered noise (band-pass biquads)
    syllables = [(0.15, 0.72, 1650.0, 2900.0, 0.85), (1.05, 0.95, 1380.0, 2550.0, 1.00), (2.15, 0.82, 1900.0, 3400.0, 0.65)]
    buf = [0.0] * n
    # Simple 2-pole resonator helper
    def add_formant(start_s, length_s, freq, q, gain):
        s0 = int(start_s * SR)
        ln = min(n - s0, int(length_s * SR))
        w0 = 2.0 * math.pi * freq / SR
        alpha = math.sin(w0) / (2.0 * q)
        b0 = alpha
        a0 = 1.0 + alpha
        a1 = -2.0 * math.cos(w0) / a0
        a2 = (1.0 - alpha) / a0
        b0 /= a0
        y1 = y2 = x1 = x2 = 0.0
        for i in range(ln):
            u = i / max(1, ln - 1)
            env = math.sin(math.pi * u) ** 1.6
            x = random.uniform(-1.0, 1.0) * env
            y = b0 * (x - x2) - a1 * y1 - a2 * y2
            x2, x1 = x1, x
            y2, y1 = y1, y
            # Very faint ghostly breath pitch undertone
            breath = math.sin(2 * math.pi * (195.0 - 25.0 * u) * (i / SR)) * env * 0.035
            buf[s0 + i] += (y * 1.85 + breath) * gain

    for st, ln, f1, f2, g in syllables:
        add_formant(st, ln, f1, 5.5, g * 0.60)
        add_formant(st + 0.04, ln * 0.92, f2, 7.0, g * 0.48)
        # Whispered reverse-echo tail for uncanny depth
        add_formant(st + 0.18, ln * 0.85, f2 * 1.15, 9.0, g * 0.22)

    write_wav("SupernaturalWhisper.wav", buf)


def gen_horror_sub_drone():
    """Deep unsettling atmospheric resonance + cold hollow overtone for supernatural transition & ancient tree."""
    random.seed(99)
    dur = 12.0
    n = int(SR * dur)
    buf = [0.0] * n
    lp = 0.0
    for i in range(n):
        t = i / SR
        swell = 0.72 + 0.28 * math.sin(2 * math.pi * 0.16 * t)
        sub = (
            0.55 * math.sin(2 * math.pi * 43.0 * t)
            + 0.35 * math.sin(2 * math.pi * 44.3 * t)
            + 0.20 * math.sin(2 * math.pi * 64.5 * t)
        )
        eerie_overtone = 0.09 * math.sin(2 * math.pi * 218.0 * t + 1.2 * math.sin(0.5 * t)) * (0.5 + 0.5 * math.sin(0.45 * t))
        lp = lp * 0.96 + random.uniform(-1.0, 1.0) * 0.04
        buf[i] = (sub + eerie_overtone + lp * 0.35) * swell * 0.55

    fade = int(0.15 * SR)
    for i in range(fade):
        w = i / fade
        buf[i] *= w
        buf[-1 - i] *= w
    write_wav("HorrorSubDrone.wav", buf)


def gen_wedding_crowd_ambience():
    """Warm soft wedding crowd murmur bed (no harsh artifacts)."""
    random.seed(404)
    dur = 10.0
    n = int(SR * dur)
    buf = [0.0] * n
    lp1 = lp2 = 0.0
    for i in range(n):
        t = i / SR
        raw = random.uniform(-1.0, 1.0)
        lp1 = lp1 * 0.90 + raw * 0.10
        lp2 = lp2 * 0.96 + lp1 * 0.04
        mod = 0.70 + 0.18 * math.sin(2 * math.pi * 0.37 * t) + 0.12 * math.sin(2 * math.pi * 0.89 * t + 1.3)
        buf[i] = (lp1 - lp2 * 0.75) * mod * 0.65

    fade = int(0.15 * SR)
    for i in range(fade):
        w = i / fade
        buf[i] *= w
        buf[-1 - i] *= w
    write_wav("WeddingCrowdAmbience.wav", buf)


def gen_footsteps_dirt():
    """Rhythmic grounded footsteps on rural Cambodian red earth / forest trail."""
    random.seed(77)
    dur = 4.0
    n = int(SR * dur)
    buf = [0.0] * n
    step_interval = 0.56
    t_s = 0.08
    while t_s < dur - 0.25:
        s0 = int(t_s * SR)
        ln = min(n - s0, int(0.19 * SR))
        lp = 0.0
        for i in range(ln):
            t = i / SR
            env = min(1.0, t / 0.012) * math.exp(-t * 24.0)
            grit = random.uniform(-1.0, 1.0)
            lp = lp * 0.76 + grit * 0.24
            thud = math.sin(2 * math.pi * (88.0 * math.exp(-t * 20.0) + 42.0) * t) * math.exp(-t * 30.0)
            buf[s0 + i] += (lp * 0.65 + thud * 0.55) * env * 0.85
        t_s += step_interval
    write_wav("FootstepsDirt.wav", buf)


if __name__ == "__main__":
    gen_phleng_kar_morning()
    gen_romvong_evening()
    gen_supernatural_whisper()
    gen_horror_sub_drone()
    gen_wedding_crowd_ambience()
    gen_footsteps_dirt()
    print("All wedding cinematic audio assets generated successfully.")
