# 第二夜の作り直し案 6 コマ（塔は指を振って支える、料理を運ぶ、拳法はなぞって集める）
n2=open("mknight2.py").read(); exec(n2[:n2.index("PX=[480")])
FD=['food-steak','food-soup','food-salad','food-pudding']
def food(x,y,w,i,r=0,st=''): return im(f'props/{FD[i%4]}.png',x,y,w,f'transform:rotate({r}deg);{st}')
def ftower(x,y,n,w,lean=0,gap=.3,s0=0): # 料理の塔。(x,y) が一番下の皿
    s=''
    for i in range(n):
        p=i/max(1,n-1); s+=food(x+lean*p*p,y-i*w*gap,w,i+s0,17+lean*p*.12)
    return s
def carry(x,y,w,n,lean,flip=False,fw=150,gap=.3):
    k=w/1024; t=ftower(x+(660-512)*k,y+(645-512)*k-fw*.16,n,fw,lean,gap)
    g=pic(M+'pose-carry.png',x,y,w)+t
    return f'<div style="position:absolute;inset:0;transform-origin:{x}px 0;{"transform:scaleX(-1)" if flip else ""}">{g}</div>'
def swipe(x0,x1,y): # 指を横に振る矢印
    d=1 if x1>x0 else -1
    a=f'M{x0} {y} Q{(x0+x1)/2} {y-46} {x1-d*34} {y-8}'; h=f'M{x1-d*70} {y-62} L{x1} {y} L{x1-d*66} {y+44}'
    return svg(''.join(f'<path d="{q}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>' for c,w in (('#3A1021',42),('#FFE066',24)) for q in (a,h)))
def tip(x,y): return ring(x,y,46,'#FFF8D2',8)+im('card/finger-tap.png',x+30,y+110,300) # 指先
f=[]
f.append(('1　指を置いて、塔を支える','塔が右へ傾いたら、拍に合わせて指を左へ振る。場所はどこでもいい',
  room()+carry(820,700,640,5,130)+out(330,300,66,'おっとっと！')+swipe(1700,1400,690)+tip(1340,690)+H(80,'#E9C46A','normal',8,5200,2)))
f.append(('2　今度は反対','左へ傾いたら、右へ振る。5枚 → 8枚 → 12枚と、塔はどんどん高くなる',
  room()+carry(1080,700,640,8,170,True,150,.27)+out(1370,330,72,'わわわっ！')+swipe(200,500,690)+tip(560,690)+H(85,'#E9C46A','normal',14,11800,4)))
TB=[(600,772,0),(700,740,1),(800,772,2),(690,820,3),(890,815,0),(1030,815,1),(1120,772,2),(1220,740,3),(1320,772,0),(1230,820,1),(570,835,2),(1345,835,3)]
f.append(('3　咲夜が時を止めて配膳','塔は消えて、料理がテーブルにずらり。美鈴の手だけ空っぽ',
  room('sit-yummy')+''.join(food(x,y,140,i) for x,y,i in TB)+im('chars/sakuya/pose-serve.png',400,620,500)+pic(M+'pose-empty.png',1600,700,600)+bubble(1480,290,250,'あれ？')+H(90,'#E9C46A','happy',15,12400,5)))
sp=lambda n,x,y,w,r=0: im(f'props/spill-{n}.png',x,y,w,f'transform:rotate({r}deg);')
f.append(('4　2回外すと','料理は床へ、美鈴は皿の下敷き。1回のミスなら立て直せる',
  room()+pic('../punish/meiling.png',1330,690,640)+sp('steak',560,950,230)+sp('soup',860,980,230)+sp('salad',1730,960,230)+sp('pudding',330,930,200)+out(270,480,76,'ガッシャーン！')+H(55,'#E9C46A','pout',0,12400,0)))
exec(n2[n2.index("RB=["):n2.index("KW=680")])
KX,KY,KW=960,600,800; kp=lambda u,v:(KX+(u-512)*KW/1024,KY+(v-512)*KW/1024)
foot,hat,fist=kp(786,352),kp(505,110),kp(256,230)
def stacks(a,b,c,w=120): return ''.join(ftower(p[0],p[1]-w*.17,n,w,0,.29,s) for p,n,s in ((foot,a,0),(hat,b,1),(fist,c,2)))
path='M170 800 C260 560 330 420 470 400 S 560 250 640 230'
AIR=[(250,640),(400,420),(570,330)]; REST=[(1420,250),(1650,400),(1420,560),(1730,640),(1500,800),(330,230),(170,400)]
trail2=svg(f'<path d="{path}" fill="none" stroke="#FFE066" stroke-width="40" stroke-linecap="round" opacity=".45"/><path d="{path}" fill="none" stroke="#FFF8D2" stroke-width="16" stroke-linecap="round"/>')
f.append(('5　最後は、なぞって集める','宙に舞った16枚を指でなぞると、足、頭、こぶしへ飛んで積み上がる',
  room('sit',True)+dark+aura+pic(M+'pose-kungfu.png',KX,KY,KW)+stacks(3,2,1)+''.join(food(x,y,160,i) for i,(x,y) in enumerate(REST))+trail2+''.join(food(x,y,170,i+1,0,HALO) for i,(x,y) in enumerate(AIR))+tip(170,810)+H(75,'#E9C46A','happy',18,27000,0)))
f.append(('6　片足立ちで決め','残りは美鈴が自分で受け止めて、必ずそろう。このあとお辞儀へ',
  room('sit',True)+dark+aura+pic(M+'pose-kungfu.png',KX,KY+60,KW)+''.join(ftower(p[0],p[1]+60-104*.17,n,104,0,.25,s) for p,n,s in ((foot,6,0),(hat,5,1),(fist,5,2)))+out(1240,690,104,'フィナーレ')+out(1340,830,84,'＋3200')+H(95,'#E9C46A','happy',18,31400,0)))
tail=base[base.index("body=CSS"):].replace("stop-small.html","night2b.html"); exec(tail)
