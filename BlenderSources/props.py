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

# The rooms, seen from above. Unity's Restaurant.cs uses the same numbers.
WEST, EAST, BACK = -11, 11, 8.3
DIVIDE = 2.5            # wall between the dining room and the back rooms
KITCHEN = -8.3          # west end of the kitchen until it is made bigger
STORE = 6.3             # wall between the kitchen and the storeroom
FRONT, FRONT_BIG = -3.1, -6.2  # front wall before and after the dining room is extended
DOORS = (-4, 4, 8.5)    # openings in the dividing wall
DOOR_WIDE = 1.7


def low_wall(m, x0, y0, x1, y1, h=.5, thick=.3, mat="Brick"):
    """A cut-away wall with a wooden top."""
    w, d = x1 - x0, y1 - y0
    wide = abs(w) > abs(d)
    size = (w, thick) if wide else (thick, d)
    at = ((x0 + x1) / 2, (y0 + y1) / 2)
    m.add(box(*size, h, .01), mat, (*at, h / 2))
    m.add(box(size[0] + (.02 if wide else .14), size[1] + (.14 if wide else .02), .08, .025), "Wood", (*at, h + .04), turn=wide)


def panels(m, y0, y1):
    """Plaster above wooden panels along the west wall."""
    mid, d = (y0 + y1) / 2, y1 - y0
    m.add(box(.3, d, 3.4, .01), "Plaster", (WEST - .15, mid, 1.7))
    m.add(box(.46, d, .1, .025), "Wood", (WEST - .15, mid, 3.43))
    m.add(box(.06, d, 1.05, .005), "Wood", (WEST + .02, mid, .55))
    m.add(box(.12, d, .07, .02), "WoodDark", (WEST + .05, mid, 1.1))
    m.add(box(.1, d, .16, .02), "WoodDark", (WEST + .05, mid, .1))
    n = round(d / 1.045)
    for i in range(n): m.add(box(.05, d / n - .2, .66, .03, 3), "Wood", (WEST + .055, y0 + (i + .5) * d / n, .6))


def frame(m, x, y, along_x=True, h=2.05):
    """A doorway between two rooms."""
    for s in (-1, 1):
        o = s * (DOOR_WIDE / 2 + .06)
        m.add(box(.16, .34, h, .02) if along_x else box(.34, .16, h, .02), "WoodDark", (x + o, y, h / 2) if along_x else (x, y + o, h / 2))
    l = DOOR_WIDE + .44
    m.add(box(l, .36, .14, .03) if along_x else box(.36, l, .14, .03), "Wood", (x, y, h + .07), turn=along_x)


def back_wall(m, x0, x1, end=0):
    """The kitchen's part of the back wall. end is how far it goes on past x0."""
    w, mid = x1 - x0, (x0 + x1) / 2
    m.add(box(w + end, .3, 3.4, .01), "Plaster", (mid - end / 2, BACK + .15, 1.7))
    m.add(box(w, .05, 1.6, .005), "WallTile", (mid, BACK - .015, 1.5))
    m.add(box(w, .1, .07, .015), "Wood", (mid, BACK - .03, 2.33), turn=True)
    m.add(box(w, .08, .16, .02), "Wood", (mid, BACK - .04, .1), turn=True)
    m.add(box(w + end, .46, .1, .025), "Wood", (mid - end / 2, BACK + .15, 3.43), turn=True)
    m.add(box(w, .12, .1, .03), "Wood", (mid, BACK - .05, 3.33), turn=True)


def kitchen_side(m, x):
    """The kitchen's west wall."""
    d, y = BACK - DIVIDE, (BACK + DIVIDE) / 2
    m.add(box(.3, d + .3, 3.4, .01), "Plaster", (x - .15, y + .15, 1.7))
    m.add(box(.46, d + .3, .1, .025), "Wood", (x - .15, y + .15, 3.43))
    m.add(box(.05, d, 2.3, .005), "WallTile", (x + .015, y, 1.15))
    m.add(box(.1, d, .07, .015), "Wood", (x + .03, y, 2.33))


@model
def KitchenSmall(m):
    """Closes the kitchen off at the west end until it is made bigger."""
    kitchen_side(m, KITCHEN)
    w, mid = KITCHEN - WEST + .3, (KITCHEN + WEST - .3) / 2
    m.add(box(w, .3, 3.4, .01), "Plaster", (mid, DIVIDE + .05, 1.7))
    m.add(box(w, .46, .1, .025), "Wood", (mid, DIVIDE + .05, 3.43), turn=True)


@model
def KitchenBig(m):
    """The west end of the kitchen, once it has been made bigger."""
    w, mid = KITCHEN - WEST, (KITCHEN + WEST) / 2
    m.add(box(w, BACK - DIVIDE + .2, .3, .02), "Brick", (mid - .4, (BACK + DIVIDE) / 2 + .25, -.17))
    m.add(plane(w, BACK - DIVIDE), "FloorTile", (mid, (BACK + DIVIDE) / 2, .02))
    back_wall(m, WEST, KITCHEN, .3)
    kitchen_side(m, WEST)


@model
def Building(m):
    wide, mid = EAST - WEST, (EAST + WEST) / 2
    # Floors: tiles in the kitchen, boards in the dining room, stone in the storeroom
    m.add(box(wide + .8, DIVIDE - FRONT + .5, .3, .02), "Brick", (mid, (DIVIDE + FRONT) / 2 - .1, -.17))
    m.add(box(EAST - KITCHEN + .8, BACK - DIVIDE + .2, .3, .02), "Brick", ((EAST + KITCHEN) / 2, (BACK + DIVIDE) / 2 + .25, -.17))
    m.add(plane(STORE - KITCHEN, BACK - DIVIDE), "FloorTile", ((STORE + KITCHEN) / 2, (BACK + DIVIDE) / 2, .02))
    m.add(plane(EAST - STORE, BACK - DIVIDE), "Paving", ((STORE + EAST) / 2, (BACK + DIVIDE) / 2, .02))
    m.add(plane(wide, DIVIDE - FRONT), "WoodFloor", (mid, (DIVIDE + FRONT) / 2, .02))
    # Back wall
    back_wall(m, KITCHEN, STORE)
    sw, sm = EAST - STORE, (EAST + STORE) / 2
    m.add(box(sw + .3, .3, 3.4, .01), "Plaster", (sm + .15, BACK + .15, 1.7))
    m.add(box(sw, .05, 1.5, .005), "Brick", (sm, BACK - .015, .75))
    m.add(box(sw, .08, .16, .02), "Wood", (sm, BACK - .04, .1), turn=True)
    m.add(box(sw + .4, .46, .1, .025), "Wood", (sm + .2, BACK + .15, 3.43), turn=True)
    m.add(box(sw, .12, .1, .03), "Wood", (sm, BACK - .05, 3.33), turn=True)
    # West wall of the dining room
    panels(m, FRONT - .15, DIVIDE)
    # Walls between the rooms, cut low so you can see over them
    edges = [WEST] + [e for x in DOORS for e in (x - DOOR_WIDE / 2 - .1, x + DOOR_WIDE / 2 + .1)] + [EAST]
    for i in range(0, len(edges), 2):
        a, b = edges[i], edges[i + 1]
        if a < 0 < b: m.add(box(b - a, .2, .96, .01), "Wood", ((a + b) / 2, DIVIDE, .48), turn=True)  # the pass goes over this one
        else: low_wall(m, a, DIVIDE, b, DIVIDE, 1.08, .24, "Plaster")
        m.add(box(b - a, .06, .14, .015), "WoodDark", ((a + b) / 2, DIVIDE - .14, .09), turn=True)
    for x in DOORS:
        frame(m, x, DIVIDE)
        m.add(box(DOOR_WIDE, .22, .02, .006), "Brass", (x, DIVIDE, .03))
    low_wall(m, STORE, DIVIDE, STORE, 5.4 - DOOR_WIDE / 2 - .1, 1.08, .24, "Plaster")
    low_wall(m, STORE, 5.4 + DOOR_WIDE / 2 + .1, STORE, BACK, 1.08, .24, "Plaster")
    frame(m, STORE, 5.4, False)
    m.add(box(.22, DOOR_WIDE, .02, .006), "Brass", (STORE, 5.4, .03))
    # East wall and the way in
    low_wall(m, EAST + .15, -.75, EAST + .15, BACK)
    low_wall(m, EAST + .15, FRONT - .3, EAST + .15, -2.7)
    e = EAST + .15
    for y in (-.75, -2.7):
        m.add(box(.34, .3, 2.6, .03), "WoodDark", (e, y, 1.3))
        m.add(box(.42, .38, .14, .03), "Wood", (e, y, .09))
    m.add(box(.4, 2.5, .3, .04), "WoodDark", (e, -1.725, 2.7))
    m.add(box(.56, 2.75, .09, .03), "Wood", (e, -1.725, 2.89))
    for y in (-.62, -2.83):
        x = e + .63
        m.add(box(.86, .07, 2.3, .015), "Wood", (x, y, 1.2))
        m.add(box(.56, .09, .85, .03), "WoodDark", (x, y, .62))
        m.add(box(.56, .08, .95, .01), "Glass", (x, y, 1.68))
        m.add(box(.56, .1, .05, .01), "Wood", (x, y, 1.68)); m.add(box(.05, .1, .95, .01), "Wood", (x, y, 1.68))
        for q in (-1, 1): m.add(ball(.045, .045, .045, 12, 8), "Brass", (x + .32, y + q * .08, 1.1))
    m.add(box(1.5, 1.4, .035, .012), "Coir", (EAST - .95, -1.72, .035))
    m.add(box(1.28, 1.18, .038, .01), "Coir", (EAST - .95, -1.72, .037), turn=True)


@model
def FrontWall(m):
    """Stands where the dining room ends until it is extended."""
    low_wall(m, WEST - .3, FRONT - .15, EAST + .3, FRONT - .15)


@model
def Extension(m):
    y0, y1 = FRONT_BIG, FRONT
    m.add(box(EAST - WEST + .8, y1 - y0 + .1, .3, .02), "Brick", (0, (y0 + y1) / 2 - .35, -.17))
    m.add(plane(EAST - WEST, y1 - y0), "WoodFloor", (0, (y0 + y1) / 2, .02))
    panels(m, y0 - .3, y1 - .15)
    low_wall(m, WEST - .3, y0 - .15, EAST + .3, y0 - .15)
    low_wall(m, EAST + .15, y0, EAST + .15, y1 - .3)


@model
def Ground(m):
    m.add(plane(150, 110), "Grass", (10, 0, -.06))
    x0, x1, y0, y1 = 12.4, 48.4, -7, 9.4  # the town square, with the coffee shop at its east end
    m.add(box(x1 - x0, y1 - y0, .3, .01), "Paving", ((x0 + x1) / 2, (y0 + y1) / 2, -.165))
    m.add(box(5.4, 40, .3, .01), "Paving", (16.1, y0 - 20, -.165))
    m.add(box(1.1, 2.4, .3, .01), "Paving", (11.8, -1.72, -.162))
    m.add(box(24, 3, .3, .01), "Paving", (x1 + 12, y0 + 1.5, -.165))  # the street that goes on past it
    m.add(box(24, .16, .32, .03), "Granite", (x1 + 12, y0 + 3, -.15))
    for x, a, b in ((x0, y0, y1), (x1, y0 + 3, y1), (13.4, y0 - 40, y0), (18.8, y0 - 40, y0)): m.add(box(.16, b - a, .32, .03), "Granite", (x, (a + b) / 2, -.15))
    for a, b in ((x0, 13.4), (18.8, x1 + 24)): m.add(box(b - a, .16, .32, .03), "Granite", ((a + b) / 2, y0, -.15))
    m.add(lathe([(2.7, 0), (2.7, .016), (.01, .016)], 64), "Granite", (23.5, -1, -.018))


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


def picture(m, x, y, art):
    """A framed picture on a wall that faces +x."""
    m.add(box(.05, 1.6, 1.25, .004), "Card", (x + .035, y, 2.05))
    for s in (-1, 1):
        m.add(box(.1, 1.78, .1, .03, 3), "WoodDark", (x + .06, y, 2.05 + s * .64), turn=True)
        m.add(box(.1, .1, 1.38, .03, 3), "WoodDark", (x + .06, y + s * .84, 2.05))
        m.add(box(.07, 1.36, .025, .008), "Brass", (x + .07, y, 2.05 + s * .485)); m.add(box(.07, .025, .98, .008), "Brass", (x + .07, y + s * .67, 2.05))
    bm = bmesh.new(); lay = bm.loops.layers.uv.new("UVMap")
    f = bm.faces.new([bm.verts.new((x + .065, y + a * .66, 2.05 + b * .475)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for l, u in zip(f.loops, ((0, .15), (1, .15), (1, .87), (0, .87))): l[lay].uv = u
    m.add(bm, art, keep_uv=True)


@model
def Pictures(m):
    picture(m, WEST, 1.1, "ArtHills")
    picture(m, WEST, -1.3, "ArtSloth")


@model
def KitchenPicture(m):
    """Stands at the wall it hangs on: the kitchen's west wall moves."""
    picture(m, 0, 5.3, "ArtFruit")


@model
def Carpet(m):
    m.add(box(18.5, 1.34, .02, .006), "Scarf", (-.6, -1.72, .032))
    m.add(plane(18.48, 1.32, (18.5 / 1.34, 1)), "Carpet", (-.6, -1.72, .0425), keep_uv=True)
    for s in (-1, 1):
        for i in range(44): m.add(box(.12, .014, .008, 0), "Card", (-.6 + s * 9.3, -1.72 - .65 + i * .0302, .028), (0, 0, random.uniform(-.25, .25)))


@model
def FairyLights(m):
    pts = [Vector((-8 + i * .19, BACK - .26, 3.12 - .3 * (1 - (((i % 14) - 7) / 7) ** 2))) for i in range(99)]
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


# ---------- Kitchen equipment ----------

@model
def Board(m):
    m.add(box(.62, .42, .04, .015, 3), "WoodLight", (0, 0, .02))
    m.add(box(.3, .035, .006, .002), "Steel", (.02, .235, .05), (0, 0, .1))
    m.add(box(.13, .035, .025, .01), "Black", (.23, .255, .05), (0, 0, .1))


@model
def Shelf(m):
    """The small wall shelf over the cookers."""
    for z in (1.75, 2.2): m.add(box(2.4, .3, .05, .012), "Wood", (0, 0, z), turn=True)
    x = -1.05
    for i, fill in enumerate(["Tomato", "Cream", "Basil", "Soup", "CheeseSlice", "Soil", "Lettuce"]):
        r, h = .09 + .02 * (i % 3), .2 + .04 * (i * 2 % 3)
        m.add(lathe([(r * .9, 0), (r, .015), (r, h * .85), (r * .8, h * .93), (r * .8, h)], 16), fill, (x, 0, 1.775))
        m.add(lathe([(r * .88, 0), (r * .9, .01), (r * .9, .04), (r * .82, .05)], 16), "Steel" if i % 2 else "WoodLight", (x, 0, 1.775 + h))
        x += .35


@model
def Rack(m):
    """Where clean plates are kept."""
    for x in (-.5, .5):
        for y in (-.24, .24): m.add(tube([(x, y, 0), (x, y, .12)], .015, 8), "Steel")
    for y in (-.24, .24): m.add(tube([(-.52, y, .12), (.52, y, .12)], .015, 8), "Steel")
    for i in range(9): m.add(tube([(-.44 + i * .11, -.24, .12), (-.44 + i * .11, .24, .12)], .008, 6), "Steel")


@model
def Sink(m):
    m.add(box(1.5, .95, .05, .02, 3), "Steel", (0, 0, .01))
    m.add(box(1.24, .7, .02, .01), "Iron", (0, -.03, .032))
    m.add(box(1.2, .66, .02, .008), "Water", (0, -.03, .038))
    for i in range(26): m.add(ball(random.uniform(.03, .07), seg=10, rings=6), "Porcelain", (random.uniform(-.5, .5), random.uniform(-.28, .2), .05))
    m.add(tube(curve([(0, .4, .02), (0, .4, .42), (0, .28, .52), (0, .12, .46), (0, .1, .38)], 5), .025, 10), "Steel")
    for s in (-1, 1): m.add(tube([(s * .16, .4, .03), (s * .16, .4, .12), (s * .22, .36, .13)], .018, 8), "Brass")


@model
def PlateStack(m):
    m.add(lathe([(.12, 0), (.2, .008), (.32, .03), (.34, .036), (.33, .04), (.2, .022), (.02, .018)], 36), "Porcelain")


# ---------- Storeroom ----------

# These are empty: the game puts a box of each food in them, at the places in Fixture.StockSpot.

@model
def StoreShelf(m):
    for x in (-1.25, 1.25):
        for y in (-.27, .27): m.add(box(.07, .07, 1.62, .01), "Wood", (x, y, .81))
    for z in (.2, .85, 1.5): m.add(box(2.6, .62, .05, .012), "WoodLight", (0, 0, z), turn=True)
    for s in (-1, 1): m.add(box(2.75, .025, .09, .005), "Wood", (0, .29, .85 + s * .3), (0, s * .22, 0), turn=True)


def open_fridge(m, w, h, trim):
    """An open fridge with four shelves, so the food can be seen."""
    m.add(box(w, .06, h, .02), "Porcelain", (0, .37, h / 2 + .06))
    for s in (-1, 1): m.add(box(.05, .8, h, .015), trim, (s * (w / 2 + .025), 0, h / 2 + .06))
    m.add(box(w + .1, .8, .07, .02), trim, (0, 0, h + .06))
    m.add(box(w + .1, .8, .14, .02), trim, (0, 0, .13))
    m.add(box(w, .7, .06, .01), "Rubber", (0, 0, .03))
    for i in range(4):
        z = .2 + i * (h - .2) / 4
        m.add(box(w, .72, .025, .006), "Porcelain", (0, 0, z))
        m.add(box(w, .02, .045, .005), "Steel", (0, -.365, z))


@model
def Fridge(m): open_fridge(m, .95, 1.8, "Porcelain")


@model
def FridgeBig(m): open_fridge(m, 1.7, 2.1, "Steel")


def open_freezer(m, w, d, h, trim):
    """A chest freezer without a lid, so the food can be seen from above."""
    for s in (-1, 1):
        m.add(box(w, .06, h - .06, .02), trim, (0, s * (d / 2 - .03), h / 2 + .03))
        m.add(box(.06, d, h - .06, .02), trim, (s * (w / 2 - .03), 0, h / 2 + .03))
        m.add(box(w + .03, .08, .05, .015), "Water", (0, s * (d / 2 - .03), h))
        m.add(box(.08, d + .03, .05, .015), "Water", (s * (w / 2 - .03), 0, h))
    m.add(box(w - .1, d - .1, .05, .005), "Porcelain", (0, 0, h - .22))
    m.add(box(w - .1, d - .1, .06, .01), "Rubber", (0, 0, .03))


@model
def Freezer(m): open_freezer(m, 1.35, .85, .85, "Porcelain")


@model
def FreezerBig(m): open_freezer(m, 2.2, .95, .95, "Steel")


def bottles(m, cols, rows, w, y=0):
    for r in range(rows):
        for c in range(cols):
            x, z = -w / 2 + w * (c + .5) / cols, .2 + r * .3
            m.add(lathe([(.055, 0), (.06, .02), (.06, .25), (.02, .33), (.02, .42)], 12), "Bottle", (x, y + .15, z), (pi / 2, 0, 0))
            m.add(lathe([(.022, 0), (.024, .06), (.01, .065)], 10), "Scarf" if (r + c) % 3 else "Gold", (x, y - .24, z), (pi / 2, 0, 0))


def wine_rack(m, cols, rows, w):
    h = rows * .3 + .15
    for s in (-1, 1): m.add(box(.06, .5, h, .01), "WoodDark", (s * (w / 2 + .03), 0, h / 2))
    for r in range(rows + 1): m.add(box(w, .5, .035, .008), "WoodDark", (0, 0, .1 + r * .3), turn=True)
    m.add(box(w + .2, .56, .05, .015), "Wood", (0, 0, h + .02), turn=True)
    bottles(m, cols, rows, w)


@model
def Wine(m): wine_rack(m, 5, 3, .9)


@model
def WineBig(m):
    wine_rack(m, 7, 3, 1.3)
    m.add(lathe([(.2, 0), (.26, .15), (.28, .3), (.26, .45), (.2, .6)], 24), "Wood", (0, 0, 1.38), (0, 0, 0))
    for z in (.1, .5): m.add(lathe([(.25, 0), (.27, .01), (.27, .05), (.25, .06)], 24), "Iron", (0, 0, 1.38 + z - .02))


@model
def Crate(m):
    """A delivery box. The game puts the food on top."""
    m.add(box(.6, .46, .03, .006), "Cardboard", (0, 0, .015))
    for s in (-1, 1):
        m.add(box(.6, .025, .3, .006), "Cardboard", (0, s * .22, .15))
        m.add(box(.025, .44, .3, .006), "Cardboard", (s * .29, 0, .15))
        m.add(box(.6, .16, .012, .003), "Cardboard", (0, s * .3, .29), (-s * .5, 0, 0))
    m.add(box(.56, .42, .02, .004), "WoodLight", (0, 0, .2))


@model
def Desk(m):
    m.add(box(.8, .55, .05, .015), "Wood", (0, 0, .95), turn=True)
    for x in (-.34, .34):
        for y in (-.21, .21): m.add(box(.06, .06, .93, .01), "WoodDark", (x, y, .465))
    m.add(box(.3, .4, .015, .005), "WoodLight", (-.18, -.02, .985), (0, 0, .15))
    m.add(box(.26, .34, .008, .002), "Card", (-.18, -.03, .996), (0, 0, .15))
    m.add(box(.22, .2, .08, .025, 3), "Enamel", (.2, .02, 1.01))
    m.add(tube(curve([(.08, .06, 1.08), (.1, .06, 1.13), (.2, .06, 1.12), (.3, .06, 1.13), (.32, .06, 1.08)], 4), .028, 10), "Enamel")


@model
def MenuBoard(m):
    for s in (-1, 1):
        lean = s * .2
        m.add(box(.78, .05, 1.2, .015), "Wood", (0, s * .17, .6), (lean, 0, 0))
        m.add(box(.64, .02, .98, .005), "Slate", (0, s * .2, .63), (lean, 0, 0))
    for i, w in enumerate((.36, .5, .42, .5, .3)): m.add(box(w, .012, .035 if i else .06, .002), "Chalk", (0, -.275 + i * .034, .98 - i * .165), (-.2, 0, 0))


@model
def SignOpen(m):
    m.add(tube([(0, 0, 0), (0, 0, 1.25)], .03, 10), "Brass"); m.add(lathe([(.2, 0), (.2, .03), (.05, .06)], 24), "Brass")
    m.add(box(.62, .05, .34, .03, 3), "Basil", (0, 0, 1.35)); m.add(box(.5, .06, .05, .01), "Chalk", (0, 0, 1.35))


@model
def SignClosed(m):
    m.add(tube([(0, 0, 0), (0, 0, 1.25)], .03, 10), "Brass"); m.add(lathe([(.2, 0), (.2, .03), (.05, .06)], 24), "Brass")
    m.add(box(.62, .05, .34, .03, 3), "Enamel", (0, 0, 1.35)); m.add(box(.5, .06, .05, .01), "Chalk", (0, 0, 1.35))


@model
def Stall(m):
    """The market stall. The awning sits at the back so the food can be seen from above."""
    m.add(box(3.6, 1, .06, .015), "Wood", (0, 0, .82), turn=True)
    m.add(box(3.5, .04, .72, .01), "Gingham", (0, -.48, .44))
    for x in (-1.72, 1.72):
        m.add(box(.08, .08, 2.36, .01), "WoodDark", (x, .5, 1.18)); m.add(box(.08, .08, .8, .01), "WoodDark", (x, -.42, .4))
    for i in range(12): m.add(box(.31, .9, .03, .006), "Scarf" if i % 2 else "Card", (-1.705 + i * .31, .55, 2.45), (.35, 0, 0))
    for i in range(4):
        x = -1.32 + i * .88
        for s in (-1, 1): m.add(box(.76, .03, .16, .006), "WoodLight", (x, s * .32, .92), turn=True); m.add(box(.03, .64, .16, .006), "WoodLight", (x + s * .37, 0, .92))


# ---------- Town square ----------

def hammer(m):
    m.add(box(.13, .13, 1.1, .03, 3), "WoodLight", (.1, 0, .5), (0, .25, 0))
    m.add(box(.62, .24, .26, .04, 3), "Steel", (.24, 0, 1.08), (0, .25, 0))


def briefcase(m):
    m.add(box(1, .3, .68, .06, 3), "Shoe", (0, 0, .36))
    m.add(box(1.02, .32, .05, .01), "Brass", (0, 0, .46))
    m.add(tube(curve([(-.18, 0, .69), (-.16, 0, .82), (.16, 0, .82), (.18, 0, .69)], 4), .03, 10), "WoodDark")


def armchair(m):
    m.add(box(.92, .8, .26, .06, 3), "Cushion", (0, 0, .3))
    m.add(box(.92, .22, .95, .08, 3), "Cushion", (0, .32, .55), (-.12, 0, 0))
    for s in (-1, 1):
        m.add(box(.2, .8, .42, .07, 3), "Cushion", (s * .45, 0, .42))
        for y in (-.3, .3): m.add(box(.08, .08, .18, .01), "WoodDark", (s * .42, y, .09))


def saucepan(m):
    m.add(lathe([(.34, 0), (.4, .04), (.4, .5), (.42, .53), (.38, .53), (.36, .5)], 32), "Enamel")
    m.add(lathe([(.41, .52), (.36, .6), (.1, .66), (.01, .67)], 32), "Steel")
    m.add(ball(.07, .07, .05, 12, 8), "WoodDark", (0, 0, .71))
    for s in (-1, 1): m.add(tube(curve([(s * .39, -.12, .36), (s * .53, -.09, .38), (s * .53, .09, .38), (s * .39, .12, .36)], 4), .025, 8), "Steel")


def megaphone(m):
    """Lies side-on with its dark mouth turned a little to the front, so it reads from above."""
    at, turn = (-.4, .25, .42), (0, pi / 2 - .25, -.6)
    m.add(lathe([(.1, 0), (.12, .28), (.2, .5), (.44, .95), (.46, .98), (.42, .96), (.1, .5)], 28), "Scarf", at, turn)
    m.add(lathe([(.45, .93), (.485, .95), (.485, 1.02), (.45, 1.04)], 28), "Card", at, turn)
    m.add(lathe([(.4, 1.0), (.4, 1.05), (.01, 1.052)], 28), "Black", at, turn)
    m.add(lathe([(.09, -.08), (.13, -.06), (.13, .03), (.1, .05)], 20), "Card", at, turn)
    m.add(box(.12, .08, .42, .03, 3), "Black", (-.16, .09, .24), (0, 0, -.6))


def put(m, thing, x, y, z, size):
    """Adds a smaller or bigger copy of something."""
    old = m.offset
    m.offset = old @ Matrix.Translation((x, y, z)) @ Matrix.Scale(size, 4)
    thing(m)
    m.offset = old


def shop(m, wall, trim, roof, stripe, thing):
    """A little shop. Its front is at y = 0; Unity writes the name on the board."""
    m.add(box(3.74, 4.04, .16, .02), "Granite", (0, 2, .06))
    m.add(box(3.6, 4, 3.2, .02), wall, (0, 2, 1.6))
    for i in range(4): m.add(box(3.56, 3.5 - i * .95, .36, 0), wall, (0, 2, 3.34 + i * .32))
    for s in (-1, 1):
        m.add(box(.14, .12, 3.1, .02), trim, (s * 1.76, -.02, 1.6))
        m.add(box(4, 2.6, .12, .03), roof, (0, 2 + s * 1.12, 3.86), (-s * .55, 0, 0))
        # Windows
        m.add(box(1.02, .1, 1.3, .02), trim, (s * 1.12, -.02, 1.32))
        m.add(box(.86, .12, 1.14, .01), "Glass", (s * 1.12, -.02, 1.32))
        m.add(box(.05, .15, 1.14, .01), trim, (s * 1.12, -.02, 1.32))
        m.add(box(1.14, .24, .08, .02), "Granite", (s * 1.12, -.08, .64))
    m.add(box(4.02, .24, .12, .04), trim, (0, 2, 4.56))
    m.add(box(1.08, .1, 2.2, .02), trim, (0, -.02, 1.14))
    m.add(box(.9, .12, 2.06, .02), "WoodDark", (0, -.03, 1.1))
    m.add(box(.62, .14, 1.05, .01), "Glass", (0, -.03, 1.45))
    m.add(ball(.05, .05, .05, 12, 8), "Brass", (.34, -.13, 1.05))
    m.add(box(1.1, .5, .06, .02), "Granite", (0, -.22, .03))
    for i in range(12): m.add(box(.3, .6, .03, .005), stripe if i % 2 else "Card", (-1.65 + i * .3, -.28, 2.3), (.4, 0, 0))
    m.add(box(3.5, .1, .66, .03), trim, (0, -.16, 2.82), (-.35, 0, 0))
    put(m, thing, 0, 2, 4.56, 1.25)


@model
def ShopBuilder(m):
    shop(m, "Brick", "WoodLight", "Slate", "BulbOrange", hammer)
    for z in range(4):
        for i in range(3 if z < 3 else 2): m.add(box(.24, .44, .11, .01), "Firebrick", (1.12 + i * .26, -.4, .06 + z * .12))
    for x in (-1.5, -1.05):
        m.add(box(.34, .34, .04, .01), "Rubber", (x, -.45, .02))
        m.add(lathe([(.14, .03), (.1, .2), (.03, .5), (.01, .51)], 20), "BulbOrange", (x, -.45, 0))
        m.add(lathe([(.106, .19), (.08, .3), (.078, .3)], 20), "Card", (x, -.45, 0))


@model
def ShopAgency(m):
    shop(m, "Plaster", "Vest", "Slate", "Shirt", briefcase)
    for x in (.85, 1.6): m.add(box(.07, .07, 1.35, .01), "WoodDark", (x, -.42, .67))
    m.add(box(.9, .06, .72, .015), "Cardboard", (1.22, -.44, 1.0))
    for i in range(5): m.add(box(.2, .02, .26, .002), "Card" if i % 2 else "White", (.95 + i % 3 * .27, -.48, 1.16 - i // 3 * .32), (0, random.uniform(-.12, .12), 0))
    put(m, briefcase, -1.3, -.42, 0, .5)


@model
def ShopFurniture(m):
    shop(m, "Plaster", "WoodDark", "Terracotta", "Cushion", armchair)
    put(m, armchair, -1.25, -.5, 0, .8)
    m.add(lathe([(.16, 0), (.16, .03), (.02, .05), (.02, 1.15), (.01, 1.16)], 16), "Brass", (1.3, -.42, 0))
    m.add(lathe([(.24, 1.02), (.14, 1.36), (.13, 1.36)], 24), "BulbYellow", (1.3, -.42, 0))


@model
def ShopKitchen(m):
    shop(m, "WallTile", "Cabinet", "Terracotta", "Scarf", saucepan)
    m.add(box(.9, .5, .4, .02), "WoodLight", (1.25, -.42, .2))
    put(m, saucepan, 1.05, -.42, .4, .5)
    put(m, saucepan, 1.45, -.42, .4, .42)
    put(m, saucepan, -1.3, -.42, 0, .75)


@model
def ShopAdverts(m):
    shop(m, "Plaster", "Scarf", "Slate", "BulbYellow", megaphone)
    for s in (-1, 1): m.add(box(.8, .04, 1.05, .01), "WoodDark", (1.25, -.42 + s * .14, .52), (-s * .22, 0, 0))
    m.add(box(.68, .02, .9, .005), "BulbYellow", (1.25, -.585, .53), (.22, 0, 0))
    put(m, megaphone, -1.3, -.42, 0, .7)


def shirt_on_hanger(m):
    m.add(box(.62, .2, .62, .06, 3), "Cushion", (0, 0, .36))
    for s in (-1, 1): m.add(box(.3, .19, .22, .05, 3), "Cushion", (s * .4, 0, .56), (0, s * .6, 0))
    for i in range(3): m.add(box(.63, .21, .05, .01), "Card", (0, 0, .2 + i * .14))
    m.add(tube(curve([(0, 0, .66), (0, 0, .78), (.06, 0, .84), (.05, 0, .92), (-.03, 0, .93)], 4), .018, 8), "Steel")


def tailor_dummy(m, mat, sash):
    m.add(lathe([(.17, 0), (.17, .03), (.025, .05), (.025, .5), (.01, .5)], 20), "WoodDark")
    m.add(lathe([(.15, .48), (.19, .52), (.2, .64), (.16, .8), (.2, 1.0), (.19, 1.1), (.08, 1.18), (.06, 1.27), (.01, 1.28)], 28, sy=.72), mat)
    m.add(ball(.045, .045, .05, 12, 8), "Brass", (0, 0, 1.31))
    m.add(lathe([(.175, .77), (.18, .8), (.175, .84)], 28, sy=.76), sash)


@model
def ShopClothes(m):
    shop(m, "Plaster", "Cabinet", "Terracotta", "Cushion", shirt_on_hanger)
    put(m, lambda q: tailor_dummy(q, "Shirt", "Scarf"), -1.3, -.45, 0, 1)
    put(m, lambda q: tailor_dummy(q, "Knit", "Vest"), 1.3, -.45, 0, 1)


# ---------- Tools ----------
# Held in the right hand: the grip is at the middle and the tool points forwards (-y). The number is its level.

def knife(m, level):
    size = (.2, .25, .3, .33)[level]
    grip = ("WoodLight", "Black", "WoodDark", "Scarf")[level]
    m.add(box(.026, .13, .034, .01, 3), grip, (0, .045, 0))
    for y in (.015, .08): m.add(box(.03, .01, .01, .002), "Gold" if level == 3 else "Brass", (0, y, 0))
    if level: m.add(box(.032, .018, .046, .005), "Gold" if level == 3 else "Steel", (0, -.028, 0))
    deep = (.04, .05, .066, .072)[level]
    top, low = .016, .016 - deep
    side = [(-.03, top), (-.03, low), (-.03 - size * .7, low), (-.03 - size * .9, low + deep * .35), (-.03 - size, top - .004)]
    m.add(skin_rings([[Vector((x, y, z)) for y, z in side] for x in (-.004, .004)]), "Iron" if level == 0 else "Steel")


def sponge(m, level):
    if level == 0:
        m.add(box(.1, .15, .045, .012, 3), "BulbYellow", (0, -.06, 0))
        m.add(box(.1, .15, .014, .004), "Basil", (0, -.06, -.028))
        return
    grip = ("", "WoodLight", "Cabinet", "Scarf")[level]
    m.add(tube([(0, .1, .02), (0, 0, .02), (0, -.1, .0)], [.016, .019, .016], 12), grip)
    if level < 3:
        wide = .05 + .012 * level
        m.add(box(wide, .13, .024, .006), grip, (0, -.15, -.005))
        for i in range(5):
            for j in range(3): m.add(box(.011, .016, .04, .002), "Card" if level == 1 else "Water", ((j - 1) * wide * .32, -.1 - i * .025, -.035))
    else:
        m.add(lathe([(.03, 0), (.075, .02), (.075, .04), (.02, .06)], 24), "Steel", (0, -.15, -.015))
        for i in range(16): m.add(box(.013, .013, .04, .002), "BulbYellow", (cos(i * pi / 8) * .058, -.15 + sin(i * pi / 8) * .058, -.03))
        m.add(ball(.014, .014, .014, 10, 6), "Gold", (0, -.03, .042))


def gloves(m, level):
    mat, cuff = (("Cardboard", "Coir"), ("Cushion", "Card"), ("Scarf", "Card"), ("Steel", "Gold"))[level]
    for s in (-1, 1):
        x = s * .08
        m.add(blob([((x, -.09, 0), (.055, .085, .024)), ((x, -.02, 0), (.05, .06, .026)), ((x - s * .055, -.05, 0), (.022, .05, .02), (0, 0, s * .6))], .007, 3, 700), mat)
        m.add(tube([(x, .02, 0), (x, .085, 0)], [.05, .056], 18, squash=.6), cuff)


for tool in (knife, sponge, gloves):
    for level in range(4):
        def make(m, tool=tool, level=level): tool(m, level)
        make.__name__ = tool.__name__.capitalize() + str(level)
        model(make)


@model
def Fountain(m):
    m.add(lathe([(1.5, 0), (1.55, .08), (1.46, .16), (1.46, .4), (1.56, .46), (1.56, .52), (1.3, .52), (1.28, .3), (.01, .3)], 48), "Marble")
    m.add(lathe([(1.3, .4), (.01, .41)], 48), "Water")
    m.add(lathe([(.34, .3), (.3, .5), (.14, .62), (.12, 1.1), (.2, 1.2), (.66, 1.36), (.7, 1.42), (.62, 1.42), (.1, 1.3)], 36), "Marble")
    m.add(lathe([(.62, 1.4), (.01, 1.41)], 36), "Water")
    m.add(lathe([(.08, 1.35), (.06, 1.6), (.11, 1.66), (.01, 1.76)], 20), "Marble")
    for i in range(8):
        a = i * pi / 4
        m.add(tube(curve([(cos(a) * r, sin(a) * r, z) for r, z in ((.66, 1.42), (.82, 1.36), (.95, 1), (1, .42))], 4), .022, 8), "Water")


@model
def Bench(m):
    for i in range(3): m.add(box(1.7, .13, .05, .012), "WoodLight", (0, -.16 + i * .16, .46), turn=True)
    for i in range(2): m.add(box(1.7, .05, .14, .012), "WoodLight", (0, .26 + i * .03, .66 + i * .19), (-.15, 0, 0), turn=True)
    for s in (-1, 1):
        m.add(box(.06, .5, .06, .01), "Iron", (s * .7, 0, .41))
        for y in (-.2, .22): m.add(box(.06, .06, .42, .01), "Iron", (s * .7, y, .21))
        m.add(box(.06, .05, .5, .01), "Iron", (s * .7, .29, .68), (-.15, 0, 0))


@model
def Lamp(m):
    m.add(lathe([(.18, 0), (.18, .08), (.1, .16), (.06, .3), (.05, 2.5), (.09, 2.56), (.12, 2.6)], 16), "Iron")
    m.add(ball(.2, .2, .22, 18, 12), "BulbYellow", (0, 0, 2.8))
    m.add(lathe([(.2, 2.94), (.1, 3.04), (.02, 3.12), (.01, 3.13)], 16), "Iron")


@model
def FlowerBox(m):
    m.add(box(1.5, .5, .42, .03), "Terracotta", (0, 0, .21))
    m.add(box(1.38, .38, .04, .005), "Soil", (0, 0, .42))
    for _ in range(26):
        x, y, h = random.uniform(-.62, .62), random.uniform(-.14, .14), random.uniform(.5, .66)
        m.add(ball(.11, .11, .09, 8, 6), "Foliage", (x, y, h - .08))
        m.add(ball(.05, .05, .035, 8, 5), random.choice(("Berry", "BulbYellow", "Card", "BulbOrange")), (x + random.uniform(-.06, .06), y - .05, h + .02))


@model
def SushiBelt(m):
    m.add(box(5, .42, .12, .03, 3), "Steel", (0, 0, .92))
    m.add(box(4.9, .3, .02, .005), "Rubber", (0, 0, .985))
    for i in range(24): m.add(box(.012, .3, .01, 0), "Steel", (-2.35 + i * .204, 0, .996))
    for x in (-2.2, 0, 2.2): m.add(box(.08, .2, .88, .01), "Steel", (x, .05, .44))


@model
def Spill(m):
    for r, x, y in ((.3, 0, 0), (.17, .3, .1), (.14, -.25, .2), (.1, .1, -.32), (.06, -.4, -.05)):
        m.add(lathe([(r, 0), (r * .92, .012), (.01, .016)], 24, lambda a, q, z, r=r: (q * (1 + .12 * sin(a * 3 + r * 40)), z)), "Spill", (x, y, .025))


# ---------- Ingredients: whole, then prepared ----------

def bits(m, mat, n, size, spread, tall=.05):
    for _ in range(n):
        a, r = random.uniform(0, 2 * pi), spread * random.random() ** .5
        m.add(box(size[0] * random.uniform(.7, 1.2), size[1] * random.uniform(.7, 1.2), size[2], .004, 1), mat, (cos(a) * r, sin(a) * r, .015 + tall * random.random() * (1.2 - r / spread)), (random.uniform(-.4, .4), random.uniform(-.4, .4), random.uniform(0, pi)))


@model
def BunRaw(m):
    m.add(lathe([(.15, 0), (.17, .02), (.175, .05), (.16, .065)], 28), "Bun")
    m.add(lathe([(.17, .07), (.178, .09), (.16, .14), (.11, .18), (.04, .195), (.01, .197)], 28), "Bun")
    for _ in range(26):
        a, r = random.uniform(0, 2 * pi), random.uniform(.01, .12)
        m.add(ball(.009, .006, .004, 6, 4), "Sesame", (cos(a) * r, sin(a) * r, .196 - r * r * 2.6), (0, 0, a))


@model
def MeatRaw(m): m.add(lathe([(.13, 0), (.155, .015), (.16, .035), (.145, .055), (.01, .06)], 30, lambda a, r, z: (r * (1 + .02 * sin(a * 7)), z)), "MeatRaw")


@model
def MeatCooked(m): m.add(lathe([(.125, 0), (.15, .015), (.155, .04), (.14, .06), (.01, .066)], 30, lambda a, r, z: (r * (1 + .025 * sin(a * 7)), z)), "Patty")


@model
def LettuceRaw(m):
    m.add(ball(.13, .13, .12, 20, 12), "Lettuce", (0, 0, .12))
    for i in range(9):
        a = i * 2.4
        m.add(lathe([(.01, 0), (.09, .02), (.14, .07), (.155, .13)], 18, lambda t, r, z: (r * (1 + .1 * sin(t * 8)), z)), "Lettuce" if i % 3 else "Basil", (cos(a) * .035, sin(a) * .035, .01 + i * .003), (sin(a) * -.4, cos(a) * .4, 0))


@model
def LettuceChopped(m): bits(m, "Lettuce", 34, (.09, .05, .008), .14)


@model
def TomatoRaw(m):
    m.add(lathe([(.02, .012), (.08, .004), (.12, .05), (.125, .1), (.1, .16), (.04, .185), (.01, .175)], 26, lambda a, r, z: (r * (1 + .025 * sin(a * 5)), z)), "Tomato")
    for i in range(5): m.add(box(.07, .018, .006, .002), "Basil", (cos(i * 1.257) * .035, sin(i * 1.257) * .035, .185), (0, .2, i * 1.257))


@model
def TomatoChopped(m):
    for i in range(6): m.add(lathe([(.075, 0), (.08, .008), (.075, .018), (.06, .015), (.01, .015)], 20), "Tomato", (cos(i * 1.05) * .075, sin(i * 1.05) * .075, .012 + i * .008), (.25, .1, i))


@model
def OnionRaw(m): m.add(lathe([(.02, 0), (.08, .02), (.115, .08), (.09, .14), (.03, .18), (.015, .22)], 24), "Onion")


@model
def OnionChopped(m):
    for i in range(8): m.add(tube([(cos(t) * .06, sin(t) * .06, 0) for t in (j / 14 * 2 * pi for j in range(15))], .01, 6), "OnionInside" if i % 2 else "Onion", (cos(i * .8) * .07, sin(i * .8) * .07, .015 + .008 * i), (.2, .2, 0))


@model
def DoughRaw(m): m.add(lathe([(.1, 0), (.17, .02), (.18, .06), (.14, .12), (.06, .145), (.01, .15)], 28), "Dough")


@model
def PizzaBase(m):
    m.add(lathe([(.29, 0), (.32, .012), (.325, .03), (.3, .045), (.27, .03), (.01, .025)], 40), "Dough")


@model
def CheeseRaw(m):
    bm = bmesh.new()
    pts = [(-.15, -.1), (.17, 0), (-.15, .1)]
    lo, hi = [[bm.verts.new((x, y, z)) for x, y in pts] for z in (0, .13)]
    bm.faces.new(hi); bm.faces.new(lo[::-1])
    for i in range(3): bm.faces.new((lo[i], lo[(i + 1) % 3], hi[(i + 1) % 3], hi[i]))
    m.add(bm, "CheeseSlice")
    for x, y, z, r in ((-.02, -.055, .07, .022), (.05, -.035, .04, .015), (-.09, -.08, .08, .018), (-.06, .0, .13, .02)): m.add(ball(r, seg=10, rings=6), "Bun", (x, y, z))


@model
def CheeseChopped(m): bits(m, "CheeseSlice", 40, (.075, .012, .01), .13)


@model
def RiceRaw(m):
    m.add(lathe([(.1, 0), (.14, .03), (.14, .16), (.1, .21), (.05, .22), (.08, .27)], 20), "Card")
    m.add(box(.1, .01, .08, .003), "Basil", (0, -.138, .1))


@model
def RiceCooked(m): m.add(lathe([(.13, 0), (.15, .02), (.13, .07), (.07, .1), (.01, .11)], 24, lambda a, r, z: (r * (1 + .04 * sin(a * 9)), z)), "Rice")


@model
def FishRaw(m):
    m.add(ball(.2, .035, .075, 20, 12), "FishSkin", (0, 0, .05), (pi / 2 * .8, 0, 0))
    for s in (-1, 1): m.add(box(.11, .012, .05, .004), "FishSkin", (.21, s * .03, .045), (pi / 2 * .8, 0, s * .5))
    m.add(ball(.012, seg=8, rings=6), "Pupil", (-.14, -.02, .085))


@model
def FishChopped(m):
    for i in range(6): m.add(box(.11, .05, .018, .007), "Salmon", ((i % 3 - 1) * .085, (i // 3 - .5) * .1, .015 + (i % 2) * .008), (.12, 0, .3))


@model
def IceCreamRaw(m):
    m.add(lathe([(.1, 0), (.12, .14), (.125, .145), (.115, .15), (.01, .15)], 26), "Card")
    m.add(lathe([(.105, .15), (.09, .18), (.04, .2), (.01, .2)], 22, lambda a, r, z: (r * (1 + .05 * sin(a * 6)), z)), "IceCream")


@model
def BerriesRaw(m):
    for i in range(14):
        a, r = i * 2.4, .11 * (i / 14) ** .5
        m.add(ball(.034, .034, .038, 12, 8), "Berry" if i % 3 else "Onion", (cos(a) * r, sin(a) * r, .035 + .05 * (1 - r / .11)))
    m.add(box(.06, .025, .005, .002), "Basil", (0, 0, .13), (.2, .3, 0))


@model
def Salad(m):
    plate(m)
    m.offset = Matrix.Translation((0, 0, .03)) @ Matrix.Scale(1.5, 4)
    bits(m, "Lettuce", 60, (.1, .06, .008), .15, .09); bits(m, "Basil", 14, (.06, .03, .006), .14, .1)
    for i in range(6): m.add(lathe([(.045, 0), (.05, .008), (.045, .016), (.01, .014)], 16), "Tomato", (cos(i * 1.05) * .1, sin(i * 1.05) * .1, .085), (.35 * sin(i * 1.05), -.35 * cos(i * 1.05), 0))
    bits(m, "CheeseSlice", 10, (.03, .03, .03), .09, .1)


@model
def Sushi(m):
    plate(m)
    for i in range(4):
        x = -.18 + i * .12
        m.add(ball(.05, .09, .04, 14, 8), "Rice", (x, .08, .07)); m.add(box(.085, .19, .028, .013, 3), "Salmon", (x, .08, .115), (0, .06, 0))
    for i in range(3):
        x = -.15 + i * .15
        m.add(lathe([(.062, 0), (.065, .005), (.065, .08), (.06, .085)], 20), "Nori", (x, -.12, .035)); m.add(lathe([(.055, .08), (.054, .09), (.01, .092)], 18), "Rice", (x, -.12, .035)); m.add(ball(.022, seg=10, rings=6), "Salmon", (x, -.12, .125))


@model
def Sundae(m):
    m.add(lathe([(.13, 0), (.14, .012), (.03, .03), (.025, .1), (.12, .16), (.19, .28), (.2, .29), (.17, .28), (.02, .17)], 32), "Glass")
    for x, y, z, mat in ((-.07, -.03, .3, "IceCream"), (.08, -.02, .3, "Cream"), (0, .08, .32, "IceCream"), (0, 0, .41, "Cream")): m.add(ball(.1, .1, .095, 18, 12), mat, (x, y, z))
    for i in range(6): m.add(ball(.034, seg=12, rings=8), "Berry", (cos(i) * .1, sin(i) * .1 - .02, .4))
    m.add(ball(.04, seg=12, rings=8), "Berry", (0, 0, .52))


# ---------- Coffee shop ----------
# Placed at CafeX in Restaurant.cs, which uses the same numbers for the walls.

CAFE, CAFE_FRONT, CAFE_BACK = 4.9, -3.9, 5.4  # half its width, front wall, back wall
CAFE_DOOR = 1.25


def cafe_shell(m, floor, wall, trim):
    wide, deep, mid = CAFE * 2, CAFE_BACK - CAFE_FRONT, (CAFE_BACK + CAFE_FRONT) / 2
    m.add(box(wide + .7, deep + .7, .3, .02), "Brick", (0, mid, -.165))
    m.add(plane(wide, deep), floor, (0, mid, .02))
    m.add(box(wide + .6, .3, 3.4, .01), wall, (0, CAFE_BACK + .15, 1.7))
    m.add(box(wide + .7, .46, .1, .025), trim, (0, CAFE_BACK + .15, 3.43), turn=True)
    m.add(box(wide, .08, .16, .02), trim, (0, CAFE_BACK - .04, .1), turn=True)
    for s in (-1, 1): low_wall(m, s * (CAFE + .15), CAFE_FRONT - .3, s * (CAFE + .15), CAFE_BACK)
    gap = DOOR_WIDE / 2 + .1
    low_wall(m, -CAFE - .3, CAFE_FRONT - .15, CAFE_DOOR - gap, CAFE_FRONT - .15)
    low_wall(m, CAFE_DOOR + gap, CAFE_FRONT - .15, CAFE + .3, CAFE_FRONT - .15)
    for s in (-1, 1): m.add(box(.16, .34, 2.05, .02), trim, (CAFE_DOOR + s * (DOOR_WIDE / 2 + .06), CAFE_FRONT - .15, 1.02))
    m.add(box(DOOR_WIDE + .44, .36, .14, .03), trim, (CAFE_DOOR, CAFE_FRONT - .15, 2.12), turn=True)


@model
def CafeOld(m):
    """Before it is bought: boarded up, dusty and overgrown."""
    cafe_shell(m, "WoodOld", "PlasterOld", "WoodOld")
    # Planks nailed over the doorway and a gap in the back wall
    for z, r in ((.5, .12), (1, -.16), (1.5, .08)): m.add(box(2.1, .05, .22, .01), "WoodLight", (CAFE_DOOR, CAFE_FRONT - .35, z), (0, r, 0), turn=True)
    m.add(box(1.9, .06, 1.3, .01), "Char", (-2.6, CAFE_BACK - .02, 1.75))
    for x, r in ((-3.1, .1), (-2.5, -.08), (-2.05, .14)): m.add(box(.26, .06, 1.7, .01), "WoodOld", (x, CAFE_BACK - .07, 1.75), (0, r, 0))
    # Fallen plaster shows the bricks
    for x, z, w, h in ((1.3, .7, 1.5, .9), (1.9, 1.1, .9, .7), (4.1, 2.5, 1, .8), (-.5, 2.9, .9, .5)): m.add(box(w, .04, h, .01), "Brick", (x, CAFE_BACK - .012, z))
    for _ in range(46):
        x = random.uniform(.4, 4.4)
        m.add(box(random.uniform(.06, .22), random.uniform(.06, .2), .05, .01, 1), random.choice(("PlasterOld", "Brick")), (x, CAFE_BACK - .2 - random.random() ** 2 * 1.6, .05), (random.uniform(-.3, .3), 0, random.uniform(0, 3)))
    # The old counter has lost a door and its top has slipped
    m.add(box(3, .8, .85, .01), "WoodOld", (-2.6, 3.9, .44), turn=True)
    m.add(box(3.3, 1, .07, .015), "WoodOld", (-2.5, 3.85, .93), (0, .05, .04), turn=True)
    m.add(box(.62, .02, .56, .005), "Char", (-3.2, 3.49, .45)); m.add(box(.6, .04, .56, .01), "WoodOld", (-3.1, 2.9, .05), (pi / 2, 0, .4))
    # Tables on their sides, a heap under a dust sheet, old crates
    for x, y, r in ((-2.6, .4, .5), (2.9, 1.4, 2.4)):
        m.add(lathe([(.7, 0), (.72, .02), (.7, .05)], 32), "WoodOld", (x, y, .7), (pi / 2 - .12, 0, r))
        m.add(tube([(0, 0, 0), (0, 0, .7)], .05, 10), "Iron", (x, y, .7), (pi / 2 - .12, 0, r))
    drape = lambda a, r, z: (r * (1 + .1 * sin(a * 3) + (.05 * sin(a * 11) if z < .5 else 0)), z)
    m.add(lathe([(1.02, .02), (.94, .2), (.86, .5), (.72, .86), (.4, 1.02), (.01, 1.1)], 72, drape, sy=.8), "White", (-3.3, -2.2, 0))
    for x, y, z, r in ((3.9, -2.6, .3, .2), (3.2, -2.9, .25, -.3), (3.8, -2.6, .82, .6)):
        for s in (-1, 1): m.add(box(.62, .04, .5, .01), "WoodOld", (x - sin(r) * s * .29, y + cos(r) * s * .29, z), (0, 0, r), turn=True)
        for s in (-1, 1): m.add(box(.04, .56, .5, .01), "WoodOld", (x + cos(r) * s * .3, y + sin(r) * s * .3, z), (0, 0, r))
    # Weeds along the walls and through the floor
    for i in range(34):
        x, y = random.choice(((random.uniform(-4.8, 4.8), CAFE_FRONT + random.uniform(-.65, .3)), (random.choice((-4.7, 4.7)), random.uniform(-3.6, 5)), (random.uniform(-1.6, 1.2), random.uniform(-1.4, .4))))
        if abs(x - CAFE_DOOR) < .9 and y < CAFE_FRONT: continue
        for _ in range(5):
            a, h = random.uniform(0, 2 * pi), random.uniform(.18, .5)
            m.add(tube([(0, 0, 0), (cos(a) * .06, sin(a) * .06, h * .6), (cos(a) * .17, sin(a) * .17, h)], [.022, .018, .003], 4), "Foliage" if i % 3 else "FoliageDark", (x, y, .01))


@model
def CafeNew(m):
    cafe_shell(m, "WoodFloor", "Mint", "Wood")
    w = CAFE * 2
    m.add(box(w, .05, 1.1, .005), "Cabinet", (0, CAFE_BACK - .015, .7)); m.add(box(w, .1, .07, .015), "Wood", (0, CAFE_BACK - .03, 1.28), turn=True)
    m.add(box(w, .12, .1, .03), "Wood", (0, CAFE_BACK - .05, 3.33), turn=True)
    # What there is to drink, chalked up over the machines
    m.add(box(2.7, .06, 1.15, .015), "Wood", (-2.2, CAFE_BACK - .03, 2.2), turn=True); m.add(box(2.54, .07, .99, .005), "Slate", (-2.2, CAFE_BACK - .035, 2.2))
    for c in range(2):
        for i, s in enumerate((.5, .8, .66, .74)): m.add(box(s, .012, .07 if i == 0 else .035, .002), "Chalk", (-2.8 + c * 1.2, CAFE_BACK - .075, 2.52 - i * .2))
    # Two shelves of cups
    for z in (2, 2.55):
        m.add(box(2.2, .3, .05, .012), "WoodLight", (2.4, CAFE_BACK - .16, z), turn=True)
        for i in range(7): m.add(lathe([(.055, 0), (.075, .02), (.085, .15), (.078, .15), (.06, .03)], 16), ("Porcelain", "Cushion", "Scarf")[(i + int(z)) % 3], (1.5 + i * .3, CAFE_BACK - .17, z + .025))
    # Lamps that hang from a rail
    m.add(tube([(-4.6, CAFE_BACK - .5, 3.3), (4.6, CAFE_BACK - .5, 3.3)], .025, 8), "Brass")
    for x in (-4, -.4, 4.2):
        m.add(tube([(x, CAFE_BACK - .5, 3.3), (x, CAFE_BACK - .5, 3)], .01, 6), "Cable")
        m.add(lathe([(.2, 2.72), (.14, 2.9), (.04, 3.0), (.01, 3.0)], 24), "Enamel", (x, CAFE_BACK - .5, 0)); m.add(ball(.09, seg=14, rings=8), "BulbYellow", (x, CAFE_BACK - .5, 2.73))
    m.add(box(1.5, 1, .035, .012), "Coir", (CAFE_DOOR, CAFE_FRONT + .6, .035))


@model
def CafeSign(m):
    """The board on the back wall. Unity writes the name on it."""
    m.add(box(3.6, .12, .66, .03), "WoodDark", (0, 0, 0), (-.35, 0, 0)); m.add(box(3.4, .13, .5, .02), "Enamel", (0, -.01, 0), (-.35, 0, 0))


@model
def ForSale(m):
    for x in (-.5, .5): m.add(box(.09, .09, 1.5, .01), "WoodDark", (x, .05, .75))
    m.add(box(1.36, .07, .74, .02), "Card", (0, -.02, 1.25), (-.2, 0, 0)); m.add(box(1.42, .05, .8, .02), "Enamel", (0, .015, 1.25), (-.2, 0, 0))


@model
def CafeTable(m):
    m.add(lathe([(.34, .02), (.35, .04), (.32, .06), (.07, .1), (.045, .2), (.045, .68), (.12, .74), (.2, .755)], 28), "Iron")
    m.add(lathe([(.6, .755), (.63, .765), (.63, .8), (.61, .81), (.01, .81)], 48), "Marble")
    m.add(lathe([(.636, .762), (.642, .768), (.642, .792), (.636, .798)], 48, open_ends=True), "Brass")
    m.add(lathe([(.045, 0), (.05, .01), (.04, .1), (.03, .1)], 14), "Porcelain", (-.33, .2, .81))
    for i in range(5): m.add(box(.012, .03, .09, .002, 1), "Card" if i % 2 else "Scarf", (-.35 + i * .01, .2, .93), (random.uniform(-.2, .2), random.uniform(-.2, .2), 0))


@model
def Espresso(m):
    """A coffee machine with two groups. Cups stand in front of it."""
    m.add(box(1.3, .62, .1, .02), "Iron", (0, .1, .09))
    for x in (-.55, .55):
        for y in (-.1, .3): m.add(lathe([(.04, 0), (.04, .05), (.01, .05)], 12), "Rubber", (x, y, 0))
    m.add(box(1.24, .4, .62, .05, 3), "Enamel", (0, .2, .44)); m.add(box(1.3, .62, .2, .05, 3), "Steel", (0, .08, .72))
    m.add(box(1.0, .015, .12, .01), "Black", (0, -.235, .73))
    for i in range(4): m.add(ball(.026, .02, .026, 10, 6), "BulbGreen" if i < 2 else "BulbOrange", (-.36 + i * .1, -.245, .73))
    m.add(lathe([(.055, 0), (.06, .02), (.01, .021)], 20), "Card", (.33, -.235, .73), (pi / 2, 0, 0))
    for x in (-.3, .3):
        m.add(lathe([(.07, .5), (.085, .53), (.085, .62), (.06, .64)], 20), "Steel", (x, -.08, 0))
        m.add(tube([(x, -.12, .53), (x, -.36, .5)], [.02, .03], 10), "Black"); m.add(tube([(x, -.08, .5), (x, -.08, .43)], .016, 8), "Steel")
    m.add(box(1.1, .3, .02, .005), "Steel", (0, -.07, .15))
    for i in range(12): m.add(box(.02, .28, .012, 0), "Iron", (-.5 + i * .091, -.07, .163))
    m.add(tube(curve([(.6, -.12, .62), (.66, -.2, .56), (.64, -.24, .3)], 4), .014, 8), "Steel")
    m.add(tube([(-.6, .3, .92), (.6, .3, .92), (.6, -.14, .92), (-.6, -.14, .92), (-.6, .3, .92)], .012, 8), "Brass")
    for i in range(10): m.add(lathe([(.05, 0), (.066, .015), (.072, .1), (.064, .1), (.05, .02)], 14), "Porcelain", (-.48 + i % 5 * .24, .2 - i // 5 * .2, .82))


def paper_cup(m, h, sleeve):
    m.add(lathe([(.085, 0), (.09, .005), (.125, h), (.132, h + .006), (.125, h + .012), (.117, h), (.112, h - .035)], 32, open_ends=True), "Card")
    m.add(lathe([(.084, .003), (.01, .003)], 24), "Card")
    a, b = .3 * h, .74 * h
    r = lambda z: .09 + .035 * z / h + .004
    m.add(lathe([(r(a) - .003, a), (r(a), a + .004), (r(b), b - .004), (r(b) - .003, b)], 32, open_ends=True), sleeve)


@model
def Coffee(m):
    paper_cup(m, .27, "Cardboard")
    m.add(lathe([(.114, .238), (.01, .238)], 32), "Coffee")


@model
def Latte(m):
    paper_cup(m, .34, "Cushion")
    m.add(lathe([(.118, .325), (.1, .345), (.01, .355)], 32), "Cream")
    m.add(lathe([(.075, .347), (.07, .354), (.01, .358)], 24), "Bun")
    for s in (-1, 1): m.add(ball(.027, .034, .008, 12, 6), "Cream", (s * .018, .01, .357), (0, 0, s * .5))
    m.add(ball(.014, .03, .008, 10, 6), "Cream", (0, -.018, .357))


def cake_slice(m, size):
    """A wedge of layer cake with its point to the front."""
    def wedge(r, z0, z1, grow=0):
        half = .42
        pts = [(0, -.5 * r - grow)] + [(sin(a) * (r + grow), -.5 * r + cos(a) * (r + grow)) for a in (half + grow - (half + grow) * 2 * i / 10 for i in range(11))]
        return skin_rings([[Vector((x * size, y * size, z * size)) for x, y in pts] for z in (z0, z1)])
    for i in range(3): m.add(wedge(.42, .0 + i * .085, .065 + i * .085), "Sponge")
    for i in range(2): m.add(wedge(.425, .065 + i * .085, .085 + i * .085), "Berry" if i else "Cream")
    m.add(wedge(.43, .235, .27, .008), "Cream")
    m.add(ball(.05 * size, seg=14, rings=8), "Berry", (0, .1 * size, .3 * size))


@model
def Cake(m):
    m.add(lathe([(.27, 0), (.29, .006), (.3, .02), (.28, .018), (.01, .012)], 40, lambda a, r, z: (r * (1 + .018 * sin(a * 20)) if r > .25 else r, z)), "White")
    m.offset = Matrix.Translation((0, 0, .018)); cake_slice(m, 1)


@model
def CakeRaw(m): cake_slice(m, .72)


@model
def BeansRaw(m):
    """An open bag of coffee beans."""
    fold = lambda a, r, z: (r * (1 + .06 * sin(a * 4 + z * 20)), z)
    m.add(lathe([(.1, 0), (.12, .02), (.125, .12), (.115, .2), (.125, .23), (.115, .235), (.1, .2)], 32, fold, open_ends=True), "Cardboard")
    m.add(lathe([(.1, .003), (.01, .003)], 20), "Cardboard"); m.add(lathe([(.112, .19), (.06, .205), (.01, .21)], 24), "CoffeeBean")
    m.add(box(.12, .01, .09, .003), "Enamel", (0, -.123, .1))
    for i in range(44):
        a, r = i * 2.4, .1 * ((i + .5) / 44) ** .5
        m.add(ball(.017, .012, .01, 8, 5), "CoffeeBean", (cos(a) * r, sin(a) * r, .212), (0, 0, a * 3))


@model
def MilkRaw(m):
    m.add(lathe([(.07, 0), (.075, .01), (.075, .16), (.045, .22), (.04, .27), (.044, .28), (.01, .28)], 28), "Porcelain")
    m.add(lathe([(.046, .27), (.046, .295), (.01, .297)], 20), "Cushion"); m.add(lathe([(.0765, .05), (.077, .055), (.077, .12), (.0765, .125)], 28, open_ends=True), "Cushion")


write_materials()
if "--" in sys.argv:
    out = sys.argv[sys.argv.index("--") + 1]
    fixed = ("Building", "Ground", "Pictures", "Carpet", "FairyLights", "Extension", "KitchenSmall", "KitchenBig", "KitchenPicture")
    def show(names, file, gap, size, target, dist, per_row=99, **k):
        for o in made.values(): o.hide_render = True
        for i, n in enumerate(names):
            o = made[n]; o.hide_render = False
            wide = min(per_row, len(names))
            if n not in fixed: o.location = ((i % wide - (wide - 1) / 2) * gap, -(i // wide) * gap * 1.4, 0)
        preview(os.path.join(out, file), target, dist, size, **k)
    show(["BunRaw", "MeatRaw", "MeatCooked", "LettuceRaw", "LettuceChopped", "TomatoRaw", "TomatoChopped", "OnionRaw", "OnionChopped", "DoughRaw", "PizzaBase", "CheeseRaw", "CheeseChopped", "RiceRaw", "RiceCooked", "FishRaw", "FishChopped", "IceCreamRaw", "BerriesRaw", "Salad", "Sushi", "Sundae", "Burger", "Pizza"], "p_food.png", .75, (1500, 700), (0, -1, 0), 14, 8)
    show(["StoreShelf", "Fridge", "FridgeBig", "Freezer", "FreezerBig", "Wine", "WineBig", "Crate", "Desk", "MenuBoard", "SignOpen", "SignClosed", "Sink", "Rack", "Board", "Counter"], "p_kitchen.png", 2.7, (1500, 700), (0, -1.6, .5), 45, 8)
    show(["Building", "Ground", "Extension", "Pictures", "Carpet", "FairyLights"], "p_building.png", 0, (1500, 900), (0, 1, .5), 44, angle=(47, 0))
    show(["Stall", "SushiBelt", "Spill"], "p_extra.png", 5, (1200, 500), (0, 0, .7), 26)
    show(["CafeOld", "CafeNew"], "p_cafe.png", 11.5, (1700, 900), (0, .5, .5), 42, angle=(49, 0))
    show(["BeansRaw", "MilkRaw", "CakeRaw", "Coffee", "Latte", "Cake"], "p_coffee.png", .7, (1500, 450), (0, 0, .15), 7)
    show(["Espresso", "CafeTable", "ForSale", "CafeSign"], "p_cafekit.png", 2.6, (1500, 500), (.6, 0, .5), 17)
print("PROPS DONE")
