"""RogueHalla • editable 3D construction drawing. Centimetres, +Y up, +Z front.
Each profile, colour stop and section is specified here. No external models or textures.
"""
import numpy as np, json, struct, math
from math import cos,sin,pi,sqrt,exp,atan2
from collections import defaultdict
import sys
from pigments import chart, swatch
hero=sys.argv[1]
palette=chart(hero)
v=lambda *q: np.array(q,dtype=float)
def unit(a):
 return a/max(1e-10,np.linalg.norm(a))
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
part='Body'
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
 B=bytearray(); G=dict(asset=dict(version='2.0',generator='RogueHalla • hand-authored sections'),buffers=[],bufferViews=[],accessors=[],materials=[],nodes=[],meshes=[],scenes=[{'nodes':[]}],scene=0)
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
 add_clips(G,buf)
 G['buffers']=[{'byteLength':len(B)}]
 J=json.dumps(G,separators=(',',':')).encode();J+=b' '*(-len(J)%4)
 open(file,'wb').write(struct.pack('<4sIII4s',b'glTF',2,28+len(J)+len(B),len(J),b'JSON')+J+struct.pack('<I4s',len(B),b'BIN\0')+B)
 print(sum(len(g[2]) for g in groups.values()),'triangles',len(G['meshes']),'parts')
# Palette
skin='ffceb0'; blush='f59879';shade='c26451'
red=['77182c','b02132','ed4232','b21b28'];dark=['201e32','41354a','1c2033'];navy=['16192d','303049','49405a','202239']
leather=['322036','65353a','372136']; gold=['ad5829','ffda80','fff1bd','db9039'];g='ffc361';gleam='ffebad';amber='fc711f'
metal=['25243a','58566c','807084','31354e'];ivory='ffebc0'
def ring(y,x,w,d,h,C=gold,z=0,adj=None):
 lathe([(y-h/2,w-.19,d-.19,x,z),(y-h*.34,w,d,x,z),(y+h*.24,w,d,x,z),(y+h*.5,w-.21,d-.21,x,z)],C,24,adjust=adj)
# One set of measurements for the portraits and gloves. Each character has a separate
# set of garment patterns, palette and pose. Build with python heroes.py <name>.
frost=hero=='Torven'
holy=hero=='Solvi'
plague=hero=='Moss'
chains=hero=='Varr'
assert frost or holy or plague or chains
man=chains or frost
def select(a,b,c,d):return a if frost else b if holy else c if plague else d
def section(s):
 global part
 part=s
def ramp(s):return s.split()
def lock(P,L,front=(0,0,1),s=3,n=8):
 stroke(P,L,n,s,front,.36)
def rim(x,y,z,rx,ry,r,col,rot=0,tilt=0,n=24,start=0,end=2*pi):
 # ellipse in the viewing plane, optionally tilted in depth
 a=cos(rot); b=sin(rot)
 def at(t):
  dx=rx*cos(t);dy=ry*sin(t)
  return (x+a*dx*cos(tilt)-b*dy,y+b*dx*cos(tilt)+a*dy,z+dx*sin(tilt))
 line([at(t) for t in np.linspace(start,end,n+1)],col,r,6,1)
def panel(curves,c,edge=None,border=None,s=3):
 rows=np.array([samples(row,s) for row in curves])
 A=np.array([samples(col,s) for col in rows.transpose((1,0,2))])
 h,w,_=A.shape
 def field(i,j):
  y=i/(h-1);x=j/(w-1)
  return A[i,j],grad(c,y)*(.84+.13*cos(4*x*pi-y)+.04*sin(7*x*pi))
 grid(h,w,field)
 if edge:
  for side in [A[:,0],A[:,-1],A[-1]]:line(side,edge,.35,5,1)
 if border:line(A[-2],border,.67,6,1)
 return A
def jewel(x,y,z,r,col,frame,ratio=1.45):
 diamond(x,y,z,r,r*ratio,r*.46,frame)
 diamond(x,y,z+r*.39,r*.67,r*ratio*.755,r*.51,col)
def leaf(a,b,w,c,off=0):
 a=v(*a);b=v(*b);d=(a+b)*.5+v(off,0,.29)
 lock([(*a,.05,.04),(*d,w,.57*w),(*b,.018,.018)],c,s=2,n=6)
def sun(x,y,z,r,c,rays=6):
 for i in range(rays):
  a=i*2*pi/rays; vector=v(sin(a),cos(a),0)
  leaf(v(x,y,z)+vector*.18*r,v(x,y,z)+vector*r,r*.087,c)
def gemcircle(x,y,z,r,c,f):
 oval(x,y,z,r,r,.43*r,f,12,6)
 oval(x,y,z+.36*r,r*.71,r*.71,r*.41,c,12,6)
def braid(path,spacing,wire,col):
 pts=samples(path,14)
 dist=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))]
 count=max(2,round(dist[-1]/spacing))
 for i,s in enumerate(np.linspace(0,dist[-1],count)):
  j=max(1,min(len(pts)-2,np.searchsorted(dist,s)))
  dx,dy,dz=pts[j+1]-pts[j-1]
  r=dist[-1]/(count-1)
  rim(*pts[j],r*.37,r*.71,wire,col,atan2(-dx,dy),1.06*(i%2),10)
silver=ramp('667293 e3fcff fffbff 88bcdc')
steel=ramp('1a2443 4c5b80 8ea0c4 333852')
gold=ramp('ac562c f6b744 fff2a8 d68730')
ice=ramp('1736a3 1d92e6 79f5ff eaffff')
snow=ramp('9dbdeb deefff fffbf6')
azure=ramp('102453 274fbc 3688f0 123174')
white=ramp('a69bb9 e6def3 fffaff e3e2fc')
leafy=ramp('31520e 8dce23 dcff67 8bce15')
moss=ramp('0e302a 17684e 57843b 9eba38')
pine=ramp('12212a 205051 183837')
amethyst=ramp('30105e 8340c5 ca86ff ffbdee')
dusk=ramp('150f2d 362060 6b3c9a 342052')
obsidian=ramp('110f23 2e2946 484567 1a152b')
opal=ramp('073762 0ea8aa 6ef7eb c9fdfd')
sunset=ramp('ce5728 ffaa15 fff075 fff8ac')
ink=ramp('17162c 363759 202139')
trim=select(silver,gold,ramp('6d421e c68946 f3d993 a27c38'),ramp('65492f 97704d d4a968 a67453'))
jewelCol=select(ice,opal,leafy,amethyst)
hair=select(ramp('170f1d 342433 4d3c3a 735048'),ramp('c7a590 e9cead fff2d4 fffff7'),ramp('211d29 4a3b38 937243 c7ad60'),ramp('786994 b4a8dd ffffff efe8ff'))
tint=select(v(.81,.711,.646),v(.436,.214,.154),v(.75,.531,.429),v(.47,.647,.99))
skinC=rgb(skin)*tint
# Facial contours are profiled separately. Widen the jaw, lengthen the bridge
# and tighten eyelids for the two men. All skin color is vertex paint.
# Head. Profile of cheeks, brow, jaw and nape at each height.
if not plague:
 part='Portrait'
 profile=np.array([[152.6,.18,5.8,6.0],[153.1,1.95,3.2,7.1],[154.3,4.28,-.5,7.78],[156.1,6.06,-3.83,8.14],[158.7,7.73,-6.38,8.58],[160.45,8.18,-7.5,8.71],[162.3,8.37,-8.62,8.56],[164.4,8.49,-9.2,8.85],[166.7,8.35,-9.45,8.83],[169.8,7.53,-8.8,7.78],[172.45,5.27,-6.43,5.57],[174.05,.3,-.8,.4]])
 if man:
  profile[:5,1]+=[.28,1.06,1.22,.91,.23]
  profile[:4,0]-=[.78,.81,.61,.43]
 if holy:profile[1:5,1]+=[.15,.36,.35,.31]
 if frost:profile[1:4,1]+=[.44,.41,.19]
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
 part='eyes'
 def paint(P,c,k=1,bias=.2,s=2):
  stroke([(x*k,y,faceZ(x,y)+bias,w,.047) for x,y,w in P],c,6,s)
 for k in [-1,1]:
  section('eyes')
  # pointed almond, lower lid
  def sclera(i,j):
   t=j/12; x=1.29+5.6*t; y=160.73+1.01*t+(i/4.)*2.42*sin(t*pi)**.72-1.11*sin(t*pi)**.65
   return (x*k,y,faceZ(x,y)+.126),grad((['b57cff','fffaff','edcaff'] if chains else ['fff4df','fff9f0','d6acaa']),i/4)
  grid(5,13,sclera,flip=k<0)
  def disk(x,y,w,h,bias,L):
   def f(i,j):
    a=j*2*pi/18; u=x+w*i/4*cos(a);b=y+h*i/4*sin(a)
    return (u*k,b,faceZ(u,b)+bias),grad(L,(b-y)/h*.5+.5)
   grid(5,18,f,True,True)
  if not chains:
   disk(3.865,161.27,1.17,1.27,.208,['672d21','511d23','40202b'])
   disk(3.865,161.24,1.016,1.145,.24,select(ice[::-1],sunset[::-1],leafy[::-1],amethyst[::-1]))
   disk(3.84,161.52,.49,.755,.29,'3b1724')
   disk(3.87-.44*k,161.93,.282,.245,.34,'fffaf2')
   disk(3.87+.47*k,160.87,.123,.107,.34,'fff0ae')
  paint([(1.21,160.67,.017),(2,161.86,.112),(3.5,162.52,.208),(5.18,162.68,.237),(6.59,162.28,.224),(7.32,162.91,.006)],'421b23',k,.31)
  paint([(5.48,162.52,.178),(6.57,162.65,.097),(7,163.22,.008)],'53232a',k,.322)
  paint([(1.4,160.65,.01),(2.96,160.02,.062),(4.57,160.19,.071),(6.13,161.04,.09),(6.83,162.2,.186)],'7c3533',k,.276)
  section('Brows')
  paint([(1.55,164.09,.038),(2.28,164.13,.235),(5.03,164.88,.221),(6.91,164.52,.008)],select((snow if k==1 else hair),['542033','48172d','7d3041'],['36272e','231720','564133'],white),k,.17)
  section('Portrait')
  paint([(1.91,162.59,.014),(4.18,163.27,.06),(6.3,163.15,.008)],'d6856a',k,.155)
  for x,y in ([] if not plague else [(4.7,159.42),(5.38,159.18),(6.08,159.53),(5.97,158.93)]):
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
 
 if man:
  section('Brows')
  for k in [-1,1]:
   paint([(1.32,163.52,.04),(2.55,163.8,.36),(4.94,164.61,.27),(6.65,164.84,.01)],(snow if k==1 and frost else hair),k,.301)
 for name in ['Portrait','eyes','Brows']:
  P,C,_=groups[name]
  if name=='Portrait':
   if frost:
    for j,p in enumerate(P):
     if 155.26<p[1]<156.23 and abs(p[0])<1.9:P[j]=v(p[0],p[1]-.17*abs(p[0]),p[2])
   C[:]=[rgb(col)*tint if not chains else np.mean(rgb(col))*v(.673,.72,.91) for col in C]
  if name in ['eyes','Brows']:
   for i,p in enumerate(P):
    x,y,z=p
    h=select(.62,.87,.835,.748) if name=='eyes' else (.82 if man else 1)
    ny=161.2+(y-161.2)*h
    if name=='eyes':
     ny+=select(.09,-.17,-.05,.17)*(abs(x)-4)/2
    P[i]=v(x,ny,z+faceZ(x,ny)-faceZ(x,y))
# Tapered sleeves and glove pattern along the wearer's individual armature.
def limb(A,c,steps=2,n=12):
 stroke(A,c,n,steps,front=(.05,0,1))
def cuff(A,B,c,r1,r2=None,n=12):
 limb([(*A,r1),(*B,r1 if r2==None else r2)],c,1,n)
def lerp(a,b,t):return (1-t)*np.array(a)+t*np.array(b)
def band(a,b,start,end,r,c):
 cuff(lerp(a,b,start),lerp(a,b,end),c,r)
def hand(k,W,tip,back,c,curve=.5,scale=1):
 section('Hands')
 # Local tangent toward the middle finger, dorsal normal and thumb side.
 W=v(*W);u=unit(v(*tip));lat=unit(np.cross(u,back));b=unit(np.cross(lat,u))
 def at(t,x,h,r,d=None):
  return (*(W+(t*u+x*lat+h*b)*scale),r*scale,(d if d!=None else r)*scale)
 stroke([at(-1,0,0,2.56,2.01),at(2.91,0,0,3.51,1.86),at(6.9,0,-.21,3.61,1.42),at(8,0,-.33,3.11,1.26)],c,10,2,b)
 for i in range(4):
  x=(i-1.5)*1.71; L=[5.1,6.51,7.14,6.52][i if k==1 else 3-i];d=curve+(1.5-i)*.09
  stroke([at(6,x,0,1),at(8.41,x*1.01,-.23,.93),at(8+.43*L,x*1.06,-.53-d,.82),at(8+L*(.87-.25*d),x*1.08,-1.1-2.3*d,.78),at(8+L*(1-.64*d),x*1.1,-1.43-3.48*d,.62),at(8+L*(1.08-.79*d),x*1.09,-1.57-3.64*d,.2)],c,7,2,b)
 stroke([at(1,k*1.47,-.6,1.49),at(3.41,k*3,-1.09,1.5),at(5.46,k*4.24,-1.82,1.2),at(7.47,k*4.43,-2.52,1.02),at(8.48,k*4.19,-3.03,.42)],c,7,2,b)
def shell(pattern,scheme,gilt=0,edging=trim,pleat=0,n=32):
 # Variable hem, narrow pleats running along the warp.
 def pleats(p,c,a,t):
  f=1+pleat*cos(a*10+.42*t)*(1-.33*t)
  p[0]*=f;p[2]*=f
  if callable(gilt):p[1]+=gilt(a)*(1-t)**1.6
  return p,c*(.92+.08*cos(a*10+.42*t))
 lathe(pattern,scheme,n,2,pleats,cap=False)
 if edging:
  path=[]
  for a in np.linspace(0,2*pi,n+1):
   y,w,d,*o=pattern[0];x,z=(o+[0,0])[:2]
   path.append(pleats(v(x+w*sin(a),y,z+d*cos(a)),1,a,0)[0])
  line(path,edging,.46,6,1)
def boots(k,x,z,m=1,dx=0):
 # Play stance, hips directly above the root with the lead knee slightly forward.
 def cross(y,w,d,step=0):
  t=max(0,(y-10)/80)
  return (y,m*w,m*d,x+(k*m*8-x)*t+dx*sin(t*pi),z*(1-t)+step)
 def loc(y,shift=0):
  _,_,_,a,b=cross(y,0,0,shift);return (a,y,b)
 section('Riding boots')
 lathe([cross(12,3.3,3.41),cross(30,5.55,5.43),cross(45,5.27,5.3,1.84),cross(51,5.61,6.13,2.39),cross(62,7.03,7.17,1.81),cross(77,8.5,9.2),cross(90,8.63,9.16)],select(ink,white,pine,obsidian),14,2)
 def toe(p,c,a,t):
  p[0]+=k*(p[2]-z)*.25
  return p,c
 for rows,col in [([(0,5,10.7,5.63),(1,5.81,11.43,5.7),(3,5.88,11.5,5.7)],ink), ([(2.8,5.69,11.44,5.69),(5.3,5.51,11.41,5.71),(7.18,5.19,10,5.33),(10,4.77,5.44,.8),(13,4.34,4.6,0)],select(steel,white,leather,dusk))]:
  lathe([(y,m*w,m*d,x,z+m*o) for y,w,d,o in rows],col,14,adjust=toe)
 lathe([cross(10,4.77,5.21),cross(18,4.55,4.91),cross(33,6.61,6.86,.61),cross(41,6.43,6.32,1.94),cross(46,5.94,6.71,2.03)],select(ink,white,leather,dusk),14)
 for y,w,c,h in [(12,5.09,trim,1.21),(16,5.04,ink,2.12),(36,7.02,trim,.91),(42.5,6.83,select(ice,gold,leather,obsidian),4),(45,6.72,trim,1.46),(55,6.91,ink,2.35)]:
  a,y,b=loc(y,1.89 if y>36 else .53)
  ring(y,a,w*m,(w+.48)*m,h,ink if chains and y<44 else c,b)
 def shin(u,y,d):
  a,y,b=loc(y)
  return (a+k*u*m,y,b+d*m)
 if frost or chains:
  section('Greave metal')
  for tri in [[(0,11,5.77),(-4.3,23,5.54),(-5.61,39,6.56),(0,36,8.72),(5.61,39,6.56),(4.3,23,5.54)],[(0,36,8.81),(-6.12,43,7.21),(-6,51,7.53),(0,57.42,9.37),(6,51,7.53),(6.12,43,7.21)]]:
   P=[shin(*p) for p in tri];plate(P,steel if frost else obsidian,3.74*m);line(P+[P[0]],trim if frost else '39314b',.46,6,1)
  if frost:line([shin(0,12,5.71),shin(0,25,10.14),shin(0,36,9.03)],trim,.61)
  if frost:jewel(*shin(0,46,11.74),3.1,jewelCol,trim,1.53)
  lathe([(y,w*m,d*m,x,z+o*m) for y,w,d,o in [(2.9,5.78,6.41,11.51),(5.63,5.51,6.13,11.31),(7.89,4.67,4.74,10.72),(8.21,3.86,3.85,10.22)]],steel if frost else obsidian,12,adjust=toe)
 else:
  for yy in [19,26,33]:
   line([shin(-4,yy-3,3.8),shin(0,yy,6.64),shin(5.45,yy+4,4.66)],trim,.47)
  jewel(*shin(0,42,9.21),2.25,jewelCol,trim)
# Irregular, chipped facets on the veteran's blued iron
iron=ramp('10131e 242e3c 4a5361 182136')
hide=ramp('371e20 854332 b16c45 623024')
fissure=ramp('258afa 69efff d8ffff 49c8ff')
def crack(P,r):
 stroke([(*p,r*(.31+sin(pi*i/(len(P)-1.0)))) for i,p in enumerate(P)],fissure,5,1)
def chest(x,y,z,w,c):
 # angular engraved channels
 for k in (-1,1):
  line([(x,y,z),(x+8*k,y+4,z-.83),(x+w*.88*k,y+8,z-5)],c,.7,6,1)
if frost:
 section('Fringe')
 # The long hair is combed into a loose coil at the crown. Silver at the roots,
 # warmer white on the sweep, glacial blue in the shadow of the coil.
 silverRoot=ramp('394058 767c91 aeb6c3 eae5dc')
 snowHair=ramp('5c657f cdced4 f6f0e4 c7d3de 737c97')
 lightHair=ramp('737995 e2dbd7 fff7e1 c9d9e9 93a5bf')
 lathe([(154,5.7,5.81,0,-5),(159,8.8,7.84,0,-4.06),(164,9.21,8.39,0,-2.84),(169,9.17,9.81,0,-1.31),(173,7.87,8.31,0,-2.08),(175.21,3.36,4.34,0,-3.74)],silverRoot,20,2)
 for j in range(-4,5):
  x=j*1.76; l=abs(j)/4
  lock([(x,166.5+1.91*sin(l*pi)-l,8.72-3.6*l*l,.27,.14),
        (x*1.01-.32,170.52+cos(j)*.51-1.86*l*l,7.48-2.22*l*l,1.81,1.27),
        (x*.95-1.14,174.43-3.37*l*l,.29,2.06,1.91),
        (x*.57-.64,174.61-1.73*l,-8.64,1.86,1.31),
        (x*.25,174.7,-12.81,.38,.45)],lightHair if j%3 else snowHair,(0,1,.35),3,7)
 for k in [-1,1]:
  for j in range(5):
   lock([(k*(6.89+.16*j),168.96-j*1.31,5.14-1.15*j,.31,.34),
         (k*(9.21+j*.16),168-j*1.66,-.41-j*.85,2.34,1.15),
         (k*8.91,170-j*1.46,-7-j*.48,2.56,1.53),
         (k*5.72,173.24-j*.95,-11.84-j*.67,1.86,1.44),
         (k*2.3,175.82,-13.51,.17,.15)],snowHair,(k,0,0),3,7)
  for j in range(3):
   lock([(k*(6.87+j*.57),166,-7.61+j,1.34,1.35),
         (k*(7.48+j*.84),160,-8.21+j*1.1,2.02,1.97),
         (k*(9.87+j*.71),154,-10+j*2,1.74,1.49),
         (k*(10.46+j),151-j*.92,-7+j*3,.92,.79),
         (k*(14.71+j),147-j*1.46,-8.61+j*2,.02,.03)],snowHair)
  lock([(k*7.74,168,5.41,.42,.33),(k*8.31,164,5.21,1.41,.81),(k*8.91,159,4.74,1.03,.89),(k*9.76,155.3,5.74,.43,.21),(k*9.03,153.41,6.51,.02,.02)],lightHair)
  lock([(k*4.38,170,7.93,.16),(k*6.61,168.4,7.32,.64),(k*7.27,166.2,6.74,.42),(k*6.58,163.74,7.71,.01)],snowHair,n=6)
 for j in range(-5,6):
  u=j/5
  lock([(u*7.37,154.11+1.71*u*u,-8.36+2.04*u*u,.51,.41),
        (u*8.64,159.11,-12.86+4.61*u*u,1.51,1.14),
        (u*8.31,165.84,-14.18+3.2*u*u,1.73,1.91),
        (u*5.61,172.13,-15.42+1.73*u*u,1.43,1.16),
        (u*3.23,175.07,-14.71,.17,.11)],snowHair,(0,0,-1),2,6)
 for k in (-1,1):
  for j in range(2):
   lock([(6*k,168.21-j*1.36,5.61,.38),
         (k*8.76,171.31-j,3.86,1.63,1.31),
         (k*8.21,173.15-j*1.56,-3,1.93,2.01),
         (k*5.41,174.53-j*1.12,-9.81,1.56),
         (k*3.6,175.01,-12.23,.18)],lightHair,(k,1,0),3,7)
 # Bound at the base with the same worn leather as the harness.
 for h in [173.71,175.11]:
  ring(h,0,5.62,4.72,1.71,hide,-12.41)
 oval(-.71,179.51,-13.78,6.11,5.56,5.43,silverRoot,15)
 for i in range(10):
  a=i*pi/5;dx=sin(a);dz=cos(a)
  lock([(3.81*dx,175.46,-12.78+3.21*dz,.72,.61),
        (6.14*dx-1.53*dz,178.13,-13.84+5.16*dz,2.19,1.76),
        (5.71*dx-2.68*dz,182.11+.57*sin(i*4),-14.02+4.46*dz,2.26,1.93),
        (2.56*dx-2.71*dz,184.81,-13.61+1.41*dz,1.97,1.16),
        (-1.39*dz,182.95,-13.46+dx,.03,.02)],snowHair if i%3 else lightHair,(dx,.26,dz),3,7)
 lock([(-5,177,-11,.16),(-4.81,178.83,-7.33,1.51),(1.82,180.71,-6.82,1.91),(6.81,182.71,-11,.85),(8.43,180.51,-13,.02)],snowHair)
 # ice-white eyebrow with short broken tips, old crease on the other side
 for i in range(5):
  x=2.51+i*.9;y=163.52+i*.21
  paint([(x,y,.33),(x+.54,y+.54,.19),(x+1.12,y+.68+.17*(i%2),.01)],['80c4e4','f5ffff'],1,.44)
 paint([(3.8,159.44,.02),(5.11,159.71,.11),(6.06,160.21,.014)],'ae6256',-1,.21)
 section('Beard')
 pepper=ramp('7b7785 d1d1d1 f5f4ee c3ccdf')
 salt=ramp('aba5a7 fff7e5 fffcf2 d0dff5')
 for k in [-1,1]:
  lock([(k*8.12,160.18,3.61,.15,.17),(k*7.68,157.2,3.91,1.64,1.67),(5.69*k,154.5,5.63,2.33,1.94),(2.62*k,152.62,7.25,2.01,1.71),(0,152.38,7.45,1.95,1.63)],pepper)
  lock([(0,156.88,8.74,.24,.42),(1.57*k,156.74,8.52,.71,.48),(3.3*k,155.94,8.11,.73,.54),(4.8*k,154.39,7.28,.05,.11)],pepper)
  for j in range(4):
   x=.54+1.32*j;z=8.22-j*.5
   lock([(k*x,155.01+.41*j,z,.18,.25),(k*(x-.07),152.54+.61*j,z,1.47,1.29),(k*(x-.26),149.72+.71*j,z-.61,.09,.09)],salt if (j+k)%3==0 else pepper)
  for j in range(6):
   x=2.2+.93*j
   lock([(x*k,155.37+.42*j,8.29-.49*j,.03),((x-.73)*k,153.44+.48*j,9.24-.55*j,.32),((x-1.37)*k,151.06+.46*j,8.49-.51*j,.018)],pepper if j%3==0 else salt,n=5)
  # Snow-white forked beard, layered over the upper edge of the bear mantle.
  for j in range(5):
   t=j/4;x=k*(.83+7.22*t)
   lock([(x,154.62+t*4.41,8.21-4*t,.84,.64),
         (x*1.17,152.26+t*2.84,13.82-6.79*t,2.54,2.62),
         (x*1.49+.66*sin(j*4),148.6+t*2.46,20.54-4.97*t,3.29,2.76),
         (x*1.23-.56,141+4.31*t,24.41-2.36*t,2.68,2.52),
         (x*.99+1.72*pow(-1,j),130.21+9.44*t+2.16*cos(j*4+k),26.34-3.71*t,.048,.06)],salt if j%2==0 else pepper)
  # Smaller, irregular tufts break up the larger masses at the cheek and chin.
  for j in range(7):
   t=j/6; wave=sin(j*4.17+k);x=(.58+7.39*t)*k
   lock([(x,154.9+t*2,9.71-3.17*t,.16,.17),
         (x*1.23+.41*wave,152.74+t*1.71,15.56-5.61*t,.63,.71),
         (x*1.42-.76*wave,149.41+t*1.76,21.91-4.32*t,1.31,1.64),
         (x*1.23+wave,145.24+t*1.81,25.7-3.91*t,1.16,1.15),
         (x*1.07+.56*wave,140.53+t*3.41,27.23-3.26*t,.61,.71),
         (x*.91-1.3*wave,136.24+5.1*t+wave*2,27.66-3.14*t,.012,.02)],lightHair if j%3 else snowHair,s=2,n=6)
  for j in [0,1]:
   lock([(k*(6.21+j),157,6.01,.04),(k*(10.86+j),153,10,1.49),(k*(13+j),146.71,16.74,1.54),(k*(11+j*2),142,21.42,.75),(k*(12.88+j*1.14),139.4-j*1.41,24,.01)],snowHair,n=6)
  lock([(0,157.01,8.99,.44,.37),(k*2.5,156.91,9.74,1.42,1.41),(k*5.69,155.59,10.61,1.71,1.65),(k*8.64,151.02,15.24,.02,.04)],salt)
  lock([(k*8.33,165.33,4.61,.68,.51),(k*8.71,159.61,4.25,1.41,1.27),(k*8.32,155.11,5.74,1.21,1.31),(k*9.08,152.81,7.58,.08,.06)],pepper)
  section('Portrait')
  paint([(1.71,158.22,.016),(3.44,157.34,.085),(4.89,155.44,.105),(5.02,154.66,.012)],'994f49',k,.175)
  paint([(2.59,159.56,.019),(4.22,159.36,.105),(6.31,160.16,.021)],'a6574b',k,.21)
  paint([(5.91,161.17,.021),(6.96,160.53,.088),(7.63,160.33,.01)],'9d544a',k,.26)
  paint([(.93,163.02,.018),(.72,164.42,.088),(1.29,165.41,.012)],'9a594b',k,.175)
  paint([(1.55,165.38,.011),(2.93,165.71,.065),(5.19,165.84,.008)],'a76d5e',k,.186)
  section('Beard')
 for k in [-1,1]:boots(k,-21.42 if k<0 else 23.46,k*4.15,1.53,k*2.12)
 section('Glacier harness')
 lathe([(83,21.6,14),(95,21.34,14),(106,20.1,14.39),(116,22.11,15.24),(127,26.62,16.51),(137,26,14.67),(143,18.8,11.5),(145,8,7.18)],iron,16,2)
 # The back hides the upper trouser seam while the narrow front sits under the sash.
 section('Lined coat')
 def leather_skirt(i,j):
  a=j*pi/20
  y,w,d=[(68.4,30.3,20.5),(71.31,29.9,20.33),(81,27.91,19.18),(87,26.3,17.95),(93,22.51,15.23)][i]
  f=1+.025*cos(10*a)
  depth=d*(1-.18*max(0,cos(a))**2)
  x,z=w*sin(a)*f,depth*cos(a)*f
  return v(x,y+(2.54*cos(6*a)-2.41*cos(a))*(1-i/4)**2,z),grad(['1c1b2e','3a262f','62392f','563235'],i/4)*(.88+.116*cos(10*a))
 grid(5,40,leather_skirt,True)
 line([leather_skirt(1,j)[0] for j in range(41)],'a86e4c',.41,6,1)
 section('Glacier harness')
 for yy,rr,col in [(94,23,hide),(91,23.51,'bd7951'),(97,23.45,'c0824f'),(101,20.63,steel),(106,21.3,steel),(111,22.34,iron)]:
  ring(yy,0,rr,rr*.688,6 if yy==94 else 1.65,col)
 section('Weathered sash')
 panel([[(-9,94,14.4),(-10.3,72,17.31),(-12,57,16.08)],[(0,94,15.13),(0,74,18.23),(0,52,19.27)],[(9,94,14.4),(10.3,72,17.31),(12,57,16.08)]],azure,leather,ice)
 for k in [-1,1]:
  line([(8*k,91,15),(7*k,66,18.14),(0,59,19.37)],silver,.43)
  for j in range(3):
   yy=88-6*j
   p=[(10*k,yy,14.4),(23*k,yy+1,7.92),(27*k,yy-4,4.22),(14*k,yy-9,14.83)]
   plate(p,iron,3);line(p[2:],silver,.54)
  # chest straps
  stroke([(18.5*k,138,-2,2.38,.72),(15.39*k,124,14.02,2.82,1.29),(11.13*k,111.7,13.91,2.71,.85),(14.08*k,97.11,12.54,2.41,.82)],hide)
  for j in range(4):
   oval(k*(11.83+.51*j),109.3+j*4,15.01,.75,.75,.6,trim,8,4)
  crack([(k*3,97,15),(k*7,102,14.94),(k*6,106,15.01),(k*8.61,109,15.23),(k*3.2,114.4,16.79)],.75)
  crack([(k*6,105,15.04),(k*2.76,106,15.44),(k*1.86,108,15.49)],.44)
 # Broken pack ice on the shins
 for k in [-1,1]:
  x,z=(-20.56,-4.15) if k<0 else (22.71,4.15)
  crack([(x,17,z+14),(x-1.3,24,z+16.1),(x+1.54,26,z+16.1),(x-1.2,31,z+15.13),(x-.53,36,z+14.18)],.59)
if chains:
 for k in [-1,1]:boots(k,-15.4 if k<0 else 17.18,k*-5.32,1.14)
 section('Cuirass')
 lathe([(79,18.2,11.73),(92,18.08,12),(102,15.92,10.11),(111,16.54,11.43),(122,21.5,13.2),(131,22.88,13.44),(139,22.37,11.33),(143,9.17,7.56)],obsidian,18,2)
 shell([(70.3,22.31,14.31),(84,21,13),(96,17.65,12.54)],dusk,lambda a:4*cos(7*a),obsidian,.079)
 for i in range(4):
  y=95+5.22*i
  def grooves(p,c,a,t):
   p[1]-=3.41*max(0,cos(a))**6
   return p,c
  ring(y,0,17.54+i*.43,12.52+i*.26,5,obsidian,adj=grooves)
  ring(y+.44,0,17.78+i*.43,12.94+i*.26,.64,obsidian,adj=grooves)
 for k in (-1,1):
  P=[(0,137,13),(19*k,141,7),(23*k,133,5),(20.56*k,118,8),(0,107.67,14.31)]
  plate(P,ramp('181a2a 363455 262337'),6.71)
  line(P[2:],trim,.42,5,1)
 ring(93,0,19.86,13.88,6.18,ink)
 diamond(0,93,15.2,3.76,3.27,1.51,trim)
 panel([[(-6,93,13),(-9,75,15.11),(-9,52,15.4)],[(0,93,14.08),(-2,74,16.2),(-1,42,16.71)],[(6,93,13),(7,72,15),(6,56,14.78)]],ramp('17172b 231a37 3e235a'),None,None)
 section('Shattered gorget')
 lathe([(132,21,13.1),(138,18.41,12.89),(144,13.67,10),(149,10,8)],dusk,14)
 # Cursed tracks beneath the eyes
 section('Portrait')
 for k in [-1,1]:
  paint([(3.91,160.19,.21),(4.01,159,.31),(3.65,157.86,.08),(4.06,156.51,.014)],['592e8b','9766bb','d4bbfe'],k,.24)
  paint([(5.61,160.42,.28),(5.5,159.25,.13),(5.87,157.96,.02)],'64448b',k,.16)
if plague:
 brass=trim; acid=ramp('956419 ebbe09 ffff3c ffffad')
 waxed=ramp('0c2733 104133 287859 368562 164f46')
 leafcloth=ramp('28554b 599f57 98bd60 477944')
 wetEdge=ramp('102534 263831 496e3f 749759')
 lining=ramp('211424 3f2343 240e32')
 section('Undercloak')
 lathe([(62,21,14),(85,22.1,14.2),(114,23,14),(129,21,13),(141,12.2,10)],lining,18)
 # Hood mouth represented by a recessed dark void with absolutely no features underneath.
 section('Mask')
 oval(0,157.9,1.76,12.59,15.54,10.36,'110d22',16,10)
 lathe([(148,3.82,3.33,0,8.9),(153,8.36,5.73,0,8),(159,10.68,7.34,0,7.45),(164.4,10.33,7.05,0,7.33),(168.44,6.72,4.7,0,7.42)],['82634c','f1d99a','fff6ca','d2ac74'],18)
 section('Hood')
 # Two shaped layers, a deep indigo lining and a folded, gold-stitched brim.
 def hood(i,j):
  x,y,z,cy,rise=[(14.4,18.55,13.4,157,3.21),(16.2,19.26,12.14,157.63,3.11),(18.01,21.12,8.51,157.78,2.34),(18.76,21.63,2.5,157.82,1.46),(18.38,20.55,-9.44,157.14,1.4),(14.25,16.29,-16,156.32,1.51),(7.98,9.78,-22,153.93,1.37),(.34,.55,-27.67,149.24,.1)][i]
  t=j*2*pi/32
  return v(x*sin(t),cy+y*cos(t)+rise*max(0.,cos(t))**22,z+3.41*cos(t)),grad(['143638','2d7356','51a470','3b7854','214342'],i/7)*(.88+.19*cos(6*t))
 grid(8,32,hood,True)
 for i in [0,1,2]:line([hood(i,j)[0] for j in range(33)],brass if i!=1 else lining,.44 if i!=1 else .91,6,1)
 for k in [-1,1]:
  line([hood(i,3*k)[0] for i in range(8)],lining,.57)
  for j in range(3):
   x,y,z=hood(1,k*(1.5+j))[0]
   diamond(x,y,z+.94,1.21,1.62,.81,brass)
 jewel(0,178.1,16.56,3,acid,brass)
 # A gaitered undercoat and baggy trousers show only through the open front.
 shell([(56,25,18),(70,23,16),(96,21,15),(115,23.46,15.61),(133,18.1,12.91)],
       ramp('161326 472340 532744 2a2033'),lambda a:4*sin(5*a)+6*cos(a),brass,.055,36)
 for k in [-1,1]:
  for j in range(3):
   y=110-15.6*j
   line([(k*1.14,y-2,16.71),(k*6,y,15.51),(k*16,y+7.51,11.23)],'8e6950',.39)
 section('Warren rain poncho')
 # The edge is drawn back at the waist (gloves and vials), then hangs free.
 # The outward angle of the front seam eases as the cloth gets wider.
 levels=[(10.91,65.2,37.1,.405,-2.6),(15.9,63.7,36.3,.42,-2.41),
         (19.71,62.8,35.6,.434,-2.1),(41.8,56.2,31.6,.453,-1.61),
         (71,47.14,26.88,.47,-.77),(91,39.6,24.6,.495,-.51),
         (104,35.9,22.82,.433,-.43),(116,33.74,21.71,.22,0),
         (125,31.6,19.3,.011,.32),(134,25.4,16.91,.002,0),(139,18.36,14.51,0,0)]
 n=86
 def cape(i,j):
  y,w,d,split,back=levels[i]
  t=j/n; a=split+(2*pi-2*split)*t
  ends=min(j,n-j)
  h=1-i/(len(levels)-1)
  edge=exp(-.38*ends)
  f=sin(14*a+1.8*h+1.31*sin(3*a))+.53*cos(19*a-1.83*h)
  f*=.31+.69*sin(min(1,ends/3)*pi*.5)
  fold=(1+(.055+.016*h)*f)*np.interp(i,[0,4,5,7,10],[1,1,.939,.876,.86])
  # Irregular tear line with higher sides. Leave clearance above the soles.
  rough=2.7*sin(a*8)+3.53*cos(a*5)+2.13*sin(25*a+.71)+2*sin(42*a)
  y+=(rough+3.1*abs(sin(a))+4.7*edge)*h**3.3+2.91*sin(2*a-.94)*h
  p=v(w*sin(a)*fold,y,back+d*cos(a)*fold-3.4*edge)
  c=grad(waxed,i/10)*(.86+.34*f+.098*sin(a*48))
  # Second dyed band and softly fading spores under the shoulder flap.
  if i in (2,3):c=mix(c,'719849',(.43 if i==2 else .13)*(.85+.25*cos(13*a)))
  c=mix(c,'80b449',.44*exp(-((ends-1)/1.12)**2))
  if i<2:c=mix(c,'241731',.82 if i==0 else .46)
  return p,c
 grid(len(levels),n+1,cape)
 # Turned purple underside, sewn along the same edge.
 for side in [-1,1]:
  def edge(i,j):
   x,y,z=cape(i,0 if side==1 else n)[0]
   return v(x+side*j*(2.11 if i<8 else .53),y,z+j*2.6-.84*j*j),grad(lining,j*.5)
  grid(len(levels),3,edge)
  for idx,c,r in [(0,brass,.61),(2,ramp('788048 b3cf69 65834e'),.51)]:
   line([edge(i,idx)[0] for i in range(len(levels))],c,r,6,1)
  for j in [3,5,8,12,17,21,28,36]:
   jj=j if side==1 else n-j
   x,y,z=cape(2,jj)[0]
   # Small spores collect up from the hem, like the plume of Swarm.
   for m in range(3 if j%2 else 1):
    pos=lerp(cape(2,jj)[0],cape(3,jj)[0],.03+.23*m)
    pos+=unit(v(x,0,z))*.57
    oval(*pos,1.07-.21*m,1.26-.29*m,1-.2*m,'c5d966' if m==0 else '92bc73',6,3)
 for i,c,r in [(0,brass,.47),(1,lining,1.21),(2,brass,.46)]:
  line([cape(i,j)[0] for j in range(n+1)],c,r,5,1)
 # A separate waxed rain flap sheds water off the hood and over the shoulder seam.
 section('Rain flap')
 def rain(i,j):
  t=j/72;a=.248+(2*pi-.496)*t
  w,h,d=[(44.15,94,29.56),(43.71,96,29.13),(41.4,103.1,27.11),(36.31,116.5,24.81),(31.41,127.4,21.32),(23.9,135.21,17.3)][i]
  f=sin(11*a-.12*i+.43*sin(4*a))
  fr=1+f*.047
  rag=5.36*sin(6*a+.53)+1.37*sin(13*a)-2.62*cos(a)
  h+=rag*max(0,1-i/5)**2+1.4*sin(a)
  h+=max(cos(a),0)**6*[12,12,10,5,1,0][i]
  p=v(w*sin(a)*fr,h,d*cos(a)*fr+.74*cos(a))
  c=grad(leafcloth,i/5)*(.83+.25*f+.043*sin(36*a))
  return p,c
 grid(6,73,rain)
 for i,c,r in [(0,wetEdge,.92),(1,'d1be63',.43)]:
  line([rain(i,j)[0] for j in range(73)],c,r,6,1)
 for j in (0,72):
  line([rain(i,j)[0] for i in range(6)],brass,.61,6,1)
 # Tiny pairs of brass mending stitches on the storm flap.
 for j in [6,13,21,31,41,50,57,66]:
  for off in [0,.56]:
   row=[lerp(rain(i,j)[0],rain(i,j+1)[0],off) for i in [1,2]]
   line([lerp(*row,.1),lerp(*row,.73)],'e4ce83',.39,5,1)
 section('Storm cowl')
 for i in range(3):
  def folds(p,c,a,t):
   p[1]+=-9.51*max(0,cos(a))**3+2.48*sin(a*3-.78*i)
   return p,c
  ring(132+i*5.76,0,36.7-i*6.71,26.76-i*4.11,11.03,wetEdge if i==0 else waxed if i==2 else lining,adj=folds)
  ring(129+i*5.76,0,36.86-i*6.71,26.91-i*4.11,.82,brass if i==0 else waxed,adj=folds)
 section('Trellis')
 for x,y in [(-3.56,118),(3.56,118),(0,123.77)]:
  gemcircle(x,y,27.39,3.94,acid,brass)
if holy:
 cream=ramp('c5acaf f5deb7 fff6dc fffff5')
 teal=ramp('073952 016f83 0da4a3 0c6468')
 section('Ivory tresses')
 lathe([(152.43,8,5,0,-6),(157,10.47,7.56,0,-4.15),(165,11.76,9.86,0,-2.54),(170,10.39,10.44,0,-.82),(175,7.36,7.36,0,-1),(177,2.16,3.15,0,-1.41)],hair,18,2)
 for k in [-1,1]:
  for j in range(3):
   lock([(k*.67,173.17+j,6.33-j,1.1,1.21),(k*4.44,172.21+j,8.72-j,2.51,1.99),(k*(9+j*.61),167+j,5.62-j,2.97,2.14),(k*10.14,163.79+j*2.1,2.44-j*.74,1.61,1.5),(k*8.43,163.11+j*2.53,1.67,0,0)],hair[::-1])
  # Loop earrings and sun paint on the cheeks
  section('Face metal')
  rim(k*9.87,154.71,4.28,1.63,3.38,.28,gold,n=13)
  jewel(k*9.87,151.6,4.5,1.36,opal,gold)
  for n in [0,1,2]:
   x=k*(4.47+1.07*n);y=159.24-.23*n
   diamond(x,y,faceZ(x,y)+.21,.23,.41,.14,gleam)
  section('Ivory tresses')
 section('Face metal')
 jewel(0,166,9.31,1.68,sunset,gold)
 for k in [-1,1]:
  line([(0,165.95,9.71),(4*k,167.74,9.36),(9*k,168.85,6.31),(11.3*k,167.78,1.41)],gold,.38)
  leaf((1.32*k,165.8,9.44),(6.34*k,167.23,8.82),.45,gold)
 section('Sun collar')
 for y,r,h,c in [(144,7.44,1.94,gold),(142,9.47,1.56,teal),(140,12.61,2.53,gold)]:ring(y,0,r,r*.85,h,c)
 for k in [-1,1]:
  for i in range(5):
   a=(i+.46)*.3
   leaf((k*12*sin(a),140,10*cos(a)),(k*19*sin(a),126+i*1.79,14.74*cos(a)),2.14,gold,k*1.31)
 jewel(0,131.82,13.45,3.34,sunset,gold,1.94)
 section('Chased gold waist')
 lathe([(96,15.53,10.92),(103,13.86,10.41),(112,13.07,9.51),(117,14.73,10.81)],gold,24)
 for y,w,h,c in [(97,16,1.42,gold),(105,14.25,4.31,teal),(114,14.39,1.6,gold)]:ring(y,0,w,w*.74,h,c)
 jewel(0,104,11.3,5.21,opal,gold)
 for k in [-1,1]:
  leaf((0,98,12.42),(k*13,115.53,6),1.52,gold,k*3.22)
  line([(0,103.26,12),(k*10,96,12.47),(k*16.93,92,5.41),(k*15.13,97,1.21)],gold,.43)
# Cloak-spirits use thin joints, a large clear palm and five distinct, curling tips.
def wraith(k,root,elbow,wrist,scale,angle):
 section('Wraiths')
 W=v(*wrist);u=v(k*sin(angle),cos(angle),0);d=v(k*cos(angle),-sin(angle),0)
 silk=ramp('251235 5b1e96 8a34dd c175ff')
 veins=ramp('5b23b1 a857ef fdbeff')
 stroke([(*root,5*scale,2.3),(*elbow,4.33*scale,2.75),(*W,2.7*scale,2.03)],silk,9,4,facet=.3)
 for i in [-1,1]:
  stroke([(*(np.array(root)+v(0,1,1)),scale),(*(np.array(elbow)+d*i*6*scale+v(0,0,1)),1.4*scale),(*(W+u*scale+d*i*1.4*scale),.09)],veins,6)
 def pt(x,y,z,r,t=None):
  return (*(W+scale*(u*y+d*x+v(0,0,z))),r*scale,scale*(t or r))
 stroke([pt(0,-1,0,2.57,1.67),pt(0,3,0,3.67,1.71),pt(0,6,0,4.36,1.41),pt(0,8,0,3.44,1.23)],silk[2:],10)
 for i,(x,ex,ey) in enumerate([(-3,-6.2,15),(-1,-1.64,18),(1,3.16,17),(3,7.12,14.68)]):
  stroke([pt(x,6.3,0,1.12),pt((ex+x)*.51,10,0,1.04),pt(ex,ey-1.78,1.32,.76),pt(ex-.81,ey,4.21,.31),pt(ex-1.19,ey-.21,6,.017)],veins,7,2)
 stroke([pt(-2,1,0,1.56),pt(-4.3,3.14,.71,1.46),pt(-7.3,7,1.92,.89),pt(-7,9,3.76,.03)],veins,7,2)
 diamond(*(W+u*4.7*scale+v(0,0,1.65*scale)),.81*scale,2.19*scale,.49*scale,'ffdbff')
def ragCape(k):
 # Scalloped negative space between the shreds.
 for j in range(5):
  ends=[91,78,87,72,82] if k==1 else [77,92,73,82,94]
  y=ends[j]
  x=k*(6.9*j)
  panel([[(x*.72,137,-9),(x,113,-15),(x*1.39,92,-18),(x*1.6-6,y,-22)],
         [(x*.72+k*3.4,139,-8),(x+5*k,119,-17),(x*1.44+5*k,97,-19),(x*1.64+3*k,y+10,-23)],
         [(x*.72+k*7.24,135,-5),(x+10*k,115,-14),(x*1.47+10*k,99,-17),(x*1.6+10*k,y+4,-22)]],ramp('130f1c 191326 211730 493165'),None,None,2)
# A mushroom cap is built as a turned bell with a separate gill skirt and freckles.
def fungus(x,y,z,r,tilt):
 section('Sulphur caps')
 def place(p,c,a,t):
  p[1]+=tilt*(p[0]-x);return p,c
 lathe([(y-r*1.92,r*.57,r*.54,x+5,z),(y-r*.2,r*.27,r*.27,x,z),(y+r*.2,r*.4,r*.3,x,z)],['805128','e9cd88','fff8bf'],9)
 lathe([(y-r*.06,r*.24,r*.24,x,z),(y,r,r,x,z),(y+.15*r,r*1.037,r*1.037,x,z),(y+.58*r,r*.76,r*.76,x,z),(y+.75*r,r*.32,r*.32,x,z)],['502431','885735','ffce19','e8de13','ffee54'],12,adjust=place)
 # Dark ochre turned rim under the lemon cap.
 path=[]
 for i in range(19):
  t=i*pi/9;dx=r*sin(t)
  path.append((x+dx,y+.028*r+tilt*dx,z+r*cos(t)))
 line(path,'90602c',r*.061,5,1)
 for i in range(5):
  a=i*2*pi/5+.41;dx=r*.75*sin(a)
  oval(x+dx,y+.53*r+tilt*dx,z+r*.75*cos(a),r*.14,r*.09,r*.14,'fffaca',6,4)
def fists(k,start,end):
 # Form the mitten-sized base and overlap four plated knuckles and a curled thumb.
 section('Iron gauntlets')
 A=v(*start);B=v(*end);delta=B-A
 glove=iron if frost else obsidian
 u=unit(delta);d=unit(np.cross(u,(0,0,1)));o=unit(np.cross(d,u))
 def pt(x,y,z):return B+d*x+u*y+o*z
 stroke([(*A,6.62),(*lerp(A,B,.14),10.83,9.72),(*lerp(A,B,.51),9.76,8.53),(*B,7.87,7.22)],glove,10,1)
 for t,r,col,h in [(.08,11.36,steel,.085),(.185,11.17,ice,.041),(.72,9.58,hide,.092),(.87,8.97,steel,.081),(.966,8.16,ice,.037)]:band(A,B,t,t+h,r,col)
 stroke([(*pt(0,-2,0),6.37,6.15),(*pt(0,6,0),8.41,6.63),(*pt(0,11,0),7.68,5.69)],glove,9,1)
 for j in range(4):
  x=(j-1.5)*3.72
  lock([(*pt(x,3,3),2.66,3.62),(*pt(x,10,3),2.21,3.73),(*pt(x,13,.46),2.16,2.61),(*pt(x,10,-3),1.63,2.09)],ramp('131626 536175 303647 171827'),s=2,n=7)
  line([pt(x-1.37,9,6.53),pt(x,8,6.99),pt(x+1.43,9,6.51)],fissure,.38,5,1)
 stroke([(*pt(6.72*k,1,1),3.31),(*pt(8.3*k,6,1.67),3.11),(*pt(6.66*k,10,-2.21),2.33)],iron,8,2)
 # Squared knuckle box
 for a in [-1,1]:
  square=[pt(0,1.7,7),pt(6.89*a,2.17,5.51),pt(7.22*a,9.31,7.11),pt(5.83*a,11.15,7.27),pt(0,10.92,7.67)]
  plate(square,steel,1.04)
  line(square[1:],iron,.61,6,1)
  crack([pt(4.53*a,2.1,6.73),pt(2.26*a,5.18,8.11),pt(3.68*a,7.63,8.34),pt(2.11*a,10.99,7.81)],.39)
 at=lambda t,x,z:lerp(A,B,t)+d*x+o*z
 for j in [-1,1]:
  poly=[at(.15,.1,10.07),at(.062,j*7,7.49),at(.46,j*7.38,6.28),at(.84,j*4,7.42),at(.96,.15,8.37)]
  plate(poly,glove,1.01)
  line(poly[:3],steel,.64)
  crack([at(.35,0,10.53),at(.49,j*3.81,9.74),at(.67,j*3.11,9.04),at(.73,j*7.5,7.31)],.71)
 crack([at(.16,1,10.91),at(.39,-.3,10.41),at(.61,1.31,9.84),at(.78,-1.37,9.85),at(.94,0,9.14)],.84)
def winterFur(colors,frosting):
 section('Winter fur')
 # Two offset rings of tapering sheaves overlap a low, domed neck piece.
 lathe([(124,27.33,15.56),(129,36.52,18.4),(138,37.73,17.05),(145,26.34,14.54),(148,11.51,10.15),(146.79,7.8,7.3)],colors,24,2)
 for tier in range(2):
  for i in range(34):
   a=(i+tier*.47)*pi/17; x=sin(a);z=cos(a);drop=cos(3*i+1.71*tier)*2.46
   def at(h,f,shift,w,r):return (x*f*39+z*shift,h,z*f*19.81-x*shift,w,r)
   profiles=[at(145.32-tier*4.32, .56+.22*tier,0,2.46,1.49),at(142-tier*8+drop*.61,.83+.16*tier,1.26,5.41,3.56),at(137-tier*9+drop,.955+.083*tier,-.43,3.46,2.51),at(134.1-tier*11.72+1.48*drop,1.02+.073*tier,-2+1.94*sin(4*a),.04,.04)]
   lock(profiles,colors if i%3 else frosting,(x,0,z),2,6)
def patch(k,P,w,c):
 for i in range(2):
  path=[(k*(p[0]+i*w),p[1],p[2]) for p in P]
  line(path,c,.47)
def spectralArm(k,elbow,wrist,closed=False):
 section('Revenant armor')
 shoulder=v(k*21,133,0);e=v(*elbow);w=v(*wrist);u=unit(w-e)
 limb([(*shoulder,8.07),(*lerp(shoulder,e,.47),6.31),(*e,4.96)],dusk)
 for t in [.35,.53,.68,.88]:
  band(shoulder,e,t,t+.091,8.37-t*2.47,ink)
 limb([(*e,5.21),(*lerp(e,w,.26),6.31),(*w,3.98)],obsidian)
 for t,c in [(.16,obsidian),(.91,trim)]:
  band(e,w,t,t+.066,7.52-t*2.96,c)
 hand(k,w,(.53*k,-.83,.43),(.66*k,-.11,-1),obsidian,.83 if closed else .11,1.27)
 if closed:oval(*list(w+u*6.41),4.62,4.47,4.44,obsidian,10,6)
def bell(k,top,tip,anchor,lower,outer,inner):
 # Bell opens onto a contrast lining sewn in an ellipse below the wrist.
 section('Bell sleeves')
 shoulder=v(*top);wrist=v(*tip);floor=v(*lower);e=v(*anchor)
 def hem(t,k):
  return (wrist+floor)/2+(wrist-floor)*cos(t)/2+v(2.17*k*sin(t),0,13.93*sin(t))
 def bell_profile(j):
  t=2*pi*j/32
  w=sin(t);cs=cos(t);outside=hem(t,k)
  P=[shoulder+v(6.11*k*cs,3*cs,6.58*w),
     e+v(8*k*cs,9*cs,10.03*w),
     lerp(e,outside,.57)+v(-2.41*k,-5,2.53*w),outside]
  return samples(P,3)
 points=[bell_profile(j) for j in range(32)]
 def sheet(i,j):
  t=2*pi*j/32;v0=i/9
  fold=sin(8*t+.86*v0)+.25*cos(13*t-.63*v0)
  x,y,z=points[j%32][i]
  d=sin(pi*v0)*fold
  # Vertical folds gather at the gold cuff and open out into the heavy hem.
  return v(x+k*.42*d,y-1.73*d-1.24*sin(pi*v0),z+1.23*d*sin(t)),grad(outer,v0)*(.907+.139*fold)
 grid(10,32,sheet,True,k>0)
 def inside(i,j):
  p,c=sheet(i+3,j)
  return lerp(p,e,.042 if i!=6 else .002),grad(inner,i/6)
 grid(7,32,inside,True,k<0)
 for i in (7,9):
  line([sheet(i,j)[0] for j in range(33)],gold,.91 if i==9 else .39,6,1)
 for j in [0,5,11,16,21,27]:
  line([sheet(i,j)[0] for i in range(10)],gold,.45,5,1)
 for j in [4,8,12,16,20,24,28]:
  x,y,z=sheet(9,j)[0]
  jewel(x,y,z,1.73,opal,gold)
 section('Veins')
 def oncloth(q,h):
  h=min(8.999,h*3);t=q%32;j=int(t);f=t-j;i=int(h);g=h-i
  u=sheet(i,j)[0];p=sheet(i,j+1)[0];d=sheet(i+1,j)[0];b=sheet(i+1,j+1)[0]
  if g<=f:base=u*(1-f)+p*(f-g)+b*g
  else:base=u*(1-g)+d*(g-f)+b*f
  # The crimson lines sit just beneath the fabric on its lining, with a faint echo on the surface
  return base+v(0,0,.135 if q<16 else -.135)
 for side in [1,-1]:
  for b in range(3):
   a=4.23+b*3.44
   for path,r in [([(a,2.97),(a-.82,2.66),(a+.62,2.41),(a-.72,1.98),(a,1.45),(a+.11,1)],.328),
                  ([(a+.62,2.41),(a+1.68,2.28),(a+1.84,2.04),(a+2.69,1.86)],.18),
                  ([(a-.72,1.98),(a-1.93,1.81),(a-1.33,1.46)],.179)]:
    pts=samples(path,5)
    stroke([(*oncloth(q if side==1 else 32-q,h),r*(1.37-.96*i/len(pts))) for i,(q,h) in enumerate(pts)],['bd0a27','9c0017','74001a'],5,1)
 section('Bell sleeves')
if frost:
 winterFur(ramp('16101b 261e2b 4a3943 342f41 23adf7'),ramp('141321 342e3d 394b67 4ad4ff'))
 section('Ruff')
 lathe([(140.11,22.64,12.81),(144,22.38,12.01),(148.11,14.72,10.55),(149.66,7.8,7.14)],ramp('181523 312937 423647 252030'),18)
 for i in range(27):
  a=2*pi*i/27
  lock([(11*sin(a),147.83,9.31*cos(a),2.17,2.53),(18*sin(a),146,12.54*cos(a),3.46,2.18),(22.83*sin(a+.15),143+cos(i*4.21)*2,14.12*cos(a+.15),.03,.01)],ramp('231c28 514459 457f9e'),(sin(a),0,cos(a)),s=2,n=5)
 section('Ice rime')
 for i in range(21):
  a=pi*(i+.5)/10.5; x=39.98*sin(a);z=20.71*cos(a);y=127+cos(i*8)*2
  stroke([(x,y+3,z,1.65),(x+.36,y-.75,z+.6,1.23),(x+.91,y-4.4-1.52*(i%3),z+.75,.05)],['e1fafc','87e4f6','328bcf'],5,1)
 for k in (-1,1):
  elbow=v(k*44.5,99.4,3.52);wrist=v(k*45.11,75.01,14.51)
  section('Quilted wool sleeves')
  a=v(k*28.71,136,0)
  wool=ramp('27304b 303c61 526785 313c59 14192f')
  limb([(*a,13.2),(k*35.35,127,-1,14.34),(k*39.67,117.14,.5,13.46),(k*42.46,108.4,2.18,11.74),(*elbow,9.78)],wool)
  # Outer deltoid, triceps, biceps
  lock([(k*33,135,4,8.74,6.61),(k*38.48,123.62,6.1,11.76,9.47),(k*40.57,114.21,8.71,10.72,8.41),(k*44.16,103.32,5.31,6.21,6.01)],wool)
  oval(k*42.83,118.31,-3.31,11.3,14.2,9.13,wool,14)
  for y,r,h,c in [(124,14.65,4.11,ink),(106,12.91,3.34,hide),(104.11,12.87,1.21,'b57e54')]:
   ring(y,(38.71 if y>110 else 43.2)*k,r,r+1.71,h,c,2.12)
  for j in range(3):
   c=hide if j==0 else ramp('182036 253653 526180')
   stroke([(k*52.45,120-j*3,5.11,.1),(k*50.19,118-j*3,12.33,.84),
           (k*43.38,115.43-j*3,17.01,1.08),(k*34.87,115-j*3,15.63,.93),
           (k*30.17,118-j*3,8.87,.12)],c,6,2)
  for j in range(4):
   x=k*(37.81+j*2.44)
   line([(x,115.62+.12*j,17.6),(x+k*.7,113.81+.17*j,17.91)],'a89d85',.16,4,1)
  fists(k,elbow,wrist)
 section('Frost insignia')
 gemcircle(0,94,16.22,5.94,iron,silver)
 rim(0,94,18.77,4.74,4.74,.31,trim,n=12)
 sun(0,94,20.39,4.67,fissure)
 for i in range(6):
  d=v(sin(i*pi/3),cos(i*pi/3),0);t=v(d[1],-d[0],0)
  for j in (-1,1):line([v(0,94,20.49)+d*2.38,v(0,94,20.49)+d*3.39+t*1.13*j],fissure,.24)
 section('Weathered sash')
 for k in (-1,1):
  stroke([(13.34*k,136.11,-14.12,3.41,1.31),(16*k,121,-13.11,3,1.41),(14.32*k,106,-11,2.91,1.21),(11.31*k,94,-14,2.61,1.51)],hide)
  for i in range(4):
   oval(k*(5.66+3.73*i),94,16-i*1.55,.76,.76,.65,silver,7,4)
 for name,(P,C,F) in groups.items():
  A=np.array(P)
  if name in ['Portrait','eyes','Brows','Beard','Fringe']:
   A[:,[0,2]]*=1.23; A[:,1]=154+(A[:,1]-154)*1.18
  if name in ['Winter fur','Ice rime','Ruff']:
   A[:,0]*=1.22;A[:,2]*=1.28
   A[:,1]+=5.3-12.61*(np.abs(A[:,0])/51)**2.34
   A[:,1]-=7.5*np.exp(-(A[:,0]/18)**2)*np.clip(A[:,2]/9,0,1)
  if name in ['Glacier harness','Weathered sash','Frost insignia']:
   gain=np.interp(A[:,1],[65,85,99,115,128,145],[1.09,1.06,1.08,1.38,1.53,1.23])
   A[:,0]*=gain;A[:,2]*=gain
  if name=='Riding boots':
   A[:,0]*=1-.21*np.clip((A[:,1]-64)/23,0,1)
  if name=='Lined coat':
   A[:,0]*=1.05
  if name=='Weathered sash':
   t=np.clip((93-A[:,1])/39,0,1)*np.clip(1.3-abs(A[:,0])*.044,0,1)
   A[:,0]-=t*t*4.86
   A[:,2]+=t*(2.43+1.81*np.cos(A[:,0]*.43))
   A[:,2]+=np.clip((92-A[:,1])/5,0,1)*np.clip((A[:,1]-58)/8,0,1)*np.clip(A[:,2]/8,0,1)*(2.13+2*np.clip(abs(A[:,0])/10,0,1))
  if name=='Iron gauntlets':
   A[:,0]=np.sign(A[:,0])*(44.89+1.34*(np.abs(A[:,0])-44.89))
   A[:,2]=9+1.26*(A[:,2]-9)
   A[:,1]=100+1.14*(A[:,1]-100)
   bend=np.clip((102-A[:,1])/51,0,1)
   A[:,0]-=np.sign(A[:,0])*3.1*bend
   A[:,2]+=3.71*bend
  if name=='Portrait':
   s=np.clip((153-A[:,1])/7,0,1.0)
   A[:,0]*=1+.47*s;A[:,2]*=1+.41*s
  A[:,1]*=.946; A[:,0]*=1.036
  P[:]=list(A)
if chains:
 section('Hair')
 lathe([(148,6,4,0,-6),(155,9,6.5,0,-5),(166,10.23,9.1,0,-1.96),(170,9,9,0,-.52),(174,6.42,6),(176.2,2,2)],hair,18,2)
 for j in range(9):
  a=(j-4)*.39
  x=sin(a)*6;z=-cos(a)*7
  lock([(x*.62,171.34,z*.78,2.03,1.62),(x,164,z-1.2,3.15,1.98),(x*1.2,155.38,z-2.31,2.86,2.38),(x*1.47+3,151+2*cos(j*3.12),z-5.41,1.58,1.38),(x*1.42,150.52+2.23*cos(j),z-5.2,.027,.02)],hair,(0,0,-1))
 for k in (-1,1):
  lock([(k*.63,174.03,1,1.41,1.61),(k*6.67,171,6.61,3.31,2.21),(k*9.03,164,4.95,2.51,1.72),(k*10.17,157.91,4.03,1.31,1.03),(k*13,160.01,1,.08,.05)],hair)
 for j in range(3):
  lock([(-3+j,174.45,-1,1.24,1.22),(-1+j*1.57,172.31,6.7,2.36,1.82),(1.36+j*2.21,168.46,9-j*.42,2.23,1.21),(2+j*2.33,164.63+j*.93,9.46-j*.78,1.11,1.01),(1+j*3.94,161.17+j*.46,9.56-j*1.52,.06,.03)],hair)
 lock([(-.61,174.51,3,.98,.76),(-4.62,170.07,7,2.47,1.66),(-7.37,164.39,7.63,1.61,1.14),(-9.67,158.58,6.6,.05,.04)],hair)
 for name in ['Portrait','eyes','Hair','Brows']:
  A=np.array(groups[name][0]);x,y,z=A.T
  a=.241*np.clip((y-148)/6,0,1)
  y[:],z[:]=155+(y-155)*np.cos(a)-z*np.sin(a),z*np.cos(a)+(y-155)*np.sin(a)
  groups[name][0][:]=list(A)
 for k in [-1,1]:
  # The reaper robe covers the old short mantle.
  spectralArm(k,(28.91*k,106,1.5),(35.11*k,84.5,15.71))
 section('Shattered bastion')
 for i in range(3):
  x=-28+i*1.51;y=121.32+i*7.21;r=13.1+i*1.21
  lathe([(y,r-1,r-1,x),(y+2,r,r,x),(y+7,r-1,r-1,x),(y+11,r-5,r-6,x)],obsidian,8)
  ring(y+1,x,r,r,1.21,trim if i==1 else ink)
 for x,y,z,w,h in [(-31,143,2,10,19),(-38,137,5,7,17),(-26,137,10,6,10)]:
  stroke([(x+3,y-9,z,w*.8),(x,y,z,w),(x-4,y+h*.4,z,.75*w),(x-7,y+h,z,.03)],ramp('291833 74409c d8a8ff fff7ff'),6,1,facet=.51)
 lathe([(127,13.21,14.1,-28),(132.34,15.11,16.5,-28),(137,14.76,16.33,-28),(139.38,12.2,13.86,-28)],obsidian,10)
 lathe([(127,9,10,22),(130,10.83,10.92,22),(138,9,8,22),(142,3,3,22)],obsidian,10)
 ring(130,22,10.96,11.4,1.64,trim)
 jewel(0,132,15.24,3.18,amethyst,trim)
 for k in (-1,1):
  wraith(k,(15*k,116,-11),(47*k,120-5*k,-12),(54*k,138.57+9*k,-8),1.23,-.22)
 section('Surviving heraldry')
 tarnish=ramp('402842 7b3b5a 924353 5b2c40')
 panel([[(21,135,10),(7,122,18.69),(-4,109.61,16.14),(-17,97,11.74)],
        [(21,130,11.54),(10,118,19.23),(-1.61,106.52,16.55),(-15,94,12)],
        [(20,125,12.21),(13,113,16.26),(1.64,103,16),(-13,91,13.42)]],tarnish,trim)
 panel([[(-12,97,14),(-15,83,15.4),(-18,63,16)], [(-15,96,14),(-18,86,14.2),(-20,69,15.2)],[(-18,96,12),(-22,79,13),(-27,61,12)]],tarnish)


if plague:
 for k in [-1,1]:boots(k,-14 if k<0 else 16.6,k*-4.03,1.02)
 section('Mask')
 bone=ramp('bd814b fff4cd ffe7a5 d28349')
 # curved ivory beak with a hinged lower lip
 stroke([(0,158.27,10,7.71,6.5),(0,156.43,16,6.75,6.73),(0,153,23,5.27,5.33),(0,148.12,28.15,3.88,3.53),(0,143.83,30.2,2.21,2.23),(.48,142.11,30.58,1.71,1.48)],bone,11,3,(1,0,0))
 for k in (-1,1):
  line([(7.1*k,155.27,12.1),(6.7*k,154.52,16.41),(5.23*k,151.11,23.8),(3.45*k,147.5,28.92),(1.81*k,142.52,30.42)],brass,.38)
  for i in range(3):
   oval(k*(5.92-i*.39),157.42-i*1.34,18.18+i*2,.53,.61,.53,'58352c',7,4)
  # Small brass repair bands disappear into the ivory on both sides.
  for j in range(2):
   line([(k*(4.17-j*.72),151.42-j*2.13,27.59+j*2.2),(k*(3.12-j*.44),152.61-j*2.13,28.23+j*2.02),(k*(1.32-j*.12),153.38-j*2.13,28.26+j*2.07),(k*.2,152.92-j*2.3,27.66+j*2.16)],brass,.34,6,1)
  rim(5.57*k,161.52,15.09,5.19,5.25,.86,brass,n=18)
  oval(5.57*k,161.52,14.42,5.1,5.1,2.42,lining,16)
  oval(5.57*k,161.52,15.62,4.48,4.48,2.03,ramp('63d32b 04a364 02433e 16283c'),16)
  rim(5.57*k,161.52,16.46,4.62,4.61,.43,brass,n=18)
  rim(5.57*k,161.52,16.97,3.71,3.71,.19,'bafc5e',n=15,start=3.64,end=5.4)
  oval(5.57*k-1.58,163.53,17.46,.87,1.23,.14,'d6ff98',7,5)
  oval(5.57*k-.03,164.67,17,.46,.51,.19,'f2ffe1',7,4)
  for i in range(7):
   t=i*2*pi/7
   oval(5.57*k+5.31*sin(t),161.52+5.31*cos(t),15.84,.38,.38,.41,'ffe592',6,4)
 line([(-3,155.4,24),(-1.2,154.42,27.13),(-1.69,152.44,28.92),(-.54,151.63,30.07),(-1.22,147.92,31.82)],'703925',.27,5,1)
 for j in range(3):
  y=154.32-j*2.43;z=27.73+j*1.68
  line([(-2.76,y-.37,z-1.43),(-2.68,y+.21,z),(.45,y+.48,z+.57),(.69,y-.15,z-.74)],trim,.37,6,1)
 section('Specimens')
 for x,y,z,r,t in [(-22.15,151,-1,10.11,-.3),(-30.14,143.51,4,8.24,-.46),(-21.51,145,11.42,6.31,-.14)]:fungus(x,y,z,r,t)
 section('Alchemical belt')
 ring(101,0,23.76,17.16,6.8,leather)
 for y in (98,104):ring(y,0,23.99,17.33,1.01,brass)
 for j in range(4):
  x=-10.74+j*7.16;y=102-.8*sin(j);z=20.28-.0131*x*x
  ring(y,x,2.43,2.03,1.83,brass,z)
  lathe([(y-13,.91,1,x,z),(y-11.91,3.27,3.31,x,z),(y-7.16,3.11,3.14,x,z),(y-5.83,1.71,1.71,x,z),(y-2,1.7,1.7,x,z)],['225444','b3f929','ecff36','6ecbaa','16403c'],10)
  ring(y-4,x,2.12,2.16,1.61,brass,z)
  line([(x-2,y-8,z+2.39),(x-2,y-11,z+2.61)],'feffdd',.29)
 for k in (-1,1):
  a=v(k*19,119,2);e=v(k*14.9,96.36,12);w=v(k*17.8,75.61,20.11)
  section('Poncho sleeves')
  limb([(*a,7.93),(*e,6.71),(*lerp(e,w,.36),7.62),(*w,5.23)],lining)
  band(e,w,.73,.88,6.73,brass)
  hand(k,w,(-k*.23,-1,.26),(k*.63,0,.76),ramp('533033 97503b 854945 57323b'),.34,1.31)
 # Compact proportions and a tilted, inquisitive glance.
 for name,(P,C,F) in groups.items():
  A=np.array(P);x,y,z=A.T
  if name in ['Mask','Hood']:
   x[:],y[:]=x*.979+(y-158)*.201,158-x*.201+(y-158)*.979
  z[:]+=np.clip((y-101)/40,0,1)*4.68
  y[:]*=.865
  P[:]=list(A)
if holy:
 section('Ivory tresses')
 for i in range(13):
  a=(i-6)*.297;c=cos(a);s=sin(a)
  lock([(s*6.62,172,-c*7.84,3.61,3.21),(s*10.38,165,-c*9.32,4.3,3.97),(s*14.81-1.7,156.33,-c*12.37,3.7,3.52),(s*12.08,151,-c*10.18,3.25,2.97),(s*17.04,145.51,-c*12.12-1.72,3.11,2.61),(s*16.21-2,141.27+1.4*cos(3*i),-c*8,.03,.04)],hair[::-1],(0,0,-1))
 for k in [-1,1]:
  for i in [0,1]:
   lock([(8*k,169,5.37-i*3,2.62,1.73),((9.61+i*3.5)*k,164,5-i*3,2.34,1.86),((9.79+i*3)*k,160,6.71-i*3,1.86,1.71),((12.42+i*3)*k,155,6.54-i*3,1.74,1.56),((11+i*3)*k,151,7.74-i*3,1.47,1.08),((14+i*3)*k,148.44-i*1.7,7-i*3,.02,.03)],hair)
  # Long waves fall to the waist behind the sleeves, on either side of the capelet.
  for j in range(4):
   x=12.2+2.61*j
   z=-12+3.36*j
   lock([(k*(8+j),161,z*.52,2,1.73),
         (k*x,153,z*.89,3.14,2.72),
         (k*(x+4.66),146,z,3.23,2.83),
         (k*(x+2.6),140,z-4.8,3.36,2.73),
         (k*(x+7.82),134,z-8.91,3.44,3.01),
         (k*(x+7.71),127,z-13.41,3.25,2.97),
         (k*(x+3.2),121,z-14.81,3.32,2.68),
         (k*(x+3.96),114,z-15.41,2.61,2.86),
         (k*(x+8.61),107+2*cos(j),z-14.37,2.86,2.44),
         (k*(x+8.2),101+j*1.05,z-12.03,1.94,1.76),
         (k*(x+3.7),95+j*1.81,z-9.9,.01,.01)],hair[::-1],(0,0,-1))
 section('Sunray capelet')
 # Layered scallops around the back and over the shoulders.
 for j in range(15):
  a=(j-7)*.226
  u=v(sin(a),0,-cos(a))
  w=v(cos(a),0,sin(a))
  def pt(r,h,off=0):return v(0,h,-1.2)+u*r+w*off
  panel([[pt(11,143,-1.9),pt(22,135,-4),pt(26,122,-4)],
         [pt(11,143),pt(23.6,132),pt(29,115-3.21*(j%2))],
         [pt(11,143,1.93),pt(22,135,4),pt(26,122,4)]],cream,gold,sunset,2)
  leaf(pt(24.56,134),pt(29.33,120),1.1,gold)
 section('Sunwheel')
 for r,d,c in [(29,1.67,gold),(26.4,.5,sunset),(31.7,.4,gold)]:
  rim(0,159,-28,r,r,d,c,n=52)
 for j in range(16):
  a=j*pi/8
  u=v(sin(a),cos(a),0);ctr=v(0,159,-28)
  R=39.93 if j%4==0 else 34.6 if j%2==0 else 31
  leaf(ctr+u*24.41,ctr+u*R,2.15 if j%4==0 else 1.36,gold)
  if j%2==1:diamond(*(ctr+u*35),1.48,2.41,1.08,sunset)
 for k in (-1,1):boots(k,-8.5 if k<0 else 10,k*4,.86)
 section('Processional silk')
 lathe([(85,17,11.63),(97,14.2,9.91),(105,11.86,8.74),(116,13.51,9.71),(126,15.86,12),(133,16.31,10),(138,16.41,7.77),(143,6.46,5.83)],teal,24,2)
 shell([(4,41,29,0,-4),(15,34,24.71,0,-3.2),(38,24.37,18.92),(65,20.82,15.21),(85,18.41,13),(100,14.24,10.66)],teal,lambda a:5*max(0,cos(a))**3+1.5*cos(6*a),gold,.073,48)
 for k in (-1,1):
  panel([[(k*6,100,10.43),(k*9,70,17),(k*9.8,40,20.42),(k*17,12,26.14)],[(k*14,100,8),(k*19.4,69,10.34),(k*24,33,14.31),(k*34.81,9,17.29)],[(k*15,100,-4),(k*21,68,-6),(k*29,31,-5),(k*42.3,6,-7)],[(k*5,100,-11),(k*8,68,-16.64),(k*16,37,-22),(k*24,5,-33.18)]],teal,gold,sunset)
  leaf((k*9,44,21),(k*27,20,20.71),2.13,gold,2*k)
 panel([[(-7,99,11.27),(-10,67,17.64),(-12,42,21),(-13.31,24,23)],[(0,99,12.21),(0,73,18),(0,40,23),(0,12.33,29)],[(7,99,11.27),(10,67,17.64),(12,42,21),(13.31,24,23)]],teal,gold,sunset)
 for j in range(5):
  jewel(0,79-j*13,18.7+j*1.81,2+j*.66,opal,gold,1.69)
 section('Train')
 panel([[(-6,132,-11),(-12,85,-16),(-17,44,-24),(-23.53,4,-34)],[(0,134,-13.51),(0,85,-18.4),(0,43,-26),(0,3,-42)],[(6,132,-11),(12,85,-16),(17,44,-24),(23.53,4,-34)]],teal,gold,sunset)
 for k in (-1,1):
  for j in range(4):
   leaf((0,64-j*4,-23-j*.71),(k*(6+j*4),23+j*3,-35+2*j),2.01,gold,k*1.21)
 for k in [-1,1]:
  a=v(15*k,135,0);e=v(33*k,116,0);w=v(k*54,114,9)
  section('Sleeves')
  limb([(*a,6),(*e,4.36),(*w,3.06)],cream)
  bell(k,a,(51*k,120,8),e,(44*k,65,2),cream,teal)
  band(e,w,.82,1.05,4,gold)
  hand(k,w,(k,.24,.4),(.16*k,-1,0),skinC,.67,1.07)
  jewel(k*20,135.32,5.66,3.74,opal,gold)
 # Shape gown and train as a single layer where their hems meet. The
 # vertical bias releases below the girdle so gold and cloth fold together.
 for name in ['Processional silk','Train']:
  P,C,F=groups[name];A=np.array(P);x,y,z=A.T
  a=np.arctan2(x,z+1.8)
  drop=np.clip((96-y)/80,0,1)
  pleat=np.sin(a*14+y*.021)+.41*np.cos(22*a-y*.034)
  x[:]+=drop*(np.sin(a)*pleat*1.58-1.83*drop)
  z[:]+=drop*(np.cos(a)*pleat*1.27-1.45*(z<0))
  shade=1+.134*drop*pleat
  C[:]=list(np.array(C)*shade[:,None]);P[:]=list(A)
if chains:
 # Black cloth with blue-violet folds. The edge comes to an overhanging peak.
 wool=ramp('0c0d1d 2c2146 473761 251c35 100e1c')
 rimcloth=ramp('221934 584771 372d4e')
 section('Hood')
 def cowl(i,j):
  # Profile a left/right arch with distinct seams from the high back to the chin.
  a=j*2*pi/40;c=cos(a);sx=sin(a)
  w,h,z,cy,dy,r=[(13.7,15.2,15,152.4,3.9,4),(15.2,16.6,14,152.73,4.3,5),(17.42,19,10,154.2,4.6,5),(18.73,21.21,3,157.31,1.7,5.6),(17.56,22.64,-6,159.1,1.34,5.46),(13.28,18.74,-15,161.11,.63,6),(7.11,11.92,-21,164.33,.13,5.22),(.22,.51,-27.31,168.91,0,0)][i]
  fold=cos(a*10-.38*i)
  p=v(w*sx*(1-.17*c+.018*fold),cy+h*c+dy*abs(sx)**1.5+r*max(c,0)**18,z-1.44*abs(sx)+1.76*c+.51*fold)
  return p,grad(wool,i/7)*(.89+.21*fold)
 grid(8,40,cowl,True)
 for j in [0,1,2]:
  line([cowl(j,i)[0] for i in range(41)],['110e20',rimcloth,'272035'][j],.58 if j!=1 else .74,6,1)
 for k in (-1,1):
  lock([(k*11.6,161.73,9.71,2.26,1.61),(k*14.64,152,13,2.51,1.91),(k*16.31,146,10,2.57,1.43),(k*22,139.31,9.41,.18,.29)],wool)
 # The hood shadows the upper face, leaving the eyes luminous.
 for name in ['Portrait','Brows','Hair']:
  P,C,F=groups[name]
  for i,pt in enumerate(P):
   C[i]*=(.22 if name=='Hair' else .51)*(.65-.43*np.clip((pt[1]-156)/8,0,1))
 oval(0,159,-3,13.5,17.81,9.18,'0d0c1c',16,12)
 ring(148.9,0,12.24,10.12,7.31,wool)
 section('Graveweave')
 for j in range(3):
  def wr(p,c,a,t):
   p[1]+=sin(a)*(-3+j*2)-max(cos(a+.39),0)**2*(14-2.81*j)+1.51*sin(3*a+.71*j)
   p[2]+=cos(a)*(.84+.53*cos(7*a+.61*j))
   return p,c
  ring(136.51+6.12*j,0,30.26-j*5.83,23.31-j*2.32,12.51,wool if j!=1 else rimcloth,adj=wr)
 # Close most of the front so the robes hang heavy from the shoulders.
 # Robe edges clear the knees on the bowed knight's leading foot.
 section('Mourning mantle')
 grave=ramp('171324 251b33 232441 423553 151021')
 fall=[(140,20,13,-.71,.061),(133,26,17,-.61,.071),(120,27.4,18.71,-1,.39),
       (105,25.61,18.3,-1,.65),(91,25.43,17.26,-1.41,.62),
       (81,26.91,18.71,-2,.48),(64,29.33,20.31,-2.3,.32),
       (43,33.41,22.11,-3.01,.32),(30,36.77,23.8,-3.91,.36),
       (17,42.46,26.61,-4.91,.44)]
 def mantle(i,j):
  t=j/88; h,w,d,back,openAngle=fall[i]
  a=openAngle+t*(2*pi-2*openAngle)
  u=i/9
  wave=sin(13*a+2.77*u+.86*cos(3*a))+.43*cos(25*a-1.12*u)
  f=1+(.042+.031*u)*wave
  # Spent cloth sinks at the back, with only a little wind at the hem.
  h+=u**3.86*(5.61*cos(a)+4.61*sin(a*7)-6.23*cos(a*14)-4.11*cos(22*a)+4.5)
  edge=exp(-.21*min(j,88-j))
  h+=4*edge*sin(u*6.2)
  x=w*sin(a)*f-6.37*u**2.71+1.21*sin(4.4*u)
  z=back+d*cos(a)*f+edge*2.32
  c=grad(grave,u)*(.83+.24*wave+.16*edge+.08*sin(39*a))
  if i==9:c=mix(c,'503559',.46)
  return v(x,h,z),c
 grid(len(fall),89,mantle)
 for k in [-1,1]:
  # Turned, faded silk borders run down the front edges.
  side=0 if k==1 else 88
  def facing(i,j):
   pt,c=mantle(i,side+k*j)
   return pt+v(0,0,.21),grad(['35243d','543454','2b1934'],i/9)*(.71+.31*(1-j*.46))
  grid(len(fall),3,facing)
  line([facing(i,0)[0] for i in range(10)],rimcloth,1.04,6,1)
  line([facing(i,2)[0] for i in range(6)],trim,.28,5,1)
  for edge in (6,13,17,30,35):
   jj=side+k*edge
   x,y,z=mantle(9,jj)[0]
   # Trailing fibres fade to bruised violet at the ends.
   panel([[mantle(8,jj)[0],(x,y,z),(x-6.71,y-8.81+sin(jj)*3.41,z-1.71)],
          [mantle(8,jj+k)[0],mantle(9,jj+k)[0],(x-6.46,y-8.44+sin(jj)*3.41,z-1.41)]],
          ramp('151120 24162d 4b295a'),s=2)
 # Four tarnished marks of office on the surviving sash. A broken circle
 # repeats the trial ring along with the four steps of the sentence.
 section('Surviving heraldry')
 for j in range(4):
  x=-10.81+4.21*j;y=97.83+3.57*j;z=16.33+1.91*sin(j*.81)
  diamond(x,y,z,1.29,2.11,.51,trim)
  diamond(x,y,z+.43,.61,1.26,.38,'412438')
 section('Graveweave')
 # Torn heraldry over the left breast. Only the clasp survives in polished metal.
 rim(7.61,129.21,23.84,3.83,3.83,.49,trim,rot=.61,n=20,start=.24,end=5.61)
 # A single old clasp along the gathered cowl
 jewel(7.6,129.23,23.76,2.37,amethyst,trim,1.39)
def add_clips(G,buf):
 # Rotation keys describe two short, birdlike snaps, a held gaze, and a slow release.
 def clip(node,tag,times,values,path,interpolation):
  i=buf(times,'SCALAR')
  G['accessors'][i].update(min=[float(np.float32(min(times)))],max=[float(np.float32(max(times)))])
  k=buf(values,'VEC4' if path=='rotation' else 'VEC3')
  G['animations']=[dict(name=tag,samplers=[dict(input=i,output=k,interpolation=interpolation)],channels=[dict(sampler=0,target=dict(node=node,path=path))])]
 nodes=G['nodes']
 if plague:
  pivot=[.0,1.266,.046]
  neck=len(nodes)
  children=[j for j,n in enumerate(nodes) if n['name'] in ('Mask','Hood')]
  nodes.append(dict(name='Curiosity',translation=pivot,children=children))
  for j in children:
   G['scenes'][0]['nodes'].remove(j)
   nodes[j]['translation']=[-x for x in pivot]
  G['scenes'][0]['nodes'].append(neck)
  keys=[(0,0,0,0),(1.46,1.2,1.3,.66),(1.59,21,8,9),(1.7,18,6,7),(2.79,19,5,7),(2.97,-19,-1,18),(3.08,-16,-.5,16),(3.62,-16.8,1.4,16),(3.79,-7,3,6),(3.89,-8,2,8),(5.47,-7,1,7),(6.27,0,0,0),(7,0,0,0)]
  def quat(a,b,c):
   y,x,z=np.radians([a,b,c])*.5;cy,cx,cz=np.cos([y,x,z]);sy,sx,sz=np.sin([y,x,z])
   return [cy*sx*cz+sy*cx*sz,sy*cx*cz-cy*sx*sz,cy*cx*sz-sy*sx*cz,cy*cx*cz+sy*sx*sz]
  clip(neck,'Owl glance',[r[0] for r in keys],[quat(*r[1:]) for r in keys],'rotation','LINEAR')
 if holy or chains:
  j=next(k for k,n in enumerate(nodes) if n['name']==('Veins' if holy else 'Wraiths'))
  # Inactive at bind pose. The viewer toggles these on demand.
  off=[0.,0.,0.];on=[1.,1.,1.]
  nodes[j]['scale']=off
  clip(j,'Lifesteal' if holy else 'Haunt',[0,.18,2.74,3.27],[off,on,off,off],'scale','STEP')
# A slight head turn gives the portrait a line of sight independent of the chest.
def finish():
 for name,(P,C,F) in groups.items():
  A=np.array(P);x,y,z=A.T
  if name in ['Portrait','eyes','Brows','Crown','Hair','Fringe','Face metal','Beard','Mask','Hood','Headpiece']:
   f=np.clip((y-147)/7,0,1) if not frost else np.clip((y-134)/9,0,1)
   a=f*select(.122,-.119,.14,-.178)
   x[:],z[:]=x*np.cos(a)+z*np.sin(a),z*np.cos(a)-x*np.sin(a)
   y[:]+=select(.016,-.035,.018,.045)*x*f
  A*=select(1.12,1.165,1,1)
  P[:]=list(A)
finish()
export('site/'+hero+'.glb')
