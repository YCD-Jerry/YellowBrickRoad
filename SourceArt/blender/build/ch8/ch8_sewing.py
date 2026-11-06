"""Chapter 8's sewing table in the Throne Room (book XVII): "Oz took a needle and thread ... as fast as Oz cut the strips of silk into
proper shape the girl sewed them neatly together. First there was a strip of light green silk, then a strip of dark green and then a
strip of emerald green."

  SM_SewTable    Table: a plain work table to go with Oz's chair (Chapter 6's EC2_OzChair, which serves as his chair here too), a drawer;
                 on it his shears, a tomato pincushion, two spools of green thread, a thimble, a tape, tailor's chalk
  SM_SilkStrips  SilkLight, SilkDark, SilkEmerald: a bolt each, unrolled across the table and over its front edge; Ch8Director hides them
                 one by one as they are sewn. The silk is the balloon's (M_Silk_*), the wood and brass Chapter 6's (EC_Wood, EC_Gold).
Origin on the floor at the table's middle, front (where she stands to sew) to kit -y, Unity +z; Ch8Builder's SewTable box is 1.6 x 0.8 x 0.8.
Run: blender -b --factory-startup --python ch8_sewing.py -- [--out <folder>] [--sheet <folder>] [--only A,B]
"""
import os
import random
import sys
from math import cos, pi, sin, tau

import bpy
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ec_kit import P, lathe
from ch7_shapes import MB, frame, tube, circle, ball, torus
from ch8_kansas import box

SLOTS = ["EC_Wood", "EC_Gold", "M_Silk_Light", "M_Silk_Dark", "M_Silk_Emerald", "GF8_Steel", "GF8_PinRed", "GF8_PinWhite", "S8_Cushion",
         "S8_Leaf", "S8_ThreadLight", "S8_ThreadDark", "S8_Tape", "S8_Chalk", "S8_Ink"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
LOOK = {"EC_Wood": (0.32, 0.2, 0.1), "EC_Gold": (0.85, 0.6, 0.2), "M_Silk_Light": (0.3, 0.5, 0.07), "M_Silk_Dark": (0.016, 0.1, 0.024),
        "M_Silk_Emerald": (0.012, 0.24, 0.07), "GF8_Steel": (0.72, 0.73, 0.75), "GF8_PinRed": (0.55, 0.03, 0.03), "GF8_PinWhite": (0.85, 0.84, 0.8),
        "S8_Cushion": (0.45, 0.04, 0.03), "S8_Leaf": (0.08, 0.25, 0.06), "S8_ThreadLight": (0.25, 0.5, 0.12), "S8_ThreadDark": (0.02, 0.18, 0.06),
        "S8_Tape": (0.75, 0.6, 0.3), "S8_Chalk": (0.7, 0.75, 0.85), "S8_Ink": (0.03, 0.025, 0.02)}
METAL = {"EC_Gold", "GF8_Steel"}

TOP = 0.78                    # the table top's surface
HX, HY = 0.8, 0.4             # half its length and depth
SILK_X = {"SilkLight": 0.5, "SilkDark": 0.0, "SilkEmerald": -0.5}     # kit x: Unity's -0.5, 0, 0.5 (Ch8Builder's order)


def table_parts():
    mb = MB("Table")
    tools = mb              # the tools lie on the table, one object with it
    rng = random.Random(17)
    # The top: a thick board with a rounded edge, breadboard ends across its grain.
    t = 0.035
    box(mb, -HX + 0.06, HX - 0.06, -HY, HY, TOP - t, TOP, "EC_Wood", 0.008)
    for s in (-1, 1):
        box(mb, s * (HX - 0.0605), s * HX, -HY - 0.0005, HY + 0.0005, TOP - t - 0.0005, TOP + 0.0005, "EC_Wood", 0.009)
    # The apron, a drawer in its front with a brass knob; four turned legs, an H of stretchers.
    ax, ay, ah = HX - 0.09, HY - 0.07, 0.1
    # The apron's boards: the long ones let into the end ones, square-edged.
    box(mb, -ax + 0.012, ax - 0.012, ay - 0.022, ay, TOP - t - ah, TOP - t + 0.002, "EC_Wood", 0.0)
    for s in (-1, 1):
        box(mb, s * (ax - 0.022), s * ax, -ay + 0.001, ay - 0.001, TOP - t - ah - 0.002, TOP - t + 0.003, "EC_Wood", 0.0)
    box(mb, -ax + 0.012, ax - 0.012, -ay, -ay + 0.022, TOP - t - ah, TOP - t + 0.002, "EC_Wood", 0.0)
    box(mb, -0.3, 0.3, -ay - 0.012, -ay + 0.004, TOP - t - ah + 0.012, TOP - t - 0.01, "EC_Wood", 0.004)
    mb.push(frame((0.0, -ay - 0.012, TOP - t - ah / 2 - 0.001), (0.0, -1.0, 0.0)))
    lathe(mb, P("EC_Gold").to(0.0, -0.002).to(0.007, -0.002).to(0.006, 0.008).to(0.012, 0.016).to(0.011, 0.024).to(0.0, 0.027), 14)
    mb.pop()
    leg_top = TOP - t
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (ax - 0.011), sy * (ay - 0.011)
            leg = (P("EC_Wood").to(0.0, 0.0).to(0.02, 0.0).to(0.026, 0.03).to(0.02, 0.07).to(0.03, 0.15).to(0.034, 0.26).to(0.026, 0.38).brk()
                   .to(0.034, 0.4).to(0.034, 0.44).brk().to(0.025, 0.46).to(0.022, 0.52).brk().to(0.03, 0.54).to(0.03, leg_top - ah - 0.01).brk()
                   .to(0.03, leg_top + 0.001).to(0.0, leg_top + 0.001))
            lathe(mb, leg, 14, x, y, 0.0)
    for sx in (-1, 1):
        tube(mb, [(sx * (ax - 0.011), -ay + 0.02, 0.42), (sx * (ax - 0.011), ay - 0.02, 0.42)], circle(0.014, 8), "EC_Wood")
    tube(mb, [(-ax + 0.02, 0.0, 0.42), (ax - 0.02, 0.0, 0.42)], circle(0.016, 8), "EC_Wood")

    # Tools, on the top along the back and at the right end.
    # The shears: two long blades crossed at a screw, a ring for the thumb and a bow for the fingers, lying open.
    sx_, sy_ = -0.7, -0.2
    z0 = TOP + 0.0005
    for k, (ang, lift) in enumerate(((0.12, 0.0), (-0.12, 0.0035))):
        mb_ = tools
        mb_.push(frame((sx_, sy_, z0 + lift), (0.0, 0.0, 1.0), (cos(pi / 2 + ang), sin(pi / 2 + ang), 0.0)))
        blade = [(0.0, -0.006), (0.15, -0.004), (0.17, 0.0), (0.15, 0.0035), (0.0, 0.009), (-0.02, 0.006), (-0.02, -0.006)]
        top_i = [tools.v(x, y, 0.0035) for x, y in blade]
        bot_i = [tools.v(x, y, 0.0) for x, y in blade]
        n = len(blade)
        tools.face(top_i, "GF8_Steel")
        tools.face(bot_i[::-1], "GF8_Steel")
        for i in range(n):
            j = (i + 1) % n
            tools.face([bot_i[i], bot_i[j], top_i[j], top_i[i]], "GF8_Steel")
        tube(tools, [(-0.018, 0.0, 0.00175), (-0.05, 0.012 * (1 - 2 * k), 0.00175)], [(-0.004, -0.001), (0.004, -0.001), (0.004, 0.001), (-0.004, 0.001)],
             "GF8_Steel", hard=True, normals=(0.0, 0.0, 1.0))
        torus(tools, (-0.075, 0.016 * (1 - 2 * k), 0.003), (0.0, 0.0, 1.0), 0.026 if k else 0.019, 0.02 if k else 0.017, 0.0045, "GF8_Steel", seg=18, sides=6)
        tools.pop()
    tools.push(frame((sx_, sy_, z0 + 0.007), (0.0, 0.0, 1.0)))
    lathe(tools, P("EC_Gold").to(0.0, -0.0075).to(0.005, -0.0075).to(0.005, 0.001).to(0.0045, 0.002).to(0.0, 0.0025), 10)
    tools.pop()
    # The pincushion: a red tomato in segments, its green calyx, pins in it.
    pc = Vector((-0.66, 0.32, TOP + 0.03))
    rows = []
    for j in range(13):
        ph = pi * j / 12
        row = []
        for i in range(24):
            th = tau * i / 24
            r = 0.05 * (1.0 - 0.07 * abs(sin(4 * th)) ** 0.5 * sin(ph) ** 2)
            row.append(tools.v(pc.x + r * sin(ph) * cos(th), pc.y + r * sin(ph) * sin(th), pc.z - 0.03 * cos(ph)))
        rows.append(row)
    for j in range(12):
        for i in range(24):
            i1 = (i + 1) % 24
            tools.face([rows[j][i], rows[j][i1], rows[j + 1][i1], rows[j + 1][i]], "S8_Cushion", smooth=True)
    for k in range(5):
        a = tau * k / 5
        tube(tools, [(pc.x, pc.y, pc.z + 0.028), (pc.x + 0.022 * cos(a), pc.y + 0.022 * sin(a), pc.z + 0.03), (pc.x + 0.032 * cos(a), pc.y + 0.032 * sin(a), pc.z + 0.022)],
             [(-0.006, -0.0012), (0.006, -0.0012), (0.006, 0.0012), (-0.006, 0.0012)], "S8_Leaf", normals=(0.0, 0.0, 1.0),
             scale=lambda i, n: ((1.0, 0.8, 0.2)[i], 1.0))
    for k in range(9):
        a, el = rng.uniform(0, tau), rng.uniform(0.45, 1.1)
        d = Vector((cos(a) * cos(el), sin(a) * cos(el), sin(el)))
        base = pc + d * 0.03
        tip = pc + d * (0.05 + 0.028)
        tube(tools, [tuple(base), tuple(tip)], circle(0.0011, 5), "GF8_Steel")
        ball(tools, tuple(tip + d * 0.002), 0.0032, ("GF8_PinRed", "GF8_PinWhite", "GF8_Steel")[k % 3], n=8, rings=5)
    # Two spools of green thread standing at the back, a thimble, a rolled tape, a cake of chalk.
    for (x, y), mat in (((-0.48, 0.34), "S8_ThreadLight"), ((-0.4, 0.35), "S8_ThreadDark")):
        lathe(tools, P("EC_Wood").to(0.0, TOP).to(0.019, TOP).brk().to(0.019, TOP + 0.005).brk().to(0.011, TOP + 0.005).to(0.011, TOP + 0.043).brk()
              .to(0.019, TOP + 0.043).brk().to(0.019, TOP + 0.048).brk().to(0.0, TOP + 0.048), 14, x, y, 0.0)
        p = P(mat).to(0.0105, TOP + 0.0055)
        for i in range(13):
            p.to(0.0165 - (0.0006 if i % 2 else 0.0), TOP + 0.0056 + 0.0368 * i / 12)
        p.to(0.0105, TOP + 0.0425)
        lathe(tools, p, 14, x, y, 0.0)
    lathe(tools, P("EC_Gold").to(0.0, TOP).to(0.0095, TOP).brk().to(0.0105, TOP + 0.002).to(0.0098, TOP + 0.016).to(0.007, TOP + 0.022).to(0.0, TOP + 0.023),
          16, -0.3, 0.34, 0.0)
    coil = []
    for i in range(80):
        a = tau * 4.2 * i / 79
        r = 0.012 + 0.024 * i / 79
        coil.append((-0.18 + r * cos(a), 0.33 + r * sin(a), TOP + 0.009))
    tube(tools, coil, [(-0.0006, -0.009), (0.0006, -0.009), (0.0006, 0.009), (-0.0006, 0.009)], "S8_Tape", normals=(0.0, 0.0, 1.0))
    coil_tail = [(-0.18 + 0.036, 0.33, TOP + 0.009), (-0.14, 0.31, TOP + 0.004), (-0.1, 0.29, TOP + 0.0007), (0.02, 0.3, TOP + 0.0007)]
    tube(tools, coil_tail, [(-0.009, -0.0006), (0.009, -0.0006), (0.009, 0.0006), (-0.009, 0.0006)], "S8_Tape", normals=(0.0, 0.0, 1.0))
    chalk = [(0.0, 0.0), (0.045, 0.0), (0.0225, 0.035)]
    tools.push(frame((0.12, 0.33, TOP + 0.0005), (0.0, 0.0, 1.0), (cos(0.3), sin(0.3), 0.0)))
    top_i = [tools.v(x - 0.0225, y - 0.012, 0.007) for x, y in chalk]
    bot_i = [tools.v(x - 0.0225, y - 0.012, 0.0) for x, y in chalk]
    tools.face(top_i, "S8_Chalk")
    tools.face(bot_i[::-1], "S8_Chalk")
    for i in range(3):
        j = (i + 1) % 3
        tools.face([bot_i[i], bot_i[j], top_i[j], top_i[i]], "S8_Chalk")
    tools.pop()
    return [("Table", mb, (0.0, 0.0, 0.0))]


def silk_parts():
    out = []
    for name, x0 in SILK_X.items():
        mat = {"SilkLight": "M_Silk_Light", "SilkDark": "M_Silk_Dark", "SilkEmerald": "M_Silk_Emerald"}[name]
        mb = MB(name)
        w = 0.19
        # The bolt at the back: the cloth wound on a flat board, its ends showing the turns.
        ry, rz, rr = 0.2, TOP + 0.0445, 0.044
        mb.push(frame((x0, ry, rz), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)))
        p = P(mat).to(0.0, -w - 0.004)
        for k in range(1, 7):
            p.to(rr * k / 6, -w - 0.004 + 0.0006 * (k % 2))
        p.brk().to(rr, w + 0.004).brk()
        for k in range(5, -1, -1):
            p.to(rr * k / 6, w + 0.004 - 0.0006 * (k % 2))
        lathe(mb, p, 28)
        mb.pop()
        # Unrolled: from under the bolt's front, flat over the top to its front edge, then down in soft folds.
        def at(su, sv, off):
            # su across (x), sv along the cloth from the bolt (0) to its hanging end (1).
            x = x0 - w + 2 * w * su
            L1 = ry - rr * 0.2 + HY + 0.004
            s = sv * (L1 + 0.16)
            fold = 0.004 * sin(tau * (su * 2.2 + 0.3 * x0)) * min(1.0, s / 0.2)
            if s < L1:
                y = ry - rr * 0.2 - s
                z = TOP + 0.0012 + off + max(0.0, fold) * 0.4 + 0.004 * max(0.0, noise.noise(Vector((x * 11.0, y * 7.0, x0 * 3.0)))) * min(1.0, s / 0.1)
                if s < 0.03:
                    z += (0.03 - s) / 0.03 * 0.004
                return Vector((x, y, z))
            d = s - L1
            bend = min(1.0, d / 0.03)
            y = -HY - 0.004 - off - 0.03 * sin(bend * pi / 2) * 0.35 - fold * bend
            z = TOP - d * bend + off * (1 - bend)
            return Vector((x + 0.01 * sin(d * 18 + su * 6) * bend, y, z))
        P_out = [[at(i / 16, j / 30, 0.0013) for j in range(31)] for i in range(17)]
        P_in = [[at(i / 16, j / 30, 0.0) for j in range(31)] for i in range(17)]
        o = [[mb.v(*p) for p in row] for row in P_out]
        q = [[mb.v(*p) for p in row] for row in P_in]
        a_, b_, c_ = P_out[8][5], P_out[9][5], P_out[9][6]
        flip = (b_ - a_).cross(c_ - a_).z < 0
        edges = set()
        for i in range(16):
            for j in range(30):
                f = [o[i][j], o[i + 1][j], o[i + 1][j + 1], o[i][j + 1]]
                g = [q[i][j], q[i + 1][j], q[i + 1][j + 1], q[i][j + 1]]
                if flip:
                    f, g = f[::-1], g[::-1]
                mb.face(f, mat, smooth=True)
                mb.face(g[::-1], mat, smooth=True)
                edges.update((f[k], f[(k + 1) % 4]) for k in range(4))
        inv = {o[i][j]: q[i][j] for i in range(17) for j in range(31)}
        for e0, e1 in list(edges):
            if (e1, e0) not in edges:
                mb.face([e1, e0, inv[e0], inv[e1]], mat)
        out.append((name, mb, (0.0, 0.0, 0.0)))
    return out


# ---------------------------------------------------------------- build, look, export

PARTS = {"SM_SewTable": (table_parts, 0.3), "SM_SilkStrips": (silk_parts, 0.2)}


def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*LOOK.get(name, (0.5, 0.5, 0.5)), 1)
        b.inputs["Roughness"].default_value = 0.25 if name in METAL else (0.45 if name.startswith("M_Silk") else 0.7)
        b.inputs["Metallic"].default_value = 1.0 if name in METAL else 0.0
        out.append(m)
    return out


def build(part, with_context=True):
    B.clean_scene()
    mats = materials()
    obs = []
    makers = [PARTS[part][0]] + ([PARTS[o][0] for o in PARTS if o != part] if with_context else [])
    for k, maker in enumerate(makers):
        for name, mb, at in maker():
            ob = B.to_object(mb, mats)
            ob.name = ob.data.name = name
            if k == 0:
                obs.append(ob)
                print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


VIEWS = [("front", (0.0, -2.4, 1.5), (0.0, 0.0, 0.7)), ("q", (1.6, -1.8, 1.6), (0.0, 0.0, 0.7)), ("tools", (-0.4, -0.6, 1.15), (-0.55, 0.15, 0.8)),
         ("silk", (0.6, -0.9, 1.05), (0.15, -0.2, 0.75)), ("under", (1.4, -1.3, 0.45), (0.0, 0.0, 0.4)), ("top", (0.0, -0.2, 2.6), (0.0, 0.0, 0.78))]


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=20, location=(0.0, 0.0, 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.4, 0.34, 0.28, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.5, 0.5, 0.52), horizon=(0.8, 0.74, 0.66), strength=1.0)
    B.sun(azimuth_deg=210, elevation_deg=40, energy=3.0)
    for tag, eye, target in VIEWS:
        B.camera(eye, target, 50.0)
        bpy.context.scene.camera.data.clip_start = 0.01
        B.render(f"{folder}/{part}_{tag}.png", 720, 720, 24)


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    B.sky_world(strength=1.0)
    for ob in obs:
        bake_ao(ob, samples=24, distance=PARTS[part][1])
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    path = os.path.join(out, part + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", colors_type="SRGB", prioritize_active_color=True)
    print(part, round(os.path.getsize(path) / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    for part in PARTS:
        if only and part not in only:
            continue
        if "--out" in args:
            export(build(part), args[args.index("--out") + 1], part)
        if "--sheet" in args:
            shoot(build(part), args[args.index("--sheet") + 1], part)
