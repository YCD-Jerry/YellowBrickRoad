"""The whole Emerald City, laid out from ART-090's skyline. Heights and places were measured off the picture: its main tower's
top is 790 px over the ground and is taken as 165 m; x is from the palace door's axis (0.19 m per px, then 1.1 for depth).

Run: blender -b --factory-startup --python ec_city.py -- --render <png> [--view art090|street|gate|top] [--q 1]
     blender -b --factory-startup --python ec_city.py -- --export <folder>      (FBX per part with LODs, layout.json)
"""
import json
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import ec_blend as B
from ec_towers import tower
from ec_crystal import crystal_cluster, GRAND, CRYSTAL_A, CRYSTAL_B, CRYSTAL_C, PRISM_A, PRISM_B, PRISM_C
from ec_street import house, shop
from ec_props import street_arch, street_lamp, bench, tree_tub, fountain
from ec_palace import palace_portal, palace_body, palace_leaf, domed_pavilion, low_range, high_block, turret
from ec_wall import wall_piece
from ec_dress import topiary_cone, topiary_ball
from ec_carts import cart
from ec_hall import palace_hall, guest_room, guest_door
from ec_pave import city_pave
from ec_door import throne_door, throne_leaf, corridor, screen, spectacle_chest, spectacles, doormat, oz_chair
from ec_gate import gate_rope, curtain, curtain_rail
from ec_throne import throne_room, throne
from ec_gate import gate_frame, gate_leaf, gate_bell, gate_room, room_leaf, gate_lodge

# name: (builder, kwargs). The builders all take q.
PARTS = {
    "EC2_GrandSpire": (crystal_cluster, dict(items=GRAND)),
    "EC2_PalacePortal": (palace_portal, {}),
    "EC2_PalaceBody": (palace_body, {}),
    "EC2_RangeD": (low_range, dict(width=28.0, depth=10.0, floors=2)),
    "EC2_CrystalA": (crystal_cluster, dict(items=CRYSTAL_A)),
    "EC2_CrystalB": (crystal_cluster, dict(items=CRYSTAL_B)),
    "EC2_CrystalC": (crystal_cluster, dict(items=CRYSTAL_C)),
    "EC2_PrismA": (crystal_cluster, dict(items=PRISM_A)),
    "EC2_PrismB": (crystal_cluster, dict(items=PRISM_B)),
    "EC2_PrismC": (crystal_cluster, dict(items=PRISM_C)),
    "EC2_DomeA": (domed_pavilion, dict(radius=15.0)),
    "EC2_DomeB": (domed_pavilion, dict(radius=7.0)),
    "EC2_DomeC": (domed_pavilion, dict(radius=10.0, drum_ratio=0.9)),
    "EC2_HighA": (high_block, dict(width=24.0, depth=24.0, height=56.0)),
    "EC2_HighB": (high_block, dict(width=30.0, depth=22.0, height=42.0)),
    "EC2_RangeA": (low_range, dict(width=36.0, depth=14.0, floors=2)),
    "EC2_RangeB": (low_range, dict(width=24.0, depth=12.0, floors=3)),
    "EC2_RangeC": (low_range, dict(width=44.0, depth=14.0, floors=2)),
    "EC2_WallTower": (turret, dict(a=4.4, h=24.0, tiers=1)),
}

# (part, x, y, yaw). West and east of the streets the city runs out to x +-104; the walkable part is x +-24 south of y 72.
# Heights climb to the back and the middle as in ART-090, but nothing tall stands in x +-34 behind the palace: seen from the street,
# the sky round the dome is empty, and the tall things stand either side of it.
LAYOUT = [
    ("EC2_PalacePortal", 0, 0, 0),
    ("EC2_PalaceBody", 0, 0, 0),
    ("EC2_RangeD", -25, 28, 90),
    ("EC2_RangeD", 25, 28, 90),
    # First size.
    ("EC2_GrandSpire", 62, 124, 0),
    # Second size.
    ("EC2_CrystalA", -68, 130, 0),
    ("EC2_CrystalB", 108, 108, 0),
    ("EC2_CrystalC", -108, 100, 0),
    # Third size, thinning out towards the wall.
    ("EC2_PrismA", -42, 118, 0),
    ("EC2_PrismA", 88, 82, 40),
    ("EC2_PrismB", -74, 86, 25),
    ("EC2_PrismB", 118, 92, 15),
    ("EC2_PrismB", 38, 138, 0),
    ("EC2_PrismC", -56, 62, 0),
    ("EC2_PrismC", 112, 66, 10),
    ("EC2_PrismC", -112, 44, 0),
    ("EC2_PrismC", 66, 30, 20),
    ("EC2_PrismC", -40, 18, 45),
    ("EC2_PrismC", 44, 16, 0),
    # Low things between them.
    ("EC2_DomeA", 80, 58, 0),
    ("EC2_DomeC", -40, 56, 0),
    ("EC2_DomeB", 104, 36, 0),
    ("EC2_DomeB", -68, 30, 0),
    ("EC2_DomeB", 38, 48, 0),
    ("EC2_RangeA", -52, 34, 0),
    ("EC2_RangeA", 56, 42, 0),
    ("EC2_RangeC", 84, 22, 0),
    ("EC2_RangeC", -80, 12, 0),
    ("EC2_RangeB", -94, 60, 0),
    ("EC2_RangeB", 120, 18, 0),
    ("EC2_RangeB", -114, 74, 90),
    ("EC2_RangeA", -14, 146, 0),
    ("EC2_RangeA", 14, 130, 0),
    ("EC2_HighA", -66, 100, 0),
    ("EC2_HighB", 62, 84, 0),
    ("EC2_HighB", -104, 134, 90),
    # Towers along the wall, standing out of its line (ART-150). The wall itself is laid by OzProps6.BuildCityWalls.
    *[("EC2_WallTower", x, 0, 0) for x in (-136, -100, -62, -26, 26, 62, 100, 136)],
    *[("EC2_WallTower", x, 154, 0) for x in (-136, -90, -45, 45, 90, 136)],
    *[("EC2_WallTower", x, y, 0) for x in (-136, 136) for y in (40, 78, 116)],
]


# The palace on its own: three orthographic views and a perspective, for comparing with ART-150 and ART-160.
PALACE_VIEWS = {
    "front": ((0, -300, 55), (0, 90, 55), 90.0),
    "side": ((340, 95, 55), (0, 95, 55), 90.0),
    "top": ((0, 95, 400), (0, 95, 0), 90.0),
}


def build(part, q):
    fn, kw = PARTS[part]
    if fn is tower:
        return tower(part, kw["apothem"], kw["height"], q=q, **{k: v for k, v in kw.items() if k not in ("apothem", "height")})
    return fn(part, q=q, **kw)


# Which details each part is exported at, nearest first (each becomes _LOD0, _LOD1, ...). Parts near where she walks start at 2.
LEVELS = {"EC2_WallTower": (2, 1, 0), "EC2_PalacePortal": (2, 1), "EC2_PalaceBody": (2, 1), "EC2_HighA": (2, 1, 0), "EC2_HighB": (2, 1, 0),
          "EC2_RangeD": (2, 1, 0), "EC2_DomeB": (2, 1, 0), "EC2_GrandSpire": (2, 1, 0), "EC2_CrystalA": (2, 1, 0), "EC2_CrystalB": (2, 1, 0),
          "EC2_CrystalC": (2, 1, 0)}
EXTRA = {"EC2_PalaceLeafW": (palace_leaf, dict(side=-1), (2,)), "EC2_PalaceLeafE": (palace_leaf, dict(side=1), (2,))}
# The street's houses and shops (OzProps6.Building's plots), three looks of each house.
for letter, size, floors, styles in (("A", (8.0, 8.0, 9.0), 2, (0, 1, 2)), ("B", (8.0, 8.0, 12.0), 3, (1, 2, 0)), ("C", (7.0, 7.0, 7.0), 2, (2, 0, 1))):
    for i, style in enumerate(styles):
        EXTRA[f"EC2_House{letter}{i}"] = (house, dict(w=size[0], d=size[1], h=size[2], floors=floors, style=style), (2, 1, 0))
EXTRA["EC2_StreetArch"] = (street_arch, {}, (2, 1))
EXTRA["EC2_StreetLamp"] = (street_lamp, {}, (2, 1))
EXTRA["EC2_Bench"] = (bench, {}, (2,))
EXTRA["EC2_TreeTub"] = (tree_tub, {}, (2, 1))
EXTRA["EC2_TopiaryCone"] = (topiary_cone, {}, (2, 1))
EXTRA["EC2_TopiaryBall"] = (topiary_ball, {}, (2, 1))
EXTRA["EC2_GateFrame"] = (gate_frame, {}, (2, 1))
EXTRA["EC2_Hall"] = (palace_hall, {}, (2,))
EXTRA["EC2_ThroneRoom"] = (throne_room, {}, (2,))
EXTRA["EC2_Throne"] = (throne, {}, (2,))
EXTRA["EC2_Pave"] = (city_pave, {}, (2, 1))
EXTRA["EC2_ThroneDoor"] = (throne_door, {}, (2,))
EXTRA["EC2_ThroneLeafW"] = (throne_leaf, dict(side=-1), (2,))
EXTRA["EC2_ThroneLeafE"] = (throne_leaf, dict(side=1), (2,))
EXTRA["EC2_Corridor"] = (corridor, {}, (2,))
EXTRA["EC2_Screen"] = (screen, {}, (2,))
EXTRA["EC2_OzChair"] = (oz_chair, {}, (2,))
EXTRA["EC2_GateRope"] = (gate_rope, {}, (2,))
EXTRA["EC2_CurtainL"] = (curtain, dict(side=1), (2,))
EXTRA["EC2_CurtainR"] = (curtain, dict(side=-1), (2,))
EXTRA["EC2_CurtainRail"] = (curtain_rail, {}, (2,))
EXTRA["EC2_SpectacleChest"] = (spectacle_chest, {}, (2,))
EXTRA["EC2_Spectacles"] = (spectacles, {}, (2,))
EXTRA["EC2_Doormat"] = (doormat, {}, (2,))
EXTRA["EC2_GuestRoom"] = (guest_room, {}, (2,))
EXTRA["EC2_LemonadeCart"] = (cart, dict(kind="lemonade"), (2, 1))
EXTRA["EC2_PopcornCart"] = (cart, dict(kind="popcorn"), (2, 1))
EXTRA["EC2_HatCart"] = (cart, dict(kind="hats"), (2, 1))
EXTRA["EC2_Handcart"] = (cart, dict(kind="hand"), (2, 1))
EXTRA["EC2_GateLeafW"] = (gate_leaf, dict(side=-1), (2,))
EXTRA["EC2_GateLeafE"] = (gate_leaf, dict(side=1), (2,))
EXTRA["EC2_GateBell"] = (gate_bell, {}, (2,))
EXTRA["EC2_GateRoom"] = (gate_room, {}, (2,))
EXTRA["EC2_Lodge"] = (gate_lodge, {}, (2, 1))
EXTRA["EC2_RoomLeafW"] = (room_leaf, dict(side=-1), (2,))
EXTRA["EC2_RoomLeafE"] = (room_leaf, dict(side=1), (2,))
EXTRA["EC2_GuestDoorS"] = (guest_door, dict(side=-1), (2,))
EXTRA["EC2_GuestDoorN"] = (guest_door, dict(side=1), (2,))
EXTRA["EC2_FountainCourt"] = (fountain, dict(r=3.0, tiers=3), (2, 1))
EXTRA["EC2_FountainStreet"] = (fountain, dict(r=1.5, tiers=2), (2, 1))
EXTRA["EC2_WallPiece"] = (wall_piece, {}, (2, 1, 0))
EXTRA["EC2_ShopSweets"] = (shop, dict(kind="sweets"), (2, 1))
EXTRA["EC2_ShopClothes"] = (shop, dict(kind="clothes"), (2, 1))


def scene(q, palace_q=2):
    B.clean_scene()
    mats = B.look_materials()
    made = {}
    total = 0
    instances = 0
    for part, x, y, yaw in LAYOUT:
        ob = made.get(part)
        if ob is None:
            mb = build(part, palace_q if part.startswith("EC2_Palace") else q)
            ob = B.to_object(mb, mats)
            made[part] = ob
            print(f"{part}: {mb.tris} tris")
            total += mb.tris
        else:
            new = bpy.data.objects.new(part, ob.data)
            bpy.context.scene.collection.objects.link(new)
            ob = new
        ob.location = (x, y, 0.0)
        import math
        ob.rotation_euler = (0, 0, math.radians(yaw))
        instances += 1
    print(f"unique tris {total}, {instances} placed")
    return mats


def ground_and_wall(mats):
    """Preview only: the plain, and the wall's line, so the skyline has something to stand on (the game keeps its own walls)."""
    from ec_kit import MB, P, plan_sweep, rect_plan, cap
    mb = MB("PreviewWall")
    plan = rect_plan(-136, 0, 136, 154)
    plan_sweep(mb, plan, P("EC_Marble").to(0.0, 0.0).to(0.0, 4.7).brk().m("EC_Emerald").up(0.6).brk().m("EC_Trim").up(0.5, 0.2).up(0.2, -0.2).brk().m("EC_Marble").to(0.0, 7.0))
    B.to_object(mb, mats)
    me = bpy.data.meshes.new("Ground")
    me.from_pydata([(-5000, -5000, 0), (5000, -5000, 0), (5000, 5000, 0), (-5000, 5000, 0)], [], [(0, 1, 2, 3)])
    ob = bpy.data.objects.new("Ground", me)
    m = bpy.data.materials.new("Meadow")
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (0.36, 0.5, 0.2, 1)
    b.inputs["Roughness"].default_value = 0.9
    me.materials.append(m)
    bpy.context.scene.collection.objects.link(ob)


VIEWS = {
    # eye, target, lens, width, height
    "art090": ((0, -1100, 24), (2, 100, 74), 170.0, 1206, 957),
    "gate": ((0, -60, 1.6), (2, 40, 34), 24.0, 1600, 900),
    "street": ((0, 16, 1.6), (0, 72, 26), 22.0, 1600, 900),
    "square": ((10, 54, 1.6), (0, 76, 18), 20.0, 1600, 900),
    "portal": ((0, 50, 1.6), (0, 70, 11), 24.0, 1600, 900),
    "top": ((-170, -210, 130), (6, 70, 40), 40.0, 1600, 900),
}


def palace_sheet(folder, q=2):
    """Palace only: front, side, top, a perspective from the square and one from far off, the door in close-up, plus QA input."""
    import math
    from mathutils import Vector
    os.makedirs(folder, exist_ok=True)
    B.clean_scene()
    mats = B.look_materials()
    for part in ("EC2_PalaceBody", "EC2_PalacePortal"):
        mb = build(part, q)
        print(part, mb.tris)
        B.to_object(mb, mats)
    for part, x in (("EC2_PalaceLeafW", -2.0), ("EC2_PalaceLeafE", 2.0)):
        e = EXTRA[part]
        ob = B.to_object(e[0](part, q=q, **e[1]), mats)
        ob.location = (x, 72.0, 0.14)
    ground_only()
    B.sky_world(top=(0.42, 0.62, 0.92), horizon=(0.86, 0.9, 0.95), strength=0.75)
    B.sun(azimuth_deg=205, elevation_deg=40, energy=3.4)
    for name, (eye, target, scale) in PALACE_VIEWS.items():
        cam = B.camera(eye, target, 50.0, name)
        cam.data.type = "ORTHO"
        cam.data.ortho_scale = 130.0
        B.render(f"{folder}/ortho_{name}.png", 1000, 1000, 24)
    for name, eye, target, lens, w, h in (("persp_square", (-16, 44, 1.6), (0, 88, 30), 20.0, 1400, 800),
                                          ("persp_far", (-120, -60, 18), (0, 90, 34), 45.0, 1400, 800),
                                          ("door", (0, 58, 1.6), (0, 72, 8), 26.0, 1000, 800),
                                          ("door_close", (0, 66.5, 1.6), (0, 72, 4), 30.0, 1000, 800)):
        B.camera(eye, target, lens, name)
        B.render(f"{folder}/{name}.png", w, h, 28)


def ground_only():
    me = bpy.data.meshes.new("Ground")
    me.from_pydata([(-5000, -5000, 0.1), (5000, -5000, 0.1), (5000, 5000, 0.1), (-5000, 5000, 0.1)], [], [(0, 1, 2, 3)])
    ob = bpy.data.objects.new("Ground", me)
    m = bpy.data.materials.new("Square")
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (0.3, 0.5, 0.42, 1)
    b.inputs["Roughness"].default_value = 0.5
    me.materials.append(m)
    bpy.context.scene.collection.objects.link(ob)


def fountain_sheet(folder):
    from ec_props import fountain
    os.makedirs(folder, exist_ok=True)
    B.clean_scene()
    mats = B.look_materials()
    ob = B.to_object(fountain("Court", 3.0, 2, 3), mats)
    ob2 = B.to_object(fountain("Street", 1.5, 2, 2), mats)
    ob2.location = (6.5, 0, 0)
    ground_only()
    B.sky_world(top=(0.42, 0.62, 0.92), horizon=(0.86, 0.9, 0.95), strength=0.75)
    B.sun(azimuth_deg=205, elevation_deg=40, energy=3.4)
    B.camera((3.0, -13.5, 2.3), (3.0, 0, 2.7), 34.0)
    B.render(folder + "/fountains.png", 1200, 800, 28)
    B.camera((1.2, -7.2, 1.6), (0, 0, 2.9), 30.0)
    B.render(folder + "/court_eye.png", 900, 1100, 28)
    B.camera((-2.6, -3.6, 3.4), (0.3, 0, 2.1), 34.0)
    B.render(folder + "/court_detail.png", 1100, 900, 28)


def walk_sheet(folder, samples=20):
    """What she sees walking in, at her own eye height: is the dome the biggest and highest thing, at every distance?"""
    os.makedirs(folder, exist_ok=True)
    mats = scene(1)
    ground_and_wall(mats)
    B.sky_world(top=(0.42, 0.62, 0.92), horizon=(0.9, 0.9, 0.86), strength=0.8)
    B.sun(azimuth_deg=205, elevation_deg=42, energy=3.2)
    for label, y, target_z, lens in (("far_road_-300", -300.0, 44.0, 42.0), ("road_-60", -60.0, 40.0, 24.0), ("street_14", 14.0, 44.0, 18.0), ("street_36", 36.0, 48.0, 16.0), ("square_52", 52.0, 40.0, 14.0), ("door_56", 56.0, 9.0, 24.0)):
        B.camera((0.0, y, 1.6), (0.0, 105.0, target_z), lens)
        B.render(f"{folder}/walk_{label}.png", 1280, 720, samples)


def wall_sheet(folder):
    os.makedirs(folder, exist_ok=True)
    B.clean_scene()
    mats = B.look_materials()
    first = B.to_object(wall_piece("Wall", 2), mats)
    for i in (-2, -1, 1):
        ob = bpy.data.objects.new("Wall", first.data)
        bpy.context.scene.collection.objects.link(ob)
        ob.location = (i * 18.6, 0, 0)
    t = PARTS["EC2_WallTower"]
    tw = B.to_object(t[0]("Tower", q=2, **t[1]), mats)
    tw.location = (27.9, 0, 0)
    ground_only()
    B.sky_world(top=(0.42, 0.62, 0.92), horizon=(0.86, 0.9, 0.95), strength=0.75)
    B.sun(azimuth_deg=205, elevation_deg=40, energy=3.4)
    B.camera((0, -19, 4.8), (0, 0, 4.8), 30.0)
    B.render(folder + "/piece_front.png", 1500, 800, 24)
    B.camera((22, -30, 1.6), (6, 0, 7.5), 30.0)
    B.render(folder + "/run_eye.png", 1400, 800, 24)
    B.camera((4, -9, 1.6), (1.5, -2, 5.0), 24.0)
    B.render(folder + "/close.png", 1000, 900, 24)
    B.camera((-5, 13, 4.0), (-5, 0, 4.5), 30.0)
    B.render(folder + "/inner.png", 1100, 700, 20)
    B.camera((14, -26, 1.6), (26, 0, 14), 34.0)
    B.render(folder + "/tower.png", 900, 1100, 24)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--walk" in argv:
        walk_sheet(argv[argv.index("--walk") + 1])
        return
    if "--wall" in argv:
        wall_sheet(argv[argv.index("--wall") + 1])
        return
    if "--fountain" in argv:
        fountain_sheet(argv[argv.index("--fountain") + 1])
        return
    if "--palace" in argv:
        palace_sheet(argv[argv.index("--palace") + 1])
        return

    def arg(name, default=None):
        return argv[argv.index(name) + 1] if name in argv else default

    q = int(arg("--q", "1"))
    if "--render" in argv:
        mats = scene(q, int(arg("--palace-q", "2")))
        ground_and_wall(mats)
        B.sky_world(strength=float(arg("--sky", "0.75")))
        B.sun(azimuth_deg=float(arg("--sun", "205")), elevation_deg=float(arg("--el", "34")), energy=3.0)
        eye, target, lens, w, h = VIEWS[arg("--view", "art090")]
        B.camera(eye, target, lens)
        scale = float(arg("--scale", "0.6"))
        B.render(arg("--render"), int(w * scale), int(h * scale), int(arg("--samples", "32")))


def smooth_ao(ob, cloth=("EC_Cloth", "EC_Silk"), rounds=3):
    """Cloth is a dense grid, and vertex by vertex even many samples of occlusion come out as blotches on it: each takes the mean of its neighbours, a few times."""
    me = ob.data
    which = {i for i, m in enumerate(me.materials) if m and m.name in cloth}
    soft = set()
    for poly in me.polygons:
        if poly.material_index in which:
            soft.update(poly.vertices)
    if not soft:
        return
    near = {v: [] for v in soft}
    for edge in me.edges:
        a, b = edge.vertices
        if a in soft and b in soft:
            near[a].append(b)
            near[b].append(a)
    data = me.color_attributes["Col"].data
    value = {v: data[v].color[0] for v in soft}
    for _ in range(rounds):
        value = {v: (value[v] + sum(value[n] for n in near[v])) / (1 + len(near[v])) for v in soft}
    for v, a in value.items():
        data[v].color = (a, a, a, 1.0)


def bake_ao(ob, samples=12, distance=4.0):
    """Ambient occlusion into the vertices, so the far towers keep their depth past the sun's 50 m shadow distance."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.world.light_settings.distance = distance
    me = ob.data
    attr = me.color_attributes.new("Col", "BYTE_COLOR", "POINT")
    me.color_attributes.active_color = attr
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    sc.render.bake.target = "VERTEX_COLORS"
    bpy.ops.object.bake(type="AO", use_clear=True)


def height_in_green(ob, mb):
    """The vertices' colour: red is the baked occlusion (1 where none was baked), green how far up its own shard, or else its own part, a vertex is.
    Written as sRGB bytes, which is what the FBX carries and what Unity's shaders read."""
    me = ob.data
    attr = me.color_attributes.get("Col")
    if attr is None:
        attr = me.color_attributes.new("Col", "BYTE_COLOR", "POINT")
        attr.data.foreach_set("color_srgb", [1.0] * (4 * len(me.vertices)))
        me.color_attributes.active_color = attr
    values = [0.0] * (4 * len(me.vertices))
    attr.data.foreach_get("color_srgb", values)
    zs = [v.co.z for v in me.vertices]
    if not zs:
        return
    low, high = min(zs), max(zs)
    span = max(high - low, 1e-3)
    for i, z in enumerate(zs):
        values[i * 4 + 1] = (z - low) / span
    if len(me.vertices) == len(mb.vx):
        for first, last, top in getattr(mb, "height_spans", []):
            for i in range(first, last):
                values[i * 4 + 1] = max(0.0, min(1.0, zs[i] / max(top, 1e-3)))
    attr.data.foreach_set("color_srgb", values)
    me.update()


def far_city(folder, render=None):
    """The whole city as one mesh with one material, for where it is only a green light on the horizon (Chapter 4): every part of LAYOUT at its least detail, in place, and the wall's line.
    At full size, its origin on the middle of the south wall; whoever uses it scales it to the distance it stands for."""
    import math
    from ec_kit import MB, P, plan_sweep, rect_plan
    B.clean_scene()
    mats = B.look_materials()
    obs = []
    for part, x, y, yaw in LAYOUT:
        ob = B.to_object(build(part, 1 if part.startswith("EC2_Palace") else 0), mats)
        ob.location = (x, y, 0.0)
        ob.rotation_euler = (0, 0, math.radians(yaw))
        obs.append(ob)
    wall = MB("Wall")
    plan_sweep(wall, rect_plan(-136, 0, 136, 154), P("EC_Marble").to(0.0, 0.0).to(0.0, 7.0).to(1.0, 7.0))
    obs.append(B.to_object(wall, mats))
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.make_single_user(object=True, obdata=True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    far = bpy.context.view_layer.objects.active
    far.name = far.data.name = "SM_EC2_FarCity"
    # Named as a real slot, since City2Model looks each slot up.
    material = bpy.data.materials.new("EC_Emerald")
    material.use_nodes = True
    next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.1, 0.75, 0.3, 1)
    far.data.materials.clear()
    far.data.materials.append(material)
    for polygon in far.data.polygons:
        polygon.material_index = 0
    for attr in list(far.data.color_attributes):
        far.data.color_attributes.remove(attr)
    # Only the outline counts from there: 337 000 triangles draw nothing 100 000 do not.
    less = far.modifiers.new("Less", "DECIMATE")
    less.ratio = 0.3
    bpy.ops.object.modifier_apply(modifier=less.name)
    print("far city tris", sum(len(p_.vertices) - 2 for p_ in far.data.polygons), "size", [round(d, 1) for d in far.dimensions])
    if render:
        B.sky_world(strength=0.75)
        B.sun(azimuth_deg=205, elevation_deg=34, energy=3.0)
        eye, target, lens, w, h = VIEWS["art090"]
        B.camera(eye, target, lens)
        B.render(render, int(w * 0.6), int(h * 0.6), 16)
    os.makedirs(folder, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    far.select_set(True)
    path = os.path.join(folder, "SM_EC2_FarCity.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    print("far city", round(os.path.getsize(path) / 1048576, 1), "MB")


AO_SAMPLES = {"EC2_GuestRoom": 48, "EC2_CurtainL": 64, "EC2_CurtainR": 64}       # the parts that are mostly cloth


def export(folder):
    os.makedirs(folder, exist_ok=True)
    jobs = [(p, PARTS[p][0], PARTS[p][1], LEVELS.get(p, (1, 0))) for p in PARTS] + [(p, e[0], e[1], e[2]) for p, e in EXTRA.items()]
    only = None
    if "--only" in sys.argv:
        only = sys.argv[sys.argv.index("--only") + 1].split(",")
    sizes = {}
    fountains = {}
    for part, fn, kw, levels in jobs:
        if only and part not in only:
            continue
        B.clean_scene()
        mats = B.look_materials()
        B.sky_world(strength=1.0)
        obs = []
        for i, q in enumerate(levels):
            mb = tower(part, kw["apothem"], kw["height"], q=q, **{k: v for k, v in kw.items() if k not in ("apothem", "height")}) if fn is tower else fn(part, q=q, **kw)
            mb.name = f"SM_{part}" + (f"_LOD{i}" if len(levels) > 1 else "")
            ob = B.to_object(mb, mats)
            if q >= 1:
                bake_ao(ob, samples=AO_SAMPLES.get(part, 12), distance=5.0 if q >= 2 else 8.0)
                smooth_ao(ob)
            height_in_green(ob, mb)
            obs.append(ob)
            if i == 0 and hasattr(mb, "jets"):
                # The fountain's mouths, for Chapter 5's water. Empties so they can be seen in the model; the JSON is the sure list, in
                # the model's own Unity axes (kit x, y, z becomes -x, z, -y on import).
                def unity(v):
                    return [round(-v[0], 3), round(v[2], 3), round(-v[1], 3)]
                fountains[part] = {"pools": [{"height": round(h, 3), "innerRadius": round(r0, 3), "outerRadius": round(r1, 3)} for h, r0, r1 in mb.pools],
                                   "jets": [{"name": n, "position": unity(at), "direction": unity(d), "kind": k} for n, at, d, k in mb.jets]}
                for n, at, d, k in mb.jets:
                    em = bpy.data.objects.new(n, None)
                    em.empty_display_size = 0.15
                    em.location = at
                    bpy.context.scene.collection.objects.link(em)
                    obs.append(em)
            print(f"{mb.name}: {mb.tris} tris, q{q}")
        bpy.ops.object.select_all(action="DESELECT")
        for ob in obs:
            ob.select_set(True)
        path = os.path.join(folder, f"SM_{part}.fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP",
                                 colors_type="SRGB", prioritize_active_color=True)
        sizes[part] = os.path.getsize(path)
        print(f"{part}: {sizes[part] / 1048576:.1f} MB")
    if fountains:
        with open(os.path.join(folder, "EC2_Fountains.json"), "w", encoding="utf-8") as f:
            json.dump(fountains, f, indent=1)
    stars = []
    for part_, x_, y_, yaw_ in LAYOUT:
        if part_ in ("EC2_GrandSpire", "EC2_CrystalA", "EC2_CrystalB", "EC2_CrystalC"):
            tip = build(part_, 2).tips[0]
            stars.append({"x": tip[0] + x_, "y": tip[1] + y_, "z": tip[2], "size": 1.0 if part_ == "EC2_GrandSpire" else 0.55})
    with open(os.path.join(folder, "EC2_Stars.json"), "w", encoding="utf-8") as f:
        json.dump({"stars": stars}, f)
    with open(os.path.join(folder, "EC2_Layout.json"), "w", encoding="utf-8") as f:
        json.dump({"items": [{"part": p, "x": x, "y": y, "yaw": yaw} for p, x, y, yaw in LAYOUT]}, f, indent=1)


if __name__ == "__main__":
    if "--far" in sys.argv:
        far_city(sys.argv[sys.argv.index("--far") + 1], sys.argv[sys.argv.index("--far-render") + 1] if "--far-render" in sys.argv else None)
    elif "--export" in sys.argv:
        export(sys.argv[sys.argv.index("--export") + 1])
    else:
        main()
