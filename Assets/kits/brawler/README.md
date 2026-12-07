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
