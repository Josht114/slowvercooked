"""Models the building, kitchen, furniture, food and decoration.

Run:  blender -b -P BlenderSources/props.py -- [folder for preview pictures]
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

pi, sin, cos = math.pi, math.sin, math.cos
clear()
made = {}


def model(fn):
    m = Model("SM_" + fn.__name__)
    fn(m)
    made[fn.__name__] = m.finish(*([30] if fn.__name__ == "Building" else []))
    export([made[fn.__name__]], fn.__name__)


# ---------- Building ----------

@model
def Building(m):
    # Floors
    m.add(box(20.8, 13.4, .3, .02), "Brick", (0, -.3, -.17))
    m.add(plane(20, 4), "FloorTile", (0, 4, .02))
    m.add(plane(20, 8.6), "WoodFloor", (0, -2.3, .02))
    m.add(box(20, .09, .02, .006), "Brass", (0, 2, .025))
    # Back wall: skirting, tiles, rail, plaster, cornice
    m.add(box(20.6, .3, 3.4, .01), "Plaster", (0, 6.15, 1.7))
    m.add(box(20, .05, 1.6, .005), "WallTile", (0, 5.985, 1.5))
    m.add(box(20, .1, .07, .015), "Wood", (0, 5.97, 2.33), turn=True)
    m.add(box(20, .08, .16, .02), "Wood", (0, 5.96, .1), turn=True)
    m.add(box(20.8, .46, .1, .025), "Wood", (0, 6.15, 3.43), turn=True)
    m.add(box(20, .12, .1, .03), "Wood", (0, 5.95, 3.33), turn=True)
    # Left wall with wooden panels below
    m.add(box(.3, 12.6, 3.4, .01), "Plaster", (-10.15, -.3, 1.7))
    m.add(box(.46, 12.9, .1, .025), "Wood", (-10.15, -.35, 3.43))
    m.add(box(.06, 12.5, 1.05, .005), "Wood", (-9.98, -.3, .55))
    m.add(box(.12, 12.5, .07, .02), "WoodDark", (-9.95, -.3, 1.1))
    m.add(box(.1, 12.5, .16, .02), "WoodDark", (-9.95, -.3, .1))
    for i in range(12): m.add(box(.05, .82, .66, .03, 3), "Wood", (-9.945, -6.05 + i * 1.045, .6))
    # Low brick walls with wooden tops
    m.add(box(20.6, .3, .5, .01), "Brick", (0, -6.75, .25))
    m.add(box(20.8, .44, .08, .025), "Wood", (0, -6.75, .54), turn=True)
    for y, d in ((2.63, 6.75), (-4.68, 3.85)):
        m.add(box(.3, d, .5, .01), "Brick", (10.15, y, .25))
        m.add(box(.44, d + .04, .08, .025), "Wood", (10.15, y, .54))
    # Doorway with two open doors
    for y in (-.75, -2.7):
        m.add(box(.34, .3, 2.6, .03), "WoodDark", (10.15, y, 1.3))
        m.add(box(.42, .38, .14, .03), "Wood", (10.15, y, .09))
    m.add(box(.4, 2.5, .3, .04), "WoodDark", (10.15, -1.725, 2.7))
    m.add(box(.56, 2.75, .09, .03), "Wood", (10.15, -1.725, 2.89))
    for y, s in ((-.62, 1), (-2.83, -1)):
        m.add(box(.86, .07, 2.3, .015), "Wood", (10.78, y, 1.2))
        m.add(box(.56, .09, .85, .03), "WoodDark", (10.78, y, .62))
        m.add(box(.56, .08, .95, .01), "Glass", (10.78, y, 1.68))
        m.add(box(.56, .1, .05, .01), "Wood", (10.78, y, 1.68)); m.add(box(.05, .1, .95, .01), "Wood", (10.78, y, 1.68))
        for q in (-1, 1): m.add(ball(.045, .045, .045, 12, 8), "Brass", (11.1, y + q * .08, 1.1))
    m.add(box(1.5, 1.4, .035, .012), "Coir", (9.05, -1.72, .035))
    m.add(box(1.28, 1.18, .038, .01), "Coir", (9.05, -1.72, .037), turn=True)
    # Shelves with jars and pans above the bin
    for z in (1.55, 2.05):
        m.add(box(3.1, .34, .05, .012), "Wood", (8, 5.8, z), turn=True)
        for x in (6.7, 9.3): m.add(tube([(x, 5.94, z - .2), (x, 5.7, z - .02)], .012, 6), "Iron")
    x = 6.65
    for i, fill in enumerate(["Tomato", "Cream", "Basil", "Soup", "CheeseSlice", "Soil", "Lettuce", "Bun"]):
        r, h = .1 + .025 * (i % 3), .2 + .05 * (i * 2 % 3)
        m.add(lathe([(r * .9, 0), (r, .015), (r, h * .85), (r * .8, h * .93), (r * .8, h)], 16), fill, (x, 5.8, 1.575))
        m.add(lathe([(r * .88, 0), (r * .9, .01), (r * .9, .04), (r * .82, .05)], 16), "Steel" if i % 2 else "WoodLight", (x, 5.8, 1.575 + h))
        x += .38
    for i in range(3):
        for k in range(4 - i): m.add(lathe([(.07, 0), (.17, .02 + .01 * k), (.18, .03)], 20), "Porcelain", (6.9 + i * .5, 5.8, 2.075 + k * .03))
    for x, r in ((8.55, .2), (9.15, .16)):
        m.add(lathe([(r * .95, 0), (r, .02), (r, .2), (r * .97, .2), (r * .95, .03)], 24), "Steel" if r > .18 else "Enamel", (x, 5.8, 2.075))
        m.add(tube([(x + r, 5.8, 2.24), (x + r + .24, 5.72, 2.26)], .014, 8), "Iron")


@model
def Ground(m):
    m.add(plane(90, 70), "Grass", (0, 0, -.06))
    m.add(box(4.3, 70, .3, .01), "Paving", (13.6, 0, -.165))
    for x in (11.4, 15.8): m.add(box(.16, 70, .32, .03), "Granite", (x, 0, -.15))
    m.add(box(1.1, 2.4, .3, .01), "Paving", (10.8, -1.72, -.162))


@model
def Tree(m):
    trunk = curve([(0, 0, -.1), (.04, .02, .5), (-.05, 0, 1.2), (.03, .03, 2), (0, 0, 2.8)], 4)
    m.add(tube(trunk, [.27 if i == 0 else .2 - .0085 * i for i in range(len(trunk))], 12), "Bark")
    for a, h, l in ((.4, 1.5, .9), (2.6, 1.7, .85), (4.4, 1.9, .8)):
        m.add(tube(curve([(0, 0, h), (cos(a) * l * .5, sin(a) * l * .5, h + .35), (cos(a) * l, sin(a) * l, h + .9)], 3), [.09, .08, .07, .06, .05, .045, .04], 8), "Bark")
    lumps = [((0, 0, 3.1), 1.05), ((.75, .1, 2.55), .75), ((-.7, .25, 2.6), .8), ((.1, -.75, 2.55), .75), ((-.1, .75, 2.7), .75), ((.35, -.3, 3.65), .65), ((-.45, -.35, 3.4), .65)]
    for c, r in lumps: m.add(ball(r * .86, r * .86, r * .8, 14, 9), "FoliageDark", c)
    start = len(m.bm.verts)
    bm = bmesh.new(); lay = bm.loops.layers.uv.new("UVMap"); normals = []
    mid = Vector((0, 0, 2.7))
    for c, r in lumps:
        for _ in range(int(1100 * r * r)):
            d = Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized()
            p = Vector(c) + d * r * random.uniform(.84, 1.05)
            if any((p - Vector(c2)).length < r2 * .7 for c2, r2 in lumps): continue
            n = (d + Vector((random.uniform(-.5, .5), random.uniform(-.5, .5), random.uniform(-.2, .6)))).normalized()
            t = n.cross(Vector((random.gauss(0, 1), random.gauss(0, 1), -1))).normalized(); b = n.cross(t)
            s = random.uniform(.085, .125)
            vs = [bm.verts.new(p + q) for q in (-b * s, t * s * .55 + n * .02, b * s, -t * s * .55 + n * .02)]
            f = bm.faces.new(vs)
            for l, u in zip(f.loops, ((.5, 0), (1, .5), (.5, 1), (0, .5))): l[lay].uv = u
            soft = (d * .8 + (p - mid).normalized() * .6).normalized()
            normals += [soft] * 4
    m.add(bm, "Foliage", keep_uv=True)
    m.soft = {start + i: n for i, n in enumerate(normals)}


# ---------- Kitchen ----------

@model
def Counter(m):
    m.add(box(2.6, 1.2, .1, .005), "Iron", (0, .1, .05))
    m.add(box(2.6, 1.36, .88, .006), "Cabinet", (0, .05, .54))
    for x in (-.65, .65):
        m.add(box(1.22, .04, .2, .014), "Cabinet", (x, -.645, .85), turn=True)
        for sx in (-.31, .31):
            m.add(box(.6, .04, .56, .014), "Cabinet", (x + sx, -.645, .43))
            m.add(box(.42, .03, .38, .025, 3), "Cabinet", (x + sx, -.662, .43))
            m.add(tube(curve([(x + sx * .28, -.665, .52), (x + sx * .28, -.7, .54), (x + sx * .28, -.7, .64), (x + sx * .28, -.665, .66)], 3), .011, 8), "Brass")
        m.add(tube(curve([(x - .12, -.665, .85), (x - .1, -.7, .85), (x + .1, -.7, .85), (x + .12, -.665, .85)], 3), .011, 8), "Brass")
    m.add(box(2.6, 1.6, .07, .018, 3), "Granite", (0, 0, 1.015))


@model
def Grill(m):
    for x in (-.75, .75):
        for y in (-.1, .5): m.add(lathe([(.045, 0), (.04, .05)], 12), "Iron", (x, y, 0))
    m.add(box(1.8, .95, .2, .025, 3), "Steel", (0, .2, .13), turn=True)
    m.add(box(1.66, .8, .05, .012), "Iron", (0, .22, .235))
    for i in range(19): m.add(box(.035, .74, .028, .01), "Iron", (-.78 + i * .0867, .22, .268))
    m.add(box(1.8, .05, .2, .015), "Steel", (0, .655, .32), turn=True)
    for x in (-.88, .88): m.add(box(.04, .9, .1, .012), "Steel", (x, .2, .27))
    for i in range(4):
        m.add(lathe([(.055, 0), (.055, .012), (.045, .015), (.04, .05), (.03, .055)], 16), "Iron", (-.6 + i * .4, -.275, .13), (pi / 2, 0, 0))
        m.add(box(.01, .012, .04, .002), "Enamel", (-.6 + i * .4, -.333, .145))


@model
def Pot(m):
    at = (0, .3, 0)
    m.add(lathe([(.36, 0), (.38, .02), (.38, .05), (.34, .07)], 28), "Iron", at)
    for i in range(6): m.add(box(.3, .035, .03, .01), "Iron", (cos(i * pi / 3) * .22, .3 + sin(i * pi / 3) * .22, .08), (0, 0, i * pi / 3))
    m.add(lathe([(.3, .1), (.35, .11), (.375, .15), (.38, .3), (.385, .56), (.4, .585), (.39, .6), (.365, .59), (.36, .52)], 40, open_ends=True), "Enamel", at)
    m.add(lathe([(.386, .562), (.404, .585), (.392, .605), (.362, .592)], 40, open_ends=True), "Steel", at)
    m.add(lathe([(.365, .53), (.2, .535), (.05, .533)], 32), "Soup", at)
    for s in (-1, 1): m.add(tube(curve([(s * .37, .2, .45), (s * .48, .2, .47), (s * .5, .3, .47), (s * .48, .4, .47), (s * .37, .4, .45)], 4), .022, 8), "Iron")
    for i, (x, y) in enumerate(((.12, .1), (-.15, .06), (.02, -.14), (-.08, .2), (.2, -.05))): m.add(ball(.035, .03, .015, 10, 6), ["Basil", "Tomato", "Cream"][i % 3], (x, .3 + y, .54))
    m.add(tube(curve([(.08, .32, .5), (.16, .36, .8), (.24, .4, 1.0), (.3, .4, 1.01)], 4), .014, 8), "Steel")


@model
def Oven(m):
    m.add(lathe([(.95, 0), (.96, .02), (.96, .07), (.93, .09)], 40, sy=.74), "Granite", (0, .28, 0))
    prof = [(.86 * cos(t), .09 + .8 * sin(t)) for t in (i / 12 * pi / 2 for i in range(13))]
    prof[-1] = (.02, .89)
    lens = [i * .12 / .8 for i in range(13)]
    m.add(lathe(prof, 40, sy=.72, uv_scale=(6, lens)), "Firebrick", (0, .28, 0), keep_uv=True)
    # The mouth: a stone arch round a dark opening with embers inside
    m.add(box(.74, .5, .06, .015), "Granite", (0, -.32, .06))
    hole = bmesh.new()
    c = hole.verts.new((0, -.415, .1)); arc = [hole.verts.new((cos(i / 14 * pi) * .3, -.415, .1 + sin(i / 14 * pi) * .34)) for i in range(15)]
    for i in range(14): hole.faces.new((arc[i], c, arc[i + 1]))
    m.add(hole, "Char")
    for i in range(9):
        a = (i + .5) / 9 * pi
        m.add(box(.115, .3, .15, .014), "Firebrick", (cos(a) * .37, -.33, .1 + sin(a) * .41), (0, pi / 2 - a, 0))
    for x in (-.37, .37): m.add(box(.14, .3, .1, .012), "Firebrick", (x, -.33, .08))
    for x, z, a in ((-.1, .13, .25), (.1, .13, -.2), (0, .18, .05)): m.add(tube([(x - .11, -.425, z - a * .1), (x + .11, -.425, z + a * .1)], .028, 8), "Char")
    for i in range(7): m.add(lathe([(.022, 0), (.026, .03), (.004, .1 + .05 * (i % 3))], 8, sy=.4), "Ember", (-.2 + i * .066, -.43, .1), (0, .15 * (i % 3 - 1), 0))
    m.add(lathe([(.13, .8), (.13, .86), (.105, .88), (.105, 1.3), (.15, 1.31), (.15, 1.35), (.06, 1.4)], 20), "Steel", (0, .4, 0))


@model
def Bin(m):
    m.add(lathe([(.38, 0), (.4, .02), (.4, .07), (.39, .08)], 32), "Iron")
    m.add(lathe([(.385, .07), (.4, .12), (.42, .85), (.42, .88)], 32, uv_scale=(4, [0, .1, 1.3, 1.4])), "Steel", keep_uv=True)
    m.add(lathe([(.43, .87), (.44, .89), (.44, .94), (.4, 1), (.25, 1.05), (.05, 1.07)], 32), "Iron")
    m.add(box(.18, .16, .025, .01), "Steel", (0, -.44, .06))
    m.add(tube(curve([(-.1, 0, 1.05), (-.08, 0, 1.1), (.08, 0, 1.1), (.1, 0, 1.05)], 3), .014, 8), "Steel")


# ---------- Dining room ----------

@model
def Table(m):
    m.add(lathe([(.42, .02), (.44, .04), (.42, .07), (.2, .1), (.09, .16), (.07, .25), (.1, .34), (.115, .42), (.08, .52), (.07, .6), (.12, .68), (.3, .73)], 28), "Wood")
    for i in range(4): m.add(ball(.05, .05, .03, 10, 6), "WoodDark", (cos(i * pi / 2 + .78) * .38, sin(i * pi / 2 + .78) * .38, .02))
    m.add(lathe([(.78, .73), (.82, .74), (.82, .775), (.8, .785)], 48), "Wood")
    top = lathe([(.832, .79), (.822, .803), (.8, .808), (.4, .81), (.02, .81)], 64)
    m.add(top, "Gingham")
    def folds(a, r, z):
        t = max(0, (.8 - z) / .3)
        w = sin(a * 14 + 1.2 * sin(a * 3)) * .6 + sin(a * 9 + 2) * .4
        return r + t * (.035 + .045 * w), z - t * .015 * w
    # drawn from the hem up
    prof = [(.835, .5), (.834, .56), (.833, .62), (.833, .68), (.833, .74), (.832, .79)]
    m.add(lathe(prof, 112, folds, uv_scale=(6.5, [z / .8 for _, z in prof]), open_ends=True), "Gingham", keep_uv=True)
    # salt, pepper and a flower
    for x, c in ((.4, "Porcelain"), (.5, "Iron")):
        m.add(lathe([(.03, 0), (.033, .01), (.022, .07)], 12), c, (x, .28, .81)); m.add(ball(.024, .024, .018, 10, 6), "Steel", (x, .28, .885))
    m.add(lathe([(.03, 0), (.045, .03), (.04, .08), (.02, .12), (.026, .14)], 14), "Porcelain", (-.44, .3, .81))
    for a in range(3):
        tip = (-.44 + cos(a * 2.1) * .06, .3 + sin(a * 2.1) * .06, 1.06 + a * .02)
        m.add(tube([(-.44, .3, .93), tip], .005, 5), "Basil")
        for p in range(6): m.add(ball(.022, .014, .008, 8, 5), "Tomato" if a else "Cream", (tip[0] + cos(p) * .024, tip[1] + sin(p) * .024, tip[2]), (0, 0, p))
        m.add(ball(.013, .013, .012, 8, 5), "CheeseSlice", tip)


@model
def Chair(m):
    for sx in (-1, 1):
        m.add(tube([(sx * .2, -.2, .43), (sx * .225, -.23, .0)], [.026, .018], 10), "Wood")
        m.add(tube(curve([(sx * .225, .25, 0), (sx * .2, .2, .43), (sx * .2, .225, .7), (sx * .185, .285, .98)], 4), .022, 10), "Wood")
        m.add(tube([(sx * .213, -.215, .2), (sx * .212, .225, .2)], .012, 8), "Wood")
    m.add(tube([(-.213, 0, .2), (.213, 0, .2)], .012, 8), "Wood")
    m.add(box(.5, .48, .045, .02, 3), "Wood", (0, 0, .425))
    m.add(box(.44, .42, .06, .028, 4), "Cushion", (0, -.01, .465))
    for z, h in ((.93, .13), (.66, .05)):
        m.add(tube(curve([(-.195, .215 + (z - .62) * .2, z), (0, .255 + (z - .62) * .2, z + .02), (.195, .215 + (z - .62) * .2, z)], 5), (h / 2), 10, squash=.3), "Wood")
    for x in (-.1, 0, .1): m.add(tube([(x, .24, .67), (x, .3, .9)], .01, 8), "Wood")


# ---------- Food ----------

def plate(m, r=.34):
    m.add(lathe([(.17, 0), (.18, .004), (.19, .012), (r * .93, .034), (r, .042), (r, .047), (r * .93, .044), (.2, .02), (.02, .018)], 40), "Porcelain")


@model
def Burger(m):
    plate(m)
    m.add(lathe([(.19, .02), (.215, .03), (.22, .06), (.2, .078)], 28), "Bun")
    rag = lambda a, r, z: (r + .02 * sin(a * 9) + .012 * sin(a * 17 + 1), z + .012 * sin(a * 11))
    m.add(lathe([(.2, .08), (.25, .086), (.25, .094), (.2, .1)], 56, rag), "Lettuce")
    m.add(lathe([(.2, .1), (.225, .11), (.23, .135), (.21, .155)], 36, lambda a, r, z: (r + .006 * sin(a * 13) + .005 * sin(a * 7), z)), "Patty")
    m.add(box(.35, .35, .012, .005), "CheeseSlice", (0, 0, .163), (0, 0, .4))
    for i in range(4):
        a = .4 + pi / 4 + i * pi / 2
        m.add(box(.09, .02, .05, .008), "CheeseSlice", (cos(a) * .222, sin(a) * .222, .142), (0, 0, a + pi / 2))
    for x, y in ((-.07, -.06), (.08, .05), (.05, -.1)): m.add(lathe([(.1, 0), (.105, .008), (.1, .016)], 20), "Tomato", (x, y, .17))
    m.add(lathe([(.2, .188), (.226, .2), (.225, .235), (.19, .285), (.12, .32), (.02, .332)], 32), "Bun")
    for i in range(34):
        a, t = i * 2.4, (i + .5) / 34
        r = .2 * math.sqrt(t); z = .334 - 1.35 * r * r
        m.add(ball(.011, .007, .005, 6, 4), "Sesame", (cos(a) * r, sin(a) * r, z), (0, 1.6 * r, a))


@model
def Patties(m):
    for x in (-.42, 0, .42):
        m.add(lathe([(.14, 0), (.165, .01), (.17, .035), (.15, .05)], 24, lambda a, r, z: (r + .006 * sin(a * 11 + x * 9), z)), "Patty", (x, -.12, 0))
        m.add(lathe([(.14, 0), (.155, .02), (.14, .045)], 24), "Bun", (x, .24, 0))


@model
def Soup(m):
    m.add(lathe([(.13, 0), (.14, .01), (.13, .03), (.24, .09), (.31, .17), (.325, .235), (.33, .245), (.318, .247), (.3, .2)], 40), "Porcelain")
    m.add(lathe([(.312, .205), (.15, .212), (.02, .212)], 32), "Soup")
    m.add(lathe([(.336, .19), (.334, .2)], 40, open_ends=True), "Enamel")
    swirl = [(cos(t * .55) * (.02 + t * .009), sin(t * .55) * (.02 + t * .009), .214) for t in range(17)]
    m.add(tube(swirl, [.012 * (1 - i / 22) for i in range(17)], 6, squash=.5), "Cream")
    for i, (x, y) in enumerate(((.18, .06), (-.17, .1), (-.06, -.2), (.1, -.17), (.06, .2))):
        m.add(ball(.045, .022, .007, 10, 5), "Basil", (x, y, .217), (0, 0, i * 1.3))
    for x, y, a in ((-.2, -.07, .5), (.21, -.05, 1.2)): m.add(box(.055, .055, .045, .012), "Crust", (x, y, .225), (.2, .1, a))


def pizza(m, z):
    lump = lambda a, r, q: (r * (1 + .012 * sin(a * 5) + .01 * sin(a * 11 + 1)), q + (.008 * sin(a * 7) if r > .34 else 0))
    m.add(lathe([(.33, z), (.37, z + .008), (.385, z + .03), (.375, z + .052), (.345, z + .056), (.32, z + .035)], 48, lump), "Crust")
    m.add(lathe([(.335, z + .036), (.2, z + .046), (.02, z + .044)], 40), "Pizza")
    for i, (r, a) in enumerate([(.08, .5), (.2, 1.4), (.23, 2.7), (.21, 3.9), (.22, 5.1), (.23, 6.2), (.1, 3.4)]):
        m.add(lathe([(.056, 0), (.06, .006), (.055, .012), (.04, .009)], 18), "Pepperoni", (cos(a) * r, sin(a) * r, z + .045), (.05, .04, i))
    for r, a in ((.14, 2.2), (.15, 4.6), (.28, .9), (.27, 4.5), (.13, .1)): m.add(ball(.034, .018, .006, 8, 5), "Basil", (cos(a) * r, sin(a) * r, z + .055), (0, .1, a))
    for r, a in ((.26, 2), (.26, 3.3), (.12, 5.4), (.27, 5.7)): m.add(lathe([(.02, 0), (.028, .006), (.02, .012)], 12), "Soil", (cos(a) * r, sin(a) * r, z + .046))


@model
def Pizza(m):
    m.add(lathe([(.36, 0), (.4, .006), (.4, .016), (.38, .02)], 40), "WoodLight")
    pizza(m, .02)


@model
def PizzaBaking(m):
    pizza(m, 0)


@model
def Burnt(m):
    plate(m)
    m.add(blob([((0, 0, .09), (.2, .19, .07)), ((.08, .05, .14), (.1, .09, .05)), ((-.09, -.04, .13), (.09, .1, .06)), ((.02, -.12, .1), (.09, .07, .06))], .02, 2, 700), "Char")
    for i in range(9): m.add(ball(.014 + .008 * (i % 3), .014, .009, 6, 4), "Char", (cos(i * 2.4) * .25, sin(i * 2.4) * .25, .036))


@model
def DirtyPlate(m):
    plate(m)
    m.add(blob([((.05, .03, .024), (.1, .05, .006)), ((-.06, .06, .024), (.06, .07, .006)), ((-.02, -.08, .024), (.09, .04, .006))], .008, 2, 500), "Soup")
    m.add(blob([((-.09, -.06, .04), (.05, .035, .025)), ((-.06, -.08, .045), (.03, .03, .02))], .01, 2, 250), "Bun")
    for i in range(8): m.add(ball(.01, .008, .006, 6, 4), "Crust", (cos(i * 2.1) * (.08 + .02 * i), sin(i * 2.1) * (.08 + .02 * i), .03))
    m.add(tube([(.06, -.25, .055), (.12, -.02, .04), (.17, .16, .045)], [.012, .007, .009], 8, squash=.5), "Steel")
    m.add(box(.05, .13, .008, .003), "Steel", (.19, .22, .052), (.06, 0, -.28))
    m.add(blob([((-.2, .12, .06), (.09, .06, .03)), ((-.15, .16, .07), (.05, .06, .03))], .014, 1, 300), "White")


# ---------- Decoration ----------

@model
def Plant(m):
    m.add(lathe([(.2, 0), (.21, .01), (.27, .42), (.27, .43), (.3, .44), (.31, .53), (.29, .54), (.26, .53), (.25, .46)], 32, open_ends=True), "Terracotta")
    m.add(lathe([(.27, .47), (.02, .5)], 20), "Soil")
    m.add(lathe([(.3, 0), (.32, .01), (.32, .035), (.28, .04)], 32), "Terracotta")
    for i in range(20):
        a = i * 2.4; k = i / 19
        reach, top = .28 + .32 * k, 1.55 - .75 * k
        stem = curve([(cos(a) * .04, sin(a) * .04, .48), (cos(a) * reach * .35, sin(a) * reach * .35, .48 + (top - .48) * .7), (cos(a) * reach * .7, sin(a) * reach * .7, top)], 3)
        m.add(tube(stem, [.012 - .001 * j for j in range(len(stem))], 6), "Basil")
        bm = bmesh.new(); lay = bm.loops.layers.uv.new("UVMap")
        out, side = Vector((cos(a), sin(a), 0)), Vector((-sin(a), cos(a), 0))
        length, wide, rows = .42, .15, 7
        spine = [stem[-1] + out * length * t * (1 - .25 * t) + Vector((0, 0, .1 * t - .34 * t * t)) for t in (j / rows for j in range(rows + 1))]
        for face in (1, -1):
            grid = []
            for j, p in enumerate(spine):
                t = j / rows; w = wide * (sin(pi * min(1, t * .92 + .06)) ** .75)
                grid.append([(bm.verts.new(p + side * w * q + Vector((0, 0, .045 * abs(q) - .004 * (face < 0)))), (.5 + q / 2, t)) for q in (-1, 0, 1)])
            for j in range(rows):
                for q in range(2):
                    four = [grid[j][q], grid[j + 1][q], grid[j + 1][q + 1], grid[j][q + 1]]
                    if face < 0: four.reverse()
                    f = bm.faces.new([v for v, _ in four])
                    for l, (_, u) in zip(f.loops, four): l[lay].uv = u
        bm.normal_update()
        if sum(f.normal.z for f in list(bm.faces)[:rows * 2]) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, "Leaf", keep_uv=True)


@model
def Pictures(m):
    for i, art in enumerate(("ArtHills", "ArtSloth", "ArtFruit")):
        y = 1 - i * 2.8
        m.add(box(.05, 1.6, 1.25, .004), "Card", (-9.965, y, 2.05))
        for s in (-1, 1):
            m.add(box(.1, 1.78, .1, .03, 3), "WoodDark", (-9.94, y, 2.05 + s * .64), turn=True)
            m.add(box(.1, .1, 1.38, .03, 3), "WoodDark", (-9.94, y + s * .84, 2.05))
            m.add(box(.07, 1.36, .025, .008), "Brass", (-9.93, y, 2.05 + s * .485)); m.add(box(.07, .025, .98, .008), "Brass", (-9.93, y + s * .67, 2.05))
        # the picture faces +x
        bm = bmesh.new(); lay = bm.loops.layers.uv.new("UVMap")
        f = bm.faces.new([bm.verts.new((-9.935, y + a * .66, 2.05 + b * .475)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        for l, u in zip(f.loops, ((0, .15), (1, .15), (1, .87), (0, .87))): l[lay].uv = u
        m.add(bm, art, keep_uv=True)


@model
def Carpet(m):
    m.add(box(17.5, 1.34, .02, .006), "Scarf", (-.6, -1.72, .032))
    m.add(plane(17.48, 1.32, (17.5 / 1.34, 1)), "Carpet", (-.6, -1.72, .0425), keep_uv=True)
    for s in (-1, 1):
        for i in range(44): m.add(box(.12, .014, .008, 0), "Card", (-.6 + s * 8.8, -1.72 - .65 + i * .0302, .028), (0, 0, random.uniform(-.25, .25)))


@model
def FairyLights(m):
    pts = [Vector((-9.8 + i * .2, 5.72, 3.12 - .3 * (1 - (((i % 14) - 7) / 7) ** 2))) for i in range(99)]
    m.add(tube(pts, .012, 6), "Cable")
    for k, i in enumerate(range(3, 97, 5)):
        p = pts[i]
        m.add(lathe([(.03, -.07), (.032, -.03), (.02, 0)], 10), "Cable", p)
        m.add(lathe([(.01, -.23), (.045, -.2), (.06, -.15), (.045, -.095), (.028, -.065)], 14), ("BulbYellow", "BulbOrange", "BulbGreen")[k % 3], p)
    for i in range(0, 99, 14): m.add(ball(.03, .03, .03, 10, 6), "Brass", pts[i])


@model
def Pedestal(m):
    m.add(box(1.04, 1.04, .12, .025, 3), "Marble", (0, 0, .06))
    m.add(box(.9, .9, .06, .025, 3), "Marble", (0, 0, .15))
    m.add(box(.78, .78, .42, .012), "Marble", (0, 0, .39))
    m.add(box(.92, .92, .1, .03, 3), "Marble", (0, 0, .65))
    m.add(box(.46, .02, .2, .008), "Brass", (0, -.395, .4))


write_materials()
if "--" in sys.argv:
    out = sys.argv[sys.argv.index("--") + 1]
    big = ("Building", "Ground", "Pictures", "Carpet", "FairyLights")
    def show(names, file, gap, size, target, dist, **k):
        for o in made.values(): o.hide_render = True
        for i, n in enumerate(names):
            o = made[n]; o.hide_render = False
            if n not in big: o.location = ((i - (len(names) - 1) / 2) * gap, 0, 0)
        preview(os.path.join(out, file), target, dist, size, **k)
    show(["Burger", "Patties", "Soup", "Pizza", "Burnt", "DirtyPlate"], "p_food.png", 1, (1400, 420), (0, 0, .1), 9)
    show(["Counter", "Grill", "Pot", "Oven", "Bin"], "p_kitchen.png", 2.5, (1400, 520), (0, 0, .5), 17)
    show(["Table", "Chair", "Plant", "Pedestal", "Tree"], "p_room.png", 2, (1400, 620), (0, 0, 1.2), 17)
    show(["Building", "Ground", "Pictures", "Carpet", "FairyLights"], "p_building.png", 0, (1400, 800), (0, 0, .5), 36, angle=(47, 0))
print("PROPS DONE")
