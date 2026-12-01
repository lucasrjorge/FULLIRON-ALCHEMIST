import bpy
import bmesh
import math
import os
import random
from mathutils import Vector, Euler

ROOT = "/home/iron/FULLIRON-ALCHEMIST"
BLEND_DIR = os.path.join(ROOT, "Blender")
FBX_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Components", "Models")
RENDER_DIR = os.path.join(ROOT, "Docs", "Images", "PrimaryComponents")
BLEND_PATH = os.path.join(BLEND_DIR, "PrimaryComponents.blend")

for path in (BLEND_DIR, FBX_DIR, RENDER_DIR):
    os.makedirs(path, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

components_collection = bpy.data.collections.new("Components")
presentation_collection = bpy.data.collections.new("Presentation")
scene.collection.children.link(components_collection)
scene.collection.children.link(presentation_collection)

random.seed(7)


def srgb_to_linear(value):
    if value <= 0.04045:
        return value / 12.92
    return ((value + 0.055) / 1.055) ** 2.4


def hex_rgb(hex_color):
    hex_color = hex_color.lstrip("#")
    return tuple(srgb_to_linear(int(hex_color[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


def make_material(name, hex_color, metallic=0.0, roughness=0.5, transmission=0.0,
                  alpha=1.0, emission=None, emission_strength=0.0, ior=1.45):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    color = hex_rgb(hex_color)
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["IOR"].default_value = ior
    bsdf.inputs["Alpha"].default_value = alpha
    if "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = (*hex_rgb(emission), 1.0)
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    if alpha < 1.0 or transmission > 0.0:
        mat.blend_method = 'BLEND'
        mat.use_backface_culling = False
    mat.diffuse_color = (*color, alpha)
    return mat


MAT_SULFUR = make_material("M_Sulfur", "#D2A62A", roughness=0.54)
MAT_SULFUR_CRYSTAL = make_material("M_SulfurCrystal", "#E8D26A", roughness=0.30, transmission=0.05)
MAT_SULFUR_DARK = make_material("M_SulfurInclusion", "#4A3A26", roughness=0.80)
MAT_MERCURY = make_material("M_Mercury", "#CDD2D8", metallic=1.0, roughness=0.06)
MAT_SALT = make_material("M_Salt", "#EDF1F3", roughness=0.18, transmission=0.24, ior=1.54)
MAT_SALT_EDGE = make_material("M_SaltEdge", "#DCE3EA", roughness=0.30)
MAT_DEW_LIQUID = make_material("M_DewLiquid", "#1C63C8", roughness=0.12, transmission=0.10)
MAT_GLASS = make_material("M_DewGlass", "#DDF0F5", roughness=0.06, transmission=0.85, alpha=0.28)
MAT_CORK = make_material("M_Cork", "#B5793F", roughness=0.78)
MAT_COPPER = make_material("M_Copper", "#C4713E", metallic=1.0, roughness=0.30)
MAT_LEATHER = make_material("M_Leather", "#3A2B20", roughness=0.65)
MAT_GOLD = make_material("M_Gold", "#F6C847", metallic=1.0, roughness=0.13)
MAT_SILVER = make_material("M_Silver", "#D9DDE1", metallic=1.0, roughness=0.20)
MAT_COPPER_NUGGET = make_material("M_CopperNugget", "#B5643A", metallic=1.0, roughness=0.38)
MAT_IRON = make_material("M_Iron", "#A2A8B0", metallic=1.0, roughness=0.14)
MAT_TIN = make_material("M_Tin", "#B6BBBF", metallic=0.9, roughness=0.30)
MAT_TIN_SCRATCH = make_material("M_TinScratch", "#7E8489", metallic=0.7, roughness=0.55)
MAT_LEAD = make_material("M_Lead", "#4E545E", metallic=0.9, roughness=0.38)
MAT_LEAD_ROCK = make_material("M_LeadMatrix", "#3F434A", metallic=0.35, roughness=0.75)
MAT_FLOOR = make_material("M_StudioFloor", "#2E3136", roughness=0.85)


def link(obj, collection=None):
    target = collection or components_collection
    for col in obj.users_collection:
        col.objects.unlink(obj)
    target.objects.link(obj)
    return obj


def select_only(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_transform(obj, location=True):
    select_only(obj)
    bpy.ops.object.transform_apply(location=location, rotation=True, scale=True)


def apply_modifier(obj, modifier):
    select_only(obj)
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def add_ico(subdivisions, radius, location=(0, 0, 0), rotation=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=radius,
                                          location=location, rotation=rotation)
    obj = bpy.context.object
    obj.scale = scale
    return obj


def add_uv_sphere(radius, location=(0, 0, 0), segments=32, rings=16, rotation=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius,
                                         location=location, rotation=rotation)
    obj = bpy.context.object
    obj.scale = scale
    return obj


def add_cube(size, location=(0, 0, 0), rotation=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cube_add(size=size, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.scale = scale
    return obj


def add_cylinder(radius, depth, location=(0, 0, 0), rotation=(0, 0, 0), vertices=16, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                        location=location, rotation=rotation)
    obj = bpy.context.object
    obj.scale = scale
    return obj


def add_cone(radius_top, radius_bottom, depth, location=(0, 0, 0), vertices=16, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius_bottom, radius2=radius_top,
                                    depth=depth, location=location, rotation=rotation)
    return bpy.context.object


def add_torus(major, minor, location=(0, 0, 0), rotation=(0, 0, 0), major_segments=32, minor_segments=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=major_segments, minor_segments=minor_segments,
                                     location=location, rotation=rotation)
    return bpy.context.object


def set_material(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    return obj


def bevel(obj, width, segments=1, angle=0.52):
    mod = obj.modifiers.new("Bevel", 'BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = angle
    apply_modifier(obj, mod)
    return obj


def displace(obj, strength, size=0.35, noise_depth=2, coordinates='LOCAL'):
    tex = bpy.data.textures.new(f"{obj.name}_noise", 'CLOUDS')
    tex.noise_scale = size
    tex.noise_depth = noise_depth
    mod = obj.modifiers.new("Displace", 'DISPLACE')
    mod.texture = tex
    mod.strength = strength
    mod.mid_level = 0.5
    mod.texture_coords = coordinates
    apply_modifier(obj, mod)
    return obj


def decimate(obj, ratio):
    mod = obj.modifiers.new("Decimate", 'DECIMATE')
    mod.ratio = ratio
    apply_modifier(obj, mod)
    return obj


def boolean_difference(obj, cutter):
    select_only(obj)
    mod = obj.modifiers.new("Boolean", 'BOOLEAN')
    mod.operation = 'DIFFERENCE'
    mod.solver = 'EXACT'
    mod.object = cutter
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(cutter, do_unlink=True)
    return obj


def join_objects(objects, name):
    for obj in objects:
        apply_transform(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = name
    result.data.name = name
    scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return result


def shade_flat(obj):
    select_only(obj)
    bpy.ops.object.shade_flat()
    return obj


def shade_smooth(obj, angle_degrees=35.0):
    select_only(obj)
    if hasattr(bpy.ops.object, "shade_smooth_by_angle"):
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle_degrees))
    else:
        bpy.ops.object.shade_smooth()
    return obj


def flatten_bottom(obj, min_z=0.0):
    mesh = obj.data
    for vert in mesh.vertices:
        if vert.co.z < min_z:
            vert.co.z = min_z
    mesh.update()
    return obj


def finish(obj, name, component_id, display_name, material_mode="flat"):
    obj.name = name
    obj.data.name = name
    if material_mode == "flat":
        shade_flat(obj)
    elif material_mode == "smooth":
        shade_smooth(obj)
    obj["component_id"] = component_id
    obj["display_name_pt"] = display_name
    link(obj, components_collection)
    print(f"[component] {name}: verts={len(obj.data.vertices)} tris={len(obj.data.loop_triangles) if obj.data.loop_triangles else 'n/a'}")
    obj.data.calc_loop_triangles()
    print(f"[component] {name}: verts={len(obj.data.vertices)} tris={len(obj.data.loop_triangles)}")
    return obj


def build_sulfur():
    body = add_ico(3, 0.040, location=(0, 0, 0.032), scale=(1.24, 0.98, 0.84))
    apply_transform(body)
    displace(body, 0.020, size=0.20, noise_depth=3)
    decimate(body, 0.30)
    set_material(body, MAT_SULFUR)
    flatten_bottom(body)

    wedge = add_cube(1.0, location=(0.066, -0.004, 0.034), rotation=(0.0, -0.10, 0.22),
                     scale=(0.060, 0.130, 0.100))
    apply_transform(wedge)
    boolean_difference(body, wedge)

    lobe = add_ico(2, 0.020, location=(-0.036, 0.020, 0.014), scale=(1.1, 0.9, 0.75))
    apply_transform(lobe)
    displace(lobe, 0.008, size=0.22)
    decimate(lobe, 0.55)
    set_material(lobe, MAT_SULFUR)
    flatten_bottom(lobe)

    parts = [body, lobe]

    crystal_specs = [
        (-0.024, -0.004, 0.060, 0.24, 0.10, 0.0080, 0.036),
        (-0.010, 0.010, 0.064, 0.30, -0.14, 0.0072, 0.040),
        (0.000, -0.008, 0.066, 0.18, 0.26, 0.0088, 0.032),
        (0.012, 0.012, 0.062, 0.34, 0.06, 0.0066, 0.038),
        (0.023, -0.006, 0.056, 0.28, -0.24, 0.0074, 0.030),
        (-0.030, 0.014, 0.052, 0.20, -0.30, 0.0056, 0.026),
        (0.030, 0.010, 0.048, 0.32, 0.20, 0.0050, 0.022),
        (-0.004, 0.024, 0.056, 0.36, -0.08, 0.0062, 0.024),
        (-0.018, 0.020, 0.054, 0.26, 0.24, 0.0046, 0.020),
        (0.016, 0.024, 0.052, 0.22, -0.18, 0.0044, 0.018),
    ]
    for x, y, z, rx, ry, radius, length in crystal_specs:
        crystal = add_cylinder(radius, length, location=(x, y, z),
                               rotation=(rx + random.uniform(-0.08, 0.08),
                                         ry + random.uniform(-0.08, 0.08),
                                         random.uniform(0, 6.28)),
                               vertices=6)
        apply_transform(crystal)
        set_material(crystal, MAT_SULFUR_CRYSTAL)
        parts.append(crystal)

    needle_specs = [
        (-0.018, -0.014, 0.062, 0.12, 0.10, 0.0016, 0.014),
        (-0.008, -0.002, 0.066, -0.16, 0.14, 0.0018, 0.018),
        (0.002, -0.016, 0.064, 0.08, -0.20, 0.0014, 0.016),
        (0.010, 0.004, 0.064, 0.20, 0.18, 0.0017, 0.013),
        (0.017, -0.011, 0.058, -0.10, 0.24, 0.0015, 0.017),
        (0.005, 0.017, 0.060, 0.26, -0.06, 0.0013, 0.012),
        (-0.023, 0.006, 0.056, -0.22, -0.16, 0.0016, 0.011),
        (0.023, 0.006, 0.052, 0.16, -0.26, 0.0014, 0.015),
        (-0.007, 0.024, 0.055, 0.08, 0.28, 0.0013, 0.010),
        (0.013, -0.021, 0.054, -0.28, 0.06, 0.0016, 0.014),
        (-0.020, -0.020, 0.052, 0.14, -0.14, 0.0014, 0.012),
        (0.000, 0.008, 0.074, 0.02, 0.02, 0.0017, 0.019),
    ]
    for x, y, z, rx, ry, radius, length in needle_specs:
        needle = add_cylinder(radius, length, location=(x, y, z),
                              rotation=(rx + random.uniform(-0.14, 0.14),
                                        ry + random.uniform(-0.14, 0.14),
                                        random.uniform(0, 6.28)),
                              vertices=6)
        apply_transform(needle)
        set_material(needle, MAT_SULFUR_CRYSTAL)
        parts.append(needle)

    inclusions = [
        (-0.040, 0.018, 0.038, 0.0090),
        (-0.028, 0.034, 0.042, 0.0065),
        (0.028, 0.030, 0.032, 0.0070),
        (-0.042, -0.016, 0.024, 0.0060),
        (0.030, 0.014, 0.028, 0.0052),
        (-0.018, -0.032, 0.030, 0.0055),
    ]
    for x, y, z, radius in inclusions:
        blob = add_ico(1, radius, location=(x, y, z - 0.002), scale=(1.0, 1.0, 0.55),
                       rotation=(random.uniform(0, 0.6), random.uniform(0, 0.6), random.uniform(0, 3)))
        apply_transform(blob)
        set_material(blob, MAT_SULFUR_DARK)
        parts.append(blob)

    obj = join_objects(parts, "Sulfur")
    return finish(obj, "Sulfur", "sulfur", "Enxofre", "flat")


def build_mercury():
    center = 0.040
    parts = []
    core = add_uv_sphere(0.0225, location=(0, 0, center), segments=32, rings=16)
    apply_transform(core)
    set_material(core, MAT_MERCURY)
    parts.append(core)

    ring_specs = [
        ((math.radians(6), 0, math.radians(8)), 0.0365, 4),
        ((math.radians(68), math.radians(9), math.radians(26)), 0.0365, 2),
    ]
    for spec_index, (rotation, major, ball_count) in enumerate(ring_specs):
        ring = add_torus(major, 0.0028, location=(0, 0, center), rotation=rotation,
                         major_segments=36, minor_segments=8)
        apply_transform(ring)
        set_material(ring, MAT_MERCURY)
        parts.append(ring)

        rot_matrix = Euler(rotation, 'XYZ').to_matrix()
        for ball_index in range(ball_count):
            angle = math.tau * (ball_index + spec_index * 0.35) / ball_count
            local = Vector((math.cos(angle) * major, math.sin(angle) * major, 0.0))
            position = Vector((0, 0, center)) + rot_matrix @ local
            ball = add_uv_sphere(0.0060, location=position, segments=16, rings=8)
            apply_transform(ball)
            set_material(ball, MAT_MERCURY)
            parts.append(ball)

    obj = join_objects(parts, "Mercury")
    return finish(obj, "Mercury", "mercury", "Mercúrio", "smooth")


def build_salt():
    specs = [
        (0.037, (0.000, 0.000, 0.019), (0.04, 0.02, 0.06), (1.0, 0.94, 0.92)),
        (0.027, (0.022, 0.005, 0.032), (0.10, -0.15, 0.30), (1.0, 1.0, 1.02)),
        (0.022, (-0.020, 0.009, 0.029), (-0.12, 0.18, -0.22), (1.0, 0.96, 1.05)),
        (0.016, (0.006, -0.018, 0.045), (0.22, 0.10, 0.42), (1.0, 1.0, 1.0)),
        (0.014, (-0.025, -0.017, 0.024), (0.18, -0.24, 0.12), (1.0, 0.94, 0.98)),
        (0.012, (0.017, 0.020, 0.046), (-0.20, 0.14, 0.54), (1.0, 1.0, 1.0)),
        (0.011, (-0.005, 0.026, 0.038), (0.14, -0.10, -0.38), (1.0, 0.98, 1.0)),
        (0.010, (0.028, -0.012, 0.018), (-0.26, 0.22, 0.16), (1.0, 1.0, 1.04)),
    ]
    parts = []
    for size, location, rotation, scale in specs:
        cube = add_cube(size, location=location, rotation=rotation, scale=scale)
        apply_transform(cube)
        bevel(cube, 0.0013, segments=1)
        set_material(cube, MAT_SALT)
        parts.append(cube)

    edge_cube = add_cube(0.010, location=(-0.006, -0.025, 0.009), rotation=(0.3, 0.1, 0.7))
    apply_transform(edge_cube)
    bevel(edge_cube, 0.0008, segments=1)
    set_material(edge_cube, MAT_SALT_EDGE)
    parts.append(edge_cube)

    obj = join_objects(parts, "Salt")
    return finish(obj, "Salt", "salt", "Sal", "flat")


def helix_curve(name, radius, z_start, z_end, turns, tube_radius):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.resolution_u = 4
    curve.bevel_depth = tube_radius
    curve.bevel_resolution = 1
    spline = curve.splines.new('POLY')
    steps = int(turns * 12)
    spline.points.add(steps)
    for index in range(steps + 1):
        t = index / steps
        angle = math.tau * turns * t
        spline.points[index].co = (math.cos(angle) * radius, math.sin(angle) * radius,
                                   z_start + (z_end - z_start) * t, 1.0)
    obj = bpy.data.objects.new(name, curve)
    components_collection.objects.link(obj)
    select_only(obj)
    bpy.ops.object.convert(target='MESH')
    return bpy.context.object


def build_dew():
    parts = []

    body = add_cylinder(0.0205, 0.052, location=(0, 0, 0.030), vertices=16)
    apply_transform(body)
    bevel(body, 0.0012, segments=1)
    set_material(body, MAT_GLASS)
    parts.append(body)

    foot = add_cylinder(0.0215, 0.008, location=(0, 0, 0.006), vertices=16)
    apply_transform(foot)
    bevel(foot, 0.0010, segments=1)
    set_material(foot, MAT_GLASS)
    parts.append(foot)

    shoulder = add_cone(0.0090, 0.0205, 0.016, location=(0, 0, 0.064), vertices=16)
    apply_transform(shoulder)
    set_material(shoulder, MAT_GLASS)
    parts.append(shoulder)

    neck = add_cylinder(0.0088, 0.014, location=(0, 0, 0.078), vertices=16)
    apply_transform(neck)
    set_material(neck, MAT_GLASS)
    parts.append(neck)

    lip = add_torus(0.0088, 0.0014, location=(0, 0, 0.0845), major_segments=16, minor_segments=6)
    apply_transform(lip)
    set_material(lip, MAT_GLASS)
    parts.append(lip)

    liquid = add_cylinder(0.0185, 0.046, location=(0, 0, 0.030), vertices=16)
    apply_transform(liquid)
    set_material(liquid, MAT_DEW_LIQUID)
    parts.append(liquid)

    liquid_top = add_cylinder(0.0185, 0.0012, location=(0, 0, 0.0535), vertices=16)
    apply_transform(liquid_top)
    set_material(liquid_top, MAT_DEW_LIQUID)
    parts.append(liquid_top)

    cap_ring = add_cylinder(0.0106, 0.0055, location=(0, 0, 0.0865), vertices=16)
    apply_transform(cap_ring)
    set_material(cap_ring, MAT_LEATHER)
    parts.append(cap_ring)

    collar = add_cylinder(0.0118, 0.0042, location=(0, 0, 0.0825), vertices=16)
    apply_transform(collar)
    set_material(collar, MAT_COPPER)
    parts.append(collar)

    cork = add_cone(0.0096, 0.0104, 0.013, location=(0, 0, 0.0945), vertices=12)
    apply_transform(cork)
    bevel(cork, 0.0012, segments=1)
    set_material(cork, MAT_CORK)
    parts.append(cork)

    wire = helix_curve("DewWire", 0.0225, 0.012, 0.058, 3.25, 0.0013)
    apply_transform(wire)
    set_material(wire, MAT_COPPER)
    parts.append(wire)

    tag = add_cylinder(0.0070, 0.0016, location=(-0.0235, -0.0030, 0.046),
                       rotation=(math.radians(90), 0, math.radians(8)), vertices=12)
    apply_transform(tag)
    set_material(tag, MAT_COPPER)
    parts.append(tag)

    obj = join_objects(parts, "Dew")
    return finish(obj, "Dew", "dew", "Orvalho", "flat")


def build_gold():
    center = 0.040
    parts = []
    core = add_uv_sphere(0.0225, location=(0, 0, center), segments=32, rings=16)
    apply_transform(core)
    set_material(core, MAT_GOLD)
    parts.append(core)

    rings = [
        (0.0, 0.0, 0.0),
        (math.radians(72), 0.0, math.radians(18)),
        (math.radians(38), math.radians(64), math.radians(-14)),
    ]
    for rotation in rings:
        ring = add_torus(0.0355, 0.0026, location=(0, 0, center), rotation=rotation,
                         major_segments=36, minor_segments=8)
        apply_transform(ring)
        set_material(ring, MAT_GOLD)
        parts.append(ring)

    obj = join_objects(parts, "Gold")
    return finish(obj, "Gold", "gold", "Ouro", "smooth")


def build_silver():
    body = add_cube(1.0, location=(0, 0, 0.011), scale=(0.062, 0.034, 0.022))
    apply_transform(body)
    mesh = body.data
    for vert in mesh.vertices:
        if vert.co.z > 0.020:
            vert.co.x *= 0.84
            vert.co.y *= 0.86
    bevel(body, 0.0026, segments=2, angle=0.35)
    set_material(body, MAT_SILVER)

    dent = add_uv_sphere(0.0075, location=(0.017, 0.001, 0.0238), segments=16, rings=8,
                         scale=(1.2, 1.0, 0.35))
    apply_transform(dent)
    boolean_difference(body, dent)

    shade_smooth(body, 30.0)
    obj = finish(body, "Silver", "silver", "Prata", "smooth")
    return obj


def build_copper():
    parts = []
    lobes = [
        ((0.000, 0.000, 0.026), 0.030, (1.15, 0.85, 0.80), 0.0),
        ((-0.022, 0.006, 0.024), 0.020, (1.0, 0.9, 1.0), 1.2),
        ((0.024, -0.004, 0.030), 0.018, (0.9, 1.0, 0.95), 2.4),
        ((0.008, 0.020, 0.022), 0.016, (1.0, 0.9, 0.9), 3.1),
    ]
    for location, radius, scale, seed in lobes:
        random.seed(11 + int(seed * 10))
        lobe = add_ico(2, radius, location=location, scale=scale)
        apply_transform(lobe)
        displace(lobe, 0.008, size=0.25)
        decimate(lobe, 0.65)
        set_material(lobe, MAT_COPPER_NUGGET)
        parts.append(lobe)

    random.seed(23)
    for index in range(26):
        theta = random.uniform(0, math.tau)
        phi = random.uniform(-0.2, 1.2)
        radius = random.uniform(0.021, 0.040)
        x = math.cos(theta) * math.cos(phi) * radius
        y = math.sin(theta) * math.cos(phi) * radius * 0.75
        z = 0.026 + math.sin(phi) * radius * 0.65
        size = random.uniform(0.0030, 0.0080)
        bubble = add_ico(1, size, location=(x, y, z),
                         rotation=(random.uniform(0, 3.1), random.uniform(0, 3.1), random.uniform(0, 3.1)))
        apply_transform(bubble)
        set_material(bubble, MAT_COPPER_NUGGET)
        parts.append(bubble)

    obj = join_objects(parts, "Copper")
    flatten_bottom(obj)
    return finish(obj, "Copper", "copper", "Cobre", "flat")


def build_iron():
    ball = add_uv_sphere(0.030, location=(0, 0, 0.030), segments=32, rings=16)
    apply_transform(ball)
    set_material(ball, MAT_IRON)

    cutters = []
    for axis, rotation in (
        ('X', (0, math.radians(90), 0)),
        ('Y', (math.radians(90), 0, 0)),
    ):
        for sign in (-1, 1):
            offset = 0.040 * sign
            location = (offset, 0, 0.030) if axis == 'X' else (0, offset, 0.030)
            cutter = add_cylinder(0.0175, 0.060, location=location, rotation=rotation, vertices=24)
            apply_transform(cutter)
            bevel(cutter, 0.0014, segments=2, angle=0.45)
            cutters.append(cutter)

    for sign in (-1, 1):
        cutter = add_cylinder(0.0050, 0.060, location=(0, 0, 0.030 + 0.040 * sign), vertices=16)
        apply_transform(cutter)
        bevel(cutter, 0.0008, segments=2, angle=0.45)
        cutters.append(cutter)

    for cutter in cutters:
        boolean_difference(ball, cutter)

    mesh = ball.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00002)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    shade_smooth(ball, 32.0)
    return finish(ball, "Iron", "iron", "Ferro", "smooth")


def build_tin():
    half = 0.028
    height = 0.052
    body = add_cube(1.0, location=(0, 0, height * 0.5), scale=(half * 2, half * 2, height))
    apply_transform(body)
    mesh = body.data
    random.seed(31)
    for vert in mesh.vertices:
        vert.co.x += random.uniform(-0.0005, 0.0005)
        vert.co.y += random.uniform(-0.0005, 0.0005)
        vert.co.z += random.uniform(-0.0005, 0.0005)

    groove_specs = [
        ((0.002, -0.004, height), (0.0, 0.0, 0.30), (0.028, 0.0012, 0.0016)),
        ((-0.006, 0.009, height), (0.0, 0.0, -0.46), (0.021, 0.0011, 0.0016)),
        ((0.009, 0.014, height), (0.0, 0.0, 0.85), (0.016, 0.0010, 0.0016)),
        ((-0.012, -0.010, height), (0.0, 0.0, 0.10), (0.019, 0.0010, 0.0016)),
        ((0.014, -half, 0.030), (0.0, math.radians(16), 0.0), (0.024, 0.0012, 0.0016)),
        ((-0.015, -half, 0.013), (0.0, math.radians(-11), 0.0), (0.020, 0.0011, 0.0016)),
        ((-0.007, -half, 0.042), (0.0, math.radians(22), 0.0), (0.014, 0.0010, 0.0016)),
        ((half, 0.010, 0.024), (math.radians(8), math.radians(90), 0.0), (0.018, 0.0011, 0.0016)),
    ]
    for location, rotation, scale in groove_specs:
        cutter = add_cube(1.0, location=location, rotation=rotation, scale=scale)
        apply_transform(cutter)
        boolean_difference(body, cutter)

    bevel(body, 0.0025, segments=2, angle=0.5)
    set_material(body, MAT_TIN)
    shade_flat(body)
    obj = finish(body, "Tin", "tin", "Estanho", "flat")
    return obj


def build_lead():
    base = add_ico(2, 0.036, location=(0, 0, 0.016), scale=(1.25, 1.0, 0.48))
    apply_transform(base)
    displace(base, 0.010, size=0.28)
    decimate(base, 0.7)
    set_material(base, MAT_LEAD_ROCK)
    flatten_bottom(base)
    parts = [base]

    crystals = [
        (0.033, (0.000, 0.000, 0.040), (0.05, 0.04, -0.06), (1.0, 0.98, 0.95)),
        (0.026, (-0.020, 0.006, 0.036), (0.08, -0.10, 0.35), (1.0, 0.9, 1.0)),
        (0.021, (0.020, -0.010, 0.032), (-0.12, 0.16, 0.52), (1.0, 1.05, 0.95)),
        (0.017, (0.006, 0.016, 0.049), (0.22, 0.08, 0.18), (1.0, 1.0, 1.0)),
        (0.014, (-0.014, -0.014, 0.026), (-0.15, 0.22, -0.32), (1.0, 0.95, 1.05)),
        (0.011, (-0.002, 0.024, 0.034), (0.30, -0.12, 0.64), (1.0, 1.0, 1.0)),
    ]
    for size, location, rotation, scale in crystals:
        crystal = add_cube(size, location=location, rotation=rotation, scale=scale)
        apply_transform(crystal)
        bevel(crystal, 0.0009, segments=1)
        set_material(crystal, MAT_LEAD)
        parts.append(crystal)

    random.seed(41)
    for index in range(9):
        angle = random.uniform(0, math.tau)
        distance = random.uniform(0.030, 0.044)
        size = random.uniform(0.005, 0.010)
        crystal = add_cube(size, location=(math.cos(angle) * distance, math.sin(angle) * distance * 0.8,
                                           random.uniform(0.006, 0.018)),
                           rotation=(random.uniform(0, 1.5), random.uniform(0, 1.5), random.uniform(0, 1.5)))
        apply_transform(crystal)
        bevel(crystal, 0.0006, segments=1)
        set_material(crystal, MAT_LEAD)
        parts.append(crystal)

    obj = join_objects(parts, "Lead")
    return finish(obj, "Lead", "lead", "Chumbo", "flat")


builders = [
    build_sulfur,
    build_mercury,
    build_salt,
    build_dew,
    build_gold,
    build_silver,
    build_copper,
    build_iron,
    build_tin,
    build_lead,
]

objects = [builder() for builder in builders]
for obj in objects:
    obj.data.calc_loop_triangles()

layout = [
    ("Sulfur", -0.36, -0.090),
    ("Mercury", -0.18, -0.090),
    ("Salt", 0.00, -0.090),
    ("Dew", 0.18, -0.090),
    ("Gold", 0.36, -0.090),
    ("Silver", -0.36, 0.100),
    ("Copper", -0.18, 0.100),
    ("Iron", 0.00, 0.100),
    ("Tin", 0.18, 0.100),
    ("Lead", 0.36, 0.100),
]
object_by_name = {obj.name: obj for obj in objects}
for name, x, y in layout:
    obj = object_by_name[name]
    obj.location = (x, y, 0.0)

floor = add_cube(1.0, location=(0, 0, -0.004), scale=(3.2, 1.6, 0.008))
apply_transform(floor)
set_material(floor, MAT_FLOOR)
floor.name = "StudioFloor"
link(floor, presentation_collection)

backdrop = add_cube(1.0, location=(0, 0.760, 2.000), scale=(3.2, 0.02, 4.0))
apply_transform(backdrop)
set_material(backdrop, MAT_FLOOR)
backdrop.name = "StudioBackdrop"
link(backdrop, presentation_collection)

world = bpy.data.worlds.new("StudioWorld")
world.use_nodes = True
background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
background.inputs["Color"].default_value = (0.045, 0.050, 0.060, 1.0)
background.inputs["Strength"].default_value = 0.7
scene.world = world


def add_area_light(name, location, energy, size, color=(1.0, 1.0, 1.0), rotation=None):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy = energy
    data.size = size
    data.color = color
    obj = bpy.data.objects.new(name, data)
    obj.location = location
    presentation_collection.objects.link(obj)
    direction = Vector((0, 0, 0.03)) - obj.location
    obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return obj


add_area_light("KeyLight", (0.55, -0.70, 0.90), 30.0, 0.60, (1.0, 0.96, 0.90))
add_area_light("FillLight", (-0.75, -0.40, 0.55), 14.0, 0.80, (0.82, 0.89, 1.0))
add_area_light("RimLight", (-0.20, 0.70, 0.70), 20.0, 0.50, (0.95, 0.97, 1.0))
add_area_light("TopLight", (0.0, 0.0, 1.10), 14.0, 0.90, (1.0, 1.0, 1.0))

camera_data = bpy.data.cameras.new("OverviewCamera")
camera_data.lens = 46
camera = bpy.data.objects.new("OverviewCamera", camera_data)
camera.location = (0.0, -1.25, 0.80)
presentation_collection.objects.link(camera)
target = Vector((0.0, 0.020, 0.045))
camera.rotation_euler = (target - camera.location).to_track_quat('-Z', 'Y').to_euler()
scene.camera = camera

scene.render.engine = 'CYCLES'
scene.cycles.device = 'GPU'
scene.cycles.samples = 96
scene.cycles.use_denoising = True
scene.render.resolution_x = 1800
scene.render.resolution_y = 1000
scene.render.film_transparent = False
scene.view_settings.look = 'AgX - Medium High Contrast'

bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
print("[saved blend]", BLEND_PATH)

scene.render.filepath = os.path.join(RENDER_DIR, "primary_components_overview.png")
bpy.ops.render.render(write_still=True)
print("[render]", scene.render.filepath)

item_camera_data = bpy.data.cameras.new("ItemCamera")
item_camera_data.lens = 62
item_camera = bpy.data.objects.new("ItemCamera", item_camera_data)
presentation_collection.objects.link(item_camera)

scene.render.resolution_x = 720
scene.render.resolution_y = 720
scene.cycles.samples = 64

for name, _x, _y in layout:
    obj = object_by_name[name]
    for other in objects:
        other.hide_render = other is not obj
    obj.data.calc_loop_triangles()
    center = sum((Vector(corner) for corner in obj.bound_box), Vector()) / 8.0
    center = obj.matrix_world @ center
    dimensions = obj.dimensions
    largest = max(dimensions.x, dimensions.y, dimensions.z)
    distance = largest * 2.9
    direction = Vector((0.80, -1.0, 0.85)).normalized()
    item_camera.location = center + direction * distance
    item_camera.rotation_euler = (center - item_camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = item_camera
    scene.render.filepath = os.path.join(RENDER_DIR, f"{name.lower()}.png")
    bpy.ops.render.render(write_still=True)
    print("[render item]", name, scene.render.filepath)

for other in objects:
    other.hide_render = False

scene.camera = camera
bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

for name, x, y in layout:
    obj = object_by_name[name]
    saved_location = obj.location.copy()
    obj.location = (0, 0, 0)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    filepath = os.path.join(FBX_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        object_types={'MESH'},
        apply_scale_options='FBX_SCALE_NONE',
        apply_unit_scale=True,
        axis_forward='-Z',
        axis_up='Y',
        mesh_smooth_type='FACE',
        use_mesh_modifiers=True,
        bake_anim=False,
        path_mode='AUTO',
    )
    obj.location = saved_location
    print("[fbx]", filepath)

print("[done]")
