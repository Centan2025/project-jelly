# -*- coding: utf-8 -*-
"""
Project Jelly — Waterpark Pro 3D Asset Builder (Blender 4.2 LTS)
Builds high-polish stylized 3D assets (Env_PalmIsland, Env_StylizedCloud, Prop_RainbowArchGate)
and exports directly to Assets/Jelly/Resources/Models/WaterparkPro_EnvKit.fbx + preview render.
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.dirname(ROOT)
FBX_OUT = os.path.join(PROJECT_ROOT, "Assets", "Jelly", "Resources", "Models", "WaterparkPro_EnvKit.fbx")
PREVIEW_OUT = os.path.join(ROOT, "renders", "waterpark_pro_envkit_preview.png")
os.makedirs(os.path.dirname(FBX_OUT), exist_ok=True)
os.makedirs(os.path.dirname(PREVIEW_OUT), exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0


def srgb_to_linear(hex_str):
    hex_str = hex_str.lstrip('#')
    r, g, b = (int(hex_str[i:i+2], 16) / 255.0 for i in (0, 2, 4))
    def conv(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (conv(r), conv(g), conv(b), 1.0)


def make_mat(name, hex_color, rough=0.45):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_linear(hex_color)
        bsdf.inputs["Roughness"].default_value = rough
    return mat


def shade_smooth(obj):
    if obj.type == 'MESH':
        for poly in obj.data.polygons:
            poly.use_smooth = True


def add_subsurf(obj, levels=2):
    mod = obj.modifiers.new("Subsurf", 'SUBSURF')
    mod.levels = levels
    mod.render_levels = levels
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.select_set(False)
    shade_smooth(obj)


def create_curved_palm_frond(name, length, width, droop, mat):
    """Builds a real curved, tapered, V-creased stylized palm leaf mesh."""
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()

    segs = 8
    rings = []
    for i in range(segs + 1):
        t = i / float(segs)
        y = t * length
        # Graceful arch up then droop down
        z = math.sin(t * math.pi * 0.85) * (length * 0.24) - (t ** 2.2) * droop
        # Leaf silhouette width profile (widest around t=0.35, tapered at stem & tip)
        w = width * math.sin(t * math.pi) * (1.15 - 0.35 * t)
        w = max(0.015, w)
        crease = 0.06 * math.sin(t * math.pi)

        v_l = bm.verts.new((-w, y, z - crease))
        v_c = bm.verts.new((0.0, y, z + crease * 0.8))
        v_r = bm.verts.new((+w, y, z - crease))
        rings.append((v_l, v_c, v_r))

    for i in range(segs):
        l0, c0, r0 = rings[i]
        l1, c1, r1 = rings[i + 1]
        bm.faces.new((l0, c0, c1, l1))
        bm.faces.new((c0, r0, r1, c1))

    # Solidify slightly so leaf has clean 3D thickness from below and above
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    sol = obj.modifiers.new("Solidify", 'SOLIDIFY')
    sol.thickness = 0.055
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=sol.name)
    obj.select_set(False)

    obj.data.materials.append(mat)
    shade_smooth(obj)
    return obj


def create_curved_trunk(name, height, base_r, top_r, bend_x, mat):
    """Builds a segmented curved palm trunk with subtle organic ridges."""
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()

    segs_z = 9
    segs_rad = 12
    rings = []
    for i in range(segs_z + 1):
        t = i / float(segs_z)
        z = t * height
        cx = (t ** 1.65) * bend_x
        # Subtle coconut-palm ring ridge
        ridge = 1.0 + 0.07 * math.sin(t * math.pi * 10.0)
        r = (base_r * (1.0 - t) + top_r * t) * ridge
        ring = []
        for j in range(segs_rad):
            a = (j / float(segs_rad)) * math.pi * 2.0
            ring.append(bm.verts.new((cx + math.cos(a) * r, math.sin(a) * r, z)))
        rings.append(ring)

    for i in range(segs_z):
        r0 = rings[i]
        r1 = rings[i + 1]
        for j in range(segs_rad):
            nj = (j + 1) % segs_rad
            bm.faces.new((r0[j], r0[nj], r1[nj], r1[j]))

    # Cap top and bottom
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj.data.materials.append(mat)
    shade_smooth(obj)
    return obj, Vector((bend_x, 0.0, height))


def build_palm_island(loc):
    root = bpy.data.objects.new("Env_PalmIsland", None)
    root.location = loc
    bpy.context.collection.objects.link(root)

    mat_sand = make_mat("IslandSand", "#F4D39C", rough=0.65)
    mat_grass = make_mat("IslandGrass", "#56CC62", rough=0.55)
    mat_rock = make_mat("IslandRock", "#9CA6C4", rough=0.72)
    mat_trunk = make_mat("PalmTrunk", "#B0723C", rough=0.68)
    mat_leaf = make_mat("PalmLeaf", "#3EB84E", rough=0.42)
    mat_coco = make_mat("PalmCoconut", "#7A4824", rough=0.55)

    # 1. Soft domed sand island mound
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=16, radius=3.2, location=(0, 0, -0.35))
    sand = bpy.context.object
    sand.name = "Island_SandMound"
    sand.scale = (1.0, 0.92, 0.34)
    bpy.ops.object.transform_apply(scale=True)
    sand.data.materials.append(mat_sand)
    shade_smooth(sand)
    sand.parent = root

    # 2. Lush rounded grass cap
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=2.25, location=(0.05, 0.0, 0.32))
    grass = bpy.context.object
    grass.name = "Island_GrassCap"
    grass.scale = (1.0, 0.90, 0.28)
    bpy.ops.object.transform_apply(scale=True)
    grass.data.materials.append(mat_grass)
    shade_smooth(grass)
    grass.parent = root

    # 3. Stylized pastel shore rocks
    rock_specs = [
        ((-2.2, -1.1, 0.08), (0.85, 0.65, 0.45), 0.4),
        ((+2.1, -1.3, 0.05), (0.72, 0.55, 0.38), -0.6),
        ((-1.4, +1.8, 0.06), (0.68, 0.58, 0.35), 1.1),
    ]
    for idx, (rloc, rscale, rrot) in enumerate(rock_specs):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.0, location=rloc)
        rk = bpy.context.object
        rk.name = f"Island_Rock_{idx}"
        rk.scale = rscale
        rk.rotation_euler = (0, 0, rrot)
        bpy.ops.object.transform_apply(scale=True)
        rk.data.materials.append(mat_rock)
        shade_smooth(rk)
        rk.parent = root

    # 4. Two curved palm trees (tall + short) with real arched fronds and coconuts
    tree_specs = [
        ("PalmMain", Vector((-0.55, 0.15, 0.68)), 3.6, 0.24, 0.11, -0.85, 1.0, 0.2),
        ("PalmSub",  Vector((+0.85, -0.25, 0.62)), 2.7, 0.20, 0.09, +0.72, 0.78, 2.1),
    ]
    for tname, tpos, th, r0, r1, bend, fscale, yaw in tree_specs:
        trunk, local_crown = create_curved_trunk(f"{tname}_Trunk", th, r0, r1, bend, mat_trunk)
        trunk.location = tpos
        trunk.rotation_euler = (0, 0, yaw)
        trunk.parent = root

        # Compute exact world/island-space crown top so fronds & coconuts parent directly to root (immune to FBX child-axis bake shift!)
        rot_mat = Matrix.Rotation(yaw, 3, 'Z')
        crown_world = tpos + (rot_mat @ local_crown)

        for c_idx in range(3):
            ca = c_idx * (math.pi * 2.0 / 3.0)
            bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.14 * fscale)
            coco = bpy.context.object
            coco.name = f"{tname}_Coco_{c_idx}"
            coco.location = crown_world + Vector((math.cos(ca) * 0.16 * fscale, math.sin(ca) * 0.16 * fscale, -0.10 * fscale))
            coco.data.materials.append(mat_coco)
            shade_smooth(coco)
            coco.parent = root

        for f_idx in range(6):
            fa = f_idx * (math.pi * 2.0 / 6.0) + (0.25 if f_idx % 2 == 0 else 0.0)
            frond = create_curved_palm_frond(
                f"{tname}_Frond_{f_idx}",
                length=2.15 * fscale,
                width=0.52 * fscale,
                droop=0.88 * fscale,
                mat=mat_leaf,
            )
            frond.location = crown_world + Vector((0, 0, 0.04))
            frond.rotation_euler = (math.radians(-6 if f_idx % 2 == 0 else -14), 0.0, fa)
            frond.parent = root

    return root


def build_stylized_cloud(loc):
    """Builds a single clean flat-bottom puffy stylized cartoon cloud."""
    root = bpy.data.objects.new("Env_StylizedCloud", None)
    root.location = loc
    bpy.context.collection.objects.link(root)

    mat_cloud = make_mat("CloudWhite", "#FFFFFF", rough=0.82)
    puffs = [
        ((0.0, 0.0, 0.55), (1.45, 1.05, 1.05)),
        ((-1.25, 0.05, 0.35), (1.05, 0.85, 0.78)),
        ((+1.30, -0.05, 0.38), (1.10, 0.88, 0.82)),
        ((-0.55, 0.15, 0.85), (0.95, 0.82, 0.85)),
        ((+0.60, -0.10, 0.80), (0.90, 0.80, 0.80)),
        ((-2.05, 0.0, 0.18), (0.68, 0.62, 0.52)),
        ((+2.10, 0.0, 0.20), (0.72, 0.64, 0.54)),
    ]
    for idx, (ploc, pscale) in enumerate(puffs):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=14, radius=1.0, location=ploc)
        ob = bpy.context.object
        ob.name = f"CloudPuff_{idx}"
        ob.scale = pscale
        bpy.ops.object.transform_apply(scale=True)
        # Flatten bottom slightly below z=0 for crisp Nintendo/Supercell cloud silhouette
        for v in ob.data.vertices:
            if v.co.z < 0.0:
                v.co.z *= 0.22
        ob.data.materials.append(mat_cloud)
        shade_smooth(ob)
        ob.parent = root
    return root


def build_rainbow_arch(loc):
    """Builds Concept A's sleek double-ring coral & sunny-gold waterpark arch gate."""
    root = bpy.data.objects.new("Prop_RainbowArchGate", None)
    root.location = loc
    bpy.context.collection.objects.link(root)

    mat_coral = make_mat("ArchOuterCoral", "#FA6E6A", rough=0.32)
    mat_gold = make_mat("ArchInnerGold", "#FFC828", rough=0.28)

    # Outer Coral Ring
    bpy.ops.mesh.primitive_torus_add(
        major_segments=56, minor_segments=24,
        major_radius=1.52, minor_radius=0.26,
        location=(0, 0, 1.12), rotation=(math.pi / 2.0, 0, 0)
    )
    outer = bpy.context.object
    outer.name = "Arch_OuterCoral"
    outer.data.materials.append(mat_coral)
    shade_smooth(outer)
    outer.parent = root

    # Inner Sunny Gold Ring
    bpy.ops.mesh.primitive_torus_add(
        major_segments=56, minor_segments=22,
        major_radius=1.18, minor_radius=0.22,
        location=(0, 0, 1.12), rotation=(math.pi / 2.0, 0, 0)
    )
    inner = bpy.context.object
    inner.name = "Arch_InnerGold"
    inner.data.materials.append(mat_gold)
    shade_smooth(inner)
    inner.parent = root

    return root


# Build all 3 assets cleanly spaced
island = build_palm_island((0.0, 0.0, 0.0))
cloud = build_stylized_cloud((0.0, 0.0, 5.2))
arch = build_rainbow_arch((6.5, 0.0, 0.0))

# Export FBX (without camera/lights) to Unity Resources/Models
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=FBX_OUT,
    use_selection=True,
    apply_scale_options='FBX_SCALE_ALL',
    object_types={'EMPTY', 'MESH'},
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    bake_space_transform=True,
)
print(f"[WaterparkPro] Exported FBX -> {FBX_OUT}")

# Quick studio preview render for visual verification
world = bpy.data.worlds.new("PreviewWorld")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = srgb_to_linear("#88D4FF")
world.node_tree.nodes["Background"].inputs[1].default_value = 0.85

bpy.ops.object.light_add(type='SUN', location=(6, -8, 10))
sun = bpy.context.object
sun.data.energy = 3.2
sun.rotation_euler = (math.radians(52), math.radians(15), math.radians(-35))

bpy.ops.object.camera_add(location=(3.2, -13.5, 4.8))
cam = bpy.context.object
direction = Vector((2.6, 0.0, 2.2)) - cam.location
cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
scene.camera = cam

scene.render.engine = 'BLENDER_EEVEE_NEXT'
scene.render.resolution_x = 960
scene.render.resolution_y = 540
scene.render.filepath = PREVIEW_OUT
bpy.ops.render.render(write_still=True)
print(f"[WaterparkPro] Rendered preview -> {PREVIEW_OUT}")
