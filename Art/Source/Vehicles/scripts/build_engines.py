"""Engines family: Propeller_Standard (later Engine_Nacelle, Propeller_Racing, Engine_Arcane).
Builds Engines.blend, exports to Assets/_Project/Art/Vehicles/Engines/.

Propellers: pivot exactly on the hub, spin axis Z, blades in the XY plane, spinner nose aft (-Z):
the skiff's prop is a pusher behind the stern. Skiff mounts at (0, -1.2, -8.4). Span 3 m.
"""
import bmesh
import math
from mathutils import Vector
from kitlib import *


def blade_section(theta, r, chord, thick, pitch_deg, z_off=0.0):  # z_off sweeps the blade aft
    """A blade cross-section (4 Unity points) at radius r along direction theta, twisted by pitch."""
    d = Vector((math.cos(theta), math.sin(theta), 0.0))
    c = Vector((-math.sin(theta), math.cos(theta), 0.0))
    p = math.radians(pitch_deg)
    chord_v = c * math.cos(p) + Vector((0, 0, 1)) * math.sin(p)
    thick_v = -c * math.sin(p) + Vector((0, 0, 1)) * math.cos(p)
    o = d * r + Vector((0, 0, z_off))
    h, t = chord_v * (chord / 2), thick_v * (thick / 2)
    return [tuple(o + h + t), tuple(o - h + t), tuple(o - h - t), tuple(o + h - t)]


def propeller(bm, blades, sections, tip_from, m_blade, m_tip, phase=0.0):
    """sections: (radius, chord, thickness, pitch). Sections from `tip_from` outward get m_tip."""
    for k in range(blades):
        theta = phase + 2 * math.pi * k / blades
        rings = [blade_section(theta, *s) for s in sections]
        split = next(i for i, s in enumerate(sections) if s[0] >= tip_from)
        add_loft(bm, [lift_ring(r) for r in rings[:split + 1]], m_blade, cap_start=True, cap_end=False)
        add_loft(bm, [lift_ring(r) for r in rings[split:]], m_tip, cap_start=False, cap_end=True)


STANDARD_BLADES = [  # radius, chord, thickness, pitch: a broad wooden airscrew
    (0.10, 0.12, 0.07, 38), (0.45, 0.30, 0.06, 26), (1.05, 0.26, 0.04, 16),
    (1.32, 0.20, 0.03, 12), (1.50, 0.10, 0.02, 10)]


STANDARD_HUB = [(0.0, 0.12), (0.17, 0.12), (0.21, 0.04), (0.21, -0.08), (0.17, -0.14), (0.10, -0.30), (0.0, -0.38)]
STANDARD_SNAPS = [(3 * math.pi / 4, 0.75, 0.0), (7 * math.pi / 4, 1.15, 0.12)]


def build_propeller_standard(family, layout=(0, 0, 0)):
    M = all_materials()
    coll = component("Propeller_Standard", family)
    bm = bmesh.new()
    # Hub and spinner, nose aft (-Z); the front face meets the nacelle's shaft.
    lathe_z(bm, STANDARD_HUB, 10, mats=[0, 0, 0, 0, 2, 2])
    propeller(bm, 4, STANDARD_BLADES, 1.32, 1, 2, phase=math.pi / 4)
    root = mesh_object("Propeller_Standard", bm, coll, [M["Metal"], M["Wood_Dark"], M["Brass"]])
    mark_export(root, "Engines/Propeller_Standard")
    place_component(root, coll, layout)
    return root


def blade_at(r):
    for a, b in zip(STANDARD_BLADES, STANDARD_BLADES[1:]):
        if a[0] <= r <= b[0]:
            t = (r - a[0]) / (b[0] - a[0])
            return tuple(p + (q - p) * t for p, q in zip(a, b))
    return STANDARD_BLADES[-1]


def snapped_blade(bm, theta, r_break, bend, mat):
    secs = [s for s in STANDARD_BLADES if s[0] < r_break] + [blade_at(r_break)]
    rings = [blade_section(theta, r, chord, thick, pitch, -bend * max(0.0, (r - 0.45) / (r_break - 0.45)) ** 2)
             for r, chord, thick, pitch in secs]
    r, chord, thick, pitch = secs[-1]
    rings.append(blade_section(theta + 0.04, r + 0.08, chord * 0.35, thick * 0.6, pitch, -bend * 1.1))
    add_loft(bm, [lift_ring(rg) for rg in rings], mat)


def build_propeller_standard_broken(family, layout=(0, 0, 0)):
    M = all_materials()
    coll = component("Propeller_Standard_Broken", family)
    bm = bmesh.new()
    lathe_z(bm, STANDARD_HUB, 10, mats=[0, 0, 0, 0, 2, 2])
    propeller(bm, 2, STANDARD_BLADES, 1.32, 1, 2, phase=math.pi / 4)
    for theta, r_break, bend in STANDARD_SNAPS:
        snapped_blade(bm, theta, r_break, bend, 1)
    root = mesh_object("Propeller_Standard_Broken", bm, coll, [M["Metal"], M["Wood_Dark"], M["Brass"]])
    mark_export(root, "Engines/Propeller_Standard_Broken")
    place_component(root, coll, layout)
    return root


RACING_BLADES = [  # radius, chord, thickness, pitch, sweep: three slim swept metal blades
    (0.10, 0.10, 0.06, 45, 0.0), (0.45, 0.20, 0.045, 32, -0.02), (1.05, 0.17, 0.03, 22, -0.07),
    (1.35, 0.12, 0.02, 18, -0.11), (1.50, 0.05, 0.015, 16, -0.14)]


def build_propeller_racing(family, layout=(0, 0, 0)):
    """Same mount and span as the standard prop: three slim swept blades and a long spinner."""
    M = all_materials()
    coll = component("Propeller_Racing", family)
    bm = bmesh.new()
    lathe_z(bm, [(0.0, 0.12), (0.15, 0.12), (0.18, 0.02), (0.17, -0.12), (0.12, -0.32), (0.06, -0.5),
                 (0.0, -0.58)], 10, mats=[0, 0, 0, 2, 2, 2])
    propeller(bm, 3, RACING_BLADES, 1.35, 0, 2, phase=math.pi / 2)
    root = mesh_object("Propeller_Racing", bm, coll, [M["Metal"], M["Wood_Dark"], M["Brass"]])
    mark_export(root, "Engines/Propeller_Racing")
    place_component(root, coll, layout)
    return root


def build_engine_nacelle(family, layout=(0, 0, 0)):
    """Engine pod bolted to the transom. Pivot at its centre; skiff mount (0, -1.2, -7.5).
    Fore end (z=+0.8) meets the transom, aft shaft collar (z=-0.85) meets the propeller hub."""
    M = all_materials()
    coll = component("Engine_Nacelle", family)
    bm = bmesh.new()
    ph = math.pi / 8
    lathe_z(bm, [(0.0, -0.85), (0.1, -0.85), (0.1, -0.78), (0.3, -0.72), (0.4, -0.55), (0.42, 0.5),
                 (0.38, 0.8), (0.0, 0.8)], 8, mats=[0] * 7, phase=ph)
    for z in (-0.5, 0.25):
        ring_z(bm, 0.4, 0.45, z - 0.05, z + 0.05, 8, 1, phase=ph)                 # brass bands
    for sx in (-1, 1):                                                              # exhaust stacks
        beam_between(bm, U(sx * 0.3, 0.2, 0.1), U(sx * 0.62, 0.55, -0.35), 0.1, 0)
        add_ubox(bm, (sx * 0.64, 0.57, -0.38), (0.14, 0.06, 0.14), 1)
    add_ubox(bm, (0, 0.42, 0.45), (0.3, 0.1, 0.5), 0)                             # top mounting plate
    root = mesh_object("Engine_Nacelle", bm, coll, [M["Metal"], M["Brass"]])
    mark_export(root, "Engines/Engine_Nacelle")
    place_component(root, coll, layout)
    return root


def build_engine_arcane(family, layout=(0, 0, 0)):
    """Magic drive: replaces nacelle and propeller in the same slot (pivot = the nacelle's,
    (0, -1.2, -7.5)). A child "Ring" (pivot at its own centre, z=-0.75) spins about Z like a prop."""
    M = all_materials()
    coll = component("Engine_Arcane", family)
    bm = bmesh.new()
    lathe_z(bm, [(0.0, -0.3), (0.3, -0.3), (0.4, -0.1), (0.4, 0.55), (0.34, 0.8), (0.0, 0.8)], 8,
            mats=[0, 1, 0, 0, 0], phase=math.pi / 8)
    lathe_z(bm, [(0.0, -0.25), (0.22, -0.55), (0.18, -1.0), (0.0, -1.25)], 6, mats=[2, 2, 2])  # crystal core
    for sx in (-1, 1):
        add_ubox(bm, (sx * 0.38, 0, 0.2), (0.08, 0.5, 0.5), 1)                  # rune plates
    root = mesh_object("Engine_Arcane", bm, coll, [M["Metal"], M["Brass"], M["Glow_Arc"]])
    bm = bmesh.new()
    ring_z(bm, 0.5, 0.6, -0.05, 0.05, 12, 0)
    ring_z(bm, 0.38, 0.44, -0.04, 0.04, 12, 0, phase=0.3)
    for k in range(3):
        a = 2 * math.pi * k / 3
        add_ubox(bm, (0.55 * math.cos(a), 0.55 * math.sin(a), 0), (0.12, 0.12, 0.14), 1)  # glow studs
    ring = mesh_object("Ring_Arcane", bm, coll, [M["Brass"], M["Glow_Arc"]])
    ring["kit_name"] = "Ring"
    ring.parent = root
    ring.location = U(0, 0, -0.75)
    mark_export(root, "Engines/Engine_Arcane")
    place_component(root, coll, layout)
    return root


def build(save=True):
    reset_scene()
    fam = collection("Engines")
    out = [build_propeller_standard(fam), build_propeller_racing(fam, (4, 0, 0)), build_engine_nacelle(fam, (8, 0, 0)),
           build_engine_arcane(fam, (11, 0, 0)), build_propeller_standard_broken(fam, (15, 0, 0))]
    if save:
        save_blend("Engines")
    return out
