"""
render_sprites.py - render ANY object or collection to pixel-art-ready PNG frames.

Targets Blender 4.2 LTS or newer. Run headless so your .blend is never modified:

  blender -b scene.blend -P render_sprites.py -- --target Asteroid --size 64 \
          --mode turntable --frames 16 --out out/asteroid

What it does
  * picks the target (object, collection, or current selection)
  * measures its bounding sphere from the *evaluated* mesh (modifiers, geometry
    nodes, armatures and shape keys included) and frames it with an
    orthographic camera, with a fixed pixel margin
  * builds a small camera-locked light rig (key + rim + ambient), so lighting
    is the same in screen space on every frame
  * renders at the final pixel size with no anti-aliasing and a transparent
    background; pack_atlas.py then does palette / outline / atlas packing

Modes
  static     one frame (current timeline frame)
  turntable  --frames N, object spins 360 deg around --axis (asteroids, pickups)
  animation  timeline frames start..end every --step (characters, props)

--directions D renders D facings (4 or 8 for characters). The asset should face
-Y (Blender's "front"). Direction order: S, SE, E, NE, N, NW, W, SW.

Consistent scale across assets: use --ppu 32 (pixels per Blender unit) instead of
auto-fit, so a 2 m crate is always twice as big as a 1 m crate.

Negative values need '=':  --axis=-0.2,0,1
"""
import argparse
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

MESHABLE = {'MESH', 'CURVE', 'SURFACE', 'FONT', 'META'}
HIDEABLE = MESHABLE | {'LIGHT', 'CURVES', 'POINTCLOUD', 'VOLUME', 'GPENCIL', 'GREASEPENCIL'}
DIR_NAMES = {
    1: ["default"],
    4: ["S", "E", "N", "W"],
    8: ["S", "SE", "E", "NE", "N", "NW", "W", "SW"],
}


def get_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser(description=__doc__,
                                formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--target", default="", help="object or collection name (default: selection)")
    p.add_argument("--out", default="sprites_out")
    p.add_argument("--name", default="", help="file prefix (default: target name)")
    p.add_argument("--size", default="64", help="cell size in px: 64 or 96x64")
    p.add_argument("--margin", type=int, default=2, help="empty px around the object (auto-fit)")
    p.add_argument("--ppu", type=float, default=0.0, help="pixels per Blender unit (overrides auto-fit)")
    p.add_argument("--elevation", type=float, default=30.0, help="camera angle above horizon, deg")
    p.add_argument("--yaw", type=float, default=0.0, help="extra camera yaw, deg")
    p.add_argument("--directions", type=int, default=1)
    p.add_argument("--mode", choices=["static", "turntable", "animation"], default="static")
    p.add_argument("--frames", type=int, default=16, help="turntable frame count")
    p.add_argument("--axis", default="0,0,1", help="turntable axis x,y,z")
    p.add_argument("--start", type=int, default=None)
    p.add_argument("--end", type=int, default=None)
    p.add_argument("--step", type=int, default=1)
    p.add_argument("--fps", type=int, default=12)
    p.add_argument("--engine", choices=["eevee", "cycles"], default="eevee")
    p.add_argument("--ambient", type=float, default=0.35)
    p.add_argument("--key-az", type=float, default=305.0, help="0=front, 90=right, 270=left")
    p.add_argument("--key-el", type=float, default=50.0)
    p.add_argument("--key-energy", type=float, default=3.5)
    p.add_argument("--rim-az", type=float, default=150.0)
    p.add_argument("--rim-el", type=float, default=25.0)
    p.add_argument("--rim-energy", type=float, default=1.5)
    return p.parse_args(argv)


def parse_size(s):
    s = s.lower()
    if "x" in s:
        w, h = s.split("x")
        return int(w), int(h)
    return int(s), int(s)


def collect_targets(name):
    if name:
        if name in bpy.data.collections:
            objs = list(bpy.data.collections[name].all_objects)
        elif name in bpy.data.objects:
            root = bpy.data.objects[name]
            objs = [root] + list(root.children_recursive)
        else:
            sys.exit(f"[px] no object or collection named '{name}'")
    else:
        objs = list(bpy.context.selected_objects)
        if not objs and bpy.context.active_object:
            objs = [bpy.context.active_object]
        for o in list(objs):
            objs += [c for c in o.children_recursive if c not in objs]
    if not objs:
        sys.exit("[px] nothing to render: pass --target or select something")
    return objs


def world_points(objs, depsgraph):
    """All evaluated vertices of the target objects, in world space (N,3)."""
    chunks = []
    for ob in objs:
        if ob.type not in MESHABLE:
            continue
        ev = ob.evaluated_get(depsgraph)
        try:
            me = ev.to_mesh()
        except RuntimeError:
            continue
        n = len(me.vertices)
        if n:
            co = np.empty(n * 3, dtype=np.float32)
            me.vertices.foreach_get('co', co)
            co = co.reshape(n, 3)
            if n > 60000:
                co = co[:: n // 60000 + 1]
            M = np.array(ev.matrix_world)
            chunks.append(co @ M[:3, :3].T + M[:3, 3])
        ev.to_mesh_clear()
    return np.concatenate(chunks) if chunks else np.zeros((0, 3))


def setup_render(scene, engine, W, H):
    r = scene.render
    if engine == 'cycles':
        r.engine = 'CYCLES'
        scene.cycles.device = 'CPU'
        scene.cycles.samples = 32
        scene.cycles.use_denoising = False
        scene.cycles.filter_width = 0.01
    else:
        for eng in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):  # name differs between versions
            try:
                r.engine = eng
                break
            except TypeError:
                continue
        ee = scene.eevee
        for attr, val in (('taa_render_samples', 1), ('use_raytracing', False),
                          ('use_gtao', False), ('use_motion_blur', False),
                          ('use_bloom', False), ('use_ssr', False)):
            if hasattr(ee, attr):
                setattr(ee, attr, val)
    r.resolution_x, r.resolution_y, r.resolution_percentage = W, H, 100
    r.film_transparent = True
    r.filter_size = 0.0                      # no AA: hard pixel edges
    if hasattr(r, 'use_motion_blur'):
        r.use_motion_blur = False
    vs = scene.view_settings
    vs.view_transform = 'Standard'
    try:
        vs.look = 'None'
    except TypeError:
        pass
    vs.exposure, vs.gamma = 0.0, 1.0
    im = r.image_settings
    im.file_format, im.color_mode, im.color_depth = 'PNG', 'RGBA', '8'


def setup_world(scene, strength):
    w = scene.world or bpy.data.worlds.new("PX_WORLD")
    scene.world = w
    w.use_nodes = True
    nt = w.node_tree
    bg = next((n for n in nt.nodes if n.type == 'BACKGROUND'), None) or nt.nodes.new('ShaderNodeBackground')
    for l in list(bg.inputs['Color'].links):
        nt.links.remove(l)
    bg.inputs['Color'].default_value = (0.62, 0.68, 0.85, 1.0)   # cool ambient = blue-ish shadows
    bg.inputs['Strength'].default_value = strength
    out = next((n for n in nt.nodes if n.type == 'OUTPUT_WORLD'), None) or nt.nodes.new('ShaderNodeOutputWorld')
    if not bg.outputs['Background'].links:
        nt.links.new(bg.outputs['Background'], out.inputs['Surface'])


def light_from(az_deg, el_deg):
    az, el = math.radians(az_deg), math.radians(el_deg)
    return Vector((math.cos(el) * math.sin(az), -math.cos(el) * math.cos(az), math.sin(el)))


def main():
    a = get_args()
    scene = bpy.context.scene
    W, H = parse_size(a.size)
    objs = collect_targets(a.target)
    tset = set(objs)
    name = a.name or a.target or objs[0].name
    name = "".join(c if c.isalnum() or c in "-_" else "_" for c in name)
    out_dir = os.path.abspath(a.out)
    frames_dir = os.path.join(out_dir, "frames")
    os.makedirs(frames_dir, exist_ok=True)

    # ---- which frames --------------------------------------------------
    orig_frame = scene.frame_current
    if a.mode == 'turntable':
        frames = list(range(a.frames))
    elif a.mode == 'animation':
        s = scene.frame_start if a.start is None else a.start
        e = scene.frame_end if a.end is None else a.end
        frames = list(range(s, e + 1, max(1, a.step)))
    else:
        frames = [orig_frame]

    # ---- bounds (sampled over the animation so the scale never changes) --
    sample = frames if a.mode == 'animation' else [orig_frame]
    sample = sample[:: max(1, len(sample) // 12)]
    chunks = []
    for fr in sample:
        scene.frame_set(fr)
        chunks.append(world_points(objs, bpy.context.evaluated_depsgraph_get()))
    scene.frame_set(orig_frame)
    P = np.concatenate([c for c in chunks if len(c)]) if any(len(c) for c in chunks) else None
    if P is None:
        sys.exit("[px] target has no geometry")
    center = Vector(((P.min(0) + P.max(0)) / 2).tolist())
    R = max(float(np.linalg.norm(P - np.array(center), axis=1).max()), 1e-4)

    big = max(W, H)
    if a.ppu > 0:
        ortho = big / a.ppu
    else:
        ortho = 2 * R * big / max(1, big - 2 * a.margin)   # keeps `margin` px free all round
    ppu = big / ortho
    print(f"[px] center={tuple(round(c, 3) for c in center)} radius={R:.3f} ortho={ortho:.3f} ppu={ppu:.2f}")

    # ---- scene setup (everything we add is removed again at the end) -----
    created, hidden = [], []
    pivot, roots, saved = None, [], {}
    orig_cam = scene.camera
    try:
        for ob in scene.objects:
            if ob not in tset and ob.type in HIDEABLE and not ob.hide_render:
                ob.hide_render = True
                hidden.append(ob)

        setup_render(scene, a.engine, W, H)
        setup_world(scene, a.ambient)

        rig = bpy.data.objects.new("PX_RIG", None)
        scene.collection.objects.link(rig)
        rig.location = center
        created.append(rig)

        cam_data = bpy.data.cameras.new("PX_CAM")
        cam_data.type = 'ORTHO'
        cam_data.ortho_scale = ortho
        cam_data.clip_start, cam_data.clip_end = 0.01, R * 20
        cam = bpy.data.objects.new("PX_CAM", cam_data)
        scene.collection.objects.link(cam)
        cam.parent = rig
        el = math.radians(a.elevation)
        dist = R * 6
        cam.location = (0.0, -dist * math.cos(el), dist * math.sin(el))
        cam.rotation_euler = (math.pi / 2 - el, 0.0, 0.0)
        scene.camera = cam
        created.append(cam)

        def add_sun(nm, az, elv, energy, color):
            L = bpy.data.lights.new(nm, 'SUN')
            L.energy, L.color, L.angle = energy, color, math.radians(1.0)
            ob = bpy.data.objects.new(nm, L)
            scene.collection.objects.link(ob)
            ob.parent = rig
            ob.rotation_euler = (-light_from(az, elv)).to_track_quat('-Z', 'Y').to_euler()
            created.append(ob)

        add_sun("PX_KEY", a.key_az, a.key_el, a.key_energy, (1.0, 0.96, 0.88))
        if a.rim_energy > 0:
            add_sun("PX_RIM", a.rim_az, a.rim_el, a.rim_energy, (0.6, 0.75, 1.0))

        if a.mode == 'turntable':
            pivot = bpy.data.objects.new("PX_PIVOT", None)
            scene.collection.objects.link(pivot)
            pivot.location = center
            pivot.rotation_mode = 'AXIS_ANGLE'
            created.append(pivot)
            bpy.context.view_layer.update()
            roots = [o for o in objs if o.parent is None or o.parent not in tset]
            inv = pivot.matrix_world.inverted()
            for o in roots:
                saved[o] = o.matrix_world.copy()
                o.parent = pivot
                o.matrix_parent_inverse = inv
            axis = [float(x) for x in a.axis.split(",")]
            axis = Vector(axis).normalized()

        # ---- render loop ---------------------------------------------------
        D = max(1, a.directions)
        files = []
        total = D * len(frames)
        n = 0
        for d in range(D):
            # negative yaw: direction k = the *character* turned to heading k
            rig.rotation_euler = (0.0, 0.0, -math.radians(a.yaw + 360.0 * d / D))
            row = []
            for fi, fr in enumerate(frames):
                if a.mode == 'turntable':
                    pivot.rotation_axis_angle = (2 * math.pi * fi / len(frames), *axis)
                elif a.mode == 'animation':
                    scene.frame_set(fr)
                fname = f"{name}_d{d:02d}_f{fi:03d}.png"
                scene.render.filepath = os.path.join(frames_dir, fname)
                bpy.ops.render.render(write_still=True)
                row.append(fname)
                n += 1
                print(f"[px] {n}/{total} {fname}")
            files.append(row)

        meta = {
            "name": name, "size": [W, H], "directions": D, "frames": len(frames),
            "fps": a.fps, "loop": True, "mode": a.mode, "elevation": a.elevation,
            "pixels_per_unit": round(ppu, 4),
            "direction_names": DIR_NAMES.get(D, [f"d{i}" for i in range(D)]),
            "frames_dir": "frames", "files": files,
        }
        with open(os.path.join(out_dir, "meta.json"), "w") as f:
            json.dump(meta, f, indent=2)
        print(f"[px] done -> {out_dir}")
        print(f"[px] next: python pack_atlas.py \"{out_dir}\" --colors 16 --outline \"#12111a\"")

    finally:
        if pivot is not None:
            pivot.rotation_axis_angle = (0.0, 0.0, 0.0, 1.0)
            bpy.context.view_layer.update()
            for o in roots:
                o.parent = None
                o.matrix_world = saved[o]
        for ob in created:
            bpy.data.objects.remove(ob, do_unlink=True)
        for ob in hidden:
            ob.hide_render = False
        scene.camera = orig_cam


if __name__ == "__main__":
    main()
