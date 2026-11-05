"""The castle yard's two big things: the Lion's cage (book XII: 'a small yard with a high iron fence') and the well she may draw from. Waiting on the castle's concept for their stone; the shapes stand on their own."""
import random
from math import cos, hypot, pi, sin, sqrt, tau

from ch7_shapes import MB, P, ball, circle, convex, cross, cuboid, dot, frame, lathe, nrm, plus, rect, smooth, stud, sub, torus, tube

# ---------------------------------------------------------------- The Lion's cage

CAGE_X, CAGE_Y = 2.1, 1.6       # half its size; the Lion is 1.0 x 2.36 x 1.8
CAGE_FLOOR, CAGE_KERB = 0.22, 0.25
CAGE_TOP = 2.9
DOOR_X, DOOR_TOP = 0.72, 2.38       # the opening's half width and top
RISE = 0.72


def _straw(mb, rng, cx, cy, spread_x, spread_y, z, count):
    for _ in range(count):
        a = rng.random() * tau
        r = rng.random() ** 0.6
        x, y = cx + spread_x * r * cos(a), cy + spread_y * r * sin(a)
        lift = (1.0 - r) * 0.1 * rng.random()
        d = rng.random() * tau
        length = rng.uniform(0.16, 0.42)
        dx, dy = cos(d) * length / 2, sin(d) * length / 2
        path = [(x - dx, y - dy, z + lift + 0.004), (x, y, z + lift + 0.012 + rng.random() * 0.02), (x + dx, y + dy, z + lift + 0.004)]
        wide = rng.uniform(0.005, 0.009)
        tube(mb, path, [(-wide, -0.002), (wide, -0.002), (0.0, 0.0035)], "C7_Straw", caps=False, up=(0.0, 0.0, 1.0))


def lion_cage(name):
    """Stone kerb and floor, four corner posts, a vault of straps and rods, bars with a door's gap in the middle of the -y side. Origin on the ground at its middle. Door: SM_LionCageDoor at (-0.72, -1.6, 0.25)."""
    mb = MB(name)
    rng = random.Random(21)
    X, Y = CAGE_X, CAGE_Y
    cuboid(mb, -X, X, -Y, Y, 0.004, CAGE_FLOOR, "C7_Stone")
    # The kerb: blocks laid round the edge.
    def kerb(x0, y0, x1, y1):
        along = hypot(x1 - x0, y1 - y0)
        ux, uy = (x1 - x0) / along, (y1 - y0) / along
        s = 0.0
        while s < along - 0.02:
            l = min(rng.uniform(0.55, 0.95), along - s)
            if along - s - l < 0.3:
                l = along - s
            cx, cy = x0 + ux * (s + l / 2), y0 + uy * (s + l / 2)
            hw = 0.16 + rng.uniform(-0.008, 0.008)
            hl = l / 2 - 0.006
            dz = rng.uniform(-0.008, 0.006)
            if abs(ux) > 0.5:
                cuboid(mb, cx - hl, cx + hl, cy - hw, cy + hw, 0.0, CAGE_KERB + dz, "C7_Stone", 0.016)
            else:
                cuboid(mb, cx - hw, cx + hw, cy - hl, cy + hl, 0.0, CAGE_KERB + dz, "C7_Stone", 0.016)
            s += l

    kerb(-X - 0.16, -Y, X + 0.16, -Y)
    kerb(-X - 0.16, Y, X + 0.16, Y)
    kerb(-X, -Y + 0.16, -X, Y - 0.16)
    kerb(X, -Y + 0.16, X, Y - 0.16)

    def rail(z0, z1, thick, door_too=False):
        for y in (-Y, Y):
            if y < 0 and not door_too:
                cuboid(mb, -X, -DOOR_X - 0.04, y - thick, y + thick, z0, z1, "C7_Iron", 0.008)
                cuboid(mb, DOOR_X + 0.04, X, y - thick, y + thick, z0, z1, "C7_Iron", 0.008)
            else:
                cuboid(mb, -X, X, y - thick, y + thick, z0, z1, "C7_Iron", 0.008)
        for x in (-X, X):
            cuboid(mb, x - thick, x + thick, -Y, Y, z0, z1, "C7_Iron", 0.008)

    rail(CAGE_KERB, CAGE_KERB + 0.08, 0.042)
    rail(1.17, 1.24, 0.032)
    rail(2.02, 2.09, 0.032)
    rail(CAGE_TOP - 0.09, CAGE_TOP, 0.045, door_too=True)
    # Bars. On the door's side they stop for the opening, and go on over its lintel.
    STEP = 0.19

    def bars_along(fixed_y=None, fixed_x=None):
        span = X if fixed_y is not None else Y
        count = int((2 * span - 0.2) / STEP)
        for k in range(count + 1):
            s = -span + 0.1 + (2 * span - 0.2) * k / count
            x, y = (s, fixed_y) if fixed_y is not None else (fixed_x, s)
            z0, z1 = CAGE_KERB + 0.04, CAGE_TOP - 0.04
            if fixed_y is not None and fixed_y < 0 and abs(s) < DOOR_X + 0.09:
                if abs(s) > DOOR_X - 0.02:
                    continue
                z0 = DOOR_TOP + 0.06
            lathe(mb, P("C7_Iron").to(0.021, z0).to(0.021, z1), 8, x, y)
            # A collar at each rail, a rivet on the outside.
            for z in (1.205, 2.055, CAGE_TOP - 0.045, CAGE_KERB + 0.04):
                if z0 <= z <= z1 + 0.01:
                    out = (0.0, 1.0 if fixed_y and fixed_y > 0 else -1.0, 0.0) if fixed_y is not None else (1.0 if fixed_x > 0 else -1.0, 0.0, 0.0)
                    stud(mb, plus((x, y, z), out, 0.03 if z in (1.205, 2.055) else 0.043), out, 0.0135, "C7_Iron", 6, x_hint=(0.0, 0.0, 1.0))

    bars_along(fixed_y=-Y)
    bars_along(fixed_y=Y)
    bars_along(fixed_x=-X)
    bars_along(fixed_x=X)
    # The corner posts and their spears.
    for x, y in ((-X, -Y), (X, -Y), (-X, Y), (X, Y)):
        cuboid(mb, x - 0.065, x + 0.065, y - 0.065, y + 0.065, CAGE_KERB - 0.01, CAGE_TOP + 0.09, "C7_Iron", 0.014)
        lathe(mb, P("C7_Iron").to(0.05, CAGE_TOP + 0.09).to(0.082, CAGE_TOP + 0.1).to(0.082, CAGE_TOP + 0.115).to(0.04, CAGE_TOP + 0.13).to(0.028, CAGE_TOP + 0.17).to(0.058, CAGE_TOP + 0.26).to(0.012, CAGE_TOP + 0.44).to(0.0, CAGE_TOP + 0.46), 8, x, y, 0.0)
    # The door's posts, its lintel and the keeper the lock goes through.
    for sign in (-1, 1):
        cuboid(mb, sign * (DOOR_X + 0.04) - 0.04, sign * (DOOR_X + 0.04) + 0.04, -Y - 0.045, -Y + 0.045, CAGE_KERB - 0.01, DOOR_TOP + 0.08, "C7_Iron", 0.01)
    cuboid(mb, -DOOR_X - 0.08, DOOR_X + 0.08, -Y - 0.043, -Y + 0.043, DOOR_TOP, DOOR_TOP + 0.075, "C7_Iron", 0.01)
    torus(mb, (DOOR_X + 0.02, -Y - 0.075, 1.2), (0.0, 0.0, 1.0), 0.04, 0.034, 0.0095, "C7_Iron", 12, 6, x_hint=(1.0, 0.0, 0.0))
    # The vault: straps across, rods along.
    def over(phi, x):
        return (x, Y * sin(phi), CAGE_TOP + RISE * cos(phi))

    PHI = pi / 2
    for k in range(7):
        x = -X + 2 * X * k / 6
        arc = [over(-PHI + 2 * PHI * i / 24, x) for i in range(25)]
        tube(mb, arc, rect(0.026, 0.011), "C7_Iron", hard=True, normals=[nrm((0.0, sin(-PHI + 2 * PHI * i / 24), cos(-PHI + 2 * PHI * i / 24))) for i in range(25)])
    for k in range(1, 14):
        phi = -PHI + 2 * PHI * k / 14
        tube(mb, [over(phi, -X), over(phi, X)], circle(0.0155, 6), "C7_Iron", caps=False, up=(0.0, 0.0, 1.0))
    for phi in (0.0, -0.75, 0.75):
        nx = nrm((0.0, sin(phi), cos(phi)))
        tube(mb, [plus(over(phi, -X - 0.02), nx, 0.012), plus(over(phi, X + 0.02), nx, 0.012)], rect(0.03, 0.01), "C7_Iron", hard=True, normals=nx)
    lathe(mb, P("C7_Iron").to(0.05, CAGE_TOP + RISE).to(0.06, CAGE_TOP + RISE + 0.02).to(0.028, CAGE_TOP + RISE + 0.05).to(0.04, CAGE_TOP + RISE + 0.14).to(0.0, CAGE_TOP + RISE + 0.34), 8)
    # What he lives on: straw, a heap at the back and the rest kicked about, and a wooden bowl.
    _straw(mb, rng, -0.4, 0.45, 1.25, 0.72, CAGE_FLOOR, 420)
    _straw(mb, rng, 0.9, -0.6, 0.8, 0.5, CAGE_FLOOR, 110)
    _straw(mb, rng, 0.0, 0.0, 1.9, 1.4, CAGE_FLOOR, 90)
    lathe(mb, P("C7_Oak").to(0.0, 0.0).to(0.16, 0.0).to(0.235, 0.09).to(0.25, 0.1).to(0.235, 0.105).to(0.17, 0.035).to(0.0, 0.025), 14, 1.5, 0.95, CAGE_FLOOR)
    return mb


def lion_cage_door(name):
    """Its origin on the hinge line, at the sill; the leaf runs along +x, 1.44 m wide and 2.1 m high, its outside to -y. Swings about z: outward is toward -y. Goes at (-0.72, -1.6, 0.25) in the cage."""
    mb = MB(name)
    W, H = 1.44, 2.1
    for x0, x1 in ((0.0, 0.07), (W - 0.07, W)):
        cuboid(mb, x0, x1, -0.03, 0.03, 0.0, H, "C7_Iron", 0.008)
    for z0, z1 in ((0.0, 0.07), (0.72, 0.78), (1.42, 1.48), (H - 0.07, H)):
        cuboid(mb, 0.003, W - 0.003, -0.032, 0.032, max(z0, 0.0035), min(z1, H - 0.0035), "C7_Iron", 0.008)
    for k in range(1, 8):
        x = W * k / 8
        lathe(mb, P("C7_Iron").to(0.021, 0.03).to(0.021, H - 0.03), 8, x, 0.0)
        for z in (0.035, 0.75, 1.45, H - 0.035):
            stud(mb, (x, -0.034, z), (0.0, -1.0, 0.0), 0.0135, "C7_Iron", 6, x_hint=(0.0, 0.0, 1.0))
    # A strap from the foot of the hinge side to the middle of the far side, to hold it square.
    a, b = (0.06, -0.038, 0.1), (W - 0.06, -0.038, 0.72)
    tube(mb, [a, plus(a, sub(b, a), 0.5), b], rect(0.022, 0.006), "C7_Iron", hard=True, normals=(0.0, -1.0, 0.0))
    # The hinges: a knuckle on the frame's side and a strap along the rail.
    for z in (0.36, 1.75):
        lathe(mb, P("C7_Iron").to(0.0, z - 0.07).to(0.036, z - 0.07).to(0.036, z + 0.07).to(0.0, z + 0.07), 10, 0.0, 0.0)
        cuboid(mb, 0.0, 0.42, -0.04, -0.032, z - 0.028, z + 0.028, "C7_Iron", 0.002)
    # The hasp on the far side, and the ring to pull it by.
    cuboid(mb, W - 0.24, W + 0.05, -0.044, -0.03, 0.91, 0.98, "C7_Iron", 0.003)
    torus(mb, (W - 0.15, -0.05, 0.858), (0.0, 1.0, 0.0), 0.058, 0.058, 0.0085, "C7_Brass", 16, 6, x_hint=(1.0, 0.0, 0.0))
    return mb


def lion_cage_lock(name):
    """A great padlock. Origin at the top of its shackle; it hangs from the keeper at (0.74, -1.675, 1.24) in the cage."""
    mb = MB(name)
    # The shackle.
    path = [(-0.032, 0.0, -0.075)]
    for i in range(21):
        a = pi * i / 20
        path.append((-0.032 * cos(a), 0.0, -0.032 + 0.032 * sin(a)))
    path.append((0.032, 0.0, -0.075))
    tube(mb, path, circle(0.0085, 12), "C7_Steel", up=(0.0, 1.0, 0.0))
    # The body: a rounded box, its keyhole on the front.
    cuboid(mb, -0.058, 0.058, -0.021, 0.021, -0.165, -0.065, "C7_Iron", 0.011)
    cuboid(mb, -0.046, 0.046, -0.0232, -0.02, -0.15, -0.08, "C7_Brass", 0.002)
    mb.push(frame((0.0, -0.0235, -0.112), (0.0, -1.0, 0.0), (0.0, 0.0, 1.0)))
    lathe(mb, P("C7_Dark").to(0.0, 0.0003).to(0.0085, 0.0003), 10)
    mb.pop()
    cuboid(mb, -0.0035, 0.0035, -0.0238, -0.022, -0.135, -0.113, "C7_Dark")
    return mb


# ---------------------------------------------------------------- The castle's well

WELL_R_IN, WELL_R_OUT = 0.6, 0.82
WELL_RIM = 0.84
DRUM_Z = 1.62
BUCKET_Z = 1.34


def _stone_ring(mb, rng, r_in, r_out, z0, z1, count, phase, b=0.014):
    """A course of stones cut to the curve, each a little different and a little out of true."""
    def xyz(p):
        return (p[0] * cos(p[1]), p[0] * sin(p[1]), p[2])

    for k in range(count):
        a0 = phase + tau * k / count + rng.uniform(-0.006, 0.006)
        a1 = phase + tau * (k + 1) / count - 0.006 + rng.uniform(-0.006, 0.006)
        if rng.random() < 0.2:
            a1 -= (a1 - a0) * 0.04
        r1 = r_out + rng.uniform(-0.012, 0.016)
        z = z1 + rng.uniform(-0.008, 0.008)
        da = b / r1
        low = [xyz(p) for p in ((r_in, a0, z0), (r_in, a1, z0), (r1, a1, z0), (r1, a0, z0))]
        shoulder = [xyz(p) for p in ((r_in, a0, z - b), (r_in, a1, z - b), (r1, a1, z - b), (r1, a0, z - b))]
        top = [xyz(p) for p in ((r_in + b, a0 + da, z), (r_in + b, a1 - da, z), (r1 - b, a1 - da, z), (r1 - b, a0 + da, z))]
        faces = [low, top]
        for i in range(4):
            j = (i + 1) % 4
            faces.append([low[i], low[j], shoulder[j], shoulder[i]])
            faces.append([shoulder[i], shoulder[j], top[j], top[i]])
        mid = tuple(sum(p[c] for p in low + top) / 8 for c in range(3))
        convex(mb, faces, "C7_Stone", mid)


def castle_well(name):
    """Stone ring with a real, dark shaft inside, oak frame, slate roof, the bearings for the drum. Same shape of use as Chapter 2's SM_StoneWellOpen."""
    mb = MB(name)
    rng = random.Random(5)
    # What's behind the stones, so no gap shows through: a dark core, and the shaft down to a dark floor (the water is Chapter 7's disc).
    lathe(mb, P("C7_Dark").to(WELL_R_OUT - 0.035, 0.0).to(WELL_R_OUT - 0.035, 0.76), 32)
    lathe(mb, P("C7_Stone").to(WELL_R_IN + 0.012, 0.76).to(WELL_R_IN + 0.012, 0.02).brk().m("C7_Dark").to(0.0, 0.02), 32)
    z = 0.0
    for course, high in enumerate((0.17, 0.13, 0.155, 0.12, 0.175)):
        _stone_ring(mb, rng, WELL_R_IN - 0.005, WELL_R_OUT, z, z + high, 19 + (course * 7) % 5, course * 0.19)
        z += high
    # The coping, wider, in long curved slabs.
    _stone_ring(mb, rng, WELL_R_IN - 0.035, WELL_R_OUT + 0.055, 0.75, WELL_RIM, 12, 0.1, 0.02)
    # The frame.
    for sign in (-1, 1):
        x = sign * 0.74
        cuboid(mb, x - 0.065, x + 0.065, -0.078, 0.078, 0.7, 2.14, "C7_Oak", 0.016)
        cuboid(mb, x - 0.072, x + 0.072, -0.085, 0.085, 0.84, 0.9, "C7_Iron", 0.004)
        # The bearing the axle turns in.
        mb.push(frame((x, 0.0, DRUM_Z), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)))
        lathe(mb, P("C7_Iron").to(0.024, -0.075).to(0.06, -0.075).to(0.06, 0.075).to(0.024, 0.075), 12)
        mb.pop()
        # Knee braces up to the roof's beam.
        for y_sign in (-1, 1):
            a = (x, y_sign * 0.07, 1.86)
            b = (x, y_sign * 0.42, 2.16)
            tube(mb, [a, plus(a, sub(b, a), 0.5), b], rect(0.04, 0.03), "C7_Oak", hard=True, normals=(0.0, -y_sign * 0.6, 0.8))
    # Roof timbers: wall plates along x, rafters, ridge.
    EAVE_Y, EAVE_Z, RIDGE_Z = 0.86, 2.15, 2.62
    for y in (-0.5, 0.5):
        cuboid(mb, -1.02, 1.02, y - 0.05, y + 0.05, 2.12, 2.22, "C7_Oak", 0.012)
    cuboid(mb, -0.74 - 0.065, 0.74 + 0.065, -0.5, 0.5, 2.14, 2.2, "C7_Oak", 0.012)
    cuboid(mb, -1.14, 1.14, -0.045, 0.045, RIDGE_Z - 0.09, RIDGE_Z + 0.01, "C7_Oak", 0.012)
    slope = hypot(EAVE_Y, RIDGE_Z - EAVE_Z)
    cs, sn = EAVE_Y / slope, (RIDGE_Z - EAVE_Z) / slope
    for x in (-1.08, -0.54, 0.0, 0.54, 1.08):
        for sign in (-1, 1):
            a = (x, 0.0, RIDGE_Z - 0.02)
            b = (x, sign * EAVE_Y, EAVE_Z - 0.02)
            tube(mb, [a, plus(a, sub(b, a), 0.5), b], rect(0.032, 0.042), "C7_Oak", hard=True, normals=(0.0, sign * sn, cs))
    # The slates, each its own: a roof of rows overlapping, a few out of true.
    for sign in (-1, 1):
        n = (0.0, sign * sn, cs)
        rows = 9
        for row in range(rows):
            t0 = 0.02 + (slope - 0.02) * row / rows * 1.03
            x = -1.18 + (0.07 if row % 2 else 0.0) + rng.uniform(-0.007, 0.007)
            while x < 1.18:
                w = rng.uniform(0.12, 0.185)
                x1 = min(x + w, 1.18 + rng.uniform(-0.007, 0.007))
                if x1 - x > 0.07:
                    y0, y1 = t0 - 0.02, t0 + slope / rows * rng.uniform(1.3, 1.46)
                    lift = 0.045 + row * 0.0
                    tilt = rng.uniform(-0.01, 0.012)
                    def on(px, s, up):
                        # s down the slope, up off it.
                        return (px, sign * cs * s + sn * sign * up, RIDGE_Z - sn * s + cs * up)
                    pts_top = [on(x, y0, lift + 0.014 + tilt * 0.3), on(x1, y0, lift + 0.014 + tilt * 0.3), on(x1, y1, lift + 0.03 + tilt), on(x, y1, lift + 0.03 + tilt)]
                    pts_low = [on(x, y0, lift), on(x1, y0, lift), on(x1, y1, lift + 0.016 + tilt), on(x, y1, lift + 0.016 + tilt)]
                    faces = [pts_top, pts_low] + [[pts_top[i], pts_top[(i + 1) % 4], pts_low[(i + 1) % 4], pts_low[i]] for i in range(4)]
                    mid = tuple(sum(p[k] for p in pts_top + pts_low) / 8 for k in range(3))
                    convex(mb, faces, "C7_Slate", mid)
                x = x1 + 0.004
    # The ridge's iron cap.
    tube(mb, [(-1.2, 0.0, RIDGE_Z + 0.055), (1.2, 0.0, RIDGE_Z + 0.055)], rect(0.05, 0.016), "C7_Iron", hard=True, normals=(0.0, 0.0, 1.0))
    return mb


def well_drum(name):
    """The windlass, its origin on the axle's middle: spin it about x. The rope leaves its coil at (0, 0, -0.09), which in the well is (0, 0, 1.53)."""
    mb = MB(name)
    mb.push(frame((0.0, 0.0, 0.0), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)))
    lathe(mb, P("C7_Iron").to(0.0, -0.84).to(0.021, -0.84).to(0.021, -0.56).brk().m("C7_Oak").to(0.078, -0.56).to(0.078, 0.56).brk().m("C7_Iron").to(0.021, 0.56).to(0.021, 0.86), 14)
    for x in (-0.53, 0.53):
        lathe(mb, P("C7_Iron").to(0.078, x - 0.022).to(0.083, x - 0.02).to(0.083, x + 0.02).to(0.078, x + 0.022), 14)
    mb.pop()
    # The rope's coil.
    coil = []
    turns = 8
    for i in range(turns * 14 + 1):
        t = i / (turns * 14)
        a = t * turns * tau
        coil.append((-0.2 + 0.4 * t, 0.09 * sin(a), 0.09 * cos(a)))
    tube(mb, coil, circle(0.0125, 6), "C7_Rope")
    # The crank: on the +x side, arm down, handle out.
    tube(mb, [(0.86, 0.0, 0.0), (0.86, 0.0, -0.13), (0.86, 0.0, -0.27)], rect(0.022, 0.009), "C7_Iron", hard=True, normals=(1.0, 0.0, 0.0))
    tube(mb, [(0.85, 0.0, -0.26), (1.0, 0.0, -0.26)], circle(0.0115, 8), "C7_Iron")
    mb.push(frame((0.885, 0.0, -0.26), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)))
    lathe(mb, P("C7_Ash").to(0.0, 0.0).to(0.0185, 0.004).to(0.0215, 0.06).to(0.019, 0.13).to(0.0, 0.14), 10)
    mb.pop()
    return mb


def well_bucket(name):
    """Staves and two iron hoops on a bail; the origin at the top of the bail, the foot 0.44 m under it. Hangs at (0, 0, 1.34) at rest. The water in it goes at z -0.27, 0.27 m across."""
    mb = MB(name)
    lathe(mb, P("C7_Oak").to(0.0, -0.44).to(0.115, -0.44).to(0.15, -0.16).to(0.135, -0.158).to(0.105, -0.415).to(0.0, -0.415), 14, flat=True)
    for z0, z1, r0, r1 in ((-0.415, -0.385, 0.1185, 0.1235), (-0.215, -0.185, 0.1455, 0.1495)):
        lathe(mb, P("C7_Iron").to(r0 - 0.004, z0).to(r0 + 0.003, z0).to(r1 + 0.003, z1).to(r1 - 0.004, z1), 28)
    path = []
    for i in range(17):
        a = pi * i / 16
        path.append((0.156 * cos(a), 0.0, -0.18 + 0.18 * sin(a)))
    tube(mb, path, circle(0.0075, 6), "C7_Iron")
    for sign in (-1, 1):
        cuboid(mb, sign * 0.153 - 0.006, sign * 0.153 + 0.006, -0.021, 0.021, -0.215, -0.16, "C7_Iron", 0.002)
    return mb
