# KOJI KAZE R1 — büküm ve zincir testlerini render eder, açık delik görünürlüğünü ölçer.
# Kullanım: blender -b <rig.blend> --python r1_render_tests.py -- <out_dir>
# Delik testi: arka yüz kaldırmalı ve kaldırmasız iki render alınır. İlkinde görünüp ikincisinde
# kaybolan pikseller = mesh'in içinden (açık delik veya ters yüz) görünen bölge. Magenta ile işaretlenir.
import bpy, sys, os, math, json
import numpy as np
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1:][0]
os.makedirs(OUT, exist_ok=True)
scene = bpy.context.scene
arm = bpy.data.objects["Koji_V001_Rig"]
scene.render.engine = "BLENDER_WORKBENCH"
sh = scene.display.shading
sh.light = "STUDIO"; sh.color_type = "TEXTURE"
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"; scene.render.image_settings.color_mode = "RGBA"
cd = bpy.data.cameras.new("rc"); cd.type = "ORTHO"
cam = bpy.data.objects.new("rc", cd); scene.collection.objects.link(cam); scene.camera = cam

VIEWS = {"side": Vector((-1, 0, 0)), "front": Vector((0, -1, 0)), "q34": Vector((-0.7, -0.7, 0.1)).normalized(),
         "back": Vector((0.3, 1, 0.1)).normalized()}
def shoot(path, center, view, scale, res):
    scene.render.resolution_x, scene.render.resolution_y = res
    cd.ortho_scale = scale
    cam.location = Vector(center) + VIEWS[view] * 5
    cam.rotation_euler = (Vector(center) - cam.location).to_track_quat("-Z", "Y").to_euler()
    sh.show_backface_culling = False
    scene.render.filepath = path + "_a.png"; bpy.ops.render.render(write_still=True)
    sh.show_backface_culling = True
    scene.render.filepath = path + "_b.png"; bpy.ops.render.render(write_still=True)
    a = bpy.data.images.load(path + "_a.png"); b = bpy.data.images.load(path + "_b.png")
    w, h = a.size
    A = np.array(a.pixels[:], dtype=np.float32).reshape(h, w, 4)
    Bp = np.array(b.pixels[:], dtype=np.float32).reshape(h, w, 4)
    hole = (A[..., 3] > 0.5) & (Bp[..., 3] < 0.5)
    bg = np.array([0.82, 0.84, 0.86], dtype=np.float32)
    out = A[..., :3] * A[..., 3:4] + bg * (1 - A[..., 3:4])
    out[hole] = [1.0, 0.0, 1.0]
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=False)
    img.pixels[:] = np.concatenate([out, np.ones((h, w, 1), np.float32)], 2).ravel()
    img.filepath_raw = path + ".png"; img.file_format = "PNG"; img.save()
    for im in (a, b, img): bpy.data.images.remove(im)
    os.remove(path + "_a.png"); os.remove(path + "_b.png")
    return int(hole.sum())

FULL = ((0, 0, 0.8), 1.9, (600, 700))
CLOSE = {
    "01_Dirsek_90": [((-0.30, -0.06, 0.50), "side", 0.5), ((-0.30, -0.06, 0.50), "front", 0.5)],
    "02_Diz_90": [((-0.11, -0.04, 0.20), "side", 0.5)],
    "03_Kalca_45": [((-0.10, -0.08, 0.35), "side", 0.55), ((-0.05, -0.08, 0.35), "front", 0.55)],
    "04_Omuz_60_yana": [((-0.22, -0.05, 0.58), "front", 0.55)],
    "05_Omuz_60_one": [((-0.20, -0.10, 0.58), "side", 0.55)],
    "06_Govde_one": [((0, -0.06, 0.58), "side", 0.7)],
    "07_Kafa_donus": [((0, -0.06, 0.70), "front", 0.7), ((0, -0.06, 0.70), "q34", 0.7)],
    "09_Top_GroundRoll": [((0, -0.1, 0.40), "side", 0.9)],
    "10_Takla_Flip": [((0, -0.1, 0.45), "side", 0.9)],
}
REPORT = {}
for act_name, prefix in (("R1_BendTests", "bend"), ("R1_ChainTests", "chain")):
    act = bpy.data.actions[act_name]; arm.animation_data.action = act
    frames = sorted({int(kp.co[0]) for fc in act.fcurves for kp in fc.keyframe_points})
    labels = json.load(open(bpy.data.filepath.replace(".blend", "_build-report.json"), encoding="utf-8"))
    labels = labels["bend_tests" if prefix == "bend" else "chain_tests"]
    for f, lab in zip(frames, labels):
        scene.frame_set(f)
        r = {}
        views = ("side", "front") if prefix == "bend" else ("side", "back")
        for v in views:
            r[v] = shoot(os.path.join(OUT, f"{prefix}_{lab}_{v}"), FULL[0], v, FULL[1], FULL[2])
        if prefix == "bend":
            for k, (c, v, s) in enumerate(CLOSE.get(lab, [])):
                r[f"close{k}_{v}"] = shoot(os.path.join(OUT, f"{prefix}_{lab}_close{k}_{v}"), c, v, s, (600, 600))
        REPORT[f"{prefix}/{lab}"] = r
        print("KOJI-R1 RENDER", prefix, lab, r)
with open(os.path.join(OUT, "hole-report.json"), "w", encoding="utf-8") as fh:
    json.dump(REPORT, fh, indent=1, ensure_ascii=False)
print("KOJI-R1 RENDER DONE")
