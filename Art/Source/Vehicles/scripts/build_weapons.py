"""Weapons family: one FBX per weapon, three moving pieces plus a muzzle point.

Weapon space (Unity): the gun points +Z, origin = carriage base centre on the deck.
  Weapon_<Name>            empty root at the base
    Carriage               static, pivot at its base (0, 0, 0)
    Yoke                   traverse pivot (0, 0.75, 0): turns about Y
      Barrel               trunnion pivot = the yoke's origin: tilts about X, +Z out
        Muzzle             empty at the barrel tip (0, 0, 1.55)

On the skiff rig (Gun_Port / Gun_Starboard stations, yawed outboard) the pieces go:
Carriage under Mount at (0, -0.75, 0); Yoke under Traverse at (0, 0, 0) (or its meshes);
Barrel under Recoil at (0, 0, 0); Muzzle = the rig's Muzzle (0, 0, 1.55).
Rig limits the shapes must clear: traverse +-60, elevation -15..+20, recoil 0.35 m back.
Footprint: carriage within 1.0 across the barrel x 0.8 along it x 0.5 tall (the rig collider).
"""
import bmesh
import math
from kitlib import *

PIVOT_Y = 0.75
MUZZLE_Z = 1.55
SLOTS = ["Wood_Dark", "Metal", "Brass", "Glow_Arc", "Rope"]
WOOD, IRON, BRASS, GLOW, ROPE = range(5)


def carriage(bm, pedestal_mat, ring_mat):
    """Timber deck platform with bolts, a turned pedestal and a race ring (all weapons share it)."""
    add_ubox(bm, (0, 0.06, 0), (1.0, 0.12, 0.8), WOOD)
    for sx in (-1, 1):
        for sz in (-1, 1):
            add_ubox(bm, (sx * 0.42, 0.135, sz * 0.32), (0.08, 0.03, 0.08), IRON)
    lathe_y(bm, [(0.36, 0.12), (0.36, 0.16), (0.30, 0.22), (0.27, 0.38), (0.33, 0.40), (0.33, 0.45), (0.0, 0.45)], 8,
            mats=[pedestal_mat] * 4 + [ring_mat] * 2)


def yoke(bm, cheek_mat, grips=True):
    """Turntable and two cheeks holding the trunnions. Built in yoke space (pivot at the origin)."""
    lathe_y(bm, [(0.0, -0.30), (0.34, -0.30), (0.34, -0.255), (0.0, -0.255)], 8, mats=[IRON] * 3)
    cheek = [(-0.30, -0.255), (0.26, -0.255), (0.26, -0.06), (0.14, 0.06), (-0.10, 0.06), (-0.20, -0.04), (-0.30, -0.04)]
    for sx in (-1, 1):
        extrude_profile_x(bm, cheek, sx * 0.17, sx * 0.25, cheek_mat)
        add_ubox(bm, (sx * 0.21, 0.08, 0.02), (0.11, 0.04, 0.18), IRON)            # trunnion cap
        if grips:
            beam_between(bm, U(sx * 0.21, -0.14, -0.28), U(sx * 0.24, -0.06, -0.62), 0.05, IRON)
            add_ubox(bm, (sx * 0.24, -0.06, -0.64), (0.07, 0.07, 0.07), WOOD)


def trunnions(bm):
    add_cylinder(bm, U(0, 0, 0), 0.06, 0.5, segments=8, axis="X", mat_index=IRON)


def assemble(name, family, layout, carriage_fn, yoke_fn, barrel_fn):
    M = all_materials()
    mats = [M[n] for n in SLOTS]
    coll = component(name, family)
    root = empty(name, coll, size=0.4)
    mark_export(root, "Weapons/" + name)
    parts = {}
    for piece, fn, parent, loc in (("Carriage", carriage_fn, root, (0, 0, 0)), ("Yoke", yoke_fn, root, (0, PIVOT_Y, 0)),
                                   ("Barrel", barrel_fn, "Yoke", (0, 0, 0))):
        bm = bmesh.new()
        fn(bm)
        ob = mesh_object(f"{piece}_{name.split('_')[1]}", bm, coll, mats)
        ob["kit_name"] = piece  # exported as plain Carriage / Yoke / Barrel
        ob.parent = parts.get(parent, root) if isinstance(parent, str) else parent
        ob.location = U(*loc)
        parts[piece] = ob
    empty(f"Muzzle_{name.split('_')[1]}", coll, parts["Barrel"], U(0, 0, MUZZLE_Z), size=0.15)["kit_name"] = "Muzzle"
    root.location = U(*layout)
    coll.instance_offset = U(*layout)
    return root


# ---------------------------------------------------------------- Iron cannon
def iron_barrel(bm):
    prof = [(0.0, -0.44), (0.05, -0.43), (0.06, -0.39), (0.035, -0.35), (0.11, -0.33), (0.15, -0.30),
            (0.15, -0.24), (0.145, 0.20), (0.155, 0.22), (0.155, 0.27), (0.13, 0.29), (0.115, 1.30),
            (0.14, 1.36), (0.15, 1.44), (0.14, 1.50), (0.07, 1.50), (0.07, 1.30), (0.0, 1.30)]
    mats = [IRON] * (len(prof) - 1)
    for i in (5, 8, 13):   # base ring, reinforce ring, muzzle lip
        mats[i] = BRASS
    lathe_z(bm, prof, 10, mats=mats, phase=math.pi / 10)
    trunnions(bm)


def build_iron_cannon(family, layout=(0, 0, 0)):
    return assemble("Weapon_IronCannon", family, layout,
                    lambda bm: carriage(bm, IRON, BRASS), lambda bm: yoke(bm, WOOD), iron_barrel)


# ---------------------------------------------------------------- Arc bolt
def arc_barrel(bm):
    """Two iron prongs with brass coils, fed by a glowing crystal in the breech housing."""
    lathe_z(bm, [(0.0, -0.36), (0.13, -0.36), (0.16, -0.25), (0.16, 0.10), (0.11, 0.18), (0.0, 0.18)], 8,
            mats=[IRON] * 5, phase=math.pi / 8)
    lathe_z(bm, [(0.0, -0.62), (0.10, -0.48), (0.0, -0.34)], 4, mats=[GLOW] * 2)      # crystal
    for sx in (-1, 1):
        add_ubox(bm, (sx * 0.085, 0, 0.8), (0.06, 0.1, 1.3), IRON)                   # prong
        add_ubox(bm, (sx * 0.085, 0, 1.48), (0.08, 0.12, 0.06), GLOW)                 # tip emitter
    for z in (0.45, 0.8, 1.15):
        ring_z(bm, 0.11, 0.17, z - 0.04, z + 0.04, 8, BRASS, phase=math.pi / 8)       # coils
    trunnions(bm)


def arc_yoke(bm):
    yoke(bm, IRON)
    for sx in (-1, 1):
        lathe_z(bm, [(0.0, -0.05), (0.05, 0.0), (0.0, 0.05)], 4, center_u=(sx * 0.21, -0.15, 0.12), mats=[GLOW] * 2)


def build_arc_bolt(family, layout=(0, 0, 0)):
    return assemble("Weapon_ArcBolt", family, layout,
                    lambda bm: carriage(bm, IRON, GLOW), arc_yoke, arc_barrel)


# ---------------------------------------------------------------- Tether harpoon
HARPOON_Z = 1.31
HARPOON_EYE = -0.06


def harpoon(bm):
    lathe_z(bm, [(0.0, -0.31), (0.035, -0.31), (0.035, 0.09), (0.0, 0.09)], 6, mats=[WOOD] * 3)     # shaft
    lathe_z(bm, [(0.035, 0.07), (0.12, 0.05), (0.05, 0.15), (0.0, 0.31)], 4, mats=[IRON] * 3)       # barbed head
    ring_z(bm, 0.035, 0.07, -0.09, -0.03, 6, ROPE)                                                   # rope eye


def harpoon_barrel(bm):
    """Launcher tube; the loaded harpoon is its Harpoon child."""
    lathe_z(bm, [(0.0, -0.40), (0.10, -0.40), (0.13, -0.30), (0.12, 1.05), (0.13, 1.10), (0.13, 1.18),
                 (0.06, 1.18), (0.06, 1.0), (0.0, 1.0)], 8, mats=[IRON] * 8, phase=math.pi / 8)
    trunnions(bm)


def harpoon_yoke(bm):
    """Yoke with the winch drum on the starboard cheek; it turns with the gun."""
    yoke(bm, WOOD, grips=False)
    verts = []
    bm_drum = bmesh.new()
    lathe_z(bm_drum, [(0.0, -0.11), (0.17, -0.11), (0.17, -0.08), (0.12, -0.08), (0.12, 0.08), (0.17, 0.08),
                      (0.17, 0.11), (0.0, 0.11)], 8, mats=[WOOD] * 7)
    ring_z(bm_drum, 0.11, 0.15, -0.075, 0.075, 8, ROPE)                                          # wound rope
    add_ubox(bm_drum, (0, 0.0, -0.15), (0.04, 0.04, 0.1), IRON)                                    # axle stub
    add_ubox(bm_drum, (0, -0.1, -0.2), (0.04, 0.24, 0.04), IRON)                                   # crank
    add_ubox(bm_drum, (0, -0.22, -0.25), (0.05, 0.05, 0.1), WOOD)                                  # handle
    # Drum axis along X, beside the starboard cheek, low and aft of the trunnion.
    bmesh.ops.rotate(bm_drum, verts=bm_drum.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Z"))
    bmesh.ops.translate(bm_drum, verts=bm_drum.verts, vec=U(0.40, -0.12, -0.12))
    me = bpy.data.meshes.new("_drum")
    bm_drum.to_mesh(me)
    bm_drum.free()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)


def build_tether_harpoon(family, layout=(0, 0, 0)):
    root = assemble("Weapon_TetherHarpoon", family, layout,
                    lambda bm: carriage(bm, WOOD, IRON), harpoon_yoke, harpoon_barrel)
    M = all_materials()
    coll = root.users_collection[0]
    bm = bmesh.new()
    harpoon(bm)
    ob = mesh_object("Harpoon_TetherHarpoon", bm, coll, [M[n] for n in SLOTS])
    ob["kit_name"] = "Harpoon"
    ob.parent = bpy.data.objects["Barrel_TetherHarpoon"]
    ob.location = U(0, 0, HARPOON_Z)
    empty("Tether_TetherHarpoon", coll, ob, U(0, 0, HARPOON_EYE), size=0.1)["kit_name"] = "Tether"
    return root


def build(save=True):
    reset_scene()
    fam = collection("Weapons")
    out = [build_iron_cannon(fam), build_arc_bolt(fam, (3, 0, 0)), build_tether_harpoon(fam, (6, 0, 0))]
    if save:
        save_blend("Weapons")
    return out
