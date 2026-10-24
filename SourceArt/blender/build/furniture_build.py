"""Build the prologue furniture in Blender, headless and reproducible.

    blender -b --factory-startup --python furniture_build.py -- --root D:/GameDev/YellowBrickRoad

References are the approved prop sheets ART-030 to ART-039 (stove, dish cupboard, table, chair,
Dorothy's bed, Henry and Em's bed, washstand, bucket, oil lamp). Every piece is its own object
with its origin at the floor contact point, authored in Unity coordinates (x right, y up,
z forward, front facing -z) like house_build.py, at real-world scale in metres.
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

COLORS = {
    "M_Iron": (0.30, 0.22, 0.18),
    "M_Brass": (0.62, 0.48, 0.24),
    "M_WoodLight": (0.62, 0.45, 0.29),
    "M_WoodDark": (0.42, 0.31, 0.22),
    "M_PaintBlue": (0.47, 0.54, 0.56),
    "M_Tin": (0.62, 0.62, 0.60),
    "M_Enamel": (0.86, 0.85, 0.80),
    "M_Quilt": (0.70, 0.52, 0.45),
    "M_QuiltGray": (0.48, 0.48, 0.50),
    "M_Linen": (0.86, 0.82, 0.74),
    "M_Glass": (0.70, 0.75, 0.75),
}


def U(x, y, z):
    """Unity position -> Blender position (FBX export with -Z forward / Y up flips x and z)."""
    return Vector((-x, -z, y))


class Piece:
    """Collects primitives into one mesh object; faces carry a material slot."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.bm.faces.layers.int.new("grain")    # before any geometry: adding a layer later drops face refs
        self.materials = []

    def _slot(self, material):
        if material not in self.materials:
            self.materials.append(material)
        return self.materials.index(material)

    def _place(self, verts, center, rot_x=0.0, rot_z=0.0):
        if rot_x:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(rot_x, 3, "X"), verts=verts)
        if rot_z:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(rot_z, 3, "Y"), verts=verts)
        bmesh.ops.translate(self.bm, vec=U(*center), verts=verts)

    def _tag(self, verts, material):
        index = self._slot(material)
        vset = set(verts)
        faces = [f for f in self.bm.faces if all(v in vset for v in f.verts)]
        for f in faces:
            f.material_index = index
        return faces

    def _grain(self, faces, axis):
        """Wood grain (texture u) runs along this Blender-space direction on these faces."""
        layer = self.bm.faces.layers.int["grain"]
        g = max(range(3), key=lambda i: abs(axis[i]))
        for f in faces:
            f[layer] = g + 1

    def _bevel(self, faces, size):
        """Softens a box's edges, like hand-planed old wood; tiny parts stay crisp."""
        offset = min(0.012, 0.2 * min(size))
        if offset < 0.003:
            return
        edges = list({e for f in faces for e in f.edges})
        bmesh.ops.bevel(self.bm, geom=edges, offset=offset, segments=1, profile=0.5, affect="EDGES",
                        clamp_overlap=True, material=-1)

    def box(self, center, size, material, rot_x=0.0, rot_z=0.0, bevel=True):
        sx, sy, sz = size
        verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        bmesh.ops.scale(self.bm, vec=Vector((sx, sz, sy)), verts=verts)
        self._place(verts, center, rot_x, rot_z)
        faces = self._tag(verts, material)
        # Long axis of the box (Blender axes: x <- sx, y <- sz, z <- sy), turned with it.
        long_axis = max(((sx, Vector((1, 0, 0))), (sz, Vector((0, 1, 0))), (sy, Vector((0, 0, 1)))), key=lambda a: a[0])[1]
        if rot_x:
            long_axis = Matrix.Rotation(rot_x, 3, "X") @ long_axis
        if rot_z:
            long_axis = Matrix.Rotation(rot_z, 3, "Y") @ long_axis
        # Grain first: the bevel replaces these faces, and its new faces inherit the layer.
        self._grain(faces, long_axis)
        if bevel:
            self._bevel(faces, size)

    def cylinder(self, center, radius, height, material, segments=12, radius_top=None, axis="y"):
        """Upright cylinder (axis y) or lying along x / z; radius_top makes a cone/taper."""
        r2 = radius if radius_top is None else radius_top
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=r2, depth=height)["verts"]
        if axis == "x":
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"), verts=verts)
        elif axis == "z":
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=verts)
        self._place(verts, center)
        faces = self._tag(verts, material)
        self._grain(faces, Vector((1, 0, 0)) if axis == "x" else Vector((0, 1, 0)) if axis == "z" else Vector((0, 0, 1)))

    def arch(self, center, radius, thickness, material, segments=12):
        """A half-disc standing in the x-y plane (facing -z/+z), its flat side down at `center`:
        a cupboard crest, an arched headboard."""
        cx, cy, cz = center
        front, back = [], []
        for i in range(segments + 1):
            a = math.pi * i / segments
            x, y = cx + math.cos(a) * radius, cy + math.sin(a) * radius
            front.append(self.bm.verts.new(U(x, y, cz - thickness / 2)))
            back.append(self.bm.verts.new(U(x, y, cz + thickness / 2)))
        faces = [self.bm.faces.new(front), self.bm.faces.new(list(reversed(back)))]
        for i in range(segments):
            faces.append(self.bm.faces.new((front[i], back[i], back[i + 1], front[i + 1])))
        faces.append(self.bm.faces.new((front[-1], back[-1], back[0], front[0])))
        index = self._slot(material)
        for f in faces:
            f.material_index = index
        self._grain(faces, Vector((1, 0, 0)))

    def turned(self, center, profile, material, segments=12):
        """A turned (lathe) part standing upright: `profile` is [(height above center[1], radius), ...]
        from bottom to top, like a washstand leg or a bed finial."""
        x, y, z = center
        for (h0, r0), (h1, r1) in zip(profile, profile[1:]):
            if h1 - h0 > 1e-4:
                self.cylinder((x, y + (h0 + h1) / 2, z), r0, h1 - h0, material, segments, radius_top=r1)

    def sphere(self, center, radius, material):
        verts = bmesh.ops.create_uvsphere(self.bm, u_segments=10, v_segments=6, radius=radius)["verts"]
        self._place(verts, center)
        self._tag(verts, material)

    def torus(self, center, radius, thickness, material, segments=12):
        """Thin ring standing in the x-y plane (like a door ring handle)."""
        ring = []
        for i in range(segments):
            a = 2 * math.pi * i / segments
            c = Vector((center[0] + math.cos(a) * radius, center[1] + math.sin(a) * radius, center[2]))
            ring.append(c)
        for i in range(segments):
            p, q = ring[i], ring[(i + 1) % segments]
            mid = (p + q) / 2
            length = (q - p).length
            ang = math.atan2(q.y - p.y, q.x - p.x)
            verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
            bmesh.ops.scale(self.bm, vec=Vector((length, thickness, thickness)), verts=verts)
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(-ang, 3, "Y"), verts=verts)
            bmesh.ops.translate(self.bm, vec=U(mid.x, mid.y, mid.z), verts=verts)
            self._tag(verts, material)

    def finish(self, collection):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        planar_uv(self.bm)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for m in self.materials:
            mesh.materials.append(material(m))
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        return obj


def planar_uv(bm):
    """Box-projected UVs at 1 unit per metre. On wood parts the texture's u follows the grain axis,
    so legs grain vertically and table planks grain along their length; end grain falls back."""
    uv = bm.loops.layers.uv.verify()
    grain = bm.faces.layers.int.get("grain")
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        g = f[grain] - 1 if grain is not None else -1
        for loop in f.loops:
            co = loop.vert.co
            if g >= 0 and g != ax:
                other = 3 - ax - g
                loop[uv].uv = (co[g], co[other])
            else:
                loop[uv].uv = (co.x, co.y) if ax == 2 else (co.y, co.z) if ax == 0 else (co.x, co.z)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*COLORS[name], 1.0)
        mat.use_nodes = True
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (*COLORS[name], 1.0)
        bsdf.inputs["Roughness"].default_value = 0.8
    return mat


# ---------------------------------------------------------------- pieces (front faces -z)

def stove(c):
    """ART-030: rusty cast-iron cookstove on splayed cabriole legs, two burners, oven and firebox doors,
    a lipped top and a stovepipe."""
    p = Piece("PR_Stove")
    w, d, top = 0.9, 0.7, 0.78
    for sx in (-1, 1):
        for sz in (-1, 1):
            # Curved legs: an upper block flaring out to a foot.
            x, z = sx * (w / 2 - 0.07), sz * (d / 2 - 0.07)
            p.box((x, 0.21, z), (0.07, 0.12, 0.07), "M_Iron")
            p.box((x + sx * 0.02, 0.1, z + sz * 0.015), (0.05, 0.16, 0.05), "M_Iron", rot_x=sz * 0.25, rot_z=-sx * 0.3)
            p.sphere((x + sx * 0.045, 0.025, z + sz * 0.03), 0.035, "M_Iron")
    p.box((0, 0.3, 0), (w + 0.04, 0.06, d + 0.04), "M_Iron")
    p.box((0, 0.53, 0), (w, 0.46, d), "M_Iron")
    p.box((0, top - 0.02, 0), (w + 0.08, 0.05, d + 0.08), "M_Iron")
    p.box((0, top + 0.01, d / 2 + 0.02), (w + 0.08, 0.06, 0.03), "M_Iron")            # back lip
    for x, r in ((-0.18, 0.15), (0.2, 0.11)):
        p.cylinder((x, top + 0.012, -0.05), r, 0.018, "M_Iron", 18)
        p.cylinder((x, top + 0.024, -0.05), r * 0.35, 0.012, "M_Iron", 12)
    # Oven door with a raised panel and hinges; firebox door with a draft wheel; ash drawer.
    p.box((0.12, 0.52, -d / 2 - 0.015), (0.42, 0.34, 0.03), "M_Iron")
    p.box((0.12, 0.52, -d / 2 - 0.035), (0.34, 0.26, 0.015), "M_Iron")
    for y in (0.42, 0.62):
        p.box((0.34, y, -d / 2 - 0.03), (0.05, 0.04, 0.03), "M_Iron")
    p.box((-0.27, 0.58, -d / 2 - 0.015), (0.2, 0.2, 0.03), "M_Iron")
    p.cylinder((-0.27, 0.58, -d / 2 - 0.04), 0.06, 0.012, "M_Iron", 12, axis="z")
    p.box((-0.27, 0.4, -d / 2 - 0.015), (0.2, 0.08, 0.03), "M_Iron")
    for x, y in ((-0.05, 0.52), (-0.2, 0.58), (-0.27, 0.4)):
        p.sphere((x, y, -d / 2 - 0.05), 0.022, "M_Brass")
    p.cylinder((0.25, top + 0.06, 0.2), 0.11, 0.1, "M_Iron", 12)
    p.cylinder((0.25, top + 0.85, 0.2), 0.08, 1.5, "M_Iron", 12)                      # stovepipe up toward the roof
    for y in (top + 0.4, top + 1.0):
        p.cylinder((0.25, y, 0.2), 0.088, 0.03, "M_Iron", 12)                           # pipe joints
    return p


def cupboard(c):
    """ART-031: faded blue-gray dish cupboard: two paneled doors on a base with an arched apron, a
    counter, and an open hutch with a shaped crest, tin plates standing on the shelves and cups."""
    p = Piece("PR_Cupboard")
    w, d = 1.3, 0.45
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.06), 0.06, 0), (0.12, 0.12, d), "M_PaintBlue")
    p.box((0, 0.1, -d / 2 + 0.02), (w - 0.24, 0.06, 0.03), "M_PaintBlue")
    p.box((0, 0.46, 0), (w, 0.72, d), "M_PaintBlue")
    p.box((0, 0.85, 0), (w + 0.06, 0.05, d + 0.04), "M_WoodLight")
    for sx in (-1, 1):
        cx = sx * w / 4
        p.box((cx, 0.47, -d / 2 - 0.012), (w / 2 - 0.06, 0.6, 0.025), "M_PaintBlue")
        p.box((cx, 0.47, -d / 2 - 0.028), (w / 2 - 0.18, 0.46, 0.012), "M_PaintBlue")   # raised panel
        p.sphere((sx * 0.06, 0.5, -d / 2 - 0.045), 0.022, "M_Brass")
    hd = 0.28
    hz = d / 2 - hd / 2
    p.box((0, 1.33, d / 2 - 0.02), (w - 0.06, 0.9, 0.02), "M_WoodLight")                 # back board
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.035), 1.33, hz), (0.05, 0.9, hd), "M_PaintBlue")
        # Side boards curve in toward the counter.
        p.cylinder((sx * (w / 2 - 0.035), 0.95, hz - 0.06), 0.1, 0.05, "M_PaintBlue", 12, axis="x")
    for y in (1.2, 1.55):
        p.box((0, y, hz), (w - 0.1, 0.03, hd), "M_WoodLight")
        p.box((0, y + 0.04, hz - hd / 2 + 0.025), (w - 0.1, 0.012, 0.012), "M_WoodLight", bevel=False)  # plate rail
    # Crest: a top board with a raised arch in the middle.
    p.box((0, 1.8, hz), (w + 0.04, 0.06, hd + 0.04), "M_PaintBlue")
    p.box((0, 1.86, d / 2 - 0.03), (w - 0.1, 0.06, 0.03), "M_PaintBlue")
    p.arch((0, 1.89, d / 2 - 0.03), 0.2, 0.03, "M_PaintBlue", 14)
    for x in (-0.42, -0.27):
        p.cylinder((x, 1.34, d / 2 - 0.08), 0.12, 0.015, "M_Tin", 16, axis="z")             # plates on edge
        p.cylinder((x, 1.34, d / 2 - 0.09), 0.07, 0.01, "M_Tin", 14, axis="z")
    for x in (0.16, 0.29, 0.42):
        p.cylinder((x, 1.265, d / 2 - 0.14), 0.042, 0.1, "M_Tin", 10, radius_top=0.046)     # cups
        p.box((x + 0.05, 1.27, d / 2 - 0.14), (0.02, 0.05, 0.012), "M_Tin", bevel=False)  # handles
    for x in (-0.38, -0.2):
        p.cylinder((x, 0.9, d / 2 - 0.14), 0.1, 0.05, "M_Tin", 14, radius_top=0.12)        # bowls on the counter
    p.cylinder((0.3, 1.69, d / 2 - 0.08), 0.11, 0.015, "M_Tin", 16, axis="z")
    return p


def table(c):
    """ART-032: plain farmhouse table of three wide planks on aprons and square legs, raised to a dining
    height of 0.75 m."""
    p = Piece("PR_Table")
    w, d, h = 1.0, 1.4, 0.75
    planks = 3
    for i in range(planks):
        x = -w / 2 + w / (2 * planks) + i * w / planks
        p.box((x, h - 0.025, 0), (w / planks - 0.008, 0.05, d), "M_WoodLight")
    for sz in (-1, 1):
        p.box((0, h - 0.1, sz * (d / 2 - 0.1)), (w - 0.18, 0.1, 0.025), "M_WoodLight")    # aprons
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.1), h - 0.1, 0), (0.025, 0.1, d - 0.26), "M_WoodLight")
        for sz in (-1, 1):
            p.box((sx * (w / 2 - 0.1), (h - 0.05) / 2, sz * (d / 2 - 0.1)), (0.075, h - 0.05, 0.075), "M_WoodLight")
    return p


def chair(c):
    """ART-033 v2: simple kitchen chair: rear legs rising into back posts that lean back a little, three
    flat slats standing on a lower back rail and capped by the top rail, a thick seat, stretchers.
    Every back part shares one lean, so slats, rails and posts stay joined."""
    p = Piece("PR_Chair")
    s, seat = 0.42, 0.45
    back = s / 2 - 0.035                  # z of the back legs; the front faces -z
    side = s / 2 - 0.035                  # x of the legs
    lean = 0.1                            # radians; positive rot_x tips a part's top toward +z (back)
    post_h = 0.5                          # back posts rise this far above the seat

    def on_back(height):
        """z of the leaning back plane at `height` above the seat."""
        return back + height * math.tan(lean)

    p.box((0, seat, -0.01), (s, 0.045, s + 0.02), "M_WoodLight")
    for sx in (-1, 1):
        x = sx * side
        p.box((x, seat / 2, -back), (0.04, seat, 0.04), "M_WoodLight")                       # front legs
        p.box((x, (seat + 0.02) / 2, back), (0.042, seat + 0.02, 0.042), "M_WoodLight")       # rear legs
        p.box((x, seat + post_h / 2, on_back(post_h / 2)), (0.042, post_h, 0.042), "M_WoodLight", rot_x=lean)
        p.box((x, 0.16, 0), (0.025, 0.03, 2 * back), "M_WoodLight", bevel=False)              # side stretchers
    p.box((0, 0.22, -back), (2 * side, 0.03, 0.025), "M_WoodLight", bevel=False)              # front stretcher
    p.box((0, seat + 0.05, on_back(0.05)), (2 * side, 0.05, 0.03), "M_WoodLight", rot_x=lean)  # lower back rail
    slat_bottom, slat_top = 0.07, 0.42
    mid = (slat_bottom + slat_top) / 2
    for x in (-0.1, 0.0, 0.1):
        p.box((x, seat + mid, on_back(mid)), (0.055, slat_top - slat_bottom + 0.02, 0.02), "M_WoodLight", rot_x=lean)
    p.box((0, seat + 0.45, on_back(0.45)), (s + 0.02, 0.09, 0.036), "M_WoodLight", rot_x=lean)  # top rail over the posts
    return p


def child_bed(c):
    """ART-034 v2: Dorothy's small wooden bed: arched head and foot boards of vertical boards between
    round-topped posts, a patchwork quilt. Long axis along z (head at +z). Raised and open underneath:
    Toto hides right under it."""
    p = Piece("PR_Bed_Dorothy")
    w, l, rail = 1.0, 1.9, 0.58         # high enough (0.55 m clear) for Toto to crawl right under it
    for sz in (-1, 1):
        hgt = 1.12 if sz > 0 else 0.88
        z = sz * (l / 2 - 0.04)
        for sx in (-1, 1):
            p.box((sx * (w / 2 - 0.04), hgt / 2, z), (0.08, hgt, 0.08), "M_WoodLight")
            p.turned((sx * (w / 2 - 0.04), hgt, z), [(0, 0.03), (0.02, 0.05), (0.05, 0.055), (0.08, 0.035), (0.1, 0.0)],
                     "M_WoodLight", 10)
        board_h = 0.4 if sz > 0 else 0.26
        base = 0.63
        n = 5
        for i in range(n):
            x = -w / 2 + 0.08 + (i + 0.5) * (w - 0.16) / n
            p.box((x, base + board_h / 2, z), ((w - 0.16) / n - 0.008, board_h, 0.03), "M_WoodLight")
        # Arched top rail over the boards.
        p.box((0, base + board_h, z), (w - 0.12, 0.05, 0.045), "M_WoodLight")
        p.arch((0, base + board_h + 0.02, z), (w - 0.2) / 2 * 0.6, 0.045, "M_WoodLight", 14)
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.04), rail, 0), (0.05, 0.12, l - 0.12), "M_WoodLight")
    p.box((0, rail + 0.07, 0), (w - 0.12, 0.12, l - 0.14), "M_Linen")                      # mattress
    p.box((0, rail + 0.15, -0.12), (w - 0.06, 0.05, l - 0.45), "M_Quilt")                   # quilt top
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.035), rail + 0.08, -0.12), (0.025, 0.16, l - 0.45), "M_Quilt")  # quilt sides hang down
    p.box((0, rail + 0.19, l / 2 - 0.27), (w - 0.28, 0.1, 0.32), "M_Linen")                 # pillow
    return p


def double_bed(c):
    """ART-035: Henry and Em's iron bed with a worn gray quilt. Long axis along x (head at -x)."""
    p = Piece("PR_Bed_Em")
    l, w = 2.0, 1.35
    for sx in (-1, 1):
        post_h = 1.0 if sx < 0 else 0.75
        for sz in (-1, 1):
            p.cylinder((sx * (l / 2 - 0.03), post_h / 2, sz * (w / 2 - 0.03)), 0.03, post_h, "M_Iron", 8)
            p.sphere((sx * (l / 2 - 0.03), post_h + 0.03, sz * (w / 2 - 0.03)), 0.045, "M_Brass")
        top = post_h - 0.08
        p.cylinder((sx * (l / 2 - 0.03), top, 0), 0.02, w - 0.06, "M_Iron", 8, axis="z")
        p.cylinder((sx * (l / 2 - 0.03), 0.42, 0), 0.02, w - 0.06, "M_Iron", 8, axis="z")
        for i in range(5):
            z = -w / 2 + (i + 1) * w / 6
            p.cylinder((sx * (l / 2 - 0.03), (top + 0.42) / 2, z), 0.012, top - 0.42, "M_Iron", 6)
    for sz in (-1, 1):
        p.cylinder((0, 0.4, sz * (w / 2 - 0.03)), 0.02, l - 0.06, "M_Iron", 8, axis="x")
    p.box((0, 0.5, 0), (l - 0.1, 0.16, w - 0.08), "M_Linen")
    p.box((0.12, 0.6, 0), (l - 0.35, 0.06, w), "M_QuiltGray")
    for sz in (-1, 1):
        p.box((-l / 2 + 0.25, 0.63, sz * 0.3), (0.3, 0.1, 0.5), "M_Linen")
    return p


def washstand(c):
    """ART-037: washstand in the cupboard's faded blue paint: turned legs, a drawer, a lower shelf, a
    shaped backsplash, an enamel basin and a pitcher. Its back stands against the east wall (+x)."""
    p = Piece("PR_Washstand")
    w, d, h = 0.55, 0.85, 0.8
    p.box((0, h - 0.02, 0), (w, 0.04, d), "M_WoodLight")
    leg = [(0, 0.02), (0.06, 0.028), (0.1, 0.024), (0.16, 0.03), (0.2, 0.021), (0.42, 0.024), (0.47, 0.03),
           (0.52, 0.022), (h - 0.2, 0.024), (h - 0.18, 0.03), (h - 0.04, 0.03)]
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.turned((sx * (w / 2 - 0.04), 0, sz * (d / 2 - 0.04)), leg, "M_PaintBlue", 10)
    p.box((0, h - 0.12, 0), (w - 0.06, 0.14, d - 0.06), "M_PaintBlue")                  # drawer case
    p.box((-w / 2 + 0.02, h - 0.12, 0), (0.02, 0.1, d - 0.2), "M_PaintBlue")             # drawer front, room side
    p.sphere((-w / 2 - 0.005, h - 0.12, 0), 0.02, "M_WoodDark")
    p.box((0, 0.2, 0), (w - 0.06, 0.03, d - 0.06), "M_WoodLight")                       # lower shelf
    # Backsplash against the wall, with a rounded top.
    p.box((w / 2 - 0.02, h + 0.1, 0), (0.025, 0.2, d), "M_PaintBlue")
    p.cylinder((w / 2 - 0.02, h + 0.2, 0), 0.16, 0.025, "M_PaintBlue", 16, axis="x")
    p.cylinder((0, h + 0.05, 0.08), 0.22, 0.1, "M_Enamel", 18, radius_top=0.25)
    p.cylinder((0, h + 0.1, 0.08), 0.18, 0.01, "M_Iron", 18)                              # water in the basin
    p.turned((0, h, -0.25), [(0, 0.06), (0.04, 0.075), (0.12, 0.07), (0.2, 0.05), (0.24, 0.055)], "M_Enamel", 12)
    p.box((0, h + 0.15, -0.33), (0.02, 0.12, 0.04), "M_Enamel", bevel=False)               # handle
    return p


def bucket(c):
    """ART-038: wooden bucket with iron bands and a rope handle."""
    p = Piece("PR_Bucket")
    p.cylinder((0, 0.17, 0), 0.13, 0.34, "M_WoodDark", 14, radius_top=0.16)
    for y, r in ((0.08, 0.14), (0.27, 0.157)):
        p.cylinder((0, y, 0), r + 0.006, 0.025, "M_Iron", 14)
    return p


def oil_lamp(c):
    """ART-039: tin kerosene lamp with a glass chimney."""
    p = Piece("PR_OilLamp")
    p.cylinder((0, 0.02, 0), 0.07, 0.04, "M_Tin", 12)
    p.cylinder((0, 0.08, 0), 0.06, 0.08, "M_Tin", 12, radius_top=0.05)
    p.cylinder((0, 0.19, 0), 0.04, 0.16, "M_Glass", 12, radius_top=0.03)
    return p


PIECES = [stove, cupboard, table, chair, child_bed, double_bed, washstand, bucket, oil_lamp]


def render_lineup(objs, out_path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    scene.world = bpy.data.worlds.new("Review")
    scene.world.color = (0.62, 0.62, 0.62)

    # Lay the pieces out in a row for the review render only; the saved file keeps them at the origin.
    saved = [o.location.copy() for o in objs]
    x = 0.0
    for o in objs:
        width = o.dimensions.x
        o.location = U(-(x + width / 2), 0, 0)
        x += width + 0.35
    center = U(-x / 2, 0.7, 0)
    cam_data = bpy.data.cameras.new("ReviewCam")
    cam_data.lens = 35
    cam = bpy.data.objects.new("ReviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    pos = center + U(-1.5, 3.0, -0.95 * x)
    cam.location = pos
    cam.rotation_euler = (center - pos).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    for o, loc in zip(objs, saved):
        o.location = loc
    bpy.data.objects.remove(cam)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--root", required=True)
    a = p.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.data.collections.new("Furniture")
    bpy.context.scene.collection.children.link(collection)
    objs = [make(None).finish(collection) for make in PIECES]

    src = os.path.join(a.root, "SourceArt", "blender", "furniture")
    os.makedirs(os.path.join(src, "review"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(src, "SM_Ch0_Furniture.blend"))
    render_lineup(objs, os.path.join(src, "review", "furniture_lineup.png"))

    out = os.path.join(a.root, "Assets", "_Project", "Art", "Environment", "Ch0", "SM_Ch0_Furniture.fbx")
    for o in bpy.context.scene.objects:
        o.select_set(o in objs)
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
        object_types={"MESH"}, add_leaf_bones=False)
    print(f"[furniture] pieces={len(objs)} faces={sum(len(o.data.polygons) for o in objs)}")


if __name__ == "__main__":
    main()
