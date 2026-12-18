"""Carved surrounds, arches, tiled pavements and architectural brushwork."""
from land import *

def contour(w,h,n=12,point=0):
    # Left spring point to right spring point, with a pinched Gothic apex.
    return [(w*sin(a)*(1-point*(cos(a))**3),h*cos(a)) for a in rng(-pi/2,pi/2,n+1)]
def arch(pos,r,rise,w,d,pal,point=0,n=14):
    """Extruded stone archivolt. pos is the spring line, not the ground."""
    pts=[];faces=[];cols=[]
    for j,((ix,iy),(ox,oy)) in enumerate(zip(contour(r,rise,n,point),contour(r+w,rise+w,n,point))):
        for (x,y,z),k in zip([(ix,iy,d/2),(ox,oy,d/2),(ox,oy,-d/2),(ix,iy,-d/2)],[.47,.96,.83,.17]):
            pts.append(np.asarray(pos)+vec(x,y,z))
            cols.append(ramp(pal,k*.74+.23*sin(j*pi/n)))
        if j:faces+=strip(list(range(j*4-4,j*4)),list(range(j*4,j*4+4)))
    faces+=[(0,1,2),(0,2,3)]
    k=n*4
    faces.extend([(k,k+2,k+1),(k,k+3,k+2)])
    mesh(pts,faces,cols,variation=.035)
def arch_panel(pos,r,h,rise,col,point=0,n=12,fx=None):
    x,y,z=pos
    coords=[(x-r,y,z),(x+r,y,z)]+[(x+dx,y+dy+h,z) for dx,dy in reversed(contour(r,rise,n,point))]
    polygon(coords,[ramp(col,(t[1]-y)/(h+rise)) for t in coords],fx=fx)
def surround(pos,r,h,rise,w,d,pal,point=0,n=12):
    for s in [-1,1]:
        block(np.array(pos)+vec(s*(r+w/2),h/2,0),(w,h,d),pal)
    arch(np.array(pos)+Y*h,r,rise,w,d,pal,point,n)
def cog(pos,rad,ribbon,pal,n=24,fx=None):
    # Molded ring in a vertical plane.
    with local(pos,x=pi/2):
        pipe([(rad*cos(a),0,-rad*sin(a)) for a in rng(0,tau,n+1)],ribbon,pal,5,cap=False,fx=fx)
def slab(center,rx,rz,col,fracture=.15,height=.04):
    pts=[];cs=[]
    for i,j in square(.23):
        x,z=i*rx*u(1-fracture,1),j*rz*u(1-fracture,1)
        pts.append(np.asarray(center)+vec(x,height*u(.85,1),z))
        cs.append(tone(ramp(col,u(.24,.98)),.033))
    polygon(pts[::-1],cs[::-1])
def masonry(point,w,h,col,amount,step=1.14):
    # Flecks of warmer dressed stone in the limewash.
    x,y,z=point
    for j in range(amount):
        dx=u(-w/2,w/2)
        dh=int(u(.2,h)*2.5)/2.5
        b=min(u(.13,step/2),max(.09,w/2-abs(dx)))
        c=tone(ramp(col,u(.11,.84)))
        polygon([(x+dx-b,y+dh,z),(x+dx+b,y+dh,z),(x+dx+b,y+dh+.28,z),(x+dx-b*.86,y+dh+.28,z)],c)
def diamond_grid(cx,y,cz,r,w,col,rotation=0):
    pos=np.array([cx,y,cz])
    with local(pos,y=rotation):
        for i in range(4):
            with local(y=i*pi/2):
                beam((r,0,0),(0,0,r),w,.009,col,normal=Y)
def pendant(pos,w,h,col,fx=None):
    with local(pos):
        q=w*.5
        pts=[(0,0,.11*w),(-q,-.27*h,0),(0,-h,0),(q,-.27*h,0)]
        polygon(pts,[ramp(col,t) for t in [1,.48,0,.77]],fx=fx)
        polygon([pts[0],pts[2],pts[3]],ramp(col,.81),fx=fx)
def plinth(pos,w,d,h,pal,trim,cut=.19):
    with local(pos):
        block((0,h*.18,0),(w,h*.36,d),pal,cut,h*.09)
        block((0,h*.60,0),(w*.85,h*.6,d*.85),pal,cut)
        block((0,h*.87,0),(w*.93,h*.20,d*.93),trim,cut,h*.06)
def sunwheel(pos,r,w,metal,glow,spikes=8):
    with local(pos):
        cog(O,r,w,metal,n=32)
        loop((0,0,w*.84),r,.56*w,glow,axis='z',n=36,fx=(0,.88))
        loop((0,0,0),r*.81,w*.48,ramp(metal,.68),axis='z')
        for j in range(spikes):
            a=j*tau/spikes
            with local(z=a):
                t=(.54 if j%(spikes//4)==0 else .23)*r
                gem((0,r+.31*t,0),r*.18,t,r*.137,metal)
                lozenge((0,r+.31*t,w*.86),r*.047,t*.44,glow,fx=(0,.8))
def tuftree(pos,h,pal,leaf=None):
    # Windswept tree without a solid trunk across a path.
    with local(pos,y=u(-.8,.8),s=h):
        pipe([(0,0,0),(.041,.25,.013),(-.037,.43,0),(.116,.685,.05),(.224,.731,.04),(.28,1,0)],
                [.078,.055,.043,.027,.021,.002],pal,6)
        for a,b,c in [((0,.42,0),(-.23,.56,.04),(-.29,.81,.02)),((.04,.31,0),(.19,.44,-.12),(.4,.51,-.15)),((.135,.68,.04),(.07,.79,.12),(.03,.96,.23)),((.009,.511,.02),(-.02,.65,-.2),(.1,.72,-.35))]:
            a,b,c=map(np.array,[a,b,c])
            d=b+(c-b)*.3+vec(u(-.09,.24),u(.035,.18),u(-.19,.16))
            e=d+vec(u(-.12,.11),.088,u(-.065,.078))
            pipe([a,b,c],[.031,.019,.002],pal,5)
            pipe([b,d,e],[.017,.014,.001],pal,4)
            if leaf:
                for q in [c,e]:
                    rock(q-Y*.074,.204,u(.118,.218),.192,leaf,6,.48,rough=.32,fx=(.26,.15))
                    for k in range(7):
                        pp=q+vec(u(-.21,.21),u(-.061,.076),u(-.207,.202))
                        blade(pp,pp+vec(.11,.014,.003),.042,ramp(leaf,u(.39,1)),Y,flow=.51)
        if leaf:rock((.26,.87,-.03),.28,.206,.18,leaf,7,.55,rough=.3,fx=(.3,.15))

