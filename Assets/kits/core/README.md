# Game Kit (`com.omnistove.game-kit`)

ジャンルによらず、どのゲームでも使う土台だけを持つ UPM パッケージ。ジャンルごとのキット (`Assets/kits/<ジャンル>`) はこれに依存する。

## 導入

1. `Packages/manifest.json` の `dependencies` に、ゲームのキットより先に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. ネット対戦を使うなら、`Assets/Plugins/LiteNetLib` を入れる。

## API を見る

1. Unity がパッケージを取り込んだ後、プロジェクトの根で一度だけ打つ。

   ```sh
   sh Library/PackageCache/com.omnistove.game-kit@*/Tools~/gamekit install
   ```

2. プロジェクトの中のどこからでも、ジャンルの名前、ジャンルの型、型の中身の順に引く。

   ```sh
   gamekit
   gamekit tactics
   gamekit Tactics.Core.Game Tactics.Core.Plan
   ```

## サンプル `Minimal`

1. Package Manager の Game Kit の Samples から `Minimal` を取り込む (このリポジトリでは `Assets/Samples/GameKitMinimal/` に入っている)。
2. `Tools > Game Kit > Minimal Sample > Build Scene` でシーンを組む。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build` で組み、保存先を `-minimalScenePath Assets/....unity` で替えられる。
3. Play する。最初に使用許諾・テレメトリ・クラウドセーブへの同意を 1 つずつ尋ねるので、HUD に出るキーで答える。使用許諾に同意するまでは遊べず、テレメトリとクラウドセーブは同意するまで何も送らない。答えはサンプルの保存先に残り、次の起動では尋ねない。
4. 答え終わると、ステージを見渡してからプレイヤーに寄るカットが、画面の下に字幕を出しながら流れる。始まって 0.5 秒たつと、Tab (パッドは上ボタン、タッチは右上のボタン) で飛ばせる。カットが終わるか飛ばすと、Console に `[Cutscene] finished` が出て試合が始まる。やり直しではカットを流さない。
5. 操作は HUD に出る。タッチの画面 (Device Simulator を含む) では、左下のスティックと右側のボタンでも操作できる。
6. 中身を変えるなら、サンプルの `Resources/GameKitMinimal/` の JSON を書き換えるか、ブートストラップの欄に自分の JSON・プレハブ・材質を入れる。的の数や陣営を変えたら、またはカットの目印 (`cutscene-anchors.json`) を変えたらシーンを組み直す。

## カット

1. ゲームの `Resources/` にカットの JSON を書く。ショットは書いた順に流れ、`fromAnchorId` の目印から撮り、`lookAtAnchorId` の目印を見る。`motion` は `Hold`・`Dolly` (前へ進む距離)・`Pan` (首を振る度)・`Orbit` (見る先のまわりを回る度) から選び、`blend` は前のショットから `Cut`・`Linear`・`EaseInOut` で移る。字幕は文を書かずに、言語の表のキーを `textKey` に書く。

   ```json
   {
     "id": "intro",
     "skippable": true,
     "unskippableSeconds": 1,
     "timeScaleReason": "cutscene",
     "shots": [
       { "id": "wide", "fromAnchorId": "intro.high", "lookAtAnchorId": "intro.center", "seconds": 3, "motion": { "kind": "Dolly", "amount": 2 } },
       { "id": "close", "fromAnchorId": "intro.near", "lookAtAnchorId": "intro.hero", "seconds": 2, "fov": 40, "blend": { "kind": "EaseInOut", "seconds": 1 } }
     ],
     "subtitles": [
       { "textKey": "intro.line1", "atSeconds": 0 }
     ]
   }
   ```

2. シーンに目印にする GameObject を置き、`CutsceneAnchor` を付けて `AnchorId` に JSON の Id を書く。見る先を書かないショットは、目印の +Z を前、+Y を上として撮る。
3. シーンに `CutscenePlayer` を置き、撮るカメラ (空なら Main Camera) と、飛ばす入力を欄に入れる。
4. 起動時に JSON を読んで `CutscenePlayer.Play` に渡し、`CutscenePlayer.Finished` が来るまでプレイヤーの操作を止める。字幕は `SubtitleFeed` にキーで流れるので、自分の字幕の UI で文にして出す。
5. 飛ばす入力は、`skippable` が true で、頭の `unskippableSeconds` 秒を過ぎてから効く。飛ばしても終わっても、カメラはカットの前の位置に戻る。
6. `timeScaleReason` を書いたカットは、`TimeScaleArbiter` がスローを許すときだけ、流れる間ゲームの時間を止める。止めたくなければ `""` を書く。
7. 動きを減らす設定 (reduced motion) を選んだプレイヤーには、その設定を `CutscenePlayer.Accessibility` に入れてから `Play` を呼ぶ。動き・回る量・揺れが設定の割合まで小さくなる。

### Timeline で組む

1. Package Manager で Timeline (`com.unity.timeline`) を入れる。入れると `GameKit.Runtime.Timeline` が組み込まれる。
2. Timeline アセットに `CameraShotTrack` を足し、トラックに撮るカメラを結ぶ。
3. トラックに `CameraShotClip` を並べ、Inspector で撮る位置と見る先の目印の Id、画角、動きを入れる。クリップどうしを重ねると、重なりの間に前のクリップから移る。
4. `PlayableDirector` で流す。動きを減らす設定は、流す前に `CameraShotTrack.Accessibility` に入れる。

## コマンドコンソール

1. シーンの GameObject のどれか 1 つに `CommandConsoleHost` を付ける。
2. ゲームの `Resources/Tuning/console.json` に、打てるコマンドと、決まった行を短い名前で呼ぶ別名 (チートコード) を書く。チートでないコマンドには `"cheat": false` を付ける。

   ```json
   {
     "developmentOnly": false,
     "commands": [
       { "id": "tgm", "maxArguments": 1, "helpKey": "console.tgm" },
       { "id": "additem", "minArguments": 1, "maxArguments": 2 },
       { "id": "help", "cheat": false }
     ],
     "aliases": [
       { "name": "rosebud", "line": "additem gold 1000" }
     ]
   }
   ```

3. 起動時に、JSON に書いたコマンドごとに `CommandConsoleHost.Register` で処理を渡す。`player.additem gold 5` と打つと、処理に `player` が相手として、`gold` と `5` が引数として届く。
4. 開くキーを `Toggle` に、入力欄の確定を `Submit` につなぎ、返ってきたメッセージキーを自分の UI で文言にして出す。↑↓ の履歴は `Console.History`、Tab の補完は `Console.Complete` から取る。
5. オンライン対戦に入ったら `Online` を立てる。`"cheatsOnline": true` を書かない限り、チートのコマンドは断られる。
