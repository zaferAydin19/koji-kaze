# KOJI KAZE R0 — GLB analizi (Blender 3.4, arka plan). Dosyayı yalnızca okur; hiçbir şey kaydetmez.
import bpy, bmesh, sys, os, json, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
glb, out = argv[0], argv[1]
os.makedirs(out, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)

R = {}
objs = list(bpy.context.scene.objects)
def tree(o, d=0):
    lines = ["  " * d + f"{o.name} [{o.type}] loc={tuple(round(v,3) for v in o.location)} rot={tuple(round(math.degrees(v),1) for v in o.rotation_euler)} scale={tuple(round(v,3) for v in o.scale)}"]
    for c in o.children: lines += tree(c, d + 1)
    return lines
R["hierarchy"] = sum((tree(o) for o in objs if o.parent is None), [])

meshes = [o for o in objs if o.type == "MESH"]
R["mesh_objects"] = []
tot = dict(verts=0, faces=0, tris=0, quads=0, ngons=0, tri_count=0)
for o in meshes:
    me = o.data
    bm = bmesh.new(); bm.from_mesh(me)
    tris = sum(1 for f in bm.faces if len(f.verts) == 3)
    quads = sum(1 for f in bm.faces if len(f.verts) == 4)
    ngons = sum(1 for f in bm.faces if len(f.verts) > 4)
    tri_total = sum(len(f.verts) - 2 for f in bm.faces)
    nonman = sum(1 for e in bm.edges if not e.is_manifold)
    boundary = sum(1 for e in bm.edges if e.is_boundary)
    loose_v = sum(1 for v in bm.verts if not v.link_edges)
    # bağlı parçalar (adalar)
    seen = set(); islands = []
    for v in bm.verts:
        if v.index in seen: continue
        stack = [v]; seen.add(v.index); ids = []
        while stack:
            x = stack.pop(); ids.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen: seen.add(y.index); stack.append(y)
        mw = o.matrix_world
        cs = [mw @ p.co for p in ids]
        mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
        mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        islands.append(dict(verts=len(ids), min=[round(a,3) for a in mn], max=[round(a,3) for a in mx]))
    islands.sort(key=lambda i: -i["verts"])
    # çakışan köşeler
    bm2 = bm.copy()
    before = len(bm2.verts)
    bmesh.ops.remove_doubles(bm2, verts=bm2.verts, dist=1e-5)
    doubles = before - len(bm2.verts)
    bm2.free()
    # yatay dilimlerde köşe yoğunluğu (eklem topolojisi için)
    mw = o.matrix_world
    zs = [(mw @ v.co).z for v in bm.verts]
    zmin, zmax = min(zs), max(zs)
    bins = [0] * 40
    for z in zs: bins[min(39, int((z - zmin) / (zmax - zmin + 1e-9) * 40))] += 1
    uv = [l.name for l in me.uv_layers]
    # UV adaları kabaca: UV alanının kullanılan kısmı
    uvinfo = {}
    if me.uv_layers:
        lay = bm.loops.layers.uv.active
        us = [l[lay].uv for f in bm.faces for l in f.loops]
        uvinfo = dict(min=[round(min(u.x for u in us),3), round(min(u.y for u in us),3)],
                      max=[round(max(u.x for u in us),3), round(max(u.y for u in us),3)])
    R["mesh_objects"].append(dict(name=o.name, verts=len(bm.verts), faces=len(bm.faces), tris=tris, quads=quads,
        ngons=ngons, triangles=tri_total, non_manifold_edges=nonman, boundary_edges=boundary, loose_verts=loose_v,
        duplicate_verts=doubles, islands=len(islands), top_islands=islands[:25], uv_layers=uv, uv=uvinfo,
        materials=[m.name if m else None for m in me.materials], vertex_colors=[c.name for c in getattr(me, "color_attributes", [])],
        has_custom_normals=me.has_custom_normals, z_slices=bins, zrange=[round(zmin,3), round(zmax,3)],
        shape_keys=bool(me.shape_keys), vgroups=len(o.vertex_groups)))
    tot["verts"] += len(bm.verts); tot["faces"] += len(bm.faces); tot["tris"] += tris; tot["quads"] += quads
    tot["ngons"] += ngons; tot["tri_count"] += tri_total
    bm.free()
R["totals"] = tot

R["materials"] = []
for m in bpy.data.materials:
    info = dict(name=m.name, nodes=[])
    if m.use_nodes:
        for n in m.node_tree.nodes:
            d = dict(type=n.type, name=n.name)
            if n.type == "TEX_IMAGE" and n.image:
                d["image"] = n.image.name; d["size"] = list(n.image.size)
                # hangi girişe bağlı
                d["to"] = [l.to_socket.name for l in n.outputs[0].links]
            info["nodes"].append(d)
    R["materials"].append(info)
R["images"] = [dict(name=i.name, size=list(i.size), packed=i.packed_file is not None, colorspace=i.colorspace_settings.name) for i in bpy.data.images]
R["armatures"] = [o.name for o in objs if o.type == "ARMATURE"]
R["animations"] = [a.name for a in bpy.data.actions]

# genel sınırlar
allc = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
mn = Vector((min(c.x for c in allc), min(c.y for c in allc), min(c.z for c in allc)))
mx = Vector((max(c.x for c in allc), max(c.y for c in allc), max(c.z for c in allc)))
R["bounds"] = dict(min=[round(a,4) for a in mn], max=[round(a,4) for a in mx], size=[round(a,4) for a in (mx - mn)])

# ---------------------------------------------------------------- render (Workbench, ortografik, doku renkleriyle)
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "TEXTURE"
scene.render.resolution_x = 900; scene.render.resolution_y = 1100
scene.render.film_transparent = False
scene.world = bpy.data.worlds.new("w") if not scene.world else scene.world
center = (mn + mx) / 2
size = mx - mn
cam_data = bpy.data.cameras.new("cam"); cam_data.type = "ORTHO"
cam_data.ortho_scale = max(size.z, size.x, size.y) * 1.15
cam = bpy.data.objects.new("cam", cam_data); scene.collection.objects.link(cam); scene.camera = cam
dist = max(size) * 4
views = {
    "front": Vector((0, -1, 0)), "back": Vector((0, 1, 0)), "right": Vector((1, 0, 0)), "left": Vector((-1, 0, 0)),
    "three_quarter": Vector((0.7, -0.7, 0.15)).normalized(),
}
for name, d in views.items():
    cam.location = center + d * dist
    direction = center - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, f"view_{name}.png")
    bpy.ops.render.render(write_still=True)

# tel kafes (topoloji) görünümü: yan ve ön
scene.display.shading.type = "SOLID" if hasattr(scene.display.shading, "type") else None
for o in meshes:
    mod = o.modifiers.new("wf", "WIREFRAME"); mod.thickness = size.z * 0.0012; mod.use_replace = False
scene.display.shading.color_type = "SINGLE"
scene.display.shading.single_color = (0.75, 0.75, 0.75)
for name in ("front", "right"):
    d = views[name]
    cam.location = center + d * dist
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, f"wire_{name}.png")
    bpy.ops.render.render(write_still=True)

with open(os.path.join(out, "report.json"), "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1, ensure_ascii=False)
print("KOJI-R0 DONE")
