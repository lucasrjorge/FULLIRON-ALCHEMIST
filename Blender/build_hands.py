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
    ("Indicador", 0.032, 0.079, 0.0170, 14.0),
    ("Medio", 0.010, 0.086, 0.0175, 16.0),
    ("Anelar", -0.012, 0.080, 0.0165, 15.0),
    ("Minimo", -0.033, 0.063, 0.0150, 13.0),
]
PHALANX = (0.40, 0.33, 0.27)
PHALANX_CURL = (0.0, 24.0, 30.0)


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


def segment_matrix(start, direction, length):
    y = direction.normalized()
    helper = Vector((0.0, 0.0, 1.0)) if abs(y.z) < 0.9 else Vector((0.0, 1.0, 0.0))
    x = helper.cross(y).normalized()
    z = x.cross(y).normalized()
    m = Matrix((x, y, z)).transposed().to_4x4()
    m.translation = start + y * (length * 0.5)
    return m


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


def build_hand(side):
    bm = bmesh.new()
    materials = [MAT_LEATHER, MAT_GOLD, MAT_DARK]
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

    for name, base_x, length, width, first_curl in FINGERS:
        knuckle = Vector((side * base_x, KNUCKLE_Y + 0.004, 0.0))
        add_box(bm, Matrix.Translation(knuckle), (width * 1.08, 0.018, PALM_THICK * 1.02), leather)

        position = Vector((side * base_x, KNUCKLE_Y - 0.006, 0.0))
        direction = Vector((0.0, -1.0, 0.0))
        for index, share in enumerate(PHALANX):
            curl = math.radians(first_curl * 0.45 if index == 0 else PHALANX_CURL[index])
            direction = (Matrix.Rotation(curl, 4, 'X') @ direction).normalized()
            length_segment = length * share
            width_segment = width * (1.0 - index * 0.11)
            thickness = PALM_THICK * (0.72 - index * 0.09)
            matrix = segment_matrix(position, direction, length_segment)
            add_tapered_box(bm, matrix, (width_segment, thickness),
                            (width_segment * 0.88, thickness * 0.88), length_segment, leather)
            strip = Matrix.Translation(position + direction * (length_segment * 0.55)
                                       + Vector((0.0, 0.0, thickness * 0.52)))
            add_box(bm, strip, (0.0045, length_segment * 0.55, 0.0025), gold)
            add_ring(bm, position, direction, width_segment * 0.60, 0.0035, gold, 8)
            position = position + direction * length_segment

        tip_matrix = segment_matrix(position, direction, 0.012)
        add_tapered_box(bm, tip_matrix, (width * 0.62, PALM_THICK * 0.42),
                        (width * 0.48, PALM_THICK * 0.34), 0.012, leather)

    thumb_root = Vector((side * 0.038, -0.042, -0.006))
    thumb_dir = Vector((side * 0.60, -0.62, -0.30)).normalized()
    thumb_lengths = (0.042, 0.036)
    for index, length_segment in enumerate(thumb_lengths):
        if index > 0:
            thumb_dir = (Matrix.Rotation(math.radians(24.0), 4, 'X') @ thumb_dir).normalized()
        matrix = segment_matrix(thumb_root, thumb_dir, length_segment)
        width_segment = 0.020 - index * 0.0025
        thickness = PALM_THICK * (0.85 - index * 0.12)
        add_tapered_box(bm, matrix, (width_segment, thickness),
                        (width_segment * 0.9, thickness * 0.9), length_segment, leather)
        add_ring(bm, thumb_root, thumb_dir, width_segment * 0.58, 0.0035, gold, 8)
        strip = Matrix.Translation(thumb_root + thumb_dir * (length_segment * 0.55)
                                   + Vector((0.0, 0.0, thickness * 0.55)))
        add_box(bm, strip, (0.0040, length_segment * 0.5, 0.0022), gold)
        thumb_root = thumb_root + thumb_dir * length_segment

    thumb_tip = segment_matrix(thumb_root, thumb_dir, 0.010)
    add_tapered_box(bm, thumb_tip, (0.014, PALM_THICK * 0.5),
                    (0.010, PALM_THICK * 0.4), 0.010, leather)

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

    name = "Hand_R" if side > 0 else "Hand_L"
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for mat in materials:
        mesh.materials.append(mat)
    return obj


reset_scene()
MAT_LEATHER = ensure_material("M_Hand_Couro", (0.145, 0.078, 0.040, 1.0))
MAT_DARK = ensure_material("M_Hand_CouroEscuro", (0.080, 0.042, 0.022, 1.0))
MAT_GOLD = ensure_material("M_Hand_Sigilo", (0.95, 0.72, 0.22, 1.0), (1.0, 0.78, 0.28, 1.0), 3.2)

right = build_hand(1)
left = build_hand(-1)

triangles = sum(sum(len(p.vertices) - 2 for p in obj.data.polygons) for obj in (right, left))

bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
os.makedirs(EXPORT_DIR, exist_ok=True)
path = os.path.join(EXPORT_DIR, "Hands.fbx")
bpy.ops.object.select_all(action='DESELECT')
right.select_set(True)
left.select_set(True)
bpy.context.view_layer.objects.active = right
bpy.ops.export_scene.fbx(
    filepath=path,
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
print("HANDS_TRIANGLES", triangles)
print("EXPORTED", path)
