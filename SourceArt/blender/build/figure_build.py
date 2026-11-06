"""Chapter 1's story figures from Tripo (Smart Mesh P2.0 multiview, textured, auto-rigged with
Tripo's Mixamo skeleton): the Witch of the North and a Munchkin, made ready for Unity.

- Scaled to their height in the book's world (Tripo hands them over 1 m tall).
- The Witch's pointed cap, brim bells and all, is cut off into its own static mesh: in the story
  she takes it off, balances it on her nose and it turns into a slate. Its origin is the centre of
  the brim, so Unity can tip it from there; the brim centre (on the model, in metres) is printed.
- Exported as FBX with the house/yard settings (-Z forward, Y up), skeleton names kept
  (mixamorig:*), so Unity can map them as Humanoid and play the shared clips.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/figure_build.py -- --root D:/GameDev/YellowBrickRoad
"""
import math
import os
import shutil
import sys

import bmesh
import bpy
from mathutils import Vector

FIGURES = {
    # name: (Tripo folder, height in metres hat and all, Unity folder, hat cut height on the 1 m model or None)
    # The book has the Munchkins "about as tall as Dorothy", and the Witch too; Dorothy is a
    # twelve-year-old of 1.45 m (2026-10-27). The Munchkins' tall hats count in their heights. The Witch's
    # hat is cut off into a prop, so her figure is her body alone: at 1.59 m hat and all she stood 1.30 m
    # without it, a head below Dorothy, which the user had ruled out ("not shorter than Dorothy"); 1.80 m
    # hat and all puts her body at about 1.47 m.
    "WitchNorth": ("witch_north", 1.80, "Witch", 0.755),
    "Munchkin": ("munchkin", 1.65, "Munchkin", None),
    # ART-127: the other two Munchkins' faces; built once their Tripo exports are in SourceArt/tripo/.
    "MunchkinElder": ("munchkin_elder", 1.62, "Munchkin", None),
    "MunchkinMoustache": ("munchkin_moustache", 1.65, "Munchkin", None),
    # ART-124 altB v2: the first Munchkin remade with a clean back of the head (the old one had a face there too).
    "MunchkinThird": ("munchkin_third", 1.65, "Munchkin", None),
    # The twelve-year-old Dorothy (ART-129). Straight from Tripo her skeleton is in centimetres under a
    # 0.01 root, and Unity's Humanoid avatar took those as metres (human scale 71.6 instead of ~0.72): every
    # clip played her 100 m tall. Exported from here like the others, her bones are in metres.
    # 2026-10-28: the user had GPT redraw her (ART-130 dorothy14 v2) and ruled that EVERY Dorothy uses that one
    # model, so the Kansas and the Oz Dorothy are both built from the dorothy14_oz Tripo export.
    "Dorothy": ("dorothy14_oz", 1.45, "Dorothy", None),
    # ART-130: the same girl in her Oz clothes (blue gingham, pink sunbonnet, silver shoes); Chapter 1 swaps
    # her in when she dresses at the washstand.
    "DorothyOz": ("dorothy14_oz", 1.45, "Dorothy", None),
    # Chapter 8: she lost the silver shoes in the desert and comes home in her stockings. The same dress and rig; slim_feet below.
    "DorothyStockings": ("dorothy14_oz", 1.45, "Dorothy", None),
    # N-175 (2026-11-06): the same two without the sunbonnet, hair in its place, for the Golden Cap (figure_barehead.py).
    "DorothyBareHead": ("dorothy14_oz", 1.45, "Dorothy", None),
    "DorothyStockingsBareHead": ("dorothy14_oz", 1.45, "Dorothy", None),
    # ART-189: the same girl in Kansas (faded grey-rose print dress, old boots, braids, no bonnet) for the prologue;
    # her own Tripo model since the bonnet of the other one is fused to the head. Skirt bones as for the others.
    "DorothyKansas": ("dorothy_kansas_v2", 1.45, "Dorothy", None),   # ART-189 v2 (2026-10-29): hair tied at the nape, apron; v1 had braids
    # ART-134: the Tin Woodman (Chapter 3), a head taller than Dorothy; funnel hat included in his height.
    "TinWoodman": ("tin_woodman", 1.80, "TinWoodman", None),
    # ART-132 v4: the Scarecrow (Chapter 2), blank face for the FaceExpression decal; hat included in his height.
    "Scarecrow": ("scarecrow", 1.70, "Scarecrow", None),
    # ART-191/192 (prologue, T-pose v3 of ART-013/014; built once their Tripo exports are in SourceArt/tripo/):
    # Uncle Henry, 1.78 m hat and all (ART-191; commander, 2026-10-28: 1.85 stood too tall beside Dorothy), and Aunt Em, about 1.62 m with
    # her hair bun on top. (A try from the A-pose v2 images was stopped by the commander, 2026-10-28.)
    "Henry": ("henry", 1.78, "Henry", None),
    "Em": ("em_h31", 1.68, "Em", None),   # H3.1 from the front view only (2026-10-29): P2.0 multiview gave her a second face three times
    # ART-167: the Guardian of the Gates (Chapter 6), 1.75 m without the hat per EMERALD_CITY_ASSETS; his top hat adds ~0.2 m.
    "Guardian": ("ec_gateguardian", 1.95, "Guardian", None),
    # ART-168: the soldier with the green whiskers, 1.8 m, his shako and the musket on his back included (2.0 m in all).
    "Soldier": ("ec_soldier", 2.0, "Soldier", None),
    # ART-166: Oz himself, the little old man, bald, 1.6 m.
    "LittleOldMan": ("oz_littleoldman", 1.6, "LittleOldMan", None),
    # ART-198..201 (2026-10-30): the Emerald City's people, T-pose four-view sheets. Heights with headwear.
    "Maid": ("ec_maid", 1.65, "Maid", None),
    "CitizenM": ("ec_citizen_m", 1.75, "Citizen", None),
    "CitizenF": ("ec_citizen_f", 1.65, "Citizen", None),
    "Child": ("ec_child", 1.1, "Citizen", None),
    # ART-251, ART-249 (N-110, 2026-11-06): the two walking townsmen the credits ran to; heights with headwear.
    "Carter": ("ec_carter", 1.78, "Citizen", None),
    "HatSeller": ("ec_hat_seller", 1.85, "Citizen", None),
    # ART-247..258 (N-110, 2026-11-06, Tripo second account): the rest of the townspeople. Heights with headwear. The ones in
    # long skirts only stand or sit, so they get no skirt chains.
    "Boy": ("ec_boy", 1.38, "Citizen", None),
    "Tailor": ("ec_tailor", 1.70, "Citizen", None),
    "OldGentleman": ("ec_old_gentleman", 1.68, "Citizen", None),
    "LemonadeSeller": ("ec_lemonade_seller", 1.65, "Citizen", None),
    "FineLady": ("ec_fine_lady", 1.66, "Citizen", None),
    "PopcornGranny": ("ec_popcorn_granny", 1.45, "Citizen", None),
    "SweetShopWoman": ("ec_sweet_shop_woman", 1.55, "Citizen", None),
    "YoungMother": ("ec_young_mother", 1.62, "Citizen", None),
    "ShopGirl": ("ec_shop_girl", 1.58, "Citizen", None),
    "Girl": ("ec_girl", 1.25, "Citizen", None),
    # ART-268, ART-270 (Chapter 7, N-157). The Monkey King is this monkey scaled up, with the modeller's small pieces.
    "WingedMonkey": ("ch7_winged_monkey", 1.2, "WingedMonkey", None),
    "Winkie": ("ch7_winkie", 1.65, "Winkie", None),
    # ART-267 v3 (2026-11-06): the Wicked Witch of the West, shorter than Dorothy; two eyes, one blind. Her umbrella is the modeller's prop.
    "WickedWitch": ("ch7_wicked_witch", 1.3, "WickedWitch", None),
    # ART-291 (Chapter 8, 2026-11-06): Glinda the Good Witch of the South, 1.72 m, a long white gown. Tripo on the second account.
    "Glinda": ("ch8_glinda", 1.72, "Glinda", None),
}

# Tripo left loose bits floating beside some figures (2026-10-30: a small knob beside the townsman, a long thin rod
# through the maid's head). For these, every loose part with under STRAY_FRACTION of the mesh's vertices that lies
# for the most part (its median vertex) farther than STRAY_DISTANCE (on the 1 m model) from every bone is deleted
# before the figure is sized, unless it sits on the clothes (buttons, flaps: most of its vertices within 1 cm of another
# part); a rod through the head is near a bone, and the head, only where it crosses it.
STRAY_CLEANUP = {"Maid", "CitizenM"}   # only where a stray was seen; on the child it took small real details
STRAY_FRACTION = 0.05
STRAY_DISTANCE = 0.12


def remove_strays(armature, body):
    """Deletes small loose parts that lie away from the skeleton (see STRAY_CLEANUP)."""
    import bmesh as _bm
    aw = armature.matrix_world
    segs = [(aw @ b.head_local, aw @ b.tail_local) for b in armature.data.bones]
    mw = body.matrix_world
    bm = _bm.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    from mathutils import kdtree
    tree = kdtree.KDTree(len(bm.verts))
    for v in bm.verts:
        tree.insert(mw @ v.co, v.index)
    tree.balance()
    seen = set()
    doomed = []
    total = len(bm.verts)
    for v in bm.verts:
        if v.index in seen:
            continue
        part, stack = [], [v]
        seen.add(v.index)
        while stack:
            u = stack.pop()
            part.append(u)
            for e in u.link_edges:
                w = e.other_vert(u)
                if w.index not in seen:
                    seen.add(w.index)
                    stack.append(w)
        if len(part) >= STRAY_FRACTION * total:
            continue
        def near(c):
            best = 9.0
            for a, b in segs:
                ab = b - a
                t = max(0.0, min(1.0, (c - a).dot(ab) / max(1e-9, ab.length_squared)))
                best = min(best, (c - (a + ab * t)).length)
            return best
        dists = sorted(near(mw @ u.co) for u in part)
        # Buttons and flaps sit on the clothes: most of their vertices have another part's vertex within 1 cm.
        own = {u.index for u in part}
        touching = sum(1 for u in part if any(i not in own for _, i, _ in tree.find_range(mw @ u.co, 0.01)))
        # ...and a part that floats free stands well off everything else: most vertices with nothing within 3 cm.
        clear = sum(1 for u in part if not any(i not in own for _, i, _ in tree.find_range(mw @ u.co, 0.03)))
        if dists[len(dists) // 2] > STRAY_DISTANCE and touching < 0.3 * len(part) and clear > 0.5 * len(part):
            cs = [mw @ u.co for u in part]
            size = max(max(c[i] for c in cs) - min(c[i] for c in cs) for i in range(3))
            mid = sum(cs, Vector()) / len(cs)
            print(f"[figure_build] stray part: {len(part)} vertices, {size:.3f} long, at ({mid.x:.2f}, {mid.y:.2f}, {mid.z:.2f}), median {dists[len(dists) // 2]:.3f} from the bones")
            doomed.extend(part)
    if doomed:
        _bm.ops.delete(bm, geom=doomed, context="VERTS")
        bm.to_mesh(body.data)
        body.data.update()
    bm.free()
    print(f"[figure_build] removed {len(doomed)} stray vertices of {total}")


def import_rigged(root, folder):
    path = os.path.join(root, "SourceArt", "tripo", folder, f"{folder}_tripo_p2_v1_rigged.fbx")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    armature = next(o for o in new if o.type == "ARMATURE")
    body = next(o for o in new if o.type == "MESH")
    return armature, body, new


def cut_hat(body, cut):
    """Moves every loose part lying wholly above `cut` (world z) into its own unskinned object."""
    matrix = body.matrix_world
    bm = bmesh.new()
    bm.from_mesh(body.data)
    seen, hat_faces = set(), set()
    for v in bm.verts:
        if v.index in seen:
            continue
        island, stack = [], [v]
        seen.add(v.index)
        while stack:
            x = stack.pop()
            island.append(x)
            for e in x.link_edges:
                o = e.other_vert(x)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
        if min((matrix @ x.co).z for x in island) >= cut:
            for x in island:
                hat_faces.update(f.index for f in x.link_faces)
    bm.free()

    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    indices = hat_faces
    for poly in body.data.polygons:
        poly.select = poly.index in indices
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    hat = next(o for o in bpy.context.selected_objects if o != body)
    # A plain prop: no skin, no parent, transforms applied, origin at the brim's centre.
    for m in list(hat.modifiers):
        hat.modifiers.remove(m)
    hat.vertex_groups.clear()
    world = hat.matrix_world.copy()
    hat.parent = None
    hat.matrix_world = world
    bpy.ops.object.select_all(action="DESELECT")
    hat.select_set(True)
    bpy.context.view_layer.objects.active = hat
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    corners = [hat.matrix_world @ v.co for v in hat.data.vertices]
    lowest = min(c.z for c in corners)
    brim = Vector(((min(c.x for c in corners) + max(c.x for c in corners)) / 2,
                   (min(c.y for c in corners) + max(c.y for c in corners)) / 2, lowest))
    bpy.context.scene.cursor.location = brim
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    hat.name = "WitchHat"
    hat.data.name = "WitchHat"
    return hat, brim


def cap_head(body, centre, radii, hair_uv, hair_uv_span=0.0015):
    """Gives the head a rounded crown of hair where the hat came off.

    Tripo modelled no scalp under the hat: lifted off, it left a ragged, hollow shell (the user saw
    "a white bundle" on her head). Every head vertex above the dome's lowest tenth that lies outside
    it (the ragged rim) is drawn in under it, and a closed dome is joined on top: skinned wholly to
    the head bone, combed front to back in shallow ridges with a centre parting, and painted from
    the hair's cream round `hair_uv` (the texture is a patchwork with no clean strand to stretch).
    """
    matrix, inverse = body.matrix_world, body.matrix_world.inverted()
    head = body.vertex_groups["mixamorig:Head"]
    c, (rx, ry, rz) = Vector(centre), radii

    def reach(p):    # 1 on the dome's surface, more outside it
        d = p - c
        return ((d.x / rx) ** 2 + (d.y / ry) ** 2 + (d.z / rz) ** 2) ** 0.5

    for v in body.data.vertices:
        p = matrix @ v.co
        if p.z <= c.z + 0.1 * rz or not any(g.group == head.index and g.weight > 0.5 for g in v.groups):
            continue
        r = reach(p)
        if r > 0.96:
            v.co = inverse @ (c + (p - c) * (0.96 / r))

    bpy.ops.mesh.primitive_uv_sphere_add(segments=96, ring_count=32, radius=1.0, location=(0, 0, 0))
    dome = bpy.context.active_object
    bm = bmesh.new()
    bm.from_mesh(dome.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -1e-4], context="VERTS")
    for v in bm.verts:
        # Ridges across x (so they run front to back), a parting down the middle; both fade out at
        # the rim, where the dome meets her own hair.
        ridges = 0.5 + 0.5 * math.cos(v.co.x * math.pi * 9)
        parting = math.exp(-(v.co.x / 0.07) ** 2) * max(0.0, -v.co.y + 0.2)
        v.co *= 1 + (0.03 * ridges - 0.05 * parting) * min(1.0, v.co.z * 3)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        for loop in f.loops:
            loop[uv].uv = (hair_uv[0] + loop.vert.co.x * hair_uv_span, hair_uv[1] + loop.vert.co.y * hair_uv_span)
    bm.to_mesh(dome.data)
    bm.free()
    dome.data.uv_layers[0].name = body.data.uv_layers[0].name
    dome.scale = (rx, ry, rz)
    dome.location = c
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.shade_smooth()
    dome.vertex_groups.new(name=head.name).add(range(len(dome.data.vertices)), 1.0, "REPLACE")
    if body.data.materials:
        dome.data.materials.append(body.data.materials[0])

    bpy.ops.object.select_all(action="DESELECT")
    dome.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()


# Dorothy's skirt (2026-10-28, user playtest: "how can the shins go through the skirt?"). Tripo bound each half
# of the skirt wholly to one thigh, so the skirt followed the thighs but not the knees: the knee sits inside the
# skirt (0.42 m, hem 0.33 m) and when it bends the shin kicks back and up through the back panel and the sides.
# The skirt is re-weighted from its position, no new bones (the Humanoid skeleton stays as it is):
#   - down the skirt the share that follows the legs grows from 0 at the waist to SKIRT_LEG_SHARE at the hem,
#     the rest stays on the Hips;
#   - that share is split between the left and the right leg smoothly across the front and the back;
#   - on the back panel near the hem part of it goes to the shin (LeftLeg/RightLeg), so the hem lifts when
#     the shin kicks back.
SKIRT_LEG_SHARE = float(os.environ.get("SKIRT_LEG_SHARE", 0.9))     # at the hem (tried 0.65-0.9; 0.9 clips least)
SKIRT_SHIN_BACK = float(os.environ.get("SKIRT_SHIN_BACK", 0.6))    # of the leg share, on the back of the hem
SKIRT_SHIN_SIDE = float(os.environ.get("SKIRT_SHIN_SIDE", 0.5))     # how far round to the sides the shin share reaches (0 = back only, 1 = all round)
SKIRT_SHIN_RISE = float(os.environ.get("SKIRT_SHIN_RISE", 0.10))    # m above the knee the shin share starts
SKIRT_CURVE = float(os.environ.get("SKIRT_CURVE", 1.0))            # 0 = smoothstep down the skirt, 1 = linear (more leg at knee height)
SKIRT_SIDE_BLEND = 0.07     # m either side of the centre line over which left blends into right
SKIRT_SHIN_RADIUS = 0.075   # m from a shin bone: closer than this (and below the knee) is leg, not skirt
SKIRT_THIGH_RADIUS = 0.07   # m from a thigh bone, for a 1.45 m figure: closer than this is the thigh's skin, not skirt
# Dorothy's bell skirt drawn in where her hands swing past it (2026-10-30, user: her hands sank into the skirt and
# apron as she walked; commander chose this over more skirt bones): from just below the waist to mid-thigh the cloth
# stands this much less far out from the hips' axis, fading to nothing at the waist and at the knee, so the hem
# keeps its width for the legs. Never closer than SKIRT_NARROW_CLEAR outside the thigh's skin.
SKIRT_NARROW = float(os.environ.get("SKIRT_NARROW", "0.35"))
SKIRT_NARROW_CLEAR = 0.03

# Skirt bones (2026-10-28, commander's step 2): four bones under the Hips, front/back/left/right, from the waist
# to the hem. Not Humanoid bones, so the avatar is unchanged; Scripts/Gameplay/SkirtSpring.cs swings them clear
# of the thighs and shins every frame. SKIRT_MODE=weights falls back to the leg weights alone.
SKIRT_MODE = os.environ.get("SKIRT_MODE", "bones")
SKIRT_BONE_BLEND = float(os.environ.get("SKIRT_BONE_BLEND", 0.10))   # m below the waist over which the Hips hand over to the skirt bones
SKIRT_BONES = {   # name: outward direction (x, y) in Blender; her toes point -y, +x is her left
    "Skirt_Front": (0.0, -1.0),
    "Skirt_Back": (0.0, 1.0),
    "Skirt_Left": (1.0, 0.0),
    "Skirt_Right": (-1.0, 0.0),
}


def add_skirt_bones(armature, body, hips, waist, hem, shell):
    """Adds the four skirt bones under mixamorig:Hips: head on the body axis just under the waist, tail at the hem
    in its direction (the hem's radius measured there)."""
    from mathutils import Vector as V
    inv = armature.matrix_world.inverted()
    low = [c for _, c in shell if c.z < hem + 0.05]
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="EDIT")
    eb = armature.data.edit_bones
    parent = eb["mixamorig:Hips"]
    head = V((hips.x, hips.y, waist - 0.03))
    for name, (nx, ny) in SKIRT_BONES.items():
        sector = [c for c in low if ((c.x - hips.x) * nx + (c.y - hips.y) * ny) > 0.85 * ((c.x - hips.x) ** 2 + (c.y - hips.y) ** 2) ** 0.5]
        radius = sum(((c.x - hips.x) * nx + (c.y - hips.y) * ny) for c in sector) / max(len(sector), 1)
        tail = V((hips.x + nx * radius, hips.y + ny * radius, hem))
        b = eb.get(name) or eb.new(name)
        b.head = inv @ head
        b.tail = inv @ tail
        b.roll = 0.0
        b.parent = parent
        b.use_deform = True
        b.use_connect = False
        print(f"[figure_build] {name}: hem radius {radius:.3f} m")
    bpy.ops.object.mode_set(mode="OBJECT")


# Skirt chains (2026-11-05, N-85, the user: kneeling, her legs came through a skirt like a steel plate): four rigid bones can
# only swing as a cone from the waist, so a raised knee always pierced it. Dorothy now has SKIRT_CHAINS chains around her of
# SKIRT_SEGMENTS bones each, waist to hem; SkirtSpring lays each chain over the knee and lets it hang from there.
SKIRT_CHAINS = 16
SKIRT_SEGMENTS = 4


def skirt_chain_name(i, j):
    return f"Skirt_C{i:02d}_{j}"


def add_skirt_chains(armature, hips, waist, hem, shell):
    """Adds the chains under mixamorig:Hips, each following the skirt's measured surface (the outer fifth of it, so the
    apron counts) at its own angle; +x is her left and angle 0, +y behind her. Returns the heights of the rows of joints."""
    from mathutils import Vector as V
    zs = [waist - 0.03 - (waist - 0.03 - hem) * j / SKIRT_SEGMENTS for j in range(SKIRT_SEGMENTS + 1)]
    flat = [(c, math.atan2(c.y - hips.y, c.x - hips.x) % (2 * math.pi), ((c.x - hips.x) ** 2 + (c.y - hips.y) ** 2) ** 0.5) for _, c in shell]
    inv = armature.matrix_world.inverted()
    nodes = []
    for i in range(SKIRT_CHAINS):
        angle = 2 * math.pi * i / SKIRT_CHAINS
        row = []
        for z in zs:
            near = sorted(r for c, t, r in flat if abs(c.z - z) <= 0.03 and abs((t - angle + math.pi) % (2 * math.pi) - math.pi) < math.pi / SKIRT_CHAINS)
            row.append(near[int(len(near) * 0.8)] if near else None)
        for j in range(len(row)):
            if row[j] is None:
                row[j] = next((row[k] for k in list(range(j, len(row))) + list(range(j, -1, -1)) if row[k] is not None), 0.15)
        nodes.append([V((hips.x + r * math.cos(angle), hips.y + r * math.sin(angle), z)) for r, z in zip(row, zs)])
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="EDIT")
    eb = armature.data.edit_bones
    for i in range(SKIRT_CHAINS):
        for j in range(SKIRT_SEGMENTS):
            b = eb.new(skirt_chain_name(i, j))
            b.head = inv @ nodes[i][j]
            b.tail = inv @ nodes[i][j + 1]
            b.roll = 0.0
            b.parent = eb["mixamorig:Hips"] if j == 0 else eb[skirt_chain_name(i, j - 1)]
            b.use_deform = True
            b.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")
    print(f"[figure_build] {SKIRT_CHAINS} x {SKIRT_SEGMENTS} skirt chains, joints at z {[round(z, 3) for z in zs]}")
    return zs


SKIRT_CHAIN_BLEND = 0.05   # m below the waist over which the Hips hand over to the chains: a raised thigh comes up to about here


def tuck_hidden_cloth(body, reach=0.02, depth=0.07, amount=0.02):
    """N-85: where a chain bends over the knee the two layers of the Kansas dress meet and the dress shows through the apron in
    patches. Cloth lying right under another loose part (the apron) is drawn in towards her by `amount`, so the layers keep
    apart. (Deleting those faces instead left see-through gaps along the apron's edge and hem.)"""
    import bmesh as _bm
    import numpy as np
    mw = body.matrix_world
    inv = mw.inverted()
    names = {g.index: g.name for g in body.vertex_groups}
    bm = _bm.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    layer = body.data.vertices
    island = {}
    for v in bm.verts:
        if v.index in island:
            continue
        stack = [v]
        island[v.index] = v.index
        while stack:
            u = stack.pop()
            for e in u.link_edges:
                w = e.other_vert(u)
                if w.index not in island:
                    island[w.index] = v.index
                    stack.append(w)
    bm.free()
    cloth = [v.index for v in layer if sum(g.weight for g in v.groups if names[g.group].startswith("Skirt_")) > 0.2]
    pos = np.array([list(mw @ layer[i].co) for i in cloth])
    isl = np.array([island[i] for i in cloth])
    axis = pos[:, :2].mean(axis=0)
    flat = pos[:, :2] - axis
    rad = np.maximum(np.hypot(flat[:, 0], flat[:, 1]), 1e-4)
    unit = flat / rad[:, None]
    moved = 0
    for k, i in enumerate(cloth):
        near = np.linalg.norm(unit - unit[k], axis=1) * rad[k]
        mask = (near < reach) & (np.abs(pos[:, 2] - pos[k, 2]) < reach) & (isl != isl[k]) & (rad - rad[k] > 0.001) & (rad - rad[k] < depth)
        if mask.any():
            c = mw @ layer[i].co
            c.x -= unit[k, 0] * amount
            c.y -= unit[k, 1] * amount
            layer[i].co = inv @ c
            moved += 1
    body.data.update()
    print(f"[figure_build] hidden cloth: {moved} of {len(cloth)} cloth vertices tucked in under another layer; {len(set(isl.tolist()))} islands")


def skirt_chain_weights(c, hips, waist, zs):
    """A shell point's weights: smoothly between the two chains either side of it and, near a joint, the two bones meeting
    there; the Hips keep the cloth at the waist. {bone name: weight}."""
    u = min(1.0, max(0.0, (waist - c.z) / SKIRT_CHAIN_BLEND))
    u = u * u * (3 - 2 * u)
    t = (math.atan2(c.y - hips.y, c.x - hips.x) % (2 * math.pi)) / (2 * math.pi) * SKIRT_CHAINS
    i0 = int(t) % SKIRT_CHAINS
    f = t - int(t)
    f = f * f * (3 - 2 * f)
    i1 = (i0 + 1) % SKIRT_CHAINS
    s = max(0.0, min(SKIRT_SEGMENTS - 1e-4, (zs[0] - c.z) / (zs[0] - zs[-1]) * SKIRT_SEGMENTS))
    k = int(s)
    g = s - k
    along = [(k, 1.0)]
    if g < 0.3 and k > 0:
        along = [(k, 0.5 + g / 0.6), (k - 1, 0.5 - g / 0.6)]
    elif g > 0.7 and k < SKIRT_SEGMENTS - 1:
        along = [(k, 0.5 + (1 - g) / 0.6), (k + 1, 0.5 - (1 - g) / 0.6)]
    w = {"mixamorig:Hips": 1.0 - u}
    for chain, cw in ((i0, 1 - f), (i1, f)):
        for bone, bw in along:
            w[skirt_chain_name(chain, bone)] = u * cw * bw
    return w


def narrow_skirt(body, hips, waist, knee_z, thighs, near, thigh_radius, shell, amount):
    """Draws the skirt shell in towards the hips' axis by up to `amount` (a fraction of its distance out) in the band
    her hands swing through: full from 4 cm below the hips to mid-thigh, smoothly to nothing at the waist and at the
    knee. Horizontal and sideways only; apron and dress at one height shrink alike, so the apron stays on top. A point that would
    come within SKIRT_NARROW_CLEAR of the thigh's skin stops short. Returns the shell with the new positions."""
    top = hips.z - 0.04
    mid = (thighs[0][0].z + thighs[0][1].z) / 2

    def smooth(x):
        x = max(0.0, min(1.0, x))
        return x * x * (3 - 2 * x)

    inv = body.matrix_world.inverted()
    out = []
    moved = 0
    for v, c in shell:
        if c.z >= top:
            k = smooth((waist - c.z) / max(1e-4, waist - top))
        elif c.z >= mid:
            k = 1.0
        else:
            k = smooth((c.z - knee_z) / max(1e-4, mid - knee_z))
        if k <= 0:
            out.append((v, c))
            continue
        flat = Vector((c.x - hips.x, c.y - hips.y, 0.0))
        # Sideways only (x is her left-right): her hands pass at her sides, while the running knee needs the room
        # in front (drawing the front in too made the Run check's knee pokes rise by half).
        side = flat.x * flat.x / max(1e-8, flat.length_squared)
        s = 1.0 - amount * k * side
        while s < 1.0:
            p = Vector((hips.x, hips.y, c.z)) + flat * s
            if near(p, thighs) >= thigh_radius + SKIRT_NARROW_CLEAR:
                break
            s = min(1.0, s + 0.02)
        if s < 1.0:
            c = Vector((hips.x, hips.y, c.z)) + flat * s
            v.co = inv @ c
            moved += 1
        out.append((v, c))
    print(f"[figure_build] skirt drawn in by up to {amount:.0%} between z {mid:.3f} and {top:.3f}: {moved} vertices")
    return out


def straighten_arms(armature, body):
    """N-143: Tripo rigged the maid with her arms 18 degrees forward of a true T. The avatar takes that as its T-pose, so every clip
    held her arms that much too far forward and up, her hands at the waist and in the apron. Each arm is turned level with her
    shoulders' line, mesh and all, and that becomes the rest pose."""
    from mathutils import Matrix
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="POSE")
    for side in ("Left", "Right"):
        arm = armature.pose.bones[f"mixamorig:{side}Arm"]
        hand = armature.pose.bones[f"mixamorig:{side}Hand"]
        now = (hand.head - arm.head).normalized()
        level = now.copy()
        level.y = 0.0
        turn = now.rotation_difference(level.normalized()).to_matrix().to_4x4()
        arm.matrix = Matrix.Translation(arm.head) @ turn @ Matrix.Translation(-arm.head) @ arm.matrix
        bpy.context.view_layer.update()
    evaluated = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    posed = bpy.data.meshes.new_from_object(evaluated)
    for v, p in zip(body.data.vertices, posed.vertices):
        v.co = p.co
    bpy.data.meshes.remove(posed)
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()


def slim_feet(armature, body):
    """Chapter 8: a shoe painted as a sock still reads as a shoe. The shoe's vertices are drawn in towards the line from ankle to
    toe, narrower as a foot is, and its low heel and sole lip are pressed nearly flat to the ground."""
    from mathutils import Vector as V
    aw = armature.matrix_world
    mw = body.matrix_world
    inv = mw.inverted()
    names = {g.index: g.name for g in body.vertex_groups}
    bones = armature.data.bones
    moved = 0
    floor = min((mw @ v.co).z for v in body.data.vertices)
    for side in ("Left", "Right"):
        ankle = aw @ bones[f"mixamorig:{side}Foot"].head_local
        toe = aw @ bones[f"mixamorig:{side}ToeBase"].head_local
        along = V((toe.x - ankle.x, toe.y - ankle.y, 0)).normalized()
        for v in body.data.vertices:
            w = sum(g.weight for g in v.groups if side + "Foot" in names[g.group] or side + "Toe" in names[g.group])
            if w <= 0.5:
                continue
            c = mw @ v.co
            flat = V((c.x - ankle.x, c.y - ankle.y, 0))
            a = flat.dot(along)
            lateral = flat - along * a
            height = c.z - floor
            # Most at the sole, none at the top of the sock.
            k = max(0.0, min(1.0, 1.0 - height / 0.09))
            if a < 0:
                a *= 1.0 - 0.18 * k         # the heel, no shoe's counter behind it
            n = V((ankle.x, ankle.y, 0)) + along * a + lateral * (1.0 - 0.2 * k)
            z = floor + height * (0.45 if height < 0.03 else 1.0) + (0.0135 * 0 if height < 0.03 else -0.0165 * k)
            v.co = inv @ V((n.x, n.y, max(z, floor)))
            moved += 1
    # Don't smooth the feet to lose the strap's ridge (tried 2026-11-06): the shoe and the foot are separate shells and tear apart.
    print(f"[figure_build] slim_feet: {moved} vertices")


def straighten_legs(armature, body):
    """N-143: Tripo's maid stands with her feet 30 cm apart, and the avatar takes that as straight legs too: in every clip her legs
    opened that much wider, half a metre at the shoes when standing, pushing the cloth out at her sides. Each leg is turned to hang
    straight down from its hip, shoe still flat, and that becomes the rest pose. Run this after skirt_weights, so the cloth, by then
    on the chains, stays as it is.
    """
    from mathutils import Matrix
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="POSE")
    for side in ("Left", "Right"):
        leg = armature.pose.bones[f"mixamorig:{side}UpLeg"]
        foot = armature.pose.bones[f"mixamorig:{side}Foot"]
        flat = foot.matrix.copy()
        now = (foot.head - leg.head).normalized()
        down = now.copy()
        down.x = 0.0
        turn = now.rotation_difference(down.normalized()).to_matrix().to_4x4()
        leg.matrix = Matrix.Translation(leg.head) @ turn @ Matrix.Translation(-leg.head) @ leg.matrix
        bpy.context.view_layer.update()
        foot.matrix = Matrix.Translation(foot.head) @ flat.to_3x3().to_4x4()
        bpy.context.view_layer.update()
    evaluated = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    posed = bpy.data.meshes.new_from_object(evaluated)
    for v, p in zip(body.data.vertices, posed.vertices):
        v.co = p.co
    bpy.data.meshes.remove(posed)
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()


def skirt_weights(armature, body, floor=0.2, narrow=0.0, chains=False):
    """Re-weights the skirt shell of a Dorothy model, or the Witch's robe (bones mixamorig:*), from the waist down
    to `floor` m (the Witch's robe reaches 0.17 m, so hers goes to the ground; shoes are left out by their Foot/Toe
    weights). Returns (vertex count, waist z, hem z)."""
    bones = armature.data.bones
    aw = armature.matrix_world
    hips = aw @ bones["mixamorig:Hips"].head_local
    knee_z = (aw @ bones["mixamorig:LeftLeg"].head_local).z
    mw = body.matrix_world
    names = {g.index: g.name for g in body.vertex_groups}
    groups = {n: body.vertex_groups.get(n) or body.vertex_groups.new(name=n) for n in (
        "mixamorig:Hips", "mixamorig:LeftUpLeg", "mixamorig:RightUpLeg", "mixamorig:LeftLeg", "mixamorig:RightLeg")}
    waist = hips.z + 0.06
    # A vertex is leg (kept as Tripo weighted it) when it lies close to a shin bone; everything else from the
    # waist down that is not hand or arm is skirt. (Going by the dominant group left part of the hem on the
    # shins, and those vertices tore into spikes when the shin kicked back.)
    shins = []
    for side in ("Left", "Right"):
        b = bones[f"mixamorig:{side}Leg"]
        shins.append((aw @ b.head_local, aw @ b.tail_local))

    thighs = []
    for side in ("Left", "Right"):
        b = bones[f"mixamorig:{side}UpLeg"]
        thighs.append((aw @ b.head_local, aw @ b.tail_local))

    def near(c, segments):
        best = 9.0
        for a, b in segments:
            ab = b - a
            t = max(0.0, min(1.0, (c - a).dot(ab) / ab.length_squared))
            best = min(best, (c - (a + ab * t)).length)
        return best

    def near_shin(c):
        return near(c, shins)

    # The thighs' skin inside the dress stays on the legs too (2026-10-28, the user: from below, her legs bent in
    # the sprint; the skirt bones had been carrying the thigh skin with the cloth). A thigh's radius scales with
    # the figure's height (7 cm for Dorothy at 1.45 m).
    thigh_radius = SKIRT_THIGH_RADIUS * max((mw @ v.co).z for v in body.data.vertices) / 1.45

    shell = []
    for v in body.data.vertices:
        c = mw @ v.co
        if c.z > waist or c.z < floor:
            continue
        dom = max(v.groups, key=lambda g: g.weight, default=None)
        dn = names.get(dom.group, "") if dom is not None else ""
        if any(k in dn for k in ("Hand", "Arm", "Shoulder", "Spine", "Foot", "Toe")):
            continue
        if c.z < knee_z + 0.03 and near_shin(c) < SKIRT_SHIN_RADIUS:
            continue     # the shin itself
        if c.z < waist - 0.05 and near(c, thighs) < thigh_radius:
            continue     # the thigh itself
        shell.append((v, c))
    hem = min(c.z for _, c in shell)
    if narrow > 0:
        shell = narrow_skirt(body, hips, waist, knee_z, thighs, near, thigh_radius, shell, narrow)
    skirt_bones = SKIRT_MODE == "bones" and not chains
    zs = None
    if chains:
        zs = add_skirt_chains(armature, hips, waist, hem, shell)
        groups.update({n: body.vertex_groups.new(name=n) for n in (skirt_chain_name(i, j) for i in range(SKIRT_CHAINS) for j in range(SKIRT_SEGMENTS))})
    if skirt_bones:
        add_skirt_bones(armature, body, hips, waist, hem, shell)
        groups.update({n: body.vertex_groups.get(n) or body.vertex_groups.new(name=n) for n in SKIRT_BONES})
    for v, c in shell:
        t = min(1.0, max(0.0, (waist - c.z) / (waist - hem)))
        t = SKIRT_CURVE * t + (1 - SKIRT_CURVE) * t * t * (3 - 2 * t)   # little at the waist
        leg = SKIRT_LEG_SHARE * t
        dx, dy = c.x - hips.x, c.y - hips.y
        r = max((dx * dx + dy * dy) ** 0.5, 1e-6)
        u = min(1.0, max(0.0, (dx + SKIRT_SIDE_BLEND) / (2 * SKIRT_SIDE_BLEND)))
        left = u * u * (3 - 2 * u)                                # +x is her left
        cosb = dy / r                                             # +y is behind her (her toes point -y)
        back = min(1.0, max(0.0, (cosb + SKIRT_SHIN_SIDE) / (1.0 + SKIRT_SHIN_SIDE)))
        below_knee = min(1.0, max(0.0, (knee_z + SKIRT_SHIN_RISE - c.z) / 0.08))
        shin = SKIRT_SHIN_BACK * back * below_knee
        for g in v.groups:
            body.vertex_groups[g.group].remove([v.index])
        if chains:
            w = skirt_chain_weights(c, hips, waist, zs)
        elif skirt_bones:
            # Each skirt bone takes the share in its direction (cos^2 over four directions 90 degrees apart
            # sums to 1); SkirtSpring swings the bones clear of the legs at run time. The bones pivot at the
            # waist, so the skirt moves with them as a rigid cone: all of it below a short blend at the waist
            # (the linear ramp of the leg weights left the cloth at knee height half on the Hips, and the knees
            # came through there).
            u = min(1.0, max(0.0, (waist - c.z) / SKIRT_BONE_BLEND))
            leg = u * u * (3 - 2 * u)
            w = {"mixamorig:Hips": 1.0 - leg}
            for bname, (nx, ny) in SKIRT_BONES.items():
                cos = max(0.0, (dx * nx + dy * ny) / r)
                w[bname] = leg * cos * cos
        else:
            w = {
                "mixamorig:Hips": 1.0 - leg,
                "mixamorig:LeftUpLeg": leg * left * (1 - shin),
                "mixamorig:RightUpLeg": leg * (1 - left) * (1 - shin),
                "mixamorig:LeftLeg": leg * left * shin,
                "mixamorig:RightLeg": leg * (1 - left) * shin,
            }
        for n, val in w.items():
            if val > 1e-4:
                groups[n].add([v.index], val, "REPLACE")
    return len(shell), waist, hem


STUMP_Y = -0.045   # the jacket's back lies in front of this between her shoulder blades (she stands a little forward of y = 0)


def mend_citizen_f_back(body):
    """N-110 (2026-11-05, the user: a woman with a hand growing out of her back): Tripo gave the townswoman a loose hand on
    the end of a stump sticking 50 cm straight out between her shoulder blades. Both go. Works on the sized figure, metres;
    she faces -y."""
    import bmesh as _bm
    mw = body.matrix_world
    bm = _bm.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    seen = set()
    hand = None
    for v in bm.verts:
        if v.index in seen:
            continue
        part, stack = [], [v]
        seen.add(v.index)
        while stack:
            u = stack.pop()
            part.append(u)
            for e in u.link_edges:
                w = e.other_vert(u)
                if w.index not in seen:
                    seen.add(w.index)
                    stack.append(w)
        if all((mw @ u.co).y > 0.15 and abs((mw @ u.co).x) < 0.1 and 1.15 < (mw @ u.co).z < 1.3 for u in part):
            hand = part
    if hand is None:
        raise RuntimeError("CitizenF: the loose hand was not found")
    _bm.ops.delete(bm, geom=hand, context="VERTS")
    bm.verts.ensure_lookup_table()
    pos = {v: mw @ v.co for v in bm.verts}
    # The stump: everything standing behind the jacket between the shoulder blades. Its hole is closed with one face
    # that takes a single texel of the plain jacket lower down; nothing on the jacket itself moves.
    stump = [v for v, c in pos.items() if abs(c.x) < 0.13 and 1.12 < c.z < 1.34 and c.y > STUMP_Y]
    uv = bm.loops.layers.uv.active
    plain = min((v for v, c in pos.items() if -0.2 < c.y < STUMP_Y), key=lambda v: pos[v].x ** 2 + (pos[v].z - 1.05) ** 2)
    colour = plain.link_loops[0][uv].uv.copy()
    _bm.ops.delete(bm, geom=stump, context="VERTS")
    edges = [e for e in bm.edges if e.is_boundary and abs((mw @ e.verts[0].co).x) < 0.2 and 1.05 < (mw @ e.verts[0].co).z < 1.4]
    filled = _bm.ops.holes_fill(bm, edges=edges, sides=0)["faces"]
    for f in filled:
        for l in f.loops:
            l[uv].uv = colour
    bm.normal_update()
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    print(f"[figure_build] CitizenF: hand removed ({len(hand)} vertices), stump gone ({len(stump)} vertices), {len(filled)} faces close the hole")


def export(objects, path, armature=True):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=not armature, mesh_smooth_type="FACE", use_armature_deform_only=True,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False)


OUT = None   # --out <folder>: write there instead of the Unity folder, to look before it goes in


def build(root, only=None):
    for name, (folder, height, unity_folder, cut) in FIGURES.items():
        if only and name not in only:
            continue
        if not os.path.isdir(os.path.join(root, "SourceArt", "tripo", folder)):
            print(f"[figure_build] {name}: no Tripo export in SourceArt/tripo/{folder} yet, skipped")
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        armature, body, _ = import_rigged(root, folder)
        if name in STRAY_CLEANUP:
            remove_strays(armature, body)
        hat, brim = (None, None)
        if cut is not None:
            hat, brim = cut_hat(body, cut)
            # Her crown, sized to the head under the hat (1 m model, -y forward); the hair's cream
            # comes from the texture at this UV.
            cap_head(body, (0.0, 0.008, 0.765), (0.097, 0.088, 0.052), (0.8338, 0.5182))
        # To size: the armature carries the body; the hat is scaled about the world origin with it.
        armature.scale = armature.scale * height
        if hat is not None:
            hat.scale = hat.scale * height
            hat.location = hat.location * height
            print(f"[figure_build] {name} hat brim centre (Blender, m): {tuple(round(v * height, 4) for v in brim)}")
        bpy.context.view_layer.update()
        if name == "CitizenF":
            mend_citizen_f_back(body)
        if name.startswith("Dorothy") or name == "WitchNorth":
            # 2026-10-28: the Witch's robe was skinned to both legs and tore open between them when she walked
            # (Chapter 1 playtest); it gets Dorothy's skirt bones and SkirtSpring too.
            n, waist, hem = skirt_weights(armature, body, 0.0 if name == "WitchNorth" else 0.2,
                                          0.0 if name == "WitchNorth" else SKIRT_NARROW, chains=name.startswith("Dorothy"))
            print(f"[figure_build] {name}: skirt re-weighted, {n} vertices, waist {waist:.3f} m, hem {hem:.3f} m")
            if name == "DorothyKansas":
                tuck_hidden_cloth(body)
            if name.startswith("DorothyStockings"):
                slim_feet(armature, body)
            if name.endswith("BareHead"):
                data = os.path.join(root, "SourceArt", "tripo", "dorothy_barehead")
                if not os.path.isfile(os.path.join(data, "graft.npz")):
                    print(f"[figure_build] {name}: no hair data in SourceArt/tripo/dorothy_barehead yet, skipped")
                    continue
                sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
                import figure_barehead
                figure_barehead.bare_head(armature, body, data)
        if name == "WingedMonkey":
            # The commander, 2026-11-06: Tripo rigged only the body, so the wings went with the arms. Their own bones (figure_wings.py; WingBeat.cs moves them).
            sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
            import figure_wings
            figure_wings.add_wings(armature, body)
        if name in ("Maid", "WickedWitch", "Glinda"):
            # N-143: she walks in a long dress, and Tripo's weights on the legs tore it open at every step. The cloth gets
            # Dorothy's chains (SkirtSpring and HandSkirtGuard install themselves); the dress reaches her shoes.
            # The Wicked Witch's and Glinda's skirts are the same kind of long dress.
            straighten_arms(armature, body)
            n, waist, hem = skirt_weights(armature, body, 0.0, 0.0, chains=True)
            print(f"[figure_build] {name}: skirt re-weighted, {n} vertices, waist {waist:.3f} m, hem {hem:.3f} m")
            straighten_legs(armature, body)

        out = OUT or os.path.join(root, "Assets", "_Project", "Art", "Characters", unity_folder)
        os.makedirs(out, exist_ok=True)
        export([armature, body], os.path.join(out, f"SK_{name}.fbx"))
        if hat is not None:
            export([hat], os.path.join(out, "SM_WitchHat.fbx"), armature=False)
        if name.startswith("Dorothy"):
            # Her textures and materials live in Dorothy/Textures and Materials (CharacterArt).
            if name == "DorothyKansas":
                textures = os.path.join(root, "SourceArt", "tripo", folder, f"{folder}_tripo_p2_v1_rigged.fbm")
                source = next(os.path.join(textures, f) for f in os.listdir(textures))
                shutil.copyfile(source, os.path.join(out, "Textures", f"T_{name}_BaseColor" + os.path.splitext(source)[1]))
            print(f"[figure_build] {name}: {len(body.data.polygons)} faces, {height} m -> {out}")
            continue
        textures = os.path.join(root, "SourceArt", "tripo", folder, f"{folder}_tripo_p2_v1_rigged.fbm")
        source = next(os.path.join(textures, f) for f in os.listdir(textures))
        shutil.copyfile(source, os.path.join(out, f"T_{name}_BaseColor" + os.path.splitext(source)[1]))
        if name == "WitchNorth":
            # Her white gown came out grey-beige with the stars lost: graded, plus a metallic map.
            sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
            import figure_textures
            figure_textures.grade_witch(root)
        print(f"[figure_build] {name}: {len(body.data.polygons)} faces, {height} m -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    # --only Name1,Name2 builds just those (the rest are left as they are on disk).
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    OUT = args[args.index("--out") + 1] if "--out" in args else None
    build(args[args.index("--root") + 1], only)
