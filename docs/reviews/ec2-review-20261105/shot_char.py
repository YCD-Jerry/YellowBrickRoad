import bpy, sys, os, math
from mathutils import Vector
args = sys.argv[sys.argv.index("--")+1:]
fbx, outdir, tag = args
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
obs=[o for o in bpy.data.objects if o.type=='MESH']
# bounds
mn=Vector((1e9,)*3); mx=Vector((-1e9,)*3)
for o in obs:
    for c in o.bound_box:
        w=o.matrix_world@Vector(c); mn=Vector(map(min,mn,w)); mx=Vector(map(max,mx,w))
ctr=(mn+mx)/2; size=(mx-mn); print(tag,"size",tuple(round(s,3) for s in size))
sc=bpy.context.scene
sc.render.engine='BLENDER_WORKBENCH'; sc.render.resolution_x=900; sc.render.resolution_y=1100
sc.display.shading.light='STUDIO'; sc.display.shading.color_type='TEXTURE'
sc.world=bpy.data.worlds.new('w'); sc.world.color=(0.5,0.5,0.55)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam
cam.data.type='ORTHO'; cam.data.ortho_scale=max(size)*1.1
d=max(size)*3
for name,dirv in (('front',(0,-1,0)),('back',(0,1,0)),('side',(1,0,0)),('back34',(-0.7,0.7,0.2))):
    v=Vector(dirv).normalized()
    cam.location=ctr+v*d
    cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=os.path.join(outdir,f"{tag}_{name}.png")
    bpy.ops.render.render(write_still=True)
