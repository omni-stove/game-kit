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

## 布の揺れ

1. モデルの Import Settings で `Read/Write` を入れて Apply する。
2. Hierarchy でスキンメッシュを持つ GameObject を右クリックし、`Game Kit > Cloth` から `Skirt`・`Hair`・`Jacket` のどれかを選ぶ (Project ビューのモデルを右クリックしても同じ項目がある)。プリセットで固定を塗って焼いた `ClothSetting` が、モデルの隣に作られる。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Cloth.Editor.ClothSettingFactory.CreateFromCommandLine -clothTarget Assets/....fbx -clothPreset skirt -clothOut Assets/....asset` で作り、モデルにスキンメッシュが複数あるときは `-clothRenderer <根からの path>` で選ぶ。
3. 体の当たりにする骨に `ClothCollider` を付け、`Id` を書いて、球かカプセルの大きさを入れる。
4. 作った `ClothSetting` をダブルクリックしてエディタを開く。`Model` にシーンのモデルを入れ、`Range` タブで揺らす範囲を、`Pin` タブで骨に付ける所 (青) と揺れる所 (赤) を SceneView で塗る。`Motion` タブで揺れ方を決め、`Collision` タブで当てるコライダーの Id を選ぶ。`Play` で、選んだアニメーションに合わせて揺れを試せる。布どうしを当てる部位は、`Collision` タブで `Self Collision` を入れ、`Motion` タブで `Lightweight` を切る。
5. `Save` で焼き直して保存する。
6. スキンメッシュの GameObject に `ClothDeformer` を付け、`Setting` に 4. の設定を入れる。
7. `Solver Kind` で計算方式を選ぶ。既定の `GpuAsync` は Async Compute で描画と並べて解き、`Gpu` は描画のキューで解き、`Cpu` は Burst の Job で解く。Compute Shader が使えない端末では CPU で解き、Console に `[Cloth]` の警告が出る。実際に解いている方式は `ClothDeformer.ActiveSolverKind` で見られる。
8. Play すると、骨の動きに遅れて布が揺れ、コライダーから押し出される。布どうしを当てているかは、部位の Id を渡した `ClothDeformer.SolvesSelfCollision` で見られ、GPU で解いているときの重さは Profiler の GPU の `ClothSelfCollision` に出る。止めるときは `ClothDeformer` を無効にすると、元のスキンメッシュに戻る。

### デモシーン

1. `Tools > Game Kit > Cloth Demo > Build Scene` でシーンを組む。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Cloth.Editor.ClothDemoBuilder.Build` で組み、保存先を `-clothDemoScenePath Assets/....unity` で替えられる。スカートのメッシュと設定はシーンの隣に作られ、組み直しても書き換えない。
2. Play する。左右のスカートが同じように腰ごと左右に揺れ、右のスカートだけ裾が遅れて揺れて、脚を突き抜けない。Console には 1 秒ごとに、布の計算方式と粒子数が `[Cloth]` の行で出る。

## ボーン揺れ

1. Project ビューの `Create > Game Kit > Bone Spring Setting` で設定を作る。揺れの強さ・戻る強さ・重力の倍率などを Inspector で決め、`Collider Ids` に当てるコライダーの Id を書く。
2. 体の当たりにする骨に `ClothCollider` を付け、`Id` に設定と同じ Id を書いて、球かカプセルの大きさを入れる。
3. 揺らす鎖の根元の骨 (髪の束の付け根など) に `BoneSpring` を付け、`Root` に根元の骨、`Setting` に 1. の設定を入れる。根元から下の骨は子孫をたどってすべて揺れ、枝分かれした先はそれぞれ別の鎖として揺れる。見た目のメッシュやアクセサリーなど揺らさない子は `Excluded Bones` に入れる。
4. Play すると、アニメーションの姿勢を目標にして鎖が遅れて揺れ、コライダーから押し出される。
5. キャラクターをワープさせたら `BoneSpring.ResetPose()` を呼び、揺れを姿勢に合わせ直す。止めるときは `BoneSpring` を無効にすると、アニメーションの姿勢に戻る。
6. 実行中にコライダーを足したら `RefreshColliders()` を、設定や根元をコードから替えるなら `Setting`・`Root`・`SetExcludedBones` を使う。替えた次のフレームに鎖を集め直す。

### サンプル `Bone Spring`

1. Package Manager の Game Kit の Samples から `Bone Spring` を取り込む。
2. `Tools > Game Kit > Bone Spring Sample > Build Scene` でシーンを組む。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Samples.BoneSpringDemo.Editor.BoneSpringDemoBuilder.Build` で組み、保存先を `-boneSpringScenePath Assets/....unity` で替えられる。設定はサンプルの `Settings/BoneSpringDemo.asset` に作られ、組み直しても書き換えない。
3. Play する。体が左右に一往復して止まるのを繰り返し、頭の 3 本の髪と背中のリボンが遅れて揺れ、止まると元の向きへ戻る。後ろへ伸びた髪は頭の球に沿って垂れる。

## ロープ

1. Project ビューの `Create > Game Kit > Rope Setting` で設定を作り、縄のたるみや太さを Inspector で決めて、`Line Material` に縄の材質を入れる。空なら仮の材質で描く。
2. 縄を描く GameObject に `Rope` を付け (`LineRenderer` も付く)、`Setting` に 1. の設定を入れる。
3. 端を Transform にするなら `Start Point` と `End Point` に入れる。Play すると、縄が両端の間にたるんで揺れ、端を動かすと追従する。
4. 縄を当てる体や障害物に `ClothCollider` を付けて大きさを入れ、`Rope` の `Colliders` に並べる。コードから替えるなら `SetColliders` を呼ぶ。
5. グラップルのように端をコードから決めるなら、毎フレーム `Show(start, end)` に位置か Transform を渡し、しまうときは `Hide()` を呼ぶ。巻き取りや繰り出しで両端の距離が大きく変わったときに縄を作り直す割合は、設定の `Rebuild Ratio` で決める。

## 鎖の IK

1. Project ビューの `Create > GameKit > Chain Ik Settings` で設定を作る。
2. `ChainIkRig` を、曲げる鎖の根の骨より上の GameObject (キャラの根など) に付け、`Settings` に 1. の設定を入れる。
3. 設定の `Root Path` に鎖の根の骨、`Tip Path` に先端の骨を、2. の GameObject からのパス (`Hips/Spine/Tail1` のように `/` でつなぐ) で書く。先端は根の子孫で、根から先端までに骨が 2 本以上要る。
4. 毎フレーム、Animator が骨を書いたあと (自分のスクリプトの `LateUpdate` など) に `Apply(target, pole, weight, deltaSeconds)` を呼ぶ。先端が `target` へ届くよう鎖が曲がり、`pole` を渡すとその側へ曲がる。`weight` を 0 にすると、設定の `Weight Blend Speed` で元のアニメーションの形へ戻る。
5. 次に Animator が骨を書くより前 (次のフレームの `Update` など) に `Restore()` を呼び、回した骨を戻す。
6. パスが違う、先端が根の子孫でない、骨が破棄された、設定の値が不正なときは、Console に `[ChainIk]` の警告が一度だけ出て IK が切れる。直したら `Configure` で設定を入れ直す。

## セーブ

1. ゲームの `Resources/Tuning/save-backup.json` に、残すバックアップの世代数を書く。

   ```json
   { "generations": 3 }
   ```

2. 保存の口は `gamekit GameKit.Core.SaveBundle` で引く。保存先を世代数と、セーブを読めるか確かめる関数とで包むと、本体が壊れていても、読める世代を新しいものから順に探して読む。世代はクラウドへ送らず、端末にだけ残る。
3. 扉・拾う物・倒す敵など、遊ぶうちに変わる配置物に `PersistentObject` を付け、シーンの中で重ならない `Id` を書く。`Id` はセーブに残るので、置いた後は変えない。
4. シーンに `WorldStateRestorer` を 1 つ置いて `SceneId` を書き、配置物の状態の台帳を渡す部品 (`IWorldStateSource` を満たすもの) を `Source` に入れる。起動時に配置物を `PersistentObject.Bind` で台帳に結び、配置物が変わったら `SetState` に状態のキー (`open` など) を渡す。
5. チェックポイントなどで保存するときは、本体の JSON と台帳を一緒に書き、続けて一覧情報 (プレイ時間・場所の表示キー・`SaveThumbnailCapture.Capture` で撮った縮小画面) を書く。
6. 続きから始めるときは、本体と台帳を一緒に読み、本体を当ててから `WorldStateRestorer.Restore` に台帳を渡す。配置物ごとに `PersistentObject.Restored` が状態のキーで届くので、扉を開けておく、拾った物を隠すなどの見た目を当てる。本体を前の世代から戻したときは、その本体と組になる状態だけを戻す。組になる状態が無ければ、Console に `[Save]` の警告が出て、配置物は置いたままで始まる。
7. セーブを消すときは、本体と一覧情報と配置物の状態を世代ごと一緒に消す。
8. オートセーブを使うなら、間隔・前の保存からの最短の間・止める理由を JSON に書き、`gamekit GameKit.Core.AutosaveTimer` で引ける口に渡す。止める理由が立っている間は保存せず、終わってから保存する。

   ```json
   { "intervalSeconds": 120, "minGapSeconds": 30, "blockingReasons": ["combat", "cutscene"] }
   ```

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
