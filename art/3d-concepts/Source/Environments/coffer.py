"""The Third Share. A common camp coffer with three separately moving options."""
from masonry import *
import studio as st
cedar='3b2430 683834 985233 be7440'
oak='372537 553b3e 795142 946548'
ink='101d2e 1d3345 27445b 3e5a65'
blue='122a39 17505b 1b7476 409284'
brass='744130 ae6935 d9a24d f4ce77 ffe6a1'
bright='bc7336 f7ce6e fff2c2'
gold='d19a4e'
leather='613633 974531 c35d39'
silk='782334 b32732 f35235'
shine='298877 68e5b0 d6ffdf'
paper='c49353 ead39a fff3c9'
aura=(0,.88)

def archlid(x1,x2,pal,r=.478,thick=.052,a=-.008,b=pi+.008,n=14):
    # Arc along the length of the barrel. Each board has a real inside.
    pts=[];cs=[];faces=[]
    for j,q in enumerate(rng(a,b,n+1)):
        for dx,f,k in [(x1,r,.6),(x2,r,.86),(x2,r-thick,.24),(x1,r-thick,.16)]:
            pts.append((dx,.719+sin(q)*f*.768,cos(q)*f))
            cs.append(ramp(pal,.24*sin(q)+.72*k))
        if j:
            faces+=strip(list(range(j*4-4,j*4)),list(range(j*4,j*4+4)),reverse=True)
    faces.extend([(0,1,2),(0,2,3)])
    m=n*4;faces.extend([(m,m+2,m+1),(m,m+3,m+2)])
    mesh(pts,faces,cs)
def pin(pos,size=.017,col=bright):
    with local(pos,x=pi/2):
        lathe(O,[(size,0),(size*.9,size*.42),(size*.52,size*.743)],col,6)
def lock_face():
    # The three bezels are visible at game scale.
    with local((0,.58,.558)):
        with local(x=pi/2):
            post((0,-.062,0),.203,.079,brass,8,phase=pi/8)
            post((0,.016,0),.166,.022,ink,8,phase=pi/8)
        loop((0,0,.042),.151,.009,bright,n=20,axis='z')
        for j in range(3):
            with local(z=j*tau/3):
                lozenge((0,.078,.045),.102,.136,brass)
                lozenge((0,.078,.049),.062,.097,shine,fx=aura)
        pin((0,0,.049),.032)
def body():
    part('Coffer')
    block((0,.145,0),(1.56,.139,.91),oak,.14,.03)
    for s in [-1,1]:
        for t in [-1,1]:
            with local((.647*s,0,.34*t)):
                lathe(O,[(.115,-.056,.119),(.125,.055,.128),(.079,.118,.09),(.128,.173,.117)],brass,shape=square(.23))
        with local(y=0 if s==1 else pi):
            for j in range(4):
                y=.237+j*.128
                block((0,y,.438),(1.467,.124,.081),tone(ramp(blue,[.34,.61,.76,.51][j]),.054),bevel=.006)
                for i in range(4):
                    x=u(-.64,.64)
                    polygon([(x-.062,y+.014,.48),(x+.091,y+.012,.48),(x+.128,y+.02,.48),(x-.031,y+.024,.48)],ramp(blue,u(.43,.78)))
            for idx in [-1,1]:
                x=idx*.488
                block((x,.43,.49),(.166,.385,.049),leather,bevel=.008)
                for dx in [-1,1]:
                    block((x+dx*.069,.43,.517),(.018,.378,.011),bright)
                for h in [.281,.586]:pin((x,h,.52),.025)
                with local((idx*.682,.437,.48)):
                    block(O,(.122,.376,.077),brass,bevel=.012)
                    pin((0,-.133,.043),.022)
                    pin((0,.127,.043),.022)
            for y in [.182,.673]:
                block((0,y,.467),(1.622,.107,.118),brass,.081,.012)
                block((0,y-.026,.529),(1.553,.016,.016),bright)
        with local((.727*s,.433,0),y=pi*s/2):
            block(O,(.874,.481,.07),oak)
            for t in [-1,1]:
                block((.342*t,0,.049),(.131,.531,.056),blue,bevel=.009)
                block((0,.242*t,.02),(1.034,.103,.114),brass,.08,.01)
                with local((.219*t,.062,.066),x=pi/2):
                    post(O,.076,.066,brass,8)
            pipe([(-.219,.061,.085),(-.259,-.039,.134),(-.171,-.139,.139),(.171,-.139,.139),(.259,-.039,.134),(.219,.061,.085)],.032,brass,6,s=2)
            beam((-.14,-.139,.14),(.14,-.139,.14),.083,.082,leather,.181)
    # Deep fabric liner and three gold-lined slots.
    block((0,.379,0),(1.412,.229,.789),ink)
    for s in [-1,1]:
        block((s*.229,.544,0),(.039,.149,.835),brass,bevel=.012)
    for j,hue in enumerate(['376e75','873a48','674589']):
        x=(j-1)*.448
        block((x,.498,0),(.382,.026,.703),hue,.09)
        block((x,.534,0),(.301,.053,.516),paper,.08,.007)
        block((x,.564,0),(.255,.012,.464),hue,.088)
        with local((x,.579,0),x=-pi/2):lozenge(O,.113,.187,bright)
    # A string of five local seals, one for each faction.
    for i,c in enumerate(['e75838','987bd4','acd565','62c5eb','ffe283']):
        x=(i-2)*.142
        lozenge((x,.319,.499),.108,.107,brass)
        lozenge((x,.319,.502),.067,.069,c,fx=(0,.81))
    for x in [-.529,.529]:
        with local((x,.708,-.487),z=-pi/2):
            post((0,-.119,0),.042,.238,brass,n=8)
    # Wax-red cord, tied under the left handle.
    with local((-.801,.49,.27),y=-.438):
        pipe([(0,0,0),(-.013,-.081,.016),(.015,-.147,.022)],[.017,.016,.014],silk,5,s=2)
        gem((0,-.156,.022),.083,.109,.086,brass,n=6)
        flagpatch((0,-.186,.022),.074,.246,silk,.231,-.086,.026,2)
        flagpatch((.034,-.186,.034),.064,.226,silk,.15,.041,.019)
    part('Lid',(0,.714,-.487))
    for i in range(11):
        archlid(-.74,.74,tone(ramp(blue,.45+.32*sin((i+.17)*pi/11)),.09),a=i*pi/11+.002,b=(i+1)*pi/11-.003,n=2)
    archlid(-.678,.678,ink,.43,.028,n=18)
    for s in [-1,1]:
        with local((s*.73,.717,0),y=s*pi/2):
            arch_panel(O,.469,0,.359,cedar,0,16)
            arch_panel((0,0,.02),.376,.001,.293,blue,0,14)
            lozenge((0,.132,.032),.31,.213,brass)
            lozenge((0,.132,.034),.22,.128,shine,fx=aura)
        archlid(s*.488-.082,s*.488+.082,leather,.498,.044,n=15)
        for d in [-1,1]:archlid(s*.488+d*.073-.01,s*.488+d*.073+.01,bright,.506,.032,n=14)
        archlid(s*.718-.064,s*.718+.064,brass,.512,.091,n=14)
        for j in [1,3,5,7,9,11,13]:
            a=pi*j/14
            with local((s*.489,.719+.384*sin(a),.501*cos(a)),x=-a):
                pin(O,.019)
    for c in [-1,1]:
        for j in range(5):
            a=.615+j*.207
            with local((c*(.194+.031*j),.719+.376*sin(a),.486*cos(a)),x=-a):
                lozenge(O,.081,.071,'e1b75f')
                lozenge((.103*c,0,.002),.029,.036,'dfbe6b')
    for z in [-.491,.491]:
        block((0,.745,z),(1.572,.054,.067),bright,bevel=.009)
    for x in [-.354,.354]:
        block((x,.724,0),(.109,.035,.869),brass)
    # On opening, inlaid lines move away with the lid.
    with local((0,1.113,0),x=-pi/2):
        lozenge(O,.535,.504,brass)
        lozenge((0,0,.002),.446,.418,ink)
        lozenge((0,0,.005),.201,.24,shine,fx=aura)
        for s in [-1,1]:lozenge((.326*s,0,.003),.122,.098,bright)
    with local((0,1.012,0),x=pi/2):
        lozenge(O,.643,.469,brass)
        lozenge((0,0,.003),.501,.347,ink)
        lozenge((0,0,.006),.247,.274,shine,fx=aura)
    block((0,.78,.527),(.224,.194,.05),brass,.142,.012)
    lock_face()
    times=[0,.09,.296,.595,.74,.923,1.46]
    angles=[0,-.03,-.898,-1.916,-1.782,-1.831,-1.831]
    key('Lid','rotation',times,[[sin(a*.5),0,0,cos(a*.5)] for a in angles],'Offer')


def cards():
    for j in range(3):
        k='Card'+str(j+1);s=j-1
        p=vec(s*.43,.36,.042);target=vec(s*.484,1.299 if s else 1.51,.184 if s else .229)
        part(k,p)
        with local(p):
            w=.367;h=.583
            a=['17616d','8c2d38','574078'][j]
            block(O,(w,h,.024),paper,.083,.005)
            block((0,0,.014),(w-.023,h-.027,.009),gold)
            block((0,0,.02),(w-.038,h-.039,.006),a)
            for e in [-1,1]:
                lozenge((0,e*.222,.025),.077,.056,bright)
                for f in [-1,1]:
                    lozenge((f*.131,e*.21,.027),.027,.037,paper)
                    beam((.12*f,.17*e,.029),(.08*f,.21*e,.029),.008,.005,bright)
            loop((0,0,.027),.139,.006,bright,n=24,axis='z')
            if j==0:
                for m in range(3):
                    with local((0,0,.036),z=m*tau/3):
                        lozenge((0,.061,0),.063,.149,'f2d888',fx=aura)
                        lozenge((0,.067,.0009),.03,.089,'73e9c5',fx=aura)
            if j==1:
                for m in range(8):
                    with local((0,0,.034),z=m*tau/8):lozenge((0,.073,.0001*m),.034,.117,bright,fx=aura)
                lozenge((0,0,.038),.118,.146,'fff295',fx=aura)
            if j==2:
                loop((0,.006,.03),.091,.024,bright,angles=(.62,5.91),n=20,axis='z',fx=aura)
                lozenge((.009,.006,.034),.066,.138,'eff3ff',fx=aura)
        start=.456+.043*j
        times=[0,start,start+.166,start+.45,start+.66,1.46]
        key(k,'translation',times,[p.tolist(),p.tolist(),(p*.63+target*.37).tolist(),(target+Y*.069).tolist(),target.tolist(),target.tolist()],'Offer')
        key(k,'scale',times,[[.015]*3,[.015]*3,[.58]*3,[1.033]*3,[1]*3,[1]*3],'Offer')
        key(k,'rotation',times,[[0,0,sin(a/2),cos(a/2)] for a in [0,0,-.076*s,-.286*s,-.213*s,-.213*s]],'Offer')

def make():
    reset('Coffer',90);st.viewscale=.114
    ground(1.886,1.47,'47725a 809958 beb972 c2c690','45534b 695f56 808260',shape=2.49,spacing=.193,depth=.113,rough=.036,center=(-.215,-.023))
    # The optional clearing detaches at ground level. All chest parts share one origin.
    part('Meadow')
    for x,z,r in [(.912,-.09,.25),(-1.04,.71,.22),(.78,.79,.24),(-1.751,-.399,.181),(-.63,.99,.153),(.117,-.82,.289),(1.2,-.46,.209)]:
        rock((x,-.142,z),r,u(.133,.201),r*.79,'504b47 727365 a49e79',6,.673)
    slab((-1.399,-.021,-.099),.611,.461,'837455 b9a172 e3c781',.118,.028)
    slab((-1.242,-.018,.401),.409,.141,'837455 a88c65 c8ac72',.174,.027)
    slab((-1.747,-.014,.489),.268,.161,'837455 a88c65 c8ac72',.091,.029)
    for j in range(38):
        a=u(0,tau);x=u(1.049,1.382)*cos(a);z=u(.754,1.119)*sin(a)
        if abs(x)<.671 and z>.54:continue
        if x<-.731 and -.58<z<.503:
            x-=.482;z+=.046 if z>0 else -.21
        thicket((x,-.052,z),.146,.13,3,u(.131,.312),'335a4e 649346 c2d366','da9838 f9df85 fff3b8',.032)
    for i in range(18):
        x,z=u(-.78,.78),u(.67,1.169)
        brush((x,-.015,z),u(.021,.131),u(.012,.036),'ccb975',tilt=u(-.71,.71))
    body();cards()
    finish()
if __name__=='__main__':make()

