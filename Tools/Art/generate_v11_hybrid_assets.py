"""V11 Hybrid Concept 1 + 2 Asset Pipeline (Python + Pillow only, NO numpy).
Strict palette:
- Obsidian:       #090B10 / #070912
- Deep Indigo:    #191C38
- Ultra-Violet:   #8D00FF
- Laser Cobalt:   #004DFF
- Sunset Magenta: #FF007F / #E60067
- Amber / Gold:   #FFB000 / #FFE500

Run from repo root:
    python3 Tools/Art/generate_v11_hybrid_assets.py <path_to_robot_chroma_jpg>
"""

import math
import os
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SPRITES_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")
DEFAULT_ROBOT_SRC = "/home/marcel-klein/.gemini/antigravity/brain/06885551-9d0a-4b17-bb9b-e3e88e832fa7/compact_robot_hero_sprite_1798369421964.jpg"

OBSIDIAN = (9, 11, 16, 255)
OBSIDIAN_DEEP = (7, 9, 18, 255)
INDIGO = (25, 28, 56, 255)
INDIGO_MID = (34, 38, 72, 255)
INDIGO_DARK = (16, 18, 38, 255)
INDIGO_BORDER = (56, 64, 112, 255)
COBALT = (0, 77, 255, 255)
COBALT_HI = (68, 128, 255, 255)
VIOLET = (141, 0, 255, 255)
MAGENTA = (255, 0, 127, 255)
MAGENTA_DEEP = (230, 0, 103, 255)
AMBER = (255, 176, 0, 255)
SUN_GOLD = (255, 229, 0, 255)
STEEL = (72, 80, 106, 255)
STEEL_LIGHT = (122, 132, 162, 255)
STEEL_DARK = (32, 36, 54, 255)
WHITE = (245, 247, 255, 255)


def remove_chroma_green(im: Image.Image) -> Image.Image:
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            max_rb = max(r, b)
            green_excess = g - max_rb
            if g > 110 and green_excess > 55:
                # Hard background removal
                px[x, y] = (0, 0, 0, 0)
            elif g > 85 and green_excess > 22:
                # Smooth anti-aliased edge + spill suppression
                t = max(0.0, min(1.0, 1.0 - (green_excess - 22.0) / 33.0))
                ng = min(g, max_rb + 6)
                px[x, y] = (r, ng, b, int(t * 255.0))
            elif green_excess > 12:
                # Mild green spill cleanup on dark ink outline
                px[x, y] = (r, min(g, max_rb + 8), b, a)
    return im


def detect_visor_box(im: Image.Image):
    """Find the dark obsidian inner visor bounds strictly inside the magenta bezel."""
    w, h = im.size
    px = im.load()
    # Restrict strictly to the visor interior rows (below top magenta rim, above bottom magenta rim)
    cx = w // 2
    # Walk from visor center (w/2, 0.315*h) outward until hitting bright magenta/pink bezel
    cy = int(h * 0.315)
    def is_bezel(r, g, b):
        return r > 120 and b > 90 and (r - g) > 55

    top = cy
    while top > int(h * 0.22):
        r, g, b, _ = px[cx, top]
        if is_bezel(r, g, b): break
        top -= 1
    bot = cy
    while bot < int(h * 0.44):
        r, g, b, _ = px[cx, bot]
        if is_bezel(r, g, b): break
        bot += 1
    left = cx
    while left > int(w * 0.30):
        r, g, b, _ = px[left, cy]
        if is_bezel(r, g, b): break
        left -= 1
    right = cx
    while right < int(w * 0.70):
        r, g, b, _ = px[right, cy]
        if is_bezel(r, g, b): break
        right += 1

    # Inset generously inside the inner edge of the glowing magenta tube
    return left + 10, top + 10, right - 10, bot - 10


def paint_solid_visor(im: Image.Image, box):
    x0, y0, x1, y1 = box
    d = ImageDraw.Draw(im)
    r = max(10, int((y1 - y0) * 0.28))
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=(14, 15, 26, 255))
    return im


def draw_expression_on_robot(base_im: Image.Image, box, mode: str) -> Image.Image:
    SS = 2
    w, h = base_im.size
    im = base_im.resize((w * SS, h * SS), Image.Resampling.LANCZOS)
    x0, y0, x1, y1 = [v * SS for v in box]
    bw, bh = x1 - x0, y1 - y0
    cx = (x0 + x1) // 2
    cy = (y0 + y1) // 2

    # 1. Opaque visor base so old eyes NEVER bleed through halos
    d_base = ImageDraw.Draw(im)
    rad = max(20, int(bh * 0.28))
    d_base.rounded_rectangle([x0, y0, x1, y1], radius=rad, fill=(13, 14, 24, 255))

    def comp_ellipse(bbox, color):
        layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
        ImageDraw.Draw(layer).ellipse(bbox, fill=color)
        return Image.alpha_composite(im, layer)

    if mode == "blink":
        ey = cy - int(bh * 0.04)
        dx = int(bw * 0.23)
        ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
        od = ImageDraw.Draw(ov)
        for sign in (-1, 1):
            ex = cx + sign * dx
            od.arc([ex - 26, ey - 14, ex + 26, ey + 20], start=18, end=162, fill=AMBER, width=12)
        od.arc([cx - 32, cy + int(bh * 0.08), cx + 32, cy + int(bh * 0.28)], start=20, end=160, fill=AMBER, width=10)
        im = Image.alpha_composite(im, ov)

    elif mode == "happy" or mode == "win":
        ey = cy - int(bh * 0.05)
        dx = int(bw * 0.23)
        halo = Image.new("RGBA", im.size, (0, 0, 0, 0))
        hd = ImageDraw.Draw(halo)
        for sign in (-1, 1):
            ex = cx + sign * dx
            hd.ellipse([ex - 36, ey - 32, ex + 36, ey + 28], fill=(255, 176, 0, 62))
            bx = cx + sign * int(bw * 0.34)
            by = cy + int(bh * 0.16)
            hd.ellipse([bx - 22, by - 12, bx + 22, by + 12], fill=(255, 0, 127, 110))
        im = Image.alpha_composite(im, halo)

        ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
        od = ImageDraw.Draw(ov)
        for sign in (-1, 1):
            ex = cx + sign * dx
            od.arc([ex - 26, ey - 18, ex + 26, ey + 22], start=198, end=342, fill=SUN_GOLD, width=13)
        # Joyful open smile
        od.chord([cx - 38, cy + int(bh * 0.02), cx + 38, cy + int(bh * 0.30)], start=0, end=180, fill=AMBER, outline=SUN_GOLD, width=5)
        im = Image.alpha_composite(im, ov)

        if mode == "win":
            sp = Image.new("RGBA", im.size, (0, 0, 0, 0))
            sd = ImageDraw.Draw(sp)
            for sx, sy, sr, scol in [
                (int(w * SS * 0.16), int(h * SS * 0.14), 22, SUN_GOLD),
                (int(w * SS * 0.84), int(h * SS * 0.16), 24, MAGENTA),
                (int(w * SS * 0.12), int(h * SS * 0.44), 16, COBALT_HI),
                (int(w * SS * 0.88), int(h * SS * 0.42), 18, AMBER),
            ]:
                pts = []
                for k in range(8):
                    ang = k * math.pi / 4.0
                    rr = sr if k % 2 == 0 else sr * 0.36
                    pts.append((sx + math.cos(ang) * rr, sy + math.sin(ang) * rr))
                sd.polygon(pts, fill=scol)
            im = Image.alpha_composite(im, sp)

    elif mode == "miss" or mode == "lose":
        ey = cy - int(bh * 0.02)
        dx = int(bw * 0.23)
        ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
        od = ImageDraw.Draw(ov)
        for sign in (-1, 1):
            ex = cx + sign * dx
            od.ellipse([ex - 20, ey - 22, ex + 20, ey + 22], outline=AMBER, width=9)
            od.ellipse([ex - 7, ey - 7, ex + 7, ey + 7], fill=SUN_GOLD)
        if mode == "miss":
            od.ellipse([cx - 14, cy + int(bh * 0.12), cx + 14, cy + int(bh * 0.28)], outline=AMBER, width=7)
        else:
            od.arc([cx - 30, cy + int(bh * 0.15), cx + 30, cy + int(bh * 0.34)], start=198, end=342, fill=MAGENTA, width=9)
        im = Image.alpha_composite(im, ov)

    elif mode == "lookup":
        ey = cy - int(bh * 0.16)
        dx = int(bw * 0.22)
        rx, ry = int(bw * 0.088), int(bh * 0.175)
        for sign in (-1, 1):
            ex = cx + sign * dx
            im = comp_ellipse([ex - rx - 14, ey - ry - 14, ex + rx + 14, ey + ry + 14], (255, 176, 0, 62))
        ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
        od = ImageDraw.Draw(ov)
        for sign in (-1, 1):
            ex = cx + sign * dx
            od.ellipse([ex - rx, ey - ry, ex + rx, ey + ry], fill=AMBER)
            od.ellipse([ex - int(rx * 0.72), ey - int(ry * 0.80), ex + int(rx * 0.72), ey + int(ry * 0.56)], fill=SUN_GOLD)
            od.ellipse([ex - int(rx * 0.36), ey - int(ry * 0.62), ex + int(rx * 0.14), ey - int(ry * 0.18)], fill=WHITE)
        od.arc([cx - 28, cy + int(bh * 0.02), cx + 28, cy + int(bh * 0.20)], start=20, end=160, fill=AMBER, width=10)
        im = Image.alpha_composite(im, ov)

    return im.resize((w, h), Image.Resampling.LANCZOS)


def generate_normal_map_from_image(src_path: str, dst_path: str, strength: float = 3.2, use_alpha_dome: bool = False, visor_box=None, blur_radius: float = 0.9):
    src = Image.open(src_path).convert("RGBA")
    w, h = src.size
    gray = src.convert("L").filter(ImageFilter.GaussianBlur(radius=blur_radius)) if blur_radius > 0 else src.convert("L")
    alpha_blur = src.split()[3].filter(ImageFilter.GaussianBlur(radius=max(3.0, min(w, h) * 0.025))) if use_alpha_dome else None

    gpx = gray.load()
    apx = src.load()
    abpx = alpha_blur.load() if alpha_blur else None
    vpx = None
    if visor_box is not None:
        vm = Image.new("L", (w, h), 0)
        x0, y0, x1, y1 = visor_box
        ImageDraw.Draw(vm).rounded_rectangle([x0, y0, x1, y1], radius=max(8, int((y1 - y0) * 0.28)), fill=255)
        vm = vm.filter(ImageFilter.GaussianBlur(radius=4.5))
        vpx = vm.load()
        vcx, vcy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
        vrx, vry = max(1.0, (x1 - x0) * 0.55), max(1.0, (y1 - y0) * 0.55)

    out = Image.new("RGB", (w, h), (128, 128, 255))
    opx = out.load()
    inv255 = 1.0 / 255.0
    dome_weight = 0.55 if use_alpha_dome else 0.0

    for y in range(h):
        ym = y - 1 if y > 0 else 0
        yp = y + 1 if y < h - 1 else h - 1
        for x in range(w):
            if apx[x, y][3] < 8:
                continue
            xm = x - 1 if x > 0 else 0
            xp = x + 1 if x < w - 1 else w - 1
            tl, tc, tr = gpx[xm, ym] * inv255, gpx[x, ym] * inv255, gpx[xp, ym] * inv255
            ml, mr = gpx[xm, y] * inv255, gpx[xp, y] * inv255
            bl, bc, br = gpx[xm, yp] * inv255, gpx[x, yp] * inv255, gpx[xp, yp] * inv255
            dx = (tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl)
            dy = (bl + 2.0 * bc + br) - (tl + 2.0 * tc + tr)

            if abpx is not None:
                atl, atc, atr = abpx[xm, ym] * inv255, abpx[x, ym] * inv255, abpx[xp, ym] * inv255
                aml, amr = abpx[xm, y] * inv255, abpx[xp, y] * inv255
                abl, abc, abr = abpx[xm, yp] * inv255, abpx[x, yp] * inv255, abpx[xp, yp] * inv255
                adx = (atr + 2.0 * amr + abr) - (atl + 2.0 * aml + abl)
                ady = (abl + 2.0 * abc + abr) - (atl + 2.0 * atc + atr)
                dx = dx * (1.0 - dome_weight) + adx * 3.8 * dome_weight
                dy = dy * (1.0 - dome_weight) + ady * 3.8 * dome_weight

            nx, ny, nz = -dx * strength, dy * strength, 1.0
            il = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            nx, ny, nz = nx * il, ny * il, nz * il

            if vpx is not None:
                vm_v = vpx[x, y] * inv255
                if vm_v > 0.0:
                    gx = (x - vcx) / vrx * 0.22
                    gy = -(y - vcy) / vry * 0.22
                    gz = 1.0
                    gl = 1.0 / math.sqrt(gx * gx + gy * gy + gz * gz)
                    nx = nx * (1.0 - vm_v) + (gx * gl) * vm_v
                    ny = ny * (1.0 - vm_v) + (gy * gl) * vm_v
                    nz = nz * (1.0 - vm_v) + (gz * gl) * vm_v
                    il = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
                    nx, ny, nz = nx * il, ny * il, nz * il

            opx[x, y] = (
                int(max(0, min(255, (nx * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (ny * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (nz * 0.5 + 0.5) * 255.0))),
            )

    out.save(dst_path, "PNG", optimize=True)


def build_robot_sprites(src_path: str):
    raw = Image.open(src_path)
    keyed = remove_chroma_green(raw)
    bbox = keyed.getbbox()
    if not bbox:
        raise RuntimeError("Empty robot bbox after chroma key removal!")
    cropped = keyed.crop(bbox)

    # Fit cleanly into 512x512 with boots anchored near y=476 (identical silhouette across all poses)
    S = 512
    cw, ch = cropped.size
    target_h = 442
    scale = target_h / float(ch)
    nw, nh = int(cw * scale), int(ch * scale)
    if nw > 450:
        scale = 450.0 / float(cw)
        nw, nh = int(cw * scale), int(ch * scale)
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    paste_x = (S - nw) // 2
    paste_y = 472 - nh  # bottom of boots locked at pixel y=472 -> Unity localY = (256-472)/100 = -2.16!
    canvas.paste(resized, (paste_x, paste_y), resized)

    # Save idle
    idle_path = os.path.join(SPRITES_DIR, "menu_robot_idle.png")
    canvas.save(idle_path, "PNG", optimize=True)

    # Measure exact boot soles!
    px = canvas.load()
    l_max_y, r_max_y = 0, 0
    for y in range(400, S):
        for x in range(S // 2):
            if px[x, y][3] > 60 and y > l_max_y: l_max_y = y
        for x in range(S // 2, S):
            if px[x, y][3] > 60 and y > r_max_y: r_max_y = y
    l_xs = [x for x in range(S // 2) if px[x, max(0, l_max_y - 6)][3] > 60]
    r_xs = [x for x in range(S // 2, S) if px[x, max(0, r_max_y - 6)][3] > 60]
    lx_u = ((min(l_xs) + max(l_xs)) * 0.5 - S * 0.5) / 100.0 if l_xs else -0.58
    rx_u = ((min(r_xs) + max(r_xs)) * 0.5 - S * 0.5) / 100.0 if r_xs else 0.58
    ly_u = (S * 0.5 - l_max_y) / 100.0
    ry_u = (S * 0.5 - r_max_y) / 100.0
    print(f"[ROBOT BOOTS] L=({lx_u:.3f}, {ly_u:.3f}) R=({rx_u:.3f}, {ry_u:.3f})")

    visor_box = detect_visor_box(canvas)
    print(f"[ROBOT VISOR] box={visor_box}")

    for mode, fname in [
        ("blink", "menu_robot_blink.png"),
        ("happy", "menu_robot_happy.png"),
        ("miss", "menu_robot_miss.png"),
        ("lookup", "menu_robot_lookup.png"),
        ("win", "mascot_win.png"),
        ("lose", "mascot_lose.png"),
    ]:
        out = draw_expression_on_robot(canvas, visor_box, mode)
        out.save(os.path.join(SPRITES_DIR, fname), "PNG", optimize=True)

    # Smooth eye-free normal map matching ALL 5 poses
    generate_normal_map_from_image(
        idle_path,
        os.path.join(SPRITES_DIR, "menu_robot_visor_smooth_n.png"),
        strength=3.0,
        use_alpha_dome=True,
        visor_box=visor_box,
        blur_radius=0.9,
    )
    return (lx_u, ly_u), (rx_u, ry_u)


def generate_amber_thruster_plume() -> str:
    w, h = 256, 384
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    cx = w * 0.5
    for y in range(h):
        ty = y / float(h - 1)
        half_w = w * (0.38 * (1.0 - ty * 0.72) + 0.06 * math.sin(ty * math.pi))
        vert_fade = math.pow(1.0 - ty, 1.15)
        if ty < 0.06:
            vert_fade *= ty / 0.06
        for x in range(w):
            dist = abs(x - cx) / max(1.0, half_w)
            if dist >= 1.0:
                continue
            rad = 1.0 - dist
            outer = math.pow(rad, 1.55) * vert_fade
            mid = math.pow(rad, 2.5) * math.pow(1.0 - ty * 0.75, 1.2)
            core = math.pow(rad, 4.4) * math.pow(1.0 - ty * 0.88, 1.6)
            # Warm Amber-Orange outer -> Sun Gold mid -> crisp hot white inner flame
            r = 255 * outer + 255 * mid * 0.35 + 255 * core * 0.45
            g = 115 * outer + 185 * mid * 0.55 + 245 * core * 0.55
            b = 12 * outer + 28 * mid + 215 * core
            a = min(1.0, outer * 0.88 + mid * 0.45 + core * 0.65)
            px[x, y] = (int(min(255, r)), int(min(255, g)), int(min(255, b)), int(min(255, a * 255.0)))
    dst = os.path.join(SPRITES_DIR, "vfx_thruster_plume.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def generate_hybrid_arm(is_left: bool):
    S = 512
    SS = 2
    W = S * SS
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    glow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    gd = ImageDraw.Draw(glow)

    accent = AMBER if is_left else VIOLET
    accent_hi = SUN_GOLD if is_left else COBALT_HI

    # Draw left arm reaching from bottom-left (0, W) toward upper-right (tip ~ 410, 155)
    # Shoulder joint / upper steel arm
    d.line([(int(W * 0.08), int(W * 0.96)), (int(W * 0.30), int(W * 0.62))], fill=OBSIDIAN_DEEP, width=152)
    d.line([(int(W * 0.08), int(W * 0.96)), (int(W * 0.30), int(W * 0.62))], fill=STEEL_DARK, width=124)
    d.line([(int(W * 0.09), int(W * 0.95)), (int(W * 0.29), int(W * 0.61))], fill=STEEL, width=76)

    # Elbow ring
    ex, ey = int(W * 0.30), int(W * 0.62)
    d.ellipse([ex - 86, ey - 86, ex + 86, ey + 86], fill=STEEL_DARK, outline=OBSIDIAN_DEEP, width=14)
    d.ellipse([ex - 64, ey - 64, ex + 64, ey + 64], fill=STEEL, outline=OBSIDIAN_DEEP, width=10)
    d.ellipse([ex - 36, ey - 36, ex + 36, ey + 36], fill=COBALT, outline=OBSIDIAN_DEEP, width=8)
    gd.ellipse([ex - 38, ey - 38, ex + 38, ey + 38], outline=accent, width=14)

    # Forearm gauntlet (deep cobalt blue + magenta neon cuff) with rounded endcaps
    fx0, fy0 = ex, ey
    fx1, fy1 = int(W * 0.60), int(W * 0.42)
    d.line([(fx0, fy0), (fx1, fy1)], fill=OBSIDIAN_DEEP, width=168)
    d.ellipse([fx1 - 84, fy1 - 84, fx1 + 84, fy1 + 84], fill=OBSIDIAN_DEEP)
    d.line([(fx0, fy0), (fx1, fy1)], fill=COBALT, width=136)
    d.ellipse([fx1 - 68, fy1 - 68, fx1 + 68, fy1 + 68], fill=COBALT)
    d.line([(int(W * 0.33), int(W * 0.59)), (int(W * 0.57), int(W * 0.43))], fill=COBALT_HI, width=54)

    # Solid articulated metallic wrist bridge connecting forearm cleanly to emitter hand (ZERO gap!)
    hx, hy = int(W * 0.72), int(W * 0.35)
    d.line([(fx1 - 10, fy1 + 6), (hx, hy)], fill=OBSIDIAN_DEEP, width=116)
    d.line([(fx1 - 10, fy1 + 6), (hx, hy)], fill=STEEL_DARK, width=88)
    d.line([(fx1 - 10, fy1 + 6), (hx, hy)], fill=STEEL, width=48)

    # Sunset Magenta neon wrist cuff ring
    wx, wy = int(W * 0.57), int(W * 0.44)
    d.line([(wx - 36, wy - 64), (wx + 36, wy + 64)], fill=OBSIDIAN_DEEP, width=38)
    d.line([(wx - 34, wy - 60), (wx + 34, wy + 60)], fill=MAGENTA, width=22)
    gd.line([(wx - 36, wy - 64), (wx + 36, wy + 64)], fill=MAGENTA, width=34)

    # Metallic hand housing + single prominent round spotlight emitter lens!
    d.ellipse([hx - 78, hy - 78, hx + 78, hy + 78], fill=INDIGO, outline=OBSIDIAN_DEEP, width=14)
    d.ellipse([hx - 54, hy - 54, hx + 54, hy + 54], fill=accent, outline=OBSIDIAN_DEEP, width=10)
    d.ellipse([hx - 30, hy - 30, hx + 30, hy + 30], fill=WHITE)
    gd.ellipse([hx - 62, hy - 62, hx + 62, hy + 62], fill=accent_hi)

    # Compact upper & lower fingers gripping forward
    d.polygon([(hx + 20, hy - 70), (hx + 118, hy - 96), (hx + 132, hy - 56), (hx + 34, hy - 32)], fill=STEEL, outline=OBSIDIAN_DEEP, width=10)
    d.polygon([(hx + 32, hy + 30), (hx + 136, hy + 20), (hx + 130, hy + 62), (hx + 28, hy + 68)], fill=STEEL, outline=OBSIDIAN_DEEP, width=10)

    if not is_left:
        im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        glow = glow.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    out = im.resize((S, S), Image.Resampling.LANCZOS)
    gout = glow.filter(ImageFilter.GaussianBlur(radius=12)).resize((S, S), Image.Resampling.LANCZOS)

    side = "left" if is_left else "right"
    arm_path = os.path.join(SPRITES_DIR, f"robot_arm_{side}.png")
    out.save(arm_path, "PNG", optimize=True)
    gout.save(os.path.join(SPRITES_DIR, f"robot_arm_{side}_glow.png"), "PNG", optimize=True)
    generate_normal_map_from_image(arm_path, os.path.join(SPRITES_DIR, f"robot_arm_{side}_n.png"), strength=3.5, use_alpha_dome=True, blur_radius=0.9)


def generate_hybrid_vending_machine():
    """1080x1920 Hybrid vending machine preserving EXACT glass window & 5 shelf lip coordinates:
    - Glass: left=57, right=870, top=209, bot=1598
    - Shelf lips: y = 351, 604, 863, 1119, 1377
    Right control panel features crisp physical hardware:
    status LEDs, recessed Credit/Multiplier display, labeled 3x4 keypad,
    prominent Amber Coin-Slot + Run-Coins module, Coin Return flap, bottom chute, louvers.
    """
    w, h = 1080, 1920
    im = Image.new("RGBA", (w, h), OBSIDIAN_DEEP)
    d = ImageDraw.Draw(im)

    # Outer cabinet chassis
    d.rounded_rectangle([14, 14, w - 14, h - 14], radius=28, fill=INDIGO_DARK, outline=OBSIDIAN_DEEP, width=10)
    d.rounded_rectangle([24, 24, w - 24, h - 24], radius=24, outline=VIOLET, width=4)
    # Subtle metallic side sheen
    d.rectangle([28, 28, 52, h - 28], fill=(28, 32, 62, 255))
    d.rectangle([w - 42, 28, w - 28, h - 28], fill=(12, 14, 28, 255))

    # Top marquee frame (for HUD strip)
    d.rounded_rectangle([42, 42, w - 42, 184], radius=16, fill=OBSIDIAN, outline=COBALT, width=4)
    d.line([(58, 178), (w - 58, 178)], fill=MAGENTA, width=3)

    # Main glass display window (exact calibrated coords!)
    gx0, gy0, gx1, gy1 = 57, 209, 870, 1598
    d.rectangle([gx0, gy0, gx1, gy1], fill=(10, 12, 24, 255), outline=COBALT, width=5)

    # 3 subtle perspective back-wall bay dividers
    bay_w = (gx1 - gx0) / 3.0
    for k in (1, 2):
        bx = int(gx0 + k * bay_w)
        d.line([(bx, gy0 + 10), (bx, gy1 - 10)], fill=(26, 30, 58, 255), width=3)

    # 5 perspective shelves with crisp metallic rails, side walls, and center spiral coils
    shelf_ys = [351, 604, 863, 1119, 1377]
    vanish_x = (gx0 + gx1) * 0.5
    for sy in shelf_ys:
        depth_top = sy - 76
        # Dark recessed back shelf plane
        d.rectangle([gx0 + 6, depth_top, gx1 - 6, sy], fill=(18, 22, 46, 255))
        # Shelf underside shadow
        d.rectangle([gx0 + 6, sy, gx1 - 6, sy + 20], fill=(8, 9, 18, 255))
        # Crisp front aluminum shelf lip
        d.rectangle([gx0 + 4, sy - 6, gx1 - 4, sy + 4], fill=(42, 48, 86, 255), outline=OBSIDIAN, width=2)

        for col in range(3):
            cx = int(gx0 + (col + 0.5) * bay_w)
            back_cx = int(cx + (vanish_x - cx) * 0.08)
            rail_col = MAGENTA if col == 1 else COBALT_HI
            # Left & right perspective guide rails
            d.line([(cx - 86, sy - 4), (back_cx - 64, depth_top + 6)], fill=rail_col, width=4)
            d.line([(cx + 86, sy - 4), (back_cx + 64, depth_top + 6)], fill=rail_col, width=4)
            # Center spiral coil arcs
            for ring in range(6):
                rt = ring / 5.0
                ry = int(sy - 14 - rt * 48)
                rx = int(cx + (back_cx - cx) * rt)
                rw = int(34 - rt * 8)
                d.arc([rx - rw, ry - 12, rx + rw, ry + 12], start=195, end=345, fill=STEEL_LIGHT if ring % 2 == 0 else rail_col, width=4)
            # Tiny glowing price tag plate on lip
            d.rounded_rectangle([cx - 26, sy + 2, cx + 26, sy + 14], radius=3, fill=AMBER if col == 1 else COBALT)

    # Diagonal subtle glass reflection sheen
    refl = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rd = ImageDraw.Draw(refl)
    rd.polygon([(140, gy0 + 4), (210, gy0 + 4), (112, gy1 - 4), (62, gy1 - 4)], fill=(140, 160, 255, 16))
    rd.polygon([(230, gy0 + 4), (255, gy0 + 4), (156, gy1 - 4), (132, gy1 - 4)], fill=(255, 120, 200, 12))
    im = Image.alpha_composite(im, refl)
    d = ImageDraw.Draw(im)

    # Outer bezel inner rim accent
    d.rectangle([gx0, gy0, gx1, gy1], outline=COBALT, width=4)

    # ========== RIGHT PHYSICAL CONTROL COLUMN (x = 890..1052) ==========
    px0, px1 = 890, 1052
    d.rounded_rectangle([px0, gy0, px1, gy1], radius=18, fill=(14, 16, 34, 255), outline=INDIGO_BORDER, width=4)
    pcx = (px0 + px1) // 2

    # 1. Top 3 Status Indicator Bezels
    for i, scol in enumerate((MAGENTA, AMBER, COBALT_HI)):
        sy = 252 + i * 54
        d.ellipse([pcx - 16, sy - 16, pcx + 16, sy + 16], fill=OBSIDIAN, outline=STEEL_LIGHT, width=3)
        d.ellipse([pcx - 9, sy - 9, pcx + 9, sy + 9], fill=scol)

    # 2. Recessed Credit / Multiplier Mini-Display (matches KeypadMiniDisplayText @ world x~10.12, y~7.35 -> py~585!)
    d.rounded_rectangle([px0 + 14, 514, px1 - 14, 650], radius=12, fill=OBSIDIAN, outline=COBALT, width=4)
    d.rounded_rectangle([px0 + 22, 522, px1 - 22, 642], radius=8, fill=(10, 12, 22, 255), outline=(36, 52, 110, 255), width=2)
    # Tiny "MULT" header strip inside display
    d.rectangle([px0 + 30, 528, px1 - 30, 536], fill=(32, 48, 96, 255))

    # 3. Sculpted 3x4 Metallic Keypad with labels
    kp_top = 696
    d.rounded_rectangle([px0 + 14, kp_top - 16, px1 - 14, kp_top + 224], radius=12, fill=(10, 12, 26, 255), outline=INDIGO_BORDER, width=3)
    labels = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#"]
    try:
        kfont = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 18)
    except Exception:
        kfont = ImageFont.load_default()
    for r in range(4):
        for c in range(3):
            kx0 = px0 + 24 + c * 40
            ky0 = kp_top + r * 52
            d.rounded_rectangle([kx0, ky0, kx0 + 34, ky0 + 40], radius=6, fill=INDIGO_MID, outline=OBSIDIAN_DEEP, width=3)
            d.line([(kx0 + 5, ky0 + 5), (kx0 + 29, ky0 + 5)], fill=STEEL_LIGHT, width=2)
            lbl = labels[r * 3 + c]
            d.text((kx0 + 11, ky0 + 10), lbl, fill=(195, 204, 245, 255), font=kfont)

    # 4. Prominent Coin-Slot & Run-Coins Module (y = 948..1194 -> centered around world y = 0.05!)
    d.rounded_rectangle([px0 + 14, 948, px1 - 14, 1194], radius=14, fill=(22, 24, 48, 255), outline=AMBER, width=4)
    # Recessed metallic coin slit faceplate
    d.rounded_rectangle([pcx - 28, 968, pcx + 28, 1068], radius=10, fill=STEEL_DARK, outline=STEEL_LIGHT, width=3)
    d.rounded_rectangle([pcx - 6, 984, pcx + 6, 1052], radius=4, fill=OBSIDIAN_DEEP, outline=AMBER, width=3)
    d.line([(pcx, 990), (pcx, 1046)], fill=SUN_GOLD, width=4)
    # Small recessed Run-Coins digital readout window directly beneath coin slit!
    d.rounded_rectangle([px0 + 24, 1084, px1 - 24, 1174], radius=8, fill=OBSIDIAN_DEEP, outline=AMBER, width=2)

    # 5. Coin Return Flap (Ultra-Violet trim)
    d.rounded_rectangle([px0 + 28, 1244, px1 - 28, 1348], radius=12, fill=OBSIDIAN, outline=VIOLET, width=4)
    d.rounded_rectangle([px0 + 38, 1254, px1 - 38, 1338], radius=8, fill=(14, 16, 30, 255))

    # 6. Bottom Dispenser Chute Bay
    d.rounded_rectangle([62, 1644, 868, 1844], radius=18, fill=OBSIDIAN, outline=COBALT, width=4)
    d.line([(84, 1650), (846, 1650)], fill=MAGENTA, width=3)

    # 7. Metallic Cooling Louvers (bottom-right)
    for k in range(6):
        ly = 1664 + k * 28
        d.rounded_rectangle([px0 + 18, ly, px1 - 18, ly + 12], radius=5, fill=OBSIDIAN_DEEP, outline=INDIGO_BORDER, width=2)

    dst = os.path.join(SPRITES_DIR, "vendingmachine_neon.png")
    im.save(dst, "PNG", optimize=True)
    generate_normal_map_from_image(dst, os.path.join(SPRITES_DIR, "vendingmachine_neon_n.png"), strength=4.2, use_alpha_dome=False, blur_radius=0.7)


def generate_hybrid_mock_ad(filename: str, accent_a, accent_b, accent_mid):
    w_out, h_out = 1080, 144
    SS = 2
    w, h = w_out * SS, h_out * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    d.rounded_rectangle([8, 8, w - 8, h - 8], radius=28, fill=(9, 11, 18, 250), outline=OBSIDIAN_DEEP, width=12)
    d.rounded_rectangle([20, 20, w - 20, h - 20], radius=20, outline=accent_a, width=7)
    d.line([(44, h - 20), (w - 44, h - 20)], fill=accent_b, width=7)

    for k in range(1, 5):
        yy = int(h * k / 5)
        d.line([(140, yy), (w - 140, yy)], fill=(25, 28, 56, 180), width=2)

    for i in range(2):
        off = i * 36
        col = accent_mid if i == 1 else accent_a
        d.polygon([(50 + off, h - 28), (74 + off, h - 28), (106 + off, 28), (82 + off, 28)], fill=col)
        col_r = accent_mid if i == 1 else accent_b
        d.polygon([(w - 74 - off, h - 28), (w - 50 - off, h - 28), (w - 82 - off, 28), (w - 106 - off, 28)], fill=col_r)

    out = im.resize((w_out, h_out), Image.Resampling.LANCZOS)
    out.save(os.path.join(SPRITES_DIR, filename), "PNG", optimize=True)


def main():
    robot_src = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_ROBOT_SRC
    os.makedirs(SPRITES_DIR, exist_ok=True)
    build_robot_sprites(robot_src)
    generate_amber_thruster_plume()
    generate_hybrid_arm(True)
    generate_hybrid_arm(False)
    generate_hybrid_vending_machine()
    generate_hybrid_mock_ad("ad_banner_top.png", COBALT, MAGENTA, AMBER)
    generate_hybrid_mock_ad("ad_banner_bottom.png", VIOLET, AMBER, MAGENTA)
    print("[V11-HYBRID] Generated all Hybrid robot, thruster, arm, vending cabinet & ad assets cleanly!")


if __name__ == "__main__":
    main()
