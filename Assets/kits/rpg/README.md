# RPG Kit (`com.omnistove.game-kit.rpg`)

ロールプレイングゲームのキット。

## 導入

1. Game Kit の README の「導入」に従い、`Packages/manifest.json` の `dependencies` に `com.omnistove.game-kit` を先に足す。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. 同じ `dependencies` にこのキットを足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.rpg": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/rpg#v0.1.0"
   ```

3. `Tools > Game Kit > Rpg > Build Scene` を選ぶ。`Assets/Rpg/Scenes/Rpg.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Rpg.Editor.SceneBuilder.Build -rpgScenePath Assets/Rpg/Scenes/Rpg.unity` で作る。
4. 作ったシーンを開いて Play する。
