"""The Last Appeal. Roofed church, two burial plots, twelve openings."""
from masonry import *
stone='33384c 5f6374 888598 a59b98'
ash='424258 6e6981 97899b'
dark='1e2236 353048 564863'
metal='273044 57526c 8c8391'
gold='654432 ad7746 e3ba71 f4da94'
silver='4a4161 84799c b6aec9'
slate='21213c 363553 49446d 726388'
velvet='261d40 522d68 874c92'
light='653382 a469ce d5a6f9 ffdbf6'
violet='624592 b99aff ffe7ff'
moss='223c45 485a61 799376'
lilac='493b6b 6f6394 b995c2 ddbadb'
ivy='344353 53625b 7a885b'
timberpal='2f2633 5a3941 8b6051'

def lancet(pos,w,h):
    with local(pos,s=w):
        h=h/w
        arch_panel((0,-.19,.027),.56,h+.11,1.01,dark,.42)
        arch_panel((0,0,.06),.407,h,.741,light,.55,8,(0,.85))
        surround((0,-.1,.06),.512,h+.08,.91,.108,.145,ash,.48,8)
        for s in [-1,1]:
            block((s*.28,.5*h,.11),(.041,h,.055),ramp(dark,.61))
        block((0,.45*h,.13),(.86,.062,.057),metal)
        block((0,.5*h+.26,.13),(.068,h+.466,.051),dark)
        block((0,-.1,.10),(1.44,.19,.34),silver,bevel=.041)
        lozenge((0,h,.16),.39,.751,gold)
        lozenge((0,h,.17),.201,.479,'fff2cb',fx=(.01,.94))

def buttress(x,z,h):
    with local((x,0,z)):
        block((0,.41,0),(1.16,.82,1.13),stone,.09,.12)
        lathe(O,[(.47,.72,.486),(.37,1.73,.35),(.344,h,.29)],stone,shape=square(.094))
        for y in [1.81,h-.51,h]:
            block((0,y,0),(.93,.21,.85),ash,.098,.051)
        lathe((0,h,0),[(.5,0),(.41,.33),(.124,1.22),(.042,1.59)],slate,shape=square(.19))
        post((0,h+1.19,0),.14,.13,gold,5)
        gem((0,h+1.6,0),.21,.52,.17,gold)
def rosette(pos,r):
    with local(pos,s=r):
        with local(x=pi/2):
            post((0,-.065,0),1,.14,dark,20)
        cog((0,0,.08),1,.109,silver,24)
        loop((0,0,.153),.9,.042,'e4b581',axis='z',n=24)
        for j in range(8):
            with local(z=j*pi/4):
                lozenge((0,.526,.16),.365,.706,light,fx=(0,.85))
                lozenge((0,.534,.17),.151,.47,'fff2c7',fx=(0,.87))
        lozenge((0,0,.174),.5,.501,gold)
        lozenge((0,0,.183),.326,.32,violet,fx=(0,.83))
def walls():
    part('Nave')
    block((0,.009,-4.41),(20.96,.08,12.13),stone)
    for i in range(-4,5):
        for j in range(6):
            slab((i*2.29,.031,-9.5+2*j),1.14,.96,ash,.05,.04)
    for z in [-7,-2]:
        for x in [-9.51,-5.51,5.51,9.51]:
            with local((x,0,z)):
                block((0,.39,0),(1.88,.78,2.86),stone,.18,.081)
                for dz in [-.71,.71]:
                    lathe((0,.72,dz),[(.78,0),(.74,.38),(.59,.57),(.58,4.91),(.74,5.1),(.74,5.4)],ash,8,phase=.39)
                    post((0,4.08,dz),.687,.18,gold,8)
    for side in [-1,1]:
        block((side*2.11,.086,-4.32),(.081,.006,12.28),gold)
    block((0,.079,-4.32),(4.22,.012,12.27),'352842')
    for sg in [-1,1]:
        block((sg*1.88,.096,-4.32),(.063,.012,12.27),'aa836c')
        for i in range(12):
            with local((sg*1.68,.105,i-9.86),x=-pi/2):
                lozenge(O,.13,.52,'80617a')
    diamond_grid(0,.103,-6.9,1.72,.072,gold)
    part('Vestry')
    block((0,3.06,-11),(23,6.21,1.03),stone,cut=.04)
    for s in [-1,1]:
        block((11*s,3.07,-4.5),(1.06,6.25,13.91),stone,cut=.03)
        block((6.5*s,3.09,2),(10,6.27,1.03),stone)
        block((6.48*s,.478,2.02),(9.98,1.01,1.20),ash,bevel=.13)
        block((6.48*s,5.81,2.02),(9.98,.39,1.18),ash,bevel=.09)
        masonry((s*6.51,.94,2.522),9.82,4.85,'554d68 81748d b3a5a1',44)
        for i in [4.18,7.09,9.96]:
            lancet((s*i,1.963,2.5),1.344,2.18)
        for x,h in [(2.29,6.38),(5.62,4.91),(8.57,5.16),(11.34,6.38)]:
            buttress(s*x,2.62,h)
        with local((11.54*s,0,-4.5),y=s*pi/2):
            block((0,.54,0),(14.04,1.08,.22),ash)
            block((0,5.8,0),(14.31,.41,.42),stone)
            for i in [-4.69,-2.34,0,2.34,4.69]:
                lancet((i,2,0),1.068,2.31)
            buttress(-6.55,.09,5.7)
        lantern((s*2.32,3.28,3.07),.68,metal,violet)
    with local((0,0,-11.53),y=pi):
        for i in [-9,-6,-3,0,3,6,9]:
            lancet((i,2,0),1.35,2.2)
        for x in [-11.15,-5,5,11.15]:buttress(x,0,5.8)
    surround((0,0,2),1.5,2.49,2.1,.47,1.06,ash,.44)
    surround((0,0,2.56),1.64,2.49,2.27,.13,.15,gold,.44)
    block((0,5.51,2),(3.67,1.41,1.01),stone)
    for i in [-1,1]:
        lozenge((i*1.11,4.989,2.538),.38,.82,gold)
        lozenge((i*1.11,4.979,2.554),.21,.58,velvet)
    for s in [-1,1]:
        with local((s*1.49,.1,2.026),y=-s*1.487):
            block((-s*.61,1.33,-.01),(1.24,2.64,.132),timberpal)
            for y in [.43,2.12]:block((-s*.61,y,.08),(1.23,.18,.07),gold)
    for i in range(3):
        block((0,.048-.016*i,2.93+i*.407),(4.65+.45*i,.075,.46),stone,bevel=.021)
    part('CoverRoof')
    # Cut slate. The front and rear roof planes meet under a carved ridge.
    slope=atan2(5.06,7.65);L=hypot(5.06,7.65)
    for s in [-1,1]:
        with local((0,10.894,-4.5),y=0 if s==1 else pi,x=slope):
            block((0,-.17,L*.5),(24.53,.34,L),dark)
            for j in range(10):
                z=(j+.5)*L/10
                block((0,.014,z),(24.55,.13,L*.105),tone(ramp(slate,.42+.4*(1-j/10)),.061))
                for k in range(12):
                    x=u(-11.9,11.9);w=min(u(.22,.83),12.18-abs(x))
                    polygon([(x-w,.086,z+.46),(x+w,.086,z+.46),(x+w,.086,z-.44),(x-w,.086,z-.44)],ramp(slate,u(.23,.91)))
            for x in [-12,-8,-4,0,4,8,12]:
                block((x,.137,L*.5),(.16,.24,L+.37),metal)
            block((0,.06,L),(24.9,.36,.34),ash)
    block((0,10.91,-4.51),(24.63,.41,.53),silver,.12,.086)
    for s in [-1,1]:
        with local((s*11.54,0,-4.5),y=s*pi/2):
            polygon([(-7.29,6.04,.001),(7.29,6.04,.001),(0,10.94,.001)],['5d526b','735e75','41425c'])
            rosette((0,7.74,.018),1.36)
    # Cross gable carries the wheel of violet glass.
    with local((0,0,3.16)):
        polygon([(-3.62,5.745,0),(3.62,5.745,0),(0,11.77,0)],['49465a','585366','928099'])
        for s in [-1,1]:
            beam((s*3.94,5.46,-3.74),(0,11.89,-3.74),.421,8.05,slate)
            beam((s*3.94,5.46,.313),(0,11.89,.313),.236,.19,ash)
        rosette((0,7.965,.12),1.526)


def belfry():
    part('CoverTower')
    with local((0,0,-.92)):
        block((0,9.82,0),(4.42,3.9,4.47),stone,.07)
        block((0,11.68,0),(4.97,.537,4.94),ash,.083,.096)
        for sx in [-1,1]:
            for sz in [-1,1]:
                with local((sx*1.885,11.82,sz*1.87)):
                    block((0,1.79,0),(.647,3.59,.632),stone,.147)
                    for h in [.45,2.74]:block((0,h,0),(.826,.21,.824),gold,.08)
                    lathe((0,3.42,0),[(.45,0),(.42,.54),(.04,2.39)],slate,shape=square(.17))
                    gem((0,5.77,0),.25,.5,.25,gold)
        for j in range(4):
            with local(y=j*pi/2):
                arch((0,13.85,1.836),1.583,1.57,.382,.602,stone,.34,10)
                arch((0,13.85,2.15),1.531,1.53,.106,.14,gold,.32,10)
                panel=(0,11.966,2.51)
                flagpatch(panel,1.52,2.41,velvet,.63,.25,.134)
                lozenge((0,11.03,2.682),.72,1.2,gold)
                lozenge((0,11.03,2.692),.408,.76,velvet)
        # The bell's skirt is split into two lips, like the broken circle on Varr's collar.
        p0=(0,12.57,0)
        lathe(p0,[(1.12,0),(1.158,.152),(.9,.293),(.79,.755),(.701,1.66),(.401,1.88),(.23,1.948)],gold,12)
        post((0,14.43,0),.189,1.23,metal,8)
        gem((0,12.329,0),.71,.813,.71,'95583b ffd472',n=7)
        for j in range(4):
            with local(y=j*pi/2):lozenge((0,13.23,.83),.42,.66,'64314a')
        block((0,15.55,0),(5.19,.39,5.21),stone,.14,.11)
        lathe((0,15.7,0),[(2.89,0),(2.16,.63),(1.33,1.835),(.78,3.78),(.302,5.61),(.06,6.59)],
              ['3e3a59','524e78','49496f','5c5780','70627e','a68489'],shape=square(.22))
        for j in range(4):
            with local(y=j*pi/2):
                pipe([(1.91,15.74,2.82),(.97,17.65,1.3),(.63,19.46,.79),(.18,21.33,.29),(0,22.3,0)],
                     [.106,.095,.09,.058,.03],metal,n=4,cap=False)
                pendant((0,15.59,2.71),.75,1.31,gold)
        post((0,21.72,0),.121,.83,gold,5)
        loop((0,22.975,0),.721,.173,gold,angles=(.87,6.44),n=24,axis='z')
        gem((0,22.855,.01),.381,.773,.24,violet,fx=(0,.84))
    for s in [-1,1]:
        with local((s*9.46,7.78,-4.5)):
            lathe(O,[(1.348,.54),(1.356,3.245),(1.56,3.363),(1.76,3.547),(.92,4.16),(.07,6.87)],
                ['3b3b52','7a667d','594461','332f50','584d71','8b6b80'],n=8,phase=.39)
            lancet((0,1.64,1.318),.814,.813)
            gem((0,6.741,0),.33,.77,.34,gold)

def yard():
    part('BurialPlots')
    for s in [-1,1]:
        for x in [5.5,8.5]:
            with local((x*s,0,8),y=u(-.08,.08)):
                plinth(O,1.971,2.86,.45,stone,ash)
                block((0,.46,-.845),(1.61,.38,.67),stone,.077,.06)
                for h in [1.821]:
                    with local((0,.52,-.86),z=u(-.088,.09)):
                        block((0,.5*h,0),(1.19,h,.46),ash,.131)
                        with local((0,h,0),x=pi*.5):
                            post((0,-.23,0),.593,.464,silver,10)
                        # A four-mark record and broken seal.
                        loop((0,h-.207,.263),.331,.066,'d0ad83',angles=(1.06,6.43),axis='z',n=14)
                        for j in range(4):
                            block(((j-1.5)*.157,.839,.252),(.055,.5,.01),metal)
                block((0,.587,.53),(1.25,.24,1.45),stone,.14,.061)
                gem((0,.743,.531),.569,.09,.85,gold)
                thicket((.584,.48,-.71),.35,.34,3,.415,ivy,'ad6381 eebea5',.135)
    part('Churchyard')
    grid=box_grid('church')
    # Mesh each contiguous run once, preserving every gate.
    for axis in (0,1):
        for j in range(29):
            row=''.join(grid[i][j] if axis else grid[j][i] for i in range(29))
            i=0
            while i<29:
                if row[i]!='+':
                    i+=1;continue
                q=i
                while q<29 and row[q]=='+':q+=1
                if q-i>1:
                    t=(i+q-1)*.5-14;d=j-14
                    with local((d,0,t) if axis else (t,0,d),y=axis*pi/2):
                        width=q-i
                        for y in [.34,.87]:block((0,y,0),(width-.14,.119,.127),'534555 74656a')
                        for a in range(width):
                            x=a-(width-1)/2
                            if a in [0,width-1]:
                                block((x,.635,0),(.338,1.34,.328),stone,.08)
                                gem((x,1.405,0),.38,.40,.38,'4b4059 d4a66a')
                            else:block((x,.56,0),(.121,1.12,.117),metal)
                i=q
    for x,z,k in spots(grid,'+'):
        j=int(z+14);i=int(x+14)
        if (i+j)%3==1:spray((x,.011,z+.148),.64,ivy,5)
    for x,z,k in spots(grid,'*'):
        with local((x,0,z)):
            post(O,.14,1.528,metal,5)
            lathe((0,1.86,0),[(.16,-.31),(.26,-.22),(.22,.2),(.08,.36)],violet,n=5,fx=(0,.84))
            lathe((0,2.06,0),[(.31,0),(.12,.23)],metal,n=5)
    for s in [-1,1]:
        with local((s*3.07,0,14.05)):
            block((0,1.713,0),(1.045,3.45,1.038),stone,.128,.09)
            block((0,3.44,0),(1.25,.285,1.25),ash,.12,.061)
            post((0,3.56,0),.31,.31,gold,6)
            gem((0,4.35,0),.85,1.344,.844,violet,fx=(0,.87))
            lozenge((0,2.21,.552),.844,1.499,gold)
            lozenge((0,2.21,.556),.574,1.17,velvet)
            thicket((.438,.02,.082),.42,.28,4,.74,ivy,lilac,.13)
    part('WidowsWalk')
    for j in range(12):
        for x in [-1.38,0,1.38]:
            with local((x,.021,j+4),y=u(-.091,.091)):
                slab(O,.685,.512,'535669 7f7489 a39b9e',.118)
    for j in range(70):
        x=choice([-1,1])*u(2.47,13.9);z=u(3.5,14.42)
        if 4.3<abs(x)<9.73 and 6.18<z<9.5:continue
        thicket((x,-.041,z),.46,.49,3,u(.34,.79),choice([moss,ivy,'333a55 636380 a08eb0']),lilac,.12)
    for x,z,h in [(-10.4,5.59,6.12),(11.02,4.53,7.14),(-12.51,10.31,4.82),(9.62,10.78,4.26),(-12.4,-8.3,5.2),(12.24,-7.65,5.05)]:
        tuftree((x,-.01,z),h,'2e2a3e 473546 594050 896e77',lilac if x*z>0 or abs(z)<6 else None)
def memorial():
    # The paired windows share the axes of the outside glazing. The brass record is
    # shallow enough to leave the space in front of the back wall completely open.
    part('LastRecord')
    with local((0,0,-10.469)):
        block((0,.38,0),(20.94,.62,.19),ash,cut=.035)
        block((0,.721,.101),(20.99,.081,.11),gold)
        block((0,5.904,.034),(20.99,.277,.133),silver)
        for side in [-1,1]:
            for dx in (3,6,9):
                with local((side*dx,1.68,.022)):
                    arch_panel(O,.861,2.4,1.381,dark,.32,8)
                    arch_panel((0,.119,.035),.597,2.231,1.098,'492b6a 844da8 e4aeed',.39,8,(0,.86))
                    block((0,1.406,.083),(.081,2.681,.06),metal)
                    block((0,1.308,.083),(1.24,.099,.064),metal)
                    block((0,-.039,.116),(1.84,.171,.302),silver,.11)
                    lozenge((0,2.268,.146),.501,1.084,gold)
                    lozenge((0,2.268,.157),.265,.748,'ffeecf',fx=(0,.9))
            for x in [1.71,4.5,7.5]:
                with local((side*x,0,.036)):
                    block((0,3,0),(.281,5.65,.327),ash,.07)
                    for y in [.964,4.556,5.621]:
                        block((0,y,.063),(.451,.132,.368),silver,.09)
                    for j in range(4):
                        lozenge((0,1.63+.587*j,.189),.177,.31,'a58f84')
        # A torn length of service red hangs behind the last four names.
        polygon([(-1.297,5.72,.094),(-1.295,1.462,.095),(-.962,1.632,.098),
            (-.864,1.154,.097),(-.605,1.391,.094),(.051,.829,.092),(.393,1.339,.092),
            (.631,1.113,.092),(1.29,1.718,.091),(1.29,5.719,.093)],'673048')
        block((0,5.568,.095),(3.241,.137,.24),gold,.112)
        loop((0,4.066,.152),.864,.126,gold,n=26,axis='z',angles=(.856,6.424))
        lozenge((0,4.022,.176),.59,1.245,violet,fx=(0,.88))
        for j in range(4):
            x=(j-1.5)*.394
            lozenge((x,2.333,.17),.198,1.226,gold)
            lozenge((x,2.334,.179),.104,.861,'ffdab1',fx=(0,.81))
        for side in [-1,1]:
            block((side*1.098,3.575,.15),(.049,4.11,.036),gold)
        for x in [-3,3]:
            with local((x,0,.1)):
                for j in range(7):
                    a=j*.227-.735
                    height=u(.96,1.449)
                    post((a,.76,.17),.075,height-.76,'a37463 f3dca7',5)
                    lozenge((a,height+.076,.17),.165,.286,'efa24b fff5b7',fx=(0,.87))

def make():
    reset('Gallows',112)
    def tint(x,z,c,d):
        return mix(c,'564560',.54*smooth((7-abs(x))*.18))
    ground(15.72,15.56,'425059 616078 868391 8b847d','262539 4d4d63 787589',7.3,1.08,tint,depth=1.325,rough=.013)
    walls();belfry();yard()
    R.seed(198)
    part('Vestry')
    for sx in [-1,1]:
        for xx,h in [(2.27,4.44),(5.45,3.05),(8.56,3.772),(11.1,2.92)]:
            for j in range(3):
                x=sx*xx+u(-.45,.45)
                z=3.154+u(-.07,.02)
                length=u(.65,h)
                for i in range(7):
                    t=i/6
                    q=vec(x+.14*sin(t*5+j),6.031-t*length,z)
                    blade(q,q+vec((-1)**i*(.375-.2*t),-.39,.1),.26-t*.12,choice([ivy,lilac]),flow=.28)
    part('CoverRoof')
    for i in [-1,1]:
        with local((i*7.3,7.86,.163),y=.14*i):
            block((0,.5,0),(.54,3.06,.65),ash,.11)
            block((0,1.91,0),(.83,.27,.87),silver,.11)
        for j in range(3):
            with local((i*(4.6+j*2.7+u(-.51,.72)),6.02,3.42)):
                p=[(0,0,0),(-.09,.97,-1.33),(.38,1.53,-2.24),(.075,2.08,-3.06),(.52,2.44,-3.61)]
                pipe(p,[.13,.17,.096,.041,.012],'333445 425854 495455',n=4)
                for index in range(R.randint(8,20)):
                    v=u(.007,2.091)
                    q=vec(.18+u(-.33,.29),.18+v,-1.46*v)
                    blade(q,q+vec(u(-.72,.31),-.35,.48),.3,choice([ivy,ivy,lilac]),flow=.21)
    part('WidowsWalk')
    for i in range(332):
        x=u(-13.32,13.34);z=u(3.82,14.99)
        brush((x,.074 if abs(x)<2.1 else .016,z),u(.046,.148),u(.04,.081),choice(['dbb9d0','ab859e','9678a7','81718a']),tilt=u(-2,2))
    memorial()
    finish()
if __name__=='__main__':make()

