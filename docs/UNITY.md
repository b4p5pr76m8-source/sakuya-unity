# Unity 版の作り方（2.5D）v0.2

遊びのルール・数値・判定は `docs/SPEC.md`（ブラウザ版 `proto/one-stroke` の仕様）のとおり。この文書は「Unity でどう作るか」と「3D でどう見せるか」だけを決める。SPEC の「2. 技術構成」「3. の画面対策」「10. の描画の細部（canvas・WebAudio・Google Fonts）」「11. の GitHub Pages」はこの文書で置き換える。

**移植（タスク 1〜6）の次は `docs/SLICE.md`（縦切り）を作る。** この文書と食い違う所は SLICE.md を優先する（カメラの動き、機嫌の見せ方、懐中時計など）。

## 1. 方針

- **ロジックは画面の座標のまま**：ゲームの状態・判定・テストは、今と同じ仮想座標 360×640（左上が原点、y は下向き）で動く。一筆書きの「線から 28px 以内」、皿の放物線、当たり判定はすべてこの座標で計算する。
- **見せ方だけ 3D**：カメラは固定（線を引ける間は必ず基準の位置。入力を受けない間だけ小さく動かしてよい。`docs/SLICE.md` 3.）。仮想座標の点を、カメラから見てその点に重なる 3D の位置に置く（下の「2. 座標の対応」）。カメラが動かないので、画面の上での見え方とロジックの判定はずれない。
- **キャラはイラストの板**：お嬢様、妖精メイド、来客、咲夜さん、皿、料理は、今の PNG を貼った板（常にカメラを向く Quad）。3D モデルが用意できたら、板を 1 体ずつモデルに差し替えられるように、表示を `CharacterView` 1 か所にまとめる。板は止め絵のまま置かず、呼吸・跳ね・傾き・伸び縮みなどの動きをコードで付ける（`docs/SLICE.md`）。
- **部屋は 3D**：晩餐室（壁、窓、カーテン、棚、テーブル、椅子、燭台、シャンデリア、絨毯）を 3D で置き、ろうそくの光と影を付ける。段階的に作る（「5. 部屋の作り方」）。
- **画面まわりは 2D の UI**：HUD、操作盤、懐中時計、ヒント、カットイン、判定の札、タイトル、リザルトは uGUI で、今の UI 画像をそのまま使う。

## 2. 座標の対応

| 項目 | 決まり |
| --- | --- |
| 画面 | 縦固定 9:16。ロジックの 360×640 を画面いっぱいに等倍率で収め、余白は黒帯（カメラの Viewport Rect で調整） |
| カメラ | 透視（Perspective）。位置・向き・画角は `RoomCameraRig` の値で固定。初期値は、今の背景 `room.jpg` と同じ構図（正面から、テーブルの奥に椅子）になるように合わせる |
| 仮想座標 → 3D | `ViewSpace.ToWorld(x, y, depth)`：仮想座標の点を画面上の点に直し、カメラからその点を通る線上で、カメラから `depth` メートルの位置を返す |
| 奥行き（depth） | 物ごとに `Config` で決める：お嬢様は椅子の位置、妖精メイドは通路、飛んでいる皿は手前の「皿の面」、棚の皿は棚の面、カーテンは窓の面 |
| 大きさ | 板の大きさは、その奥行きで画面上の大きさが SPEC の px と同じになるように計算する（`ViewSpace.PixelsToMeters(px, depth)`） |
| 入力 | Input System のポインター（タッチとマウス）を、黒帯を除いた仮想座標に直してからロジックへ渡す。マルチタッチは最初の 1 本だけ |

- 画面のどこを触れば何が起きるかは、ブラウザ版とまったく同じになる。
- 3D の物（棚、窓、テーブル）は、ロジックが使う座標（棚のスロット、カーテンの範囲、床 y 500 など）に合う位置に置く。合わせるときは `Tools/Sakuya/Show Logic Overlay`（ロジックの当たり判定の枠を画面に重ねて出すデバッグ表示）を使う。

## 3. 時間を止めた見た目（3D ならではの所）

- 止めた瞬間に、URP の Volume（Color Adjustments の彩度 −100、明るさ −0.3、Vignette を青み）を 0.3 秒でかける。カットインの抜けに合わせる時期は SPEC 5.5 のとおり。
- **色を残す物**（飛んでいる皿、開きかけのカーテン、駆け抜ける咲夜さん、線）は `Fixable` レイヤーに置き、ポストエフェクトをかけない重ねのカメラ（Overlay Camera）で描く。
- 止まっている間は、ろうそくの炎・パーティクル・揺れるカーテンの布・アニメーションもすべて止める（`ITimeScaled` を付けた部品に、ロジックの `timeScale` を毎フレーム渡す）。部屋全体が凍る感じを出す。
- 線は 3D 空間の「皿の面」に `LineRenderer` で描く（金 #f6dc8e、太さは画面上で 4px）。
- Unity の `Time.timeScale` は使わない（常に 1）。止まり方はすべて `GameState` が決める。

## 4. フォルダ構成

```
Assets/
  Art/
    Characters/   remilia-*.png, fairy-*.png, sakuya-*.png, meiling-*.png, flandre-fly.png, marisa-*.png, reimu.png, aya-*.png
    Props/        plate.png, plate-broken.png, food-*.png, teapot.png, teacup.png, candelabra.png, chandelier*.png, curtain.png, ofuda.png
    UI/           ui-*.png, watch.png, cutin-band.jpg, title.jpg, dawn.jpg
    Room/         room.jpg（第1段階の背景）と 3D の部屋の素材
  Audio/          stop-tick.wav
  Fonts/          ShipporiMinchoB1-ExtraBold.ttf, ZenKakuGothicNew-Bold.ttf と TextMeshPro のフォントアセット
  Rendering/      URP の設定、TimeStop の Volume
  Scenes/Main.unity
  Scripts/
    Game/         Sakuya.Game.asmdef（noEngineReferences）。ブラウザ版 src/game/ と src/input/gestures.ts を移したもの
      Config.cs, GameState.cs, Simulation.cs（update.ts）, TimeControl.cs, Wind.cs, Stroke.cs, Schedule.cs,
      Scoring.cs, Maids.cs, Night.cs, Reimu.cs, Remilia.cs, Lines.cs, Screens.cs, SeededRandom.cs, Gestures.cs,
      Troubles/Dish.cs, Troubles/Sun.cs, Troubles/Chandelier.cs, Troubles/Marisa.cs
    Unity/        Sakuya.Unity.asmdef
      Bootstrap.cs        起動、組み立て、固定ステップのループ
      PointerInput.cs     Input System → 仮想座標 → Gestures
      ViewSpace.cs, RoomCameraRig.cs
      Views/              RoomView, CharacterView（板）, DishView, CurtainView, VisitorViews, StrokeView, DashView
      UI/                 HudView, ControlPanelView, ClockView, CutinView, JudgeView, TitleScreen, ResultScreen
      Fx/                 TimeStopFx（Volume と Fixable）, ITimeScaled, FeedbackFx（手応えの演出）
      Audio/              SoundSynth（WebAudio の合成音を AudioClip.Create で作る）, SoundPlayer
    Editor/       Sakuya.Editor.asmdef
      SetupSceneMenu.cs, ArtImportSettings.cs, LogicOverlay.cs
  Tests/EditMode/ Sakuya.Tests.asmdef（Sakuya.Game だけ参照。NUnit）
logic-tests/      LogicTests.csproj（Assets/Scripts/Game と Assets/Tests/EditMode の .cs をリンク。net8.0 + NUnit）
docs/SPEC.md      ブラウザ版の仕様（コピー）
docs/UNITY.md     この文書
```

- シーンは `Main.unity` 1 つ。中身はカメラ 2 台（Base と Overlay）、Volume、EventSystem、`Bootstrap` だけで、残りは起動時にコードで組み立てる。
- 表示側（`Scripts/Unity/`）は `GameState` を読むだけ。演出のきっかけ（割れた、判定が出た、止めた等）は、ブラウザ版の effects.ts がしている「前後の状態の差を見る」方法をそのまま使う。

## 5. 部屋の作り方（段階）

| 段階 | 部屋 | キャラ |
| --- | --- | --- |
| 1. 移植 | `room.jpg` を奥の壁の位置に大きな板で置く（見た目はブラウザ版と同じ） | 板 |
| 2. 3D の部屋（縦切り S1） | ProBuilder（Unity の無料パッケージ）で壁・窓・棚・テーブル・椅子を箱から作り、`room.jpg` から切り出した模様や単色の質感を貼る。ろうそくの点光源、影、窓の外の月明かり | 板 |
| 3. 仕上げ | 必要ならアセットストアの洋館の家具を買って置き換える（利用条件を `docs/CREDITS.md` に書く） | 板。モデルができたキャラから差し替え |

- 3D モデルの当てはまだない。キャラのモデルを作るなら VRoid Studio（無料）で自作するのが手軽。他人が作った東方キャラのモデルは、作者の利用条件で使ってよいか確かめてから使う。
- どの段階でも「原作の素材を使わない」「二次創作である旨を出す」は守る。

## 6. 文字と音

- 文字は TextMeshPro。書体は SPEC 10. と同じ Shippori Mincho B1（800）と Zen Kaku Gothic New（700）の ttf を入れる（どちらも SIL Open Font License。`docs/CREDITS.md` に書く）。金の文字は TextMeshPro のマテリアル（グラデーション、アウトライン、影）で作る。
- 合成の効果音（SPEC 10.「効果音」の表）は、`SoundSynth` が起動時に同じ周波数・長さ・波形で `AudioClip.Create` して作る。時を止めている間の時計の音は `stop-tick.wav` をループ。

## 7. 対象と画面

- スマホ縦画面（iOS / Android）。確認はエディタの Game ビュー（1080×1920）と実機。60fps、スリープしない。
- ブラウザで遊べる版が要るなら Unity の Web ビルドも出せる（スマホのブラウザでは重くなりやすいので、出すかは後で決める）。
- アプリとして配るときは無料（広告と広告を消す課金は可）。Steam で出すなら有料も可。（東方Projectの二次創作ガイドライン）

## 8. 完成条件（移植の段階 1 まで）

- [ ] ブラウザ版のテスト 289 件に当たる C# のテストが、`dotnet test logic-tests` と Unity の EditMode の両方で通る
- [ ] `Sakuya.Game` が UnityEngine を参照していない
- [ ] 同じシード・同じ入力で、ブラウザ版と同じ夜になる（出現、得点、結果）
- [ ] エディタと実機の縦画面で、1 夜が最後まで遊べ、リザルトが出る
- [ ] 時を止めると、色を残す物以外が灰色になり、ろうそくの炎も止まる
