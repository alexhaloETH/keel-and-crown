import bmesh
import math
from kitlib import *
from build_weapons import SLOTS, IRON, BRASS, GLOW, harpoon, HARPOON_EYE

IRON_BORE = 0.07
BALL_R = IRON_BORE - 0.005
BALL_RINGS = 6
BOLT = [(0.0, -0.30), (0.03, -0.15), (0.05, 0.08), (0.0, 0.30)]
BOLT_BANDS = (-0.05, 0.06)


def finish(name, bm, family, layout):
    M = all_materials()
    coll = component(name, family)
    root = mesh_object(name, bm, coll, [M[n] for n in SLOTS])
    mark_export(root, "Projectiles/" + name)
    place_component(root, coll, layout)
    return root


def profile_radius(profile, z):
    for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
        if z0 <= z <= z1:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0


def build_iron_ball(family, layout=(0, 0, 0)):
    bm = bmesh.new()
    prof = []
    for i in range(BALL_RINGS + 1):
        a = math.pi * i / BALL_RINGS - math.pi / 2
        prof.append((0.0 if i in (0, BALL_RINGS) else BALL_R * math.cos(a), BALL_R * math.sin(a)))
    lathe_z(bm, prof, 10, mats=[IRON] * BALL_RINGS, phase=math.pi / 10)
    return finish("Projectile_IronBall", bm, family, layout)


def build_arc_bolt(family, layout=(0, 0, 0)):
    bm = bmesh.new()
    lathe_z(bm, BOLT, 4, mats=[GLOW] * (len(BOLT) - 1))
    for z in BOLT_BANDS:
        r = profile_radius(BOLT, z)
        ring_z(bm, r - 0.004, r + 0.01, z - 0.015, z + 0.015, 4, BRASS)
    return finish("Projectile_ArcBolt", bm, family, layout)


def build_harpoon_head(family, layout=(0, 0, 0)):
    bm = bmesh.new()
    harpoon(bm)
    root = finish("Projectile_HarpoonHead", bm, family, layout)
    empty("Tether_HarpoonHead", root.users_collection[0], root, U(0, 0, HARPOON_EYE), size=0.1)["kit_name"] = "Tether"
    return root


def build(save=True):
    reset_scene()
    fam = collection("Projectiles")
    out = [build_iron_ball(fam), build_arc_bolt(fam, (1, 0, 0)), build_harpoon_head(fam, (2, 0, 0))]
    if save:
        save_blend("Projectiles")
    return out
