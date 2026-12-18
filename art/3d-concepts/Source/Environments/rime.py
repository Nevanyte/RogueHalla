"""The White Vault • wind-scoured stone and a single winter road."""
from masonry import *
from scipy.ndimage import label
ice='204671 2888ba 51d1e4 92eff5 e8ffff'
floe='3974a2 7bbdd8 94d6ee c1e8fb'
wall='213450 374664 5075a0 759cbf'
rockpal='27354f 3d506a 536c87 819ab0'
blue='203259 28699c 56b0dc'
snow='81a6c9 c0d7e8 e5f2f3 fffdf0'
metal='253c52 426071 7796a2'
copper='694747 b07549 efc076'
pine='152b42 1c454d 387068 557f78'
white='b9e5f8 e5ffff'

def berg(pos,w,h,d,shift=(0,0),n=9,cover=.72,color=rockpal):
    """Snow at different altitudes on the windward and sheltered faces."""
    pos=np.array(pos)
    angle=u(0,.71)
    rad=ring2(n,angle)
    noise=[u(.77,1.21) for i in rad]
    cr=[u(-.145,.13) for i in rad]
    corners=[]
    for i,(t,r) in enumerate([(0,.89),(.29,1),(.63,.61),(.92,.29),(1,.135)]):
        P=[]
        for j,(x,z) in enumerate(rad):
            y=t+(0 if i==0 else cr[j]*(.94 if i<3 else .31)+u(-.033,.033))
            f=r*noise[j]*u(.76,1.14)
            P.append(pos+vec(x*w*f+shift[0]*t,h*y,z*d*f+shift[1]*t))
        corners.append(P)
    cc=[]
    for i,row in enumerate(corners):
        cc.append([tone(ramp(color,[.05,.29,.48,.7,1][i]),.066) for p in row])

    # Paint a hard broken snowline and tapered white runnels on individual faces.
    l1=[];l2=[];l3=[]
    for j,(x,z) in enumerate(rad):
        k=sat((cover-.46)*2+.26-.17*x+u(-.35,.18))
        s1=corners[1][j]*(1-k)+corners[2][j]*k
        l1.append(s1+vec(.059*x,.031,.059*z))
        l2.append(corners[3][j]+vec(x*w*.066,.085,z*d*.066))
        l3.append(corners[4][j]+vec(.046*x,.087,.046*z))
    sections([corners[0],corners[1],l1],np.array(cc[:3]),'bottom',variation=.066)
    sections([l1,l2,l3],['96b8d9','e4f2f6','fffef6'],'top',variation=.037)
    for i in range(n):
        j=(i+1)%n
        a,b=l1[i],l1[j]
        q=corners[1][i]*.6+corners[1][j]*.4
        p=(a+b)*.5
        if R.random()<.77:
            tip=q*.59+p*.41+vec(rad[i][0]*.2,.031,rad[i][1]*.2)
            polygon([a,tip,b],['ccdfed','6387ab','d8e8f1'])
        if h>6:
            for t in [.23,.69]:
                f=corners[1][i]*(1-t)+corners[1][j]*t
                q=corners[0][i]*(1-t)+corners[0][j]*t
                offset=vec(rad[i][0],0,rad[i][1])*.142
                polygon([q+offset,f+(a-b)*.037+offset,a*(1-t)+b*t+offset,f-(a-b)*.031+offset],
                  ['253651','4e7194','83b2cf','587da0'])
def shard(pos,r,h,lean=0,ang=0,c=ice):
    with local(pos,y=ang,z=lean):
        lathe(O,[(r*.83,0),(r,h*.26),(r*.70,h*.82),(.025,h,r*.052,r*.24,0)],c,n=5,phase=.32,variation=.085)
        polygon([(0,h*.18,r*.93),(.18*r,h*.71,r*.83),(-.125*r,h*.88,r*.63)],'c0fcff',fx=(.04,.82))
def pine_tree(pos,h):
    with local(pos,y=u(0,tau),s=h):
        pipe([(0,0,0),(.021,.42,.03),(.09,.93,.055)],[.042,.027,.009],'21263e 3a3843 60525d',5)
        for j in range(5):
            y=.19+j*.143
            w=.282*(1-.158*j)
            tip=vec(.07*(y+.2),y+.281-.02*j,.056*y)
            pts=[];cs=[];faces=[]
            for i,(x,z) in enumerate(ring2(9,.4*j)):
                r=w*u(.8,1.14);q=vec(x*r+.06*y,y+u(-.052,.036),z*r+y*.058)
                a=vec((x*.53-z*.23)*r,.093,(z*.53+x*.23)*r)*1
                v=vec((x*.53+z*.23)*r,.093,(z*.53-x*.23)*r)
                pp=vec(.06*y,y,.058*y)
                m=pp+a;n=pp+v
                k=len(pts);pts+=[tip,m,q,n]
                faces.extend([(k,k+1,k+2),(k,k+2,k+3)])
                cs+=[ramp(pine,.84),ramp(pine,.57),ramp(pine,.15),ramp(pine,.4)]
                if i%3!=1:
                    k=len(pts)
                    pts.extend([tip+Y*.017,.74*m+.26*q+Y*.012,.17*tip+.83*q+Y*.016,.74*n+.26*q+Y*.013])
                    faces.extend([(k,k+1,k+2),(k,k+2,k+3)])
                    cs+=list(map(color,['eef6f6','c7ddec','95b2ce','f6faff']))
            mesh(pts,faces,cs,fx=(.27,.14))
            lathe((y*.061,y+.033,y*.061),[(w*.686,0),(.02,.238-.018*j)],pine,n=7,cap=False)
def grotto():
    grid=box_grid('cave')
    part('TheMere')
    lake=['.'*37 for _ in range(37)]
    # A detachable near edge. The separate lake starts three dry tiles from the door.
    outline=[(-14,19.7),(-12.2,18.6),(-8,18.4),(-5,18.68),(-2,17.73),(-.5,17.52),(3.5,17.7),(7,18.6),(10,18.8),(13,19.74),(12,20.84),(7.5,21.26),(2,21.48),(-3.4,21.36),(-9.2,20.97)]
    # A radial water wash contained by the shelf edge.
    cells=[];cols=[]
    for r in [1,.92,.61,.18]:
        row=[];cc=[]
        for x,z in outline:
            row.append((x*r,.012,19.62+(z-19.62)*r))
            cc.append(tone(ramp(floe,r*.82)))
        cells.append(row);cols.append(cc)
    sections(cells,np.array(cols),'top',fx=(.27,.37))
    for i in range(37):
        z=u(18.58,20.83);x=u(-8.2,8.22)
        sheen((x,.024,z),u(.39,1.14),.51,'c9f4ff')
    for x in [-7,-2,3.6,8]:
        points=[(x,.026,18.94),(x+1.43,.027,19.32),(x+.53,.028,19.69),(x+1.48,.03,20.72)]
        pipe(points,[.005,.063,.041,.004],'5c92bb e5ffff',n=3,cap=False)
    part('GlacialFloor')
    patch(grid,'=',.028,floe,'bcebf4',.33,(.05,.37),.052)
    for x,z,k in spots(grid,'='):
        if R.random()<.29:brush((x,.036,z),u(.136,.56),u(.026,.107),'c0e2f3',tilt=u(-.24,.38))
        if R.random()<.07:
            pipe([(x-.46,.045,z-.33),(x+.09,.045,z+.05),(x+.06,.045,z+.16),(x+.54,.045,z+.39)],[.006,.041,.026,.003],'5483a5 ccedf7',3,cap=False)
    part('HeartIce')
    # Free rock groups and the shoulders of the entrance follow the inside of the wall.
    bodies=np.array([[c=='R' or c=='#' and max(abs(a-14),abs(b-14))<14 for a,c in enumerate(row)] for b,row in enumerate(grid)])
    labs,n=label(bodies)
    for i in range(1,n+1):
        zz,xx=np.where(labs==i)
        x,z=(max(xx)+min(xx))/2-14,(max(zz)+min(zz))/2-14
        w,d=(max(xx)-min(xx)+1)*.54,(max(zz)-min(zz)+1)*.54
        h=u(1.84,3.81)
        berg((x,-.11,z),w,h,d,(u(-.27,.31),u(-.26,.29)),6,.5,wall)
        if i%3!=0:shard((x+w*.31,h*.27,z+.23),.53,h*.74,.23,.93)
    part('BlueVault')
    for j in range(4):
        with local(y=j*pi/2):
            for s in [-1,1]:
                a=1.5 if j==0 else 0
                l=14.5-a
                q=(14.5+a)*.5
                block((q*s,1.121,14),(l,2.36,1.03),wall,.014)
                for x in np.arange(a+.47,14.45,1.114):
                    w=u(.79,1.22);h=u(2.35,4.2)
                    with local((x*s,-.086,14.06),z=u(-.10,.11)):
                        shape=ring2(5,u(.014,.55))
                        lathe(O,[(w,0,.597),(w*.84,h*.72,.73),(w*.72,h,.584)],wall,shape=shape,variation=.059)
                        lathe((0,h-.37,0),[(w*.86,0,.72),(w*.71,.421,.61),(.15,.65,.121)],snow,shape=shape)
    part('Mouth')
    arch((0,2.13,14.04),1.526,2.16,1.17,2.19,wall,.18,12)
    arch((0,2.146,15.19),1.59,2.14,.21,.26,ice,.17,12)
    for s in [-1,1]:
        with local((2.39*s,0,14.76)):
            berg(O,.98,4.39,1.16,(.12*s,-.23),6,.66)
            for j in range(4):
                shard((s*(.21+j*.27),0,.27+j*.25),.383,u(1.5,3.425),-s*u(.046,.51),.51)
        for j in range(7):
            x=s*(.31+j*.185)
            z=15.13+u(-.15,.14)
            y=2.168+2.12*sqrt(max(.07,1-(x/1.49)**2))
            lathe((x,y,z),[(.008,-u(.31,1.02)),(.114,0),(.132,.282)],'c0f8ff 72dff0 428ebc',n=5)
    # A carved six-spoke mark recessed above the mouth. It matches Torven's clasp.
    with local((0,4.97,15.4)):
        with local(x=pi/2):post((0,-.39,0),.915,.423,metal,8)
        loop((0,0,.055),.842,.088,copper,axis='z',n=12)
        for k in range(6):
            with local(z=k*tau/6):
                block((0,.344,.081),(.081,.659,.038),white,fx=(0,.865))
                for s in [-1,1]:
                    beam((0,.34,.08),(s*.147,.51,.08),.065,.028,white,fx=(0,.86))
        gem((0,0,.125),.48,.51,.25,ice,fx=(0,.84),n=6)


def mountain():
    part('CoverPeaks')
    # A blue shadow recedes into the passage and lifts away with the cover.
    rows=[];cs=[]
    for z,y,r,k in [(7.7,4.6,2.24,'162540'),(7.81,.115,2.76,'17283d'),(10.8,.098,2.33,'193e5d'),(13,.076,1.61,'477ba2'),(14.91,.053,1.56,'7eb8d9'),(15.48,.014,1.31,'a1d1eb')]:
        rows.append([(-r,y,z),(0,y,z),(r,y,z)]);cs.append(k)
    sections(rows,cs,False,closed=False)
    # The cap is distinct from the playable shell. Its open end lets the throat read dark.
    n=38
    rows=[];cols=[]
    for t,(w,d,h) in enumerate([(14.78,14.62,2.19),(14.75,14.64,4.274),(12.59,11,6.34),(8.7,8.7,8.7),(2,2,10)]):
        row=[];cs=[]
        for i,(x,z) in enumerate(ring2(n)):
            q=(abs(x)**7+abs(z)**7)**(-1/7)
            y=h+u(-.52,.62)
            if z>.83 and abs(x)<.24:y=max(y,4.39+.33*t)
            row.append((w*x*q,y,d*z*q))
            cs.append(ramp(wall,.16+.116*t+u(-.09,.16)))
        rows.append(row);cols.append(cs)
    sections(rows,np.array(cols),'top',variation=.071)
    peaks=[(-8,-6,6.24,15.02,5.78,-2.11,-.85),(-1,-4,7.41,20.18,7.96,1.96,-1.26),(7.8,-5.65,5.33,13.67,6.11,1.63,0),
     (-5,1.68,5.82,14.84,5.98,-.16,1.72),(5.24,4.06,4.33,15.54,5.57,1.92,1.02),(-2.91,7,6.29,11.34,4.41,1.23,-2),
     (-11.81,3.8,3.74,9.33,6.13,-.24,-1.18),(10.69,5.81,4.24,10.7,5.95,.71,-.34),
     (0,-10.2,8.69,10.7,4.69,1.11,-.06)]
    for x,z,w,h,d,sx,sz in peaks:
        berg((x,3.47,z),w,h-3.47,d,(sx,sz),choice([8,9,10]),u(.59,.79),choice([wall,rockpal]))
    for j in range(4):
        with local(y=j*pi/2):
            for i in range(9):
                x=-12.12+i*3.03
                h=u(3.9,7.5)
                if j==0 and abs(x)<2:
                    berg((0,4.547,12.84),3.16,2.65,2.14,(.31,-1.64),7,.51,wall)
                    continue
                if j==0 and abs(x)<4:h=3.96
                berg((x,1.981,12.57),u(2.04,3.38),h,2.72,(u(-.846,.75),u(-2.91,-.5)),7,u(.45,.73),wall)
                if i%3==1:
                    for k in range(4):
                        z=14.41+u(-.43,.26)
                        sx=x+u(-1,1)
                        if j!=0 or abs(sx)>3:
                            lathe((sx,h*.82,z),[(.016,-h*.61),(.47,.12),(.314,1.28)],'236295 54b9d8 a8f1fa',5)
    # The advancing ice lip reaches over the entry, with long frost teeth.
    for s in [-1,1]:
        for j in range(6):
            x=s*(1.12+j*.752)
            z=13.797-.086*j
            h=5.583+.578*sin(j+.1)
            rock((x,h-.451,z),1.201,1.057,1.3,snow,7,.759,slant=(-.3*s,-.423),rough=.191)
            lathe((x,h,z+.94),[(.026,-(1+.52*sin(j*2.5))),(.254,-.21),(.352,.31)],'348ab9 7ad7f1 cbeef8',n=5)
    # A wide belt of slanting blue strata, supporting the firs above.
    for s in [-1,1]:
        for k in range(4):
            x=(s*(5.21+k*1.65))
            berg((x,2.66,10.48),2.03,3.35+u(-.65,.45),2.14,(.4,-.36),7,.55,wall)
        for x,z in [(3.32,11.46),(5.62,10.84),(6.11,8.4)]:
            shard((x*s,4.86,z),.52,2.48,.19*s,-.34*s)
        for x,z in [(10.94,15.61),(12.11,15.45),(9.53,16.09),(13.77,16.11)]:
            rock((s*x,-.12,z),1.31,.88,1.14,snow,6,.54)
    # Snow cornices, tall ice blades, and small islands of dark firs.
    for x,z,h in [(-8.6,12.22,7.12),(9.85,11.45,8.21),(-12,7.55,10.46),(13.58,-4,8.3),(-6,-12.22,10.56)]:
        for k in range(5):
            shard((x+u(-1.64,1.27),2.55,z+u(-.38,.47)),u(.48,1.31),h*u(.58,1.04),u(-.41,.31),u(-2,2))
    for x,z,y,h in [(-6.82,11.22,5.15,4.73),(-7.34,11.56,5.43,6.01),(-5.51,10.71,5.84,3.8),(8,10.06,6.25,5.26),(10.33,10.83,5.42,4.74),(11,9.23,5.87,3.63),(-9.43,-9.33,7.43,5.71)]:
        pine_tree((x,y,z),h)

def make():
    reset('Rime',317)
    def tint(x,z,c,d):
        return mix(c,'d2eaf5',smooth((max(abs(x),abs(z))-10)*.17)*.76)
    ground(17.642,18.96,'7994b5 9fb8ce d2dce8 e3f0f7','224269 457ba8 94d5e8 bed8e4',5.9,1.09,tint,center=(0,2.96),depth=1.84,rough=.018)
    grotto()
    part('RoadMarkers')
    for s in [-1,1]:
        with local((s*4.67,-.02,15.971),y=u(-.4,.36)):
            block((0,.44,0),(1.12,.95,1.11),rockpal,.25,.14)
            post((0,.64,0),.114,3.514,metal,7)
            beam((-.87,3.87,0),(.87,3.93,0),.107,.117,copper)
            flagpatch((0,3.874,.118),1.274,1.98,'173459 2c68a0 80c1cf',.71,.14,.096)
            lozenge((.045,3.083,.25),.567,1.118,'c6f2fa')
            lozenge((.041,3.09,.251),.36,.66,blue)
            gem((0,4.192,0),.293,.679,.285,copper)
            rock((.228,.741,.18),.69,.41,.591,snow,6,.64)
        for i in range(14):
            x=s*u(3.24,15.3);z=u(14.61,17.564)
            rock((x,-.16,z),u(.54,1.31),u(.4,1.66),u(.62,1.39),snow,7,.41)
        for x,z,h in [(13.82,15.343,5.9),(11.42,16.01,4.22),(9.98,16.31,3.82),(15.65,12.1,6.85),(15.85,8.41,5.51),(15.39,5.4,3.4)]:
            pine_tree((s*x,-.11,z),h*u(.82,1.17))
    for j in range(92):
        x=choice([-1,1])*u(3.8,15.5)
        z=u(15.23,17.81)
        r=u(.053,.246)
        rock((x,-.085,z),r,u(.092,.22),r*.86,choice([rockpal,snow]),n=4,cut=.48)
    for j in range(26):
        x=choice([-1,1])*u(4.7,15.4)
        z=u(15.23,17.45)
        spray((x,-.057,z),u(.34,.65),'425c75 7db4bc d5edee',4,.47,(.34,0))
    R.seed(774);mountain()
    finish()
if __name__=='__main__':make()

