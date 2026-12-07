"""Hull add-ons family: Rails_Skiff, Rigging_Frame, Rudder_Fin. Builds HullAddons.blend,
exports to Assets/_Project/Art/Vehicles/Hulls/. All pivots at the ship origin (deck centre,
y=0) except the rudder, so they drop in at local (0,0,0) under Model.
"""
import bmesh
import math
from kitlib import *

RAIL_H = 1.0
INSET = 0.05  # posts sit just inside the deck edge
EDGE = 2.5 - INSET
# Gun ports: the rails open where the guns (stations at x=+-1.9, z=1.0) swing through the rail
# line. +-60 deg traverse crosses the rail ~0.95 m either side of the station.
PORT = (-0.1, 2.1)
# Unity (x, z) closed ring; a trailing True marks a segment left open (a gun port).
CORNERS = [(-EDGE, -7.0 + INSET), (EDGE, -7.0 + INSET),
           (EDGE, PORT[0], True), (EDGE, PORT[1]), (EDGE, 6.0), (0.0, 8.5 - INSET * 2),
           (-EDGE, 6.0), (-EDGE, PORT[1], True), (-EDGE, PORT[0])]


def rail_ring(bm, corners, height, m_wood, m_rope, post_gap=1.5):
    posts = []
    n = len(corners)
    for i in range(n):
        x0, z0 = corners[i][:2]
        x1, z1 = corners[(i + 1) % n][:2]
        a, b = U(x0, height, z0), U(x1, height, z1)
        d = (b - a)
        yaw = math.atan2(x1 - x0, z1 - z0)
        if len(corners[i]) > 2:  # open gun port: stout posts either side, no rails
            for x, z in ((x0, z0), (x1, z1)):
                add_ubox(bm, (x, (height + 0.1) / 2, z), (0.16, height + 0.1, 0.16), m_wood, yaw_deg=math.degrees(yaw))
            continue
        ext = d.normalized() * 0.045
        beam_between(bm, a - ext, b + ext, 0.1, m_wood, height=0.08)          # cap rail
        beam_between(bm, U(x0, height * 0.5, z0), U(x1, height * 0.5, z1), 0.05, m_rope)  # rope rail
        segs = max(1, math.ceil(d.length / post_gap))
        after_port = len(corners[i - 1]) > 2
        for k in range(1 if after_port else 0, segs):
            t = k / segs
            posts.append((x0 + (x1 - x0) * t, z0 + (z1 - z0) * t, yaw))
    for x, z, yaw in posts:
        add_ubox(bm, (x, (height - 0.04) / 2, z), (0.1, height - 0.04, 0.1), m_wood, yaw_deg=math.degrees(yaw))


def build_rails_skiff(family, layout=(0, 0, 0)):
    M = all_materials()
    coll = component("Rails_Skiff", family)
    bm = bmesh.new()
    rail_ring(bm, CORNERS, RAIL_H, 0, 1)
    root = mesh_object("Rails_Skiff", bm, coll, [M["Hull_Trim"], M["Rope"]])
    mark_export(root, "Hulls/Rails_Skiff")
    place_component(root, coll, layout)
    return root


POST_X, POST_Z, FRAME_Y = 2.25, 3.6, 4.6


def build_rigging_frame(family, layout=(0, 0, 0)):
    M = all_materials()
    coll = component("Rigging_Frame", family)
    bm = bmesh.new()
    W, MET = 0, 1
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * POST_X, sz * POST_Z
            add_ubox(bm, (x, FRAME_Y / 2, z), (0.18, FRAME_Y, 0.18), W)                 # post
            add_ubox(bm, (x, 0.03, z), (0.36, 0.06, 0.36), MET)                       # foot plate
            add_ubox(bm, (x, 0.25, z), (0.24, 0.3, 0.24), MET)                        # foot collar
            add_ubox(bm, (x, FRAME_Y, z), (0.28, 0.28, 0.28), MET)                    # corner cap
            # Knee braces in both beam planes, pointing inboard.
            beam_between(bm, U(x, FRAME_Y - 0.9, z), U(x - sx * 0.9, FRAME_Y - 0.05, z), 0.1, W)
            beam_between(bm, U(x, FRAME_Y - 0.9, z), U(x, FRAME_Y - 0.05, z - sz * 0.9), 0.1, W)
    for sz in (-1, 1):
        add_ubox(bm, (0, FRAME_Y, sz * POST_Z), (POST_X * 2 + 0.2, 0.2, 0.2), W)        # cross beams
    for sx in (-1, 1):
        add_ubox(bm, (sx * POST_X, FRAME_Y, 0), (0.2, 0.2, POST_Z * 2 + 0.2), W)        # long beams
    for z in (-1.2, 1.2):
        add_ubox(bm, (0, FRAME_Y + 0.02, z), (POST_X * 2, 0.12, 0.16), W)             # cradle slats
        for sx in (-1, 1):
            add_ubox(bm, (sx * POST_X, FRAME_Y, z), (0.26, 0.26, 0.2), MET)           # slat brackets
    root = mesh_object("Rigging_Frame", bm, coll, [M["Wood_Dark"], M["Metal"]])
    mark_export(root, "Hulls/Rigging_Frame")
    place_component(root, coll, layout)
    return root


def build_rudder_fin(family, layout=(0, 0, 0)):
    """Rudder blade hung on a vertical hinge. Pivot = top of the hinge, so it can swing about Y.
    Skiff mount (0, -1.6, -6.7): blade runs aft to z=-8.15 and down to y=-3.45."""
    M = all_materials()
    coll = component("Rudder_Fin", family)
    bm = bmesh.new()
    blade = [(-0.05, -0.05), (-1.3, -0.15), (-1.45, -0.9), (-1.3, -1.75), (-0.2, -1.85), (-0.05, -1.8)]  # (z, y)
    extrude_profile_x(bm, blade, -0.075, 0.075, 0)
    add_cylinder(bm, U(0, -0.9, 0), 0.07, 2.0, segments=8, axis="Z", mat_index=1)   # hinge post
    for y in (-0.3, -0.9, -1.5):
        add_ubox(bm, (0, y, -0.2), (0.19, 0.12, 0.4), 1)                          # pintle straps
    root = mesh_object("Rudder_Fin", bm, coll, [M["Hull_Paint"], M["Metal"]])
    mark_export(root, "Hulls/Rudder_Fin")
    place_component(root, coll, layout)
    return root


def build(save=True):
    reset_scene()
    fam = collection("HullAddons")
    out = [build_rails_skiff(fam), build_rigging_frame(fam, layout=(8, 0, 0)), build_rudder_fin(fam, layout=(14, 0, 0))]
    if save:
        save_blend("HullAddons")
    return out
