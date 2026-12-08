import bpy
import os

try:
    _SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
except NameError:
    _SCRIPT_DIR = os.getcwd()
ROOT = os.environ.get("FULLIRON_ROOT", os.path.dirname(_SCRIPT_DIR))
BLEND_PATH = os.path.join(ROOT, "Blender", "SalaDeAlquimia.blend")
OUT_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Environment", "Models")
os.makedirs(OUT_DIR, exist_ok=True)

EXPORT = dict(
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


def export_room():
    root = bpy.data.objects.get("SalaDeAlquimia")
    if root is None:
        print("MISSING SalaDeAlquimia")
        return
    bpy.ops.object.select_all(action='DESELECT')
    root.select_set(True)
    for obj in root.children_recursive:
        if obj.type in {'MESH', 'EMPTY'}:
            obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    path = os.path.join(OUT_DIR, "SalaDeAlquimia.fbx")
    bpy.ops.export_scene.fbx(filepath=path, **EXPORT)
    print("EXPORT", path)


def export_backdrop():
    backdrop = bpy.data.collections.get("Backdrop_Provisorio")
    if backdrop is None:
        print("MISSING Backdrop_Provisorio")
        return
    bpy.ops.object.select_all(action='DESELECT')
    selected = [obj for obj in backdrop.all_objects if obj.type in {'MESH', 'EMPTY'}]
    if not selected:
        print("EMPTY Backdrop_Provisorio")
        return
    for obj in selected:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = selected[0]
    path = os.path.join(OUT_DIR, "SalaDeAlquimia_Backdrop.fbx")
    bpy.ops.export_scene.fbx(filepath=path, **EXPORT)
    print("EXPORT", path, len(selected))


bpy.ops.wm.open_mainfile(filepath=BLEND_PATH)
export_room()
export_backdrop()
print("DONE")
