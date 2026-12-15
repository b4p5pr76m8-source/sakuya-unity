# 縦並びの夜の札に、工夫を1つ足した3案。A=時計の丸みに沿う B=月が満ちる C=ナイフの刃の形
import math
G,M,C,L='#E9C46A','#7D5C33','#FFF1CF','#B08A5A'
ROWS=[(160,216)]+[(402+i*124,104) for i in range(4)]
def ax(y,r=566): return 1690-math.sqrt(r*r-(y-516)**2)
def shape(k,i,y,h):
    a,b=y,y+h
    if k=='A':
        W=960; r=566
        return f'M{ax(a)-W:.1f} {a}L{ax(a):.1f} {a}A{r} {r} 0 0 0 {ax(b):.1f} {b}L{ax(b)-W:.1f} {b}A{r} {r} 0 0 1 {ax(a)-W:.1f} {a}Z'
    if k=='C':
        s=.32; tip=46 if i==0 else 26; m=y+h/2; x=134
        return f'M{x} {a}L{1074-tip*1.6} {a}L{1084 if i==0 else 1054} {m}L{1074-tip*1.6} {b}L{x} {b}Z'
    return f'M134 {a}H1074V{b}H134Z'
def moon(cx,cy,r,p,on,red=False):
    col=(G if not red else '#C23A52') if on else (M if not red else '#8A2A45')
    s=f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#1B0C13" stroke="{col}" stroke-width="{4 if on else 3}"/>'
    if p>=1: return s+f'<circle cx="{cx}" cy="{cy}" r="{r-7}" fill="{col}"/>'
    q=r-7; rx=abs(1-2*p)*q; sw=0 if p<.5 else 1
    return s+f'<path d="M{cx} {cy-q}A{q} {q} 0 0 1 {cx} {cy+q}A{rx:.1f} {q} 0 0 {sw} {cx} {cy-q}Z" fill="{col}"/>'
def page(k):
    d='<defs><linearGradient id="g"><stop stop-color="#8A2A45"/><stop offset="1" stop-color="#4A1628"/></linearGradient><filter id="b" x="-20%" y="-50%" width="140%" height="200%"><feGaussianBlur stdDeviation="24"/></filter></defs>'
    T=lambda x,y,s,t,c,a='start',e='':f'<text x="{x}" y="{y}" font-size="{s}" fill="{c}" text-anchor="{a}" dominant-baseline="central" {e}>{t}</text>'
    s=d+T(134,96,60,'第一章',G)
    if k=='A': s=d+T(ax(160)-960,96,60,'第一章',G)
    for i,(y,h) in enumerate(ROWS):
        p=shape(k,i,y,h); m=y+h/2; on=i==0
        x0=(ax(m)-960 if k=='A' else 134); x1=(ax(m) if k=='A' else 1074)-(40 if k=='C' else 0)
        if on: s+=f'<path d="{p}" fill="none" stroke="{G}" stroke-width="26" opacity=".7" filter="url(#b)"/>'
        s+=f'<path d="{p}" fill="{"url(#g)" if on else "#2C0A18"}" fill-opacity="{1 if on else .9}" stroke="{G if on else M}" stroke-width="{8 if on else 3}" stroke-linejoin="miter"/>'
        tx=x0+56
        if k=='B':
            r=62 if on else 34; s+=moon(x0+104,m,r,[.22,.42,.62,.82,1][i],on,i==4); tx=x0+204
        n='一二三四五'[i]; z=112 if on and k!='B' else 100 if on else 50
        if on: s+=T(tx+5,m+6,z,f'第{n}夜','#1B0C13')
        s+=T(tx,m,z,f'第{n}夜',C if on else L)
        if on:
            bx=x1-400 if k!='C' else x1-410
            s+=f'<rect x="{bx}" y="{m-48}" width="364" height="96" fill="#3A1021" stroke="{G}" stroke-width="3"/>'+T(bx+36,m,34,'実績',G)+T(bx+120,m,46,'★★★★',G,e='letter-spacing="6"')
        else: s+=T(x1-56,m,40,'？？？',L,'end')
    if k=='A': # 文字盤の針が選んでいる夜を指す
        cx,cy=1690,516; tx,ty=ax(268)+6,268; a=math.atan2(ty-cy,tx-cx); ex,ey=tx+74*math.cos(a+math.pi),ty+74*math.sin(a+math.pi); nx,ny=-math.sin(a),math.cos(a)
        s+=f'<path d="M{tx-34*math.cos(a+math.pi)} {ty-34*math.sin(a+math.pi)}L{ex+30*nx} {ey+30*ny}L{ex-30*nx} {ey-30*ny}Z" fill="{C}" stroke="#3A1021" stroke-width="6"/>'
    bx=(ax(928)-960 if k=='A' else 134); bx=min(bx,330)
    s+=f'<rect x="{bx}" y="928" width="260" height="92" fill="#3A1021" stroke="{G}" stroke-width="4"/>'+T(bx+130,974,38,'タイトルへ',C,'middle')
    return f'<div class="p"><img src="_sel-base.png"><svg width="2340" height="1080">{s}</svg></div>'
CSS='<!DOCTYPE html><meta charset="utf-8"><style>@font-face{font-family:K;src:url("../../../Assets/Fonts/KaiseiDecol-Bold.ttf")}*{margin:0}body{background:#1B0C13;font-family:K;overflow:hidden;position:relative}.p{position:absolute;left:0;top:0;width:2340px;height:1080px;overflow:hidden;transform-origin:0 0}.p>*{position:absolute;left:0;top:0}h2{position:absolute;font-weight:400;font-size:40px;color:#FFF1CF;white-space:nowrap}</style>'
for k in 'ABC': open(f'select-idea-{k}.html','w').write(CSS+page(k))
t={'A':'A　時計の丸みに沿わせて、針が夜を指す','B':'B　夜が進むほど月が満ちて、最後は紅い満月','C':'C　札の先をナイフの刃の形にする'}
h=CSS
for i,k in enumerate('ABC'): h+=f'<h2 style="left:40px;top:{24+i*760}px">{t[k]}</h2><div style="position:absolute;left:40px;top:{88+i*760}px;width:1440px;height:665px;overflow:hidden"><div style="transform:scale(.6154);transform-origin:0 0">{page(k)}</div></div>'
open('select-ideas.html','w').write(h)
