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
