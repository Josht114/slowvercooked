"""Models the sloth, the staff and the customers, each skinned to a simple skeleton.

Run:  blender -b -P BlenderSources/characters.py -- [folder for preview pictures]
The game turns the bones itself, so there are no animation clips. Bones hang straight down when at rest.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

pi, sin, cos = math.pi, math.sin, math.cos
clear()

HUMAN = dict(hips=(0, 0, .8), spine=(0, 0, .95), neck=(0, 0, 1.31), top=(0, 0, 1.78),
             shoulder=(.2, 0, 1.215), elbow=(.262, 0, .955), wrist=(.292, 0, .72), finger=(.3, 0, .56),
             hip=(.098, 0, .8), knee=(.102, 0, .44), ankle=(.106, 0, .09), toe=(.106, -.16, .04))
SLOTH = dict(hips=(0, 0, .6), spine=(0, 0, .78), neck=(0, 0, 1.2), top=(0, 0, 1.68),
             shoulder=(.24, 0, 1.09), elbow=(.35, 0, .81), wrist=(.375, 0, .53), finger=(.38, 0, .36),
             hip=(.14, 0, .58), knee=(.155, 0, .33), ankle=(.16, 0, .09), toe=(.16, -.17, .04))


def bones(k):
    out = {"Hips": (k["hips"], k["spine"]), "Spine": (k["spine"], k["neck"]), "Head": (k["neck"], k["top"])}
    for side, s in (("L", 1), ("R", -1)):
        q = lambda n: (k[n][0] * s, k[n][1], k[n][2])
        out.update({"UpperArm." + side: (q("shoulder"), q("elbow")), "LowerArm." + side: (q("elbow"), q("wrist")), "Hand." + side: (q("wrist"), q("finger")),
                    "UpperLeg." + side: (q("hip"), q("knee")), "LowerLeg." + side: (q("knee"), q("ankle")), "Foot." + side: (q("ankle"), q("toe"))})
    return out


def step(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


class Body(Model):
    """A model whose parts say which bones move them."""

    def __init__(self, name, joints):
        super().__init__(name)
        self.k = joints

    def torso(self, c):
        t = step(self.k["spine"][2] - .1, self.k["spine"][2] + .1, c.z)
        return {"Hips": 1 - t, "Spine": t}

    def arm(self, c):
        s = "L" if c.x > 0 else "R"
        a = step(self.k["elbow"][2] - .055, self.k["elbow"][2] + .055, c.z)
        h = step(self.k["wrist"][2] - .03, self.k["wrist"][2] + .02, c.z)
        w = {"UpperArm." + s: a, "LowerArm." + s: (1 - a) * h, "Hand." + s: (1 - a) * (1 - h)}
        inner = step(self.k["shoulder"][0] + .01, self.k["shoulder"][0] - .09, abs(c.x)) if False else max(0, min(1, (self.k["shoulder"][0] - .01 - abs(c.x)) / .09))
        if c.z > self.k["elbow"][2] + .1 and inner > 0:
            w = {b: v * (1 - inner) for b, v in w.items()}; w["Spine"] = inner
        return w

    def leg(self, c):
        s = "L" if c.x > 0 else "R"
        kn, an, hi = self.k["knee"][2], self.k["ankle"][2], self.k["hip"][2]
        a, f = step(kn - .06, kn + .06, c.z), step(an - .02, an + .04, c.z)
        h = step(hi - .1, hi + .06, c.z)
        return {"Hips": h, "UpperLeg." + s: a * (1 - h), "LowerLeg." + s: (1 - a) * f, "Foot." + s: (1 - a) * (1 - f)}

    def both(self, make, mat, weight, turn=False):
        for s in (-1, 1): self.add(make(s), mat, weight=weight, turn=turn)

    def finish_body(self):
        o = self.finish(50)
        for b in bones(self.k): o.vertex_groups.new(name=b)
        for i, w in enumerate(self.weights):
            total = sum(w.values()) or 1
            for b, v in w.items():
                if v > .001: o.vertex_groups[b].add([i], v / total, "REPLACE")
        arm = bpy.data.armatures.new(self.name + "_Skeleton")
        rig = bpy.data.objects.new("Skeleton", arm)
        bpy.context.scene.collection.objects.link(rig)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode="EDIT")
        for name, (a, b) in bones(self.k).items():
            e = arm.edit_bones.new(name); e.head, e.tail = a, b
        for name in bones(self.k):
            side = name[-2:] if "." in name else ""
            parent = {"Spine": "Hips", "Head": "Spine", "UpperArm": "Spine", "LowerArm": "UpperArm" + side, "Hand": "LowerArm" + side,
                      "UpperLeg": "Hips", "LowerLeg": "UpperLeg" + side, "Foot": "LowerLeg" + side}.get(name.split(".")[0])
            if parent: arm.edit_bones[name].parent = arm.edit_bones[parent]
        bpy.ops.object.mode_set(mode="OBJECT")
        o.parent = rig
        o.modifiers.new("Skeleton", "ARMATURE").object = rig
        return rig, o


def ringed(levels, n=28, power=2.4, a0=0, a1=2 * pi):
    """Stacked rounded-square rings: (z, half width, half depth, y offset)."""
    rings = []
    for z, w, d, y in levels:
        ring = []
        for j in range(n):
            a = j / n * 2 * pi
            c, s = cos(a), sin(a)
            ring.append(Vector((math.copysign(abs(c) ** (2 / power), c) * w, y + math.copysign(abs(s) ** (2 / power), s) * d, z)))
        rings.append(ring)
    return rings


def patch(levels, spread, thick=.008, n=16):
    """A sheet wrapped round the front of the body, for aprons."""
    bm = bmesh.new()
    rows = []
    for z, w, d, y in levels:
        rows.append([bm.verts.new((sin(a) * w, y - cos(a) * d, z)) for a in (-spread + 2 * spread * j / n for j in range(n + 1))])
    for a, b in zip(rows, rows[1:]):
        for j in range(n): bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
    bm.normal_update()
    if sum(f.normal.y for f in bm.faces) > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=thick)
    return bm


# ---------- People ----------

def head(b, brows="Hair", older=False):
    b.add(tube([(0, .015, 1.22), (0, .01, 1.3), (0, 0, 1.42)], [.075, .066, .07], 18), "Skin", weight=lambda c: {"Spine": 1 - step(1.27, 1.36, c.z), "Head": step(1.27, 1.36, c.z)})
    ear = [((s * .178, .01, 1.525), (.02, .036, .05), (0, 0, s * .35)) for s in (-1, 1)]
    face = [((0, .02, 1.59), (.172, .188, .185)), ((0, -.03, 1.475), (.137, .138, .118)), ((0, -.115, 1.405), (.062, .055, .045)),
            ((0, -.15, 1.605), (.115, .035, .03)), ((0, -.172, 1.545), (.02, .035, .05)), ((0, -.192, 1.505), (.03, .034, .026))]
    face += [((s * .078, -.1, 1.482), (.052, .046, .05)) for s in (-1, 1)] + [((s * .022, -.185, 1.498), (.018, .022, .016)) for s in (-1, 1)] + ear
    b.add(blob(face, .0095, 6, 2800), "Skin", weight="Head")
    for s in (-1, 1):
        eye = Vector((s * .067, -.134, 1.55))
        b.add(ball(.036, .032, .033, 16, 12), "EyeWhite", eye, weight="Head")
        b.add(ball(.0185, .006, .0195, 14, 8), "Iris", eye + Vector((-s * .002, -.0295, 0)), weight="Head")
        b.add(ball(.0095, .004, .0105, 12, 6), "Pupil", eye + Vector((-s * .002, -.034, 0)), weight="Head")
        b.add(ball(.0032, .002, .0032, 8, 5), "EyeWhite", eye + Vector((.007, -.0375, .008)), weight="Head")
        lid = ball(.0395, .0365, .036, 18, 14)
        bmesh.ops.delete(lid, geom=[v for v in lid.verts if v.co.z < .008], context="VERTS")
        b.add(lid, "Skin", eye, weight="Head")
        b.add(tube(curve([(s * .03, -.176, 1.602), (s * .07, -.176, 1.616), (s * .112, -.15, 1.602)], 4), [.006, .009, .01, .011, .011, .01, .009, .007, .004], 8, squash=.7), brows, weight="Head")
    b.add(tube(curve([(-.05, -.147, 1.441), (-.022, -.168, 1.438), (0, -.17, 1.435), (.022, -.168, 1.438), (.05, -.147, 1.441)], 4),
               [.003 + .0065 * sin(i / 16 * pi) for i in range(17)], 8, squash=.9), "Lips", weight="Head")


def hands(b):
    def make(s):
        x = .294
        shapes = [((s * x, 0, .672), (.026, .042, .048))]
        for i in range(4):
            y = -.03 + i * .02
            shapes += [((s * (x + .002), y, .625 - .004 * abs(i - 1.5)), (.0125, .0115, .034)), ((s * (x - .004), y, .592 + .006 * abs(i - 1.5)), (.0115, .0105, .026))]
        shapes += [((s * (x - .006), -.05, .665), (.013, .014, .032), (.5, 0, 0)), ((s * (x - .01), -.064, .635), (.0115, .012, .024), (.2, 0, 0)), ((s * x, 0, .72), (.026, .03, .04))]
        return blob(shapes, .0075, 2, 700)
    b.both(make, "Skin", b.arm)


def trousers(b, mat="Trousers", wide=1.0):
    b.add(skin_rings(ringed([(.7, .13, .1, .005), (.74, .175, .125, .005), (.82, .19, .135, .005), (.9, .178, .125, 0), (.965, .172, .12, 0)])), mat, weight=b.torso)
    def leg(s):
        path = curve([(s * .092, .005, .84), (s * .098, 0, .66), (s * .102, -.005, .44), (s * .105, .008, .24), (s * .106, .008, .075)], 5)
        r = [.102, .102, .1, .097, .093, .089, .085, .081, .077, .074, .072, .072, .073, .073, .073, .072, .071, .07, .069, .069, .07]
        return tube(path, [q * (1 if i < 8 else wide) for i, q in enumerate(r)], 18)
    b.both(leg, mat, b.leg)


def shoes(b, mat="Shoe"):
    def upper(s): return blob([((s * .108, .015, .075), (.05, .062, .06)), ((s * .11, -.06, .05), (.052, .09, .042)), ((s * .112, -.12, .045), (.05, .06, .036))], .011, 4, 700)
    def sole(s):
        rings = [[Vector((s * .11 + cos(a) * w, -.052 + sin(a) * .148, z)) for a in (j / 24 * 2 * pi for j in range(24))] for z, w in ((.002, .052), (.008, .057), (.024, .057), (.028, .054))]
        return skin_rings(rings)
    foot = lambda c: {"Foot." + ("L" if c.x > 0 else "R"): 1}
    b.both(upper, mat, foot); b.both(sole, "Sole", foot)


def shirt(b, mat, sleeve="long", loose=0, hem=.8):
    f = loose
    b.add(skin_rings(ringed([(hem, .18 + f, .132 + f, 0), (hem + .012, .19 + f, .14 + f, 0), (.88, .188 + f, .138 + f, 0), (.98, .186 + f * .8, .134 + f * .8, 0), (1.08, .2 + f * .6, .138 + f * .6, 0),
                             (1.17, .216 + f * .4, .134 + f * .4, .003), (1.225, .196 + f * .3, .118, .005), (1.265, .14, .1, .008), (1.29, .088, .084, .01), (1.3, .075, .076, .01)])), mat, weight=b.torso)
    def arm(s):
        full = curve([(s * .12, 0, 1.19), (s * .19, 0, 1.172), (s * .235, 0, 1.07), (s * .262, 0, .955), (s * .28, 0, .84), (s * .294, 0, .712)], 5)
        r = [.05, .062, .069, .073, .074, .074, .074, .076, .074, .072, .07, .068, .066, .064, .062, .061, .059, .057, .055, .053, .052, .05, .048, .047, .046, .046]
        n = 26 if sleeve == "long" else 13
        rr = [q + f * .5 for q in r[:n]]
        if sleeve != "long": rr[-1] += .006; rr[-2] += .006
        return tube(full[:n], rr, 16)
    b.both(arm, mat, b.arm)
    if sleeve == "long":
        b.both(lambda s: tube([(s * .2905, 0, .752), (s * .2945, 0, .71)], .052 + f * .5, 16), mat, b.arm)
    else:
        b.both(lambda s: tube(curve([(s * .235, 0, 1.1), (s * .262, 0, .955), (s * .28, 0, .84), (s * .294, 0, .70)], 5), [.052, .052, .051, .05, .048, .047, .047, .046, .045, .043, .041, .039, .036, .034, .032, .03], 14), "Skin", b.arm)


def collar(b, mat):
    for s in (-1, 1):
        b.add(box(.075, .012, .05, .005), mat, (s * .042, -.083, 1.283), (.75, s * .45, s * .35), weight="Spine")
    b.add(tube([(cos(a) * .078, .008 + sin(a) * .076, 1.3 + .012 * sin(a)) for a in (i / 20 * 2 * pi for i in range(21))], .014, 8), mat, weight="Spine")


def buttons(b, mat, xs=(0,), zs=(.88, .97, 1.06, 1.15), depth=.142):
    for x in xs:
        for z in zs: b.add(lathe([(.011, 0), (.011, .004), (.006, .007)], 10), mat, (x, -depth + abs(x) * .06 + max(0, z - 1.1) * .08, z), (pi / 2, 0, 0), weight=b.torso)


def short_hair(b):
    shapes = [((0, .035, 1.645), (.182, .185, .15)), ((0, .09, 1.55), (.165, .13, .13)), ((0, -.085, 1.725), (.125, .08, .055), (.3, 0, 0)), ((.05, -.125, 1.715), (.075, .05, .035), (.3, .3, 0))]
    shapes += [((s * .166, .015, 1.6), (.022, .05, .07)) for s in (-1, 1)]
    shapes += [((cos(i * 2.4) * .11, .02 + sin(i * 2.4) * .11, 1.755), (.045, .06, .032), (0, 0, i * 2.4)) for i in range(7)]
    b.add(blob(shapes, .012, 2, 2000), "Hair", weight="Head")


def bob_hair(b):
    shapes = [((0, .035, 1.645), (.195, .195, .155)), ((0, .1, 1.52), (.18, .125, .19)), ((-.06, -.115, 1.7), (.12, .07, .05), (.35, -.35, .2)), ((.1, -.09, 1.69), (.08, .08, .055), (.3, .5, 0))]
    for s in (-1, 1):
        shapes += [((s * .178, .02, 1.56), (.034, .085, .13)), ((s * .172, .0, 1.43), (.038, .08, .08)), ((s * .15, -.02, 1.385), (.034, .06, .04)), ((s * .1, .13, 1.37), (.08, .06, .06))]
    b.add(blob(shapes, .012, 3, 2400), "Hair", weight="Head")


def cap(b):
    b.add(blob([((0, .075, 1.57), (.172, .14, .12))] + [((s * .165, .02, 1.57), (.024, .05, .06)) for s in (-1, 1)], .013, 2, 1000), "Hair", weight="Head")
    b.add(lathe([(.192, 1.6), (.197, 1.615), (.195, 1.67), (.17, 1.74), (.11, 1.785), (.03, 1.8)], 32, sy=1.04), "Scarf", (0, .02, 0), weight="Head")
    b.add(ball(.016, .016, .01, 10, 6), "Scarf", (0, .02, 1.802), weight="Head")
    bm = bmesh.new(); rows = []
    for r in range(6):
        t = r / 5
        rows.append([bm.verts.new((sin(a) * (.19 + .02 * t), .02 - cos(a) * (.196 + .125 * t * cos(a * .9)), 1.622 - .03 * t - .035 * (sin(a) ** 2) * t)) for a in (-1.15 + 2.3 * j / 16 for j in range(17))])
    for p, q in zip(rows, rows[1:]):
        for j in range(16): bm.faces.new((p[j], q[j], q[j + 1], p[j + 1]))
    bm.normal_update()
    if sum(f.normal.z for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=.01)
    b.add(bm, "Scarf", weight="Head")


def toque(b, z, r, lean=0, weight="Head", y=.02):
    b.add(lathe([(r, 0), (r * 1.02, .01), (r * 1.03, .1), (r * 1.0, .115)], 36, sy=1.05), "White", (0, y, z), weight=weight)
    pleat = lambda a, q, h: (q * (1 + .035 * sin(a * 16) * step(.1, .16, h)), h + .012 * sin(a * 5) * step(.18, .3, h))
    b.add(lathe([(r * .98, .1), (r * 1.08, .15), (r * 1.2, .21), (r * 1.24, .26), (r * 1.12, .31), (r * .8, .335), (r * .35, .325), (.01, .32)], 96, pleat, sy=1.03), "White", (0, y, z), (lean, 0, 0), weight=weight)


def customer_a(b):
    trousers(b); shoes(b); shirt(b, "Shirt"); collar(b, "Shirt"); buttons(b, "Porcelain")
    b.add(box(.034, .008, .44, .003), "Shirt", (0, -.1375, 1.02), (-.02, 0, 0), weight=b.torso)
    b.add(tube([(cos(a) * .181, sin(a) * .128, .787) for a in (i / 28 * 2 * pi for i in range(29))], .012, 8), "Shoe", weight="Hips")
    hands(b); head(b); short_hair(b)


def customer_b(b):
    trousers(b); shoes(b, "Shirt"); shirt(b, "Knit", loose=.014, hem=.77); hands(b); head(b); bob_hair(b)
    b.add(tube([(cos(a) * .082, .01 + sin(a) * .08, 1.3) for a in (i / 24 * 2 * pi for i in range(25))], .022, 10), "Knit", weight="Spine")
    b.add(tube([(cos(a) * (.21 - .0), sin(a) * .158, .782) for a in (i / 28 * 2 * pi for i in range(29))], .014, 8), "Knit", weight="Hips")
    for s in (-1, 1): b.add(ball(.011, .011, .011, 10, 6), "Brass", (s * .186, -.012, 1.468), weight="Head")


def customer_c(b):
    trousers(b, wide=1.06); shoes(b, "White"); shirt(b, "Shirt", loose=.02, hem=.77); hands(b); head(b); cap(b)
    b.add(blob([((cos(a) * .115, .035 + sin(a) * .095, 1.285 - .012 * sin(a)), (.05, .045, .042)) for a in (i / 12 * 2 * pi for i in range(12)) if sin(a) > -.75] + [((0, .15, 1.24), (.12, .05, .075))], .013, 4, 1200), "Shirt", weight="Spine")
    b.add(patch([(.83, .212, .166, 0), (.92, .21, .166, 0), (.99, .19, .164, 0)], .7), "Shirt", weight=b.torso)
    for s in (-1, 1):
        b.add(tube([(s * .045, -.125, 1.25), (s * .05, -.158, 1.17), (s * .048, -.162, 1.1)], .005, 6), "White", weight="Spine")


def waiter(b):
    trousers(b, "Black"); shoes(b, "Sole"); shirt(b, "White"); collar(b, "White"); hands(b); head(b); short_hair(b)
    b.add(skin_rings(ringed([(.83, .197, .147, 0), (.88, .197, .147, 0), (.98, .194, .143, 0), (1.06, .204, .1455, 0), (1.12, .208, .142, .004), (1.17, .204, .132, .012)]), False, False), "Vest", weight=b.torso)
    for s in (-1, 1):
        b.add(box(.07, .014, .19, .006), "Vest", (s * .078, -.123, 1.185), (-.12, s * .34, s * .22), weight="Spine")
    buttons(b, "Brass", zs=(.88, .95, 1.02, 1.09), depth=.152)
    for s in (-1, 1): b.add(blob([((s * .03, -.112, 1.272), (.026, .013, .02)), ((s * .046, -.11, 1.272), (.014, .012, .026))], .006, 1, 250), "Scarf", weight="Spine")
    b.add(ball(.012, .012, .014, 10, 6), "Scarf", (0, -.118, 1.272), weight="Spine")
    b.add(patch([(.5, .225, .185, .0), (.62, .215, .178, 0), (.74, .206, .165, 0), (.86, .202, .154, 0)], 1.35), "Black", weight="Hips")


def cook(b):
    trousers(b, "Black"); shoes(b, "Sole"); shirt(b, "White", loose=.012, hem=.74); hands(b); head(b); toque(b, 1.665, .185)
    b.add(blob([((0, .08, 1.565), (.17, .135, .115))] + [((s * .165, .02, 1.575), (.022, .05, .07)) for s in (-1, 1)], .013, 2, 900), "Hair", weight="Head")
    b.add(blob([((-.045, -.187, 1.458), (.042, .016, .014), (0, .25, 0)), ((.045, -.187, 1.458), (.042, .016, .014), (0, -.25, 0))], .007, 1, 400), "Hair", weight="Head")
    buttons(b, "Black", xs=(-.05, .05), zs=(.93, 1.01, 1.09, 1.17), depth=.158)
    b.add(tube([(cos(a) * .086, .008 + sin(a) * .084, 1.292 + .01 * sin(a)) for a in (i / 24 * 2 * pi for i in range(25))], .021, 10), "Scarf", weight="Spine")
    b.add(blob([((0, -.095, 1.275), (.022, .016, .02)), ((-.02, -.105, 1.235), (.018, .01, .04), (0, .3, 0)), ((.022, -.105, 1.235), (.018, .01, .04), (0, -.3, 0))], .007, 1, 350), "Scarf", weight="Spine")
    b.add(patch([(.46, .235, .195, .0), (.6, .225, .188, 0), (.74, .217, .176, 0), (.88, .212, .164, 0)], 1.4), "White", weight="Hips")
    b.add(tube([(cos(a) * .206, sin(a) * .156, .885) for a in (i / 28 * 2 * pi for i in range(29))], .012, 8), "Scarf", weight="Hips")


# ---------- The sloth ----------

def bare_sloth(b, fur=("arms", "legs", "body")):
    """The animal itself. Shaggy fur is left off where clothes cover it."""
    k = b.k
    body = [((0, .01, .66), (.225, .19, .17)), ((0, .0, .82), (.24, .205, .2)), ((0, .005, 1.0), (.215, .175, .17)), ((0, .01, 1.12), (.17, .14, .12)), ((0, .005, 1.23), (.12, .11, .1))]
    b.add(blob(body, .018, 6, 2200), "Fur", weight=b.torso)
    def line(p, q, r0, r1, n): return [((Vector(p).lerp(Vector(q), i / n)), r0 + (r1 - r0) * i / n) for i in range(n + 1)]
    def arm(s):
        q = lambda n: (k[n][0] * s, k[n][1], k[n][2])
        return blob([((s * .19, .005, 1.1), .09)] + line(q("shoulder"), q("elbow"), .092, .078, 5) + line(q("elbow"), q("wrist"), .078, .072, 5) + [((s * .378, -.005, .475), (.058, .066, .062))], .016, 5, 1300)
    b.both(arm, "Fur", b.arm)
    def leg(s):
        q = lambda n: (k[n][0] * s, k[n][1], k[n][2])
        return blob(line(q("hip"), q("knee"), .125, .1, 4) + line(q("knee"), q("ankle"), .098, .082, 4) + [((s * .162, -.05, .065), (.075, .12, .06))], .017, 5, 1100)
    b.both(leg, "Fur", b.leg)
    hand = lambda c: {"Hand." + ("L" if c.x > 0 else "R"): 1}
    foot = lambda c: {"Foot." + ("L" if c.x > 0 else "R"): 1}
    for i in range(3):
        y = -.04 + i * .037
        b.both(lambda s: tube(curve([(s * .385, y, .45), (s * .392, y, .4), (s * .372, y - .004, .35), (s * .34, y - .008, .33)], 4), [.016, .016, .0155, .015, .0145, .014, .013, .012, .011, .009, .007, .005, .002], 8), "Claw", hand)
        b.both(lambda s: tube(curve([(s * (.125 + i * .037), -.15, .055), (s * (.125 + i * .037), -.195, .05), (s * (.125 + i * .037), -.225, .015)], 4), [.016, .015, .014, .013, .012, .01, .008, .005, .002], 8), "Claw", foot)
    # Head: round skull, pale mask, dark eye stripes, a shy smile
    skull = [((0, .01, 1.43), (.235, .215, .205)), ((0, -.05, 1.38), (.19, .17, .145)), ((0, .04, 1.52), (.2, .18, .14))]
    b.add(blob(skull, .016, 5, 1900), "Fur", weight="Head")
    mask = [((0, -.085, 1.425), (.2, .145, .165)), ((0, -.15, 1.375), (.105, .102, .08)), ((0, -.095, 1.51), (.155, .115, .075))]
    b.add(blob(mask, .013, 5, 1800), "FurLight", weight="Head")
    for s in (-1, 1):
        b.add(blob([((s * (.07 + .017 * i), -.2 + .003 * i * i, 1.44 - .0105 * i), (.043 - .0025 * i, .026, .036 - .0025 * i)) for i in range(5)], .007, 4, 900), "FurDark", weight="Head")
        eye = Vector((s * .08, -.208, 1.437))
        b.add(ball(.027, .021, .027, 16, 12), "Pupil", eye, weight="Head")
        b.add(ball(.021, .012, .021, 14, 8), "Iris", eye + Vector((0, -.0125, 0)), weight="Head")
        b.add(ball(.0125, .006, .0135, 12, 6), "Pupil", eye + Vector((0, -.0215, 0)), weight="Head")
        b.add(ball(.006, .003, .006, 8, 5), "EyeWhite", eye + Vector((.009, -.0255, .01)), weight="Head")
        lid = ball(.031, .0265, .031, 16, 12)
        bmesh.ops.delete(lid, geom=[v for v in lid.verts if v.co.z < .011], context="VERTS")
        b.add(lid, "FurDark", eye, weight="Head")
    b.add(blob([((0, -.247, 1.4), (.036, .022, .021)), ((0, -.246, 1.385), (.022, .018, .018))], .006, 2, 500), "Nose", weight="Head")
    b.add(tube(curve([(-.082, -.205, 1.352), (-.045, -.232, 1.335), (0, -.243, 1.333), (.045, -.232, 1.335), (.082, -.205, 1.352)], 5), .0052, 7), "Nose", weight="Head")
    tufts(b, fur)


def sloth(b):
    """White apron, red scarf and a tall hat."""
    bare_sloth(b)
    b.add(patch([(.5, .27, .245, 0), (.6, .27, .24, 0), (.72, .262, .228, 0), (.84, .258, .224, 0), (.93, .24, .213, 0)], 1.25), "White", weight=b.torso)
    b.add(patch([(.92, .235, .213, 0), (1.0, .222, .196, 0), (1.09, .19, .165, .002)], .62), "White", weight="Spine")
    b.add(tube([(cos(a) * .247, sin(a) * .214, .9) for a in (i / 32 * 2 * pi for i in range(33))], .011, 8), "White", weight="Spine")
    b.add(patch([(.61, .15, .257, 0), (.66, .15, .254, 0), (.735, .15, .246, 0)], .62, .006), "White", weight=b.torso)
    scarf = lambda a, r, z: (r + .008 * sin(a * 5), z + .008 * sin(a * 3 + 1))
    b.add(lathe([(.13, 1.185), (.168, 1.19), (.182, 1.215), (.172, 1.245), (.13, 1.255)], 40, scarf), "Scarf", weight="Spine")
    b.add(blob([((0, -.185, 1.2), (.032, .024, .028)), ((-.035, -.2, 1.135), (.03, .013, .06), (.1, .4, 0)), ((.038, -.2, 1.14), (.03, .013, .055), (.1, -.4, 0))], .008, 1, 500), "Scarf", weight="Spine")
    toque(b, 1.585, .165, y=.02)


def tufts(b, where):
    """Shaggy locks along the silhouette, so the fur isn't a smooth shell."""
    def lock(p, n, down, size, weight, mat):
        d = (down + n * .3 + Vector((random.uniform(-.2, .2), random.uniform(-.2, .2), 0))).normalized()
        side = d.cross(n).normalized()
        mid, tip = p + d * size * .5 + n * size * .1, p + d * size
        w = size * .13
        bm = bmesh.new()
        base = [p - side * w - n * .006, p + n * size * .1, p + side * w - n * .006]
        m2 = [mid - side * w * .7, mid + n * size * .08, mid + side * w * .7]
        a, c, t = [bm.verts.new(q) for q in base], [bm.verts.new(q) for q in m2], bm.verts.new(tip)
        for i in range(2): bm.faces.new((a[i], a[i + 1], c[i + 1], c[i])); bm.faces.new((c[i], c[i + 1], t))
        bm.faces.new((a[0], c[0], t, c[2], a[2]))
        bm.normal_update()
        bm.faces.ensure_lookup_table()
        if bm.faces[0].normal.dot(n) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        b.add(bm, mat, weight=weight)
    down = Vector((0, 0, -1))
    for i in range(330):  # head
        a, h = i * 2.4, random.uniform(-.75, .55)
        r = math.sqrt(1 - h * h)
        n = Vector((cos(a) * r, sin(a) * r, h))
        if n.y < -.3 and abs(n.x) < .85: continue
        out = Vector((n.x, n.y, 0)).normalized()
        lock(Vector((0, .01, 1.43)) + Vector((n.x * .228, n.y * .208, n.z * .198)), n, (down + out * .5), random.uniform(.07, .115), "Head", "Fur")
    for i in range(260 if "body" in where else 0):  # back and sides
        a = random.uniform(-.35, pi + .35); z = random.uniform(.6, 1.14)
        w = .235 if z < .9 else .235 - (z - .9) * .3
        n = Vector((cos(a), sin(a), .1)).normalized()
        lock(Vector((n.x * w, n.y * w * .84, z)), n, down, random.uniform(.08, .13), b.torso, "Fur")
    for s in (-1, 1):
        for i in range(150 if "arms" in where else 0):  # arms
            t = random.random(); a = random.uniform(0, 2 * pi)
            p, q = (Vector(b.k["shoulder"]), Vector(b.k["elbow"])) if t < .5 else (Vector(b.k["elbow"]), Vector(b.k["wrist"]))
            c = p.lerp(q, (t * 2) % 1); c.x *= s
            n = Vector((cos(a), sin(a), 0))
            lock(c + n * (.082 - .012 * t), n, down, random.uniform(.06, .095), b.arm, "Fur")
        for i in range(90 if "legs" in where else 0):  # legs
            t, a = random.random(), random.uniform(0, 2 * pi)
            c = Vector(b.k["hip"]).lerp(Vector(b.k["ankle"]), .25 + t * .65); c.x *= s
            n = Vector((cos(a), sin(a), 0))
            lock(c + n * (.108 - .025 * t), n, down, random.uniform(.06, .085), b.leg, "Fur")


# ---------- Outfits for the sloth ----------
# Each has something made of Scarf, which takes the player's colour when several people play.

TOP = ((.6, .27, .24), (.72, .268, .234), (.84, .266, .232), (.93, .25, .22), (1.0, .234, .205), (1.09, .2, .176), (1.17, .155, .14), (1.21, .135, .125))


def loop(b, z, w, d, r, mat, weight, y=0):
    b.add(tube([(cos(a) * w, y + sin(a) * d, z) for a in (i / 32 * 2 * pi for i in range(33))], r, 8), mat, weight=weight)


def body_at(z):
    """How wide and deep a top is at this height."""
    for (a, w, d), (c, w2, d2) in zip(TOP, TOP[1:]):
        if a <= z <= c:
            t = (z - a) / (c - a)
            return w + (w2 - w) * t, d + (d2 - d) * t
    return TOP[0][1:] if z < TOP[0][0] else TOP[-1][1:]


def top(b, mat, lo=.6, hi=1.21, grow=0, stripes=None):
    if stripes:
        n = 9
        for i in range(n):
            z0, z1 = lo + (hi - lo) * i / n, lo + (hi - lo) * (i + 1) / n
            top(b, stripes if i % 2 else mat, z0, z1, grow)
        return
    zs = [lo] + [z for z, _, _ in TOP if lo < z < hi] + [hi]
    b.add(skin_rings(ringed([(z, body_at(z)[0] + grow, body_at(z)[1] + grow, 0) for z in zs], power=2), False, False), mat, weight=b.torso)


def sleeves(b, mat, long=True, grow=.02):
    path = lambda s: curve([(s * .16, 0, 1.11), (s * .24, 0, 1.09), (s * .295, 0, .95), (s * .35, 0, .81), (s * .375, 0, .55)], 5)
    n = 21 if long else 12
    b.both(lambda s: tube(path(s)[:n], [(.1 - .016 * i / 20) + grow for i in range(n)], 16), mat, b.arm)


def legs(b, mat, long=True, grow=.02):
    b.add(skin_rings(ringed([(.46, .2, .17, 0), (.52, .25, .222, 0), (.6, .262, .232, 0), (.68, .264, .232, 0)], power=2)), mat, weight=b.torso)
    path = lambda s: curve([(s * .14, 0, .56), (s * .155, 0, .33), (s * .16, 0, .1)], 6)
    n = 13 if long else 6
    b.both(lambda s: tube(path(s)[:n], [(.128 - .036 * i / 12) + grow for i in range(n)], 16), mat, b.leg)


def neckerchief(b, mat="Scarf"):
    b.add(lathe([(.13, 1.185), (.168, 1.19), (.182, 1.215), (.172, 1.245), (.13, 1.255)], 40), mat, weight="Spine")
    b.add(blob([((0, -.19, 1.2), (.034, .024, .03)), ((0, -.2, 1.14), (.036, .014, .055))], .008, 1, 400), mat, weight="Spine")


def headband(b, mat, z=1.555, high=.03):
    b.add(skin_rings(ringed([(z - high, .232, .226, .005), (z, .232, .226, .005), (z + high, .222, .216, .005)], power=2), False, False), mat, weight="Head")


def brim_hat(b, mat, band, brim=.36, tall=.17, r=.2):
    b.add(lathe([(r, .01), (brim * .8, 0), (brim, .012), (brim, .022), (r * 1.03, .03), (r, .05), (r * .95, tall), (r * .7, tall + .035), (.01, tall + .04)], 40), mat, (0, .015, 1.59), (-.08, 0, 0), weight="Head")
    b.add(lathe([(r * 1.035, .03), (r * 1.04, .04), (r * 1.01, .085), (r * .98, .087)], 40), band, (0, .015, 1.59), (-.08, 0, 0), weight="Head")


def holiday(b):
    bare_sloth(b, ("arms", "legs"))
    legs(b, "Card", long=False)
    top(b, "Cushion", .55, 1.16, .012); sleeves(b, "Cushion", long=False)
    for i in range(34):  # flowers
        a, z = i * 2.4, .62 + i % 17 * .029
        w, d = body_at(z)
        at = Vector((cos(a) * (w + .013), sin(a) * (d + .013), z))
        for j in range(5):
            q = j * 2 * pi / 5
            b.add(ball(.017, .017, .017, 7, 5), "BulbYellow" if i % 2 else "Card", at + Vector((-sin(a) * cos(q) * .022, cos(a) * cos(q) * .022, sin(q) * .022)), weight=b.torso)
    brim_hat(b, "Sesame", "Scarf")


def tracksuit(b):
    bare_sloth(b, ())
    legs(b, "Shirt"); top(b, "Shirt", .58, 1.21, .01); sleeves(b, "Shirt")
    b.both(lambda s: tube([(s * .345, 0, 1.06), (s * .4, 0, .95), (s * .452, 0, .81), (s * .478, 0, .56)], .014, 8), "Card", b.arm)
    b.both(lambda s: tube([(s * .288, 0, .52), (s * .29, 0, .33), (s * .273, 0, .12)], .014, 8), "Card", b.leg)
    b.add(tube([(0, -(body_at(z)[1] + .012), z) for z in (.6, .72, .84, .93, 1.0, 1.09, 1.17)], .008, 6), "Card", weight=b.torso)
    loop(b, 1.215, .142, .132, .024, "Shirt", "Spine")
    loop(b, .59, .272, .244, .02, "Card", "Hips")
    headband(b, "Scarf")


def dungarees(b):
    bare_sloth(b, ("arms",))
    top(b, "Card", .7, 1.2); sleeves(b, "Card", long=False, grow=.012)
    legs(b, "Trousers"); top(b, "Trousers", .56, .86, .014)
    b.add(patch([(.84, .272, .24, 0), (.93, .258, .228, 0), (1.03, .23, .206, 0)], .75, .012), "Trousers", weight=b.torso)
    b.add(patch([(.88, .28, .254, 0), (.96, .262, .236, 0)], .38, .01), "Trousers", weight=b.torso)
    for s in (-1, 1):
        b.add(tube(curve([(s * .13, -.19, 1.02), (s * .13, -.15, 1.13), (s * .125, -.03, 1.19), (s * .12, .1, 1.17), (s * .1, .2, 1.02), (s * .08, .238, .86)], 4), .02, 8, squash=.6), "Trousers", weight="Spine")
        b.add(ball(.018, .012, .018, 10, 6), "Brass", (s * .13, -.205, 1.02), weight="Spine")
    neckerchief(b)
    # Flat cap
    b.add(lathe([(.205, 0), (.235, .03), (.225, .08), (.12, .125), (.01, .13)], 36), "Trousers", (0, .02, 1.565), (.06, 0, 0), weight="Head")
    b.add(ball(.15, .11, .016, 20, 8), "Trousers", (0, -.215, 1.575), (.18, 0, 0), weight="Head")


def sushi_chef(b):
    bare_sloth(b, ("legs",))
    top(b, "White", .58, 1.19, .012); sleeves(b, "White", grow=.028)
    for s in (-1, 1):  # crossed lapels
        b.add(tube(curve([(s * .1, -.09, 1.2), (s * .085, -.175, 1.1), (s * .02, -.222, .99), (-s * .06, -.243, .88)], 4), .02, 8, squash=.6), "Vest", weight=b.torso)
    b.add(patch([(.36, .3, .275, 0), (.5, .29, .265, 0), (.62, .284, .255, 0), (.8, .282, .25, 0)], 1.3), "Vest", weight=b.torso)
    loop(b, .8, .278, .245, .018, "Scarf", b.torso)
    headband(b, "White", high=.026)
    b.add(lathe([(.03, 0), (.03, .006), (.01, .008)], 20), "Scarf", (0, -.221, 1.555), (pi / 2, 0, 0), weight="Head")
    b.add(blob([((0, .245, 1.555), (.03, .024, .03)), ((-.05, .26, 1.51), (.018, .012, .06), (0, .5, 0)), ((.05, .26, 1.51), (.018, .012, .06), (0, -.5, 0))], .008, 1, 400), "White", weight="Head")


def waistcoat(b):
    bare_sloth(b, ())
    top(b, "White", .58, 1.21); sleeves(b, "White"); legs(b, "Black")
    top(b, "Vest", .62, 1.08, .012)
    b.add(patch([(.9, .272, .238, 0), (1.0, .25, .222, 0), (1.12, .2, .182, 0)], .32, .006), "White", weight="Spine")
    for z in (.68, .75, .82): b.add(ball(.013, .008, .013, 10, 6), "Brass", (0, -(body_at(z)[1] + .016), z), weight=b.torso)
    b.add(blob([((s * .05, -.172, 1.17), (.045, .02, .034)) for s in (-1, 1)] + [((0, -.176, 1.17), (.018, .02, .02))], .007, 1, 400), "Scarf", weight="Spine")
    brim_hat(b, "Black", "Scarf", brim=.265, tall=.14, r=.195)


def pirate(b):
    bare_sloth(b, ("arms",))
    legs(b, "Black", long=False); top(b, "Card", .6, 1.18, 0, stripes="Berry"); sleeves(b, "Card", long=False, grow=.012)
    top(b, "Shoe", .64, .7, .016)
    b.add(box(.08, .02, .075, .008), "Brass", (0, -.256, .67), weight=b.torso)
    b.add(lathe([(.236, 0), (.24, .03), (.215, .09), (.13, .135), (.01, .145)], 36), "Scarf", (0, .01, 1.54), (.05, 0, 0), weight="Head")
    b.add(blob([((.17, .17, 1.55), (.035, .03, .035)), ((.2, .2, 1.48), (.022, .016, .07), (0, -.3, 0)), ((.15, .215, 1.48), (.022, .016, .07), (0, .2, 0))], .008, 1, 400), "Scarf", weight="Head")
    b.add(ball(.047, .018, .043, 18, 10), "Black", (-.08, -.236, 1.437), weight="Head")
    b.add(tube(curve([(-.1, -.232, 1.46), (-.17, -.17, 1.5), (-.225, -.04, 1.54)], 5), .008, 6), "Black", weight="Head")
    b.add(tube(curve([(-.05, -.246, 1.462), (.03, -.232, 1.51), (.12, -.19, 1.55)], 5), .008, 6), "Black", weight="Head")


def hero(b):
    bare_sloth(b, ())
    legs(b, "Shirt"); top(b, "Shirt", .58, 1.2, .006); sleeves(b, "Shirt", grow=.014)
    b.add(skin_rings(ringed([(.45, .215, .185, 0), (.52, .262, .234, 0), (.6, .274, .244, 0), (.66, .278, .246, 0)], power=2)), "Scarf", weight="Hips")
    top(b, "BulbYellow", .66, .71, .018)
    b.add(ball(.085, .014, .075, 24, 10), "BulbYellow", (0, -.206, 1.0), (-.2, 0, 0), weight="Spine")
    b.add(blob([((-.018, -.222, 1.025), (.014, .01, .032), (0, .5, 0)), ((.004, -.222, 1.002), (.03, .01, .011)), ((.016, -.22, .975), (.014, .01, .032), (0, .5, 0))], .005, 1, 300), "Scarf", weight="Spine")
    cape = patch([(.24, .4, -.4, .02), (.5, .36, -.35, .015), (.8, .32, -.285, .01), (1.05, .25, -.215, 0), (1.2, .17, -.155, 0)], 1.25, .012)
    bmesh.ops.recalc_face_normals(cape, faces=cape.faces)
    b.add(cape, "Scarf", weight="Spine")
    loop(b, 1.2, .16, .148, .026, "Scarf", "Spine")
    b.both(lambda s: tube([(s * .366, 0, .64), (s * .376, 0, .53)], .108, 18), "Scarf", b.arm)
    headband(b, "Scarf", high=.022)


OUTFITS = (("SlothHoliday", holiday), ("SlothTracksuit", tracksuit), ("SlothDungarees", dungarees), ("SlothSushi", sushi_chef),
           ("SlothWaistcoat", waistcoat), ("SlothPirate", pirate), ("SlothHero", hero))

made = []
for name, joints, build in (("Sloth", SLOTH, sloth), ("Waiter", HUMAN, waiter), ("Cook", HUMAN, cook), ("CustomerA", HUMAN, customer_a), ("CustomerB", HUMAN, customer_b), ("CustomerC", HUMAN, customer_c)) + tuple((n, SLOTH, f) for n, f in OUTFITS):
    b = Body("SK_" + name, joints)
    build(b)
    rig, o = b.finish_body()
    export([rig, o], "Characters/" + name, skinned=True)
    rig.name = name
    made.append(rig)

if "--" in sys.argv:
    for r in made[6:]: r.location = ((made.index(r) - 9) * 1.2, 40, 0)
    made = made[:6]
    out = sys.argv[sys.argv.index("--") + 1]
    for i, r in enumerate(made): r.location.x = (i - 2.5) * .95
    preview(os.path.join(out, "c_all.png"), (0, 0, .92), 9.5, (1500, 620), angle=(12, 0), lens=55)
    s = bpy.context.scene
    for i, r in enumerate(made): r.rotation_euler.z = -.5
    s.camera.data.lens = 210; s.camera.location.z += .55
    s.render.filepath = os.path.join(out, "c_faces.png"); s.camera.data.lens = 58
    for i, r in enumerate(made): r.location = ((i - 2.5) * .55, 0, -.55)
    s.camera.location = (0, -4.4, 1.15); s.camera.rotation_euler = (math.radians(88), 0, 0)
    bpy.ops.render.render(write_still=True)
    # The game's poses: carrying, and sitting at a table
    for i, r in enumerate(made):
        r.rotation_euler.z = -.7; r.location = ((i - 2.5) * .95, 0, 0)
        pose = {"UpperArm": -25, "LowerArm": -90} if i < 3 else {"UpperLeg": -86, "LowerLeg": 0, "UpperArm": -30, "LowerArm": -70}
        order = [b for b in r.pose.bones]
        for pb in order:
            ang = pose.get(pb.name.split(".")[0])
            if pb.name.startswith("Hand"): ang = pose["LowerArm"]
            if ang is None: continue
            rest = pb.bone.matrix_local.to_3x3().to_4x4()
            bpy.context.view_layer.update()
            pb.matrix = Matrix.Translation(pb.matrix.to_translation()) @ Matrix.Rotation(math.radians(ang), 4, "X") @ rest
    s.camera.location = (0, -9.3, 2.9); s.camera.rotation_euler = (math.radians(78), 0, 0); s.camera.data.lens = 55
    s.render.filepath = os.path.join(out, "c_pose.png")
    bpy.ops.render.render(write_still=True)
    for r in made[1:]: r.location.y = 50
    made[0].location = (0, 0, 0); s.camera.location = (0, -3.4, 1.9); s.camera.rotation_euler = (math.radians(73), 0, 0); s.camera.data.lens = 50
    s.render.resolution_x, s.render.resolution_y = 900, 800; s.render.filepath = os.path.join(out, "c_sloth.png")
    bpy.ops.render.render(write_still=True)
print("CHARACTERS DONE")
