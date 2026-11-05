import bpy, bmesh, math, sys, os, random
from mathutils import Vector, Matrix

# Public Market obstacle kit (3 Nov 2026). Run: blender -b -P market_build.py -- <out dir>
OUT = sys.argv[sys.argv.index('--') + 1]
os.makedirs(OUT, exist_ok=True)
S = 512.0

(RED, ORG, YEL, GRN, DGRN, BLU, NAVY, PINK, PURP, TEAL, WHT, CREAM, TAN, WOOD, DWOOD, BAMB,
 BLK, DGREY, LGREY, STEEL, TBLU, TGREY, WMEL, WMRED, BAN, CAB, APL, ORFR, SACK, MGRN, TRED, SKIN) = range(32)

def cell_uv(i):
    x0 = (i % 16) * 32 + 16; y0 = 448 + (i // 16) * 32 + 16
    return (x0 / S, 1 - y0 / S)

def rect_uv(rect, a, b):
    x0, y0, x1, y1 = rect
    return ((x0 + a * (x1 - x0)) / S, 1 - (y0 + b * (y1 - y0)) / S)

BANNER1 = (0, 0, 399, 89); BANNER2 = (0, 100, 399, 189); PLATE1 = (420, 0, 483, 31); PLATE2 = (420, 40, 483, 71)

class Builder:
    def __init__(self):
        self.bm = bmesh.new(); self.specs = []
        self.reg = self.bm.faces.layers.int.new('reg')

    def spec(self, s):
        self.specs.append(s); return len(self.specs) - 1

    def _tag(self, faces, sid):
        for f in faces: f[self.reg] = sid

    def box(self, c, size, mat, bevel=0.0, rot=None, face_map=None):
        bm = self.bm
        r = bmesh.ops.create_cube(bm, size=1.0)
        verts = r['verts']
        M = Matrix.Translation(c) @ (rot.to_4x4() if rot else Matrix.Identity(4)) @ Matrix.Diagonal((size[0], size[1], size[2], 1))
        bmesh.ops.transform(bm, matrix=M, verts=verts)
        faces = list({f for v in verts for f in v.link_faces})
        sid = self.spec(('c', mat)); self._tag(faces, sid)
        if face_map:
            R = rot.to_3x3() if rot else Matrix.Identity(3)
            for f in faces:
                n = (R.inverted() @ f.normal)
                for key, sp in face_map.items():
                    ax = {'x': 0, 'y': 1, 'z': 2}[key[1]]; sg = 1 if key[0] == '+' else -1
                    if n[ax] * sg > 0.9:
                        f[self.reg] = self.spec(sp)
        if bevel > 0:
            edges = list({e for v in verts for e in v.link_edges})
            bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=1, affect='EDGES')

    def beam(self, p0, p1, w, d, mat, bevel=0.0, up=Vector((0, 0, 1))):
        p0 = Vector(p0); p1 = Vector(p1); v = p1 - p0; L = v.length
        z = v.normalized(); x = up.cross(z)
        if x.length < 1e-4: x = Vector((1, 0, 0)).cross(z)
        x.normalize(); y = z.cross(x)
        R = Matrix((x, y, z)).transposed()
        self.box((p0 + p1) / 2, (w, d, L), mat, bevel, rot=R)

    def cyl(self, p0, p1, r0, r1=None, sides=10, mat=0, caps=True):
        bm = self.bm; p0 = Vector(p0); p1 = Vector(p1); r1 = r0 if r1 is None else r1
        v = p1 - p0; L = v.length
        r = bmesh.ops.create_cone(bm, cap_ends=caps, cap_tris=False, segments=sides, radius1=r0, radius2=r1, depth=L)
        z = v.normalized(); x = Vector((0, 0, 1)).cross(z)
        if x.length < 1e-4: x = Vector((1, 0, 0))
        x.normalize(); y = z.cross(x)
        R = Matrix((x, y, z)).transposed()
        bmesh.ops.transform(bm, matrix=Matrix.Translation((p0 + p1) / 2) @ R.to_4x4(), verts=r['verts'])
        faces = list({f for vv in r['verts'] for f in vv.link_faces})
        self._tag(faces, self.spec(('c', mat)))

    def sphere(self, c, r, mat, sy=1.0, sz=1.0, seg=(8, 5)):
        bm = self.bm
        res = bmesh.ops.create_uvsphere(bm, u_segments=seg[0], v_segments=seg[1], radius=r)
        bmesh.ops.transform(bm, matrix=Matrix.Translation(c) @ Matrix.Diagonal((1, sy, sz, 1)), verts=res['verts'])
        faces = list({f for vv in res['verts'] for f in vv.link_faces})
        self._tag(faces, self.spec(('c', mat)))

    def umbrella(self, cx, cy, z_rim, z_apex, r, cols, sides=8):
        """Striped canopy: one colour per wedge, double sided (an inner shell), so it reads from above and from below."""
        bm = self.bm
        for inner in (False, True):
            rr = r * (0.985 if inner else 1.0)
            res = bmesh.ops.create_cone(bm, cap_ends=False, segments=sides, radius1=rr, radius2=0.04, depth=z_apex - z_rim)
            bmesh.ops.transform(bm, matrix=Matrix.Translation((cx, cy, (z_rim + z_apex) / 2 - (0.0 if not inner else 0.01))), verts=res['verts'])
            faces = list({f for vv in res['verts'] for f in vv.link_faces})
            if inner: bmesh.ops.reverse_faces(bm, faces=faces)
            for f in faces:
                c = f.calc_center_median()
                idx = int(((math.atan2(c.y - cy, c.x - cx) + math.pi) / (2 * math.pi)) * sides) % sides
                f[self.reg] = self.spec(('c', cols[idx % len(cols)]))

    def finish(self, name):
        bm = self.bm
        uv = bm.loops.layers.uv.verify()
        for f in bm.faces:
            sp = self.specs[f[self.reg]]
            if sp[0] == 'c':
                u = cell_uv(sp[1])
                for l in f.loops: l[uv].uv = u
            else:                                  # ('r', rect, axis_u, axis_v, u0, u1, v0, v1)
                _, rect, au, av, u0, u1, v0, v1 = sp
                for l in f.loops:
                    p = l.vert.co
                    a = (p[au] - u0) / (u1 - u0); b = (p[av] - v0) / (v1 - v0)
                    l[uv].uv = rect_uv(rect, min(1, max(0, a)), 1 - min(1, max(0, b)))
        me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob

def R_(rect, au, av, u0, u1, v0, v1): return ('r', rect, au, av, u0, u1, v0, v1)

# ---------------------------------------------------------------- shared parts
def wheel(b, x, y, r=0.27, w=0.12, tyre=BLK, hub=STEEL):
    b.cyl((x - w / 2, y, r), (x + w / 2, y, r), r, r, 10, tyre)
    b.cyl((x - w / 2 - 0.01, y, r), (x + w / 2 + 0.01, y, r), r * 0.5, r * 0.5, 8, hub)

def crate(b, cx, cy, z0, col, w=0.6, d=0.42, h=0.3):
    # (h is the crate height)
    b.box((cx, cy, z0 + h / 2), (w, d, h), col, 0.012)
    b.box((cx, cy, z0 + h - 0.005), (w * 0.82, d * 0.78, 0.02), DGREY)          # dark inside, so it reads as an open crate
    b.box((cx, cy - d / 2 - 0.002, z0 + h * 0.55), (w * 0.5, 0.01, h * 0.22), DGREY)   # handle hole

def orange_pile(b, cx, cy, z, mat, r=0.085, n=3):
    k = 0
    for row in range(n):
        for i in range(n - row):
            for j in range(n - row):
                x = cx + (i - (n - row - 1) / 2) * r * 2.0; y = cy + (j - (n - row - 1) / 2) * r * 2.0
                b.sphere((x, y, z + r + row * r * 1.6), r, mat, seg=(6, 4)); k += 1

def moto(b, cx, cy, col, load=True, load_col=RED):
    wheel(b, cx, cy - 0.7, 0.27, 0.11); wheel(b, cx, cy + 0.7, 0.27, 0.13)
    b.box((cx, cy + 0.15, 0.50), (0.34, 0.95, 0.28), col, 0.03)
    b.box((cx, cy - 0.15, 0.75), (0.32, 0.5, 0.24), col, 0.04)
    b.box((cx, cy + 0.38, 0.76), (0.30, 0.62, 0.10), BLK, 0.02)
    b.beam((cx, cy - 0.70, 0.30), (cx, cy - 0.50, 0.96), 0.07, 0.07, STEEL)
    b.box((cx, cy - 0.50, 1.0), (0.72, 0.06, 0.06), BLK)
    b.sphere((cx, cy - 0.56, 0.88), 0.09, YEL, seg=(6, 4))
    b.box((cx, cy - 0.70, 0.52), (0.18, 0.5, 0.04), col)                          # front mudguard
    b.box((cx, cy + 0.72, 0.58), (0.26, 0.5, 0.04), col)                          # rear mudguard
    if load:                                                                        # delivery top case / bayong load: keeps the bike a wall, not a hurdle
        b.box((cx, cy + 0.72, 1.12), (0.52, 0.52, 0.52), load_col, 0.03)
        b.box((cx, cy + 0.72, 1.40), (0.54, 0.54, 0.05), DGREY)

# ---------------------------------------------------------------- GROUP A: jumpable
def j01_crates():
    b = Builder(); random.seed(1)
    cols = [BLU, RED, GRN, ORG, TEAL]
    for layer in range(3):
        for i in range(3):
            c = cols[(i + layer * 2) % 5]
            crate(b, (i - 1) * 0.62 + (layer % 2) * 0.03, 0.01 * layer, layer * 0.27, c, h=0.27)
    z = 0.81
    orange_pile(b, -0.62, 0.0, z, ORFR, 0.085, 2)
    orange_pile(b, 0.0, 0.0, z, APL, 0.08, 2)
    b.sphere((0.62, 0.0, z + 0.15), 0.15, WMEL, sy=1.0, sz=0.9)
    b.sphere((0.62, -0.1, z + 0.31), 0.05, BAN, sy=1.8, seg=(6, 4))
    b.beam((-0.80, -0.30, 0.81), (-0.80, -0.30, 1.08), 0.025, 0.025, WOOD)         # price stick
    b.box((-0.80, -0.32, 1.04), (0.20, 0.02, 0.13), CREAM)
    return b.finish('PM_J01_FruitCrateStack')

def j02_tarp_bamboo():
    b = Builder()
    b.cyl((-0.95, 0.0, 0.30), (0.95, 0.0, 0.30), 0.28, 0.28, 12, TBLU)
    for sx in (-1, 1): b.cyl((sx * 0.95, 0, 0.30), (sx * 0.99, 0, 0.30), 0.22, 0.22, 10, WHT)
    for x in (-0.55, 0.0, 0.55): b.cyl((x - 0.04, 0, 0.30), (x + 0.04, 0, 0.30), 0.295, 0.295, 12, TRED)   # red cord wraps
    b.cyl((-0.85, 0.40, 0.20), (0.85, 0.40, 0.20), 0.20, 0.20, 10, TGREY)       # a second, smaller roll
    for i in range(5):
        y = -0.40 - i * 0.0
        b.cyl((-1.05, -0.36 - 0.02 * i, 0.05 + 0.0), (1.05, -0.36 - 0.02 * i, 0.05), 0.045, 0.04, 6, BAMB)
    for i in range(4):
        b.cyl((-1.02, -0.36 + 0.09 * (i - 1.5) * 0.0, 0.15 + 0.0), (1.02, -0.36, 0.15), 0.045, 0.04, 6, BAMB) if i == 0 else None
    for x in (-0.6, 0.6): b.box((x, -0.36, 0.10), (0.05, 0.14, 0.15), TAN)       # lashings
    return b.finish('PM_J02_RolledTarpBamboo')

def j03_barrier():
    b = Builder()
    tilt = Matrix.Rotation(math.radians(-24), 3, 'X')
    def P(x, y, z): return Vector((0, -0.35, 0.10)) + tilt @ Vector((x, y, z))
    w = 2.0; hgt = 0.9
    for sx in (-1, 1): b.beam(P(sx * w / 2, 0, 0), P(sx * w / 2, 0, hgt), 0.05, 0.05, YEL, 0.01)
    for z in (0.02, hgt - 0.02): b.beam(P(-w / 2, 0, z), P(w / 2, 0, z), 0.05, 0.05, YEL, 0.01)
    for k in range(11):
        x = -w / 2 + (k + 0.5) * w / 11
        b.beam(P(x, 0, 0.02), P(x, 0, hgt - 0.02), 0.025, 0.025, YEL)
    for k in range(5):                                                               # black hazard bars on the lower rail
        x = -0.8 + k * 0.4
        b.beam(P(x - 0.08, 0, 0.12), P(x + 0.08, 0, 0.28), 0.03, 0.06, BLK)
    for sx in (-1, 1): b.beam(P(sx * w / 2, 0, hgt), P(sx * w / 2 + sx * 0.05, 0.40, 0.0 + 0.30), 0.04, 0.04, STEEL)   # folded foot
    b.box((0.55, 0.30, 0.08), (0.5, 0.35, 0.16), TBLU)                              # rolled tarp it was dragged with
    return b.finish('PM_J03_FallenYellowBarrier')

def j04_basins():
    b = Builder()
    cols = [PINK, BLU, ORG, GRN, TEAL]
    for k, x in enumerate((-0.76, -0.38, 0.0, 0.38, 0.76)):
        c = cols[k % 5]
        for s in range(3):
            z0 = 0.02 + s * 0.20
            b.cyl((x, 0, z0), (x, 0, z0 + 0.22), 0.20 + 0.0 * s, 0.26, 10, c if s % 2 == 0 else cols[(k + 2) % 5], caps=False)
        b.cyl((x, 0, 0.02), (x, 0, 0.03), 0.20, 0.20, 10, c)
    b.box((0.0, 0.45, 0.07), (1.9, 0.14, 0.14), DWOOD)                               # the board they were stacked on
    return b.finish('PM_J04_PlasticBasinRow')

def j05_sacks():
    b = Builder()
    for x, y, z, col in ((-0.55, 0, 0.19, SACK), (0.0, 0.05, 0.20, TAN), (0.55, 0, 0.19, SACK), (-0.27, 0.0, 0.55, TAN), (0.28, 0.03, 0.54, SACK)):
        b.sphere((x, y, z), 0.30, col, sy=0.8, sz=0.62, seg=(8, 5))
    for x in (-0.55, 0.55): b.box((x, -0.22, 0.30), (0.12, 0.04, 0.05), BLK)         # tied necks
    b.box((0.05, -0.05, 0.84), (0.55, 0.42, 0.34), CREAM, 0.02)                      # carton on top
    b.box((0.05, -0.05, 0.86), (0.56, 0.06, 0.36), TAN)
    b.box((-0.55, 0.50, 0.14), (0.5, 0.35, 0.28), TAN, 0.015)
    return b.finish('PM_J05_SackBoxPile')

# ---------------------------------------------------------------- GROUP B: slide-under (lowest face 1.2 m or higher)
def rack_post_pair(b, hx, top):
    for sx in (-1, 1):
        b.beam((sx * hx, 0, 0), (sx * hx, 0, top), 0.09, 0.09, DWOOD, 0.01)
        b.box((sx * hx, 0, 0.04), (0.28, 0.4, 0.08), WOOD)                            # feet
        b.beam((sx * hx, -0.2, 0.05), (sx * hx, 0, 0.7), 0.05, 0.05, WOOD)

def shirt(b, x, y, top, col, w=0.40, h=0.50):
    b.box((x, y, top - h / 2), (w, 0.05, h), col, 0.01)
    b.box((x - w / 2 - 0.07, y, top - 0.10), (0.16, 0.05, 0.17), col)
    b.box((x + w / 2 + 0.07, y, top - 0.10), (0.16, 0.05, 0.17), col)
    b.box((x, y - 0.026, top - 0.03), (0.14, 0.01, 0.05), WHT)                      # collar

def pants(b, x, y, top, col, h=0.54):
    for s in (-1, 1): b.box((x + s * 0.085, y, top - h / 2), (0.16, 0.05, h), col, 0.01)
    b.box((x, y, top - 0.04), (0.34, 0.05, 0.10), col)

def s01_clothes_rack():
    b = Builder()
    top = 2.05; rail = 1.80
    rack_post_pair(b, 1.28, top)
    b.beam((-1.30, 0, top), (1.30, 0, top), 0.07, 0.07, BAMB)                        # top crossbar
    b.beam((-1.28, 0, rail), (1.28, 0, rail), 0.035, 0.035, STEEL)                  # hanger rail
    cols = [RED, YEL, BLU, TEAL, PINK, NAVY, GRN, ORG, PURP, WHT]
    k = 0
    for row, y in enumerate((-0.07, 0.10)):
        x = -1.08 + row * 0.12
        while x < 1.12:
            c = cols[k % len(cols)]
            if k % 3 == 2: pants(b, x, y, rail - 0.02, [NAVY, DGREY, BLU][k % 3 % 3 if False else (k // 3) % 3])
            else: shirt(b, x, y, rail - 0.02, c)
            b.beam((x, y, rail), (x, y, rail - 0.04), 0.02, 0.02, LGREY)
            x += 0.27; k += 1
    for i in range(9):                                                               # bunting along the crossbar
        x = -1.2 + i * 0.30
        b.box((x, -0.06, top - 0.10), (0.16, 0.02, 0.17), [RED, YEL, BLU, GRN][i % 4], rot=Matrix.Rotation(math.radians(45), 3, 'Y'))
    return b.finish('PM_S01_HangingClothesRack')

def s02_umbrella():
    b = Builder()
    b.box((-1.30, 0.0, 0.07), (0.55, 0.55, 0.14), DGREY, 0.02)                      # weighted base
    b.cyl((-1.30, 0, 0.14), (-1.30, 0, 2.35), 0.045, 0.045, 8, STEEL)
    b.beam((-1.30, 0, 2.30), (-0.15, 0, 2.62), 0.05, 0.05, STEEL)                   # arm over the lane
    b.umbrella(0.0, 0.0, 1.40, 2.75, 1.40, [RED, WHT, YEL, BLU, RED, WHT, GRN, ORG])
    for k in range(4):                                                               # spokes under the canopy
        a = k * math.pi / 2 + math.pi / 4
        b.beam((0, 0, 2.60), (math.cos(a) * 1.22, math.sin(a) * 1.22, 1.45), 0.03, 0.03, STEEL)
    b.cyl((0, 0, 1.4), (0, 0, 1.43), 1.405, 1.405, 8, TRED)
    return b.finish('PM_S02_LowUmbrellaCanopy')

def s03_tarp_awning():
    b = Builder()
    for sx in (-1, 1):
        b.beam((sx * 1.30, -0.75, 0), (sx * 1.30, -0.75, 2.20), 0.07, 0.07, BAMB)
        b.beam((sx * 1.30, 0.75, 0), (sx * 1.30, 0.75, 2.20), 0.07, 0.07, BAMB)
    n = 8
    for i in range(n):
        x0 = -1.40 + i * 2.8 / n; x1 = x0 + 2.8 / n
        def zt(x): return 1.40 + 0.55 * (abs(x) / 1.4) ** 2
        zm = zt((x0 + x1) / 2)
        col = TBLU if i % 3 != 1 else TGREY
        b.box(((x0 + x1) / 2, 0, zm), (2.8 / n + 0.01, 1.7, 0.04), col, rot=Matrix.Rotation(-math.atan2(zt(x1) - zt(x0), 2.8 / n), 3, 'Y'))
    for sx in (-1, 1): b.beam((sx * 1.30, -0.75, 2.15), (sx * 1.30, 0, 1.96), 0.03, 0.03, TAN)
    b.box((0.0, -0.86, 1.36), (2.5, 0.03, 0.10), TBLU)                              # hem
    return b.finish('PM_S03_SaggingTarpAwning')

def s04_banner():
    b = Builder()
    for sx in (-1, 1):
        b.beam((sx * 1.32, 0, 0), (sx * 1.32, 0, 2.35), 0.08, 0.08, DWOOD, 0.01)
        b.box((sx * 1.32, 0, 0.04), (0.28, 0.4, 0.08), WOOD)
    b.beam((-1.34, 0, 2.20), (1.34, 0, 2.20), 0.04, 0.04, TAN)
    b.box((0, -0.03, 1.58), (2.4, 0.04, 0.72), WHT, 0.01, face_map={'-y': R_(BANNER1, 0, 2, -1.2, 1.2, 1.22, 1.94), '+y': R_(BANNER1, 0, 2, 1.2, -1.2, 1.22, 1.94)})
    for x in (-1.10, -0.40, 0.40, 1.10): b.beam((x, 0, 2.20), (x, -0.03, 1.94), 0.015, 0.015, TAN)
    for i in range(8):                                                               # colourful bunting
        x = -1.2 + i * 0.34
        b.box((x, -0.06, 2.10), (0.15, 0.02, 0.16), [YEL, RED, BLU, GRN][i % 4], rot=Matrix.Rotation(math.radians(45), 3, 'Y'))
    return b.finish('PM_S04_HangingBanner')

# ---------------------------------------------------------------- GROUP C: full-lane blockers
def w01_tricycle():
    b = Builder()
    body = TRED
    wheel(b, 0.52, -0.82, 0.27, 0.11); wheel(b, 0.52, 0.62, 0.27, 0.13); wheel(b, -0.55, 0.40, 0.27, 0.13)
    b.box((0.52, 0.0, 0.52), (0.34, 1.0, 0.28), body, 0.03)
    b.box((0.52, -0.25, 0.78), (0.32, 0.55, 0.24), body, 0.04)
    b.box((0.52, 0.30, 0.80), (0.30, 0.55, 0.10), BLK, 0.02)
    b.beam((0.52, -0.82, 0.30), (0.52, -0.62, 0.98), 0.07, 0.07, STEEL)
    b.box((0.52, -0.62, 1.03), (0.72, 0.06, 0.06), BLK)
    b.sphere((0.52, -0.72, 0.90), 0.10, YEL, seg=(6, 4))
    b.box((-0.50, 0.12, 0.58), (0.92, 1.55, 0.62), TBLU if False else YEL, 0.04)     # sidecar body
    b.box((-0.50, -0.62, 0.78), (0.92, 0.05, 0.30), WHT)                             # front panel
    b.box((-0.50, 0.12, 0.92), (0.80, 1.25, 0.06), BLK)                              # seat bench
    for sx, sy in ((-0.93, -0.58), (-0.07, -0.58), (-0.93, 0.80), (-0.07, 0.80)):
        b.beam((sx, sy, 0.88), (sx, sy, 1.55), 0.045, 0.045, STEEL)
    b.box((0.0, 0.10, 1.62), (1.80, 1.75, 0.09), RED, 0.03)                          # shared roof
    b.box((0.0, 0.10, 1.57), (1.80, 1.75, 0.03), WHT)
    b.box((-0.50, 0.95, 0.45), (0.8, 0.04, 0.2), BLK)
    b.box((0.0, 1.0, 0.30), (0.40, 0.03, 0.2), YEL, face_map={'+y': R_(PLATE2, 0, 2, -0.2, 0.2, 0.2, 0.4)})
    b.box((-0.50, 0.12, 1.00), (0.85, 0.9, 0.30), SACK, 0.05)                        # sack of goods on the seat
    return b.finish('PM_W01_ParkedTricycle')

def w02_motorcycles():
    b = Builder()
    moto(b, -0.88, 0.0, BLU, True, RED)
    moto(b, 0.0, 0.1, RED, True, YEL)
    moto(b, 0.88, -0.05, DGREY, True, TEAL)
    return b.finish('PM_W02_MotorcycleRow')

def w03_multicab():
    b = Builder()
    L = 3.0
    for sx in (-1, 1):
        for y in (-0.9, 1.1): wheel(b, sx * 0.72, y, 0.30, 0.14)
    b.box((0, 0, 0.60), (1.42, L, 0.32), MGRN, 0.03)                                 # chassis / bed floor
    b.box((0, 0.95, 1.12), (1.42, 1.15, 0.78), MGRN, 0.05)                           # cab
    b.box((0, 0.95, 1.62), (1.46, 1.22, 0.10), WHT, 0.03)                            # roof
    b.box((0, 0.36, 1.25), (1.0, 0.03, 0.42), DGREY)                                 # rear cab window
    for sx in (-1, 1): b.beam((sx * 0.62, 0.40, 0.86), (sx * 0.62, 0.40, 1.60), 0.05, 0.05, STEEL)
    # bed rails with wire-mesh bars
    for sx in (-1, 1):
        b.beam((sx * 0.70, -1.45, 0.98), (sx * 0.70, 0.30, 0.98), 0.04, 0.04, STEEL)
        for k in range(8): b.beam((sx * 0.70, -1.40 + k * 0.23, 0.76), (sx * 0.70, -1.40 + k * 0.23, 0.98), 0.02, 0.02, STEEL)
    b.beam((-0.70, -1.46, 0.98), (0.70, -1.46, 0.98), 0.04, 0.04, STEEL)
    b.box((0, -1.52, 0.50), (1.45, 0.10, 0.14), STEEL)                              # rear bumper
    for sx in (-1, 1): b.box((sx * 0.58, -1.50, 0.78), (0.20, 0.04, 0.12), RED)
    b.box((0, -1.52, 0.68), (0.34, 0.03, 0.17), WHT, face_map={'-y': R_(PLATE1, 0, 2, -0.17, 0.17, 0.595, 0.765)})
    b.box((-0.2, -0.60, 1.20), (0.78, 0.62, 0.52), RED, 0.04)                       # cooler box load
    b.box((-0.2, -0.60, 1.47), (0.80, 0.64, 0.05), WHT)
    b.box((0.35, 0.00, 1.18), (0.50, 0.5, 0.45), SACK, 0.04)
    b.sphere((0.35, -0.55, 1.20), 0.2, WMEL, sz=0.9)
    return b.finish('PM_W03_GreenMulticab')

def w04_vendor_cart():
    b = Builder()
    for sx in (-1, 1): wheel(b, sx * 0.88, 0.1, 0.36, 0.08)
    b.box((0, 0.1, 0.78), (1.55, 1.15, 0.10), WOOD, 0.015)                           # bed
    for sx, sy in ((-0.72, -0.40), (0.72, -0.40), (-0.72, 0.60), (0.72, 0.60)):
        b.beam((sx, sy, 0.0), (sx, sy, 0.78), 0.07, 0.07, DWOOD)
    for sx in (-1, 1): b.beam((sx * 0.62, -0.55, 0.85), (sx * 0.62, -1.15, 0.72), 0.05, 0.05, DWOOD)   # push handles
    b.beam((-0.62, -1.15, 0.72), (0.62, -1.15, 0.72), 0.05, 0.05, DWOOD)
    for sx in (-1, 1): b.box((sx * 0.76, 0.1, 1.00), (0.04, 1.15, 0.30), DWOOD)
    # the load: stacked boxes, a blue tarp bundle, baskets
    b.box((-0.35, 0.12, 1.10), (0.78, 0.7, 0.50), TAN, 0.02); b.box((-0.35, 0.12, 1.36), (0.8, 0.72, 0.05), CREAM)
    b.box((0.38, 0.0, 1.05), (0.62, 0.6, 0.40), CREAM, 0.02)
    b.box((-0.25, 0.10, 1.65), (0.62, 0.55, 0.42), TAN, 0.02)
    b.cyl((0.30, 0.15, 1.45), (0.30, 0.15, 1.75), 0.24, 0.2, 10, TBLU)
    b.cyl((0.30, 0.15, 1.75), (0.30, 0.15, 1.80), 0.2, 0.2, 10, WHT)
    b.beam((-0.70, -0.38, 1.0), (0.70, -0.38, 1.75), 0.03, 0.03, TRED)             # lashing
    b.cyl((0.45, -0.25, 1.28), (0.45, -0.25, 1.45), 0.20, 0.25, 10, ORG, caps=False)   # basket
    return b.finish('PM_W04_LoadedVendorCart')

def w05_fruit_stall():
    b = Builder()
    b.box((0, 0, 0.48), (2.05, 1.0, 0.92), DWOOD, 0.015)
    b.box((0, -0.505, 0.45), (1.95, 0.02, 0.62), TEAL)                               # cloth skirt
    b.box((0, 0, 0.96), (2.15, 1.10, 0.06), WOOD, 0.01)                              # top board
    crate(b, -0.55, -0.2, 0.0, BLU, 0.6, 0.4, 0.3); crate(b, 0.55, -0.2, 0.0, RED, 0.6, 0.4, 0.3)
    orange_pile(b, -0.70, -0.05, 0.99, ORFR, 0.085, 3)
    orange_pile(b, -0.05, -0.05, 0.99, APL, 0.08, 3)
    for k in range(4): b.box((0.62 + (k % 2) * 0.12, -0.05 + (k // 2) * 0.14, 1.02 + 0.03 * k), (0.34, 0.07, 0.06), BAN, rot=Matrix.Rotation(math.radians(20 * k - 30), 3, 'Z'))
    b.sphere((0.75, 0.32, 1.18), 0.19, WMEL, sz=0.9); b.sphere((0.35, 0.34, 1.16), 0.17, WMEL, sz=0.9)
    b.beam((-0.95, 0.30, 0.0), (-0.95, 0.30, 2.40), 0.05, 0.05, BAMB)               # side poles carry the umbrella arm
    b.cyl((0.0, 0.40, 0.98), (0.0, 0.40, 2.55), 0.05, 0.05, 8, STEEL)
    b.umbrella(0.0, 0.40, 2.12, 2.85, 1.25, [GRN, WHT, YEL, WHT, GRN, WHT, YEL, WHT])
    b.beam((-0.95, -0.40, 0.96), (-0.95, -0.40, 1.28), 0.02, 0.02, WOOD); b.box((-0.95, -0.42, 1.25), (0.2, 0.02, 0.13), CREAM)
    return b.finish('PM_W05_FruitStallUmbrella')

def w06_jeepney():
    b = Builder()
    L = 5.0
    for sx in (-1, 1):
        for y in (-1.6, 1.5): wheel(b, sx * 0.88, y, 0.36, 0.2)
    b.box((0, 0, 0.78), (1.98, L, 0.86), WHT, 0.03)                                  # lower body
    b.box((0, 0, 0.55), (2.00, L + 0.01, 0.16), BLU)                                 # blue skirt stripe
    b.box((0, 0, 1.25), (1.98, L, 0.14), BLU)                                        # window belt
    b.box((0, 0.10, 1.80), (1.96, L - 0.2, 0.10), BLU, 0.02)                         # roof
    for sx in (-1, 1):
        for y in (-2.4, -0.4, 1.4, 2.4): b.beam((sx * 0.96, y, 1.30), (sx * 0.96, y, 1.78), 0.07, 0.07, WHT)
        b.box((sx * 0.975, 0.0, 1.52), (0.02, L - 0.6, 0.30), DGREY)                # side windows
    b.box((0, -L / 2 + 0.01, 1.38), (1.70, 0.03, 0.80), DGREY)                       # open rear, dark inside
    b.box((0, -L / 2 + 0.14, 0.98), (1.5, 0.30, 0.10), RED)                          # rear bench
    b.box((0, -L / 2 - 0.05, 0.40), (2.0, 0.14, 0.18), STEEL)                        # bumper
    for sx in (-1, 1): b.box((sx * 0.80, -L / 2 - 0.01, 0.80), (0.22, 0.04, 0.14), RED)
    b.box((0, -L / 2 - 0.02, 0.68), (0.36, 0.03, 0.18), WHT, face_map={'-y': R_(PLATE1, 0, 2, -0.18, 0.18, 0.59, 0.77)})
    b.beam((0.82, -L / 2 - 0.08, 0.50), (0.82, -L / 2 - 0.08, 1.80), 0.04, 0.04, STEEL)   # rear ladder
    for z in (0.7, 0.95, 1.2, 1.45, 1.7): b.beam((0.82, -L / 2 - 0.08, z), (0.55, -L / 2 - 0.08, z), 0.03, 0.03, STEEL)
    b.box((0, -0.5, 2.05), (1.5, 1.6, 0.40), TAN, 0.04)                              # roof luggage
    b.box((0, -0.5, 2.28), (1.55, 1.65, 0.10), TBLU)
    b.box((0, 0.1, 1.90), (1.9, 0.04, 0.06), STEEL)
    return b.finish('PM_W06_ParkedJeepney')

# ---------------------------------------------------------------- GROUP D: loose produce (stumble)
def t01a_banana():
    b = Builder()
    for k in range(3):
        a = math.radians(k * 120 + 15)
        b.box((math.cos(a) * 0.20, math.sin(a) * 0.20, 0.03), (0.34, 0.12, 0.03), BAN, rot=Matrix.Rotation(a, 3, 'Z'))
        b.box((math.cos(a) * 0.40, math.sin(a) * 0.40, 0.035), (0.10, 0.08, 0.04), CREAM, rot=Matrix.Rotation(a + 0.3, 3, 'Z'))
    b.box((0.0, 0.0, 0.05), (0.20, 0.5, 0.10), BAN, rot=Matrix.Rotation(0.5, 3, 'Z'), bevel=0.02)       # a whole banana in the middle
    b.box((0.05, -0.28, 0.07), (0.08, 0.1, 0.08), DWOOD, rot=Matrix.Rotation(0.5, 3, 'Z'))
    b.box((-0.35, 0.28, 0.07), (0.16, 0.40, 0.09), BAN, rot=Matrix.Rotation(-0.8, 3, 'Z'), bevel=0.02)
    b.box((0.40, 0.2, 0.07), (0.16, 0.40, 0.09), BAN, rot=Matrix.Rotation(1.1, 3, 'Z'), bevel=0.02)
    return b.finish('PM_T01a_BananaPeel')

def t01b_cabbage():
    b = Builder()
    for x, y, r in ((0.0, 0.0, 0.20), (-0.34, 0.26, 0.17), (0.32, 0.22, 0.18), (0.05, -0.38, 0.16)):
        b.sphere((x, y, r), r, CAB, seg=(8, 5))
        b.sphere((x, y, r + 0.02), r * 0.78, GRN if r > 0.17 else DGRN, seg=(7, 4))
    for k in range(4): b.box((-0.5 + k * 0.3, 0.45 - (k % 2) * 0.1, 0.015), (0.18, 0.14, 0.02), GRN, rot=Matrix.Rotation(k * 1.1, 3, 'Z'))
    return b.finish('PM_T01b_Cabbage')

def t01c_watermelon():
    b = Builder()
    b.sphere((0.0, 0.0, 0.26), 0.28, WMEL, sy=1.2, sz=0.95, seg=(10, 6))
    b.cyl((-0.1, 0.3, 0.0), (-0.1, 0.3, 0.02), 0.2, 0.2, 10, WMRED)               # a cracked slice
    b.sphere((-0.38, 0.30, 0.10), 0.14, WMEL, sy=1.0, sz=0.8)
    b.box((0.34, -0.2, 0.05), (0.30, 0.20, 0.10), WMRED, rot=Matrix.Rotation(0.4, 3, 'Z'), bevel=0.02)
    b.box((0.34, -0.2, 0.0), (0.32, 0.22, 0.03), WMEL, rot=Matrix.Rotation(0.4, 3, 'Z'))
    return b.finish('PM_T01c_Watermelon')

def t01d_rolled_fruit():
    b = Builder(); random.seed(7)
    crate(b, 0.0, 0.50, 0.0, BLU, 0.6, 0.42, 0.3)                                    # the crate that tipped over, lying open
    for k in range(10):
        y = 0.25 - k * 0.10; x = math.sin(k * 1.3) * 0.28
        b.sphere((x, y, 0.085), 0.085, [ORFR, APL, ORFR, ORFR, APL][k % 5], seg=(6, 4))
    b.sphere((0.2, -0.78, 0.085), 0.085, ORFR, seg=(6, 4))
    return b.finish('PM_T01d_RolledFruit')

# ---------------------------------------------------------------- export
makers = [j01_crates, j02_tarp_bamboo, j03_barrier, j04_basins, j05_sacks, s01_clothes_rack, s02_umbrella, s03_tarp_awning, s04_banner,
          w01_tricycle, w02_motorcycles, w03_multicab, w04_vendor_cart, w05_fruit_stall, w06_jeepney,
          t01a_banana, t01b_cabbage, t01c_watermelon, t01d_rolled_fruit]
for mk in makers:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ob = mk()
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    dims = tuple(round(x, 2) for x in ob.dimensions)
    zs = [v.co.z for v in ob.data.vertices]
    print('BUILT', ob.name, dims, 'z', round(min(zs), 2), round(max(zs), 2), 'tris', sum(len(p.vertices) - 2 for p in ob.data.polygons))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, ob.name + '.blend'))
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + '.fbx'), use_selection=True, axis_forward='-Z', axis_up='Y',
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE', bake_space_transform=True,
                             object_types={'MESH'}, add_leaf_bones=False, mesh_smooth_type='FACE', path_mode='STRIP')
