# 第二夜の最後：拳法の連続スライド 6 コマ
n2c=open('mknight2c.py').read(); exec(n2c[:n2c.index("f=[]\nf.append")])
import re
def bez(p,t): # 3 次ベジェ
    q=1-t; return tuple(q**3*p[0][i]+3*q*q*t*p[1][i]+3*q*t*t*p[2][i]+t**3*p[3][i] for i in (0,1))
def poly(fn,a,b,n=60): return 'M'+' L'.join(f'{x:.0f} {y:.0f}' for x,y in (fn(a+(b-a)*i/n) for i in range(n+1)))
def target(x,y): return svg(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="76" fill="#FFE066" opacity=".35"/><circle cx="{x:.0f}" cy="{y:.0f}" r="60" fill="#3A1021"/><circle cx="{x:.0f}" cy="{y:.0f}" r="50" fill="none" stroke="#FFF8D2" stroke-width="13"/><circle cx="{x:.0f}" cy="{y:.0f}" r="36" fill="#FFE066"/>')
def waza(fn,t,k0): # 道、通りすぎた分、残りの料理、光る輪、指
    x0,y0=fn(0); x1,y1=fn(1); x,y=fn(t)
    g=slide(poly(fn,0,1),0,0,x1,y1,done=poly(fn,0,t))
    g+=''.join(food(*fn(u),140,k0+i) for i,u in enumerate((.2,.45,.7,.95)) if u>t+.04)
    return g+target(x,y)+hand(x,y)
def hand(x,y): return im('card/finger-tap.png',x+30,y+110,300)
def zig(t):
    P=[(540,300),(240,430),(540,590),(240,740)]; s=min(2,int(t*3)); u=t*3-s
    return tuple(P[s][i]+(P[s+1][i]-P[s][i])*u for i in (0,1))
def circ(t): a=math.pi/2+2*math.pi*t; return (960+350*math.cos(a),600+330*math.sin(a))
L=lambda t: bez([(330,880),(120,640),(220,330),(560,290)],t)
Rr=lambda t: bez([(1370,290),(1800,330),(1820,760),(1400,880)],t)
def mei(flip,a,b,c,dy=0,w=760): # 足・頭・こぶしに a,b,c 枚
    X,Y=960,610+dy; k=w/1024; s=-1 if flip else 1
    P=[(X+s*(u-512)*k,Y+(v-512)*k) for u,v in ((786,352),(505,110),(256,230))]
    return pic(M+'pose-kungfu.png',X,Y,w,'transform:scaleX(-1);' if flip else '')+''.join(ftower(p[0],p[1]-104*.17,n,104,0,.25,i) for i,(p,n) in enumerate(zip(P,(a,b,c))))
bg=room('sit',True)+dark+aura
f=[]
Z2=[(170,560),(250,400),(420,250),(600,430),(330,680),(760,250),(1180,400),(1230,230),(1400,420),(1560,240),(1700,430),(1500,610),(1750,600),(1330,620),(1580,790),(160,760)]
f.append(('つまずいて、料理が宙へ','「今だ！」のひと叩きで、美鈴の目が変わる',
  room()+''.join(food(x,y,150,i) for i,(x,y) in enumerate(Z2))+pic(M+'pose-trip.png',620,760,540)+out(800,840,130,'今だ！')+H(85,'#E9C46A','pout',18,24600,6)))
f.append(('一の技　蹴り上げ','左手で、下から上へ。道の料理が足と頭とこぶしへ飛ぶ',
  bg+mei(False,1,1,0)+waza(L,.5,0)+H(85,'#E9C46A','happy',18,25200,0)))
f.append(('二の技　回し蹴り','今度は右手。上から大きく回す。美鈴も反対を向く',
  bg+mei(True,2,2,2)+waza(Rr,.55,2)+H(85,'#E9C46A','happy',18,25800,0)))
f.append(('三の技　三段突き','左手で、左、右、左とすばやく折り返す',
  bg+mei(False,4,3,3)+waza(zig,.5,1)+H(85,'#E9C46A','happy',18,26400,0)))
f.append(('奥義　気の円','最後は美鈴のまわりをぐるっと一周。虹の光が追いかける',
  bg+mei(False,5,4,4)+svg(''.join(f'<path d="{poly(lambda t,r=r:(960+(350+r)*math.cos(math.pi/2+2*math.pi*t),600+(330+r)*math.sin(math.pi/2+2*math.pi*t)),0,.62)}" fill="none" stroke="{c}" stroke-width="12" opacity=".75"/>' for r,c in zip((54,66,78,90,102),RB[::1])))+waza(circ,.62,3)+H(85,'#E9C46A','happy',18,27000,0)))
f.append(('片足立ちで決め','16枚が三つの塔に。このあと咲夜が配膳して、二人でお辞儀',
  bg+mei(False,6,5,5,40)+out(1230,700,104,'フィナーレ')+out(1340,840,84,'＋3200')+H(100,'#E9C46A','happy',18,30200,0)))
tail=base[base.index("body=CSS"):].replace("stop-small.html","kungfu.html"); exec(tail)
