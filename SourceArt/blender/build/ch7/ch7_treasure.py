"""Chapter 7's small things (book XII, XIII, XIV): the Golden Cap, the Witch's umbrella and silver whistle, the Winkies' spears, their gifts, the King of the Monkeys' chain and ruff."""
import random
from math import atan2, cos, pi, sin, tau

from ch7_shapes import (MB, P, ball, bezel, brilliant, cabochon, chain, circle, convex, cross, cuboid, dot, frame, lathe, nrm, ortho, plus, rect, set_gem, smooth, stud, sub, torus, tube)


def surface_normal(fn, u, v, du=0.01, dv=0.01):
    """fn(u, v) -> point; u-tangent x v-tangent."""
    return nrm(cross(sub(fn(u + du, v), fn(u - du, v)), sub(fn(u, v + dv), fn(u, v - dv))))


def relief(mb, fn, pts, width, tall, mat, hard=True):
    """A raised line on a surface fn(u, v): pts are (u, v); width(i, n) is its half width."""
    path = [fn(u, v) for u, v in pts]
    normals = [surface_normal(fn, u, v) for u, v in pts]
    tube(mb, path, [(-1.0, -0.4), (1.0, -0.4), (0.62, 1.0), (-0.62, 1.0)], mat, hard=hard, normals=normals, scale=lambda i, n: (width(i, n), tall))


# ---------------------------------------------------------------- The Golden Cap

def golden_cap(name):
    """Book XII: 'a Golden Cap, with a circle of diamonds and rubies running round it'. It has to fit Dorothy (XIV: she tried it on), whose head is 0.37 m across with her hair.
    The charm is written inside (we have her read it, not the field mouse tell her), so the lining carries rows of gold thread. Two wings in the gold, for the Monkeys it calls.
    She has her sunbonnet on, its brim rising to 1.45 m at the front, so it's worn pushed back behind the brim. Origin on the middle of its rim, front to -y. Inside: 0.324 across, 0.337 long."""
    mb = MB(name)
    mb.push(frame((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), (1.0, 0.0, 0.0), (0.865, 0.865, 0.865)))
    R, H = 0.197, 0.205
    Z0 = 0.068
    oval = lambda th: 1.0 + 0.055 * sin(th) ** 2

    def dome_r(t):
        return R * max(0.0, 1.0 - t ** 2.4) ** 0.55

    def lobes(th, z):
        t = (z - Z0) / (H - Z0)
        return oval(th) * (1.0 + 0.009 * smooth(0.03, 0.2, t) * (1.0 - t * t) * cos(32 * th))

    # The rolled edge, the sunk band for the stones, the bead over it.
    lathe(mb, P("C7_Gold").to(0.187, 0.0).to(0.196, -0.003).to(0.204, 0.002).to(0.206, 0.009).to(0.201, 0.014).brk().m("C7_GoldAged").to(0.196, 0.015).to(0.196, 0.052).brk()
          .m("C7_Gold").to(0.201, 0.053).to(0.206, 0.057).to(0.205, 0.063).to(R, Z0), 128, rf=lambda th, z: oval(th))
    prof = P("C7_Gold").to(R, Z0)
    for i in range(1, 25):
        t = i / 24
        prof.to(dome_r(t) if i < 24 else 0.0, Z0 + (H - Z0) * t)
    lathe(mb, prof, 192, rf=lobes)
    # The lining, facing in.
    lin = P("C7_Silk").to(0.0, H - 0.012)
    for i in range(23, 0, -1):
        t = i / 24
        lin.to(0.186 * max(0.0, 1.0 - t ** 2.4) ** 0.55, Z0 + (H - 0.012 - Z0) * t)
    lin.to(0.187, Z0 - 0.02).to(0.187, 0.0)
    lathe(mb, lin, 96, rf=lambda th, z: oval(th))

    def S(th, t):
        r = dome_r(max(0.0, min(0.995, t))) * oval(th)
        return (r * cos(th), r * sin(th), Z0 + (H - Z0) * t)

    # The circle of diamonds and rubies, with a bead of gold between each.
    count = 16
    for k in range(count):
        th = k * tau / count
        out = (cos(th), sin(th), 0.0)
        at = (0.197 * oval(th) * cos(th), 0.197 * oval(th) * sin(th), 0.0335)
        if k % 2 == 0:
            set_gem(mb, at, out, 0.0135, "C7_Diamond", "brilliant", x_hint=(0.0, 0.0, 1.0), n=14)
        else:
            set_gem(mb, at, out, 0.0135, "C7_Ruby", "brilliant", x_hint=(0.0, 0.0, 1.0), stretch=1.18, n=14)
        th2 = th + tau / count / 2
        ball(mb, (0.1985 * oval(th2) * cos(th2), 0.1985 * oval(th2) * sin(th2), 0.0335), 0.0034, "C7_Gold", 8, 4)
    # The wings: rooted at the temple and fanned out over the side of the dome, the lowest feathers longest, with small coverts at the root.
    span_t = (H - Z0) * 1.25
    for side in (1, -1):
        mirror = (lambda th: th) if side > 0 else (lambda th: pi - th)

        def on(su, sv):
            return (mirror(-0.86 + su / 0.19), 0.17 + sv / span_t)

        count = 6
        for i in range(count):
            f = i / (count - 1)
            ang = -0.12 + 1.02 * f
            length = 0.275 - 0.125 * f
            n = 18
            pts = []
            for j in range(n):
                u = j / (n - 1)
                d = length * u
                pts.append(on(d * cos(ang) + 0.016, d * sin(ang) - 0.02 * u * u + 0.004))
            shape = lambda j, m, w=0.0172 - 0.0012 * i: w * (0.42 + 0.58 * sin(pi * min(1.0, (j / (m - 1)) ** 0.9 * 0.88 + 0.12)) ** 0.5) * (1.0 if j < m - 2 else 0.6 if j < m - 1 else 0.2)
            relief(mb, S, pts, shape, 0.0034 + 0.0009 * (count - i), "C7_Gold")
            relief(mb, S, pts[1:-1], lambda j, m: 0.0015, 0.0046 + 0.0009 * (count - i), "C7_GoldAged", hard=False)
        for i in range(6):
            ang = -0.6 + 0.5 * i
            pts = [on(0.018 + 0.052 * (j / 7) * cos(ang), 0.004 + 0.052 * (j / 7) * sin(ang)) for j in range(8)]
            relief(mb, S, pts, lambda j, m: 0.0098 * sin(pi * min(1.0, 0.16 + 0.8 * j / (m - 1))) ** 0.6 + 0.001, 0.01025 + 0.0003 * i, "C7_Gold")
    # A ruby over the brow where the wings meet, and the button on top.
    front = -pi / 2
    set_gem(mb, S(front, 0.13), surface_normal(S, front, 0.13), 0.02, "C7_Ruby", "brilliant", x_hint=(0.0, 0.0, 1.0), stretch=1.25)
    lathe(mb, P("C7_Gold").to(0.034, H - 0.008).to(0.028, H - 0.002).to(0.016, H + 0.002).to(0.011, H + 0.008).to(0.014, H + 0.012).to(0.018, H + 0.02).to(0.016, H + 0.029).to(0.008, H + 0.036).to(0.0, H + 0.038), 28)
    # The words of the charm in gold thread, inside: not to read at this size, but it is written there.
    rng = random.Random(7)
    for z in (0.05, 0.072, 0.094, 0.116):
        rr = 0.186 * max(0.0, 1.0 - max(0.0, (z + 0.007 - Z0) / (H - 0.012 - Z0)) ** 2.4) ** 0.55 - 0.0012
        th = 0.0
        while th < tau - 0.05:
            a = 0.012 + rng.random() * 0.03
            ov0, ov1 = oval(th), oval(th + a)
            quad = [(rr * ov0 * cos(th), rr * ov0 * sin(th), z), (rr * ov0 * cos(th), rr * ov0 * sin(th), z + 0.007), (rr * ov1 * cos(th + a), rr * ov1 * sin(th + a), z + 0.007), (rr * ov1 * cos(th + a), rr * ov1 * sin(th + a), z)]
            mb.face([mb.v(*p) for p in quad], "C7_Gold")
            th += a + 0.006 + rng.random() * 0.012
    mb.pop()
    return mb


# ---------------------------------------------------------------- The Witch's umbrella

def witch_umbrella(name):
    """As in ART-267: furled, charcoal, a crook of wood with a brass collar, a brass ferrule. She beats with it (book XII), so it's a stout old thing, a little shorter than a child's arm-span.
    Origin in her fist on the straight of the handle; the ferrule down -z, crook up. 0.69 m long."""
    mb = MB(name)
    # The crook.
    path = [(0.0, 0.0, -0.075), (0.0, 0.0, -0.03), (0.0, 0.0, 0.03), (0.0, 0.0, 0.09)]
    CX, CZ, RC = -0.033, 0.095, 0.033
    for i in range(1, 15):
        a = 200 * pi / 180 * i / 14
        path.append((CX + RC * cos(a), 0.0, CZ + RC * sin(a)))
    n = len(path)
    tube(mb, path, circle(0.0108, 10), "C7_Oak", scale=lambda i, m: (1.0 - 0.15 * i / (m - 1), 1.0 - 0.15 * i / (m - 1)))
    # Its brass tip, and the collars where it meets the shaft.
    tip = plus(path[-1], nrm(sub(path[-1], path[-2])), 0.004)
    ball(mb, tip, 0.0102, "C7_Brass", 10, 6)
    lathe(mb, P("C7_Brass").to(0.012, -0.09).to(0.0125, -0.087).to(0.0115, -0.084).to(0.0125, -0.08).to(0.0125, -0.066).to(0.0138, -0.063).to(0.0125, -0.06).to(0.0115, -0.058), 16)
    # The shaft, seen only for a moment between collar and cloth.
    lathe(mb, P("C7_Ebony").to(0.0065, -0.13).to(0.0065, -0.088), 8)
    # The cloth, furled: eight folds turning a little down its length, slack at the top where the rib-ends stand out, gathered tight at the ferrule.
    def fold(th, z):
        s = smooth(-0.115, -0.15, z) * smooth(-0.475, -0.43, z)
        return 1.0 + 0.2 * s * (abs(sin(4 * (th + 3.2 * (z + 0.1)))) ** 0.75 - 0.55)

    prof = P("C7_Cloth")
    for i in range(33):
        t = i / 32
        z = -0.478 + (0.478 - 0.102) * t
        r = 0.0092 + 0.0245 * sin(pi * min(1.0, t * 0.82 + 0.03)) ** 0.8 + 0.008 * smooth(0.9, 1.0, t)
        prof.to(r, z)
    prof.to(0.012, -0.098).to(0.0066, -0.095)
    lathe(mb, prof, 120, rf=fold)
    # The rib-ends over the shoulder of the cloth.
    for k in range(8):
        th = k * tau / 8 + 0.2
        a = (0.0075 * cos(th), 0.0075 * sin(th), -0.097)
        b = (0.033 * cos(th), 0.033 * sin(th), -0.122)
        tube(mb, [a, b], circle(0.0011, 4), "C7_Iron", caps=False)
        ball(mb, b, 0.0024, "C7_Brass", 6, 4)
    # The strap round its middle, with a brass stud.
    lathe(mb, P("C7_Leather").to(0.036, -0.2385).to(0.0398, -0.2365).to(0.0398, -0.2215).to(0.036, -0.2195), 28)
    stud(mb, (0.0, -0.0398, -0.229), (0.0, -1.0, 0.0), 0.0052, "C7_Brass")
    # The ferrule.
    lathe(mb, P("C7_Steel").to(0.0, -0.542).to(0.0028, -0.536).to(0.0035, -0.522).brk().m("C7_Brass").to(0.0052, -0.521).to(0.0068, -0.482).to(0.0088, -0.48).to(0.0088, -0.474).to(0.0078, -0.472), 12)
    return mb


# ---------------------------------------------------------------- The silver whistle

def silver_whistle(name):
    """Book XII: 'she blew upon a silver whistle that hung around her neck'. The round-chambered kind, which anyone reads as a whistle even small in her hand; 8 cm long, a little larger than life.
    Its ring and a length of chain behind. Origin on the chamber's middle; mouthpiece to -y, its slot on top."""
    mb = MB(name)
    R, W = 0.0205, 0.0125       # the chamber's radius and half width
    TOP = R
    # The chamber: a drum on its side, a bead round each face, a boss in the middle of each for the pea's pin.
    mb.push(frame((0.0, 0.0, 0.0), (1.0, 0.0, 0.0), (0.0, 0.0, 1.0)))
    lathe(mb, P("C7_Silver").to(0.0, -W - 0.0019).to(0.003, -W - 0.0018).to(0.0052, -W - 0.0012).to(0.0052, -W).to(R - 0.0035, -W).to(R - 0.002, -W - 0.0004).to(R, -W + 0.0012).to(R + 0.0011, -W + 0.0022).to(R, -W + 0.0032)
          .to(R, W - 0.0032).to(R + 0.0011, W - 0.0022).to(R, W - 0.0012).to(R - 0.002, W + 0.0004).to(R - 0.0035, W).to(0.0052, W).to(0.0052, W + 0.0012).to(0.003, W + 0.0018).to(0.0, W + 0.0019), 32)
    mb.pop()
    # The mouthpiece: running forward from the top of the drum, flat on top, narrowing down to the lip.
    y0, y1 = -0.004, -0.058

    def section(y):
        t = (y0 - y) / (y0 - y1)
        hw = W * (0.975 - 0.12 * t)
        low = TOP - 0.0235 * (1.0 - t) ** 1.2 - 0.0092 * t
        return [(-hw, y, low), (hw, y, low), (hw, y, TOP - 0.0005 * t), (-hw, y, TOP - 0.0005 * t)]

    rows = [section(y0 + (y1 - y0) * i / 8) for i in range(9)]
    for k in range(4):
        k1 = (k + 1) % 4
        a = [mb.v(*r[k]) for r in rows]
        b = [mb.v(*r[k1]) for r in rows]
        for i in range(8):
            mb.face([a[i + 1], a[i], b[i], b[i + 1]], "C7_Silver", smooth=True)
    mb.face([mb.v(*p) for p in rows[-1]], "C7_Silver")
    # The mouth's dark slot in its end.
    cuboid(mb, -W * 0.72, W * 0.72, y1 - 0.0004, y1 + 0.0002, TOP - 0.0072, TOP - 0.0022, "C7_Dark")
    # The window on top: a dark slot, its sharp edge sloping up behind it.
    cuboid(mb, -W * 0.86, W * 0.86, -0.0135, -0.0015, TOP - 0.0008, TOP + 0.0003, "C7_Dark")
    wedge = lambda x, y, z: (x * W * 0.86, y, z)
    convex(mb, [[wedge(-1, -0.0014, TOP + 0.0012), wedge(1, -0.0014, TOP + 0.0012), wedge(1, 0.0075, TOP - 0.0012), wedge(-1, 0.0075, TOP - 0.0012)],
                [wedge(-1, -0.0014, TOP - 0.0012), wedge(1, -0.0014, TOP - 0.0012), wedge(1, 0.0075, TOP - 0.0012), wedge(-1, 0.0075, TOP - 0.0012)],
                [wedge(-1, -0.0014, TOP + 0.0012), wedge(1, -0.0014, TOP + 0.0012), wedge(1, -0.0014, TOP - 0.0012), wedge(-1, -0.0014, TOP - 0.0012)],
                [wedge(-1, -0.0014, TOP + 0.0012), wedge(-1, 0.0075, TOP - 0.0012), wedge(-1, -0.0014, TOP - 0.0012)],
                [wedge(1, -0.0014, TOP + 0.0012), wedge(1, 0.0075, TOP - 0.0012), wedge(1, -0.0014, TOP - 0.0012)]], "C7_Silver", (0.0, 0.002, TOP - 0.0006))
    # The ring at the back of the drum, and the chain from it.
    torus(mb, (0.0, R + 0.0058, -0.0015), (1.0, 0.0, 0.0), 0.0072, 0.0072, 0.0016, "C7_Silver", 14, 6, x_hint=(0.0, 1.0, 0.0))
    path = [(0.0, R + 0.013, -0.002), (0.0, R + 0.028, -0.004), (0.0, R + 0.046, -0.014), (0.003, R + 0.058, -0.032), (0.006, R + 0.064, -0.056), (0.008, R + 0.064, -0.086)]
    chain(mb, path, 0.0078, 0.0055, 0.00085, "C7_Silver", 8, 4)
    return mb


# ---------------------------------------------------------------- The Winkies' spears

def winkie_spear(name):
    """Book XII: 'gave them sharp spears'. A plain thing handed out to people who aren't soldiers: a rough ash shaft, a leaf of iron, a strip of their own yellow tied under it.
    Twelve at once, and they drop them: low on triangles, a real shape. 2.1 m; origin at the grip, the point up +z."""
    mb = MB(name)
    rng = random.Random(3)
    wob = {i: rng.uniform(-1.0, 1.0) for i in range(40)}

    def rough(th, z):
        return 1.0 + 0.05 * sin(3 * th + wob[int((z + 1.0) * 12) % 40])

    prof = P("C7_Ash")
    for i in range(13):
        t = i / 12
        prof.to(0.0172 - 0.0035 * t, -0.9 + (0.87 + 0.9) * t)
    lathe(mb, prof, 8, rf=rough)
    # The butt: an iron shoe.
    lathe(mb, P("C7_Iron").to(0.0, -0.96).to(0.009, -0.945).to(0.0185, -0.895).to(0.0192, -0.875).to(0.0172, -0.87), 8)
    # The leather at the grip.
    prof = P("C7_Leather").to(0.0168, -0.13)
    for i in range(9):
        z = -0.125 + 0.25 * i / 8
        prof.to(0.0192, z).to(0.018, z + 0.0156)
    prof.to(0.0165, 0.14)
    lathe(mb, prof, 8)
    # The socket and its two rivets.
    lathe(mb, P("C7_Iron").to(0.0145, 0.84).to(0.0195, 0.845).to(0.0185, 0.855).to(0.0155, 0.96).to(0.0165, 0.965).to(0.0125, 0.975), 8)
    for sign in (-1, 1):
        stud(mb, (sign * 0.0177, 0.0, 0.89), (sign, 0.0, 0.0), 0.0042, "C7_Steel", 6)
    # The leaf: flat diamond section with a midrib, its four faces creased.
    n = 12
    rows = []
    for i in range(n + 1):
        t = i / n
        w = 0.0365 * sin(pi * min(1.0, t ** 0.62)) ** 0.82 + (0.006 if t < 0.03 else 0.0)
        th = 0.0085 * (1.0 - t) ** 0.8 + 0.0008
        rows.append((0.968 + 0.232 * t, max(w, 0.0008), th))
    corners = [lambda z, w, th: (w, 0.0, z), lambda z, w, th: (0.0, th, z), lambda z, w, th: (-w, 0.0, z), lambda z, w, th: (0.0, -th, z)]
    for k in range(4):
        fa, fb = corners[k], corners[(k + 1) % 4]
        a = [mb.v(*fa(*r)) for r in rows]
        b = [mb.v(*fb(*r)) for r in rows]
        for i in range(n):
            mb.face([a[i], a[i + 1], b[i + 1], b[i]], "C7_Steel", smooth=True)
    # The socket runs on as a spine up the leaf, so the leaf has a ridge to catch the light.
    lathe(mb, P("C7_Steel").to(0.0125, 0.965).to(0.0098, 0.99).to(0.0072, 1.03).to(0.0045, 1.09).to(0.0021, 1.17).to(0.0, 1.2), 6)
    # The strip of yellow: a turn round the shaft and two tails.
    lathe(mb, P("C7_Rag").to(0.0155, 0.79).to(0.0205, 0.793).to(0.0212, 0.828).to(0.0155, 0.832), 8)
    for side, sway, long in ((1, 0.012, 0.15), (-1, -0.016, 0.115)):
        tail = [(side * 0.0185, -0.008, 0.815)]
        for i in range(1, 7):
            t = i / 6
            tail.append((side * (0.021 + 0.007 * t + 0.004 * sin(t * 5)), -0.012 + sway * t * t, 0.815 - long * t))
        tube(mb, tail, rect(0.0072, 0.0011), "C7_Rag", hard=True, normals=(side * 0.6, -0.8, 0.0), scale=lambda i, m: (1.0 - 0.35 * i / (m - 1), 1.0))
    return mb


# ---------------------------------------------------------------- The gifts (book XIII)

def gift_axe(name, blade=-1.0):
    """'An axe-handle of solid gold', the blade polished 'like burnished silver'. In SM_TinAxe's frame so it drops into the same grip: foot at the origin, haft up +z, 0.9 m,
    the blade along -x here, which is +x in Unity, where OzProps4's grip turns a blade to the front."""
    mb = MB(name)
    # The haft: the same long S, an oval that swells at the foot, a spiral of darker gold up the grip.
    path = []
    n = 26
    for i in range(n + 1):
        t = i / n
        path.append((blade * 0.012 * sin(t * pi * 1.3 + 0.2) - blade * 0.012 * sin(1.3 * pi + 0.2), 0.0, 0.9 * t))

    def waist(i, m):
        t = i / (m - 1)
        s = 1.0 + 0.55 * (1.0 - smooth(0.0, 0.12, t)) - 0.08 * smooth(0.5, 0.8, t)
        return (s, s)

    tube(mb, path, [(0.0145 * cos(tau * k / 12), 0.0195 * sin(tau * k / 12)) for k in range(12)], "C7_Gold", scale=waist, up=(1.0, 0.0, 0.0))
    def haft_at(z):
        t = z / 0.9
        return (blade * 0.012 * sin(t * pi * 1.3 + 0.2) - blade * 0.012 * sin(1.3 * pi + 0.2), 0.0)

    spiral = []
    for i in range(121):
        t = i / 120
        z = 0.13 + 0.34 * t
        a = t * tau * 7
        cx, cy = haft_at(z)
        spiral.append((cx + 0.0195 * sin(a), cy + 0.0145 * cos(a), z))
    tube(mb, spiral, circle(0.0028, 5), "C7_GoldAged")
    for z in (0.122, 0.478, 0.7):
        cx, cy = haft_at(z)
        torus(mb, (cx, cy, z), (0.0, 0.0, 1.0), 0.0195, 0.0145, 0.0042, "C7_Gold", 18, 6)
    # The head: rows from the back to the edge, lower outline to upper; thickness falls away to a bevelled edge.
    def low(u):
        return plus((-0.056, 0.0, 0.765), (1.0, 0.0, 0.0), 0.0) if False else (-0.056 + 0.17 * u, 0.765 + (-0.07) * smooth(0.45, 1.0, u) * 1.0 - 0.002 * u)

    def high(u):
        return (-0.056 + 0.19 * u, 0.862 + 0.052 * smooth(0.42, 1.0, u))

    def thick(u):
        if u < 0.3:
            return 0.027
        if u < 0.84:
            return 0.027 - (0.027 - 0.0062) * (u - 0.3) / 0.54
        return 0.0062 * (1.0 - (u - 0.84) / 0.16) + 0.0006

    def bulge(v):
        return 0.03 * sin(pi * v)

    U = [0.0, 0.05, 0.12, 0.2, 0.3, 0.42, 0.54, 0.66, 0.76, 0.84, 0.92, 1.0]
    V = 15

    def pt(u, v, y_sign):
        a, b = low(u), high(u)
        x = a[0] + (b[0] - a[0]) * v + bulge(v) * smooth(0.5, 1.0, u)
        z = a[1] + (b[1] - a[1]) * v
        # The back of the head is rounded in plan; the edges round over toward the top and bottom.
        round_v = 1.0 - 0.32 * (abs(2 * v - 1) ** 6)
        return (blade * x, y_sign * thick(u) * round_v, z)

    # Both faces, then the top and bottom edges and the poll that close them. The cheeks and the bevel are different strips, so the edge is a crease.
    for sign in (-1, 1):
        for part, us, mat in (("cheek", U[:10], "C7_Silver"), ("edge", U[9:], "C7_Steel")):
            grid = [[mb.v(*pt(u, j / V, sign)) for j in range(V + 1)] for u in us]
            for i in range(len(us) - 1):
                for j in range(V):
                    q = [grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]]
                    # u runs to +x (or -x), v up: which way that faces depends on the side and the blade's direction.
                    if sign * blade > 0:
                        q = q[::-1]
                    mb.face(q, mat, smooth=True)
    for j_at in (0.0, 1.0):
        a = [mb.v(*pt(u, j_at, -1)) for u in U]
        b = [mb.v(*pt(u, j_at, 1)) for u in U]
        for i in range(len(U) - 1):
            q = [a[i], a[i + 1], b[i + 1], b[i]]
            if (j_at > 0.5) == (blade > 0):
                q = q[::-1]
            mb.face(q, "C7_Silver", smooth=True)
    a = [mb.v(*pt(0.0, j / V, -1)) for j in range(V + 1)]
    b = [mb.v(*pt(0.0, j / V, 1)) for j in range(V + 1)]
    for j in range(V):
        q = [a[j], a[j + 1], b[j + 1], b[j]]
        if blade < 0:
            q = q[::-1]
        mb.face(q, "C7_Silver", smooth=True)
    # The eye's gold: the haft's wedge showing on top, a collar under the head, gold lines inlaid along each cheek, a sun on each.
    cx, cy = haft_at(0.9)
    lathe(mb, P("C7_Gold").to(0.0, -0.006).to(0.0205, -0.006).to(0.0215, 0.001).to(0.018, 0.007).to(0.0, 0.0095), 18, cx, cy, 0.898, rf=lambda th, z: 1.0 - 0.22 * sin(th) ** 2)
    cx, cy = haft_at(0.75)
    lathe(mb, P("C7_Gold").to(0.012, 0.0).to(0.0215, 0.0).to(0.0285, 0.003).to(0.029, 0.009).to(0.026, 0.0135).to(0.012, 0.018), 18, cx, cy, 0.745, rf=lambda th, z: 1.0 - 0.22 * sin(th) ** 2)
    for sign in (-1, 1):
        def face(u, v):
            p = pt(max(0.0, min(0.999, u)), max(0.001, min(0.999, v)), sign)
            return p

        def normal_of(u, v):
            n = surface_normal(face, u, v, 0.01, 0.01)
            return n if n[1] * sign > 0 else (-n[0], -n[1], -n[2])

        line = [(0.8, 0.04 + 0.92 * j / 24) for j in range(25)]
        tube(mb, [plus(face(u, v), normal_of(u, v), 0.0003) for u, v in line], [(-1.0, -0.4), (1.0, -0.4), (0.6, 1.0), (-0.6, 1.0)], "C7_Gold", hard=True,
             normals=[normal_of(u, v) for u, v in line], scale=lambda i, m: (0.0026, 0.0011))
        centre = (0.56, 0.5)
        at = face(*centre)
        n = normal_of(*centre)
        cabochon(mb, plus(at, n, -0.0006), n, 0.0135, "C7_Gold", x_hint=(1.0, 0.0, 0.0), tall=0.32, n=16)
        for k in range(12):
            a = k * tau / 12
            long = 0.031 if k % 2 == 0 else 0.0245
            rx, rz = (cos(a), sin(a))
            p0 = plus(at, (blade * rx, 0.0, rz), 0.0165)
            p1 = plus(at, (blade * rx, 0.0, rz), long)
            # Rays lie along the cheek's slope.
            def on(p):
                u_guess = centre[0] + (p[0] - at[0]) * blade / 0.18
                v_guess = centre[1] + (p[2] - at[2]) / 0.13
                return plus(face(u_guess, v_guess), normal_of(u_guess, v_guess), 0.0002)
            tube(mb, [on(plus(p0, sub(p1, p0), s / 4)) for s in range(5)], [(-1.0, -0.4), (1.0, -0.4), (0.5, 1.0), (-0.5, 1.0)], "C7_Gold", hard=True, normals=n, scale=lambda i, m: (0.0022 * (1.0 - i / (m - 1) * 0.8), 0.0009))
    return mb


def gift_oil_can(name):
    """'A silver oil-can, inlaid with gold and set with precious jewels'. In SM_OilCan's frame, a quarter larger so the jewels read: foot at the origin, spout leaning to -x, handle to +x. 0.24 m tall."""
    mb = MB(name)
    R = 0.066

    def body_r(z):
        t = max(0.0, min(1.0, (z - 0.012) / 0.098))
        return 0.02 + (R - 0.02) * max(0.0, 1.0 - t ** 2.1) ** 0.62

    prof = P("C7_Gold").to(0.0, 0.0).to(R + 0.006, 0.0).to(R + 0.0065, 0.004).to(R + 0.003, 0.008).to(R + 0.001, 0.011).brk().m("C7_Silver")
    for i in range(25):
        z = 0.012 + 0.098 * i / 24
        prof.to(body_r(z), z)
    prof.brk().m("C7_Gold").to(0.0225, 0.11).to(0.0235, 0.113).to(0.019, 0.116).brk().m("C7_Silver").to(0.0155, 0.118).to(0.0155, 0.124).brk().m("C7_Gold").to(0.0195, 0.125).to(0.0195, 0.133).to(0.0155, 0.135).to(0.0, 0.136)
    lathe(mb, prof, 64)

    def S(th, z):
        r = body_r(z)
        return (r * cos(th), r * sin(th), z)

    # The cap nut is six-sided, and sits over the neck.
    lathe(mb, P("C7_Gold").to(0.0, 0.126).to(0.0192, 0.126).to(0.0192, 0.134).to(0.0, 0.134), 6, flat=True, th0=0.2)
    # The gold laid in: a line at the foot, a wave over it, the shoulder's band, and a garland between the stones.
    def line_at(z, width=0.0016):
        pts = [(tau * i / 72 + 0.0, z) for i in range(73)]
        relief(mb, S, pts, lambda i, m: width, 0.0008, "C7_Gold", hard=False)

    line_at(0.0165)
    line_at(0.083, 0.0013)
    line_at(0.0635, 0.0013)
    wave = [(tau * i / 144, 0.0265 + 0.0065 * sin(tau * i / 144 * 12)) for i in range(145)]
    relief(mb, S, wave, lambda i, m: 0.0011, 0.00125, "C7_Gold", hard=False)
    stones = [("C7_Ruby", 0.0098), ("C7_Diamond", 0.0078), ("C7_Emerald", 0.0098), ("C7_Diamond", 0.0078)]
    count = 8
    for k in range(count):
        th = (k + 0.5) * tau / count
        z = 0.0465
        stone, r = stones[k % 4]
        set_gem(mb, S(th, z), surface_normal(S, th, z, 0.02, 0.002), r, stone, "brilliant" if stone == "C7_Diamond" else "cabochon", x_hint=(0.0, 0.0, 1.0), n=12)
        # Little sprays of gold between each two.
        for v in (-1, 1):
            th0 = (k + 1) * tau / count
            leaf = [(th0 + v * 0.02 + v * 0.16 * s / 7, z + 0.012 * sin(pi * s / 7) * (1 if v > 0 else 1) - 0.002) for s in range(8)]
            relief(mb, S, leaf, lambda i, m: 0.0012 * (1.0 - i / (m - 1) * 0.6), 0.0007, "C7_Gold", hard=False)
            leaf = [(th0 + v * 0.02 + v * 0.16 * s / 7, z - 0.012 * sin(pi * s / 7) + 0.002) for s in range(8)]
            relief(mb, S, leaf, lambda i, m: 0.0012 * (1.0 - i / (m - 1) * 0.6), 0.00105, "C7_Gold", hard=False)
        ball(mb, S((k + 1) * tau / count, z), 0.0024, "C7_Gold", 8, 4)
    # Gems round the shoulder, small.
    for k in range(6):
        th = k * tau / 6 + 0.25
        z = 0.094
        set_gem(mb, S(th, z), surface_normal(S, th, z, 0.02, 0.002), 0.0048, "C7_Emerald" if k % 2 else "C7_Ruby", "cabochon", x_hint=(0.0, 0.0, 1.0), n=10)
    # The spout, rising from the cap and bent at its tip.
    path = [(-0.002, 0.0, 0.133), (-0.012, 0.0, 0.158), (-0.024, 0.0, 0.185), (-0.038, 0.0, 0.212), (-0.05, 0.0, 0.231), (-0.067, 0.0, 0.239)]
    fine = []
    for a, b in zip(path, path[1:]):
        for s in range(3):
            fine.append(plus(a, sub(b, a), s / 3))
    fine.append(path[-1])
    tube(mb, fine, circle(0.0088, 12), "C7_Silver", scale=lambda i, m: (1.0 - 0.68 * i / (m - 1), 1.0 - 0.68 * i / (m - 1)))
    for t in (1, 8, 12):
        r = 0.0088 * (1.0 - 0.68 * t / (len(fine) - 1))
        torus(mb, fine[t], sub(fine[t + 1], fine[t - 1]), r, r, 0.0013, "C7_Gold", 12, 5)
    # The handle: a strap, its ends riveted to the shoulder and the foot.
    path = [(0.055, 0.0, 0.086), (0.076, 0.0, 0.103), (0.102, 0.0, 0.103), (0.117, 0.0, 0.082), (0.118, 0.0, 0.056), (0.103, 0.0, 0.032), (0.082, 0.0, 0.02), (0.068, 0.0, 0.0175)]
    fine = []
    for i in range(len(path) - 1):
        p0, p1, p2, p3 = path[max(i - 1, 0)], path[i], path[i + 1], path[min(i + 2, len(path) - 1)]
        for s in range(4):
            t = s / 4
            fine.append(tuple(0.5 * (2 * p1[k] + (p2[k] - p0[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t * t + (3 * p1[k] - p0[k] - 3 * p2[k] + p3[k]) * t ** 3) for k in range(3)))
    fine.append(path[-1])
    tube(mb, fine, rect(0.0072, 0.0016), "C7_Silver", hard=True, up=(0.0, 0.0, 1.0), normals=[nrm((p[0] - 0.09, 0.0, p[2] - 0.06)) for p in fine])
    stud(mb, (0.0553, 0.0, 0.0875), (0.7, 0.0, 0.7), 0.0042, "C7_Gold")
    stud(mb, (0.0675, 0.0, 0.0195), (0.2, 0.0, 1.0), 0.0042, "C7_Gold")
    return mb


def gift_stick(name):
    """'A gold-headed walking stick, to keep him from stumbling'. Foot at the origin, up +z, 0.98 m, for a scarecrow's height."""
    mb = MB(name)
    lathe(mb, P("C7_Ebony").to(0.0104, 0.04).to(0.0136, 0.88), 14)
    # The ferrule.
    lathe(mb, P("C7_Steel").to(0.0, 0.0).to(0.0078, 0.0).to(0.0086, 0.006).brk().m("C7_Gold").to(0.0094, 0.007).to(0.0108, 0.044).to(0.0124, 0.046).to(0.0124, 0.051).to(0.0106, 0.053), 14)
    # The head.
    def flutes(th, z):
        return 1.0 + 0.045 * smooth(0.916, 0.925, z) * (1.0 - smooth(0.956, 0.968, z)) * cos(12 * th)

    prof = P("C7_Gold").to(0.0132, 0.874).to(0.0162, 0.876).to(0.0162, 0.884).to(0.014, 0.887).to(0.0138, 0.893).to(0.0182, 0.897).to(0.0186, 0.902).to(0.0142, 0.906).to(0.0156, 0.912)
    for i in range(1, 15):
        a = -1.05 + (pi / 2 + 1.05 - 0.28) * i / 14
        prof.to(0.0335 * cos(a), 0.9425 + 0.0335 * sin(a) * 1.05)
    prof.to(0.0098, 0.9775).to(0.0095, 0.981).to(0.012, 0.9835).to(0.0078, 0.9875).to(0.0, 0.989)
    lathe(mb, prof, 48, rf=flutes)
    return mb


def _plated_ring(mb, rx, ry, wide, thick, plates, gap, mat_plate="C7_Gold", mat_band="C7_GoldAged"):
    """A collar: a dark band and plates on it, round z at the origin, their edges beaded; front to -y."""
    rf = lambda th, z: 1.0 + (ry / rx - 1.0) * sin(th) ** 2
    half = wide / 2
    lathe(mb, P(mat_band).to(rx - thick, half).to(rx - thick, -half).brk().to(rx + thick * 0.2, -half).to(rx + thick * 0.2, half).to(rx - thick, half), 96, rf=rf)

    def S(th, z):
        r = rx * rf(th, 0.0)
        return (r * cos(th), r * sin(th), z)

    for k in range(plates):
        a0 = k * tau / plates + gap
        a1 = (k + 1) * tau / plates - gap
        n = 7
        ring_out = []
        ring_in = []
        top_faces = []
        for i in range(n + 1):
            th = a0 + (a1 - a0) * i / n
            c, s = cos(th), sin(th)
            r = rx * rf(th, 0.0)
            ring_out.append(((r + thick * 0.75) * c, (r + thick * 0.75) * s))
            ring_in.append((r * c, r * s))
        hz, dz = half * 0.92, half * 0.12
        # One curved tablet, its edges stepped.
        levels = [(ring_in, hz + dz * 0.4), (ring_in, hz), (ring_out, hz - dz), (ring_out, -(hz - dz)), (ring_in, -hz), (ring_in, -(hz + dz * 0.4))]
        rows = [[mb.v(p[0], p[1], z) for p in ring] for ring, z in levels[1:5]]
        for a, b in zip(rows, rows[1:]):
            for i in range(n):
                mb.face([a[i + 1], a[i], b[i], b[i + 1]], mat_plate, smooth=False)
        # Its two ends.
        for col, flip in ((0, True), (n, False)):
            q = [rows[0][col], rows[1][col], rows[2][col], rows[3][col]]
            mb.face(q[::-1] if flip else q, mat_plate)


def gift_collar_lion(name):
    """'A golden collar' (book XIII: Toto and the Lion each). His mane is half a metre deep and nothing round his neck would show, so the plated band goes behind the mane over his shoulders,
    and from inside the mane a heavy chain comes out across his chest, under his chin, and carries a sun.
    Already turned for him: goes on his bone Head_1 at his rest pose, no rotation. Origin at that bone, (0.005, -0.17, 1.07) in his model; front -y."""
    mb = MB(name)
    rx, ry = 0.335, 0.51
    lean = 0.8
    rf = lambda th: 1.0 + (ry / rx - 1.0) * sin(th) ** 2
    plates = 22
    mb.push(frame((0.0, -0.08, -0.2), (0.0, -sin(lean), cos(lean)), (1.0, 0.0, 0.0)))
    _plated_ring(mb, rx, ry, 0.085, 0.016, plates, 0.01)
    # A stud at each plate's middle, a ruby every third.
    for k in range(plates):
        th = (k + 0.5) * tau / plates
        r = rx * rf(th) + 0.012
        out = (cos(th), sin(th), 0.0)
        at = (r * cos(th), r * sin(th), 0.0)
        if k % 3 == 0:
            set_gem(mb, at, out, 0.012, "C7_Ruby", "cabochon", x_hint=(0.0, 0.0, 1.0), n=12)
        else:
            stud(mb, at, out, 0.0085, "C7_Gold", 10, x_hint=(0.0, 0.0, 1.0))
    mb.pop()

    def lion(x, y, z):
        return (x - 0.005, y + 0.17, z - 1.07)

    # The chain, each way from the sun, lying on the mane under his chin and into it at the sides.
    for side in (1, -1):
        path = [(0.005 + side * x, y, z) for x, y, z in ((0.02, -1.022, 0.962), (0.06, -1.012, 0.972), (0.11, -0.992, 0.99), (0.19, -0.962, 1.03), (0.26, -0.905, 1.045), (0.3, -0.83, 1.05), (0.31, -0.74, 1.05))]
        chain(mb, [lion(*q) for q in path], 0.038, 0.026, 0.0056, "C7_Gold", 10, 5, seed_axis=(0.0, -1.0, 0.0))
    # The sun, from the Winkies, with a great ruby in it.
    centre = lion(0.005, -1.038, 0.875)
    face = nrm((0.0, -1.0, 0.1))
    torus(mb, plus(centre, (0.0, 0.0, 1.0), 0.09), (1.0, 0.0, 0.0), 0.015, 0.015, 0.0044, "C7_Gold", 14, 6, x_hint=(0.0, 0.0, 1.0))
    mb.push(frame(centre, face, (0.0, 0.0, 1.0), (1.2, 1.2, 1.2)))
    lathe(mb, P("C7_Gold").to(0.0, -0.012).to(0.058, -0.012).to(0.062, -0.006).to(0.062, 0.002).to(0.052, 0.008).to(0.047, 0.004).to(0.03, 0.01).to(0.0, 0.01), 32)
    for k in range(16):
        a = k * tau / 16
        long = 0.092 if k % 2 == 0 else 0.076
        convex(mb, [[(0.05 * cos(a - 0.11), 0.05 * sin(a - 0.11), 0.004), (0.05 * cos(a + 0.11), 0.05 * sin(a + 0.11), 0.004), (long * cos(a), long * sin(a), -0.002)],
                    [(0.05 * cos(a - 0.11), 0.05 * sin(a - 0.11), -0.008), (0.05 * cos(a + 0.11), 0.05 * sin(a + 0.11), -0.008), (long * cos(a), long * sin(a), -0.002)],
                    [(0.05 * cos(a - 0.11), 0.05 * sin(a - 0.11), 0.004), (0.05 * cos(a - 0.11), 0.05 * sin(a - 0.11), -0.008), (long * cos(a), long * sin(a), -0.002)],
                    [(0.05 * cos(a + 0.11), 0.05 * sin(a + 0.11), 0.004), (0.05 * cos(a + 0.11), 0.05 * sin(a + 0.11), -0.008), (long * cos(a), long * sin(a), -0.002)]],
               "C7_Gold", (0.066 * cos(a), 0.066 * sin(a), -0.002))
    mb.pop()
    set_gem(mb, plus(centre, face, 0.011), face, 0.034, "C7_Ruby", "brilliant", x_hint=(0.0, 0.0, 1.0), n=20)
    return mb


def gift_collar_toto(name):
    """'A golden collar', his size: a plain band, a buckle, a round tag. Round his neck under his ears, high behind and low on his chest.
    Already turned for him: goes on his neck bone at his rest pose, no rotation. Origin at its middle, (0, -0.131, 0.257) in his model; front -y."""
    mb = MB(name)
    rx, ry = 0.102, 0.098
    lean = 0.74
    rf = lambda th, z: 1.0 + (ry / rx - 1.0) * sin(th) ** 2
    half = 0.0145
    mb.push(frame((0.0, 0.0, 0.0), (0.0, -sin(lean), cos(lean)), (1.0, 0.0, 0.0)))
    lathe(mb, P("C7_Gold").to(rx, half).to(rx - 0.002, half).brk().to(rx - 0.002, -half).to(rx, -half).brk().to(rx + 0.0022, -half).to(rx + 0.0034, -half + 0.0024).to(rx + 0.0034, half - 0.0024).to(rx + 0.0022, half).to(rx, half), 80, rf=rf)
    # Studs along it.
    for k in range(20):
        th = k * tau / 20 + 0.2
        r = rx * rf(th, 0.0) + 0.0032
        stud(mb, (r * cos(th), r * sin(th), 0.0), (cos(th), sin(th), 0.0), 0.0042, "C7_GoldAged", 8, x_hint=(0.0, 0.0, 1.0))
    # The buckle, at the back of his neck.
    at = (0.0, ry + 0.004, 0.0)
    torus(mb, at, (0.0, 1.0, 0.0), 0.021, 0.016, 0.0026, "C7_Gold", 16, 6, x_hint=(1.0, 0.0, 0.0))
    mb.pop()
    # The ring and tag, under his chin, hanging plumb from the front of the band.
    y = -(ry + 0.004) * cos(lean)
    z = -(ry + 0.004) * sin(lean)
    torus(mb, (0.0, y - 0.004, z - 0.016), (1.0, 0.0, 0.0), 0.0147, 0.0147, 0.0019, "C7_Gold", 16, 6, x_hint=(0.0, 0.0, 1.0))
    mb.push(frame((0.0, y - 0.026, z - 0.042), (0.0, -1.0, 0.4), (0.0, 0.0, 1.0), (1.3, 1.3, 1.3)))
    lathe(mb, P("C7_Gold").to(0.0, -0.0022).to(0.0165, -0.0022).to(0.0172, 0.0).to(0.016, 0.0018).to(0.013, 0.0014).to(0.0125, 0.0022).to(0.0, 0.0024), 20)
    mb.pop()
    return mb


def gift_bracelet(name):
    """'A beautiful bracelet studded with diamonds'. Her wrist is 5.4 cm across; this is 7.4 cm inside, so it can slide a little down her arm. Axis z; origin at its middle."""
    mb = MB(name)
    rx, ry = 0.037, 0.033
    rf = lambda th, z: 1.0 + (ry / rx - 1.0) * sin(th) ** 2
    half = 0.0075
    lathe(mb, P("C7_Gold").to(rx, half).to(rx - 0.0016, half * 0.8).to(rx - 0.0016, -half * 0.8).to(rx, -half).to(rx + 0.0022, -half).to(rx + 0.0034, -half * 0.7).to(rx + 0.0034, half * 0.7).to(rx + 0.0022, half).to(rx, half), 48, rf=rf)
    count = 11
    for k in range(count):
        th = k * tau / count - pi / 2
        r = rx * rf(th, 0.0) + 0.0034
        out = (cos(th), sin(th), 0.0)
        at = (r * cos(th), r * sin(th), 0.0)
        big = k == 0
        set_gem(mb, at, out, 0.0078 if big else 0.0058, "C7_Diamond", "brilliant", x_hint=(0.0, 0.0, 1.0), n=12)
        th2 = th + tau / count / 2
        r2 = rx * rf(th2, 0.0) + 0.0036
        for z in (-0.0042, 0.0042):
            ball(mb, (r2 * cos(th2), r2 * sin(th2), z), 0.0014, "C7_Gold", 6, 4)
    return mb


# ---------------------------------------------------------------- The King of the Winged Monkeys

# The Monkey King is the Tripo Winged Monkey at 1.5 m (Ch7Builder3: 1.25 times its 1.2). His chain and ruff are made on his own body:
# KING_NECK is the neck's middle at its foot, where both have their origin, on the model scaled to 1.5 m (Blender, front -y).
KING_MODEL = "D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Characters/WingedMonkey/SK_WingedMonkey.fbx"
KING_SCALE = 1.25
KING_NECK = (0.003, -0.09, 1.14)
KING_SHOULDER = 0.125
_king = {}


def king_body():
    """How far his skin is from the neck's axis, outward at angle th (0 = his left, -pi/2 = front) and height z over KING_NECK; his wings left out. None if the model isn't there."""
    if "f" in _king:
        return _king["f"]
    import bpy
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    import os
    model = os.environ.get("YBR_KING_MODEL", KING_MODEL)   # a model built but not yet imported, to fit to first
    if not os.path.exists(model):
        _king["f"] = None
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=model)
    new = [o for o in bpy.data.objects if o not in before]
    body = next(o for o in new if o.type == "MESH")
    names = {g.index: g.name for g in body.vertex_groups}
    verts, keep = [], {}
    for v in body.data.vertices:
        if any(names[g.group].startswith("Wing") and g.weight > 0.2 for g in v.groups):
            continue
        keep[v.index] = len(verts)
        verts.append(body.matrix_world @ v.co * KING_SCALE)
    faces = [[keep[i] for i in p.vertices] for p in body.data.polygons if all(i in keep for i in p.vertices)]
    tree = BVHTree.FromPolygons(verts, faces)
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    centre = Vector(KING_NECK)

    def reach(th, z):
        o = centre + Vector((0.0, 0.0, z))
        hit = tree.ray_cast(o, Vector((cos(th), sin(th), 0.0)), 0.5)
        # Never out along his arms: the model stands with them straight out, and in the game they hang. His shoulders' half width.
        return min(hit[3] if hit[0] is not None else 0.08, KING_SHOULDER)

    _king["f"] = reach
    return reach


def _neck_path(rx, ry, drop, n=96):
    """A chain round the neck falling to a point on the chest; front -y, starting at the back."""
    pts = []
    for i in range(n + 1):
        a = pi / 2 + tau * i / n
        fall = max(0.0, -sin(a)) ** 2.4
        pts.append((rx * cos(a) * (1.0 + 0.1 * fall), ry * sin(a) - 0.05 * fall, -drop * fall))
    return pts


def monkey_chain(name):
    """ART-269: a gold chain and a green stone in a gold oval. For a neck of 0.2 m across at his 1.5 m; to fit when the Monkey is in from Tripo. Origin at the neck's middle, front -y."""
    mb = MB(name)
    drop = 0.25
    path = _neck_path(0.115, 0.105, drop)
    body = king_body()
    if body:
        # Each link out from the axis to lie on what the ruff makes of him there: his skin, the ruff's body, its tufts.
        fitted = []
        for x, y, z in path:
            th = atan2(y, x)
            r = body(th, z) + _ruff_gap(z) + (0.03 if z > -0.32 else 0.012)
            fitted.append((r * cos(th), r * sin(th), z))
        path = fitted
    chain(mb, path, 0.0235, 0.0175, 0.0034, "C7_Gold", 10, 5, seed_axis=(0.0, 0.0, 1.0))
    bottom = path[len(path) // 2] if body else (0.0, -0.105 - 0.05, -drop)
    torus(mb, plus(bottom, (0.0, 0.0, -0.0125), 1.0), (1.0, 0.0, 0.0), 0.0115, 0.0115, 0.0028, "C7_Gold", 14, 6, x_hint=(0.0, 0.0, 1.0))
    at = plus(bottom, (0.0, -0.004, -0.058), 1.0)
    mb.push(frame(at, (0.0, -1.0, 0.0), (0.0, 0.0, 1.0), (1.26, 1.0, 1.0)))
    lathe(mb, P("C7_Gold").to(0.0, -0.007).to(0.029, -0.007).to(0.031, -0.002).to(0.031, 0.003).to(0.0275, 0.007).to(0.024, 0.004).to(0.022, 0.0).to(0.0, 0.0), 32)
    mb.pop()
    cabochon(mb, plus(at, (0.0, -1.0, 0.0), 0.002), (0.0, -1.0, 0.0), 0.0222, "C7_Emerald", x_hint=(0.0, 0.0, 1.0), stretch=1.26, tall=0.62, n=28)
    # The beads round the frame.
    for k in range(18):
        a = k * tau / 18
        ball(mb, plus(at, (0.031 * sin(a), -0.004, 0.039 * cos(a))), 0.0026, "C7_Gold", 6, 4)
    ball(mb, plus(at, (0.0, 0.0, -0.0445)), 0.0058, "C7_Gold", 10, 6, squash=1.3)
    return mb


def _ruff_gap(z):
    """How far the ruff's body stands off his skin: close at the throat, fuller over the shoulders and down the bib."""
    return 0.012 + 0.03 * min(1.0, max(0.0, (0.075 - z) / 0.1))


def monkey_ruff(name):
    """ART-269: 'a white ruff round his wise, tired face', running down his chest in a bib. In the fur of the Lion's mane and Toto's coat: flat tufts, sharp at the edge and the point, shingled over a plain body.
    Rigid, so it goes on the neck or chest bone. Origin at the neck's middle, front -y. For a neck 0.2 m across at his 1.5 m; to fit when the Monkey is in from Tripo."""
    mb = MB(name)
    rng = random.Random(11)
    # On his own body, the top comes just under his chin; higher, it was a white beard.
    TOP = 0.03 if king_body() else 0.075

    def hem(th):
        # Short at the back, down to a point on his chest.
        return -0.085 - 0.27 * max(0.0, -sin(th)) ** 5

    def radius(z):
        if z > -0.03:
            return 0.092 + 0.076 * sin(max(0.0, min(1.0, (TOP - z) / 0.105)) * pi / 2) ** 0.8
        return 0.168 - 0.014 * min(1.0, (-0.03 - z) / 0.34)

    body = king_body()

    def at(th, z, lift, inset=0.0):
        if body:
            r = body(th, z) + _ruff_gap(z) - inset
            return ((r + lift) * cos(th), (r + lift) * sin(th), z + lift * 0.12)
        r = radius(z) - inset
        return (r * cos(th) + lift * cos(th), 0.9 * r * sin(th) + lift * sin(th), z + lift * 0.12)

    # The body: outside down to the hem, then inside back up to the neck, closed.
    columns, rows = 72, 20
    grid = []
    for j in range(rows + 1):
        grid.append([mb.v(*at(tau * i / columns, TOP + (hem(tau * i / columns) - TOP) * j / rows, 0.0)) for i in range(columns)])
    for j in range(5):
        v = 1.0 - j / 4
        line = []
        for i in range(columns):
            th = tau * i / columns
            z = TOP + (hem(th) - TOP) * v - 0.002
            line.append(mb.v(*at(th, z, 0.0, 0.008 if body else 0.03 if radius(z) > 0.1 else 0.012)))
        grid.append(line)
    for j in range(len(grid)):
        a, b = grid[j], grid[(j + 1) % len(grid)]
        for i in range(columns):
            i1 = (i + 1) % columns
            mb.face([a[i], b[i], b[i1], a[i1]], "C7_Fur", smooth=True)

    def tuft(th, z0, length, wide, flare, sway):
        n = 9
        path, out = [], []
        for i in range(n):
            t = i / (n - 1)
            a = th + sway * t * t
            path.append(at(a, z0 - length * t, 0.002 + flare * t * t))
            out.append((cos(a), sin(a), 0.12))

        def size(i, m):
            t = i / (m - 1)
            w = wide * (0.6 + 0.4 * smooth(0.0, 0.3, t)) * max(0.012, 1.0 - t ** 2.2) ** 0.8
            return (w, min(0.011, w * 0.42))

        tube(mb, path, [(-1.0, 0.0), (0.0, -0.25), (1.0, 0.0), (0.0, 1.0)], "C7_Fur", hard=True, scale=size, normals=out)

    # A row at a time from the top: short round the throat, longest on the chest.
    z, row = TOP - 0.004, 0
    while z > -0.39:
        grown = min(1.0, (TOP - z) / 0.13)
        length = 0.072 + 0.062 * grown
        wide = 0.018 + 0.013 * grown
        count = max(4, int(tau * radius(z) / (wide * 1.3)))
        for k in range(count):
            th = tau * (k + (0.5 if row % 2 else 0.0)) / count + rng.uniform(-0.05, 0.05)
            if z - length * 0.3 > hem(th):
                tuft(th, z + rng.uniform(-0.008, 0.008), length * rng.uniform(0.86, 1.22), wide * rng.uniform(0.9, 1.14), 0.02 * rng.uniform(0.65, 1.35), rng.uniform(-0.12, 0.12))
        z -= length * 0.42
        row += 1
    return mb
