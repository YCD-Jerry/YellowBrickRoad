# Usage: blender -b --factory-startup --python SourceArt/blender/build/tree_far_lods.py -- <Tree.fbx> <T_Tree_X_BaseColor.png> Assets/_Project/Art/Environment/Forest/Far 600 110 0.45
# Blender headless: opaque far LODs for a Tripo tree with their own baked textures (the commander, 2026-10-31: far
# trees must not flicker; the alpha billboards and the switches to them were 77% of the flicker measured in Play mode).
# Keeps LOD0; replaces the billboard LOD1/LOD2 with closed voxel shells of the tree (`lod1`/`lod2` triangles), each
# UV-unwrapped and baked (Cycles, diffuse colour, selected to active) from LOD0's own texture.
# Args after --: in.fbx basecolor.png out_dir lod1 lod2 voxel
import bpy, sys, os
a = sys.argv[sys.argv.index("--") + 1:]
src, basecolor, out, t1, t2, voxel = a[0], a[1], a[2], int(a[3]), int(a[4]), float(a[5])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
lod0 = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("_LOD0"))
base = lod0.name[:-5]; kind = base.replace("SM_Tree_", "")
for o in list(bpy.data.objects):
    if o.type == "MESH" and (o.name.endswith("_LOD1") or o.name.endswith("_LOD2")):
        bpy.data.objects.remove(o, do_unlink=True)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def only(o):
    for s in bpy.context.selected_objects: s.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
# LOD0's material shows its texture (the FBX path was stripped), so the bake can read it.
img0 = bpy.data.images.load(basecolor)
m0 = lod0.data.materials[0]; m0.use_nodes = True
bsdf0 = next(n for n in m0.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
tex0 = m0.node_tree.nodes.new("ShaderNodeTexImage"); tex0.image = img0
m0.node_tree.links.new(tex0.outputs[0], bsdf0.inputs["Base Color"])
s = bpy.context.scene
s.render.engine = "CYCLES"; s.cycles.samples = 8; s.cycles.device = "CPU"
s.render.bake.use_selected_to_active = True; s.render.bake.cage_extrusion = voxel * 1.2; s.render.bake.max_ray_distance = voxel * 4
s.render.bake.use_pass_direct = False; s.render.bake.use_pass_indirect = False; s.render.bake.use_pass_color = True; s.render.bake.margin = 8
def shell(level, cell, target, size):
    name = f"{base}_LOD{level}"
    o = lod0.copy(); o.data = lod0.data.copy(); o.name = name; o.data.name = name
    for col in lod0.users_collection: col.objects.link(o)
    only(o)
    r = o.modifiers.new("Remesh", "REMESH"); r.mode = "VOXEL"; r.voxel_size = cell / max(lod0.scale); r.adaptivity = 0.0
    bpy.ops.object.modifier_apply(modifier=r.name)
    d = o.modifiers.new("Decimate", "DECIMATE"); d.decimate_type = "COLLAPSE"; d.ratio = min(1.0, target / max(1, tris(o))); d.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=d.name)
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.02); bpy.ops.object.mode_set(mode="OBJECT")
    img = bpy.data.images.new(f"T_Tree_{kind}_Far{level}", size, size); img.generated_color = (0.25, 0.35, 0.18, 1)
    mat = bpy.data.materials.new(f"M_Tree_{kind}_Far{level}"); mat.use_nodes = True
    t = mat.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
    mat.node_tree.links.new(t.outputs[0], next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    mat.node_tree.nodes.active = t
    o.data.materials.clear(); o.data.materials.append(mat)
    # Bake LOD0 onto this shell.
    for x in bpy.context.selected_objects: x.select_set(False)
    lod0.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type="DIFFUSE")
    img.filepath_raw = os.path.join(out, f"T_Tree_{kind}_Far{level}.png"); img.file_format = "PNG"; img.save()
    print("LOD", name, tris(o), "baked", img.filepath_raw)
    return o
l1 = shell(1, voxel * 0.45, t1, 512)
l2 = shell(2, voxel, t2, 256)
for x in bpy.context.selected_objects: x.select_set(False)
for o in (lod0, l1, l2): o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, f"{base}.fbx"), use_selection=True, apply_unit_scale=True, path_mode="STRIP", mesh_smooth_type="FACE")
print("EXPORTED", os.path.join(out, f"{base}.fbx"))
