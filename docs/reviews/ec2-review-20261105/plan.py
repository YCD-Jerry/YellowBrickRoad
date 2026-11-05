import bpy, sys, os, math
from mathutils import Vector
args=sys.argv[sys.argv.index("--")+1:]
outpng=args[0]; cx,cy,half,cut=map(float,args[1:5]); files=args[5:]; M=[]
D=r"D:\GameDev\YellowBrickRoad\Assets\_Project\Art\Environment\Ch6\City"
bpy.ops.wm.read_factory_settings(use_empty=True)
for f in files: bpy.ops.import_scene.fbx(filepath=os.path.join(D,f+".fbx"))
sc=bpy.context.scene
sc.render.engine='BLENDER_WORKBENCH'; sc.render.resolution_x=1400; sc.render.resolution_y=1400
sc.display.shading.light='STUDIO'; sc.display.shading.color_type='MATERIAL'
sc.world=bpy.data.worlds.new('w'); sc.world.color=(0.3,0.3,0.3)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam
cam.data.type='ORTHO'; cam.data.ortho_scale=half*2; H=30
cam.location=(cx,cy,H); cam.rotation_euler=(0,0,0)
cam.data.clip_start=H-cut; cam.data.clip_end=H+5
# markers
for name,(x,y) in [("M0",(3,83)),("M1",(7.5,75.5)),("M2",(8,86)),("M3",(-4,87)),("M4",(-7.5,84)),("M5",(4,78.5)),("Dor",(-3,79)),("Sc",(3,77)),("Tin",(5,80.5)),("Lion",(-2,83))]:
    bpy.ops.mesh.primitive_cylinder_add(radius=0.3,depth=0.1,location=(x,y,cut+0.05))
    o=bpy.context.object; m=bpy.data.materials.new(name); m.diffuse_color=(1,0,0,1) if name.startswith("M") else (0,0.4,1,1); o.data.materials.append(m)
sc.render.filepath=outpng; bpy.ops.render.render(write_still=True)
