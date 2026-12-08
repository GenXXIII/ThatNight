"""
Prepares all 8 bespoke PBR textures + auto-generated Sobel normal maps into:
  Assets/ChapterOne/Remake/Textures/
AND synthesizes all brand-new Clayface-inspired opening audio assets (44.1 kHz stereo/mono WAV) into:
  Assets/ChapterOne/Resources/Audio/Remake/
    - KhmerDiscoEvening.wav        (28s seamless energetic Cambodian village wedding Thung Bass Disco/Romvong!)
    - ClayfaceHighTensionRiser.wav (10.8s piercing crystalline string + metallic upward pitch bend + massive impact slam!)
    - MournfulTroLament.wav        (20s heartbreaking solo Cambodian Tro bowed string lament + dark forest bass!)
    - HaeKonKomlosMarch.wav        (22s vibrant Cambodian wedding procession Skor drums + Chhing cymbals + Tro + Khim!)
    - TempleBellChime.wav          (2.6s resonant bronze pagoda chime!)
    - RingShimmer.wav              (1.6s delicate crystalline metallic gold ring chime!)
    - SilkWhipWhoosh.wav           (0.65s clean organic silk whip transition whoosh!)
    - WoodStairCreak.wav           (0.9s isolated authentic wooden stilt-house stair tread creak!)
    - TitleSlamCold.wav            (3.2s razor-sharp cold metallic bass slam + faint eerie breath tail!)
"""
import glob
import math
import os
import wave
import numpy as np
from PIL import Image

BRAIN_DIR = r"C:\Users\USER\.gemini\antigravity\brain\3b5f4d3e-22cf-490b-95b1-fad9e08c8df1"
TEX_OUT   = r"c:\Users\USER\Desktop\My Project\ThatNight\ChapterOne-Environment\Assets\ChapterOne\Remake\Textures"
AUD_OUT   = r"c:\Users\USER\Desktop\My Project\ThatNight\ChapterOne-Environment\Assets\ChapterOne\Resources\Audio\Remake"
os.makedirs(TEX_OUT, exist_ok=True)
os.makedirs(AUD_OUT, exist_ok=True)


def make_normal_from_rgb(img_rgb, strength=2.4):
    arr = np.asarray(img_rgb, dtype=np.float32) / 255.0
    gray = 0.299 * arr[:, :, 0] + 0.587 * arr[:, :, 1] + 0.114 * arr[:, :, 2]
    # Periodic Sobel derivatives (seamless tiling!)
    gx = (
        np.roll(gray, -1, axis=1) - np.roll(gray, 1, axis=1)
        + 0.5 * (np.roll(np.roll(gray, -1, axis=1), -1, axis=0) - np.roll(np.roll(gray, 1, axis=1), -1, axis=0))
        + 0.5 * (np.roll(np.roll(gray, -1, axis=1),  1, axis=0) - np.roll(np.roll(gray, 1, axis=1),  1, axis=0))
    ) * strength
    gy = (
        np.roll(gray, -1, axis=0) - np.roll(gray, 1, axis=0)
        + 0.5 * (np.roll(np.roll(gray, -1, axis=0), -1, axis=1) - np.roll(np.roll(gray, 1, axis=0), -1, axis=1))
        + 0.5 * (np.roll(np.roll(gray, -1, axis=0),  1, axis=1) - np.roll(np.roll(gray, 1, axis=0),  1, axis=1))
    ) * strength
    nz = np.ones_like(gray)
    length = np.sqrt(gx * gx + gy * gy + nz * nz) + 1e-6
    nx = (-gx / length) * 0.5 + 0.5
    ny = ( gy / length) * 0.5 + 0.5
    nz = ( nz / length) * 0.5 + 0.5
    out = np.stack([nx, ny, nz], axis=-1)
    return Image.fromarray(np.clip(out * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def process_textures():
    mapping = [
        ("tex_khmerweatheredteak_*.jpg",    "Tex_KhmerWeatheredTeak",    3.2),
        ("tex_khmerroyalsilkgold_*.jpg",    "Tex_KhmerRoyalSilkGold",    1.8),
        ("tex_khmerrooftiles_*.jpg",        "Tex_KhmerRoofTiles",        3.6),
        ("tex_cambodianredearth_*.jpg",     "Tex_CambodianRedEarth",     2.8),
        ("tex_marqueesilkpinkivory_*.jpg",  "Tex_MarqueeSilkPinkIvory",  1.6),
        ("tex_khmersampotburgundy_*.jpg",   "Tex_KhmerSampotBurgundy",   1.8),
        ("tex_junglemossybark_*.jpg",       "Tex_JungleMossyBark",       3.8),
    ]
    for pattern, base_name, n_str in mapping:
        matches = sorted(glob.glob(os.path.join(BRAIN_DIR, pattern)))
        if not matches:
            print("WARN missing texture:", pattern)
            continue
        src = matches[-1]
        img = Image.open(src).convert("RGB").resize((1024, 1024), Image.LANCZOS)
        dst_col = os.path.join(TEX_OUT, f"{base_name}.png")
        dst_nrm = os.path.join(TEX_OUT, f"{base_name}_Normal.png")
        img.save(dst_col, "PNG")
        make_normal_from_rgb(img, strength=n_str).save(dst_nrm, "PNG")
        print("TEX_OK:", base_name)

    # Synthesize crisp seamless weathered galvanized corrugated tin roofing (Albedo + Normal!)
    rng = np.random.default_rng(2006)
    N = 1024
    y_g, x_g = np.mgrid[0:N, 0:N].astype(np.float32) / N
    ridge = np.sin(x_g * 2.0 * np.pi * 24.0) * 0.5 + 0.5
    # Fine vertical rain streaks + organic rust blotches via layered harmonics
    streaks = 0.5 + 0.5 * np.sin(x_g * 2 * np.pi * 73.0 + np.sin(y_g * 2 * np.pi * 3.0) * 0.6)
    rust_field = (
        0.5
        + 0.25 * np.sin(x_g * 2 * np.pi * 4.0 + 0.8) * np.cos(y_g * 2 * np.pi * 3.0)
        + 0.15 * np.sin(x_g * 2 * np.pi * 11.0 - y_g * 2 * np.pi * 7.0)
        + 0.10 * rng.standard_normal((N, N))
    )
    rust_mask = np.clip((rust_field - 0.54) * 3.2, 0.0, 1.0)
    base_metal = 0.36 + 0.22 * ridge + 0.06 * streaks
    r = base_metal * (1.0 - rust_mask) + (0.48 + 0.12 * ridge) * rust_mask
    g = base_metal * (1.0 - rust_mask) + (0.24 + 0.06 * ridge) * rust_mask
    b = (base_metal * 1.03) * (1.0 - rust_mask) + (0.14 + 0.04 * ridge) * rust_mask
    tin_rgb = np.clip(np.stack([r, g, b], axis=-1) * 255.0, 0, 255).astype(np.uint8)
    tin_img = Image.fromarray(tin_rgb, mode="RGB")
    tin_img.save(os.path.join(TEX_OUT, "Tex_CorrugatedTinRusty.png"), "PNG")
    make_normal_from_rgb(tin_img, strength=4.2).save(os.path.join(TEX_OUT, "Tex_CorrugatedTinRusty_Normal.png"), "PNG")
    print("TEX_OK: Tex_CorrugatedTinRusty")


# =============================================================================
# HIGH-IMPACT 44.1 kHz CINEMATIC AUDIO SYNTHESIS
# =============================================================================
SR = 44100


def save_wav(name, samples, sr=SR):
    arr = np.nan_to_num(samples, nan=0.0, posinf=0.0, neginf=0.0)
    peak = float(np.max(np.abs(arr))) if arr.size else 1.0
    if peak > 0.96:
        arr = arr * (0.94 / peak)
    pcm = (np.clip(arr, -1.0, 1.0) * 32767.0).astype(np.int16)
    path = os.path.join(AUD_OUT, name)
    with wave.open(path, "wb") as wf:
        ch = 2 if pcm.ndim == 2 else 1
        wf.setnchannels(ch)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(pcm.tobytes())
    print(f"AUDIO_OK: {name} ({len(arr)/sr:.2f}s)")


def add_reverb(sig, wet=0.22):
    out = sig.copy()
    for d_ms, gain in [(37, 0.32), (61, 0.24), (97, 0.18), (149, 0.13), (211, 0.09)]:
        d = int(SR * d_ms / 1000.0)
        if d < len(sig):
            out[d:] += sig[:-d] * (gain * wet)
    return out


def synth_khmer_disco_evening():
    """Energetic Cambodian village wedding Thung Bass Disco / Modern Romvong (118 BPM, 24.4s loop)!"""
    bpm = 118.0
    beat = 60.0 / bpm
    n_beats = 48  # 12 bars -> ~24.4s clean seamless loop
    dur = n_beats * beat
    n = int(dur * SR)
    L = np.zeros(n, dtype=np.float64)
    R = np.zeros(n, dtype=np.float64)
    rng = np.random.default_rng(118)

    # Cambodian pentatonic celebratory scale (D major pentatonic: D, E, F#, A, B)
    notes = {
        "D3": 146.83, "A2": 110.00, "B2": 123.47, "G2": 98.00, "E3": 164.81,
        "D4": 293.66, "E4": 329.63, "F#4": 369.99, "A4": 440.00, "B4": 493.88,
        "D5": 587.33, "E5": 659.25, "F#5": 739.99, "A5": 880.00,
    }

    # 1. Punchy THUNG BASS four-on-the-floor kick + syncopated Khmer Romvong offbeat tom + crisp snare/clap + chhing hi-hat!
    for b in range(n_beats):
        t0 = int(b * beat * SR)
        # Heavy Thung Bass Kick on every beat (1, 2, 3, 4)!
        k_len = int(0.24 * SR)
        tk = np.arange(k_len) / SR
        kf = 128.0 * np.exp(-tk * 26.0) + 46.0
        kick = np.sin(2 * np.pi * np.cumsum(kf) / SR) * np.exp(-tk * 11.5) * 0.65
        kick += np.sin(2 * np.pi * 62.0 * tk) * np.exp(-tk * 18.0) * 0.25
        end = min(n, t0 + k_len)
        L[t0:end] += kick[:end - t0]
        R[t0:end] += kick[:end - t0]

        # Crisp Snare + Festive Hand-Clap on beats 2 & 4!
        if b % 2 == 1:
            s_len = int(0.18 * SR)
            ts = np.arange(s_len) / SR
            noise = rng.standard_normal(s_len)
            clap_env = np.exp(-ts * 24.0) * (1.0 + 0.55 * np.exp(-((ts - 0.015) / 0.007) ** 2))
            snare = (noise * 0.34 + np.sin(2 * np.pi * 195.0 * ts) * 0.22) * clap_env
            end = min(n, t0 + s_len)
            L[t0:end] += snare[:end - t0] * 0.92
            R[t0:end] += snare[:end - t0] * 1.05

        # Crisp Khmer Chhing / Disco open hi-hat on every eighth-note offbeat!
        for sub in (0.0, 0.5):
            h0 = int((b + sub) * beat * SR)
            h_len = int(0.085 * SR)
            th = np.arange(h_len) / SR
            hh = (
                np.sin(2 * np.pi * 5800.0 * th) * 0.35
                + np.sin(2 * np.pi * 8300.0 * th) * 0.30
                + rng.standard_normal(h_len) * 0.35
            ) * np.exp(-th * (38.0 if sub == 0.0 else 22.0)) * (0.14 if sub == 0.0 else 0.22)
            end = min(n, h0 + h_len)
            L[h0:end] += hh[:end - h0] * (1.1 if sub == 0.5 else 0.85)
            R[h0:end] += hh[:end - h0] * (0.85 if sub == 0.5 else 1.1)

        # Classic Cambodian Disco walking octave bassline!
        bar = b // 4
        chord_root = ["D3", "D3", "A2", "B2", "G2", "A2", "D3", "A2", "D3", "B2", "G2", "A2"][bar % 12]
        bfreq = notes[chord_root]
        for sub, oct_mul in [(0.0, 0.5), (0.5, 1.0)]:
            b0 = int((b + sub) * beat * SR)
            b_len = int(0.24 * SR)
            tb = np.arange(b_len) / SR
            bass = (np.sin(2 * np.pi * bfreq * oct_mul * tb) * 0.65 + np.sin(2 * np.pi * bfreq * oct_mul * 2.0 * tb) * 0.25)
            bass *= np.exp(-tb * 9.5) * 0.38
            end = min(n, b0 + b_len)
            L[b0:end] += bass[:end - b0]
            R[b0:end] += bass[:end - b0]

    # 2. Bright Joyful Khmer Wedding Organ / Electric Guitar Disco Melody (pentatonic hook!)
    melody = [
        (0.0, 0.75, "A4"), (0.75, 0.25, "B4"), (1.0, 0.5, "D5"), (1.5, 0.5, "E5"),
        (2.0, 1.0, "F#5"), (3.0, 0.5, "E5"), (3.5, 0.5, "D5"),
        (4.0, 0.75, "B4"), (4.75, 0.25, "A4"), (5.0, 1.0, "F#4"), (6.0, 1.0, "A4"), (7.0, 0.75, "D5"),
        (8.0, 0.5, "E5"), (8.5, 0.5, "F#5"), (9.0, 0.5, "A5"), (9.5, 0.5, "F#5"),
        (10.0, 1.0, "E5"), (11.0, 0.5, "D5"), (11.5, 0.5, "B4"),
        (12.0, 0.75, "A4"), (12.75, 0.25, "B4"), (13.0, 0.5, "D5"), (13.5, 0.5, "E5"),
        (14.0, 1.5, "D5"), (15.5, 0.5, "A4"),
    ]
    for rep in range(3):
        off = rep * 16.0
        for st, ln, nt in melody:
            t0 = int((off + st) * beat * SR)
            m_len = int(ln * beat * SR)
            if t0 >= n:
                continue
            tm = np.arange(m_len) / SR
            f = notes[nt]
            vib = 1.0 + 0.006 * np.sin(2 * np.pi * 5.8 * tm)
            ph = 2 * np.pi * np.cumsum(f * vib) / SR
            # Bright Khmer combo organ + brassy electric twang!
            tone = 0.52 * np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.14 * np.sin(3 * ph) + 0.08 * np.sin(4 * ph)
            env = np.minimum(1.0, tm / 0.015) * np.exp(-tm * 3.0)
            sig = tone * env * 0.28
            end = min(n, t0 + m_len)
            L[t0:end] += sig[:end - t0] * 1.08
            R[t0:end] += sig[:end - t0] * 0.92

    L = add_reverb(L, wet=0.26)
    R = add_reverb(R, wet=0.26)
    save_wav("KhmerDiscoEvening.wav", np.stack([L, R], axis=-1))


def synth_clayface_high_tension_riser():
    """Signature Clayface-style piercing high-frequency crystalline string/metallic riser (10.5s) + MASSIVE Impact Slam!"""
    dur = 10.65
    n = int(dur * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(2026)

    # Phase A (0.0 -> 10.30s): Razor-clean upward-pitching crystalline string + shimmering metallic overtone!
    u = np.clip(t / 10.30, 0.0, 1.0)
    # Exponential frequency climb from eerie pure A5 (880 Hz) up to breathless high D7 (2350 Hz) + harmonic shimmer!
    f_main = 880.0 * (2.68 ** (u ** 1.45))
    f_harm = f_main * 1.502  # shimmering slightly detuned fifth for luminous tension!
    f_sub  = 55.0 + 28.0 * (u ** 2.0)  # warm majestic sub-bass pressure rising underneath

    ph1 = 2 * np.pi * np.cumsum(f_main) / SR
    ph2 = 2 * np.pi * np.cumsum(f_harm) / SR
    ph3 = 2 * np.pi * np.cumsum(f_sub) / SR

    trem = 1.0 + 0.14 * np.sin(2 * np.pi * (4.0 + 14.0 * u) * t)
    high_str = (0.55 * np.sin(ph1) + 0.30 * np.sin(ph2) + 0.12 * np.sin(2.0 * ph1)) * trem
    env_rise = (u ** 1.55) * (t < 10.32)
    sub_swell = np.sin(ph3) * (u ** 2.2) * 0.45 * (t < 10.32)
    air_whoosh = rng.standard_normal(n) * 0.08 * (u ** 3.2) * (t < 10.32)

    # Phase B (10.30 -> 10.65s): COLOSSAL CINEMATIC MUSICAL IMPACT SLAM (chopped razor-clean at 10.65s for instant silence!)
    ti = np.maximum(0.0, t - 10.30)
    mask_i = (t >= 10.30).astype(np.float64)
    ifreq = 135.0 * np.exp(-ti * 18.0) + 36.0
    impact = (
        np.sin(2 * np.pi * np.cumsum(ifreq) / SR) * 0.95
        + np.sin(2 * np.pi * 220.0 * ti) * 0.35 * np.exp(-ti * 12.0)
        + np.sin(2 * np.pi * 660.0 * ti) * 0.28 * np.exp(-ti * 14.0)
        + rng.standard_normal(n) * 0.35 * np.exp(-ti * 22.0)
    ) * np.exp(-ti * 5.0) * mask_i

    # Sharp razor fadeout in last 8ms so the cut to 1.8s silence is ZERO-click!
    tail_cut = np.clip((dur - t) / 0.008, 0.0, 1.0)
    sigL = (high_str * env_rise * 0.48 + sub_swell + air_whoosh * 0.9 + impact) * tail_cut
    sigR = (high_str * env_rise * 0.48 * np.cos(0.15) + sub_swell + air_whoosh * 1.1 + impact) * tail_cut
    save_wav("ClayfaceHighTensionRiser.wav", np.stack([sigL, sigR], axis=-1))


def synth_hae_kon_komlos_march():
    """Vibrant Cambodian Hae Kon Komlos wedding procession march (Skor drums + Chhing bells + Khim + Tro, 20s)!"""
    bpm = 104.0
    beat = 60.0 / bpm
    n_beats = 36
    dur = n_beats * beat
    n = int(dur * SR)
    L = np.zeros(n, dtype=np.float64)
    R = np.zeros(n, dtype=np.float64)
    rng = np.random.default_rng(104)

    scale = [293.66, 329.63, 369.99, 440.00, 493.88, 587.33, 659.25]  # D major Khmer pentatonic
    for b in range(n_beats):
        t0 = int(b * beat * SR)
        # Resonant Skor Khmer hand-drum ("TUNG" on beat 1/3, "TAK" slap on beat 2/4!)
        d_len = int(0.32 * SR)
        td = np.arange(d_len) / SR
        if b % 2 == 0:
            df = 148.0 * np.exp(-td * 16.0) + 92.0
            drum = np.sin(2 * np.pi * np.cumsum(df) / SR) * np.exp(-td * 9.0) * 0.58
        else:
            df = 290.0 * np.exp(-td * 24.0) + 185.0
            drum = (np.sin(2 * np.pi * np.cumsum(df) / SR) * 0.35 + rng.standard_normal(d_len) * 0.16) * np.exp(-td * 20.0)
        end = min(n, t0 + d_len)
        L[t0:end] += drum[:end - t0]
        R[t0:end] += drum[:end - t0]

        # Authentic Brass Chhing cymbals: "CHHING" (open ring on odd) / "CHAP" (damped on even)
        c_len = int(0.28 * SR)
        tc = np.arange(c_len) / SR
        ring_decay = 9.0 if (b % 2 == 0) else 42.0
        chhing = (np.sin(2 * np.pi * 3420.0 * tc) * 0.45 + np.sin(2 * np.pi * 5180.0 * tc) * 0.35 + np.sin(2 * np.pi * 7610.0 * tc) * 0.20)
        chhing *= np.exp(-tc * ring_decay) * 0.22
        end = min(n, t0 + c_len)
        L[t0:end] += chhing[:end - t0] * 0.85
        R[t0:end] += chhing[:end - t0] * 1.15

        # Sparkling Khim hammered dulcimer sixteenth-note arpeggios + Tro bowed melody!
        for sub in (0.0, 0.5):
            k0 = int((b + sub) * beat * SR)
            k_len = int(0.45 * SR)
            tk = np.arange(k_len) / SR
            idx = (b * 2 + int(sub * 2)) % len(scale)
            kf = scale[idx] * (2.0 if (b % 4 == 3 and sub > 0) else 1.0)
            khim = (np.sin(2 * np.pi * kf * tk) * 0.65 + np.sin(2 * np.pi * kf * 2.0 * tk) * 0.25 + np.sin(2 * np.pi * kf * 3.0 * tk) * 0.10)
            khim *= np.minimum(1.0, tk / 0.004) * np.exp(-tk * 7.5) * 0.26
            end = min(n, k0 + k_len)
            L[k0:end] += khim[:end - k0] * 1.1
            R[k0:end] += khim[:end - k0] * 0.9

    # Warm bowed Tro melody floating overhead
    tro_seq = [(0, 2, 3), (2, 1, 4), (3, 1, 5), (4, 2, 6), (6, 2, 5), (8, 2, 3), (10, 2, 2), (12, 4, 0)]
    for rep in range(2):
        for st, ln, si in tro_seq:
            t0 = int((rep * 16 + st) * beat * SR)
            m_len = int(ln * beat * SR)
            if t0 >= n:
                continue
            tm = np.arange(m_len) / SR
            f = scale[si]
            vib = 1.0 + 0.011 * np.sin(2 * np.pi * 5.4 * tm)
            ph = 2 * np.pi * np.cumsum(f * vib) / SR
            tro = (0.55 * np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph))
            env = np.minimum(1.0, tm / 0.09) * np.minimum(1.0, (ln * beat - tm) / 0.09)
            sig = tro * env * 0.24
            end = min(n, t0 + m_len)
            L[t0:end] += sig[:end - t0]
            R[t0:end] += sig[:end - t0]

    save_wav("HaeKonKomlosMarch.wav", np.stack([add_reverb(L, 0.28), add_reverb(R, 0.28)], axis=-1))


def synth_mournful_tro_lament():
    """Heartbreaking mournful Cambodian solo Tro bowed string lament + dark forest sub-bass (18s)."""
    dur = 18.0
    n = int(dur * SR)
    t = np.arange(n) / SR
    L = np.zeros(n, dtype=np.float64)
    R = np.zeros(n, dtype=np.float64)
    # Dark cello/forest bass foundation (D2 -> Bb1 -> A1)
    f_bass = np.where(t < 6.0, 73.42, np.where(t < 12.0, 58.27, 55.00))
    ph_b = 2 * np.pi * np.cumsum(f_bass) / SR
    bass = (0.7 * np.sin(ph_b) + 0.25 * np.sin(2 * ph_b)) * np.minimum(1.0, t / 1.5) * 0.34
    L += bass; R += bass

    # Aching Cambodian minor pentatonic Tro melody (D4, F4, G4, A4, C5, D5)
    phrases = [
        (0.8, 3.2, 440.0), (4.0, 2.2, 392.0), (6.2, 3.6, 349.23),
        (10.0, 2.4, 523.25), (12.4, 2.6, 440.0), (15.0, 2.8, 293.66),
    ]
    for st, ln, f in phrases:
        t0 = int(st * SR)
        ml = int(ln * SR)
        tm = np.arange(ml) / SR
        vib = 1.0 + 0.015 * np.sin(2 * np.pi * 4.8 * tm) * np.minimum(1.0, tm / 0.4)
        ph = 2 * np.pi * np.cumsum(f * vib) / SR
        bow = (0.52 * np.sin(ph) + 0.30 * np.sin(2 * ph) + 0.14 * np.sin(3 * ph) + 0.06 * np.sin(4 * ph))
        env = np.minimum(1.0, tm / 0.35) * np.minimum(1.0, (ln - tm) / 0.45)
        sig = bow * env * 0.36
        end = min(n, t0 + ml)
        L[t0:end] += sig[:end - t0] * 1.05
        R[t0:end] += sig[:end - t0] * 0.95
    save_wav("MournfulTroLament.wav", np.stack([add_reverb(L, 0.48), add_reverb(R, 0.48)], axis=-1))


def synth_isolated_foley():
    rng = np.random.default_rng(777)

    # 1. TempleBellChime.wav (2.6s)
    t = np.arange(int(2.6 * SR)) / SR
    bell = (
        np.sin(2 * np.pi * 528.0 * t) * np.exp(-t * 1.3) * 0.50
        + np.sin(2 * np.pi * 1062.0 * t) * np.exp(-t * 2.1) * 0.30
        + np.sin(2 * np.pi * 1598.0 * t) * np.exp(-t * 3.2) * 0.18
        + np.sin(2 * np.pi * 2410.0 * t) * np.exp(-t * 5.0) * 0.10
    ) * np.minimum(1.0, t / 0.004)
    save_wav("TempleBellChime.wav", bell)

    # 2. RingShimmer.wav (1.5s)
    t = np.arange(int(1.5 * SR)) / SR
    shimmer = (
        np.sin(2 * np.pi * 2637.0 * t) * np.exp(-t * 3.2) * 0.45
        + np.sin(2 * np.pi * 3951.0 * t) * np.exp(-t * 4.5) * 0.32
        + np.sin(2 * np.pi * 5274.0 * t) * np.exp(-t * 6.0) * 0.22
    ) * np.minimum(1.0, t / 0.003)
    save_wav("RingShimmer.wav", shimmer)

    # 3. SilkWhipWhoosh.wav (0.65s)
    t = np.arange(int(0.65 * SR)) / SR
    u = t / 0.65
    env = np.sin(np.pi * u) ** 1.6
    # Filtered airy silk sweep
    raw = rng.standard_normal(len(t))
    whoosh = np.convolve(raw, np.ones(9) / 9.0, mode="same") * env * 0.55
    whoosh += np.sin(2 * np.pi * np.cumsum(300.0 + 950.0 * u) / SR) * env * 0.12
    save_wav("SilkWhipWhoosh.wav", whoosh)

    # 4. WoodStairCreak.wav (0.85s)
    t = np.arange(int(0.85 * SR)) / SR
    # Authentic low wooden tread thud + dry teak creak groan!
    thud = np.sin(2 * np.pi * 110.0 * t) * np.exp(-t * 22.0) * 0.55
    creak_f = 240.0 + 75.0 * np.sin(2 * np.pi * 18.0 * t)
    creak_env = np.exp(-((t - 0.24) / 0.14) ** 2) * (0.5 + 0.5 * np.sin(2 * np.pi * 42.0 * t))
    creak = (np.sin(2 * np.pi * np.cumsum(creak_f) / SR) * 0.30 + np.sin(2 * np.pi * np.cumsum(creak_f * 2.1) / SR) * 0.15) * creak_env
    save_wav("WoodStairCreak.wav", thud + creak)

    # 5. TitleSlamCold.wav (3.2s — sharp cold metallic slam + eerie breath whisper tail!)
    t = np.arange(int(3.2 * SR)) / SR
    slam_f = 115.0 * np.exp(-t * 14.0) + 34.0
    slam = (
        np.sin(2 * np.pi * np.cumsum(slam_f) / SR) * np.exp(-t * 2.2) * 0.85
        + np.sin(2 * np.pi * 442.0 * t) * np.exp(-t * 1.4) * 0.22
        + np.sin(2 * np.pi * 1318.0 * t) * np.exp(-t * 2.0) * 0.18
        + rng.standard_normal(len(t)) * np.exp(-t * 16.0) * 0.35
    )
    # Ghostly breath exhalation around 1.0..2.6s
    breath_env = np.exp(-((t - 1.55) / 0.55) ** 2) * 0.16
    breath = np.convolve(rng.standard_normal(len(t)), np.ones(15) / 15.0, mode="same") * breath_env
    save_wav("TitleSlamCold.wav", slam + breath)


if __name__ == "__main__":
    process_textures()
    synth_khmer_disco_evening()
    synth_clayface_high_tension_riser()
    synth_hae_kon_komlos_march()
    synth_mournful_tro_lament()
    synth_isolated_foley()
    print("ALL_REMAKE_TEX_AND_AUDIO_DONE")
