"""Review assembly: links components from the family .blend files and places them at their
Unity mount points, with the old greybox collision boxes as a red wire reference.
Saves Art/Source/Vehicles/Assembly_Skiff.blend. Nothing here is exported.
"""
import bpy
import bmesh
import math
import os
from kitlib import *

# (family blend, component, Unity local position, Unity yaw in degrees)
SKIFF_PARTS = [
    ("Hulls", "Hull_Skiff", (0, 0, 0), 0),
    ("HullAddons", "Rails_Skiff", (0, 0, 0), 0),
    ("HullAddons", "Rigging_Frame", (0, 0, 0), 0),
    ("Weapons", "Weapon_IronCannon", (1.9, 0, 1.0), 90),
    ("Weapons", "Weapon_IronCannon", (-1.9, 0, 1.0), -90),
    ("Lift", "LiftCell_Gas", (1.15, 5.8, 0), 0),
    ("Lift", "LiftCell_Gas", (-1.15, 5.8, 0), 0),
    ("Engines", "Propeller_Standard", (0, -1.2, -8.4), 0),
    ("Engines", "Engine_Nacelle", (0, -1.2, -7.5), 0),
    ("HullAddons", "Rudder_Fin", (0, -1.6, -6.7), 0),
    ("Fittings", "Helm_Pedestal", (0, 0, -5.2), 0),
    ("Fittings", "Helm_Wheel", (0, 1.0, -5.45), 0),
    ("Fittings", "Crate_M", (1.3, 0, 3.6), 12),
    ("Fittings", "Crate_S", (1.1, 0, 2.4), -8),
    ("Fittings", "Crate_L", (-1.2, 0, 3.9), 0),
] + [("Fittings", "RepairPost", p, 0) for p in
     [(-1.6, 0, -1.6), (1.6, 0, -1.6), (-1.6, 0, -0.1), (1.6, 0, -0.1), (-1.5, 0, -6.3), (1.5, 0, -6.3), (0, 0, -2.6)]]

WAGON_PARTS = [
    ("Hulls", "Chassis_Wagon", (0, 0, 0), 0),
    ("HullAddons", "Rails_Skiff", (0, 0, 0), 0),
    ("Lift", "Tilt_Canvas", (1.15, 2.4, 0), 0),
    ("Lift", "Tilt_Canvas", (-1.15, 2.4, 0), 180),
    ("Fittings", "Helm_Pedestal", (0, 0, -5.2), 0),
    ("Fittings", "Helm_Wheel", (0, 1.0, -5.45), 0),
    ("Fittings", "Cargo_Barrels", (1.2, 0, 4.0), 0),
    ("Fittings", "Cargo_Sacks", (-1.2, 0, 3.8), 0),
    ("Fittings", "Banner_Guild", (0, 0, -6.8), 0),
] + [("Fittings", "Wheel_Wagon", (sx * 2.6, -3.0, z), 0 if sx > 0 else 180) for sx in (1, -1) for z in (-4.0, 3.5)]

# Greybox collision boxes from SkiffGreyboxBuilder: (centre, size, yaw).
GREYBOX = [
    ((0, -0.15, -0.5), (5, 0.3, 13), 0),
    ((0, -0.15, 6.0), (3.536, 0.3, 3.536), 45),
    ((0, -1.2, -0.5), (4.6, 1.8, 12.6), 0),
    ((0, -1.2, 5.8), (3.25, 1.8, 3.25), 45),
    ((0, -2.6, -0.5), (2.6, 1.0, 10), 0),
    ((0, -2.6, 4.5), (1.84, 1.0, 1.84), 45),
    ((0, -3.4, -0.5), (0.3, 0.8, 11), 0),
    ((1.9, 0.25, 1.0), (0.8, 0.5, 1.0), 0),     # gun carriages
    ((-1.9, 0.25, 1.0), (0.8, 0.5, 1.0), 0),
    ((0, -1.2, -7.5), (0.8, 0.8, 1.6), 0),      # engine nacelle (greybox visual)
    ((0, -2.5, -7.4), (0.15, 1.8, 1.4), 0),     # rudder fin (greybox visual)
]


def link_part(blend, name, pos_u, yaw_deg, coll):
    path = os.path.join(SOURCE_DIR, blend + ".blend")
    with bpy.data.libraries.load(path, link=True, relative=True) as (src, dst):
        dst.collections = [name]
    inst = bpy.data.objects.new(name, None)
    inst.instance_type = "COLLECTION"
    inst.instance_collection = dst.collections[0]
    inst.location = U(*pos_u)
    inst.rotation_euler = (0, 0, -math.radians(yaw_deg))
    coll.objects.link(inst)
    return inst


def reference_boxes(boxes, coll):
    red = bpy.data.materials.get("_RefWire") or bpy.data.materials.new("_RefWire")
    red.use_nodes = True
    n = red.node_tree.nodes["Principled BSDF"]
    n.inputs["Base Color"].default_value = (1, 0.05, 0.02, 1)
    n.inputs["Emission Color"].default_value = (1, 0.05, 0.02, 1)
    n.inputs["Emission Strength"].default_value = 2.0
    bm = bmesh.new()
    for c, s, yaw in boxes:
        add_ubox(bm, c, s, 0, yaw_deg=yaw)
    me = bpy.data.meshes.new("GreyboxReference")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(red)
    ob = bpy.data.objects.new("GreyboxReference", me)
    coll.objects.link(ob)
    mod = ob.modifiers.new("Wire", "WIREFRAME")
    mod.thickness = 0.03
    return ob


def build(parts=SKIFF_PARTS, name="Assembly_Skiff"):
    reset_scene()
    save_blend(name)  # saved first so library paths can be relative
    ship = collection("Ship")
    ref = collection("_Reference")
    for p in parts:
        link_part(*p, ship)
    reference_boxes(GREYBOX, ref)
    save_blend(name)
    return [o.name for o in ship.objects]


def show_reference(on):
    c = bpy.data.collections.get("_Reference")
    if c:
        c.hide_render = not on
        c.hide_viewport = not on
