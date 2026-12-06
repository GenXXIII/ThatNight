"""
GenerateKhmerClothAndHeadTextures.py
Generates 2048x2048 PBR Albedo + Embossed Normal Maps for THAT NIGHT's remastered
Cambodian wedding attire, ceremony outfit variations, realistic human eyes/makeup,
and saffron-robed Buddhist Monks based on authentic Khmer wedding reference photography.
"""
from __future__ import annotations

import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT_ROOT = Path(__file__).resolve().parents[1]
CHAR_DIR = PROJECT_ROOT / "Assets" / "ChapterOne" / "Resources" / "Characters"


def save_rgb(arr: np.ndarray, path: Path) -> None:
    arr8 = np.clip(arr * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(arr8, mode="RGB").save(path, optimize=False)
    print(f"  [OK] {path.name} ({arr8.shape[1]}x{arr8.shape[0]})")


def height_to_normal_map(height: np.ndarray, strength: float = 3.2) -> np.ndarray:
    """Convert [0..1] heightfield to OpenGL/Unity tangent-space RGB normal map."""
    dy, dx = np.gradient(height.astype(np.float32))
    nx = -dx * strength
    ny = -dy * strength
    nz = np.ones_like(nx)
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    nx *= inv_len
    ny *= inv_len
    nz *= inv_len
    return np.stack([nx * 0.5 + 0.5, ny * 0.5 + 0.5, nz * 0.5 + 0.5], axis=-1)


def silk_weave_noise(size: int, weft_freq: float = 340.0, warp_freq: float = 220.0) -> np.ndarray:
    y = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]
    weft = np.sin(y * math.pi * 2.0 * weft_freq) * 0.5 + 0.5
    warp = np.sin(x * math.pi * 2.0 * warp_freq + np.sin(y * 48.0) * 0.25) * 0.5 + 0.5
    slub = np.sin(y * 890.0 + np.sin(x * 19.0) * 2.4) * 0.5 + 0.5
    return (weft * 0.48 + warp * 0.34 + slub * 0.18).astype(np.float32)


def kbach_lotus_brocade_field(size: int, tiles_x: int = 10, tiles_y: int = 10) -> np.ndarray:
    """Authentic Angkorian Kbach scrolling lotus-diamond & flame filigree relief [0..1]."""
    y = np.linspace(0.0, float(tiles_y), size, dtype=np.float32)[:, None]
    x = np.linspace(0.0, float(tiles_x), size, dtype=np.float32)[None, :]

    # Diamond lattice frame (Pka Chan / Kbach Angkor)
    u = np.abs((x % 1.0) - 0.5) * 2.0
    v = np.abs((y % 1.0) - 0.5) * 2.0
    diamond = 1.0 - np.abs((u + v) - 0.92) * 5.5
    diamond = np.clip(diamond, 0.0, 1.0)
    inner_diamond = 1.0 - np.abs((u + v) - 0.56) * 6.5
    inner_diamond = np.clip(inner_diamond, 0.0, 1.0)

    # 8-petal Khmer Pka Chan floral rosette inside each diamond cell
    cx = (x % 1.0) - 0.5
    cy = (y % 1.0) - 0.5
    r = np.sqrt(cx * cx + cy * cy + 1e-6)
    ang = np.arctan2(cy, cx)
    petals8 = (0.5 + 0.5 * np.cos(ang * 8.0)) * np.exp(-((r - 0.19) ** 2) / 0.0085)
    petals4 = (0.5 + 0.5 * np.cos(ang * 4.0 + math.pi * 0.25)) * np.exp(-((r - 0.30) ** 2) / 0.010)
    core = np.exp(-(r * r) / 0.0042)

    # Offset secondary rosette at diamond corners
    cx2 = ((x + 0.5) % 1.0) - 0.5
    cy2 = ((y + 0.5) % 1.0) - 0.5
    r2 = np.sqrt(cx2 * cx2 + cy2 * cy2 + 1e-6)
    ang2 = np.arctan2(cy2, cx2)
    corner_florette = (0.5 + 0.5 * np.cos(ang2 * 6.0)) * np.exp(-((r2 - 0.13) ** 2) / 0.0055) + np.exp(-(r2 * r2) / 0.0025)

    # Scrolling vine tendrils
    scroll = np.clip(np.sin(x * math.pi * 2.0) * np.sin(y * math.pi * 2.0) * 1.4, 0.0, 1.0) * 0.35

    relief = np.maximum.reduce([
        diamond * 0.82,
        inner_diamond * 0.58,
        petals8 * 0.96,
        petals4 * 0.72,
        core * 1.0,
        np.clip(corner_florette, 0.0, 1.0) * 0.78,
        scroll,
    ])
    # Micro-beaded metallic embroidery stitches along raised threads
    stitch = 0.82 + 0.18 * np.sin((x * 68.0 + y * 68.0) * math.pi)
    return np.clip(relief * stitch, 0.0, 1.0).astype(np.float32)


def generate_bride_royal_sbai(size: int = 1024) -> None:
    """Image 8: Heavy embossed antique-gold Angkorian Kbach Sbai over deep burgundy-crimson silk lining."""
    weave = silk_weave_noise(size, 320.0, 260.0)
    kbach = kbach_lotus_brocade_field(size, tiles_x=9, tiles_y=9)

    y = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]

    # Ornate top & bottom Krob Sbai borders with Khmer flame spires (Kbach Phni Tes)
    border_band = ((y < 0.13) | (y > 0.87)).astype(np.float32)
    spire_wave = 0.5 + 0.5 * np.sin(x * math.pi * 2.0 * 28.0)
    inner_trim = ((np.abs(y - 0.135) < 0.014) | (np.abs(y - 0.865) < 0.014)).astype(np.float32)
    border_relief = border_band * (0.62 + 0.38 * spire_wave * np.sin(y * 190.0) ** 2) + inner_trim * 0.95

    height = np.clip(np.where(border_band > 0.5, border_relief, kbach * 0.92 + weave * 0.12), 0.0, 1.0)
    # Soft vertical silk drape sheen
    drape = 0.93 + 0.07 * np.sin(x * math.pi * 2.0 * 6.0)

    # Rich burgundy-bronze recessed silk ground peeking subtly through raised 24k antique gold embroidery (Image 8!)
    ground_col = np.array([0.46, 0.17, 0.13], dtype=np.float32)
    mid_gold   = np.array([0.84, 0.63, 0.21], dtype=np.float32)
    high_gold  = np.array([1.00, 0.88, 0.44], dtype=np.float32)

    h3 = height[..., None]
    col = np.where(
        h3 < 0.42,
        ground_col + (mid_gold - ground_col) * (h3 / 0.42),
        mid_gold + (high_gold - mid_gold) * ((h3 - 0.42) / 0.58),
    )
    # Sequin micro-glints on floral centers
    sequin = (kbach > 0.86).astype(np.float32)[..., None] * 0.14
    albedo = np.clip(col * drape[..., None] + sequin, 0.0, 1.0)

    save_rgb(albedo, CHAR_DIR / "Bride_RoyalSbaiLace.png")
    save_rgb(height_to_normal_map(height, strength=4.2), CHAR_DIR / "Bride_RoyalSbaiLace_Normal.png")


def generate_maroon_gold_sampot(
    size: int,
    base_rgb: tuple[float, float, float],
    shadow_rgb: tuple[float, float, float],
    motif_rgb: tuple[float, float, float],
    out_name: str,
    normal_name: str | None = None,
) -> np.ndarray:
    """Image 8 & Image 4: Handwoven Cambodian Sampot Hol / Pamuong with gold ikat motifs & palace hem border."""
    weave = silk_weave_noise(size, 420.0, 280.0)
    y = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]

    # Authentic Khmer Hol ikat stepped-diamond & Naga-lattice rows
    tx = (x * 14.0) % 1.0 - 0.5
    ty = (y * 16.0) % 1.0 - 0.5
    # Stepped ikat quantization (authentic hand-dyed weft look!)
    qx = np.round(tx * 12.0) / 12.0
    qy = np.round(ty * 12.0) / 12.0
    ikat_d1 = np.clip(1.0 - np.abs(np.abs(qx) + np.abs(qy) - 0.36) * 11.0, 0.0, 1.0)
    ikat_d2 = np.clip(1.0 - np.abs(np.abs(qx) + np.abs(qy) - 0.18) * 13.0, 0.0, 1.0)
    ikat_center = np.clip(1.0 - (np.abs(qx) + np.abs(qy)) * 9.5, 0.0, 1.0)

    # Alternate ornamental horizontal Hol bands (Kbach Komeat)
    band_mod = 0.55 + 0.45 * (np.sin(y * math.pi * 2.0 * 8.0) > -0.25).astype(np.float32)
    motif = np.maximum.reduce([ikat_d1 * 0.88, ikat_d2 * 0.72, ikat_center * 0.95]) * band_mod

    # Rich lower palace border (Kเชิงសំពត់ / Kbach Cheung Sampot at y > 0.78) & waist fold (y < 0.12)
    hem_band = (y > 0.78).astype(np.float32)
    zig1 = np.clip(1.0 - np.abs(((y - 0.83) * 26.0) - np.abs(((x * 32.0) % 1.0) - 0.5) * 1.6) * 2.8, 0.0, 1.0)
    zig2 = np.clip(1.0 - np.abs(((y - 0.91) * 26.0) - np.abs(((x * 32.0) % 1.0) - 0.5) * 1.6) * 2.8, 0.0, 1.0)
    stripe = ((np.abs(y - 0.795) < 0.009) | (np.abs(y - 0.872) < 0.008) | (np.abs(y - 0.955) < 0.011)).astype(np.float32)
    hem_motif = hem_band * np.clip(zig1 * 0.9 + zig2 * 0.9 + stripe * 1.0, 0.0, 1.0)

    gold_mask = np.clip(np.maximum(motif * 0.86, hem_motif * 0.96), 0.0, 1.0)

    # Subtle vertical silk pleat shading (rich sheen, never flat!)
    pleat_shade = 0.84 + 0.16 * (0.5 + 0.5 * np.sin(x * math.pi * 2.0 * 9.0))
    silk_base = (
        np.array(shadow_rgb, dtype=np.float32)[None, None, :] * (1.0 - pleat_shade[..., None])
        + np.array(base_rgb, dtype=np.float32)[None, None, :] * pleat_shade[..., None]
    )
    silk_base = silk_base * (0.90 + 0.16 * weave[..., None])

    gold_col = np.array(motif_rgb, dtype=np.float32)[None, None, :] * (0.86 + 0.22 * weave[..., None])
    albedo = silk_base * (1.0 - gold_mask[..., None] * 0.88) + gold_col * (gold_mask[..., None] * 0.92)
    albedo = np.clip(albedo, 0.0, 1.0)

    save_rgb(albedo, CHAR_DIR / out_name)
    if normal_name:
        height = np.clip(weave * 0.28 + gold_mask * 0.72, 0.0, 1.0)
        save_rgb(height_to_normal_map(height, strength=2.6), CHAR_DIR / normal_name)
    return albedo


def generate_groom_royal_robe_and_body(size: int = 1024) -> None:
    """Image 8: Long Heavy Gold-Embroidered Royal Av Phay Overcoat + Cream-Gold Satin Av Katang Inner Vest."""
    weave = silk_weave_noise(size, 340.0, 260.0)
    kbach = kbach_lotus_brocade_field(size, tiles_x=8, tiles_y=10)
    y = np.linspace(0.0, 1.0, size, dtype=np.float32)[:, None]
    x = np.linspace(0.0, 1.0, size, dtype=np.float32)[None, :]

    # Wide ornate embroidered front lapel borders (x < 0.16 or x > 0.84) & bottom cuff/hem border (y > 0.86)
    is_border = (x < 0.16) | (x > 0.84) | (y > 0.86)
    trim_line = (np.abs(x - 0.16) < 0.010) | (np.abs(x - 0.84) < 0.010) | (np.abs(y - 0.86) < 0.010)
    border_scroll = kbach_lotus_brocade_field(size, tiles_x=14, tiles_y=14)

    relief = np.where(is_border, 0.35 + border_scroll * 0.65, 0.18 + kbach * 0.78)
    relief = np.where(trim_line, 0.98, relief)
    height = np.clip(relief * 0.88 + weave * 0.14, 0.0, 1.0)

    # Image 8 palette: warm rose-champagne silk under-layer + heavy raised antique 24k gold bullion thread!
    rose_champagne = np.array([0.64, 0.44, 0.28], dtype=np.float32)
    warm_gold      = np.array([0.88, 0.70, 0.34], dtype=np.float32)
    bright_bullion = np.array([1.00, 0.90, 0.54], dtype=np.float32)

    h3 = height[..., None]
    col = np.where(
        h3 < 0.48,
        rose_champagne + (warm_gold - rose_champagne) * (h3 / 0.48),
        warm_gold + (bright_bullion - warm_gold) * ((h3 - 0.48) / 0.52),
    )
    drape = 0.94 + 0.06 * np.sin(x * math.pi * 2.0 * 5.0)
    robe_albedo = np.clip(col * drape[..., None], 0.0, 1.0)
    save_rgb(robe_albedo, CHAR_DIR / "Groom_RoyalRobe.png")
    save_rgb(height_to_normal_map(height, strength=3.8), CHAR_DIR / "Groom_RoyalRobe_Normal.png")

    # Upgrade Groom_Body.png: preserve original skin hands & shoe regions while upgrading shirt to
    # smooth cream-gold tailored Av Katang vest with gold buttons & maroon Chong Kben upper pants!
    orig_path = CHAR_DIR / "Groom_Body.png"
    orig = np.asarray(Image.open(orig_path).convert("RGB"), dtype=np.float32) / 255.0
    gs = orig.shape[0]
    gy = np.linspace(0.0, 1.0, gs, dtype=np.float32)[:, None]
    gx = np.linspace(0.0, 1.0, gs, dtype=np.float32)[None, :]
    g_weave = silk_weave_noise(gs, 360.0, 260.0)

    # UV regions matching KhmerCharacterCloth.shader Mode 1 (v_unity = 1 - gy):
    v_u = 1.0 - gy
    is_hands = (v_u < 0.215) & ((gx < 0.225) | (gx > 0.775))
    is_shoe  = (v_u < 0.315) & (((gx >= 0.205) & (gx <= 0.335)) | ((gx >= 0.665) & (gx <= 0.795)))
    is_pants = (v_u >= 0.575) & ((gx < 0.315) | (gx > 0.685))

    # Rich cream-gold satin Av Katang inner jacket (exact Image 8!)
    satin_fold = 0.92 + 0.08 * np.cos((gx - 0.5) * math.pi * 6.0)
    vest_col = np.array([0.93, 0.81, 0.48], dtype=np.float32)[None, None, :] * satin_fold[..., None] * (0.94 + 0.10 * g_weave[..., None])
    # Crisp central placket & 5 embossed gold buttons
    placket = (np.abs(gx - 0.5) < 0.022) & (gy > 0.44) & (gy < 0.87)
    vest_col = np.where(placket[..., None], vest_col * 0.93 + np.array([0.06, 0.04, 0.0], dtype=np.float32), vest_col)
    for b_y in (0.50, 0.57, 0.64, 0.71, 0.78):
        rr = np.sqrt((gx - 0.5) ** 2 + (gy - b_y) ** 2)
        btn = (rr < 0.0095).astype(np.float32)
        vest_col = vest_col * (1.0 - btn[..., None]) + np.array([1.0, 0.86, 0.36], dtype=np.float32) * btn[..., None]

    # Deep maroon-brown ikat Chong Kben pants region on body UV
    pants_tex = generate_maroon_gold_sampot(
        gs,
        base_rgb=(0.34, 0.12, 0.13),
        shadow_rgb=(0.20, 0.07, 0.08),
        motif_rgb=(0.82, 0.62, 0.28),
        out_name="Groom_ChongKben.png",
        normal_name="Groom_ChongKben_Normal.png",
    )

    # Warm golden-tan Cambodian hand skin match
    warm_hands = np.clip(orig * np.array([1.02, 0.94, 0.84], dtype=np.float32), 0.0, 1.0)
    new_groom_body = np.where(is_hands[..., None], warm_hands, np.where(is_shoe[..., None], orig * 0.35, np.where(is_pants[..., None], pants_tex, vest_col)))
    save_rgb(new_groom_body, orig_path)


def generate_bride_body_and_ceremony_variants() -> None:
    """Upgrade Bride_Body.png + Bride_Sampot.png (Image 8 deep maroon & gold) + ceremony outfit textures."""
    # 1. Hero Bride Sampot (Image 8: deep royal maroon-burgundy silk + shimmering gold Hol motifs!)
    sampot_maroon = generate_maroon_gold_sampot(
        1024,
        base_rgb=(0.42, 0.10, 0.13),
        shadow_rgb=(0.24, 0.05, 0.07),
        motif_rgb=(0.95, 0.76, 0.28),
        out_name="Bride_Sampot.png",
        normal_name="Bride_Sampot_Normal.png",
    )

    # Update Bride_Body.png lower skirt region so zero beige edge ever peeks under her maroon Sampot!
    b_path = CHAR_DIR / "Bride_Body.png"
    b_orig = np.asarray(Image.open(b_path).convert("RGB"), dtype=np.float32) / 255.0
    bs = b_orig.shape[0]
    if sampot_maroon.shape[0] != bs:
        sampot_resized = np.asarray(Image.fromarray((sampot_maroon * 255).astype(np.uint8)).resize((bs, bs), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0
    else:
        sampot_resized = sampot_maroon

    by = np.linspace(0.0, 1.0, bs, dtype=np.float32)[:, None]
    bx = np.linspace(0.0, 1.0, bs, dtype=np.float32)[None, :]
    v_u = 1.0 - by
    is_lower_skirt = (v_u < 0.23) | ((v_u < 0.458) & ((bx < 0.312) | (bx > 0.688)))
    new_bride_body = np.where(is_lower_skirt[..., None], sampot_resized, b_orig)
    save_rgb(new_bride_body, b_path)

    # 2. Event 2 (Image 7): Silver-Blue Silk Sampot & Brocade
    generate_maroon_gold_sampot(
        512,
        base_rgb=(0.22, 0.34, 0.52),
        shadow_rgb=(0.12, 0.20, 0.34),
        motif_rgb=(0.86, 0.90, 0.96),
        out_name="Ceremony_SilverBlue_Sampot.png",
    )

    # 3. Event 3 & 4 (Image 2 - Monk Blessing): Vibrant Turquoise-Blue Chang Kben & Ivory Lace
    generate_maroon_gold_sampot(
        512,
        base_rgb=(0.08, 0.46, 0.64),
        shadow_rgb=(0.04, 0.28, 0.44),
        motif_rgb=(0.82, 0.92, 0.98),
        out_name="Ceremony_Turquoise_Sampot.png",
    )

    # 4. Event 5 (Image 1 - Hair Cutting): Soft Peach-Champagne Gold Silk
    generate_maroon_gold_sampot(
        512,
        base_rgb=(0.90, 0.62, 0.42),
        shadow_rgb=(0.72, 0.44, 0.26),
        motif_rgb=(1.00, 0.90, 0.58),
        out_name="Ceremony_PeachGold_Sampot.png",
    )


def paint_realistic_eyeball(arr: np.ndarray) -> None:
    """Replaces flat cartoon 2D circle eye at UV (0.26, 0.92 in image y) with realistic striated Cambodian iris."""
    h, w, _ = arr.shape
    # Eyeball UV island center in image space (top-left origin): x ~ 0.260, y ~ 0.920
    cx = int(w * 0.260)
    cy = int(h * 0.920)
    rad = int(w * 0.056)
    y0, y1 = max(0, cy - rad), min(h, cy + rad)
    x0, x1 = max(0, cx - rad), min(w, cx + rad)

    yy, xx = np.ogrid[y0:y1, x0:x1]
    dx = (xx - cx) / float(rad)
    dy = (yy - cy) / float(rad)
    r = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)

    inside = r <= 1.0
    # Warm natural sclera with subtle edge shadow & tiny capillary warmth
    sclera = np.zeros((y1 - y0, x1 - x0, 3), dtype=np.float32)
    sclera_v = np.clip(0.95 - 0.16 * (r ** 1.8), 0.72, 0.96)
    sclera[..., 0] = sclera_v
    sclera[..., 1] = sclera_v * 0.965
    sclera[..., 2] = sclera_v * 0.94

    # Rich dark amber-espresso Cambodian iris (r <= 0.48) with radial fibers & dark limbal ring
    iris_r = r / 0.48
    fibers = 0.5 + 0.5 * np.sin(ang * 46.0 + np.sin(iris_r * 9.0) * 0.7)
    crypts = 0.5 + 0.5 * np.cos(ang * 19.0 - iris_r * 5.0)
    iris_luma = np.clip(0.22 + 0.26 * (1.0 - np.abs(iris_r - 0.58) * 1.6) * (0.65 * fibers + 0.35 * crypts), 0.06, 0.48)
    # Limbal ring darkening at outer edge of iris
    limbal = 1.0 - 0.62 * np.clip((iris_r - 0.80) / 0.20, 0.0, 1.0)
    iris_col = np.stack([
        iris_luma * 1.05 * limbal,
        iris_luma * 0.62 * limbal,
        iris_luma * 0.34 * limbal,
    ], axis=-1)

    # Deep black pupil (r <= 0.19) + subtle crisp dual corneal catchlights
    pupil = r <= 0.19
    catch1 = ((dx + 0.11) ** 2 + (dy + 0.12) ** 2) < (0.048 ** 2)
    catch2 = ((dx - 0.10) ** 2 + (dy - 0.09) ** 2) < (0.022 ** 2)

    eye_patch = np.where((r <= 0.48)[..., None], iris_col, sclera)
    eye_patch = np.where(pupil[..., None], np.array([0.02, 0.02, 0.025], dtype=np.float32), eye_patch)
    eye_patch = np.where(catch1[..., None], np.array([0.99, 0.99, 1.0], dtype=np.float32), eye_patch)
    eye_patch = np.where(catch2[..., None], np.array([0.85, 0.88, 0.92], dtype=np.float32), eye_patch)

    patch = arr[y0:y1, x0:x1]
    arr[y0:y1, x0:x1] = np.where(inside[..., None], eye_patch, patch)


def remaster_heads_and_monk_assets() -> None:
    """Clean Bride_Head neck blotches, add Khmer bridal makeup (Image 8), upgrade Groom_Head, and build Monk + ElderSuit."""
    # 1. Remaster Bride_Head.png
    b_head_path = CHAR_DIR / "Bride_Head.png"
    bh_img = Image.open(b_head_path).convert("RGB")
    bh = np.asarray(bh_img, dtype=np.float32) / 255.0
    h, w, _ = bh.shape
    yy = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    xx = np.linspace(0.0, 1.0, w, dtype=np.float32)[None, :]

    # Clean dark grey/black stubble artifacts on Bride's neck & shoulders (y in [0.36..0.76], outside ears/face)
    neck_zone = (yy > 0.36) & (yy < 0.84) & ~((xx > 0.34) & (xx < 0.66) & (yy < 0.48)) & ~((yy > 0.64) & (xx < 0.38))
    blurred = np.asarray(bh_img.filter(ImageFilter.GaussianBlur(radius=14)), dtype=np.float32) / 255.0
    luma = bh[..., 0] * 0.299 + bh[..., 1] * 0.587 + bh[..., 2] * 0.114
    blur_luma = blurred[..., 0] * 0.299 + blurred[..., 1] * 0.587 + blurred[..., 2] * 0.114
    dark_speck = neck_zone & (luma < blur_luma - 0.025)
    clean_skin = np.array([0.84, 0.64, 0.50], dtype=np.float32)
    bh = np.where(dark_speck[..., None], blurred * 0.65 + clean_skin * 0.35, bh)
    # Smooth any remaining neck blotchiness softly
    soft_neck = (yy > 0.44) & (yy < 0.72) & ((xx < 0.34) | (xx > 0.66))
    bh = np.where(soft_neck[..., None], bh * 0.45 + blurred * 0.55, bh)

    # Image 8 Khmer Bridal Makeup: rich velvet crimson-berry lip tint (x in [0.44..0.56], y in [0.37..0.44])
    lip_mask = np.exp(-(((xx - 0.500) / 0.043) ** 2 + ((yy - 0.405) / 0.021) ** 2))
    redness = np.clip((bh[..., 0] - bh[..., 1] * 1.08) * 5.5, 0.0, 1.0)
    true_lip = np.clip(lip_mask * (0.35 + 0.65 * redness), 0.0, 1.0)
    berry_crimson = np.array([0.56, 0.11, 0.15], dtype=np.float32)
    bh = bh * (1.0 - true_lip[..., None] * 0.72) + berry_crimson * (true_lip[..., None] * 0.72)

    # Soft warm bridal cheek blush & golden highlighter
    blush_l = np.exp(-(((xx - 0.395) / 0.055) ** 2 + ((yy - 0.335) / 0.045) ** 2))
    blush_r = np.exp(-(((xx - 0.605) / 0.055) ** 2 + ((yy - 0.335) / 0.045) ** 2))
    blush = np.clip(blush_l + blush_r, 0.0, 1.0) * 0.16
    bh = bh * (1.0 - blush[..., None]) + np.array([0.88, 0.44, 0.42], dtype=np.float32) * blush[..., None]

    paint_realistic_eyeball(bh)
    save_rgb(bh, b_head_path)

    # 2. Remaster Groom_Head.png (warm golden-tan Cambodian skin & realistic dark-brown iris)
    g_head_path = CHAR_DIR / "Groom_Head.png"
    gh_img = Image.open(g_head_path).convert("RGB")
    gh = np.asarray(gh_img, dtype=np.float32) / 255.0
    g_luma = gh[..., 0] * 0.299 + gh[..., 1] * 0.587 + gh[..., 2] * 0.114
    is_skin = (g_luma > 0.22) & ~((xx < 0.38) & (yy > 0.64))
    # Warm Cambodian golden-bronze skin grading + darker jet-black hair at temples
    warm_groom = np.stack([gh[..., 0] * 0.96, gh[..., 1] * 0.89, gh[..., 2] * 0.80], axis=-1)
    is_hair = (g_luma <= 0.22) & (yy < 0.62)
    gh = np.where(is_skin[..., None], warm_groom, np.where(is_hair[..., None], gh * 0.55, gh))
    paint_realistic_eyeball(gh)
    save_rgb(gh, g_head_path)

    # 3. Create Monk_Head.png (clean shaven Buddhist Monk head for Event 4 - Sotr Mun!)
    monk_head = gh.copy()
    # Replace upper hair UV cap (yy < 0.48 where hair was dark) with smooth warm shaven scalp + subtle follicle tone!
    scalp_tone = np.array([0.66, 0.52, 0.41], dtype=np.float32)
    crown_grad = 0.88 + 0.12 * np.cos((xx - 0.5) * math.pi)
    scalp_col = scalp_tone[None, None, :] * crown_grad[..., None]
    hair_cap_zone = (yy < 0.47) & (g_luma < 0.26) & ~((xx > 0.36) & (xx < 0.64) & (yy > 0.23))
    monk_head = np.where(hair_cap_zone[..., None], scalp_col, monk_head)
    # Smooth transition halo at hairline
    m_pil = Image.fromarray((np.clip(monk_head, 0, 1) * 255).astype(np.uint8))
    m_blur = np.asarray(m_pil.filter(ImageFilter.GaussianBlur(radius=6)), dtype=np.float32) / 255.0
    halo = (yy < 0.46) & (g_luma < 0.34) & ~((xx > 0.37) & (xx < 0.63) & (yy > 0.24))
    monk_head = np.where(halo[..., None], monk_head * 0.35 + m_blur * 0.65, monk_head)
    paint_realistic_eyeball(monk_head)
    save_rgb(monk_head, CHAR_DIR / "Monk_Head.png")

    # 4. Create Monk_Body.png & Monk_SaffronRobe.png (Image 2: Saffron-Ochre Civara Buddhist Monk Robes!)
    saffron_weave = silk_weave_noise(512, 260.0, 220.0)
    sy = np.linspace(0.0, 1.0, 512, dtype=np.float32)[:, None]
    sx = np.linspace(0.0, 1.0, 512, dtype=np.float32)[None, :]
    folds = 0.82 + 0.18 * (0.5 + 0.5 * np.sin(sx * math.pi * 2.0 * 7.0 + np.sin(sy * 8.0) * 0.6))
    saffron_col = np.array([0.92, 0.44, 0.05], dtype=np.float32)[None, None, :] * folds[..., None] * (0.92 + 0.14 * saffron_weave[..., None])
    save_rgb(saffron_col, CHAR_DIR / "Monk_SaffronRobe.png")

    # Monk_Body: bare warm-tan right arm/chest + saffron inner Antaravasaka cloth
    orig_m_body = np.asarray(Image.open(CHAR_DIR / "GuestM1_Body.png").convert("RGB"), dtype=np.float32) / 255.0
    ms = orig_m_body.shape[0]
    my = np.linspace(0.0, 1.0, ms, dtype=np.float32)[:, None]
    mx = np.linspace(0.0, 1.0, ms, dtype=np.float32)[None, :]
    mv_u = 1.0 - my
    m_hands = (mv_u < 0.215) & ((mx < 0.225) | (mx > 0.775))
    m_shoe  = (mv_u < 0.315) & (((mx >= 0.205) & (mx <= 0.335)) | ((mx >= 0.665) & (mx <= 0.795)))
    m_pants = (mv_u >= 0.575) & ((mx < 0.315) | (mx > 0.685))
    # Monks sit barefoot on woven mats (skin-toned feet) with deep ochre lower robe & bare right shoulder/arm!
    monk_skin = np.array([0.70, 0.52, 0.39], dtype=np.float32)[None, None, :]
    saffron_body = np.array([0.88, 0.40, 0.05], dtype=np.float32)[None, None, :] * (0.88 + 0.12 * np.sin(mx * 32.0)[..., None])
    deep_ochre = np.array([0.76, 0.31, 0.04], dtype=np.float32)[None, None, :] * (0.88 + 0.12 * np.sin(my * 28.0)[..., None])
    # Right sleeve / right chest bare skin (mx < 0.42 on torso/sleeve UV)
    bare_right = (~m_pants) & (~m_hands) & (~m_shoe) & (mx < 0.44)
    monk_body = np.where(
        m_hands[..., None] | m_shoe[..., None] | bare_right[..., None],
        np.where(m_hands[..., None], orig_m_body * np.array([0.96, 0.88, 0.78]), monk_skin),
        np.where(m_pants[..., None], deep_ochre, saffron_body),
    )
    save_rgb(monk_body, CHAR_DIR / "Monk_Body.png")

    # 5. Create ElderSuit_Body.png (Image 1: Formal dark charcoal suit, crisp white shirt & silver-grey tie!)
    suit_col = np.array([0.11, 0.11, 0.13], dtype=np.float32)[None, None, :] * (0.92 + 0.08 * np.cos(mx * 24.0)[..., None])
    shirt_v = (np.abs(mx - 0.5) < 0.068) & (my > 0.42) & (my < 0.76)
    tie_mask = (np.abs(mx - 0.5) < 0.018) & (my > 0.46) & (my < 0.75)
    lapel_line = (np.abs(np.abs(mx - 0.5) - 0.072) < 0.008) & (my > 0.42) & (my < 0.78)
    suit_top = np.where(shirt_v[..., None], np.array([0.95, 0.95, 0.96], dtype=np.float32), suit_col)
    suit_top = np.where(tie_mask[..., None], np.array([0.62, 0.64, 0.68], dtype=np.float32), suit_top)
    suit_top = np.where(lapel_line[..., None], np.array([0.05, 0.05, 0.06], dtype=np.float32), suit_top)
    elder_suit = np.where(
        m_hands[..., None],
        orig_m_body * np.array([0.98, 0.90, 0.82]),
        np.where(m_shoe[..., None], np.array([0.06, 0.05, 0.05], dtype=np.float32), np.where(m_pants[..., None], suit_col * 0.92, suit_top)),
    )
    save_rgb(elder_suit, CHAR_DIR / "ElderSuit_Body.png")


if __name__ == "__main__":
    print("[KhmerArtRemaster] Generating 2048/1024 PBR Khmer wedding silk, brocade & character textures...")
    CHAR_DIR.mkdir(parents=True, exist_ok=True)
    generate_bride_royal_sbai(1024)
    generate_groom_royal_robe_and_body(1024)
    generate_bride_body_and_ceremony_variants()
    remaster_heads_and_monk_assets()
    print("[KhmerArtRemaster] All character & garment textures generated successfully!")
