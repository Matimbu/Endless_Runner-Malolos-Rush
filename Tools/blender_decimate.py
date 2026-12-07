# 7 Dec 2026 (Claude Code): decimate an exported Unity preview mesh (Editor/PreviewMeshSimplify.cs format) in Blender, keeping UVs,
# vertex colours, bone weights and the submesh (material) split. Usage:
#   blender -b --factory-startup --python Tools/blender_decimate.py -- in.bin out.bin target_tris
import bpy, bmesh, sys, struct
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst, target = argv[0], argv[1], int(argv[2])
HEAD_SHARE = float(argv[3]) if len(argv) > 3 else .2

with open(src, "rb") as f:
    data = f.read()
off = 0
def take(fmt, count):
    global off
    size = struct.calcsize("<" + fmt) * count
    arr = np.frombuffer(data, dtype=("<f4" if fmt == "f" else "<i4"), count=count, offset=off)
    off += size
    return arr
nv, nsub = struct.unpack_from("<ii", data, 0); off = 8
counts = list(take("i", nsub))
pos = take("f", nv * 3).reshape(nv, 3)
nrm = take("f", nv * 3).reshape(nv, 3)
uv = take("f", nv * 2).reshape(nv, 2)
col = take("f", nv * 4).reshape(nv, 4)
bone = take("i", nv * 4).reshape(nv, 4)
wt = take("f", nv * 4).reshape(nv, 4)
tris, mats = [], []
for s, c in enumerate(counts):
    ix = take("i", c).reshape(-1, 3)
    tris.append(ix); mats.append(np.full(len(ix), s, dtype=np.int32))
tris = np.concatenate(tris); mats = np.concatenate(mats)
print("in:", nv, "verts", len(tris), "tris", nsub, "parts")

# Unity is left-handed (x mirrored vs Blender); geometry only needs to be consistent, so keep coordinates as they are.
me = bpy.data.meshes.new("m")
me.vertices.add(nv); me.vertices.foreach_set("co", pos.ravel())
me.loops.add(len(tris) * 3); me.loops.foreach_set("vertex_index", tris.ravel())
me.polygons.add(len(tris))
me.polygons.foreach_set("loop_start", np.arange(0, len(tris) * 3, 3, dtype=np.int32))
me.polygons.foreach_set("material_index", mats)
me.update(calc_edges=True)
for s in range(nsub):
    me.materials.append(bpy.data.materials.new("part%d" % s))
uvl = me.uv_layers.new(name="uv")
uvl.data.foreach_set("uv", uv[tris.ravel()].ravel())
ca = me.color_attributes.new("col", "FLOAT_COLOR", "POINT")
ca.data.foreach_set("color", col.ravel())
ob = bpy.data.objects.new("o", me); bpy.context.scene.collection.objects.link(ob)
nb = int(bone.max()) + 1
groups = [ob.vertex_groups.new(name="b%d" % b) for b in range(nb)]
for k in range(4):
    for b in range(nb):
        sel = np.where((bone[:, k] == b) & (wt[:, k] > 0))[0]
        if len(sel):
            # add per vertex weight (vertex_groups.add takes one weight per call: group indices by weight value is slow, so loop)
            g = groups[b]
            for i, w in zip(sel.tolist(), wt[sel, k].tolist()):
                g.add([i], w, "ADD")

# weld the split seam vertices so decimation sees one surface (UVs stay per corner, so seams survive)
bm = bmesh.new(); bm.from_mesh(me)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth = True
before = len(me.polygons)
# protect what the eye reads in a close-up: the head (top 20% of the body: face texture, eyes, mouth) and every UV seam
# (vertices whose corners carry different UVs), so the texture never slides across a seam
nl0 = len(me.loops)
lv0 = np.empty(nl0, dtype=np.int32); me.loops.foreach_get("vertex_index", lv0)
luv0 = np.empty(nl0 * 2, dtype=np.float32); me.uv_layers["uv"].data.foreach_get("uv", luv0); luv0 = luv0.reshape(-1, 2)
nv1 = len(me.vertices)
umin = np.full((nv1, 2), 1e9, np.float32); umax = np.full((nv1, 2), -1e9, np.float32)
np.minimum.at(umin, lv0, luv0); np.maximum.at(umax, lv0, luv0)
seam = (umax - umin).max(axis=1) > 1e-4
co1 = np.empty(nv1 * 3, dtype=np.float32); me.vertices.foreach_get("co", co1); co1 = co1.reshape(-1, 3)
ymin, ymax = co1[:, 2].min(), co1[:, 2].max()   # these preview meshes stand along +z (checked against world up in Unity)
head = co1[:, 2] > ymax - (ymax - ymin) * HEAD_SHARE
prot = ob.vertex_groups.new(name="protect")
ids = np.where(seam | head)[0].tolist()
prot.add(ids, 1.0, "REPLACE")
print("protected verts:", len(ids), "seam", int(seam.sum()), "head", int(head.sum()), "of", nv1)
mod = ob.modifiers.new("dec", "DECIMATE"); mod.decimate_type = "COLLAPSE"; mod.ratio = min(1.0, target / before); mod.use_collapse_triangulate = True
mod.vertex_group = "protect"; mod.invert_vertex_group = True; mod.vertex_group_factor = 1000.0
bpy.context.view_layer.objects.active = ob; ob.select_set(True)
bpy.ops.object.modifier_apply(modifier="dec")
me = ob.data
print("welded faces", before, "-> after", len(me.polygons))

# back to Unity vertices: one per (vertex, uv, normal) corner combination
nl = len(me.loops)
lv = np.empty(nl, dtype=np.int32); me.loops.foreach_get("vertex_index", lv)
luv = np.empty(nl * 2, dtype=np.float32); me.uv_layers["uv"].data.foreach_get("uv", luv); luv = luv.reshape(-1, 2)
lnr = np.empty(nl * 3, dtype=np.float32); me.corner_normals.foreach_get("vector", lnr); lnr = lnr.reshape(-1, 3)
vco = np.empty(len(me.vertices) * 3, dtype=np.float32); me.vertices.foreach_get("co", vco); vco = vco.reshape(-1, 3)
vcol = np.empty(len(me.vertices) * 4, dtype=np.float32); me.color_attributes["col"].data.foreach_get("color", vcol); vcol = vcol.reshape(-1, 4)
# top-4 weights per vertex
vb = np.zeros((len(me.vertices), 4), np.int32); vw = np.zeros((len(me.vertices), 4), np.float32)
for v in me.vertices:
    gs = sorted(((g.weight, int(ob.vertex_groups[g.group].name[1:])) for g in v.groups if ob.vertex_groups[g.group].name.startswith("b")), reverse=True)[:4]
    s = sum(w for w, _ in gs) or 1.0
    for k, (w, b) in enumerate(gs): vb[v.index, k] = b; vw[v.index, k] = w / s
key = np.concatenate([lv[:, None].astype(np.float64), np.round(luv, 5), np.round(lnr, 3)], axis=1)
uniq, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
inv = inv.ravel()
out_v = lv[first]
pmat = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("material_index", pmat)
ploop = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_start", ploop)
ptot = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_total", ptot)
assert (ptot == 3).all(), "not all triangles"
corner = inv[(ploop[:, None] + np.arange(3)[None, :])]
with open(dst, "wb") as f:
    f.write(struct.pack("<ii", len(out_v), nsub))
    parts = [corner[pmat == s] for s in range(nsub)]
    for p in parts: f.write(struct.pack("<i", p.size))
    f.write(vco[out_v].astype("<f4").tobytes())
    f.write(lnr[first].astype("<f4").tobytes())
    f.write(luv[first].astype("<f4").tobytes())
    f.write(vcol[out_v].astype("<f4").tobytes())
    f.write(vb[out_v].astype("<i4").tobytes())
    f.write(vw[out_v].astype("<f4").tobytes())
    for p in parts: f.write(p.astype("<i4").tobytes())
print("out:", len(out_v), "verts", int(sum(p.shape[0] for p in parts)), "tris")
