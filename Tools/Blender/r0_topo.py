# KOJI KAZE R0 — kaynaşık (UV dikişleri birleştirilmiş) kopyada gerçek geometri adaları, delikler ve eklem çevresi.
# Yalnızca bellekte çalışır; hiçbir dosya kaydedilmez.
import bpy, bmesh, sys, os, json, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
glb, out = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
o = [x for x in bpy.context.scene.objects if x.type == "MESH"][0]
mw = o.matrix_world
bm = bmesh.new(); bm.from_mesh(o.data)
bm.transform(mw)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
R = {}
R["welded_verts"] = len(bm.verts)
R["boundary_edges"] = sum(1 for e in bm.edges if e.is_boundary)
R["nonmanifold_edges"] = sum(1 for e in bm.edges if not e.is_manifold)
R["wire_edges"] = sum(1 for e in bm.edges if e.is_wire)
R["degenerate_faces"] = sum(1 for f in bm.faces if f.calc_area() < 1e-10)
areas = sorted(f.calc_area() for f in bm.faces)
R["face_area_median"] = areas[len(areas)//2]
R["face_area_p01_p99"] = [areas[len(areas)//100], areas[len(areas)*99//100]]

# Adalar
seen = set(); isl = []
for v in bm.verts:
    if v.index in seen: continue
    st = [v]; seen.add(v.index); ids = []
    while st:
        x = st.pop(); ids.append(x)
        for e in x.link_edges:
            y = e.other_vert(x)
            if y.index not in seen: seen.add(y.index); st.append(y)
    cs = [p.co for p in ids]
    mn = [min(c[i] for c in cs) for i in range(3)]; mx = [max(c[i] for c in cs) for i in range(3)]
    bnd = sum(1 for p in ids for e in p.link_edges if e.is_boundary) // 2
    isl.append(dict(verts=len(ids), min=[round(a,3) for a in mn], max=[round(a,3) for a in mx], boundary=bnd))
isl.sort(key=lambda i: -i["verts"])
R["islands"] = len(isl)
R["island_list"] = isl[:15]

# Delik kenar döngüleri (sınır kenarlarından zincir): sayı ve konum
bedges = [e for e in bm.edges if e.is_boundary]
used = set(); loops = []
for e in bedges:
    if e.index in used: continue
    chain = []; st = [e]; used.add(e.index)
    while st:
        x = st.pop(); chain.append(x)
        for v in x.verts:
            for y in v.link_edges:
                if y.is_boundary and y.index not in used: used.add(y.index); st.append(y)
    pts = [v.co for x in chain for v in x.verts]
    c = sum(pts, Vector()) / len(pts)
    loops.append(dict(edges=len(chain), center=[round(a,3) for a in c]))
loops.sort(key=lambda l: -l["edges"])
R["holes"] = len(loops); R["hole_list"] = loops[:12]

# Eklem çevresi yoğunluğu: belirli kürelerde köşe sayısı ve ortalama kenar uzunluğu
H = 0.5
def probe(name, p, r):
    vs = [v for v in bm.verts if (v.co - Vector(p)).length < r]
    es = set(e for v in vs for e in v.link_edges)
    L = [e.calc_length() for e in es]
    return dict(name=name, verts=len(vs), mean_edge=round(sum(L)/len(L),5) if L else None)
R["global_mean_edge"] = round(sum(e.calc_length() for e in bm.edges)/len(bm.edges), 5)
with open(os.path.join(out, "topo.json"), "w", encoding="utf-8") as f:
    json.dump(R, f, indent=1)

# Yatay ve dikey kesit profilleri: z dilimlerinde X ve Y genişliği (eklem yerlerini bulmak için)
prof = []
for i in range(50):
    z0 = -0.25 + i * 0.01; z1 = z0 + 0.01
    vs = [v.co for v in bm.verts if z0 <= v.co.z < z1]
    if not vs: prof.append((round(z0,2), 0)); continue
    prof.append((round(z0,2), len(vs), round(min(v.x for v in vs),3), round(max(v.x for v in vs),3), round(min(v.y for v in vs),3), round(max(v.y for v in vs),3)))
with open(os.path.join(out, "profile.json"), "w") as f: json.dump(prof, f)
print("KOJI-R0 TOPO DONE")
