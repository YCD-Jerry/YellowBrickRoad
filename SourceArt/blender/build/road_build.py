"""Brick road modules for Oz (Chapter 1's three roads): one straight 4 m piece per road, 2.4 m wide,
that tiles end to end. Each brick is its own bevelled block in a running bond, laid crosswise,
with a little random height, twist and shade, set in mortar and edged with lengthwise kerb bricks.
Crisp, narrow bevels and joints sunk well below the brick tops, so the road reads as hard fired brick.
The mortar bed is one finely divided sheet: Unity bends every vertex onto the hills, and one big slab
would stay straight across a dip and poke up through the bricks. Only faces that can be seen are
kept (no brick bottoms, bevels on the top edges only), to keep the web build light. Every face gets a box-projected UV
(1 unit = 1 m) for the grain texture Unity lays over the colours.

Coordinates: Blender X across the road, Y along it (the module runs 0..LENGTH), Z up; the brick tops
sit at about z = 0. Exported for Unity with the house/yard settings (-Z forward, Y up).

In Blender:  exec(open(r"D:/GameDev/YellowBrickRoad/SourceArt/blender/build/road_build.py").read())
Headless:    blender -b --factory-startup --python road_build.py -- --root D:/GameDev/YellowBrickRoad
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

LENGTH = 4.0           # one module, tiles along Y
WIDTH = 2.4
ROWS = 24              # brick courses per module (even, so the bond lines up from module to module)
BRICK_LONG = 0.30      # across the road
JOINT = 0.02
BRICK_HEIGHT = 0.06
JOINT_DEPTH = 0.03     # mortar top below the brick tops
BED_TILE = (0.30, 0.25)  # mortar bed tiles, across x along
BEVEL = 0.006
KERB_WIDTH = 0.16

# name -> (three brick shades, mortar, kerb)
PALETTES = {
    "Yellow": ([(0.93, 0.75, 0.28), (0.87, 0.67, 0.22), (0.97, 0.83, 0.40)], (0.44, 0.39, 0.30), (0.80, 0.62, 0.24)),
    "Red": ([(0.62, 0.25, 0.18), (0.54, 0.20, 0.15), (0.70, 0.33, 0.23)], (0.42, 0.36, 0.32), (0.50, 0.22, 0.17)),
    "Green": ([(0.36, 0.58, 0.36), (0.29, 0.50, 0.31), (0.46, 0.67, 0.43)], (0.34, 0.39, 0.32), (0.27, 0.45, 0.29)),
}


def material(name, colour, roughness=0.75):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*colour, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    mat.diffuse_color = (*colour, 1.0)
    return mat


def add_block(bm, centre, size, slot, twist=0.0, bevel=BEVEL):
    """A brick: a box with its top edges bevelled and no bottom (always buried in the mortar), so it
    costs well under half the vertices of a fully bevelled closed box. Faces get material `slot`."""
    geom = bmesh.ops.create_cube(bm, size=1.0)
    verts = geom["verts"]
    bmesh.ops.scale(bm, vec=Vector(size), verts=verts)
    if twist:
        bmesh.ops.rotate(bm, cent=Vector(), matrix=Matrix.Rotation(twist, 3, "Z"), verts=verts)
    bmesh.ops.translate(bm, vec=Vector(centre), verts=verts)
    faces = list({f for v in verts for f in v.link_faces})
    bm.normal_update()
    bottom = min(faces, key=lambda f: f.normal.z)
    top = max(faces, key=lambda f: f.normal.z)
    top_edges = list(top.edges)
    bmesh.ops.delete(bm, geom=[bottom], context="FACES_ONLY")
    faces = list({f for v in verts if v.is_valid for f in v.link_faces})
    for f in faces:
        f.material_index = slot
    if bevel:
        result = bmesh.ops.bevel(bm, geom=top_edges, offset=bevel, segments=1, affect="EDGES", profile=0.5)
        for f in result["faces"]:
            f.material_index = slot


def add_bed(bm, slot, nx, ny, z):
    """The mortar bed: only its top, as a grid (nx by ny squares), so Unity can bend it with the ground."""
    rows = [[bm.verts.new((-WIDTH / 2 + i * WIDTH / nx, j * LENGTH / ny, z)) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
            f.material_index = slot


def box_uv(bm):
    """Each face mapped flat from the axis it faces most (1 unit = 1 m), for the grain texture."""
    bm.normal_update()
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        axis = max(range(3), key=lambda a: abs(n[a]))
        u, v = [(1, 2), (0, 2), (0, 1)][axis]
        for loop in f.loops:
            co = loop.vert.co
            loop[uv].uv = (co[u], co[v])


def build_road(kind, origin=(0.0, 0.0, 0.0), seed=1):
    shades, mortar, kerb = PALETTES[kind]
    rng = random.Random(seed)
    mats = [material(f"M_Road{kind}_Brick{i}", c) for i, c in enumerate(shades)]
    mats.append(material(f"M_Road{kind}_Mortar", mortar, 0.95))
    mats.append(material(f"M_Road{kind}_Kerb", kerb))
    mortar_slot, kerb_slot = 3, 4

    bm = bmesh.new()
    # Mortar bed under everything: one finely divided sheet, so it bends with the ground.
    add_bed(bm, mortar_slot, round(WIDTH / BED_TILE[0]), round(LENGTH / BED_TILE[1]), -JOINT_DEPTH)

    inner = WIDTH / 2 - KERB_WIDTH - JOINT
    pitch_y = LENGTH / ROWS
    brick_w = pitch_y - JOINT
    pitch_x = BRICK_LONG + JOINT
    for row in range(ROWS):
        y = (row + 0.5) * pitch_y
        # Running bond: every other course starts half a brick over; bricks at the kerb are cut to fit.
        start = -inner - (pitch_x / 2 if row % 2 else 0.0)
        for k in range(int(WIDTH / pitch_x) + 3):
            left = max(start + k * pitch_x, -inner)
            right = min(start + k * pitch_x + BRICK_LONG, inner)
            if right - left < 0.03:
                continue
            lift = rng.uniform(-0.008, 0.008)
            shade = rng.choices((0, 1, 2), weights=(5, 3, 2))[0]
            add_block(bm, ((left + right) / 2, y, -BRICK_HEIGHT / 2 + lift),
                      (right - left, brick_w, BRICK_HEIGHT), shade, twist=math.radians(rng.uniform(-0.8, 0.8)))
    # Kerbs: lengthwise bricks along both edges, a hair higher than the road.
    kerb_len = LENGTH / 8
    for side in (-1, 1):
        for i in range(8):
            add_block(bm, (side * (WIDTH / 2 - KERB_WIDTH / 2), (i + 0.5) * kerb_len, -BRICK_HEIGHT / 2 + 0.012),
                      (KERB_WIDTH, kerb_len - JOINT, BRICK_HEIGHT + 0.024), kerb_slot,
                      twist=math.radians(rng.uniform(-0.5, 0.5)))

    box_uv(bm)
    mesh = bpy.data.meshes.new(f"SM_Road{kind}")
    bm.to_mesh(mesh)
    bm.free()
    for m in mats:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(f"SM_Road{kind}", mesh)
    obj.location = origin
    bpy.context.scene.collection.objects.link(obj)
    for poly in mesh.polygons:
        poly.use_smooth = False
    return obj


PLAZA_RADIUS = 2.6


def build_ring_plaza(kind="Yellow", seed=7):
    """The round brick plaza where the three roads part: bricks laid in rings round a centre stone,
    edged with a ring of kerb bricks, on a mortar disc. Flat (it sits in the farm's flat yard), so
    Unity places it as it is. Same materials as the road of `kind`."""
    shades, mortar, kerb = PALETTES[kind]
    rng = random.Random(seed)
    mats = [material(f"M_Road{kind}_Brick{i}", c) for i, c in enumerate(shades)]
    mats.append(material(f"M_Road{kind}_Mortar", mortar, 0.95))
    mats.append(material(f"M_Road{kind}_Kerb", kerb))
    mortar_slot, kerb_slot = 3, 4

    bm = bmesh.new()
    # Mortar disc: rings of vertices, so it stays a disc however it is lit.
    segments = 48
    centre = bm.verts.new((0.0, 0.0, -JOINT_DEPTH))
    rings = []
    for k in range(1, 12):
        r = PLAZA_RADIUS * k / 11
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / segments), r * math.sin(2 * math.pi * i / segments), -JOINT_DEPTH)) for i in range(segments)])
    for i in range(segments):
        bm.faces.new((centre, rings[0][i], rings[0][(i + 1) % segments])).material_index = mortar_slot
    for a, b in zip(rings, rings[1:]):
        for i in range(segments):
            bm.faces.new((a[i], b[i], b[(i + 1) % segments], a[(i + 1) % segments])).material_index = mortar_slot

    # A square centre stone, then rings of bricks laid end to end round the circle.
    add_block(bm, (0.0, 0.0, -BRICK_HEIGHT / 2 + 0.004), (0.34, 0.34, BRICK_HEIGHT), 2, twist=math.radians(45))
    ring_width = 0.15
    r = 0.36
    kerb_r = PLAZA_RADIUS - KERB_WIDTH / 2 - 0.01
    while r + ring_width / 2 < kerb_r - KERB_WIDTH / 2 - JOINT:
        circumference = 2 * math.pi * r
        count = max(6, round(circumference / (BRICK_LONG + JOINT)))
        length = circumference / count - JOINT
        offset = rng.uniform(0, 2 * math.pi)
        for i in range(count):
            a = offset + 2 * math.pi * (i + 0.5) / count
            shade = rng.choices((0, 1, 2), weights=(5, 3, 2))[0]
            add_block(bm, (r * math.cos(a), r * math.sin(a), -BRICK_HEIGHT / 2 + rng.uniform(-0.006, 0.006)),
                      (ring_width, length, BRICK_HEIGHT), shade, twist=a + math.radians(rng.uniform(-0.8, 0.8)))
        r += ring_width + JOINT
    # The kerb ring, a hair higher, like the roads' edges.
    count = round(2 * math.pi * kerb_r / (LENGTH / 8))
    for i in range(count):
        a = 2 * math.pi * (i + 0.5) / count
        add_block(bm, (kerb_r * math.cos(a), kerb_r * math.sin(a), -BRICK_HEIGHT / 2 + 0.012),
                  (KERB_WIDTH, 2 * math.pi * kerb_r / count - JOINT, BRICK_HEIGHT + 0.024), kerb_slot, twist=a)

    box_uv(bm)
    mesh = bpy.data.meshes.new(f"SM_Plaza{kind}")
    bm.to_mesh(mesh)
    bm.free()
    for m in mats:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(f"SM_Plaza{kind}", mesh)
    bpy.context.scene.collection.objects.link(obj)
    for poly in mesh.polygons:
        poly.use_smooth = False
    return obj


def build_plaza(kind="Yellow", seed=7):
    """Three spiral brick fields tile ONE disc, with distinct radial road mouths.

    All sectors share the same polar partition: their surfaces never overlap. The
    twist eases to zero at the rim so yellow/south, red/northwest and green/northeast
    meet the outgoing roads. Radius and mouths match Ch1Builder.cs. Inferred layout
    from the user's request, not a reproduction of the film's spiral road start.
    """
    rng = random.Random(seed)
    kinds = ("Yellow", "Green", "Red")
    mats = []
    for name in kinds:
        shades, mortar, kerb = PALETTES[name]
        mats.extend(material(f"M_Road{name}_Brick{i}", c) for i, c in enumerate(shades))
        mats.append(material(f"M_Road{name}_Mortar", mortar, 0.95))
        mats.append(material(f"M_Road{name}_Kerb", kerb))
    bm = bmesh.new()
    tau = math.tau
    # Bed is continuous; no stacked road sheets inside the plaza.
    centre = bm.verts.new((0, 0, -JOINT_DEPTH))
    rim = [bm.verts.new((PLAZA_RADIUS * math.cos(tau*i/96),
                         PLAZA_RADIUS * math.sin(tau*i/96), -JOINT_DEPTH)) for i in range(96)]
    for i in range(96):
        bm.faces.new((centre, rim[i], rim[(i+1) % 96])).material_index = 3

    def angle(base, radius):
        return base + math.radians(155) * (1 - radius / PLAZA_RADIUS) ** 2

    def wedge(r0, r1, a0, a1, slot, top=0.0):
        # Curved boundaries sampled at both radii; cut bricks fit with open mortar joints.
        xy = [(r*math.cos(angle(a, r)), r*math.sin(angle(a, r)))
              for r, a in ((r0,a0), (r1,a0), (r1,a1), (r0,a1))]
        low = [bm.verts.new((x,y,top-BRICK_HEIGHT)) for x,y in xy]
        high = [bm.verts.new((x,y,top)) for x,y in xy]
        faces = [bm.faces.new(high)]
        for j in range(4):
            faces.append(bm.faces.new((low[j], low[(j+1)%4], high[(j+1)%4], high[j])))
        for f in faces:
            f.material_index = slot
        bevel = bmesh.ops.bevel(bm, geom=list(faces[0].edges), offset=0.004,
                               segments=1, affect="EDGES", profile=0.5)
        for f in bevel["faces"]:
            f.material_index = slot

    inner, outer = 0.20, PLAZA_RADIUS
    rows = math.ceil((outer-inner) / 0.17)
    pitch = (outer-inner) / rows
    for row in range(rows):
        r0, r1 = inner + row*pitch + JOINT/2, inner+(row+1)*pitch-JOINT/2
        mid = (r0+r1)/2
        count = max(2, round((tau/3)*mid / (BRICK_LONG+JOINT)))
        da = (tau/3)/count
        for arm in range(3):
            # Equal sectors centred on -90, 30, 150 degrees at the rim.
            start = math.radians(-150 + arm*120)
            for i in range(count):
                gap = min(JOINT / (2*mid), da*0.12)
                a0, a1 = start+i*da+gap, start+(i+1)*da-gap
                slot = arm*5 + rng.choices((0,1,2), weights=(5,3,2))[0]
                wedge(r0,r1,a0,a1,slot, rng.uniform(-0.002,0.002))
    # Small common meeting stone instead of three overlapping spiral origins.
    add_block(bm,(0,0,-BRICK_HEIGHT/2),(0.26,0.26,BRICK_HEIGHT),2,twist=math.pi/4)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    box_uv(bm)
    mesh = bpy.data.meshes.new("SM_PlazaYellow")  # preserve the established asset GUID
    bm.to_mesh(mesh)
    bm.free()
    for mat in mats:
        mesh.materials.append(mat)
    obj = bpy.data.objects.new("SM_PlazaYellow", mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def build_all(preview_repeats=3):
    """The three modules side by side, each repeated end to end so the tiling shows."""
    objs = []
    for i, kind in enumerate(("Yellow", "Red", "Green")):
        x = (i - 1) * (WIDTH + 1.2)
        obj = build_road(kind, (x, 0.0, 0.0), seed=11 + i)
        objs.append(obj)
        for r in range(1, preview_repeats):
            copy = obj.copy()
            copy.name = f"{obj.name}_tile{r}"
            copy.location = (x, r * LENGTH, 0.0)
            bpy.context.scene.collection.objects.link(copy)
    return objs


def export(objs, root):
    out = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch1")
    os.makedirs(out, exist_ok=True)
    for obj in objs:
        for o in bpy.context.scene.objects:
            o.select_set(o == obj)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(out, obj.name + ".fbx"), use_selection=True, apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
            mesh_smooth_type="FACE", object_types={"MESH"}, add_leaf_bones=False)


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    root = args[args.index("--root") + 1]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    roads = [build_road(k, (0, 0, 0), seed=11 + i) for i, k in enumerate(("Yellow", "Red", "Green"))]
    roads.append(build_plaza("Yellow"))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root, "SourceArt", "blender", "roads", "SM_Ch1_Roads.blend"))
    export(roads, root)
