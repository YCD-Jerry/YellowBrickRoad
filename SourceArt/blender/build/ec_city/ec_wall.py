"""The city wall: one piece of it, drawn to be repeated round the whole city (ART-152's bays, ART-150's great gems and pale trim).
Kit y = 0 is the wall's middle; its outer face looks south (-y). Pieces meet end to end, so the end piers are halves of a pier."""
from ec_kit import MB, wall, wbox, arch, opening, frame_profile, gem, finial, sweep

LENGTH = 18.6
HEIGHT = 7.0
THICK = 4.2
PARAPET = 1.15
BAYS = 4


def _face(mb, q, rich):
    """One long face, in wall space from its foot. rich: the outer face, with gems; the inner one has plain round niches."""
    half = LENGTH / 2
    bay = LENGTH / BAYS
    field_top = HEIGHT - 1.55
    pier = 0.42

    def clamp(u):
        return max(-half, min(half, u))

    # The plinth, with a block under every pier.
    wbox(mb, -half, half, 0.0, 0.95, 0.0, 0.2, "EC_Ivory", chamfer=0.05 if q >= 1 else 0.0)
    for i in range(BAYS + 1):
        u = -half + bay * i
        wbox(mb, clamp(u - pier - 0.13), clamp(u + pier + 0.13), 0.0, 1.2, 0.0, 0.46, "EC_Ivory", chamfer=0.05 if q >= 1 else 0.0)
    for i in range(BAYS):
        u0, u1 = -half + bay * i, -half + bay * (i + 1)
        cu = (u0 + u1) / 2
        width, sill, spring, top = 2.2, 1.35, 3.25, 4.75
        if rich:
            hole = arch(width, sill, spring, top, "lancet", 10 if q >= 1 else 4, cu=cu)
        else:
            hole = arch(width, sill, spring, spring + width / 2, "round", 10 if q >= 1 else 4, cu=cu)
        opening(mb, u0, u1, 0.95, field_top, hole, 0.42, wall_mat="EC_Marble", reveal="EC_Trim", glass="EC_Verde", frame=frame_profile(0.24, 0.1, q), frame_mat="EC_Ivory")
        if q >= 1:
            # A thin gold line just inside the frame.
            sweep(mb, hole, [(-0.025, -0.02), (-0.025, 0.012), (0.0, 0.012), (0.0, -0.02)], "EC_Gold", smooth=False)
        if rich:
            gem(mb, cu, (sill + top) / 2 - 0.05, 0.46, 1.2, w0=-0.42, proud=0.14, rim=0.07 if q >= 1 else 0.0)
            if q >= 1:
                gem(mb, cu, top + 0.36, 0.14, 0.22, w0=0.0, proud=0.07, rim=0.035)
    for i in range(BAYS + 1):
        u = -half + bay * i
        wbox(mb, clamp(u - pier), clamp(u + pier), 1.2, field_top, 0.0, 0.3, "EC_Ivory", chamfer=0.04 if q >= 1 else 0.0)
        if q >= 1:
            wbox(mb, clamp(u - pier + 0.12), clamp(u + pier - 0.12), 1.55, field_top - 0.35, 0.3, 0.325, "EC_Verde", bottom=True)
    # The frieze under the cornice: the richest thing on the wall, on the plainest ground.
    wbox(mb, -half, half, field_top, field_top + 0.05, 0.0, 0.36, "EC_Gold")
    v0, v1 = field_top + 0.05, field_top + 0.78
    wbox(mb, -half, half, v0, v1, 0.0, 0.03, "EC_Verde" if rich else "EC_Marble")
    if rich:
        wbox(mb, -half, half, v1 - 0.04, v1, 0.002, 0.07, "EC_Gold")
        mid = (v0 + v1) / 2
        count = BAYS * 4
        pitch = LENGTH / count
        for i in range(count):
            u = -half + pitch * (i + 0.5)
            gem(mb, u, mid, 0.24, 0.27, w0=0.03, proud=0.1, rim=0.035 if q >= 1 else 0.0)
            if q >= 2:
                gem(mb, u + pitch / 2, mid, 0.07, 0.12, w0=0.03, proud=0.05, rim=0.018)
    wbox(mb, -half, half, field_top + 0.78, field_top + 0.92, 0.0, 0.26, "EC_Ivory")
    wbox(mb, -half, half, field_top + 0.92, HEIGHT, 0.0, 0.5, "EC_Ivory", chamfer=0.06 if q >= 1 else 0.0)


def _parapet(mb, q, rich):
    """Along the top of one face, its outer side flush with the cornice: posts over the piers, a low arcade between, a crystal on each."""
    half = LENGTH / 2
    bay = LENGTH / BAYS
    low, high = 0.0, PARAPET
    thick = 0.42

    def clamp(u):
        return max(-half, min(half, u))

    for i in range(BAYS):
        u0, u1 = -half + bay * i, -half + bay * (i + 1)
        if rich and q >= 1:
            count = 3
            pitch = (u1 - u0) / count
            for k in range(count):
                a, b = u0 + pitch * k, u0 + pitch * (k + 1)
                hole = arch(0.56, low + 0.2, low + 0.56, low + 0.86, "lancet", 6, cu=(a + b) / 2)
                opening(mb, a, b, low, high - 0.13, hole, 0.1, wall_mat="EC_Ivory", reveal="EC_Trim", glass="EC_Verde")
        else:
            wbox(mb, u0, u1, low, high - 0.13, -0.05, 0.0, "EC_Ivory")
        wbox(mb, u0, u1, high - 0.13, high, -thick, 0.06, "EC_Trim")
    for i in range(BAYS + 1):
        u = -half + bay * i
        wbox(mb, clamp(u - 0.42), clamp(u + 0.42), low, high + 0.2, -thick - 0.02, 0.08, "EC_Ivory", chamfer=0.03 if q >= 1 else 0.0)
    return thick


def wall_piece(name, q=2):
    mb = MB(name)
    half = LENGTH / 2
    y = THICK / 2
    mb.push(wall(0.0, -y, 0.0, 0.0, -1.0))
    _face(mb, q, True)
    mb.pop()
    mb.push(wall(0.0, y, 0.0, 0.0, 1.0))
    _face(mb, q, False)
    mb.pop()
    # The wall walk: a slab flush with both cornices.
    mb.face([mb.v(-half, -y - 0.5, HEIGHT), mb.v(half, -y - 0.5, HEIGHT), mb.v(half, y + 0.5, HEIGHT), mb.v(-half, y + 0.5, HEIGHT)], "EC_Marble")
    # Parapets stand on the cornice's outer edge.
    mb.push(wall(0.0, -y - 0.42, HEIGHT, 0.0, -1.0))
    _parapet(mb, q, True)
    mb.pop()
    mb.push(wall(0.0, y + 0.42, HEIGHT, 0.0, 1.0))
    _parapet(mb, q, False)
    mb.pop()
    # A crystal on every outer post. Each piece owns its left end's post, so that neighbours don't draw one twice.
    bay = LENGTH / BAYS
    for i in range(BAYS):
        finial(mb, -half + bay * i, -y - 0.24, HEIGHT + PARAPET + 0.2, s=0.5, n=12 if q >= 2 else 6)
    return mb
