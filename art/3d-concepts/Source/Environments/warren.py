"""Lantern Willow • the Warren's bog tree."""
from land import *
import studio as st

bark='242d37 453744 704638 92664b 64564b'
wood='282943 503b42 775140 a4754b'
shade='1d2c38 344541 6c7950 819248'
cambium='302533 66463e 986742 c49c61'
reeds='1c5149 5a8b50 c2d86e'
gold='8c5433 c68a3c f8db83'
sun='6e3732 d08123 ffc931 fff07b'
wet='23484e 287070 52a989 7ab587'
bank='82ae72'
bright='c07127 fff390 fffecc'
crown=[
'153642 246054 388466 80b75d b9d969',
'214743 42734d 588748 a2c95c eded84',
'173a41 1b5954 278777 66b592 a8d878',
'214447 447857 68a657 a6cd63 e1ee8b']

def fungi(pos,r,yaw=0,sort=0):
    with local(pos,y=yaw,z=u(-.18,.18),s=r):
        c=['8b4631 f4a722 ffd641 fff79c','8d3c2c e98723 ffb42e ffed6d'][sort%2]
        pipe([(0,-.44,-.37),(0,-.23,-.13),(0,.08,0)],[.26,.19,.165],'9a694c ffe3a2',6)
        lathe(O,[(.17,-.065),(.74,.01),(.93,.13),(.86,.24),(.48,.46),(.12,.50)],
              ['9e6338','ffcf62','fff3ac',ramp(c,.65),ramp(c,.39),ramp(c,.52)],n=9,variation=.024)
        for a in [1.13,2.1,.34]:
            with local((.51*cos(a),.437,.51*sin(a)),y=-a,x=.08,z=-.47):
                post(O,.098,.013,'fff3a3',5)

def curtain(pos,h,w,c):
    x,y,z=pos;dx=u(-.56,.56);dz=u(-.43,.39);bend=u(-.3,.25)
    cc=ramp(c,u(.48,.87))
    pts=[];colors=[];fx=[];fs=[]
    for i in range(8):
        t=i/7;f=.91-.79*t
        p=vec(x+dx*t+.14*sin(t*5+bend),y-h*t,z+dz*t-.07*sin(t*6))
        b=vec(w*f*(.62+.35*(i%2)),0,bend*f)
        pts.extend([p-b,p+b])
        cs=mix(ramp(c,.19),cc,.17+t*.84)
        colors.extend([cs,tone(cs,.18)])
        fx.extend([(t*t*.9,.16)]*2)
        if i>0:fs.extend([(2*i-2,2*i,2*i+1),(2*i-2,2*i+1,2*i-1)])
    mesh(pts,fs,colors,fx,False)
    for j in range(2,8,2):
        sign=(-1)**(j//2)
        p=pts[j*2+int(sign>0)]
        blade(p,p+vec(sign*w*1.4,-.82,.12),w*.64,mix(cc,'dee777',u(.04,.34)),flow=j/10)

def leafcloud(pos,w,h,d,palette,hang):
    """Five painted planes under a broken fringe. No leaf billboards."""
    x,y,z=pos
    n=14;offset=u(0,.6);directions=ring2(n,offset)
    radii=[u(.83,1.13) for j in range(n)]
    rows=[];cs=[]
    for j,(s,t,k) in enumerate([(.24,-.22,.02),(.78,-.12,.19),(1,.20,.54),(.72,.67,.80),(.27,.94,1)]):
        pp=[];cc=[]
        for i,(a,b) in enumerate(directions):
            r=s*radii[i]*u(.93,1.08)
            pp.append((x+w*(r*a-.14*t),y+h*(t+u(-.14,.095)),z+d*b*r))
            cc.append(tone(ramp(palette,k-.09*a+.02*b),.05))
        rows.append(pp);cs.append(cc)
    sections(rows,np.array(cs),True,[(.07,.16),(.44,.16),(.74,.16),(.81,.16),(.76,.16)],True,.027)
    for i,(dx,dz) in enumerate(directions):
        a=np.array(rows[2][i]);b=np.array(rows[2][(i+1)%n])
        v=vec(dx,0,dz)
        q=(a+b)*.5+v*u(.08,.5)
        q[1]-=u(.12,.54)
        col=ramp(palette,u(.5,.91))
        polygon([a+Y*.26,b+Y*.17,q],[color(col),ramp(palette,.76),ramp(palette,.31)],fx=(.55,.16))
        if i%2==0 and hang:
            for m in range(R.randint(1,3)):
                t=u(.15,.85)
                curtain(a*t+b*(1-t),hang*u(.35,1),u(.12,.30),palette)
    # Break the large contour into flecks and leaf sprays at the perimeter.
    for i in range(0,n,2):
        a=np.array(rows[2][i]);b=np.array(rows[2][(i+1)%n])
        for j in range(6):
            t=(j+.2)/6
            p=a*t+b*(1-t)
            d=vec(directions[i][0],u(-.6,.24),directions[i][1])
            p-=d*.12
            q=p+d*u(.44,1.08)+vec(u(-.24,.24),-.08,u(-.24,.24))
            blade(p,q,u(.19,.38),[ramp(palette,.36),ramp(palette,u(.62,.95))],normal=Y,flow=.62)
    for j in range(76):
        i=R.randrange(n);k=R.choice([2,2,2,3])
        a=np.array(rows[k][i]);b=np.array(rows[k][(i+1)%n]);p=np.array(rows[k+1][i])
        t=u(0,1);q=a*t+b*(1-t);c=u(0,.76)
        q=q*(1-c)+p*c+Y*.09+vec(directions[i][0],0,directions[i][1])*.09
        w=u(.13,.49);ang=offset+i*tau/n
        e=vec(-sin(ang),u(-.4,.55),cos(ang))*w
        m=vec(cos(ang),-.53,sin(ang))*w*.61
        polygon([q-e,q+m,q+e,q-.36*m],tone(ramp(palette,u(.55,1)),.09),fx=(.7,.16))

def tree():
    part('Heartwood')
    # One sinuous trunk. The outside furrows continue into the exposed roots.
    trunk=[(0,-.12,0,4.95),(-.36,1.05,0,4.56),(-.8,3.6,.08,3.12),(.25,6.2,.18,2.77),(.82,8.65,-.5,2.09),(-.31,11,-1.22,1.39),(-1.3,13.7,-1.5,.84),(-.39,16.8,-.44,.23)]
    pipe(trunk,None,bark,n=18,s=2,flute=.18,variation=.044)
    roots=[
     [(-.8,6.2,.5,1.23),(-1.56,3.7,1.4,1.7),(-3.5,1.4,2.01,1.94),(-5.4,.89,2.77,1.34),(-7.4,.87,4.9,1.28),(-9.85,.1,6.47,.44),(-10,.01,6.72,.15)],
     [(-1,7,-1.7,.75),(-2,3,-2,1.42),(-3,1.51,-4,1.66),(-5.25,1.15,-5.87,1.45),(-5.9,.65,-8.5,1),(-6,.05,-9.54,.37)],
     [(1.41,8.5,-1,.41),(2.93,4.4,-1,1.36),(3.2,2.5,-3,1.71),(4.4,1.2,-5.9,1.18),(6.5,.76,-7.5,1.03),(6,.06,-9.43,.21)]]
    for j,points in enumerate(roots):
        pipe(points,None,'50423c 7c533d 6a453e 46373b 204246',n=10,s=2,flute=.11)
        q=np.asarray(points,float);q[:,1]+=q[:,3]*.76
        q[:,3]*=.43
        pipe(q,None,'555541 88934d adc260 577449 274a41',n=6,s=2,squash=.82)
    R.seed(280)
    for i in range(12):
        a=i*tau/12
        branch=[]
        for j,(x,y,z,r) in enumerate(trunk[:6]):
            t=a+j*.21
            rr=r*u(.74,.92)
            branch.append((x+rr*cos(t),y,z+rr*sin(t),(.2+.19*r)*u(.58,1.12)))
        pipe(branch,None,choice([cambium,wood,shade,bark]),n=7,s=2,flute=.1)
        for line in [0,.56]:
            path=[]
            for j,(x,y,z,r) in enumerate(branch):
                angle=a+j*.21+line
                path.append((x+r*.90*cos(angle),y,z+r*.90*sin(angle),(.014 if j in [0,5] else u(.05,.17))))
            pipe(path,None,choice(['2c323c 553f40 a57249 5e4b41','2f4840 5f662b 939942 45604a']),n=4,s=2,cap=False)
    R.seed(171)
    arms=[
      [(.61,6.0,-.4,1.78),(-1.15,8.4,.66,1.16),(-4.76,9.53,1.05,1.13),(-6.5,10.42,.97,.82),(-7.9,12.68,1.67,.52),(-9.4,13.45,1.5,.14)],
      [(1,6.1,-.3,1.34),(3.52,6.56,-.65,1.23),(6.25,8.65,-1.16,1.10),(6.3,10.91,-1.46,.69),(8.81,12.8,-.45,.43),(10.57,13.84,.2,.14)],
      [(-.8,9.6,-.45,.96),(-2.4,11.96,1.11,.85),(-1.63,14.35,2.04,.56),(1.4,16.26,3.5,.17)],
      [(-1.5,6,-.82,1.29),(-3.69,7.74,-2.8,1.03),(-5.18,9.83,-5.2,.72),(-7.1,12.4,-6.3,.22)],
      [(1.1,7,-.2,1.1),(2.2,9.3,2.69,.88),(4.22,10.41,4.79,.93),(6.6,12.8,5.8,.12)],
      [(.9,8,-1.08,1.3),(3.28,9.6,-4.16,.98),(4.8,11.4,-5.1,.56),(6.4,12.3,-6.9,.18)],
      [(-2.8,9.2,1,.85),(-3.88,9.9,3.44,.82),(-6.2,10.5,5.2,.57),(-7.39,11.5,5.54,.14)]]
    for j,path in enumerate(arms):
        pipe(path,None,bark,n=9,s=2,flute=.11)
        q=np.array(path,float);q[:,1]+=q[:,3]*.73;q[:,3]*=.36
        pipe(q,None,shade,n=6,s=2)
        tip=q[-2,:3]
        pipe([tip,tip+vec(-1.45,1.53,-.6),tip+vec(-1.12,3,-1)],[.45,.31,.055],wood,6)
    # Hollow and rolled, moss-rimmed knot face down the south causeway.
    with local((-.12,3.68,3.29),y=.09,z=-.18):
        with local(x=pi/2):
            lathe(O,[(1.63,-.5,2.21),(1.52,.36,2.14),(1.18,.56,1.79),(.89,.24,1.47),(.67,.11,1.21)],
                ['3d2e35','67443b','89604a','463037','182733'],12)
        loop((0,0,.565),1.10,.112,'674231 95ac54',n=20,axis='z',radius2=1.71)
        with local((.05,-.13,.58)):
            lozenge(O,.88,1.24,'312e31 173839 664b32')
            lozenge((0,.06,.01),.44,.64,'edad30 fff797',fx=(0,.87))
        for k in [-1,1]:
            pipe([(k*.9,.77,.56),(k*.65,1.13,.8),(k*.18,1.86,.2)],[.07,.044,.03],gold,n=5)
    part('BracketFungi')
    for j,(x,y,z,r) in enumerate([(-2.65,3.9,2.2,1.2),(-3.26,3.45,2.3,.76),(-2.2,3.04,2.73,.65),(2.1,2.5,2.5,1.22),(2.72,2.17,2.13,.76),(1.78,1.81,3.42,.82),(1.05,6.28,2.61,.94),(1.84,6.77,2.16,.57),(-4.8,9.57,2.1,.58),(-6.0,9.77,1.68,.83),(-5.55,10.21,1.76,.57),(5.6,8.63,-.34,.8),(5.4,8.05,-.006,.62)]):
        fungi((x,y,z),r,u(-.65,.65),j)
    # Fine bronze lichen follows the exposed knees down to the water.
    for j in range(32):
        a=u(0,tau)
        r=u(4.7,5.3)
        x,z=cos(a),sin(a)
        pipe([(x*2.55-.7,u(2.2,4.95),z*2.42),(x*3.9-.35,1.06,z*4),(x*4.5,.28,z*4.55),(r*x,.01,r*z)],
             [u(.01,.12),u(.1,.24),u(.10,.19),.018],
             choice(['594539 846041 6f8b46 649047','584337 a38350 78543d 413b35']),4,s=2,cap=False)
    R.seed(515)
    part('CoverCanopy')
    clusters=[
    (-6,11.2,-5.4,4.8,3.3,4,2,3.3),(3.6,11.4,-5.46,6,3.4,4.4,0,3.5),
    (-1.3,13.7,-2,5.8,4,5.1,2,3.22),(-7.8,12.13,1.5,4.97,3.13,4.6,0,5.1),
    (7.97,11.19,-.52,4.74,3.05,4.54,2,5.26),(-6.62,10.58,5.3,3.61,2.67,3.17,1,3.41),
    (4.9,11.58,5.3,4.27,2.9,3.53,3,4.27),(-1,13.36,3.2,5.55,3.51,4.5,0,3.76),
    (-4.72,15.28,-.31,4.55,3.26,3.88,3,2.68),(3.25,14.53,-1.45,5.53,3.21,4.03,1,2.08),
    (-.29,16.83,.43,4.53,3.18,4.65,1,1.17),(-2.6,17.36,2.12,3.11,2.18,2.33,3,1.01)]
    for x,y,z,w,h,d,p,q in clusters:leafcloud((x,y,z),w,h,d,crown[p],q)
    for j,(x,y,z) in enumerate([(-7,10,4.6),(4.2,11.2,6.4),(8.7,11.2,.38),(-1.6,12.9,4.49),(-9,11,2.3),(7.87,10.64,3)]):
        h=u(1.8,4.6)
        pipe([(x,y,z),(x-.36,y-h*.45,z+.16),(x-.52,y-h,z)],[.055,.041,.032],'825f42 5b5946',4,cap=False)
        lantern((x-.52,y-h-.4,z),.82,'544334 b38c40',bright)


def make():
    reset('Warren',519)
    grid=box_grid('bog')
    def tint(x,z,c,d):
        c=mix(c,'335547',.6*smooth((9-hypot(x,z))*.22))
        return mix(c,'a1af64',.2+.1*cos(3*x))
    ground(15.8,15.8,'465e54 789b61 adc373 c5d182','223341 365348 6b7951 95ae69',shape=2.42,painter=tint)
    part('Bog')
    patch(grid,'%',.013,wet,bank,.53,(.05,.39),.085)
    R.seed(313)
    for x,z,k in spots(grid,'%'):
        if R.random()<.33:
            with local((x,.026,z),y=atan2(x,z)):
                f=u(.27,.76)
                brush(O,f,u(.032,.096),choice(['86bd8a','408b79','519684','267568','94b674']),fx=(.1,.39))
                brush((.10,.003,.17),f*.67,.031,'b1daad',fx=(.05,.39))
        if R.random()<.11:sheen((x,.027,z),u(.4,1.02),.61,'a3d8b0')
        if R.random()<.045:
            for j in range(3):
                r=u(.11,.38)
                q=vec(x+u(-.4,.4),.026+j*.005,z+u(-.32,.32))
                p=[[0,0,0]]+[[r*cos(a),.008,r*sin(a)] for a in rng(.33,tau,8)]
                with local(q,y=u(-2,2)):
                    polygon(p,tone(choice(['bbd068','66a963','508c5a'])))
                if r>.26 and j==1:flower(q+Y*.06,.24,'d38755 ffe5a2 fffdef')
    part('Causeways')
    for x,z,k in spots(grid,':'):
        with local((x,.023,z),y=u(-.38,.38)):
            rock((0,-.15,0),u(.46,.69),u(.13,.21),u(.46,.71),'485844 99945e d0be82',6,.82,rough=.12)
    R.seed(44)
    part('Knees')
    for x,z in [(8.64,3.47),(-7.4,9.76),(5.7,11.24)]:
        h=u(2.32,4.24)
        pipe([(x,-.24,z,1.23),(x+.2,h*.38,z+.1,1),(x-.22,h*.81,z-.12,.55),(x-.14,h,z,.6)],None,wood,9,flute=.14)
        rock((x-.11,h-.07,z),.61,.28,.58,shade,7,.76)
        for j in range(3):fungi((x-.17+j*.29,h*.66-j*.28,z+.52),.56-j*.08,0,j)
        for r in [1.46,1.8]:
            loop((x,.032,z),r,.044,'7cb799',(.33,2.91),n=12,radius2=r*.8)
        spray((x,h,z),.78,reeds)
    part('Wetland')
    for x,z,k in spots(grid,'.'):
        rad=hypot(x,z)
        if rad>14.93:continue
        if R.random()<.24:
            thicket((x,-.07,z),.53,.57,3,u(.43,1.11),reeds,bright,.11)
        if R.random()<.088:
            rock((x,-.16,z),.73,u(.26,.61),.62,'334348 607b58 8db45d',6)
    for x,z,k in spots(grid,'%'):
        if (x+z)%3==0 and R.random()<.21:
            spray((x,.02,z),u(.42,1.12),reeds,6,width=.13)
    for x,z in [(-6.6,9.3),(6.1,8.9),(11,3),(7,-7.8),(-7.9,-6.7),(3.5,6)]:
        thicket((x,.03,z),.51,.53,7,1.42,'235341 7eb043 e4e873','f7ac44 fff994',.17)
        for t in range(3):
            a=vec(x+u(-.48,.48),.012,z+u(-.51,.51))
            b=a+vec(-.21,u(.98,1.79),.17)
            pipe([a,b],[.033,.016],'355d3d 82a33b',4,cap=False)
            pipe([b,b+vec(-.16,.46,.12)],[.115,.026],'da7d20 ffc32a fff47b',5)
    R.seed(186)
    tree()
    finish()
if __name__=='__main__':make()

