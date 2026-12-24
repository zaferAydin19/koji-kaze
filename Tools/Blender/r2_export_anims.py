# KOJI KAZE R2 — oyun kliplerini yalnızca iskelet içeren bir FBX'e aktarır ve geri yükleyip doğrular.
# Kullanım: blender -b koji_v001_anim.blend --python r2_export_anims.py -- <out.fbx> <report.json>
# Model FBX'i (R1, Koji3D_V001.fbx) Avatar kaynağıdır; bu dosya yalnızca klip taşır (Unity: Copy From Other Avatar).
import bpy, sys, os, json

FBX, REP = sys.argv[sys.argv.index("--") + 1:][:2]
if os.path.exists(FBX): raise SystemExit(f"KOJI-R2 {FBX} zaten var, üzerine yazılmaz.")
os.makedirs(os.path.dirname(FBX), exist_ok=True); os.makedirs(os.path.dirname(REP), exist_ok=True)
CLIPS = ["Run", "Rise", "Apex", "Fall", "Land", "Flip", "GroundRollStart", "GroundRollActive", "GroundRollEnd"]
scene = bpy.context.scene
arm = bpy.data.objects["Koji_V001_Rig"]
# Bu oturumda (kaydedilmez) R1 test aksiyonları kaldırılır: FBX yalnızca oyun kliplerini taşır.
for a in list(bpy.data.actions):
    if a.name not in CLIPS: bpy.data.actions.remove(a)
# Unity tek kök düğümlü FBX'te kökü dosya nesnesiyle birleştirir; o zaman kemik yolları model FBX'iyle
# (Koji3D_V001/Koji_V001_Rig/Root/...) uyuşmaz ve Avatar kopyalanamaz. Boş bir kardeş nesne kökü korur.
keep = bpy.data.objects.new("Koji_V001_AnimOnly", None); scene.collection.objects.link(keep)
bpy.ops.object.select_all(action="DESELECT"); arm.select_set(True); keep.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(
    filepath=FBX, use_selection=True, object_types={"ARMATURE", "EMPTY"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0)

src = {}
for n in CLIPS:
    act = bpy.data.actions[n]; arm.animation_data.action = act
    for f in range(int(act.frame_range[1]) + 1):
        scene.frame_set(f)
        src[(n, f)] = {pb.name: (arm.matrix_world @ pb.matrix).translation.copy() for pb in arm.pose.bones}
before = set(bpy.data.objects); ab = set(bpy.data.actions)
bpy.ops.import_scene.fbx(filepath=FBX, automatic_bone_orientation=False, use_anim=True)
fa = [o for o in bpy.data.objects if o not in before and o.type == "ARMATURE"][0]
new = [a for a in bpy.data.actions if a not in ab]
R = {"fbx": FBX, "size_bytes": os.path.getsize(FBX), "actions": [a.name for a in new], "clips": {}}
worst = 0.0
for n in CLIPS:
    fa_act = [a for a in new if a.name.endswith("|" + n)]
    if not fa_act: R["clips"][n] = "yok"; worst = 1e9; continue
    off = int(round(fa_act[0].frame_range[0] - bpy.data.actions[n].frame_range[0]))
    fa.animation_data.action = fa_act[0]; e = 0.0
    frames = [f for (c, f) in src if c == n]
    for f in frames:
        scene.frame_set(f + off)
        for b, p in src[(n, f)].items():
            e = max(e, ((fa.matrix_world @ fa.pose.bones[b].matrix).translation - p).length)
    R["clips"][n] = {"frames": len(frames), "max_bone_error": round(e, 6), "import_offset": off}
    worst = max(worst, e)
R["max_bone_error"] = round(worst, 6); R["ok"] = worst < 1e-3 and len(new) == len(CLIPS)
json.dump(R, open(REP, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("KOJI-R2 FBX", json.dumps({k: R[k] for k in ("ok", "max_bone_error", "size_bytes")}), [a.name for a in new])
