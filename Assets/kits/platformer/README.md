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

## 遊ぶ

1. 遊んでいる間に Escape かパッドの Start を押すと止まる。もう一度押すと続きから動く。止めている間に押したボタンは、続けた後に持ち越さない。
2. 始めからゴールまで着くと、その回の動きが残る。次に始めから遊ぶと、一番速かった回の自機が半透明で同じ部屋にいる間だけ一緒に走る。負けてセーブから続けた回も残るが、その回でまだセーブしていないのに前に残したセーブへ戻った回は残らない。

## ヒットストップと振動を変える

1. キットの `Resources/Platformer/feedback.json` を自分の Assets に写す。
2. `key` が `playerHurt`・`attackHit`・`enemyKilled`・`abilityGained`・`saved`・`won`・`lost` の行の `hitStop` と `rumble` を書き替える。消した行の出来事では何も出ない。
3. 作ったシーンの Bootstrap の Feedback に入れて Play する。

## ゴーストを消す・姿を替える

1. 一緒に走る自機を出さないときは、キットの `Resources/Platformer/tuning.json` を自分の Assets に写して `ghost` を `false` にし、作ったシーンの Bootstrap の Tuning に入れる。
2. 姿を替えるときは、足元を原点にし右を向いた prefab を作り、作ったシーンの Bootstrap の Look の Ghost に入れる。

## ポーズの画面を付ける

1. キットは止める・続けるだけで画面を出さないので、Play 中に Bootstrap と同じ GameObject に付く Settings Menu Host の開く・閉じるに合わせて、自分の画面を出す。

## 自機と敵をコマ送りの絵にする

1. 自機か敵の差し替えの prefab に `SpriteRenderer` と `SpriteFlipbook` を付け、`SpriteFlipbook` の Frames にクリップの Id ごとのコマの絵を入れる。Id を `idle`・`run`・`jump`・`fall`・`attack`・`defeated` にすると、止まる・走る・跳ぶ・落ちる・攻撃・やられの状態ごとに切り替わる。
2. 別の Id にするときは、キットの `Resources/Platformer/tuning.json` を自分の Assets に写し、`flipbookStates` で状態ごとのクリップの Id を書き替えて、作ったシーンの Bootstrap の Tuning に入れる。
3. 作ったシーンの Bootstrap の Look で、自機は Player、敵は Entries の欄にその prefab を入れて Play する。
