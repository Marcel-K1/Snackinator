#!/usr/bin/env python3
"""
Generate V14 assets for Snackinator (Python 3 + Pillow only, NO numpy):
1) Realistic 3D helical brushed-steel vending machine coils in:
   - Assets/Sprites/vendingmachine_neon.png (preserves EXACT glass & shelf coordinates!)
   - Assets/Sprites/vendingmachine_neon_n.png (regenerated normal map for crisp metallic glints)
2) Cuter, friendlier robot arms closer to MainMenu hero robot proportions:
   - Assets/Sprites/robot_arm_left.png / right.png
   - Assets/Sprites/robot_arm_left_glow.png / right_glow.png
   - Assets/Sprites/robot_arm_left_n.png / right_n.png
3) Crisp rounded Pause icon:
   - Assets/Sprites/icon_ui_pause.png (128x128 RGBA, supersampled 512->128)
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SPRITES_DIR = os.path.join(ROOT, "Assets", "Sprites")

# Hybrid Concept 1 + 2 Palette
OBSIDIAN_DEEP = (7, 9, 18, 255)
OBSIDIAN = (9, 11, 16, 255)
INDIGO_DARK = (16, 18, 38, 255)
INDIGO_MID = (25, 28, 56, 255)
INDIGO_BORDER = (56, 64, 112, 255)

COBALT = (0, 77, 255, 255)
COBALT_HI = (78, 148, 255, 255)
VIOLET = (141, 0, 255, 255)
MAGENTA = (255, 0, 127, 255)
MAGENTA_HI = (255, 148, 206, 255)
AMBER = (255, 176, 0, 255)
SUN_GOLD = (255, 229, 0, 255)

STEEL_DARK = (42, 48, 72, 255)
STEEL_MID = (82, 92, 126, 255)
STEEL_LIGHT = (158, 170, 205, 255)
STEEL_SPEC = (228, 236, 255, 255)
WHITE = (248, 250, 255, 255)


def generate_normal_map_from_image(src_path: str, dst_path: str, strength: float = 4.2, use_alpha_dome: bool = False, blur_radius: float = 0.7):
    src = Image.open(src_path).convert("RGBA")
    w, h = src.size
    gray = src.convert("L").filter(ImageFilter.GaussianBlur(radius=blur_radius)) if blur_radius > 0 else src.convert("L")
    alpha_blur = src.split()[3].filter(ImageFilter.GaussianBlur(radius=12)) if use_alpha_dome else None

    gpx = gray.load()
    apx = src.load()
    abpx = alpha_blur.load() if alpha_blur else None
    out = Image.new("RGB", (w, h), (128, 128, 255))
    opx = out.load()
    inv255 = 1.0 / 255.0
    dome_w = 0.52 if use_alpha_dome else 0.0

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
            if abpx is not None:
                adx = ((abpx[xp, ym] + 2 * abpx[xp, y] + abpx[xp, yp]) - (abpx[xm, ym] + 2 * abpx[xm, y] + abpx[xm, yp])) * inv255
                ady = ((abpx[xm, yp] + 2 * abpx[x, yp] + abpx[xp, yp]) - (abpx[xm, ym] + 2 * abpx[x, ym] + abpx[xp, ym])) * inv255
                dx = dx * (1.0 - dome_w) + adx * 3.8 * dome_w
                dy = dy * (1.0 - dome_w) + ady * 3.8 * dome_w
            nx, ny, nz = -dx * strength, dy * strength, 1.0
            il = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            opx[x, y] = (
                int(max(0, min(255, (nx * il * 0.5 + 0.5) * 255))),
                int(max(0, min(255, (ny * il * 0.5 + 0.5) * 255))),
                int(max(0, min(255, (nz * il * 0.5 + 0.5) * 255))),
            )
    out.save(dst_path, "PNG", optimize=True)


def draw_realistic_coil(draw: ImageDraw.ImageDraw, shadow_draw: ImageDraw.ImageDraw, cx: int, back_cx: int, sy: int, depth_top: int):
    """Draw a mechanically believable 3D perspective helical brushed-steel vending coil."""
    # Rear dark mounting plate + drive motor hub
    hub_y = depth_top + 28
    draw.rounded_rectangle([back_cx - 32, hub_y - 16, back_cx + 32, hub_y + 18], radius=5, fill=(24, 28, 48, 255), outline=(66, 76, 114, 255), width=2)
    draw.ellipse([back_cx - 13, hub_y - 12, back_cx + 13, hub_y + 14], fill=(42, 48, 76, 255), outline=(110, 122, 162, 255), width=2)
    draw.ellipse([back_cx - 5, hub_y - 4, back_cx + 5, hub_y + 6], fill=(16, 20, 36, 255))

    # Central horizontal steel guide rod / floor track under coil
    draw.line([(back_cx, hub_y + 18), (cx, sy - 6)], fill=(38, 44, 72, 255), width=6)
    draw.line([(back_cx - 2, hub_y + 18), (cx - 2, sy - 6)], fill=(86, 98, 136, 255), width=2)

    turns = 7
    segs_per_turn = 26
    total_segs = turns * segs_per_turn

    # Cast shadow on shelf floor beneath coil
    for s in range(total_segs):
        t = s / float(total_segs)
        ang = t * turns * 2.0 * math.pi + 0.35
        # Only project shadow on lower coil pass
        if math.sin(ang) < 0.25:
            px = back_cx + (cx - back_cx) * t + math.cos(ang) * (24 + 14 * t)
            py = (hub_y + 16) + (sy - 8 - (hub_y + 16)) * t
            shadow_draw.ellipse([px - 4, py - 2, px + 4, py + 2], fill=(0, 0, 0, 62))

    # Pass 1: Back half-turns (depth occluded, darker gunmetal wire)
    back_pts = []
    front_pts = []
    for s in range(total_segs + 1):
        t = s / float(total_segs)
        ang = t * turns * 2.0 * math.pi + 0.35
        rx = 24.0 + 16.0 * t
        ry = 14.0 + 10.0 * t
        center_x = back_cx + (cx - back_cx) * t
        center_y = (depth_top + 32) + (sy - 26 - (depth_top + 32)) * t
        x = center_x + math.cos(ang) * rx
        y = center_y + math.sin(ang) * ry
        z = math.sin(ang)  # >0 = front/bottom closest to viewer, <0 = rear/top
        if z < 0.0:
            back_pts.append((x, y, t, s))
            front_pts.append(None)
        else:
            front_pts.append((x, y, t, s))
            back_pts.append(None)

    def draw_wire_runs(pts, dark_col, mid_col, spec_col, width_mul=1.0):
        run = []
        for p in pts + [None]:
            if p is not None:
                run.append(p)
            else:
                if len(run) >= 2:
                    for i in range(len(run) - 1):
                        x0, y0, t0, _ = run[i]
                        x1, y1, t1, _ = run[i + 1]
                        w = max(2, int(round((3.4 + 3.2 * ((t0 + t1) * 0.5)) * width_mul)))
                        draw.line([(x0, y0), (x1, y1)], fill=dark_col, width=w + 2)
                        draw.line([(x0, y0), (x1, y1)], fill=mid_col, width=w)
                        if spec_col is not None and w >= 4:
                            draw.line([(x0, y0 - 1.2), (x1, y1 - 1.2)], fill=spec_col, width=max(1, w // 3))
                run = []

    # Back coils: dark recessed steel
    draw_wire_runs(back_pts, (14, 17, 30, 255), (68, 76, 108, 255), None, width_mul=0.88)
    # Front coils: crisp brushed chrome with bright specular glint
    draw_wire_runs(front_pts, (18, 22, 40, 255), (156, 168, 204, 255), (235, 242, 255, 255), width_mul=1.0)

    # Bent front wire pusher tip (realistic ending curl!)
    last_p = None
    for p in reversed(front_pts):
        if p is not None:
            last_p = p
            break
    if last_p is not None:
        lx, ly, _, _ = last_p
        draw.line([(lx, ly), (lx - 10, ly - 10)], fill=(18, 22, 40, 255), width=8)
        draw.line([(lx, ly), (lx - 10, ly - 10)], fill=STEEL_LIGHT, width=5)
        draw.ellipse([lx - 14, ly - 14, lx - 6, ly - 6], fill=STEEL_SPEC)


def generate_v14_vending_machine():
    """Exact same calibrated dimensions & right panel as V11, upgraded with realistic 3D helical coils!"""
    w, h = 1080, 1920
    im = Image.new("RGBA", (w, h), OBSIDIAN_DEEP)
    d = ImageDraw.Draw(im)

    # Outer cabinet chassis
    d.rounded_rectangle([14, 14, w - 14, h - 14], radius=28, fill=INDIGO_DARK, outline=OBSIDIAN_DEEP, width=10)
    d.rounded_rectangle([24, 24, w - 24, h - 24], radius=24, outline=VIOLET, width=4)
    d.rectangle([28, 28, 52, h - 28], fill=(28, 32, 62, 255))
    d.rectangle([w - 42, 28, w - 28, h - 28], fill=(12, 14, 28, 255))

    # Top marquee frame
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

    # 5 perspective shelves with crisp metallic rails & realistic 3D chrome helical coils!
    shelf_ys = [351, 604, 863, 1119, 1377]
    vanish_x = (gx0 + gx1) * 0.5
    shadow_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow_layer)

    for sy in shelf_ys:
        depth_top = sy - 78
        # Dark recessed back shelf plane with gentle depth gradient
        d.rectangle([gx0 + 6, depth_top, gx1 - 6, sy], fill=(16, 20, 42, 255))
        d.rectangle([gx0 + 6, sy - 24, gx1 - 6, sy], fill=(24, 28, 54, 255))
        # Shelf underside shadow
        d.rectangle([gx0 + 6, sy, gx1 - 6, sy + 20], fill=(8, 9, 18, 255))
        # Crisp front aluminum shelf lip + top specular edge
        d.rectangle([gx0 + 4, sy - 6, gx1 - 4, sy + 4], fill=(48, 56, 96, 255), outline=OBSIDIAN, width=2)
        d.line([(gx0 + 6, sy - 5), (gx1 - 6, sy - 5)], fill=(120, 132, 174, 255), width=2)

        for col in range(3):
            cx = int(gx0 + (col + 0.5) * bay_w)
            back_cx = int(cx + (vanish_x - cx) * 0.08)
            rail_col = (106, 118, 160, 255)
            accent_tag = AMBER if col == 1 else (COBALT_HI if col == 0 else MAGENTA)
            # Left & right brushed steel perspective lane dividers
            d.line([(cx - 88, sy - 4), (back_cx - 64, depth_top + 6)], fill=(18, 22, 42, 255), width=7)
            d.line([(cx - 88, sy - 4), (back_cx - 64, depth_top + 6)], fill=rail_col, width=3)
            d.line([(cx + 88, sy - 4), (back_cx + 64, depth_top + 6)], fill=(18, 22, 42, 255), width=7)
            d.line([(cx + 88, sy - 4), (back_cx + 64, depth_top + 6)], fill=rail_col, width=3)

            # Realistic 3D helical chrome coil
            draw_realistic_coil(d, sd, cx, back_cx, sy, depth_top)

            # Crisp recessed price tag holder on shelf lip
            d.rounded_rectangle([cx - 28, sy + 2, cx + 28, sy + 14], radius=3, fill=OBSIDIAN, outline=accent_tag, width=2)
            d.line([(cx - 18, sy + 8), (cx + 18, sy + 8)], fill=accent_tag, width=3)

    im = Image.alpha_composite(im, shadow_layer)

    # Diagonal subtle glass reflection sheen
    refl = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rd = ImageDraw.Draw(refl)
    rd.polygon([(140, gy0 + 4), (210, gy0 + 4), (112, gy1 - 4), (62, gy1 - 4)], fill=(140, 160, 255, 15))
    rd.polygon([(230, gy0 + 4), (255, gy0 + 4), (156, gy1 - 4), (132, gy1 - 4)], fill=(255, 120, 200, 11))
    im = Image.alpha_composite(im, refl)
    d = ImageDraw.Draw(im)

    d.rectangle([gx0, gy0, gx1, gy1], outline=COBALT, width=4)

    # ========== RIGHT PHYSICAL CONTROL COLUMN (x = 890..1052) ==========
    px0, px1 = 890, 1052
    d.rounded_rectangle([px0, gy0, px1, gy1], radius=18, fill=(14, 16, 34, 255), outline=INDIGO_BORDER, width=4)
    pcx = (px0 + px1) // 2

    # 1. Top 3 Status Indicator Bezels (y = 252, 306, 360)
    for i, scol in enumerate((MAGENTA, AMBER, COBALT_HI)):
        sy = 252 + i * 54
        d.ellipse([pcx - 16, sy - 16, pcx + 16, sy + 16], fill=OBSIDIAN, outline=STEEL_LIGHT, width=3)
        d.ellipse([pcx - 9, sy - 9, pcx + 9, sy + 9], fill=scol)

    # 2. Recessed Credit / Multiplier Mini-Display (y = 514..650)
    d.rounded_rectangle([px0 + 14, 514, px1 - 14, 650], radius=12, fill=OBSIDIAN, outline=COBALT, width=4)
    d.rounded_rectangle([px0 + 22, 522, px1 - 22, 642], radius=8, fill=(10, 12, 22, 255), outline=(36, 52, 110, 255), width=2)
    d.rectangle([px0 + 30, 528, px1 - 30, 536], fill=(32, 48, 96, 255))

    # 3. Sculpted 3x4 Metallic Keypad with labels (exact centers: x=931,971,1011; y=716,768,820,872)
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
            d.text((kx0 + 11, ky0 + 10), lbl, fill=(210, 218, 250, 255), font=kfont)

    # 4. Prominent Coin-Slot & Run-Coins Module (y = 948..1194)
    d.rounded_rectangle([px0 + 14, 948, px1 - 14, 1194], radius=14, fill=(22, 24, 48, 255), outline=AMBER, width=4)
    d.rounded_rectangle([pcx - 28, 968, pcx + 28, 1068], radius=10, fill=STEEL_DARK, outline=STEEL_LIGHT, width=3)
    d.rounded_rectangle([pcx - 6, 984, pcx + 6, 1052], radius=4, fill=OBSIDIAN_DEEP, outline=AMBER, width=3)
    d.line([(pcx, 990), (pcx, 1046)], fill=SUN_GOLD, width=4)
    d.rounded_rectangle([px0 + 24, 1084, px1 - 24, 1174], radius=8, fill=OBSIDIAN_DEEP, outline=AMBER, width=2)

    # 5. Coin Return Flap
    d.rounded_rectangle([px0 + 28, 1244, px1 - 28, 1348], radius=12, fill=OBSIDIAN, outline=VIOLET, width=4)
    d.rounded_rectangle([px0 + 38, 1254, px1 - 38, 1338], radius=8, fill=(14, 16, 30, 255))

    # 6. Bottom Dispenser Chute Bay
    d.rounded_rectangle([62, 1644, 868, 1844], radius=18, fill=OBSIDIAN, outline=COBALT, width=4)
    d.line([(84, 1650), (846, 1650)], fill=MAGENTA, width=3)

    # 7. Cooling Louvers
    for k in range(6):
        ly = 1664 + k * 28
        d.rounded_rectangle([px0 + 18, ly, px1 - 18, ly + 12], radius=5, fill=OBSIDIAN_DEEP, outline=INDIGO_BORDER, width=2)

    dst = os.path.join(SPRITES_DIR, "vendingmachine_neon.png")
    im.save(dst, "PNG", optimize=True)
    generate_normal_map_from_image(dst, os.path.join(SPRITES_DIR, "vendingmachine_neon_n.png"), strength=4.5, use_alpha_dome=False, blur_radius=0.65)


def draw_capsule(draw, p0, p1, radius, fill, outline=None, outline_w=0):
    x0, y0 = p0
    x1, y1 = p1
    dx, dy = x1 - x0, y1 - y0
    length = math.hypot(dx, dy)
    if length < 1e-4:
        if outline and outline_w > 0:
            draw.ellipse((x0 - radius - outline_w, y0 - radius - outline_w, x0 + radius + outline_w, y0 + radius + outline_w), fill=outline)
        draw.ellipse((x0 - radius, y0 - radius, x0 + radius, y0 + radius), fill=fill)
        return
    nx, ny = -dy / length, dx / length
    if outline and outline_w > 0:
        r = radius + outline_w
        poly = [(x0 + nx * r, y0 + ny * r), (x1 + nx * r, y1 + ny * r), (x1 - nx * r, y1 - ny * r), (x0 - nx * r, y0 - ny * r)]
        draw.polygon(poly, fill=outline)
        draw.ellipse((x0 - r, y0 - r, x0 + r, y0 + r), fill=outline)
        draw.ellipse((x1 - r, y1 - r, x1 + r, y1 + r), fill=outline)
    poly = [(x0 + nx * radius, y0 + ny * radius), (x1 + nx * radius, y1 + ny * radius), (x1 - nx * radius, y1 - ny * radius), (x0 - nx * radius, y0 - ny * radius)]
    draw.polygon(poly, fill=fill)
    draw.ellipse((x0 - radius, y0 - radius, x0 + radius, y0 + radius), fill=fill)
    draw.ellipse((x1 - radius, y1 - radius, x1 + radius, y1 + radius), fill=fill)


def generate_cuter_arms():
    """Plumper, friendlier, chibi-proportioned arms matching menu_robot_idle.png."""
    s = 1024
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    glow = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    dg = ImageDraw.Draw(glow)

    ink = (14, 18, 36, 255)
    c_dark = (14, 48, 162, 255)
    c_mid = (22, 96, 248, 255)
    c_hi = (88, 164, 255, 255)
    c_spec = (196, 224, 255, 240)
    gm_dark = (52, 60, 88, 255)
    gm_mid = (84, 96, 134, 255)
    gm_hi = (132, 146, 188, 255)
    m_dark = (182, 14, 96, 255)
    m_main = (255, 36, 142, 255)
    m_hi = (255, 162, 212, 245)

    shoulder = (90, 995)
    elbow = (310, 675)
    wrist = (635, 415)
    hand = (745, 340)

    # Plumper soft rounded upper arm strut
    draw_capsule(d, shoulder, elbow, 88, gm_dark, ink, 22)
    draw_capsule(d, (shoulder[0] - 8, shoulder[1] - 10), (elbow[0] - 8, elbow[1] - 10), 60, gm_mid)
    draw_capsule(d, (shoulder[0] - 26, shoulder[1] - 24), (elbow[0] - 26, elbow[1] - 24), 22, gm_hi)

    # Cute rounded shoulder armor bubble
    draw_capsule(d, (132, 930), (222, 795), 98, c_dark, ink, 20)
    draw_capsule(d, (128, 922), (216, 788), 76, c_mid)
    draw_capsule(d, (118, 902), (192, 792), 30, c_hi)
    # Soft glossy highlight dot
    d.ellipse((142, 822, 178, 858), fill=c_spec)

    # Big cute round elbow joint ball
    ex, ey = elbow
    d.ellipse((ex - 108, ey - 108, ex + 108, ey + 108), fill=ink)
    d.ellipse((ex - 88, ey - 88, ex + 88, ey + 88), fill=gm_dark)
    d.ellipse((ex - 64, ey - 64, ex + 64, ey + 64), fill=gm_mid)
    d.ellipse((ex - 38, ey - 44, ex + 18, ey + 12), fill=gm_hi)

    # Chibi plump Cobalt gauntlet forearm
    draw_capsule(d, elbow, wrist, 118, c_dark, ink, 22)
    draw_capsule(d, (elbow[0] - 6, elbow[1] - 8), (wrist[0] - 6, wrist[1] - 8), 96, c_mid)
    draw_capsule(d, (elbow[0] + 24, elbow[1] - 58), (wrist[0] - 46, wrist[1] - 42), 34, c_hi)
    # Playful glossy shine pill
    draw_capsule(d, (382, 536), (484, 464), 16, c_spec)
    d.ellipse((520, 412, 548, 440), fill=c_spec)
    # Subtle side LED trim
    draw_capsule(d, (365, 650), (570, 488), 11, (90, 178, 255, 255))
    draw_capsule(dg, (365, 650), (570, 488), 19, (0, 125, 255, 225))

    # Plump rounded Sunset-Magenta wrist cuff ring
    draw_capsule(d, (578, 458), (618, 428), 112, m_dark, ink, 18)
    draw_capsule(d, (582, 454), (614, 428), 94, m_main)
    draw_capsule(d, (568, 428), (594, 408), 32, m_hi)
    draw_capsule(dg, (582, 454), (614, 428), 102, (255, 28, 140, 235))

    # Cute stubby rounded mitten-like articulated fingers
    draw_capsule(d, (728, 252), (836, 200), 42, c_dark, ink, 16)
    draw_capsule(d, (732, 248), (830, 198), 26, c_mid)
    draw_capsule(d, (766, 220), (808, 200), 12, c_spec)

    draw_capsule(d, (768, 384), (884, 366), 42, c_dark, ink, 16)
    draw_capsule(d, (772, 380), (878, 364), 26, c_mid)
    draw_capsule(d, (808, 364), (854, 358), 10, c_hi)

    draw_capsule(d, (782, 314), (876, 286), 34, gm_dark, ink, 14)
    draw_capsule(d, (786, 310), (868, 286), 20, gm_mid)
    draw_capsule(d, (812, 294), (848, 284), 8, gm_hi)

    # Big cute rounded palm housing with warm glowing Amber emitter lens!
    hx, hy = hand
    d.ellipse((hx - 116, hy - 116, hx + 116, hy + 116), fill=ink)
    d.ellipse((hx - 96, hy - 96, hx + 96, hy + 96), fill=gm_dark)
    d.ellipse((hx - 78, hy - 78, hx + 78, hy + 78), fill=c_mid)
    d.ellipse((hx - 62, hy - 62, hx + 62, hy + 62), fill=AMBER)
    d.ellipse((hx - 48, hy - 48, hx + 48, hy + 48), fill=SUN_GOLD)
    d.ellipse((hx - 34, hy - 34, hx + 34, hy + 34), fill=(255, 252, 232, 255))
    d.ellipse((hx - 32, hy - 42, hx - 8, hy - 18), fill=(255, 255, 255, 240))

    dg.ellipse((hx - 98, hy - 98, hx + 98, hy + 98), fill=(255, 196, 48, 240))
    dg.ellipse((hx - 54, hy - 54, hx + 54, hy + 54), fill=(255, 248, 192, 255))

    glow = glow.filter(ImageFilter.GaussianBlur(radius=16))
    arm_l = img.resize((512, 512), Image.Resampling.LANCZOS)
    glow_l = glow.resize((512, 512), Image.Resampling.LANCZOS)
    arm_r = arm_l.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    glow_r = glow_l.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    lp = os.path.join(SPRITES_DIR, "robot_arm_left.png")
    rp = os.path.join(SPRITES_DIR, "robot_arm_right.png")
    arm_l.save(lp, "PNG", optimize=True)
    arm_r.save(rp, "PNG", optimize=True)
    glow_l.save(os.path.join(SPRITES_DIR, "robot_arm_left_glow.png"), "PNG", optimize=True)
    glow_r.save(os.path.join(SPRITES_DIR, "robot_arm_right_glow.png"), "PNG", optimize=True)
    generate_normal_map_from_image(lp, os.path.join(SPRITES_DIR, "robot_arm_left_n.png"), strength=3.6, use_alpha_dome=True, blur_radius=0.8)
    generate_normal_map_from_image(rp, os.path.join(SPRITES_DIR, "robot_arm_right_n.png"), strength=3.6, use_alpha_dome=True, blur_radius=0.8)


def generate_pause_icon():
    s = 512
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((116, 92, 214, 420), radius=38, fill=WHITE)
    d.rounded_rectangle((298, 92, 396, 420), radius=38, fill=WHITE)
    im.resize((128, 128), Image.Resampling.LANCZOS).save(os.path.join(SPRITES_DIR, "icon_ui_pause.png"), "PNG", optimize=True)


def main():
    os.makedirs(SPRITES_DIR, exist_ok=True)
    generate_v14_vending_machine()
    generate_cuter_arms()
    generate_pause_icon()
    print("V14 assets generated cleanly in:", SPRITES_DIR)


if __name__ == "__main__":
    main()
