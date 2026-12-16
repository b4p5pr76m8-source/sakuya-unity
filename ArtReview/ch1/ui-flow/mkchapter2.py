# 第一章「1 キャラに 1 つの操作」9 コマ
n2c=open('mknight2c.py').read(); exec(n2c[:n2c.index("f=[]\nf.append")])
C='../chars/'; PR='../props/'
def ch(p,x,y,w,flip=False,st=''): return pic(C+p+'.png',x,y,w,('transform:scaleX(-1);' if flip else '')+st)
def mk(x,y,now=True,c='#FFF8D2'): return f'<div style="position:absolute;left:{x-62}px;top:{y-62}px;width:124px;height:124px;border-radius:50%;background:#3A1021BB"></div>'+ring(x,y,66,c,8)+ring(x,y,82 if now else 130,'#E9C46A',6,.9)
def txt(x,y,t,s=60,c='#FFF1CF'): return f'<div style="position:absolute;left:{x-60}px;top:{y-60}px;width:120px;text-align:center;font-size:{s}px;line-height:120px;color:{c}">{t}</div>'
def hand(x,y): return im('card/finger-tap.png',x+30,y+110,300)
f=[]
f.append(('第二夜　美鈴「スライド」','走る美鈴と一緒に、揺れる道を指でなぞって塔を支える',
  room()+carry(820,740,600,5,60)+slide(w:='M330 330 Q470 190 610 330 T890 330 T1170 330 T1450 330',0,0,1450,330,done='M330 330 Q470 190 610 330 T890 330')+ring(890,330,52,'#FFF8D2',10)+hand(890,330)+H(85,'#E9C46A','normal',18,11800,2)))
f.append(('第二夜　大妖精「同時押し」','重たい大皿の両端を、2 本の指で一緒に支える',
  room()+svg('<path d="M560 420 H1360" stroke="#FFE066" stroke-width="14" stroke-dasharray="6 26" stroke-linecap="round"/>')+pic(PR+'plate.png',960,420,560,'transform:rotate(17deg);')+food(850,385,190,0,17)+food(1070,385,190,3,17)+ch('daiyousei/pose-fly-worry',330,640,430)+mk(560,420)+mk(1360,420)+hand(560,420)+hand(1360,420)+H(85,'#E9C46A','normal',12,9600,0)))
f.append(('第三夜　霊夢「フリック」','飛んでくるお札を、拍に合わせて矢印の方へはじき返す',
  room()+ch('reimu/pose-throw-ofuda',380,700,560)+pic(PR+'ofuda.png',880,330,150,'transform:rotate(-20deg);')+pic(PR+'ofuda.png',1330,300,150,'transform:rotate(15deg);')+pic(PR+'ofuda.png',1620,620,150,'transform:rotate(30deg);')+flick(880,330,-90)+flick(1330,300,-45,False)+flick(1620,620,0,False)+hand(880,330)+H(80,'#E9C46A','pout',20,13400,3)))
fly='M1840 250 C1560 230 1420 520 1130 470 S 620 250 330 380'
f.append(('第三夜　魔理沙「動く印」','ほうきで横切る魔理沙を目で追い、決めの輪に重なった瞬間に叩く',
  room()+svg(f'<path d="{fly}" fill="none" stroke="#3A1021" stroke-width="20" stroke-linecap="round" opacity=".55"/><path d="{fly}" fill="none" stroke="#FFE066" stroke-width="10" stroke-dasharray="2 30" stroke-linecap="round"/>')+ch('marisa/pose-broom-escape',1500,400,300,True,'opacity:.25;')+ch('marisa/pose-broom-escape',1270,450,400,True,'opacity:.45;')+mk(760,360)+ch('marisa/pose-broom-escape',980,400,520,True)+txt(760,360,'◎',64,'#FFE066')+hand(760,360)+out(330,480,64,'待てー！')+H(70,'#E9C46A','pout',26,15800,4)))
night='<div style="position:absolute;inset:0;background:radial-gradient(circle at 1200px 400px,#1A0716EE 0,#1A0716EE 26%,#1A071600 44%)"></div>'
f.append(('第三夜　ルーミア「暗闇」','輪が闇に隠れる。数えた拍を信じて、見えないまま叩く',
  room()+mk(560,360)+night+ring(1200,400,66,'#FFF8D2',8,.35)+ring(1200,400,120,'#FFF8D2',5,.12)+txt(1200,400,'？',70,'#FFF1CF88')+ch('rumia/pose-darkness',1560,620,480)+hand(1200,400)+H(80,'#E9C46A','normal',31,17600,1)))
def note(x,y,on): return f'<div style="position:absolute;left:{x-44}px;top:{y-44}px;width:88px;height:88px;border-radius:50%;box-sizing:border-box;border:8px solid #E9C46A;background:{"#FFE066" if on else "#3A1021"}"></div>'
f.append(('第四夜　パチュリーと小悪魔「まねっこ」','お手本のリズムが本で光る。同じ間で叩いて返す',
  room()+ch('patchouli/pose-cast',330,640,500)+ch('koakuma/pose-hug-books',1600,660,480)+out(470,245,56,'お手本')+''.join(note(x,275,True) for x in (800,920,1160))+out(470,425,56,'まねして')+note(800,455,True)+note(920,455,False)+ring(920,455,64,'#FFF8D2',7)+note(1160,455,False)+im('card/finger-tap.png',1010,545,260)+H(85,'#E9C46A','normal',38,19900,2)))
empty=room().replace(im('chars/remilia/pose-sit.png',960,665,560),'')
spear=svg('<defs><linearGradient id="g"><stop offset="0" stop-color="#FF2E4D" stop-opacity="0"/><stop offset="1" stop-color="#FF2E4D"/></linearGradient></defs><path d="M760 470 H1500" stroke="url(#g)" stroke-width="60" stroke-linecap="round"/><path d="M860 470 H1500" stroke="#FFD0D6" stroke-width="18" stroke-linecap="round"/><path d="M1470 400 L1660 470 L1470 540 L1520 470Z" fill="#FF2E4D" stroke="#FFF1CF" stroke-width="8"/>')
gauge=svg(f'<circle cx="1180" cy="720" r="100" fill="none" stroke="#3A1021" stroke-width="26"/><path d="M1180 620 A100 100 0 1 1 1085 690" fill="none" stroke="#FF5A5F" stroke-width="22" stroke-linecap="round"/>')
f.append(('第四夜　レミリア「ためて離す」','押して力をため、決めの拍で指を離すと槍が飛ぶ',
  empty+ch('remilia/pose-stand-command',560,640,620,True)+spear+gauge+mk(1180,720)+hand(1180,720)+out(1390,670,76,'離して！')+H(90,'#E9C46A','happy',44,24200,5)))
def big(x0,x1,y): # 真ん中へ寄せる太い矢印
    d=1 if x1>x0 else -1; p=f'M{x0} {y} H{x1-d*26}'; h=f'M{x1-d*62} {y-48} L{x1} {y} L{x1-d*62} {y+48}'
    return svg(''.join(f'<path d="{q}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>' for c,w in (('#3A1021',40),('#FF5A5F',22)) for q in (p,h)))
crack=svg('<circle cx="960" cy="440" r="150" fill="#FF2E4D" opacity=".28"/>'+''.join(f'<path d="M{960+165*math.cos(t)} {440+165*math.sin(t)} L{960+(215+20*(i%2))*math.cos(t)} {440+(215+20*(i%2))*math.sin(t)}" stroke="#FFE066" stroke-width="13" stroke-linecap="round"/>' for i,t in enumerate([(k+.5)*math.pi/8 for k in range(16)]) if abs(math.sin(t))>.45))
f.append(('エクストラ　フラン「握りつぶす」','左右の印を親指で押さえ、拍に合わせて真ん中へ寄せると、ドカン！',
  room()+''.join(ch('flandre/pose-giggle',x,690,400,fl,'opacity:.4;') for x,fl in ((250,False),(1670,True)))+crack+pic(PR+'plate-stack-8.png',960,440,250)+big(590,760,440)+big(1330,1160,440)+mk(500,440)+mk(1420,440)+hand(500,440)+hand(1420,440)+ch('flandre/pose-swing',960,850,440)+H(75,'#E9C46A','normal',52,28800,3)))
cast=[('rumia/pose-float-spread',250,360,330,0),('cirno/pose-fly-proud',530,300,320,0),('daiyousei/pose-fly-bow',735,320,300,0),('patchouli/pose-float-read',1190,320,320,1),('koakuma/pose-chase',1400,310,320,1),('marisa/pose-grin',1680,350,370,1),
 ('reimu/pose-barge-in',300,720,430,0),('meiling/pose-carry',560,800,470,0),('sakuya/pose-serve',1370,790,460,1),('fairy/pose-walk-1',1640,810,360,1)]
f.append(('エクストラの最後　全員集合','全員が順に出てきて、覚えた操作をひと通りつなぐ',
  room('sit-yummy')+'<div style="position:absolute;inset:0;background:radial-gradient(circle at 960px 480px,#FFE9A055,#1B0C1388 75%)"></div>'+''.join(ch(p,x,y,s,bool(fl)) for p,x,y,s,fl in cast)+ch('flandre/pose-hang',960,370,400)+H(95,'#E9C46A','happy',96,52400,6)))
tail=base[base.index("body=CSS"):].replace("stop-small.html","chapter2.html").replace("height:1300px","height:1930px"); exec(tail)
