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


# ---------------------------------------------------------------- What was pulled out of the Scarecrow

def straw_spill(name):
    """Book XII: they 'pulled all of the straw out of his clothes and head'. A heap as it fell under the tree, 1.8 x 1.3 m and 0.42 high, thrown wider at the edges. Origin on the ground under its middle."""
    mb = MB(name)
    rng = random.Random(61)
    RX, RY, H = 0.9, 0.65, 0.42

    def height(x, y):
        d = (x / RX) ** 2 + (y / RY) ** 2
        lump = 1.0 + 0.16 * sin(x * 7.0 + 1.0) * cos(y * 9.0 + 0.4)
        return H * max(0.0, 1.0 - d) ** 0.7 * lump

    # The heap's dark inside, under what lies on it.
    n, rings_ = 24, 9
    grid = [[mb.v(RX * (j + 1) / rings_ * 0.97 * cos(tau * i / n), RY * (j + 1) / rings_ * 0.97 * sin(tau * i / n), height(RX * (j + 1) / rings_ * 0.97 * cos(tau * i / n), RY * (j + 1) / rings_ * 0.97 * sin(tau * i / n)) * 0.95 - 0.004) for i in range(n)] for j in range(rings_)]
    top = mb.v(0.0, 0.0, height(0.0, 0.0) * 0.95)
    for i in range(n):
        i1 = (i + 1) % n
        mb.face([grid[0][i], grid[0][i1], top], "C7_StrawDark", smooth=True)
        for j in range(rings_ - 1):
            mb.face([grid[j + 1][i], grid[j + 1][i1], grid[j][i1], grid[j][i]], "C7_StrawDark", smooth=True)

    def blade(x, y, z, way, length, wide, droop, mat):
        dx, dy, dz = way
        path = []
        for k in range(4):
            t = (k / 3 - 0.5) * length
            px, py = x + dx * t, y + dy * t
            path.append((px, py, max(0.003, z + dz * t - droop * (2.0 * k / 3 - 1.0) ** 2)))
        tube(mb, path, [(-wide, -0.0016), (wide, -0.0016), (0.0, 0.003)], mat, caps=False, up=(0.0, 0.0, 1.0))

    # What lies on the heap, more of it the higher up, every way.
    for _ in range(3400):
        a, r = rng.random() * tau, rng.random() ** 0.55
        x, y = RX * r * cos(a), RY * r * sin(a)
        z = height(x, y) + rng.uniform(0.0, 0.03)
        d = rng.random() * tau
        length = rng.uniform(0.14, 0.36)
        tilt = rng.uniform(-0.3, 0.3)
        blade(x, y, z, (cos(d), sin(d), tilt), length, rng.uniform(0.0035, 0.007), rng.uniform(0.0, 0.03), "C7_Straw" if rng.random() < 0.82 else "C7_StrawDark")
    # And what was thrown wide of it, on the ground.
    for _ in range(620):
        a, r = rng.random() * tau, rng.uniform(0.9, 1.9) ** 1.0
        x, y = RX * r * cos(a), RY * r * sin(a)
        d = rng.random() * tau
        blade(x, y, 0.008 + rng.random() * 0.006, (cos(d), sin(d), 0.0), rng.uniform(0.12, 0.34), rng.uniform(0.0035, 0.007), -0.004, "C7_Straw")
    return mb


# ---------------------------------------------------------------- Item 9: the harness the Lion wouldn't wear, the tub the Witch never used

def spline(ctrl, per=10):
    """A smooth line through its points (Catmull-Rom)."""
    pts = [ctrl[0]] + list(ctrl) + [ctrl[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[i + 1], pts[i + 2]
        for k in range(per):
            t = k / per
            out.append(tuple(0.5 * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t * t * t) for c in range(3)))
    out.append(tuple(ctrl[-1]))
    return out


def ribbon(mb, pts, half, thick, mat, taper=0.0):
    """A leather strap along a line, its flat side up however the line turns: top, bottom, two edges and two ends. `taper`: the last metres round off to a tip."""
    n = len(pts)
    run = [0.0]
    for i in range(1, n):
        run.append(run[-1] + sqrt(sum((pts[i][c] - pts[i - 1][c]) ** 2 for c in range(3))))
    rows = []
    for i, q in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(n - 1, i + 1)]
        tx, ty = b[0] - a[0], b[1] - a[1]
        length = hypot(tx, ty) or 1.0
        sx, sy = ty / length, -tx / length
        h = half
        if taper:
            left = run[-1] - run[i]
            if left < taper:
                h = half * sqrt(max(0.0, 1.0 - (1.0 - left / taper) ** 2)) + 0.002
        rows.append([mb.v(q[0] + sx * h, q[1] + sy * h, q[2] + thick), mb.v(q[0] - sx * h, q[1] - sy * h, q[2] + thick), mb.v(q[0] - sx * h, q[1] - sy * h, q[2]), mb.v(q[0] + sx * h, q[1] + sy * h, q[2])])
    for i in range(n - 1):
        for k in range(4):
            k1 = (k + 1) % 4
            mb.face([rows[i][k1], rows[i][k], rows[i + 1][k], rows[i + 1][k1]], mat)
    mb.face(rows[0], mat)
    mb.face(rows[-1][::-1], mat)
    return rows


def strap_sides(pts):
    out = []
    for i, q in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
        tx, ty = b[0] - a[0], b[1] - a[1]
        length = hypot(tx, ty) or 1.0
        out.append((ty / length, -tx / length))
    return out


def stitched(mb, pts, half, thick, mat="C7_Leather"):
    """A strap with its two lines of pale waxed stitching just inside the edges."""
    ribbon(mb, pts, half, thick, mat)
    sides = strap_sides(pts)
    for way in (1, -1):
        rail = [(q[0] + s_[0] * way * (half - 0.005), q[1] + s_[1] * way * (half - 0.005), q[2] + thick + 0.0012) for q, s_ in zip(pts, sides)]
        ribbon(mb, rail, 0.0014, 0.0008, "C7_Rope")


def lion_harness(name):
    """Book XII: 'she meant to harness him like a horse', to draw her chariot, and he roared at her and she ran and shut the gate. So it lies as she dropped it. A heavy draught collar for a neck that size, teardrop-shaped with its roll and stuffed lining; ash hames tipped in brass with their rings; the back pad with its two terrets; the traces, the reins, and a bridle with a brass bit she never got near his mouth. Origin on the ground under the collar's middle; the traces run to +y."""
    mb = MB(name)
    rng = random.Random(9)

    def edge(th, grow=0.0):
        """The collar's line: narrow at its top, which lies towards -y, wide at its foot."""
        w = 0.42 * (1.0 + 0.2 * sin(th)) + grow
        return (w * cos(th), (0.56 + grow) * sin(th))

    # The lining: a fat stuffed roll, quilted across in sections.
    seg, sides = 96, 14
    z0 = 0.085
    lining, roll = [], []
    for i in range(seg):
        th = tau * i / seg
        quilt = 1.0 - 0.1 * abs(cos(th * 8.0)) ** 8
        cx, cy = edge(th)
        nx, ny = cos(th), sin(th)
        row = []
        for k in range(sides):
            a = tau * k / sides
            row.append(mb.v(cx + nx * 0.078 * quilt * cos(a), cy + ny * 0.078 * quilt * cos(a), z0 + 0.085 * quilt * sin(a)))
        lining.append(row)
        # The outer roll: hard leather round its edge, the hames seat against it.
        cx, cy = edge(th, 0.082)
        row = []
        for k in range(10):
            a = tau * k / 10
            row.append(mb.v(cx + nx * 0.034 * cos(a), cy + ny * 0.034 * cos(a), z0 + 0.014 + 0.042 * sin(a)))
        roll.append(row)
    for rows, n, mat in ((lining, sides, "C7_Rope"), (roll, 10, "C7_Leather")):
        for i in range(seg):
            i1 = (i + 1) % seg
            for k in range(n):
                k1 = (k + 1) % n
                mb.face([rows[i][k], rows[i1][k], rows[i1][k1], rows[i][k1]], mat, smooth=True)
    # The stitches across the quilting.
    for i in range(16):
        th = tau * (i + 0.5) / 16
        cx, cy = edge(th)
        stud(mb, (cx, cy, z0 + 0.083), (0.0, 0.0, 1.0), 0.009, "C7_Brass", 6)

    pull = {}
    # The hames: a pair of bent ash bars seated in the roll, their tops going on past the collar's top, tipped in brass; a trace ring on each.
    for side in (1, -1):
        ctrl = [(side * cos(th) * (0.42 * (1.0 + 0.2 * sin(th)) + 0.098), (0.56 + 0.098) * sin(th), z0 + 0.052) for th in (0.95, 0.55, 0.1, -0.35, -0.8, -1.2)]
        tip = ctrl[-1]
        ctrl += [(tip[0] + side * 0.004, tip[1] - 0.13, z0 + 0.06), (tip[0] + side * 0.05, tip[1] - 0.26, z0 + 0.075)]
        path = spline(ctrl, 7)
        m = len(path)
        tube(mb, path, circle(0.021, 9), "C7_Ash", scale=lambda i, n_: (1.0 - 0.26 * (i / (n_ - 1)) ** 2,) * 2, caps=True)
        ball(mb, path[-1], 0.03, "C7_Brass", 12, 7)
        tube(mb, path[-6:-3], circle(0.0225, 9), "C7_Brass")
        tube(mb, path[:3], circle(0.0225, 9), "C7_Brass")
        ball(mb, path[0], 0.025, "C7_Brass", 10, 6)
        # A plate where the trace pulls, and its ring.
        at = path[14]
        cuboid(mb, at[0] - 0.024, at[0] + 0.024, at[1] - 0.04, at[1] + 0.04, at[2] + 0.014, at[2] + 0.024, "C7_Brass", 0.003)
        torus(mb, (at[0] + side * 0.05, at[1], at[2]), (0.0, 0.0, 1.0), 0.032, 0.032, 0.0065, "C7_Brass", 18, 6)
        pull[side] = (at[0] + side * 0.082, at[1], at[2] - 0.005)

    def buckle(at, way, half):
        """A brass frame, its bar and tongue, and the leather keeper beyond it."""
        c, s_ = way
        mb.push(frame(at, (0.0, 0.0, 1.0), (c, s_, 0.0)))
        l, w_ = half * 0.85, half + 0.009
        for x0, x1, y0, y1 in ((-l, l, w_, w_ + 0.008), (-l, l, -w_ - 0.008, -w_), (-l - 0.008, -l, -w_ - 0.008, w_ + 0.008), (l, l + 0.008, -w_ - 0.008, w_ + 0.008)):
            cuboid(mb, x0, x1, y0, y1, 0.002, 0.012, "C7_Brass", 0.002)
        cuboid(mb, -0.004, 0.004, -w_, w_, 0.006, 0.012, "C7_Brass", 0.002)
        cuboid(mb, 0.0, l + 0.012, -0.003, 0.003, 0.012, 0.016, "C7_Brass", 0.001)
        cuboid(mb, l + 0.02, l + 0.044, -half - 0.004, half + 0.004, 0.0, 0.012, "C7_Leather", 0.002)
        mb.pop()

    def holes(path, every=2, count=5, half=0.0):
        """The punched holes towards a strap's end."""
        for i in range(count):
            q = path[-4 - i * every]
            stud(mb, (q[0], q[1], q[2] + 0.0055), (0.0, 0.0, 1.0), 0.0035, "C7_Dark", 6)

    # The traces: from the hame rings away behind him, lying as they fell. Each has a buckle near the ring and is folded back on itself at the end.
    for side, ctrl in ((1, [(0.69, 0.0, 0.006), (0.74, 0.34, 0.006), (0.66, 0.8, 0.006), (0.77, 1.28, 0.006), (0.7, 1.8, 0.006), (0.46, 2.08, 0.006), (0.41, 1.86, 0.016), (0.53, 1.62, 0.016)]),
                       (-1, [(-0.69, 0.0, 0.006), (-0.7, 0.42, 0.006), (-0.82, 0.92, 0.006), (-0.7, 1.42, 0.006), (-0.84, 1.96, 0.006), (-0.72, 2.34, 0.006), (-0.56, 2.28, 0.016), (-0.6, 2.06, 0.016)])):
        ctrl = [pull[side], (pull[side][0] + side * 0.05, pull[side][1] + 0.12, 0.02)] + ctrl[1:]
        path = spline(ctrl, 12)
        stitched(mb, path, 0.026, 0.005, "C7_Leather")
        holes(path)
        sides_ = strap_sides(path)
        i = 7
        buckle((path[i][0], path[i][1], path[i][2] + 0.005), (-sides_[i][1], sides_[i][0]), 0.026)
    # The back pad: padded, stitched, where the traces' carrying straps and the reins pass; two terrets standing on it.
    pad_y, pad_w, pad_l = 1.1, 0.36, 0.12
    rows = []
    for i in range(13):
        x = -pad_w + 2 * pad_w * i / 12
        row = []
        for j in range(9):
            y = -pad_l + 2 * pad_l * j / 8
            f = 1.0 - (x / pad_w) ** 4
            g = 1.0 - (y / pad_l) ** 4
            h = 0.058 * max(0.0, f * g) ** 0.4
            row.append(mb.v(x, pad_y + y * (1.0 + 0.5 * abs(x) / pad_w), 0.008 + h))
        rows.append(row)
    for i in range(12):
        for j in range(8):
            mb.face([rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1]], "C7_Leather", smooth=True)
    for x in (-0.13, 0.13):
        torus(mb, (x, pad_y, 0.095), (0.0, 1.0, 0.0), 0.034, 0.034, 0.0065, "C7_Brass", 18, 6)
        cuboid(mb, x - 0.012, x + 0.012, pad_y - 0.012, pad_y + 0.012, 0.05, 0.066, "C7_Brass", 0.002)
    # The carrying strap that goes from trace to trace over the pad, and the girth lying loose.
    path = spline([(-0.72, pad_y + 0.02, 0.012), (-0.4, pad_y + 0.03, 0.012), (-0.2, pad_y + 0.01, 0.07), (0.2, pad_y - 0.01, 0.07), (0.4, pad_y - 0.03, 0.012), (0.72, pad_y - 0.05, 0.012)], 8)
    stitched(mb, path, 0.022, 0.004)
    path = spline([(0.32, pad_y + 0.13, 0.01), (0.2, pad_y + 0.36, 0.01), (-0.1, pad_y + 0.48, 0.01), (-0.36, pad_y + 0.38, 0.012), (-0.3, pad_y + 0.18, 0.012)], 10)
    stitched(mb, path, 0.03, 0.005)
    buckle((path[20][0], path[20][1], path[20][2] + 0.005), (1.0, -0.1), 0.03)
    # The reins, thin, through the terrets and away in loose loops.
    for x, ctrl in ((0.13, [(0.17, -0.08, 0.012), (0.2, 0.52, 0.012), (0.14, 0.92, 0.03), (0.13, 1.1, 0.098), (0.11, 1.34, 0.03), (0.19, 1.7, 0.014), (0.05, 2.0, 0.014), (-0.2, 1.92, 0.018), (-0.18, 1.62, 0.02), (0.02, 1.68, 0.024)]),
                    (-0.13, [(-0.17, -0.08, 0.012), (-0.22, 0.46, 0.012), (-0.15, 0.9, 0.03), (-0.13, 1.1, 0.098), (-0.12, 1.32, 0.03), (-0.22, 1.66, 0.016), (-0.36, 1.86, 0.016), (-0.2, 2.2, 0.018), (0.1, 2.24, 0.018), (0.22, 2.04, 0.02)])):
        ribbon(mb, spline(ctrl, 10), 0.0105, 0.003, "C7_Leather")

    # The bridle: crownpiece and two cheek straps, the blinkers, and the bit, inside the collar where she'd piled it.
    for side in (1, -1):
        path = spline([(side * 0.1, -0.26, 0.02), (side * 0.16, -0.14, 0.02), (side * 0.17, -0.02, 0.016), (side * 0.18, 0.1, 0.012)], 8)
        ribbon(mb, path, 0.012, 0.003, "C7_Leather")
        torus(mb, (side * 0.18, 0.13, 0.014), (0.0, 0.0, 1.0), 0.03, 0.03, 0.0055, "C7_Brass", 18, 6)
        # The blinker, a stiff square of leather with a brass boss.
        cx, cy = side * 0.27, -0.14
        mb.push(frame((cx, cy, 0.02), (side * 0.18, 0.0, 1.0), (1.0, 0.25 * side, 0.0)))
        cuboid(mb, -0.07, 0.07, -0.058, 0.058, 0.0, 0.006, "C7_Leather", 0.003)
        stud(mb, (0.0, 0.0, 0.006), (0.0, 0.0, 1.0), 0.02, "C7_Brass", 10)
        mb.pop()
    path = spline([(-0.1, -0.26, 0.02), (-0.05, -0.32, 0.024), (0.05, -0.32, 0.024), (0.1, -0.26, 0.02)], 6)
    ribbon(mb, path, 0.012, 0.003, "C7_Leather")
    # The bit between its rings: two jointed brass bars.
    tube(mb, [(-0.18, 0.13, 0.014), (-0.08, 0.14, 0.016), (-0.01, 0.15, 0.018)], circle(0.0065, 7), "C7_Brass")
    tube(mb, [(0.18, 0.13, 0.014), (0.08, 0.14, 0.016), (0.01, 0.15, 0.018)], circle(0.0065, 7), "C7_Brass")
    ball(mb, (0.0, 0.15, 0.018), 0.011, "C7_Brass", 8, 5)
    return mb


def witch_tub(name):
    """A coopered oak tub, 1.3 x 0.95 m and 0.62 high, two staves left long for handles: every great house has one. Hers has never held water (book XII: she never touched it), so it has dried and its staves have opened, and the hoops hang loose. Origin on the ground at its middle; long way along x."""
    mb = MB(name)
    rng = random.Random(14)
    RX0, RY0, RX1, RY1, H = 0.57, 0.4, 0.66, 0.48, 0.62
    staves = 34
    t = 0.028
    for k in range(staves):
        a0 = tau * k / staves + 0.0035
        a1 = tau * (k + 1) / staves - 0.0035 - rng.uniform(0.0, 0.006)
        handle = k in (0, staves // 2)
        tall = H + (0.12 if handle else rng.uniform(-0.012, 0.0))

        def at(a, z, inset):
            f = z / H
            return ((RX0 + (RX1 - RX0) * f - inset) * cos(a), (RY0 + (RY1 - RY0) * f - inset) * sin(a), z)

        n = 6
        for s_, inset in ((1.0, 0.0), (-1.0, t)):
            rows = [[mb.v(*at(a0 + (a1 - a0) * j / 2, tall * i / n, inset)) for j in range(3)] for i in range(n + 1)]
            for i in range(n):
                for j in range(2):
                    q = [rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]]
                    mb.face(q if s_ > 0 else q[::-1], "C7_Oak", smooth=True)
        # Its edges and rim.
        for a in (a0, a1):
            q = [mb.v(*at(a, 0.0, 0.0)), mb.v(*at(a, tall, 0.0)), mb.v(*at(a, tall, t)), mb.v(*at(a, 0.0, t))]
            mb.face(q if a == a0 else q[::-1], "C7_Oak")
        rim = [at(a0, tall, 0.0), at(a1, tall, 0.0), at(a1, tall, t), at(a0, tall, t)]
        mb.face([mb.v(*p) for p in rim], "C7_Oak")
        if handle:
            # A hand-hole through the long stave.
            mid = (a0 + a1) / 2
            c = at(mid, tall - 0.06, 0.0)
            out = (cos(mid), sin(mid), 0.0)
            for off, way in ((0.0015, out), (-t - 0.0015, (-out[0], -out[1], 0.0))):
                mb.push(frame(plus(c, out, off), way, (0.0, 0.0, 1.0)))
                ring = [mb.v(0.018 * cos(tau * i / 14), 0.034 * sin(tau * i / 14), 0.0) for i in range(14)]
                mb.face(ring, "C7_Dark")
                mb.pop()
    # The hoops, a little lower than they were made to sit.
    for z, wide in ((0.09, 0.024), (0.33, 0.02), (0.53, 0.028)):
        f = z / H
        aspect = (RX0 + (RX1 - RX0) * f) / (RY0 + (RY1 - RY0) * f)
        rf = lambda th, zz, e=aspect: 1.0 / sqrt(cos(th) ** 2 + (e * sin(th)) ** 2)
        r = RX0 + (RX1 - RX0) * f + 0.002
        slope = (RX1 - RX0) * wide / H
        lathe(mb, P("C7_Iron").to(r - slope, z - wide).to(r + 0.005 - slope, z - wide).brk().to(r + 0.005 + slope, z + wide).brk().to(r + slope, z + wide), 72, rf=rf)
    # The bottom, dry.
    lathe(mb, P("C7_Oak").to(0.0, 0.05).to(RX0 + 0.012, 0.05), 48, rf=lambda th, z: 1.0 / sqrt(cos(th) ** 2 + (RX0 / RY0 * sin(th)) ** 2))
    return mb
