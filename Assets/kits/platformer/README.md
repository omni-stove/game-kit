# Platformer Kit (`com.omnistove.game-kit.platformer`)

横スクロールのアクション (platformer) のキット。

## 導入

1. Game Kit の README の「導入」に従い、`com.omnistove.game-kit` を先に `Packages/manifest.json` の `dependencies` に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.platformer": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/platformer#v0.1.0"
   ```

3. `Tools > Game Kit > Platformer > Build Scene` を選ぶ。`Assets/Platformer/Scenes/Platformer.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Platformer.Editor.SceneBuilder.Build -platformerScenePath Assets/Platformer/Scenes/Platformer.unity` で作る。
4. 作ったシーンを開いて Play する。
