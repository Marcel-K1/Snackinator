"""Blender 5.3.1 generator for Friendly 3D Robot Mascot (4 states), Left/Right Foreground Arms, Glow Overlays & Spotlight Cone."""

import math
import bpy
import numpy as np
from mathutils import Euler

from common import (
    add_area_light,
    add_bevel,
    add_box,
    add_cylinder,
    add_ortho_camera,
    add_sphere,
    add_studio_3pt_lights,
    add_torus,
    configure_cycles_cpu,
    make_emission_mat,
    make_mat,
    render_to,
    reset_scene,
    save_rgba_image,
    verify_no_interior_alpha_holes,
)


def _add_smile_arc(name: str, cx: float, cy: float, cz: float, radius: float, mat):
    """Smooth semicircular smiling arc (no occluding mask box!)."""
    cd = bpy.data.curves.new(name + "_Curve", type="CURVE")
    cd.dimensions = "3D"
    cd.bevel_depth = 0.044
    cd.bevel_resolution = 4
    sp = cd.splines.new("POLY")
    pts = 16
    sp.points.add(pts - 1)
    for i in range(pts):
        t = i / (pts - 1)
        ang = math.radians(200.0 + t * 140.0)  # clean U smile arc
        sp.points[i].co = (cx + math.cos(ang) * radius, cy, cz + math.sin(ang) * radius * 0.78, 1.0)
    obj = bpy.data.objects.new(name, cd)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def _build_robot(expression: str):
    scene = reset_scene()
    configure_cycles_cpu(scene, 512, 512, samples=22, transparent=True)
    add_ortho_camera(scene, ortho_scale=4.55, location=(0.0, -9.0, 0.25), target=(0.0, 0.0, 0.05), sensor_fit="VERTICAL")
    add_studio_3pt_lights(key_hex="#FFF8EA", fill_hex="#7AE8FF", rim_hex="#FF5DB0", scale=1.35)

    m_cream = make_mat("RoboCream", "#F2EEE5", metallic=0.18, roughness=0.28, coat=0.55)
    m_slate = make_mat("RoboSlate", "#232A45", metallic=0.65, roughness=0.30, coat=0.3)
    m_visor = make_mat("RoboVisor", "#0B1226", metallic=0.30, roughness=0.12, coat=0.95)
    m_gold = make_mat("RoboGold", "#FFB82E", metallic=0.78, roughness=0.24, coat=0.4)
    m_mint = make_mat("RoboMint", "#28E5C0", metallic=0.35, roughness=0.25, coat=0.4)
    m_pink = make_emission_mat("RoboBlush", "#FF5FA0", strength=1.55)
    m_eye = make_emission_mat("RoboEye", "#6BF7FF", strength=2.6)
    m_eye_warm = make_emission_mat("RoboEyeWarm", "#FFE066", strength=2.5)
    m_eye_miss = make_emission_mat("RoboEyeMiss", "#FF6B6B", strength=2.3)

    # Head (friendly rounded retro CRT silhouette, solid core -> zero alpha holes!)
    add_box("Head", (2.05, 1.38, 1.48), (0, 0, 0.92), mat=m_cream, bevel=0.38, segments=5)
    add_box("HeadBezel", (1.66, 0.28, 1.08), (0, -0.62, 0.92), mat=m_slate, bevel=0.22, segments=4)
    add_box("Visor", (1.48, 0.16, 0.90), (0, -0.70, 0.92), mat=m_visor, bevel=0.16, segments=4)

    # Ear cups
    for sx in (-1, 1):
        add_cylinder(f"EarBase{sx}", 0.28, 0.22, 28, (sx * 1.08, 0, 0.92), (0, 90, 0), mat=m_slate)
        add_cylinder(f"EarCap{sx}", 0.21, 0.26, 28, (sx * 1.15, 0, 0.92), (0, 90, 0), mat=m_gold)

    # Antenna
    add_cylinder("AntStem", 0.06, 0.48, 20, (0, 0, 1.84), mat=m_slate)
    add_sphere("AntBulb", 0.18, location=(0, 0, 2.12), mat=m_eye_warm if expression != "miss" else m_eye_miss)

    # Friendly facial expression on visor (y = -0.80)
    if expression == "idle":
        for sx in (-1, 1):
            add_sphere(f"Eye{sx}", 0.17, scale=(1.0, 0.45, 1.12), location=(sx * 0.34, -0.79, 1.06), mat=m_eye_warm)
            add_sphere(f"Spark{sx}", 0.06, scale=(1.0, 0.5, 1.0), location=(sx * 0.34 + 0.05, -0.84, 1.12), mat=make_emission_mat(f"Sp{sx}", "#FFFFFF", 3.0))
        _add_smile_arc("Smile", 0.0, -0.80, 0.80, 0.22, m_eye_warm)
    elif expression == "blink":
        for sx in (-1, 1):
            add_box(f"Blink{sx}", (0.34, 0.08, 0.075), (sx * 0.34, -0.80, 1.04), mat=m_eye_warm, bevel=0.025)
        _add_smile_arc("SmileB", 0.0, -0.80, 0.80, 0.21, m_eye_warm)
    elif expression == "happy":
        for sx in (-1, 1):
            add_box(f"HapL{sx}", (0.20, 0.08, 0.075), (sx * 0.34 - 0.08, -0.80, 1.03), (0, -34, 0), mat=m_eye_warm, bevel=0.02)
            add_box(f"HapR{sx}", (0.20, 0.08, 0.075), (sx * 0.34 + 0.08, -0.80, 1.03), (0, 34, 0), mat=m_eye_warm, bevel=0.02)
            add_sphere(f"Blush{sx}", 0.10, scale=(1.35, 0.35, 0.65), location=(sx * 0.50, -0.79, 0.76), mat=m_pink)
        add_sphere("Grin", 0.22, scale=(1.1, 0.35, 0.68), location=(0, -0.79, 0.70), mat=m_eye)
        add_box("GrinCut", (0.54, 0.10, 0.18), (0, -0.78, 0.81), mat=m_visor)
    else:  # miss / surprised
        for sx in (-1, 1):
            add_torus(f"Surp{sx}", 0.15, 0.045, (sx * 0.34, -0.79, 1.00), (90, 0, 0), mat=m_eye_miss)
        add_torus("MouthO", 0.11, 0.038, (0, -0.79, 0.70), (90, 0, 0), mat=m_eye_miss)

    # Neck
    add_cylinder("Neck", 0.30, 0.34, 24, (0, 0, 0.08), mat=m_slate)

    # Rounded boxy torso
    add_box("Torso", (1.62, 1.12, 1.24), (0, 0, -0.62), mat=m_cream, bevel=0.28, segments=4)
    add_box("ChestPanel", (1.06, 0.24, 0.62), (0, -0.50, -0.52), mat=m_slate, bevel=0.09)
    for i, (cx, cm) in enumerate([(-0.28, m_eye), (0.0, m_gold), (0.28, m_pink)]):
        add_sphere(f"ChestBtn{i}", 0.095, scale=(1.0, 0.6, 1.0), location=(cx, -0.62, -0.52), mat=cm)
    add_box("Belt", (1.66, 1.14, 0.19), (0, 0, -1.06), mat=m_gold, bevel=0.05)

    # Friendly articulated arms
    for sx in (-1, 1):
        raise_ang = -32 if expression == "happy" else (-18 if expression == "miss" else 22)
        add_sphere(f"Shldr{sx}", 0.24, location=(sx * 0.96, 0, -0.26), mat=m_slate)
        add_cylinder(f"Arm{sx}", 0.16, 0.80, 24, (sx * 1.16, 0, -0.58 if expression != "happy" else -0.18), (0, sx * raise_ang, 0), mat=m_cream)
        add_sphere(f"Elbow{sx}", 0.19, location=(sx * 1.26, 0, -0.78 if expression != "happy" else 0.05), mat=m_gold)
        add_sphere(f"Hand{sx}", 0.22, location=(sx * 1.38, -0.04, -0.96 if expression != "happy" else 0.28), mat=m_mint)

    # Short sturdy legs + rounded feet
    for sx in (-1, 1):
        add_cylinder(f"Leg{sx}", 0.22, 0.56, 24, (sx * 0.44, 0, -1.46), mat=m_slate)
        add_box(f"Foot{sx}", (0.50, 0.72, 0.30), (sx * 0.44, -0.12, -1.82), mat=m_cream, bevel=0.09)
        add_box(f"Toe{sx}", (0.52, 0.18, 0.13), (sx * 0.44, -0.44, -1.86), mat=m_gold, bevel=0.04)

    filename = f"menu_robot_{expression}.png"
    path = render_to(scene, filename)
    verify_no_interior_alpha_holes(path, min_alpha=0.85)
    return path


def _build_arm(side: str, glow_only: bool = False):
    """Render foreground robot arm (512x1024 RGBA) reaching inward from screen edge toward vending machine."""
    scene = reset_scene()
    configure_cycles_cpu(scene, 512, 1024, samples=20, transparent=True)
    add_ortho_camera(scene, ortho_scale=9.2, location=(0.0, -12.0, 0.0), target=(0.0, 0.0, 0.0), sensor_fit="VERTICAL")

    s = -1.0 if side == "left" else 1.0  # Left arm rises from bottom-left aiming right; mirror for right
    if glow_only:
        m_body = make_mat("Hidden", "#000000", roughness=1.0, alpha=0.0)
        m_neon_a = make_emission_mat("ArmGlowA", "#FFFFFF", strength=2.6)
        m_neon_b = make_emission_mat("ArmGlowB", "#FFFFFF", strength=2.0)
        m_joint = m_body
        m_gold = m_body
        m_lamp = m_neon_a
    else:
        add_studio_3pt_lights(key_hex="#FFF4DF", fill_hex="#7AE8FF", rim_hex="#FF50B0", scale=1.45)
        m_body = make_mat("ArmCream", "#EAE4D8", metallic=0.28, roughness=0.28, coat=0.55)
        m_joint = make_mat("ArmSlate", "#232A48", metallic=0.72, roughness=0.30)
        m_gold = make_mat("ArmGold", "#FFB82E", metallic=0.82, roughness=0.22)
        m_neon_a = make_emission_mat("ArmCyan", "#1EC8FF", strength=2.1)
        m_neon_b = make_emission_mat("ArmPink", "#FF2D95", strength=1.9)
        m_lamp = make_emission_mat("ArmLamp", "#FFFFFF", strength=3.6)

    root = bpy.data.objects.new("ArmRoot", None)
    bpy.context.scene.collection.objects.link(root)

    def attach(o):
        o.parent = root
        return o

    # Lower arm tube
    attach(add_cylinder("LowerArm", 0.54, 3.6, 36, (s * 1.45, 0, -2.95), (0, s * -16, 0), mat=m_body))
    attach(add_box("NeonStripLower", (0.14, 0.25, 3.35), (s * 1.45 - s * 0.52, -0.45, -2.95), (0, s * -16, 0), mat=m_neon_a, bevel=0.04))
    # Wrist cuff panel
    attach(add_box("ArmBadge", (0.64, 0.30, 0.72), (s * 1.45, -0.48, -2.75), (0, s * -16, 0), mat=m_joint, bevel=0.06))
    attach(add_box("ArmBadgeLed", (0.20, 0.14, 0.42), (s * 1.45, -0.62, -2.75), (0, s * -16, 0), mat=m_neon_b, bevel=0.02))

    # Elbow ring
    attach(add_cylinder("ElbowOuter", 0.80, 0.82, 36, (s * 0.92, 0, -1.05), (90, 0, 0), mat=m_joint))
    attach(add_torus("ElbowGold", 0.68, 0.11, (s * 0.92, -0.42, -1.05), (90, 0, 0), mat=m_gold))
    attach(add_torus("ElbowGlow", 0.44, 0.08, (s * 0.92, -0.46, -1.05), (90, 0, 0), mat=m_neon_a))

    # Forearm rising inward toward machine
    attach(add_cylinder("Forearm", 0.46, 3.05, 36, (s * 0.42, 0, 0.42), (0, s * -18, 0), mat=m_body))
    attach(add_box("NeonStripUpper", (0.12, 0.22, 2.75), (s * 0.42 - s * 0.44, -0.42, 0.42), (0, s * -18, 0), mat=m_neon_b, bevel=0.04))

    # Headlight/spotlight housing mounted on forearm wrist facing inward!
    attach(add_cylinder("LampHouse", 0.34, 0.56, 28, (s * 0.02, -0.18, 1.38), (0, s * 68, 0), mat=m_joint))
    attach(add_cylinder("LampLens", 0.25, 0.14, 28, (s * 0.02 - s * 0.28, -0.18, 1.48), (0, s * 68, 0), mat=m_lamp))

    # Wrist joint
    attach(add_cylinder("Wrist", 0.56, 0.68, 32, (s * -0.06, 0, 1.98), (90, 0, 0), mat=m_joint))
    attach(add_torus("WristRing", 0.46, 0.085, (s * -0.06, -0.35, 1.98), (90, 0, 0), mat=m_neon_a))

    # Two solid articulated robotic pincer claws reaching inward toward machine (with knuckle joints!)
    attach(add_box("ClawTopA", (1.28, 0.36, 0.26), (s * -0.58, 0, 2.52), (0, s * 36, 0), mat=m_body, bevel=0.06))
    attach(add_sphere("KnuckleTop", 0.21, location=(s * -1.04, 0, 2.86), mat=m_joint))
    attach(add_box("ClawTopB", (0.88, 0.34, 0.24), (s * -1.36, 0, 2.74), (0, s * -16, 0), mat=m_body, bevel=0.06))
    attach(add_sphere("ClawTipTop", 0.19, location=(s * -1.72, -0.05, 2.62), mat=m_gold))

    attach(add_box("ClawBotA", (1.22, 0.36, 0.26), (s * -0.62, 0, 1.88), (0, s * -6, 0), mat=m_body, bevel=0.06))
    attach(add_sphere("KnuckleBot", 0.21, location=(s * -1.16, 0, 1.84), mat=m_joint))
    attach(add_box("ClawBotB", (0.76, 0.34, 0.24), (s * -1.44, 0, 2.02), (0, s * -32, 0), mat=m_body, bevel=0.06))
    attach(add_sphere("ClawTipBot", 0.19, location=(s * -1.72, -0.05, 2.20), mat=m_gold))

    # Glow-only overlay strips on claws
    if glow_only:
        attach(add_box("ClawGlowTop", (0.82, 0.12, 0.10), (s * -1.36, -0.22, 2.74), (0, s * -16, 0), mat=m_neon_a, bevel=0.02))
        attach(add_box("ClawGlowBot", (0.70, 0.12, 0.10), (s * -1.44, -0.22, 2.02), (0, s * -32, 0), mat=m_neon_b, bevel=0.02))

    # Slight mirror tweak: keep arm inside 512x1024 frame nicely
    root.location = (-s * 0.25, 0, 0.05)

    suffix = "_glow" if glow_only else ""
    return render_to(scene, f"robot_arm_{side}{suffix}.png")


def render_arm_spot_cone():
    """Smooth volumetric radial spotlight fan beam emanating from left (x=0, y=0.5) rightward (x=1)."""
    w, h = 512, 512
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u = x / (w - 1)          # 0 (lamp origin) -> 1 (far beam end)
    v = (y / (h - 1) - 0.5) * 2.0  # -1..1 vertical spread

    half_angle = 0.06 + u * 0.86  # fan expands smoothly from origin
    radial = np.abs(v) / np.maximum(0.05, half_angle)
    cross_fade = np.clip(1.0 - radial * radial, 0.0, 1.0) ** 1.65
    length_fade = np.clip(1.0 - u, 0.0, 1.0) ** 1.35 * np.clip(u / 0.06, 0.0, 1.0)
    core_ray = np.exp(-(radial * radial) * 5.2) * 0.55

    alpha = np.clip((cross_fade * 0.82 + core_ray) * length_fade, 0.0, 1.0)
    arr = np.ones((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = alpha
    return save_rgba_image("ArmSpotCone", arr, "vfx_arm_spot_cone.png")


def generate_all():
    return [
        _build_robot("idle"),
        _build_robot("blink"),
        _build_robot("happy"),
        _build_robot("miss"),
        _build_arm("left", glow_only=False),
        _build_arm("right", glow_only=False),
        _build_arm("left", glow_only=True),
        _build_arm("right", glow_only=True),
        render_arm_spot_cone(),
    ]


if __name__ == "__main__":
    generate_all()
