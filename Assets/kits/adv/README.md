# Adventure Kit (`com.omnistove.game-kit.adv`)

アドベンチャーのキット。

## 導入

1. このキットが使う Game Kit を先に `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/core#v0.2.0"
   ```

2. 同じ `dependencies` にこのキットを足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.adv": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/adv#v0.1.0"
   ```

3. **Edit > Project Settings > Player > Active Input Handling** を `Input System Package (New)` か `Both` にする。
4. `Tools > Game Kit > Adv > Build Scene` を選ぶ。`Assets/Adv/Scenes/Adv.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Adv.Editor.SceneBuilder.Build -advScenePath Assets/Adv/Scenes/Adv.unity` で作る。
5. 作ったシーンを開いて Play する。
