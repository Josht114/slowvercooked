"""Makes every texture for Slovercooked with numpy. All of them tile.

Run:  blender -b -P BlenderSources/textures.py
Colour goes in the RGB of <name>.png, smoothness in its alpha, and bumps in <name>_n.png.
"""
import os, struct, zlib
import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Textures")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)]) / 255.0


def noise(n, rough=1.0, sx=1.0, sy=1.0, low=1):
    """Tiling cloud noise, 0 to 1. Large sx or sy stretches it along that axis."""
    f = np.fft.fft2(rng.standard_normal((n, n)))
    fy, fx = np.meshgrid(np.fft.fftfreq(n) * n, np.fft.fftfreq(n) * n, indexing="ij")
    d = np.sqrt((fx * sx) ** 2 + (fy * sy) ** 2)
    keep = d >= low
    d[0, 0] = 1
    v = np.real(np.fft.ifft2(f * keep / d ** (rough + 0.5)))
    lo, hi = np.percentile(v, [1, 99])
    return np.clip((v - lo) / (hi - lo), 0, 1)


def mix(a, b, t):
    t = np.asarray(t)[..., None]
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def grid(n):
    y, x = np.meshgrid((np.arange(n) + .5) / n, (np.arange(n) + .5) / n, indexing="ij")
    return x, y


def png(path, a):
    a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    h, w, c = a.shape
    raw = b"".join(b"\0" + a[y].tobytes() for y in range(h))
    chunk = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if c == 4 else 2, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def save(name, colour, gloss=.3, height=None, bump=1.0):
    n = colour.shape[0]
    gloss = np.broadcast_to(np.asarray(gloss, float), (n, n))
    png(os.path.join(OUT, name + ".png"), np.dstack([colour, gloss]))
    if height is not None:
        s = bump * n / 100
        dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * s
        dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * s
        v = np.dstack([-dx, dy, np.ones_like(dx)])
        v /= np.linalg.norm(v, axis=2, keepdims=True)
        png(os.path.join(OUT, name + "_n.png"), v * .5 + .5)


def grain(n, along_x=True):
    a, b = (1, 14) if along_x else (14, 1)
    # stretched noise: long streaks with fine pores
    streak = noise(n, .9, sx=b, sy=a)
    pores = noise(n, .1, sx=b * 2, sy=a)
    return streak, pores


def bricks(n, cols, rows, gap, shift=.5):
    """Cell id, distance to the joint (0 to 1) and local position for a brick layout."""
    x, y = grid(n)
    r = np.floor(y * rows)
    xx = x * cols + (r % 2) * shift
    c = np.floor(xx) % cols
    u, v = xx % 1, (y * rows) % 1
    edge = np.minimum(np.minimum(u, 1 - u) / cols, np.minimum(v, 1 - v) / rows)
    return (r * cols + c).astype(int), smooth(gap * .4, gap, edge), u, v


# ---------- Wood ----------
N = 1024
rows = 8
x, y = grid(N)
r = np.floor(y * rows).astype(int)
offs = rng.random(rows)
xx = (x * 1 + offs[r]) % 1
edge = np.minimum(np.minimum((y * rows) % 1, 1 - (y * rows) % 1) / rows, np.minimum(xx, 1 - xx))
gap = smooth(.0008, .003, edge)
st, po = grain(N)
tone = rng.random(rows)[r]
st = np.take_along_axis(st, ((np.arange(N)[None, :] + (offs[r] * N * 3).astype(int)) % N), 1)
c = mix(rgb("#8f5a33"), rgb("#c08a55"), np.clip(st * .75 + tone * .35 - .05, 0, 1))
c *= (1 - .22 * (po > .8))[..., None] * (.35 + .65 * gap)[..., None]
save("wood_floor", c, .42 * gap + .1 * st, gap * .5 + st * .08 - po * .05, 1.2)

N = 512
st, po = grain(N, along_x=False)
c = mix(rgb("#5b3520"), rgb("#9a6238"), st) * (1 - .18 * (po > .8))[..., None]
save("wood", c, .38 + .1 * st, st * .15 - po * .08, 1)
c = mix(rgb("#b98955"), rgb("#dcb27c"), st) * (1 - .12 * (po > .8))[..., None]
save("wood_light", c, .3 + .1 * st, st * .15 - po * .08, 1)

# ---------- Tiles, walls and stone ----------
N = 1024
ids, e, u, v = bricks(N, 4, 4, .004, 0)
cloud, vein = noise(N, 1.2, low=3), np.abs(noise(N, 1.1, low=2) - .5) * 2
odd = ((ids % 4) + (ids // 4)) % 2
var = rng.random(16)[ids]
c = np.where(odd[..., None] == 0, mix(rgb("#e4d8bf"), rgb("#f4ecd9"), cloud), mix(rgb("#3f7a70"), rgb("#5c998c"), cloud))
c = c * (.94 + .1 * var)[..., None] * (1 - .16 * (1 - smooth(0, .07, vein)))[..., None]
c = mix(rgb("#8e8674"), c, e)
save("floor_tile", c, .2 + .5 * e - .1 * cloud, e, .7)

N = 512
ids, e, u, v = bricks(N, 2, 4, .008)
var = rng.random(8)[ids]
c = mix(rgb("#5f9d91"), rgb("#8dc3b5"), var * .5 + noise(N, 1.2) * .4)
c = mix(rgb("#ded6c6"), c, e)
save("wall_tile", c, .15 + .68 * e, e + noise(N, 1.6) * .25 * e, .8)

pl, fine = noise(N, 1.1), noise(N, .3)
save("plaster", mix(rgb("#e5cfa6"), rgb("#f2e0bd"), pl * .7 + fine * .3), .08, pl * .4 + fine * .2, .5)

ids, e, u, v = bricks(N, 4, 8, .008)
var = rng.random(32)[ids]
rough = noise(N, .8)
c = mix(rgb("#8d3a29"), rgb("#bf5f43"), var * .65 + rough * .35)
c = mix(rgb("#b9ab98"), c, e) * (.86 + .2 * rough)[..., None]
save("brick", c, .08, e * .9 + rough * .35, 1)
save("firebrick", mix(rgb("#8f8171"), mix(rgb("#a65c3c"), rgb("#d08b5e"), var * .6 + rough * .4), e) * (.86 + .2 * rough)[..., None], .08, e * .9 + rough * .35, 1)

ids, e, u, v = bricks(N, 2, 2, .008)
var = rng.random(4)[ids]
sp, cl = noise(N, .15), noise(N, 1.2)
c = mix(rgb("#a89d8b"), rgb("#cabfab"), cl * .5 + var * .3 + sp * .2)
save("paving", mix(rgb("#736a5a"), c, e), .1, e + sp * .2, .8)

sp, cl, bl = noise(N, 0), noise(N, .7), noise(N, .15)
c = mix(rgb("#d8d2c6"), rgb("#efe9dd"), cl)
c = mix(c, rgb("#8d867a"), smooth(.74, .86, sp) * .75)
c = mix(c, rgb("#4c4640"), smooth(.86, .97, bl) * .7)
save("granite", c, .72 - .15 * cl, None)
v1 = np.abs(noise(N, 1.3, low=2) - .5) * 2
save("marble", mix(mix(rgb("#efece6"), rgb("#dcd6cc"), cl), rgb("#9b958c"), (1 - smooth(0, .1, v1)) * .6), .75, None)

# ---------- Outdoors ----------
N = 1024
blades = noise(N, .15, sx=1, sy=3) * .5 + noise(N, .15, sx=3, sy=1) * .5
patch = noise(N, 1.4)
c = mix(rgb("#4b7434"), rgb("#8fb15a"), np.clip(blades * .65 + patch * .4, 0, 1))
save("grass", c, .06, blades, .7)
N = 512
ridge = 1 - np.abs(noise(N, .8, sx=1, sy=5, low=4) - .5) * 2
save("bark", mix(rgb("#4a3424"), rgb("#8a6a4c"), ridge * .7 + noise(N, .4) * .3), .05, ridge, 1.6)
x, y = grid(N)
cx = np.abs(x - .5)
side = np.abs(((y * 7 + cx * 5) % 1) - .5) * 2
veins = np.minimum(smooth(0, .035, cx), .35 + .65 * smooth(0, .25, side))
save("leaf", mix(rgb("#a9c878"), mix(rgb("#3d7434"), rgb("#5f9a48"), noise(N, 1)), veins), .4, veins, .4)
coir = noise(N, .05, sx=1, sy=2)
save("coir", mix(rgb("#6b4526"), rgb("#b58a54"), coir), .02, coir, 1.5)

# ---------- Metal ----------
br = noise(N, .25, sx=1, sy=40)
save("steel", mix(rgb("#a9adb0"), rgb("#d3d5d6"), br), .62 + .12 * br, br * .1, .5)
ir = noise(N, .4)
save("iron", mix(rgb("#26272a"), rgb("#3d3e42"), ir), .35 + .15 * ir, ir, .3)

# ---------- Cloth, hair and skin ----------
x, y = grid(N)
W = 64
warp, weft = np.sin(x * W * 2 * np.pi), np.sin(y * W * 2 * np.pi)
over = ((np.floor(x * W * 2) + np.floor(y * W * 2)) % 2)
weave = np.where(over > 0, np.abs(warp), np.abs(weft))
fold = noise(N, 1.6)
save("fabric", mix(rgb("#cfcfcf"), rgb("#ffffff"), weave * .6 + fold * .4), .08, weave * .35 + fold * .5, .6)
twill = (np.sin((x + y) * W * 2 * np.pi) + 1) / 2
save("twill", mix(rgb("#bdbdbd"), rgb("#ffffff"), twill * .5 + noise(N, .5) * .5), .06, twill * .4 + fold * .4, .6)
knit = np.abs(np.sin((x * 32 + .25 * np.abs(((y * 48) % 1) - .5)) * np.pi * 2)) * (.6 + .4 * np.sin(y * 48 * 2 * np.pi) ** 2)
save("knit", mix(rgb("#b4b4b4"), rgb("#ffffff"), knit), .04, knit, .9)
a, b = (np.floor(x * 8) % 2), (np.floor(y * 8) % 2)
c = mix(rgb("#faf3e6"), rgb("#c23a2c"), (a + b) / 2)
save("gingham", c * (.9 + .1 * weave)[..., None], .08, weave * .35 + fold * .3, .6)
strand = noise(N, .12, sx=1, sy=16)
clump = noise(N, 1.0, sx=1, sy=4)
save("fur", mix(rgb("#a8a8a8"), rgb("#ffffff"), strand * .55 + clump * .45), .08, strand * .6 + clump * .3, .8)
save("hair", mix(rgb("#8a8a8a"), rgb("#ffffff"), noise(N, .5, sx=1, sy=20)), .42, noise(N, .5, sx=1, sy=20), 1)
po = noise(N, .1)
save("skin", mix(mix(rgb("#ece2dd"), rgb("#ffffff"), noise(N, 1.2)), rgb("#f3d3c6"), noise(N, 1.4) * .25), .3, po, .12)

# The carpet: v runs across its width, u along its length
c = np.broadcast_to(rgb("#8e2f30"), (N, N, 3)).copy()
d = np.abs(y - .5) * 2
c[d > .9] = rgb("#3c1d22")
c[(d > .72) & (d < .88)] = rgb("#caa15a")
m = (d > .75) & (d < .85) & (((x * 16) % 1) < .55)
c[m] = rgb("#2f4f58")
dia = np.abs(((x * 2) % 1) - .5) * 2 + d * 1.6
c[dia < .95] = rgb("#caa15a"); c[dia < .85] = rgb("#2f4f58"); c[dia < .5] = rgb("#d9c08b"); c[dia < .3] = rgb("#8e2f30")
dots = ((x * 2 + .5) % 1 - .5) ** 2 * 4 + (d * .8) ** 2
c[dots < .035] = rgb("#d9c08b")
pile = noise(N, .1)
save("carpet", c * (.78 + .3 * pile)[..., None], .03, pile, .8)

# ---------- Food ----------
cl, fi = noise(N, 1.3), noise(N, .3)
save("bun", mix(rgb("#b96f2c"), rgb("#e2a453"), cl * .8 + fi * .2), .45, fi, .15)
ch = noise(N, .5)
save("patty", mix(rgb("#2f180f"), rgb("#744029"), ch), .35, ch, 1.4)
blob = noise(N, 1.0, low=5)
c = mix(rgb("#c94a22"), rgb("#f2c65c"), smooth(.22, .42, blob))
c = mix(c, rgb("#b5702c"), smooth(.86, .97, blob) * .8)
save("cheese", c, .5, blob, .8)
oil = smooth(.62, .7, noise(N, 1.0, low=5))
save("soup", mix(mix(rgb("#d2661f"), rgb("#ea8a35"), cl), rgb("#f5b04d"), oil * .7), .8, oil, .15)
save("char", mix(rgb("#0e0b0a"), rgb("#33261f"), ch), .1, ch, 2)

# ---------- Pictures ----------
def paint(name, image):
    """Smears an image along a flow so it looks brushed."""
    a, bx, by = noise(N, 1.0), noise(N, 1.2) - .5, noise(N, 1.2) - .5
    iy, ix = np.mgrid[0:N, 0:N]
    sx, sy = np.clip(ix + (bx * 34).astype(int), 0, N - 1), np.clip(iy + (by * 34).astype(int), 0, N - 1)
    strokes = noise(N, .4, sx=1, sy=6)
    save(name, np.clip(image[sy, sx] * (.86 + .25 * strokes)[..., None], 0, 1), .25, strokes, .8)

x, y = grid(N)
im = mix(rgb("#f3b562"), rgb("#6d94a8"), np.clip(1 - y * 1.7, 0, 1))
im[((x - .66) ** 2 + (y - .36) ** 2) < .008] = rgb("#fff0c2")
for k, (h, col) in enumerate([(.5, "#8d8a83"), (.62, "#5c7f5a"), (.76, "#3c6242")]):
    im[y > h + .05 * np.sin(x * (7 + k * 3) + k * 2) + .02 * np.sin(x * 23)] = rgb(col)
paint("art_hills", im)
im = mix(rgb("#4a5f63"), rgb("#2c3c42"), y)
im[y > .66] = rgb("#b98a58")
for cx, cy, rad, col in [(.33, .6, .13, "#c23a2c"), (.52, .62, .11, "#d9862f"), (.68, .58, .13, "#7f9a3e"), (.45, .48, .1, "#c9a63a")]:
    q = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / rad
    im = np.where((q < 1)[..., None], mix(rgb(col) * 1.15, rgb(col) * .55, np.clip(q * .7 + (y - cy) / rad * .4, 0, 1)), im)
im[(np.abs(x - .5) < .3) & (y > .68) & (y < .8 - .5 * (x - .5) ** 2 * 2)] = rgb("#e8e0d0")
paint("art_fruit", im)
im = np.broadcast_to(rgb("#d9b56a"), (N, N, 3)).copy()
def spot(cx, cy, rx, ry, col):
    im[((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 < 1] = rgb(col)
im[np.abs(y - .22 - .04 * np.sin(x * 6)) < .035] = rgb("#5a3a24")
spot(.5, .92, .3, .34, "#7d5b3e"); spot(.5, .5, .22, .2, "#7d5b3e"); spot(.5, .52, .17, .14, "#e2cca2")
for s in (-1, 1):
    spot(.5 + s * .085, .5, .065, .035, "#4b3324"); spot(.5 + s * .07, .5, .02, .02, "#14100d")
spot(.5, .56, .03, .02, "#33231b")
paint("art_sloth", im)
print("TEXTURES OK", len(os.listdir(OUT)))
