import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

try:
    _SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _SCRIPT_DIR = os.getcwd()
ROOT = os.environ.get("FULLIRON_ROOT", os.path.dirname(_SCRIPT_DIR))
BLEND_DIR = os.path.join(ROOT, "Blender")
RENDER_DIR = os.path.join(ROOT, "Docs", "Images", "SalaDeAlquimia")
BLEND_PATH = os.path.join(BLEND_DIR, "SalaDeAlquimia.blend")
os.makedirs(RENDER_DIR, exist_ok=True)

SCENE_NAME = "SalaDeAlquimia"
SIDE = 4.6
RADIUS = SIDE / (2.0 * math.sin(math.pi / 8.0))
APOTHEM = RADIUS * math.cos(math.pi / 8.0)
WALL_H = 5.6
DRUM_H = 7.15
DOME_TOP = 12.4
DOME_RISE = DOME_TOP - DRUM_H
OCULUS_R = 0.7
THICK = 0.36
WIN_HALF = SIDE * 0.5 - 0.47
WIN_SCALE = WIN_HALF / 2.28
SIDE_SCALE = SIDE / 5.5
WIN_SILL = 1.32
WIN_SPRING = 4.15
WIN_RISE = 1.0
WIN_APEX = WIN_SPRING + WIN_RISE
ANGLES = [math.radians(a) for a in (112.5, 67.5, 22.5, -22.5, -67.5, -112.5, -157.5, 157.5)]
POINTS = [(RADIUS * math.cos(a), RADIUS * math.sin(a)) for a in ANGLES]
EDGES = [("FE", 0, 1), ("ED", 1, 2), ("DC", 2, 3), ("CB", 3, 4),
         ("AB", 4, 5), ("HA", 5, 6), ("GH", 6, 7), ("FG", 7, 0)]
EDGE_LABELS = {
    "FE": "Mesa do Simbolo\n+ Grimorio",
    "FG": "Estante",
    "ED": "Estante",
    "GH": "Calcinatio\n+ Terra",
    "DC": "Dissolutio\n+ Terra",
    "HA": "Balde + Pistola",
    "CB": "Papiros de Correcao",
    "AB": "Sublimatio",
}

DO_RENDER = False
RENDER_SAMPLES = 48
RENDER_RES = (1400, 900)


def srgb_to_linear(value):
    value = max(0.0, min(1.0, value))
    if value <= 0.04045:
        return value / 12.92
    return ((value + 0.055) / 1.055) ** 2.4


def hex_color(hex_value):
    hex_value = hex_value.lstrip("#")
    return tuple(srgb_to_linear(int(hex_value[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


def make_name(name, collection):
    if name in bpy.data.objects:
        name = f"{name}.{len(bpy.data.objects):03d}"
    return name


def mesh_object(name, vertices, faces, material, collection, parent=None):
    mesh = bpy.data.meshes.new(make_name(name, collection))
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    for polygon in mesh.polygons:
        polygon.use_smooth = False
    obj = bpy.data.objects.new(mesh.name, mesh)
    collection.objects.link(obj)
    if material is not None:
        mesh.materials.append(material)
    if parent is not None:
        obj.parent = parent
    return obj


def toon_material(name, base, shadow, mid, highlight=None):
    material = bpy.data.materials.get(name)
    if material is not None:
        return material
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()

    output = nodes.new("ShaderNodeOutputMaterial")
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    diffuse.inputs["Roughness"].default_value = 1.0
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


def smooth_tone_material(name, base, shadow, mid):
    material = bpy.data.materials.get(name)
    if material is not None:
        return material
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    shader_to_rgb = nodes.new("ShaderNodeShaderToRGB")
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = 'LINEAR'
    elements = ramp.color_ramp.elements
    elements[0].position = 0.0
    elements[0].color = (*hex_color(shadow), 1.0)
    elements[1].position = 0.45
    elements[1].color = (*hex_color(mid), 1.0)
    high = elements.new(0.8)
    high.color = (*hex_color(base), 1.0)
    emission = nodes.new("ShaderNodeEmission")
    links.new(diffuse.outputs["BSDF"], shader_to_rgb.inputs["Shader"])
    links.new(shader_to_rgb.outputs["Color"], ramp.inputs["Fac"])
    links.new(ramp.outputs["Color"], emission.inputs["Color"])
    links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def emission_material(name, color, strength=2.0):
    material = bpy.data.materials.get(name)
    if material is not None:
        return material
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


def glass_material():
    material = bpy.data.materials.get("M_Janela")
    if material is not None:
        return material
    material = bpy.data.materials.new("M_Janela")
    material.use_nodes = True
    bsdf = next(n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs["Base Color"].default_value = (*hex_color("#A8D2E0"), 1.0)
    bsdf.inputs["Roughness"].default_value = 0.08
    bsdf.inputs["Alpha"].default_value = 0.16
    if hasattr(material, "surface_render_method"):
        material.surface_render_method = 'BLENDED'
    elif hasattr(material, "blend_method"):
        material.blend_method = 'BLEND'
    material.use_backface_culling = False
    return material


MAT_STONE = None
MAT_STONE_DARK = None
MAT_STONE_LIGHT = None
MAT_STONE_COOL = None
MAT_DOME = None
MAT_WOOD = None
MAT_WOOD_DARK = None
MAT_GOLD = None
MAT_GLASS = None
MAT_GRASS = None
MAT_GRASS_DARK = None
MAT_TRUNK = None
MAT_SUN = None
MAT_BLUE = None
MAT_OCULUS = None
MAT_LABEL = None


def create_materials():
    global MAT_STONE, MAT_STONE_DARK, MAT_STONE_LIGHT, MAT_STONE_COOL, MAT_DOME
    global MAT_WOOD, MAT_WOOD_DARK, MAT_GOLD, MAT_GLASS, MAT_GRASS, MAT_GRASS_DARK
    global MAT_TRUNK, MAT_SUN, MAT_BLUE, MAT_OCULUS, MAT_LABEL
    MAT_STONE = toon_material("M_Sala_Pedra", "#A9A395", "#5E5A51", "#817B6F", "#C9C1AF")
    MAT_STONE_DARK = toon_material("M_Sala_PedraEscura", "#767166", "#3E3B35", "#57534B", "#918A7C")
    MAT_STONE_LIGHT = toon_material("M_Sala_PedraClara", "#C4BCA9", "#6F695D", "#9B9383", "#E0D6C0")
    MAT_STONE_COOL = toon_material("M_Sala_PedraFria", "#8E979A", "#4C5255", "#697174", "#B2BABC")
    MAT_DOME = smooth_tone_material("M_Sala_Domo", "#D8D0BE", "#8A8272", "#B5AC99")
    MAT_WOOD = toon_material("M_Sala_Madeira", "#6E4A2E", "#332116", "#4F3421", "#8F623D")
    MAT_WOOD_DARK = toon_material("M_Sala_MadeiraEscura", "#4A3120", "#24170F", "#352316", "#65452C")
    MAT_GOLD = toon_material("M_Sala_Ouro", "#D9A83D", "#6E4D16", "#A97A24", "#F4D06A")
    MAT_GLASS = glass_material()
    MAT_GRASS = toon_material("M_Sala_Campo", "#78A94D", "#365B26", "#5C8738", "#9ACB63")
    MAT_GRASS_DARK = toon_material("M_Sala_CampoEscuro", "#4F7C37", "#29451E", "#3C602A", "#6F9D4A")
    MAT_TRUNK = toon_material("M_Sala_Tronco", "#5A3C24", "#2A1B10", "#402A19", "#7A5433")
    MAT_SUN = emission_material("M_Sala_Sol", "#FFCB45", 1.0)
    MAT_BLUE = emission_material("M_Sala_Vitral", "#7DB8D8", 0.8)
    MAT_OCULUS = emission_material("M_Sala_Oculo", "#FFF2C8", 1.2)
    MAT_LABEL = emission_material("M_Sala_Referencia", "#E04A38", 1.2)


def collection(parent, name):
    result = bpy.data.collections.get(name)
    if result is None:
        result = bpy.data.collections.new(name)
        parent.children.link(result)
    return result


def wall_frame(index):
    name, i, j = EDGES[index]
    v1 = Vector((POINTS[i][0], POINTS[i][1], 0.0))
    v2 = Vector((POINTS[j][0], POINTS[j][1], 0.0))
    direction = (v2 - v1).normalized()
    normal = Vector((-direction.y, direction.x, 0.0))
    center = (v1 + v2) * 0.5
    matrix = Matrix((
        (direction.x, normal.x, 0.0, center.x),
        (direction.y, normal.y, 0.0, center.y),
        (0.0, 0.0, 1.0, 0.0),
        (0.0, 0.0, 0.0, 1.0),
    ))
    return name, matrix, direction, normal


def local_box(name, frame, u, v, w, size_u, size_v, size_w, material, collection, parent):
    half_u = size_u * 0.5
    half_v = size_v * 0.5
    half_w = size_w * 0.5
    corners = [
        (u - half_u, v - half_v, w - half_w), (u + half_u, v - half_v, w - half_w),
        (u + half_u, v + half_v, w - half_w), (u - half_u, v + half_v, w - half_w),
        (u - half_u, v - half_v, w + half_w), (u + half_u, v - half_v, w + half_w),
        (u + half_u, v + half_v, w + half_w), (u - half_u, v + half_v, w + half_w),
    ]
    vertices = [tuple(frame @ Vector(c)) for c in corners]
    faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2),
             (2, 6, 7, 3), (3, 7, 4, 0)]
    return mesh_object(name, vertices, faces, material, collection, parent)


def beam_between(name, frame, p1, p2, thickness, depth, material, collection, parent):
    a = Vector((p1[0], 0.0, p1[1]))
    b = Vector((p2[0], 0.0, p2[1]))
    direction = (b - a)
    length = direction.length
    if length < 1e-5:
        return None
    direction.normalize()
    perpendicular = Vector((-direction.z, 0.0, direction.x))
    mid = (a + b) * 0.5
    half_t = thickness * 0.5
    half_d = depth * 0.5
    local = []
    for y in (-half_d, half_d):
        for s1, s2 in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            p = mid + direction * (length * 0.5 * s1) + perpendicular * (half_t * s2)
            p.y = y
            local.append(p)
    vertices = [tuple(frame @ p) for p in local]
    faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2),
             (2, 6, 7, 3), (3, 7, 4, 0)]
    return mesh_object(name, vertices, faces, material, collection, parent)


def add_box(name, center, size, material, collection, parent):
    cx, cy, cz = center
    sx, sy, sz = size
    vertices = [
        (cx - sx / 2, cy - sy / 2, cz - sz / 2), (cx + sx / 2, cy - sy / 2, cz - sz / 2),
        (cx + sx / 2, cy + sy / 2, cz - sz / 2), (cx - sx / 2, cy + sy / 2, cz - sz / 2),
        (cx - sx / 2, cy - sy / 2, cz + sz / 2), (cx + sx / 2, cy - sy / 2, cz + sz / 2),
        (cx + sx / 2, cy + sy / 2, cz + sz / 2), (cx - sx / 2, cy + sy / 2, cz + sz / 2),
    ]
    faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2),
             (2, 6, 7, 3), (3, 7, 4, 0)]
    return mesh_object(name, vertices, faces, material, collection, parent)


def add_cylinder(name, radius, depth, location, material, collection, vertices=8, parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                        location=location)
    obj = bpy.context.object
    obj.name = make_name(name, collection)
    for col in list(obj.users_collection):
        col.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = False
    if parent is not None:
        obj.parent = parent
    return obj


def add_text(name, body, location, size, material, collection, rotation=(0.0, 0.0, 0.0)):
    curve = bpy.data.curves.new(make_name(name, collection), 'FONT')
    curve.body = body
    curve.size = size
    curve.align_x = 'CENTER'
    curve.align_y = 'CENTER'
    curve.extrude = 0.0
    obj = bpy.data.objects.new(curve.name, curve)
    collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = rotation
    curve.materials.append(material)
    return obj


def apply_bevel(obj, width=0.01, segments=1):
    modifier = obj.modifiers.new("Bevel", 'BEVEL')
    modifier.width = width
    modifier.segments = segments
    modifier.limit_method = 'ANGLE'
    modifier.angle_limit = math.radians(40.0)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=modifier.name)


def prism_object(name, outline, frame, depth, material, collection, parent):
    mesh = bpy.data.meshes.new(make_name(name, collection))
    bm = bmesh.new()
    verts = [bm.verts.new((u, -depth * 0.5, w)) for (u, w) in outline]
    face = bm.faces.new(verts)
    result = bmesh.ops.extrude_face_region(bm, geom=[face])
    new_verts = [element for element in result["geom"] if isinstance(element, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=new_verts, vec=(0.0, depth, 0.0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    for vert in mesh.vertices:
        vert.co = frame @ vert.co
    obj = bpy.data.objects.new(mesh.name, mesh)
    collection.objects.link(obj)
    if material is not None:
        mesh.materials.append(material)
    if parent is not None:
        obj.parent = parent
    return obj


def boolean_cut(target, cutter):
    bpy.context.view_layer.objects.active = target
    modifier = target.modifiers.new("WindowCut", 'BOOLEAN')
    modifier.operation = 'DIFFERENCE'
    modifier.solver = 'EXACT'
    modifier.object = cutter
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    bpy.data.objects.remove(cutter, do_unlink=True)


def clear_scene(scene):
    for obj in list(scene.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(scene.collection.children):
        scene.collection.children.unlink(col)
        bpy.data.collections.remove(col)
    bpy.data.orphans_purge(do_recursive=True)


def build_room(scene, root, collections):
    floor_col = collections["Piso"]
    wall_col = collections["Paredes"]
    window_col = collections["Janelas"]
    column_col = collections["Colunas"]
    cornice_col = collections["Cornijas"]
    dome_col = collections["Domo"]
    detail_col = collections["Detalhes"]

    floor_slab = add_cylinder("Piso_Base", RADIUS, 0.4, (0.0, 0.0, -0.20),
                              MAT_STONE_DARK, floor_col, vertices=8, parent=root)
    floor_slab.rotation_euler[2] = math.pi / 8.0
    plinth = add_cylinder("Embasamento_Externo", RADIUS + 0.45, 0.6, (0.0, 0.0, -0.42),
                          MAT_STONE_DARK, floor_col, vertices=8, parent=root)
    plinth.rotation_euler[2] = math.pi / 8.0

    center = add_cylinder("Medalhao_Madeira", 1.10, 0.03, (0.0, 0.0, 0.015),
                          MAT_WOOD, floor_col, vertices=8, parent=root)
    center.rotation_euler[2] = math.pi / 8.0
    center_ring = add_cylinder("Medalhao_Ouro", 1.17, 0.012, (0.0, 0.0, 0.032),
                               MAT_GOLD, floor_col, vertices=8, parent=root)
    center_ring.rotation_euler[2] = math.pi / 8.0
    center_stone = add_cylinder("Medalhao_Pedra", 0.82, 0.03, (0.0, 0.0, 0.040),
                                MAT_STONE_LIGHT, floor_col, vertices=8, parent=root)
    center_stone.rotation_euler[2] = math.pi / 8.0

    ring_factors = [0.18, 0.35, 0.52, 0.70, 0.88, 0.94]
    tile_index = 0
    for ring in range(len(ring_factors) - 1):
        r0 = ring_factors[ring] * RADIUS
        r1 = ring_factors[ring + 1] * RADIUS
        for segment in range(8):
            a0 = ANGLES[segment] - math.radians(22.5) + math.radians(0.5)
            a1 = ANGLES[segment] + math.radians(22.5) - math.radians(0.5)
            gap = 0.012
            points = [
                ((r0 + gap) * math.cos(a0), (r0 + gap) * math.sin(a0)),
                ((r1 - gap) * math.cos(a0), (r1 - gap) * math.sin(a0)),
                ((r1 - gap) * math.cos(a1), (r1 - gap) * math.sin(a1)),
                ((r0 + gap) * math.cos(a1), (r0 + gap) * math.sin(a1)),
            ]
            material = MAT_STONE if (ring + segment) % 2 == 0 else MAT_STONE_LIGHT
            tile = mesh_object(f"Piso_Laje_{tile_index:02d}", [(p[0], p[1], 0.005) for p in points],
                               [(0, 1, 2, 3)], material, floor_col, root)
            apply_bevel(tile, 0.008, 1)
            tile_index += 1

    for angle in ANGLES:
        a0 = angle - math.radians(22.5)
        a1 = angle + math.radians(22.5)
        r0 = 0.94 * RADIUS
        r1 = RADIUS + 0.02
        points = [
            (r0 * math.cos(a0), r0 * math.sin(a0), 0.004),
            (r1 * math.cos(a0), r1 * math.sin(a0), 0.004),
            (r1 * math.cos(a1), r1 * math.sin(a1), 0.004),
            (r0 * math.cos(a1), r0 * math.sin(a1), 0.004),
        ]
        band = mesh_object("Piso_Moldura_Madeira", points, [(0, 1, 2, 3)], MAT_WOOD, floor_col, root)
        apply_bevel(band, 0.008, 1)

    for factor, material, name in ((0.925, MAT_GOLD, "Piso_Fio_Ouro_1"),
                                   (0.905, MAT_GOLD, "Piso_Fio_Ouro_2")):
        for angle in ANGLES:
            a0 = angle - math.radians(22.5)
            a1 = angle + math.radians(22.5)
            r0 = factor * RADIUS
            r1 = (factor + 0.008) * RADIUS
            points = [
                (r0 * math.cos(a0), r0 * math.sin(a0), 0.010),
                (r1 * math.cos(a0), r1 * math.sin(a0), 0.010),
                (r1 * math.cos(a1), r1 * math.sin(a1), 0.010),
                (r0 * math.cos(a1), r0 * math.sin(a1), 0.010),
            ]
            mesh_object(name, points, [(0, 1, 2, 3)], material, floor_col, root)

    arch_points = []
    side_samples = [0.0, 0.18, 0.36, 0.54, 0.72, 0.88, 1.0]
    for s in side_samples:
        u = WIN_HALF * (1.0 - s)
        w = WIN_SPRING + WIN_RISE * (s ** 1.15)
        arch_points.append((u, w))
    outline = [(-WIN_HALF, WIN_SILL), (WIN_HALF, WIN_SILL)]
    outline += arch_points
    outline += [(-u, w) for (u, w) in reversed(arch_points[:-1])]

    for edge_index, (edge_name, _, _) in enumerate(EDGES):
        _, frame, direction, normal = wall_frame(edge_index)
        wall = local_box(f"Parede_{edge_name}", frame, 0.0, 0.0, WALL_H * 0.5,
                         SIDE + 0.08, THICK, WALL_H, MAT_STONE, wall_col, root)

        cutter = prism_object(f"Corte_Janela_{edge_name}", outline, frame, 1.1,
                              None, window_col, root)
        boolean_cut(wall, cutter)
        apply_bevel(wall, 0.012, 1)

        local_box(f"Peitoril_{edge_name}", frame, 0.0, -0.06, WIN_SILL - 0.05,
                  WIN_HALF * 2.0 + 0.28, 0.72, 0.16, MAT_STONE_LIGHT, window_col, root)
        local_box(f"Peitoril_Madeira_{edge_name}", frame, 0.0, -0.30, WIN_SILL - 0.17,
                  WIN_HALF * 2.0 + 0.24, 0.08, 0.12, MAT_WOOD, window_col, root)
        local_box(f"Peitoril_Ouro_{edge_name}", frame, 0.0, -0.335, WIN_SILL - 0.235,
                  WIN_HALF * 2.0 + 0.22, 0.025, 0.035, MAT_GOLD, window_col, root)

        for sign in (-1.0, 1.0):
            local_box(f"Ombreira_{edge_name}_{int(sign)}", frame, sign * (WIN_HALF + 0.07),
                      0.0, (WIN_SILL + WIN_SPRING) * 0.5,
                      0.14, 0.54, WIN_SPRING - WIN_SILL, MAT_STONE_LIGHT, window_col, root)
            for step in range(len(arch_points) - 1):
                p1 = arch_points[step]
                p2 = arch_points[step + 1]
                beam_between(f"Arco_{edge_name}_{int(sign)}_{step}", frame,
                             (sign * p1[0], p1[1]), (sign * p2[0], p2[1]),
                             0.16, 0.54, MAT_STONE_LIGHT, window_col, root)

        for u in (-1.14, 0.0, 1.14):
            local_box(f"Montante_{edge_name}_{u:+.1f}", frame, u * WIN_SCALE, -0.02, 2.72,
                      0.07, 0.12, 2.8, MAT_STONE_DARK, window_col, root)
        for w in (2.25, 3.25):
            local_box(f"Travessa_{edge_name}_{w:.1f}", frame, 0.0, -0.02, w,
                      WIN_HALF * 2.0 - 0.12, 0.12, 0.065, MAT_STONE_DARK, window_col, root)

        glass = mesh_object(f"Vidro_{edge_name}",
                            [tuple(frame @ Vector((u, -0.05, w))) for (u, w) in outline],
                            [tuple(range(len(outline)))], MAT_GLASS, window_col, root)

        local_box(f"Guarda_Corpo_{edge_name}", frame, 0.0, -0.20, 0.68,
                  SIDE - 0.3, 0.08, 0.86, MAT_WOOD, detail_col, root)
        local_box(f"Guarda_Corpo_Ouro_{edge_name}", frame, 0.0, -0.245, 1.12,
                  SIDE - 0.3, 0.035, 0.035, MAT_GOLD, detail_col, root)
        local_box(f"Guarda_Corpo_Base_{edge_name}", frame, 0.0, -0.245, 0.24,
                  SIDE - 0.3, 0.035, 0.04, MAT_GOLD, detail_col, root)
        for offset in (-1.7, -0.55, 0.55, 1.7):
            local_box(f"Painel_{edge_name}_{offset:+.1f}", frame, offset * SIDE_SCALE, -0.245, 0.68,
                      0.06, 0.02, 0.72, MAT_WOOD_DARK, detail_col, root)

        local_box(f"Cornija_{edge_name}", frame, 0.0, -0.02, 5.54,
                  SIDE + 0.24, 0.68, 0.28, MAT_STONE_LIGHT, cornice_col, root)
        local_box(f"Cornija_Ouro_{edge_name}", frame, 0.0, -0.32, 5.43,
                  SIDE + 0.22, 0.045, 0.05, MAT_GOLD, cornice_col, root)

        local_box(f"Tambor_{edge_name}", frame, 0.0, 0.0, 6.42,
                  SIDE + 0.08, THICK, 1.55, MAT_STONE, cornice_col, root)
        local_box(f"Tambor_Ouro_{edge_name}", frame, 0.0, -0.20, 5.78,
                  SIDE + 0.16, 0.06, 0.06, MAT_GOLD, cornice_col, root)
        local_box(f"Tambor_Cornija_{edge_name}", frame, 0.0, -0.04, 7.12,
                  SIDE + 0.22, 0.62, 0.22, MAT_STONE_LIGHT, cornice_col, root)
        local_box(f"Tambor_Cornija_Ouro_{edge_name}", frame, 0.0, -0.32, 7.06,
                  SIDE + 0.20, 0.04, 0.045, MAT_GOLD, cornice_col, root)

        panel_vertices = []
        for y in (-0.20, -0.16):
            for (u, w) in [(-0.62, 6.0), (0.62, 6.0), (0.62, 6.55), (0.0, 6.92), (-0.62, 6.55)]:
                panel_vertices.append(tuple(frame @ Vector((u, y, w))))
        panel_faces = [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)]
        for i in range(5):
            j = (i + 1) % 5
            panel_faces.append((i, j, 5 + j, 5 + i))
        mesh_object(f"Vitral_Tambor_{edge_name}", panel_vertices, panel_faces,
                    MAT_BLUE, cornice_col, root)
        for u in (-0.70, 0.70):
            local_box(f"Moldura_Tambor_{edge_name}_{u:+.1f}", frame, u, -0.21, 6.4,
                      0.08, 0.08, 1.1, MAT_STONE_LIGHT, cornice_col, root)
        local_box(f"Moldura_Tambor_Topo_{edge_name}", frame, 0.0, -0.21, 6.95,
                  1.5, 0.08, 0.06, MAT_GOLD, cornice_col, root)

    column_radius = APOTHEM - 0.55
    for index in range(8):
        angle = ANGLES[index]
        x = column_radius * math.cos(angle)
        y = column_radius * math.sin(angle)
        base = add_cylinder(f"Coluna_Base_{index}", 0.50, 0.42, (x, y, 0.21),
                            MAT_STONE_DARK, column_col, vertices=8, parent=root)
        base.rotation_euler[2] = angle + math.pi / 8.0
        base_ring = add_cylinder(f"Coluna_Base_Ouro_{index}", 0.52, 0.045, (x, y, 0.43),
                                 MAT_GOLD, column_col, vertices=8, parent=root)
        base_ring.rotation_euler[2] = angle + math.pi / 8.0
        shaft = add_cylinder(f"Coluna_Fuste_{index}", 0.26, 4.55, (x, y, 2.78),
                             MAT_STONE_LIGHT, column_col, vertices=8, parent=root)
        shaft.rotation_euler[2] = angle + math.pi / 8.0
        capital = add_cylinder(f"Coluna_Capite_{index}", 0.46, 0.30, (x, y, 5.15),
                               MAT_STONE_LIGHT, column_col, vertices=8, parent=root)
        capital.rotation_euler[2] = angle + math.pi / 8.0
        capital_ring = add_cylinder(f"Coluna_Capite_Ouro_{index}", 0.49, 0.05, (x, y, 5.33),
                                    MAT_GOLD, column_col, vertices=8, parent=root)
        capital_ring.rotation_euler[2] = angle + math.pi / 8.0
        for z in (1.0, 4.55):
            ring = add_cylinder(f"Coluna_Anel_{index}_{z:.1f}", 0.27, 0.035, (x, y, z),
                                MAT_GOLD, column_col, vertices=8, parent=root)
            ring.rotation_euler[2] = angle + math.pi / 8.0

        bx = (RADIUS + 0.45) * math.cos(angle)
        by = (RADIUS + 0.45) * math.sin(angle)
        add_box(f"Butante_{index}", (bx, by, 2.8), (0.62, 0.62, 5.6),
                MAT_STONE_DARK, column_col, root)

    build_dome(dome_col, root)
    return


def build_dome(collection, root):
    ring_count = 9
    rings = []
    for ring in range(ring_count):
        t = ring / (ring_count - 1)
        radius = OCULUS_R + (RADIUS - OCULUS_R) * ((1.0 - t) ** 0.92)
        z = DRUM_H + DOME_RISE * (1.0 - (1.0 - t) ** 1.35)
        rings.append((radius, z))

    vertices = []
    for radius, z in rings:
        for angle in ANGLES:
            vertices.append((radius * math.cos(angle), radius * math.sin(angle), z))
    faces = []
    for ring in range(ring_count - 1):
        for segment in range(8):
            a = ring * 8 + segment
            b = ring * 8 + (segment + 1) % 8
            c = (ring + 1) * 8 + (segment + 1) % 8
            d = (ring + 1) * 8 + segment
            faces.append((a, b, c, d))
    inner = mesh_object("Domo_Cupula", vertices, faces, MAT_DOME, collection, root)
    inner.data.flip_normals()

    outer_vertices = []
    for radius, z in rings:
        for angle in ANGLES:
            outer_vertices.append(((radius + 0.16) * math.cos(angle),
                                   (radius + 0.16) * math.sin(angle), z + 0.12))
    mesh_object("Domo_Cupula_Externa", outer_vertices, faces, MAT_STONE, collection, root)

    for segment in range(8):
        points = []
        for radius, z in rings:
            angle = ANGLES[segment]
            points.append((radius * math.cos(angle) * 0.995,
                           radius * math.sin(angle) * 0.995, z + 0.04))
        for i in range(len(points) - 1):
            p1 = points[i]
            p2 = points[i + 1]
            mid = (Vector(p1) + Vector(p2)) * 0.5
            direction = (Vector(p2) - Vector(p1)).normalized()
            perp = Vector((-direction.z, 0.0, direction.x))
            local = []
            for y in (-0.055, 0.055):
                for s1, s2 in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = mid + direction * (Vector(p2) - Vector(p1)).length * 0.5 * s1 + perp * 0.055 * s2
                    p.z += 0.0
                    local.append((p.x, p.y + y, p.z))
            faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2),
                     (2, 6, 7, 3), (3, 7, 4, 0)]
            mesh_object(f"Domo_Nervura_{segment}_{i}", local, faces, MAT_STONE_LIGHT, collection, root)

    for ring_index in (3, 6):
        radius, z = rings[ring_index]
        vertices = []
        for angle in ANGLES:
            vertices.append((radius * 1.005 * math.cos(angle), radius * 1.005 * math.sin(angle), z))
        for angle in ANGLES:
            vertices.append((radius * 0.95 * math.cos(angle), radius * 0.95 * math.sin(angle), z + 0.08))
        faces = []
        for segment in range(8):
            a = segment
            b = (segment + 1) % 8
            c = 8 + (segment + 1) % 8
            d = 8 + segment
            faces.append((a, b, c, d))
        mesh_object(f"Domo_Anel_{ring_index}", vertices, faces, MAT_GOLD, collection, root)

    oculus = []
    for angle in ANGLES:
        oculus.append((OCULUS_R * math.cos(angle), OCULUS_R * math.sin(angle), DOME_TOP))
    for angle in ANGLES:
        oculus.append(((OCULUS_R + 0.16) * math.cos(angle), (OCULUS_R + 0.16) * math.sin(angle), DOME_TOP))
    faces = []
    for segment in range(8):
        a = segment
        b = (segment + 1) % 8
        c = 8 + (segment + 1) % 8
        d = 8 + segment
        faces.append((a, b, c, d))
    mesh_object("Domo_Oculo_Ouro", oculus, faces, MAT_GOLD, collection, root)

    oculus_light = add_cylinder("Oculo_Luz", 0.66, 0.02, (0.0, 0.0, DOME_TOP + 0.01),
                                MAT_OCULUS, collection, vertices=16, parent=root)
    oculus_light.rotation_euler[2] = math.pi / 8.0
    lantern_wall = add_cylinder("Lanterna_Parede", 0.78, 1.15, (0.0, 0.0, DOME_TOP + 0.72),
                                MAT_STONE, collection, vertices=8, parent=root)
    lantern_wall.rotation_euler[2] = math.pi / 8.0
    lantern_cornice = add_cylinder("Lanterna_Cornija", 0.98, 0.14, (0.0, 0.0, DOME_TOP + 1.34),
                                   MAT_STONE_LIGHT, collection, vertices=8, parent=root)
    lantern_cornice.rotation_euler[2] = math.pi / 8.0
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.98, radius2=0.0, depth=0.9,
                                    location=(0.0, 0.0, DOME_TOP + 1.86))
    roof = bpy.context.object
    roof.name = "Lanterna_Telhado"
    collection.objects.link(roof)
    for col in list(roof.users_collection):
        if col != collection:
            col.objects.unlink(roof)
    roof.data.materials.append(MAT_STONE_DARK)
    roof.parent = root
    roof.rotation_euler[2] = math.pi / 8.0
    finial = add_cylinder("Lanterna_Pinaculo", 0.12, 0.55, (0.0, 0.0, DOME_TOP + 2.3),
                          MAT_GOLD, collection, vertices=8, parent=root)
    finial.rotation_euler[2] = math.pi / 8.0
    add_cylinder("Lanterna_Esfera", 0.20, 0.20, (0.0, 0.0, DOME_TOP + 2.62),
                 MAT_GOLD, collection, vertices=12, parent=root)
    return


def build_backdrop(scene, collection):
    field = add_cylinder("Campo_Base", 60.0, 0.4, (0.0, 0.0, -0.62),
                         MAT_GRASS, collection, vertices=16)
    hills = [
        (-26.0, 34.0, 14.0, 7.0), (18.0, 38.0, 18.0, 9.0), (38.0, 8.0, 15.0, 6.0),
        (-38.0, -8.0, 17.0, 8.0), (-15.0, -36.0, 16.0, 7.0), (28.0, -30.0, 13.0, 5.0),
    ]
    for index, (x, y, radius, height) in enumerate(hills):
        bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=radius, radius2=0.0, depth=height,
                                        location=(x, y, height * 0.5 - 0.62))
        hill = bpy.context.object
        hill.name = f"Colina_{index}"
        collection.objects.link(hill)
        for col in list(hill.users_collection):
            if col != collection:
                col.objects.unlink(hill)
        hill.data.materials.append(MAT_GRASS_DARK)
        hill.scale[0] = 1.6
        hill.scale[1] = 0.9
    trees = [
        (-14.0, 9.0, 4.4), (15.0, 8.0, 5.2), (-17.0, -8.0, 3.8), (12.0, -12.0, 4.6),
        (20.0, 18.0, 5.8), (-23.0, 15.0, 5.0), (6.0, 25.0, 4.2), (-8.0, -21.0, 4.8),
        (0.0, 20.0, 6.4), (-4.0, 24.0, 7.4), (5.0, 28.0, 6.0),
    ]
    for index, (x, y, height) in enumerate(trees):
        bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=height * 0.34, radius2=0.0,
                                        depth=height, location=(x, y, height * 0.5 - 0.55))
        tree = bpy.context.object
        tree.name = f"Arvore_{index}"
        collection.objects.link(tree)
        for col in list(tree.users_collection):
            if col != collection:
                col.objects.unlink(tree)
        tree.data.materials.append(MAT_GRASS_DARK)
        trunk = add_cylinder(f"Tronco_{index}", height * 0.05, height * 0.35,
                             (x, y, height * 0.17 - 0.55), MAT_TRUNK, collection, vertices=6)
        trunk.parent = tree
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1.2, location=(0.0, 40.0, 11.0))
    sun = bpy.context.object
    sun.name = "Sol"
    collection.objects.link(sun)
    for col in list(sun.users_collection):
        if col != collection:
            col.objects.unlink(sun)
    sun.data.materials.append(MAT_SUN)


def build_references(collection):
    vertex_letters = ["F", "E", "D", "C", "B", "A", "H", "G"]
    for index, letter in enumerate(vertex_letters):
        angle = ANGLES[index]
        x = (RADIUS + 1.60) * math.cos(angle)
        y = (RADIUS + 1.60) * math.sin(angle)
        add_text(f"Ref_Vertice_{letter}", letter, (x, y, 0.10), 0.60, MAT_LABEL, collection)
    for edge_name, i, j in EDGES:
        mid = Vector((POINTS[i][0] + POINTS[j][0], POINTS[i][1] + POINTS[j][1]))
        angle = math.atan2(mid.y, mid.x)
        radius = APOTHEM - 1.35
        x = radius * math.cos(angle)
        y = radius * math.sin(angle)
        add_text(f"Ref_Aresta_{edge_name}", EDGE_LABELS[edge_name], (x, y, 0.10),
                 0.26, MAT_LABEL, collection)


def setup_scene(scene, collections):
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = RENDER_RES[0]
    scene.render.resolution_y = RENDER_RES[1]
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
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
        lineset.select_edge_mark = False
        lineset.linestyle.color = (0.045, 0.030, 0.020)
        lineset.linestyle.thickness = 2.2
    scene.render.line_thickness = 1.2
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'None'
    scene.view_settings.exposure = 0.0
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.eevee.taa_render_samples = RENDER_SAMPLES
    for attribute, value in (("use_shadows", True), ("use_raytracing", False),
                             ("use_volumetric_lights", False)):
        if hasattr(scene.eevee, attribute):
            setattr(scene.eevee, attribute, value)
    world = bpy.data.worlds.new("Mundo_Sala")
    world.use_nodes = True
    background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
    background.inputs["Color"].default_value = (*hex_color("#7FB9EF"), 1.0)
    background.inputs["Strength"].default_value = 0.30
    scene.world = world


def add_lights(scene, collection):
    sun_data = bpy.data.lights.new("Sol_Principal", 'SUN')
    sun_data.energy = 6.0
    sun_data.angle = math.radians(2.0)
    sun_data.color = (1.0, 0.90, 0.72)
    sun = bpy.data.objects.new("Sol_Principal", sun_data)
    collection.objects.link(sun)
    sun.location = (0.0, 40.0, 13.0)
    sun.rotation_euler = (Vector((0.0, 0.0, 2.0)) - sun.location).to_track_quat('-Z', 'Y').to_euler()

    exterior_data = bpy.data.lights.new("Sol_Enchimento", 'SUN')
    exterior_data.energy = 2.2
    exterior_data.angle = math.radians(4.0)
    exterior_data.use_shadow = False
    exterior_data.color = (0.78, 0.88, 1.0)
    exterior = bpy.data.objects.new("Sol_Enchimento", exterior_data)
    collection.objects.link(exterior)
    exterior.location = (0.0, -40.0, 15.0)
    exterior.rotation_euler = (Vector((0.0, 0.0, 4.0)) - exterior.location).to_track_quat('-Z', 'Y').to_euler()

    fill_data = bpy.data.lights.new("Luz_Interna", 'AREA')
    fill_data.energy = 55.0
    fill_data.shape = 'DISK'
    fill_data.size = 7.0
    fill_data.color = (0.72, 0.82, 1.0)
    fill = bpy.data.objects.new("Luz_Interna", fill_data)
    collection.objects.link(fill)
    fill.location = (0.0, 0.0, 8.5)
    fill.rotation_euler = (0.0, 0.0, 0.0)

    dome_data = bpy.data.lights.new("Luz_Domo", 'AREA')
    dome_data.energy = 650.0
    dome_data.shape = 'DISK'
    dome_data.size = 7.0
    dome_data.color = (1.0, 0.86, 0.66)
    dome_light = bpy.data.objects.new("Luz_Domo", dome_data)
    collection.objects.link(dome_light)
    dome_light.location = (0.0, 0.0, 6.0)
    dome_light.rotation_euler = (math.pi, 0.0, 0.0)

    warm_data = bpy.data.lights.new("Luz_Piso", 'AREA')
    warm_data.energy = 40.0
    warm_data.shape = 'DISK'
    warm_data.size = 5.0
    warm_data.color = (1.0, 0.72, 0.42)
    warm = bpy.data.objects.new("Luz_Piso", warm_data)
    collection.objects.link(warm)
    warm.location = (0.0, -3.5, 1.2)
    warm.rotation_euler = (Vector((0.0, 0.0, 3.0)) - warm.location).to_track_quat('-Z', 'Y').to_euler()

    plan_data = bpy.data.lights.new("Luz_Planta", 'SUN')
    plan_data.energy = 0.0
    plan_data.use_shadow = False
    plan_data.color = (1.0, 0.97, 0.92)
    plan_light = bpy.data.objects.new("Luz_Planta", plan_data)
    collection.objects.link(plan_light)
    plan_light.location = (0.0, 0.0, 20.0)
    plan_light.rotation_euler = (0.0, 0.0, 0.0)
    plan_light.hide_render = True


def add_camera(scene, collection, name, location, target, lens):
    data = bpy.data.cameras.new(name)
    data.lens = lens
    data.sensor_width = 36.0
    data.clip_start = 0.05
    data.clip_end = 250.0
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()
    return obj


def build_scene():
    global MAT_STONE
    window = bpy.context.window
    if window is not None:
        scene = bpy.data.scenes.get(SCENE_NAME)
        if scene is None:
            scene = bpy.data.scenes.new(SCENE_NAME)
        window.scene = scene
    else:
        scene = bpy.context.scene
        if scene.name != SCENE_NAME:
            existing = bpy.data.scenes.get(SCENE_NAME)
            if existing is not None:
                bpy.data.scenes.remove(existing)
            scene.name = SCENE_NAME
    clear_scene(scene)
    create_materials()
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

    collections = {
        "SalaDeAlquimia": collection(scene.collection, "SalaDeAlquimia"),
        "Piso": None, "Paredes": None, "Janelas": None, "Colunas": None,
        "Cornijas": None, "Domo": None, "Detalhes": None,
        "Backdrop_Provisorio": collection(scene.collection, "Backdrop_Provisorio"),
        "Estudio": collection(scene.collection, "Estudio"),
        "Referencias": collection(scene.collection, "Referencias_Planta"),
    }
    for name in ("Piso", "Paredes", "Janelas", "Colunas", "Cornijas", "Domo", "Detalhes"):
        collections[name] = collection(collections["SalaDeAlquimia"], name)

    root = bpy.data.objects.new("SalaDeAlquimia", None)
    root.empty_display_type = 'PLAIN_AXES'
    root.empty_display_size = 0.6
    collections["SalaDeAlquimia"].objects.link(root)

    setup_scene(scene, collections)
    build_room(scene, root, collections)
    build_backdrop(scene, collections["Backdrop_Provisorio"])
    build_references(collections["Referencias"])
    add_lights(scene, collections["Estudio"])

    collections["Referencias"].hide_render = True
    camera = add_camera(scene, collections["Estudio"], "Cam_Interior",
                        (2.55, -5.05, 1.75), (0.0, 0.3, 3.45), 15.5)
    scene.camera = camera
    add_camera(scene, collections["Estudio"], "Cam_Domo",
               (2.8, -3.6, 1.7), (0.0, 0.0, 9.2), 14.5)
    add_camera(scene, collections["Estudio"], "Cam_Exterior",
               (20.0, -24.0, 11.0), (0.0, 0.0, 7.3), 32.0)
    ortho_data = bpy.data.cameras.new("Cam_Planta")
    ortho_data.type = 'ORTHO'
    ortho_data.ortho_scale = 18.5
    ortho = bpy.data.objects.new("Cam_Planta", ortho_data)
    collections["Estudio"].objects.link(ortho)
    ortho.location = (0.0, 0.0, 30.0)
    ortho.rotation_euler = (0.0, 0.0, 0.0)

    total = 0
    for obj in collections["SalaDeAlquimia"].all_objects:
        if obj.type == 'MESH':
            obj.data.calc_loop_triangles()
            total += len(obj.data.loop_triangles)
    print("ROOM_TRIS", total)
    print("ROOM_SIZE", round(RADIUS, 3), round(APOTHEM, 3), round(WALL_H, 2), round(DOME_TOP, 2))
    print("SCENE", scene.name)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("SAVED", BLEND_PATH)
    return scene


def render_scene(scene, camera_name, output_name, width, height, ortho=False):
    camera = bpy.data.objects.get(camera_name)
    if camera is None:
        return
    previous = scene.camera
    scene.camera = camera
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.filepath = os.path.join(RENDER_DIR, output_name)
    bpy.ops.render.render(write_still=True)
    scene.camera = previous
    print("RENDER", scene.render.filepath)


def render_all(scene):
    collections = {
        "Domo": bpy.data.collections.get("Domo"),
        "Referencias": bpy.data.collections.get("Referencias_Planta"),
        "Backdrop": bpy.data.collections.get("Backdrop_Provisorio"),
    }
    if collections["Referencias"] is not None:
        collections["Referencias"].hide_render = True
    if collections["Domo"] is not None:
        collections["Domo"].hide_render = False
    if collections["Backdrop"] is not None:
        collections["Backdrop"].hide_render = False
    render_scene(scene, "Cam_Interior", "interior.png", RENDER_RES[0], RENDER_RES[1])
    render_scene(scene, "Cam_Domo", "domo.png", RENDER_RES[0], RENDER_RES[1])
    render_scene(scene, "Cam_Exterior", "exterior.png", RENDER_RES[0], RENDER_RES[1])

    if collections["Domo"] is not None:
        collections["Domo"].hide_render = True
    if collections["Backdrop"] is not None:
        collections["Backdrop"].hide_render = True
    if collections["Referencias"] is not None:
        collections["Referencias"].hide_render = False
    plan_light = bpy.data.objects.get("Luz_Planta")
    if plan_light is not None:
        plan_light.data.energy = 3.0
        plan_light.hide_render = False
    render_scene(scene, "Cam_Planta", "planta.png", 1200, 1200, True)
    if plan_light is not None:
        plan_light.data.energy = 0.0
        plan_light.hide_render = True
    if collections["Domo"] is not None:
        collections["Domo"].hide_render = False
    if collections["Backdrop"] is not None:
        collections["Backdrop"].hide_render = False
    if collections["Referencias"] is not None:
        collections["Referencias"].hide_render = True
    print("RENDERS_DONE")


scene = build_scene()
if DO_RENDER and scene is not None:
    render_all(scene)
