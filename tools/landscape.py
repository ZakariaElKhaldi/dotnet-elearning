"""Draw the landing panorama from geometry. Run from the repository root."""
import math
import random
import subprocess
import tempfile
from pathlib import Path

random.seed(38)
rand = random.uniform
parts = ['<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="760">']
add = parts.append

def gradient(name, a, b):
    add(f'<linearGradient id="{name}" x2="0" y2="1"><stop stop-color="#{a}"/><stop offset="1" stop-color="#{b}"/></linearGradient>')

def path(c, d):
    fill = c if c.startswith('url') else '#' + c
    add(f'<path fill="{fill}" d="{d}"/>')

def polygon(c, points):
    path(c, 'M' + ' '.join(f'{x:.1f},{y:.1f}' for x,y in points) + 'Z')

def rough(points, amount=.10):
    result = [points[0]]
    def segment(a,b):
        x,y = a
        u,v = b
        size = math.hypot(u-x,v-y)
        if size < 5:
            result.append(b)
            return
        t = rand(.39,.61)
        s = rand(-amount,amount)
        mid = (x+(u-x)*t+(v-y)*s,y+(v-y)*t-(u-x)*s)
        segment(a,mid)
        segment(mid,b)
    for a,b in zip(points,points[1:]):
        segment(a,b)
    return result

def ridge(c, pts, amount=.09):
    polygon(c,rough(pts,amount)+[(1660,800),(-10,800)])

def pine(x,y,h,c):
    w = h*rand(.10,.19)
    polygon(c,[(x-h*.012,y),(x,y-h),(x+h*.013,y)])
    for side in [-1,1]:
        pts = [(x,y-h)]
        for i in range(1,16):
            t = i/17
            a = w*side*t**.78*rand(.66,1.13)
            b = y-h+t*h
            pts.extend([(x+a*.39,b-h*.056),(x+a*.8,b-h*.026),(x+a*.7,b-h*.028),
                        (x+a,b),(x+a*.72,b-h*.005),(x+a*.9,b+h*.012),(x+a*.32,b-h*.01)])
        polygon(c,pts+[(x,y-h*.12)])

def forest(c,pts,height):
    ridge(c,pts,.025)
    for (x,y),(u,v) in zip(pts,pts[1:]):
        while x<u:
            pine(x,y+height*.18,rand(.38,1.38)*height,c)
            step = rand(.06,.22)*height
            y += (v-y)*step/(u-x)
            x += step

gradient('sky','fffbf1','ffdda1')
gradient('sun','ff7441','ffbf54')
gradient('mount','366c76','91bdab')
gradient('valley','236367','68a48c')
gradient('hill','96ab50','30683e')
path('url(#sky)','M0 0H1600V760H0Z')
add('<circle cx="1242" cy="242" r="155" fill="url(#sun)"/>')
for x,y,k in [(730,227,.7),(1175,168,.52),(1310,209,.83),(554,377,.72),(1383,96,.48)]:
    add(f'<g transform="translate({x} {y}) scale({k})">')
    path('fffdf3','M0 0 Q25 -5 83 -6 Q98 -23 138 -18 C156 -48 182 -62 225 -52 Q277 -49 284 -20 Q323 -30 350 -7 L445 0Z')
    path('fffdf3','M-60 10 L140 6 220 11Z')
    add('</g>')
for x,y,k,r in [(872,133,1,-12),(928,112,.63,13),(910,166,.54,6),(1443,156,.56,-14),(831,167,.48,-8)]:
    add(f'<g transform="translate({x} {y}) rotate({r}) scale({k})">')
    path('174140','M-24 -9Q-8 -9 0 -1Q8 -10 25 -11Q8 -5 0 6Q-6 -4 -24 -9')
    add('</g>')

ridge('eec48c',[(-20,641),(430,592),(646,488),(749,394),(768,400),(860,331),(964,426),(1240,321),(1450,251),(1620,316)])
ridge('b7c9ae',[(-20,671),(440,610),(675,498),(816,371),(835,386),(920,309),(1120,490),(1290,315),(1360,349),(1510,239),(1620,354)])
# Faceted peaks, with separate lit faces, snowfields and ridges
def mountain(x,y,k):
    add(f'<g transform="translate({x} {y}) scale({k})">')
    left=rough([(0,0),(-38,54),(-56,61),(-139,168),(-180,187),(-207,230),(-247,251),(-339,352),(-528,457)],.075)
    right=rough([(0,0),(65,81),(88,93),(131,161),(158,143),(275,282),(360,320),(550,538)],.075)
    polygon('url(#mount)',left[::-1]+right+[(0,620)])
    def face(c,p):
        polygon(c,rough(p,.074))
    polygon('6b9b91',left+rough([(-394,437),(-232,345),(-142,232),(-105,229),(-58,143),(0,0)],.09))
    face('225860',[(0,0),(25,118),(115,264),(18,166),(-16,155),(-57,248),(-171,344),(-66,203)])
    face('285b64',[(155,152),(188,232),(239,341),(178,277),(115,265)])
    face('448087',[(-203,230),(-235,306),(-351,398),(-332,357)])
    polygon('fff5d8',left[:next(i for i,p in enumerate(left) if p[1]>274)]+rough([(-258,271),(-196,236),(-189,248),(-113,174),(-126,209),(-53,127),(-68,179),(-30,120),(-44,179),(-17,101),(0,0)],.08))
    polygon('c3d7cc',right[:next(i for i,p in enumerate(right) if p[1]>210)]+rough([(202,212),(160,162),(151,204),(111,177),(125,219),(68,147),(72,161),(11,56),(20,99),(0,0)],.08))
    for p in [
        [(0,0),(-24,102),(-2,57),(9,84)], [(-95,195),(-174,286),(-212,301)],
        [(-100,200),(-120,252),(-165,305)],[(-310,332),(-214,265),(-268,322)],
        [(158,144),(108,213),(149,179)],[(11,24),(104,139),(75,114)],
        [(-22,173),(-44,253),(-33,201)],[(20,123),(37,182),(73,211)],
        [(-180,206),(-259,308),(-222,259)]]:
        face('fff1cd',p)
    add('</g>')

mountain(1438,237,.88)
mountain(1098,122,1)
ridge('url(#valley)',[(-20,682),(425,618),(701,534),(792,479),(864,487),(965,421),(978,435),(1010,430),(1060,391),(1180,488),(1430,361),(1610,319)],.065)
ridge('498982',[(-20,663),(325,651),(605,597),(820,538),(985,530),(1180,452),(1270,438),(1370,407),(1610,306)],.045)
forest('2d6c64',[(0,724),(540,610),(840,588),(1040,552),(1240,513),(1610,328)],18)
path('97cfc1','M0 605H1021L1360 760H0Z')
for i in range(100):
    x,y = rand(525,1100),rand(605,720)
    polygon('fff0b4',[(x,y),(x+rand(6,88),y),(x+1,y+rand(.4,2))])
forest('588b64',[(-10,604),(176,632),(322,615),(420,601),(553,615),(715,647),(805,650)],23)
forest('216056',[(-10,605),(230,690),(380,669),(660,706),(930,764),(1650,777)],38)
forest('114a44',[(780,729),(969,615),(1137,581),(1294,510),(1477,459),(1620,397)],46)
for x,h in [(1430,183),(1411,136),(1484,285),(1542,344),(1510,248),(1594,453),(1367,127),(1033,95),(1070,71)]:
    pine(x,585,h,'104840')
for x,h in [(1528,276),(1573,480),(1620,435),(1455,184),(1495,212),(1138,127),(1104,83)]:
    pine(x,580,h,'073a36')

# A grassy switchback and a trail marker
hill=[(-20,714),(322,720),(540,756),(745,711),(951,662),(1094,595),(1248,555),(1324,537),(1540,569),(1640,612)]
ridge('url(#hill)',hill,.025)
path('c6be59','M721 720 Q1070 647 1130 589 L1263 550 1380 533 1460 556 1341 549 1245 576 1310 575 1123 625 1160 600 967 678Z')
path('e99e47','M695 767Q830 707 1116 664C1393 622 979 614 1268 551C1041 614 1524 596 1191 685Q1014 731 1000 770Z')
path('ffda86','M755 763Q861 710 1123 664C1393 622 979 614 1268 551C1030 611 1477 600 1161 683L995 730 1104 695Q987 719 954 763Z')
for i in range(60):
    x,y=rand(750,1064),rand(720,767)
    polygon('edb663',[(x,y),(x+rand(6,44),y-4),(x+5,y+rand(1,4))])
path('193e31','M1287 560l-88 15 116 -9 58 -18Z')
add('<g transform="translate(1300 552) rotate(3)">')
path('603820','M-14 5V-240L0 -248 14 -241V4Z')
path('bb602a','M-14 5V-240L-6 -244V0Z')
for y,flip,c in [(-204,1,'bd5425'),(-144,-1,'e78c36')]:
    add(f'<g transform="translate(0 {y}) scale({flip} 1) rotate(-4)">')
    path('69391c','M-52 -22H89L122 1 93 27H-52Z')
    path(c,'M-52 -22H89L120 0 89 21H-52Z')
    path('ffc362','M-52 -22H89L110 -6 88 -18 -52 -16Z')
    path('fff0be','M25 -3H76L63 -12H74L92 0 74 12H63L76 3H25Z')
    add('<circle r="4" fill="#4c301e"/>')
    add('</g>')
add('</g>')

for x,h in [(16,215),(53,171),(93,127),(142,142),(220,96),(322,100),(530,103),(572,91),(490,137),(378,90),(450,86),(245,135)]:
    pine(x,741,h,'0e4942')
forest('093935',[(-8,633),(217,719),(405,706),(548,718),(753,789),(1640,790)],19)
ridge('124736',[(1024,786),(1226,723),(1352,643),(1466,600),(1620,562)],.035)
ridge('0b372f',[(1172,787),(1324,726),(1544,658),(1620,615)],.035)
for x,y,scale in [(1289,557,.42),(1364,550,.4),(1072,627,.4),(1428,665,1),(1560,634,1.4),(1301,748,1.4),(535,755,1.1),(172,740,1.5),(326,757,1)]:
    for i in range(55):
        a,b = x+rand(-110,110)*scale,y+rand(-8,22)*scale
        h=rand(6,54)*scale
        u=a+rand(-18,18)*scale
        polygon(random.choice(['345d30','81a039','d6bd4a','173f28']),[(a-2*scale,b+11*scale),(u,b-h),(a+2*scale,b+8*scale)])
        if rand(0,1)<.31:
            col=random.choice(['ff6726','ff9c21','ffd451','ff6a27','fff5d3'])
            add(f'<g transform="translate({u} {b-h}) rotate({rand(-40,40)}) scale({scale*rand(.3,1.2)})">')
            path(col,'M0 3 Q-10 3 -9 -8 Q-6 -10 -3 -7 Q0 -13 4 -7 Q6 -10 10 -8 Q9 2 0 3')
            add('</g>')
add('</svg>')
with tempfile.TemporaryDirectory() as temp:
    svg = Path(temp)/'trail.svg'
    svg.write_text(''.join(parts))
    png = Path(temp)/'trail.png'
    subprocess.run(['inkscape',svg,'-w','2560', '-o',png],check=True)
    subprocess.run(['convert',png,'-seed','17','-attenuate','.022','+noise','Gaussian','-quality','84',
                    'eLearning/wwwroot/images/trail.webp'],check=True)
