import bpy as b,os
p=os.path.abspath('Assets/Characters/Player/')
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=p+'/TRASHFORM_Player.fbx')
r=next(o for o in b.context.scene.objects if o.type=='ARMATURE')
from math import *
from mathutils import Vector
for o in list(b.data.objects):
 if o!=r:b.data.objects.remove(o,do_unlink=True)
for a in b.data.actions:a.name=a.name.split('|')[-1]
r.animation_data_create()
r.animation_data.action=b.data.actions['TRASHFORM_Idle']
if r.animation_data.action.slots:r.animation_data.action_slot=r.animation_data.action.slots[0]
for a in b.data.actions:a.use_fake_user=True
sc=b.context.scene
sc.frame_start=1
sc.frame_end=int(r.animation_data.action.frame_range.y)
sc.frame_set(1)
M=[]
for n,h in zip('Canvas Denim Rubber Citrus Tape Leather Bronze Glass Trim Skin'.split(),'263748 235779 131b23 f66b17 d5e4d9 814a30 d89947 194451 9bac36 985535'.split()):
 m=b.data.materials.new(n)
 m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
 m.roughness=.19 if n=='Glass' else .68
 M.append(m)
bone='Spine'
def mesh(n,k,v,f,smooth=True):
 d=b.data.meshes.new(n);d.from_pydata(v,[],f);d.update()
 o=b.data.objects.new(n,d);sc.collection.objects.link(o)
 d.materials.append(M[k])
 for q in d.polygons:q.use_smooth=smooth
 o.vertex_groups.new(name=bone).add(range(len(v)),1,'REPLACE')
 o.parent=r;o.modifiers.new('Skin','ARMATURE').object=r
 return o
def loft(n,k,x,rows,powr=.8):
 v=[];f=[];N=32
 def t(a):return copysign(abs(a)**powr,a)
 for z,w,h,*off in rows:
  y,dx=(off+[0,0])[:2]
  for i in range(N):
   a=i*tau/N;j=len(v);l=j+1 if i<N-1 else j-N+1
   v.append((x+dx+w*t(cos(a)),y+h*t(sin(a)),z))
   if j>=N:f.append((j-N,l-N,l,j))
 f.extend([tuple(reversed(range(N))),tuple(range(len(v)-N,len(v)))])
 o=mesh(n,k,v,f)
 for q in list(o.data.polygons)[-2:]:q.use_smooth=False
def box(n,k,x,y,z,w,d,h,angle=0):
 v=[(x+a*w*cos(angle)-c*h*sin(angle),y+b1*d,z+c*h*cos(angle)+a*w*sin(angle)) for c in (-.5,.5) for a,b1 in [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]]
 o=mesh(n,k,v,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)],False)
 m=o.modifiers.new('Rounded seams','BEVEL');m.width=min(w,d,h)*.28;m.segments=3
def band(n,k,x,y,z,w,d,h):
 loft(n,k,x,[(z-h/2,w*.98,d*.98,y),(z-h*.38,w,d,y),(z+h*.38,w,d,y),(z+h/2,w*.98,d*.98,y)],.65)
loft('Utility vest',3,0,[(1.153,.261,.19),(1.18,.255,.185),(1.35,.222,.17),(1.56,.25,.183),(1.72,.28,.19),(1.83,.272,.171),(1.91,.122,.114)])
for z,w,d in [(1.27,.243,.182),(1.46,.246,.184)]:
 band('Lime piping',8,0,0,z,w,d,.083);band('Reflector',4,0,0,z,w+.003,d+.003,.054)
band('Collar',1,0,0,1.91,.126,.12,.097)
band('Waist',0,0,0,1.063,.243,.166,.195)
band('Belt',2,0,0,1.12,.254,.177,.074)
box('Clasp',6,0,-.182,1.12,.102,.024,.052)
for y in [-1,1]:
 for i in [-1,1]:
  box('Shoulder tape',4,i*.161,y*.172,1.666,.062,.031,.341,i*.07)
  box('Shoulder tape',4,i*.15,y*.143,1.845,.062,.046,.062,i*.23)
box('Zip',2,0,-.187,1.515,.021,.018,.735)
box('Slider',6,0,-.202,1.79,.024,.013,.056)
box('Radio',2,.14,-.207,1.625,.121,.069,.16)
box('Antenna',2,.18,-.211,1.763,.013,.016,.151)
for j in range(5):box('Speaker',0,.14,-.244,1.61+j*.014,.084,.007,.006)
box('Badge',0,-.134,-.205,1.63,.133,.023,.087)
box('ID',4,-.134,-.219,1.63,.11,.009,.06)
box('Photo',1,-.165,-.225,1.63,.034,.006,.045)
for j in range(3):box('Print',0,-.11,-.225,1.615+j*.014,.048,.004,.005)
bone='Neck';band('Gaiter',0,0,0,1.998,.094,.09,.157)
bone='Head'
loft('Face',9,0,[(1.997,.052,.067,-.047),(2.036,.094,.118,-.018),(2.12,.124,.14),(2.23,.128,.145),(2.302,.094,.112)])
band('Goggle strap',2,0,0,2.164,.135,.151,.048)
box('Seal',2,0,-.128,2.165,.268,.104,.111)
box('Visor',7,0,-.151,2.166,.254,.083,.088)
loft('Respirator',0,0,[(1.993,.049,.061,-.105),(2.022,.09,.078,-.106),(2.09,.1,.079,-.12),(2.152,.029,.054,-.135)])
box('Valve',2,0,-.193,2.063,.075,.041,.067)
for j in range(4):box('Vent',4,0,-.215,2.045+j*.011,.045,.005,.004)
loft('Hard hat',6,0,[(2.218,.148,.17),(2.26,.15,.17),(2.32,.132,.148),(2.36,.085,.102),(2.372,.039,.059)])
band('Brim',6,0,-.033,2.228,.163,.218,.023)
box('Crown ridge',6,0,0,2.354,.058,.207,.048)
for i,side in [(-1,'Left'),(1,'Right')]:
 bone='Head';box('Filter',2,i*.088,-.156,2.053,.069,.083,.077);box('Cartridge',6,i*.088,-.2,2.053,.06,.017,.057)
 bone=side+'UpperArm'
 loft('Sleeve',1,i*.3,[(1.423,.08,.082,0,i*.13),(1.51,.091,.092,0,i*.12),(1.54,.085,.09,0,i*.1),(1.67,.105,.11,0,i*.06),(1.79,.109,.126),(1.845,.085,.095,0,-i*.02),(1.871,.044,.055,0,-i*.044)])
 band('Cuff',0,i*.397,0,1.565,.102,.109,.062)
 x=i*.43
 bone=side+'Forearm'
 loft('Undersleeve',0,x,[(1.102,.054,.058),(1.24,.064,.067),(1.357,.083,.084),(1.46,.08,.084),(1.5,.062,.067)])
 band('Wrist',2,x,0,1.147,.067,.07,.083)
 band('Tab',6,x,0,1.154,.069,.071,.019)
 bone=side+'Hand'
 band('Glove',5,x,0,1.051,.055,.08,.14)
 for j in range(4):band('Finger',2,x-i*.012,j*.035-.052,.958+.009*abs(j-1),.033,.018,.116-.016*abs(j-1))
 band('Thumb',5,x-i*.037,-.067,1.023,.032,.036,.108)
 x=i*.17
 bone=side+'UpperLeg'
 loft('Cargo',0,x,[(.596,.095,.108),(.67,.109,.114),(.71,.104,.113),(.738,.116,.125),(.93,.131,.149,0,-i*.03),(1.06,.128,.144,0,-i*.051),(1.103,.109,.129,0,-i*.053)])
 box('Pocket',0,i*.279,0,.852,.071,.21,.193)
 box('Flap',1,i*.309,0,.908,.027,.216,.056)
 bone=side+'LowerLeg'
 loft('Trouser',0,x,[(.218,.087,.098),(.29,.1,.105),(.32,.093,.103),(.35,.102,.109),(.446,.107,.12,.012),(.554,.112,.124),(.64,.102,.109),(.689,.092,.1)])
 box('Kneepad',2,x,-.104,.631,.164,.065,.164)
 for j in range(3):box('Rib',0,x,-.136,.59+j*.04,.125,.015,.023)
 band('Reflector',4,x,.004,.383,.108,.117,.046)
 bone=side+'Foot'
 band('Sole',2,x,-.088,.046,.114,.217,.064)
 for j in range(7):box('Tread',2,x,-.26+j*.056,.017,.189,.037,.034)
 loft('Boot',5,x,[(.065,.11,.208,-.088),(.123,.109,.203,-.088),(.159,.104,.175,-.062),(.201,.096,.123,-.013),(.277,.097,.11)],.58)
 band('Ankle',2,x,0,.266,.103,.115,.052)
 box('Toe guard',2,x,-.23,.104,.213,.143,.088)
 for j in range(4):box('Lace',6,x,-.18+j*.019,.168+j*.019,.124,.022,.012)
base=os.path.abspath('BlenderModels/Recovery')
b.ops.object.select_all(action='DESELECT')
for o in list(sc.objects):
 if o.type=='MESH':
  b.context.view_layer.objects.active=o
  if o.modifiers.get('Rounded seams'):
   o.modifiers.move(1,0)
   b.ops.object.modifier_apply(modifier='Rounded seams')
  o.select_set(True)
b.ops.object.join()
b.context.object.name='Recovery Worker'
b.ops.export_scene.fbx(filepath=p+'/Recovery.fbx',object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
r.hide_set(True)
b.ops.object.camera_add(location=(2,-7,2.7))
cam=b.context.object;sc.camera=cam
cam.rotation_euler=(Vector((0,0,1.19))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=2.72
sc.render.engine='BLENDER_WORKBENCH'
sh=sc.display.shading;sh.color_type='MATERIAL';sh.show_cavity=True;sh.cavity_type='BOTH';sh.show_specular_highlight=True
sc.render.resolution_x=640;sc.render.resolution_y=900;sc.render.resolution_percentage=100
sc.render.filepath=base+'.png'
for area in b.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA'
  area.spaces.active.overlay.show_overlays=False
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=base+'.blend')
b.ops.render.render(write_still=True)
import bpy as b,os
p=os.path.abspath('Assets/Characters/Player/')
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=p+'/Recovery.fbx')
r=next(o for o in b.context.scene.objects if o.type=='ARMATURE')
print(len(r.data.bones),list(b.data.actions),len(b.data.objects))
