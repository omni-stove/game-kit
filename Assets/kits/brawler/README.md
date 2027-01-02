# Brawler Kit (`com.omnistove.game-kit.brawler`)

ベルトスクロールの殴り合いアクションのキット。

## 導入

1. Game Kit の README の「導入」に従い、`Packages/manifest.json` の `dependencies` に `com.omnistove.game-kit` を先に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.brawler": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/brawler#v0.1.0"
   ```

3. `Tools > Game Kit > Brawler > Build Scene` を選ぶ。`Assets/Brawler/Scenes/Brawler.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Brawler.Editor.SceneBuilder.Build -brawlerScenePath Assets/Brawler/Scenes/Brawler.unity` で作る。
4. 作ったシーンを開いて Play する。
5. 自機や敵をスプライトのコマ送りで見せるなら、絵の prefab に `SpriteFlipbook` を付けてクリップ Id ごとにコマの絵を入れ、シーンの `Bootstrap` の `Look` にある `Player`・`Enemy`・`Enemies` に入れる。状態とクリップ Id の組は `Resources/Brawler/view.json` の `flipbook` に書き、技ごとに替えるなら状態キーを `attack.` の後ろに技の Id を付けた形 (`attack.jab1` など) にする。
6. HP バーをカメラへ向けるなら、`Resources/Brawler/view.json` の `healthBar` の `facing` を `YAxis` か `MatchCamera` にする。
7. デモを遊ぶなら、`Window > Package Manager` の Brawler Kit の `Samples` から `Demo` を取り込み、`Tools > Game Kit > Brawler Demo > Build Scene` を選ぶ。取り込んだ `Demo` の `Scenes/BrawlerDemo.unity` ができるので、開いて Play する。

## 遊ぶ

1. 遊んでいる間に Escape かパッドの Start を押すと止まり、音量・操作・キー割り当ての画面が出る。もう一度押すと続きから動く。止めている間と止める直前に押したボタンは、続けた後に持ち越さない。
2. 勝つか負けた後は、Enter かパッドの Start でやり直す。この間は Start を押しても止まらない。
3. タッチパネルのある機器では、左下のスティックと右下のボタンで動かし、右上のボタンで止める・やり直す。

## 効果音を付ける

1. `Assets > Create > GameKit > Sound Catalog` でカタログを作る。
2. カタログの `Clips` に、Id を `hit`・`playerHurt`・`grab`・`special`・`knockDown`・`defeated`・`propBroken`・`pickedUp`・`sectionLocked`・`sectionCleared`・`lifeLost`・`won`・`lost` にして効果音を入れる。入れなかった Id の出来事は鳴らずに遊べる。
3. 作ったシーンの `Bootstrap` の `Sound Catalog` にカタログを入れて Play する。デモのシーンにも同じように入れる。
4. 音量・高さの揺れ・続けて鳴るときの間隔と数を替えるなら、キットの `Resources/Brawler/sounds.json` を自分の Assets に写し、`sounds` の行を書き替えて `Bootstrap` の `Sounds` に入れる。1 つの出来事に何通りかの音を鳴らし分けるなら、行の `clips` にカタログの Id を並べる。

## 前の版の `Sounds` の欄からカタログへ移す

1. キットを上げる前に、シーンの `Bootstrap` の `Sounds` に入れていたクリップを欄ごとに控える。上げると欄が無くなる。
2. 上の「効果音を付ける」の 1 でカタログを作り、控えたクリップを欄の名前の Id で `Clips` に入れる。`Hit` は `hit`、`Player Hurt` は `playerHurt`、`Section Cleared` は `sectionCleared` のように、先頭を小文字にして空白を詰める。
3. カタログを `Bootstrap` の `Sound Catalog` に入れて Play する。

## 曲を付ける

1. `Assets > Create > GameKit > Music Catalog` で曲の一覧を作る。
2. 遊んでいる間の曲を `Match`、勝った後の曲を `Victory`、負けた後の曲を `Defeat` に入れる。空の場面は無音のまま遊べる。
3. 作ったシーンの `Bootstrap` の `Music Catalog` に入れて Play する。

## 振動を変える

1. キットの `Resources/Brawler/feedback.json` を自分の Assets に写す。
2. `feedbacks` の行の `rumble` の `low`・`high`・`seconds` を書き替える。出来事のキーを `key` にして行を足すと、その出来事でも揺れる。行の `sound` に書いたキーは `sounds.json` のとおりに鳴り、`sound` を書かない行の出来事は同じキーの音が鳴る。
3. 作ったシーンの `Bootstrap` の `Feedback` に入れて Play する。

## タッチ操作の並べ方を変える

1. キットの `Resources/Brawler/touch-controls.json` を自分の Assets に写す。
2. `sticks` と `buttons` の行の `x`・`y`・`radius` を書き替える。`action` には `Resources/Brawler/input.json` の操作を `Brawler/Attack` の形で書く。
3. 作ったシーンの `Bootstrap` の `Touch Controls` に入れて Play する。

## 設定を既定に戻す

1. 音量・操作・キー割り当ては PlayerPrefs の `Brawler.VolumeSettings`・`Brawler.ControlSettings`・`Brawler.InputBindingOverrides` に保存される。Editor では `Edit > Clear All PlayerPrefs` で既定に戻る。
