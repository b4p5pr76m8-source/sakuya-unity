# 第二夜：フリックとスライドを足す案 6 コマ
n2b=open('mknight2b.py').read(); exec(n2b[:n2b.index("f=[]\nf.append")])
exec(n2[n2.index("RB=["):n2.index("KW=680")])
def flick(x,y,deg,now=True): # 矢印つきの印
    c='#FFF8D2' if now else '#FFE9A0'
    a=svg(f'<g transform="translate({x} {y}) rotate({deg})"><circle r="62" fill="#3A1021" fill-opacity=".85"/><path d="M-34 0 H30 M4 -28 L34 0 L4 28" fill="none" stroke="#FFE066" stroke-width="15" stroke-linecap="round" stroke-linejoin="round"/>'+''.join(f'<path d="M{86+i*34} -26 l26 26 l-26 26" fill="none" stroke="#FFE066" stroke-width="12" stroke-linecap="round" stroke-linejoin="round" opacity="{.95-i*.28}"/>' for i in range(3))+'</g>')
    return a+ring(x,y,66,c,8)+ring(x,y,80 if now else 120,'#E9C46A',6,.9)
def slide(d,x0,y0,x1,y1,num=None,done='',n=14): # 太い道。done は通りすぎた分
    s=f'<path d="{d}" fill="none" stroke="#3A1021" stroke-width="84" stroke-linecap="round" opacity=".8"/><path d="{d}" fill="none" stroke="#E9C46A" stroke-width="66" stroke-linecap="round"/><path d="{d}" fill="none" stroke="#5A1B33" stroke-width="52" stroke-linecap="round"/><path d="{d}" fill="none" stroke="#FFE9A0" stroke-width="10" stroke-linecap="round" stroke-dasharray="2 34"/>'
    if done: s+=f'<path d="{done}" fill="none" stroke="#FFE066" stroke-width="50" stroke-linecap="round" opacity=".9"/>'
    s+=f'<circle cx="{x1}" cy="{y1}" r="44" fill="#E9C46A" stroke="#3A1021" stroke-width="6"/><circle cx="{x1}" cy="{y1}" r="22" fill="#3A1021"/>'
    return svg(s)
f=[]
f.append(('1　フリック','矢印の印は、拍に合わせて矢印の方へはじく。皿がテーブルへ飛んでいく',
  room()+fairy(1690,True,'walk-1')+food(1500,400,150,0)+flick(1500,400,160)+food(420,330,150,2)+flick(420,330,25,False)+tip(1500,400)+H(80,'#E9C46A','normal',8,5200,0)))
d='M420 620 C560 330 760 330 900 520 S 1240 740 1480 400'; dn='M420 620 C520 412 651 353 765 403'
f.append(('2　スライド','印を押したら、動く皿を追いかけて、道の終わりまで指でなぞる',
  room()+slide(d,420,620,1480,400,done=dn)+food(765,403,180,3,0,HALO)+tip(765,403)+H(85,'#E9C46A','normal',14,8800,0)))
w='M330 330 Q470 190 610 330 T890 330 T1170 330 T1450 330'; wd='M330 330 Q470 190 610 330 T890 330'
f.append(('3　美鈴の塔は、長いスライド','走る美鈴と一緒に波をなぞる。波に合わせて塔が揺れ、外れると傾く',
  room()+carry(820,740,600,5,60)+slide(w,0,0,1450,330,done=wd)+ring(890,330,52,'#FFF8D2',10)+im('card/finger-tap.png',935,440,300)+H(85,'#E9C46A','normal',18,11800,2)))
f.append(('4　最後は上へフリック','波の終わりではじくと、塔が宙へ。その瞬間に咲夜が時を止めて配膳する',
  room()+carry(1180,740,600,0,0)+ftower(1280,610,5,140,40,.62)+flick(1570,420,-90)+tip(1570,420)+out(250,420,72,'ひゃああっ！')+H(90,'#E9C46A','normal',19,12400,4)))
KX,KY,KW=960,620,760; kp=lambda u,v:(KX+(u-512)*KW/1024,KY+(v-512)*KW/1024)
foot,hat,fist=kp(786,352),kp(505,110),kp(256,230)
def stacks(a,b,c,w=116): return ''.join(ftower(p[0],p[1]-w*.17,n,w,0,.29,s) for p,n,s in ((foot,a,0),(hat,b,1),(fist,c,2)))
kung=room('sit',True)+dark+aura+pic(M+'pose-kungfu.png',KX,KY,KW)
c1='M300 800 C180 520 260 300 560 260'; c2='M1640 300 C1800 560 1700 840 1380 880'
f.append(('5　拳法は、大きなスライドの連続','技の形をなぞる。道の上の料理が次々に足、頭、こぶしへ積み上がる',
  kung+stacks(3,2,2)+slide(c2,0,0,1380,880)+slide(c1,0,0,560,260,done='M300 800 C240 660 230 535 272 440')+''.join(food(x,y,140,i) for i,(x,y) in enumerate([(1640,300),(1738,520),(1650,760),(400,305)]))+tip(272,440)+H(75,'#E9C46A','happy',24,27000,0)))
f.append(('6　とどめのフリック','最後の一拍ではじくと、決めポーズ。外しても美鈴が必ず決める',
  kung+stacks(6,5,5,100)+flick(1640,560,-45)+tip(1640,560)+out(150,700,96,'フィナーレ')+out(260,830,84,'＋3200')+H(95,'#E9C46A','happy',28,31400,0)))
tail=base[base.index("body=CSS"):].replace("stop-small.html","night2c.html"); exec(tail)
