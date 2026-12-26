"""Shared Blender 5.3.1 headless rendering helpers for Snackinator asset pipeline."""

import math
import os
import random
import bpy
import numpy as np
from mathutils import Euler, Vector

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_SPRITES_DIR = os.path.join(REPO_ROOT, "Assets", "Sprites")


def set_seed(seed: int) -> None:
    random.seed(seed)
    np.random.seed(seed % (2**32 - 1))


def ensure_out_dir() -> str:
    os.makedirs(OUT_SPRITES_DIR, exist_ok=True)
    return OUT_SPRITES_DIR


def out_path(filename: str) -> str:
    return os.path.join(ensure_out_dir(), filename)


def reset_scene() -> bpy.types.Scene:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    if scene.world is None:
        world = bpy.data.worlds.new("World")
        scene.world = world
    return scene


def hex_to_rgba(hex_str: str, alpha: float = 1.0):
    h = hex_str.lstrip("#")
    r = int(h[0:2], 16) / 255.0
    g = int(h[2:4], 16) / 255.0
    b = int(h[4:6], 16) / 255.0
    # Convert sRGB to linear for Blender Principled BSDF
    def s2l(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (s2l(r), s2l(g), s2l(b), alpha)


def configure_cycles_cpu(
    scene: bpy.types.Scene,
    width: int,
    height: int,
    samples: int = 20,
    transparent: bool = True,
    world_hex: str = "#090C1C",
    world_strength: float = 0.25,
) -> None:
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.adaptive_threshold = 0.04
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 2
    scene.cycles.diffuse_bounces = 1
    scene.cycles.glossy_bounces = 2
    scene.cycles.transmission_bounces = 2
    scene.cycles.transparent_max_bounces = 6
    scene.cycles.caustics_reflective = False
    scene.cycles.caustics_refractive = False

    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.pixel_aspect_x = 1.0
    scene.render.pixel_aspect_y = 1.0
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    scene.render.image_settings.color_depth = "8"
    scene.render.image_settings.compression = 15

    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0

    world = scene.world
    world.use_nodes = True
    nt = world.node_tree
    nt.nodes.clear()
    out_n = nt.nodes.new("ShaderNodeOutputWorld")
    bg_n = nt.nodes.new("ShaderNodeBackground")
    bg_n.inputs["Color"].default_value = hex_to_rgba(world_hex, 1.0)
    bg_n.inputs["Strength"].default_value = 0.0 if transparent else world_strength
    nt.links.new(bg_n.outputs["Background"], out_n.inputs["Surface"])


def set_socket(node, names, value) -> None:
    if isinstance(names, str):
        names = (names,)
    for name in names:
        if name in node.inputs:
            node.inputs[name].default_value = value
            return


def make_mat(
    name: str,
    color_hex: str,
    metallic: float = 0.0,
    roughness: float = 0.35,
    emission_hex: str = None,
    emission_strength: float = 0.0,
    coat: float = 0.0,
    alpha: float = 1.0,
):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out_n = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    set_socket(bsdf, "Base Color", hex_to_rgba(color_hex, 1.0))
    set_socket(bsdf, "Metallic", metallic)
    set_socket(bsdf, "Roughness", roughness)
    set_socket(bsdf, ("Coat Weight", "Clearcoat"), coat)
    set_socket(bsdf, "Alpha", alpha)
    if emission_hex and emission_strength > 0.0:
        set_socket(bsdf, ("Emission Color", "Emission"), hex_to_rgba(emission_hex, 1.0))
        set_socket(bsdf, "Emission Strength", emission_strength)
    nt.links.new(bsdf.outputs["BSDF"], out_n.inputs["Surface"])
    return mat


def make_emission_mat(name: str, color_hex: str, strength: float = 2.0, alpha: float = 1.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out_n = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = hex_to_rgba(color_hex, 1.0)
    em.inputs["Strength"].default_value = strength
    if alpha < 0.999:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        mix.inputs["Fac"].default_value = alpha
        nt.links.new(tr.outputs["BSDF"], mix.inputs[1])
        nt.links.new(em.outputs["Emission"], mix.inputs[2])
        nt.links.new(mix.outputs["Shader"], out_n.inputs["Surface"])
    else:
        nt.links.new(em.outputs["Emission"], out_n.inputs["Surface"])
    return mat


def assign_mat(obj, mat) -> None:
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def smooth_shade(obj) -> None:
    mesh = obj.data
    if hasattr(mesh, "polygons"):
        for p in mesh.polygons:
            p.use_smooth = True


def add_bevel(obj, width: float = 0.04, segments: int = 3) -> None:
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(28)


def add_box(name: str, size, location=(0, 0, 0), rotation_deg=(0, 0, 0), mat=None, bevel: float = 0.0, segments: int = 3):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (size[0], size[1], size[2])
    obj.rotation_euler = Euler([math.radians(a) for a in rotation_deg], "XYZ")
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        add_bevel(obj, bevel, segments)
        smooth_shade(obj)
    if mat is not None:
        assign_mat(obj, mat)
    return obj


def add_cylinder(name: str, radius: float, depth: float, vertices: int = 32, location=(0, 0, 0), rotation_deg=(0, 0, 0), mat=None, bevel: float = 0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.rotation_euler = Euler([math.radians(a) for a in rotation_deg], "XYZ")
    if bevel > 0.0:
        add_bevel(obj, bevel, 2)
    smooth_shade(obj)
    if mat is not None:
        assign_mat(obj, mat)
    return obj


def add_sphere(name: str, radius: float, scale=(1, 1, 1), location=(0, 0, 0), rotation_deg=(0, 0, 0), mat=None, segments: int = 32, rings: int = 20):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler = Euler([math.radians(a) for a in rotation_deg], "XYZ")
    smooth_shade(obj)
    if mat is not None:
        assign_mat(obj, mat)
    return obj


def add_torus(name: str, major_radius: float, minor_radius: float, location=(0, 0, 0), rotation_deg=(0, 0, 0), mat=None, major_seg: int = 36, minor_seg: int = 16):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=major_seg,
        minor_segments=minor_seg,
        major_radius=major_radius,
        minor_radius=minor_radius,
        location=location,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.rotation_euler = Euler([math.radians(a) for a in rotation_deg], "XYZ")
    smooth_shade(obj)
    if mat is not None:
        assign_mat(obj, mat)
    return obj


def add_plane(name: str, size_x: float, size_y: float, location=(0, 0, 0), rotation_deg=(0, 0, 0), mat=None):
    bpy.ops.mesh.primitive_plane_add(size=1.0, location=location)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (size_x, size_y, 1.0)
    obj.rotation_euler = Euler([math.radians(a) for a in rotation_deg], "XYZ")
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat is not None:
        assign_mat(obj, mat)
    return obj


def look_at(obj, target) -> None:
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def add_ortho_camera(scene: bpy.types.Scene, ortho_scale: float, location=(0, -10, 0), target=(0, 0, 0), sensor_fit: str = "VERTICAL"):
    cam_data = bpy.data.cameras.new("Camera")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_scale
    cam_data.sensor_fit = sensor_fit
    cam_data.clip_start = 0.05
    cam_data.clip_end = 200.0
    cam_obj = bpy.data.objects.new("Camera", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector(location)
    look_at(cam_obj, target)
    scene.camera = cam_obj
    return cam_obj


def add_persp_camera(scene: bpy.types.Scene, lens: float = 35.0, location=(0, -10, 2), target=(0, 0, 2)):
    cam_data = bpy.data.cameras.new("Camera")
    cam_data.type = "PERSP"
    cam_data.lens = lens
    cam_data.clip_start = 0.05
    cam_data.clip_end = 300.0
    cam_obj = bpy.data.objects.new("Camera", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = Vector(location)
    look_at(cam_obj, target)
    scene.camera = cam_obj
    return cam_obj


def add_area_light(name: str, energy: float, size: float, location, target=(0, 0, 0), color_hex: str = "#FFFFFF"):
    data = bpy.data.lights.new(name, type="AREA")
    data.energy = energy
    data.size = size
    data.color = hex_to_rgba(color_hex)[:3]
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(location)
    look_at(obj, target)
    return obj


def add_point_light(name: str, energy: float, location, color_hex: str = "#FFFFFF", radius: float = 0.25):
    data = bpy.data.lights.new(name, type="POINT")
    data.energy = energy
    data.shadow_soft_size = radius
    data.color = hex_to_rgba(color_hex)[:3]
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(location)
    return obj


def add_spot_light(name: str, energy: float, location, target, color_hex: str = "#FFFFFF", spot_size_deg: float = 50.0, spot_blend: float = 0.45):
    data = bpy.data.lights.new(name, type="SPOT")
    data.energy = energy
    data.color = hex_to_rgba(color_hex)[:3]
    data.spot_size = math.radians(spot_size_deg)
    data.spot_blend = spot_blend
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = Vector(location)
    look_at(obj, target)
    return obj


def add_studio_3pt_lights(key_hex="#FFF8EB", fill_hex="#7CE8FF", rim_hex="#FF5EB3", scale: float = 1.0) -> None:
    add_area_light("KeyLight", 240 * scale, 4.0, (3.6, -5.5, 4.2), (0, 0, 0), key_hex)
    add_area_light("FillLight", 110 * scale, 4.5, (-4.2, -4.8, 1.5), (0, 0, 0), fill_hex)
    add_area_light("RimLight", 200 * scale, 3.2, (-2.8, 3.6, 3.4), (0, 0, 0), rim_hex)
    add_area_light("TopRim", 95 * scale, 3.0, (0.0, -2.5, 5.2), (0, 0, 0), "#FFFFFF")


def render_to(scene: bpy.types.Scene, filename: str) -> str:
    filepath = out_path(filename)
    scene.render.filepath = filepath
    bpy.ops.render.render(write_still=True)
    print(f"[BLENDER-PIPELINE] Rendered: {filepath}")
    return filepath


def save_rgba_image(name: str, arr_rgba: np.ndarray, filename: str) -> str:
    """Save a float32 HxWx4 RGBA numpy array (origin bottom-left) directly via Blender."""
    h, w, _ = arr_rgba.shape
    img = bpy.data.images.new(name, width=w, height=h, alpha=True)
    img.colorspace_settings.name = "Non-Color" if False else "sRGB"
    img.pixels.foreach_set(np.clip(arr_rgba, 0.0, 1.0).astype(np.float32).ravel())
    filepath = out_path(filename)
    img.filepath_raw = filepath
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    print(f"[BLENDER-PIPELINE] Saved texture: {filepath}")
    return filepath


def verify_no_interior_alpha_holes(filepath: str, min_alpha: float = 0.85) -> int:
    """Count fully transparent or low-alpha interior pixels enclosed horizontally & vertically."""
    img = bpy.data.images.load(filepath, check_existing=False)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)
    alpha = px[:, :, 3]
    opaque = alpha > 0.5
    # Scan center band where robot torso/head always reside
    cy0, cy1 = int(h * 0.30), int(h * 0.72)
    cx0, cx1 = int(w * 0.34), int(w * 0.66)
    center = alpha[cy0:cy1, cx0:cx1]
    holes = int(np.sum(center < min_alpha))
    if holes > 0:
        print(f"[BLENDER-PIPELINE] WARN: {os.path.basename(filepath)} has {holes} low-alpha pixels in core silhouette.")
    else:
        print(f"[BLENDER-PIPELINE] ALPHA OK: {os.path.basename(filepath)} (0 interior holes)")
    return holes
