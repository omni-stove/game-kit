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

- 遊んでいる途中で Escape かパッドの Start を押すと止まり、もう一度押すと続きから動く。
- 勝つか負けた後に R かパッドの Select を押すと、始めから遊び直す。
- 記録を再生している間は、キーやパッドを押しても自機は動かない。

## 手触りを替える

1. `Resources/Shmup/feedback.json` を自分の `Resources` の下へ写し、`feedbacks` の `key` ごとに `hitStop` と `rumble` を書き換える。
2. シーンの `Bootstrap` の Feedback の欄に、写したファイルを入れる。

## 記録を残す数を変える

1. `Resources/Shmup/tuning.json` の `maxReplays` に、残す記録の数を書く。遊び終えるたびに 1 本ずつ保存され、超えた分は古いものから消える。

## 自機と敵の絵をコマ送りにする

1. 自機か敵の prefab に `SpriteRenderer` と `SpriteFlipbook` を付け、`SpriteFlipbook` の Frames にクリップの Id ごとの絵を入れる。弾の prefab には付けない。
2. シーンの `Bootstrap` の Look の Entries に、その prefab を自機か敵の visual Id (`Resources/Shmup/tuning.json` の `playerVisualId`、`Resources/Shmup/enemies.json` の `visualId`) で入れる。
3. `Resources/Shmup/tuning.json` の `playerFlipbook` (自機) と `enemyFlipbook` (敵) の `states` で、状態のキー `idle`・`bankLeft`・`bankRight`・`hit`・`down` を、1 で入れたクリップの Id に結ぶ。
