# KOJI KAZE R2 — Koji V001 oyun klipleri (Blender 3.4, arka plan).
# Kullanım: blender -b koji_v001_rig.blend --python r2_animate.py -- <out_anim.blend>
# R1 rig dosyası değiştirilmez; sonuç yeni bir .blend olarak kaydedilir.
#
# Kurallar:
# - Yalnızca gövde kemikleri anahtarlanır (Humanoid). Saç, bant ve kın anahtarlanmaz: saç/bant Unity'de yay
#   bileşeniyle, kın Chest'e bağlı hareket eder.
# - Dünya konumu değişmez: Root anahtarlanmaz; yalnızca Hips küçük bir poz ofseti alır (koşu zıplaması, çömelme,
#   top pozunun dönüş merkezine oturması). Yatay ilerleme yoktur.
# - Yere basan bacaklar 2 kemikli IK ile çözülür (ayak zemine gömülmez, bastığı yerde düz kalır).
# - Koşu periyodik fonksiyondan her kare üretilir: son kare (24) ilk kareyle aynıdır.
import bpy, sys, os, math, json
from mathutils import Vector, Quaternion, Matrix

OUT = sys.argv[sys.argv.index("--") + 1:][0]
if os.path.exists(OUT): raise SystemExit(f"KOJI-R2 {OUT} zaten var, üzerine yazılmaz.")
scene = bpy.context.scene
scene.render.fps = 24
arm = bpy.data.objects["Koji_V001_Rig"]
mesh = bpy.data.objects["Koji_V001"]
bones = arm.data.bones
BODY = ["Hips", "Spine", "Chest", "Neck", "Head"] + [f"{p}.{s}" for s in "LR" for p in
        ("Shoulder", "UpperArm", "Forearm", "Hand", "UpperLeg", "LowerLeg", "Foot")]

# ---------------------------------------------------------------- yardımcılar
X = Vector((1, 0, 0)); FWD = Vector((0, -1, 0)); UP = Vector((0, 0, 1))
def head(n): return bones[n].head_local.copy()
def tail(n): return bones[n].tail_local.copy()
def bdir(n): return (tail(n) - head(n)).normalized()
def sag(v):  # (ileri, yukarı) düzlem koordinatları; ileri = -Y
    return Vector((-v.y, v.z))
L_THIGH = (sag(tail("UpperLeg.R")) - sag(head("UpperLeg.R"))).length
L_SHIN = (sag(tail("LowerLeg.R")) - sag(head("LowerLeg.R"))).length
def rest_angle(n):  # uzvun dikey-aşağıdan ileri açısı (derece, sagital)
    d = sag(tail(n)) - sag(head(n)); return math.degrees(math.atan2(d.x, -d.y))
REST = {n: rest_angle(n) for n in ("UpperLeg.R", "LowerLeg.R", "UpperLeg.L", "LowerLeg.L")}
ANKLE_Z = head("Foot.R").z           # dinlenmede ayak bileği yüksekliği (taban z = 0)
HIP_Z = head("UpperLeg.R").z

class Pose:
    """Kemik başına dünya (dinlenme) eksenli dönüş listesi + Hips ofseti. Ebeveyne göre uygulanır."""
    def __init__(self): self.r = {}; self.hips = Vector((0, 0, 0))
    def add(self, n, axis, deg):
        if abs(deg) > 1e-6: self.r.setdefault(n, []).append((Vector(axis).normalized(), math.radians(deg)))
        return self
    def toward(self, n, target, deg): return self.add(n, bdir(n).cross(Vector(target)), deg)
def apply(p):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
    for n, lst in p.r.items():
        Q = Quaternion()
        for ax, a in lst: Q = Quaternion(ax, a) @ Q
        R = bones[n].matrix_local.to_quaternion()
        arm.pose.bones[n].rotation_quaternion = R.inverted() @ Q @ R
    R = bones["Hips"].matrix_local.to_3x3()
    arm.pose.bones["Hips"].location = R.inverted() @ p.hips

def leg_fk(p, side, swing, knee, foot_pitch=None):
    """Bacak: uyluk ileri açısı (dinlenmeye göre), diz bükümü (+ geri). Ayak varsayılan olarak yere paralel kalır."""
    p.add(f"UpperLeg.{side}", X, -swing)
    p.add(f"LowerLeg.{side}", X, knee)
    pitch = (swing - knee) if foot_pitch is None else foot_pitch
    p.add(f"Foot.{side}", X, pitch)

def leg_ik(p, side, ankle_fwd, ankle_z, hips_dz, foot_pitch=0.0):
    """Ayak bileğini (ileri, yukarı) hedefine koyar. hips_dz: Hips'in dikey ofseti."""
    h = sag(head(f"UpperLeg.{side}")) + Vector((0, hips_dz))
    t = Vector((ankle_fwd + sag(head(f"Foot.{side}")).x, ankle_z))
    d = t - h; dist = min(d.length, (L_THIGH + L_SHIN) * 0.999)
    phi = math.degrees(math.atan2(d.x, -d.y))
    cos_a = (L_THIGH ** 2 + dist ** 2 - L_SHIN ** 2) / (2 * L_THIGH * dist)
    alpha = math.degrees(math.acos(max(-1, min(1, cos_a))))
    cos_k = (L_THIGH ** 2 + L_SHIN ** 2 - dist ** 2) / (2 * L_THIGH * L_SHIN)
    inner = math.degrees(math.acos(max(-1, min(1, cos_k))))
    thigh = phi + alpha                      # diz öne
    shin = thigh - (180 - inner)             # baldır dünya açısı
    rest_knee = REST[f"UpperLeg.{side}"] - REST[f"LowerLeg.{side}"]
    swing = thigh - REST[f"UpperLeg.{side}"]
    knee = (thigh - shin) - rest_knee
    leg_fk(p, side, swing, knee, swing - knee + foot_pitch)

def arms(p, side, swing, elbow, adduct=22.0):
    """Kol: A-pozundan gövdeye yaklaştır (adduct), ileri salla (swing +), dirsek ileri bük."""
    p.toward(f"UpperArm.{side}", -UP, adduct)
    p.add(f"UpperArm.{side}", X, -swing)
    p.toward(f"Forearm.{side}", FWD, elbow)

def torso(p, lean, head_tilt=0.0, twist=0.0):
    """lean + = öne eğilme (Spine + Chest), head_tilt + = başı geri kaldırma (Neck + Head)."""
    p.add("Spine", X, lean * 0.5); p.add("Chest", X, lean * 0.5)
    if twist: p.add("Chest", UP, twist)
    p.add("Neck", X, -head_tilt * 0.5); p.add("Head", X, -head_tilt * 0.5)

# ---------------------------------------------------------------- pozlar
# Kaymasız koşu (R2 düzeltmesi, 2026-12-24). Oyunda bir döngü (klip 0..1) RUN_CYCLE_TRAVEL birim yol alır
# (KojiPresentationSettings.runStrideLength = 1,9; RunRate = koşu hızı / 1,9). Yere basan ayak zemine göre
# durmalı, yani modele göre tam bu hızla geri kaymalı: döngü başına 1,9 birim. Kısa chibi bacağı (uyluk + baldır
# ≈ 0,28) yerdeyken ancak RUN_CONTACT kadar yol alabilir; bu yüzden temas kısa (her ayak döngünün ~%16'sı),
# arada iki ayak da havada (sprint yürüyüşü). Basışta kalça çöker (bacak menzili), uçuşta yükselir.
RUN_CYCLE_TRAVEL = 1.9  # birim / döngü (runStrideLength ile aynı olmalı)
RUN_CONTACT = 0.30      # yerdeyken ayak bileğinin aldığı yol (önde +0,15 → arkada −0,15)
RUN_F = RUN_CONTACT / RUN_CYCLE_TRAVEL   # temas oranı (döngü başına, her ayak)
RUN_LIFT = 0.15         # salınımda ayak kaldırma
RUN_SWING_TANGENT = 0.1 # salınım uç hızı / temas hızı (büyükse ayak bacak menzilini aşar)
RUN_HIP_LOW = -0.07     # temas ortasında kalça
RUN_HIP_HIGH = -0.01    # uçuş ortasında kalça

def hermite(p0, m0, p1, m1, s):
    s2, s3 = s * s, s * s * s
    return (2 * s3 - 3 * s2 + 1) * p0 + (s3 - 2 * s2 + s) * m0 + (-2 * s3 + 3 * s2) * p1 + (s3 - s2) * m1

def run_foot(u):
    """u: 0..1 ayak evresi (0 = önde yere basış). Dönen: (ileri, kaldırma, ayak eğimi).
    Temas: ileri konum doğrusal azalır (zemine göre sabit). Salınım: Hermite eğrisi; uç hızı temas hızının
    RUN_SWING_TANGENT katı (ayak hafifçe geri savrulur, öne uzanır; bacak menzili içinde kalır). Ayak kalkışta
    hızla yükselir (sin^0,7), yerde sürünmez."""
    d = RUN_CONTACT
    if u < RUN_F:
        return d / 2 - d * (u / RUN_F), 0.0, 0.0
    s = (u - RUN_F) / (1 - RUN_F)
    m = -RUN_CYCLE_TRAVEL * (1 - RUN_F) * RUN_SWING_TANGENT
    fwd = hermite(-d / 2, m, d / 2, m, s)
    lift = RUN_LIFT * math.sin(math.pi * s) ** 0.7
    pitch = 22 * math.sin(math.pi * s)      # havada parmak aşağı
    return fwd, lift, pitch

def run_hips(t):
    """Basış ortalarında (t = RUN_F/2 ve 0,5 + RUN_F/2) en alçak, uçuşta en yüksek."""
    mid, amp = (RUN_HIP_HIGH + RUN_HIP_LOW) / 2, (RUN_HIP_HIGH - RUN_HIP_LOW) / 2
    return mid - amp * math.cos(4 * math.pi * (t - RUN_F / 2))

def run_pose(t):
    """t: 0..1 döngü (0 = sağ/yakın ayak önde basış). Periyodik: run_pose(0) == run_pose(1)."""
    p = Pose(); w = 2 * math.pi * t
    dz = run_hips(t)
    p.hips = Vector((0, 0, dz))
    for side, ph in (("R", 0.0), ("L", 0.5)):
        fwd, lift, pitch = run_foot((t + ph) % 1.0)
        leg_ik(p, side, fwd, ANKLE_Z + lift, dz, pitch)
    torso(p, 15 + 2 * math.cos(4 * math.pi * t), head_tilt=9, twist=7 * math.cos(w))
    arms(p, "R", -40 * math.cos(w), 82 + 8 * math.cos(w))      # sağ bacak öndeyken sağ kol geride
    arms(p, "L", 40 * math.cos(w), 82 - 8 * math.cos(w))
    return p

def takeoff():   # Rise başı: sıçrama itişi (bacaklar uzun, kollar yukarı savrulur)
    p = Pose(); leg_fk(p, "R", 30, 35); leg_fk(p, "L", -25, 20, foot_pitch=-30)
    torso(p, 10, 6); arms(p, "R", 40, 60); arms(p, "L", -35, 50); return p
def rise():      # çıkış: yakın diz yukarıda, uzak bacak geride
    p = Pose(); leg_fk(p, "R", 62, 80); leg_fk(p, "L", -20, 35, foot_pitch=-25)
    torso(p, 10, 8); arms(p, "R", -45, 70); arms(p, "L", 30, 60); return p
def apex():      # tepe: bacaklar toplanır, kollar dengede
    p = Pose(); leg_fk(p, "R", 45, 70); leg_fk(p, "L", 15, 75)
    torso(p, 4, 2); arms(p, "R", 35, 45, adduct=10); arms(p, "L", 55, 40, adduct=10); return p
def fall():      # düşüş: bacaklar inişe uzanır, kollar yukarı-yana açılır
    p = Pose(); leg_fk(p, "R", 18, 25); leg_fk(p, "L", -10, 35)
    torso(p, 0, 10); arms(p, "R", 70, 30, adduct=-10); arms(p, "L", 85, 25, adduct=-10); return p
def land_impact():   # iniş: çömelme, ayaklar yerde (IK)
    p = Pose(); dz = -0.075; p.hips = Vector((0, 0.02, dz))
    leg_ik(p, "R", 0.06, ANKLE_Z + 0.01, dz); leg_ik(p, "L", -0.04, ANKLE_Z + 0.01, dz)
    torso(p, 24, 6); arms(p, "R", 25, 55, adduct=5); arms(p, "L", -20, 50, adduct=5); return p
def tuck(center_z, back=0.0):
    """Top pozu; pozun sınır kutusu merkezi (ileri 0, yukarı center_z) olacak şekilde Hips kaydırılır."""
    p = Pose()
    for s in "LR": leg_fk(p, s, 110, 128)
    torso(p, 48, -24)
    arms(p, "R", 62, 85, adduct=12); arms(p, "L", 70, 85, adduct=12)
    apply(p); bpy.context.view_layer.update()
    c = bbox_center()
    p.hips = Vector((0, -(0 - c.y) * 1.0 + 0, center_z - c.z))
    p.hips.y = -c.y + back
    return p

def bbox_center():
    dg = bpy.context.evaluated_depsgraph_get(); ev = mesh.evaluated_get(dg); m = ev.to_mesh()
    pts = [v.co for v in m.vertices]
    mn = Vector((min(v.x for v in pts), min(v.y for v in pts), min(v.z for v in pts)))
    mx = Vector((max(v.x for v in pts), max(v.y for v in pts), max(v.z for v in pts)))
    ev.to_mesh_clear(); return (mn + mx) / 2

def lerp_pose(a, b, t):
    """İki pozun her kemik dönüşünü slerp ile karıştırır (yerel dördey üzerinden)."""
    apply(a); qa = {pb.name: pb.rotation_quaternion.copy() for pb in arm.pose.bones}; la = a.hips
    apply(b); qb = {pb.name: pb.rotation_quaternion.copy() for pb in arm.pose.bones}; lb = b.hips
    def setter():
        for pb in arm.pose.bones:
            pb.rotation_quaternion = qa[pb.name].slerp(qb[pb.name], t)
            pb.location = (0, 0, 0)
        R = bones["Hips"].matrix_local.to_3x3()
        arm.pose.bones["Hips"].location = R.inverted() @ la.lerp(lb, t)
    return setter

def ease(t): return t * t * (3 - 2 * t)

# ---------------------------------------------------------------- aksiyonlar
def key_frame(f):
    for n in BODY:
        pb = arm.pose.bones[n]
        pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
    arm.pose.bones["Hips"].keyframe_insert("location", frame=f, group="Hips")

def make(name, frames, fn, cyclic=False):
    """frames: son kare numarası; fn(f) pozu ayarlar (Pose döndürür ya da setter çağırır)."""
    act = bpy.data.actions.new(name); act.use_fake_user = True
    arm.animation_data.action = act
    for f in range(frames + 1):
        r = fn(f)
        if isinstance(r, Pose): apply(r)
        elif callable(r): r()
        key_frame(f)
    for fc in act.fcurves:
        for kp in fc.keyframe_points: kp.interpolation = "LINEAR"
    act["koji_frames"] = frames; act["koji_loop"] = cyclic
    return act

arm.animation_data_create()
RUN_A = run_pose(0.0)
TUCK_ROLL = tuck(0.40)            # yerde takla: dönüş merkezi = RollHeight / 2 = 0,4
TUCK_FLIP = tuck(0.80)            # havada takla: dönüş merkezi = bodySize.y / 2 = 0,8
P_TAKE, P_RISE, P_APEX, P_FALL, P_LAND = takeoff(), rise(), apex(), fall(), land_impact()

CLIPS = {}
CLIPS["Run"] = make("Run", 24, lambda f: run_pose(f / 24.0), cyclic=True)
CLIPS["Rise"] = make("Rise", 12, lambda f: lerp_pose(P_TAKE, P_RISE, ease(min(1, f / 6))))
CLIPS["Apex"] = make("Apex", 12, lambda f: lerp_pose(P_RISE, P_APEX, ease(min(1, f / 6))))
CLIPS["Fall"] = make("Fall", 12, lambda f: lerp_pose(P_APEX, P_FALL, ease(min(1, f / 8))))
# İlerlemeye bağlı klipler (Animator'da zaman parametresi = Progress): 0..1 = klibin başı..sonu.
CLIPS["Land"] = make("Land", 12, lambda f: lerp_pose(P_LAND, RUN_A, ease(f / 12)))
def flip(f):
    t = f / 24
    if t < 0.22: return lerp_pose(P_APEX, TUCK_FLIP, ease(t / 0.22))
    if t < 0.72: return lerp_pose(TUCK_FLIP, TUCK_FLIP, 0)
    return lerp_pose(TUCK_FLIP, P_APEX, ease((t - 0.72) / 0.28))
CLIPS["Flip"] = make("Flip", 24, flip)
CLIPS["GroundRollStart"] = make("GroundRollStart", 6, lambda f: lerp_pose(RUN_A, TUCK_ROLL, ease(f / 6)))
CLIPS["GroundRollActive"] = make("GroundRollActive", 12, lambda f: TUCK_ROLL, cyclic=True)
CLIPS["GroundRollEnd"] = make("GroundRollEnd", 6, lambda f: lerp_pose(TUCK_ROLL, RUN_A, ease(f / 6)))

# ---------------------------------------------------------------- denetimler
REPORT = {"fps": 24, "clips": {}}
def eval_pose(act, f):
    arm.animation_data.action = act; scene.frame_set(f); bpy.context.view_layer.update()
    return {n: (arm.matrix_world @ arm.pose.bones[n].matrix) for n in BODY}
def feet_min_z():
    dg = bpy.context.evaluated_depsgraph_get(); ev = mesh.evaluated_get(dg); m = ev.to_mesh()
    z = min(v.co.z for v in m.vertices); ev.to_mesh_clear(); return z
for name, act in CLIPS.items():
    n = act["koji_frames"]; info = {"frames": n, "seconds": round(n / 24, 4), "loop": bool(act["koji_loop"])}
    zs = []
    for f in range(n + 1):
        arm.animation_data.action = act; scene.frame_set(f); zs.append(feet_min_z())
    info["lowest_vertex_z_min_max"] = [round(min(zs), 4), round(max(zs), 4)]
    if act["koji_loop"]:
        P = [eval_pose(act, f) for f in range(n + 1)]
        info["loop_seam_max_bone_offset"] = round(max((P[0][k].translation - P[n][k].translation).length for k in P[0]), 6)
        # Hız sürekliliği: dikişteki ivme (kare n-1 -> n -> 1) ile döngü içindeki en büyük ivme karşılaştırılır.
        def acc(a, b, c): return max(((c[k].translation - b[k].translation) - (b[k].translation - a[k].translation)).length for k in a)
        inner = max(acc(P[f - 1], P[f], P[f + 1]) for f in range(1, n))
        info["loop_seam_accel"] = round(acc(P[n - 1], P[n], P[1]), 6)
        info["loop_max_inner_accel"] = round(inner, 6)
    REPORT["clips"][name] = info
arm.animation_data.action = CLIPS["Run"]
for m in list(scene.timeline_markers): scene.timeline_markers.remove(m)
scene.frame_start = 0; scene.frame_end = 24
bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True)
with open(os.path.splitext(OUT)[0] + "_report.json", "w", encoding="utf-8") as fh:
    json.dump(REPORT, fh, indent=1, ensure_ascii=False)
print("KOJI-R2 ANIM DONE", json.dumps(REPORT, ensure_ascii=False))
