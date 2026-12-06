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

2. プロジェクトの中のどこからでも、ジャンルの名前 (`action3d`・`adv`・`arena`・`brawler`・`platformer`・`railshooter`・`rpg`・`rts`・`shmup`・`shooter`・`tactics`・`topdown`)、ジャンルの型、型の中身の順に引く。

   ```sh
   gamekit
   gamekit tactics
   gamekit Tactics.Core.Game Tactics.Core.Plan
   ```

## 声の命令を whisper.cpp で聞き取る

1. git・CMake・C/C++ のコンパイラー・curl を入れ、Unity プロジェクトの根で打つ (このリポジトリでは `make whisper`)。今の OS 向けに whisper.cpp をビルドして `Assets/Plugins/Whisper/<OS>/` に、モデルを `Assets/StreamingAssets/Whisper/` に置く。モデルの大きさは引数で選び (`make whisper medium`)、既定は `small`。2 度目からは、置いてある物を作り直さない。

   ```sh
   sh Library/PackageCache/com.omnistove.game-kit@*/Tools~/whisper.sh
   ```

2. `VoiceCommandInput` を付けた GameObject に `WhisperSpeechRecognizer` を付ける。
3. 置き場所・モデル・聞く言語を替えるなら、ゲームの `Resources/Tuning/voice-whisper.json` に書くか、`WhisperSpeechRecognizer` の欄に JSON を入れる。`prompts` に班や目印の名前を書くと、その言い方で聞き取りやすくなる。

   ```json
   { "model": "ggml-medium.bin", "languages": ["ja", "en"], "prompts": [{ "language": "ja", "text": "アルファ、ブラボー、北の橋" }] }
   ```

4. Play する。Console に `[Voice] whisper library` と `[Voice] whisper model` の行が出たら、押して話すキー (既定は V) を押しながら話す。離すと `[Voice] whisper transcribed` に認識した時間が、続けて聞き取った文字列と命令が出る。
5. ライブラリかモデルが無いと、Console に `[Voice] recognizer unavailable` の行で理由が出て、声の入力だけが止まる。
6. ゲームを配る OS ごとに 1. を打ち、そのライブラリを入れてビルドする。配るゲームには `THIRD_PARTY_NOTICES.md` の whisper.cpp のライセンスを添える。

## サンプル `Minimal`

1. Package Manager の Game Kit の Samples から `Minimal` を取り込む (このリポジトリでは `Assets/Samples/GameKitMinimal/` に入っている)。
2. `Tools > Game Kit > Minimal Sample > Build Scene` でシーンを組む。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build` で組み、保存先を `-minimalScenePath Assets/....unity` で替えられる。
3. Play する。最初に使用許諾・テレメトリ・クラウドセーブへの同意を 1 つずつ尋ねるので、HUD に出るキーで答える。使用許諾に同意するまでは遊べず、テレメトリとクラウドセーブは同意するまで何も送らない。答えはサンプルの保存先に残り、次の起動では尋ねない。
4. 答え終わると、ステージを見渡してからプレイヤーに寄るカットが、画面の下に字幕を出しながら流れる。始まって 0.5 秒たつと、Tab (パッドは上ボタン、タッチは右上のボタン) で飛ばせる。カットが終わるか飛ばすと、Console に `[Cutscene] finished` が出て試合が始まる。やり直しではカットを流さない。
5. 操作は HUD に出る。タッチの画面 (Device Simulator を含む) では、左下のスティックと右側のボタンでも操作できる。
6. 歩くとカメラが遅れて付いていき、動いている間は画角が少し広がる。的に当てると画面が小さく弾んで色ずれとフラッシュが一瞬出て、Console に `[CameraRig]` と `[ScreenEffects]` の行が出る。色ずれとフラッシュは URP のプロジェクトでだけ出る。追い方は `camera-follow.json`、画角と弾み方は `camera-feel.json`、当てたときの効果は `screen-effects.json`、弾む強さは `tuning.json` の `hitCameraPunch` で変える。
7. HUD の装備のキーを押すと、持っている走りの靴を着けて速さの表示が上がり、もう一度押すと外す。Console に `[Equipment]` の行が出る。
8. 的を 2 つ壊してかけらを集め、HUD のクラフトのキーを押すと、かけらが減ってばねの靴が持ち物に入る。Console に `[Craft]` の行が出る。装備のキーで靴を替えると、ジャンプの表示が上がる。
9. 的に当てると HUD の図鑑の割合が上がり、Console に `[Codex]` の行が出る。オレンジの的は壊すと、緑の的は当てると埋まる。
10. 歩くと HUD の探索済みの割合が増え、Console に `[Explore]` の行が出る。床の奥の角にある板に乗ると移動先が見つかって板の色が変わり、`[FastTravel]` の行が出る。HUD の移動先を選ぶキーで行き先を選び、飛ぶキーで飛ぶ。
11. 図鑑・探索済み・見つけた移動先は遊び直しても次の起動でも残る。始めからにするなら、Play を止めてから `Application.persistentDataPath` の `GameKitMinimal` から `minimal-codex.json`・`minimal-map-reveal.json`・`minimal-fast-travel.json` を消す。
12. 中身を変えるなら、サンプルの `Resources/GameKitMinimal/` の JSON を書き換えるか、ブートストラップの欄に自分の JSON・プレハブ・材質を入れる。的の数や陣営を変えたら、またはカットの目印 (`cutscene-anchors.json`) を変えたらシーンを組み直す。移動先の板は Play の始めに `fast-travel.json` から置くので、組み直さなくてよい。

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

## 放射状ブラー

1. URP (`com.unity.render-pipelines.universal`) を入れたプロジェクトで、`Tools > Game Kit > Install Radial Blur Feature` を選ぶ。プロジェクトのすべての Universal Renderer に `RadialBlurFeature` が付き、付けた先が Console に `[RadialBlur]` の行で出る。コマンドラインからは `-batchmode -quit -executeMethod GameKit.Runtime.Universal.Editor.RadialBlurFeatureInstaller.InstallAll` で付ける。もう付いている Renderer には足さない。
2. シーンの Volume の Profile で `Add Override > Game Kit > Radial Blur` を足し、`intensity` を 0 より大きくする。`center` でぼかしの中心を画面の 0〜1 で、`sampleCount` で滑らかさを決める。`intensity` が 0 の間は何も描かない。
3. Play すると、Game view が中心から外へ放射状にぼける。intensity 1 のときのぼけの長さは、Renderer の `RadialBlurFeature` の `Max Length` で決める。

## カメラの追従と画面効果

1. ゲームの `Resources/Tuning/camera-follow.json` に追い方を書く。`halfLifeSeconds` は遅れて寄る速さ (半分寄るまでの秒)、`deadZoneX`・`deadZoneY`・`deadZoneZ` は追わずに待つ幅、`lookaheadSeconds`・`lookaheadMaxDistance`・`lookaheadChangeSpeed` は進む先を見越す量、`maxLagDistance` はそれより離されない距離。

   ```json
   { "halfLifeSeconds": 0.2, "deadZoneY": 0.5, "lookaheadSeconds": 0.25, "lookaheadMaxDistance": 2, "maxLagDistance": 8 }
   ```

2. `Resources/Tuning/camera-feel.json` に手触りを書く。速さが `fovMinSpeed` から `fovMaxSpeed` へ上がる間に画角を `maxFovBoost` 度まで広げ、横へ動くと `maxRoll` 度まで傾け、当てたときは `maxPunch` 度まで弾ませて `punchFrequency` と `punchDamping` で戻す。`bobVertical`・`bobLateral` は歩きの揺れの幅。
3. `Resources/Tuning/screen-effects.json` の `pulses` に、きっかけの Id ごとに効果の強さを 0〜1 で書く。強さは `flashDecay` などの、効果ごとの 1 秒に戻る量で消えていく。

   ```json
   {
     "pulses": [
       { "id": "hit", "chromaticAberration": 0.5, "flash": 0.35 },
       { "id": "dash", "radialBlur": 0.6 }
     ],
     "flashDecay": 6
   }
   ```

4. カメラの GameObject に `CameraRig` を付け、`Offset` に追う点からカメラまでのずれを入れる。JSON を `Resources/Tuning/` 以外に置いたら、`Follow Tuning` と `Feel Tuning` の欄に入れる。
5. 起動時に `CameraRig.Follow` に追う Transform を渡す。速さを自分で数えるゲームは、追う位置を返す関数と、速さを返す関数を渡す。足音の歩調の位相を渡すと、歩きに合わせて揺れる。
6. 当てたときに `CameraRig.Punch` を呼ぶ。カットのようにほかの者がカメラを動かす間は `CameraRig.Suspend(true)` にし、終わったら `Suspend(false)` と `Snap` で追う先に置き直す。
7. シーンに `ScreenEffects` を置き、当てたときに `ScreenEffects.Pulse("hit")` のように Id で呼ぶ。続く効果 (ダメージ中の色ずれなど) は `ScreenEffects.SetLevel` で入れ、消すときに 0 を入れる。
8. 試しに効果を出すなら、「コマンドコンソール」の手順で開けるコンソールの JSON に `{ "id": "pulse", "maxArguments": 1, "cheat": false }` を足し、起動時に `CommandConsoleHost.Register("pulse", effects.PulseCommand)` で `ScreenEffects.PulseCommand` を渡す。`pulse explosion` と打つと、その Id の効果が出る。Id を省くと、Inspector の `Menu Pulse Id` に入れた Id の効果が出る。Inspector で `ScreenEffects` の右上のメニューから `Pulse` を選んでも同じ。
9. URP のプロジェクトでは `GameKit.Runtime.Universal` が Global Volume に効果を書くので、カメラの `Post Processing` を入れる。URP でなければ、`ScreenEffects.Sink` に自分の `IScreenEffectSink` を入れる。何も入っていないと Console に `[ScreenEffects]` の警告が出て、何も描かない。
10. `radialBlur` を書いた pulse は、「放射状ブラー」の 1. で `RadialBlurFeature` を Renderer に付けてから出る。Global Volume の `Radial Blur` はキットが足すので、Volume の Profile に足さなくてよい。
11. 動きを減らす設定 (reduced motion) を選んだプレイヤーには、その設定を `CameraRig.Accessibility` と `ScreenEffects.Accessibility` に入れる。先読み・画角・傾き・弾み・揺れと、ブラーと歪みが設定の割合まで小さくなる。点滅を抑える設定は `ScreenEffects.FlashScale` に 0〜1 で入れる。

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

## 装備

1. 着ける物を、ゲームの持ち物の表に Id (小文字の UUID) で載せる。
2. ゲームの `Resources/Tuning/equipment.json` に、スロットと、着ける物ごとに入るスロットと能力値の補正を書く。`statId` は能力値の表 (`Resources/Tuning/stats.json`) の Id、`kind` は `Flat`・`PercentAdd`・`Multiply` から選ぶ。

   ```json
   {
     "slots": [{ "id": "head", "nameKey": "slot.head" }, { "id": "hand", "nameKey": "slot.hand" }],
     "items": [
       { "itemId": "3f2b8c1e-0a4d-4c6e-9b1a-7d2e5f8c0b13", "slots": ["head"], "modifiers": [{ "statId": "defense", "kind": "Flat", "value": 5 }] }
     ]
   }
   ```

3. キャラクターの能力値と持ち物を渡して装備の口を作る。口は `gamekit GameKit.Core.Equipment` で引く。表に無い物や能力値を書いていると、作るときに断られる。
4. 着ける・外す・2 つのスロットを入れ替える操作を UI につなぐ。着けた物は持ち物から出て、外した物は持ち物へ戻り、補正は能力値にすぐ乗る。断られたときは理由が返るので、UI で文にして出す。
5. 着けている物は `gamekit GameKit.Core.EquipmentSave` で文字列にしてセーブに書き、読むときは持ち物を戻してから装備の口に戻す。置けなかった物が返るので、持ち物へ戻すか捨てるかを決める。

## クラフト

1. 材料と出来上がる物を、ゲームの持ち物の表に載せる。
2. ゲームの `Resources/Tuning/recipes.json` にレシピを書く。`seconds` を書くと出来上がるまで待ち、`stationId` を書くとその作業台でだけ作れる。

   ```json
   {
     "recipes": [
       {
         "id": "potion",
         "nameKey": "recipe.potion",
         "materials": [{ "itemId": "3f2b8c1e-0a4d-4c6e-9b1a-7d2e5f8c0b13", "count": 2 }],
         "outputItemId": "7a1c2d3e-4f50-4a6b-8c7d-9e0f1a2b3c4d",
         "seconds": 3,
         "stationId": "alchemy"
       }
     ]
   }
   ```

3. レシピと持ち物を渡してクラフトの口を作る。口は `gamekit GameKit.Core.Crafting` で引く。
4. 作業台の前で作れるレシピを一覧にし、選ばれたら作り始める。待つレシピは毎フレーム経過時間を渡して進め、材料は出来上がるときに減る。作れないときは理由 (材料が足りない・所持品が一杯など) が返るので、UI で文にして出す。

## ダメージ属性と耐性

1. ゲームの `Resources/Tuning/damage-types.json` に、属性の Id と、属性を書かない攻撃の属性、丸め方 (`Nearest`・`Floor`・`Ceiling`) を書く。

   ```json
   { "damageTypes": ["physical", "fire"], "defaultDamageType": "physical", "rounding": "Nearest", "minimumDamage": 1 }
   ```

2. 攻撃の調整値に属性の Id を、受ける側の調整値に `resistances` を書く。`kind` は `Multiplier` (掛ける) か `Reduction` (引く) で、値の代わりに `statId` を書くと能力値から読む。

   ```json
   { "resistances": [{ "damageTypeId": "fire", "kind": "Multiplier", "value": 0.5 }, { "damageTypeId": "physical", "kind": "Reduction", "statId": "armor" }] }
   ```

3. 当たったときは、元のダメージと属性と受ける側の耐性を `gamekit GameKit.Core.DamageCalculator` で引ける口に渡し、返った整数を体力から引く。属性の表に無い Id の耐性は計算の前に断られる。

## 部位ダメージ

1. 受ける側の調整値に `parts` を書く。`multiplier` はその部位に当たったときに元のダメージに掛ける倍率で、`durability` を書いた部位はその分のダメージで壊れ、壊れた後は `brokenMultiplier` を掛ける。

   ```json
   { "parts": [{ "id": "head", "multiplier": 2 }, { "id": "tail", "multiplier": 0.5, "durability": 30, "brokenMultiplier": 1.5 }] }
   ```

2. 的を 1 体出すごとに、読んだ部位の一覧を `gamekit GameKit.Core.DamagePartTracker` で引ける口に渡して作る。復活やリスポーンでは `Restore` で耐久を戻す。
3. 当たり判定で当たった部位の Id を取り、元のダメージと属性と耐性と一緒に、前の節の `gamekit GameKit.Core.DamageCalculator` で引ける口の、部位を受け取る方へ渡す。部位を分けない当たりは Id を空で渡す。返った整数を体力から引き、同じ整数を `Hit` に渡すと、部位が壊れた一撃で `true` が返り、`Broken` が鳴る。一覧に無い部位の Id は断られる。

## 図鑑

1. ゲームの `Resources/Tuning/codex.json` に、段階を低い順に並べ、項目を分類と名前のキーと一緒に書く。`completeStage` を書いた項目は、その段階で埋まったと数える。

   ```json
   {
     "stages": ["seen", "caught"],
     "entries": [
       { "id": "slime", "category": "monsters", "nameKey": "codex.slime", "descriptionKey": "codex.slime.body" },
       { "id": "herb", "category": "items", "nameKey": "codex.herb", "completeStage": "seen" }
     ]
   }
   ```

2. 出会った・倒した・拾ったときに、項目の Id と段階を `gamekit GameKit.Core.CodexTracker` で引ける口に渡す。図鑑に無い Id は記録されないので、出会ったものはすべて渡してよい。段階が上がったときだけ知らせが返るので、初めてのときと埋まったときに UI で出す。
3. 分類ごとの埋まった数と割合を口から取り、図鑑の画面に出す。
4. 記録は `gamekit GameKit.Core.CodexRecord` で文字列にしてセーブに書く。

## 探索とファストトラベル

1. ゲームの `Resources/Tuning/map-reveal.json` に、探索済みを数える格子 (マスの大きさ・開く半径・左下の隅・列と行の数) を書く。格子は地図の全体を覆うようにする。

   ```json
   { "cellSize": 10, "revealRadius": 30, "originX": -500, "originZ": -500, "columns": 100, "rows": 100 }
   ```

2. ゲームの `Resources/Tuning/fast-travel.json` に、移動先の位置・向き・名前のキーと、近づくと見つかる距離を書く。初めから飛べる移動先には `"discoveredAtStart": true` を付ける。

   ```json
   { "discoverRadius": 5, "points": [{ "id": "town", "position": [0, 0, 0], "headingDegrees": 90, "nameKey": "travel.town", "discoveredAtStart": true }] }
   ```

3. 毎フレーム、プレイヤーの位置を探索済みの口 (`gamekit GameKit.Core.MapReveal`) と移動先の口 (`gamekit GameKit.Core.FastTravelPoints`) に渡す。新しく見つかった移動先が返るので、地図と UI に出す。
4. 地図で選んだ移動先へ飛ぶ前に、戦闘中などの止める理由の Id を添えて確かめる。飛べるなら、移動先の位置と向きへプレイヤーを置く。飛べないときは理由が返るので、UI で文にして出す。
5. 探索済みは Base64 の文字列、見つけた移動先は JSON にしてセーブに書く。格子の大きさを変えた後の古い探索済みは読まれず、表から外した移動先は戻らない。

## ウェーブ

1. 波ごとの敵の数・強さの倍率・同時に出る数・次の波までの休みを表で並べるか、1 波目からの増え方の式で書く。式なら波の数を 0 にすると終わりなく続く。
2. 表か式から波の進行を作る。口は `gamekit GameKit.Core.WaveSchedule` で引く。
3. 始めたら、毎フレーム経過時間を渡す。出してよい数だけ敵を出してそのたびに報告し、敵が倒れたら報告する。波が始まった・片付いた・休みが終わった・全部終わったという知らせを、UI と Console に出す。行は `gamekit GameKit.Core.WaveLog` で作れる。
4. 倒れたプレイヤーを次の波でまとめて戻すなら、`gamekit GameKit.Core.WaveRespawn` で引ける戻し方をモードに渡す。

## ロックオン

1. 捉えるまでの秒数・円錐の角度・届く距離を調整値に書き、`gamekit GameKit.Core.LockOnSettings` で引ける設定にする。
2. 毎フレーム、構えているか・目の位置・向き・狙える相手の一覧 (Id と狙う点) を `gamekit GameKit.Core.LockOnAcquisition` で引ける口に渡す。円錐に入り続けた相手が、秒数を過ぎるとロックされる。
3. 捉えている途中の割合とロックした相手の Id を口から取り、照準の UI に出す。囮で誘う物を作るなら、相手の候補に、囮のための口を満たす物を添える。誘われた相手は捉え直しになる。

## 分隊への指示

1. ゲームの `Resources/Tuning/` に、長押しと見なす秒数・指示が届く距離・近くの味方と見なす半径・付いてくる距離などを書いた JSON を置き、`gamekit GameKit.Core.SquadOrderJson` で読む。

   ```json
   { "holdSeconds": 0.4, "maxDistance": 60, "nearbyRadius": 25, "followDistance": 3, "leashDistance": 12 }
   ```

2. 指示のボタンの押し下げを毎フレーム `gamekit GameKit.Core.SquadOrderButton` で引ける口に渡す。短く押して離すと `Tap`、押し続けると離す前に `Hold` が返るので、照準の先へ向かわせる・呼び戻すなどの指示をそれぞれに割り当てる。
3. 指示を出すときは、味方の陣営・位置・生きているかを並べて `gamekit GameKit.Core.SquadOrderRecipients` で受け取る味方を選び、選ばれた味方の行動へ行き先か相手を渡す。断られたときの理由と届いた指示の行は `gamekit GameKit.Core.SquadOrderLog` で作り、Console に出す。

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
