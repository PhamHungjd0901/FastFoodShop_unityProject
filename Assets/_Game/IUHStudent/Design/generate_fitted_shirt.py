"""Generate one fitted, connected T-shirt surface in the normalized T-pose."""
import json
from pathlib import Path
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
out=Path(__file__).resolve().parent
arm=json.loads((out/'ArmRestTPose.json').read_text())
bones=np.array([[p[k] for k in 'xyz'] for p in arm['bones']])
sections=np.array([[1.01,.135,.135,-.135],[1.07,.125,.130,-.121],[1.14,.106,.127,-.088],[1.20,.102,.135,-.063],[1.27,.120,.159,-.109],[1.33,.132,.170,-.111],[1.37,.135,.166,-.107],[1.42,.140,.103,-.109],[1.47,.134,.057,-.105]])
def sdf(p,arm_mix=False):
 x,y,z=p.T
 rx=np.interp(y,sections[:,0],sections[:,1]);front=np.interp(y,sections[:,0],sections[:,2]);back=np.interp(y,sections[:,0],sections[:,3]);cz=(front+back)/2;rz=(front-back)/2
 body=(np.sqrt((x/rx)**2+((z-cz)/rz)**2)-1)*np.minimum(rx,rz)
 body=np.maximum(body,np.maximum(1.01-y,y-1.472))
 sleeve=np.maximum(np.sqrt((y-1.439)**2+(z+.043)**2)-.063,np.maximum(.108-abs(x),abs(x)-.292))
 k=.022;h=np.clip(.5+.5*(sleeve-body)/k,0,1)
 if arm_mix:return 1-h
 return sleeve*(1-h)+body*h-k*h*(1-h)
step=.007
axes=[np.arange(-.31,.311,step),np.arange(.995,1.515,step),np.arange(-.16,.195,step)]
grid=np.stack(np.meshgrid(*axes,indexing='ij'),axis=-1);field=sdf(grid.reshape(-1,3)).reshape(grid.shape[:3])
offsets=np.array([[0,0,0],[1,0,0],[0,1,0],[1,1,0],[0,0,1],[1,0,1],[0,1,1],[1,1,1]])
values=np.stack([field[a:a+field.shape[0]-1,b:b+field.shape[1]-1,c:c+field.shape[2]-1] for a,b,c in offsets],axis=-1)
active=(values.min(-1)<0)&(values.max(-1)>=0);indices=np.argwhere(active);vals=values[active]
points=np.array([axes[0][indices[:,0]],axes[1][indices[:,1]],axes[2][indices[:,2]]]).T[:,None,:]+offsets[None,:,:]*step
triangles=[]
for tet in [[0,1,3,7],[0,3,2,7],[0,2,6,7],[0,6,4,7],[0,4,5,7],[0,5,1,7]]:
 tp=points[:,tet];tv=vals[:,tet];case=np.sum((tv<0)*(1<<np.arange(4)),axis=1)
 for code in range(1,15):
  mask=case==code
  if not mask.any():continue
  pp=tp[mask];vv=tv[mask];ins=[i for i in range(4) if code&(1<<i)];outs=[i for i in range(4) if not code&(1<<i)]
  if len(ins)==1:edges=[(ins[0],j) for j in outs]
  elif len(outs)==1:edges=[(outs[0],j) for j in ins]
  else:
   a,b=ins;c,d=outs;edges=[(a,c),(a,d),(b,d),(b,c)]
  q=np.stack([pp[:,a]+(pp[:,b]-pp[:,a])*(-vv[:,a]/(vv[:,b]-vv[:,a]))[:,None] for a,b in edges],axis=1)
  triangles.append(q[:,:3])
  if len(edges)==4:triangles.append(q[:,[0,2,3]])
tris=np.concatenate(triangles);center=tris.mean(1);x,y,z=center.T
neck=np.where(z>-.035,1.374+.098*np.minimum(abs(x)/.066,1),1.459)
tris=tris[(y>1.021)&(abs(x)<.278)&~((abs(x)<.066)&(y>neck))]
normal=np.cross(tris[:,1]-tris[:,0],tris[:,2]-tris[:,0]);area=np.linalg.norm(normal,axis=1)
tris=tris[area>1e-10];normal=normal[area>1e-10];normal/=np.linalg.norm(normal,axis=1)[:,None]
center=tris.mean(1);flip=sdf(center+normal*.0001)<sdf(center-normal*.0001);tris[flip]=tris[flip][:,[0,2,1]]
vertices,inverse=np.unique(np.round(tris.reshape(-1,3),6),axis=0,return_inverse=True);faces=inverse.reshape(-1,3)
# Put the open neckline, hem and cuffs on their exact cut curves rather than voxel steps.
all_edges=np.sort(np.concatenate([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]]),axis=1)
edges,counts=np.unique(all_edges,axis=0,return_counts=True)
for i in np.unique(edges[counts==1]):
 x,y,z=vertices[i]
 if y<1.035:vertices[i,1]=1.025
 elif abs(x)>.265:vertices[i,0]=np.sign(x)*.278
 elif abs(x)<.08 and y>1.355:vertices[i,1]=1.374+.098*min(abs(x)/.066,1) if z>-.035 else 1.459
center=vertices[faces].mean(1);x,y,z=center.T
red=(abs(x)>.112)&(y>1.428)
stripe=1.421-.20*np.maximum(abs(x)-.065,0)
red|=(abs(x)>.073)&(abs(x)<.153)&(z>.01)&((abs(y-(stripe-.022))<.006)|(abs(y-(stripe-.043))<.006))
red|=(abs(x)<.075)&(z>.01)&(abs(y-(1.374+.098*np.minimum(abs(x)/.066,1)))<.013)
red|=(abs(x)<.075)&(z<-.035)&(y>1.448)
weights=[];bone_ids=[];arm_blends=sdf(vertices,arm_mix=True)
for vertex_index,p in enumerate(vertices):
 ax=abs(p[0]);spine=[0,9,10,11,12];ys=bones[spine,1];j=np.clip(np.searchsorted(ys,p[1])-1,0,len(ys)-2)
 t=np.clip((p[1]-ys[j])/(ys[j+1]-ys[j]),0,1);parts={spine[j]:1-t,spine[j+1]:t}
 blend=arm_blends[vertex_index]
 if blend>0:
  chain=list(range(14,21)) if p[0]<0 else list(range(53,60));pos=abs(bones[chain,0]);j=np.clip(np.searchsorted(pos,ax)-1,0,len(pos)-2);t=np.clip((ax-pos[j])/(pos[j+1]-pos[j]),0,1)
  parts={b:w*(1-blend) for b,w in parts.items()};parts[chain[j]]=parts.get(chain[j],0)+blend*(1-t);parts[chain[j+1]]=parts.get(chain[j+1],0)+blend*t
 pairs=sorted(parts.items(),key=lambda p:-p[1])[:4];pairs += [(0,0)]*(4-len(pairs));total=sum(w for _,w in pairs)
 bone_ids.append([b for b,_ in pairs]);weights.append([w/total for _,w in pairs])
skin=np.array(arm['skin']).reshape(-1,3);used=np.unique(skin);mapping=np.full(len(arm['vertices']),-1,dtype=int);mapping[used]=np.arange(len(used))+len(vertices);skin=mapping[skin]
vertices=np.vstack([vertices,np.array([[arm['vertices'][i][k] for k in 'xyz'] for i in used])])
bone_ids += [[arm['indices'][i][k] for k in 'xyzw'] for i in used];weights += [[arm['weights'][i][k] for k in 'xyzw'] for i in used]
def vec(rows,keys):return [dict(zip(keys,map(float,r))) for r in rows]
data={'tPose':True,'vertices':vec(vertices,'xyz'),'uv':vec(np.zeros((len(vertices),2)),'xy'),'boneIndices':vec(bone_ids,'xyzw'),'boneWeights':vec(weights,'xyzw'),'gray':faces[~red].ravel().tolist(),'red':faces[red].ravel().tolist(),'skin':skin.ravel().tolist()}
(out/'ShirtGeometry.json').write_text(json.dumps(data,separators=(',',':')))
edges=np.concatenate([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]]);n=faces.max()+1
components=connected_components(coo_matrix((np.ones(len(edges)),(edges[:,0],edges[:,1])),shape=(n,n)),directed=False,return_labels=False)
assert components==1,components
print(f'Garment components={components}, {n} vertices, {len(faces)} triangles; total {len(vertices)} vertices')
