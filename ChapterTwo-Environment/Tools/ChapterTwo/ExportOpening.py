"""Export the Windows -openingFilm run with existing Khmer takes and a separate preview mix."""
from pathlib import Path
import re
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[2]
FPS = 24
AUDIO = ROOT / "Assets/ChapterTwo/Resources/ChapterTwo/Audio"
FRAMES = ROOT / "Captures/OpeningFilm"
MOVIE = ROOT / "Review/ChapterTwo/The-Missing-Cousin-Opening.mp4"


def encode():
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        import imageio_ffmpeg
        ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()

    log = (ROOT / "Logs/opening-film.log").read_text(encoding="utf-8", errors="replace")
    end = re.search(r"OPENING_END (\d+)", log)
    if not end:
        raise RuntimeError("The opening capture hasn't reached the end of the briefing.")
    frames = int(end[1])
    if not all((FRAMES / f"{i:05}.jpg").is_file() for i in range(frames)):
        raise RuntimeError("The recorded frame sequence is incomplete.")
    duration = frames / FPS
    shots = {name: int(frame) / FPS for frame, name in re.findall(r"OPENING_SHOT (\d+) (\w+)", log)}
    voices = re.findall(r"OPENING_VOICE (\d+) (\w+)", log)
    if len(voices) != 35:
        raise RuntimeError(f"Expected 35 opening dialogue cues, found {len(voices)}.")

    command = [ffmpeg, "-v", "error", "-y", "-framerate", str(FPS), "-i", str(FRAMES / "%05d.jpg")]
    filters = []

    def add(path, start, gain, loop=False, stop=None):
        idx = len(filters) + 1
        if loop:
            command.extend(["-stream_loop", "-1", "-t", str((stop or duration)-start)])
        command.extend(["-i", str(path)])
        delay = round(start * 1000)
        filters.append(f"[{idx}:a]aresample=48000,volume={gain},adelay={delay}:all=1[a{idx}]")

    for frame, name in voices:
        take = AUDIO / "Voices/HumanOverrides" / (name + ".wav")
        if not take.is_file():
            take = AUDIO / "Voices" / take.name
        add(take, int(frame) / FPS, .95)

    def cue(name, start, gain, loop=False, stop=None):
        add(AUDIO / "Cinematic" / (name + ".wav"), start, gain, loop, stop)

    cue("OfficeAmbienceLoop", 0, .20, True, shots["26G_DriverCabin"])
    cue("KeyboardTypingSave", shots["01_FamilyPrint"] + 4.26, .31)
    cue("ChapterTwoMysteryScore", shots["06_Overheard"], .16, True)
    cue("PhoneDialAndConnect", shots["14_Dial"]+1.22, .31)
    cue("CarDrivingHighwayLoop", shots["26G_DriverCabin"], .34, True)
    cue("PhoneHangupBeep", shots["26_HangUp"], .27)
    for start, stop, pace in [
        ("00B_Arrivals", "01_FamilyPrint", .55), ("04_CrossOffice", "05_Spoon", .52),
        ("07B_ApproachCoworkers", "MC_Off11", .53), ("09_WalkAwayPhone", "14_Dial", .43),
        ("15_Ring", "MC_Call04", .56), ("26B_DirectorOffice", "MC_Mgr1", .56)
    ]:
        length = shots[stop]-shots[start]
        for n in range(int(length / pace)):
            t = (n+.62)*pace
            surface = "Tile" if start=="00B_Arrivals" or (start=="04_CrossOffice" and .39<t/length<.65) else "Planks"
            add(AUDIO / "Foley" / f"{surface}{n%4}.wav", shots[start]+t, .24)
    mix = "".join(f"[a{i+1}]" for i in range(len(filters)))
    mix += f"amix=inputs={len(filters)}:normalize=0,alimiter=limit=.94:latency=1,afade=t=out:st={duration-1}:d=1[mix]"
    filters.append(mix)
    # Offscreen rendering omits the player's GUI layer. Match the location transitions.
    transitions = ""
    for shot in ("01_FamilyPrint", "26B_DirectorOffice", "26G_DriverCabin"):
        cut = shots[shot]
        transitions += f"fade=t=out:st={cut-.43}:d=0.43:enable='lt(t,{cut})',"
        transitions += f"fade=t=in:st={cut}:d=0.53:enable='gte(t,{cut})',"
    filters.append(f"[0:v]{transitions}drawbox=0:0:iw:26:black:t=fill,drawbox=0:ih-26:iw:26:black:t=fill,"
                   f"fade=t=in:d=0.8,fade=t=out:st={duration-.7}:d=0.7[v]")
    MOVIE.parent.mkdir(parents=True, exist_ok=True)
    command.extend(["-filter_complex", ";".join(filters), "-map", "[v]", "-map", "[mix]",
                    "-t", str(duration), "-c:v", "libx264", "-crf", "17", "-preset", "veryfast",
                    "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart", str(MOVIE)])
    subprocess.run(command, check=True)
    print(f"{MOVIE}   {frames} frames   {duration:.2f}s   {len(voices)} dialogue cues")


if __name__ == "__main__":
    encode()
