# Top-Down Action Kit (`com.omnistove.game-kit.topdown`)

見下ろし型アクションのキット。

## 導入

1. `Packages/manifest.json` の `dependencies` に、先に Game Kit (`com.omnistove.game-kit`) を足し、続けてこのキットを足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0",
   "com.omnistove.game-kit.topdown": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/topdown#v0.1.0"
   ```

2. `Tools > Game Kit > Top Down > Build Scene` を選ぶ。`Assets/TopDown/Scenes/TopDown.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod TopDown.Editor.SceneBuilder.Build -topDownScenePath Assets/TopDown/Scenes/TopDown.unity` で作る。
3. 作ったシーンを開いて Play する。

## スプライトで動かす

1. `SpriteRenderer` と `SpriteFlipbook` を付けた prefab を作り、`SpriteFlipbook` の `Frames` に `idle`・`walk`・`attack`・`hurt`・`dead` の Id でコマの絵を入れる。
2. シーンの `Bootstrap` の `Look` > `Player`（敵は `Enemy` か `Enemies`）にその prefab を入れる。
3. Id を変えるときや、向きごとに絵を分けるときは、`Resources/TopDown/tuning.json` の写しを `Bootstrap` の `Tuning` に入れ、`flipbookStates` の `stateKey` に `walk.left` のように状態と向き（`up`・`down`・`left`・`right`）を書く。被弾の絵を見せる秒は `hurtPoseSeconds` に書く。

## HP バーをカメラへ向ける

1. `tuning.json` の写しの `healthBar` > `facing` を `YAxis` か `MatchCamera` にして、`Bootstrap` の `Tuning` に入れる。

## 手触りを変える

1. `Resources/TopDown/feedback.json` の写しを作り、`Bootstrap` の `Feedback` に入れる。
2. 写しの `feedbacks` の行ごとに、止める強さを `hitStop` に `light`・`medium`・`heavy` のどれかで、振動を `rumble` の `low`・`high`・`seconds` で書く。行を消すと、その出来事では何も出さない。

## ポーズして設定を開く

1. Play 中に Escape かゲームパッドの Start を押すと止まり、もう一度押すと続きから動く。終わった後のゲームパッドの Start はやり直しになる。
2. 止まっている間の画面と設定の画面はキットに無いので、ゲームで作って付ける。
3. 開くキーを変えるときは、`Resources/TopDown/input.json` の写しの `Pause` の割り当てを書き換え、`Bootstrap` の `Input Actions` に入れる。
