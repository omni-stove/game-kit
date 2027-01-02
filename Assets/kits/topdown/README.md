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

## 効果音を付ける

1. `Assets > Create > GameKit > Sound Catalog` でカタログを作る。
2. カタログの `Clips` に、Id を `swing`（振り）・`dodge`（回避）・`enemyHit`（当たり）・`enemyDown`（撃破）・`enemyWindup`（敵の構え）・`playerHurt`（被弾）・`roomCleared`（部屋の制圧）・`won`（勝ち）・`lost`（負け）にして効果音を入れる。入れなかった Id の出来事は鳴らさずに続く。
3. シーンの `Bootstrap` の `Sound Catalog` にカタログを入れて Play する。
4. 音量や間引きを変えるときは、`Resources/TopDown/sounds.json` の写しを `Bootstrap` の `Sounds` に入れ、`sounds` の行の `volume`・`minIntervalSeconds`・`maxVoices` を書き換える。

## 前の版の `Sounds` の欄からクリップを移す

1. キットを更新する前に、シーンの `Bootstrap` の `Sounds` の欄（`Swing`・`Dodge`・`Enemy Hit`・`Enemy Down`・`Enemy Windup`・`Player Hurt`・`Room Cleared`・`Won`・`Lost`）に入れていたクリップを書き留める。更新した後にシーンを保存すると、この欄は消える。
2. キットを更新し、「効果音を付ける」の手順でカタログを作る。
3. 書き留めたクリップを、欄の名前を詰めて頭を小文字にした Id（`Enemy Hit` なら `enemyHit`）でカタログの `Clips` に入れ、`Bootstrap` の `Sound Catalog` にカタログを入れる。

## BGM を流す

1. `Assets > Create > GameKit > Music Catalog` でカタログを作り、`Match` に遊んでいる間の曲を、`Victory` に勝ったときの曲を、`Defeat` に負けたときの曲を入れる。
2. シーンの `Bootstrap` の `Music Catalog` にカタログを入れて Play する。曲を入れなかった場面は無音で続く。

## 手触りを変える

1. `Resources/TopDown/feedback.json` の写しを作り、`Bootstrap` の `Feedback` に入れる。
2. 写しの `feedbacks` の行ごとに、止める強さを `hitStop` に `light`・`medium`・`heavy` のどれかで、振動を `rumble` の `low`・`high`・`seconds` で、一緒に鳴らす効果音を `sound` に `sounds.json` のキーで書く。行を消すと、その出来事では何も出さない。

## ポーズして設定を開く

1. Play 中に Escape かゲームパッドの Start を押すと止まり、仮の設定の画面が出る。終わった後のゲームパッドの Start はやり直しになる。
2. 矢印キーか十字キーで行を選び、左右で音量などを変える。もう一度 Escape か Start を押すと続きから動く。
3. 開くキーを変えるときは、`Resources/TopDown/input.json` の写しの `Pause` の割り当てを書き換え、`Bootstrap` の `Input Actions` に入れる。

## タッチで遊ぶ

1. タッチ画面のある機器で Play すると、左下に移動のスティック、右下に攻撃と回避のボタン、右上にポーズのボタンが出る。タッチ画面の無い機器では出ない。
2. 並べ方を変えるときは、`Resources/TopDown/touch-controls.json` の写しを `Bootstrap` の `Touch Controls` に入れ、`sticks` と `buttons` の行の `x`・`y`・`radius` を書き換える。
