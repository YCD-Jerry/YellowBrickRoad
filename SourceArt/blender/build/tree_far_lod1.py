# Usage: blender -b --factory-startup --python SourceArt/blender/build/tree_far_lod1.py -- <Far/SM_Tree_X.fbx> <T_Tree_X_BaseColor.png> <out_dir> [ratio]
# Blender headless: the forest's far LOD1 again (screenshots 51, 52 of 2026-11-05: 「远景外壳的树叶像方块浮着」). tree_far_lods.py made it a voxel shell of 600
# triangles, in which a leaf clump comes apart into floating blocks; here it is the tree's own LOD0 decimated (35%, about 2660 triangles; below that the
# collapse tears the crowns, see docs/reviews/far-trees-20261105), with LOD0's uvs, so its Far1 texture is LOD0's picture at 1024. LOD0 and LOD2 stay as they are.
import bpy, sys, os
a = sys.argv[sys.argv.index("--") + 1:]
src, basecolor, out = a[0], a[1], a[2]
ratio = float(a[3]) if len(a) > 3 else 0.35
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
lod0 = next(o for o in meshes if o.name.endswith("_LOD0"))
lod1 = next(o for o in meshes if o.name.endswith("_LOD1"))
lod2 = next(o for o in meshes if o.name.endswith("_LOD2"))
base = lod0.name[:-5]; kind = base.replace("SM_Tree_", "")
look = lod1.data.materials[0]
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
before = tuple(round(v, 3) for v in lod0.dimensions)
bpy.data.objects.remove(lod1, do_unlink=True)
new = lod0.copy(); new.data = lod0.data.copy(); new.name = f"{base}_LOD1"; new.data.name = f"{base}_LOD1"
for col in lod0.users_collection: col.objects.link(new)
for x in bpy.context.selected_objects: x.select_set(False)
new.select_set(True); bpy.context.view_layer.objects.active = new
d = new.modifiers.new("Decimate", "DECIMATE"); d.decimate_type = "COLLAPSE"; d.ratio = ratio; d.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=d.name)
new.data.materials.clear(); new.data.materials.append(look)
img = bpy.data.images.load(basecolor)
if img.size[0] > 1024: img.scale(1024, 1024)
os.makedirs(out, exist_ok=True)
img.filepath_raw = os.path.join(out, f"T_Tree_{kind}_Far1.png"); img.file_format = "PNG"; img.save()
for x in bpy.context.selected_objects: x.select_set(False)
for o in (lod0, new, lod2): o.select_set(True)
path = os.path.join(out, f"{base}.fbx")
bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, path_mode="STRIP", mesh_smooth_type="FACE")
print("LOD1", tris(new), "triangles, LOD0", tris(lod0), "LOD2", tris(lod2))
# Checked back: the same size as it came in.
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=path)
again = {o.name: (tuple(round(v, 3) for v in o.dimensions), sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in bpy.data.objects if o.type == "MESH"}
print("SIZE before", before, "after", again)
