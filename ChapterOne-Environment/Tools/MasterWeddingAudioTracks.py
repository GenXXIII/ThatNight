"""
MasterWeddingAudioTracks.py — Mastering Pipeline for THAT NIGHT Chapter One Wedding & Horror Audio:
  1. HaeKonKomlosMarch.wav        <- Real traditional Chao Pream Hae Jomnon (https://www.youtube.com/watch?v=fgkAYmFqBVE)
  2. KhmerDiscoEvening.wav        <- Authentic Khmer Wedding Rangkasal "នារីម៉ាកស៊ី" (Neary Maksi, 0.06s..67.8s pure track)
  3. ClayfacePulseLow.wav         <- Optimized focused Clayface brooding rhythmic pulse (F#1 46.25 Hz / C#2 / D4 / A4)
  4. ClayfaceCutOff.wav           <- Crisp tactile Clayface film-shutter + sub-vacuum cut accent for OFF beats
  5. ClayfaceHighTensionRiser.wav <- Harmonically matched Sompeah climax swell (exact key/root of ClayfacePulseLow.wav)
  6. NightHorrorEscalationBed.wav <- Seamless 24s psychological horror loop engineered to climb smoothly LOW -> HIGH
                                     (via filter + volume + pitch escalation) from Friend's scream until Title disappears!
Uses pure Python + numpy + ffmpeg (no scipy dependency required).
"""
import os
import subprocess
import tempfile
import wave
import numpy as np

SR = 44100
ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), ".."))
SRC_DIR = os.path.join(ROOT, "Tools", "AudioSources")
REMAKE_DIR = os.path.join(ROOT, "Assets", "ChapterOne", "Resources", "Audio", "Remake")
os.makedirs(REMAKE_DIR, exist_ok=True)


def load_resampled_stereo_f32(path, start_s=0.0, dur_s=None, target_sr=SR):
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        tmp_wav = tf.name
    try:
        cmd = ["ffmpeg", "-y", "-v", "error", "-ss", f"{start_s:.3f}", "-i", path]
        if dur_s is not None:
            cmd += ["-t", f"{dur_s:.3f}"]
        cmd += ["-ar", str(target_sr), "-ac", "2", "-c:a", "pcm_s16le", tmp_wav]
        subprocess.run(cmd, check=True)
        with wave.open(tmp_wav, "rb") as wf:
            nf = wf.getnframes()
            raw = wf.readframes(nf)
        arr = np.frombuffer(raw, dtype=np.int16).astype(np.float32).reshape(-1, 2) / 32768.0
        return arr
    finally:
        if os.path.exists(tmp_wav):
            os.remove(tmp_wav)


def fft_band_filter(x, sr, low_hz=None, high_hz=None):
    """Smooth cosine-rolled FFT frequency filter (zero phase distortion, pure numpy)."""
    n = len(x)
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1.0 / sr)
    mask = np.ones_like(freqs, dtype=np.float32)
    if low_hz is not None and low_hz > 0:
        w = np.clip((freqs - low_hz * 0.65) / (low_hz * 0.70), 0.0, 1.0)
        mask *= 0.5 - 0.5 * np.cos(np.pi * w)
    if high_hz is not None and high_hz < sr * 0.5:
        w = np.clip((freqs - high_hz * 0.85) / (high_hz * 0.45), 0.0, 1.0)
        mask *= 0.5 + 0.5 * np.cos(np.pi * w)
    return np.fft.irfft(spec * mask, n=n).astype(np.float32)


def loop_crossfade_stereo(arr, fade_s=0.35, sr=SR):
    fn = min(int(fade_s * sr), len(arr) // 6)
    if fn <= 8:
        return arr
    u = np.linspace(0.0, 1.0, fn, dtype=np.float32)[:, None]
    w_in = np.sin(u * np.pi * 0.5)
    w_out = np.cos(u * np.pi * 0.5)
    head = arr[:fn] * w_in + arr[-fn:] * w_out
    return np.concatenate([head, arr[fn:-fn]], axis=0)


def normalize_rms_and_peak(arr, target_rms=0.23, max_peak=0.90):
    rms = float(np.sqrt(np.mean(arr ** 2))) if len(arr) else 1.0
    if rms > 1e-6:
        arr = arr * (target_rms / rms)
    peak = float(np.max(np.abs(arr))) if len(arr) else 1.0
    if peak > max_peak:
        arr = np.tanh(arr * (1.0 / max_peak)) * max_peak
    return np.clip(arr, -0.98, 0.98).astype(np.float32)


def write_wav_stereo(path, arr, sr=SR):
    arr = np.nan_to_num(arr, nan=0.0, posinf=0.0, neginf=0.0)
    arr = np.clip(arr, -0.99, 0.99)
    pcm = (arr * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())
    rms = float(np.sqrt(np.mean(arr ** 2)))
    pk = float(np.max(np.abs(arr)))
    print(f"Wrote {os.path.basename(path):30s} {len(arr)/sr:6.2f}s  {sr}Hz 2ch  rms={rms:.4f} peak={pk:.4f}")


def master_clayface_pulse_low():
    """
    ONE SINGLE SMOOTH CONTINUOUS Clayface Stare Sound (42.0s seamless velvet tension bed):
    - NO choppy beats, NO hard cuts, NO abrupt restarts!
    - Deep velvety F#1 (46.25 Hz) + C#2 (69.30 Hz) + F#2 (92.50 Hz) continuous warm-dark sub-drone
    - Silky, uninterrupted bowed cello & suspended harmonic string veil (D4, F#4, A4 — exact key of Sompeah climax!)
    - Subtle ethereal high glassy shimmer so it glides smoothly alongside the muffled background Hae Jomnon!
    """
    dur = 42.00
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR

    # Ultra-smooth slow oceanic breathing (zero choppy pulse!)
    slow_breath = 0.86 + 0.14 * np.sin(2.0 * np.pi * (t / 7.0))
    deep_swell = 0.88 + 0.12 * np.sin(2.0 * np.pi * (t / 14.0) - 0.8)

    # 1. Deep silky continuous sub-bass drone
    sub = (
        0.54 * np.sin(2.0 * np.pi * 46.25 * t)
        + 0.30 * np.sin(2.0 * np.pi * 69.30 * t)
        + 0.18 * np.sin(2.0 * np.pi * 92.50 * t)
    ) * slow_breath * deep_swell

    # 2. Continuous warm-dark velvet cello sustain (smooth slow detuned stereo chorus, zero chop)
    def smooth_pad(fl, fr, vib_hz, gain):
        vl = 1.0 + 0.0022 * np.sin(2.0 * np.pi * vib_hz * t)
        vr = 1.0 + 0.0022 * np.sin(2.0 * np.pi * (vib_hz + 0.09) * t + 1.3)
        pl = np.cumsum(2.0 * np.pi * fl * vl / SR)
        pr = np.cumsum(2.0 * np.pi * fr * vr / SR)
        sl = (0.62 * np.sin(pl) + 0.24 * np.sin(2.0 * pl) + 0.10 * np.sin(3.0 * pl)) * gain
        sr_ = (0.62 * np.sin(pr) + 0.24 * np.sin(2.0 * pr) + 0.10 * np.sin(3.0 * pr)) * gain
        return sl, sr_

    c1l, c1r = smooth_pad(138.45, 138.75, 0.28, 0.24)
    c2l, c2r = smooth_pad(184.80, 185.20, 0.35, 0.18)
    s1l, s1r = smooth_pad(293.40, 293.90, 0.42, 0.17)
    s2l, s2r = smooth_pad(369.70, 370.30, 0.48, 0.13)
    s3l, s3r = smooth_pad(439.65, 440.35, 0.55, 0.13)

    # 3. Delicate continuous ethereal high-register shimmer (underwater dream focus)
    sh_l = 0.045 * np.sin(2.0 * np.pi * 1479.98 * t + 0.6 * np.sin(2.0 * np.pi * 0.20 * t)) * deep_swell
    sh_r = 0.045 * np.sin(2.0 * np.pi * 1481.20 * t + 0.6 * np.sin(2.0 * np.pi * 0.22 * t + 1.1)) * deep_swell

    rng = np.random.default_rng(70711)
    mist_l = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 280.0, 1450.0) * 0.032 * slow_breath
    mist_r = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 280.0, 1450.0) * 0.032 * slow_breath

    left = fft_band_filter(sub + (c1l + c2l + s1l + s2l + s3l) * deep_swell + sh_l + mist_l, SR, low_hz=28.0, high_hz=4600.0)
    right = fft_band_filter(sub + (c1r + c2r + s1r + s2r + s3r) * deep_swell + sh_r + mist_r, SR, low_hz=28.0, high_hz=4600.0)
    stereo = np.stack([left, right], axis=1)
    stereo = loop_crossfade_stereo(stereo, fade_s=1.20)
    stereo = normalize_rms_and_peak(stereo, target_rms=0.25, max_peak=0.88)
    write_wav_stereo(os.path.join(REMAKE_DIR, "ClayfacePulseLow.wav"), stereo)


def master_clayface_cutoff():
    """
    Crisp, silky Clayface shutter/sub-vacuum cut accent (0.48s) for every LOW -> OFF transition:
    - Focused downward sub-drop (95 Hz -> 34 Hz)
    - Crisp film-shutter mechanical air breath (zero harsh digital pop!)
    """
    dur = 0.48
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    rng = np.random.default_rng(70702)

    # Downward cinema sub-drop
    f_drop = 98.0 * np.exp(-t * 14.0) + 34.0
    sub_drop = np.sin(np.cumsum(2.0 * np.pi * f_drop / SR)) * np.exp(-t * 11.5) * 0.72

    # Crisp tactile film-shutter click + soft airy suck-out
    shutter_l = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 520.0, 4200.0) * np.exp(-t * 28.0) * 0.42
    shutter_r = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 520.0, 4200.0) * np.exp(-t * 28.0) * 0.42

    # Gentle 4ms attack ramp so there is zero speaker click
    att = np.minimum(1.0, t / 0.004)
    tail = np.clip((dur - t) / 0.04, 0.0, 1.0)
    env = att * tail

    stereo = np.stack([(sub_drop + shutter_l) * env, (sub_drop + shutter_r) * env], axis=1)
    stereo = normalize_rms_and_peak(stereo, target_rms=0.14, max_peak=0.86)
    write_wav_stereo(os.path.join(REMAKE_DIR, "ClayfaceCutOff.wav"), stereo)


def master_evening_greeting_soft():
    """
    HAPPY, JOYFUL, WARM Cambodian Evening Guest-Greeting Song (24.0s seamless ~112 BPM stereo loop):
    - Cheerful upbeat Khmer C-major pentatonic melody (C5-D5-E5-G5-A5-C6) on bright sparkling Khim & wooden Roneat Ek!
    - Joyful smiling Tro Sau melodic harmony + warm major-key acoustic guitar/chordal bounce (C - G - Am - F - G - C)
    - Light celebratory Skor hand-drum groove & bright bronze Chhing ('ching-chap') welcoming wedding sparkle!
    """
    bpm = 112.0
    beat = 60.0 / bpm
    num_beats = 44  # 11 bars of 4/4 -> ~23.57s seamless joyful wedding loop!
    dur = num_beats * beat
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    left = np.zeros(n, dtype=np.float32)
    right = np.zeros(n, dtype=np.float32)

    # Bright joyful C-major pentatonic scale: C4, D4, E4, G4, A4, C5, D5, E5, G5, A5, C6
    sc = [261.63, 293.66, 329.63, 392.00, 440.00, 523.25, 587.33, 659.25, 783.99, 880.00, 1046.50]

    # Cheerful, smiling Khmer wedding welcome melody: (beat_pos, scale_idx, dur_beats)
    melody = [
        # Bar 1-2 (C major -> joyful rising greeting!)
        (0.0, 5, 0.5), (0.5, 6, 0.5), (1.0, 7, 1.0), (2.0, 8, 0.5), (2.5, 9, 0.5), (3.0, 8, 1.0),
        (4.0, 7, 0.5), (4.5, 8, 0.5), (5.0, 9, 0.75), (5.75, 8, 0.25), (6.0, 7, 1.0), (7.0, 5, 1.0),
        # Bar 3-4 (G major -> bright celebratory climb!)
        (8.0, 6, 0.5), (8.5, 7, 0.5), (9.0, 8, 1.0), (10.0, 9, 0.5), (10.5, 10, 0.5), (11.0, 9, 1.0),
        (12.0, 8, 0.5), (12.5, 7, 0.5), (13.0, 8, 1.0), (14.0, 6, 1.5), (15.5, 7, 0.5),
        # Bar 5-6 (F / C joyful playful Khim phrase!)
        (16.0, 8, 0.5), (16.5, 9, 0.5), (17.0, 10, 1.0), (18.0, 9, 0.5), (18.5, 8, 0.5), (19.0, 7, 1.0),
        (20.0, 8, 0.5), (20.5, 7, 0.5), (21.0, 6, 0.5), (21.5, 5, 0.5), (22.0, 6, 1.0), (23.0, 7, 1.0),
        # Bar 7-8 (Warm smiling chorus phrase)
        (24.0, 8, 0.75), (24.75, 9, 0.25), (25.0, 8, 0.5), (25.5, 7, 0.5), (26.0, 5, 0.5), (26.5, 6, 0.5), (27.0, 7, 1.0),
        (28.0, 8, 0.5), (28.5, 9, 0.5), (29.0, 10, 0.75), (29.75, 9, 0.25), (30.0, 8, 1.5), (31.5, 7, 0.5),
        # Bar 9-11 (Festive warm turnaround resolving happily home to C!)
        (32.0, 6, 0.5), (32.5, 7, 0.5), (33.0, 8, 0.5), (33.5, 9, 0.5), (34.0, 8, 1.0), (35.0, 7, 1.0),
        (36.0, 5, 0.5), (36.5, 6, 0.5), (37.0, 7, 0.5), (37.5, 8, 0.5), (38.0, 6, 1.0), (39.0, 7, 1.0),
        (40.0, 8, 0.5), (40.5, 7, 0.5), (41.0, 6, 0.5), (41.5, 5, 0.5), (42.0, 5, 2.0),
    ]

    for bpos, idx, bdur in melody:
        f = sc[idx]
        s0 = int(bpos * beat * SR)
        ln = min(n - s0, int((bdur * beat + 0.55) * SR))
        if ln <= 16:
            continue
        tn = np.arange(ln, dtype=np.float32) / SR
        # Bright sparkling Khmer Khim (hammered dulcimer) + wooden Roneat Ek mallet bloom
        khim_env = np.minimum(1.0, tn / 0.008) * np.exp(-tn * 4.2)
        roneat_env = np.minimum(1.0, tn / 0.004) * np.exp(-tn * 9.5)
        khim = (
            0.56 * np.sin(2 * np.pi * f * tn)
            + 0.26 * np.sin(4 * np.pi * f * tn) * np.exp(-tn * 3.0)
            + 0.12 * np.sin(6 * np.pi * f * tn) * np.exp(-tn * 5.0)
        ) * khim_env * 0.24
        roneat = (0.45 * np.sin(2 * np.pi * f * tn) + 0.18 * np.sin(2 * np.pi * f * 2.75 * tn) * np.exp(-tn * 14.0)) * roneat_env * 0.18
        sig = khim + roneat
        pan = 0.38 + 0.24 * ((idx % 4) / 3.0)
        left[s0:s0 + ln] += sig * (1.0 - pan * 0.35)
        right[s0:s0 + ln] += sig * (0.65 + pan * 0.35)

        # Cheerful warm Tro Sau lyrical harmony singing along an octave lower
        tl = min(n - s0, int((bdur * beat + 0.18) * SR))
        tt = tn[:tl]
        tenv = np.minimum(1.0, tt / 0.07) * np.clip(1.0 - (tt - bdur * beat * 0.72) / (bdur * beat * 0.35 + 0.12), 0.0, 1.0)
        vib = 1.0 + 0.005 * np.sin(2 * np.pi * 5.4 * tt)
        ph = np.cumsum(2 * np.pi * (f * 0.5) * vib / SR)
        tro = (0.28 * np.sin(ph) + 0.14 * np.sin(2 * ph) + 0.06 * np.sin(3 * ph)) * tenv * 0.19
        left[s0:s0 + tl] += tro * 0.92
        right[s0:s0 + tl] += tro * 1.08

    # Happy upbeat major-chord acoustic accompaniment & light walking bass (11 bars)
    chords = [
        (130.81, 261.63, 329.63, 392.00),  # Bar 1: C
        (130.81, 261.63, 329.63, 392.00),  # Bar 2: C
        (98.00,  246.94, 293.66, 392.00),  # Bar 3: G
        (98.00,  246.94, 293.66, 392.00),  # Bar 4: G
        (174.61, 261.63, 349.23, 440.00),  # Bar 5: F
        (130.81, 261.63, 329.63, 392.00),  # Bar 6: C
        (110.00, 261.63, 329.63, 440.00),  # Bar 7: Am
        (174.61, 261.63, 349.23, 440.00),  # Bar 8: F
        (146.83, 293.66, 349.23, 440.00),  # Bar 9: Dm
        (98.00,  246.94, 293.66, 392.00),  # Bar 10: G
        (130.81, 261.63, 329.63, 392.00),  # Bar 11: C
    ]
    for bar_i, (fbass, c1, c2, c3) in enumerate(chords):
        for sub_b in range(4):
            s0 = int((bar_i * 4 + sub_b) * beat * SR)
            ln = min(n - s0, int(beat * 0.95 * SR))
            if ln <= 16:
                continue
            tb = np.arange(ln, dtype=np.float32) / SR
            # Warm bouncy bass on beats 1 & 3; bright happy acoustic guitar/plucked chord on off-beats 2 & 4!
            if sub_b in (0, 2):
                f_use = fbass if sub_b == 0 else fbass * 1.5
                benv = np.minimum(1.0, tb / 0.012) * np.exp(-tb * 4.5)
                bsig = (0.65 * np.sin(2 * np.pi * f_use * tb) + 0.25 * np.sin(4 * np.pi * f_use * tb)) * benv * 0.22
                left[s0:s0 + ln] += bsig
                right[s0:s0 + ln] += bsig
            # Light rhythmic chordal strum every beat (accented cheerfully on 2 & 4)
            c_gain = 0.085 if sub_b in (1, 3) else 0.055
            cenv = np.minimum(1.0, tb / 0.010) * np.exp(-tb * 5.2)
            csig = (np.sin(2 * np.pi * c1 * tb) + np.sin(2 * np.pi * c2 * tb) + np.sin(2 * np.pi * c3 * tb)) * cenv * c_gain
            left[s0:s0 + ln] += csig * 1.05
            right[s0:s0 + ln] += csig * 0.95

    # Light joyful Khmer Skor hand-drum bounce + bright Chhing ('ching-chap') celebration rhythm
    rng = np.random.default_rng(202605)
    for b in range(num_beats):
        s0 = int(b * beat * SR)
        ln = min(n - s0, int(0.32 * SR))
        if ln <= 16:
            continue
        tc = np.arange(ln, dtype=np.float32) / SR
        is_open = (b % 2 == 0)
        # Bright bronze Chhing sparkle
        ch_dec = 7.5 if is_open else 26.0
        ch = (np.sin(2 * np.pi * 2780 * tc) + 0.55 * np.sin(2 * np.pi * 4320 * tc)) * np.exp(-tc * ch_dec) * (0.036 if is_open else 0.024)
        left[s0:s0 + ln] += ch * 0.88
        right[s0:s0 + ln] += ch * 1.12
        # Soft cheerful Skor hand-drum ('boom' on 1/3, light 'tak' slap on 2/4)
        if is_open:
            f_sk = 135.0 * np.exp(-tc * 18.0) + 76.0
            sk = np.sin(np.cumsum(2 * np.pi * f_sk / SR)) * np.exp(-tc * 11.0) * 0.14
        else:
            sk = fft_band_filter(rng.standard_normal(ln).astype(np.float32), SR, 420.0, 2400.0) * np.exp(-tc * 24.0) * 0.09
        left[s0:s0 + ln] += sk
        right[s0:s0 + ln] += sk

    # Warm courtyard ambience reflections
    for d_s, g in [(0.028, 0.16), (0.062, 0.10)]:
        d = int(d_s * SR)
        left[d:] += right[:-d] * g
        right[d:] += left[:-d] * g

    left = fft_band_filter(left, SR, low_hz=45.0, high_hz=7200.0)
    right = fft_band_filter(right, SR, low_hz=45.0, high_hz=7200.0)
    stereo = np.stack([left, right], axis=1)
    stereo = loop_crossfade_stereo(stereo, fade_s=0.35)
    stereo = normalize_rms_and_peak(stereo, target_rms=0.20, max_peak=0.84)
    write_wav_stereo(os.path.join(REMAKE_DIR, "EveningGreetingSoft.wav"), stereo)


def master_night_horror_escalation_bed():
    """
    ONE SINGLE CONTINUOUS 76-SECOND DARK HORROR ESCALATION TRACK (S36 Friend spots Bopha -> S41 Title fade-out!):
    - ZERO loop seams, ZERO soft gaps, ZERO choppy segmented cuts!
    - Starts immediately DARK & HEAVY (LOW pitch-black abyssal sub-grind + dark minor-2nd contrabass bow)
    - Climbs relentlessly and smoothly LOW -> HIGH over the entire 76-second horror sequence:
      * 0..24s: Pitch-dark brooding C1/Db1 sub-dread + heavy dark cello/brass undertone
      * 24..52s: Smooth unbroken Shepard-style dark pitch & harmonic riser climbing seamlessly through dissonant clusters
      * 52..76s: Crushing dark horror brass/string wall + piercing dissonant high horror violins sustaining peak dread through Title!
    """
    dur = 76.0
    n = int(SR * dur)
    t = np.arange(n, dtype=np.float32) / SR
    u = t / dur  # 0.0 -> 1.0 smooth relentless rise across the entire horror sequence!
    rng = np.random.default_rng(6662026)

    # 1. Pitch-DARK Abyssal Sub-Foundation (present & heavy from second 0 — NOT soft!)
    sub_climb = 1.0 + 0.14 * (u ** 1.35)  # Subtle menacing pitch tighten as terror builds
    p_c1 = np.cumsum(2.0 * np.pi * (32.70 * sub_climb) / SR)
    p_db1 = np.cumsum(2.0 * np.pi * (34.65 * sub_climb) / SR)
    p_fs1 = np.cumsum(2.0 * np.pi * (46.25 * sub_climb) / SR)
    p_c2 = np.cumsum(2.0 * np.pi * (65.41 * sub_climb) / SR)
    sub_env = 0.62 + 0.42 * (u ** 0.85)
    sub = (
        0.56 * np.sin(p_c1)
        + 0.40 * np.sin(p_db1)
        + 0.30 * np.sin(p_fs1)
        + 0.24 * np.sin(p_c2)
    ) * sub_env

    # 2. Smooth Continuous Dark Bowed Contrabass / Horror Brass Grind (LOW -> HIGH unbroken glissando!)
    def dark_riser_voice(f_start, f_end, detune_hz, harmonic_richness, start_u, gain):
        gate = np.clip((u - start_u) / max(0.08, 1.0 - start_u), 0.0, 1.0)
        amp = (0.35 + 0.65 * (gate ** 1.15)) if start_u <= 0.01 else (gate ** 1.45)
        # Smooth exponential frequency glide + subtle dark bow-pressure shimmer
        fl = f_start * ((f_end / f_start) ** (u ** 1.20)) * (1.0 + 0.005 * np.sin(2.0 * np.pi * 0.45 * t))
        fr = (f_start + detune_hz) * ((f_end / f_start) ** (u ** 1.20)) * (1.0 + 0.005 * np.sin(2.0 * np.pi * 0.52 * t + 1.4))
        pl = np.cumsum(2.0 * np.pi * fl / SR)
        pr = np.cumsum(2.0 * np.pi * fr / SR)
        # Saturated dark brass/cello harmonic body (odd+even harmonics softly driven via tanh for sinister weight!)
        raw_l = 0.52 * np.sin(pl) + 0.30 * np.sin(2.0 * pl) + 0.20 * harmonic_richness * np.sin(3.0 * pl) + 0.14 * harmonic_richness * np.sin(4.0 * pl) + 0.09 * harmonic_richness * np.sin(5.0 * pl)
        raw_r = 0.52 * np.sin(pr) + 0.30 * np.sin(2.0 * pr) + 0.20 * harmonic_richness * np.sin(3.0 * pr) + 0.14 * harmonic_richness * np.sin(4.0 * pr) + 0.09 * harmonic_richness * np.sin(5.0 * pr)
        sl = np.tanh(raw_l * (1.15 + 0.65 * u)) * amp * gain
        sr_ = np.tanh(raw_r * (1.15 + 0.65 * u)) * amp * gain
        return sl, sr_

    # Continuous dark low-to-mid brass/cello dissonance climbing smoothly across 76 seconds
    v1l, v1r = dark_riser_voice(65.41,  110.00, 0.55, 1.0, 0.00, 0.34)   # Dark C2 -> A2 contrabass grind
    v2l, v2r = dark_riser_voice(69.30,  116.54, -0.60, 1.0, 0.00, 0.30)  # Dark Db2 -> Bb2 sinister minor-2nd rub!
    v3l, v3r = dark_riser_voice(92.50,  185.00, 0.85, 1.1, 0.08, 0.26)   # Dark tritone F#2 -> F#3 rising brass
    v4l, v4r = dark_riser_voice(138.59, 311.13, -1.10, 1.2, 0.22, 0.24)  # C#3 -> Eb4 dark bowed cluster
    v5l, v5r = dark_riser_voice(207.65, 554.37, 1.80, 1.0, 0.38, 0.22)   # G#3 -> C#5 menacing horror string climb
    v6l, v6r = dark_riser_voice(311.13, 1174.66, -2.60, 0.8, 0.54, 0.20) # Piercing dark horror violin scream into Title!
    v7l, v7r = dark_riser_voice(329.63, 1244.51, 3.10, 0.8, 0.62, 0.17)  # Dissonant minor-2nd twin shriek at peak!

    # 3. Continuous Dark Cavernous Wind / Abyssal Dread Texture (smoothly swells darker -> wider, zero soft breaks)
    dark_rumble_l = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 55.0, 380.0) * (0.24 + 0.22 * u)
    dark_rumble_r = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 55.0, 380.0) * (0.24 + 0.22 * u)
    dark_hiss_l = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 420.0, 2600.0) * (0.04 + 0.22 * (u ** 1.6))
    dark_hiss_r = fft_band_filter(rng.standard_normal(n).astype(np.float32), SR, 420.0, 2600.0) * (0.04 + 0.22 * (u ** 1.6))

    left = sub + v1l + v2l + v3l + v4l + v5l + v6l + v7l + dark_rumble_l + dark_hiss_l
    right = sub + v1r + v2r + v3r + v4r + v5r + v6r + v7r + dark_rumble_r + dark_hiss_r

    # Deep dark cathedral-cavern stereo spread
    for d_s, g in [(0.068, 0.22), (0.152, 0.14), (0.265, 0.09)]:
        d = int(d_s * SR)
        left[d:] += right[:-d] * g
        right[d:] += left[:-d] * g

    # Smooth overall progressive loudness envelope: starts firm dark LOW (0.52) -> climbs smoothly to crushing HIGH (1.00)!
    prog_gain = 0.50 + 0.50 * (u ** 0.90)
    # 60ms smooth fade-in at frame 0 (zero click) and 250ms smooth tail at 76s
    fi = int(0.06 * SR)
    fo = int(0.25 * SR)
    prog_gain[:fi] *= np.linspace(0.0, 1.0, fi, dtype=np.float32)
    prog_gain[-fo:] *= np.linspace(1.0, 0.0, fo, dtype=np.float32)

    left *= prog_gain
    right *= prog_gain

    stereo = np.stack([left, right], axis=1)
    stereo = normalize_rms_and_peak(stereo, target_rms=0.29, max_peak=0.93)
    write_wav_stereo(os.path.join(REMAKE_DIR, "NightHorrorEscalationBed.wav"), stereo)


def master_hae_jomnon_from_0s():
    src = os.path.join(SRC_DIR, "HaeJomnon_fgkAYmFqBVE_raw.wav")
    # Start cleanly from 0.00s (beginning of the real traditional Chao Pream Hae Jomnon song!)
    seg = load_resampled_stereo_f32(src, start_s=0.00, dur_s=120.5)
    fi = int(0.025 * SR)
    seg[:fi] *= np.linspace(0.0, 1.0, fi, dtype=np.float32)[:, None]
    seg = loop_crossfade_stereo(seg, fade_s=0.45)
    seg = normalize_rms_and_peak(seg, target_rms=0.20, max_peak=0.86)
    write_wav_stereo(os.path.join(REMAKE_DIR, "HaeKonKomlosMarch.wav"), seg)


def master_neary_maksi_instrumental_from_0s():
    src = os.path.join(SRC_DIR, "NearyMaksi_Instrumental_xl7VOfvK9cQ_raw.wav")
    # Pure instrumental (ភ្លេងសុទ្ធ, ZERO vocals!) starting cleanly from 0.00s!
    seg = load_resampled_stereo_f32(src, start_s=0.00, dur_s=120.5)
    fi = int(0.020 * SR)
    seg[:fi] *= np.linspace(0.0, 1.0, fi, dtype=np.float32)[:, None]
    seg = loop_crossfade_stereo(seg, fade_s=0.45)
    seg = normalize_rms_and_peak(seg, target_rms=0.22, max_peak=0.88)
    write_wav_stereo(os.path.join(REMAKE_DIR, "KhmerDiscoEvening.wav"), seg)


if __name__ == "__main__":
    master_hae_jomnon_from_0s()
    master_neary_maksi_instrumental_from_0s()
    print("Mastered HaeKonKomlosMarch.wav and KhmerDiscoEvening.wav starting cleanly from 0.0s.")
