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
5. 自機や敵をスプライトのコマ送りで見せるなら、絵の prefab に `SpriteFlipbook` を付けてクリップ Id ごとにコマの絵を入れ、シーンの `Bootstrap` の `Look` にある `Player`・`Enemy`・`Enemies` に入れる。状態とクリップ Id の組は `Resources/Brawler/view.json` の `flipbook` に書き、技ごとに替えるなら状態キーを `attack.` の後ろに技の Id を付けた形 (`attack.jab1` など) にする。
6. HP バーをカメラへ向けるなら、`Resources/Brawler/view.json` の `healthBar` の `facing` を `YAxis` か `MatchCamera` にする。
