from gin import *
import struct, csv, io
from collections import Counter
s=next(sections('symstring_table'))[1]
names={}
for i in range(65536):
    h,p,l=unpack_from('<QQQ',s,64+24*i)
    if p: names[h>>32]=s[p:p+l].decode(errors='replace')
def scenes():
    for file,d in sections('nodes'):
        if not file.endswith('.gin'): continue
        nodes=[]
        for m in re.finditer(b'\xef\xbe\xad\xde'*2,d):
            a=m.start()-8
            if a<0 or a+264>len(d):continue
            h=unpack_from('<I',d,a+248)[0]
            if h not in names: continue
            typ,ptr=unpack_from('<QQ',d,a+112)
            x,y,z=unpack_from('<3f',d,a+100)
            nodes.append((names[h],typ,ptr,x,y,a))
        yield file,d,nodes
def translations():
    for n,d in sections('misc_files'):
        if 'lockit_other' in n:
            return {r['KEY-ID']:r['ZH S'] for r in csv.DictReader(io.StringIO(d.decode()))}
