# 効果音の聞き比べ用。プログラムで作る（外の素材なし）。python3 mksound.py で wav と sound.html を作る
import math,random,struct,wave,json
SR=44100
def save(name,x,peak=0.9):
    m=max(1e-9,max(abs(v) for v in x)); x=[v*peak/m for v in x]
    w=wave.open(name,'w'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(b''.join(struct.pack('<h',int(max(-1,min(1,v))*32767)) for v in x)); w.close(); return x
def N(sec): return int(sec*SR)
def add(dst,src,at=0,g=1.0):
    i0=N(at)
    for i,v in enumerate(src):
        if i0+i<len(dst): dst[i0+i]+=v*g
    return dst
def ring(sec,parts):  # 減衰する正弦波の和 [(周波数, 大きさ, 減衰/秒)]
    return [sum(a*math.sin(2*math.pi*f*i/SR)*math.exp(-d*i/SR) for f,a,d in parts) for i in range(N(sec))]
def sweep(sec,f0,f1,fall,a,d):  # 音程が下がる胴鳴り（太鼓の「ドッ」）
    out=[];ph=0
    for i in range(N(sec)):
        t=i/SR; f=f1+(f0-f1)*math.exp(-fall*t); ph+=2*math.pi*f/SR; out.append(a*math.sin(ph)*math.exp(-d*t))
    return out
def noise(sec,seed,d,lo=None,hi=None,q=1.0):  # 帯域を絞った雑音のはじけ
    r=random.Random(seed); x=[r.uniform(-1,1)*math.exp(-d*i/SR) for i in range(N(sec))]
    if lo: x=bp(x,lo,q)
    if hi: x=hp(x,hi)
    return x
def bp(x,f,q):
    w=2*math.pi*f/SR; al=math.sin(w)/(2*q); b0,b2=al,-al; a0,a1,a2=1+al,-2*math.cos(w),1-al
    y=[];x1=x2=y1=y2=0
    for v in x:
        o=(b0*v+b2*x2-a1*y1-a2*y2)/a0; x2,x1=x1,v; y2,y1=y1,o; y.append(o)
    return y
def hp(x,f):
    k=math.exp(-2*math.pi*f/SR); y=[];p=0;q=0
    for v in x: q=k*(q+v-p); p=v; y.append(q)
    return y
def mix(*parts):
    n=max(len(p) for p in parts); out=[0.0]*n
    for p in parts: add(out,p)
    return out
# ---- 今の音（比べる基準） ----
def now_dial(): return [math.sin(2*math.pi*1250*i/SR)*(1-i/N(.07))**2 for i in range(N(.07))]
def now_tap():
    r=random.Random(42); return [r.uniform(-1,1)*.55*math.exp(-300*i/SR)+math.sin(2*math.pi*1700*i/SR)*.45*math.exp(-70*i/SR) for i in range(N(.075))]
def now_perfect():
    return [ (math.sin(p)+.3*math.sin(2*p)+.15*math.sin(3*p))/1.45*math.exp(-38*i/SR) for i in range(N(.125)) for p in [2*math.pi*2800*i/SR]]
# ---- 針の「カチッ」候補 ----
def dial_a():  # 柱時計：ふたつの爪が噛む「ゴト、ッ」。木の胴と低い鳴り
    one=lambda s:mix(noise(.03,s,260,2600,2.0),ring(.32,[(180,.9,18),(265,.5,26),(410,.35,40),(1180,.25,70)]))
    return add(one(1),one(2),.022,.55)
def dial_b():  # 大きな歯車の金属音「ガチン」。低い打撃に、鉄の余韻
    return mix(sweep(.25,160,95,40,1.0,22),noise(.02,3,350,3800,1.5),
               ring(.45,[(523,.45,14),(1371,.3,20),(2647,.18,30),(4120,.08,45)]))
def dial_c():  # 古い機械の「ゴチッ」。重い沈み込みに、短いカタカタ
    x=mix(sweep(.3,120,58,30,1.1,16),ring(.18,[(880,.35,45),(1760,.18,60)]))
    for k,at in enumerate((0,.007,.016)): add(x,noise(.012,10+k,600,3000,2.5),at,.7-.2*k)
    return x
# ---- 叩いた音の候補（瀟洒 = タップ、完璧 = タップ＋上乗せ） ----
def tap_a():  # 「タンッ」締まった太鼓。低い胴にはじける皮の音
    return mix(sweep(.16,300,150,45,1.0,30),noise(.05,21,90,hi=1800),noise(.01,22,700,5000,1.2))
def tap_b():  # 「カンッ」ナイフと銀食器。明るい金属の打音（咲夜らしさ）
    return mix(noise(.008,31,900,6000,1.0),ring(.12,[(2210,.6,48),(3870,.35,62),(5690,.2,80)]),sweep(.08,260,180,60,.6,55))
def tap_c():  # 「コッ」木の拍子木。丸くて耳が疲れにくい
    return mix(ring(.09,[(940,1.0,55),(2380,.4,80)]),noise(.006,41,1200,4000,1.5),sweep(.07,220,170,50,.35,60))
def shine(base):  # 完璧の上乗せ：懐中時計の「チン」。高く澄んで少し残る
    return mix(base,[v*.55 for v in ring(.32,[(3136,.7,11),(6272,.18,16),(4704,.12,22)])])
out={}
def put(key,label,x): save(key+'.wav',x); out[key]=label
put('dial-now','今：針の「ピッ」',now_dial())
put('dial-a','A 柱時計「ゴト、ッ」',dial_a()); put('dial-b','B 大きな歯車「ガチン」',dial_b()); put('dial-c','C 古い機械「ゴチッ」',dial_c())
taps={'now':('今',now_tap(),mix(now_tap(),now_perfect())),'a':('A 太鼓「タンッ」',tap_a(),shine(tap_a())),
      'b':('B 銀食器「カンッ」',tap_b(),shine(tap_b())),'c':('C 拍子木「コッ」',tap_c(),shine(tap_c()))}
for k,(label,t,p) in taps.items():
    put('tap-'+k,label+'（瀟洒）',t); put('perfect-'+k,label+'（完璧）',p)
# 曲に重ねる：第一夜の 33 拍目から 16 秒、譜面の印の拍で、交互に瀟洒・完璧
music=wave.open('../../../Assets/Rhythm/Music/sakuya-theme-game.wav'); ch=music.getnchannels()
chart=json.load(open('../../../Assets/Rhythm/Charts/sakuya-theme-game.json')); bpm=chart['tempos'][0]['bpm']; off=chart['offsetSeconds']
start=off+31*60/bpm; length=16
music.setpos(int(start*SR)); raw=music.readframes(N(length))
song=[sum(struct.unpack_from('<'+'h'*ch,raw,i*2*ch))/ch/32768 for i in range(len(raw)//(2*ch))]
beats=sorted({e['beat'] for e in chart['events'] if off+e['beat']*60/bpm-start<length-0.5 and e['beat']>=31})
for k,(label,t,p) in taps.items():
    m=list(song); peak=max(abs(v) for v in t)
    for j,b in enumerate(beats): add(m,p if j%2 else t,off+b*60/bpm-start,0.75*0.9/max(abs(v) for v in (p if j%2 else t)))
    save('song-'+k+'.wav',m,0.95); out['song-'+k]=label+'を曲に重ねたもの'
rows=''.join(f'<tr><td>{v}</td><td><audio controls preload="auto" src="{k}.wav"></audio></td></tr>' for k,v in out.items())
open('sound.html','w').write('<meta charset="utf-8"><title>効果音の聞き比べ</title><body style="background:#1B0C13;color:#FFF1CF;font:18px sans-serif;padding:24px"><h2 style="color:#E9C46A">効果音の聞き比べ</h2><p>完璧は、瀟洒の音に懐中時計の「チン」を重ねたもの。曲の版は、譜面の印の拍で瀟洒と完璧を交互に鳴らしている。</p><table cellpadding="8">'+rows+'</table>')
print(len(out),'files', len(beats),'taps in song')
