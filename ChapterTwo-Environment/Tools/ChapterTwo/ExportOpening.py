"""Export the Windows -openingFilm run with existing Khmer takes and a separate preview mix."""
from pathlib import Path
import re
import argparse
import json
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[2]
FPS = 24
AUDIO = ROOT / "Assets/ChapterTwo/Resources/ChapterTwo/Audio"
FRAMES = ROOT / "Captures/OpeningFilm"
MOVIE = ROOT / "Review/ChapterTwo/The-Missing-Cousin-Opening.mp4"


def long_subtitles(voices, shots):
    """Give long bilingual lines their own lower band in the recorded preview."""
    lines = {x["id"]: x for x in json.loads((AUDIO / "Voices/khmer_dialogue_ch2.json").read_text(encoding="utf-8"))}
    script = """[Script Info]
ScriptType: v4.00+
PlayResX: 1024
PlayResY: 576
WrapStyle: 0
[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Khmer,Noto Sans Khmer,24,&H00DEEEFF,&H00FFFFFF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,2,36,36,51,1
Style: English,Arial,17,&H00FFFFFF,&H00FFFFFF,&H00000000,&H00000000,0,0,0,0,100,100,0,0,1,0,0,8,36,36,530,1
[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
    def stamp(t):
        cs = int(t * 100)
        return f"0:{cs//6000:02}:{cs//100%60:02}.{cs%100:02}"
    for frame, name in voices:
        line = lines[name]
        if len(line["text"]) < 76 and len(line["english"]) < 115:
            continue
        start = int(frame) / FPS
        stop = min(t for t in shots.values() if t > start)
        interval = f"{stamp(start)},{stamp(stop)}"
        speaker = {"Protagonist": "Opharn", "Coworker1": "Dara", "Coworker2": "Srey Mom"}.get(line["speaker"], line["speaker"])
        bg = r"{\an7\pos(0,0)\1c&H14100D&\p1}m 0 470 l 1024 470 1024 576 0 576"
        script += f"Dialogue: 0,{interval},English,,0,0,0,,{bg}\n"
        script += f"Dialogue: 1,{interval},Khmer,,0,0,0,,{line['text']}\n"
        script += f"Dialogue: 1,{interval},English,,0,0,0,,{speaker}: {line['english']}\n"
    (ROOT / "Logs/OpeningLines.ass").write_text(script, encoding="utf-8")


def encode(review_inserts=False):
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        import imageio_ffmpeg
        ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()

    log = (ROOT / "Logs/opening-film.log").read_text(encoding="utf-8", errors="replace")
    end = re.search(r"OPENING_END (\d+)", log)
    if not end:
        raise RuntimeError("The opening capture hasn't reached the end of the visit.")
    frames = int(end[1])
    if not all((FRAMES / f"{i:05}.jpg").is_file() for i in range(frames)):
        raise RuntimeError("The recorded frame sequence is incomplete.")
    duration = frames / FPS
    shots = {name: int(frame) / FPS for frame, name in re.findall(r"OPENING_SHOT (\d+) (\w+)", log)}
    voices = re.findall(r"OPENING_VOICE (\d+) (\w+)", log)
    expected = (["MC_Desk"] + [f"MC_Off{i:02}" for i in range(1, 19)]
                + [f"MC_Call{i:02}" for i in range(1, 13)]
                + [f"MC_Porch{i}" for i in range(1, 6)] + ["MC_PorchWait", "MC_Porch6_Incense", "MC_PorchThanks"])
    if [name for _, name in voices] != expected:
        raise RuntimeError("The opening dialogue is incomplete or out of order.")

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

    cue("OfficeAmbienceLoop", 0, .20, True, shots["26F_HighwayExterior"])
    cue("KeyboardTypingSave", shots["01_DeskPOV"] + 2.36, .31)
    cue("ChapterTwoMysteryScore", shots["06_Overheard"], .16, True)
    cue("PhoneDialAndConnect", shots["14_Dial"] + 1.22, .31)
    cue("CarDrivingHighwayLoop", shots["26F_HighwayExterior"], .34, True, shots["26I_ArrivalDriver"])
    cue("CarDirtRoadAndStop", shots["26I_ArrivalDriver"], .44)
    cue("CarDoorExit", shots["26I_Homestead"], .36)
    cue("WeddingArrivalEerieWind", shots["26I_Homestead"], .17, True)
    cue("PhoneHangupBeep", shots["26_HangUp"], .27)
    for start, stop, pace, surface in [
        ("00_InvestigationBuilding", "01_DeskPOV", .60, "Tile"),
        ("07B_ApproachCoworkers", "MC_Off11", .53, "Planks"),
        ("26J_ApproachAunt", "MC_Porch1", .51, "Dirt"),
        ("26J_ToStairs", "26J_Climb", .53, "Dirt"),
        ("26J_Climb", "26J_FetchIncense", .48, "Planks"),
        ("26J_Return", "26J_Carry", .48, "Planks"),
        ("26J_Carry", "26J_Offer", .55, "Dirt"),
    ]:
        length = shots[stop] - shots[start]
        for n in range(int(length / pace)):
            t = (n + .62) * pace
            add(AUDIO / "Foley" / f"{surface}{n%4}.wav", shots[start] + t, .24)
    mix = "".join(f"[a{i+1}]" for i in range(len(filters)))
    mix += f"amix=inputs={len(filters)}:normalize=0,alimiter=limit=.94:latency=1,afade=t=out:st={duration-1}:d=1[mix]"
    filters.append(mix)
    # The offscreen camera records subtitles but can omit the GUI fade on D3D11.
    # Pin each black hold to the first frame of its destination, independent of voice length.
    long_subtitles(voices, shots)
    convert = "scale=in_range=pc:out_range=tv,format=yuv420p,setparams=range=limited"
    video = ["ass=Logs/OpeningLines.ass", "fade=in:s=0:n=18"]
    for name, hold in [("01_DeskPOV", 0), ("05_TakeCup", 48), ("14_Dial", 24),
                       ("26F_HighwayExterior", 0), ("26I_ArrivalDriver", 0), ("26I_Homestead", 0)]:
        cut = round(shots[name] * FPS)
        start = cut - hold
        video.append(f"fade=out:s={start-10}:n=10:enable='lt(n,{start})'")
        if hold:
            video.append(f"drawbox=0:0:iw:ih:black:t=fill:enable='between(n,{start},{cut-1})'")
        video.append(f"fade=in:s={cut-1}:n=13:enable='gte(n,{cut})'")
    video.append(f"fade=out:s={frames-25}:n=24")
    filters.append(f"[0:v]{convert}[main]")
    picture = "[main]"
    if review_inserts:
        review = (ROOT / "Logs/review-chapter2.log").read_text(encoding="utf-8", errors="replace")
        inserts = {k: int(n) for k, n in re.findall(r"REVIEW_INSERT (\w+) (\d+)", review)}
        dial = round(shots["14_Dial"] * FPS)
        ring = round(shots["15_Ring"] * FPS)
        if inserts.get("ReviewDial") != ring - dial or not inserts.get("ReviewOffering"):
            raise RuntimeError("Run ReviewChapterTwo.ps1 -ReviewInserts and check the shot lengths.")
        index = command.count("-i")
        command.extend(["-framerate", str(FPS), "-i", str(FRAMES.parent / "ReviewDial/%05d.jpg")])
        filters.append(f"[{index}:v]{convert},setpts=PTS+{dial}/{FPS}/TB[tap]")
        filters.append(f"[main][tap]overlay=enable='between(n,{dial},{ring-1})':eof_action=pass[retake]")
        picture = "[retake]"
    filters.append(picture + ",".join(video) + "[v]")
    MOVIE.parent.mkdir(parents=True, exist_ok=True)
    pending = MOVIE.with_suffix(".partial.mp4")
    command.extend(["-filter_complex", ";".join(filters), "-map", "[v]", "-map", "[mix]",
                    "-t", str(duration), "-c:v", "libx264", "-crf", "17", "-preset", "veryfast",
                    "-pix_fmt", "yuv420p", "-color_range", "tv", "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart", str(pending)])
    subprocess.run(command, check=True, cwd=ROOT)
    pending.replace(MOVIE)
    if review_inserts:
        offering = MOVIE.with_name("Spirit-House-Offering.mp4")
        subprocess.run([ffmpeg, "-v", "error", "-y", "-framerate", str(FPS), "-i",
                        str(FRAMES.parent / "ReviewOffering/%05d.jpg"), "-frames:v", str(inserts["ReviewOffering"]),
                        "-vf", convert, "-color_range", "tv", "-c:v", "libx264", "-crf", "17", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
                        str(offering)], check=True)
        print(offering)
    print(f"{MOVIE}   {frames} frames   {duration:.2f}s   {len(voices)} dialogue cues")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--review-inserts", action="store_true")
    encode(parser.parse_args().review_inserts)
