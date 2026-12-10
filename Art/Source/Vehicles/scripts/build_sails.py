import bmesh
import math
import random
from mathutils import Matrix
from kitlib import *

SLOTS = ["Wood_Dark", "Metal", "Brass", "Canvas", "Rope"]
DARK, IRON, BRASS, CANVAS, ROPE = range(5)

MAST_H = 6.0
HALF_W = 1.6
TOP = 5.35
FOOT = 1.85
CLOTH_Z = 0.15
BELLY = 0.3
THICK = 0.03
BANDS = 7
BAND_H = (TOP - FOOT) / BANDS
YARD_Y = 5.42
YARD_Z = 0.16
YARD_HALF = 1.8
YARD_R = (0.065, 0.045)
YARD_BREAK = 0.95
YARD_DROOP = 10.0
YARDARM = 1.62
ROBANDS = (-1.5, -0.9, -0.3, 0.3, 0.9, 1.5)

HOLES = {
    0: [(1.45, 0.15, 0.45, 0.6)],
    1: [(-0.55, 0.5, 0.35, 0.42)],
    2: [(0.45, 0.55, 0.5, 0.5), (-1.2, 0.8, 0.2, 0.3)],
    3: [(-0.05, 0.5, 0.42, 0.9)],
    4: [(-0.9, 0.35, 0.3, 0.35)],
}
HANG = {
    4: lambda x: 0.7 + 0.25 * math.sin(6 * x + 1),
    5: lambda x: 0.85 if x < -0.95 else (0.5 if x > 0.75 else -1.0),
    6: lambda x: 0.45 if x > 1.0 else -1.0,
}


def cloth_z(x, y):
    t = (TOP - y) / (TOP - FOOT)
    return CLOTH_Z + BELLY * math.sin(math.pi * t) * (1 - 0.6 * (x / HALF_W) ** 2)


def band_top(i):
    return TOP - i * BAND_H


def band_pivot(i):
    y = band_top(i)
    return (0.0, y, cloth_z(0.0, y))


def merge(bm, tmp):
    me = bpy.data.meshes.new("_merge")
    tmp.to_mesh(me)
    tmp.free()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)


def mast(bm):
    lathe_y(bm, [(0.16, 0.0), (0.16, 0.14), (0.11, 0.16), (0.08, 5.82), (0.1, 5.84), (0.1, MAST_H), (0.0, MAST_H)], 8,
            mats=[IRON, IRON, DARK, BRASS, BRASS, BRASS])


def yard_radius(x):
    r_mid, r_end = YARD_R
    return r_mid + (r_end - r_mid) * abs(x) / YARD_HALF


def spar(bm, x0, x1, rnd, start_break=False, end_break=False, droop=0.0):
    tmp = bmesh.new()
    prof = [(yard_radius(x), x) for x in (x0, 0.0, x1) if x0 <= x <= x1]
    if start_break:
        r = yard_radius(x0)
        prof = [(0.0, x0 - 0.07), (r * 0.5, x0 - 0.03), (r, x0 + 0.03)] + prof[1:]
    else:
        prof = [(0.0, x0)] + prof
    if end_break:
        r = yard_radius(x1)
        prof = prof[:-1] + [(r, x1 - 0.03), (r * 0.5, x1 + 0.03), (0.0, x1 + 0.07)]
    else:
        prof = prof + [(0.0, x1)]
    lathe_z(tmp, prof, 8, mats=[DARK] * (len(prof) - 1), phase=math.pi / 8)
    for z in (-YARDARM, YARDARM):
        if x0 < z < x1:
            r = yard_radius(z)
            ring_z(tmp, r - 0.003, r + 0.012, z - 0.03, z + 0.03, 8, IRON, phase=math.pi / 8)
    for v in tmp.verts:
        z = -v.co.y
        if (start_break and z < x0 + 0.04) or (end_break and z > x1 - 0.04):
            v.co.x += rnd.uniform(-0.012, 0.012)
            v.co.y += rnd.uniform(-0.03, 0.03)
            v.co.z += rnd.uniform(-0.012, 0.012)
    rotate_y(tmp, tmp.verts, 90)
    for x in ROBANDS:
        if x0 + 0.1 < x < x1 - 0.1:
            add_ubox(tmp, (x, 0, 0), (0.03, 0.15, 0.15), ROPE)
    if droop:
        bmesh.ops.rotate(tmp, verts=tmp.verts, cent=U(x0, 0, 0), matrix=Matrix.Rotation(math.radians(-droop), 3, "Y"))
    merge(bm, tmp)


def parrel(bm):
    mz = -YARD_Z
    for sx in (-1, 1):
        add_ubox(bm, (sx * 0.11, 0, mz), (0.04, 0.07, 0.26), ROPE)
    add_ubox(bm, (0, 0, mz - 0.11), (0.26, 0.07, 0.04), ROPE)


def yard(bm, broken):
    rnd = random.Random(31)
    if broken:
        spar(bm, -YARD_HALF, YARD_BREAK, rnd, end_break=True)
        spar(bm, YARD_BREAK, YARD_HALF, rnd, start_break=True, droop=YARD_DROOP)
    else:
        spar(bm, -YARD_HALF, YARD_HALF, rnd)
    parrel(bm)


def torn_keep(i, x, v):
    if v > HANG.get(i, lambda _: 2.0)(x):
        return False
    return not any(((x - cx) / rx) ** 2 + ((v - cv) / rv) ** 2 < 1 for cx, cv, rx, rv in HOLES.get(i, ()))


def band(bm, i, broken):
    px, py, pz = band_pivot(i)
    y0 = band_top(i)
    cols, rows = (12, 3) if broken else (8, 2)
    rnd = random.Random(40 + i)
    pos = {}
    for r in range(rows + 1):
        for c in range(cols + 1):
            pos[c, r] = [-HALF_W + 2 * HALF_W * c / cols, y0 - BAND_H * r / rows, 0.0]
    cells = {(c, r) for c in range(cols) for r in range(rows)
             if not broken or torn_keep(i, -HALF_W + 2 * HALF_W * (c + 0.5) / cols, (r + 0.5) / rows)}
    edges, rim = [], set()
    for r in range(rows + 1):
        for c in range(cols):
            if ((c, r - 1) in cells) != ((c, r) in cells):
                edges.append(((c, r), (c + 1, r)))
                if 0 < r < rows:
                    rim.update(edges[-1])
    for r in range(rows):
        for c in range(cols + 1):
            if ((c - 1, r) in cells) != ((c, r) in cells):
                edges.append(((c, r), (c, r + 1)))
                if 0 < c < cols:
                    rim.update(edges[-1])
    for (c, r), p in pos.items():
        if (c, r) in rim and r > 0:
            p[0] = max(-HALF_W, min(HALF_W, p[0] + rnd.uniform(-0.06, 0.06)))
            p[1] = min(y0, p[1] + rnd.uniform(0.0 if r == rows else -0.05, 0.05))
        if broken and 0 < r < rows:
            p[2] = -rnd.uniform(0.0, 0.02)
        p[2] += cloth_z(p[0], p[1])
    front, back = {}, {}

    def vert(k):
        if k not in front:
            x, y, z = pos[k]
            front[k] = bm.verts.new(U(x - px, y - py, z - pz + THICK / 2))
            back[k] = bm.verts.new(U(x - px, y - py, z - pz - THICK / 2))
        return front[k], back[k]

    for c, r in cells:
        quad = [vert(k) for k in ((c, r), (c + 1, r), (c + 1, r + 1), (c, r + 1))]
        bm.faces.new([f for f, _ in quad]).material_index = CANVAS
        bm.faces.new([b for _, b in quad][::-1]).material_index = CANVAS
    for a, b in edges:
        (fa, ba), (fb, bb) = vert(a), vert(b)
        bm.faces.new((fa, fb, bb, ba)).material_index = CANVAS

    def at(x, y):
        return U(x - px, y - py, cloth_z(x, y) - pz)

    for s, c in ((-1, 0), (1, cols - 1)):
        if all((c, r) in cells for r in range(rows)):
            beam_between(bm, at(s * HALF_W, y0), at(s * HALF_W, y0 - BAND_H), 0.04, ROPE)
    if i == BANDS - 1 and not broken:
        add_ubox(bm, (-px, FOOT - py, CLOTH_Z - pz), (2 * HALF_W, 0.04, 0.04), ROPE)


def build_sail(name, family, layout, broken):
    M = all_materials()
    mats = [M[n] for n in SLOTS]
    tag = name.split("_", 1)[1].replace("_", "")
    coll = component(name, family)
    root = empty(name, coll, size=0.5)
    mark_export(root, "Sails/" + name)

    def piece(kit, build, pivot_u):
        bm = bmesh.new()
        build(bm)
        ob = mesh_object(f"{kit}_{tag}", bm, coll, mats)
        ob["kit_name"] = kit
        ob.parent = root
        ob.location = U(*pivot_u)
        return ob

    piece("Mast", mast, (0, 0, 0))
    piece("Yard", lambda bm: yard(bm, broken), (0, YARD_Y, YARD_Z))
    for i in range(BANDS):
        piece(f"Band_{i}", lambda bm, i=i: band(bm, i, broken), band_pivot(i))
    place_component(root, coll, layout)
    return root


def build_sail_square(family, layout=(0, 0, 0)):
    return build_sail("Sail_Square", family, layout, False)


def build_sail_square_broken(family, layout=(0, 0, 0)):
    return build_sail("Sail_Square_Broken", family, layout, True)


def build(save=True):
    reset_scene()
    fam = collection("Sails")
    out = [build_sail_square(fam), build_sail_square_broken(fam, (5, 0, 0))]
    if save:
        save_blend("Sails")
    return out
