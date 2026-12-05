import bpy
import os
import math

OUT_BASE = r"c:\Users\Lathish V P\Desktop\train simulator\Game_Project\Assets\_Project\Art\Environment"
BLEND_BASE = r"c:\Users\Lathish V P\Desktop\train simulator\Art_Source\Blender\Environment"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, rgba, metallic=0.1, roughness=0.55):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def add_box(name, parent, loc, size, mat, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_cyl(name, parent, loc, radius, depth, mat, rot=(0, 0, 0), verts=14):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_ico(name, parent, loc, radius, scale, mat, subdiv=2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdiv, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def export_asset(sub_dir, asset_name):
    blend_path = os.path.join(BLEND_BASE, sub_dir, f"{asset_name}.blend")
    fbx_path = os.path.join(OUT_BASE, sub_dir, f"{asset_name}.fbx")
    os.makedirs(os.path.dirname(blend_path), exist_ok=True)
    os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=False,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
    )


def build_all():
    # Shared palette helper inside each scene
    def std_mats():
        return {
            "concrete": make_mat("MAT_Env_Concrete", (0.64, 0.64, 0.62, 1.0), 0.02, 0.78),
            "dark_concrete": make_mat("MAT_Env_DarkConcrete", (0.38, 0.39, 0.40, 1.0), 0.02, 0.82),
            "steel": make_mat("MAT_Env_Steel", (0.35, 0.38, 0.42, 1.0), 0.72, 0.45),
            "galv": make_mat("MAT_Env_GalvSteel", (0.62, 0.65, 0.68, 1.0), 0.78, 0.40),
            "wall_cream": make_mat("MAT_Env_WallCream", (0.88, 0.84, 0.74, 1.0), 0.02, 0.65),
            "terracotta": make_mat("MAT_Env_Terracotta", (0.66, 0.25, 0.18, 1.0), 0.04, 0.60),
            "yellow": make_mat("MAT_Env_YellowSign", (0.94, 0.72, 0.06, 1.0), 0.05, 0.40),
            "blue": make_mat("MAT_Env_RailBlue", (0.08, 0.28, 0.56, 1.0), 0.10, 0.45),
            "glass": make_mat("MAT_Env_Glass", (0.16, 0.30, 0.40, 1.0), 0.10, 0.12),
            "wood": make_mat("MAT_Env_Wood", (0.34, 0.22, 0.13, 1.0), 0.0, 0.75),
            "leaf": make_mat("MAT_Env_Foliage", (0.16, 0.42, 0.14, 1.0), 0.0, 0.70),
            "asphalt": make_mat("MAT_Env_Asphalt", (0.16, 0.16, 0.17, 1.0), 0.02, 0.80),
            "water": make_mat("MAT_Env_Water", (0.12, 0.36, 0.48, 1.0), 0.15, 0.08),
            "emit": make_mat("MAT_Env_LightEmit", (1.0, 0.95, 0.80, 1.0), 0.0, 0.20),
        }

    # --- GROUP A: RAILWAY & STATION ASSETS ---
    # 1. Boundary Wall (20m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Boundary_Wall", None); bpy.context.collection.objects.link(r)
    add_box("Wall_Panel", r, (0, 0, 1.0), (0.22, 20.0, 1.9), m["concrete"])
    add_box("Wall_Coping", r, (0, 0, 2.0), (0.32, 20.0, 0.14), m["dark_concrete"])
    for y in (-10.0, -5.0, 0.0, 5.0, 10.0):
        add_box(f"Wall_Pillar_{y}", r, (0, y, 1.08), (0.38, 0.38, 2.16), m["dark_concrete"])
    add_box("LOD1_Wall", r, (0, 0, 1.0), (0.25, 20.0, 2.0), m["concrete"])
    add_box("UCX_Wall", r, (0, 0, 1.0), (0.4, 20.0, 2.1), None)
    export_asset("Railway", "Env_Boundary_Wall")

    # 2. Concrete Fence (10m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Concrete_Fence", None); bpy.context.collection.objects.link(r)
    for y in (-5.0, -2.5, 0.0, 2.5, 5.0):
        add_box(f"Fence_Post_{y}", r, (0, y, 0.85), (0.16, 0.16, 1.7), m["concrete"])
    for z in (0.45, 0.95, 1.45):
        add_box(f"Fence_Rail_{z}", r, (0, 0, z), (0.08, 10.0, 0.10), m["dark_concrete"])
    add_box("LOD1_Fence", r, (0, 0, 0.85), (0.16, 10.0, 1.7), m["concrete"])
    add_box("UCX_Fence", r, (0, 0, 0.85), (0.2, 10.0, 1.7), None)
    export_asset("Railway", "Env_Concrete_Fence")

    # 3. Platform Shelter (20m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Platform_Shelter", None); bpy.context.collection.objects.link(r)
    for y in (-7.0, 0.0, 7.0):
        add_cyl(f"Shelter_Col_{y}", r, (0, y, 1.65), 0.14, 3.3, m["blue"])
        add_box(f"Shelter_Truss_{y}", r, (0, y, 3.35), (4.2, 0.16, 0.25), m["steel"])
    add_box("Shelter_Roof_L", r, (-1.05, 0, 3.65), (2.25, 20.2, 0.08), m["galv"], (0, 0.14, 0))
    add_box("Shelter_Roof_R", r, (1.05, 0, 3.65), (2.25, 20.2, 0.08), m["galv"], (0, -0.14, 0))
    add_box("LOD1_Shelter", r, (0, 0, 3.55), (4.3, 20.2, 0.35), m["galv"])
    add_box("UCX_Shelter", r, (0, 0, 1.85), (4.3, 20.2, 3.7), None)
    export_asset("Railway", "Env_Platform_Shelter")

    # 4. Platform Bench
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Platform_Bench", None); bpy.context.collection.objects.link(r)
    add_box("Bench_Leg_L", r, (0, -0.85, 0.24), (0.55, 0.12, 0.48), m["concrete"])
    add_box("Bench_Leg_R", r, (0, 0.85, 0.24), (0.55, 0.12, 0.48), m["concrete"])
    add_box("Bench_Seat", r, (0, 0, 0.48), (0.55, 2.1, 0.08), m["steel"])
    add_box("Bench_Back", r, (-0.24, 0, 0.78), (0.08, 2.1, 0.52), m["steel"])
    add_box("LOD1_Bench", r, (0, 0, 0.45), (0.6, 2.1, 0.9), m["steel"])
    add_box("UCX_Bench", r, (0, 0, 0.45), (0.6, 2.1, 0.9), None)
    export_asset("Railway", "Env_Platform_Bench")

    # 5. Platform Light Pole
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Platform_Light_Pole", None); bpy.context.collection.objects.link(r)
    add_cyl("Pole_Base", r, (0, 0, 0.3), 0.16, 0.6, m["concrete"])
    add_cyl("Pole_Shaft", r, (0, 0, 2.5), 0.08, 4.4, m["galv"])
    add_box("Pole_Arm", r, (0, 0, 4.65), (1.6, 0.10, 0.10), m["galv"])
    add_box("Lamp_L", r, (-0.75, 0, 4.58), (0.45, 0.22, 0.08), m["emit"])
    add_box("Lamp_R", r, (0.75, 0, 4.58), (0.45, 0.22, 0.08), m["emit"])
    add_box("LOD1_Pole", r, (0, 0, 2.3), (0.2, 0.2, 4.6), m["galv"])
    add_box("UCX_Pole", r, (0, 0, 2.3), (0.3, 0.3, 4.6), None)
    export_asset("Railway", "Env_Platform_Light_Pole")

    # 6. Station Signboard
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Station_Signboard", None); bpy.context.collection.objects.link(r)
    add_cyl("Post_L", r, (0, -1.6, 1.3), 0.07, 2.6, m["steel"])
    add_cyl("Post_R", r, (0, 1.6, 1.3), 0.07, 2.6, m["steel"])
    add_box("Sign_Board", r, (0, 0, 2.1), (0.10, 3.8, 1.1), m["yellow"])
    add_box("Sign_Border", r, (0, 0, 2.1), (0.12, 3.9, 1.2), m["dark_concrete"])
    add_box("LOD1_Sign", r, (0, 0, 2.1), (0.12, 3.8, 1.1), m["yellow"])
    add_box("UCX_Sign", r, (0, 0, 1.35), (0.2, 3.9, 2.7), None)
    export_asset("Railway", "Env_Station_Signboard")

    # 7. Railway Clock
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Railway_Clock", None); bpy.context.collection.objects.link(r)
    add_cyl("Clock_Mount", r, (0, 0, 0.45), 0.05, 0.5, m["steel"])
    add_cyl("Clock_Housing", r, (0, 0, 0), 0.38, 0.18, m["dark_concrete"], (0, math.pi / 2, 0))
    add_cyl("Clock_Face", r, (0, 0, 0), 0.32, 0.20, m["emit"], (0, math.pi / 2, 0))
    add_box("LOD1_Clock", r, (0, 0, 0), (0.22, 0.72, 0.72), m["dark_concrete"])
    add_box("UCX_Clock", r, (0, 0, 0), (0.25, 0.75, 0.85), None)
    export_asset("Railway", "Env_Railway_Clock")

    # 8. Platform Number Board
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Platform_Number_Board", None); bpy.context.collection.objects.link(r)
    add_cyl("PFL_Rod_L", r, (0, -0.5, 0.55), 0.03, 0.6, m["steel"])
    add_cyl("PFL_Rod_R", r, (0, 0.5, 0.55), 0.03, 0.6, m["steel"])
    add_box("PFL_Box", r, (0, 0, 0), (0.18, 1.4, 0.65), m["blue"])
    add_box("PFL_Face", r, (0, 0, 0), (0.20, 1.25, 0.50), m["emit"])
    add_box("LOD1_PFN", r, (0, 0, 0), (0.20, 1.4, 0.65), m["blue"])
    add_box("UCX_PFN", r, (0, 0, 0), (0.22, 1.45, 0.75), None)
    export_asset("Railway", "Env_Platform_Number_Board")

    # 9. Foot Overbridge (24m span + twin staircases)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Foot_Overbridge", None); bpy.context.collection.objects.link(r)
    add_box("FOB_Deck", r, (0, 0, 6.2), (24.0, 3.2, 0.28), m["dark_concrete"])
    add_box("FOB_Railing_A", r, (0, -1.55, 6.8), (24.0, 0.10, 1.1), m["blue"])
    add_box("FOB_Railing_B", r, (0, 1.55, 6.8), (24.0, 0.10, 1.1), m["blue"])
    add_box("FOB_Roof", r, (0, 0, 8.7), (24.4, 3.6, 0.14), m["galv"])
    for x in (-7.0, 7.0):
        add_box(f"FOB_Pier_{x}", r, (x, 0, 3.1), (0.55, 0.55, 6.2), m["steel"])
        for step in range(12):
            sx = x + (0.9 if x > 0 else -0.9)
            sy = (step - 5.5) * 0.9
            sz = step * 0.52 + 0.26
            add_box(f"FOB_Step_{x}_{step}", r, (sx, sy, sz), (1.8, 0.95, 0.24), m["concrete"])
    add_box("LOD1_FOB", r, (0, 0, 6.4), (24.0, 3.4, 2.4), m["steel"])
    add_box("UCX_FOB", r, (0, 0, 4.4), (24.0, 4.0, 8.8), None)
    export_asset("Railway", "Env_Foot_Overbridge")

    # 10. Station Facade + Ticket Exterior + Waiting Hall
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Station_Facade", None); bpy.context.collection.objects.link(r)
    add_box("Concourse_Main", r, (0, 0, 3.4), (11.0, 32.0, 6.8), m["wall_cream"])
    add_box("Roof_Cornice", r, (0, 0, 7.0), (11.8, 32.8, 0.45), m["terracotta"])
    add_box("Entrance_Portico", r, (6.8, 0, 2.7), (4.0, 12.0, 5.4), m["terracotta"])
    add_box("Ticket_Exterior", r, (0, 11.5, 2.2), (9.0, 9.0, 4.4), m["wall_cream"])
    add_box("Waiting_Hall", r, (0, -11.5, 2.2), (9.0, 9.0, 4.4), m["wall_cream"])
    add_box("Entrance_Glass", r, (5.55, 0, 2.2), (0.16, 8.0, 3.4), m["glass"])
    add_box("Facade_Nameboard", r, (-5.58, 0, 5.5), (0.18, 10.0, 1.4), m["yellow"])
    add_box("LOD1_Facade", r, (0, 0, 3.4), (11.5, 32.0, 6.8), m["wall_cream"])
    add_box("UCX_Facade", r, (0, 0, 3.4), (12.0, 32.5, 7.0), None)
    export_asset("Railway", "Env_Station_Facade")

    # 11. Signal Cabin
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Signal_Cabin", None); bpy.context.collection.objects.link(r)
    add_box("Cabin_Lower", r, (0, 0, 1.6), (4.2, 6.8, 3.2), m["wall_cream"])
    add_box("Cabin_Upper", r, (0, 0, 4.3), (4.6, 7.2, 2.2), m["terracotta"])
    add_box("Cabin_Windows", r, (0, 0, 4.5), (4.7, 6.4, 1.1), m["glass"])
    add_box("Cabin_Roof", r, (0, 0, 5.6), (5.2, 7.8, 0.35), m["dark_concrete"])
    add_box("LOD1_Cabin", r, (0, 0, 2.8), (4.6, 7.2, 5.6), m["wall_cream"])
    add_box("UCX_Cabin", r, (0, 0, 2.8), (4.8, 7.4, 5.6), None)
    export_asset("Railway", "Env_Signal_Cabin")

    # 12. Transformer Yard
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Transformer_Yard", None); bpy.context.collection.objects.link(r)
    add_box("Yard_Plinth", r, (0, 0, 0.2), (6.0, 6.0, 0.4), m["concrete"])
    add_box("Tx_Tank", r, (0, 0, 1.6), (2.4, 2.0, 2.4), m["steel"])
    for x in (-0.7, 0.0, 0.7):
        add_cyl(f"Tx_Bushing_{x}", r, (x, 0, 3.2), 0.14, 0.9, m["terracotta"])
    add_box("LOD1_TxYard", r, (0, 0, 1.5), (5.8, 5.8, 3.0), m["steel"])
    add_box("UCX_TxYard", r, (0, 0, 1.5), (6.0, 6.0, 3.2), None)
    export_asset("Railway", "Env_Transformer_Yard")

    # 13. Railway Maintenance Shed (32m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Maintenance_Shed", None); bpy.context.collection.objects.link(r)
    add_box("Shed_Wall_L", r, (-4.2, 0, 3.2), (0.35, 32.0, 6.4), m["wall_cream"])
    add_box("Shed_Wall_R", r, (4.2, 0, 3.2), (0.35, 32.0, 6.4), m["wall_cream"])
    add_box("Shed_Roof_L", r, (-2.2, 0, 6.8), (4.6, 32.4, 0.22), m["galv"], (0, 0.22, 0))
    add_box("Shed_Roof_R", r, (2.2, 0, 6.8), (4.6, 32.4, 0.22), m["galv"], (0, -0.22, 0))
    add_box("Shed_Clerestory", r, (0, 0, 7.6), (1.8, 28.0, 0.6), m["glass"])
    add_box("LOD1_Shed", r, (0, 0, 3.5), (8.6, 32.0, 7.0), m["galv"])
    add_box("UCX_Shed", r, (0, 0, 3.5), (8.6, 32.0, 7.0), None)
    export_asset("Railway", "Env_Maintenance_Shed")

    # 14. Water Tank
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Water_Tank", None); bpy.context.collection.objects.link(r)
    for x in (-1.4, 1.4):
        for y in (-1.4, 1.4):
            add_cyl(f"Tank_Leg_{x}_{y}", r, (x, y, 4.0), 0.22, 8.0, m["concrete"])
    add_cyl("Tank_Drum", r, (0, 0, 9.6), 2.5, 3.4, m["wall_cream"], verts=18)
    add_cyl("Tank_Cap", r, (0, 0, 11.4), 2.6, 0.3, m["dark_concrete"], verts=18)
    add_box("LOD1_Tank", r, (0, 0, 5.7), (5.0, 5.0, 11.4), m["wall_cream"])
    add_box("UCX_Tank", r, (0, 0, 5.7), (5.0, 5.0, 11.4), None)
    export_asset("Railway", "Env_Water_Tank")

    # 15. Kilometer & Gradient Board
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Km_Gradient_Board", None); bpy.context.collection.objects.link(r)
    add_cyl("Km_Post", r, (0, 0, 0.8), 0.06, 1.6, m["dark_concrete"])
    add_box("Km_Plate", r, (0, -0.05, 1.45), (0.65, 0.06, 0.45), m["yellow"])
    add_box("LOD1_Km", r, (0, 0, 0.85), (0.65, 0.12, 1.7), m["yellow"])
    add_box("UCX_Km", r, (0, 0, 0.85), (0.65, 0.15, 1.7), None)
    export_asset("Railway", "Env_Km_Gradient_Board")

    # 16. Trackside Equipment Cabinet
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Trackside_Cabinet", None); bpy.context.collection.objects.link(r)
    add_box("Cab_Plinth", r, (0, 0, 0.12), (1.3, 1.1, 0.24), m["concrete"])
    add_box("Cab_Body", r, (0, 0, 1.05), (1.1, 0.85, 1.65), m["galv"])
    add_box("Cab_Roof", r, (0, 0, 1.92), (1.2, 0.95, 0.10), m["dark_concrete"])
    add_box("LOD1_Cab", r, (0, 0, 1.0), (1.2, 0.95, 2.0), m["galv"])
    add_box("UCX_Cab", r, (0, 0, 1.0), (1.3, 1.1, 2.0), None)
    export_asset("Railway", "Env_Trackside_Cabinet")

    # --- GROUP B: BRIDGES & CIVIL STRUCTURES ---
    # 17. Small Concrete Railway Bridge (20m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Bridge_Concrete_Small", None); bpy.context.collection.objects.link(r)
    add_box("Bridge_Deck", r, (0, 0, -0.35), (4.8, 20.0, 0.65), m["concrete"])
    add_box("Bridge_Parapet_L", r, (-2.3, 0, 0.35), (0.25, 20.0, 0.85), m["dark_concrete"])
    add_box("Bridge_Parapet_R", r, (2.3, 0, 0.35), (0.25, 20.0, 0.85), m["dark_concrete"])
    for y in (-8.5, 8.5):
        add_box(f"Bridge_Pier_{y}", r, (0, y, -3.0), (4.2, 1.4, 5.0), m["dark_concrete"])
    add_box("LOD1_BridgeS", r, (0, 0, -0.35), (4.8, 20.0, 0.7), m["concrete"])
    add_box("UCX_BridgeS", r, (0, 0, -0.35), (4.8, 20.0, 0.7), None)
    export_asset("Bridges", "Env_Bridge_Concrete_Small")

    # 18. Road Overbridge
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Road_Overbridge", None); bpy.context.collection.objects.link(r)
    add_box("ROB_Span", r, (0, 0, 7.6), (26.0, 9.0, 0.75), m["concrete"])
    add_box("ROB_Asphalt", r, (0, 0, 8.0), (26.0, 8.0, 0.08), m["asphalt"])
    add_box("ROB_Barrier_A", r, (0, -4.3, 8.4), (26.0, 0.3, 0.9), m["dark_concrete"])
    add_box("ROB_Barrier_B", r, (0, 4.3, 8.4), (26.0, 0.3, 0.9), m["dark_concrete"])
    for x in (-10.5, 10.5):
        add_box(f"ROB_Pier_{x}", r, (x, 0, 3.8), (1.4, 8.0, 7.6), m["concrete"])
    add_box("LOD1_ROB", r, (0, 0, 7.8), (26.0, 9.0, 1.2), m["concrete"])
    add_box("UCX_ROB", r, (0, 0, 4.4), (26.0, 9.0, 8.8), None)
    export_asset("Bridges", "Env_Road_Overbridge")

    # 19. Road Underpass
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Road_Underpass", None); bpy.context.collection.objects.link(r)
    add_box("RUB_TopSlab", r, (0, 0, -0.4), (6.0, 10.0, 0.7), m["concrete"])
    add_box("RUB_Wall_A", r, (0, -4.6, -2.8), (6.0, 0.8, 4.4), m["dark_concrete"])
    add_box("RUB_Wall_B", r, (0, 4.6, -2.8), (6.0, 0.8, 4.4), m["dark_concrete"])
    add_box("RUB_Road", r, (0, 0, -4.9), (24.0, 8.4, 0.2), m["asphalt"])
    add_box("LOD1_RUB", r, (0, 0, -2.5), (6.0, 10.0, 5.0), m["concrete"])
    add_box("UCX_RUB", r, (0, 0, -2.5), (6.0, 10.0, 5.0), None)
    export_asset("Bridges", "Env_Road_Underpass")

    # 20. Railway Culvert
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Railway_Culvert", None); bpy.context.collection.objects.link(r)
    add_box("Culv_Slab", r, (0, 0, -0.3), (5.0, 6.0, 0.5), m["concrete"])
    add_box("Culv_Wall_A", r, (0, -2.5, -1.6), (5.0, 0.6, 2.4), m["dark_concrete"])
    add_box("Culv_Wall_B", r, (0, 2.5, -1.6), (5.0, 0.6, 2.4), m["dark_concrete"])
    add_box("LOD1_Culv", r, (0, 0, -1.5), (5.0, 6.0, 2.8), m["concrete"])
    add_box("UCX_Culv", r, (0, 0, -1.5), (5.0, 6.0, 2.8), None)
    export_asset("Bridges", "Env_Railway_Culvert")

    # 21. River Bridge (40m Steel Truss)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_River_Bridge", None); bpy.context.collection.objects.link(r)
    add_box("RivB_Deck", r, (0, 0, -0.35), (5.2, 40.0, 0.6), m["dark_concrete"])
    for x in (-2.5, 2.5):
        add_box(f"RivB_TopChord_{x}", r, (x, 0, 5.2), (0.3, 40.0, 0.3), m["steel"])
        for y in range(-16, 20, 8):
            add_box(f"RivB_Post_{x}_{y}", r, (x, y, 2.5), (0.28, 0.28, 5.4), m["steel"])
            add_box(f"RivB_Diag_{x}_{y}", r, (x, y + 4.0, 2.5), (0.20, 0.20, 6.6), m["steel"], (0.65, 0, 0))
    for y in (-19.0, 0.0, 19.0):
        add_box(f"RivB_Pier_{y}", r, (0, y, -4.5), (4.6, 2.2, 8.0), m["concrete"])
    add_box("LOD1_RivB", r, (0, 0, 2.5), (5.4, 40.0, 5.6), m["steel"])
    add_box("UCX_RivB", r, (0, 0, 2.5), (5.4, 40.0, 5.6), None)
    export_asset("Bridges", "Env_River_Bridge")

    # 22. Tunnel Entrance
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Tunnel_Entrance", None); bpy.context.collection.objects.link(r)
    add_box("Tun_Wall_L", r, (-3.4, 0, 3.2), (1.2, 10.0, 6.4), m["dark_concrete"])
    add_box("Tun_Wall_R", r, (3.4, 0, 3.2), (1.2, 10.0, 6.4), m["dark_concrete"])
    add_box("Tun_ArchTop", r, (0, 0, 6.6), (8.0, 10.0, 1.4), m["concrete"])
    add_box("Tun_PortalHead", r, (0, -4.6, 4.0), (10.5, 1.0, 8.0), m["concrete"])
    add_box("LOD1_Tun", r, (0, 0, 3.8), (9.0, 10.0, 7.6), m["concrete"])
    add_box("UCX_Tun", r, (0, 0, 3.8), (8.5, 10.0, 7.6), None)
    export_asset("Bridges", "Env_Tunnel_Entrance")

    # 23. Retaining Wall (20m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Retaining_Wall", None); bpy.context.collection.objects.link(r)
    add_box("Ret_Wall", r, (0, 0, 2.0), (0.8, 20.0, 4.0), m["concrete"])
    for y in (-8.0, -4.0, 0.0, 4.0, 8.0):
        add_box(f"Ret_Buttress_{y}", r, (0.6, y, 1.8), (0.8, 0.45, 3.6), m["dark_concrete"])
    add_box("LOD1_Ret", r, (0, 0, 2.0), (1.2, 20.0, 4.0), m["concrete"])
    add_box("UCX_Ret", r, (0, 0, 2.0), (1.4, 20.0, 4.0), None)
    export_asset("Bridges", "Env_Retaining_Wall")

    # --- GROUP C: INDIAN LANDSCAPE ---
    # 24. Tree
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Tree_Banyan", None); bpy.context.collection.objects.link(r)
    add_cyl("Tree_Trunk", r, (0, 0, 2.2), 0.38, 4.4, m["wood"])
    add_ico("Tree_Canopy_Main", r, (0, 0, 5.2), 2.4, (1.2, 1.2, 0.9), m["leaf"], 2)
    add_ico("Tree_Canopy_Side", r, (1.2, 0.8, 4.6), 1.6, (1.0, 1.0, 0.8), m["leaf"], 1)
    add_ico("LOD1_Tree", r, (0, 0, 4.8), 2.5, (1.1, 1.1, 1.0), m["leaf"], 1)
    add_box("UCX_Tree", r, (0, 0, 2.2), (0.9, 0.9, 4.4), None)
    export_asset("Landscape", "Env_Tree_Banyan")

    # 25. Bush Cluster
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Bush_Cluster", None); bpy.context.collection.objects.link(r)
    add_ico("Bush_A", r, (0, 0, 0.65), 0.9, (1.2, 1.1, 0.8), m["leaf"], 1)
    add_ico("Bush_B", r, (0.7, 0.3, 0.5), 0.65, (1.0, 1.0, 0.75), m["leaf"], 1)
    add_ico("LOD1_Bush", r, (0, 0, 0.6), 1.0, (1.3, 1.1, 0.75), m["leaf"], 1)
    add_box("UCX_Bush", r, (0, 0, 0.6), (2.0, 1.8, 1.2), None)
    export_asset("Landscape", "Env_Bush_Cluster")

    # 26. Rock Outcrop
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Rock_Outcrop", None); bpy.context.collection.objects.link(r)
    add_ico("Rock_A", r, (0, 0, 0.75), 1.3, (1.4, 1.1, 0.7), m["dark_concrete"], 1)
    add_ico("Rock_B", r, (1.1, -0.5, 0.45), 0.8, (1.1, 1.0, 0.6), m["concrete"], 1)
    add_ico("LOD1_Rock", r, (0, 0, 0.7), 1.4, (1.4, 1.1, 0.7), m["dark_concrete"], 1)
    add_box("UCX_Rock", r, (0, 0, 0.7), (3.0, 2.2, 1.4), None)
    export_asset("Landscape", "Env_Rock_Outcrop")

    # 27. Village House
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Village_House", None); bpy.context.collection.objects.link(r)
    add_box("House_Body", r, (0, 0, 1.6), (6.0, 7.5, 3.2), m["wall_cream"])
    add_box("House_Roof_L", r, (-1.65, 0, 3.65), (3.6, 8.0, 0.20), m["terracotta"], (0, 0.35, 0))
    add_box("House_Roof_R", r, (1.65, 0, 3.65), (3.6, 8.0, 0.20), m["terracotta"], (0, -0.35, 0))
    add_box("House_Door", r, (3.04, 0, 1.1), (0.08, 1.1, 2.2), m["wood"])
    add_box("LOD1_House", r, (0, 0, 2.0), (6.2, 7.8, 4.0), m["wall_cream"])
    add_box("UCX_House", r, (0, 0, 2.0), (6.2, 7.8, 4.0), None)
    export_asset("Landscape", "Env_Village_House")

    # 28. Urban Building
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Urban_Building", None); bpy.context.collection.objects.link(r)
    add_box("Urb_Core", r, (0, 0, 6.5), (12.0, 14.0, 13.0), m["wall_cream"])
    for fz in (3.0, 6.5, 10.0):
        add_box(f"Urb_Win_{fz}", r, (0, 0, fz), (12.1, 12.6, 1.2), m["glass"])
    add_box("Urb_RoofTank", r, (0, 0, 13.8), (2.2, 2.2, 1.6), m["dark_concrete"])
    add_box("LOD1_Urb", r, (0, 0, 6.5), (12.0, 14.0, 13.0), m["wall_cream"])
    add_box("UCX_Urb", r, (0, 0, 6.5), (12.2, 14.2, 13.2), None)
    export_asset("Landscape", "Env_Urban_Building")

    # 29. Road Segment (20m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Road_Segment", None); bpy.context.collection.objects.link(r)
    add_box("Road_Deck", r, (0, 0, 0.04), (7.5, 20.0, 0.08), m["asphalt"])
    add_box("Road_Stripe", r, (0, 0, 0.09), (0.18, 20.0, 0.02), m["yellow"])
    add_box("LOD1_Road", r, (0, 0, 0.04), (7.5, 20.0, 0.08), m["asphalt"])
    add_box("UCX_Road", r, (0, 0, 0.04), (7.5, 20.0, 0.1), None)
    export_asset("Landscape", "Env_Road_Segment")

    # 30. Canal / River Section (40m)
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Canal_River_Section", None); bpy.context.collection.objects.link(r)
    add_box("Water_Plane", r, (0, 0, 0.08), (18.0, 40.0, 0.12), m["water"])
    add_box("Bank_L", r, (-9.8, 0, 0.35), (2.0, 40.0, 0.7), m["concrete"])
    add_box("Bank_R", r, (9.8, 0, 0.35), (2.0, 40.0, 0.7), m["concrete"])
    add_box("LOD1_River", r, (0, 0, 0.12), (20.0, 40.0, 0.3), m["water"])
    add_box("UCX_River", r, (0, 0, 0.12), (20.0, 40.0, 0.4), None)
    export_asset("Landscape", "Env_Canal_River_Section")

    # 31. Hill Mound
    clear_scene(); m = std_mats(); r = bpy.data.objects.new("Env_Hill_Mound", None); bpy.context.collection.objects.link(r)
    add_ico("Hill_Body", r, (0, 0, 4.0), 12.0, (2.2, 2.8, 0.7), m["leaf"], 2)
    add_ico("LOD1_Hill", r, (0, 0, 4.0), 12.0, (2.2, 2.8, 0.7), m["leaf"], 1)
    add_box("UCX_Hill", r, (0, 0, 4.0), (42.0, 52.0, 12.0), None)
    export_asset("Landscape", "Env_Hill_Mound")


if __name__ == "__main__":
    build_all()
    print("ALL 31 ENVIRONMENT ASSETS EXPORTED.")
