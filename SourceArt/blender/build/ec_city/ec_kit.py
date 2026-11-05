"""The Emerald City's building kit: real architecture from code, not boxes.

Everything goes through one mesh builder (MB). Walls are drawn in "wall space" (u along the wall, v up, w out of it), so
one set of ornaments serves a flat palace front and each side of a 24-sided tower. Openings are real holes with a reveal
and glass set back behind them; mouldings are swept along their outlines; hard creases are split vertices, so the shading
survives FBX and Unity's "Import" normals. UVs are metres on a box projection unless a part gives its own (dome scales).

Coordinates: Blender metres. x = Unity x, y = Unity z (north, into the city), z = up. Fronts face south (-y).
"""
import math
from math import sin, cos, tan, pi, tau, atan2, sqrt

# The materials every part may use. The names are the FBX slot names; Unity's EmeraldCityArt maps them.
MATERIALS = ["EC_Marble", "EC_Jade", "EC_Trim", "EC_Deep", "EC_Gold", "EC_Glass", "EC_Emerald", "EC_DomeTile", "EC_Ivory", "EC_Verde", "EC_Mosaic", "EC_Crystal", "EC_Leaf", "EC_Cloth", "EC_Sun", "EC_Inlay", "EC_Wood", "EC_Silk"]
M = {name: i for i, name in enumerate(MATERIALS)}
BRK = object()      # in a profile: a hard crease here


class MB:
    """Accumulates vertices and faces; turned into a Blender object at the end (ec_blend.to_object)."""

    def __init__(self, name):
        self.name = name
        self.vx = []
        self.faces = []
        self.mats = []
        self.smooth = []
        self.uvs = {}
        self._stack = []
        self.T = lambda x, y, z: (x, y, z)

    def push(self, fn):
        prev = self.T
        self._stack.append(prev)
        self.T = lambda x, y, z: prev(*fn(x, y, z))

    def pop(self):
        self.T = self._stack.pop()

    def v(self, x, y, z):
        self.vx.append(self.T(x, y, z))
        return len(self.vx) - 1

    def face(self, idx, mat, smooth=False, uv=None):
        # By place, not just by index: a lathe's point or a mitre's corner would leave a zero-length edge or a zero-area face in the mesh.
        seen, out, out_uv = set(), [], []
        for k, i in enumerate(idx):
            at = tuple(round(c, 4) for c in self.vx[i])
            if at not in seen:
                seen.add(at)
                out.append(i)
                if uv:
                    out_uv.append(uv[k])
        if len(out) < 3:
            return
        self.faces.append(out)
        self.mats.append(M[mat] if isinstance(mat, str) else mat)
        self.smooth.append(smooth)
        if uv:
            self.uvs[len(self.faces) - 1] = out_uv

    @property
    def tris(self):
        return sum(len(f) - 2 for f in self.faces)


# ---------------------------------------------------------------- Transforms

def move(dx, dy, dz=0.0):
    return lambda x, y, z: (x + dx, y + dy, z + dz)


def turn(angle):
    c, s = cos(angle), sin(angle)
    return lambda x, y, z: (x * c - y * s, x * s + y * c, z)


def wall(ox, oy, oz, nx, ny):
    """Wall space: u along the wall (to the right, seen from outside), v up, w along the outward normal (nx, ny)."""
    ux, uy = -ny, nx
    return lambda u, v, w: (ox + u * ux + w * nx, oy + u * uy + w * ny, oz + v)


def drop_faces(mb, first, gone):
    """Takes out the faces from index first on whose corners gone(points) says should go; the vertices can stay, nothing draws them."""
    keep = [i for i in range(first, len(mb.faces)) if not gone([mb.vx[v] for v in mb.faces[i]])]
    uvs = {k: v for k, v in mb.uvs.items() if k < first}
    for new, old in enumerate(keep, first):
        if old in mb.uvs:
            uvs[new] = mb.uvs[old]
    mb.faces[first:] = [mb.faces[i] for i in keep]
    mb.mats[first:] = [mb.mats[i] for i in keep]
    mb.smooth[first:] = [mb.smooth[i] for i in keep]
    mb.uvs = uvs


# ---------------------------------------------------------------- Profiles

class P:
    """A profile bottom to top round the outside: (r, z) points, material changes and hard creases."""

    def __init__(self, mat="EC_Trim"):
        self.items = [mat]
        self.r = 0.0
        self.z = 0.0

    def m(self, mat):
        self.items.append(mat)
        return self

    def brk(self):
        self.items.append(BRK)
        return self

    def to(self, r, z):
        self.items.append((r, z))
        self.r, self.z = r, z
        return self

    def up(self, dz, dr=0.0):
        return self.to(self.r + dr, self.z + dz)

    def out(self, dr):
        return self.to(self.r + dr, self.z)

    def curve(self, fn, n):
        for i in range(1, n + 1):
            self.to(*fn(i / n))
        return self

    def ogee(self, dr, dz, n=6):
        """An S-curved moulding from here, out by dr and up by dz."""
        r0, z0 = self.r, self.z
        return self.curve(lambda t: (r0 + dr * (t * t * (3 - 2 * t)), z0 + dz * t), n).brk()

    def cove(self, dr, dz, n=5):
        """Concave quarter: rises first, then swings out (the under side of a cornice)."""
        r0, z0 = self.r, self.z
        return self.curve(lambda t: (r0 + dr * (1 - cos(t * pi / 2)), z0 + dz * sin(t * pi / 2)), n).brk()

    def ovolo(self, dr, dz, n=5):
        """Convex quarter: swings out first, then rises."""
        r0, z0 = self.r, self.z
        return self.curve(lambda t: (r0 + dr * sin(t * pi / 2), z0 + dz * (1 - cos(t * pi / 2))), n).brk()

    def torus(self, depth, dz, n=6):
        """A half-round bead standing out of the wall by depth."""
        r0, z0 = self.r, self.z
        return self.curve(lambda t: (r0 + depth * sin(t * pi), z0 + dz * t), n).brk()

    def cornice(self, dr, dz):
        """A full cornice: cove, fillet, corona, cyma. Ends dr beyond and dz above where it starts."""
        h = dz
        self.brk().cove(dr * 0.35, h * 0.3)
        self.out(dr * 0.08).brk().up(h * 0.06).brk()
        self.ogee(dr * 0.32, h * 0.26).brk()
        self.up(h * 0.2).brk()
        self.ogee(dr * 0.25, h * 0.18).brk()
        return self


def _strips(prof):
    items = prof.items if isinstance(prof, P) else prof
    strips, mat, cur, last = [], "EC_Trim", [], None
    for item in items:
        if isinstance(item, str):
            if len(cur) > 1:
                strips.append((mat, cur))
            mat = item
            cur = [last] if last else []
        elif item is BRK:
            if len(cur) > 1:
                strips.append((mat, cur))
            cur = [last] if last else []
        else:
            cur.append(item)
            last = item
    if len(cur) > 1:
        strips.append((mat, cur))
    return strips


def lathe(mb, prof, n, cx=0.0, cy=0.0, cz=0.0, flat=False, th0=0.0, apothem=False, rf=None, tile=None):
    """Turns a profile. flat: faceted. apothem: r is the distance to the flat of an n-gon, and the sides face th0 + k/n.
    rf(theta, z) -> a factor on r (flutes). tile: (around, metres) gives UVs for the scale tiles."""
    th = [th0 + pi / n * (1 if apothem else 0) + tau * j / n for j in range(n)]
    sc = [(cos(t), sin(t)) for t in th]
    k = 1.0 / cos(pi / n) if apothem else 1.0
    for mat, pts in _strips(prof):
        rings = []
        for r, z in pts:
            rr = r * k
            if rr < 1e-5:
                i = mb.v(cx, cy, cz + z)
                rings.append([i] * n)
            elif rf:
                rings.append([mb.v(cx + rr * rf(th[j], z) * sc[j][0], cy + rr * rf(th[j], z) * sc[j][1], cz + z) for j in range(n)])
            else:
                rings.append([mb.v(cx + rr * sc[j][0], cy + rr * sc[j][1], cz + z) for j in range(n)])
        arc = [0.0]
        for a, b in zip(pts, pts[1:]):
            arc.append(arc[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        for i in range(len(pts) - 1):
            for j in range(n):
                j1 = (j + 1) % n
                uv = None
                if tile and mat in ("EC_DomeTile", "EC_Mosaic"):
                    u0, u1 = j / n * tile[0], (j + 1) / n * tile[0]
                    v0, v1 = arc[i] / tile[1], arc[i + 1] / tile[1]
                    uv = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
                mb.face([rings[i][j], rings[i][j1], rings[i + 1][j1], rings[i + 1][j]], mat, smooth=not flat, uv=uv)


def plan_sweep(mb, plan, prof, cz=0.0):
    """A profile swept round a closed plan (x, y, counter-clockwise from above), r = distance out of the plan's edge.
    Each edge is its own strip, so the corners are crisp and mitred."""
    n = len(plan)
    mitre = []
    for i in range(n):
        ax, ay = plan[i - 1]
        bx, by = plan[i]
        cx_, cy_ = plan[(i + 1) % n]
        e1 = (bx - ax, by - ay)
        e2 = (cx_ - bx, cy_ - by)
        l1, l2 = math.hypot(*e1), math.hypot(*e2)
        n1 = (e1[1] / l1, -e1[0] / l1)
        n2 = (e2[1] / l2, -e2[0] / l2)
        mx, my = n1[0] + n2[0], n1[1] + n2[1]
        d = mx * n1[0] + my * n1[1]
        mitre.append((mx / d, my / d))
    for mat, pts in _strips(prof):
        for i in range(n):
            i1 = (i + 1) % n
            rows = []
            for r, z in pts:
                rows.append((mb.v(plan[i][0] + mitre[i][0] * r, plan[i][1] + mitre[i][1] * r, cz + z),
                             mb.v(plan[i1][0] + mitre[i1][0] * r, plan[i1][1] + mitre[i1][1] * r, cz + z)))
            for a, b in zip(rows, rows[1:]):
                mb.face([a[0], a[1], b[1], b[0]], mat, smooth=True)


def rect_plan(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def cap(mb, plan, z, mat="EC_Deep"):
    """A flat lid over a plan."""
    mb.face([mb.v(x, y, z) for x, y in plan], mat)


# ---------------------------------------------------------------- Domes and finials

def egg(r, h, z0=0.0, sharp=1.6, belly=0.75):
    """A pointed dome: r at z0 narrowing to a point at z0 + h."""
    return lambda t: (r * max(0.0, 1 - t ** sharp) ** belly, z0 + h * t)


def onion(r, h, z0=0.0, neck=0.8):
    """Swells out past r low down, then draws in to a slender point."""
    def fn(t):
        s = sin(pi * t ** 0.62) ** (1 + 0.9 * t)
        return (r * (neck * (1 - t) + s * (1.0 + 0.0 * t)) if t < 1 else 0.0, z0 + h * t)
    return fn


def ribs(mb, fn, count, cx, cy, cz, n_up, width, height, mat="EC_Gold", th0=0.0, t0=0.0, t1=0.985):
    """Raised ribs up a dome's curve: three-sided strips that narrow towards the top."""
    for k in range(count):
        th = th0 + tau * k / count
        rows = []
        for i in range(n_up + 1):
            t = t0 + (t1 - t0) * i / n_up
            r, z = fn(t)
            w = width * (0.35 + 0.65 * min(1.0, r / max(fn(t0)[0], 1e-3)))
            d = w / 2 / max(r, 0.05)
            d = min(d, pi / count * 0.6)
            rows.append((mb.v(cx + r * cos(th - d), cy + r * sin(th - d), cz + z),
                         mb.v(cx + (r + height) * cos(th), cy + (r + height) * sin(th), cz + z),
                         mb.v(cx + r * cos(th + d), cy + r * sin(th + d), cz + z)))
        for a, b in zip(rows, rows[1:]):
            mb.face([a[0], a[1], b[1], b[0]], mat)
            mb.face([a[1], a[2], b[2], b[1]], mat)


def finial(mb, cx, cy, z, s=1.0, n=10, gem=True):
    """Gold: collar, urn, collar; then a long emerald crystal, six-sided and faceted, or a gold spike when gem is off."""
    p = P("EC_Gold").to(0.34 * s, 0).ovolo(0.1 * s, 0.1 * s, 3).up(0.06 * s, -0.1 * s).brk()
    p.to(0.16 * s, 0.22 * s).torus(0.26 * s, 0.56 * s, 6).to(0.1 * s, 0.96 * s).brk().torus(0.09 * s, 0.1 * s, 3)
    if gem:
        p.to(0.17 * s, 1.14 * s).to(0.24 * s, 1.16 * s).to(0.13 * s, 1.22 * s)
        lathe(mb, p, n, cx, cy, z)
        lathe(mb, P("EC_Emerald").to(0.08 * s, 1.16 * s).to(0.27 * s, 1.56 * s).brk().to(0.27 * s, 2.3 * s).brk().to(0.0, 3.3 * s), 6, cx, cy, z, flat=True)
        return z + 3.3 * s
    p.to(0.0, 2.3 * s)
    lathe(mb, p, n, cx, cy, z)
    return z + 2.3 * s


def wcolumn(mb, u, w, v0, v1, r, q, shaft="EC_Ivory"):
    """A free-standing round column in wall space: a moulded base, a slim shaft, a gold capital."""
    mb.push(lambda x, y, z: (x, z, -y))
    h = v1 - v0
    p = P("EC_Trim").to(r * 1.6, 0).up(r * 0.5).brk().ogee(-r * 0.6, r * 0.5, 3).m(shaft).to(r, r * 1.2).to(r * 0.84, h - r * 2.0).brk()
    p.m("EC_Gold").torus(r * 0.16, r * 0.24, 3).to(r * 0.9, h - r * 1.7).ogee(r * 0.7, r * 1.2, 4).up(r * 0.3).brk().to(0.0, h)
    lathe(mb, p, 16 if q >= 2 else 8, u, -w, v0)
    mb.pop()


# ---------------------------------------------------------------- Wall space: boxes, outlines, openings

def wbox(mb, u0, u1, v0, v1, w0, w1, mat, bottom=True, chamfer=0.0):
    """A block on the wall, its five visible faces; chamfer takes the front's edges off."""
    c = min(chamfer, (u1 - u0) * 0.3, (v1 - v0) * 0.3, (w1 - w0) * 0.5)
    if c <= 0:
        a, b, d, e = (mb.v(u0, v0, w1), mb.v(u1, v0, w1), mb.v(u1, v1, w1), mb.v(u0, v1, w1))
        mb.face([a, b, d, e], mat)
        mb.face([mb.v(u0, v1, w1), mb.v(u1, v1, w1), mb.v(u1, v1, w0), mb.v(u0, v1, w0)], mat)
        if bottom:
            mb.face([mb.v(u0, v0, w0), mb.v(u1, v0, w0), mb.v(u1, v0, w1), mb.v(u0, v0, w1)], mat)
        mb.face([mb.v(u1, v0, w1), mb.v(u1, v0, w0), mb.v(u1, v1, w0), mb.v(u1, v1, w1)], mat)
        mb.face([mb.v(u0, v0, w0), mb.v(u0, v0, w1), mb.v(u0, v1, w1), mb.v(u0, v1, w0)], mat)
        return
    wf = w1 - c
    mb.face([mb.v(u0 + c, v0 + c, w1), mb.v(u1 - c, v0 + c, w1), mb.v(u1 - c, v1 - c, w1), mb.v(u0 + c, v1 - c, w1)], mat)
    mb.face([mb.v(u0 + c, v1 - c, w1), mb.v(u1 - c, v1 - c, w1), mb.v(u1, v1, wf), mb.v(u0, v1, wf)], mat)
    mb.face([mb.v(u0, v0, wf), mb.v(u1, v0, wf), mb.v(u1 - c, v0 + c, w1), mb.v(u0 + c, v0 + c, w1)], mat)
    mb.face([mb.v(u1 - c, v0 + c, w1), mb.v(u1, v0, wf), mb.v(u1, v1, wf), mb.v(u1 - c, v1 - c, w1)], mat)
    mb.face([mb.v(u0, v0, wf), mb.v(u0 + c, v0 + c, w1), mb.v(u0 + c, v1 - c, w1), mb.v(u0, v1, wf)], mat)
    mb.face([mb.v(u0, v1, wf), mb.v(u1, v1, wf), mb.v(u1, v1, w0), mb.v(u0, v1, w0)], mat)
    if bottom:
        mb.face([mb.v(u0, v0, w0), mb.v(u1, v0, w0), mb.v(u1, v0, wf), mb.v(u0, v0, wf)], mat)
    mb.face([mb.v(u1, v0, wf), mb.v(u1, v0, w0), mb.v(u1, v1, w0), mb.v(u1, v1, wf)], mat)
    mb.face([mb.v(u0, v0, w0), mb.v(u0, v0, wf), mb.v(u0, v1, wf), mb.v(u0, v1, w0)], mat)


def arch(width, sill, spring, top, kind="lancet", n=10, cu=0.0):
    """A closed, counter-clockwise opening: bottom left, bottom right, up the right side, over the arch, down the left."""
    w = width / 2
    pts = [(cu - w, sill), (cu + w, sill), (cu + w, spring)]
    h = top - spring
    if kind == "lancet":
        c = (h * h - w * w) / (2 * w)      # the right side's arc is centred at (cu - c, spring)
        rad = w + c
        a0 = 0.0
        a1 = atan2(h, c)
        for i in range(1, n + 1):
            a = a0 + (a1 - a0) * i / n
            pts.append((cu - c + rad * cos(a), spring + rad * sin(a)))
        for i in range(n - 1, 0, -1):
            a = a0 + (a1 - a0) * i / n
            pts.append((cu + c - rad * cos(a), spring + rad * sin(a)))
    elif kind == "keel":
        # Art Nouveau's arch: a soft parabola, shoulders falling away from a rounded crown, no point.
        for i in range(1, n + 1):
            x = 1.0 - i / n
            pts.append((cu + w * x, spring + h * (1.0 - x ** 2.6)))
        for i in range(n - 1, 0, -1):
            x = 1.0 - i / n
            pts.append((cu - w * x, spring + h * (1.0 - x ** 2.6)))
    else:   # round
        for i in range(1, 2 * n):
            a = pi * i / (2 * n)
            pts.append((cu + w * cos(a), spring + h * sin(a)))
    pts.append((cu - w, spring))
    return pts


def _normals(pts, closed=True):
    out = []
    m = len(pts)
    for i in range(m):
        a = pts[i - 1] if closed or i > 0 else pts[i]
        b = pts[(i + 1) % m] if closed or i < m - 1 else pts[i]
        ex, ey = b[0] - a[0], b[1] - a[1]
        l = math.hypot(ex, ey) or 1.0
        out.append((ey / l, -ex / l))
    return out


def sweep(mb, pts, prof, mat, closed=True, smooth=True, scale=None):
    """Sweeps (offset, w) along an outline in wall space. Offset goes out of a counter-clockwise outline; walk the profile
    from the inside out. For a corner, the outline should already carry its points close together."""
    normals = _normals(pts, closed)
    rows = []
    m = len(pts)
    for i in range(m):
        s = scale(i / max(m - 1, 1)) if scale else 1.0
        rows.append([mb.v(pts[i][0] + normals[i][0] * off * s, pts[i][1] + normals[i][1] * off * s, w) for off, w in prof])
    last = m if closed else m - 1
    for i in range(last):
        a, b = rows[i], rows[(i + 1) % m]
        for k in range(len(prof) - 1):
            mb.face([a[k], a[k + 1], b[k + 1], b[k]], mat, smooth=smooth)


def wall_with_hole(mb, u0, u1, v0, v1, hole, mat):
    """A flat panel with a hole in it: bridged from the hole to the rectangle by angle round the hole's centre."""
    cu = sum(p[0] for p in hole) / len(hole)
    cv = sum(p[1] for p in hole) / len(hole)

    def ang(p):
        return atan2(p[1] - cv, p[0] - cu) % tau

    def perimeter(p):
        dx, dy = p[0] - cu, p[1] - cv
        t = min((u1 - cu) / dx if dx > 1e-9 else (u0 - cu) / dx if dx < -1e-9 else 1e9,
                (v1 - cv) / dy if dy > 1e-9 else (v0 - cv) / dy if dy < -1e-9 else 1e9)
        return (cu + dx * t, cv + dy * t)

    inner = sorted(hole, key=ang)
    outer = sorted([perimeter(p) for p in inner] + [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], key=ang)
    ii = [mb.v(p[0], p[1], 0.0) for p in inner]
    oi = [mb.v(p[0], p[1], 0.0) for p in outer]
    a, b, na, nb = 0, 0, len(inner), len(outer)
    while a < na or b < nb:
        ta = ang(inner[(a + 1) % na]) + (tau if a + 1 >= na else 0)
        tb = ang(outer[(b + 1) % nb]) + (tau if b + 1 >= nb else 0)
        if b >= nb or (a < na and ta <= tb):
            mb.face([ii[a % na], oi[b % nb], ii[(a + 1) % na]], mat)
            a += 1
        else:
            mb.face([ii[a % na], oi[b % nb], oi[(b + 1) % nb]], mat)
            b += 1


def opening(mb, u0, u1, v0, v1, hole, depth, wall_mat="EC_Marble", reveal="EC_Deep", glass="EC_Glass", frame=None, frame_mat="EC_Trim"):
    """A panel of wall with a real opening: the hole, its reveal, the glass behind, a moulded frame round it."""
    wall_with_hole(mb, u0, u1, v0, v1, hole, wall_mat)
    n = len(hole)
    rim = [mb.v(p[0], p[1], 0.0) for p in hole]
    back = [mb.v(p[0], p[1], -depth) for p in hole]
    for i in range(n):
        j = (i + 1) % n
        mb.face([rim[i], rim[j], back[j], back[i]], reveal)
    if glass:
        mb.face([mb.v(p[0], p[1], -depth) for p in hole], glass)
    if frame:
        sweep(mb, hole, frame, frame_mat)


def frame_profile(width, proud, q=1):
    """A moulded frame: rises out of the reveal, a bead, a flat band, a step back to the wall."""
    if q >= 2:
        return [(0.0, 0.0), (0.0, proud * 0.6), (width * 0.12, proud), (width * 0.4, proud), (width * 0.5, proud * 0.7),
                (width * 0.72, proud * 0.7), (width * 0.82, proud * 0.42), (width, proud * 0.3), (width, 0.0)]
    return [(0.0, 0.0), (0.0, proud), (width * 0.6, proud), (width, proud * 0.4), (width, 0.0)]


def tracery(mb, hole_w, sill, spring, top, kind, depth, q, mat="EC_Gold", bars=2, cu=0.0):
    """The window's bars, just in front of the glass: thin mullions up to the spring, transoms, and in the head a pair of arcs
    springing from the mullion (Y tracery) with a small gem above them, instead of a ring on a stick."""
    t = max(0.022, min(0.05, hole_w * 0.022))
    z = -depth + 0.03
    w = hole_w / 2
    for i in range(1, bars):
        u = cu - w + hole_w * i / bars
        wbox(mb, u - t, u + t, sill, spring - t * 0.7, z - 0.02, z + 0.04, mat)
    tall = spring - sill
    rows = max(1, int(tall / max(hole_w * 1.4, 0.7)))
    for i in range(1, rows):
        v = sill + tall * i / rows
        wbox(mb, cu - w, cu + w, v - t * 0.6, v + t * 0.6, z - 0.02, z + 0.03, mat)
    # A sill rail and a rail at the spring.
    wbox(mb, cu - w, cu + w, spring - t * 0.7, spring + t * 0.7, z - 0.02, z + 0.04, mat)
    head = top - spring
    if bars >= 2 and head > hole_w * 0.3:
        for side in (-1, 1):
            pts = [(cu + side * w * 0.92 * sin(s * pi / 2) ** 1.3, spring + head * 0.62 * (1 - cos(s * pi / 2)) ** 0.8) for s in [i / 8 for i in range(9)]]
            pts.sort(key=lambda p: p[0])
            sweep(mb, pts, [(-t, z), (-t * 0.7, z + 0.04), (t * 0.7, z + 0.04), (t, z)], mat, closed=False, smooth=False)
        if q >= 2:
            gem(mb, cu, spring + head * 0.62, hole_w * 0.07, hole_w * 0.12, w0=z, proud=0.03, rim=0.0)


def gem(mb, u, v, rw, rh, w0=0.0, proud=0.1, rim=0.05, rim_mat="EC_Gold"):
    """A lozenge emerald on the wall in a gold rim: table, crown facets, a stepped rim."""
    ring = [(u, v - rh), (u + rw, v), (u, v + rh), (u - rw, v)]
    ring = _dense(ring, 2)
    crown = 0.55
    a = [mb.v(p[0], p[1], w0 + proud * 0.35) for p in ring]
    b = [mb.v(u + (p[0] - u) * crown, v + (p[1] - v) * crown, w0 + proud) for p in ring]
    n = len(ring)
    for i in range(n):
        j = (i + 1) % n
        mb.face([a[i], a[j], b[j], b[i]], "EC_Emerald")
    mb.face(list(b), "EC_Emerald")
    if rim > 0:
        sweep(mb, ring, [(0.0, w0 + proud * 0.35), (0.0, w0 + proud * 0.5), (rim, w0 + proud * 0.5), (rim * 1.5, w0)], rim_mat, smooth=False)


def _dense(pts, k):
    out = []
    n = len(pts)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        for s in range(k):
            t = s / k
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def ribbon(mb, pts, width, proud, mat="EC_Gold", w0=0.0, taper=True):
    """A raised, tapering line along an open path: the city's gold scrollwork."""
    s = (lambda t: max(0.15, sin(pi * min(1.0, t * 0.92 + 0.08)) ** 0.5)) if taper else None
    half = width / 2
    sweep(mb, pts, [(-half, w0), (-half * 0.6, w0 + proud), (half * 0.6, w0 + proud), (half, w0)], mat, closed=False, scale=s)


def spiral(cu, cv, r0, r1, a0, turns, n=18):
    out = []
    for i in range(n + 1):
        t = i / n
        r = r0 + (r1 - r0) * t
        a = a0 + turns * tau * t
        out.append((cu + r * cos(a), cv + r * sin(a)))
    return out


def scroll_pair(mb, cu, v0, width, height, wp, mat="EC_Gold", q=2):
    """A whiplash scroll and its mirror, rising from (cu, v0): one long line that curls in at the end."""
    for side in (-1, 1):
        pts = []
        n = 12
        for i in range(n + 1):
            t = i / n
            pts.append((cu + side * width * 0.55 * sin(t * pi * 0.75), v0 + height * 0.8 * t))
        end = pts[-1]
        for p in spiral(end[0] - side * width * 0.09, end[1] - height * 0.01, width * 0.1, width * 0.02, 0.0 if side > 0 else pi, side * 1.1, 8)[1:]:
            pts.append(p)
        ribbon(mb, pts, wp * 2.2, wp, mat)
        if q >= 2:
            # A leaf off the main line.
            l0 = pts[5]
            leaf = [(l0[0] + side * width * 0.28 * sin(t * pi * 0.6), l0[1] - height * 0.16 * t + height * 0.05 * sin(t * pi)) for t in [i / 6 for i in range(7)]]
            ribbon(mb, leaf, wp * 1.8, wp * 0.8, mat)


def between(mb, x0, x1, bottom, top, mat):
    """Wall between two edges that are functions of u (lists of (u, v), rising in u): the way to wall round an arch that
    stands on the floor. A jump is written as two points a hair apart."""
    def at(line, u):
        if u <= line[0][0]:
            return line[0][1]
        for (a, va), (b, vb) in zip(line, line[1:]):
            if u <= b:
                return va + (vb - va) * (u - a) / max(b - a, 1e-9)
        return line[-1][1]

    xs = sorted({round(u, 5) for u, _ in bottom + top if x0 <= u <= x1} | {x0, x1})
    for a, b in zip(xs, xs[1:]):
        if b - a < 1e-4:
            continue
        mb.face([mb.v(a, at(bottom, a), 0.0), mb.v(b, at(bottom, b), 0.0), mb.v(b, at(top, b), 0.0), mb.v(a, at(top, a), 0.0)], mat)


def arch_top(outline, floor=None, x0=None, x1=None):
    """An arch outline's upper edge as a function of u, left to right; with floor, it carries on along the floor outside
    the opening, so it can be the bottom edge of the wall round it."""
    upper = list(reversed(outline[2:]))
    if floor is None:
        return upper
    e = 1e-3
    return [(x0, floor), (upper[0][0] - e, floor)] + upper + [(upper[-1][0] + e, floor), (x1, floor)]


def frieze(mb, u0, u1, v0, v1, q, wall_mat="EC_Jade", w0=0.0):
    """A band of repeating ornament in the manner of a terracotta frieze: a sunk field, gems, and a pair of gold scrolls in each
    repeat, ruled top and bottom. Rich against the plain stone either side, which is what makes it read as rich."""
    h = v1 - v0
    # Its top and foot stop inside the gold rules: level with them they fought, all round the city.
    wbox(mb, u0, u1, v0 + 0.01, v1 - 0.01, w0, w0 + 0.03, wall_mat)
    for v, m in ((v0, "EC_Gold"), (v1 - 0.035, "EC_Gold")):
        wbox(mb, u0 + 0.004, u1 - 0.004, v, v + 0.035, w0 + 0.002, w0 + 0.06, m)
    pitch = max(h * 1.5, 0.5)
    count = max(1, round((u1 - u0) / pitch))
    pitch = (u1 - u0) / count
    cv = (v0 + v1) / 2
    for i in range(count):
        cu = u0 + pitch * (i + 0.5)
        gem(mb, cu, cv, h * 0.2, h * 0.3, w0=w0 + 0.03, proud=0.05, rim=h * 0.04)
        if q >= 2:
            for side in (-1, 1):
                pts = [(cu + side * (h * 0.26 + pitch * 0.2 * t), cv - h * 0.22 * sin(t * pi * 1.1)) for t in [j / 7 for j in range(8)]]
                pts += spiral(pts[-1][0] - side * h * 0.03, pts[-1][1] + h * 0.07, h * 0.07, h * 0.015, -pi / 2, side * 1.2, 6)[1:]
                ribbon(mb, pts, h * 0.07, 0.025, w0=w0 + 0.03)


def ccw(pts):
    """The same outline, counter-clockwise."""
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1]))
    return pts if area > 0 else list(reversed(pts))
