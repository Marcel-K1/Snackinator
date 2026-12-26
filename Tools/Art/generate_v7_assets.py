"""V7 targeted 2D asset helpers:
- Shape-matched city neon light masks extracted pixel-for-pixel from Assets/Sprites/menu_alley_bg.png
- Pixel-identical Robot Look-Up pose derived from Assets/Sprites/menu_robot_idle.png
- Mascot-matched 2D cel-shaded robot arms with mint-teal hands & tip spotlight emitter
- Razor-sharp horizontal LED tube strip (vfx_led_strip.png) & narrow arm-tip beam (vfx_arm_tip_beam.png)

Run from repo root:
    python3 Tools/Art/generate_v7_assets.py
"""

import math
import os
import colorsys
from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SPRITES_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")


def _soft_bloom(rgba: Image.Image, radius: float = 4.0) -> Image.Image:
    glow = rgba.filter(ImageFilter.GaussianBlur(radius=radius))
    out = Image.new("RGBA", rgba.size, (0, 0, 0, 0))
    out.alpha_composite(glow)
    out.alpha_composite(rgba)
    return out


def generate_menu_light_masks() -> list[str]:
    bg_path = os.path.join(SPRITES_DIR, "menu_alley_bg.png")
    bg = Image.open(bg_path).convert("RGB")
    w, h = bg.size
    px = bg.load()

    m_left = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    m_right = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    m_vend = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    m_win = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    pl = m_left.load()
    pr = m_right.load()
    pv = m_vend.load()
    pw = m_win.load()

    for y in range(h):
        for x in range(w):
            r, g, b = px[x, y]
            hi = max(r, g, b)
            lo = min(r, g, b)
            if hi < 135:
                continue
            sat = (hi - lo) / float(hi)
            lum = 0.299 * r + 0.587 * g + 0.114 * b

            # Sideways vending machine exact pixel zone on left sidewalk
            in_vend = (28 <= x <= 305) and (965 <= y <= 1435)
            # Exclude dark sky stars & lower asphalt reflections from sign masks
            in_street_floor = y > 1300

            is_warm_window = (r > 195 and g > 130 and b < 175 and sat > 0.22 and lum > 145)
            is_neon_sign = (sat > 0.42 and hi > 180 and not is_warm_window)

            if in_vend and (sat > 0.28 and hi > 155 or lum > 185):
                pv[x, y] = (r, g, b, 235)
            elif not in_street_floor and is_neon_sign and y > 520:
                if x < int(w * 0.46):
                    pl[x, y] = (r, g, b, 240)
                elif x > int(w * 0.54):
                    pr[x, y] = (r, g, b, 240)
            elif not in_street_floor and is_warm_window and y > 430 and not in_vend:
                pw[x, y] = (r, g, b, 220)
            elif y > 540 and y < 1260 and lum > 195 and sat > 0.25 and not in_vend:
                pw[x, y] = (r, g, b, 190)

    out_paths = []
    for fname, layer, rad in [
        ("menu_lights_left_signs.png", m_left, 4.5),
        ("menu_lights_right_signs.png", m_right, 4.5),
        ("menu_lights_vending.png", m_vend, 3.5),
        ("menu_lights_windows.png", m_win, 3.0),
    ]:
        # Downscale bloom pass slightly for crisp fast halos at exact geometry
        bloomed = _soft_bloom(layer, radius=rad)
        dst = os.path.join(SPRITES_DIR, fname)
        bloomed.save(dst, "PNG", optimize=True)
        out_paths.append(dst)
    return out_paths


def generate_robot_lookup() -> str:
    idle_path = os.path.join(SPRITES_DIR, "menu_robot_idle.png")
    im = Image.open(idle_path).convert("RGBA")
    w, h = im.size
    px = im.load()

    # Sample exact pure dark-navy visor interior far from eyes/smile glow (bottom-right of visor)
    visor_col = px[int(w * 0.63), int(h * 0.45)]
    # Paint clean rounded rectangle over the flat interior visor area to remove old eyes, glow halo & smile completely
    base_d = ImageDraw.Draw(im)
    base_d.rounded_rectangle(
        [int(w * 0.335), int(h * 0.258), int(w * 0.665), int(h * 0.478)],
        radius=28,
        fill=visor_col,
    )
    # Restore subtle top-left glossy highlight arc inside the visor
    gloss = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gld = ImageDraw.Draw(gloss)
    gld.line([(int(w * 0.345), int(h * 0.315)), (int(w * 0.395), int(h * 0.268))], fill=(180, 200, 225, 95), width=6)
    gld.ellipse([int(w * 0.405), int(h * 0.262), int(w * 0.422), int(h * 0.278)], fill=(180, 200, 225, 90))
    im.alpha_composite(gloss)

    # Draw crisp shifted-up warm yellow glowing eyes + sparkles + raised expectant smile!
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    eye_glow = (255, 224, 118, 255)
    eye_halo = (255, 198, 72, 130)
    spark = (255, 255, 240, 255)

    # Eyes look noticeably UP toward the incoming snack!
    eye_y = int(h * 0.316)
    for ex in (int(w * 0.415), int(w * 0.585)):
        od.ellipse([ex - 25, eye_y - 23, ex + 25, eye_y + 23], fill=eye_halo)
        od.ellipse([ex - 19, eye_y - 18, ex + 19, eye_y + 18], fill=eye_glow)
        # Upper sparkle dots looking upward!
        od.ellipse([ex - 9, eye_y - 13, ex + 1, eye_y - 3], fill=spark)
        od.ellipse([ex + 6, eye_y - 7, ex + 11, eye_y - 2], fill=spark)

    # Cheerful expectant upward smile right beneath raised eyes
    od.arc([w // 2 - 22, int(h * 0.352), w // 2 + 22, int(h * 0.400)], start=20, end=160, fill=eye_glow, width=6)

    soft = overlay.filter(ImageFilter.GaussianBlur(radius=3.0))
    im.alpha_composite(soft)
    im.alpha_composite(overlay)
    dst = os.path.join(SPRITES_DIR, "menu_robot_lookup.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def _draw_thick_capsule(d: ImageDraw.ImageDraw, p0, p1, radius: float, fill, outline, out_w: int):
    x0, y0 = p0
    x1, y1 = p1
    dx, dy = x1 - x0, y1 - y0
    ln = math.hypot(dx, dy) or 1.0
    nx, ny = -dy / ln, dx / ln
    if out_w > 0:
        ro = radius + out_w
        d.polygon(
            [(x0 + nx * ro, y0 + ny * ro), (x1 + nx * ro, y1 + ny * ro), (x1 - nx * ro, y1 - ny * ro), (x0 - nx * ro, y0 - ny * ro)],
            fill=outline,
        )
        d.ellipse([x0 - ro, y0 - ro, x0 + ro, y0 + ro], fill=outline)
        d.ellipse([x1 - ro, y1 - ro, x1 + ro, y1 + ro], fill=outline)
    d.polygon(
        [(x0 + nx * radius, y0 + ny * radius), (x1 + nx * radius, y1 + ny * radius), (x1 - nx * radius, y1 - ny * radius), (x0 - nx * radius, y0 - ny * radius)],
        fill=fill,
    )
    d.ellipse([x0 - radius, y0 - radius, x0 + radius, y0 + radius], fill=fill)
    d.ellipse([x1 - radius, y1 - radius, x1 + radius, y1 + radius], fill=fill)


def generate_mascot_matched_arms() -> list[str]:
    """Draw chunky, warm cream-white, gold & mint-teal 2D arms matching menu_robot_idle.png 100%,
    with a sleek directed spotlight emitter lens mounted at the arm tip!"""
    W, H = 512, 1024
    SS = 2
    w, h = W * SS, H * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)

    # Exact colors sampled from the Gemini mascot robot!
    ink = (20, 24, 45, 255)
    cream = (246, 241, 227, 255)
    cream_sh = (212, 203, 184, 255)
    slate = (46, 54, 78, 255)
    gold = (248, 190, 74, 255)
    gold_hi = (255, 224, 134, 255)
    mint = (90, 208, 186, 255)
    mint_sh = (58, 162, 148, 255)
    lens_col = (225, 252, 255, 255)
    cyan_strip = (40, 215, 255, 255)
    pink_strip = (255, 65, 160, 255)
    ow = 20

    shoulder = (145, 1960)
    elbow = (350, 1295)
    wrist = (505, 765)

    # Lower arm segment (chunky cream rounded sleeve)
    _draw_thick_capsule(d, shoulder, elbow, 122, cream, ink, ow)
    _draw_thick_capsule(d, (shoulder[0] + 46, shoulder[1] + 6), (elbow[0] + 46, elbow[1] + 6), 38, cream_sh, cream_sh, 0)
    # Gold decorative cuff matching mascot belt
    _draw_thick_capsule(d, (215, 1710), (262, 1560), 124, gold, ink, 16)
    _draw_thick_capsule(d, (218, 1690), (242, 1615), 26, gold_hi, gold_hi, 0)
    # Sleek outer cyan LED accent line
    _draw_thick_capsule(d, (72, 1880), (255, 1370), 13, cyan_strip, ink, 5)
    _draw_thick_capsule(gd, (72, 1880), (255, 1370), 16, (255, 255, 255, 220), (0, 0, 0, 0), 0)

    # Upper forearm segment
    _draw_thick_capsule(d, elbow, wrist, 106, cream, ink, ow)
    _draw_thick_capsule(d, (elbow[0] + 40, elbow[1]), (wrist[0] + 40, wrist[1]), 34, cream_sh, cream_sh, 0)
    # Sleek mint-teal band matching mascot shoulder caps
    _draw_thick_capsule(d, (415, 1070), (468, 895), 108, mint, ink, 16)
    _draw_thick_capsule(d, (430, 1065), (478, 910), 28, mint_sh, mint_sh, 0)
    # Sleek outer hot-pink LED accent
    _draw_thick_capsule(d, (315, 1200), (442, 820), 12, pink_strip, ink, 5)
    _draw_thick_capsule(gd, (315, 1200), (442, 820), 15, (255, 255, 255, 210), (0, 0, 0, 0), 0)

    # Friendly mint-teal rounded mitten-claw hands matching mascot's exact hands!
    top_k = (690, 520)
    top_t = (855, 575)
    bot_k = (715, 765)
    bot_t = (868, 705)
    _draw_thick_capsule(d, wrist, top_k, 52, mint, ink, ow)
    _draw_thick_capsule(d, top_k, top_t, 48, mint, ink, ow)
    _draw_thick_capsule(d, wrist, bot_k, 50, mint, ink, ow)
    _draw_thick_capsule(d, bot_k, bot_t, 46, mint, ink, ow)
    # Gold rounded fingertips
    for tx, ty in (top_t, bot_t):
        d.ellipse([tx - 48, ty - 48, tx + 48, ty + 48], fill=gold, outline=ink, width=14)
        d.ellipse([tx - 24, ty - 28, tx - 2, ty - 8], fill=gold_hi)

    # Elbow dark slate joint with gold ring & glowing cyan dot
    ex, ey = elbow
    d.ellipse([ex - 168, ey - 168, ex + 168, ey + 168], fill=slate, outline=ink, width=ow)
    d.ellipse([ex - 122, ey - 122, ex + 122, ey + 122], fill=gold, outline=ink, width=12)
    d.ellipse([ex - 68, ey - 68, ex + 68, ey + 68], fill=slate, outline=ink, width=10)
    d.ellipse([ex - 36, ey - 36, ex + 36, ey + 36], fill=cyan_strip)
    gd.ellipse([ex - 36, ey - 36, ex + 36, ey + 36], fill=(255, 255, 255, 230))

    # Wrist cuff joint
    wx, wy = wrist
    d.ellipse([wx - 122, wy - 122, wx + 122, wy + 122], fill=slate, outline=ink, width=ow)
    d.ellipse([wx - 78, wy - 78, wx + 78, wy + 78], fill=mint, outline=ink, width=10)

    # Directed Spotlight Lamp Lens mounted right at the wrist/tip pointing inward toward vending machine!
    lx, ly = 640, 650
    d.ellipse([lx - 68, ly - 58, lx + 68, ly + 58], fill=slate, outline=ink, width=14)
    d.ellipse([lx - 40, ly - 38, lx + 44, ly + 38], fill=lens_col, outline=cyan_strip, width=8)
    gd.ellipse([lx - 44, ly - 42, lx + 48, ly + 42], fill=(255, 255, 255, 255))

    left = im.resize((W, H), Image.Resampling.LANCZOS)
    right = left.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    glow_blur = _soft_bloom(glow, radius=16).resize((W, H), Image.Resampling.LANCZOS)
    right_glow = glow_blur.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    paths = []
    for name, img_out in [
        ("robot_arm_left.png", left),
        ("robot_arm_right.png", right),
        ("robot_arm_left_glow.png", glow_blur),
        ("robot_arm_right_glow.png", right_glow),
    ]:
        dst = os.path.join(SPRITES_DIR, name)
        img_out.save(dst, "PNG", optimize=True)
        paths.append(dst)
    return paths


def generate_sharp_led_and_beam() -> list[str]:
    # 1. Razor-sharp horizontal LED tube bar (256x64 RGBA) — crisp bright core + tight neon falloff!
    w, h = 256, 64
    led = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = led.load()
    for y in range(h):
        ny = (y / (h - 1.0) - 0.5) * 2.0  # -1..1
        core = 1.0 if abs(ny) <= 0.24 else 0.0
        tight_halo = math.exp(-(ny * ny) * 9.5) * 0.85
        for x in range(w):
            nx = (x / (w - 1.0) - 0.5) * 2.0
            endcap = max(0.0, min(1.0, (1.0 - abs(nx)) / 0.08))
            a = min(1.0, max(core, tight_halo)) * endcap
            px[x, y] = (255, 255, 255, int(round(a * 255)))
    led_dst = os.path.join(SPRITES_DIR, "vfx_led_strip.png")
    led.save(led_dst, "PNG", optimize=True)

    # 2. Narrow sleek arm-tip spotlight beam emanating from left edge (0, 0.5) rightward (1, 0.5)
    bw, bh = 256, 256
    beam = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
    bpx = beam.load()
    for y in range(bh):
        v = (y / (bh - 1.0) - 0.5) * 2.0
        for x in range(bw):
            u = x / (bw - 1.0)
            half_spread = 0.05 + u * 0.52
            rad = abs(v) / half_spread
            cross = max(0.0, 1.0 - rad * rad) ** 1.9
            along = (max(0.0, 1.0 - u) ** 1.45) * min(1.0, u / 0.05)
            a = min(1.0, cross * along * 0.85)
            bpx[x, y] = (255, 255, 255, int(round(a * 255)))
    beam_dst = os.path.join(SPRITES_DIR, "vfx_arm_tip_beam.png")
    beam.save(beam_dst, "PNG", optimize=True)

    return [led_dst, beam_dst]


def main():
    out = []
    out.extend(generate_menu_light_masks())
    out.append(generate_robot_lookup())
    out.extend(generate_mascot_matched_arms())
    out.extend(generate_sharp_led_and_beam())
    print(f"[V7-ASSETS] Generated {len(out)} crisp V7 asset(s):")
    for p in out:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
