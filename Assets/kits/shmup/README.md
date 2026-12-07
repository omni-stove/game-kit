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
