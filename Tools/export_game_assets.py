from __future__ import annotations

import json
import os
from pathlib import Path

import bpy
from mathutils import Vector


PROJECT_ROOT = Path(
    os.environ.get("YUKAZE_PROJECT_ROOT", "/Users/ts/Othre/yukaze-ranch-webgame")
)
OUTPUT_DIR = PROJECT_ROOT / "Assets" / "Art"


def descendants(root: bpy.types.Object | None) -> set[bpy.types.Object]:
    if root is None:
        return set()
    result = {root}
    pending = list(root.children)
    while pending:
        obj = pending.pop()
        if obj in result:
            continue
        result.add(obj)
        pending.extend(obj.children)
    return result


def select_only(objects: set[bpy.types.Object] | list[bpy.types.Object]) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.hide_set(False)
        obj.hide_viewport = False
        obj.hide_render = False
        obj.select_set(True)
    if objects:
        bpy.context.view_layer.objects.active = next(iter(objects))


def clear_animation(objects: set[bpy.types.Object] | list[bpy.types.Object]) -> None:
    for obj in objects:
        obj.animation_data_clear()


def export_selected(path: Path) -> None:
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        check_existing=False,
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_triangles=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
        embed_textures=False,
    )


def world_bounds(objects: list[bpy.types.Object]) -> dict[str, list[float]]:
    points = [obj.matrix_world @ Vector(corner) for obj in objects for corner in obj.bound_box]
    return {
        "min": [round(min(point[i] for point in points), 4) for i in range(3)],
        "max": [round(max(point[i] for point in points), 4) for i in range(3)],
    }


def export_assets() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.frame_set(1)
    bpy.context.view_layer.update()

    human_root = bpy.data.objects.get("ANIMAL_FarmResident_01_Root")
    door_root = bpy.data.objects.get("ANIM_BarnDoor_Left")
    human_objects = descendants(human_root)
    door_objects = descendants(door_root)

    if human_root is None or door_root is None:
        raise RuntimeError("Expected resident and barn door roots were not found in the ranch scene.")

    clear_animation(human_objects)
    human_root.location = (0.0, 0.0, 0.0)
    human_root.rotation_euler = (0.0, 0.0, 0.0)
    human_root.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()
    select_only(human_objects)
    export_selected(OUTPUT_DIR / "YukazeResident.fbx")

    clear_animation(door_objects)
    select_only(door_objects)
    export_selected(OUTPUT_DIR / "YukazeBarnDoor.fbx")

    excluded = human_objects | door_objects
    environment_meshes = [
        obj
        for obj in scene.objects
        if obj.type == "MESH" and obj not in excluded
    ]
    clear_animation(environment_meshes)

    # Bake transforms before joining so the complete ranch becomes one efficient
    # mesh with material submeshes instead of hundreds of WebGL draw objects.
    for obj in environment_meshes:
        select_only({obj})
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    select_only(set(environment_meshes))
    bpy.context.view_layer.objects.active = environment_meshes[0]
    bpy.ops.object.join()
    environment = bpy.context.view_layer.objects.active
    environment.name = "YukazeRanchEnvironment"
    environment.data.name = "YukazeRanchEnvironmentMesh"
    export_selected(OUTPUT_DIR / "YukazeRanchEnvironment.fbx")

    mesh = environment.data
    manifest = {
        "source": bpy.data.filepath,
        "environment": {
            "source_mesh_objects": len(environment_meshes),
            "vertices": len(mesh.vertices),
            "polygons": len(mesh.polygons),
            "materials": len(environment.material_slots),
            "bounds_blender": world_bounds([environment]),
        },
        "resident": {
            "objects": len(human_objects),
            "root": human_root.name,
        },
        "barn_door": {
            "objects": len(door_objects),
            "root": door_root.name,
        },
    }
    (OUTPUT_DIR / "ranch_asset_manifest.json").write_text(
        json.dumps(manifest, indent=2, ensure_ascii=True) + "\n",
        encoding="utf-8",
    )
    print("YUKAZE_EXPORT=" + json.dumps(manifest, ensure_ascii=True))


export_assets()
