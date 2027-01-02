# Rail Shooter Kit (`com.omnistove.game-kit.railshooter`)

決まった道筋を進みながら撃つレールシューティングのキット。

## 導入

1. Game Kit の README の「導入」の 1. と 2. に従い、`com.omnistove.game-kit` を `Packages/manifest.json` の `dependencies` に先に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.railshooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/railshooter#v0.1.0"
   ```

3. `Tools > Game Kit > Rail Shooter > Build Scene` を選ぶ。`Assets/RailShooter/Scenes/RailShooter.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod RailShooter.Editor.SceneBuilder.Build -railShooterScenePath Assets/RailShooter/Scenes/RailShooter.unity` で作る。
4. 作ったシーンを開いて Play する。操作のキーは `Resources/RailShooter/input.json` に書いたものになる。

デモを遊ぶときは、Package Manager でこのキットの Samples から Demo を Import し、`Tools > Game Kit > Rail Shooter Demo > Build Scene` を選んで、できたシーンを Play する。デモの JSON は `Resources/RailShooterDemo` にある。

## 遊ぶ

- 遊んでいる途中で Escape かパッドの Start を押すと止まり、設定の画面が開く。音量を変えて、もう一度押すと続きから動く。
- 勝つか負けた後に Enter かパッドの Start を押すと、始めから遊び直す。終わった後の Start はやり直しにだけ効き、設定の画面は開かない。
- タッチパネルのある機器では、左右のスティックと撃つ・横転・加速・減速・止めるボタンが画面に出る。止めるボタンは、終わった後はやり直しになる。

## 音を付ける

1. `Assets > Create > GameKit > Sound Catalog` でカタログを作る。
2. カタログの Clips に、クリップを Id ごとに入れる。Id は `Resources/RailShooter/sounds.json` の `sounds` の `key` (撃つ音は `shot`、勝った音は `won` など) にする。
3. シーンの `RailShooter` の `Bootstrap` の Sound Catalog の欄に、作ったカタログを入れる。
4. Play する。クリップを入れていない出来事は鳴らずに、そのまま遊べる。

音量・続けて鳴らすときの間隔・同時に鳴る数を変えるときは、`Resources/RailShooter/sounds.json` を自分の `Resources` の下へ写して書き換え、`Bootstrap` の Sounds の欄に入れる。

## 前の版の Sounds の欄のクリップを移す

前の版の `Bootstrap` は Sounds の欄に出来事ごとのクリップを持っていた。今の版に上げると、その欄のクリップは外れる。

1. 上げる前に、Sounds の欄に入れていたクリップを書き留める。
2. 「音を付ける」の 1. でカタログを作る。
3. 書き留めたクリップを、欄の名前の頭を小文字にした Id で Clips に入れる。Shot は `shot`、Homing Shot は `homingShot`、Enemy Down は `enemyDown`、Boss Part Down は `bossPartDown` のようにする。
4. 「音を付ける」の 3. と 4. に従う。

## 曲を付ける

1. `Assets > Create > GameKit > Music Catalog` でカタログを作り、遊んでいる間 (Match)・勝ち (Victory)・負け (Defeat) の曲を入れる。
2. シーンの `Bootstrap` の Music Catalog の欄に、作ったカタログを入れる。空のままなら曲を鳴らさずに遊ぶ。

## 手触りを替える

1. `Resources/RailShooter/feedback.json` を自分の `Resources` の下へ写し、`feedbacks` の `key` ごとに `hitStop`・`rumble`・`sound` を書き換える。
2. シーンの `Bootstrap` の Feedback の欄に、写したファイルを入れる。

## タッチ操作の並べ方を替える

1. `Resources/RailShooter/touch-controls.json` を自分の `Resources` の下へ写し、`sticks` と `buttons` の `x`・`y`・`radius` を書き換える。`action` は `Resources/RailShooter/input.json` のアクションの名前にする。
2. シーンの `Bootstrap` の Touch Controls の欄に、写したファイルを入れる。
