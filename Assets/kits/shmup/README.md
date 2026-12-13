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

## 自機と敵の絵をコマ送りにする

1. 自機か敵の prefab に `SpriteRenderer` と `SpriteFlipbook` を付け、`SpriteFlipbook` の Frames にクリップの Id ごとの絵を入れる。弾の prefab には付けない。
2. シーンの `Bootstrap` の Look の Entries に、その prefab を自機か敵の visual Id (`Resources/Shmup/tuning.json` の `playerVisualId`、`Resources/Shmup/enemies.json` の `visualId`) で入れる。
3. `Resources/Shmup/tuning.json` の `playerFlipbook` (自機) と `enemyFlipbook` (敵) の `states` で、状態のキー `idle`・`bankLeft`・`bankRight`・`hit`・`down` を、1 で入れたクリップの Id に結ぶ。
