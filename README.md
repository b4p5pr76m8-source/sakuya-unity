# 時を止めろ！咲夜ちゃん！ 〜 紅魔館のドタバタ晩餐会 〜

東方Projectの二次創作として制作している、iPhone向けの横画面リズムゲームです。

曲の拍に合わせて晩餐会のトラブルを片付け、曲の山場では時間を止めて料理を一気に並べ直します。自分でゲームの方向性を決め、Claude CodeとCodexを活用して設計・実装・テストを進めています。

**使用技術**　Unity 6 / C# / URP / uGUI / Input System  
**開発状況**　第一章の第一夜と第二夜が遊べます。Unityを開かずに実行できるロジックのテストは908件です。

![タイトル画面](docs/images/title.jpg)

## ゲーム内容

キャラクターごとに操作が決まっており、夜が進むにつれてキャラクターと操作が増えていきます。レミリアのごきげんを0にせず、最後まで演奏できればクリアです。

| 第一夜・咲夜 | 時間停止 |
| --- | --- |
| 曲の拍に合わせて丸い印をタップ・ホールドする | 曲の山場で時を止め、料理を一気に並べ直す |
| ![第一夜](docs/images/night1-play.jpg) | ![時止め](docs/images/time-stop.jpg) |

| 第二夜・美鈴 | 料理の塔 |
| --- | --- |
| 光る輪を指でなぞって料理の塔を支え、最後は連続スライドで拳法を繰り出す | 支えきれないと塔が崩れる |
| ![第二夜](docs/images/night2-tower.jpg) | ![塔が崩れる](docs/images/night2-crash.jpg) |

タイトルからロード画面を経て夜を選び、お話・演奏・結果へ進みます。夜は時計の針を指でスライドして選びます。

| 夜を選ぶ画面 | ロード画面 |
| --- | --- |
| ![夜を選ぶ](docs/images/night-select.jpg) | ![時間停止中 Now Loading](docs/images/loading.jpg) |

## 技術的な工夫

- **テストしやすい設計**  
  ゲームのロジックをUnityEngineに依存しない純粋なC#で実装しています。Unityを開かずに判定や得点などをテストできます。
- **音と操作のタイミング**  
  `AudioSettings.dspTime` を使って曲の時刻を管理し、iPhoneではネイティブプラグインで音のバッファを短くしています。
- **効果音の合成**  
  タップ音や判定音など、すべての効果音をプログラムで生成しています。
- **画面サイズへの対応**  
  iPhoneの横長画面や安全領域、iPadの画面比率に対応しています。

## 開発の進め方

| 担当 | 役割 |
| --- | --- |
| 自分 | ゲームの企画、方向性の決定、iPhoneの実機での確認、改善内容の判断 |
| Claude Code | 設計、仕様書の作成、コードレビュー |
| Codex | 実装、テスト |

実装前に[画面のイメージ画像](ArtReview/ch1/ui-flow/)や[効果音の聞き比べ](ArtReview/ch1/sound/)を通じて方向性を決めています。遊びのルールと数値は[仕様書](docs/RHYTHM-SPEC.md)にまとめ、AIへの開発ルールは[AGENTS.md](AGENTS.md)で管理しています。

## コードと動かし方

- [ゲームのロジック（純粋なC#）](Assets/Scripts/Rhythm/)
- [Unity側の入力・描画・音の時計](Assets/Scripts/Unity/Rhythm/)
- [ロジックのテスト](logic-tests/)

Unity 6000.7.0f1で `Assets/Scenes/Rhythm.unity` を開いて再生します。シーンの参照が切れている場合は、`Tools/Sakuya/Setup Rhythm Scene` を実行します。

ロジックのテストは次のコマンドで実行できます。

```bash
dotnet test logic-tests
```

iPhone向けには `Tools/Sakuya/Build iOS (Xcode project)` でXcodeのプロジェクトを書き出し、Xcodeでビルドします。

## 素材・ライセンス

イラストはChatGPT、楽曲はMurekaの有料プランで生成しています。効果音はプログラムで合成し、フォントはSIL Open Font License 1.1（OFL）のものを使用しています。フォントのライセンスは `Assets/Fonts/` にあります。

本作は上海アリス幻樂団様の「東方Project」の非公式二次創作です。原作の画像・音楽・文章は使用していません。

このリポジトリはポートフォリオとして閲覧するために公開しています。コード、イラスト、曲の再利用・再配布は許可していません。
