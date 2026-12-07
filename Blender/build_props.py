import bpy
import math
import os
from mathutils import Vector

ROOT = "/home/iron/FULLIRON-ALCHEMIST"
BLEND_PATH = os.path.join(ROOT, "Blender", "Props.blend")
RENDER_DIR = os.path.join(ROOT, "Docs", "Images", "Props")
os.makedirs(RENDER_DIR, exist_ok=True)

SCENE_NAME = "Props"
DO_RENDER = False
RENDER_RES = (1200, 800)
RENDER_SAMPLES = 40

PROP_X = {
    "Balde": -8.8,
    "PapirosCorrecao": -4.8,
    "CasePistolaVarinha": -0.2,
    "Bandeja": 4.0,
    "PoteDeGiz": 6.3,
}

FONT_PATH = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"


def srgb_to_linear(value):
    value = max(0.0, min(1.0, value))
    if value <= 0.04045:
        return value / 12.92
    return ((value + 0.055) / 1.055) ** 2.4


def hex_color(hex_value):
    hex_value = hex_value.lstrip("#")
    return tuple(srgb_to_linear(int(hex_value[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


def toon_material(name, base, shadow, mid, highlight=None):
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    shader_to_rgb = nodes.new("ShaderNodeShaderToRGB")
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = 'CONSTANT'
    elements = ramp.color_ramp.elements
    elements[0].position = 0.0
    elements[0].color = (*hex_color(shadow), 1.0)
    elements[1].position = 0.34
    elements[1].color = (*hex_color(mid), 1.0)
    high = elements.new(0.64)
    high.color = (*hex_color(base), 1.0)
    if highlight is not None:
        top = elements.new(0.86)
        top.color = (*hex_color(highlight), 1.0)
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1.0
    links.new(diffuse.outputs["BSDF"], shader_to_rgb.inputs["Shader"])
    links.new(shader_to_rgb.outputs["Color"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], emission.inputs["Color"])
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def emission_material(name, color, strength=2.0):
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Color"].default_value = (*hex_color(color), 1.0)
    emission.inputs["Strength"].default_value = strength
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def transmissive_material(name, color, alpha, roughness=0.08, transmission=0.0):
    existing = bpy.data.materials.get(name)
    if existing is not None:
        return existing
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    bsdf = next(n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs["Base Color"].default_value = (*hex_color(color), 1.0)
    bsdf.inputs["Alpha"].default_value = alpha
    bsdf.inputs["Roughness"].default_value = roughness
    if "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if hasattr(material, "surface_render_method"):
        material.surface_render_method = 'BLENDED'
    elif hasattr(material, "blend_method"):
        material.blend_method = 'BLEND'
    material.use_backface_culling = False
    return material


def create_materials():
    mats = {}
    mats["wood"] = toon_material("M_Prop_Madeira", "#6E4A2E", "#332116", "#4F3421", "#8F623D")
    mats["wood_dark"] = toon_material("M_Prop_MadeiraEscura", "#4A3120", "#24170F", "#352316", "#65452C")
    mats["wood_light"] = toon_material("M_Prop_MadeiraClara", "#8B613D", "#432B18", "#68452A", "#A77A4D")
    mats["gold"] = toon_material("M_Prop_Ouro", "#D9A83D", "#6E4D16", "#A97A24", "#F4D06A")
    mats["stone"] = toon_material("M_Prop_Pedra", "#B0ADA6", "#5E5A51", "#817B6F", "#C9C1AF")
    mats["metal"] = toon_material("M_Prop_Metal", "#9AA6AE", "#47525A", "#6E7A83", "#D6E0E6")
    mats["metal_dark"] = toon_material("M_Prop_MetalEscuro", "#5C6670", "#2E363C", "#414A52", "#8B99A3")
    mats["leather"] = toon_material("M_Prop_Couro", "#5A3B24", "#2A1B10", "#402A19", "#7A5433")
    mats["paper"] = toon_material("M_Prop_Papel", "#E9DCC0", "#A7997C", "#CBBD9E", "#F7ECD4")
    mats["paper_aged"] = toon_material("M_Prop_PapelVelho", "#CBB98F", "#8E7C58", "#AD9A72", "#E1D1A8")
    mats["ink"] = toon_material("M_Prop_Tinta", "#2A2018", "#120D09", "#1D1610", "#45382A")
    mats["glass"] = transmissive_material("M_Prop_Vidro", "#CFEFF7", 0.18, 0.05, 0.35)
    mats["water"] = transmissive_material("M_Prop_Agua", "#1E6FD0", 0.55, 0.10, 0.10)
    mats["glow"] = emission_material("M_Prop_Simbolo", "#FFD65A", 1.8)
    mats["glow_blue"] = emission_material("M_Prop_SimboloAzul", "#6ED8FF", 1.4)
    mats["text"] = emission_material("M_Prop_Texto", "#F3E4B8", 1.0)
    mats["red"] = toon_material("M_Prop_Vermelho", "#B03A2E", "#5A1B14", "#862A22", "#D65B4A")
    mats["chalk"] = toon_material("M_Prop_Giz", "#EDE9DE", "#8F8A80", "#C3BDB0", "#FAF6EB")
    mats["crystal"] = transmissive_material("M_Prop_Cristal", "#BFE7F2", 0.65, 0.08, 0.4)
    return mats


def collection(scene, name):
    for child in scene.collection.children:
        if child.name == name:
            return child
    result = bpy.data.collections.new(name)
    scene.collection.children.link(result)
    return result


def link_to(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def add_box(name, center, size, material, col, root, bevel_width=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    link_to(obj, col)
    obj.data.materials.append(material)
    if bevel_width > 0.0:
        modifier = obj.modifiers.new("Bevel", 'BEVEL')
        modifier.width = bevel_width
        modifier.segments = 1
        modifier.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    if root is not None:
        obj.parent = root
    return obj


def add_cylinder(name, radius, depth, location, material, col, root, vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                        location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    link_to(obj, col)
    obj.data.materials.append(material)
    if root is not None:
        obj.parent = root
    return obj


def add_cone(name, radius_bottom, radius_top, depth, location, material, col, root, vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius_bottom, radius2=radius_top,
                                    depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    link_to(obj, col)
    obj.data.materials.append(material)
    if root is not None:
        obj.parent = root
    return obj


def add_ico(name, radius, location, material, col, root, subdivisions=1, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=radius, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    link_to(obj, col)
    obj.data.materials.append(material)
    if root is not None:
        obj.parent = root
    return obj


def add_torus(name, major, minor, location, material, col, root, rotation=(0, 0, 0), major_segments=12, minor_segments=4):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=major_segments, minor_segments=minor_segments,
                                     location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    link_to(obj, col)
    obj.data.materials.append(material)
    if root is not None:
        obj.parent = root
    return obj


def add_beam(name, p1, p2, radius, material, col, root, vertices=8):
    a = Vector(p1)
    b = Vector(p2)
    direction = b - a
    length = direction.length
    if length < 1e-5:
        return None
    mid = (a + b) * 0.5
    obj = add_cylinder(name, radius, length, tuple(mid), material, col, root, vertices=vertices)
    obj.rotation_euler = direction.to_track_quat('Z', 'Y').to_euler()
    return obj


def add_text(name, body, location, size, material, col, root, line_spacing=0.9):
    curve = bpy.data.curves.new(name, 'FONT')
    curve.body = body
    curve.size = size
    curve.align_x = 'CENTER'
    curve.align_y = 'CENTER'
    curve.space_line = line_spacing
    curve.fill_mode = 'BOTH'
    curve.extrude = 0.001
    if os.path.exists(FONT_PATH):
        curve.font = bpy.data.fonts.load(FONT_PATH)
    obj = bpy.data.objects.new(name, curve)
    col.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (math.pi * 0.5, 0, 0)
    curve.materials.append(material)
    if root is not None:
        obj.parent = root
    return obj


def join_parts(parts, name):
    if not parts:
        return None
    bpy.ops.object.select_all(action='DESELECT')
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = name
    return result


def new_prop(scene, name, col_name):
    col = collection(scene, col_name)
    root = bpy.data.objects.new(name, None)
    root.empty_display_type = 'PLAIN_AXES'
    root.empty_display_size = 0.25
    col.objects.link(root)
    return root, col


def tri_count(root, exclude_prefix=None):
    total = 0
    for obj in root.children_recursive:
        if obj.type != 'MESH':
            continue
        if exclude_prefix and obj.name.startswith(exclude_prefix):
            continue
        obj.data.calc_loop_triangles()
        total += len(obj.data.loop_triangles)
    return total


def build_balde(scene, mats):
    root, col = new_prop(scene, "Balde", "Balde")
    parts = []

    parts.append(add_cylinder("Balde_Plataforma", 0.36, 0.09, (0, 0, 0.045),
                              mats["stone"], col, root, vertices=12))
    parts.append(add_torus("Balde_Plataforma_Aro", 0.30, 0.018, (0, 0, 0.095),
                           mats["gold"], col, root, major_segments=24, minor_segments=4))
    symbol_parts = []
    symbol_parts.append(add_torus("Simbolo_Balde_Aro", 0.21, 0.012, (0, 0, 0.101),
                                  mats["glow"], col, root, major_segments=24, minor_segments=4))
    for index in range(3):
        angle = index * math.tau / 3.0 + math.pi * 0.5
        p1 = (0, 0, 0.102)
        p2 = (math.cos(angle) * 0.18, math.sin(angle) * 0.18, 0.102)
        symbol_parts.append(add_beam(f"Simbolo_Balde_Raio_{index + 1}", p1, p2, 0.008,
                                     mats["glow"], col, root, vertices=6))
    symbol = join_parts(symbol_parts, "Simbolo_Balde")
    if symbol is not None:
        symbol.parent = root

    bucket_parts = []
    bucket_parts.append(add_cone("Balde_Corpo", 0.095, 0.13, 0.22, (0, 0, 0.205),
                                 mats["metal"], col, root, vertices=12))
    bucket_parts.append(add_cylinder("Balde_Fundo", 0.095, 0.015, (0, 0, 0.105),
                                     mats["metal_dark"], col, root, vertices=12))
    bucket_parts.append(add_torus("Balde_Borda", 0.13, 0.012, (0, 0, 0.318),
                                  mats["metal_dark"], col, root, major_segments=16, minor_segments=4))
    bucket = join_parts(bucket_parts, "Balde_Metal")
    if bucket is not None:
        bucket.parent = root

    handle_parts = []
    for index in range(4):
        a = -1.0 + index * (2.0 / 4.0)
        b = -1.0 + (index + 1) * (2.0 / 4.0)
        p1 = (a * 0.115, 0, 0.325 + math.sqrt(max(0.0, 1.0 - a * a)) * 0.09)
        p2 = (b * 0.115, 0, 0.325 + math.sqrt(max(0.0, 1.0 - b * b)) * 0.09)
        handle_parts.append(add_beam(f"Balde_Alca_{index + 1}", p1, p2, 0.008,
                                     mats["metal_dark"], col, root, vertices=6))
    handle = join_parts(handle_parts, "Balde_Alca")
    if handle is not None:
        handle.parent = root

    add_cylinder("Agua_Balde", 0.11, 0.10, (0, 0, 0.25), mats["water"], col, root, vertices=12)
    add_cylinder("Agua_Balde_Superficie", 0.112, 0.012, (0, 0, 0.323),
                 mats["water"], col, root, vertices=12)

    bucket_grab = bpy.data.objects.new("Balde_Grab", None)
    col.objects.link(bucket_grab)
    bucket_grab.parent = root
    bucket_grab.location = (0.0, 0.0, 0.10)
    bucket_grab.empty_display_type = 'PLAIN_AXES'
    bucket_grab.empty_display_size = 0.05
    for name in ("Balde_Metal", "Balde_Alca", "Agua_Balde", "Agua_Balde_Superficie"):
        part = bpy.data.objects.get(name)
        if part is None:
            continue
        world = part.matrix_world.copy()
        part.parent = bucket_grab
        part.matrix_world = world

    parts.append(add_box("Balde_Parede", (0, 0.44, 0.72),
                         (0.82, 0.06, 1.45), mats["stone"], col, root, 0.01))
    parts.append(add_box("Balde_Placa_Parede", (0, 0.40, 1.22),
                         (0.26, 0.06, 0.36), mats["metal_dark"], col, root, 0.01))
    add_cylinder("Botao_Balde", 0.055, 0.045, (0, 0.355, 1.25),
                 mats["gold"], col, root, vertices=12, rotation=(math.pi * 0.5, 0, 0))
    parts.append(add_beam("Balde_Cano_1", (0, 0.35, 1.08), (0, 0.02, 1.08),
                          0.028, mats["metal_dark"], col, root, vertices=8))
    parts.append(add_beam("Balde_Cano_2", (0, 0.02, 1.08), (0, 0.02, 0.72),
                          0.028, mats["metal_dark"], col, root, vertices=8))
    parts.append(add_cone("Balde_Bico", 0.045, 0.025, 0.08, (0, 0.02, 0.68),
                          mats["metal"], col, root, vertices=12))

    static = join_parts(parts, "Balde_Estrutura")
    if static is not None:
        static.parent = root
    print("PROP_TRIS", "Balde", tri_count(root))
    return root


def build_papiros(scene, mats):
    root, col = new_prop(scene, "PapirosCorrecao", "PapirosCorrecao")
    parts = []

    parts.append(add_box("Papiros_Fundo", (0, 0.14, 1.06), (0.62, 0.03, 0.52),
                         mats["wood_dark"], col, root, 0.008))
    parts.append(add_box("Papiros_Base", (0, 0, 0.86), (0.64, 0.30, 0.06),
                         mats["wood"], col, root, 0.008))
    parts.append(add_box("Papiros_Lado_E", (-0.30, 0, 1.08), (0.04, 0.30, 0.38),
                         mats["wood"], col, root, 0.005))
    parts.append(add_box("Papiros_Lado_D", (0.30, 0, 1.08), (0.04, 0.30, 0.38),
                         mats["wood"], col, root, 0.005))
    parts.append(add_box("Papiros_Frente", (0, -0.145, 1.06), (0.60, 0.04, 0.10),
                         mats["wood"], col, root, 0.006))
    parts.append(add_box("Papiros_Cimo", (0, 0, 1.27), (0.64, 0.30, 0.04),
                         mats["wood_dark"], col, root, 0.006))
    parts.append(add_box("Papiros_Suporte", (0, 0.16, 1.08), (0.20, 0.04, 0.16),
                         mats["metal_dark"], col, root))

    for index in range(7):
        z = 0.91 + index * 0.020
        add_box(f"Papiro_{index + 1}", (0.01 * (index % 3) - 0.01, -0.01, z),
                (0.40, 0.25, 0.018), mats["paper" if index < 5 else "paper_aged"],
                col, root, 0.002)

    top = add_box("Papiro_Superior", (0.02, -0.055, 1.065), (0.40, 0.25, 0.018),
                  mats["paper"], col, root, 0.002)
    top.rotation_euler[2] = math.radians(-8)
    rune_parts = []
    rune_parts.append(add_torus("Papiro_Simbolo_Aro", 0.075, 0.005, (0.02, -0.055, 1.077),
                                mats["ink"], col, root, major_segments=16, minor_segments=4))
    for index in range(3):
        angle = index * math.tau / 3.0 + math.pi * 0.5
        p1 = (0.02, -0.055, 1.078)
        p2 = (0.02 + math.cos(angle) * 0.065, -0.055 + math.sin(angle) * 0.065, 1.078)
        rune_parts.append(add_beam(f"Papiro_Simbolo_Raio_{index + 1}", p1, p2, 0.004,
                                   mats["ink"], col, root, vertices=6))
    rune = join_parts(rune_parts, "Simbolo_Papiro")
    if rune is not None:
        rune.parent = root

    parts.append(add_box("Papiros_Placa", (0, 0.14, 1.42), (0.82, 0.035, 0.20),
                         mats["wood_dark"], col, root, 0.008))
    parts.append(add_box("Papiros_Moldura_Topo", (0, 0.115, 1.515), (0.86, 0.02, 0.022),
                         mats["gold"], col, root))
    parts.append(add_box("Papiros_Moldura_Base", (0, 0.115, 1.325), (0.86, 0.02, 0.022),
                         mats["gold"], col, root))
    parts.append(add_box("Papiros_Moldura_E", (-0.42, 0.115, 1.42), (0.022, 0.02, 0.23),
                         mats["gold"], col, root))
    parts.append(add_box("Papiros_Moldura_D", (0.42, 0.115, 1.42), (0.022, 0.02, 0.23),
                         mats["gold"], col, root))
    add_text("Papiros_Texto",
             "USE EM CASO DE\nDESBALANCEAMENTO DO\nCAMPO ENERGÉTICO",
             (0, 0.108, 1.42), 0.030, mats["text"], col, root, 0.95)

    static = join_parts(parts, "Papiros_Estrutura")
    if static is not None:
        static.parent = root
    print("PROP_TRIS", "PapirosCorrecao", tri_count(root))
    return root


def build_case(scene, mats):
    root, col = new_prop(scene, "CasePistolaVarinha", "CasePistolaVarinha")
    parts = []

    parts.append(add_box("Case_Fundo", (0, 0.13, 1.25), (1.0, 0.04, 0.64),
                         mats["wood_dark"], col, root, 0.01))
    parts.append(add_box("Case_Base", (0, 0, 0.94), (1.02, 0.24, 0.08),
                         mats["wood"], col, root, 0.01))
    parts.append(add_box("Case_Topo", (0, 0, 1.59), (1.02, 0.24, 0.08),
                         mats["wood"], col, root, 0.01))
    for x in (-0.47, 0.47):
        for y in (-0.09, 0.09):
            parts.append(add_box(f"Case_Poste_{x}_{y}", (x, y, 1.26),
                                 (0.06, 0.06, 0.62), mats["wood"], col, root, 0.006))
    for y in (-0.10, 0.10):
        parts.append(add_box(f"Case_Trave_{y}", (0, y, 1.56),
                             (0.92, 0.045, 0.05), mats["gold"], col, root))
        parts.append(add_box(f"Case_Trave_Base_{y}", (0, y, 0.96),
                             (0.92, 0.045, 0.05), mats["gold"], col, root))

    add_box("Vidro_Frente", (0, -0.10, 1.26), (0.86, 0.015, 0.54),
            mats["glass"], col, root)
    add_box("Vidro_Tras", (0, 0.10, 1.26), (0.86, 0.015, 0.54),
            mats["glass"], col, root)
    add_box("Vidro_Lado_E", (-0.45, 0, 1.26), (0.015, 0.20, 0.54),
            mats["glass"], col, root)
    add_box("Vidro_Lado_D", (0.45, 0, 1.26), (0.015, 0.20, 0.54),
            mats["glass"], col, root)
    add_box("Vidro_Topo", (0, 0, 1.55), (0.86, 0.20, 0.015),
            mats["glass"], col, root)

    parts.append(add_box("Case_Placa", (0, 0.13, 1.76), (0.98, 0.035, 0.20),
                         mats["wood_dark"], col, root, 0.008))
    parts.append(add_box("Case_Moldura_Topo", (0, 0.105, 1.855), (1.02, 0.02, 0.022),
                         mats["gold"], col, root))
    parts.append(add_box("Case_Moldura_Base", (0, 0.105, 1.665), (1.02, 0.02, 0.022),
                         mats["gold"], col, root))
    parts.append(add_box("Case_Moldura_E", (-0.50, 0.105, 1.76), (0.022, 0.02, 0.21),
                         mats["gold"], col, root))
    parts.append(add_box("Case_Moldura_D", (0.50, 0.105, 1.76), (0.022, 0.02, 0.21),
                         mats["gold"], col, root))
    add_text("Case_Texto",
             "USE EM CASO DE\nHOMÚNUCULO RAIVOSO",
             (0, 0.098, 1.76), 0.035, mats["text"], col, root, 0.95)

    stand_parts = []
    stand_parts.append(add_box("Case_Cavalete_Base", (0, 0, 1.02), (0.42, 0.12, 0.05),
                               mats["wood"], col, root))
    stand_parts.append(add_box("Case_Cavalete_E", (-0.15, 0, 1.09), (0.04, 0.08, 0.14),
                               mats["wood_dark"], col, root))
    stand_parts.append(add_box("Case_Cavalete_D", (0.15, 0, 1.09), (0.04, 0.08, 0.14),
                               mats["wood_dark"], col, root))
    stand = join_parts(stand_parts, "Case_Cavalete")
    if stand is not None:
        stand.parent = root

    build_gun(root, col, mats)

    support_parts = []
    support_parts.append(add_box("Martelo_Suporte", (0.66, 0.13, 1.26), (0.20, 0.06, 0.34),
                                 mats["metal_dark"], col, root))
    support_parts.append(add_box("Martelo_Suporte_Gancho", (0.66, 0.09, 1.39), (0.14, 0.04, 0.04),
                                 mats["metal"], col, root))
    support = join_parts(support_parts, "Case_Martelo_Suporte")
    if support is not None:
        support.parent = root

    hammer_parts = []
    hammer_parts.append(add_beam("Martelo_Cabo", (0.66, 0.04, 1.30), (0.66, 0.04, 1.08),
                                 0.018, mats["wood"], col, root, vertices=8))
    hammer_parts.append(add_box("Martelo_Cabeca", (0.66, 0.04, 1.34), (0.22, 0.08, 0.08),
                                mats["metal"], col, root, 0.012))
    for side in (-1, 1):
        hammer_parts.append(add_box(f"Martelo_Face_{side}", (0.66 + side * 0.115, 0.04, 1.34),
                                    (0.025, 0.09, 0.09), mats["metal_dark"], col, root))
    hammer = join_parts(hammer_parts, "Martelo")
    if hammer is not None:
        hammer.parent = root

    static = join_parts(parts, "Case_Estrutura")
    if static is not None:
        static.parent = root

    case_total = 0
    for obj in root.children_recursive:
        if obj.type == 'MESH' and not obj.name.startswith("PistolaVarinha"):
            obj.data.calc_loop_triangles()
            case_total += len(obj.data.loop_triangles)
    gun_total = 0
    gun = bpy.data.objects.get("PistolaVarinha")
    if gun is not None:
        for obj in [gun] + list(gun.children_recursive):
            if obj.type == 'MESH':
                obj.data.calc_loop_triangles()
                gun_total += len(obj.data.loop_triangles)
    print("PROP_TRIS", "CasePistolaVarinha", case_total, "PistolaVarinha", gun_total)
    return root


def build_gun(parent, col, mats):
    parts = []
    parts.append(add_box("PistolaVarinha_Grip", (-0.24, 0, 1.10), (0.07, 0.055, 0.16),
                         mats["wood_dark"], col, parent, 0.012))
    parts.append(add_box("PistolaVarinha_Grip_Backstrap", (-0.205, 0, 1.10),
                         (0.025, 0.062, 0.16), mats["metal_dark"], col, parent, 0.006))
    for side in (-1, 1):
        parts.append(add_box(f"PistolaVarinha_Grip_Panel_{side}", (-0.24, side * 0.030, 1.10),
                             (0.052, 0.010, 0.125), mats["wood_light"], col, parent, 0.006))
        for groove in range(4):
            z = 1.055 + groove * 0.028
            parts.append(add_box(f"PistolaVarinha_Grip_Groove_{side}_{groove}",
                                 (-0.24, side * 0.036, z), (0.045, 0.004, 0.006),
                                 mats["gold"], col, parent))
        parts.append(add_ico(f"PistolaVarinha_Grip_Screw_{side}", 0.012,
                             (-0.24, side * 0.039, 1.035), mats["gold"], col, parent,
                             subdivisions=1, scale=(1.0, 0.45, 1.0)))
    parts.append(add_torus("PistolaVarinha_Lanyard", 0.030, 0.006, (-0.25, 0, 1.005),
                           mats["gold"], col, parent, rotation=(math.pi * 0.5, 0, 0),
                           major_segments=12, minor_segments=4))
    parts.append(add_box("PistolaVarinha_Guarda", (-0.18, 0, 1.055), (0.13, 0.05, 0.025),
                         mats["metal_dark"], col, parent, 0.004))
    parts.append(add_box("PistolaVarinha_Gatilho_Blade", (-0.155, 0, 1.073),
                         (0.012, 0.016, 0.040), mats["metal"], col, parent, 0.003))
    parts.append(add_box("PistolaVarinha_Receptor", (-0.12, 0, 1.14), (0.18, 0.07, 0.08),
                         mats["metal"], col, parent, 0.012))
    for side in (-1, 1):
        parts.append(add_box(f"PistolaVarinha_Receptor_Plate_{side}",
                             (-0.12, side * 0.038, 1.14), (0.16, 0.008, 0.065),
                             mats["metal_dark"], col, parent, 0.004))
        parts.append(add_box(f"PistolaVarinha_Receptor_Gold_{side}",
                             (-0.08, side * 0.043, 1.145), (0.07, 0.003, 0.008),
                             mats["gold"], col, parent))
        parts.append(add_ico(f"PistolaVarinha_Rivet_{side}", 0.010,
                             (-0.17, side * 0.044, 1.13), mats["gold"], col, parent,
                             subdivisions=1, scale=(1.0, 0.4, 1.0)))
    parts.append(add_box("PistolaVarinha_Top_Rail", (-0.10, 0, 1.185),
                         (0.16, 0.025, 0.012), mats["metal_dark"], col, parent, 0.003))
    parts.append(add_box("PistolaVarinha_Sight", (-0.01, 0, 1.195),
                         (0.025, 0.018, 0.018), mats["gold"], col, parent, 0.003))
    parts.append(add_box("PistolaVarinha_Hammer", (-0.215, 0, 1.188),
                         (0.035, 0.045, 0.045), mats["metal_dark"], col, parent, 0.005))
    parts.append(add_box("PistolaVarinha_Hammer_Spur", (-0.245, 0, 1.205),
                         (0.045, 0.020, 0.018), mats["metal"], col, parent, 0.004))
    parts.append(add_torus("PistolaVarinha_Guarda_Aro", 0.045, 0.007, (-0.16, 0, 1.085),
                           mats["metal_dark"], col, parent, rotation=(math.pi * 0.5, 0, 0),
                           major_segments=16, minor_segments=4))
    parts.append(add_cylinder("PistolaVarinha_Varinha", 0.020, 0.34, (0.11, 0, 1.16),
                              mats["wood_light"], col, parent, vertices=10,
                              rotation=(0, math.pi * 0.5, 0)))
    for index, x in enumerate((0.05, 0.18, 0.27)):
        parts.append(add_torus(f"PistolaVarinha_Aro_{index + 1}", 0.030, 0.007,
                               (x, 0, 1.16), mats["gold"], col, parent,
                               rotation=(0, math.pi * 0.5, 0),
                               major_segments=12, minor_segments=4))
    for index in range(3):
        angle = index * math.tau / 3.0
        parts.append(add_box(f"PistolaVarinha_Folha_{index + 1}",
                             (0.305, math.cos(angle) * 0.026, 1.16 + math.sin(angle) * 0.026),
                             (0.075, 0.010, 0.018), mats["wood_light"], col, parent, 0.004))
    parts.append(add_cone("PistolaVarinha_Ponta", 0.020, 0.055, 0.09, (0.33, 0, 1.16),
                          mats["wood_light"], col, parent, vertices=8,
                          rotation=(0, math.pi * 0.5, 0)))
    parts.append(add_torus("PistolaVarinha_Aro_Ponta", 0.040, 0.008, (0.345, 0, 1.16),
                           mats["gold"], col, parent, rotation=(0, math.pi * 0.5, 0),
                           major_segments=12, minor_segments=4))
    parts.append(add_ico("PistolaVarinha_Cristal", 0.045, (0.395, 0, 1.16),
                         mats["crystal"], col, parent, subdivisions=1, scale=(1.2, 0.8, 0.8)))
    gun = join_parts(parts, "PistolaVarinha")
    if gun is not None:
        gun.parent = parent
    return gun


def build_bandeja(scene, mats):
    root, col = new_prop(scene, "Bandeja", "Bandeja")
    parts = []
    parts.append(add_cylinder("Bandeja_Base", 0.30, 0.035, (0, 0, 0.02),
                              mats["metal"], col, root, vertices=16))
    parts.append(add_torus("Bandeja_Borda", 0.29, 0.018, (0, 0, 0.045),
                           mats["metal"], col, root, major_segments=20, minor_segments=4))
    parts.append(add_box("Bandeja_Pega_E", (-0.34, 0, 0.055), (0.10, 0.05, 0.025),
                         mats["metal"], col, root, 0.006))
    parts.append(add_box("Bandeja_Pega_D", (0.34, 0, 0.055), (0.10, 0.05, 0.025),
                         mats["metal"], col, root, 0.006))
    static = join_parts(parts, "Bandeja_Estrutura")
    if static is not None:
        static.parent = root
    print("PROP_TRIS", "Bandeja", tri_count(root))
    return root


def build_pote(scene, mats):
    root, col = new_prop(scene, "PoteDeGiz", "PoteDeGiz")
    parts = []
    parts.append(add_box("Pote_Base", (0, 0, 0.06), (0.20, 0.20, 0.12),
                         mats["wood"], col, root, 0.008))
    parts.append(add_box("Pote_Interior", (0, 0, 0.121), (0.16, 0.16, 0.015),
                         mats["wood_dark"], col, root))
    for index in range(10):
        angle = index * 1.7
        radius = 0.025 + (index % 3) * 0.035
        x = math.cos(angle) * radius
        y = math.sin(angle) * radius
        z = 0.15 + (index % 2) * 0.015
        parts.append(add_cylinder(f"Pote_Giz_{index + 1}", 0.010, 0.10,
                                  (x, y, z), mats["chalk"], col, root, vertices=4,
                                  rotation=(math.radians(18 * index), math.radians(11 * index), angle)))
    static = join_parts(parts, "PoteDeGiz_Estrutura")
    if static is not None:
        static.parent = root
    giz = add_cone("Giz", 0.018, 0.006, 0.11, (0.18, -0.10, 0.055),
                   mats["chalk"], col, root, vertices=4,
                   rotation=(math.pi * 0.5, 0, math.radians(-18)))
    giz.parent = root
    print("PROP_TRIS", "PoteDeGiz", tri_count(root))
    return root


def build_scene():
    scene = bpy.data.scenes.get(SCENE_NAME)
    if scene is None:
        scene = bpy.data.scenes.new(SCENE_NAME)
    bpy.context.window.scene = scene
    for obj in list(scene.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(scene.collection.children):
        scene.collection.children.unlink(col)
        bpy.data.collections.remove(col)
    bpy.data.orphans_purge(do_recursive=True)

    mats = create_materials()
    roots = {}
    roots["Balde"] = build_balde(scene, mats)
    roots["PapirosCorrecao"] = build_papiros(scene, mats)
    roots["CasePistolaVarinha"] = build_case(scene, mats)
    roots["Bandeja"] = build_bandeja(scene, mats)
    roots["PoteDeGiz"] = build_pote(scene, mats)

    for name, root in roots.items():
        root.location.x = PROP_X[name]

    studio = collection(scene, "Studio")
    add_box("Studio_Piso", (0, 0, -0.05), (26, 12, 0.1),
            toon_material("M_Prop_Piso", "#B4B1A9", "#5E5A51", "#817B6F"),
            studio, None)
    add_box("Studio_Fundo", (0, 4.2, 3.0), (26, 0.1, 6.0),
            toon_material("M_Prop_Fundo", "#9CA6AC", "#4C5255", "#697174"),
            studio, None)

    world = bpy.data.worlds.new("Mundo_Props")
    world.use_nodes = True
    background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
    background.inputs["Color"].default_value = (*hex_color("#B7C9D6"), 1.0)
    background.inputs["Strength"].default_value = 0.45
    scene.world = world

    def light(name, loc, energy, size, color):
        data = bpy.data.lights.new(name, 'AREA')
        data.energy = energy
        data.size = size
        data.color = color
        obj = bpy.data.objects.new(name, data)
        studio.objects.link(obj)
        obj.location = loc
        obj.rotation_euler = (Vector((0, 0, 0.9)) - obj.location).to_track_quat('-Z', 'Y').to_euler()

    light("Luz_Key", (7, -7, 8), 1400, 7, (1.0, 0.95, 0.86))
    light("Luz_Fill", (-8, -5, 5), 700, 9, (0.78, 0.88, 1.0))
    light("Luz_Rim", (0, 7, 8), 900, 6, (1.0, 0.92, 0.78))

    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = RENDER_RES[0]
    scene.render.resolution_y = RENDER_RES[1]
    scene.render.resolution_percentage = 100
    scene.render.use_freestyle = True
    view_layer = scene.view_layers[0]
    view_layer.use_freestyle = True
    freestyle = view_layer.freestyle_settings
    if len(freestyle.linesets) == 0:
        freestyle.linesets.new("Linhas")
    for lineset in freestyle.linesets:
        lineset.select_silhouette = True
        lineset.select_border = True
        lineset.select_crease = True
        lineset.linestyle.color = (0.05, 0.035, 0.025)
        lineset.linestyle.thickness = 1.8
    scene.render.line_thickness = 1.1
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'None'
    scene.eevee.taa_render_samples = RENDER_SAMPLES

    camera_data = bpy.data.cameras.new("Cam_Props")
    camera_data.lens = 50
    camera = bpy.data.objects.new("Cam_Props", camera_data)
    studio.objects.link(camera)
    scene.camera = camera

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("SAVED", BLEND_PATH)
    return scene, roots, camera


def frame_object(camera, root, factor=2.0):
    meshes = [obj for obj in root.children_recursive if obj.type == 'MESH']
    if not meshes:
        return
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    for obj in meshes:
        for corner in obj.bound_box:
            p = obj.matrix_world @ Vector(corner)
            mins.x = min(mins.x, p.x)
            mins.y = min(mins.y, p.y)
            mins.z = min(mins.z, p.z)
            maxs.x = max(maxs.x, p.x)
            maxs.y = max(maxs.y, p.y)
            maxs.z = max(maxs.z, p.z)
    center = (mins + maxs) * 0.5
    size = maxs - mins
    largest = max(size.x, size.y, size.z)
    direction = Vector((0.68, -1.0, 0.45)).normalized()
    camera.location = center + direction * largest * factor
    camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()


def render_all(scene, roots, camera):
    for name, root in roots.items():
        for other in roots.values():
            if other is root:
                continue
            other.hide_render = True
            for obj in other.children_recursive:
                obj.hide_render = True
        root.hide_render = False
        for obj in root.children_recursive:
            obj.hide_render = False
        frame_object(camera, root)
        scene.camera = camera
        scene.render.filepath = os.path.join(RENDER_DIR, f"{name}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)


scene, roots, camera = build_scene()
if DO_RENDER:
    render_all(scene, roots, camera)
