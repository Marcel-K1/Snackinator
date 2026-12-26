"""V10 targeted 2D assets (Python + Pillow only, NO numpy):
1. Patch any transparent/semi-transparent holes inside the visor interior of
   menu_robot_idle/blink/happy/miss.png with solid opaque navy (26,32,52,255).
2. Regenerate clean, friendly menu_robot_lookup.png (solid opaque visor, zero
   diagonal glare crossing eyes, golden upward-looking eyes w/ crisp highlights).
3. Generate menu_robot_visor_smooth_n.png: tangent-space normal map from
   menu_robot_idle.png with the inner visor replaced by a smooth convex glass
   dome (NO baked eye craters — eliminates ghost-eye bleed across all 5 poses!).
4. Regenerate ad_banner_top.png and ad_banner_bottom.png at identical thicker
   1080x144 RGBA dimensions.

Run from repo root:
    python3 Tools/Art/generate_v10_assets.py
"""

import math
import os
from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SPRITES_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")

# Visor interior normalized bounding box for 512x512 menu_robot_*.png
VISOR_X0, VISOR_Y0 = 0.305, 0.255
VISOR_X1, VISOR_Y1 = 0.695, 0.515
VISOR_CORNER = 0.068
VISOR_NAVY = (28, 34, 54, 255)


def visor_mask(w: int, h: int, pad: int = 0) -> Image.Image:
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    x0 = int(w * VISOR_X0) + pad
    y0 = int(h * VISOR_Y0) + pad
    x1 = int(w * VISOR_X1) - pad
    y1 = int(h * VISOR_Y1) - pad
    r = max(4, int(w * VISOR_CORNER) - pad)
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=255)
    return mask


def patch_visor_holes(filename: str) -> str:
    path = os.path.join(SPRITES_DIR, filename)
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    px = im.load()
    mask = visor_mask(w, h, pad=6)
    mpx = mask.load()

    patched = 0
    for y in range(h):
        for x in range(w):
            if mpx[x, y] > 128 and px[x, y][3] < 252:
                r, g, b, a = px[x, y]
                if a < 180:
                    px[x, y] = VISOR_NAVY
                else:
                    # Composite cleanly over opaque visor navy to eliminate semi-transparent holes
                    af = a / 255.0
                    nr = int(r * af + VISOR_NAVY[0] * (1.0 - af))
                    ng = int(g * af + VISOR_NAVY[1] * (1.0 - af))
                    nb = int(b * af + VISOR_NAVY[2] * (1.0 - af))
                    px[x, y] = (nr, ng, nb, 255)
                patched += 1

    im.save(path, "PNG", optimize=True)
    print(f"  patched {filename}: {patched} visor pixel(s)")
    return path


def generate_clean_lookup() -> str:
    SS = 2
    src = Image.open(os.path.join(SPRITES_DIR, "menu_robot_idle.png")).convert("RGBA")
    w, h = src.size
    # Work at 2x inside the visor for ultra-crisp anti-aliased eyes & smile
    im = src.resize((w * SS, h * SS), Image.Resampling.LANCZOS)
    W, H = im.size
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)

    # 1. Paint solid opaque dark-navy visor directly onto base image first
    #    so semi-transparent halos on `overlay` NEVER expose old eyes beneath!
    base_d = ImageDraw.Draw(im)
    x0, y0 = int(W * 0.308), int(H * 0.258)
    x1, y1 = int(W * 0.692), int(H * 0.512)
    r = int(W * 0.068)
    base_d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=(24, 30, 50, 255))
    base_d.rounded_rectangle([x0 + 18, y0 + 18, x1 - 18, y1 - 18], radius=r - 12, outline=(46, 58, 92, 255), width=6)
    base_d.rounded_rectangle([x0 + 44, y1 - 56, x1 - 44, y1 - 24], radius=14, fill=(34, 43, 68, 255))

    # 2. Composite crisp upward-looking glowing golden eyes & smile on top using separate halo/eye passes
    halo_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo_layer)
    eye_cy = int(H * 0.326)
    eye_dx = int(W * 0.088)
    eye_rx = int(W * 0.044)
    eye_ry = int(H * 0.048)

    for sign in (-1, 1):
        ex = W // 2 + sign * eye_dx
        hd.ellipse([ex - eye_rx - 22, eye_cy - eye_ry - 22, ex + eye_rx + 22, eye_cy + eye_ry + 22], fill=(255, 196, 62, 58))
    im = Image.alpha_composite(im, halo_layer)

    halo2 = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hd2 = ImageDraw.Draw(halo2)
    for sign in (-1, 1):
        ex = W // 2 + sign * eye_dx
        hd2.ellipse([ex - eye_rx - 10, eye_cy - eye_ry - 10, ex + eye_rx + 10, eye_cy + eye_ry + 10], fill=(255, 208, 84, 110))
    im = Image.alpha_composite(im, halo2)

    for sign in (-1, 1):
        ex = W // 2 + sign * eye_dx
        od.ellipse([ex - eye_rx, eye_cy - eye_ry, ex + eye_rx, eye_cy + eye_ry], fill=(255, 204, 72, 255))
        od.ellipse([ex - int(eye_rx * 0.78), eye_cy - int(eye_ry * 0.86), ex + int(eye_rx * 0.78), eye_cy + int(eye_ry * 0.56)], fill=(255, 236, 138, 255))
        od.ellipse([ex - int(eye_rx * 0.42), eye_cy - int(eye_ry * 0.66), ex + int(eye_rx * 0.08), eye_cy - int(eye_ry * 0.22)], fill=(255, 255, 255, 255))
        od.ellipse([ex + int(eye_rx * 0.16), eye_cy - int(eye_ry * 0.30), ex + int(eye_rx * 0.42), eye_cy - int(eye_ry * 0.06)], fill=(255, 255, 255, 235))

    sm_w = int(W * 0.056)
    sm_cy = int(H * 0.402)
    od.arc([W // 2 - sm_w, sm_cy - 28, W // 2 + sm_w, sm_cy + 28], start=18, end=162, fill=(255, 210, 92, 255), width=14)
    for sign in (-1, 1):
        bx = W // 2 + sign * int(W * 0.132)
        by = int(H * 0.404)
        od.ellipse([bx - 22, by - 11, bx + 22, by + 11], fill=(255, 118, 152, 95))

    im = Image.alpha_composite(im, overlay)
    out = im.resize((w, h), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, "menu_robot_lookup.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_smooth_visor_normal() -> str:
    src = Image.open(os.path.join(SPRITES_DIR, "menu_robot_idle.png")).convert("RGBA")
    w, h = src.size
    gray = src.convert("L").filter(ImageFilter.GaussianBlur(radius=1.0))
    alpha_blur = src.split()[3].filter(ImageFilter.GaussianBlur(radius=max(3.0, w * 0.025)))

    gpx = gray.load()
    apx = src.load()
    abpx = alpha_blur.load()
    vmask = visor_mask(w, h, pad=4).filter(ImageFilter.GaussianBlur(radius=5.0))
    vpx = vmask.load()

    out = Image.new("RGB", (w, h), (128, 128, 255))
    opx = out.load()

    inv255 = 1.0 / 255.0
    vcx, vcy = w * 0.5, h * 0.385
    vrx, vry = w * 0.22, h * 0.16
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

            tl, tc, tr = gpx[xm, ym] * inv255, gpx[x, ym] * inv255, gpx[xp, ym] * inv255
            ml, mr = gpx[xm, y] * inv255, gpx[xp, y] * inv255
            bl, bc, br = gpx[xm, yp] * inv255, gpx[x, yp] * inv255, gpx[xp, yp] * inv255
            dx = (tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl)
            dy = (bl + 2.0 * bc + br) - (tl + 2.0 * tc + tr)

            atl, atc, atr = abpx[xm, ym] * inv255, abpx[x, ym] * inv255, abpx[xp, ym] * inv255
            aml, amr = abpx[xm, y] * inv255, abpx[xp, y] * inv255
            abl, abc, abr = abpx[xm, yp] * inv255, abpx[x, yp] * inv255, abpx[xp, yp] * inv255
            adx = (atr + 2.0 * amr + abr) - (atl + 2.0 * aml + abl)
            ady = (abl + 2.0 * abc + abr) - (atl + 2.0 * atc + atr)

            dx = dx * (1.0 - dome_weight) + adx * 3.8 * dome_weight
            dy = dy * (1.0 - dome_weight) + ady * 3.8 * dome_weight

            nx = -dx * strength
            ny = dy * strength
            nz = 1.0
            inv_len = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            nx, ny, nz = nx * inv_len, ny * inv_len, nz * inv_len

            # Blend smoothly to a gentle eye-free convex glass dome inside the visor!
            vm = vpx[x, y] * inv255
            if vm > 0.0:
                gx = (x - vcx) / max(1.0, vrx) * 0.22
                gy = -(y - vcy) / max(1.0, vry) * 0.22
                gz = 1.0
                gl = 1.0 / math.sqrt(gx * gx + gy * gy + gz * gz)
                nx = nx * (1.0 - vm) + (gx * gl) * vm
                ny = ny * (1.0 - vm) + (gy * gl) * vm
                nz = nz * (1.0 - vm) + (gz * gl) * vm
                il = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
                nx, ny, nz = nx * il, ny * il, nz * il

            opx[x, y] = (
                int(max(0, min(255, (nx * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (ny * 0.5 + 0.5) * 255.0))),
                int(max(0, min(255, (nz * 0.5 + 0.5) * 255.0))),
            )

    dst = os.path.join(SPRITES_DIR, "menu_robot_visor_smooth_n.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_mock_ad_banner(filename: str, w_out: int, h_out: int, accent_a, accent_b, accent_mid) -> str:
    SS = 2
    w, h = w_out * SS, h_out * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = (10, 12, 26, 255)
    bg = (14, 18, 42, 248)
    grid = (36, 48, 92, 165)

    d.rounded_rectangle([8, 8, w - 8, h - 8], radius=28, fill=bg, outline=ink, width=12)
    d.rounded_rectangle([20, 20, w - 20, h - 20], radius=20, outline=accent_a, width=7)
    d.line([(44, h - 20), (w - 44, h - 20)], fill=accent_b, width=7)

    for k in range(1, 5):
        yy = int(h * k / 5)
        d.line([(140, yy), (w - 140, yy)], fill=grid, width=2)

    for i in range(2):
        off = i * 36
        col = accent_mid if i == 1 else accent_a
        d.polygon([(50 + off, h - 28), (74 + off, h - 28), (106 + off, 28), (82 + off, 28)], fill=col)
        col_r = accent_mid if i == 1 else accent_b
        d.polygon([(w - 74 - off, h - 28), (w - 50 - off, h - 28), (w - 82 - off, 28), (w - 106 - off, 28)], fill=col_r)

    out = im.resize((w_out, h_out), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, filename)
    out.save(dst, "PNG", optimize=True)
    return dst


def main():
    os.makedirs(SPRITES_DIR, exist_ok=True)
    for fn in ("menu_robot_idle.png", "menu_robot_blink.png", "menu_robot_happy.png", "menu_robot_miss.png"):
        patch_visor_holes(fn)
    paths = [
        generate_clean_lookup(),
        generate_smooth_visor_normal(),
        generate_mock_ad_banner("ad_banner_top.png", 1080, 144, (30, 200, 255, 240), (255, 45, 149, 240), (255, 184, 46, 240)),
        generate_mock_ad_banner("ad_banner_bottom.png", 1080, 144, (40, 229, 192, 240), (255, 184, 46, 240), (255, 107, 53, 240)),
    ]
    print(f"[V10-ASSETS] Generated {len(paths)} asset(s):")
    for p in paths:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
