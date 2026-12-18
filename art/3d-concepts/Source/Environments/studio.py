"""RogueHalla environment workshop. Original geometry, built from coloured sections.
Y is up. Positive Z is the local front. One local ground unit is one map tile.
"""
from contextlib import contextmanager
from pathlib import Path
from collections import defaultdict
from functools import lru_cache
from math import pi,cos,sin,sqrt,exp,atan2,ceil,floor,tau,hypot
import json, struct, random, sys
import numpy as np

def vec(*p):return np.array(p,dtype=float)
X=vec(1,0,0);Y=vec(0,1,0);Z=vec(0,0,1);O=vec(0,0,0)
R=random.Random()
u=R.uniform
choice=R.choice
def unit(a):
    return a/max(1e-10,sqrt(a@a))
def sat(x):return min(1,max(0,x))
def smooth(x):
    t=sat(x)
    return t*t*(3-2*t)
def cross(a,b):
    return vec(a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def rot(ax,ay,az):
    a,b,c,d,e,f=cos(ax),sin(ax),cos(ay),sin(ay),cos(az),sin(az)
    return np.array([[c,0,d],[0,1,0],[-d,0,c]])@np.array([[1,0,0],[0,a,-b],[0,b,a]])@np.array([[e,-f,0],[f,e,0],[0,0,1]])
@lru_cache(maxsize=2500)
def _hex(c):
    return np.array(tuple(bytes.fromhex(c.lstrip('#'))),float)/255
def color(c):
    return _hex(c) if isinstance(c,str) else np.asarray(c,float)
def mix(a,b,t):return color(a)*(1-t)+color(b)*t
def ramp(cols,t):
    if isinstance(cols,str):
        if ' ' in cols:cols=cols.split()
        else:return color(cols)
    if isinstance(cols,np.ndarray) and cols.ndim==1:return cols
    if len(cols)==1:return color(cols[0])
    v=sat(t)*(len(cols)-1);i=min(len(cols)-2,int(v))
    return mix(cols[i],cols[i+1],v-i)
def tone(c,amount=.08):
    return color(c)*(1+u(-amount,amount))
def rng(a,b,n):return [a+(b-a)*j/(n-1) for j in range(n)]
def curve(points,n=3):
    a=np.asarray(points,float)
    if n<=1:return a
    res=[]
    for j in range(len(a)-1):
        p,q,r,s=a[max(0,j-1)],a[j],a[j+1],a[min(j+2,len(a)-1)]
        for t in np.arange(n)/n:
            res.append(.5*((2*q)+(r-p)*t+(2*p-5*q+4*r-s)*t*t+(-p+3*q-3*r+s)*t**3))
    return np.array(res+[a[-1]])
def world(pos):return frame@np.asarray(pos)+origin
@contextmanager
def local(pos=(0,0,0),y=0,x=0,z=0,s=1,basis=None):
    global origin,frame
    old=origin,frame
    origin=world(pos)
    frame=frame@(rot(x,y,z) if basis is None else basis)*s
    try:yield
    finally:origin,frame=old

def reset(name,seed):
    global frame,origin,current,groups,model,pivots,actions,viewscale
    model=name;R.seed(seed);frame=np.eye(3);origin=O;current='Stone'
    groups=defaultdict(list);pivots={};actions=[];viewscale=1
def part(name,pivot=None):
    global current
    current=name
    if pivot is not None:pivots[name]=np.array(pivot,float)
@contextmanager
def layer(name,pivot=None):
    last=current;part(name,pivot)
    try:yield
    finally:part(last)
def key(name,path,times,values,clip):
    actions.append((name,path,times,values,clip))
def motif(c):
    # Motion values are stored in TEXCOORD_0. Still colors are already painted.
    return [c,0,0]
def mesh(points,faces,colors,fx=None,flat=True,variation=0):
    if not len(faces):return
    P=np.asarray(points,dtype=float)@frame.T+origin
    F=np.asarray(faces,dtype=np.int32)
    C=color(colors) if isinstance(colors,str) else np.asarray([color(c) for c in colors]) if isinstance(colors,(list,tuple)) else np.asarray(colors)
    if C.ndim==1:C=np.broadcast_to(C,(len(P),3))
    if len(C)!=len(P):raise ValueError((current,len(P),len(C)))
    A=np.asarray(fx if fx is not None else (0.,0.),float)
    if A.ndim==1:A=np.broadcast_to(A,(len(P),2))
    if len(A)!=len(P):raise ValueError((current,len(P),len(A)))
    if np.linalg.det(frame)<0:F=F[:,::-1]
    groups[current].append((P,F,C,A,flat,variation))
def polygon(pts,col,**kw):
    mesh(pts,[(0,j,j+1) for j in range(1,len(pts)-1)],col,**kw)
def strip(low,high,closed=True,reverse=False):
    f=[]
    for j in range(len(low) if closed else len(low)-1):
        k=(j+1)%len(low)
        f.extend([(low[j],high[j],high[k]),(low[j],high[k],low[k])])
    return f if not reverse else [a[::-1] for a in f]
def sections(rows,colors,cap=True,fx=None,flat=True,variation=0,closed=True):
    n=len(rows[0]);m=len(rows)
    P=np.array(rows).reshape(-1,3)
    F=[]
    for i in range(1,m):F+=strip(list(range((i-1)*n,i*n)),list(range(i*n,(i+1)*n)),closed)
    if cap:
        if cap!='top':F.extend((0,j,j+1) for j in range(1,n-1))
        if cap!='bottom':
            a=(m-1)*n;F.extend((a,a+j+1,a+j) for j in range(1,n-1))
    C=np.array([color(c) for c in colors]) if isinstance(colors,(list,tuple)) else color(colors)
    if C.ndim==2 and len(C)==m:C=np.repeat(C,n,axis=0)
    if C.ndim==3:C=C.reshape(-1,3)
    if fx is not None and np.asarray(fx).ndim==2 and len(fx)==m:fx=np.repeat(fx,n,axis=0)
    mesh(P,F,C,fx,flat,variation)
def ring2(n,phase=0):
    return [(cos(j*tau/n+phase),sin(j*tau/n+phase)) for j in range(n)]
def square(cut=.12):
    r=1-cut
    if cut==0:return [(1,1),(-1,1),(-1,-1),(1,-1)]
    return [(1,r),(r,1),(-r,1),(-1,r),(-1,-r),(-r,-1),(r,-1),(1,-r)]
def lathe(pos,profile,col,n=8,cap=True,shape=None,phase=0,flat=True,fx=None,variation=0):
    # Radii, then elevations. Profile entries may include a second horizontal radius.
    xy=shape or ring2(n,phase)
    rows=[]
    for r,h,*other in profile:
        d=other[0] if other else r
        x=other[1] if len(other)>1 else 0;z=other[2] if len(other)>2 else 0
        rows.append([np.asarray(pos)+vec(x+r*i,h,z+d*j) for i,j in xy])
    if isinstance(col,str) and ' ' in col:
        col=[ramp(col,j/(len(rows)-1)) for j in range(len(rows))]
    sections(rows,col,cap,fx,flat,variation)

def block(center,dims,col,cut=0,bevel=0,fx=None,cap=True):
    x,y,z=center;w,h,d=np.array(dims)*.5
    a=ramp(col,0);b=ramp(col,1)
    shape=square(cut)
    if bevel>0:
        t=min(bevel,.65*min(w,d,h))
        lathe((x,y,z),[(w,-h,d),(w,h-t,d),(w-t,h,d-t)],[a,mix(a,b,.76),b],shape=shape,fx=fx,cap=cap)
    else:lathe((x,y,z),[(w,-h,d),(w,h,d)],[a,b],shape=shape,fx=fx,cap=cap)
def post(pos,r,h,col,n=8,**kw):
    lathe(pos,[(r,0),(r,h)],col,n=n,**kw)
def basisY(delta,normal=Z):
    dy=unit(np.asarray(delta))
    if abs(normal@dy)>.97:normal=X
    dx=unit(cross(dy,normal));dz=cross(dx,dy)
    return np.array([dx,dy,dz]).T
def beam(a,b,w,d,col,cut=0,normal=Z,fx=None):
    delta=np.asarray(b)-np.asarray(a);length=sqrt(delta@delta)
    with local((np.asarray(a)+b)*.5,basis=basisY(delta,normal)):
        block(O,(w,length,d),col,cut=cut,fx=fx)

def pipe(points,radii,col,n=7,s=1,normal=Z,flat=True,cap=True,fx=None,variation=0,squash=1,flute=0):
    """A tapered brush stroke, limb or seam. Points with a fourth column set the width."""
    p=np.asarray(points,float)
    if radii is not None:
        p=np.column_stack((p,np.broadcast_to(np.asarray(radii,float),len(p))))
    p=curve(p,s);rows=[];colors=[];dx=None
    for j in range(len(p)):
        v=p[j,:3];r=max(.00005,p[j,3])
        dy=unit(p[min(len(p)-1,j+1),:3]-p[max(0,j-1),:3])
        if dx is None or abs(dx@dy)>.98:dx=basisY(dy,normal)[:,0]
        dx=unit(dx-(dx@dy)*dy)
        dz=cross(dx,dy)
        row=[];t=j/(len(p)-1)
        base=ramp(col,t)
        rowc=[]
        for k,(xx,zz) in enumerate(ring2(n)):
            f=1-flute*(k%2)
            row.append(v+(dx*xx+dz*zz*squash)*r*f)
            rowc.append(base*(1-.9*flute*(k%2)+flute*.27*xx))
        rows.append(row);colors.append(rowc)
    sections(rows,np.array(colors),cap,fx,flat,variation)
def loop(center,radius,width,col,angles=(0,tau),n=32,axis='y',fx=None,radius2=None):
    """A flat ring or arc oriented in the ground or facade plane."""
    points=[];colors=[];faces=[]
    r2=radius if radius2 is None else radius2
    for i,a in enumerate(rng(*angles,n+1)):
        for f in [-.5,.5]:
            xx=(radius+width*f)*cos(a);yy=(r2+width*f)*sin(a)
            points.append(np.asarray(center)+(vec(xx,0,yy) if axis=='y' else vec(xx,yy,0)))
            colors.append(ramp(col,(sin(a)+1)*.5 if axis=='z' else f+.5))
        j=2*i
        if i:faces.extend([(j-2,j,j-1),(j,j+1,j-1)] if axis=='y' else [(j-2,j-1,j),(j,j-1,j+1)])
    mesh(points,faces,colors,fx)
def gem(center,w,h,d,col,fx=None,n=4):
    lathe(center,[(.0001,-h*.5,.0001),(w*.5,0,d*.5),(.0001,h*.5,.0001)],col,n,fx=fx,cap=False)
def lozenge(center,w,h,col,fx=None):
    a=np.array(center)
    polygon([a+Y*h*.5,a-X*w*.5,a-Y*h*.5,a+X*w*.5],
        [ramp(col,v) for v in [1,.65,0,.65]],fx=fx)
def rock(pos,w,h,d,col,n=7,cut=.65,slant=(0,0),rough=.18,fx=None,smoothness=False):
    """Off-axis chiseled boulder. The first ring is at ground level."""
    a=ring2(n,u(0,tau))
    p=np.asarray(pos)
    r=[u(1-rough,1+rough) for _ in a]
    rows=[];colors=[]
    for j,(t,rr) in enumerate([(0,.90),(.63,1),(1,cut)]):
        row=[];cc=[]
        for k,(x,z) in enumerate(a):
            f=rr*r[k]*u(1-rough*.48,1+rough*.48)
            q=t+(0 if j==0 else u(-rough*.54,rough*.54))
            row.append(p+vec(w*f*x+slant[0]*t,h*q,d*f*z+slant[1]*t))
            cc.append(tone(ramp(col,q),.051))
        rows.append(row);colors.append(cc)
    sections(rows,np.array(colors),True,fx,not smoothness,.042)
def box_grid(name):
    return Path('patterns/'+name+'.txt').read_text().strip().splitlines()
def spots(grid,keys):
    n=len(grid)
    for j,row in enumerate(grid):
        for i,k in enumerate(row):
            if k in keys:yield i+.5-len(row)/2,j+.5-n/2,k
def flagpatch(pos,w,h,col,wind=.6,slant=.12,lift=.13,forks=1,fx2=.23):
    rows=[];cols=[];fx=[]
    x,y,z=pos
    for j in range(6):
        row=[];cc=[];t=1-j/5
        for i in range(9):
            q=i/8
            dl=(abs(2*q-1)*.17 if forks==1 else .17*(1-abs(2*q-1)))
            row.append((x+w*(q-.5)+slant*t*t, y-h*t+dl*t*t*h, z+lift*(.8*sin(t*5+q*9)+.2*sin(t*6+q*13))*(.3+.7*t)))
            cc.append(ramp(col, .52+.32*sin(q*10+3*t)-.18*t+.16*j/5))
            fx.append((wind*t*t,fx2))
        rows.append(row);cols.append(cc)
    sections(rows,np.array(cols),False,fx,False,0,False)


def finish():
    """Collect shared corners, removing construction seams and zero-area triangles."""
    output={}
    meta={'name':model,'parts':[],'animations':actions,'scale':viewscale}
    total=0;dropped=0
    for k,items in groups.items():
        allp=[];alln=[];allc=[];allq=[]
        for p,f,c,q,flat,variation in items:
            a,b,d=p[f[:,0]],p[f[:,1]],p[f[:,2]]
            normal=np.cross(b-a,d-a)
            length=np.linalg.norm(normal,axis=1)
            keep=length>1e-8
            dropped+=len(f)-np.count_nonzero(keep)
            f=f[keep];normal=normal[keep]/length[keep,None]
            if not len(f):continue
            if flat:
                n=np.repeat(normal,3,axis=0)
            else:
                ns=np.zeros_like(p)
                for i in range(3):np.add.at(ns,f[:,i],normal)
                nr=np.linalg.norm(ns,axis=1)
                ns[nr<1e-5]=[0,1,0]
                ns/=np.linalg.norm(ns,axis=1)[:,None]
                n=ns[f.reshape(-1)]
            ix=f.reshape(-1)
            cc=c[ix]
            if variation:
                cc=cc*(np.repeat([u(1-variation,1+variation) for t in f],3)[:,None])
            allp.append(p[ix]);alln.append(n);allc.append(cc);allq.append(q[ix])
        if not allp:continue
        data=np.column_stack([np.concatenate(ls) for ls in (allp,alln,allc,allq)])
        assert np.isfinite(data).all(),k
        data[:,6:9]=np.clip(data[:,6:9],0,1)
        packed,index=np.unique(data.astype('f4'),axis=0,return_inverse=True)
        # Intersecting pieces sometimes contribute the same cap or corner stone.
        # Remove exact duplicates before Blender validates face indices.
        indices=index.reshape(-1,3)
        _,xyz=np.unique(packed[:,:3],axis=0,return_inverse=True)
        canonical=np.sort(xyz.reshape(-1)[indices],axis=1)
        _,take=np.unique(canonical,axis=0,return_index=True)
        dropped+=len(indices)-len(take)
        used,index=np.unique(indices[np.sort(take)],return_inverse=True)
        packed=packed[used]
        i=len(meta['parts']);total+=index.size//3
        meta['parts'].append(dict(name=k,pivot=pivots.get(k,O).tolist()))
        output['v'+str(i)]=packed;output['f'+str(i)]=index.reshape(-1,3).astype('i4')
    Path("work").mkdir(exist_ok=True)
    np.savez('work/'+model+'.npz',**output)
    Path('work/'+model+'.json').write_text(json.dumps(meta))
    print(model, len(meta['parts']),'parts',total,'triangles',dropped,'redundant construction faces removed',flush=True)

