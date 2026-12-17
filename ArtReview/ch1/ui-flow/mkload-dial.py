# ロード画面（時間停止中）と、針をスライドして夜を選ぶ画面の案
import math,random
G,M,C,L='#E9C46A','#7D5C33','#FFF1CF','#B08A5A'
R=724; W=925; CX,CY=1824,516
x=lambda y:CX-math.sqrt(R*R-(y-CY)**2)
T=lambda X,y,s,t,c,a='start',e='':f'<text x="{X:.1f}" y="{y:.1f}" font-size="{s}" fill="{c}" text-anchor="{a}" dominant-baseline="central" {e}>{t}</text>'
svg=lambda s:f'<svg width="2340" height="1080">{s}</svg>'
DEF='<defs><linearGradient id="g"><stop stop-color="#8A2A45"/><stop offset="1" stop-color="#4A1628"/></linearGradient><filter id="b" x="-20%" y="-50%" width="140%" height="200%"><feGaussianBlur stdDeviation="24"/></filter></defs>'
def select(f,needle=None,finger=None,shake=0): # f=各夜の選ばれ具合 0..1
    base=[132,132,100,100,100]; big=[236,236,124,124,124]
    H=[a+(b-a)*k for a,b,k in zip(base,big,f)]; gap=(730-sum(H))/4; gap=min(gap,22)
    y=160; s=DEF+T(x(160)-W+4,98,60,'第一章',G); mids=[]
    for i,h in enumerate(H):
        k=f[i]; live=i<2
        p=f'M{x(y)-W:.1f} {y:.1f}L{x(y):.1f} {y:.1f}A{R} {R} 0 0 0 {x(y+h):.1f} {y+h:.1f}L{x(y+h)-W:.1f} {y+h:.1f}A{R} {R} 0 0 1 {x(y)-W:.1f} {y:.1f}Z'
        m=y+h/2; l=x(m)-W; r=x(m); mids.append(m)
        if live and k>0: s+=f'<path d="{p}" fill="none" stroke="{G}" stroke-width="26" opacity="{.75*k}" filter="url(#b)"/>'
        s+=f'<path d="{p}" fill="{"url(#g)" if live else "#2C0A18"}" fill-opacity="{.55+.45*k if live else .9}" stroke="{G if live and k>.3 else "#B8934F" if live else M}" stroke-width="{3+5*k if live else 3}" stroke-linejoin="round"/>'
        z=(66+50*k) if live else 50
        s+=T(l+70+(shake if i==2 else 0),m,z,f'第{"一二三四五"[i]}夜',C if live else L)
        if live:
            q=.72+.28*k; w=364*q
            s+=f'<g transform="translate({r-74-w:.1f} {m}) scale({q:.2f})" opacity="{.6+.4*k}"><rect y="-48" width="364" height="96" fill="#3A1021" stroke="{G}" stroke-width="3"/>'+T(36,0,34,'実績',G)+T(120,0,46,'★★★★',G,e='letter-spacing="6"')+'</g>'
        else: s+=T(r-62,m,40,'？？？',L,'end')
        y+=h+gap
    l=x(928)-W; s+=f'<rect x="{l:.1f}" y="940" width="260" height="84" fill="#3A1021" stroke="{G}" stroke-width="4"/>'+T(l+130,982,38,'タイトルへ',C,'middle')
    ny=needle(mids); ang=math.degrees(math.atan2(ny-CY,x(ny)-CX)); t=R-30
    def hand(a,o): return f'<g opacity="{o}" transform="translate({CX} {CY}) rotate({a:.2f})"><path d="M0 -9L{t-150} -9C{t-130} -44 {t-84} -34 {t-66} -10L{t} 0L{t-66} 10C{t-84} 34 {t-130} 44 {t-150} 9L0 9Z" fill="{C}" stroke="#3A1021" stroke-width="7" stroke-linejoin="round"/></g>'
    s+=''.join(hand(ang+d,o) for d,o in ((7,.14),(3.5,.28)) if finger and finger[2])+hand(ang,1)
    o=''
    if finger:
        fx,fy,drag=finger
        if drag: o+=svg(f'<path d="M{fx} {fy-250}L{fx} {fy-60}" stroke="#FFF8D2" stroke-width="16" stroke-dasharray="2 34" stroke-linecap="round"/>')
        o+=f'<img src="../card/finger-tap.png" style="width:230px;left:{fx-60}px;top:{fy-20}px">'
    return f'<img src="_sel-base.png">{svg(s)}<img src="_sel-sakuya.png">{o}'
def petals(seed,n,cx,cy,sx,sy):
    r=random.Random(seed); s=''
    for _ in range(n):
        X,Y=cx+r.uniform(-sx,sx),cy+r.uniform(-sy,sy); z=r.uniform(.6,1.5); o=r.uniform(.35,1); a=r.uniform(0,360)
        s+=f'<path transform="translate({X:.0f} {Y:.0f}) rotate({a:.0f}) scale({z:.2f} {z*r.uniform(.4,1):.2f})" d="M0 -24C20 -22 24 6 0 24C-24 6 -20 -22 0 -24Z" fill="{r.choice(["#C2183A","#8E1230","#E23B57"])}" opacity="{o:.2f}"/>'
    return s
def loading(a,petal=1):
    cx,cy=1500,842; s='<rect width="2340" height="1080" fill="#0A0407"/>'+petals(4,17,1840,800,400,130)
    s+=f'<circle cx="{cx}" cy="{cy}" r="74" fill="#1B0C13" stroke="{G}" stroke-width="7"/>'
    for i in range(12):
        q=math.radians(i*30); s+=f'<line x1="{cx+58*math.sin(q):.1f}" y1="{cy-58*math.cos(q):.1f}" x2="{cx+(48 if i%3 else 42)*math.sin(q):.1f}" y2="{cy-(48 if i%3 else 42)*math.cos(q):.1f}" stroke="{G}" stroke-width="5"/>'
    for q,n,w in ((a/12+300,26,8),(a,44,6)):
        q=math.radians(q); s+=f'<line x1="{cx}" y1="{cy}" x2="{cx+n*math.sin(q):.1f}" y2="{cy-n*math.cos(q):.1f}" stroke="{C}" stroke-width="{w}" stroke-linecap="round"/>'
    s+=f'<circle cx="{cx}" cy="{cy}" r="7" fill="{G}"/>'+T(1610,812,92,'時間停止中',C)+T(2070,896,44,'Now Loading…','#E2778A','end')
    return svg(s)
def wedge(d):
    p=['1500px 842px']+[f'{1500+2600*math.sin(math.radians(a)):.0f}px {842-2600*math.cos(math.radians(a)):.0f}px' for a in range(0,d+1,5)]
    q=lambda a:(1500+2600*math.sin(math.radians(a)),842-2600*math.cos(math.radians(a)))
    e=''.join(f'<line x1="1500" y1="842" x2="{q(a)[0]:.0f}" y2="{q(a)[1]:.0f}" stroke="#FFD86B" stroke-width="34" opacity=".35"/><line x1="1500" y1="842" x2="{q(a)[0]:.0f}" y2="{q(a)[1]:.0f}" stroke="{C}" stroke-width="11"/>' for a in (0,d))
    return f'<div style="width:2340px;height:1080px;clip-path:polygon({",".join(p)})"><div class="p">{select([1,0,0,0,0],lambda m:m[0])}</div></div>'+svg(e)
P=[('ロード画面','黒い画面に赤い花びら。懐中時計の針が回る',loading(130)),
('針がひと回りして開く','回ったところから扇形に、夜を選ぶ画面が現れる',loading(0)+wedge(250)),
('第一夜を指している','選ばれた札だけ大きく光る',select([1,0,0,0,0],lambda m:m[0])),
('指を下へすべらせる','針が指についてくる。札の大きさもいっしょに変わる',select([.45,.55,0,0,0],lambda m:(m[0]+m[1])/2,(760,470,True))),
('第二夜で「カチッ」','指を離すと、近い夜に針が吸いつく。札を叩くと決定',select([0,1,0,0,0],lambda m:m[1])),
('まだ遊べない夜','少しだけ行けるけど、針が第二夜へはね返る',select([0,.75,.6,0,0],lambda m:m[1]+(m[2]-m[1])*.6,(760,690,True),10))]
K=.5; b=''
for i,(h,d,c) in enumerate(P):
    X,Y=40+(i%2)*1210,40+(i//2)*690
    b+=f'<h2 style="left:{X}px;top:{Y}px">{h}</h2><h2 style="left:{X}px;top:{Y+52}px;font-size:27px;color:{G}">{d}</h2><div style="position:absolute;left:{X}px;top:{Y+100}px;width:1170px;height:540px;overflow:hidden;outline:3px solid {G}"><div class="p" style="transform:scale({K})">{c}</div></div>'
open('load-dial.html','w').write(open('select-final.html').read().split('<div class="p">')[0]+b)
