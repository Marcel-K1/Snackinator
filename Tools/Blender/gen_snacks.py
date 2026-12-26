"""Blender 5.3.1 generator for all Snackinator snacks, power-ups, hazards & malus items (512x512 RGBA)."""

import math
import bpy
import bmesh
from mathutils import Euler, Vector

from common import (
    add_area_light,
    add_bevel,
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
    smooth_shade,
)


def _setup(samples: int = 20, ortho: float = 3.2):
    scene = reset_scene()
    configure_cycles_cpu(scene, 512, 512, samples=samples, transparent=True)
    add_ortho_camera(scene, ortho_scale=ortho, location=(0, -8, 0.25), target=(0, 0, 0))
    add_studio_3pt_lights(scale=1.15)
    return scene


def _group_rotate(objs, rot_deg):
    empty = bpy.data.objects.new("Root", None)
    bpy.context.scene.collection.objects.link(empty)
    for o in objs:
        o.parent = empty
    empty.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")


def render_soda():
    scene = _setup(20, 3.35)
    m_cyan = make_mat("SodaCyan", "#1EC8FF", metallic=0.55, roughness=0.22, coat=0.6)
    m_deep = make_mat("SodaBlue", "#1457FF", metallic=0.45, roughness=0.25, coat=0.5)
    m_chrome = make_mat("Chrome", "#E8F1FF", metallic=0.92, roughness=0.14)
    m_pink = make_emission_mat("SodaPink", "#FF2D95", strength=1.5)
    m_white = make_emission_mat("SodaWhite", "#F5FBFF", strength=1.1)

    objs = []
    objs.append(add_cylinder("CanBody", 0.68, 1.75, 48, (0, 0, 0), mat=m_cyan))
    objs.append(add_cylinder("CanStripe", 0.692, 0.56, 48, (0, 0, 0.05), mat=m_deep))
    objs.append(add_cylinder("CanAccentTop", 0.695, 0.11, 48, (0, 0, 0.36), mat=m_pink))
    objs.append(add_cylinder("CanAccentBot", 0.695, 0.09, 48, (0, 0, -0.25), mat=m_white))
    objs.append(add_cylinder("CanTopNeck", 0.62, 0.18, 48, (0, 0, 0.94), mat=m_chrome))
    objs.append(add_torus("CanTopRim", 0.59, 0.06, (0, 0, 1.03), mat=m_chrome))
    objs.append(add_cylinder("CanBotNeck", 0.62, 0.14, 48, (0, 0, -0.92), mat=m_chrome))
    objs.append(add_torus("CanBotRim", 0.57, 0.055, (0, 0, -0.99), mat=m_chrome))
    objs.append(add_box("Tab", (0.28, 0.42, 0.05), (0.0, -0.1, 1.04), mat=m_chrome, bevel=0.02))
    # Fizz bubbles
    for i, (bx, bz, br) in enumerate([(-0.42, 0.52, 0.09), (0.38, -0.48, 0.08), (0.26, 0.18, 0.06), (-0.28, -0.05, 0.07)]):
        objs.append(add_sphere(f"Bub{i}", br, location=(bx, -0.68, bz), mat=m_white, segments=16, rings=12))
    _group_rotate(objs, (14, -12, 8))
    return render_to(scene, "snack_soda.png")


def render_chocolate():
    scene = _setup(20, 3.25)
    m_choc = make_mat("Choc", "#6B3820", metallic=0.05, roughness=0.32, coat=0.35)
    m_choc_dark = make_mat("ChocDark", "#472212", metallic=0.05, roughness=0.38)
    m_foil = make_mat("GoldFoil", "#FFD046", metallic=0.88, roughness=0.22)
    m_wrap = make_mat("WrapOrange", "#FF6B35", metallic=0.20, roughness=0.28, coat=0.5)
    m_stripe = make_emission_mat("WrapCream", "#FFF3D6", strength=1.0)

    objs = []
    # Main chocolate bar slab
    objs.append(add_box("Base", (1.65, 0.24, 2.05), (0, 0, 0.05), mat=m_choc_dark, bevel=0.05))
    # 3x4 glossy chocolate pips
    for r in range(3):
        for c in range(3):
            x = (c - 1) * 0.48
            z = 0.22 + r * 0.34
            objs.append(add_box(f"Pip_{r}_{c}", (0.41, 0.14, 0.28), (x, -0.14, z), mat=m_choc, bevel=0.04))
    # Lower wrapper + gold foil edge
    objs.append(add_box("Foil", (1.76, 0.34, 0.22), (0, -0.02, -0.02), mat=m_foil, bevel=0.03))
    objs.append(add_box("Wrapper", (1.80, 0.38, 1.12), (0, -0.02, -0.58), mat=m_wrap, bevel=0.05))
    objs.append(add_box("WrapStripe", (1.82, 0.40, 0.14), (0, -0.02, -0.45), mat=m_stripe, bevel=0.015))
    objs.append(add_box("WrapGoldBar", (1.82, 0.40, 0.09), (0, -0.02, -0.78), mat=m_foil, bevel=0.01))
    _group_rotate(objs, (16, 16, -10))
    return render_to(scene, "snack_chocolate.png")


def render_chips():
    scene = _setup(20, 3.35)
    m_red = make_mat("BagRed", "#FF2E55", metallic=0.35, roughness=0.25, coat=0.65)
    m_gold = make_mat("BagGold", "#FFB82E", metallic=0.45, roughness=0.28)
    m_chip = make_mat("Chip", "#FFE066", metallic=0.05, roughness=0.45)
    m_white = make_emission_mat("ChipWhite", "#FFFFFF", strength=1.05)

    objs = []
    # Puffed pillow bag
    objs.append(add_sphere("Bag", 1.0, scale=(0.88, 0.48, 1.05), location=(0, 0, 0), mat=m_red, segments=36, rings=24))
    # Top & bottom crimped seals
    objs.append(add_box("TopSeal", (1.72, 0.12, 0.26), (0, 0, 1.02), mat=m_gold, bevel=0.03))
    objs.append(add_box("BotSeal", (1.72, 0.12, 0.26), (0, 0, -1.02), mat=m_gold, bevel=0.03))
    for i in range(9):
        cx = (i - 4) * 0.18
        objs.append(add_box(f"CrimpT{i}", (0.04, 0.16, 0.24), (cx, 0, 1.02), mat=m_red))
        objs.append(add_box(f"CrimpB{i}", (0.04, 0.16, 0.24), (cx, 0, -1.02), mat=m_red))
    # Front starburst emblem & crisp chip discs
    objs.append(add_cylinder("SealCircle", 0.56, 0.12, 32, (0, -0.42, 0.08), (90, 0, 0), mat=m_white))
    objs.append(add_cylinder("InnerCircle", 0.47, 0.13, 32, (0, -0.44, 0.08), (90, 0, 0), mat=m_gold))
    objs.append(add_sphere("Chip1", 0.26, scale=(1.1, 0.35, 0.8), location=(-0.12, -0.52, 0.16), rotation_deg=(12, 22, -15), mat=m_chip))
    objs.append(add_sphere("Chip2", 0.23, scale=(1.05, 0.32, 0.78), location=(0.18, -0.54, -0.02), rotation_deg=(-10, -18, 25), mat=m_chip))
    _group_rotate(objs, (10, -12, 6))
    return render_to(scene, "snack_chips.png")


def render_nuts():
    scene = _setup(20, 3.35)
    m_green = make_mat("NutGreen", "#28E58C", metallic=0.25, roughness=0.28, coat=0.55)
    m_dark = make_mat("NutForest", "#108256", metallic=0.20, roughness=0.35)
    m_nut = make_mat("Peanut", "#C88744", metallic=0.05, roughness=0.48)
    m_cream = make_emission_mat("NutLabel", "#FFF4D6", strength=0.95)
    m_gold = make_mat("NutGold", "#FFB82E", metallic=0.6, roughness=0.25)

    objs = []
    objs.append(add_sphere("Pouch", 1.0, scale=(0.86, 0.46, 0.98), location=(0, 0, -0.04), mat=m_green, segments=36, rings=24))
    objs.append(add_box("TopSeal", (1.62, 0.12, 0.24), (0, 0, 0.94), mat=m_dark, bevel=0.03))
    objs.append(add_box("BotSeal", (1.66, 0.14, 0.22), (0, 0, -0.96), mat=m_dark, bevel=0.03))
    objs.append(add_box("Band", (1.66, 0.56, 0.20), (0, -0.10, 0.42), mat=m_gold, bevel=0.03))
    objs.append(add_cylinder("WindowRing", 0.52, 0.14, 32, (0, -0.40, -0.12), (90, 0, 0), mat=m_cream))
    objs.append(add_cylinder("WindowBg", 0.44, 0.15, 32, (0, -0.42, -0.12), (90, 0, 0), mat=m_dark))
    # 3 peanut/almond shapes inside badge
    for name, loc, rot in [
        ("N1", (-0.16, -0.50, -0.04), (10, 20, -25)),
        ("N2", (0.16, -0.51, -0.06), (-8, -18, 22)),
        ("N3", (0.0, -0.53, -0.26), (5, 5, 78)),
    ]:
        objs.append(add_sphere(name, 0.18, scale=(1.25, 0.65, 0.72), location=loc, rotation_deg=rot, mat=m_nut))
    _group_rotate(objs, (12, 10, -7))
    return render_to(scene, "snack_nuts.png")


def render_candy():
    scene = _setup(20, 3.45)
    m_pink = make_mat("CandyPink", "#FF2D95", metallic=0.22, roughness=0.20, coat=0.75)
    m_gold = make_mat("CandyGold", "#FFB82E", metallic=0.55, roughness=0.20, coat=0.6)
    m_cyan = make_emission_mat("CandyCyan", "#1EC8FF", strength=1.2)
    m_white = make_emission_mat("CandyWhite", "#FFF8FF", strength=1.15)

    objs = []
    # Plump spherical/oval wrapped candy body
    objs.append(add_sphere("Body", 0.68, scale=(1.08, 0.72, 0.85), location=(0, 0, 0), mat=m_pink, segments=40, rings=24))
    # Swirl bands
    for ang, m in [(-24, m_white), (0, m_gold), (24, m_cyan)]:
        objs.append(add_torus(f"Band_{ang}", 0.54, 0.085, (0, 0, 0), (0, 90 + ang, 0), mat=m))
    # Twisted wrapper wings (left & right cones)
    for side in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.54, radius2=0.14, depth=0.72, location=(side * 0.96, 0, 0))
        cone = bpy.context.active_object
        cone.rotation_euler = Euler((0, math.radians(-90 * side), 0), "XYZ")
        smooth_shade(cone)
        assign_mat(cone, m_gold if side < 0 else m_pink)
        objs.append(cone)
        objs.append(add_torus(f"Knot_{side}", 0.16, 0.055, (side * 0.66, 0, 0), (0, 90, 0), mat=m_white))
    _group_rotate(objs, (14, -8, 22))
    return render_to(scene, "snack_candy.png")


def render_magnet():
    scene = _setup(22, 3.35)
    m_red = make_mat("MagRed", "#FF2E55", metallic=0.35, roughness=0.22, coat=0.7)
    m_chrome = make_mat("MagTip", "#EEF6FF", metallic=0.92, roughness=0.15)
    m_cyan = make_emission_mat("MagArc", "#1EC8FF", strength=2.6)
    m_glow = make_emission_mat("MagHalo", "#28E5C0", strength=1.8)

    objs = []
    # U-shape arch via half torus
    bpy.ops.mesh.primitive_torus_add(major_segments=48, minor_segments=20, major_radius=0.68, minor_radius=0.24, location=(0, 0, -0.05))
    arch = bpy.context.active_object
    arch.rotation_euler = Euler((math.radians(90), 0, 0), "XYZ")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    # Remove top half vertices (z > 0.02)
    bm = bmesh.new()
    bm.from_mesh(arch.data)
    to_del = [v for v in bm.verts if v.co.z > 0.02]
    bmesh.ops.delete(bm, geom=to_del, context="VERTS")
    bm.to_mesh(arch.data)
    bm.free()
    smooth_shade(arch)
    assign_mat(arch, m_red)
    objs.append(arch)

    # Legs + chrome tips
    for sx in (-1, 1):
        objs.append(add_cylinder(f"Leg{sx}", 0.24, 0.56, 28, (sx * 0.68, 0, 0.24), mat=m_red))
        objs.append(add_cylinder(f"Tip{sx}", 0.245, 0.34, 28, (sx * 0.68, 0, 0.66), mat=m_chrome, bevel=0.03))
    # Electric arc lightning bars between tips
    objs.append(add_box("Arc1", (0.42, 0.08, 0.09), (-0.22, -0.05, 0.72), (0, 22, 0), mat=m_cyan, bevel=0.02))
    objs.append(add_box("Arc2", (0.42, 0.08, 0.09), (0.20, -0.05, 0.78), (0, -24, 0), mat=m_cyan, bevel=0.02))
    objs.append(add_box("Arc3", (0.30, 0.07, 0.08), (0.0, -0.05, 0.62), (0, 14, 0), mat=m_glow, bevel=0.02))
    _group_rotate(objs, (12, -10, -18))
    return render_to(scene, "powerup_magnet.png")


def render_clock():
    scene = _setup(22, 3.35)
    m_gold = make_mat("ClkGold", "#FFB82E", metallic=0.82, roughness=0.22, coat=0.5)
    m_mint = make_mat("ClkMint", "#28E5C0", metallic=0.35, roughness=0.25, coat=0.5)
    m_face = make_emission_mat("ClkFace", "#F4FFF9", strength=1.05)
    m_hand = make_mat("ClkHand", "#111A2E", metallic=0.2, roughness=0.3)
    m_pink = make_emission_mat("ClkRed", "#FF2D95", strength=1.8)

    objs = []
    # Main stopwatch body
    objs.append(add_cylinder("Case", 0.88, 0.44, 48, (0, 0, -0.08), (90, 0, 0), mat=m_gold, bevel=0.06))
    objs.append(add_torus("Rim", 0.84, 0.09, (0, -0.18, -0.08), (90, 0, 0), mat=m_mint))
    objs.append(add_cylinder("Dial", 0.76, 0.08, 48, (0, -0.21, -0.08), (90, 0, 0), mat=m_face))
    # Top stem & crown ring + bell ears
    objs.append(add_cylinder("Stem", 0.14, 0.28, 24, (0, 0, 0.90), mat=m_gold))
    objs.append(add_cylinder("Button", 0.24, 0.14, 24, (0, 0, 1.06), mat=m_pink, bevel=0.03))
    for sx in (-1, 1):
        objs.append(add_sphere(f"Bell{sx}", 0.28, scale=(1.0, 0.72, 0.85), location=(sx * 0.68, 0, 0.72), rotation_deg=(0, sx * 34, 0), mat=m_mint))
        objs.append(add_cylinder(f"Foot{sx}", 0.09, 0.24, 16, (sx * 0.56, 0, -0.92), (0, sx * -28, 0), mat=m_gold))
    # Hour ticks
    for i in range(12):
        a = math.radians(i * 30)
        r = 0.61
        objs.append(add_box(f"Tick{i}", (0.055 if i % 3 else 0.085, 0.05, 0.14 if i % 3 == 0 else 0.08), (math.sin(a) * r, -0.27, -0.08 + math.cos(a) * r), (0, -i * 30, 0), mat=m_hand))
    # Crisp hands + center pin
    objs.append(add_box("HourHand", (0.09, 0.05, 0.36), (0.0, -0.29, 0.08), (0, -40, 0), mat=m_hand, bevel=0.015))
    objs.append(add_box("MinHand", (0.075, 0.05, 0.52), (0.14, -0.30, 0.12), (0, 46, 0), mat=m_pink, bevel=0.015))
    objs.append(add_cylinder("Pin", 0.09, 0.08, 24, (0, -0.31, -0.08), (90, 0, 0), mat=m_gold))
    _group_rotate(objs, (8, -10, 6))
    return render_to(scene, "powerup_clock.png")


def render_hazard_toxic():
    scene = _setup(22, 3.35)
    m_dark = make_mat("ToxDark", "#252836", metallic=0.65, roughness=0.36)
    m_lime = make_emission_mat("ToxLime", "#68FF2E", strength=2.2)
    m_red = make_emission_mat("ToxRed", "#FF2E55", strength=2.1)
    m_chrome = make_mat("ToxRim", "#93A0B0", metallic=0.88, roughness=0.28)

    objs = []
    objs.append(add_cylinder("Body", 0.68, 1.66, 36, (0, 0, -0.05), mat=m_dark))
    objs.append(add_torus("TopRim", 0.64, 0.065, (0, 0, 0.78), mat=m_chrome))
    objs.append(add_torus("BotRim", 0.63, 0.06, (0, 0, -0.88), mat=m_chrome))
    objs.append(add_cylinder("WarnBand", 0.70, 0.54, 36, (0, 0, 0.0), mat=m_red))
    objs.append(add_cylinder("SlimeStripe", 0.71, 0.16, 36, (0, 0, 0.34), mat=m_lime))
    # Dripping neon green slime blobs from rim
    for i, (ang, dz, rad) in enumerate([(-40, 0.60, 0.14), (-12, 0.44, 0.16), (18, 0.58, 0.12), (48, 0.52, 0.15)]):
        a = math.radians(ang)
        objs.append(add_sphere(f"Slime{i}", rad, scale=(0.9, 0.9, 1.45), location=(math.sin(a) * 0.64, -math.cos(a) * 0.64, dz), mat=m_lime))
    # Hazard X emblem on front
    objs.append(add_box("X1", (0.58, 0.09, 0.11), (0, -0.70, 0.0), (0, 42, 0), mat=m_dark, bevel=0.015))
    objs.append(add_box("X2", (0.58, 0.09, 0.11), (0, -0.70, 0.0), (0, -42, 0), mat=m_dark, bevel=0.015))
    # Floating toxic fume bubbles
    for i, (bx, bz, br) in enumerate([(-0.34, 1.06, 0.16), (0.26, 1.18, 0.12), (0.04, 1.38, 0.09)]):
        objs.append(add_sphere(f"Fume{i}", br, location=(bx, -0.05, bz), mat=m_lime, segments=18, rings=14))
    _group_rotate(objs, (12, 10, -8))
    return render_to(scene, "hazard_toxic_can.png")


def render_malus_shrink():
    scene = _setup(22, 3.25)
    m_bg = make_mat("ShkBg", "#2B0D22", metallic=0.35, roughness=0.28, coat=0.5)
    m_rim = make_emission_mat("ShkRim", "#FF2E55", strength=1.85)
    m_arrow = make_emission_mat("ShkArr", "#FFB82E", strength=1.95)
    m_tray = make_mat("ShkTray", "#E5EEF8", metallic=0.75, roughness=0.22)

    objs = []
    # Octagonal warning badge (flat face strictly perpendicular to camera!)
    objs.append(add_cylinder("Plate", 1.08, 0.20, 16, (0, 0.12, 0), (90, 0, 0), mat=m_bg, bevel=0.03))
    objs.append(add_torus("Ring", 1.02, 0.085, (0, -0.05, 0), (90, 0, 0), mat=m_rim))
    # Tiny tray in center
    objs.append(add_box("MiniTray", (0.46, 0.16, 0.18), (0, -0.20, 0.06), mat=m_tray, bevel=0.03))
    # Both inward-clamping bold arrows (>  [ ]  <) strictly in front of plate!
    for sx in (-1, 1):
        objs.append(add_box(f"Shaft{sx}", (0.34, 0.12, 0.14), (sx * 0.72, -0.34, 0.06), mat=m_arrow, bevel=0.02))
        objs.append(add_box(f"HeadA{sx}", (0.30, 0.12, 0.11), (sx * 0.44, -0.34, 0.16), (0, -sx * 38, 0), mat=m_arrow, bevel=0.02))
        objs.append(add_box(f"HeadB{sx}", (0.30, 0.12, 0.11), (sx * 0.44, -0.34, -0.04), (0, sx * 38, 0), mat=m_arrow, bevel=0.02))
    # Minus bar below
    objs.append(add_box("Minus", (0.56, 0.12, 0.14), (0, -0.34, -0.46), mat=m_rim, bevel=0.02))
    _group_rotate(objs, (0, 0, 0))
    return render_to(scene, "malus_shrink.png")


def render_malus_skew():
    scene = _setup(22, 3.25)
    m_bg = make_mat("SkwBg", "#291808", metallic=0.35, roughness=0.28, coat=0.5)
    m_rim = make_emission_mat("SkwRim", "#FF6B35", strength=1.9)
    m_gold = make_emission_mat("SkwGold", "#FFB82E", strength=1.85)
    m_tray = make_mat("SkwTray", "#F0F5FF", metallic=0.75, roughness=0.22)

    objs = []
    objs.append(add_cylinder("Plate", 1.08, 0.22, 8, (0, 0, 0), (90, 0, 22.5), mat=m_bg, bevel=0.05))
    objs.append(add_torus("Ring", 1.05, 0.09, (0, -0.09, 0), (90, 0, 0), mat=m_rim))
    # Fulcrum triangle
    bpy.ops.mesh.primitive_cone_add(vertices=3, radius1=0.26, radius2=0.03, depth=0.34, location=(0, -0.18, -0.26))
    tri = bpy.context.active_object
    tri.rotation_euler = Euler((math.radians(90), 0, 0), "XYZ")
    assign_mat(tri, m_gold)
    objs.append(tri)
    # Heavily tilted tray beam
    objs.append(add_box("SkewTray", (1.28, 0.16, 0.18), (0, -0.20, 0.05), (0, 24, 0), mat=m_tray, bevel=0.04))
    # Sliding snack block slipping off right edge
    objs.append(add_box("SlipBox", (0.28, 0.16, 0.28), (0.38, -0.22, 0.42), (0, 32, 0), mat=m_rim, bevel=0.04))
    _group_rotate(objs, (8, 6, 0))
    return render_to(scene, "malus_skew.png")


def generate_all():
    return [
        render_soda(),
        render_chocolate(),
        render_chips(),
        render_nuts(),
        render_candy(),
        render_magnet(),
        render_clock(),
        render_hazard_toxic(),
        render_malus_shrink(),
        render_malus_skew(),
    ]


if __name__ == "__main__":
    generate_all()
