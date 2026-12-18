"""The Borrowed Sun • open hypostyle court with a roof only above the shrine."""
from masonry import *
from scipy.ndimage import label
stone='93837b c4b797 e3d6b8 fdf3db'
ivory='b2a7a4 e5d7c1 fff7e2'
weathered='766c69 b59675 ddc094 ebd6b0'
gold='8b5733 c98938 efbc57 ffed9d'
patina='32575a 408484 72b6ac'
jade='173e4a 16686a 29a49a 82cdb0'
pool='fed770 fff8b2 fffbec'
newleaf='547457 83af64 c9db78'
grass='506a53 8ba457 d9d791'
branches='59404b 80504b 97604b'
bloom='a36477 d7888b f8b8b6 ffe1cd'
petals='9f635e f7beaa fffbe0'

def bloom_tree(pos,h,sign):
    # Branches trained to the edge of the paving, leaving the centre aisle empty.
    with local(pos,y=.24*sign,s=h):
        curve1=[(0,0,0),(.031*sign,.19,.07),(-.075*sign,.32,.026),(-.036*sign,.51,-.008),(.16*sign,.71,-.07),(.17*sign,.88,-.036)]
        pipe(curve1,[.081,.062,.044,.033,.028,.009],branches,7,s=2,flute=.124)
        for j in range(5):
            a=j*tau/5
            pipe([(0,.26,0),(.082*cos(a),.05,.078*sin(a)),(.17*cos(a),0,.143*sin(a))],[.023,.028,.007],branches,4,cap=False)
        for i,(x,y,z,r) in enumerate([(-.32,.584,.063,.172),(.34,.556,-.173,.18),(.28,.73,.11,.268),(-.142,.776,-.18,.239),(.066,.644,.298,.173),(-.058,.86,.012,.249),(.154,.987,-.022,.181)]):
            p=vec(x*sign,y,z)
            source=np.array(curve1[2 if i<2 else 3 if i<5 else 4])
            mid=p*.58+source*.42-Y*.08
            pipe([source,mid,p],[.042,.021,.009],branches,5)
            for j in [-1,1]:
                d=mid+vec(j*r*.49,.106,j*.084)
                pipe([mid,d,p+vec(j*r*.59,.008,j*.08)],[.014,.01,.002],branches,4)
            for dx,dz,sz in [(0,0,1),(-.56,.42,.68),(.62,.37,.71),(.23,-.66,.75)]:
                c=p+vec(dx*r,-.34*r+u(-.02,.03),dz*r)
                rock(c,sz*r,sz*.861*r,sz*.822*r,bloom,7,.51,rough=.265,fx=(.4,.12))
                for j in range(12):
                    a=u(0,tau)
                    v=c+vec(cos(a)*sz*r*.98,r*sz*u(.26,.64),sin(a)*sz*r*.79)
                    q=v+vec(cos(a)*.049,u(-.021,.01),sin(a)*.046)
                    blade(v,q,u(.017,.037),tone(ramp(petals,u(.53,.99))),Y,flow=.32)
def pier(x,z,h,broken=False):
    with local((x,0,z)):
        block((0,.246,0),(2.97,.56,2.97),weathered,.145,.093)
        block((0,.721,0),(2.624,.413,2.624),stone,.182,.097)
        post((0,.887,0),1.33,.23,gold,10,phase=.314)
        post((0,1.08,0),1.196,.352,ivory,10,phase=.314)
        rad=[(x*(1-.064*(j%2)),z*(1-.064*(j%2))) for j,(x,z) in enumerate(ring2(16,pi/8))]
        a=u(0,tau)
        rows=[];cs=[]
        for m,(y,r,k) in enumerate([(1.34,1.13,.39),(1.91,1.093,.51),(h,.981,.89)]):
            row=[];cc=[]
            for i,(vx,vz) in enumerate(rad):
                dy=(u(-.23,.34)+.47*(vx*cos(a)+vz*sin(a))) if m==2 and broken else 0
                row.append((vx*r,y+dy,vz*r))
                cc.append(ramp(stone,k-.147*(i%2)))
            rows.append(row);cs.append(cc)
        sections(rows,np.array(cs),'top')
        post((0,1.68,0),1.112,.115,ramp(gold,.67),8,phase=0)
        if broken:
            for j in range(3):
                rock((u(-.55,.55),h-.209,u(-.41,.4)),.372,.43,.38,weathered,5,.51)
            return
        lathe((0,h,0),[(1.11,-.07),(1.13,.21),(1.52,.681),(1.46,.86)],
              ['cca45b','e9b74a','e8d5b0','fff2d5'],8,phase=pi/8)
        block((0,h+1.016,0),(2.891,.374,2.891),stone,.156,.091)
        for j in range(4):
            with local(y=j*pi/2):
                pendant((0,h+.685,1.283),.813,1.134,gold)
                pendant((0,h+.51,1.289),.408,.619,patina)
        if abs(x)==5:
            post((0,h+1.204,0),.983,.18,gold,8)
            lathe((0,h+1.34,0),[(.82,0),(.681,.26),(.247,.636)],jade,n=8)
            gem((0,h+2.069,0),.694,1.24,.683,gold,n=6)
            flagpatch((0,h+1.13,1.503),1.153,2.548,'134c59 168f87 71c3a8',wind=.56,slant=.297,lift=.168)
            lozenge((0,h+.019,1.72),.664,1.077,gold)
            lozenge((0,h+.019,1.73),.398,.679,'127675')
        if z<-3 and abs(x)==11:
            for j in range(14):
                q=vec(u(-1.52,1.524),h+1.183,u(-1.5,1.5))
                spray(q,u(.32,.71),grass,4)
                if j%2:flower(q+Y*.271,.16,petals)

def sanctuary():
    part('Shrine')
    for s in [-1,1]:
        block((s*4,3.045,-14),(1.036,6.148,7),stone,.12)
        block((s*2.971,2.9,-11.001),(3.02,5.92,1.02),stone)
        block((s*3.016,.467,-10.88),(3.08,1.003,1.258),weathered,.084,.078)
        with local((s*3.71,0,-10.47)):
            lathe(O,[(.72,0),(.72,.56),(.51,.88),(.54,5.29),(.75,5.84),(.75,6.22)],ivory,8)
            for y in [1.14,4.76,5.15]:post((0,y,0),.577,.187,gold,8)
            gem((0,6.99,0),.651,2.02,.657,gold)
        for x in [2.27,2.89]:
            arch_panel((s*x,1.388,-10.463),.212,2.366,.62,jade,.09,n=7)
            lozenge((s*x,3.123,-10.426),.282,1.134,gold)
        flagpatch((3.08*s,5.773,-10.26),.96,3.87,ivory,.72,.62*s,.18)
        for j in range(3):
            with local((4.524*s,0,-16+j*2),y=s*pi/2):
                arch_panel((0,1.295,.082),.56,2.32,1.32,patina,.258)
                surround((0,1.295,.132),.54,2.29,1.28,.146,.191,gold,.21,8)
                lozenge((0,3.128,.153),.683,1.611,pool,fx=(0,.92))
    block((0,3,-17),(8.83,6.077,1.03),stone,.08)
    for i in range(-3,4):
        with local((i*1.201,0,-17.53),y=pi):
            arch_panel((0,1.283,0),.473,2.842,1.22,patina,.32,8)
            lozenge((0,3.183,.035),.637,1.54,pool)
    surround((0,0,-11),1.504,3.022,2.097,.514,1.046,ivory,.22)
    surround((0,0,-10.465),1.549,3.022,2.22,.183,.243,gold,.19,10)
    gem((0,5.48,-10.128),.827,1.47,.428,jade)
    block((0,5.812,-11.041),(3.658,.664,1.071),stone)
    for i in range(3):
        block((0,.109-.026*i,-10.09+.397*i),(4.844+.752*i,.158,.44),ivory,bevel=.056)
    # A narrow jade runner catches the last three risers. Keep the middle plain
    # so white curls and the halo remain visible against it at the arena angle.
    with local((0,0,-10.557)):
        profile=[(0,.174),(.238,.211),(.597,.211),(.683,.189),(.98,.187),(1.082,.161),
                 (1.457,.161),(1.524,.094),(1.827,.094)]
        columns=[-1.346,-1.289,-1.249,-1.154,-1.118,-.782,.013,.781,1.118,1.154,1.249,1.289,1.346]
        for j in range(len(columns)-1):
            p0,p1=columns[j:j+2]
            gilded=j in [1,3,8,10]
            rows=[];inks=[]
            for k,(z,y) in enumerate(profile):
                lift=[0,.72,.77,.19,.64,.08,.53,.02,.33][k]
                rows.append([(p0,y,z),(p1,y,z)])
                pigment=(gold if gilded else '173448 254658 285357 3d686f')
                inks.append([ramp(pigment,lift*.81+.089*sin(j*.5+.2)),
                             ramp(pigment,lift*.81+.089*sin((j+1)*.5+.2))])
            sections(rows,np.array(inks),False,closed=False)
        for side in [-1,1]:
            for j in range(4):
                with local((side*.971,.096,1.542+.068*j),x=-pi*.5):
                    lozenge(O,.089,.064,'cd9e52')
        for k in range(17):
            offset=(k-8)*.149
            with local((offset,.097,1.818),x=-pi*.5):
                lozenge(O,.087,.087,'e8c476')
    for j in [-1,0,1]:
        arch_panel((j*2.04,.84,-16.476),.772,2.87,1.349,'d08b45 ffe08d fff8cc',.36,n=12,fx=(.07,.92))
        surround((j*2.04,.83,-16.412),.804,2.87,1.401,.144,.137,gold,.36,10)
    # Unobstructed 3 x 3 healing floor at the back.
    part('Light')
    block((0,.043,-14),(2.99,.122,2.99),pool,.052,fx=(.11,.89))
    loop((0,.111,-14),1.13,.082,gold,n=32)
    for j in range(8):
        with local((0,.112,-14),y=tau*j/8,x=pi/2):
            lozenge((0,.57,0),.249,1.22,'dd9627')
    with local((0,.14,-14)):
        for i in [.32,.709,1.376]:
            loop(O,i,.048,'ffe683',n=24)
    part('CoverDome')
    block((0,6.229,-14),(9.65,.618,7.531),gold,.074,.12)
    block((0,6.673,-14),(10.16,.46,7.864),ivory,.089,.123)
    with local((0,6.83,-14)):
        for i in range(12):
            a=i*tau/12+pi/12
            c=cos(a);s=sin(a)
            pipe([(4.68*c,.107,3.787*s),(3.83*c,.83,3.126*s),(2.492*c,2.863,2.116*s),(2.055*c,3.53,1.75*s),(.414*c,4.651,.405*s)],
                 [.171,.119,.149,.127,.111],gold,5,cap=False)
        lathe(O,[(5.07,0,3.93),(4.01,.826,3.181),(2.92,2.71,2.35),(2.13,3.753,1.723),(.643,4.69,.578)],
              ['135760','328a83','35887b','57ac94','b4c278'],12,phase=pi/12)
        # Shallow hammered seams catch the light between the glazed roof panels.
        for y,w,d,th in [(.32,4.76,3.734,.106),(.913,4.05,3.224,.121),(2.71,2.947,2.409,.101),(3.78,2.147,1.771,.094)]:
            lathe(O,[(w,y,d),(w+.04,y+.06,d+.04),(w-.044,y+th,d-.039)],gold,n=12,phase=pi/12,cap=False)
        for j in range(12):
            a=(j+.5)*tau/12
            x=cos(a);z=sin(a)
            pipe([(5.104*x,0,3.98*z),(4.06*x,.818,3.241*z),(2.979*x,2.71,2.394*z),(2.16*x,3.753,1.754*z),(.713*x,4.69,.606*z)],[.084,.081,.075,.061,.05],gold,4,cap=False)
        post((0,4.54,0),.88,.361,gold,12)
        lathe((0,4.866,0),[(.71,0),(.66,.29),(.138,1.4)],jade,8)
        post((0,5.72,0),.096,1.755,gold,6)
        for s in [-1,1]:
            for i in range(-3,4):
                pendant((i*1.204,.16,s*3.962),.705,1.001,gold)
    with local((0,12.74,-14.35)):
        sunwheel(O,4.334,.213,gold,'ffe58b',16)
        gem((0,.57,0),.892,2.634,.897,gold)
        lozenge((0,.617,.39),.487,1.725,'ffeda1',fx=(0,.879))
        for j in range(8):
            with local(z=pi*j/4):
                lozenge((0,3.252,.039),.456,.834,pool,fx=(0,.92))


def court():
    grid=box_grid('hall')
    labs,n=label(np.array([[int(k=='#') for k in row] for row in grid]))
    part('Colonnade')
    count=0
    for j in range(1,n+1):
        zs,xs=np.where(labs==j)
        if len(zs)!=9:continue
        x,z=np.mean(xs)-18,np.mean(zs)-18
        assert abs(x) in [5,11,17]
        count+=1
        h={5:6.54,11:5.66,17:4.54}[abs(x)]
        if z>11:h-=.48
        broken=(abs(x)==17 and z in (-11,3,10,17)) or (abs(x)==11 and z in (-4,10,17))
        if broken:h=2.37 if abs(x)==17 and z in (-11,10) else u(2.45,3.68)
        pier(x,z,h,broken)
        if abs(x)==17 and z in [17,-11,10]:
            thicket((x,1.29,z),1.15,1.12,7,.647,grass,petals,.153)
    assert count==32
    part('Nave')
    # Aisle tesserae run out through the open front. The two central seals stay flat.
    for i in range(14):
        for x in [-2.06,0,2.06]:
            slab((x,.034,-8.58+i*2.015),1.022,.99,ivory,.036)
    for s in [-1,1]:
        block((s*3.338,.046,4.67),(.321,.113,28.433),patina)
        block((s*3.121,.057,4.67),(.081,.113,28.433),gold)
        for z in [-8,3,14]:
            with local((s*2,.117,z)):
                loop(O,.593,.074,'ba9346',n=16)
                diamond_grid(0,.012,0,.398,.088,'e8ad48')
        for i in range(11):
            for x in [7.81,14]:
                slab((x*s,.014,-15.7+3.192*i),.791,1.453,stone,.19)
    for z in [-3,9]:
        with local((0,.126,z)):
            loop(O,2.39,.081,'e9b765',n=40)
            loop(O,1.983,.19,'ae9260',n=32)
            loop(O,1.83,.073,'66a896',n=32)
            diamond_grid(0,.025,0,1.686,.083,'d9a243')
            for i in range(8):
                with local(y=i*pi/4,x=pi/2):
                    lozenge((0,1.32,-.036),.311,1.692,'a57541 eabc5e')
    part('Garden')
    R.seed(796)
    for x,z,h in [(-5,-4,6.54),(11,3,5.66),(-11,-11,5.66),(11,-11,5.66),(5,10,6.54),(-5,17,6.06),(-17,-4,4.54),(17,-17,4.54)]:
        # Falling stems of flowering vine soften a few sun-facing capitals.
        for j in range(4):
            angle=u(.21,2.9)
            px=x+cos(angle)*1.45;pz=z+sin(angle)*1.45
            extent=h*u(.26,.75)
            for k in range(13):
                t=k/12
                pp=vec(px+sin(5*t)*.087,h+1.241-t*extent,pz)
                c=choice([newleaf,newleaf,petals,grass])
                blade(pp,pp+vec(.327*(-1)**k,-.465,.098),.235-.121*t,c,flow=.22)
    R.seed(711)
    for j in range(109):
        x=choice([-1,1])*u(4.068,19.099);z=u(-18.29,18.47)
        if grid[int(z+18.5)][int(min(36,x+18.5))]=='#':continue
        thicket((x,-.048,z),.796,.757,3,u(.274,.883),choice([grass,newleaf]),petals,.118)
        if j%4==1:
            rock((x,-.12,z),.814,.409,.58,weathered,n=5)
    # Blossom trees grow at two collapsed outer piers, from their own footprints.
    R.seed(6126)
    for s in [-1,1]:
        bloom_tree((s*17,2.05,10),9.76,s)
        tuftree((s*17,1.87,-11),7.87,branches,bloom)
        for j in range(149):
            angle=u(0,tau);r=13.781*sqrt(u(0,1))
            x=s*(10+r*cos(angle));z=6+r*sin(angle)
            if max(abs(x),abs(z))<17.99:brush((x,.148,z),u(.092,.253),.068,tone(ramp(bloom,u(.43,.89))),u(-pi,pi))
def make():
    reset('Sanctum',578)
    def tint(x,z,c,d):
        f=smooth((abs(x)-4.366)*.237)*.7
        return mix(c,'90ad71',f*(.46+.43*cos(.45*x-.456*z)))
    ground(19.635,19.78,'948876 bda681 d5c3a6 e8d2a3','746254 968164 caad82',10,1.39,tint,depth=1.319,rough=.009)
    court();sanctuary()
    part('CoverDome')
    # Loop each ivory veil over the gold eave, fixed at both ends.
    for s in [-1,1]:
        rows=[];cs=[];fx=[]
        for j in range(15):
            t=j/14
            y=6.47-1.55*sin(t*pi)
            z=-9.99+sin(t*pi)*.61
            x=s*(.14+t*4.6)
            a=.142+.56*sin(t*pi)
            rows.append([(x,y-.13,z-.045),(x,y,z),(x,y+a*.67,z+.11),(x,y+a,z-.06)])
            cs.append([color(q) for q in ['dcaa51','f6e1b6','fff6d6','cec1ac']])
            fx.extend([(.34*sin(t*pi),.22)]*4)
        sections(rows,np.array(cs),False,fx,False,0,False)
        for i in [1,3,5,7,9,11,13]:
            x,y,z=rows[i][0]
            pendant((x,y,z),.17,.37,gold)
    part('Colonnade')
    # A pair of stone ledgers at the front of the sun road.
    for s in [-1,1]:
        for px,pz in [(5.023,18.50),(10.994,18.51),(11.04,4.51)]:
            block((s*px,.427,pz),(.972,.679,.148),gold,.087)
            block((s*px,.42,pz+.081),(.764,.564,.041),jade)
            lozenge((s*px,.421,pz+.114),.398,.478,gold)
    finish()
if __name__=='__main__':make()

