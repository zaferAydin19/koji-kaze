# KOJI KAZE R0 — adaları renklendirip render eder, eklem tel kafes yakın çekimleri alır. Hiçbir şey kaydetmez.
import bpy, bmesh, sys, os, math, colorsys
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
glb, out = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
o = [x for x in bpy.context.scene.objects if x.type == "MESH"][0]
bpy.context.view_layer.objects.active = o
o.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.remove_doubles(threshold=1e-5)
bpy.ops.mesh.separate(type="LOOSE")
bpy.ops.object.mode_set(mode="OBJECT")
parts = sorted([x for x in bpy.context.scene.objects if x.type == "MESH"], key=lambda x: -len(x.data.vertices))
lines = []
for i, p in enumerate(parts):
    h = (i * 0.137) % 1.0
    c = colorsys.hsv_to_rgb(h, 0.75, 0.95)
    p.color = (c[0], c[1], c[2], 1)
    bb = [p.matrix_world @ Vector(b) for b in p.bound_box]
    mn = [min(b[k] for b in bb) for k in range(3)]; mx = [max(b[k] for b in bb) for k in range(3)]
    lines.append(f"{i:2d} verts={len(p.data.vertices):5d} color=({c[0]:.2f},{c[1]:.2f},{c[2]:.2f}) min={[round(a,3) for a in mn]} max={[round(a,3) for a in mx]}")
open(os.path.join(out, "islands.txt"), "w").write("\n".join(lines))

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "OBJECT"
scene.render.resolution_x = 900; scene.render.resolution_y = 1100
cam_data = bpy.data.cameras.new("cam"); cam_data.type = "ORTHO"
cam = bpy.data.objects.new("cam", cam_data); scene.collection.objects.link(cam); scene.camera = cam

def shoot(name, center, d, scale, res=(900, 1100)):
    scene.render.resolution_x, scene.render.resolution_y = res
    cam_data.ortho_scale = scale
    cam.location = Vector(center) + Vector(d).normalized() * 2
    cam.rotation_euler = (Vector(center) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, name)
    bpy.ops.render.render(write_still=True)

C = (0, 0, 0)
shoot("isl_front.png", C, (1, 0, 0), 0.58)
shoot("isl_side.png", C, (0, -1, 0), 0.58)
shoot("isl_back34.png", C, (-0.7, 0.7, 0.2), 0.58)

# Tel kafes yakın çekimleri (tek renk + kenarlar)
scene.display.shading.color_type = "SINGLE"
scene.display.shading.single_color = (0.8, 0.8, 0.8)
scene.display.shading.show_xray = False
for p in parts:
    m = p.modifiers.new("wf", "WIREFRAME"); m.thickness = 0.00035; m.use_replace = False; m.use_even_offset = False
    m.material_offset = 0
# omuz/koltuk altı (önden), kalça/kasık (önden), dirsek (yandan), diz (yandan)
shoot("wire_shoulder_front.png", (0.03, -0.07, -0.02), (1, 0, 0), 0.14, (900, 900))
shoot("wire_hip_front.png", (0.03, 0, -0.13), (1, 0, 0), 0.16, (900, 900))
shoot("wire_arm_side.png", (0.03, -0.1, -0.06), (0, -1, 0), 0.16, (900, 900))
shoot("wire_leg_side.png", (0.03, -0.04, -0.18), (0, -1, 0), 0.16, (900, 900))
shoot("wire_head_side.png", (0.0, 0, 0.13), (0, -1, 0), 0.28, (900, 900))
print("KOJI-R0 ISLANDS DONE")
