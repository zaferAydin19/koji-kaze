# KOJI KAZE R2 — klipleri oyun görünümünden (sağa bakan profil) kare kare render eder; delikleri ölçer.
# Kullanım: blender -b koji_v001_anim.blend --python r2_render_clips.py -- <out_dir>
import bpy, sys, os, json
import numpy as np
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1:][0]; os.makedirs(OUT, exist_ok=True)
scene = bpy.context.scene; arm = bpy.data.objects["Koji_V001_Rig"]
scene.render.engine = "BLENDER_WORKBENCH"; sh = scene.display.shading
sh.light = "STUDIO"; sh.color_type = "TEXTURE"
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"; scene.render.image_settings.color_mode = "RGBA"
cd = bpy.data.cameras.new("rc"); cd.type = "ORTHO"; cd.ortho_scale = 2.0
cam = bpy.data.objects.new("rc", cd); scene.collection.objects.link(cam); scene.camera = cam
scene.render.resolution_x = 360; scene.render.resolution_y = 400
VIEWS = {"side": Vector((-1, 0, 0)), "q34": Vector((-0.75, -0.6, 0.15)).normalized()}

def shoot(path, view):
    c = Vector((0, 0, 0.75))
    cam.location = c + VIEWS[view] * 5
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    imgs = []
    for cull in (False, True):
        sh.show_backface_culling = cull
        scene.render.filepath = path + f"_{int(cull)}.png"; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(scene.render.filepath); w, h = im.size
        imgs.append(np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)); bpy.data.images.remove(im)
        os.remove(scene.render.filepath)
    A, B = imgs
    hole = (A[..., 3] > 0.5) & (B[..., 3] < 0.5)
    bg = np.array([0.82, 0.84, 0.86], np.float32)
    out = A[..., :3] * A[..., 3:4] + bg * (1 - A[..., 3:4])
    span = cd.ortho_scale                      # yükseklik > genişlik: ölçek dikey boyuta uygulanır
    gy = int((0 - (c.z - span / 2)) / span * h)  # Blender görüntü satırları alttan başlar
    out[gy, :] = [0.3, 0.5, 0.3]                 # zemin (z = 0)
    out[hole] = [1, 0, 1]
    im = bpy.data.images.new("o", w, h, alpha=False)
    im.pixels[:] = np.concatenate([out, np.ones((h, w, 1), np.float32)], 2).ravel()
    im.filepath_raw = path + ".png"; im.file_format = "PNG"; im.save(); bpy.data.images.remove(im)
    return int(hole.sum())

SAMPLES = {"Run": list(range(0, 24, 3)), "Rise": [0, 3, 6, 12], "Apex": [0, 3, 6, 12], "Fall": [0, 4, 8, 12],
           "Land": [0, 3, 6, 9, 12], "Flip": [0, 3, 5, 12, 18, 21, 24], "GroundRollStart": [0, 2, 4, 6],
           "GroundRollActive": [0], "GroundRollEnd": [0, 2, 4, 6]}
R = {}
for name, frames in SAMPLES.items():
    arm.animation_data.action = bpy.data.actions[name]
    for f in frames:
        scene.frame_set(f)
        for v in (("side", "q34") if name in ("Run", "Flip", "GroundRollActive", "Land") else ("side",)):
            R[f"{name}@{f}/{v}"] = shoot(os.path.join(OUT, f"{name}_{f:02d}_{v}"), v)
json.dump(R, open(os.path.join(OUT, "holes.json"), "w"), indent=1)
print("KOJI-R2 RENDER DONE max hole px", max(R.values()))
