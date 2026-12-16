#!/usr/bin/env python3
"""
pack_atlas.py - turn render_sprites.py output into a pixel-art sprite atlas.

Needs:  pip install pillow numpy      (runs outside Blender)

  python pack_atlas.py out/asteroid --colors 16 --outline "#12111a"
  python pack_atlas.py out/asteroid --palette palettes/endesga32.hex --outline "#0b0b14"

Steps
  1. hard alpha: every pixel is fully opaque or fully transparent
  2. palette: one shared palette for ALL frames (so colours never flicker between
     frames). Either --palette FILE (.hex = one RRGGBB per line, or a PNG whose
     pixels are the palette) or --colors N (median-cut from your renders)
  3. optional 1px outline around the silhouette
  4. pack into a grid: columns = frames, rows = directions
  5. write  <name>_atlas.png, <name>_atlas.json (for Godot), <name>_preview.gif

Palette mapping uses nearest colour with no dithering, which also turns the
smooth Blender shading into clean pixel-art colour bands.
"""
import argparse
import json
import os
import sys

import numpy as np
from PIL import Image


def hex_rgb(s):
    s = s.strip().lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def rgb_hex(c):
    return "#%02x%02x%02x" % tuple(int(x) for x in c)


def load_palette(path):
    if path.lower().endswith((".hex", ".txt")):
        with open(path) as f:
            return [hex_rgb(l) for l in f if l.strip() and not l.startswith(";")]
    arr = np.array(Image.open(path).convert("RGB")).reshape(-1, 3)
    return [tuple(c) for c in np.unique(arr, axis=0)]


def auto_palette(pixels, n):
    uniq = np.unique(pixels, axis=0)
    if len(uniq) <= n:
        return [tuple(c) for c in uniq]
    strip = Image.fromarray(pixels.reshape(1, -1, 3).astype(np.uint8))
    q = strip.quantize(colors=n, method=Image.Quantize.MEDIANCUT)
    pal = q.getpalette()
    used = sorted(set(np.array(q).ravel().tolist()))
    return [tuple(pal[3 * i:3 * i + 3]) for i in used]


def map_to_palette(rgb, colors):
    flat = [c for col in colors for c in col]
    flat += flat[-3:] * (256 - len(colors))           # pad with a real colour, not black
    pal = Image.new("P", (1, 1))
    pal.putpalette(flat)
    q = Image.fromarray(rgb).quantize(palette=pal, dither=Image.Dither.NONE)
    return np.array(q.convert("RGB"))


def dilate4(mask):
    m = np.pad(mask, 1)
    return m[1:-1, 1:-1] | m[:-2, 1:-1] | m[2:, 1:-1] | m[1:-1, :-2] | m[1:-1, 2:]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("folder", help="folder containing meta.json + frames/")
    ap.add_argument("--out", default="", help="output folder (default: same folder)")
    ap.add_argument("--palette", default="")
    ap.add_argument("--colors", type=int, default=16, help="auto palette size; 0 = keep full colour")
    ap.add_argument("--outline", default="", help='outline colour, e.g. "#12111a"')
    ap.add_argument("--alpha-threshold", type=int, default=128)
    ap.add_argument("--spacing", type=int, default=0, help="px between cells")
    ap.add_argument("--preview-scale", type=int, default=4)
    a = ap.parse_args()

    meta = json.load(open(os.path.join(a.folder, "meta.json")))
    out_dir = a.out or a.folder
    os.makedirs(out_dir, exist_ok=True)
    name, (cw, ch) = meta["name"], meta["size"]
    D, F = meta["directions"], meta["frames"]

    # 1. load + hard alpha
    imgs = []
    for row in meta["files"]:
        imgs.append([np.array(Image.open(os.path.join(a.folder, meta["frames_dir"], f)).convert("RGBA"))
                     for f in row])
    solid = [[im[..., 3] >= a.alpha_threshold for im in row] for row in imgs]

    # 2. one shared palette
    opaque = np.concatenate([im[..., :3][m] for ro, rm in zip(imgs, solid) for im, m in zip(ro, rm)])
    if a.palette:
        colors = load_palette(a.palette)
    elif a.colors > 0:
        colors = auto_palette(opaque, a.colors)
    else:
        colors = None
    print(f"[pack] {D} direction(s) x {F} frame(s), cell {cw}x{ch}, "
          f"palette: {len(colors) if colors else 'full colour'}")

    outline = hex_rgb(a.outline) if a.outline else None
    s = a.spacing
    atlas = Image.new("RGBA", (F * cw + (F - 1) * s, D * ch + (D - 1) * s), (0, 0, 0, 0))
    final_rows = []
    for d in range(D):
        row = []
        for f in range(F):
            rgb = imgs[d][f][..., :3].copy()
            m = solid[d][f]
            if colors:
                rgb = map_to_palette(rgb, colors)
            out = np.zeros((ch, cw, 4), dtype=np.uint8)
            out[..., :3][m] = rgb[m]
            out[..., 3][m] = 255
            # 3. outline
            if outline:
                ring = dilate4(m) & ~m
                out[..., :3][ring] = outline
                out[..., 3][ring] = 255
            im = Image.fromarray(out)
            atlas.paste(im, (f * (cw + s), d * (ch + s)))
            row.append(im)
        final_rows.append(row)

    # 5. write
    atlas_name = f"{name}_atlas.png"
    atlas.save(os.path.join(out_dir, atlas_name))
    arr = np.array(atlas)
    used = np.unique(arr[..., :3][arr[..., 3] > 0], axis=0)
    info = {
        "name": name, "atlas": atlas_name, "cell": [cw, ch], "spacing": s,
        "directions": D, "frames": F, "fps": meta["fps"], "loop": meta["loop"],
        "mode": meta["mode"], "direction_names": meta["direction_names"],
        "pixels_per_unit": meta["pixels_per_unit"],
        "palette": [rgb_hex(c) for c in used],
    }
    with open(os.path.join(out_dir, f"{name}_atlas.json"), "w") as fh:
        json.dump(info, fh, indent=2)

    # preview gif of direction 0, upscaled with nearest-neighbour
    k = a.preview_scale
    bg = (40, 40, 52, 255)
    gif = []
    for im in final_rows[0]:
        plate = Image.new("RGBA", im.size, bg)
        plate.alpha_composite(im)
        gif.append(plate.convert("RGB").resize((cw * k, ch * k), Image.NEAREST))
    gif[0].save(os.path.join(out_dir, f"{name}_preview.gif"), save_all=True, append_images=gif[1:],
                duration=int(1000 / max(1, meta["fps"])), loop=0)
    print(f"[pack] wrote {atlas_name} ({atlas.width}x{atlas.height}), {name}_atlas.json, {name}_preview.gif")


if __name__ == "__main__":
    sys.exit(main())