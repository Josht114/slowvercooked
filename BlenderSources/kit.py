"""Modelling helpers shared by props.py and characters.py.

Axes: x is left to right, y is depth (the front of a model faces -y), z is up. One unit is a metre.
"""
import bpy, bmesh, json, math, os, random
from mathutils import Matrix, Vector

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
TEXTURES = os.path.join(ROOT, "Assets", "Textures")
MODELS = os.path.join(ROOT, "Assets", "Resources", "Models")
random.seed(5)

# name: texture, tint, metres per texture repeat, metallic, smoothness, glow
MATERIALS = {
    "WoodFloor": ("wood_floor", "#ffffff", 2, 0, 1, 0),
    "Wood": ("wood", "#ffffff", .8, 0, 1, 0),
    "WoodDark": ("wood", "#8f7a6c", .8, 0, 1, 0),
    "WoodLight": ("wood_light", "#ffffff", .8, 0, 1, 0),
    "Cabinet": ("wood_light", "#5a94a6", .8, 0, 1.2, 0),
    "FloorTile": ("floor_tile", "#ffffff", 2, 0, 1, 0),
    "WallTile": ("wall_tile", "#ffffff", .6, 0, 1, 0),
    "Plaster": ("plaster", "#ffffff", 2, 0, 1, 0),
    "Brick": ("brick", "#ffffff", 1.1, 0, 1, 0),
    "Firebrick": ("firebrick", "#ffffff", .8, 0, 1, 0),
    "Paving": ("paving", "#ffffff", 2, 0, 1, 0),
    "Granite": ("granite", "#ffffff", 1, 0, 1, 0),
    "Marble": ("marble", "#ffffff", 1, 0, 1, 0),
    "Grass": ("grass", "#ffffff", 5, 0, 1, 0),
    "Bark": ("bark", "#ffffff", 1, 0, 1, 0),
    "Leaf": ("leaf", "#ffffff", 1, 0, 1, 0),
    "Foliage": ("grass", "#b8d08c", 1, 0, 1, 0),
    "FoliageDark": ("grass", "#6f8a55", 1, 0, 1, 0),
    "Coir": ("coir", "#ffffff", .6, 0, 1, 0),
    "Steel": ("steel", "#ffffff", .6, .8, 1, 0),
    "Iron": ("iron", "#ffffff", .5, .3, 1, 0),
    "Brass": ("", "#d0a24c", 1, .85, .65, 0),
    "Gold": ("", "#f2b632", 1, .9, .72, 0),
    "Enamel": ("", "#b8321f", 1, 0, .85, 0),
    "Porcelain": ("", "#f6f1e6", 1, 0, .8, 0),
    "Glass": ("", "#cfe0dc", 1, .1, .9, 0),
    "Gingham": ("gingham", "#ffffff", .8, 0, 1, 0),
    "Cushion": ("fabric", "#4f8c82", .3, 0, 1, 0),
    "Carpet": ("carpet", "#ffffff", 1, 0, 1, 0),
    "ArtHills": ("art_hills", "#ffffff", 1, 0, 1, 0),
    "ArtFruit": ("art_fruit", "#ffffff", 1, 0, 1, 0),
    "ArtSloth": ("art_sloth", "#ffffff", 1, 0, 1, 0),
    "Card": ("fabric", "#f3ead6", .3, 0, 1, 0),
    "Terracotta": ("plaster", "#c9724a", .5, 0, 2, 0),
    "Soil": ("char", "#ffffff", .4, 0, 1, 0),
    "Bun": ("bun", "#ffffff", .5, 0, 1, 0),
    "Patty": ("patty", "#ffffff", .3, 0, 1, 0),
    "Pizza": ("cheese", "#ffffff", .45, 0, 1, 0),
    "Crust": ("bun", "#f3dcb8", .4, 0, .6, 0),
    "Soup": ("soup", "#ffffff", .6, 0, 1, 0),
    "Char": ("char", "#ffffff", .3, 0, 1, 0),
    "Lettuce": ("", "#7fb347", 1, 0, .45, 0),
    "Tomato": ("", "#c5331f", 1, 0, .7, 0),
    "CheeseSlice": ("", "#f2b233", 1, 0, .5, 0),
    "Pepperoni": ("patty", "#ff7a5c", .2, 0, 1, 0),
    "Sesame": ("", "#f4e3bd", 1, 0, .4, 0),
    "Basil": ("", "#3f7a32", 1, 0, .5, 0),
    "Cream": ("", "#fbf1dc", 1, 0, .6, 0),
    "Ember": ("", "#ff5a14", 1, 0, .2, 1.1),
    "BulbYellow": ("", "#ffc84a", 1, 0, .5, .55),
    "BulbOrange": ("", "#ff7d45", 1, 0, .5, .55),
    "BulbGreen": ("", "#5fd0a8", 1, 0, .5, .55),
    "MeatRaw": ("plaster", "#d0605c", .3, 0, 1.4, 0),
    "Onion": ("", "#a8527f", 1, 0, .7, 0),
    "OnionInside": ("", "#f1e3ea", 1, 0, .6, 0),
    "Dough": ("plaster", "#f7e6c0", .5, 0, .8, 0),
    "Rice": ("plaster", "#ffffff", .2, 0, .8, 0),
    "Salmon": ("", "#f58a5b", 1, 0, .75, 0),
    "FishSkin": ("", "#7f95a3", 1, .3, .75, 0),
    "Nori": ("", "#1f2f25", 1, 0, .4, 0),
    "IceCream": ("plaster", "#ffd9de", .3, 0, 1, 0),
    "Berry": ("", "#a3213f", 1, 0, .8, 0),
    "Cardboard": ("fabric", "#c59a63", .4, 0, .6, 0),
    "Slate": ("char", "#8a9a96", 1, 0, .5, 0),
    "Chalk": ("", "#f4f1e6", 1, 0, .1, 0),
    "Rubber": ("", "#3a3d40", 1, 0, .35, 0),
    "Spill": ("", "#9a6a35", 1, 0, .95, 0),
    "Water": ("", "#8fc4cf", 1, 0, .95, 0),
    "Bottle": ("", "#1f3d2b", 1, .1, .9, 0),
    "WoodOld": ("wood", "#a8a294", .8, 0, .5, 0),
    "PlasterOld": ("plaster", "#a69c86", 2, 0, .5, 0),
    "Mint": ("plaster", "#b9d8c4", 2, 0, 1, 0),
    "CoffeeBean": ("", "#3a2114", 1, 0, .6, 0),
    "Coffee": ("", "#4b2a16", 1, 0, .9, 0),
    "Sponge": ("bun", "#fff0cf", .4, 0, .5, 0),
    "Cable": ("", "#2b2a28", 1, 0, .3, 0),
    # People. The ones marked * are recoloured in the game
    "Skin": ("skin", "#f0c49a", .3, 0, 1, 0),      # *
    "Lips": ("", "#a85c4d", 1, 0, .5, 0),
    "Shirt": ("fabric", "#5b7fb0", .3, 0, 1, 0),   # *
    "Knit": ("knit", "#e07a5f", .4, 0, 1, 0),      # *
    "Trousers": ("twill", "#46526b", .3, 0, 1, 0), # *
    "Hair": ("hair", "#5a3b28", .3, 0, 1, 0),      # *
    "White": ("fabric", "#f6f3ec", .3, 0, 1, 0),
    "Vest": ("twill", "#2c4a50", .3, 0, 1, 0),
    "Black": ("twill", "#2b2b33", .3, 0, 1, 0),
    "Scarf": ("fabric", "#c0341f", .2, 0, 1, 0),
    "Shoe": ("skin", "#4a3020", .3, 0, 1.6, 0),
    "Sole": ("", "#1f1b19", 1, 0, .2, 0),
    "EyeWhite": ("", "#f7f4ee", 1, 0, .9, 0),
    "Iris": ("", "#4a3020", 1, 0, .9, 0),
    "Pupil": ("", "#0b0909", 1, 0, .95, 0),
    "Fur": ("fur", "#a07a56", .5, 0, 1, 0),
    "FurLight": ("fur", "#ead6b0", .4, 0, 1, 0),
    "FurDark": ("fur", "#5a3f2d", .3, 0, 1, 0),
    "Claw": ("", "#e0d0ab", 1, 0, .6, 0),
    "Nose": ("", "#2a1c17", 1, 0, .75, 0),
}


def write_materials():
    rows = [dict(name=k, texture=t, colour=c, metallic=m, smoothness=s, glow=g) for k, (t, c, _, m, s, g) in MATERIALS.items()]
    with open(os.path.join(ROOT, "Assets", "Editor", "materials.json"), "w") as f:
        json.dump({"materials": rows}, f, indent=1)


def material(name):
    m = bpy.data.materials.get("MAT_" + name)
    if m: return m
    tex, tint, _, metal, gloss, glow = MATERIALS[name]
    m = bpy.data.materials.new("MAT_" + name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    b = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    col = [((int(tint[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 if int(tint[i:i + 2], 16) > 10 else int(tint[i:i + 2], 16) / 3294 for i in (1, 3, 5)] + [1]
    m.diffuse_color = col
    b.inputs["Base Color"].default_value = col
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = max(.05, 1 - gloss)
    if glow:
        b.inputs["Emission Color"].default_value = col
        b.inputs["Emission Strength"].default_value = glow
    if tex:
        img = nodes.new("ShaderNodeTexImage")
        img.image = bpy.data.images.load(os.path.join(TEXTURES, tex + ".png"), check_existing=True)
        img.image.alpha_mode = "CHANNEL_PACKED"
        mix = nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"
        mix.inputs[0].default_value = 1
        links.new(img.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = col
        links.new(mix.outputs[2], b.inputs["Base Color"])
        inv = nodes.new("ShaderNodeMath"); inv.operation = "MULTIPLY_ADD"
        links.new(img.outputs["Alpha"], inv.inputs[0]); inv.inputs[1].default_value = -gloss; inv.inputs[2].default_value = 1
        links.new(inv.outputs[0], b.inputs["Roughness"])
        path = os.path.join(TEXTURES, tex + "_n.png")
        if os.path.exists(path):
            n = nodes.new("ShaderNodeTexImage")
            n.image = bpy.data.images.load(path, check_existing=True); n.image.colorspace_settings.name = "Non-Color"
            nm = nodes.new("ShaderNodeNormalMap")
            links.new(n.outputs["Color"], nm.inputs["Color"]); links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return m


def box_uv(bm, uv, tile, turn):
    for f in bm.faces:
        n = f.normal
        for l in f.loops:
            c = l.vert.co
            if abs(n.z) >= abs(n.x) and abs(n.z) >= abs(n.y): a = (c.x, c.y)
            elif abs(n.x) >= abs(n.y): a = (c.y, c.z)
            else: a = (c.x, c.z)
            if turn: a = (a[1], a[0])
            l[uv].uv = (a[0] / tile, a[1] / tile)


class Model:
    """Collects shaped parts, each with its own material, into one mesh."""

    def __init__(self, name):
        self.name, self.bm, self.slots, self.weights = name, bmesh.new(), [], []
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.offset = Matrix()   # applied to every part that is added
        self.soft = {}           # vertex index -> custom normal

    def add(self, part, mat, at=(0, 0, 0), rot=(0, 0, 0), turn=False, weight=None, keep_uv=False):
        part.transform(self.offset @ Matrix.Translation(at) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X"))
        part.normal_update()
        uv = part.loops.layers.uv.get("UVMap") or part.loops.layers.uv.new("UVMap")
        tile = MATERIALS[mat][2]
        if not keep_uv: box_uv(part, uv, tile, turn)
        if mat not in self.slots: self.slots.append(mat)
        slot = self.slots.index(mat)
        for f in part.faces: f.material_index = slot; f.smooth = True
        if weight:
            for v in part.verts: self.weights.append(weight(v.co) if callable(weight) else {weight: 1})
        else: self.weights.extend({} for _ in part.verts)
        me = bpy.data.meshes.new("part")
        part.to_mesh(me); part.free()
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)

    def finish(self, angle=42):
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me); self.bm.free()
        for s in self.slots: me.materials.append(material(s))
        me.set_sharp_from_angle(angle=math.radians(angle))
        if self.soft:
            me.normals_split_custom_set_from_vertices([self.soft.get(i, v.normal) for i, v in enumerate(me.vertices)])
        o = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(o)
        self.object = o
        return o


# ---------- Shapes ----------

def box(w, d, h, bevel=.01, seg=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(w, d, h), verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, w * .45, d * .45, h * .45), segments=seg, profile=.6, affect="EDGES", clamp_overlap=True)
    return bm


def plane(w, d, uv=None):
    bm = bmesh.new()
    vs = [bm.verts.new((x * w / 2, y * d / 2, 0)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = bm.faces.new(vs)
    if uv:
        lay = bm.loops.layers.uv.new("UVMap")
        for l, c in zip(f.loops, ((0, 0), (uv[0], 0), uv, (0, uv[1]))): l[lay].uv = c
    return bm


def skin_rings(rings, cap_start=True, cap_end=True, closed=False, uv_scale=None):
    """Joins rings of points with quads and closes the ends."""
    bm = bmesh.new()
    lay = bm.loops.layers.uv.new("UVMap")
    n = len(rings[0])
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    pairs = len(rings) if closed else len(rings) - 1
    for i in range(pairs):
        a, b = vs[i], vs[(i + 1) % len(rings)]
        for j in range(n):
            k = (j + 1) % n
            f = bm.faces.new((a[j], a[k], b[k], b[j]))
            if uv_scale:
                us, ve = uv_scale
                for l, (p, q) in zip(f.loops, ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))): l[lay].uv = (p / n * us, ve[q])
    for cap, ring, flip in ((cap_start, vs[0], True), (cap_end, vs[-1], False)):
        if cap and not closed:
            c = bm.verts.new(sum((v.co for v in ring), Vector()) / n)
            for j in range(n):
                t = (ring[j], ring[(j + 1) % n], c)
                bm.faces.new(t[::-1] if flip else t)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def lathe(profile, seg=32, wobble=None, sy=1, uv_scale=None, open_ends=False):
    """Spins (radius, height) points round the z axis. Points listed bottom to top."""
    rings = []
    for r, z in profile:
        ring = []
        for j in range(seg):
            a = j / seg * 2 * math.pi
            rr, zz = wobble(a, r, z) if wobble else (r, z)
            rr = max(rr, .0004)
            ring.append(Vector((math.cos(a) * rr, math.sin(a) * rr * sy, zz)))
        rings.append(ring)
    return skin_rings(rings, not open_ends, not open_ends, uv_scale=uv_scale)


def tube(points, radius, n=10, squash=1, cap=True):
    """A pipe through points. radius is one number or one per point."""
    pts = [Vector(p) for p in points]
    rad = radius if isinstance(radius, (list, tuple)) else [radius] * len(pts)
    rings, side = [], None
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if side is None: side = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((1, 0, 0))).normalized()
        side = (side - d * side.dot(d)).normalized()
        up = d.cross(side)
        r = rad[i] if isinstance(rad[i], tuple) else (rad[i], rad[i] * squash)
        rings.append([p + side * math.cos(a) * r[0] + up * math.sin(a) * r[1] for a in (j / n * 2 * math.pi for j in range(n))])
    return skin_rings(rings, cap, cap)


def ball(rx, ry=None, rz=None, seg=20, rings=12):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1)
    bmesh.ops.scale(bm, vec=(rx, ry or rx, rz or rx), verts=bm.verts)
    return bm


def curve(points, steps=6):
    """Smooths a list of points into a flowing line."""
    p = [Vector(q) for q in points]
    p = [2 * p[0] - p[1]] + p + [2 * p[-1] - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        for s in range(steps):
            t = s / steps
            out.append(.5 * ((2 * p[i]) + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return out + [p[-2]]


def blob(shapes, voxel=.012, smooth=6, tris=2500):
    """Melts ellipsoids together into one smooth organic skin.
    Each shape is (centre, radii) or (centre, radii, (rx, ry, rz) rotation)."""
    bm = bmesh.new()
    for s in shapes:
        rot = s[2] if len(s) > 2 else (0, 0, 0)
        r = s[1] if isinstance(s[1], (tuple, list)) else (s[1],) * 3
        m = Matrix.Translation(s[0]) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X") @ Matrix.Diagonal((*r, 1))
        bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1, matrix=m)
    me = bpy.data.meshes.new("blob"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("blob", me); bpy.context.scene.collection.objects.link(o)
    a = o.modifiers.new("r", "REMESH"); a.mode = "VOXEL"; a.voxel_size = voxel
    b = o.modifiers.new("s", "SMOOTH"); b.iterations = smooth; b.factor = .5
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    count = len(o.evaluated_get(dg).data.polygons) * 2
    if count > tris:
        c = o.modifiers.new("d", "DECIMATE"); c.ratio = tris / count * .55
        dg.update()
    out = bmesh.new(); out.from_mesh(o.evaluated_get(dg).data)
    bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    return out


# ---------- Export and preview ----------

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    try: bpy.ops.preferences.addon_enable(module="io_scene_fbx")
    except Exception: pass


def export(objects, name, skinned=False):
    os.makedirs(os.path.join(MODELS, os.path.dirname(name)), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=not skinned, object_types={"MESH", "ARMATURE"}, use_mesh_modifiers=False,
        add_leaf_bones=False, bake_anim=False, path_mode="STRIP", mesh_smooth_type="OFF", use_tspace=False)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objects if o.type == "MESH")
    print(f"MODEL {name} tris {tris} materials {sum(len(o.data.materials) for o in objects if o.type == 'MESH')}")


def preview(path, target, distance, size=(1280, 800), angle=(38, 25), lens=50):
    """Renders the scene so the models can be judged before they go into Unity."""
    s = bpy.context.scene
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (.62, .66, .66, 1); bg.inputs[1].default_value = .5
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 2.2; sun.data.angle = .05; sun.data.color = (1, .92, .8)
    sun.rotation_euler = (math.radians(42), 0, math.radians(35)); s.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); cam.data.lens = lens; s.collection.objects.link(cam)
    el, az = math.radians(angle[0]), math.radians(angle[1])
    d = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
    cam.location = Vector(target) + d * distance
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    engines = [e.identifier for e in s.render.bl_rna.properties["engine"].enum_items]
    s.render.engine = next(e for e in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE") if e in engines or e == "BLENDER_EEVEE")
    s.render.resolution_x, s.render.resolution_y = size
    s.view_settings.view_transform = "Standard"
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
