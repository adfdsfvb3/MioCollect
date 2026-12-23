import re,sys,collections
from pathlib import Path
def read(p):
 d=Path(p).read_text(encoding='utf8')
 return {k for k,v in re.findall(r'pairs\.\d+\.key = String\("([^"]+)"\)\s+pairs\.\d+\.value.flags = Flags\((.*)\)',d) if '"Acquired"' in v}

items=[s.split('\t') for s in Path('catalog.tsv').read_text('utf8').splitlines()]
assert len(items)==len({r[0] for r in items})==255
assert all(len(r)==9 and r[2] and -1<=int(r[4])<1241 for r in items)
names,triangles,*rows=Path('regions.tsv').read_text('utf8').splitlines()
areas=names.split('\t')
zones={key:(name,near=='1') for key,name,near in (r.split('\t') for r in rows)}
assert len(areas)==len(set(areas))==19 and set(areas)=={z for z,_ in zones.values()}
assert len(rows)==len(zones)==len(items) and zones.keys()=={r[0] for r in items}
assert len(triangles)==4802 and all(0<=ord(c)-65<len(areas) for c in triangles)
assert sum(int(r[4])>=0 for r in items)==252
for p in [*Path('research/analyzer/src/data').glob('*.save'),*map(Path,sys.argv[1:])]:
    ks=read(p)
    txt=p.read_text(encoding='utf8')
    bosses=set(re.findall(r'pairs\.\d+\.key = String\("(BOSS:\w+)"\)\s+pairs\.\d+\.value.flags = Flags\([^\n]*\)\s+pairs\.\d+\.value.count = i32\([1-9]\d*\)',txt))
    missing=[r for r in items if r[0] not in (bosses if r[0].startswith('BOSS:') else ks)]
    print(p.name,len(items)-len(missing),len(missing),collections.Counter(r[1] for r in missing))
    if p.name=='highest_known.save':assert not missing,missing
    if p.name.startswith('slot_'):
        lines=['# MIO 分区收集清单','','按地图 Mod 的 19 个区域统计，边界附近的分区可能有偏差。此清单为读取存档时的快照。','']
        for area in areas:
            total=sum(zones[r[0]][0]==area for r in items)
            here=[r for r in missing if zones[r[0]][0]==area]
            got=total-len(here)
            state=f'缺 {len(here)} 项' if here else '已收齐'
            lines += [f'## {area}　{got}/{total}（{got/total:.1%}）　{state}','']
            for r in sorted(here,key=lambda r:r[1]):
                hint='仅清单' if r[4]=='-1' else r[3]+(' · 分区估计' if zones[r[0]][1] and '附近' not in r[3] else '')
                name=r[2] if r[2].startswith(r[1]) else r[1]+'　'+r[2]
                lines.append(f'- [ ] {name}　{hint}')
            if here:lines.append('')
        Path('存档缺项清单.md').write_text('\n'.join(lines),'utf8')
