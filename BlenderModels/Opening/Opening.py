import bpy as b, math, os, random, glob, sys
from math import *
from mathutils import Vector as V, Matrix as M
from pathlib import Path
random.seed(81)
D=Path(__file__).resolve().parent
(D/'frames').mkdir(exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene;sc.render.engine='BLENDER_WORKBENCH'
sc.render.resolution_x=1280;sc.render.resolution_y=720;sc.render.resolution_percentage=100
sc.render.fps=24;sc.frame_start=1;sc.frame_end=1080
sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=96
sc.render.filepath=str(D/'frames')+'/'
sh=sc.display.shading;sh.light='STUDIO';sh.studio_light='outdoor.sl';sh.color_type='MATERIAL';sh.show_shadows=True;sh.shadow_intensity=.36;sh.show_cavity=False;sh.show_specular_highlight=True
sc.display.light_direction=(.46,.36,.81);sc.display.render_aa='5'
sc.view_settings.view_transform='Standard'
sc.world=b.data.worlds.new('Sky')
def rgb(h):return tuple((i/255)**2.2 for i in bytes.fromhex(h))
def key(o,p,t):o.keyframe_insert(data_path=p,frame=1+round(24*t))
def loc(o,p,t):o.location=p;key(o,'location',t)
def rot(o,p,t):o.rotation_euler=p;key(o,'rotation_euler',t)
def size(o,s,t):o.scale=(s,)*3 if isinstance(s,(float,int)) else s;key(o,'scale',t)
def change(m,h,t):
 m.diffuse_color=(*rgb(h),1);key(m,'diffuse_color',t)
def fade(m,a,z):
 for t,h in [(0,a),(15,a),(24,z),(37,z)]:change(m,h,t)
for t,h in [(0,'83d3ec'),(15,'83d3ec'),(24,'85786a'),(32,'697681'),(36,'f4c78a')]:
 sc.world.color=rgb(h);key(sc.world,'color',t)
mats={}
def mat(h):
 if h not in mats:
  m=b.data.materials.new(h);m.diffuse_color=(*rgb(h),1);mats[h]=m
 return mats[h]
def obj(n,mesh=None,parent=None):
 o=b.data.objects.new(n,mesh);sc.collection.objects.link(o);o.parent=parent;return o
shapes={}
for shape in ['box','orb','cyl']:
 if shape=='box':b.ops.mesh.primitive_cube_add(size=1)
 elif shape=='cyl':b.ops.mesh.primitive_cylinder_add(vertices=12,radius=.5,depth=1)
 else:b.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=.5)
 o=b.context.object;shapes[shape]=o.data;b.data.objects.remove(o,do_unlink=True)
cache={}
def prop(h,p,s,shape='box',par=None):
 k=(h,shape)
 if k not in cache:
  d=shapes[shape].copy();d.materials.append(mat(h));cache[k]=d
 o=obj(shape,cache[k],par);o.location=p;o.scale=s;return o
def ball(h,p,s,par=None):return prop(h,p,s,'orb',par)
def rod(h,a,z,w,par=None):
 d=V(z)-V(a);o=prop(h,(V(a)+V(z))/2,(w,w,d.length),'cyl',par);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return o
def asset(p):
 b.ops.object.select_all(action='DESELECT')
 b.ops.import_scene.fbx(filepath=os.path.abspath(glob.glob('Assets/Models/'+p+'.fbx')[0]))
 parts=list(b.context.selected_objects)
 for o in parts:
  if o.type!='MESH':b.data.objects.remove(o,do_unlink=True)
 b.context.view_layer.objects.active=next(o for o in parts if o in list(b.data.objects) and o.type=='MESH') if False else b.context.selected_objects[0]
 b.ops.object.join()
 o=b.context.object;b.ops.object.transform_apply(location=True,rotation=True,scale=True)
 d=o.data;b.data.objects.remove(o,do_unlink=True);return d
def inst(d,p,s=1,a=0):
 o=obj(d.name,d);o.location=p;o.scale=(s,)*3;o.rotation_euler.z=a;return o
building,shop,tree,lamp,bench,bottle,can,paper,box=[asset(p) for p in ['Environment/Buildings/*CityBuilding','Environment/Buildings/*GroceryShop','Environment/Tree','Environment/Streetlight','Waste/Park_bench','Waste/Plastic_Bottle','Waste/Soda_Can','Waste/newspaper','Waste/*Cardboard_Box']]
for m in tree.materials:
 if 'Leaves' in m.name:fade(m,random.choice(['419958','69b744','7abc50']),'735a39')
for m in building.materials:
 if 'Glass' in m.name or 'Window' in m.name:fade(m,'67bed3','536167')
for m in paper.materials:m.diffuse_color=(*rgb('dbd4b9'),1)
prop('629568',(0,9,-.28),(180,180,.45));prop('495762',(0,6,-.08),(10,110,.16))
for s in [-1,1]:
 prop('ddc9af',(s*7.8,5,.06),(5.6,110,.12))
 prop('f5e9ce',(s*4.97,5,.08),(.2,110,.16))
 prop('eac555',(s*4.55,5,.008),(.09,110,.015))
 for y in range(-30,47,3):prop('a9a39a',(s*7.8,y,.124),(5.5,.024,.006))
 for j,y in enumerate(range(-30,49,6)):
  if j in [5,8] and s==-1:
   inst(shop,(-11,y,.17),.94,pi/2);continue
  if s==1 and y in [12,18,24]:continue
  ob=inst(building,(s*10.3,y,.12),1.17,-s*pi/2)
  ob.scale.z=random.choice([1.1,1.45,1.8])
  if j%2==0:inst(lamp,(s*5.65,y+1,.12),1.14,pi if s==1 else 0)
  inst(tree,(s*6.25,y-1.3,.12),random.uniform(.78,1.17))
 for y in [-7,6,21]:inst(bench,(s*7.1,y,.12),.78,-s*pi/2)
for y in range(-42,53,4):
 if y not in [2,6]:prop('f5ecce',(0,y,.009),(.12,2,.014))
for x in range(-4,5):prop('e4e3d9',(x,5,.011),(.56,2.6,.016))
for i in range(62):
 x=random.choice([-1,1])*random.uniform(17,42);y=random.uniform(-20,55)
 if i<14:x=random.uniform(-26,26);y=random.uniform(48,62)
 h=random.uniform(9,28);w=random.uniform(4,8)
 c=random.choice(['6797a6','a3c1c9','e2b595','a6b0b7','79919d'])
 prop(c,(x,y,h/2),(w,5,h));prop('556978',(x,y,h),(w+.2,5.2,.4))
 for j in range(3,int(h),3):prop('416079',(x,y-2.52,j),(w*.8,.06,1.12))
for i in range(24):
 x=random.uniform(-60,60);y=random.uniform(24,62);z=random.uniform(14,22)
 ball('fff9e7',(x,y,z),(random.uniform(8,18),5,random.uniform(1,3)))
for c,a in [('629568','665d41'),('ddc9af','8a7b6c'),('495762','30373d'),('fff9e7','94867a'),('a3c1c9','665f58'),('e2b595','926855')]:fade(mat(c),c,a)
# East-side mill and expanding plumes
prop('844638',(15,19,3),(12,15,6));prop('364753',(15,19,6),(12.5,15.6,.6))
for j in range(3):
 x=11+j*3.5;y=17+2*j
 prop('99462d',(x,y,8),(1.45,1.45,16),'cyl')
 for z in [11,14]:prop('e3d3aa',(x,y,z),(1.48,1.48,1.48),'cyl')
 for i in range(26):
  t=12+i*.54+j*.38;o=ball('4c4b48',(x,y,16),(1,1,1))
  for age in [0,1,3,6,10]:
   loc(o,(x-age**1.5*.85+sin(i)*.45,y+age*.75+j*.12,16+age*1.8-age**2*.075),t+age)
   size(o,0 if age==0 else (age*1.44+1,age+1,age*.71+1.4),t+age)
# Traffic
for i in range(10):
 s=(-1)**i;x=s*2.6;car=obj('City car');car.rotation_euler.z=pi if s==1 else 0
 col=['f0a531','e05740','158891','dbedec','305e7d'][i%5]
 prop(col,(0,0,.67),(1.82,3.8,.72),par=car);prop('253f52',(0,.14,1.23),(1.6,2.14,.65),par=car)
 prop(col,(0,.14,1.59),(1.67,2.23,.11),par=car)
 for q in [-1,1]:
  prop('fff3be',(q*.62,-1.91,.72),(.42,.04,.2),par=car)
  prop('cf3626',(q*.62,1.91,.72),(.42,.04,.2),par=car)
  for a in [-1.21,1.21]:rod('1c2831',(q*.79,a,.4),(q*.99,a,.4),.74,car)
 t=1+i*1.73
 loc(car,(x,-s*55,0),t-6);loc(car,(x,0,0),t);loc(car,(x,s*65,0),t+7)
 size(car,1,18);size(car,0,19)
# walking citizens
def citizen(i,x,y,dir,coat):
 root=obj('Pedestrian');root.rotation_euler.z=dir
 skin=['b97652','84543f','edaf85'][i%3]
 ball(coat,(0,0,1.15),(.56,.37,.77),root)
 ball(skin,(0,-.026,1.68),(.36,.35,.45),root);ball('31252a',(0,.015,1.805),(.39,.39,.266),root)
 for q in [-1,1]:
  ball('25232b',(q*.07,-.184,1.69),(.033,.027,.042),root)
  ball(skin,(q*.17,0,1.675),(.063,.07,.099),root)
  leg=obj('Stride',None,root);leg.location=(q*.13,0,.93)
  rod('263852',(0,0,0),(0,0,-.81),.208,leg);prop('222936',(0,-.068,-.86),(.2,.35,.145),par=leg)
  arm=obj('Swing',None,root);arm.location=(q*.26,0,1.4)
  rod(coat,(0,0,0),(q*.047,0,-.35),.175,arm)
  rod(skin,(q*.047,0,-.34),(q*.06,-.09,-.65),.126,arm)
  ball(skin,(q*.06,-.09,-.65),(.14,.14,.18),arm)
  for j in range(44):
   t=j*.5;a=.4*q*(-1)**j
   rot(leg,(a,0,0),t);rot(arm,(-a,0,0),t)
  if i==0 and q==1:
   for t,a in [(7.5,.45),(8,.86),(8.5,1.38),(9,.6)]:rot(arm,(a,-.35,0),t)
 for t in [0,8.5,22]:
  loc(root,(x+(t-8.5)*sin(dir)*1.32,y-(t-8.5)*cos(dir)*1.32,.13 if i else .013),t)
 size(root,1,18);size(root,0,20)
citizen(0,-1.5,3.45,pi/2,'d65d37')
for i in range(14):citizen(i+1,random.choice([-7.4,7.15,-6.86,6.9]),-14+3.4*i,(i%2)*pi,['f9ae31','247d84','bd4b36','46567a'][i%4])
# Litter accumulates, with each object falling and settling
for i in range(186):
 d=random.choice([bottle,can,can,paper,box]);s={bottle:.17,can:.24,paper:.73,box:.32}[d]
 x=random.uniform(-4.46,4.46);y=random.uniform(-6,28)
 if abs(x)<1.3 and -3<y<4.4:continue
 a=random.random()*tau;t=random.uniform(13,24)
 z={bottle:.093,can:.11,paper:.026,box:.03}[d]
 ob=inst(d,(x,y,z),s,a)
 size(ob,0,t-.7);size(ob,s,t-.45)
 loc(ob,(x-.55,y+.24,z+1.2),t-.7);loc(ob,(x,y,z),t);loc(ob,(x+.05,y,z+.048),t+.09);loc(ob,(x+.13,y,z),t+.22)
 rot(ob,(0,1,a-1),t-.7);rot(ob,(pi/2 if d in [can,bottle] else 0,0,a),t)
for i in range(13):
 o=inst(paper,(-12,3,1),.72);t=13+i*1.25
 for j in range(8):
  loc(o,(-11+3*j,2+i%4+.7*sin(j),1.26+.88*sin(j+i)),t+j*.52)
  rot(o,(i+j*.9,.45*sin(j),j*.55),t+j*.52)
# Worker, using the original skinned mesh
with b.data.libraries.load(str(Path('BlenderModels/FieldWorker.blend').resolve())) as (lib,tgt):
 tgt.objects=[n for n in lib.objects if n in ['Recovery Worker','TRASHFORM_Player_Rig']]
for o in tgt.objects:sc.collection.objects.link(o);o.hide_set(False);o.hide_render=False
rig=next(o for o in tgt.objects if o.type=='ARMATURE')
rig.animation_data_clear();rig.hide_render=True
hero=next(o for o in tgt.objects if o.type=='MESH')
for m in hero.data.materials:
 if 'Canvas' in m.name:m.diffuse_color=(.03,.068,.092,1)
 if 'Citrus' in m.name:m.diffuse_color=(1,.23,.015,1)
rig.location=(0,0,0);rig.rotation_euler=(0,0,0)
sc.frame_set(1)
rest={p.name:p.bone.matrix_local.copy() for p in rig.pose.bones}
def around(pt,a):return M.Translation(pt)@M.Rotation(a,4,'X')@M.Translation(-V(pt))
def pose(t,f,walk=0,raisehand=0):
 transforms={}
 knee=around((0,0,.2),1.085*f)
 thigh=knee@around((0,0,.65),-2.17*f)
 hip=thigh@V((0,0,1.08))-V((0,0,1.08))
 spine=M.Translation(hip)@around((0,0,1.08),1.03*f)
 transforms['Root']=M.Translation(hip)
 for n in ['Spine','Head','Neck']:transforms[n]=spine
 for q,side in [(1,'Right'),(-1,'Left')]:
  stride=around((0,0,1.08),q*walk)
  transforms[side+'UpperLeg']=stride@thigh
  transforms[side+'LowerLeg']=stride@knee
  transforms[side+'Foot']=stride
  arm=spine@around((0,0,1.82),-1.03*f-walk*q+(.14*f if q==1 else -.72*f))
  fore=arm@around((0,0,1.47),-raisehand if q==1 else 0)
  transforms[side+'UpperArm']=arm;transforms[side+'Forearm']=fore;transforms[side+'Hand']=fore
 for p in rig.pose.bones:
  parent=p.parent
  p.matrix_basis=rest[p.name].inverted()@(transforms[parent.name].inverted() if parent else M.Identity(4))@transforms[p.name]@rest[p.name]
  for k in ['location','rotation_quaternion','scale']:key(p,k,t)
 return transforms['RightHand']@V((.43,-.048,.99))
for o in [hero,rig]:
 o.hide_render=True;key(o,'hide_render',24);o.hide_render=False;key(o,'hide_render',25)
for j in range(11):
 t=25+j*.5;loc(rig,(0,5-j*.5,.012),t);pose(t,0,(-1)**j*.285 if j<10 else 0)
loc(rig,(0,0,.012),31)
pose(30.6,0)
for t,f in [(31,.2),(31.5,.65),(32,1),(32.5,1),(33,.75),(33.6,.25),(34,0),(34.7,0),(36.8,0)]:
 hand=pose(t,f,0,max(0,min(1,(t-32.5)/2))*1.38)
 if t==32:print('HAND',hand)
# Bottle spins down from the pedestrian's hand
main=inst(bottle,(0,0,0),.184)
size(main,0,7.94);size(main,.184,8)
for t,p,a in [(8,(-1.49,3.89,.72),0),(8.5,(-.88,3.82,1.10),.28),(9.04,(-.53,2.6,2.12),2.4),(9.57,(-.17,1.6,.34),4.38),(9.76,(.04,.99,.46),5.12),(10.1,(.28,.02,.105),7.86),(10.48,(.39,-.32,.18),7.84),(11,(.43,-.345,.1),7.854),(32.5,(.43,-.345,.1),7.854)]:
 loc(main,p,t);rot(main,(a,0,0),t)
for t,f in [(32.6,.98),(33,.75),(33.6,.25),(34,0),(34.7,0),(36.8,0)]:
 r=max(0,min(1,(t-32.5)/2))*1.38;hand=pose(t,f,0,r)
 a=(1-r/1.38)*pi/2
 loc(main,hand+V((0,.26*sin(a),-.26*cos(a)+.012)),t);rot(main,(2*pi+a,0,0),t)
# Camera cuts
b.ops.object.camera_add();cam=b.context.object;sc.camera=cam
cam.data.clip_start=.035;cam.data.clip_end=250
def shot(t,p,q,lens):
 loc(cam,p,t);rot(cam,(V(q)-V(p)).to_track_quat('-Z','Y').to_euler(),t);cam.data.lens=lens;key(cam.data,'lens',t)
shot(0,(1,-14,15),(0,17,6.5),28)
shot(4.96,(1,-7,6.5),(0,11,2.8),32)
shot(5,(-3,-6,1.6),(-6,5,2.2),32)
shot(7.96,(-2.7,-2,1.5),(-6,8,1.95),34)
shot(8,(-1.2,-1.5,1.44),(-1.83,3.8,1.28),49)
shot(8.55,(-1,-1.35,1.35),(-1.24,3.7,1.29),49)
shot(9.05,(-1,-1.28,1.14),(-.46,2.45,1.73),47)
shot(9.56,(-.65,-1.69,.51),(-.1,1.38,.49),47)
shot(10.2,(-.27,-2.02,.31),(.32,-.05,.22),52)
shot(12.46,(-.4,-2.25,.25),(.43,-.72,.17),53)
shot(12.5,(1,1,4),(13,16,11),27)
shot(16.96,(3,4,7),(12,18,16),29)
shot(17,(1,-6,6.5),(0,11,2.8),32)
shot(24.96,(.4,-5,4),(0,10,2.1),35)
shot(25,(.85,9.6,2.15),(0,4.5,1.32),30)
shot(29.96,(1.55,4.25,2),(0,-1,1.06),33)
shot(30,(2.94,-3.5,1.24),(0,0,1.14),40)
shot(31.4,(2.54,-3.18,.87),(0,-.22,.95),38)
shot(32.46,(2.44,-3.05,.74),(.06,-.47,.83),34)
shot(32.5,(1.88,-1.75,.44),(.41,-.55,.31),55)
shot(33.5,(1.8,-2.3,1.05),(.42,-.54,1.1),49)
shot(34.2,(1.35,-2.93,1.45),(.18,-.18,1.6),42)
shot(36.96,(.8,-3.14,1.66),(.12,-.22,1.68),46)
# Rain crossing street, softening at the pickup
for i in range(195):
 x=random.uniform(-5,5);y=random.uniform(-3,7);z=random.uniform(0,7)
 o=rod('b6cbd0',(x,y,z),(x+.04,y,z+.23),.008)
 s=o.scale.copy();size(o,0,23);size(o,s,25);size(o,s,31);size(o,0,33)
 for j in range(13):
  t=23+j*.92+z/8
  loc(o,(x+.55,y,7.4),t);loc(o,(x-.7,y,-.4),t+.87)
for i in range(7):
 o=obj('Bird');loc(o,(-10-i*.95,17+i,9+i*.48),0);loc(o,(18-i*.95,22+i,10+i*.48),7)
 for q in [-1,1]:
  wing=ball('203d47',(0,0,0),(.16,.62,.08),o)
  for j in range(34):
   a=.55*(-1)**j
   rot(wing,(q*a,0,0),j*.22);loc(wing,(0,q*.28,.29*sin(a)),j*.22)
# Title stage
prop('071e26',(0,106,5),(38,.2,25))
for i in range(120):
 x=random.uniform(-8,8);z=random.uniform(0,9);r=random.uniform(.012,.049)
 ob=ball(random.choice(['278765','186050','175156','5cb894']),(x,104,z),(r,r,r))
 loc(ob,(x,104,z-1.25),37);loc(ob,(x+.72,104,z+1.7),45)
font=b.data.fonts.load('C:/Windows/Fonts/ariblk.ttf')
def label(s,z,w,color,time,tracking=1):
 data=b.data.curves.new(s,'FONT');data.font=font;data.body=s;data.align_x='CENTER';data.align_y='CENTER';data.space_character=tracking;data.extrude=.018
 ob=obj(s,data);ob.rotation_euler.x=pi/2;data.materials.append(mat(color));b.context.view_layer.update()
 k=w/ob.dimensions.x
 loc(ob,(0,103,z-1),time);loc(ob,(0,103,z),time+.9)
 size(ob,0,time);size(ob,k,time+.88)
 return ob
label('TRASHFORM',5.28,9.8,'f6f9ea',37.3)
label('CLEAN.   RECYCLE.   REBUILD.',4.24,6.9,'59efa4',38.2,1.28)
label('THE FUTURE IS IN YOUR HANDS',3.03,5.5,'d1e4df',40,1.36)
for i in range(3):
 a=i*tau/3
 def pt(x,z):return (x*cos(a)-z*sin(a),103,6.78+x*sin(a)+z*cos(a))
 for start,end in [((-.41,.345),(.29,.345)),((.29,.345),(.125,.50)),((.29,.345),(.14,.179))]:
  rod('4fea9c',pt(*start),pt(*end),.087)
shot(37,(0,85,5),(0,103,5),45);shot(45,(0,86.5,5),(0,103,5),45)
b.ops.file.pack_all()
for obj1 in [cam,cam.data]:
 for fc in obj1.animation_data.action.layers[0].strips[0].channelbags[0].fcurves:
  for k in fc.keyframe_points:k.interpolation='LINEAR'
for t,n in [(0,'A city in motion'),(8,'One bottle'),(12.5,'The mill'),(17,'Accumulation'),(25,'The worker'),(30,'A choice'),(37,'Title in edit')]:sc.timeline_markers.new(n,frame=int(t*24)+1)
sc.frame_set(1)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(D/'Opening.blend'))
for i in [1020,774,851]:
 sc.frame_set(i);sc.render.filepath=str(D/('check%d.jpg'%i));b.ops.render.render(write_still=True)

