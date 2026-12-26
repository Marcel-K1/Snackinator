"""Blender 5.3.1 generator for 7 crisp 3D-shaded UI Icons (128x128 RGBA)."""

import math
import bpy
from mathutils import Euler

from common import (
    add_box,
    add_cylinder,
    add_ortho_camera,
    add_sphere,
    add_studio_3pt_lights,
    add_torus,
    assign_mat,
    configure_cycles_cpu,
    make_emission_mat,
    make_mat,
    render_to,
    reset_scene,
)


def _setup():
    scene = reset_scene()
    configure_cycles_cpu(scene, 128, 128, samples=16, transparent=True)
    add_ortho_camera(scene, ortho_scale=2.75, location=(0, -7, 0.15), target=(0, 0, 0), sensor_fit="VERTICAL")
    add_studio_3pt_lights(scale=1.25)
    return scene


def render_icon_clock():
    s = _setup()
    m_gold = make_mat("ICGold", "#FFB82E", metallic=0.75, roughness=0.22)
    m_mint = make_emission_mat("ICMint", "#28E5C0", strength=1.55)
    m_face = make_emission_mat("ICFace", "#F4FFF9", strength=1.1)
    m_dark = make_mat("ICDark", "#131C33", roughness=0.3)
    m_pink = make_emission_mat("ICPink", "#FF2D95", strength=1.9)

    add_cylinder("Body", 0.88, 0.34, 40, (0, 0, -0.06), (90, 0, 0), mat=m_gold, bevel=0.05)
    add_torus("Rim", 0.82, 0.10, (0, -0.14, -0.06), (90, 0, 0), mat=m_mint)
    add_cylinder("Face", 0.72, 0.08, 40, (0, -0.18, -0.06), (90, 0, 0), mat=m_face)
    add_cylinder("Top", 0.24, 0.16, 20, (0, 0, 0.96), mat=m_pink, bevel=0.03)
    for sx in (-1, 1):
        add_sphere(f"Bell{sx}", 0.26, scale=(1, 0.7, 0.8), location=(sx * 0.68, 0, 0.74), rotation_deg=(0, sx * 30, 0), mat=m_mint)
    add_box("H1", (0.11, 0.06, 0.42), (0, -0.24, 0.12), (0, -18, 0), mat=m_dark, bevel=0.02)
    add_box("H2", (0.10, 0.06, 0.50), (0.16, -0.25, 0.08), (0, 56, 0), mat=m_pink, bevel=0.02)
    return render_to(s, "icon_clock.png")


def render_icon_score():
    s = _setup()
    m_gold = make_emission_mat("ISGold", "#FFD046", strength=1.55)
    m_amber = make_mat("ISAmb", "#FF8C24", metallic=0.65, roughness=0.22)
    # Bold 5-point-ish arcade star burst (two overlapping rotated squares + center gem)
    add_box("S1", (1.28, 0.24, 1.28), (0, 0, 0), (0, 0, 0), mat=m_amber, bevel=0.10)
    add_box("S2", (1.28, 0.28, 1.28), (0, -0.02, 0), (0, 45, 0), mat=m_gold, bevel=0.10)
    add_sphere("Core", 0.46, scale=(1.0, 0.55, 1.0), location=(0, -0.18, 0), mat=make_emission_mat("ISCore", "#FFFFFF", 1.85))
    return render_to(s, "icon_score.png")


def render_icon_combo():
    s = _setup()
    m_pink = make_emission_mat("IPink", "#FF2D95", strength=1.9)
    m_gold = make_emission_mat("IGold", "#FFD046", strength=1.95)
    add_box("TopBar", (0.86, 0.26, 0.36), (0.16, 0, 0.58), (0, -28, 0), mat=m_gold, bevel=0.04)
    add_box("MidBar", (0.98, 0.28, 0.30), (0.0, -0.02, 0.04), (0, 12, 0), mat=m_pink, bevel=0.04)
    add_box("BotBar", (0.88, 0.26, 0.36), (-0.16, 0, -0.54), (0, -34, 0), mat=m_gold, bevel=0.04)
    return render_to(s, "icon_combo.png")


def render_icon_trophy():
    s = _setup()
    m_gold = make_mat("ITGold", "#FFD046", metallic=0.86, roughness=0.20, coat=0.5)
    m_amber = make_mat("ITAmb", "#FF8C24", metallic=0.75, roughness=0.28)
    m_base = make_mat("ITBase", "#1E2647", metallic=0.6, roughness=0.32)
    m_star = make_emission_mat("ITStar", "#FFFFFF", strength=2.0)

    # Cup bowl
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=0.36, radius2=0.74, depth=0.98, location=(0, 0, 0.42))
    cup = bpy.context.active_object
    assign_mat(cup, m_gold)
    add_torus("Rim", 0.72, 0.085, (0, 0, 0.90), mat=m_gold)
    # Handles
    for sx in (-1, 1):
        add_torus(f"H{sx}", 0.30, 0.075, (sx * 0.72, 0, 0.50), (90, 0, 0), mat=m_amber)
    # Stem & pedestal
    add_cylinder("Stem", 0.16, 0.46, 24, (0, 0, -0.24), mat=m_amber)
    add_box("Base", (0.98, 0.62, 0.32), (0, 0, -0.64), mat=m_base, bevel=0.05)
    add_box("Plaque", (0.64, 0.14, 0.14), (0, -0.32, -0.64), mat=m_gold)
    add_sphere("Shine", 0.16, scale=(1, 0.5, 1), location=(-0.18, -0.58, 0.56), mat=m_star)
    return render_to(s, "icon_trophy.png")


def render_icon_coin():
    s = _setup()
    m_gold = make_mat("ICnGold", "#FFD046", metallic=0.90, roughness=0.18, coat=0.55)
    m_rim = make_mat("ICnRim", "#FF9A1F", metallic=0.88, roughness=0.22)
    m_em = make_emission_mat("ICnEm", "#FFF4C2", strength=1.55)
    add_cylinder("Disc", 0.92, 0.28, 48, (0, 0, 0), (90, 12, 0), mat=m_gold, bevel=0.05)
    add_torus("Rim", 0.80, 0.09, (0, -0.10, 0), (90, 12, 0), mat=m_rim)
    add_box("CStar1", (0.48, 0.12, 0.48), (0, -0.14, 0), (0, 12, 0), mat=m_em, bevel=0.05)
    add_box("CStar2", (0.48, 0.12, 0.48), (0, -0.14, 0), (0, 57, 0), mat=m_em, bevel=0.05)
    return render_to(s, "icon_coin.png")


def render_icon_shop_bag():
    s = _setup()
    m_cyan = make_mat("SBagCyan", "#1EC8FF", metallic=0.35, roughness=0.24, coat=0.6)
    m_pink = make_emission_mat("SBagPink", "#FF2D95", strength=1.65)
    m_gold = make_mat("SBagGold", "#FFD046", metallic=0.85, roughness=0.22)
    add_box("Bag", (1.42, 0.56, 1.28), (0, 0, -0.22), mat=m_cyan, bevel=0.12)
    add_box("Stripe", (1.44, 0.58, 0.22), (0, 0, -0.46), mat=m_pink, bevel=0.02)
    add_torus("Handle", 0.42, 0.09, (0, 0, 0.54), (90, 0, 0), mat=m_gold)
    add_cylinder("Seal", 0.24, 0.14, 24, (0, -0.30, -0.02), (90, 0, 0), mat=m_gold)
    return render_to(s, "icon_shop_bag.png")


def render_icon_mode_bolt():
    s = _setup()
    m_cyan = make_emission_mat("MBCyan", "#1EC8FF", strength=2.0)
    m_gold = make_emission_mat("MBGold", "#FFB82E", strength=1.85)
    add_box("U", (0.76, 0.26, 0.92), (0.14, 0, 0.44), (0, -24, 0), mat=m_gold, bevel=0.05)
    add_box("L", (0.70, 0.28, 0.98), (-0.14, -0.02, -0.38), (0, -26, 0), mat=m_cyan, bevel=0.05)
    return render_to(s, "icon_mode_bolt.png")


def generate_all():
    return [
        render_icon_clock(),
        render_icon_score(),
        render_icon_combo(),
        render_icon_trophy(),
        render_icon_coin(),
        render_icon_shop_bag(),
        render_icon_mode_bolt(),
    ]


if __name__ == "__main__":
    generate_all()
