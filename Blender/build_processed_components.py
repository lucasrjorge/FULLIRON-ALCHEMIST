import bpy
import math
import os
import random
import json
import subprocess
from mathutils import Vector

ROOT = "/home/iron/FULLIRON-ALCHEMIST"
BLEND_DIR = os.path.join(ROOT, "Blender")
FBX_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Components", "Models", "Processed")
RESIDUE_FBX_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Art", "Components", "Models", "Residues")
RENDER_DIR = os.path.join(ROOT, "Docs", "Images", "ProcessedComponents")
MANIFEST_DIR = os.path.join(ROOT, "Assets", "FullironAlchemist", "Data", "ProcessedComponents")
QUICK = os.environ.get("FULLIRON_QUICK") == "1"
BLEND_PATH = os.path.join(BLEND_DIR, "ProcessedComponents_Quick.blend" if QUICK else "ProcessedComponents.blend")

for path in (BLEND_DIR, FBX_DIR, RESIDUE_FBX_DIR, RENDER_DIR, MANIFEST_DIR):
    os.makedirs(path, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0

components_collection = bpy.data.collections.new("Components")
presentation_collection = bpy.data.collections.new("Presentation")
scene.collection.children.link(components_collection)
scene.collection.children.link(presentation_collection)


def srgb_to_linear(value):
    if value <= 0.04045:
        return value / 12.92
    return ((value + 0.055) / 1.055) ** 2.4


def hex_rgb(hex_color):
    hex_color = hex_color.lstrip("#")
    return tuple(srgb_to_linear(int(hex_color[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


MATERIAL_SPECS = {}


def make_material(name, hex_color, metallic=0.0, roughness=0.5, alpha=1.0,
                  emission=None, emission_strength=0.0, ior=1.45, specular=0.5):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    color = hex_rgb(hex_color)
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["IOR"].default_value = ior
    bsdf.inputs["Alpha"].default_value = alpha
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    if "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = 0.0
    emission_hex = emission or "#000000"
    if "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = (*hex_rgb(emission_hex), 1.0)
    if "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    if alpha < 1.0:
        mat.blend_method = 'BLEND'
        mat.use_backface_culling = False
    mat.diffuse_color = (*color, alpha)
    MATERIAL_SPECS[name] = {
        "name": name,
        "hex": hex_color,
        "metallic": metallic,
        "roughness": roughness,
        "alpha": alpha,
        "emission": emission_hex,
        "emissionStrength": emission_strength,
    }
    return mat


PRIMARY_INFO = {
    "Sulfur": {
        "pt": "Enxofre", "core": "M_Sulfur", "coreHex": "#D2A62A", "coreRoughness": 0.54,
        "ember": "#FF5A1E", "crystal": "#E8D26A", "wet": "#2A2010", "residue": "#D9C56A",
        "residueDark": "#A38F3C", "motif": "rock", "size": (0.097, 0.078, 0.085),
        "crystalHabit": "needle",
    },
    "Mercury": {
        "pt": "Mercúrio", "core": "M_Mercury", "coreHex": "#CDD2D8", "coreRoughness": 0.08,
        "ember": "#7FE8C0", "crystal": "#AFC4E8", "wet": "#3A3A48", "residue": "#6E7684",
        "residueDark": "#464C5A", "motif": "droplet_cluster", "size": (0.084, 0.084, 0.073),
        "crystalHabit": "thick_prism",
    },
    "Salt": {
        "pt": "Sal", "core": "M_Salt", "coreHex": "#EDF1F3", "coreRoughness": 0.18,
        "ember": "#FFC24A", "crystal": "#DDF1FF", "wet": "#B8C8D4", "residue": "#E6E9EA",
        "residueDark": "#B9BFC2", "motif": "cube_cluster", "size": (0.074, 0.065, 0.054),
        "crystalHabit": "cube",
    },
    "Dew": {
        "pt": "Orvalho", "core": "M_DewLiquid", "coreHex": "#2E8BE0", "coreRoughness": 0.14,
        "ember": "#7FC8FF", "crystal": "#5BC8FF", "wet": "#1C4A6A", "residue": "#DDE7E4",
        "residueDark": "#A9BCB7", "motif": "droplet", "size": (0.054, 0.048, 0.099),
        "crystalHabit": "ice_needle",
    },
    "Gold": {
        "pt": "Ouro", "core": "M_Gold", "coreHex": "#F6C847", "coreRoughness": 0.13,
        "ember": "#FFD24A", "crystal": "#FFD86A", "wet": "#8A6A1A", "residue": "#F0C94A",
        "residueDark": "#B98E1E", "motif": "atom", "size": (0.076, 0.076, 0.073),
        "crystalHabit": "octahedron",
    },
    "Silver": {
        "pt": "Prata", "core": "M_Silver", "coreHex": "#D9DDE1", "coreRoughness": 0.20,
        "ember": "#F2F4FF", "crystal": "#DCE4F0", "wet": "#5A5E68", "residue": "#6E6A5A",
        "residueDark": "#3E3C34", "motif": "ingot", "size": (0.061, 0.033, 0.022),
        "crystalHabit": "blade",
    },
    "Copper": {
        "pt": "Cobre", "core": "M_CopperNugget", "coreHex": "#B5643A", "coreRoughness": 0.38,
        "ember": "#4AFF9E", "crystal": "#5AD8B0", "wet": "#2A6A4A", "residue": "#5FAE8A",
        "residueDark": "#2F6E58", "motif": "rock", "size": (0.081, 0.061, 0.052),
        "crystalHabit": "dendrite",
    },
    "Iron": {
        "pt": "Ferro", "core": "M_Iron", "coreHex": "#A2A8B0", "coreRoughness": 0.14,
        "ember": "#FFB04A", "crystal": "#A8B8D8", "wet": "#4A2A1A", "residue": "#B07A3A",
        "residueDark": "#7A4E22", "motif": "hollow_sphere", "size": (0.049, 0.049, 0.059),
        "crystalHabit": "stubby_prism",
    },
    "Tin": {
        "pt": "Estanho", "core": "M_Tin", "coreHex": "#B6BBBF", "coreRoughness": 0.30,
        "ember": "#BFD8FF", "crystal": "#D8E4F0", "wet": "#8A8A7A", "residue": "#E0E0D8",
        "residueDark": "#B8B8AC", "motif": "block", "size": (0.057, 0.057, 0.053),
        "crystalHabit": "tetragonal",
    },
    "Lead": {
        "pt": "Chumbo", "core": "M_Lead", "coreHex": "#4E545E", "coreRoughness": 0.38,
        "ember": "#6A8CFF", "crystal": "#8A8AA8", "wet": "#2A2A32", "residue": "#C9A83A",
        "residueDark": "#8A6E1E", "motif": "cube_cluster", "size": (0.082, 0.068, 0.059),
        "crystalHabit": "cubic_cluster",
    },
}

PRIMARY_ORDER = list(PRIMARY_INFO.keys())
if QUICK:
    PRIMARY_ORDER = ["Sulfur"]

CHAINS = {
    "Sulfur": {
        "Calcinatio": [("Selênio", "Se"), ("Arsênio", "As"), ("Fósforo", "P"), ("Hidrogênio", "H")],
        "Sublimatio": [("Cloro", "Cl"), ("Argônio", "Ar"), ("Neônio", "Ne")],
        "Dissolutio": [("Silício", "Si"), ("Alumínio", "Al"), ("Magnésio", "Mg")],
    },
    "Salt": {
        "Calcinatio": [("Flúor", "F"), ("Bromo", "Br"), ("Iodo", "I"), ("Astato", "At")],
        "Sublimatio": [("Lítio", "Li"), ("Sódio", "Na"), ("Potássio", "K")],
        "Dissolutio": [("Rubídio", "Rb"), ("Césio", "Cs"), ("Frâncio", "Fr")],
    },
    "Mercury": {
        "Calcinatio": [("Hélio", "He"), ("Oxigênio", "O"), ("Criptônio", "Kr"), ("Xenônio", "Xe")],
        "Sublimatio": [("Radônio", "Rn"), ("Zinco", "Zn"), ("Cádmio", "Cd")],
        "Dissolutio": [("Gálio", "Ga"), ("Índio", "In"), ("Tálio", "Tl")],
    },
    "Dew": {
        "Calcinatio": [("Berílio", "Be"), ("Boro", "B"), ("Carbono", "C"), ("Nitrogênio", "N")],
        "Sublimatio": [("Cálcio", "Ca"), ("Estrôncio", "Sr"), ("Bário", "Ba")],
        "Dissolutio": [("Germânio", "Ge"), ("Antimônio", "Sb"), ("Rádio", "Ra")],
    },
    "Gold": {
        "Calcinatio": [("Háfnio", "Hf"), ("Tântalo", "Ta"), ("Tungstênio", "W"), ("Rênio", "Re")],
        "Sublimatio": [("Irídio", "Ir"), ("Platina", "Pt"), ("Nobélio", "No")],
        "Dissolutio": [("Lawrêncio", "Lr"), ("Bóhrio", "Bh"), ("Telúrio", "Te")],
    },
    "Silver": {
        "Calcinatio": [("Lantânio", "La"), ("Cério", "Ce"), ("Praseodímio", "Pr"), ("Neodímio", "Nd")],
        "Sublimatio": [("Promécio", "Pm"), ("Samário", "Sm"), ("Európio", "Eu")],
        "Dissolutio": [("Gadolínio", "Gd"), ("Térbio", "Tb"), ("Disprósio", "Dy")],
    },
    "Copper": {
        "Calcinatio": [("Ítrio", "Y"), ("Zircônio", "Zr"), ("Nióbio", "Nb"), ("Molibdênio", "Mo")],
        "Sublimatio": [("Tecnécio", "Tc"), ("Ródio", "Rh"), ("Paládio", "Pd")],
        "Dissolutio": [("Rutherfordio", "Rf"), ("Dubnio", "Db"), ("Seabórgio", "Sg")],
    },
    "Iron": {
        "Calcinatio": [("Escândio", "Sc"), ("Titânio", "Ti"), ("Vanádio", "V"), ("Cromo", "Cr")],
        "Sublimatio": [("Manganês", "Mn"), ("Cobalto", "Co"), ("Níquel", "Ni")],
        "Dissolutio": [("Rutênio", "Ru"), ("Ósmio", "Os"), ("Hássio", "Hs")],
    },
    "Tin": {
        "Calcinatio": [("Hólmio", "Ho"), ("Érbio", "Er"), ("Túlio", "Tm"), ("Itérbio", "Yb")],
        "Sublimatio": [("Lutécio", "Lu"), ("Berquélio", "Bk"), ("Califórnio", "Cf")],
        "Dissolutio": [("Einstênio", "Es"), ("Férmio", "Fm"), ("Mendelévio", "Md")],
    },
    "Lead": {
        "Calcinatio": [("Bismuto", "Bi"), ("Polônio", "Po"), ("Actínio", "Ac"), ("Tório", "Th")],
        "Sublimatio": [("Protactínio", "Pa"), ("Urânio", "U"), ("Neptúnio", "Np")],
        "Dissolutio": [("Plutônio", "Pu"), ("Amerício", "Am"), ("Cúrio", "Cm")],
    },
}

RESIDUES = {
    "Sulfur": ("Terra de Enxofre", "Pó amarelo pálido, acre, que gruda nos dedos"),
    "Mercury": ("Terra de Mercúrio", "Limo cinza-azulado, frio, escorre devagar"),
    "Salt": ("Terra de Sal", "Cristais grandes e secos, que estalam"),
    "Dew": ("Terra de Orvalho", "Crosta fina esbranquiçada, úmida e fria"),
    "Gold": ("Terra de Ouro", "Poeira dourada impalpável, quase nada"),
    "Silver": ("Terra de Prata", "Borra cinza-escura com fios metálicos"),
    "Copper": ("Terra de Cobre", "Pó verde-azulado, macio, ácido ao cheiro"),
    "Iron": ("Terra de Ferro", "Pó ocre, seco, que se esfarela"),
    "Tin": ("Terra de Estanho", "Pó branco muito leve, voa fácil"),
    "Lead": ("Terra de Chumbo", "Escamas amarelas e brilhantes (litargírio)"),
}

# Materiais compartilhados por família/estado.
MAT_CAL1_CRUST = make_material("M_Proc_Cal1_Crust", "#3E322C", roughness=0.78)
MAT_CAL2_CRUST = make_material("M_Proc_Cal2_Crust", "#2A211D", roughness=0.70)
MAT_CAL3_ASH = make_material("M_Proc_Cal3_Ash", "#B8B2A6", roughness=0.88)
MAT_CAL3_ASH_DEEP = make_material("M_Proc_Cal3_AshDeep", "#6E6A62", roughness=0.92)
MAT_CAL3_CHAR = make_material("M_Proc_Cal3_Char", "#4A4640", roughness=0.82)
MAT_CAL4_SLAG = make_material("M_Proc_Cal4_Slag", "#1E1B1C", metallic=0.45, roughness=0.30)
MAT_CAL4_METAL = make_material("M_Proc_Cal4_Metal", "#6A6660", metallic=1.0, roughness=0.34)
MAT_SUB1_PALE = make_material("M_Proc_Sub1_Pale", "#B8E6F5", roughness=0.24, emission="#8FD8FF", emission_strength=0.12)
MAT_SUB1_BLUE = make_material("M_Proc_Sub1_Blue", "#7CCBEA", roughness=0.20, emission="#5AB8E0", emission_strength=0.18)
MAT_SUB2_BLUE = make_material("M_Proc_Sub2_Blue", "#2E9BE0", roughness=0.20, emission="#2E9BE0", emission_strength=0.20)
MAT_SUB2_DEEP = make_material("M_Proc_Sub2_Deep", "#0E4C86", roughness=0.24)
MAT_SUB3_CYAN = make_material("M_Proc_Sub3_IriCyan", "#63E6FF", roughness=0.12, emission="#63E6FF", emission_strength=0.40)
MAT_SUB3_MAGENTA = make_material("M_Proc_Sub3_IriMagenta", "#C46BFF", roughness=0.12, emission="#C46BFF", emission_strength=0.40)
MAT_SUB3_GOLD = make_material("M_Proc_Sub3_IriGold", "#FFD36B", roughness=0.12, emission="#FFD36B", emission_strength=0.40)
MAT_SUB3_VIOLET = make_material("M_Proc_Sub3_IriViolet", "#5A3EA8", roughness=0.14, emission="#5A3EA8", emission_strength=0.30)
MAT_SUB3_DEEP = make_material("M_Proc_Sub3_Deep", "#241E4A", roughness=0.16)
MAT_DISS2_PALE = make_material("M_Proc_Diss2_Pale", "#8FC8C0", roughness=0.34)
MAT_DISS2_CLEAR = make_material("M_Proc_Diss2_Clear", "#D8F2EC", roughness=0.12, emission="#BFF2EA", emission_strength=0.08)
MAT_DISS3_METAL = make_material("M_Proc_Diss3_Metal", "#6A7680", metallic=0.45, roughness=0.28)
MAT_DISS3_EDGE = make_material("M_Proc_Diss3_Edge", "#D8E2EA", metallic=0.55, roughness=0.12)
MAT_DISS_DRIP = make_material("M_Proc_Diss_Drip", "#15181A", roughness=0.36, specular=0.12)

PRIMARY_MATERIALS = {}
PRIMARY_EMBER = {}
PRIMARY_CRYSTAL = {}
PRIMARY_CRYSTAL_PALE = {}
PRIMARY_WET = {}
PRIMARY_RESIDUE = {}
PRIMARY_RESIDUE_DARK = {}

for key, info in PRIMARY_INFO.items():
    PRIMARY_MATERIALS[key] = make_material(
        info["core"], info["coreHex"], roughness=info["coreRoughness"],
        metallic=1.0 if key in ("Mercury", "Gold", "Silver", "Copper", "Iron", "Tin", "Lead") else 0.0,
    )
    PRIMARY_EMBER[key] = make_material(
        f"M_Proc_{key}_Ember", info["ember"], roughness=0.22,
        emission="#FF4A1A", emission_strength=0.9,
    )
    PRIMARY_CRYSTAL[key] = make_material(
        f"M_Proc_{key}_Crystal", info["crystal"], roughness=0.16,
        emission=info["crystal"], emission_strength=0.35,
    )
    PRIMARY_CRYSTAL_PALE[key] = make_material(
        f"M_Proc_{key}_CrystalPale", info["crystal"], roughness=0.22,
        emission=info["crystal"], emission_strength=0.12,
    )
    PRIMARY_WET[key] = make_material(
        f"M_Proc_{key}_Wet", info["wet"], roughness=0.06,
    )
    PRIMARY_RESIDUE[key] = make_material(
        f"M_Proc_{key}_Residue", info["residue"], roughness=0.82,
    )
    PRIMARY_RESIDUE_DARK[key] = make_material(
        f"M_Proc_{key}_ResidueDark", info["residueDark"], roughness=0.88,
    )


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


def add_uv_sphere(radius, location=(0, 0, 0), segments=24, rings=12, rotation=(0, 0, 0), scale=(1, 1, 1)):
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


def add_cylinder(radius, depth, location=(0, 0, 0), rotation=(0, 0, 0), vertices=12, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                        location=location, rotation=rotation)
    obj = bpy.context.object
    obj.scale = scale
    return obj


def add_cone(radius_top, radius_bottom, depth, location=(0, 0, 0), vertices=12, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius_bottom, radius2=radius_top,
                                    depth=depth, location=location, rotation=rotation)
    return bpy.context.object


def add_torus(major, minor, location=(0, 0, 0), rotation=(0, 0, 0), major_segments=24, minor_segments=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=major_segments, minor_segments=minor_segments,
                                     location=location, rotation=rotation)
    return bpy.context.object


def set_material(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    return obj


def set_smooth(obj, smooth=True):
    for poly in obj.data.polygons:
        poly.use_smooth = smooth
    return obj


def bevel(obj, width, segments=1, angle=0.52):
    mod = obj.modifiers.new("Bevel", 'BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    mod.angle_limit = angle
    apply_modifier(obj, mod)
    return obj


def displace(obj, strength, size=0.35, noise_depth=2):
    tex = bpy.data.textures.new(f"{obj.name}_noise", 'CLOUDS')
    tex.noise_scale = size
    tex.noise_depth = noise_depth
    mod = obj.modifiers.new("Displace", 'DISPLACE')
    mod.texture = tex
    mod.strength = strength
    mod.mid_level = 0.5
    mod.texture_coords = 'LOCAL'
    apply_modifier(obj, mod)
    return obj


def decimate(obj, ratio):
    mod = obj.modifiers.new("Decimate", 'DECIMATE')
    mod.ratio = ratio
    apply_modifier(obj, mod)
    return obj


def flatten_bottom(obj, min_z=0.0):
    for vert in obj.data.vertices:
        if vert.co.z < min_z:
            vert.co.z = min_z
    obj.data.update()
    return obj


def new_mesh(name, verts, faces, material=None, smooth=False):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    link(obj)
    if material is not None:
        set_material(obj, material)
    set_smooth(obj, smooth)
    return obj


def make_crystal(name, radius, height, sides, seed, taper=0.42, twist=0.0,
                 lean=(0.0, 0.0), tip_ratio=0.72, material=None, smooth=False):
    rng = random.Random(seed)
    verts = []
    for i in range(sides):
        angle = math.tau * i / sides
        r = radius * rng.uniform(0.72, 1.0)
        verts.append((math.cos(angle) * r, math.sin(angle) * r, 0.0))
    ring_z = height * tip_ratio
    for i in range(sides):
        angle = math.tau * i / sides + twist
        r = radius * taper * rng.uniform(0.66, 1.0)
        verts.append((math.cos(angle) * r + lean[0] * ring_z,
                      math.sin(angle) * r + lean[1] * ring_z, ring_z))
    verts.append((lean[0] * height, lean[1] * height, height))
    faces = [tuple(range(sides - 1, -1, -1))]
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, sides + j, sides + i))
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((sides + i, sides + j, 2 * sides))
    return new_mesh(name, verts, faces, material, smooth)


def make_diamond(name, radius, height, sides, seed, material=None, smooth=False):
    rng = random.Random(seed)
    verts = []
    mid_z = height * 0.46
    for i in range(sides):
        angle = math.tau * i / sides
        r = radius * rng.uniform(0.72, 1.0)
        verts.append((math.cos(angle) * r, math.sin(angle) * r, mid_z))
    verts.append((0.0, 0.0, 0.0))
    verts.append((0.0, 0.0, height))
    bottom = sides
    top = sides + 1
    faces = []
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, bottom))
        faces.append((j, i, top))
    return new_mesh(name, verts, faces, material, smooth)


def make_flake(name, radius, thickness, sides, seed, material=None):
    rng = random.Random(seed)
    angles = sorted(rng.uniform(0, math.tau) for _ in range(sides))
    verts = []
    for angle in angles:
        r = radius * rng.uniform(0.55, 1.0)
        verts.append((math.cos(angle) * r, math.sin(angle) * r, 0.0))
    for angle in angles:
        r = radius * rng.uniform(0.55, 1.0) * 0.94
        verts.append((math.cos(angle) * r, math.sin(angle) * r, thickness))
    faces = [tuple(range(sides - 1, -1, -1)), tuple(range(sides, 2 * sides))]
    for i in range(sides):
        j = (i + 1) % sides
        faces.append((i, j, sides + j, sides + i))
    return new_mesh(name, verts, faces, material, False)


def make_trapezoid(name, width, depth, height, top_scale, material=None):
    w = width * 0.5
    d = depth * 0.5
    t = top_scale
    verts = [
        (-w, -d, 0), (w, -d, 0), (w, d, 0), (-w, d, 0),
        (-w * t, -d * t, height), (w * t, -d * t, height),
        (w * t, d * t, height), (-w * t, d * t, height),
    ]
    faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return new_mesh(name, verts, faces, material, False)


def make_curve_tube(name, points, radius, material=None):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.resolution_u = 3
    curve.bevel_depth = radius
    curve.bevel_resolution = 1
    spline = curve.splines.new('POLY')
    spline.points.add(len(points) - 1)
    for index, point in enumerate(points):
        spline.points[index].co = (point[0], point[1], point[2], 1.0)
    obj = bpy.data.objects.new(name, curve)
    components_collection.objects.link(obj)
    select_only(obj)
    bpy.ops.object.convert(target='MESH')
    obj = bpy.context.object
    if material is not None:
        set_material(obj, material)
    return obj


def join_objects(objects, name):
    if not objects:
        return None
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


def dimensions(obj):
    return obj.dimensions.copy()


def surface_samples(body, count, seed):
    rng = random.Random(seed)
    verts = body.data.vertices
    if len(verts) == 0:
        return []
    normals = body.data.vertex_normals
    indices = rng.sample(range(len(verts)), min(count, len(verts)))
    result = []
    for index in indices:
        co = verts[index].co.copy()
        normal = normals[index].vector.normalized()
        result.append((co, normal))
    return result


def add_crust_plates(parts, body, material, count, seed, size=0.011, thickness=0.004, prefix="Crust"):
    rng = random.Random(seed)
    for index, (co, normal) in enumerate(surface_samples(body, count, seed)):
        flake = make_flake(f"{prefix}_{index}", size * rng.uniform(0.55, 1.2), thickness,
                           5 if rng.random() < 0.5 else 6, seed + index, material)
        rotation = normal.to_track_quat('Z', 'Y').to_euler()
        flake.rotation_euler = rotation
        flake.location = co + normal * (thickness * 0.25)
        parts.append(flake)
    return parts


def add_ember_seams(parts, body, material, count, seed, thickness=0.00035, prefix="Ember"):
    rng = random.Random(seed)
    w, d, h = body.dimensions
    for index in range(count):
        z = h * rng.uniform(0.25, 0.82)
        start = rng.uniform(0, math.tau)
        span = rng.uniform(1.0, 2.4)
        points = []
        for step in range(10):
            t = step / 9.0
            angle = start + span * t
            wobble = 1.0 + 0.05 * math.sin(t * math.tau * 2.0 + index)
            points.append((
                math.cos(angle) * w * 0.5 * wobble,
                math.sin(angle) * d * 0.5 * wobble,
                z + math.sin(t * math.pi) * h * 0.06 + rng.uniform(-0.001, 0.001),
            ))
        parts.append(make_curve_tube(f"{prefix}_{index}", points, thickness, material))
    return parts


def add_edge_cracks(parts, body, material, count, seed, radius=0.0010,
                    min_length=0.006, max_length=0.040, prefix="EdgeCrack"):
    rng = random.Random(seed)
    edges = list(body.data.edges)
    rng.shuffle(edges)
    made = 0
    for edge in edges:
        v0 = body.data.vertices[edge.vertices[0]].co
        v1 = body.data.vertices[edge.vertices[1]].co
        vec = v1 - v0
        length = vec.length
        if length < min_length or length > max_length:
            continue
        mid = (v0 + v1) * 0.5
        rotation = vec.normalized().to_track_quat('Z', 'Y').to_euler()
        seam = add_cylinder(radius * rng.uniform(0.7, 1.25), length, location=mid,
                            rotation=rotation, vertices=6)
        apply_transform(seam)
        set_material(seam, material)
        parts.append(seam)
        made += 1
        if made >= count:
            break
    return parts


def add_ember_faces(body, material, ratio, seed):
    if material.name not in [m.name for m in body.data.materials if m is not None]:
        body.data.materials.append(material)
    slot = len(body.data.materials) - 1
    rng = random.Random(seed)
    for poly in body.data.polygons:
        if rng.random() < ratio:
            poly.material_index = slot
    return body


def add_crack_strips(parts, body, material, count, seed, length=0.016, width=0.0028, prefix="Crack"):
    rng = random.Random(seed)
    for index, (co, normal) in enumerate(surface_samples(body, count, seed + 3)):
        strip = make_flake(f"{prefix}_{index}", width, 0.00025, 5, seed + index, material)
        strip.scale.x = length / width * rng.uniform(0.6, 1.3)
        strip.scale.y = rng.uniform(0.75, 1.15)
        rotation = normal.to_track_quat('Z', 'Y').to_euler()
        strip.rotation_euler = rotation
        strip.rotation_euler.rotate_axis('Z', rng.uniform(0, math.tau))
        strip.location = co - normal * 0.0001
        parts.append(strip)
    return parts


def add_wet_strands(parts, body, material, count, seed, prefix="Strand"):
    rng = random.Random(seed)
    w, d, h = body.dimensions
    for index in range(count):
        angle = rng.uniform(0, math.tau)
        x = math.cos(angle) * w * rng.uniform(0.36, 0.48)
        y = math.sin(angle) * d * rng.uniform(0.36, 0.48)
        z0 = h * rng.uniform(0.25, 0.50)
        points = [
            (x, y, z0),
            (x * 1.05, y * 1.05, z0 * 0.55),
            (x * 1.10, y * 1.10, 0.006),
        ]
        strand = make_curve_tube(f"{prefix}_{index}", points, 0.0018, material)
        parts.append(strand)
        bead = add_uv_sphere(rng.uniform(0.002, 0.004),
                             location=(x * 1.10, y * 1.10, 0.004),
                             segments=12, rings=8, scale=(1.0, 1.0, 0.65))
        apply_transform(bead)
        set_material(bead, material)
        set_smooth(bead, True)
        parts.append(bead)
    return parts


def add_pits(parts, body, material, count, seed, radius=0.008, prefix="Pit"):
    rng = random.Random(seed)
    for index, (co, normal) in enumerate(surface_samples(body, count, seed + 7)):
        pit = add_ico(2, radius * rng.uniform(0.7, 1.2), location=co - normal * radius * 0.25,
                      scale=(1.0, 1.0, 0.30))
        apply_transform(pit)
        rotation = normal.to_track_quat('Z', 'Y').to_euler()
        pit.rotation_euler = rotation
        apply_transform(pit)
        set_material(pit, material)
        set_smooth(pit, True)
        parts.append(pit)
    return parts


def add_drips(parts, body, material, count, seed, prefix="Drip"):
    rng = random.Random(seed)
    w, d, h = body.dimensions
    for index in range(count):
        angle = rng.uniform(0, math.tau)
        radius = 0.42
        x = math.cos(angle) * w * radius
        y = math.sin(angle) * d * radius
        length = rng.uniform(0.018, 0.038)
        anchor_z = max(length * 0.7, h * rng.uniform(0.30, 0.60))
        drip = add_cone(0.0018, rng.uniform(0.0045, 0.0080), length,
                        location=(x, y, anchor_z - length * 0.5), vertices=8)
        apply_transform(drip)
        set_material(drip, material)
        set_smooth(drip, True)
        parts.append(drip)
    return parts


def build_motif(primary, scale=1.0, seed=0, material=None, size_override=None):
    info = PRIMARY_INFO[primary]
    w, d, h = size_override or info["size"]
    w *= scale
    d *= scale
    h *= scale
    mat = material or PRIMARY_MATERIALS[primary]
    rng = random.Random(seed)
    parts = []

    if info["motif"] == "rock":
        body = add_ico(3, 1.0, location=(0, 0, h * 0.5), scale=(w * 0.5, d * 0.5, h * 0.5))
        apply_transform(body)
        displace(body, min(w, d) * 0.14, size=0.22, noise_depth=3)
        decimate(body, 0.38)
        flatten_bottom(body)
        set_material(body, mat)
        parts.append(body)
        for index in range(2):
            lobe = add_ico(2, 1.0,
                           location=(rng.uniform(-w * 0.28, w * 0.28),
                                     rng.uniform(-d * 0.28, d * 0.28), h * rng.uniform(0.15, 0.35)),
                           scale=(w * rng.uniform(0.14, 0.24), d * rng.uniform(0.14, 0.24),
                                  h * rng.uniform(0.12, 0.22)))
            apply_transform(lobe)
            displace(lobe, min(w, d) * 0.07, size=0.18)
            decimate(lobe, 0.55)
            flatten_bottom(lobe)
            set_material(lobe, mat)
            parts.append(lobe)
        if primary == "Sulfur":
            for index in range(4):
                crystal = make_crystal(f"SulfurMotifCrystal_{index}", w * 0.035,
                                       h * rng.uniform(0.22, 0.42), 6, seed + index,
                                       taper=0.35, material=PRIMARY_CRYSTAL_PALE[primary])
                crystal.location = (rng.uniform(-w * 0.26, w * 0.26),
                                    rng.uniform(-d * 0.26, d * 0.26), h * 0.55)
                crystal.rotation_euler = (rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4),
                                          rng.uniform(0, math.tau))
                parts.append(crystal)
        if primary == "Copper":
            for index in range(5):
                bubble = add_ico(1, w * rng.uniform(0.03, 0.055),
                                 location=(rng.uniform(-w * 0.36, w * 0.36),
                                           rng.uniform(-d * 0.36, d * 0.36), h * rng.uniform(0.25, 0.7)))
                apply_transform(bubble)
                set_material(bubble, mat)
                parts.append(bubble)

    elif info["motif"] == "droplet_cluster":
        for index, spec in enumerate(((0.0, 0.0, 0.55, 0.24), (-0.22, 0.12, 0.35, 0.16),
                                      (0.20, -0.10, 0.30, 0.14))):
            sx, sy, sz, rr = spec
            drop = add_uv_sphere(1.0, location=(sx * w, sy * d, h * (0.45 + sz * 0.4)),
                                 segments=20, rings=12, scale=(w * rr, d * rr * 0.9, h * 0.5))
            apply_transform(drop)
            displace(drop, min(w, d) * 0.035, size=0.18)
            flatten_bottom(drop)
            set_material(drop, mat)
            set_smooth(drop, True)
            parts.append(drop)
        for index in range(4):
            bead = add_uv_sphere(w * rng.uniform(0.035, 0.06),
                                 location=(rng.uniform(-w * 0.3, w * 0.3),
                                           rng.uniform(-d * 0.3, d * 0.3), h * rng.uniform(0.1, 0.5)),
                                 segments=16, rings=8)
            apply_transform(bead)
            set_material(bead, mat)
            set_smooth(bead, True)
            parts.append(bead)

    elif info["motif"] == "cube_cluster":
        count = 9 if primary == "Salt" else 7
        for index in range(count):
            size = w * rng.uniform(0.12, 0.30) if index else w * 0.44
            x = rng.uniform(-w * 0.26, w * 0.26) if index else 0.0
            y = rng.uniform(-d * 0.26, d * 0.26) if index else 0.0
            z = size * 0.5 + (h * 0.18 if index else 0.0)
            cube = add_cube(size, location=(x, y, z),
                            rotation=(rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25),
                                      rng.uniform(0, math.tau)))
            apply_transform(cube)
            bevel(cube, size * 0.08, segments=1)
            set_material(cube, mat)
            parts.append(cube)
        if primary == "Lead":
            matrix = add_ico(2, 1.0, location=(0, 0, h * 0.18),
                             scale=(w * 0.48, d * 0.48, h * 0.22))
            apply_transform(matrix)
            displace(matrix, min(w, d) * 0.10, size=0.22)
            decimate(matrix, 0.45)
            flatten_bottom(matrix)
            set_material(matrix, PRIMARY_MATERIALS["Lead"])
            parts.append(matrix)

    elif info["motif"] == "droplet":
        drop = add_uv_sphere(1.0, location=(0, 0, h * 0.44), segments=20, rings=12,
                             scale=(w * 0.46, d * 0.46, h * 0.42))
        apply_transform(drop)
        displace(drop, min(w, d) * 0.025, size=0.2)
        flatten_bottom(drop)
        set_material(drop, mat)
        set_smooth(drop, True)
        parts.append(drop)
        neck = add_cone(w * 0.22, w * 0.42, h * 0.14, location=(0, 0, h * 0.82), vertices=12)
        apply_transform(neck)
        set_material(neck, mat)
        set_smooth(neck, True)
        parts.append(neck)

    elif info["motif"] == "atom":
        core = add_uv_sphere(w * 0.30, location=(0, 0, h * 0.52), segments=24, rings=12)
        apply_transform(core)
        set_material(core, mat)
        set_smooth(core, True)
        parts.append(core)
        for index, rotation in enumerate(((math.radians(6), 0, math.radians(8)),
                                          (math.radians(68), math.radians(9), math.radians(26)))):
            ring = add_torus(w * 0.46, w * 0.035, location=(0, 0, h * 0.52), rotation=rotation,
                             major_segments=28, minor_segments=6)
            apply_transform(ring)
            set_material(ring, mat)
            parts.append(ring)

    elif info["motif"] == "ingot":
        body = make_trapezoid("SilverIngot", w, d, h, 0.78, mat)
        body.location = (0, 0, 0)
        parts.append(body)
        bevel(body, min(w, d) * 0.08, segments=1)

    elif info["motif"] == "hollow_sphere":
        body = add_uv_sphere(1.0, location=(0, 0, h * 0.5), segments=24, rings=14,
                              scale=(w * 0.5, d * 0.5, h * 0.5))
        apply_transform(body)
        set_material(body, mat)
        set_smooth(body, True)
        parts.append(body)
        for index in range(4):
            angle = math.tau * index / 4 + 0.3
            hole = add_cylinder(w * 0.10, w * 0.05,
                                location=(math.cos(angle) * w * 0.44, math.sin(angle) * d * 0.44, h * 0.5),
                                rotation=(math.radians(90), 0, angle), vertices=12)
            apply_transform(hole)
            set_material(hole, PRIMARY_WET["Iron"])
            parts.append(hole)

    elif info["motif"] == "block":
        body = add_cube(1.0, location=(0, 0, h * 0.5), scale=(w, d, h))
        apply_transform(body)
        bevel(body, min(w, d) * 0.06, segments=1)
        set_material(body, mat)
        parts.append(body)
        for index in range(3):
            groove = add_cube(1.0, location=(0, 0, h * (0.25 + index * 0.2)),
                              scale=(w * 1.02, d * 0.06, h * 0.035))
            apply_transform(groove)
            set_material(groove, PRIMARY_WET["Tin"])
            parts.append(groove)

    return parts


def add_crystal_cluster(parts, primary, tier, seed, base_scale=0.36):
    info = PRIMARY_INFO[primary]
    habit = info["crystalHabit"]
    rng = random.Random(seed)
    tiers = {
        "needle": ((7, 0.040, 0.0045), (13, 0.072, 0.0062), (16, 0.096, 0.0075)),
        "thick_prism": ((6, 0.042, 0.011), (10, 0.078, 0.015), (13, 0.100, 0.019)),
        "cube": ((8, 0.034, 0.012), (14, 0.056, 0.017), (18, 0.078, 0.022)),
        "ice_needle": ((7, 0.044, 0.0040), (12, 0.080, 0.0055), (15, 0.104, 0.0068)),
        "octahedron": ((5, 0.042, 0.014), (10, 0.070, 0.019), (14, 0.094, 0.024)),
        "blade": ((7, 0.040, 0.014), (12, 0.068, 0.019), (16, 0.092, 0.024)),
        "dendrite": ((7, 0.036, 0.0060), (12, 0.064, 0.0080), (17, 0.086, 0.0100)),
        "stubby_prism": ((6, 0.034, 0.009), (11, 0.060, 0.013), (15, 0.080, 0.017)),
        "tetragonal": ((6, 0.036, 0.010), (11, 0.062, 0.014), (15, 0.082, 0.018)),
        "cubic_cluster": ((7, 0.034, 0.013), (12, 0.060, 0.018), (16, 0.080, 0.023)),
    }
    count, height, radius = tiers[habit][tier - 1]
    if tier == 1:
        material = [MAT_SUB1_PALE, MAT_SUB1_BLUE]
    elif tier == 2:
        material = [MAT_SUB2_BLUE, MAT_SUB2_DEEP]
    else:
        material = [MAT_SUB3_CYAN, MAT_SUB3_MAGENTA, MAT_SUB3_GOLD, MAT_SUB3_VIOLET]

    for index in range(count):
        angle = rng.uniform(0, math.tau)
        distance = rng.uniform(0.0, 0.038) * (0.7 + tier * 0.18)
        x = math.cos(angle) * distance
        y = math.sin(angle) * distance
        h = height * rng.uniform(0.55, 1.25)
        r = radius * rng.uniform(0.65, 1.15)
        mat = material if not isinstance(material, list) else material[index % len(material)]
        if habit == "cube":
            size = r * 2.0
            crystal = add_cube(size, location=(x, y, size * 0.5),
                               rotation=(rng.uniform(-0.22, 0.22), rng.uniform(-0.22, 0.22),
                                         rng.uniform(0, math.tau)))
            apply_transform(crystal)
            bevel(crystal, size * 0.08, segments=1)
            set_material(crystal, mat)
        elif habit == "octahedron":
            crystal = make_diamond(f"Octa_{index}", r * 1.2, h, 4, seed + index, mat, True)
            crystal.location = (x, y, r * 0.15)
            crystal.rotation_euler = (rng.uniform(-0.35, 0.35), rng.uniform(-0.35, 0.35),
                                      rng.uniform(0, math.tau))
        elif habit == "blade":
            crystal = make_crystal(f"Blade_{index}", r * 1.4, h, 4, seed + index,
                                   taper=0.25, material=mat)
            crystal.location = (x, y, 0.004)
            crystal.rotation_euler = (rng.uniform(-0.35, 0.35)+0.15,
                                      rng.uniform(-0.35, 0.35)-0.1, rng.uniform(0, math.tau))
        elif habit == "tetragonal":
            crystal = make_crystal(f"Tetr_{index}", r, h, 4, seed + index,
                                   taper=0.72, tip_ratio=0.88, material=mat)
            crystal.location = (x, y, 0.004)
            crystal.rotation_euler = (rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18),
                                      rng.uniform(0, math.tau))
        elif habit == "dendrite":
            crystal = make_crystal(f"Dendrite_{index}", r, h, 5, seed + index,
                                   taper=0.20, material=mat)
            crystal.location = (x, y, 0.004)
            crystal.rotation_euler = (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5),
                                      rng.uniform(0, math.tau))
            if index % 2 == 0:
                branch = make_crystal(f"DendriteBranch_{index}", r * 0.55, h * 0.45, 5,
                                      seed + index + 100, taper=0.2, material=mat)
                branch.location = (x + rng.uniform(-0.012, 0.012),
                                   y + rng.uniform(-0.012, 0.012), h * rng.uniform(0.25, 0.55))
                branch.rotation_euler = (rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8),
                                         rng.uniform(0, math.tau))
                parts.append(branch)
        else:
            crystal = make_crystal(f"Crystal_{index}", r, h, 6 if habit in ("needle", "ice_needle", "thick_prism") else 5,
                                   seed + index, taper=0.35 if habit != "thick_prism" else 0.55,
                                   material=mat)
            crystal.location = (x, y, 0.004)
            crystal.rotation_euler = (rng.uniform(-0.35, 0.35), rng.uniform(-0.35, 0.35),
                                      rng.uniform(0, math.tau))
        parts.append(crystal)

    if tier == 3:
        central = make_diamond("CentralDiamond", 0.026, 0.102, 6, seed + 500,
                               MAT_SUB3_CYAN, True)
        central.location = (0.0, 0.0, 0.004)
        central.rotation_euler = (0.0, 0.0, rng.uniform(0, math.tau))
        parts.append(central)
    else:
        central = make_crystal("CentralCrystal", 0.012 if tier == 2 else 0.008,
                               0.094 if tier == 2 else 0.062, 6, seed + 500,
                               taper=0.48,
                               material=MAT_SUB2_DEEP if tier == 2 else MAT_SUB1_BLUE)
        central.location = (0.0, 0.0, 0.004)
        central.rotation_euler = (0.0, 0.0, rng.uniform(0, math.tau))
        parts.append(central)

    for index in range(2 if tier == 1 else 3):
        angle = rng.uniform(0, math.tau)
        distance = rng.uniform(0.008, 0.028)
        accent = make_crystal(f"Accent_{index}", radius * rng.uniform(0.55, 0.9),
                              height * rng.uniform(0.35, 0.62), 5, seed + 300 + index,
                              taper=0.30, material=PRIMARY_CRYSTAL[primary])
        accent.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.004)
        accent.rotation_euler = (rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4),
                                 rng.uniform(0, math.tau))
        parts.append(accent)

    if tier == 3:
        for index in range(3):
            shard = make_diamond(f"Floating_{index}", radius * rng.uniform(1.3, 2.2),
                                 height * rng.uniform(0.5, 0.9), 5, seed + 50 + index,
                                 [MAT_SUB3_CYAN, MAT_SUB3_MAGENTA, MAT_SUB3_GOLD][index % 3], True)
            shard.location = (rng.uniform(-0.045, 0.045), rng.uniform(-0.045, 0.045),
                              height * rng.uniform(0.65, 0.95))
            shard.rotation_euler = (rng.uniform(-0.9, 0.9), rng.uniform(-0.9, 0.9),
                                    rng.uniform(0, math.tau))
            parts.append(shard)

    for index in range(4 + tier * 2):
        shard = make_flake(f"Shard_{index}", radius * rng.uniform(0.7, 1.8), 0.002, 5,
                           seed + 70 + index,
                           material if not isinstance(material, list) else material[index % len(material)])
        angle = rng.uniform(0, math.tau)
        distance = rng.uniform(0.035, 0.075)
        shard.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.002)
        shard.rotation_euler = (rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2),
                                rng.uniform(0, math.tau))
        parts.append(shard)


def add_primary_chips(parts, primary, count, seed, z_min=0.004, z_max=0.030):
    rng = random.Random(seed)
    mat = PRIMARY_MATERIALS[primary]
    for index in range(count):
        size = rng.uniform(0.006, 0.014)
        angle = rng.uniform(0, math.tau)
        distance = rng.uniform(0.0, 0.036)
        x = math.cos(angle) * distance
        y = math.sin(angle) * distance
        z = rng.uniform(z_min, z_max)
        if primary == "Gold":
            chip = add_torus(size * 0.7, size * 0.16, location=(x, y, z),
                             rotation=(rng.uniform(-1.2, 1.2), rng.uniform(-1.2, 1.2),
                                       rng.uniform(0, math.tau)),
                             major_segments=16, minor_segments=5)
            apply_transform(chip)
        elif primary == "Silver":
            chip = make_trapezoid(f"AshSilverChip_{index}", size * 1.6, size, size * 0.6,
                                  0.78, mat)
            chip.location = (x, y, z)
            chip.rotation_euler = (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5),
                                   rng.uniform(0, math.tau))
        elif primary in ("Salt", "Tin", "Lead"):
            chip = add_cube(size, location=(x, y, z),
                            rotation=(rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5),
                                      rng.uniform(0, math.tau)))
            apply_transform(chip)
            bevel(chip, size * 0.08, segments=1)
        elif primary in ("Dew", "Mercury", "Iron"):
            chip = add_uv_sphere(size * 0.55, location=(x, y, z), segments=14, rings=8,
                                 scale=(1.0, 0.9, 0.7))
            apply_transform(chip)
            set_smooth(chip, True)
        else:
            chip = add_ico(1, size * 0.6, location=(x, y, z), scale=(1.0, 0.9, 0.6))
            apply_transform(chip)
        if chip.data.materials:
            chip.data.materials.clear()
        set_material(chip, mat)
        parts.append(chip)
    return parts


def build_calcinatio(primary, tier, seed):
    rng = random.Random(seed)
    parts = []
    if tier == 1:
        motif = build_motif(primary, 0.86, seed, MAT_CAL1_CRUST)
        body = motif[0]
        parts.extend(motif)
        add_crust_plates(parts, body, MAT_CAL2_CRUST, 10, seed + 1, size=0.009, thickness=0.003)
        add_crust_plates(parts, body, PRIMARY_MATERIALS[primary], 5, seed + 11,
                         size=0.008, thickness=0.003, prefix="Unburnt")
        add_edge_cracks(parts, body, PRIMARY_EMBER[primary], 28, seed + 2, radius=0.0007)
        for index in range(4):
            patch = add_ico(2, 0.010, location=(rng.uniform(-0.02, 0.02),
                                               rng.uniform(-0.02, 0.02), 0.035),
                            scale=(1.0, 0.8, 0.35))
            apply_transform(patch)
            set_material(patch, PRIMARY_MATERIALS[primary])
            parts.append(patch)
    elif tier == 2:
        fragments = ((0.0, 0.0, 0.72, 0.0), (-0.026, 0.016, 0.58, 1.4),
                     (0.028, -0.012, 0.48, 2.8))
        base = add_ico(2, 1.0, location=(0, 0, 0.004), scale=(0.060, 0.050, 0.008))
        apply_transform(base)
        displace(base, 0.006, size=0.20)
        flatten_bottom(base)
        set_material(base, MAT_CAL2_CRUST)
        parts.append(base)
        for index, (x, y, scale, rot) in enumerate(fragments):
            fragment = build_motif(primary, scale, seed + index * 13,
                                   MAT_CAL2_CRUST)
            body = fragment[0]
            for obj in fragment:
                obj.location.x += x
                obj.location.y += y
                obj.rotation_euler.z += rot
            parts.extend(fragment)
            add_crust_plates(parts, body, MAT_CAL1_CRUST, 10, seed + 20 + index,
                             size=0.011, thickness=0.004)
            add_edge_cracks(parts, body, PRIMARY_EMBER[primary], 20, seed + 30 + index,
                            radius=0.0008)
        for index in range(9):
            angle = rng.uniform(0, math.tau)
            blade = make_crystal(f"CalBlade_{index}", rng.uniform(0.004, 0.007),
                                 rng.uniform(0.024, 0.052), 5,
                                 seed + 40 + index, taper=0.2,
                                 material=PRIMARY_EMBER[primary] if index % 3 == 0
                                 else PRIMARY_CRYSTAL[primary])
            blade.location = (math.cos(angle) * rng.uniform(0.0, 0.035),
                              math.sin(angle) * rng.uniform(0.0, 0.035), 0.004)
            blade.rotation_euler = (rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6),
                                    rng.uniform(0, math.tau))
            parts.append(blade)
        for index in range(10):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.040, 0.072)
            shard = make_flake(f"CalShard_{index}", rng.uniform(0.006, 0.014), 0.003, 5,
                               seed + 60 + index, MAT_CAL2_CRUST if index % 3
                               else PRIMARY_MATERIALS[primary])
            shard.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.002)
            shard.rotation_euler = (rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2),
                                    rng.uniform(0, math.tau))
            parts.append(shard)
    elif tier == 3:
        w, d, h = PRIMARY_INFO[primary]["size"]
        base = add_ico(2, 1.0, location=(0, 0, h * 0.045),
                       scale=(w * 0.50, d * 0.50, h * 0.10))
        apply_transform(base)
        displace(base, min(w, d) * 0.12, size=0.20)
        decimate(base, 0.40)
        flatten_bottom(base)
        set_material(base, MAT_CAL3_ASH_DEEP)
        parts.append(base)
        for index in range(90):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 1.0) ** 0.65
            flake = make_flake(f"AshFlake_{index}", rng.uniform(0.004, 0.018), 0.0012, 5,
                               seed + 100 + index,
                               MAT_CAL3_ASH if index % 5 else MAT_CAL3_CHAR)
            flake.location = (math.cos(angle) * w * 0.52 * distance,
                              math.sin(angle) * d * 0.52 * distance,
                              rng.uniform(0.002, h * 0.20) * (1.0 - distance * 0.55))
            flake.rotation_euler = (rng.uniform(-1.3, 1.3), rng.uniform(-1.3, 1.3),
                                    rng.uniform(0, math.tau))
            parts.append(flake)
        for index in range(9):
            chunk = add_ico(2, rng.uniform(0.008, 0.017),
                            location=(rng.uniform(-w * 0.40, w * 0.40),
                                      rng.uniform(-d * 0.40, d * 0.40),
                                      rng.uniform(0.004, 0.012)),
                            scale=(1.0, 0.8, 0.65))
            apply_transform(chunk)
            set_material(chunk, MAT_CAL3_CHAR)
            parts.append(chunk)
        add_primary_chips(parts, primary, 5, seed + 180, z_min=0.008, z_max=0.028)
        add_edge_cracks(parts, base, PRIMARY_EMBER[primary], 7, seed + 150, radius=0.0005)
    else:
        motif = build_motif(primary, 1.0, seed, PRIMARY_WET[primary])
        body = motif[0]
        for obj in motif:
            obj.scale.z *= 0.74
        parts.extend(motif)
        add_edge_cracks(parts, body, PRIMARY_EMBER[primary], 24, seed + 200, radius=0.0008)
        for index in range(7):
            height = rng.uniform(0.070, 0.125)
            bx = rng.uniform(-0.022, 0.022)
            by = rng.uniform(-0.020, 0.020)
            bz = height * 0.5 - 0.004
            brot = (rng.uniform(-0.20, 0.20), rng.uniform(-0.20, 0.20), rng.uniform(0, math.tau))
            bar = add_cube(1.0, location=(bx, by, bz), rotation=brot,
                           scale=(rng.uniform(0.009, 0.016), rng.uniform(0.009, 0.016), height))
            apply_transform(bar)
            bevel(bar, 0.0022, segments=1)
            set_material(bar, (PRIMARY_MATERIALS[primary] if index % 3 == 0 else
                               PRIMARY_CRYSTAL[primary] if index % 3 == 1 else MAT_CAL4_METAL))
            parts.append(bar)
            if index < 3:
                cap = add_cube(1.0, location=(bx, by, bz + height * 0.5 - 0.003),
                               rotation=brot, scale=(0.017, 0.017, 0.004))
                apply_transform(cap)
                set_material(cap, PRIMARY_EMBER[primary])
                parts.append(cap)
        for index in range(9):
            shard = make_flake(f"SlagShard_{index}", rng.uniform(0.010, 0.020), 0.003, 5,
                               seed + 220 + index, MAT_CAL4_SLAG)
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.045, 0.072)
            shard.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.002)
            shard.rotation_euler = (rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15),
                                    rng.uniform(0, math.tau))
            parts.append(shard)
    return parts


def build_sublimatio(primary, tier, seed):
    parts = []
    base = build_motif(primary, (0.36, 0.32, 0.27)[tier - 1], seed, PRIMARY_MATERIALS[primary])
    for obj in base:
        obj.scale.z *= 0.55
    parts.extend(base)
    rng = random.Random(seed + 3)
    for index in range(3 + tier):
        angle = rng.uniform(0, math.tau)
        distance = rng.uniform(0.020, 0.048)
        chip = make_flake(f"SubBaseChip_{index}", rng.uniform(0.005, 0.011), 0.0025, 5,
                          seed + 30 + index, PRIMARY_MATERIALS[primary])
        chip.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.003)
        chip.rotation_euler = (rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4),
                               rng.uniform(0, math.tau))
        parts.append(chip)
    add_crystal_cluster(parts, primary, tier, seed + 7, 0.36)
    return parts


def build_dissolutio(primary, tier, seed):
    rng = random.Random(seed)
    parts = []
    if tier == 1:
        motif = build_motif(primary, 0.84, seed, PRIMARY_WET[primary])
        body = motif[0]
        parts.extend(motif)
        add_pits(parts, body, MAT_DISS_DRIP, 11, seed + 1, radius=0.012)
        add_drips(parts, body, PRIMARY_WET[primary], 7, seed + 2)
        add_wet_strands(parts, body, PRIMARY_WET[primary], 3, seed + 5)
        for index in range(4):
            patch = make_flake(f"DissPatch_{index}", rng.uniform(0.007, 0.013), 0.003, 5,
                               seed + 60 + index, PRIMARY_MATERIALS[primary])
            patch.location = (rng.uniform(-0.028, 0.028), rng.uniform(-0.028, 0.028),
                              rng.uniform(0.015, 0.045))
            patch.rotation_euler = (rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8),
                                    rng.uniform(0, math.tau))
            parts.append(patch)
        stain = make_flake("WetStain", 0.050, 0.0012, 10, seed + 600, MAT_DISS_DRIP)
        stain.location = (0.0, 0.0, 0.0010)
        stain.rotation_euler = (0, 0, rng.uniform(0, math.tau))
        parts.append(stain)
        puddle = make_flake("WetPuddle", 0.014, 0.0012, 8, seed + 601, MAT_DISS_DRIP)
        puddle.location = (0.036, 0.018, 0.0012)
        puddle.rotation_euler = (0, 0, rng.uniform(0, math.tau))
        parts.append(puddle)
    elif tier == 2:
        motif = build_motif(primary, 0.66, seed, MAT_DISS2_PALE)
        body = motif[0]
        for obj in motif:
            obj.scale.z *= 0.82
            set_smooth(obj, False)
        parts.extend(motif)
        add_pits(parts, body, MAT_DISS2_CLEAR, 6, seed + 4, radius=0.010)
        add_drips(parts, body, MAT_DISS2_CLEAR, 4, seed + 3)
        for index in range(9):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.020, 0.058)
            chunk = add_ico(1, rng.uniform(0.009, 0.019),
                            location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                      rng.uniform(0.006, 0.020)),
                            scale=(1.0, 0.85, 0.55))
            apply_transform(chunk)
            displace(chunk, 0.003, size=0.15)
            set_material(chunk, MAT_DISS2_PALE if index % 3 else MAT_DISS2_CLEAR)
            set_smooth(chunk, index % 2 == 0)
            parts.append(chunk)
        for index in range(2):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.024, 0.042)
            chunk = add_ico(2, rng.uniform(0.016, 0.024),
                            location=(math.cos(angle) * distance, math.sin(angle) * distance, 0.012),
                            scale=(1.0, 0.8, 0.5))
            apply_transform(chunk)
            set_material(chunk, MAT_DISS2_PALE)
            set_smooth(chunk, False)
            parts.append(chunk)
        for index in range(6):
            angle = rng.uniform(0, math.tau)
            facet = make_crystal(f"DissFacet_{index}", rng.uniform(0.004, 0.008),
                                 rng.uniform(0.012, 0.026), 5, seed + 10 + index,
                                 taper=0.35, material=PRIMARY_CRYSTAL_PALE[primary])
            facet.location = (math.cos(angle) * rng.uniform(0.015, 0.045),
                              math.sin(angle) * rng.uniform(0.015, 0.045), 0.004)
            facet.rotation_euler = (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5),
                                    rng.uniform(0, math.tau))
            parts.append(facet)
        for index in range(3):
            patch = add_ico(1, rng.uniform(0.006, 0.009),
                            location=(rng.uniform(-0.018, 0.018), rng.uniform(-0.018, 0.018),
                                      rng.uniform(0.015, 0.030)), scale=(1.0, 0.9, 0.5))
            apply_transform(patch)
            set_material(patch, PRIMARY_MATERIALS[primary])
            parts.append(patch)
        stain = make_flake("WetStain2", 0.052, 0.0010, 10, seed + 620, MAT_DISS2_CLEAR)
        stain.location = (0.0, 0.0, 0.0008)
        stain.rotation_euler = (0, 0, rng.uniform(0, math.tau))
        parts.append(stain)
        puddle = make_flake("WetPuddle2", 0.015, 0.0010, 8, seed + 621, MAT_DISS2_CLEAR)
        puddle.location = (0.038, 0.016, 0.0010)
        puddle.rotation_euler = (0, 0, rng.uniform(0, math.tau))
        parts.append(puddle)
    else:
        motif = build_motif(primary, 0.50, seed, MAT_DISS3_METAL)
        body = motif[0]
        parts.extend(motif)
        for obj in motif:
            set_smooth(obj, False)
        for index in range(15):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.036)
            needle = make_crystal(f"DissNeedle_{index}", rng.uniform(0.0025, 0.0055),
                                  rng.uniform(0.024, 0.062), 5, seed + 20 + index,
                                  taper=0.12,
                                  material=MAT_DISS3_EDGE if index % 3 == 0 else MAT_DISS3_METAL)
            needle.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.004)
            needle.rotation_euler = (rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8),
                                     rng.uniform(0, math.tau))
            parts.append(needle)
        for index in range(8):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.030, 0.062)
            flake = make_flake(f"DissFlake_{index}", rng.uniform(0.007, 0.015), 0.002, 5,
                               seed + 50 + index, MAT_DISS3_EDGE if index % 2 else MAT_DISS3_METAL)
            flake.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.002)
            flake.rotation_euler = (rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3),
                                    rng.uniform(0, math.tau))
            parts.append(flake)
        for index in range(3):
            angle = rng.uniform(0, math.tau)
            crystal = make_crystal(f"DissCoreCrystal_{index}", rng.uniform(0.004, 0.007),
                                   rng.uniform(0.014, 0.028), 5, seed + 70 + index,
                                   taper=0.3, material=PRIMARY_CRYSTAL[primary])
            crystal.location = (math.cos(angle) * rng.uniform(0.008, 0.024),
                                math.sin(angle) * rng.uniform(0.008, 0.024), 0.004)
            crystal.rotation_euler = (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5),
                                      rng.uniform(0, math.tau))
            parts.append(crystal)
    return parts


def build_residue(primary, seed):
    info = PRIMARY_INFO[primary]
    rng = random.Random(seed)
    mat = PRIMARY_RESIDUE[primary]
    dark = PRIMARY_RESIDUE_DARK[primary]
    w, d, h = {
        "Sulfur": (0.080, 0.070, 0.022),
        "Mercury": (0.085, 0.075, 0.018),
        "Salt": (0.075, 0.068, 0.030),
        "Dew": (0.085, 0.075, 0.010),
        "Gold": (0.055, 0.048, 0.012),
        "Silver": (0.080, 0.070, 0.024),
        "Copper": (0.078, 0.068, 0.020),
        "Iron": (0.080, 0.070, 0.024),
        "Tin": (0.082, 0.072, 0.016),
        "Lead": (0.082, 0.072, 0.026),
    }[primary]
    parts = []

    if primary == "Dew":
        crust = add_cyl_irregular("DewCrust", w, d, 0.006, seed, mat)
        parts.append(crust)
        for index in range(7):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.035)
            drop = add_uv_sphere(rng.uniform(0.004, 0.008),
                                 location=(math.cos(angle) * distance,
                                           math.sin(angle) * distance,
                                           rng.uniform(0.004, 0.009)),
                                 segments=14, rings=8, scale=(1.0, 1.0, 0.7))
            apply_transform(drop)
            set_material(drop, MAT_DISS2_CLEAR)
            set_smooth(drop, True)
            parts.append(drop)
        for index in range(10):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.030, 0.050)
            flake = make_flake(f"DewCrustEdge_{index}", rng.uniform(0.004, 0.009), 0.0018, 5,
                               seed + 20 + index, mat)
            flake.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.002)
            flake.rotation_euler = (rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2),
                                    rng.uniform(0, math.tau))
            parts.append(flake)
        return parts

    if primary == "Salt":
        for index in range(18):
            size = rng.uniform(0.006, 0.018)
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.040)
            cube = add_cube(size, location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                             size * 0.5 + rng.uniform(0.0, 0.012)),
                            rotation=(rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4),
                                      rng.uniform(0, math.tau)))
            apply_transform(cube)
            bevel(cube, size * 0.06, segments=1)
            set_material(cube, mat if index % 4 else dark)
            parts.append(cube)
        return parts

    if primary == "Lead":
        for index in range(28):
            radius = rng.uniform(0.007, 0.015) if index < 10 else rng.uniform(0.004, 0.010)
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.045)
            flake = make_flake(f"LeadScale_{index}", radius, 0.0018, 6, seed + index,
                               mat if index % 5 else dark)
            flake.location = (math.cos(angle) * distance, math.sin(angle) * distance,
                              rng.uniform(0.002, 0.016))
            flake.rotation_euler = (rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5),
                                    rng.uniform(0, math.tau))
            parts.append(flake)
        return parts

    if primary == "Sulfur":
        base = add_ico(2, 1.0, location=(0, 0, h * 0.20), scale=(w * 0.48, d * 0.46, h * 0.24))
        apply_transform(base)
        displace(base, min(w, d) * 0.10, size=0.20)
        decimate(base, 0.38)
        flatten_bottom(base)
        set_material(base, mat)
        parts.append(base)
        for index in range(64):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.052)
            clump = add_ico(1, rng.uniform(0.002, 0.0055),
                            location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                      rng.uniform(0.004, 0.022)),
                            scale=(1.0, 0.9, 0.7))
            apply_transform(clump)
            set_material(clump, mat if index % 5 else dark)
            parts.append(clump)
        for index in range(42):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.055)
            flake = make_flake(f"SulfurDust_{index}", rng.uniform(0.003, 0.008), 0.0012, 5,
                               seed + 80 + index, mat)
            flake.location = (math.cos(angle) * distance, math.sin(angle) * distance,
                              rng.uniform(0.002, 0.012))
            flake.rotation_euler = (rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8),
                                    rng.uniform(0, math.tau))
            parts.append(flake)
        return parts

    mound = add_ico(3, 1.0, location=(0, 0, h * 0.32), scale=(w * 0.5, d * 0.5, h * 0.5))
    apply_transform(mound)
    displace(mound, min(w, d) * 0.06, size=0.22)
    decimate(mound, 0.40)
    flatten_bottom(mound)
    set_material(mound, mat)
    parts.append(mound)

    for index, (co, normal) in enumerate(surface_samples(mound, 34, seed + 400)):
        if primary in ("Silver", "Tin", "Iron", "Lead"):
            grain = make_flake(f"ResidueSurface_{index}", rng.uniform(0.004, 0.010),
                               0.0015, 5, seed + 410 + index, mat if index % 4 else dark)
            grain.location = co + normal * 0.0008
            grain.rotation_euler = normal.to_track_quat('Z', 'Y').to_euler()
            grain.rotation_euler.rotate_axis('Z', rng.uniform(0, math.tau))
        else:
            grain = add_ico(1, rng.uniform(0.0025, 0.0065),
                            location=co + normal * 0.0015, scale=(1.0, 0.9, 0.75))
            apply_transform(grain)
            set_material(grain, mat if index % 4 else dark)
        parts.append(grain)

    for index in range(14):
        angle = rng.uniform(0, math.tau)
        distance = rng.uniform(0.045, 0.072)
        grain = make_flake(f"ResidueScatter_{index}", rng.uniform(0.002, 0.005), 0.0010, 5,
                           seed + 450 + index, mat)
        grain.location = (math.cos(angle) * distance, math.sin(angle) * distance, 0.0015)
        grain.rotation_euler = (rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2),
                                rng.uniform(0, math.tau))
        parts.append(grain)

    if primary == "Mercury":
        for index in range(7):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.030)
            blob = add_uv_sphere(rng.uniform(0.005, 0.012),
                                 location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                           rng.uniform(0.003, 0.010)),
                                 segments=16, rings=8, scale=(1.2, 1.0, 0.55))
            apply_transform(blob)
            set_material(blob, mat if index % 3 else dark)
            set_smooth(blob, True)
            parts.append(blob)
        drip = add_cone(0.002, 0.006, 0.014, location=(0.042, 0.020, 0.007), vertices=8)
        apply_transform(drip)
        set_material(drip, mat)
        set_smooth(drip, True)
        parts.append(drip)
    elif primary == "Silver":
        for index in range(9):
            angle = rng.uniform(0, math.tau)
            points = []
            for step in range(7):
                t = step / 6.0
                points.append((math.cos(angle + t * 0.8) * (0.010 + 0.020 * t),
                               math.sin(angle + t * 0.8) * (0.010 + 0.020 * t),
                               0.008 + 0.014 * math.sin(t * math.pi)))
            parts.append(make_curve_tube(f"SilverWire_{index}", points, 0.0012,
                                         PRIMARY_MATERIALS["Silver"]))
        for index in range(5):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.03)
            chunk = add_ico(1, rng.uniform(0.006, 0.012),
                            location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                      rng.uniform(0.004, 0.012)), scale=(1.1, 0.9, 0.6))
            apply_transform(chunk)
            set_material(chunk, dark)
            parts.append(chunk)
    elif primary == "Copper":
        for index in range(18):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.042)
            blob = add_ico(1, rng.uniform(0.004, 0.011),
                           location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                     rng.uniform(0.004, 0.016)), scale=(1.0, 0.9, 0.6))
            apply_transform(blob)
            set_material(blob, mat if index % 4 else dark)
            parts.append(blob)
    elif primary == "Iron":
        for index in range(16):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.042)
            chunk = add_ico(1, rng.uniform(0.004, 0.010),
                            location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                      rng.uniform(0.003, 0.014)), scale=(1.1, 0.9, 0.55))
            apply_transform(chunk)
            set_material(chunk, mat if index % 3 else dark)
            parts.append(chunk)
    elif primary == "Tin":
        for index in range(22):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.044)
            flake = make_flake(f"TinFlake_{index}", rng.uniform(0.004, 0.010), 0.0016, 5,
                               seed + 30 + index, mat if index % 5 else dark)
            flake.location = (math.cos(angle) * distance, math.sin(angle) * distance,
                              rng.uniform(0.002, 0.012))
            flake.rotation_euler = (rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4),
                                    rng.uniform(0, math.tau))
            parts.append(flake)
    else:
        for index in range(24):
            angle = rng.uniform(0, math.tau)
            distance = rng.uniform(0.0, 0.042)
            blob = add_ico(1, rng.uniform(0.003, 0.008),
                           location=(math.cos(angle) * distance, math.sin(angle) * distance,
                                     rng.uniform(0.003, 0.014)), scale=(1.0, 0.9, 0.6))
            apply_transform(blob)
            set_material(blob, mat if index % 4 else dark)
            parts.append(blob)
    return parts


def add_cyl_irregular(name, w, d, h, seed, material):
    rng = random.Random(seed)
    sides = 14
    verts = []
    for z in (0.0, h):
        for index in range(sides):
            angle = math.tau * index / sides
            radius = 0.5 * (1.0 + rng.uniform(-0.12, 0.12))
            verts.append((math.cos(angle) * w * radius, math.sin(angle) * d * radius, z))
    faces = [tuple(range(sides - 1, -1, -1)), tuple(range(sides, 2 * sides))]
    for index in range(sides):
        jndex = (index + 1) % sides
        faces.append((index, jndex, sides + jndex, sides + index))
    return new_mesh(name, verts, faces, material, False)


def triangulate(obj):
    select_only(obj)
    mod = obj.modifiers.new("Triangulate", 'TRIANGULATE')
    mod.quad_method = 'BEAUTY'
    mod.ngon_method = 'BEAUTY'
    apply_modifier(obj, mod)
    return obj


def finish_object(obj, key, display_name, element_name, element_symbol, primary, process, tier, kind):
    obj.name = key
    obj.data.name = key
    triangulate(obj)
    obj["component_key"] = key
    obj["display_name_pt"] = display_name
    obj["element_name_pt"] = element_name
    obj["element_symbol"] = element_symbol
    obj["primary"] = primary
    obj["process"] = process
    obj["tier"] = tier
    obj["asset_kind"] = kind
    obj.data.calc_loop_triangles()
    tris = len(obj.data.loop_triangles)
    print(f"[model] {key}: verts={len(obj.data.vertices)} tris={tris}")
    return obj


def build_all():
    models = []
    for primary in PRIMARY_ORDER:
        seed_base = 1000 + PRIMARY_ORDER.index(primary) * 100
        for tier in range(1, 5):
            key = f"{primary}_Calcinatio_{tier}"
            display = CHAINS[primary]["Calcinatio"][tier - 1][0]
            symbol = CHAINS[primary]["Calcinatio"][tier - 1][1]
            parts = build_calcinatio(primary, tier, seed_base + tier)
            obj = join_objects(parts, key)
            finish_object(obj, key, display, display, symbol, primary, "Calcinatio", tier, "processed")
            models.append(obj)
        for tier in range(1, 4):
            key = f"{primary}_Sublimatio_{tier}"
            display = CHAINS[primary]["Sublimatio"][tier - 1][0]
            symbol = CHAINS[primary]["Sublimatio"][tier - 1][1]
            parts = build_sublimatio(primary, tier, seed_base + 20 + tier)
            obj = join_objects(parts, key)
            finish_object(obj, key, display, display, symbol, primary, "Sublimatio", tier, "processed")
            models.append(obj)
        for tier in range(1, 4):
            key = f"{primary}_Dissolutio_{tier}"
            display = CHAINS[primary]["Dissolutio"][tier - 1][0]
            symbol = CHAINS[primary]["Dissolutio"][tier - 1][1]
            parts = build_dissolutio(primary, tier, seed_base + 40 + tier)
            obj = join_objects(parts, key)
            finish_object(obj, key, display, display, symbol, primary, "Dissolutio", tier, "processed")
            models.append(obj)
        residue_key = f"Residue_{primary}"
        residue_name = RESIDUES[primary][0]
        parts = build_residue(primary, seed_base + 70)
        obj = join_objects(parts, residue_key)
        finish_object(obj, residue_key, residue_name, residue_name, "Terra", primary, "Terra", 0, "residue")
        models.append(obj)
    return models


models = build_all()

# Layout: 10 colunas por primário, 11 linhas por família/estado.
layout = []
row = 0
for tier in range(1, 5):
    for col, primary in enumerate(PRIMARY_ORDER):
        key = f"{primary}_Calcinatio_{tier}"
        layout.append((key, col, row))
    row += 1
for tier in range(1, 4):
    for col, primary in enumerate(PRIMARY_ORDER):
        key = f"{primary}_Sublimatio_{tier}"
        layout.append((key, col, row))
    row += 1
for tier in range(1, 4):
    for col, primary in enumerate(PRIMARY_ORDER):
        key = f"{primary}_Dissolutio_{tier}"
        layout.append((key, col, row))
    row += 1
for col, primary in enumerate(PRIMARY_ORDER):
    key = f"Residue_{primary}"
    layout.append((key, col, row))

object_by_key = {obj.name: obj for obj in models}
spacing_x = 0.24
spacing_y = 0.24
for key, col, row in layout:
    obj = object_by_key[key]
    obj.location = ((col - 4.5) * spacing_x, (5.0 - row) * spacing_y, 0.0)

# Estúdio.
floor = add_cube(1.0, location=(0, 0, -0.004), scale=(4.5, 3.5, 0.008))
apply_transform(floor)
set_material(floor, make_material("M_Proc_StudioFloor", "#3A3F46", roughness=0.84))
floor.name = "StudioFloor"
link(floor, presentation_collection)

backdrop = add_cube(1.0, location=(0, 1.70, 1.80), scale=(4.5, 0.02, 3.8))
apply_transform(backdrop)
set_material(backdrop, bpy.data.materials["M_Proc_StudioFloor"])
backdrop.name = "StudioBackdrop"
link(backdrop, presentation_collection)

world = bpy.data.worlds.new("ProcessedStudioWorld")
world.use_nodes = True
background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
background.inputs["Color"].default_value = (0.075, 0.085, 0.105, 1.0)
background.inputs["Strength"].default_value = 1.15
scene.world = world


def add_area_light(name, location, energy, size, color=(1.0, 1.0, 1.0)):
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


add_area_light("KeyLight", (0.70, -0.90, 1.10), 160.0, 0.70, (1.0, 0.96, 0.90))
add_area_light("FillLight", (-0.90, -0.50, 0.65), 80.0, 0.90, (0.80, 0.88, 1.0))
add_area_light("RimLight", (-0.30, 0.85, 0.80), 110.0, 0.60, (0.95, 0.97, 1.0))
add_area_light("TopLight", (0.0, 0.0, 1.35), 75.0, 1.0, (1.0, 1.0, 1.0))

camera_data = bpy.data.cameras.new("OverviewCamera")
camera_data.lens = 50
camera = bpy.data.objects.new("OverviewCamera", camera_data)
camera.location = (0.0, -3.30, 3.10)
presentation_collection.objects.link(camera)
target = Vector((0.0, 0.0, 0.10))
camera.rotation_euler = (target - camera.location).to_track_quat('-Z', 'Y').to_euler()
scene.camera = camera

scene.render.engine = 'BLENDER_EEVEE_NEXT'
scene.eevee.taa_render_samples = 32
scene.render.resolution_x = 900
scene.render.resolution_y = 900
scene.render.film_transparent = False
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_depth = '8'
scene.view_settings.look = 'AgX - Medium High Contrast'

bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
print("[saved blend]", BLEND_PATH)

# Render de overview.
scene.render.filepath = os.path.join(RENDER_DIR, "processed_overview_quick.png" if QUICK else "processed_overview.png")
scene.render.resolution_x = 2400
scene.render.resolution_y = 2200
scene.eevee.taa_render_samples = 48
bpy.ops.render.render(write_still=True)
print("[render overview]", scene.render.filepath)

# Renders individuais.
item_camera_data = bpy.data.cameras.new("ItemCamera")
item_camera_data.lens = 58
item_camera = bpy.data.objects.new("ItemCamera", item_camera_data)
presentation_collection.objects.link(item_camera)
scene.render.resolution_x = 520
scene.render.resolution_y = 520
scene.eevee.taa_render_samples = 32

for key, col, row in layout:
    obj = object_by_key[key]
    for other in models:
        other.hide_render = other is not obj
    obj.data.calc_loop_triangles()
    center = sum((Vector(corner) for corner in obj.bound_box), Vector()) / 8.0
    center = obj.matrix_world @ center
    dims = obj.dimensions
    largest = max(dims.x, dims.y, dims.z)
    kind = obj["asset_kind"]
    direction = Vector((0.75, -1.0, 0.55 if kind == "residue" else 0.78)).normalized()
    distance = max(largest * 2.35, 0.095) if kind != "residue" else max(largest * 2.8, 0.105)
    item_camera.location = center + direction * distance
    item_camera.rotation_euler = (center - item_camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = item_camera
    scene.render.filepath = os.path.join(RENDER_DIR, f"{key}.png")
    bpy.ops.render.render(write_still=True)
    print("[render item]", key, scene.render.filepath)

for other in models:
    other.hide_render = False

scene.camera = camera
bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

# Exporta FBX.
for key, col, row in layout:
    obj = object_by_key[key]
    if QUICK:
        continue
    saved_location = obj.location.copy()
    obj.location = (0, 0, 0)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    target_dir = RESIDUE_FBX_DIR if obj["asset_kind"] == "residue" else FBX_DIR
    filepath = os.path.join(target_dir, f"{key}.fbx")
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

# Manifesto para a Unity.
manifest = {
    "models": [],
    "materials": [spec for spec in MATERIAL_SPECS.values()
                  if spec["name"] != "M_Proc_StudioFloor"],
}
for key, col, row in layout:
    obj = object_by_key[key]
    kind = obj["asset_kind"]
    process = obj["process"]
    tier = int(obj["tier"])
    primary = obj["primary"]
    component_id = ""
    if kind == "processed":
        suffix = {
            ("Calcinatio", 1): "calcined",
            ("Calcinatio", 2): "supercalcined",
            ("Calcinatio", 3): "ash",
            ("Calcinatio", 4): "burnt",
            ("Sublimatio", 1): "crystal_weak",
            ("Sublimatio", 2): "crystal_stable",
            ("Sublimatio", 3): "crystal_unstable",
            ("Dissolutio", 1): "incomplete",
            ("Dissolutio", 2): "dissolved",
            ("Dissolutio", 3): "superdissolved",
        }.get((process, tier))
        if suffix:
            component_id = f"{primary.lower()}_{suffix}"
    else:
        component_id = f"terra_{primary.lower()}"
    manifest["models"].append({
        "key": key,
        "file": key,
        "folder": "Residues" if kind == "residue" else "Processed",
        "componentId": component_id,
        "displayName": obj["display_name_pt"],
        "elementName": obj["element_name_pt"],
        "elementSymbol": obj["element_symbol"],
        "primary": primary,
        "process": process,
        "tier": tier,
        "kind": kind,
    })

manifest_path = os.path.join(MANIFEST_DIR, "processed_visuals_quick.json" if QUICK else "processed_visuals.json")
with open(manifest_path, "w", encoding="utf-8") as handle:
    json.dump(manifest, handle, ensure_ascii=False, indent=2)
print("[manifest]", manifest_path)

print("[done]")
