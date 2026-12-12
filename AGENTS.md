# AGENTS.md（Unity 版）

このリポジトリは東方Projectの二次創作ゲーム「時を止めろ！咲夜ちゃん！ 〜 紅魔館のドタバタ晩餐会 〜」の Unity 版です。
ブラウザ版（`~/Documents/sakuya-prototype`、ブランチ `proto/one-stroke`）の遊びをそのまま移し、見た目を 2.5D（部屋は 3D、キャラはイラストの板）にします。

## 必ず守ること
- 遊びのルールと数値は `docs/SPEC.md`（ブラウザ版からコピーしたもの）が正。Unity での作り方は `docs/UNITY.md` が正。両方にない機能を足さない。迷ったら仕様を優先し、判断した点を作業報告に書く。
- 数値は `Assets/Scripts/Game/Config.cs` に置く。コードに直接書かない。
- `Assets/Scripts/Game/` は **UnityEngine を使わない純粋な C#**。asmdef `Sakuya.Game` は `noEngineReferences: true`。乱数はシード付きの `SeededRandom` を `GameState` 経由で使う（`UnityEngine.Random`、`System.Random` の直接利用は禁止）。
- ゲームロジックは **ブラウザ版の TypeScript を C# に移す**。ふるまいを変えない。移したら、対応するブラウザ版のテスト（`tests/*.test.ts`）も C# に移し、同じ結果になることを確かめる。
- ゲームロジックを変えたら `Assets/Tests/EditMode/` のテストを追加・更新し、`dotnet test logic-tests --no-restore` が通ることを確かめてから終える。
- `.unity` `.prefab` `.asset` `.mat` `.meta` `ProjectSettings/` を手で書き換えない。シーンや設定が必要なときは、`Assets/Scripts/Editor/` にメニュー（`Tools/Sakuya/...`）を作り、人がそれを押して作る。
- 原作ゲームの画像・音楽・テキストを使わない。絵は `Assets/Art/` のイラスト（この企画用に生成した二次創作の絵）を使う。
- C# は nullable 有効（`#nullable enable`）。ロジックは C# 9 までの書き方にする（Unity のコンパイラに合わせる）。
- ネットにはつながらない前提で作業する。パッケージの追加が必要なら、追加せずに作業報告に書く。

## コマンド
- `dotnet test logic-tests --no-restore` ロジックのテスト（Unity を開かずに回せる）
- Unity でのテストとビルドは人（または Mac の Claude Code）が行う：
  `"/Applications/Unity/Hub/Editor/<版>/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml`
