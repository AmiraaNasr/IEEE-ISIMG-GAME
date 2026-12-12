import bpy
import math
import os
from mathutils import Vector

EXPORT_DIR = r"C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Art\Exports"
UNITY_MODELS_DIR = r"C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Game\Assets\Models"
BLEND_DIR = r"C:\Users\Void\Documents\IEEE Game\IEEE_NOOSPHERE\Art\Blender"

os.makedirs(EXPORT_DIR, exist_ok=True)
os.makedirs(UNITY_MODELS_DIR, exist_ok=True)
os.makedirs(BLEND_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_mat(name, base_color, metallic=0.2, roughness=0.35, emission=None, emission_strength=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign_mat(obj, mat):
    if len(obj.data.materials) == 0:
        obj.data.materials.append(mat)
    else:
        obj.data.materials[0] = mat


def auto_uv(obj):
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')


def add_bevel(obj, width=0.03, segments=2):
    mod = obj.modifiers.new(name="Bevel", type='BEVEL')
    mod.width = width
    mod.segments = segments
    mod.limit_method = 'ANGLE'
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def parent_keep_local(obj, parent):
    """Parents obj to parent while keeping obj.location as exact local coords."""
    obj.parent = parent


def export_fbx(objs, filename):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    for path in (os.path.join(EXPORT_DIR, filename), os.path.join(UNITY_MODELS_DIR, filename)):
        bpy.ops.export_scene.fbx(
            filepath=path,
            use_selection=True,
            apply_scale_options='FBX_SCALE_UNITS',
            axis_forward='-Z',
            axis_up='Y',
            mesh_smooth_type='FACE',
            use_mesh_modifiers=True,
        )
    print("Exported FBX:", filename)


def make_materials():
    return {
        "navy": get_or_create_mat("Mat_DarkNavy", (0.04, 0.08, 0.18), metallic=0.45, roughness=0.35),
        "slate": get_or_create_mat("Mat_MidnightSlate", (0.08, 0.14, 0.28), metallic=0.55, roughness=0.28),
        "silver": get_or_create_mat("Mat_BrushedSilver", (0.72, 0.78, 0.88), metallic=0.85, roughness=0.22),
        "white": get_or_create_mat("Mat_CrispWhite", (0.93, 0.96, 1.0), metallic=0.12, roughness=0.24),
        "cyan": get_or_create_mat("Mat_CyanGlow", (0.0, 0.90, 1.0), metallic=0.1, roughness=0.15, emission=(0.0, 0.90, 1.0), emission_strength=3.0),
        "blue": get_or_create_mat("Mat_IEEEBlue", (0.0, 0.42, 0.76), metallic=0.3, roughness=0.25, emission=(0.0, 0.55, 1.0), emission_strength=1.6),
        "violet": get_or_create_mat("Mat_VioletGlow", (0.55, 0.24, 1.0), metallic=0.15, roughness=0.20, emission=(0.55, 0.24, 1.0), emission_strength=2.6),
        "amber": get_or_create_mat("Mat_AmberGlow", (1.0, 0.48, 0.0), metallic=0.2, roughness=0.25, emission=(1.0, 0.48, 0.0), emission_strength=2.5),
        "gold": get_or_create_mat("Mat_GoldGlow", (1.0, 0.72, 0.05), metallic=0.2, roughness=0.25, emission=(1.0, 0.72, 0.05), emission_strength=2.4),
        "teal": get_or_create_mat("Mat_TealGlow", (0.0, 0.82, 0.72), metallic=0.2, roughness=0.25, emission=(0.0, 0.82, 0.72), emission_strength=2.4),
        "green": get_or_create_mat("Mat_EmeraldGlow", (0.0, 0.90, 0.46), metallic=0.15, roughness=0.25, emission=(0.0, 0.90, 0.46), emission_strength=2.4),
        "magenta": get_or_create_mat("Mat_MagentaGlow", (1.0, 0.18, 0.50), metallic=0.15, roughness=0.22, emission=(1.0, 0.18, 0.50), emission_strength=2.5),
        "bark": get_or_create_mat("Mat_TreeBark", (0.24, 0.17, 0.12), metallic=0.0, roughness=0.85),
        "foliage": get_or_create_mat("Mat_Foliage", (0.10, 0.52, 0.24), metallic=0.0, roughness=0.65),
        "glass": get_or_create_mat("Mat_PortalGlass", (0.15, 0.65, 1.0), metallic=0.1, roughness=0.1, emission=(0.15, 0.65, 1.0), emission_strength=1.2),
    }


def create_cylinder(name, radius, depth, vertices, loc_xyz, rot_xyz=(0, 0, 0), mat=None, bevel=0.0, smooth=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    if bevel > 0:
        add_bevel(obj, width=bevel)
    if smooth:
        bpy.ops.object.shade_smooth()
    if mat:
        assign_mat(obj, mat)
    auto_uv(obj)
    return obj


def create_cone(name, r1, r2, depth, vertices, loc_xyz, rot_xyz=(0, 0, 0), mat=None, smooth=True):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=r1, radius2=r2, depth=depth, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    if smooth:
        bpy.ops.object.shade_smooth()
    if mat:
        assign_mat(obj, mat)
    auto_uv(obj)
    return obj


def create_box(name, size_xyz, loc_xyz, rot_xyz=(0, 0, 0), mat=None, bevel=0.03, smooth=False):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size_xyz
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        add_bevel(obj, width=bevel)
    if smooth:
        bpy.ops.object.shade_smooth()
    if mat:
        assign_mat(obj, mat)
    auto_uv(obj)
    return obj


def create_sphere(name, radius, scale_xyz, loc_xyz, rot_xyz=(0, 0, 0), mat=None, segments=24, rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc_xyz, rotation=rot_xyz)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale_xyz
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.ops.object.shade_smooth()
    if mat:
        assign_mat(obj, mat)
    auto_uv(obj)
    return obj


def create_torus(name, major_r, minor_r, maj_seg, min_seg, loc_xyz, rot_xyz=(0, 0, 0), mat=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r,
        minor_radius=minor_r,
        major_segments=maj_seg,
        minor_segments=min_seg,
        location=loc_xyz,
        rotation=rot_xyz,
    )
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.shade_smooth()
    if mat:
        assign_mat(obj, mat)
    auto_uv(obj)
    return obj


# ==============================================================================
# 1. EXPLORER AVATAR (Z-UP IN BLENDER -> UPRIGHT IN UNITY, SOLES AT Z=0)
# ==============================================================================
def build_explorer_avatar():
    clear_scene()
    mats = make_materials()
    objs = []

    root = bpy.data.objects.new("ExplorerAvatar_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    # Legs (hip pivots at Z=0.88, X=+-0.13; soles touch Z=0.00)
    for side, sx in (("Left", -0.13), ("Right", 0.13)):
        leg_pivot = bpy.data.objects.new(f"{side}Leg_Pivot", None)
        leg_pivot.location = (sx, 0.0, 0.88)
        bpy.context.collection.objects.link(leg_pivot)
        parent_keep_local(leg_pivot, root)
        objs.append(leg_pivot)

        hip_joint = create_sphere(f"{side}Hip_Joint", 0.075, (1.0, 1.0, 1.0), (0.0, 0.0, 0.0), mat=mats["slate"])
        parent_keep_local(hip_joint, leg_pivot)

        thigh_inner = create_cylinder(f"{side}Thigh_Frame", 0.06, 0.36, 14, (0.0, 0.0, -0.20), mat=mats["navy"])
        parent_keep_local(thigh_inner, leg_pivot)

        thigh_armor = create_cone(f"{side}Thigh_Armor", 0.088, 0.105, 0.34, 16, (0.0, 0.01, -0.20), mat=mats["white"])
        parent_keep_local(thigh_armor, leg_pivot)

        # Knee pivot at -0.42 below hip (Z=0.46)
        shin_pivot = bpy.data.objects.new(f"{side}Shin_Pivot", None)
        shin_pivot.location = (0.0, 0.0, -0.42)
        bpy.context.collection.objects.link(shin_pivot)
        parent_keep_local(shin_pivot, leg_pivot)

        knee = create_sphere(f"{side}Knee_Joint", 0.068, (1.0, 1.05, 1.0), (0.0, 0.02, 0.0), mat=mats["slate"])
        parent_keep_local(knee, shin_pivot)
        knee_glow = create_cylinder(f"{side}Knee_Glow", 0.070, 0.025, 16, (0.0, 0.01, 0.0), rot_xyz=(0, math.radians(90), 0), mat=mats["cyan"])
        parent_keep_local(knee_glow, shin_pivot)

        calf = create_cone(f"{side}Shin_Armor", 0.068, 0.092, 0.34, 16, (0.0, -0.01, -0.19), mat=mats["white"])
        parent_keep_local(calf, shin_pivot)
        shin_frame = create_cylinder(f"{side}Shin_Frame", 0.048, 0.36, 12, (0.0, 0.0, -0.20), mat=mats["navy"])
        parent_keep_local(shin_frame, shin_pivot)

        # Boot (sole bottom at local Z = -0.46 -> world Z = 0.88 - 0.42 - 0.46 = 0.00!)
        boot_sole = create_box(f"{side}Boot_Sole", (0.14, 0.26, 0.06), (0.0, 0.04, -0.43), mat=mats["navy"], bevel=0.015)
        parent_keep_local(boot_sole, shin_pivot)
        boot_top = create_box(f"{side}Boot_Top", (0.13, 0.22, 0.07), (0.0, 0.03, -0.38), mat=mats["white"], bevel=0.02)
        parent_keep_local(boot_top, shin_pivot)

        objs.extend([hip_joint, thigh_inner, thigh_armor, shin_pivot, knee, knee_glow, calf, shin_frame, boot_sole, boot_top])

    # Torso & Pelvis (Z=0.88..1.44)
    torso = bpy.data.objects.new("Torso", None)
    torso.location = (0.0, 0.0, 1.15)
    bpy.context.collection.objects.link(torso)
    parent_keep_local(torso, root)
    objs.append(torso)

    pelvis = create_box("Pelvis", (0.28, 0.20, 0.14), (0.0, 0.0, -0.24), mat=mats["slate"], bevel=0.03, smooth=True)
    waist = create_cylinder("Waist_Core", 0.11, 0.20, 16, (0.0, 0.0, -0.10), mat=mats["navy"])
    chest = create_cone("Chest_Armor", 0.15, 0.22, 0.30, 18, (0.0, 0.01, 0.12), mat=mats["white"])
    chest.scale = (1.18, 0.72, 1.0)
    bpy.context.view_layer.objects.active = chest
    bpy.ops.object.transform_apply(scale=True)

    chest_core = create_cylinder("Chest_Core", 0.055, 0.04, 16, (0.0, 0.155, 0.14), rot_xyz=(math.radians(90), 0, 0), mat=mats["cyan"])
    # Iconic glowing back power-core visible in third-person!
    backpack = create_box("Backpack_Shell", (0.26, 0.12, 0.30), (0.0, -0.14, 0.11), mat=mats["slate"], bevel=0.03, smooth=True)
    back_ring = create_torus("Backpack_Ring", 0.065, 0.014, 24, 10, (0.0, -0.20, 0.13), rot_xyz=(math.radians(90), 0, 0), mat=mats["white"])
    back_glow = create_cylinder("Backpack_CoreGlow", 0.052, 0.03, 20, (0.0, -0.205, 0.13), rot_xyz=(math.radians(90), 0, 0), mat=mats["cyan"])
    spine_strip = create_box("Spine_Glow", (0.03, 0.03, 0.18), (0.0, -0.11, -0.04), mat=mats["cyan"], bevel=0.005)

    for o in (pelvis, waist, chest, chest_core, backpack, back_ring, back_glow, spine_strip):
        parent_keep_local(o, torso)
        objs.append(o)

    # Head (neck + sleek helmet + dark visor + glowing cyan optics)
    head = bpy.data.objects.new("Head", None)
    head.location = (0.0, 0.0, 1.56)
    bpy.context.collection.objects.link(head)
    parent_keep_local(head, root)
    objs.append(head)

    neck = create_cylinder("Neck", 0.065, 0.12, 14, (0.0, 0.0, -0.10), mat=mats["navy"])
    helmet = create_sphere("Helmet", 0.155, (0.94, 1.08, 1.05), (0.0, 0.0, 0.03), mat=mats["white"])
    visor = create_sphere("Visor", 0.138, (0.86, 0.92, 0.65), (0.0, 0.045, 0.025), mat=mats["navy"])
    for side, sx in (("L", -0.048), ("R", 0.048)):
        eye = create_sphere(f"Optic_{side}", 0.022, (1.0, 0.5, 1.0), (sx, 0.155, 0.03), mat=mats["cyan"], segments=12, rings=8)
        parent_keep_local(eye, head)
        objs.append(eye)
    for side, sx in (("L", -0.145), ("R", 0.145)):
        ear = create_cylinder(f"EarPod_{side}", 0.045, 0.03, 16, (sx, 0.0, 0.03), rot_xyz=(0, math.radians(90), 0), mat=mats["cyan"])
        parent_keep_local(ear, head)
        objs.append(ear)

    for o in (neck, helmet, visor):
        parent_keep_local(o, head)
        objs.append(o)

    # Arms (shoulder pivots at X=+-0.26, Z=1.37)
    for side, sx in (("Left", -0.26), ("Right", 0.26)):
        arm_pivot = bpy.data.objects.new(f"{side}Arm_Pivot", None)
        arm_pivot.location = (sx, 0.0, 1.37)
        bpy.context.collection.objects.link(arm_pivot)
        parent_keep_local(arm_pivot, root)
        objs.append(arm_pivot)

        pauldron = create_sphere(f"{side}Pauldron", 0.085, (1.05, 1.05, 0.95), (sx * 0.06, 0.0, 0.01), mat=mats["white"])
        parent_keep_local(pauldron, arm_pivot)
        upper_arm = create_cylinder(f"{side}UpperArm", 0.055, 0.26, 14, (0.0, 0.0, -0.15), mat=mats["slate"])
        parent_keep_local(upper_arm, arm_pivot)
        arm_shell = create_cylinder(f"{side}UpperArmShell", 0.064, 0.18, 14, (0.0, 0.0, -0.14), mat=mats["white"])
        parent_keep_local(arm_shell, arm_pivot)

        forearm_pivot = bpy.data.objects.new(f"{side}Forearm_Pivot", None)
        forearm_pivot.location = (0.0, 0.0, -0.29)
        bpy.context.collection.objects.link(forearm_pivot)
        parent_keep_local(forearm_pivot, arm_pivot)

        elbow = create_sphere(f"{side}Elbow", 0.052, (1.0, 1.0, 1.0), (0.0, 0.0, 0.0), mat=mats["navy"])
        parent_keep_local(elbow, forearm_pivot)
        forearm = create_cone(f"{side}Forearm", 0.048, 0.065, 0.24, 14, (0.0, 0.0, -0.13), mat=mats["white"])
        parent_keep_local(forearm, forearm_pivot)
        cuff = create_cylinder(f"{side}Cuff", 0.052, 0.025, 14, (0.0, 0.0, -0.22), mat=mats["cyan"])
        parent_keep_local(cuff, forearm_pivot)
        hand = create_box(f"{side}Hand", (0.06, 0.08, 0.09), (0.0, 0.01, -0.28), mat=mats["navy"], bevel=0.015)
        parent_keep_local(hand, forearm_pivot)

        objs.extend([pauldron, upper_arm, arm_shell, forearm_pivot, elbow, forearm, cuff, hand])

    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "ExplorerAvatar.blend"))
    export_fbx(objs, "ExplorerAvatar.fbx")


# ==============================================================================
# 2. KNOWLEDGE CORE (GRAND TEMPLE ROTUNDA + MASSIVE GLOBE + 3 ORBITAL RINGS)
# ==============================================================================
def build_knowledge_core():
    clear_scene()
    mats = make_materials()
    objs = []

    root = bpy.data.objects.new("KnowledgeCore_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    # Temple base & columns (Z=0.0..6.0)
    base1 = create_cylinder("CorePedestal_Base", 7.8, 0.50, 24, (0, 0, 0.25), mat=mats["navy"], bevel=0.04)
    base2 = create_cylinder("CorePedestal_Mid", 6.2, 0.55, 24, (0, 0, 0.75), mat=mats["slate"], bevel=0.04)
    base3 = create_cylinder("CorePedestal_GlowRing", 5.8, 0.14, 32, (0, 0, 1.05), mat=mats["cyan"])
    portal_floor = create_cylinder("CorePortalFloor", 4.5, 0.12, 24, (0, 0, 1.06), mat=mats["blue"])
    upper_crown = create_torus("CoreTempleCrown", 5.2, 0.35, 36, 12, (0, 0, 5.4), mat=mats["white"])
    crown_glow = create_torus("CoreTempleCrownGlow", 5.2, 0.14, 36, 10, (0, 0, 5.15), mat=mats["cyan"])

    for o in (base1, base2, base3, portal_floor, upper_crown, crown_glow):
        parent_keep_local(o, root)
        objs.append(o)

    # 6 architectural pillars around the rotunda (leaving front gap clear!)
    pillar_angles = [35, 85, 135, 225, 275, 325]
    for idx, deg in enumerate(pillar_angles):
        ang = math.radians(deg - 90)  # -90 so 0 deg is front (-Y in Blender)
        px = 5.2 * math.cos(ang)
        py = 5.2 * math.sin(ang)
        col = create_cylinder(f"CorePillar_{idx+1}", 0.32, 4.4, 16, (px, py, 3.2), mat=mats["white"], bevel=0.02)
        trim = create_cylinder(f"CorePillarGlow_{idx+1}", 0.35, 0.18, 16, (px, py, 4.9), mat=mats["cyan"])
        parent_keep_local(col, root)
        parent_keep_local(trim, root)
        objs.extend([col, trim])

    # Central elevated Knowledge Core Globe (Z=10.8, pivot at exact center!)
    sphere = create_sphere("CoreInnerSphere", 4.4, (1, 1, 1), (0, 0, 10.8), mat=mats["blue"], segments=40, rings=28)
    parent_keep_local(sphere, root)
    objs.append(sphere)

    # Outer wireframe geodesic lattice
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=4.65, location=(0, 0, 10.8))
    shell = bpy.context.active_object
    shell.name = "CoreOuterLattice"
    wire = shell.modifiers.new(name="Wireframe", type='WIREFRAME')
    wire.thickness = 0.055
    bpy.context.view_layer.objects.active = shell
    bpy.ops.object.modifier_apply(modifier=wire.name)
    assign_mat(shell, mats["cyan"])
    auto_uv(shell)
    parent_keep_local(shell, root)
    objs.append(shell)

    # Three sweeping tilted orbital rings
    r1 = create_torus("CoreRing_Alpha", 5.8, 0.11, 64, 12, (0, 0, 10.8), (math.radians(24), math.radians(12), 0), mats["cyan"])
    r2 = create_torus("CoreRing_Beta", 6.8, 0.10, 72, 12, (0, 0, 10.8), (math.radians(-30), math.radians(-22), 0), mats["violet"])
    r3 = create_torus("CoreRing_Gamma", 7.7, 0.09, 72, 12, (0, 0, 10.8), (math.radians(52), math.radians(-14), 0), mats["amber"])
    for r in (r1, r2, r3):
        parent_keep_local(r, root)
        objs.append(r)

    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "KnowledgeCore.blend"))
    export_fbx(objs, "KnowledgeCore.fbx")


# ==============================================================================
# 3. COMMUNITY PORTAL ARCH (MATCHING THE 6 COLORFUL PORTALS IN REFERENCE)
# ==============================================================================
def build_community_portal():
    clear_scene()
    mats = make_materials()
    objs = []

    root = bpy.data.objects.new("CommunityPortal_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    # Stepped circular dais (Z=0.0..0.48)
    step1 = create_cylinder("PortalStep1", 3.8, 0.24, 32, (0, 0, 0.12), mat=mats["slate"], bevel=0.03)
    step2 = create_cylinder("PortalStep2", 3.3, 0.26, 32, (0, 0, 0.36), mat=mats["navy"], bevel=0.03)
    rim_glow = create_torus("PortalBaseGlow", 3.45, 0.11, 48, 12, (0, 0, 0.49), mat=mats["cyan"])

    # Outer arched shell (tall glowing curved portal matching reference)
    pillar_l = create_box("PortalPillar_L", (0.62, 0.78, 4.3), (-2.45, 0, 2.55), mat=mats["silver"], bevel=0.06, smooth=True)
    pillar_r = create_box("PortalPillar_R", (0.62, 0.78, 4.3), (2.45, 0, 2.55), mat=mats["silver"], bevel=0.06, smooth=True)
    arch_outer = create_torus("PortalArchFrame", 2.45, 0.34, 44, 14, (0, 0, 4.6), (math.radians(90), 0, 0), mats["silver"])
    arch_glow = create_torus("PortalArchGlow", 2.14, 0.14, 48, 12, (0, 0, 4.55), (math.radians(90), 0, 0), mats["cyan"])
    # Inner glowing gate ring & full arched holographic glass curtain
    gate_ring = create_torus("PortalGateRing", 1.50, 0.11, 40, 12, (0, 0, 2.15), (math.radians(90), 0, 0), mats["cyan"])
    gate_curtain = create_cylinder("PortalCurtain", 1.46, 0.05, 32, (0, 0, 2.15), (math.radians(90), 0, 0), mats["glass"])
    header_plate = create_box("PortalHeaderPlate", (4.2, 0.08, 4.8), (0, 0, 2.95), mat=mats["glass"], bevel=0.04)

    for o in (step1, step2, rim_glow, pillar_l, pillar_r, arch_outer, arch_glow, gate_ring, gate_curtain, header_plate):
        parent_keep_local(o, root)
        objs.append(o)

    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "CommunityPortal.blend"))
    export_fbx(objs, "CommunityPortal.fbx")


# ==============================================================================
# 4. GRAND CENTRAL STAIRCASE (ASCENDING FROM Z=0 TO Z=1.8 IN +Y BLENDER)
# ==============================================================================
def build_grand_staircase():
    clear_scene()
    mats = make_materials()
    objs = []

    root = bpy.data.objects.new("GrandStaircase_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    num_steps = 10
    total_len = 12.0
    total_rise = 1.60
    step_d = total_len / num_steps
    step_h = total_rise / num_steps
    width = 9.0

    for i in range(num_steps):
        y = -total_len * 0.5 + (i + 0.5) * step_d
        z = (i + 0.5) * step_h
        tread = create_box(f"StairStep_{i+1}", (width, step_d + 0.05, step_h), (0, y, z), mat=mats["slate"], bevel=0.015)
        edge = create_box(f"StairGlow_{i+1}", (width - 0.3, 0.06, 0.04), (0, y - step_d * 0.48, z + step_h * 0.42), mat=mats["cyan"], bevel=0.005)
        parent_keep_local(tread, root)
        parent_keep_local(edge, root)
        objs.extend([tread, edge])

    # Side balustrades + glowing handrails
    slope_ang = math.atan2(total_rise, total_len)
    rail_len = math.hypot(total_len, total_rise) + 0.6
    for side, sx in (("L", -width * 0.5 - 0.2), ("R", width * 0.5 + 0.2)):
        wall = create_box(f"StairWall_{side}", (0.35, rail_len, 0.95), (sx, 0, total_rise * 0.5 + 0.45), rot_xyz=(slope_ang, 0, 0), mat=mats["white"], bevel=0.04)
        rail = create_box(f"StairRail_{side}", (0.18, rail_len, 0.10), (sx, 0, total_rise * 0.5 + 0.98), rot_xyz=(slope_ang, 0, 0), mat=mats["cyan"], bevel=0.02)
        parent_keep_local(wall, root)
        parent_keep_local(rail, root)
        objs.extend([wall, rail])

    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "GrandStaircase.blend"))
    export_fbx(objs, "GrandStaircase.fbx")


# ==============================================================================
# 5. FUTURISTIC ARCHITECTURE, TREES, PLANTERS, HOLO TABLE
# ==============================================================================
def build_environment_props():
    # A. Observatory Pavilion Building
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("ObservatoryBuilding_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    for idx, (r, h, z, m) in enumerate([
        (10.0, 4.5, 2.25, mats["white"]),
        (12.2, 1.2, 4.8, mats["slate"]),
        (12.5, 0.28, 5.4, mats["cyan"]),
        (8.2, 3.8, 7.2, mats["white"]),
        (9.6, 0.9, 9.2, mats["navy"]),
        (9.8, 0.24, 9.7, mats["cyan"]),
        (5.4, 2.5, 10.8, mats["silver"]),
    ]):
        part = create_cylinder(f"ObsTier_{idx+1}", r, h, 28, (0, 0, z), mat=m, bevel=0.06)
        parent_keep_local(part, root)
        objs.append(part)
    dome = create_sphere("ObsDome", 4.2, (1, 1, 0.55), (0, 0, 12.0), mat=mats["blue"])
    parent_keep_local(dome, root)
    objs.append(dome)
    export_fbx(objs, "ObservatoryBuilding.fbx")

    # B. Tall Spire Tower
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("SpireTower_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    p1 = create_box("SpireBase", (5.5, 5.5, 14.0), (0, 0, 7.0), mat=mats["white"], bevel=0.25, smooth=True)
    p2 = create_box("SpireMid", (4.0, 4.0, 14.0), (0, 0, 20.0), mat=mats["slate"], bevel=0.20, smooth=True)
    p3 = create_cone("SpireTop", 2.2, 0.3, 12.0, 8, (0, 0, 32.0), mat=mats["silver"])
    fin1 = create_box("SpireGlowF", (0.4, 5.7, 26.0), (0, 0, 13.5), mat=mats["cyan"], bevel=0.05)
    fin2 = create_box("SpireGlowS", (5.7, 0.4, 26.0), (0, 0, 13.5), mat=mats["blue"], bevel=0.05)
    for o in (p1, p2, p3, fin1, fin2):
        parent_keep_local(o, root)
        objs.append(o)
    export_fbx(objs, "SpireTower.fbx")

    # C. Hovering Saucer Observatory
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("HoverSaucer_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    disc1 = create_cone("SaucerUpper", 11.0, 4.5, 2.6, 32, (0, 0, 1.3), mat=mats["white"])
    disc2 = create_cone("SaucerLower", 4.5, 11.0, 2.2, 32, (0, 0, -1.1), mat=mats["slate"])
    rim = create_torus("SaucerRimGlow", 11.1, 0.25, 48, 12, (0, 0, 0), mat=mats["cyan"])
    ring_out = create_torus("SaucerOuterRing", 14.2, 0.35, 48, 12, (0, 0, -0.5), mat=mats["silver"])
    spire = create_cylinder("SaucerAntenna", 0.35, 5.5, 12, (0, 0, 4.8), mat=mats["cyan"])
    for o in (disc1, disc2, rim, ring_out, spire):
        parent_keep_local(o, root)
        objs.append(o)
    export_fbx(objs, "HoverSaucer.fbx")

    # D. Stylized Tree (tall branching trunk + elevated multi-tier canopy)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("StylizedTree_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    trunk = create_cone("TreeTrunk", 0.34, 0.15, 4.6, 12, (0, 0, 2.3), mat=mats["bark"])
    b1 = create_cone("TreeBranch1", 0.16, 0.07, 2.1, 10, (0.70, 0.1, 4.0), rot_xyz=(0, math.radians(-38), 0), mat=mats["bark"])
    b2 = create_cone("TreeBranch2", 0.15, 0.07, 1.9, 10, (-0.65, -0.2, 3.8), rot_xyz=(0, math.radians(40), 0), mat=mats["bark"])
    b3 = create_cone("TreeBranch3", 0.14, 0.06, 1.7, 10, (0.0, 0.65, 4.1), rot_xyz=(math.radians(36), 0, 0), mat=mats["bark"])
    for o in (trunk, b1, b2, b3):
        parent_keep_local(o, root)
        objs.append(o)

    canopy_specs = [
        ((0.0, 0.0, 5.5), (1.75, 1.70, 1.25)),
        ((1.3, 0.35, 4.8), (1.20, 1.15, 0.90)),
        ((-1.2, -0.35, 4.7), (1.15, 1.15, 0.85)),
        ((0.2, -1.10, 5.0), (1.10, 1.05, 0.85)),
        ((-0.2, 1.15, 5.1), (1.15, 1.10, 0.85)),
    ]
    for idx, (loc, sc) in enumerate(canopy_specs):
        leaf = create_sphere(f"TreeCanopy_{idx+1}", 1.0, sc, loc, mat=mats["foliage"], segments=16, rings=12)
        parent_keep_local(leaf, root)
        objs.append(leaf)
    export_fbx(objs, "StylizedTree.fbx")

    # E. Curved Planter Bed
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("PlanterBed_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    outer = create_cylinder("PlanterCurb", 3.6, 0.65, 28, (0, 0, 0.325), mat=mats["white"], bevel=0.05)
    trim = create_torus("PlanterGlow", 3.62, 0.07, 36, 10, (0, 0, 0.56), mat=mats["cyan"])
    soil = create_cylinder("PlanterSoil", 3.2, 0.55, 24, (0, 0, 0.32), mat=mats["bark"])
    for o in (outer, trim, soil):
        parent_keep_local(o, root)
        objs.append(o)
    export_fbx(objs, "PlanterBed.fbx")

    # F. Holographic Mini-Globe Table (Foreground Right Reference Detail)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("HoloTable_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    t_base = create_cylinder("HoloTableBase", 1.8, 0.30, 24, (0, 0, 0.15), mat=mats["navy"], bevel=0.04)
    t_ring = create_torus("HoloTableRing", 1.75, 0.07, 32, 10, (0, 0, 0.32), mat=mats["cyan"])
    t_globe = create_sphere("HoloTableGlobe", 1.05, (1, 1, 1), (0, 0, 1.65), mat=mats["blue"], segments=24, rings=16)
    t_orbit = create_torus("HoloTableOrbit", 1.35, 0.04, 32, 8, (0, 0, 1.65), (math.radians(28), math.radians(15), 0), mat=mats["cyan"])
    for o in (t_base, t_ring, t_globe, t_orbit):
        parent_keep_local(o, root)
        objs.append(o)
    for i in range(3):
        ang = math.radians(-50 + i * 50)
        sx = 1.6 * math.sin(ang)
        sy = -1.6 * math.cos(ang)
        scr = create_box(f"HoloScreen_{i+1}", (1.0, 0.05, 0.65), (sx, sy, 1.05), rot_xyz=(math.radians(-22), 0, ang), mat=mats["glass"], bevel=0.01)
        parent_keep_local(scr, root)
        objs.append(scr)
    export_fbx(objs, "HoloTable.fbx")


# ==============================================================================
# 6. EXISTING GAMEPLAY MODELS (REBUILT PROPERLY IN Z-UP!)
# ==============================================================================
def build_gameplay_structures():
    # A. QuizStation
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("QuizStation_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    base = create_cylinder("StationBase", 1.25, 0.22, 16, (0, 0, 0.11), mat=mats["navy"], bevel=0.03)
    pedestal = create_box("StationPedestal", (0.72, 0.52, 1.15), (0, 0, 0.72), mat=mats["slate"], bevel=0.04)
    screen_frame = create_box("StationScreenFrame", (1.28, 0.08, 0.80), (0, 0.14, 1.38), rot_xyz=(math.radians(22), 0, 0), mat=mats["silver"], bevel=0.02)
    screen_glow = create_box("StationScreenGlow", (1.12, 0.04, 0.66), (0, 0.17, 1.39), rot_xyz=(math.radians(22), 0, 0), mat=mats["cyan"], bevel=0.01)
    arch = create_torus("StationHoloArch", 1.12, 0.055, 32, 10, (0, -0.14, 1.85), (math.radians(90), 0, 0), mats["blue"])
    for o in (base, pedestal, screen_frame, screen_glow, arch):
        parent_keep_local(o, root)
        objs.append(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "QuizStation.blend"))
    export_fbx(objs, "QuizStation.fbx")

    # B. IslandPlatform (top surface at Z = 0.00!)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("IslandPlatform_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    deck = create_cylinder("PlatformDeck", 14.5, 0.80, 16, (0, 0, -0.40), mat=mats["navy"], bevel=0.06)
    rim = create_torus("PlatformRim", 14.55, 0.18, 48, 10, (0, 0, -0.05), mat=mats["cyan"])
    under_hull = create_cylinder("PlatformHull", 10.0, 2.2, 12, (0, 0, -1.9), mat=mats["slate"], bevel=0.10)
    core_cone = create_cone("PlatformThruster", 4.5, 1.4, 2.6, 16, (0, 0, -4.1), mat=mats["blue"])
    for o in (deck, rim, under_hull, core_cone):
        parent_keep_local(o, root)
        objs.append(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "IslandPlatform.blend"))
    export_fbx(objs, "IslandPlatform.fbx")

    # C. WelcomePavilion
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("WelcomePavilion_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    floor = create_cylinder("PavilionFloor", 6.2, 0.30, 16, (0, 0, 0.15), mat=mats["slate"], bevel=0.04)
    parent_keep_local(floor, root)
    objs.append(floor)
    for i in range(4):
        ang = math.radians(45 + i * 90)
        px = 5.1 * math.cos(ang)
        py = 5.1 * math.sin(ang)
        col = create_box(f"PavilionPillar_{i+1}", (0.45, 0.45, 4.4), (px, py, 2.3), rot_xyz=(0, 0, ang), mat=mats["silver"], bevel=0.04)
        parent_keep_local(col, root)
        objs.append(col)
    canopy = create_cylinder("PavilionCanopy", 5.2, 0.42, 16, (0, 0, 4.65), mat=mats["white"], bevel=0.05)
    canopy_ring = create_torus("PavilionHalo", 4.8, 0.10, 40, 10, (0, 0, 4.92), mat=mats["cyan"])
    monument = create_box("FoundingMonument", (3.2, 0.34, 2.2), (0, -2.5, 1.35), mat=mats["navy"], bevel=0.04)
    monument_trim = create_box("FoundingMonumentTrim", (3.34, 0.18, 2.34), (0, -2.52, 1.35), mat=mats["cyan"], bevel=0.02)
    for o in (canopy, canopy_ring, monument, monument_trim):
        parent_keep_local(o, root)
        objs.append(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "WelcomePavilion.blend"))
    export_fbx(objs, "WelcomePavilion.fbx")


# ==============================================================================
# 7. SIX COMMUNITY LANDMARKS (Z-UP IN BLENDER -> UPRIGHT IN UNITY!)
# ==============================================================================
def build_destination_landmarks():
    # 1. CIS: Neural network brain crystal + interconnected nodes (Violet)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("CIS_Landmark_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    base = create_cylinder("CIS_Plinth", 3.6, 0.6, 16, (0, 0, 0.3), mat=mats["slate"], bevel=0.04)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.85, location=(0, 0, 3.8))
    brain = bpy.context.active_object
    brain.name = "CIS_NeuralCore"
    assign_mat(brain, mats["violet"])
    auto_uv(brain)
    ring = create_torus("CIS_Ring", 2.5, 0.10, 36, 10, (0, 0, 3.8), (math.radians(35), 0, 0), mats["cyan"])
    for o in (base, brain, ring):
        parent_keep_local(o, root)
        objs.append(o)
    for i in range(6):
        a = math.radians(i * 60)
        nx, ny = 3.2 * math.cos(a), 3.2 * math.sin(a)
        nz = 3.2 + (0.8 if i % 2 == 0 else -0.6)
        node = create_sphere(f"CIS_Node_{i+1}", 0.42, (1, 1, 1), (nx, ny, nz), mat=mats["violet"], segments=16, rings=12)
        parent_keep_local(node, root)
        objs.append(node)
    export_fbx(objs, "CIS_Landmark.fbx")

    # 2. CS: Digital City Server Towers + Cyber Arch (Emerald Green + Cyan)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("CS_Landmark_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    specs = [(-4.2, 2.0, 5.8), (-2.2, 3.0, 7.6), (2.2, 3.0, 7.6), (4.2, 2.0, 5.8)]
    for idx, (x, y, h) in enumerate(specs):
        t = create_box(f"CS_Tower_{idx+1}", (1.3, 1.3, h), (x, y, h * 0.5), mat=mats["navy"], bevel=0.05)
        strip = create_box(f"CS_Strip_{idx+1}", (0.22, 1.38, h - 0.6), (x, y, h * 0.5), mat=mats["green"], bevel=0.01)
        parent_keep_local(t, root)
        parent_keep_local(strip, root)
        objs.extend([t, strip])
    arch = create_torus("CS_CyberArch", 3.8, 0.22, 36, 12, (0, 1.5, 3.8), (math.radians(90), 0, 0), mats["green"])
    parent_keep_local(arch, root)
    objs.append(arch)
    export_fbx(objs, "CS_Landmark.fbx")

    # 3. RAS: Robotic Arm Rig + Autonomous Rover (Amber / Orange)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("RAS_Landmark_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    turntable = create_cylinder("RAS_Turntable", 2.2, 0.5, 20, (0, 2.0, 0.25), mat=mats["slate"], bevel=0.04)
    lower_arm = create_box("RAS_LowerArm", (0.55, 0.55, 2.8), (0, 2.0, 1.7), rot_xyz=(math.radians(-18), 0, 0), mat=mats["silver"], bevel=0.04)
    joint = create_cylinder("RAS_Joint", 0.45, 0.75, 16, (0, 2.5, 3.0), rot_xyz=(0, math.radians(90), 0), mat=mats["amber"], bevel=0.02)
    upper_arm = create_box("RAS_UpperArm", (0.42, 0.42, 2.3), (0, 1.6, 3.8), rot_xyz=(math.radians(42), 0, 0), mat=mats["white"], bevel=0.04)
    rover_body = create_box("RAS_RoverBody", (1.6, 2.2, 0.55), (-3.8, 1.0, 0.65), mat=mats["navy"], bevel=0.05)
    lidar = create_cylinder("RAS_RoverLidar", 0.28, 0.32, 16, (-3.8, 1.4, 1.08), mat=mats["amber"], bevel=0.02)
    for o in (turntable, lower_arm, joint, upper_arm, rover_body, lidar):
        parent_keep_local(o, root)
        objs.append(o)
    export_fbx(objs, "RAS_Landmark.fbx")

    # 4. IAS: Smart Factory Gantry + Conveyor (Gold / Amber-Yellow)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("IAS_Landmark_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    conveyor = create_box("IAS_Conveyor", (8.0, 1.8, 0.85), (0, 2.2, 0.45), mat=mats["slate"], bevel=0.04)
    track = create_box("IAS_ConveyorTrack", (7.8, 1.3, 0.12), (0, 2.2, 0.92), mat=mats["gold"], bevel=0.01)
    gantry_l = create_box("IAS_GantryL", (0.5, 0.5, 4.2), (-3.2, 2.2, 2.1), mat=mats["silver"], bevel=0.03)
    gantry_r = create_box("IAS_GantryR", (0.5, 0.5, 4.2), (3.2, 2.2, 2.1), mat=mats["silver"], bevel=0.03)
    gantry_top = create_box("IAS_GantryTop", (7.2, 0.65, 0.55), (0, 2.2, 4.3), mat=mats["navy"], bevel=0.03)
    for o in (conveyor, track, gantry_l, gantry_r, gantry_top):
        parent_keep_local(o, root)
        objs.append(o)
    export_fbx(objs, "IAS_Landmark.fbx")

    # 5. WIE: Helix Innovation Sculpture + Garden Arch (Magenta / Rose)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("WIE_Landmark_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    plinth = create_cylinder("WIE_Plinth", 3.5, 0.45, 24, (0, 2.0, 0.225), mat=mats["white"], bevel=0.04)
    parent_keep_local(plinth, root)
    objs.append(plinth)
    for i in range(14):
        t = i / 13.0
        z = 0.8 + t * 4.8
        a = t * math.pi * 2.2
        for strand, offset, m in (("A", 0, mats["magenta"]), ("B", math.pi, mats["violet"])):
            px = 1.25 * math.cos(a + offset)
            py = 2.0 + 1.25 * math.sin(a + offset)
            s = create_sphere(f"WIE_Helix_{strand}_{i}", 0.28, (1, 1, 1), (px, py, z), mat=m, segments=14, rings=10)
            parent_keep_local(s, root)
            objs.append(s)
    arch1 = create_torus("WIE_GardenArch", 4.8, 0.16, 40, 12, (0, 2.0, 0.5), (math.radians(90), 0, 0), mats["magenta"])
    parent_keep_local(arch1, root)
    objs.append(arch1)
    export_fbx(objs, "WIE_Landmark.fbx")

    # 6. SIGHT: Sustainable Eco-Tower + Solar Canopy + Wind Turbine (Cyan / Turquoise)
    clear_scene()
    mats = make_materials()
    objs = []
    root = bpy.data.objects.new("SIGHT_Landmark_Root", None)
    bpy.context.collection.objects.link(root)
    objs.append(root)

    eco_base = create_cylinder("SIGHT_EcoBase", 3.2, 2.2, 16, (0, 2.2, 1.1), mat=mats["white"], bevel=0.05)
    eco_top = create_cylinder("SIGHT_EcoTop", 2.3, 2.0, 16, (0, 2.2, 3.1), mat=mats["cyan"], bevel=0.05)
    solar_panel = create_box("SIGHT_SolarCanopy", (4.5, 2.6, 0.16), (-4.2, 1.8, 2.6), rot_xyz=(math.radians(-22), 0, 0), mat=mats["blue"], bevel=0.02)
    solar_pole = create_cylinder("SIGHT_SolarPole", 0.22, 2.6, 12, (-4.2, 1.8, 1.3), mat=mats["silver"])
    turbine_mast = create_cylinder("SIGHT_TurbineMast", 0.20, 5.8, 12, (4.2, 2.0, 2.9), mat=mats["white"])
    turbine_hub = bpy.data.objects.new("SIGHT_TurbineHub", None)
    turbine_hub.location = (4.2, 1.7, 5.7)
    bpy.context.collection.objects.link(turbine_hub)
    parent_keep_local(turbine_hub, root)
    hub_cap = create_cylinder("SIGHT_HubCap", 0.35, 0.6, 12, (0, 0, 0), rot_xyz=(math.radians(90), 0, 0), mat=mats["cyan"])
    parent_keep_local(hub_cap, turbine_hub)

    for o in (eco_base, eco_top, solar_panel, solar_pole, turbine_mast, turbine_hub, hub_cap):
        if o not in (turbine_hub, hub_cap):
            parent_keep_local(o, root)
        objs.append(o)

    for i in range(3):
        ang = math.radians(i * 120)
        blade = create_box(f"SIGHT_Blade_{i+1}", (0.24, 0.08, 2.1), (1.05 * math.sin(ang), -0.25, 1.05 * math.cos(ang)), rot_xyz=(0, ang, 0), mat=mats["white"], bevel=0.01)
        parent_keep_local(blade, turbine_hub)
        objs.append(blade)

    export_fbx(objs, "SIGHT_Landmark.fbx")


if __name__ == "__main__":
    build_explorer_avatar()
    build_knowledge_core()
    build_community_portal()
    build_grand_staircase()
    build_environment_props()
    build_gameplay_structures()
    build_destination_landmarks()
    print("ALL BLENDER ASSETS REGENERATED SUCCESSFULLY (Z-UP FIXED)")
