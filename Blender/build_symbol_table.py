import bpy
import bmesh
import json
import math
import os
from mathutils import Matrix, Vector

ROOT = "/Users/mac04/FULLIRON-ALCHEMIST"
STATION_BLEND = os.path.join(ROOT, "Blender", "Stations.blend")
STATION_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Stations", "Models")

ROOT_X = -7.0
TILT = math.radians(19.4)
WIDTH = 2.0
DEPTH = 0.95
BOARD_W = 1.2
BOARD_D = 0.72
BOARD_THICK = 0.045
FRONT_Z = 0.70
BACK_Z = FRONT_Z + BOARD_D * math.sin(TILT)
SHELF_Z = 0.80
SHELF_W = 0.40
SHELF_D = 0.80
LEG = 0.085
MEDALLION_X = 0.36
MEDALLION_Y = 0.22
PARCHMENT_W = 0.95
PARCHMENT_D = 0.60

bpy.ops.wm.open_mainfile(filepath=STATION_BLEND)
for scene in bpy.data.scenes:
    if scene.name != "Stations":
        continue
    if bpy.context.window is not None:
        bpy.context.window.scene = scene

root = bpy.data.objects.get("MesaDoSimbolo")
if root is None:
    raise SystemExit("MesaDoSimbolo root not found")

for child in list(root.children_recursive):
    bpy.data.objects.remove(child, do_unlink=True)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        raise SystemExit("Missing material " + name)
    return mat


MAT_WOOD = material("M_Est_Madeira")
MAT_DARK = material("M_Est_MadeiraEscura")
MAT_GOLD = material("M_Est_Ouro")
MAT_METAL = material("M_Est_Metal")
MAT_PARCHMENT = material("M_Est_Pergaminho")
MAT_LEATHER = material("M_Est_Couro")
MAT_GIZ = material("M_Est_GizBranco")


def new_object(name):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    obj = bpy.data.objects.new(name, mesh)
    root.users_collection[0].objects.link(obj)
    obj.parent = root
    obj.matrix_parent_inverse = Matrix.Identity(4)
    return obj


def add_box(bm, center, size, rotate_x=0.0, mat_index=0):
    sx, sy, sz = size
    cx, cy, cz = center
    verts = []
    for ix in (-1, 1):
        for iy in (-1, 1):
            for iz in (-1, 1):
                verts.append(Vector((ix * sx * 0.5, iy * sy * 0.5, iz * sz * 0.5)))
    rot = Matrix.Rotation(rotate_x, 4, 'X')
    verts = [rot @ v + Vector((cx, cy, cz)) for v in verts]
    bv = [bm.verts.new(v) for v in verts]
    index = [
        (0, 1, 3, 2), (4, 6, 7, 5), (0, 2, 6, 4),
        (1, 5, 7, 3), (0, 4, 5, 1), (2, 3, 7, 6),
    ]
    for face in index:
        f = bm.faces.new([bv[i] for i in face])
        f.material_index = mat_index
        f.smooth = False


def finish(obj, bm, materials):
    bm.to_mesh(obj.data)
    bm.free()
    for mat in materials:
        obj.data.materials.append(mat)


structure = new_object("Mesa_Estrutura")
bm = bmesh.new()
mats = [MAT_WOOD, MAT_DARK, MAT_GOLD, MAT_METAL]

board_center_z = (FRONT_Z + BACK_Z) * 0.5
board_cy = 0.0
add_box(bm, (0.0, board_cy, board_center_z), (BOARD_W, BOARD_D, BOARD_THICK), TILT, 0)

for side in (-1, 1):
    add_box(bm, (side * (BOARD_W * 0.5 + SHELF_W * 0.5), 0.0, SHELF_Z),
            (SHELF_W, SHELF_D, BOARD_THICK), 0.0, 0)
    add_box(bm, (side * (BOARD_W * 0.5 + SHELF_W * 0.5), 0.0, SHELF_Z - BOARD_THICK * 0.5 - 0.02),
            (SHELF_W * 0.92, SHELF_D * 0.88, 0.02), 0.0, 1)

add_box(bm, (0.0, -DEPTH * 0.5 + 0.03, FRONT_Z - 0.02), (WIDTH, 0.05, 0.075), 0.0, 1)
add_box(bm, (0.0, DEPTH * 0.5 - 0.03, BACK_Z - 0.02), (WIDTH, 0.05, 0.10), 0.0, 1)
add_box(bm, (0.0, -DEPTH * 0.5 + 0.015, FRONT_Z + 0.02), (WIDTH, 0.03, 0.028), 0.0, 2)

for side in (-1, 1):
    add_box(bm, (side * (WIDTH * 0.5 - 0.04), 0.0, 0.745),
            (0.045, DEPTH - 0.16, 0.16), 0.0, 0)

for side in (-1, 1):
    leg_x = side * (WIDTH * 0.5 - 0.075)
    add_box(bm, (leg_x, -DEPTH * 0.5 + 0.09, FRONT_Z * 0.5), (LEG, LEG, FRONT_Z), 0.0, 0)
    add_box(bm, (leg_x, DEPTH * 0.5 - 0.09, BACK_Z * 0.5), (LEG, LEG, BACK_Z), 0.0, 0)
    add_box(bm, (leg_x, 0.0, 0.20), (0.05, DEPTH - 0.22, 0.05), 0.0, 1)
    add_box(bm, (leg_x, 0.0, 0.0), (0.05, 0.05, 0.05), 0.0, 1)

add_box(bm, (0.0, -0.30, 0.20), (WIDTH - 0.30, 0.05, 0.05), 0.0, 1)

medallion_radius = 0.052
for sx in (-1, 1):
    for sy in (-1, 1):
        medallion_y = sy * MEDALLION_Y
        medallion_z = (board_center_z + medallion_y * math.sin(TILT)
                       + BOARD_THICK * 0.5 * math.cos(TILT) + 0.006)
        add_box(bm, (sx * MEDALLION_X, medallion_y, medallion_z),
                (medallion_radius * 2, medallion_radius * 2, 0.012), TILT, 2)

finish(structure, bm, mats)
bm = None
structure.location = (0.0, 0.0, 0.0)

parchment = new_object("Pergaminho")
bm = bmesh.new()
add_box(bm, (0.0, 0.0, board_center_z + 0.028), (PARCHMENT_W, PARCHMENT_D, 0.008), TILT, 0)
finish(parchment, bm, [MAT_PARCHMENT])

grimoire = new_object("Grimorio")
bm = bmesh.new()
add_box(bm, (BOARD_W * 0.5 + SHELF_W * 0.5, 0.02, SHELF_Z + 0.058), (0.385, 0.32, 0.105), 0.0, 0)
add_box(bm, (BOARD_W * 0.5 + SHELF_W * 0.5, 0.02, SHELF_Z + 0.112), (0.34, 0.29, 0.012), 0.0, 1)
finish(grimoire, bm, [MAT_LEATHER, MAT_PARCHMENT])

bandeja = new_object("Bandeja")
bm = bmesh.new()
add_box(bm, (-(BOARD_W * 0.5 + SHELF_W * 0.5), -0.05, SHELF_Z + 0.045), (0.34, 0.30, 0.05), 0.0, 0)
finish(bandeja, bm, [MAT_METAL])

anchor_tray = bpy.data.objects.new("Anchor_Bandeja", None)
root.users_collection[0].objects.link(anchor_tray)
anchor_tray.parent = root
anchor_tray.matrix_parent_inverse = Matrix.Identity(4)
anchor_tray.empty_display_size = 0.05
anchor_tray.location = (-(BOARD_W * 0.5 + SHELF_W * 0.5), -0.05, SHELF_Z + 0.024)

anchor_basket = bpy.data.objects.new("Anchor_PoteDeGiz", None)
root.users_collection[0].objects.link(anchor_basket)
anchor_basket.parent = root
anchor_basket.matrix_parent_inverse = Matrix.Identity(4)
anchor_basket.empty_display_size = 0.05
anchor_basket.location = (-(BOARD_W * 0.5 + SHELF_W * 0.5), 0.22, SHELF_Z + 0.024)

cesta = new_object("CestaDeGizes")
bm = bmesh.new()
add_box(bm, (-(BOARD_W * 0.5 + SHELF_W * 0.5), 0.22, SHELF_Z + 0.105), (0.26, 0.26, 0.13), 0.0, 0)
finish(cesta, bm, [MAT_DARK])

for index in range(6):
    giz = new_object("Giz_" + str(index + 1))
    bm = bmesh.new()
    angle = index * math.pi / 3.0
    add_box(bm, (-(BOARD_W * 0.5 + SHELF_W * 0.5) + math.cos(angle) * 0.05,
                 0.22 + math.sin(angle) * 0.05, SHELF_Z + 0.19),
            (0.024, 0.024, 0.11), 0.0, 0)
    finish(giz, bm, [MAT_GIZ])

for obj in root.children_recursive:
    if obj.type == 'MESH':
        obj.data.update()

bpy.ops.wm.save_as_mainfile(filepath=STATION_BLEND)

root.location = (0.0, 0.0, 0.0)
for obj in bpy.context.selected_objects:
    obj.select_set(False)
root.select_set(True)
for obj in root.children_recursive:
    if obj.type in {'MESH', 'EMPTY'}:
        obj.select_set(True)
bpy.context.view_layer.objects.active = root
os.makedirs(STATION_DIR, exist_ok=True)
path = os.path.join(STATION_DIR, "MesaDoSimbolo.fbx")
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

tris = 0
for obj in root.children_recursive:
    if obj.type == 'MESH':
        tris += sum(len(p.vertices) - 2 for p in obj.data.polygons)
print("MESA_TRIANGLES", tris)
print("EXPORTED", path)
