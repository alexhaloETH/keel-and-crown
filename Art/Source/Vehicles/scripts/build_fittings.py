"""Deck fittings family: helm, repair post, crates, cargo dressing, faction flags, wagon wheel.
Builds Fittings.blend, exports to Assets/_Project/Art/Vehicles/Fittings/. Pivots at the base
centre (sits on the deck) unless noted: the helm wheel and wagon wheel pivot on their axles.
"""
import bmesh
import math
from kitlib import *

SLOTS = ["Wood_Deck", "Wood_Dark", "Metal", "Brass", "Rope", "Canvas", "Hull_Paint", "Hull_Trim"]
DECK, DARK, IRON, BRASS, ROPE, CANVAS, PAINT, TRIM = range(8)


def finish(name, bm, family, layout, M):
    coll = component(name, family)
    root = mesh_object(name, bm, coll, [M[n] for n in SLOTS])
    mark_export(root, "Fittings/" + name)
    place_component(root, coll, layout)
    return root


def build_helm_pedestal(family, layout):
    """Station Helm at (0, 0, -5.2). Turned timber column, brass binnacle head carrying the wheel
    axle; the wheel (Helm_Wheel) mounts at (0, 1.0, -0.25) from here, facing aft."""
    M = all_materials()
    bm = bmesh.new()
    lathe_y(bm, [(0.3, 0.0), (0.3, 0.08), (0.2, 0.14), (0.15, 0.25), (0.13, 0.75), (0.19, 0.8), (0.0, 0.8)], 8,
            mats=[BRASS, BRASS, DARK, DARK, BRASS, BRASS])
    add_ubox(bm, (0, 0.95, -0.02), (0.26, 0.3, 0.26), BRASS)                       # binnacle head
    add_ubox(bm, (0, 1.12, -0.02), (0.3, 0.04, 0.3), DARK)                         # its cap
    add_cylinder(bm, U(0, 1.0, -0.19), 0.04, 0.12, segments=6, axis="Y", mat_index=IRON)  # axle
    return finish("Helm_Pedestal", bm, family, layout, M)


def build_helm_wheel(family, layout):
    """Pivot at the hub, turns about Z (it faces aft). Mount: pedestal (0, 1.0, -0.25), i.e. the
    rig's Helm/Wheel transform; 0.85 m rim, handles to 1.15 m."""
    M = all_materials()
    bm = bmesh.new()
    ring_z(bm, 0.37, 0.43, -0.03, 0.03, 12, DARK)                                     # rim
    lathe_z(bm, [(0.0, -0.07), (0.08, -0.07), (0.09, 0.0), (0.08, 0.07), (0.0, 0.07)], 8, mats=[BRASS] * 4)  # hub
    for k in range(8):
        a = 2 * math.pi * k / 8
        d = (math.cos(a), math.sin(a))
        beam_between(bm, U(d[0] * 0.07, d[1] * 0.07, 0), U(d[0] * 0.5, d[1] * 0.5, 0), 0.035, DARK)
        add_ubox(bm, (d[0] * 0.545, d[1] * 0.545, 0), (0.06, 0.06, 0.06), BRASS)  # handle knobs
    return finish("Helm_Wheel", bm, family, layout, M)


def build_repair_post(family, layout):
    """Repair point marker: timber post, iron bracket with tools, cap. The cap is Brass here;
    swap it for the yellow marker material in Unity if the post should stay loud."""
    M = all_materials()
    bm = bmesh.new()
    add_ubox(bm, (0, 0.45, 0), (0.1, 0.9, 0.1), DARK)
    add_ubox(bm, (0, 0.95, 0), (0.28, 0.14, 0.28), BRASS)
    add_ubox(bm, (0, 0.62, 0.08), (0.24, 0.05, 0.06), IRON)                           # tool bracket
    add_ubox(bm, (-0.08, 0.48, 0.12), (0.03, 0.26, 0.02), IRON)                       # wrench
    add_ubox(bm, (0.07, 0.5, 0.12), (0.03, 0.22, 0.02), DARK)                         # mallet handle
    add_ubox(bm, (0.07, 0.38, 0.12), (0.1, 0.06, 0.06), IRON)                          # mallet head
    add_ubox(bm, (0, 0.03, 0), (0.24, 0.06, 0.24), IRON)                              # foot
    return finish("RepairPost", bm, family, layout, M)


def crate(name, size, family, layout):
    """Plank box with dark corner battens. Pivot at the base centre (greybox spots give centres:
    put the pivot at the spot minus half the size in y)."""
    M = all_materials()
    bm = bmesh.new()
    s, b = size, 0.07
    add_ubox(bm, (0, s / 2, 0), (s - 0.02, s - 0.02, s - 0.02), DECK)
    h = s / 2 - b / 2
    for i in (-1, 1):
        for j in (-1, 1):
            add_ubox(bm, (i * h, s / 2, j * h), (b, s, b), DARK)                    # vertical edges
            add_ubox(bm, (0, s / 2 + j * h, i * h), (s, b, b), DARK)               # edges along x
            add_ubox(bm, (i * h, s / 2 + j * h, 0), (b, b, s), DARK)               # edges along z
    add_ubox(bm, (0, s / 2, 0), (s * 0.7, 0.05, s + 0.01), DARK)                     # side slat
    return finish(name, bm, family, layout, M)


def build_cargo_sacks(family, layout):
    """Five burlap sacks (Rope slot, so they stay sack-coloured whatever the faction)."""
    M = all_materials()
    bm = bmesh.new()
    sack = [(0.0, 0.0), (0.22, 0.02), (0.27, 0.2), (0.24, 0.42), (0.09, 0.53), (0.11, 0.6), (0.0, 0.62)]
    for x, y, z, k in ((-0.3, 0, -0.25, 1.0), (0.28, 0, -0.3, 0.95), (-0.25, 0, 0.3, 0.9), (0.3, 0, 0.28, 1.05),
                       (0.0, 0.5, 0.0, 0.85)):
        lathe_y(bm, [(r * k, yy * k) for r, yy in sack], 6, mats=[ROPE] * 4 + [DARK, ROPE], center_u=(x, y, z))
    return finish("Cargo_Sacks", bm, family, layout, M)


def build_cargo_barrels(family, layout):
    M = all_materials()
    bm = bmesh.new()
    barrel = [(0.0, 0.0), (0.25, 0.0), (0.3, 0.36), (0.25, 0.72), (0.0, 0.72)]
    for x, z in ((-0.33, -0.2), (0.33, -0.2), (0.0, 0.38)):
        lathe_y(bm, barrel, 8, mats=[DECK] * 4, center_u=(x, 0, z))
        for y, r in ((0.12, 0.28), (0.6, 0.28)):
            lathe_y(bm, [(0.0, y - 0.03), (r, y - 0.03), (r, y + 0.03), (0.0, y + 0.03)], 8, mats=[IRON] * 3,
                    center_u=(x, 0, z))
    return finish("Cargo_Barrels", bm, family, layout, M)


def cloth(bm, columns, thick, mat):
    """A flag as a thin closed slab: columns of (x, y_top, y_bottom, z_wave)."""
    rings = [[U(x, yt, zw + thick / 2), U(x, yb, zw + thick / 2), U(x, yb, zw - thick / 2), U(x, yt, zw - thick / 2)]
             for x, yt, yb, zw in columns]
    add_loft(bm, rings, mat)


def staff(bm, height, mat=DARK):
    add_cylinder(bm, U(0, height / 2, 0), 0.04, height, segments=6, axis="Z", mat_index=mat)
    lathe_y(bm, [(0.0, height), (0.07, height + 0.05), (0.0, height + 0.16)], 6, mats=[BRASS, BRASS])
    add_ubox(bm, (0, 0.05, 0), (0.2, 0.1, 0.2), IRON)                                 # socket


def build_pennant_crown(family, layout):
    """Crown pennant: long tapering swallow-tail in Hull_Paint with a Hull_Trim band at the hoist.
    Mount: stern centre (0, 0, -6.8) on any ship, or a rigging post top."""
    M = all_materials()
    bm = bmesh.new()
    staff(bm, 3.6)
    n = 8
    cols = [(0.04 + 1.9 * i / n, 3.45 - 0.2 * i / n, 2.95 + 0.25 * i / n, 0.12 * math.sin(i * 1.1)) for i in range(n + 1)]
    cloth(bm, cols[:2], 0.02, TRIM)
    cloth(bm, cols[1:], 0.02, PAINT)
    return finish("Pennant_Crown", bm, family, layout, M)


def build_banner_guild(family, layout):
    """Guild banner: square Canvas banner hung from a crossbar, Hull_Paint border stripe."""
    M = all_materials()
    bm = bmesh.new()
    staff(bm, 3.6)
    add_ubox(bm, (0.55, 3.42, 0), (1.2, 0.06, 0.06), DARK)                           # crossbar
    cols = [(0.08 + 1.0 * i / 4, 3.38, 2.3 - 0.1 * math.sin(i), 0.06 * math.sin(i * 1.4)) for i in range(5)]
    cloth(bm, cols, 0.02, CANVAS)
    stripe = [(x, yb + 0.18, yb, zw + 0.015) for x, yt, yb, zw in cols]
    cloth(bm, stripe, 0.012, PAINT)
    return finish("Banner_Guild", bm, family, layout, M)


def build_rag_bandit(family, layout):
    """Bandit rag: tattered Canvas strip with a ragged fly edge, on a crooked pole."""
    M = all_materials()
    bm = bmesh.new()
    beam_between(bm, U(0, 0, 0), U(0.12, 3.4, -0.05), 0.08, DARK)
    add_ubox(bm, (0.12, 3.42, -0.05), (0.14, 0.08, 0.14), IRON)
    ys = [(3.35, 2.6), (3.33, 2.55), (3.3, 2.75), (3.28, 2.45), (3.26, 2.8), (3.2, 2.9), (3.1, 3.0)]
    cols = [(0.14 + 0.22 * i, yt, yb, 0.1 * math.sin(i * 1.7)) for i, (yt, yb) in enumerate(ys)]
    cloth(bm, cols, 0.02, CANVAS)
    return finish("Rag_Bandit", bm, family, layout, M)


WHEEL_HUB = [(0.0, -0.2), (0.12, -0.2), (0.18, -0.12), (0.18, 0.12), (0.12, 0.18), (0.0, 0.18)]


def build_wheel_wagon(family, layout):
    """Wagon wheel, 2 m across, pivot at the axle centre, rolls about X. Mount at (+-2.6, -3.0, -4)
    and (+-2.6, -3.0, 3.5) on the wagon; the hub's inner face reaches x=-0.2 toward the axle end."""
    M = all_materials()
    bm = bmesh.new()
    ring_z(bm, 0.84, 0.95, -0.1, 0.1, 14, DARK)                                       # felloe
    ring_z(bm, 0.95, 1.0, -0.12, 0.12, 14, IRON)                                      # iron tyre
    lathe_z(bm, WHEEL_HUB, 8, mats=[IRON] * 5)
    for k in range(8):
        a = 2 * math.pi * k / 8
        beam_between(bm, U(math.cos(a) * 0.16, math.sin(a) * 0.16, 0), U(math.cos(a) * 0.86, math.sin(a) * 0.86, 0),
                     0.07, DARK)
    rotate_y(bm, bm.verts, 90)  # axle from Z to X
    return finish("Wheel_Wagon", bm, family, layout, M)


WHEEL_SIDES = 14
WHEEL_ARC = (3, 15)
WHEEL_SPOKES = {1: [(0.16, 0.42)], 4: [(0.16, 0.38), (0.6, 0.86)], 6: [(0.16, 0.24)]}


def arc_ring(bm, r_in, r_out, z0, z1, a0, a1, steps, mat, jag=0.0, rnd=None):
    rings = []
    for i in range(steps + 1):
        a = a0 + (a1 - a0) * i / steps
        ring = []
        for r, z in ((r_in, z0), (r_out, z0), (r_out, z1), (r_in, z1)):
            inward = rnd.uniform(0.0, jag) if rnd and i in (0, steps) else 0.0
            aa = a + (inward if i == 0 else -inward)
            ring.append(U(r * math.cos(aa), r * math.sin(aa), z))
        rings.append(ring)
    add_loft(bm, rings, mat)


def splinter(bm, a, r, out, rnd):
    da = rnd.uniform(-0.08, 0.08)
    beam_between(bm, U(math.cos(a) * r, math.sin(a) * r, 0),
                 U(math.cos(a + da) * (r + out), math.sin(a + da) * (r + out), rnd.uniform(-0.02, 0.02)), 0.03, DARK)


def build_wheel_wagon_broken(family, layout):
    import random
    rnd = random.Random(5)
    M = all_materials()
    bm = bmesh.new()
    a0, a1 = (2 * math.pi * k / WHEEL_SIDES for k in WHEEL_ARC)
    steps = WHEEL_ARC[1] - WHEEL_ARC[0]
    arc_ring(bm, 0.84, 0.95, -0.1, 0.1, a0, a1, steps, DARK, math.radians(9), rnd)
    arc_ring(bm, 0.95, 1.0, -0.12, 0.12, a0, a1, steps, IRON)
    lathe_z(bm, WHEEL_HUB, 8, mats=[IRON] * 5)
    for k in range(8):
        a = 2 * math.pi * k / 8
        for r0, r1 in WHEEL_SPOKES.get(k, [(0.16, 0.86)]):
            beam_between(bm, U(math.cos(a) * r0, math.sin(a) * r0, 0), U(math.cos(a) * r1, math.sin(a) * r1, 0),
                         0.07, DARK)
            if r1 < 0.86:
                splinter(bm, a, r1, 0.08, rnd)
            if r0 > 0.16:
                splinter(bm, a, r0, -0.08, rnd)
    rotate_y(bm, bm.verts, 90)
    return finish("Wheel_Wagon_Broken", bm, family, layout, M)


def build(save=True):
    reset_scene()
    fam = collection("Fittings")
    out = [build_helm_pedestal(fam, (0, 0, 0)), build_helm_wheel(fam, (2, 1, 0)), build_repair_post(fam, (4, 0, 0)),
           crate("Crate_S", 0.8, fam, (6, 0, 0)), crate("Crate_M", 1.0, fam, (8, 0, 0)), crate("Crate_L", 1.2, fam, (10, 0, 0)),
           build_cargo_sacks(fam, (12, 0, 0)), build_cargo_barrels(fam, (14, 0, 0)),
           build_pennant_crown(fam, (17, 0, 0)), build_banner_guild(fam, (20, 0, 0)), build_rag_bandit(fam, (23, 0, 0)),
           build_wheel_wagon(fam, (26, 1, 0)), build_wheel_wagon_broken(fam, (29, 1, 0))]
    if save:
        save_blend("Fittings")
    return out
