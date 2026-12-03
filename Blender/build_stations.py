import bpy
import math
import os
from mathutils import Vector

ROOT = "/home/iron/FULLIRON-ALCHEMIST"
BLEND_PATH = os.path.join(ROOT, "Blender", "Stations.blend")
RENDER_DIR = os.path.join(ROOT, "Docs", "Images", "Stations")
os.makedirs(RENDER_DIR, exist_ok=True)

SCENE_NAME = "Stations"
DO_RENDER = False
RENDER_RES = (1200, 800)
RENDER_SAMPLES = 40

STATION_X = {
    "Estante": -12.5,
    "MesaDoSimbolo": -7.0,
    "CalcinationStation": -0.8,
    "DissolutioStation": 5.2,
    "SublimationTable": 11.0,
}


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
    materials = {}
    materials["wood"] = toon_material("M_Est_Madeira", "#6E4A2E", "#332116", "#4F3421", "#8F623D")
    materials["wood_dark"] = toon_material("M_Est_MadeiraEscura", "#4A3120", "#24170F", "#352316", "#65452C")
    materials["gold"] = toon_material("M_Est_Ouro", "#D9A83D", "#6E4D16", "#A97A24", "#F4D06A")
    materials["stone"] = toon_material("M_Est_Pedra", "#B0ADA6", "#5E5A51", "#817B6F", "#C9C1AF")
    materials["stone_dark"] = toon_material("M_Est_PedraEscura", "#807C74", "#3E3B35", "#57534B", "#918A7C")
    materials["metal"] = toon_material("M_Est_Metal", "#9AA6AE", "#47525A", "#6E7A83", "#D6E0E6")
    materials["metal_dark"] = toon_material("M_Est_MetalEscuro", "#5C6670", "#2E363C", "#414A52", "#8B99A3")
    materials["leather"] = toon_material("M_Est_Couro", "#5A3B24", "#2A1B10", "#402A19", "#7A5433")
    materials["parchment"] = toon_material("M_Est_Pergaminho", "#E8D9B8", "#A89B7F", "#C9BB9A", "#F5EACD")
    materials["glass"] = transmissive_material("M_Est_Vidro", "#CFEFF7", 0.22, 0.05, 0.35)
    materials["water"] = transmissive_material("M_Est_Agua", "#1E6FD0", 0.55, 0.10, 0.10)
    materials["fire"] = emission_material("M_Est_Fogo", "#FF8A2A", 2.2)
    materials["glow"] = emission_material("M_Est_Brasa", "#FFB347", 1.4)
    materials["red"] = toon_material("M_Est_Vermelho", "#B03A2E", "#5A1B14", "#862A22", "#D65B4A")
    materials["blue"] = toon_material("M_Est_Azul", "#2E6FB0", "#153A60", "#22548A", "#5B9BD5")
    materials["crystal"] = transmissive_material("M_Est_Cristal", "#BFE7F2", 0.65, 0.05, 0.4)
    materials["chalk_white"] = toon_material("M_Est_GizBranco", "#E7E3D8", "#8D887B", "#BBB5A7", "#F7F3E8")
    materials["chalk_red"] = toon_material("M_Est_GizVermelho", "#B5473B", "#5A1F19", "#8A3128", "#D86A5C")
    materials["chalk_blue"] = toon_material("M_Est_GizAzul", "#3B6FA8", "#193653", "#2A537E", "#6093C8")
    materials["chalk_green"] = toon_material("M_Est_GizVerde", "#4F8A4A", "#244420", "#3A6836", "#74AE6B")
    materials["chalk_yellow"] = toon_material("M_Est_GizAmarelo", "#D8B542", "#6F5A17", "#A98826", "#F0D46A")
    return materials


def station_collection(scene, name):
    existing = bpy.data.collections.get(name)
    if existing is not None:
        return existing
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)
    return collection


def link_to_collection(obj, collection):
    for col in list(obj.users_collection):
        col.objects.unlink(obj)
    collection.objects.link(obj)


def parent_to(obj, root):
    obj.parent = root
    return obj


def add_box(name, center, size, material, collection, root, bevel_width=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    link_to_collection(obj, collection)
    obj.data.materials.append(material)
    if bevel_width > 0.0:
        modifier = obj.modifiers.new("Bevel", 'BEVEL')
        modifier.width = bevel_width
        modifier.segments = 1
        modifier.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    parent_to(obj, root)
    return obj


def add_cylinder(name, radius, depth, location, material, collection, root, vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                        location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    link_to_collection(obj, collection)
    obj.data.materials.append(material)
    parent_to(obj, root)
    return obj


def add_cone(name, radius_bottom, radius_top, depth, location, material, collection, root, vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius_bottom, radius2=radius_top,
                                    depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    link_to_collection(obj, collection)
    obj.data.materials.append(material)
    parent_to(obj, root)
    return obj


def add_ico(name, radius, location, material, collection, root, subdivisions=1, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=radius, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    link_to_collection(obj, collection)
    obj.data.materials.append(material)
    parent_to(obj, root)
    return obj


def add_torus(name, major, minor, location, material, collection, root, rotation=(0, 0, 0), major_segments=12, minor_segments=4):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=major_segments, minor_segments=minor_segments,
                                     location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    link_to_collection(obj, collection)
    obj.data.materials.append(material)
    parent_to(obj, root)
    return obj


def add_beam(name, p1, p2, radius, material, collection, root, vertices=8):
    p1 = Vector(p1)
    p2 = Vector(p2)
    direction = p2 - p1
    length = direction.length
    mid = (p1 + p2) * 0.5
    obj = add_cylinder(name, radius, length, tuple(mid), material, collection, root, vertices=vertices)
    obj.rotation_euler = direction.to_track_quat('Z', 'Y').to_euler()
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


def add_pivot(name, location, col, root):
    pivot = bpy.data.objects.new(name, None)
    col.objects.link(pivot)
    pivot.empty_display_type = 'PLAIN_AXES'
    pivot.empty_display_size = 0.08
    pivot.location = location
    if root is not None:
        pivot.parent = root
    return pivot


def set_origin(obj, location):
    if obj is None:
        return
    bpy.context.scene.cursor.location = location
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')


def attach_to_pivot(obj, pivot):
    if obj is None or pivot is None:
        return obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    pivot.select_set(True)
    bpy.context.view_layer.objects.active = pivot
    bpy.ops.object.parent_set(type='OBJECT', keep_transform=True)
    return obj


def new_station(scene, name, collection_name):
    collection = station_collection(scene, collection_name)
    root = bpy.data.objects.new(name, None)
    root.empty_display_type = 'PLAIN_AXES'
    root.empty_display_size = 0.4
    collection.objects.link(root)
    return root, collection


def station_tris(root):
    total = 0
    for obj in root.children_recursive:
        if obj.type == 'MESH':
            obj.data.calc_loop_triangles()
            total += len(obj.data.loop_triangles)
    return total


def build_estante(scene, mats):
    root, collection = new_station(scene, "Estante", "Estante")
    parts = []

    width = 2.4
    depth = 0.46
    height = 1.7
    half = width * 0.5
    back_y = depth * 0.5

    parts.append(add_box("Estante_Lateral_E", (-half + 0.03, 0, height * 0.5),
                         (0.06, depth, height), mats["wood_dark"], collection, root, 0.01))
    parts.append(add_box("Estante_Lateral_D", (half - 0.03, 0, height * 0.5),
                         (0.06, depth, height), mats["wood_dark"], collection, root, 0.01))
    parts.append(add_box("Estante_Fundo", (0, back_y - 0.015, height * 0.5),
                         (width - 0.08, 0.03, height - 0.06), mats["wood_dark"], collection, root))
    parts.append(add_box("Estante_Topo", (0, 0, height - 0.035),
                         (width, depth, 0.07), mats["wood"], collection, root, 0.008))
    parts.append(add_box("Estante_Base", (0, 0, 0.06),
                         (width, depth, 0.12), mats["wood"], collection, root, 0.008))
    parts.append(add_box("Estante_Rodape", (0, -0.01, 0.015),
                         (width - 0.16, depth - 0.05, 0.04), mats["wood_dark"], collection, root))

    shelf_z = [0.30, 0.56, 0.82, 1.08, 1.34]
    for index, z in enumerate(shelf_z):
        parts.append(add_box(f"Estante_Prateleira_{index + 1}", (0, 0, z),
                             (width - 0.12, depth - 0.06, 0.045), mats["wood"], collection, root, 0.006))
        parts.append(add_box(f"Estante_Fio_{index + 1}", (0, -depth * 0.5 + 0.025, z + 0.032),
                             (width - 0.10, 0.018, 0.022), mats["gold"], collection, root))
        for socket_index, x in enumerate((-0.66, 0.0, 0.66)):
            parts.append(add_cylinder(f"Estante_Encaixe_{index + 1}_{socket_index + 1}",
                                      0.115, 0.012, (x, -0.01, z + 0.03), mats["wood_dark"],
                                      collection, root, vertices=12))
            parts.append(add_torus(f"Estante_Aro_{index + 1}_{socket_index + 1}",
                                   0.115, 0.010, (x, -0.01, z + 0.038), mats["gold"],
                                   collection, root, major_segments=12, minor_segments=4))

        add_cylinder(f"Botao_Fileira_{index + 1}", 0.045, 0.035,
                     (1.02, -depth * 0.5 - 0.02, z + 0.10), mats["gold"],
                     collection, root, vertices=12, rotation=(math.pi * 0.5, 0, 0))
        parts.append(add_box(f"Estante_Suporte_Botao_{index + 1}",
                             (1.02, -depth * 0.5 + 0.035, z + 0.10),
                             (0.12, 0.08, 0.10), mats["wood"], collection, root))

    for index, x in enumerate((-0.98, 0.98)):
        parts.append(add_box(f"Estante_Fio_Lateral_{index + 1}", (x, -depth * 0.5 + 0.005, height * 0.5),
                             (0.018, 0.016, height - 0.14), mats["gold"], collection, root))

    parts.append(add_torus("Estante_Medalhao_Topo", 0.29, 0.018, (0, 0, height + 0.008),
                           mats["gold"], collection, root, major_segments=24, minor_segments=4))
    for index in range(8):
        angle = index * math.pi / 4.0
        p1 = (math.cos(angle) * 0.08, math.sin(angle) * 0.08, height + 0.008)
        p2 = (math.cos(angle) * 0.27, math.sin(angle) * 0.27, height + 0.008)
        parts.append(add_beam(f"Estante_Raio_{index + 1}", p1, p2, 0.012,
                              mats["gold"], collection, root, vertices=6))
    parts.append(add_cylinder("Estante_Medalhao_Centro", 0.07, 0.018,
                              (0, 0, height + 0.012), mats["gold"], collection, root, vertices=12))

    static = join_parts(parts, "Estante_Estrutura")
    if static is not None:
        static.parent = root
    print("STATION_TRIS", "Estante", station_tris(root))
    return root


def build_mesa(scene, mats):
    root, collection = new_station(scene, "MesaDoSimbolo", "MesaDoSimbolo")
    static_parts = []

    width = 4.9
    depth = 1.0
    top = 0.92
    static_parts.append(add_box("Mesa_Tampo", (0, 0, top - 0.04),
                                (width, depth, 0.08), mats["wood"], collection, root, 0.012))
    static_parts.append(add_box("Mesa_Fio_Frente", (0, -depth * 0.5 + 0.028, top + 0.006),
                                (width - 0.04, 0.045, 0.035), mats["gold"], collection, root))
    static_parts.append(add_box("Mesa_Fio_Tras", (0, depth * 0.5 - 0.028, top + 0.006),
                                (width - 0.04, 0.045, 0.035), mats["gold"], collection, root))

    for index, x in enumerate((-2.0, 2.0)):
        for side, y in enumerate((-0.36, 0.36)):
            static_parts.append(add_box(f"Mesa_Pe_{index + 1}_{side + 1}", (x, y, top * 0.5),
                                        (0.14, 0.14, top - 0.08), mats["wood_dark"],
                                        collection, root, 0.01))
    static_parts.append(add_box("Mesa_Trave_Frente", (0, -0.32, 0.30),
                                (width - 0.25, 0.08, 0.10), mats["wood_dark"], collection, root))
    static_parts.append(add_box("Mesa_Trave_Tras", (0, 0.32, 0.30),
                                (width - 0.25, 0.08, 0.10), mats["wood_dark"], collection, root))
    static_parts.append(add_box("Mesa_Trave_Centro", (0, 0, 0.42),
                                (width - 0.3, 0.12, 0.08), mats["wood"], collection, root))

    for index, x in enumerate((-1.65, -0.55, 0.55, 1.65)):
        static_parts.append(add_box(f"Mesa_Junta_{index + 1}", (x, 0, top + 0.002),
                                    (0.018, depth - 0.1, 0.004), mats["wood_dark"], collection, root))

    static_parts.append(add_box("Mesa_Pergaminho_Base", (0.0, -0.02, top + 0.012),
                                (1.75, 0.95, 0.012), mats["wood_dark"], collection, root))
    parchment = add_box("Pergaminho", (0.0, -0.02, top + 0.024),
                        (1.6, 0.86, 0.012), mats["parchment"], collection, root, 0.003)
    parchment.parent = root

    anchors = []
    for index, (x, y) in enumerate(((-1.0, -0.44), (1.0, -0.44), (-1.0, 0.44), (1.0, 0.44))):
        anchors.append(add_cylinder(f"Ancora_{index + 1}", 0.105, 0.025,
                                    (x, y, top + 0.03), mats["metal"], collection, root, vertices=12))
        anchors.append(add_torus(f"Ancora_Aro_{index + 1}", 0.105, 0.012,
                                 (x, y, top + 0.045), mats["gold"], collection, root,
                                 major_segments=12, minor_segments=4))
        anchors.append(add_ico(f"Ancora_Gema_{index + 1}", 0.045,
                               (x, y, top + 0.055), mats["gold"], collection, root, subdivisions=1,
                               scale=(1.0, 1.0, 0.5)))

    basket_parts = []
    basket = add_box("CestaDeGizes_Base", (-1.35, -0.05, top + 0.09),
                     (0.38, 0.28, 0.16), mats["wood_dark"], collection, root, 0.01)
    basket_parts.append(basket)
    for index in range(12):
        angle = index * math.pi / 6.0
        x = -1.35 + math.cos(angle) * 0.19
        y = -0.05 + math.sin(angle) * 0.14
        basket_parts.append(add_box(f"Cesta_Ripa_{index + 1}", (x, y, top + 0.11),
                                    (0.018, 0.018, 0.18), mats["wood"], collection, root))
    basket_parts.append(add_torus("Cesta_Borda", 0.19, 0.014, (-1.35, -0.05, top + 0.19),
                                  mats["wood"], collection, root, major_segments=16, minor_segments=4,
                                  rotation=(0, 0, 0)))
    basket_static = join_parts(basket_parts, "CestaDeGizes")
    if basket_static is not None:
        basket_static.parent = root

    chalk_materials = [mats["chalk_white"], mats["chalk_red"], mats["chalk_blue"],
                       mats["chalk_green"], mats["chalk_yellow"]]
    for index in range(6):
        angle = index * 1.05
        x = -1.35 + math.cos(angle) * 0.10
        y = -0.05 + math.sin(angle) * 0.07
        chalk = add_cylinder(f"Giz_{index + 1}", 0.016, 0.15, (x, y, top + 0.22),
                             chalk_materials[index % len(chalk_materials)], collection, root,
                             vertices=6, rotation=(math.radians(72 + index * 7), math.radians(18 * index), angle))
        chalk.parent = root

    book_parts = []
    book_parts.append(add_box("Grimorio_Capa", (2.05, 0, top + 0.055),
                              (0.38, 0.28, 0.055), mats["leather"], collection, root, 0.01))
    book_parts.append(add_box("Grimorio_Paginas", (2.05, 0, top + 0.085),
                              (0.34, 0.25, 0.06), mats["parchment"], collection, root))
    book_parts.append(add_box("Grimorio_Capa_Topo", (2.05, 0, top + 0.12),
                              (0.38, 0.28, 0.03), mats["leather"], collection, root, 0.008))
    book_parts.append(add_box("Grimorio_Fecho", (1.88, -0.15, top + 0.07),
                              (0.05, 0.06, 0.08), mats["gold"], collection, root))
    book = join_parts(book_parts, "Grimorio")
    if book is not None:
        book.parent = root

    tray_parts = []
    tray_parts.append(add_cylinder("Bandeja_Base", 0.30, 0.035, (-2.12, 0.06, top + 0.04),
                                   mats["metal"], collection, root, vertices=12))
    tray_parts.append(add_torus("Bandeja_Borda", 0.29, 0.022, (-2.12, 0.06, top + 0.06),
                                mats["metal"], collection, root, major_segments=12, minor_segments=4))
    tray_parts.append(add_box("Bandeja_Pega_1", (-2.42, 0.06, top + 0.075),
                              (0.10, 0.05, 0.025), mats["metal"], collection, root))
    tray_parts.append(add_box("Bandeja_Pega_2", (-1.82, 0.06, top + 0.075),
                              (0.10, 0.05, 0.025), mats["metal"], collection, root))
    tray = join_parts(tray_parts, "Bandeja")
    if tray is not None:
        tray.parent = root

    static = join_parts(static_parts + anchors, "Mesa_Estrutura")
    if static is not None:
        static.parent = root
    print("STATION_TRIS", "MesaDoSimbolo", station_tris(root))
    return root


def add_earth_symbol(name, center, size, material, collection, root):
    x, y, z = center
    parts = []
    p1 = (x - size, y, z)
    p2 = (x + size, y, z)
    p3 = (x, y, z + size * 0.9)
    parts.append(add_beam(name + "_Tri1", p1, p2, 0.018, material, collection, root, vertices=6))
    parts.append(add_beam(name + "_Tri2", p2, p3, 0.018, material, collection, root, vertices=6))
    parts.append(add_beam(name + "_Tri3", p3, p1, 0.018, material, collection, root, vertices=6))
    parts.append(add_beam(name + "_Line", (x - size * 0.7, y, z + size * 0.35),
                          (x + size * 0.7, y, z + size * 0.35), 0.016, material, collection, root, vertices=6))
    return join_parts(parts, name)


def build_calcination(scene, mats):
    root, collection = new_station(scene, "CalcinationStation", "CalcinationStation")
    static_parts = []

    static_parts.append(add_box("Calcination_Bancada", (0.35, 0, 0.45),
                                (2.6, 1.2, 0.12), mats["wood"], collection, root, 0.01))
    for index, x in enumerate((-0.75, 1.45)):
        for side, y in enumerate((-0.45, 0.45)):
            static_parts.append(add_box(f"Calcination_Pe_{index + 1}_{side + 1}", (x, y, 0.225),
                                        (0.12, 0.12, 0.45), mats["wood_dark"], collection, root))
    static_parts.append(add_box("Calcination_Trave", (0.35, 0, 0.22),
                                (2.3, 0.10, 0.08), mats["wood_dark"], collection, root))

    static_parts.append(add_box("Forno_Corpo", (-1.05, 0, 0.68),
                                (1.2, 0.95, 1.0), mats["stone"], collection, root, 0.02))
    static_parts.append(add_cylinder("Forno_Cupula", 0.66, 0.45, (-1.05, 0, 1.40),
                                     mats["stone"], collection, root, vertices=8))
    static_parts.append(add_cylinder("Forno_Base", 0.68, 0.15, (-1.05, 0, 0.16),
                                     mats["stone_dark"], collection, root, vertices=8))
    static_parts.append(add_box("Forno_Boca", (-1.05, -0.48, 0.66),
                                (0.58, 0.05, 0.46), mats["stone_dark"], collection, root, 0.02))
    static_parts.append(add_box("Forno_Brasa", (-1.05, -0.505, 0.60),
                                (0.38, 0.02, 0.26), mats["fire"], collection, root))
    static_parts.append(add_box("Forno_Cinta", (-1.05, 0, 1.0),
                                (1.25, 0.98, 0.10), mats["metal_dark"], collection, root))
    static_parts.append(add_box("Forno_Chamine", (-0.55, 0.10, 1.45),
                                (0.18, 0.18, 0.45), mats["metal_dark"], collection, root))

    static_parts.append(add_cylinder("Tubo_Vidro", 0.15, 0.82, (0.05, 0, 1.35),
                                     mats["glass"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Tubo_Aro_Base", 0.17, 0.07, (0.05, 0, 0.95),
                                     mats["metal"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Tubo_Aro_Topo", 0.17, 0.07, (0.05, 0, 1.76),
                                     mats["metal"], collection, root, vertices=12))
    tube_cap = add_cylinder("Tubo_Tampa", 0.16, 0.05, (0.05, 0, 1.81),
                            mats["metal_dark"], collection, root, vertices=12)
    pivot_cap = add_pivot("Pivot_Tampa_Tubo", (0.05, 0.16, 1.81), collection, root)
    attach_to_pivot(tube_cap, pivot_cap)
    static_parts.append(add_beam("Tubo_Ligacao_Forno", (-0.55, 0.10, 1.25), (0.05, 0.10, 1.02),
                                 0.055, mats["metal_dark"], collection, root, vertices=8))
    port = add_cylinder("Portinhola_Tubo", 0.085, 0.025, (0.05, -0.155, 1.42),
                        mats["metal_dark"], collection, root, vertices=12, rotation=(math.pi * 0.5, 0, 0))
    pivot_port = add_pivot("Pivot_Portinhola_Tubo", (0.05, -0.155, 1.505), collection, root)
    attach_to_pivot(port, pivot_port)

    furnace_door = add_box("Porta_Forno", (-1.05, -0.515, 0.66),
                           (0.60, 0.035, 0.46), mats["metal_dark"], collection, root, 0.01)
    furnace_handle = add_box("Porta_Forno_Puxador", (-1.05, -0.545, 0.66),
                             (0.14, 0.02, 0.03), mats["gold"], collection, root)
    pivot_door = add_pivot("Pivot_Porta_Forno", (-1.35, -0.515, 0.66), collection, root)
    attach_to_pivot(furnace_door, pivot_door)
    attach_to_pivot(furnace_handle, pivot_door)
    pivot_door.rotation_euler = (0, 0, math.radians(100))

    static_parts.append(add_box("Soprador_Suporte", (0.72, -0.62, 0.63),
                                (0.30, 0.30, 0.9), mats["wood_dark"], collection, root, 0.01))
    blower_parts = []
    blower_parts.append(add_box("Soprador_Corpo", (0.72, -0.62, 1.18),
                                (0.38, 0.26, 0.26), mats["wood"], collection, root, 0.015))
    blower_parts.append(add_ico("Soprador_Couro", 0.20, (0.72, -0.80, 1.15),
                                mats["leather"], collection, root, subdivisions=2, scale=(1.0, 1.2, 0.7)))
    blower_parts.append(add_beam("Soprador_Alavanca", (0.72, -0.72, 1.30), (0.72, -0.95, 1.52),
                                 0.035, mats["metal_dark"], collection, root, vertices=8))
    blower_parts.append(add_cylinder("Soprador_Punho", 0.055, 0.18, (0.72, -0.98, 1.55),
                                     mats["leather"], collection, root, vertices=8))
    blower = join_parts(blower_parts, "Soprador")
    if blower is not None:
        blower.parent = root

    static_parts.append(add_box("Botao_Suporte", (1.12, -0.54, 0.72),
                                (0.18, 0.18, 0.62), mats["wood_dark"], collection, root, 0.01))
    add_cylinder("Botao_Calcinatio", 0.075, 0.04, (1.12, -0.65, 1.06),
                 mats["red"], collection, root, vertices=12, rotation=(math.pi * 0.5, 0, 0))
    static_parts.append(add_box("Botao_Base", (1.12, -0.62, 1.03), (0.16, 0.03, 0.16),
                                mats["metal"], collection, root))

    static_parts.append(add_beam("Cano_Residuo_1", (0.18, 0.0, 1.02), (1.38, 0.0, 1.02),
                                 0.045, mats["metal_dark"], collection, root, vertices=8))
    static_parts.append(add_cone("Funil_Residuo", 0.045, 0.18, 0.16, (1.38, 0.0, 1.00),
                                 mats["metal"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Prato_Terra", 0.24, 0.035, (1.38, 0.0, 0.88),
                                     mats["metal"], collection, root, vertices=16))
    static_parts.append(add_cylinder("Prato_Terra_Interno", 0.19, 0.04, (1.38, 0.0, 0.89),
                                     mats["stone_dark"], collection, root, vertices=16))
    earth = add_earth_symbol("Terra_Simbolo", (1.38, 0.0, 0.915), 0.10,
                             mats["gold"], collection, root)
    if earth is not None:
        earth.parent = root

    static = join_parts(static_parts, "Calcination_Estrutura")
    if static is not None:
        static.parent = root
    print("STATION_TRIS", "CalcinationStation", station_tris(root))
    return root


def build_dissolution(scene, mats):
    root, collection = new_station(scene, "DissolutioStation", "DissolutioStation")
    static_parts = []

    static_parts.append(add_box("Dissolutio_Bancada", (0.25, 0, 0.45),
                                (3.0, 1.3, 0.12), mats["wood"], collection, root, 0.01))
    for index, x in enumerate((-0.95, 1.45)):
        for side, y in enumerate((-0.5, 0.5)):
            static_parts.append(add_box(f"Dissolutio_Pe_{index + 1}_{side + 1}", (x, y, 0.225),
                                        (0.12, 0.12, 0.45), mats["wood_dark"], collection, root))
    static_parts.append(add_box("Dissolutio_Trave", (0.25, 0, 0.22),
                                (2.7, 0.10, 0.08), mats["wood_dark"], collection, root))

    static_parts.append(add_cylinder("Dissolutio_Tubo", 0.22, 1.0, (-0.45, 0, 1.42),
                                     mats["glass"], collection, root, vertices=16))
    add_cylinder("Dissolutio_Agua", 0.19, 0.78, (-0.45, 0, 1.36),
                 mats["water"], collection, root, vertices=16)
    for index in range(10):
        angle = index * 2.1
        radius = 0.08 + (index % 3) * 0.035
        x = -0.45 + math.cos(angle) * radius
        y = math.sin(angle) * radius
        static_parts.append(add_ico(f"Dissolutio_Bolha_{index + 1}", 0.018 + (index % 2) * 0.006,
                                    (x, y, 1.05 + (index % 5) * 0.12), mats["glass"],
                                    collection, root, subdivisions=1))

    for index, z in enumerate((1.02, 1.28, 1.54)):
        grade_parts = []
        grade_parts.append(add_torus(f"Dissolutio_Grade_{index + 1}", 0.20, 0.012,
                                     (-0.45, 0, z), mats["metal"], collection, root,
                                     major_segments=16, minor_segments=4))
        for bar in range(2):
            grade_parts.append(add_beam(f"Dissolutio_Grade_Barra_{index + 1}_{bar + 1}",
                                        (-0.45 + (bar * 2 - 1) * 0.18, 0, z),
                                        (-0.45 + (bar * 2 - 1) * 0.18, 0.18, z),
                                        0.008, mats["metal"], collection, root, vertices=6))
        grade = join_parts(grade_parts, f"Grade_{index + 1}")
        if grade is not None:
            grade.parent = root

    static_parts.append(add_cylinder("Dissolutio_Aro_Base", 0.24, 0.08, (-0.45, 0, 0.94),
                                     mats["metal"], collection, root, vertices=16))
    static_parts.append(add_cylinder("Dissolutio_Aro_Topo", 0.24, 0.08, (-0.45, 0, 1.91),
                                     mats["metal"], collection, root, vertices=16))
    cap = add_cylinder("Dissolutio_Tampa", 0.23, 0.05, (-0.45, 0, 1.96),
                       mats["metal_dark"], collection, root, vertices=16)
    cap_handle = add_beam("Dissolutio_Tampa_Dobra", (-0.45, 0.20, 1.93),
                          (-0.45, 0.26, 1.83), 0.02, mats["metal"], collection, root)
    pivot_cap = add_pivot("Pivot_Tampa_Dissolutio", (-0.45, 0.24, 1.96), collection, root)
    attach_to_pivot(cap, pivot_cap)
    attach_to_pivot(cap_handle, pivot_cap)

    static_parts.append(add_box("Dissolutio_Camara", (0.72, 0, 0.74),
                                (0.8, 0.8, 0.58), mats["metal_dark"], collection, root, 0.02))
    static_parts.append(add_box("Dissolutio_Camara_Vidro", (0.72, -0.41, 0.74),
                                (0.58, 0.02, 0.38), mats["glass"], collection, root))
    static_parts.append(add_beam("Dissolutio_Cotovelo", (-0.45, 0, 0.94), (0.28, 0, 0.94),
                                 0.13, mats["glass"], collection, root, vertices=12))

    static_parts.append(add_beam("Manivela_Eixo_Ligacao", (-0.45, -0.48, 1.18),
                                 (0.42, -0.48, 1.18), 0.04, mats["metal_dark"],
                                 collection, root, vertices=8))

    crank_parts = []
    crank_parts.append(add_torus("Manivela_Aro", 0.31, 0.035, (0.42, -0.62, 1.18),
                                 mats["metal"], collection, root, rotation=(math.pi * 0.5, 0, 0),
                                 major_segments=24, minor_segments=6))
    for index in range(6):
        angle = index * math.pi / 3.0
        p1 = (0.42, -0.62, 1.18)
        p2 = (0.42 + math.cos(angle) * 0.28, -0.62, 1.18 + math.sin(angle) * 0.28)
        crank_parts.append(add_beam(f"Manivela_Raio_{index + 1}", p1, p2, 0.015,
                                    mats["metal"], collection, root, vertices=6))
    crank_parts.append(add_cylinder("Manivela_Eixo", 0.055, 0.25, (0.42, -0.48, 1.18),
                                    mats["metal_dark"], collection, root, vertices=12,
                                    rotation=(math.pi * 0.5, 0, 0)))
    crank_parts.append(add_beam("Manivela_Pega", (0.68, -0.68, 1.18), (0.68, -0.68, 1.42),
                                0.028, mats["wood"], collection, root, vertices=8))
    crank = join_parts(crank_parts, "Manivela")
    if crank is not None:
        crank.parent = root

    button = add_cylinder("Botao_Dissolutio", 0.07, 0.045, (-0.45, -0.26, 1.12),
                          mats["red"], collection, root, vertices=12, rotation=(math.pi * 0.5, 0, 0))
    button.parent = root
    static_parts.append(add_box("Dissolutio_Botao_Base", (-0.45, -0.25, 1.12),
                                (0.16, 0.06, 0.16), mats["metal"], collection, root))

    static_parts.append(add_beam("Dissolutio_Cano_1", (-0.25, 0.0, 1.12), (-0.25, -0.45, 1.12),
                                 0.04, mats["metal_dark"], collection, root, vertices=8))
    static_parts.append(add_beam("Dissolutio_Cano_2", (-0.25, -0.45, 1.12), (1.45, -0.55, 1.12),
                                 0.04, mats["metal_dark"], collection, root, vertices=8))
    static_parts.append(add_cone("Dissolutio_Funil", 0.04, 0.16, 0.18, (1.45, -0.55, 1.04),
                                 mats["metal"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Dissolutio_Prato", 0.22, 0.035, (1.45, -0.55, 0.95),
                                     mats["metal"], collection, root, vertices=16))
    static_parts.append(add_cylinder("Dissolutio_Prato_Interno", 0.18, 0.04, (1.45, -0.55, 0.96),
                                     mats["water"], collection, root, vertices=16))

    static = join_parts(static_parts, "Dissolutio_Estrutura")
    if static is not None:
        static.parent = root
    print("STATION_TRIS", "DissolutioStation", station_tris(root))
    return root


def build_sublimation(scene, mats):
    root, collection = new_station(scene, "SublimationTable", "SublimationTable")
    static_parts = []

    static_parts.append(add_box("Sublimation_Bancada", (0.0, 0, 0.45),
                                (2.8, 1.2, 0.12), mats["wood"], collection, root, 0.01))
    for index, x in enumerate((-1.1, 1.1)):
        for side, y in enumerate((-0.45, 0.45)):
            static_parts.append(add_box(f"Sublimation_Pe_{index + 1}_{side + 1}", (x, y, 0.225),
                                        (0.12, 0.12, 0.45), mats["wood_dark"], collection, root))
    static_parts.append(add_box("Sublimation_Trave", (0.0, 0, 0.22),
                                (2.5, 0.10, 0.08), mats["wood_dark"], collection, root))

    static_parts.append(add_cylinder("Sublimation_Camara", 0.46, 0.67, (-0.62, 0, 1.23),
                                     mats["metal"], collection, root, vertices=16))
    static_parts.append(add_cylinder("Sublimation_Camara_Aro", 0.48, 0.08, (-0.62, 0, 1.57),
                                     mats["metal_dark"], collection, root, vertices=16))
    static_parts.append(add_torus("Sublimation_Janela_Aro", 0.25, 0.03, (-0.62, -0.49, 1.26),
                                  mats["metal_dark"], collection, root,
                                  rotation=(math.pi * 0.5, 0, 0), major_segments=16, minor_segments=4))
    window = add_cylinder("Sublimation_Janela", 0.24, 0.02, (-0.62, -0.49, 1.26),
                          mats["glass"], collection, root, vertices=16,
                          rotation=(math.pi * 0.5, 0, 0))
    pivot_window = add_pivot("Pivot_Janela_Sublimatio", (-0.86, -0.49, 1.26), collection, root)
    attach_to_pivot(window, pivot_window)
    static_parts.append(add_cylinder("Sublimation_Brasa", 0.18, 0.02, (-0.62, -0.475, 1.26),
                                     mats["glow"], collection, root, vertices=16,
                                     rotation=(math.pi * 0.5, 0, 0)))

    top_lid = add_cylinder("Sublimation_Tampa", 0.44, 0.07, (-0.62, 0, 1.64),
                           mats["metal_dark"], collection, root, vertices=16)
    pivot_top = add_pivot("Pivot_Tampa_Sublimatio", (-0.62, 0.44, 1.60), collection, root)
    attach_to_pivot(top_lid, pivot_top)
    static_parts.append(add_cylinder("Sublimation_Tubo_Vertical", 0.11, 0.32, (-0.62, 0, 1.80),
                                     mats["glass"], collection, root, vertices=12))
    static_parts.append(add_beam("Sublimation_Tubo_Diagonal", (-0.62, 0, 1.94),
                                 (0.65, 0, 1.94), 0.11, mats["glass"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Sublimation_Tubo_Entrada", 0.11, 0.16, (0.65, 0, 1.84),
                                     mats["glass"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Sublimation_Tubo_Aro_Base", 0.13, 0.06, (-0.62, 0, 1.67),
                                     mats["metal"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Sublimation_Tubo_Aro_Topo", 0.13, 0.06, (0.65, 0, 1.92),
                                     mats["metal"], collection, root, vertices=12))

    static_parts.append(add_box("Sublimation_Quadrada", (0.65, 0, 1.55),
                                (0.62, 0.62, 0.70), mats["glass"], collection, root))
    for x in (-0.34, 0.34):
        for y in (-0.34, 0.34):
            static_parts.append(add_box(f"Sublimation_Moldura_{x}_{y}", (0.65 + x, y, 1.55),
                                        (0.045, 0.045, 0.72), mats["metal_dark"], collection, root))
    static_parts.append(add_box("Sublimation_Moldura_Topo", (0.65, 0, 1.92),
                                (0.68, 0.68, 0.045), mats["metal_dark"], collection, root))
    static_parts.append(add_box("Sublimation_Moldura_Base", (0.65, 0, 1.18),
                                (0.68, 0.68, 0.045), mats["metal_dark"], collection, root))

    static_parts.append(add_box("Sublimation_Compartimento", (0.65, 0, 1.00),
                                (0.55, 0.55, 0.28), mats["metal_dark"], collection, root, 0.015))
    bottom_door = add_box("Sublimation_Porta", (0.65, -0.30, 1.00),
                          (0.34, 0.03, 0.20), mats["metal"], collection, root)
    pivot_bottom = add_pivot("Pivot_Porta_Sublimatio", (0.48, -0.30, 1.00), collection, root)
    attach_to_pivot(bottom_door, pivot_bottom)

    right_door = add_box("Sublimation_Porta_Direita", (0.965, 0, 1.55),
                         (0.035, 0.50, 0.55), mats["metal_dark"], collection, root, 0.01)
    right_handle = add_box("Sublimation_Porta_Direita_Puxador", (0.99, -0.16, 1.55),
                           (0.02, 0.08, 0.03), mats["gold"], collection, root)
    pivot_right = add_pivot("Pivot_Porta_Direita_Sublimatio", (0.965, 0.30, 1.55), collection, root)
    attach_to_pivot(right_door, pivot_right)
    attach_to_pivot(right_handle, pivot_right)

    static_parts.append(add_beam("Sublimation_Funil_Tubo", (0.98, 0, 1.35), (1.15, 0, 1.35),
                                 0.05, mats["metal"], collection, root, vertices=8))
    static_parts.append(add_beam("Sublimation_Cano_Funil", (1.15, 0, 1.35),
                                 (1.15, 0, 1.19), 0.05, mats["metal"],
                                 collection, root, vertices=8))
    static_parts.append(add_cone("Sublimation_Funil", 0.04, 0.16, 0.18, (1.18, 0, 1.10),
                                 mats["metal"], collection, root, vertices=12))
    static_parts.append(add_cylinder("Sublimation_Prato", 0.20, 0.035, (1.18, 0, 0.96),
                                     mats["metal"], collection, root, vertices=16))
    crystals = add_pivot("Cristais_Base", (1.18, 0, 0.97), collection, root)
    for index in range(4):
        x = 1.10 + (index % 2) * 0.12
        y = -0.05 + (index // 2) * 0.10
        crystal = add_ico(f"Sublimation_Cristal_{index + 1}", 0.045,
                          (x, y, 1.01), mats["crystal"], collection, root,
                          subdivisions=1, scale=(1.0, 1.0, 1.3))
        attach_to_pivot(crystal, crystals)

    static_parts.append(add_box("Alavanca_Vermelha_Base", (-0.08, -0.38, 1.02),
                                (0.18, 0.10, 0.10), mats["metal"], collection, root))
    red_parts = []
    red_parts.append(add_beam("Alavanca_Vermelha_Haste", (-0.08, -0.38, 1.06),
                              (-0.08, -0.48, 1.32), 0.028, mats["metal_dark"], collection, root))
    red_parts.append(add_ico("Alavanca_Vermelha_Pega", 0.06, (-0.08, -0.48, 1.34),
                             mats["red"], collection, root, subdivisions=1, scale=(1.0, 1.0, 1.2)))
    red = join_parts(red_parts, "Alavanca_Vermelha")
    if red is not None:
        red.parent = root
        set_origin(red, (-0.08, -0.38, 1.06))

    static_parts.append(add_box("Alavanca_Azul_Base", (1.30, -0.22, 1.02),
                                (0.16, 0.10, 0.10), mats["metal"], collection, root))
    blue_parts = []
    blue_parts.append(add_beam("Alavanca_Azul_Haste", (1.30, -0.22, 1.06),
                               (1.30, -0.32, 1.30), 0.025, mats["metal_dark"], collection, root))
    blue_parts.append(add_ico("Alavanca_Azul_Pega", 0.055, (1.30, -0.32, 1.32),
                              mats["blue"], collection, root, subdivisions=1, scale=(1.0, 1.0, 1.2)))
    blue = join_parts(blue_parts, "Alavanca_Azul")
    if blue is not None:
        blue.parent = root
        set_origin(blue, (1.30, -0.22, 1.06))

    static = join_parts(static_parts, "Sublimation_Estrutura")
    if static is not None:
        static.parent = root
    print("STATION_TRIS", "SublimationTable", station_tris(root))
    return root


def build_scene():
    old_scene = bpy.context.window.scene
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
    roots["Estante"] = build_estante(scene, mats)
    roots["MesaDoSimbolo"] = build_mesa(scene, mats)
    roots["CalcinationStation"] = build_calcination(scene, mats)
    roots["DissolutioStation"] = build_dissolution(scene, mats)
    roots["SublimationTable"] = build_sublimation(scene, mats)

    for name, root in roots.items():
        root.location.x = STATION_X[name]

    studio = station_collection(scene, "Studio")
    floor = add_box("Studio_Piso", (0, 0, -0.05), (36, 14, 0.1),
                    toon_material("M_Est_StudioPiso", "#B4B1A9", "#5E5A51", "#817B6F"),
                    studio, None, 0.0)
    backdrop = add_box("Studio_Fundo", (0, 4.8, 3.0), (36, 0.1, 6.0),
                       toon_material("M_Est_StudioFundo", "#9CA6AC", "#4C5255", "#697174"),
                       studio, None, 0.0)
    floor.location.z = -0.05
    backdrop.location.y = 4.8

    world = bpy.data.worlds.new("Mundo_Estacoes")
    world.use_nodes = True
    background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
    background.inputs["Color"].default_value = (*hex_color("#B7C9D6"), 1.0)
    background.inputs["Strength"].default_value = 0.45
    scene.world = world

    def light(name, location, energy, size, color):
        data = bpy.data.lights.new(name, 'AREA')
        data.energy = energy
        data.size = size
        data.color = color
        obj = bpy.data.objects.new(name, data)
        studio.objects.link(obj)
        obj.location = location
        obj.rotation_euler = (Vector((0, 0, 0.8)) - obj.location).to_track_quat('-Z', 'Y').to_euler()
        return obj

    light("Luz_Key", (8, -8, 9), 1600, 8, (1.0, 0.95, 0.86))
    light("Luz_Fill", (-9, -6, 6), 900, 10, (0.78, 0.88, 1.0))
    light("Luz_Rim", (0, 8, 9), 1200, 7, (1.0, 0.92, 0.78))

    try:
        scene.render.engine = 'BLENDER_EEVEE'
    except TypeError:
        try:
            scene.render.engine = 'BLENDER_EEVEE_NEXT'
        except TypeError:
            pass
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
    if hasattr(scene, "eevee"):
        scene.eevee.taa_render_samples = RENDER_SAMPLES

    camera_data = bpy.data.cameras.new("Cam_Estacoes")
    camera_data.lens = 50
    camera = bpy.data.objects.new("Cam_Estacoes", camera_data)
    studio.objects.link(camera)
    scene.camera = camera

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("SAVED", BLEND_PATH)
    return scene, roots, studio, camera


def frame_station(scene, camera, root):
    meshes = [obj for obj in root.children_recursive if obj.type == 'MESH']
    if not meshes:
        return
    bounds = None
    for obj in meshes:
        for corner in obj.bound_box:
            point = obj.matrix_world @ Vector(corner)
            if bounds is None:
                bounds = [point, point]
            else:
                bounds[0] = Vector((min(bounds[0].x, point.x), min(bounds[0].y, point.y), min(bounds[0].z, point.z)))
                bounds[1] = Vector((max(bounds[1].x, point.x), max(bounds[1].y, point.y), max(bounds[1].z, point.z)))
    if bounds is None:
        return
    center = (bounds[0] + bounds[1]) * 0.5
    size = bounds[1] - bounds[0]
    largest = max(size.x, size.y, size.z)
    direction = Vector((0.72, -1.0, 0.52)).normalized()
    camera.location = center + direction * largest * 2.0
    camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()


def render_all(scene, roots, camera):
    for name, root in roots.items():
        for other_name, other_root in roots.items():
            if other_root == root:
                continue
            for obj in other_root.children_recursive:
                obj.hide_render = True
            other_root.hide_render = True
        frame_station(scene, camera, root)
        scene.camera = camera
        scene.render.filepath = os.path.join(RENDER_DIR, f"{name}.png")
        bpy.ops.render.render(write_still=True)
        print("RENDER", scene.render.filepath)
        for other_name, other_root in roots.items():
            if other_root == root:
                continue
            for obj in other_root.children_recursive:
                obj.hide_render = False
            other_root.hide_render = False


scene, roots, studio, camera = build_scene()
if DO_RENDER:
    render_all(scene, roots, camera)
