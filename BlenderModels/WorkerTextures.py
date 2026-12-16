import numpy as np, re, uuid, pathlib, shutil
P=pathlib.Path(p)
T=P/'WorkerSurfaces'
T.mkdir(exist_ok=True)
def guid(n):return uuid.uuid5(uuid.NAMESPACE_URL,'trashform/worker/'+n).hex
def write(path,data):
 if not path.exists() or path.read_text()!=data:path.write_text(data)
N=1024
rng=np.random.default_rng(52)
y,x=np.mgrid[:N,:N]/N
def noise(f):
 a=rng.normal(size=(f,f))
 u=np.arange(N)*f/N
 j=u.astype(int);t=u-j;t=t*t*(3-2*t)
 for _ in range(2):a=(a[:,j]*(1-t)+a[:,(j+1)%f]*t).T
 return a
cloud=noise(4)*.55+noise(16)*.3+noise(64)*.22+noise(256)*.14
grain=noise(N)
dust=np.clip((cloud+grain*.17-.48)*.33,0,.48)
weave=np.sin(tau*x*160)*np.cos(tau*y*192)+.4*np.sin(tau*(x+y)*80)
fold=np.sin(tau*(y*8+x*2+.28*np.sin(tau*(x*3+y))))*noise(6)
def texture(n,arr,normal):
 path=T/(n+'.png')
 im=b.data.images.new(n,N,N,alpha=False)
 im.colorspace_settings.name='Non-Color'
 im.pixels.foreach_set(np.dstack([arr,np.ones_like(x)]).astype('f').ravel())
 im.filepath_raw=str(path);im.file_format='PNG';im.save()
 if not normal:im.colorspace_settings.name='sRGB'
 im.pack()
 meta=pathlib.Path(str(path)+'.meta')
 if not meta.exists():write(meta,'fileFormatVersion: 2\nguid: '+guid(n)+'\nTextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 1\n    sRGBTexture: '+str(int(not normal))+'\n  textureType: '+str(1 if normal else 0)+'\n  maxTextureSize: 1024\n')
 return im
template=(P/'Materials/Black Shoes.mat').read_text()
links=''
for i,m in enumerate(M):
 n='Worker_'+m.name
 m.name=n
 cloth=i in (0,1,3)
 rough=[.79,.76,.67,.68,.31,.54,.36,.14,.42,.61][i]
 col=np.array(m.diffuse_color[:3])**(1/2.2)
 if i==0:col*=1.27
 if i==7:col=np.array([.055,.19,.235])
 h=(weave*.24+fold*1.4+grain*.05 if cloth else noise(256)*.27+grain*.1 if i==5 else grain*.024)
 value=1+cloud*.085+h*(.24 if i==5 else .115)+grain*.032
 if i==7:value=1+.34*np.cos(tau*y*2)+cloud*.03
 dirt=dust*(.85 if cloth or i==5 else .18)
 rgb=col*value[:,:,None]*(1-dirt[:,:,None])+np.array([.39,.302,.206])*dirt[:,:,None]
 dy,dx=np.gradient(h)
 vec=np.dstack((-dx,-dy,np.ones_like(x)))
 norm=.5+.5*vec/np.linalg.norm(vec,axis=2,keepdims=True)
 m.use_nodes=True
 nodes=m.node_tree.nodes;link=m.node_tree.links.new;bs=nodes.get('Principled BSDF')
 bs.inputs['Roughness'].default_value=rough
 for normal in [False,True]:
  node=nodes.new('ShaderNodeTexImage');node.location=(-640,-330 if normal else 50)
  node.image=texture(n+('_N' if normal else '_C'),norm if normal else np.clip(rgb,0,1),normal)
  if normal:
   bump=nodes.new('ShaderNodeNormalMap');bump.location=(-300,-270);link(node.outputs[0],bump.inputs['Color']);link(bump.outputs[0],bs.inputs['Normal'])
  else:link(node.outputs[0],bs.inputs['Base Color'])
 mat=template.replace('Black Shoes',n).replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _NORMALMAP')
 mat=re.sub(r'(_(?:Base)?Color: )\{.*',r'\g<1>{r: 1, g: 1, b: 1, a: 1}',mat)
 mat=mat.replace('_Smoothness: 0.5','_Smoothness: %.3f'%(1-rough))
 for slot in ['_BaseMap','_MainTex','_BumpMap']:
  mat=mat.replace(slot+':\n        m_Texture: {fileID: 0}',slot+':\n        m_Texture: {fileID: 2800000, guid: '+guid(n+('_N' if slot=='_BumpMap' else '_C'))+', type: 3}')
 write(T/(n+'.mat'),'--- !u!'.join(mat.split('--- !u!')[:2]))
 write(T/(n+'.mat.meta'),'fileFormatVersion: 2\nguid: '+guid(n)+'\nNativeFormatImporter:\n  mainObjectFileID: 2100000\n')
 links+='  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+n+'\n    second: {fileID: 2100000, guid: '+guid(n)+', type: 2}\n'
obj=b.context.object
d=obj.data
uv=d.uv_layers.new(name='Surface')
for face in d.polygons:
 a=max(range(3),key=lambda j:abs(face.normal[j]))
 for l in face.loop_indices:
  v=d.vertices[d.loops[l].vertex_index].co
  uv.data[l].uv=(v[1 if a==0 else 0]*1.85,v[1 if a==2 else 2]*1.85)

