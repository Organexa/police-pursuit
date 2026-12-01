"""Cut a game-ready figure (tools/game_mesh.py output: Y up, front +Z, feet at y=0) into parts code can move.

    C:\\ComfyUI\\venv\\Scripts\\python.exe tools/rig_parts.py art/generated/<name>-game/<name>.obj --out unity/Assets/Resources/Characters/officer

Parts: body (torso and head), armPosX, armNegX, legPosX, legNegX (named by the side of X they hang on). Each part is
an OBJ whose origin is its joint (shoulder or hip), all sharing one texture; rig.json lists the joints in the same
OBJ coordinates. The arms are found from the gap between arm and torso at chest height, so generate the figure with
its arms clear of the body. Prints a check and writes parts-preview.png (each part in its own colour) beside the mesh.
"""
import argparse
import json
import shutil
from pathlib import Path

import numpy as np
import trimesh
from PIL import Image, ImageDraw

PARTS = ["body", "armPosX", "armNegX", "legPosX", "legNegX"]
HIP, SHOULDER, ARM_LOW, ARM_HIGH = 0.47, 0.81, 0.36, 0.86  # shares of the figure's height


def shoulder_angle(v, h):
    """Degrees between the X axis and the figure's widest direction across the chest (its shoulder line)."""
    b = v[(v[:, 1] > 0.45 * h) & (v[:, 1] < 0.80 * h)][:, [0, 2]]
    w, vec = np.linalg.eigh(np.cov((b - b.mean(axis=0)).T))
    main = vec[:, w.argmax()]
    a = np.degrees(np.arctan2(main[1], main[0]))
    return (a + 90) % 180 - 90  # the same line either way round: -90..90


def square_up(mesh):
    """Turn the figure about its vertical axis so its shoulders lie along X (image models are often a little turned)."""
    h = mesh.vertices[:, 1].max()
    a = shoulder_angle(mesh.vertices, h)
    mesh.apply_transform(trimesh.transformations.rotation_matrix(np.radians(a), [0, 1, 0]))
    return a, shoulder_angle(mesh.vertices, h)


def arm_gap(v, h):
    """|x| of the thinnest slice between torso and arms at chest height."""
    band = v[(v[:, 1] > 0.55 * h) & (v[:, 1] < 0.75 * h)]
    ax = np.abs(band[:, 0])
    bins = np.linspace(0.12, 0.22, 11)  # between a torso's side and an arm's outer edge
    counts, _ = np.histogram(ax, bins)
    i = int(np.argmin(counts))
    return (bins[i] + bins[i + 1]) / 2, int(counts[i])


def split(mesh):
    v, f = mesh.vertices, mesh.faces
    h = v[:, 1].max()
    gap, at_gap = arm_gap(v, h)
    c = v[f].mean(axis=1)
    part = np.zeros(len(f), dtype=int)  # body
    arm = (c[:, 1] > ARM_LOW * h) & (c[:, 1] < ARM_HIGH * h) & (np.abs(c[:, 0]) > gap)
    part[arm & (c[:, 0] > 0)] = 1
    part[arm & (c[:, 0] <= 0)] = 2
    leg = ~arm & (c[:, 1] < HIP * h)
    part[leg & (c[:, 0] > 0)] = 3
    part[leg & (c[:, 0] <= 0)] = 4
    return h, gap, at_gap, part


def joints(mesh, h, part):
    v, f = mesh.vertices, mesh.faces
    out = {}
    for i, name in enumerate(PARTS[1:], start=1):
        pv = v[np.unique(f[part == i])]
        if len(pv) == 0:
            raise SystemExit(f"no {name} found: is the figure standing with its arms clear of the body?")
        if name.startswith("arm"):
            top = pv[pv[:, 1] > pv[:, 1].max() - 0.08 * h]  # the top of the arm: the shoulder
            out[name] = [float(top[:, 0].mean()), float(SHOULDER * h), float(top[:, 2].mean())]
        else:
            top = pv[pv[:, 1] > HIP * h - 0.06 * h]
            out[name] = [float(top[:, 0].mean()), float(HIP * h), float(top[:, 2].mean())]
    out["body"] = [0.0, 0.0, 0.0]
    return out


def write_obj(path, mesh, faces, pivot, mtl, material):
    sub = mesh.submesh([faces], append=True)
    v = sub.vertices - np.array(pivot)
    uv = sub.visual.uv
    lines = [f"mtllib {mtl}", f"usemtl {material}"]
    lines += [f"v {x:.5f} {y:.5f} {z:.5f}" for x, y, z in v]
    lines += [f"vt {a:.5f} {b:.5f}" for a, b in uv]
    lines += [f"f {a + 1}/{a + 1} {b + 1}/{b + 1} {c + 1}/{c + 1}" for a, b, c in sub.faces]
    path.write_text("\n".join(lines) + "\n")
    return len(sub.faces)


def preview(mesh, part, path):
    colours = [(60, 60, 70), (220, 60, 60), (60, 120, 220), (230, 160, 40), (60, 170, 90)]
    img = Image.new("RGB", (300, 420), "white")
    d = ImageDraw.Draw(img)
    v, f = mesh.vertices, mesh.faces
    s = 210 / v[:, 1].max()
    for i, face in enumerate(f):
        for x, y, _ in v[face]:
            px, py = 150 + x * s, 410 - y * s
            d.point((px, py), fill=colours[part[i]])
    img.save(path)


def main():
    p = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    p.add_argument("mesh", type=Path)
    p.add_argument("--out", type=Path, required=True)
    p.add_argument("--name", default="character", help="texture and material name")
    a = p.parse_args()

    mesh = trimesh.load(a.mesh, force="mesh")
    turned, left = square_up(mesh)
    print(f"squared up: was {turned:.1f} degrees turned, now {left:.1f}")
    assert abs(left) < 3, "could not square the figure up"
    h, gap, at_gap, part = split(mesh)
    j = joints(mesh, h, part)
    a.out.mkdir(parents=True, exist_ok=True)
    texture = next(a.mesh.parent.glob("*.png"))
    shutil.copy(texture, a.out / f"{a.name}.png")
    (a.out / f"{a.name}.mtl").write_text(f"newmtl {a.name}\nKd 1 1 1\nmap_Kd {a.name}.png\n")
    counts = {}
    for i, name in enumerate(PARTS):
        counts[name] = write_obj(a.out / f"{name}.obj", mesh, np.where(part == i)[0], j[name], f"{a.name}.mtl", a.name)
    (a.out / "rig.json").write_text(json.dumps({"height": float(h), "joints": j}, indent=2))
    preview(mesh, part, a.mesh.parent / "parts-preview.png") # beside the generated art, not in the game
    print(f"height {h:.2f} m, arm gap at |x| {gap:.3f} m ({at_gap} vertices in it), triangles {counts}")
    assert all(counts[n] > 50 for n in PARTS), "a part is nearly empty"


if __name__ == "__main__":
    main()
