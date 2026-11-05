# Far-shell question: old shells against plain decimation of the tree itself, rendered side by side. Writes one PNG; touches nothing in the project.
import bpy, sys, os, math
A = sys.argv[sys.argv.index("--") + 1:]
far_dir, tex_dir, out = A[0], A[1], A[2]
kinds = ["Round", "Pine", "Fruit", "Tall", "Birch"]
bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
s.render.engine = "BLENDER_WORKBENCH"
s.display.shading.light = "FLAT"
s.display.shading.color_type = "TEXTURE"
s.display.shading.show_shadows = False
s.render.resolution_x, s.render.resolution_y = 1800, 1400
s.render.film_transparent = False
s.world = bpy.data.worlds.new("w")
s.world.color = (0.75, 0.8, 0.85)
s.display.shading.background_type = "WORLD" if hasattr(s.display.shading, "background_type") else None
report = []
def textured(obj, path):
    img = bpy.data.images.load(path, check_existing=True)
    mat = bpy.data.materials.new(os.path.basename(path)); mat.use_nodes = True
    n = mat.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img
    b = next(x for x in mat.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    mat.node_tree.links.new(n.outputs[0], b.inputs["Base Color"])
    mat.node_tree.nodes.active = n
    obj.data.materials.clear(); obj.data.materials.append(mat)
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
spacing = 0
for col, kind in enumerate(kinds):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f"{far_dir}/SM_Tree_{kind}.fbx")
    new = [o for o in bpy.data.objects if o not in before]
    l0 = next(o for o in new if o.type == "MESH" and o.name.endswith("_LOD0"))
    l1 = next(o for o in new if o.type == "MESH" and o.name.endswith("_LOD1"))
    l2 = next(o for o in new if o.type == "MESH" and o.name.endswith("_LOD2"))
    size = max(l0.dimensions)
    if col == 0:
        spacing = size * 1.25
    import glob
    base = glob.glob(f"{tex_dir}/**/T_Tree_{kind}_BaseColor.png", recursive=True)[0]
    textured(l0, base)
    textured(l1, f"{far_dir}/T_Tree_{kind}_Far1.png")
    textured(l2, f"{far_dir}/T_Tree_{kind}_Far2.png")
    rows = [("old600", l1), ("old110", l2)]
    for ratio, label in ((0.35, "dec2660"), (0.12, "dec900"), (0.05, "dec380")):
        c = l0.copy(); c.data = l0.data.copy(); bpy.context.collection.objects.link(c)
        m = c.modifiers.new("d", "DECIMATE"); m.decimate_type = "COLLAPSE"; m.ratio = ratio
        bpy.context.view_layer.objects.active = c
        for x in bpy.context.selected_objects: x.select_set(False)
        c.select_set(True)
        bpy.ops.object.modifier_apply(modifier=m.name)
        rows.append((label, c))
        report.append(f"{kind} {label} {tris(c)}")
    rows.insert(0, ("full", l0))
    for row, (label, o) in enumerate(rows):
        o.parent = None
        o.location = (col * spacing, 0, -row * spacing)
        o.rotation_euler = l0.rotation_euler
cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = spacing * 6.4
camo = bpy.data.objects.new("c", cam); bpy.context.collection.objects.link(camo)
camo.location = (2 * spacing, -200, -2.2 * spacing); camo.rotation_euler = (math.pi / 2, 0, 0)
s.camera = camo
s.render.filepath = out
bpy.ops.render.render(write_still=True)
print("REPORT", "; ".join(report))
