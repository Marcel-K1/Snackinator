#!/usr/bin/env python3
"""
Generate V15 assets for Snackinator (Python 3 + Pillow only, NO numpy):
1) Pixel-matched 9-slice neon rim sprite:
   - Assets/Sprites/ui_neon_rim.png (256x256 RGBA, border 36,36,36,36)
   - Mathematically matched to ui_arcade_badge.png (4px outer pad, 20px outer corner radius, 6px dark bezel)
2) Cute, unmistakable robot expressions (body/boots pixel-locked to menu_robot_idle.png!):
   - Assets/Sprites/menu_robot_lookup.png (big golden upward-gazing eyes in upper visor, bright top catchlights)
   - Assets/Sprites/menu_robot_miss.png (cute drooping sad puppy-dog eyes, sparkling ice-blue tear, pouty frown)
   - Assets/Sprites/menu_robot_visor_smooth_n.png (smooth convex eye-free visor normal dome)
3) Compact brushed-steel & Amber-Gold coin-insert slot bezel:
   - Assets/Sprites/ui_coin_slot_bezel.png (64x128 RGBA)
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SPRITES_DIR = os.path.join(ROOT, "Assets", "Sprites")

# Hybrid Concept 1 + 2 Palette
OBSIDIAN_DEEP = (7, 9, 18, 255)
VISOR_BG = (13, 14, 24, 255)
AMBER = (255, 176, 0, 255)
SUN_GOLD = (255, 229, 0, 255)
MAGENTA = (255, 0, 127, 255)
CORAL = (255, 92, 130, 255)
TEAR_BLUE = (107, 224, 255, 255)
TEAR_LIGHT = (232, 250, 255, 255)
WHITE = (255, 255, 255, 255)
STEEL_DARK = (32, 38, 60, 255)
STEEL_MID = (76, 86, 118, 255)
STEEL_LIGHT = (158, 170, 206, 255)


def generate_ui_neon_rim() -> str:
    """
    256x256 pure-white 9-slice neon tube border matched to ui_arcade_badge.png.
    ui_arcade_badge.png has 4px outer transparent pad, ~20px outer corner radius, 6px dark bezel.
    With rimOutset = (10, 10) / btnPpu and NeonLedRim.pixelsPerUnitMultiplier = btnPpu:
    centerline at inset = 14.5 px, corner radius r = 19.5 px lands dead-center on the outer bezel at 4.5 / btnPpu.
    """
    w, h = 256, 256
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()

    inset = 14.5
    r = 19.5
    hx = (w * 0.5) - inset - r
    hy = (h * 0.5) - inset - r
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5

    for y in range(h):
        py = abs(y - cy) - hy
        for x in range(w):
            px_d = abs(x - cx) - hx
            qx = max(px_d, 0.0)
            qy = max(py, 0.0)
            outside = math.sqrt(qx * qx + qy * qy)
            inside = min(max(px_d, py), 0.0)
            sdf = outside + inside - r  # 0 on centerline, + outward, - inward

            if abs(sdf) <= 2.4:
                a = 1.0
            elif sdf > 2.4:
                if sdf > 12.5:
                    continue
                t = (sdf - 2.4) / 10.1
                a = math.pow(max(0.0, 1.0 - t), 2.0) * 0.88
            else:
                in_d = -sdf
                if in_d > 7.0:
                    continue
                t = (in_d - 2.4) / 4.6
                a = math.pow(max(0.0, 1.0 - t), 2.2) * 0.72

            if a > 0.002:
                px[x, y] = (255, 255, 255, int(min(255, round(a * 255.0))))

    dst = os.path.join(SPRITES_DIR, "ui_neon_rim.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def detect_visor_box(im: Image.Image):
    """Find the dark obsidian inner visor bounds strictly inside the magenta bezel."""
    w, h = im.size
    px = im.load()
    cx = w // 2
    cy = int(h * 0.315)

    def is_bezel(r, g, b):
        return r > 120 and b > 90 and (r - g) > 55

    top = cy
    while top > int(h * 0.20):
        r, g, b, _ = px[cx, top]
        if is_bezel(r, g, b):
            break
        top -= 1
    bot = cy
    while bot < int(h * 0.45):
        r, g, b, _ = px[cx, bot]
        if is_bezel(r, g, b):
            break
        bot += 1
    left = cx
    while left > int(w * 0.26):
        r, g, b, _ = px[left, cy]
        if is_bezel(r, g, b):
            break
        left -= 1
    right = cx
    while right < int(w * 0.74):
        r, g, b, _ = px[right, cy]
        if is_bezel(r, g, b):
            break
        right += 1

    # Generous inset inside the inner edge of the glowing magenta tube
    return left + 10, top + 10, right - 10, bot - 10


def draw_star(draw: ImageDraw.ImageDraw, cx: float, cy: float, r_outer: float, r_inner: float, fill):
    pts = []
    for k in range(8):
        ang = k * math.pi / 4.0 - math.pi / 2.0
        rr = r_outer if k % 2 == 0 else r_inner
        pts.append((cx + math.cos(ang) * rr, cy + math.sin(ang) * rr))
    draw.polygon(pts, fill=fill)


def add_visor_sheen(im: Image.Image, x0: int, y0: int, x1: int, y1: int):
    bw, bh = x1 - x0, y1 - y0
    sheen = Image.new("RGBA", im.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sheen)
    # Subtle lower-left glass reflection curve (never crosses eyes!)
    sd.arc(
        [x0 + int(bw * 0.04), y0 + int(bh * 0.56), x0 + int(bw * 0.34), y1 - int(bh * 0.06)],
        start=105, end=195, fill=(140, 185, 255, 72), width=max(3, int(bh * 0.032))
    )
    # Subtle bottom-right reflection rim
    sd.arc(
        [x1 - int(bw * 0.32), y0 + int(bh * 0.62), x1 - int(bw * 0.04), y1 - int(bh * 0.05)],
        start=350, end=80, fill=(255, 110, 185, 58), width=max(3, int(bh * 0.025))
    )
    return Image.alpha_composite(im, sheen)


def generate_lookup_robot(base_im: Image.Image, box) -> str:
    """Cute upward-gazing robot with big golden eyes in the upper third, top catchlights, blush & happy anticipation smile."""
    SS = 2
    w, h = base_im.size
    im = base_im.resize((w * SS, h * SS), Image.Resampling.LANCZOS)
    x0, y0, x1, y1 = [v * SS for v in box]
    bw, bh = x1 - x0, y1 - y0
    cx = (x0 + x1) // 2
    cy = (y0 + y1) // 2

    # 1. Solid opaque visor fill (eliminates old eyes completely)
    rad = max(20, int(bh * 0.28))
    d_base = ImageDraw.Draw(im)
    d_base.rounded_rectangle([x0, y0, x1, y1], radius=rad, fill=VISOR_BG)

    # 2. Rosy cheeks & warm eye halos
    ey = y0 + int(bh * 0.32)
    dx = int(bw * 0.225)
    rx = int(bw * 0.098)
    ry = int(bh * 0.195)

    halo = Image.new("RGBA", im.size, (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo)
    for sign in (-1, 1):
        ex = cx + sign * dx
        hd.ellipse([ex - rx - 18, ey - ry - 18, ex + rx + 18, ey + ry + 18], fill=(255, 176, 0, 68))
        hd.ellipse([ex - rx - 8, ey - ry - 8, ex + rx + 8, ey + ry + 8], fill=(255, 229, 0, 92))
        bx = cx + sign * int(bw * 0.335)
        by = cy + int(bh * 0.10)
        hd.ellipse([bx - int(bw * 0.08), by - int(bh * 0.055), bx + int(bw * 0.08), by + int(bh * 0.055)], fill=(255, 45, 140, 115))
    halo = halo.filter(ImageFilter.GaussianBlur(radius=4))
    im = Image.alpha_composite(im, halo)

    # 3. Crisp tall upward-gazing golden eyes with top glossy catchlights
    ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    for sign in (-1, 1):
        ex = cx + sign * dx
        od.ellipse([ex - rx, ey - ry, ex + rx, ey + ry], fill=AMBER)
        od.ellipse([ex - int(rx * 0.80), ey - int(ry * 0.86), ex + int(rx * 0.80), ey + int(ry * 0.62)], fill=SUN_GOLD)
        # Bright big catchlight near the TOP (reads unmistakably as looking UP!)
        cl_rx = int(rx * 0.44)
        cl_ry = int(ry * 0.32)
        cl_x = ex - int(rx * 0.14)
        cl_y = ey - int(ry * 0.50)
        od.ellipse([cl_x - cl_rx, cl_y - cl_ry, cl_x + cl_rx, cl_y + cl_ry], fill=WHITE)
        # Tiny sparkling starlight inside eye for extra cuteness
        draw_star(od, ex + int(rx * 0.34), ey - int(ry * 0.16), rx * 0.24, rx * 0.09, WHITE)
        # Small secondary dot lower-right
        od.ellipse([ex + int(rx * 0.16), ey + int(ry * 0.24), ex + int(rx * 0.36), ey + int(ry * 0.38)], fill=(255, 250, 220, 210))

    # Cute eager anticipation smile (small excited open smile) slightly higher under eyes
    sm_y = cy + int(bh * 0.06)
    sm_w = int(bw * 0.105)
    od.arc([cx - sm_w, sm_y - int(bh * 0.10), cx + sm_w, sm_y + int(bh * 0.14)], start=16, end=164, fill=SUN_GOLD, width=max(6, int(bh * 0.055)))

    im = Image.alpha_composite(im, ov)
    im = add_visor_sheen(im, x0, y0, x1, y1)

    out = im.resize((w, h), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, "menu_robot_lookup.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_cute_sad_robot(base_im: Image.Image, box) -> str:
    """Adorable expressive sad puppy-dog robot: drooping angled brows, shimmering golden eyes, ice-blue teardrop, pouty frown."""
    SS = 2
    w, h = base_im.size
    im = base_im.resize((w * SS, h * SS), Image.Resampling.LANCZOS)
    x0, y0, x1, y1 = [v * SS for v in box]
    bw, bh = x1 - x0, y1 - y0
    cx = (x0 + x1) // 2
    cy = (y0 + y1) // 2

    # 1. Solid opaque visor fill
    rad = max(20, int(bh * 0.28))
    d_base = ImageDraw.Draw(im)
    d_base.rounded_rectangle([x0, y0, x1, y1], radius=rad, fill=VISOR_BG)

    ey = cy + int(bh * 0.01)
    dx = int(bw * 0.225)
    rx = int(bw * 0.112)
    ry = int(bh * 0.205)

    # 2. Soft warm eye halos & shy pink blushes
    halo = Image.new("RGBA", im.size, (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo)
    for sign in (-1, 1):
        ex = cx + sign * dx
        hd.ellipse([ex - rx - 16, ey - ry - 16, ex + rx + 16, ey + ry + 16], fill=(255, 176, 0, 58))
        bx = cx + sign * int(bw * 0.345)
        by = cy + int(bh * 0.18)
        hd.ellipse([bx - int(bw * 0.075), by - int(bh * 0.05), bx + int(bw * 0.075), by + int(bh * 0.05)], fill=(255, 55, 140, 105))
    halo = halo.filter(ImageFilter.GaussianBlur(radius=4))
    im = Image.alpha_composite(im, halo)

    # 3. Big glossy sad puppy eyes
    eyes_layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ed = ImageDraw.Draw(eyes_layer)
    for sign in (-1, 1):
        ex = cx + sign * dx
        # Golden outer iris
        ed.ellipse([ex - rx, ey - ry, ex + rx, ey + ry], fill=AMBER)
        # Bright shimmering core slightly lower to feel watery/sad
        ed.ellipse([ex - int(rx * 0.80), ey - int(ry * 0.72), ex + int(rx * 0.80), ey + int(ry * 0.78)], fill=SUN_GOLD)
        # Subtle watery blue bottom glint inside iris
        ed.arc([ex - int(rx * 0.78), ey - int(ry * 0.15), ex + int(rx * 0.78), ey + int(ry * 0.88)], start=25, end=155, fill=(175, 240, 255, 200), width=max(5, int(ry * 0.22)))
        # Large glossy white catchlights (classic kawaii puppy-dog eyes!)
        ed.ellipse([ex - int(rx * 0.56), ey - int(ry * 0.50), ex + int(rx * 0.02), ey - int(ry * 0.02)], fill=WHITE)
        ed.ellipse([ex + int(rx * 0.14), ey + int(ry * 0.14), ex + int(rx * 0.46), ey + int(ry * 0.42)], fill=WHITE)

    # 4. Cute drooping angled upper eyelids/cutouts (slopes DOWN toward outer corners!)
    for sign in (-1, 1):
        ex = cx + sign * dx
        if sign == -1:
            # Left eye: high on inner right, drooping down on outer left
            lid_poly = [
                (ex - rx - 14, ey - ry - 20),
                (ex + rx + 14, ey - ry - 20),
                (ex + rx + 10, ey - int(ry * 0.82)),
                (ex - rx - 10, ey - int(ry * 0.16)),
            ]
            brow_p0 = (ex - rx - 6, ey - int(ry * 0.28))
            brow_p1 = (ex + rx - 2, ey - int(ry * 1.02))
        else:
            # Right eye: high on inner left, drooping down on outer right
            lid_poly = [
                (ex - rx - 14, ey - ry - 20),
                (ex + rx + 14, ey - ry - 20),
                (ex + rx + 10, ey - int(ry * 0.16)),
                (ex - rx - 10, ey - int(ry * 0.82)),
            ]
            brow_p0 = (ex - rx + 2, ey - int(ry * 1.02))
            brow_p1 = (ex + rx + 6, ey - int(ry * 0.28))
        ed.polygon(lid_poly, fill=VISOR_BG)
        # Soft glowing angled sad brow line
        ed.line([brow_p0, brow_p1], fill=AMBER, width=max(7, int(bh * 0.048)))
        for bp in (brow_p0, brow_p1):
            rr = max(3, int(bh * 0.024))
            ed.ellipse([bp[0] - rr, bp[1] - rr, bp[0] + rr, bp[1] + rr], fill=AMBER)

    # 5. Sparkling ice-blue teardrop on the lower outer corner of the right eye
    tx = cx + dx + int(rx * 0.68)
    ty = ey + int(ry * 0.52)
    tr = int(bw * 0.046)
    drop_poly = [
        (tx, ty - int(tr * 1.35)),
        (tx + tr, ty + int(tr * 0.18)),
        (tx - tr, ty + int(tr * 0.18)),
    ]
    ed.polygon(drop_poly, fill=TEAR_BLUE)
    ed.ellipse([tx - tr, ty - int(tr * 0.42), tx + tr, ty + int(tr * 1.12)], fill=TEAR_BLUE)
    ed.ellipse([tx - int(tr * 0.45), ty - int(tr * 0.12), tx + int(tr * 0.05), ty + int(tr * 0.42)], fill=TEAR_LIGHT)

    # Small shimmering tear welling at the left eye corner too
    ltx = cx - dx - int(rx * 0.58)
    lty = ey + int(ry * 0.66)
    ltr = int(bw * 0.028)
    ed.ellipse([ltx - ltr, lty - ltr, ltx + ltr, lty + ltr], fill=TEAR_BLUE)
    ed.ellipse([ltx - int(ltr * 0.45), lty - int(ltr * 0.45), ltx + int(ltr * 0.1), lty + int(ltr * 0.1)], fill=TEAR_LIGHT)

    # 6. Cute pouty sad frown (gentle downward curve)
    fw = int(bw * 0.095)
    fy = cy + int(bh * 0.28)
    ed.arc([cx - fw, fy - int(bh * 0.10), cx + fw, fy + int(bh * 0.13)], start=200, end=340, fill=CORAL, width=max(6, int(bh * 0.052)))

    im = Image.alpha_composite(im, eyes_layer)
    im = add_visor_sheen(im, x0, y0, x1, y1)

    out = im.resize((w, h), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, "menu_robot_miss.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_smooth_visor_normal(base_im: Image.Image, box) -> str:
    """Regenerate smooth eye-free convex glass dome normal map matching menu_robot_idle.png."""
    w, h = base_im.size
    gray = base_im.convert("L").filter(ImageFilter.GaussianBlur(radius=1.0))
    alpha_blur = base_im.split()[3].filter(ImageFilter.GaussianBlur(radius=max(3.0, w * 0.025)))

    gpx = gray.load()
    apx = base_im.load()
    abpx = alpha_blur.load()

    x0, y0, x1, y1 = box
    vmask = Image.new("L", (w, h), 0)
    rad = max(8, int((y1 - y0) * 0.28))
    ImageDraw.Draw(vmask).rounded_rectangle([x0 - 4, y0 - 4, x1 + 4, y1 + 4], radius=rad, fill=255)
    vmask = vmask.filter(ImageFilter.GaussianBlur(radius=4.5))
    vpx = vmask.load()

    out = Image.new("RGB", (w, h), (128, 128, 255))
    opx = out.load()

    inv255 = 1.0 / 255.0
    vcx, vcy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    vrx, vry = max(1.0, (x1 - x0) * 0.55), max(1.0, (y1 - y0) * 0.55)
    strength = 3.0
    dome_weight = 0.55

    for y in range(h):
        ym = y - 1 if y > 0 else 0
        yp = y + 1 if y < h - 1 else h - 1
        for x in range(w):
            if apx[x, y][3] < 8:
                continue
            xm = x - 1 if x > 0 else 0
            xp = x + 1 if x < w - 1 else w - 1

            dx = ((gpx[xp, ym] + 2 * gpx[xp, y] + gpx[xp, yp]) - (gpx[xm, ym] + 2 * gpx[xm, y] + gpx[xm, yp])) * inv255
            dy = ((gpx[xm, yp] + 2 * gpx[x, yp] + gpx[xp, yp]) - (gpx[xm, ym] + 2 * gpx[x, ym] + gpx[xp, ym])) * inv255
            adx = ((abpx[xp, ym] + 2 * abpx[xp, y] + abpx[xp, yp]) - (abpx[xm, ym] + 2 * abpx[xm, y] + abpx[xm, yp])) * inv255
            ady = ((abpx[xm, yp] + 2 * abpx[x, yp] + abpx[xp, yp]) - (abpx[xm, ym] + 2 * abpx[x, ym] + abpx[xp, ym])) * inv255

            dx = dx * (1.0 - dome_weight) + adx * 3.8 * dome_weight
            dy = dy * (1.0 - dome_weight) + ady * 3.8 * dome_weight

            nx, ny, nz = -dx * strength, dy * strength, 1.0
            il = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            nx, ny, nz = nx * il, ny * il, nz * il

            vm = vpx[x, y] * inv255
            if vm > 0.0:
                gx = (x - vcx) / vrx * 0.22
                gy = -(y - vcy) / vry * 0.22
                gz = 1.0
                gl = 1.0 / math.sqrt(gx * gx + gy * gy + gz * gz)
                nx = nx * (1.0 - vm) + (gx * gl) * vm
                ny = ny * (1.0 - vm) + (gy * gl) * vm
                nz = nz * (1.0 - vm) + (gz * gl) * vm
                il2 = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
                nx, ny, nz = nx * il2, ny * il2, nz * il2

            opx[x, y] = (
                int(max(0, min(255, (nx * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (ny * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (nz * 0.5 + 0.5) * 255.0))),
            )

    dst = os.path.join(SPRITES_DIR, "menu_robot_visor_smooth_n.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_coin_slot_bezel() -> str:
    """Compact 64x128 RGBA brushed-steel & Amber-Gold vertical coin-insert slot bezel (supersampled 256x512)."""
    SS = 4
    w, h = 64 * SS, 128 * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Outer dark outline + rounded brushed-steel plate
    d.rounded_rectangle([12, 12, w - 12, h - 12], radius=48, fill=STEEL_DARK, outline=OBSIDIAN_DEEP, width=14)
    d.rounded_rectangle([24, 24, w - 24, h - 24], radius=38, fill=STEEL_MID, outline=STEEL_LIGHT, width=8)
    # Specular top bevel
    d.line([(56, 38), (w - 56, 38)], fill=(215, 226, 255, 210), width=6)

    # Center vertical coin slot recess + glowing amber lip
    cx = w // 2
    slot_hw = 28
    d.rounded_rectangle([cx - slot_hw - 12, 76, cx + slot_hw + 12, h - 76], radius=24, fill=OBSIDIAN_DEEP, outline=AMBER, width=10)
    d.rounded_rectangle([cx - slot_hw + 8, 96, cx + slot_hw - 8, h - 96], radius=12, fill=(5, 6, 12, 255))
    # Bright inner gold slit edge
    d.line([(cx + slot_hw - 4, 110), (cx + slot_hw - 4, h - 110)], fill=SUN_GOLD, width=6)

    # Small recessed screw dots top/bottom
    for sy in (54, h - 54):
        d.ellipse([cx - 10, sy - 10, cx + 10, sy + 10], fill=STEEL_DARK, outline=STEEL_LIGHT, width=3)

    dst = os.path.join(SPRITES_DIR, "ui_coin_slot_bezel.png")
    im.resize((64, 128), Image.Resampling.LANCZOS).save(dst, "PNG", optimize=True)
    return dst


def main():
    os.makedirs(SPRITES_DIR, exist_ok=True)
    rim_path = generate_ui_neon_rim()
    idle_path = os.path.join(SPRITES_DIR, "menu_robot_idle.png")
    base_im = Image.open(idle_path).convert("RGBA")
    box = detect_visor_box(base_im)
    print(f"[V15-ASSETS] Detected visor interior box: {box}")

    paths = [
        rim_path,
        generate_lookup_robot(base_im, box),
        generate_cute_sad_robot(base_im, box),
        generate_smooth_visor_normal(base_im, box),
        generate_coin_slot_bezel(),
    ]
    print(f"[V15-ASSETS] Generated {len(paths)} asset(s):")
    for p in paths:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
