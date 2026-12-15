# 小さい時止め（叩いて片付ける）の流れ。mkplay.py の時計と HUD を使い回す。座標は 1920x1080 の論理画面
src=open('mkplay.py').read(); src=src[:src.index("save('play.html'")]; exec(src)
R='../../../'; A=R+'Assets/Art/Rhythm/Ch1/'
def im(p,x,y,w,st=''): return f'<img src="{A}{p}" style="position:absolute;left:{x-w/2:.0f}px;top:{y-w/2:.0f}px;width:{w}px;{st}">'
def layer(p): return f'<img src="{A}bg/{p}.png" style="position:absolute;left:0;top:0;width:1920px">'
def room(rem='sit',stopped=False):
    return ''.join([layer('bg-0-sky-stopped' if stopped else 'bg-0-sky'),layer('bg-1-wall'),layer('bg-2-curtain-l'),layer('bg-2-curtain-r'),im('bg/bg-3-chandelier.png',960,150,400),layer('bg-4-floor'),layer('bg-5-chair'),
        im(f'chars/remilia/pose-{rem}.png',960,665,560),layer('bg-5-table')])
def fairy(x,flip,pose='stumble',y=805,w=340): return im(f'chars/fairy/pose-{pose}.png',x,y,w,'transform:scaleX(-1);' if flip else '')
HALO='filter:drop-shadow(0 0 6px #FFE9A0) drop-shadow(0 0 20px #FFC94D);'
P=[('salad',430,430),('soup',690,270),('steak',1230,270),('pudding',1500,470)]
T=[(690,800),(845,800),(1075,800),(1230,800)]
def plate(i,st=''): n,x,y=P[i]; return im(f'props/food-{n}.png',x,y,170,st)
def done(i,st=''): x,y=T[i]; return im(f'props/food-{P[i][0]}.png',x,y,150,st)
def ring(x,y,r,c='#FFE9A0',w=8,o=1): return f'<div style="position:absolute;left:{x-r}px;top:{y-r}px;width:{2*r}px;height:{2*r}px;border:{w}px solid {c};border-radius:50%;opacity:{o}"></div>'
def H(*a,**k): return '<div style="position:absolute;left:-210px;top:0;width:2340px;height:1080px">'+hud(*a,**k)+'</div>'
COLD='filter:grayscale(1) brightness(.72) contrast(1.05)'
TINT='<div style="position:absolute;inset:0;background:#4F78C4;mix-blend-mode:color;opacity:.55"></div>'
def frozen(inner): return f'<div style="position:absolute;inset:0;isolation:isolate"><div style="position:absolute;inset:0;{COLD}">{inner}</div>{TINT}</div>'
def ghost(x,y,w,o,flip=False,pose='dash'): return im(f'chars/sakuya/pose-{pose}.png',x,y,w,f'opacity:{o};filter:brightness(1.5) saturate(.5);'+('transform:scaleX(-1);' if flip else ''))
def finger(x,y): return ring(x,y,100,'#FFF8D2',8)+ring(x,y,135,'#FFF8D2',5,.55)+im('card/finger-tap.png',x+110,y+125,300)
def catch(i): n,x,y=P[i]; return im('chars/sakuya/pose-catch.png',x-117,y+104,480)+im(f'props/food-{n}.png',x,y-8,160,HALO)
mess=fairy(330,False)+fairy(1600,True)
flying=''.join(plate(i) for i in range(4))
dust=''.join(f'<div style="position:absolute;left:{(i*397)%1900}px;top:{(i*211)%1000+30}px;width:5px;height:5px;border-radius:50%;background:#EAF2FF;opacity:.7"></div>' for i in range(34))
f=[]
f.append(('1　チャージ完了','うまく 6 回叩くと時計が満タン。そのころ皿が次々に宙へ',
  room()+mess+flying+H(70,'#E9C46A','normal',6,4200,6,True)+out(1512,214,44,'チャージ完了！')))
trail=''.join(f'<div style="position:absolute;left:{1678-(718*t)-s/2:.0f}px;top:{116+ (275*t)+(-90*4*t*(1-t))-s/2:.0f}px;width:{s}px;height:{s}px;border-radius:50%;background:radial-gradient(#FFF3C0,#FFC94D88 40%,#FFC94D00 70%);opacity:{.35+.5*t}"></div>' for t,s in [(.12,60),(.25,76),(.38,94),(.52,114),(.66,138),(.8,166)])
def hudnow(*a): # 右上の時計は飛び出したあとなので消す
    h=H(*a); i=h.rindex('<svg style="position:absolute'); j=h.index('</svg>',i)+6; return h[:i]+h[j:]
f.append(('2　「今だ！」','右上の時計が真ん中へ飛び出す。画面のどこを叩いてもいい',
  room()+mess+flying+hudnow(70,'#E9C46A','normal',6,4200,6,True)+trail+watch(6,True,960,375,1.9,False)+out(785,850,130,'今だ！')))
burst=''.join(f'<div style="position:absolute;left:957px;top:375px;width:{7 if i%2 else 12}px;height:{520 if i%2 else 760}px;transform-origin:50% 0;transform:rotate({i*15+7}deg);background:linear-gradient(#FFF3C000 22%,#FFF3C0 30%,#FFC94D00)"></div>' for i in range(24))
full=room()+mess+flying
f.append(('3　叩いた瞬間','溜めた光がはじけて、色が抜けた世界が真ん中から広がる',
  full+f'<div style="position:absolute;inset:0;clip-path:circle(560px at 960px 375px)">{frozen(room("sit",True)+mess+flying)}</div>'+ring(960,375,566,'#FFF8D2',14)+ring(960,375,620,'#FFC94D',5,.7)+burst+'<div style="position:absolute;left:660px;top:75px;width:600px;height:600px;border-radius:50%;background:radial-gradient(#fff,#FFF3C0CC 35%,#FFC94D00 68%)"></div>'+watch(3,False,960,375,1.9,False)+hudnow(70,'#E9C46A','normal',6,4200,0)))
f.append(('4　止まった世界','叩くと、咲夜が一瞬で皿のところへ飛んで受け止める',
  frozen(room('sit',True)+mess)+dust+''.join(plate(i,HALO) for i in (1,2,3))+ghost(900,560,420,.18,True)+ghost(740,540,430,.34,True)+catch(0)+finger(430,430)+H(70,'#E9C46A','normal',6,4200,0)))
f.append(('5　叩くたびに 1 枚','片付いた皿は色が戻ってテーブルへ。叩かない分は自動で片付く',
  frozen(room('sit',True)+mess)+dust+plate(3,HALO)+''.join(done(i,HALO) for i in (0,1))+ghost(640,440,400,.16)+ghost(860,450,420,.32)+catch(2)+finger(1230,270)+H(70,'#E9C46A','normal',6,4500,0)))
f.append(('6　時が動き出す','小節の頭で色と音が戻り、料理が全部並んでいる',
  room('sit-yummy')+fairy(330,False)+fairy(1600,True)+''.join(done(i) for i in range(4))+im('chars/sakuya/pose-serve.png',560,600,470)+''.join(ring(x,y-5,78,'#FFE9A0',4,.7) for x,y in T)+H(85,'#E9C46A','happy',6,4800,0)+'<div style="position:absolute;left:440px;top:52px;font-size:44px;line-height:1;color:#E9C46A">＋15</div>'))
body=CSS.split('<style>')[0].split('<link')[0]+'<style>@font-face{font-family:"Kaisei Decol";src:url("'+R+'Assets/Fonts/KaiseiDecol-Bold.ttf")}'+CSS.split('<style>')[1]
body=body.replace('width:2340px;height:1080px;zoom:.83333;overflow:hidden','width:2600px;height:1300px;overflow:hidden;background:#1B0C13').replace('</style>','.c{position:absolute;width:820px}.v{width:820px;height:461px;overflow:hidden;border:3px solid #E9C46A;position:relative}.s{position:absolute;left:0;top:0;width:1920px;height:1080px;transform:scale(.4271);transform-origin:0 0;overflow:hidden;background:#4B1B2B}.c h2{font-size:34px;color:#FFF1CF;margin-bottom:10px}.c p{font-size:24px;color:#E9C46A;margin-top:10px;white-space:nowrap}</style>')
for i,(a,b,c) in enumerate(f): body+=f'<div class="c" style="left:{40+i%3*850}px;top:{40+i//3*630}px"><h2>{a}</h2><div class="v"><div class="s">{c}</div></div><p>{b}</p></div>'
open('stop-small.html','w').write((body+'</body></html>').replace('src="/ArtReview','src="'+R+'ArtReview'))
