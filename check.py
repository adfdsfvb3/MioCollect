import re,sys,collections
from pathlib import Path
def read(p):
 d=Path(p).read_text(encoding='utf8')
 return {k for k,v in re.findall(r'pairs\.\d+\.key = String\("([^"]+)"\)\s+pairs\.\d+\.value.flags = Flags\((.*)\)',d) if '"Acquired"' in v}

items=[s.split('\t') for s in Path('catalog.tsv').read_text('utf8').splitlines()]
assert len(items)==len({r[0] for r in items})==255
assert all(len(r)==9 and r[2] and -1<=int(r[4])<1241 for r in items)
for p in [*Path('research/analyzer/src/data').glob('*.save'),*map(Path,sys.argv[1:])]:
    ks=read(p)
    txt=p.read_text(encoding='utf8')
    bosses=set(re.findall(r'pairs\.\d+\.key = String\("(BOSS:\w+)"\)\s+pairs\.\d+\.value.flags = Flags\([^\n]*\)\s+pairs\.\d+\.value.count = i32\([1-9]\d*\)',txt))
    missing=[r for r in items if r[0] not in (bosses if r[0].startswith('BOSS:') else ks)]
    print(p.name,len(items)-len(missing),len(missing),collections.Counter(r[1] for r in missing))
    if p.name=='highest_known.save':assert not missing,missing
    if p.name.startswith('slot_'):
        print(' | '.join(f'{r[1]} {r[2]}' for r in missing))
        import math
        gates=[r for r in items if r[1]=='网络点']
        def delta(row,gate):
            return math.remainder(float(row[7])-float(gate[7]),4366.54),float(row[8])-float(gate[8])
        def area(row):
            if row[7:]==['0','0']:return None
            return min(gates,key=lambda g:math.hypot(*delta(row,g)))
        def tip(row,gate):
            if not gate:return '仅清单'
            x,y=delta(row,gate)
            if math.hypot(x,y)<15:return '网络点旁'
            return ['右','右上','上','左上','左','左下','下','右下'][round(math.atan2(y,x)*4/math.pi)%8]+'方'
        got=len(items)-len(missing)
        lines=['# MIO 存档缺项清单', '',f'本次读取 {p.stem}，已完成 **{got}/{len(items)}（{got/len(items):.1%}）**，还缺 **{len(missing)} 项**。','',
               '按邻近网络点分组。方向来自世界坐标，只供找路参考，可能与变换后的下层地图方向不同。编号沿用本 Mod 清单。古董拾取和鉴定分别计数。此文件为快照，游戏内面板会随进度更新。','',
               ' | '.join(f'{k} {v}' for k,v in collections.Counter(r[1] for r in missing).most_common()),'']
        for gate in [*gates,None]:
            here=[r for r in missing if area(r)==gate]
            if not here:continue
            lines += ['## '+(gate[2]+'周边' if gate else '其他')+' · 缺 '+str(len(here))+' 项','']
            for r in here:
                hint='仅清单' if r[4]=='-1' else r[3]
                lines.append(f'- [ ] {r[1]}　{r[2]}　{tip(r,gate)}　{hint}')
            lines.append('')
        Path('存档缺项清单.md').write_text('\n'.join(lines),'utf8')
