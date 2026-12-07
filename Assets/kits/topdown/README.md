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
