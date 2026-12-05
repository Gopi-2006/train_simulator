import bpy
import os
import math

OUT_BASE = r"c:\Users\Lathish V P\Desktop\train simulator\Game_Project\Assets\_Project\Art\Trains"
BLEND_BASE = r"c:\Users\Lathish V P\Desktop\train simulator\Art_Source\Blender"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, rgba, metallic=0.2, roughness=0.45):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def add_box(name, parent, loc, size, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_wheelset(name, parent, loc, radius, mat_wheel):
    # Blender Z-up: X = gauge width, Y = length along track, Z = height
    bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=radius, depth=0.14, location=(loc[0] - 0.838, loc[1], loc[2]), rotation=(0, math.pi / 2, 0))
    w_l = bpy.context.active_object
    w_l.name = name + "_L"
    w_l.data.materials.append(mat_wheel)
    w_l.parent = parent

    bpy.ops.mesh.primitive_cylinder_add(vertices=18, radius=radius, depth=0.14, location=(loc[0] + 0.838, loc[1], loc[2]), rotation=(0, math.pi / 2, 0))
    w_r = bpy.context.active_object
    w_r.name = name + "_R"
    w_r.data.materials.append(mat_wheel)
    w_r.parent = parent


def add_bogie_and_wheels(prefix, parent, center_y, wheel_radius, axles, mat_bogie, mat_wheel):
    bogie = bpy.data.objects.new(f"{prefix}_Bogie_{'Front' if center_y >= 0 else 'Rear'}", None)
    bpy.context.collection.objects.link(bogie)
    bogie.parent = parent
    bogie.location = (0, center_y, wheel_radius)

    add_box(f"{prefix}_BogieFrame", bogie, (0, 0, 0.15), (2.25, 3.6 if axles == 3 else 2.8, 0.35), mat_bogie)
    offsets = [-1.5, 0.0, 1.5] if axles == 3 else [-1.1, 1.1]
    for idx, ay in enumerate(offsets):
        add_wheelset(f"{prefix}_Wheel_{idx+1}", bogie, (0, ay, 0), wheel_radius, mat_wheel)
    return bogie


def add_pantograph(prefix, parent, loc, mat_metal):
    p = bpy.data.objects.new(f"{prefix}_Pantograph", None)
    bpy.context.collection.objects.link(p)
    p.parent = parent
    p.location = loc
    add_box(f"{prefix}_Pantograph_Arm", p, (0, 0, 0.35), (1.3, 1.6, 0.08), mat_metal)
    add_box(f"{prefix}_Pantograph_PanHead", p, (0, 0, 0.72), (1.85, 0.28, 0.06), mat_metal)
    return p


def export_model(blend_rel, fbx_rel):
    blend_path = os.path.join(BLEND_BASE, blend_rel)
    fbx_path = os.path.join(OUT_BASE, fbx_rel)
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
    print(f"Exported: {fbx_path}")


def build_wap4():
    clear_scene()
    m_red = make_mat("MAT_WAP4_Red", (0.65, 0.07, 0.07, 1.0), 0.18, 0.40)
    m_cream = make_mat("MAT_WAP4_Cream", (0.90, 0.85, 0.70, 1.0), 0.10, 0.45)
    m_dark = make_mat("MAT_WAP4_DarkMetal", (0.10, 0.10, 0.12, 1.0), 0.75, 0.45)
    m_wheel = make_mat("MAT_WAP4_WheelSteel", (0.58, 0.60, 0.62, 1.0), 0.92, 0.28)
    m_glass = make_mat("MAT_WAP4_Glass", (0.12, 0.22, 0.28, 1.0), 0.05, 0.10)

    root = bpy.data.objects.new("WAP4_Locomotive", None)
    bpy.context.collection.objects.link(root)

    # Blender Z-up: X=Width(3.15), Y=Length(18.79), Z=Height(2.60)
    add_box("WAP4_BodyShell", root, (0, 0, 2.35), (3.15, 18.79, 2.60), m_red)
    add_box("WAP4_Stripe", root, (0, 0, 1.85), (3.17, 18.80, 0.35), m_cream)
    add_box("WAP4_Roof", root, (0, 0, 3.72), (2.95, 18.20, 0.22), m_dark)
    add_box("WAP4_Windshield_Front", root, (0, 9.41, 2.85), (2.40, 0.05, 0.75), m_glass)
    add_box("WAP4_Coupler_Front", root, (0, 9.55, 1.05), (0.45, 0.40, 0.35), m_dark)
    add_box("WAP4_Coupler_Rear", root, (0, -9.55, 1.05), (0.45, 0.40, 0.35), m_dark)
    add_bogie_and_wheels("WAP4", root, 5.45, 0.546, 3, m_dark, m_wheel)
    add_bogie_and_wheels("WAP4", root, -5.45, 0.546, 3, m_dark, m_wheel)
    add_pantograph("WAP4_Front", root, (0, 5.2, 3.85), m_dark)
    add_pantograph("WAP4_Rear", root, (0, -5.2, 3.85), m_dark)
    add_box("LOD1_WAP4_Body", root, (0, 0, 2.35), (3.15, 18.79, 2.60), m_red)
    add_box("UCX_WAP4", root, (0, 0, 2.35), (3.15, 18.79, 3.30), None)

    export_model("Electric/WAP4_Locomotive.blend", "Electric/WAP4/WAP4_Locomotive.fbx")


def build_memu_or_demu(is_demu):
    clear_scene()
    tag = "DEMU" if is_demu else "MEMU"
    primary_rgba = (0.12, 0.45, 0.28, 1.0) if is_demu else (0.10, 0.26, 0.58, 1.0)
    m_body = make_mat(f"MAT_{tag}_Body", primary_rgba, 0.15, 0.42)
    m_accent = make_mat(f"MAT_{tag}_Accent", (0.88, 0.88, 0.86, 1.0), 0.10, 0.45)
    m_dark = make_mat(f"MAT_{tag}_Dark", (0.12, 0.12, 0.14, 1.0), 0.70, 0.48)
    m_wheel = make_mat(f"MAT_{tag}_Wheel", (0.58, 0.60, 0.62, 1.0), 0.90, 0.30)
    m_glass = make_mat(f"MAT_{tag}_Glass", (0.12, 0.22, 0.28, 1.0), 0.05, 0.10)

    for idx, role in enumerate(["PowerCar" if is_demu else "MotorCoach", "TrailerCoach"]):
        prefix = f"{tag}_{role}"
        car_root = bpy.data.objects.new(f"{prefix}_Root", None)
        bpy.context.collection.objects.link(car_root)
        car_root.location = (0, -idx * 21.60, 0)

        add_box(f"{prefix}_Body", car_root, (0, 0, 2.35), (3.24, 21.34, 2.80), m_body)
        add_box(f"{prefix}_WindowBand", car_root, (0, 0, 2.55), (3.26, 19.60, 0.85), m_glass)
        add_box(f"{prefix}_Door_L1", car_root, (-1.63, 6.2, 2.15), (0.06, 1.25, 2.05), m_accent)
        add_box(f"{prefix}_Door_R1", car_root, (1.63, 6.2, 2.15), (0.06, 1.25, 2.05), m_accent)
        add_box(f"{prefix}_Coupler_F", car_root, (0, 10.75, 1.02), (0.40, 0.30, 0.30), m_dark)
        add_box(f"{prefix}_Coupler_R", car_root, (0, -10.75, 1.02), (0.40, 0.30, 0.30), m_dark)
        add_bogie_and_wheels(prefix, car_root, 7.2, 0.4575, 2, m_dark, m_wheel)
        add_bogie_and_wheels(prefix, car_root, -7.2, 0.4575, 2, m_dark, m_wheel)
        if not is_demu and idx == 0:
            add_pantograph(prefix, car_root, (0, 0, 3.82), m_dark)
        if is_demu and idx == 0:
            add_box(f"{prefix}_ExhaustStack", car_root, (0, 2.0, 3.88), (0.85, 1.60, 0.30), m_dark)
        add_box(f"LOD1_{prefix}", car_root, (0, 0, 2.35), (3.24, 21.34, 2.80), m_body)
        add_box(f"UCX_{prefix}", car_root, (0, 0, 2.35), (3.24, 21.34, 3.10), None)

    folder = "Diesel/DEMU" if is_demu else "EMU/MEMU"
    export_model(f"{folder}/{tag}_Trainset.blend", f"{folder}/{tag}_Trainset.fbx")


if __name__ == "__main__":
    build_wap4()
    build_memu_or_demu(is_demu=False)
    build_memu_or_demu(is_demu=True)
