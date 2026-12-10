import bmesh
import math
from kitlib import *
from build_two_deck import Helpers

SLOTS = ["Wood_Deck", "Wood_Dark", "Hull_Paint", "Hull_Trim", "Metal", "Brass", "Canvas", "Rope"]
DECK, DARK, PAINT, TRIM, IRON, BRASS, CANVAS, ROPE = range(8)

BOARD_R = 1.5
BOARD_T = 0.12
BOARD_Y = 2.75
HINGE_Y = 4.45
POST_X = 1.8
STRAP = 0.6
BOARD_RINGS = [(0.3, BRASS), (0.6, DARK), (0.9, CANVAS), (1.2, DARK), (1.5, CANVAS)]

HULL_HALF = 2.0
HULL_END = 5.0
HULL_FLAT = 3.4
HULL_DEPTH = 1.8
RAKE_Y = -0.5
DECK_T = 0.1
BULWARK = 0.6
CAP = 0.06
CELL = (0.0, 4.6, 0.0)
CELL_R = 1.04
CELL_BAND = 2.4
SIDE_RINGS = [(0.175, BRASS), (0.35, DARK), (0.525, CANVAS), (0.7, DARK)]
SIDE_RING_Y = -1.05
SIDE_RING_T = 0.012


def materials():
    M = all_materials()
    return [M[n] for n in SLOTS]


def merge(bm, tmp):
    me = bpy.data.meshes.new("_merge")
    tmp.to_mesh(me)
    tmp.free()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)


def ring_disc(bm, rings, thick, segments, center_u=(0, 0, 0), edge=DARK, back=DARK):
    prof = [(0.0, thick / 2)] + [(r, thick / 2) for r, _ in rings] + [(rings[-1][0], -thick / 2), (0.0, -thick / 2)]
    lathe_z(bm, prof, segments, center_u=center_u, mats=[m for _, m in rings] + [edge, back])


def build_target_board(family, layout=(0, 0, 0)):
    mats = materials()
    coll = component("Target_Board", family)
    root = empty("Target_Board", coll, size=0.5)
    mark_export(root, "Targets/Target_Board")
    bm = bmesh.new()
    top = HINGE_Y + 0.15
    for sx in (-1, 1):
        x = sx * POST_X
        add_ubox(bm, (x, top / 2, 0), (0.16, top, 0.16), DARK)
        add_ubox(bm, (x, 0.07, 0), (0.2, 0.14, 1.6), DARK)
        for sz in (-1, 1):
            beam_between(bm, U(x, 0.14, sz * 0.7), U(x, 1.5, sz * 0.08), 0.1, DARK)
        add_ubox(bm, (sx * 0.5, HINGE_Y - 0.03, 0), (0.14, 0.08, 0.22), IRON)
    add_ubox(bm, (0, HINGE_Y + 0.075, 0), (2 * POST_X + 0.3, 0.15, 0.18), DARK)
    stand = mesh_object("Stand_Board", bm, coll, mats)
    stand["kit_name"] = "Stand"
    stand.parent = root
    bm = bmesh.new()
    cy = BOARD_Y - HINGE_Y
    ring_disc(bm, BOARD_RINGS, BOARD_T, 16, center_u=(0, cy, 0))
    for y in (-0.7, 0.7):
        add_ubox(bm, (0, cy + y, -BOARD_T / 2 - 0.04), (2.2, 0.14, 0.08), DARK)
    for sx in (-1, 1):
        add_ubox(bm, (sx * 0.5, -STRAP / 2, -BOARD_T / 2 - 0.015), (0.08, STRAP, 0.03), IRON)
    board = mesh_object("Board_Board", bm, coll, mats)
    board["kit_name"] = "Board"
    board.parent = root
    board.location = U(0, HINGE_Y, 0)
    h = Helpers("Board")
    h.col("Board", (-BOARD_R, cy - BOARD_R, -BOARD_T / 2), (BOARD_R, cy + BOARD_R, BOARD_T / 2))
    h.mark("Bullseye", (0, cy, BOARD_T / 2))
    h.attach(board, coll)
    place_component(root, coll, layout)
    return root


def hull_body(bm):
    prof = [(-HULL_END, -DECK_T), (HULL_END, -DECK_T), (HULL_END, RAKE_Y), (HULL_FLAT, -HULL_DEPTH),
            (-HULL_FLAT, -HULL_DEPTH), (-HULL_END, RAKE_Y)]
    tmp = bmesh.new()
    extrude_profile_x(tmp, prof, -HULL_HALF, HULL_HALF, PAINT)
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces)
    tmp.normal_update()
    for f in tmp.faces:
        n = f.normal
        x, y = -n.x, n.z
        if abs(x) > 0.9:
            f.material_index = PAINT
        elif y < -0.3:
            f.material_index = DARK
        elif y > 0.9:
            f.material_index = DARK
        else:
            f.material_index = PAINT
    merge(bm, tmp)


def side_target(bm, side):
    tmp = bmesh.new()
    ring_disc(tmp, SIDE_RINGS, SIDE_RING_T, 12)
    rotate_y(tmp, tmp.verts, side * 90)
    bmesh.ops.translate(tmp, verts=tmp.verts, vec=U(side * (HULL_HALF + SIDE_RING_T / 2), SIDE_RING_Y, 0))
    merge(bm, tmp)


def build_target_hull(family, layout=(0, 0, 0)):
    mats = materials()
    coll = component("Target_Hull", family)
    bm = bmesh.new()
    hull_body(bm)
    top = extrude_outline_y(bm, [(-HULL_HALF, -HULL_END), (HULL_HALF, -HULL_END), (HULL_HALF, HULL_END),
                                 (-HULL_HALF, HULL_END)], -DECK_T, 0.0, DECK, TRIM, DARK)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(abs(v.co.z + DECK_T) < 1e-6 for v in f.verts)],
                     context="FACES_ONLY")
    plank_seams(bm, top, [i * 0.5 for i in range(-3, 4)], 0.03, DARK)
    for s in (-1, 1):
        add_ubox(bm, (s * (HULL_HALF + 0.03), -0.25, 0), (0.06, 0.15, 2 * HULL_END), TRIM)
        add_ubox(bm, (s * (HULL_HALF - 0.06), BULWARK / 2, 0), (0.12, BULWARK, 2 * HULL_END), PAINT)
        add_ubox(bm, (s * (HULL_HALF - 0.06), BULWARK + CAP / 2, 0), (0.18, CAP, 2 * HULL_END), TRIM)
        add_ubox(bm, (0, BULWARK / 2, s * (HULL_END - 0.06)), (2 * HULL_HALF - 0.24, BULWARK, 0.12), PAINT)
        add_ubox(bm, (0, BULWARK + CAP / 2, s * (HULL_END - 0.06)), (2 * HULL_HALF - 0.36, CAP, 0.18), TRIM)
        side_target(bm, s)
    cy = CELL[1]
    a = math.radians(55)
    for sx in (-1, 1):
        for sz in (-1, 1):
            foot = (sx * (HULL_HALF - 0.12), BULWARK + CAP, sz * (HULL_END - 1.0))
            add_ubox(bm, (foot[0], foot[1] + 0.03, foot[2]), (0.08, 0.06, 0.08), IRON)
            beam_between(bm, U(*foot), U(sx * CELL_R * math.cos(a), cy - CELL_R * math.sin(a), sz * CELL_BAND), 0.04, ROPE)
    root = mesh_object("Target_Hull", bm, coll, mats)
    h = Helpers("TargetHull")
    h.col("Body", (-HULL_HALF, -HULL_DEPTH, -HULL_FLAT), (HULL_HALF, 0.0, HULL_FLAT))
    rake = (HULL_DEPTH + RAKE_Y) / (HULL_END - HULL_FLAT)
    mid = (HULL_END - HULL_FLAT) / 2
    for s, tag in ((1, "Bow"), (-1, "Stern")):
        for k, part in enumerate(("A", "B")):
            z0 = HULL_FLAT + k * mid
            depth = HULL_DEPTH - rake * (k + 0.5) * mid
            lo, hi = sorted((s * z0, s * (z0 + mid)))
            h.col(f"{tag}_{part}", (-HULL_HALF, -depth, lo), (HULL_HALF, 0.0, hi))
    wall = BULWARK + CAP
    h.col("Bulwark_Port", (-HULL_HALF, 0.0, -HULL_END), (-HULL_HALF + 0.15, wall, HULL_END))
    h.col("Bulwark_Starboard", (HULL_HALF - 0.15, 0.0, -HULL_END), (HULL_HALF, wall, HULL_END))
    h.col("Bulwark_Bow", (-HULL_HALF + 0.15, 0.0, HULL_END - 0.15), (HULL_HALF - 0.15, wall, HULL_END))
    h.col("Bulwark_Stern", (-HULL_HALF + 0.15, 0.0, -HULL_END), (HULL_HALF - 0.15, wall, -HULL_END + 0.15))
    h.mark("LiftCell", CELL)
    h.mark("Bullseye_Port", (-(HULL_HALF + SIDE_RING_T), SIDE_RING_Y, 0.0), -90.0)
    h.mark("Bullseye_Starboard", (HULL_HALF + SIDE_RING_T, SIDE_RING_Y, 0.0), 90.0)
    h.attach(root, coll)
    mark_export(root, "Targets/Target_Hull")
    place_component(root, coll, layout)
    return root


def build(save=True):
    reset_scene()
    fam = collection("Targets")
    out = [build_target_board(fam), build_target_hull(fam, (8, 0, 0))]
    if save:
        save_blend("Targets")
    return out
