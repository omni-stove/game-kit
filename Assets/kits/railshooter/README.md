# Rail Shooter Kit (`com.omnistove.game-kit.railshooter`)

決まった道筋を進みながら撃つレールシューティングのキット。

## 導入

1. Game Kit の README の「導入」の 1. と 2. に従い、`com.omnistove.game-kit` を `Packages/manifest.json` の `dependencies` に先に足す。
2. `Packages/manifest.json` の `dependencies` に足す。`#` の後ろはタグか SHA にする。

   ```json
   "com.omnistove.game-kit.railshooter": "https://github.com/omni-stove/game-kit.git?path=/Assets/kits/railshooter#v0.1.0"
   ```

3. `Tools > Game Kit > Rail Shooter > Build Scene` を選ぶ。`Assets/RailShooter/Scenes/RailShooter.unity` ができる。コマンドラインからは `-batchmode -quit -executeMethod RailShooter.Editor.SceneBuilder.Build -railShooterScenePath Assets/RailShooter/Scenes/RailShooter.unity` で作る。
4. 作ったシーンを開いて Play する。
