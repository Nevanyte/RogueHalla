"""The Three Mouths. A split basalt rim above three irregular runs of magma."""
from land import *
from scipy.ndimage import distance_transform_edt

basalt='2c293a 4e4050 776165 957169'
smoke='31283e 514256 755161 9f655a'
fire='c53523 f85b24 ff942f ffd358 fff2a2'
heat='9d2726 e54824 ff7f2e ffd977'
ore='292834 62414c 995543 dc7644'
iron='33283a 584253 775453'
brass='713c36 b5653a e6a34f f2d388'
drought='863a2e db692b f7bc5b'
flame=(0,.93)

def drop(z):
    return .036+1.16*(1-smooth((z-9)/2.2))+2.12*(1-smooth((z-6.7)/2.38))+2.87*(1-smooth((z-3.3)/2.63))
def elevation(x,z):
    a=atan2(z,x)
    r=max(abs(x),abs(z),.65*(abs(x)+abs(z)))
    h=8.95*(1-smooth((r-4.61)/6.82))+.25
    h*=1+.06*sin(7*a)+.047*cos(12*a)+.04*sin(3*x-2*z)
    if z>2:h=min(h,drop(z)+1.47+1.2*sat((abs(x)-6)*.75))
    return h

def cone():
    grid=box_grid('volcano')
    wet=set('~O');solid=set('X#H')
    def at(i,j):
        return grid[j][i] if 0<=i<22 and 0<=j<22 else '.'
    positions={};types={}
    for j in range(23):
        for i in range(23):
            types[i,j]=ns=set(at(i+dx,j+dz) for dx,dz in [(-1,-1),(-1,0),(0,0),(0,-1)])
            x=i-11;z=j-11
            if j<22:x+=u(-.24,.24);z+=u(-.17,.17)
            lava=bool(ns&wet)
            if lava:h=drop(z)
            elif '.' in ns:h=-.11
            else:h=elevation(x,z)+u(-.39,.41)
            positions[i,j]=vec(x,h,z)
    for tag,title in [(wet,'Caldera'),(solid,'ThreeTiers')]:
        part(title)
        P=[];C=[];F=[]
        for j in range(22):
            for i in range(22):
                if at(i,j) not in tag:continue
                off=len(P)
                for a,b in [(i,j),(i,j+1),(i+1,j+1),(i+1,j)]:
                    ns=types[a,b];q=positions[a,b];x,y,z=q
                    P.append(q)
                    if tag==wet:
                        # Edges cool to vermilion. Broken bands of hotter rock catch the light.
                        glow=.25 if ns&solid else (.45+.47*(.5+.5*sin(x*1.44+z*2.5+sin(z*1.6))))
                        c=ramp(fire,glow)
                    else:
                        c=ramp(smoke,y/10)
                        if ns&wet:c=mix(c,'fc632a',.73)
                        elif y>6.8:c=mix(c,'f0915e',.34)
                    C.append(c)
                if (i+j)%2:F.extend([(off,off+1,off+2),(off,off+2,off+3)])
                else:F.extend([(off+1,off+2,off+3),(off+1,off+3,off)])
        mesh(P,F,C,fx=(.5,.94) if tag==wet else None,flat=tag!=wet,variation=.028)
    part('Basalt')
    hot=np.array([[c in wet for c in row] for row in grid])
    dist=distance_transform_edt(1-hot.astype(float))
    for x,z,k in spots(grid,'X#H'):
        j=int(z+10.5);i=int(x+10.5)
        rr=hypot(x,z)
        close=dist[j,i]<1.34
        if not close and R.random()<.38:continue
        y=elevation(x,z)
        if close:y=min(y,drop(z)+1.15)
        r=u(.43,.69) if close else u(.57,1.42)
        rise=u(.28,1.33)
        if k=='H':rise+=u(.5,2.37)
        if z>3 and k=='#':rise*=.43
        h=max(1.4,rise+2.36)
        dx=x/rr;dz=z/rr
        pal=choice([basalt,smoke,'302936 443747 665563 827074'])
        if close:pal='792e32 cd5434 713d42 764747 c67653'
        with local((x,max(-.085,y-2.48),z),y=atan2(dx,dz)):
            height=h if y>2.5 else max(.3,y+rise-.12)
            shape=[(xx*u(.86,1.14),zz*u(.85,1.15)) for xx,zz in ring2(choice([5,6]),u(0,1))]
            w=r*u(.58,.95);d=r*u(.94,1.47)
            lathe(O,[(w,0,d),(w*.87,height*.84,d*.84,.04,-.12),(w*.54,height,d*.54,.04,-.26)],
              [ramp(pal,.13),ramp(pal,.62),tone(ramp(pal,.96))],shape=shape,variation=.063)
            if close:
                # Tear of molten rock catching on a clinker at the lip.
                pipe([(-.3*w,height*.17,.84*d),(.17*w,height*.39,.91*d),(-.16*w,height*.61,.88*d),(.36*w,height*.81,.68*d)],[.02,.055,.028,.002],'e7492e ffd244 f96827',3,cap=False,fx=flame)
    # Basalt ribs rear up at the north lip, keeping all three outlets unobstructed.
    for j in range(19):
        a=pi+.08+j*(pi-.15)/18
        dx,dz=cos(a),sin(a)
        r=6.6+u(.15,1.16)
        h=u(4.4,7.4)+2.2*sat(-dz)
        with local((r*dx,3,r*dz),y=atan2(dx,dz),z=u(-.21,.2)):
            w=u(.64,1.21)
            lathe(O,[(w*1.47,0,1.34),(w,h*.74,.83,0,.16),(w*.62,h,.54,.02,.51)],
                  ['443047','72515b',choice(['c17e5d','e49b6b','966361'])],n=6,phase=.24,variation=.09)
            if j%3==1:
                lathe((.42,0,-.77),[(1,0),(.68,h*.63),(.21,h*.82)],'683a3c a45442 ed9158',5)
    part('Light')
    for j in range(52):
        a=u(0,tau);r=u(.3,4.17);x,z=r*cos(a),r*sin(a)-.32
        with local((x,drop(z)+.045,z),y=atan2(x,z)):
            brush(O,u(.21,.81),u(.04,.16),choice(['fff5ad','feae39','dc4027']),fx=flame)
    for xx,zz,r in [(-2.42,-.9,.93),(1.51,1.54,.54),(2.7,-1.12,.83),(-.48,-2.4,.61)]:
        rock((xx,6.12,zz),r,.29,r*.77,'bc3426 7b3535 472837',6,.69)
        loop((xx,6.255,zz),r+.15,.084,'ffe874',angles=(.2,4.44),n=12,radius2=r*.86,fx=flame)
    paths=[[(0,6.204,3),(-.2,6.04,4),(-.14,4.54,5),(.2,3.42,6.16),(.24,3.16,7.31),(0,1.37,8.9),(0,.64,10),(0,.085,11.25)]]
    for sign in [-1,1]:
        paths.append([(3*sign,6.215,2.16),(4*sign,6.18,3.64),(5.47*sign,4.56,5.02),(6.43*sign,3.43,6.11),(7*sign,3.31,7),(7*sign,2.32,8),(7*sign,1.39,9.02),(7*sign,.71,10.1),(7*sign,.12,11.22)])
    for ps in paths:
        for j in [-1,0,1]:
            rows=[];cc=[]
            for a,x in enumerate(curve(ps,3)):
                x[0]+=j*.53+.062*sin(j+.92*a)
                x[1]+=.067
                w=.05+.104*(sin(a*.83+j)*.5+.5)
                rows.append([x-X*w,x+X*w])
                cc.append(ramp('ff9d21 fff091 fffbe0',.5+.5*cos(.5*a+j*3)))
            sections(rows,np.array(cc),False,fx=(.27,.96),closed=False)


def streams():
    # These three removable samples start on the prescribed 2-wide outlets.
    # Exterior bends are seed-dependent in the game.
    paths=[
     [(-7,10.94,1.05),(-7.48,12.12,.98),(-9.44,13.84,1.06),(-12.38,14.32,.83),(-13.69,15.38,.92),(-14.18,17.36,1.12)],
     [(0,10.93,1.06),(.19,13.47,1.06),(-.64,15.68,.93),(-.55,17.49,1.22),(1.24,19.46,1.14),(1.38,21.72,.94),(-.68,23.82,1.18)],
     [(7,10.94,1.05),(8.06,12.88,.84),(9.6,13.86,.93),(12.8,14.39,1.03),(14.2,16.14,1.29),(14.02,18.66,1.22)]]
    part('ThreeRivers')
    for i,path in enumerate(paths):
        pts=curve(path,4)
        rows=[];cs=[];FX=[]
        for k,(x,z,r) in enumerate(pts):
            dx,dz,_=pts[min(len(pts)-1,k+1)]-pts[max(0,k-1)]
            side=unit(vec(dz,0,-dx));row=[];c=[]
            for e,j in enumerate([-1.32,-1,-.67,-.15,.24,.78,.98,1.33]):
                p=vec(x,.041,z)+side*(r*j+u(-.064,.064));p[1]+=([-.02,.008,.014,.016,.018,.014,.008,-.02][e])
                row.append(p)
                c.append(ramp(heat,.5+.24*sin(j*5+k*.92)+.19*cos(j*4+k*.5)) if 0<e<7 else ramp(ore,.45))
                FX.append((e/9,.91))
            rows.append(row);cs.append(c)
            if k and k%2==1:
                for s in [-1,1]:
                    p=vec(x,-.11,z)+side*s*(r+u(.29,.57))
                    rock(p,u(.25,.53),u(.24,.65),u(.3,.8),'972f28 6d383e 5b4554',5,.64)
        sections(rows,np.array(cs),False,fx=FX,closed=False)
        x,z,_=pts[-1]
        dims=[(2.26,1.61),(3.29,2.12),(2.77,1.71)][i]
        rr=ring2(20,.57)
        rim=[vec(a*u(.85,1.13)*dims[0],0,b*u(.89,1.13)*dims[1]) for a,b in rr]
        with local((x,.064,z)):
            rows=[];cs=[]
            for m,v in enumerate([1.12,.96,.75,.42,.04]):
                rows.append([q*v+Y*(m*.006) for q in rim])
                cs.append([tone(ramp(fire,[.03,.29,.6,.49,.9][m]+u(-.13,.14)),.05) for q in rim])
            sections(rows,np.array(cs),'top',fx=flame)
            for j,p in enumerate(rim):
                if not 1.08*pi<j/20*tau<1.68*pi:
                    rock(p*1.12-Y*.17,.38,u(.22,.59),.48,'aa3927 72393b 53404c',5,.62)
            for j in range(12):
                brush((u(-1,1),.052,u(-.91,.89)),u(.26,.81),u(.025,.12),'ffe176',fx=flame)
def branches(x,z,h):
    with local((x,-.1,z),y=u(-.98,.49),s=h):
        pipe([(0,0,0),(-.12,.38,.05),(-.04,.58,0),(-.21,.79,.12),(-.23,1,.16)],[.126,.088,.063,.043,.012],'342733 473441 76463c aa6541',6)
        for p in [[(-.066,.45,0),(.22,.65,0),(.31,.86,-.14)],[(-.12,.36,.04),(-.38,.5,-.12),(-.49,.67,-.11)],[(-.186,.79,.06),(-.32,.89,.11),(-.49,.91,.18)],[(.21,.63,0),(.39,.69,.17),(.49,.75,.16)]]:
            pipe(p,[.045,.031,.003],'362731 734437 b76c45',4)
def make():
    reset('Scorch',27)
    def tint(x,z,c,d):
        f=1
        for px,pz in [(0,22),(-14,17),(14,18)]:
            f=min(f,hypot(px-x,pz-z)/6)
        c=mix(c,'c1694a',.8*(1-smooth(f)))
        # A leeward drift of cooled ash at each bell. Three pale landings give
        # the wandering fire hero a readable value break from the distant lava.
        for bx,bz,sign in [(-11.892,11.73,-1),(4.691,13.161,1),(11.942,11.49,1)]:
            side=(x-bx)-.57*sign*(z-bz)
            r=hypot(side/3.01,(z-bz)/3.82)
            r+=.075*sin(x*2.18+.68*z)+.127*cos(z*2.2+.53*x)
            c=mix(c,'d7b8a3',.825*(1-smooth((r-.16)*.869)))
        return c
    ground(19.9,20.15,'4d3e50 695161 976859 b6835c','352b3d 523446 9c5e4d',3.1,1.2,tint,center=(0,7.09),depth=1.86)
    part('Scoria')
    for j in range(100):
        a=u(0,tau);r=u(11,14.6)
        x=r*cos(a);z=r*sin(a)
        if z>10 or z< -11.5:continue
        w=u(.49,1.79)
        rock((x,-.17,z),w,w*u(.35,1.35),w*u(.66,1.02),choice([basalt,ore,smoke]),n=6,cut=u(.36,.97),rough=.25)
    for j in range(146):
        x,z=u(-18.6,18.7),u(-9.4,25.6)
        if max(abs(x),abs(z))<12:continue
        if (abs(x/19)**3.1+abs((z-7)/19.4)**3.1)>.93:continue
        if z>10 and (abs(x)<3.7 or 11<abs(x)<17 and z<20 or 5<abs(x)<12 and z<15.4):continue
        brush((x,.006,z),u(.17,.93),u(.05,.24),tone(choice(['86534e','bb7a50','b17e61','7f5149'])),tilt=u(-.7,.6))
        if j%3==1:
            thicket((x,-.05,z),.73,.78,3,.68,drought)
        if j%4==0:rock((x,-.12,z),.52,u(.2,.55),u(.26,.72),basalt,6)
    part('CinderedGrove')
    for x,z,h in [(-14.6,6.6,3.6),(-14,4.5,5.1),(-16.35,5.2,3.8),(12,8.14,5.1),(14,8.8,3.61),(-6.9,19.7,3.21),(10.4,20.3,2.7)]:
        branches(x,z,h)
        thicket((x,0,z),1.31,.79,8,.56,drought)
    # Furnace bells in a broken arc, hung by the watchers of each stream.
    part('KilnBells')
    for x,z in [(-9.8,11.32),(2.1,12.62),(9.92,11.72)]:
        with local((x,0,z),y=u(-.29,.24),z=u(-.09,.09)):
            lathe(O,[(.61,0),(.45,.76),(.35,2.96),(.4,3.02),(.22,3.27)],iron,6)
            for t in [.63,2.46,2.72]:post((0,t,0),.47,.15,brass,6)
            beam((-.5,2.77,0),(1.66,2.77,0),.16,.21,brass)
            pipe([(1.29,2.79,0),(1.29,2.32,0)],.045,brass,4)
            lathe((1.29,1.3,0),[(.48,0),(.49,.12),(.36,.23),(.29,.75),(.24,.91),(.1,1)],brass,8)
            gem((1.29,1.22,0),.27,.42,.27,'e97234 fff098',fx=flame)
            flagpatch((0,2.48,.44),.48,1.24,'7c2430 ce4131 f98137',.66,-.41,.059)
        thicket((x,0,z),.5,.5,4,.64,drought)
    R.seed(886);cone();streams()
    part('Scoria')
    for j in range(604):
        x=u(-18.5,18.5);z=u(-11.9,25.36)
        if max(abs(x),abs(z))<10.847:continue
        if (abs(x/19.54)**3.1+abs((z-7)/19.9)**3.1)>.931:continue
        if z>10 and (abs(x)<3.89 or 10.7<abs(x)<17.1 and z<20.86 or 4.91<abs(x)<12 and z<15.66):continue
        if j%7==2:
            rock((x,-.105,z),u(.14,.38),u(.166,.421),u(.123,.33),smoke,n=5)
        elif j%11==1:
            spray((x,-.052,z),u(.45,.763),'872e2b c05d31 f3933e',n=5,slope=(.71,0))
        else:
            brush((x,.014,z),u(.116,.536),u(.016,.119),tone(choice(['93554c','ca7649','82524c','6b4542'])),u(-.4,.4))
    # Fine skips of old pumice left where the ash thins out.
    R.seed(906)
    for bx,bz,sign in [(-11.892,11.73,-1),(4.691,13.161,1),(11.942,11.49,1)]:
        for i in range(38):
            a=u(0,tau)
            r=u(.21,1.02)
            z=r*2.22*sin(a)
            x=r*1.946*cos(a)+.57*sign*z
            if abs(x)+abs(z)<.71:continue
            brush((bx+x,-.013+.0004*i,bz+z),u(.057,.315),u(.023,.081),choice(['b98874','b59c8b','ddbea6','cd9874','dfac8a']),u(.17,.52)*-sign)
    finish()
if __name__=='__main__':make()

