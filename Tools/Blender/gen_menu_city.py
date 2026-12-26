"""Blender 5.3.1 generator for Rich Colorful 3D 1980s City Alley MainMenu BG with Sideways Angled Vending Machine."""

import math
import random
import bpy
from mathutils import Euler

from common import (
    add_area_light,
    add_box,
    add_cylinder,
    add_persp_camera,
    add_plane,
    add_point_light,
    add_sphere,
    configure_cycles_cpu,
    make_emission_mat,
    make_mat,
    render_to,
    reset_scene,
)


def _add_sideways_vending_machine(location, yaw_deg: float = -56.0):
    """Build a clearly sideways / perspective-rotated 3D Snack Vending Machine on the left sidewalk."""
    root = bpy.data.objects.new("SideVendingMachine", None)
    bpy.context.scene.collection.objects.link(root)
    root.location = location
    root.rotation_euler = Euler((0, 0, math.radians(yaw_deg)), "XYZ")

    def p(o):
        o.parent = root
        return o

    m_body = make_mat("VMBody", "#182144", metallic=0.58, roughness=0.28, coat=0.45)
    m_side = make_mat("VMSide", "#222E5B", metallic=0.52, roughness=0.32)
    m_dark = make_mat("VMRecess", "#060814", metallic=0.2, roughness=0.6)
    m_cyan = make_emission_mat("VMCyan", "#1EC8FF", strength=2.6)
    m_pink = make_emission_mat("VMPink", "#FF2D95", strength=2.5)
    m_gold = make_emission_mat("VMGold", "#FFB82E", strength=2.4)
    m_mint = make_emission_mat("VMMint", "#28E5C0", strength=2.4)
    m_coral = make_emission_mat("VMCoral", "#FF6B35", strength=2.3)

    # Tall cabinet box (depth 1.35, width 1.95, height 4.15)
    p(add_box("Cabinet", (1.95, 1.35, 4.15), (0, 0, 2.08), mat=m_body, bevel=0.07))
    # Distinct colorful side panel graphic facing the camera!
    p(add_box("SideDecal1", (0.08, 0.96, 3.35), (0.98, 0, 2.15), mat=m_side, bevel=0.02))
    p(add_box("SideStripeCyan", (0.10, 0.14, 3.20), (1.00, -0.36, 2.15), mat=m_cyan))
    p(add_box("SideStripePink", (0.10, 0.14, 3.20), (1.00, 0.36, 2.15), mat=m_pink))
    p(add_box("SideLogo", (0.11, 0.56, 0.85), (1.01, 0.0, 2.85), (18, 0, 0), mat=m_gold, bevel=0.02))
    p(add_box("SideLogo2", (0.11, 0.42, 0.42), (1.01, 0.0, 1.55), mat=m_mint, bevel=0.02))

    # Front glass window (facing -Y before yaw -> turns toward alley center!)
    p(add_box("FrontBezel", (1.36, 0.18, 2.65), (-0.18, -0.66, 2.45), mat=m_dark, bevel=0.04))
    p(add_box("FrontTrimT", (1.42, 0.22, 0.08), (-0.18, -0.70, 3.76), mat=m_cyan))
    p(add_box("FrontTrimB", (1.42, 0.22, 0.08), (-0.18, -0.70, 1.14), mat=m_pink))
    p(add_box("FrontTrimL", (0.08, 0.22, 2.64), (-0.86, -0.70, 2.45), mat=m_cyan))
    p(add_box("FrontTrimR", (0.08, 0.22, 2.64), (0.50, -0.70, 2.45), mat=m_pink))

    # Glowing top marquee header
    p(add_box("TopSign", (1.76, 0.20, 0.42), (0, -0.68, 3.92), mat=m_gold, bevel=0.03))
    # 4 lit snack shelves with colorful snack silhouettes inside
    snack_mats = [m_cyan, m_pink, m_gold, m_mint, m_coral]
    for r in range(4):
        sz = 1.48 + r * 0.62
        p(add_box(f"VMShelf{r}", (1.24, 0.26, 0.05), (-0.18, -0.65, sz - 0.15), mat=m_cyan if r % 2 == 0 else m_mint))
        for c in range(4):
            sx = -0.62 + c * 0.29
            sm = snack_mats[(r * 3 + c) % len(snack_mats)]
            p(add_box(f"VMSnk_{r}_{c}", (0.18, 0.14, 0.28 + (c % 2) * 0.06), (sx, -0.68, sz + 0.02), mat=sm, bevel=0.02))

    # Front right mini keypad + dispenser chute
    p(add_box("VMKey", (0.28, 0.14, 0.62), (0.72, -0.69, 2.25), mat=m_cyan, bevel=0.02))
    p(add_box("VMChute", (1.26, 0.18, 0.56), (-0.18, -0.67, 0.56), mat=m_dark, bevel=0.04))
    p(add_box("VMChuteGlow", (1.16, 0.12, 0.06), (-0.18, -0.74, 0.80), mat=m_pink))

    # Local light spilling colorful glow onto the wet alley floor
    root.scale = (1.18, 1.18, 1.18)
    pl = add_point_light("VMSpill", 75, (location[0] + 1.4, location[1] - 1.5, 2.8), "#28E5C0", radius=1.0)
    pl2 = add_point_light("VMSpill2", 62, (location[0] + 0.2, location[1] - 1.4, 4.4), "#FFB82E", radius=0.9)


def generate_city(seed: int = 1986):
    rng = random.Random(seed)
    scene = reset_scene()
    configure_cycles_cpu(scene, 1080, 1920, samples=22, transparent=False, world_hex="#0C1432", world_strength=0.45)

    # Tall portrait street perspective camera looking down a vibrant 1980s neon city street
    add_persp_camera(scene, lens=28.0, location=(0.15, -13.2, 3.15), target=(0.0, 16.0, 5.4))

    # Rich wet asphalt street + sidewalks + curb stripes
    m_road = make_mat("WetRoad", "#10162E", metallic=0.35, roughness=0.14, coat=0.85)
    m_sidewalk = make_mat("Sidewalk", "#1E2542", metallic=0.15, roughness=0.42)
    m_lane = make_emission_mat("LaneGold", "#FFB82E", strength=1.2)
    m_curb_c = make_emission_mat("CurbCyan", "#1EC8FF", strength=0.65)
    m_curb_p = make_emission_mat("CurbPink", "#FF2D95", strength=0.65)

    add_plane("Road", 30.0, 90.0, (0, 26, 0), mat=m_road)
    add_box("WalkL", (6.5, 90.0, 0.30), (-7.2, 26, 0.15), mat=m_sidewalk)
    add_box("WalkR", (6.5, 90.0, 0.30), (7.2, 26, 0.15), mat=m_sidewalk)
    add_box("CurbGlowL", (0.12, 46.0, 0.08), (-3.95, 16, 0.30), mat=m_curb_c)
    add_box("CurbGlowR", (0.12, 46.0, 0.08), (3.95, 16, 0.30), mat=m_curb_p)
    for i in range(9):
        add_box(f"Dash{i}", (0.20, 2.2, 0.04), (0, -6 + i * 5.2, 0.02), mat=m_lane)

    # Multi-color 80s neon palette (Full spectrum! Not just purple/blue!)
    win_colors = ["#FFB82E", "#28E5C0", "#FF6B35", "#1EC8FF", "#FF2D95", "#9D4EDD", "#FFE066", "#5CFF9D"]
    win_mats = [make_emission_mat(f"Win_{i}", c, strength=1.75) for i, c in enumerate(win_colors)]
    bldg_colors = ["#1A2242", "#261E3F", "#1B2F44", "#2B2138", "#18283A", "#2C2645"]
    bldg_mats = [make_mat(f"Bldg_{i}", c, metallic=0.22, roughness=0.58) for i, c in enumerate(bldg_colors)]
    awning_a = [make_mat("AwnRed", "#FF4B5C", roughness=0.45), make_mat("AwnTeal", "#1EC8B0", roughness=0.45), make_mat("AwnAmber", "#FFB82E", roughness=0.45)]
    awning_w = make_mat("AwnCream", "#FFF2D8", roughness=0.42)

    # Build Left & Right dense layered multi-story street buildings!
    for side in (-1, 1):
        for i in range(6):
            by = -6.0 + i * 7.4
            bw = rng.uniform(5.2, 6.4)
            bd = rng.uniform(6.4, 7.2)
            bh = rng.uniform(14.5, 25.5)
            bx = side * (4.15 + bw * 0.5)
            bm = bldg_mats[(i + (0 if side < 0 else 3)) % len(bldg_mats)]
            add_box(f"Bldg_{side}_{i}", (bw, bd, bh), (bx, by, bh * 0.5), mat=bm, bevel=0.10)

            # Horizontal floor cornices
            for fl in range(2, int(bh // 3.4)):
                add_box(f"Ledge_{side}_{i}_{fl}", (bw + 0.25, bd + 0.20, 0.22), (bx, by, fl * 3.4), mat=make_mat(f"Ldg_{side}_{i}_{fl}", "#2E3A63", roughness=0.48))

            # Glowing multi-colored apartment/office windows on street-facing facade
            face_x = bx - side * (bw * 0.5 + 0.05)
            for row in range(1, min(6, int(bh // 3.4))):
                for col in range(3):
                    if rng.random() < 0.22:
                        continue
                    wy = by - bd * 0.30 + col * (bd * 0.30)
                    wz = row * 3.4 + 1.5
                    wm = win_mats[rng.randrange(len(win_mats))]
                    add_box(f"Win_{side}_{i}_{row}_{col}", (0.12, 1.15, 1.48), (face_x, wy, wz), mat=wm)

            # Ground-floor shopfront glow & colorful striped awning (skip nearest left slot so vending machine is clear!)
            if i <= 3 and not (side < 0 and i == 1):
                shop_m = win_mats[(i * 2 + (1 if side > 0 else 0)) % len(win_mats)]
                add_box(f"Shop_{side}_{i}", (0.16, 4.4, 2.55), (face_x, by, 1.75), mat=shop_m)
                for s in range(6):
                    ay = by - 2.25 + s * 0.90
                    am = awning_a[(i + (1 if side > 0 else 0)) % len(awning_a)] if s % 2 == 0 else awning_w
                    add_box(f"Awn_{side}_{i}_{s}", (1.35, 0.88, 0.14), (face_x - side * 0.65, ay, 3.22), (0, side * -24, 0), mat=am)

            # Vertical projecting colorful neon blade signs!
            if 0 <= i <= 4:
                sm = win_mats[(i * 3 + (2 if side > 0 else 0)) % len(win_mats)]
                sign_h = rng.uniform(3.4, 5.2)
                sign_z = rng.uniform(6.4, 11.2)
                add_box(f"SignFrame_{side}_{i}", (1.05, 0.24, sign_h), (face_x - side * 0.92, by - 0.8, sign_z), mat=make_mat(f"SF_{side}_{i}", "#11162C", metallic=0.6, roughness=0.3))
                add_box(f"SignFace_{side}_{i}", (0.82, 0.30, sign_h - 0.38), (face_x - side * 0.92, by - 0.8, sign_z), mat=sm)

            # Horizontal neon marquee trim along mid building
            trim_m = win_mats[(i + 4 + (1 if side > 0 else 0)) % len(win_mats)]
            add_box(f"NeonTrim_{side}_{i}", (0.16, bd - 0.4, 0.24), (face_x - side * 0.10, by, 4.45 + (i % 2) * 3.1), mat=trim_m)

    # Distant vibrant skyline towers filling the horizon (gives HUGE depth!)
    for i in range(11):
        tx = -16.0 + i * 3.2 + rng.uniform(-0.6, 0.6)
        ty = 46.0 + rng.uniform(-4.0, 14.0)
        tw = rng.uniform(2.6, 4.2)
        th = rng.uniform(16.0, 34.0)
        add_box(f"Tower_{i}", (tw, 4.0, th), (tx, ty, th * 0.5), mat=bldg_mats[i % len(bldg_mats)])
        # Tiny colorful glowing tower windows
        for r in range(3, int(th // 2.1)):
            for c in range(2):
                if rng.random() < 0.38:
                    continue
                add_box(f"TW_{i}_{r}_{c}", (0.55, 0.14, 0.58), (tx - tw * 0.24 + c * tw * 0.48, ty - 2.04, r * 2.1), mat=win_mats[rng.randrange(len(win_mats))])
        # Rooftop spire beacon
        if i % 2 == 0:
            add_cylinder(f"Spire_{i}", 0.08, 4.2, 10, (tx, ty, th + 2.1), mat=m_sidewalk)
            add_sphere(f"Beacon_{i}", 0.22, location=(tx, ty, th + 4.2), mat=win_mats[i % len(win_mats)])

    # Glowing retro sunset-horizon sky band right behind skyline towers
    add_plane("HorizonGlow1", 60.0, 9.0, (0, 68, 7.5), (90, 0, 0), mat=make_emission_mat("HorPink", "#FF4D8D", strength=0.85))
    add_plane("HorizonGlow2", 60.0, 6.5, (0, 67, 3.2), (90, 0, 0), mat=make_emission_mat("HorAmber", "#FF9A3C", strength=1.05))
    add_plane("HorizonGlow3", 60.0, 18.0, (0, 69, 21.0), (90, 0, 0), mat=make_emission_mat("HorNight", "#101E4D", strength=0.65))

    # Overhead festoon cables crossing the street for atmosphere
    m_wire = make_mat("Wire", "#0B0D18", roughness=0.7)
    for k, wy in enumerate([2.5, 11.5, 22.0]):
        add_box(f"Wire_{k}", (10.5, 0.06, 0.06), (0, wy, 9.6 + k * 0.8), (0, 6 if k % 2 == 0 else -5, 0), mat=m_wire)

    # THE ONE SIDEWAYS PERSPECTIVE VENDING MACHINE clearly angled diagonally toward the street & camera!
    _add_sideways_vending_machine(location=(-3.35, 1.8, 0.28), yaw_deg=48.0)

    # Balanced colorful street lighting for rich wet reflections & crisp depth separation
    add_area_light("SkyFill", 220, 18.0, (0, 14, 24), (0, 10, 0), "#5AA6FF")
    add_point_light("StreetWarm", 150, (3.2, -4.5, 5.2), "#FFB82E", radius=1.8)
    add_point_light("StreetPink", 180, (4.2, 8.0, 6.8), "#FF2D95", radius=2.0)
    add_point_light("StreetMint", 165, (-3.6, 12.0, 6.2), "#28E5C0", radius=2.0)
    add_point_light("StreetCoral", 150, (-3.4, -1.0, 5.6), "#FF6B35", radius=1.8)

    return render_to(scene, "menu_alley_bg.png")


if __name__ == "__main__":
    generate_city()
