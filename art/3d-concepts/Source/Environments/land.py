"""Terrain washes, painted margins, cut foliage, and botanical details."""
from studio import *
from scipy.spatial import Delaunay
from scipy.ndimage import gaussian_filter,distance_transform_edt

def ground(rx,rz,palette,cliff,shape=4.5,spacing=1.24,painter=None,center=(0,0),depth=1.45,rough=.031):
    """An irregular section of ground. Terrain is a separable exhibit layer."""
    cx,cz=center
    pc=84
    def outside(x,z):return ((abs(x/rx)**shape+abs(z/rz)**shape))**(1/shape)
    def edge(a):
        dx,dz=cos(a)*rx,sin(a)*rz
        q=(1+rough*(.9*sin(3*a)+.6*sin(7*a+1)+u(-.6,.55)))/outside(dx,dz)
        return dx*q,dz*q
    def top(x,z):
        d=outside(x,z)
        return -.027-.025*(.5+.5*sin(1.23*x+2.3*z))-.09*smooth((d-.89)*9)
    xy=[edge(j*tau/pc) for j in range(pc)]
    for i in np.arange(-rx,rx,spacing):
        for j in np.arange(-rz,rz,spacing):
            x=i+u(-.4,.4)*spacing;z=j+u(-.4,.4)*spacing
            if outside(x,z)<.955:xy.append((x,z))
    positions=[];cols=[]
    for x,z in xy:
        d=outside(x,z);w=.51+.19*sin(.46*x+.3*z)+.08*cos(1.2*z)+u(-.17,.18)-.15*d
        c=ramp(palette,w)
        if painter:c=painter(x+cx,z+cz,c,d)
        positions.append((x+cx,top(x,z),z+cz))
        cols.append(c)
    # Only keep the actual non-convex coast, removing chord fills across small inlets.
    faces=Delaunay(xy).simplices
    faces=[(a,c,b) for a,b,c in faces if max(a,b,c)>=pc]
    with layer('Ground'):
        mesh(positions,faces,cols,flat=False)
        base=[np.array(p) for p in positions[:pc]]
        rows=[base];colors=[cols[:pc]]
        for j,(s,h,t) in enumerate([(1,-.19,.92),(.982,-.64,.38),(.90,-1,.13)]):
            row=[];cc=[]
            for i,(x,z) in enumerate(xy[:pc]):
                r=s+u(-.013,.013)+.018*j*sin(i*2.4)
                row.append((cx+r*x,depth*(h+u(-.11,.085))-.092,cz+r*z))
                cc.append(tone(ramp(cliff,t+u(-.13,.11)),.09))
            rows.append(row);colors.append(cc)
        sections(rows[::-1],np.array(colors[::-1]),'bottom',variation=.06)
def patch(grid,marks,h,pal,bank='9cba7d',transition=.6,fx=None,wiggle=.09):
    """Smoothed shore for a tile mask. Samples meet at shared cell corners."""
    mask=np.array([[int(k in marks) for k in row] for row in grid])
    n,m=mask.shape
    dist=distance_transform_edt(mask)-distance_transform_edt(1-mask)
    S=gaussian_filter(dist.astype(float),transition)
    pos=[];colors=[];faces=[]
    visited=set()
    for z,x in np.argwhere(mask>0):
        for i,j in [(-1,-1),(-1,0),(0,-1),(0,0)]:
            ix=x+i;iz=z+j
            if (ix,iz) in visited:continue
            visited.add((ix,iz))
            ring=[]
            for a,b in [(ix,iz),(ix,iz+1),(ix+1,iz+1),(ix+1,iz)]:
                f=S[b,a] if 0<=a<m and 0<=b<n else -1
                dx=a+.5-m/2;dz=b+.5-n/2
                ring.append((dx+sin(dz*4+dx*3)*wiggle,dz+cos(dx*4+dz*2)*wiggle,f))
            area=[]
            for k,a in enumerate(ring):
                b=ring[(k+1)%4]
                if a[2]>=0:area.append(a)
                if (a[2]>=0)!=(b[2]>=0):
                    t=a[2]/(a[2]-b[2])
                    area.append((a[0]*(1-t)+b[0]*t,a[1]*(1-t)+b[1]*t,0))
            if len(area)<3:continue
            off=len(pos)
            for a,b,f in area:
                pos.append((a,h,b))
                c=ramp(pal,sat(.55+.28*cos(.69*a+.26*b)+.13*sin(2*b-a)-.044*f))
                colors.append(mix(c,bank,1-smooth(f*.83)))
            faces+=[(off,off+i,off+i+1) for i in range(1,len(area)-1)]
    if faces:mesh(pos,faces,colors,fx=fx,flat=False)
def spray(pos,size,col,n=6,wind=.8,slope=(0,0),width=.18):
    """Curved blades. Different lengths, hue breaks and bent tips in one tuft."""
    pts=[];fs=[];cs=[];wv=[]
    for i in range(n):
        a=u(0,tau);dx=vec(cos(a),0,sin(a));side=vec(-sin(a),0,cos(a))
        root=np.array(pos)+dx*u(.04,.26)*size
        h=size*u(.46,1.12);v=Y*h;w=width*h*u(.5,1)
        fall=(dx*u(.13,.75)+vec(slope[0],0,slope[1]))*h
        mid=root+v*.53+fall*.22
        p=[root-side*w*.52,root+side*w*.52,mid+side*w*.38,mid-side*w*.38,root+v+fall]
        j=len(pts);pts+=p
        fs.extend([(j,j+1,j+2),(j,j+2,j+3),(j+3,j+2,j+4)])
        t=u(.85,1.09)
        cs.extend([ramp(col,x)*t for x in (0,0,.56,.51,1)])
        wv.extend([(w*wind,.12) for w in (0,0,.2,.2,1)])
    mesh(pts,fs,cs,fx=wv,flat=False)
def blade(a,b,w,col,normal=Z,curve=.2,flow=.2):
    a=np.array(a);b=np.array(b);v=b-a;side=unit(cross(v,normal))*w
    c=(a+b)*.5-curve*side
    polygon([a,c-side*.6,b,c+side*.6],[ramp(col,t) for t in (0,.44,1,.82)],fx=[(0,.14),(flow*.44,.14),(flow,.14),(flow*.44,.14)])
def flower(p,size,col,petals=5):
    pts=[];faces=[];cs=[];a=u(0,tau)
    for i in range(petals):
        ang=tau*i/petals+a
        d=vec(cos(ang),u(.08,.63),sin(ang))*size
        side=vec(-sin(ang),0,cos(ang))*size*.4
        j=len(pts)
        pts.extend([p,p+d*.75+side,p+d,p+d*.78-side])
        faces.extend([(j,j+1,j+2),(j,j+2,j+3)])
        cs.extend([ramp(col,t) for t in (0,.92,1,.79)])
    mesh(pts,faces,cs,fx=(.12,.12))
def bud(pos,h,w,col,n=5,wind=.34):
    pipe([pos,np.array(pos)+vec(.1*h,h,-.15*h)],[w,.012],col,n=n,fx=[(0,.12),(wind,.12)],cap=False)
def thicket(center,rx,rz,count,height,pal,blossom=None,petal=.08):
    x,y,z=center
    for j in range(count):
        a=u(0,tau);r=sqrt(u(0,1))
        pos=vec(x+rx*cos(a)*r,y,z+rz*sin(a)*r)
        h=u(.5,1.2)*height
        spray(pos,h,pal,R.randint(3,6),u(.33,.9))
        if blossom and R.random()<.58:flower(pos+Y*h*.7,petal*u(.75,1.25),blossom)
def brush(pos,w,b,ink,tilt=0,fx=None):
    # Tapered paint skip along a surface.
    with local(pos,y=tilt):
        polygon([(-w,0,0),(-w*.45,0,b),(.41*w,0,.68*b),(w,0,0),(.02*w,0,-b)],ink,fx=fx)
def coal(pos,w,h,col):
    lathe(pos,[(w*.62,0),(w,.17*h),(w*.86,.85*h),(w*.43,h)],col,6,variation=.055)
def timber(p,r,h,col):
    lathe(p,[(r,0),(r*.88,h*.76),(r*.81,h)],col,shape=square(.18),variation=.027)
def sheen(pos,w,d,col):
    with local(pos,y=u(-.3,.3)):
        for i in range(3):
            brush((u(-.5,.5)*w,i*.002,u(-.4,.4)*d),u(.25,1)*w,u(.014,.047)*d,col,fx=(0,.41))
def lantern(pos,sz,metal,pal,c=6):
    with local(pos,s=sz):
        lathe(O,[(.19,-.5),(.33,-.34),(.3,.28),(.14,.44)],pal,c,fx=(0,.9))
        lathe(O,[(.34,.22),(.4,.31),(.14,.47),(.055,.62)],metal,c)
        lathe(O,[(.065,-.65),(.075,-.5),(.33,-.32)],metal,c)
        for j in [0,pi/2,pi,pi*1.5]:
            with local(y=j):beam((0,-.32,.31),(0,.29,.29),.035,.035,metal)

