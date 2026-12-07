# 3D Action Kit (`com.omnistove.game-kit.action3d`)

3D アクションのキット。

## 導入

1. Game Kit の README の「導入」に従い、`com.omnistove.game-kit` を `Packages/manifest.json` の `dependencies` に先に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.action3d": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/action3d#v0.1.0"
   ```

3. `Tools > Game Kit > Action 3D > Build Scene` を選ぶ。`Assets/Action3D/Scenes/Action3D.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod Action3D.Editor.SceneBuilder.Build -action3dScenePath Assets/Action3D/Scenes/Action3D.unity` で作る。
4. 作ったシーンを開いて Play する。
