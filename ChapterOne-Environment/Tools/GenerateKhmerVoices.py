"""
GenerateKhmerVoices.py
Batch-generates 48 kHz Khmer voice WAV clips for THAT NIGHT Chapter 1 using
the local open-source VoxCPM2 Khmer TTS kit (voxcpm2-khmer-tts-).

Output clips are written directly into:
  Assets/ChapterOne/Resources/Audio/Voices/<id>.wav
so Unity automatically loads and plays them during gameplay & the opening cinematic.

Usage examples:
  python Tools/GenerateKhmerVoices.py --dry-run
  python Tools/GenerateKhmerVoices.py --scene ForestHorror
  python Tools/GenerateKhmerVoices.py --scene all --model ravuthz/VoxCPM2-khmer
"""
from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT_DIR = Path(__file__).resolve().parents[2]  # d:\Coding\Games\ThatNight
UNITY_PROJECT_DIR = Path(__file__).resolve().parents[1]  # ChapterOne-Environment
MANIFEST_PATH = Path(__file__).resolve().parent / "KhmerVoiceDialogue.json"
VOXCPM_REPO_DIR = ROOT_DIR / "voxcpm2-khmer-tts-"
VOXCPM_SCRIPT = VOXCPM_REPO_DIR / "scripts" / "khmer_tts.py"
VOICES_OUT_DIR = UNITY_PROJECT_DIR / "Assets" / "ChapterOne" / "Resources" / "Audio" / "Voices"


def find_voxcpm_python() -> Path | None:
    user_profile = os.environ.get("USERPROFILE") or str(Path.home())
    candidates = [
        Path(user_profile) / "voxcpm2-khmer" / ".venv" / "Scripts" / "python.exe",
        VOXCPM_REPO_DIR / ".venv" / "Scripts" / "python.exe",
    ]
    for c in candidates:
        if c.exists():
            return c
    return None


def detect_has_cuda(py_exe: Path) -> bool:
    try:
        out = subprocess.check_output(
            [str(py_exe), "-c", "import torch; print('1' if torch.cuda.is_available() else '0')"],
            stderr=subprocess.DEVNULL,
            text=True,
            timeout=15,
        ).strip()
        return out == "1"
    except Exception:
        return False


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate THAT NIGHT Khmer voices via local VoxCPM2.")
    parser.add_argument(
        "--scene",
        default="all",
        help="Filter by scene: all, WakeUp, PhoneCall, LivingRoom, DressingTable, BridalRoom, NightParty, ForestHorror, or Cinematic (BridalRoom+NightParty+ForestHorror)",
    )
    parser.add_argument(
        "--model",
        default="ravuthz/VoxCPM2-khmer",
        help="HuggingFace/ModelScope model id (default: ravuthz/VoxCPM2-khmer)",
    )
    parser.add_argument(
        "--device",
        default="auto",
        choices=["auto", "cpu", "cuda"],
        help="Inference device (auto selects cpu without compile optimization if no NVIDIA GPU)",
    )
    parser.add_argument("--overwrite", action="store_true", help="Regenerate existing WAV files")
    parser.add_argument("--dry-run", action="store_true", help="Validate manifest and environment without synthesizing")
    args = parser.parse_args()

    if not MANIFEST_PATH.exists():
        print(f"[ERROR] Missing manifest: {MANIFEST_PATH}", file=sys.stderr)
        return 1
    if not VOXCPM_SCRIPT.exists():
        print(f"[ERROR] Missing VoxCPM2 script: {VOXCPM_SCRIPT}", file=sys.stderr)
        return 1

    entries = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    if args.scene.lower() == "all":
        selected = entries
    elif args.scene.lower() == "cinematic":
        selected = [e for e in entries if e.get("scene") in ("BridalRoom", "NightParty", "ForestHorror")]
    else:
        wanted = {s.strip().lower() for s in args.scene.split(",")}
        selected = [e for e in entries if str(e.get("scene", "")).lower() in wanted]

    if not selected:
        print(f"[ERROR] No dialogue entries matched --scene {args.scene}", file=sys.stderr)
        return 1

    py_exe = find_voxcpm_python()
    print(f"Manifest entries selected : {len(selected)} / {len(entries)} (scene={args.scene})")
    print(f"VoxCPM2 script            : {VOXCPM_SCRIPT}")
    print(f"VoxCPM2 Python venv       : {py_exe if py_exe else 'NOT FOUND'}")
    print(f"Output directory          : {VOICES_OUT_DIR}")

    if args.dry_run:
        existing = sum(1 for e in selected if (VOICES_OUT_DIR / f"{e['id']}.wav").exists())
        print(f"Existing WAVs already built: {existing} / {len(selected)}")
        print("[DRY RUN OK] Khmer voice manifest and VoxCPM2 bridge verified.")
        return 0

    if not py_exe:
        print(
            "[ERROR] VoxCPM2 environment not found. Run:\n"
            f'  powershell -ExecutionPolicy Bypass -File "{VOXCPM_REPO_DIR}\\scripts\\install_voxcpm2.ps1" -CpuOnly',
            file=sys.stderr,
        )
        return 1

    VOICES_OUT_DIR.mkdir(parents=True, exist_ok=True)
    device = args.device
    use_no_optimize = False
    if device == "auto":
        if detect_has_cuda(py_exe):
            device = "cuda"
        else:
            device = "cpu"
            use_no_optimize = True
    elif device == "cpu":
        use_no_optimize = True

    # Build clean VoxCPM2 batch JSON payload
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
        cmd = [
            str(py_exe),
            str(VOXCPM_SCRIPT),
            "--batch-json",
            str(batch_json_path),
            "--output-dir",
            str(VOICES_OUT_DIR),
            "--model",
            args.model,
            "--device",
            device,
        ]
        if use_no_optimize:
            cmd.append("--no-optimize")
        if args.overwrite:
            cmd.append("--overwrite")

        print(f"Launching VoxCPM2 ({args.model}, device={device}) for {len(batch_items)} Khmer lines...")
        return subprocess.call(cmd)
    finally:
        try:
            batch_json_path.unlink(missing_ok=True)
        except OSError:
            pass


if __name__ == "__main__":
    raise SystemExit(main())
