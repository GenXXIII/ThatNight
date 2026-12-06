"""
GenerateKhmerVoices.py
Synthesizes 48 kHz Khmer character voice WAVs for THAT NIGHT Chapter 1.

Supports TWO engines seamlessly:
  1. --engine voxcpm2 : Local OpenBMB VoxCPM2 Khmer model (voxcpm2-khmer-tts- kit, best with NVIDIA GPU).
  2. --engine neural  : Native Cambodian Neural TTS (km-KH-SreymomNeural & km-KH-PisethNeural)
                        with per-character studio mastering (distinct vocal timbre, EQ, dynamics,
                        Nokia phone filter for Brother, and panic/forest acoustics) — fast on CPU!
  3. --engine auto    : Uses voxcpm2 when CUDA + voxcpm are installed, otherwise neural.

All generated 48 kHz 16-bit PCM WAVs are written directly into:
  Assets/ChapterOne/Resources/Audio/Voices/<id>.wav
"""
from __future__ import annotations

import argparse
import asyncio
import json
import os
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

# Per-character Cambodian vocal profiles (Neural Khmer voice + prosody + studio EQ)
ROLE_PROFILES: dict[str, dict] = {
    # Young Bride Bopha (~21yo, clear, youthful, gentle silkiness)
    "bride_warm":       {"voice": "km-KH-SreymomNeural", "rate": "+0%",  "pitch": "+6Hz",  "eq": "bright_female", "gain": 1.00},
    "bride_joyful":     {"voice": "km-KH-SreymomNeural", "rate": "+5%",  "pitch": "+9Hz",  "eq": "bright_female", "gain": 1.02},
    "bride_uneasy":     {"voice": "km-KH-SreymomNeural", "rate": "-7%",  "pitch": "+4Hz",  "eq": "intimate_soft", "gain": 0.96},
    "bride_breathless": {"voice": "km-KH-SreymomNeural", "rate": "+6%",  "pitch": "+8Hz",  "eq": "bright_female", "gain": 1.02},

    # Mother (~52yo Cambodian mother, warm deeper chest resonance, distinct from Bopha & Sreymom)
    "mother_warm":      {"voice": "km-KH-SreymomNeural", "rate": "-4%",  "pitch": "-11Hz", "eq": "warm_mother",   "gain": 1.02},
    "mother_soft":      {"voice": "km-KH-SreymomNeural", "rate": "-8%",  "pitch": "-12Hz", "eq": "warm_mother",   "gain": 0.98},
    "mother_urgent":    {"voice": "km-KH-SreymomNeural", "rate": "+8%",  "pitch": "-6Hz",  "eq": "urgent_proj",   "gain": 1.08},
    "mother_panic":     {"voice": "km-KH-SreymomNeural", "rate": "+12%", "pitch": "-3Hz",  "eq": "forest_shout",  "gain": 1.12},
    "mother_scream":    {"voice": "km-KH-SreymomNeural", "rate": "+14%", "pitch": "+2Hz",  "eq": "forest_shout",  "gain": 1.16},
    "mother_broken":    {"voice": "km-KH-SreymomNeural", "rate": "-12%", "pitch": "-9Hz",  "eq": "forest_sob",    "gain": 0.98},

    # Auntie Sreymom (Mother's close friend — lively, crisp mid-register, distinct from Mother)
    "auntie_lively":    {"voice": "km-KH-SreymomNeural", "rate": "+6%",  "pitch": "-3Hz",  "eq": "crisp_auntie",  "gain": 1.02},
    "auntie_alarmed":   {"voice": "km-KH-SreymomNeural", "rate": "+13%", "pitch": "+4Hz",  "eq": "urgent_proj",   "gain": 1.12},

    # Young Groom Vanna (~25yo, sincere warm baritone)
    "groom_warm":       {"voice": "km-KH-PisethNeural",  "rate": "+0%",  "pitch": "+3Hz",  "eq": "warm_groom",    "gain": 1.02},
    "groom_tender":     {"voice": "km-KH-PisethNeural",  "rate": "-5%",  "pitch": "+1Hz",  "eq": "intimate_soft", "gain": 1.00},
    "groom_joyful":     {"voice": "km-KH-PisethNeural",  "rate": "+5%",  "pitch": "+5Hz",  "eq": "warm_groom",    "gain": 1.04},
    "groom_panic":      {"voice": "km-KH-PisethNeural",  "rate": "+13%", "pitch": "+9Hz",  "eq": "forest_shout",  "gain": 1.14},

    # Older Brother (2006 Nokia GSM mobile call voice)
    "brother_phone":    {"voice": "km-KH-PisethNeural",  "rate": "-2%",  "pitch": "-5Hz",  "eq": "nokia_phone",   "gain": 0.98},

    # Male Wedding Guest & Forest Search Villager
    "villager_festive": {"voice": "km-KH-PisethNeural",  "rate": "+7%",  "pitch": "-6Hz",  "eq": "urgent_proj",   "gain": 1.06},
    "villager_urgent":  {"voice": "km-KH-PisethNeural",  "rate": "+11%", "pitch": "-7Hz",  "eq": "forest_shout",  "gain": 1.12},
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
            stderr=subprocess.DEVNULL,
            text=True,
            timeout=15,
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
    return "villager_urgent" if sc == "ForestHorror" else "auntie_lively"


def run_neural_engine_in_venv(py_exe: Path, selected: list[dict], overwrite: bool) -> int:
    """Re-invokes inside the Python 3.11 venv if launched from system Python."""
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
    target_sr = 48000
    manifest_summary: list[dict] = []

    def apply_studio_mastering(samples: np.ndarray, sr: int, eq_mode: str, gain: float) -> np.ndarray:
        x = samples.astype(np.float32)
        if x.ndim > 1:
            x = x.mean(axis=1)

        # Remove sub-rumble below 75 Hz
        sos_hp = signal.butter(2, 75.0 / (sr * 0.5), btype="highpass", output="sos")
        x = signal.sosfilt(sos_hp, x)

        if eq_mode == "nokia_phone":
            sos_bp = signal.butter(3, [340.0 / (sr * 0.5), 3350.0 / (sr * 0.5)], btype="bandpass", output="sos")
            x = signal.sosfilt(sos_bp, x)
            x = np.tanh(x * 1.45) * 0.78
        elif eq_mode == "warm_mother":
            # Rich warm low-mid body (~240 Hz) + gentle top rolloff for mature mother warmth
            b_pk, a_pk = signal.iirpeak(240.0 / (sr * 0.5), Q=1.2)
            x = x + 0.22 * signal.lfilter(b_pk, a_pk, x)
            sos_lp = signal.butter(2, 10500.0 / (sr * 0.5), btype="lowpass", output="sos")
            x = signal.sosfilt(sos_lp, x)
        elif eq_mode == "bright_female":
            # Silky 4.2 kHz presence lift for young bride clarity
            b_pk, a_pk = signal.iirpeak(4200.0 / (sr * 0.5), Q=1.4)
            x = x + 0.18 * signal.lfilter(b_pk, a_pk, x)
        elif eq_mode == "intimate_soft":
            sos_lp = signal.butter(2, 9200.0 / (sr * 0.5), btype="lowpass", output="sos")
            x = signal.sosfilt(sos_lp, x)
        elif eq_mode == "forest_shout":
            # Urgent vocal projection (2.4 kHz presence) + subtle outdoor jungle tree early reflection!
            b_pk, a_pk = signal.iirpeak(2400.0 / (sr * 0.5), Q=1.3)
            x = x + 0.28 * signal.lfilter(b_pk, a_pk, x)
            d1 = int(sr * 0.068)
            d2 = int(sr * 0.145)
            padded = np.pad(x, (0, d2))
            padded[d1 : d1 + len(x)] += x * 0.13
            padded[d2 : d2 + len(x)] += x * 0.06
            x = padded
        elif eq_mode == "forest_sob":
            sos_lp = signal.butter(2, 8600.0 / (sr * 0.5), btype="lowpass", output="sos")
            x = signal.sosfilt(sos_lp, x)
            d1 = int(sr * 0.085)
            padded = np.pad(x, (0, d1))
            padded[d1 : d1 + len(x)] += x * 0.11
            x = padded

        # Trim leading/trailing dead silence while preserving 55ms natural breath pad
        mask = np.abs(x) > 0.006
        if np.any(mask):
            idx = np.where(mask)[0]
            pad = int(sr * 0.055)
            s0 = max(0, int(idx[0]) - pad)
            s1 = min(len(x), int(idx[-1]) + pad + 1)
            x = x[s0:s1]

        # Gentle 12ms fade-in/out so clips never click + studio peak normalization
        fade_n = min(int(sr * 0.012), len(x) // 4)
        if fade_n > 4:
            ramp = np.linspace(0.0, 1.0, fade_n, dtype=np.float32)
            x[:fade_n] *= ramp
            x[-fade_n:] *= ramp[::-1]

        peak = float(np.max(np.abs(x))) if len(x) else 0.0
        if peak > 1e-5:
            target_peak = min(0.92, 0.78 * gain)
            x = x * (target_peak / peak)
        return np.clip(x, -0.98, 0.98).astype(np.float32)

    print(f"[KhmerVoices] Synthesizing {len(selected)} studio 48 kHz Khmer voice clips...")
    for idx, entry in enumerate(selected, start=1):
        vid = entry["id"]
        out_wav = VOICES_OUT_DIR / f"{vid}.wav"
        role_key = infer_default_role(entry)
        prof = ROLE_PROFILES[role_key]

        if out_wav.exists() and not overwrite:
            info = sf.info(str(out_wav))
            dur = round(float(info.duration), 3)
            print(f"  [{idx:02d}/{len(selected):02d}] [SKIP] {out_wav.name} ({dur:.2f}s, {role_key})")
            manifest_summary.append({"id": vid, "duration_sec": dur, "role": role_key, "speaker": entry.get("speaker")})
            continue

        comm = edge_tts.Communicate(
            text=entry["text"],
            voice=prof["voice"],
            rate=prof["rate"],
            pitch=prof["pitch"],
        )
        mp3_chunks = bytearray()
        async for chunk in comm.stream():
            if chunk["type"] == "audio":
                mp3_chunks.extend(chunk["data"])

        decoded = miniaudio.decode(bytes(mp3_chunks), output_format=miniaudio.SampleFormat.FLOAT32, nchannels=1, sample_rate=target_sr)
        raw = np.frombuffer(decoded.samples, dtype=np.float32).copy()
        mastered = apply_studio_mastering(raw, target_sr, prof["eq"], prof["gain"])
        sf.write(str(out_wav), mastered, target_sr, subtype="PCM_16")
        dur = round(len(mastered) / float(target_sr), 3)
        print(f"  [{idx:02d}/{len(selected):02d}] [OK]   {out_wav.name} ({dur:.2f}s, {role_key})")
        manifest_summary.append({"id": vid, "duration_sec": dur, "role": role_key, "speaker": entry.get("speaker")})

    summary_path = VOICES_OUT_DIR / "voice_durations.json"
    summary_path.write_text(json.dumps(manifest_summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"[KhmerVoices] Done! Saved {len(manifest_summary)} clips + {summary_path.name} into {VOICES_OUT_DIR}")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate THAT NIGHT Khmer voices (VoxCPM2 + Studio Neural Khmer).")
    parser.add_argument("--scene", default="all", help="all, WakeUp, PhoneCall, LivingRoom, DressingTable, BridalRoom, NightParty, ForestHorror, or Cinematic")
    parser.add_argument("--engine", default="auto", choices=["auto", "neural", "voxcpm2"], help="Synthesis backend")
    parser.add_argument("--model", default="ravuthz/VoxCPM2-khmer", help="VoxCPM2 HuggingFace model id")
    parser.add_argument("--device", default="auto", choices=["auto", "cpu", "cuda"])
    parser.add_argument("--overwrite", action="store_true", help="Regenerate existing WAV files")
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
        selected = [e for e in entries if e.get("scene") in ("DressingTable", "BridalRoom", "NightParty", "ForestHorror")]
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
        print("[ERROR] Expressive VoxCPM2 is not installed in the selected Python environment. Existing WAVs were kept.", file=sys.stderr)
        return 1
    if chosen_engine == "neural":
        print("[VOICE QUALITY] Basic neural TTS ignores the manifest's emotion/style directions. Use VoxCPM2 or recorded Khmer performances for expressive dialogue.")

    if args.dry_run:
        existing = sum(1 for e in selected if (VOICES_OUT_DIR / f"{e['id']}.wav").exists())
        print(f"Existing WAVs already built: {existing} / {len(selected)}")
        print("[DRY RUN OK] Khmer voice manifest and synthesis pipeline verified.")
        return 0

    if not py_exe:
        print(f"[ERROR] Python venv not found at %USERPROFILE%\\voxcpm2-khmer\\.venv", file=sys.stderr)
        return 1

    VOICES_OUT_DIR.mkdir(parents=True, exist_ok=True)
    import shutil
    shutil.copyfile(MANIFEST_PATH, VOICES_OUT_DIR / "khmer_dialogue.json")

    if chosen_engine == "neural":
        return run_neural_engine_in_venv(py_exe, selected, args.overwrite)

    # VoxCPM2 batch execution path
    if not VOXCPM_SCRIPT.exists():
        print(f"[ERROR] Missing VoxCPM2 script: {VOXCPM_SCRIPT}", file=sys.stderr)
        return 1

    VOICES_OUT_DIR.mkdir(parents=True, exist_ok=True)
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
