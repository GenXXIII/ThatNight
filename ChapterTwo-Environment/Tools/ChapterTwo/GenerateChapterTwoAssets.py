"""
GenerateChapterTwoAssets.py
Generates all Chapter 2 custom textures inside Assets/ChapterTwo/Resources/ChapterTwo/:
1. Character Head & Office Attire UV maps matching Chapter 1's Male_Adult_01 & Female_Adult_01 FBX UVs:
   - Protagonist (Brother / Investigator: young Cambodian male, crisp pale-blue dress shirt, navy tie, charcoal slacks)
   - TeamLeader (Chief Investigator: distinguished ~50yo Cambodian male, charcoal executive suit, white shirt, maroon tie)
   - Coworker1 (Male Investigator: ivory/cream dress shirt, slate tie, dark slacks)
   - Coworker2 (Female Investigator: youthful Khmer female face, crisp sky-white office blouse, dark navy skirt)
   - OfficeMaleA / OfficeFemaleA (background investigators)
2. Reference-accurate Investigation Department signage & interior artwork:
   - Facade Signboard: Gold Cambodian Ministry Seal + real Khmer "នាយកដ្ឋានស៊ើបអង្កេត" + "INVESTIGATION DEPARTMENT"
   - Cambodian National Flag (authentic blue-red-blue stripes + white Angkor Wat silhouette)
   - Hallway Angkor Wat Sunrise Painting (framed golden-hour temple silhouette over reflecting pond)
   - Meeting Room Investigation Whiteboard (diagrams, map pins, red connecting lines, case timeline)
   - 2006 CRT Computer Monitor Screen (Windows-2006 era investigation report UI, 94% saved progress)
   - Framed Photograph of Cousin Bopha (rendered directly from Chapter 1's actual wedding portrait / capture!)
   - Cambodia License Plate ("ភ្នំពេញ 2A-4829") & Car Speedometer Dashboard
   - Office ceramic tile floor, asphalt road with yellow centerline, red laterite village road, rice paddy crop.
"""
from __future__ import annotations

import math
import os
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

PROJECT_DIR = Path(__file__).resolve().parents[2]
CH1_CHAR_DIR = PROJECT_DIR / "Assets" / "ChapterOne" / "Resources" / "Characters"
CH1_CAPTURE_DIR = PROJECT_DIR / "Captures" / "WeddingCinematicReview_Final"
OUT_ROOT = PROJECT_DIR / "Assets" / "ChapterTwo" / "Resources" / "ChapterTwo"
OUT_CHAR = OUT_ROOT / "Characters"
OUT_TEX = OUT_ROOT / "Textures"


def ensure_dirs() -> None:
    OUT_CHAR.mkdir(parents=True, exist_ok=True)
    OUT_TEX.mkdir(parents=True, exist_ok=True)


def save_rgb(arr: np.ndarray, path: Path) -> None:
    arr8 = np.clip(arr * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(arr8, mode="RGB").save(path, optimize=False)
    print(f"  [OK] {path.relative_to(OUT_ROOT)} ({arr8.shape[1]}x{arr8.shape[0]})")


def load_font(candidates: list[str], size: int) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    win_fonts = Path(os.environ.get("WINDIR", r"C:\Windows")) / "Fonts"
    for name in candidates:
        p = win_fonts / name
        if p.exists():
            try:
                return ImageFont.truetype(str(p), size)
            except Exception:
                pass
    return ImageFont.load_default()


def render_khmer_gdi_rgba(text: str, font_names: list[str], font_size: int, max_w: int, color_rgb=(245, 240, 224)) -> Image.Image | None:
    """Uses Windows GDI/Uniscribe via ctypes so Khmer subscript consonants & ligatures shape 100% accurately."""
    try:
        import ctypes
        from ctypes import wintypes

        gdi32 = ctypes.windll.gdi32
        user32 = ctypes.windll.user32

        class BITMAPINFOHEADER(ctypes.Structure):
            _fields_ = [
                ("biSize", wintypes.DWORD), ("biWidth", wintypes.LONG), ("biHeight", wintypes.LONG),
                ("biPlanes", wintypes.WORD), ("biBitCount", wintypes.WORD), ("biCompression", wintypes.DWORD),
                ("biSizeImage", wintypes.DWORD), ("biXPelsPerMeter", wintypes.LONG), ("biYPelsPerMeter", wintypes.LONG),
                ("biClrUsed", wintypes.DWORD), ("biClrImportant", wintypes.DWORD),
            ]

        class BITMAPINFO(ctypes.Structure):
            _fields_ = [("bmiHeader", BITMAPINFOHEADER), ("bmiColors", wintypes.DWORD * 3)]

        class RECT(ctypes.Structure):
            _fields_ = [("left", wintypes.LONG), ("top", wintypes.LONG), ("right", wintypes.LONG), ("bottom", wintypes.LONG)]

        w = max_w
        h = int(font_size * 2.4)
        hdc = gdi32.CreateCompatibleDC(0)
        bmi = BITMAPINFO()
        bmi.bmiHeader.biSize = ctypes.sizeof(BITMAPINFOHEADER)
        bmi.bmiHeader.biWidth = w
        bmi.bmiHeader.biHeight = -h  # top-down
        bmi.bmiHeader.biPlanes = 1
        bmi.bmiHeader.biBitCount = 32
        bits = ctypes.c_void_p()
        hbmp = gdi32.CreateDIBSection(hdc, ctypes.byref(bmi), 0, ctypes.byref(bits), 0, 0)
        old_bmp = gdi32.SelectObject(hdc, hbmp)

        # Fill black background
        buf_size = w * h * 4
        ctypes.memset(bits, 0, buf_size)

        hfont = None
        for fname in font_names:
            hf = gdi32.CreateFontW(
                -font_size, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 5, 0, fname
            )
            if hf:
                hfont = hf
                break
        old_font = gdi32.SelectObject(hdc, hfont) if hfont else 0

        gdi32.SetBkMode(hdc, 1)  # TRANSPARENT
        gdi32.SetTextColor(hdc, 0x00FFFFFF)
        rc = RECT(0, 0, w, h)
        # DT_CENTER | DT_VCENTER | DT_SINGLELINE = 0x25
        user32.DrawTextW(hdc, text, -1, ctypes.byref(rc), 0x00000025)

        raw = (ctypes.c_ubyte * buf_size).from_address(bits.value)
        arr = np.frombuffer(raw, dtype=np.uint8).reshape((h, w, 4)).copy()

        if old_font:
            gdi32.SelectObject(hdc, old_font)
        if hfont:
            gdi32.DeleteObject(hfont)
        gdi32.SelectObject(hdc, old_bmp)
        gdi32.DeleteObject(hbmp)
        gdi32.DeleteDC(hdc)

        alpha = arr[:, :, 0]  # white text on black -> channel value is smooth AA alpha!
        if alpha.max() < 10:
            return None
        out = np.zeros((h, w, 4), dtype=np.uint8)
        out[:, :, 0] = color_rgb[0]
        out[:, :, 1] = color_rgb[1]
        out[:, :, 2] = color_rgb[2]
        out[:, :, 3] = alpha
        return Image.fromarray(out, mode="RGBA")
    except Exception as ex:
        print(f"  [WARN] GDI Khmer render fallback: {ex}")
        return None


def make_office_male_body(
    out_name: str,
    shirt_rgb: tuple[float, float, float],
    jacket_rgb: tuple[float, float, float] | None,
    tie_rgb: tuple[float, float, float],
    pants_rgb: tuple[float, float, float],
    has_badge: bool = True,
    skin_mult: tuple[float, float, float] = (1.0, 0.94, 0.86),
) -> None:
    """Builds a crisp 1024x1024 Male_Adult_01 UV-accurate office attire texture preserving realistic hands/shoes."""
    src_path = CH1_CHAR_DIR / "ElderSuit_Body.png"
    base = np.asarray(Image.open(src_path).convert("RGB").resize((1024, 1024), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0
    s = 1024
    gy = np.linspace(0.0, 1.0, s, dtype=np.float32)[:, None]
    gx = np.linspace(0.0, 1.0, s, dtype=np.float32)[None, :]
    v_u = 1.0 - gy  # Unity UV v=0 at bottom

    # Subtle tailored cotton/wool weave
    weave = 0.95 + 0.05 * (np.sin(gy * math.pi * 420.0) * 0.5 + np.sin(gx * math.pi * 380.0) * 0.5)

    # Verified Male_Adult_01 UV islands (matching KhmerCharacterCloth.shader Mode 1)
    is_hands = (v_u < 0.215) & ((gx < 0.225) | (gx > 0.775))
    is_shoe = (v_u < 0.315) & (((gx >= 0.205) & (gx <= 0.335)) | ((gx >= 0.665) & (gx <= 0.795)))
    is_pants = (v_u >= 0.575) & ((gx < 0.315) | (gx > 0.685))

    # Torso & sleeves
    if jacket_rgb is not None:
        # Executive suit jacket with crisp center shirt opening & tie (matches ElderSuit_Body.png exact chest UV!)
        torso = np.array(jacket_rgb, dtype=np.float32)[None, None, :] * weave[..., None]
        # Subtle suit lapel shading
        lapel = (np.abs(gx - 0.5) > 0.062) & (np.abs(gx - 0.5) < 0.088) & (gy > 0.415) & (gy < 0.775)
        torso = np.where(lapel[..., None], torso * 0.80, torso)
        # White dress shirt V-placket
        shirt_open = (np.abs(gx - 0.5) <= 0.064) & (gy > 0.418) & (gy < 0.768)
        shirt_col = np.array(shirt_rgb, dtype=np.float32)[None, None, :] * weave[..., None]
        torso = np.where(shirt_open[..., None], shirt_col, torso)
        # Tailored necktie down center
        tie_mask = (np.abs(gx - 0.5) <= 0.017) & (gy > 0.455) & (gy < 0.752)
        tie_stripe = 0.90 + 0.10 * np.sin((gx + gy) * 260.0)
        tie_col = np.array(tie_rgb, dtype=np.float32)[None, None, :] * tie_stripe[..., None]
        torso = np.where(tie_mask[..., None], tie_col, torso)
    else:
        # Crisp collared button-down investigator dress shirt + tie + breast pocket + belt line!
        shade_fold = 0.95 + 0.05 * np.cos((gx - 0.5) * math.pi * 8.0)
        torso = np.array(shirt_rgb, dtype=np.float32)[None, None, :] * weave[..., None] * shade_fold[..., None]
        # Button placket & subtle stitched vertical seam
        placket = (np.abs(gx - 0.5) < 0.016) & (gy > 0.42) & (gy < 0.79)
        torso = np.where(placket[..., None], torso * 0.94, torso)
        # Necktie (slightly wider toward bottom, clean dark shadow edge)
        tie_half_w = np.where(gy < 0.49, 0.012, 0.016 + (gy - 0.49) * 0.015)
        tie_mask = (np.abs(gx - 0.5) <= tie_half_w) & (gy > 0.435) & (gy < 0.735)
        tie_shadow = (np.abs(gx - 0.5) <= tie_half_w + 0.004) & (~tie_mask) & (gy > 0.44) & (gy < 0.735)
        tie_tex = 0.88 + 0.12 * np.sin((gx * 180.0 + gy * 180.0))
        tie_col = np.array(tie_rgb, dtype=np.float32)[None, None, :] * tie_tex[..., None]
        torso = np.where(tie_shadow[..., None], torso * 0.82, torso)
        torso = np.where(tie_mask[..., None], tie_col, torso)
        # Left chest pocket (on character's left = gx ~ 0.56..0.62, gy ~ 0.53..0.60)
        pocket = (gx > 0.555) & (gx < 0.618) & (gy > 0.535) & (gy < 0.605)
        pocket_rim = pocket & ((gy < 0.544) | (gy > 0.598) | (gx < 0.561) | (gx > 0.612))
        torso = np.where(pocket[..., None], torso * 0.96, torso)
        torso = np.where(pocket_rim[..., None], torso * 0.84, torso)
        if has_badge:
            # Small clip-on Department ID badge clipped on pocket / lanyard
            badge = (gx > 0.565) & (gx < 0.608) & (gy > 0.555) & (gy < 0.625)
            badge_hdr = badge & (gy < 0.575)
            torso = np.where(badge[..., None], np.array([0.92, 0.93, 0.95], dtype=np.float32), torso)
            torso = np.where(badge_hdr[..., None], np.array([0.10, 0.22, 0.48], dtype=np.float32), torso)
        # Dark leather waist belt at lower shirt hem
        belt = (gy > 0.758) & (gy < 0.798) & (gx > 0.31) & (gx < 0.69)
        buckle = (gy > 0.762) & (gy < 0.794) & (np.abs(gx - 0.5) < 0.024)
        torso = np.where(belt[..., None], np.array([0.11, 0.08, 0.06], dtype=np.float32), torso)
        torso = np.where(buckle[..., None], np.array([0.76, 0.74, 0.68], dtype=np.float32), torso)

    pants = np.array(pants_rgb, dtype=np.float32)[None, None, :] * (0.92 + 0.08 * weave[..., None])
    hands = np.clip(base * np.array(skin_mult, dtype=np.float32)[None, None, :], 0.0, 1.0)
    shoes = np.array([0.07, 0.06, 0.055], dtype=np.float32)[None, None, :] * (0.85 + 0.15 * weave[..., None])

    out = np.where(is_hands[..., None], hands,
          np.where(is_shoe[..., None], shoes,
          np.where(is_pants[..., None], pants, torso)))
    save_rgb(out, OUT_CHAR / out_name)


def make_office_female_body(
    out_name: str,
    blouse_rgb: tuple[float, float, float],
    skirt_rgb: tuple[float, float, float],
    skin_mult: tuple[float, float, float] = (1.00, 0.96, 0.91),
) -> None:
    """Builds a crisp 1024x1024 Female_Adult_01 UV-accurate office blouse & dark skirt texture."""
    src_path = CH1_CHAR_DIR / "GuestF3_Body.png"
    base = np.asarray(Image.open(src_path).convert("RGB").resize((1024, 1024), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0
    s = 1024
    gy = np.linspace(0.0, 1.0, s, dtype=np.float32)[:, None]
    gx = np.linspace(0.0, 1.0, s, dtype=np.float32)[None, :]
    v_u = 1.0 - gy
    weave = 0.95 + 0.05 * (np.sin(gy * math.pi * 400.0) * 0.5 + np.sin(gx * math.pi * 340.0) * 0.5)

    # Verified Female_Adult_01 UV islands (KhmerCharacterCloth.shader Mode 0)
    is_lower_skirt = (v_u < 0.23) | ((v_u < 0.458) & ((gx < 0.312) | (gx > 0.688)))
    is_arms_skin = (v_u >= 0.458) & ((gx < 0.205) | (gx > 0.795))
    is_vneck_skin = (gx > 0.456) & (gx < 0.544) & (v_u > 0.478) & (v_u < 0.556)

    blouse = np.array(blouse_rgb, dtype=np.float32)[None, None, :] * weave[..., None]
    # Subtle buttoned collar trim + ID lanyard
    collar_line = (np.abs(gx - 0.5) < 0.012) & (v_u > 0.24) & (v_u < 0.48)
    blouse = np.where(collar_line[..., None], blouse * 0.92, blouse)
    skirt = np.array(skirt_rgb, dtype=np.float32)[None, None, :] * weave[..., None]
    skin = np.clip(base * np.array(skin_mult, dtype=np.float32)[None, None, :], 0.0, 1.0)

    out = np.where(is_lower_skirt[..., None], skirt,
          np.where((is_arms_skin | is_vneck_skin)[..., None], skin, blouse))
    save_rgb(out, OUT_CHAR / out_name)

    # Matching solid dark tailored office Sampot/Skirt wrap texture
    skirt_tex = np.full((512, 512, 3), skirt_rgb, dtype=np.float32)
    sy = np.linspace(0.0, 1.0, 512, dtype=np.float32)[:, None]
    sx = np.linspace(0.0, 1.0, 512, dtype=np.float32)[None, :]
    sw = 0.93 + 0.07 * np.sin(sy * 320.0) * np.cos(sx * 180.0)
    save_rgb(np.clip(skirt_tex * sw[..., None], 0.0, 1.0), OUT_CHAR / out_name.replace("_Body.png", "_Skirt.png"))


def make_distinct_head(
    src_name: str,
    out_name: str,
    skin_tint: tuple[float, float, float],
    hair_tint: tuple[float, float, float] = (1.0, 1.0, 1.0),
    age_salt_pepper: float = 0.0,
    brow_darken: float = 0.0,
) -> None:
    """Produces a distinct, crisp Cambodian face texture preserving eye sclera/iris/teeth UV accuracy."""
    src = np.asarray(Image.open(CH1_CHAR_DIR / src_name).convert("RGB").resize((1024, 1024), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0
    s = 1024
    gy = np.linspace(0.0, 1.0, s, dtype=np.float32)[:, None]
    gx = np.linspace(0.0, 1.0, s, dtype=np.float32)[None, :]
    v_u = 1.0 - gy

    # Protect eye & mouth interior UV islands (bottom-left)
    is_eye_mouth = (gx < 0.36) & (v_u < 0.36)
    luma = src[..., 0] * 0.299 + src[..., 1] * 0.587 + src[..., 2] * 0.114
    is_hair = (~is_eye_mouth) & (luma < 0.16) & (gy < 0.48)

    tinted = src * np.array(skin_tint, dtype=np.float32)[None, None, :]
    if brow_darken > 0.01:
        # Subtle defined Khmer eyebrows region on head UV
        brow_box = (gy > 0.215) & (gy < 0.268) & (((gx > 0.37) & (gx < 0.475)) | ((gx > 0.525) & (gx < 0.63)))
        tinted = np.where(brow_box[..., None], tinted * (1.0 - brow_darken * np.clip((0.52 - luma) * 2.5, 0.0, 1.0)[..., None]), tinted)

    hair_col = src * np.array(hair_tint, dtype=np.float32)[None, None, :]
    if age_salt_pepper > 0.01:
        # Distinguished silver-grey temple streaks for the senior Team Leader!
        temple = is_hair & (gy > 0.20) & (gy < 0.42) & ((gx < 0.34) | (gx > 0.66))
        streak = (0.5 + 0.5 * np.sin(gx * 240.0 + gy * 90.0)) * age_salt_pepper
        hair_col = np.where(temple[..., None], hair_col + streak[..., None] * 0.36, hair_col)

    out = np.where(is_eye_mouth[..., None], src, np.where(is_hair[..., None], hair_col, tinted))
    save_rgb(np.clip(out, 0.0, 1.0), OUT_CHAR / out_name)


def generate_investigation_signboard() -> None:
    """Matches the Reference Image portico dark navy signboard with circular gold Cambodian emblem + Khmer + English title."""
    w, h = 2048, 512
    img = Image.new("RGB", (w, h), (22, 27, 38))
    draw = ImageDraw.Draw(img)

    # Subtle brushed slate gradient & metallic trim frame
    arr = np.asarray(img, dtype=np.float32) / 255.0
    yy = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    xx = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    grad = 0.82 + 0.26 * (1.0 - np.abs(yy - 0.35)) + 0.04 * np.sin(xx * 90.0)
    arr = np.clip(arr * grad[..., None], 0.0, 1.0)
    img = Image.fromarray((arr * 255).astype(np.uint8), mode="RGB")
    draw = ImageDraw.Draw(img)

    # Outer & inner gold-steel border lines
    draw.rectangle([14, 14, w - 15, h - 15], outline=(168, 148, 102), width=6)
    draw.rectangle([28, 28, w - 29, h - 29], outline=(82, 90, 108), width=3)

    # Circular gold Cambodian Ministry Emblem Seal on the left (matching reference!)
    cx, cy, r_outer = 295, 256, 152
    draw.ellipse([cx - r_outer, cy - r_outer, cx + r_outer, cy + r_outer], fill=(32, 38, 52), outline=(228, 192, 92), width=12)
    draw.ellipse([cx - 126, cy - 126, cx + 126, cy + 126], fill=(24, 34, 62), outline=(210, 174, 84), width=6)
    # 16 radiating Angkorian lotus rays inside seal
    for k in range(16):
        ang = k * (math.pi * 2.0 / 16.0)
        x1 = cx + math.cos(ang) * 58
        y1 = cy + math.sin(ang) * 58
        x2 = cx + math.cos(ang) * 114
        y2 = cy + math.sin(ang) * 114
        draw.line([x1, y1, x2, y2], fill=(235, 200, 102), width=6)
    # Central Angkor temple silhouette inside emblem
    draw.polygon([(cx - 56, cy + 36), (cx + 56, cy + 36), (cx + 46, cy + 10), (cx - 46, cy + 10)], fill=(240, 210, 118))
    draw.polygon([(cx - 16, cy + 10), (cx + 16, cy + 10), (cx, cy - 62)], fill=(248, 220, 128))
    draw.polygon([(cx - 42, cy + 10), (cx - 18, cy + 10), (cx - 30, cy - 34)], fill=(238, 206, 110))
    draw.polygon([(cx + 18, cy + 10), (cx + 42, cy + 10), (cx + 30, cy - 34)], fill=(238, 206, 110))

    # Crisp shaped Khmer title ("នាយកដ្ឋានស៊ើបអង្កេត" = Investigation Department)
    kh_img = render_khmer_gdi_rgba(
        "នាយកដ្ឋានស៊ើបអង្កេត",
        ["Khmer OS Muol Light", "Khmer OS Muol", "Khmer OS Battambang", "Khmer UI", "Leelawadee UI"],
        font_size=108,
        max_w=1460,
        color_rgb=(245, 236, 206),
    )
    if kh_img is not None:
        img.paste(kh_img, (500, 74), kh_img)

    # Gold hairline divider between Khmer & English
    draw.rectangle([580, 294, w - 130, 300], fill=(210, 174, 88))

    # Crisp uppercase serif English title: "INVESTIGATION DEPARTMENT"
    eng_font = load_font(["georgia.ttf", "timesbd.ttf", "arialbd.ttf"], 84)
    eng_text = "INVESTIGATION DEPARTMENT"
    bbox = draw.textbbox((0, 0), eng_text, font=eng_font)
    tw = bbox[2] - bbox[0]
    tx = 510 + ((w - 570) - tw) // 2
    draw.text((tx + 3, 336), eng_text, font=eng_font, fill=(8, 10, 15))
    draw.text((tx, 332), eng_text, font=eng_font, fill=(236, 234, 226))

    img.save(OUT_TEX / "Sign_InvestigationDept.png")
    print(f"  [OK] Textures/Sign_InvestigationDept.png ({w}x{h})")


def generate_cambodian_flag() -> None:
    """Authentic Kingdom of Cambodia national flag (blue-red-blue 1:2:1 + white 3-tower Angkor Wat)."""
    w, h = 1024, 640
    img = Image.new("RGB", (w, h), (3, 46, 161))
    draw = ImageDraw.Draw(img)
    # Center crimson stripe (50% height)
    draw.rectangle([0, h // 4, w, (3 * h) // 4], fill=(224, 0, 37))

    # Iconic white Angkor Wat central silhouette
    cx, cy = w // 2, h // 2 + 64
    white = (246, 246, 244)
    outline = (40, 20, 24)
    # Base terrace & stepped galleries
    draw.rectangle([cx - 190, cy - 18, cx + 190, cy + 16], fill=white, outline=outline, width=2)
    draw.rectangle([cx - 160, cy - 52, cx + 160, cy - 18], fill=white, outline=outline, width=2)
    draw.rectangle([cx - 125, cy - 86, cx + 125, cy - 52], fill=white, outline=outline, width=2)
    # 3 lotus-bud towers (center highest, flanking symmetrical)
    for tx, th, tw in [(cx, 178, 36), (cx - 82, 138, 28), (cx + 82, 138, 28)]:
        for step in range(6):
            frac = step / 6.0
            bw = int(tw * (1.0 - frac * 0.72))
            y0 = int(cy - 86 - th * (step + 1) / 6.0)
            y1 = int(cy - 86 - th * step / 6.0)
            draw.rectangle([tx - bw, y0, tx + bw, y1], fill=white, outline=outline, width=2)
        draw.polygon([(tx - 8, cy - 86 - th + 10), (tx + 8, cy - 86 - th + 10), (tx, cy - 86 - th - 16)], fill=white)
    # 3 dark portal doorways on gallery
    for dx in (-82, 0, 82):
        draw.rectangle([cx + dx - 11, cy - 48, cx + dx + 11, cy - 18], fill=(165, 22, 34))

    # Subtle fabric ripple
    arr = np.asarray(img, dtype=np.float32) / 255.0
    xx = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]
    ripple = 0.94 + 0.06 * np.sin(xx * math.pi * 6.0)
    save_rgb(np.clip(arr * ripple[..., None], 0.0, 1.0), OUT_TEX / "Flag_Cambodia.png")


def generate_angkor_painting() -> None:
    """Golden-hour Angkor Wat painting for the Investigation Department Hallway (matches bottom-right reference!)."""
    w, h = 1024, 680
    yy = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    xx = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]

    # Golden sunrise sky over reflecting lotus pond
    sky_top = np.array([0.22, 0.36, 0.56], dtype=np.float32)
    sky_mid = np.array([0.84, 0.62, 0.36], dtype=np.float32)
    sky_low = np.array([0.96, 0.80, 0.52], dtype=np.float32)
    t_sky = np.clip(yy / 0.62, 0.0, 1.0)
    sky = np.where(t_sky[..., None] < 0.55,
                   sky_top + (sky_mid - sky_top) * (t_sky[..., None] / 0.55),
                   sky_mid + (sky_low - sky_mid) * ((t_sky[..., None] - 0.55) / 0.45))
    # Sun glow behind central spire
    r_sun = np.sqrt((xx - 0.52) ** 2 + (yy - 0.44) ** 2)
    sky = sky + np.exp(-r_sun * r_sun / 0.035)[..., None] * np.array([0.42, 0.28, 0.10], dtype=np.float32)

    # Water reflection (bottom 38%)
    water_t = np.clip((yy - 0.62) / 0.38, 0.0, 1.0)
    ripple = 0.92 + 0.08 * np.sin(yy * 180.0 + np.sin(xx * 25.0))
    water = (np.array([0.55, 0.44, 0.32], dtype=np.float32) * (1.0 - water_t[..., None]) +
             np.array([0.16, 0.22, 0.26], dtype=np.float32) * water_t[..., None]) * ripple[..., None]
    bg = np.where(yy[..., None] < 0.62, sky, water)

    img = Image.fromarray((np.clip(bg, 0.0, 1.0) * 255).astype(np.uint8), mode="RGB")
    draw = ImageDraw.Draw(img)
    hy = int(h * 0.62)
    # Dark palm treeline flanking Angkor Wat
    for px in range(0, w, 26):
        if 220 < px < 800:
            continue
        th = 65 + int(28 * math.sin(px * 0.13))
        draw.ellipse([px - 28, hy - th, px + 28, hy + 14], fill=(28, 34, 24))
    # Iconic 5-tower Angkor Wat sandstone silhouette
    stone = (64, 54, 46)
    stone_hi = (104, 84, 62)
    draw.rectangle([240, hy - 56, 784, hy + 4], fill=stone)
    draw.rectangle([290, hy - 96, 734, hy - 52], fill=stone_hi)
    for tx, th, tw in [(512, 230, 44), (416, 175, 34), (608, 175, 34), (336, 130, 26), (688, 130, 26)]:
        for st in range(7):
            frac = st / 7.0
            bw = int(tw * (1.0 - frac * 0.78))
            y0 = int(hy - 90 - th * (st + 1) / 7.0)
            y1 = int(hy - 90 - th * st / 7.0)
            draw.rectangle([tx - bw, y0, tx + bw, y1], fill=stone_hi if st % 2 == 0 else stone)
    # Subtle soft reflection in water
    refl = img.crop((0, hy - 180, w, hy)).transpose(Image.Transpose.FLIP_TOP_BOTTOM).filter(ImageFilter.GaussianBlur(4))
    refl_arr = np.asarray(refl, dtype=np.float32) * 0.42 + np.asarray(img.crop((0, hy, w, hy + 180)), dtype=np.float32) * 0.58
    img.paste(Image.fromarray(np.clip(refl_arr, 0, 255).astype(np.uint8)), (0, hy))
    img.save(OUT_TEX / "Art_AngkorWatHallway.png")
    print(f"  [OK] Textures/Art_AngkorWatHallway.png ({w}x{h})")


def generate_crt_investigation_screen() -> None:
    """2006 Investigation Department desktop report screen for Act 1 Scene 1 close-up!"""
    w, h = 1024, 768
    img = Image.new("RGB", (w, h), (28, 42, 62))
    draw = ImageDraw.Draw(img)

    # Classic 2006 desktop header bar (deep slate-blue titlebar)
    draw.rectangle([0, 0, w, 52], fill=(20, 48, 92))
    f_hdr = load_font(["arialbd.ttf", "tahoma.ttf"], 22)
    f_med = load_font(["arialbd.ttf", "tahoma.ttf"], 26)
    f_body = load_font(["consola.ttf", "cour.ttf", "arial.ttf"], 21)
    f_small = load_font(["arial.ttf", "tahoma.ttf"], 18)

    draw.text((22, 14), "INVESTIGATION CASE MANAGEMENT SYSTEM v2.4  —  PHNOM PENH HQ (2006)", font=f_hdr, fill=(235, 242, 252))
    # Window minimize/close buttons
    for idx, col in enumerate([(84, 118, 168), (84, 118, 168), (186, 60, 56)]):
        bx = w - 120 + idx * 36
        draw.rectangle([bx, 12, bx + 28, 40], fill=col, outline=(220, 230, 245))

    # Left sidebar (Case list)
    draw.rectangle([16, 68, 290, h - 58], fill=(234, 238, 244), outline=(140, 152, 168), width=2)
    draw.rectangle([16, 68, 290, 108], fill=(42, 74, 122))
    draw.text((28, 78), "ACTIVE CASE FILES", font=f_hdr, fill=(245, 248, 255))
    cases = [
        "► CASE #2006-084 [ACTIVE]",
        "   CASE #2006-079 [CLOSED]",
        "   CASE #2006-071 [REVIEW]",
        "   CASE #2006-065 [ARCHIVED]",
        "   FIELD NOTES — KANDAL",
        "   WITNESS LOGS (OCT 2006)",
    ]
    for i, c in enumerate(cases):
        y = 122 + i * 44
        if i == 0:
            draw.rectangle([22, y - 6, 284, y + 30], fill=(198, 218, 246))
        draw.text((28, y), c, font=f_small, fill=(18, 34, 62) if i == 0 else (62, 70, 82))

    # Main document editor sheet
    draw.rectangle([308, 68, w - 16, h - 58], fill=(248, 249, 252), outline=(140, 152, 168), width=2)
    draw.rectangle([308, 68, w - 16, 124], fill=(232, 236, 244))
    draw.text((330, 82), "FINAL INVESTIGATION REPORT — CASE #2006-084", font=f_med, fill=(20, 42, 78))
    draw.line([324, 124, w - 32, 124], fill=(160, 174, 196), width=2)

    lines = [
        "DEPARTMENT  : Criminal & Special Investigation Unit",
        "OFFICER     : Senior Investigator (Unit 04)",
        "DATE        : November 2006 — Phnom Penh",
        "STATUS      : FINAL SUMMARY — READY FOR SUBMISSION",
        "----------------------------------------------------------",
        "1. Financial & witness evidence cross-verified across",
        "   all three provincial districts without discrepancy.",
        "2. All witness testimonies signed and archived in",
        "   Cabinet B-04; digital backup synchronized.",
        "3. Remaining action: Attach final annex and submit",
        "   to Team Leader before 17:00 review.",
        "",
        "   [ AUTO-SAVE ENABLED ]  Document completeness: 96%",
    ]
    for i, ln in enumerate(lines):
        col = (24, 96, 42) if "96%" in ln else ((22, 46, 86) if i < 4 else (34, 38, 46))
        draw.text((332, 146 + i * 34), ln, font=f_body, fill=col)

    # Progress bar near bottom of document
    draw.rectangle([332, 608, w - 48, 642], fill=(224, 230, 238), outline=(120, 134, 152), width=2)
    draw.rectangle([336, 612, 336 + int((w - 388) * 0.96), 638], fill=(42, 138, 72))
    draw.text((545, 615), "REPORT PROGRESS: 96% — ALMOST DONE", font=f_small, fill=(255, 255, 255))

    # Classic Windows 2006 taskbar
    draw.rectangle([0, h - 44, w, h], fill=(32, 78, 148))
    draw.rectangle([0, h - 44, 120, h], fill=(56, 142, 64))
    draw.text((24, h - 34), "Start", font=f_hdr, fill=(255, 255, 255))
    draw.text((w - 130, h - 32), "10:42 AM", font=f_small, fill=(235, 242, 255))

    img.save(OUT_TEX / "Screen_InvestigationReport.png")
    print(f"  [OK] Textures/Screen_InvestigationReport.png ({w}x{h})")


def generate_meeting_whiteboard() -> None:
    """Meeting room whiteboard with investigation flowchart, red arrows & pinned photos."""
    w, h = 1024, 640
    img = Image.new("RGB", (w, h), (236, 238, 240))
    draw = ImageDraw.Draw(img)
    f_hdr = load_font(["arialbd.ttf"], 32)
    f_txt = load_font(["arial.ttf"], 22)
    draw.rectangle([8, 8, w - 9, h - 9], outline=(160, 166, 174), width=8)
    draw.text((42, 32), "CASE #2006-084  —  INVESTIGATION TIMELINE", font=f_hdr, fill=(26, 44, 78))
    draw.line([40, 78, 780, 78], fill=(180, 44, 44), width=4)

    boxes = [
        (70, 130, 310, 230, "PHNOM PENH\nSOURCE LOGS"),
        (400, 130, 640, 230, "PROVINCIAL\nROUTES"),
        (720, 140, 950, 240, "WITNESS\nSTATEMENTS"),
        (210, 340, 480, 450, "PRIMARY REPORT\n(96% READY)"),
        (590, 340, 880, 450, "FINAL BRIEFING\nTEAM LEADER"),
    ]
    for x0, y0, x1, y1, lbl in boxes:
        draw.rectangle([x0, y0, x1, y1], fill=(250, 248, 234), outline=(48, 66, 98), width=4)
        draw.text((x0 + 18, y0 + 22), lbl, font=f_txt, fill=(32, 38, 48))

    # Connecting marker arrows
    for p0, p1 in [((310, 180), (400, 180)), ((640, 185), (720, 185)), ((210, 230), (310, 340)), ((520, 230), (420, 340)), ((480, 395), (590, 395))]:
        draw.line([p0, p1], fill=(185, 38, 38), width=5)
    # Bottom notes
    draw.text((54, 515), "NOTE: Cross-check rural parish registry & transit records.", font=f_txt, fill=(58, 68, 84))
    draw.text((54, 555), "Assign backup investigator if Unit 04 takes emergency leave.", font=f_txt, fill=(140, 36, 36))
    img.save(OUT_TEX / "Office_Whiteboard.png")
    print(f"  [OK] Textures/Office_Whiteboard.png ({w}x{h})")


def generate_cousin_photograph() -> None:
    """Builds the emotional framed photograph of Cousin Bopha for Act 5 Scene 5 desk close-up!"""
    candidates = [
        CH1_CAPTURE_DIR / "S23_Evening_BrideSmileGlanceGroom.png",
        CH1_CAPTURE_DIR / "C04_BrideStepsOut_TopStairs.png",
        PROJECT_DIR / "Assets" / "ChapterOne" / "Textures" / "CambodianWeddingPortrait.jpg",
    ]
    chosen = next((p for p in candidates if p.exists()), None)
    w, h = 512, 640
    canvas = Image.new("RGB", (w, h), (235, 224, 206))
    if chosen is not None:
        src = Image.open(chosen).convert("RGB")
        # Crop warm portrait of smiling Bopha cleanly with zero letterbox or subtitle strips!
        sw, sh = src.size
        crop_top = int(sh * 0.08)
        crop_bot = int(sh * 0.88)
        crop_h = crop_bot - crop_top
        crop_w = int(crop_h * (w / float(h)))
        x0 = max(0, int(sw * 0.54) - crop_w // 2)
        portrait = src.crop((x0, crop_top, min(sw, x0 + crop_w), crop_bot)).resize((w - 36, h - 54), Image.Resampling.LANCZOS)
        # Warm nostalgic 2006 printed film photo tint
        arr = np.asarray(portrait, dtype=np.float32) / 255.0
        arr = np.clip(arr * np.array([1.06, 1.01, 0.91], dtype=np.float32) + 0.02, 0.0, 1.0)
        portrait = Image.fromarray((arr * 255).astype(np.uint8))
        canvas.paste(portrait, (18, 18))
    draw = ImageDraw.Draw(canvas)
    draw.rectangle([16, 16, w - 17, h - 35], outline=(190, 174, 152), width=3)
    f_cap = load_font(["georgia.ttf", "ariali.ttf", "arial.ttf"], 20)
    draw.text((135, h - 32), "Bopha & Family  —  2006", font=f_cap, fill=(76, 62, 48))
    canvas.save(OUT_TEX / "Photo_CousinBopha.png")
    print(f"  [OK] Textures/Photo_CousinBopha.png ({w}x{h})")


def generate_car_and_road_textures() -> None:
    """Generates Cambodian license plate, speedometer cluster, office ceramic tiles, asphalt highway, laterite dirt, and rice paddies."""
    # 1. Cambodian License Plate ("ភ្នំពេញ  2A-4829")
    pw, ph = 512, 220
    plate = Image.new("RGB", (pw, ph), (242, 242, 240))
    d = ImageDraw.Draw(plate)
    d.rectangle([8, 8, pw - 9, ph - 9], outline=(24, 52, 132), width=10)
    kh_pp = render_khmer_gdi_rgba("ភ្នំពេញ", ["Khmer OS Muol Light", "Khmer OS Battambang", "Khmer UI"], 46, 360, (195, 22, 34))
    if kh_pp is not None:
        plate.paste(kh_pp, (76, 8), kh_pp)
    f_num = load_font(["arialbd.ttf"], 76)
    d.text((66, 98), "2A-4829", font=f_num, fill=(18, 46, 128))
    d.text((168, 182), "PHNOM PENH", font=load_font(["arialbd.ttf"], 22), fill=(185, 26, 36))
    plate.save(OUT_TEX / "Car_KhmerPlate.png")
    print("  [OK] Textures/Car_KhmerPlate.png")

    # 2. Car Speedometer Dashboard Cluster (glowing 2006 amber-white gauges)
    dw, dh = 512, 256
    dash = Image.new("RGB", (dw, dh), (14, 16, 20))
    dd = ImageDraw.Draw(dash)
    for cx, label, needle_ang in [(145, "RPM", -2.0), (355, "KM/H", -0.65)]:
        cy, rr = 132, 88
        dd.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=(20, 24, 30), outline=(145, 152, 164), width=5)
        for k in range(11):
            a = -2.35 + k * 0.47
            dd.line([cx + math.cos(a) * 66, cy + math.sin(a) * 66, cx + math.cos(a) * 80, cy + math.sin(a) * 80],
                    fill=(235, 195, 120) if k < 8 else (230, 56, 48), width=3)
        dd.line([cx, cy, cx + math.cos(needle_ang) * 68, cy + math.sin(needle_ang) * 68], fill=(242, 72, 42), width=5)
        dd.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(190, 194, 200))
        dd.text((cx - 24, cy + 36), label, font=load_font(["arialbd.ttf"], 18), fill=(210, 220, 232))
    dash.save(OUT_TEX / "Car_DashboardCluster.png")
    print("  [OK] Textures/Car_DashboardCluster.png")

    # 3. Glossy Beige Ceramic Office Floor Tile (matching Reference bottom-left & bottom-right!)
    ts = 512
    ty = np.linspace(0.0, 1.0, ts, dtype=np.float32)[:, None]
    tx = np.linspace(0.0, 1.0, ts, dtype=np.float32)[None, :]
    tile_base = np.full((ts, ts, 3), [0.74, 0.70, 0.63], dtype=np.float32)
    mottle = (np.sin(tx * 24.0 + np.sin(ty * 19.0)) * 0.018 + np.cos(ty * 31.0 - tx * 17.0) * 0.016)
    tile_base += mottle[..., None]
    grout = ((tx * 2.0) % 1.0 < 0.022) | ((ty * 2.0) % 1.0 < 0.022)
    tile_base = np.where(grout[..., None], np.array([0.46, 0.43, 0.39], dtype=np.float32), tile_base)
    save_rgb(np.clip(tile_base, 0.0, 1.0), OUT_TEX / "Office_FloorTile.png")

    # 4. Cambodian Two-Lane Asphalt Highway (with dashed yellow center + crisp white shoulder lines!)
    rs = 512
    ry = np.linspace(0.0, 1.0, rs, dtype=np.float32)[:, None]
    rx = np.linspace(0.0, 1.0, rs, dtype=np.float32)[None, :]
    rng = np.random.default_rng(2006)
    grit = rng.normal(0.0, 0.025, (rs, rs)).astype(np.float32)
    road = np.full((rs, rs, 3), [0.19, 0.20, 0.21], dtype=np.float32) + grit[..., None]
    # Tire wear tracks
    wear = np.exp(-((rx - 0.28) ** 2) / 0.006) + np.exp(-((rx - 0.72) ** 2) / 0.006)
    road *= (1.0 - wear[..., None] * 0.14)
    # Dashed yellow centerline
    center_dash = (np.abs(rx - 0.5) < 0.016) & ((ry * 2.0) % 1.0 < 0.52)
    road = np.where(center_dash[..., None], np.array([0.88, 0.72, 0.18], dtype=np.float32), road)
    # Solid white edge lines
    edge_line = (np.abs(rx - 0.06) < 0.014) | (np.abs(rx - 0.94) < 0.014)
    road = np.where(edge_line[..., None], np.array([0.84, 0.85, 0.84], dtype=np.float32), road)
    save_rgb(np.clip(road, 0.0, 1.0), OUT_TEX / "Road_AsphaltHighway.png")

    # 5. Rural Cambodian Red Laterite Dirt Road (matching Chapter 1 HillRoad palette!)
    dirt_grit = rng.normal(0.0, 0.032, (rs, rs)).astype(np.float32)
    dirt = np.full((rs, rs, 3), [0.48, 0.29, 0.18], dtype=np.float32) + dirt_grit[..., None]
    ruts = np.exp(-((rx - 0.30) ** 2) / 0.012) + np.exp(-((rx - 0.70) ** 2) / 0.012)
    dirt *= (1.0 - ruts[..., None] * 0.18)
    grass_edge = (rx < 0.10) | (rx > 0.90)
    dirt = np.where(grass_edge[..., None], np.array([0.28, 0.36, 0.16], dtype=np.float32) + dirt_grit[..., None], dirt)
    save_rgb(np.clip(dirt, 0.0, 1.0), OUT_TEX / "Road_RedLateriteDirt.png")

    # 6. Photorealistic Cambodian Patchwork Rice Paddy Field Texture (1024x1024) — organic staggered plots,
    #    directional green-gold rice stalk rows, wet muddy earthen bund dikes & flooded shimmer (no rigid grid!)
    ps = 1024
    y_i, x_i = np.mgrid[0:ps, 0:ps].astype(np.float32)
    u = x_i / ps
    v = y_i / ps
    p_rng = np.random.default_rng(4096)

    u_w = (u + 0.012 * np.sin(v * 2.0 * math.pi * 2.0) + 0.006 * np.cos(v * 2.0 * math.pi * 5.0)) % 1.0
    v_w = (v + 0.010 * np.sin(u * 2.0 * math.pi * 3.0) + 0.005 * np.sin(u * 2.0 * math.pi * 6.0)) % 1.0

    x_cuts = np.array([0.0, 0.28, 0.53, 0.79, 1.0], dtype=np.float32)
    y_cuts = np.array([0.0, 0.22, 0.49, 0.71, 1.0], dtype=np.float32)
    iy = np.clip(np.searchsorted(y_cuts, v_w, side="right") - 1, 0, len(y_cuts) - 2)
    u_stagger = (u_w + (iy % 2) * 0.14) % 1.0
    ix = np.clip(np.searchsorted(x_cuts, u_stagger, side="right") - 1, 0, len(x_cuts) - 2)
    cell_id = (iy * 4 + ix) % 16

    palette = np.array([
        [0.24, 0.40, 0.12], [0.34, 0.49, 0.14], [0.19, 0.35, 0.10], [0.41, 0.53, 0.16],
        [0.29, 0.45, 0.13], [0.22, 0.37, 0.11], [0.38, 0.51, 0.15], [0.26, 0.43, 0.13],
        [0.44, 0.54, 0.18], [0.21, 0.36, 0.10], [0.32, 0.47, 0.14], [0.27, 0.41, 0.12],
        [0.36, 0.50, 0.15], [0.23, 0.38, 0.11], [0.31, 0.46, 0.13], [0.40, 0.52, 0.17],
    ], dtype=np.float32)
    paddy = palette[cell_id]

    stalk_dir = np.where((cell_id % 2) == 0,
                         np.sin(y_i * 0.72 + np.sin(x_i * 0.04) * 2.2),
                         np.sin(x_i * 0.72 + np.sin(y_i * 0.04) * 2.2))
    broad_var = (0.045 * np.sin(u * 2.0 * math.pi * 4.0 + v * 2.0 * math.pi * 3.0)
               + 0.032 * np.cos(u * 2.0 * math.pi * 7.0 - v * 2.0 * math.pi * 5.0))
    paddy = paddy + (0.024 * stalk_dir + broad_var)[..., None] + p_rng.normal(0.0, 0.030, (ps, ps, 1)).astype(np.float32)

    dx_left = np.abs(u_stagger - x_cuts[ix])
    dx_right = np.abs(x_cuts[ix + 1] - u_stagger)
    dy_bot = np.abs(v_w - y_cuts[iy])
    dy_top = np.abs(y_cuts[iy + 1] - v_w)
    d_edge = np.minimum(np.minimum(dx_left, dx_right), np.minimum(dy_bot, dy_top))

    bund = d_edge < 0.011
    bund_border = (d_edge >= 0.011) & (d_edge < 0.020)
    bund_col = np.array([0.32, 0.29, 0.17], dtype=np.float32)
    paddy = np.where(bund_border[..., None], paddy * 0.84, paddy)
    paddy = np.where(bund[..., None], bund_col + p_rng.normal(0.0, 0.022, (ps, ps, 1)).astype(np.float32), paddy)

    wet_mask = ((cell_id == 3) | (cell_id == 10)) & (d_edge > 0.04) & ((np.sin(u * 18.0) * np.cos(v * 14.0)) > 0.28)
    paddy = np.where(wet_mask[..., None], paddy * 0.62 + np.array([0.14, 0.21, 0.20], dtype=np.float32), paddy)
    save_rgb(np.clip(paddy, 0.0, 1.0), OUT_TEX / "Countryside_RicePaddy.png")


def generate_police_investigation_textures() -> None:
    """Generates authentic Cambodian Police Investigation tape & barricade signboard textures."""
    # 1. Police Crime-Scene Tape (2048x160 tileable strip): bright safety yellow + black diagonal hazard edges + Khmer & English text
    tw, th = 2048, 160
    tape = Image.new("RGB", (tw, th), (242, 198, 18))
    td = ImageDraw.Draw(tape)

    # Top & bottom bold black police hazard stripes
    stripe_h = 22
    td.rectangle([0, 0, tw, stripe_h], fill=(18, 18, 20))
    td.rectangle([0, th - stripe_h, tw, th], fill=(18, 18, 20))
    for x in range(-th, tw + th, 64):
        td.polygon([(x, 0), (x + 28, 0), (x + 12, stripe_h), (x - 16, stripe_h)], fill=(242, 198, 18))
        td.polygon([(x, th - stripe_h), (x + 28, th - stripe_h), (x + 12, th), (x - 16, th)], fill=(242, 198, 18))

    # Thin crisp inner border lines
    td.rectangle([0, stripe_h + 4, tw, stripe_h + 7], fill=(28, 24, 18))
    td.rectangle([0, th - stripe_h - 7, tw, th - stripe_h - 4], fill=(28, 24, 18))

    # Subtle crinkle/plastic highlight bands so tape catches flashlight & beacons realistically
    rng = np.random.default_rng(702)
    arr = np.asarray(tape, dtype=np.float32) / 255.0
    xs = np.linspace(0, 26.0 * math.pi, tw, dtype=np.float32)[None, :, None]
    crinkle = 0.035 * np.sin(xs) + rng.normal(0.0, 0.012, (th, tw, 1)).astype(np.float32)
    arr = np.clip(arr + crinkle, 0.0, 1.0)
    tape = Image.fromarray((arr * 255).astype(np.uint8), mode="RGB")
    td = ImageDraw.Draw(tape)

    # Clean non-overlapping layout across 2048px tile: English warning left half, shaped Khmer right half!
    f_eng = load_font(["arialbd.ttf", "segoeuib.ttf"], 54)
    td.text((512, 80), "POLICE LINE  —  DO NOT CROSS", fill=(16, 16, 18), font=f_eng, anchor="mm")
    kh_img = render_khmer_gdi_rgba("កំពុងស៊ើបអង្កេត  •  ហាមឆ្លងកាត់", ["Khmer OS Muol Light", "Khmer OS Battambang", "Leelawadee UI", "Khmer UI"], 46, 940, (14, 14, 16))
    if kh_img is not None:
        tape.paste(kh_img, (1060, (th - kh_img.height) // 2), kh_img)
    else:
        td.text((1536, 80), "UNDER INVESTIGATION", fill=(16, 16, 18), font=f_eng, anchor="mm")

    tape.save(OUT_TEX / "Police_InvestigationTape.png", optimize=False)
    print(f"  [OK] Textures\\Police_InvestigationTape.png ({tw}x{th})")

    # 2. Cambodian Police Investigation Barricade Signboard (1024x512)
    sw, sh = 1024, 512
    sign = Image.new("RGB", (sw, sh), (20, 30, 52))
    sd = ImageDraw.Draw(sign)

    # Top & bottom yellow-black hazard bars
    sd.rectangle([0, 0, sw, 56], fill=(238, 192, 22))
    sd.rectangle([0, sh - 56, sw, sh], fill=(238, 192, 22))
    for x in range(-80, sw + 80, 68):
        sd.polygon([(x, 0), (x + 34, 0), (x + 8, 56), (x - 26, 56)], fill=(18, 18, 22))
        sd.polygon([(x, sh - 56), (x + 34, sh - 56), (x + 8, sh), (x - 26, sh)], fill=(18, 18, 22))

    # Inner red-bordered official warning panel
    sd.rectangle([28, 72, sw - 28, sh - 72], fill=(22, 32, 54), outline=(228, 186, 44), width=5)
    sd.rectangle([42, 86, sw - 42, 174], fill=(168, 26, 26))

    f_title = load_font(["arialbd.ttf", "segoeuib.ttf"], 48)
    f_sub = load_font(["arialbd.ttf", "segoeuib.ttf"], 34)
    sd.text((sw // 2, 130), "POLICE INVESTIGATION SITE", fill=(250, 246, 236), font=f_title, anchor="mm")

    kh_top = render_khmer_gdi_rgba("តំបន់ហាមឃាត់ — កំពុងស៊ើបអង្កេត", ["Khmer OS Muol Light", "Khmer OS Battambang", "Leelawadee UI", "Khmer UI"], 46, 900, (250, 214, 72))
    if kh_top is not None:
        sign.paste(kh_top, ((sw - kh_top.width) // 2, 188), kh_top)
    kh_bot = render_khmer_gdi_rgba("សូមហាមមិនឱ្យអ្នកគ្មានភារកិច្ចចូល", ["Khmer OS Battambang", "Leelawadee UI", "Khmer UI"], 30, 880, (232, 236, 242))
    if kh_bot is not None:
        sign.paste(kh_bot, ((sw - kh_bot.width) // 2, 294), kh_bot)
    sd.text((sw // 2, 396), "DO NOT CROSS  •  AUTHORIZED PERSONNEL ONLY", fill=(235, 220, 170), font=f_sub, anchor="mm")

    sign.save(OUT_TEX / "Police_BarricadeSign.png", optimize=False)
    print(f"  [OK] Textures\\Police_BarricadeSign.png ({sw}x{sh})")


def copy_chapter1_mother_textures_for_aunt() -> None:
    """Copies Chapter 1's exact Mother of the Bride textures into Chapter 2 Resources so Aunt matches Chapter 1 100%."""
    src_dir = PROJECT_DIR / "Assets" / "ChapterOne" / "Gameplay" / "Textures"
    pairs = [
        ("MotherKhmerBody_Color.png", "AuntMother_Body.png"),
        ("MotherKhmerHead_Color.png", "AuntMother_Head.png"),
        ("MotherKhmerSampotHol_Color.png", "AuntMother_Skirt.png"),
        ("MotherKhmerHairBun_Color.png", "AuntMother_HairBun.png"),
        ("MotherKhmerHead_Normal.png", "AuntMother_HeadNormal.png"),
        ("MotherKhmerBody_Normal.png", "AuntMother_BodyNormal.png"),
    ]
    for src_name, dst_name in pairs:
        src = src_dir / src_name
        dst = OUT_CHAR / dst_name
        if src.exists():
            im = Image.open(src).convert("RGB")
            # Keep exact Mother face/hair/normal; gently soften blouse/skirt slightly for solemn post-disappearance evening mood
            if dst_name == "AuntMother_Body.png":
                arr = np.asarray(im, dtype=np.float32) / 255.0
                arr = np.clip(arr * np.array([0.84, 0.80, 0.78], dtype=np.float32), 0.0, 1.0)
                save_rgb(arr, dst)
            else:
                im.save(dst, optimize=False)
                print(f"  [OK] Characters\\{dst_name} ({im.size[0]}x{im.size[1]}) [from Chapter 1 Mother]")
        else:
            print(f"  [WARN] Missing Chapter 1 Mother texture: {src}")


def main() -> int:
    ensure_dirs()
    print("[ChapterTwoAssets] Generating Chapter 2 Character Face & Office Attire textures...")

    # Protagonist (Brother / Investigator): crisp light-blue button-down shirt, deep navy tie, dark charcoal slacks, ID badge!
    make_office_male_body(
        "Protagonist_Body.png",
        shirt_rgb=(0.74, 0.83, 0.92),
        jacket_rgb=None,
        tie_rgb=(0.12, 0.19, 0.36),
        pants_rgb=(0.14, 0.15, 0.18),
        has_badge=True,
        skin_mult=(1.02, 0.94, 0.85),
    )
    make_distinct_head(
        "GuestM2_Head.png", "Protagonist_Head.png",
        skin_tint=(0.98, 0.93, 0.88), hair_tint=(0.86, 0.86, 0.88), brow_darken=0.22,
    )

    # Team Leader (~50yo senior Cambodian Chief Investigator): dark charcoal executive suit, crisp white shirt, burgundy tie!
    make_office_male_body(
        "TeamLeader_Body.png",
        shirt_rgb=(0.94, 0.95, 0.96),
        jacket_rgb=(0.15, 0.17, 0.21),
        tie_rgb=(0.48, 0.13, 0.16),
        pants_rgb=(0.13, 0.14, 0.17),
        has_badge=False,
        skin_mult=(0.96, 0.89, 0.81),
    )
    make_distinct_head(
        "GuestM3_Head.png", "TeamLeader_Head.png",
        skin_tint=(0.95, 0.90, 0.84), hair_tint=(0.92, 0.92, 0.92), age_salt_pepper=0.85, brow_darken=0.16,
    )

    # Coworker 1 (Male Investigator ~30yo): warm cream-white collared shirt, slate tie, dark navy slacks
    make_office_male_body(
        "Coworker1_Body.png",
        shirt_rgb=(0.90, 0.89, 0.84),
        jacket_rgb=None,
        tie_rgb=(0.24, 0.30, 0.38),
        pants_rgb=(0.15, 0.18, 0.25),
        has_badge=True,
        skin_mult=(0.98, 0.91, 0.83),
    )
    make_distinct_head(
        "GuestM4_Head.png", "Coworker1_Head.png",
        skin_tint=(1.00, 0.95, 0.90), hair_tint=(0.88, 0.88, 0.90), brow_darken=0.15,
    )

    # Coworker 2 (Female Investigator ~27yo): crisp ivory-blue office blouse & dark charcoal-navy office skirt
    make_office_female_body(
        "Coworker2_Body.png",
        blouse_rgb=(0.86, 0.89, 0.93),
        skirt_rgb=(0.14, 0.16, 0.22),
    )
    make_distinct_head(
        "GuestF3_Head.png", "Coworker2_Head.png",
        skin_tint=(1.00, 0.97, 0.93), hair_tint=(0.85, 0.85, 0.88), brow_darken=0.12,
    )

    # Background Office Staff (Male & Female variants)
    make_office_male_body(
        "OfficeStaffM_Body.png",
        shirt_rgb=(0.82, 0.86, 0.82),
        jacket_rgb=None,
        tie_rgb=(0.18, 0.22, 0.28),
        pants_rgb=(0.18, 0.17, 0.16),
        has_badge=True,
    )
    make_distinct_head("GuestM4_Head.png", "OfficeStaffM_Head.png", skin_tint=(0.95, 0.90, 0.84), hair_tint=(0.82, 0.82, 0.86), brow_darken=0.18)

    make_office_female_body(
        "OfficeStaffF_Body.png",
        blouse_rgb=(0.92, 0.88, 0.84),
        skirt_rgb=(0.20, 0.16, 0.18),
    )
    make_distinct_head("GuestF2_Head.png", "OfficeStaffF_Head.png", skin_tint=(0.98, 0.94, 0.90))

    print("[ChapterTwoAssets] Generating Investigation Department signage, artwork, UI, & driving textures...")
    generate_investigation_signboard()
    generate_cambodian_flag()
    generate_angkor_painting()
    generate_crt_investigation_screen()
    generate_meeting_whiteboard()
    generate_cousin_photograph()
    generate_car_and_road_textures()
    generate_police_investigation_textures()
    copy_chapter1_mother_textures_for_aunt()
    print("[ChapterTwoAssets] All Chapter 2 visual textures generated successfully!")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
