#!/usr/bin/env python3
"""
Generate V12 assets for Snackinator (Python 3 + Pillow only, NO numpy):
1) MainMenu Hybrid 80s Night Sky:
   - menu_sky_moon.png (256x256 RGBA): stylized glowing retro moon + soft halo
   - menu_sky_stars_a.png (1024x640 RGBA): sparse starfield layer A
   - menu_sky_stars_b.png (1024x640 RGBA): sparse starfield layer B (out of phase)
2) Unified Mobile-Arcade UI Icons (128x128 RGBA, supersampled 512->128, Ice-White for clean tinting):
   - icon_ui_play.png
   - icon_ui_tutorial.png
   - icon_ui_settings.png
   - icon_ui_back.png
   - icon_ui_close.png
   - icon_ui_home.png
   - icon_ui_vol_master.png
   - icon_ui_vol_music.png
   - icon_ui_vol_sfx.png
   - icon_ui_mute.png
   - icon_ui_globe.png
   - icon_ui_items.png
   - icon_ui_chevron_right.png
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
    "Assets",
    "Sprites",
)

WHITE = (248, 250, 255, 255)
SOFT_LAV = (198, 206, 255, 255)
PALE_AMBER = (255, 229, 160, 255)


def make_moon(out_path: str):
    size = 512
    cx = cy = size / 2.0
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))

    # Soft radial atmospheric halo (warm pale amber-lavender, NO turquoise!)
    halo = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    hp = halo.load()
    max_r = 248.0
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - cx, y - cy)
            if d < max_r:
                t = 1.0 - d / max_r
                # Outer lavender-cobalt glow fading smoothly into warm cream near disc
                a = int(155 * (t ** 2.6))
                r = int(175 + 80 * (t ** 1.4))
                g = int(172 + 62 * (t ** 1.6))
                b = int(255 - 48 * (t ** 1.8))
                hp[x, y] = (min(255, r), min(255, g), min(255, b), min(255, a))
    img = Image.alpha_composite(img, halo)

    # Full disc base with subtle warm gradient + gentle crater shading
    disc = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    dp = disc.load()
    moon_r = 104.0
    craters = [
        (-28, -22, 22, 0.10),
        (24, 18, 28, 0.12),
        (-10, 38, 16, 0.08),
        (34, -26, 12, 0.07),
        (-42, 16, 11, 0.06),
        (4, -4, 14, 0.05),
    ]
    for y in range(size):
        for x in range(size):
            dx = x - cx
            dy = y - cy
            d = math.hypot(dx, dy)
            if d <= moon_r + 1.5:
                edge = max(0.0, min(1.0, (moon_r + 1.0 - d) / 2.2))
                nx = dx / moon_r
                ny = dy / moon_r
                # Soft waxing shading: lit upper-left, gentler cool shadow lower-right
                lit = 0.55 + 0.45 * max(-1.0, min(1.0, (-nx * 0.65 - ny * 0.45)))
                lit = max(0.32, min(1.0, lit))
                # Subtle crescent accent
                shade = 1.0
                for ccx, ccy, cr, strength in craters:
                    cd = math.hypot(dx - ccx, dy - ccy)
                    if cd < cr:
                        ct = 1.0 - (cd / cr) ** 2
                        shade -= strength * ct
                # Warm Ice-White to Pale Amber-Cream on lit side, Soft Lavender shadow
                r = int((175 + (255 - 175) * lit) * shade)
                g = int((176 + (242 - 176) * lit) * shade)
                b = int((225 + (205 - 225) * lit) * shade)
                # Subtle bright limb on upper-left
                if 0.86 < d / moon_r <= 1.02 and (-nx - ny) > 0:
                    rim = min(1.0, (-nx - ny) * 0.55)
                    r = min(255, int(r + 35 * rim))
                    g = min(255, int(g + 35 * rim))
                    b = min(255, int(b + 30 * rim))
                dp[x, y] = (max(0, min(255, r)), max(0, min(255, g)), max(0, min(255, b)), int(255 * edge))

    img = Image.alpha_composite(img, disc)
    # Soft outer rim bloom
    rim_blur = disc.filter(ImageFilter.GaussianBlur(radius=9))
    img = Image.alpha_composite(img, Image.blend(Image.new("RGBA", (size, size), (0, 0, 0, 0)), rim_blur, 0.35))
    img = Image.alpha_composite(img, disc)
    final = img.resize((256, 256), Image.Resampling.LANCZOS)
    final.save(out_path)


def draw_sparkle(draw: ImageDraw.ImageDraw, x: float, y: float, r: float, color):
    # 4-point crisp diamond star with slim rays
    pts = [
        (x, y - r),
        (x + r * 0.22, y - r * 0.22),
        (x + r, y),
        (x + r * 0.22, y + r * 0.22),
        (x, y + r),
        (x - r * 0.22, y + r * 0.22),
        (x - r, y),
        (x - r * 0.22, y - r * 0.22),
    ]
    draw.polygon(pts, fill=color)


def make_star_layer(out_path: str, seed: int, count: int, sparkle_count: int):
    w, h = 1024, 640
    rng = random.Random(seed)
    base = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    db = ImageDraw.Draw(base)
    dg = ImageDraw.Draw(glow)

    palette = [WHITE, WHITE, WHITE, SOFT_LAV, SOFT_LAV, PALE_AMBER]

    for _ in range(count):
        x = rng.uniform(28, w - 28)
        # Keep denser in upper 70%, taper softly toward bottom third
        u = rng.random()
        y = h * (0.04 + 0.88 * (u ** 1.45))
        fade_y = max(0.0, min(1.0, (h * 0.94 - y) / (h * 0.35)))
        if fade_y <= 0.05:
            continue
        col = rng.choice(palette)
        alpha = int(rng.uniform(130, 245) * fade_y)
        r = rng.choice([1.4, 1.8, 2.2, 2.8, 3.2])
        c = (col[0], col[1], col[2], alpha)
        db.ellipse((x - r, y - r, x + r, y + r), fill=c)
        if r >= 2.2:
            gc = (col[0], col[1], col[2], int(alpha * 0.55))
            dg.ellipse((x - r * 2.6, y - r * 2.6, x + r * 2.6, y + r * 2.6), fill=gc)

    for _ in range(sparkle_count):
        x = rng.uniform(60, w - 60)
        y = rng.uniform(h * 0.08, h * 0.62)
        col = rng.choice([WHITE, PALE_AMBER, SOFT_LAV])
        r = rng.uniform(10.0, 18.0)
        draw_sparkle(db, x, y, r, (col[0], col[1], col[2], 235))
        dg.ellipse((x - r * 0.8, y - r * 0.8, x + r * 0.8, y + r * 0.8), fill=(col[0], col[1], col[2], 145))

    glow = glow.filter(ImageFilter.GaussianBlur(radius=6))
    out = Image.alpha_composite(glow, base)
    out.save(out_path)


def new_icon_canvas(size=512):
    return Image.new("RGBA", (size, size), (0, 0, 0, 0))


def save_icon(img: Image.Image, filename: str):
    out = img.resize((128, 128), Image.Resampling.LANCZOS)
    out.save(os.path.join(OUT_DIR, filename))


def make_icons():
    s = 512
    c = s / 2.0

    # 1. Play triangle (rounded)
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    pts = [(150, 96), (412, 256), (150, 416)]
    d.polygon(pts, fill=WHITE)
    d.line([pts[0], pts[1], pts[2], pts[0]], fill=WHITE, width=42, joint="curve")
    for px, py in pts:
        d.ellipse((px - 21, py - 21, px + 21, py + 21), fill=WHITE)
    save_icon(im, "icon_ui_play.png")

    # 2. Tutorial open book
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    # Left & right pages
    d.rounded_rectangle((74, 122, 246, 390), radius=24, outline=WHITE, width=30)
    d.rounded_rectangle((266, 122, 438, 390), radius=24, outline=WHITE, width=30)
    # Spine
    d.line([(256, 132), (256, 404)], fill=WHITE, width=28)
    # Page lines
    for ly in (198, 258, 318):
        d.line([(122, ly), (206, ly)], fill=WHITE, width=20)
        d.line([(306, ly), (390, ly)], fill=WHITE, width=20)
    save_icon(im, "icon_ui_tutorial.png")

    # 3. Settings 6-tooth gear
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    for i in range(8):
        ang = i * (2 * math.pi / 8.0)
        tx = c + math.cos(ang) * 168
        ty = c + math.sin(ang) * 168
        w = 46
        perp = ang + math.pi / 2.0
        bx = c + math.cos(ang) * 116
        by = c + math.sin(ang) * 116
        poly = [
            (bx + math.cos(perp) * w, by + math.sin(perp) * w),
            (tx + math.cos(perp) * (w * 0.72), ty + math.sin(perp) * (w * 0.72)),
            (tx - math.cos(perp) * (w * 0.72), ty - math.sin(perp) * (w * 0.72)),
            (bx - math.cos(perp) * w, by - math.sin(perp) * w),
        ]
        d.polygon(poly, fill=WHITE)
    d.ellipse((c - 140, c - 140, c + 140, c + 140), fill=WHITE)
    # Punch transparent center hole
    hole = Image.new("L", (s, s), 255)
    hd = ImageDraw.Draw(hole)
    hd.ellipse((c - 64, c - 64, c + 64, c + 64), fill=0)
    a = im.getchannel("A")
    # Combine alpha min
    ap = a.load()
    hp = hole.load()
    for y in range(s):
        for x in range(s):
            if hp[x, y] < ap[x, y]:
                ap[x, y] = hp[x, y]
    im.putalpha(a)
    save_icon(im, "icon_ui_settings.png")

    # 4. Back chevron '<'
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    pts = [(328, 102), (174, 256), (328, 410)]
    d.line(pts, fill=WHITE, width=54, joint="curve")
    for px, py in pts:
        d.ellipse((px - 27, py - 27, px + 27, py + 27), fill=WHITE)
    save_icon(im, "icon_ui_back.png")

    # 5. Chevron right '>'
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    pts = [(184, 102), (338, 256), (184, 410)]
    d.line(pts, fill=WHITE, width=54, joint="curve")
    for px, py in pts:
        d.ellipse((px - 27, py - 27, px + 27, py + 27), fill=WHITE)
    save_icon(im, "icon_ui_chevron_right.png")

    # 6. Close 'X'
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    for p0, p1 in [((128, 128), (384, 384)), ((384, 128), (128, 384))]:
        d.line([p0, p1], fill=WHITE, width=52)
        d.ellipse((p0[0] - 26, p0[1] - 26, p0[0] + 26, p0[1] + 26), fill=WHITE)
        d.ellipse((p1[0] - 26, p1[1] - 26, p1[0] + 26, p1[1] + 26), fill=WHITE)
    save_icon(im, "icon_ui_close.png")

    # 7. Home icon
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    # Roof
    d.polygon([(76, 248), (256, 86), (436, 248)], fill=WHITE)
    d.line([(76, 248), (256, 86), (436, 248)], fill=WHITE, width=28, joint="curve")
    # Body
    d.rounded_rectangle((128, 224, 384, 424), radius=24, fill=WHITE)
    # Cut out doorway
    mask = Image.new("L", (s, s), 255)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle((212, 294, 300, 426), radius=18, fill=0)
    a = im.getchannel("A")
    ap = a.load()
    mp = mask.load()
    for y in range(s):
        for x in range(s):
            if mp[x, y] < ap[x, y]:
                ap[x, y] = mp[x, y]
    im.putalpha(a)
    save_icon(im, "icon_ui_home.png")

    # 8. Master Volume (speaker + 2 waves)
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((74, 194, 166, 318), radius=18, fill=WHITE)
    d.polygon([(148, 194), (274, 102), (274, 410), (148, 318)], fill=WHITE)
    d.arc((244, 174, 356, 338), start=-56, end=56, fill=WHITE, width=32)
    d.arc((254, 110, 444, 402), start=-54, end=54, fill=WHITE, width=32)
    save_icon(im, "icon_ui_vol_master.png")

    # 9. Music Volume (beamed eighth notes)
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    # Left & right noteheads
    d.ellipse((94, 304, 212, 408), fill=WHITE)
    d.ellipse((288, 266, 406, 370), fill=WHITE)
    # Stems
    d.rectangle((180, 128, 214, 352), fill=WHITE)
    d.rectangle((374, 92, 408, 316), fill=WHITE)
    # Angled beam
    d.polygon([(180, 122), (408, 86), (408, 152), (180, 188)], fill=WHITE)
    save_icon(im, "icon_ui_vol_music.png")

    # 10. SFX Volume (audio spark/bolt)
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    bolt = [(290, 68), (128, 276), (252, 276), (220, 444), (384, 224), (262, 224)]
    d.polygon(bolt, fill=WHITE)
    d.line(bolt + [bolt[0]], fill=WHITE, width=18, joint="curve")
    save_icon(im, "icon_ui_vol_sfx.png")

    # 11. Mute speaker (speaker + slash)
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((74, 194, 166, 318), radius=18, fill=WHITE)
    d.polygon([(148, 194), (274, 102), (274, 410), (148, 318)], fill=WHITE)
    d.line([(320, 184), (434, 328)], fill=WHITE, width=36)
    d.ellipse((302, 166, 338, 202), fill=WHITE)
    d.ellipse((416, 310, 452, 346), fill=WHITE)
    d.line([(434, 184), (320, 328)], fill=WHITE, width=36)
    d.ellipse((416, 166, 452, 202), fill=WHITE)
    d.ellipse((302, 310, 338, 346), fill=WHITE)
    save_icon(im, "icon_ui_mute.png")

    # 12. Globe icon
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    d.ellipse((88, 88, 424, 424), outline=WHITE, width=30)
    d.ellipse((174, 88, 338, 424), outline=WHITE, width=24)
    d.line([(92, 256), (420, 256)], fill=WHITE, width=24)
    d.arc((112, 118, 400, 240), start=18, end=162, fill=WHITE, width=22)
    d.arc((112, 272, 400, 394), start=198, end=342, fill=WHITE, width=22)
    save_icon(im, "icon_ui_globe.png")

    # 13. Items guide 2x2 diamond/grid icon
    im = new_icon_canvas(s)
    d = ImageDraw.Draw(im)
    # Top-left rounded square (bonus)
    d.rounded_rectangle((96, 96, 238, 238), radius=34, fill=WHITE)
    # Top-right diamond
    d.polygon([(346, 92), (420, 166), (346, 240), (272, 166)], fill=WHITE)
    # Bottom-left circle
    d.ellipse((96, 274, 238, 416), fill=WHITE)
    # Bottom-right outline square
    d.rounded_rectangle((276, 276, 416, 416), radius=30, outline=WHITE, width=32)
    d.ellipse((322, 322, 370, 370), fill=WHITE)
    save_icon(im, "icon_ui_items.png")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_moon(os.path.join(OUT_DIR, "menu_sky_moon.png"))
    make_star_layer(os.path.join(OUT_DIR, "menu_sky_stars_a.png"), seed=1201, count=46, sparkle_count=4)
    make_star_layer(os.path.join(OUT_DIR, "menu_sky_stars_b.png"), seed=1202, count=42, sparkle_count=4)
    make_icons()
    print("V12 sprites generated successfully in:", OUT_DIR)


if __name__ == "__main__":
    main()
