import bpy as b, math
from mathutils import Vector
from pathlib import Path
src=Path(b.data.filepath).parent
s=b.context.scene
b.context.preferences.filepaths.save_version=0
s.world=b.data.worlds.new('Daylight')
s.world.color=(.46,.58,.69)
b.ops.object.light_add(type='SUN',location=(0,0,30))
sun=b.context.object;sun.rotation_euler=(.62,.42,-.64);sun.data.energy=3.1;sun.data.angle=.14
b.ops.object.camera_add(location=(61,62,49))
cam=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=104
cam.rotation_euler=(Vector((1,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
s.camera=cam
s.render.engine='CYCLES';s.cycles.samples=3;s.cycles.use_denoising=True
s.render.resolution_x=1280;s.render.resolution_y=900;s.render.resolution_percentage=100
s.render.filepath=str(src/'YardOverview.png')
# Existing game assets are linked as a layout reference in a separate collection.
ref=b.data.collections.new('Unity layout reference');s.collection.children.link(ref)
def put(o):
 for c in list(o.users_collection):c.objects.unlink(o)
 ref.objects.link(o)
def slab(x,y,z,w,d,h,c):
 b.ops.mesh.primitive_cube_add(size=1,location=(-x,-y,z))
 ob=b.context.object;ob.dimensions=(w,d,h)
 m=b.data.materials.new('Reference');m.diffuse_color=(*c,1);ob.data.materials.append(m);put(ob)
slab(0,0,-.1,80,80,.2,(.18,.22,.24))
for x,y,w,d in [(-17,0,26,20),(17,0,26,20),(0,-25,60,15),(0,24,60,20)]:slab(x,y,.05,w,d,.1,(.32,.39,.39))
slab(-23.99,-4.46,.115,5,5,.07,(.052,.125,.156))
for path,x,y,z,scale,angle in [('TRASHFORM_Recycling_Factory',0,24,0,1,math.pi),('Conveyor/TRASHFORM_Conveyor_Belt',-14,0,0,1.5,0)]+[('Bins/TRASHFORM_Bin_'+n,-29+6*i,4,.1,1,0) for i,n in enumerate(['Plastic','Paper','Metal','Glass'])]:
 b.ops.object.select_all(action='DESELECT')
 b.ops.import_scene.fbx(filepath=str((Path('Assets/Models/Level2')/(path+'.fbx')).resolve()))
 objects=list(b.context.selected_objects)
 from mathutils import Matrix
 for ob in objects:
  if ob.parent is None:ob.matrix_world=Matrix.Translation((-x,-y,z))@Matrix.Rotation(angle,4,'Z')@Matrix.Scale(scale,4)@ob.matrix_world
  put(ob)
for area in b.context.screen.areas:
 if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA'
b.ops.wm.save_as_mainfile(filepath=str(src/'RecyclingYard.blend'))
b.ops.render.render(write_still=True)
