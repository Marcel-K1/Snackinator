"""V9 targeted 2D cel-shaded & URP-2D assets (Python + Pillow only, NO numpy):
- Tangent-space normal maps (*_n.png) derived from luminance Sobel gradients + beveled rims:
  - Assets/Sprites/vendingmachine_neon_n.png
  - Assets/Sprites/menu_alley_bg_n.png
  - Assets/Sprites/robot_arm_left_n.png
  - Assets/Sprites/robot_arm_right_n.png
  - Assets/Sprites/menu_robot_idle_n.png
- Foot air-jet thruster VFX for MainMenu robot grounding:
  - Assets/Sprites/vfx_thruster_plume.png (256x384 RGBA)
  - Assets/Sprites/vfx_thruster_ring.png (256x96 RGBA)
- Thicker, brighter hot-core neon LED tube:
  - Assets/Sprites/vfx_led_strip.png (512x128 RGBA)
- Identical-dimension Mock-Ad placeholder banners:
  - Assets/Sprites/ad_banner_top.png (1080x110 RGBA)
  - Assets/Sprites/ad_banner_bottom.png (1080x110 RGBA)

Run from repo root:
    python3 Tools/Art/generate_v9_assets.py
"""

import math
import os
from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SPRITES_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")


def generate_normal_map(src_name: str, dst_name: str, strength: float = 3.5, use_alpha_dome: bool = False, blur_radius: float = 0.9) -> str:
    src_path = os.path.join(SPRITES_DIR, src_name)
    dst_path = os.path.join(SPRITES_DIR, dst_name)
    im = Image.open(src_path).convert("RGBA")
    w, h = im.size

    # Height from perceived luminance, slightly smoothed so cel-shaded edges bevel cleanly
    gray = im.convert("L")
    if blur_radius > 0:
        gray = gray.filter(ImageFilter.GaussianBlur(radius=blur_radius))

    gpx = gray.load()
    apx = im.load()

    # Optional alpha-based rounded cushion dome for characters/arms so side spotlights wrap nicely
    alpha_blur = None
    if use_alpha_dome:
        a_ch = im.split()[3].filter(ImageFilter.GaussianBlur(radius=max(3.0, min(w, h) * 0.025)))
        alpha_blur = a_ch.load()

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

            # 3x3 Sobel gradients on height
            tl = gpx[xm, ym] * inv255
            tc = gpx[x, ym] * inv255
            tr = gpx[xp, ym] * inv255
            ml = gpx[xm, y] * inv255
            mr = gpx[xp, y] * inv255
            bl = gpx[xm, yp] * inv255
            bc = gpx[x, yp] * inv255
            br = gpx[xp, yp] * inv255

            dx = (tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl)
            dy = (bl + 2.0 * bc + br) - (tl + 2.0 * tc + tr)

            if alpha_blur is not None:
                atl = alpha_blur[xm, ym] * inv255
                atc = alpha_blur[x, ym] * inv255
                atr = alpha_blur[xp, ym] * inv255
                aml = alpha_blur[xm, y] * inv255
                amr = alpha_blur[xp, y] * inv255
                abl = alpha_blur[xm, yp] * inv255
                abc = alpha_blur[x, yp] * inv255
                abr = alpha_blur[xp, yp] * inv255
                adx = (atr + 2.0 * amr + abr) - (atl + 2.0 * aml + abl)
                ady = (abl + 2.0 * abc + abr) - (atl + 2.0 * atc + atr)
                dx = dx * (1.0 - dome_weight) + adx * 3.8 * dome_weight
                dy = dy * (1.0 - dome_weight) + ady * 3.8 * dome_weight

            # OpenGL tangent space: +X right, +Y up (flip image Y), +Z out of screen
            nx = -dx * strength
            ny = dy * strength
            nz = 1.0
            inv_len = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            opx[x, y] = (
                int(max(0, min(255, (nx * inv_len * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (ny * inv_len * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (nz * inv_len * 0.5 + 0.5) * 255.0))),
            )

    out.save(dst_path, "PNG", optimize=True)
    return dst_path


def generate_thruster_plume() -> str:
    w, h = 256, 384
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    cx = w * 0.5

    for y in range(h):
        ty = y / float(h - 1)  # 0 at nozzle top -> 1 at bottom tip
        # Slight flare then taper into crisp air-jet cone
        half_w = w * (0.36 * (1.0 - ty * 0.72) + 0.06 * math.sin(ty * math.pi))
        vert_fade = math.pow(1.0 - ty, 1.15)
        if ty < 0.06:
            vert_fade *= ty / 0.06
        for x in range(w):
            dist = abs(x - cx) / max(1.0, half_w)
            if dist >= 1.0:
                continue
            rad = 1.0 - dist
            # Outer electric cyan envelope + mid mint/gold streak + bright hot-white inner jet core
            outer = math.pow(rad, 1.6) * vert_fade
            core = math.pow(rad, 4.2) * math.pow(1.0 - ty * 0.90, 1.5)
            streak = 0.5 + 0.5 * math.sin((x - cx) * 0.24)
            gold_mix = max(0.0, 1.0 - ty * 2.2) * math.pow(rad, 2.2) * 0.28

            r = 46 * outer + 225 * core + 210 * gold_mix
            g = 228 * outer + 250 * core + 165 * gold_mix + 22 * streak * outer
            b = 255 * outer + 255 * core + 60 * gold_mix
            a = min(1.0, outer * 0.85 + core * 0.75)
            px[x, y] = (
                int(min(255, r)),
                int(min(255, g)),
                int(min(255, b)),
                int(min(255, a * 255.0)),
            )

    dst = os.path.join(SPRITES_DIR, "vfx_thruster_plume.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def generate_thruster_ring() -> str:
    w, h = 256, 96
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    cx, cy = w * 0.5, h * 0.5
    rx, ry = w * 0.48, h * 0.44

    for y in range(h):
        dy = (y - cy) / ry
        for x in range(w):
            dx = (x - cx) / rx
            d = math.sqrt(dx * dx + dy * dy)
            if d > 1.0:
                continue
            # Soft central cushion + two crisp hover ripple rings
            cushion = math.pow(1.0 - d, 2.2) * 0.65
            ring1 = math.exp(-math.pow((d - 0.54) / 0.11, 2.0)) * 0.75
            ring2 = math.exp(-math.pow((d - 0.82) / 0.08, 2.0)) * 0.50
            intensity = min(1.0, cushion + ring1 + ring2)
            r = int(min(255, 68 * intensity + 170 * cushion))
            g = int(min(255, 232 * intensity + 40 * cushion))
            b = int(min(255, 255 * intensity))
            a = int(min(255, intensity * 230.0))
            px[x, y] = (r, g, b, a)

    dst = os.path.join(SPRITES_DIR, "vfx_thruster_ring.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def generate_thick_led_strip() -> str:
    w, h = 512, 128
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    cy = (h - 1) * 0.5

    for y in range(h):
        dy = abs(y - cy) / (h * 0.5)
        # Rich outer neon halo + thick hot-white inner tube core (~26% height)
        halo = math.pow(max(0.0, 1.0 - dy), 1.85)
        tube = 1.0 if dy <= 0.24 else math.exp(-math.pow((dy - 0.24) / 0.13, 2.0))
        hot_core = 1.0 if dy <= 0.13 else math.exp(-math.pow((dy - 0.13) / 0.08, 2.0))

        for x in range(w):
            # Subtle rounded end caps so segments butt together seamlessly without harsh dark gaps
            edge_x = min(x, w - 1 - x)
            end_fade = min(1.0, (edge_x + 4.0) / 14.0)
            lum = min(1.0, halo * 0.72 + tube * 0.68) * end_fade
            core_w = hot_core * 0.65
            v = int(min(255, (lum * 0.65 + core_w + 0.22 * tube) * 255.0))
            a = int(min(255, lum * 255.0))
            # Slightly neutral-white so per-renderer tint & additive emission pop vividly
            px[x, y] = (v, v, v, a)

    dst = os.path.join(SPRITES_DIR, "vfx_led_strip.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def generate_mock_ad_banner(filename: str, w_out: int, h_out: int, accent_a, accent_b, accent_mid) -> str:
    SS = 2
    w, h = w_out * SS, h_out * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = (10, 12, 26, 255)
    bg = (14, 18, 42, 245)
    grid = (36, 48, 92, 165)

    d.rounded_rectangle([8, 8, w - 8, h - 8], radius=24, fill=bg, outline=ink, width=10)
    d.rounded_rectangle([18, 18, w - 18, h - 18], radius=18, outline=accent_a, width=6)
    d.line([(40, h - 18), (w - 40, h - 18)], fill=accent_b, width=6)

    for k in range(1, 4):
        yy = int(h * k / 4)
        d.line([(130, yy), (w - 130, yy)], fill=grid, width=2)

    for i in range(2):
        off = i * 32
        col = accent_mid if i == 1 else accent_a
        d.polygon([(48 + off, h - 26), (68 + off, h - 26), (94 + off, 26), (74 + off, 26)], fill=col)
        col_r = accent_mid if i == 1 else accent_b
        d.polygon([(w - 68 - off, h - 26), (w - 48 - off, h - 26), (w - 74 - off, 26), (w - 94 - off, 26)], fill=col_r)

    out = im.resize((w_out, h_out), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, filename)
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_ui_neon_rim() -> str:
    """256x256 RGBA pure-white 9-slice neon tube border (transparent center) for UINeonButtonStyle."""
    w, h = 256, 256
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()

    # Rounded-rect SDF perimeter centered around inset=24, corner_r=28
    inset = 24.0
    r = 28.0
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
            sdf = outside + inside - r  # 0 right on the tube centerline
            dist = abs(sdf)

            # Crisp 6px hot core + smooth 16px neon glow halo
            if dist <= 3.5:
                a = 1.0
            elif dist <= 22.0:
                t = (dist - 3.5) / 18.5
                a = math.pow(max(0.0, 1.0 - t), 1.95) * 0.92
            else:
                continue

            px[x, y] = (255, 255, 255, int(min(255, a * 255.0)))

    dst = os.path.join(SPRITES_DIR, "ui_neon_rim.png")
    im.save(dst, "PNG", optimize=True)
    return dst


def main():
    os.makedirs(SPRITES_DIR, exist_ok=True)
    paths = [
        generate_normal_map("vendingmachine_neon.png", "vendingmachine_neon_n.png", strength=3.8, use_alpha_dome=False, blur_radius=0.8),
        generate_normal_map("menu_alley_bg.png", "menu_alley_bg_n.png", strength=3.2, use_alpha_dome=False, blur_radius=1.0),
        generate_normal_map("robot_arm_left.png", "robot_arm_left_n.png", strength=3.5, use_alpha_dome=True, blur_radius=0.9),
        generate_normal_map("robot_arm_right.png", "robot_arm_right_n.png", strength=3.5, use_alpha_dome=True, blur_radius=0.9),
        generate_normal_map("menu_robot_idle.png", "menu_robot_idle_n.png", strength=3.0, use_alpha_dome=True, blur_radius=1.0),
        generate_thruster_plume(),
        generate_thruster_ring(),
        generate_thick_led_strip(),
        generate_ui_neon_rim(),
        generate_mock_ad_banner("ad_banner_top.png", 1080, 110, (30, 200, 255, 235), (255, 45, 149, 235), (255, 184, 46, 235)),
        generate_mock_ad_banner("ad_banner_bottom.png", 1080, 110, (40, 229, 192, 235), (255, 184, 46, 235), (255, 107, 53, 235)),
    ]
    print(f"[V9-ASSETS] Generated {len(paths)} asset(s):")
    for p in paths:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
