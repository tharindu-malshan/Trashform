from pathlib import Path
import shutil
backup=Path('Backups/OriginalWorker')
backup.mkdir(exist_ok=True)
for suffix in ['.fbx','.fbx.meta']:
 name='TRASHFORM_Player'+suffix
 if not (backup/name).exists():shutil.copy2(Path('Assets/Characters/Player')/name,backup/name)
src=Path('BlenderModels/Recovery.py').read_text()
src=src.replace("p+'/TRASHFORM_Player.fbx'","str((backup/'TRASHFORM_Player.fbx').resolve())")
src=src.replace("base=os.path.abspath('BlenderModels/Recovery')","""base=os.path.abspath('BlenderModels/FieldWorker')
bone='Spine'
for i in [-1,1]:
 for j in range(26):
  box('Stitch',6,i*.016,-.197,1.18+j*.025,.002,.003,.014)
  box('Zip tooth',0,i*.004,-.198,1.18+j*.025+i*.005,.01,.004,.007)
 box('Vest pocket',3,i*.128,-.173,1.359,.155,.038,.093)
 box('Flap',3,i*.128,-.196,1.39,.16,.016,.037)
 box('Fastener',2,i*.128,-.208,1.385,.024,.008,.017)
 bone='Head'
 for j in range(4):box('Intake',2,i*.088,-.21,2.035+j*.012,.044,.006,.005)
 bone='Spine'
""")
src=src.replace(' v=[];f=[];N=32',''' v=[];f=[];N=40
 if n in ('Cargo','Trouser','Sleeve','Undersleeve','Utility vest'):
  ext=[]
  for a1,a2 in zip(rows,rows[1:]):
   count=max(1,int((a2[0]-a1[0])*95))
   for step in range(count):
    ext.append(tuple(u+(w-u)*step/count for u,w in zip((*a1,0,0)[:5],(*a2,0,0)[:5])))
  rows=ext+[rows[-1]]''').replace('v.append((x+dx+w*t(cos(a)),y+h*t(sin(a)),z))','''wr=0
   if n in ('Cargo','Trouser','Sleeve','Undersleeve','Utility vest'):
    wr=(.004 if n=='Utility vest' else .009)*sin(87*z+3*sin(a+z*9)+x*8)*(.55+.45*cos(23*z-3*a))
   v.append((x+dx+(w+wr)*t(cos(a)),y+(h+wr)*t(sin(a)),z))''')
src=src.replace('b.ops.export_scene.fbx',Path('BlenderModels/WorkerTextures.py').read_text()+'\nb.ops.export_scene.fbx').replace("p+'/Recovery.fbx'","base+'.fbx'")
src=src.replace("r.hide_set(True)", """meta=(backup/'TRASHFORM_Player.fbx.meta').read_text()
meta=meta[:meta.index('  externalObjects:')]+'  externalObjects:\\n'+links+meta[meta.index('  materials:'):]
Path(base+'.meta').write_text(meta)
r.hide_set(True)""")
src=src.replace('sc.render.resolution_x=640;sc.render.resolution_y=900',"""sc.render.engine='CYCLES';sc.cycles.samples=5;sc.cycles.use_denoising=True
sc.world=b.data.worlds.new('Slate');sc.world.color=(.19,.225,.27)
for pos,power,size in [((-3,-4,5),490,3),((3,-2,3),240,2),((1,2,4),520,2)]:
 b.ops.object.light_add(type='AREA',location=pos)
 light=b.context.object;light.data.energy=power;light.data.shape='DISK';light.data.size=size
 light.rotation_euler=(Vector((0,0,1.35))-light.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=760;sc.render.resolution_y=1080""")
exec(src[:src.index('import bpy as b,os',100)])

