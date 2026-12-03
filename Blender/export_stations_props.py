import bpy
import os
from mathutils import Vector

ROOT = "/home/iron/FULLIRON-ALCHEMIST"
STATION_BLEND = os.path.join(ROOT, "Blender", "Stations.blend")
PROPS_BLEND = os.path.join(ROOT, "Blender", "Props.blend")
STATION_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Stations", "Models")
PROPS_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Props", "Models")
os.makedirs(STATION_DIR, exist_ok=True)
os.makedirs(PROPS_DIR, exist_ok=True)


def export_root(root_name, output_dir):
    root = bpy.data.objects.get(root_name)
    if root is None:
        print("MISSING", root_name)
        return
    saved = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for obj in root.children_recursive:
        if obj.type in {'MESH', 'EMPTY'}:
            obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(output_dir, root_name + ".fbx")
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
    root.location = saved
    print("EXPORT", path)


bpy.ops.wm.open_mainfile(filepath=STATION_BLEND)
for name in ("Estante", "MesaDoSimbolo", "CalcinationStation", "DissolutioStation", "SublimationTable"):
    export_root(name, STATION_DIR)

bpy.ops.wm.open_mainfile(filepath=PROPS_BLEND)
for name in ("Balde", "PapirosCorrecao", "CasePistolaVarinha", "Bandeja", "PoteDeGiz"):
    export_root(name, PROPS_DIR)

print("DONE")
