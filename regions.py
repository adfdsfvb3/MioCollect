"""Resolve authored ship3 zone polygons in game coordinates (Steam 22054367)."""
from mesh import *
import math

WIDTH=4366.54
def zones():
    for f,d,ns in scenes():
        if f!='ship3.gin':continue
        for _,t,p,x,y,a in ns:
            if t!=9 or not (0<p<len(d)-48):continue
            q,l=unpack_from('<QQ',d,p+32)
            if not (0<q<len(d)-l and 0<l<100):continue
            key=d[q:q+l].decode().upper()
            n,_,v=unpack_from('<IIQ',d,p+16)
            if not (3<=n<10000 and 0<v<len(d)-8*n):continue
            tr=unpack_from('<12f',d,a+64)
            poly=[(x+tr[0]*u+tr[3]*w,y+tr[1]*u+tr[4]*w)
                  for u,w in struct.iter_unpack('<ff',d[v:v+8*n])]
            xs,ys=zip(*poly)
            yield key,poly,min(xs),max(xs),min(ys),max(ys)
        break

Z=list(zones())
def resolve(x,y):
    best=float('inf')
    tag=None
    for name,poly,x0,x1,y0,y1 in Z:
        X=x+round(((x0+x1)*.5-x)/WIDTH)*WIDTH
        if max(0,x0-X,X-x1)**2+max(0,y0-y,y-y1)**2>best:continue
        a,b=poly[-1]
        inside=False
        for c,d in poly:
            dx,dy=c-a,d-b
            if (b>y)!=(d>y) and X<a+(y-b)*dx/dy:inside=not inside
            r=max(0,min(1,((X-a)*dx+(y-b)*dy)/max(1.e-10,dx*dx+dy*dy)))
            dist=(X-a-r*dx)**2+(y-b-r*dy)**2
            if dist<best:best,tag=dist,name
            a,b=c,d
        if inside:return name,0
    return tag,math.sqrt(best)

# Subdivide long wings at named landmarks. Keep related transition rooms together.
NAMES='枢纽 居所 地基 都会 血之圣所 安港 钟塔 野生灌丛 步道 穹 典阁 天空舱 观测台 隐区 储藏库 制造厂 坩锅 实验室 深渊'.split()
def area(z):
    for prefix,name in [
        ('HUB','枢纽'),('LQ_RUINS','居所'),('LQ_UNDER','地基'),
        ('LQ_PEARL_ENCHASSEMENT','都会'),('LQ_PEARL_ASC','都会'),('LQ_PEARL_TRANSI','都会'),
        ('LQ_PEARL','血之圣所'),('LQ_CITY_BRIDGE','血之圣所'),('LQ_CITY','都会'),('LQ_VIN','步道'),
        ('GA_BOU_BELL','钟塔'),('GA_BOU_CHECKPOINT','钟塔'),('GA_BOU','安港'),('GA_PEARL','安港'),
        ('GA_ROOT','野生灌丛'),('GA_VIN','步道'),('GA_ROOF_LIBRARY','典阁'),('GA_ROOF_REQUIEM','典阁'),
        ('GA_ROOF_CORE','典阁'),('GA_ROOF','穹'),('TW_SIDE_OBS','观测台'),('TW_SIDE_SKY','观测台'),
        ('TW_SIDE_VIEW','观测台'),('TW_','天空舱'),('EN_','天空舱'),('GW_','枢纽'),
        ('ST_CUVES','坩锅'),('ST_SECURITY','隐区'),('ST_HANDS','储藏库'),
        ('ST_PEARL_HALYN','实验室'),('ST_PEARL','深渊'),
        ('ST_TUBE_FACTORY','制造厂'),('ST_TUBE_LABYTUBE','制造厂'),('ST_TUBE_TRANSI','制造厂'),
        ('ST_TUBE_CHASE','制造厂'),('ST_TUBE_TECH','制造厂'),('ST_TUBE_LIQUIDS','制造厂'),
        ('ST_TUBE','储藏库')]:
        if z.startswith(prefix):return name
    raise ValueError(z)
def generate():
    assert len(Z)==525 and len(faces)==4802
    rows=Path('catalog.tsv').read_text('utf8').splitlines()
    entries=[]
    for row in rows:
        key,_,_,_,face,mx,my,x,y=row.split('\t')
        if float(y):
            tag,dist=resolve(float(x),float(y))
            name=area(tag)
        else:
            name={'TRINKET:HUD':'枢纽','KEY:BUNKER_KEY':'安港'}[key]
            dist=1
        entries.append(f"{key}\t{name}\t{int(dist>0)}")
    codes=[]
    for i in range(len(faces)):
        x,y=[sum(col)/3 for col in zip(*world[3*i:3*i+3])]
        tag,_=resolve(x,y)
        codes.append(chr(65+NAMES.index(area(tag))))
    assert set(NAMES)=={e.split('\t')[1] for e in entries}
    Path('regions.tsv').write_text('\t'.join(NAMES)+'\n'+''.join(codes)+'\n'+'\n'.join(entries)+'\n','utf8',newline='\n')
    print(len(entries),'items in',len(NAMES),'regions')
if __name__=='__main__':generate()
