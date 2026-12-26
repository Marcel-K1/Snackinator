"""Blender 5.3.1 generator for Vending Machine cabinet (calibrated 1080x1920), VFX overlays & Mock Ad Banners."""

import math
import bpy
import numpy as np
from mathutils import Euler, Vector

from common import (
    add_area_light,
    add_box,
    add_cylinder,
    add_ortho_camera,
    add_plane,
    add_point_light,
    add_torus,
    assign_mat,
    configure_cycles_cpu,
    make_emission_mat,
    make_mat,
    render_to,
    reset_scene,
    save_rgba_image,
    smooth_shade,
)

# Exact Unity world mapping for Game.unity Background sprite at (0,0,0), scale (2.2657406, 1.9729166), PPU=100:
# Half width  = 5.4 * 2.2657406 = 12.235
# Half height = 9.6 * 1.9729166 = 18.940
CAB_W = 24.47
CAB_H = 37.88

# Exact calibrated shelf columns & resting heights in Unity world coordinates!
COL_XS = [-7.85, -1.70, 4.45]
SHELF_REST_YS = [13.55, 8.55, 3.45, -1.60, -6.70]
SHELF_LIP_OFFSET = -1.52  # Shelf top surface rests right beneath snack center
BAY_WIDTH = 6.15
BAY_HEIGHT = 4.92
BAY_DEPTH = 4.8


def _make_helical_coil(name: str, cx: float, cy_front: float, cz_lip: float, mat):
    """Create a 3D metallic vending spiral coil receding backward into the compartment."""
    curve_data = bpy.data.curves.new(name + "_Curve", type="CURVE")
    curve_data.dimensions = "3D"
    curve_data.bevel_depth = 0.085
    curve_data.bevel_resolution = 4

    polyline = curve_data.splines.new("POLY")
    pts = 44
    polyline.points.add(pts - 1)
    turns = 4.5
    radius = 0.62
    for i in range(pts):
        t = i / (pts - 1)
        ang = t * turns * math.tau
        px = cx + math.cos(ang) * radius * (1.0 - t * 0.25)
        py = cy_front + t * (BAY_DEPTH - 0.5)
        pz = cz_lip + 0.68 + math.sin(ang) * radius * 0.72 + t * 0.55
        polyline.points[i].co = (px, py, pz, 1.0)

    obj = bpy.data.objects.new(name, curve_data)
    bpy.context.scene.collection.objects.link(obj)
    assign_mat(obj, mat)
    return obj


def render_vending_machine():
    scene = reset_scene()
    configure_cycles_cpu(scene, 1080, 1920, samples=22, transparent=False, world_hex="#050714", world_strength=0.10)
    # Camera placed looking along +Y, X right, Z up -> maps EXACTLY to Unity (worldX, worldY)!
    add_ortho_camera(scene, ortho_scale=CAB_H, location=(0.0, -25.0, 0.0), target=(0.0, 0.0, 0.0), sensor_fit="VERTICAL")

    m_chassis = make_mat("ChassisDark", "#12152A", metallic=0.65, roughness=0.38, coat=0.25)
    m_bezel = make_mat("BezelDark", "#1B2040", metallic=0.72, roughness=0.28, coat=0.45)
    m_interior_back = make_mat("InteriorBack", "#090C1C", metallic=0.25, roughness=0.58)
    m_interior_wall = make_mat("InteriorWall", "#171C38", metallic=0.40, roughness=0.44)
    m_shelf_top = make_mat("ShelfTop", "#2A325C", metallic=0.78, roughness=0.26)
    m_shelf_lip = make_mat("ShelfLip", "#1E2546", metallic=0.80, roughness=0.24)
    m_rail = make_mat("MetalRail", "#89A4D6", metallic=0.92, roughness=0.20)
    m_coil = make_mat("MetalCoil", "#AABBE0", metallic=0.90, roughness=0.22)
    m_panel = make_mat("ControlPanel", "#151932", metallic=0.60, roughness=0.32)
    m_keypad_btn = make_mat("KeypadBtn", "#2C3564", metallic=0.45, roughness=0.30)
    m_slot = make_mat("RecessBlack", "#04050C", metallic=0.15, roughness=0.7)

    m_pink = make_emission_mat("NeonPink", "#FF2D95", strength=1.55)
    m_cyan = make_emission_mat("NeonCyan", "#1EC8FF", strength=1.55)
    m_violet = make_emission_mat("NeonViolet", "#9D4EDD", strength=1.35)
    m_gold = make_emission_mat("NeonGold", "#FFB82E", strength=1.15)
    m_mint = make_emission_mat("NeonMint", "#28E5C0", strength=1.15)

    # 1. Outer cabinet body & recessed glass window frame
    # Left window covers X [-11.1, +7.65], Right control panel X [+7.95, +11.65]
    # Back plane behind everything
    add_box("CabBack", (CAB_W, 1.0, CAB_H), (0, BAY_DEPTH + 0.5, 0), mat=m_interior_back)

    # Outer frame strips around the glass display window
    win_l, win_r = -10.95, 7.55
    win_t, win_b = 14.85, -12.65
    # Top canopy header (HUD bezel sits here: Z ~ +15.1 to +18.4)
    add_box("HeaderOuter", (CAB_W, 1.4, CAB_H * 0.5 - win_t), (0, 0.2, (CAB_H * 0.5 + win_t) * 0.5), mat=m_chassis, bevel=0.14)
    add_box("HudRecess", (22.6, 0.5, 2.85), (0, -0.35, 16.72), mat=m_slot, bevel=0.10)
    add_box("HudLineTop", (22.3, 0.14, 0.14), (0, -0.56, 18.08), mat=m_cyan)
    add_box("HudLineBot", (22.3, 0.14, 0.14), (0, -0.56, 15.36), mat=m_pink)

    # Left exterior pillar
    add_box("LeftPillar", (CAB_W * 0.5 + win_l, 1.4, CAB_H), (-CAB_W * 0.5 + (CAB_W * 0.5 + win_l) * 0.5, 0.15, 0), mat=m_chassis, bevel=0.10)
    # Right control panel pillar
    rp_w = CAB_W * 0.5 - win_r
    rp_cx = win_r + rp_w * 0.5
    add_box("RightPanel", (rp_w, 1.4, CAB_H), (rp_cx, 0.15, 0), mat=m_panel, bevel=0.10)
    # Bottom skirt & dispenser chute
    bot_h = win_b - (-CAB_H * 0.5)
    add_box("BottomSkirt", (CAB_W, 1.4, bot_h), (0, 0.15, -CAB_H * 0.5 + bot_h * 0.5), mat=m_chassis, bevel=0.12)
    add_box("ChuteRecess", (17.8, 0.8, 3.85), (-1.75, -0.25, -15.65), mat=m_slot, bevel=0.12)
    add_box("ChuteGlowTop", (17.2, 0.14, 0.14), (-1.75, -0.60, -14.10), mat=m_pink)
    add_box("ChuteTrim", (18.2, 0.16, 0.12), (-1.75, -0.60, -17.55), mat=m_violet)

    # Thin outer neon pinstripe
    add_box("TrimTop", (CAB_W - 0.5, 0.12, 0.13), (0, -0.62, CAB_H * 0.5 - 0.30), mat=m_violet)
    add_box("TrimBot", (CAB_W - 0.5, 0.12, 0.13), (0, -0.62, -CAB_H * 0.5 + 0.30), mat=m_violet)
    add_box("TrimL", (0.13, 0.12, CAB_H - 0.6), (-CAB_W * 0.5 + 0.30, -0.62, 0), mat=m_violet)
    add_box("TrimR", (0.13, 0.12, CAB_H - 0.6), (CAB_W * 0.5 - 0.30, -0.62, 0), mat=m_violet)

    # Inner display neon surround
    win_cx = (win_l + win_r) * 0.5
    win_cz = (win_t + win_b) * 0.5
    add_box("WinRimT", (win_r - win_l + 0.25, 0.14, 0.16), (win_cx, -0.58, win_t), mat=m_cyan)
    add_box("WinRimB", (win_r - win_l + 0.25, 0.14, 0.16), (win_cx, -0.58, win_b), mat=m_pink)
    add_box("WinRimL", (0.16, 0.14, win_t - win_b), (win_l, -0.58, win_cz), mat=m_cyan)
    add_box("WinRimR", (0.16, 0.14, win_t - win_b), (win_r, -0.58, win_cz), mat=m_pink)

    # 2. 5 Recessed 3D Perspective Shelves + 3 Columns with Conveyor Rails & Helical Coils!
    accent_mats = [m_cyan, m_pink, m_cyan]
    for s_idx, rest_y in enumerate(SHELF_REST_YS):
        lip_z = rest_y + SHELF_LIP_OFFSET
        # Deep shelf deck receding slightly upward into perspective back
        add_box(
            f"ShelfDeck_{s_idx}",
            (win_r - win_l - 0.15, BAY_DEPTH, 0.30),
            (win_cx, BAY_DEPTH * 0.5, lip_z + 0.36),
            rotation_deg=(11.0, 0, 0),
            mat=m_shelf_top,
        )
        # Front metallic lip right at calibrated shelf bottom
        add_box(
            f"ShelfLip_{s_idx}",
            (win_r - win_l - 0.1, 0.45, 0.42),
            (win_cx, 0.0, lip_z),
            mat=m_shelf_lip,
            bevel=0.05,
        )
        # Column dividers + perspective side walls + twin metallic rails + helical coil
        for c_idx, cx in enumerate(COL_XS):
            # Side walls (recede toward vanishing X = -1.70!)
            vanish_shift = (-1.70 - cx) * 0.055
            for sdir in (-1, 1):
                wx = cx + sdir * (BAY_WIDTH * 0.49)
                add_box(
                    f"BayWall_{s_idx}_{c_idx}_{sdir}",
                    (0.18, BAY_DEPTH, 2.35),
                    (wx + vanish_shift * 0.5, BAY_DEPTH * 0.52, lip_z + 1.55),
                    rotation_deg=(0, 0, -vanish_shift * 4.0),
                    mat=m_interior_wall,
                )
            # Twin metallic guide rails angling smoothly into the back
            for rdir in (-1, 1):
                rx_f = cx + rdir * 1.48
                rx_b = cx + rdir * 1.24 + vanish_shift * 1.4
                dx = rx_b - rx_f
                yaw = math.degrees(math.atan2(-dx, BAY_DEPTH))
                add_box(
                    f"Rail_{s_idx}_{c_idx}_{rdir}",
                    (0.14, BAY_DEPTH - 0.35, 0.12),
                    ((rx_f + rx_b) * 0.5, BAY_DEPTH * 0.48, lip_z + 0.56),
                    rotation_deg=(11.0, 0, yaw),
                    mat=m_rail,
                )
                # Subtle neon rail highlight
                add_box(
                    f"RailGlow_{s_idx}_{c_idx}_{rdir}",
                    (0.06, BAY_DEPTH - 0.5, 0.05),
                    ((rx_f + rx_b) * 0.5, BAY_DEPTH * 0.48, lip_z + 0.64),
                    rotation_deg=(11.0, 0, yaw),
                    mat=accent_mats[c_idx],
                )
            # Helical dispenser spiral coil in each bay
            _make_helical_coil(f"Coil_{s_idx}_{c_idx}", cx, 0.55, lip_z + 0.06, m_coil)
            # Small front price-tag LED slot
            add_box(f"TagPlate_{s_idx}_{c_idx}", (1.55, 0.16, 0.24), (cx, -0.25, lip_z - 0.02), mat=m_bezel, bevel=0.03)
            add_box(f"TagGlow_{s_idx}_{c_idx}", (1.18, 0.12, 0.09), (cx, -0.34, lip_z - 0.02), mat=accent_mats[c_idx])

    # 3. Right Control Panel details (calibrated pixel zones!)
    # Top 3 status LEDs (Z ~ 15.0, 14.2, 13.4)
    for i, (lz, lm) in enumerate([(14.2, m_pink), (13.3, m_gold), (12.4, m_mint)]):
        add_cylinder(f"StatusLed_{i}", 0.34, 0.20, 24, (rp_cx, -0.58, lz), (90, 0, 0), mat=m_bezel)
        add_cylinder(f"StatusCore_{i}", 0.22, 0.24, 24, (rp_cx, -0.62, lz), (90, 0, 0), mat=lm)

    # Mini LED readout window (Z ~ 6.1 to 8.6)
    add_box("MiniDispFrame", (2.65, 0.3, 2.35), (rp_cx, -0.50, 7.35), mat=m_cyan, bevel=0.06)
    add_box("MiniDispBg", (2.38, 0.35, 2.08), (rp_cx, -0.54, 7.35), mat=m_slot, bevel=0.04)

    # 3x4 tactile keypad buttons (Z ~ 2.0 to 5.4)
    for r in range(4):
        for c in range(3):
            kx = rp_cx + (c - 1) * 0.78
            kz = 4.95 - r * 0.78
            add_box(f"Key_{r}_{c}", (0.58, 0.26, 0.56), (kx, -0.56, kz), mat=m_keypad_btn, bevel=0.05)

    # Coin slot (Z ~ -0.6 to +1.0)
    add_box("CoinBezel", (1.28, 0.32, 2.05), (rp_cx, -0.50, 0.05), mat=m_pink, bevel=0.06)
    add_box("CoinInner", (0.98, 0.38, 1.72), (rp_cx, -0.54, 0.05), mat=m_slot, bevel=0.03)
    add_box("CoinSlit", (0.20, 0.42, 0.96), (rp_cx, -0.58, 0.05), mat=m_gold)

    # Coin return flap (Z ~ -6.2)
    add_box("ReturnBezel", (2.15, 0.3, 2.0), (rp_cx, -0.50, -6.2), mat=m_violet, bevel=0.08)
    add_box("ReturnSlot", (1.82, 0.36, 1.66), (rp_cx, -0.55, -6.2), mat=m_slot, bevel=0.05)

    # Lower louver vents
    for i in range(6):
        add_box(f"Vent_{i}", (2.6, 0.2, 0.18), (rp_cx, -0.56, -14.3 - i * 0.52), mat=m_slot)

    # 4. Crisp Moody 3D Cabinet Lighting (dark exterior so runtime LEDs shine!)
    add_area_light("CabTopKey", 650, 14.0, (-1.8, -6.5, 16.5), (-1.8, 2.0, 2.0), "#B7D6FF")
    add_area_light("CabSideCyan", 420, 8.0, (-11.5, -5.0, 4.0), (0.0, 3.0, 2.0), "#1EC8FF")
    add_area_light("CabSidePink", 420, 8.0, (9.5, -5.0, 2.0), (-2.0, 3.0, 1.0), "#FF2D95")
    for s_idx, rest_y in enumerate(SHELF_REST_YS):
        col = "#1EC8FF" if s_idx % 2 == 0 else "#FF2D95"
        add_point_light(f"BayGlow_{s_idx}", 135, (-1.7, 0.9, rest_y + 0.8), col, radius=1.2)

    return render_to(scene, "vendingmachine_neon.png")


def render_vfx_led_strip():
    """Smooth neon LED bar texture rendered via Blender numpy pixel pipeline."""
    w, h = 256, 256
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    ny = (y / (h - 1) - 0.5) * 2.0  # -1..1
    nx = (x / (w - 1) - 0.5) * 2.0
    core = np.exp(-(ny * ny) * 26.0)
    halo = np.exp(-(ny * ny) * 4.2) * 0.72
    edge_x = np.clip(1.0 - np.maximum(0.0, (np.abs(nx) - 0.84) / 0.16), 0.0, 1.0)
    a = np.clip((core + halo) * edge_x, 0.0, 1.0)
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 0] = 1.0
    arr[:, :, 1] = 1.0
    arr[:, :, 2] = 1.0
    arr[:, :, 3] = a
    return save_rgba_image("VfxLedStrip", arr, "vfx_led_strip.png")


def render_vfx_item_glow():
    w, h = 256, 256
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    ny = (y / (h - 1) - 0.5) * 2.0
    nx = (x / (w - 1) - 0.5) * 2.0
    r2 = nx * nx + ny * ny
    a = np.clip(np.exp(-r2 * 4.8) * 0.95 * np.clip(1.0 - np.sqrt(r2), 0.0, 1.0) ** 0.45, 0.0, 1.0)
    arr = np.ones((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = a
    return save_rgba_image("VfxItemGlow", arr, "vfx_item_glow.png")


def _render_banner(filename: str, width: int, height: int, left_hex: str, right_hex: str, mid_hex: str):
    scene = reset_scene()
    configure_cycles_cpu(scene, width, height, samples=16, transparent=True)
    aspect = width / height
    add_ortho_camera(scene, ortho_scale=2.2, location=(0, -6, 0), target=(0, 0, 0), sensor_fit="VERTICAL")

    m_bg = make_mat("BannerBg", "#0B1028", metallic=0.55, roughness=0.28, coat=0.4)
    m_c1 = make_emission_mat("BLeft", left_hex, strength=1.9)
    m_c2 = make_emission_mat("BRight", right_hex, strength=1.9)
    m_c3 = make_emission_mat("BMid", mid_hex, strength=1.6)
    m_grid = make_emission_mat("BGrid", "#223468", strength=0.7)

    bw = 2.2 * aspect - 0.10
    bh = 2.02
    add_box("Panel", (bw, 0.18, bh), (0, 0.10, 0), mat=m_bg, bevel=0.08)
    # Neon top & bottom border strips
    add_box("StripTop", (bw - 0.06, 0.10, 0.11), (0, -0.02, bh * 0.5 - 0.06), mat=m_c1)
    add_box("StripBot", (bw - 0.06, 0.10, 0.11), (0, -0.02, -bh * 0.5 + 0.06), mat=m_c2)
    add_box("StripL", (0.14, 0.10, bh - 0.08), (-bw * 0.5 + 0.07, -0.02, 0), mat=m_c1)
    add_box("StripR", (0.14, 0.10, bh - 0.08), (bw * 0.5 - 0.07, -0.02, 0), mat=m_c2)
    # Diagonal retro speed stripes on both ends
    for i in range(3):
        off = i * 0.28
        add_box(f"DiagL{i}", (0.10, 0.08, bh * 0.86), (-bw * 0.5 + 0.52 + off, -0.02, 0), (0, -18, 0), mat=m_c3 if i == 1 else m_c1)
        add_box(f"DiagR{i}", (0.10, 0.08, bh * 0.86), (bw * 0.5 - 0.52 - off, -0.02, 0), (0, -18, 0), mat=m_c3 if i == 1 else m_c2)
    # Subtle horizontal scanlines
    for i in range(5):
        z = -0.68 + i * 0.34
        add_box(f"Scan{i}", (bw - 1.9, 0.04, 0.025), (0, -0.01, z), mat=m_grid)

    add_area_light("BKey", 60, 4.0, (0, -4, 2), (0, 0, 0), "#FFFFFF")
    return render_to(scene, filename)


def generate_all():
    return [
        render_vending_machine(),
        render_vfx_led_strip(),
        render_vfx_item_glow(),
        _render_banner("ad_banner_top.png", 1080, 210, "#1EC8FF", "#FF2D95", "#FFB82E"),
        _render_banner("ad_banner_bottom.png", 1080, 96, "#28E5C0", "#FFB82E", "#FF6B35"),
    ]


if __name__ == "__main__":
    generate_all()
