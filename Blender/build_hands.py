import bpy
import bmesh
import math
import os
from mathutils import Matrix, Vector

ROOT = "/Users/mac04/FULLIRON-ALCHEMIST"
BLEND_PATH = os.path.join(ROOT, "Blender", "Hands.blend")
EXPORT_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Hands", "Models")

PALM_THICK = 0.028
KNUCKLE_Y = -0.104

FINGERS = [
    ("Indicador", 0.032, (0.0316, 0.0261, 0.0213), 0.0170, (12.0, 22.0, 26.0)),
    ("Medio", 0.010, (0.0344, 0.0284, 0.0232), 0.0175, (14.0, 24.0, 28.0)),
    ("Anelar", -0.012, (0.0320, 0.0264, 0.0216), 0.0165, (13.0, 23.0, 27.0)),
    ("Minimo", -0.033, (0.0252, 0.0208, 0.0170), 0.0150, (11.0, 21.0, 25.0)),
]
THUMB_LENGTHS = (0.042, 0.036)
THUMB_CURLS = (16.0, 20.0)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = "Hands"
    return scene


def ensure_material(name, color, emission=None, strength=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = color
    nodes = mat.node_tree.nodes
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.6
    if emission is not None:
        bsdf.inputs["Emission Color"].default_value = emission
        bsdf.inputs["Emission Strength"].default_value = strength
    mat.node_tree.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def add_prism(bm, start, end, size_start, size_end, mat_index):
    sx0, sz0 = size_start[0] * 0.5, size_start[1] * 0.5
    sx1, sz1 = size_end[0] * 0.5, size_end[1] * 0.5
    x0, y0, z0 = start
    x1, y1, z1 = end
    verts = [
        bm.verts.new((x0 - sx0, y0, z0 - sz0)),
        bm.verts.new((x0 + sx0, y0, z0 - sz0)),
        bm.verts.new((x0 + sx0, y0, z0 + sz0)),
        bm.verts.new((x0 - sx0, y0, z0 + sz0)),
        bm.verts.new((x1 - sx1, y1, z1 - sz1)),
        bm.verts.new((x1 + sx1, y1, z1 - sz1)),
        bm.verts.new((x1 + sx1, y1, z1 + sz1)),
        bm.verts.new((x1 - sx1, y1, z1 + sz1)),
    ]
    for face in [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
        f = bm.faces.new([verts[i] for i in face])
        f.material_index = mat_index
        f.smooth = False


def add_tapered_box(bm, matrix, size_start, size_end, length, mat_index):
    hs = (size_start[0] * 0.5, size_start[1] * 0.5)
    he = (size_end[0] * 0.5, size_end[1] * 0.5)
    half = length * 0.5
    corners = [
        matrix @ Vector((-hs[0], -half, -hs[1])),
        matrix @ Vector((hs[0], -half, -hs[1])),
        matrix @ Vector((hs[0], -half, hs[1])),
        matrix @ Vector((-hs[0], -half, hs[1])),
        matrix @ Vector((-he[0], half, -he[1])),
        matrix @ Vector((he[0], half, -he[1])),
        matrix @ Vector((he[0], half, he[1])),
        matrix @ Vector((-he[0], half, he[1])),
    ]
    verts = [bm.verts.new(c) for c in corners]
    for face in [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]:
        f = bm.faces.new([verts[i] for i in face])
        f.material_index = mat_index
        f.smooth = False


def box_verts(matrix, size):
    sx, sy, sz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    return [matrix @ Vector(v) for v in [
        (-sx, -sy, -sz), (sx, -sy, -sz), (sx, sy, -sz), (-sx, sy, -sz),
        (-sx, -sy, sz), (sx, -sy, sz), (sx, sy, sz), (-sx, sy, sz),
    ]]


FACE_INDEX = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]


def add_box(bm, matrix, size, mat_index):
    verts = [bm.verts.new(v) for v in box_verts(matrix, size)]
    for face in FACE_INDEX:
        f = bm.faces.new([verts[i] for i in face])
        f.material_index = mat_index
        f.smooth = False


def add_ring(bm, start, direction, radius, thickness, mat_index, sides=8):
    y = direction.normalized()
    helper = Vector((0.0, 0.0, 1.0)) if abs(y.z) < 0.9 else Vector((0.0, 1.0, 0.0))
    x = helper.cross(y).normalized()
    z = x.cross(y).normalized()
    rings = []
    for offset in (0.0, thickness):
        ring = []
        for i in range(sides):
            angle = 2.0 * math.pi * i / sides
            point = start + y * offset + x * (math.cos(angle) * radius) + z * (math.sin(angle) * radius)
            ring.append(bm.verts.new(point))
        rings.append(ring)
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new([rings[0][i], rings[0][j], rings[1][j], rings[1][i]])
        f.material_index = mat_index
        f.smooth = False


def add_ribbon(bm, points, width, mat_index, normal=None):
    count = len(points)
    left = []
    right = []
    for i, point in enumerate(points):
        previous = points[max(0, i - 1)]
        following = points[min(count - 1, i + 1)]
        tangent = (following - previous)
        tangent.normalize()
        side = tangent.cross(normal).normalized() if normal is not None else Vector((1.0, 0.0, 0.0))
        left.append(bm.verts.new(point + side * (width * 0.5)))
        right.append(bm.verts.new(point - side * (width * 0.5)))
    for i in range(count - 1):
        f = bm.faces.new([left[i], right[i], right[i + 1], left[i + 1]])
        f.material_index = mat_index
        f.smooth = False


def new_object(name, mesh_name, parent, location=(0.0, 0.0, 0.0), rotation=(0.0, 0.0, 0.0)):
    mesh = bpy.data.meshes.new(mesh_name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.location = location
    obj.rotation_euler = rotation
    return obj


def build_segment(root, name, length, width, thickness, curl, is_tip):
    obj = new_object(name, name + "_Mesh", root, rotation=(math.radians(curl), 0.0, 0.0))
    bm = bmesh.new()
    overlap = 0.006
    span = length + overlap
    matrix = Matrix.Translation(Vector((0.0, -length * 0.5 + overlap * 0.5, 0.0)))
    add_tapered_box(bm, matrix, (width, thickness), (width * 0.88, thickness * 0.88), span, 0)
    add_box(bm, Matrix.Translation(Vector((0.0, 0.0, 0.0))),
            (width * 1.08, 0.016, thickness * 1.06), 0)
    add_ring(bm, Vector((0.0, 0.0, 0.0)), Vector((0.0, 1.0, 0.0)),
             width * 0.58, 0.004, 1, 8)
    add_box(bm, Matrix.Translation(Vector((0.0, -length * 0.55, thickness * 0.5))),
            (0.0045, length * 0.55, 0.0025), 1)
    if is_tip:
        tip_matrix = Matrix.Translation(Vector((0.0, -length - 0.005, 0.0)))
        add_tapered_box(bm, tip_matrix, (width * 0.86, thickness * 0.8),
                        (width * 0.55, thickness * 0.5), 0.012, 0)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.materials.append(MAT_LEATHER)
    obj.data.materials.append(MAT_GOLD)
    return obj


def build_palm(root, side):
    obj = new_object("Palma", "Palma_Mesh", root)
    bm = bmesh.new()
    leather, gold, dark = 0, 1, 2

    add_prism(bm, (0.0, 0.010, 0.0), (0.0, KNUCKLE_Y, 0.0),
              (0.070, PALM_THICK * 0.92), (0.090, PALM_THICK), leather)
    add_box(bm, Matrix.Translation(Vector((0.0, KNUCKLE_Y + 0.006, 0.0))),
            (0.092, 0.020, PALM_THICK * 1.06), leather)
    add_box(bm, Matrix.Translation(Vector((side * 0.030, -0.052, 0.006))),
            (0.036, 0.070, PALM_THICK * 0.70), leather)

    add_box(bm, Matrix.Translation(Vector((0.0, 0.018, 0.0))),
            (0.076, 0.050, PALM_THICK * 1.22), dark)
    add_box(bm, Matrix.Translation(Vector((0.0, 0.049, 0.0))),
            (0.084, 0.016, PALM_THICK * 1.55), leather)
    add_box(bm, Matrix.Translation(Vector((0.0, 0.040, 0.0185))), (0.086, 0.010, 0.004), gold)
    add_box(bm, Matrix.Translation(Vector((0.0, 0.040, -0.0185))), (0.086, 0.010, 0.004), gold)
    add_box(bm, Matrix.Translation(Vector((0.0415, 0.040, 0.0))), (0.004, 0.010, 0.041), gold)
    add_box(bm, Matrix.Translation(Vector((-0.0415, 0.040, 0.0))), (0.004, 0.010, 0.041), gold)
    for rivet_x in (-0.028, 0.0, 0.028):
        add_box(bm, Matrix.Translation(Vector((rivet_x, 0.049, PALM_THICK * 0.78))),
                (0.008, 0.014, 0.004), gold)

    add_box(bm, Matrix.Translation(Vector((0.0, -0.052, PALM_THICK * 0.5 + 0.0035))),
            (0.064, 0.078, 0.005), leather)
    rune_circle = []
    for i in range(25):
        angle = 2.0 * math.pi * i / 24.0
        rune_circle.append(Vector((math.cos(angle) * 0.019, -0.060 + math.sin(angle) * 0.016,
                                   PALM_THICK * 0.5 + 0.007)))
    add_ribbon(bm, rune_circle, 0.0024, gold, Vector((0.0, 0.0, 1.0)))

    for name, base_x, lengths, width, curls in FINGERS:
        add_box(bm, Matrix.Translation(Vector((side * base_x, KNUCKLE_Y + 0.004, 0.0))),
                (width * 1.08, 0.018, PALM_THICK * 1.02), leather)
    add_box(bm, Matrix.Translation(Vector((side * 0.040, -0.046, 0.0))),
            (0.026, 0.026, PALM_THICK * 0.9), leather)

    spiral_center = Vector((0.0, -0.058, -PALM_THICK * 0.5 - 0.0012))
    spiral_points = []
    turns = 2.4
    steps = 56
    for i in range(steps + 1):
        t = i / steps
        angle = t * turns * 2.0 * math.pi
        radius = 0.004 + t * 0.026
        spiral_points.append(spiral_center + Vector((math.cos(angle) * radius, math.sin(angle) * radius, 0.0)))
    add_ribbon(bm, spiral_points, 0.0032, gold, Vector((0.0, 0.0, 1.0)))

    for glyph_side in (-1, 1):
        rune = []
        origin = Vector((glyph_side * 0.026, -0.028, PALM_THICK * 0.5 + 0.0012))
        for i in range(5):
            rune.append(origin + Vector((glyph_side * (i * 0.004), -0.007 + (0.004 if i % 2 == 0 else -0.002), 0.0)))
        add_ribbon(bm, rune, 0.0024, gold, Vector((0.0, 0.0, 1.0)))

    rune = []
    for i in range(6):
        angle = -math.pi * 0.5 + i * math.pi / 5.0
        rune.append(Vector((math.cos(angle) * 0.017, -0.070 + math.sin(angle) * 0.012,
                            PALM_THICK * 0.5 + 0.0012)))
    add_ribbon(bm, rune, 0.0024, gold, Vector((0.0, 0.0, 1.0)))

    bm.to_mesh(obj.data)
    bm.free()
    for material in (MAT_LEATHER, MAT_GOLD, MAT_DARK):
        obj.data.materials.append(material)
    return obj


def build_hand(side):
    name = "Hand_R" if side > 0 else "Hand_L"
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    root.empty_display_size = 0.05

    build_palm(root, side)

    for finger_name, base_x, lengths, width, curls in FINGERS:
        parent = root
        location = Vector((side * base_x, KNUCKLE_Y + 0.006, 0.0))
        for index, (length, curl) in enumerate(zip(lengths, curls)):
            thickness = PALM_THICK * (0.72 - index * 0.09)
            segment_width = width * (1.0 - index * 0.11)
            obj = build_segment(parent, finger_name + "_" + str(index + 1),
                                length, segment_width, thickness, curl, index == len(lengths) - 1)
            obj.location = location
            parent = obj
            location = Vector((0.0, -length, 0.0))

    thumb_base = Vector((side * 0.038, -0.042, -0.006))
    direction = Vector((side * 0.60, -0.62, -0.30)).normalized()
    pivot = bpy.data.objects.new("Polegar", None)
    bpy.context.scene.collection.objects.link(pivot)
    pivot.parent = root
    pivot.matrix_parent_inverse = Matrix.Identity(4)
    pivot.location = thumb_base
    pivot.rotation_mode = 'QUATERNION'
    pivot.rotation_quaternion = Vector((0.0, -1.0, 0.0)).rotation_difference(direction)
    pivot.empty_display_size = 0.03

    parent = pivot
    location = Vector((0.0, 0.0, 0.0))
    for index, length in enumerate(THUMB_LENGTHS):
        width = 0.020 - index * 0.0025
        thickness = PALM_THICK * (0.85 - index * 0.12)
        obj = build_segment(parent, "Polegar_" + str(index + 1),
                            length, width, thickness, THUMB_CURLS[index], index == len(THUMB_LENGTHS) - 1)
        obj.location = location
        parent = obj
        location = Vector((0.0, -length, 0.0))

    return root


def count_triangles(root):
    total = 0
    for obj in root.children_recursive:
        if obj.type == 'MESH':
            total += sum(len(p.vertices) - 2 for p in obj.data.polygons)
    return total


reset_scene()
MAT_LEATHER = ensure_material("M_Hand_Couro", (0.145, 0.078, 0.040, 1.0))
MAT_DARK = ensure_material("M_Hand_CouroEscuro", (0.080, 0.042, 0.022, 1.0))
MAT_GOLD = ensure_material("M_Hand_Sigilo", (0.95, 0.72, 0.22, 1.0), (1.0, 0.78, 0.28, 1.0), 3.2)

right = build_hand(1)
left = build_hand(-1)

triangles = count_triangles(right) + count_triangles(left)

bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
os.makedirs(EXPORT_DIR, exist_ok=True)
path = os.path.join(EXPORT_DIR, "Hands.fbx")
bpy.ops.object.select_all(action='DESELECT')
right.select_set(True)
left.select_set(True)
for obj in list(right.children_recursive) + list(left.children_recursive):
    if obj.type in {'MESH', 'EMPTY'}:
        obj.select_set(True)
bpy.context.view_layer.objects.active = right
bpy.ops.export_scene.fbx(
    filepath=path,
    use_selection=True,
    object_types={'MESH', 'EMPTY'},
    apply_scale_options='FBX_SCALE_NONE',
    apply_unit_scale=True,
    axis_forward='-Z',
    axis_up='Y',
    mesh_smooth_type='FACE',
    use_mesh_modifiers=True,
    bake_anim=False,
    path_mode='AUTO',
)
print("HANDS_TRIANGLES", triangles)
print("EXPORTED", path)
