"""Chapter 7's props: builds them, looks at them, exports them for Assets/_Project/Art/Environment/Ch7.
Run: blender -b --factory-startup --python ch7_props.py -- --sheet <folder> [--only A,B]
     blender -b --factory-startup --python ch7_props.py -- --export <folder> [--only A,B]"""
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_shapes  # registers the slots on the kit before anything is built
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ch7_treasure import (gift_axe, gift_bracelet, gift_collar_lion, gift_collar_toto, gift_oil_can, gift_stick, golden_cap, monkey_chain, monkey_ruff, silver_whistle, winkie_spear, witch_umbrella)
from ch7_yard import (BUCKET_Z, DRUM_Z, castle_well, lion_cage, lion_cage_door, lion_cage_lock, lion_harness, straw_spill, well_bucket, well_drum, witch_tub)

# name: [(object, builder, location)], occlusion distance, close-up (centre, size) or None
PARTS = {
    "SM_GoldenCap": ([("SM_GoldenCap", golden_cap, (0, 0, 0))], 0.1, ((0.0, -0.2, 0.06), 0.14)),
    "SM_WitchUmbrella": ([("SM_WitchUmbrella", witch_umbrella, (0, 0, 0))], 0.05, ((-0.01, 0.0, 0.04), 0.16)),
    "SM_SilverWhistle": ([("SM_SilverWhistle", silver_whistle, (0, 0, 0))], 0.012, None),
    "SM_WinkieSpear": ([("SM_WinkieSpear", winkie_spear, (0, 0, 0))], 0.05, ((0.0, 0.0, 0.98), 0.42)),
    "SM_GiftAxe": ([("SM_GiftAxe", gift_axe, (0, 0, 0))], 0.04, ((0.05, 0.0, 0.8), 0.26)),
    "SM_GiftOilCan": ([("SM_GiftOilCan", gift_oil_can, (0, 0, 0))], 0.02, ((0.0, -0.05, 0.06), 0.13)),
    "SM_GiftStick": ([("SM_GiftStick", gift_stick, (0, 0, 0))], 0.02, ((0.0, 0.0, 0.93), 0.14)),
    "SM_GiftCollarLion": ([("SM_GiftCollarLion", gift_collar_lion, (0, 0, 0))], 0.04, ((0.0, -0.42, 0.0), 0.3)),
    "SM_GiftCollarToto": ([("SM_GiftCollarToto", gift_collar_toto, (0, 0, 0))], 0.012, None),
    "SM_GiftBracelet": ([("SM_GiftBracelet", gift_bracelet, (0, 0, 0))], 0.006, None),
    "SM_MonkeyKingChain": ([("SM_MonkeyKingChain", monkey_chain, (0, 0, 0))], 0.02, ((0.0, -0.16, -0.3), 0.16)),
    "SM_MonkeyKingRuff": ([("SM_MonkeyKingRuff", monkey_ruff, (0, 0, 0))], 0.08, None),
    "SM_LionCage": ([("SM_LionCage", lion_cage, (0, 0, 0))], 0.6, ((0.9, -1.6, 0.9), 1.6)),
    "SM_LionCageDoor": ([("SM_LionCageDoor", lion_cage_door, (0, 0, 0))], 0.15, None),
    "SM_LionCageLock": ([("SM_LionCageLock", lion_cage_lock, (0, 0, 0))], 0.03, None),
    "SM_CastleWell": ([("Well", castle_well, (0, 0, 0)), ("WellDrum", well_drum, (0, 0, DRUM_Z)), ("WellBucket", well_bucket, (0, 0, BUCKET_Z))], 0.5, ((0.3, -0.5, 1.5), 0.9)),
    "SM_StrawSpill": ([("SM_StrawSpill", straw_spill, (0, 0, 0))], 0.1, ((0.0, -0.3, 0.2), 0.7)),
    "SM_LionHarness": ([("SM_LionHarness", lion_harness, (0, 0, 0))], 0.1, ((0.45, -0.1, 0.05), 0.5)),
    "SM_WitchTub": ([("SM_WitchTub", witch_tub, (0, 0, 0))], 0.25, ((0.55, -0.3, 0.4), 0.5)),
}

# base colour, metallic, roughness: stand-ins for what Ch7PropArt.cs makes on YBR/OzCityStone.
LOOK = {"C7_Gold": ((1.0, 0.66, 0.22), 1.0, 0.26), "C7_GoldAged": ((0.5, 0.29, 0.07), 1.0, 0.42), "C7_Silver": ((0.93, 0.93, 0.95), 1.0, 0.16), "C7_Iron": ((0.075, 0.072, 0.075), 0.75, 0.52),
        "C7_Steel": ((0.6, 0.6, 0.62), 1.0, 0.3), "C7_Brass": ((0.78, 0.55, 0.2), 1.0, 0.34), "C7_Oak": ((0.27, 0.16, 0.08), 0.0, 0.62), "C7_Ash": ((0.5, 0.38, 0.23), 0.0, 0.6),
        "C7_Ebony": ((0.025, 0.02, 0.018), 0.0, 0.22), "C7_Cloth": ((0.035, 0.035, 0.04), 0.0, 0.72), "C7_Stone": ((0.3, 0.28, 0.24), 0.0, 0.85), "C7_Slate": ((0.08, 0.09, 0.1), 0.0, 0.62),
        "C7_Rope": ((0.44, 0.34, 0.19), 0.0, 0.9), "C7_Straw": ((0.9, 0.7, 0.28), 0.0, 0.85), "C7_StrawDark": ((0.56, 0.4, 0.14), 0.0, 0.9), "C7_Leather": ((0.15, 0.08, 0.04), 0.0, 0.55), "C7_Silk": ((0.3, 0.02, 0.04), 0.0, 0.45),
        "C7_Rag": ((0.74, 0.58, 0.12), 0.0, 0.9), "C7_Fur": ((0.86, 0.82, 0.72), 0.0, 0.92), "C7_Dark": ((0.008, 0.008, 0.008), 0.0, 0.8), "C7_Diamond": ((0.95, 0.97, 1.0), 0.7, 0.04),
        "C7_Ruby": ((0.62, 0.015, 0.05), 0.35, 0.06), "C7_Emerald": ((0.02, 0.45, 0.17), 0.35, 0.06)}


def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        rgb, metal, rough = LOOK.get(name, ((0.5, 0.5, 0.5), 0.0, 0.5))
        b.inputs["Base Color"].default_value = (*rgb, 1)
        b.inputs["Metallic"].default_value = metal
        b.inputs["Roughness"].default_value = rough
        out.append(m)
    return out


def build(part):
    B.clean_scene()
    mats = materials()
    obs = []
    for obname, fn, at in PARTS[part][0]:
        mb = fn(obname)
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = obname
        ob.location = at
        obs.append(ob)
        print(f"{part}/{obname}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


def box_uv(ob):
    """What has a grain or a surface gets UVs in metres, so its texture rides on it when it moves: each piece on its own patch, the texture's U along the piece's length. Metal and gems keep theirs."""
    grained = {"C7_Oak", "C7_Ash", "C7_Stone", "C7_Slate", "C7_Cloth", "C7_Rag", "C7_Leather"}
    slots = [m.name for m in ob.data.materials]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    uv = bm.loops.layers.uv.active
    faces = [f for f in bm.faces if slots[f.material_index] in grained]
    # Pieces: hard edges split their vertices, so what's joined is told by place.
    parent = {}

    def find(a):
        while parent.setdefault(a, a) != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    key = lambda v: (round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4))
    for f in faces:
        first = find(key(f.verts[0]))
        for v in f.verts[1:]:
            parent[find(key(v))] = first
    pieces = {}
    for f in faces:
        pieces.setdefault(find(key(f.verts[0])), []).append(f)
    rng = random.Random(5)
    for part in pieces.values():
        co = [v.co for f in part for v in f.verts]
        size = [max(c[i] for c in co) - min(c[i] for c in co) for i in range(3)]
        long = size.index(max(size))
        shift = (rng.random() * 4.0, rng.random() * 4.0)
        for f in part:
            n = [abs(c) for c in f.normal]
            flat = n.index(max(n))
            rest = [i for i in range(3) if i != flat]
            u_axis = long if long != flat else rest[0]
            v_axis = next(i for i in rest if i != u_axis)
            for loop in f.loops:
                loop[uv].uv = (loop.vert.co[u_axis] + shift[0], loop.vert.co[v_axis] + shift[1])
    bm.to_mesh(ob.data)
    bm.free()


def bounds(obs):
    pts = [ob.matrix_world @ Vector(c) for ob in obs for c in ob.bound_box]
    lo = Vector((min(p[i] for p in pts) for i in range(3)))
    hi = Vector((max(p[i] for p in pts) for i in range(3)))
    return lo, hi


def sheet(folder, only):
    os.makedirs(folder, exist_ok=True)
    for part in PARTS:
        if only and part not in only:
            continue
        obs = build(part)
        lo, hi = bounds(obs)
        print(part, "size", [round(hi[i] - lo[i], 3) for i in range(3)])
        centre, size = (lo + hi) / 2, (hi - lo).length
        B.sky_world(top=(0.3, 0.33, 0.38), horizon=(0.62, 0.56, 0.46), strength=0.8)
        B.sun(azimuth_deg=215, elevation_deg=42, energy=3.0)
        views = [("a", centre + Vector((0.62, -1.0, 0.5)).normalized() * size * 1.65, centre), ("b", centre + Vector((-1.0, -0.35, 0.3)).normalized() * size * 1.65, centre)]
        close = PARTS[part][2]
        if close:
            at, reach = Vector(close[0]), close[1]
            views.append(("c", at + Vector((0.45, -1.0, 0.25)).normalized() * reach * 2.2, at))
        else:
            views.append(("c", centre + Vector((0.2, -0.7, -0.75)).normalized() * size * 0.95, centre))
        for tag, eye, target in views:
            B.camera(tuple(eye), tuple(target), 50.0)
            bpy.context.scene.camera.data.clip_start = 0.002
            B.render(f"{folder}/{part}_{tag}.png", 620, 620, 28)


def export(folder, only):
    os.makedirs(folder, exist_ok=True)
    for part in PARTS:
        if only and part not in only:
            continue
        obs = build(part)
        B.sky_world(strength=1.0)
        for ob in obs:
            box_uv(ob)
            bake_ao(ob, samples=32, distance=PARTS[part][1])
        bpy.ops.object.select_all(action="DESELECT")
        for ob in obs:
            ob.select_set(True)
        path = os.path.join(folder, part + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP",
                                 colors_type="SRGB", prioritize_active_color=True)
        print(part, round(os.path.getsize(path) / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    if "--sheet" in args:
        sheet(args[args.index("--sheet") + 1], only)
    elif "--export" in args:
        export(args[args.index("--export") + 1], only)
