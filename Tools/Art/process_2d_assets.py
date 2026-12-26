"""Deterministic 2D Gemini art sheet slicer, border flood-fill alpha cutout & crisp 2D vending machine builder.

Requires only Python 3 + Pillow (PIL). Run from repo root:
    python3 Tools/Art/process_2d_assets.py
"""

from collections import deque
import math
import os
from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")
RAW_DIR = "/home/marcel-klein/.gemini/antigravity/brain/06885551-9d0a-4b17-bb9b-e3e88e832fa7"

RAW_FILES = {
    "menu_alley": "raw_menu_alley_1798284134483.jpg",
    "robot_sheet": "raw_robot_sheet_1798284136764.jpg",
    "snacks_regular": "raw_snacks_regular_1798284137503.jpg",
    "snacks_special": "raw_snacks_special_1798284139800.jpg",
    "ui_icons": "raw_ui_icons_v2_1798284151306.jpg",
}


def is_bg_pixel(r: int, g: int, b: int, white_thresh: int = 236, sat_thresh: int = 26) -> bool:
    hi = max(r, g, b)
    lo = min(r, g, b)
    return lo >= white_thresh and (hi - lo) <= sat_thresh


def border_flood_cutout(img: Image.Image, white_thresh: int = 232, sat_thresh: int = 30) -> Image.Image:
    """Remove only white background pixels connected to the image border.

    Interior white highlights, clock dials, eye sparkles, and wrapper stripes remain
    100% opaque because dark cel outlines stop the flood fill cleanly.
    """
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()
    visited = bytearray(w * h)
    q = deque()

    def try_seed(x: int, y: int) -> None:
        idx = y * w + x
        if visited[idx]:
            return
        r, g, b, a = px[x, y]
        if a < 10 or is_bg_pixel(r, g, b, white_thresh, sat_thresh):
            visited[idx] = 1
            q.append((x, y))

    for x in range(w):
        try_seed(x, 0)
        try_seed(x, h - 1)
    for y in range(h):
        try_seed(0, y)
        try_seed(w - 1, y)

    while q:
        x, y = q.popleft()
        px[x, y] = (0, 0, 0, 0)
        if x > 0:
            try_seed(x - 1, y)
        if x + 1 < w:
            try_seed(x + 1, y)
        if y > 0:
            try_seed(x, y - 1)
        if y + 1 < h:
            try_seed(x, y + 1)

    # Defringe 1px near-white halo pixels directly touching transparent pixels
    to_fade = []
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            hi, lo = max(r, g, b), min(r, g, b)
            if lo >= 205 and (hi - lo) <= 32:
                neighbors_clear = (
                    px[x - 1, y][3] == 0
                    or px[x + 1, y][3] == 0
                    or px[x, y - 1][3] == 0
                    or px[x, y + 1][3] == 0
                )
                if neighbors_clear:
                    to_fade.append((x, y, r, g, b))
    for x, y, r, g, b in to_fade:
        # Soft feather into dark-navy outline tone instead of white fringe
        px[x, y] = (18, 22, 42, 110)

    # Second quick pass: remove pure isolated bright fringe specks on edge
    to_clear = []
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            if min(r, g, b) >= 228 and (max(r, g, b) - min(r, g, b)) <= 24:
                clear_cnt = sum(
                    1
                    for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))
                    if px[nx, ny][3] == 0
                )
                if clear_cnt >= 2:
                    to_clear.append((x, y))
    for x, y in to_clear:
        px[x, y] = (0, 0, 0, 0)

    return rgba


def fit_centered(rgba: Image.Image, out_w: int, out_h: int, fill_ratio: float = 0.88) -> Image.Image:
    bbox = rgba.getbbox()
    if bbox is None:
        return Image.new("RGBA", (out_w, out_h), (0, 0, 0, 0))
    crop = rgba.crop(bbox)
    cw, ch = crop.size
    max_w = max(1, int(out_w * fill_ratio))
    max_h = max(1, int(out_h * fill_ratio))
    scale = min(max_w / cw, max_h / ch)
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    resized = crop.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (out_w, out_h), (0, 0, 0, 0))
    ox = (out_w - nw) // 2
    oy = (out_h - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def extract_grid_cell(sheet: Image.Image, cols: int, rows: int, col: int, row: int, pad_px: int = 8) -> Image.Image:
    sw, sh = sheet.size
    cw = sw / cols
    ch = sh / rows
    x0 = max(0, int(round(col * cw)) + pad_px)
    y0 = max(0, int(round(row * ch)) + pad_px)
    x1 = min(sw, int(round((col + 1) * cw)) - pad_px)
    y1 = min(sh, int(round((row + 1) * ch)) - pad_px)
    return sheet.crop((x0, y0, x1, y1))


def make_arm_glow_overlay(arm_rgba: Image.Image) -> Image.Image:
    """Create a crisp additive neon edge-glow mask matching the robot arm's cyan & pink stripes."""
    w, h = arm_rgba.size
    src = arm_rgba.load()
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gp = glow.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = src[x, y]
            if a < 80:
                continue
            sat = max(r, g, b) - min(r, g, b)
            # Highlight cyan/pink/mint saturated neon stripes on the 2D arm
            is_cyan = (b > 170 and g > 140 and r < 150 and sat > 65)
            is_pink = (r > 180 and b > 100 and g < 130 and sat > 70)
            if is_cyan or is_pink:
                gp[x, y] = (255, 255, 255, 220)
    # Soft outer bloom halo
    halo = glow.filter(ImageFilter.GaussianBlur(radius=9))
    combined = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    combined.alpha_composite(halo)
    combined.alpha_composite(glow)
    return combined


def process_menu_alley() -> str:
    src_path = os.path.join(RAW_DIR, RAW_FILES["menu_alley"])
    img = Image.open(src_path).convert("RGB")
    tw, th = 1080, 1920
    sw, sh = img.size
    # Center-crop to exact 9:16 portrait
    target_aspect = tw / th
    src_aspect = sw / sh
    if src_aspect > target_aspect:
        nw = int(round(sh * target_aspect))
        x0 = (sw - nw) // 2
        img = img.crop((x0, 0, x0 + nw, sh))
    else:
        nh = int(round(sw / target_aspect))
        y0 = (sh - nh) // 2
        img = img.crop((0, y0, sw, y0 + nh))
    img = img.resize((tw, th), Image.Resampling.LANCZOS)

    # Gentle top/bottom vignette so title, BEST/COINS & bottom buttons read cleanly without harsh boxes
    overlay = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    for y in range(280):
        a = int(115 * (1.0 - y / 280.0) ** 1.6)
        draw.line([(0, y), (tw, y)], fill=(8, 10, 26, a))
    for y in range(th - 560, th):
        t = (y - (th - 560)) / 560.0
        a = int(150 * t ** 1.35)
        draw.line([(0, y), (tw, y)], fill=(8, 10, 26, a))

    out = Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")
    dst = os.path.join(OUT_DIR, "menu_alley_bg.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def process_robot_sheet() -> list[str]:
    sheet = Image.open(os.path.join(RAW_DIR, RAW_FILES["robot_sheet"])).convert("RGBA")
    mapping = [
        (0, 0, "menu_robot_idle.png"),
        (1, 0, "menu_robot_blink.png"),
        (0, 1, "menu_robot_happy.png"),
        (1, 1, "menu_robot_miss.png"),
    ]
    out_paths = []
    for col, row, name in mapping:
        cell = extract_grid_cell(sheet, 2, 2, col, row, pad_px=12)
        cut = border_flood_cutout(cell, white_thresh=232, sat_thresh=30)
        final = fit_centered(cut, 512, 512, fill_ratio=0.88)
        dst = os.path.join(OUT_DIR, name)
        final.save(dst, "PNG", optimize=True)
        out_paths.append(dst)
    return out_paths


def _draw_thick_capsule(d: ImageDraw.ImageDraw, p0, p1, radius: float, fill, outline, out_w: int):
    x0, y0 = p0
    x1, y1 = p1
    dx, dy = x1 - x0, y1 - y0
    ln = math.hypot(dx, dy) or 1.0
    nx, ny = -dy / ln, dx / ln
    # Outer ink silhouette
    ro = radius + out_w
    d.polygon(
        [(x0 + nx * ro, y0 + ny * ro), (x1 + nx * ro, y1 + ny * ro), (x1 - nx * ro, y1 - ny * ro), (x0 - nx * ro, y0 - ny * ro)],
        fill=outline,
    )
    d.ellipse([x0 - ro, y0 - ro, x0 + ro, y0 + ro], fill=outline)
    d.ellipse([x1 - ro, y1 - ro, x1 + ro, y1 + ro], fill=outline)
    # Inner fill
    d.polygon(
        [(x0 + nx * radius, y0 + ny * radius), (x1 + nx * radius, y1 + ny * radius), (x1 - nx * radius, y1 - ny * radius), (x0 - nx * radius, y0 - ny * radius)],
        fill=fill,
    )
    d.ellipse([x0 - radius, y0 - radius, x0 + radius, y0 + radius], fill=fill)
    d.ellipse([x1 - radius, y1 - radius, x1 + radius, y1 + radius], fill=fill)


def process_robot_arms() -> list[str]:
    """Draw a crisp 2D cel-shaded vector robot arm matching the Gemini robot mascot palette & ink outlines."""
    W, H = 512, 1024
    SS = 2
    w, h = W * SS, H * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = (15, 19, 38, 255)
    cream = (242, 236, 222, 255)
    cream_shade = (206, 198, 180, 255)
    slate = (38, 46, 74, 255)
    gold = (255, 190, 56, 255)
    mint = (56, 214, 184, 255)
    cyan = (30, 200, 255, 255)
    pink = (255, 45, 149, 255)

    ow = 18  # Bold cel outline matching mascot sheet

    # Key anatomical pivots (left arm rising from bottom-left -> top-right pincer)
    shoulder = (140, 1980)
    elbow = (360, 1290)
    wrist = (510, 740)

    # Lower arm segment
    _draw_thick_capsule(d, shoulder, elbow, 118, cream, ink, ow)
    # Cel shade stripe on right edge of lower arm
    _draw_thick_capsule(d, (shoulder[0] + 46, shoulder[1] + 8), (elbow[0] + 46, elbow[1] + 8), 38, cream_shade, cream_shade, 0)
    # Wrist cuff badge
    _draw_thick_capsule(d, (205, 1690), (265, 1500), 62, slate, ink, 12)
    _draw_thick_capsule(d, (218, 1650), (252, 1540), 20, mint, mint, 0)
    # Cyan neon accent line along outer edge of lower arm
    _draw_thick_capsule(d, (66, 1910), (275, 1340), 16, cyan, ink, 6)

    # Forearm segment
    _draw_thick_capsule(d, elbow, wrist, 98, cream, ink, ow)
    _draw_thick_capsule(d, (elbow[0] + 38, elbow[1]), (wrist[0] + 38, wrist[1]), 30, cream_shade, cream_shade, 0)
    # Hot-pink neon accent line along outer edge of forearm
    _draw_thick_capsule(d, (304, 1210), (452, 800), 15, pink, ink, 6)

    # Pincer claws (friendly rounded 2-finger claw reaching right!)
    top_knuckle = (690, 495)
    top_tip = (875, 560)
    bot_knuckle = (725, 760)
    bot_tip = (895, 695)

    _draw_thick_capsule(d, wrist, top_knuckle, 46, cream, ink, ow)
    _draw_thick_capsule(d, top_knuckle, top_tip, 40, cream, ink, ow)
    d.ellipse([top_tip[0] - 52, top_tip[1] - 52, top_tip[0] + 52, top_tip[1] + 52], fill=gold, outline=ink, width=14)

    _draw_thick_capsule(d, wrist, bot_knuckle, 46, cream, ink, ow)
    _draw_thick_capsule(d, bot_knuckle, bot_tip, 40, cream, ink, ow)
    d.ellipse([bot_tip[0] - 52, bot_tip[1] - 52, bot_tip[0] + 52, bot_tip[1] + 52], fill=gold, outline=ink, width=14)

    # Knuckle discs
    for kx, ky in (top_knuckle, bot_knuckle):
        d.ellipse([kx - 42, ky - 42, kx + 42, ky + 42], fill=slate, outline=ink, width=12)

    # Elbow ring joint
    ex, ey = elbow
    d.ellipse([ex - 165, ey - 165, ex + 165, ey + 165], fill=slate, outline=ink, width=ow)
    d.ellipse([ex - 122, ey - 122, ex + 122, ey + 122], fill=gold, outline=ink, width=12)
    d.ellipse([ex - 68, ey - 68, ex + 68, ey + 68], fill=slate, outline=ink, width=10)
    d.ellipse([ex - 36, ey - 36, ex + 36, ey + 36], fill=cyan)

    # Wrist ring joint
    wx, wy = wrist
    d.ellipse([wx - 118, wy - 118, wx + 118, wy + 118], fill=slate, outline=ink, width=ow)
    d.ellipse([wx - 76, wy - 76, wx + 76, wy + 76], fill=mint, outline=ink, width=10)
    d.ellipse([wx - 34, wy - 34, wx + 34, wy + 34], fill=(245, 255, 255, 255))

    left = im.resize((W, H), Image.Resampling.LANCZOS)
    right = left.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    left_glow = make_arm_glow_overlay(left)
    right_glow = left_glow.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    paths = []
    for name, img_out in [
        ("robot_arm_left.png", left),
        ("robot_arm_right.png", right),
        ("robot_arm_left_glow.png", left_glow),
        ("robot_arm_right_glow.png", right_glow),
    ]:
        dst = os.path.join(OUT_DIR, name)
        img_out.save(dst, "PNG", optimize=True)
        paths.append(dst)
    return paths


def process_grid_sheet(raw_name: str, cols: int, rows: int, mapping: list[tuple[int, int, str]], out_size: int, fill_ratio: float) -> list[str]:
    sheet = Image.open(os.path.join(RAW_DIR, raw_name)).convert("RGBA")
    out_paths = []
    for col, row, name in mapping:
        cell = extract_grid_cell(sheet, cols, rows, col, row, pad_px=8)
        cut = border_flood_cutout(cell, white_thresh=232, sat_thresh=30)
        final = fit_centered(cut, out_size, out_size, fill_ratio=fill_ratio)
        dst = os.path.join(OUT_DIR, name)
        final.save(dst, "PNG", optimize=True)
        out_paths.append(dst)
    return out_paths


def draw_crisp_2d_vending_machine() -> str:
    """Draw a clean, grain-free 2D cel-shaded 80s Snack Vending Machine (1080x1920 RGB)
    aligned pixel-exactly with Game.unity calibrated columns & shelf heights.

    Unity Background world mapping: X [-12.235, +12.235], Y [-18.94, +18.94].
    COL_XS = [-7.85, -1.70, 4.45], SHELF_REST_YS = [13.55, 8.55, 3.45, -1.60, -6.70].
    """
    W, H = 1080, 1920
    SS = 2  # 2x supersampling for ultra-crisp anti-aliased outlines!
    w, h = W * SS, H * SS

    def wx_to_px(wx: float) -> float:
        return ((wx + 12.235) / 24.47) * w

    def wy_to_py(wy: float) -> float:
        return ((18.94 - wy) / 37.88) * h

    ink = (10, 12, 28)
    chassis = (22, 27, 56)
    chassis_hi = (36, 44, 86)
    bezel = (14, 17, 38)
    interior = (12, 16, 36)
    wall = (24, 30, 62)
    wall_shade = (16, 20, 44)
    shelf_top = (42, 52, 98)
    shelf_lip = (28, 35, 70)
    rail_metal = (130, 162, 218)
    coil_metal = (158, 178, 224)

    cyan = (30, 200, 255)
    pink = (255, 45, 149)
    gold = (255, 184, 46)
    mint = (40, 229, 192)
    violet = (157, 78, 221)

    img = Image.new("RGB", (w, h), chassis)
    d = ImageDraw.Draw(img)

    # Subtle outer cabinet bevel & pinstripe
    d.rounded_rectangle([12, 12, w - 12, h - 12], radius=48, fill=chassis, outline=ink, width=10)
    d.rounded_rectangle([26, 26, w - 26, h - 26], radius=40, fill=chassis, outline=violet, width=6)

    # Top HUD bezel recess (Z +15.36 .. +18.08)
    hy0, hy1 = int(wy_to_py(18.18)), int(wy_to_py(15.26))
    d.rounded_rectangle([54, hy0, w - 54, hy1], radius=28, fill=bezel, outline=ink, width=8)
    d.line([92, hy0 + 6, w - 92, hy0 + 6], fill=cyan, width=6)
    d.line([92, hy1 - 6, w - 92, hy1 - 6], fill=pink, width=6)

    # Glass display window (X -10.95 .. +7.55, Y -12.65 .. +14.85)
    vx0, vx1 = int(wx_to_px(-10.95)), int(wx_to_px(7.55))
    vy0, vy1 = int(wy_to_py(14.85)), int(wy_to_py(-12.65))
    d.rounded_rectangle([vx0 - 10, vy0 - 10, vx1 + 10, vy1 + 10], radius=24, fill=bezel, outline=ink, width=8)
    d.rounded_rectangle([vx0, vy0, vx1, vy1], radius=18, fill=interior)

    col_xs = [-7.85, -1.70, 4.45]
    shelf_ys = [13.55, 8.55, 3.45, -1.60, -6.70]
    vanish_x = wx_to_px(-1.70)

    # Subtle vertical bay background panels
    bay_edges_wx = [-10.95, -4.775, 1.375, 7.55]
    for c_idx in range(3):
        bx0 = int(wx_to_px(bay_edges_wx[c_idx]))
        bx1 = int(wx_to_px(bay_edges_wx[c_idx + 1]))
        if c_idx == 1:
            d.rectangle([bx0 + 6, vy0 + 8, bx1 - 6, vy1 - 8], fill=(15, 20, 44))

    # 5 crisp 2D cel-shaded perspective shelves + guide rails + helical coils
    for s_idx, ry in enumerate(shelf_ys):
        lip_y = int(wy_to_py(ry - 1.52))
        back_y = lip_y - 104
        wall_top_y = max(vy0 + 16, lip_y - 310)

        # Back recessed horizontal shadow band under each shelf
        d.rectangle([vx0 + 4, lip_y + 20, vx1 - 4, lip_y + 52], fill=(8, 10, 24))

        # Perspective shelf deck polygon
        d.polygon(
            [(vx0 + 4, lip_y), (vx1 - 4, lip_y), (vx1 - 24, back_y), (vx0 + 24, back_y)],
            fill=shelf_top,
            outline=ink,
        )

        for c_idx, cx_w in enumerate(col_xs):
            cx = wx_to_px(cx_w)
            accent = pink if c_idx == 1 else cyan
            shift = (vanish_x - cx) * 0.08

            # Side divider walls receding in clean 2D perspective
            if c_idx > 0:
                div_x = int(wx_to_px(bay_edges_wx[c_idx]))
                div_back_x = int(div_x + (vanish_x - div_x) * 0.10)
                d.polygon(
                    [(div_x - 8, lip_y), (div_x + 8, lip_y), (div_back_x + 5, back_y), (div_back_x - 5, back_y)],
                    fill=wall_shade,
                    outline=ink,
                )
                d.line([(div_x, lip_y - 8), (div_x, wall_top_y)], fill=chassis_hi, width=5)

            # Twin crisp metallic conveyor rails
            for rdir in (-1, 1):
                rf = cx + rdir * 136
                rb = cx + rdir * 108 + shift
                d.line([(rf, lip_y - 6), (rb, back_y + 12)], fill=rail_metal, width=10)
                d.line([(rf, lip_y - 6), (rb, back_y + 12)], fill=accent, width=4)

            # Clean vector helical dispenser coil rings inside bay
            for k in range(6):
                t = k / 5.0
                cy_ring = (lip_y - 16) + t * (back_y + 24 - (lip_y - 16))
                cx_ring = cx + shift * t
                rx = 58 * (1.0 - t * 0.25)
                ry_r = 28 * (1.0 - t * 0.20)
                d.arc(
                    [cx_ring - rx, cy_ring - ry_r * 1.4, cx_ring + rx, cy_ring + ry_r * 0.7],
                    start=195,
                    end=345,
                    fill=coil_metal if k % 2 == 0 else accent,
                    width=7 if k < 2 else 5,
                )

            # Price-tag front badge on shelf lip
            d.rounded_rectangle([cx - 64, lip_y + 2, cx + 64, lip_y + 28], radius=8, fill=bezel, outline=ink, width=4)
            d.rounded_rectangle([cx - 46, lip_y + 10, cx + 46, lip_y + 20], radius=5, fill=accent)

        # Front metallic shelf lip bar
        d.rectangle([vx0 + 4, lip_y - 2, vx1 - 4, lip_y + 22], outline=ink, width=5)
        d.line([(vx0 + 8, lip_y + 2), (vx1 - 8, lip_y + 2)], fill=(70, 86, 150), width=4)

    # Crisp glass window diagonal cel highlight sheen (very subtle)
    glass_ov = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glass_ov)
    gd.polygon([(vx0 + 40, vy0 + 20), (vx0 + 250, vy0 + 20), (vx0 + 80, vy1 - 20), (vx0 + 18, vy1 - 20)], fill=(180, 225, 255, 16))
    gd.polygon([(vx0 + 285, vy0 + 20), (vx0 + 345, vy0 + 20), (vx0 + 175, vy1 - 20), (vx0 + 125, vy1 - 20)], fill=(180, 225, 255, 10))
    img = Image.alpha_composite(img.convert("RGBA"), glass_ov).convert("RGB")
    d = ImageDraw.Draw(img)

    # Window neon outline border
    d.rounded_rectangle([vx0, vy0, vx1, vy1], radius=18, outline=cyan, width=7)
    d.line([(vx0 + 20, vy1), (vx1 - 20, vy1)], fill=pink, width=7)
    d.line([(vx1, vy0 + 20), (vx1, vy1 - 20)], fill=pink, width=7)

    # Right control panel (X +7.95 .. +11.65)
    rx0, rx1 = int(wx_to_px(7.95)), int(wx_to_px(11.65))
    rcx = (rx0 + rx1) // 2
    d.rounded_rectangle([rx0, vy0, rx1, vy1], radius=22, fill=chassis_hi, outline=ink, width=8)
    d.rounded_rectangle([rx0 + 8, vy0 + 8, rx1 - 8, vy1 - 8], radius=16, fill=(20, 25, 52))

    # Top 3 status LEDs (Y = 14.2, 13.3, 12.4)
    for ly_w, col in [(14.2, pink), (13.3, gold), (12.4, mint)]:
        ly = int(wy_to_py(ly_w))
        d.ellipse([rcx - 32, ly - 32, rcx + 32, ly + 32], fill=bezel, outline=ink, width=5)
        d.ellipse([rcx - 19, ly - 19, rcx + 19, ly + 19], fill=col)

    # Mini LED readout frame (X center = 10.12 -> rcx, Y = 7.35)
    dy0, dy1 = int(wy_to_py(8.55)), int(wy_to_py(6.15))
    d.rounded_rectangle([rx0 + 26, dy0, rx1 - 26, dy1], radius=16, fill=bezel, outline=cyan, width=6)

    # 3x4 keypad grid (Y 5.1 .. 2.3)
    for r in range(4):
        for c in range(3):
            kx = rcx + (c - 1) * 70
            ky = int(wy_to_py(4.95 - r * 0.78))
            d.rounded_rectangle([kx - 26, ky - 24, kx + 26, ky + 24], radius=9, fill=(44, 54, 102), outline=ink, width=5)
            d.line([(kx - 16, ky - 14), (kx + 16, ky - 14)], fill=(86, 104, 176), width=3)

    # Coin slot (Y = 0.05)
    csy = int(wy_to_py(0.05))
    d.rounded_rectangle([rcx - 56, csy - 88, rcx + 56, csy + 88], radius=18, fill=bezel, outline=pink, width=6)
    d.rounded_rectangle([rcx - 10, csy - 46, rcx + 10, csy + 46], radius=6, fill=gold)

    # Coin return flap (Y = -6.2)
    cry = int(wy_to_py(-6.2))
    d.rounded_rectangle([rcx - 94, cry - 88, rcx + 94, cry + 88], radius=20, fill=bezel, outline=violet, width=6)

    # Lower louver vents
    for i in range(6):
        vy_l = int(wy_to_py(-14.2 - i * 0.56))
        d.rounded_rectangle([rx0 + 34, vy_l - 8, rx1 - 34, vy_l + 8], radius=6, fill=bezel)

    # Bottom dispenser chute (X -10.5 .. +7.1, Y -13.9 .. -17.6)
    cy0, cy1 = int(wy_to_py(-13.8)), int(wy_to_py(-17.6))
    d.rounded_rectangle([vx0 + 18, cy0, vx1 - 18, cy1], radius=28, fill=bezel, outline=ink, width=8)
    d.rounded_rectangle([vx0 + 26, cy0 + 8, vx1 - 26, cy1 - 8], radius=22, outline=violet, width=5)
    d.line([(vx0 + 70, cy0 + 16), (vx1 - 70, cy0 + 16)], fill=pink, width=6)

    out = img.resize((W, H), Image.Resampling.LANCZOS)
    dst = os.path.join(OUT_DIR, "vendingmachine_neon.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    outputs = []
    outputs.append(process_menu_alley())
    outputs.extend(process_robot_sheet())
    outputs.extend(process_robot_arms())
    outputs.extend(
        process_grid_sheet(
            RAW_FILES["snacks_regular"],
            3,
            2,
            [
                (0, 0, "snack_soda.png"),
                (1, 0, "snack_chocolate.png"),
                (2, 0, "snack_chips.png"),
                (0, 1, "snack_nuts.png"),
                (1, 1, "snack_candy.png"),
            ],
            512,
            0.90,
        )
    )
    outputs.extend(
        process_grid_sheet(
            RAW_FILES["snacks_special"],
            3,
            2,
            [
                (0, 0, "powerup_magnet.png"),
                (1, 0, "powerup_clock.png"),
                (2, 0, "hazard_toxic_can.png"),
                (0, 1, "malus_shrink.png"),
                (1, 1, "malus_skew.png"),
            ],
            512,
            0.90,
        )
    )
    outputs.extend(
        process_grid_sheet(
            RAW_FILES["ui_icons"],
            4,
            2,
            [
                (0, 0, "icon_clock.png"),
                (1, 0, "icon_score.png"),
                (2, 0, "icon_combo.png"),
                (3, 0, "icon_trophy.png"),
                (0, 1, "icon_coin.png"),
                (1, 1, "icon_shop_bag.png"),
                (2, 1, "icon_mode_bolt.png"),
            ],
            256,
            0.90,
        )
    )
    outputs.append(draw_crisp_2d_vending_machine())

    print(f"[2D-PIPELINE] Processed {len(outputs)} cohesive 2D assets:")
    for p in outputs:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
