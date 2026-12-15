# 画面の切り替わり（はじめる／第一夜／今夜の晩餐へ）のイメージ。_tr-*.png は実際のゲーム画面
import math
from PIL import Image, ImageChops
base=Image.open('_tr-base.png').convert('RGB')
def layer(n):
    im=Image.open(f'_tr-{n}.png').convert('RGB'); d=ImageChops.difference(im,base).split()
    a=ImageChops.lighter(ImageChops.lighter(d[0],d[1]),d[2]).point(lambda v:min(255,max(0,(v-6)*8)))
    im.putalpha(a); im.save(f'_tr-{n}-layer.png')
layer('night'); layer('story')
G='#E9C46A'; C='#FFF1CF'
def img(n,st=''): return f'<img src="_tr-{n}.png" style="position:absolute;left:0;top:0;width:2340px;height:1080px;{st}">'
def poly(p): return 'clip-path:polygon('+','.join(f'{x:.0f}px {y:.0f}px' for x,y in p)+');'
CX,CY=1170,540
def wedge(deg):
    p=[(CX,CY)]+[(CX+2000*math.sin(math.radians(a)),CY-2000*math.cos(math.radians(a))) for a in range(0,deg+1,5)]
    return poly(p)
def svg(s,st=''): return f'<svg width="2340" height="1080" viewBox="0 0 2340 1080" style="position:absolute;left:0;top:0;{st}">{s}</svg>'
def P(r,a): return CX+r*math.sin(math.radians(a)),CY-r*math.cos(math.radians(a))
def ray(a,r0,r1,w,c=G,o=1):
    (x,y),(X,Y)=P(r0,a),P(r1,a); return f'<line x1="{x}" y1="{y}" x2="{X}" y2="{Y}" stroke="{c}" stroke-width="{w}" stroke-linecap="round" opacity="{o}"/>'
NUM='XII I II III IIII V VI VII VIII IX X XI'.split()
def dial(hand,fill=.0,r=470,scale=1):
    s=f'<g transform="translate({CX} {CY}) scale({scale}) translate({-CX} {-CY})"><circle cx="{CX}" cy="{CY}" r="{r}" fill="#3A1021" fill-opacity="{fill}" stroke="{G}" stroke-width="16"/><circle cx="{CX}" cy="{CY}" r="{r-120}" fill="none" stroke="{G}" stroke-width="5"/>'
    for i in range(60): s+=ray(i*6,r-34,r-12 if i%5 else r-8,10 if i%5==0 else 4)
    for i,n in enumerate(NUM):
        x,y=P(r-76,i*30); s+=f'<text x="{x}" y="{y}" transform="rotate({i*30} {x} {y})" text-anchor="middle" dominant-baseline="central" font-family="Kaisei Decol" font-size="62" fill="{G}" stroke="#3A1021" stroke-width="10" paint-order="stroke">{n}</text>'
    s+=ray(hand/12,-40,220,22)+ray(hand,-70,r-20,14,C)+f'<circle cx="{CX}" cy="{CY}" r="26" fill="{G}"/></g>'
    return s
def edge(a): return ray(a,0,1500,34,'#FFD86B',.35)+ray(a,0,1500,12,C)
def flash(x,y,w,h):
    return f'<div style="position:absolute;left:{x-14}px;top:{y-14}px;width:{w+28}px;height:{h+28}px;border:7px solid #FFF8D2;box-shadow:0 0 70px 24px #FFD25E,inset 0 0 60px #FFF3C0"></div><div style="position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px;background:#FFF3C0;opacity:.45"></div>'
dim=lambda o:f'<div style="position:absolute;inset:0;background:#1B0C13;opacity:{o}"></div>'
# ナイフの軌跡：咲夜の側（右上）から左下へ
A,B=(-60,690),(1200,350)
def at(x): return A[1]+(B[1]-A[1])*(x-A[0])/(B[0]-A[0])
up=poly([(0,0),(1160,0),(1160,at(1160)),(0,at(0))]); dn=poly([(0,at(0)),(1160,at(1160)),(1160,1080),(0,1080)]); sp=poly([(1500,840),(2340,840),(2340,1080),(1500,1080)])
ANG=math.degrees(math.atan2(B[1]-A[1],B[0]-A[0]))
def slash(x,w=1,o=1):
    t=lambda k,c,q:f'<polygon points="1190,{at(1190)} {x},{at(x)-k*w} {x-30},{at(x-30)} {x},{at(x)+k*w}" fill="{c}" opacity="{q*o}"/>'
    return svg(t(17,'#BFE3FF',.75)+t(6,'#fff',1))
def knife(x,w=620): return f'<img src="../../../Assets/Art/Rhythm/Ch1/props/knife-fly.png" style="position:absolute;width:{w}px;left:{x-w/2}px;top:{at(x)-w/2}px;transform:rotate({ANG+180}deg)">'
def rim(a0,a1):
    cx,cy,r=1690,516,516
    q=lambda a:(cx+r*math.sin(math.radians(a)),cy-r*math.cos(math.radians(a)))
    (x,y),(X,Y)=q(a0),q(a1); d=f'M{x} {y}A{r} {r} 0 0 1 {X} {Y}'
    return svg(f'<path d="{d}" fill="none" stroke="#FFD86B" stroke-width="44" opacity=".35"/><path d="{d}" fill="none" stroke="#FFF8D2" stroke-width="16"/>')
def curtain(w):
    folds='repeating-linear-gradient(90deg,#5E1426 0,#A82C45 46px,#C23A52 66px,#7C1C33 104px,#5E1426 130px)'
    def one(side):
        e='right' if side=='left' else 'left'
        return f'<div style="position:absolute;{side}:0;top:0;width:{w}px;height:1080px;background:{folds};box-shadow:0 0 60px #000A;overflow:hidden"><div style="position:absolute;inset:0;background:linear-gradient(#1B0C1399,#1B0C1300 30%,#1B0C1300 70%,#1B0C1388)"></div><div style="position:absolute;{e}:0;top:0;width:20px;height:1080px;background:{G}"></div><div style="position:absolute;left:0;right:0;bottom:0;height:64px;background:repeating-linear-gradient(90deg,{G} 0 12px,#A9782F 12px 18px);border-top:8px solid {C}"></div></div>'
    return one('left')+one('right')
story=lambda h:img('story-layer',poly([(0,0),(1170,0),(1170,h),(0,h)]))
rows=[('「はじめる」→ 夜の札　約0.7秒',[
 ('押した瞬間','ボタンが金色に光る。「カチッ、チーン」',img('title')+flash(1818,921,456,100)),
 ('0.15秒','金の文字盤が真ん中に現れる',img('title')+dim(.45)+svg(dial(0,.75,scale=.92))),
 ('0.4秒','針が回ったところから扇形にめくれる',img('title')+dim(.45)+img('night',wedge(215))+svg(edge(0)+edge(215)+dial(215))),
 ('0.7秒','針が1周して夜の札。見出しと咲夜が決まる',img('night'))]),
('「第一夜」→ お話　約0.5秒',[
 ('押した瞬間','札が光って、咲夜の側から銀のナイフが飛ぶ',img('night')+flash(134,785,188,100)+slash(1060,.8)+knife(960,520)),
 ('0.15秒','ナイフの軌跡で見出しが真っ二つ',img('base')+img('night-layer',up+'transform:translate(-34px,-26px);')+img('night-layer',dn+'transform:translate(20px,30px);')+img('night-layer',sp+'opacity:.6;')+slash(230,1.2)+knife(130,520)),
 ('0.3秒','切れた上下がはける。時計のふちを光が走る',img('base')+img('night-layer',up+'transform:translate(-330px,-120px);opacity:.45;')+img('night-layer',dn+'transform:translate(-260px,170px);opacity:.35;')+rim(5,52)),
 ('0.5秒','お話が上から1行ずつ出る。咲夜は動かない',img('base')+story(390)+img('story-layer',poly([(0,390),(1170,390),(1170,480),(0,480)])+'transform:translateX(-40px);opacity:.45;'))]),
('「今夜の晩餐へ」→ 曲　約0.8秒',[
 ('押した瞬間','ボタンが光る。「カチッ、チーン」',img('story')+flash(135,918,489,100)),
 ('0.2秒','左右から赤い幕が閉じる',img('story')+curtain(760)),
 ('0.4秒','閉じきる。裏で晩餐室に入れ替える',curtain(1171)),
 ('0.6秒','幕が開いて晩餐室。ここから曲が鳴る',img('song')+curtain(520))])]
W=720; k=W/2340; H=int(1080*k)
h=f'<!DOCTYPE html><meta charset="utf-8"><style>@font-face{{font-family:"Kaisei Decol";src:url("../../../Assets/Fonts/KaiseiDecol-Bold.ttf")}}*{{margin:0;box-sizing:border-box}}body{{width:3060px;height:1560px;background:#1B0C13;font-family:"Kaisei Decol";position:relative;overflow:hidden}}h1{{position:absolute;font-size:38px;color:{C};font-weight:400}}.c{{position:absolute;width:{W}px}}.v{{width:{W}px;height:{H}px;overflow:hidden;position:relative;outline:3px solid {G}}}.s{{position:absolute;left:0;top:0;width:2340px;height:1080px;transform:scale({k});transform-origin:0 0;overflow:hidden}}.c b{{font-weight:400;color:{G};font-size:26px}}.c p{{color:{C};font-size:25px;margin-top:10px;white-space:nowrap}}</style>'
for j,(t,fs) in enumerate(rows):
    y=30+j*510; h+=f'<h1 style="left:45px;top:{y}px">{t}</h1>'
    for i,(a,b,c) in enumerate(fs): h+=f'<div class="c" style="left:{45+i*750}px;top:{y+62}px"><div class="v"><div class="s">{c}</div></div><p><b>{a}</b>　{b}</p></div>'
open('transition.html','w').write(h)
