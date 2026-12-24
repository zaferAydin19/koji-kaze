# KOJI KAZE R1 — Koji V001 rig prototipi (Blender 3.4, arka plan).
# Kullanım: blender -b --factory-startup --python r1_build_rig.py -- <working.glb> <out.blend>
# Girdi GLB yalnızca okunur. Geometri yeniden modellenmez: yalnızca dönüş + ölçek uygulanır
# (karakter -Y'ye bakar, +X = karakterin solu, boy 1,6 birim, ayak tabanı z = 0).
import bpy, bmesh, sys, os, math, json
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT_BLEND = argv[0], argv[1]
SCALE = 3.2                      # 0,5 birim -> 1,6 birim
REPORT = {}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
obj = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
obj.name = "Koji_V001"; obj.data.name = "Koji_V001_Mesh"
T = Matrix.Translation((0, 0, 0.25 * SCALE)) @ Matrix.Rotation(math.radians(-90), 4, "Z") @ Matrix.Scale(SCALE, 4)
obj.data.transform(T @ obj.matrix_world)
obj.matrix_world = Matrix.Identity(4)
me = obj.data
NV = len(me.vertices)
co = np.array([v.co[:] for v in me.vertices])
REPORT["verts"] = NV; REPORT["tris"] = len(me.polygons)
REPORT["bounds"] = [co.min(0).round(4).tolist(), co.max(0).round(4).tolist()]

# ------------------------------------------------------------------ adalar (UV dikişleri konumla birleştirilerek)
parent = list(range(NV))
def find(a):
    while parent[a] != a:
        parent[a] = parent[parent[a]]; a = parent[a]
    return a
def union(a, b):
    ra, rb = find(a), find(b)
    if ra != rb: parent[ra] = rb
for e in me.edges: union(e.vertices[0], e.vertices[1])
kd = KDTree(NV)
for i, p in enumerate(co): kd.insert(p, i)
kd.balance()
for i, p in enumerate(co):
    for (_, j, _) in kd.find_range(p, 1e-5): union(i, j)
groups = {}
for i in range(NV): groups.setdefault(find(i), []).append(i)
islands = sorted(groups.values(), key=lambda g: -len(g))

# ------------------------------------------------------------------ doku rengi (kafa bandını saçtan ayırmak için)
img = None
for m in me.materials:
    for n in m.node_tree.nodes:
        if n.type == "TEX_IMAGE" and n.image: img = n.image
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
uvl = me.uv_layers.active.data
vcol = np.zeros((NV, 3)); vcnt = np.zeros(NV)
for l in me.loops:
    u, v = uvl[l.index].uv
    x = min(W - 1, max(0, int(u * W))); y = min(H - 1, max(0, int(v * H)))
    vcol[l.vertex_index] += px[y, x, :3]; vcnt[l.vertex_index] += 1
vcol /= np.maximum(vcnt, 1)[:, None]

# ------------------------------------------------------------------ iskelet (son koordinatlarda; .L = +X)
B = {}  # ad -> (head, tail, parent)
def bone(name, h, t, par):
    B[name] = (Vector(h), Vector(t), par)
bone("Root", (0, 0, 0), (0, 0, 0.12), None)
bone("Hips", (0, -0.06, 0.40), (0, -0.06, 0.47), "Root")
bone("Spine", (0, -0.06, 0.47), (0, -0.06, 0.53), "Hips")
bone("Chest", (0, -0.06, 0.53), (0, -0.06, 0.60), "Spine")
bone("Neck", (0, -0.06, 0.60), (0, -0.07, 0.66), "Chest")
bone("Head", (0, -0.07, 0.66), (0, -0.07, 1.10), "Neck")
for s, k in (("L", 1), ("R", -1)):
    bone(f"Shoulder.{s}", (0.04 * k, -0.06, 0.59), (0.15 * k, -0.05, 0.60), "Chest")
    bone(f"UpperArm.{s}", (0.15 * k, -0.05, 0.60), (0.235 * k, -0.05, 0.53), f"Shoulder.{s}")
    bone(f"Forearm.{s}", (0.235 * k, -0.05, 0.53), (0.335 * k, -0.07, 0.425), f"UpperArm.{s}")
    bone(f"Hand.{s}", (0.335 * k, -0.07, 0.425), (0.41 * k, -0.09, 0.32), f"Forearm.{s}")
    bone(f"UpperLeg.{s}", (0.10 * k, -0.06, 0.37), (0.11 * k, -0.07, 0.20), "Hips")
    bone(f"LowerLeg.{s}", (0.11 * k, -0.07, 0.20), (0.12 * k, -0.06, 0.09), f"UpperLeg.{s}")
    bone(f"Foot.{s}", (0.12 * k, -0.06, 0.09), (0.13 * k, -0.17, 0.02), f"LowerLeg.{s}")
# saç: üç kısa zincir (2'şer kemik)
HAIR = {
    "Hair_Top": [(0, 0.0, 1.15), (0, 0.02, 1.36), (0, 0.06, 1.56)],
    "Hair_Back": [(0, 0.10, 1.12), (0, 0.26, 1.22), (0, 0.38, 1.30)],
    "Hair_Front": [(0, -0.22, 1.16), (0, -0.34, 1.08), (0, -0.42, 0.97)],
}
for n, pts in HAIR.items():
    bone(f"{n}_1", pts[0], pts[1], "Head"); bone(f"{n}_2", pts[1], pts[2], f"{n}_1")
bone("Scabbard", (0.0, 0.085, 0.55), (-0.30, 0.085, 0.79), "Chest")

# ------------------------------------------------------------------ ada sınıflandırması
def bbox(g):
    p = co[g]; return p.min(0), p.max(0), p.mean(0)
cls = {}
body = pants = hair = None
for gi, g in enumerate(islands):
    mn, mx, c = bbox(g)
    if hair is None and mx[2] > 1.3: hair = gi; cls[gi] = "hair"; continue
    if body is None and mn[2] < 0.35 and mx[2] > 1.0: body = gi; cls[gi] = "body"; continue
    if pants is None and mn[2] < 0.1 and mx[2] > 0.35: pants = gi; cls[gi] = "pants"; continue
    if mn[1] > 0.15 and mn[2] < 0.8: cls[gi] = "tail"; continue
    if mn[1] > 0.03 and mx[1] < 0.14: cls[gi] = "scabbard"; continue
    cls[gi] = "rigid"

# tail zincirleri: düğümden uzaklığa göre 3 eşit dilimin ağırlık merkezleri
KNOT = None
for gi, g in enumerate(islands):
    mn, mx, c = bbox(g)
    if cls[gi] == "rigid" and mn[2] > 0.9 and mn[1] > 0.15: KNOT = Vector(c)
TAILS = []
for gi, g in enumerate(islands):
    if cls[gi] != "tail": continue
    p = co[g]; d = np.linalg.norm(p - np.array(KNOT), axis=1)
    order = np.argsort(d); qs = np.array_split(order, 3)
    pts = [KNOT.copy()]
    for q in qs[:-1]: pts.append(Vector(p[q[-max(1, len(q) // 6):]].mean(0)))   # dilim sonu
    far = p[order[-max(5, len(order) // 20):]].mean(0); pts.append(Vector(far))
    side = "L" if p[:, 0].mean() > 0 else "R"
    TAILS.append((side, gi, pts))
for side, gi, pts in TAILS:
    prev = "Head"
    for k in range(3):
        n = f"BandTail.{side}_{k + 1}"; bone(n, pts[k], pts[k + 1], prev); prev = n

# ------------------------------------------------------------------ armature oluştur
arm_data = bpy.data.armatures.new("Koji_V001_Armature")
arm = bpy.data.objects.new("Koji_V001_Rig", arm_data)
bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
for n, (h, t, p) in B.items():
    eb = arm_data.edit_bones.new(n); eb.head = h; eb.tail = t; eb.roll = 0
for n, (h, t, p) in B.items():
    if p:
        eb = arm_data.edit_bones[n]; eb.parent = arm_data.edit_bones[p]
        eb.use_connect = (eb.parent.tail - eb.head).length < 1e-6
arm_data.edit_bones["Root"].use_deform = False
bpy.ops.object.mode_set(mode="OBJECT")
REPORT["bones"] = len(arm_data.bones)
REPORT["deform_bones"] = sum(1 for b in arm_data.bones if b.use_deform)

# ------------------------------------------------------------------ ağırlıklar
def seg_dist(P, a, b):
    ab = b - a; t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(P - (a + t[:, None] * ab), axis=1)
BA = {n: (np.array(h[:]), np.array(t[:])) for n, (h, t, p) in B.items()}
def exp_weights(P, names, sigma):
    D = np.stack([seg_dist(P, *BA[n]) for n in names], 1)
    W_ = np.exp(-(D - D.min(1, keepdims=True)) / sigma)
    # en fazla 4 etki
    if W_.shape[1] > 4:
        idx = np.argsort(-W_, 1)[:, 4:]
        np.put_along_axis(W_, idx, 0, 1)
    W_[W_ < 0.02] = 0
    return W_ / W_.sum(1, keepdims=True)
weights = {n: np.zeros(NV) for n in B if n != "Root"}
def add(idx, names, Wm, scale=None):
    for k, n in enumerate(names):
        w = Wm[:, k] if scale is None else Wm[:, k] * scale
        weights[n][idx] += w
SIDE = lambda s: [f"Shoulder.{s}", f"UpperArm.{s}", f"Forearm.{s}", f"Hand.{s}"]
TORSO = ["Hips", "Spine", "Chest", "Neck"]
SIGMA = 0.025

# gövde adası: baş bölgesi + gövde/kollar
g = np.array(islands[body]); P = co[g]
ell = ((P[:, 0] / 0.36) ** 2 + ((P[:, 1] + 0.06) / 0.32) ** 2 + ((P[:, 2] - 0.83) / 0.26) ** 2)
hw = np.clip((P[:, 2] - 0.585) / (0.635 - 0.585), 0, 1)
hw = hw * hw * (3 - 2 * hw) * (ell < 1.08)
# Kol maskesi: gövde yanı (|x| < 0,172) kol kemiklerinden etkilenmez; kol yüzeyi (|x| > 0,195) gövde
# altından (Hips/Spine) etkilenmez. Arada yumuşak geçiş. Yoksa omuz açılınca gövde yanı kanat gibi çekilir.
am = np.clip((np.abs(P[:, 0]) - 0.172) / (0.195 - 0.172), 0, 1); am = am * am * (3 - 2 * am)
am[P[:, 2] > 0.66] = 0
lowz = np.clip((P[:, 2] - 0.44) / (0.48 - 0.44), 0, 1)       # gömlek eteği (z < 0,44) genişler ama kol değildir
am *= lowz * lowz * (3 - 2 * lowz)
for side, sel in (("L", P[:, 0] > 0.03), ("R", P[:, 0] < -0.03), ("C", np.abs(P[:, 0]) <= 0.03)):
    if not sel.any(): continue
    Wt = exp_weights(P[sel], TORSO + ([f"Shoulder.{side}"] if side != "C" else []), SIGMA)
    add(g[sel], TORSO + ([f"Shoulder.{side}"] if side != "C" else []), Wt, (1 - hw[sel]) * (1 - am[sel]))
    if side != "C":
        names = ["Chest"] + SIDE(side)
        Wa = exp_weights(P[sel], names, SIGMA)
        add(g[sel], names, Wa, (1 - hw[sel]) * am[sel])
weights["Head"][g] += hw

# pantolon
g = np.array(islands[pants]); P = co[g]
for side, sel in (("L", P[:, 0] > 0.025), ("R", P[:, 0] < -0.025), ("C", np.abs(P[:, 0]) <= 0.025)):
    if side == "C": names = ["Hips", "UpperLeg.L", "UpperLeg.R"]
    else: names = ["Hips", f"UpperLeg.{side}", f"LowerLeg.{side}"]
    Wm = exp_weights(P[sel], names, SIGMA)
    add(g[sel], names, Wm)

# saç: bant (turuncu) baş kemiğine katı; mor saç uçları bant uzaklığına göre zincire
g = np.array(islands[hair]); P = co[g]; C = vcol[g]
orange = (C[:, 0] > 0.45) & (C[:, 0] > C[:, 1] * 1.45) & (C[:, 2] < 0.3)
REPORT["hair_band_verts"] = int(orange.sum()); REPORT["hair_verts"] = len(g)
kb = KDTree(int(orange.sum()))
for i, p in enumerate(P[orange]): kb.insert(p, i)
kb.balance()
dband = np.array([kb.find(p)[2] for p in P])
s = np.clip((dband - 0.05) / (0.22 - 0.05), 0, 1); hwt = s * s * (3 - 2 * s)
hwt[orange] = 0
HAIR_MAX = 0.85                                    # saç hiçbir zaman başın tamamen dışına çıkmaz
hwt *= HAIR_MAX
chains = list(HAIR.keys())
Dc = np.stack([np.minimum(seg_dist(P, *BA[f"{c}_1"]), seg_dist(P, *BA[f"{c}_2"])) for c in chains], 1)
which = Dc.argmin(1)
weights["Head"][g] += 1 - hwt
for ci, c in enumerate(chains):
    sel = which == ci
    if not sel.any(): continue
    names = [f"{c}_1", f"{c}_2"]
    Wm = exp_weights(P[sel], names, 0.05)
    add(g[sel], names, Wm, hwt[sel])

# kuyruklar: kendi zincirleri
for side, gi, pts in TAILS:
    g = np.array(islands[gi]); P = co[g]
    names = [f"BandTail.{side}_{k + 1}" for k in range(3)]
    add(g, names, exp_weights(P, names, 0.03))

# katı parçalar: ağırlık merkezine en yakın kemik (gövde, uzuv, baş)
RIGID_CANDIDATES = ["Hips", "Spine", "Chest", "Head", "Forearm.L", "Forearm.R", "Hand.L", "Hand.R",
                    "Foot.L", "Foot.R", "LowerLeg.L", "LowerLeg.R"]
rigid_report = []
for gi, gr in enumerate(islands):
    if cls[gi] not in ("rigid", "scabbard"): continue
    g = np.array(gr); c = co[g].mean(0)
    if cls[gi] == "scabbard": n = "Scabbard"
    else:
        n = min(RIGID_CANDIDATES, key=lambda b: seg_dist(c[None, :], *BA[b])[0])
    weights[n][g] += 1
    rigid_report.append(f"ada {gi:2d} ({len(g)} köşe, merkez {np.round(c, 3).tolist()}) -> {n}")
REPORT["rigid"] = rigid_report
REPORT["islands"] = {gi: cls[gi] for gi in range(len(islands))}
REPORT["tails"] = [(s_, gi, [list(map(lambda x: round(x, 3), p)) for p in pts]) for s_, gi, pts in TAILS]

# Unity varsayılanı: köşe başına en fazla 4 kemik. Fazlasını at, kalanı normalize et.
names_all = list(weights.keys())
Wall = np.stack([weights[n] for n in names_all], 1)
if Wall.shape[1] > 4:
    idx = np.argsort(-Wall, 1)[:, 4:]
    np.put_along_axis(Wall, idx, 0, 1)
Wall[Wall < 0.01] = 0
Wall /= Wall.sum(1, keepdims=True)
for k, n in enumerate(names_all): weights[n] = Wall[:, k]
tot = sum(weights.values())
REPORT["unweighted_verts"] = int((tot < 0.999).sum()); REPORT["overweight_verts"] = int((tot > 1.001).sum())
for n, w in weights.items():
    vg = obj.vertex_groups.new(name=n)
    nz = np.nonzero(w > 1e-4)[0]
    for i in nz: vg.add([int(i)], float(w[i]), "REPLACE")
infl = sum((w > 1e-4).astype(int) for w in weights.values())
REPORT["max_influences"] = int(infl.max())
obj.parent = arm
mod = obj.modifiers.new("Armature", "ARMATURE"); mod.object = arm

# ------------------------------------------------------------------ test pozları
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")
for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
def bdir(n):
    h, t, _ = B[n]; return (t - h).normalized()
FWD, UP, BACK = Vector((0, -1, 0)), Vector((0, 0, 1)), Vector((0, 1, 0))
def rot(n, axis, deg):
    """Kemiği, ebeveynine göre, dinlenme düzlemindeki dünya ekseni etrafında döndür."""
    R = arm.data.bones[n].matrix_local.to_quaternion()
    Q = Quaternion(Vector(axis).normalized(), math.radians(deg))
    arm.pose.bones[n].rotation_quaternion = R.inverted() @ Q @ R
def toward(n, target, deg):
    rot(n, bdir(n).cross(target), deg)
def reset():
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)

BEND = [
    ("00_Dinlenme", lambda: None),
    ("01_Dirsek_90", lambda: toward("Forearm.R", FWD, 90)),
    ("02_Diz_90", lambda: toward("LowerLeg.R", BACK, 90)),
    ("03_Kalca_45", lambda: toward("UpperLeg.R", FWD, 45)),
    ("04_Omuz_60_yana", lambda: toward("UpperArm.R", UP, 60)),
    ("05_Omuz_60_one", lambda: toward("UpperArm.R", FWD, 60)),
    ("06_Govde_one", lambda: (rot("Spine", (1, 0, 0), 20), rot("Chest", (1, 0, 0), 20))),
    ("07_Kafa_donus", lambda: (rot("Neck", (0, 0, 1), 15), rot("Head", (0, 0, 1), 30))),
    ("08_Kosu_genis", lambda: (toward("UpperLeg.R", FWD, 50), toward("LowerLeg.R", BACK, 40),
                               toward("UpperLeg.L", BACK, 30), toward("LowerLeg.L", BACK, 70),
                               toward("UpperArm.R", BACK, 40), toward("Forearm.R", FWD, 70),
                               toward("UpperArm.L", FWD, 40), toward("Forearm.L", FWD, 70),
                               rot("Spine", (1, 0, 0), 8))),
    ("09_Top_GroundRoll", lambda: ([toward(f"UpperLeg.{s}", FWD, 100) for s in "LR"],
                                   [toward(f"LowerLeg.{s}", BACK, 120) for s in "LR"],
                                   rot("Spine", (1, 0, 0), 25), rot("Chest", (1, 0, 0), 20),
                                   rot("Neck", (1, 0, 0), 10), rot("Head", (1, 0, 0), 15),
                                   [toward(f"UpperArm.{s}", FWD, 70) for s in "LR"],
                                   [toward(f"Forearm.{s}", FWD, 80) for s in "LR"])),
    ("10_Takla_Flip", lambda: ([toward(f"UpperLeg.{s}", FWD, 80) for s in "LR"],
                               [toward(f"LowerLeg.{s}", BACK, 110) for s in "LR"],
                               rot("Spine", (1, 0, 0), 15), rot("Chest", (1, 0, 0), 15),
                               rot("Head", (1, 0, 0), 10),
                               [toward(f"UpperArm.{s}", FWD, 90) for s in "LR"],
                               [toward(f"Forearm.{s}", FWD, 60) for s in "LR"])),
]
CHAIN = [
    ("00_Dinlenme", lambda: None),
    ("01_Sac_geri", lambda: [rot(f"{c}_{k}", (1, 0, 0), -8 * k) for c in HAIR for k in (1, 2)]),
    ("02_Sac_ileri", lambda: [rot(f"{c}_{k}", (1, 0, 0), 8 * k) for c in HAIR for k in (1, 2)]),
    ("03_Bant_ruzgar", lambda: [rot(f"BandTail.{s}_{k}", (1, 0, 0), 25) for s in "LR" for k in (1, 2, 3)]),
    ("04_Bant_yana", lambda: [rot(f"BandTail.{s}_{k}", (0, 1, 0), 15 * (1 if s == "L" else -1))
                              for s in "LR" for k in (1, 2, 3)]),
    ("05_Kosu_ruzgar", lambda: ([rot(f"BandTail.{s}_{k}", (1, 0, 0), 30) for s in "LR" for k in (1, 2, 3)],
                                [rot(f"{c}_{k}", (1, 0, 0), -5 * k) for c in HAIR for k in (1, 2)],
                                rot("Spine", (1, 0, 0), 8))),
]
def make_action(name, poses):
    act = bpy.data.actions.new(name); act.use_fake_user = True
    arm.animation_data_create(); arm.animation_data.action = act
    for i, (label, fn) in enumerate(poses):
        reset(); fn()
        f = i * 10
        for pb in arm.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=f, group=pb.name)
            pb.keyframe_insert("location", frame=f, group=pb.name)
    for fc in act.fcurves:
        for kp in fc.keyframe_points: kp.interpolation = "CONSTANT"
    return act
acts = {}
for nm, poses in (("R1_BendTests", BEND), ("R1_ChainTests", CHAIN)):
    acts[nm] = make_action(nm, poses)
reset()
bpy.ops.object.mode_set(mode="OBJECT")
arm.animation_data.action = acts["R1_BendTests"]
scene = bpy.context.scene
scene.frame_start = 0; scene.frame_end = (len(BEND) - 1) * 10
for i, (label, _) in enumerate(BEND): scene.timeline_markers.new(label, frame=i * 10)
REPORT["bend_tests"] = [b[0] for b in BEND]; REPORT["chain_tests"] = [c[0] for c in CHAIN]

# Blender'da açınca yan görünüm kamerası (oyundaki gibi sağa bakan profil)
cd = bpy.data.cameras.new("Cam_Side"); cd.type = "ORTHO"; cd.ortho_scale = 1.9
cam = bpy.data.objects.new("Cam_Side", cd); scene.collection.objects.link(cam)
cam.location = (-4, 0, 0.8); cam.rotation_euler = (math.radians(90), 0, math.radians(-90))
scene.camera = cam
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"; scene.display.shading.color_type = "TEXTURE"

bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND, compress=True)
with open(os.path.splitext(OUT_BLEND)[0] + "_build-report.json", "w", encoding="utf-8") as f:
    json.dump(REPORT, f, indent=1, ensure_ascii=False)
print("KOJI-R1 BUILD DONE", json.dumps({k: REPORT[k] for k in ("verts", "bones", "deform_bones", "unweighted_verts", "max_influences", "hair_band_verts")}))
