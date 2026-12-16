# 第二夜（美鈴）の場面 6 コマ。mkstop*.py の部品を使い回す。_meiling-*-temp.png は仮の絵
import math
big=open('mkstop-big.py').read(); exec(big[:big.index("\nf=[]")])
M='../chars/meiling/'
def pic(p,x,y,w,st=''): return f'<img src="{p}" style="position:absolute;left:{x-w/2:.0f}px;top:{y-w/2:.0f}px;width:{w}px;{st}">'
def pl(x,y,w,r=0): # 金の縁の皿を横から
    h=w*.3; return f'<g transform="translate({x:.1f} {y:.1f}) rotate({r:.1f})"><path d="M{-w/2} 0 Q{-w*.36} {h*.95} 0 {h*.95} Q{w*.36} {h*.95} {w/2} 0Z" fill="#DCD3E2" stroke="#3A1021" stroke-width="5"/><ellipse rx="{w/2}" ry="{h*.5}" fill="#F0C24B" stroke="#3A1021" stroke-width="5"/><ellipse rx="{w*.42}" ry="{h*.36}" fill="#F4EEF6"/></g>'
def tower(x,y,n,w,lean=0,gap=.21,wob=0): # (x,y) が一番下
    s=''
    for i in range(n): s+=pl(x+lean*i+wob*math.sin(i*1.1),y-i*w*gap,w,lean*.9)
    return svg(s)
def wobble(x,y,w,extra,lean=5,flip=False): # ふらつく美鈴。持っている塔の上に足す
    k=w/600; t=tower(x+(442+4-300)*k,y+(192-300-2)*k,extra,104*k,lean,.24,3) if extra else ''
    g=t+pic(M+'pose-wobble.png',x,y,w); return f'<div style="position:absolute;inset:0;transform-origin:{x}px 0;{"transform:scaleX(-1)" if flip else ""}">{g}</div>'
def mark(x,y,n,state): # 1〜4 の印。done=叩き終わり now=今 next=これから
    c={'done':'#E9C46A','now':'#FFF8D2','next':'#FFE9A0'}[state]; o={'done':.55,'now':1,'next':.75}[state]
    bg='#E9C46A' if state=='done' else '#3A1021CC'; tc='#4A1424' if state=='done' else '#FFF1CF'
    s=f'<div style="position:absolute;left:{x-58}px;top:{y-58}px;width:116px;height:116px;border-radius:50%;border:8px solid {c};background:{bg};opacity:{o};color:{tc};font-size:62px;line-height:100px;text-align:center">{"✓" if state=="done" else n}</div>'
    return s+(ring(x,y,112 if state=='next' else 74,c,6,.6) if state!='done' else '')
def arrow(d,o=.75): return svg(f'<path d="{d}" fill="none" stroke="#FFE9A0" stroke-width="8" stroke-dasharray="4 24" stroke-linecap="round" opacity="{o}"/>')
def sweat(x,y,t,s=74): return out(x,y,s,t)
def bubble(x,y,w,t): return f'<div style="position:absolute;left:{x}px;top:{y}px;width:{w}px;height:92px;background:#FFF1CF;border:5px solid #E9C46A;color:#4A1424;font-size:46px;line-height:80px;text-align:center">{t}</div>'
PX=[480,800,1120,1440]; PY=430
f=[]
f.append(('1　皿の塔を叩いて立て直す','美鈴が端から端へ走る。ぐらっとしたら叩く。2拍に1回、全部で4回',
  room()+arrow('M150 985 H1800')+wobble(1000,705,600,0)+mark(400,400,1,'done')+mark(700,330,2,'done')+mark(1150,300,3,'now')+mark(1500,400,4,'next')+finger(1150,300)+sweat(560,560,'おっとっと！',62)+H(80,'#E9C46A','normal',8,5200,2)))
f.append(('2　来るたびに塔が高くなる','5枚 → 8枚 → 12枚。同じネタがどんどん大げさになる',
  room()+wobble(1010,760,560,11,7)+sweat(330,470,'わわわっ！',72)+arrow('M150 1005 H1800')+mark(520,330,1,'done')+mark(1440,420,2,'now')+mark(1700,560,3,'next')+H(85,'#E9C46A','normal',14,11800,4)))
f.append(('3　うまくいくと','咲夜が時を止めて全部持っていく。美鈴の手は空っぽ',
  room('sit-yummy')+pic('_meiling-stand-temp.png',1480,0,1,'display:none')+'<img src="_meiling-stand-temp.png" style="position:absolute;left:1260px;top:420px;width:400px">'+bubble(1330,310,250,'あれ？')+tower(705,745,12,120,0,.2)+im('chars/sakuya/pose-serve.png',500,600,500)+''.join(ring(705,y,r,'#FFE9A0',5,.5) for y,r in ((640,190),(640,220)))+H(90,'#E9C46A','happy',15,12400,5)))
shard=lambda x,y,w,r=0: im('props/plate-broken.png',x,y,w,f'transform:rotate({r}deg);')
f.append(('4　2回外すと','塔が崩れて、美鈴は皿の下敷き。1回のミスなら立て直せる',
  room()+pic('../punish/meiling.png',1330,690,640)+shard(820,930,190)+shard(1720,950,170,40)+shard(560,960,150,-20)+sweat(330,560,'ガッシャーン！',76)+H(55,'#E9C46A','pout',0,12400,0)))
Z=[(250,420),(420,250),(600,430),(370,600),(760,250),(1230,230),(1400,420),(1560,240),(1700,430),(1500,610),(1180,400),(720,470)]
def plates(ids,st=''): return ''.join(im('props/plate.png',*Z[i],170,f'transform:rotate({i*47%70-35}deg);'+st) for i in ids)
f.append(('5　最後の塔で「今だ！」','つまずいて、皿が全部宙へ。叩くと美鈴の目が変わる',
  room()+pic(M+'pose-trip.png',560,740,560)+plates(range(1,12))+hudnow(70,'#E9C46A','pout',18,24600,6,True)+trail+watch(6,True,960,375,1.9,False)+out(785,850,130,'今だ！')))
RB=['#FF5A5F','#FF9F43','#FFE066','#5BE37D','#4FC3F7','#7C83FF','#D77BFF']
dark='<div style="position:absolute;inset:0;background:#12061ACC"></div>'
ry=lambda i,r0,r1,w,o: f'<path d="M{960+r0*math.cos(i)} {560+r0*math.sin(i)} L{960+r1*math.cos(i-w)} {560+r1*math.sin(i-w)} L{960+r1*math.cos(i+w)} {560+r1*math.sin(i+w)}Z" fill="{RB[int(round(i/(2*math.pi)*28))%7]}" opacity="{o}"/>'
aura=svg(''.join(ry(i*2*math.pi/28,120,1300,.07,.42) for i in range(28)))+'<div style="position:absolute;inset:0;background:radial-gradient(circle at 960px 560px,#FFF8D2CC,#FFF8D233 26%,#FFF8D200 48%)"></div>'
arcs=svg(''.join(f'<path d="M{250-i*0} {960-i*20} Q{960} {90-i*26} {1690} {960-i*20}" fill="none" stroke="{c}" stroke-width="20" opacity=".0"/>' for i,c in enumerate(RB)))
KW=680; KX,KY=600,335; kp=lambda u,v:(KX+KW*u,KY+KW*1.0475*v)
fx,fy=kp(.945,.135); hx,hy=kp(.455,.005); ex,ey=kp(.27,.375)
kick=f'<img src="_meiling-kick-temp.png" style="position:absolute;left:{KX}px;top:{KY}px;width:{KW}px">'
f.append(('6　虹色の気で、全部受け止める','叩くたびに足、頭、拳で受けて塔にする。最後は片足立ちで決めポーズ',
  room('sit',True)+dark+aura+tower(hx,hy-14,4,120,0,.21)+tower(fx-6,fy-12,7,120,0,.21)+kick+tower(ex-8,ey-4,3,104,0,.21)+im('props/plate.png',420,330,160,'transform:rotate(-25deg);'+HALO)+finger(420,330)+out(1090,800,104,'＋12枚')+H(75,'#E9C46A','happy',18,27000,0)))
tail=base[base.index("body=CSS"):].replace("stop-small.html","night2.html"); exec(tail)
