"""Eldra • editable 3D construction drawing. Centimetres, +Y up, +Z front.
Each profile, colour stop and section is specified here. No external models or textures.
"""
import numpy as np, json, struct, math
from math import cos,sin,pi,sqrt,exp,atan2
from collections import defaultdict
v=lambda *q: np.array(q,dtype=float)
def unit(a):
 return a/max(1e-10,np.linalg.norm(a))
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from pigments import chart, swatch
palette=chart('Eldra')
def rgb(h):
 if isinstance(h,str):
  return (np.frombuffer(bytes.fromhex(swatch(palette,part,h)),dtype=np.uint8)/255.)**2.2
 return np.asarray(h)
def mix(a,b,k):return (1-k)*rgb(a)+k*rgb(b)
def grad(L,t):
 if type(L)==str or isinstance(L,np.ndarray):return rgb(L)
 t=max(0,min(1,t))*(len(L)-1);i=int(t)
 return mix(L[i],L[min(len(L)-1,i+1)],t-i)
groups=defaultdict(lambda:[[],[],[]])
part='Embroidered doublet'
def mesh(V,F,C,flip=False):
 a,b,d=groups[part]; n=len(a)
 a.extend(V); b.extend(C)
 d.extend([tuple(n+i for i in (f[::-1] if flip else f)) for f in F])
def grid(rows,cols,fn,closed=False,flip=False):
 V=[];C=[];F=[]
 for i in range(rows):
  for j in range(cols):
   p,c=fn(i,j)
   V.append(p); C.append(rgb(c))
   if i and (j or closed):
    a=(i-1)*cols+(j-1)%cols;b=(i-1)*cols+j
    F.extend([(a,b,b+cols),(a,b+cols,a+cols)])
 mesh(V,F,C,flip)
def samples(a,n=3):
 if n==1:return np.array(a,dtype=float)
 P=np.array(a,dtype=float); L=[]
 for i in range(len(P)-1):
  p,q=P[i:i+2];d=(q-P[max(0,i-1)])*.5;e=(P[min(i+2,len(P)-1)]-p)*.5
  for j in range(n):
   t=j/n
   L.append(p+(q-p)*(3-2*t)*t*t+d*t*(1-t)**2-e*t*t*(1-t))
 return np.array(L+[P[-1]])
# Closed horizontal cross sections (y, rx, rz, x, z). Bottom to top.
def lathe(A,L,n=16,steps=1,adjust=None,shade=.14,cap=True):
 A=samples([list(r)+[0]*(5-len(r)) for r in A],steps)
 def point(i,j):
  y,w,d,x,z=A[i]; a=2*pi*j/n; t=i/(len(A)-1)
  p=v(x+w*sin(a),y,z+d*cos(a))
  c=grad(L,t)*(1-shade*(1-cos(a))*.5)
  return adjust(p,c,a,t) if adjust else (p,c)
 grid(len(A),n,point,True)
 if cap:
  for k in [0,len(A)-1]:
   P,C=zip(*[point(k,j) for j in range(n)])
   mesh(list(P)+[np.mean(P,0)],[(j,(j+1)%n,n) for j in range(n)],list(C)+[np.mean(C,0)],k==0)
def oval(x,y,z,w,h,d,L,n=12,k=8):
 lathe([(y+h*sin(a),max(.001,w*cos(a)),max(.001,d*cos(a)),x,z) for a in np.linspace(-1.566,1.566,k+1)],L,n,cap=False)
def stroke(P,L,n=8,s=3,front=(0,0,1),facet=0,cap=True):
 # Sweep an elliptical section in the moving frame of a curved spine.
 A=samples([list(p)+([p[3]] if len(p)==4 else []) for p in P],s)
 H=[]
 for i,(x,y,z,w,d) in enumerate(A):
  T=unit(A[min(i+1,len(A)-1),:3]-A[max(0,i-1),:3])
  X=unit(np.cross(T,front))
  if np.linalg.norm(X)<.1:X=v(1,0,0)
  Z=unit(np.cross(X,T))
  H.append((X*max(.002,w),Z*max(.002,d)))
 def at(i,j):
  a=2*pi*j/n; X,Z=H[i]
  return A[i,:3]+sin(a)*X+cos(a)*Z,grad(L,i/(len(A)-1))*(1+facet*(.7*cos(a)-.4*cos(2*a)+.3*sin(a)))
 grid(len(A),n,at,True)
 if cap:
  for k in [0,len(A)-1]:
   P,C=zip(*[at(k,j) for j in range(n)])
   mesh(list(P)+[A[k,:3]],[(j,(j+1)%n,n) for j in range(n)],list(C)+[np.mean(C,0)],k==0)
def line(P,c,r=.2,n=5,s=2):
 stroke([(*p,r) for p in P],c,n,s,cap=False)
def diamond(x,y,z,w,h,d,c):
 lathe([(y-h,.01,.01,x,z),(y,w,d,x,z),(y+h,.01,.01,x,z)],c,6)
def plate(P,L,bend=.3):
 # front-facing chased metal scales, radiating from a repoussé centre
 Q=np.array(P); K=len(P); center=np.mean(Q,axis=0)+v(0,0,bend)
 mesh(list(Q)+[center],[(i,(i+1)%K,K) for i in range(K)],[grad(L,i/K) for i in range(K)]+[grad(L,.35)*1.3],np.cross(Q[1]-Q[0],center-Q[0])[2]<0)
def export(file):
 B=bytearray(); G=dict(asset=dict(version='2.0',generator='RogueHalla / Eldra • hand-authored sections'),buffers=[],bufferViews=[],accessors=[],materials=[],nodes=[],meshes=[],scenes=[{'nodes':[]}],scene=0)
 def buf(a,typ,kind=5126):
  i=len(G['accessors']); a=np.ascontiguousarray(a,dtype={5126:'<f4',5125:'<u4',5123:'<u2'}[kind])
  G['bufferViews'].append(dict(buffer=0,byteOffset=len(B),byteLength=a.nbytes))
  o=dict(bufferView=i,componentType=kind,count=len(a),type=typ)
  if typ=='VEC3':o.update(min=a.min(0).tolist(),max=a.max(0).tolist())
  G['accessors'].append(o); B.extend(a.tobytes()); B.extend(bytes(-len(B)%4));return i
 for name,(P,C,F) in groups.items():
  P=np.array(P)*.01;F=np.array(F);C=np.clip(np.array(C),0,1)
  A,D,E=P[F[:,0]],P[F[:,1]],P[F[:,2]]
  N=np.cross(D-A,E-A); M=np.linalg.norm(N,axis=1); ok=M>1e-13;F=F[ok];N=N[ok]/M[ok,None]
  normals=np.zeros_like(P)
  for k in range(3):np.add.at(normals,F[:,k],N)
  l=np.linalg.norm(normals,axis=1); normals[l<=1e-8]=v(0,1,0);normals[l>1e-8]/=l[l>1e-8,None]
  assert np.all(np.isfinite(P)) and np.all(np.isfinite(C))
  attrs=dict(POSITION=buf(P,'VEC3'),NORMAL=buf(normals,'VEC3'),COLOR_0=buf(C,'VEC3'))
  idx=len(G['meshes']);G['scenes'][0]['nodes'].append(idx);G['nodes'].append(dict(name=name,mesh=idx))
  G['materials'].append(dict(name=name,doubleSided=True,pbrMetallicRoughness=dict(metallicFactor=0,roughnessFactor=.75)))
  G['meshes'].append(dict(name=name,primitives=[dict(attributes=attrs,indices=buf(F.flatten(),'SCALAR',5123 if len(P)<65536 else 5125),material=idx)]))
 G['buffers']=[{'byteLength':len(B)}]
 J=json.dumps(G,separators=(',',':')).encode();J+=b' '*(-len(J)%4)
 open(file,'wb').write(struct.pack('<4sIII4s',b'glTF',2,28+len(J)+len(B),len(J),b'JSON')+J+struct.pack('<I4s',len(B),b'BIN\0')+B)
 print(sum(len(g[2]) for g in groups.values()),'triangles',len(G['meshes']),'parts')
# Palette
skin='ffceb0'; blush='f59879';shade='c26451'
red=['77182c','b02132','ed4232','b21b28'];dark=['201e32','41354a','1c2033'];navy=['16192d','303049','49405a','202239']
leather=['322036','65353a','372136']; gold=['ad5829','ffda80','fff1bd','db9039'];g='ffc361';gleam='ffebad';amber='fc711f'
metal=['25243a','58566c','807084','31354e'];ivory='ffebc0'
# Head. Profile of cheeks, brow, jaw and nape at each height.
part='Portrait'
profile=np.array([[152.6,.18,5.8,6.0],[153.1,1.95,3.2,7.1],[154.3,4.28,-.5,7.78],[156.1,6.06,-3.83,8.14],[158.7,7.73,-6.38,8.58],[160.45,8.18,-7.5,8.71],[162.3,8.37,-8.62,8.56],[164.4,8.49,-9.2,8.85],[166.7,8.35,-9.45,8.83],[169.8,7.53,-8.8,7.78],[172.45,5.27,-6.43,5.57],[174.05,.3,-.8,.4]])
def faceZ(x,y):
 w,b,f=[np.interp(y,profile[:,0],profile[:,k]) for k in (1,2,3)]
 return b+(f-b)*(.5+.5*sqrt(max(0,1-(x/w)**2)))**.81
def cheek(i,j):
 y,w,b,f=profile[i]; a=(j-16)*2*pi/32
 x=w*sin(a);z=b+(f-b)*(.5+.5*cos(a))**.81
 c=grad(['cd7562','ffcca3','ffdec2','fbc199'],max(0,min(1,(y-152)/19)))
 c=mix(c,'ff997a',.63*exp(-((abs(x)-5.4)/2.6)**2-((y-159.1)/1.45)**2))
 return (x,y,z),c
grid(len(profile),32,cheek,True)
lathe([(140,6,6,0,-1),(147,4.35,4.6,0,-.55),(153,4,4,0,-.5),(157,4.51,4.3)],['e89769','e89571','b25e4a','e18863'])
for k in (-1,1):
 oval(8.18*k,159.6,-.25,1.18,2.15,1.38,['c96348',blush,skin])
 oval(8.78*k,159.68,.58,.58,1.28,.88,'e98768')
# Facial details projected precisely onto the cheek surface.
part='Amber eyes'
def paint(P,c,k=1,bias=.2,s=2):
 stroke([(x*k,y,faceZ(x,y)+bias,w,.047) for x,y,w in P],c,6,s)
for k in [-1,1]:
 # pointed almond, lower lid
 def white(i,j):
  t=j/12; x=1.29+5.6*t; y=160.73+1.01*t+(i/4.)*2.42*sin(t*pi)**.72-1.11*sin(t*pi)**.65
  return (x*k,y,faceZ(x,y)+.126),grad(['fff4df','fff9f0','d6acaa'],i/4)
 grid(5,13,white,flip=k<0)
 def disk(x,y,w,h,bias,L):
  def f(i,j):
   a=j*2*pi/18; u=x+w*i/4*cos(a);b=y+h*i/4*sin(a)
   return (u*k,b,faceZ(u,b)+bias),grad(L,(b-y)/h*.5+.5)
  grid(5,18,f,True,True)
 disk(3.865,161.27,1.17,1.27,.208,['672d21','511d23','40202b'])
 disk(3.865,161.24,1.016,1.145,.24,['ffe57c','ff8a20','aa3619','3c1722'])
 disk(3.84,161.52,.49,.755,.29,'3b1724')
 disk(3.87-.44*k,161.93,.282,.245,.34,'fffaf2')
 disk(3.87+.47*k,160.87,.123,.107,.34,'fff0ae')
 paint([(1.21,160.67,.017),(2,161.86,.112),(3.5,162.52,.208),(5.18,162.68,.237),(6.59,162.28,.224),(7.32,162.91,.006)],'421b23',k,.31)
 paint([(5.48,162.52,.178),(6.57,162.65,.097),(7,163.22,.008)],'53232a',k,.322)
 paint([(1.4,160.65,.01),(2.96,160.02,.062),(4.57,160.19,.071),(6.13,161.04,.09),(6.83,162.2,.186)],'7c3533',k,.276)
 paint([(1.55,164.09,.038),(2.28,164.13,.235),(5.03,164.88,.221),(6.91,164.52,.008)],['94372b','702326','b74423'],k,.17)
 paint([(1.91,162.59,.014),(4.18,163.27,.06),(6.3,163.15,.008)],'d6856a',k,.155)
 for x,y in [(4.7,159.42),(5.38,159.18),(6.08,159.53),(5.97,158.93)]:
  disk(x,y,.085,.066,.12,'d5785a')
part='Portrait'
def nose(i,j):
 y,w,d=[(157.68,.19,.015),(158.11,.69,.56),(158.58,.79,1.15),(159.48,.81,.54),(160.66,.57,.03)][i]
 a=(j-3)/3
 return (w*a,y,faceZ(w*a,y)+.043+d*(1-abs(a)**1.85)),grad(['dd896b','ffad88','ffcca2','ffccab'],i/4)
grid(5,7,nose)
paint([(-1.62,155.92,.015),(-.4,155.85,.156),(0,155.8,.094),(.37,155.85,.127),(1.52,156.02,.009)],'ca5452',1,.174)
paint([(-1.71,155.96,.02),(-.58,155.73,.054),(.8,155.81,.062),(1.65,156.04,.01)],'8a3c36',1,.235)
paint([(-.95,155.54,.01),(0,155.43,.141),(.96,155.59,.02)],'ff9180',1,.164)
# Loose hair. Every tapered lock follows its own continuous arc. 
part='Crown'
copper=['9f1b20','e33c18','ff691f','ff982e']; fire=['9b1722','d12619','f94216','ff8222','ffcb58']
root=['741426','b91819','df3215','fa5a18']
lathe([(151,4,4,0,-5.4),(157,8.95,6.6,0,-4),(164,9.77,8.42,0,-2.43),(168,9.32,9.48,0,-.92),(171,8.38,8.59,0,-.73),(174.34,5.45,5.83,-.37,-.98),(175.72,.66,1,-.5,-.6)],root,22,2)
def lock(P,L=fire,front=(0,0,1),n=8):
 stroke(P,L,n,3,front,.41)
# Broad sheet and broken tips behind the shoulders
part='Flame tresses'
for i in range(10):
 a=-1.39+i*.315
 x=sin(a)*9.4; z=-cos(a)*8.8-1.4
 end=91+abs(i-4)*6+7*cos(i*3)
 lock([(x*.86,169,z*.9,2.05,1.76),(x,159,z,3.72,2.87),(x*1.17-2,148,z-4,4.81,3.68),(x*1.47-6,136,z-9.76,5.11,3.42),(x*1.45-14,122,z-13,4.36,2.92),(x*1.07-23+cos(i*4)*4,(end+123)/2,z-13.3,2.82,1.7),(x*1.16-29+cos(i*4)*7,end,z-11+.51*i,.03,.05)],root+['fc671b','ffbb38'],(0,0,-1))
for P in [
 [(-4,169,-4,2,1),(-10,156,-6,3,2),(-17,148,-8,3.22,2),(-27,145,-9,2.87,1.7),(-37,147,-8,.03,.03)],
 [(-7,166,-4,2,2),(-13,153,-9,3.6,2.2),(-20,147,-11,3.9,2.45),(-32,141,-11,3.5,2),(-42,140,-8,1.66,1),(-46,143,-7,.02,.03)],
 [(-5,162,-8,3,2),(-15,146,-12,6,3),(-28,139,-14,5.6,2.5),(-44,130,-10,3.45,2.2),(-53,132,-8,.04,.03)],
 [(-12,146,-11,2,2),(-25,136,-10,4,1.76),(-39,130,-8,3.68,1.7),(-47,122,-7,2,1.21),(-49,117,-5,.04,.05)],
 [(7,163,-5,2,2),(9.8,151,-6,3.4,2.2),(14,143,-11,3.4,2.2),(11,131,-14,2.6,1.7),(3,121,-13,.03,.02)],
 [(6,160,-3,2.3,1.5),(12,150,-7,2,1.1),(17,146,-8,1.3,1),(21,147,-9,.03,.02)]
]:lock(P)
part='Fringe'
# long cheekbone locks
for P in [
 [(-1,174,2,1.4,1.2),(-7.7,169,5,3.64,2.54),(-8.42,161,4.73,2.45,1.81),(-9.5,154,6.25,1.69,1.4),(-13,149.2,6.3,.1,.03)],
 [(-5,171,2,2.41,1.5),(-9,164,1.5,2.62,1.6),(-10.94,153,2,2.67,1.39),(-14.12,146,2.1,1.86,.9),(-19,144,2,.04,.04)],
 [(-8,163,2.7,1,1),(-8.86,155.2,4,1.74,1.2),(-6.94,148.34,7,1.26,1),(-8.29,144,8,.03,.03)],
 [(4,173,5,1.41,1.5),(8.3,167,4.67,2.58,1.65),(8.4,159,4.61,1.94,1.5),(9.23,152,5.26,1.5,1),(13.55,147.81,3.69,.02,.02)],
 [(7.56,166,2.1,1.51,1.2),(9.21,158,2.1,1.45,1),(8.45,153,3,1,.62),(7.85,149.7,5.8,.02,.02)],
 [(2.5,174,3,.7,.72),(6.6,171,6,2.73,1.96),(8.7,166,4.2,2.32,1.5),(11.4,162,2.4,1.12,.6),(13.5,161,1.5,.02,.02)]
]:lock(P)
for P in [
 [(1,175.11,-3,.7,.6),(.82,174.26,3.5,2.9,1.7),(-2.01,171,8.28,3.33,1.8),(-6,166.6,7.66,2,1.28),(-8,162.59,5.21,.035,.05)],
 [(2.28,173.12,5,.81,.69),(-.3,171.1,8.99,2.11,1.35),(-2,167.2,9.34,1.9,1.14),(-4.5,165.2,8.56,.93,.67),(-6.21,163.61,7,.06,.04)],
 [(2,172.54,6.5,.64,.48),(.84,169.04,9,1.24,1.14),(-.42,165.63,9.61,.85,.53),(-2.12,163.3,9.25,.03,.03)],
 [(1,174.59,1.5,1.26,1.54),(3.13,172,7.21,2.69,2),(4.7,168,8.45,2.23,1.35),(7.01,164.75,6.93,1.2,.88),(8,162.56,6.15,.02,.03)],
 [(1.34,172.11,6.7,.64,.33),(2.5,169.39,9.53,1.37,.85),(3,166.94,9.27,.78,.56),(4.96,165.24,8.22,.04,.01)],
 [(.9,174.5,1,.71,.52),(-5.82,173,4,2.67,1.87),(-9.5,168,3,1.88,1.34),(-11.83,164,1.3,.03,.03)]
]:lock(P,['ad2025','fb5116','ff771a','e5310f','ff9223'])
for P in [
 [(1,174.8,1,.17),(-2.3,177.29,-.51,.84),(-8,177,-1,.54),(-12,174.3,1,.02)],
 [(-3.21,172,5,.57),(-9.82,170.56,4.4,.57),(-13,165.4,2,.31),(-12.8,162.81,3,.02)],
 [(-9,158,3,.34),(-16,151,3,.45),(-26,148,2,.27),(-30,149,1,.01)],
 [(3.78,173.3,4,.31),(8.23,171.91,2,.48),(11.89,168.5,-1,.05)]
]:lock(P,['e63017','ffac36','ff7c21'],n=5)
part='Sun brass'
# An asymmetric group of tiny metal laurel leaves, over the ear
for i in range(3):
 x=8.4+i*.37;y=163.84-i*1.39
 lock([(x,y,5.61-i*.5,.06,.11),(x+1.96,y+1.78-i*.51,3.81-i*.33,1.01,.49),(x+3.5+i*.48,y+5.55-i*1.73,.44,.03,.05)],gold)
diamond(9.45,162,5.43,1.28,1.76,.84,gold)
diamond(9.45,162,6.03,.71,1,.44,['cd281c','ff8022','ffe282'])
for k in [-1,1]:
 oval(9.5*k,158.31,1.16,.54,.54,.56,gold,8,5)
 line([(9.5*k,158.12,1.28),(9.79*k,155,1.64)],g,.126)
 diamond(9.79*k,154.38,1.7,.82,2.04,.94,gold)
# Core costume
part='Doublet'
lathe([(84,12,8,-2),(89,16.4,10,-2),(98,13,8.48,-1.7),(106,11,7.46,-1),(115,11.94,8.65,-.36),(121,13.77,10.31,0,.44),(126.3,15,11.86,0,.85),(130.3,15.97,10.95,0,.71),(135,17.06,8.76),(138.74,14.25,7.14),(142.79,5.16,4.97)],['19172c','343149','241c30','651c2e','c52c2a','f54928','8c1627'],24,2)
def ring(y,x,w,d,h,C=gold,z=0,adj=None):
 lathe([(y-h/2,w-.19,d-.19,x,z),(y-h*.34,w,d,x,z),(y+h*.24,w,d,x,z),(y+h*.5,w-.21,d-.21,x,z)],C,24,adjust=adj)
def vshape(p,c,a,t):
 p[1]-=4.2*max(0,cos(a))**5
 return p,c
part='Lamellar stays'
lathe([(98,14.5,10,-1.68),(104,12.62,8.21,-1.32),(109,12.04,8.23,-.75),(115,12.65,9.72,-.31),(120.1,14.34,11.68,-.08)],navy,24,adjust=vshape)
for i in range(3):
 ring(112+i*3.62,-.58+i*.19,12.89+i*.71,9.69+.97*i,.82 if i<2 else 1.41,metal if i<2 else gold,adj=vshape)
for k in [-1,1]:
 line([(-.94+k*6,100,8.41),(-.7+k*6.4,110,7.99),(k*9.09,118,9.09),(k*12.2,128,8.11),(k*15,133,4.41)],gold,.61)
 line([(0,117,11.87),(k*8,122.91,10.77),(k*13,129,7.52)],g,.32)
 line([(k*.91,118,11.96),(k*6.56,126,12.37),(k*8.64,132,8.19)],g,.32)
 # inset winged breast insignia
 plate([(k*1.5,125,13.27),(k*6.7,129.2,12.68),(k*6.19,126.5,12.9),(k*2,123.62,13.39)],gold)
 plate([(k*1.12,122.98,13.23),(k*5.44,125.8,13.08),(k*4.3,123.56,13.01),(k*.3,120.84,12.63)],gold)
 for i in range(3):
  oval(-.61+k*4.65,105+i*3.8,8.52+i*.4,.5,.5,.42,gold,8,4)
  line([(-.61+k*4.65,105+i*3.8,8.52+i*.4),(-.5,103+i*3.8,9.13+i*.52),(-.46-k*4.65,105+i*3.8,8.52+i*.4)],'ba7845',.19)
diamond(0,126,13.48,1.72,3.46,.74,gold)
diamond(0,126,14,1.15,2.38,.56,['c92521','fe8737',gleam])
# Padded wrap cowl, folded over the shoulders
part='Cinder scarf'
def wrap(p,c,a,t):
 p[1]+=1.2*sin(a+.57)-1.23*cos(a)+.7*sin(3*a)
 return p,c
lathe([(132,14.44,12.35),(137,18.8,10.64),(141,14.82,9.83),(144,10.75,8.76),(148.73,8.64,7.62),(150,6.67,6.18)],['921a2a','e43319','ff4920','bb191d','f84721','831325'],24,2,wrap)
for y,w,d,h in [(135,15.62,10.3,1.03),(140,16.97,10.45,1.21),(146,10,8.59,.7)]:
 ring(y,0,w,d-.6,h,red if y==135 else ['bb1918','f85323','fa6b2b'],adj=wrap)
for i in [0,1]:
 stroke([(-14,140+i*3,4,1,.31),(-9,136+i*3,9,1.17,.84),(-1,133.31+i*3,11.98,1.48,1.03),(6,133.94+i*3,10.57,1.43,.99),(10.26,136.51+i*3,8.85,1.22,1.13),(14,139+i*2,5.06,.54,.68),(12,141.5+i,2,.11,.21)],['fb8b2a','db2a16','ff682b'],7)
diamond(-10,138.89,10.54,3.56,4.32,1.52,gold)
diamond(-10,138.89,11.67,2.38,3.19,.79,['772337','fc521e',gleam])
# Fanned mantle panels. The lining of each panel has a deep wine shadow, with a
# painted hot edge and a pair of graduated brass welts along its lower edge.
def cloth(curves,L,trim=True):
 rows=np.array([samples(c,3) for c in curves])
 A=np.array([samples(col,3) for col in rows.transpose((1,0,2))])
 h,w,_=A.shape
 def field(i,j):
  y=i/(h-1);x=j/(w-1);c=grad(L,y)
  c=c*(.85+.146*cos(5*x*pi-.65*y)+.065*sin(7*x*pi))
  return A[i,j],c
 grid(h,w,field)
 if trim:
  line(A[:,0],gold,.33);line(A[:,-1],gold,.33)
  line(A[-1],gold,.49);line(A[-2],g,.19)
part='Scorch mantle'
wine=['62132d','95132c','ce1d26','f14216','ff8a20']
for k in [-1,1]:
 cloth([
 [(k*8,139,-4),(k*8,120,-12),(k*8-3,95,-13),(k*8-6,70,-19),(k*8-11,39,-23)],
 [(k*12,138,-4),(k*11,118,-8),(k*16-4,95,-9),(k*20-7,73,-15),(k*19-14,42,-23)],
 [(k*14,136,-3),(k*13,120,-8),(k*21-4,97,-8),(k*26-9,74,-12),(k*28-14,50,-22)]
 ],['381e36','65142d','871b34','b3192b','ec3e21'])
cloth([
 [(-3,139,-8),(-7,118,-14),(-15,85,-22),(-24,53,-30),(-31,24,-38)],
 [(-10,138,-7),(-15,119,-16),(-24,88,-23),(-36,57,-30),(-43,39,-39)],
 [(-16,137,-5),(-21,119,-10),(-33,91,-21),(-51,67,-26),(-67,54,-26)],
 [(-18,136,-2),(-23,114,-7),(-31,96,-15),(-46,76,-22),(-56,66,-24)]
 ],wine)
cloth([
 [(4,138,-8),(9,119,-14),(-3,90,-18),(-6,63,-25),(-16,31,-32)],
 [(9,138,-7),(13,117,-10),(9,86,-19),(8,61,-20),(4,39,-31)],
 [(13,136,-6),(16,117,-7),(20,94,-11),(24,72,-20),(20,50,-25)]
 ],['481931','741635','92152b','ab1129','fa4722'])
# Folded scarf tips, cut to echo the fire
cloth([
 [(-9,144,-6),(-26,118,-13),(-45,93,-17),(-63,81,-16),(-74,83,-12)],
 [(-14,142,-8),(-32,115,-13),(-47,99,-16),(-60,85,-18),(-68,86,-16)],
 [(-17,142,-9),(-32,120,-12),(-48,103,-12),(-67,92,-16),(-75,92,-17)]
 ],['8c1b2e','e03019','fa521d','fc7720','ffba35'],False)
# Split overskirt and underlayer.
part='Tunic'
def hem(p,c,a,t):
 p[1]+=(1-t)*(3.6*cos(4*a)+4.4*cos(a));p[0]-=.1*(1-t)
 return p,c
lathe([(75.6,20.52,15,-1.48),(82,19.81,14,-1.5),(90,18.15,12,-2),(100,13.98,9.67,-2)],['252034','241f38','38334d','291d33'],28,adjust=hem)
for k in [-1,1]:
 cloth([
 [(k*5-2,100,10),(k*6-2,92,12.5),(k*8-2,83,14.1),(k*10-2,72,14.3),(k*14-2,60 if k==-1 else 66,15)],
 [(k*9-2,100,9.4),(k*13-2,90,11),(k*17-2,81,12),(k*23-2,74,12),(k*25-2,69,10)],
 [(k*13-2,100,6),(k*18-2,90,6.3),(k*20-2,82,7),(k*25-2,78,5),(k*30-2,73,1)],
 [(k*13-2,100,0),(k*19-2,90,-1),(k*21-2,81,-3.3),(k*24-2,73,-5),(k*28-2,65,-8)]
 ],['481d2a','77162b','b11927','ec3621','f94e19'])
cloth([
 [(-7,98,10.83),(-7.8,88,14.36),(-8.8,78,15.92),(-10.4,72,16.15)],
 [(-2,98,11.21),(-2.77,87,15.19),(-4,74,16.78),(-5,64,16.67)],
 [(4,98,10.87),(4.7,87,14.44),(3.55,78,15.96),(2,71,16.06)]
 ],['331d31','43243e','5e2032','7e2028'])
diamond(-4.26,74,16.92,2.45,4.21,.5,gold)
diamond(-4.26,74,17.24,1.39,2.75,.46,red)
for k in (-1,1):line([(-4+k*3.53,85,15.41),(-4.31+k*3.19,78,16.62),(-4.26,74,17.12)],g,.25)
part='Girdle'
def belt(p,c,a,t):
 p[1]-=1.96*sin(a)+1.4*cos(2*a)
 return p,c
ring(100,-1.81,15.86,11.66,6.38,leather,adj=belt)
for y in [97.47,102.48]:ring(y,-1.81,16,11.82,.68,gold,adj=belt)
for i in range(16):
 a=2*pi*i/16; x=16*sin(a)-1.81;z=11.71*cos(a)
 oval(x,100-1.96*sin(a)-1.4*cos(2*a),z,.51,.51,.51,gold,7,4)
for w,h,z,c in [(5.2,5,12.51,gold),(3.92,3.62,13.34,leather),(2.35,3.21,14.03,gold),(1.55,2.4,14.89,['971534','ff4c1e','ffcb38'])]:
 diamond(-2,98.77,z,w,h,1.2,c)
for i in range(2):
 line([(3,99,12),(9,93-i*3,13.47),(15,92-i*2,10.66),(17,94,6),(15,96,-2)],gold,.24)
diamond(12.2,88.71,12.72,1.36,3.35,.92,gold)
# Legs bearing weight on the back foot. Segmented greaves and folded boot collars.
for k in [-1,1]:
 X= -12.7 if k<0 else 19.2; Z=-4.91 if k<0 else 6
 def pp(y,w,d,dx=0,dz=0):
  t=max(0,(y-10)/80)
  return (y,w,d,X+dx*k+(-2+8*k-X)*t,Z+dz-Z*t)
 part='Breeches'
 lathe([pp(16,3.33,3.42),pp(35,5.48,5.67),pp(45,5.24,5.42,0,2.51),pp(50,5.79,6.38,0,2.8),pp(56,6.5,6.79,0,2.1),pp(69,8.06,8.1,0,1.35),pp(82,8.74,9.14),pp(92,7.44,7.77)],['1e1b2e','332946','453954','29223c','16192c'],16,2)
 part='Boots'
 # boot and turned out toe
 def toe(p,c,a,t):
  p[0]+=k*(p[2]-Z)*.28
  return p,c
 for bot in [True,False]:
  rows=[(0,5.36,10.9,5.91),(.72,5.95,11.58,5.87),(2.26,5.97,11.62,5.87),(3.01,5.68,11.37,5.82)] if bot else [(2.57,5.56,11.31,5.74),(4.66,5.61,11.41,5.84),(6,5.25,10.68,5.47),(8.5,4.91,7.28,2.51),(11,4.46,5.04,.22),(16,4.39,4.67,0)]
  lathe([(y,w,d,X,Z+z) for y,w,d,z in rows],['181426','371f29','9e3522','c9632c'] if bot else leather,16,adjust=toe)
 lathe([pp(10.84,4.33,4.42),pp(16,4.69,4.91),pp(30,6.13,6.52,0,.25),pp(37,6.58,6.44,0,.55),pp(44,5.76,6.25,0,2),pp(49,6.13,6.33,0,2.45)],navy,14)
 for y,r,dz,cc,h in [(12,4.96,0,leather,3),(16,5,0,gold,1.06),(35,6.92,.58,leather,3.41),(39,6.81,1.41,gold,.78),(44,6.41,2.35,red,3.88),(47,6.59,2.88,gold,1),(58,7.45,2,leather,2.72),(60,7.71,2,gold,.6)]:
  _,_,_,x,z=pp(y,r,r,0,dz);ring(y,x,r,r+.4,h,cc,z)
 part='Forged steel'
 def sh(x,y,z):
  _,_,_,xx,zz=pp(y,0,0)
  return xx+x*k,y,zz+z
 for shp in [
 [(0,11,5.47),(-3.4,24,5.1),(-4.7,39,6.83),(0,36,8.84),(4.71,39,6.82),(3.47,24,5.08)],
 [(0,37,9.37),(-5.28,44,7.61),(-4.39,50,8.75),(0,54,10.17),(4.41,50,8.78),(5.31,44,7.66)]]:
  P=[sh(*p) for p in shp];plate(P,metal,3.01);line(P+[P[0]],gold,.42,6,1)
 line([sh(0,12,5.34),sh(0,26,9.88),sh(0,36,8.97)],g,.31)
 diamond(*sh(0,46,11.6),2,4.31,.86,gold)
 diamond(*sh(0,46,12.33),1.06,2.55,.56,red)
 # boot toe guard
 lathe([(2.91,5.84,6.39,X,Z+11.97),(5,5.61,6.16,X,Z+11.84),(6.78,4.85,4.41,X,Z+11.61),(7.79,3.88,3.86,X,Z+10.45)],metal,12,adjust=toe)
 line([(X-1.61*k,6.11,8+Z),(X+2.31*k,8.4,8.76+Z),(X+7.34*k,5.22,7+Z)],gold,.57)
# Arms. The open hand cradles a small three-lobed flame.
for k in [-1,1]:
 upper=[(16*k,134,0,4.72),(20*k,128,.04,5.1),(22*k,118,.04,4.62),(23.56*k,107.86,1.4,3.68)]
 if k==1:
  arm=[(22.8,111,-.1,3.09),(23.07,105.68,1.82,4.2),(26.8,105.63,5.42,4.08),(33,108,11,3.08),(40,111.8,15.7,2.81)]
 else:
  arm=[(-23.3,111,.56,3.38),(-24.31,106,2,4.01),(-25.75,99.55,3.76,3.92),(-27.34,91.9,5.62,3.11),(-28,83.65,7.02,2.82)]
 part='Sleeves'
 stroke(upper,['5e182a','7d1b26','c02824','2f2032'],14,3)
 stroke(arm,navy,12,3)
 # close-fitting vambrace and chased cuffs
 for a,b,r,c in [(.86,.95,3.78,gold),(.33,.85,4.72,metal),(.29,.38,5.51,gold),(.76,.8,4.68,gold),(.89,1,3.49,leather),(.975,1,3.64,gold)]:
  A=samples(arm,10);i=round(a*40);j=max(i+1,round(b*40))
  stroke([(*A[h,:3],r-(h-i)/40*1.32) for h in range(i,j+1)],c,12,1)
 for y,x,r,h,c in [(113,22.7,4.87,3.11,leather),(115,22.6,4.94,.89,gold),(123,21,5.64,1.42,gold),(126,20,5.77,2.66,navy)]:
  ring(y,x*k,r,r+.46,h,c,.46)
 part='Sun pauldrons'
 for j in range(2):
  x=k*(19.98-2.85*j);y=127.25+j*5;w=6.52+j*1.66
  def tilt(p,c,a,t):
   p[1]-=1.76*k*sin(a);return p,c
  lathe([(y-1,w-.73,w+.19,x),(y,w,w+.32,x),(y+3,w*.93,w*.93,x),(y+5.21,w*.66,w*.68,x),(y+6.31,w*.23,w*.29,x)],['372032','3e3047','5e5268','39324a'],14,adjust=tilt)
  ring(y,x,w+.3,w+.61,1.1,gold,adj=tilt)
 for j in range(3):
  yy=134.16-j*3.04
  stroke([(17*k,yy,8-j,1.52,.74),((21.4+j)*k,yy+1.36,7-j,1.44,.81),((27.51+j)*k,yy+2.75,3,.041,.16)],gold,7,2)
 diamond(17*k,135,8.66,2.82,4.09,1.03,gold)
 diamond(17*k,135,9.42,1.71,2.51,.53,red)
part='Hands'
stroke([(39.67,111.68,15.5,2.53,2.64),(43,112.1,17,2.04,3.51),(47,112.64,18,1.54,3.54),(48,112.78,18.63,1.32,3.34)],['b85942','f4986d','ffba86',skin],10)
for j,(z,length,dy) in enumerate([(15.37,6.1,1),(17.44,7.25,0),(19.35,6.94,-.53),(21,5.55,-1.22)]):
 y=112.63+dy*.16
 stroke([(46.46,y,z,1.16),(49,y+.12,z+.53,1),(49+length*.38,y+.67+.3*dy,z+.81,.84),(48+length-.36,y+2.37+dy,z+.56,.78),(48+length,y+3.04+dy,z+.47,.34)],[blush,skin,'ffcf99'],8,2)
stroke([(42,111.86,15.8,1.6),(43.55,113,14.66,1.61),(45.7,115.3,14.44,1.19),(47,116.8,14.98,.82),(47.38,117,15.28,.33)],[blush,skin,'ffcb98'])
stroke([(-28.03,84,7,2.65,2.38),(-28.51,79.91,8.01,2.35,3.58),(-28.97,76,8.88,1.98,3)],['bd6954','ffb58b',skin],10)
for i in range(4):
 z=6.31+i*1.79;end=70-[.13,1.34,1.89,1.12][i]
 stroke([(-29.01,77,z,1.17),(-29.3,74,z+.71,1),(-28.63,end+1.71,z+1.55,.91),(-27.05,end,z+1.87,.71),(-26.68,end+.13,z+1.87,.46)],['e98c70',skin,blush],7,2)
stroke([(-27.82,81,9,1.43),(-26.81,78,11,1.56),(-26.15,75.55,12.33,1.16),(-25.34,74.4,12.56,.64)],[blush,skin])
# fill out back crown with swept locks
part='Crown'
for i in range(9):
 a=-1.58+i*.395
 lock([(1.1,175.01,1,1.46,1.28),(sin(a)*7,172,-cos(a)*7.81,2.73,1.36),(sin(a)*9.07,166,-cos(a)*10.27-1.88,3.37,2.28),(sin(a)*10.72-1.17,157+1.84*cos(i*3.1),-cos(a)*11.94-3.2,2.6,1.98),(sin(a)*13.12-5.4,142+4*cos(i*2.6),-cos(a)*13.64-7.17,.02,.02)],['f75d17','e13714','c2251a','ee3b12','ff881c'],(0,0,-1))
part='Flame core'
hot=['ffaf24','ffe53e','ff8e17','ff3212','ec2016']
for P in [
 [(48.4,117.63,18,.26),(48,120.54,18,4.78),(47.84,125.32,18,5.51),(49.94,130.12,18,3.13),(50.71,134.47,18,1.34),(49.47,138,17.55,.018)],
 [(48.03,118.41,18,.35),(44.24,122,18,2.71),(41.9,126.37,18,1.33),(42.17,130.84,19,.05)],
 [(48.33,119.31,17.51,.1),(53.31,122,18,2.39),(55.66,125.65,17.7,1.34),(55.68,128,18,.13)],
 [(47,123,20,1.04),(46,128,19,2.43),(45.16,131.53,18,1.27),(46.45,134.6,18,.06)]]:
 stroke(P,hot,10,3)
for k in [-1,1]:
 stroke([(48,118,18+k,1.14),(48,120.91,18+3.81*k,3.64,1.71),(47.84,124,18+4.23*k,3.1,1.82),(49.21,127.63,18+3.6*k,1.71,1.51),(49.22,131.06,18+1.92*k,.04,.03)],['fff8b3','ffffc7','ffeb47','ffac12'],9)
for x,y,z,r in [(40.16,132,17,.68),(54.46,135,18,1),(47,141,18,.74),(56,130,17,.58),(39.14,121,19,.54),(52,144,17,.43)]:
 diamond(x,y,z,r,1.94*r,r,hot)

# Gold thread on rear mantle flaps.
part='Gilt hems'
for x,y,z in [(-39.2,47.43,-34.22),(-36.95,52.2,-32.02)]:
 diamond(x,y,z,1.36,2.42,1.35,gold)
# Fine arcs of reflected light on the front locks.
part='Fringe'
for P in [[(-.3,173,8.21,.02),(-2.23,171.7,9.92,.36),(-4.02,169.87,9.81,.34),(-5.78,168.03,9.16,.03)],
 [(2.52,173.21,7.13,.03),(3.84,171.24,9.7,.22),(4.67,169.51,10.11,.07)],
 [(-8.24,165,7.1,.01),(-8.61,161.31,6.54,.27),(-9.13,157,7.04,.025)]]:
 stroke(P,['ff7a19','ffb438','ff8a1d'],5)
# Ease the spine toward the weight-bearing leg, adjust the hand and incline the head toward the flame.
def pose():
 for name,(P,C,F) in groups.items():
  A=np.array(P);x,y,z=A.T
  if name not in ['Flame core']:
   a=np.clip((y-83)/55,0,1)*.052
   y[:]-=a*x
   x[:]+=np.clip((y-98)/43,0,1)*1.36
  if name in ['Crown','Flame tresses','Portrait','Fringe','Amber eyes','Sun brass']:
   f=np.clip((y-148)/8,0,1)
   a=f*.238
   x[:],z[:]=x*np.cos(a)+z*np.sin(a),z*np.cos(a)-x*np.sin(a)
   y[:]+=.013*f*x
  if name in ['Scorch mantle','Gilt hems']:
   cut=np.clip((116-y)/90,0,1)
   breeze=np.clip((-x-14)/45,0,1)
   ripple=np.sin(x*.255+z*.138+y*.047)
   z[:]+=cut*(3.83*ripple-5.63)
   x[:]-=cut*(8.16+12.2*breeze-2.16*ripple)
   y[:]+=cut*(29+15.43*breeze)+4.9*cut*ripple
   C[:]=list(np.array(C)*(1+.153*cut*ripple)[:,None])
  if name=='Flame tresses':
   t=np.clip((142-y)/52,0,1)
   x[:]-=7.31*t
   z[:]-=3.62*t
   y[:]+=4.73*t
  if name=='Flame core':y[:]-=1.92
  # Pinch at the left elbow, relax below the wrist.
  if name in ['Hands','Sleeves']:
   x[:]-=(x<0)*np.clip((110-y)/31,0,1)*3.86
  P[:]=list(A)
pose()
export('site/Eldra.glb')
