# PC Expert - procedural PC parts builder for Blender 4.5
# Builds stylized PC components in a shared "installed" coordinate frame
# (Unity axes: X right/case front, Y up, Z toward viewer) and exports FBX.
import bpy
import math
import os
from mathutils import Vector

OUT = "/home/beluga/Projects/PC Expert/Assets/Resources/PCParts"

PALETTE = {
    "MetalBlack": (0.065, 0.070, 0.082),
    "MetalDark": (0.16, 0.18, 0.21),
    "MetalLight": (0.68, 0.71, 0.76),
    "MetalWhite": (0.86, 0.88, 0.91),
    "Steel": (0.58, 0.61, 0.66),
    "PlasticBlack": (0.035, 0.038, 0.045),
    "PlasticDark": (0.09, 0.10, 0.12),
    "PlasticGray": (0.25, 0.27, 0.31),
    "PlasticLight": (0.78, 0.80, 0.84),
    "Rubber": (0.03, 0.03, 0.035),
    "DeskMat": (0.06, 0.07, 0.10),
    "PCBBlack": (0.05, 0.065, 0.075),
    "PCBBlue": (0.04, 0.09, 0.19),
    "PCBGreen": (0.04, 0.16, 0.09),
    "Gold": (0.83, 0.62, 0.21),
    "Copper": (0.72, 0.39, 0.20),
    "FanBlade": (0.10, 0.115, 0.14),
    "FanHub": (0.055, 0.06, 0.07),
    "FinSilver": (0.78, 0.81, 0.85),
    "FinDark": (0.12, 0.13, 0.15),
    "AccentRed": (0.78, 0.16, 0.16),
    "AccentBlue": (0.12, 0.40, 0.90),
    "AccentGreen": (0.16, 0.72, 0.40),
    "AccentOrange": (0.94, 0.52, 0.08),
    "AccentTeal": (0.07, 0.70, 0.68),
    "AccentPurple": (0.48, 0.34, 0.92),
    "AccentWhite": (0.92, 0.94, 0.96),
    "LabelWhite": (0.88, 0.90, 0.93),
    "LabelBronze": (0.66, 0.45, 0.22),
    "LabelGold": (0.80, 0.66, 0.24),
    "LabelBlack": (0.06, 0.065, 0.075),
    "ScreenGlass": (0.012, 0.014, 0.02),
    "LED_Cyan": (0.10, 0.82, 0.93),
    "LED_White": (0.86, 0.92, 1.0),
    "LED_Red": (0.96, 0.20, 0.20),
    "LED_Green": (0.22, 0.86, 0.36),
    "LED_Blue": (0.20, 0.48, 0.98),
    "LED_Purple": (0.64, 0.32, 0.98),
    "LED_Pink": (0.95, 0.28, 0.62),
    "LED_Orange": (0.98, 0.55, 0.20),
}

METALLIC_HINTS = ("Metal", "Steel", "Gold", "Copper", "Fin")
S = (-0.070, 0.318)  # CPU socket center (case frame)


def u2b(x, y, z):
    """Unity-space point -> Blender-space point."""
    return (-x, -z, y)


def get_mat(name):
    m = bpy.data.materials.get(name)
    if m is not None:
        return m
    col = PALETTE.get(name, (0.5, 0.5, 0.5))
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*col, 1.0)
    metal = 0.75 if any(h in name for h in METALLIC_HINTS) else 0.0
    if name in ("PlasticBlack", "PlasticDark", "PlasticGray", "PlasticLight", "Rubber", "DeskMat"):
        metal = 0.0
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = 0.33 if metal > 0 else 0.55
    if name.startswith("LED_") or name == "ScreenGlass":
        bsdf.inputs["Emission Color"].default_value = (*col, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 3.0 if name.startswith("LED_") else 0.0
    m.diffuse_color = (*col, 1.0)
    return m


def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for b in list(block):
            if b.users == 0:
                block.remove(b)


def new_root(name):
    r = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(r)
    r.empty_display_size = 0.02
    return r


def _bevel(o, width, segments=1):
    if width <= 0:
        return
    bpy.context.view_layer.objects.active = o
    mod = o.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40)
    bpy.ops.object.modifier_apply(modifier=mod.name)


def box(name, center, size, mat, parent, bevel=0.0, bseg=1):
    cx, cy, cz = center
    sx, sy, sz = size
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object
    o.name = name
    o.scale = (sx, sz, sy)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        _bevel(o, min(bevel, min(sx, sy, sz) * 0.24), bseg)
    o.location = u2b(cx, cy, cz)
    if parent is not None:
        o.parent = parent
    o.data.materials.append(get_mat(mat))
    return o


def cyl(name, center, radius, length, axis, mat, parent, verts=32, bevel=0.0):
    rot = {"y": (0, 0, 0), "z": (math.radians(90), 0, 0), "x": (0, math.radians(90), 0)}[axis]
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=length, location=(0, 0, 0), rotation=rot)
    o = bpy.context.active_object
    o.name = name
    for p in o.data.polygons:
        p.use_smooth = abs(p.normal.z) < 0.9
    if bevel > 0:
        _bevel(o, min(bevel, radius * 0.25, length * 0.24), 1)
    o.location = u2b(*center)
    if parent is not None:
        o.parent = parent
    o.data.materials.append(get_mat(mat))
    return o


def cyl_between(name, a, b, radius, mat, parent, verts=18):
    """Cylinder connecting two points given in Unity-space coordinates."""
    pa = Vector(u2b(*a))
    pb = Vector(u2b(*b))
    d = pb - pa
    length = d.length
    if length < 1e-6:
        return None
    mid = (pa + pb) * 0.5
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=length, location=mid)
    o = bpy.context.active_object
    o.name = name
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = d.to_track_quat("Z", "Y")
    for p in o.data.polygons:
        p.use_smooth = abs(p.normal.z) < 0.9
    if parent is not None:
        o.parent = parent
    o.data.materials.append(get_mat(mat))
    return o


def make_spinner(name, center, axis, radius, blades, root, hub_mat="FanHub", blade_mat="FanBlade", blade_count=None):
    """Spinner empty at `center` with hub+blades+Axis marker as children.
    Rotate the empty in Unity around the direction (Axis.position - spinner.position)."""
    n = blade_count or blades
    sp = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(sp)
    sp.empty_display_size = 0.015
    sp.location = u2b(*center)
    sp.parent = root
    # local-space (Blender) construction around origin, then parent
    hub_rot = {
        "z": (math.radians(90), 0, 0),
        "x": (0, math.radians(90), 0),
        "y": (0, 0, 0),
    }[axis]
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=radius * 0.30, depth=0.012, location=(0, 0, 0), rotation=hub_rot)
    hub = bpy.context.active_object
    hub.name = name + "_Hub"
    for p in hub.data.polygons:
        p.use_smooth = abs(p.normal.z) < 0.9
    hub.data.materials.append(get_mat(hub_mat))
    _attach_keep(hub, sp)
    # blades
    for i in range(n):
        ang = 2.0 * math.pi * i / n
        if axis == "z":
            # fan plane = Unity XY -> Blender XZ plane; rotate about Blender Y
            bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0), rotation=(0, ang, 0))
            b = bpy.context.active_object
            b.scale = (radius * 0.74, 0.0015, radius * 0.26)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
            # offset radially (in Blender XZ plane, along rotated X)
            r_mid = radius * 0.55
            b.location = (math.cos(ang) * r_mid, 0.0, -math.sin(ang) * r_mid)
        elif axis == "x":
            # fan plane = Unity YZ -> Blender YZ plane; rotate about Blender X
            bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0), rotation=(ang, 0, 0))
            b = bpy.context.active_object
            b.scale = (0.0015, radius * 0.74, radius * 0.26)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
            r_mid = radius * 0.55
            b.location = (0.0, math.cos(ang) * r_mid, math.sin(ang) * r_mid)
        else:
            # axis == 'y': fan plane = Unity XZ -> Blender XY plane; rotate about Blender Z
            bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0), rotation=(0, 0, ang))
            b = bpy.context.active_object
            b.scale = (radius * 0.26, radius * 0.74, 0.0015)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
            r_mid = radius * 0.55
            b.location = (math.cos(ang) * r_mid, math.sin(ang) * r_mid, 0.0)
        b.name = "%s_Blade%d" % (name, i)
        b.data.materials.append(get_mat(blade_mat))
        _attach_keep(b, sp)
    # Axis marker: local Blender offset for Unity +0.25 along axis
    if axis == "x":
        off = (-0.25, 0.0, 0.0)
    elif axis == "y":
        off = (0.0, 0.0, 0.25)
    else:
        off = (0.0, -0.25, 0.0)
    ax = bpy.data.objects.new("Axis", None)
    bpy.context.scene.collection.objects.link(ax)
    ax.empty_display_size = 0.01
    ax.parent = sp
    ax.location = off
    return sp


def _attach_keep(o, parent):
    # Children are built around the local origin; parent directly so the FBX
    # exporter writes their offsets relative to the spinner.
    o.parent = parent


def export_model(name, root):
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    objs = [root] + list(root.children_recursive)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = root
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True,
        bake_anim=False,
        mesh_smooth_type="FACE",
    )
    print("[BUILD] %s -> %s (%d bytes)" % (name, path, os.path.getsize(path)))


# ----------------------------------------------------------------------------
# CASE
# ----------------------------------------------------------------------------
def build_case(name, panel_mat, front_mat, accent_mat, led_mat, fan_ring_mat, power_led_mat):
    clear_scene()
    r = new_root(name)
    # main shell
    box("Case_Bottom", (0, 0.005, 0), (0.42, 0.010, 0.20), panel_mat, r, bevel=0.002)
    box("Case_Top", (0, 0.435, 0), (0.42, 0.010, 0.20), panel_mat, r, bevel=0.002)
    box("Case_TopVent", (0.015, 0.4405, 0), (0.25, 0.0015, 0.115), "PlasticBlack", r)
    for i in range(5):
        box("Case_TopVentSlat_%d" % i, (0.015, 0.4415, -0.045 + i * 0.0225), (0.235, 0.0012, 0.006), "PlasticDark", r)
    box("Case_FrontPanel", (0.204, 0.22, 0), (0.012, 0.43, 0.20), front_mat, r, bevel=0.003)
    box("Case_RearPanel", (-0.204, 0.22, 0), (0.012, 0.43, 0.20), panel_mat, r, bevel=0.002)
    box("Case_Tray", (0, 0.22, 0.0955), (0.396, 0.42, 0.008), panel_mat, r)
    # open-side frame lips
    box("Case_LipRear", (-0.198, 0.22, -0.096), (0.008, 0.42, 0.008), panel_mat, r)
    box("Case_LipFront", (0.198, 0.22, -0.096), (0.008, 0.42, 0.008), panel_mat, r)
    box("Case_LipBottom", (0, 0.012, -0.097), (0.39, 0.006, 0.006), panel_mat, r)
    # front mesh slats + accent strips (visible on +X outer face)
    for i in range(9):
        box("Case_FrontSlat_%d" % i, (0.2105, 0.115 + i * 0.024, -0.010), (0.002, 0.008, 0.115), "PlasticBlack", r)
    box("Case_FrontAccent", (0.2108, 0.22, -0.083), (0.0025, 0.36, 0.010), accent_mat, r)
    box("Case_FrontLED", (0.2118, 0.22, -0.070), (0.0015, 0.34, 0.006), led_mat, r)
    box("Case_TopLED", (0.10, 0.4406, -0.083), (0.15, 0.0016, 0.006), led_mat, r)
    # power button + ports on top near the front
    cyl("Case_PowerButton", (0.168, 0.4415, -0.030), 0.0095, 0.006, "y", "MetalLight", r, verts=24, bevel=0.001)
    cyl("Case_PowerLED", (0.148, 0.4412, -0.030), 0.0035, 0.003, "y", power_led_mat, r, verts=16)
    for i, zz in enumerate((-0.048, -0.060, -0.072)):
        box("Case_Port_%d" % i, (0.128, 0.4406, zz), (0.012, 0.0015, 0.005), "PlasticBlack", r)
    # rear I/O shield
    box("Case_IOShield", (-0.2105, 0.363, 0.040), (0.0018, 0.062, 0.034), "Steel", r)
    # bottom-front drive/flat area trims
    box("Case_FloorTrim", (0.10, 0.0105, -0.090), (0.16, 0.0015, 0.010), accent_mat, r)
    # front intake fans (2) facing +X
    for i, fy in enumerate((0.352, 0.228)):
        cyl("Case_FanRing_%d" % i, (0.1855, fy, -0.030), 0.061, 0.022, "x", fan_ring_mat, r, verts=32)
        cyl("Case_FanBack_%d" % i, (0.1840, fy, -0.030), 0.056, 0.006, "x", "PlasticDark", r, verts=28)
        make_spinner("Spinner_Case_Front%d" % i, (0.1835, fy, -0.030), "x", 0.054, 7, r)
    # rear exhaust fan facing -X
    cyl("Case_RearFanRing", (-0.1855, 0.330, -0.018), 0.061, 0.022, "x", fan_ring_mat, r, verts=32)
    cyl("Case_RearFanBack", (-0.1840, 0.330, -0.018), 0.056, 0.006, "x", "PlasticDark", r, verts=28)
    make_spinner("Spinner_Case_Rear", (-0.1835, 0.330, -0.018), "x", 0.054, 7, r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# MOTHERBOARD
# ----------------------------------------------------------------------------
def build_motherboard(name, atx, pcb_mat, heatsink_mat, accent_mat, ram_accent):
    clear_scene()
    r = new_root(name)
    x0 = -0.165
    x1 = 0.140 if atx else 0.079
    y0, y1 = 0.155, 0.399
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    box("MB_PCB", (cx, cy, 0.082), (x1 - x0, y1 - y0, 0.0026), pcb_mat, r, bevel=0.001)
    # edge accent strips
    box("MB_AccentEdgeTop", (cx, y1 - 0.004, 0.0804), (x1 - x0 - 0.012, 0.003, 0.001), accent_mat, r)
    box("MB_AccentEdgeRear", (x0 + 0.004, 0.24, 0.0804), (0.0025, 0.12, 0.001), accent_mat, r)
    # CPU socket
    box("MB_SocketBase", (S[0], S[1], 0.0792), (0.068, 0.068, 0.0034), "PlasticDark", r)
    box("MB_SocketBarTop", (S[0], S[1] + 0.034, 0.0766), (0.078, 0.006, 0.005), "Steel", r)
    box("MB_SocketBarBottom", (S[0], S[1] - 0.034, 0.0766), (0.078, 0.006, 0.005), "Steel", r)
    box("MB_SocketBarLeft", (S[0] - 0.034, S[1], 0.0766), (0.006, 0.074, 0.005), "Steel", r)
    box("MB_SocketBarRight", (S[0] + 0.034, S[1], 0.0766), (0.006, 0.074, 0.005), "Steel", r)
    box("MB_SocketLever", (S[0] + 0.044, S[1] - 0.006, 0.0775), (0.003, 0.07, 0.003), "Steel", r)
    # VRM heatsinks
    box("MB_VRM_Left", (-0.150, 0.315, 0.0752), (0.022, 0.112, 0.010), heatsink_mat, r, bevel=0.002)
    box("MB_VRM_Top", (-0.055, 0.386, 0.0752), (0.125, 0.022, 0.010), heatsink_mat, r, bevel=0.002)
    box("MB_VRM_LeftAccent", (-0.150, 0.315, 0.0700), (0.006, 0.09, 0.0012), accent_mat, r)
    box("MB_VRM_TopAccent", (-0.055, 0.386, 0.0700), (0.09, 0.006, 0.0012), accent_mat, r)
    # RAM slots (4) vertical
    for i in range(4):
        sx = 0.038 + i * 0.0085
        box("MB_RAMSlot_%d" % i, (sx, 0.322, 0.0766), (0.0055, 0.132, 0.0074), "PlasticDark" if i in (0, 2) else "PlasticGray", r)
        box("MB_RAMSlotLatchTop_%d" % i, (sx, 0.392, 0.0766), (0.0055, 0.008, 0.0085), ram_accent, r)
        box("MB_RAMSlotLatchBot_%d" % i, (sx, 0.252, 0.0766), (0.0055, 0.008, 0.0085), ram_accent, r)
    # PCIe slots
    box("MB_PCIe_x16", (-0.095, 0.212, 0.0766), (0.092, 0.0078, 0.0078), "PlasticDark", r)
    box("MB_PCIe_x16_Clip", (-0.050, 0.212, 0.0766), (0.008, 0.0095, 0.0095), accent_mat, r)
    box("MB_PCIe_x16_2", (-0.095, 0.164, 0.0766), (0.092, 0.006, 0.0072), "PlasticDark", r)
    box("MB_PCIe_x1", (-0.118, 0.232, 0.0766), (0.028, 0.006, 0.0065), "PlasticDark", r)
    box("MB_PCIe_x1_2", (0.018, 0.238, 0.0766), (0.028, 0.006, 0.0065), "PlasticDark", r)
    # M.2 connector + mounting screw stand
    box("MB_M2_Connector", (-0.139, 0.255, 0.0766), (0.006, 0.026, 0.0062), "PlasticGray", r)
    cyl("MB_M2_Stand", (-0.053, 0.255, 0.0790), 0.004, 0.003, "z", "Gold", r, verts=12)
    # chipset heatsink
    box("MB_Chipset", (0.045, 0.19, 0.0754), (0.055, 0.055, 0.009), heatsink_mat, r, bevel=0.002)
    box("MB_ChipsetAccent", (0.045, 0.19, 0.0702), (0.034, 0.005, 0.0012), accent_mat, r)
    # 24-pin ATX power + 8-pin EPS
    box("MB_Power24", (x1 - 0.007, 0.318, 0.0748), (0.008, 0.046, 0.011), "PlasticLight", r, bevel=0.001)
    box("MB_Power8", (-0.132, 0.386, 0.0748), (0.020, 0.012, 0.011), "PlasticLight", r, bevel=0.001)
    # rear I/O shroud with port hints
    box("MB_IOShroud", (x0 + 0.012, 0.362, 0.0708), (0.024, 0.068, 0.014), "PlasticDark", r, bevel=0.002)
    box("MB_IOAccent", (x0 + 0.012, 0.362, 0.0632), (0.018, 0.005, 0.0012), accent_mat, r)
    for i, (yy, mm) in enumerate(((0.352, "AccentBlue"), (0.344, "PlasticBlack"), (0.336, "AccentGreen"), (0.328, "PlasticBlack"))):
        box("MB_IOPort_%d" % i, (x0 + 0.009, yy, 0.0632), (0.008, 0.004, 0.0015), mm, r)
    # capacitors
    cap_pos = [(-0.128, 0.279), (-0.108, 0.270), (-0.086, 0.268), (-0.054, 0.268), (-0.032, 0.272)]
    for i, (px, py) in enumerate(cap_pos):
        cyl("MB_Cap_%d" % i, (px, py, 0.0765), 0.0042, 0.0085, "z", "MetalLight", r, verts=14)
        cyl("MB_CapBase_%d" % i, (px, py, 0.0798), 0.0046, 0.0022, "z", "PlasticDark", r, verts=14)
    # small SMD details (decor chips)
    for i, (px, py) in enumerate(((-0.155, 0.20), (-0.145, 0.19), (-0.140, 0.262), (0.015, 0.27), (0.022, 0.282))):
        box("MB_SMD_%d" % i, (px, py, 0.0796), (0.008, 0.006, 0.0016), "PlasticDark", r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# CPU
# ----------------------------------------------------------------------------
def build_cpu(name, accent_mat):
    clear_scene()
    r = new_root(name)
    box("CPU_Substrate", (S[0], S[1], 0.0752), (0.045, 0.045, 0.0022), "PCBGreen", r)
    box("CPU_IHS", (S[0], S[1], 0.0724), (0.037, 0.037, 0.004), "MetalLight", r, bevel=0.0025, bseg=2)
    box("CPU_IHSAccent", (S[0], S[1] + 0.0125, 0.0702), (0.015, 0.003, 0.0008), accent_mat, r)
    box("CPU_Notch", (S[0] - 0.0185, S[1] - 0.0185, 0.0738), (0.004, 0.004, 0.0012), "Gold", r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# COOLERS
# ----------------------------------------------------------------------------
def _cold_plate(r):
    box("Cooler_ColdPlate", (S[0], S[1], 0.0635), (0.055, 0.055, 0.014), "Steel", r, bevel=0.002)
    box("Cooler_MountBar", (S[0], S[1], 0.0702), (0.102, 0.010, 0.0025), "MetalDark", r)


def build_cooler_box(name):
    clear_scene()
    r = new_root(name)
    _cold_plate(r)
    cyl("Cooler_BaseDisk", (S[0], S[1], 0.0625), 0.036, 0.012, "z", "MetalDark", r, verts=28)
    cyl("Cooler_FinDisk", (S[0], S[1], 0.0435), 0.047, 0.022, "z", "FinSilver", r, verts=36)
    # radial fin grooves (dark thin vertical bars? use ring)
    cyl("Cooler_FanRing", (S[0], S[1], 0.0245), 0.048, 0.012, "z", "PlasticBlack", r, verts=32)
    make_spinner("Spinner_Cooler", (S[0], S[1], 0.022), "z", 0.043, 7, r)
    box("Cooler_ClipL", (S[0] - 0.043, S[1], 0.056), (0.006, 0.03, 0.004), "MetalDark", r)
    box("Cooler_ClipR", (S[0] + 0.043, S[1], 0.056), (0.006, 0.03, 0.004), "MetalDark", r)
    export_model(name, r)


def _fan_frame(r, x, y, z, mat="PlasticBlack"):
    # square frame around fan (120mm, thickness 25mm along X), 4 bars
    box("FanFrame_Top", (x, y + 0.055, z), (0.025, 0.010, 0.120), mat, r)
    box("FanFrame_Bot", (x, y - 0.055, z), (0.025, 0.010, 0.120), mat, r)
    box("FanFrame_Front", (x, y, z - 0.055), (0.025, 0.110, 0.010), mat, r)
    box("FanFrame_Back", (x, y, z + 0.055), (0.025, 0.110, 0.010), mat, r)


def build_cooler_tower(name, dual, fin_mat="FinSilver", cap_mat="MetalDark", accent="AccentTeal"):
    clear_scene()
    r = new_root(name)
    _cold_plate(r)
    if not dual:
        # heatpipes
        for i, (dx, dy) in enumerate(((-0.018, -0.014), (0.018, -0.014), (-0.018, 0.014), (0.018, 0.014))):
            cyl("Cooler_Pipe_%d" % i, (S[0] + dx, S[1] + dy, 0.022), 0.0035, 0.092, "z", "Copper", r, verts=12)
        for i in range(12):
            z = 0.047 - i * 0.0083
            box("Cooler_Fin_%d" % i, (S[0], S[1], z), (0.118, 0.120, 0.003), fin_mat, r)
        box("Cooler_TopCap", (S[0], S[1], -0.0505), (0.118, 0.120, 0.0055), cap_mat, r, bevel=0.002)
        box("Cooler_TopAccent", (S[0], S[1], -0.0540), (0.050, 0.012, 0.0012), accent, r)
        # fan on +X face of the tower
        fx, fy, fz = S[0] + 0.0655, S[1], 0.0
        _fan_frame(r, fx, fy, fz)
        cyl("Cooler_FanBack", (fx - 0.011, fy, fz), 0.052, 0.004, "x", "PlasticDark", r, verts=28)
        make_spinner("Spinner_Cooler", (fx + 0.004, fy, fz), "x", 0.052, 7, r)
    else:
        # two towers + two fans; heatpipes stay inside each tower footprint
        for ti, tx in enumerate((-0.119, -0.007)):
            for pi, (dx, dy) in enumerate(((-0.016, -0.020), (0.016, -0.020), (-0.016, 0.020), (0.016, 0.020))):
                cyl("Cooler_Pipe_T%d_%d" % (ti, pi), (tx + dx, S[1] + dy, 0.006), 0.0032, 0.098, "z", "Copper", r, verts=10)
        for ti, tx in enumerate((-0.119, -0.007)):
            for i in range(13):
                z = 0.047 - i * 0.0080
                box("Cooler_Fin_T%d_%d" % (ti, i), (tx, S[1], z), (0.058, 0.136, 0.003), fin_mat, r)
            box("Cooler_TopCap_T%d" % ti, (tx, S[1], -0.0545), (0.058, 0.136, 0.0055), cap_mat, r, bevel=0.002)
            box("Cooler_TopAccent_T%d" % ti, (tx, S[1], -0.0580), (0.028, 0.014, 0.0012), accent, r)
        # middle fan between towers
        fx1, fy, fz = S[0] + 0.007, S[1], -0.002
        _fan_frame(r, fx1, fy, fz)
        make_spinner("Spinner_Cooler", (fx1 + 0.004, fy, fz), "x", 0.052, 8, r)
        # outer fan on +X side of tower 2
        fx2 = -0.007 + 0.029 + 0.0125
        _fan_frame(r, fx2, fy, fz)
        make_spinner("Spinner_Cooler_B", (fx2 + 0.004, fy, fz), "x", 0.052, 8, r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# RAM
# ----------------------------------------------------------------------------
def build_ram(name, heat_mat, trim_mat, led_mat):
    clear_scene()
    r = new_root(name)
    for i, x in enumerate((0.0465, 0.0635)):
        box("RAM_PCB_%d" % i, (x, 0.328, 0.0685), (0.0022, 0.131, 0.030), "PCBGreen", r)
        box("RAM_Contacts_%d" % i, (x, 0.2635, 0.0685), (0.0026, 0.004, 0.0295), "Gold", r)
        box("RAM_Heat_%d" % i, (x, 0.332, 0.0685), (0.0074, 0.128, 0.033), heat_mat, r, bevel=0.0018)
        box("RAM_Trim_%d" % i, (x, 0.283, 0.0685), (0.0078, 0.016, 0.0335), trim_mat, r)
        box("RAM_TopCap_%d" % i, (x, 0.3995, 0.0685), (0.0078, 0.006, 0.034), trim_mat, r, bevel=0.0012)
        box("RAM_LED_%d" % i, (x, 0.3945, 0.0685), (0.0062, 0.0035, 0.035), led_mat, r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# GPU
# ----------------------------------------------------------------------------
def build_gpu(name, length, fan_count, shroud_mat, accent_mat, led_mat, back_mat):
    clear_scene()
    r = new_root(name)
    x0 = -0.158
    x1 = -0.165 + length - 0.004
    cxm = (x0 + x1) / 2.0
    span = x1 - x0
    # PCI bracket
    box("GPU_Bracket", (-0.167, 0.203, 0.017), (0.003, 0.094, 0.118), "Steel", r)
    for i in range(4):
        box("GPU_BracketVent_%d" % i, (-0.169, 0.185 + i * 0.012, -0.010), (0.0012, 0.005, 0.045), "PlasticBlack", r)
    box("GPU_BracketTab", (-0.167, 0.253, 0.070), (0.004, 0.012, 0.016), "Steel", r)
    # PCB (horizontal)
    box("GPU_PCB", (cxm, 0.2125, 0.020), (span, 0.0022, 0.100), "PCBBlack", r)
    box("GPU_Fingers", (-0.128, 0.2112, 0.024), (0.048, 0.0014, 0.022), "Gold", r)
    # shroud (below PCB)
    box("GPU_Shroud", (cxm, 0.1985, 0.0125), (span + 0.004, 0.024, 0.116), shroud_mat, r, bevel=0.004, bseg=2)
    # side face styling (faces the viewer, -Z)
    box("GPU_SideStripe", (cxm + span * 0.22, 0.1985, -0.0462), (span * 0.30, 0.006, 0.0016), accent_mat, r)
    box("GPU_SideLED", (cxm - span * 0.20, 0.1985, -0.0462), (span * 0.24, 0.008, 0.0016), led_mat, r)
    for i in range(3):
        box("GPU_SideVent_%d" % i, (x0 + 0.022 + i * 0.010, 0.1985, -0.0462), (0.004, 0.014, 0.0014), "PlasticBlack", r)
    # backplate (top)
    box("GPU_Backplate", (cxm, 0.2158, 0.020), (span - 0.008, 0.004, 0.098), back_mat, r, bevel=0.0015)
    box("GPU_BackAccent", (cxm, 0.2182, -0.018), (span - 0.05, 0.0014, 0.006), accent_mat, r)
    box("GPU_BackLED", (x1 - 0.045, 0.2182, -0.018), (0.052, 0.0014, 0.007), led_mat, r)
    # bottom fans
    r_fan = 0.044 if fan_count == 1 else (0.041 if fan_count == 2 else 0.037)
    for i in range(fan_count):
        if fan_count == 1:
            fx = cxm
        else:
            left = x0 + 0.048
            right = x1 - 0.048
            fx = left + (right - left) * i / (fan_count - 1)
        cyl("GPU_FanRing_%d" % i, (fx, 0.1872, 0.012), r_fan + 0.007, 0.004, "y", "PlasticBlack", r, verts=30)
        make_spinner("Spinner_GPU_%d" % i, (fx, 0.1845, 0.012), "y", r_fan, 9, r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# PSU
# ----------------------------------------------------------------------------
def build_psu(name, label_mat, accent_mat, fan_led=False):
    clear_scene()
    r = new_root(name)
    box("PSU_Body", (-0.1275, 0.051, 0.002), (0.145, 0.086, 0.150), "PlasticBlack", r, bevel=0.003)
    # fan on the face toward the viewer (-Z)
    cyl("PSU_FanRing", (-0.155, 0.058, -0.0738), 0.043, 0.004, "z", "PlasticDark", r, verts=30)
    if fan_led:
        cyl("PSU_FanRingLED", (-0.155, 0.058, -0.0742), 0.046, 0.0025, "z", accent_mat, r, verts=30)
    make_spinner("Spinner_Power", (-0.155, 0.058, -0.0770), "z", 0.038, 7, r)
    # label sticker
    box("PSU_Label", (-0.103, 0.033, -0.0736), (0.088, 0.042, 0.0016), label_mat, r)
    box("PSU_LabelAccent", (-0.117, 0.045, -0.0746), (0.050, 0.008, 0.0010), accent_mat, r)
    box("PSU_LabelLine1", (-0.090, 0.029, -0.0746), (0.055, 0.003, 0.0010), "LabelBlack", r)
    box("PSU_LabelLine2", (-0.096, 0.022, -0.0746), (0.042, 0.003, 0.0010), "LabelBlack", r)
    # modular ports on +X face
    for row in range(2):
        for col in range(3):
            box("PSU_Port_%d_%d" % (row, col), (-0.0545, 0.040 + row * 0.022, -0.045 + col * 0.036), (0.004, 0.014, 0.024), "PlasticDark", r, bevel=0.001)
    # accent stripe on body top edge
    box("PSU_SideAccent", (-0.1275, 0.0945, 0.0), (0.13, 0.0015, 0.012), accent_mat, r)
    export_model(name, r)


# ----------------------------------------------------------------------------
# STORAGE
# ----------------------------------------------------------------------------
def build_ssd(name, label_mat, accent_mat):
    clear_scene()
    r = new_root(name)
    box("SSD_PCB", (-0.095, 0.255, 0.0727), (0.080, 0.022, 0.0022), "PCBBlack", r)
    box("SSD_Connector", (-0.134, 0.255, 0.0727), (0.006, 0.016, 0.0022), "Gold", r)
    box("SSD_ChipA", (-0.112, 0.255, 0.0712), (0.017, 0.014, 0.0018), "PlasticDark", r, bevel=0.0008)
    box("SSD_ChipB", (-0.092, 0.255, 0.0712), (0.017, 0.014, 0.0018), "PlasticDark", r, bevel=0.0008)
    box("SSD_Controller", (-0.076, 0.255, 0.0712), (0.013, 0.013, 0.0018), "PlasticBlack", r)
    box("SSD_Label", (-0.062, 0.255, 0.0704), (0.030, 0.017, 0.0012), label_mat, r)
    box("SSD_LabelAccent", (-0.064, 0.259, 0.0698), (0.020, 0.0035, 0.0010), accent_mat, r)
    export_model(name, r)


def build_hdd(name, label_mat="LabelWhite", accent_mat="AccentBlue", line_mat="LabelBlack"):
    clear_scene()
    r = new_root(name)
    box("HDD_Base", (0.105, 0.015, 0.035), (0.147, 0.014, 0.102), "PlasticBlack", r, bevel=0.0015)
    box("HDD_Top", (0.105, 0.0255, 0.035), (0.147, 0.006, 0.102), "MetalLight", r, bevel=0.0015)
    box("HDD_Label", (0.110, 0.0290, 0.030), (0.092, 0.0012, 0.062), label_mat, r)
    box("HDD_LabelAccent", (0.110, 0.0298, 0.050), (0.080, 0.0010, 0.010), accent_mat, r)
    box("HDD_LabelLine", (0.112, 0.0298, 0.030), (0.060, 0.0010, 0.006), line_mat, r)
    box("HDD_LabelLine2", (0.118, 0.0298, 0.020), (0.046, 0.0010, 0.004), line_mat, r)
    for i, (px, pz) in enumerate(((0.04, -0.008), (0.17, -0.008), (0.04, 0.078), (0.17, 0.078))):
        cyl("HDD_Screw_%d" % i, (px, 0.0290, pz), 0.0035, 0.0016, "y", "Steel", r, verts=10)
    export_model(name, r)


# ----------------------------------------------------------------------------
# DESK PROPS (own origins)
# ----------------------------------------------------------------------------
def build_monitor():
    clear_scene()
    r = new_root("Monitor")
    box("Monitor_Base", (0, 0.006, 0.01), (0.25, 0.012, 0.17), "MetalDark", r, bevel=0.004, bseg=2)
    box("Monitor_BaseAccent", (0, 0.0125, -0.060), (0.20, 0.0012, 0.006), "AccentTeal", r)
    box("Monitor_Neck", (0, 0.13, 0.055), (0.055, 0.24, 0.022), "MetalDark", r, bevel=0.002)
    box("Monitor_Panel", (0, 0.39, 0.03), (0.62, 0.37, 0.028), "PlasticBlack", r, bevel=0.004, bseg=2)
    box("Monitor_BackBump", (0, 0.39, 0.056), (0.30, 0.24, 0.03), "PlasticDark", r, bevel=0.008, bseg=2)
    box("Monitor_Screen", (0, 0.396, 0.0152), (0.592, 0.335, 0.0016), "ScreenGlass", r)
    box("Monitor_ChinLED", (0, 0.211, 0.0156), (0.56, 0.003, 0.0012), "LED_Cyan", r)
    cyl("Monitor_PowerLED", (0.275, 0.211, 0.0154), 0.0032, 0.0015, "z", "LED_White", r, verts=12)
    export_model("Monitor", r)


def build_keyboard():
    clear_scene()
    r = new_root("Keyboard")
    box("Keyboard_Base", (0, 0.008, 0), (0.315, 0.016, 0.118), "MetalDark", r, bevel=0.0035, bseg=2)
    box("Keyboard_BaseAccent", (0, 0.0165, 0.0565), (0.305, 0.0012, 0.003), "AccentTeal", r)
    for row in range(5):
        z = 0.041 - row * 0.0205
        for col in range(14):
            if row == 4 and 4 <= col <= 9:
                continue  # space bar handled below
            x = -0.13325 + col * 0.0205
            mat = "PlasticDark"
            if row == 0 and col == 0:
                mat = "AccentTeal"
            box("Key_%d_%d" % (row, col), (x, 0.0185, z), (0.0172, 0.005, 0.0172), mat, r, bevel=0.0012)
    box("Key_Space", (-0.031, 0.0185, 0.041 - 4 * 0.0205), (0.117, 0.005, 0.0172), "PlasticBlack", r, bevel=0.0012)
    export_model("Keyboard", r)


def build_mouse():
    clear_scene()
    r = new_root("Mouse")
    box("Mouse_Body", (0, 0.020, 0), (0.062, 0.040, 0.105), "PlasticBlack", r, bevel=0.016, bseg=3)
    box("Mouse_Split", (0, 0.0406, 0.018), (0.002, 0.0012, 0.060), "PlasticDark", r)
    cyl("Mouse_Wheel", (0, 0.040, 0.022), 0.0075, 0.008, "x", "AccentTeal", r, verts=16, bevel=0.0015)
    box("Mouse_Accent", (0, 0.0405, -0.038), (0.016, 0.0012, 0.004), "AccentTeal", r)
    export_model("Mouse", r)


def build_deskmant():
    clear_scene()
    r = new_root("DeskMat")
    box("DeskMat_Base", (0, 0.001, 0), (0.90, 0.002, 0.40), "DeskMat", r, bevel=0.0008)
    box("DeskMat_Edge", (0, 0.0021, -0.188), (0.86, 0.0008, 0.004), "AccentTeal", r)
    export_model("DeskMat", r)


def build_desk_lamp():
    """Clean articulated desk lamp; base at origin, arm reaches towards +X (and slightly down onto the desk)."""
    clear_scene()
    r = new_root("DeskLamp")
    # base + pole
    cyl("Lamp_Base", (0, 0.011, 0), 0.088, 0.022, "y", "MetalDark", r, verts=36, bevel=0.004)
    cyl("Lamp_BaseTop", (0, 0.024, 0), 0.040, 0.006, "y", "MetalBlack", r, verts=24)
    A = (0.0, 0.38, 0.0)
    cyl_between("Lamp_Pole", (0, 0.022, 0), A, 0.0095, "MetalBlack", r, verts=16)
    # joint A
    cyl("Lamp_JointA", A, 0.019, 0.030, "z", "AccentTeal", r, verts=20, bevel=0.003)
    # upper arm to joint B
    B = (0.255, 0.505, 0.0)
    cyl_between("Lamp_Arm", A, B, 0.0085, "MetalBlack", r, verts=16)
    cyl("Lamp_JointB", B, 0.017, 0.028, "z", "AccentTeal", r, verts=20, bevel=0.003)
    # lamp head: cone shade pointing down towards the desk
    D = (0.325, 0.395, 0.0)   # opening centre
    dvec = Vector(u2b(*D)) - Vector(u2b(*B))
    mid = (Vector(u2b(*B)) + Vector(u2b(*D))) * 0.5
    bpy.ops.mesh.primitive_cone_add(vertices=36, radius1=0.026, radius2=0.082, depth=dvec.length, location=mid)
    shade = bpy.context.active_object
    shade.name = "Lamp_Shade"
    shade.rotation_mode = "QUATERNION"
    shade.rotation_quaternion = dvec.to_track_quat("Z", "Y")
    for p in shade.data.polygons:
        p.use_smooth = abs(p.normal.z) < 0.9
    shade.parent = r
    shade.data.materials.append(get_mat("MetalDark"))
    # glowing bulb just inside the shade opening
    E = (D[0] - 0.004, D[1] + 0.012, D[2])
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=0.030, location=u2b(*E))
    bulb = bpy.context.active_object
    bulb.name = "Lamp_Bulb"
    bulb.parent = r
    for p in bulb.data.polygons:
        p.use_smooth = True
    bulb.data.materials.append(get_mat("LampGlow"))
    # small neck at the shade top + accent ring aligned with the shade opening
    cyl_between("Lamp_Neck", B, (D[0] - 0.028, D[1] + 0.030, D[2]), 0.014, "MetalBlack", r, verts=16)
    nd = dvec.normalized()
    c0 = Vector(u2b(*D))
    bpy.ops.mesh.primitive_cylinder_add(vertices=36, radius=0.085, depth=0.006, location=c0 + nd * 0.002)
    ring = bpy.context.active_object
    ring.name = "Lamp_ShadeRing"
    ring.rotation_mode = "QUATERNION"
    ring.rotation_quaternion = nd.to_track_quat("Z", "Y")
    for p in ring.data.polygons:
        p.use_smooth = abs(p.normal.z) < 0.9
    ring.parent = r
    ring.data.materials.append(get_mat("MetalLight"))
    export_model("DeskLamp", r)


# ----------------------------------------------------------------------------
# BUILD ALL DISPATCH
# ----------------------------------------------------------------------------
def build_models(only=None):
    specs = {
        "Case_Office": lambda: build_case("Case_Office", "MetalBlack", "PlasticDark", "PlasticGray", "LED_White", "PlasticDark", "LED_White"),
        "Case_Nebula": lambda: build_case("Case_Nebula", "MetalWhite", "PlasticDark", "AccentPurple", "LED_Cyan", "LED_Purple", "LED_White"),
        "Case_Snow": lambda: build_case("Case_Snow", "MetalWhite", "PlasticLight", "AccentTeal", "LED_White", "LED_Cyan", "LED_White"),
        "Case_Titan": lambda: build_case("Case_Titan", "MetalDark", "PlasticBlack", "AccentOrange", "LED_Orange", "PlasticDark", "LED_Orange"),
        "Case_Slim": lambda: build_case("Case_Slim", "PlasticGray", "PlasticDark", "AccentGreen", "LED_Green", "PlasticBlack", "LED_White"),
        "MB_B550M": lambda: build_motherboard("MB_B550M", False, "PCBBlue", "MetalDark", "AccentRed", "AccentRed"),
        "MB_B550F": lambda: build_motherboard("MB_B550F", True, "PCBBlack", "FinDark", "AccentRed", "AccentRed"),
        "MB_B760M": lambda: build_motherboard("MB_B760M", False, "PCBBlack", "MetalLight", "AccentTeal", "AccentTeal"),
        "MB_B760D4": lambda: build_motherboard("MB_B760D4", False, "PCBBlack", "MetalDark", "AccentBlue", "AccentBlue"),
        "MB_B650PLUS": lambda: build_motherboard("MB_B650PLUS", True, "PCBBlack", "MetalDark", "AccentOrange", "AccentOrange"),
        "MB_X670E": lambda: build_motherboard("MB_X670E", True, "PCBBlack", "FinDark", "AccentTeal", "AccentTeal"),
        "CPU_5600": lambda: build_cpu("CPU_5600", "AccentOrange"),
        "CPU_5700X": lambda: build_cpu("CPU_5700X", "AccentRed"),
        "CPU_7500F": lambda: build_cpu("CPU_7500F", "AccentOrange"),
        "CPU_7600": lambda: build_cpu("CPU_7600", "AccentTeal"),
        "CPU_7800X3D": lambda: build_cpu("CPU_7800X3D", "AccentRed"),
        "CPU_7950X": lambda: build_cpu("CPU_7950X", "AccentPurple"),
        "CPU_14100F": lambda: build_cpu("CPU_14100F", "AccentBlue"),
        "CPU_14400F": lambda: build_cpu("CPU_14400F", "AccentBlue"),
        "CPU_14600KF": lambda: build_cpu("CPU_14600KF", "AccentTeal"),
        "CPU_14700K": lambda: build_cpu("CPU_14700K", "AccentPurple"),
        "Cooler_Box": lambda: build_cooler_box("Cooler_Box"),
        "Cooler_AK400": lambda: build_cooler_tower("Cooler_AK400", False, "FinSilver", "MetalDark", "AccentTeal"),
        "Cooler_SE214": lambda: build_cooler_tower("Cooler_SE214", False, "FinDark", "MetalBlack", "AccentRed"),
        "Cooler_AK620": lambda: build_cooler_tower("Cooler_AK620", True, "FinSilver", "MetalDark", "AccentTeal"),
        "Cooler_NHD15": lambda: build_cooler_tower("Cooler_NHD15", True, "FinDark", "MetalDark", "AccentOrange"),
        "RAM_DDR4_16": lambda: build_ram("RAM_DDR4_16", "AccentRed", "MetalBlack", "LED_Red"),
        "RAM_DDR4_32": lambda: build_ram("RAM_DDR4_32", "MetalDark", "AccentRed", "LED_Blue"),
        "RAM_DDR5_16": lambda: build_ram("RAM_DDR5_16", "MetalLight", "MetalDark", "LED_Cyan"),
        "RAM_DDR5_32": lambda: build_ram("RAM_DDR5_32", "MetalLight", "MetalDark", "LED_White"),
        "RAM_DDR5_64": lambda: build_ram("RAM_DDR5_64", "PlasticBlack", "MetalDark", "LED_Purple"),
        "GPU_1650": lambda: build_gpu("GPU_1650", 0.230, 1, "PlasticGray", "AccentBlue", "LED_Blue", "PlasticBlack"),
        "GPU_3050": lambda: build_gpu("GPU_3050", 0.205, 1, "PlasticDark", "AccentTeal", "LED_Cyan", "PlasticBlack"),
        "GPU_3060": lambda: build_gpu("GPU_3060", 0.242, 2, "PlasticBlack", "AccentGreen", "LED_Green", "MetalDark"),
        "GPU_4060": lambda: build_gpu("GPU_4060", 0.244, 2, "PlasticBlack", "MetalLight", "LED_White", "MetalDark"),
        "GPU_4070": lambda: build_gpu("GPU_4070", 0.244, 2, "MetalLight", "MetalDark", "LED_Green", "MetalBlack"),
        "GPU_4070S": lambda: build_gpu("GPU_4070S", 0.300, 3, "MetalDark", "AccentGreen", "LED_Green", "MetalBlack"),
        "GPU_4080S": lambda: build_gpu("GPU_4080S", 0.336, 3, "MetalLight", "MetalDark", "LED_Cyan", "MetalBlack"),
        "GPU_4090": lambda: build_gpu("GPU_4090", 0.336, 3, "PlasticBlack", "AccentPurple", "LED_Purple", "MetalBlack"),
        "GPU_7800XT": lambda: build_gpu("GPU_7800XT", 0.267, 3, "MetalDark", "AccentRed", "LED_Red", "MetalBlack"),
        "PSU_500": lambda: build_psu("PSU_500", "LabelWhite", "MetalDark", False),
        "PSU_650": lambda: build_psu("PSU_650", "LabelBronze", "AccentTeal", False),
        "PSU_750": lambda: build_psu("PSU_750", "LabelBronze", "AccentOrange", False),
        "PSU_1000": lambda: build_psu("PSU_1000", "LabelGold", "AccentOrange", True),
        "PSU_1200": lambda: build_psu("PSU_1200", "LabelBlack", "LabelGold", True),
        "SSD_500": lambda: build_ssd("SSD_500", "LabelWhite", "AccentBlue"),
        "SSD_1TB": lambda: build_ssd("SSD_1TB", "LabelBlack", "AccentRed"),
        "SSD_2TB": lambda: build_ssd("SSD_2TB", "LabelBlack", "AccentTeal"),
        "HDD_2TB": lambda: build_hdd("HDD_2TB", "LabelWhite", "AccentBlue", "LabelBlack"),
        "HDD_4TB": lambda: build_hdd("HDD_4TB", "PlasticBlack", "AccentBlue", "LabelWhite"),
        "Monitor": build_monitor,
        "Keyboard": build_keyboard,
        "Mouse": build_mouse,
        "DeskMat": build_deskmant,
        "DeskLamp": build_desk_lamp,
    }
    names = only if only else list(specs.keys())
    done = []
    for n in names:
        try:
            specs[n]()
            done.append(n)
        except Exception as e:
            import traceback
            traceback.print_exc()
            print("[BUILD][ERROR] %s: %s" % (n, e))
    print("[BUILD] completed %d/%d: %s" % (len(done), len(names), ", ".join(done)))
    return done
