# サビの大きい時止め（ナイフで皿を弾いて食卓を完成させる）の流れ。mkstop.py の部品を使い回す
import math
base=open('mkstop.py').read(); exec(base[:base.index("f=[]")]); exec(base[base.index("trail="):base.index("f.append(('2")])
F=['salad','soup','steak','pudding']
Q=[(250,400),(430,270),(610,400),(330,570),(700,240),(540,600),(1220,240),(1310,420),(1490,270),(1670,400),(1390,600),(1590,580)]
D=[(580,772),(590,838),(735,838),(680,772),(780,772),(885,842),(1035,842),(1140,772),(1185,838),(1340,772),(1240,772),(1330,838)]
HAND=(1120,520)
def food(i,x,y,w,st=''): return im(f'props/food-{F[i%4]}.png',x,y,w,st)
def air(ids,st=''): return ''.join(food(i,*Q[i],160,st) for i in ids)
def ang(i):
    x,y=Q[i]; return math.degrees(math.atan2(y-460,x-960))
def knife(i,back=62,w=150,st=''):
    a=ang(i); r=math.radians(a); x,y=Q[i]
    return im('props/knife-fly.png',x-back*math.cos(r),y-back*math.sin(r),w,f'transform:rotate({a:.0f}deg);{st}')
def svg(s): return f'<svg style="position:absolute;left:0;top:0" width="1920" height="1080" viewBox="0 0 1920 1080">{s}</svg>'
def path(i): # 皿が飛んでいく先への弧
    (x,y),(a,b)=Q[i],D[i]; return f'M{x} {y} Q{(x+a)/2} {min(y,b)-60} {a} {b-20}'
def guide(ids): return svg(''.join(f'<path d="{path(i)}" fill="none" stroke="#FFE9A0" stroke-width="5" stroke-dasharray="4 18" stroke-linecap="round" opacity=".8"/>' for i in ids))
def hit(ids): return guide(ids)+''.join(food(i,*Q[i],160,HALO) for i in ids)+''.join(knife(i) for i in ids)
crowd=fairy(190,False)+fairy(400,False,'fall',850,320)+fairy(1730,True)+fairy(1520,True,'fall',850,320)
ALL=range(12)
def throw(flip=False): return im('chars/sakuya/pose-throw.png',960,520,470,'transform:scaleX(-1);' if flip else '')
def speed(i): # 今まさに飛んでいる 1 本
    a=ang(i); r=math.radians(a); x,y=Q[i]; return svg(f'<line x1="{960+150*math.cos(r)}" y1="{460+150*math.sin(r)}" x2="{x-110*math.cos(r)}" y2="{y-110*math.sin(r)}" stroke="#F4FAFF" stroke-width="9" stroke-linecap="round" opacity=".75"/>')
f=[]
f.append(('1　サビの直前','部屋中の皿 12 枚が一斉に舞い上がる大惨事。「今だ！」で叩く',
  room()+crowd+air(ALL)+hudnow(55,'#E9C46A','pout',12,9600,6,True)+trail+watch(6,True,960,375,1.9,False)+out(785,850,130,'今だ！')))
band=f'<div style="position:absolute;left:0;top:180px;width:1920px;height:720px"><img src="{A}cutin/sakuya-cutin-band.png" style="position:absolute;width:1920px;height:720px"><img src="{A}cutin/sakuya-cutin.png" style="position:absolute;width:1920px;height:720px"></div>'
f.append(('2　「時よ止まれ」','音が消えて、咲夜のカットイン。ここは小さい時止めにはない',
  frozen(room('sit',True)+crowd+air(ALL))+band+out(170,488,104,'時よ止まれ')+H(55,'#E9C46A','pout',12,9600,0)))
f.append(('3　叩くとナイフ','叩いた所に近い皿へナイフが飛ぶ。当たった皿は色が戻って光る',
  frozen(room('sit',True)+crowd+air(i for i in ALL if i not in (0,6,9)))+dust+hit((0,6))+speed(9)+food(9,*Q[9],160,HALO)+knife(9,100)+throw()+finger(*Q[9])+H(55,'#E9C46A','pout',12,10050,0)))
f.append(('4　どんどん叩く','点線の先が行き先。叩かない分は自動で投げる',
  frozen(room('sit',True)+crowd+air((3,11)))+dust+hit([i for i in ALL if i not in (3,11)])+throw(True)+finger(*Q[5])+H(55,'#E9C46A','pout',12,11100,0)))
def streak(i,k): # 動き出し：弧の途中
    (x,y),(a,b)=Q[i],D[i]; cx,cy=(x+a)/2,min(y,b)-60; p=lambda t:((1-t)**2*x+2*t*(1-t)*cx+t*t*a,(1-t)**2*y+2*t*(1-t)*cy+t*t*(b-20))
    X,Y=p(k); return svg(f'<path d="{path(i)}" fill="none" stroke="#FFE9A0" stroke-width="16" stroke-linecap="round" opacity=".55"/><path d="{path(i)}" fill="none" stroke="#fff" stroke-width="5" opacity=".9"/>')+food(i,X,Y,150,HALO)
away=''.join(knife(i,-150,150) for i in (0,1,4,6,8,9))
f.append(('5　時が動き出す','全部の皿が一斉にテーブルへ飛び、ナイフは外へ抜けていく',
  room()+fairy(190,False)+fairy(1730,True)+''.join(streak(i,.5+.035*(i%5)) for i in ALL)+away+'<div style="position:absolute;inset:0;background:radial-gradient(circle at 960px 700px,#FFF8D2AA,#FFF8D222 45%,#FFF8D200 70%)"></div>'+throw()+H(55,'#E9C46A','normal',12,11400,0)))
f.append(('6　豪華な食卓','12 枚がずらっと並んで晩餐会が完成。ごきげんも大きく戻る',
  room('sit-yummy')+fairy(190,False,'walk-1')+fairy(1730,True,'walk-1')+''.join(food(i,*D[i],125 if D[i][1]<800 else 145) for i in sorted(ALL,key=lambda i:D[i][1]))+im('chars/sakuya/pose-serve.png',420,600,470)+''.join(ring(x,y-5,68,'#FFE9A0',4,.45) for x,y in D)+H(85,'#E9C46A','happy',12,11400,0)+'<div style="position:absolute;left:440px;top:52px;font-size:44px;line-height:1;color:#E9C46A">＋30</div>'))
tail=base[base.index("body=CSS"):].replace("stop-small.html","stop-big.html"); exec(tail)
