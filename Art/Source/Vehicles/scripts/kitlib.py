"""Shared helpers for the Keel & Crown ship kit (run inside Blender).

Axis convention (settled by the axis test, see Docs/ShipKit.md):
  The bow faces Blender -Y (Blender's "front"), starboard is Blender -X, up is Blender +Z.
  Exported with forward -Z / up Y, Unity imports that as bow +Z, starboard +X, up +Y with a
  zero root rotation and default import settings. So a Unity point (x, y, z) is modelled at
  Blender (-x, -z, y). Helpers below take Unity
  coordinates (`U(x, y, z)`) so numbers can be copied straight from the rig.

Every exportable component is a root object carrying the custom property `kit_export`
(path relative to Assets/_Project/Art/Vehicles/, without extension). `export_all()` writes each
root plus its children to FBX, with the root moved to the world origin for the export, so
components can be laid out side by side in the .blend.
"""
import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
SOURCE_DIR = os.path.join(REPO, "Art", "Source", "Vehicles")
EXPORT_DIR = os.path.join(REPO, "Assets", "_Project", "Art", "Vehicles")
SHOT_DIR = os.path.join(REPO, "Screenshots")


def U(x, y, z):
    """Unity local position -> Blender vector."""
    return Vector((-x, -z, y))


# ---------------------------------------------------------------- materials
# Shared, named by role. sRGB values as they should appear in Unity; Blender gets them linearised.
PALETTE = {
    "Wood_Deck": (0.50, 0.37, 0.24),
    "Wood_Dark": (0.24, 0.17, 0.11),
    "Hull_Paint": (0.30, 0.22, 0.15),
    "Hull_Trim": (0.62, 0.50, 0.34),
    "Metal": (0.33, 0.34, 0.37),
    "Brass": (0.72, 0.56, 0.26),
    "Canvas": (0.86, 0.81, 0.70),
    "Rope": (0.60, 0.50, 0.34),
    "Glow_Arc": (0.45, 0.85, 1.00),
}

# Faction swaps for review renders only (Unity does the real swap): Hull_Paint, Hull_Trim, Canvas.
FACTIONS = {
    "Player": {},
    "Bandit": {"Hull_Paint": (0.20, 0.08, 0.07), "Hull_Trim": (0.15, 0.14, 0.14), "Canvas": (0.55, 0.16, 0.13)},
    "Guard": {"Hull_Paint": (0.10, 0.14, 0.30), "Hull_Trim": (0.85, 0.85, 0.82), "Canvas": (0.92, 0.92, 0.95)},
    "Guild": {"Hull_Paint": (0.22, 0.30, 0.18), "Hull_Trim": (0.45, 0.36, 0.22), "Canvas": (0.72, 0.66, 0.42)},
}


def _lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def mat(name, rgb=None):
    """Get or create a shared role material."""
    m = bpy.data.materials.get(name)
    rgb = rgb or PALETTE[name]
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
    lin = tuple(_lin(c) for c in rgb) + (1.0,)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = lin
        bsdf.inputs["Roughness"].default_value = 0.35 if name in ("Metal", "Brass") else 0.8
        bsdf.inputs["Metallic"].default_value = 0.6 if name in ("Metal", "Brass") else 0.0
        if name == "Glow_Arc":
            bsdf.inputs["Emission Color"].default_value = lin
            bsdf.inputs["Emission Strength"].default_value = 3.0
    m.diffuse_color = lin
    return m


def all_materials():
    return {n: mat(n) for n in PALETTE}


def apply_faction(faction):
    """Recolour the shared materials for a review render."""
    for n, rgb in PALETTE.items():
        mat(n, FACTIONS[faction].get(n, rgb))


# ---------------------------------------------------------------- scene
def reset_scene():
    """Empty the open file in place (keeps the user's window layout)."""
    for coll in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.cameras,
                 bpy.data.lights, bpy.data.curves, bpy.data.images):
        for d in list(coll):
            coll.remove(d)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for lib in list(bpy.data.libraries):
        bpy.data.libraries.remove(lib)
    s = bpy.context.scene
    s.unit_settings.system = "METRIC"
    s.unit_settings.scale_length = 1.0
    all_materials()


def collection(name, parent=None):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        (parent or bpy.context.scene.collection).children.link(c)
    return c


def mesh_object(name, bm, coll, materials, origin=(0, 0, 0)):
    """Turn a bmesh into a flat-shaded object. `materials` is the ordered slot list."""
    me = bpy.data.meshes.new(name)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
    # Unity triangulates n-gons naively; concave ones break, so do it here.
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        # Beauty = polyfill (concave-safe) + edge flips, which also avoids zero-area slivers
        # where seam cuts leave collinear points along an edge.
        bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="BEAUTY")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # Only the slots this mesh uses, so Unity gets no empty submeshes.
    used = sorted({f.material_index for f in bm.faces})
    for f in bm.faces:
        f.material_index = used.index(f.material_index)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    for i in used:
        me.materials.append(materials[i])
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    ob.location = Vector(origin)
    return ob


def empty(name, coll, parent=None, loc=(0, 0, 0), size=0.2):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "ARROWS"
    e.empty_display_size = size
    coll.objects.link(e)
    if parent:
        e.parent = parent
    e.location = Vector(loc)
    return e


def mark_export(ob, rel_path):
    ob["kit_export"] = rel_path


def component(name, family):
    """A collection per component, so the assembly file can instance it by name."""
    return collection(name, family)


def place_component(root, coll, layout_u=(0, 0, 0)):
    """Park a finished component (built at the origin) at a layout spot in its family file.
    instance_offset makes a collection instance show it at the instance's own origin."""
    off = U(*layout_u)
    root.location = off
    coll.instance_offset = off


def lift_ring(ring_u):
    return [U(*p) for p in ring_u]


def mirror_ring(half_u, z=None):
    """Closed section ring from a starboard half (x, y[, z]) listed top to bottom.
    Returns Unity points: starboard top->bottom, then port bottom->top."""
    pts = [(p[0], p[1], p[2] if len(p) > 2 else z) for p in half_u]
    port = [(-x, y, zz) for x, y, zz in reversed(pts)]
    return pts + port


def extrude_profile_x(bm, profile_zy, x0, x1, mat_index=0):
    """Side profile in Unity (z, y), extruded across Unity x0..x1 (keels, fins)."""
    a = [bm.verts.new(U(x0, y, z)) for z, y in profile_zy]
    b = [bm.verts.new(U(x1, y, z)) for z, y in profile_zy]
    faces = [bm.faces.new(a), bm.faces.new(b[::-1])]
    n = len(profile_zy)
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new((a[i], b[i], b[j], a[j])))
    for f in faces:
        f.material_index = mat_index
    return faces


def extrude_outline_y(bm, outline_xz, y0, y1, mat_top=0, mat_side=0, mat_bottom=0):
    """Plan outline in Unity (x, z), extruded between Unity heights y0..y1 (decks, plates)."""
    bot = [bm.verts.new(U(x, y0, z)) for x, z in outline_xz]
    top = [bm.verts.new(U(x, y1, z)) for x, z in outline_xz]
    ft = bm.faces.new(top)
    ft.material_index = mat_top
    fb = bm.faces.new(bot[::-1])
    fb.material_index = mat_bottom
    n = len(outline_xz)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((bot[i], bot[j], top[j], top[i])).material_index = mat_side
    return ft


def lathe_z(bm, profile, segments=10, center_u=(0, 0, 0), mats=None, phase=0.0, caps=True):
    """Revolve a profile of (radius, z) about a Unity Z axis through center_u (barrels, hubs).
    `mats` gives a material index per profile segment (len(profile) - 1), default 0.
    Points with radius 0 close the ends."""
    cx, cy, cz = center_u
    rings = []
    for r, z in profile:
        ring = []
        for i in range(segments):
            a = phase + 2 * math.pi * i / segments
            ring.append(bm.verts.new(U(cx + r * math.cos(a), cy + r * math.sin(a), cz + z)))
        rings.append(ring)
    faces = []
    for k, (a, b) in enumerate(zip(rings, rings[1:])):
        for i in range(segments):
            j = (i + 1) % segments
            f = bm.faces.new((a[i], a[j], b[j], b[i]))
            f.material_index = mats[k] if mats else 0
            faces.append(f)
    if caps and profile[0][0] > 0:
        bm.faces.new(rings[0][::-1]).material_index = mats[0] if mats else 0
    if caps and profile[-1][0] > 0:
        bm.faces.new(rings[-1]).material_index = mats[-1] if mats else 0
    return faces


def ring_z(bm, r_in, r_out, z0, z1, segments, mat_index, center_u=(0, 0, 0), phase=0.0):
    """A closed ring/tube about Unity Z (wheel rims, tyres, bands)."""
    lathe_z(bm, [(r_in, z0), (r_out, z0), (r_out, z1), (r_in, z1), (r_in, z0)], segments,
            center_u, [mat_index] * 4, phase, caps=False)


def lathe_y(bm, profile_ry, segments, mats, center_u=(0, 0, 0), phase=0.5):
    """Revolve (radius, y) about a Unity Y axis through center_u (pedestals, barrels, sacks)."""
    cx, cy, cz = center_u
    rings = []
    for r, y in profile_ry:
        rings.append([bm.verts.new(U(cx + r * math.cos(2 * math.pi * (i + phase) / segments), cy + y,
                                     cz + r * math.sin(2 * math.pi * (i + phase) / segments))) for i in range(segments)])
    for k, (a, b) in enumerate(zip(rings, rings[1:])):
        for i in range(segments):
            j = (i + 1) % segments
            bm.faces.new((a[i], a[j], b[j], b[i])).material_index = mats[k]
    if profile_ry[0][0] > 0:
        bm.faces.new(rings[0]).material_index = mats[0]
    if profile_ry[-1][0] > 0:
        bm.faces.new(rings[-1]).material_index = mats[-1]


def rotate_y(bm, verts, deg, center_u=(0, 0, 0)):
    """Turn verts about a Unity Y axis (Blender Z) by a Unity yaw."""
    bmesh.ops.rotate(bm, verts=verts, cent=U(*center_u), matrix=Matrix.Rotation(-math.radians(deg), 3, "Z"))


def plank_seams(bm, face, xs, width, seam_mat):
    """Cut coplanar seam strips into a flat face at Unity x positions (planks run fore and aft).
    Same plane as the deck, so no z-fighting and no extra height for the NavMesh."""
    geom = [face] + list(face.edges) + list(face.verts)
    for x in xs:
        for cut in (x - width / 2, x + width / 2):
            # Unity x -> Blender -x; plane normal along Blender X.
            res = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(-cut, 0, 0), plane_no=(1, 0, 0))
            geom = [g for g in res["geom"] if isinstance(g, (bmesh.types.BMFace, bmesh.types.BMEdge, bmesh.types.BMVert))]
    for f in {g for g in geom if isinstance(g, bmesh.types.BMFace)}:
        cx = -f.calc_center_median().x
        if any(abs(cx - x) < width / 2 for x in xs):
            f.material_index = seam_mat


# ---------------------------------------------------------------- geometry helpers (Blender space)
def add_box(bm, center, size, mat_index=0, rot_z=0.0):
    """Axis-aligned box (Blender coords), optionally yawed about Blender Z."""
    ret = bmesh.ops.create_cube(bm, size=1.0)
    verts = ret["verts"]
    m = Matrix.Translation(Vector(center)) @ Matrix.Rotation(rot_z, 4, "Z") @ Matrix.Diagonal(Vector(size).to_4d())
    bmesh.ops.transform(bm, matrix=m, verts=verts)
    for f in {f for v in verts for f in v.link_faces}:
        f.material_index = mat_index
    return verts


def add_ubox(bm, center_u, size_u, mat_index=0, yaw_deg=0.0):
    """Box from Unity centre/size (x, y, z). Yaw is a Unity Y rotation in degrees (clockwise from above)."""
    c = U(*center_u)
    s = Vector((size_u[0], size_u[2], size_u[1]))
    return add_box(bm, c, s, mat_index, rot_z=-math.radians(yaw_deg))


def add_prism(bm, outline, z0, z1, mat_index=0):
    """Extrude a closed outline of (x, y) Blender points between heights z0 and z1."""
    bot = [bm.verts.new((x, y, z0)) for x, y in outline]
    top = [bm.verts.new((x, y, z1)) for x, y in outline]
    faces = [bm.faces.new(bot[::-1]), bm.faces.new(top)]
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new((bot[i], bot[j], top[j], top[i])))
    for f in faces:
        f.material_index = mat_index
    return faces


def add_loft(bm, rings, mat_index=0, cap_start=True, cap_end=True):
    """Skin a list of equal-length vertex rings (lists of Blender points) into a closed hull."""
    vr = [[bm.verts.new(p) for p in r] for r in rings]
    faces = []
    n = len(rings[0])
    for a, b in zip(vr, vr[1:]):
        for i in range(n):
            j = (i + 1) % n
            quad = (a[i], a[j], b[j], b[i])
            if len({v.co.to_tuple(5) for v in quad}) >= 3:
                try:
                    faces.append(bm.faces.new(quad))
                except ValueError:
                    pass
    if cap_start:
        faces.append(bm.faces.new(vr[0][::-1]))
    if cap_end:
        faces.append(bm.faces.new(vr[-1]))
    for f in faces:
        f.material_index = mat_index
    bmesh.ops.remove_doubles(bm, verts=[v for r in vr for v in r], dist=1e-4)
    return faces


def add_cylinder(bm, center, radius, depth, segments=8, axis="Z", mat_index=0, radius2=None):
    """Cylinder/cone along a Blender axis."""
    ret = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segments,
                                radius1=radius, radius2=radius if radius2 is None else radius2, depth=depth)
    verts = ret["verts"]
    rot = {"Z": Matrix.Identity(4), "X": Matrix.Rotation(math.pi / 2, 4, "Y"), "Y": Matrix.Rotation(-math.pi / 2, 4, "X")}[axis]
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(center)) @ rot, verts=verts)
    for f in {f for v in verts for f in v.link_faces}:
        f.material_index = mat_index
    return verts


def beam_between(bm, a, b, thickness, mat_index=0, height=None):
    """Square beam between two Blender points (for rails and posts at angles)."""
    a, b = Vector(a), Vector(b)
    d = b - a
    length = d.length
    h = thickness if height is None else height
    ret = bmesh.ops.create_cube(bm, size=1.0)
    verts = ret["verts"]
    rot = d.to_track_quat("Y", "Z").to_matrix().to_4x4()
    m = Matrix.Translation((a + b) / 2) @ rot @ Matrix.Diagonal(Vector((thickness, length, h, 1.0)))
    bmesh.ops.transform(bm, matrix=m, verts=verts)
    for f in {f for v in verts for f in v.link_faces}:
        f.material_index = mat_index
    return verts


# ---------------------------------------------------------------- export
FBX_SETTINGS = dict(
    use_selection=True,
    object_types={"MESH", "EMPTY"},
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    # Blender's own "Apply Transform" mis-converts anything nested 2+ levels deep (a barrel under
    # a yoke): fbx_utils.fbx_object_matrix uses the parent's converted matrix where it needs the
    # unconverted one. export_root() does that bake itself instead, correctly at any depth.
    bake_space_transform=False,
    use_mesh_modifiers=True,
    mesh_smooth_type="FACE",
    use_tspace=False,
    use_custom_props=False,
    add_leaf_bones=False,
    bake_anim=False,
    path_mode="STRIP",
    embed_textures=False,
    colors_type="NONE",
)


def tri_count(ob):
    n = 0
    if ob.type == "MESH":
        n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    return n + sum(tri_count(c) for c in ob.children)


def _axis_matrix():
    from bpy_extras.io_utils import axis_conversion
    return axis_conversion(from_forward="Y", from_up="Z",
                           to_forward=FBX_SETTINGS["axis_forward"], to_up=FBX_SETTINGS["axis_up"]).to_4x4()


def export_root(root):
    """Export a component root and its children with the axis conversion baked in.

    The exporter writes root = G @ local and children = their Blender local matrices, where G is
    the Blender->FBX axis matrix. So for the export only: the root is set to G^-1 (its FBX
    transform becomes identity), every child's local matrix is conjugated into FBX space
    (G L G^-1) and mesh data is rotated by G. World-space geometry is unchanged; everything is
    put back afterwards. No axis-dependent modifiers (mirror, array) on exported meshes."""
    rel = root["kit_export"]
    path = os.path.join(EXPORT_DIR, rel + ".fbx")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    objs, stack = [], [root]
    while stack:
        o = stack.pop()
        objs.append(o)
        stack.extend(o.children)
    saved = {o: o.matrix_basis.copy() for o in objs}
    # Objects tagged kit_name export under that name (Blender names must be unique per file,
    # FBX names only per file): e.g. Carriage_ArcBolt -> Carriage.
    names = {o: o.name for o in objs if "kit_name" in o.keys()}
    meshes = {o.data for o in objs if o.type == "MESH"}
    G = _axis_matrix()
    Gi = G.inverted()
    try:
        for o in names:
            o.name = o["kit_name"]
        for o in objs[1:]:
            o.matrix_local = G @ o.matrix_local @ Gi
        root.matrix_world = Gi
        for me in meshes:
            me.transform(G)
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.hide_set(False)
            o.select_set(True)
        bpy.context.view_layer.objects.active = root
        wins = bpy.context.window_manager.windows
        if wins:
            with bpy.context.temp_override(window=wins[0], scene=bpy.context.scene, view_layer=bpy.context.view_layer):
                bpy.ops.export_scene.fbx(filepath=path, **FBX_SETTINGS)
        else:
            bpy.ops.export_scene.fbx(filepath=path, **FBX_SETTINGS)
    finally:
        for me in meshes:
            me.transform(Gi)
        for o in objs:
            o.matrix_basis = saved[o]
        for o, n in names.items():
            o.name = n
        bpy.context.view_layer.update()
    return {"file": os.path.relpath(path, REPO).replace("\\", "/"), "tris": tri_count(root)}


def export_all():
    roots = [o for o in bpy.data.objects if "kit_export" in o.keys() and o.parent is None]
    return [export_root(r) for r in sorted(roots, key=lambda o: o.name)]


def save_blend(name):
    os.makedirs(SOURCE_DIR, exist_ok=True)
    path = os.path.join(SOURCE_DIR, name + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)
    return path


# ---------------------------------------------------------------- review renders
def setup_render(target=(0, 0, 0), distance=22.0, yaw_deg=35.0, pitch_deg=22.0, lens=50, res=(1280, 800), ortho=None):
    """Camera and lights in a _Render collection (never exported: export uses the selection)."""
    rc = collection("_Render")
    for o in list(rc.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    cam_data = bpy.data.cameras.new("ReviewCam")
    cam_data.lens = lens
    if ortho:
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = ortho
    cam = bpy.data.objects.new("ReviewCam", cam_data)
    rc.objects.link(cam)
    t = Vector(target)
    yaw, pitch = math.radians(yaw_deg), math.radians(pitch_deg)
    # yaw 0 = looking at the ship's starboard side from +X; positive yaw swings toward the bow (+Y).
    off = Vector((math.cos(yaw) * math.cos(pitch), math.sin(yaw) * math.cos(pitch), math.sin(pitch))) * distance
    cam.location = t + off
    cam.rotation_euler = (t - cam.location).to_track_quat("-Z", "Y").to_euler()
    # Key light from above and 40 deg round from the camera, plus a soft fill from the camera.
    for name, energy, dyaw, elev in (("ReviewSun", 3.5, 40, 55), ("ReviewFill", 1.2, -10, 15)):
        ld = bpy.data.lights.new(name, "SUN")
        ld.energy = energy
        lo = bpy.data.objects.new(name, ld)
        a, e = math.radians(yaw_deg + dyaw), math.radians(elev)
        d = Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
        lo.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        rc.objects.link(lo)
    s = bpy.context.scene
    s.camera = cam
    s.render.resolution_x, s.render.resolution_y = res
    s.render.resolution_percentage = 100
    s.render.film_transparent = False
    if s.world is None:
        s.world = bpy.data.worlds.new("World")
    s.world.use_nodes = True
    bg = s.world.node_tree.nodes.get("Background")
    bg.inputs["Color"].default_value = (0.42, 0.55, 0.72, 1.0)
    bg.inputs["Strength"].default_value = 0.9
    s.view_settings.view_transform = "Standard"
    return cam


def render(name):
    path = os.path.join(SHOT_DIR, name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    s = bpy.context.scene
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def render_tile(root_name, faction="Player", yaw_deg=-140, pitch_deg=22, res=(400, 300), zoom=0.85):
    """Render one component alone, framed by its bounds, to Screenshots/tiles/<name>.png."""
    root = bpy.data.objects[root_name]
    keep, stack = set(), [root]
    while stack:
        o = stack.pop()
        keep.add(o.name)
        stack.extend(o.children)
    pts = []
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = o.name not in keep
            if o.name in keep:
                pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    diag = (hi - lo).length
    apply_faction(faction)
    setup_render(target=(lo + hi) / 2, distance=diag * 3, yaw_deg=yaw_deg, pitch_deg=pitch_deg,
                 ortho=diag * zoom, res=res)
    path = render(os.path.join("tiles", root_name))
    apply_faction("Player")
    for o in bpy.data.objects:
        o.hide_render = False
    return path


def compose_sheet(names, cols, out_name, tile=(400, 300)):
    """Tile Screenshots/tiles/<name>.png images into one sheet, row by row from the top."""
    import numpy as np
    w, h = tile
    rows = -(-len(names) // cols)
    sheet = np.ones((rows * h, cols * w, 4), dtype=np.float32)
    for i, n in enumerate(names):
        img = bpy.data.images.load(os.path.join(SHOT_DIR, "tiles", n + ".png"))
        px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        bpy.data.images.remove(img)
        r, c = divmod(i, cols)
        y0 = (rows - 1 - r) * h  # Blender images are bottom-up
        sheet[y0:y0 + h, c * w:(c + 1) * w] = px
    out = bpy.data.images.new(out_name, cols * w, rows * h, alpha=True)
    out.pixels = sheet.ravel().tolist()
    path = os.path.join(SHOT_DIR, out_name + ".png")
    out.filepath_raw = path
    out.file_format = "PNG"
    out.save()
    bpy.data.images.remove(out)
    return path
