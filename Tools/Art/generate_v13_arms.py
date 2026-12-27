#!/usr/bin/env python3
"""
Generate V13 Robot Arm sprites matching the Hybrid MainMenu Hero Robot
(Cobalt-Blue rounded armor plates, specular highlights, Sunset-Magenta wrist cuff,
gunmetal joints, articulated friendly robot hand with glowing Amber/Cobalt palm emitter).

Outputs (Python 3 + Pillow only, NO numpy):
  - Assets/Sprites/robot_arm_left.png
  - Assets/Sprites/robot_arm_right.png
  - Assets/Sprites/robot_arm_left_glow.png
  - Assets/Sprites/robot_arm_right_glow.png
  - Assets/Sprites/robot_arm_left_n.png
  - Assets/Sprites/robot_arm_right_n.png
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
    "Assets",
    "Sprites",
)

# Hybrid Hero Robot Colors (sampled to match menu_robot_idle.png)
INK = (13, 17, 34, 255)
GUNMETAL_DARK = (42, 48, 72, 255)
GUNMETAL_MID = (68, 78, 112, 255)
GUNMETAL_HI = (108, 122, 165, 255)

COBALT_DARK = (12, 44, 152, 255)
COBALT_MID = (18, 88, 240, 255)
COBALT_LIGHT = (72, 150, 255, 255)
COBALT_SPEC = (170, 212, 255, 220)

MAGENTA_DARK = (172, 10, 88, 255)
MAGENTA_MAIN = (255, 20, 132, 255)
MAGENTA_HI = (255, 138, 198, 240)

AMBER_RING = (255, 176, 0, 255)
AMBER_HI = (255, 232, 92, 255)
EMITTER_CORE = (255, 250, 232, 255)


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


def build_arm_left():
    s = 1024  # 2x supersampled -> 512x512
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    glow = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    dg = ImageDraw.Draw(glow)

    # Key joint points (lower-left corner reaching diagonally up-right toward vending glass)
    shoulder_off = (72, 1005)
    elbow = (275, 675)
    forearm_mid = (520, 480)
    wrist = (675, 365)
    palm = (775, 305)

    # 1. Upper arm (rounded gunmetal strut with bevel highlight)
    draw_capsule(d, shoulder_off, elbow, 78, GUNMETAL_DARK, INK, 20)
    draw_capsule(d, (shoulder_off[0] - 8, shoulder_off[1] - 12), (elbow[0] - 10, elbow[1] - 8), 52, GUNMETAL_MID)
    draw_capsule(d, (shoulder_off[0] - 24, shoulder_off[1] - 26), (elbow[0] - 26, elbow[1] - 22), 18, GUNMETAL_HI)

    # Upper arm cobalt shoulder cuff plate
    draw_capsule(d, (112, 945), (205, 795), 90, COBALT_DARK, INK, 18)
    draw_capsule(d, (108, 938), (198, 790), 68, COBALT_MID)
    draw_capsule(d, (96, 922), (174, 792), 26, COBALT_LIGHT)
    # Shoulder seam magenta accent ring
    draw_capsule(d, (176, 825), (196, 794), 84, MAGENTA_MAIN, INK, 12)
    draw_capsule(dg, (176, 825), (196, 794), 86, (255, 40, 145, 220))

    # 2. Elbow rounded ball joint matching MainMenu robot
    ex, ey = elbow
    d.ellipse((ex - 106, ey - 106, ex + 106, ey + 106), fill=INK)
    d.ellipse((ex - 88, ey - 88, ex + 88, ey + 88), fill=GUNMETAL_DARK)
    d.ellipse((ex - 64, ey - 64, ex + 64, ey + 64), fill=GUNMETAL_MID)
    d.ellipse((ex - 42, ey - 42, ex + 42, ey + 42), fill=COBALT_MID)
    d.ellipse((ex - 26, ey - 32, ex + 14, ey + 8), fill=COBALT_SPEC)

    # 3. Rounded Cobalt Forearm Gauntlet (matches hero robot forearm plates!)
    draw_capsule(d, elbow, forearm_mid, 102, COBALT_DARK, INK, 20)
    draw_capsule(d, elbow, wrist, 92, COBALT_DARK, INK, 20)
    draw_capsule(d, (elbow[0] - 8, elbow[1] - 10), (wrist[0] - 8, wrist[1] - 10), 74, COBALT_MID)
    # Glossy top highlight strip
    draw_capsule(d, (elbow[0] + 18, elbow[1] - 46), (wrist[0] - 58, wrist[1] - 28), 26, COBALT_LIGHT)
    draw_capsule(d, (elbow[0] + 46, elbow[1] - 62), (wrist[0] - 122, wrist[1] - 24), 10, COBALT_SPEC)
    # Glowing forearm neon side rib
    draw_capsule(d, (335, 650), (585, 462), 11, (75, 160, 255, 255))
    draw_capsule(dg, (335, 650), (585, 462), 18, (0, 125, 255, 230))

    # 4. Iconic Sunset-Magenta Wrist Cuff (just like MainMenu hero robot!)
    draw_capsule(d, (612, 412), (642, 390), 96, MAGENTA_DARK, INK, 16)
    draw_capsule(d, (616, 408), (640, 390), 82, MAGENTA_MAIN)
    draw_capsule(d, (604, 386), (622, 372), 28, MAGENTA_HI)
    draw_capsule(dg, (616, 408), (640, 390), 88, (255, 20, 130, 240))

    # 5. Articulated friendly fingers framing the spotlight palm emitter
    # Upper thumb / index grip
    draw_capsule(d, (746, 250), (880, 198), 32, GUNMETAL_DARK, INK, 15)
    draw_capsule(d, (752, 246), (874, 196), 19, GUNMETAL_HI)
    draw_capsule(d, (834, 214), (886, 198), 23, COBALT_MID, INK, 10)
    # Lower articulated finger grip
    draw_capsule(d, (780, 360), (924, 336), 31, GUNMETAL_DARK, INK, 15)
    draw_capsule(d, (784, 356), (918, 334), 18, GUNMETAL_MID)
    draw_capsule(d, (868, 344), (924, 336), 22, COBALT_MID, INK, 10)
    # Mid side finger nub peeking cleanly
    draw_capsule(d, (802, 294), (906, 266), 24, GUNMETAL_DARK, INK, 12)
    draw_capsule(d, (806, 292), (900, 266), 12, GUNMETAL_HI)

    # 6. Rounded Palm Housing + Glowing Amber Spotlight Emitter Lens (matches chest core!)
    px, py = palm
    d.ellipse((px - 102, py - 102, px + 102, py + 102), fill=INK)
    d.ellipse((px - 86, py - 86, px + 86, py + 86), fill=GUNMETAL_DARK)
    d.ellipse((px - 70, py - 70, px + 70, py + 70), fill=COBALT_MID)
    d.ellipse((px - 56, py - 56, px + 56, py + 56), fill=AMBER_RING)
    d.ellipse((px - 42, py - 42, px + 42, py + 42), fill=AMBER_HI)
    d.ellipse((px - 28, py - 28, px + 28, py + 28), fill=EMITTER_CORE)
    # Palm emitter halo in glow map
    dg.ellipse((px - 86, py - 86, px + 86, py + 86), fill=(255, 190, 35, 220))
    dg.ellipse((px - 46, py - 46, px + 46, py + 46), fill=(255, 245, 180, 255))

    # Crisp panel bolt dots on gauntlet
    for bx, by in [(352, 560), (492, 456), (558, 406)]:
        d.ellipse((bx - 9, by - 9, bx + 9, by + 9), fill=INK)
        d.ellipse((bx - 5, by - 5, bx + 5, by + 5), fill=COBALT_SPEC)

    # Soften glow overlay
    glow = glow.filter(ImageFilter.GaussianBlur(radius=14))
    # Resize to 512x512 RGBA
    arm_l = img.resize((512, 512), Image.Resampling.LANCZOS)
    glow_l = glow.resize((512, 512), Image.Resampling.LANCZOS)
    return arm_l, glow_l


def make_normal_map(rgba_img: Image.Image) -> Image.Image:
    """Compute a smooth beveled tangent-space normal map from sprite alpha (no numpy)."""
    w, h = rgba_img.size
    alpha = rgba_img.getchannel("A")
    # Blur alpha strongly to create rounded cylindrical pillow heightfield
    height_img = alpha.filter(ImageFilter.GaussianBlur(radius=12))
    hp = height_img.load()
    ap = alpha.load()

    out = Image.new("RGBA", (w, h), (128, 128, 255, 255))
    op = out.load()
    strength = 4.2
    for y in range(h):
        ym = max(0, y - 1)
        yp = min(h - 1, y + 1)
        for x in range(w):
            if ap[x, y] < 8:
                op[x, y] = (128, 128, 255, 255)
                continue
            xm = max(0, x - 1)
            xp = min(w - 1, x + 1)
            dx = (hp[xp, y] - hp[xm, y]) / 255.0 * strength
            dy = (hp[x, yp] - hp[x, ym]) / 255.0 * strength
            nx = -dx
            ny = dy  # OpenGL +Y up
            nz = 1.0
            inv = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            r = int(max(0, min(255, (nx * inv * 0.5 + 0.5) * 255)))
            g = int(max(0, min(255, (ny * inv * 0.5 + 0.5) * 255)))
            b = int(max(0, min(255, (nz * inv * 0.5 + 0.5) * 255)))
            op[x, y] = (r, g, b, 255)
    return out


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    arm_l, glow_l = build_arm_left()
    arm_r = arm_l.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    glow_r = glow_l.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    norm_l = make_normal_map(arm_l)
    norm_r = make_normal_map(arm_r)

    arm_l.save(os.path.join(OUT_DIR, "robot_arm_left.png"))
    arm_r.save(os.path.join(OUT_DIR, "robot_arm_right.png"))
    glow_l.save(os.path.join(OUT_DIR, "robot_arm_left_glow.png"))
    glow_r.save(os.path.join(OUT_DIR, "robot_arm_right_glow.png"))
    norm_l.save(os.path.join(OUT_DIR, "robot_arm_left_n.png"))
    norm_r.save(os.path.join(OUT_DIR, "robot_arm_right_n.png"))
    print("V13 robot arms, glow masks, and normal maps generated in:", OUT_DIR)


if __name__ == "__main__":
    main()
