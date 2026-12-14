import wave, array, sys, math
src, dst = sys.argv[1], sys.argv[2]
segs = [tuple(map(float, s.split(':'))) for s in sys.argv[3].split(',')]  # beats; -1 = end
OFF, BEAT, XF = 0.403, 60/146, 0.04
w = wave.open(src); sr = w.getframerate(); ch = w.getnchannels(); n = w.getnframes()
a = array.array('h', w.readframes(n)); w.close()
def fr(b, first=False):
    if b < 0: return n
    if first and b == 0: return 0
    return int(round((OFF + b*BEAT)*sr))
x = int(XF*sr); out = array.array('h')
for i,(s,e) in enumerate(segs):
    s0, e0 = fr(s, True), fr(e)
    seg = a[s0*ch:min(e0+ (x if i<len(segs)-1 else 0), n)*ch]
    if i == 0: out.extend(seg); continue
    # crossfade: last x frames of out with first x frames of seg
    L = len(out)//ch - x
    for k in range(x):
        g = k/x; go, gi = math.cos(g*math.pi/2), math.sin(g*math.pi/2)
        for c in range(ch):
            v = out[(L+k)*ch+c]*go + seg[k*ch+c]*gi
            out[(L+k)*ch+c] = max(-32768, min(32767, int(v)))
    out.extend(seg[x*ch:])
o = wave.open(dst,'wb'); o.setnchannels(ch); o.setsampwidth(2); o.setframerate(sr); o.writeframes(out.tobytes()); o.close()
print(dst, round(len(out)/ch/sr,1), 's')
