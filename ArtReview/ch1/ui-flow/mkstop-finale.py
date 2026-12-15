# 最後の見せ場（金色の時止め）とお辞儀の締め。mkstop-big.py の部品を使い回す
big=open('mkstop-big.py').read(); exec(big[:big.index("\nf=[]")])
exec(big[big.index("band=f'"):big.index("f.append(('2")]); exec(big[big.index("def streak"):big.index("f.append(('5")])
import random
rnd=random.Random(7)
GTINT='<div style="position:absolute;inset:0;background:#F08A1C;mix-blend-mode:color;opacity:.8"></div><div style="position:absolute;inset:0;background:radial-gradient(circle at 960px 420px,#FFD98066,#FFB84022 55%,#7A430000 90%)"></div>'
def gold(inner): return f'<div style="position:absolute;inset:0;isolation:isolate"><div style="position:absolute;inset:0;filter:grayscale(1) brightness(1.02) contrast(1.05)">{inner}</div>{GTINT}</div>'
sparkle=''.join(f'<div style="position:absolute;left:{(i*397)%1900}px;top:{(i*211)%1000+30}px;width:{6+i%3*3}px;height:{6+i%3*3}px;border-radius:50%;background:#FFF3C0;box-shadow:0 0 14px #FFD25E;opacity:.9"></div>' for i in range(46))
GK='filter:sepia(1) saturate(4) hue-rotate(-8deg) brightness(1.05);'
def ghit(ids): return guide(ids)+''.join(food(i,*Q[i],160,HALO) for i in ids)+''.join(knife(i,st=GK) for i in ids)
def confetti(n,o=1): return ''.join(f'<div style="position:absolute;left:{rnd.randint(0,1910)}px;top:{rnd.randint(150,1040)}px;width:{rnd.choice([12,16,20])}px;height:{rnd.choice([8,12,24])}px;background:{rnd.choice(["#FFD86B","#FFF1B8","#E9A93A","#FFFFFF","#D8434F"])};transform:rotate({rnd.randint(0,180)}deg);opacity:{o}"></div>' for _ in range(n))
lit='<div style="position:absolute;left:460px;top:-230px;width:1000px;height:800px;background:radial-gradient(closest-side,#FFF0B0CC,#FFD46A66 45%,#FFD46A00)"></div>'
def table(): return ''.join(food(i,*D[i],125 if D[i][1]<800 else 145) for i in sorted(ALL,key=lambda i:D[i][1]))
def bow(y=775,w=600): return f'<img src="{R}ArtReview/ch1/chars/sakuya/pose-bow.png" style="position:absolute;left:{600-w/2}px;top:{y-w/2}px;width:{w}px">'
vig='<div style="position:absolute;inset:0;background:radial-gradient(ellipse 760px 640px at 800px 760px,#1B0C1300 60%,#1B0C1399 130%)"></div>'
left,right=[i for i in ALL if i<6],[i for i in ALL if i>=6]
f=[]
f.append(('1　最後の「今だ！」','止めた瞬間、青白ではなく金色の世界が広がる',
  room()+crowd+air(ALL)+f'<div style="position:absolute;inset:0;clip-path:circle(600px at 960px 375px)">{gold(room("sit",True)+crowd+air(ALL))}</div>'+ring(960,375,606,'#FFF8D2',16)+ring(960,375,665,'#FFC94D',6,.7)+''.join(f'<div style="position:absolute;left:957px;top:375px;width:{7 if i%2 else 12}px;height:{520 if i%2 else 760}px;transform-origin:50% 0;transform:rotate({i*15+7}deg);background:linear-gradient(#FFF3C000 22%,#FFF3C0 30%,#FFC94D00)"></div>' for i in range(24))+watch(6,True,960,375,1.9,False)+hudnow(60,'#E9C46A','normal',24,24600,0)))
f.append(('2　金色の時間','叩き方はサビと同じ。ナイフも光も金色になる',
  gold(room('sit',True)+crowd+air((3,9,11)))+sparkle+ghit([i for i in ALL if i not in (3,9,11)])+throw()+finger(*Q[10])+H(60,'#E9C46A','normal',24,26100,0)))
f.append(('3　時が動き出す','12 枚が一斉にテーブルへ。金のナイフが外へ抜ける',
  room()+fairy(190,False)+fairy(1730,True)+lit+''.join(streak(i,.5+.035*(i%5)) for i in ALL)+''.join(knife(i,-150,150,GK) for i in (0,1,4,6,8,9))+confetti(30)+throw()+H(60,'#E9C46A','normal',24,26700,0)))
f.append(('4　フィナーレ','シャンデリアが灯り、紙吹雪が舞う。おまけの点を大きく出す',
  room('sit-yummy')+lit+fairy(190,False,'walk-1')+fairy(1730,True,'walk-1')+table()+im('chars/sakuya/pose-serve.png',420,600,470)+confetti(90)+out(660,290,130,'フィナーレ')+out(800,440,96,'＋2400')+H(90,'#E9C46A','happy',24,29100,0)))
f.append(('5　お辞儀で締め','曲の終わり。咲夜がお辞儀、お嬢様は満足そう。このあと結果へ',
  room('sit-yummy')+lit+fairy(190,False,'walk-1')+fairy(1730,True,'walk-1')+table()+confetti(70)+vig+bow()))
f.append(('6　時止めを逃したとき','クリアすれば必ずお辞儀で終わる。紙吹雪と料理はなし',
  room('sit-yummy')+vig+bow()))
tail=base[base.index("body=CSS"):].replace("stop-small.html","stop-finale.html"); exec(tail)
