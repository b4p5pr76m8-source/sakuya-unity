# 美鈴のテーマを拍の頭で切ってつなぐ。使い方：python splice-meiling-theme-game.py 元.wav 出力.wav 0:120,148:200,224:308,324:332,496:-1
# numpy が要る。重ねる区間は拍の直前に置き、次の区間の頭の打音をぼかさない。
import sys, wave
import numpy as np
src, dst = sys.argv[1], sys.argv[2]
segs = [tuple(map(float, s.split(":"))) for s in sys.argv[3].split(",")]  # 拍。-1 は終わりまで
OFF, BEAT, XF, PRE = 0.119, 60 / 143, 0.03, 0.008
w = wave.open(src); sr, ch, n = w.getframerate(), w.getnchannels(), w.getnframes()
assert w.getsampwidth() == 2
a = np.frombuffer(w.readframes(n), "<i2").reshape(-1, ch).astype(float); w.close()
x = int(XF * sr)
def fr(b): return int(round((OFF + b * BEAT - PRE) * sr))
out = None
for i, (s, e) in enumerate(segs):
    s0 = 0 if s == 0 else fr(s) - x
    seg = a[s0:n if e < 0 else fr(e)].copy()
    if out is None: out = seg; continue
    g = np.linspace(0, np.pi / 2, x)[:, None]
    out[-x:] = out[-x:] * np.cos(g) + seg[:x] * np.sin(g)
    out = np.concatenate([out, seg[x:]])
o = wave.open(dst, "wb"); o.setnchannels(ch); o.setsampwidth(2); o.setframerate(sr)
o.writeframes(np.clip(np.round(out), -32768, 32767).astype("<i2").tobytes()); o.close()
print(dst, round(len(out) / sr, 2), "秒", round((len(out) / sr - OFF) / BEAT, 1), "拍")
