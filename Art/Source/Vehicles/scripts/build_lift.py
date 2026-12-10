"""Lift family: LiftCell_Gas (later LiftCell_GasLarge, LiftStone, Tilt_Canvas). Builds Lift.blend,
exports to Assets/_Project/Art/Vehicles/Lift/.

LiftCell_Gas: one gas cell, pivot at its centre so Unity can squash it about the middle when
damaged. Long axis +Z. Fits the rig's capsule hitbox: 2 m across, 9 m long. Skiff mounts at
(+-1.15, 5.8, 0), resting on the rigging frame (beam tops at y=4.7, cell bottom at 4.8).
"""
import bmesh
import math
from kitlib import *

SEG = 10
# Gas bag: (radius, z), a stretched ellipsoid inside the 2 x 9 m capsule.
BAG = [(0.0, -4.36), (0.42, -4.2), (0.75, -3.8), (0.93, -3.0), (1.0, -1.8),
       (1.0, 1.8), (0.93, 3.0), (0.75, 3.8), (0.42, 4.2), (0.0, 4.36)]
BANDS = [-2.4, 0.0, 2.4]  # rope lashings, where the bag is full width


def bag_radius(z, profile=BAG):
    for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
        if z0 <= z <= z1:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0


def band(bm, z, r, width, proud, mat_index, phase):
    lathe_z(bm, [(r - 0.02, z - width / 2), (r + proud, z - width / 2),
                 (r + proud, z + width / 2), (r - 0.02, z + width / 2)], SEG, mats=[mat_index] * 3, phase=phase)


def gas_cell(name, family, layout, rs=1.0, zs=1.0, bands=BANDS):
    """A gas cell; rs/zs scale the skiff cell's radius and length (valve tips land at zs * 4.5)."""
    M = all_materials()
    coll = component(name, family)
    bm = bmesh.new()
    phase = math.pi / SEG  # a flat panel at the bottom, where it sits on the frame
    bag = [(r * rs, z * zs) for r, z in BAG]
    lathe_z(bm, bag, SEG, mats=[0] * (len(bag) - 1), phase=phase)
    for z in bands:
        band(bm, z, bag_radius(z, bag), 0.12, 0.04, 1, phase)
    for sz in (-1, 1):  # valve caps at the ends, tips exactly at the hitbox ends
        e = 4.5 * zs
        lathe_z(bm, [(0.0, sz * (e - 0.26)), (0.13, sz * (e - 0.26)), (0.13, sz * (e - 0.08)), (0.07, sz * e), (0.0, sz * e)],
                6, mats=[2, 2, 2, 2])
    root = mesh_object(name, bm, coll, [M["Canvas"], M["Rope"], M["Brass"]])
    mark_export(root, "Lift/" + name)
    place_component(root, coll, layout)
    return root


def build_lift_cell_gas(family, layout=(0, 0, 0)):
    return gas_cell("LiftCell_Gas", family, layout)


SAG_ANCHORS = [-4.0, -2.4, 0.0, 2.4, 4.0]
SAG_DEPTH = [0.3, 0.45, 0.7, 0.35]
TEAR = (0.6, 1.8)
FLAP_TURN = 165.0


def sag(z):
    for a, b, d in zip(SAG_ANCHORS, SAG_ANCHORS[1:], SAG_DEPTH):
        if a <= z <= b:
            return d * math.sin(math.pi * (z - a) / (b - a)) ** 2
    return 0.0


def unity_co(co):
    return -co.x, co.z, -co.y


def is_tear(f):
    x, y, z = unity_co(f.calc_center_median())
    return TEAR[0] < z < TEAR[1] and y > 0 and 0 < x < 0.45


def peel(bm, tear):
    torn = {v for f in tear for v in f.verts}
    flap = [g for g in bmesh.ops.duplicate(bm, geom=tear)["geom"] if isinstance(g, bmesh.types.BMVert)]
    c, s = math.cos(math.radians(FLAP_TURN)), math.sin(math.radians(FLAP_TURN))
    for v in flap:
        x, y, z = unity_co(v.co)
        seam = min((t for t in torn if abs(unity_co(t.co)[2] - z) < 1e-4), key=lambda t: abs(unity_co(t.co)[0]))
        hx, hy, _ = unity_co(seam.co)
        dx, dy = x - hx, y - hy
        v.co.x = -(hx + dx * c - dy * s)
        v.co.z = hy + dx * s + dy * c + 0.008
    bmesh.ops.delete(bm, geom=tear, context="FACES")


def build_lift_cell_gas_broken(family, layout=(0, 0, 0)):
    import random
    rnd = random.Random(11)
    M = all_materials()
    coll = component("LiftCell_Gas_Broken", family)
    phase = math.pi / SEG
    zs = sorted({z for _, z in BAG} | {round(-3.6 + 0.6 * i, 2) for i in range(13)})
    bag = bmesh.new()
    lathe_z(bag, [(bag_radius(z), z) for z in zs], SEG, mats=[0] * (len(zs) - 1), phase=phase)
    bmesh.ops.remove_doubles(bag, verts=bag.verts, dist=1e-5)
    for v in bag.verts:
        x, y, z = unity_co(v.co)
        s = sag(z) * max(0.0, min(1.0, (y + 0.3) / 1.3))
        if s > 0:
            w = rnd.uniform(0.0, 0.03)
            v.co.x = -x * (1 - 0.12 * s - w)
            v.co.z = y * (1 - w) - s
    bmesh.ops.recalc_face_normals(bag, faces=bag.faces)
    peel(bag, [f for f in bag.faces if is_tear(f)])
    bmesh.ops.solidify(bag, geom=list(bag.faces), thickness=0.025)
    me = bpy.data.meshes.new("_bag")
    bag.to_mesh(me)
    bag.free()
    bm = bmesh.new()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)
    for z in BANDS:
        band(bm, z, bag_radius(z), 0.12, 0.04, 1, phase)
    for sz in (-1, 1):
        lathe_z(bm, [(0.0, sz * 4.24), (0.13, sz * 4.24), (0.13, sz * 4.42), (0.07, sz * 4.5), (0.0, sz * 4.5)],
                6, mats=[2, 2, 2, 2])
    root = mesh_object("LiftCell_Gas_Broken", bm, coll, [M["Canvas"], M["Rope"], M["Brass"]])
    mark_export(root, "Lift/LiftCell_Gas_Broken")
    place_component(root, coll, layout)
    return root


def build_lift_cell_gas_large(family, layout=(0, 0, 0)):
    """Upgrade cell for the same slot: 2.5 m across, 10.5 m long (outgrows the skiff's 2 x 9 m hitbox;
    the cells' sides overlap the 2.3 m spacing, so pair it with wider cell spacing or one per ship)."""
    return gas_cell("LiftCell_GasLarge", family, layout, rs=1.25, zs=10.5 / 9.0, bands=[-3.4, -1.15, 1.15, 3.4])


def build_lift_stone(family, layout=(0, 0, 0)):
    """Floating rock cluster sized like a cell (2 x 9 m), held in iron bands, glowing crystal seams.
    Rock uses the Metal slot (grey); give it its own stone material in Unity if wanted."""
    import random
    rnd = random.Random(7)
    M = all_materials()
    coll = component("LiftStone", family)
    bm = bmesh.new()
    for z, r in ((-3.3, 0.7), (-1.6, 0.95), (0.2, 1.0), (2.0, 0.9), (3.5, 0.65)):
        ret = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
        for v in ret["verts"]:
            v.co *= rnd.uniform(0.82, 1.1)
        sx, sy, sz = r * rnd.uniform(0.85, 1.0), r * rnd.uniform(0.8, 0.95), r * rnd.uniform(1.0, 1.3)
        m = Matrix.Translation(U(rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), z)) @ Matrix.Diagonal((sx, sz, sy, 1.0))
        bmesh.ops.transform(bm, matrix=m, verts=ret["verts"])
        for f in {f for v in ret["verts"] for f in v.link_faces}:
            f.material_index = 0
    for x, y, z in ((0.75, 0.3, -1.4), (-0.7, 0.4, 0.6), (0.6, 0.55, 2.1), (-0.5, -0.6, -2.8), (0.3, 0.8, 0.0), (-0.6, 0.2, 3.3)):
        c = (x, y, z)
        lathe_z(bm, [(0.0, -0.25), (0.14, 0.0), (0.0, 0.3)], 4, center_u=c, mats=[1, 1])      # crystals
    for z in (-2.4, 1.1):
        ring_z(bm, 1.0, 1.07, z - 0.08, z + 0.08, 8, 0, phase=math.pi / 8)                    # iron bands
    root = mesh_object("LiftStone", bm, coll, [M["Metal"], M["Glow_Arc"]])
    mark_export(root, "Lift/LiftStone")
    place_component(root, coll, layout)
    return root


def build_tilt_canvas(family, layout=(0, 0, 0)):
    """Wagon cover, one per cell slot: the starboard half of a covered-wagon tilt. Pivot = the
    wagon's cell centre (1.15, 2.4, 0); the port half is the same model yawed 180 at (-1.15, 2.4, 0).
    The arch rises from the rail top at the deck edge (x=2.4, y=1.0) to y=3.4 on the centreline."""
    M = all_materials()
    coll = component("Tilt_Canvas", family)
    bm = bmesh.new()
    cx, cy = 1.15, 2.4

    def arc(r_out, r_in, steps=6):
        outer = [(2.4 * r_out * math.cos(math.radians(a)), 1.0 + 2.4 * r_out * math.sin(math.radians(a)))
                 for a in [90 - 90 * i / steps for i in range(steps + 1)]]
        inner = [(2.4 * r_in * math.cos(math.radians(a)), 1.0 + 2.4 * r_in * math.sin(math.radians(a)))
                 for a in [90 * i / steps for i in range(steps + 1)]]
        return [(x - cx, y - cy) for x, y in outer + inner]

    def sweep(profile, z0, z1, mat):
        rings = [[U(x, y, z) for x, y in profile] for z in (z0, z1)]
        add_loft(bm, rings, mat)

    sweep(arc(1.0, 0.985), -4.4, 4.4, 0)                                 # canvas
    for z in (-4.25, -1.4, 1.4, 4.25):
        sweep(arc(1.03, 0.97), z - 0.05, z + 0.05, 1)                    # bent-wood hoops
    for z in (-3.6, -1.8, 0.0, 1.8, 3.6):
        add_ubox(bm, (2.42 - cx, 1.0 - cy, z), (0.06, 0.12, 0.05), 2)   # rope ties at the rail
    root = mesh_object("Tilt_Canvas", bm, coll, [M["Canvas"], M["Wood_Dark"], M["Rope"]])
    mark_export(root, "Lift/Tilt_Canvas")
    place_component(root, coll, layout)
    return root


def build(save=True):
    reset_scene()
    fam = collection("Lift")
    out = [build_lift_cell_gas(fam), build_lift_cell_gas_large(fam, (4, 0, 0)), build_lift_stone(fam, (8, 0, 0)),
           build_tilt_canvas(fam, (12, 0, 0)), build_lift_cell_gas_broken(fam, (17, 0, 0))]
    if save:
        save_blend("Lift")
    return out
