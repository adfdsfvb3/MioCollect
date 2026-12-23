from nodes import *
data=next(d for n,d in sections('map_nodes') if n=='ship3.map.gin')
def mesh():
    for m in re.finditer(b'\xef\xbe\xad\xde'*2,data):
        a=m.start()-8
        if a<0 or a+264>len(data):continue
        if names.get(unpack_from('<I',data,a+248)[0])=='MapMesh':
            return unpack_from('<Q',data,a+120)[0],unpack_from('<12f',data,a+64)
    raise ValueError('MapMesh')
ptr,transform=mesh()
def array(i,fmt):
    count,cap,p=unpack_from('<IIQ',data,ptr+i*16)
    return list(struct.iter_unpack('<'+fmt,data[p:p+count*struct.calcsize('<'+fmt)]))
def vertex(v):
    return tuple(transform[i+9]+sum(transform[j*3+i]*v[j] for j in range(3)) for i in range(3))
vertices=list(map(vertex,array(0,'3f')))
world=[(u*6017-4478,v*6017-1624.5) for u,v in array(10,'2f')]
indices=[v[0] for v in array(8,'i')]
faces=[v[0] for v in array(9,'i')]
rooms=[data[p:p+l].decode() for p,l in array(13,'QQ')]
flags=[v[0] for v in array(14,'i')]
def locate(x,y):
    for i,face in enumerate(faces):
        a,b=world[3*i]
        c,e=world[3*i+1]
        g,h=world[3*i+2]
        den=(e-h)*(a-g)+(g-c)*(b-h)
        if abs(den)<1e-7: continue
        r=((e-h)*(x-g)+(g-c)*(y-h))/den
        if not -1e-5<=r<=1.00001:continue
        s=((h-b)*(x-g)+(a-g)*(y-h))/den
        if min(s,1-r-s)<-1e-5:continue
        position=[sum(w*vertices[indices[i*3+j]][k] for j,w in enumerate((r,s,1-r-s))) for k in range(3)]
        return face,rooms[face],flags[face],position

def nearest(x,y):
    best=75**2
    result=None
    for i,face in enumerate(faces):
        for j in range(3):
            l,r=3*i+j,3*i+(j+1)%3
            a,b=world[l]
            if abs(a-x)>250 or abs(b-y)>250:continue
            c,e=world[r]
            u,v=c-a,e-b
            t=max(0,min(1,((x-a)*u+(y-b)*v)/max(1e-8,u*u+v*v)))
            dist=(a+t*u-x)**2+(b+t*v-y)**2
            if dist<best:
                best=dist
                pos=[(1-t)*vertices[indices[l]][k]+t*vertices[indices[r]][k] for k in range(3)]
                result=face,rooms[face],flags[face],pos
    return result
