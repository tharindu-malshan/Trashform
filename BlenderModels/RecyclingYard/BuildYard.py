import bpy as b, math, random, os
from mathutils import Vector as V
from pathlib import Path
from math import sin,cos,pi,tau
import numpy as np
random.seed(41)
src=Path(__file__).resolve().parent
out=Path('Assets/Models/Level2/RecyclingYard').resolve()
out.mkdir(parents=True,exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene
b.context.preferences.filepaths.save_version=0
palette=dict(Ink='192d37',Steel='516771',Zinc='a0b1b1',Ivory='f6f2db',Amber='ffae23',Clay='ce562d',Teal='14746e',Mint='58cbad',Blue='2364ce',Gold='ecc029',Red='cf4144',Green='229464',Wood='b6895a',Kraft='c29d70',Dark='324651',Glass='5694a4',Pine='29655b',Leaf='51835f',Sage='80a56f',Hill='719497',Slate='455a67')
mats={}
for name,h in palette.items():
 m=b.data.materials.new('Yard_'+name);m.diffuse_color=tuple((c/255)**2.2 for c in bytes.fromhex(h))+(1,);m.roughness=.58;mats[name]=m
font=b.data.fonts.load('C:/Windows/Fonts/ariblk.ttf')
# Coordinates in the yard plan are east, north and height.
def point(x,y,z):return V((-x,-y,z))
groups=[]
def begin(name):
 global vs,fs,ms,group,labels
 vs=[];fs=[];ms=[];labels=[];group=name
def poly(mat,verts,faces):
 start=len(vs);vs.extend(verts)
 for f in faces:
  fs.append(tuple(start+i for i in f));ms.append(mat)
def beam(m,p,q,w,d=None,n=4):
 a=point(*p);u=point(*q)-a;v=u.normalized()
 ax=V((0,0,1)) if abs(v.z)<.99 else V((0,1,0))
 right=ax.cross(v).normalized();up=v.cross(right)
 if n==4: ring=[right*i*w/2+up*j*(d or w)/2 for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 else:ring=[(right*cos(tau*i/n)+up*sin(tau*i/n))*w/2 for i in range(n)]
 poly(m,[a+r for r in ring]+[a+u+r for r in ring],[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)])
def box(m,x,y,z,w,d,h):beam(m,(x,y,z-h/2),(x,y,z+h/2),w,d)
def tube(m,x,y,z,r,h,n=20):beam(m,(x,y,z-h/2),(x,y,z+h/2),r*2,n=n)
def text(s,x,y,z,width,height,m='Ivory',floor=False):
 t=b.data.curves.new(s,'FONT');t.body=s;t.align_x='CENTER';t.align_y='CENTER';t.font=font;t.extrude=.003
 o=b.data.objects.new(s,t);sc.collection.objects.link(o);t.materials.append(mats[m])
 b.context.view_layer.update()
 scale=min(width/max(o.dimensions.x,.01),height/max(o.dimensions.y,.01))
 o.scale=(scale,scale,1);o.rotation_euler=(0 if floor else pi/2,0,pi);o.location=point(x,y,z);labels.append(o)
def finish(bev=.012):
 mesh=b.data.meshes.new(group);mesh.from_pydata(vs,[],fs);mesh.update()
 ob=b.data.objects.new(group,mesh);sc.collection.objects.link(ob)
 keys=list(dict.fromkeys(ms))
 for key in keys: mesh.materials.append(mats[key])
 for p,k in zip(mesh.polygons,ms):p.material_index=keys.index(k)
 b.ops.object.select_all(action='DESELECT')
 ctx=b.context.view_layer.objects
 ctx.active=ob;ob.select_set(True)
 if bev:
  mod=ob.modifiers.new('Edge highlights','BEVEL');mod.width=bev;mod.segments=1;mod.limit_method='ANGLE';mod.angle_limit=.68;mod.use_clamp_overlap=False
  b.ops.object.modifier_apply(modifier=mod.name)
 if labels:
  for o in labels:o.select_set(True)
  b.ops.object.convert(target='MESH');b.ops.object.join()
 groups.append(ob)
 print(group,len(ob.data.polygons))
def bollard(x,y):
 tube('Ink',x,y,.18,.21,.16)
 tube('Amber',x,y,.73,.125,1.06)
 for h in [.78,1.09]:tube('Ink',x,y,h,.129,.125)
 tube('Ivory',x,y,1.28,.12,.04)
def rail(x,y,l):
 for i in range(int(l/2)+1):
  q=y-l/2+l*i/int(l/2)
  box('Ink',x,q,.18,.25,.25,.16);tube('Amber',x,q,.74,.059,1.12,10)
 for z in [.64,1.3]:beam('Amber',(x,y-l/2,z),(x,y+l/2,z),.1,n=10)
 box('Ink',x,y,.29,.09,l,.23)
begin('Sorting_Station')
# Freestanding sorting gantry, well behind the bin triggers
for x in [-30.45,-17.65]:
 box('Steel',x,5.6,2.54,.28,.36,4.88);box('Amber',x,5.6,.75,.34,.42,1.3)
 box('Ink',x,5.6,.2,.6,.65,.22)
 for z in [.6,1.06]:box('Ink',x,5.6,z,.35,.43,.18)
beam('Ink',(-30.65,5.6,4.49),(-17.45,5.6,4.49),.35,.27)
for i,(name,color) in enumerate(zip(['PLASTIC','PAPER','METAL','GLASS'],['Blue','Gold','Red','Green'])):
 x=-29.034+3*i
 box('Ink',x,5.51,3.86,2.88,.24,1.02)
 box(color,x,5.375,3.87,2.78,.05,.91)
 text(name,x,5.33,3.93,2.48,.44,'Ink' if i==1 else 'Ivory')
 box('Ink' if i==1 else 'Ivory',x,5.335,3.57,1.08,.018,.04)
 box('Steel',x,5.43,4.65,.97,.56,.12);box('Ivory',x,5.19,4.59,.8,.15,.08)
 # front badges on bins
 box('Ink',x,3.17,1.5,1.32,.075,.63)
 box(color,x,3.125,1.28,1.2,.021,.08)
 text(name,x,3.118,1.56,1.12,.22)
for x in [-29.8,-18.1]:
 rail(x,-3.6,9.6)
 for y in [-8.9,1.9]:bollard(x,y)
finish()
begin('Floor_Graphics')
def stripe(m,x,y,w,d,z=.108):box(m,x,y,z,w,d,.007)
for x in [-29.45,-18.52]:
 stripe('Amber',x,-3.7,.095,11.8)
 for n in range(12):stripe('Ivory',x+(.21 if x<-25 else -.21),-9+n,.055,.48)
for i,c in enumerate(['Blue','Gold','Red','Green']):
 x=-29.034+3*i
 stripe(c,x,2.62,2.4,.21)
 for d in [-1,1]:
  stripe(c,x+d*1.15,3.82,.1,2.4)
  for y in [1.35,1.92]:beam(c,(x+d*.35,y,.111),(x,y+.24,.111),.115,.007)
for s in [-1,1]:
 stripe('Ink',-23.99+s*2.72,-4.46,.39,5.8)
 stripe('Ink',-23.99,-4.46+s*2.72,5.45,.39)
 for i in range(18):
  v=i*.296-2.57
  beam('Amber',(-23.99+s*2.72-.155,-4.46+v-.09,.117),(-23.99+s*2.72+.155,-4.46+v+.09,.117),.146,.009)
  beam('Amber',(-23.99+v-.09,-4.46+s*2.72-.155,.117),(-23.99+v+.09,-4.46+s*2.72+.155,.117),.146,.009)
for x in [-28.12,-19.86]:
 for i in range(4):
  y=-7.65+i*1.9
  for s in [-1,1]:beam('Ivory',(x+s*.32,y,.112),(x,y+.30,.112),.105,.01)
for x in [-16.65,-10.75,5,28.9]:stripe('Amber',x,0,.12,19)
for x in [-3.1,3.1]:stripe('Ivory',x,0,.12,33,.012)
for y in range(-15,12,3):stripe('Amber',0,y,.14,1.55,.012)
for y in [-14,11.9]:
 for i in range(19):stripe('Ivory',-28+3*i,y,1.55,.12,.012)
for i in range(7):stripe('Ivory',-3+i,-11,.56,1.9,.012)
for x in [-24,-12,0,12,24]:
 for s in [-1,1]:stripe('Amber',x+s*4.7,-24,.11,12)
 text('LOAD  0'+str(int((x+24)/12)+1),x,-19,.119,4,.63,floor=True)
for y in [-8.5,8.5]:
 for x in [-8.1,9.1,20]:stripe('Ivory',x,y,4.9,.13)
text('SORTING    /    01',-23.99,-.62,.122,5.6,.52,floor=True)
finish(0)
begin('Recovery_Hall')
# utility hall behind sorting area
for cx,cy,w,d,h in [(-26,21,17,14,7.8),(26,24,17,17,8.9)]:
 front=cy-d/2
 box('Steel',cx,cy,h/2,w,d,h);box('Teal',cx,cy,1.13,w+.1,d+.1,2.26)
 for i in range(40):
  x=cx-w/2+.25+i*.425
  box('Zinc',x,front-.055,h*.55,.085,.115,h*.89)
 box('Ink',cx,cy,h,w+.7,d+.8,.42);box('Mint',cx,front-.42,h-.21,w+.7,.13,.16)
 for s in [-1,1]:
  x=cx+s*4
  box('Ink',x,front-.15,2.21,6,.22,4.42)
  for j in range(14):box('Zinc' if j>1 else 'Teal',x,front-.3,.16+j*.285,5.5,.115,.266)
  for i in [-1,0,1]:box('Glass',x+i*1.53,front-.37,2.72,1.36,.06,.48)
  for xx in [x-2.9,x+2.9]:bollard(xx,front-.88)
  box('Ink',x,front-.25,h-1.17,6.9,.3,1.08)
  for i in range(7):box('Glass',x-2.88+i*.96,front-.44,h-1.17,.87,.1,.89)
  box('Zinc',x,cy,h+.75,3.3,2.7,1.35)
  for j in range(5):box('Dark',x,cy-1.38,h+.38+j*.17,2.87,.05,.08)
 box('Teal',cx,front-.62,5.12,16.8,.36,1.14)
 text('MATERIAL RECOVERY     /     01' if cx<0 else 'DISPATCH     /     03',cx,front-.84,5.12,14.5,.67)
 for s in [-1,1]:
  for j in range(7):box('Zinc',cx+s*(w/2+.02),cy-d/2+1+j*2,h/2,.18,.19,h)
finish(.018)
begin('Process_Plant')
for x,y in [(-33,10.5),(-28.8,10.5),(10,6),(15,6),(20,6),(25,6)]:
 for s in [-1,1]:
  for t in [-1,1]:box('Ink',x+s*.94,y+t*.94,1,.24,.24,2)
 tube('Teal',x,y,1.81,1.53,1.3,32);tube('Ivory',x,y,4.81,1.51,4.8,32)
 for z in [2.48,4.4,6.6,7.2]:tube('Steel',x,y,z,1.57,.11,32)
 tube('Teal',x,y,5.7,1.535,.92,32);tube('Ink',x,y,7.33,1.1,.21)
 tube('Zinc',x,y,7.58,.49,.42)
 for s in [-1,1]:tube('Amber',x+.96+s*.22,y-1.33,4.16,.04,7.42,8)
 for j in range(20):beam('Amber',(x+.73,y-1.33,.7+j*.35),(x+1.18,y-1.33,.7+j*.35),.046,n=8)
 beam('Steel',(x,y,7.6),(x,y,8.5),.29,n=14);beam('Steel',(x,y,8.5),(x,y+2.2,8.5),.29,n=14)
 beam('Steel',(x,y+2.2,8.5),(x,y+2.2,.2),.29,n=14)
for x in [10,19,26]:
 box('Dark',x,-3,1.65,4,6,3.15)
 box('Teal',x,-3,2.9,4.18,6.16,.72)
 for j in range(10):box('Zinc',x,-6.04,.65+.16*j,3.5,.09,.08)
 for s in [-1,1]:bollard(x+s*2.3,-6.3)
 rail(x-2.42,-3,5)
for y in [-6,6]:bollard(-16.6,y)
finish()
begin('Bale_Storage')
def pallet(x,y,z):
 for i in [-1,0,1]:box('Wood',x+i*.71,y,z+.12,.17,1.52,.19)
 for j in range(6):box('Kraft',x,y-.65+j*.26,z+.25,1.92,.21,.085)
 for j in range(8):
  box(random.choice(['Ivory','Kraft','Wood','Zinc']),x+random.uniform(-.05,.05),y,z+.37+j*.111,1.73+random.random()*.1,1.4,.105)
 for i in [-1,1]:box('Teal',x+i*.54,y,z+.77,.095,1.43,.96)
 box('Ivory',x,y-.715,z+.86,.53,.02,.29)
for x,y in [(-33,-5),(-33,.5),(-33,5.7),(-7,-4),(-7,3),(33,0),(33,7),(33,-7)]:
 for s in [-1,1]:
  for t in [-1,1]:box('Dark',x+s*1.13,y+t*2.39,2.42,.15,.15,4.84)
  for j in range(3):box('Clay',x+s*1.13,y,.26+j*1.58,.16,4.83,.21)
  for j in range(3):box('Zinc',x,y,.26+j*1.58,2.4,4.69,.13)
 for j in range(3):
  for t in [-1,1]:
   if random.random()>.16:pallet(x,y+t*1.14,.33+j*1.58)
for x in [-26,-14,-2,10,22]:
 for y in [-22,-25]:
  for i in range(3):pallet(x+i*2.21,y,.11)
finish(.008)
begin('Freight')
for i,x in enumerate(range(-30,32,10)):
 for j in range(1+i%2):
  y=-30;z=1.44+2.71*j
  m=['Teal','Clay','Blue','Teal','Steel'][(i+j)%5]
  box(m,x,y,z,8,3,2.61)
  for s in [-1,1]:
   for n in range(22):box(m,x-3.78+n*.36,y+s*1.53,z,.14,.1,2.5)
   for t in [-1,1]:
    box('Dark',x+s*3.94,y+t*1.52,z,.17,.18,2.68)
    box('Dark',x,y+s*1.52,z+t*1.24,8.04,.2,.14)
 box('Ivory',x+2.9,y+1.61,1.91,1.05,.04,.7)
# parked electric forklift
for x,y in [(-9,8.3),(2,-23)]:
 box('Ink',x,y,.56,1.74,2.73,.61);box('Amber',x,y+.45,1.04,1.88,1.97,.68)
 box('Dark',x,y+.35,1.55,.91,.65,.38);box('Ink',x,y+.68,1.91,.91,.19,.83)
 for s in [-1,1]:
  for t in [-1,1]:
   beam('Ink',(x+s*.73,y+t*.91,.52),(x+s*1.04,y+t*.91,.52),.84,n=16)
   beam('Zinc',(x+s*1.04,y+t*.91,.52),(x+s*1.08,y+t*.91,.52),.48,n=16)
   box('Dark',x+s*.8,y+t*.78,1.95,.11,.11,1.81)
  box('Ink',x+s*.55,y-1.43,1.65,.19,.22,3.17);box('Steel',x+s*.55,y-2.25,.24,.15,1.81,.1)
 box('Amber',x,y,2.92,1.91,2.02,.16);tube('Clay',x,y,3.1,.14,.22)
 for z in [.62,2.98]:box('Steel',x,y-1.42,z,1.31,.21,.19)
finish()
begin('Perimeter')
for axis in range(2):
 for side in [-1,1]:
  def pos(t,h):return (t,side*39,h) if axis==0 else (side*39,t,h)
  for k in range(-39,40,3):
   beam('Steel',pos(k,0),pos(k,2.94),.149)
   if k<39:
    for i in range(1,9):beam('Dark',pos(k+i/3,.4),pos(k+i/3,2.59),.053)
  for z in [.52,2.56]:beam('Steel',pos(-39,z),pos(39,z),.1)
  beam('Zinc',pos(-39,.21),pos(39,.21),.36,.42)
  for i in range(31):
   t=-42+i*2.8;gap=random.uniform(3,10)
   x,y=(t,side*(39+gap)) if axis==0 else (side*(39+gap),t)
   ht=random.uniform(5,11)
   tube('Wood',x,y,1.6,.24,3.2,7)
   for j in range(3):
    r=ht*(.28-j*.049);base=ht*(.24+.18*j)
    poly(['Pine','Leaf','Sage'][j],[point(x+r*cos(a*tau/9),y+r*sin(a*tau/9),base) for a in range(9)]+[point(x,y,base+ht*.43)],[(a,(a+1)%9,9) for a in range(9)]+[tuple(reversed(range(9)))])
  for i in range(13):
   t=-66+i*11;rx=random.uniform(14,24);ht=random.uniform(8,24)
   x,y=(t,side*65) if axis==0 else (side*65,t)
   poly('Hill',[point(x+rx*cos(a*tau/8),y+rx*sin(a*tau/8),-2) for a in range(8)]+[point(x,y,ht)],[(a,(a+1)%8,8) for a in range(8)])
finish(0)
begin('Yard_Lighting')
for x,y in [(-31,-9),(-31,6),(-17,6),(-17,-9),(-3,-16),(3,-16),(-3,12),(3,12),(30,-10),(30,10),(-34,-29),(34,-29)]:
 tube('Ink',x,y,.5,.256,1);tube('Steel',x,y,3.48,.093,6.9,12)
 tube('Amber',x,y,.84,.26,.18)
 for s in [-1,1]:
  beam('Steel',(x,y,6.37),(x+s*.87,y,6.96),.096)
  box('Ink',x+s*.94,y,7.01,1.22,.48,.16)
  box('Ivory',x+s*.94,y,6.91,1.09,.39,.074)
finish()
# Tileable weathered concrete, with fine aggregate and expansion joints.
rng=np.random.default_rng(8)
N=1024
def noise(f):
 a=rng.normal(size=(f,f));u=np.arange(N)*f/N;j=u.astype(int);t=u-j;t=t*t*(3-2*t)
 for _ in range(2):a=(a[:,j]*(1-t)+a[:,(j+1)%f]*t).T
 return a
v=.79+noise(4)*.034+noise(16)*.023+noise(64)*.02+noise(256)*.032+noise(N)*.044
v[0:2,:]*=.52;v[:,0:2]*=.52;v[2:4,:]*=1.12;v[:,2:4]*=1.12
im=b.data.images.new('Yard concrete',N,N,alpha=False);im.colorspace_settings.name='Non-Color'
im.pixels.foreach_set(np.dstack([v,v,v,np.ones_like(v)]).astype('f').ravel())
im.filepath_raw=str(out/'Concrete.png');im.file_format='PNG';im.save()
for ob in groups:
 b.ops.object.select_all(action='DESELECT');ob.select_set(True);b.context.view_layer.objects.active=ob
 b.ops.export_scene.fbx(filepath=str(out/(ob.name+'.fbx')),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,add_leaf_bones=False)
b.ops.object.select_all(action='DESELECT')
for area in b.context.screen.areas:
 if area.type=='VIEW_3D':
  sp=area.spaces.active;sp.region_3d.view_distance=69;sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
b.ops.wm.save_as_mainfile(filepath=str(src/'RecyclingYard.blend'))

