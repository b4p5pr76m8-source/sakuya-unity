# 夜を選ぶ画面の仕上げ：札を文字盤の丸みに沿わせ、針が選んだ夜を指す。mkselect-ideas.py の部品を使う
src=open('mkselect-ideas.py').read(); exec(src[:src.index("for k in 'ABC'")])
from PIL import Image, ImageChops
a=Image.open('_sel-base.png').convert('RGB'); b=Image.open('_sel-empty.png').convert('RGB'); d=ImageChops.difference(a,b).split()
al=ImageChops.lighter(ImageChops.lighter(d[0],d[1]),d[2]).point(lambda v:min(255,max(0,(v-5)*10))); a.putalpha(al); a.save('_sel-sakuya.png')
R=724; W=925; CX,CY=1824,516
x=lambda y:CX-math.sqrt(R*R-(y-CY)**2)
T=lambda X,y,s,t,c,a='start',e='':f'<text x="{X:.1f}" y="{y}" font-size="{s}" fill="{c}" text-anchor="{a}" dominant-baseline="central" {e}>{t}</text>'
s='<defs><linearGradient id="g"><stop stop-color="#8A2A45"/><stop offset="1" stop-color="#4A1628"/></linearGradient><filter id="b" x="-20%" y="-50%" width="140%" height="200%"><feGaussianBlur stdDeviation="24"/></filter></defs>'
s+=T(x(160)-W+4,98,60,'第一章',G)
for i,(y,h) in enumerate(ROWS):
    p=f'M{x(y)-W:.1f} {y}L{x(y):.1f} {y}A{R} {R} 0 0 0 {x(y+h):.1f} {y+h}L{x(y+h)-W:.1f} {y+h}A{R} {R} 0 0 1 {x(y)-W:.1f} {y}Z'
    m=y+h/2; on=i==0; l=x(m)-W; r=x(m)
    if on: s+=f'<path d="{p}" fill="none" stroke="{G}" stroke-width="26" opacity=".7" filter="url(#b)"/>'
    s+=f'<path d="{p}" fill="{"url(#g)" if on else "#2C0A18"}" fill-opacity="{1 if on else .9}" stroke="{G if on else M}" stroke-width="{8 if on else 3}" stroke-linejoin="round"/>'
    z=112 if on else 50
    if on: s+=T(l+75,m+6,z,'第一夜','#1B0C13')
    s+=T(l+(70 if on else 56),m,z,f'第{"一二三四五"[i]}夜',C if on else L)
    if on: s+=f'<rect x="{r-438:.1f}" y="{m-48}" width="364" height="96" fill="#3A1021" stroke="{G}" stroke-width="3"/>'+T(r-402,m,34,'実績',G)+T(r-318,m,46,'★★★★',G,e='letter-spacing="6"')
    else: s+=T(r-62,m,40,'？？？',L,'end')
l=x(928)-W; s+=f'<rect x="{l:.1f}" y="928" width="260" height="92" fill="#3A1021" stroke="{G}" stroke-width="4"/>'+T(l+130,974,38,'タイトルへ',C,'middle')
# 針：文字盤の中心から第一夜の札の手前まで。咲夜の後ろを通る
ang=math.degrees(math.atan2(268-CY,x(268)-CX)); t=R-36
s+=f'<g transform="translate({CX} {CY}) rotate({ang:.2f})"><path d="M0 -9L{t-150} -9C{t-130} -44 {t-84} -34 {t-66} -10L{t} 0L{t-66} 10C{t-84} 34 {t-130} 44 {t-150} 9L0 9Z" fill="{C}" stroke="#3A1021" stroke-width="7" stroke-linejoin="round"/><circle cx="{t-112}" cy="0" r="11" fill="#6E2440"/></g>'
open('select-final.html','w').write(CSS+f'<div class="p"><img src="_sel-base.png"><svg width="2340" height="1080">{s}</svg><img src="_sel-sakuya.png"></div>')
