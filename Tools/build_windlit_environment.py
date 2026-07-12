import math
import os

import bpy
from mathutils import Vector


PROJECT_ROOT = "/Users/ts/Othre/yukaze-ranch-webgame"
OUTPUT_BLEND = "/Users/ts/Othre/blender_outputs/sega_lowpoly_ranch_2026-07-11/yukaze_lowpoly_ranch_windlit.blend"
OUTPUT_FBX = os.path.join(PROJECT_ROOT, "Assets/Art/YukazeWindlitExpansion.fbx")
COLLECTION_NAME = "WINDLIT_EXPANSION"


def material(name, color, metallic=0.0, roughness=0.8, emission=None):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color[:3], color[3] if len(color) > 3 else 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = mat.diffuse_color
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 2.8
    return mat


def link_object(obj, collection):
    for owner in list(obj.users_collection):
        owner.objects.unlink(obj)
    collection.objects.link(obj)
    return obj


def parent_keep_world(obj, parent):
    matrix = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_world = matrix


def cube(name, location, scale, mat, collection, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = (scale[0] * 0.5, scale[1] * 0.5, scale[2] * 0.5)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        modifier = obj.modifiers.new("Soft Edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 1
    obj.data.materials.append(mat)
    return link_object(obj, collection)


def cylinder(name, location, radius, depth, vertices, mat, collection):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    return link_object(obj, collection)


def irregular_terrace(name, center, radii, height, z, mat_top, mat_side, collection, mat_alt=None):
    count = len(radii)
    top_z = z + height
    verts = [(center[0], center[1], top_z), (center[0], center[1], z)]
    for index, radius in enumerate(radii):
        angle = (math.tau * index / count) + 0.13
        verts.append((center[0] + math.cos(angle) * radius, center[1] + math.sin(angle) * radius, top_z))
    for index, radius in enumerate(radii):
        angle = (math.tau * index / count) + 0.13
        verts.append((center[0] + math.cos(angle) * radius, center[1] + math.sin(angle) * radius, z))
    faces = []
    material_indices = []
    for index in range(count):
        next_index = (index + 1) % count
        faces.append((0, 2 + index, 2 + next_index))
        material_indices.append(0)
        bottom = 2 + count
        faces.append((2 + index, bottom + index, bottom + next_index, 2 + next_index))
        material_indices.append(1)
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(mat_top)
    mesh.materials.append(mat_side)
    if mat_alt:
        mesh.materials.append(mat_alt)
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    for polygon, index in zip(mesh.polygons, material_indices):
        polygon.material_index = index
    if mat_alt:
        for face_index, polygon in enumerate(mesh.polygons):
            if face_index % 2 == 0 and (face_index // 2) % 2 == 1:
                polygon.material_index = 2
    return obj


def ribbon_mesh(name, points, widths, z, mat, collection):
    vertices = []
    faces = []
    for index, point in enumerate(points):
        previous = Vector(points[max(0, index - 1)])
        following = Vector(points[min(len(points) - 1, index + 1)])
        tangent = (following - previous).normalized()
        normal = Vector((-tangent.y, tangent.x, 0.0))
        center = Vector((point[0], point[1], z))
        vertices.extend([tuple(center + normal * widths[index] * 0.5), tuple(center - normal * widths[index] * 0.5)])
        if index:
            base = index * 2
            faces.append((base - 2, base - 1, base + 1, base))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    return obj


def tree(index, location, trunk_mat, leaf_dark, leaf_light, collection):
    root = bpy.data.objects.new(f"WL_OrchardTree_{index:02d}", None)
    root.empty_display_type = "PLAIN_AXES"
    root.location = location
    collection.objects.link(root)
    trunk = cylinder(f"WL_OrchardTree_{index:02d}_Trunk", (location[0], location[1], location[2] + 1.1), 0.23, 2.2, 7, trunk_mat, collection)
    parent_keep_world(trunk, root)
    for crown_index, offset in enumerate(((-0.35, 0.0, 2.55), (0.35, 0.1, 2.62), (0.0, 0.38, 2.82))):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.95 if crown_index < 2 else 0.78, location=(location[0] + offset[0], location[1] + offset[1], location[2] + offset[2]))
        crown = bpy.context.object
        crown.name = f"WL_OrchardTree_{index:02d}_Crown_{crown_index}"
        crown.scale.z = 0.85
        crown.data.materials.append(leaf_light if crown_index == 2 else leaf_dark)
        link_object(crown, collection)
        parent_keep_world(crown, root)


def lantern(index, location, wood, metal, glow, collection):
    root = bpy.data.objects.new(f"GAME_Lantern_{index:02d}", None)
    root.location = location
    root.empty_display_type = "CUBE"
    collection.objects.link(root)
    post = cube(f"GAME_Lantern_{index:02d}_Post", (location[0], location[1], location[2] + 0.72), (0.16, 0.16, 1.44), wood, collection, 0.025)
    arm = cube(f"GAME_Lantern_{index:02d}_Arm", (location[0] + 0.24, location[1], location[2] + 1.34), (0.55, 0.12, 0.12), wood, collection, 0.02)
    frame = cube(f"GAME_Lantern_{index:02d}_Frame", (location[0] + 0.43, location[1], location[2] + 1.13), (0.30, 0.30, 0.44), metal, collection, 0.03)
    light = cube(f"GAME_Lantern_{index:02d}_Glow", (location[0] + 0.43, location[1], location[2] + 1.13), (0.20, 0.20, 0.30), glow, collection, 0.04)
    for obj in (post, arm, frame, light):
        parent_keep_world(obj, root)


def build_scene():
    old = bpy.data.collections.get(COLLECTION_NAME)
    if old:
        for obj in list(old.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old)
    collection = bpy.data.collections.new(COLLECTION_NAME)
    bpy.context.scene.collection.children.link(collection)

    grass_a = material("WL_Grass_Sun", (0.27, 0.48, 0.20, 1.0))
    grass_b = material("WL_Grass_Shade", (0.16, 0.34, 0.24, 1.0))
    cliff = material("WL_Cliff", (0.34, 0.32, 0.27, 1.0))
    water = material("WL_Creek", (0.08, 0.46, 0.70, 1.0), roughness=0.24)
    wood = material("WL_Wood", (0.28, 0.13, 0.06, 1.0))
    wood_light = material("WL_Wood_Light", (0.48, 0.28, 0.12, 1.0))
    stone = material("WL_Stone", (0.38, 0.43, 0.40, 1.0))
    stone_light = material("WL_Stone_Light", (0.58, 0.61, 0.52, 1.0))
    leaf_dark = material("WL_Leaf_Dark", (0.08, 0.28, 0.20, 1.0))
    leaf_light = material("WL_Leaf_Light", (0.25, 0.49, 0.22, 1.0))
    metal = material("WL_Lantern_Metal", (0.12, 0.11, 0.09, 1.0), metallic=0.35)
    glow = material("WL_Lantern_Glow", (1.0, 0.50, 0.12, 1.0), roughness=0.25, emission=(1.0, 0.28, 0.04))
    flower_blue = material("WL_Flower_Blue", (0.24, 0.56, 0.88, 1.0), roughness=0.7)
    flower_coral = material("WL_Flower_Coral", (0.92, 0.32, 0.32, 1.0), roughness=0.7)

    irregular_terrace("WL_Terrace_West", (-9.5, -1.5), (6.2, 6.8, 6.4, 5.5, 6.1, 5.7, 6.4, 6.0), 0.60, -0.30, grass_b, cliff, collection, grass_a)
    irregular_terrace("WL_Terrace_South", (0.0, -10.5), (7.0, 6.5, 6.8, 6.2, 7.2, 6.5, 6.9, 6.4), 0.60, -0.26, grass_a, cliff, collection, grass_b)
    irregular_terrace("WL_Terrace_East", (10.8, -1.5), (5.5, 5.9, 5.6, 5.1, 5.8, 5.3, 5.7, 5.4), 0.72, -0.28, grass_a, cliff, collection, grass_b)

    creek_points = [(-7.6, -11.5, 0), (-5.1, -8.5, 0), (-3.8, -5.2, 0), (-2.2, -2.4, 0), (-2.9, 0.8, 0), (-1.4, 4.4, 0), (0.0, 8.3, 0), (1.5, 11.5, 0)]
    ribbon_mesh("WL_Creek", creek_points, (2.0, 1.9, 1.7, 1.55, 1.65, 1.45, 1.35, 1.2), 0.38, water, collection)
    ribbon_mesh("WL_CreekBank_Left", [(p[0] - 0.95, p[1], 0) for p in creek_points], (0.42,) * len(creek_points), 0.40, stone, collection)
    ribbon_mesh("WL_CreekBank_Right", [(p[0] + 0.95, p[1], 0) for p in creek_points], (0.42,) * len(creek_points), 0.40, stone_light, collection)

    for index, point in enumerate(creek_points[1:-1], 1):
        side = -1 if index % 2 else 1
        cylinder(f"WL_CreekStone_{index:02d}", (point[0] + side * 0.38, point[1], 0.44), 0.28 + (index % 3) * 0.06, 0.12, 7, stone_light if index % 2 else stone, collection)
    for index in range(18):
        point = creek_points[1 + index % (len(creek_points) - 2)]
        side = -1 if index % 2 else 1
        offset = 1.20 + (index % 3) * 0.22
        x = point[0] + side * offset + math.sin(index * 1.7) * 0.36
        y = point[1] + math.cos(index * 1.3) * 0.65
        stem = cylinder(f"WL_FlowerStem_{index:02d}", (x, y, 0.55), 0.025, 0.34, 5, leaf_dark, collection)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.12, location=(x, y, 0.76))
        bloom = bpy.context.object
        bloom.name = f"WL_FlowerBloom_{index:02d}"
        bloom.data.materials.append(flower_blue if index % 3 else flower_coral)
        link_object(bloom, collection)

    bridge_center = (-2.55, -0.6, 0.42)
    for index in range(8):
        cube(f"WL_Bridge_Plank_{index:02d}", (bridge_center[0] + (index - 3.5) * 0.34, bridge_center[1], bridge_center[2]), (0.30, 2.25, 0.15), wood_light, collection, 0.025)
    for side in (-1.0, 1.0):
        for index in (-1, 1):
            cube(f"WL_Bridge_Post_{side}_{index}", (bridge_center[0] + index * 1.18, bridge_center[1] + side * 1.0, 0.95), (0.16, 0.16, 1.05), wood, collection, 0.02)
        rail = cube(f"WL_Bridge_Rail_{side}", (bridge_center[0], bridge_center[1] + side * 1.0, 1.13), (2.65, 0.13, 0.13), wood, collection, 0.02)
        rail.rotation_euler.y = math.radians(-4.0 * side)

    orchard_positions = [(7.6, -7.6, 0.12), (10.0, -7.1, 0.12), (12.3, -6.2, 0.12), (8.6, -4.8, 0.12), (11.1, -4.2, 0.12), (13.0, -2.6, 0.12)]
    for index, position in enumerate(orchard_positions, 1):
        tree(index, position, wood, leaf_dark, leaf_light, collection)

    shrine_x, shrine_y = -8.4, 7.2
    cube("WL_Shrine_Base", (shrine_x, shrine_y, 0.20), (3.0, 2.4, 0.36), stone, collection, 0.08)
    for x in (-0.95, 0.95):
        cube(f"WL_Shrine_Pillar_{x}", (shrine_x + x, shrine_y, 1.55), (0.34, 0.34, 2.7), wood, collection, 0.04)
    lintel = cube("WL_Shrine_Lintel", (shrine_x, shrine_y, 2.82), (2.65, 0.42, 0.38), wood_light, collection, 0.05)
    roof = cube("WL_Shrine_Roof", (shrine_x, shrine_y, 3.18), (3.45, 1.25, 0.22), wood, collection, 0.05)
    roof.rotation_euler.y = math.radians(4.0)
    for index, offset in enumerate(((-1.15, -0.72), (1.15, -0.72), (-1.15, 0.72), (1.15, 0.72))):
        cylinder(f"WL_Shrine_Stone_{index}", (shrine_x + offset[0], shrine_y + offset[1], 0.68), 0.32, 0.8, 7, stone_light, collection)

    lantern_positions = [(6.8, 0.0, 0.08), (4.3, -2.2, 0.08), (1.1, -4.0, 0.08), (-1.8, -4.8, 0.08), (-2.25, -0.9, 0.08), (-4.4, 3.4, 0.08)]
    for index, position in enumerate(lantern_positions, 1):
        lantern(index, position, wood, metal, glow, collection)

    gate_location = (-5.8, 5.2, 0.08)
    gate_root = bpy.data.objects.new("GAME_HerdGate", None)
    gate_root.location = gate_location
    collection.objects.link(gate_root)
    for x in (-1.25, 1.25):
        post = cube(f"GAME_HerdGate_Post_{x}", (gate_location[0] + x, gate_location[1], 1.02), (0.28, 0.28, 2.04), wood, collection, 0.04)
        parent_keep_world(post, gate_root)
    for z in (0.58, 1.25):
        rail = cube(f"GAME_HerdGate_Rail_{z}", (gate_location[0], gate_location[1], z), (2.5, 0.18, 0.18), wood_light, collection, 0.03)
        parent_keep_world(rail, gate_root)

    for index in range(34):
        angle = index * 2.39996
        radius = 5.5 + (index % 7) * 1.25
        x = math.cos(angle) * radius
        y = math.sin(angle) * radius
        if abs(x - 2.2) < 4.5 and abs(y - 1.5) < 4.0:
            continue
        cylinder(f"WL_MeadowTuft_{index:02d}", (x, y, 0.28), 0.07 + (index % 3) * 0.025, 0.48 + (index % 4) * 0.08, 5, leaf_light if index % 2 else leaf_dark, collection)

    bpy.context.view_layer.objects.active = None
    for obj in bpy.context.selected_objects:
        obj.select_set(False)
    for obj in collection.all_objects:
        obj.select_set(True)
    os.makedirs(os.path.dirname(OUTPUT_FBX), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=OUTPUT_FBX,
        use_selection=True,
        apply_unit_scale=True,
        bake_space_transform=False,
        add_leaf_bones=False,
        object_types={"MESH", "EMPTY"},
        path_mode="AUTO",
    )
    bpy.ops.wm.save_as_mainfile(filepath=OUTPUT_BLEND)
    print(f"Windlit expansion exported to {OUTPUT_FBX}")


build_scene()
