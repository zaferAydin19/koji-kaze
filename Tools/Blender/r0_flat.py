import bpy, sys, os
from mathutils import Vector
a = sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0])
s = bpy.context.scene; s.render.engine = "BLENDER_WORKBENCH"
s.display.shading.light = "FLAT"; s.display.shading.color_type = "TEXTURE"
s.render.resolution_x = 900; s.render.resolution_y = 1100
cd = bpy.data.cameras.new("c"); cd.type = "ORTHO"; cd.ortho_scale = 0.58
c = bpy.data.objects.new("c", cd); s.collection.objects.link(c); s.camera = c
for n, d in (("flat_side", (0, -1, 0)), ("flat_front", (1, 0, 0))):
    c.location = Vector(d) * 2; c.rotation_euler = (-c.location).to_track_quat("-Z", "Y").to_euler()
    s.render.filepath = os.path.join(a[1], n + ".png"); bpy.ops.render.render(write_still=True)
