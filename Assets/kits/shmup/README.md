# Shmup Kit (`com.omnistove.game-kit.shmup`)

シューティング (shoot 'em up) のキット。

## 導入

1. `Packages/manifest.json` の `dependencies` に、先に Game Kit の core を足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. 同じ `dependencies` にこのキットを足す。

   ```json
   "com.omnistove.game-kit.shmup": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/shmup#v0.1.0"
   ```

3. `Tools > Game Kit > Shmup > Build Scene` を選ぶ。`Assets/Shmup/Scenes/Shmup.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Shmup.Editor.SceneBuilder.Build -shmupScenePath Assets/Shmup/Scenes/Shmup.unity` で作る。
4. 作ったシーンを開いて Play する。操作のキーは `Resources/Shmup/input.json` に書いたものになる。

## 遊ぶ

- 遊んでいる途中で Escape かパッドの Start を押すと止まり、設定の画面が開く。音量などを変えて、もう一度押すと続きから動く。
- 勝つか負けた後に R かパッドの Select を押すと、始めから遊び直す。
- 記録を再生している間は、キーやパッドを押しても自機は動かない。
- タッチ画面の機器では、左下のスティックで動き、右下のボタンで撃つ・低速・ボム、左上でやり直し、右上で止める。タッチ画面の無い機器には出ない。

## 効果音を付ける

1. Project ウィンドウで `Create > GameKit > Sound Catalog` を選び、カタログを作る。
2. カタログの Clips に、`Resources/Shmup/sounds.json` の `sounds` の `key` (`playerHit`・`bomb`・`enemyDown`・`bossAppeared`・`phaseChanged`・`won`・`lost`) を Id にしてクリップを入れる。入れなかったキーは鳴らないまま遊べる。
3. シーンの `Bootstrap` の Sound Catalog の欄に、作ったカタログを入れる。
4. 音量・続けて鳴るときの間引き (`minIntervalSeconds`)・同時に鳴らす上限 (`maxVoices`) を変えるときは、`Resources/Shmup/sounds.json` を自分の `Resources` の下へ写して書き換え、`Bootstrap` の Sound Tuning の欄に入れる。

## 前の版の Sounds の欄からクリップを移す

前の版の `Bootstrap` にあった Sounds の欄は無くなり、入れていたクリップはシーンから外れる。

1. 上の「効果音を付ける」の 1 でカタログを作る。
2. 前に Sounds の欄に入れていたクリップを、欄の名前と同じ Id でカタログの Clips に入れる。Player Hit は `playerHit`、Bomb は `bomb`、Enemy Down は `enemyDown`、Boss Appeared は `bossAppeared`、Phase Changed は `phaseChanged`、Won は `won`、Lost は `lost` にする。
3. シーンの `Bootstrap` の Sound Catalog の欄に、そのカタログを入れる。
4. 自分の feedback.json を使っているときは、各行に `Resources/Shmup/feedback.json` と同じ `sound` を書き足す。書かない行の出来事では音が鳴らない。

## BGM を付ける

1. Project ウィンドウで `Create > GameKit > Music Catalog` を選び、カタログを作る。
2. カタログの Match に遊んでいる間の曲、Victory に勝ったときの曲、Defeat に負けたときの曲を入れる。
3. シーンの `Bootstrap` の Music Catalog の欄に、作ったカタログを入れる。欄が空なら無音のまま遊べる。

## タッチ操作の並べ方を替える

1. `Resources/Shmup/touch-controls.json` を自分の `Resources` の下へ写し、`sticks` と `buttons` の `x`・`y`・`radius` を書き換える。
2. シーンの `Bootstrap` の Touch Controls の欄に、写したファイルを入れる。

## 手触りを替える

1. `Resources/Shmup/feedback.json` を自分の `Resources` の下へ写し、`feedbacks` の `key` ごとに `hitStop`・`rumble`・`sound` を書き換える。
2. シーンの `Bootstrap` の Feedback の欄に、写したファイルを入れる。

## 記録を残す数を変える

1. `Resources/Shmup/tuning.json` の `maxReplays` に、残す記録の数を書く。遊び終えるたびに 1 本ずつ保存され、超えた分は古いものから消える。

## 自機と敵の絵をコマ送りにする

1. 自機か敵の prefab に `SpriteRenderer` と `SpriteFlipbook` を付け、`SpriteFlipbook` の Frames にクリップの Id ごとの絵を入れる。弾の prefab には付けない。
2. シーンの `Bootstrap` の Look の Entries に、その prefab を自機か敵の visual Id (`Resources/Shmup/tuning.json` の `playerVisualId`、`Resources/Shmup/enemies.json` の `visualId`) で入れる。
3. `Resources/Shmup/tuning.json` の `playerFlipbook` (自機) と `enemyFlipbook` (敵) の `states` で、状態のキー `idle`・`bankLeft`・`bankRight`・`hit`・`down` を、1 で入れたクリップの Id に結ぶ。
