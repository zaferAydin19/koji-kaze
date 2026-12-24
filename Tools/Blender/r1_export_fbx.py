# KOJI KAZE R1 — rigli modeli FBX olarak dışa aktarır ve FBX'i geri yükleyip doğrular.
# Kullanım: blender -b <rig.blend> --python r1_export_fbx.py -- <out.fbx> <report.json>
# Doğrulama: kemik adları/ebeveynleri, köşe/üçgen sayısı, köşe grupları, aksiyonlar ve her test karesinde
# deforme olmuş köşe konumlarının .blend ile FBX arasındaki en büyük farkı.
import bpy, sys, os, json
import numpy as np

FBX, REP = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(os.path.dirname(FBX), exist_ok=True); os.makedirs(os.path.dirname(REP), exist_ok=True)
if os.path.exists(FBX): raise SystemExit(f"KOJI-R1 FBX zaten var, üzerine yazılmaz: {FBX}")
scene = bpy.context.scene
arm = bpy.data.objects["Koji_V001_Rig"]; mesh = bpy.data.objects["Koji_V001"]
src_action = arm.animation_data.action

bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True); mesh.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(
    filepath=FBX, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",   # Unity bu eksen bilgisini okuyup kendisi dönüştürür; model Unity'de -Z'ye bakar
    use_mesh_modifiers=False, mesh_smooth_type="OFF", use_tspace=False,
    add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0,
    path_mode="COPY", embed_textures=True)

R = {"fbx": FBX, "size_bytes": os.path.getsize(FBX)}
def deformed(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg); m = ev.to_mesh()
    P = np.array([(obj.matrix_world @ v.co)[:] for v in m.vertices]); ev.to_mesh_clear(); return P

# Kaynak konumlar
src = {}
for act in [a for a in bpy.data.actions if a.name.startswith("R1_")]:
    arm.animation_data.action = act
    frames = sorted({int(k.co[0]) for fc in act.fcurves for k in fc.keyframe_points})
    for f in frames:
        scene.frame_set(f); src[(act.name, f)] = deformed(mesh)
arm.animation_data.action = src_action
src_bones = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
src_groups = sorted(vg.name for vg in mesh.vertex_groups)

# FBX'i geri yükle
before = set(bpy.data.objects)
acts_before = set(bpy.data.actions)
bpy.ops.import_scene.fbx(filepath=FBX, automatic_bone_orientation=False, use_anim=True)
new = [o for o in bpy.data.objects if o not in before]
farm = [o for o in new if o.type == "ARMATURE"][0]; fmesh = [o for o in new if o.type == "MESH"][0]
fbones = {b.name: (b.parent.name if b.parent else None) for b in farm.data.bones}
R["bones_src"] = len(src_bones); R["bones_fbx"] = len(fbones)
R["bone_names_match"] = sorted(src_bones) == sorted(fbones)
R["bone_parents_match"] = src_bones == fbones
R["verts_src"] = len(mesh.data.vertices); R["verts_fbx"] = len(fmesh.data.vertices)
R["tris_src"] = len(mesh.data.polygons); R["tris_fbx"] = len(fmesh.data.polygons)
R["vertex_groups_match"] = src_groups == sorted(vg.name for vg in fmesh.vertex_groups)
R["materials_fbx"] = [m.name for m in fmesh.data.materials]
R["images_fbx"] = [i.name for i in bpy.data.images if i.packed_file or i.filepath]
new_acts = [a for a in bpy.data.actions if a not in acts_before]
R["actions_fbx"] = [a.name for a in new_acts]
errs = {}
for (an, f), P in src.items():
    fa = [a for a in new_acts if a.name.endswith(an)]
    if not fa: errs[f"{an}@{f}"] = "aksiyon yok"; continue
    # Blender'ın FBX içe aktarıcısı take'i 1. kareden başlatır: kaymayı aksiyon aralığından hesapla.
    off = int(round(fa[0].frame_range[0] - bpy.data.actions[an].frame_range[0]))
    R.setdefault("import_frame_offset", {})[an] = off
    farm.animation_data.action = fa[0]; scene.frame_set(f + off)
    Q = deformed(fmesh)
    if Q.shape != P.shape: errs[f"{an}@{f}"] = f"köşe sayısı {Q.shape} != {P.shape}"; continue
    errs[f"{an}@{f}"] = round(float(np.linalg.norm(Q - P, axis=1).max()), 6)
R["max_vertex_error_per_test"] = errs
num = [v for v in errs.values() if isinstance(v, float)]
R["max_vertex_error"] = max(num) if num else None
R["ok"] = bool(R["bone_names_match"] and R["bone_parents_match"] and R["verts_src"] == R["verts_fbx"]
               and R["vertex_groups_match"] and num and len(num) == len(errs) and max(num) < 1e-3)
with open(REP, "w", encoding="utf-8") as fh: json.dump(R, fh, indent=1, ensure_ascii=False)
print("KOJI-R1 FBX", json.dumps({k: R[k] for k in ("ok", "bones_fbx", "verts_fbx", "max_vertex_error", "actions_fbx", "size_bytes")}, ensure_ascii=False))
