import math,re
dial=re.search(r'<svg class="dial".*?</svg>',open('result.html').read(),re.S).group(0)
CSS='''<!doctype html><html lang="ja"><meta charset="utf-8"><title>mock</title>
<link href="https://fonts.googleapis.com/css2?family=Kaisei+Decol:wght@500;700&family=Zen+Kaku+Gothic+New:wght@700&display=swap" rel="stylesheet">
<style>*{box-sizing:border-box;margin:0}html{background:#3A1021}body{width:2340px;height:1080px;zoom:.83333;overflow:hidden;position:relative;font-family:"Kaisei Decol",serif;font-weight:700;color:#FFF1CF}
.bg{position:absolute;inset:0;width:2340px;height:1080px}
.p{position:absolute;background:#2B0B1AD9;border:4px solid #E9C46A}
.l{position:absolute;color:#E9C46A;font-size:30px;line-height:1;white-space:nowrap}
.face{position:absolute;left:250px;top:26px;width:136px;height:136px;border-radius:50%;background:#FFF1CF;border:7px solid #E9C46A;overflow:hidden}.face img{width:100%;display:block}
.bar{position:absolute;left:78px;top:60px;width:400px;height:26px;background:#14050c;border:3px solid #7D5C33}.bar i{display:block;height:100%}
.out{position:absolute;white-space:nowrap;line-height:1}.out span{position:absolute;left:0;top:0;paint-order:stroke;stroke-linejoin:round;-webkit-text-stroke:14px #5B1E2D}.out span:first-child{-webkit-text-stroke:24px #E9C46A;color:#E9C46A;filter:drop-shadow(4px 6px 0 #1E0712)}
.pause{position:absolute;left:1994px;top:40px;width:100px;height:100px;background:#2B0B1AD9;border:4px solid #E9C46A}.pause i{position:absolute;top:26px;width:14px;height:40px;background:#E9C46A}
.btn{position:absolute;left:890px;width:560px;height:108px;display:flex;align-items:center;justify-content:center;font-size:46px;border:4px solid #E9C46A;background:#3A1021}
.btn.main{background:#E9C46A;color:#4A1424;font-size:54px;box-shadow:0 10px 0 #94691F;border:0}
.dial{position:absolute}
</style><body>'''
def out(x,y,s,t,cls='',extra=''): return f'<div class="out {cls}" style="left:{x}px;top:{y}px;font-size:{s}px;width:{len(t)*s}px;height:{s}px;{extra}"><span>{t}</span><span>{t}</span></div>'
def watch(n,full=False,cx=1888,cy=116,sc=1.0,chain=True):
    k=f'w{n}{int(cx)}{int(cy)}{int(sc*10)}'; f=n/6
    g=f'<svg style="position:absolute;left:{cx-200*sc}px;top:{cy-200*sc}px;overflow:visible" width="{400*sc}" height="{400*sc}" viewBox="-200 -200 400 400"><defs>'
    g+=f'<linearGradient id="{k}r" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFEDB0"/><stop offset=".35" stop-color="#E9C46A"/><stop offset=".7" stop-color="#B27E2C"/><stop offset="1" stop-color="#F0CE78"/></linearGradient>'
    g+=f'<linearGradient id="{k}l" gradientUnits="userSpaceOnUse" x1="0" y1="{58-116*f:.0f}" x2="0" y2="60"><stop offset="0" stop-color="#FFF8D2"/><stop offset=".25" stop-color="#FFDF7E"/><stop offset="1" stop-color="#F09A2E"/></linearGradient>'
    g+=f'<radialGradient id="{k}f"><stop offset="0" stop-color="#4A1628"/><stop offset="1" stop-color="#1E0712"/></radialGradient><clipPath id="{k}c"><circle r="58"/></clipPath><filter id="{k}b" x="-100%" y="-100%" width="300%" height="300%"><feGaussianBlur stdDeviation="{6+10*f:.0f}"/></filter></defs>'
    if n: g+=f'<circle r="{70+8*f:.0f}" fill="#FFC94D" opacity="{.12+.55*f*f+(.3 if full else 0):.2f}" filter="url(#{k}b)"/>'
    if full:
        for i in range(12):
            g+=f'<path d="M0 -87V-{102 if i%2==0 else 95}" transform="rotate({i*30+15})" stroke="#FFE9A0" stroke-width="5" stroke-linecap="round"/>'
    if chain:
        for y in range(-192,-104,22): g+=f'<ellipse cy="{y}" rx="6" ry="13" fill="none" stroke="#3A1021" stroke-width="9"/><ellipse cy="{y}" rx="6" ry="13" fill="none" stroke="#E9C46A" stroke-width="4.5"/>'
    g+=f'<g stroke="#3A1021" stroke-width="4" stroke-linejoin="round"><path d="M-21 -96a21 17 0 1 1 42 0a21 17 0 1 1 -42 0M-12 -96a12 9 0 1 0 24 0a12 9 0 1 0 -24 0" fill="url(#{k}r)" fill-rule="evenodd"/><rect x="-13" y="-88" width="26" height="17" rx="5" fill="url(#{k}r)"/><path d="M-5 -87v14M5 -87v14" stroke-width="2.5"/><circle r="73" fill="url(#{k}r)"/><circle r="60" fill="url(#{k}f)" stroke-width="3"/></g>'
    g+=f'<g clip-path="url(#{k}c)">'
    if n:
        y=58-116*f if not full else -64
        a=0 if full else 5
        g+=f'<path d="M-62 {y:.0f}q31 {-2*a} 62 0t62 0V64H-62Z" fill="#E08A2A"/><path d="M-62 {y+3:.0f}q31 {2*a} 62 0t62 0V64H-62Z" fill="url(#{k}l)"/><path d="M-62 {y+3:.0f}q31 {2*a} 62 0t62 0" fill="none" stroke="#FFFCE8" stroke-width="3"/>'
        for (px,py,r) in [(-30,40,3),(14,46,4),(34,26,2.5),(-12,20,3),(22,4,3),(-34,-4,2.5),(4,-20,3),(-16,-34,2.5)]:
            if py>y+12: g+=f'<circle cx="{px}" cy="{py}" r="{r}" fill="#FFFCE8"/>'
        if not full:
            for (px,dy,r) in [(-22,12,2.5),(8,20,2),(28,10,2)]: g+=f'<circle cx="{px}" cy="{y-dy:.0f}" r="{r}" fill="#FFE9A0"/>'
    g+='</g>'
    for i in range(12):
        a=math.radians(i*30); yy=-50*math.cos(a); lit=full or (n and yy>58-116*f+6)
        L=12 if i%3==0 else 7
        g+=f'<path d="M0 -55V-{55-L}" transform="rotate({i*30})" stroke="{"#6B2A14" if lit else "#E9C46A"}" stroke-width="{4.5 if i%3==0 else 3}" stroke-linecap="round"/>'
    h1,h2=(0,0) if full else (-60,60)
    for r,L,w in ((h1,25,8),(h2,39,6)): g+=f'<path d="M0 6V-{L}" transform="rotate({r})" stroke="#3A1021" stroke-width="{w+5}" stroke-linecap="round"/><path d="M0 6V-{L}" transform="rotate({r})" stroke="#FFF1CF" stroke-width="{w-1}" stroke-linecap="round"/>'
    g+='<circle r="7" fill="#E9C46A" stroke="#3A1021" stroke-width="3"/><path d="M-44 -22A50 50 0 0 1 -18 -46" fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" opacity=".55"/></svg>'
    return g
def hud(mood,color,face,combo,score,n,full=False):
    h=f'<div class="p" style="left:318px;top:40px;width:506px;height:108px"><div class="l" style="left:80px;top:16px">ごきげん</div><div class="bar"><i style="width:{mood}%;background:{color}"></i></div></div>'
    h+=f'<div class="face"><img src="/ArtReview/ch1/card/remilia-face-{face}.png"></div>'
    if combo: 
        w=len(str(combo))*55
        h+=out(1150-w,18,100,str(combo))+out(1180,66,40,'コンボ')
    h+=f'<div class="p" style="left:1430px;top:40px;width:370px;height:108px"><div class="l" style="left:26px;top:12px">点数</div><div style="position:absolute;left:26px;top:48px;font-size:50px;line-height:1">{score}</div></div>'
    return h+watch(n,full)+'<div class="pause"><i style="left:28px"></i><i style="right:28px"></i></div>'
def save(n,b): open(n,'w').write(CSS+b+'</body></html>')
save('play.html','<img class="bg" src="_play-bg.png">'+hud(82,'#E9C46A','normal',31,12400,4))
save('play-full.html','<img class="bg" src="_play-bg.png">'+hud(96,'#E9C46A','happy',46,18650,6,True)+out(1722,214,44,'チャージ完了！'))
save('play-pinch.html','<img class="bg" src="_play-bg-pinch.png"><div style="position:absolute;inset:0;box-shadow:inset 0 0 90px 24px #E0263Fcc"></div>'+hud(24,'#E0405A','pout',0,5200,1))
def big(st): return re.sub(r'<svg class="dial"','<svg class="dial" style="'+st+'"',dial)
veil='<div style="position:absolute;inset:0;background:#1E0712C4"></div>'
save('pause.html','<img class="bg" src="_play-bg.png">'+hud(82,'#E9C46A','normal',31,12400,4).replace('class="pause"','style="display:none"')+veil+big('width:1180px;height:1180px;left:580px;top:-50px;transform:rotate(-9deg)')+out(994,236,88,'ひと休み')+'<div class="btn main" style="top:384px">つづける</div><div class="btn" style="top:524px">やりなおす</div><div class="btn" style="top:654px">夜を選ぶにもどる</div>')
save('count.html','<img class="bg" src="_play-bg.png">'+hud(82,'#E9C46A','normal',31,12400,4).replace('class="pause"','style="display:none"')+big('width:520px;height:520px;left:910px;top:280px;opacity:.93')+out(1094,396,270,'3'))
cells=[('5-a　曲の画面','いつもの表示','7-play.png'),('5-b　チャージ完了','時計の 6 つの点がそろって光る','7-play-full.png'),('5-c　ピンチ','お嬢様がむくれて、帯が赤くなる','7-play-pinch.png'),('ポーズ','右上のボタンで開く','8-pause.png'),('つづける','3・2・1 と数えて再開','8-count.png'),('今の画面','くらべる用','/Screenshots/ui/play-now.png')]
s=open('sheet2.html').read(); head=s[:s.index('<div class="c">')]
open('sheet3.html','w').write(head+''.join(f'<div class="c"><div class="h"><b>{a}</b></div><img src="{c}"><p>{b}</p></div>' for a,b,c in cells))

b='<div style="position:absolute;inset:0;background:#4B1B2B"></div>'
for i,(n,f,t) in enumerate([(0,0,'はじめ'),(1,0,'1 回'),(2,0,'2 回'),(3,0,'3 回'),(4,0,'4 回'),(5,0,'5 回'),(6,1,'6 回で満タン')]):
    x=190+i*326; b+=watch(n,bool(f),x,250,1.72,False)+f'<div style="position:absolute;left:{x-150}px;width:300px;top:420px;text-align:center;font-size:38px;color:#FFF1CF">{t}</div>'
for i,(p,t) in enumerate([('7-play.png','溜まっている途中'),('7-play-full.png','満タン')]):
    x=60+i*1130; b+=f'<div style="position:absolute;left:{x}px;top:500px;width:1090px;height:503px;overflow:hidden;border:4px solid #E9C46A"><img src="{p}" style="width:1090px;display:block"></div><div style="position:absolute;left:{x}px;width:1090px;top:1014px;text-align:center;font-size:36px">{t}</div>'
save('watch.html',b)
