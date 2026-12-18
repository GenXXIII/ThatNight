"""
GenerateChapterTwoAudio.py
Synthesizes crisp 44.1 kHz cinematic soundscapes, foley, car audio, and moody investigation underscore
for THAT NIGHT — Chapter 2 Opening Cinematic into Assets/ChapterTwo/Resources/ChapterTwo/Audio/Cinematic/.
"""
from __future__ import annotations

import math
import sys
import wave
from pathlib import Path
import numpy as np

PROJECT_DIR = Path(__file__).resolve().parents[2]
OUT_DIR = PROJECT_DIR / "Assets" / "ChapterTwo" / "Resources" / "ChapterTwo" / "Audio" / "Cinematic"
SR = 44100


def save_wav(name: str, x: np.ndarray, peak: float = 0.82) -> None:
    x = x.astype(np.float32)
    m = float(np.max(np.abs(x))) + 1e-7
    x = np.clip(x * (peak / m), -0.98, 0.98)
    pcm = np.round(x * 32767.0).astype("<i2")
    with wave.open(str(OUT_DIR / name), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    print(f"  [OK] {name} ({len(x) / SR:.2f}s)")


def bp(x: np.ndarray, lo: float, hi: float, order: int = 2) -> np.ndarray:
    spec = np.fft.rfft(x.astype(np.float64))
    freqs = np.fft.rfftfreq(len(x), d=1.0 / SR)
    lo_resp = 1.0 / np.sqrt(1.0 + (lo / np.maximum(freqs, 1e-6)) ** (2 * order))
    hi_resp = 1.0 / np.sqrt(1.0 + (freqs / hi) ** (2 * order))
    mask = lo_resp * hi_resp
    mask[0] = 0.0
    return np.fft.irfft(spec * mask, n=len(x)).astype(np.float32)


def lp(x: np.ndarray, hi: float, order: int = 2) -> np.ndarray:
    spec = np.fft.rfft(x.astype(np.float64))
    freqs = np.fft.rfftfreq(len(x), d=1.0 / SR)
    mask = 1.0 / np.sqrt(1.0 + (freqs / hi) ** (2 * order))
    return np.fft.irfft(spec * mask, n=len(x)).astype(np.float32)


def loop_crossfade(x: np.ndarray, fade_sec: float = 0.8) -> np.ndarray:
    n = int(SR * fade_sec)
    if len(x) <= n * 2:
        return x
    body = x[:-n].copy()
    tail = x[-n:]
    w = np.linspace(0.0, 1.0, n, dtype=np.float32)
    body[:n] = body[:n] * w + tail * (1.0 - w)
    return body


def gen_office_ambience() -> None:
    rng = np.random.default_rng(101)
    dur = 12.0
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    # Soft office AC air vent + fluorescent 50Hz/100Hz hum
    wn = rng.standard_normal(n).astype(np.float32)
    ac = bp(wn, 90, 950, 2) * 0.45 + lp(wn, 220, 2) * 0.35
    hum = 0.04 * np.sin(2 * math.pi * 100 * t) + 0.02 * np.sin(2 * math.pi * 150 * t)
    # Distant faint office keyboard clicks
    clicks = np.zeros(n, dtype=np.float32)
    for _ in range(75):
        pos = int(rng.integers(2000, n - 2000))
        cl = rng.standard_normal(420).astype(np.float32) * np.exp(-np.linspace(0, 10, 420))
        clicks[pos : pos + 420] += bp(cl, 1600, 4800) * float(rng.uniform(0.08, 0.22))
    save_wav("OfficeAmbienceLoop.wav", loop_crossfade(ac + hum + clicks), peak=0.45)


def gen_keyboard_typing_save() -> None:
    rng = np.random.default_rng(102)
    dur = 4.2
    n = int(SR * dur)
    y = np.zeros(n, dtype=np.float32)
    # Natural burst of 2006 tactile keyboard typing
    t_cur = 0.15
    while t_cur < 3.1:
        pos = int(t_cur * SR)
        seg = rng.standard_normal(560).astype(np.float32) * np.exp(-np.linspace(0, 14, 560))
        key = bp(seg, 1400, 5200, 2) + bp(seg, 350, 900, 2) * 0.55
        if pos + 560 < n:
            y[pos : pos + 560] += key * float(rng.uniform(0.55, 1.0))
        t_cur += float(rng.uniform(0.085, 0.19))
    # Final Enter key + mouse click + soft save chime
    p_ent = int(3.35 * SR)
    ent = rng.standard_normal(800).astype(np.float32) * np.exp(-np.linspace(0, 12, 800))
    y[p_ent : p_ent + 800] += bp(ent, 600, 3800) * 1.4
    p_chime = int(3.60 * SR)
    tc = np.arange(int(SR * 0.5), dtype=np.float32) / SR
    chime = (np.sin(2 * math.pi * 880 * tc) * np.exp(-tc * 9.0) + 0.6 * np.sin(2 * math.pi * 1318 * tc) * np.exp(-tc * 8.0)) * 0.25
    y[p_chime : p_chime + len(chime)] += chime
    save_wav("KeyboardTypingSave.wav", y, peak=0.72)


def gen_office_footsteps() -> None:
    rng = np.random.default_rng(103)
    dur = 4.8
    n = int(SR * dur)
    y = np.zeros(n, dtype=np.float32)
    for k in range(8):
        pos = int((0.20 + k * 0.56) * SR)
        seg = rng.standard_normal(2600).astype(np.float32) * np.exp(-np.linspace(0, 13, 2600))
        heel = bp(seg, 180, 1400, 2) * 0.85 + bp(seg, 1800, 4200, 2) * 0.35
        if pos + 2600 < n:
            y[pos : pos + 2600] += heel * (0.85 if k % 2 == 0 else 1.0)
    save_wav("OfficeFootstepsTile.wav", loop_crossfade(y, 0.4), peak=0.65)


def gen_phone_dial_and_hangup() -> None:
    rng = np.random.default_rng(109)
    # DTMF quick keypad dial (0.10..0.85s) + 1 GSM ringback (1.18..2.28s) + subtle pickup click (2.42s)
    dur = 2.75
    n = int(SR * dur)
    y = np.zeros(n, dtype=np.float32)
    dtmf = [(697, 1209), (770, 1336), (852, 1477), (697, 1336), (770, 1209)]
    for i, (f1, f2) in enumerate(dtmf):
        p = int((0.10 + i * 0.15) * SR)
        m = int(0.085 * SR)
        tt = np.arange(m, dtype=np.float32) / SR
        tone = (np.sin(2 * math.pi * f1 * tt) + np.sin(2 * math.pi * f2 * tt)) * 0.22
        y[p : p + m] += tone * np.hanning(m)
    # Single GSM ringback pulse
    p_r = int(1.18 * SR)
    m_r = int(1.10 * SR)
    tr = np.arange(m_r, dtype=np.float32) / SR
    ring = (np.sin(2 * math.pi * 425 * tr) * 0.30) * np.hanning(m_r)
    y[p_r : p_r + m_r] += ring
    # Subtle line-connect pickup click & faint receiver brush at 2.42s
    p_c = int(2.42 * SR)
    m_c = int(0.14 * SR)
    tc = np.arange(m_c, dtype=np.float32) / SR
    click = bp(rng.standard_normal(m_c).astype(np.float32), 700, 3200, 2) * np.exp(-tc * 34.0) * 0.42
    y[p_c : p_c + m_c] += click
    save_wav("PhoneDialAndConnect.wav", y, peak=0.62)

    # Hangup double descending Nokia beep
    nh = int(SR * 0.55)
    yh = np.zeros(nh, dtype=np.float32)
    for i, f in enumerate([660.0, 440.0]):
        p = int((0.05 + i * 0.16) * SR)
        m = int(0.11 * SR)
        tt = np.arange(m, dtype=np.float32) / SR
        yh[p : p + m] += np.sin(2 * math.pi * f * tt) * np.hanning(m) * 0.5
    save_wav("PhoneHangupBeep.wav", yh, peak=0.58)


def gen_door_and_packing() -> None:
    rng = np.random.default_rng(104)
    # Door knock (2 crisp wooden knocks + latch click)
    n = int(SR * 1.8)
    y = np.zeros(n, dtype=np.float32)
    for t0 in (0.18, 0.44):
        p = int(t0 * SR)
        tk = np.arange(3200, dtype=np.float32) / SR
        knock = (np.sin(2 * math.pi * 195 * tk) * np.exp(-tk * 42) + 0.5 * np.sin(2 * math.pi * 410 * tk) * np.exp(-tk * 65))
        y[p : p + 3200] += knock
    # Latch click
    pl = int(1.05 * SR)
    latch = rng.standard_normal(1400).astype(np.float32) * np.exp(-np.linspace(0, 12, 1400))
    y[pl : pl + 1400] += bp(latch, 1100, 4800) * 0.65
    save_wav("OfficeDoorKnockOpen.wav", y, peak=0.72)

    # Packing papers & bag rustle
    npk = int(SR * 2.8)
    wn = rng.standard_normal(npk).astype(np.float32)
    tp = np.arange(npk, dtype=np.float32) / SR
    env = (np.exp(-((tp - 0.5) ** 2) / 0.08) + 0.85 * np.exp(-((tp - 1.45) ** 2) / 0.12) + 0.9 * np.exp(-((tp - 2.2) ** 2) / 0.09))
    rustle = bp(wn, 750, 5200, 2) * env.astype(np.float32)
    save_wav("DeskPackingFoley.wav", rustle, peak=0.65)


def gen_car_audio() -> None:
    rng = np.random.default_rng(105)
    # 1. Car unlock chirp + door open + heavy door close
    n = int(SR * 3.0)
    y = np.zeros(n, dtype=np.float32)
    for t0 in (0.15, 0.34):
        p = int(t0 * SR)
        m = int(0.075 * SR)
        tt = np.arange(m, dtype=np.float32) / SR
        y[p : p + m] += np.sin(2 * math.pi * 2480 * tt) * np.hanning(m) * 0.45
    # Heavy sedan door slam at t=1.95s
    ps = int(1.95 * SR)
    ts = np.arange(9000, dtype=np.float32) / SR
    thud = np.sin(2 * math.pi * 78 * ts * np.exp(-ts * 4)) * np.exp(-ts * 18) * 1.1
    clack = bp(rng.standard_normal(9000).astype(np.float32) * np.exp(-ts * 32), 400, 2600) * 0.55
    y[ps : ps + 9000] += thud + clack
    save_wav("CarUnlockAndDoor.wav", y, peak=0.84)

    # 2. Car Engine Start & Warm Idle
    ne = int(SR * 3.8)
    te = np.arange(ne, dtype=np.float32) / SR
    # Starter crank 0.2..1.05s -> roar 1.05..1.6s -> smooth idle 1.6..3.8s
    freq = np.where(te < 1.05, 24.0 + 6.0 * np.sin(2 * math.pi * 6.5 * te),
           np.where(te < 1.65, 92.0 - 40.0 * ((te - 1.05) / 0.60), 46.0))
    phase = np.cumsum(2 * math.pi * freq / SR)
    eng = (0.55 * np.sin(phase) + 0.35 * np.sin(2 * phase) + 0.22 * np.sin(3 * phase) + 0.14 * np.sin(4 * phase))
    eng_env = np.clip((te - 0.15) / 0.18, 0.0, 1.0) * (1.0 - 0.35 * np.clip((te - 1.45) / 0.5, 0.0, 1.0))
    rumble = lp(rng.standard_normal(ne).astype(np.float32), 260, 2) * 0.35
    save_wav("CarEngineStartIdle.wav", lp(eng * eng_env + rumble * eng_env, 950, 2), peak=0.78)

    # 3. Highway / Countryside Driving Cruise Loop (10s)
    nd = int(SR * 10.0)
    td = np.arange(nd, dtype=np.float32) / SR
    ph = 2 * math.pi * (68.0 * td + 2.0 * np.sin(2 * math.pi * 0.2 * td))
    motor = (0.45 * np.sin(ph) + 0.30 * np.sin(2 * ph) + 0.18 * np.sin(3 * ph)) * 0.45
    wn = rng.standard_normal(nd).astype(np.float32)
    tires = bp(wn, 120, 720, 2) * 0.65 + bp(wn, 700, 2400, 2) * 0.22
    wind = bp(wn, 260, 1100, 2) * (0.28 + 0.12 * np.sin(2 * math.pi * 0.3 * td))
    save_wav("CarDrivingHighwayLoop.wav", loop_crossfade(motor + tires + wind, 0.9), peak=0.68)

    # 4. Rural Red Dirt Road Slowing Down & Stopping + Engine Off
    ns = int(SR * 5.2)
    ts2 = np.arange(ns, dtype=np.float32) / SR
    decel = np.clip(1.0 - ts2 / 3.8, 0.0, 1.0) ** 1.25
    ph2 = np.cumsum(2 * math.pi * (28.0 + 46.0 * decel) / SR)
    eng2 = (0.5 * np.sin(ph2) + 0.3 * np.sin(2 * ph2)) * np.where(ts2 < 4.35, 0.55, np.exp(-(ts2 - 4.35) * 9.0) * 0.55)
    gravel = bp(rng.standard_normal(ns).astype(np.float32), 380, 3400, 2) * (decel * 0.72)
    # Soft brake stop sigh around 3.2..3.9s
    brk = np.sin(2 * math.pi * 1680 * ts2) * np.exp(-((ts2 - 3.45) ** 2) / 0.045) * 0.06
    save_wav("CarDirtRoadAndStop.wav", eng2 + gravel + brk, peak=0.76)
    gen_car_door_exit()


def gen_car_door_exit() -> None:
    rng = np.random.default_rng(110)
    # Interior sedan exit: mechanical handle latch click -> door swing + cool night air -> solid door close
    nx = int(SR * 1.45)
    yx = np.zeros(nx, dtype=np.float32)
    # Interior chrome handle pull & mechanical unlatch (0.04..0.15s)
    p1 = int(0.04 * SR)
    m1 = int(0.11 * SR)
    t1 = np.arange(m1, dtype=np.float32) / SR
    latch1 = bp(rng.standard_normal(m1).astype(np.float32), 1100, 4600, 2) * np.exp(-t1 * 48.0) * 0.72
    latch2 = bp(rng.standard_normal(m1).astype(np.float32), 320, 1200, 2) * np.exp(-np.maximum(0.0, t1 - 0.035) * 38.0) * (t1 >= 0.035) * 0.58
    yx[p1 : p1 + m1] += latch1 + latch2
    # Subtle hinge push & air swell as door swings open (0.18..0.62s)
    p2 = int(0.18 * SR)
    m2 = int(0.44 * SR)
    t2 = np.arange(m2, dtype=np.float32) / SR
    swing_env = np.sin(np.clip(t2 / 0.44, 0.0, 1.0) * math.pi)
    air = bp(rng.standard_normal(m2).astype(np.float32), 180, 1400, 2) * swing_env * 0.24
    hinge = np.sin(2 * math.pi * (460.0 - 90.0 * t2) * t2) * swing_env * 0.04
    yx[p2 : p2 + m2] += air + hinge
    # Heavy sedan door close thud at 0.88s (lands as player steps onto dirt road)
    p3 = int(0.88 * SR)
    m3 = int(0.24 * SR)
    t3 = np.arange(m3, dtype=np.float32) / SR
    thud3 = np.sin(2 * math.pi * 76 * t3 * np.exp(-t3 * 4.2)) * np.exp(-t3 * 19.0) * 1.05
    clack3 = bp(rng.standard_normal(m3).astype(np.float32) * np.exp(-t3 * 36.0), 420, 2600, 2) * 0.52
    yx[p3 : p3 + m3] += thud3 + clack3
    save_wav("CarDoorExit.wav", yx, peak=0.82)


def gen_eerie_arrival_and_score() -> None:
    rng = np.random.default_rng(106)
    # 1. Eerie Deserted Wedding House Wind & Silence (12s loop)
    nw = int(SR * 12.0)
    tw = np.arange(nw, dtype=np.float32) / SR
    wn = rng.standard_normal(nw).astype(np.float32)
    gust = 0.55 + 0.45 * np.sin(2 * math.pi * 0.16 * tw) * np.cos(2 * math.pi * 0.09 * tw + 0.7)
    wind = (bp(wn, 140, 680, 2) * 0.65 + bp(wn, 700, 2200, 2) * 0.25) * gust.astype(np.float32)
    # Faint lonely distant wooden bamboo creak
    creak = np.sin(2 * math.pi * 310 * tw) * np.exp(-((tw - 6.2) ** 2) / 0.06) * 0.05
    save_wav("WeddingArrivalEerieWind.wav", loop_crossfade(wind + creak, 1.0), peak=0.52)

    # 2. Subtle Ominous Dread Sub-Drone (12s loop)
    sub = (0.52 * np.sin(2 * math.pi * 46.25 * tw) + 0.34 * np.sin(2 * math.pi * 69.3 * tw)
           + 0.18 * np.sin(2 * math.pi * 92.5 * tw) * (0.6 + 0.4 * np.sin(2 * math.pi * 0.25 * tw)))
    air = bp(wn, 180, 520, 2) * 0.18
    save_wav("ChapterTwoDreadDrone.wav", loop_crossfade(sub + air, 1.0), peak=0.55)

    # 3. Moody Cambodian Investigation Underscore (18s loop — warm dark D-minor acoustic chords + lonely pulse)
    nm = int(SR * 18.0)
    tm = np.arange(nm, dtype=np.float32) / SR
    # D minor -> Bb major7 -> G minor -> A sus4 emotional cinematic progression (4.5s each)
    chords = [
        (146.83, 220.00, 261.63, 349.23),  # Dm7
        (116.54, 220.00, 293.66, 349.23),  # Bbmaj7
        (98.00,  196.00, 233.08, 293.66),  # Gm
        (110.00, 164.81, 220.00, 293.66),  # Asus4
    ]
    pad = np.zeros(nm, dtype=np.float32)
    mel = np.zeros(nm, dtype=np.float32)
    for ci, freqs in enumerate(chords):
        i0 = int(ci * 4.5 * SR)
        i1 = int((ci + 1) * 4.5 * SR)
        tc = np.arange(i1 - i0, dtype=np.float32) / SR
        env = np.sin(np.clip(tc / 4.5, 0, 1) * math.pi) ** 0.55
        seg = np.zeros_like(tc)
        for fi, f in enumerate(freqs):
            seg += (0.30 / (fi * 0.35 + 1.0)) * np.sin(2 * math.pi * f * tc + 0.004 * np.sin(2 * math.pi * 4.2 * tc))
            seg += (0.10 / (fi + 1.0)) * np.sin(2 * math.pi * f * 2.0 * tc)
        pad[i0:i1] += seg * env
        # Sparse contemplative piano-like bell notes on beats
        for beat, nf in [(0.3, freqs[2] * 2.0), (2.2, freqs[3] * 2.0), (3.4, freqs[1] * 2.0)]:
            p = i0 + int(beat * SR)
            m = min(int(2.2 * SR), nm - p)
            if m > 100:
                tb = np.arange(m, dtype=np.float32) / SR
                note = (np.sin(2 * math.pi * nf * tb) + 0.25 * np.sin(2 * math.pi * nf * 2 * tb)) * np.exp(-tb * 2.1) * (1.0 - np.exp(-tb * 80.0))
                mel[p : p + m] += note * 0.24
    score = lp(pad * 0.65 + mel * 0.72, 3400, 2)
    save_wav("ChapterTwoMysteryScore.wav", loop_crossfade(score, 1.2), peak=0.60)


def main() -> int:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    only = set(sys.argv[1:])
    print("[ChapterTwoAudio] Synthesizing Chapter 2 44.1 kHz cinematic soundscapes & SFX...")
    if not only or "office" in only:
        gen_office_ambience()
        gen_keyboard_typing_save()
        gen_office_footsteps()
    if not only or "phone" in only:
        gen_phone_dial_and_hangup()
    if not only or "door" in only:
        gen_door_and_packing()
    if not only or "car" in only:
        gen_car_audio()
    elif "car_exit" in only:
        gen_car_door_exit()
    if not only or "score" in only:
        gen_eerie_arrival_and_score()
    print(f"[ChapterTwoAudio] Done! Clips saved to {OUT_DIR}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
