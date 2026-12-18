"""The Last Hour. Central court with four lockable gates, pillar orbit zero."""
from masonry import *
stone='565468 867c77 b6a38a dccbb0'
sand='91725f b99069 cca679 debf8d'
night='223143 354958 56626a'
brass='754634 b37643 e5ae5c f6d891'
gilt='a76939 f0bd70'
flag='641d32 a12737 c6433e de6942'
cyan='205169 2d8091 66b4ac'
old='59332c 985835 c68145'
grass='776548 aa9b52 e5ca77'
red='772339'

def layout():
    # Equivalent local centre and tile-centre test to mapgen/coliseum.rs.
    inside={(x,z) for x in range(-9,9) for z in range(-9,9) if abs(x+.5)+abs(z+.5)<=13}
    rim={(x,z) for x,z in inside if any((x+i,z+j) not in inside for i in (-1,0,1) for j in (-1,0,1))}
    gates={(x,z) for x,z in rim if abs(x+.5)<2 or abs(z+.5)<2}
    pillars=set()
    for x,z in [(-5,-5),(-4,-4),(-3,-3),(-1,-3),(0,-2)]:
        for i in range(4):
            pillars.add((x,z));x,z=-1-z,x
    assert len(gates)==16 and len(pillars)==20 and not (pillars&rim)
    lines=[''.join('+' if (x,z) in gates else '#' if (x,z) in rim else 'P' if (x,z) in pillars else '.' if (x,z) in inside else ' ' for x in range(-9,9)) for z in range(-9,9)]
    Path('patterns/coliseum.txt').write_text('\n'.join(lines)+'\n')
    return sorted(pillars)
def emblem(pos,w,h,facing=0,material=brass):
    # The hourglass used by the heralds. Vertical XY.
    with local(pos,y=facing):
        for s in [-1,1]:
            polygon([(-w*.51,h*.5*s,0),(w*.51,h*.5*s,0),(0,0,0)],[ramp(material,.99),ramp(material,.41),ramp(material,.61)])
            polygon([(-w*.29,h*.435*s,.012),(w*.29,h*.435*s,.012),(0,h*.19*s,.012)],red)
            block((0,h*.5*s,.013),(1.21*w,h*.068,.051),material)
def ember(pos,size):
    with local(pos,s=size):
        lathe(O,[(.22,0),(.26,.29),(.51,.51),(.571,.737),(.548,.85)],night,n=8)
        post((0,.68,0),.58,.111,brass,n=8)
        for i in [-1,0,1]:
            with local((i*.181,.75,.063*i),z=i*.37,s=1-.37*abs(i)):
                lathe(O,[(.123,0),(.316,.374),(.20,.801,.181,.071,.063),(.018,1.34,.01,-.04,0)],
                      ['f24f28','ff9b38','ffe38e','ffbc65'],n=5,fx=[(0,.86),(.13,.89),(.46,.89),(.93,.89)])
def paving():
    part('PatienceDial')
    lathe(O,[(8.8,-.11),(8.8,.009)],sand,n=28)
    for r,g,c in [(7.39,.145,'e5c895'),(7.01,.061,'985543'),(5.46,.14,'a97658'),(5.22,.061,'f1dda9'),(3.31,.13,'99473c'),(1.32,.145,'8f4331'),(1.19,.069,'ffda89')]:
        loop((0,.031,0),r,g,c,n=48)
    for j in range(56):
        with local(y=j*tau/56):
            h=.682 if j%7==0 else .364 if j%2==0 else .129
            block((0,.023,6.85-h*.49),(.112,.025,h),'a3654f')
    for j in range(8):
        with local((0,.039,0),y=j*pi/4,x=-pi/2):
            lozenge((0,4.254,.01),.447,1.57,'b47145 dba264')
    with local((0,.039,0),x=-pi/2):
        emblem(O,1.237,1.737,material='934431 ab5636')
    for j in range(230):
        a=u(0,tau);r=u(1.34,7.67)
        brush((r*cos(a),.019,r*sin(a)),u(.046,.364),u(.019,.092),tone(choice(['d1a172','c38f61','e3bb8b','dbb57e'])),u(-pi,pi))
    part('ContestPillars')
    for i,(x,z) in enumerate(layout()):
        with local((x+.5,0,z+.5)):
            r=hypot(x+.5,z+.5)
            h=.914+r*.18
            block((0,.173,0),(.998,.348,.998),stone,.093,.051)
            lathe(O,[(.496,.343),(.437,.555),(.443,h-.129),(.488,h)],'565563 85786c b6a489',shape=square(.172))
            lathe((0,h,0),[(.51,0),(.492,.155),(.45,.241)],stone,shape=square(.153))
            block((0,h-.122,0),(.92,.115,.924),red,.132)
            post((0,h+.246,0),.267,.019,brass,8)
            loop((0,h+.276,0),.292,.051,'703846',n=8)
def gate(i):
    part('Gatehouses')
    with local(y=i*pi/2):
        # A four-tile threshold, with the moving leaves pocketing into each return.
        for d in range(3):
            for x in [-1.5,-.5,.5,1.5]:
                slab((x,.024,8.62+.97*d),.489,.481,stone,.055)
        for s in [-1,1]:
            with local((s*3.44,0,8.491)):
                block((0,1.29,0),(2.86,2.74,1.03),stone,.019,.091)
                for y,w,h in [(.187,2.952,.434),(.56,2.939,.118),(2.534,2.931,.273)]:
                    block((0,y,0),(w,h,1.18),stone,.086,.038)
                block((-s*.78,2.181,0),(1.298,4.44,1.311),stone,.11,.091)
                for y,w,h in [(.47,1.51,.63),(2.89,1.481,.163),(4.28,1.565,.382)]:
                    block((-s*.78,y,0),(w,h,w),night,.119,.046)
                post((-s*.78,4.48,0),.78,.159,brass,n=8,phase=.39)
                ember((-s*.78,4.62,0),.92)
                for j in [0,pi]:
                    with local((-s*.78,0,0),y=j):
                        block((0,1.821,.679),(.49,1.948,.067),night)
                        lozenge((0,1.893,.725),.26,1.027,brass)
                        lozenge((0,1.927,.733),.122,.64,'fdc771',fx=(0,.86))
                with local((s*.62,0,.12)):
                    post((0,2.491,0),.084,2.61,brass,n=5)
                    flagpatch((0,4.722,.564),.868,2.58,flag,wind=.98,slant=-.171,lift=.139)
                    beam((-.53,4.75,.48),(.53,4.75,.48),.085,.084,brass)
                    gem((0,5.243,0),.272,.59,.246,brass,n=5)
                    lozenge((-.054,3.72,.723),.405,.84,'fcc780')
                # Metal brackets flank the waiting gate leaves.
                for y in [.88,1.426,2.14]:
                    block((s*.46,y,.602),(1.53,.105,.134),night)
        arch((0,2.649,8.515),2.033,1.276,.633,1.243,stone,n=14)
        for sign in [1,-1]:
            arch((0,2.669,8.505+sign*.644),2.042,1.342,.132,.116,brass,n=14)
        block((0,4.35,8.492),(4.058,.325,1.26),night,.034,.075)
        block((0,4.565,8.492),(4.223,.215,1.453),stone,.084,.057)
        for k in [0,pi]:
            with local((0,0,8.49),y=k):
                with local((0,4.28,.764),x=pi/2):
                    post((0,-.095,0),.865,.154,brass,8)
                    post((0,.061,0),.728,.045,'962c33',8)
                emblem((0,4.321,.885),.625,.924)
        for s in [-1,1]:
            # Two rigid leaves, translated in opposite directions in local gate axes.
            name='Door'+str(i)+('A' if s<0 else 'B')
            opened=world((s*3.104,0,8.497));closed=world((s*1,0,8.497))
            part(name,opened)
            with local((s*3.104,0,8.497)):
                for j in range(5):
                    x=(j-2)*.398
                    gate_x=s+x
                    h=2.635+1.335*sqrt(max(0,1-(gate_x/2.1)**2))
                    block((x,h*.5,0),(.393,h,.193),'482736 8d3635 9f4540',.108)
                    gem((x,h,0),.34,.418,.139,brass)
                for t in [-1,1]:
                    for y in [.393,2.624]:
                        block((0,y,t*.118),(1.96,.237,.095),night)
                        for x in [-.764,0,.764]:gem((x,y,t*.174),.114,.119,.061,brass)
                    block((-s*.914,1.791,t*.115),(.131,3.51,.099),brass)
                    q=vec(-s*1,1.518,t*.189)
                    polygon([q+Y*.849,q+X*s*.857,q-Y*.849],ramp(brass,.61))
                    polygon([q+Y*.695+Z*t*.009,q+X*s*.697+Z*t*.009,q-Y*.695+Z*t*.009],'482d37')
                    lozenge((-.708*s,1.515,t*.207),.319,.566,'ffd272',fx=(0,.84))
            key(name,'translation',[0,.14,.66,.8,1.0],[opened.tolist(),(.93*opened+.07*closed).tolist(),(.11*opened+.89*closed).tolist(),closed.tolist(),closed.tolist()],'Seal')


def corner(i):
    part('Arcades')
    with local(y=i*pi/2):
        with local((6.278,0,6.278),y=pi/4):
            block((0,1.195,0),(6.331,2.51,1.056),stone,.026,.059)
            block((0,.234,0),(6.553,.53,1.327),stone,.037,.04)
            block((0,2.47,0),(6.659,.203,1.329),night,.049,.043)
            block((0,2.683,0),(6.66,.231,1.446),stone,.034,.077)
            for j in range(-3,4):
                block((j*.989,2.978,0),(.576,.461,1.145),stone,.108,.071)
            for j in range(-2,3):
                with local((j*1.222,0,0)):
                    arch_panel((0,.588,.535),.431,.881,.491,'3c3642 58525a',.08,7)
                    surround((0,.588,.558),.452,.876,.537,.099,.139,stone,.054,6)
                    block((0,.553,.602),(1.18,.212,.204),stone)
                    lozenge((0,1.275,.624),.311,.511,'af9166')
                    block((0,1.321,-.55),(.359,1.881,.292),stone,.02)
            with local((0,2.861,.851)):
                flagpatch(O,1.367,2.439,flag,.66,-.202,.094)
                emblem((-.086,-.983,.131),.622,.921)
                beam((-.815,.014,0),(.821,.018,0),.127,.115,brass)
            for x in [-2.64,2.64]:
                post((x,2.833,0),.073,2.606,night,n=4)
                gem((x,5.61,0),.376,.575,.369,brass)
                with local((x,5.17,0),z=-pi/2):
                    flagpatch((0,0,.097),.91,1.83,flag if x<0 else cyan,.97,-.49,.238,forks=2)
            for j in range(17):
                x=u(-3.18,3.18);z=u(.736,2.153)
                spray((x,-.04,z),u(.251,.534),grass,5,.4)
                if j%2==0:rock((x,-.08,z),.286,u(.174,.38),.223,stone,n=5)
def make():
    reset('Coliseum',1129)
    def shade(x,z,c,d):
        return mix(c,'835445',.38*smooth((hypot(x,z)-8)/3))
    ground(11.98,11.98,'8c715e c09a71 dfc18f','5c5156 7c6b65 97826c b9a27d',2.44,.91,shade,depth=1.12,rough=.014)
    paving()
    for i in range(4):
        gate(i);corner(i)
    finish()
if __name__=='__main__':make()

