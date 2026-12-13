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

## 自機と敵をコマ送りの絵にする

1. 自機か敵の差し替えの prefab に `SpriteRenderer` と `SpriteFlipbook` を付け、`SpriteFlipbook` の Frames にクリップの Id ごとのコマの絵を入れる。Id を `idle`・`run`・`jump`・`fall`・`attack`・`defeated` にすると、止まる・走る・跳ぶ・落ちる・攻撃・やられの状態ごとに切り替わる。
2. 別の Id にするときは、キットの `Resources/Platformer/tuning.json` を自分の Assets に写し、`flipbookStates` で状態ごとのクリップの Id を書き替えて、作ったシーンの Bootstrap の Tuning に入れる。
3. 作ったシーンの Bootstrap の Look で、自機は Player、敵は Entries の欄にその prefab を入れて Play する。
