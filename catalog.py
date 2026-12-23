"""Generate the offline catalogue for Steam 22054367 (Python 3.14)."""
from mesh import *
import json
C=json.loads(Path('research/analyzer/src/data/collectibles.json').read_text('utf8'))
T=translations()
for n,d in sections('misc_files'):
    if 'non_spoken' in n:
        T.update({r['KEY-ID']:r['ZH S'] for r in csv.DictReader(io.StringIO(d.decode())) if r['KEY-ID'].endswith('_title')})
points={}
def add(key,x,y,source='现场'):
    if key not in points and 90<y<3400 and -4400<x<1300:
        points[key]=(x,y,source)
def string_at(d,p):
    if 0<p<len(d)-16:
        q,l=unpack_from('<QQ',d,p)
        if 0<l<110 and 0<q<len(d)-l:
            return d[q:q+l].decode(errors='ignore')
    return ''
for f,d,ns in scenes():
    for n,t,p,x,y,a in ns:
        if not n or not 0<p<len(d)-100 or not 90<y<3400: continue
        if t==26:
            key=string_at(d,unpack_from('<Q',d,p+48)[0])
            if f!='ship3.gin' or key in ['CANDLE:9','CANDLE:10','CHEST_KEY:2']:
                add(key,x,y)
        if t==52: add('CARCASS:'+string_at(d,p+24),x,y)
        if t==56: add('DATAPAD:'+string_at(d,p),x,y)
        if t==66: add('BOSS:'+string_at(d,p),x,y)
        if t==25:
            for prefix in ['CHECKPOINT:','OVERSEER:']:add(prefix+string_at(d,p+8),x,y)
        if t==23:
            k=string_at(d,p+8)
            npc={'HACKER_HOOK':'HOOK','HACKER_SPIDER':'SPIDER','HACKER_GLIDE':'GLIDE','HACKER_BLOCK':'BLOCK',
                 'HACKER_ORBSHOOT':'ORB_SHOOT','HACKER_SPIDER_GOO':'SPIDER_GOO','HACKER_MANARESET':'HIT_RECHARGE','SHII_INTRO':'MAP'}
            if k in npc: add('UNLOCK:'+npc[k],x,y,'对话')
            if n=='mel':
                for name in 'MAINTENANCE_EXPERT MORE_SCRAPS SHIELD_DEC FAST_RECOVERY ORB_RECOVERY KINETIC_CONVERSION LOOT_SUPER_SCRAPS QUICK_RECHARGE HEAL_GROUND'.split():
                    add('TRINKET:'+name,x,y,'梅尔商店')
                for i in range(6):add('SHIELD_FRAGMENT:'+str(i),x,y,'梅尔商店')
                for i in range(5):add('TRINKET_SLOT_UPGRADE:'+str(i),x,y,'梅尔商店')
            for actor,key in [('npc_fell','DIALOG:TXT_GA_ROOT_WRONGTURN'),('npc_mindyourstep','DIALOG:TXT_GA_BOU_MINDYOURSTEP'),
                              ('pnj_sudden','DIALOG:TXT_GA_VIN_SUDDEN_PEARL'),('foundations','DIALOG:TXT_LQ_CITY_FOUNDATIONS'),
                              ('cuve_terminal_left','KEY:CRUCIBLE_GLOOMWATER'),('cuve_terminal_right','KEY:CRUCIBLE_CRYSTAL'),
                              ('npc_merchant','TRINKET:DOUBLE_DAMAGES')]:
                if n==actor:add(key,x,y,'商人' if n=='npc_merchant' else '互动')
            if k=='RAD_FIRST_ENCOUNTER': add('TRINKET:ANALYZER',x,y,'对话')
            if n=='capu_final':
                for item in C['datapads']:
                    if item.startswith('CURIO_'):add('DATAPAD:'+item+'_CAPUCINED',x,y,'鉴定·后期位置')
for v,x,y in [('AMYTIS',-531,1897),('HALYN',-3120,449),('LIHO',-3623,1781),('ASMA',-1441,1862),('NODEN',-1441,1546)]:
    add('ITEM_DISCOVERED:VOICE:'+v,x,y,'剧情区域')
cats={'TRINKET':('trinkets','护符'),'SHIELD_FRAGMENT':('shield_fragments','镀层'),'TRINKET_SLOT_UPGRADE':('trinket_slots','扩容'),'ATTACK_POWER':('attack_power','遗产'),'CARCASS':('carcasses','核心'),'DIALOG':('carcassDialog','核心'),'CANDLE':('candles','蜡烛'),'CHEST_KEY':('chest_keys','序列号'),'DATAPAD':('datapads','资料'),'KEY':('keys','钥匙'),'UNLOCK':('unlocks','能力'),'ITEM_DISCOVERED:VOICE':('voices','声'),'CHECKPOINT':('checkpoints','网络点'),'OVERSEER':('overseers','监管者'),'BOSS':('bosses','首领')}
out=[]
for prefix,(section,group) in cats.items():
    for sub in list(C[section]):
        if sub in ['CURIO_TIMETRACKER','CURIO_BOX']:continue
        key=prefix+':'+sub
        label=T.get('ITEM_NAME_'+key,T.get('ITEM_NAME_'+prefix,''))
        cat=group
        if prefix in ('CHECKPOINT','OVERSEER'):label=T.get('CHECKPOINT_NAME:CHECKPOINT:'+sub,'')
        if sub=='CP_ST_security_glide_P1':label='隐区（地基）'
        if sub=='cp_ST_security_spider_P1':label='隐区（步道）'
        if prefix=='BOSS':
            alias=dict(DOOR='HODOOR',TWIN='TWIN_HORNFELL',VINE='VINE_MONSTER',DEVOURER='MOLE',
                       SAW_LONGUE='SAW_LONG',PROJEKT='PROJECT',WASHING_MACHINE='CENTRIFUGY').get(sub,sub)
            label=T[alias+'_HEALTHBAR_TITLE'].split('，')[0]
        if prefix in ('CARCASS','DIALOG'):label='老旧核心'
        if prefix=='ITEM_DISCOVERED:VOICE':label=T['ITEM_NAME_VOICE:'+sub]
        if prefix=='DATAPAD':
            cat={'CURIO':'古董','MEM':'记忆','TXT':'日志','LETTER':'信件','PEARL':'珍珠'}[sub.split('_')[0]]
            label=T.get(sub+'_title',C['datapads'][sub]['name'])
        if sub=='BUNKER_KEY':label='地堡钥匙'
        if sub=='BELL_TOWER_PASS_CITY':label+='·都会'
        if sub=='BELL_TOWER_PASS_GARDEN':label+='·花园'
        if sub.isdigit():label+=' '+str(int(sub)+1).zfill(2)
        if not label:print('MISSING NAME',key)
        out.append((key,cat,label or sub))
        if cat=='古董':out.append((key+'_CAPUCINED','鉴定',label))
rows=[]
for key,cat,label in out:
    x,y,source=points.get(key,(0,0,'清单'))
    loc=locate(x,y) if y else None
    if y and not loc:
        for dx in (-4366.54,4366.54):
            loc=locate(x+dx,y)
            if loc:break
    if not loc and y:
        loc=nearest(x,y)
        if loc:source='附近' if source=='现场' else source+'附近'
    if not loc and key=='ATTACK_POWER:4':
        loc=locate(256.04,290.71)
        source='深渊东侧入口附近'
    if not loc:print('UNMAPPED',key,x,y)
    face,room,flag,(mx,my,mz)=loc or (-1,'',0,(0,0,0))
    rows.append([key,cat,label,source,face,round(mx,3),round(my,3),round(x,2),round(y,2)])
assert len(set(r[0] for r in rows))==len(rows)
Path('catalog.tsv').write_text(''.join('\t'.join(map(str,row))+'\n' for row in rows),'utf8')
print(len(rows),'entries,',sum(1 for r in rows if r[4]>=0),'mapped')
