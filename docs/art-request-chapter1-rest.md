# 依頼：第1章の絵の残りを描く（絵だけ。コードは変えない）

## 前提
docs/art-request-chapter1.md の依頼の続き。背景と、お嬢様・妖精メイド・チルノ・大妖精・咲夜・美鈴・パチュリー・小悪魔・ルーミア・魔理沙はもう描いてある（ArtReview/ch1/）。今回は、まだ描いていないものだけを描く。描き終わったものは描き直さない、上書きしない。

「見本にする絵」「絵柄の決まり」「舞台の色」「共通のファイルの形」「キャラの特徴」「守ること」は docs/art-request-chapter1.md のとおり。ただし今回は**パーツ（parts/ と _parts-check.png）は作らない**。全身の絵と表情だけでよい。

できあがった ArtReview/ch1/chars/ の絵（とくに sakuya/pose-idle.png、remilia/pose-sit.png、cirno/pose-fly-blow.png）も、頭身と線の太さを合わせるための見本にしてよい。

## 描く順番
1. フラン（設定書はできている：ArtReview/ch1/chars/flandre/_settei.png。これに合わせる）
   - `pose-hang.png`（シャンデリアに両手でぶら下がる）、`pose-swing.png`（体を大きく振る）、`pose-giggle.png`（浮かんで笑う）
   - `faces.png`：無邪気な笑顔／わくわく／しょんぼり
2. 霊夢（ArtReview/ch1/chars/reimu/）
   - `_settei.png`、`pose-barge-in.png`、`pose-throw-ofuda.png`、`pose-sip-tea.png`
   - `faces.png`：むすっ／ジト目／満足げ
3. 小物（ArtReview/ch1/props/）：docs/art-request-chapter1.md の「12. 小物」の全部
4. お仕置きの絵（ArtReview/ch1/punish/）：「13. お仕置きの絵」の 9 枚
5. 咲夜のカットイン（ArtReview/ch1/cutin/）：「14.」の 2 枚
6. キービジュアル（ArtReview/ch1/keyvisual/）：「15.」の 2 枚
7. 確かめ用の一覧：「確かめ用の一覧」の 4 枚（_all-chars.png、_all-chars-small.png、_all-chars-stopped.png、_stage.png）。もう描いてあるキャラの絵も使って並べる。

## 気をつけること（前回の絵で起きたこと）
- 絵の端がまっすぐ切れないようにする。帽子・髪・羽・持ち物が 1024×1024 のキャンバスの中に全部収まり、白フチの外にも 16px 以上の余白を残す。
- 合成のときに横一直線の切れ目やずれを作らない。
- 羽や髪のまわりに点やゴミを残さない。顔に黒いシミを残さない。透明にした部分に色が残っていないか確かめる。
- ポーズは指示どおりにする（ぶら下がる・乗る・投げるなどの動きが、ひと目でわかるように）。

## 報告
ArtReview/ch1/_report.md に「11. 以降」として書き足す：描いたファイルの一覧（描けなかったものは「未」）、上の「気をつけること」を 1 つずつ守れたかの自己チェック、迷ったところ。
