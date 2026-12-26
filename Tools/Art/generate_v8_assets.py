"""V8 targeted 2D cel-shaded assets matching Snackinator's unified 80s arcade art style:
- powerup_return_catch.png (512x512 RGBA): emerald-mint & gold circular power-up icon
  showing bold up-and-down double arrows over a glowing tray ("catch on return trip!").
- ad_banner_top.png (1080x136 RGBA) & ad_banner_bottom.png (1080x104 RGBA):
  sleek, compact retro 80s mock-ad placeholder frames for free margins above/below the machine.

Run from repo root:
    python3 Tools/Art/generate_v8_assets.py
"""

import os
from PIL import Image, ImageDraw

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SPRITES_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")


def generate_return_catch_icon() -> str:
    S = 512
    SS = 2
    w = S * SS
    im = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = (20, 24, 45, 255)
    mint = (46, 232, 194, 255)
    mint_sh = (22, 152, 134, 255)
    bg = (16, 48, 56, 255)
    bg_hi = (26, 72, 82, 255)
    gold = (255, 196, 56, 255)
    gold_hi = (255, 230, 138, 255)
    white = (244, 255, 252, 255)

    cx, cy = w // 2, w // 2
    # Outer dark cel outline + vibrant mint bezel ring + deep teal badge interior
    d.ellipse([54, 54, w - 54, w - 54], fill=ink)
    d.ellipse([80, 80, w - 80, w - 80], fill=mint)
    d.ellipse([130, 130, w - 130, w - 130], fill=mint_sh)
    d.ellipse([150, 150, w - 150, w - 150], fill=ink)
    d.ellipse([172, 172, w - 172, w - 172], fill=bg)
    # Glossy crescent highlight
    d.chord([196, 188, w - 196, 470], start=195, end=345, fill=bg_hi)

    # Crisp mini catcher tray bar in lower-center
    d.rounded_rectangle([cx - 175, cy + 120, cx + 175, cy + 196], radius=26, fill=white, outline=ink, width=18)
    d.rounded_rectangle([cx - 140, cy + 148, cx + 140, cy + 172], radius=12, fill=mint)

    # Left UP arrow (gold)
    up_x = cx - 98
    up_pts = [
        (up_x, cy - 205),
        (up_x + 96, cy - 82),
        (up_x + 42, cy - 82),
        (up_x + 42, cy + 72),
        (up_x - 42, cy + 72),
        (up_x - 42, cy - 82),
        (up_x - 96, cy - 82),
    ]
    d.polygon(up_pts, fill=gold, outline=ink, width=18)
    d.rectangle([up_x - 18, cy - 72, up_x - 4, cy + 44], fill=gold_hi)

    # Right DOWN arrow (bright mint-cyan) — unmistakably means BOTH directions!
    dn_x = cx + 98
    dn_pts = [
        (dn_x, cy + 88),
        (dn_x + 96, cy - 34),
        (dn_x + 42, cy - 34),
        (dn_x + 42, cy - 188),
        (dn_x - 42, cy - 188),
        (dn_x - 42, cy - 34),
        (dn_x - 96, cy - 34),
    ]
    d.polygon(dn_pts, fill=mint, outline=ink, width=18)
    d.rectangle([dn_x - 18, cy - 160, dn_x - 4, cy - 42], fill=white)

    out = im.resize((S, S), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, "powerup_return_catch.png")
    out.save(dst, "PNG", optimize=True)
    return dst


def generate_mock_ad_banner(filename: str, w_out: int, h_out: int, accent_a, accent_b, accent_mid) -> str:
    SS = 2
    w, h = w_out * SS, h_out * SS
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = (10, 12, 26, 255)
    bg = (14, 18, 42, 240)
    grid = (36, 48, 92, 160)

    d.rounded_rectangle([8, 8, w - 8, h - 8], radius=24, fill=bg, outline=ink, width=10)
    d.rounded_rectangle([18, 18, w - 18, h - 18], radius=18, outline=accent_a, width=6)
    d.line([(40, h - 18), (w - 40, h - 18)], fill=accent_b, width=6)

    # Subtle scanlines
    for k in range(1, 4):
        yy = int(h * k / 4)
        d.line([(130, yy), (w - 130, yy)], fill=grid, width=2)

    # Crisp diagonal retro stripes on both corners
    for i in range(2):
        off = i * 32
        col = accent_mid if i == 1 else accent_a
        d.polygon([(48 + off, h - 28), (68 + off, h - 28), (94 + off, 28), (74 + off, 28)], fill=col)
        col_r = accent_mid if i == 1 else accent_b
        d.polygon([(w - 68 - off, h - 28), (w - 48 - off, h - 28), (w - 74 - off, 28), (w - 94 - off, 28)], fill=col_r)

    out = im.resize((w_out, h_out), Image.Resampling.LANCZOS)
    dst = os.path.join(SPRITES_DIR, filename)
    out.save(dst, "PNG", optimize=True)
    return dst


def main():
    os.makedirs(SPRITES_DIR, exist_ok=True)
    paths = [
        generate_return_catch_icon(),
        generate_mock_ad_banner("ad_banner_top.png", 1080, 136, (30, 200, 255, 220), (255, 45, 149, 220), (255, 184, 46, 220)),
        generate_mock_ad_banner("ad_banner_bottom.png", 1080, 104, (40, 229, 192, 220), (255, 184, 46, 220), (255, 107, 53, 220)),
    ]
    print(f"[V8-ASSETS] Generated {len(paths)} asset(s):")
    for p in paths:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
