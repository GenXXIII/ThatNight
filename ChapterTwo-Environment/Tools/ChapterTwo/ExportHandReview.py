"""Cut the full-speed hand actions from the two Windows capture logs."""
from pathlib import Path
import re
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[2]
FPS = 24


def export():
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        import imageio_ffmpeg
        ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()

    opening = (ROOT / "Logs/opening-film.log").read_text(encoding="utf-8", errors="replace")
    review = (ROOT / "Logs/review-chapter2.log").read_text(encoding="utf-8", errors="replace")
    if "OPENING_END" not in opening or "ROOTS finished" not in review:
        raise RuntimeError("Finish the opening and the chapter review with -ReviewInserts first.")
    shots = {name: int(frame) for frame, name in re.findall(r"OPENING_SHOT (\d+) (\w+)", opening)}
    inserts = {name: int(count) for name, count in re.findall(r"REVIEW_INSERT (\w+) (\d+)", review)}
    parts = [
        ("OpeningFilm", shots["01_DeskPOV"] + 35, shots["02_CaseLog"]),
        ("OpeningFilm", shots["05_TakeCup"], shots["MC_Off05"]),
        ("ReviewDial", 0, inserts["ReviewDial"]),
        ("OpeningFilm", shots["26G_DriverCabin"], shots["26H_Overhead"]),
        ("OpeningFilm", shots["26J_Offer"], shots["MC_PorchThanks"]),
    ]
    for action in ("Equipment", "ReachLetter", "ReachEntrance", "ReachCase",
                   "ReachBedroom", "ReachMirror", "ReachJournal", "Offering"):
        name = "Review" + action
        parts.append((name, 0, inserts[name]))

    # Feed complete, verified JPEGs in order. Do not reuse any stale tail frames
    # left by a longer recording or speed up the normal interaction timing.
    movie = ROOT / "Review/ChapterTwo/First-Person-Hand-Motion.mp4"
    movie.parent.mkdir(parents=True, exist_ok=True)
    files = [ROOT / "Captures" / folder / f"{n:05}.jpg"
             for folder, first, last in parts for n in range(first, last)]
    for path in files:
        if not path.is_file():
            raise FileNotFoundError(path)
    pending = movie.with_suffix(".partial.mp4")
    args = [ffmpeg, "-v", "error", "-y", "-f", "image2pipe", "-framerate", str(FPS),
            "-c:v", "mjpeg", "-i", "-", "-vf", "scale=in_range=pc:out_range=tv,format=yuv420p",
            "-c:v", "libx264", "-preset", "veryfast", "-crf", "16", "-movflags", "+faststart", str(pending)]
    with subprocess.Popen(args, stdin=subprocess.PIPE) as encoder:
        for frame in files:
            encoder.stdin.write(frame.read_bytes())
        encoder.stdin.close()
        if encoder.wait():
            raise RuntimeError("Failed to encode hand motion review")
    pixels = subprocess.check_output([ffmpeg, "-v", "error", "-xerror", "-i", str(pending),
                                      "-vf", "scale=4:4,format=gray", "-f", "rawvideo", "-"])
    if len(pixels) != len(files) * 16:
        raise RuntimeError("Incomplete hand review")
    pending.replace(movie)
    print(f"{movie}   {len(files)} frames   {len(files)/FPS:.2f}s")


if __name__ == "__main__":
    export()
