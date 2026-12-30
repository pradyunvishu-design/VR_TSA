"""Render actual venue FBXs to paired RGB room and RGBA detail layers using Cycles."""
import argparse
import json

from interior import SCENES, WORK, bpy, environment, np, render, studio, world
from bpy_extras.object_utils import world_to_camera_view
from frames import SHOTS


def ground(scene, near, rear):
    """Pin the floor beneath the nearest layer and release it beyond its last contact."""
    view = scene.camera
    project = view.calc_matrix_camera(bpy.context.evaluated_depsgraph_get(),
        x=scene.render.resolution_x, y=scene.render.resolution_y) @ view.matrix_world.inverted()
    pixels = []
    for obj in near:
        mesh = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        if mesh.type != "MESH":
            continue
        data = mesh.data.vertices
        xyz = np.zeros((len(data), 3), dtype=np.float32)
        data.foreach_get("co", xyz.ravel())
        positions = np.column_stack((xyz, np.ones(len(data)))) @ np.array(mesh.matrix_world).T
        contacts = positions[positions[:, 2] < .065]
        clip = contacts @ np.array(project).T
        screen = clip[:, :2] / clip[:, 3:4]
        pixels.extend(.5 + .5 * screen[(np.abs(screen[:, 0]) < 1) & (clip[:, 3] > 0), 1])
    upper = round(max(max(pixels) + .012, .06), 6)
    distant = world_to_camera_view(scene, view, world((rear[0], 0, rear[2]))).y
    release = round(max(upper + .135, distant + .015), 6)
    assert 0 < upper < release < .72
    return [upper, release]


def make(name, *, width=1024, samples=40, plates=True, reference=True):
    scene = studio(width, samples)
    near, front, rear = SHOTS[name](environment(name))
    bpy.context.view_layer.update()
    inverse = scene.camera.matrix_world.inverted()
    metres = [round(-(inverse @ world(p)).z, 6) for p in (front, rear)]
    assert 0 < metres[0] < metres[1]
    fields = {
        "venue": name,
        "depth_anchors": [front, rear],
        "measured_depth": metres,
        "virtual_depth": [round(.043 * metres[0] / metres[1], 6), .043],
        "ground_anchors": ground(scene, near, rear),
        "front_meshes": sorted(o.name for o in near)
    }
    print(json.dumps(fields))
    if reference:
        suffix = " Reference.png" if plates else " Preview.png"
        render(scene, WORK / (name + suffix))
    if not plates:
        return
    # Separated objects still cast contact shadows and take part in indirect light.
    meshes = [o for o in scene.objects if o.type == "MESH" and not o.hide_render]
    for obj in meshes:
        obj.visible_camera = obj not in near
    render(scene, WORK / (name + " Room.png"))
    for obj in meshes:
        obj.visible_camera = obj in near
    render(scene, WORK / (name + " Detail.png"), alpha=True)
    (WORK / (name + ".json")).write_text(json.dumps(fields, indent=2) + "\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("venues", nargs="*", choices=SCENES)
    parser.add_argument("--samples", type=int, default=40)
    parser.add_argument("--width", type=int, default=1024)
    parser.add_argument("--preview", action="store_true", help="Render only a separate preview image")
    args = parser.parse_args()
    if args.width < 2 or args.width % 2 or args.samples < 1:
        parser.error("Use a positive sample count and an even width.")
    if args.width != 1024 and not args.preview:
        parser.error("Use --preview for widths other than 1024.")
    for name in args.venues or SCENES:
        make(name, width=args.width, samples=args.samples, plates=not args.preview)
