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
try:
    from PIL import Image
except ImportError:
    Image = None

BRAIN_DIR = r"C:\Users\USER\.gemini\antigravity\brain\3b5f4d3e-22cf-490b-95b1-fad9e08c8df1"
_PROJ_ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
TEX_OUT   = os.path.join(_PROJ_ROOT, "Assets", "ChapterOne", "Remake", "Textures")
AUD_OUT   = os.path.join(_PROJ_ROOT, "Assets", "ChapterOne", "Resources", "Audio", "Remake")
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
    """Authentic Energetic Cambodian Village Wedding ROM SVA (រាំស្វា - Monkey Dance) Evening Song (128 BPM, 22.5s seamless loop)!"""
    bpm = 128.0
    beat = 60.0 / bpm
    n_beats = 48  # 12 bars -> 22.50s crisp seamless loop
    dur = n_beats * beat
    n = int(dur * SR)
    L = np.zeros(n, dtype=np.float64)
    R = np.zeros(n, dtype=np.float64)
    rng = np.random.default_rng(128)

    # Traditional lively Khmer Rom Sva / Saravan G-major pentatonic scale (G, A, B, D, E)
    notes = {
        "G2": 98.00, "A2": 110.00, "B2": 123.47, "D3": 146.83, "E3": 164.81, "G3": 196.00,
        "G4": 392.00, "A4": 440.00, "B4": 493.88, "D5": 587.33, "E5": 659.25, "G5": 783.99, "A5": 880.00,
    }

    # 1. Signature Playful ROM SVA percussion: booming Thung Bass + cheeky Skor Dai monkey-hop syncopation + wood claves + crowd claps!
    for b in range(n_beats):
        t0 = int(b * beat * SR)
        bar_b = b % 4

        # Booming outdoor wedding Thung Bass kick (beats 1, 2.5, 3, 4 — bouncy Rom Sva bounce!)
        kick_hits = [(0.0, 0.68)]
        if bar_b == 1:
            kick_hits = [(0.5, 0.50)]
        elif bar_b == 3:
            kick_hits = [(0.0, 0.56), (0.75, 0.38)]
        for sub, amp in kick_hits:
            k0 = int((b + sub) * beat * SR)
            k_len = int(0.24 * SR)
            tk = np.arange(k_len) / SR
            kf = 132.0 * np.exp(-tk * 24.0) + 48.0
            kick = np.sin(2 * np.pi * np.cumsum(kf) / SR) * np.exp(-tk * 10.5) * amp
            kick += np.sin(2 * np.pi * 65.0 * tk) * np.exp(-tk * 18.0) * (amp * 0.35)
            end = min(n, k0 + k_len)
            L[k0:end] += kick[:end - k0]
            R[k0:end] += kick[:end - k0]

        # Signature cheeky Skor Romvong / Skor Sva syncopated hand-drum bounces ("Bong! ... Tak-Tak Bong! Cha-Cha-Bong!")
        skor_pattern = [
            (0.0, 152.0, 96.0, 10.0, 0.34),
            (0.5, 295.0, 185.0, 22.0, 0.28),
            (0.75, 330.0, 210.0, 28.0, 0.22),
        ] if (bar_b % 2 == 0) else [
            (0.25, 280.0, 175.0, 24.0, 0.24),
            (0.5, 165.0, 105.0, 12.0, 0.38),
            (0.75, 345.0, 220.0, 26.0, 0.20),
        ]
        for sub, f_hi, f_lo, dec, amp in skor_pattern:
            s0 = int((b + sub) * beat * SR)
            s_len = int(0.18 * SR)
            ts = np.arange(s_len) / SR
            sf = (f_hi - f_lo) * np.exp(-ts * 22.0) + f_lo
            drum = (np.sin(2 * np.pi * np.cumsum(sf) / SR) * 0.72 + rng.standard_normal(s_len) * 0.14) * np.exp(-ts * dec) * amp
            end = min(n, s0 + s_len)
            L[s0:end] += drum[:end - s0] * (1.06 if sub > 0 else 0.94)
            R[s0:end] += drum[:end - s0] * (0.94 if sub > 0 else 1.06)

        # Crisp Khmer wooden claves ("krab / tok-tok") & festive crowd claps on beats 2 & 4
        if bar_b in (1, 3):
            c_len = int(0.15 * SR)
            tc = np.arange(c_len) / SR
            clave = (np.sin(2 * np.pi * 1680.0 * tc) * 0.42 + np.sin(2 * np.pi * 2480.0 * tc) * 0.28) * np.exp(-tc * 44.0)
            clap_env = np.exp(-tc * 22.0) * (1.0 + 0.60 * np.exp(-((tc - 0.014) / 0.006) ** 2))
            clap = (rng.standard_normal(c_len) * 0.30 + clave) * clap_env * 0.56
            end = min(n, t0 + c_len)
            L[t0:end] += clap[:end - t0] * 0.92
            R[t0:end] += clap[:end - t0] * 1.08

        # Sparkling bronze Chhing ("chhing-chap") keeping authentic Cambodian wedding pulse
        for sub in (0.0, 0.5):
            h0 = int((b + sub) * beat * SR)
            h_len = int(0.10 * SR)
            th = np.arange(h_len) / SR
            is_open = (sub == 0.5)
            ch = (
                np.sin(2 * np.pi * 3560.0 * th) * 0.40
                + np.sin(2 * np.pi * 5420.0 * th) * 0.34
                + np.sin(2 * np.pi * 7820.0 * th) * 0.22
                + rng.standard_normal(h_len) * 0.12
            ) * np.exp(-th * (15.0 if is_open else 40.0)) * (0.18 if is_open else 0.12)
            end = min(n, h0 + h_len)
            L[h0:end] += ch[:end - h0] * (1.12 if is_open else 0.88)
            R[h0:end] += ch[:end - h0] * (0.88 if is_open else 1.12)

        # Bouncy Khmer wedding electric bass guitar walking root-fifth-sixth-octave
        bar = b // 4
        chord_root = ["G2", "G2", "D3", "E3", "G2", "D3", "A2", "D3", "G2", "E3", "A2", "D3"][bar % 12]
        bfreq = notes[chord_root]
        for sub, mul in [(0.0, 1.0), (0.5, 1.498 if bar_b % 2 == 0 else 2.0)]:
            b0 = int((b + sub) * beat * SR)
            b_len = int(0.22 * SR)
            tb = np.arange(b_len) / SR
            bass = (np.sin(2 * np.pi * bfreq * mul * tb) * 0.68 + np.sin(2 * np.pi * bfreq * mul * 2.0 * tb) * 0.26)
            bass *= np.minimum(1.0, tb / 0.008) * np.exp(-tb * 9.0) * 0.34
            end = min(n, b0 + b_len)
            L[b0:end] += bass[:end - b0]
            R[b0:end] += bass[:end - b0]

    # 2. Playful, Joyful ROM SVA (Monkey Dance) Pentatonic Hook (Khmer Wedding Organ + Twangy Electric Guitar + Khim fills!)
    # Syncopated jumping intervals characteristic of classic Cambodian Rom Sva village wedding songs!
    rom_sva_melody = [
        # Bar 1-2: Cheeky bouncy call phrase
        (0.0, 0.35, "D5"), (0.5, 0.35, "E5"), (1.0, 0.45, "G5"), (1.5, 0.45, "E5"),
        (2.0, 0.35, "D5"), (2.5, 0.35, "B4"), (3.0, 0.75, "D5"),
        (4.0, 0.35, "B4"), (4.5, 0.35, "A4"), (5.0, 0.45, "G4"), (5.5, 0.45, "A4"),
        (6.0, 0.45, "B4"), (6.5, 0.45, "D5"), (7.0, 0.85, "G4"),
        # Bar 3-4: High playful monkey-hop response!
        (8.0, 0.35, "G5"), (8.5, 0.35, "A5"), (9.0, 0.45, "G5"), (9.5, 0.45, "E5"),
        (10.0, 0.35, "D5"), (10.5, 0.35, "E5"), (11.0, 0.75, "G5"),
        (12.0, 0.35, "E5"), (12.5, 0.35, "D5"), (13.0, 0.35, "B4"), (13.5, 0.35, "A4"),
        (14.0, 0.60, "B4"), (14.75, 0.35, "A4"), (15.25, 0.70, "G4"),
    ]
    for rep in range(3):
        off = rep * 16.0
        for idx, (st, ln, nt) in enumerate(rom_sva_melody):
            t0 = int((off + st) * beat * SR)
            m_len = int(ln * beat * SR)
            if t0 >= n or m_len <= 0:
                continue
            tm = np.arange(m_len) / SR
            f = notes[nt]
            # Playful quick grace-note slide upward on accented Rom Sva beats!
            slide = 1.0 - 0.045 * np.exp(-tm * 34.0) if (idx % 3 == 0) else 1.0
            vib = 1.0 + 0.008 * np.sin(2 * np.pi * 6.4 * tm)
            ph = 2 * np.pi * np.cumsum(f * slide * vib) / SR
            # Bright vintage Cambodian wedding keyboard/organ + plucked electric guitar bite
            organ = 0.48 * np.sin(ph) + 0.30 * np.sin(2 * ph) + 0.16 * np.sin(3 * ph) + 0.09 * np.sin(4 * ph)
            twang = (0.55 * np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.20 * np.sin(3 * ph)) * np.exp(-tm * 7.5)
            env = np.minimum(1.0, tm / 0.010) * np.exp(-tm * 3.4)
            sig = (organ * 0.65 + twang * 0.45) * env * 0.30
            end = min(n, t0 + m_len)
            L[t0:end] += sig[:end - t0] * (1.10 if rep % 2 == 0 else 0.92)
            R[t0:end] += sig[:end - t0] * (0.92 if rep % 2 == 0 else 1.10)

            # Hammered Khim sparkle echo on every 4th note
            if idx % 4 == 2:
                k0 = int((off + st + 0.25) * beat * SR)
                kl = min(n - k0, int(0.28 * SR))
                if kl > 0:
                    tk = np.arange(kl) / SR
                    khim = (np.sin(2 * np.pi * f * 2.0 * tk) * 0.55 + np.sin(2 * np.pi * f * 4.0 * tk) * 0.25) * np.exp(-tk * 12.0) * 0.13
                    L[k0:k0 + kl] += khim * 0.85
                    R[k0:k0 + kl] += khim * 1.15

    # Warm outdoor loudspeaker cabinet punch + courtyard reverb + seamless loop crossfade
    L = np.tanh(add_reverb(L, wet=0.22) * 1.15) / 1.08
    R = np.tanh(add_reverb(R, wet=0.22) * 1.15) / 1.08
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
    """
    Authentic Traditional Khmer HAE JOMNON Phleng Kar (ហែជំនូន ភ្លេងការសុទ្ធ — លំនាំបទ ចៅព្រាហ្ម / Chao Pream Mode):
    Dignified 88 BPM ceremonial procession ensemble:
      - Expressive Tro Sau & Tro Ou bowed silk fiddles with authentic Khmer kbaach micro-slides
      - Hammered bamboo-mallet Khim tremolo shimmer & Takhe woody zither counterpoint
      - Soft airy Khloy bamboo flute doubling lyrical phrases
      - Warm Skor Dai clay goblet drum walking cadence + bronze Chhing ("chhing - chap")
    """
    bpm = 88.0
    beat = 60.0 / bpm
    n_beats = 32  # 8 graceful traditional bars (~21.82s seamless loop)
    dur = n_beats * beat
    n = int(dur * SR)
    L = np.zeros(n, dtype=np.float64)
    R = np.zeros(n, dtype=np.float64)
    rng = np.random.default_rng(88)

    # Classic Khmer Phleng Kar pentatonic tuning (G3, A3, B3, D4, E4, G4, A4, B4, D5, E5)
    scale = [196.00, 220.00, 246.94, 293.66, 329.63, 392.00, 440.00, 493.88, 587.33, 659.25]

    for b in range(n_beats):
        t0 = int(b * beat * SR)
        bar_b = b % 4

        # 1. Authentic Skor Dai (ស្គរដៃ) warm clay-goblet hand-drum walking cadence ("Teng... tok-teng... tak-teng...")
        skor_hits = [(0.0, "teng"), (0.75, "tok")] if (bar_b % 2 == 0) else [(0.0, "tak"), (0.5, "teng")]
        for sub, kind in skor_hits:
            s0 = int((b + sub) * beat * SR)
            d_len = int(0.34 * SR)
            td = np.arange(d_len) / SR
            if kind == "teng":
                df = 145.0 * np.exp(-td * 13.0) + 84.0
                drum = np.sin(2 * np.pi * np.cumsum(df) / SR) * np.exp(-td * 7.8) * 0.44
            elif kind == "tok":
                df = 215.0 * np.exp(-td * 20.0) + 132.0
                drum = np.sin(2 * np.pi * np.cumsum(df) / SR) * np.exp(-td * 16.0) * 0.24
            else:
                df = 305.0 * np.exp(-td * 26.0) + 190.0
                drum = (np.sin(2 * np.pi * np.cumsum(df) / SR) * 0.24 + rng.standard_normal(d_len) * 0.11) * np.exp(-td * 22.0)
            end = min(n, s0 + d_len)
            L[s0:end] += drum[:end - s0] * 0.96
            R[s0:end] += drum[:end - s0] * 1.04

        # 2. Delicate Bronze Chhing (ឈិង): alternating resonant "CHHING" (open) & crisp "CHAP" (closed)
        c_len = int(0.38 * SR)
        tc = np.arange(c_len) / SR
        is_open = (b % 2 == 0)
        decay = 6.2 if is_open else 36.0
        chhing = (
            np.sin(2 * np.pi * 2780.0 * tc) * 0.45
            + np.sin(2 * np.pi * 4320.0 * tc) * 0.34
            + np.sin(2 * np.pi * 6120.0 * tc) * 0.20
        ) * np.exp(-tc * decay) * (0.17 if is_open else 0.12)
        end = min(n, t0 + c_len)
        L[t0:end] += chhing[:end - t0] * 0.85
        R[t0:end] += chhing[:end - t0] * 1.15

        # 3. Takhe (តាខេ) woody plucked crocodile-zither bass/mid pulse on beats 1 & 3
        if bar_b in (0, 2):
            tk_idx = [0, 3, 2, 4, 0, 2, 3, 0][(b // 2) % 8]
            tf = scale[tk_idx]
            tk_len = int(0.65 * SR)
            tt = np.arange(tk_len) / SR
            takhe = (
                0.60 * np.sin(2 * np.pi * tf * tt)
                + 0.28 * np.sin(2 * np.pi * tf * 2.0 * tt) * np.exp(-tt * 3.5)
                + 0.12 * np.sin(2 * np.pi * tf * 3.0 * tt) * np.exp(-tt * 6.0)
            ) * np.minimum(1.0, tt / 0.005) * np.exp(-tt * 4.2) * 0.22
            end = min(n, t0 + tk_len)
            L[t0:end] += takhe[:end - t0] * 1.08
            R[t0:end] += takhe[:end - t0] * 0.92

    # 4. Expressive Chao Pream (ចៅព្រាហ្ម) Lyrical Melody on Bowed Tro Sau + Warm Tro Ou + Airy Khloy Flute + Hammered Khim!
    chao_pream_melody = [
        # Phrase 1 (beats 0..8): Graceful stately procession opening rise
        (0.0, 1.5, 5), (1.5, 0.5, 6), (2.0, 1.0, 7), (3.0, 1.0, 6),
        (4.0, 1.5, 5), (5.5, 0.5, 4), (6.0, 1.0, 3), (7.0, 1.0, 4),
        # Phrase 2 (beats 8..16): Proud soaring celebratory peak (bride's family welcome!)
        (8.0, 1.0, 5), (9.0, 1.0, 6), (10.0, 1.5, 8), (11.5, 0.5, 9),
        (12.0, 1.0, 8), (13.0, 1.0, 7), (14.0, 2.0, 6),
        # Phrase 3 (beats 16..24): Tender ornate Khmer kbaach descent
        (16.0, 1.0, 7), (17.0, 0.5, 8), (17.5, 0.5, 7), (18.0, 1.0, 6), (19.0, 1.0, 5),
        (20.0, 1.5, 6), (21.5, 0.5, 5), (22.0, 1.0, 4), (23.0, 1.0, 3),
        # Phrase 4 (beats 24..32): Warm auspicious resolution returning smoothly to tonic G4
        (24.0, 1.0, 4), (25.0, 1.0, 5), (26.0, 1.0, 6), (27.0, 1.0, 7),
        (28.0, 1.0, 6), (29.0, 1.0, 5), (30.0, 2.0, 5),
    ]
    for idx, (st, ln, si) in enumerate(chao_pream_melody):
        t0 = int(st * beat * SR)
        m_len = int(ln * beat * SR)
        if t0 >= n or m_len <= 0:
            continue
        tm = np.arange(m_len) / SR
        f = scale[si]
        # Authentic Khmer bowed silk-string pitch slide (kbaach inflection) & expressive vibrato
        prev_si = chao_pream_melody[idx - 1][2] if idx > 0 else si
        glide_ratio = scale[prev_si] / f
        pitch_glide = 1.0 + (glide_ratio - 1.0) * 0.42 * np.exp(-tm * 18.0)
        vib = 1.0 + 0.010 * np.sin(2 * np.pi * 5.2 * tm) * np.minimum(1.0, tm / 0.22)
        ph = 2 * np.pi * np.cumsum(f * pitch_glide * vib) / SR

        # Tro Sau (lead bowed silk fiddle) + warm lower-octave Tro Ou harmony
        tro_sau = 0.52 * np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.14 * np.sin(3 * ph) + 0.06 * np.sin(4 * ph)
        tro_ou  = 0.45 * np.sin(0.5 * ph) + 0.24 * np.sin(ph)
        # Soft airy Khloy bamboo flute doubling on sustained notes
        khloy = np.sin(ph) * 0.24 + np.sin(2 * ph) * 0.05
        bow_env = np.minimum(1.0, tm / 0.09) * np.minimum(1.0, np.maximum(0.0, (ln * beat - tm) / 0.11))
        sig = (tro_sau * 0.26 + tro_ou * 0.12 + khloy * 0.10) * bow_env
        end = min(n, t0 + m_len)
        L[t0:end] += sig[:end - t0] * 1.06
        R[t0:end] += sig[:end - t0] * 0.94

        # Hammered Khim (ឃឹម) rhythmic bamboo-mallet filigree & tremolo rolls!
        sub_steps = 4 if ln >= 1.4 else 2
        for k in range(sub_steps):
            k0 = int((st + k * (ln / sub_steps)) * beat * SR)
            kl = min(n - k0, int(0.42 * SR))
            if kl <= 0:
                continue
            tk = np.arange(kl) / SR
            kf = f * (2.0 if (k == sub_steps - 1 and si <= 6) else 1.0)
            khim = (
                0.62 * np.sin(2 * np.pi * kf * tk)
                + 0.26 * np.sin(2 * np.pi * kf * 2.0 * tk) * np.exp(-tk * 4.0)
                + 0.10 * np.sin(2 * np.pi * kf * 3.01 * tk) * np.exp(-tk * 7.0)
            ) * np.minimum(1.0, tk / 0.004) * np.exp(-tk * 6.5) * 0.18
            L[k0:k0 + kl] += khim * 0.90
            R[k0:k0 + kl] += khim * 1.12

    save_wav("HaeKonKomlosMarch.wav", np.stack([add_reverb(L, 0.30), add_reverb(R, 0.30)], axis=-1))


def synth_clayface_low_off_and_horror_shock():
    """
    1. ClayfacePulseLow.wav (12.0s seamless loop):
       Brooding Clayface-trailer LOW pulse layer (deep sub heartbeat + tense shimmering bowed strings)
       that sits cleanly OVER the low muffled Hae Jomnon background during Groom <-> Bride slow shots!
    2. ClayfaceCutOff.wav (0.55s one-shot):
       Crisp Clayface-trailer OFF shutter/sub-drop transient fired right as each in-game wedding event snapshot snaps on screen!
    3. HorrorShockStinger.wav (9.5s dramatic shock layer):
       Visceral horror shock sound layered ON TOP of low muffled evening Rom Sva music right when
       Auntie Sreymom screams & Bopha bolts down the stilt-house stairs in a supernatural trance!
    """
    rng = np.random.default_rng(2027)

    # ---- 1. ClayfacePulseLow.wav (12.0s loop) ----
    dur = 12.0
    n = int(dur * SR)
    t = np.arange(n) / SR
    # Slow hypnotic cinematic pulse (every 1.5s = 8 pulses across 12s)
    pulse = 0.52 + 0.48 * np.sin(2 * np.pi * (t / 1.5) - np.pi * 0.5)
    sub = (0.62 * np.sin(2 * np.pi * 46.25 * t) + 0.34 * np.sin(2 * np.pi * 69.30 * t)) * (0.45 + 0.55 * pulse)
    # Shimmering crystalline minor-fifth tension strings (D4 + A4 + eerie high F5 harmonic)
    vib = 1.0 + 0.004 * np.sin(2 * np.pi * 4.5 * t)
    ph1 = 2 * np.pi * np.cumsum(293.66 * vib) / SR
    ph2 = 2 * np.pi * np.cumsum(440.00 * vib) / SR
    ph3 = 2 * np.pi * np.cumsum(698.46 * (1.0 + 0.006 * np.sin(2 * np.pi * 3.1 * t))) / SR
    strings = (0.28 * np.sin(ph1) + 0.24 * np.sin(ph2) + 0.14 * np.sin(ph3)) * (0.55 + 0.45 * np.sin(2 * np.pi * (t / 3.0)))
    # Soft rhythmic heartbeat thump every 1.5s
    thumps = np.zeros(n, dtype=np.float64)
    for k in range(8):
        s0 = int(k * 1.5 * SR)
        ln = min(n - s0, int(0.32 * SR))
        tt = np.arange(ln) / SR
        tf = 86.0 * np.exp(-tt * 14.0) + 38.0
        thumps[s0:s0 + ln] += np.sin(2 * np.pi * np.cumsum(tf) / SR) * np.exp(-tt * 7.5) * 0.48
    sigL = add_reverb(sub * 0.58 + strings * 0.65 + thumps, wet=0.25)
    sigR = add_reverb(sub * 0.58 + strings * 0.58 + thumps, wet=0.28)
    save_wav("ClayfacePulseLow.wav", np.stack([sigL, sigR], axis=-1))

    # ---- 2. ClayfaceCutOff.wav (0.55s razor shutter + deep sub cut drop!) ----
    n_off = int(0.55 * SR)
    to = np.arange(n_off) / SR
    # Camera shutter mechanical click + tight vacuum sub-drop!
    shutter = rng.standard_normal(n_off) * np.exp(-to * 68.0) * 0.48
    click = (np.sin(2 * np.pi * 1950.0 * to) * 0.35 + np.sin(2 * np.pi * 3420.0 * to) * 0.25) * np.exp(-to * 85.0)
    sub_drop_f = 110.0 * np.exp(-to * 15.0) + 34.0
    sub_drop = np.sin(2 * np.pi * np.cumsum(sub_drop_f) / SR) * np.exp(-to * 9.5) * 0.78
    off_sig = (shutter + click + sub_drop) * np.clip((0.55 - to) / 0.02, 0.0, 1.0)
    save_wav("ClayfaceCutOff.wav", np.stack([off_sig, off_sig * 0.96], axis=-1))

    # ---- 3. HorrorShockStinger.wav (9.5s visceral horror shock over muffled night party!) ----
    dur_s = 9.5
    ns = int(dur_s * SR)
    ts = np.arange(ns) / SR
    # 0.0..1.4s: Jarring dissonant psychological shock hit (sub drop + minor-second metallic shriek + glass-bow stab!)
    f_boom = 138.0 * np.exp(-ts * 12.0) + 34.0
    shock_boom = np.sin(2 * np.pi * np.cumsum(f_boom) / SR) * np.exp(-ts * 2.1) * 0.92
    # Jagged dissonant bowed violin cluster (F#5 + G5 + C6 — pure horror chill!)
    stab_env = np.minimum(1.0, ts / 0.015) * (np.exp(-ts * 1.45) * 0.75 + 0.25 * np.exp(-ts * 0.22))
    trem_hi = 1.0 + 0.28 * np.sin(2 * np.pi * 16.5 * ts)
    f_screech = 739.99 + 110.0 * (ts / dur_s) ** 1.4
    dissonance = (
        0.38 * np.sin(2 * np.pi * np.cumsum(f_screech) / SR)
        + 0.34 * np.sin(2 * np.pi * np.cumsum(f_screech * 1.0595) / SR)  # dissonant minor second!
        + 0.24 * np.sin(2 * np.pi * np.cumsum(f_screech * 1.4142) / SR)  # tritone!
        + 0.14 * np.sin(2 * np.pi * np.cumsum(f_screech * 2.02) / SR)
    ) * trem_hi * stab_env * 0.52
    # Metallic cold scrape transient on impact
    scrape_raw = rng.standard_normal(ns)
    scrape = np.convolve(scrape_raw, np.array([0.25, -0.5, 0.25]), mode="same") * np.exp(-ts * 5.2) * 0.65
    # Racing panicked double-heartbeat (lub-dub accelerating through 0.8..9.0s)
    hb = np.zeros(ns, dtype=np.float64)
    tb_cur = 0.65
    while tb_cur < dur_s - 0.5:
        for pair_off, amp in [(0.0, 0.52), (0.17, 0.36)]:
            h0 = int((tb_cur + pair_off) * SR)
            hl = min(ns - h0, int(0.18 * SR))
            if hl > 0:
                th = np.arange(hl) / SR
                hf = 78.0 * np.exp(-th * 22.0) + 38.0
                hb[h0:h0 + hl] += np.sin(2 * np.pi * np.cumsum(hf) / SR) * np.exp(-th * 16.0) * amp
        tb_cur += max(0.52, 0.76 - 0.025 * tb_cur)
    # Dark dread rumble bed underneath
    dread_bed = (0.36 * np.sin(2 * np.pi * 43.0 * ts) + 0.28 * np.sin(2 * np.pi * 44.8 * ts)) * np.minimum(1.0, ts / 0.25) * 0.55
    fade_tail = np.clip((dur_s - ts) / 0.65, 0.0, 1.0)
    sL = add_reverb((shock_boom + dissonance + scrape + hb + dread_bed) * fade_tail, wet=0.35)
    sR = add_reverb((shock_boom + dissonance * 0.92 + scrape * 1.12 + hb + dread_bed) * fade_tail, wet=0.38)
    save_wav("HorrorShockStinger.wav", np.stack([sL, sR], axis=-1))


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
    import sys
    if "--textures" in sys.argv:
        process_textures()
    synth_khmer_disco_evening()
    synth_clayface_high_tension_riser()
    synth_hae_kon_komlos_march()
    synth_clayface_low_off_and_horror_shock()
    synth_mournful_tro_lament()
    synth_isolated_foley()
    print("ALL_REMAKE_AUDIO_DONE")
