import bpy as b, math as m
from pathlib import Path
here=Path(__file__).resolve().parent
out=here.parents[2]/'Assets/Models/Level2/Resources/MachineRepair'
out.mkdir(parents=True,exist_ok=True)
def start():
 b.ops.wm.read_factory_settings(use_empty=True)
def part(name,x,z,w,h,d,y=0,shape=0,angle=0):
 if shape:
  b.ops.mesh.primitive_cylinder_add(vertices=shape,radius=w/2,depth=d,rotation=(m.pi/2,0,0))
 else:b.ops.mesh.primitive_cube_add(size=1)
 o=b.context.object;o.name=name;o.location=(x,y,z)
 if not shape:o.scale=(w,d,h)
 b.ops.object.transform_apply(location=False,rotation=True,scale=True)
 o.rotation_euler.y=angle
 md=o.modifiers.new('Edge radius','BEVEL');md.width=min(.018,d*.15,w*.12,h*.12);md.segments=3
 material=b.data.materials.get(name) or b.data.materials.new(name)
 material.diffuse_color=dict(Iron=(.06,.1,.14,1),Steel=(.45,.57,.66,1),Gold=(1,.45,.025,1),Red=(.74,.04,.02,1),Mint=(.04,.7,.56,1),Rust=(.38,.11,.03,1))[name]
 o.data.materials.append(material)
def save(name):
 b.ops.wm.save_as_mainfile(filepath=str(here/(name+'.blend')))
 b.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,use_mesh_modifiers=True)
start()
part('Red',0,.27,1,.5,.49)
part('Iron',0,.37,1.04,.06,.52)
part('Iron',0,.04,1.02,.08,.51)
for x in [-.33,.33]:
 part('Steel',x,.37,.09,.16,.05,-.28)
 part('Iron',x,.6,.06,.17,.08)
part('Iron',0,.69,.72,.08,.09)
part('Gold',0,.2,.33,.1,.02,-.25)
save('Toolbox')
for broken in [True,False]:
 start()
 metal='Rust' if broken else 'Steel'
 part(metal,0,0,.86,.86,.12,0,48)
 for i in range(16):
  a=i*m.pi/8
  if broken and i in [1,2,3,11]:continue
  part(metal,.45*m.sin(a),.45*m.cos(a),.105,.14,.1,0,0,a)
 for i in range(6):
  a=i*m.pi/3
  part('Iron',.295*m.sin(a),.295*m.cos(a),.13,.13,.016,-.061,24)
 part('Gold',0,0,.36,.36,.17,0,40)
 part('Iron',0,0,.18,.18,.19,0,6)
 save('BrokenGear' if broken else 'ReplacementGear')
start()
part('Steel',0,0,.92,.14,.08)
part('Iron',0,0,.57,.05,.01,-.043)
part('Steel',-.41,0,.28,.28,.1,0,24)
part('Iron',-.41,0,.16,.16,.115,0,6)
for a in [-1,1]:part('Steel',.46,a*.12,.26,.085,.09,0,0,a*-.2)
save('Spanner')
start()
part('Red',0,0,.48,.55,.28)
part('Iron',0,.3,.53,.08,.3)
part('Gold',-.21,.45,.065,.5,.07,0,0,-.88)
part('Steel',.16,.39,.09,.17,.08)
part('Iron',.16,.48,.25,.05,.09)
part('Gold',0,0,.2,.2,.025,-.15,16)
save('OilCan')
start()
part('Iron',0,0,1,.65,.09)
part('Steel',0,0,.95,.6,.03,-.055)
part('Iron',0,0,.73,.46,.035,-.08)
for i in range(6):part('Steel',0,.14-i*.055,.44,.021,.025,-.105)
for x in [-.435,.435]:part('Gold',x,0,.036,.33,.04,-.08)
save('RepairPanel')
start()
part('Iron',0,0,1,1,.15,0,32)
part('Steel',0,0,.86,.86,.36,0,6)
part('Iron',0,0,.47,.47,.37,0,6)
save('Bolt')
