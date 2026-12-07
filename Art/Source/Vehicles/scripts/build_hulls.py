"""Hulls family: deck + hull body + keel, no fittings. Builds Art/Source/Vehicles/Hulls.blend
and exports Assets/_Project/Art/Vehicles/Hulls/<name>.fbx.

Every sky hull keeps the skiff footprint (SkiffGreyboxBuilder): deck top y=0, 0.3 thick,
beam 5 m, stern z=-7, bow shoulders z=6, bow tip z=8.5. Hull body under it fits the old
collision boxes (main 4.6 x 1.8 at y=-1.2, lower 2.6 x 1.0 at y=-2.6, keel bottom y=-3.8).
"""
import bmesh
from kitlib import *

DECK_OUTLINE = [(-2.5, -7.0), (2.5, -7.0), (2.5, 6.0), (0.0, 8.5), (-2.5, 6.0)]  # Unity (x, z)

# Hull sections: starboard half, deck edge (A) down to the flat bottom (E), Unity (x, y).
SKIFF_STATIONS = [
    (-6.8, [(2.3, -0.3), (2.3, -1.3), (1.95, -1.9), (1.2, -2.4), (0.55, -2.6)]),   # transom
    (-5.6, [(2.3, -0.3), (2.3, -1.4), (1.95, -2.1), (1.3, -2.75), (0.75, -3.1)]),
    (3.2, [(2.3, -0.3), (2.3, -1.4), (1.95, -2.1), (1.3, -2.75), (0.75, -3.1)]),
    (5.2, [(2.25, -0.3), (2.1, -1.4), (1.6, -2.05), (0.95, -2.6), (0.45, -2.9)]),
    (6.9, [(1.45, -0.3), (1.15, -1.35), (0.7, -1.85), (0.35, -2.25), (0.12, -2.45)]),
]
# The stem: every section point meets the centreline, raked back toward the keel.
SKIFF_STEM = [(0.0, -0.3, 8.1), (0.0, -1.35, 7.7), (0.0, -1.85, 7.35), (0.0, -2.25, 7.1), (0.0, -2.45, 7.0)]

SKIFF_KEEL = [(-6.6, -2.55), (-6.6, -3.55), (-6.1, -3.8), (4.8, -3.8), (6.4, -3.1), (7.0, -2.4),
              (6.0, -2.6), (3.2, -3.05), (-5.6, -3.05)]  # Unity (z, y)


PLANK_XS = [i * 0.5 for i in range(-4, 5)]  # seams every 0.5 m across the beam


def deck(bm, outline=DECK_OUTLINE, top=0.0, thick=0.3, m_deck=0, m_edge=1, m_under=2, m_seam=3):
    face = extrude_outline_y(bm, outline, top - thick, top, mat_top=m_deck, mat_side=m_edge, mat_bottom=m_under)
    plank_seams(bm, face, PLANK_XS, 0.03, m_seam)


def hull_loft(bm, stations, stem, mat_index):
    rings = [lift_ring(mirror_ring(half, z)) for z, half in stations]
    rings.append(lift_ring(mirror_ring(stem)))
    add_loft(bm, rings, mat_index, cap_start=True, cap_end=False)


def side_x(half, y):
    """Hull half-breadth at height y for one station (linear between section points)."""
    for (x0, y0), (x1, y1) in zip(half, half[1:]):
        if y1 <= y <= y0:
            t = (y0 - y) / (y0 - y1)
            return x0 + (x1 - x0) * t
    return half[-1][0]


def stem_z(stem, y):
    for (x0, y0, z0), (x1, y1, z1) in zip(stem, stem[1:]):
        if y1 <= y <= y0:
            t = (y0 - y) / (y0 - y1)
            return z0 + (z1 - z0) * t
    return stem[-1][2]


def wale(bm, stations, stem, y_top, y_bot, proud, mat_index, side=1):
    """A trim strip standing proud of the hull side, stern to stem, on one side."""
    rings = []
    y_mid = (y_top + y_bot) / 2
    for z, half in stations:
        x = side_x(half, y_mid)
        ring = [(x + proud, y_top, z), (x + proud, y_bot, z), (x - 0.03, y_bot, z), (x - 0.03, y_top, z)]
        rings.append(ring)
    zt = stem_z(stem, y_mid) - 0.08
    rings.append([(0.05, y_top, zt), (0.05, y_bot, zt), (0.0, y_bot, zt - 0.05), (0.0, y_top, zt - 0.05)])
    if side < 0:
        rings = [[(-x, y, z) for x, y, z in r[::-1]] for r in rings]
    add_loft(bm, [lift_ring(r) for r in rings], mat_index)


def build_hull_skiff(family, layout=(0, 0, 0)):
    M = all_materials()
    coll = component("Hull_Skiff", family)
    bm = bmesh.new()
    # slots: 0 deck, 1 trim, 2 paint, 3 dark wood
    deck(bm, m_deck=0, m_edge=1, m_under=2)
    hull_loft(bm, SKIFF_STATIONS, SKIFF_STEM, 2)
    for side in (1, -1):
        wale(bm, SKIFF_STATIONS, SKIFF_STEM, -0.75, -0.95, 0.06, 1, side)
    extrude_profile_x(bm, SKIFF_KEEL, -0.15, 0.15, 3)
    # Transom board: a trim plate across the stern so the back reads as finished.
    add_ubox(bm, (0, -0.95, -6.84), (4.4, 1.1, 0.08), 1)
    root = mesh_object("Hull_Skiff", bm, coll, [M["Wood_Deck"], M["Hull_Trim"], M["Hull_Paint"], M["Wood_Dark"]])
    mark_export(root, "Hulls/Hull_Skiff")
    place_component(root, coll, layout)
    return root


HULL_SLOTS = ["Wood_Deck", "Hull_Trim", "Hull_Paint", "Wood_Dark", "Metal", "Brass"]
DECK, TRIM, PAINT, DARK, METAL, BRASS = range(6)


def sky_hull(name, family, layout, stations, stem, keel, wales, extras):
    """Same deck as the skiff; identity comes from the sections, keel, wales and extras(bm)."""
    M = all_materials()
    coll = component(name, family)
    bm = bmesh.new()
    deck(bm, m_deck=DECK, m_edge=TRIM, m_under=PAINT, m_seam=DARK)
    hull_loft(bm, stations, stem, PAINT)
    for y0, y1 in wales:
        for side in (1, -1):
            wale(bm, stations, stem, y0, y1, 0.06, TRIM, side)
    extrude_profile_x(bm, keel, -0.15, 0.15, DARK)
    extras(bm)
    root = mesh_object(name, bm, coll, [M[n] for n in HULL_SLOTS])
    mark_export(root, "Hulls/" + name)
    place_component(root, coll, layout)
    return root


# Bandit: lean and sharp. Narrow V below a full-width deck edge, a ram beak under the bow,
# a deep sawtooth keel and bolted-on scrap plates instead of trim.
BANDIT_STATIONS = [
    (-6.8, [(2.3, -0.3), (2.1, -1.1), (1.4, -1.8), (0.7, -2.4), (0.25, -2.7)]),
    (-5.6, [(2.3, -0.3), (2.15, -1.2), (1.5, -2.0), (0.8, -2.7), (0.3, -3.15)]),
    (3.2, [(2.3, -0.3), (2.15, -1.2), (1.5, -2.0), (0.8, -2.7), (0.3, -3.15)]),
    (5.4, [(2.1, -0.3), (1.8, -1.2), (1.1, -1.9), (0.5, -2.5), (0.15, -2.85)]),
    (7.2, [(1.1, -0.3), (0.8, -1.2), (0.45, -1.7), (0.2, -2.1), (0.06, -2.3)]),
]
BANDIT_STEM = [(0.0, -0.3, 8.4), (0.0, -1.2, 8.2), (0.0, -1.7, 7.9), (0.0, -2.1, 7.6), (0.0, -2.3, 7.4)]
BANDIT_KEEL = [(-6.6, -2.4), (-6.6, -3.6), (-5.2, -3.8), (-4.6, -3.5), (-3.0, -3.8), (-2.4, -3.5),
               (-0.6, -3.8), (0.0, -3.5), (1.8, -3.8), (2.4, -3.5), (4.4, -3.8), (6.6, -2.8),
               (7.5, -2.2), (6.8, -2.3), (3.2, -3.1), (-5.6, -3.1)]


def bandit_extras(bm):
    # Ram beak under the bow: an iron wedge past the deck tip.
    extrude_profile_x(bm, [(7.6, -1.0), (9.3, -1.45), (7.6, -1.9), (7.2, -1.45)], -0.12, 0.12, METAL)
    for x, y, z, w, h in ((2.17, -0.8, -3.6, 1.1, 0.7), (2.15, -1.3, 1.4, 0.8, 0.6), (-2.17, -0.9, -1.0, 1.3, 0.8),
                          (-2.12, -1.5, 3.6, 0.7, 0.5), (2.12, -0.7, 4.6, 0.6, 0.5)):
        add_ubox(bm, (x, y, z), (0.06, h, w), METAL)                    # scrap patches
    add_ubox(bm, (0, -0.8, -6.84), (3.4, 0.9, 0.06), METAL)            # stern plate, off-centre bolts
    for sx in (-1, 1):
        beam_between(bm, U(sx * 2.3, -0.3, 6.0), U(sx * 2.7, -0.15, 6.9), 0.08, METAL)  # bow spikes


# Guard: boxy and upright, square bilges, a raised stern board above the rail line,
# double white strakes and a brass crest on the transom.
GUARD_STATIONS = [
    (-6.8, [(2.3, -0.3), (2.3, -1.9), (2.15, -2.3), (1.5, -2.7), (1.0, -2.9)]),
    (-5.6, [(2.3, -0.3), (2.3, -2.0), (2.15, -2.45), (1.45, -2.95), (1.0, -3.1)]),
    (3.2, [(2.3, -0.3), (2.3, -2.0), (2.15, -2.45), (1.45, -2.95), (1.0, -3.1)]),
    (5.4, [(2.2, -0.3), (2.1, -1.9), (1.8, -2.3), (1.1, -2.75), (0.7, -2.9)]),
    (7.0, [(1.35, -0.3), (1.2, -1.8), (0.9, -2.1), (0.5, -2.4), (0.25, -2.5)]),
]
GUARD_STEM = [(0.0, -0.3, 8.1), (0.0, -1.8, 7.8), (0.0, -2.1, 7.5), (0.0, -2.4, 7.25), (0.0, -2.5, 7.1)]


def guard_extras(bm):
    add_ubox(bm, (0, -1.2, -6.85), (4.5, 1.6, 0.08), TRIM)             # transom board
    # Raised stern trim: a board standing behind the stern rail, off the walkable deck.
    extrude_outline_y(bm, [(-2.5, -7.18), (2.5, -7.18), (2.5, -7.02), (-2.5, -7.02)], -0.3, 1.25, TRIM, TRIM, TRIM)
    add_ubox(bm, (0, 1.3, -7.1), (5.1, 0.1, 0.26), PAINT)              # its cap
    for sx in (-1, 1):
        add_ubox(bm, (sx * 2.5, 0.5, -7.1), (0.2, 1.7, 0.26), PAINT)   # corner posts
    add_ubox(bm, (0, -1.1, -6.91), (0.7, 0.7, 0.06), BRASS)            # crest


# Trader: fat-bellied. Sides bulge out to the deck edge, a round deep belly, a blunt bow,
# two heavy strakes and cargo doors in the flanks.
TRADER_STATIONS = [
    (-6.8, [(2.3, -0.3), (2.4, -1.2), (2.2, -2.1), (1.6, -2.7), (0.9, -2.9)]),
    (-5.4, [(2.3, -0.3), (2.47, -1.2), (2.38, -2.15), (1.85, -2.85), (1.15, -3.15)]),
    (3.0, [(2.3, -0.3), (2.47, -1.2), (2.38, -2.15), (1.85, -2.85), (1.15, -3.15)]),
    (5.2, [(2.25, -0.3), (2.25, -1.2), (2.0, -2.1), (1.4, -2.7), (0.8, -2.95)]),
    (6.7, [(1.6, -0.3), (1.5, -1.2), (1.2, -1.9), (0.75, -2.4), (0.35, -2.6)]),
]
TRADER_STEM = [(0.0, -0.3, 7.8), (0.0, -1.2, 7.7), (0.0, -1.9, 7.4), (0.0, -2.4, 7.1), (0.0, -2.6, 6.9)]


def trader_extras(bm):
    add_ubox(bm, (0, -1.0, -6.84), (4.5, 1.2, 0.08), TRIM)             # transom board
    for sx in (-1, 1):
        for z in (-3.0, 1.6):
            add_ubox(bm, (sx * 2.47, -0.95, z), (0.06, 0.75, 1.3), DARK)   # cargo doors
            add_ubox(bm, (sx * 2.5, -0.95, z), (0.03, 0.08, 1.4), METAL)   # door bar


def build_hull_bandit(family, layout):
    return sky_hull("Hull_Bandit", family, layout, BANDIT_STATIONS, BANDIT_STEM, BANDIT_KEEL, [], bandit_extras)


def build_hull_guard(family, layout):
    return sky_hull("Hull_Guard", family, layout, GUARD_STATIONS, GUARD_STEM, SKIFF_KEEL,
                    [(-0.7, -0.9), (-1.45, -1.6)], guard_extras)


def build_hull_trader(family, layout):
    return sky_hull("Hull_Trader", family, layout, TRADER_STATIONS, TRADER_STEM, SKIFF_KEEL,
                    [(-0.65, -0.85), (-1.75, -1.95)], trader_extras)


def build_chassis_wagon(family, layout):
    """Cart bed for the ground units: same deck (4 m above the ground), a shallow bed, a timber
    frame and two axles at y=-3.0 (z=-4 and 3.5) for Wheel_Wagon at x=+-2.6. Tow pole forward."""
    M = all_materials()
    coll = component("Chassis_Wagon", family)
    bm = bmesh.new()
    deck(bm, m_deck=DECK, m_edge=TRIM, m_under=PAINT, m_seam=DARK)
    bed = [(-2.3, -6.9), (2.3, -6.9), (2.3, 5.9), (0.0, 8.1), (-2.3, 5.9)]
    extrude_outline_y(bm, bed, -1.0, -0.3, PAINT, PAINT, PAINT)        # bed box
    for sx in (-1, 1):
        add_ubox(bm, (sx * 2.33, -0.65, -0.5), (0.06, 0.3, 12.6), TRIM)  # side board
        add_ubox(bm, (sx * 1.2, -1.2, -0.4), (0.22, 0.4, 13.0), DARK)    # frame rails
    for z in (-6.2, -1.0, 2.0, 5.4):
        add_ubox(bm, (0, -1.2, z), (2.6, 0.3, 0.2), DARK)               # cross members
    for z in (-4.0, 3.5):
        add_ubox(bm, (0, -3.0, z), (5.0, 0.16, 0.16), METAL)             # axle
        for sx in (-1, 1):
            add_ubox(bm, (sx * 1.2, -1.55, z), (0.3, 0.3, 0.9), METAL)   # spring block
            beam_between(bm, U(sx * 1.2, -1.7, z - 0.35), U(sx * 1.9, -3.0, z), 0.14, DARK)
            beam_between(bm, U(sx * 1.2, -1.7, z + 0.35), U(sx * 1.9, -3.0, z), 0.14, DARK)
            add_ubox(bm, (sx * 2.3, -3.0, z), (0.24, 0.3, 0.3), METAL)   # axle end boss
    beam_between(bm, U(0, -1.2, 5.6), U(0, -1.6, 9.0), 0.16, DARK)     # tow pole
    add_ubox(bm, (0, -1.6, 9.0), (0.5, 0.1, 0.1), METAL)                # yoke bar
    root = mesh_object("Chassis_Wagon", bm, coll, [M[n] for n in HULL_SLOTS])
    mark_export(root, "Hulls/Chassis_Wagon")
    place_component(root, coll, layout)
    return root


def build(save=True):
    reset_scene()
    fam = collection("Hulls")
    out = [build_hull_skiff(fam), build_hull_bandit(fam, (12, 0, 0)), build_hull_guard(fam, (24, 0, 0)),
           build_hull_trader(fam, (36, 0, 0)), build_chassis_wagon(fam, (48, 0, 0))]
    if save:
        save_blend("Hulls")
    return out
