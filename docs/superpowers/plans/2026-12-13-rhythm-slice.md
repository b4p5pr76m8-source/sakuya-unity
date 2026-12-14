# 縦切り「前菜の 1 曲」実装計画

> **For agentic workers:** この計画は `codex-dev` の流れで進める。Claude が各タスクの指示文（自己完結した task.md）を書いて Codex に渡し、Claude が差分とテストを確かめる。直しの往復は 2 回まで。コミットは齋藤さんの承認のあと。Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 横長の晩餐室で、第 1 章の 1 曲目「咲夜のテーマ」（AI で作った本物の曲）に合わせて妖精メイドの皿（タップ）とチルノ（ホールド）の印を叩き、フィーバーの時止めまで遊べる 1 曲を、Mac とスマホで動かす。

**Architecture:** 遊びのロジックは新しい純粋な C# のアセンブリ `Sakuya.Rhythm`（UnityEngine を使わない）に置き、`dotnet test` で確かめる。Unity 側（`Sakuya.Unity` に新しいフォルダ `Rhythm/`）は、音の時刻（`AudioSettings.dspTime`）から曲の時刻を作ってロジックに渡し、返ってきた状態を描くだけにする。今の遊び（`Sakuya.Game` と `Main.unity`）は、このブランチでは触らずに残す（片付けは縦切りのあと）。

**Tech Stack:** Unity 6000.7 / URP / Input System / TextMeshPro、C# 9、NUnit 3.6（`logic-tests`）。

**Spec:** `docs/superpowers/specs/2026-12-13-rhythm-rebuild-design.md`（見た目の決まりの一部は `docs/superpowers/specs/2026-12-13-design-unification-design.md`）。タスク 1 で書く `docs/RHYTHM-SPEC.md` が、以降のタスクの正になる。

## Global Constraints

- ブランチ `rhythm/rebuild`（`main` から切る）。
- 画面は横長 16:9、論理画面 1920×1080、原点は左上、y は下向き。16:9 より横長の画面では、左右に背景を伸ばし、論理画面は中央に置く。
- 判定：完璧 ±0.07 秒、瀟洒 ±0.15 秒、ミス ±0.25 秒以内（実時間）。空打ちに罰はない。
- 印は判定の時刻の 4 拍前に現れ、なめらかに縮み、判定の時刻に的の輪に重なる。判定の時刻は拍か半拍の上。
- フィーバー：譜面で決めた見せ場（`fevers`）でだけ起きる。印は時止めで後ろにずれない。細かいきまりは `docs/RHYTHM-SPEC.md` の 7 章。BGM は止めずにこもった音にする。
- 操作：タッチは同時に 2 本以上。PC はマウスでクリック、またはマウスで狙って Z・X。
- 純粋な C# のロジックは `noEngineReferences: true`、`#nullable enable`、C# 9 まで。数値は設定（`RhythmConfig`）に置く。乱数を使うならシード付き。
- `.unity` `.prefab` `.asset` `.mat` `.meta` `ProjectSettings/` を手で書き換えない。シーンと設定は `Tools/Sakuya/...` のメニューで作る。
- 原作の画像・音楽・テキストを使わない。
- 終わりの条件：`dotnet test logic-tests --no-restore` が通る（Claude が走らせる）。Unity のコンパイルエラー 0。

## Review Focus

1. **音と判定のずれ**：同じタイミングで叩いても端末で判定が変わる → ずれの補正（ミリ秒）で直せること。タスク 4 で、補正を入れると判定の時刻がその分ずれるテスト。
2. **フレームが重いときの判定**：1 フレームが長くても（例 100ms）、叩いた時刻は押した瞬間の曲の時刻で判定する。タスク 2 で「入力に時刻を持たせ、`Step` が遅れて呼ばれても入力の時刻で判定する」テスト。
3. **アプリが裏に回る・一時停止**：曲が止まったら曲の時刻も止まり、戻ったときに印がずれない。タスク 4 で、一時停止中は曲の時刻が進まないこと（`SongClock` のテスト）。
4. **同じ印への二重の当たり**：指 2 本が同じ印をほぼ同時に押しても、判定は 1 回だけ。タスク 2 のテスト。
5. **ホールド中に別の指で別の印**：ホールドが切れず、別の印も叩ける。タスク 2 のテスト。

---

### Task 1: 縦切りの仕様書と、AGENTS.md の書き直し案（Claude が書く。コードなし）

**Files:**
- Create: `docs/RHYTHM-SPEC.md`（縦切りの分の遊びの仕様。数値の表、座標、譜面の形、画面の流れ）
- Modify: `AGENTS.md`（`rhythm/rebuild` では `docs/RHYTHM-SPEC.md` が正。「ブラウザ版を移す」の決まりを外す。残す決まりはそのまま）

- [ ] **Step 1:** `rhythm/rebuild` ブランチを切る（`git switch -c rhythm/rebuild`）。
- [ ] **Step 2:** `docs/RHYTHM-SPEC.md` を書く。中身は下の「仕様の初期値」を表にしたもの＋画面の流れ（タイトル → 曲 → 結果）。
- [ ] **Step 3:** `AGENTS.md` の書き直し案を書く。
- [ ] **Step 4:** 齋藤さんに 2 つを確認してもらう。OK なら 2 つをパス指定でコミット。

**仕様の初期値（RHYTHM-SPEC.md に入れる。遊んで調整する）**

| 名前 | 値 |
|---|---|
| 曲 | `Assets/Rhythm/Music/sakuya-theme.wav`（咲夜のテーマ、44.1kHz ステレオ、169.75 秒）。**146 BPM でテンポは一定、1 拍目は 0.403 秒**（Claude が波形から測った。全体でずれ 3ms 以内）。拍子 4/4、全部で約 412 拍 |
| 曲の区間（コース） | 音の大きさから見た仮の区切り。齋藤さんの耳で確かめて直す：前菜 0〜127 拍（静かに始まる）、スープ 128〜223 拍、メイン 224〜399 拍（224 と 288 の手前に短い休み）、デザート 400 拍〜終わり |
| 印の的の半径 / 当たりの半径 / 接近の輪の最大半径 | 72 / 130 / 270 px |
| 皿のトラブル | 妖精メイドが判定の 6 拍前に画面の端から歩いて入り、2 拍前につまずいて皿が飛ぶ。皿は放物線で、判定の時刻に印の位置に来る。成功で皿は上へ飛んで消える。外すと床（y 960）に落ちて割れる：ごきげん −8 |
| チルノのトラブル | 判定の 4 拍前に、左の窓（中心 (175, 460)）の**外**にチルノが飛んできて、窓ガラスを凍らせ始める（窓の格子とガラスの手前の色で、外にいるとわかるように描く）。印は窓わきのカーテンのタッセル（中心 (344, 735)）にホールド。判定の時刻から 2 拍押し続けるとカーテンが閉じて追い返す。外すとガラスが白く凍る：ごきげん −25 |
| 印が出てよい範囲 | x 300〜1620、y 250〜800（皿）。お嬢様のテーブル（中心 (960, 640)）の上には置かない |
| ごきげん | 開始 100、0 で曲は失敗 |
| 得点 | 完璧 300、瀟洒 200、フィーバーのボーナスの印 50 × 判定の倍率（完璧 3、瀟洒 2） |
| 評価 | 正確さ ＝（完璧 × 1 ＋ 瀟洒 × 0.6）÷ 印の数。S ≥ 0.95、A ≥ 0.85、B ≥ 0.70、それ未満 C。失敗は評価なし |
| フィーバーの懐中時計の印 | 中心 (960, 480)、的の半径 110 |
| ボーナスの印 | フィーバー中に 1 拍ごとに 1 つ、範囲内のシード付き乱数の位置、接近 2 拍 |
| ずれの補正 | 既定 0 ms、−200〜+200 ms、10 ms 刻み |

---

### Task 2: 純粋な C# の芯（譜面・拍・判定・印・曲の進行）

**Files:**
- Create: `Assets/Scripts/Rhythm/Sakuya.Rhythm.asmdef`（`noEngineReferences: true`）
- Create: `Assets/Scripts/Rhythm/RhythmConfig.cs`、`ChartData.cs`、`BeatMath.cs`、`Judge.cs`、`Notes.cs`、`RhythmSession.cs`、`RhythmInput.cs`
- Create: `Assets/Tests/Rhythm/Sakuya.Rhythm.Tests.asmdef`、`Assets/Tests/Rhythm/*.cs`
- Modify: `logic-tests/LogicTests.csproj`（`Assets/Scripts/Rhythm/**` と `Assets/Tests/Rhythm/**` を足す）

**Interfaces:**
- Produces:
  - `[Serializable] class ChartData { TempoPoint[] tempos; double offsetSeconds; int introBeats; int lengthBeats; ChartEvent[] events; }`、`[Serializable] class TempoPoint { double beat; double bpm; }`（テンポの表。拍と秒の変換はこの表で区切りごとに足し合わせる。縦切りは 1 行だけでも、2 行以上で正しく変換できることをテストする）、`[Serializable] class ChartEvent { double beat; string kind; /* "dish" | "cirno" */ double x; double y; }`（Unity の `JsonUtility` で読めるよう、公開のフィールドにする）
  - `static class BeatMath { double BeatSeconds(double bpm); double BeatToSeconds(ChartData c, double beat); double SecondsToBeat(ChartData c, double seconds); }`
  - `enum Judgement { Perfect, Good, Miss }`、`static class Judge { Judgement? Of(double deltaSeconds); }`（範囲外は null）
  - `enum NoteKind { Tap, Hold, Watch, Bonus }`、`enum NoteStatus { Pending, Holding, Hit, Missed }`、`sealed class Note { int Id; NoteKind Kind; double X, Y; double CloseTime; double HoldSeconds; NoteStatus Status; Judgement? Result; int TroubleId; }`
  - `sealed class Trouble { int Id; string Kind; double StartTime; double CloseTime; TroubleState State; }`（皿の軌道、妖精メイドの歩き・つまずき、チルノの位置・窓の凍り具合・カーテンの進みは、時刻を渡すと位置や進みを返す関数で持つ：`PlateAt(double t) -> (double x, double y)`、`FairyAt(double t) -> (double x, string pose)`、`CurtainProgress(double t) -> double`）
  - `readonly struct PointerEvent { int PointerId; PointerPhase Phase; double X, Y; double Time; }`（`Time` は曲の時刻。`PointerPhase { Down, Up }`）
  - `sealed class RhythmSession { RhythmSession(ChartData chart, int seed); void Step(double playTime, IReadOnlyList<PointerEvent> inputs); IReadOnlyList<Note> Notes; IReadOnlyList<Trouble> Troubles; int Score; int Combo; int MaxCombo; int Mood; bool Failed; bool Finished; IReadOnlyList<JudgeEvent> TakeEvents(); }`（`JudgeEvent { int NoteId; Judgement Result; double X, Y; }`。描く側が判定の文字とはじける輪を出すのに使う）

- [ ] **Step 1: 失敗するテストを書く**（`Assets/Tests/Rhythm/`）
  - `BeatMath_120bpm_beat8_is_4seconds_plus_offset`
  - `BeatMath_tempo_change_120_to_240_at_beat8_beat12_is_5seconds_plus_offset`（8 拍目まで 120、そこから 240 なら 12 拍目は 4＋1＝5 秒。秒→拍に戻しても 12 になる）
  - `Judge_boundaries`：0.07 → Perfect、0.0701 → Good、0.15 → Good、0.25 → Miss、0.2501 → null（早い・遅い両方）
  - `Dish_note_close_time_is_on_beat_and_plate_reaches_note_position`：`PlateAt(CloseTime)` が印の (x, y) と 1px 以内
  - `Tap_hit_resolves_plate_and_adds_combo`／`Missed_tap_breaks_plate_and_reduces_mood_by_8`
  - `Input_time_is_used_even_if_step_is_late`：Down の Time が CloseTime ちょうど、`Step` を CloseTime + 0.1 で呼んでも Perfect
  - `Two_pointers_on_same_note_judge_once`
  - `Hold_released_early_is_miss_and_mood_minus_25`／`Hold_kept_2_beats_closes_curtain`
  - `Hold_survives_tap_with_other_pointer`
  - `Empty_tap_has_no_penalty`
  - `Mood_zero_fails_song`
- [ ] **Step 2:** `dotnet test logic-tests --no-restore` で失敗を確かめる。
- [ ] **Step 3:** 上の Interfaces を実装する。数値はすべて `RhythmConfig`（タスク 1 の表の値）。
- [ ] **Step 4:** `dotnet test logic-tests --no-restore` が全部通る（今の遊びのテストも含む）。
- [ ] **Step 5:** コミット（承認後）。

---

### Task 3: フィーバー（譜面で決めた見せ場の時止め）と評価

**Files:**
- Modify: `ChartData.cs`（`FeverSection[] fevers`、`kind` に `"bonus"`）、`Notes.cs`（`NoteStatus.Removed`）、`RhythmConfig.cs`、`RhythmSession.cs`
- Create: `Assets/Scripts/Rhythm/Rank.cs`
- Test: `Assets/Tests/Rhythm/FeverTests.cs`

**Interfaces:**
- Consumes: タスク 2 の `RhythmSession`、`Note`、`Trouble`、`BeatMath`、`Judge`。
- Produces:
  - `[Serializable] class FeverSection { public double beat; }`、`ChartData.fevers`（既定は空の配列）
  - `RhythmSession.ChargeStreak`（0〜N、既定 6）、`HasTimeStopRight`（N 連続で取得、ミスでは消えず時止めで消費）、`bool IsFrozen(double songTime)`、`double WorldTime(double songTime)`（止まっている間は止まった瞬間の時刻を返し、それ以外は曲の時刻をそのまま返す。描く側がトラブルの動きに使う）、`FeverSection? ActiveFeverAt(double songTime)`
  - `double Accuracy`、`enum Rank { S, A, B, C }`、`Rank? FinalRank`（失敗なら null）

- [ ] **Step 1: 失敗するテストを書く**（名前と中身はタスク 3 の指示文）
- [ ] **Step 2:** 失敗を確かめる。
- [ ] **Step 3:** 実装する。
- [ ] **Step 4:** `dotnet test logic-tests --no-restore` が全部通る。
- [ ] **Step 5:** コミット（承認後）。

---

### Task 4: Unity で遊べる最小の画面（音の時計・入力・印・HUD）

**Files:**
- Create: `Assets/Scripts/Unity/Rhythm/SongClock.cs`、`RhythmAudio.cs`、`PointerSource.cs`、`RhythmBootstrap.cs`、`NoteView.cs`、`RhythmHud.cs`、`RhythmUnityConfig.cs`
- Create: `Assets/Scripts/Editor/SetupRhythmSceneMenu.cs`（`Tools/Sakuya/Setup Rhythm Scene` → `Assets/Scenes/Rhythm.unity` を作る）
- Create: `Assets/Rhythm/Charts/sakuya-theme.json`（曲の頭から終わりまで。皿とチルノだけを使い、前菜は 2 拍に 1 つくらい、メインは 1 拍に 1 つくらいに密度を上げる。チルノは区間の変わり目のあたりに 1 回ずつ。曲の休みの部分は印を置かない）
- Create: `Assets/Art/Rhythm/hall-background.png`（`ArtReview/reference/hall-background.png` のコピー）
- Modify: `Assets/Scripts/Editor/PlayerSettingsMenu.cs`（横向き：`LandscapeLeft`、自動回転は左右の横向きだけ）、`Assets/Scripts/Unity/Sakuya.Unity.asmdef`（`Sakuya.Rhythm` を参照に足す）
- Test: `Assets/Tests/Rhythm/SongClockTests.cs`（`SongClock` の計算部分だけを純粋な関数にして、ここで確かめる）

**Interfaces:**
- Consumes: タスク 2・3 の `RhythmSession`、`ChartData`、`PointerEvent`。
- Produces:
  - `static class SongTimeMath { double SongTime(double dspNow, double dspStart, double pausedTotal, double offsetMs); }`（純粋。`Sakuya.Rhythm` に置く）
  - `SongClock`（MonoBehaviour）：`AudioSettings.dspTime` から `SongTimeMath` で曲の時刻を作る。アプリが裏に回ったら止めて、戻ったら続きから。
  - `RhythmAudio`：`sakuya-theme.wav`（読み込みの設定は Decompress On Load、圧縮は PCM か Vorbis。設定はエディタのメニューのコードで変える）を `PlayScheduled` で、少し先の `dspTime` に予約して鳴らす。その予約の時刻を `SongClock` の開始にする。曲が終わったら結果へ。フィーバー中は `AudioLowPassFilter` でこもらせ、音量を少し下げ、1 拍ごとに秒針の音。
  - `PointerSource`：Input System のタッチ（複数）、マウス、Z・X（マウスの位置で Down/Up）を、論理画面 1920×1080 の座標と、押した瞬間の曲の時刻つきの `PointerEvent` にする。
  - 遠近のないカメラ（Orthographic）で論理画面 1920×1080 を映す。16:9 より横長なら左右に背景を伸ばす。
  - `NoteView`：的の輪、接近の輪、ホールドの進み、判定の文字、はじける輪。ずれの補正（`RhythmUnityConfig.OffsetMs`、`PlayerPrefs` に保存）を、結果の画面に −/＋ のボタンで変えられるようにする。
  - `RhythmHud`：「まる板」の UI で、ごきげんのバー、点数、コンボ、懐中時計の N 個のチャージ丸と権利。

- [ ] **Step 1: 失敗するテストを書く**：`SongTime_subtracts_offset_and_paused_time`（オフセット +50ms で曲の時刻が 0.05 秒遅れる）、`SongTime_does_not_advance_while_paused`。
- [ ] **Step 2:** 失敗を確かめる。
- [ ] **Step 3:** 実装する。キャラはまだ出さず、背景と印と HUD だけ。
- [ ] **Step 4:** `dotnet test logic-tests --no-restore` が通る。Claude が Unity でメニューを押してシーンを作り、Play で 1 曲通して、印が拍で閉じること、叩くと判定が出ることを画面で確かめる。
- [ ] **Step 5:** コミット（承認後）。

---

### Task 5: キャラと演出、結果の画面

**Files:**
- Create: `Assets/Scripts/Unity/Rhythm/TroubleView.cs`、`SakuyaFlashView.cs`、`FeverView.cs`、`ResultsView.cs`、`TitleView.cs`
- Modify: `RhythmBootstrap.cs`、`SetupRhythmSceneMenu.cs`

**Interfaces:**
- Consumes: タスク 2 の `Trouble.PlateAt` / `FairyAt` / `CurtainProgress`、`RhythmSession.TakeEvents()`、タスク 3 の `FeverActive`、タスク 4 のビュー。
- Produces: 画面の流れ タイトル（「はじめる」）→ 曲 → 結果（点数、完璧・瀟洒・ミスの数、最大コンボ、評価、ずれの補正、「もう一度」）。

- [ ] **Step 1:** 妖精メイド（今の `fairy-walk` `fairy-stumble` の絵とコマを仮に使う）、皿（`plate.png`）、チルノ（絵はまだないので、水色の丸に「チルノ」の札の仮の図形。窓の外側の層に置き、ガラスと格子の後ろに描く。窓の凍り具合は白い半透明の重ね）、カーテン、お嬢様（テーブルの席、`remilia-idle` など）を、ロジックの位置と時刻どおりに描く。
- [ ] **Step 2:** 成功の瞬間：その位置で 0.12 秒だけ画面の色を抜き（今の時止めの効果を短く使う）、咲夜さん（`sakuya-dash-*` の 1 枚）を一瞬出す。成功したトラブルの犯人に、今のお仕置きの絵を 1 秒出す。
- [ ] **Step 3:** フィーバー：1 拍のカットイン（`sakuya-cutin`）、止まった世界の画面効果（波紋、青みの白黒、塵）、懐中時計の印とボーナスの印。
- [ ] **Step 4:** タイトルと結果の画面。
- [ ] **Step 5:** `dotnet test logic-tests --no-restore` が通る。Claude が Unity で 1 曲通して画面写真を撮り、齋藤さんに見せる。
- [ ] **Step 6:** コミット（承認後）。

---

### Task 6: iPhone と Mac で遊ぶ（2026-12-14 にスマホ先行へ変更）

**Files:**
- Modify: `Assets/Scripts/Editor/MobileBuildMenu.cs`、`Assets/Scripts/Unity/PlayerSettingsConfig.cs`
- Create: Mac の書き出しのメニュー（`Tools/Sakuya/Build macOS`）、iOS の書き出しの後処理（Info.plist）

- [ ] **Step 1:** 書き出しのシーンを `Rhythm.unity` に、画面の向きを横に、iOS の対象を iPhone だけにする。フレームレートを 60 に固定する（iOS は何もしないと 30）。Info.plist に暗号化なし（`ITSAppUsesNonExemptEncryption = false`）を書く。Windows の書き出しは、Windows の部品が入っていないので Steam 版のときに回す。
- [ ] **Step 2:** Mac アプリを書き出して、齋藤さんが遊ぶ。
- [ ] **Step 3:** Xcode が入ったら iPhone 向けに書き出し、齋藤さんの iPhone で遊ぶ（無料の Apple ID で可）。ずれの補正の値、マナーモードで音が出るか、画面の切り欠きとの重なりを確かめる。
- [ ] **Step 4:** 遊んだ結果を `docs/RHYTHM-SPEC.md` の数値に反映し、次の段階を決める。

---

## リリースまでの段取り（iPhone 1.0）

1. 第 1 章の 2〜5 曲（齋藤さんが Mureka の商用プランで作る）と、その譜面・キャラ・新しい操作（連打、スライド、円スライド、触っちゃダメ）。曲ごとに、作る前に壁の洗い出しをする。
2. アプリのアイコン（文字なしの絵）、App Store のスクショ（iPhone 6.9 インチ）、説明文（東方Projectの二次創作であることを明記）。
3. Apple の開発者登録（個人、年 12,980 円）。バンドル ID を決めて App Store Connect に登録（**一度出したら変えられない**）。
4. 早めの審査：1 曲の版を TestFlight の外部テストに出し、審査の反応を見る。審査メモには、東方Project 二次創作ガイドラインの URL と、「曲はすべて開発者本人が Mureka の商用プランで作った。タイトルの曲（フラワリングナイトのアレンジ）など原作曲のアレンジがあるものは、そう明記する（咲夜のテーマは原曲を元にしていない新曲）」ことを書く。
5. TestFlight で友達に遊んでもらい、手触りを直す。
6. 年齢区分、データの申告（1.0 は集めるデータなし）、審査に出して公開。
