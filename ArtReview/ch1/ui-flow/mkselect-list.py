# 夜を選ぶ画面：題名をなくし、夜の札を縦に並べる案。_sel-base.png は実際のゲーム画面から左側を消したもの
G,M,C='#E9C46A','#7D5C33','#FFF1CF'
h=f'''<!DOCTYPE html><meta charset="utf-8"><style>@font-face{{font-family:K;src:url("../../../Assets/Fonts/KaiseiDecol-Bold.ttf")}}
*{{margin:0;box-sizing:border-box}}body{{width:2340px;height:1080px;position:relative;overflow:hidden;background:#1B0C13;font-family:K}}
div{{position:absolute;white-space:nowrap}}.r{{left:134px;display:flex;align-items:center;background:#2C0A18E6}}.r span{{position:absolute}}</style>
<img src="_sel-base.png" style="position:absolute;width:2340px;height:1080px">
<div style="left:134px;top:52px;font-size:60px;line-height:80px;color:{G}">第一章</div>
<div class="r" style="top:160px;width:940px;height:216px;border:8px solid {G};background:linear-gradient(90deg,#8A2A45,#4A1628);box-shadow:0 0 46px 12px #E9C46A99">
<span style="left:48px;font-size:112px;line-height:1;color:{C};text-shadow:5px 6px 0 #1B0C13">第一夜</span>
<div style="right:36px;top:50px;width:380px;height:100px;border:3px solid {G};background:#3A1021;display:flex;align-items:center;justify-content:center;gap:18px;color:{G}"><i style="font-style:normal;font-size:34px">実績</i><i style="font-style:normal;font-size:46px;letter-spacing:6px">★★★★</i></div></div>'''
for i,n in enumerate('二三四五'):
    h+=f'<div class="r" style="top:{402+i*124}px;width:940px;height:104px;border:3px solid {M}"><span style="left:53px;font-size:50px;line-height:1;color:#B08A5A">第{n}夜</span><span style="right:56px;font-size:40px;line-height:1;color:#B08A5A">？？？</span></div>'
h+=f'<div style="left:134px;top:928px;width:260px;height:92px;border:4px solid {G};background:#3A1021;color:{C};font-size:38px;line-height:84px;text-align:center">タイトルへ</div>'
open('select-list.html','w').write(h)
