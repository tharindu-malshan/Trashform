import bpy as b
s=b.context.scene
b.context.preferences.filepaths.save_version=0
s.world.use_nodes=True
s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.46,.58,.69,1)
for m in b.data.materials:
 if not m.name.startswith(('Reference','Yard_')):continue
 c=tuple(m.diffuse_color)
 m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=c
 bs.inputs['Roughness'].default_value=.64
s.camera.data.ortho_scale=111
s.cycles.samples=6
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
b.ops.wm.save_as_mainfile(filepath=b.data.filepath)
b.ops.render.render(write_still=True)
