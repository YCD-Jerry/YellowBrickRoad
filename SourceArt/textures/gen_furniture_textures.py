"""Generate the seamless furniture textures for the prologue farmhouse, in code.

    python gen_furniture_textures.py <out_dir>

Hand-painted storybook look (STYLE B), matching the approved prop sheets ART-030 to ART-039:
    T_WoodGrain    sun-bleached tan wood, grain along u (furniture UVs put u along each part's length)
    T_PaintedWood  faded blue-gray paint worn through to the wood (cupboard, washstand)
    T_Quilt        Dorothy's patchwork quilt: muted calico squares and stitching
    T_QuiltGray    Henry and Em's worn gray quilt with diamond quilting
    T_Rust         rusty cast iron (stove, hinges, bucket bands)
All noise is filtered in the frequency domain, so every texture wraps on all four sides.
"""
import os
import sys

import numpy as np
from PIL import Image

N = 512
RNG = np.random.default_rng(1900)       # the year of the book


def noise(size=N, fx=8.0, fy=8.0, power=1.6):
    """Seamless fractal noise in 0..1: white noise shaped by 1/f^power in frequency space. `fx`/`fy`
    are roughly how many features fit across x / y: a low fx and a high fy give streaks along x
    (wood grain). A lower power spreads detail evenly instead of a few big blobs."""
    white = RNG.standard_normal((size, size))
    ky = np.fft.fftfreq(size)[:, None] * size / fy
    kx = np.fft.fftfreq(size)[None, :] * size / fx
    k = np.sqrt(kx * kx + ky * ky)
    k[0, 0] = 1.0
    field = np.real(np.fft.ifft2(np.fft.fft2(white) / k ** power))
    field -= field.min()
    return field / field.max()


def lerp(a, b, t):
    return a + (b - a) * t[..., None]


def rgb(*c):
    return np.array(c, dtype=np.float64)


def save(arr, out_dir, name):
    img = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB")
    img.save(os.path.join(out_dir, name + ".png"))
    print("wrote", name)


def wood_grain():
    # Growth rings seen on a plank: a slowly wandering field, banded into many thin lines along x.
    warp = noise(fx=1.2, fy=4, power=1.8)
    bands = np.sin((np.mgrid[0:N, 0:N][0] / N * 2 * np.pi * 13) + warp * 10.0)
    lines = np.clip(1 - np.abs(bands) * 3.2, 0, 1) ** 1.5         # dark latewood lines
    streaks = noise(fx=0.5, fy=80, power=0.8)                     # fine fibres
    patches = noise(fx=3, fy=3, power=2.0)                        # weathering wash
    base = lerp(rgb(0.72, 0.55, 0.37), rgb(0.60, 0.44, 0.28), streaks)
    base = lerp(base, rgb(0.42, 0.29, 0.18), lines * 0.75)
    bleached = lerp(base, rgb(0.68, 0.64, 0.57), np.clip(patches * 1.4 - 0.4, 0, 1) * 0.55)
    pores = (noise(fx=0.6, fy=120, power=0.5) > 0.74) * 0.1
    return bleached * (1 - pores[..., None])


def painted_wood(wood):
    paint = rgb(0.50, 0.58, 0.60)
    strokes = noise(fx=0.6, fy=40, power=0.9)            # brush strokes along the grain
    coat = lerp(paint * 0.9, paint * 1.07, strokes)
    # The grain shows through thin paint.
    gray = wood.mean(axis=2)
    coat *= (0.88 + 0.24 * (gray - gray.mean()) / (gray.std() * 4 + 1e-6) + 0.12)[..., None]
    wear = noise(fx=12, fy=8, power=1.25)
    chips = noise(fx=40, fy=24, power=0.9)
    m = wear * 0.55 + chips * 0.45
    worn = np.clip((m - 0.6) * 9, 0, 1)                 # scattered chips, paint gone, wood showing
    edge = np.clip((m - 0.55) * 9, 0, 1) - worn
    out = lerp(coat, wood, worn)
    return out * (1 - 0.2 * edge[..., None])             # a dark rim where paint lifts


def quilt():
    palette = [rgb(0.74, 0.45, 0.42), rgb(0.80, 0.68, 0.42), rgb(0.55, 0.62, 0.48), rgb(0.52, 0.60, 0.70),
               rgb(0.86, 0.80, 0.68), rgb(0.64, 0.42, 0.50), rgb(0.70, 0.56, 0.38), rgb(0.47, 0.52, 0.62)]
    cells = 8
    s = N // cells
    out = np.zeros((N, N, 3))
    yy, xx = np.mgrid[0:s, 0:s]
    for cy in range(cells):
        for cx in range(cells):
            color = palette[RNG.integers(len(palette))]
            kind = RNG.integers(4)
            if kind == 0:                                  # small gingham check
                check = ((xx // 8 + yy // 8) % 2) * 0.12
            elif kind == 1:                                # calico dots
                check = (((xx % 12) - 6) ** 2 + ((yy % 12) - 6) ** 2 < 5) * 0.18
            elif kind == 2:                                # stripes
                check = ((xx // 6) % 2) * 0.1
            else:
                check = np.zeros((s, s))
            block = color[None, None, :] * (1 - check[..., None])
            out[cy * s:(cy + 1) * s, cx * s:(cx + 1) * s] = block
    fabric = noise(fx=40, fy=40, power=0.4)
    out *= (0.9 + 0.1 * fabric)[..., None]
    fade = noise(fx=2, fy=2, power=2.0)
    out = lerp(out, rgb(0.78, 0.74, 0.66), fade * 0.35)   # washed and faded
    # Seams between the patches, with a running stitch.
    line = np.zeros((N, N))
    idx = np.arange(N)
    seam = (idx % s < 2) | (idx % s > s - 3)
    line[seam, :] = 1
    line[:, seam] = 1
    stitch = ((idx // 5) % 2 == 0)
    line[(idx % s == 5)[:, None] & stitch[None, :]] = 0.6
    line[(stitch[:, None]) & (idx % s == 5)[None, :]] = 0.6
    return out * (1 - 0.35 * line[..., None])


def quilt_gray():
    base = rgb(0.50, 0.51, 0.53)
    fabric = noise(fx=48, fy=48, power=0.4)
    worn = noise(fx=3, fy=3, power=2.0)
    out = lerp(base * 0.93, base * 1.07, fabric)
    out = lerp(out, rgb(0.62, 0.61, 0.58), np.clip(worn * 1.5 - 0.6, 0, 1) * 0.5)
    yy, xx = np.mgrid[0:N, 0:N]
    period = N // 8                                        # diamonds wrap: period divides N
    d1 = np.abs(((xx + yy) % period) - period / 2)
    d2 = np.abs(((xx - yy) % period) - period / 2)
    puff = (np.minimum(d1, d2) / (period / 2)) ** 0.6        # quilted puffs between stitch lines
    out *= (0.82 + 0.18 * puff)[..., None]
    return out


def rust():
    iron = rgb(0.24, 0.22, 0.22)
    variation = noise(fx=10, fy=10, power=1.2)
    out = lerp(iron * 0.85, iron * 1.15, variation)
    patches = noise(fx=4, fy=4, power=1.7)
    detail = noise(fx=24, fy=24, power=1.0)
    amount = np.clip((patches * 0.7 + detail * 0.3 - 0.45) * 4, 0, 1)
    rusty = lerp(rgb(0.40, 0.22, 0.12), rgb(0.55, 0.32, 0.16), detail)
    out = lerp(out, rusty, amount)
    speck = (noise(fx=70, fy=70, power=0.3) > 0.8) * 0.15
    return out * (1 - speck[..., None])


def main():
    out_dir = sys.argv[1]
    os.makedirs(out_dir, exist_ok=True)
    wood = wood_grain()
    save(wood, out_dir, "T_WoodGrain")
    save(painted_wood(wood), out_dir, "T_PaintedWood")
    save(quilt(), out_dir, "T_Quilt")
    save(quilt_gray(), out_dir, "T_QuiltGray")
    save(rust(), out_dir, "T_Rust")


if __name__ == "__main__":
    main()
