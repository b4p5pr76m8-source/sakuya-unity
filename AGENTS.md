# AGENTS.md（Unity 版・音ゲーへの作り直しのブランチ `rhythm/rebuild`）

このリポジトリは東方Projectの二次創作ゲーム「時を止めろ！咲夜ちゃん！ 〜 紅魔館のドタバタ晩餐会 〜」の Unity 版です。
このブランチでは、遊びを横長の音ゲー（晩餐室のトラブルの場所に出る丸い印を、曲の拍に合わせてタップ・ホールドする）に作り直しています。

## 必ず守ること
- 遊びのルールと数値は `docs/RHYTHM-SPEC.md` が正。方針と理由は `docs/superpowers/specs/2026-12-13-rhythm-rebuild-design.md`。どちらにもない機能を足さない。迷ったら仕様を優先し、判断した点を作業報告に書く。
- 新しい遊びのロジックは `Assets/Scripts/Rhythm/`（asmdef `Sakuya.Rhythm`、`noEngineReferences: true`）に置く。**UnityEngine を使わない純粋な C#**。数値は `RhythmConfig` に置き、コードに直接書かない。乱数はシード付きのものだけ（`UnityEngine.Random`、`System.Random` の直接利用は禁止）。
- Unity 側（音の時計、入力、描画、UI）は `Assets/Scripts/Unity/Rhythm/` に置き、Unity 側の数値は `RhythmUnityConfig` に置く。ロジックに入れられる計算は、Unity 側に書かずロジックに置いてテストする。
- 曲の時刻は音の再生の時刻（`AudioSettings.dspTime`）から作る。`Time.time` やフレーム数で拍を数えない。
- 今の遊び（`Assets/Scripts/Game/`、`Assets/Scripts/Presentation/`、`Main.unity`）は、このブランチでは消さずに触らない。片付けは別の作業で行う。
- ロジックを変えたら `Assets/Tests/Rhythm/` のテストを追加・更新し、`dotnet test logic-tests --no-restore` が通ることを確かめてから終える（今の遊びのテストも通ったままにする）。
- `.unity` `.prefab` `.asset` `.mat` `.meta` `ProjectSettings/` を手で書き換えない。シーンや設定、絵や音の読み込みの設定が必要なときは、`Assets/Scripts/Editor/` にメニュー（`Tools/Sakuya/...`）を作り、人がそれを押して作る。
- 画面の文字はコードに直接書かず、翻訳できる表から引く。絵に文字を描き込まない。
- 原作ゲームの画像・音楽・テキストを使わない。曲は `Assets/Rhythm/Music/` の、この企画用に AI で作った曲だけを使う。絵は `Assets/Art/` のイラスト（この企画用に生成した二次創作の絵）と、`ArtReview/reference/hall-background.png` の背景を使う。
- C# は nullable 有効（`#nullable enable`）。C# 9 までの書き方にする（Unity のコンパイラに合わせる）。
- ネットにはつながらない前提で作業する。パッケージの追加が必要なら、追加せずに作業報告に書く。

## コマンド
- `dotnet test logic-tests --no-restore` ロジックのテスト（Unity を開かずに回せる）
- Unity でのテストとビルドは人（または Mac の Claude Code）が行う：
  `"/Applications/Unity/Hub/Editor/<版>/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml`
