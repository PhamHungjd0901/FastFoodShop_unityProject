# Builds the town's low-poly cars and exports one FBX per car to Assets/_Game/Models/Neighborhood/.
# Run: "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --python ArtSource/Neighborhood/create_cars.py
# Each car: an empty root (pivot at the centre of the footprint, on the ground, front towards -Y),
# a Body mesh and four Wheel_* meshes whose pivots sit on the axle so Unity can spin them.
# Paint is its own material slot (Car_Paint) so Unity can recolour one model into several cars.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    HERE = r"G:\CongNgheMoi\PROJECT_CK\FastFoodShop_unityProject\ArtSource\Neighborhood"
PROJECT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "_Game", "Models", "Neighborhood")

# name, preview colour, emission strength. Unity replaces these by name with URP materials.
MATS = [("Car_Paint", (.75, .1, .1), 0), ("Car_Paint2", (.92, .92, .92), 0), ("Car_Glass", (.06, .09, .13), 0),
        ("Car_Trim", (.04, .04, .05), 0), ("Car_Tire", (.02, .02, .02), 0), ("Car_Rim", (.65, .66, .68), 0),
        ("Car_Headlight", (1, .97, .85), 1.5), ("Car_Taillight", (.8, .04, .04), .8), ("Car_Plate", (.95, .95, .9), 0),
        ("Car_LightRed", (1, .05, .05), 3), ("Car_LightBlue", (.05, .2, 1), 3), ("Car_SignLight", (1, .93, .55), 1.5)]
PAINT, PAINT2, GLASS, TRIM, TIRE, RIM, HEAD, TAIL, PLATE, RED, BLUE, SIGN = range(len(MATS))

# Body shapes, built facing +Y (car frame: x right, y forward, z up) and turned to face -Y at the end.
# lower/cabin are side profiles (y, z); windows are (start, end) fractions along the cabin side, front to back.
SHAPES = {
    "Sedan": dict(width=1.80, radius=.34, tyre=.22, axles=(1.40, -1.42),
                  lower=[(-2.25, .30), (2.25, .30), (2.30, .52), (2.22, .76), (1.25, .88), (-1.45, .92), (-2.20, .88), (-2.30, .62)],
                  cabin=[(1.20, .88), (.30, 1.42), (-.85, 1.42), (-1.45, .92)], windows=[(.07, .47), (.53, .93)],
                  head=(2.25, .64), tail=(-2.25, .74), bumper=(2.30, -2.30, .28, .44), grille=(2.29, .50), plate=(-2.29, .50), mirror=(1.08, .98)),
    "Hatchback": dict(width=1.74, radius=.32, tyre=.21, axles=(1.22, -1.22),
                      lower=[(-1.92, .30), (1.95, .30), (2.00, .52), (1.92, .74), (1.05, .86), (-1.80, .92), (-1.97, .62)],
                      cabin=[(1.00, .86), (.20, 1.46), (-1.50, 1.46), (-1.82, .92)], windows=[(.07, .50), (.56, .90)],
                      head=(1.96, .63), tail=(-1.90, .78), bumper=(2.00, -1.98, .28, .44), grille=(1.99, .48), plate=(-1.96, .50), mirror=(.90, .97)),
    "Pickup": dict(width=1.92, radius=.40, tyre=.26, axles=(1.70, -1.65),
                   lower=[(-2.55, .45), (2.55, .45), (2.62, .70), (2.55, 1.00), (1.60, 1.10), (-2.55, 1.10)],
                   cabin=[(1.55, 1.10), (.85, 1.80), (-.30, 1.80), (-.38, 1.10)], windows=[(.10, .90)],
                   head=(2.58, .85), tail=(-2.56, .92), bumper=(2.62, -2.60, .38, .56), grille=(2.62, .72), plate=(-2.57, .70), mirror=(1.32, 1.24)),
}
# name: (shape, extras)
CARS = {"SM_Car_Sedan_01": ("Sedan", ()), "SM_Car_Hatchback_01": ("Hatchback", ()), "SM_Car_Pickup_01": ("Pickup", ("bed",)),
        "SM_Car_Taxi_01": ("Sedan", ("taxi",)), "SM_Car_Police_01": ("Sedan", ("police",))}


def materials():
    out = []
    for name, colour, glow in MATS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (*colour, 1)
        bsdf.inputs["Roughness"].default_value = .15 if name == "Car_Glass" else .5
        if glow:
            bsdf.inputs["Emission Color"].default_value = (*colour, 1)
            bsdf.inputs["Emission Strength"].default_value = glow
        out.append(m)
    return out


class Parts:
    """Collects faces in one bmesh; solids get outward normals, decals face the given direction."""
    def __init__(self, bm=None):
        self.bm = bm or bmesh.new()

    def solid(self, faces):
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)

    def prism(self, profile, x0, x1, mat, top_scale=1.0):
        """Extrudes a side profile (y, z) across x0..x1; top_scale narrows the upper edge (cabin tumblehome)."""
        zmin, zmax = min(p[1] for p in profile), max(p[1] for p in profile)
        cx = (x0 + x1) / 2
        def x_at(x, z):
            t = (z - zmin) / max(zmax - zmin, 1e-6)
            return cx + (x - cx) * (1 + (top_scale - 1) * t)
        left = [self.bm.verts.new((x_at(x0, z), y, z)) for y, z in profile]
        right = [self.bm.verts.new((x_at(x1, z), y, z)) for y, z in profile]
        faces = [self.bm.faces.new(left), self.bm.faces.new(list(reversed(right)))]
        n = len(profile)
        for i in range(n):
            j = (i + 1) % n
            faces.append(self.bm.faces.new((left[i], left[j], right[j], right[i])))
        for f in faces:
            f.material_index = mat
        self.solid(faces)
        return left, right

    def box(self, centre, size, mat):
        m = Matrix.Translation(centre) @ Matrix.Diagonal((*size, 1))
        verts = bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)["verts"]
        faces = list({f for v in verts for f in v.link_faces})
        for f in faces:
            f.material_index = mat
        return faces

    def cylinder(self, centre, radius, length, mat, segments=14, axis="X"):
        rot = Matrix.Rotation(math.radians(90), 4, "Y") if axis == "X" else Matrix.Identity(4)
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=radius,
                                      depth=length, matrix=Matrix.Translation(centre) @ rot)["verts"]
        faces = list({f for v in verts for f in v.link_faces})
        for f in faces:
            f.material_index = mat
        return faces

    def decal(self, points, mat, outward, offset=.004):
        """A flat face lifted off the surface along outward (window, door panel, checker square)."""
        out = Vector(outward).normalized()
        f = self.bm.faces.new([self.bm.verts.new(Vector(p) + out * offset) for p in points])
        f.material_index = mat
        f.normal_update()
        if f.normal.dot(out) < 0:
            f.normal_flip()
        return f

    def text(self, body, size, matrix, mat):
        """Converts a text object to faces; matrix columns are (reading direction, up, outward normal)."""
        curve = bpy.data.curves.new("tmp_text", "FONT")
        curve.body, curve.size, curve.align_x, curve.align_y = body, size, "CENTER", "CENTER"
        curve.extrude, curve.resolution_u = .002, 2
        obj = bpy.data.objects.new("tmp_text", curve)
        bpy.context.scene.collection.objects.link(obj)
        bpy.context.view_layer.update()
        mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        mesh.transform(matrix)
        before = set(self.bm.faces)
        self.bm.from_mesh(mesh)
        for f in set(self.bm.faces) - before:
            f.material_index = mat
        bpy.data.objects.remove(obj)
        bpy.data.curves.remove(curve)
        bpy.data.meshes.remove(mesh)


def bilinear(a, b, c, d, u, v):
    """a-b bottom edge, d-c top edge (a below d); u along the edges, v from bottom to top."""
    bottom, top = a.lerp(b, u), d.lerp(c, u)
    return bottom.lerp(top, v)


def mesh_object(name, bm, mats, parent=None, location=(0, 0, 0)):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = False
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = location
    if parent:
        ob.parent = parent
    return ob


def drop_unused_slots(ob):
    used = {p.material_index for p in ob.data.polygons}
    for i in reversed(range(len(ob.data.materials))):
        if i not in used:
            ob.data.materials.pop(index=i)


def body(name, s, extras, mats):
    w, r = s["width"], s["radius"]
    half = w / 2
    # Lower body with rounded edges and wheel arches cut by booleans (arch liners take the trim colour).
    low = Parts()
    low.prism(s["lower"], -half, half, PAINT)
    lower = mesh_object(name + "_lower", low.bm, mats)
    bevel = lower.modifiers.new("bevel", "BEVEL")
    bevel.width, bevel.segments, bevel.limit_method = .035, 2, "ANGLE"
    cutters = []
    for y in s["axles"]:
        for side in (-1, 1):
            c = Parts()
            c.cylinder(Vector((side * (half - .05), y, r)), r + .06, .5, TRIM, segments=16)
            cutter = mesh_object("cutter", c.bm, mats)
            cutter.hide_render = cutter.hide_viewport = True
            mod = lower.modifiers.new("arch", "BOOLEAN")
            mod.object, mod.operation, mod.solver = cutter, "DIFFERENCE", "EXACT"
            mod.material_mode = "TRANSFER"
            cutters.append(cutter)
    bpy.context.view_layer.update()
    evaluated = bpy.data.meshes.new_from_object(lower.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    for o in cutters + [lower]:
        me = o.data
        bpy.data.objects.remove(o)
        bpy.data.meshes.remove(me)
    bm = bmesh.new()
    bm.from_mesh(evaluated)
    bpy.data.meshes.remove(evaluated)
    # TRANSFER may append the trim material as a new slot; map every face back to our fixed slot order.
    p = Parts(bm)

    # Cabin, sunk a little into the body so the bevel leaves no gap.
    cabin = [(y, z - .03 if i in (0, len(s["cabin"]) - 1) else z) for i, (y, z) in enumerate(s["cabin"])]
    ch = half - .07
    left, right = p.prism(cabin, -ch, ch, PAINT, top_scale=.84)
    bf, tf, tr, br = 0, 1, 2, 3
    for verts, sign in ((right, 1), (left, -1)):
        a, b, c, d = (verts[i].co.copy() for i in (bf, br, tr, tf))
        for u0, u1 in s["windows"]:
            pts = [bilinear(a, b, c, d, u0, .12), bilinear(a, b, c, d, u1, .12), bilinear(a, b, c, d, u1, .9), bilinear(a, b, c, d, u0, .9)]
            p.decal(pts, GLASS, (sign, 0, .15))
    # Windscreen and rear window span the two sides.
    for i0, i1, out in ((bf, tf, (0, 1, .6)), (br, tr, (0, -1, .6))):
        a, b, c, d = left[i0].co, right[i0].co, right[i1].co, left[i1].co
        pts = [bilinear(a, b, c, d, .06, .07), bilinear(a, b, c, d, .94, .07), bilinear(a, b, c, d, .94, .9), bilinear(a, b, c, d, .06, .9)]
        p.decal(pts, GLASS, out)

    # Lights, grille, bumpers, plate, mirrors.
    hy, hz = s["head"]
    ty, tz = s["tail"]
    for side in (-1, 1):
        p.box(Vector((side * (half - .28), hy, hz)), (.36, .08, .12), HEAD)
        p.box(Vector((side * (half - .2), ty, tz)), (.28, .08, .12), TAIL)
        my, mz = s["mirror"]
        p.box(Vector((side * (half + .06), my, mz)), (.12, .07, .09), PAINT)
    fy, ry, bz0, bz1 = s["bumper"]
    for y in (fy, ry):
        p.box(Vector((0, y, (bz0 + bz1) / 2)), (w - .04, .12, bz1 - bz0), RIM if "bed" in extras else TRIM)
    gy, gz = s["grille"]
    p.box(Vector((0, gy, gz)), (w * .45, .06, .12 if "bed" not in extras else .22), TRIM)
    py, pz = s["plate"]
    p.box(Vector((0, py, pz)), (.40, .03, .12), PLATE)

    roof_z = max(z for _, z in s["cabin"])
    roof_y = sum(y for y, z in s["cabin"] if z == roof_z) / 2
    if "bed" in extras:
        # Open load bed: side walls, tailgate, front wall and a dark liner on the floor.
        top = max(z for _, z in s["lower"])
        rear = min(y for y, _ in s["lower"])
        front = min(y for y, _ in s["cabin"]) - .06
        p.box(Vector((half - .04, (rear + front) / 2, top + .14)), (.08, front - rear, .28), PAINT)
        p.box(Vector((-half + .04, (rear + front) / 2, top + .14)), (.08, front - rear, .28), PAINT)
        p.box(Vector((0, rear + .04, top + .14)), (w, .08, .28), PAINT)
        p.box(Vector((0, front - .03, top + .14)), (w, .06, .28), PAINT)
        p.decal([(-half + .08, rear + .08, top), (half - .08, rear + .08, top), (half - .08, front - .06, top), (-half + .08, front - .06, top)], TRIM, (0, 0, 1))
    if "taxi" in extras:
        # Two-row checker band along the shoulder, clear of the arches and the sloping hood.
        size = .045
        y = -2.10
        while y + size <= 1.28:
            for row, z in enumerate((.745, .745 + size)):
                if (round((y + 2.10) / size) + row) % 2 == 0:
                    for side in (-1, 1):
                        x = side * half
                        p.decal([(x, y, z), (x, y + size, z), (x, y + size, z + size), (x, y, z + size)], TRIM, (side, 0, 0), .003)
            y += size
        # Roof sign.
        p.box(Vector((0, roof_y, roof_z + .015)), (.40, .14, .03), TRIM)
        p.box(Vector((0, roof_y, roof_z + .115)), (.56, .16, .17), SIGN)
        for out in (1, -1):
            cols = (Vector((-out, 0, 0)), Vector((0, 0, 1)), Vector((0, out, 0)))
            m = Matrix((cols[0], cols[1], cols[2])).transposed().to_4x4()
            m.translation = Vector((0, roof_y + out * .083, roof_z + .115))
            p.text("TAXI", .12, m, TRIM)
    if "police" in extras:
        # White door panels with lettering, light bar on the roof.
        y0, y1 = s["axles"][1] + r + .07, s["axles"][0] - r - .08
        for side in (-1, 1):
            x = side * half
            p.decal([(x, y0, .40), (x, y1, .40), (x, y1, .84), (x, y0, .84)], PAINT2, (side, 0, 0), .003)
            cols = (Vector((0, side, 0)), Vector((0, 0, 1)), Vector((side, 0, 0)))
            m = Matrix((cols[0], cols[1], cols[2])).transposed().to_4x4()
            m.translation = Vector((x + side * .006, (y0 + y1) / 2, .62))
            p.text("POLICE", .17, m, TRIM)
        p.box(Vector((0, roof_y, roof_z + .025)), (1.10, .22, .05), TRIM)
        p.box(Vector((-.28, roof_y, roof_z + .1)), (.50, .2, .1), RED)
        p.box(Vector((.28, roof_y, roof_z + .1)), (.50, .2, .1), BLUE)

    # Turn to face -Y (rotation, so the winding stays correct).
    bmesh.ops.rotate(p.bm, verts=p.bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi, 3, "Z"))
    return p.bm


def wheel(s, side):
    """A wheel at the origin; side is +1 for the car's right (outer face towards +x in the car frame)."""
    r, t = s["radius"], s["tyre"]
    p = Parts()
    p.cylinder(Vector((0, 0, 0)), r, t, TIRE)
    p.cylinder(Vector((side * (t / 2 + .005), 0, 0)), r * .62, .02, RIM)
    p.cylinder(Vector((side * (t / 2 + .02), 0, 0)), r * .18, .03, TRIM, segments=8)
    bmesh.ops.rotate(p.bm, verts=p.bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi, 3, "Z"))
    return p.bm


def build(name, mats):
    shape, extras = CARS[name]
    s = SHAPES[shape]
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    b = mesh_object(name + "_Body", body(name, s, extras, mats), mats, root)
    # Boolean TRANSFER may have appended duplicate slots; rebuild the slot list by material name.
    names = [m.name for m in mats]
    for poly in b.data.polygons:
        mat = b.data.materials[poly.material_index] if poly.material_index < len(b.data.materials) else None
        poly.material_index = names.index(mat.name.split(".")[0]) if mat else PAINT
    while len(b.data.materials) > len(mats):
        b.data.materials.pop(index=len(b.data.materials) - 1)
    drop_unused_slots(b)
    half = s["width"] / 2 - s["tyre"] / 2
    for label, y in (("F", s["axles"][0]), ("R", s["axles"][1])):
        for side_label, side in (("L", -1), ("R", 1)):
            w = mesh_object(f"{name}_Wheel_{label}{side_label}", wheel(s, side), mats, root,
                            location=(-side * half, -y, s["radius"]))
            drop_unused_slots(w)
    return root


def tris(root):
    total = 0
    for o in root.children:
        o.data.calc_loop_triangles()
        total += len(o.data.loop_triangles)
    return total


def export(root):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    root.select_set(True)
    for c in root.children:
        c.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, root.name + ".fbx"), use_selection=True, object_types={"EMPTY", "MESH"},
                             global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
                             use_mesh_modifiers=True, path_mode="STRIP", embed_textures=False)


def main():
    os.makedirs(OUT, exist_ok=True)
    for o in list(bpy.data.objects):
        if o.type in {"MESH", "EMPTY"} and (o.name.startswith("SM_Car_") or o.name in {"cutter", "tmp_text"}):
            bpy.data.objects.remove(o)
    scene = bpy.context.scene
    scene.unit_settings.system, scene.unit_settings.scale_length = "METRIC", 1.0
    mats = materials()
    for i, name in enumerate(CARS):
        root = build(name, mats)
        export(root)
        print(name, "tris", tris(root))
        # Laid out side by side for viewing; the export above was made at the origin.
        root.location.x = i * 3.0


if __name__ == "__main__":
    main()
