import bpy
import bmesh
import math
import os
from mathutils import Matrix, Vector

ROOT = "/Users/mac04/FULLIRON-ALCHEMIST"
STATION_BLEND = os.path.join(ROOT, "Blender", "Stations.blend")
STATION_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Stations", "Models")

bpy.ops.wm.open_mainfile(filepath=STATION_BLEND)


def mat(name):
    material = bpy.data.materials.get(name)
    if material is None:
        raise SystemExit("Missing material " + name)
    return material


M_WOOD = mat("M_Est_Madeira")
M_WOOD_DARK = mat("M_Est_MadeiraEscura")
M_GOLD = mat("M_Est_Ouro")
M_STONE = mat("M_Est_Pedra")
M_STONE_DARK = mat("M_Est_PedraEscura")
M_METAL = mat("M_Est_Metal")
M_METAL_DARK = mat("M_Est_MetalEscuro")
M_LEATHER = mat("M_Est_Couro")
M_GLASS = mat("M_Est_Vidro")
M_FIRE = mat("M_Est_Fogo")
M_RED = mat("M_Est_Vermelho")
M_BLUE = mat("M_Est_Azul")
M_CRYSTAL = mat("M_Est_Cristal")


def clear_root(name):
    root = bpy.data.objects.get(name)
    if root is None:
        raise SystemExit("Missing root " + name)
    for child in list(root.children_recursive):
        bpy.data.objects.remove(child, do_unlink=True)
    return root


def new_mesh_object(name, parent, location=(0.0, 0.0, 0.0), rotation=(0.0, 0.0, 0.0)):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.location = location
    obj.rotation_euler = rotation
    return obj


def new_empty(name, parent, location):
    obj = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.location = location
    obj.empty_display_size = 0.05
    return obj


def add_box(bm, center, size, material_index, rot_x=0.0, rot_y=0.0, rot_z=0.0):
    sx, sy, sz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    rotation = (Matrix.Rotation(rot_z, 4, 'Z') @ Matrix.Rotation(rot_y, 4, 'Y')
                @ Matrix.Rotation(rot_x, 4, 'X'))
    center = Vector(center)
    corners = [
        Vector((-sx, -sy, -sz)), Vector((sx, -sy, -sz)), Vector((sx, sy, -sz)), Vector((-sx, sy, -sz)),
        Vector((-sx, -sy, sz)), Vector((sx, -sy, sz)), Vector((sx, sy, sz)), Vector((-sx, sy, sz)),
    ]
    verts = [bm.verts.new(rotation @ c + center) for c in corners]
    for face in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        f = bm.faces.new([verts[i] for i in face])
        f.material_index = material_index
        f.smooth = False


def add_cylinder(bm, center, radius, height, material_index, segments=12, axis='Z', cap=True):
    cx, cy, cz = center
    bottom = []
    top = []
    for i in range(segments):
        angle = 2.0 * math.pi * i / segments
        u = math.cos(angle) * radius
        v = math.sin(angle) * radius
        if axis == 'Z':
            bottom.append(Vector((cx + u, cy + v, cz - height * 0.5)))
            top.append(Vector((cx + u, cy + v, cz + height * 0.5)))
        elif axis == 'X':
            bottom.append(Vector((cx - height * 0.5, cy + u, cz + v)))
            top.append(Vector((cx + height * 0.5, cy + u, cz + v)))
        else:
            bottom.append(Vector((cx + u, cy - height * 0.5, cz + v)))
            top.append(Vector((cx + u, cy + height * 0.5, cz + v)))
    bv = [bm.verts.new(p) for p in bottom]
    tv = [bm.verts.new(p) for p in top]
    for i in range(segments):
        j = (i + 1) % segments
        f = bm.faces.new([bv[i], bv[j], tv[j], tv[i]])
        f.material_index = material_index
        f.smooth = False
    if cap:
        f = bm.faces.new(list(reversed(bv)))
        f.material_index = material_index
        f.smooth = False
        f = bm.faces.new(tv)
        f.material_index = material_index
        f.smooth = False


def finish(obj, bm, materials):
    bm.to_mesh(obj.data)
    bm.free()
    for material in materials:
        obj.data.materials.append(material)


# ---------------------------------------------------------------- Calcination
calc_root = clear_root("CalcinationStation")
calc_materials = [M_STONE, M_STONE_DARK, M_WOOD, M_WOOD_DARK, M_GOLD, M_METAL, M_METAL_DARK, M_GLASS, M_FIRE]

structure = new_mesh_object("Calcination_Estrutura", calc_root)
bm = bmesh.new()
STONE, STONE_DARK, WOOD, WOOD_DARK, GOLD, METAL, METAL_DARK, GLASS, FIRE = range(9)

add_box(bm, (-0.85, 0.0, 0.06), (1.06, 0.94, 0.12), STONE_DARK)
add_box(bm, (-0.85, 0.0, 0.51), (0.92, 0.80, 0.78), STONE)
add_box(bm, (-0.85, 0.0, 0.93), (1.00, 0.86, 0.08), STONE_DARK)
add_cylinder(bm, (-0.85, 0.0, 1.05), 0.34, 0.18, STONE, 8)
add_cylinder(bm, (-0.85, 0.0, 1.26), 0.135, 0.28, STONE_DARK, 10)
add_cylinder(bm, (-0.85, 0.0, 1.42), 0.19, 0.06, STONE, 10)
add_box(bm, (-0.85, -0.405, 0.55), (0.42, 0.03, 0.36), METAL_DARK)
add_box(bm, (-0.85, -0.408, 0.55), (0.30, 0.02, 0.24), FIRE)
add_box(bm, (-0.85, -0.52, 0.50), (0.62, 0.30, 0.08), STONE_DARK)
add_box(bm, (-0.85, -0.34, 0.87), (0.62, 0.10, 0.08), GOLD)

add_box(bm, (0.46, 0.0, 0.87), (1.64, 0.86, 0.08), WOOD)
add_box(bm, (0.46, -0.36, 0.80), (1.60, 0.06, 0.10), WOOD_DARK)
add_box(bm, (0.46, 0.36, 0.80), (1.60, 0.06, 0.10), WOOD_DARK)
for sx in (-0.28, 1.20):
    for sy in (-0.31, 0.31):
        add_box(bm, (sx, sy, 0.40), (0.09, 0.09, 0.80), WOOD_DARK)
add_box(bm, (0.46, 0.0, 0.22), (1.36, 0.05, 0.05), WOOD_DARK)

add_box(bm, (-0.48, 0.0, 0.95), (0.10, 0.10, 0.06), METAL_DARK)
add_box(bm, (-0.10, 0.10, 0.95), (0.10, 0.10, 0.06), METAL_DARK)
add_cylinder(bm, (0.16, 0.10, 1.17), 0.075, 0.44, GLASS, 12)
add_cylinder(bm, (0.16, 0.10, 0.94), 0.09, 0.05, METAL, 12)
add_cylinder(bm, (0.16, 0.10, 1.37), 0.09, 0.05, METAL, 12)

add_cylinder(bm, (-0.10, 0.10, 1.10), 0.045, 0.60, METAL_DARK, 8, 'X')
add_box(bm, (-0.38, 0.10, 1.14), (0.08, 0.08, 0.26), METAL_DARK)

add_box(bm, (0.70, -0.18, 0.94), (0.26, 0.18, 0.04), METAL_DARK)
add_box(bm, (0.70, -0.18, 0.95), (0.22, 0.15, 0.07), 9)
add_box(bm, (0.70, -0.18, 1.01), (0.22, 0.15, 0.05), 9)
calc_materials.append(M_LEATHER)
add_box(bm, (0.70, -0.18, 1.13), (0.03, 0.03, 0.22), METAL, 0.0, 0.0, 0.0)
add_box(bm, (0.70, -0.18, 1.25), (0.22, 0.03, 0.03), WOOD_DARK)

add_box(bm, (0.62, 0.26, 0.92), (0.05, 0.05, 0.05), GOLD)

finish(structure, bm, calc_materials)

door_pivot = new_empty("Pivot_Porta_Forno", calc_root, (-1.06, -0.42, 0.55))
door = new_mesh_object("Porta_Forno", door_pivot)
bm = bmesh.new()
add_box(bm, (0.21, 0.0, 0.0), (0.42, 0.03, 0.36), METAL_DARK)
add_box(bm, (0.21, -0.02, 0.0), (0.36, 0.02, 0.30), METAL)
finish(door, bm, [M_METAL_DARK, M_METAL])
handle = new_mesh_object("Porta_Forno_Puxador", door_pivot)
bm = bmesh.new()
add_box(bm, (0.41, -0.05, 0.0), (0.05, 0.04, 0.16), GOLD)
finish(handle, bm, [M_GOLD])

portinhola_pivot = new_empty("Pivot_Portinhola_Tubo", calc_root, (0.16, 0.02, 1.20))
portinhola = new_mesh_object("Portinhola_Tubo", portinhola_pivot)
bm = bmesh.new()
add_cylinder(bm, (0.0, 0.0, 0.0), 0.07, 0.02, 0, 10, 'Y')
finish(portinhola, bm, [M_METAL])

top_pivot = new_empty("Pivot_Tampa_Tubo", calc_root, (0.16, 0.10, 1.43))
top_cap = new_mesh_object("Tubo_Tampa", top_pivot)
bm = bmesh.new()
add_cylinder(bm, (0.0, 0.0, 0.0), 0.11, 0.05, 0, 12)
finish(top_cap, bm, [M_METAL])

blower = new_mesh_object("Soprador", calc_root)
bm = bmesh.new()
add_box(bm, (0.0, 0.0, 0.0), (0.24, 0.16, 0.03), 0)
add_box(bm, (0.0, 0.0, 0.05), (0.22, 0.14, 0.06), 1)
add_box(bm, (0.0, 0.0, 0.10), (0.22, 0.14, 0.03), 1)
add_box(bm, (0.0, 0.0, 0.19), (0.03, 0.03, 0.18), 2)
add_box(bm, (0.0, 0.0, 0.29), (0.20, 0.03, 0.03), 2)
finish(blower, bm, [M_METAL_DARK, M_LEATHER, M_WOOD_DARK])
blower.location = (0.70, -0.18, 0.91)

button = new_mesh_object("Botao_Calcinatio", calc_root)
bm = bmesh.new()
add_cylinder(bm, (0.0, 0.0, 0.0), 0.075, 0.03, 0, 12)
add_cylinder(bm, (0.0, 0.0, 0.02), 0.06, 0.02, 1, 12)
finish(button, bm, [M_RED, M_GOLD])
button.location = (0.95, -0.22, 0.92)

earth = new_mesh_object("Terra_Simbolo", calc_root)
bm = bmesh.new()
add_cylinder(bm, (0.0, 0.0, 0.0), 0.10, 0.03, 0, 10)
add_cylinder(bm, (0.0, 0.0, 0.02), 0.075, 0.012, 1, 10)
finish(earth, bm, [M_STONE_DARK, M_GOLD])
earth.location = (1.02, 0.18, 0.925)

# ---------------------------------------------------------------- Sublimation
subl_root = clear_root("SublimationTable")
subl_materials = [M_METAL_DARK, M_METAL, M_WOOD, M_WOOD_DARK, M_GOLD, M_GLASS, M_STONE, M_RED, M_BLUE, M_CRYSTAL]
structure = new_mesh_object("Sublimation_Estrutura", subl_root)
bm = bmesh.new()
DARK, METAL, WOOD, WOOD_DARK, GOLD, GLASS, STONE, RED, BLUE, CRYSTAL = range(10)

add_box(bm, (0.0, 0.0, 0.87), (2.20, 0.90, 0.08), WOOD)
add_box(bm, (0.0, -0.38, 0.80), (2.16, 0.06, 0.10), WOOD_DARK)
add_box(bm, (0.0, 0.38, 0.80), (2.16, 0.06, 0.10), WOOD_DARK)
for sx in (-0.98, 1.00):
    for sy in (-0.33, 0.33):
        add_box(bm, (sx, sy, 0.40), (0.09, 0.09, 0.80), WOOD_DARK)
add_box(bm, (0.0, 0.0, 0.22), (1.84, 0.05, 0.05), WOOD_DARK)

add_cylinder(bm, (-0.62, 0.0, 1.19), 0.33, 0.50, METAL, 16)
add_cylinder(bm, (-0.62, 0.0, 0.95), 0.35, 0.04, DARK, 16)
add_cylinder(bm, (-0.62, 0.0, 1.43), 0.35, 0.05, DARK, 16)

add_box(bm, (0.30, 0.0, 0.96), (0.62, 0.58, 0.04), DARK)
for sx in (0.03, 0.57):
    for sy in (-0.27, 0.27):
        add_box(bm, (sx, sy, 1.23), (0.04, 0.04, 0.56), DARK)
add_box(bm, (0.30, -0.27, 1.23), (0.58, 0.03, 0.03), DARK)
add_box(bm, (0.30, 0.27, 1.23), (0.58, 0.03, 0.03), DARK)
add_box(bm, (0.30, 0.0, 1.50), (0.62, 0.58, 0.04), DARK)
add_box(bm, (0.30, 0.27, 1.23), (0.55, 0.01, 0.50), GLASS)
add_box(bm, (0.03, 0.0, 1.23), (0.01, 0.50, 0.50), GLASS)

add_cylinder(bm, (-0.16, 0.0, 1.32), 0.055, 0.30, GLASS, 12, 'X')
add_cylinder(bm, (-0.28, 0.0, 1.32), 0.085, 0.05, METAL, 12, 'X')

add_cylinder(bm, (-0.62, -0.352, 1.19), 0.19, 0.02, METAL, 16, 'Y')
add_cylinder(bm, (-0.62, -0.36, 1.19), 0.155, 0.02, GLASS, 16, 'Y')

add_box(bm, (-0.30, -0.30, 0.95), (0.14, 0.14, 0.03), DARK)
add_box(bm, (0.02, -0.30, 0.95), (0.14, 0.14, 0.03), DARK)

finish(structure, bm, subl_materials)

for name, material, x in (("Alavanca_Vermelha", M_RED, -0.30), ("Alavanca_Azul", M_BLUE, 0.02)):
    lever = new_mesh_object(name, subl_root)
    bm = bmesh.new()
    add_box(bm, (0.0, 0.0, 0.02), (0.075, 0.075, 0.04), 0)
    add_box(bm, (0.0, 0.0, 0.14), (0.028, 0.028, 0.24), 1, math.radians(-18))
    add_box(bm, (0.0, -0.045, 0.26), (0.06, 0.06, 0.05), 1)
    finish(lever, bm, [M_METAL_DARK, material])
    lever.location = (x, -0.30, 0.91)

window_pivot = new_empty("Pivot_Janela_Sublimatio", subl_root, (-0.62, -0.345, 1.37))
window = new_mesh_object("Sublimation_Janela", window_pivot)
bm = bmesh.new()
add_cylinder(bm, (0.0, 0.0, -0.18), 0.155, 0.02, 0, 16, 'Y')
finish(window, bm, [M_GLASS])

lid_pivot = new_empty("Pivot_Tampa_Sublimatio", subl_root, (-0.62, 0.38, 1.46))
lid = new_mesh_object("Sublimation_Tampa", lid_pivot)
bm = bmesh.new()
add_cylinder(bm, (0.0, -0.38, 0.01), 0.37, 0.06, 0, 8)
add_cylinder(bm, (0.0, -0.38, 0.05), 0.04, 0.05, 1, 8)
finish(lid, bm, [M_METAL, M_GOLD])

front_door_pivot = new_empty("Pivot_Porta_Sublimatio", subl_root, (0.03, -0.29, 1.23))
front_door = new_mesh_object("Sublimation_Porta", front_door_pivot)
bm = bmesh.new()
add_box(bm, (0.27, -0.02, 0.0), (0.52, 0.02, 0.50), 0)
add_box(bm, (0.50, -0.05, 0.0), (0.03, 0.04, 0.10), 1)
finish(front_door, bm, [M_GLASS, M_METAL_DARK])

right_pivot = new_empty("Pivot_Porta_Direita_Sublimatio", subl_root, (0.60, 0.28, 1.23))
right_door = new_mesh_object("Sublimation_Porta_Direita", right_pivot)
bm = bmesh.new()
add_box(bm, (0.0, -0.27, 0.0), (0.02, 0.52, 0.50), 0)
add_box(bm, (0.02, -0.50, 0.0), (0.03, 0.05, 0.10), 1)
finish(right_door, bm, [M_GLASS, M_METAL_DARK])

crystals = new_empty("Cristais_Base", subl_root, (0.30, 0.0, 1.0))
for index in range(4):
    crystal = new_mesh_object("Sublimation_Cristal_" + str(index + 1), crystals)
    bm = bmesh.new()
    angle = index * math.pi * 0.5
    add_box(bm, (math.cos(angle) * 0.07, math.sin(angle) * 0.07, 0.03), (0.05, 0.05, 0.09), 0,
            0.0, 0.0, angle + math.radians(45))
    finish(crystal, bm, [M_CRYSTAL])
    crystal.location = (0.06 if index % 2 else -0.06, -0.06 if index < 2 else 0.06, 0.02)

bpy.ops.wm.save_as_mainfile(filepath=STATION_BLEND)

totals = {}
for root_name in ("CalcinationStation", "SublimationTable"):
    root = bpy.data.objects.get(root_name)
    root.location = (0.0, 0.0, 0.0)
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for obj in root.children_recursive:
        if obj.type in {'MESH', 'EMPTY'}:
            obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    triangles = 0
    for obj in root.children_recursive:
        if obj.type == 'MESH':
            triangles += sum(len(p.vertices) - 2 for p in obj.data.polygons)
    totals[root_name] = triangles
    path = os.path.join(STATION_DIR, root_name + ".fbx")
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
    print("EXPORTED", root_name, triangles)

print("TOTALS", totals)
