import math
import os
import bpy
import bmesh
from mathutils import Vector
from kitlib import (U, all_materials, reset_scene, collection, component, empty, mark_export, place_component,
                    lift_ring, mirror_ring, extrude_profile_x, extrude_outline_y, plank_seams, add_box, add_ubox,
                    add_loft, beam_between, export_root, save_blend, SOURCE_DIR)
from build_hulls import wale

SLOTS = ["Wood_Deck", "Hull_Trim", "Hull_Paint", "Wood_Dark", "Metal", "Brass"]
DECK, TRIM, PAINT, DARK, METAL, BRASS = range(6)
PORT_HALF = 0.45


def ubox(b, lo, hi, m):
    c = [(p + q) / 2 for p, q in zip(lo, hi)]
    s = [abs(q - p) for p, q in zip(lo, hi)]
    return add_ubox(b, c, s, m)


def wall(b, lo, hi, out_u, m_out=PAINT, m_in=DECK, m_edge=TRIM):
    verts = ubox(b, lo, hi, m_in)
    n = U(*out_u).normalized()
    for f in {f for v in verts for f in v.link_faces}:
        f.normal_update()
        d = f.normal.dot(n)
        f.material_index = m_out if d > 0.9 else (m_in if d < -0.9 else m_edge)


def ported_wall(x_in, x_out, y0, y1, sill, top, z0, z1, ports):
    lo_x, hi_x = sorted((x_in, x_out))
    out = [((lo_x, y0, z0), (hi_x, sill, z1)), ((lo_x, top, z0), (hi_x, y1, z1))]
    zs = [z0] + [v for zc in ports for v in (zc - PORT_HALF, zc + PORT_HALF)] + [z1]
    for a, c in zip(zs[::2], zs[1::2]):
        out.append(((lo_x, sill, a), (hi_x, top, c)))
    return out


def inset_segments(pts, t):
    n = len(pts)
    cx = sum(p[0] for p in pts) / n
    cz = sum(p[1] for p in pts) / n
    for i in range(n):
        a, b = Vector(pts[i]), Vector(pts[(i + 1) % n])
        d = (b - a).normalized()
        nrm = Vector((-d.y, d.x))
        if nrm.dot(Vector((cx, cz)) - (a + b) / 2) < 0:
            nrm = -nrm
        yield a - d * t / 2 + nrm * t / 2, b + d * t / 2 + nrm * t / 2


class Mesh:
    def __init__(self):
        self.bm = bmesh.new()

    def part(self, build, recalc=True):
        b = bmesh.new()
        build(b)
        if recalc:
            bmesh.ops.recalc_face_normals(b, faces=b.faces)
        me = bpy.data.meshes.new("_part")
        b.to_mesh(me)
        b.free()
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)

    def box(self, lo, hi, m):
        self.part(lambda b: ubox(b, lo, hi, m))

    def wall(self, lo, hi, out_u, m_out=PAINT, m_in=DECK, m_edge=TRIM):
        self.part(lambda b: wall(b, lo, hi, out_u, m_out, m_in, m_edge))

    def beam(self, a_u, b_u, thickness, m, height=None):
        self.part(lambda b: beam_between(b, U(*a_u), U(*b_u), thickness, m, height))

    def slab(self, outline, y0, y1, seams, m_top=DECK, m_side=TRIM, m_under=DARK):
        self.part(lambda b: plank_seams(b, extrude_outline_y(b, outline, y0, y1, m_top, m_side, m_under), seams, 0.03, DARK))

    def finish(self, name, coll):
        bm = self.bm
        ngons = [f for f in bm.faces if len(f.verts) > 4]
        if ngons:
            bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="BEAUTY")
        used = sorted({f.material_index for f in bm.faces})
        for f in bm.faces:
            f.material_index = used.index(f.material_index)
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        for p in me.polygons:
            p.use_smooth = False
        mats = all_materials()
        for i in used:
            me.materials.append(mats[SLOTS[i]])
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        return ob


class Helpers:
    def __init__(self, tag):
        self.tag = tag
        self.cols = []
        self.marks = []

    def col(self, name, lo, hi):
        c = [(p + q) / 2 for p, q in zip(lo, hi)]
        s = [abs(q - p) for p, q in zip(lo, hi)]
        self.cols.append((name, U(*c), Vector((s[0], s[2], s[1])), None))

    def col_beam(self, name, a_u, b_u, width, height, top_on_line=False):
        a, b = U(*a_u), U(*b_u)
        d = b - a
        q = d.to_track_quat("Y", "Z")
        c = (a + b) / 2
        if top_on_line:
            c = c - (q @ Vector((0, 0, 1))) * height / 2
        self.cols.append((name, c, Vector((width, d.length, height)), q))

    def mark(self, name, pos_u, yaw=0.0):
        self.marks.append((name, pos_u, yaw))

    def attach(self, root, coll):
        b = bmesh.new()
        add_box(b, (0, 0, 0), (1, 1, 1), 0)
        unit = bpy.data.meshes.new(f"{self.tag}_COL_Unit")
        b.to_mesh(unit)
        b.free()
        for name, c, size, q in self.cols:
            full = f"{self.tag}_COL_{name}"
            ob = bpy.data.objects.new(full, unit)
            coll.objects.link(ob)
            ob.parent = root
            ob.location = c
            ob.scale = size
            if q is not None:
                ob.rotation_mode = "QUATERNION"
                ob.rotation_quaternion = q
            ob.display_type = "WIRE"
            ob.hide_render = True
            ob["kit_name"] = f"COL_{name}"
        for name, pos_u, yaw in self.marks:
            e = empty(f"{self.tag}_Mark_{name}", coll, parent=root, loc=U(*pos_u), size=0.4)
            e.rotation_euler = (0.0, 0.0, -math.radians(yaw))
            e["kit_name"] = f"Mark_{name}"


def gun_port_trim(m, s, x_out, zc, sill, top):
    xa, xb = sorted((s * x_out, s * (x_out + 0.05)))
    w = PORT_HALF + 0.08
    m.box((xa, top, zc - w), (xb, top + 0.08, zc + w), TRIM)
    m.box((xa, sill - 0.08, zc - w), (xb, sill, zc + w), TRIM)
    m.box((xa, sill, zc - w), (xb, top, zc - PORT_HALF), TRIM)
    m.box((xa, sill, zc + PORT_HALF), (xb, top, zc + w), TRIM)
    hinge_x = x_out + 0.08
    open_deg = 70.0
    a = (s * hinge_x, top + 0.06, zc)
    b = (s * (hinge_x + 0.85 * math.sin(math.radians(open_deg))), top + 0.06 - 0.85 * math.cos(math.radians(open_deg)), zc)
    m.beam(a, b, 1.0, DARK, height=0.06)


def stair(m, half, y0, y1, zb, zt, steps=10):
    rise = (y1 - y0) / steps
    run = (zt - zb) / steps
    for k in range(1, steps):
        far = zb + (k + 0.5) * run if k < steps - 1 else zt
        za, zc = sorted((zb + (k - 0.5) * run, far))
        y = y0 + k * rise
        m.box((-half, y - 0.06, za), (half, y, zc), DECK)
    for sx in (-1, 1):
        x = sx * (half + 0.04)
        m.beam((x, y0 - 0.12, zb), (x, y1 - 0.12, zt), 0.08, DARK, height=0.3)


def hatch_rail(m, h, half, y, z_open, z_closed):
    x = half + 0.05
    za, zc = sorted((z_open, z_closed))
    for sx in (-1, 1):
        for z in (za, (za + zc) / 2, zc):
            m.box((sx * x - 0.04, y, z - 0.04), (sx * x + 0.04, y + 1.0, z + 0.04), DARK)
        for ry in (0.5, 0.94):
            m.box((sx * x - 0.03, y + ry, za - 0.04), (sx * x + 0.03, y + ry + 0.06, zc + 0.04), TRIM)
    for ry in (0.5, 0.94):
        m.box((-x - 0.04, y + ry, z_closed - 0.03), (x + 0.04, y + ry + 0.06, z_closed + 0.03), TRIM)
    for sx in (-1, 1):
        h.col(f"HatchRail_{'Port' if sx < 0 else 'Starboard'}", (sx * x - 0.05, y, za), (sx * x + 0.05, y + 1.0, zc))
    h.col("HatchRail_End", (-x - 0.05, y, z_closed - 0.05), (x + 0.05, y + 1.0, z_closed + 0.05))


GS_DECK = [(-3.0, -8.3), (3.0, -8.3), (3.0, 6.0), (2.6, 7.4), (1.4, 9.0), (0.0, 10.0), (-1.4, 9.0), (-2.6, 7.4), (-3.0, 6.0)]
GS_MID = [(3.0, -0.3), (3.0, -3.1), (2.6, -3.9), (1.8, -4.4), (0.9, -4.7)]
GS_STATIONS = [
    (-8.3, [(3.0, -0.3), (3.0, -3.1), (2.55, -3.8), (1.7, -4.25), (0.85, -4.5)]),
    (-8.0, GS_MID),
    (6.0, GS_MID),
    (7.4, [(2.6, -0.3), (2.55, -3.0), (2.1, -3.75), (1.4, -4.2), (0.65, -4.45)]),
    (9.0, [(1.4, -0.3), (1.25, -2.6), (0.95, -3.2), (0.55, -3.6), (0.2, -3.8)]),
]
GS_STEM = [(0.0, -0.3, 10.0), (0.0, -2.6, 9.65), (0.0, -3.2, 9.4), (0.0, -3.6, 9.15), (0.0, -3.8, 8.95)]
GS_KEEL = [(-8.35, -3.9), (-8.35, -4.7), (-7.8, -5.0), (5.6, -5.0), (7.8, -4.4), (9.35, -3.45),
           (8.5, -3.75), (6.0, -4.4), (-7.0, -4.6)]
GS_SEAMS = [i * 0.5 for i in range(-5, 6)]
GS_ROOM = (-8.0, 6.0)
GS_IN, GS_OUT = 2.75, 3.0
GS_FLOOR, GS_CEIL = -2.7, -0.3
GS_SILL, GS_TOP = -2.3, -1.5
GS_PORTS = (-5.2, -1.6)
GS_HATCH = (0.75, 2.2, 5.2)
GS_STAIR = (0.6, 1.6, 5.2)
GS_ADDONS = [
    ("HullAddons", "Rigging_Frame", (0.0, 0.0, 0.0)),
    ("HullAddons", "Rudder_Fin", (0.0, -3.6, -8.4)),
    ("Engines", "Engine_Nacelle", (0.0, -2.3, -8.96)),
    ("Engines", "Propeller_Standard", (0.0, -2.3, -9.86)),
]
GS_ENGINE = (0.0, -2.1, -10.54)


def build_gunship(family):
    coll = component("Hull_Gunship", family)
    m = Mesh()
    h = Helpers("Gunship")
    z0, z1 = GS_ROOM

    def hull(b):
        rings = [lift_ring(mirror_ring(half, z)) for z, half in GS_STATIONS] + [lift_ring(mirror_ring(GS_STEM))]
        add_loft(b, rings, PAINT, cap_start=True, cap_end=False)
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        cut = []
        for f in b.faces:
            c = f.calc_center_median()
            x, y, z = -c.x, c.z, -c.y
            band = abs(abs(x) - GS_OUT) < 1e-3 and y > -3.11
            top = abs(y - GS_CEIL) < 1e-3
            if z0 < z < z1 and (band or top):
                cut.append(f)
        bmesh.ops.delete(b, geom=cut, context="FACES")

    m.part(hull, recalc=False)
    for side in (1, -1):
        m.part(lambda b, s=side: wale(b, GS_STATIONS, GS_STEM, -0.55, -0.75, 0.06, TRIM, s))
        m.part(lambda b, s=side: wale(b, GS_STATIONS, GS_STEM, -2.45, -2.65, 0.06, TRIM, s))
    m.part(lambda b: extrude_profile_x(b, GS_KEEL, -0.15, 0.15, DARK))

    hx, hz0, hz1 = GS_HATCH
    top_pieces = [
        [(-3.0, -8.3), (3.0, -8.3), (3.0, hz0), (-3.0, hz0)],
        [(-3.0, hz0), (-hx, hz0), (-hx, hz1), (-3.0, hz1)],
        [(hx, hz0), (3.0, hz0), (3.0, hz1), (hx, hz1)],
        [(-3.0, hz1), (3.0, hz1), (3.0, 6.0), (2.6, 7.4), (1.4, 9.0), (0.0, 10.0), (-1.4, 9.0), (-2.6, 7.4), (-3.0, 6.0)],
    ]
    for outline in top_pieces:
        m.slab(outline, GS_CEIL, 0.0, GS_SEAMS)
    m.slab([(-GS_IN, z0), (GS_IN, z0), (GS_IN, z1), (-GS_IN, z1)], GS_FLOOR - 0.2, GS_FLOOR, GS_SEAMS, m_side=DARK)

    for s in (1, -1):
        for lo, hi in ported_wall(s * GS_IN, s * GS_OUT, -3.1, GS_CEIL, GS_SILL, GS_TOP, z0, z1, GS_PORTS):
            m.wall(lo, hi, (s, 0, 0))
        for zc in GS_PORTS:
            gun_port_trim(m, s, GS_OUT, zc, GS_SILL, GS_TOP)
    m.wall((-GS_IN, GS_FLOOR, -8.25), (GS_IN, GS_CEIL, z0), (0, 0, -1))
    m.wall((-GS_IN, GS_FLOOR, z1), (GS_IN, GS_CEIL, z1 + 0.25), (0, 0, 1))
    for z in (-7.0, -5.0, -3.0, -1.0, 1.0, 5.6):
        m.box((-GS_IN, GS_CEIL - 0.2, z - 0.1), (GS_IN, GS_CEIL, z + 0.1), DARK)

    m.box((-2.9, -2.9, -8.36), (2.9, -0.4, -8.3), TRIM)
    for x in (-1.4, 0.0, 1.4):
        m.box((x - 0.4, -1.55, -8.4), (x + 0.4, -0.85, -8.36), BRASS)
        m.box((x - 0.3, -1.45, -8.41), (x + 0.3, -0.95, -8.39), DARK)

    for a, b in inset_segments(GS_DECK, 0.15):
        m.beam((a.x, 0.35, a.y), (b.x, 0.35, b.y), 0.15, PAINT, height=0.7)
        m.beam((a.x, 0.74, a.y), (b.x, 0.74, b.y), 0.21, TRIM, height=0.08)

    stair_half, sb, st = GS_STAIR
    stair(m, stair_half, GS_FLOOR, 0.0, sb, st)
    hatch_rail(m, h, hx, 0.0, hz1, hz0)

    h.col("Deck_Aft", (-3.0, GS_CEIL, -8.3), (3.0, 0.0, hz0))
    h.col("Deck_HatchPort", (-3.0, GS_CEIL, hz0), (-hx, 0.0, hz1))
    h.col("Deck_HatchStarboard", (hx, GS_CEIL, hz0), (3.0, 0.0, hz1))
    h.col("Deck_Fore", (-3.0, GS_CEIL, hz1), (3.0, 0.0, z1))
    h.col("Bow_A", (-2.8, -3.9, z1), (2.8, 0.0, 7.4))
    h.col("Bow_B", (-1.8, -3.6, 7.4), (1.8, 0.0, 8.6))
    h.col("Bow_C", (-0.9, -3.2, 8.6), (0.9, 0.0, 9.6))
    h.col("GunFloor", (-GS_IN, GS_FLOOR - 0.2, z0), (GS_IN, GS_FLOOR, z1))
    h.col("SternWall", (-GS_OUT, -3.1, -8.3), (GS_OUT, GS_CEIL, z0))
    h.col("Bilge", (-2.6, -4.8, -8.3), (2.6, GS_FLOOR - 0.2, z1))
    for s, side in ((-1, "Port"), (1, "Starboard")):
        for i, (lo, hi) in enumerate(ported_wall(s * GS_IN, s * GS_OUT, -3.1, GS_CEIL, GS_SILL, GS_TOP, z0, z1, GS_PORTS)):
            h.col(f"Wall_{side}_{i}", lo, hi)
    for i, (a, b) in enumerate(inset_segments(GS_DECK, 0.15)):
        h.col_beam(f"Bulwark_{i}", (a.x, 0.39, a.y), (b.x, 0.39, b.y), 0.15, 0.78)
    h.col_beam("Stair", (0.0, GS_FLOOR, sb), (0.0, 0.0, st), 2 * stair_half, 0.2, top_on_line=True)

    h.mark("Helm", (0.0, 0.0, -6.6))
    h.mark("Sail", (0.0, 0.0, 6.8))
    h.mark("Engine", GS_ENGINE)
    h.mark("LiftCellPort", (-1.15, 5.8, 0.0))
    h.mark("LiftCellStarboard", (1.15, 5.8, 0.0))
    for zc, tag in zip(GS_PORTS, ("Aft", "Fore")):
        h.mark(f"Gun_Port{tag}", (-1.5, GS_FLOOR, zc), -90.0)
        h.mark(f"Gun_Starboard{tag}", (1.5, GS_FLOOR, zc), 90.0)
    h.mark("Stair_Bottom", (0.0, GS_FLOOR, sb))
    h.mark("Stair_Top", (0.0, 0.0, st))

    root = m.finish("Hull_Gunship", coll)
    h.attach(root, coll)
    mark_export(root, "Hulls/Hull_Gunship")
    return root


WW_OUT, WW_IN = 2.6, 2.4
WW_AFT, WW_FORE = -4.9, 5.6
WW_CEIL, WW_ROOF = 2.6, 2.85
WW_SILL, WW_TOP = 0.4, 1.2
WW_PORTS = (-3.0, -0.6)
WW_DOOR = (0.6, 2.1)
WW_HATCH = (0.75, 0.8, 3.6)
WW_STAIR = (0.6, 4.4, 0.8)
WW_SEAMS = [i * 0.5 for i in range(-4, 5)]
WW_LAYOUT = (12.0, 0.0, 0.0)


def build_war_wagon(family):
    coll = component("Cabin_WarWagon", family)
    m = Mesh()
    h = Helpers("WarWagon")
    t = WW_OUT - WW_IN
    dx, dh = WW_DOOR

    for s, side in ((-1, "Port"), (1, "Starboard")):
        for i, (lo, hi) in enumerate(ported_wall(s * WW_IN, s * WW_OUT, 0.0, WW_CEIL, WW_SILL, WW_TOP, WW_AFT, WW_FORE, WW_PORTS)):
            m.wall(lo, hi, (s, 0, 0))
            h.col(f"Wall_{side}_{i}", lo, hi)
        for zc in WW_PORTS:
            gun_port_trim(m, s, WW_OUT, zc, WW_SILL, WW_TOP)
    front = ((-WW_IN, 0.0, WW_FORE - t), (WW_IN, WW_CEIL, WW_FORE))
    rear = [((-WW_IN, 0.0, WW_AFT), (-dx, WW_CEIL, WW_AFT + t)),
            ((dx, 0.0, WW_AFT), (WW_IN, WW_CEIL, WW_AFT + t)),
            ((-dx, dh, WW_AFT), (dx, WW_CEIL, WW_AFT + t))]
    m.wall(*front, (0, 0, 1))
    h.col("Wall_Front", *front)
    for i, (lo, hi) in enumerate(rear):
        m.wall(lo, hi, (0, 0, -1))
        h.col(f"Wall_Rear_{i}", lo, hi)

    hx, hz0, hz1 = WW_HATCH
    roof = [
        [(-WW_OUT, WW_AFT), (WW_OUT, WW_AFT), (WW_OUT, hz0), (-WW_OUT, hz0)],
        [(-WW_OUT, hz0), (-hx, hz0), (-hx, hz1), (-WW_OUT, hz1)],
        [(hx, hz0), (WW_OUT, hz0), (WW_OUT, hz1), (hx, hz1)],
        [(-WW_OUT, hz1), (WW_OUT, hz1), (WW_OUT, WW_FORE), (-WW_OUT, WW_FORE)],
    ]
    for i, outline in enumerate(roof):
        m.slab(outline, WW_CEIL, WW_ROOF, WW_SEAMS)
        xs = [p[0] for p in outline]
        zs = [p[1] for p in outline]
        h.col(f"Roof_{i}", (min(xs), WW_CEIL, min(zs)), (max(xs), WW_ROOF, max(zs)))
    rect = [(-WW_OUT, WW_AFT), (WW_OUT, WW_AFT), (WW_OUT, WW_FORE), (-WW_OUT, WW_FORE)]
    for i, (a, b) in enumerate(inset_segments(rect, 0.15)):
        m.beam((a.x, WW_ROOF + 0.4, a.y), (b.x, WW_ROOF + 0.4, b.y), 0.15, PAINT, height=0.8)
        m.beam((a.x, WW_ROOF + 0.84, a.y), (b.x, WW_ROOF + 0.84, b.y), 0.21, METAL, height=0.08)
        h.col_beam(f"Parapet_{i}", (a.x, WW_ROOF + 0.44, a.y), (b.x, WW_ROOF + 0.44, b.y), 0.15, 0.88)

    for x in (-WW_OUT + 0.05, WW_OUT - 0.05):
        for z in (WW_AFT + 0.05, WW_FORE - 0.05):
            m.box((x - 0.15, 0.0, z - 0.15), (x + 0.15, WW_ROOF + 0.9, z + 0.15), DARK)
    for y0 in (0.1, 2.3):
        for s in (1, -1):
            xa, xb = sorted((s * WW_OUT, s * (WW_OUT + 0.04)))
            m.box((xa, y0, WW_AFT), (xb, y0 + 0.15, WW_FORE), METAL)
        m.box((-WW_OUT, y0, WW_FORE), (WW_OUT, y0 + 0.15, WW_FORE + 0.04), METAL)
    m.box((-WW_OUT, 2.3, WW_AFT - 0.04), (WW_OUT, 2.45, WW_AFT), METAL)
    for s in (1, -1):
        xa, xb = sorted((s * (dx + 0.08), s * WW_OUT))
        m.box((xa, 0.1, WW_AFT - 0.04), (xb, 0.25, WW_AFT), METAL)
        xa, xb = sorted((s * dx, s * (dx + 0.08)))
        m.box((xa, 0.0, WW_AFT - 0.05), (xb, dh + 0.08, WW_AFT), TRIM)
    m.box((-dx - 0.08, dh, WW_AFT - 0.05), (dx + 0.08, dh + 0.08, WW_AFT), TRIM)
    m.box((dx + 0.1, 0.02, WW_AFT - 0.11), (dx + 1.25, dh - 0.05, WW_AFT - 0.05), DARK)
    for z in (-3.8, -1.8, 0.2, 4.6):
        m.box((-WW_IN, WW_CEIL - 0.2, z - 0.1), (WW_IN, WW_CEIL, z + 0.1), DARK)

    stair_half, sb, st = WW_STAIR
    stair(m, stair_half, 0.0, WW_ROOF, sb, st)
    h.col_beam("Stair", (0.0, 0.0, sb), (0.0, WW_ROOF, st), 2 * stair_half, 0.2, top_on_line=True)
    hatch_rail(m, h, hx, WW_ROOF, hz0, hz1)

    h.mark("Helm", (0.0, WW_ROOF, 4.6))
    for zc, tag in zip(WW_PORTS, ("Aft", "Fore")):
        h.mark(f"Gun_Port{tag}", (-1.15, 0.0, zc), -90.0)
        h.mark(f"Gun_Starboard{tag}", (1.15, 0.0, zc), 90.0)
    h.mark("Stair_Bottom", (0.0, 0.0, sb), 180.0)
    h.mark("Stair_Top", (0.0, WW_ROOF, st), 180.0)

    root = m.finish("Cabin_WarWagon", coll)
    h.attach(root, coll)
    mark_export(root, "Hulls/Cabin_WarWagon")
    place_component(root, coll, WW_LAYOUT)
    return root


def link_collection(blend, name):
    with bpy.data.libraries.load(os.path.join(SOURCE_DIR, blend), link=True) as (src, dst):
        dst.collections = [name] if name in src.collections else []
    return dst.collections[0] if dst.collections else None


def references():
    ref = collection("_Ref")
    cannon = link_collection("Weapons.blend", "Weapon_IronCannon")
    helm = link_collection("Fittings.blend", "Helm_Pedestal")
    wheel = link_collection("Fittings.blend", "Wheel_Wagon")
    chassis = link_collection("Hulls.blend", "Chassis_Wagon")

    def put(src, name, pos_u, yaw=0.0):
        if src is None:
            return
        o = bpy.data.objects.new(name, None)
        o.instance_type = "COLLECTION"
        o.instance_collection = src
        ref.objects.link(o)
        o.location = U(*pos_u)
        o.rotation_euler = (0.0, 0.0, -math.radians(yaw))

    for zc, tag in zip(GS_PORTS, ("Aft", "Fore")):
        put(cannon, f"Ref_Gunship_CannonPort{tag}", (-1.5, GS_FLOOR, zc), -90.0)
        put(cannon, f"Ref_Gunship_CannonStarboard{tag}", (1.5, GS_FLOOR, zc), 90.0)
    put(helm, "Ref_Gunship_Helm", (0.0, 0.0, -6.6))
    for blend, name, pos in GS_ADDONS:
        put(link_collection(blend + ".blend", name), f"Ref_Gunship_{name}", pos)
    cell = link_collection("Lift.blend", "LiftCell_Gas")
    for x in (-1.15, 1.15):
        put(cell, f"Ref_Gunship_LiftCell_{x}", (x, 5.8, 0.0))
    ox = WW_LAYOUT[0]
    put(chassis, "Ref_WarWagon_Chassis", (ox, 0.0, 0.0))
    for x in (-2.6, 2.6):
        for z in (-4.0, 3.5):
            put(wheel, f"Ref_WarWagon_Wheel_{x}_{z}", (ox + x, -3.0, z), 180.0 if x < 0 else 0.0)
    for zc, tag in zip(WW_PORTS, ("Aft", "Fore")):
        put(cannon, f"Ref_WarWagon_CannonPort{tag}", (ox - 1.15, 0.0, zc), -90.0)
        put(cannon, f"Ref_WarWagon_CannonStarboard{tag}", (ox + 1.15, 0.0, zc), 90.0)
    put(helm, "Ref_WarWagon_Helm", (ox, WW_ROOF, 4.6))


def build(save=True, export=True):
    reset_scene()
    fam = collection("TwoDeck")
    roots = [build_gunship(fam), build_war_wagon(fam)]
    references()
    bpy.context.view_layer.update()
    out = []
    for r in roots:
        kids = list(r.children)
        out.append({
            "root": r.name,
            "tris": sum(len(p.vertices) - 2 for p in r.data.polygons),
            "cols": sum(1 for k in kids if k.name.split("_")[1] == "COL"),
            "marks": sum(1 for k in kids if k.type == "EMPTY"),
            "slots": [s.material.name for s in r.material_slots],
        })
    if export:
        for r in roots:
            out.append(export_root(r))
    if save:
        out.append(save_blend("TwoDeck"))
    return out
