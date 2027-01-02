# Turn-Based Tactics Kit (`com.omnistove.game-kit.tactics`)

ターン制タクティクスのキット。

## 導入

1. Game Kit の README の「導入」の 1. で、`com.omnistove.game-kit` を `Packages/manifest.json` の `dependencies` に先に足す。
2. このキットを `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.tactics": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/tactics#v0.1.0"
   ```

3. `Tools > Game Kit > Tactics > Build Scene` を選ぶ。`Assets/Tactics/Scenes/Tactics.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Tactics.Editor.SceneBuilder.Build -tacticsScenePath Assets/Tactics/Scenes/Tactics.unity` で作る。
4. 作ったシーンを開いて Play する。

## デモを遊ぶ

1. Package Manager でこのキットを選び、Samples の Demo を Import する。
2. `Tools > Game Kit > Tactics > Build Demo Sample Scene` を選ぶ。Import した Demo の `Scenes/TacticsDemo.unity` ができる。
3. 作ったシーンを開いて Play する。

## 遊ぶ

1. 駒を選んでいる間に Escape (パッドなら右のボタン) を押すと、選んだ駒を取り消す。何も選んでいないときの Escape と、遊んでいる間のパッドの Start でポーズが開き、音量や操作を変えられる。もう一度押すと閉じる。ポーズの間に押したボタンは、閉じた後に持ち越さない。
2. 決着した後は Enter かパッドの Start で遊び直す。
3. タッチ画面の機器では、左下のスティックでカーソルを動かし、右下のボタンで決定・取り消し・ターン終了、右上のボタンでポーズする。決着した後は右上のボタンで遊び直す。

## 効果音を付ける

1. `Assets > Create > GameKit > Sound Catalog` でカタログを作る。
2. カタログの `Clips` に行を足し、`Id` に `confirm`・`cancel`・`cursor`・`move`・`attack`・`hit`・`killed`・`turnStarted`・`won`・`lost` のどれかを書いてクリップを入れる。入れなかった出来事は鳴らさずに遊べる。
3. 作ったシーンの `Tactics` の Bootstrap の `Sound Catalog` にカタログを入れて Play する。
4. 音量・間引き・同時に鳴らす数を変えるときは、キットの `Resources/Tactics/sounds.json` を自分の Assets に写し、`key` ごとの `volume`・`minIntervalSeconds`・`maxVoices` を書き替えて、Bootstrap の `Sound List` に入れる。

## 前に Sounds に入れていたクリップをカタログへ移す

1. キットを入れ替える前に、作ったシーンの `Tactics` の Bootstrap の `Sounds` に入れていたクリップを書き留めておく。入れ替えた後は `Sounds` の欄が無くなり、入れていたクリップはシーンから外れる。
2. 「効果音を付ける」の 1. でカタログを作る。
3. 書き留めたクリップを、欄の名前の頭を小文字にした `Id` の行に入れる。`Confirm` は `confirm`、`Turn Started` は `turnStarted` の行にする。
4. Bootstrap の `Sound Catalog` にカタログを入れて Play する。

## BGM を付ける

1. `Assets > Create > GameKit > Music Catalog` で曲の一覧を作る。
2. 上から 2 つ目の欄 (試合中の曲) に遊んでいる間の曲を、3 つ目に勝ったときの曲を、4 つ目に負けたときの曲を入れる。入れなければ無音で遊べる。
3. 作ったシーンの `Tactics` の Bootstrap の `Music Catalog` に入れて Play する。

## 振動とヒットストップを変える

1. キットの `Resources/Tactics/feedback.json` を自分の Assets に写す。
2. `key` が `killed`・`won`・`lost` の行の `hitStop`・`rumble`・`sound` を書き替える。行の無い出来事では振動もヒットストップも出さず、音だけを鳴らす。
3. 作ったシーンの `Tactics` の Bootstrap の `Feedback` に入れて Play する。

## タッチ操作の並べ方を変える

1. キットの `Resources/Tactics/touch-controls.json` を自分の Assets に写し、ボタンごとの `x`・`y`・`radius` を書き替える。
2. 作ったシーンの `Tactics` の Bootstrap の `Touch Controls` に入れて Play する。Touchscreen の無い機器では出ない。

## 入力を替える

1. キットの `Resources/Tactics/input.json` を自分の Assets に写し、`Cursor`・`Confirm`・`Cancel`・`EndTurn`・`Restart`・`Pause` の割り当てを書き替える。どのアクションも消さずに残す。
2. 作ったシーンの `Tactics` の Bootstrap の `Input Actions` に入れて Play する。
